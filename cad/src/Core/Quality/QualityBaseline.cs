using System.Globalization;
using System.Text;

namespace InventorDrawingAutomation.Core.Quality;

/// <summary>
/// Métricas de PRESENTACIÓN de un plano registradas en el banco (punto nº12, 45ª tanda):
/// longitud media de leaders, alineación tipográfica, densidad de anotaciones, nº de vistas de
/// detalle y % de cotas migradas a detalles. Son **informativas, no gating**: el veredicto del
/// banco sigue dependiendo SOLO de score/errores/warnings — lección de la 39ª (el todo-o-nada
/// castiga el progreso) aplicada a observaciones continuas cuya dirección "mejor" depende del
/// contexto (más migración no siempre es mejor; un leader puede alargarse legítimamente al
/// mejorar el layout). Cualquier campo puede ser null: el plano no emite esa métrica (p.ej.
/// estructuras sin métricas de detalle) o el banco es anterior a estas columnas.
/// </summary>
public sealed record BaselineMetrics(
    double? LeaderMediaMm,
    double? AlineacionPct,
    double? DensidadPct,
    int? DetalleVistas,
    double? DetalleMigracionPct,
    // Nº de avisos de reglas PROFESIONALES `pro-*` (plan "reglas profesionales", PRO-17):
    // informativo como el resto de métricas — el gating de warnings del banco los EXCLUYE.
    double? ProAvisos = null,
    // Plan de CALIBRACIÓN AUTOMÁTICA: las dos métricas más caras de su función de coste,
    // volcadas al report por CalibrationReportBridge (cruces aproximados ancla→texto y solapes
    // de cajas de texto). Informativas como todas — el veredicto del banco no las mira; su
    // valor es que un cambio de presentación en lo que MÁS le importa al delineante quede
    // visible en cada comparación de banco. Null en informes/bancos anteriores al plan.
    double? CrucesAprox = null,
    double? SolapesTexto = null)
{
    public static readonly BaselineMetrics Empty = new(null, null, null, null, null);

    /// <summary>
    /// Extrae las métricas tipadas de la sección «Estadísticas:» de un quality report (clave→valor
    /// en crudo). Lectura TOLERANTE (clave ausente o valor ilegible → null): las estadísticas son
    /// texto libre de informes, no el banco versionado — el fallo alto es solo para el CSV del
    /// banco (<see cref="QualityBaseline.ParseCsv"/>). Acepta coma o punto decimal y descarta
    /// sufijos no numéricos («4 %» → 4).
    /// </summary>
    public static BaselineMetrics FromStatistics(IReadOnlyDictionary<string, string>? statistics)
    {
        if (statistics == null || statistics.Count == 0) return Empty;

        return new BaselineMetrics(
            TryNumber(statistics, "leader_longitud_media_mm"),
            TryNumber(statistics, "alineacion_pct"),
            TryNumber(statistics, "densidad_anotaciones"),
            TryNumber(statistics, "detalle_vistas") is double v ? (int)Math.Round(v) : null,
            TryNumber(statistics, "detalle_migracion_pct"),
            TryNumber(statistics, "pro_avisos"),
            TryNumber(statistics, "cruces_aprox"),
            TryNumber(statistics, "solapes_texto"));
    }

    private static double? TryNumber(IReadOnlyDictionary<string, string> statistics, string key)
    {
        if (!statistics.TryGetValue(key, out var raw)) return null;

        // Prefijo numérico del valor («4 %», «77,0») con coma o punto decimal.
        var text = raw.Trim().Replace(',', '.');
        var end = 0;
        while (end < text.Length && (char.IsDigit(text[end]) || text[end] == '.' || (end == 0 && text[end] == '-')))
            end++;
        if (end == 0) return null;

        return double.TryParse(text[..end], NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }
}

/// <summary>
/// Entrada del BANCO DE PRUEBAS (plan de evolución §14): los indicadores esperados de UN plano
/// de la colección de referencia. La regla del banco es "mantener o mejorar": una corrida pasa
/// si ningún plano baja de su score esperado ni supera sus máximos de errores/warnings.
/// <paramref name="Metrics"/> (45ª) registra las métricas de presentación de la referencia —
/// informativas (ver <see cref="BaselineMetrics"/>), null en bancos antiguos de 4 columnas.
/// </summary>
public sealed record QualityBaselineEntry(
    string DrawingName,
    int ExpectedScore,
    int MaxErrors,
    int MaxWarnings,
    BaselineMetrics? Metrics = null);

/// <summary>Resultado de comparar un plano de la corrida contra su entrada del banco.</summary>
public enum BaselineVerdict
{
    /// <summary>Todos los indicadores iguales a los esperados.</summary>
    Igual,
    /// <summary>Algún indicador mejora y ninguno empeora.</summary>
    Mejora,
    /// <summary>Score por debajo del esperado, o más errores/warnings que el máximo.</summary>
    Regresion,
}

/// <summary>Una métrica informativa que cambió respecto a la registrada en el banco (45ª). No
/// afecta al veredicto — solo se muestra para que el cambio de presentación sea visible.</summary>
public sealed record MetricDelta(string Name, double Expected, double Actual);

/// <summary>Detalle por plano de la comparación corrida ↔ banco. <paramref name="MetricDeltas"/>
/// (45ª): métricas de presentación que se movieron respecto al banco — informativas, el
/// <paramref name="Verdict"/> nunca depende de ellas.</summary>
public sealed record BaselineDrawingResult(
    string DrawingName,
    BaselineVerdict Verdict,
    int ExpectedScore,
    int ActualScore,
    int MaxErrors,
    int ActualErrors,
    int MaxWarnings,
    int ActualWarnings,
    IReadOnlyList<MetricDelta>? MetricDeltas = null,
    // J2: texto de `violaciones_normativas` del plano (null = ninguna). Informativo salvo
    // que el gate duro esté activo (QualityBaseline.EnforceNormativeGate).
    string? NormativeViolations = null);

/// <summary>
/// Comparación completa de una corrida contra el banco de pruebas. Un plano del banco AUSENTE en
/// la corrida cuenta como fallo (el banco es la colección estable: debe generarse siempre entera);
/// un plano nuevo no listado en el banco es solo informativo.
/// </summary>
public sealed class BaselineComparison
{
    public IReadOnlyList<BaselineDrawingResult> Results { get; }
    public IReadOnlyList<string> MissingDrawings { get; }
    public IReadOnlyList<string> NewDrawings { get; }

    public BaselineComparison(
        IReadOnlyList<BaselineDrawingResult> results,
        IReadOnlyList<string> missingDrawings,
        IReadOnlyList<string> newDrawings)
    {
        Results = results;
        MissingDrawings = missingDrawings;
        NewDrawings = newDrawings;
    }

    public IReadOnlyList<BaselineDrawingResult> Regressions =>
        Results.Where(r => r.Verdict == BaselineVerdict.Regresion).ToList();

    public IReadOnlyList<BaselineDrawingResult> Improvements =>
        Results.Where(r => r.Verdict == BaselineVerdict.Mejora).ToList();

    /// <summary>La corrida mantiene o mejora TODO el banco y no falta ningún plano.</summary>
    public bool Passed => MissingDrawings.Count == 0 && Regressions.Count == 0;

    /// <summary>Informe legible para consola/log, regresiones primero.</summary>
    public string ToText()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Banco de pruebas: {Results.Count + MissingDrawings.Count} planos esperados.");
        sb.AppendLine(Passed
            ? $"Veredicto: OK — todo igual o mejora ({Improvements.Count} mejoras, {Results.Count(r => r.Verdict == BaselineVerdict.Igual)} iguales)."
            : $"Veredicto: REGRESIÓN — {Regressions.Count} planos por debajo del banco, {MissingDrawings.Count} ausentes.");

        if (Regressions.Count > 0)
        {
            sb.AppendLine("Regresiones:");
            foreach (var r in Regressions)
                sb.AppendLine($"- {r.DrawingName}: {DescribeDeltas(r)}");
        }

        // J2 — GATE NORMATIVO: siempre visible cuando hay violaciones; el modo (informativo
        // vs FALLO) lo decide QualityBaseline.EnforceNormativeGate.
        var normativas = Results.Where(r => !string.IsNullOrEmpty(r.NormativeViolations)).ToList();
        if (normativas.Count > 0)
        {
            sb.AppendLine(QualityBaseline.EnforceNormativeGate
                ? $"GATE NORMATIVO (J2, ACTIVO): {normativas.Count} plano(s) con violación — cuentan como regresión."
                : $"GATE NORMATIVO (J2, informativo): {normativas.Count} plano(s) con violación normativa.");
            foreach (var r in normativas)
                sb.AppendLine($"- {r.DrawingName}: {r.NormativeViolations}");
        }

        if (MissingDrawings.Count > 0)
        {
            sb.AppendLine("Ausentes en la corrida:");
            foreach (var name in MissingDrawings)
                sb.AppendLine($"- {name}");
        }

        if (Improvements.Count > 0)
        {
            sb.AppendLine("Mejoras:");
            foreach (var r in Improvements)
                sb.AppendLine($"- {r.DrawingName}: {DescribeDeltas(r)}");
        }

        if (NewDrawings.Count > 0)
            sb.AppendLine($"Planos nuevos no listados en el banco ({NewDrawings.Count}): {string.Join(", ", NewDrawings)}.");

        // Métricas de presentación que se movieron (45ª): INFORMATIVAS — nunca cambian el
        // veredicto ni el exit code; hacen visible un cambio de presentación aunque el score
        // no se mueva (leaders más largos, alineación distinta, un detalle más/menos).
        var withDeltas = Results.Where(r => r.MetricDeltas is { Count: > 0 }).ToList();
        if (withDeltas.Count > 0)
        {
            sb.AppendLine("Métricas de presentación que cambiaron (informativo, no afecta al veredicto):");
            foreach (var r in withDeltas)
            {
                var deltas = string.Join("; ", r.MetricDeltas!.Select(d =>
                    $"{d.Name} {Format(d.Expected)}→{Format(d.Actual)}"));
                sb.AppendLine($"- {r.DrawingName}: {deltas}");
            }

            // Asesor de calibración (puente final §4): RECOMIENDA el umbral a mirar por cada
            // métrica desviada — nunca cambia el veredicto ni aplica nada.
            var advice = Layout.SemanticCalibrationAdvisor.Advise(withDeltas.SelectMany(r =>
                r.MetricDeltas!.Select(d => new Layout.SemanticCalibrationAdvisor.MetricDelta(
                    r.DrawingName, d.Name, d.Expected, d.Actual))));
            if (advice.Count > 0)
            {
                sb.AppendLine("Recomendaciones de calibración (informativo):");
                foreach (var a in advice)
                    sb.AppendLine($"- {a}");
            }
        }

        return sb.ToString();
    }

    private static string Format(double value) =>
        value.ToString(Math.Abs(value % 1) < 1e-9 ? "0" : "0.##", System.Globalization.CultureInfo.InvariantCulture);

    private static string DescribeDeltas(BaselineDrawingResult r)
    {
        var parts = new List<string>();
        if (r.ActualScore != r.ExpectedScore)
            parts.Add($"score {r.ActualScore} (esperado {r.ExpectedScore})");
        if (r.ActualErrors != r.MaxErrors)
            parts.Add($"errores {r.ActualErrors} (máx {r.MaxErrors})");
        if (r.ActualWarnings != r.MaxWarnings)
            parts.Add($"warnings {r.ActualWarnings} (máx {r.MaxWarnings})");
        return parts.Count > 0 ? string.Join("; ", parts) : "sin cambios";
    }
}

/// <summary>
/// Banco de pruebas de calidad (plan de evolución §14): serialización CSV (';' como el resto de
/// informes del proyecto) y comparación "mantener o mejorar" contra los quality reports de una
/// corrida. Puro dominio — el escaneo de carpetas y la E/S viven en Infrastructure
/// (<c>QualityBaselineFile</c>). Indicadores GATING: score/errores/warnings. Desde la 45ª el CSV
/// registra además las métricas de presentación del punto nº12 (informativas, ver
/// <see cref="BaselineMetrics"/>). Los decimales del CSV van con PUNTO (InvariantCulture) a
/// propósito: el banco es un fichero VERSIONADO cuyos diffs documentan expectativas — escribirlo
/// con la cultura de la máquina haría que un simple regenerado en otra máquina cambiara todo el
/// fichero. <see cref="ParseCsv"/> acepta coma o punto.
/// </summary>
public static class QualityBaseline
{
    public const string CsvHeader =
        "Plano;ScoreEsperado;ErroresMax;WarningsMax;LeaderMediaMm;AlineacionPct;DensidadPct;DetalleVistas;DetalleMigracionPct;ProAvisos;CrucesAprox;SolapesTexto";

    /// <summary>
    /// Construye el CSV del banco a partir del resumen de una corrida de referencia, ordenado por
    /// nombre (estable: el diff de git enseña exactamente qué plano cambió de expectativa). Las
    /// métricas salen de la sección Estadísticas de cada report; celda vacía = el plano no emite
    /// esa métrica.
    /// </summary>
    public static string BuildCsv(IEnumerable<QualitySummaryEntry> reference)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CsvHeader);
        foreach (var e in reference.OrderBy(e => e.DrawingName, StringComparer.OrdinalIgnoreCase))
        {
            var m = BaselineMetrics.FromStatistics(e.Statistics);
            // WarningsMax registra SOLO los warnings gating (sin los `pro-*`): el banco creado
            // desde una corrida con reglas PRO debe exigir lo mismo que uno sin ellas.
            sb.AppendLine(
                $"{e.DrawingName};{e.Score};{e.ErrorCount};{e.WarningCount - e.ProWarningCount};" +
                $"{Cell(m.LeaderMediaMm)};{Cell(m.AlineacionPct)};{Cell(m.DensidadPct)};" +
                $"{Cell(m.DetalleVistas)};{Cell(m.DetalleMigracionPct)};{Cell(m.ProAvisos)};" +
                $"{Cell(m.CrucesAprox)};{Cell(m.SolapesTexto)}");
        }
        return sb.ToString();
    }

    private static string Cell(double? value) =>
        value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "";

    private static string Cell(int? value) =>
        value?.ToString(CultureInfo.InvariantCulture) ?? "";

    /// <summary>
    /// Parsea el CSV del banco. Tolera líneas vacías y comentarios '#'; acepta el formato antiguo
    /// de 4 columnas (métricas → null) y celdas de métrica vacías. Una línea de datos malformada
    /// LANZA (un banco corrupto debe fallar alto, no ocultar regresiones).
    /// </summary>
    public static IReadOnlyList<QualityBaselineEntry> ParseCsv(string text)
    {
        var entries = new List<QualityBaselineEntry>();
        var lineNumber = 0;
        foreach (var raw in text.Split('\n'))
        {
            lineNumber++;
            var line = raw.TrimEnd('\r').Trim();
            // La cabecera se detecta por prefijo, no por igualdad: un banco de una versión
            // anterior (menos columnas) debe seguir leyéndose, no parsearse como datos.
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith("Plano;", StringComparison.Ordinal)) continue;

            var fields = line.Split(';');
            if (fields.Length < 4
                || !int.TryParse(fields[1].Trim(), out var score)
                || !int.TryParse(fields[2].Trim(), out var errors)
                || !int.TryParse(fields[3].Trim(), out var warnings))
            {
                throw new FormatException($"Línea {lineNumber} del banco de pruebas malformada: '{line}'.");
            }

            var metrics = fields.Length > 4
                ? new BaselineMetrics(
                    MetricCell(fields, 4, lineNumber, line),
                    MetricCell(fields, 5, lineNumber, line),
                    MetricCell(fields, 6, lineNumber, line),
                    MetricCell(fields, 7, lineNumber, line) is double d ? (int)Math.Round(d) : null,
                    MetricCell(fields, 8, lineNumber, line),
                    MetricCell(fields, 9, lineNumber, line),
                    MetricCell(fields, 10, lineNumber, line),
                    MetricCell(fields, 11, lineNumber, line))
                : null;
            // Todas las celdas vacías ≡ sin métricas registradas (igual que el formato antiguo
            // de 4 columnas): normalizar a null mantiene una única representación.
            if (metrics == BaselineMetrics.Empty) metrics = null;

            entries.Add(new QualityBaselineEntry(fields[0].Trim(), score, errors, warnings, metrics));
        }
        return entries;
    }

    // Celda de métrica del banco: vacía/ausente → null; con contenido no numérico → LANZA (regla
    // de fallo alto del banco — a diferencia de las estadísticas de un report, que se leen
    // tolerantes en BaselineMetrics.FromStatistics).
    private static double? MetricCell(string[] fields, int index, int lineNumber, string line)
    {
        if (index >= fields.Length) return null;
        var cell = fields[index].Trim();
        if (cell.Length == 0) return null;

        if (!double.TryParse(cell.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            throw new FormatException($"Línea {lineNumber} del banco de pruebas malformada (métrica '{cell}'): '{line}'.");
        return value;
    }

    /// <summary>
    /// J2 (PLAN_SCORES_JERARQUICOS, cableado en la nocturna 93ª-quater): el GATE NORMATIVO del
    /// banco. Con false (default) las `violaciones_normativas` de un plano se LISTAN en el
    /// veredicto (informativo — el juez las ve, no tumban la corrida). Con true, un plano con
    /// violación normativa es REGRESIÓN por encima de su score («Normativa FILTRA», la decisión
    /// jerárquica prohíbe compensarla con promedio).
    ///
    /// ⚡ ENCENDIDO en la 93ª-septies (paso 2 del plan), ahora que SÍ hay detector normativo activo
    /// (Geom-hoja / `EnforceGeometryInsideSheet` adoptado en la 93ª-sexies): con el gate OFF era
    /// vacuo. Medida previa a encenderlo, que es la trampa de este paso —el gate solo debe ver lo
    /// CORREGIBLE, o el banco queda rojo permanente—: en la corrida de referencia
    /// `20260730_101244` hay **0 de 25 planos** con `violaciones_normativas` (y 0 en
    /// `20260730_094107`), así que el banco sigue VERDE con el gate ON (A/B medida: exit 0 en
    /// ambas). Lo inevitable ya sale como aviso `pro-fuera-de-hoja`, que no es violación.
    /// Sí las hay fuera del banco (Depósito `20260730_095028`: 2 planos — un `[duplicados]` y un
    /// `[fuera-de-hoja]`), y ahí el gate hará su trabajo: son defectos corregibles del generador.
    /// REVERT: false.
    /// </summary>
    public static bool EnforceNormativeGate = true;

    /// <summary>
    /// Compara los quality reports de una corrida contra el banco. Regresión = score por debajo
    /// del esperado O más errores/warnings que el máximo; mejora = algo mejor y nada peor.
    /// </summary>
    public static BaselineComparison Compare(
        IReadOnlyList<QualityBaselineEntry> baseline,
        IEnumerable<QualitySummaryEntry> corrida)
    {
        var byName = corrida
            .GroupBy(e => e.DrawingName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var results = new List<BaselineDrawingResult>();
        var missing = new List<string>();

        foreach (var expected in baseline)
        {
            if (!byName.TryGetValue(expected.DrawingName, out var actual))
            {
                missing.Add(expected.DrawingName);
                continue;
            }

            // Warnings GATING: sin los `pro-*` (plan "reglas profesionales", gate §10 —
            // "warnings nuevos permitidos si son PRO"): las observaciones de oficio informan,
            // nunca convierten una corrida en regresión. Su recuento viaja como métrica.
            var gatingWarnings = actual.WarningCount - actual.ProWarningCount;

            // J2: violaciones NORMATIVAS del plano (si el generador activó algún detector).
            var normative = actual.Statistics != null
                && actual.Statistics.TryGetValue("violaciones_normativas", out var vn)
                && !string.IsNullOrWhiteSpace(vn) ? vn : null;

            var worse = actual.Score < expected.ExpectedScore
                     || actual.ErrorCount > expected.MaxErrors
                     || gatingWarnings > expected.MaxWarnings
                     // J2: con el gate DURO activo, la violación normativa es fallo por encima
                     // del score («Normativa FILTRA» — no se compensa con promedio).
                     || (EnforceNormativeGate && normative != null);
            var better = actual.Score > expected.ExpectedScore
                      || actual.ErrorCount < expected.MaxErrors
                      || gatingWarnings < expected.MaxWarnings;

            // El veredicto depende SOLO de score/errores/warnings — las métricas de
            // presentación (45ª) se comparan aparte y son informativas.
            var verdict = worse ? BaselineVerdict.Regresion
                        : better ? BaselineVerdict.Mejora
                        : BaselineVerdict.Igual;

            results.Add(new BaselineDrawingResult(
                expected.DrawingName, verdict,
                expected.ExpectedScore, actual.Score,
                expected.MaxErrors, actual.ErrorCount,
                expected.MaxWarnings, gatingWarnings,
                ComputeMetricDeltas(expected.Metrics, BaselineMetrics.FromStatistics(actual.Statistics)),
                normative));
        }

        var known = baseline.Select(b => b.DrawingName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var extra = byName.Keys.Where(name => !known.Contains(name))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new BaselineComparison(results, missing, extra);
    }

    // Tolerancia de "se movió" para las métricas informativas: por debajo, ruido de redondeo del
    // propio formateo del report (los mm van a 1 decimal, los % a enteros) — no se muestra.
    private const double MetricDeltaTolerance = 0.05;

    // Deltas informativos entre las métricas del banco y las de la corrida. Una métrica solo
    // compara si AMBOS lados la tienen: banco antiguo (sin columnas) o corrida antigua (sin
    // estadísticas) → sin deltas, nunca un fallo.
    private static IReadOnlyList<MetricDelta>? ComputeMetricDeltas(BaselineMetrics? expected, BaselineMetrics actual)
    {
        if (expected == null) return null;

        var deltas = new List<MetricDelta>();
        void Check(string name, double? exp, double? act)
        {
            if (exp is double e && act is double a && Math.Abs(a - e) > MetricDeltaTolerance)
                deltas.Add(new MetricDelta(name, e, a));
        }

        Check("leader_media_mm", expected.LeaderMediaMm, actual.LeaderMediaMm);
        Check("alineacion_pct", expected.AlineacionPct, actual.AlineacionPct);
        Check("densidad_pct", expected.DensidadPct, actual.DensidadPct);
        Check("detalle_vistas", expected.DetalleVistas, actual.DetalleVistas);
        Check("detalle_migracion_pct", expected.DetalleMigracionPct, actual.DetalleMigracionPct);
        Check("pro_avisos", expected.ProAvisos, actual.ProAvisos);
        Check("cruces_aprox", expected.CrucesAprox, actual.CrucesAprox);
        Check("solapes_texto", expected.SolapesTexto, actual.SolapesTexto);

        return deltas.Count > 0 ? deltas : null;
    }
}
