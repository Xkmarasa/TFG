# Referencias externas en Inventor 2027 (sesión abierta). Nunca guarda los archivos originales.
#
# Modo inspeccionar: abre cada modelo de la lista (una ruta por línea), mide unidades, caja (mm), sólidos,
#   volumen y tipos de cara, guarda una imagen isométrica (PNG) y cierra sin guardar. Salida: JSON por línea.
#   powershell -ExecutionPolicy Bypass -File scripts\inventor\referencias_externas.ps1 inspeccionar <lista.txt> <salida.jsonl> <carpeta_png>
#
# Modo separar: abre un STEP de conjunto y exporta a STEP cada pieza cuyo nombre empieza por uno de los códigos
#   de la lista (líneas «código<TAB>nombre_de_salida»), en la carpeta indicada. Cierra sin guardar.
#   powershell -ExecutionPolicy Bypass -File scripts\inventor\referencias_externas.ps1 separar <conjunto.step> <codigos.txt> <carpeta_salida>
#
# Modo planos: abre cada .idw de la lista sin guardar y cuenta hojas, vistas por tipo, cotas, notas de taladro y
#   globos; anota formato, escala y modelo referenciado, y guarda una imagen de la primera hoja. Salida: JSON por línea.
#   powershell -ExecutionPolicy Bypass -File scripts\inventor\referencias_externas.ps1 planos <lista.txt> <salida.jsonl> <carpeta_png>
param([string]$Modo, [string]$A, [string]$B, [string]$C)
$ErrorActionPreference = "Stop"
$interop = "C:\Program Files\Autodesk\Inventor 2027\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll"
[System.Reflection.Assembly]::LoadFrom($interop) | Out-Null

$src = @"
using System; using System.IO; using System.Text; using System.Collections.Generic;
using System.Runtime.InteropServices; using Inventor;
public static class RefExternas {
  static string J(string s) { return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }
  static string N(double v) { return Math.Round(v, 3).ToString(System.Globalization.CultureInfo.InvariantCulture); }

  static Application App() { return (Application)Marshal.GetActiveObject("Inventor.Application"); }

  static string Medir(Application app, Document doc, string png) {
    var sb = new StringBuilder();
    Box box = null; int cuerpos = 0; double vol = 0; var caras = new Dictionary<string, int>();
    if (doc.DocumentType == DocumentTypeEnum.kPartDocumentObject) {
      var cd = ((PartDocument)doc).ComponentDefinition;
      box = cd.RangeBox; cuerpos = cd.SurfaceBodies.Count;
      try { vol = cd.MassProperties.Volume * 1000.0; } catch { }
      foreach (SurfaceBody b in cd.SurfaceBodies)
        foreach (Face f in b.Faces) { var k = f.SurfaceType.ToString().Replace("Surface", "").Replace("k", ""); caras[k] = caras.ContainsKey(k) ? caras[k] + 1 : 1; }
    } else if (doc.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject) {
      var cd = ((AssemblyDocument)doc).ComponentDefinition; box = cd.RangeBox; cuerpos = -cd.Occurrences.Count;
    }
    sb.Append("\"tipo\":" + J(doc.DocumentType.ToString()) + ",\"unidad\":" + J(doc.UnitsOfMeasure.LengthUnits.ToString()));
    if (box != null) {
      double dx = (box.MaxPoint.X - box.MinPoint.X) * 10, dy = (box.MaxPoint.Y - box.MinPoint.Y) * 10, dz = (box.MaxPoint.Z - box.MinPoint.Z) * 10;
      sb.Append(",\"caja_mm\":[" + N(dx) + "," + N(dy) + "," + N(dz) + "]");
    }
    // Caja ajustada a partir de las facetas: RangeBox usa los puntos de control de las superficies B-spline y
    // puede salir varios mm mayor (filetes helicoidales, superficies libres).
    if (doc.DocumentType == DocumentTypeEnum.kPartDocumentObject) {
      try {
        double[] mn = { double.MaxValue, double.MaxValue, double.MaxValue }, mx = { double.MinValue, double.MinValue, double.MinValue };
        foreach (SurfaceBody b in ((PartDocument)doc).ComponentDefinition.SurfaceBodies) {
          // La API COM exige arrays ya creados (si llegan nulos: DISP_E_TYPEMISMATCH)
          int nv = 0, nf = 0; double[] vc = new double[] { }, nn = new double[] { }; int[] idx = new int[] { };
          b.CalculateFacets(0.01, out nv, out nf, out vc, out nn, out idx);
          for (int i = 0; i + 2 < vc.Length; i += 3) for (int k = 0; k < 3; k++) { mn[k] = Math.Min(mn[k], vc[i + k]); mx[k] = Math.Max(mx[k], vc[i + k]); }
        }
        if (mn[0] < double.MaxValue)
          sb.Append(",\"caja_facetas_mm\":[" + N((mx[0] - mn[0]) * 10) + "," + N((mx[1] - mn[1]) * 10) + "," + N((mx[2] - mn[2]) * 10) + "]");
      } catch (Exception e) { sb.Append(",\"caja_facetas_error\":" + J(e.Message)); }
    }
    sb.Append(",\"cuerpos\":" + cuerpos + ",\"volumen_mm3\":" + N(vol) + ",\"caras\":{");
    bool prim = true; foreach (var kv in caras) { sb.Append((prim ? "" : ",") + J(kv.Key) + ":" + kv.Value); prim = false; }
    sb.Append("}");
    if (png != null) {
      try {
        var v = app.ActiveView; var cam = v.Camera;
        cam.ViewOrientationType = ViewOrientationTypeEnum.kIsoTopRightViewOrientation; cam.Fit(); cam.Apply();
        v.SaveAsBitmap(png, 900, 650); sb.Append(",\"imagen\":" + J(png));
      } catch (Exception e) { sb.Append(",\"imagen_error\":" + J(e.Message)); }
    }
    return sb.ToString();
  }

  public static string Inspeccionar(string lista, string salida, string carpetaPng) {
    var app = App(); bool silent = app.SilentOperation; app.SilentOperation = true;
    System.IO.Directory.CreateDirectory(carpetaPng);
    int ok = 0, err = 0;
    using (var w = new StreamWriter(salida, false, new UTF8Encoding(false))) {
      foreach (var raw in System.IO.File.ReadAllLines(lista, Encoding.UTF8)) {
        var ruta = raw.Trim(); if (ruta.Length == 0) continue;
        Document doc = null;
        try {
          doc = app.Documents.Open(ruta, true);
          var png = System.IO.Path.Combine(carpetaPng, System.IO.Path.GetFileNameWithoutExtension(ruta) + ".png");
          w.WriteLine("{\"ruta\":" + J(ruta) + "," + Medir(app, doc, png) + "}"); ok++;
        } catch (Exception e) { w.WriteLine("{\"ruta\":" + J(ruta) + ",\"error\":" + J(e.Message) + "}"); err++; }
        finally { if (doc != null) try { doc.Close(true); } catch { } }
        w.Flush();
      }
    }
    app.SilentOperation = silent;
    return "inspeccionados " + ok + ", errores " + err;
  }

  public static string Planos(string lista, string salida, string carpetaPng) {
    var app = App(); bool silent = app.SilentOperation; app.SilentOperation = true;
    System.IO.Directory.CreateDirectory(carpetaPng);
    int ok = 0, err = 0;
    using (var w = new StreamWriter(salida, false, new UTF8Encoding(false))) {
      foreach (var raw in System.IO.File.ReadAllLines(lista, Encoding.UTF8)) {
        var ruta = raw.Trim(); if (ruta.Length == 0) continue;
        DrawingDocument doc = null;
        try {
          doc = (DrawingDocument)app.Documents.Open(ruta, true);
          var sb = new StringBuilder("{\"ruta\":" + J(ruta) + ",\"hojas\":[");
          bool primeraHoja = true;
          foreach (Sheet s in doc.Sheets) {
            var vistas = new Dictionary<string, int>(); var modelos = new SortedSet<string>(); var escalas = new SortedSet<string>();
            foreach (DrawingView v in s.DrawingViews) {
              var k = v.ViewType.ToString().Replace("DrawingViewType", "").Replace("k", "");
              vistas[k] = vistas.ContainsKey(k) ? vistas[k] + 1 : 1;
              try { escalas.Add(v.ScaleString); } catch { }
              try { modelos.Add(System.IO.Path.GetFileName(v.ReferencedDocumentDescriptor.FullDocumentName)); } catch { }
            }
            int generales = -1, coordenadas = -1, cBase = -1, cCadena = -1, cCoord = -1;
            try { generales = s.DrawingDimensions.GeneralDimensions.Count; } catch { }
            try { coordenadas = s.DrawingDimensions.OrdinateDimensions.Count; } catch { }
            try { cBase = s.DrawingDimensions.BaselineDimensionSets.Count; } catch { }
            try { cCadena = s.DrawingDimensions.ChainDimensionSets.Count; } catch { }
            try { cCoord = s.DrawingDimensions.OrdinateDimensionSets.Count; } catch { }
            int notasTaladro = 0, globos = 0, listas = 0;
            try { notasTaladro = s.DrawingNotes.HoleThreadNotes.Count; } catch { }
            try { globos = s.Balloons.Count; } catch { }
            try { listas = s.PartsLists.Count; } catch { }
            sb.Append((primeraHoja ? "" : ",") + "{\"nombre\":" + J(s.Name) + ",\"formato\":" + J(s.Size.ToString().Replace("DrawingSheetSize", "").Replace("k", ""))
              + ",\"cotas\":" + s.DrawingDimensions.Count + ",\"cotas_tipos\":{\"generales\":" + generales + ",\"coordenadas\":" + coordenadas
              + ",\"conjuntos_linea_base\":" + cBase + ",\"conjuntos_cadena\":" + cCadena + ",\"conjuntos_coordenadas\":" + cCoord + "}"
              + ",\"notas_taladro\":" + notasTaladro + ",\"globos\":" + globos + ",\"listas_piezas\":" + listas
              + ",\"vistas\":{");
            bool p = true; foreach (var kv in vistas) { sb.Append((p ? "" : ",") + J(kv.Key) + ":" + kv.Value); p = false; }
            sb.Append("},\"escalas\":[" + string.Join(",", new List<string>(escalas).ConvertAll(J)) + "],\"modelos\":[" + string.Join(",", new List<string>(modelos).ConvertAll(J)) + "]}");
            primeraHoja = false;
          }
          sb.Append("]");
          try {
            doc.Sheets[1].Activate(); var v = app.ActiveView; v.Fit();
            var png = System.IO.Path.Combine(carpetaPng, System.IO.Path.GetFileNameWithoutExtension(ruta) + ".png");
            v.SaveAsBitmap(png, 1400, 1000); sb.Append(",\"imagen\":" + J(png));
          } catch (Exception e) { sb.Append(",\"imagen_error\":" + J(e.Message)); }
          w.WriteLine(sb.Append("}").ToString()); ok++;
        } catch (Exception e) { w.WriteLine("{\"ruta\":" + J(ruta) + ",\"error\":" + J(e.Message) + "}"); err++; }
        finally { if (doc != null) try { doc.Close(true); } catch { } }
        w.Flush();
      }
    }
    app.SilentOperation = silent;
    return "planos " + ok + ", errores " + err;
  }

  static void Hojas(ComponentOccurrences occs, List<ComponentOccurrence> res) {
    foreach (ComponentOccurrence o in occs) {
      if (o.DefinitionDocumentType == DocumentTypeEnum.kAssemblyDocumentObject) Hojas((ComponentOccurrences)o.SubOccurrences, res);
      else res.Add(o);
    }
  }

  public static string Separar(string conjunto, string codigos, string carpeta) {
    var app = App(); bool silent = app.SilentOperation; app.SilentOperation = true;
    System.IO.Directory.CreateDirectory(carpeta);
    var log = new StringBuilder();
    var pedidos = new Dictionary<string, string>();
    foreach (var l in System.IO.File.ReadAllLines(codigos, Encoding.UTF8)) { var p = l.Split('\t'); if (p.Length == 2) pedidos[p[0]] = p[1]; }
    var doc = (AssemblyDocument)app.Documents.Open(conjunto, true);
    try {
      var hojas = new List<ComponentOccurrence>(); Hojas(doc.ComponentDefinition.Occurrences, hojas);
      log.AppendLine("piezas en el conjunto: " + hojas.Count);
      var hechos = new HashSet<string>();
      foreach (var o in hojas) {
        var def = (Document)o.Definition.Document; var nombre = def.DisplayName;
        foreach (var kv in pedidos) {
          if (hechos.Contains(kv.Key) || nombre.IndexOf(kv.Key, StringComparison.OrdinalIgnoreCase) < 0) continue;
          var destino = System.IO.Path.Combine(carpeta, kv.Value);
          try { def.SaveAs(destino, true); hechos.Add(kv.Key); log.AppendLine("OK  " + kv.Key + " <- " + nombre + " -> " + kv.Value); }
          catch (Exception e) { log.AppendLine("ERR " + kv.Key + " <- " + nombre + ": " + e.Message); }
        }
      }
      foreach (var kv in pedidos) if (!hechos.Contains(kv.Key)) log.AppendLine("NO ENCONTRADO " + kv.Key + " (" + kv.Value + ")");
      log.AppendLine("exportadas " + hechos.Count + " de " + pedidos.Count);
      var nombres = new SortedSet<string>(); foreach (var o in hojas) nombres.Add(((Document)o.Definition.Document).DisplayName);
      System.IO.File.WriteAllLines(System.IO.Path.Combine(carpeta, "_piezas_del_conjunto.txt"), nombres, new UTF8Encoding(false));
    } finally { doc.Close(true); app.SilentOperation = silent; }
    return log.ToString();
  }
}
"@
Add-Type -TypeDefinition $src -ReferencedAssemblies $interop -Language CSharp
switch ($Modo) {
  "inspeccionar" { [RefExternas]::Inspeccionar((Resolve-Path $A).Path, [IO.Path]::GetFullPath($B), [IO.Path]::GetFullPath($C)) }
  "separar"      { [RefExternas]::Separar((Resolve-Path $A).Path, (Resolve-Path $B).Path, [IO.Path]::GetFullPath($C)) }
  "planos"       { [RefExternas]::Planos((Resolve-Path $A).Path, [IO.Path]::GetFullPath($B), [IO.Path]::GetFullPath($C)) }
  default        { "Modo desconocido: usa inspeccionar, separar o planos" }
}
