using System.Globalization;
using System.Text;
using InventorDrawingAutomation.Core.BehaviourQA;

namespace InventorDrawingAutomation.Core.Quality;

/// <summary>Veredicto de UN eje del Behaviour contra su línea base.</summary>
public sealed record BehaviourAxisVerdict(string Axis, double? Baseline, double? Actual, bool Gating)
{
    /// <summary>Caída en puntos respecto a la base; null si falta alguno de los dos lados.</summary>
    public double? Drop => Baseline is double b && Actual is double a ? b - a : null;

    /// <summary>
    /// Regresión = el eje GATEA, hay medida en los dos lados y la caída supera la tolerancia.
    /// Un eje sin medida en cualquiera de los dos lados **no** es regresión: null ≠ 0, la misma
    /// doctrina con que el juez omite el eje `semántica` cuando ningún lado tiene señal.
    /// </summary>
    public bool IsRegression(double tolerancePoints) =>
        Gating && Drop is double d && d > tolerancePoints;

    public string Describe(double tolerancePoints) =>
        Baseline is null || Actual is null
            ? $"{Axis}: sin medida en {(Baseline is null ? "la base" : "la corrida")} — no gatea"
            : $"{Axis}: {Actual:0} vs base {Baseline:0} ({(Drop!.Value >= 0 ? "−" : "+")}{Math.Abs(Drop.Value):0})" +
              (Gating ? (IsRegression(tolerancePoints) ? "  ⛔ REGRESIÓN" : "  ok") : "  (informativo)");
}

/// <summary>Resultado completo del gate de comportamiento para un ámbito (proyecto).</summary>
public sealed record BehaviourGateResult(string Scope, IReadOnlyList<BehaviourAxisVerdict> Axes, double Tolerance)
{
    public IReadOnlyList<BehaviourAxisVerdict> Regressions =>
        Axes.Where(a => a.IsRegression(Tolerance)).ToList();

    /// <summary>Pasa si ningún eje GATEANTE cae más allá de la tolerancia.</summary>
    public bool Passed => Regressions.Count == 0;

    public string ToText()
    {
        var sb = new StringBuilder();
        sb.AppendLine(BehaviourBaseline.EnforceBehaviourGate
            ? $"GATE DE COMPORTAMIENTO ({Scope}, ACTIVO, tolerancia {Tolerance:0} pto): " +
              (Passed ? "OK — ningún eje gateante regresa." : $"⛔ {Regressions.Count} eje(s) por debajo de la base.")
            : $"GATE DE COMPORTAMIENTO ({Scope}, informativo, tolerancia {Tolerance:0} pto): " +
              (Passed ? "sin regresión." : $"{Regressions.Count} eje(s) regresan — NO gatea (flag OFF)."));
        foreach (var a in Axes) sb.AppendLine($"- {a.Describe(Tolerance)}");
        return sb.ToString();
    }
}

/// <summary>
/// GATE DE COMPORTAMIENTO (R1 de la auditoría 94ª; cierra el hallazgo **F-01 `SCORE CONTAMINATION`**).
///
/// ⭐ **Por qué existe.** El banco —el único juez que GATEA— decide por score, errores/warnings y
/// violaciones normativas. El Behaviour, que es el que mide si el plano se PARECE al del delineante,
/// era explícitamente informativo. Consecuencia medida **dos veces**: un cambio puede subir el score y
/// alejar del delineante, y el gate lo aprueba.
///
/// | A/B | Score | Behaviour | ¿La cazaba el gate? |
/// |---|---|---|---|
/// | `EnableRecipeBudget` (93ª-septies) | 96,0 → 96,2 | 83 → 80 (Document 77→**71**, Layout 88→**84**) | no |
/// | `EnableMinimalViewStart`/E9 (94ª) | 96,05 → **96,45** | 83 → 76 (Document 77→**74**, Layout 88→**73**) | no |
///
/// Las dos se revirtieron por LECTURA HUMANA. Causa raíz medida: el motor hace DE MENOS que el
/// delineante (3,5 cotas vs 8,3) ⇒ **quitar información SUBE el score**.
///
/// **Qué hace y qué NO hace.** Es una **NO-REGRESIÓN**, exactamente el patrón con que J2 metió las
/// violaciones normativas: impide que una mejora de score compre una regresión de estilo.
/// ⛔ **NO** convierte el Behaviour en objetivo a maximizar — sería el error simétrico, porque el
/// corpus mezcla estilos, épocas y delineantes.
///
/// **Qué ejes gatean y por qué.** Solo **Document** y **Layout**: son los dos que se movieron en
/// negativo en las dos A/B. `Drafting` NO gatea —en la A/B del presupuesto incluso SUBIÓ (85→86)—, y
/// el global tampoco: promediar diluye justo la señal que interesa. Es una decisión con medida detrás,
/// no una preferencia.
/// </summary>
public static class BehaviourBaseline
{
    /// <summary>
    /// ✅ **ACTIVADO en la 94ª (R1)**, con su criterio de aceptación cumplido **sin gastar una sola
    /// corrida** — los datos ya estaban en `output/` y el veredicto se midió contra las tres:
    ///
    /// | Corrida | Qué es | Document | Layout | Exit | Esperado |
    /// |---|---|---|---|---|---|
    /// | `20260730_102224` | REFERENCIA | 77 = base | 88 = base | **0** | aceptar ✓ |
    /// | `20260730_122449` | `EnableRecipeBudget` (score 96,0→96,2) | **71** (−6) | **84** (−4) | **3** | rechazar ✓ |
    /// | `20260730_142851` | E9 (score 96,05→**96,45**) | **74** (−3) | **73** (−15) | **3** | rechazar ✓ |
    ///
    /// Las dos que rechaza son las dos A/B que el banco habría aprobado y que se revirtieron por
    /// lectura HUMANA. En la del presupuesto, `Drafting` incluso SUBIÓ (85→86) y el gate **no** lo
    /// cuenta como regresión: por eso gatean Document y Layout y no la media global.
    ///
    /// **No cambia la salida de ningún plano** — cambia el veredicto de `--comparar-decisiones`
    /// (exit **3**: ni 1, que ya significa discrepancia del cotejo, ni 2, que es error de uso).
    /// REVERT: `false` (el gate vuelve a solo informar).
    /// </summary>
    public static bool EnforceBehaviourGate = true;

    /// <summary>
    /// Tolerancia en PUNTOS de porcentaje. Arranca en 1 porque ése es el ruido conocido: al corregir
    /// el eje `semántica` en la 93ª-septies los históricos se movieron ~1 punto sobre los MISMOS
    /// datos. Por debajo de eso no se distingue señal de método.
    /// </summary>
    public static double TolerancePoints = 1.0;

    public const string CsvHeader = "Ambito;Behaviour;Document;Drafting;Layout";

    /// <summary>Ejes que GATEAN (ver el porqué en el resumen de la clase).</summary>
    public static readonly IReadOnlyList<string> GatingAxes = new[] { "Document", "Layout" };

    /// <summary>CSV de la línea base, decimales con PUNTO (fichero VERSIONADO: su diff documenta
    /// expectativas — con la cultura de la máquina, un regenerado en otro equipo cambiaría todo).</summary>
    public static string BuildCsv(IEnumerable<(string Scope, BehaviourScore Score)> entries)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CsvHeader);
        foreach (var (scope, s) in entries.OrderBy(e => e.Scope, StringComparer.OrdinalIgnoreCase))
            sb.AppendLine(string.Join(";", scope, N(s.OverallPct), N(s.DocumentPct), N(s.DraftingPct), N(s.LayoutPct)));
        return sb.ToString();

        static string N(double? v) => v is double d ? d.ToString("0.##", CultureInfo.InvariantCulture) : "";
    }

    /// <summary>Lee el CSV. Celda vacía = eje sin medida (null), que NO es 0.</summary>
    public static IReadOnlyDictionary<string, BehaviourScore> ParseCsv(string csv)
    {
        var result = new Dictionary<string, BehaviourScore>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(csv)) return result;

        foreach (var line in csv.Split('\n'))
        {
            var l = line.Trim('\r', ' ', '\t');
            if (l.Length == 0 || l.StartsWith("Ambito", StringComparison.OrdinalIgnoreCase)) continue;
            var c = l.Split(';');
            if (c.Length < 5) continue;
            result[c[0].Trim()] = new BehaviourScore(P(c[2]), P(c[3]), P(c[4]));
        }
        return result;

        static double? P(string s)
        {
            s = s.Trim();
            if (s.Length == 0) return null;
            return double.TryParse(s.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var v)
                ? v : (double?)null;
        }
    }

    /// <summary>Compara el Behaviour de una corrida contra su línea base.</summary>
    public static BehaviourGateResult Compare(string scope, BehaviourScore? baseline, BehaviourScore actual)
    {
        var axes = new List<BehaviourAxisVerdict>
        {
            new("Document", baseline?.DocumentPct, actual.DocumentPct, GatingAxes.Contains("Document")),
            new("Layout",   baseline?.LayoutPct,   actual.LayoutPct,   GatingAxes.Contains("Layout")),
            new("Drafting", baseline?.DraftingPct, actual.DraftingPct, false),
            new("Behaviour (global)", baseline is null ? null : baseline.OverallPct, actual.OverallPct, false),
        };
        return new BehaviourGateResult(scope, axes, TolerancePoints);
    }
}
