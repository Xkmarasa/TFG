# Conjunto de prueba con piezas propias (sintéticas), para probar el producto sin datos de terceros (E-116). Copia las
# piezas a la carpeta de salida y las coloca en una cuadrícula, sin restricciones; guarda el .iam junto a ellas. Sirve para
# medir el plano de conjunto con muchas piezas y para las pruebas del botón «Plano de conjunto». Con la licencia educativa,
# solo para pruebas internas: para una demostración se rehace con la licencia comercial (P1).
#   powershell -ExecutionPolicy Bypass -File scripts\inventor\conjunto_propio.ps1 <carpeta de salida> <pieza.ipt> [<pieza.ipt> ...]
# Sesión de Inventor abierta (se engancha a ella; no la arranca).
param([Parameter(Mandatory)][string]$Salida, [Parameter(Mandatory, ValueFromRemainingArguments)][string[]]$Piezas)
$ErrorActionPreference = "Stop"
$interop = "C:\Program Files\Autodesk\Inventor 2027\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll"
[System.Reflection.Assembly]::LoadFrom($interop) | Out-Null
$Salida = [IO.Path]::GetFullPath($Salida)
New-Item -ItemType Directory -Force $Salida | Out-Null
$copias = foreach ($p in $Piezas) {
    $destino = Join-Path $Salida (Split-Path -Leaf $p)
    if (-not (Test-Path $destino)) { Copy-Item ([IO.Path]::GetFullPath($p)) $destino }
    $destino
}

$src = @"
using System; using System.IO; using System.Collections.Generic; using System.Runtime.InteropServices; using Inventor;
public static class ConjuntoPropio {
  public static string Crear(string salida, string[] piezas) {
    var app = (Application)Marshal.GetActiveObject("Inventor.Application");
    bool silencio = app.SilentOperation; app.SilentOperation = true;
    var tg = app.TransientGeometry;
    try {
      // Tamaño de cada pieza (su caja), para la cuadrícula.
      var cajas = new List<double[]>();
      foreach (var p in piezas) {
        var d = (PartDocument)app.Documents.Open(p, false);
        try { double[] mn = new double[3], mx = new double[3]; d.ComponentDefinition.RangeBox.GetBoxData(ref mn, ref mx); cajas.Add(new[] { mn[0], mn[1], mn[2], mx[0], mx[1], mx[2] }); }
        finally { d.Close(true); }
      }
      double celda = 0; foreach (var c in cajas) celda = Math.Max(celda, Math.Max(c[3] - c[0], c[4] - c[1]));
      celda += 2.0;   // 2 cm entre piezas
      int columnas = (int)Math.Ceiling(Math.Sqrt(piezas.Length));
      var asm = (AssemblyDocument)app.Documents.Add(DocumentTypeEnum.kAssemblyDocumentObject, app.FileManager.GetTemplateFile(DocumentTypeEnum.kAssemblyDocumentObject), false);
      for (int i = 0; i < piezas.Length; i++) {
        var c = cajas[i];
        var m = tg.CreateMatrix();
        // Cada pieza, apoyada en z = 0 y centrada en su celda.
        m.SetTranslation(tg.CreateVector((i % columnas) * celda - (c[0] + c[3]) / 2, (i / columnas) * celda - (c[1] + c[4]) / 2, -c[2]));
        asm.ComponentDefinition.Occurrences.Add(piezas[i], m);
      }
      var iam = System.IO.Path.Combine(salida, "conjunto_propio.iam");
      asm.SaveAs(iam, false);
      asm.Close(true);
      return "Conjunto con " + piezas.Length + " piezas propias en una cuadrícula de " + columnas + " columnas (celda de " + celda.ToString("0.0") + " cm): " + iam;
    } finally { app.SilentOperation = silencio; }
  }
}
"@
Add-Type -TypeDefinition $src -ReferencedAssemblies $interop
[ConjuntoPropio]::Crear($Salida, [string[]]$copias)
