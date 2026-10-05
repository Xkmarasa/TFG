using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.DocumentationGrammar;

/// <summary>
/// ESTRATEGIA documental típica de una FAMILIA de componentes (grammar.md, "DocumentationPattern"):
/// qué vistas / secciones / detalles y con qué PRIORIDAD de acotación suele emplear un delineante
/// para esa familia. NO es geometría, NO es una decisión ejecutada sobre el plano — es el PATRÓN
/// (el "cómo se documenta esto") que hoy vive disperso en heurísticas y que aquí se hace explícito.
/// Inmutable y puro.
/// </summary>
public sealed record DocumentationPattern(
    ComponentFunction Family,
    IReadOnlyList<string> Views,
    IReadOnlyList<string> Sections,
    IReadOnlyList<string> Details,
    IReadOnlyList<string> DimensionPriority,
    IReadOnlyList<string> Notes)
{
    private static string Join(IReadOnlyList<string> items) => items.Count == 0 ? "—" : string.Join(", ", items);

    /// <summary>Frase compacta de la estrategia — para el log/informe (explicabilidad).</summary>
    public string Summary() =>
        $"familia {Family} · vistas: {Join(Views)} · secciones: {Join(Sections)} · " +
        $"detalles: {Join(Details)} · cotas: {Join(DimensionPriority)}" +
        (Notes.Count == 0 ? "" : $" · notas: {Join(Notes)}");
}

/// <summary>
/// GRAMÁTICA DOCUMENTAL (grammar.md, módulo <c>Core/DocumentationGrammar</c>): mapea la FAMILIA de un
/// componente —hoy su <see cref="ComponentFunction"/> (<see cref="ComponentFunctionEngine"/>, 77ª)— a
/// la <see cref="DocumentationPattern"/> con que un delineante suele documentarla. La biblioteca por
/// defecto sale de los EJEMPLOS del propio plan (StructuralPlate, MotorSupport, seguridad…). Puro y
/// determinista.
///
/// ⚠️ Es la CAPA DESCRIPTIVA de grammar.md (Fase 1 "DocumentationPattern" + núcleo determinista de la
/// Fase 2). Lo que el plan pide APRENDER de los planos MANUALES del delineante (Decision Mining,
/// Experience Repository más allá del <c>conocimiento.csv</c>, Documentation Critic, planificación
/// iterativa) sigue GATED: exige LEER los .idw acotados a mano (COM/corrida) y VOLUMEN de proyectos —
/// misma frontera que plan_ev__automatic.md §F4/F9. Esta gramática es la base sobre la que ese mining
/// escribirá cuando exista la entrada. Cuando <c>vocabulario.md</c> aporte la <c>EngineeringOntology</c>
/// (categorías más finas), la familia podrá afinarse sin tocar las estrategias.
/// </summary>
public static class DocumentationGrammarEngine
{
    private static readonly DocumentationPattern Structural = new(
        ComponentFunction.Estructura,
        Views: new[] { "Frontal", "Superior" },
        Sections: Array.Empty<string>(),
        Details: Array.Empty<string>(),
        DimensionPriority: new[] { "Exterior", "Taladros", "Espesor" },
        Notes: new[] { "Soldaduras", "Cotas entre perfiles" });

    private static readonly DocumentationPattern Access = new(
        ComponentFunction.Acceso,
        Views: new[] { "Frontal", "Superior", "Lateral" },
        Sections: Array.Empty<string>(),
        Details: new[] { "Detalle de unión" },
        DimensionPriority: new[] { "Exterior", "Alturas/Peldaños", "Taladros" },
        Notes: new[] { "Soldaduras" });

    private static readonly DocumentationPattern Mounting = new(
        ComponentFunction.InterfazMontaje,
        Views: new[] { "Frontal", "Superior" },
        Sections: new[] { "Sección" },
        Details: new[] { "Detalle" },
        DimensionPriority: new[] { "Posicionamiento", "Interfaces", "Centros", "Distancias" },
        Notes: new[] { "Roscas" });

    private static readonly DocumentationPattern Lifting = new(
        ComponentFunction.Elevacion,
        Views: new[] { "Frontal", "Lateral" },
        Sections: new[] { "Sección" },
        Details: new[] { "Detalle" },
        DimensionPriority: new[] { "Centros", "Diámetros", "Roscas" },
        Notes: new[] { "Interfaz crítica" });

    private static readonly DocumentationPattern Safety = new(
        ComponentFunction.Seguridad,
        Views: new[] { "Vista general" },
        Sections: Array.Empty<string>(),
        Details: Array.Empty<string>(),
        DimensionPriority: Array.Empty<string>(),
        Notes: new[] { "Notas", "Advertencias" });

    private static readonly DocumentationPattern Commercial = new(
        ComponentFunction.Comercial,
        Views: new[] { "Vista general" },
        Sections: Array.Empty<string>(),
        Details: Array.Empty<string>(),
        DimensionPriority: Array.Empty<string>(),
        Notes: new[] { "Elemento comercial/normalizado" });

    private static readonly DocumentationPattern DefaultPattern = new(
        ComponentFunction.Unknown,
        Views: new[] { "Frontal", "Superior" },
        Sections: Array.Empty<string>(),
        Details: Array.Empty<string>(),
        DimensionPriority: new[] { "Exterior", "Taladros" },
        Notes: Array.Empty<string>());

    private static readonly IReadOnlyDictionary<ComponentFunction, DocumentationPattern> Library =
        new Dictionary<ComponentFunction, DocumentationPattern>
        {
            [ComponentFunction.Estructura]      = Structural,
            [ComponentFunction.Acceso]          = Access,
            [ComponentFunction.InterfazMontaje] = Mounting,
            [ComponentFunction.Elevacion]       = Lifting,
            [ComponentFunction.Seguridad]       = Safety,
            [ComponentFunction.Comercial]       = Commercial,
        };

    /// <summary>Estrategia documental de una familia; <see cref="ComponentFunction.Unknown"/> y las
    /// familias sin entrada caen a la estrategia por defecto (conservadora).</summary>
    public static DocumentationPattern For(ComponentFunction family) =>
        Library.TryGetValue(family, out var pattern) ? pattern : DefaultPattern;

    /// <summary>Estrategia documental de un componente: deduce su familia con
    /// <see cref="ComponentFunctionEngine"/> y devuelve su patrón. Puro.</summary>
    public static DocumentationPattern Describe(InventorComponentInfo component) =>
        For(ComponentFunctionEngine.Describe(component).Function);
}
