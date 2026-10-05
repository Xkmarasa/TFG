using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Knowledge;

namespace InventorDrawingAutomation.Core.DecisionMining;

/// <summary>Un plano del dataset: sus decisiones, su familia y su NOMBRE (para la evidencia por
/// plano, EVOLUCION_IDES_REMANENTE §6 / I3). Name opcional por compatibilidad.</summary>
/// <param name="Stratum">MINEROS-ESTRATO (93ª-septies): el grupo homogéneo del plano (nivel, tipo de
/// pieza, complejidad…). Null = sin señal de estrato → el minero se comporta EXACTAMENTE como antes,
/// que es lo que mantiene compatibles los `politicas.json` ya escritos.</param>
public sealed record FamilyDecisionSet(
    string Family, DraftingDecisionSet Decisions, string Name = "", CorpusStratum? Stratum = null);

/// <summary>
/// PATTERN MINER (PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md Fase 3): busca automáticamente los
/// patrones estables en un DATASET de decisiones (Fase 2) y los generaliza en
/// <see cref="DraftingPattern"/>s con evidencia estadística. «No memoriza ejemplos, generaliza
/// conocimiento». Puro y determinista; el mismo espíritu de soporte mínimo que
/// <see cref="Core.Calibration.DecisionMiningEngine"/> (grupos pequeños no especulan).
///
/// v1 mina tres tipos con la señal disponible HOY en las decisiones (Fase 1):
///   • Selection: qué categoría domina cada tipo de geometría (¿los ⌀ son de fabricación?).
///   • View: en qué CLASE de vista cae cada tipo de geometría (taladros→detalle, alturas→ortho).
///   • Importance: qué fracción de cada categoría el delineante trata como crítica.
/// Cada tipo se mina en ámbito GLOBAL y por FAMILIA. Reference/Order quedan para cuando el
/// extractor tenga datum real (F3a) y orden con más señal que el proxy espacial.
/// </summary>
public static class DraftingPatternMiner
{
    /// <summary>Mínimo de observaciones para emitir un patrón (grupos pequeños no generalizan).</summary>
    public const int MinSupport = 8;

    /// <summary>Confianza mínima para que un patrón sea utilizable (por debajo, la decisión no es
    /// estable — Principio 1: el Virtual Drafter no aplicaría un patrón dudoso).</summary>
    public const double MinConfidence = 0.6;

    public static DraftingKnowledgeBase Mine(
        IReadOnlyList<FamilyDecisionSet> dataset, int minSupport = MinSupport)
    {
        var all = dataset.SelectMany(f => f.Decisions.Decisions.Select(d => (f.Family, f.Name, d))).ToList();
        var patterns = new List<DraftingPattern>();

        // ── Selection: categoría dominante por tipo de geometría ──
        MinePattern(patterns, DraftingPatternType.Selection, all, minSupport,
            keyOf: x => x.d.Geometry.ToString(),
            valueOf: x => "categoria=" + x.d.SemanticCategory);

        // ── View: clase de vista dominante por tipo de geometría ──
        MinePattern(patterns, DraftingPatternType.View, all, minSupport,
            keyOf: x => x.d.Geometry.ToString(),
            valueOf: x => "vista=" + x.d.ViewKind);

        // ── Importance: ¿crítica? dominante por categoría semántica ──
        MinePattern(patterns, DraftingPatternType.Importance, all, minSupport,
            keyOf: x => x.d.SemanticCategory.ToString(),
            valueOf: x => "importancia=" + x.d.Importance);

        // ── DOCUMENT patterns (PLAN_ACCION Fase 6): por FAMILIA, uso de isométrica y nº de
        // vistas típico — «las estructuras 95% tienen isométrica», «las placas nunca». Solo con
        // firma de documento presente en el set.
        MineDocumentPatterns(patterns, dataset, minSupport);

        return new DraftingKnowledgeBase(patterns);
    }

    private static void MineDocumentPatterns(
        List<DraftingPattern> sink, IReadOnlyList<FamilyDecisionSet> dataset, int minSupport)
    {
        var conDocumento = dataset.Where(f => f.Decisions.Document != null).ToList();

        // ── Ámbito FAMILIA: lo que existía antes, byte a byte igual ──
        foreach (var fam in conDocumento
                     .GroupBy(f => f.Family)
                     .Where(g => g.Count() >= minSupport)
                     .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
            EmitDocumentPatterns(sink, fam.ToList(), PatternScope.Family, fam.Key, null, 0, minSupport);

        // ── MINEROS-ESTRATO (93ª-septies): los MISMOS patrones a dos alcances más finos ──
        // Mismo patrón que ya funciona en `ViewRecipeMiner`: se emite TODO lo que tenga soporte, de
        // fino a general, y el consumidor coge el más específico y degrada solo. Nada se sustituye:
        // se AÑADE — así ningún consumidor se queda sin patrón y el comportamiento previo está
        // contenido. Sin estrato en el dataset, este bloque no emite nada.
        var conEstrato = conDocumento.Where(f => f.Stratum != null).ToList();
        if (conEstrato.Count == 0) return;

        var alcances = new (Func<FamilyDecisionSet, string?> Clave, int Especificidad)[]
        {
            // El más fino primero: familia × nivel × tipo de pieza × complejidad.
            (f => f.Stratum!.TipoPieza == null && f.Stratum!.Complejidad == null
                ? null
                : $"{f.Family}×{f.Stratum!.Nivel}×{f.Stratum!.TipoPieza ?? "*"}×{f.Stratum!.Complejidad ?? "*"}", 2),
            // …y el intermedio: familia × nivel (el alcance de las V-recetas v1).
            (f => $"{f.Family}×{f.Stratum!.Nivel}", 1),
        };

        foreach (var (clave, especificidad) in alcances)
            foreach (var grupo in conEstrato
                         .Select(f => (Set: f, Key: clave(f)))
                         .Where(x => x.Key != null)
                         .GroupBy(x => x.Key!, StringComparer.Ordinal)
                         .Where(g => g.Count() >= minSupport)
                         .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
                EmitDocumentPatterns(sink, grupo.Select(x => x.Set).ToList(),
                    PatternScope.Stratum, grupo.First().Set.Family, grupo.Key, especificidad, minSupport);
    }

    /// <summary>Los tres patrones de DOCUMENTO de un grupo de planos, sea el grupo una familia o un
    /// estrato fino. Una sola implementación: si la métrica se corrige, se corrige en los dos
    /// alcances a la vez (la lección de la legenda permutada del digest).</summary>
    private static void EmitDocumentPatterns(
        List<DraftingPattern> sink, IReadOnlyList<FamilyDecisionSet> grupo,
        PatternScope scope, string familia, string? estrato, int especificidad, int minSupport)
    {
        var docs = grupo.Select(f => f.Decisions.Document!).ToList();
        var evidence = grupo.Select(f => f.Name).Where(n => !string.IsNullOrEmpty(n))
            .Distinct().OrderBy(n => n, StringComparer.Ordinal).ToArray();
        var familias = new[] { familia };

        // Uso de isométrica: fracción de planos del grupo con iso.
        var isoRate = (double)docs.Count(d => d.HasIsometric) / docs.Count;
        var isoValue = isoRate >= 0.5 ? "iso=si" : "iso=no";
        var isoConfidence = Math.Max(isoRate, 1 - isoRate); // confianza de la mayoría
        if (isoConfidence >= MinConfidence)
            sink.Add(new DraftingPattern(
                DraftingPatternType.View, scope, "uso-isometrica", isoValue,
                isoConfidence, docs.Count(d => d.HasIsometric ? isoRate >= 0.5 : isoRate < 0.5),
                docs.Count, familias, evidence, estrato, especificidad));

        // Nº de vistas típico (mediana redondeada) del grupo.
        var median = Median(docs.Select(d => (double)d.ViewCount).ToList());
        sink.Add(new DraftingPattern(
            DraftingPatternType.View, scope, "numero-vistas",
            $"vistas={median:0}", 1.0, docs.Count, docs.Count, familias, evidence, estrato, especificidad));

        // Uso de SECCIÓN (90ª, cambio 3): señal REAL desde C2/E7 (el fingerprint tipifica
        // kSectionDrawingViewType). Mismo patrón que la iso.
        var sectionRate = (double)docs.Count(d => d.SectionCount > 0) / docs.Count;
        var sectionValue = sectionRate >= 0.5 ? "seccion=si" : "seccion=no";
        var sectionConfidence = Math.Max(sectionRate, 1 - sectionRate);
        if (sectionConfidence >= MinConfidence)
            sink.Add(new DraftingPattern(
                DraftingPatternType.View, scope, "uso-seccion", sectionValue,
                sectionConfidence, docs.Count(d => d.SectionCount > 0 ? sectionRate >= 0.5 : sectionRate < 0.5),
                docs.Count, familias, evidence, estrato, especificidad));
    }

    /// <summary>
    /// EL CRITERIO DE ACEPTACIÓN, ejecutable: ¿algún patrón de estrato dice algo DISTINTO de lo que
    /// dice su familia? Cada uno de esos es criterio que la mezcla escondía. Si la lista sale vacía,
    /// el resultado también es válido —«estratificar aquí no revela nada»— y queda con su número.
    /// </summary>
    public static IReadOnlyList<(DraftingPattern Fino, DraftingPattern DeFamilia)> Contradicciones(
        DraftingKnowledgeBase kb)
    {
        // ⚠️ La clave lleva el TIPO además de familia y antecedente: el mismo `Key` («Angular»,
        // «Linear»…) existe en Selection, View e Importance a la vez, y un `ToDictionary` sin el tipo
        // revienta con «same key» (pasó en la primera ejecución sobre los 227). Ante empate dentro
        // del mismo tipo, gana el de más soporte — determinista.
        var porFamilia = kb.Patterns
            .Where(p => p.Scope == PatternScope.Family)
            .GroupBy(p => $"{p.Type}|{p.Families.FirstOrDefault()}|{p.Key}", StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(p => p.Support).ThenBy(p => p.Value, StringComparer.Ordinal).First(),
                StringComparer.Ordinal);

        var resultado = new List<(DraftingPattern, DraftingPattern)>();
        foreach (var fino in kb.Patterns.Where(p => p.EsFino)
                     .OrderByDescending(p => p.Especificidad).ThenBy(p => p.Stratum, StringComparer.Ordinal))
            if (porFamilia.TryGetValue($"{fino.Type}|{fino.Families.FirstOrDefault()}|{fino.Key}", out var general) &&
                !string.Equals(fino.Value, general.Value, StringComparison.OrdinalIgnoreCase))
                resultado.Add((fino, general));

        return resultado;
    }

    private static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0) return 0;
        var sorted = values.OrderBy(v => v).ToList();
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2.0;
    }

    // Para cada clave (antecedente), el VALOR más frecuente se convierte en patrón si supera el
    // soporte y la confianza mínimos. Se emite en GLOBAL y, por separado, dentro de cada familia
    // con soporte suficiente (ámbito Family) — un criterio que solo vale para Placas no se dispara
    // como universal (PLAN v2 §9 riesgo 3).
    private static void MinePattern(
        List<DraftingPattern> sink, DraftingPatternType type,
        IReadOnlyList<(string Family, string Name, DraftingDecision d)> all, int minSupport,
        Func<(string Family, string Name, DraftingDecision d), string> keyOf,
        Func<(string Family, string Name, DraftingDecision d), string> valueOf)
    {
        AddDominant(sink, type, PatternScope.Global, all, minSupport, keyOf, valueOf, family: null);
        foreach (var fam in all.GroupBy(x => x.Family).Where(g => g.Count() >= minSupport))
            AddDominant(sink, type, PatternScope.Family, fam.ToList(), minSupport, keyOf, valueOf, fam.Key);
    }

    private static void AddDominant(
        List<DraftingPattern> sink, DraftingPatternType type, PatternScope scope,
        IReadOnlyList<(string Family, string Name, DraftingDecision d)> rows, int minSupport,
        Func<(string Family, string Name, DraftingDecision d), string> keyOf,
        Func<(string Family, string Name, DraftingDecision d), string> valueOf, string? family)
    {
        foreach (var byKey in rows.GroupBy(keyOf).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var support = byKey.Count();
            if (support < minSupport) continue;

            var top = byKey.GroupBy(valueOf)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                .First();
            var confidence = (double)top.Count() / support;
            if (confidence < MinConfidence) continue;

            var families = family != null
                ? new[] { family }
                : byKey.Select(x => x.Family).Distinct().OrderBy(f => f, StringComparer.Ordinal).ToArray();
            // Evidencia por PLANO (I3): los nombres distintos que sostienen el valor dominante.
            var evidence = top.Select(x => x.Name).Where(n => !string.IsNullOrEmpty(n))
                .Distinct().OrderBy(n => n, StringComparer.Ordinal).ToArray();

            sink.Add(new DraftingPattern(
                type, scope, byKey.Key, top.Key, confidence, top.Count(), support, families, evidence));
        }
    }
}
