using System.Text;
using System.Text.Json;
using Inventor;
using Planos.Geometria;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Plano de montaje (de conjunto) de un .iam (E-114): vistas del conjunto, lista de piezas y un globo por elemento.
///  · Hoja y escala: la hoja más pequeña (A3 a A0) y la mayor escala normalizada con las que caben el alzado, la planta y el
///    perfil con margen para los globos, y la lista de piezas encima del cajetín.
///  · Vistas: alzado (base), planta debajo y perfil a la derecha, proyectadas según la norma de la plantilla.
///  · Lista de piezas de primer nivel (estructurada): un elemento por componente directo del conjunto; los subconjuntos son
///    un elemento con su propio plano de conjunto.
///  · Globos: uno por elemento, anclado en la curva visible más larga de una aparición del componente (en el alzado, o en la
///    planta o el perfil si en el alzado no se ve) y repartidos alrededor de la vista en el orden angular de sus anclajes,
///    para que las directrices no se crucen.
///  · Control propio del plano de conjunto: globos solapados o sobre una vista, la lista o el cajetín, directrices que se
///    cruzan y elementos sin globo.
/// No cambia el conjunto: lo abre sin ventana y lo cierra sin guardar.
/// </summary>
public static class PlanoConjunto
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Hojas ISO (cm, apaisadas), de menor a mayor.</summary>
    static readonly (string Nombre, DrawingSheetSizeEnum Tam, double W, double H)[] Hojas =
    {
        ("A3", DrawingSheetSizeEnum.kA3DrawingSheetSize, 42.0, 29.7), ("A2", DrawingSheetSizeEnum.kA2DrawingSheetSize, 59.4, 42.0),
        ("A1", DrawingSheetSizeEnum.kA1DrawingSheetSize, 84.1, 59.4), ("A0", DrawingSheetSizeEnum.kA0DrawingSheetSize, 118.9, 84.1),
    };
    static readonly double[] Escalas = { 2.0, 1.0, 0.5, 0.2, 0.1, 0.05, 0.02 };   // UNE-EN ISO 5455
    const double MargenGlobos = 2.2, Hueco = 2.6, AnchoLista = 18.0, DiamGlobo = 1.1;
    const int MaxNumero = 22;   // caracteres que caben en el campo del número del cajetín (E-115)

    /// <summary><c>--plano-conjunto &lt;conjunto.iam|carpeta&gt; &lt;salida&gt;</c>.</summary>
    public static void Run(Application app, string ruta, string salida, Action<string> log)
    {
        var lista = File.Exists(ruta) ? new[] { ruta } : Directory.GetFiles(ruta, "*.iam", SearchOption.TopDirectoryOnly).OrderBy(f => f).ToArray();
        foreach (var f in lista) Plano(app, Nivel(app, f, log), salida, log);
    }

    static string Limpio(string s)
    {
        var sb = new StringBuilder();
        foreach (var ch in s) sb.Append(char.IsLetterOrDigit(ch) || ch == '-' ? ch : '-');
        return sb.ToString().Trim('-');
    }

    /// <summary>
    /// Conjunto del que se hace el plano: si un conjunto solo contiene un subconjunto (un envoltorio, como el de la
    /// trituradora v2.0 de Precious Plastic), su plano tendría un único elemento; se baja a ese subconjunto, las veces que
    /// haga falta. No cierra un conjunto que ya estuviera abierto (el del usuario, en el complemento).
    /// </summary>
    public static string Nivel(Application app, string iam, Action<string> log)
    {
        for (var vuelta = 0; vuelta < 5; vuelta++)
        {
            var abierto = false;
            foreach (Document d in app.Documents) if (string.Equals(d.FullFileName, iam, StringComparison.OrdinalIgnoreCase)) abierto = true;
            var doc = (AssemblyDocument)app.Documents.Open(iam, false);
            string? sub = null;
            try
            {
                var ocs = doc.ComponentDefinition.Occurrences.Cast<ComponentOccurrence>().Where(o => !o.Suppressed).ToList();
                var archivos = ocs.Select(o => { try { return ((Document)o.Definition.Document).FullFileName; } catch { return null; } }).Distinct().ToList();
                if (ocs.Count == 1 && ocs[0].DefinitionDocumentType == DocumentTypeEnum.kAssemblyDocumentObject && archivos[0] != null) sub = archivos[0];
            }
            finally { if (!abierto) try { doc.Close(true); } catch { } }
            if (sub == null) return iam;
            log($"    {Path.GetFileName(iam)} solo contiene el subconjunto {Path.GetFileName(sub)}: se hace su plano");
            iam = sub;
        }
        return iam;
    }

    public static Dictionary<string, object?> Plano(Application app, string iam, string outRoot, Action<string> log, bool cerrarConjunto = true)
    {
        var inicio = DateTime.Now;
        var id = "CONJ-" + Limpio(Path.GetFileNameWithoutExtension(iam));
        var dir = Path.Combine(outRoot, id); Directory.CreateDirectory(dir);
        var info = new Dictionary<string, object?> { ["id"] = id, ["origen"] = iam, ["generador"] = Batch.Version, ["fecha"] = DateTime.Now.ToString("s") };
        log($"{id} ← {iam}");
        AssemblyDocument? asm = null; DrawingKit? k = null;
        bool silencio = app.SilentOperation; app.SilentOperation = true;
        try
        {
            asm = (AssemblyDocument)app.Documents.Open(iam, false);
            var cd = asm.ComponentDefinition;
            // Elementos de la lista de primer nivel: componentes directos, agrupados por su archivo.
            var elementos = new List<(string Archivo, List<ComponentOccurrence> Apariciones)>();
            foreach (ComponentOccurrence o in cd.Occurrences)
            {
                if (o.Suppressed) continue;
                string arch; try { arch = ((Document)o.Definition.Document).FullFileName; } catch { continue; }
                var e = elementos.FindIndex(x => string.Equals(x.Archivo, arch, StringComparison.OrdinalIgnoreCase));
                if (e < 0) elementos.Add((arch, new List<ComponentOccurrence> { o })); else elementos[e].Apariciones.Add(o);
            }
            var rb = cd.RangeBox;
            double dx = rb.MaxPoint.X - rb.MinPoint.X, dy = rb.MaxPoint.Y - rb.MinPoint.Y, dz = rb.MaxPoint.Z - rb.MinPoint.Z;   // cm
            log($"    {elementos.Count} elementos de primer nivel · caja {dx * 10:0}×{dy * 10:0}×{dz * 10:0} mm");

            // Hoja, lista de piezas y escala. La lista se crea primero (desde el conjunto) y se mide: va a la derecha, sobre el
            // cajetín. Las vistas (alzado dx × dy, perfil a la derecha dz × dy y planta debajo dx × dz, con margen para los
            // globos) van en el mayor hueco libre: a la izquierda de la lista o encima de ella. Se pasa a una hoja mayor si la
            // lista no cabe o si la escala bajaría de 1:10.
            k = new DrawingKit(app, log);
            var sheet = k.Sheet;
            var tg = app.TransientGeometry;
            PartsList? pl = null; Caja? cajaLista = null; var filasLista = 0;
            var util = LectorHoja.BordeUtil(sheet); Caja? cajetin = null;
            (string Nombre, DrawingSheetSizeEnum Tam, double W, double H) hoja = Hojas[0]; double s = Escalas[^1]; var cabe = false;
            Caja region = util;
            for (var ih = 0; ih < Hojas.Length; ih++)
            {
                hoja = Hojas[ih];
                if (ih > 0) try { sheet.Size = hoja.Tam; } catch (Exception ex) { log($"    ✗ tamaño de hoja {hoja.Nombre}: {ex.Message}"); }
                try { sheet.Update(); } catch { }
                util = LectorHoja.BordeUtil(sheet);
                cajetin = null; try { cajetin = LectorHoja.Caja(sheet.TitleBlock.RangeBox); } catch { }
                try
                {
                    pl ??= sheet.PartsLists.Add(asm, tg.CreatePoint2d(util.X1 - AnchoLista, util.Y1), PartsListLevelEnum.kStructured);
                    var r = LectorHoja.Caja(pl.RangeBox);
                    var techo = (cajetin?.Y1 ?? util.Y0) + 0.4;   // la lista se apoya sobre el cajetín
                    pl.Position = tg.CreatePoint2d(pl.Position.X + (util.X1 - r.X1), pl.Position.Y + (techo - r.Y0));
                    cajaLista = LectorHoja.Caja(pl.RangeBox);
                    filasLista = pl.PartsListRows.Count;
                }
                catch (Exception ex) { log($"    ✗ lista de piezas: {ex.Message}"); }
                if (cajaLista is Caja cl0 && cl0.Y1 > util.Y1 && ih < Hojas.Length - 1) continue;   // la lista no cabe
                var arriba = Math.Max(cajaLista?.Y1 ?? 0, cajetin?.Y1 ?? 0) + 0.8;
                var regiones = new[]
                {
                    new Caja(util.X0, (cajaLista?.X0 ?? cajetin?.X0 ?? util.X1) - 0.8, util.Y0 + 2.2, util.Y1),   // a la izquierda
                    new Caja(util.X0, util.X1, Math.Max(arriba, util.Y0 + 2.2), util.Y1),                        // encima
                };
                double mejor = 0; Caja mejorRegion = regiones[0];
                foreach (var rg in regiones)
                    foreach (var e in Escalas)
                    {
                        var w = 2 * MargenGlobos + dx * e + Hueco + dz * e; var hh = 2 * MargenGlobos + dy * e + Hueco + dz * e;
                        if (w <= rg.X1 - rg.X0 && hh <= rg.Y1 - rg.Y0) { if (e > mejor) { mejor = e; mejorRegion = rg; } break; }
                    }
                cabe = mejor > 0;
                s = cabe ? mejor : Escalas[^1]; region = cabe ? mejorRegion : regiones[0];
                if (cabe && s >= 0.1) break;
            }
            if (!cabe) log($"    ⚠ el conjunto no cabe ni en {hoja.Nombre} a {DrawingKit.EscalaTexto(s)}");
            log($"    hoja {hoja.Nombre} · escala {DrawingKit.EscalaTexto(s)} · lista de piezas de {filasLista} filas");

            // Vistas
            double fx = region.X0 + MargenGlobos + dx * s / 2, fy = region.Y1 - MargenGlobos - dy * s / 2;
            var alzado = sheet.DrawingViews.AddBaseView((_Document)asm, tg.CreatePoint2d(fx, fy), s,
                ViewOrientationTypeEnum.kFrontViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
            var vistas = new List<DrawingView> { alzado };
            try { vistas.Add(sheet.DrawingViews.AddProjectedView(alzado, tg.CreatePoint2d(fx + dx * s / 2 + Hueco + dz * s / 2, fy), DrawingViewStyleEnum.kFromBaseDrawingViewStyle)); }
            catch (Exception ex) { log($"    ✗ perfil: {ex.Message}"); }
            var posPlanta = tg.CreatePoint2d(fx, fy - dy * s / 2 - Hueco - dz * s / 2);
            DrawingView? planta = null;
            try { planta = sheet.DrawingViews.AddProjectedView(alzado, posPlanta, DrawingViewStyleEnum.kFromBaseDrawingViewStyle); vistas.Add(planta); }
            catch (Exception ex) { log($"    ✗ planta: {ex.Message}"); }
            // Isométrica en el mayor hueco libre de la hoja: da una idea del conjunto y deja ver los componentes que tapan las
            // tres vistas ortogonales (sus globos van en ella). Hasta E-114 solo se probaba el hueco a la derecha del perfil,
            // encima de la lista de piezas, y con una lista alta no cabía (trituradora Pro); ahora se busca en toda la hoja
            // (E-115), fuera de los anillos de globos de las otras vistas, de la lista, del cajetín y de la franja de la nota.
            try
            {
                double anchoIso(double e) => (dx + dz) * 0.87 * e;
                double altoIso(double e) => (dy + (dx + dz) * 0.5) * e;
                var ocupadas = vistas.Select(v => LectorHoja.CajaVista(v).Ampliar(MargenGlobos)).ToList();
                if (cajaLista is Caja l0) ocupadas.Add(l0.Ampliar(0.4));
                if (cajetin is Caja c0) ocupadas.Add(c0.Ampliar(0.4));
                ocupadas.Add(new Caja(util.X0, cajetin?.X0 ?? util.X1, util.Y0, util.Y0 + 2.2));
                var libre = Huecos.MejorPara(util, ocupadas, anchoIso(s) + 2 * MargenGlobos, altoIso(s) + 2 * MargenGlobos);
                var hueco = libre?.Hueco ?? new Caja(0, 0, 0, 0);
                var ei = Escalas.Where(e => e <= s).FirstOrDefault(e => anchoIso(e) + 2 * MargenGlobos <= hueco.X1 - hueco.X0 && altoIso(e) + 2 * MargenGlobos <= hueco.Y1 - hueco.Y0);
                if (ei > 0)
                    vistas.Add(sheet.DrawingViews.AddBaseView((_Document)asm, tg.CreatePoint2d(hueco.Cx, hueco.Cy), ei,
                        ViewOrientationTypeEnum.kIsoTopRightViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle));
                else log("    · sin sitio para la isométrica");
            }
            catch (Exception ex) { log($"    ✗ isométrica: {ex.Message}"); }

            // Corte para los componentes ocultos (E-115). Un elemento sin ninguna curva visible en las vistas (tuercas tras una
            // chapa, un acoplamiento dentro de su tapa) no puede llevar globo. La planta se sustituye entonces por el corte
            // A-A, por el plano horizontal del alzado que atraviesa más elementos ocultos.
            int Curvas(DrawingView v, List<ComponentOccurrence> ap) { var n = 0; foreach (var o in ap.Take(8)) try { n += v.get_DrawingCurves(o).Count; } catch { } return n; }
            var ocultos = Enumerable.Range(0, elementos.Count).Where(i => vistas.All(v => Curvas(v, elementos[i].Apariciones) == 0)).ToList();
            string? corte = null; var tramosCorte = new List<Caja>();
            if (ocultos.Count > 0 && planta != null)
            {
                // Altura del corte en la hoja: la que pasa más cerca del centro de los elementos ocultos (Cortes.MejorAltura).
                List<(int Elemento, double Y0, double Y1)> Rangos(IEnumerable<int> cuales)
                {
                    var rangos = new List<(int Elemento, double Y0, double Y1)>();
                    foreach (var i in cuales)
                        foreach (var o in elementos[i].Apariciones.Take(8))
                            try
                            {
                                var b = o.RangeBox; double y0 = double.MaxValue, y1 = double.MinValue;
                                foreach (var x in new[] { b.MinPoint.X, b.MaxPoint.X })
                                    foreach (var y in new[] { b.MinPoint.Y, b.MaxPoint.Y })
                                        foreach (var z in new[] { b.MinPoint.Z, b.MaxPoint.Z })
                                        { var p = alzado.ModelToSheetSpace(tg.CreatePoint(x, y, z)); y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Y); }
                                rangos.Add((i, y0, y1));
                            }
                            catch { }
                    return rangos;
                }
                var ca = LectorHoja.CajaVista(alzado); var yA = double.NaN;
                if (Cortes.MejorAltura(Rangos(ocultos), ca.Y0, ca.Y1) is double yc)
                {
                    try
                    {
                        planta.Delete(); vistas.Remove(planta);
                        var vc = k.Section(alzado, tg.CreatePoint2d(ca.X0 - 0.5, yc), tg.CreatePoint2d(ca.X1 + 0.5, yc), posPlanta, "A")
                            ?? throw new InvalidOperationException("Inventor rechaza el corte");
                        try { vc.StandardPartsSectionBehavior = StandardPartsSectionBehaviorEnum.kNeverSectionStandardParts; } catch { }
                        vistas.Insert(Math.Min(2, vistas.Count), vc); corte = "A-A"; yA = yc;
                        // Las flechas y letras del corte, a los lados del alzado: los globos no van encima.
                        tramosCorte.Add(new Caja(ca.X0 - 1.6, ca.X0 + 0.2, yc - 1.2, yc + 1.2));
                        tramosCorte.Add(new Caja(ca.X1 - 0.2, ca.X1 + 1.6, yc - 1.2, yc + 1.2));
                        var vistos = ocultos.Count(i => Curvas(vc, elementos[i].Apariciones) > 0);
                        log($"    corte A-A en lugar de la planta: se ven {vistos} de {ocultos.Count} elementos ocultos");
                    }
                    catch (Exception ex)
                    {
                        log($"    ✗ corte para los ocultos: {ex.Message}");
                        if (!vistas.Any(v => v.ViewType == DrawingViewTypeEnum.kSectionDrawingViewType))
                            try { vistas.Insert(Math.Min(2, vistas.Count), sheet.DrawingViews.AddProjectedView(alzado, posPlanta, DrawingViewStyleEnum.kFromBaseDrawingViewStyle)); } catch { }
                    }
                }
                // Segundo corte, B-B, para los que siguen ocultos (en la trituradora Pro, el corte por el eje del acoplamiento
                // deja tapadas las tuercas de su soporte). Va en el mayor hueco libre, sin alinear con el alzado.
                var restantes = corte == null ? new List<int>() : ocultos.Where(i => vistas.All(v => Curvas(v, elementos[i].Apariciones) == 0)).ToList();
                if (restantes.Count > 0 && Cortes.MejorAltura(Rangos(restantes), ca.Y0, ca.Y1) is double yb && !(Math.Abs(yb - yA) <= 0.3))
                {
                    var ocupadas = vistas.Select(v => LectorHoja.CajaVista(v).Ampliar(MargenGlobos)).Concat(tramosCorte).ToList();
                    if (cajaLista is Caja l1) ocupadas.Add(l1.Ampliar(0.4));
                    if (cajetin is Caja c1) ocupadas.Add(c1.Ampliar(0.4));
                    ocupadas.Add(new Caja(util.X0, cajetin?.X0 ?? util.X1, util.Y0, util.Y0 + 2.2));
                    var libreB = Huecos.MejorPara(util, ocupadas, dx * s + 2 * MargenGlobos, dz * s + 2 * MargenGlobos + 1.0);
                    if (libreB is { Factor: < 1 } lb)
                        log($"    · hueco mayor para el corte B-B: {lb.Hueco.Ancho:0.0}×{lb.Hueco.Alto:0.0} cm; hace falta {dx * s + 2 * MargenGlobos:0.0}×{dz * s + 2 * MargenGlobos + 1.0:0.0}");
                    if (libreB is { Factor: >= 1 } hb
                        && k.Section(alzado, tg.CreatePoint2d(ca.X0 - 0.5, yb), tg.CreatePoint2d(ca.X1 + 0.5, yb), tg.CreatePoint2d(hb.Hueco.Cx, hb.Hueco.Cy + 0.5), "B") is DrawingView vb)
                    {
                        try { vb.StandardPartsSectionBehavior = StandardPartsSectionBehaviorEnum.kNeverSectionStandardParts; } catch { }
                        vistas.Add(vb); corte = "A-A, B-B";
                        tramosCorte.Add(new Caja(ca.X0 - 1.6, ca.X0 + 0.2, yb - 1.2, yb + 1.2));
                        tramosCorte.Add(new Caja(ca.X1 - 0.2, ca.X1 + 1.6, yb - 1.2, yb + 1.2));
                        log($"    corte B-B en el hueco libre: se ven {restantes.Count(i => Curvas(vb, elementos[i].Apariciones) > 0)} de {restantes.Count} elementos que seguían ocultos");
                    }
                    else log($"    · sin sitio para el corte B-B de {restantes.Count} elementos que siguen ocultos");
                }
            }

            // Nota en la franja inferior izquierda, en líneas cortas y apoyada en el borde útil: en una línea, la del
            // conjunto del NIST se metía en el cajetín (E-115).
            var nota = k.Note(util.X0 + 0.5, util.Y0 + 2.0, $"Escala {DrawingKit.EscalaTexto(s)}.\nPlano de conjunto generado automáticamente,\npendiente de verificación ({id}).");
            Caja? cajaNota = null;
            if (nota != null)
                try
                {
                    var r = LectorHoja.Caja(nota.RangeBox);
                    nota.Position = tg.CreatePoint2d(nota.Position.X + (util.X0 + 0.5 - r.X0), nota.Position.Y + (util.Y0 + 0.3 - r.Y0));
                    cajaNota = LectorHoja.Caja(nota.RangeBox);
                }
                catch (Exception ex) { log($"    ✗ posición de la nota: {ex.Message}"); }

            // Globos
            var obstaculos = vistas.Select(v => LectorHoja.CajaVista(v)).ToList();
            if (cajaLista is Caja cl) obstaculos.Add(cl);
            if (cajetin is Caja ct) obstaculos.Add(ct);
            if (cajaNota is Caja cn0) obstaculos.Add(cn0);   // los globos no van sobre la nota
            obstaculos.AddRange(tramosCorte);
            var anclas = new List<(int Elemento, DrawingView Vista, GeometryIntent Intent, double X, double Y)>();
            var sinGlobo = new List<string>();
            for (var i = 0; i < elementos.Count; i++)
            {
                // El globo va en la vista en la que el componente se ve mejor: la de su curva visible más larga en la hoja
                // (E-115). Con la primera vista en la que se veía, el globo de la caja del NIST apuntaba a una
                // circunferencia que asomaba por un taladro de la placa.
                (DrawingView Vista, GeometryIntent Intent, double L)? mejor = null;
                foreach (var v in vistas)
                    foreach (var o in elementos[i].Apariciones.Take(8))
                    {
                        // Curvas visibles del componente, de la más larga a la más corta. Una circunferencia no tiene punto
                        // medio ni de inicio (E-072): se prueba la siguiente.
                        var curvas = new List<(DrawingCurve C, double L)>();
                        try
                        {
                            foreach (DrawingCurve c in v.get_DrawingCurves(o))
                            {
                                // Sin pedir los extremos a las circunferencias y elipses completas, que no tienen y lanzan una
                                // excepción cada una (con la búsqueda en todas las vistas, el plano del NIST pasaba de 2 a 50 s).
                                var tipo = c.ProjectedCurveType;
                                if (tipo == Curve2dTypeEnum.kCircleCurve2d || tipo == Curve2dTypeEnum.kEllipseFullCurve2d) continue;
                                double l; try { Point2d a = c.StartPoint, b = c.EndPoint; l = Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Y - a.Y, 2)); } catch { l = 0; }
                                curvas.Add((c, l));
                            }
                        }
                        catch { }
                        foreach (var (c, l) in curvas.OrderByDescending(x => x.L).Take(12))
                        {
                            if (mejor is { } m0 && l <= m0.L) break;
                            GeometryIntent? gi = null;
                            foreach (var intento in new object[] { PointIntentEnum.kMidPointIntent, PointIntentEnum.kStartPointIntent })
                                try { gi = sheet.CreateGeometryIntent(c, intento); var _ = gi.PointOnSheet; break; } catch { gi = null; }
                            if (gi != null) { mejor = (v, gi, l); break; }
                        }
                    }
                var hecho = mejor is not null;
                if (mejor is { } m) anclas.Add((i, m.Vista, m.Intent, m.Intent.PointOnSheet.X, m.Intent.PointOnSheet.Y));
                if (!hecho)
                {
                    sinGlobo.Add(Path.GetFileName(elementos[i].Archivo));
                    var cuenta = vistas.Select(v => { var n = 0; foreach (var o in elementos[i].Apariciones) try { n += v.get_DrawingCurves(o).Count; } catch { } return n; });
                    log($"    · sin globo: {Path.GetFileName(elementos[i].Archivo)} (curvas visibles por vista: {string.Join(", ", cuenta)})");
                }
            }
            var globos = new List<(Caja Caja, Segmento Directriz)>();
            foreach (var grupo in anclas.GroupBy(a => a.Vista))
            {
                var lista = grupo.ToList();
                bool Libre(Caja c) => c.Dentro(util) && !obstaculos.Any(ob => c.Toca(ob)) && !globos.Any(g => c.Toca(g.Caja, 0.1));
                var pos = Globos.Repartir(LectorHoja.CajaVista(grupo.Key), MargenGlobos * 0.6, lista.Select(a => (a.X, a.Y)).ToList(), DiamGlobo, Libre);
                for (var j = 0; j < lista.Count; j++)
                {
                    var (bx, by) = pos[j]; var a = lista[j];
                    try
                    {
                        var col = app.TransientObjects.CreateObjectCollection();
                        col.Add(tg.CreatePoint2d(bx, by)); col.Add(a.Intent);
                        sheet.Balloons.Add(col);
                        globos.Add((new Caja(bx - DiamGlobo / 2, bx + DiamGlobo / 2, by - DiamGlobo / 2, by + DiamGlobo / 2), new Segmento(bx, by, a.X, a.Y)));
                    }
                    catch (Exception ex) { log($"    ✗ globo del elemento {a.Elemento + 1}: {ex.Message}"); sinGlobo.Add(Path.GetFileName(elementos[a.Elemento].Archivo)); }
                }
            }

            // Control del plano de conjunto
            var errores = new List<string>(); var avisos = new List<string>();
            if (cajaNota is Caja cn && (obstaculos.Any(ob => ob != cn && cn.Toca(ob)) || globos.Any(g => cn.Toca(g.Caja)) || !cn.Dentro(util)))
                errores.Add("Error/nota-sobre-otra-cosa: la nota pisa una vista, la lista de piezas, el cajetín o un globo, o se sale del borde útil.");
            for (var i = 0; i < globos.Count; i++)
            {
                if (!globos[i].Caja.Dentro(util)) errores.Add($"Error/globo-fuera-de-hoja: el globo {i + 1} queda fuera del borde útil.");
                if (obstaculos.Any(ob => globos[i].Caja.Toca(ob))) errores.Add($"Error/globo-sobre-vista: el globo {i + 1} pisa una vista, la lista de piezas o el cajetín.");
                for (var j = i + 1; j < globos.Count; j++)
                {
                    if (globos[i].Caja.Toca(globos[j].Caja)) errores.Add($"Error/globos-solapados: los globos {i + 1} y {j + 1} se solapan.");
                    if (Globos.SeCruzan(globos[i].Directriz, globos[j].Directriz)) avisos.Add($"Aviso/directrices-cruzadas: las directrices de los globos {i + 1} y {j + 1} se cruzan.");
                }
            }
            foreach (var n in sinGlobo) errores.Add($"Error/elemento-sin-globo: {n} no tiene globo (no se ve en ninguna vista).");
            foreach (var v in vistas)
                try { if (!LectorHoja.CajaVista(v).Ampliar(-0.1).Dentro(LectorHoja.Caja(sheet.Border.RangeBox))) errores.Add($"Error/vista-fuera-de-hoja: la vista {v.Name} se sale del marco."); } catch { }
            var puntuacion = Math.Max(0, 100 - Control.PesoError * errores.Count - Control.PesoAviso * avisos.Count);
            log($"    control del plano de conjunto: {puntuacion}/100 ({errores.Count} errores, {avisos.Count} avisos) · {globos.Count} globos de {elementos.Count} elementos");
            foreach (var x in errores.Concat(avisos).Take(6)) log($"      · {x}");

            var idw = Path.Combine(dir, id + ".idw");
            // Número del plano en el cajetín: el número de pieza del conjunto, como haría el delineante, si cabe; si no, el
            // identificador recortado. Con el identificador entero, el de la trituradora Pro se salía del cajetín (E-115).
            var numero = id;
            try
            {
                var pn = Convert.ToString(((Document)asm).PropertySets["Design Tracking Properties"]["Part Number"].Value)?.Trim();
                if (!string.IsNullOrEmpty(pn) && pn.Length <= MaxNumero) numero = pn;
            }
            catch { }
            if (numero.Length > MaxNumero) numero = numero[..MaxNumero].TrimEnd('-');
            info["numero"] = numero;
            k.SaveAndPdf(idw, Path.ChangeExtension(idw, ".pdf"), numero, "Plano de conjunto");
            info["hoja"] = new { formato = hoja.Nombre, ancho_cm = hoja.W, alto_cm = hoja.H, cabe };
            info["escala"] = DrawingKit.EscalaTexto(s);
            info["vistas"] = vistas.Count;
            info["corte"] = corte;
            info["elementos"] = elementos.Count;
            info["filas_lista"] = filasLista;
            info["globos"] = globos.Count;
            info["sin_globo"] = sinGlobo;
            info["control"] = new { Puntuacion = puntuacion, Errores = errores.Count, Avisos = avisos.Count, Incidencias = errores.Concat(avisos).ToList() };
            info["plano"] = idw;
            info["estado"] = errores.Count == 0 ? "ok" : "con errores";
        }
        catch (Exception ex)
        {
            info["estado"] = "error"; info["error"] = ex.Message;
            log($"  ✗ {ex.GetType().Name}: {ex.Message} @ {ex.StackTrace?.Split('\n').FirstOrDefault(x => x.Contains("SyntheticGen"))?.Trim()}");
        }
        finally
        {
            info["segundos"] = Math.Round((DateTime.Now - inicio).TotalSeconds, 1);
            File.WriteAllText(Path.Combine(dir, "conjunto.json"), JsonSerializer.Serialize(info, Json), new UTF8Encoding(false));
            try { k?.Doc.Close(true); } catch { }
            if (cerrarConjunto) try { asm?.Close(true); } catch { }
            app.SilentOperation = silencio;
            Inv.Liberar(app);
        }
        return info;
    }
}
