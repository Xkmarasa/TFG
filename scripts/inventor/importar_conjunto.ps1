# Convierte un conjunto de otro CAD (STEP, SolidWorks .sldasm, NX .prt) en un conjunto de Inventor (.iam) con sus piezas
# (.ipt) en una carpeta nueva. No cambia el archivo de origen. Usa el traductor de Inventor del formato de entrada.
#
#   powershell -ExecutionPolicy Bypass -File scripts\inventor\importar_conjunto.ps1 opciones <entrada>
#       lista las opciones del traductor con sus valores por defecto (para revisar qué se va a hacer)
#   powershell -ExecutionPolicy Bypass -File scripts\inventor\importar_conjunto.ps1 importar <entrada> <carpeta_salida> [-Nueva]
#       guarda cada componente como .ipt/.iam en la carpeta y el conjunto como <nombre>.iam
#   powershell -ExecutionPolicy Bypass -File scripts\inventor\importar_conjunto.ps1 reubicar <conjunto.iam>
#       enlaza con la copia de la carpeta del conjunto toda referencia que apunte fuera de ella, y guarda
#
# -Nueva arranca una instancia propia de Inventor (visible) en lugar de engancharse a la que esté abierta; la cierra al
# terminar si no queda ningún documento con cambios.
param([Parameter(Mandatory)][string]$Modo, [Parameter(Mandatory)][string]$Entrada, [string]$Salida, [switch]$Nueva)
$ErrorActionPreference = "Stop"
$interop = "C:\Program Files\Autodesk\Inventor 2027\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll"
[System.Reflection.Assembly]::LoadFrom($interop) | Out-Null

$src = @"
using System; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic;
using System.Runtime.InteropServices; using Inventor;
public static class ImportarConjunto {
  public static Application App(bool nueva) {
    if (!nueva) try { return (Application)Marshal.GetActiveObject("Inventor.Application"); } catch (COMException) { }
    var app = (Application)Activator.CreateInstance(Type.GetTypeFromProgID("Inventor.Application"));
    app.Visible = true;
    for (int i = 0; i < 180 && !app.Ready; i++) System.Threading.Thread.Sleep(1000);
    return app;
  }

  static TranslatorAddIn Traductor(Application app, string ruta) {
    var ext = System.IO.Path.GetExtension(ruta).ToLowerInvariant();
    string clave = ext == ".stp" || ext == ".step" ? "STEP" : ext == ".sldasm" || ext == ".sldprt" ? "SolidWorks" : ext == ".prt" ? "NX" : null;
    if (clave == null) throw new ArgumentException("Formato no admitido: " + ext);
    foreach (ApplicationAddIn a in app.ApplicationAddIns) {
      var t = a as TranslatorAddIn;
      if (t != null && a.DisplayName.IndexOf(clave, StringComparison.OrdinalIgnoreCase) >= 0) { if (!a.Activated) a.Activate(); return t; }
    }
    throw new InvalidOperationException("No hay traductor de " + clave);
  }

  static void Preparar(Application app, string ruta, out TranslatorAddIn t, out DataMedium medio, out TranslationContext ctx, out NameValueMap opc) {
    t = Traductor(app, ruta);
    medio = app.TransientObjects.CreateDataMedium(); medio.FileName = ruta;
    ctx = app.TransientObjects.CreateTranslationContext(); ctx.Type = IOMechanismEnum.kFileBrowseIOMechanism;
    opc = app.TransientObjects.CreateNameValueMap();
    t.get_HasOpenOptions(medio, ctx, opc);   // propiedad con parámetros en la interop: rellena las opciones por defecto
  }

  public static string Opciones(bool nueva, string ruta) {
    var app = App(nueva); app.SilentOperation = true; TranslatorAddIn t; DataMedium m; TranslationContext c; NameValueMap o;
    Preparar(app, ruta, out t, out m, out c, out o);
    var sb = new StringBuilder("Traductor: " + ((ApplicationAddIn)t).DisplayName + "\n");
    for (int i = 1; i <= o.Count; i++) { object v = null; try { v = o.Value[o.Name[i]]; } catch { } sb.Append("  " + o.Name[i] + " = " + v + "\n"); }
    if (nueva) app.Quit();
    return sb.ToString();
  }

  static string SinExtension(string s) {
    foreach (var e in new[] { ".ipt", ".iam", ".sldprt", ".sldasm", ".prt", ".stp", ".step" })
      if (s.EndsWith(e, StringComparison.OrdinalIgnoreCase)) return s.Substring(0, s.Length - e.Length);
    return s;
  }

  static string Limpio(string s) {
    foreach (var ch in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(ch, '_');
    return s.Trim().TrimEnd('.');
  }

  // Enlaza con su copia de la carpeta del conjunto toda referencia que apunte fuera de ella (por la ruta antigua si se
  // conoce; si no, por el nombre del archivo) y guarda lo que cambie.
  static string Reubicar(Document top, string dir, Dictionary<string, string> mapa) {
    var log = new StringBuilder(); int cambiadas = 0, sinCopia = 0;
    var conjuntos = new List<Document> { top };
    foreach (Document d in top.AllReferencedDocuments) if (d.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject) conjuntos.Add(d);
    foreach (var a in conjuntos)
      foreach (FileDescriptor fd in a.File.ReferencedFileDescriptors) {
        var viejo = fd.FullFileName;
        if (viejo.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) continue;
        string nuevo;
        if (!mapa.TryGetValue(viejo, out nuevo)) nuevo = System.IO.Path.Combine(dir, Limpio(SinExtension(System.IO.Path.GetFileName(viejo))) + System.IO.Path.GetExtension(viejo));
        if (!System.IO.File.Exists(nuevo)) { sinCopia++; log.Append("sin copia en la carpeta: " + viejo + "\n"); continue; }
        fd.ReplaceReference(nuevo); cambiadas++;
      }
    if (cambiadas > 0) top.Save2(true);
    log.Append("referencias reubicadas: " + cambiadas + (sinCopia > 0 ? ", sin copia: " + sinCopia : "") + "\n");
    return log.ToString();
  }

  public static string ReubicarArchivo(string iam) {
    var app = App(false); bool silencio = app.SilentOperation; app.SilentOperation = true;
    try {
      var doc = app.Documents.Open(iam, false);
      try {
        var dir = System.IO.Path.GetDirectoryName(iam) + "\\";
        return Reubicar(doc, dir, new Dictionary<string, string>());
      } finally { doc.Close(true); }
    } finally { app.SilentOperation = silencio; }
  }

  public static string Importar(bool nueva, string ruta, string salida) {
    var app = App(nueva); bool silencio = app.SilentOperation; app.SilentOperation = true;
    System.IO.Directory.CreateDirectory(salida);
    var log = new StringBuilder();
    try {
      TranslatorAddIn t; DataMedium m; TranslationContext c; NameValueMap o;
      Preparar(app, ruta, out t, out m, out c, out o);
      // Convertir (no referenciar el archivo de origen) y guardar cada componente al cargarlo en la carpeta de salida
      // (nombres de las opciones de los traductores de Inventor 2027; ver el modo «opciones»)
      var dir = salida.EndsWith("\\") ? salida : salida + "\\";
      foreach (var kv in new Dictionary<string, object> { {"AssociativeImport", false}, {"EnableSaveComponentDuringLoad", false},
          {"ComponentDestFolder", dir}, {"AssemDestFolder", dir}, {"SaveAssemSeperateFolder", false}, {"SaveInSubFolder", false}, {"EmbedInDocument", false}, {"SaveToDisk", false} }) {
        bool existe = false; for (int i = 1; i <= o.Count; i++) if (o.Name[i] == kv.Key) existe = true;
        if (existe) { o.Value[kv.Key] = kv.Value; log.Append("opción " + kv.Key + " = " + kv.Value + "\n"); } else log.Append("sin opción " + kv.Key + "\n");
      }
      object destino;
      t.Open(m, c, o, out destino);
      var doc = destino as Document;
      if (doc == null) throw new InvalidOperationException("El traductor no devolvió un documento");
      log.Append("abierto: " + doc.DocumentType + " " + doc.DisplayName + "\n");
      // Guardar cada componente en la carpeta de salida: primero las piezas y después los subconjuntos, de abajo arriba. Si se
      // guarda un subconjunto antes que sus piezas, Inventor guarda esas piezas en la carpeta por defecto (la del origen) y el
      // subconjunto queda apuntando allí.
      var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
      var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
      int guardados = 0;
      Func<Document, bool> enSalida = d => !string.IsNullOrEmpty(d.FullFileName) && System.IO.File.Exists(d.FullFileName)
                                           && d.FullFileName.StartsWith(dir, StringComparison.OrdinalIgnoreCase);
      Action<Document> guardar = d => {
        var ext = d.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject ? ".iam" : ".ipt";
        var nombre = Limpio(SinExtension(d.DisplayName)); var destinoArchivo = System.IO.Path.Combine(salida, nombre + ext);
        for (int k = 2; usados.Contains(destinoArchivo) || System.IO.File.Exists(destinoArchivo); k++) destinoArchivo = System.IO.Path.Combine(salida, nombre + "_" + k + ext);
        usados.Add(destinoArchivo);
        if (!string.IsNullOrEmpty(d.FullFileName)) mapa[d.FullFileName] = destinoArchivo;
        d.SaveAs(destinoArchivo, false); guardados++;
      };
      var todos = new List<Document>(); foreach (Document d in doc.AllReferencedDocuments) todos.Add(d);
      foreach (var d in todos) if (d.DocumentType != DocumentTypeEnum.kAssemblyDocumentObject && !enSalida(d)) guardar(d);
      var pendientes = todos.Where(d => d.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject && !enSalida(d)).ToList();
      while (pendientes.Count > 0) {
        var listos = pendientes.Where(a => a.ReferencedDocuments.Cast<Document>().All(enSalida)).ToList();
        if (listos.Count == 0) listos = pendientes.ToList();   // no debería pasar (un conjunto no se referencia a sí mismo)
        foreach (var a in listos) guardar(a);
        pendientes.RemoveAll(listos.Contains);
      }
      var iam = System.IO.Path.Combine(salida, Limpio(System.IO.Path.GetFileNameWithoutExtension(ruta)) + (doc.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject ? ".iam" : ".ipt"));
      doc.SaveAs(iam, false);
      log.Append(Reubicar(doc, dir, mapa));
      int piezas = 0, conjuntos = 0;
      foreach (Document d in doc.AllReferencedDocuments) { if (d.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject) conjuntos++; else piezas++; }
      log.Append("guardado: " + iam + "\ncomponentes guardados aparte: " + guardados + "\nreferenciados: " + piezas + " piezas, " + conjuntos + " subconjuntos\n");
      doc.Close(true);
    } finally {
      app.SilentOperation = silencio;
      if (nueva) { bool sucio = false; foreach (Document d in app.Documents) if (d.Dirty) sucio = true; if (!sucio) app.Quit(); else log.Append("Inventor queda abierto: hay documentos con cambios\n"); }
    }
    return log.ToString();
  }
}
"@
Add-Type -TypeDefinition $src -ReferencedAssemblies $interop, "System.Core"
$ruta = (Resolve-Path $Entrada).Path
if ($Modo -eq "opciones") { [ImportarConjunto]::Opciones($Nueva.IsPresent, $ruta) }
elseif ($Modo -eq "importar") {
  if (-not $Salida) { throw "Falta la carpeta de salida" }
  if ((Test-Path $Salida) -and (Get-ChildItem $Salida -Force | Select-Object -First 1)) { throw "La carpeta de salida no está vacía: $Salida" }
  [ImportarConjunto]::Importar($Nueva.IsPresent, $ruta, [IO.Path]::GetFullPath($Salida))
}
elseif ($Modo -eq "reubicar") { [ImportarConjunto]::ReubicarArchivo($ruta) }
else { throw "Modo desconocido: $Modo" }
