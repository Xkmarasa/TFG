namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Tipo de relación descubierta entre dos o más cotas del MISMO plano (pla_sematica.md §7,
/// Fase 3). Hoy solo existe <see cref="RepeatedPattern"/>: es la única relación que se puede
/// justificar con la señal ya disponible en <see cref="DimensionMetadata"/> (Name+Classification,
/// sin geometría). El resto de ejemplos del plan ("esta placa soporta este perfil", "estas caras
/// forman una unión") exigen geometría 3D de ensamblaje — ese dominio ya lo cubre
/// <c>SemanticBridge.ContactDetector</c> (Core/Layout) y no se duplica aquí.
/// </summary>
public enum SemanticRelationshipKind
{
    /// <summary>Dos o más cotas con el mismo texto Y la misma clasificación básica — candidatas
    /// a ser el mismo rasgo repetido (p.ej. varios agujeros ⌀9 idénticos). Concepto hermano del
    /// QA <c>CrossViewValueDuplicates</c> (que las marca como posible redundancia ENTRE vistas);
    /// aquí el objetivo es el contrario: AGRUPARLAS para que el futuro Planner las trate como
    /// bloque en vez de competir una a una por espacio (plan §8, ejemplo "Pattern").</summary>
    RepeatedPattern,
}

/// <summary>Un grupo de cotas relacionadas — índices sobre la lista de entrada, en el orden en
/// que aparecen (determinista: mismo plano → mismo resultado, sin depender de orden de hash).</summary>
public sealed record SemanticRelationship(
    SemanticRelationshipKind Kind,
    IReadOnlyList<int> DimensionIndices,
    string Reason);

/// <summary>
/// Motor de RELACIONES semánticas (pla_sematica.md Fase 3): opera sobre la lista completa de
/// cotas de un plano — a diferencia de <see cref="IDimensionSemanticClassifier"/>, que clasifica
/// una cota AISLADA (SRP: uno decide por cota, el otro descubre patrones ENTRE cotas). Puro y
/// determinista: mismas cotas de entrada → mismos grupos. No modifica <see cref="DimensionMetadata"/>
/// ni <see cref="DimensionSemanticInfo"/> — el resultado es información adicional para que un
/// futuro Planner (Fase 5) decida (p.ej. agrupar, mostrar cantidad, evitar acotar cada miembro).
/// </summary>
public static class SemanticRelationshipEngine
{
    /// <summary>Un grupo de 1 sola cota no es un patrón — hacen falta al menos 2 repeticiones.</summary>
    public const int MinGroupSize = 2;

    public static IReadOnlyList<SemanticRelationship> Discover(IReadOnlyList<DimensionMetadata> dimensions)
    {
        var firstIndexByKey = new Dictionary<(string Name, DimensionClassification Classification), int>();
        var indicesByKey = new Dictionary<(string Name, DimensionClassification Classification), List<int>>();

        for (var i = 0; i < dimensions.Count; i++)
        {
            var key = (dimensions[i].Name, dimensions[i].Classification);
            if (!indicesByKey.TryGetValue(key, out var indices))
            {
                indicesByKey[key] = indices = new List<int>();
                firstIndexByKey[key] = i;
            }
            indices.Add(i);
        }

        return indicesByKey
            .Where(kv => kv.Value.Count >= MinGroupSize)
            .OrderBy(kv => firstIndexByKey[kv.Key])
            .Select(kv => new SemanticRelationship(
                SemanticRelationshipKind.RepeatedPattern,
                kv.Value,
                $"{kv.Value.Count} cotas '{kv.Key.Name}' ({kv.Key.Classification}) — mismo valor y " +
                "clasificación: candidatas a patrón repetido."))
            .ToList();
    }
}
