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
            try { vistas.Add(sheet.DrawingViews.AddProjectedView(alzado, tg.CreatePoint2d(fx, fy - dy * s / 2 - Hueco - dz * s / 2), DrawingViewStyleEnum.kFromBaseDrawingViewStyle)); }
            catch (Exception ex) { log($"    ✗ planta: {ex.Message}"); }
            // Isométrica en el hueco libre de la derecha (entre el perfil y el borde, encima de la lista de piezas): da una idea
            // del conjunto y deja ver los componentes que tapan las tres vistas ortogonales (sus globos van en ella).
            try
            {
                var derecha = vistas.Max(v => LectorHoja.CajaVista(v).X1) + MargenGlobos;
                var hueco = new Caja(derecha, util.X1, Math.Max(cajaLista?.Y1 ?? util.Y0, cajetin?.Y1 ?? util.Y0) + 0.8, util.Y1);
                double anchoIso(double e) => (dx + dz) * 0.87 * e;
                double altoIso(double e) => (dy + (dx + dz) * 0.5) * e;
                var ei = Escalas.Where(e => e <= s).FirstOrDefault(e => anchoIso(e) + 2 * MargenGlobos <= hueco.X1 - hueco.X0 && altoIso(e) + 2 * MargenGlobos <= hueco.Y1 - hueco.Y0);
                if (ei > 0)
                    vistas.Add(sheet.DrawingViews.AddBaseView((_Document)asm, tg.CreatePoint2d(hueco.Cx, hueco.Cy), ei,
                        ViewOrientationTypeEnum.kIsoTopRightViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle));
                else log("    · sin sitio para la isométrica");
            }
            catch (Exception ex) { log($"    ✗ isométrica: {ex.Message}"); }

            // Globos
            var obstaculos = vistas.Select(v => LectorHoja.CajaVista(v)).ToList();
            if (cajaLista is Caja cl) obstaculos.Add(cl);
            if (cajetin is Caja ct) obstaculos.Add(ct);
            var anclas = new List<(int Elemento, DrawingView Vista, GeometryIntent Intent, double X, double Y)>();
            var sinGlobo = new List<string>();
            for (var i = 0; i < elementos.Count; i++)
            {
                var hecho = false;
                foreach (var v in vistas)
                {
                    foreach (var o in elementos[i].Apariciones)
                    {
                        // Curvas visibles del componente, de la más larga a la más corta. Una circunferencia no tiene punto
                        // medio ni de inicio (E-072): se prueba la siguiente.
                        var curvas = new List<(DrawingCurve C, double L)>();
                        try
                        {
                            foreach (DrawingCurve c in v.get_DrawingCurves(o))
                            {
                                double l; try { l = Math.Sqrt(Math.Pow(c.EndPoint.X - c.StartPoint.X, 2) + Math.Pow(c.EndPoint.Y - c.StartPoint.Y, 2)); } catch { l = 0; }
                                curvas.Add((c, l));
                            }
                        }
                        catch { }
                        GeometryIntent? gi = null;
                        foreach (var (c, _) in curvas.OrderByDescending(x => x.L).Take(12))
                        {
                            foreach (var intento in new object[] { PointIntentEnum.kMidPointIntent, PointIntentEnum.kStartPointIntent })
                                try { gi = sheet.CreateGeometryIntent(c, intento); var _ = gi.PointOnSheet; break; } catch { gi = null; }
                            if (gi != null) break;
                        }
                        if (gi == null) continue;
                        anclas.Add((i, v, gi, gi.PointOnSheet.X, gi.PointOnSheet.Y));
                        hecho = true; break;
                    }
                    if (hecho) break;
                }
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

            k.Note(util.X0 + 0.5, util.Y0 + 1.2, $"Escala {DrawingKit.EscalaTexto(s)}.\nPlano de conjunto generado automáticamente ({id}) — pendiente de verificación.");
            var idw = Path.Combine(dir, id + ".idw");
            k.SaveAndPdf(idw, Path.ChangeExtension(idw, ".pdf"), id, "Plano de conjunto");
            info["hoja"] = new { formato = hoja.Nombre, ancho_cm = hoja.W, alto_cm = hoja.H, cabe };
            info["escala"] = DrawingKit.EscalaTexto(s);
            info["vistas"] = vistas.Count;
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
