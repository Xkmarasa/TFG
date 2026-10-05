# eje_001: mueve el redondeo R1 al rincón del escalón Ø25→Ø30 y añade el chavetero 8×4×25 en el tramo Ø25.
# Requiere eje_001.ipt abierto en Inventor 2027 (con Revolution1 + Chamfer1 + Fillet1).
# Uso: powershell -ExecutionPolicy Bypass -File scripts\inventor\eje_001_detalles.ps1
$ErrorActionPreference = "Stop"
$interop = "C:\Program Files\Autodesk\Inventor 2027\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll"
[System.Reflection.Assembly]::LoadFrom($interop) | Out-Null

$src = @"
using System; using System.Text; using System.Runtime.InteropServices; using Inventor;
public static class Eje001Detalles {
  // Unidades internas de la API: cm.
  const double Tol = 1e-4;
  static bool Near(double a, double b) { return Math.Abs(a - b) < Tol; }

  public static string Run(string displayName) {
    var log = new StringBuilder();
    var app = (Application)Marshal.GetActiveObject("Inventor.Application");
    PartDocument doc = null;
    foreach (Document d in app.Documents) if (d.DisplayName.StartsWith(displayName)) doc = (PartDocument)d;
    if (doc == null) return "No está abierto " + displayName;
    var cd = doc.ComponentDefinition; var tg = app.TransientGeometry;
    log.AppendLine("Volumen inicial: " + Math.Round(cd.MassProperties.Volume, 4) + " cm3");

    // 0) Idempotencia: si ya hay un corte de chavetero previo, se borra junto con su boceto.
    foreach (ExtrudeFeature ex in cd.Features.ExtrudeFeatures) { log.AppendLine("Borrando corte previo " + ex.Name); ex.Delete(true, true, true); break; }
    foreach (PlanarSketch s in cd.Sketches) if (s.Name.IndexOf("chavetero", StringComparison.OrdinalIgnoreCase) >= 0) { log.AppendLine("Borrando boceto previo " + s.Name); s.Delete(); break; }

    // 1) Redondeo R1 en la arista CÓNCAVA x=90 mm (círculo r=12,5 mm, rincón Ø25/Ø30).
    //    Si el redondeo existente no está ahí, se borra y se recrea.
    bool filletOk = false;
    foreach (Edge e in cd.SurfaceBodies[1].Edges) { var c = e.Geometry as Circle; if (c != null && Near(c.Center.X, 8.9) && Near(c.Radius, 1.25)) filletOk = true; }
    if (!filletOk) {
      foreach (FilletFeature f in cd.Features.FilletFeatures) { log.AppendLine("Borrando " + f.Name); f.Delete(); break; }
      Edge rincon = null;
      foreach (Edge e in cd.SurfaceBodies[1].Edges) { var c = e.Geometry as Circle; if (c != null && Near(c.Center.X, 9.0) && Near(c.Radius, 1.25)) rincon = e; }
      if (rincon == null) return log + "No se encontró la arista del rincón (x=90, r=12,5)";
      var edges = app.TransientObjects.CreateEdgeCollection(); edges.Add(rincon);
      var fil = cd.Features.FilletFeatures.AddSimple(edges, "1 mm");
      log.AppendLine("Redondeo creado: " + fil.Name + " (R1 en x=90 mm, rincón Ø25/Ø30)");
    } else log.AppendLine("Redondeo ya en el rincón x=90 mm: sin cambios");

    // 2) Chavetero: plano de trabajo tangente al tramo Ø25 (paralelo a XZ, desplazado 12,5 mm).
    WorkPlane wp = null;
    foreach (WorkPlane w in cd.WorkPlanes) if (w.Name == "Plano chavetero") wp = w;
    if (wp == null) {
      var xz = cd.WorkPlanes[2]; // Origin: 1=YZ, 2=XZ, 3=XY
      wp = cd.WorkPlanes.AddByPlaneAndOffset(xz, "12.5 mm");
      if (((Plane)wp.Plane).RootPoint.Y < 0) wp.SetByPlaneAndOffset(xz, "-12.5 mm");
      wp.Name = "Plano chavetero"; wp.Visible = false;
    }
    log.AppendLine("Plano de trabajo a y=" + Math.Round(((Plane)wp.Plane).RootPoint.Y * 10, 2) + " mm");

    // Ranura (slot) de 25×8 mm centrada en x=60 mm: centros de arco a 60±8,5 mm, radio 4 mm.
    // El sentido de los arcos depende de la orientación del boceto respecto al modelo, así que se
    // prueba y se valida por el ÁREA del perfil (186,3 mm² = ranura; 85,7 mm² = arcos hacia dentro).
    const double AreaRanura = 1.3600 + Math.PI * 0.16; // cm²: 17×8 mm + círculo Ø8
    PlanarSketch sk = null; Profile prof = null;
    foreach (var ccw in new[] { true, false }) {
      sk = cd.Sketches.Add(wp); sk.Name = "Boceto chavetero";
      Func<double, double, Point2d> P = (x, z) => sk.ModelToSketchSpace(tg.CreatePoint(x, 1.25, z));
      var l1 = sk.SketchLines.AddByTwoPoints(P(5.15, -0.4), P(6.85, -0.4));
      var l2 = sk.SketchLines.AddByTwoPoints(P(5.15, 0.4), P(6.85, 0.4));
      sk.SketchArcs.AddByCenterStartEndPoint(P(5.15, 0), l1.StartSketchPoint, l2.StartSketchPoint, ccw);
      sk.SketchArcs.AddByCenterStartEndPoint(P(6.85, 0), l1.EndSketchPoint, l2.EndSketchPoint, !ccw);
      prof = sk.Profiles.AddForSolid();
      var area = prof.RegionProperties.Area;
      log.AppendLine("Perfil de la ranura (ccw=" + ccw + "): área " + Math.Round(area * 100, 1) + " mm2 (teórica " + Math.Round(AreaRanura * 100, 1) + ")");
      if (Math.Abs(area - AreaRanura) < 0.005) break;
      sk.Delete(); sk = null; prof = null;
    }
    if (prof == null) return log + "No se obtuvo el perfil de ranura correcto";

    // Corte de 4 mm hacia el interior del eje; se prueba una dirección y, si no corta, la otra.
    var v0 = cd.MassProperties.Volume; ExtrudeFeature cut = null;
    foreach (var dir in new[] { PartFeatureExtentDirectionEnum.kNegativeExtentDirection, PartFeatureExtentDirectionEnum.kPositiveExtentDirection }) {
      try {
        var def = cd.Features.ExtrudeFeatures.CreateExtrudeDefinition(prof, PartFeatureOperationEnum.kCutOperation);
        def.SetDistanceExtent("4 mm", dir);
        cut = cd.Features.ExtrudeFeatures.Add(def);
        if (cd.MassProperties.Volume < v0 - 1e-6) break;
        cut.Delete(); cut = null;
      } catch { cut = null; }
    }
    if (cut == null) return log + "No se pudo crear el corte del chavetero";
    cut.Name = "Chavetero 8x4x25";
    log.AppendLine("Chavetero creado: volumen retirado " + Math.Round((v0 - cd.MassProperties.Volume) * 1000, 1) + " mm3");

    doc.Update(); doc.Save();
    var r = cd.SurfaceBodies[1].RangeBox;
    log.AppendLine("Volumen final: " + Math.Round(cd.MassProperties.Volume, 4) + " cm3 · caras: " + cd.SurfaceBodies[1].Faces.Count);
    log.AppendLine("Caja (mm): X " + Math.Round(r.MinPoint.X*10,2) + ".." + Math.Round(r.MaxPoint.X*10,2) + "  Y " + Math.Round(r.MinPoint.Y*10,2) + ".." + Math.Round(r.MaxPoint.Y*10,2));
    foreach (PartFeature f in cd.Features) log.AppendLine("  " + f.Name + " · health=" + f.HealthStatus);
    log.AppendLine("Guardado: " + doc.FullFileName);
    return log.ToString();
  }
}
"@
Add-Type -TypeDefinition $src -ReferencedAssemblies $interop
[Eje001Detalles]::Run("eje_001")
