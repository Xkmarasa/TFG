using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// PUENTE FEATURE-RECOGNITION → PRODUCT GRAPH (FeatureRecognition.md §5/§6 paso 6, plan_ev__automatic.md
/// F1 aristas geométricas): traduce los agujeros reconocidos de cada componente —en coordenadas de
/// ENSAMBLAJE— en aristas <see cref="ProductRelationKind.Geometric"/> de MONTAJE. Dos componentes
/// están unidos (atornillado/pasador) cuando comparten al menos un par de taladros COAXIALES: mismos
/// eje y recta, y diámetros comparables (el mismo tornillo/pasador los atraviesa). Es la misma
/// coaxialidad que <see cref="GeometryRelations.GeometricRelationEngine"/> aplica DENTRO de un cuerpo,
/// llevada AQUÍ ENTRE cuerpos con la señal 3D real que aporta el adaptador COM.
///
/// Puro y determinista: no toca Inventor, no decide documentación. Consume lo que el reconocimiento
/// ya extrajo y lo entrega como aristas para <see cref="ProductGraph.WithEdges"/>. La coaxialidad SOLA
/// sería demasiado laxa (muchas piezas comparten un eje sin estar unidas); se ancla a fijaciones
/// reales de DOS formas (85ª): (1) diámetro COMPARABLE — el mismo tornillo/pasador atraviesa ambos por
/// agujeros de paso; (2) PAR DE FIJACIÓN roscado+pasante — diámetros distintos porque uno es el
/// agujero ROSCADO (o su taladro previo) y el otro el agujero de PASO del tornillo: se reconoce por la
/// señal de rosca del lector (<see cref="HoleKind.Threaded"/>) o, sin ella, porque la relación
/// menor/mayor de diámetros cae en la banda típica de un par tornillo
/// [<see cref="FixationPairMinRatio"/>, <see cref="FixationPairMaxRatio"/>] (p.ej. M8: rosca Ø8 con
/// paso Ø9 → 0,89; el taladro previo Ø6,8 con paso Ø9 → 0,76). Fuera de la banda y sin rosca, dos
/// coaxiales de Ø muy distinto (un eje y su alojamiento, un respiradero…) NO son unión.
/// </summary>
public static class FeatureGraphBridge
{
    /// <summary>Tolerancia por defecto (cm) para considerar dos ejes de taladro sobre la misma recta.</summary>
    public const double DefaultAxisToleranceCm = 0.05;

    /// <summary>Tolerancia por defecto (cm) de diferencia de diámetro entre los dos taladros de la unión.</summary>
    public const double DefaultDiameterToleranceCm = 0.2;

    /// <summary>Banda de relación de diámetros (menor/mayor) de un PAR DE FIJACIÓN roscado+pasante
    /// sin señal explícita de rosca: por debajo, los agujeros son demasiado dispares para ser el
    /// mismo tornillo; por encima (hasta ~1) ya los cubre la regla de diámetro comparable.</summary>
    public const double FixationPairMinRatio = 0.6;
    public const double FixationPairMaxRatio = 0.98;

    /// <summary>
    /// Descubre las aristas geométricas de MONTAJE entre componentes a partir de sus agujeros
    /// reconocidos (coordenadas de ensamblaje). Una arista por PAR de componentes que comparta al
    /// menos un par de taladros coaxiales de diámetro comparable — nunca varias por el mismo par.
    /// Determinista (recorre los pares en el orden de entrada).
    /// </summary>
    public static IReadOnlyList<ProductEdge> DiscoverMountingEdges(
        IReadOnlyList<ComponentHoles> components,
        double axisToleranceCm = DefaultAxisToleranceCm,
        double diameterToleranceCm = DefaultDiameterToleranceCm)
    {
        var edges = new List<ProductEdge>();

        for (var i = 0; i < components.Count; i++)
        {
            for (var j = i + 1; j < components.Count; j++)
            {
                var a = components[i];
                var b = components[j];
                if (a.Reference == b.Reference) continue;

                if (SharesCoaxialHole(a.Holes, b.Holes, axisToleranceCm, diameterToleranceCm))
                    edges.Add(new ProductEdge(a.Reference, b.Reference, ProductRelationKind.Geometric));
            }
        }

        return edges;
    }

    /// <summary>
    /// Aristas de TRANSMISIÓN (evolucion.md §6, 85ª-bis): un tramo de EJE de un componente
    /// (<see cref="ShaftFeature"/>, cilindro externo esbelto) COAXIAL con un ALOJAMIENTO de otro
    /// (agujero de Ø de AJUSTE: el eje entra con juego pequeño —
    /// relación Øeje/Øagujero ≥ <see cref="TransmissionFitMinRatio"/> y Øeje ≤ Øagujero+tolerancia).
    /// Es la unión eje–cubo/rodamiento/casquillo. Una arista por par de componentes; determinista.
    /// </summary>
    public static IReadOnlyList<ProductEdge> DiscoverTransmissionEdges(
        IReadOnlyList<ComponentShafts> shafts,
        IReadOnlyList<ComponentHoles> holes,
        double axisToleranceCm = DefaultAxisToleranceCm,
        double diameterToleranceCm = DefaultDiameterToleranceCm)
    {
        var edges = new List<ProductEdge>();

        foreach (var s in shafts)
        {
            foreach (var h in holes)
            {
                if (s.Reference == h.Reference) continue;
                if (edges.Any(e => (e.FromReference == s.Reference && e.ToReference == h.Reference) ||
                                   (e.FromReference == h.Reference && e.ToReference == s.Reference)))
                    continue;

                if (HasShaftInBore(s.Shafts, h.Holes, axisToleranceCm, diameterToleranceCm))
                    edges.Add(new ProductEdge(s.Reference, h.Reference, ProductRelationKind.Transmission));
            }
        }

        return edges;
    }

    /// <summary>Relación mínima Øeje/Øalojamiento para contar como AJUSTE de transmisión — por
    /// debajo, el eje "nada" en el agujero (no es unión, es paso libre).</summary>
    public const double TransmissionFitMinRatio = 0.9;

    private static bool HasShaftInBore(
        IReadOnlyList<ShaftFeature> shafts, IReadOnlyList<HoleFeature> bores,
        double axisToleranceCm, double diameterToleranceCm)
    {
        foreach (var s in shafts)
        {
            foreach (var b in bores)
            {
                if (s.DiameterCm > b.DiameterCm + diameterToleranceCm) continue;      // no entra
                if (s.DiameterCm < TransmissionFitMinRatio * b.DiameterCm) continue;  // demasiado holgado
                if (Vec3.AreParallel(s.Axis, b.Axis) &&
                    Vec3.DistanceToLine(b.Position, s.Position, s.Axis) < axisToleranceCm)
                    return true;
            }
        }

        return false;
    }

    private static bool SharesCoaxialHole(
        IReadOnlyList<HoleFeature> a, IReadOnlyList<HoleFeature> b,
        double axisToleranceCm, double diameterToleranceCm)
    {
        foreach (var ha in a)
        {
            foreach (var hb in b)
            {
                // Coaxial: ejes paralelos Y el eje de B pasa por la recta del eje de A.
                if (!Vec3.AreParallel(ha.Axis, hb.Axis) ||
                    Vec3.DistanceToLine(hb.Position, ha.Position, ha.Axis) >= axisToleranceCm)
                    continue;

                if (IsFixationPair(ha, hb, diameterToleranceCm))
                    return true;
            }
        }

        return false;
    }

    /// <summary>¿Dos taladros coaxiales forman una FIJACIÓN? (85ª) — por cualquiera de:
    /// (1) diámetro comparable (pasa-tornillo por dos holguras — regla original);
    /// (2) uno lleva señal de ROSCA del lector (roscado+pasante, Ø distinto por diseño);
    /// (3) sin señal de rosca, la relación menor/mayor cae en la banda de par tornillo.</summary>
    private static bool IsFixationPair(HoleFeature ha, HoleFeature hb, double diameterToleranceCm)
    {
        if (Math.Abs(ha.DiameterCm - hb.DiameterCm) <= diameterToleranceCm)
            return true;

        if (ha.Kind == HoleKind.Threaded || hb.Kind == HoleKind.Threaded)
            return true;

        var smaller = Math.Min(ha.DiameterCm, hb.DiameterCm);
        var larger = Math.Max(ha.DiameterCm, hb.DiameterCm);
        if (larger <= 0) return false;
        var ratio = smaller / larger;
        return ratio >= FixationPairMinRatio && ratio <= FixationPairMaxRatio;
    }
}

/// <summary>Agujeros reconocidos de un componente (en coordenadas de ENSAMBLAJE), identificados por su
/// número de referencia — la entrada de <see cref="FeatureGraphBridge"/>.</summary>
public sealed record ComponentHoles(int Reference, IReadOnlyList<HoleFeature> Holes);

/// <summary>Tramos de EJE reconocidos de un componente (coordenadas de ENSAMBLAJE) — la entrada de
/// las aristas de transmisión (evolucion.md §6, 85ª-bis).</summary>
public sealed record ComponentShafts(int Reference, IReadOnlyList<ShaftFeature> Shafts);
