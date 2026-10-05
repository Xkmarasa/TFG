using InventorDrawingAutomation.Core.DecisionMining;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>
/// LA ESTRATEGIA de una familia (PLAN v3 «Delineante Virtual» FASE 3: «en lugar de almacenar
/// únicamente métricas debe almacenar estrategias»): cómo documenta el delineante esa familia —
/// si lleva isométrica, cuántas vistas, desde qué datum prefiere medir y en qué secuencia acota.
/// Campos null/vacíos = «el conocimiento no manda ahí» (Principio 1: nunca se inventa).
/// </summary>
public sealed record ProfessionalStrategy(
    string Family,
    bool? UsesIsometric,                                   // de la política Document «uso-isometrica»
    int? RecommendedViewCount,                             // de la política Document «numero-vistas»
    string? PreferredDatum,                                // datum mayoritario observado (cara-…)
    IReadOnlyList<DimensionClassification> Sequence,       // secuencia de acotación (F6)
    double SequenceConfidence,
    int Support,
    IReadOnlyList<string> Evidence)
{
    public string Summary() =>
        $"[{Family}] " +
        (UsesIsometric is { } iso ? $"iso={(iso ? "sí" : "no")}; " : "") +
        (RecommendedViewCount is { } v ? $"{v} vista(s); " : "") +
        (PreferredDatum is { } d ? $"datum {d}; " : "") +
        (Sequence.Count > 0
            ? $"orden {string.Join(" → ", Sequence)} ({SequenceConfidence:P0})"
            : "sin secuencia minada") +
        $" [{Support} plano(s)]";
}

/// <summary>
/// BIBLIOTECA DE ESTRATEGIAS DEL DELINEANTE (PLAN v3 FASE 3, ProfessionalStrategyLibrary): la
/// evolución de la biblioteca de referencias — «eso representa una estrategia, no un plano».
/// Compone conocimiento YA minado (políticas de documento + secuencias del
/// <see cref="DimensionStrategyMiner"/> + datum mayoritario del dataset); no re-mina nada.
/// Inmutable, pura, consultable por familia.
/// </summary>
public sealed record ProfessionalStrategyLibrary(IReadOnlyList<ProfessionalStrategy> Strategies)
{
    public static readonly ProfessionalStrategyLibrary Empty = new(Array.Empty<ProfessionalStrategy>());

    public ProfessionalStrategy? OfFamily(string family) =>
        Strategies.FirstOrDefault(s => string.Equals(s.Family, family, StringComparison.OrdinalIgnoreCase));

    public string ToText() =>
        Strategies.Count == 0
            ? "Biblioteca de estrategias vacía (sin dataset minado)."
            : $"Biblioteca de estrategias: {Strategies.Count} familia(s).\n" +
              string.Join("\n", Strategies.Select(s => "- " + s.Summary()));

    /// <summary>Construye la biblioteca desde el conocimiento existente. El datum preferido es el
    /// mayoritario entre las decisiones de la familia con señal (null si ninguna la tiene).</summary>
    public static ProfessionalStrategyLibrary Build(
        PolicyRepository policies,
        IReadOnlyList<FamilyDecisionSet> dataset)
    {
        var sequences = DimensionStrategyMiner.Mine(dataset)
            .ToDictionary(s => s.Family, StringComparer.OrdinalIgnoreCase);

        var strategies = new List<ProfessionalStrategy>();
        foreach (var familyGroup in dataset
                     .GroupBy(f => f.Family, StringComparer.OrdinalIgnoreCase)
                     .OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var family = familyGroup.Key;
            var context = $"Familia={family}";

            bool? iso = null;
            if (policies.Resolve(PolicyDomain.Document, "uso-isometrica", context) is { } isoP)
                iso = isoP.Decision.Contains("si", StringComparison.OrdinalIgnoreCase);

            int? views = null;
            if (policies.Resolve(PolicyDomain.Document, "numero-vistas", context) is { } vP)
            {
                var eq = vP.Decision.IndexOf('=');
                if (eq >= 0 && int.TryParse(vP.Decision[(eq + 1)..].Trim(), out var n) && n > 0)
                    views = n;
            }

            // Datum mayoritario (solo decisiones CON señal de datum; sin señal no se inventa).
            var datums = familyGroup
                .SelectMany(f => f.Decisions.Decisions)
                .Where(d => d.ReferenceGeometry != null)
                .GroupBy(d => d.ReferenceGeometry!)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                .ToList();
            var preferredDatum = datums.Count > 0 ? datums[0].Key : null;

            var seq = sequences.TryGetValue(family, out var s) ? s : null;
            strategies.Add(new ProfessionalStrategy(
                Family: family,
                UsesIsometric: iso,
                RecommendedViewCount: views,
                PreferredDatum: preferredDatum,
                Sequence: seq?.Sequence ?? Array.Empty<DimensionClassification>(),
                SequenceConfidence: seq?.Confidence ?? 0,
                Support: familyGroup.Count(),
                Evidence: familyGroup.Select(f => f.Name).Where(n => n.Length > 0).ToList()));
        }
        return new ProfessionalStrategyLibrary(strategies);
    }
}
