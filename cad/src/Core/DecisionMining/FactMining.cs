using InventorDrawingAutomation.Core.Pke;

namespace InventorDrawingAutomation.Core.DecisionMining;

// ─────────────────────────────────────────────────────────────────────────────
//  MINERÍA DE HECHOS del analista (PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR §v4/E2,
//  92ª-octies). Vivía en Core/Pke; la revisión del usuario fijó LA FRONTERA:
//
//      «el PKE no decide, no mina y no promueve: entrega hechos trazables y se aparta»
//
//  Así que la minería vive AQUÍ, junto al resto del minado determinista
//  (DraftingPatternMiner, DimensionStrategyMiner): mismo oficio, mismos listones,
//  misma casa. La dependencia va en la dirección correcta — el núcleo consume los
//  hechos del PKE; ningún fichero de Core/Pke referencia políticas, score ni
//  generación. Movimiento SIN cambio funcional salvo lo que manda E1 (los niveles).
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Un patrón DESCUBIERTO sobre los hechos: la mayoría consistente de una
/// (familia, pregunta). Solo INFORMA — promoverlo a política exige el protocolo F15 (medida).
/// Es la forma final del conocimiento del PKE: sustituye al antiguo `Principle` (v4/E1 — el
/// conocimiento validado jamás nace de una respuesta única, solo de la minería).</summary>
public sealed record FactPattern(
    string Family, string QuestionId, string Answer,
    double Pct, int Support, double MeanConfidence,
    IReadOnlyList<string> SampleEvidence,
    string? PlanoType = null,  // null = patrón de familia entera; con valor = familia×tipo
    // MINEROS-ESTRATO (93ª-septies): tercer ámbito, el ESTRATO completo (nivel × tipo de pieza ×
    // complejidad). Null = los dos ámbitos de siempre, intactos.
    string? Stratum = null)
{
    public bool EsFino => Stratum != null;

    public string Summary() =>
        $"[{Stratum ?? Family + (PlanoType != null ? $"×{PlanoType}" : "")}] {QuestionId} = {Answer} " +
        $"({Pct:0}% de {Support}, confianza media {MeanConfidence:0.00})";

    /// <summary>v4/E1 — el enunciado del conocimiento VALIDADO que este patrón sostiene. Era el
    /// `Principle.FromPattern` del v2: se conserva la frase (es lo que se lee en los informes),
    /// desaparece el tipo (un nivel de más).</summary>
    public string Statement() =>
        $"En {Family}{(PlanoType != null ? $" ({PlanoType})" : "")}, " +
        $"el {Pct:0}% de {Support} planos responde «{Answer}» a {QuestionId}.";
}

/// <summary>
/// Minería sobre HECHOS del LLM. Umbral MÁS DURO que el minado determinista
/// (<see cref="MinSupport"/> = 20, «decenas de casos»): la fuente es más ruidosa y la doctrina
/// del plan manda — una sugerencia única de Claude jamás se convierte en conocimiento. Los
/// hechos inválidos (sin evidencia/confianza) se DESCARTAN antes de contar.
/// </summary>
public static class FactMiner
{
    /// <summary>«Decenas de casos»: por debajo, una (familia, pregunta) no generaliza.</summary>
    public const int MinSupport = 20;

    /// <summary>Consistencia mínima de la mayoría (mismo listón que los patrones de plan).</summary>
    public const double MinConsistencyPct = 75.0;

    public static IReadOnlyList<FactPattern> Mine(
        IReadOnlyList<LlmFact> facts, int minSupport = MinSupport,
        double minConsistencyPct = MinConsistencyPct,
        Func<LlmFact, string?>? stratumOf = null)
    {
        var patterns = new List<FactPattern>();
        var valid = Minables(facts);

        // Dos ámbitos (91ª-ter, orden del usuario): FAMILIA entera y FAMILIA×TIPO DE PLANO
        // (partición F25 — el criterio de fabricación no se diluye con el de conjunto/montaje).
        MineScope(patterns, valid, minSupport, minConsistencyPct, byType: false);
        MineScope(patterns, valid.Where(f => f.PlanoType != null).ToList(), minSupport, minConsistencyPct, byType: true);

        // MINEROS-ESTRATO (93ª-septies): TERCER ámbito, el estrato completo. Sin `stratumOf` no se
        // emite nada — los dos ámbitos previos quedan byte a byte iguales. ⚠️ Aquí el listón es el
        // duro del LLM (soporte 20), así que es esperable que muchos estratos NO lleguen: ese cero
        // es un resultado, no un fallo (los 541 hechos reparten poco por estrato).
        if (stratumOf != null)
            MineStratumScope(patterns, valid, minSupport, minConsistencyPct, stratumOf);

        return patterns;
    }

    private static void MineStratumScope(
        List<FactPattern> patterns, IReadOnlyList<LlmFact> valid,
        int minSupport, double minConsistencyPct, Func<LlmFact, string?> stratumOf)
    {
        foreach (var group in valid
                     .Select(f => (Fact: f, Key: stratumOf(f)))
                     .Where(x => !string.IsNullOrEmpty(x.Key))
                     .GroupBy(x => (Stratum: x.Key!, Question: x.Fact.QuestionId))
                     .OrderBy(g => g.Key.Stratum, StringComparer.Ordinal)
                     .ThenBy(g => g.Key.Question, StringComparer.OrdinalIgnoreCase))
        {
            var members = group.Select(x => x.Fact).ToList();
            if (members.Count < minSupport) continue;

            var winner = members
                .GroupBy(f => f.Answer, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .First();

            var pct = 100.0 * winner.Count() / members.Count;
            if (pct < minConsistencyPct) continue;

            patterns.Add(new FactPattern(
                members[0].Family, group.Key.Question, winner.Key, pct, members.Count,
                winner.Average(f => f.Confidence),
                winner.SelectMany(f => f.Evidence).Distinct(StringComparer.OrdinalIgnoreCase)
                      .OrderBy(e => e, StringComparer.OrdinalIgnoreCase).Take(5).ToList(),
                null, group.Key.Stratum));
        }
    }

    /// <summary>Los hechos que PUEDEN minar: válidos y no especulativos (v4/E1 — la Hypothesis
    /// dejó de ser un nivel y es el flag <c>Speculative</c>; se almacena y audita, jamás cuenta).</summary>
    private static List<LlmFact> Minables(IReadOnlyList<LlmFact> facts) =>
        facts.Where(f => f.IsValid && !f.Speculative).ToList();

    private static void MineScope(
        List<FactPattern> patterns, IReadOnlyList<LlmFact> valid,
        int minSupport, double minConsistencyPct, bool byType)
    {
        foreach (var group in valid
                     .GroupBy(f => (Family: f.Family, Question: f.QuestionId,
                                    Type: byType ? f.PlanoType : null))
                     .OrderBy(g => g.Key.Family, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(g => g.Key.Question, StringComparer.OrdinalIgnoreCase))
        {
            var members = group.ToList();
            if (members.Count < minSupport) continue;

            var winner = members
                .GroupBy(f => f.Answer, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .First();

            var pct = 100.0 * winner.Count() / members.Count;
            if (pct < minConsistencyPct) continue;

            patterns.Add(new FactPattern(
                group.Key.Family, group.Key.Question, winner.Key, pct, members.Count,
                winner.Average(f => f.Confidence),
                winner.SelectMany(f => f.Evidence).Distinct(StringComparer.OrdinalIgnoreCase)
                      .OrderBy(e => e, StringComparer.OrdinalIgnoreCase).Take(5).ToList(),
                group.Key.Type));
        }
    }

    /// <summary>Los hechos RECHAZADOS (la salvaguarda en acción — para el log de auditoría).</summary>
    public static IReadOnlyList<LlmFact> Rejected(IReadOnlyList<LlmFact> facts) =>
        facts.Where(f => !f.IsValid).ToList();

    /// <summary>v4/E1 — los ESPECULATIVOS (válidos pero marcados <c>Speculative</c>): almacenados
    /// y auditables, nunca minables. Que una especulación se repita no la asciende: subirla exige
    /// evidencia nueva del analista, no frecuencia.</summary>
    public static IReadOnlyList<LlmFact> Speculative(IReadOnlyList<LlmFact> facts) =>
        facts.Where(f => f.IsValid && f.Speculative).ToList();

    /// <summary>92ª — las DISTRIBUCIONES informativas: soporte y mayoría de cada (familia,
    /// pregunta[, tipo]) AUNQUE no alcancen el umbral. Solo INFORMAN, jamás promueven — existen
    /// para que un «0 promovibles» no esconda al candidato que está a 2 casos del listón
    /// (visto en el K3: repetidas-espejo 18/18 al 100% con soporte 18 &lt; 20).</summary>
    public static IReadOnlyList<FactDistribution> Distributions(
        IReadOnlyList<LlmFact> facts, int minSupport = 10)
    {
        var valid = Minables(facts);   // mismo criterio que Mine: lo especulativo no cuenta ni para el «casi»
        var result = new List<FactDistribution>();
        foreach (var byType in new[] { false, true })
        {
            var scope = byType ? valid.Where(f => f.PlanoType != null).ToList() : valid;
            foreach (var group in scope
                         .GroupBy(f => (f.Family, Question: f.QuestionId,
                                        Type: byType ? f.PlanoType : null))
                         .Where(g => g.Count() >= minSupport)
                         .OrderBy(g => g.Key.Family, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(g => g.Key.Question, StringComparer.OrdinalIgnoreCase))
            {
                var votes = group.GroupBy(f => f.Answer, StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(g => g.Count())
                    .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase).ToList();
                var n = group.Count();
                result.Add(new FactDistribution(
                    group.Key.Family, group.Key.Question, group.Key.Type, n,
                    votes[0].Key, votes[0].Count(), 100.0 * votes[0].Count() / n,
                    votes.Count > 1 ? $"{votes[1].Key} {votes[1].Count()}/{n}" : null));
            }
        }
        return result;
    }

    /// <summary>v4/E5 — SALUD del corpus: ¿se está entendiendo o solo clasificando? La revisión
    /// del usuario lo señaló con números (de 541 hechos, 0 con cadena causal). Se publica en cada
    /// minado; objetivo del próximo análisis ≥60%.</summary>
    public static CorpusHealth Health(IReadOnlyList<LlmFact> facts)
    {
        var valid = facts.Where(f => f.IsValid).ToList();
        if (valid.Count == 0) return new CorpusHealth(0, 0, 0, 0, 0);
        return new CorpusHealth(
            valid.Count,
            valid.Count(f => f.WhyChain is { Count: > 0 }),
            valid.Count(f => !string.IsNullOrWhiteSpace(f.Objective)),
            valid.Count(f => f.Speculative),
            valid.Count(f => f.Trace != null));
    }
}

/// <summary>v4/E5 — la foto de salud del corpus de hechos. Contadores crudos: los porcentajes
/// se derivan (nunca se guarda un porcentaje sin su denominador).</summary>
public sealed record CorpusHealth(int Valid, int WithWhy, int WithObjective, int Speculative, int WithTrace)
{
    public double WhyPct => Valid == 0 ? 0 : 100.0 * WithWhy / Valid;
    public double ObjectivePct => Valid == 0 ? 0 : 100.0 * WithObjective / Valid;

    /// <summary>El listón que fijó la revisión (§v4/E5) para el próximo análisis.</summary>
    public const double TargetPct = 60.0;

    public string Summary() =>
        $"Salud del corpus (v4/E5): {WithWhy}/{Valid} con cadena causal ({WhyPct:0}%), " +
        $"{WithObjective}/{Valid} con objetivo ({ObjectivePct:0}%), " +
        $"{Speculative} especulativo(s), {WithTrace} con traza — objetivo ≥{TargetPct:0}%.";
}

/// <summary>92ª — la distribución de una (familia, pregunta[, tipo]): el «casi» que la minería
/// con umbral no enseña. Informativa: la promoción sigue siendo <see cref="FactMiner.Mine"/>.</summary>
public sealed record FactDistribution(
    string Family, string QuestionId, string? PlanoType,
    int Support, string TopAnswer, int TopCount, double TopPct, string? RunnerUp)
{
    /// <summary>A cuántos casos de mayoría está del listón (0 = ya lo cumple o solo falta soporte).</summary>
    public bool NearMiss =>
        !(Support >= FactMiner.MinSupport && TopPct >= FactMiner.MinConsistencyPct) &&
        TopPct >= 60 && Support >= 10;

    public string Summary() =>
        $"[{Family}{(PlanoType != null ? $"×{PlanoType}" : "")}] {QuestionId}: " +
        $"{TopAnswer} {TopCount}/{Support} ({TopPct:0}%)" +
        (RunnerUp != null ? $" — 2º: {RunnerUp}" : "");
}
