using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Inventor;

/// <summary>Complejidad de una pieza de chapa según la norma del usuario (2026-07-08): el nº de
/// vistas depende de si tiene pliegues o embuticiones/nervios.</summary>
internal enum SheetMetalViewKind { Flat, Bent, Complex }

/// <summary>Plan de chapa: el desarrollo (blank) que manda la escala, la complejidad, y los
/// datos de la nota (espesor/material). <see cref="BendCount"/> (B3, 30ª): el recuento REAL de
/// pliegues (`smd.Bends.Count` — los resultados del flat pattern van por PARES de caras, 29ª);
/// es el cross-check del resolutor de vista por eje de plegado.</summary>
internal sealed record SheetMetalPlan(
    InventorComponentInfo FlatInfo, SheetMetalViewKind Kind, double ThicknessMm, string Material,
    int BendCount = 0);

/// <summary>
/// Subsistema de planos de CHAPA (extraído de PartDrawingBuilder en la 32ª tanda, revisión del
/// usuario: "el código de chapa merece su propia clase"). Encapsula la clasificación 1/2/3 vistas
/// por complejidad, el sondeo de la orientación de la cara, la construcción de las vistas por
/// desarrollo y la nota de espesor/material. PartDrawingBuilder solo decide chapa-sí/chapa-no y
/// delega aquí; la escalada de hoja, el retrieve/dedup de cotas y el QA siguen siendo suyos.
/// </summary>
internal sealed class SheetMetalDrawingBuilder
{
    // Toda pieza de chapa se clasifica una sola vez; el desarrollo (flat pattern) es SIEMPRE la
    // vista principal acotada. El nº de vistas de apoyo depende de la complejidad.
    private readonly Application _inventorApp;
    private readonly Action<string> _log;

    public SheetMetalDrawingBuilder(Application inventorApp, Action<string> log)
    {
        _inventorApp = inventorApp;
        _log = log;
    }

    /// <summary>
    /// Clasifica una pieza de chapa según la norma del usuario y prepara su desarrollo. Devuelve
    /// null si no es chapa o no se le puede obtener el desarrollo (→ plano ortogonal estándar).
    ///  · Sin pliegues ni embutición → <see cref="SheetMetalViewKind.Flat"/> (1 vista).
    ///  · Con pliegues (<c>Bends</c>) → <see cref="SheetMetalViewKind.Bent"/> (2 vistas).
    ///  · Con embuticiones/nervios (<c>Emboss</c>/<c>Rib</c>) → <see cref="SheetMetalViewKind.Complex"/> (3 vistas).
    /// El tamaño del BLANK manda la escala (no el envolvente plegado, que en una rodada es el
    /// diámetro rodado).
    /// </summary>
    public SheetMetalPlan? TryClassify(Document modelDocument, InventorComponentInfo component)
    {
        SheetMetalComponentDefinition? smd;
        try { smd = (modelDocument as PartDocument)?.ComponentDefinition as SheetMetalComponentDefinition; }
        catch { return null; }
        if (smd == null) return null;

        try
        {
            if (!smd.HasFlatPattern)
            {
                _log("[SheetMetal] Pieza de chapa sin desarrollo: creándolo (Unfold)...");
                smd.Unfold();
            }
            if (!smd.HasFlatPattern) return null;

            var flatPattern = smd.FlatPattern;
            var lengthMm = flatPattern.Length * 10.0; // cm (API) → mm
            var widthMm  = flatPattern.Width  * 10.0;
            if (lengthMm <= 0 || widthMm <= 0) return null;

            var kind = ClassifyKind(smd);
            var thicknessMm = SafeThicknessMm(smd);
            var material = SafeMaterialName(smd);

            _log($"[SheetMetal] Chapa: desarrollo {lengthMm:F0}×{widthMm:F0} mm, espesor {thicknessMm:F1} mm, " +
                 $"clasificación {kind} → {ViewCountFor(kind)} vista(s).");

            // B1 (28ª): las señales de plegado, SOLO observadas — el consumidor sería B3
            // (`Required` por eje al ViewAuthorityEngine), y no existe todavía.
            LastBendSignals = ProbeBendSignals(smd, _log);

            return new SheetMetalPlan(
                new InventorComponentInfo
                {
                    FileName = component.FileName,
                    FullPath = component.FullPath,
                    LengthMm = lengthMm,
                    WidthMm  = widthMm,
                    HeightMm = 0,
                },
                kind, thicknessMm, material,
                BendCount: SafeCount(() => smd.Bends.Count));
        }
        catch (Exception ex)
        {
            _log($"[SheetMetal] No se pudo preparar el desarrollo de chapa (se usa el plano ortogonal estándar): {ex.Message}");
            return null;
        }
    }

    /// <summary>B1 (28ª): las señales de plegado de la ÚLTIMA chapa preparada — solo para que la
    /// ruta de pieza las vuelque en el informe. Nadie las consume para decidir.</summary>
    internal static string? LastBendSignals;

    /// <summary>B3-observación (29ª): ángulo + EJE de cada pliegue (vía `FlatBendResults`),
    /// agrupados por dirección canónica — el dato que B3 necesita para emitir `Required` por
    /// eje. Solo observación: nadie lo consume para decidir todavía.</summary>
    internal static string? LastBendAxes;

    /// <summary>
    /// 🧭 **B1 del frente de CHAPA PLEGADA (28ª, 2026-08-05)** — OBSERVACIÓN PURA de las señales
    /// de plegado que hoy se tiran. `ClassifyKind` solo pregunta `smd.Bends.Count > 0`; la
    /// colección trae además **ángulo, radio y las aristas** de cada pliegue, y nadie las lee.
    ///
    /// **Por qué importa** (medida de la 28ª, P008): el motor da a una chapa `Bent` **UNA sola
    /// ortogonal acotable** (el Desarrollo — la isométrica plegada no se acota) mientras el
    /// delineante usa **4**. Sin saber cuántos pliegues hay, en qué ejes y con qué ángulos, no se
    /// puede decidir qué vistas hacen falta: por eso B1 va ANTES de cualquier regla (B3).
    ///
    /// **Disciplina**: cada lectura COM va blindada por separado (INVENTOR_BUGS: «comprobar TODO
    /// valor devuelto por COM») y **lo que no se pueda leer se declara ausente, no se inventa**
    /// (D7). El resultado es una línea `[Plegado]` y una Estadística; **nadie la consume**.
    /// </summary>
    private static string ProbeBendSignals(SheetMetalComponentDefinition smd, Action<string> log)
    {
        try
        {
            var total = SafeCount(() => smd.Bends.Count);
            if (total == 0) return "pliegues=0";

            var angulos = new List<double>();
            var radios  = new List<double>();
            var sinAngulo = 0;
            var sinRadio  = 0;
            // ⭐ El PORQUÉ del fallo se registra UNA vez (28ª): la primera corrida de B1 devolvió
            // `pliegues=1 · sin_angulo=1 · sin_radio=1` y tragarse la excepción dejaba sin saber
            // si la propiedad NO EXISTE en el typelib de 2027 o si falla por otra razón. Es la
            // lección del WELDMENT (93ª-sexies): antes de diseñar sobre una señal, comprobar que
            // existe. Sin este motivo, B3 se diseñaría a ciegas.
            string? motivoAngulo = null, motivoRadio = null;
            // Nombres CANDIDATOS: el typelib puede exponerlos con otro nombre. Se prueban en
            // orden y se declara cuál respondió (o que no respondió ninguno).
            var nombresAngulo = new[] { "Angle", "BendAngle", "AngleValue" };
            var nombresRadio  = new[] { "Radius", "BendRadius", "InnerRadius" };
            string? nombreAnguloOk = null, nombreRadioOk = null;

            for (var i = 1; i <= total; i++)
            {
                object? bend = null;
                try { bend = smd.Bends[i]; }
                catch (Exception ex) { motivoAngulo ??= $"Bends[{i}]: {ex.GetType().Name}"; }
                if (bend == null) continue;

                double? Leer(string[] nombres, ref string? motivo, ref string? nombreOk)
                {
                    foreach (var n in nombres)
                    {
                        try
                        {
                            var v = bend.GetType().InvokeMember(
                                n, System.Reflection.BindingFlags.GetProperty, null, bend, null);
                            if (v is double d) { nombreOk ??= n; return d; }
                        }
                        catch (Exception ex) { motivo ??= $"{n}: {ex.GetType().Name} — {ex.Message.Split('\n')[0]}"; }
                    }
                    return null;
                }

                var a = Leer(nombresAngulo, ref motivoAngulo, ref nombreAnguloOk);
                if (a is { } ang) angulos.Add(ang * 180.0 / Math.PI); else sinAngulo++;

                var r = Leer(nombresRadio, ref motivoRadio, ref nombreRadioOk);
                if (r is { } rad) radios.Add(rad * 10.0); else sinRadio++;
            }

            string Resumen(List<double> v, string u) => v.Count == 0
                ? "—"
                : $"{string.Join("/", v.Distinct().OrderBy(x => x).Select(x => x.ToString("F0")))} {u}";

            var nota =
                $"pliegues={total} · angulos={Resumen(angulos, "°")} · radios={Resumen(radios, "mm")}" +
                (nombreAnguloOk != null ? $" [via {nombreAnguloOk}]" : "") +
                (nombreRadioOk  != null ? $" [via {nombreRadioOk}]"  : "") +
                (sinAngulo > 0 ? $" · sin_angulo={sinAngulo}" : "") +
                (sinRadio  > 0 ? $" · sin_radio={sinRadio}"   : "") +
                // El motivo, UNA vez por plano: es lo que dice si la señal EXISTE o no.
                (motivoAngulo != null ? $" · porque_angulo=«{motivoAngulo}»" : "") +
                (motivoRadio  != null ? $" · porque_radio=«{motivoRadio}»"   : "");
            log($"[Plegado] {nota}");

            // ── 🔎 B1.2 (28ª, orden del usuario): ¿el EJE del pliegue es recuperable por OTRA vía?
            // B1 dejó demostrado que `Bend` no devuelve ángulo ni radio en el typelib de 2027
            // (7 chapas, 0 lecturas). Antes de dar B3 por imposible —o por posible— hay que
            // comprobar el FLAT PATTERN, que en la API lleva su propia información de plegado.
            // Esto NO extrae todavía el eje: solo declara QUÉ responde y con qué nombre, que es
            // lo que decide si B3 existe. Nada se consume.
            try
            {
                var fp = smd.HasFlatPattern ? (object?)smd.FlatPattern : null;
                if (fp == null) { log("[Plegado-B1.2] sin flat pattern disponible"); return nota; }

                string Sondear(object obj, string[] nombres)
                {
                    var vivos = new List<string>();
                    foreach (var n in nombres)
                    {
                        try
                        {
                            var v = obj.GetType().InvokeMember(
                                n, System.Reflection.BindingFlags.GetProperty, null, obj, null);
                            if (v == null) { vivos.Add($"{n}=null"); continue; }
                            var c = -1;
                            try { if (v.GetType().InvokeMember("Count", System.Reflection.BindingFlags.GetProperty, null, v, null) is int ci) c = ci; } catch { }
                            vivos.Add(c >= 0 ? $"{n}={c}" : $"{n}=OK");
                        }
                        catch { /* esa no existe: no se declara viva */ }
                    }
                    return vivos.Count > 0 ? string.Join(" · ", vivos) : "ninguna responde";
                }

                var colecciones = Sondear(fp, new[]
                    { "FlatBendResults", "BendEdges", "Edges", "Faces", "Body", "PunchResults" });
                log($"[Plegado-B1.2] flatpattern: {colecciones}");

                // Si `FlatBendResults` respondió, su PRIMER elemento es donde vive —según la API—
                // el ángulo/radio/dirección de cada pliegue YA en el desarrollo.
                try
                {
                    var fbr = fp.GetType().InvokeMember(
                        "FlatBendResults", System.Reflection.BindingFlags.GetProperty, null, fp, null);
                    if (fbr != null)
                    {
                        if (fbr.GetType().InvokeMember("Count", System.Reflection.BindingFlags.GetProperty, null, fbr, null) is int n && n > 0)
                        {
                            var item = fbr.GetType().InvokeMember(
                                "Item", System.Reflection.BindingFlags.GetProperty, null, fbr, new object[] { 1 });
                            log($"[Plegado-B1.2] FlatBendResult[1]: " + Sondear(item!, new[]
                                { "BendAngle", "Angle", "BendRadius", "Radius", "BendDirection",
                                  "Edge", "BendAxis", "Direction", "Name", "KFactor", "DeveloppedLength" }));
                        }
                    }
                }
                catch (Exception ex) { log($"[Plegado-B1.2] FlatBendResults no accesible: {ex.GetType().Name}"); }
            }
            catch (Exception ex) { log($"[Plegado-B1.2] sonda fallida: {ex.GetType().Name} — {ex.Message.Split('\n')[0]}"); }

            // ── 🧭 B3-OBSERVACIÓN (29ª): el EJE de cada pliegue, extraído y AGRUPADO ──────────
            // B1.2 localizó la señal (`FlatBendResults`: `Angle` + `Edge`); este paso la extrae
            // ENTERA para los N resultados: ángulo por pliegue y dirección de la arista (el eje,
            // en coordenadas del desarrollo), agrupados por eje canónico (v y −v son el mismo).
            // Encara además el RECUENTO DOBLE medido en la 28ª (INVENTOR_BUGS §Chapa:
            // `FlatBendResults.Count` = 2× `Bends.Count`): si los resultados casan en PARES de
            // mismo eje+ángulo, el «doble» son las dos caras del mismo pliegue — se DECLARA con
            // el dato, no se asume. Dos vías para la dirección, ambas blindadas y con su motivo:
            // (a) `Edge.Geometry`→`Direction` (la línea de pliegue es recta ⇒ LineSegment);
            // (b) `StartVertex`/`StopVertex`→`Point`. Lo ilegible se declara (`sin_eje`), D7.
            // SOLO observación: el consumidor será B3 (Required por eje al ViewAuthorityEngine).
            LastBendAxes = null;
            try
            {
                object? Prop(object o, string n)
                {
                    try { return o.GetType().InvokeMember(n, System.Reflection.BindingFlags.GetProperty, null, o, null); }
                    catch { return null; }
                }

                var fp3 = smd.HasFlatPattern ? (object?)smd.FlatPattern : null;
                var fbr3 = fp3 != null ? Prop(fp3, "FlatBendResults") : null;
                if (fbr3 != null && Prop(fbr3, "Count") is int nRes && nRes > 0)
                {
                    var datos = new List<(double AngDeg, double X, double Y, double Z)>();
                    var sinEje = 0; var sinAngB3 = 0;
                    string? motivoB3 = null;

                    for (var i = 1; i <= nRes; i++)
                    {
                        object? item = null;
                        try
                        {
                            item = fbr3.GetType().InvokeMember(
                                "Item", System.Reflection.BindingFlags.GetProperty, null, fbr3, new object[] { i });
                        }
                        catch (Exception ex) { motivoB3 ??= $"Item[{i}]: {ex.GetType().Name}"; }
                        if (item == null) continue;

                        var ang = Prop(item, "Angle") is double a ? a * 180.0 / Math.PI : double.NaN;
                        if (double.IsNaN(ang)) sinAngB3++;

                        (double X, double Y, double Z)? dir = null;
                        var edge = Prop(item, "Edge");
                        if (edge != null)
                        {
                            // (a) geometría de la arista: una línea trae Direction (UnitVector).
                            if (Prop(edge, "Geometry") is { } geo && Prop(geo, "Direction") is { } uv &&
                                Prop(uv, "X") is double ux && Prop(uv, "Y") is double uy && Prop(uv, "Z") is double uz)
                                dir = (ux, uy, uz);
                            // (b) respaldo: vértices extremos.
                            else if (Prop(edge, "StartVertex") is { } v1 && Prop(edge, "StopVertex") is { } v2 &&
                                     Prop(v1, "Point") is { } p1 && Prop(v2, "Point") is { } p2 &&
                                     Prop(p1, "X") is double x1 && Prop(p1, "Y") is double y1 && Prop(p1, "Z") is double z1 &&
                                     Prop(p2, "X") is double x2 && Prop(p2, "Y") is double y2 && Prop(p2, "Z") is double z2)
                            {
                                var (dx, dy, dz) = (x2 - x1, y2 - y1, z2 - z1);
                                var len = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                                if (len > 1e-9) dir = (dx / len, dy / len, dz / len);
                            }
                        }
                        else motivoB3 ??= $"Edge[{i}]=null";

                        if (dir is { } d)
                            datos.Add((ang, d.X, d.Y, d.Z));
                        else sinEje++;
                    }

                    // Eje CANÓNICO: sin signo (v ≡ −v) y redondeado a 2 decimales — suficiente
                    // para agrupar líneas de pliegue paralelas sin inventar tolerancias finas.
                    // ⚠️ Los casi-cero se CLAVAN a 0 ANTES del signo canónico (1ª corrida de B3:
                    // −0,00 vs 0,00 partía un par en ×3/×1 y estropeaba el veredicto de caras).
                    string Canon(double x, double y, double z)
                    {
                        if (Math.Abs(x) < 5e-3) x = 0;
                        if (Math.Abs(y) < 5e-3) y = 0;
                        if (Math.Abs(z) < 5e-3) z = 0;
                        if (x < 0 || (x == 0 && (y < 0 || (y == 0 && z < 0))))
                        { x = -x; y = -y; z = -z; }
                        return $"({x:0.00}·{y:0.00}·{z:0.00})";
                    }
                    var grupos = datos
                        .GroupBy(d => Canon(d.X, d.Y, d.Z))
                        .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                        .ToList();

                    // ¿Explican los datos el recuento doble? Pares = cada grupo eje+ángulo con
                    // cardinal PAR y total 2× pliegues ⇒ dos resultados (caras) por pliegue.
                    var pares = total > 0 && nRes == 2 * total && grupos.Count > 0 &&
                        grupos.All(g => g.GroupBy(d => double.IsNaN(d.AngDeg) ? "?" : d.AngDeg.ToString("F0"))
                                         .All(sub => sub.Count() % 2 == 0));

                    string Angulos(IEnumerable<(double AngDeg, double X, double Y, double Z)> g) =>
                        string.Join("/", g.Select(d => double.IsNaN(d.AngDeg) ? "?" : d.AngDeg.ToString("F0"))
                                          .Distinct().OrderBy(s => s));
                    var notaB3 =
                        $"resultados={nRes} · pliegues_bends={total} · ejes={grupos.Count}" +
                        (grupos.Count > 0
                            ? " · " + string.Join(" · ", grupos.Select(g => $"{g.Key}×{g.Count()} [{Angulos(g)}°]"))
                            : "") +
                        (pares ? " · pares=si (2 resultados/pliegue: el doble de la 28ª son las dos caras)" : "") +
                        (sinEje > 0 ? $" · sin_eje={sinEje}" : "") +
                        (sinAngB3 > 0 ? $" · sin_angulo={sinAngB3}" : "") +
                        (motivoB3 != null ? $" · porque=«{motivoB3}»" : "");
                    log($"[Plegado-B3] {notaB3}");
                    LastBendAxes = notaB3;
                }
            }
            catch (Exception ex) { log($"[Plegado-B3] sonda fallida: {ex.GetType().Name} — {ex.Message.Split('\n')[0]}"); }

            return nota;
        }
        catch (Exception ex)
        {
            log($"[Plegado] no se pudieron leer las señales de plegado: {ex.Message}");
            return "sin_señal";
        }
    }

    private static SheetMetalViewKind ClassifyKind(SheetMetalComponentDefinition smd)
    {
        try
        {
            var features = smd.Features;
            if (SafeCount(() => features.EmbossFeatures.Count) > 0 ||
                SafeCount(() => features.RibFeatures.Count) > 0)
                return SheetMetalViewKind.Complex;

            return SafeCount(() => smd.Bends.Count) > 0 ? SheetMetalViewKind.Bent : SheetMetalViewKind.Flat;
        }
        catch
        {
            return SheetMetalViewKind.Flat; // por defecto, el caso más simple (1 vista)
        }
    }

    private static int ViewCountFor(SheetMetalViewKind kind) => kind switch
    {
        SheetMetalViewKind.Flat => 1,
        SheetMetalViewKind.Bent => 2,
        _                       => 3,
    };

    private static int SafeCount(Func<int> count)
    {
        try { return count(); } catch { return 0; }
    }

    private static double SafeThicknessMm(SheetMetalComponentDefinition smd)
    {
        try { return (double)smd.Thickness.Value * 10.0; } catch { return 0; }
    }

    private static string SafeMaterialName(SheetMetalComponentDefinition smd)
    {
        try { return smd.Material?.Name ?? ""; } catch { return ""; }
    }

    /// <summary>
    /// Orientación (Frontal/Superior/Lateral) que muestra la CARA de la chapa (mayor área
    /// proyectada). Construye las 3 vistas base de sondeo, hace <c>sheet.Update()</c> y mide;
    /// luego las borra. Se usa para la vista única de una chapa plana, donde Retrieve SÍ funciona
    /// (a diferencia del flat pattern especial).
    /// </summary>
    public ViewOrientationTypeEnum ProbeFaceOrientation(Sheet sheet, _Document modelDocument)
    {
        var geometry = _inventorApp.TransientGeometry;
        var border = sheet.Border.RangeBox;
        var pt = geometry.CreatePoint2d(
            (border.MinPoint.X + border.MaxPoint.X) / 2.0, (border.MinPoint.Y + border.MaxPoint.Y) / 2.0);

        var orientations = new[]
        {
            ViewOrientationTypeEnum.kFrontViewOrientation,
            ViewOrientationTypeEnum.kTopViewOrientation,
            ViewOrientationTypeEnum.kRightViewOrientation,
        };

        var best = ViewOrientationTypeEnum.kFrontViewOrientation;
        var bestArea = -1.0;
        var temp = new List<(DrawingView View, ViewOrientationTypeEnum Orientation)>();
        try
        {
            foreach (var orientation in orientations)
            {
                try
                {
                    var v = sheet.DrawingViews.AddBaseView(
                        modelDocument, pt, 0.05, orientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
                    temp.Add((v, orientation));
                }
                catch { }
            }

            // WHY: Width/Height de una vista recién creada pueden estar sin actualizar (misma
            // clase de mentira de RangeBox que la tabla de la 26ª tanda). Se COMPROMETE la
            // geometría antes de medir el área — más lento, pero el sondeo pasa a ser fiable
            // (revisión del usuario, 32ª tanda).
            try { SheetUpdateMeter.Update(sheet); } catch { }

            foreach (var (v, orientation) in temp)
            {
                try
                {
                    var area = v.Width * v.Height;
                    if (area > bestArea) { bestArea = area; best = orientation; }
                }
                catch { }
            }
        }
        finally
        {
            foreach (var (v, _) in temp)
                try { v.Delete(); } catch { }
        }

        _log($"[SheetMetal] Chapa plana: orientación de cara = {best} (mayor área proyectada).");
        return best;
    }

    /// <summary>
    /// Vistas de chapa según la clasificación. El DESARROLLO es siempre la principal (acotada).
    ///  · Flat (1): solo el desarrollo, ocupando la hoja.
    ///  · Bent (2): desarrollo (fabricación) + isométrica plegada (montaje).
    ///  · Complex (3): desarrollo + frontal plegada (para embuticiones/nervios) + isométrica.
    /// La primera del array devuelto como "acotables" es siempre el desarrollo; en Complex también
    /// se acota la frontal plegada (donde se ven las alturas de embutición). El desarrollo se crea
    /// con <c>AddBaseView</c> + <c>SheetMetalFoldedModel=false</c> (única forma de la vista plana).
    /// </summary>
    public (DrawingView[] DimensionableViews, DrawingView[] AllViews) BuildViews(
        Sheet sheet, _Document modelDocument, double flatScale, double isoScale, SheetMetalViewKind kind,
        ViewOrientationTypeEnum faceOrientation, double? tableTopY = null,
        bool twinView = false,
        Core.Layout.PlannedViewOrientation? foldedView = null)
    {
        var geometry = _inventorApp.TransientGeometry;
        var border = sheet.Border.RangeBox;
        var margin = DrawingLayoutHelpers.OuterMarginCm + DrawingLayoutHelpers.DimensionMarginCm;
        var left   = border.MinPoint.X + margin;
        var right  = border.MaxPoint.X - margin;
        var bottom = border.MinPoint.Y + margin;
        var top    = border.MaxPoint.Y - margin;

        // Reutilización de vistas entre vueltas (plan v5 Fase 4, mismo patrón que PartGrid):
        // las supervivientes de la vuelta anterior se emparejan por NOMBRE y se reescalan/
        // recolocan en vez de recrearse (AddBaseView es de lo más caro del COM — aquí está el
        // premio real: las piezas multi-vuelta del banco son chapas). Fallback: recrear.
        var existingByName = new Dictionary<string, DrawingView>();
        if (DrawingLayoutHelpers.EnableViewReuseOnEscalation)
        {
            try
            {
                foreach (DrawingView v in sheet.DrawingViews)
                {
                    try
                    {
                        if (v.ViewType != DrawingViewTypeEnum.kDetailDrawingViewType && v.Name is string n)
                            existingByName[n] = v;
                    }
                    catch { }
                }
            }
            catch { }
        }
        var reused = 0;

        DrawingView? TryReuse(string name, double cx, double cy, double scale)
        {
            if (!existingByName.TryGetValue(name, out var survivor)) return null;
            existingByName.Remove(name);
            try
            {
                survivor.Scale = scale;
                survivor.Position = geometry.CreatePoint2d(cx, cy);
                reused++;
                return survivor;
            }
            catch (Exception ex)
            {
                _log($"[SheetMetal] '{name}': no se pudo reutilizar ({ex.Message}) — se recrea.");
                try { survivor.Delete(); } catch { }
                return null;
            }
        }

        // Supervivientes sin celda en esta vuelta (p.ej. la gemela si el layout cambia) y log.
        void FinishReuse()
        {
            foreach (var leftover in existingByName.Values)
                try { leftover.Delete(); } catch { }
            if (reused > 0)
                _log($"[SheetMetal] {reused} vista(s) reutilizadas de la vuelta anterior (reescaladas y recolocadas).");
        }

        DrawingView CreateFlat(double cx, double cy, string name = "Desarrollo")
        {
            if (TryReuse(name, cx, cy, flatScale) is DrawingView survivor) return survivor;

            var flatOptions = _inventorApp.TransientObjects.CreateNameValueMap();
            flatOptions.Add("SheetMetalFoldedModel", false);
            var v = sheet.DrawingViews.AddBaseView(
                modelDocument, geometry.CreatePoint2d(cx, cy), flatScale,
                ViewOrientationTypeEnum.kDefaultViewOrientation,
                DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle,
                "", Type.Missing, flatOptions);
            try { v.Name = name; } catch { }
            return v;
        }

        DrawingView CreateBase(string name, double cx, double cy, double scale, ViewOrientationTypeEnum orientation, DrawingViewStyleEnum style)
        {
            if (TryReuse(name, cx, cy, scale) is DrawingView survivor) return survivor;

            var v = sheet.DrawingViews.AddBaseView(
                modelDocument, geometry.CreatePoint2d(cx, cy), scale, orientation, style);
            v.Name = name;
            return v;
        }

        var cells = new List<(DrawingView View, double HalfCellW, double HalfCellH)>();
        var usable = new LayoutBox(left, right, bottom, top);

        // La GEOMETRÍA de celdas la decide el planner de Core (SheetMetalLayoutPlanner, Fase C.3,
        // con tests); las fracciones llegan de DrawingLayoutHelpers para que la base de escala
        // use los mismos números (anti-divergencia). Aquí solo se CREA (COM) y se ajusta escala.
        switch (kind)
        {
            case SheetMetalViewKind.Flat:
            {
                // Plano de UNA vista acotada: la CARA plegada (misma forma que el desarrollo en
                // una chapa plana, con Retrieve activo — el flat pattern especial devolvía 0
                // cotas) dispone de TODO el espacio salvo la esquina de la isométrica y la banda
                // de información (peticiones 2026-07-09/10). La chapa plana se queda SIEMPRE con
                // una sola vista acotada: la congestión puntual se descarga en vistas de DETALLE.
                var plan = SheetMetalLayoutPlanner.PlanFlat(
                    usable, tableTopY,
                    DrawingLayoutHelpers.SingleViewIsoWidthFraction,
                    DrawingLayoutHelpers.SingleViewIsoHeightFraction,
                    DrawingLayoutHelpers.GapCm);

                var isoView = CreateBase("Isometrica", plan.Iso.CenterX, plan.Iso.CenterY,
                    isoScale, ViewOrientationTypeEnum.kIsoTopRightViewOrientation, DrawingViewStyleEnum.kShadedDrawingViewStyle);
                var faceView = CreateBase("Desarrollo", plan.Face.CenterX, plan.Face.CenterY,
                    flatScale, faceOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);

                cells.Add((faceView, plan.Face.HalfW, plan.Face.HalfH));
                cells.Add((isoView, plan.Iso.HalfW, plan.Iso.HalfH));

                FinishReuse();
                DrawingLayoutHelpers.AdjustScalesToFit(cells, _log);
                _log("[SheetMetal] Chapa plana → vista única a espacio completo + isométrica de esquina.");
                return (new[] { faceView }, new[] { faceView, isoView });
            }

            case SheetMetalViewKind.Complex:
            {
                // 3 vistas: desarrollo (izda, grande, con la BASE por encima de la banda) +
                // ISOMÉTRICA plegada (arriba dcha) + frontal plegada (abajo dcha, acotada —
                // donde se ven las alturas de embutición).
                var plan = SheetMetalLayoutPlanner.PlanComplex(
                    usable, tableTopY,
                    DrawingLayoutHelpers.SheetMetalMainWidthFractionComplex,
                    DrawingLayoutHelpers.GapCm);

                var flatView = CreateFlat(plan.Main.CenterX, plan.Main.CenterY);
                cells.Add((flatView, plan.Main.HalfW, plan.Main.HalfH));

                var isoView = CreateBase("Isometrica", plan.Iso.CenterX, plan.Iso.CenterY,
                    isoScale, ViewOrientationTypeEnum.kIsoTopRightViewOrientation, DrawingViewStyleEnum.kShadedDrawingViewStyle);
                cells.Add((isoView, plan.Iso.HalfW, plan.Iso.HalfH));

                var frontView = CreateBase("Plegada", plan.Folded.CenterX, plan.Folded.CenterY,
                    isoScale, ViewOrientationTypeEnum.kFrontViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
                cells.Add((frontView, plan.Folded.HalfW, plan.Folded.HalfH));

                FinishReuse();
                DrawingLayoutHelpers.AdjustScalesToFit(cells, _log);
                _log("[SheetMetal] Chapa con embutición/nervio → 3 vistas: Desarrollo + Isométrica (arriba dcha) + Plegada.");
                return (new[] { flatView, frontView }, new[] { flatView, frontView, isoView });
            }

            default: // Bent
            {
                // ── 🧭 B3 (30ª entrega): vista PLEGADA exigida por eje de plegado ────────────
                // El resolutor (`BendViewSelector`) decidió la orientación cuyo perfil muestra
                // los ángulos y el `ViewAuthorityEngine` la conservó como Required — aquí SOLO
                // se materializa. El reparto es el de Complex (desarrollo grande + iso arriba
                // dcha + plegada abajo dcha, la base de escala ya usa ese peor caso) y la
                // Plegada es ACOTABLE. El gemelo no aplica: con la Plegada compuesta, el techo
                // lo rechaza en el engine antes de llegar aquí.
                if (foldedView is { } orientacionPerfil)
                {
                    var planPerfil = SheetMetalLayoutPlanner.PlanComplex(
                        usable, tableTopY,
                        DrawingLayoutHelpers.SheetMetalMainWidthFractionComplex,
                        DrawingLayoutHelpers.GapCm);

                    var flatPerfil = CreateFlat(planPerfil.Main.CenterX, planPerfil.Main.CenterY);
                    cells.Add((flatPerfil, planPerfil.Main.HalfW, planPerfil.Main.HalfH));

                    var isoPerfil = CreateBase("Isometrica", planPerfil.Iso.CenterX, planPerfil.Iso.CenterY,
                        isoScale, ViewOrientationTypeEnum.kIsoTopRightViewOrientation, DrawingViewStyleEnum.kShadedDrawingViewStyle);
                    cells.Add((isoPerfil, planPerfil.Iso.HalfW, planPerfil.Iso.HalfH));

                    var plegadaPerfil = CreateBase("Plegada", planPerfil.Folded.CenterX, planPerfil.Folded.CenterY,
                        isoScale, DrawingLayoutHelpers.ToComOrientation(orientacionPerfil),
                        DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
                    cells.Add((plegadaPerfil, planPerfil.Folded.HalfW, planPerfil.Folded.HalfH));

                    FinishReuse();
                    DrawingLayoutHelpers.AdjustScalesToFit(cells, _log);
                    _log($"[SheetMetal] Chapa plegada con vista de PERFIL exigida (B3, {orientacionPerfil}) → " +
                         "3 vistas: Desarrollo + Isométrica + Plegada acotable.");
                    return (new[] { flatPerfil, plegadaPerfil }, new[] { flatPerfil, plegadaPerfil, isoPerfil });
                }

                // 2 vistas: desarrollo (fabricación) + isométrica plegada (montaje); con la hoja
                // SATURADA (30ª tanda), desarrollo GEMELO repartiéndose cotas y radios.
                var plan = SheetMetalLayoutPlanner.PlanBent(
                    usable, tableTopY,
                    DrawingLayoutHelpers.SheetMetalMainWidthFraction,
                    DrawingLayoutHelpers.GapCm, twinView);

                var isoView = CreateBase("Isometrica", plan.Iso.CenterX, plan.Iso.CenterY,
                    isoScale, ViewOrientationTypeEnum.kIsoTopRightViewOrientation, DrawingViewStyleEnum.kShadedDrawingViewStyle);

                if (plan.TwinA is LayoutCell twinA && plan.TwinB is LayoutCell twinB)
                {
                    var flatA = CreateFlat(twinA.CenterX, twinA.CenterY);
                    cells.Add((flatA, twinA.HalfW, twinA.HalfH));

                    var flatB = CreateFlat(twinB.CenterX, twinB.CenterY, "Desarrollo B");
                    cells.Add((flatB, twinB.HalfW, twinB.HalfH));

                    cells.Add((isoView, plan.Iso.HalfW, plan.Iso.HalfH));
                    FinishReuse();
                    DrawingLayoutHelpers.AdjustScalesToFit(cells, _log);
                    _log("[SheetMetal] Chapa plegada SATURADA → desarrollo GEMELO: cotas repartidas entre dos vistas.");
                    return (new[] { flatA, flatB }, new[] { flatA, flatB, isoView });
                }

                var main = plan.Main!;
                var flatView = CreateFlat(main.Value.CenterX, main.Value.CenterY);
                cells.Add((flatView, main.Value.HalfW, main.Value.HalfH));
                cells.Add((isoView, plan.Iso.HalfW, plan.Iso.HalfH));

                FinishReuse();
                DrawingLayoutHelpers.AdjustScalesToFit(cells, _log);
                _log("[SheetMetal] Chapa plegada → 2 vistas: Desarrollo + Isométrica plegada.");
                return (new[] { flatView }, new[] { flatView, isoView });
            }
        }
    }

    /// <summary>
    /// Nota de espesor y material de la chapa — la vista de desarrollo no muestra el espesor
    /// (norma del usuario: indicar "Espesor: X mm / Material: Y"). Se coloca junto al cajetín.
    /// </summary>
    public void AddNote(Sheet sheet, SheetMetalPlan plan)
    {
        try
        {
            var lines = new List<string>();
            if (plan.ThicknessMm > 0) lines.Add($"Espesor: {plan.ThicknessMm:F1} mm");
            if (!string.IsNullOrWhiteSpace(plan.Material)) lines.Add($"Material: {plan.Material}");
            if (lines.Count == 0) return;

            // Franja inferior-izquierda, SIEMPRE dentro del borde. La colocación anterior
            // ("a la derecha del cajetín": tb.MaxPoint.X + 1) caía FUERA de la hoja — el
            // cajetín ya toca el marco derecho.
            var usable = InventorSheet.UsableRect(sheet);
            var x = usable.MinX + 0.5;
            var y = usable.MinY + 1.5;

            var placement = _inventorApp.TransientGeometry.CreatePoint2d(x, y);
            sheet.DrawingNotes.GeneralNotes.AddFitted(placement, string.Join(System.Environment.NewLine, lines), Type.Missing);
            _log($"[SheetMetal] Nota de chapa añadida: {string.Join(" / ", lines)}.");
        }
        catch (Exception ex)
        {
            _log($"[SheetMetal] No se pudo añadir la nota de espesor/material: {ex.Message}");
        }
    }
}
