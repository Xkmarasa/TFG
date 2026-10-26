using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Inventor;

namespace SyntheticGen;

/// <summary>
/// Herramientas de investigación del TFG que usan código reutilizado de 3DDescomposer (E-069). El producto no las usa:
///  · el optimizador global de colocación, que se mantiene para reproducir el dataset v1.0 y sus A/B;
///  · los obstáculos tal como los lee el QA reutilizado, para que el instrumento de medida del TFG no cambie.
/// </summary>
public static class Investigacion
{
    static double Peso(string? prioridad) => prioridad switch { "P0" => 3.0, "P1" => 1.5, _ => 1.0 };

    /// <summary>Obstáculos leídos con el lector reutilizado: vistas, notas, símbolos de rugosidad, cajetín y etiquetas de corte.</summary>
    internal static List<ViewObstacles> ObstaculosReutilizados(Sheet sheet)
    {
        var obs = new List<ViewObstacles>();
        foreach (DrawingView v in sheet.DrawingViews)
            if (DrawingLayoutHelpers.ReadViewObstacles(v) is { } o) obs.Add(o);
        void Caja(Func<Box2d> f) { try { obs.Add(new ViewObstacles(InventorSheet.Box(f()), Array.Empty<LayoutSegment>())); } catch { } }
        foreach (LeaderNote n in sheet.DrawingNotes.LeaderNotes) Caja(() => n.RangeBox);
        foreach (GeneralNote n in sheet.DrawingNotes.GeneralNotes) Caja(() => n.RangeBox);
        foreach (SurfaceTextureSymbol s in sheet.SurfaceTextureSymbols)
            try { var q = s.Position; obs.Add(new ViewObstacles(new LayoutBox(q.X - 0.6, q.X + 0.6, q.Y - 0.2, q.Y + 0.8), Array.Empty<LayoutSegment>())); } catch { }
        Caja(() => sheet.TitleBlock.RangeBox);
        foreach (var e in Pipeline.EtiquetasDeCorte(sheet)) obs.Add(new ViewObstacles(new LayoutBox(e.X0, e.X1, e.Y0, e.Y1), Array.Empty<LayoutSegment>()));
        return obs;
    }

    /// <summary>
    /// Colocación global con el <c>DimensionLayoutOptimizer</c> reutilizado (§46–47), seguida de la guardia de realidad: un
    /// movimiento que deja su cota peor medida con el <see cref="Medidor"/> se deshace. Los parámetros salen de la
    /// NormaDibujo del TFG, no de la configuración calibrada con los planos de la empresa del proyecto previo.
    /// </summary>
    internal static Pipeline.ResultadoOptimizador OptimizadorReutilizado(DrawingKit k, List<DimRecord> regs, List<GeneralDimension> orden, Medidor medidor,
        Dictionary<GeneralDimension, (double X, double Y)> antes, NormaDibujo norma, Action<string> log)
    {
        var prio = regs.ToDictionary(r => r.Dim!, r => r.Prioridad ?? Anotaciones.Prioridad(r));
        var items = new List<DimensionLayoutOptimizer.Item>();
        foreach (var d in orden)
        {
            var inp = SnapshotReader.TryReadLayoutInput(d)!.Value;
            var box = inp.RawTextBox;
            // Las cotas de una serie tienen su fila como CONTRATO (RowBandCm): pueden deslizarse a lo largo de la línea,
            // pero salir de la fila rompe la separación ISO entre paralelas (§12).
            var id = regs.First(r => r.Dim == d).Id;
            var enSerie = k.Intenciones?.FirstOrDefault(i => i.Id == id)?.Grupo != null;
            var coste = k.Intenciones?.FirstOrDefault(i => i.Id == id)?.CosteMovimiento ?? Peso(prio.GetValueOrDefault(d));
            items.Add(new DimensionLayoutOptimizer.Item(box, box.Width >= box.Height, Shape: inp.Shape, DisplacementWeight: coste,
                RowBandCm: enSerie ? 0.1 : null));
        }
        var util = InventorSheet.UsableRect(k.Sheet);
        var obs = ObstaculosReutilizados(k.Sheet);
        // Regiones libres de la hoja a las que llevar el texto de un Ø/radio con directriz si junto a la pieza no cabe.
        var libres = new List<(double X, double Y)>();
        for (var x = util.MinX + 1.5; x < util.MaxX - 1.5; x += 1.0)
            for (var y = util.MinY + 0.8; y < util.MaxY - 0.8; y += 1.0)
            {
                var caja = new LayoutBox(x - 1.5, x + 1.5, y - 0.6, y + 0.6);
                if (obs.All(o => !caja.IntersectsInflated(o.Bounds, 0.3)) && items.All(i => !caja.IntersectsInflated(i.Box, 0.3)))
                    libres.Add((x, y));
            }
        libres = libres.OrderBy(q => items.Min(i => Math.Abs((i.Box.MinX + i.Box.MaxX) / 2 - q.X) + Math.Abs((i.Box.MinY + i.Box.MaxY) / 2 - q.Y))).Take(40).ToList();
        var settings = new DimensionLayoutOptimizer.Settings(util, obs, ViewGap: 0.0, DimensionGap: norma.SeparacionMinTextoCm,
            StepCm: norma.PasoFilaCm / 2, MaxStepsPerDirection: 10, RestartCount: 4, FreeRegionPoints: libres);
        if (System.Environment.GetEnvironmentVariable("SG_DEBUG") == "1")
            for (var i = 0; i < items.Count; i++)
                for (var j = 0; j < obs.Count; j++)
                    if (obs[j].Invades(items[i].Box, 0.0))
                        log($"    [debug] {regs.First(r => r.Dim == orden[i]).Id} invade obstáculo {j} ({obs[j].Bounds.MinX:0.0},{obs[j].Bounds.MinY:0.0})–({obs[j].Bounds.MaxX:0.0},{obs[j].Bounds.MaxY:0.0}) segs={obs[j].Segments.Count} · caja ({items[i].Box.MinX:0.00},{items[i].Box.MinY:0.00})–({items[i].Box.MaxX:0.00},{items[i].Box.MaxY:0.00})");

        var res = DimensionLayoutOptimizer.Arrange(items, settings);
        // GUARDIA de realidad: el optimizador decide con la caja de texto PREVISTA, pero al mover el texto de un radio o de un
        // Ø Inventor lo reorienta y la caja real cambia. Si un movimiento deja su cota peor medida, se deshace.
        var violAntes = orden.ToDictionary(d => d, d => medidor.Violaciones(d));
        DrawingLayoutHelpers.ApplyDimensionArrangement(k.App, orden, res, m => log("    " + m), "[colocación]");
        try { k.Sheet.Update(); } catch { }
        foreach (var d in orden) medidor.Refrescar(d);
        var revertidas = 0;
        for (var i = 0; i < orden.Count; i++)
        {
            if (res.Placements[i].Dx == 0 && res.Placements[i].Dy == 0) continue;
            var d = orden[i];
            if (medidor.Violaciones(d) <= violAntes[d]) continue;
            try { var (x0, y0) = antes[d]; d.Text.Origin = k.P(x0, y0); revertidas++; } catch { }
        }
        if (revertidas > 0)
        {
            try { k.Sheet.Update(); } catch { }
            foreach (var d in orden) medidor.Refrescar(d);
            log($"    guardia: {revertidas} movimiento(s) deshecho(s) por empeorar la posición real");
        }
        return new Pipeline.ResultadoOptimizador(res.InitialScore, res.FinalScore, res.UnresolvedConflicts, res.LineCrossings, revertidas);
    }

    /// <summary>QA reutilizado de 3DDescomposer (DrawingQualityAnalyzer) del plano en construcción: instrumento de medida del TFG.</summary>
    public static Pipeline.ResumenCalidad Validar(DrawingKit k, string nombre, Action<string> log) =>
        Analizar(k.Sheet, k.Records.Where(r => r.Dim != null).Select(r => r.Dim!).ToList(), k.Records, nombre, log);

    /// <summary>QA de una hoja cualquiera (generada ahora o abierta de disco con --reqa). <paramref name="records"/> solo
    /// se usa para descartar los falsos positivos de cobertura documentados.</summary>
    public static Pipeline.ResumenCalidad Analizar(Sheet sheet, List<GeneralDimension> dims, IReadOnlyList<DimRecord> records, string nombre, Action<string> log)
    {
        var orto = sheet.DrawingViews.Cast<DrawingView>().ToArray();
        var rep = DrawingQualityAnalyzer.Analyze(nombre, sheet, dims, orto, Investigacion.ObstaculosReutilizados(sheet), QualityChecks.ForPart);
        // Falsos positivos de COBERTURA del analizador reutilizado (solo reconoce cotas de diámetro/radio sobre la propia
        // circunferencia). Se da por cubierta una circunferencia de radio R si el plano define ese diámetro por:
        //  · una nota «N× Øa» (práctica ISO para elementos repetidos; en roscas el Ø modelado es el de la tabla, ±0,2 mm);
        //  · una cota LINEAL con símbolo Ø o M en la vista longitudinal o en el corte (práctica ISO en piezas de revolución);
        //  · una cota Ø o R de ese valor en otra vista (p. ej. hombros que el corte muestra detrás del plano de corte);
        //  · la nota de un chaflán c×45° sobre un Ø acotado: la arista del chaflán se ve como circunferencia de Ø ± 2c.
        //  · la columna «taladro» de una tabla de taladros (R-P8, E-061), y el radio de las filas de ventanas, colisos,
        //    entallas y esquinas recortadas (E-121).
        static bool EsDiametral(DimRecord r) => r.Tipo is "nota" or "diametro" || (r.Tipo == "tabla" && r.Feature.StartsWith("Ø"))
            || (r.Tipo == "lineal" && (r.Texto.Contains('Ø') || r.Texto.StartsWith("M") || r.Feature.Contains("Ø") || r.Feature.Contains("diámetro") || r.Feature.Contains("agujero")));
        var diametros = records.Where(r => r.Ok && EsDiametral(r)).Select(r => r.ValorEsperadoMm)
            .Concat(records.Where(r => r.Ok && (r.Tipo == "radio" || r.Tipo == "tabla" && r.Feature.StartsWith("R "))).Select(r => 2 * r.ValorEsperadoMm)).ToList();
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
        var medidor = Pipeline.MedidorDe(sheet, dims);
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
        return new Pipeline.ResumenCalidad(puntuacion, rep.ErrorCount, rep.WarningCount, inc, new Dictionary<string, string>(rep.Statistics));
    }
}
