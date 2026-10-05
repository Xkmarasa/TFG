using System.Globalization;
using InventorDrawingAutomation.App;
using InventorDrawingAutomation.Core;
using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Validation;
using InventorDrawingAutomation.Infrastructure;
using InventorDrawingAutomation.Inventor;

Console.WriteLine("=== Automatización de planos Inventor - Lectura de ensamblaje ===");
Console.WriteLine();

var projectRoot  = RepoPaths.FindRepoRoot();
var outputFolder = Path.Combine(projectRoot, "output");
var logsFolder   = Path.Combine(projectRoot, "logs");

Directory.CreateDirectory(outputFolder);
Directory.CreateDirectory(logsFolder);

// ── D8 (92ª) — VALIDACIÓN DE VERBOS, lo PRIMERO de todo ────────────────────
// Bug propio del 29-07 (INVENTOR_BUGS §BUGS PROPIOS): un verbo desconocido —o el correcto
// contra un binario que no lo tiene— no casaba con ningún modo, caía al flujo por defecto y
// ABRÍA INVENTOR, contaminando una corrida en marcha (Inventor huérfano PID 23380 + carpeta
// output/ vacía que el script nocturno eligió como corrida B). Ahora sale exit 2 sin tocar COM.
var verbosConocidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    // Generación y corrida
    "--generate", "--resume", "--restart-every", "--con-calibracion", "--estrategia",
    // Informes y jueces (sin Inventor)
    "--resumen", "--banco", "--banco-crear", "--validacion", "--umbral", "--metricas",
    "--referencia-corrida",
    // Calibración
    "--features", "--similitud", "--patrones", "--referencias-crear", "--calibracion-pesos-crear",
    "--auto-calibrar", "--referencia", "--evaluaciones", "--algoritmo", "--por-familia",
    // Delineante virtual: decisiones, políticas y consumo
    "--decisiones", "--minar-decisiones", "--comparar-decisiones", "--casos", "--explicar",
    "--funcion", "--fusionar-politicas", "--fuente", "--sin-raiz", "--solo-fabricacion",
    "--modelos", "--sin-delineante",
    // P3b + ALIGN-A0 (93ª-sexies): ficha del modelo y sonda del Alignment Engine
    "--fichas-modelo", "--align-a0", "--salida", "--minar-estratificado", "--fichas",
    // 93ª-septies/octies: exportación de PDFs y COTEJO de artefactos de conocimiento
    "--exportar-pdf", "--cotejar-conocimiento", "--recetas",
    // 94ª (L2): DXF del desarrollo de chapa — lo que come la máquina de corte
    "--exportar-dxf",
    // 94ª (auditoría): línea base del GATE DE COMPORTAMIENTO (R1) y sellado de procedencia (R4)
    "--banco-behaviour", "--procedencia",
    // 98ª: reglas PRO medidas sobre el corpus humano (observar antes de restringir)
    "--pro-corpus",
    // PKE (91ª-92ª)
    "--pke-bundles", "--pke-contexto", "--pke-digest", "--pke-minar", "--pke-vistas",
    "--pke-grafo", "--knobs", "--digests",
    // Conocimiento documental y cosecha
    "--indexar", "--aprender-formacion", "--evaluar-documentacion", "--descubrir-documentacion",
    "--descargar-documentacion", "--repositorio", "--familia", "--max",
};
// Aceptados pero ya SIN efecto: los scripts antiguos los siguen pasando (corrida_nocturna.ps1).
var verbosObsoletos = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "--con-delineante" };

var verbosDesconocidos = args
    .Where(a => a.StartsWith("--", StringComparison.Ordinal))
    .Where(a => !verbosConocidos.Contains(a) && !verbosObsoletos.Contains(a))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToList();
if (verbosDesconocidos.Count > 0)
{
    Console.WriteLine($"Verbo(s) desconocido(s): {string.Join(", ", verbosDesconocidos)}");
    Console.WriteLine("No se ejecuta nada (antes se caía al modo por defecto y ABRÍA INVENTOR).");
    Console.WriteLine("Si el verbo es correcto, el binario es viejo: recompila antes de lanzarlo.");
    Environment.ExitCode = 2;
    return;
}
foreach (var obsoleto in args.Where(a => verbosObsoletos.Contains(a)).Distinct(StringComparer.OrdinalIgnoreCase))
    Console.WriteLine($"Aviso: '{obsoleto}' ya no tiene efecto (⭐I2 adoptado: el consumo va ON por defecto; se apaga con --sin-delineante).");

// ── Argumentos (36ª tanda) ─────────────────────────────────────────────────
//   <ruta.iam>              ensamblaje a procesar (posicional, como siempre)
//   --generate              genera los planos sin preguntar
//   --resume [carpeta]      REANUDA una corrida: reutiliza la carpeta de salida indicada (o la
//                           más reciente de output/) y OMITE los planos cuyo .idw ya existe —
//                           un crash en la pieza 57 no obliga a regenerar las 56 anteriores.
//   --restart-every <N>     reinicio PREVENTIVO de Inventor cada N planos generados (la sesión
//                           se degrada bajo COM sostenido — ver INVENTOR_BUGS.md §RPC). 0 = off.
//   --con-calibracion       genera aplicando la calibración APRENDIDA por familia
//                           (calibracion-perfiles.csv, escrita por --auto-calibrar): cada plano
//                           usa el mejor conjunto conocido de SU familia y las familias sin
//                           calibrar siguen con los vigentes, que se restauran al terminar.
//                           Se ignora con --auto-calibrar (allí manda el optimizador).
//   --resumen [carpeta]     SOLO regenera el informe agregado (Resumen_Corrida.html/.csv) de una
//                           corrida ya hecha y sale — no abre Inventor.
//   --banco [carpeta]       valida una corrida (por defecto la más reciente) contra el banco de
//                           pruebas (banco-pruebas.csv, plan de evolución §14): cada plano debe
//                           MANTENER O MEJORAR score/errores/warnings. Exit 0 = OK, 1 = regresión
//                           o planos ausentes, 2 = error de uso. No abre Inventor.
//   --banco-crear [carpeta] crea/reescribe el banco a partir de una corrida de REFERENCIA
//                           (por defecto la más reciente). No abre Inventor.
//   --validacion [carpeta] [--umbral X]
//                           Validation Framework v2 COMPLETO sobre una corrida (67ª,
//                           plan_preubas.md §8): bancos de dominio puro (casos semilla) +
//                           Regression (adaptador sobre el banco de pruebas) + Layout sobre las
//                           hojas REALES de la corrida (vectores *.features.csv, umbrales del
//                           estado aceptado) + ProfessionalReference contra la biblioteca de los
//                           227 (calibracion-referencias.csv; emparejado por similitud
//                           estructural; --umbral cambia el coste máximo tolerado). Exit 0 =
//                           todos los bancos pasan, 1 = algún Fail, 2 = error de uso. Los Skip
//                           (sin referencia razonable, métrica ausente) se reportan y no tumban.
//                           No abre Inventor.
//
// ── Plan de CALIBRACIÓN AUTOMÁTICA (2026-07-15) ──
//   --features <idw|carpeta>       extrae el vector de características de plano(s) .idw
//                                  EXISTENTES (p.ej. los del delineante) y guarda cada
//                                  <plano>.idw.features.csv al lado. Abre Inventor.
//   --similitud <gen> <ref>        compara dos vectores (ficheros .features.csv) o dos carpetas
//                                  (casa por nombre de plano) y desglosa el coste. No abre Inventor.
//   --patrones [carpeta]           descubre patrones umbral en una biblioteca de *.features.csv
//                                  (informativo, nada se aplica). No abre Inventor.
//   --decisiones <idw|carpeta>     PLAN v2 Fase 1/2: extrae el DraftingDecisionSet (decisión POR
//                                  cota) de plano(s) .idw y guarda <plano>.decisions.json. Abre Inventor.
//   --minar-decisiones <carpeta>   PLAN v2 Fase 3/4: mina los *.decisions.json en una Drafting
//                                  KnowledgeBase (patrones con confianza/ocurrencias/familias).
//                                  Informativo. No abre Inventor.
//   --comparar-decisiones <gen> <manual>
//                                  PLAN v2 Fase 8/§10: empareja *.decisions.json por nombre de
//                                  plano y mide la coincidencia GENERADO vs DELINEANTE (QA de
//                                  comportamiento por eje + agregado). Escribe
//                                  decisiones-coincidencia.csv. No abre Inventor.
//   --casos <carpeta>              PLS-4a (90ª): biblioteca de CASOS CBR desde *.decisions.json
//                                  (clase→plan de acotación) + patrones de plan por familia con
//                                  excepciones aisladas. [--modelos <raíz>] [--solo-fabricacion].
//                                  Escribe casos.json/patrones-plan.json. Informativo. No abre Inventor.
//   --calibracion-pesos-crear      escribe calibracion-pesos.csv con los pesos por defecto,
//                                  para editarlos a mano. No abre Inventor.
//   --referencias-crear <carpeta>  construye el ARCHIVO DE CALIBRACIÓN
//                                  (calibracion-referencias.csv) desde una carpeta de planos
//                                  .idw ya acotados (p.ej. TODOS los del delineante): un vector
//                                  por plano, en un único CSV versionable. Abre Inventor.
//   --auto-calibrar <iam> --referencia <carpeta|calibracion-referencias.csv>
//                         [--evaluaciones N] [--algoritmo cd|nm] [--por-familia]
//                                  --por-familia (68ª, ampliación nº6): cada familia busca SU
//                                  propio óptimo (coste = media de SUS planos) en vez del punto
//                                  compromiso global que dominan las familias mayoritarias
//                                  (medido 54ª: el óptimo de Placa/Estructura daña a Chapa).
//                                  --evaluaciones pasa a ser presupuesto POR FAMILIA; las
//                                  generaciones se memoizan por punto y se comparten entre
//                                  búsquedas (el coste real crece menos que familias×N).
//                                  ciclo generar→medir→ajustar parámetros contra las referencias
//                                  (una generación COMPLETA por evaluación — caro a propósito).
//                                  Empareja por NOMBRE si el plano de referencia es de la misma
//                                  pieza y por SIMILITUD ESTRUCTURAL si no (biblioteca del
//                                  delineante con piezas distintas); persiste lo aprendido en
//                                  calibracion-perfiles.csv y RESTAURA los vigentes al terminar.
var consumedIndexes = new HashSet<int>();

string? OptionValue(string flag)
{
    var index = Array.IndexOf(args, flag);
    if (index < 0) return null;
    consumedIndexes.Add(index);
    var next = index + 1 < args.Length ? args[index + 1] : null;
    if (next == null || next.StartsWith("--")) return "";
    consumedIndexes.Add(index + 1);
    return next;
}

string? ResolveRunFolder(string? value)
{
    if (!string.IsNullOrEmpty(value))
    {
        var candidate = Path.IsPathRooted(value) ? value : Path.Combine(outputFolder, value);
        return Directory.Exists(candidate) ? candidate : null;
    }

    // Sin valor: la corrida más reciente (las carpetas van con timestamp yyyyMMdd_HHmmss,
    // así que el orden por nombre ES el cronológico).
    return Directory.GetDirectories(outputFolder).OrderByDescending(Path.GetFileName).FirstOrDefault();
}

// ÁMBITO de una corrida para el gate de comportamiento (R1, 94ª): el PROYECTO, no la corrida.
// La línea base tiene que sobrevivir a la siguiente corrida del mismo proyecto — indexar por
// timestamp la haría inútil el mismo día. Una corrida genera un único proyecto bajo `Planos`;
// si hubiera varios (o ninguno), se cae al nombre de la carpeta, que siempre existe.
string ScopeOfRun(string runFolder)
{
    try
    {
        var planos = Path.Combine(runFolder, "Planos");
        if (Directory.Exists(planos))
        {
            var subs = Directory.GetDirectories(planos);
            if (subs.Length == 1) return Path.GetFileName(subs[0]);
        }
    }
    catch { }
    return Path.GetFileName(runFolder.TrimEnd(Path.DirectorySeparatorChar));
}

// Modo independiente: solo el informe agregado de una corrida existente. No toca Inventor.
if (args.Contains("--resumen"))
{
    var folder = ResolveRunFolder(OptionValue("--resumen"));
    if (folder == null)
    {
        Console.WriteLine("No se encontró la carpeta de corrida para --resumen.");
        return;
    }

    Console.WriteLine($"Generando resumen de: {folder}");
    var result = new QualityRunSummaryWriter(Console.WriteLine).Write(folder);
    Console.WriteLine(result == null
        ? "La carpeta no contiene informes de calidad (*.quality.txt)."
        : $"Resumen generado: {result.Value.HtmlPath}");
    return;
}

// Modos independientes: banco de pruebas (42ª tanda, plan de evolución §14). No tocan Inventor.
var baselinePath = Path.Combine(projectRoot, "banco-pruebas.csv");

if (args.Contains("--banco-crear"))
{
    var folder = ResolveRunFolder(OptionValue("--banco-crear"));
    if (folder == null)
    {
        Console.WriteLine("No se encontró la carpeta de corrida para --banco-crear.");
        Environment.ExitCode = 2;
        return;
    }

    Console.WriteLine($"Creando banco de pruebas desde: {folder}");
    var written = new QualityBaselineFile(Console.WriteLine).Create(folder, baselinePath);
    Environment.ExitCode = written == null ? 2 : 0;
    return;
}

if (args.Contains("--banco"))
{
    var folder = ResolveRunFolder(OptionValue("--banco"));
    if (folder == null)
    {
        Console.WriteLine("No se encontró la carpeta de corrida para --banco.");
        Environment.ExitCode = 2;
        return;
    }

    Console.WriteLine($"Validando contra el banco de pruebas: {folder}");
    var comparison = new QualityBaselineFile(Console.WriteLine).Validate(folder, baselinePath);
    if (comparison == null)
    {
        Environment.ExitCode = 2;
        return;
    }

    Console.WriteLine(comparison.ToText());
    Environment.ExitCode = comparison.Passed ? 0 : 1;
    return;
}

// Validation Framework v2 completo sobre una corrida (67ª, plan_preubas.md §8). No abre Inventor.
if (args.Contains("--validacion"))
{
    var folder = ResolveRunFolder(OptionValue("--validacion"));
    if (folder == null)
    {
        Console.WriteLine("No se encontró la carpeta de corrida para --validacion.");
        Environment.ExitCode = 2;
        return;
    }

    double? umbral = null;
    if (OptionValue("--umbral") is string u && u.Length > 0)
    {
        if (!double.TryParse(u.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            Console.WriteLine($"Umbral no numérico: '{u}'.");
            Environment.ExitCode = 2;
            return;
        }
        umbral = parsed;
    }

    Console.WriteLine($"Validation Framework v2 sobre: {folder}");

    // Bancos de dominio puro (los mismos casos semilla que corren en cada build).
    var report = ValidationFramework.RunPureDomain(SeedValidationBanks.All);

    // Banco 1 — Regression: adaptador sobre el banco de pruebas, si existe.
    if (File.Exists(baselinePath))
    {
        var comparison = new QualityBaselineFile(Console.WriteLine).Validate(folder, baselinePath);
        if (comparison != null)
            report = report.With(new RegressionValidationBank().From(comparison));
    }
    else Console.WriteLine("[Validación] Sin banco-pruebas.csv: el banco Regression no corre.");

    // Vectores de la corrida: los *.features.csv que cada generación ya emite.
    var runVectors = FeatureVectorFile.LoadFolder(folder, Console.WriteLine);
    if (runVectors.Count == 0)
        Console.WriteLine("[Validación] La corrida no contiene *.features.csv: Layout real y " +
                          "ProfessionalReference no corren.");
    else
    {
        // Banco 4 sobre hojas REALES: umbrales del estado aceptado sobre los vectores. Se
        // renombra en el informe para distinguirlo del banco Layout de casos semilla.
        var layoutReal = new LayoutValidationBank()
            .RunOnVectors(runVectors, LayoutThresholds.AcceptedReference);
        report = report.With(new ValidationBankReport("Layout·hojas-reales", layoutReal.Findings));

        // Banco 5 — ProfessionalReference contra la biblioteca del delineante, si existe.
        var libraryPath = Path.Combine(projectRoot, ReferenceLibraryFile.DefaultFileName);
        if (File.Exists(libraryPath))
        {
            var weights = SimilarityWeightsFile.LoadOrDefault(
                Path.Combine(projectRoot, SimilarityWeightsFile.DefaultFileName), Console.WriteLine);
            var professional = ProfessionalReferenceLibraryAdapter.BuildReport(
                ReferenceLibraryFile.Load(libraryPath), runVectors, umbral, weights);
            report = report.With(professional);

            var effectiveMaxCost = umbral ?? ProfessionalReferenceLibraryAdapter.DefaultMaxCost;
            Console.WriteLine($"[ProfessionalReference] {professional.Findings.Count} plano(s) contra la " +
                              $"biblioteca (umbral {effectiveMaxCost:0.#}" +
                              $"{(umbral != null ? " por --umbral" : " por defecto")}), peor primero:");
            foreach (var f in professional.Findings.OrderByDescending(f =>
                         double.TryParse(f.Actual, NumberStyles.Float, CultureInfo.InvariantCulture, out var c) ? c : -1))
                Console.WriteLine($"- [{f.Outcome}] {f.Case}: coste {f.Actual}");
        }
        else Console.WriteLine("[Validación] Sin calibracion-referencias.csv: ProfessionalReference no corre.");
    }

    // Banco 7 — Calibration (D3, 90ª): si la carpeta es una corrida de AUTO-CALIBRACIÓN
    // (subcarpetas eval_NN), agrega por evaluación el score medio (.quality.txt) y los solapes
    // medios (features) y juzga LA ADOPCIÓN con mantener-o-mejorar: vigente (primera evaluación,
    // el optimizador arranca de los vigentes) vs el MEJOR candidato posterior. Era el último
    // banco gateado «a la espera del adaptador» (65ª/67ª) — las mediciones siguen viniendo de
    // corridas, como manda su diseño; aquí solo se leen.
    var evalDirs = Directory.GetDirectories(folder, "eval_*", SearchOption.TopDirectoryOnly);
    if (evalDirs.Length >= 2)
    {
        var evalMeasurements = new List<CalibrationEvalMeasurement>();
        foreach (var evalDir in evalDirs.OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            var entries = QualityRunReader.Read(evalDir, Console.WriteLine);
            var vectors = FeatureVectorFile.LoadFolder(evalDir, Console.WriteLine);
            var overlaps = vectors
                .Select(v => v.Vector.TryGet("solapes_texto", out var s) ? (double?)s : null)
                .Where(s => s != null).Select(s => s!.Value).ToList();
            evalMeasurements.Add(new CalibrationEvalMeasurement(
                Path.GetFileName(evalDir),
                entries.Count > 0 ? entries.Average(e => e.Score) : 0,
                overlaps.Count > 0 ? overlaps.Average() : 0,
                entries.Count));
        }
        var calibrationCases = CalibrationRunAdapter.BuildCases(Path.GetFileName(folder), evalMeasurements);
        if (calibrationCases.Count > 0)
        {
            report = report.With(new CalibrationValidationBank().Run(calibrationCases));
            Console.WriteLine($"[Calibration] {evalMeasurements.Count} evaluación(es) agregadas — caso: {calibrationCases[0].Name}.");
        }
    }

    Console.WriteLine();
    Console.WriteLine(report.ToText());
    foreach (var bank in report.Banks)
        foreach (var f in bank.Findings.Where(f => f.Outcome != ValidationOutcome.Pass))
            Console.WriteLine($"  [{f.Outcome}] [{bank.Bank}] {f.Case} · {f.Property}: " +
                              $"esperado {f.Expected}, obtenido {f.Actual} — {f.Message}");

    Environment.ExitCode = report.Passed ? 0 : 1;
    return;
}

// ── Modos del plan de calibración que NO tocan Inventor ──────────────────────
if (args.Contains("--calibracion-pesos-crear"))
{
    var path = Path.Combine(projectRoot, SimilarityWeightsFile.DefaultFileName);
    SimilarityWeightsFile.CreateTemplate(path);
    Console.WriteLine($"Plantilla de pesos escrita: {path}");
    return;
}

if (args.Contains("--similitud"))
{
    var index = Array.IndexOf(args, "--similitud");
    var generatedPath = index + 1 < args.Length && !args[index + 1].StartsWith("--") ? args[index + 1] : null;
    var referencePath = index + 2 < args.Length && !args[index + 2].StartsWith("--") ? args[index + 2] : null;
    if (generatedPath == null || referencePath == null)
    {
        Console.WriteLine("Uso: --similitud <generado.features.csv|carpeta> <referencia.features.csv|carpeta>");
        Environment.ExitCode = 2;
        return;
    }

    var weights = SimilarityWeightsFile.LoadOrDefault(
        Path.Combine(projectRoot, SimilarityWeightsFile.DefaultFileName), Console.WriteLine);

    if (File.Exists(generatedPath) && File.Exists(referencePath))
    {
        var referenceVector = FeatureVectorFile.Load(referencePath);
        var generatedVector = FeatureVectorFile.Load(generatedPath);
        var result = SimilarityEngine.Compare(referenceVector, generatedVector, weights);
        Console.WriteLine(result.ToText());

        // Comparador de DECISIONES (PLAN_EVOLUCION_DELINEANTE_VIRTUAL F10): coincidencia por eje
        // de criterio, informativo. Solo si AMBOS vectores llevan firma (decision_*).
        var referenceSignature = InventorDrawingAutomation.Core.Draftsman.DecisionSignatureExtractor.FromVector(referenceVector);
        var generatedSignature = InventorDrawingAutomation.Core.Draftsman.DecisionSignatureExtractor.FromVector(generatedVector);
        if (referenceSignature != null && generatedSignature != null)
            Console.WriteLine("[Decisiones] " + InventorDrawingAutomation.Core.Draftsman
                .DecisionComparator.Compare(referenceSignature, generatedSignature).ToText());
        else
            Console.WriteLine("[Decisiones] Sin firma de decisión en ambos vectores (biblioteca " +
                              "anterior a la 87ª: regenerar con --referencias-crear).");
        return;
    }

    if (Directory.Exists(generatedPath) && Directory.Exists(referencePath))
    {
        var referencesByName = FeatureVectorFile.LoadFolder(referencePath, Console.WriteLine)
            .ToDictionary(r => r.DrawingName, r => r.Vector, StringComparer.OrdinalIgnoreCase);
        var comparisons = new List<(string Name, double Cost)>();
        var unmatched = new List<string>();
        var decisionMatches = new List<double>();

        foreach (var (name, vector) in FeatureVectorFile.LoadFolder(generatedPath, Console.WriteLine))
        {
            if (referencesByName.TryGetValue(name, out var reference))
            {
                comparisons.Add((name, SimilarityEngine.Compare(reference, vector, weights).TotalCost));
                var refSig = InventorDrawingAutomation.Core.Draftsman.DecisionSignatureExtractor.FromVector(reference);
                var genSig = InventorDrawingAutomation.Core.Draftsman.DecisionSignatureExtractor.FromVector(vector);
                if (refSig != null && genSig != null)
                    decisionMatches.Add(InventorDrawingAutomation.Core.Draftsman
                        .DecisionComparator.Compare(refSig, genSig).OverallPct);
            }
            else unmatched.Add(name);
        }

        if (comparisons.Count == 0)
        {
            Console.WriteLine("Ningún plano casó por nombre entre las dos carpetas.");
            Environment.ExitCode = 2;
            return;
        }

        Console.WriteLine($"Similitud de {comparisons.Count} plano(s) (coste medio {comparisons.Average(c => c.Cost):0.###}), peor primero:");
        foreach (var (name, cost) in comparisons.OrderByDescending(c => c.Cost))
            Console.WriteLine(FormattableString.Invariant($"- {name}: {cost:0.###}"));
        if (unmatched.Count > 0)
            Console.WriteLine($"Sin referencia ({unmatched.Count}): {string.Join(", ", unmatched)}.");
        if (decisionMatches.Count > 0)
            Console.WriteLine(FormattableString.Invariant(
                $"[Decisiones] coincidencia de criterio media {decisionMatches.Average():0}% sobre {decisionMatches.Count} plano(s) con firma en ambos lados."));
        return;
    }

    Console.WriteLine("Ambas rutas de --similitud deben ser ficheros .features.csv o ambas carpetas.");
    Environment.ExitCode = 2;
    return;
}

// ── Modo --metricas: agregación por corrida del sistema integral (F1e-4, 86ª-sexies) ──
// Lee los <plano>.quality.json de una corrida, agrega distribuciones (global y por propósito)
// y las escribe como run-quality-summary.csv / run-purpose-summary.csv en la carpeta. Con
// --referencia-corrida <carpeta>, clasifica regresiones por plano (run-regressions.csv).
// Sin Inventor; solo informa (los CSV nuevos no los lee ningún gate).
if (args.Contains("--metricas"))
{
    var folder = ResolveRunFolder(OptionValue("--metricas"));
    if (folder == null || !Directory.Exists(folder))
    {
        Console.WriteLine("Uso: --metricas <carpeta de corrida> [--referencia-corrida <carpeta>]");
        Environment.ExitCode = 2;
        return;
    }

    List<InventorDrawingAutomation.Core.Quality.DrawingQualityResult> LoadResults(string dir) =>
        Directory.GetFiles(dir, "*.quality.json", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .Select(f =>
            {
                try { return InventorDrawingAutomation.Core.Quality.QualityResultSerialization.FromJson(File.ReadAllText(f)); }
                catch (Exception ex) { Console.WriteLine($"AVISO: '{f}' ilegible ({ex.Message}) — se omite."); return null; }
            })
            .Where(r => r != null)
            .Select(r => r!)
            .ToList();

    var results = LoadResults(folder);
    if (results.Count == 0)
    {
        Console.WriteLine($"'{folder}' no contiene *.quality.json (corrida anterior al sistema de métricas).");
        Environment.ExitCode = 2;
        return;
    }

    var global = InventorDrawingAutomation.Core.Quality.QualityAggregator.Distributions(results);
    File.WriteAllText(Path.Combine(folder, "run-quality-summary.csv"),
        InventorDrawingAutomation.Core.Quality.QualityAggregator.ToCsv(global));
    var porProposito = InventorDrawingAutomation.Core.Quality.QualityAggregator.Distributions(
        results, r => r.Context.Purpose);
    File.WriteAllText(Path.Combine(folder, "run-purpose-summary.csv"),
        InventorDrawingAutomation.Core.Quality.QualityAggregator.ToCsv(porProposito));
    Console.WriteLine($"Agregadas {results.Count} hoja(s): run-quality-summary.csv + run-purpose-summary.csv.");

    if (OptionValue("--referencia-corrida") is string refFolder && Directory.Exists(refFolder))
    {
        var referenceScores = LoadResults(refFolder)
            .GroupBy(r => r.DrawingId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().TechnicalScore);
        var regressions = InventorDrawingAutomation.Core.Quality.QualityAggregator.Regressions(referenceScores, results);
        var lines = new List<string> { "Plano;Referencia;Nueva;Severidad" };
        lines.AddRange(regressions.Select(r => FormattableString.Invariant(
            $"{r.DrawingId};{r.Reference:0.#};{r.New:0.#};{r.Severity}")));
        File.WriteAllLines(Path.Combine(folder, "run-regressions.csv"), lines);
        Console.WriteLine($"Regresiones vs '{Path.GetFileName(refFolder)}': {regressions.Count} → run-regressions.csv.");
    }

    Environment.ExitCode = 0;
    return;
}

if (args.Contains("--patrones"))
{
    var target = OptionValue("--patrones") is string pf && pf.Length > 0
        ? pf
        : Path.Combine(projectRoot, ReferenceLibraryFile.DefaultFileName);

    // Acepta la biblioteca del delineante (calibracion-referencias.csv) o una carpeta de
    // *.features.csv — las dos representaciones de "colección de vectores".
    List<FeatureVector> vectors;
    List<(string Group, FeatureVector Vector)>? grouped = null;
    var estratoPorVector = new Dictionary<FeatureVector, string?>();
    if (File.Exists(target))
    {
        var entries = ReferenceLibraryFile.Load(target).Entries;
        vectors = entries.Select(e => e.Vector).ToList();
        // plan_evolucion2 F7 (56ª): la identidad de cada referencia es su RUTA relativa — la
        // carpeta raíz (Estructuras/Tolvas/Depositos…) es la "familia" del delineante y permite
        // descubrir patrones de distribución POR familia, no solo globales.
        grouped = entries
            .Select(e => (Group: e.Name.Split('/')[0], e.Vector))
            .ToList();

        // MINEROS-ESTRATO: el estrato de cada referencia, indexado por su vector (el minero recibe
        // (familia, vector) y así puede recuperarlo sin cambiar su firma).
        InventorDrawingAutomation.Core.Calibration.ModelCardIndex? fichasPat = null;
        var fichasPatPath = OptionValue("--fichas") ?? Path.Combine(projectRoot, "fichas-modelo.json");
        if (File.Exists(fichasPatPath))
            try
            {
                var cardsPat = System.Text.Json.JsonSerializer
                    .Deserialize<List<InventorDrawingAutomation.Core.Calibration.ModelCard>>(File.ReadAllText(fichasPatPath));
                if (cardsPat is { Count: > 0 })
                    fichasPat = new InventorDrawingAutomation.Core.Calibration.ModelCardIndex(cardsPat);
            }
            catch (Exception ex) { Console.WriteLine($"Aviso: fichas ilegibles ({ex.Message})."); }

        foreach (var e in entries)
        {
            var familiaRef = e.Name.Split('/')[0];
            var planoRef = Path.GetFileNameWithoutExtension(e.Name.Split('/')[^1]);
            var ficha = fichasPat?.Find(planoRef);
            var cotasRef = e.Vector.TryGet("cotas_total", out var ct) ? (int)ct : (int?)null;
            var nivelRef = InventorDrawingAutomation.Core.Pke.PlanoLevelClassifier.Classify(
                planoRef, ficha?.Extension, cotasRef ?? 0, null);
            estratoPorVector[e.Vector] = InventorDrawingAutomation.Core.DecisionMining.CorpusStratumBuilder
                .Build(familiaRef, nivelRef.Level, ficha, numeroCotas: cotasRef).Key;
        }
    }
    else if (Directory.Exists(target))
        vectors = FeatureVectorFile.LoadFolder(target, Console.WriteLine).Select(v => v.Vector).ToList();
    else
    {
        Console.WriteLine($"No existe '{target}' para --patrones (fichero de biblioteca o carpeta).");
        Environment.ExitCode = 2;
        return;
    }

    var patterns = PatternAdvisor.Discover(vectors);
    Console.WriteLine(PatternAdvisor.ToText(patterns, vectors.Count));

    // Patrones POR FAMILIA (solo con biblioteca; grupos pequeños no especulan — mismo espíritu
    // que el soporte mínimo del propio PatternAdvisor).
    const int minGroupSize = 8;
    if (grouped != null)
    {
        foreach (var group in grouped.GroupBy(g => g.Group).Where(g => g.Count() >= minGroupSize)
                     .OrderByDescending(g => g.Count()))
        {
            var groupVectors = group.Select(g => g.Vector).ToList();
            var groupPatterns = PatternAdvisor.Discover(groupVectors);
            if (groupPatterns.Count == 0) continue;
            Console.WriteLine();
            Console.WriteLine($"── Familia '{group.Key}' ({groupVectors.Count} planos) ──");
            Console.WriteLine(PatternAdvisor.ToText(groupPatterns, groupVectors.Count));
        }

        // DECISION MINING v1 (delineante.md F6, 85ª): las DECISIONES típicas del delineante por
        // familia, minadas de la misma biblioteca (sus .idw reales medidos). Solo informa.
        // MINEROS-ESTRATO (93ª-septies): también por ESTRATO — el nombre de cada referencia da su
        // plano, la ficha su tipo y el vector su nº de cotas. Sin ficha, ese eje va ciego y el
        // estrato resultante es simplemente menos específico (jamás inventado).
        Console.WriteLine();
        var perfiles = DecisionMiningEngine.Mine(grouped,
            stratumOf: e => estratoPorVector.TryGetValue(e.Vector, out var k) ? k : null);
        Console.WriteLine(DecisionMiningEngine.ToText(perfiles));
        var finosDm = perfiles.Count(p => p.EsFino);
        if (finosDm > 0)
            Console.WriteLine($"  (de ellos {finosDm} en ámbito de ESTRATO — el consumidor —Critic del ADP— " +
                              "sigue buscando por familia: los finos informan hasta que se decida su consumo)");
    }
    return;
}

// ── Modo --referencias-crear: el ARCHIVO DE CALIBRACIÓN desde los planos del delineante ──
if (args.Contains("--referencias-crear"))
{
    var sourceFolder = OptionValue("--referencias-crear");
    // F27 (89ª-nonies): COM exige rutas ABSOLUTAS (E_INVALIDARG del 28-07) — blindaje.
    if (sourceFolder != null) sourceFolder = Path.GetFullPath(sourceFolder);
    if (sourceFolder is not { Length: > 0 } || !Directory.Exists(sourceFolder))
    {
        Console.WriteLine("Uso: --referencias-crear <carpeta con planos .idw acotados>");
        Environment.ExitCode = 2;
        return;
    }

    var idwFiles = Directory.GetFiles(sourceFolder, "*.idw", SearchOption.AllDirectories)
        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
        .ToArray();
    if (idwFiles.Length == 0)
    {
        Console.WriteLine($"'{sourceFolder}' no contiene ningún .idw.");
        Environment.ExitCode = 2;
        return;
    }

    var libraryPath = Path.Combine(projectRoot, ReferenceLibraryFile.DefaultFileName);
    var referencesConnector = new InventorConnector();
    try
    {
        Console.WriteLine($"Construyendo la biblioteca de referencias desde {idwFiles.Length} plano(s)...");
        referencesConnector.StartInventor(visible: true, Console.WriteLine);

        // Lote largo (cientos de aperturas) sobre una instalación que muere bajo COM sostenido
        // (INVENTOR_BUGS §RPC): cada plano va tras la MISMA red de seguridad que los jobs de
        // generación — health-check + guardia de memoria pre-job, relanzamiento y reintento. Sin
        // esto, una muerte a mitad de lote dejaría todos los planos restantes sin analizar.
        var referencesRunner = new InventorJobRunner(referencesConnector, Console.WriteLine);

        var entries = new List<ReferenceEntry>();
        var done = 0;
        foreach (var idw in idwFiles)
        {
            try
            {
                // Identidad = ruta relativa a la carpeta (única aunque haya nombres repetidos
                // en subcarpetas distintas).
                var name = Path.GetRelativePath(sourceFolder, idw).Replace('\\', '/');
                referencesRunner.RunResilient($"features de {Path.GetFileName(idw)}", app =>
                    entries.Add(new ReferenceEntry(name,
                        new DrawingFeatureReader(app, Console.WriteLine).ReadFeatures(idw))));
                done++;
                if (done % 25 == 0)
                    Console.WriteLine($"— progreso: {done}/{idwFiles.Length} planos analizados.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR con '{idw}': {ex.Message} — se omite.");
            }
        }

        if (entries.Count == 0)
        {
            Console.WriteLine("Ningún plano se pudo analizar.");
            Environment.ExitCode = 2;
            return;
        }

        ReferenceLibraryFile.Save(new ReferenceLibrary(entries), libraryPath);
        Console.WriteLine($"Archivo de calibración escrito: {libraryPath} ({entries.Count}/{idwFiles.Length} planos).");
        Console.WriteLine("Siguiente paso: --auto-calibrar <ensamblaje.iam> --referencia " + libraryPath);
        Environment.ExitCode = 0;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"ERROR: {ex.Message}");
        Environment.ExitCode = 2;
    }
    finally
    {
        try { referencesConnector.CloseInventor(); }
        catch (Exception ex) { Console.WriteLine($"Aviso al cerrar Inventor: {ex.Message}"); }
    }
    return;
}

// ── Modo --features: vectores de planos .idw EXISTENTES (abre Inventor) ──────
if (args.Contains("--features"))
{
    var target = OptionValue("--features");
    // F27 (89ª-nonies): COM exige rutas ABSOLUTAS (E_INVALIDARG del 28-07) — blindaje.
    if (target != null) target = Path.GetFullPath(target);
    var idwFiles = target switch
    {
        not null when File.Exists(target) && target.EndsWith(".idw", StringComparison.OrdinalIgnoreCase)
            => new[] { target },
        not null when Directory.Exists(target)
            => Directory.GetFiles(target, "*.idw", SearchOption.AllDirectories),
        _ => Array.Empty<string>(),
    };
    if (idwFiles.Length == 0)
    {
        Console.WriteLine("Uso: --features <ruta.idw|carpeta con .idw>");
        Environment.ExitCode = 2;
        return;
    }

    var featuresConnector = new InventorConnector();
    try
    {
        Console.WriteLine("Abriendo Autodesk Inventor para extraer características...");
        featuresConnector.StartInventor(visible: true, Console.WriteLine);

        // GUARDIA + RELANZAMIENTO (misma red que --referencias-crear/--generate): un lote de
        // cientos de aperturas mata la instalación bajo COM sostenido (INVENTOR_BUGS §RPC). El
        // JobRunner hace health-check + guardia de memoria + relanzamiento y reintento por plano,
        // así el lote NUNCA se queda a medias por una muerte de Inventor.
        var featuresRunner = new InventorJobRunner(featuresConnector, Console.WriteLine);

        var done = 0;
        foreach (var idw in idwFiles)
        {
            try
            {
                featuresRunner.RunResilient($"features de {Path.GetFileName(idw)}", app =>
                    FeatureVectorFile.Save(
                        new DrawingFeatureReader(app, Console.WriteLine).ReadFeatures(idw),
                        idw + FeatureVectorFile.Extension));
                done++;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR con '{idw}': {ex.Message}");
            }
        }
        Console.WriteLine($"Vectores extraídos: {done}/{idwFiles.Length}.");
        Environment.ExitCode = done > 0 ? 0 : 2;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"ERROR: {ex.Message}");
        Environment.ExitCode = 2;
    }
    finally
    {
        // Modo por lotes: la sesión de Inventor se cierra al acabar (a diferencia del flujo de
        // generación, que la deja visible para inspeccionar) — extraer features es leer y salir.
        try { featuresConnector.CloseInventor(); }
        catch (Exception ex) { Console.WriteLine($"Aviso al cerrar Inventor: {ex.Message}"); }
    }
    return;
}

// ── Modo --decisiones: DATASET de decisiones (PLAN v2 Fase 1/2, abre Inventor) ──
// Extrae el DraftingDecisionSet de cada .idw y escribe <plano>.decisions.json al lado — la
// materia prima que --minar-decisiones (Fase 3/4) generaliza en conocimiento.
if (args.Contains("--decisiones"))
{
    var target = OptionValue("--decisiones");
    // F27 (89ª-nonies): COM exige rutas ABSOLUTAS (E_INVALIDARG del 28-07) — blindaje.
    if (target != null) target = Path.GetFullPath(target);
    var idwFiles = target switch
    {
        not null when File.Exists(target) && target.EndsWith(".idw", StringComparison.OrdinalIgnoreCase)
            => new[] { target },
        not null when Directory.Exists(target)
            => Directory.GetFiles(target, "*.idw", SearchOption.AllDirectories),
        _ => Array.Empty<string>(),
    };
    if (idwFiles.Length == 0)
    {
        Console.WriteLine("Uso: --decisiones <ruta.idw|carpeta con .idw>");
        Environment.ExitCode = 2;
        return;
    }

    var jsonOpts = new System.Text.Json.JsonSerializerOptions
    {
        WriteIndented = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };
    var decisionsConnector = new InventorConnector();
    try
    {
        Console.WriteLine("Abriendo Autodesk Inventor para extraer decisiones...");
        decisionsConnector.StartInventor(visible: true, Console.WriteLine);

        // GUARDIA + RELANZAMIENTO (misma red que --features/--referencias-crear): el lote de los
        // 227 no debe quedarse a medias por una muerte de Inventor bajo COM sostenido.
        var decisionsRunner = new InventorJobRunner(decisionsConnector, Console.WriteLine);

        var done = 0;
        foreach (var idw in idwFiles)
        {
            try
            {
                decisionsRunner.RunResilient($"decisiones de {Path.GetFileName(idw)}", app =>
                {
                    var set = new DrawingFeatureReader(app, Console.WriteLine).ReadDecisions(idw);
                    File.WriteAllText(idw + ".decisions.json",
                        System.Text.Json.JsonSerializer.Serialize(set, jsonOpts));
                });
                done++;
            }
            catch (Exception ex) { Console.WriteLine($"ERROR con '{idw}': {ex.Message}"); }
        }
        Console.WriteLine($"Conjuntos de decisiones extraídos: {done}/{idwFiles.Length} (*.decisions.json).");
        Environment.ExitCode = done > 0 ? 0 : 2;
    }
    catch (Exception ex) { Console.WriteLine($"ERROR: {ex.Message}"); Environment.ExitCode = 2; }
    finally
    {
        try { decisionsConnector.CloseInventor(); }
        catch (Exception ex) { Console.WriteLine($"Aviso al cerrar Inventor: {ex.Message}"); }
    }
    return;
}

// ── Modo --pro-corpus (98ª): reglas PRO medidas sobre el corpus HUMANO (abre Inventor) ──────
// Revisión del usuario (98ª): antes de dar consecuencia (score/coste/restricción) a ninguna
// regla pro-*, medir cuáles aparecen de verdad en los planos del delineante — un aviso FRECUENTE
// en el corpus humano señala una regla mal calibrada (o falsa), no un defecto del delineante.
// Ejecuta los MISMOS analizadores que el QA de generación (anti-divergencia). [--max N] acota.
if (args.Contains("--pro-corpus"))
{
    var proTarget = OptionValue("--pro-corpus");
    if (proTarget != null) proTarget = Path.GetFullPath(proTarget);
    var proIdws = proTarget != null && Directory.Exists(proTarget)
        ? Directory.GetFiles(proTarget, "*.idw", SearchOption.AllDirectories)
        : Array.Empty<string>();
    if (proIdws.Length == 0)
    {
        Console.WriteLine("Uso: --pro-corpus <carpeta con .idw> [--max N]");
        Environment.ExitCode = 2;
        return;
    }
    var proMax = int.TryParse(OptionValue("--max"), out var mpc) && mpc > 0 ? mpc : int.MaxValue;
    if (proIdws.Length > proMax) proIdws = proIdws.Take(proMax).ToArray();

    var proConnector = new InventorConnector();
    try
    {
        Console.WriteLine($"Abriendo Autodesk Inventor para auditar {proIdws.Length} plano(s) del corpus...");
        proConnector.StartInventor(visible: true, Console.WriteLine);
        var proRunner = new InventorJobRunner(proConnector, Console.WriteLine);

        var proAudits = new List<ProCorpusAuditor.SheetAudit>();
        var proDone = 0;
        foreach (var idw in proIdws)
        {
            try
            {
                proRunner.RunResilient($"pro-audit de {Path.GetFileName(idw)}", app =>
                    proAudits.AddRange(new ProCorpusAuditor(app, Console.WriteLine).Audit(idw)));
                proDone++;
            }
            catch (Exception ex) { Console.WriteLine($"ERROR con '{idw}': {ex.Message}"); }
        }

        // CSV por hoja×categoría; las hojas sin hallazgos dejan fila "-" (el denominador de la
        // estadística — sin ellas el % de afectación no significa nada).
        var proCsv = new System.Text.StringBuilder("Plano;Hoja;Cotas;Vistas;Categoria;Confianza;Avisos\r\n");
        foreach (var a in proAudits)
        {
            if (a.Findings.Count == 0)
            {
                proCsv.AppendLine($"{a.Drawing};{a.Sheet};{a.Dimensions};{a.OrthoViews};-;-;0");
                continue;
            }
            foreach (var g in a.Findings.GroupBy(f => (f.Category, f.Confidence)))
                proCsv.AppendLine($"{a.Drawing};{a.Sheet};{a.Dimensions};{a.OrthoViews};" +
                                  $"{g.Key.Category};{g.Key.Confidence};{g.Count()}");
        }
        var proCsvPath = Path.Combine(proTarget!, "pro-corpus.csv");
        File.WriteAllText(proCsvPath, proCsv.ToString());

        Console.WriteLine();
        Console.WriteLine($"=== PRO sobre el corpus humano: {proDone}/{proIdws.Length} plano(s) · " +
                          $"{proAudits.Count} hoja(s), {proAudits.Count(a => a.Dimensions > 0)} con cotas ===");
        foreach (var g in proAudits.SelectMany(a => a.Findings.Select(f => (Audit: a, Finding: f)))
                     .GroupBy(x => (x.Finding.Category, x.Finding.Confidence))
                     .OrderByDescending(g => g.Count()))
        {
            var hojasAfectadas = g.Select(x => (x.Audit.Drawing, x.Audit.Sheet)).Distinct().Count();
            Console.WriteLine($"  {g.Key.Category} [{g.Key.Confidence}]: {g.Count()} aviso(s) en " +
                              $"{hojasAfectadas} hoja(s) — {100.0 * hojasAfectadas / Math.Max(1, proAudits.Count):F0}% del corpus medido");
        }
        Console.WriteLine($"Detalle → {proCsvPath}");
        Environment.ExitCode = proDone > 0 ? 0 : 2;
    }
    catch (Exception ex) { Console.WriteLine($"ERROR: {ex.Message}"); Environment.ExitCode = 2; }
    finally
    {
        try { proConnector.CloseInventor(); }
        catch (Exception ex) { Console.WriteLine($"Aviso al cerrar Inventor: {ex.Message}"); }
    }
    return;
}

// ── Modo --minar-estratificado (CRIT-E, 93ª-sexies): el minado CON ESTRATO y degradación ───
// La crítica del segundo analista hecha ejecutable: cada patrón se mina dentro de un grupo
// homogéneo, el estrato se DECLARA (con sus ejes ciegos), la degradación deja constancia del
// eje que soltó, y las contradicciones entre estratos se REPORTAN en vez de promediarse.
// No abre Inventor: lee los digests (D7c limpios) y las fichas de modelo (P3b).
if (args.Contains("--minar-estratificado"))
{
    var raizCorpus = OptionValue("--minar-estratificado");
    var digestPath = OptionValue("--digests")
        ?? (raizCorpus != null ? Path.Combine(raizCorpus, "digests-pke.jsonl") : null);
    if (digestPath == null || !File.Exists(digestPath))
    {
        Console.WriteLine("Uso: --minar-estratificado <carpeta del corpus> [--digests <digests-pke.jsonl>] [--fichas <fichas-modelo.json>]");
        Environment.ExitCode = 2;
        return;
    }

    // Fichas del modelo (P3b): resuelven el eje «tipo de pieza». Sin ellas ese eje va CIEGO
    // y el estrato lo declara — nunca se rellena por descarte.
    var fichasEstrato = OptionValue("--fichas") ?? Path.Combine(projectRoot, "fichas-modelo.json");
    InventorDrawingAutomation.Core.Calibration.ModelCardIndex? indiceFichas = null;
    if (File.Exists(fichasEstrato))
    {
        try
        {
            var cards = System.Text.Json.JsonSerializer
                .Deserialize<List<InventorDrawingAutomation.Core.Calibration.ModelCard>>(
                    File.ReadAllText(fichasEstrato));
            if (cards is { Count: > 0 })
                indiceFichas = new InventorDrawingAutomation.Core.Calibration.ModelCardIndex(cards);
        }
        catch (Exception ex) { Console.WriteLine($"Aviso: fichas ilegibles ({ex.Message}) — el eje tipo-pieza quedará ciego."); }
    }
    Console.WriteLine(indiceFichas == null
        ? "Sin fichas de modelo: el eje «tipo-pieza» irá CIEGO (declarado)."
        : $"Fichas de modelo: {indiceFichas.Count} (eje «tipo-pieza» resuelto donde haya ficha).");

    // Observaciones: una por (plano × pregunta), con el estrato construido de lo que HAY.
    var observaciones = new List<InventorDrawingAutomation.Core.DecisionMining.StratifiedObservation>();
    var planos = 0;
    var digestsDescartados = 0;
    var motivosDescarte = new List<string>();
    foreach (var linea in File.ReadLines(digestPath))
    {
        if (string.IsNullOrWhiteSpace(linea)) continue;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(linea);
            var raiz = doc.RootElement;
            var id = raiz.GetProperty("id").GetString() ?? "";
            var fam = raiz.TryGetProperty("fam", out var f) ? f.GetString() ?? "?" : "?";
            var nivel = raiz.TryGetProperty("nivel", out var nv) ? nv.GetString() ?? "?" : "?";
            var cotas = raiz.TryGetProperty("n", out var nEl) && nEl.TryGetInt32(out var nn) ? nn : 0;

            // v = [total, ortogonales, DETALLES, ISO, SECCIONES] — el orden que ESCRIBE el digest
            // (`--pke-digest`, y así lo leen `PkeDigest.IsoCount/SectionCount/DetailCount` y el
            // KnowledgeValidator). ⚠️ 93ª-septies: la primera versión de este minero declaraba
            // «[total, orto, iso, secciones, detalles]» y leía los tres últimos PERMUTADOS: minaba
            // `uso-iso` de los detalles, `uso-seccion` de las isos y `uso-detalle` de las secciones.
            // De ahí salieron el «3/6 piezas del 14142 con sección» y el «0/6 con iso» de la
            // nocturna, que la fuente primaria (los *.decisions.json) desmiente: esas 3 piezas
            // llevan ISO y ninguna lleva sección.
            int V(int i) => raiz.TryGetProperty("v", out var v) && v.ValueKind == System.Text.Json.JsonValueKind.Array
                && v.GetArrayLength() > i && v[i].TryGetInt32(out var x) ? x : 0;
            var globos = raiz.TryGetProperty("glo", out var g) && g.TryGetInt32(out var gg) ? gg : 0;
            // `tab` es null cuando el plano NO tiene tablas, y `TryGetProperty` sobre un null LANZA:
            // por eso 8 de los 176 digests (justo los planos sin tabla) se caían enteros del minado
            // — el sesgo más silencioso posible. Se comprueba el ValueKind antes de entrar.
            var tablas = raiz.TryGetProperty("tab", out var t)
                && t.ValueKind == System.Text.Json.JsonValueKind.Object
                && t.TryGetProperty("n", out var tn)
                && tn.TryGetInt32(out var ttn) ? ttn : 0;

            var estrato = InventorDrawingAutomation.Core.DecisionMining.CorpusStratumBuilder.Build(
                fam, nivel, indiceFichas?.Find(id), numeroCotas: cotas);

            void Obs(string pregunta, string respuesta) =>
                observaciones.Add(new InventorDrawingAutomation.Core.DecisionMining
                    .StratifiedObservation(id, estrato, pregunta, respuesta));

            Obs("uso-seccion", V(4) > 0 ? "si" : "no");
            Obs("uso-iso", V(3) > 0 ? "si" : "no");
            Obs("uso-detalle", V(2) > 0 ? "si" : "no");
            Obs("uso-globos", globos > 0 ? "si" : "no");
            Obs("uso-tabla", tablas > 0 ? "si" : "no");
            Obs("numero-vistas", V(0) <= 2 ? "1-2" : V(0) <= 4 ? "3-4" : "5+");
            planos++;
        }
        // Un digest ilegible se DESCARTA, pero se cuenta y se dice: el `catch {}` mudo original
        // se comía 8 de los 176 sin que nadie lo supiera (93ª-septies), y un corpus que dice 168
        // cuando el fichero tiene 176 es exactamente la clase de silencio que luego se afirma
        // como medida.
        catch (Exception ex)
        {
            digestsDescartados++;
            if (motivosDescarte.Count < 3) motivosDescarte.Add(ex.Message);
        }
    }

    Console.WriteLine($"Corpus: {planos} plano(s) → {observaciones.Count} observación(es)." +
        (digestsDescartados > 0
            ? $" ⚠️ {digestsDescartados} digest(s) DESCARTADO(S) por ilegibles: {string.Join(" · ", motivosDescarte)}"
            : ""));

    var patrones = InventorDrawingAutomation.Core.DecisionMining.StratifiedMiner.Mine(observaciones);
    var contradicciones = InventorDrawingAutomation.Core.DecisionMining.StratifiedMiner
        .FindContradictions(patrones);

    var sb = new System.Text.StringBuilder();
    sb.AppendLine("=== MINADO ESTRATIFICADO (CRIT-E) ===");
    sb.AppendLine($"{planos} planos · {observaciones.Count} observaciones · {patrones.Count} patrón(es)");
    sb.AppendLine();
    sb.AppendLine("--- PATRONES (estrato declarado; degradación con constancia) ---");
    foreach (var p in patrones.OrderBy(p => p.QuestionId, StringComparer.Ordinal)
                              .ThenByDescending(p => p.Support))
        sb.AppendLine("  " + p.Describe());

    sb.AppendLine();
    sb.AppendLine($"--- CONTRADICCIONES entre estratos: {contradicciones.Count} ---");
    if (contradicciones.Count == 0)
        sb.AppendLine("  (ninguna: los estratos hermanos coinciden donde ambos tienen soporte)");
    foreach (var c in contradicciones) sb.AppendLine("  " + c.Describe());

    // Criterio de aceptación del plan: ¿aparece algún patrón que la MEZCLA esconde? Se compara
    // con el minado a (familia × nivel) — el alcance que el sistema usa hoy.
    var finos = patrones.Where(p => p.Stratum.EjesCiegos.Count < 4).ToList();
    sb.AppendLine();
    sb.AppendLine($"--- CRITERIO DE ACEPTACIÓN: {finos.Count} patrón(es) en estrato MÁS FINO que (familia × nivel) ---");
    foreach (var p in finos) sb.AppendLine("  ⭐ " + p.Describe());
    if (finos.Count == 0)
        sb.AppendLine("  Ninguno: con la señal de hoy, estratificar más NO revela criterio nuevo (resultado honesto).");

    var informe = sb.ToString();
    Console.WriteLine(informe);
    var salidaEstrato = OptionValue("--salida")
        ?? Path.Combine(Path.GetDirectoryName(digestPath) ?? projectRoot, "minado-estratificado.txt");
    File.WriteAllText(salidaEstrato, informe);
    Console.WriteLine($"Informe → {salidaEstrato}");
    Environment.ExitCode = patrones.Count > 0 ? 0 : 2;
    return;
}

// ── Modo --fichas-modelo (P3b, 93ª-sexies): la FICHA DEL MODELO de cada .ipt/.iam ──────────
// Lee del MODELO las tres señales que el plano no lleva y que CalibrationFamilyResolver
// declaraba faltantes: caja envolvente, chapa y soldadura. Una pasada por proyectos3d.
if (args.Contains("--fichas-modelo"))
{
    var raiz = OptionValue("--fichas-modelo");
    if (raiz != null) raiz = Path.GetFullPath(raiz);   // F27: COM exige rutas ABSOLUTAS
    if (raiz == null || !Directory.Exists(raiz))
    {
        Console.WriteLine("Uso: --fichas-modelo <raíz de modelos> [--salida <fichas-modelo.json>]");
        Environment.ExitCode = 2;
        return;
    }

    var modelos = Directory.EnumerateFiles(raiz, "*.i*", SearchOption.AllDirectories)
        .Where(f => Path.GetExtension(f).ToLowerInvariant() is ".ipt" or ".iam")
        // Los ficheros de versiones antiguas (OldVersions) no son el modelo vigente.
        .Where(f => !f.Contains(Path.DirectorySeparatorChar + "OldVersions" + Path.DirectorySeparatorChar,
                                StringComparison.OrdinalIgnoreCase))
        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
        .ToList();
    if (modelos.Count == 0)
    {
        Console.WriteLine($"No hay .ipt/.iam bajo '{raiz}'.");
        Environment.ExitCode = 2;
        return;
    }

    var salidaFichas = OptionValue("--salida")
        ?? Path.Combine(projectRoot, "fichas-modelo.json");
    Console.WriteLine($"Ficha del modelo (P3b): {modelos.Count} modelo(s) bajo '{raiz}'.");

    var fichasConnector = new InventorConnector();
    var fichas = new List<InventorDrawingAutomation.Core.Calibration.ModelCard>();
    try
    {
        fichasConnector.StartInventor(visible: true, Console.WriteLine);
        var fichasRunner = new InventorJobRunner(fichasConnector, Console.WriteLine);
        var leidas = 0;
        foreach (var modelo in modelos)
        {
            try
            {
                fichasRunner.RunResilient($"ficha de {Path.GetFileName(modelo)}", app =>
                    fichas.Add(new ModelCardReader(app, Console.WriteLine).Read(modelo)));
                leidas++;
                if (leidas % 25 == 0) Console.WriteLine($"  … {leidas}/{modelos.Count}");
            }
            catch (Exception ex) { Console.WriteLine($"ERROR con '{modelo}': {ex.Message}"); }
        }

        File.WriteAllText(salidaFichas, System.Text.Json.JsonSerializer.Serialize(fichas,
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

        var conCaja  = fichas.Count(f => f.HasBox);
        var soldados = fichas.Count(f => f.IsWeldment == true);
        var chapas   = fichas.Count(f => f.IsSheetMetal == true);
        Console.WriteLine($"Fichas → {salidaFichas}");
        Console.WriteLine($"  {fichas.Count} ficha(s): {conCaja} con caja envolvente · " +
                          $"{soldados} soldado(s) · {chapas} de chapa.");
        Environment.ExitCode = fichas.Count > 0 ? 0 : 2;
    }
    catch (Exception ex) { Console.WriteLine($"ERROR: {ex.Message}"); Environment.ExitCode = 2; }
    finally
    {
        try { fichasConnector.CloseInventor(); }
        catch (Exception ex) { Console.WriteLine($"Aviso al cerrar Inventor: {ex.Message}"); }
    }
    return;
}

// ── Modo --align-a0 (ALIGN-A0): MINIPROYECTO del Alignment Engine, no producción ────────────
// ¿Las cotas MANUALES del delineante llevan el puente al modelo (Intent.Geometry → DrawingCurve
// → ModelGeometry → identidad estable)? El informe decide si A1-A4 se construyen o no.
if (args.Contains("--align-a0"))
{
    var objetivo = OptionValue("--align-a0");
    if (objetivo != null) objetivo = Path.GetFullPath(objetivo);
    var maxPlanos = int.TryParse(OptionValue("--max"), out var m) && m > 0 ? m : 3;

    var planos = objetivo switch
    {
        not null when File.Exists(objetivo) && objetivo.EndsWith(".idw", StringComparison.OrdinalIgnoreCase)
            => new[] { objetivo },
        not null when Directory.Exists(objetivo)
            => Directory.GetFiles(objetivo, "*.idw", SearchOption.AllDirectories)
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).Take(maxPlanos).ToArray(),
        _ => Array.Empty<string>(),
    };
    if (planos.Length == 0)
    {
        Console.WriteLine("Uso: --align-a0 <ruta.idw|carpeta con .idw> [--max N] (por defecto 3 planos)");
        Environment.ExitCode = 2;
        return;
    }

    Console.WriteLine($"ALIGN-A0: sondeando {planos.Length} plano(s) MANUAL(es)...");
    var probeConnector = new InventorConnector();
    var resultados = new List<AlignmentProbe.ProbeResult>();
    try
    {
        probeConnector.StartInventor(visible: true, Console.WriteLine);
        var probeRunner = new InventorJobRunner(probeConnector, Console.WriteLine);
        foreach (var idw in planos)
        {
            try
            {
                probeRunner.RunResilient($"sonda A0 de {Path.GetFileName(idw)}", app =>
                    resultados.Add(new AlignmentProbe(app, Console.WriteLine).Probe(idw)));
            }
            catch (Exception ex) { Console.WriteLine($"ERROR con '{idw}': {ex.Message}"); }
        }

        var informe = AlignmentProbe.Report(resultados);
        Console.WriteLine();
        Console.WriteLine(informe);
        var salidaA0 = OptionValue("--salida") ?? Path.Combine(projectRoot, "align-a0-informe.txt");
        File.WriteAllText(salidaA0, informe);
        Console.WriteLine($"Informe → {salidaA0}");
        Environment.ExitCode = resultados.Count > 0 ? 0 : 2;
    }
    catch (Exception ex) { Console.WriteLine($"ERROR: {ex.Message}"); Environment.ExitCode = 2; }
    finally
    {
        try { probeConnector.CloseInventor(); }
        catch (Exception ex) { Console.WriteLine($"Aviso al cerrar Inventor: {ex.Message}"); }
    }
    return;
}

// ── Modo --procedencia (94ª, R4): sella una corrida EXISTENTE con su metadato ────────────────
// Hermano data-only del sellado automático que hace `--generate` al cerrar. Sirve para dos cosas:
// probar el mecanismo SIN abrir Inventor (un metadato que no se ha visto escribir no está probado)
// y RETROAJUSTAR corridas anteriores. NO abre Inventor.
if (args.Contains("--procedencia"))
{
    var carpeta = ResolveRunFolder(OptionValue("--procedencia"));
    if (carpeta == null)
    {
        Console.WriteLine("Uso: --procedencia <corrida>   (carpeta de output/, o ruta absoluta)");
        Environment.ExitCode = 2;
        return;
    }
    // retrofitted: true — se sella algo que ya existía, así que lo capturado es el estado de AHORA.
    var escrito = RunProvenanceCollector.WriteFor(carpeta, Console.WriteLine, retrofitted: true);
    if (escrito == null)
    {
        Console.WriteLine($"No se pudo escribir la procedencia en {carpeta}.");
        Environment.ExitCode = 2;
    }
    return;
}

// ── Modo --cotejar-conocimiento (93ª-octies): EL DETECTOR DE CONOCIMIENTO FALSO ─────────────
// Las recetas de vistas y el minado estratificado miden el MISMO corpus por caminos distintos
// (campos CON NOMBRE del decisions.json vs array POSICIONAL del digest). Si difieren, uno está mal
// — y así se cazó la legenda permutada que fabricó «la sección es el idioma del oficio» durante una
// sesión entera. Este verbo lo hace automático. NO abre Inventor.
if (args.Contains("--cotejar-conocimiento"))
{
    var raizCot = OptionValue("--cotejar-conocimiento")
        ?? Path.Combine(projectRoot, "..", "..", "227_idw");
    var recetasCotPath = OptionValue("--recetas") ?? Path.Combine(projectRoot, "recetas-vistas-pke.json");
    var digestsCotPath = OptionValue("--digests") ?? Path.Combine(Path.GetFullPath(raizCot), "digests-pke.jsonl");

    if (!File.Exists(recetasCotPath) || !File.Exists(digestsCotPath))
    {
        Console.WriteLine($"Uso: --cotejar-conocimiento <corpus> [--recetas <recetas-vistas-pke.json>] [--digests <digests-pke.jsonl>]");
        Console.WriteLine($"  recetas: {recetasCotPath} ({(File.Exists(recetasCotPath) ? "ok" : "NO EXISTE")})");
        Console.WriteLine($"  digests: {digestsCotPath} ({(File.Exists(digestsCotPath) ? "ok" : "NO EXISTE")})");
        Environment.ExitCode = 2;
        return;
    }

    // Recetas (alcance familia×nivel, que es el que el minado estratificado también produce).
    var recetasCot = new List<InventorDrawingAutomation.Core.Pke.ViewRecipePattern>();
    try
    {
        using var docRec = System.Text.Json.JsonDocument.Parse(File.ReadAllText(recetasCotPath));
        var arr = docRec.RootElement.TryGetProperty("vistas", out var v) ? v : docRec.RootElement;
        recetasCot = System.Text.Json.JsonSerializer
            .Deserialize<List<InventorDrawingAutomation.Core.Pke.ViewRecipePattern>>(arr.GetRawText())
            ?? new List<InventorDrawingAutomation.Core.Pke.ViewRecipePattern>();
    }
    catch (Exception ex) { Console.WriteLine($"Recetas ilegibles: {ex.Message}"); Environment.ExitCode = 2; return; }

    // Minado: se recalcula aquí desde el digest con la MISMA legenda que el escritor
    // (`v = [total, orto, detalles, iso, secciones]`) — si alguien la vuelve a permutar, el cotejo
    // lo cantará porque las recetas no cambian.
    var porGrupo = new Dictionary<(string, string), (int Total, int Iso, int Sec, int Det)>();
    foreach (var linea in File.ReadLines(digestsCotPath))
    {
        if (string.IsNullOrWhiteSpace(linea)) continue;
        try
        {
            using var d = System.Text.Json.JsonDocument.Parse(linea);
            var r = d.RootElement;
            var fam = r.TryGetProperty("fam", out var f) ? f.GetString() ?? "?" : "?";
            var niv = r.TryGetProperty("nivel", out var n) ? n.GetString() ?? "?" : "?";
            int V(int i) => r.TryGetProperty("v", out var vv) && vv.ValueKind == System.Text.Json.JsonValueKind.Array
                && vv.GetArrayLength() > i && vv[i].TryGetInt32(out var x) ? x : 0;
            var k = (fam, niv);
            var acc = porGrupo.TryGetValue(k, out var a) ? a : (Total: 0, Iso: 0, Sec: 0, Det: 0);
            porGrupo[k] = (acc.Total + 1, acc.Iso + (V(3) > 0 ? 1 : 0),
                           acc.Sec + (V(4) > 0 ? 1 : 0), acc.Det + (V(2) > 0 ? 1 : 0));
        }
        catch { }
    }

    var respuestas = new Dictionary<(string, string, string), (string, double)>();
    foreach (var kv in porGrupo)
    {
        var (fam, niv) = kv.Key;
        var (total, iso, sec, det) = kv.Value;
        if (total == 0) continue;
        void Add(string pregunta, int cuantos)
        {
            var pct = 100.0 * cuantos / total;
            respuestas[(fam, niv, pregunta)] = pct >= 50 ? ("si", pct) : ("no", 100 - pct);
        }
        Add("uso-iso", iso);
        Add("uso-seccion", sec);
        Add("uso-detalle", det);
    }

    var hallazgos = InventorDrawingAutomation.Core.Pke.KnowledgeCrossCheck.Comparar(recetasCot, respuestas);
    var informeCot = InventorDrawingAutomation.Core.Pke.KnowledgeCrossCheck.Informe(hallazgos, porGrupo.Count);
    Console.WriteLine(informeCot);
    var salidaCot = OptionValue("--salida")
        ?? Path.Combine(Path.GetDirectoryName(digestsCotPath) ?? projectRoot, "cotejo-conocimiento.txt");
    File.WriteAllText(salidaCot, informeCot);
    Console.WriteLine($"Informe → {salidaCot}");
    Environment.ExitCode = hallazgos.Count == 0 ? 0 : 1;   // 1 = hay que mirarlo, no es un crash
    return;
}

// ── Modo --exportar-pdf (93ª-septies): PDF de cada .idw de una carpeta ──────────────────────
// Cierra el pendiente «exportar los PDFs de los 227» y le da consumidor a `DrawingExporter`, que
// estaba completo y sin un solo llamador. ABRE INVENTOR (traductor PDF nativo).
if (args.Contains("--exportar-pdf"))
{
    var raizPdf = OptionValue("--exportar-pdf");
    if (raizPdf != null) raizPdf = Path.GetFullPath(raizPdf);   // F27: COM exige rutas ABSOLUTAS
    if (raizPdf == null || !Directory.Exists(raizPdf))
    {
        Console.WriteLine("Uso: --exportar-pdf <carpeta con .idw> [--max N] [--salida <carpeta>]");
        Environment.ExitCode = 2;
        return;
    }

    var maxPdf = int.TryParse(OptionValue("--max"), out var mp) && mp > 0 ? mp : int.MaxValue;
    var destinoPdf = OptionValue("--salida");
    var idwsPdf = Directory.GetFiles(raizPdf, "*.idw", SearchOption.AllDirectories)
        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).Take(maxPdf).ToArray();
    Console.WriteLine($"Exportando {idwsPdf.Length} plano(s) a PDF…");

    var pdfConnector = new InventorConnector();
    var hechos = 0; var fallos = 0;
    try
    {
        pdfConnector.StartInventor(visible: false, Console.WriteLine);
        var pdfRunner = new InventorJobRunner(pdfConnector, Console.WriteLine);
        foreach (var idw in idwsPdf)
        {
            var pdf = destinoPdf == null
                ? Path.ChangeExtension(idw, ".pdf")
                : Path.Combine(Path.GetFullPath(destinoPdf), Path.GetFileNameWithoutExtension(idw) + ".pdf");
            try
            {
                pdfRunner.RunResilient($"PDF de {Path.GetFileName(idw)}", app =>
                    new DrawingExporter(app).ExportToPdf(idw, pdf));
                hechos++;
            }
            catch (Exception ex) { fallos++; Console.WriteLine($"ERROR con '{idw}': {ex.Message}"); }
        }
    }
    catch (Exception ex) { Console.WriteLine($"ERROR: {ex.Message}"); Environment.ExitCode = 2; }
    finally
    {
        try { pdfConnector.CloseInventor(); }
        catch (Exception ex) { Console.WriteLine($"Aviso al cerrar Inventor: {ex.Message}"); }
    }
    Console.WriteLine($"PDFs exportados: {hechos}/{idwsPdf.Length} ({fallos} fallo(s)).");
    Environment.ExitCode = hechos > 0 ? 0 : 2;
    return;
}

// ── Modo --exportar-dxf (94ª, L2): el DESARROLLO de cada pieza de chapa, en el formato que come
// la máquina de corte. ABRE INVENTOR.
// Sale del FLAT PATTERN del modelo, NO del .idw: un plano traducido arrastra cajetín, cotas y marco,
// que la cortadora no sabe leer. Y es el cinturón de seguridad de L1 — sacar el desarrollo de la
// vista principal del PDF solo es aceptable si su información no se pierde: primero la red.
if (args.Contains("--exportar-dxf"))
{
    var raizDxf = OptionValue("--exportar-dxf");
    if (raizDxf != null) raizDxf = Path.GetFullPath(raizDxf);   // F27: COM exige rutas ABSOLUTAS
    var esFicheroUnico = raizDxf != null && File.Exists(raizDxf) &&
                         raizDxf.EndsWith(".ipt", StringComparison.OrdinalIgnoreCase);
    if (raizDxf == null || (!esFicheroUnico && !Directory.Exists(raizDxf)))
    {
        Console.WriteLine("Uso: --exportar-dxf <carpeta con .ipt | fichero .ipt> [--max N] [--salida <carpeta>]");
        Environment.ExitCode = 2;
        return;
    }

    var maxDxf = int.TryParse(OptionValue("--max"), out var md) && md > 0 ? md : int.MaxValue;
    var destinoDxf = OptionValue("--salida");
    var iptsDxf = esFicheroUnico
        ? new[] { raizDxf }
        : Directory.GetFiles(raizDxf, "*.ipt", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).Take(maxDxf).ToArray();
    Console.WriteLine($"Analizando {iptsDxf.Length} pieza(s) para exportar su desarrollo a DXF…");

    var dxfConnector = new InventorConnector();
    int exportados = 0, noChapa = 0, sinDesarrollo = 0, fallosDxf = 0;
    try
    {
        dxfConnector.StartInventor(visible: false, Console.WriteLine);
        var exporterDxf = new DrawingExporter(dxfConnector.Application!);
        foreach (var ipt in iptsDxf)
        {
            var salidaDxf = destinoDxf != null
                ? Path.Combine(Path.GetFullPath(destinoDxf), Path.GetFileNameWithoutExtension(ipt) + ".dxf")
                : Path.ChangeExtension(ipt, ".dxf");
            switch (exporterDxf.ExportFlatPatternToDxf(ipt, salidaDxf, Console.WriteLine))
            {
                case DrawingExporter.DxfOutcome.Exported:
                    exportados++;
                    Console.WriteLine($"[DXF] {Path.GetFileName(salidaDxf)} ← {new FileInfo(salidaDxf).Length} bytes");
                    break;
                // No ser chapa NO es un fallo: es el caso mayoritario y se cuenta APARTE, para que
                // el recuento final no mienta ni por exceso ni por defecto.
                case DrawingExporter.DxfOutcome.NotSheetMetal:  noChapa++;       break;
                case DrawingExporter.DxfOutcome.NoFlatPattern:  sinDesarrollo++; break;
                default:                                        fallosDxf++;     break;
            }
        }
    }
    catch (Exception ex) { Console.WriteLine($"ERROR: {ex.Message}"); Environment.ExitCode = 2; }
    finally
    {
        try { dxfConnector.CloseInventor(); }
        catch (Exception ex) { Console.WriteLine($"Aviso al cerrar Inventor: {ex.Message}"); }
    }

    Console.WriteLine($"DXF exportados: {exportados} de {iptsDxf.Length} pieza(s) — " +
                      $"{noChapa} no son chapa, {sinDesarrollo} sin desarrollo, {fallosDxf} fallo(s).");
    // Exit 2 solo si NINGUNA chapa salió habiendo chapas: si no había chapas, no hay nada que fallar.
    var chapasDxf = exportados + sinDesarrollo + fallosDxf;
    Environment.ExitCode = chapasDxf > 0 && exportados == 0 ? 2 : 0;
    return;
}

// ── Modo --minar-decisiones: KNOWLEDGE BASE desde el dataset (PLAN v2 Fase 3/4, NO abre Inventor) ──
if (args.Contains("--minar-decisiones"))
{
    var folder = OptionValue("--minar-decisiones");
    if (folder == null || !Directory.Exists(folder))
    {
        Console.WriteLine("Uso: --minar-decisiones <carpeta con *.decisions.json>");
        Environment.ExitCode = 2;
        return;
    }

    var jsonOpts = new System.Text.Json.JsonSerializerOptions
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };
    var files = Directory.GetFiles(folder, "*.decisions.json", SearchOption.AllDirectories);
    var dataset = new List<InventorDrawingAutomation.Core.DecisionMining.FamilyDecisionSet>();

    // Fichas del modelo (P3b) para el ESTRATO de cada plano — mismo mecanismo que en
    // `--minar-estratificado` y `--comparar-decisiones`. Sin ellas, los ejes finos van ciegos.
    InventorDrawingAutomation.Core.Calibration.ModelCardIndex? fichasMinado = null;
    var fichasMinPath = OptionValue("--fichas") ?? Path.Combine(projectRoot, "fichas-modelo.json");
    if (File.Exists(fichasMinPath))
    {
        try
        {
            var cards = System.Text.Json.JsonSerializer
                .Deserialize<List<InventorDrawingAutomation.Core.Calibration.ModelCard>>(
                    File.ReadAllText(fichasMinPath));
            if (cards is { Count: > 0 })
                fichasMinado = new InventorDrawingAutomation.Core.Calibration.ModelCardIndex(cards);
        }
        catch (Exception ex) { Console.WriteLine($"Aviso: fichas ilegibles ({ex.Message}) — los ejes finos del estrato quedarán ciegos."); }
    }
    // F25 (89ª-quinquies): fallback por NOMBRE — mapa basename→extensión desde --modelos <raíz>.
    var modelExt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    if (OptionValue("--modelos") is string modelosRoot && Directory.Exists(modelosRoot))
        foreach (var mf in Directory.EnumerateFiles(modelosRoot, "*.i*", SearchOption.AllDirectories))
        {
            var ext = Path.GetExtension(mf).ToLowerInvariant();
            if (ext is ".ipt" or ".iam") modelExt.TryAdd(Path.GetFileNameWithoutExtension(mf), ext);
        }
    foreach (var f in files)
    {
        try
        {
            var set = System.Text.Json.JsonSerializer
                .Deserialize<InventorDrawingAutomation.Core.Drafting.DraftingDecisionSet>(
                    File.ReadAllText(f), jsonOpts);
            if (set == null) continue;
            // Familia = carpeta raíz relativa (misma convención que --patrones).
            var rel = Path.GetRelativePath(folder, f);
            var family = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
            if (family.EndsWith(".decisions.json", StringComparison.OrdinalIgnoreCase)) family = "(raíz)";
            // Nombre de plano (evidencia por plano, I3): el fichero sin sufijos.
            var planName = Path.GetFileName(f);
            foreach (var suffix in new[] { ".idw.decisions.json", ".decisions.json" })
                if (planName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                { planName = planName[..^suffix.Length]; break; }
            if (set.ModelExtension == null && modelExt.TryGetValue(planName, out var extF25))
                set = set with { ModelExtension = extF25 };

            // MINEROS-ESTRATO (93ª-septies): el ESTRATO del plano viaja con sus decisiones — nivel
            // (D6), tipo de pieza (ficha P3b) y complejidad (nº de cotas). Sin ficha, esos ejes van
            // CIEGOS y declarados; el minero emite entonces solo los alcances que sostenga.
            var fichaMin = fichasMinado?.Find(planName);
            var nivelMin = InventorDrawingAutomation.Core.Pke.PlanoLevelClassifier.Classify(
                planName, set.ModelExtension ?? fichaMin?.Extension,
                set.Signature.TotalDimensions, set.Document);
            var estratoMin = InventorDrawingAutomation.Core.DecisionMining.CorpusStratumBuilder.Build(
                family, nivelMin.Level, fichaMin, numeroCotas: set.Signature.TotalDimensions);

            dataset.Add(new InventorDrawingAutomation.Core.DecisionMining.FamilyDecisionSet(
                family, set, planName, estratoMin));
        }
        catch (Exception ex) { Console.WriteLine($"Aviso: no se pudo leer '{f}': {ex.Message}"); }
    }

    if (dataset.Count == 0)
    {
        Console.WriteLine($"No se encontraron *.decisions.json en '{folder}' (crearlos con --decisiones).");
        Environment.ExitCode = 2;
        return;
    }

    var kb = InventorDrawingAutomation.Core.DecisionMining.DraftingPatternMiner.Mine(dataset);
    Console.WriteLine($"Dataset: {dataset.Count} plano(s) con decisiones" +
        (fichasMinado != null ? $" · fichas de modelo: {fichasMinado.Count}" : " · SIN fichas (ejes finos ciegos)") + ".");
    Console.WriteLine(kb.ToText());

    // MINEROS-ESTRATO — EL CRITERIO DE ACEPTACIÓN, medido aquí mismo: ¿algún patrón de estrato dice
    // algo DISTINTO de lo que dice su familia? Cada uno es criterio que la mezcla escondía. Cero
    // también es un resultado válido, y queda con su número.
    var finos = kb.Patterns.Count(p => p.EsFino);
    var contradicciones = InventorDrawingAutomation.Core.DecisionMining.DraftingPatternMiner
        .Contradicciones(kb);
    Console.WriteLine();
    Console.WriteLine($"=== ESTRATO: {finos} patrón(es) de estrato · " +
                      $"{contradicciones.Count} CONTRADICEN a su familia ===");
    foreach (var (fino, general) in contradicciones)
        Console.WriteLine($"  ⭐ [{fino.Stratum}] {fino.Key} = {fino.Value} ({fino.Occurrences}/{fino.Support}) " +
                          $"vs familia {general.Families.FirstOrDefault()} = {general.Value} " +
                          $"({general.Occurrences}/{general.Support})");
    if (contradicciones.Count == 0 && finos > 0)
        Console.WriteLine("  (ninguna: donde hay soporte fino, el estrato dice lo mismo que su familia)");
    Console.WriteLine("  ⚠️ Consumo de estas políticas: OFF (PolicyConsumptionGate.EnableStratumPolicies) " +
                      "— cambian decisiones de documento y exigen su A/B.");

    // Policy Extraction (EVOLUCION_IDES_REMANENTE §8) + persistencia JSON (I3): las políticas
    // aprendidas quedan en politicas.json junto a la carpeta minada.
    // NIVELES DE CONOCIMIENTO (ampliación 2026-07-27): --fuente <corpus> estampa la PROCEDENCIA en
    // cada política. Solo el corpus MAESTRO (sin --fuente, o --fuente DelineanteEmpresa) actualiza
    // el politicas.json de la RAÍZ (el que carga la generación); un corpus externo (EngineeringDL…)
    // JAMÁS lo pisa — su conocimiento queda en su carpeta. --sin-raiz fuerza no tocar la raíz.
    var fuente = OptionValue("--fuente");
    var esMaster = string.IsNullOrEmpty(fuente) ||
                   fuente!.Equals("DelineanteEmpresa", StringComparison.OrdinalIgnoreCase);
    var repository = InventorDrawingAutomation.Core.Knowledge.PolicyExtractor.FromKnowledgeBase(
        kb, string.IsNullOrEmpty(fuente) ? "DelineanteEmpresa" : fuente!);

    // LEARNING LOOP (I4) — su PRIMER consumidor real (93ª-septies). El mecanismo
    // (`LearningLoop.DescribeChange`) llevaba desde su creación sin que nadie lo llamara: el barrido
    // de huérfanos lo destapó. Aquí responde a «¿cuánto movió el conocimiento esta pasada?»
    // comparando las políticas nuevas con las que ya había en disco. Informativo; la MEJORA
    // sostenida sigue necesitando caudal de planos nuevos (D1), no código.
    var politicasPrevias = Path.Combine(folder, "politicas.json");
    if (File.Exists(politicasPrevias))
        try
        {
            if (System.Text.Json.JsonSerializer
                    .Deserialize<InventorDrawingAutomation.Core.Knowledge.PolicyRepository>(
                        File.ReadAllText(politicasPrevias), jsonOpts) is { } antes)
                Console.WriteLine("[Learning Loop] " +
                    InventorDrawingAutomation.Core.Knowledge.LearningLoop.DescribeChange(antes, repository));
        }
        catch (Exception ex) { Console.WriteLine($"[Learning Loop] Sin comparación (políticas previas ilegibles: {ex.Message})."); }
    Console.WriteLine();
    Console.WriteLine(repository.ToText());
    try
    {
        var polJson = System.Text.Json.JsonSerializer.Serialize(repository, jsonOpts);
        var polPath = Path.Combine(folder, "politicas.json");
        File.WriteAllText(polPath, polJson);
        // Copia CANÓNICA en la raíz del repo: de aquí la carga la GENERACIÓN (I2) para logar la
        // recomendación del delineante virtual por componente. Así el flujo mina→genera es automático.
        if (esMaster && !args.Contains("--sin-raiz"))
        {
            var rootPath = Path.Combine(projectRoot, "politicas.json");
            File.WriteAllText(rootPath, polJson);
            Console.WriteLine($"Políticas → {polPath} (+ {rootPath} para la generación).");
        }
        else
        {
            Console.WriteLine($"Políticas ({repository.Policies.Count}, fuente " +
                $"{(string.IsNullOrEmpty(fuente) ? "master" : fuente)}) → {polPath} " +
                "(la RAÍZ no se toca: corpus externo / --sin-raiz).");
        }

        // F9 (PLAN v3 / ROADMAP «Paso 5: Registrar»): persistir también la EVIDENCIA observada y
        // la BIBLIOTECA DE ESTRATEGIAS junto a las políticas — el registro completo del mining.
        var evidence = InventorDrawingAutomation.Core.Knowledge.EvidenceExtractor.FromKnowledgeBase(kb);
        File.WriteAllText(Path.Combine(folder, "evidence.json"),
            System.Text.Json.JsonSerializer.Serialize(evidence, jsonOpts));
        var estrategias = InventorDrawingAutomation.Core.Knowledge.ProfessionalStrategyLibrary
            .Build(repository, dataset);
        File.WriteAllText(Path.Combine(folder, "estrategias.json"),
            System.Text.Json.JsonSerializer.Serialize(estrategias, jsonOpts));
        Console.WriteLine($"Evidencia ({evidence.Items.Count} obs.) → evidence.json · " +
                          $"Estrategias ({estrategias.Strategies.Count} familia(s)) → estrategias.json.");
        Console.WriteLine(estrategias.ToText());

        // F25 (89ª-quinquies): PARTICIÓN por tipo de modelo — dos corpus con fuente propia.
        // Fase I: politicas-fabricacion.json (.ipt) es el canon activo; politicas-montaje-conjunto
        // (.iam) se CAPTURA y aparca (Fase II). Los sets sin extensión quedan solo en el corpus
        // mezclado de arriba (compatibilidad).
        var fabSets = dataset.Where(d => d.Decisions.ModelExtension == ".ipt").ToList();
        var iamSets = dataset.Where(d => d.Decisions.ModelExtension == ".iam").ToList();
        if (fabSets.Count > 0 || iamSets.Count > 0)
        {
            void MinarCorpus(List<InventorDrawingAutomation.Core.DecisionMining.FamilyDecisionSet> sets,
                string fuenteCorpus, string fichero)
            {
                if (sets.Count == 0) return;
                var kbC = InventorDrawingAutomation.Core.DecisionMining.DraftingPatternMiner.Mine(sets);
                var repoC = InventorDrawingAutomation.Core.Knowledge.PolicyExtractor
                    .FromKnowledgeBase(kbC, fuenteCorpus);
                File.WriteAllText(Path.Combine(folder, fichero),
                    System.Text.Json.JsonSerializer.Serialize(repoC, jsonOpts));
                Console.WriteLine($"[F25] {fuenteCorpus}: {sets.Count} plano(s) → {repoC.Policies.Count} política(s) → {fichero}");
            }
            MinarCorpus(fabSets, "FabricacionPiezas", "politicas-fabricacion.json");
            // Canon de Fase I en la RAÍZ (solo corpus maestro): de aquí lo carga la generación (F25-c).
            if (esMaster && !args.Contains("--sin-raiz") && fabSets.Count > 0)
                File.Copy(Path.Combine(folder, "politicas-fabricacion.json"),
                    Path.Combine(projectRoot, "politicas-fabricacion.json"), overwrite: true);
            MinarCorpus(iamSets, "ConjuntoMontaje", "politicas-montaje-conjunto.json");
            var sinExt = dataset.Count - fabSets.Count - iamSets.Count;
            if (sinExt > 0) Console.WriteLine($"[F25] {sinExt} plano(s) sin extensión de modelo (fuera de la partición).");
        }
    }
    catch (Exception ex) { Console.WriteLine($"Aviso: no se pudo escribir politicas.json: {ex.Message}"); }
    return;
}

// ── Modo --casos: BIBLIOTECA DE CASOS CBR (PLS-4a / Profesor P1-P2-P4, 90ª — NO abre Inventor) ──
// Lee los *.decisions.json de un dataset (familia = subcarpeta, misma convención que
// --minar-decisiones), reconstruye por plano el CASO (clase → plan de acotación mental) y mina
// los PATRONES DE PLAN por familia («92% usan cara-inferior») con sus EXCEPCIONES aisladas.
// Informativo puro: escribe casos.json + patrones-plan.json junto al dataset; la raíz y la
// generación NO se tocan (el consumo es E2, gated a corrida).
if (args.Contains("--casos"))
{
    var casosFolder = OptionValue("--casos");
    if (casosFolder == null || !Directory.Exists(casosFolder))
    {
        Console.WriteLine("Uso: --casos <carpeta con *.decisions.json> [--modelos <raíz>] [--solo-fabricacion]");
        Environment.ExitCode = 2;
        return;
    }

    var casosJsonOpts = new System.Text.Json.JsonSerializerOptions
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };
    // F25: fallback de extensión por NOMBRE desde --modelos (idéntico a --minar-decisiones).
    var casosModelExt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    if (OptionValue("--modelos") is string casosModelosRoot && Directory.Exists(casosModelosRoot))
        foreach (var mf in Directory.EnumerateFiles(casosModelosRoot, "*.i*", SearchOption.AllDirectories))
        {
            var ext = Path.GetExtension(mf).ToLowerInvariant();
            if (ext is ".ipt" or ".iam") casosModelExt.TryAdd(Path.GetFileNameWithoutExtension(mf), ext);
        }

    var casos = new List<InventorDrawingAutomation.Core.Learning.DrawingCase>();
    foreach (var f in Directory.GetFiles(casosFolder, "*.decisions.json", SearchOption.AllDirectories))
    {
        try
        {
            var set = System.Text.Json.JsonSerializer
                .Deserialize<InventorDrawingAutomation.Core.Drafting.DraftingDecisionSet>(
                    File.ReadAllText(f), casosJsonOpts);
            if (set == null) continue;
            var rel = Path.GetRelativePath(casosFolder, f);
            var family = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
            if (family.EndsWith(".decisions.json", StringComparison.OrdinalIgnoreCase)) family = "(raíz)";
            var planName = Path.GetFileName(f);
            foreach (var suffix in new[] { ".idw.decisions.json", ".decisions.json" })
                if (planName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                { planName = planName[..^suffix.Length]; break; }
            if (set.ModelExtension == null && casosModelExt.TryGetValue(planName, out var extCaso))
                set = set with { ModelExtension = extCaso };
            if (args.Contains("--solo-fabricacion") && set.ModelExtension != ".ipt") continue;
            casos.Add(new InventorDrawingAutomation.Core.Learning.DrawingCase(
                planName,
                InventorDrawingAutomation.Core.Learning.AcotationPlanReconstructor.DescribeClass(family, set),
                InventorDrawingAutomation.Core.Learning.AcotationPlanReconstructor.Reconstruct(set)));
        }
        catch (Exception ex) { Console.WriteLine($"Aviso: no se pudo leer '{f}': {ex.Message}"); }
    }

    if (casos.Count == 0)
    {
        Console.WriteLine($"No se encontraron casos en '{casosFolder}' (crear *.decisions.json con --decisiones).");
        Environment.ExitCode = 2;
        return;
    }

    Console.WriteLine($"Biblioteca de casos: {casos.Count} caso(s) " +
        $"({casos.Count(c => c.Class.ModelExtension == ".ipt")} fabricación, " +
        $"{casos.Count(c => c.Class.ModelExtension == ".iam")} conjunto/montaje, " +
        $"{casos.Count(c => c.Class.ModelExtension == null)} sin extensión).");

    // MINEROS-ESTRATO (93ª-septies): el estrato de cada caso desde su propia clase (nivel por
    // extensión del modelo + complejidad por nº de cotas) y la ficha del modelo si la hay.
    InventorDrawingAutomation.Core.Calibration.ModelCardIndex? fichasCasos = null;
    var fichasCasosPath = OptionValue("--fichas") ?? Path.Combine(projectRoot, "fichas-modelo.json");
    if (File.Exists(fichasCasosPath))
        try
        {
            var cardsCasos = System.Text.Json.JsonSerializer
                .Deserialize<List<InventorDrawingAutomation.Core.Calibration.ModelCard>>(File.ReadAllText(fichasCasosPath));
            if (cardsCasos is { Count: > 0 })
                fichasCasos = new InventorDrawingAutomation.Core.Calibration.ModelCardIndex(cardsCasos);
        }
        catch (Exception ex) { Console.WriteLine($"Aviso: fichas ilegibles ({ex.Message})."); }

    string? EstratoDelCaso(InventorDrawingAutomation.Core.Learning.DrawingCase c)
    {
        if (string.IsNullOrEmpty(c.Class.Family)) return null;
        var nivel = InventorDrawingAutomation.Core.Pke.PlanoLevelClassifier.Classify(
            c.Id, c.Class.ModelExtension, c.Class.DimensionCount, null);
        return InventorDrawingAutomation.Core.DecisionMining.CorpusStratumBuilder.Build(
            c.Class.Family, nivel.Level, fichasCasos?.Find(c.Id),
            numeroCotas: c.Class.DimensionCount).Key;
    }

    var patrones = InventorDrawingAutomation.Core.Learning.PlanPatternMiner.Mine(
        casos, stratumOf: EstratoDelCaso);
    var contradPlan = InventorDrawingAutomation.Core.Learning.PlanPatternMiner.Contradicciones(patrones);
    Console.WriteLine($"Patrones de plan descubiertos (soporte ≥{InventorDrawingAutomation.Core.Learning.PlanPatternMiner.MinSupport}, " +
        $"confianza ≥{InventorDrawingAutomation.Core.Learning.PlanPatternMiner.MinConfidencePct:0}%): {patrones.Count}" +
        $" · {patrones.Count(p => p.EsFino)} de ESTRATO, {contradPlan.Count} contradicen a su familia");
    foreach (var (fino, general) in contradPlan)
        Console.WriteLine($"  ⭐ [{fino.Stratum}] {fino.Aspect} = {fino.Value} ({fino.Pct:0}% de {fino.Support}) " +
                          $"vs familia {general.Family} = {general.Value} ({general.Pct:0}% de {general.Support})");
    foreach (var p in patrones)
    {
        var excepciones = InventorDrawingAutomation.Core.Learning.PlanPatternMiner.Exceptions(casos, p);
        Console.WriteLine("  " + p.Summary() +
            (excepciones.Count > 0
                ? $" — {excepciones.Count} excepción(es): {string.Join(", ", excepciones.Take(3).Select(e => e.Id))}" +
                  (excepciones.Count > 3 ? "…" : "")
                : ""));
    }

    try
    {
        File.WriteAllText(Path.Combine(casosFolder, "casos.json"),
            System.Text.Json.JsonSerializer.Serialize(casos, casosJsonOpts));
        File.WriteAllText(Path.Combine(casosFolder, "patrones-plan.json"),
            System.Text.Json.JsonSerializer.Serialize(patrones, casosJsonOpts));
        Console.WriteLine($"Casos → casos.json · Patrones → patrones-plan.json (en {casosFolder}).");
    }
    catch (Exception ex) { Console.WriteLine($"Aviso: no se pudo persistir la biblioteca: {ex.Message}"); }
    return;
}

// ── Modo --pke-bundles: PKE K1 — inventario de BUNDLES por plano (NO abre Inventor) ──
// PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR (91ª): qué piezas del bundle multimodal existen por
// plano (idw/pdf/modelo/decisions/vector) y cuáles faltan. Escribe bundles-pke.json.
if (args.Contains("--pke-bundles"))
{
    var pkeFolder = OptionValue("--pke-bundles");
    if (pkeFolder == null || !Directory.Exists(pkeFolder))
    {
        Console.WriteLine("Uso: --pke-bundles <carpeta 227_idw> [--modelos <raíz>]");
        Environment.ExitCode = 2;
        return;
    }
    var pkeModelos = OptionValue("--modelos");
    var modelosPorNombre = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    if (pkeModelos != null && Directory.Exists(pkeModelos))
        foreach (var mf in Directory.EnumerateFiles(pkeModelos, "*.i*", SearchOption.AllDirectories))
            if (Path.GetExtension(mf).ToLowerInvariant() is ".ipt" or ".iam")
                modelosPorNombre.TryAdd(Path.GetFileNameWithoutExtension(mf), mf);

    var bundles = new List<InventorDrawingAutomation.Core.Pke.CaseBundle>();
    foreach (var idw in Directory.GetFiles(pkeFolder, "*.idw", SearchOption.AllDirectories))
    {
        var planoId = Path.GetFileNameWithoutExtension(idw);
        var rel = Path.GetRelativePath(pkeFolder, idw);
        var familia = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
        if (familia.EndsWith(".idw", StringComparison.OrdinalIgnoreCase)) familia = "(raíz)";
        string? Existing(string path) => File.Exists(path) ? path : null;
        bundles.Add(new InventorDrawingAutomation.Core.Pke.CaseBundle(
            planoId, familia,
            IdwPath: idw,
            PdfPath: Existing(Path.ChangeExtension(idw, ".pdf")),
            ModelPath: modelosPorNombre.TryGetValue(planoId, out var m) ? m : null,
            DecisionsJsonPath: Existing(idw + ".decisions.json"),
            VectorCsvPath: Existing(idw + ".features.csv")));
    }
    var listos = bundles.Count(b => b.DataReady);
    var conPdf = bundles.Count(b => b.PdfPath != null);
    Console.WriteLine($"Bundles PKE: {bundles.Count} plano(s) — {listos} listos en modo SOLO-DATOS, " +
        $"{conPdf} con PDF (el resto exige exportar los .idw — sesión COM aparte).");
    var pkeJsonOpts = new System.Text.Json.JsonSerializerOptions
    { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
    File.WriteAllText(Path.Combine(pkeFolder, "bundles-pke.json"),
        System.Text.Json.JsonSerializer.Serialize(bundles, pkeJsonOpts));
    Console.WriteLine($"Inventario → {Path.Combine(pkeFolder, "bundles-pke.json")}");
    return;
}

// ── Modo --pke-contexto: PKE v2/C1 — inventario de CONTEXTOS por plano (NO abre Inventor) ──
// ContextBuilder (92ª): el bundle + el estado del MOTOR (knobs de la familia, decisions,
// artefactos QA/grammar/semántica/ficha/plan documental por convención de vecindad) para que
// el analista nunca deduzca lo que el sistema ya sabe. Escribe contextos-pke.json.
if (args.Contains("--pke-contexto"))
{
    var ctxFolder = OptionValue("--pke-contexto");
    if (ctxFolder == null || !Directory.Exists(ctxFolder))
    {
        Console.WriteLine("Uso: --pke-contexto <carpeta 227_idw> [--modelos <raíz>] [--knobs <calibracion-perfiles.csv>]");
        Environment.ExitCode = 2;
        return;
    }
    var ctxModelos = OptionValue("--modelos");
    var ctxModelosPorNombre = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    if (ctxModelos != null && Directory.Exists(ctxModelos))
        foreach (var mf in Directory.EnumerateFiles(ctxModelos, "*.i*", SearchOption.AllDirectories))
            if (Path.GetExtension(mf).ToLowerInvariant() is ".ipt" or ".iam")
                ctxModelosPorNombre.TryAdd(Path.GetFileNameWithoutExtension(mf), mf);
    var knobsCsvPath = OptionValue("--knobs");
    var knobsCsv = knobsCsvPath != null && File.Exists(knobsCsvPath) ? File.ReadAllText(knobsCsvPath) : null;

    // PKE-P3 (92ª-nonies): los knobs NO se buscan por la familia de PLANO (el proyecto:
    // «Estructuras», «Tolvas»…) sino por la de CALIBRACIÓN (la geometría: Placa, Eje, Chapa…).
    // Son ejes distintos — la carpeta «Estructuras» tiene 54 planos de PIEZA — y por eso el
    // inventario daba 0 delta-ready. Aquí se resuelve lo que tiene señal y se cuenta lo que falta.
    var perfilesDisponibles = knobsCsv == null
        ? Array.Empty<string>()
        : knobsCsv.Split('\n').Skip(1)
            .Select(l => l.Split(';')[0].Trim())
            .Where(f => f.Length > 0).ToArray();
    var senalQueFalta = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    var familiasResueltas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

    var contextos = new List<InventorDrawingAutomation.Core.Pke.CaseContext>();
    foreach (var idw in Directory.GetFiles(ctxFolder, "*.idw", SearchOption.AllDirectories))
    {
        var planoId = Path.GetFileNameWithoutExtension(idw);
        var rel = Path.GetRelativePath(ctxFolder, idw);
        var familia = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
        if (familia.EndsWith(".idw", StringComparison.OrdinalIgnoreCase)) familia = "(raíz)";
        string? Existing(string path) => File.Exists(path) ? path : null;
        var bundle = new InventorDrawingAutomation.Core.Pke.CaseBundle(
            planoId, familia,
            IdwPath: idw,
            PdfPath: Existing(Path.ChangeExtension(idw, ".pdf")),
            ModelPath: ctxModelosPorNombre.TryGetValue(planoId, out var m) ? m : null,
            DecisionsJsonPath: Existing(idw + ".decisions.json"),
            VectorCsvPath: Existing(idw + ".features.csv"));

        // P3: familia de CALIBRACIÓN desde el modelo emparejado (no desde la carpeta).
        var veredictoFamilia = InventorDrawingAutomation.Core.Calibration.CalibrationFamilyResolver
            .FromDrawing(bundle.ModelPath != null ? Path.GetExtension(bundle.ModelPath) : null);
        string? familiaCalibracion = null;
        if (veredictoFamilia.Family is { } fam &&
            InventorDrawingAutomation.Core.Calibration.CalibrationFamilyResolver.HasProfile(fam, perfilesDisponibles))
        {
            familiaCalibracion = fam.ToString();
            familiasResueltas[familiaCalibracion] = familiasResueltas.GetValueOrDefault(familiaCalibracion) + 1;
        }
        else if (veredictoFamilia.MissingSignal is string falta)
            senalQueFalta[falta] = senalQueFalta.GetValueOrDefault(falta) + 1;

        contextos.Add(new InventorDrawingAutomation.Core.Pke.CaseContext(
            bundle,
            GrammarJsonPath: Existing(idw + ".grammar.json"),
            SemanticJsonPath: Existing(idw + ".semantica.json"),
            QaReportPath: Existing(idw + ".qa.json"),
            FichaFabricacionPath: Existing(idw + ".ficha-fabricacion.json"),
            PlanDocumentalPath: Existing(idw + ".plan-documental.json"),
            GeneratedDrawingPath: null, // exige mapear plano humano → corrida generada (v2 gated)
            KnobsProfile: knobsCsv != null && familiaCalibracion != null
                ? InventorDrawingAutomation.Core.Pke.ContextBuilder.ParseKnobs(knobsCsv, familiaCalibracion)
                : null,
            MetricsSource: Existing(idw + ".features.csv") != null ? "vector" : null));
    }
    var ctxListos = contextos.Count(c => c.DataReady);
    var deltaListos = contextos.Count(c => c.DeltaReady);
    var huecos = contextos.SelectMany(c => c.MissingPieces())
        .GroupBy(h => h).OrderByDescending(g => g.Count())
        .Select(g => $"{g.Key}={g.Count()}").ToList();
    Console.WriteLine($"Contextos PKE v2: {contextos.Count} plano(s) — {ctxListos} listos solo-datos, " +
        $"{deltaListos} listos para el grupo K (delta sistema-vs-humano).");
    Console.WriteLine($"  Huecos inventariados: {string.Join(", ", huecos)}");
    Console.WriteLine("  Familia de CALIBRACIÓN (PKE-P3 — la del PERFIL, no la carpeta del proyecto): " +
        (familiasResueltas.Count > 0
            ? string.Join(", ", familiasResueltas.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key}={kv.Value}"))
            : "ninguna resuelta"));
    foreach (var falta in senalQueFalta.OrderByDescending(kv => kv.Value))
        Console.WriteLine($"    falta en {falta.Value} plano(s): {falta.Key}");
    Console.WriteLine("    (perfiles calibrados disponibles: " +
        (perfilesDisponibles.Length > 0 ? string.Join("/", perfilesDisponibles) : "ninguno — pasa --knobs") + ")");
    var ctxJsonOpts = new System.Text.Json.JsonSerializerOptions
    { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
    File.WriteAllText(Path.Combine(ctxFolder, "contextos-pke.json"),
        System.Text.Json.JsonSerializer.Serialize(contextos, ctxJsonOpts));
    Console.WriteLine($"Inventario → {Path.Combine(ctxFolder, "contextos-pke.json")}");
    return;
}

// ── Modo --pke-digest: PKE K3 — DIGESTS compactos por plano para el analista (NO abre Inventor) ──
// La optimización de TOKENS del plan (91ª-ter): cada plano se condensa en UNA línea JSONL
// (~100-200 tokens) con lo interpretable — familia, TIPO (partición F25), fingerprint, firma,
// cotas (tipo:valor:tags:crítica:grupo) y datums — en vez de los 5-10k tokens del JSON crudo.
// El analista (Claude) lee el fichero POR LOTES y emite hechos; --pke-minar los procesa.
if (args.Contains("--pke-digest"))
{
    var digFolder = OptionValue("--pke-digest");
    if (digFolder == null || !Directory.Exists(digFolder))
    {
        Console.WriteLine("Uso: --pke-digest <carpeta con *.decisions.json> [--modelos <raíz>]");
        Environment.ExitCode = 2;
        return;
    }
    var digJsonOpts = new System.Text.Json.JsonSerializerOptions
    { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
    var digModelExt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    if (OptionValue("--modelos") is string digModelosRoot && Directory.Exists(digModelosRoot))
        foreach (var mf in Directory.EnumerateFiles(digModelosRoot, "*.i*", SearchOption.AllDirectories))
        {
            var ext = Path.GetExtension(mf).ToLowerInvariant();
            if (ext is ".ipt" or ".iam") digModelExt.TryAdd(Path.GetFileNameWithoutExtension(mf), ext);
        }

    var lines = new List<string>();
    var firmasDigest = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // D7c
    var copiasDigest = 0;
    foreach (var f in Directory.GetFiles(digFolder, "*.decisions.json", SearchOption.AllDirectories)
                 .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
    {
        try
        {
            var set = System.Text.Json.JsonSerializer
                .Deserialize<InventorDrawingAutomation.Core.Drafting.DraftingDecisionSet>(File.ReadAllText(f), digJsonOpts);
            if (set == null) continue;
            var rel = Path.GetRelativePath(digFolder, f);
            var fam = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
            if (fam.EndsWith(".decisions.json", StringComparison.OrdinalIgnoreCase)) fam = "(raíz)";
            var planName = Path.GetFileName(f);
            foreach (var suffix in new[] { ".idw.decisions.json", ".decisions.json" })
                if (planName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                { planName = planName[..^suffix.Length]; break; }
            // D7c: el analista no debe gastar tokens —ni soporte— en el mismo plano copiado en
            // otra carpeta. 51 de los 227 lo eran. Los homónimos DISTINTOS siguen entrando.
            if (!firmasDigest.Add(InventorDrawingAutomation.Core.Pke.CorpusIdentity.ContentSignature(
                    planName, set.Document, set.Signature.TotalDimensions)))
            { copiasDigest++; continue; }

            var ext2 = set.ModelExtension ?? (digModelExt.TryGetValue(planName, out var e2) ? e2 : null);
            var tipo = ext2 switch { ".ipt" => "fabricacion", ".iam" => "conjunto-montaje", _ => "sin-modelo" };
            // D6 (92ª-ter): el NIVEL fino — fabricación · conjunto · montaje (el `tipo` de arriba
            // se conserva para no invalidar los 541 hechos ya minados con la partición F25).
            var nivelV = InventorDrawingAutomation.Core.Pke.PlanoLevelClassifier.Classify(
                planName, ext2, set.Signature.TotalDimensions, set.Document);

            var doc = set.Document;
            var sig = set.Signature;
            // Cotas compactas: K=kind(L/R/D/A), v=valor redondeado, marcas: C=crítica, gN=grupo,
            // t=tolerancia, r=rosca. Tope 40 (los planos gigantes se resumen con "+N más").
            var dims = set.Decisions.Take(40).Select(d =>
            {
                var k = d.Geometry switch
                {
                    InventorDrawingAutomation.Core.Snapshot.DimensionKind.Linear => "L",
                    InventorDrawingAutomation.Core.Snapshot.DimensionKind.Radius => "R",
                    InventorDrawingAutomation.Core.Snapshot.DimensionKind.Diameter => "D",
                    InventorDrawingAutomation.Core.Snapshot.DimensionKind.Angular => "A",
                    _ => "O",
                };
                var marks = (d.Importance == InventorDrawingAutomation.Core.Drafting.DecisionImportance.Critical ? "C" : "") +
                            (d.GroupId != null ? $"g{d.GroupId}" : "") +
                            (d.Tags.Contains("tolerancia") ? "t" : "") + (d.Tags.Contains("rosca") ? "r" : "");
                return $"{k}{Math.Round(d.Value, 1)}{(marks.Length > 0 ? ":" + marks : "")}";
            }).ToList();
            if (set.Decisions.Count > 40) dims.Add($"+{set.Decisions.Count - 40}mas");
            var datums = set.Decisions.Where(d => !string.IsNullOrEmpty(d.ReferenceGeometry))
                .GroupBy(d => d.ReferenceGeometry!).OrderByDescending(g => g.Count())
                .ToDictionary(g => g.Key, g => g.Count());

            var digest = new
            {
                id = planName, fam, tipo,
                nivel = nivelV.Level, nivelSenal = nivelV.Signal,
                v = doc == null ? null : new[] { doc.ViewCount, doc.OrthoCount, doc.DetailCount, doc.IsoCount, doc.SectionCount },
                tab = doc == null || doc.TableCount == 0 ? null : new
                {
                    n = doc.TableCount,
                    donde = doc.TableSignatures,
                    cols = doc.TableColumns,
                    pisa = doc.TablesOverlapViews,
                },
                // D7b: los globos van al digest (null = el lector no los trajo, jamás 0 fingido).
                glo = doc?.BalloonCount,
                esc = doc?.ScaleModal, main = doc == null ? (double?)null : Math.Round(doc.MainViewAreaPct),
                n = sig.TotalDimensions,
                pct = new { lin = Math.Round(sig.LinearPct), cad = Math.Round(sig.ChainedLinearPct), rep = Math.Round(sig.RepeatedValuePct) },
                bas = sig.BaselineGroupCount,
                det = Math.Round(sig.DetailDimensionPct),
                tol = sig.ToleratedPct is double t ? Math.Round(t) : (double?)null,
                dims, datums,
            };
            lines.Add(System.Text.Json.JsonSerializer.Serialize(digest));
        }
        catch (Exception ex) { Console.WriteLine($"Aviso: '{f}': {ex.Message}"); }
    }
    var digOut = Path.Combine(digFolder, "digests-pke.jsonl");
    File.WriteAllLines(digOut, lines);
    Console.WriteLine($"Digests PKE: {lines.Count} plano(s) → {digOut} (1 línea JSONL por plano; " +
        "analizar por lotes con --pke-minar al final)." +
        (copiasDigest > 0 ? $" {copiasDigest} copia(s) EXACTA(s) fuera (D7c)." : ""));
    return;
}

// ── Modo --pke-minar: minería de HECHOS del analista LLM (NO abre Inventor) ──
// Entrada: hechos-llm.json (lista de LlmFact). DOS salvaguardas, en este orden:
//   1) el contrato del tipo (¿trae evidencia y confianza?) — FactMiner.Rejected;
//   2) v4/E3: el KnowledgeValidator comprueba que la evidencia sea CIERTA contra el digest
//      del plano (geometría · semántica · normativa · coherencia) y SOLO los aceptados minan.
// El minero vive ya en Core/DecisionMining (v4/E2 — la frontera: el PKE no mina).
if (args.Contains("--pke-minar"))
{
    var hechosPath = OptionValue("--pke-minar");
    if (hechosPath == null || !File.Exists(hechosPath))
    {
        Console.WriteLine("Uso: --pke-minar <hechos-llm.json> [--digests <digests-pke.jsonl>]");
        Environment.ExitCode = 2;
        return;
    }
    var pkeJsonOpts2 = InventorDrawingAutomation.Core.Pke.PkeJson.Options();
    var hechos = System.Text.Json.JsonSerializer
        .Deserialize<List<InventorDrawingAutomation.Core.Pke.LlmFact>>(File.ReadAllText(hechosPath), pkeJsonOpts2)
        ?? new List<InventorDrawingAutomation.Core.Pke.LlmFact>();

    var rechazados = InventorDrawingAutomation.Core.DecisionMining.FactMiner.Rejected(hechos);
    Console.WriteLine($"Hechos: {hechos.Count} — válidos {hechos.Count - rechazados.Count}, " +
        $"RECHAZADOS {rechazados.Count} (sin confianza/evidencia — salvaguarda del plan).");
    foreach (var r in rechazados.Take(5))
        Console.WriteLine($"  rechazado: {r.PlanoId}/{r.QuestionId} — evidencia {r.Evidence.Count}, confianza {r.Confidence}");

    // v4/E3 — VALIDACIÓN MATERIAL contra el digest. Se busca junto al fichero de hechos y en
    // su carpeta padre (el canon: hechos en 227_idw\pke\, digest en 227_idw\).
    var hechosDir = Path.GetDirectoryName(Path.GetFullPath(hechosPath))!;
    var digestsPath = OptionValue("--digests") is string dp && dp.Length > 0 ? dp
        : new[] { Path.Combine(hechosDir, "digests-pke.jsonl"),
                  Path.Combine(Directory.GetParent(hechosDir)?.FullName ?? hechosDir, "digests-pke.jsonl") }
            .FirstOrDefault(File.Exists);
    var digests = PkeDigestReader.Read(digestsPath);
    if (digests.Count == 0)
        Console.WriteLine("Validación de hechos: SIN digests (no evaluable) — se mina todo lo válido. " +
                          "Pasa --digests <digests-pke.jsonl> para activar la comprobación material.");
    else
        Console.WriteLine($"Digests cargados para validar: {digests.Count} plano(s) de {digestsPath}");

    var validaciones = InventorDrawingAutomation.Core.Knowledge.KnowledgeValidator.ValidateFacts(hechos, digests);
    Console.WriteLine(InventorDrawingAutomation.Core.Knowledge.KnowledgeValidator.ToFactText(validaciones));
    var aceptados = InventorDrawingAutomation.Core.Knowledge.KnowledgeValidator.Accepted(hechos, validaciones);
    var salidaVal = Path.Combine(hechosDir, "validacion-hechos-pke.json");
    File.WriteAllText(salidaVal, System.Text.Json.JsonSerializer.Serialize(validaciones, pkeJsonOpts2));
    Console.WriteLine($"Validación → {salidaVal} (solo los ACEPTADOS entran a minar)");

    // v4/E5 — SALUD del corpus: ¿se entiende o solo se clasifica? La línea base honesta.
    Console.WriteLine(InventorDrawingAutomation.Core.DecisionMining.FactMiner.Health(hechos).Summary());

    // MINEROS-ESTRATO (93ª-septies): tercer ámbito. El estrato de cada hecho sale del DIGEST de su
    // plano (familia, nivel, nº de cotas) + la ficha del modelo. Sin digest para ese plano el hecho
    // no entra al ámbito de estrato — no se le inventa uno.
    InventorDrawingAutomation.Core.Calibration.ModelCardIndex? fichasPke = null;
    var fichasPkePath = OptionValue("--fichas") ?? Path.Combine(projectRoot, "fichas-modelo.json");
    if (File.Exists(fichasPkePath))
        try
        {
            var cardsPke = System.Text.Json.JsonSerializer
                .Deserialize<List<InventorDrawingAutomation.Core.Calibration.ModelCard>>(File.ReadAllText(fichasPkePath));
            if (cardsPke is { Count: > 0 })
                fichasPke = new InventorDrawingAutomation.Core.Calibration.ModelCardIndex(cardsPke);
        }
        catch (Exception ex) { Console.WriteLine($"Aviso: fichas ilegibles ({ex.Message})."); }

    string? EstratoDelHecho(InventorDrawingAutomation.Core.Pke.LlmFact f)
    {
        if (!digests.TryGetValue(f.PlanoId, out var lista) || lista.Count == 0) return null;
        var d = lista[0];
        if (string.IsNullOrEmpty(d.Family) || string.IsNullOrEmpty(d.Level)) return null;
        return InventorDrawingAutomation.Core.DecisionMining.CorpusStratumBuilder.Build(
            d.Family!, d.Level!, fichasPke?.Find(f.PlanoId), numeroCotas: d.DimensionCount).Key;
    }

    var patrones = InventorDrawingAutomation.Core.DecisionMining.FactMiner.Mine(
        aceptados, stratumOf: EstratoDelHecho);
    var finosPke = patrones.Count(p => p.EsFino);
    Console.WriteLine($"  (de ellos, {finosPke} en ámbito de ESTRATO — soporte duro 20: un 0 aquí es " +
                      "resultado, no fallo: los hechos reparten poco por estrato)");
    Console.WriteLine($"Patrones promovibles (soporte ≥{InventorDrawingAutomation.Core.DecisionMining.FactMiner.MinSupport}, " +
        $"consistencia ≥{InventorDrawingAutomation.Core.DecisionMining.FactMiner.MinConsistencyPct:0}%): {patrones.Count}");
    foreach (var p in patrones) Console.WriteLine("  " + p.Summary());
    if (patrones.Count == 0)
        Console.WriteLine("  (ninguno — correcto mientras el volumen de análisis no alcance decenas por familia/pregunta)");
    var salida = Path.Combine(hechosDir, "patrones-pke.json");
    File.WriteAllText(salida, System.Text.Json.JsonSerializer.Serialize(patrones, pkeJsonOpts2));
    Console.WriteLine($"Patrones → {salida} (promoción a política = protocolo F15, con medida)");

    // 92ª — las DISTRIBUCIONES informativas: que el «0 promovibles» no esconda al candidato
    // a 2 casos del listón. Solo informan; la promoción sigue siendo Mine + F15.
    var distribuciones = InventorDrawingAutomation.Core.DecisionMining.FactMiner.Distributions(aceptados);
    var cerca = distribuciones.Where(d => d.NearMiss)
        .OrderByDescending(d => d.TopPct).ThenByDescending(d => d.Support).ToList();
    if (cerca.Count > 0)
    {
        Console.WriteLine($"Candidatos CERCA del umbral (≥60% con soporte ≥10, informativo): {cerca.Count}");
        foreach (var d in cerca.Take(8)) Console.WriteLine("  " + d.Summary());
    }
    var salidaDist = Path.Combine(hechosDir, "candidatos-pke.json");
    File.WriteAllText(salidaDist, System.Text.Json.JsonSerializer.Serialize(distribuciones, pkeJsonOpts2));
    Console.WriteLine($"Distribuciones → {salidaDist}");
    var especulativos = InventorDrawingAutomation.Core.DecisionMining.FactMiner.Speculative(hechos);
    if (especulativos.Count > 0)
        Console.WriteLine($"Hechos ESPECULATIVOS almacenados (NO minables, v4/E1): {especulativos.Count}");
    return;
}

// ── Modo --pke-vistas: PKE v3/D6+D7 — RECETAS de VISTAS y TABLAS por familia × NIVEL ──
// Los tres niveles (fabricación · conjunto · montaje) se clasifican con las señales que hay
// (nombre _Despiece/_Acotado, extensión del modelo, cotas en un .iam) y por cada (familia,
// nivel) se mina la receta REPLICABLE: qué vistas (o+i+s+d, escala, ocupación) y qué tablas
// (tipo@zona, columnas). NO abre Inventor: lee los *.decisions.json del delineante.
if (args.Contains("--pke-vistas"))
{
    var vistasFolder = OptionValue("--pke-vistas");
    if (vistasFolder == null || !Directory.Exists(vistasFolder))
    {
        Console.WriteLine("Uso: --pke-vistas <carpeta con *.decisions.json> [--modelos <raíz>]");
        Environment.ExitCode = 2;
        return;
    }
    var vJsonOpts = new System.Text.Json.JsonSerializerOptions
    { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
    var vModelExt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    if (OptionValue("--modelos") is string vModelosRoot && Directory.Exists(vModelosRoot))
        foreach (var mf in Directory.EnumerateFiles(vModelosRoot, "*.i*", SearchOption.AllDirectories))
        {
            var ext = Path.GetExtension(mf).ToLowerInvariant();
            if (ext is ".ipt" or ".iam") vModelExt.TryAdd(Path.GetFileNameWithoutExtension(mf), ext);
        }

    var recetasVistas = new List<InventorDrawingAutomation.Core.Pke.ViewRecipe>();

    // CRIT-E: fichas del modelo (P3b) para resolver el eje «tipo de pieza» del estrato. Sin
    // fichero, null → las recetas se minan al alcance histórico (familia × nivel).
    InventorDrawingAutomation.Core.Calibration.ModelCardIndex? fichasVistas = null;
    var fichasVistasPath = OptionValue("--fichas") ?? Path.Combine(projectRoot, "fichas-modelo.json");
    if (File.Exists(fichasVistasPath))
    {
        try
        {
            var cardsV = System.Text.Json.JsonSerializer
                .Deserialize<List<InventorDrawingAutomation.Core.Calibration.ModelCard>>(
                    File.ReadAllText(fichasVistasPath));
            if (cardsV is { Count: > 0 })
            {
                fichasVistas = new InventorDrawingAutomation.Core.Calibration.ModelCardIndex(cardsV);
                Console.WriteLine($"Fichas de modelo para el estrato: {fichasVistas.Count}.");
            }
        }
        catch (Exception exFV) { Console.WriteLine($"Aviso: fichas ilegibles ({exFV.Message}) — eje tipo-pieza ciego."); }
    }
    var recetasTablas = new List<InventorDrawingAutomation.Core.Pke.TableRecipe>();
    var porNivel = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    var porSenal = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    var firmasVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // D7c
    var copiasVistas = 0;

    foreach (var f in Directory.GetFiles(vistasFolder, "*.decisions.json", SearchOption.AllDirectories)
                 .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
    {
        try
        {
            var set = System.Text.Json.JsonSerializer
                .Deserialize<InventorDrawingAutomation.Core.Drafting.DraftingDecisionSet>(File.ReadAllText(f), vJsonOpts);
            if (set == null) continue;
            var rel = Path.GetRelativePath(vistasFolder, f);
            var fam = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
            if (fam.EndsWith(".decisions.json", StringComparison.OrdinalIgnoreCase)) fam = "(raíz)";
            var planName = Path.GetFileName(f);
            foreach (var suffix in new[] { ".idw.decisions.json", ".decisions.json" })
                if (planName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                { planName = planName[..^suffix.Length]; break; }

            // D7c: una COPIA EXACTA del mismo plano en otra carpeta no es un caso nuevo — el
            // listón de la casa cuenta planos distintos, no ficheros (el nivel «montaje» parecía
            // tener 3 y era UNO contado tres veces). Los homónimos DISTINTOS sí se conservan.
            if (!firmasVistas.Add(InventorDrawingAutomation.Core.Pke.CorpusIdentity.ContentSignature(
                    planName, set.Document, set.Signature.TotalDimensions)))
            { copiasVistas++; continue; }

            var ext2 = set.ModelExtension ?? (vModelExt.TryGetValue(planName, out var e3) ? e3 : null);
            var veredicto = InventorDrawingAutomation.Core.Pke.PlanoLevelClassifier.Classify(
                planName, ext2, set.Signature.TotalDimensions, set.Document);
            porNivel[veredicto.Level] = porNivel.GetValueOrDefault(veredicto.Level) + 1;
            porSenal[veredicto.Signal] = porSenal.GetValueOrDefault(veredicto.Signal) + 1;

            // CRIT-E (93ª-sexies): la receta se mina CON el estrato de la pieza (tipo × complejidad).
            // La ficha del modelo (P3b) resuelve el tipo; sin ella ese eje va ciego y la receta
            // se mina al alcance histórico — degradación normal, no fallo.
            if (InventorDrawingAutomation.Core.Pke.ViewRecipe.From(
                    planName, fam, veredicto.Level, set, fichasVistas?.Find(planName)) is { } receta)
                recetasVistas.Add(receta);

            // Tablas: desde la firma de documento (las señales D7 viajan en el decisions.json
            // desde la 92ª-ter; los JSON antiguos traen 0 y se ven como «sin-tablas»).
            var firmas = set.Document?.TableSignatures ?? new List<string>();
            var placements = firmas.Select(s =>
            {
                var partes = s.Split('@');
                var kind = Enum.TryParse<InventorDrawingAutomation.Core.Snapshot.TableKind>(
                    partes[0], ignoreCase: true, out var k)
                    ? k : InventorDrawingAutomation.Core.Snapshot.TableKind.Custom;
                return new InventorDrawingAutomation.Core.Pke.TablePlacement(
                    kind, partes.Length > 1 ? partes[1] : InventorDrawingAutomation.Core.Pke.TableZone.SinBorde,
                    set.Document?.TablesOverlapViews ?? false, false, 0);
            }).ToList();
            recetasTablas.Add(new InventorDrawingAutomation.Core.Pke.TableRecipe(
                planName, fam, veredicto.Level, placements,
                set.Document?.TableColumns ?? new List<string>()));
        }
        catch (Exception ex) { Console.WriteLine($"Aviso: '{f}': {ex.Message}"); }
    }

    Console.WriteLine($"Planos leídos: {recetasVistas.Count} con firma de documento." +
        (copiasVistas > 0 ? $" ({copiasVistas} copia(s) EXACTA(s) descartada(s) — D7c: el soporte " +
            "cuenta planos distintos, no ficheros; los homónimos con contenido distinto se conservan)" : ""));
    Console.WriteLine("Reparto por NIVEL (D6): " +
        string.Join(", ", porNivel.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key}={kv.Value}")));
    Console.WriteLine("  señales usadas: " +
        string.Join(", ", porSenal.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key}={kv.Value}")));

    var patronesVista = InventorDrawingAutomation.Core.Pke.ViewRecipeMiner.Mine(recetasVistas);
    Console.WriteLine($"\nRECETAS DE VISTAS por familia × nivel (soporte ≥{InventorDrawingAutomation.Core.Pke.ViewRecipeMiner.MinSupport}): {patronesVista.Count}");
    foreach (var p in patronesVista) Console.WriteLine("  " + p.Prescription);

    var patronesTabla = InventorDrawingAutomation.Core.Pke.TableRecipeMiner.Mine(recetasTablas);
    Console.WriteLine($"\nRECETAS DE TABLAS por familia × nivel: {patronesTabla.Count}");
    foreach (var p in patronesTabla) Console.WriteLine("  " + p.Prescription);
    if (patronesTabla.All(p => p.PctConTabla == 0))
        Console.WriteLine("  (sin señal de tablas: los decisions.json son anteriores a D7 — " +
            "re-extraer con --decisiones para capturarlas)");

    var salidaVistas = Path.Combine(vistasFolder, "recetas-vistas-pke.json");
    File.WriteAllText(salidaVistas, System.Text.Json.JsonSerializer.Serialize(
        new { vistas = patronesVista, tablas = patronesTabla, niveles = porNivel, senales = porSenal }, vJsonOpts));
    Console.WriteLine($"\nRecetas → {salidaVistas}");
    return;
}

// ── Modo --pke-grafo: PKE v3/D5 — KNOWLEDGE GRAPH del criterio (NO abre Inventor) ──
// hechos-llm.json → grafo de nodos (plano/familia/decision/motivo/objetivo/evidencia) y
// relaciones tipadas (pertenece-a/tiene-estrategia/usa-referencia/porque/objetivo/…).
// Las reglas emergen de caminos repetidos; la promoción sigue siendo minería + F15.
if (args.Contains("--pke-grafo"))
{
    var grafoHechosPath = OptionValue("--pke-grafo");
    if (grafoHechosPath == null || !File.Exists(grafoHechosPath))
    {
        Console.WriteLine("Uso: --pke-grafo <hechos-llm.json>");
        Environment.ExitCode = 2;
        return;
    }
    // ⏸ v4/E4: el grafo queda APARCADO (no alimenta decisiones, no se amplía) — el verbo se
    // conserva porque el código está construido y testeado, pero no es un activo del sistema.
    var grafoJsonOpts = InventorDrawingAutomation.Core.Pke.PkeJson.Options();
    var grafoHechos = System.Text.Json.JsonSerializer
        .Deserialize<List<InventorDrawingAutomation.Core.Pke.LlmFact>>(
            File.ReadAllText(grafoHechosPath), grafoJsonOpts)
        ?? new List<InventorDrawingAutomation.Core.Pke.LlmFact>();
    var grafo = InventorDrawingAutomation.Core.Pke.KnowledgeGraph.FromFacts(grafoHechos);
    Console.WriteLine($"Knowledge Graph: {grafo.Nodes.Count} nodo(s), {grafo.Edges.Count} arista(s) " +
        $"desde {grafoHechos.Count} hecho(s).");
    foreach (var kind in grafo.Nodes.GroupBy(n => n.Kind).OrderByDescending(g => g.Count()))
        Console.WriteLine($"  {kind.Key}: {kind.Count()}");
    Console.WriteLine("Decisiones más compartidas (caminos con porqué/objetivo si los llevan):");
    foreach (var linea in grafo.TopDecisionPaths(10)) Console.WriteLine("  " + linea);
    var salidaGrafo = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(grafoHechosPath))!, "grafo-pke.json");
    File.WriteAllText(salidaGrafo, System.Text.Json.JsonSerializer.Serialize(grafo, grafoJsonOpts));
    Console.WriteLine($"Grafo → {salidaGrafo}");
    return;
}

// ── Modo --aprender-formacion: PCTKE — reglas desde documentación de FORMACIÓN (NO abre Inventor) ──
// <carpeta> con manuales/apuntes/normas (.txt/.md/.pdf). Extrae REGLAS (no texto), consolida entre
// fuentes, marca contradicciones y escribe politicas.json del corpus (Origin=formacion; raíz intacta).
if (args.Contains("--aprender-formacion"))
{
    var raizForm = OptionValue("--aprender-formacion");
    if (raizForm == null || !Directory.Exists(raizForm))
    {
        Console.WriteLine("Uso: --aprender-formacion <carpeta con .txt/.md/.pdf> [--fuente <corpus>]");
        Environment.ExitCode = 2;
        return;
    }
    var reglas = new List<InventorDrawingAutomation.Core.DocMining.TrainingRule>();
    foreach (var f in Directory.EnumerateFiles(raizForm, "*", SearchOption.AllDirectories)
                 .Where(f => new[] { ".txt", ".md", ".pdf" }.Contains(Path.GetExtension(f).ToLowerInvariant())))
    {
        string textoForm;
        try
        {
            textoForm = Path.GetExtension(f).Equals(".pdf", StringComparison.OrdinalIgnoreCase)
                ? InventorDrawingAutomation.Infrastructure.PdfVectorReader.ReadText(f)
                : File.ReadAllText(f);
        }
        catch (Exception ex) { Console.WriteLine($"Aviso '{Path.GetFileName(f)}': {ex.Message}"); continue; }
        var nombreDoc = Path.GetFileNameWithoutExtension(f);
        var tipoDoc = InventorDrawingAutomation.Core.DocMining.TrainingDocumentClassifier.Classify(nombreDoc, textoForm);
        var extraidas = InventorDrawingAutomation.Core.DocMining.TrainingKnowledgeExtractor.Extract(nombreDoc, textoForm);
        Console.WriteLine($"- {nombreDoc} [{tipoDoc}]: {extraidas.Count} regla(s)");
        reglas.AddRange(extraidas);
    }
    var consolidadas = InventorDrawingAutomation.Core.DocMining.TrainingPatternBuilder.Consolidate(reglas);
    Console.WriteLine($"\nConocimiento de formación: {reglas.Count} regla(s) → {consolidadas.Count} consolidada(s):");
    foreach (var r in consolidadas) Console.WriteLine("  " + r.Summary());
    var fuenteForm = OptionValue("--fuente") ?? "FormacionCAD";
    var repoForm = InventorDrawingAutomation.Core.DocMining.TrainingPatternBuilder.ToPolicies(consolidadas, fuenteForm);
    if (repoForm.Policies.Count > 0)
    {
        var formJsonOpts = new System.Text.Json.JsonSerializerOptions
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        };
        File.WriteAllText(Path.Combine(raizForm, "politicas.json"),
            System.Text.Json.JsonSerializer.Serialize(repoForm, formJsonOpts));
        Console.WriteLine($"Políticas de formación (fuente {fuenteForm}) → {Path.Combine(raizForm, "politicas.json")} " +
            "(fusionar con --fusionar-politicas; la raíz NO se toca).");
    }
    return;
}

// ── Modo --descubrir-documentacion: PDME F1/F2 — crawler DSpace con pre-score (NO abre Inventor) ──
if (args.Contains("--descubrir-documentacion"))
{
    var consulta = OptionValue("--descubrir-documentacion");
    if (string.IsNullOrEmpty(consulta))
    {
        Console.WriteLine("Uso: --descubrir-documentacion \"<consulta>\" [--repositorio riunet|upcommons] [--max N]");
        Environment.ExitCode = 2;
        return;
    }
    var repoSel = (OptionValue("--repositorio") ?? "riunet").ToLowerInvariant();
    var (repoBase, repoNombre) = repoSel switch
    {
        "upcommons" => ("https://upcommons.upc.edu", "UPCommons"),
        "nasa" => ("https://ntrs.nasa.gov", "NASA-NTRS"),
        _ => ("https://riunet.upv.es", "RIUNET"),
    };
    var maxDesc = int.TryParse(OptionValue("--max"), out var mm) ? mm : 20;
    using var http = new HttpClient();
    http.DefaultRequestHeaders.UserAgent.ParseAdd("InventorDrawingAutomation-PDME/1.0");
    var url = repoSel == "nasa"
        ? $"{repoBase}/api/citations/search?q={Uri.EscapeDataString(consulta!)}&size={maxDesc}"
        : $"{repoBase}/server/api/discover/search/objects?query={Uri.EscapeDataString(consulta!)}&size={maxDesc}&dsoType=item";
    Console.WriteLine($"Consultando {repoNombre}: {url}");
    try
    {
        var json = http.GetStringAsync(url).GetAwaiter().GetResult();
        var candidatos = repoSel == "nasa"
            ? InventorDrawingAutomation.Core.DocMining.DocumentationCrawler.ParseNtrsSearch(json)
            : InventorDrawingAutomation.Core.DocMining.DocumentationCrawler.ParseDSpaceSearch(json, repoNombre, repoBase);
        if (candidatos.Count == 0) { Console.WriteLine("Sin resultados (¿API distinta o consulta vacía?)."); return; }
        var csvCand = new List<string> { "Titulo;Organizacion;Anyo;Url;PreScore;Veredicto;Razones" };
        foreach (var c in candidatos.OrderByDescending(c => c.PreScore))
        {
            Console.WriteLine($"- [{c.Verdict} {c.PreScore}] {c.Title} ({c.Year}) → {c.ItemUrl}");
            csvCand.Add($"\"{c.Title.Replace('"', '\'')}\";{c.Organization};{c.Year};{c.ItemUrl};{c.PreScore};{c.Verdict};{string.Join("|", c.Reasons)}");
        }
        var candPath = Path.Combine(projectRoot, "documentacion-candidatos.csv");
        File.WriteAllLines(candPath, csvCand);
        Console.WriteLine($"{candidatos.Count} candidato(s) ({candidatos.Count(c => c.Verdict == "Candidato")} Candidato) → {candPath}");
        Console.WriteLine("Descarga de los Candidato: --descargar-documentacion <csv> <staging> (respetar licencia de cada ítem).");
    }
    catch (Exception ex) { Console.WriteLine($"ERROR consultando {repoNombre}: {ex.Message}"); Environment.ExitCode = 2; }
    return;
}

// ── Modo --descargar-documentacion: PDME F3 — baja los PDF de los Candidato (NO abre Inventor) ──
if (args.Contains("--descargar-documentacion"))
{
    var idxDd = Array.IndexOf(args, "--descargar-documentacion");
    var csvIn = idxDd + 1 < args.Length && !args[idxDd + 1].StartsWith("--") ? args[idxDd + 1] : null;
    var staging = idxDd + 2 < args.Length && !args[idxDd + 2].StartsWith("--") ? args[idxDd + 2] : null;
    if (csvIn == null || staging == null || !File.Exists(csvIn))
    {
        Console.WriteLine("Uso: --descargar-documentacion <documentacion-candidatos.csv> <carpeta staging>");
        Environment.ExitCode = 2;
        return;
    }
    var familiaDl = OptionValue("--familia") ?? "Universidad";
    using var httpDl = new HttpClient();
    httpDl.DefaultRequestHeaders.UserAgent.ParseAdd("InventorDrawingAutomation-PDME/1.0");
    var bajados = 0;
    foreach (var line in File.ReadLines(csvIn).Skip(1))
    {
        var parts = line.Split(';');
        if (parts.Length < 6 || parts[5] != "Candidato") continue;
        var itemUrl = parts[3];
        var uuidDl = itemUrl[(itemUrl.LastIndexOf('/') + 1)..];
        var baseUrl = itemUrl[..itemUrl.IndexOf("/items/", StringComparison.Ordinal)];
        var titulo = parts[0].Trim('"');
        try
        {
            // Ruta 1 (pública, como el navegador): la página del ítem enlaza sus bitstreams
            // directamente (/bitstreams/{uuid}/download) — algunos DSpace (RIUNET) protegen la API
            // core con 401 pero sirven la descarga pública sin login.
            try
            {
                var htmlItem = httpDl.GetStringAsync(itemUrl).GetAwaiter().GetResult();
                var links = System.Text.RegularExpressions.Regex
                    .Matches(htmlItem, @"/bitstreams/([0-9a-f\-]{36})/download")
                    .Select(m => m.Groups[1].Value).Distinct().ToList();
                foreach (var bsId in links)
                {
                    var seguro0 = string.Join("_", titulo.Split(Path.GetInvalidFileNameChars()));
                    var dir0 = Path.Combine(staging, familiaDl, seguro0.Length > 60 ? seguro0[..60] : seguro0);
                    Directory.CreateDirectory(dir0);
                    var bytes0 = httpDl.GetByteArrayAsync($"{baseUrl}/bitstreams/{bsId}/download").GetAwaiter().GetResult();
                    // Firma %PDF obligatoria: algunos repositorios sirven HTML (login/embargo) con 200.
                    if (bytes0.Length < 4 || bytes0[0] != '%' || bytes0[1] != 'P' || bytes0[2] != 'D' || bytes0[3] != 'F')
                    { Console.WriteLine($"  Aviso: bitstream {bsId[..8]} no es PDF (¿embargo/login?) — omitido."); continue; }
                    var destino0 = Path.Combine(dir0, $"doc_{bsId[..8]}.pdf");
                    File.WriteAllBytes(destino0, bytes0);
                    Console.WriteLine($"↓ {titulo}: doc_{bsId[..8]}.pdf ({bytes0.Length / 1024} KB)");
                    bajados++;
                }
                if (links.Count > 0) continue;   // ítem resuelto por la vía pública
            }
            catch { /* sin enlaces públicos → intentar la API core */ }

            // Ruta 2 — DSpace 7 API: item → bundles → bitstreams del bundle ORIGINAL → /content.
            var bundlesJson = System.Text.Json.JsonDocument.Parse(
                httpDl.GetStringAsync($"{baseUrl}/server/api/core/items/{uuidDl}/bundles").GetAwaiter().GetResult());
            foreach (var b in bundlesJson.RootElement.GetProperty("_embedded").GetProperty("bundles").EnumerateArray())
            {
                if (b.GetProperty("name").GetString() != "ORIGINAL") continue;
                var bsJson = System.Text.Json.JsonDocument.Parse(httpDl.GetStringAsync(
                    $"{baseUrl}/server/api/core/bundles/{b.GetProperty("uuid").GetString()}/bitstreams").GetAwaiter().GetResult());
                foreach (var bs in bsJson.RootElement.GetProperty("_embedded").GetProperty("bitstreams").EnumerateArray())
                {
                    var nombre = bs.GetProperty("name").GetString() ?? "doc.pdf";
                    if (!nombre.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) continue;
                    var seguro = string.Join("_", titulo.Split(Path.GetInvalidFileNameChars()));
                    var dir = Path.Combine(staging, familiaDl,
                        seguro.Length > 60 ? seguro[..60] : seguro);
                    Directory.CreateDirectory(dir);
                    var bytes = httpDl.GetByteArrayAsync(
                        $"{baseUrl}/server/api/core/bitstreams/{bs.GetProperty("uuid").GetString()}/content")
                        .GetAwaiter().GetResult();
                    File.WriteAllBytes(Path.Combine(dir, nombre), bytes);
                    Console.WriteLine($"↓ {titulo}: {nombre} ({bytes.Length / 1024} KB)");
                    bajados++;
                }
            }
        }
        catch (Exception ex) { Console.WriteLine($"Aviso con '{titulo}': {ex.Message}"); }
    }
    Console.WriteLine($"{bajados} fichero(s) descargados en {staging}. Siguiente: --evaluar-documentacion {staging}");
    return;
}

// ── Modo --evaluar-documentacion: PDME — score profesional + minado documental (NO abre Inventor) ──
// Estructura esperada: <carpeta>\<Familia>\<Proyecto>\{Memoria.pdf, Planos.pdf, *.txt…}. El TEXTO
// de la memoria se lee de los .txt/.md del proyecto (volcado manual hoy; PdfVectorExtractor gated).
if (args.Contains("--evaluar-documentacion"))
{
    var raizDoc = OptionValue("--evaluar-documentacion");
    if (raizDoc == null || !Directory.Exists(raizDoc))
    {
        Console.WriteLine("Uso: --evaluar-documentacion <carpeta> [--fuente <corpus>]");
        Environment.ExitCode = 2;
        return;
    }
    var snapshots = new List<InventorDrawingAutomation.Core.DocMining.DocumentationDecisionSnapshot>();
    var lineasDoc = new List<string> { "Familia;Proyecto;Score;Veredicto;Normas;Fabricacion;Razones" };
    foreach (var famDir in Directory.GetDirectories(raizDoc).OrderBy(d => d, StringComparer.Ordinal))
    {
        var familia = Path.GetFileName(famDir);
        foreach (var projDir in Directory.GetDirectories(famDir).DefaultIfEmpty(famDir).OrderBy(d => d, StringComparer.Ordinal))
        {
            var files = Directory.GetFiles(projDir, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetFileName(f)).ToList();
            if (files.Count == 0) continue;
            var texto = string.Join("\n",
                Directory.GetFiles(projDir, "*.txt", SearchOption.AllDirectories)
                    .Concat(Directory.GetFiles(projDir, "*.md", SearchOption.AllDirectories))
                    .Select(File.ReadAllText));
            // F17 (87ª-septdecies): los PDF se leen de verdad (PdfPig vía Infrastructure) — el
            // texto de TODOS los PDF alimenta la memoria; los que parezcan planos, además, el
            // análisis vectorial (vistas/escalas/secciones/cajetín).
            InventorDrawingAutomation.Core.DocMining.PdfDrawingInfo? planoInfo = null;
            foreach (var pdf in Directory.GetFiles(projDir, "*.pdf", SearchOption.AllDirectories))
            {
                try
                {
                    texto += "\n" + InventorDrawingAutomation.Infrastructure.PdfVectorReader.ReadText(pdf);
                    // TODO PDF se analiza vectorialmente (los TFG traen memoria+planos en UN pdf);
                    // se conserva el análisis con MÁS señal de plano.
                    var analisis = InventorDrawingAutomation.Core.DocMining.PdfDrawingAnalyzer.Analyze(
                        InventorDrawingAutomation.Infrastructure.PdfVectorReader.Read(pdf));
                    int Señal(InventorDrawingAutomation.Core.DocMining.PdfDrawingInfo d) =>
                        d.ViewClusterCount + (d.HasTitleBlock ? 5 : 0) + d.Scales.Count;
                    if (planoInfo == null || Señal(analisis) > Señal(planoInfo)) planoInfo = analisis;
                }
                catch (Exception ex) { Console.WriteLine($"  Aviso PDF '{Path.GetFileName(pdf)}': {ex.Message}"); }
            }
            var info = new InventorDrawingAutomation.Core.DocMining.DocumentationProjectInfo(
                Path.GetFileName(projDir), Path.GetFileName(raizDoc), familia, files);
            var memoria = InventorDrawingAutomation.Core.DocMining.MemorySemanticEngine.Analyze(texto);
            var score = InventorDrawingAutomation.Core.DocMining.ProfessionalProjectScorer.Score(
                info, memoria, planoInfo, texto.Length);
            snapshots.Add(new InventorDrawingAutomation.Core.DocMining.DocumentationDecisionSnapshot(info, memoria, score));
            Console.WriteLine($"- [{familia}] {info.Name}: {score.Summary()}" +
                (planoInfo != null ? $" · plano: {planoInfo.Summary()}" : ""));
            lineasDoc.Add($"{familia};{info.Name};{score.Score};{score.Verdict};" +
                $"{string.Join("|", memoria.Standards)};{string.Join("|", memoria.ManufacturingSignals)};" +
                $"{string.Join("|", score.Reasons)}");
        }
    }
    if (snapshots.Count == 0) { Console.WriteLine("Sin proyectos documentales."); Environment.ExitCode = 2; return; }
    File.WriteAllLines(Path.Combine(raizDoc, "documentacion-score.csv"), lineasDoc);
    Console.WriteLine($"Score → {Path.Combine(raizDoc, "documentacion-score.csv")} " +
        $"({snapshots.Count(s => s.Score.Verdict == InventorDrawingAutomation.Core.DocMining.DocumentationProjectVerdict.Aceptar)} aceptado(s)/{snapshots.Count}).");

    // Minado documental → políticas con PROCEDENCIA (JAMÁS toca la raíz: corpus documental ≠ maestro).
    var fuenteDoc = OptionValue("--fuente") ?? Path.GetFileName(raizDoc);
    var docRepo = InventorDrawingAutomation.Core.DocMining.DocumentationKnowledgeMiner.Mine(snapshots, fuenteDoc);
    if (docRepo.Policies.Count > 0)
    {
        var docJsonOpts = new System.Text.Json.JsonSerializerOptions
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        };
        File.WriteAllText(Path.Combine(raizDoc, "politicas.json"),
            System.Text.Json.JsonSerializer.Serialize(docRepo, docJsonOpts));
        Console.WriteLine(docRepo.ToText());
        Console.WriteLine($"Políticas documentales (fuente {fuenteDoc}) → {Path.Combine(raizDoc, "politicas.json")} " +
            "(fusionar con --fusionar-politicas; la raíz NO se toca).");
    }
    else Console.WriteLine("Sin políticas documentales (ningún patrón con mayoría clara entre los aceptados).");
    return;
}

// ── Modo --fusionar-politicas: KNOWLEDGE FUSION multi-fuente (NO abre Inventor) ──
// Fusiona 2+ politicas.json (cada uno con su Source): decisión ganadora por soporte, confianza
// ponderada, consenso (Alto/Medio/ÚnicaFuente/Contradicción) y diferencias entre corpus.
if (args.Contains("--fusionar-politicas"))
{
    var idxFus = Array.IndexOf(args, "--fusionar-politicas");
    var rutas = args.Skip(idxFus + 1).TakeWhile(a => !a.StartsWith("--")).ToList();
    if (rutas.Count < 2 || rutas.Any(r => !File.Exists(r)))
    {
        Console.WriteLine("Uso: --fusionar-politicas <a.json> <b.json> [más...] (2+ politicas.json existentes)");
        Environment.ExitCode = 2;
        return;
    }
    var fusJsonOpts = new System.Text.Json.JsonSerializerOptions
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };
    var repos = new List<InventorDrawingAutomation.Core.Knowledge.PolicyRepository>();
    foreach (var r in rutas)
    {
        var repo = System.Text.Json.JsonSerializer
            .Deserialize<InventorDrawingAutomation.Core.Knowledge.PolicyRepository>(
                File.ReadAllText(r), fusJsonOpts);
        if (repo == null || repo.Policies.Count == 0)
        {
            Console.WriteLine($"'{r}' vacío o ilegible.");
            Environment.ExitCode = 2;
            return;
        }
        repos.Add(repo);
        Console.WriteLine($"- {r}: {repo.Policies.Count} política(s), fuente(s) {string.Join(",", repo.Sources)}");
    }
    var fusionadas = InventorDrawingAutomation.Core.Knowledge.KnowledgeFusionEngine.Fuse(repos);
    Console.WriteLine();
    Console.WriteLine(InventorDrawingAutomation.Core.Knowledge.KnowledgeFusionEngine.ToText(fusionadas));
    if (repos.Count == 2)
    {
        var soloA = InventorDrawingAutomation.Core.Knowledge.KnowledgeFusionEngine.OnlyIn(repos[0], repos[1]);
        var soloB = InventorDrawingAutomation.Core.Knowledge.KnowledgeFusionEngine.OnlyIn(repos[1], repos[0]);
        Console.WriteLine();
        Console.WriteLine($"Solo en {rutas[0]}: {soloA.Count} antecedente(s).");
        Console.WriteLine($"Solo en {rutas[1]}: {soloB.Count} antecedente(s)." +
            (soloB.Count > 0 ? " Primeros:\n" + string.Join("\n", soloB.Take(8).Select(p => "  - " + p.Summary())) : ""));
    }
    return;
}

// ── Modo --indexar: ÍNDICE del repositorio industrial (PIPELINE F1-F3; NO abre Inventor) ──
if (args.Contains("--indexar"))
{
    var raiz = OptionValue("--indexar");
    if (raiz == null || !Directory.Exists(raiz))
    {
        Console.WriteLine("Uso: --indexar <carpeta raíz del repositorio>");
        Environment.ExitCode = 2;
        return;
    }
    var rutas = Directory.EnumerateFiles(raiz, "*", SearchOption.AllDirectories)
        .Select(f => Path.GetRelativePath(raiz, f)).ToList();
    var indice = InventorDrawingAutomation.Core.Knowledge.RepositoryIndexer.BuildIndex(raiz, rutas);
    Console.WriteLine(indice.ToText());
    var csv = Path.Combine(raiz, "indice-repositorio.csv");
    File.WriteAllLines(csv, new[] { "Proyecto;Categoria;Ficheros;Ensamblajes;Piezas;Planos;Pdfs;Calidad;Estado" }
        .Concat(indice.Projects.Select(p =>
            $"{p.Name};{p.Category};{p.FileCount};{p.AssemblyCount};{p.PartCount};{p.DrawingCount};{p.PdfCount};{p.QualityScore};{p.QualityVerdict}")));
    Console.WriteLine($"Índice → {csv}");
    return;
}

// ── Modo --explicar: INFORME DE DECISIONES del Delineante Virtual (F9; NO abre Inventor) ──
// Desde politicas.json (raíz): qué decidiría para una familia, con qué política y qué planos de
// evidencia lo respaldan (ROADMAP SEMANA 4, Explainability; PLAN v3 FASE 10/12).
if (args.Contains("--explicar"))
{
    var familia = OptionValue("--explicar");
    if (string.IsNullOrEmpty(familia))
    {
        Console.WriteLine("Uso: --explicar <familia> [--funcion <ComponentFunction>]");
        Environment.ExitCode = 2;
        return;
    }
    var polPath = Path.Combine(projectRoot, "politicas.json");
    if (!File.Exists(polPath))
    {
        Console.WriteLine($"No existe {polPath} (crearlo con --minar-decisiones <carpeta>).");
        Environment.ExitCode = 2;
        return;
    }
    var expJsonOpts = new System.Text.Json.JsonSerializerOptions
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };
    var expRepo = System.Text.Json.JsonSerializer
        .Deserialize<InventorDrawingAutomation.Core.Knowledge.PolicyRepository>(
            File.ReadAllText(polPath), expJsonOpts);
    if (expRepo == null || expRepo.Policies.Count == 0)
    {
        Console.WriteLine("politicas.json vacío o ilegible.");
        Environment.ExitCode = 2;
        return;
    }
    var funcion = InventorDrawingAutomation.Core.Rules.ComponentFunction.Unknown;
    if (OptionValue("--funcion") is string fStr && fStr.Length > 0)
        Enum.TryParse(fStr, ignoreCase: true, out funcion);

    var expEvidence = InventorDrawingAutomation.Core.Knowledge.EvidenceExtractor.FromPolicies(expRepo);
    var explicacion = InventorDrawingAutomation.Core.VirtualDrafter.DrafterExplainer
        .Explain(expRepo, expEvidence, familia, funcion);
    Console.WriteLine(explicacion.ToReport());
    return;
}

// ── Modo --comparar-decisiones: coincidencia GENERADO vs DELINEANTE (PLAN v2 Fase 8/9/§10) ──
// Empareja *.decisions.json de dos carpetas por NOMBRE de plano y mide el QA de comportamiento
// (coincidencia por eje + indicadores §10) por plano y agregado. NO abre Inventor.
if (args.Contains("--comparar-decisiones"))
{
    var idx = Array.IndexOf(args, "--comparar-decisiones");
    var generatedFolder = idx + 1 < args.Length && !args[idx + 1].StartsWith("--") ? args[idx + 1] : null;
    var manualFolder = idx + 2 < args.Length && !args[idx + 2].StartsWith("--") ? args[idx + 2] : null;
    if (generatedFolder == null || manualFolder == null ||
        !Directory.Exists(generatedFolder) || !Directory.Exists(manualFolder))
    {
        Console.WriteLine("Uso: --comparar-decisiones <carpeta generada> <carpeta manual> (ambas con *.decisions.json)");
        Environment.ExitCode = 2;
        return;
    }

    var cmpJsonOpts = new System.Text.Json.JsonSerializerOptions
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };
    // CRIT-D (93ª-septies): la FAMILIA de cada plano manual = su primera subcarpeta bajo la raíz
    // del corpus (la misma convención de --minar-decisiones/--pke-contexto). Es un eje del estrato.
    var cmpFamiliaPorPlano = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    // `esGenerado` (96ª): la resolución de colisiones «gana el de más cotas» aplica SOLO al lado
    // GENERADO, que es donde el motor produce dos planos para un mismo modelo (`_Conjunto` +
    // `_Conjunto_Acotado`). En el corpus MANUAL las colisiones son los 36 homónimos conocidos —otro
    // problema, con otra causa— y ahí se conserva el comportamiento previo: un cambio por corrida.
    Dictionary<string, InventorDrawingAutomation.Core.Drafting.DraftingDecisionSet> LoadByName(
        string folder, bool registrarFamilia = false, bool esGenerado = false)
    {
        var map = new Dictionary<string, InventorDrawingAutomation.Core.Drafting.DraftingDecisionSet>(
            StringComparer.OrdinalIgnoreCase);
        foreach (var f in Directory.GetFiles(folder, "*.decisions.json", SearchOption.AllDirectories))
        {
            try
            {
                var set = System.Text.Json.JsonSerializer
                    .Deserialize<InventorDrawingAutomation.Core.Drafting.DraftingDecisionSet>(
                        File.ReadAllText(f), cmpJsonOpts);
                if (set == null) continue;
                var name = Path.GetFileName(f);
                foreach (var suffix in new[] { ".idw.decisions.json", ".decisions.json" })
                    if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    { name = name[..^suffix.Length]; break; }
                // Normalizar: los planos GENERADOS llevan prefijo de posición ("03.03_", "01_")
                // que los manuales del delineante no tienen — quitarlo para que casen por nombre.
                name = System.Text.RegularExpressions.Regex.Replace(name, @"^\d+(\.\d+)*[_ ]+", "");
                // …y el plano de CONJUNTO generado lleva el sufijo "_Conjunto" que el manual
                // tampoco tiene (fase 5 discrepantes, 92ª: 33 vs 170 y CERO casaban por esto).
                // Solo ese sufijo del generador — jamás variantes reales (_dimensional/_soldadura).
                // …y `_Acotado` (96ª): TODOS los planos acotados del generador lo llevan y el manual
                // no. Medido en `20260730_102224`: con solo `_Conjunto` casaban **4 de 37**; con
                // `_Acotado` casan **11**. Es decir, el Behaviour se venía midiendo sobre un tercio
                // de lo medible. Orden de más largo a más corto: "X_Conjunto_Acotado" no termina en
                // "_Conjunto", así que quitarlo primero es obligatorio.
                foreach (var sufijo in new[] { "_Conjunto_Acotado", "_Conjunto", "_Acotado" })
                    if (name.EndsWith(sufijo, StringComparison.OrdinalIgnoreCase))
                    { name = name[..^sufijo.Length]; break; }

                // COLISIÓN: el conjunto genera DOS planos que caen en la misma clave — el overview
                // (`_Conjunto`, globos y lista, **0 cotas**) y el acotado (`_Conjunto_Acotado`, D9,
                // **32 cotas** en el Depósito). Antes ganaba «el último», que dejaba fuera justo el
                // que lleva las cotas: el juez comparaba las 46 cotas del humano contra un plano SIN
                // cotas, y de ahí salía el «motor 0 vs humano 46» que circulaba por la documentación.
                // Gana el que MÁS cotas tiene, y se declara: comparar acotado contra acotado es la
                // única lectura que mide algo. (Lo pleno —comparar CONJUNTOS de planos— es DELTA-5.)
                if (esGenerado && map.TryGetValue(name, out var previo))
                {
                    var nuevoGana = set.Signature.TotalDimensions > previo.Signature.TotalDimensions;
                    var gana = Math.Max(previo.Signature.TotalDimensions, set.Signature.TotalDimensions);
                    var pierde = Math.Min(previo.Signature.TotalDimensions, set.Signature.TotalDimensions);
                    if (gana != pierde)
                        Console.WriteLine($"[Emparejar] '{name}': 2 planos GENERADOS ({pierde} y {gana} cotas) " +
                                          $"— se compara el de {gana}.");
                    if (!nuevoGana) continue;
                }
                map[name] = set;

                if (registrarFamilia)
                {
                    var rel = Path.GetRelativePath(folder, f);
                    var primera = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
                    cmpFamiliaPorPlano[name] = primera.EndsWith(".idw", StringComparison.OrdinalIgnoreCase)
                        ? "(raíz)" : primera;
                }
            }
            catch (Exception ex) { Console.WriteLine($"Aviso: '{f}': {ex.Message}"); }
        }
        return map;
    }

    var generated = LoadByName(generatedFolder, esGenerado: true);
    var manual = LoadByName(manualFolder, registrarFamilia: true);

    // CRIT-D: fichas del modelo (P3b) — resuelven el eje «tipo de pieza» del estrato. Sin ellas
    // ese eje va CIEGO y el estrato lo declara; nunca se rellena por descarte.
    InventorDrawingAutomation.Core.Calibration.ModelCardIndex? cmpFichas = null;
    var cmpFichasPath = OptionValue("--fichas") ?? Path.Combine(projectRoot, "fichas-modelo.json");
    if (File.Exists(cmpFichasPath))
    {
        try
        {
            var cards = System.Text.Json.JsonSerializer
                .Deserialize<List<InventorDrawingAutomation.Core.Calibration.ModelCard>>(
                    File.ReadAllText(cmpFichasPath));
            if (cards is { Count: > 0 })
                cmpFichas = new InventorDrawingAutomation.Core.Calibration.ModelCardIndex(cards);
        }
        catch (Exception ex) { Console.WriteLine($"Aviso: fichas ilegibles ({ex.Message}) — el eje tipo-pieza quedará ciego."); }
    }

    var criterionDeltas = new List<InventorDrawingAutomation.Core.DecisionMining.CriterionDelta>();
    var reports = new List<InventorDrawingAutomation.Core.BehaviourQA.BehaviourQualityReport>();
    var docMatches = new List<double>();
    var layoutMatches = new List<double>();
    var lines = new List<string> { "Plano;GlobalPct;CumpleTodos;DocumentoPct;LayoutPct;Ejes" };
    Console.WriteLine($"Emparejando por nombre: {generated.Count} generado(s) vs {manual.Count} manual(es).");

    foreach (var name in generated.Keys.Where(manual.ContainsKey).OrderBy(n => n, StringComparer.Ordinal))
    {
        var report = InventorDrawingAutomation.Core.BehaviourQA.BehaviourQualityAnalyzer
            .Evaluate(manual[name].Signature, generated[name].Signature);
        reports.Add(report);

        // Document Similarity (PLAN_ACCION F11): solo si AMBOS sets llevan firma de documento.
        double docPct = -1;
        if (manual[name].Document is { } md && generated[name].Document is { } gd)
        {
            var dc = InventorDrawingAutomation.Core.Drafting.DocumentComparator.Compare(md, gd);
            docPct = dc.OverallPct;
            docMatches.Add(docPct);
        }

        // Layout Similarity (EVOLUCION_IDES_REMANENTE §9 / V7-I5): solo si ambos llevan ADN de layout.
        double layoutPct = -1;
        if (manual[name].Layout is { } ml && generated[name].Layout is { } gl)
        {
            layoutPct = InventorDrawingAutomation.Core.Drafting.LayoutComparator.Compare(ml, gl).OverallPct;
            layoutMatches.Add(layoutPct);
        }

        Console.WriteLine($"- {name}: {report.Summary()}" +
            (docPct >= 0 ? FormattableString.Invariant($" | documento {docPct:0}%") : "") +
            (layoutPct >= 0 ? FormattableString.Invariant($" | layout {layoutPct:0}%") : ""));
        var ejes = string.Join(" ", report.Axes.Select(a =>
            FormattableString.Invariant($"{a.Axis}={a.CoincidencePct:0}")));
        lines.Add(FormattableString.Invariant(
            $"{name};{report.OverallPct:0};{report.MeetsAll};{(docPct >= 0 ? docPct : 0):0};{(layoutPct >= 0 ? layoutPct : 0):0};{ejes}"));

        // ── CRIT-D (93ª-septies): de «qué difiere» a «qué DECISIÓN lo explica» ──────────────
        // El estrato se construye con la señal REAL de este plano: familia = carpeta del corpus,
        // nivel = clasificador de tres niveles (D6), tipo de pieza = ficha del modelo (P3b),
        // complejidad = nº de cotas del HUMANO (es la referencia, no lo que hizo el motor).
        var fichaDelta = cmpFichas?.Find(name);
        var nivelDelta = InventorDrawingAutomation.Core.Pke.PlanoLevelClassifier.Classify(
            name,
            // La extensión del modelo es la señal del nivel. Si ninguno de los dos *.decisions.json
            // la trae (los del corpus manual suelen no traerla), la FICHA DEL MODELO sí — es el
            // residuo (a) de F25 que P3b resolvió: sin esto el nivel salía `sin-senal` y ninguna
            // regla del catálogo podía aplicar.
            manual[name].ModelExtension ?? generated[name].ModelExtension ?? fichaDelta?.Extension,
            manual[name].Signature.TotalDimensions,
            manual[name].Document);

        var estratoDelta = InventorDrawingAutomation.Core.DecisionMining.CorpusStratumBuilder.Build(
            cmpFamiliaPorPlano.TryGetValue(name, out var famDelta) ? famDelta : "?",
            nivelDelta.Level,
            fichaDelta,
            numeroCotas: manual[name].Signature.TotalDimensions);

        criterionDeltas.AddRange(InventorDrawingAutomation.Core.DecisionMining.CriterionDeltaProducer
            .Produce(name, estratoDelta, generated[name], manual[name]));
    }

    if (reports.Count == 0)
    {
        Console.WriteLine("Ningún plano casó por nombre entre las dos carpetas.");
        Environment.ExitCode = 2;
        return;
    }

    var aggregate = InventorDrawingAutomation.Core.BehaviourQA.BehaviourQualityAnalyzer.Aggregate(reports);
    Console.WriteLine();
    Console.WriteLine("=== Coincidencia con el delineante (§10) ===");
    Console.WriteLine(aggregate.Summary());
    if (docMatches.Count > 0)
        Console.WriteLine(FormattableString.Invariant(
            $"Document Similarity media {docMatches.Average():0}% sobre {docMatches.Count} plano(s)."));

    // Behaviour Score consolidado (EVOLUCION_IDES_REMANENTE §9 / V7): los TRES ejes —
    // Document + Drafting + Layout (I5 HECHO: el ADN de layout viaja en *.decisions.json).
    var behaviour = new InventorDrawingAutomation.Core.BehaviourQA.BehaviourScore(
        DocumentPct: docMatches.Count > 0 ? docMatches.Average() : (double?)null,
        DraftingPct: aggregate.MeanOverallPct,
        LayoutPct: layoutMatches.Count > 0 ? layoutMatches.Average() : (double?)null);
    Console.WriteLine("=== " + behaviour.Summary() + " ===");

    // ── R1 (auditoría 94ª, hallazgo F-01): GATE DE COMPORTAMIENTO ────────────────────────────────
    // Hasta hoy el Behaviour se medía, se imprimía y NO gateaba nada: el único juez que gatea (el
    // banco) mira score, errores/warnings y violaciones normativas. Resultado medido DOS veces: un
    // cambio sube el score, aleja del delineante, y el gate lo aprueba (`EnableRecipeBudget` y E9,
    // las dos revertidas por lectura HUMANA). Esto lo cierra: NO-REGRESIÓN contra `banco-behaviour.csv`,
    // el mismo patrón con que J2 metió las violaciones normativas. Ámbito = el proyecto del plano.
    var ambitoBeh = ScopeOfRun(generatedFolder);
    var bancoBehPath = OptionValue("--banco-behaviour")
        ?? Path.Combine(projectRoot, "banco-behaviour.csv");
    if (File.Exists(bancoBehPath))
    {
        var baseBeh = InventorDrawingAutomation.Core.Quality.BehaviourBaseline
            .ParseCsv(File.ReadAllText(bancoBehPath));
        baseBeh.TryGetValue(ambitoBeh, out var lineaBase);
        var gate = InventorDrawingAutomation.Core.Quality.BehaviourBaseline
            .Compare(ambitoBeh, lineaBase, behaviour);
        Console.WriteLine();
        Console.WriteLine(gate.ToText());
        if (lineaBase == null)
            Console.WriteLine($"(sin línea base para «{ambitoBeh}» en {bancoBehPath}: no se gatea nada — añádela con la corrida de referencia)");
        // Exit 3 y no 1: el 1 ya significa otra cosa en esta casa (discrepancia del cotejo) y el 2
        // es error de uso. Un veredicto de estilo merece su propio código.
        else if (!gate.Passed && InventorDrawingAutomation.Core.Quality.BehaviourBaseline.EnforceBehaviourGate)
            Environment.ExitCode = 3;
    }
    else
    {
        Console.WriteLine($"(sin {Path.GetFileName(bancoBehPath)}: el gate de comportamiento no se evalúa — crearlo con la corrida de referencia)");
    }

    var csv = Path.Combine(generatedFolder, "decisiones-coincidencia.csv");
    File.WriteAllLines(csv, lines);
    Console.WriteLine($"Detalle por plano → {csv}");

    // ── CRIT-D: los deltas de criterio de TODA la comparación (json + informe legible) ────────
    // Se ordenan por recorrido y se agrupan los candidatos a mecanismo por su decisión: cada
    // grupo con varios planos detrás es un candidato serio a tanda propia (así nació D9).
    var deltasRank = InventorDrawingAutomation.Core.DecisionMining.CriterionDeltaRanker
        .Rank(criterionDeltas);
    var informeDeltas = InventorDrawingAutomation.Core.DecisionMining.CriterionDeltaProducer
        .Informe(deltasRank);
    Console.WriteLine();
    Console.WriteLine(informeDeltas);
    Console.WriteLine(cmpFichas == null
        ? "(sin fichas de modelo: el eje «tipo-pieza» del estrato va CIEGO, declarado)"
        : $"(fichas de modelo: {cmpFichas.Count})");

    var deltasJson = Path.Combine(generatedFolder, "criterion-deltas.json");
    File.WriteAllText(deltasJson, System.Text.Json.JsonSerializer.Serialize(deltasRank,
        new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        }));
    var deltasTxt = Path.Combine(generatedFolder, "criterion-deltas.txt");
    File.WriteAllText(deltasTxt, informeDeltas);
    Console.WriteLine($"Deltas de criterio → {deltasJson} · {deltasTxt}");
    return;
}

var resumeRequested = args.Contains("--resume");
string? resumeFolder = null;
if (resumeRequested)
{
    resumeFolder = ResolveRunFolder(OptionValue("--resume"));
    if (resumeFolder == null)
    {
        Console.WriteLine("No se encontró la carpeta de corrida para --resume.");
        return;
    }
}

var restartEvery = 0;
if (OptionValue("--restart-every") is string restartValue && restartValue.Length > 0)
{
    if (!int.TryParse(restartValue, out restartEvery) || restartEvery < 0)
    {
        Console.WriteLine($"Valor no válido para --restart-every: '{restartValue}' (se ignora).");
        restartEvery = 0;
    }
}

var applyLearnedCalibration = args.Contains("--con-calibracion");

// F1e-2 (86ª-sexies): --estrategia A|B|C fuerza esa variante del DSO como ganadora — una
// corrida por estrategia y --metricas las compara (modo EvaluateAllStrategies materializado).
if (OptionValue("--estrategia") is string estrategiaForzada && estrategiaForzada.Length > 0)
{
    DrawingCreator.ForcedStrategy = estrategiaForzada.Trim().ToUpperInvariant();
    Console.WriteLine($"[DSO] Estrategia forzada para esta corrida: Plan {DrawingCreator.ForcedStrategy}.");
}

// ── Opciones de --auto-calibrar (el .iam sigue siendo el argumento posicional) ──
var autoCalibrate = args.Contains("--auto-calibrar");
var referenceFolderOption = OptionValue("--referencia");
var calibrationEvaluations = 12;
if (OptionValue("--evaluaciones") is string evaluationsValue && evaluationsValue.Length > 0)
{
    if (!int.TryParse(evaluationsValue, out calibrationEvaluations) || calibrationEvaluations < 2)
    {
        Console.WriteLine($"Valor no válido para --evaluaciones: '{evaluationsValue}' (se usan 12).");
        calibrationEvaluations = 12;
    }
}
var calibrationAlgorithm = OptionValue("--algoritmo")?.Trim().ToLowerInvariant() switch
{
    "nm" or "nelder-mead" => OptimizationAlgorithm.NelderMead,
    _ => OptimizationAlgorithm.CoordinateDescent,
};
var calibrationPerFamily = args.Contains("--por-familia");
if (autoCalibrate && (referenceFolderOption is not { Length: > 0 } ||
                      (!Directory.Exists(referenceFolderOption) && !File.Exists(referenceFolderOption))))
{
    Console.WriteLine("--auto-calibrar requiere --referencia <carpeta con *.features.csv | calibracion-referencias.csv> " +
                      "(crearlos con --features o --referencias-crear).");
    Environment.ExitCode = 2;
    return;
}

// Carpeta de la corrida: nueva por ejecución (nada se mezcla entre ejecuciones), o la carpeta
// reanudada si se pidió --resume.
var runFolder = resumeFolder ?? Path.Combine(outputFolder, DateTime.Now.ToString("yyyyMMdd_HHmmss"));
Directory.CreateDirectory(runFolder);

// El log de la corrida viaja CON sus planos (runFolder/corrida.log) además del histórico global
// — es lo que compara tools/Comparar-Corridas.ps1 entre dos corridas.
var logger        = new LoggerService(Path.Combine(logsFolder, "app.log"), Path.Combine(runFolder, "corrida.log"));
var classifier     = new ComponentClassifier();
var excelExporter  = new ExcelExporter();

if (resumeFolder != null)
    logger.Info($"[Reanudación] Corrida reanudada sobre '{runFolder}': los planos con .idw ya generado se omiten.");
if (restartEvery > 0)
    logger.Info($"[Preventivo] Inventor se reiniciará cada {restartEvery} planos generados.");

// Calibración aprendida (--con-calibracion, Fase 7 del plan de calibración): el generador LEE
// calibracion-perfiles.csv y cada plano se genera con el mejor conjunto de SU familia. Durante
// --auto-calibrar no aplica: allí los parámetros los mueve el optimizador sobre los vigentes.
FamilyParameterResolver? learnedCalibration = null;
if (applyLearnedCalibration && autoCalibrate)
{
    logger.Info("[Calibración] --con-calibracion se ignora con --auto-calibrar: los parámetros los gobierna el optimizador.");
}
else if (applyLearnedCalibration)
{
    var profilesPath = Path.Combine(projectRoot, CalibrationProfileFile.DefaultFileName);
    var learnedProfiles = CalibrationProfileFile.Load(profilesPath);
    if (learnedProfiles.Profiles.Count == 0)
    {
        logger.Info($"[Calibración] '{CalibrationProfileFile.DefaultFileName}' ausente o vacío: se genera con los parámetros vigentes.");
    }
    else
    {
        learnedCalibration = new FamilyParameterResolver(learnedProfiles, CalibrationParameterBinder.CurrentValues());
        logger.Info("[Calibración] Generación CON calibración aprendida — familias: " +
            string.Join(", ", learnedProfiles.Profiles
                .OrderBy(p => p.Family.ToString(), StringComparer.Ordinal)
                .Select(p => FormattableString.Invariant($"{p.Family} (coste {p.BestCost:0.###})"))) + ".");
    }
}

// Fichas del MODELO (P3b, 93ª-sexies): índice compartido por toda la generación — la señal de
// geometría interior que decide, junto con la receta, si una pieza lleva SECCIÓN.
InventorDrawingAutomation.Core.Calibration.ModelCardIndex? fichasModelo = null;

// ── CONSUMO DE POLÍTICAS (I2, EVOLUCION_IDES_REMANENTE §5): carga el conocimiento aprendido
// (politicas.json en la raíz, producido por --minar-decisiones) para que la generación LOGuee la
// recomendación del delineante virtual por componente. La APLICACIÓN (cambiar la salida) va tras
// PolicyConsumptionGate.EnableConsumption (OFF por defecto) — activarla es decisión de corrida.
if (args.Contains("--generate"))
{
    var polPath = Path.Combine(projectRoot, "politicas.json");
    if (File.Exists(polPath))
    {
        try
        {
            var polOpts = new System.Text.Json.JsonSerializerOptions
            { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
            var repo = System.Text.Json.JsonSerializer
                .Deserialize<InventorDrawingAutomation.Core.Knowledge.PolicyRepository>(File.ReadAllText(polPath), polOpts);
            if (repo != null)
            {
                InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Policies = repo;

                // 93ª — RECETAS DE VISTAS por (familia × NIVEL), la petición del usuario: «que se
                // tenga en cuenta qué vistas se han usado en los planos de FABRICACIÓN». Se cargan
                // de `recetas-vistas-pke.json` (lo escribe --pke-vistas). Sin el fichero, o con
                // `EnableViewRecipes` OFF (default), no cambia NADA: la generación sigue igual.
                // P3b/DELTA-3 (93ª-sexies): FICHAS DEL MODELO (`--fichas-modelo`). Traen la
                // geometría interior de cada pieza, que es la mitad del criterio de sección en
                // fabricación. Sin el fichero, `fichasModelo` queda null → señal null → ninguna
                // sección se prescribe (comportamiento previo EXACTO).
                var fichasPath = Path.Combine(projectRoot, "fichas-modelo.json");
                if (File.Exists(fichasPath))
                {
                    try
                    {
                        var cards = System.Text.Json.JsonSerializer
                            .Deserialize<List<InventorDrawingAutomation.Core.Calibration.ModelCard>>(
                                File.ReadAllText(fichasPath), polOpts);
                        if (cards is { Count: > 0 })
                        {
                            fichasModelo = new InventorDrawingAutomation.Core.Calibration.ModelCardIndex(cards);
                            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.ModelCards = fichasModelo;
                            var conInterior = cards.Count(c => c.HasInteriorGeometry);
                            logger.Info($"[Delineante virtual] {fichasModelo.Count} ficha(s) de modelo (P3b): " +
                                        $"{conInterior} pieza(s) con geometría interior (señal de sección).");
                        }
                    }
                    catch (Exception exFichas)
                    {
                        logger.Info($"[Delineante virtual] No se pudieron leer las fichas de modelo: {exFichas.Message}");
                    }
                }

                var recetasPath = Path.Combine(projectRoot, "recetas-vistas-pke.json");
                if (File.Exists(recetasPath))
                {
                    try
                    {
                        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(recetasPath));
                        if (doc.RootElement.TryGetProperty("vistas", out var vistasEl))
                        {
                            var recetas = System.Text.Json.JsonSerializer
                                .Deserialize<List<InventorDrawingAutomation.Core.Pke.ViewRecipePattern>>(
                                    vistasEl.GetRawText(), polOpts);
                            if (recetas is { Count: > 0 })
                            {
                                InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.ViewRecipes = recetas;
                                var activo = InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EnableViewRecipes;
                                logger.Info($"[Delineante virtual] {recetas.Count} receta(s) de vistas por familia×nivel " +
                                            $"({(activo ? "APLICÁNDOSE" : "solo cargadas — EnableViewRecipes OFF")}).");
                            }
                        }
                    }
                    catch (Exception exRec)
                    {
                        logger.Info($"[Delineante virtual] No se pudieron leer las recetas de vistas: {exRec.Message}");
                    }
                }

                // CRIT-D consumo (93ª-septies): los DELTAS DE CRITERIO de la última comparación, si
                // están en la raíz. Con ellos, cada plano publica en su informe de decisiones lo que
                // NO sabemos explicar de su diferencia con el delineante. ADITIVO (una Estadística).
                var deltasPath = Path.Combine(projectRoot, "criterion-deltas.json");
                if (File.Exists(deltasPath))
                {
                    try
                    {
                        var deltasCargados = System.Text.Json.JsonSerializer
                            .Deserialize<List<InventorDrawingAutomation.Core.DecisionMining.CriterionDelta>>(
                                File.ReadAllText(deltasPath), polOpts);
                        if (deltasCargados is { Count: > 0 })
                        {
                            InventorDrawingAutomation.Core.DecisionMining.CriterionDeltaRegistry.Load(deltasCargados);
                            logger.Info($"[CRIT-D] {deltasCargados.Count} delta(s) de criterio cargados de " +
                                        $"{InventorDrawingAutomation.Core.DecisionMining.CriterionDeltaRegistry.Count} plano(s) — " +
                                        "el informe de decisiones publicará lo que no sabemos explicar.");
                        }
                    }
                    catch (Exception exDelta)
                    {
                        logger.Info($"[CRIT-D] No se pudieron leer los deltas de criterio: {exDelta.Message}");
                    }
                }

                // F25-c: corpus de FABRICACIÓN si existe en la raíz — las piezas lo consumen.
                var fabPath = Path.Combine(projectRoot, "politicas-fabricacion.json");
                if (File.Exists(fabPath) &&
                    System.Text.Json.JsonSerializer.Deserialize<InventorDrawingAutomation.Core.Knowledge.PolicyRepository>(
                        File.ReadAllText(fabPath), polOpts) is { } fabRepo && fabRepo.Policies.Count > 0)
                {
                    InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.FabricacionPolicies = fabRepo;
                    logger.Info($"[Delineante virtual] Corpus FABRICACIÓN cargado: {fabRepo.Policies.Count} política(s) (F25-c).");
                }
                // ⭐I2 ADOPTADO (90ª): el consumo va ON POR DEFECTO (inocuo ×4 medido).
                // --sin-delineante lo APAGA (mediciones A/B con-vs-sin); --con-delineante queda
                // redundante e inofensivo. La FAMILIA se fija SIEMPRE desde la ruta del .iam
                // (sin familia, el gate no resuelve políticas y devuelve el perfil tal cual).
                if (args.Contains("--sin-delineante"))
                    InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EnableConsumption = false;
                var famPath = args.FirstOrDefault(a => !a.StartsWith("--") && a.EndsWith(".iam", StringComparison.OrdinalIgnoreCase));
                InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Family =
                    InventorDrawingAutomation.Core.VirtualDrafter.DocumentStrategyEngine.FamilyFromPath(famPath);
                var gate = InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EnableConsumption;
                logger.Info($"[Delineante virtual] {repo.Policies.Count} política(s) cargada(s) de politicas.json " +
                            $"(consumo {(gate ? $"ACTIVO por defecto — familia '{InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Family}'" : "DESACTIVADO (--sin-delineante)")}).");
            }
        }
        catch (Exception ex) { logger.Info($"[Delineante virtual] No se pudo cargar politicas.json: {ex.Message}"); }
    }
}

string? assemblyPath = args
    .Where((_, i) => !consumedIndexes.Contains(i))
    .FirstOrDefault(a => !a.StartsWith("--"));

if (string.IsNullOrWhiteSpace(assemblyPath))
{
    Console.Write("Ruta del archivo de ensamblaje (.iam): ");
    assemblyPath = Console.ReadLine();
}

if (string.IsNullOrWhiteSpace(assemblyPath) || !File.Exists(assemblyPath))
{
    logger.Error($"Ruta de ensamblaje no válida: {assemblyPath}");
    Console.WriteLine("No se ha indicado un archivo .iam válido. Saliendo.");
    return;
}

var connector = new InventorConnector();

try
{
    logger.Info("Abriendo Autodesk Inventor...");
    connector.StartInventor(visible: true, msg => logger.Info(msg));
    logger.Info($"Inventor iniciado. Versión: {connector.Application!.SoftwareVersion.DisplayVersion}");

    logger.Info($"Leyendo ensamblaje: {assemblyPath}");
    var reader = new AssemblyReader(connector.Application);
    var tree   = reader.ReadAssemblyTree(assemblyPath);

    foreach (var component in tree.AllParts)
    {
        component.Type = classifier.Classify(component);
        // Los ensamblajes (subensamblajes anidados, p.ej. "Frame" de Frame Generator) nunca se
        // dibujan como si fueran una pieza: PartDrawingBuilder haría Retrieve Dimensions sobre
        // TODO su árbol interno, volcando cientos de cotas ajenas a ninguna pieza concreta.
        component.GenerateDrawing = !component.IsAssembly
            && component.Type is not (ComponentType.Commercial or ComponentType.StandardPart);
    }

    logger.Info($"Componentes únicos detectados: {tree.AllParts.Count}");

    Console.WriteLine();
    Console.WriteLine($"{"Archivo",-30} {"Cant.",6} {"Tipo",-14} {"Material",-20} {"Plano",-6}");
    Console.WriteLine(new string('-', 80));

    foreach (var component in tree.AllParts)
    {
        Console.WriteLine(
            $"{component.FileName,-30} {component.Quantity,6} {component.Type,-14} {component.Material,-20} {(component.GenerateDrawing ? "Sí" : "No"),-6}");
    }

    var excelPath = Path.Combine(runFolder, "Listado_Piezas.xlsx");
    excelExporter.ExportComponentsToExcel(tree.AllParts, excelPath);
    logger.Info($"Excel generado: {excelPath}");

    Console.WriteLine();
    Console.WriteLine($"Excel generado en: {excelPath}");

    // ── Auto-calibración (plan de calibración, Fases 4-7): sustituye a la generación única ──
    if (autoCalibrate)
    {
        var weights = SimilarityWeightsFile.LoadOrDefault(
            Path.Combine(projectRoot, SimilarityWeightsFile.DefaultFileName), msg => logger.Info(msg));

        // Familia de un plano por su nombre de fichero: los planos de estructura/conjunto por
        // sufijo; los de pieza, buscando su componente en el árbol (prefijo "NN[.NN]_" fuera).
        PartFamily ClassifyDrawing(string drawingName)
        {
            if (drawingName.EndsWith("_Conjunto.idw", StringComparison.OrdinalIgnoreCase))
                return PartFamily.Conjunto;
            if (drawingName.EndsWith("_Acotado.idw", StringComparison.OrdinalIgnoreCase) ||
                drawingName.EndsWith("_Despiece.idw", StringComparison.OrdinalIgnoreCase))
                return PartFamily.Estructura;

            var stem = Path.GetFileNameWithoutExtension(drawingName);
            var underscore = stem.IndexOf('_');
            var partName = underscore >= 0 ? stem[(underscore + 1)..] : stem;
            var component = tree.AllParts.FirstOrDefault(c => string.Equals(
                Path.GetFileNameWithoutExtension(c.FileName), partName, StringComparison.OrdinalIgnoreCase));
            return component == null
                ? PartFamily.Desconocida
                : PartFamilyClassifier.Classify(new PartFacts(
                    component.IsAssembly, component.IsWeldment, component.IsSheetMetal,
                    component.LengthMm, component.WidthMm, component.HeightMm));
        }

        logger.Info($"[Calibración] Auto-calibración de '{assemblyPath}' contra '{referenceFolderOption}'.");
        Environment.ExitCode = AutoCalibrationMode.Run(
            new AutoCalibrationMode.Options(
                referenceFolderOption!, runFolder,
                Path.Combine(projectRoot, CalibrationProfileFile.DefaultFileName),
                weights, calibrationAlgorithm, calibrationEvaluations,
                DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                PerFamily: calibrationPerFamily),
            folder => GenerateDrawings(connector, assemblyPath, folder, logger, tree,
                resume: false, restartEvery: restartEvery, calibration: null),
            ClassifyDrawing,
            msg => logger.Info(msg));
        return;
    }

    var autoGenerate = args.Contains("--generate");

    if (autoGenerate || !Console.IsInputRedirected)
    {
        bool generate;
        if (autoGenerate)
        {
            generate = true;
        }
        else
        {
            Console.WriteLine();
            Console.Write("¿Generar el plano general del modelo (S/N)? ");
            var answer = Console.ReadLine();
            generate = answer?.Trim().ToLowerInvariant() is "s" or "si" or "sí" or "y" or "yes";
        }

        if (generate)
        {
            GenerateDrawings(connector, assemblyPath, runFolder, logger, tree,
                resume: resumeFolder != null, restartEvery: restartEvery, calibration: learnedCalibration);

            // Base de conocimiento (plan_evolucion3 F1 v1, 58ª): cada corrida de GENERACIÓN
            // real appendea sus planos a conocimiento.csv — las corridas de auto-calibración
            // NO (exploración ≠ experiencia).
            KnowledgeBaseFile.Append(
                runFolder, Path.Combine(projectRoot, KnowledgeBaseFile.DefaultFileName),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm"), msg => logger.Info(msg));
        }
    }
}
catch (Exception ex)
{
    // 93ª — el TERCER falso verde del día: esto registraba el mensaje, se comía la TRAZA y
    // dejaba el exit code en 0, así que el Inkjet «terminaba exit 0» tras morir de una
    // NullReferenceException y sin generar un solo plano. Dos consecuencias arregladas:
    //   · la traza completa se registra (sin ella, diagnosticar es adivinar);
    //   · exit 1 → los scripts y el stress dejan de ver éxito donde hubo fallo.
    logger.Error($"Fallo en el proceso: {ex.Message}");
    logger.Error($"Traza: {ex}");
    Console.WriteLine("ERROR:");
    Console.WriteLine(ex);
    Environment.ExitCode = 1;
}

// Pausa SOLO en consola plenamente interactiva: si la entrada O la salida están
// redirigidas (corrida por script, salida a fichero/tubería), NUNCA pausa — así los
// scripts (Corridas-Pendientes, corrida_nocturna) encadenan pasos sin pedir tecla.
if (!Console.IsInputRedirected && !Console.IsOutputRedirected)
{
    Console.WriteLine();
    Console.WriteLine("Pulsa una tecla para salir...");
    Console.ReadKey();
}

static void GenerateDrawings(
    InventorConnector connector,
    string assemblyPath,
    string runFolder,
    LoggerService logger,
    AssemblyTree tree,
    bool resume,
    int restartEvery,
    FamilyParameterResolver? calibration)
{
    try
    {
        // Inventor 2027 puede morir con un crash nativo tras un rato de automatización COM
        // sostenida (bug dentro del propio Inventor, no de este código — ver
        // INVENTOR_BUGS.md §RPC). RunResilient detecta cuando eso ocurre, relanza Inventor y
        // reintenta el mismo job con la instancia nueva, en vez de perder el resto de la tubería.
        var runner = new InventorJobRunner(connector, msg => logger.Info(msg));
        DrawingCreator Creator(Inventor.Application app) => new(app, msg => logger.Info(msg));

        // La lectura inicial del conjunto también va tras la red de seguridad, con un reader
        // construido sobre la Application VIVA: la sesión puede amanecer muerta entre corridas
        // (visto en la 1ª corrida de auto-calibración: eval_01 terminó bien, Inventor murió al
        // acabar, y eval_02 abortaba aquí con 'RPC no disponible' antes de generar nada). El
        // reader del llamador quedó ligado a la instancia original y no sobrevive relanzamientos.
        InventorComponentInfo? overallInfo = null;
        runner.RunResilient("información del conjunto",
            app => overallInfo = new AssemblyReader(app).ReadOverallInfo(assemblyPath));

        var baseName          = Path.GetFileNameWithoutExtension(overallInfo!.FileName);
        var assemblyRoot      = Path.Combine(runFolder, "Planos", baseName);
        var structuresRoot    = Path.Combine(assemblyRoot, "Estructuras");
        var rootPiecesFolder  = Path.Combine(assemblyRoot, "Piezas");
        Directory.CreateDirectory(structuresRoot);
        Directory.CreateDirectory(rootPiecesFolder);

        // Reanudación (36ª tanda): el .idw solo existe si el plano llegó a guardarse (SaveAs es
        // el último paso de cada builder), así que "existe el .idw" es el marcador de completado.
        bool SkipIfAlreadyGenerated(string description, string idwPath)
        {
            if (!resume || !File.Exists(idwPath)) return false;
            logger.Info($"[Reanudación] {description}: ya existe '{Path.GetFileName(idwPath)}' — se omite.");
            return true;
        }

        // Reinicio preventivo (36ª tanda): cuenta SOLO planos generados de verdad (los omitidos
        // por reanudación o reutilización no desgastan la sesión).
        var drawingsSinceRestart = 0;
        void AfterDrawingGenerated()
        {
            if (restartEvery <= 0) return;
            drawingsSinceRestart++;
            if (drawingsSinceRestart >= restartEvery)
            {
                drawingsSinceRestart = 0;
                runner.RestartSessionPreventively($"{restartEvery} planos generados desde el último reinicio");
            }
        }

        // Vive durante toda la ejecución: si dos piezas idénticas (mismo tipo, material y
        // medidas — ver Core.Rules.PartSignature) aparecen en estructuras distintas, la segunda
        // reutiliza el plano de la primera en vez de volver a generarlo en Inventor.
        var reuseTracker = new PartDrawingReuseTracker(msg => logger.Info(msg));

        // Calibración aprendida (--con-calibracion): antes de generar cada plano se aplican los
        // parámetros de SU familia (los vigentes si no está calibrada); la razón se loguea una
        // vez por familia y el finally devuelve los vigentes — misma disciplina de restauración
        // que AutoCalibrationMode.
        var announcedFamilies = new HashSet<PartFamily>();
        // DELTA-3 (93ª-sexies): la señal de GEOMETRÍA INTERIOR de la pieza que se va a dibujar,
        // desde la ficha del modelo (P3b, `fichas-modelo.json`). Es la mitad del criterio de
        // sección en pieza; la otra mitad es la receta de la familia. Sin fichas, null → jamás
        // se prescribe un corte (no se inventa geometría que no se ha leído).
        void ApplyInteriorSignalFor(InventorComponentInfo component) =>
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate
                .SetCurrentPart(component.FileName);

        void ApplyCalibrationFor(PartFamily family)
        {
            if (calibration == null) return;
            var resolved = calibration.Resolve(family);
            if (announcedFamilies.Add(family))
                logger.Info($"[Calibración] {resolved.Reason}.");
            CalibrationParameterBinder.Apply(resolved.Parameters, msg => logger.Info(msg));
        }

        PartFamily FamilyOf(InventorComponentInfo component) => PartFamilyClassifier.Classify(
            new PartFacts(
                component.IsAssembly, component.IsWeldment, component.IsSheetMetal,
                component.LengthMm, component.WidthMm, component.HeightMm));

        // Estructuras "reconocidas" (ver StructureInfo.IsRecognizedStructure): subensamblajes
        // de primer nivel con al menos una pieza no comercial — así las tornillerías quedan
        // excluidas sin necesidad de listarlas por nombre.
        var structures = tree.Structures.Where(s => s.IsRecognizedStructure).ToList();
        PartNumberer.AssignReferenceNumbers(structures);
        logger.Info($"Estructuras detectadas: {structures.Count} de {tree.Structures.Count} subensamblajes de primer nivel.");

        // Plano de conjunto: globos DE LAS ESTRUCTURAS (StructureInfo.Info sincronizado con su
        // propio ReferenceNumber por PartNumberer).
        var overviewJob = new DrawingJob
        {
            Component     = overallInfo,
            TemplatePath  = "",
            OutputIdwPath = Path.Combine(assemblyRoot, $"{baseName}_Conjunto.idw"),
            OutputPdfPath = Path.Combine(assemblyRoot, $"{baseName}_Conjunto.pdf"),
            OutputDwgPath = Path.Combine(assemblyRoot, $"{baseName}_Conjunto.dwg"),
            PartsList     = structures.Select(s => s.Info).ToList(),
        };

        if (!SkipIfAlreadyGenerated("plano de conjunto", overviewJob.OutputIdwPath))
        {
            logger.Info($"Creando plano de conjunto: {overallInfo.FileName}");
            ApplyCalibrationFor(PartFamily.Conjunto);
            runner.RunResilient("plano de conjunto", app => Creator(app).CreateAssemblyOverviewDrawing(overviewJob));
            AfterDrawingGenerated();
        }

        Console.WriteLine();
        Console.WriteLine($"Plano de conjunto generado: {overviewJob.OutputIdwPath} ({structures.Count} estructuras)");

        // D9 (93ª-quater, nocturna): CONJUNTO ACOTADO — la palanca con más recorrido medido
        // (delta ×3: el humano concentra 12-18 vistas, 46-128 cotas y secciones en la vista
        // GENERAL; el motor daba 4 isos sin cotas). Ejecuta el motor que YA existía gated sin
        // llamador (`CreateProfessionalAssemblyDrawing`, fila A3): posiciones entre componentes
        // de primer nivel + sección A-A bajo el perfil ProfessionalAssembly. ADITIVO: un plano
        // MÁS (`_Conjunto_Acotado`), el overview de globos no se toca. OFF = ni se intenta.
        if (DrawingCreator.EnableConjuntoAcotado)
        {
            var acotadoJob = new DrawingJob
            {
                Component     = overallInfo,
                TemplatePath  = "",
                OutputIdwPath = Path.Combine(assemblyRoot, $"{baseName}_Conjunto_Acotado.idw"),
                OutputPdfPath = Path.Combine(assemblyRoot, $"{baseName}_Conjunto_Acotado.pdf"),
                OutputDwgPath = Path.Combine(assemblyRoot, $"{baseName}_Conjunto_Acotado.dwg"),
                PartsList     = structures.Select(s => s.Info).ToList(),
            };
            if (!SkipIfAlreadyGenerated("conjunto acotado (D9)", acotadoJob.OutputIdwPath))
            {
                logger.Info($"Creando conjunto ACOTADO (D9): {overallInfo.FileName}");
                ApplyCalibrationFor(PartFamily.Conjunto);
                runner.RunResilient("conjunto acotado (D9)", app => Creator(app).CreateProfessionalAssemblyDrawing(acotadoJob));
                AfterDrawingGenerated();
            }
        }

        // Por cada estructura: su propio plano acotado + sus propias piezas. El nombre de
        // fichero de cada pieza lleva el prefijo "{estructura}.{pieza}" para que sea inequívoco
        // aunque se saquen ficheros de su carpeta (la numeración de pieza es local a su estructura).
        var coveredPaths   = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var structuresDone = 0;

        // Subestructuras .iam ANIDADAS (recursivo): cada nodo .iam documenta a sus hijos
        // directos y la recursión continúa hasta las piezas (regla de la jerarquía) — antes solo
        // el primer nivel tenía plano de montaje y las medidas de unión internas de un .iam
        // anidado no existían en ningún plano. Genera Acotado + Despiece bajo Subestructuras/
        // del padre; las PIEZAS no se regeneran aquí (ya salen bajo la estructura de primer
        // nivel, y los números de globo del despiece anidado coinciden con los de esos planos
        // porque son las mismas instancias ya numeradas).
        void GenerateNestedStructureDrawings(StructureInfo parentStructure, string parentFolder, string parentPrefix)
        {
            // 31ª: las anidadas pasan por el MISMO filtro que las de primer nivel — un miembro
            // virtual de factoría puede aparecer a cualquier profundidad del árbol.
            var nested = EstructurasConFichero(
                parentStructure.SubStructures.Where(s => s.IsRecognizedStructure),
                $"subestructuras de {parentStructure.Name}");
            if (nested.Count == 0) return;

            PartNumberer.AssignReferenceNumbers(nested);
            foreach (var sub in nested)
            {
                try
                {
                    var subPrefix   = $"{parentPrefix}.{sub.ReferenceNumber:D2}";
                    var subBaseName = $"{subPrefix}_{Path.GetFileNameWithoutExtension(sub.Name)}";
                    var subFolder   = Path.Combine(parentFolder, "Subestructuras", subBaseName);
                    Directory.CreateDirectory(subFolder);

                    var subAcotadoJob = new DrawingJob
                    {
                        Component     = sub.Info,
                        TemplatePath  = "",
                        OutputIdwPath = Path.Combine(subFolder, $"{subBaseName}_Acotado.idw"),
                        OutputPdfPath = Path.Combine(subFolder, $"{subBaseName}_Acotado.pdf"),
                        OutputDwgPath = Path.Combine(subFolder, $"{subBaseName}_Acotado.dwg"),
                    };
                    if (!SkipIfAlreadyGenerated($"subestructura {sub.Name}", subAcotadoJob.OutputIdwPath))
                    {
                        logger.Info($"Creando plano de subestructura [{subPrefix}]: {sub.Name}");
                        ApplyCalibrationFor(PartFamily.Estructura);
                        runner.RunResilient(
                            $"subestructura {sub.Name}",
                            app => Creator(app).CreateStructureDimensionedDrawing(subAcotadoJob));
                        AfterDrawingGenerated();
                    }

                    var subPieces = sub.Parts.Where(c => c.GenerateDrawing).ToList();
                    if (subPieces.Count > 0)
                    {
                        var subDespieceJob = new DrawingJob
                        {
                            Component     = sub.Info,
                            TemplatePath  = "",
                            OutputIdwPath = Path.Combine(subFolder, $"{subBaseName}_Despiece.idw"),
                            OutputPdfPath = Path.Combine(subFolder, $"{subBaseName}_Despiece.pdf"),
                            OutputDwgPath = Path.Combine(subFolder, $"{subBaseName}_Despiece.dwg"),
                            PartsList     = subPieces,
                        };
                        if (!SkipIfAlreadyGenerated($"despiece subestructura {sub.Name}", subDespieceJob.OutputIdwPath))
                        {
                            logger.Info($"Creando plano de despiece de subestructura [{subPrefix}]: {sub.Name}");
                            ApplyCalibrationFor(PartFamily.Estructura);
                            runner.RunResilient(
                                $"despiece subestructura {sub.Name}",
                                app => Creator(app).CreateStructureOverviewDrawing(subDespieceJob));
                            AfterDrawingGenerated();
                        }
                    }

                    GenerateNestedStructureDrawings(sub, subFolder, subPrefix);
                }
                catch (Exception ex)
                {
                    logger.Error($"No se pudo generar la subestructura '{sub.Name}': {ex}");
                }
            }
        }

        // ── 🧹 MIEMBROS SIN FICHERO (30ª, orden del usuario tras la Tolva 1000L) ─────────────
        // Un ensamblaje puede referenciar miembros VIRTUALES de factoría (iPart/iAssembly,
        // rutas `...iam*LocalDocs*...`) o piezas cuyo fichero ya no existe en disco. Encolarlos
        // quemaba los reintentos y hasta los 3 relanzamientos COMPLETOS de Inventor por pieza
        // (medido en la Tolva 1000L: decenas de tandas persiguiendo .ipt inexistentes — «No
        // existe el archivo de la pieza»). Se EXCLUYEN de la generación ANTES de numerar y se
        // DECLARAN todos en el log, uno a uno + recuento. El BOM/Excel no se tocan: el
        // componente existe en el ensamblaje; lo que no existe es su fichero de pieza. Donde
        // todos los ficheros existen (canario · Soportación) el filtro es INERTE por
        // construcción: no emite líneas y las listas salen idénticas.
        List<InventorComponentInfo> SoloConFichero(IEnumerable<InventorComponentInfo> componentes, string origen)
        {
            var conFichero = new List<InventorComponentInfo>();
            var sinFichero = new List<InventorComponentInfo>();
            foreach (var c in componentes)
                (!string.IsNullOrWhiteSpace(c.FullPath) && File.Exists(c.FullPath) ? conFichero : sinFichero).Add(c);
            foreach (var c in sinFichero)
                logger.Info($"[Planificacion] SIN FICHERO — '{c.FileName}' no se encola ({origen}): ruta «{c.FullPath}»");
            if (sinFichero.Count > 0)
                logger.Info($"[Planificacion] {sinFichero.Count} componente(s) sin fichero asociado EXCLUIDO(S) de la generación ({origen}) — miembros virtuales de factoría o referencias rotas.");
            return conFichero;
        }

        // ── 🧹 EL MISMO AGUJERO, EN LAS ESTRUCTURAS (31ª) ────────────────────────────────────
        // `SoloConFichero` se aplicó a las PIEZAS (de estructura y sueltas), pero la colección de
        // ESTRUCTURAS no pasaba por ningún filtro: un miembro virtual de factoría que aparece
        // como SUBENSAMBLAJE sí se encolaba, y reventaba al crear su carpeta porque el `*` de la
        // ruta `…iam*LocalDocs*…` no es un carácter válido en rutas Windows:
        //   «No se pudo generar la estructura '…*LocalDocs*…': System.IO.IOException».
        // Estaba ya en la corrida de la 30ª (`20260806_110134`) — el «0 errores» de aquel fix era
        // de su mitad medida, las piezas, no del planificador entero.
        // ⚠️ El filtro va AQUÍ, en la generación, y NO donde se construye `structures`: esa lista
        // alimenta también el `PartsList` del plano de CONJUNTO, y la regla de la 30ª es que el
        // **BOM no se toca** — el componente existe en el ensamblaje; lo que no existe es su
        // fichero. Así el único efecto es dejar de intentar un plano imposible.
        List<StructureInfo> EstructurasConFichero(IEnumerable<StructureInfo> candidatas, string origen)
        {
            var conFichero = new List<StructureInfo>();
            foreach (var s in candidatas)
            {
                var rutaValida = !string.IsNullOrWhiteSpace(s.FullPath) &&
                                 s.FullPath.IndexOfAny(Path.GetInvalidPathChars()) < 0 &&
                                 s.FullPath.IndexOf('*') < 0;
                if (rutaValida && File.Exists(s.FullPath)) { conFichero.Add(s); continue; }
                logger.Info($"[Planificacion] SIN FICHERO — estructura '{s.Name}' no se encola ({origen}): ruta «{s.FullPath}»");
            }
            var excluidas = candidatas.Count() - conFichero.Count;
            if (excluidas > 0)
                logger.Info($"[Planificacion] {excluidas} estructura(s) sin fichero asociado EXCLUIDA(S) de la generación ({origen}) — miembros virtuales de factoría o referencias rotas.");
            return conFichero;
        }

        foreach (var structure in EstructurasConFichero(structures, "estructuras de primer nivel"))
        {
            try
            {
                var structureBaseName     = $"{structure.ReferenceNumber:D2}_{Path.GetFileNameWithoutExtension(structure.Name)}";
                var structureFolder       = Path.Combine(structuresRoot, structureBaseName);
                var structurePiecesFolder = Path.Combine(structureFolder, "Piezas");
                Directory.CreateDirectory(structurePiecesFolder);

                var acotadoJob = new DrawingJob
                {
                    Component     = structure.Info,
                    TemplatePath  = "",
                    OutputIdwPath = Path.Combine(structureFolder, $"{structureBaseName}_Acotado.idw"),
                    OutputPdfPath = Path.Combine(structureFolder, $"{structureBaseName}_Acotado.pdf"),
                    OutputDwgPath = Path.Combine(structureFolder, $"{structureBaseName}_Acotado.dwg"),
                };

                if (!SkipIfAlreadyGenerated($"estructura {structure.Name}", acotadoJob.OutputIdwPath))
                {
                    logger.Info($"Creando plano de estructura [{structure.ReferenceNumber}]: {structure.Name}");
                    ApplyCalibrationFor(PartFamily.Estructura);
                    runner.RunResilient(
                        $"estructura {structure.Name}",
                        app => Creator(app).CreateStructureDimensionedDrawing(acotadoJob));
                    AfterDrawingGenerated();
                }

                foreach (var p in structure.Parts)
                    coveredPaths.Add(p.FullPath);

                var piecesToDraw = SoloConFichero(
                    structure.Parts.Where(c => c.GenerateDrawing), $"estructura {structure.Name}");
                PartNumberer.AssignReferenceNumbers(piecesToDraw);
                var piecesDone = 0;

                // Plano de despiece de la estructura: globos a sus componentes + tabla, como el
                // plano de conjunto pero a nivel de subestructura. El número de globo coincide con
                // el del plano individual de cada pieza.
                if (piecesToDraw.Count > 0)
                {
                    var despieceJob = new DrawingJob
                    {
                        Component     = structure.Info,
                        TemplatePath  = "",
                        OutputIdwPath = Path.Combine(structureFolder, $"{structureBaseName}_Despiece.idw"),
                        OutputPdfPath = Path.Combine(structureFolder, $"{structureBaseName}_Despiece.pdf"),
                        OutputDwgPath = Path.Combine(structureFolder, $"{structureBaseName}_Despiece.dwg"),
                        PartsList     = piecesToDraw,
                    };
                    if (!SkipIfAlreadyGenerated($"despiece estructura {structure.Name}", despieceJob.OutputIdwPath))
                    {
                        logger.Info($"Creando plano de despiece de estructura [{structure.ReferenceNumber}]: {structure.Name}");
                        ApplyCalibrationFor(PartFamily.Estructura);
                        runner.RunResilient(
                            $"despiece estructura {structure.Name}",
                            app => Creator(app).CreateStructureOverviewDrawing(despieceJob));
                        AfterDrawingGenerated();
                    }
                }

                foreach (var component in piecesToDraw)
                {
                    try
                    {
                        var pieceBaseName = $"{structure.ReferenceNumber:D2}.{component.ReferenceNumber:D2}_{Path.GetFileNameWithoutExtension(component.FileName)}";
                        var pieceJob = new DrawingJob
                        {
                            Component     = component,
                            TemplatePath  = "",
                            OutputIdwPath = Path.Combine(structurePiecesFolder, $"{pieceBaseName}.idw"),
                            OutputPdfPath = Path.Combine(structurePiecesFolder, $"{pieceBaseName}.pdf"),
                            OutputDwgPath = Path.Combine(structurePiecesFolder, $"{pieceBaseName}.dwg"),
                            // pla_sematica.md v3 Fase 2/4 (64ª): hermanas de la MISMA estructura —
                            // señal real para detectar componentes repetidos sin tocar COM (ya
                            // están en memoria, es el mismo listado del despiece de arriba).
                            PartsList = piecesToDraw,
                        };

                        if (SkipIfAlreadyGenerated($"pieza {component.FileName}", pieceJob.OutputIdwPath))
                        {
                            // El plano ya existe en disco: se registra para que las piezas
                            // idénticas posteriores lo COPIEN igual que si se acabara de generar.
                            reuseTracker.Register(component, pieceJob);
                        }
                        else if (!reuseTracker.TryReuse(component, pieceJob))
                        {
                            ApplyCalibrationFor(FamilyOf(component));
                            ApplyInteriorSignalFor(component);
                            runner.RunResilient(
                                $"pieza {component.FileName}",
                                app => Creator(app).CreatePartDrawing(pieceJob));

                            reuseTracker.Register(component, pieceJob);
                            AfterDrawingGenerated();
                        }

                        piecesDone++;
                    }
                    catch (Exception ex)
                    {
                        logger.Error($"No se pudo generar el plano de la pieza '{component.FileName}' (estructura '{structure.Name}'): {ex}");
                    }
                }

                // Después de las piezas: los planos de montaje de los .iam anidados de esta
                // estructura (los números de globo de sus despieces salen de las instancias ya
                // numeradas por AssignReferenceNumbers(piecesToDraw) de arriba).
                GenerateNestedStructureDrawings(structure, structureFolder, $"{structure.ReferenceNumber:D2}");

                logger.Info($"Estructura [{structure.ReferenceNumber}] '{structure.Name}': {piecesDone}/{piecesToDraw.Count} planos de pieza.");
                structuresDone++;
            }
            catch (Exception ex)
            {
                logger.Error($"No se pudo generar la estructura '{structure.Name}': {ex}");
            }
        }

        // Piezas sueltas: fuera de cualquier estructura reconocida.
        var looseParts = SoloConFichero(
            tree.AllParts.Where(c => c.GenerateDrawing && !coveredPaths.Contains(c.FullPath)),
            "piezas sueltas");
        PartNumberer.AssignReferenceNumbers(looseParts);

        var looseDone = 0;
        foreach (var component in looseParts)
        {
            try
            {
                var pieceBaseName = $"{component.ReferenceNumber:D2}_{Path.GetFileNameWithoutExtension(component.FileName)}";
                var pieceJob = new DrawingJob
                {
                    Component     = component,
                    TemplatePath  = "",
                    OutputIdwPath = Path.Combine(rootPiecesFolder, $"{pieceBaseName}.idw"),
                    OutputPdfPath = Path.Combine(rootPiecesFolder, $"{pieceBaseName}.pdf"),
                    OutputDwgPath = Path.Combine(rootPiecesFolder, $"{pieceBaseName}.dwg"),
                    // pla_sematica.md v3 Fase 2/4 (64ª): hermanas SUELTAS del mismo nivel.
                    PartsList = looseParts,
                };

                if (SkipIfAlreadyGenerated($"pieza suelta {component.FileName}", pieceJob.OutputIdwPath))
                {
                    reuseTracker.Register(component, pieceJob);
                }
                else if (!reuseTracker.TryReuse(component, pieceJob))
                {
                    ApplyCalibrationFor(FamilyOf(component));
                    ApplyInteriorSignalFor(component);
                    runner.RunResilient(
                        $"pieza suelta {component.FileName}",
                        app => Creator(app).CreatePartDrawing(pieceJob));

                    reuseTracker.Register(component, pieceJob);
                    AfterDrawingGenerated();
                }

                looseDone++;
            }
            catch (Exception ex)
            {
                logger.Error($"No se pudo generar el plano de la pieza suelta '{component.FileName}': {ex}");
            }
        }

        Console.WriteLine($"Estructuras generadas: {structuresDone}/{structures.Count}. Piezas sueltas: {looseDone}/{looseParts.Count} en {rootPiecesFolder}");
    }
    catch (Exception ex)
    {
        logger.Error($"No se pudo generar la documentación de planos: {ex.Message}");
        Console.WriteLine($"No se pudo generar la documentación de planos: {ex.Message}");
    }
    finally
    {
        // Los parámetros VIGENTES vuelven SIEMPRE al terminar (también en corridas fallidas):
        // el generador nunca se queda con los de la última familia calibrada por accidente.
        if (calibration != null)
            CalibrationParameterBinder.Restore(calibration.Baseline, msg => logger.Info(msg));

        // Informe agregado (36ª tanda): también en corridas parciales/fallidas — precisamente
        // ahí es donde más ayuda saber qué quedó hecho y con qué calidad.
        try
        {
            var summary = new QualityRunSummaryWriter(msg => logger.Info(msg)).Write(runFolder);
            if (summary != null)
                Console.WriteLine($"Resumen de la corrida: {summary.Value.HtmlPath}");
        }
        catch (Exception ex)
        {
            logger.Error($"No se pudo generar el resumen de la corrida: {ex.Message}");
        }

        // R4 (auditoría 94ª, cierra F-10 REPRODUCIBILITY GAP): la PROCEDENCIA de la corrida —
        // commit + huella de los artefactos de conocimiento + valor de TODOS los flags y knobs.
        // Aditivo puro: un fichero más, ninguna decisión tocada. Va aquí, junto al resumen, para
        // que también las corridas PARCIALES lo dejen (que es cuando más falta hace saber con qué
        // se generó). Cualquier fallo se traga: un metadato no puede tumbar una corrida terminada.
        try { RunProvenanceCollector.WriteFor(runFolder, Console.WriteLine); }
        catch (Exception ex) { logger.Error($"No se pudo escribir la procedencia de la corrida: {ex.Message}"); }
    }
}
