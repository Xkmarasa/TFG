namespace InventorDrawingAutomation.Core.Pke;

// ─────────────────────────────────────────────────────────────────────────────
//  PKE v3/D5 (92ª-bis) — KNOWLEDGE GRAPH del criterio del delineante: no un
//  almacén de respuestas de un LLM sino una representación EXPLÍCITA del
//  razonamiento — nodos (plano, familia, decisión, motivo, objetivo…) y
//  relaciones tipadas. Las reglas emergen de RUTAS repetidas del grafo
//  («pieza → usa-referencia → cara-izquierda → porque → superficie mecanizada →
//  objetivo → minimizar-tolerancias»), no de la intuición. PURO: se construye
//  DESDE los hechos; crece con WhyChain (C6) y Objective (D1).
//
//  ⏸ APARCADO por la revisión v4/E4 (92ª-octies), y la objeción se acepta entera:
//  modelar conocimiento que aún NO es estable cristaliza los errores. El código
//  queda construido, testeado y CONGELADO — no alimenta decisiones, no se amplía
//  y no se documenta como activo. Disparador explícito para retomarlo (los tres a
//  la vez): ≥1.000 casos analizados · ≥10.000 hechos válidos · ≥1 patrón promovido
//  CON medida. Mientras tanto la relación causal vive en el propio hecho (WhyChain),
//  que basta para minar y no obliga a mantener un modelo aparte.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Un nodo del grafo. `Kind`: plano · familia · tipo · decision (una respuesta
/// canónica a una pregunta) · motivo (eslabón de WhyChain) · objetivo · evidencia.</summary>
public sealed record KnowledgeNode(string Id, string Kind, string Label);

/// <summary>Una arista tipada. `Relation`: vocabulario de <see cref="KnowledgeRelations"/>.</summary>
public sealed record KnowledgeEdge(string From, string Relation, string To);

/// <summary>El vocabulario canónico de relaciones (cerrado a propósito — una relación nueva
/// es una decisión de diseño, no un string libre).</summary>
public static class KnowledgeRelations
{
    public const string PerteneceA = "pertenece-a";       // plano → familia
    public const string EsTipo = "es-tipo";               // plano → fabricacion/conjunto-montaje
    public const string TieneEstrategia = "tiene-estrategia"; // plano → decision (estrategia)
    public const string UsaReferencia = "usa-referencia"; // plano → decision (referencia/datum)
    public const string Responde = "responde";            // plano → decision (resto de preguntas)
    public const string Porque = "porque";                // decision → motivo → motivo…
    public const string Objetivo = "objetivo";            // decision → objetivo (el «para qué»)
    public const string SoportadoPor = "soportado-por";   // decision → evidencia citada
}

/// <summary>El grafo completo (serializable a JSON tal cual).</summary>
public sealed record KnowledgeGraph(
    IReadOnlyList<KnowledgeNode> Nodes,
    IReadOnlyList<KnowledgeEdge> Edges)
{
    /// <summary>Construcción PURA desde los hechos: entran todos los VÁLIDOS (el contrato ya
    /// rechaza el nivel Validated, que no es un hecho). Los ESPECULATIVOS sí entran — el grafo
    /// representa el razonamiento completo y la minería ya los excluye de la promoción.</summary>
    public static KnowledgeGraph FromFacts(IReadOnlyList<LlmFact> facts)
    {
        var nodes = new Dictionary<string, KnowledgeNode>(StringComparer.OrdinalIgnoreCase);
        var edges = new HashSet<(string, string, string)>();

        string Node(string kind, string label)
        {
            var id = $"{kind}:{label.Trim().ToLowerInvariant()}";
            nodes.TryAdd(id, new KnowledgeNode(id, kind, label.Trim()));
            return id;
        }
        void Edge(string from, string relation, string to) => edges.Add((from, relation, to));

        foreach (var f in facts.Where(f => f.IsValid))
        {
            var plano = Node("plano", f.PlanoId);
            var familia = Node("familia", f.Family);
            Edge(plano, KnowledgeRelations.PerteneceA, familia);
            if (f.PlanoType != null)
                Edge(plano, KnowledgeRelations.EsTipo, Node("tipo", f.PlanoType));

            // La DECISIÓN: la respuesta canónica anclada a su pregunta (nodo compartido entre
            // planos — ahí está la gracia: los caminos repetidos se ven al converger).
            var decision = Node("decision", $"{f.QuestionId}={f.Answer}");
            var relacion = f.QuestionId switch
            {
                var q when q.StartsWith("estrategia-acotacion") || q.StartsWith("b1") =>
                    KnowledgeRelations.TieneEstrategia,
                var q when q.StartsWith("referencias-principales") || q.StartsWith("a1") || q.StartsWith("a2") =>
                    KnowledgeRelations.UsaReferencia,
                _ => KnowledgeRelations.Responde,
            };
            Edge(plano, relacion, decision);

            // C6 — la cadena de motivos: decision → porque → motivo1 → porque → motivo2…
            var previo = decision;
            foreach (var motivo in f.WhyChain ?? Array.Empty<string>())
            {
                var m = Node("motivo", motivo);
                Edge(previo, KnowledgeRelations.Porque, m);
                previo = m;
            }

            // D1 — el objetivo (el «para qué», lo más generalizable).
            if (!string.IsNullOrWhiteSpace(f.Objective))
                Edge(decision, KnowledgeRelations.Objetivo, Node("objetivo", f.Objective!));

            // La evidencia citada (dedupe natural: las evidencias iguales convergen).
            foreach (var ev in f.Evidence)
                Edge(decision, KnowledgeRelations.SoportadoPor, Node("evidencia", ev));
        }

        return new KnowledgeGraph(
            nodes.Values.OrderBy(n => n.Id, StringComparer.Ordinal).ToList(),
            edges.Select(e => new KnowledgeEdge(e.Item1, e.Item2, e.Item3))
                 .OrderBy(e => e.From, StringComparer.Ordinal)
                 .ThenBy(e => e.Relation, StringComparer.Ordinal)
                 .ThenBy(e => e.To, StringComparer.Ordinal).ToList());
    }

    /// <summary>Los caminos decisión→objetivo más repetidos: el germen de las reglas que
    /// emergen del grafo (informativo — la promoción sigue siendo minería + F15).</summary>
    public IReadOnlyList<string> TopDecisionPaths(int top = 10)
    {
        var entradas = Edges.Where(e => e.Relation is KnowledgeRelations.TieneEstrategia
                                     or KnowledgeRelations.UsaReferencia
                                     or KnowledgeRelations.Responde)
            .GroupBy(e => e.To)
            .OrderByDescending(g => g.Count())
            .Take(top);
        var byId = Nodes.ToDictionary(n => n.Id, StringComparer.OrdinalIgnoreCase);
        return entradas.Select(g =>
        {
            var salientes = Edges.Where(e => e.From == g.Key &&
                    (e.Relation == KnowledgeRelations.Porque || e.Relation == KnowledgeRelations.Objetivo))
                .Select(e => $"{e.Relation}→{byId[e.To].Label}").Distinct().ToList();
            return $"{byId[g.Key].Label} ×{g.Count()}" +
                   (salientes.Count > 0 ? $" [{string.Join("; ", salientes)}]" : "");
        }).ToList();
    }
}
