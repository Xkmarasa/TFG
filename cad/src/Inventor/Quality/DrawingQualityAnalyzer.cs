using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Fase de validación automática que corre justo después de organizar cada plano (pieza o
/// estructura), antes de guardarlo. <b>No decide qué cotas deben existir</b> — eso lo sigue
/// haciendo <c>Retrieve Dimensions</c> (pieza) o <c>AddPositionDimensions</c> (estructura), y
/// sigue siendo la fuente semántica principal. Este analizador **nunca modifica geometría, nunca
/// mueve texto, nunca crea ni borra cotas** — su única responsabilidad es leer el plano ya
/// terminado y producir un <see cref="QualityReport"/>. No recupera la filosofía del pipeline
/// abandonado en su día (`StructuralAnalyzer → ConstructionAnalyzer → DimensionPlanner →
/// CoverageChecker`, ver CONTEXTO_PROYECTO.md §8): aquel decidía QUÉ acotar mediante heurísticas
/// geométricas y resultó frágil por construcción; este solo comprueba si el resultado que ya
/// generaron los builders es coherente, legible y utilizable para fabricación — un rol de
/// aseguramiento de calidad (QA), no de generación.
///
/// Mide contra la MISMA geometría que optimizó el layout (2026-07-08): la línea de cota real
/// dibujada por Inventor (<see cref="DrawingLayoutHelpers.TryGetDimensionShape"/>, no la cuerda
/// entre anclajes, que cae dentro de la pieza y generaba cruces fantasma incorregibles), las
/// curvas reales de cada vista (<see cref="ViewObstacles"/>, no su rectángulo envolvente — el
/// espacio vacío interior de una vista es sitio legítimo para una cota) y el mismo borde útil
/// que usa el optimizador (border − OuterMarginCm).
/// </summary>
internal static class DrawingQualityAnalyzer
{
    // Pesos de la puntuación global. Ajustables sin tocar lógica — no se usan para modificar el
    // plano, solo para comparar versiones del algoritmo entre sí. Categorías separadas por
    // fiabilidad de la medida: un solape de textos (medida exacta) pesa más que pisar una curva
    // de vista (aproximación por segmentos) y este más que un cruce de líneas (menor gravedad
    // visual y única medida donde quedan cruces estructurales irresolubles por layout).
    private const int TextOverlapPenalty      = 5;
    private const int ViewInvasionPenalty     = 4;
    private const int LineCrossingPenalty     = 2;
    private const int OutOfSheetPenalty       = 10;
    private const int GeometryMismatchPenalty = 8;
    private const int RedundancyPenalty       = 3;
    private const int DuplicatePenalty        = 3;
    private const int CoverageMissingPenalty  = 6;
    private const int OverallMissingPenalty   = 4; // falta cota general de contorno (envolvente)
    // Cobertura de UNIÓN (estructuras): tramos de montaje entre piezas que quedaron sin cota.
    // La detecta el GENERADOR (UnionCoverage, StructureDrawingBuilder) — este analizador solo lee
    // el papel y no sabe qué tramos se esperaban — y se incorpora al informe vía Rescore. Mismo
    // peso que la cobertura de pieza: ambas miden "falta una medida necesaria para el propósito".
    private const int UnionCoveragePenalty    = 6;
    // Tabla de información de pieza (la detecta el generador, PartDrawingBuilder, vía Rescore):
    // una cota/ángulo cuyo texto pisa la tabla pesa como invadir una vista; una tabla que
    // sobresale del borde útil o pisa el cajetín es información ILEGIBLE/perdida — grave.
    private const int TableOverlapPenalty     = 4;
    private const int TablePlacementPenalty   = 8;

    private const double RedundancyToleranceCm = 0.01; // 0,1 mm — igual que GeometryMismatchToleranceCm
    // Piso mínimo para participar como sumando en una cadena — sin esto, cualquier cota minúscula
    // real del modelo (un achaflanado de 0,5 mm, p.ej.) "cuadra" con casi cualquier otra cota por
    // pura coincidencia de redondeo, porque su magnitud es del mismo orden que la tolerancia.
    // Confirmado en ejecución real contra una pieza real: sin este piso, más del 90% de los
    // avisos eran falsos positivos de este tipo (ver CONTEXTO_PROYECTO.md).
    private const double RedundancyMinAddendCm = 0.5; // 5 mm
    // Dos cotas encadenan solo si COMPARTEN físicamente el anclaje en papel (misma arista) — la
    // coincidencia numérica sola (a+b≈c entre cotas sin relación) ya no basta para avisar.
    private const double ChainAnchorToleranceCm = 0.05;
    private const int MaxCurvesScannedForCoverage = 4000; // mismo límite que el resto del proyecto
    // Tolerancia para considerar que una cota de radio/diámetro "cubre" una arista circular por
    // VALOR (0,01 mm): ambos valores salen del mismo modelo, así que solo absorbe error de coma
    // flotante, no diferencias reales.
    private const double CoverageRadiusToleranceCm = 0.001;

    private static readonly Dictionary<string, int> CategoryPenalties = new()
    {
        ["solape"] = TextOverlapPenalty,
        ["invade-vista"] = ViewInvasionPenalty,
        ["cruce-linea"] = LineCrossingPenalty,
        ["fuera-de-hoja"] = OutOfSheetPenalty,
        ["consistencia-geometrica"] = GeometryMismatchPenalty,
        ["redundancia"] = RedundancyPenalty,
        ["duplicados"] = DuplicatePenalty,
        ["cobertura"] = CoverageMissingPenalty,
        ["acotacion-general"] = OverallMissingPenalty,
        [UnionCoverage.Category] = UnionCoveragePenalty,
        ["solape-tabla"] = TableOverlapPenalty,
        ["tabla-colocacion"] = TablePlacementPenalty,
    };

    private readonly record struct DimText(GeneralDimension Dim, LayoutBox Box, string Label);

    /// <summary>
    /// Analiza el plano ya organizado (tras <c>ApplyDimensionArrangement</c>, antes de
    /// <c>SaveAs</c>). Puramente de lectura: ninguna de las comprobaciones internas escribe nada
    /// en Inventor.
    /// </summary>
    /// <param name="coverageViews">Vistas ortogonales — únicas donde la cobertura de
    /// agujeros/radios tiene sentido (en la isométrica los círculos proyectan elipses).</param>
    /// <param name="views">Obstáculos de TODAS las vistas (isométrica incluida), los mismos que
    /// usó el optimizador — ver <see cref="DrawingLayoutHelpers.ReadViewObstacles"/>.</param>
    /// <param name="checks">Qué comprobaciones aplican a este tipo de plano — ver
    /// <see cref="QualityChecks"/> (pieza: todas; estructura: sin cobertura, sin redundancia,
    /// sin duplicados por valor).</param>
    public static QualityReport Analyze(
        string drawingName, Sheet sheet, List<GeneralDimension> dims, DrawingView[] coverageViews,
        IReadOnlyList<ViewObstacles> views, QualityChecks checks)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var report = new QualityReport { DrawingName = drawingName };

        RefreshDrawingState(sheet);
        var texts = ReadTextBoxes(dims);

        // Mismo borde útil que el optimizador (border − OuterMarginCm): antes el QA comparaba
        // contra el border crudo y una cota a 0,6 cm del borde contaba como conflicto para
        // escalar de hoja pero puntuaba 100 aquí — dos umbrales distintos para el mismo defecto.
        var sheetInner = InventorSheet.UsableRect(sheet);

        AnalyzeOutOfSheet(report, texts, dims, sheetInner);
        AnalyzeTextCollisions(report, texts, views);
        AnalyzeDimensionLineCrossings(report, dims);
        AnalyzeDuplicates(report, dims, views, checks.CrossViewValueDuplicates);
        if (checks.Redundancy)
            AnalyzeRedundantChains(report, dims, views);
        AnalyzeGeometryConsistency(report, dims);
        if (checks.Coverage)
        {
            AnalyzeCoverage(report, dims, coverageViews);
            // Completitud para fabricar: además de agujeros/radios, la pieza debe llevar su cota
            // general de contorno (envolvente). Solo en planos de pieza (coverage), no en
            // estructuras (que acotan posiciones, no el contorno de una pieza).
            AnalyzeOverallDimensions(report, dims, coverageViews);
        }
        AnalyzeReadability(report, texts, views, sheetInner);
        AddPresentationMetrics(report, texts, dims);

        // ── 🔍 RECUENTO extensión→CONTORNO (revisión visual del usuario, 99ª; ISO 129) ─────────
        // `cruce-linea` solo cuenta cota↔cota; la revisión de P010/P004 señaló extensiones que
        // atraviesan el contorno de la pieza y aquí eso era invisible. OBSERVACIONAL (doctrina
        // «recuento antes de regla», C3): estadística informativa, sin incidencia ni score —
        // cuando el recuento acumule corpus, la regla (si procede) tendrá su número.
        try
        {
            var extContorno = 0;
            foreach (var dim in dims)
            {
                var shp = DrawingLayoutHelpers.TryGetDimensionShape(dim);
                if (shp == null) continue;
                var segs = shp.SegmentsAt(0, 0);
                foreach (var s in segs)
                {
                    var cruzo = false;
                    foreach (var v in views)
                    {
                        foreach (var c in v.Segments)
                        {
                            if (Math.Min(s.Ax, s.Bx) > Math.Max(c.Ax, c.Bx) || Math.Max(s.Ax, s.Bx) < Math.Min(c.Ax, c.Bx) ||
                                Math.Min(s.Ay, s.By) > Math.Max(c.Ay, c.By) || Math.Max(s.Ay, s.By) < Math.Min(c.Ay, c.By))
                                continue;
                            if (SheetGeometry.SegmentsCross(s, c)) { cruzo = true; break; }
                        }
                        if (cruzo) break;
                    }
                    if (cruzo) extContorno++;
                }
            }
            report.Statistics["cruces_extension_contorno"] = extContorno.ToString();
        }
        catch { /* observación: jamás tumba el análisis */ }

        if (EnableProfessionalRules)
            AnalyzeProfessionalRules(report, texts, dims, coverageViews, sheet);

        stopwatch.Stop();
        report.Statistics["cotas"] = dims.Count.ToString();
        report.Statistics["cotas_angulares"] = dims.Count(d => d is AngularGeneralDimension).ToString();
        report.Statistics["vistas"] = views.Count.ToString();
        report.Statistics["tiempo_analisis_ms"] = stopwatch.ElapsedMilliseconds.ToString();

        report.OverallScore = ComputeScore(report);
        return report;
    }

    /// <summary>Vuelca el informe al log (misma convención que el resto de la tubería) — el
    /// llamador decide si además lo persiste en disco junto al .idw.</summary>
    public static void LogSummary(QualityReport report, Action<string> log, string logPrefix)
    {
        log($"{logPrefix} Calidad del plano: score {report.OverallScore}/100 " +
            $"({report.ErrorCount} error(es), {report.WarningCount} warning(s)).");

        foreach (var issue in report.Issues.Where(i => i.Severity == QualitySeverity.Error))
            log($"{logPrefix}   [ERROR] [{issue.Category}] {issue.Message}");
        foreach (var issue in report.Issues.Where(i => i.Severity == QualitySeverity.Warning))
            log($"{logPrefix}   [WARN] [{issue.Category}] {issue.Message}");
    }

    /// <summary>
    /// Recalcula el score tras añadir al informe incidencias que conoce el GENERADOR y no este
    /// analizador (hoy: la cobertura de unión de estructuras — <see cref="UnionCoverage.ApplyTo"/>).
    /// Mantiene la puntuación como autoridad única de esta clase: los pesos por categoría no se
    /// duplican fuera.
    /// </summary>
    public static void Rescore(QualityReport report) =>
        report.OverallScore = ComputeScore(report);

    private static int ComputeScore(QualityReport report)
    {
        var score = 100;
        foreach (var issue in report.Issues)
        {
            if (!CategoryPenalties.TryGetValue(issue.Category, out var penalty))
                continue;

            // QA proporcional (40ª tanda): la penalización escala con el PESO de la incidencia
            // (fracción del defecto — hoy solo la cobertura de unión emite pesos <1; todo lo
            // demás lleva 1.0 y paga la penalización completa, como siempre). Suelo de 1 punto:
            // por pequeña que sea la fracción, un defecto real nunca sale gratis del score.
            score -= Math.Max(1, (int)Math.Round(penalty * issue.Weight, MidpointRounding.AwayFromZero));
        }
        return Math.Clamp(score, 0, 100);
    }

    // Etiqueta legible de la cota para los mensajes. Si el texto no se puede leer, el valor de
    // modelo formateado es casi siempre suficiente para localizarla en el plano — el '(cota)'
    // anónimo de antes dejaba avisos imposibles de accionar (visto en P002).
    private static string SafeText(GeneralDimension dim)
    {
        try { return dim.Text.Text; } catch { }
        try
        {
            var value = DrawingLayoutHelpers.EffectiveModelValue(dim);
            return dim is AngularGeneralDimension
                ? $"{value * 180.0 / Math.PI:F1}°"
                : $"{value * 10:F2}";
        }
        catch { }
        return "(cota)";
    }

    private static void RefreshDrawingState(Sheet sheet)
    {
        try
        {
            SheetUpdateMeter.Update(sheet);
        }
        catch
        {
            // Si el update falla seguimos con la lectura actual; el analizador sigue siendo útil.
        }
    }

    // Margen con el que se infla la caja de una cota ANGULAR — el arco se extiende más allá del
    // número, así que el QA lo trata como área ocupada IGUAL que el optimizador (mismo criterio,
    // ver DrawingLayoutHelpers.ComputeDimensionArrangement). Sin esto, el QA no veía solapes del
    // arco angular que el optimizador sí intenta evitar — incoherencia entre lo que se organiza y
    // lo que se puntúa.
    private static readonly double AngularBoxMarginCm =
        DrawingLayoutHelpers.AngularDimensionExtraMarginCm + DrawingLayoutHelpers.DimensionTextSafetyMarginCm;

    private static List<DimText> ReadTextBoxes(List<GeneralDimension> dims)
    {
        var texts = new List<DimText>(dims.Count);
        foreach (var dim in dims)
        {
            try
            {
                var box = InventorSheet.Box(dim.Text.RangeBox);
                if (dim is AngularGeneralDimension)
                    box = box.Inflate(AngularBoxMarginCm);
                texts.Add(new DimText(dim, box, SafeText(dim)));
            }
            catch
            {
                // Si no se puede leer la posición de esta cota, no participa en los análisis
                // basados en posición (colisión, fuera de hoja, legibilidad) — el resto de
                // análisis (duplicados, consistencia, cobertura) no dependen del texto.
            }
        }
        return texts;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  1. Solapes — texto-texto (exacto), texto-geometría de vista, cruce de líneas de cota.
    // ─────────────────────────────────────────────────────────────────────────

    private static void AnalyzeOutOfSheet(
        QualityReport report, List<DimText> texts, List<GeneralDimension> dims, LayoutBox sheetInner)
    {
        foreach (var t in texts)
        {
            if (!t.Box.ContainedIn(sheetInner))
                report.AddError("fuera-de-hoja", $"El texto de la cota '{t.Label}' queda fuera del borde útil de la hoja.");
        }

        // 93ª (petición del usuario) — la GEOMETRÍA DIBUJADA también tiene que caber: el leader de
        // un radio o la línea de una lineal podían salirse del borde útil con el texto dentro, y
        // ni el optimizador ni este QA lo veían. Se mide con la MISMA DimensionShape que optimizó
        // el layout (anti-divergencia: lo que aquí se marca es exactamente lo que allí se penaliza).
        // Ligado al mismo interruptor que el coste del optimizador — si no, el QA marcaría un
        // defecto que el generador no está intentando evitar.
        if (!DrawingLayoutHelpers.EnforceGeometryInsideSheet) return;
        foreach (var dim in dims)
        {
            var shape = DrawingLayoutHelpers.TryGetDimensionShape(dim);
            if (shape == null) continue;
            var segments = shape.SegmentsAt(0, 0);
            if (segments.Length == 0 || SheetGeometry.SegmentsInside(segments, sheetInner)) continue;

            var desborde = SheetGeometry.OutsideOvershootCm(segments, sheetInner);

            // 93ª-sexies — SEVERIDAD SEGÚN LO QUE EL GENERADOR PODÍA HACER. Un defecto que el
            // rescate SÍ podía corregir y no corrigió es un ERROR (culpa del generador). Uno que
            // NINGUNA posición del texto resuelve —porque la geometría de esa cota no cabe en
            // esta hoja se ponga donde se ponga— no es un fallo de colocación: es una condición
            // del plano, y se reporta como aviso PROFESIONAL (visible, sin gatear el banco).
            // Misma doctrina que los `pro-*`: informar sin convertir en regresión lo inevitable.
            // La lista la publica el rescate (DrawingLayoutHelpers.UnplaceableGeometry).
            var inevitable = DrawingLayoutHelpers.IsGeometryUnplaceable(dim);
            var mensaje = $"La geometría de la cota '{SafeText(dim)}' se sale {desborde * 10:0} mm del borde útil de la hoja.";
            if (inevitable)
                report.AddWarning("pro-fuera-de-hoja",
                    mensaje + " Ninguna posición del texto la mete en hoja: revisar vista/escala.");
            else
                report.AddError("fuera-de-hoja", mensaje);
        }
    }

    private static void AnalyzeTextCollisions(
        QualityReport report, List<DimText> texts, IReadOnlyList<ViewObstacles> views)
    {
        for (var i = 0; i < texts.Count; i++)
        {
            for (var j = i + 1; j < texts.Count; j++)
            {
                if (texts[i].Box.IntersectsInflated(texts[j].Box, gap: 0))
                    report.AddWarning("solape", $"El texto de '{texts[i].Label}' se solapa con el de '{texts[j].Label}'.");
            }

            // Contra las curvas reales dibujadas, no contra el rectángulo de la vista: un texto
            // en el espacio vacío interior (esquina libre, interior de un círculo grande) es
            // delineación válida, no un defecto.
            foreach (var view in views)
            {
                if (view.Invades(texts[i].Box, gap: 0))
                    report.AddWarning("invade-vista", $"El texto de '{texts[i].Label}' pisa geometría dibujada de una vista.");
            }
        }
    }

    // Cruces entre las geometrías REALMENTE dibujadas (línea de cota desplazada + auxiliares,
    // leader, arco discretizado) — la misma DimensionShape que optimizó el layout, así lo que
    // aquí se marca es exactamente lo que el optimizador intentó evitar. La aproximación
    // anterior (cuerda anclaje→anclaje) caía dentro de la pieza: marcaba cruces fantasma
    // imposibles de resolver moviendo textos y no veía los cruces reales a la altura del texto.
    private static void AnalyzeDimensionLineCrossings(QualityReport report, List<GeneralDimension> dims)
    {
        var drawn = new List<(GeneralDimension Dim, LayoutSegment[] Segments, LayoutBox Bounds)>();

        foreach (var dim in dims)
        {
            var shape = DrawingLayoutHelpers.TryGetDimensionShape(dim);
            if (shape == null) continue;

            var segments = shape.SegmentsAt(0, 0);
            if (segments.Length == 0) continue;

            drawn.Add((dim, segments, BoundsOf(segments)));
        }

        for (var i = 0; i < drawn.Count; i++)
        {
            for (var j = i + 1; j < drawn.Count; j++)
            {
                if (!drawn[i].Bounds.IntersectsInflated(drawn[j].Bounds, 0)) continue;

                if (AnySegmentsCross(drawn[i].Segments, drawn[j].Segments))
                {
                    report.AddWarning("cruce-linea",
                        $"La línea de la cota '{SafeText(drawn[i].Dim)}' cruza la de '{SafeText(drawn[j].Dim)}'.");
                }
            }
        }
    }

    private static bool AnySegmentsCross(LayoutSegment[] a, LayoutSegment[] b)
    {
        foreach (var sa in a)
        {
            foreach (var sb in b)
            {
                if (SheetGeometry.SegmentsCross(sa, sb))
                    return true;
            }
        }
        return false;
    }

    private static LayoutBox BoundsOf(LayoutSegment[] segments)
    {
        double minX = double.MaxValue, maxX = double.MinValue;
        double minY = double.MaxValue, maxY = double.MinValue;
        foreach (var s in segments)
        {
            minX = Math.Min(minX, Math.Min(s.Ax, s.Bx));
            maxX = Math.Max(maxX, Math.Max(s.Ax, s.Bx));
            minY = Math.Min(minY, Math.Min(s.Ay, s.By));
            maxY = Math.Max(maxY, Math.Max(s.Ay, s.By));
        }
        return new LayoutBox(minX, maxX, minY, maxY);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  3. Cotas repetidas — red de seguridad de la deduplicación de PartDrawingBuilder, por sus
    //     DOS vías reales: (a) misma arista de modelo (TransientKey), que en cotas de Retrieve
    //     devuelve null y por tanto casi nunca agrupa — se conserva por si acaso; (b) misma
    //     (tipo, valor) en vistas DISTINTAS, la vía que de verdad falló en P011 ('1800'
    //     recuperado en 4 vistas) y a la que este chequeo era ciego. En condiciones normales
    //     ambas deberían dar siempre 0.
    // ─────────────────────────────────────────────────────────────────────────

    private static void AnalyzeDuplicates(
        QualityReport report, List<GeneralDimension> dims, IReadOnlyList<ViewObstacles> views,
        bool crossViewValueDuplicates)
    {
        var seenByEdge = new Dictionary<string, int>();

        foreach (var dim in dims)
        {
            if (dim is not LinearGeneralDimension linear) continue;

            try
            {
                var k1 = (linear.IntentOne.Geometry as Edge)?.TransientKey;
                var k2 = (linear.IntentTwo.Geometry as Edge)?.TransientKey;
                if (k1 == null || k2 == null) continue;

                var a = Math.Min(k1.Value, k2.Value);
                var b = Math.Max(k1.Value, k2.Value);
                var value = (long)Math.Round(dim.ModelValue * 10000);
                var key = $"{a}_{b}_{value}";

                seenByEdge[key] = seenByEdge.GetValueOrDefault(key) + 1;
            }
            catch
            {
                // Geometría no resoluble: no participa, igual que en el dedup real.
            }
        }

        var duplicateGroups = seenByEdge.Count(kv => kv.Value > 1);
        if (duplicateGroups > 0)
        {
            report.AddWarning("duplicados",
                $"{duplicateGroups} grupo(s) de cotas equivalentes sobre la misma referencia " +
                "geométrica (no debería ocurrir tras la deduplicación entre vistas — revisar).");
        }

        if (!crossViewValueDuplicates) return;

        // Misma clave (tipo, valor) que usa el dedup real (compartida vía DrawingLayoutHelpers)
        // en más de una vista — la vista de cada cota se infiere de en qué bbox de vista caen
        // sus anclajes.
        var viewsByValue = new Dictionary<string, HashSet<int>>();
        foreach (var dim in dims)
        {
            var key = DrawingLayoutHelpers.TryGetDimensionValueKey(dim);
            if (key == null) continue;

            var anchor = TryGetDimensionAnchorPoint(dim);
            if (anchor == null) continue;

            var viewIndex = FindContainingView(views, anchor.Value.X, anchor.Value.Y);
            if (viewIndex < 0) continue;

            if (!viewsByValue.TryGetValue(key, out var set))
                viewsByValue[key] = set = new HashSet<int>();
            set.Add(viewIndex);
        }

        var crossViewGroups = viewsByValue.Count(kv => kv.Value.Count > 1);
        if (crossViewGroups > 0)
        {
            report.AddWarning("duplicados",
                $"{crossViewGroups} medida(s) repetidas en más de una vista con el mismo tipo y valor " +
                "(la deduplicación por valor debería haber conservado una sola — revisar).");
        }
    }

    private static int FindContainingView(IReadOnlyList<ViewObstacles> views, double x, double y)
    {
        for (var i = 0; i < views.Count; i++)
        {
            var b = views[i].Bounds;
            if (x >= b.MinX && x <= b.MaxX && y >= b.MinY && y <= b.MaxY)
                return i;
        }
        return -1;
    }

    // Punto representativo de la cota EN su vista (los anclajes caen sobre la geometría
    // dibujada; el texto puede estar fuera del bbox de la vista).
    private static (double X, double Y)? TryGetDimensionAnchorPoint(GeneralDimension dim)
    {
        try
        {
            switch (dim)
            {
                case LinearGeneralDimension linear:
                {
                    var a = linear.IntentOne.PointOnSheet;
                    var b = linear.IntentTwo.PointOnSheet;
                    return ((a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0);
                }
                case RadiusGeneralDimension radius:
                {
                    var p = radius.Intent.PointOnSheet;
                    return (p.X, p.Y);
                }
                case DiameterGeneralDimension diameter:
                {
                    var p = diameter.Intent.PointOnSheet;
                    return (p.X, p.Y);
                }
                case AngularGeneralDimension angular:
                {
                    if (angular.DimensionLine is Arc2d arc)
                        return (arc.Center.X, arc.Center.Y);
                    break;
                }
            }
        }
        catch
        {
            // Sin anclaje resoluble: la cota no participa en los análisis por vista.
        }
        return null;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  4. Cadenas redundantes — p.ej. 20+30+50=100 ya acotado por separado. Además de que los
    //     valores sumen, ahora se exige la GEOMETRÍA de una cadena real: mismos ejes, misma
    //     vista, los dos sumandos compartiendo anclaje en papel (la arista donde termina uno y
    //     empieza el otro) y el total abarcando exactamente la unión. Antes bastaba la
    //     coincidencia numérica entre cotas del mismo DimensionType aunque estuvieran en vistas
    //     distintas y sin relación — el aviso era una lotería de redondeos. Sigue siendo Warning
    //     para revisión humana, nunca una decisión automática (ver §8).
    // ─────────────────────────────────────────────────────────────────────────

    private readonly record struct ChainEntry(
        GeneralDimension Dim, double Value, double Lo, double Hi, int ViewIndex, bool AxisX);

    private static void AnalyzeRedundantChains(
        QualityReport report, List<GeneralDimension> dims, IReadOnlyList<ViewObstacles> views)
    {
        var entries = new List<ChainEntry>();

        foreach (var dim in dims.OfType<LinearGeneralDimension>())
        {
            try
            {
                var a = dim.IntentOne.PointOnSheet;
                var b = dim.IntentTwo.PointOnSheet;
                var dx = Math.Abs(b.X - a.X);
                var dy = Math.Abs(b.Y - a.Y);

                // Solo cadenas claramente horizontales o verticales — una cota diagonal no
                // encadena de forma bien definida sobre un eje de papel.
                bool axisX;
                if (dx > 4 * dy) axisX = true;
                else if (dy > 4 * dx) axisX = false;
                else continue;

                var viewIndex = FindContainingView(views, (a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0);
                if (viewIndex < 0) continue;

                var p1 = axisX ? a.X : a.Y;
                var p2 = axisX ? b.X : b.Y;

                entries.Add(new ChainEntry(
                    (GeneralDimension)dim, DrawingLayoutHelpers.EffectiveModelValue((GeneralDimension)dim),
                    Math.Min(p1, p2), Math.Max(p1, p2), viewIndex, axisX));
            }
            catch
            {
                // Sin anclajes resolubles no hay cadena que evaluar.
            }
        }

        if (entries.Count < 3) return;

        // Deduplicar por VALORES (no por índices): con features repetidos el mismo triple
        // aparece una vez por cada combinación de cotas equivalentes.
        var reportedValues = new HashSet<(long, long, long)>();

        foreach (var group in entries.GroupBy(e => (e.ViewIndex, e.AxisX)))
        {
            var chain = group.ToList();
            if (chain.Count < 3) continue;

            for (var i = 0; i < chain.Count; i++)
            {
                if (chain[i].Value < RedundancyMinAddendCm) continue;

                for (var j = 0; j < chain.Count; j++)
                {
                    if (j == i || chain[j].Value < RedundancyMinAddendCm) continue;
                    // i termina exactamente donde empieza j (misma arista compartida en papel).
                    if (Math.Abs(chain[i].Hi - chain[j].Lo) > ChainAnchorToleranceCm) continue;

                    for (var k = 0; k < chain.Count; k++)
                    {
                        if (k == i || k == j) continue;
                        // k abarca exactamente la unión de ambos…
                        if (Math.Abs(chain[k].Lo - chain[i].Lo) > ChainAnchorToleranceCm) continue;
                        if (Math.Abs(chain[k].Hi - chain[j].Hi) > ChainAnchorToleranceCm) continue;
                        // …y sus valores lo confirman.
                        if (Math.Abs(chain[i].Value + chain[j].Value - chain[k].Value) > RedundancyToleranceCm) continue;

                        var a = (long)Math.Round(chain[i].Value * 100);
                        var b = (long)Math.Round(chain[j].Value * 100);
                        var c = (long)Math.Round(chain[k].Value * 100);
                        var valueKey = (Math.Min(a, b), Math.Max(a, b), c);
                        if (!reportedValues.Add(valueKey)) continue;

                        report.AddWarning("redundancia",
                            $"'{SafeText(chain[i].Dim)}' + '{SafeText(chain[j].Dim)}' " +
                            $"≈ '{SafeText(chain[k].Dim)}' encadenadas sobre las mismas aristas — posible " +
                            "cadena redundante (cota ya implícita en otras dos).");
                    }
                }
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  5b. Cota general de contorno — completitud para FABRICAR: además de agujeros/radios, la
    //      pieza debe llevar acotada su envolvente (largo y ancho totales). Se compara la cota
    //      lineal MAYOR contra la extensión de la pieza en la vista (view.Width/Height ÷ escala):
    //      si ninguna cota cubre ~la envolvente, probablemente falta la cota general de contorno.
    //      Warning (no Error): una pieza acotada por cadena puede quedarse algo por debajo sin ser
    //      un defecto grave, pero conviene revisarlo antes de fabricar.
    // ─────────────────────────────────────────────────────────────────────────

    private static void AnalyzeOverallDimensions(QualityReport report, List<GeneralDimension> dims, DrawingView[] views)
    {
        // Extensión mayor y menor de la pieza en el plano (para distinguir disco de tira/curvada).
        double extentMaxCm = 0, extentMinCm = 0;
        foreach (var view in views)
        {
            try
            {
                var scale = view.Scale;
                if (scale <= 0) continue;
                var w = view.Width / scale;
                var h = view.Height / scale;
                var big = Math.Max(w, h);
                if (big > extentMaxCm) { extentMaxCm = big; extentMinCm = Math.Min(w, h); }
            }
            catch { }
        }
        if (extentMaxCm <= 0) return;

        double maxOverallCm = 0;
        foreach (var dim in dims)
        {
            try
            {
                if (dim is LinearGeneralDimension or DiameterGeneralDimension)
                    maxOverallCm = Math.Max(maxOverallCm, DrawingLayoutHelpers.EffectiveModelValue(dim));
            }
            catch { }
        }

        report.Statistics["envolvente_mm"] = (extentMaxCm * 10).ToString("F0");
        report.Statistics["cota_mayor_mm"] = (maxOverallCm * 10).ToString("F0");

        if (!DrawingLayoutHelpers.IsOverallDimensioned(dims, extentMaxCm, extentMinCm))
        {
            report.AddWarning("acotacion-general",
                $"No se acota el TAMAÑO TOTAL de la pieza (~{extentMaxCm * 10:F0} mm): falta una cota lineal " +
                "de contorno (largo/ancho) — un ⌀ de curvatura no lo sustituye. Necesaria para fabricar.");
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  6. Consistencia geométrica — NO vuelve a medir geometría aquí (el motor de medición ya
    //     corrió en PartDrawingBuilder.ValidateAgainstGeometry, antes de organizar el plano). Este
    //     analizador solo hace transparente lo que ya ocurrió: si una cota quedó con
    //     ModelValueOverridden = true, la Model Dimension original no coincidía con la geometría
    //     real y fue corregida — se reporta aquí como aviso trazable, no se vuelve a calcular
    //     (evita llamadas COM redundantes) ni se deshace la corrección (ver CONTEXTO_PROYECTO.md,
    //     entrada de la mañana del 2026-07-06: la geometría real es la fuente de verdad para
    //     fabricación, no el valor histórico de diseño).
    // ─────────────────────────────────────────────────────────────────────────

    private static void AnalyzeGeometryConsistency(QualityReport report, List<GeneralDimension> dims)
    {
        foreach (var dim in dims)
        {
            try
            {
                if (!dim.ModelValueOverridden) continue;

                report.AddWarning("consistencia-geometrica",
                    $"Cota corregida automáticamente: la Model Dimension ({dim.ModelValue * 10:F2} mm) no " +
                    $"coincidía con la geometría real del sólido (corregida a {dim.OverrideModelValue * 10:F2} mm).");
            }
            catch
            {
                // Tipo de cota sin ModelValueOverridden accesible (no debería darse en
                // GeneralDimension, pero mejor no tirar el análisis completo por una cota suelta).
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  5. Cobertura — no descubre features nuevos: solo recorre las curvas YA dibujadas en cada
    //     vista (las mismas que ve un delineador) y comprueba si las circulares/arcos tienen ya
    //     una cota de radio/diámetro enganchada a esa arista. No cubre "longitud general
    //     ausente" en esta primera versión (queda como límite conocido).
    // ─────────────────────────────────────────────────────────────────────────

    private static void AnalyzeCoverage(QualityReport report, List<GeneralDimension> dims, DrawingView[] orthoViews)
    {
        // Dos vías de emparejamiento cota↔arista:
        //  a) Por identidad de arista (TransientKey) — solo funciona cuando Intent.Geometry
        //     devuelve la Edge. Para cotas recuperadas con Retrieve Dimensions, Intent.Geometry
        //     devuelve null (validado 2026-07-06 con miniproyecto CoverageDiag contra un .idw
        //     real: las 4 cotas R/⌀ del plano daban Geometry=null, dejando dimensionedKeys
        //     vacío y TODA arista circular marcada como "sin cota" aunque la tuviera).
        //  b) Por VALOR de radio — una cota R o ⌀ cubre todas las aristas de ese mismo radio.
        //     Coherente con la práctica de delineación (una sola cota vale para todos los
        //     agujeros idénticos); a cambio no distingue dos agujeros del mismo tamaño donde
        //     solo uno "tiene" la cota — asumido, esto es un aviso para revisión humana.
        //     El valor cubierto es el EFECTIVO (OverrideModelValue si ValidateAgainstGeometry
        //     corrigió la cota): comparar contra el nominal ya sobrescrito reabriría el hueco.
        var dimensionedKeys = new HashSet<int>();
        var coveredRadiiCm = new List<double>();
        foreach (var dim in dims)
        {
            GeometryIntent? intent = null;
            double? coveredRadiusCm = null;
            try
            {
                switch (dim)
                {
                    case RadiusGeneralDimension r:
                        intent = r.Intent;
                        coveredRadiusCm = DrawingLayoutHelpers.EffectiveModelValue((GeneralDimension)r);
                        break;
                    case DiameterGeneralDimension d:
                        intent = d.Intent;
                        coveredRadiusCm = DrawingLayoutHelpers.EffectiveModelValue((GeneralDimension)d) / 2.0;
                        break;
                }
            }
            catch { }

            if (coveredRadiusCm is > 0)
                coveredRadiiCm.Add(coveredRadiusCm.Value);

            try
            {
                if (intent?.Geometry is Edge edge)
                    dimensionedKeys.Add(edge.TransientKey);
            }
            catch { }
        }

        var visibleCircularEdges = new HashSet<int>();
        var alreadyReported = new HashSet<int>();
        // Una cota ausente = UNA incidencia aunque haya varias aristas con ese mismo radio
        // (añadir una sola cota R/⌀ las cubriría todas a la vez) — sin esto, una pieza con
        // 5 aristas del mismo radio sin acotar pierde 30 puntos por un único defecto real.
        // El porcentaje de cobertura sí sigue contando POR ARISTA.
        var reportedRadiiCm = new List<double>();
        var missing = 0;

        foreach (var view in orthoViews)
        {
            string viewName;
            try { viewName = view.Name ?? ""; } catch { viewName = ""; }

            // Fase B: las curvas llegan como CurveInfo del dominio (escaneo COM en SnapshotReader).
            // Solo las circulares CON arista (EdgeKey) cuentan como arista circular visible — mismo
            // criterio, radio y orden que el escaneo directo (curva sin Edge resoluble = silueta,
            // se ignoraba; ídem si su TransientKey no se puede leer → EdgeKey null).
            foreach (var curve in SnapshotReader.ReadViewCurves(view))
            {
                if (curve.Kind is not (CurveKind.Circle or CurveKind.Arc)) continue;
                if (curve.EdgeKey is not int edgeKey) continue;

                visibleCircularEdges.Add(edgeKey);
                if (dimensionedKeys.Contains(edgeKey)) continue;

                var radiusCm = curve.RadiusCm;
                if (radiusCm is double rc &&
                    coveredRadiiCm.Any(c => Math.Abs(c - rc) <= CoverageRadiusToleranceCm))
                    continue;

                if (!alreadyReported.Add(edgeKey)) continue;

                missing++;
                if (radiusCm is double r)
                {
                    if (reportedRadiiCm.Any(v => Math.Abs(v - r) <= CoverageRadiusToleranceCm))
                        continue;
                    reportedRadiiCm.Add(r);
                    report.AddError("cobertura",
                        $"Radio R={r * 10:F2} mm visible en la vista '{viewName}' sin cota de diámetro/radio (una sola cota cubriría todas las aristas de este radio).");
                }
                else
                {
                    report.AddError("cobertura",
                        $"Agujero o radio visible en la vista '{viewName}' sin cota de diámetro/radio.");
                }
            }
        }

        var coveragePct = visibleCircularEdges.Count == 0
            ? 100.0
            : (visibleCircularEdges.Count - missing) * 100.0 / visibleCircularEdges.Count;
        report.Statistics["cobertura_agujeros_pct"] = coveragePct.ToString("F0");
    }

    // Interno (no privado): PartDrawingBuilder.AddMissingRadialDimensions usa el mismo criterio
    // para decidir qué aristas circulares les falta cota — así generador y QA no divergen.
    internal static double? TryGetEdgeRadiusCm(Edge edge)
    {
        try
        {
            return edge.GeometryType switch
            {
                CurveTypeEnum.kCircleCurve      => (edge.Geometry as Circle)?.Radius,
                CurveTypeEnum.kCircularArcCurve => (edge.Geometry as Arc3d)?.Radius,
                _ => null,
            };
        }
        catch { return null; }
    }

    // Vía de rescate compartida generador↔QA cuando la arista 3D no expone radio pese a
    // proyectarse como círculo/arco (p.ej. bordes de chapa curvada cuyo GeometryType 3D no es
    // kCircleCurve/kCircularArcCurve): el radio se mide sobre la curva PROYECTADA en hoja
    // (centro↔punto de la curva, en cm de hoja) y se divide por la escala de la vista para
    // recuperar el radio real de modelo. Sin esta vía, el QA marcaba esas aristas como "sin
    // cota" (rama sin radio) mientras el generador las saltaba por no poder calcular su valor —
    // errores de cobertura imposibles de corregir (P008 de 14142-9077-301: 4 en 'Superior').
    // Solo aplica a proyecciones exactamente circulares, donde proyección = modelo × escala.
    internal static double? TryGetCurveRadiusCm(DrawingCurve curve, double viewScale)
    {
        if (viewScale <= 0) return null;

        try
        {
            if (curve.ProjectedCurveType is not (Curve2dTypeEnum.kCircleCurve2d or Curve2dTypeEnum.kCircularArcCurve2d))
                return null;

            Point2d? center = null, onCurve = null;
            try { center = curve.CenterPoint; } catch { }
            try { onCurve = curve.MidPoint; } catch { }
            if (onCurve == null)
                try { onCurve = curve.StartPoint; } catch { }
            if (center == null || onCurve == null) return null;

            var dx = onCurve.X - center.X;
            var dy = onCurve.Y - center.Y;
            var projectedRadiusCm = Math.Sqrt(dx * dx + dy * dy);
            return projectedRadiusCm > 1e-9 ? projectedRadiusCm / viewScale : null;
        }
        catch { return null; }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  7. Legibilidad — distancias mínimas, sin más pretensión que dar un número comparable
    //     entre ejecuciones/piezas.
    // ─────────────────────────────────────────────────────────────────────────

    private static void AnalyzeReadability(
        QualityReport report, List<DimText> texts, IReadOnlyList<ViewObstacles> views, LayoutBox sheetInner)
    {
        if (texts.Count == 0) return;

        var minTextToText = double.MaxValue;
        for (var i = 0; i < texts.Count; i++)
        for (var j = i + 1; j < texts.Count; j++)
            minTextToText = Math.Min(minTextToText, BoxDistance(texts[i].Box, texts[j].Box));

        var minTextToView = double.MaxValue;
        foreach (var t in texts)
        foreach (var v in views)
            minTextToView = Math.Min(minTextToView, BoxDistance(t.Box, v.Bounds));

        var minTextToBorder = texts.Min(t => Math.Min(
            Math.Min(t.Box.MinX - sheetInner.MinX, sheetInner.MaxX - t.Box.MaxX),
            Math.Min(t.Box.MinY - sheetInner.MinY, sheetInner.MaxY - t.Box.MaxY)));

        report.Statistics["distancia_min_texto_texto_cm"] = FormatDistance(minTextToText);
        report.Statistics["distancia_min_texto_vista_cm"] = FormatDistance(minTextToView);
        report.Statistics["distancia_min_texto_borde_cm"] = minTextToBorder.ToString("F2");
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  8. Métricas de PRESENTACIÓN (punto nº12 del plan) — observaciones legibles para comparar
    //     versiones del algoritmo, NUNCA penalizaciones: son estadísticas, no incidencias, y no
    //     tocan el score. La aritmética vive en Core (LayoutMetrics, con tests); aquí solo se
    //     extrae la geometría real ya dibujada. La «densidad» ya la vuelca la escalada
    //     (densidad_anotaciones, AnnotationDensity) — aquí se cubren los dos huecos que faltaban:
    //     longitud de leaders y alineación tipográfica.
    // ─────────────────────────────────────────────────────────────────────────

    private static void AddPresentationMetrics(
        QualityReport report, List<DimText> texts, List<GeneralDimension> dims)
    {
        // Longitud de los leaders (radios/⌀): misma definición que la densidad enriquecida.
        var leaders = LayoutMetrics.Leaders(DrawingLayoutHelpers.ReadLeaderLengths(dims));
        report.Statistics["leaders"] = leaders.Count.ToString();
        report.Statistics["leader_longitud_media_mm"] = (leaders.AverageLengthCm * 10).ToString("F1");
        report.Statistics["leader_longitud_max_mm"] = (leaders.MaxLengthCm * 10).ToString("F1");

        // Alineación tipográfica: fracción de textos que comparten fila/columna con otro. La
        // tolerancia es 0,75×altura de texto — la MISMA fracción que usa DimensionTextAligner para
        // "casi a la misma altura" (anti-divergencia) — estimada con la altura mediana de las cajas
        // realmente leídas del plano, así el análisis es autónomo sin necesitar la altura de hoja.
        if (texts.Count > 0)
        {
            var boxes = texts.Select(t => t.Box).ToList();
            var tolerance = 0.75 * MedianHeight(boxes);
            report.Statistics["alineacion_pct"] =
                (LayoutMetrics.AlignedFraction(boxes, tolerance) * 100).ToString("F0");
        }
    }

    private static double MedianHeight(List<LayoutBox> boxes)
    {
        var heights = boxes.Select(b => b.Height).OrderBy(h => h).ToList();
        var mid = heights.Count / 2;
        return heights.Count % 2 == 1 ? heights[mid] : (heights[mid - 1] + heights[mid]) / 2.0;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  9. Reglas PROFESIONALES (plan "Reglas profesionales" v1.0): checks de oficio como
    //     WARNINGS con categoría `pro-*` — VISIBLES en el informe pero SIN penalización de
    //     score (sus categorías no están en CategoryPenalties) y EXCLUIDOS del gating de
    //     warnings del banco (QualityBaseline resta ProWarningCount). La aritmética vive en
    //     Core (QualityProfessionalRules, con tests); aquí solo se extrae la geometría final.
    //     REVERT: false (los informes vuelven a no llevar avisos pro-*).
    // ─────────────────────────────────────────────────────────────────────────

    private static readonly bool EnableProfessionalRules = true;

    private static void AnalyzeProfessionalRules(
        QualityReport report, List<DimText> texts, List<GeneralDimension> dims,
        DrawingView[] orthoViews, Sheet sheet)
    {
        try
        {
            var findings = ExtractProfessionalFindings(texts, dims, orthoViews, sheet);

            foreach (var finding in findings)
                report.AddWarning(finding.Category, finding.Message);

            // PRO-17: el recuento viaja como métrica informativa (columna del banco + deltas).
            report.Statistics["pro_avisos"] = findings.Count.ToString();
        }
        catch
        {
            // Las reglas de oficio son observaciones: un fallo aquí nunca tumba el análisis.
        }
    }

    /// <summary>Extracción PRO sobre una hoja CUALQUIERA (98ª, revisión del usuario): la puerta
    /// para medir las reglas de oficio sobre el corpus HUMANO con las MISMAS lecturas blindadas y
    /// los MISMOS analizadores que juzgan a los planos generados (anti-divergencia) — el paso
    /// «observar qué reglas respeta realmente el delineante» que va ANTES de convertir ninguna
    /// señal PRO en coste o restricción (lección RowContract). Lee las cajas de texto aquí porque
    /// el corpus no trae la lectura previa del QA de generación.</summary>
    internal static List<ProFinding> ExtractProfessionalFindings(
        List<GeneralDimension> dims, DrawingView[] orthoViews, Sheet sheet) =>
        ExtractProfessionalFindings(ReadTextBoxes(dims), dims, orthoViews, sheet);

    private static List<ProFinding> ExtractProfessionalFindings(
        List<DimText> texts, List<GeneralDimension> dims, DrawingView[] orthoViews, Sheet sheet)
    {
            // Cotas → modelo puro. La caja/etiqueta reutiliza la lectura blindada de texts
            // (por identidad de cota); las que no la tienen participan sin caja.
            var boxByDim = new Dictionary<GeneralDimension, DimText>();
            foreach (var t in texts) boxByDim[t.Dim] = t;

            var proDims = new List<ProDimensionInfo>(dims.Count);
            foreach (var dim in dims)
            {
                var known = boxByDim.TryGetValue(dim, out var t);
                var label = known ? t.Label : SafeText(dim);
                var shape = DrawingLayoutHelpers.TryGetDimensionShape(dim);
                var family = dim switch
                {
                    RadiusGeneralDimension or DiameterGeneralDimension => ProFamily.Radial,
                    AngularGeneralDimension => ProFamily.Angular,
                    LinearGeneralDimension when shape is LinearShape lin =>
                        Math.Abs(lin.Anchor2X - lin.Anchor1X) >= Math.Abs(lin.Anchor2Y - lin.Anchor1Y)
                            ? ProFamily.LinealHorizontal
                            : ProFamily.LinealVertical,
                    _ => ProFamily.Otra,
                };
                proDims.Add(new ProDimensionInfo(
                    label, known ? t.Box : null, shape, family,
                    DimensionClassificationEngine.HasToleranceText(label)));
            }

            // Misma noción de "casi alineados" que alineacion_pct (0,75 × altura mediana).
            var rowTolerance = texts.Count > 0
                ? 0.75 * MedianHeight(texts.Select(x => x.Box).ToList())
                : 0.5;

            // Vistas (nombre + caja) y detalles/tabla — lecturas blindadas.
            var namedViews = new List<(string Name, LayoutBox Box)>();
            foreach (var view in orthoViews)
            {
                try
                {
                    if (InventorViews.TryBox(view) is LayoutBox box)
                        namedViews.Add((view.Name ?? "?", box));
                }
                catch { }
            }

            var details = new List<(string Name, LayoutBox Box)>();
            try
            {
                foreach (DrawingView view in sheet.DrawingViews)
                {
                    try
                    {
                        if (view.ViewType == DrawingViewTypeEnum.kDetailDrawingViewType &&
                            InventorViews.TryBox(view) is LayoutBox box)
                            details.Add((view.Name ?? "DETALLE", box));
                    }
                    catch { }
                }
            }
            catch { }

            LayoutBox? tableBox = null;
            try
            {
                foreach (CustomTable table in sheet.CustomTables)
                {
                    if (InventorTables.TryBox(table) is LayoutBox box) { tableBox = box; break; }
                }
            }
            catch { }

            var findings = new List<ProFinding>();
            findings.AddRange(ProfessionalDimensionAnalyzer.FindInvertedHierarchy(proDims));
            findings.AddRange(ProfessionalDimensionAnalyzer.FindMixedFamilies(proDims, rowTolerance));
            findings.AddRange(ProfessionalDimensionAnalyzer.FindLineStyleIssues(proDims));
            findings.AddRange(ProfessionalViewAnalyzer.FindMisalignedViews(namedViews));
            findings.AddRange(ProfessionalDetailAnalyzer.FindPlacementIssues(details, namedViews, tableBox));
            findings.AddRange(ProfessionalToleranceAnalyzer.FindToleranceGrouping(proDims, rowTolerance));
            return findings;
    }

    private static string FormatDistance(double value) => value == double.MaxValue ? "n/d" : value.ToString("F2");

    // Distancia mínima entre dos cajas — 0 si se solapan/tocan.
    private static double BoxDistance(LayoutBox a, LayoutBox b)
    {
        var dx = Math.Max(0, Math.Max(a.MinX - b.MaxX, b.MinX - a.MaxX));
        var dy = Math.Max(0, Math.Max(a.MinY - b.MaxY, b.MinY - a.MaxY));
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
