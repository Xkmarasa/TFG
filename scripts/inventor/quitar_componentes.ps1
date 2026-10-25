# Copia de un conjunto sin los componentes de primer nivel cuyo archivo coincide con un patrón (sesión de Inventor
# abierta). Sirve para quitar los modelos que no entran en el uso comercial, como la tornillería de McMaster-Carr del
# conjunto del NIST (dataset/externo/nist_mtc/fichas.json). No cambia el conjunto original: lo abre sin ventana, borra
# las apariciones en memoria, guarda una copia con otro nombre y lo cierra sin guardar.
#   powershell -ExecutionPolicy Bypass -File scripts\inventor\quitar_componentes.ps1 <conjunto.iam> <copia.iam> <patrón>
# <patrón> es una expresión regular sobre el nombre del archivo del componente (p. ej., '^\d{5}A\d{3}_').
param([Parameter(Mandatory)][string]$Conjunto, [Parameter(Mandatory)][string]$Copia, [Parameter(Mandatory)][string]$Patron)
$ErrorActionPreference = "Stop"
$interop = "C:\Program Files\Autodesk\Inventor 2027\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll"
[System.Reflection.Assembly]::LoadFrom($interop) | Out-Null

$src = @"
using System; using System.IO; using System.Collections.Generic; using System.Text.RegularExpressions;
using System.Runtime.InteropServices; using Inventor;
public static class QuitarComponentes {
  public static string Ejecutar(string iam, string copia, string patron) {
    var app = (Application)Marshal.GetActiveObject("Inventor.Application");
    bool silencio = app.SilentOperation; app.SilentOperation = true;
    var re = new Regex(patron, RegexOptions.IgnoreCase);
    var quitados = new List<string>(); int quedan = 0;
    try {
      var doc = (AssemblyDocument)app.Documents.Open(iam, false);
      try {
        var borrar = new List<ComponentOccurrence>();
        foreach (ComponentOccurrence o in doc.ComponentDefinition.Occurrences) {
          string arch; try { arch = ((Document)o.Definition.Document).FullFileName; } catch { quedan++; continue; }
          if (re.IsMatch(System.IO.Path.GetFileName(arch))) { borrar.Add(o); quitados.Add(System.IO.Path.GetFileName(arch)); } else quedan++;
        }
        foreach (var o in borrar) o.Delete();
        doc.SaveAs(copia, true);
      } finally { doc.Close(true); }
    } finally { app.SilentOperation = silencio; }
    var distintos = new SortedSet<string>(quitados, StringComparer.OrdinalIgnoreCase);
    return "Quitadas " + quitados.Count + " apariciones de " + distintos.Count + " archivos (" + string.Join(", ", distintos) + "); quedan " + quedan + ". Copia: " + copia;
  }
}
"@
Add-Type -TypeDefinition $src -ReferencedAssemblies $interop
[QuitarComponentes]::Ejecutar([IO.Path]::GetFullPath($Conjunto), [IO.Path]::GetFullPath($Copia), $Patron)
