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

    /// <summary>
    /// Quita de cada corte las piezas que no se cortan a lo largo (E-119). Una pieza de Content Center ya la deja fuera
    /// <see cref="StandardPartsSectionBehaviorEnum.kNeverSectionStandardParts"/>, y una con «no participar en los cortes» en su
    /// documento ya no se corta. Para las demás (tornillería importada de un STEP, por ejemplo), la API no tiene la
    /// participación de cada componente: se hace como a mano, desde el navegador del plano (comando
    /// «AllowNoneParticipation»), sin tocar los archivos del cliente. Solo en los cortes longitudinales: los que contienen
    /// el eje de la pieza (el lado largo de su caja si es alargada, o su espesor si es plana) y la atraviesan. Hace falta
    /// abrir una ventana del plano: el navegador no selecciona en un documento oculto. Devuelve lo que se ha quitado.
    /// </summary>
    static List<string> NoCortarALoLargo(Application app, DrawingKit k, DrawingView alzado, List<(DrawingView Vista, double Y)> cortes,
        List<(string Archivo, List<ComponentOccurrence> Apariciones)> elementos, Action<string> log)
    {
        var hechos = new List<string>();
        // Dirección del modelo que va a lo alto de la hoja en el alzado: la normal de los cortes horizontales.
        double[] m = new double[16];
        try { alzado.ModelToSheetTransform.GetMatrixData(ref m); } catch { return hechos; }
        var norma = Math.Sqrt(m[4] * m[4] + m[5] * m[5] + m[6] * m[6]);
        if (norma < 1e-9) return hechos;
        double nx = m[4] / norma, ny = m[5] / norma, nz = m[6] / norma;
        var candidatas = new List<(ComponentOccurrence O, double Y0, double Y1)>();
        foreach (var (archivo, apariciones) in elementos)
        {
            var o0 = apariciones[0];
            string texto = Path.GetFileNameWithoutExtension(archivo);
            try
            {
                var d = (Document)o0.Definition.Document;
                texto += " " + d.PropertySets["Design Tracking Properties"]["Part Number"].Value + " " + d.PropertySets["Design Tracking Properties"]["Description"].Value;
                if (d is PartDocument pd && (pd.ComponentDefinition.IsContentMember || !pd.ModelingSettings.AllowSectioningThruPart)) continue;
            }
            catch { }
            if (!Cortes.NoSeCorta(texto)) continue;
            foreach (var o in apariciones)
                try
                {
                    double[] mn = new double[3], mx = new double[3];
                    o.RangeBox.GetBoxData(ref mn, ref mx);
                    if (!Cortes.Longitudinal(mx[0] - mn[0], mx[1] - mn[1], mx[2] - mn[2], nx, ny, nz)) continue;   // corte transversal: se raya
                    double y0 = double.MaxValue, y1 = double.MinValue;
                    for (var c = 0; c < 8; c++)
                    {
                        double px = (c & 1) == 0 ? mn[0] : mx[0], py = (c & 2) == 0 ? mn[1] : mx[1], pz = (c & 4) == 0 ? mn[2] : mx[2];
                        var sy = m[4] * px + m[5] * py + m[6] * pz + m[7];
                        y0 = Math.Min(y0, sy); y1 = Math.Max(y1, sy);
                    }
                    candidatas.Add((o, y0, y1));
                }
                catch { }
        }
        var porCorte = cortes.Select(c => (c.Vista, Piezas: candidatas.Where(x => x.Y0 < c.Y && c.Y < x.Y1).Select(x => x.O).ToList())).Where(c => c.Piezas.Count > 0).ToList();
        if (porCorte.Count == 0) return hechos;
        ControlDefinition? ninguna = null;
        try { ninguna = app.CommandManager.ControlDefinitions["AllowNoneParticipation"]; } catch { }
        if (ninguna == null) { log("    · no está el comando de participación en el corte: la tornillería se corta"); return hechos; }
        try { if (k.Doc.Views.Count == 0) k.Doc.Views.Add(); k.Doc.Activate(); }
        catch (Exception ex) { log($"    · no se pudo abrir el plano para quitar piezas del corte ({ex.Message})"); return hechos; }
        // El navegador del plano: hojas → vistas (las proyectadas y los cortes cuelgan de su vista madre) → el conjunto →
        // sus componentes. Se recorren solo las hojas y las vistas, y bajo el corte un nivel de componentes: recorrer el
        // árbol entero por cada pieza tardaba 10 minutos con la trituradora Pro.
        BrowserNode? BuscarVista(BrowserNode nodo, string nombre, int prof)
        {
            if (prof > 6) return null;
            foreach (BrowserNode h in nodo.BrowserNodes)
            {
                object? nativo = null; try { nativo = h.NativeObject; } catch { }
                if (nativo is DrawingView dv) { if (dv.Name == nombre) return h; }
                else if (nativo is not Sheet) continue;
                var r = BuscarVista(h, nombre, prof + 1); if (r != null) return r;
            }
            return null;
        }
        BrowserPane panel;
        try { panel = k.Doc.BrowserPanes["Model"]; } catch { panel = k.Doc.BrowserPanes.ActivePane; }
        foreach (var (vista, piezas) in porCorte)
        {
            var nodoVista = BuscarVista(panel.TopNode, vista.Name, 0);
            if (nodoVista == null) continue;
            var nodos = new Dictionary<string, BrowserNode>();
            try
            {
                nodoVista.Expanded = true;
                foreach (BrowserNode doc in nodoVista.BrowserNodes)
                {
                    object? nd = null; try { nd = doc.NativeObject; } catch { }
                    if (nd is DrawingView) continue;   // una vista hija, no el conjunto
                    doc.Expanded = true;
                    foreach (BrowserNode h in doc.BrowserNodes)
                        try { if (h.NativeObject is ComponentOccurrence c) nodos[c.Name] = h; } catch { }
                }
            }
            catch { }
            foreach (var o in piezas)
            {
                var nombre = o.Name;
                if (!nodos.TryGetValue(nombre, out var nodo)) continue;
                try
                {
                    k.Doc.SelectSet.Clear();
                    try { nodo.EnsureVisible(); } catch { }
                    nodo.DoSelect();
                    if (k.Doc.SelectSet.Count == 0) continue;
                    ninguna.Execute();
                    hechos.Add($"{vista.Name}: {nombre}");
                }
                catch (Exception ex) { log($"    · {nombre}: no se pudo quitar del corte ({ex.Message})"); }
            }
        }
        try { k.Doc.SelectSet.Clear(); k.Doc.Update(); } catch { }
        if (hechos.Count > 0) log($"    sin cortar a lo largo (tornillería, pasadores, ejes): {hechos.Count} apariciones");
        return hechos;
    }

    public static Dictionary<string, object?> Plano(Application app, string iam, string outRoot, Action<string> log, bool cerrarConjunto = true)
    {
        var inicio = DateTime.Now;
        // Segundos por fase (E-116): para saber dónde se va el tiempo de los conjuntos grandes.
        var reloj = System.Diagnostics.Stopwatch.StartNew(); var tiempos = new Dictionary<string, double>();
        void Marca(string fase) { tiempos[fase] = Math.Round(reloj.Elapsed.TotalSeconds, 1); reloj.Restart(); }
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

            Marca("abrir_hoja_lista");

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

            Marca("vistas");

            // Corte para los componentes ocultos (E-115). Un elemento sin ninguna curva visible en las vistas (tuercas tras una
            // chapa, un acoplamiento dentro de su tapa) no puede llevar globo. La planta se sustituye entonces por el corte
            // A-A, por el plano horizontal del alzado que atraviesa más elementos ocultos.
            int Curvas(DrawingView v, List<ComponentOccurrence> ap) { var n = 0; foreach (var o in ap.Take(8)) try { n += v.get_DrawingCurves(o).Count; } catch { } return n; }
            var ocultos = Enumerable.Range(0, elementos.Count).Where(i => vistas.All(v => Curvas(v, elementos[i].Apariciones) == 0)).ToList();
            string? corte = null; var tramosCorte = new List<Caja>();
            var cortes = new List<(DrawingView Vista, double Y)>();   // vista en corte y altura de su línea en la hoja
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
                        vistas.Insert(Math.Min(2, vistas.Count), vc); corte = "A-A"; yA = yc; cortes.Add((vc, yc));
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
                    // La designación «B-B» va 0,6 cm por debajo del corte, dentro del margen de sus globos: no pide más alto
                    // (con 1 cm de más, en la trituradora Pro faltaban 0,4 cm, E-116).
                    var libreB = Huecos.MejorPara(util, ocupadas, dx * s + 2 * MargenGlobos, dz * s + 2 * MargenGlobos);
                    if (libreB is { Factor: < 1 } lb)
                        log($"    · hueco mayor para el corte B-B: {lb.Hueco.Ancho:0.0}×{lb.Hueco.Alto:0.0} cm; hace falta {dx * s + 2 * MargenGlobos:0.0}×{dz * s + 2 * MargenGlobos:0.0}");
                    // Si la línea B queda cerca de la A, se alarga más por los dos lados para que sus flechas y letras no se
                    // apilen con las de la A (en la trituradora Pro quedaban a 0,75 cm, E-116).
                    var largoB = Math.Abs(yb - yA) < 1.5 ? 1.5 : 0.5;
                    if (libreB is { Factor: >= 1 } hb
                        && k.Section(alzado, tg.CreatePoint2d(ca.X0 - largoB, yb), tg.CreatePoint2d(ca.X1 + largoB, yb), tg.CreatePoint2d(hb.Hueco.Cx, hb.Hueco.Cy), "B") is DrawingView vb)
                    {
                        try { vb.StandardPartsSectionBehavior = StandardPartsSectionBehaviorEnum.kNeverSectionStandardParts; } catch { }
                        vistas.Add(vb); corte = "A-A, B-B"; cortes.Add((vb, yb));
                        tramosCorte.Add(new Caja(ca.X0 - largoB - 1.1, ca.X0 + 0.2, yb - 1.2, yb + 1.2));
                        tramosCorte.Add(new Caja(ca.X1 - 0.2, ca.X1 + largoB + 1.1, yb - 1.2, yb + 1.2));
                        log($"    corte B-B en el hueco libre: se ven {restantes.Count(i => Curvas(vb, elementos[i].Apariciones) > 0)} de {restantes.Count} elementos que seguían ocultos");
                    }
                    else log($"    · sin sitio para el corte B-B de {restantes.Count} elementos que siguen ocultos");
                }
            }

            // Tornillería, pasadores, chavetas y ejes no se cortan a lo largo (UNE-EN ISO 128-3, E-119).
            if (cortes.Count > 0) info["sin_cortar"] = NoCortarALoLargo(app, k, alzado, cortes, elementos, log);
            Marca("ocultos_y_corte");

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
            // Diagonal de la caja de una aparición proyectada en una vista (cm de hoja): ninguna curva visible del componente
            // en esa vista puede ser más larga (E-116). La matriz de cada vista y la caja de cada aparición se piden una vez y
            // la proyección se calcula aquí; la primera se contrasta con ModelToSheetSpace y, si no coincide, se usa este.
            var matrices = new Dictionary<DrawingView, double[]?>();
            var cajas3d = new Dictionary<ComponentOccurrence, (double[] Min, double[] Max)?>();
            bool? matrizFiable = null;
            // Largo de una curva (cuerda entre sus extremos) con dos llamadas (Evaluator2D.GetEndPoints) en lugar de siete
            // (tipo, dos puntos y sus cuatro coordenadas). Se contrasta con StartPoint/EndPoint en la primera curva con extremos.
            bool? extremosFiables = null; int parejasVistas = 0, curvasLeidas = 0, parejasTotal = 0;
            double Largo(DrawingCurve c)
            {
                try
                {
                    if (extremosFiables != false)
                    {
                        double[] a = new double[2], b = new double[2];
                        c.Evaluator2D.GetEndPoints(ref a, ref b);
                        var l = Math.Sqrt((b[0] - a[0]) * (b[0] - a[0]) + (b[1] - a[1]) * (b[1] - a[1]));
                        if (extremosFiables == null && l > 1e-6)
                        {
                            Point2d p0 = c.StartPoint, p1 = c.EndPoint;
                            var ok = (Math.Abs(p0.X - a[0]) < 1e-6 && Math.Abs(p0.Y - a[1]) < 1e-6 && Math.Abs(p1.X - b[0]) < 1e-6 && Math.Abs(p1.Y - b[1]) < 1e-6)
                                  || (Math.Abs(p0.X - b[0]) < 1e-6 && Math.Abs(p0.Y - b[1]) < 1e-6 && Math.Abs(p1.X - a[0]) < 1e-6 && Math.Abs(p1.Y - a[1]) < 1e-6);
                            extremosFiables = ok;
                            if (!ok) log("    · los extremos del evaluador no coinciden con los de la curva: se leen uno a uno");
                            else return l;
                        }
                        else return l;
                    }
                    var tipo = c.ProjectedCurveType;
                    if (tipo == Curve2dTypeEnum.kCircleCurve2d || tipo == Curve2dTypeEnum.kEllipseFullCurve2d) return 0;
                    Point2d s0 = c.StartPoint, s1 = c.EndPoint;
                    return Math.Sqrt(Math.Pow(s1.X - s0.X, 2) + Math.Pow(s1.Y - s0.Y, 2));
                }
                catch { return 0; }
            }
            double Diagonal(DrawingView v, ComponentOccurrence o)
            {
                try
                {
                    if (!cajas3d.TryGetValue(o, out var caja))
                    {
                        try { double[] mn = new double[3], mx = new double[3]; o.RangeBox.GetBoxData(ref mn, ref mx); caja = (mn, mx); } catch { caja = null; }
                        cajas3d[o] = caja;
                    }
                    if (caja is not { } c3) return double.MaxValue;
                    if (!matrices.TryGetValue(v, out var m))
                    {
                        try { var d = new double[16]; v.ModelToSheetTransform.GetMatrixData(ref d); m = d; } catch { m = null; }
                        matrices[v] = m;
                    }
                    double x0 = double.MaxValue, x1 = double.MinValue, y0 = double.MaxValue, y1 = double.MinValue;
                    for (var k = 0; k < 8; k++)
                    {
                        double px = (k & 1) == 0 ? c3.Min[0] : c3.Max[0], py = (k & 2) == 0 ? c3.Min[1] : c3.Max[1], pz = (k & 4) == 0 ? c3.Min[2] : c3.Max[2];
                        double sx, sy;
                        if (m != null && matrizFiable != false)
                        {
                            sx = m[0] * px + m[1] * py + m[2] * pz + m[3]; sy = m[4] * px + m[5] * py + m[6] * pz + m[7];
                            if (matrizFiable == null)
                            {
                                var q = v.ModelToSheetSpace(tg.CreatePoint(px, py, pz));
                                matrizFiable = Math.Abs(q.X - sx) < 1e-6 && Math.Abs(q.Y - sy) < 1e-6;
                                if (matrizFiable == false) { log("    · la matriz de la vista no coincide con ModelToSheetSpace: se proyecta punto a punto"); sx = q.X; sy = q.Y; }
                            }
                        }
                        else { var q = v.ModelToSheetSpace(tg.CreatePoint(px, py, pz)); sx = q.X; sy = q.Y; }
                        x0 = Math.Min(x0, sx); x1 = Math.Max(x1, sx); y0 = Math.Min(y0, sy); y1 = Math.Max(y1, sy);
                    }
                    return Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                }
                catch { return double.MaxValue; }
            }
            for (var i = 0; i < elementos.Count; i++)
            {
                // El globo va en la vista en la que el componente se ve mejor: la de su curva visible más larga en la hoja
                // (E-115). Con la primera vista en la que se veía, el globo de la caja del NIST apuntaba a una
                // circunferencia que asomaba por un taladro de la placa.
                // Las parejas (vista, aparición) se recorren de mayor a menor diagonal proyectada y se para en cuanto la
                // siguiente no puede tener una curva más larga que la mejor encontrada: el mismo anclaje que recorriéndolas
                // todas, con muchas menos llamadas a Inventor (E-116).
                (DrawingView Vista, GeometryIntent Intent, double L)? mejor = null;
                var parejas = vistas.SelectMany(v => elementos[i].Apariciones.Take(8).Select(o => (V: v, O: o, D: Diagonal(v, o)))).OrderByDescending(p => p.D).ToList();
                parejasTotal += parejas.Count;
                foreach (var (v, o, diag) in parejas)
                    {
                        if (mejor is { } mb && diag <= mb.L) break;
                        parejasVistas++;
                        // Curvas visibles del componente, de la más larga a la más corta. Una circunferencia no tiene punto
                        // medio ni de inicio (E-072): se prueba la siguiente.
                        var curvas = new List<(DrawingCurve C, double L)>();
                        try
                        {
                            // Una circunferencia o elipse completa da largo 0 (sus extremos coinciden): queda al final y no se
                            // ancla, porque no tiene punto medio ni de inicio (E-072).
                            foreach (DrawingCurve c in v.get_DrawingCurves(o)) { curvas.Add((c, Largo(c))); curvasLeidas++; }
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
            Marca("anclajes");
            log($"    anclajes: {parejasVistas} de {parejasTotal} parejas (vista, aparición) recorridas, {curvasLeidas} curvas leídas");
            info["anclajes"] = new { parejas_recorridas = parejasVistas, parejas = parejasTotal, curvas_leidas = curvasLeidas };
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

            Marca("globos");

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
                if (!string.IsNullOrEmpty(pn) && pn.Length <= DrawingKit.MaxNumeroCajetin) numero = pn;
            }
            catch { }
            if (numero.Length > DrawingKit.MaxNumeroCajetin) numero = numero[..DrawingKit.MaxNumeroCajetin].TrimEnd('-', ' ');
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
            Marca("control_y_guardar");
            info["tiempos"] = tiempos;
            File.WriteAllText(Path.Combine(dir, "conjunto.json"), JsonSerializer.Serialize(info, Json), new UTF8Encoding(false));
            try { k?.Doc.Close(true); } catch { }
            if (cerrarConjunto) try { asm?.Close(true); } catch { }
            app.SilentOperation = silencio;
            Inv.Liberar(app);
        }
        return info;
    }
}
