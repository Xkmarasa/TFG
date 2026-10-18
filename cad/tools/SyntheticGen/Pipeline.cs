using Inventor;
using Planos.Geometria;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// Etapas comunes de la arquitectura v1.0 posteriores a crear las cotas. Código propio; el optimizador y el QA reutilizados
/// de 3DDescomposer están en <see cref="Investigacion"/> (E-069):
///  · <see cref="Optimizar"/>: colocación global con <c>DimensionLayoutOptimizer</c> (función de coste, §46–47). Parte de
///    la posición inicial que decidió el Colocador y solo mueve lo que está en conflicto; la prioridad de la intención
///    (P0/P1/P3) es el peso de desplazamiento: las funcionales cuestan más de mover.
///  · <see cref="Validar"/>: QA con <c>DrawingQualityAnalyzer</c> (solapes, invasión de vistas, cruces, fuera de hoja,
///    consistencia con la geometría, redundancia, cobertura) y paso de las intenciones a «Validada».
/// </summary>
public static class Pipeline
{
    public sealed record ResumenColocacion(int Cotas, int Movidas, double CosteInicial, double CosteFinal, int ConflictosSinResolver, int Cruces, int Revertidas = 0,
        int Reparadas = 0, int ConViolacionDura = 0);
    /// <summary>Resultado del optimizador reutilizado (solo investigación, <see cref="Investigacion"/>).</summary>
    public sealed record ResultadoOptimizador(double CosteInicial, double CosteFinal, int SinResolver, int Cruces, int Revertidas);
    public sealed record ResumenCalidad(int Puntuacion, int Errores, int Avisos, List<string> Incidencias, Dictionary<string, string> Estadisticas);

    /// <summary>Obstáculos: vistas (curvas reales) + notas, símbolos de rugosidad, cajetín y etiquetas de corte (cajas fijas).</summary>
    internal static List<Obstaculo> Obstaculos(Sheet sheet)
    {
        var obs = new List<Obstaculo>();
        foreach (DrawingView v in sheet.DrawingViews)
            if (LectorHoja.Vista(v) is { } o) obs.Add(o);
        void Caja(Func<Box2d> f) { try { obs.Add(Obstaculo.Macizo(LectorHoja.Caja(f()))); } catch { } }
        foreach (LeaderNote n in sheet.DrawingNotes.LeaderNotes) Caja(() => n.RangeBox);
        foreach (GeneralNote n in sheet.DrawingNotes.GeneralNotes) Caja(() => n.RangeBox);
        // El símbolo de rugosidad no expone RangeBox: su caja sale de la posición, con el modelo medido (E-093).
        var tramos = new Lazy<IReadOnlyList<Segmento>>(() => obs.Where(o => o.Tramos.Count > 0).SelectMany(o => o.Tramos).ToList());
        foreach (SurfaceTextureSymbol s in sheet.SurfaceTextureSymbols)
            try { obs.Add(Obstaculo.Macizo(CajasSimbolo(s, () => tramos.Value).Entera)); } catch { }
        Caja(() => sheet.TitleBlock.RangeBox);
        foreach (var e in EtiquetasDeCorte(sheet)) obs.Add(Obstaculo.Macizo(e));
        foreach (var (e, _) in EtiquetasDeVista(sheet)) obs.Add(Obstaculo.Macizo(e));
        foreach (var t in Tablas(sheet)) obs.Add(Obstaculo.Macizo(t));
        return obs;
    }

    /// <summary>Cajas de las tablas de la hoja: las genéricas (la tabla de taladros del generador, E-061) y las tablas de
    /// taladros de Inventor (E-081). Ningún texto ni línea de cota debe ir encima.</summary>
    internal static List<Caja> Tablas(Sheet sheet)
    {
        var l = new List<Caja>();
        try { foreach (CustomTable t in sheet.CustomTables) try { l.Add(LectorHoja.Caja(t.RangeBox)); } catch { } } catch { }
        try { foreach (dynamic t in sheet.HoleTables) try { l.Add(LectorHoja.Caja((Box2d)t.RangeBox)); } catch { } } catch { }
        return l;
    }

    /// <summary>
    /// Zonas de las ETIQUETAS de las líneas de corte («A / .B5»). La API no las expone, pero la línea de corte es un
    /// boceto de la vista padre: sus extremos marcan dónde van las etiquetas. Las cajas salen de la posición medida de las
    /// etiquetas de Inventor (<see cref="EtiquetaCorte"/>, E-092), del lado de la vista en corte. Sirve igual al generar y al
    /// re-medir.
    /// </summary>
    internal static List<Caja> EtiquetasDeCorte(Sheet sheet)
    {
        var l = new List<Caja>();
        var cortes = new List<DrawingView>();
        foreach (DrawingView v in sheet.DrawingViews)
            try { if (v.ViewType == DrawingViewTypeEnum.kSectionDrawingViewType) cortes.Add(v); } catch { }
        foreach (DrawingView v in sheet.DrawingViews)
        {
            try
            {
                foreach (DrawingSketch sk in v.Sketches)
                    foreach (SketchLine ln in sk.SketchLines)
                    {
                        var a = sk.SketchToSheetSpace(ln.StartSketchPoint.Geometry); var b = sk.SketchToSheetSpace(ln.EndSketchPoint.Geometry);
                        // Lado de las etiquetas: el de la vista en corte que sale de esta vista, si queda claramente a un lado de la línea.
                        (double X, double Y)? centro = null;
                        foreach (var c in cortes)
                            try { if (ReferenceEquals(c.ParentView, v) || c.ParentView.Name == v.Name) { centro = (c.Center.X, c.Center.Y); break; } } catch { }
                        l.AddRange(EtiquetaCorte.Cajas((a.X, a.Y), (b.X, b.Y), centro));
                    }
            }
            catch { }
        }
        return l;
    }

    /// <summary>Cajas de TEXTO de notas, símbolos de rugosidad (aproximada en estos: la API no da su caja) y tablas.</summary>
    static List<Caja> CajasAnotacion(Sheet sheet)
    {
        var l = EtiquetasDeCorte(sheet);
        l.AddRange(EtiquetasDeVista(sheet).Select(e => e.Caja));   // ni la etiqueta de una vista («A-A», E-093)
        l.AddRange(Tablas(sheet));   // una línea de cota tampoco debe cruzar una tabla (E-081)
        foreach (LeaderNote n in sheet.DrawingNotes.LeaderNotes) try { l.Add(LectorHoja.Caja(n.RangeBox)); } catch { }
        l.AddRange(TextosDeSimbolos(sheet));
        return l;
    }

    /// <summary>Cajas del texto de los símbolos de rugosidad de la hoja (modelo medido, E-093).</summary>
    static List<Caja> TextosDeSimbolos(Sheet sheet)
    {
        var l = new List<Caja>();
        var tramos = new Lazy<IReadOnlyList<Segmento>>(() => TramosDeVistas(sheet));
        foreach (SurfaceTextureSymbol s in sheet.SurfaceTextureSymbols)
            try { l.Add(CajasSimbolo(s, () => tramos.Value).Texto); } catch { }
        return l;
    }

    /// <summary>
    /// Cajas del texto y del símbolo entero de un símbolo de rugosidad (la API no las da). Modelo medido en 447 símbolos
    /// (<see cref="SimboloRugosidad"/>, E-093); la caja de antes, aproximada, se dejaba fuera buena parte del texto.
    /// </summary>
    internal static (Caja Texto, Caja Entera) CajasSimbolo(SurfaceTextureSymbol s, Func<IReadOnlyList<Segmento>> tramosVistas)
    {
        var q = s.Position;
        List<(double X, double Y)> nodos = Nodos(s.Leader);
        var apoyado = nodos.Count >= 2 && Math.Abs(nodos[0].X - nodos[^1].X) < 0.05 && Math.Abs(nodos[0].Y - nodos[^1].Y) < 0.05;
        var girado = apoyado && SimboloRugosidad.Girado(nodos, tramosVistas());
        var n = 6; try { n = ((string)s.MaximumRoughness).Length; } catch { }
        return (SimboloRugosidad.CajaTexto(q.X, q.Y, girado, n), SimboloRugosidad.CajaEntera(q.X, q.Y, girado, n));
    }

    static List<Segmento> TramosDeVistas(Sheet sheet)
    {
        var l = new List<Segmento>();
        foreach (DrawingView v in sheet.DrawingViews)
            if (LectorHoja.Vista(v) is { } o) l.AddRange(o.Tramos);
        return l;
    }

    /// <summary>
    /// Etiquetas de las vistas que se ven («A-A», «DETALLE B»…), con su texto (E-093). A diferencia de las de las líneas de
    /// corte, la API sí da su caja (<c>DrawingView.Label.RangeBox</c>): no hace falta estimarla.
    /// </summary>
    internal static List<(Caja Caja, string Texto)> EtiquetasDeVista(Sheet sheet)
    {
        var l = new List<(Caja, string)>();
        foreach (DrawingView v in sheet.DrawingViews)
            try
            {
                if (!v.ShowLabel) continue;
                string t; try { t = v.Label.Text; } catch { t = v.Name; }
                l.Add((LectorHoja.Caja(v.Label.RangeBox), t));
            }
            catch { }
        return l;
    }

    /// <summary>Nodos de la directriz de una nota o de un símbolo; vacío si no tiene.</summary>
    internal static List<(double X, double Y)> Nodos(dynamic? leader)
    {
        var pts = new List<(double X, double Y)>();
        try { foreach (dynamic nd in leader!.AllNodes) pts.Add(((double)nd.Position.X, (double)nd.Position.Y)); } catch { }
        return pts;
    }

    /// <summary>Tramos de la directriz de una nota o de un símbolo (por sus nodos); vacío si no tiene.</summary>
    internal static List<Segmento> Directriz(dynamic? leader)
    {
        List<(double X, double Y)> pts = Nodos(leader);   // tipo explícito: con «dynamic» se pierden los nombres X e Y
        var l = new List<Segmento>();
        for (var i = 0; i + 1 < pts.Count; i++) l.Add(new Segmento(pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y));
        return l;
    }

    static bool Pisa(Caja etiqueta, IEnumerable<Segmento> tramos, Caja? texto = null)
    {
        var e = etiqueta.Ampliar(-0.03);   // un simple contacto de borde no cuenta
        return Geometria.Toca(tramos, e) || texto is Caja t && t.Toca(e);
    }

    /// <summary>
    /// Notas y símbolos de rugosidad que pisan la etiqueta de una vista (E-093): su directriz la cruza o, en un símbolo, su
    /// caja la toca. Lo cuenta el control (también al revisar planos ajenos); antes no se veía: en los 280 planos de
    /// referencia, la directriz de la nota del chaflán cruzaba «A-A» en 8 bridas y el símbolo del agujero en 9 casquillos.
    /// </summary>
    internal static List<string> AnotacionesSobreEtiquetas(Sheet sheet)
    {
        var l = new List<string>();
        var etiquetas = EtiquetasDeVista(sheet);
        if (etiquetas.Count == 0) return l;
        foreach (LeaderNote n in sheet.DrawingNotes.LeaderNotes)
        {
            List<Segmento> tramos; try { tramos = Directriz(n.Leader); } catch { continue; }
            string t; try { t = n.Text.Split('\n')[0]; } catch { t = "(nota)"; }
            foreach (var (e, nombre) in etiquetas)
                if (Pisa(e, tramos)) l.Add($"La directriz de la nota '{t}' pasa sobre la etiqueta de la vista '{nombre}'.");
        }
        var vistas = new Lazy<IReadOnlyList<Segmento>>(() => TramosDeVistas(sheet));
        foreach (SurfaceTextureSymbol s in sheet.SurfaceTextureSymbols)
        {
            List<Segmento> tramos; try { tramos = Directriz(s.Leader); } catch { continue; }
            Caja? texto = null; try { texto = CajasSimbolo(s, () => vistas.Value).Texto; } catch { }
            foreach (var (e, nombre) in etiquetas)
                if (Pisa(e, tramos, texto)) l.Add($"Un símbolo de rugosidad o su directriz pasa sobre la etiqueta de la vista '{nombre}'.");
        }
        return l;
    }

    /// <summary>
    /// Símbolos de rugosidad que, tras colocar las cotas, quedan atravesados por una línea de cota (E-090, E-091): la
    /// reparación solo mueve cotas, así que el símbolo se rehace en el punto libre más cercano donde no lo toque ninguna línea
    /// ni texto de cota ni otra anotación. El apoyado en la superficie se mueve por su MISMA arista (la indicación vale para
    /// toda la superficie); el que lleva directriz mueve su texto alrededor de donde estaba, sin pisar ninguna vista, y la
    /// directriz sigue llegando al mismo punto. Si ningún punto queda libre, vuelve a su sitio. Devuelve cuántos se mueven.
    /// </summary>
    static int RecolocarSimbolos(DrawingKit k, Medidor medidor, Action<string> log)
    {
        var movidos = 0;
        var vistas = Obstaculos(k.Sheet).Where(o => o.Tramos.Count > 0).ToList();
        var etiquetas = EtiquetasDeVista(k.Sheet).Select(e => e.Caja).ToList();
        for (var i = 0; i < k.Simbolos.Count; i++)
        {
            var s = k.Simbolos[i];
            if (s.SobreSuperficie && !s.Arista.IsHorizontal()) continue;
            Point2d q0; try { q0 = s.Simbolo.Position; } catch { continue; }
            // Solo si lo atraviesa una línea de cota (el error que cuenta el control): si solo lo roza un texto, la caja aproximada
            // del símbolo no basta para saber si moverlo lo mejora (en CAS-S-0015 lo llevaba sobre la etiqueta «A-A»). O si su
            // directriz pisa la etiqueta de una vista, cuya caja da la API (E-093).
            var sobreEtiqueta = !s.SobreSuperficie && etiquetas.Any(e => Pisa(e, Directriz(s.Simbolo.Leader)));
            var (texto0, entera0) = CajasSimbolo(s.Simbolo, () => vistas.SelectMany(o => o.Tramos).ToList());
            if (!medidor.LineaSobre(texto0) && !sobreEtiqueta) continue;
            var otras = CajasAnotacion(k.Sheet).Where(c => !c.Equals(texto0)).ToList();
            // 1 mm de holgura a los lados (E-094): sin ella, el símbolo apartado quedaba con la esquina sobre la línea de cota.
            bool Libre(Caja c) => !medidor.Ocupada(new Caja(c.X0 - 0.1, c.X1 + 0.1, c.Y0, c.Y1)) && !otras.Any(o => o.Toca(c)) && (s.SobreSuperficie || !vistas.Any(o => o.Pisa(c)));
            bool DirectrizLibre(SurfaceTextureSymbol sim) => s.SobreSuperficie || !etiquetas.Any(e => Pisa(e, Directriz(sim.Leader)));
            var cands = new List<(double X, double Y)>();
            if (s.SobreSuperficie)
                for (var x = s.Arista.MinX + 0.3; x <= s.Arista.MaxX - 1.9; x += 0.2) cands.Add((x, s.Ty));
            else
                for (var dx = -2.0; dx <= 2.0 + 1e-9; dx += 0.4)
                    for (var dy = -0.8; dy <= 0.8 + 1e-9; dy += 0.4) cands.Add((s.Tx + dx, s.Ty + dy));
            double Dist((double X, double Y) c) => Math.Sqrt((c.X - s.Tx) * (c.X - s.Tx) + (c.Y - s.Ty) * (c.Y - s.Ty));
            var probadas = 0;
            foreach (var c in cands.Where(c => Dist(c) > 0.1).OrderBy(Dist))
            {
                if (!Libre(entera0.Mover(c.X - s.Tx, c.Y - s.Ty))) continue;   // predicción
                if (++probadas > 6) break;
                if (Rehacer(c.X, c.Y) is { } nuevo && Libre(CajasSimbolo(nuevo.Simbolo, () => vistas.SelectMany(o => o.Tramos).ToList()).Entera) && DirectrizLibre(nuevo.Simbolo))   // medida real
                {
                    var r = k.Records.FindIndex(x => x.Id == s.Id);
                    if (r >= 0) k.Records[r] = k.Records[r] with { TextoX = c.X, TextoY = s.SobreSuperficie ? nuevo.My : c.Y };
                    log($"    símbolo {s.Id} movido {Math.Round(Mm(Dist(c)))} mm{(s.SobreSuperficie ? " por su arista" : "")}: {(sobreEtiqueta ? "su directriz pisaba la etiqueta de una vista" : "lo atravesaba una línea de cota")}");
                    movidos++;
                    goto siguiente;
                }
            }
            Rehacer(s.Tx, s.Ty);   // sin hueco: a su sitio
            log($"    símbolo {s.Id}: {(sobreEtiqueta ? "su directriz pisa la etiqueta de una vista" : "lo atraviesa una línea de cota")} y no hay hueco libre cerca");
            siguiente:;

            (SurfaceTextureSymbol Simbolo, double My)? Rehacer(double tx, double ty)
            {
                try
                {
                    try { k.Simbolos[i].Simbolo.Delete(); } catch { }
                    var n = k.CrearRugosidad(s.Arista, tx, ty, s.Texto, s.SobreSuperficie);
                    k.Simbolos[i] = s with { Simbolo = n.Simbolo, Tx = tx, Ty = ty };
                    try { k.Sheet.Update(); } catch { }
                    return n;
                }
                catch (Exception ex) { log($"    ✗ símbolo {s.Id}: {ex.Message}"); return null; }
            }
        }
        return movidos;
    }

    /// <summary>Medidor de una hoja cualquiera (generada ahora o abierta de disco) con todas sus cotas.</summary>
    public static Medidor MedidorDe(Sheet sheet, List<GeneralDimension> dims) =>
        new(sheet, dims, Obstaculos(sheet), LectorHoja.BordeUtil(sheet), CajasAnotacion(sheet));

    /// <summary>Medidor del estado ACTUAL del plano en construcción (para colocar símbolos en un hueco libre).</summary>
    public static Medidor MedidorActual(DrawingKit k)
    {
        try { k.Sheet.Update(); } catch { }
        return new Medidor(k.Sheet, k.Records.Where(r => r.Dim != null).Select(r => r.Dim!).ToList(), Obstaculos(k.Sheet), LectorHoja.BordeUtil(k.Sheet));
    }

    public static ResumenColocacion Optimizar(DrawingKit k, Action<string> log, NormaDibujo? norma = null)
    {
        // La hoja se actualiza ANTES de leer las cajas de texto, igual que hace el QA: sin esto las cajas estaban
        // desactualizadas (p. ej. tolerancias aún sin formatear) y el optimizador veía conflictos inexistentes.
        try { k.Sheet.Update(); } catch { }
        var regs = k.Records.Where(r => r.Dim != null).ToList();
        var dims = regs.Select(r => r.Dim!).ToList();
        var antes = regs.ToDictionary(r => r.Dim!, r => { try { var o = r.Dim!.Text.Origin; return (o.X, o.Y); } catch { return (double.NaN, double.NaN); } });

        norma ??= Opciones.Perfil.Norma;
        // Cotas que se colocan: las que tienen caja de texto legible.
        var orden = dims.Where(d => LectorHoja.Texto(d) != null).ToList();
        // Sin cotas que colocar (p. ej. una pieza leída cuyo builder no encontró su geometría) no hay nada que hacer.
        if (orden.Count == 0) return new ResumenColocacion(0, 0, 0, 0, 0, 0);
        var medidor = new Medidor(k.Sheet, orden, Obstaculos(k.Sheet), LectorHoja.BordeUtil(k.Sheet), CajasAnotacion(k.Sheet), TextosDeSimbolos(k.Sheet));
        // Optimizador reutilizado de 3DDescomposer: solo para reproducir v1.0 (investigación). El producto no lo usa (E-068).
#if PRODUCTO
        ResultadoOptimizador? res = null;
#else
        var res = Opciones.SinOptimizador ? null : Investigacion.OptimizadorReutilizado(k, regs, orden, medidor, antes, norma, log);
#endif
        var revertidas = res?.Revertidas ?? 0;

        // REPARACIÓN: las cotas que aún incumplen una restricción dura (incluida la regla «ningún número sobre líneas ni
        // otros elementos») se recolocan probando posiciones y midiendo cada una de verdad.
        var series = new HashSet<GeneralDimension>(regs.Where(r => k.Intenciones?.FirstOrDefault(i => i.Id == r.Id)?.Grupo != null).Select(r => r.Dim!));
        var pendientesAntes = orden.Count(d => medidor.Violaciones(d) > 0);
        var reparadas = pendientesAntes > 0 ? medidor.Reparar(k.App, k.Sheet, series, log, d => regs.First(r => r.Dim == d).Id) : 0;
        // Sin el optimizador reutilizado, los cruces de líneas los resuelve el Medidor (E-068).
        var cruces = 0;
        if (res == null && medidor.ParesQueSeCruzan().Count > 0)
            cruces = medidor.ResolverCruces(k.App, k.Sheet, series, log, d => regs.First(r => r.Dim == d).Id);
        // Símbolos de rugosidad atravesados por una línea de cota: se mueven a un punto libre (E-090, E-091). Solo con la colocación
        // propia: la del optimizador reutilizado reproduce v1.0.
        var simbolos = res == null ? RecolocarSimbolos(k, medidor, log) : 0;
        if (simbolos > 0)
        {
            try { k.Sheet.Update(); } catch { }
            medidor = new Medidor(k.Sheet, orden, Obstaculos(k.Sheet), LectorHoja.BordeUtil(k.Sheet), CajasAnotacion(k.Sheet), TextosDeSimbolos(k.Sheet));
        }
        var pendientes = orden.Count(d => medidor.Violaciones(d) > 0);

        var movidas = 0;
        foreach (var r in regs)
        {
            try
            {
                var o = r.Dim!.Text.Origin; var (x0, y0) = antes[r.Dim!];
                var d = Math.Sqrt((o.X - x0) * (o.X - x0) + (o.Y - y0) * (o.Y - y0));
                r.MovidaMm = Math.Round(Mm(d), 1);
                if (d > 1e-4) movidas++;
                // La posición registrada es la FINAL (la que se aprende, §58).
                k.Records[k.Records.IndexOf(r)] = r with { TextoX = o.X, TextoY = o.Y };
            }
            catch { }
        }
        var cruzadas = res?.Cruces ?? medidor.ParesQueSeCruzan().Count;
        var resumen = new ResumenColocacion(dims.Count, movidas, Math.Round(res?.CosteInicial ?? 0, 1), Math.Round(res?.CosteFinal ?? 0, 1), res?.SinResolver ?? 0, cruzadas, revertidas, reparadas, pendientes);
        log($"    colocación global{(res == null ? $" (sin el optimizador reutilizado; {cruces} cruce(s) resuelto(s))" : "")}: {movidas}/{dims.Count} cotas movidas · coste {resumen.CosteInicial} → {resumen.CosteFinal} · cruces {cruzadas} · reparadas {reparadas} · con violación dura {pendientes}");
        return resumen;
    }

    /// <summary>Cierra el ciclo de vida: colocada → validada si su cota se creó y mide lo esperado (autovalidación).</summary>
    public static void CerrarIntenciones(DrawingKit k)
    {
        if (k.Intenciones == null) return;
        foreach (var it in k.Intenciones.Where(i => i.Estado == EstadoIntencion.Colocada))
        {
            var r = k.Records.FirstOrDefault(r => r.Id == it.Id);
            if (r is { Ok: true }) it.Pasar(EstadoIntencion.Validada, r.ValorMedidoMm is double m ? $"medida en el modelo {m:0.###} mm = esperada" : "creada");
        }
        foreach (var r in k.Records)
        {
            // Las filas de una tabla (TT-A1…) heredan la intención de la tabla (TT); su medida va en su propio Ok.
            var it = k.Intenciones.FirstOrDefault(i => i.Id == r.Id) ?? k.Intenciones.FirstOrDefault(i => r.Id.StartsWith(i.Id + "-"));
            if (it == null) continue;
            r.Estado = it.Estado.ToString(); r.Motivo = it.Motivo; r.Grupo = it.Grupo; r.Lado = it.Lado?.ToString();
            r.Fila = it.Grupo != null ? it.Fila : null; r.Prioridad = it.Prioridad; r.FuenteRegla = it.FuenteRegla;
        }
    }
}
