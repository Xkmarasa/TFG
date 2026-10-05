using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// Casos SEMILLA de los bancos de dominio puro (v2 §11-12: "Inputs/Expected"). Es el contenido
/// inicial de los bancos — el equivalente en código de las carpetas `Validation/*/Inputs` +
/// `Expected` del plan, para lo que hoy NO necesita ficheros `model.iam` (los bancos que sí los
/// necesitan — Layout sobre corrida real, Professional Reference, Calibration — se pueblan cuando
/// haya corridas). Estos casos se ejecutan en cada build vía la suite de dominio.
///
/// Crecer un banco = añadir un caso aquí (o cargar de disco cuando exista el formato de fichero).
/// </summary>
public static class SeedValidationBanks
{
    /// <summary>Banco 2 — Semántica: cada tipo de componente y su método de fabricación esperado.</summary>
    public static IReadOnlyList<SemanticCase> Semantic { get; } = new[]
    {
        new SemanticCase(ComponentType.SheetMetal, ManufacturingMethod.Cutting | ManufacturingMethod.Bending),
        new SemanticCase(ComponentType.Weldment, ManufacturingMethod.Welding),
        new SemanticCase(ComponentType.Shaft, ManufacturingMethod.Turning),
        new SemanticCase(ComponentType.Profile, ManufacturingMethod.Cutting),
        new SemanticCase(ComponentType.MachinedPart, ManufacturingMethod.Machining),
        new SemanticCase(ComponentType.Commercial, ManufacturingMethod.Purchased),
        new SemanticCase(ComponentType.StandardPart, ManufacturingMethod.Purchased),
    };

    /// <summary>Banco 3 — Planificación: decisiones documentales esperadas por tipo de documento.</summary>
    public static IReadOnlyList<PlanningCase> Planning { get; } = new[]
    {
        new PlanningCase(PlaneDocumentKind.Part, ExpectMigrateDetails: true, ExpectReserveBom: false),
        new PlanningCase(PlaneDocumentKind.Structure, ExpectMigrateDetails: false, ExpectReserveBom: false),
        // El conjunto profesional NO sobreescribe Details → hereda el default (migrar = true) y
        // lleva globos+BOM (reserva BOM = true).
        new PlanningCase(PlaneDocumentKind.Assembly, ExpectMigrateDetails: true, ExpectReserveBom: true),
    };

    /// <summary>Banco 6 — Decisiones: situación (cotas) → acción esperada. El patrón repetido debe
    /// recomendarse; "crear detalle por densidad" hoy lo decide el Layout (Skip, no Fail).</summary>
    public static IReadOnlyList<DecisionCase> Decision { get; } = new[]
    {
        new DecisionCase(
            "patron_taladros_repetidos",
            new[]
            {
                new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
                new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
                new DimensionMetadata("100", DimensionClassification.Manufacturing),
            },
            ExpectedActions: new[] { SemanticRecommendationEngine.GroupPatternAction },
            LayoutOwnedActions: new[] { "Crear detalle" }),
        new DecisionCase(
            "sin_repeticion",
            new[]
            {
                new DimensionMetadata("100", DimensionClassification.Manufacturing),
                new DimensionMetadata("200", DimensionClassification.Manufacturing),
            },
            ExpectedActions: Array.Empty<string>()),
    };

    /// <summary>Banco 4 — Layout: una hoja sintética LIMPIA (dos cotas bien separadas) que no debe
    /// tener solapes de texto. Cuando haya corridas, este banco se poblará con hojas reales.</summary>
    public static IReadOnlyList<LayoutCase> Layout { get; } = new[]
    {
        new LayoutCase("hoja_limpia", CleanSheet(), new LayoutThresholds(MaxTextOverlaps: 0)),
    };

    /// <summary>Todos los bancos de dominio puro juntos — la suite que corre en cada build.</summary>
    public static ValidationSuite All => new(Semantic, Planning, Decision, Layout);

    private static SheetSnapshot CleanSheet()
    {
        var border = new LayoutBox(0, 100, 0, 100);
        var view = new ViewInfo(0, "Frontal", ViewKind.Ortho, new LayoutBox(10, 40, 10, 40), 1.0,
            Array.Empty<CurveInfo>());
        // Dos cotas con cajas de texto MUY separadas → sin solape.
        var dims = new[]
        {
            new DimensionInfo(DimensionKind.Linear, 30.0, new LayoutBox(12, 20, 12, 15),
                new Point2D(16, 13), new[] { new Point2D(12, 12) }, 0),
            new DimensionInfo(DimensionKind.Linear, 40.0, new LayoutBox(60, 70, 60, 63),
                new Point2D(65, 61), new[] { new Point2D(60, 60) }, 0),
        };
        return new SheetSnapshot(new SheetInfo(border, null, Array.Empty<LayoutBox>()), new[] { view }, dims);
    }
}
