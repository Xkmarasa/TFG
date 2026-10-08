using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Snapshot;
using InventorDrawingAutomation.Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// Etapas comunes de la arquitectura v1.0 posteriores a crear las cotas (reutilizan 3DDescomposer):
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
    public sealed record ResumenCalidad(int Puntuacion, int Errores, int Avisos, List<string> Incidencias, Dictionary<string, string> Estadisticas);

    static double Peso(string? prioridad) => prioridad switch { "P0" => 3.0, "P1" => 1.5, _ => 1.0 };

    /// <summary>Obstáculos: vistas (curvas reales) + notas, símbolos de rugosidad y cajetín (cajas fijas).</summary>
    internal static List<ViewObstacles> Obstaculos(Sheet sheet)
    {
        var obs = new List<ViewObstacles>();
        foreach (DrawingView v in sheet.DrawingViews)
            if (DrawingLayoutHelpers.ReadViewObstacles(v) is { } o) obs.Add(o);
        void Caja(Func<Box2d> f) { try { obs.Add(new ViewObstacles(InventorSheet.Box(f()), Array.Empty<LayoutSegment>())); } catch { } }
        foreach (LeaderNote n in sheet.DrawingNotes.LeaderNotes) Caja(() => n.RangeBox);
        foreach (GeneralNote n in sheet.DrawingNotes.GeneralNotes) Caja(() => n.RangeBox);
        // El símbolo de rugosidad no expone RangeBox: caja aproximada de 1,2 × 1,0 cm sobre su posición.
        foreach (SurfaceTextureSymbol s in sheet.SurfaceTextureSymbols)
            try { var q = s.Position; obs.Add(new ViewObstacles(new LayoutBox(q.X - 0.6, q.X + 0.6, q.Y - 0.2, q.Y + 0.8), Array.Empty<LayoutSegment>())); } catch { }
        Caja(() => sheet.TitleBlock.RangeBox);
        foreach (var e in EtiquetasDeCorte(sheet)) obs.Add(new ViewObstacles(e, Array.Empty<LayoutSegment>()));
        return obs;
    }

    /// <summary>Cajas de TEXTO de notas y símbolos de rugosidad (aproximada en estos últimos: la API no da su caja).</summary>
    /// <summary>
    /// Zonas de las ETIQUETAS de las líneas de corte («A / .B5»). La API no las expone, pero la línea de corte es un
    /// boceto de la vista padre: sus extremos marcan dónde van las etiquetas. Se reserva una caja junto a cada extremo
    /// (debajo o encima si la línea es horizontal; a los lados si es vertical). Sirve igual al generar y al re-medir.
    /// </summary>
    internal static List<LayoutBox> EtiquetasDeCorte(Sheet sheet)
    {
        var l = new List<LayoutBox>();
        foreach (DrawingView v in sheet.DrawingViews)
        {
            try
            {
                foreach (DrawingSketch sk in v.Sketches)
                    foreach (SketchLine ln in sk.SketchLines)
                    {
                        var a = sk.SketchToSheetSpace(ln.StartSketchPoint.Geometry); var b = sk.SketchToSheetSpace(ln.EndSketchPoint.Geometry);
                        var horizontal = Math.Abs(b.X - a.X) >= Math.Abs(b.Y - a.Y);
                        foreach (var q in new[] { a, b })
                            l.Add(horizontal ? new LayoutBox(q.X - 1.7, q.X + 1.7, q.Y - 1.1, q.Y + 1.1)
                                             : new LayoutBox(q.X - 0.3, q.X + 2.0, q.Y - 0.6, q.Y + 0.6));   // la etiqueta va a la derecha del extremo
                    }
            }
            catch { }
        }
        return l;
    }

    static List<LayoutBox> CajasAnotacion(Sheet sheet)
    {
        var l = EtiquetasDeCorte(sheet);
        foreach (LeaderNote n in sheet.DrawingNotes.LeaderNotes) try { l.Add(InventorSheet.Box(n.RangeBox)); } catch { }
        foreach (SurfaceTextureSymbol s in sheet.SurfaceTextureSymbols)
            try { var q = s.Position; l.Add(new LayoutBox(q.X - 0.1, q.X + 1.6, q.Y - 0.1, q.Y + 0.7)); } catch { }
        return l;
    }

    /// <summary>Medidor del estado ACTUAL del plano en construcción (para colocar símbolos en un hueco libre).</summary>
    public static Medidor MedidorActual(DrawingKit k)
    {
        try { k.Sheet.Update(); } catch { }
        return new Medidor(k.Sheet, k.Records.Where(r => r.Dim != null).Select(r => r.Dim!).ToList(), Obstaculos(k.Sheet), InventorSheet.UsableRect(k.Sheet));
    }

    public static ResumenColocacion Optimizar(DrawingKit k, Action<string> log, NormaDibujo? norma = null)
    {
        // La hoja se actualiza ANTES de leer las cajas de texto, igual que hace el QA: sin esto las cajas estaban
        // desactualizadas (p. ej. tolerancias aún sin formatear) y el optimizador veía conflictos inexistentes.
        try { k.Sheet.Update(); } catch { }
        var regs = k.Records.Where(r => r.Dim != null).ToList();
        var dims = regs.Select(r => r.Dim!).ToList();
        var prio = regs.ToDictionary(r => r.Dim!, r => r.Prioridad ?? Anotaciones.Prioridad(r));
        var antes = regs.ToDictionary(r => r.Dim!, r => { try { var o = r.Dim!.Text.Origin; return (o.X, o.Y); } catch { return (double.NaN, double.NaN); } });

        // Entradas del optimizador leídas con el mismo lector que usa 3DDescomposer (caja de texto + forma dibujada).
        // NO se usa ComputeDimensionArrangement: trae la configuración calibrada para el estilo de la empresa del proyecto
        // previo (13 mm entre textos, 13 mm a las vistas), incompatible con las series ISO a 8 mm: cada par de cotas
        // contiguas contaba como solape y el optimizador deshacía las series (medido: QA 90 → 82 en 5 placas).
        // Aquí los parámetros salen de la NormaDibujo del TFG (§12, §63).
        norma ??= Opciones.Perfil.Norma;
        var orden = new List<GeneralDimension>(); var items = new List<DimensionLayoutOptimizer.Item>();
        foreach (var d in dims)
        {
            if (SnapshotReader.TryReadLayoutInput(d) is not DimensionLayoutInput inp) continue;
            var box = inp.RawTextBox;   // caja real, la misma que mide el QA (inflarla creaba conflictos de borde inexistentes)
            orden.Add(d);
            // Las cotas de una serie tienen su fila como CONTRATO (RowBandCm, 97ª de 3DDescomposer): pueden deslizarse a lo
            // largo de la línea, pero salir de la fila rompe la separación ISO entre paralelas (§12) y cuesta como un cruce+.
            var id = regs.First(r => r.Dim == d).Id;
            var enSerie = k.Intenciones?.FirstOrDefault(i => i.Id == id)?.Grupo != null;
            // Coste de mover la cota: el de su intención (parámetro propio, separado de la importancia semántica).
            var coste = k.Intenciones?.FirstOrDefault(i => i.Id == id)?.CosteMovimiento ?? Peso(prio.GetValueOrDefault(d));
            items.Add(new DimensionLayoutOptimizer.Item(box, box.Width >= box.Height, Shape: inp.Shape, DisplacementWeight: coste,
                RowBandCm: enSerie ? 0.1 : null));
        }
        // Sin cotas que colocar (p. ej. una pieza leída cuyo builder no encontró su geometría) no hay nada que optimizar.
        if (items.Count == 0) return new ResumenColocacion(0, 0, 0, 0, 0, 0);
        var borde = InventorSheet.Box(k.Sheet.Border.RangeBox);
        // MISMO borde útil que mide el QA (marco − 10 mm). Con un margen menor, el optimizador llevaba textos a una zona
        // que el analizador marca como fuera de hoja (EJE-S-0035 en el A/B del 2026-10-01).
        var util = InventorSheet.UsableRect(k.Sheet);
        var obs = Obstaculos(k.Sheet);
        // Regiones LIBRES (idea de 3DDescomposer, punto nº4 de su plan): huecos de la hoja a los que el optimizador puede
        // llevar el texto de un Ø/radio con directriz cuando junto a la pieza no cabe. Solo se usan si bajan el coste.
        var libres = new List<(double X, double Y)>();
        for (var x = util.MinX + 1.5; x < util.MaxX - 1.5; x += 1.0)
            for (var y = util.MinY + 0.8; y < util.MaxY - 0.8; y += 1.0)
            {
                var caja = new LayoutBox(x - 1.5, x + 1.5, y - 0.6, y + 0.6);
                if (obs.All(o => !caja.IntersectsInflated(o.Bounds, 0.3)) && items.All(i => !caja.IntersectsInflated(i.Box, 0.3)))
                    libres.Add((x, y));
            }
        // Las más cercanas a alguna cota (una región libre lejana nunca compensa su directriz).
        libres = libres.OrderBy(q => items.Min(i => Math.Abs((i.Box.MinX + i.Box.MaxX) / 2 - q.X) + Math.Abs((i.Box.MinY + i.Box.MaxY) / 2 - q.Y))).Take(40).ToList();
        var settings = new DimensionLayoutOptimizer.Settings(
            util,
            obs,
            // Frente a la geometría de las vistas se exige solo no tocarla (lo que mide el QA): con 2 mm se movían textos
            // de radios que no molestaban y su recolocación real quedaba peor (EJE-S-0009).
            ViewGap: 0.0,
            DimensionGap: norma.SeparacionMinTextoCm,
            StepCm: norma.PasoFilaCm / 2,
            MaxStepsPerDirection: 10,
            RestartCount: 4,
            FreeRegionPoints: libres);
        if (System.Environment.GetEnvironmentVariable("SG_DEBUG") == "1")
            for (var i = 0; i < items.Count; i++)
                for (var j = 0; j < obs.Count; j++)
                    if (obs[j].Invades(items[i].Box, 0.0))
                        log($"    [debug] {regs.First(r => r.Dim == orden[i]).Id} invade obstáculo {j} ({obs[j].Bounds.MinX:0.0},{obs[j].Bounds.MinY:0.0})–({obs[j].Bounds.MaxX:0.0},{obs[j].Bounds.MaxY:0.0}) segs={obs[j].Segments.Count} · caja ({items[i].Box.MinX:0.00},{items[i].Box.MinY:0.00})–({items[i].Box.MaxX:0.00},{items[i].Box.MaxY:0.00})");
        var medidor = new Medidor(k.Sheet, orden, obs, util, CajasAnotacion(k.Sheet));
        DimensionLayoutOptimizer.Result? res = null;
        var revertidas = 0;
        if (!Opciones.SinOptimizador)
        {
        res = DimensionLayoutOptimizer.Arrange(items, settings);

        // GUARDIA de realidad: el optimizador decide con la caja de texto PREVISTA, pero al mover el texto de un radio o
        // de un Ø Inventor lo reorienta y la caja real cambia. Se miden las violaciones duras (Medidor) con la caja y las
        // líneas REALES antes y después de aplicar; si un movimiento deja su cota peor que estaba, se deshace.
        var violAntes = orden.ToDictionary(d => d, d => medidor.Violaciones(d));
        DrawingLayoutHelpers.ApplyDimensionArrangement(k.App, orden, res, m => log("    " + m), "[colocación]");
        try { k.Sheet.Update(); } catch { }
        foreach (var d in orden) medidor.Refrescar(d);
        for (var i = 0; i < orden.Count; i++)
        {
            if (res.Placements[i].Dx == 0 && res.Placements[i].Dy == 0) continue;
            var d = orden[i];
            if (medidor.Violaciones(d) <= violAntes[d]) continue;
            try
            {
                var (x0, y0) = antes[d];
                d.Text.Origin = k.P(x0, y0);
                revertidas++;
            }
            catch { }
        }
        if (revertidas > 0)
        {
            try { k.Sheet.Update(); } catch { }
            foreach (var d in orden) medidor.Refrescar(d);
            log($"    guardia: {revertidas} movimiento(s) deshecho(s) por empeorar la posición real");
        }
        }

        // REPARACIÓN: las cotas que aún incumplen una restricción dura (incluida la regla «ningún número sobre líneas ni
        // otros elementos») se recolocan probando posiciones y midiendo cada una de verdad.
        var series = new HashSet<GeneralDimension>(regs.Where(r => k.Intenciones?.FirstOrDefault(i => i.Id == r.Id)?.Grupo != null).Select(r => r.Dim!));
        var pendientesAntes = orden.Count(d => medidor.Violaciones(d) > 0);
        var reparadas = pendientesAntes > 0 ? medidor.Reparar(k.App, k.Sheet, series, log, d => regs.First(r => r.Dim == d).Id) : 0;
        // Sin el optimizador reutilizado, los cruces de líneas los resuelve el Medidor (E-068).
        var cruces = 0;
        if (res == null && medidor.ParesQueSeCruzan().Count > 0)
            cruces = medidor.ResolverCruces(k.App, k.Sheet, series, log, d => regs.First(r => r.Dim == d).Id);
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
        var cruzadas = res?.LineCrossings ?? medidor.ParesQueSeCruzan().Count;
        var resumen = new ResumenColocacion(dims.Count, movidas, Math.Round(res?.InitialScore ?? 0, 1), Math.Round(res?.FinalScore ?? 0, 1), res?.UnresolvedConflicts ?? 0, cruzadas, revertidas, reparadas, pendientes);
        log($"    colocación global{(res == null ? $" (sin el optimizador reutilizado; {cruces} cruce(s) resuelto(s))" : "")}: {movidas}/{dims.Count} cotas movidas · coste {resumen.CosteInicial} → {resumen.CosteFinal} · cruces {cruzadas} · reparadas {reparadas} · con violación dura {pendientes}");
        return resumen;
    }

    public static ResumenCalidad Validar(DrawingKit k, string nombre, Action<string> log) =>
        Analizar(k.Sheet, k.Records.Where(r => r.Dim != null).Select(r => r.Dim!).ToList(), k.Records, nombre, log);

    /// <summary>QA de una hoja cualquiera (generada ahora o abierta de disco con --reqa). <paramref name="records"/> solo
    /// se usa para descartar los falsos positivos de cobertura documentados.</summary>
    public static ResumenCalidad Analizar(Sheet sheet, List<GeneralDimension> dims, IReadOnlyList<DimRecord> records, string nombre, Action<string> log)
    {
        var orto = sheet.DrawingViews.Cast<DrawingView>().ToArray();
        var obstaculos = Obstaculos(sheet);
        var rep = DrawingQualityAnalyzer.Analyze(nombre, sheet, dims, orto, obstaculos, QualityChecks.ForPart);
        // Falsos positivos de COBERTURA del analizador reutilizado (solo reconoce cotas de diámetro/radio sobre la propia
        // circunferencia). Se da por cubierta una circunferencia de radio R si el plano define ese diámetro por:
        //  · una nota «N× Øa» (práctica ISO para elementos repetidos; en roscas el Ø modelado es el de la tabla, ±0,2 mm);
        //  · una cota LINEAL con símbolo Ø o M en la vista longitudinal o en el corte (práctica ISO en piezas de revolución);
        //  · una cota Ø o R de ese valor en otra vista (p. ej. hombros que el corte muestra detrás del plano de corte);
        //  · la nota de un chaflán c×45° sobre un Ø acotado: la arista del chaflán se ve como circunferencia de Ø ± 2c.
        //  · la columna «taladro» de una tabla de taladros (R-P8, E-061).
        static bool EsDiametral(DimRecord r) => r.Tipo is "nota" or "diametro" || (r.Tipo == "tabla" && r.Feature.StartsWith("Ø"))
            || (r.Tipo == "lineal" && (r.Texto.Contains('Ø') || r.Texto.StartsWith("M") || r.Feature.Contains("Ø") || r.Feature.Contains("diámetro") || r.Feature.Contains("agujero")));
        var diametros = records.Where(r => r.Ok && EsDiametral(r)).Select(r => r.ValorEsperadoMm)
            .Concat(records.Where(r => r.Ok && r.Tipo == "radio").Select(r => 2 * r.ValorEsperadoMm)).ToList();
        var chaflanes = records.Where(r => r.Ok && r.Tipo == "nota" && r.Feature.ToLowerInvariant().Contains("chafl")).Select(r => r.ValorEsperadoMm).Distinct().ToList();
        var falsos = rep.Issues.Where(i => i.Category == "cobertura" && System.Text.RegularExpressions.Regex.Match(i.Message, @"R=(\d+(?:,\d+)?) mm") is { Success: true } m
                                           && double.TryParse(m.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rr)
                                           && (diametros.Any(d => Math.Abs(d - 2 * rr) <= 0.2)
                                               // Circunferencia de la arista de un chaflán c×45° (Ø ± 2c): la define la nota del chaflán.
                                               || chaflanes.Any(c => diametros.Any(d => Math.Abs(Math.Abs(d - 2 * rr) - 2 * c) <= 0.2)))).ToList();
        foreach (var f in falsos) rep.Issues.Remove(f);
        // Falso positivo de «duplicados» (el analizador compara solo tipo y valor entre vistas): en las escuadras la cota Z
        // sitúa los taladros del ala horizontal en planta y la W los del ala VERTICAL en la lateral; comparten valor pero son
        // elementos distintos, y quitar una dejaría sin situar los taladros de un ala. Solo se descarta si todas las parejas
        // de igual valor en vistas distintas corresponden a features distintas.
        var lineales = records.Where(r => r.Tipo == "lineal" && r.Ok).ToList();
        var repetidas = lineales.GroupBy(r => Math.Round(r.ValorEsperadoMm, 3)).Where(g => g.Select(r => r.Vista).Distinct().Count() > 1).ToList();
        if (repetidas.Count > 0 && repetidas.All(g => g.GroupBy(r => r.Vista).All(v => v.Count() == 1) && g.Select(r => r.Feature).Distinct().Count() == g.Count()))
        {
            var dup = rep.Issues.Where(i => i.Category == "duplicados").ToList();
            foreach (var f in dup) rep.Issues.Remove(f);
            if (dup.Count > 0) rep.Statistics["duplicados_features_distintas_descartados"] = dup.Count.ToString();
        }
        DrawingQualityAnalyzer.Rescore(rep);
        if (falsos.Count > 0) { rep.Statistics["cobertura_falsos_positivos_descartados"] = falsos.Count.ToString(); }
        // REGLA PROPIA (el analizador reutilizado no la comprueba): ningún texto de cota sobre la línea de cota, las
        // auxiliares o la directriz de otra cota, ni sobre una línea de centros. Cada caso es un error y resta 5 puntos.
        string Etiqueta(GeneralDimension d) { try { return d.Text.Text; } catch { return "(cota)"; } }
        var medidor = new Medidor(sheet, dims, obstaculos, InventorSheet.UsableRect(sheet), CajasAnotacion(sheet));
        // Falso positivo de «invade-vista» del analizador reutilizado: usa la caja del texto alineada con los ejes, que en
        // un texto en diagonal (Ø y radios) es mucho mayor que el texto. Se descarta si la caja ORIENTADA no toca nada.
        var limpias = dims.Where(d => !medidor.InvadeObstaculo(d)).Select(Etiqueta).ToHashSet();
        var falsosInvade = rep.Issues.Where(i => i.Category == "invade-vista" && System.Text.RegularExpressions.Regex.Match(i.Message, "'(.*)'") is { Success: true } mm
                                                 && limpias.Contains(mm.Groups[1].Value)
                                                 && !dims.Any(d => Etiqueta(d) == mm.Groups[1].Value && medidor.InvadeObstaculo(d))).ToList();
        foreach (var f in falsosInvade) rep.Issues.Remove(f);
        if (falsosInvade.Count > 0) { DrawingQualityAnalyzer.Rescore(rep); rep.Statistics["invade_vista_falsos_positivos_caja"] = falsosInvade.Count.ToString(); }
        var sobre = medidor.TextosSobreLineas();
        foreach (var (texto, linea) in sobre)
            rep.AddError("texto-sobre-linea", $"El texto de '{Etiqueta(texto)}' queda sobre " + (linea == null ? "una línea de centros o la directriz de una nota o símbolo." : $"una línea de la cota '{Etiqueta(linea)}'."));
        var sobreAnot = medidor.LineasSobreAnotaciones();
        foreach (var d in sobreAnot)
            rep.AddError("texto-sobre-linea", $"Una línea de la cota '{Etiqueta(d)}' pasa sobre el texto de una nota o de un símbolo.");
        rep.Statistics["texto_sobre_linea"] = (sobre.Count + sobreAnot.Count).ToString();
        var puntuacion = Math.Max(0, rep.OverallScore - 5 * (sobre.Count + sobreAnot.Count));
        var inc = rep.Issues.Where(i => i.Severity != QualitySeverity.Info).Select(i => $"{i.Severity}/{i.Category}: {i.Message}").ToList();
        log($"    QA: {puntuacion}/100 ({rep.ErrorCount} errores, {rep.WarningCount} avisos; texto sobre línea: {sobre.Count + sobreAnot.Count})");
        foreach (var i in inc.Take(6)) log($"      · {i}");
        return new ResumenCalidad(puntuacion, rep.ErrorCount, rep.WarningCount, inc, new Dictionary<string, string>(rep.Statistics));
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
