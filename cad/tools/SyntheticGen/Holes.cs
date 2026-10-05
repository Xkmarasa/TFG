using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// Taladros como HoleFeature (semántica de taladro en el árbol del modelo: pasante, roscado o cajeado).
/// Lección de la sonda (--probe-hole): el boceto va en la cara de ENTRADA y la dirección positiva taladra
/// hacia el material; un intento fallido deja los puntos inservibles, así que cada intento usa un boceto nuevo.
/// Si Inventor no lo acepta, se recurre a extrusión de corte (y rosca cosmética si procede).
/// </summary>
public static class Holes
{
    public enum Tipo { Pasante, Roscado, Cajeado }

    public sealed record Resultado(PartFeature Feature, bool EsHoleFeature);

    public static Resultado Crear(Application app, PartComponentDefinition cd, Face entrada, IReadOnlyList<Point> centros,
        double diametro, string nombre, Action<string> log, Tipo tipo = Tipo.Pasante, string? rosca = null,
        double? dCajeado = null, double? profCajeado = null)
    {
        var f0 = cd.SurfaceBodies[1].Faces.Count;
        foreach (var dir in new[] { PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureExtentDirectionEnum.kNegativeExtentDirection })
        {
            PlanarSketch? sk = null;
            try
            {
                sk = cd.Sketches.Add(entrada);
                var pts = app.TransientObjects.CreateObjectCollection();
                foreach (var c in centros) pts.Add(sk.SketchPoints.Add(sk.ModelToSketchSpace(c), true));
                var place = cd.Features.HoleFeatures.CreateSketchPlacementDefinition(pts);
                HoleFeature h;
                switch (tipo)
                {
                    case Tipo.Roscado:
                        var tap = cd.Features.HoleFeatures.CreateTapInfo(true, "ISO Metric profile", rosca!, "6H", true, Type.Missing);
                        h = cd.Features.HoleFeatures.AddDrilledByThroughAllExtent(place, tap, dir);
                        break;
                    case Tipo.Cajeado:
                        h = cd.Features.HoleFeatures.AddCBoreByThroughAllExtent(place, $"{diametro} mm", dir, $"{dCajeado} mm", $"{profCajeado} mm");
                        break;
                    default:
                        h = cd.Features.HoleFeatures.AddDrilledByThroughAllExtent(place, $"{diametro} mm", dir);
                        break;
                }
                (cd.Document as PartDocument)?.Update();
                if (cd.SurfaceBodies[1].Faces.Count >= f0 + centros.Count) { h.Name = nombre; return new Resultado((PartFeature)h, true); }
                h.Delete();
            }
            catch { try { sk?.Delete(); } catch { } }
        }
        log($"    · {nombre}: HoleFeature no aceptado; se usa extrusión de corte");
        return new Resultado(Corte(app, cd, entrada, centros, diametro, nombre, tipo, rosca, dCajeado, profCajeado, log), false);
    }

    static PartFeature Corte(Application app, PartComponentDefinition cd, Face entrada, IReadOnlyList<Point> centros, double diametro, string nombre,
        Tipo tipo, string? rosca, double? dCajeado, double? profCajeado, Action<string> log)
    {
        var sk = cd.Sketches.Add(entrada);
        foreach (var c in centros) sk.SketchCircles.AddByCenterRadius(sk.ModelToSketchSpace(c), Cm(diametro / 2));
        var feat = CutProfile(cd, sk.Profiles.AddForSolid(), null) ?? throw new InvalidOperationException($"No se pudo cortar: {nombre}");
        feat.Name = nombre;
        if (tipo == Tipo.Cajeado && dCajeado is double dc && profCajeado is double pc)
        {
            var s2 = cd.Sketches.Add(entrada);
            foreach (var c in centros) s2.SketchCircles.AddByCenterRadius(s2.ModelToSketchSpace(c), Cm(dc / 2));
            (CutProfile(cd, s2.Profiles.AddForSolid(), $"{pc} mm") ?? throw new InvalidOperationException("No se pudieron cortar los cajeados")).Name = nombre + " (cajeado)";
        }
        if (tipo == Tipo.Roscado && rosca != null)
        {
            var info = (ThreadInfo)cd.Features.ThreadFeatures.CreateStandardThreadInfo(true, true, "ISO Metric profile", rosca, "6H");
            foreach (Face f in cd.SurfaceBodies[1].Faces)
            {
                if (f.Geometry is not Cylinder cy || Math.Abs(cy.Radius - Cm(diametro / 2)) > 1e-6) continue;
                Edge? borde = null;
                foreach (Edge e in f.Edges) if (e.Geometry is Circle) { borde = e; break; }
                if (borde != null) cd.Features.ThreadFeatures.Add(f, borde, info, false, true, Type.Missing, Type.Missing);
            }
        }
        return feat;
    }

    /// <summary>Corte por extrusión (pasante si depth es null) probando ambas direcciones; valida que retire material.</summary>
    public static PartFeature? CutProfile(PartComponentDefinition cd, Profile prof, string? depth)
    {
        var v0 = cd.MassProperties.Volume;
        foreach (var dir in new[] { PartFeatureExtentDirectionEnum.kNegativeExtentDirection, PartFeatureExtentDirectionEnum.kPositiveExtentDirection })
        {
            try
            {
                var def = cd.Features.ExtrudeFeatures.CreateExtrudeDefinition(prof, PartFeatureOperationEnum.kCutOperation);
                if (depth == null) def.SetThroughAllExtent(dir); else def.SetDistanceExtent(depth, dir);
                var ex = cd.Features.ExtrudeFeatures.Add(def);
                if (cd.MassProperties.Volume < v0 - 1e-6) return (PartFeature)ex;
                ex.Delete();
            }
            catch { }
        }
        return null;
    }
}
