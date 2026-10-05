using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Conjunto de documentos RECOMENDADOS para un componente (plan_ev.md Fase 3, "Documentation
/// Planner — qué documentos crear"). AGREGADOR de señal real, no fabricador de intención: decide
/// el documento PRIMARIO por tipo de componente (lo que ya hace el selector de perfiles) y AÑADE
/// el documento de INSPECCIÓN cuando la pieza tiene cotas toleradas — la única recomendación
/// documental EXTRA con señal disponible sin conocer el propósito del encargo.
///
/// Los tipos de plano dirigidos por PROPÓSITO (<see cref="PlaneDocumentKind.Mounting"/>,
/// <see cref="PlaneDocumentKind.Installation"/>, <see cref="PlaneDocumentKind.Commercial"/>,
/// <see cref="PlaneDocumentKind.General"/>) NO se deciden aquí: exigen la señal "¿quién pide el
/// plano y para qué?" que no llega al generador (el "Drawing Purpose Analyzer" de v4 F1, GATED a
/// esa señal de proyecto). Los perfiles existen; elegirlos automáticamente no tiene entrada.
/// </summary>
public sealed record DocumentSetRecommendation(
    PlaneDocumentKind Primary,
    IReadOnlyList<PlaneDocumentKind> Additional,
    string Reason)
{
    public IEnumerable<PlaneDocumentKind> All => new[] { Primary }.Concat(Additional);

    public string Summary() => Additional.Count == 0
        ? $"{Primary}"
        : $"{Primary} + {string.Join(", ", Additional)}";
}

public static class DocumentSetEngine
{
    /// <summary>
    /// Recomienda el conjunto de documentos de un componente a partir de su tipo (documento
    /// primario) y de sus cotas conservadas (inspección si hay toleradas). Puro y determinista.
    /// </summary>
    public static DocumentSetRecommendation Recommend(
        ComponentType type,
        bool isSheetMetal,
        IReadOnlyList<DimensionMetadata> dimensions)
    {
        var primary = isSheetMetal
            ? PlaneDocumentKind.SheetMetal
            : type == ComponentType.Assembly ? PlaneDocumentKind.Assembly : PlaneDocumentKind.Part;

        var additional = new List<PlaneDocumentKind>();
        var reason = $"primario por tipo {type}" + (isSheetMetal ? " (chapa)" : "");

        // Señal EXTRA real: cotas toleradas → un plano de inspección/control tiene sentido.
        var hasTolerances = dimensions.Any(d => d.Tags?.Contains("tolerancia") == true);
        if (hasTolerances && primary != PlaneDocumentKind.Assembly)
        {
            additional.Add(PlaneDocumentKind.Inspection);
            reason += "; +Inspección (cotas toleradas presentes)";
        }

        return new DocumentSetRecommendation(primary, additional, reason);
    }
}
