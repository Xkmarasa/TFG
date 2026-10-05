using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Infrastructure;
using InventorDrawingAutomation.Inventor;

namespace InventorDrawingAutomation.App;

/// <summary>
/// Orquesta el CICLO COMPLETO de auto-calibración (plan de calibración, Fases 4-7): generar →
/// medir (features) → coste contra la referencia → mover parámetros → repetir hasta converger o
/// agotar presupuesto. Cada evaluación es UNA generación completa en su subcarpeta
/// (<c>eval_NN/</c>) — cara a propósito, por eso el presupuesto por defecto es pequeño y la
/// caché de puntos repetidos importa. Al terminar (o fallar) SIEMPRE restaura los parámetros
/// vigentes del generador y persiste lo aprendido por familia con la regla mantener-o-mejorar.
/// </summary>
internal static class AutoCalibrationMode
{
    /// <summary>Distancia de contexto máxima para aceptar un emparejamiento por SIMILITUD (los
    /// exactos por nombre no la miran). Por encima, el plano generado no puntúa: mejor fuera del
    /// coste con aviso que comparado contra una referencia que no se le parece. MUTABLE con la
    /// disciplina de los interruptores.</summary>
    public static double MaxContextDistance = 0.75;

    /// <param name="PerFamily">Búsqueda POR FAMILIA (ampliación nº6, 68ª): cada familia optimiza
    /// su propio punto (coste = media de SUS planos) en vez de compartir el punto compromiso
    /// global; <paramref name="MaxEvaluations"/> pasa a ser el presupuesto POR FAMILIA (las
    /// generaciones se memoizan por punto y se comparten entre búsquedas).</param>
    public sealed record Options(
        string ReferencePath,
        string RunFolder,
        string ProfilesPath,
        SimilarityWeights Weights,
        OptimizationAlgorithm Algorithm,
        int MaxEvaluations,
        string Timestamp,
        bool PerFamily = false);

    /// <param name="generateInto">Genera la corrida completa en la carpeta indicada.</param>
    /// <param name="classifyDrawing">Nombre de plano (p.ej. <c>01.02_Placa.idw</c>) → familia.</param>
    /// <returns>Exit code: 0 = calibración completada, 2 = error de uso/datos.</returns>
    public static int Run(
        Options options,
        Action<string> generateInto,
        Func<string, PartFamily> classifyDrawing,
        Action<string> log)
    {
        // La referencia puede ser una CARPETA de *.features.csv (misma pieza, casa por nombre) o
        // la BIBLIOTECA del delineante (calibracion-referencias.csv, --referencias-crear): ambas
        // acaban en una ReferenceLibrary. El emparejamiento es unificado: nombre exacto primero;
        // si no, la referencia estructuralmente más parecida (así los planos acotados a mano de
        // OTRAS piezas también enseñan estilo).
        ReferenceLibrary library;
        if (File.Exists(options.ReferencePath))
        {
            library = ReferenceLibraryFile.Load(options.ReferencePath);
        }
        else
        {
            library = new ReferenceLibrary(FeatureVectorFile.LoadFolder(options.ReferencePath, log)
                .Select(r => new ReferenceEntry(r.DrawingName, r.Vector)));
        }

        if (library.Count == 0)
        {
            log($"[Calibración] '{options.ReferencePath}' no contiene ninguna referencia.");
            return 2;
        }
        log($"[Calibración] {library.Count} referencia(s); algoritmo {options.Algorithm}, " +
            $"presupuesto {options.MaxEvaluations} evaluación(es)" +
            (options.PerFamily ? " POR FAMILIA (búsqueda separada, generaciones memoizadas)." : "."));

        // Coste por familia del último punto evaluado, indexado por punto canónico: al acabar,
        // el ProfileLearner aprende del MEJOR punto con el coste medio de cada familia en él.
        var familyCostsByPoint = new Dictionary<string, IReadOnlyDictionary<PartFamily, double>>(StringComparer.Ordinal);
        var evalIndex = 0;

        // Núcleo de medición de UN punto (una generación completa): coste medio global + coste
        // medio por familia. La ruta global consume Mean; la búsqueda por familia, ByFamily.
        (double Mean, IReadOnlyDictionary<PartFamily, double> ByFamily) MeasurePoint(ParameterSet point)
        {
            evalIndex++;
            var folder = Path.Combine(options.RunFolder, $"eval_{evalIndex:D2}");
            Directory.CreateDirectory(folder);
            log($"[Calibración] Evaluación {evalIndex}: {point}");

            CalibrationParameterBinder.Apply(point, log);
            generateInto(folder);

            var generated = FeatureVectorFile.LoadFolder(folder, log);
            var perFamily = new Dictionary<PartFamily, List<double>>();
            var costs = new List<double>();
            var byName = 0;
            var bySimilarity = 0;
            var unmatched = 0;

            foreach (var (name, vector) in generated)
            {
                FeatureVector reference;
                if (library.TryGetByName(name) is ReferenceEntry exact)
                {
                    reference = exact.Vector;
                    byName++;
                }
                else if (library.FindNearest(vector, MaxContextDistance) is { } near)
                {
                    reference = near.Entry.Vector;
                    bySimilarity++;
                    // El emparejamiento se enseña UNA vez (primera evaluación): con él se audita
                    // qué referencia enseña a cada plano sin inundar el log en cada iteración.
                    if (evalIndex == 1)
                        log($"[Calibración] '{name}' aprende de '{near.Entry.Name}' (distancia de contexto {near.Distance:0.###}).");
                }
                else
                {
                    unmatched++;
                    if (evalIndex == 1)
                        log($"[Calibración] '{name}' sin referencia razonable (ninguna baja de {MaxContextDistance:0.##}) — no puntúa.");
                    continue;
                }

                var cost = SimilarityEngine.Compare(reference, vector, options.Weights).TotalCost;
                costs.Add(cost);

                var family = classifyDrawing(name);
                if (!perFamily.TryGetValue(family, out var list)) perFamily[family] = list = new List<double>();
                list.Add(cost);
            }

            if (costs.Count == 0)
                throw new InvalidOperationException(
                    $"Ningún plano generado casó con las referencias de '{options.ReferencePath}' " +
                    $"({generated.Count} generados): ni por nombre ni por similitud de contexto (umbral {MaxContextDistance:0.##}).");

            if (evalIndex == 1)
                log($"[Calibración] Emparejamiento: {byName} por nombre, {bySimilarity} por similitud, {unmatched} sin referencia.");

            var byFamilyAverages = perFamily.ToDictionary(kv => kv.Key, kv => kv.Value.Average());
            familyCostsByPoint[point.CanonicalKey()] = byFamilyAverages;

            var mean = costs.Average();
            log($"[Calibración] Evaluación {evalIndex}: coste medio {mean:0.###} sobre {costs.Count} plano(s).");
            return (mean, byFamilyAverages);
        }

        double Evaluate(ParameterSet point) => MeasurePoint(point).Mean;

        // El listón mantener-o-mejorar es POR REFERENCIA: se adopta si mejora lo registrado
        // CONTRA LA MISMA referencia, o siempre que la referencia cambie (los costes de
        // referencias distintas no son comparables; sin esto, lo aprendido contra el pasado del
        // generador bloqueaba el aprendizaje del estilo del delineante — 54ª, medido).
        var referenceId = Path.GetFileName(
            options.ReferencePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (referenceId.Length == 0) referenceId = options.ReferencePath;

        bool LearnAndLog(ProfileLearner learner, PartFamily family, ParameterSet point, double cost, int evaluations)
        {
            var previousReference = learner.GetOrNull(family)?.Reference;
            var adopted = learner.Learn(family, point, cost, evaluations, options.Timestamp, referenceId);
            var note = adopted && previousReference != null && previousReference != referenceId
                ? $"ADOPTADO (referencia nueva '{referenceId}' — el listón se reinicia)"
                : adopted ? "ADOPTADO" : "se mantiene la calibración vigente";
            log($"[Calibración] {family}: coste {cost:0.###} — {note}.");
            return adopted;
        }

        var initial = CalibrationParameterBinder.CurrentValues();
        try
        {
            // ── Búsqueda POR FAMILIA (ampliación nº6, 68ª): un óptimo PROPIO por familia ──
            if (options.PerFamily)
            {
                var outcome = FamilyParameterSearch.Optimize(
                    options.Algorithm, CalibrationParameterBinder.Definitions, initial,
                    point => MeasurePoint(point).ByFamily,
                    new OptimizationSettings(MaxEvaluations: options.MaxEvaluations), log);

                var familyLearner = CalibrationProfileFile.Load(options.ProfilesPath);
                foreach (var r in outcome.Families)
                    LearnAndLog(familyLearner, r.Family, r.BestParameters, r.BestCost, r.Evaluations);
                CalibrationProfileFile.Save(familyLearner, options.ProfilesPath);
                log($"[Calibración] Perfiles persistidos en '{options.ProfilesPath}' " +
                    $"({outcome.Generations} generación(es) reales para {outcome.Families.Count} familia(s)).");
                return 0;
            }

            // ── Búsqueda GLOBAL (comportamiento original): un punto compromiso compartido ──
            var result = ParameterOptimizer.Optimize(
                options.Algorithm, CalibrationParameterBinder.Definitions, initial, Evaluate,
                new OptimizationSettings(MaxEvaluations: options.MaxEvaluations), log);

            log($"[Calibración] Mejor punto ({result.BestCost:0.###} tras {result.Evaluations} evaluaciones): {result.BestParameters}");

            // Calibración continua (Fase 7): cada familia presente en el mejor punto ofrece su
            // coste medio al aprendiz.
            var learner = CalibrationProfileFile.Load(options.ProfilesPath);
            if (familyCostsByPoint.TryGetValue(result.BestParameters.CanonicalKey(), out var byFamily))
            {
                foreach (var (family, cost) in byFamily.OrderBy(kv => kv.Key.ToString(), StringComparer.Ordinal))
                    LearnAndLog(learner, family, result.BestParameters, cost, result.Evaluations);
                CalibrationProfileFile.Save(learner, options.ProfilesPath);
                log($"[Calibración] Perfiles persistidos en '{options.ProfilesPath}'.");
            }

            return 0;
        }
        catch (InvalidOperationException ex)
        {
            log($"[Calibración] Abortada: {ex.Message}");
            return 2;
        }
        finally
        {
            // El generador NUNCA se queda con los valores del último punto explorado: los
            // vigentes se restauran pase lo que pase. Adoptar una calibración es una decisión
            // (editar defaults o cargar el perfil), no un efecto colateral de la búsqueda.
            CalibrationParameterBinder.Restore(initial, log);
            log("[Calibración] Parámetros del generador restaurados a los vigentes.");
        }
    }
}
