using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>Nivel de complejidad del producto (ROADMAP_EVOLUCION_DELINEANTE_VIRTUAL.md, SEMANA 2 —
/// «complejidad»): una etiqueta discreta derivada de la densidad del grafo y de los features, para
/// que el Delineante Virtual gradúe el esfuerzo documental (una placa Trivial no pide lo mismo que
/// un bastidor Complex). NO decide nada: solo describe.</summary>
public enum ProductComplexity { Trivial, Simple, Moderate, Complex }

/// <summary>
/// ENGINEERING CONTEXT (ROADMAP_EVOLUCION_DELINEANTE_VIRTUAL.md §2 y SEMANA 2, «Context Engine»):
/// la lectura de INGENIERÍA de un producto que el Delineante Virtual consume ANTES de documentarlo.
/// Es la entrada del delineante — «comprender el producto antes de documentarlo» — expresada en los
/// SIETE ejes que el plan enumera: <b>familia</b>, <b>complejidad</b>, <b>fabricación</b>,
/// <b>montaje</b>, <b>referencias</b>, <b>restricciones</b> y <b>simetrías</b>.
///
/// Cada eje se rellena SOLO con señal real ya disponible en el grafo de ingeniería
/// (<see cref="ProductGraph"/>), su comprensión (<see cref="EngineeringUnderstanding"/>) y —cuando
/// hay lector 3D— la <see cref="FeatureSignal"/>. Sin esa señal el eje queda a 0/Unknown: no se
/// inventa (Principio 1 del roadmap: «respaldada por evidencias»). Puro, determinista y explicable.
/// </summary>
public sealed record EngineeringContext(
    // — familia —
    string Family,
    int ComponentCount,
    int PrincipalCount,
    // — complejidad —
    ProductComplexity Complexity,
    int ComplexityScore,
    // — fabricación — (unión de los métodos presentes en los componentes)
    ManufacturingMethod Manufacturing,
    // — montaje —
    int JointCount,          // uniones físicas (contacto/geométrica/transmisión), no la repetición
    int MountingFaceCount,   // caras de montaje reconocidas (0 sin lector 3D)
    // — referencias — (piezas principales del conjunto + features críticos de pieza: roscas/montaje)
    int FunctionalReferenceCount,
    // — simetrías —
    int RepetitionCount,     // enlaces de componente repetido en el grafo
    int HolePatternCount,    // patrones de taladros reconocidos (0 sin lector 3D)
    // — restricciones — (comerciales/normalizados: van al BOM, NO se acotan)
    int CommercialCount,
    IReadOnlyList<string> Notes)
{
    /// <summary>¿El producto exhibe repetición/patrón (simetría documentable «acotar una vez»)?</summary>
    public bool HasSymmetry => RepetitionCount > 0 || HolePatternCount > 0;

    /// <summary>Una frase por eje para el informe/explicabilidad — el «diagnóstico» del producto.</summary>
    public string Summary() =>
        $"[{Family}] {ComponentCount} componente(s) ({PrincipalCount} principal(es)), " +
        $"complejidad {Complexity} (score {ComplexityScore}); " +
        $"fabricación {(Manufacturing == ManufacturingMethod.Unknown ? "desconocida" : Manufacturing.ToString())}; " +
        $"montaje {JointCount} unión(es)/{MountingFaceCount} cara(s); " +
        $"{FunctionalReferenceCount} referencia(s) funcional(es); " +
        $"simetrías {RepetitionCount} repetición(es)/{HolePatternCount} patrón(es); " +
        $"{CommercialCount} comercial(es).";
}

/// <summary>
/// CONTEXT ENGINE (ROADMAP_EVOLUCION_DELINEANTE_VIRTUAL.md, SEMANA 2): «transforma el Engineering
/// Graph en un Engineering Context». Puro agregador — compone motores ya existentes
/// (<see cref="ProductGraphEngine"/>, <see cref="EngineeringReasoningEngine"/>,
/// <see cref="ProductSemanticEngine"/>, <see cref="FeatureSemanticBridge"/>) y NO reimplementa
/// nada ni inventa relaciones. Es la ENTRADA del Delineante Virtual; NO decide vistas/cotas/layout
/// (eso son los Strategy Engines, gated a corrida). Determinista.
/// </summary>
public static class EngineeringContextEngine
{
    // Umbrales del score de complejidad (documentados, no mágicos): una pieza suelta simple ronda
    // 1-3; una chapa con varios taladros 4-10; un subconjunto medio 11-25; un bastidor > 25.
    public const int SimpleMax = 3;
    public const int ModerateMax = 10;
    public const int ComplexMax = 25;

    public static EngineeringContext Build(
        ProductGraph graph,
        EngineeringUnderstanding understanding,
        FeatureSignal? features = null,
        string? family = null)
    {
        var nodes = graph.Nodes;

        // — fabricación —: OR de los métodos deducibles del tipo de cada componente.
        var manufacturing = ManufacturingMethod.Unknown;
        foreach (var n in nodes)
            manufacturing |= ProductSemanticEngine.Describe(n.Type).ManufacturingMethod;

        // — montaje —: uniones FÍSICAS (todo enlace que no sea repetición). La repetición NO es una
        // unión: es simetría.
        var jointCount = graph.Edges.Count(e => e.Kind != ProductRelationKind.RepeatedComponent);
        var mountingFaces = features?.MountingFaceCount ?? 0;

        // — referencias funcionales —: piezas principales del conjunto (anclas de montaje) + features
        // críticos de pieza (roscas + caras de montaje: lo que un plano no puede no documentar).
        var functionalReferences = understanding.PrincipalReferences.Count + (features?.CriticalFeatureCount ?? 0);

        // — simetrías —: componentes repetidos (grafo) + patrones de taladros (features).
        var repetition = graph.RepeatedEdgeCount;
        var holePatterns = features?.PatternCount ?? 0;

        // — restricciones —: comerciales/normalizados (van al BOM, no se acotan) por función o tipo.
        var commercial = nodes.Count(n =>
            n.Function == ComponentFunction.Comercial ||
            n.Type is ComponentType.Commercial or ComponentType.StandardPart);

        // — complejidad —: densidad del grafo + variedad funcional + peso de features.
        var distinctFunctions = nodes.Select(n => n.Function)
            .Where(f => f != ComponentFunction.Unknown).Distinct().Count();
        var featureWeight =
            (features?.HoleCount ?? 0) + (features?.PatternCount ?? 0) * 2 +
            (features?.PocketCount ?? 0) + (features?.BossCount ?? 0) + mountingFaces;
        var score = nodes.Count + jointCount + distinctFunctions * 2 + featureWeight;
        var complexity =
            score <= SimpleMax ? ProductComplexity.Trivial :
            score <= ModerateMax ? ProductComplexity.Simple :
            score <= ComplexMax ? ProductComplexity.Moderate :
            ProductComplexity.Complex;

        var notes = new List<string>();
        if (manufacturing != ManufacturingMethod.Unknown) notes.Add($"fabricación: {manufacturing}");
        if (jointCount > 0) notes.Add($"{jointCount} unión(es) física(s) (montaje)");
        if (mountingFaces > 0) notes.Add($"{mountingFaces} cara(s) de montaje");
        if (functionalReferences > 0) notes.Add($"{functionalReferences} referencia(s) funcional(es)");
        if (repetition > 0) notes.Add($"{repetition} repetición(es) de componente (acotar una vez)");
        if (holePatterns > 0) notes.Add($"{holePatterns} patrón(es) de taladros (acotar como grupo)");
        if (commercial > 0) notes.Add($"{commercial} comercial(es) (BOM, no se acotan)");

        return new EngineeringContext(
            Family: string.IsNullOrWhiteSpace(family) ? "(sin familia)" : family!,
            ComponentCount: nodes.Count,
            PrincipalCount: understanding.PrincipalReferences.Count,
            Complexity: complexity,
            ComplexityScore: score,
            Manufacturing: manufacturing,
            JointCount: jointCount,
            MountingFaceCount: mountingFaces,
            FunctionalReferenceCount: functionalReferences,
            RepetitionCount: repetition,
            HolePatternCount: holePatterns,
            CommercialCount: commercial,
            Notes: notes);
    }
}
