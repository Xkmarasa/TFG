using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>Qué clase de referencia es cada datum elegido.</summary>
public enum DatumKind
{
    MountingFace,  // cara de montaje reconocida (donde se atornilla) — la referencia más fuerte.
    SupportPlane,  // plano de apoyo (la pieza descansa por él).
    LargestPlane,  // cara plana mayor del cuerpo (respaldo cuando no hay señal funcional).
    HoleAxis,      // eje de agujero (posiciona lo que se monta a través de él).
    ShaftAxis,     // eje de revolución (piezas torneadas: todo se acota desde el eje).
}

/// <summary>Una referencia de acotación elegida: letra (A/B/C), tipo, dirección (normal del
/// plano o eje) y la razón legible de por qué se eligió.</summary>
public sealed record Datum(string Letter, DatumKind Kind, Vec3 Direction, string Reason);

/// <summary>Plan de referencias de la pieza (siguientes.txt, motor 2 "Datum Selection Engine"):
/// las caras/ejes desde los que un delineante haría salir las cotas.</summary>
public sealed record DatumPlan(IReadOnlyList<Datum> Datums)
{
    public static readonly DatumPlan Empty = new(Array.Empty<Datum>());

    public bool IsEmpty => Datums.Count == 0;

    public string Summary() => IsEmpty
        ? "sin referencias (sin señal 3D)"
        : string.Join("; ", Datums.Select(d => $"Datum {d.Letter} = {d.Reason}"));
}

/// <summary>
/// Motor de SELECCIÓN DE REFERENCIAS (siguientes.txt, motor 2): «un delineante no empieza
/// acotando: empieza eligiendo referencias». Con la señal 3D disponible (feature recognition,
/// 82ª-84ª) elige de forma defendible y determinista:
/// <list type="bullet">
/// <item>Datum A (primario): la cara de MONTAJE mayor (donde se atornilla manda); si no hay,
/// el plano de APOYO mayor; si no, la cara plana mayor del cuerpo.</item>
/// <item>Datum B (secundario): la cara plana mayor PERPENDICULAR al datum A (el segundo lado
/// de la escuadra de referencia).</item>
/// <item>Datum C (eje): el eje de revolución si la pieza tiene tramo de eje reconocido
/// (torneada: todo sale del eje); si no, el eje del agujero ROSCADO mayor (interfaz) o, en su
/// defecto, del agujero de mayor Ø.</item>
/// </list>
/// NO decide dónde va cada cota (eso es del layout): describe DESDE DÓNDE acotaría un
/// delineante. Puro; consumo que cambie la salida = gated a corrida (misma disciplina que el
/// resto de motores documentales).
/// </summary>
public static class DatumSelectionEngine
{
    public static DatumPlan Select(
        Body3D body,
        IReadOnlyList<HoleFeature> holes,
        IReadOnlyList<FunctionalSurfaceFeature> surfaces,
        IReadOnlyList<ShaftFeature>? shafts = null)
    {
        var datums = new List<Datum>();

        // ── Datum A: plano primario ──────────────────────────────────────────────
        var primary = PickPrimaryPlane(body, surfaces);
        if (primary is { } a)
            datums.Add(new Datum("A", a.Kind, a.Face.Direction.Normalized(), a.Reason));

        // ── Datum B: plano mayor perpendicular al A ──────────────────────────────
        if (primary is { } p)
        {
            var secondary = body.PlanarFaces
                .Where(f => !ReferenceEquals(f, p.Face) &&
                            Vec3.ArePerpendicular(f.Direction, p.Face.Direction))
                .OrderByDescending(f => f.AreaCm2)
                .FirstOrDefault();
            if (secondary != null)
                datums.Add(new Datum("B", DatumKind.LargestPlane, secondary.Direction.Normalized(),
                    $"cara plana mayor perpendicular al datum A ({secondary.AreaCm2:0.#} cm²)"));
        }

        // ── Datum C: eje ─────────────────────────────────────────────────────────
        var axis = PickAxis(holes, shafts);
        if (axis is { } c)
            datums.Add(new Datum(datums.Count == 0 ? "A" : datums.Count == 1 ? "B" : "C",
                c.Kind, c.Direction, c.Reason));

        return datums.Count == 0 ? DatumPlan.Empty : new DatumPlan(datums);
    }

    private static (Face3D Face, DatumKind Kind, string Reason)? PickPrimaryPlane(
        Body3D body, IReadOnlyList<FunctionalSurfaceFeature> surfaces)
    {
        // Cara de montaje mayor > plano de apoyo mayor (área de la cara real del cuerpo).
        var functional = surfaces
            .OrderBy(s => s.Kind == FunctionalSurfaceKind.MountingFace ? 0 : 1)
            .ThenByDescending(s => body.Faces[s.FaceIndex].AreaCm2)
            .FirstOrDefault();
        if (functional != null)
        {
            var face = body.Faces[functional.FaceIndex];
            return functional.Kind == FunctionalSurfaceKind.MountingFace
                ? (face, DatumKind.MountingFace, $"cara de montaje mayor ({face.AreaCm2:0.#} cm²)")
                : (face, DatumKind.SupportPlane, $"plano de apoyo mayor ({face.AreaCm2:0.#} cm²)");
        }

        var largest = body.PlanarFaces.OrderByDescending(f => f.AreaCm2).FirstOrDefault();
        return largest == null ? null
            : (largest, DatumKind.LargestPlane, $"cara plana mayor del cuerpo ({largest.AreaCm2:0.#} cm²)");
    }

    private static (DatumKind Kind, Vec3 Direction, string Reason)? PickAxis(
        IReadOnlyList<HoleFeature> holes, IReadOnlyList<ShaftFeature>? shafts)
    {
        // Pieza torneada: el eje de revolución (tramo de eje más largo) manda.
        var shaft = shafts?.OrderByDescending(s => s.LengthCm).FirstOrDefault();
        if (shaft != null)
            return (DatumKind.ShaftAxis, shaft.Axis,
                $"eje de revolución (tramo Ø{shaft.DiameterCm:0.##} cm × {shaft.LengthCm:0.##} cm)");

        // Interfaz: el roscado mayor antes que el agujero mayor (lo que se atornilla posiciona).
        var hole = holes
            .OrderBy(h => h.Kind == HoleKind.Threaded ? 0 : 1)
            .ThenByDescending(h => h.DiameterCm)
            .FirstOrDefault();
        return hole == null ? null
            : (DatumKind.HoleAxis, hole.Axis,
                hole.Kind == HoleKind.Threaded
                    ? $"eje del agujero roscado mayor (Ø{hole.DiameterCm:0.##} cm)"
                    : $"eje del agujero mayor (Ø{hole.DiameterCm:0.##} cm)");
    }
}
