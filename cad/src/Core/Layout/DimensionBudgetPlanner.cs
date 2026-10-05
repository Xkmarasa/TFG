using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Layout;

// ─────────────────────────────────────────────────────────────────────────────
//  PERF-2 (93ª) — PRESUPUESTO DE COTAS POR HOJA.
//
//  El caso que lo motiva, medido en el Inkjet: `cartridge seat.ipt` conservó
//  **979 cotas** y consumió 19 minutos (su pieza hermana, 77 s). El coste no está
//  en el optimizador sino en COM × cotas × vueltas de escalada, y los 160 fallos
//  de valla de detalle son síntoma: con 979 cotas TODO es un clúster denso.
//
//  Pero antes que un problema de tiempo es un problema de CRITERIO: la receta
//  minada del propio delineante da **6-9 cotas** en un plano de fabricación.
//  Ningún plano humano del corpus se acerca ni de lejos a 979. Un plano no es
//  «todo lo que Retrieve devuelve»: es lo que hace falta para fabricar.
//
//  Reglas de la casa que se respetan aquí:
//   · Las CRÍTICAS no se recortan JAMÁS (aunque pasen del techo): el presupuesto
//     recorta lo prescindible, nunca lo que sostiene la fabricación.
//   · Lo descartado se DECLARA (nunca en silencio) — mismo contrato que el resto
//     del sistema: un hueco se inventaría, no se esconde.
//   · Determinista: a igualdad de peso decide el orden de entrada, no el azar.
//   · Apagado por defecto (`Unlimited`): comportamiento previo EXACTO.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Resultado del reparto: qué cotas se quedan y qué se descartó (y por qué).</summary>
public sealed record DimensionBudget(
    IReadOnlyList<int> KeptIndexes,
    IReadOnlyList<int> DroppedIndexes,
    int Limit,
    int CriticalKept)
{
    public bool AppliedCut => DroppedIndexes.Count > 0;

    public string Summary() =>
        AppliedCut
            ? $"Presupuesto de cotas: {KeptIndexes.Count} conservadas de {KeptIndexes.Count + DroppedIndexes.Count} " +
              $"(techo {Limit}; {CriticalKept} crítica(s) intocables). DESCARTADAS {DroppedIndexes.Count} por prioridad."
            : $"Presupuesto de cotas: {KeptIndexes.Count} cotas, por debajo del techo {Limit} — sin recorte.";
}

public static class DimensionBudgetPlanner
{
    /// <summary>Sin techo = comportamiento previo exacto (el default del sistema).</summary>
    public const int Unlimited = 0;

    /// <summary>
    /// Reparte el presupuesto: conserva las <paramref name="limit"/> cotas de mayor prioridad y
    /// descarta el resto, **salvo las críticas, que nunca se recortan**.
    /// </summary>
    /// <param name="weights">Peso de cada cota (<see cref="DimensionPriorityAnalyzer.ComputeWeights"/>).</param>
    /// <param name="isCritical">Qué cotas son críticas (semántica: envolvente, interfaz funcional,
    /// tolerada…). Una crítica entra SIEMPRE, aunque el techo se supere — y eso se declara.</param>
    public static DimensionBudget Plan(
        IReadOnlyList<double> weights, IReadOnlyList<bool> isCritical, int limit)
    {
        var n = weights.Count;
        var todos = Enumerable.Range(0, n).ToList();
        if (limit <= Unlimited || n <= limit)
            return new DimensionBudget(todos, Array.Empty<int>(), limit, Criticas(isCritical, todos));

        // 1) Las críticas entran de oficio, en su orden original.
        var kept = new List<int>();
        for (var i = 0; i < n; i++)
            if (i < isCritical.Count && isCritical[i]) kept.Add(i);

        // 2) El resto compite por lo que queda de techo: mayor peso primero y, a igualdad,
        //    el orden de entrada (determinismo: la misma hoja da siempre el mismo recorte).
        var hueco = limit - kept.Count;
        if (hueco > 0)
        {
            var candidatos = Enumerable.Range(0, n)
                .Where(i => !(i < isCritical.Count && isCritical[i]))
                .OrderByDescending(i => weights[i])
                .ThenBy(i => i)
                .Take(hueco);
            kept.AddRange(candidatos);
        }

        kept.Sort();   // se devuelven en el orden del plano, no en el de la competición
        var keptSet = new HashSet<int>(kept);
        var dropped = todos.Where(i => !keptSet.Contains(i)).ToList();
        return new DimensionBudget(kept, dropped, limit, Criticas(isCritical, kept));
    }

    private static int Criticas(IReadOnlyList<bool> isCritical, IReadOnlyList<int> indexes) =>
        indexes.Count(i => i < isCritical.Count && isCritical[i]);

    /// <summary>
    /// Techo SUGERIDO para una hoja, a partir de lo que hace el delineante de verdad. No es un
    /// número inventado: la receta minada de sus planos de fabricación da 6-9 cotas y la de
    /// conjunto 17-28 (conocimiento.md §6.6). Se deja MUY holgado a propósito —el objetivo es
    /// cortar la patología (cientos de cotas), no imponer el estilo— y el valor definitivo sale
    /// de una corrida A/B, como manda D7: inventar números degrada.
    /// </summary>
    public static int SuggestedLimit(PlaneDocumentKind kind) => kind switch
    {
        PlaneDocumentKind.Part or PlaneDocumentKind.SheetMetal or PlaneDocumentKind.Commercial => 120,
        PlaneDocumentKind.Structure or PlaneDocumentKind.Assembly => 200,
        _ => 150,
    };
}
