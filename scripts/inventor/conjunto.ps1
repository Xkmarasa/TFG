# Inventario de un conjunto de Inventor y de sus planos (sesión de Inventor abierta o la arranca sin ventana). Nunca
# guarda nada: abre los archivos sin ventana y los cierra sin guardar.
#
# Comprueba que el conjunto se lee entero: recorre todas sus referencias (subconjuntos y piezas) y anota las que
# faltan; cuenta las apariciones de cada pieza (como una lista de materiales por piezas) y marca las de Content Center.
# De cada plano dado anota sus hojas, vistas por tipo, cotas, globos, listas de piezas, el modelo de cada vista y las
# referencias que faltan. Salida: un JSON con el conjunto, las piezas y los planos.
#   powershell -ExecutionPolicy Bypass -File scripts\inventor\conjunto.ps1 <conjunto.iam> <salida.json> [<plano.idw> ...] [-Nueva]
# -Nueva arranca una instancia propia de Inventor (visible) y la cierra al terminar si no queda nada con cambios.
param([Parameter(Mandatory)][string]$Conjunto, [Parameter(Mandatory)][string]$Salida, [switch]$Nueva,
      [Parameter(ValueFromRemainingArguments)][string[]]$Planos)
$ErrorActionPreference = "Stop"
$interop = "C:\Program Files\Autodesk\Inventor 2027\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll"
[System.Reflection.Assembly]::LoadFrom($interop) | Out-Null

$src = @"
using System; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic;
using System.Runtime.InteropServices; using Inventor;
public static class InventarioConjunto {
  static string J(string s) { return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }

  static Application App(bool nueva) {
    if (!nueva) try { return (Application)Marshal.GetActiveObject("Inventor.Application"); } catch (COMException) { }
    {
      var app = (Application)Activator.CreateInstance(Type.GetTypeFromProgID("Inventor.Application"));
      // Visible, como SyntheticGen (Inv.Connect): arrancado sin ventana no se registra como activo, y la siguiente
      // orden arrancaría otro Inventor. Recién arrancado tarda en aceptar documentos (E_FAIL al abrir).
      app.Visible = true;
      for (int i = 0; i < 120 && !app.Ready; i++) System.Threading.Thread.Sleep(1000);
      return app;
    }
  }

  // Recorre las referencias de un archivo y de todo lo que referencia; anota las que faltan.
  static void Referencias(Inventor.File f, HashSet<string> vistos, List<string> faltan) {
    foreach (FileDescriptor fd in f.ReferencedFileDescriptors) {
      if (fd.ReferenceMissing) { if (!faltan.Contains(fd.FullFileName)) faltan.Add(fd.FullFileName); continue; }
      if (fd.ReferencedFile != null && vistos.Add(fd.FullFileName)) Referencias(fd.ReferencedFile, vistos, faltan);
    }
  }

  public static string Ejecutar(string iam, string[] planos, bool nueva) {
    var app = App(nueva); bool silencio = app.SilentOperation; app.SilentOperation = true;
    var sb = new StringBuilder("{");
    try {
      var doc = (AssemblyDocument)app.Documents.Open(iam, false);
      try {
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var faltan = new List<string>();
        Referencias(doc.File, vistos, faltan);
        var cuenta = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var cc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int suprimidas = 0;
        foreach (ComponentOccurrence o in doc.ComponentDefinition.Occurrences.AllLeafOccurrences) {
          if (o.Suppressed) { suprimidas++; continue; }
          var d = o.Definition.Document as Document; if (d == null) continue;
          var n = d.FullFileName; cuenta[n] = cuenta.ContainsKey(n) ? cuenta[n] + 1 : 1;
          var pd = d as PartDocument;
          if (pd != null) { try { if (pd.ComponentDefinition.IsContentMember) cc.Add(n); } catch { } }
        }
        int subconjuntos = 0;
        foreach (Document d in doc.AllReferencedDocuments) if (d.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject) subconjuntos++;
        sb.Append("\"conjunto\":" + J(iam) + ",\"archivos_referenciados\":" + vistos.Count + ",\"subconjuntos\":" + subconjuntos
          + ",\"piezas_distintas\":" + cuenta.Count + ",\"apariciones\":" + cuenta.Values.Sum() + ",\"suprimidas\":" + suprimidas
          + ",\"content_center\":" + cc.Count + ",\"faltan\":[" + string.Join(",", faltan.Select(J)) + "],\"piezas\":[");
        sb.Append(string.Join(",", cuenta.OrderBy(k => k.Key).Select(k => "{\"ruta\":" + J(k.Key) + ",\"cantidad\":" + k.Value
          + ",\"content_center\":" + (cc.Contains(k.Key) ? "true" : "false") + "}")));
        sb.Append("]");
      } finally { doc.Close(true); }

      sb.Append(",\"planos\":[");
      bool primero = true;
      foreach (var ruta in planos) {
        if (!primero) sb.Append(","); primero = false;
        sb.Append("{\"ruta\":" + J(ruta));
        DrawingDocument dd = null;
        try {
          dd = (DrawingDocument)app.Documents.Open(ruta, false);
          var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var faltan = new List<string>();
          Referencias(dd.File, vistos, faltan);
          sb.Append(",\"faltan\":[" + string.Join(",", faltan.Select(J)) + "],\"hojas\":[");
          bool ph = true;
          foreach (Sheet s in dd.Sheets) {
            if (!ph) sb.Append(","); ph = false;
            var tipos = new Dictionary<string, int>(); var modelos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DrawingView v in s.DrawingViews) {
              var t = v.ViewType.ToString().Replace("k", "").Replace("DrawingViewType", "");
              tipos[t] = tipos.ContainsKey(t) ? tipos[t] + 1 : 1;
              try { modelos.Add(v.ReferencedDocumentDescriptor.FullDocumentName); } catch { }
            }
            sb.Append("{\"nombre\":" + J(s.Name) + ",\"cotas\":" + s.DrawingDimensions.Count + ",\"globos\":" + s.Balloons.Count
              + ",\"listas_piezas\":" + s.PartsLists.Count + ",\"vistas\":{" + string.Join(",", tipos.Select(k => J(k.Key) + ":" + k.Value))
              + "},\"modelos\":[" + string.Join(",", modelos.Select(J)) + "]}");
          }
          sb.Append("]");
        }
        catch (Exception e) { sb.Append(",\"error\":" + J(e.Message)); }
        finally { if (dd != null) dd.Close(true); }
        sb.Append("}");
      }
      sb.Append("]");
    } finally {
      app.SilentOperation = silencio;
      if (nueva) { bool sucio = false; foreach (Document d in app.Documents) if (d.Dirty) sucio = true; if (!sucio) app.Quit(); }
    }
    return sb.Append("}").ToString();
  }
}
"@
Add-Type -TypeDefinition $src -ReferencedAssemblies $interop, "System.Core"
$json = [InventarioConjunto]::Ejecutar((Resolve-Path $Conjunto).Path, [string[]]@($Planos | Where-Object { $_ } | ForEach-Object { (Resolve-Path $_).Path }), $Nueva.IsPresent)
New-Item -ItemType Directory -Force (Split-Path -Parent $Salida) | Out-Null
[IO.File]::WriteAllText($Salida, $json, (New-Object Text.UTF8Encoding $false))
Write-Host "Inventario: $Salida"
