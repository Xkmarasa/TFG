namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>Ámbito de un patrón (PLAN v2 §9 riesgo 3): un criterio puede ser universal o valer
/// solo dentro de una familia/cliente/proyecto. v1 cubría Global y Familia (la señal disponible);
/// <see cref="Stratum"/> lo añade la 93ª-septies (MINEROS-ESTRATO) porque el minado estratificado
/// DEMOSTRÓ que la familia sola MEZCLA criterios: la misma chapa simple lleva 1-2 vistas en
/// Estructuras y 3-4 en Tolvas, y dentro de Estructuras la complejidad vuelve a partirlo.</summary>
public enum PatternScope { Global, Family, Stratum }

/// <summary>Tipo de decisión que el patrón generaliza (PLAN v2 Fase 3, campo Type).</summary>
public enum DraftingPatternType { Selection, View, Grouping, Order, Reference, Importance }

/// <summary>
/// UN patrón de conocimiento aprendido (PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md Fase 3/4):
/// «no memoriza ejemplos, generaliza conocimiento». Responde a una regla de oficio con su
/// EVIDENCIA — cuántas veces se observó, en qué fracción de los casos aplicables (confianza), en
/// qué familias. Ejemplo del plan: «183 veces, las placas se acotan desde cara mecanizada».
/// </summary>
public sealed record DraftingPattern(
    DraftingPatternType Type,
    PatternScope Scope,
    string Key,            // el antecedente (p.ej. "Placa|Diameter" o "Placa")
    string Value,          // la decisión típica (p.ej. "vista=Superior", "categoria=Manufacturing")
    double Confidence,     // fracción de los casos aplicables que toman esta decisión (0-1)
    int Occurrences,       // nº de veces observada
    int Support,           // nº de casos aplicables (denominador de la confianza)
    IReadOnlyList<string> Families,
    // Evidencia por PLANO (EVOLUCION_IDES_REMANENTE §6 / I3): nombres de los planos que sostienen
    // el patrón. Opcional (vacío) por compatibilidad con el miner sin nombres.
    IReadOnlyList<string>? Evidence = null,
    // ESTRATO (93ª-septies, MINEROS-ESTRATO): la clave del grupo homogéneo dentro del que este
    // patrón vale, cuando es más fino que la familia. Null = patrón Global o de Familia, es decir
    // TODO lo que existía antes → compatibilidad exacta con los `politicas.json` ya escritos.
    string? Stratum = null,
    // Cuántos ejes del estrato están resueltos: el orden en el que un consumidor prueba los
    // patrones (del más específico al más general), igual que hace `ViewRecipeStrategy`.
    int Especificidad = 0)
{
    public IReadOnlyList<string> EvidencePlans => Evidence ?? Array.Empty<string>();

    /// <summary>¿Es un patrón de estrato FINO (más específico que la familia)?</summary>
    public bool EsFino => Scope == PatternScope.Stratum && Stratum != null;

    public string Summary() =>
        $"[{Type}/{Scope}] {Key} → {Value} " +
        $"(confianza {Confidence:P0}, {Occurrences}/{Support} casos" +
        (Stratum != null ? $", estrato: {Stratum}" : "") +
        (Families.Count > 0 ? $", familias: {string.Join(",", Families)}" : "") +
        (EvidencePlans.Count > 0 ? $", {EvidencePlans.Count} plano(s) de evidencia" : "") + ")";
}

/// <summary>
/// La BASE DE CONOCIMIENTO del delineante (Fase 4): «nuevo núcleo del sistema». Colección de
/// patrones con acceso por tipo/ámbito; el sustrato que consumirá el Virtual Drafter (Fase 5,
/// gated a que el dataset exista). Inmutable y pura.
/// </summary>
public sealed record DraftingKnowledgeBase(IReadOnlyList<DraftingPattern> Patterns)
{
    public static readonly DraftingKnowledgeBase Empty = new(Array.Empty<DraftingPattern>());

    /// <summary>Patrones de un tipo, más fiables primero (el Virtual Drafter aplica el de mayor
    /// confianza que case; por debajo de un umbral no decide — Principio 1: nunca «porque sí»).</summary>
    public IReadOnlyList<DraftingPattern> OfType(DraftingPatternType type) =>
        Patterns.Where(p => p.Type == type)
            .OrderByDescending(p => p.Confidence).ThenByDescending(p => p.Occurrences).ToList();

    public string ToText(int top = 20) =>
        Patterns.Count == 0
            ? "Base de conocimiento vacía (sin dataset de decisiones minado)."
            : $"Base de conocimiento: {Patterns.Count} patrón(es).\n" +
              string.Join("\n", Patterns
                  .OrderByDescending(p => p.Occurrences).Take(top).Select(p => "- " + p.Summary()));
}
