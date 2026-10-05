using InventorDrawingAutomation.Core.DecisionMining;
using InventorDrawingAutomation.Core.Drafting;

namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>
/// LEARNING LOOP / Behaviour Learning (EVOLUCION_IDES_REMANENTE.md §7/§10): «cada plano del
/// delineante genera conocimiento nuevo; nunca se sobrescribe, siempre evoluciona». El MECANISMO de
/// incorporación: dado el dataset actual + un plano HUMANO nuevo, re-mina el conocimiento y produce
/// el repositorio de políticas ACTUALIZADO. Puro y determinista.
///
/// v1 hace el paso incremental honesto: añade el plano al dataset y re-mina (las políticas ganan
/// evidencia y su confianza se recalcula sobre más casos). El «Policy Refinement» fino (ajustar una
/// política SIN re-minar todo, con aprendizaje online) y el VALOR real (mejora sostenida) exigen
/// VOLUMEN — meses de planos (PENDIENTES §I4/D1). El código del bucle está; la mejora la da el dato.
/// </summary>
public static class LearningLoop
{
    /// <summary>Incorpora un plano humano nuevo al dataset y devuelve el conocimiento + las
    /// políticas actualizados. El dataset original no se muta (se devuelve el ampliado).</summary>
    public static (IReadOnlyList<FamilyDecisionSet> Dataset, DraftingKnowledgeBase Knowledge, PolicyRepository Policies)
        Incorporate(IReadOnlyList<FamilyDecisionSet> dataset, string family, string planName, DraftingDecisionSet human)
    {
        var extended = dataset.Append(new FamilyDecisionSet(family, human, planName)).ToList();
        var kb = DraftingPatternMiner.Mine(extended);
        var policies = PolicyExtractor.FromKnowledgeBase(kb);
        return (extended, kb, policies);
    }

    /// <summary>Cuánto MOVIÓ el conocimiento la incorporación de un plano: políticas nuevas y
    /// políticas cuya confianza cambió — la señal de que el sistema «aprendió algo».</summary>
    public static string DescribeChange(PolicyRepository before, PolicyRepository after)
    {
        var beforeById = before.Policies.ToDictionary(p => p.Id, p => p.Confidence);
        var nuevas = after.Policies.Count(p => !beforeById.ContainsKey(p.Id));
        var movidas = after.Policies.Count(p =>
            beforeById.TryGetValue(p.Id, out var c) && Math.Abs(c - p.Confidence) > 1e-6);
        return $"aprendizaje: {nuevas} política(s) nueva(s), {movidas} con confianza actualizada " +
               $"(total {after.Policies.Count}).";
    }
}
