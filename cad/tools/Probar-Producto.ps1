# Prueba automatica del PRODUCTO INSTALADO (E-087, E-088): ejecuta los botones del complemento desde la API en
# modo silencioso (SilentOperation, sin dialogos) y resume el resultado de cada uno (_ultimo_resultado.json).
#
# - Usa la configuracion del paquete (dist\producto\SyntheticGen.AddIn.json): apunta temporalmente Carpeta y Salida a las
#   carpetas de la prueba y la restaura byte a byte al terminar, falle o no.
# - Si Inventor no esta abierto, lo arranca y, al terminar, lo cierra si no tiene documentos con cambios.
# - Solo con piezas y planos propios o con licencia que permita el uso comercial (p. ej., el conjunto del NIST sin su tornilleria de McMaster-Carr, nist_mtc_sin_tornilleria.iam), nunca con
#   las muestras de Autodesk.
# - Con -Conjunto <conjunto.iam>, prueba tambien el quinto boton, «Plano de conjunto» (E-114).
#
# Uso: powershell -ExecutionPolicy Bypass -File cad\tools\Probar-Producto.ps1 -Pieza <pieza.ipt> -Planos <carpeta con .idw> -Salida <carpeta> [-Conjunto <conjunto.iam>]
param([Parameter(Mandatory)][string]$Pieza, [Parameter(Mandatory)][string]$Planos, [Parameter(Mandatory)][string]$Salida,
      [string]$Producto, [string]$Conjunto)
$ErrorActionPreference = "Stop"
if (-not $Producto) { $Producto = Join-Path $PSScriptRoot "..\..\dist\producto" }   # en 5.1, $PSScriptRoot no vale en el param
$cfgPath = Join-Path ([IO.Path]::GetFullPath($Producto)) "SyntheticGen.AddIn.json"
$Pieza = [IO.Path]::GetFullPath($Pieza); $Planos = [IO.Path]::GetFullPath($Planos); $Salida = [IO.Path]::GetFullPath($Salida)
$plano = Get-ChildItem $Planos -Filter "*.idw" | Select-Object -First 1
if (-not $plano) { throw "No hay planos .idw en $Planos" }
New-Item -ItemType Directory -Force $Salida | Out-Null
$bytes = [IO.File]::ReadAllBytes($cfgPath)
$fallos = 0

function Ejecutar($app, [string]$id, [string[]]$validos) {
    $r = Join-Path $Salida "_ultimo_resultado.json"
    if (Test-Path $r) { Remove-Item $r }
    $t = [Diagnostics.Stopwatch]::StartNew()
    $app.SilentOperation = $true
    try { $app.CommandManager.ControlDefinitions.Item($id).Execute2($true) } finally { $app.SilentOperation = $false }
    $seg = [int]$t.Elapsed.TotalSeconds
    if (-not (Test-Path $r)) { Write-Output "FALLO $id : sin resultado ($seg s)"; $script:fallos++; return }
    $res = [IO.File]::ReadAllText($r) | ConvertFrom-Json
    $ok = $validos -contains $res.estado
    if (-not $ok) { $script:fallos++ }
    Write-Output ("{0} {1} : estado={2} ({3} s)" -f $(if ($ok) { "ok   " } else { "FALLO" }), $id, $res.estado, $seg)
    foreach ($k in "informe", "indice", "perfil", "error", "mensaje") {
        if ($res.PSObject.Properties[$k] -and $res.$k) { Write-Output ("      {0}: {1}" -f $k, $res.$k) }
    }
}

$arrancado = $false
try {
    $c = [IO.File]::ReadAllText($cfgPath) | ConvertFrom-Json
    $c | Add-Member -NotePropertyName Carpeta -NotePropertyValue $Planos -Force
    $c | Add-Member -NotePropertyName Salida -NotePropertyValue $Salida -Force
    [IO.File]::WriteAllText($cfgPath, ($c | ConvertTo-Json), (New-Object Text.UTF8Encoding($false)))

    $app = $null
    try { $app = [Runtime.InteropServices.Marshal]::GetActiveObject("Inventor.Application") } catch { }
    if (-not $app) {
        Start-Process "C:\Program Files\Autodesk\Inventor 2027\Bin\Inventor.exe"
        $arrancado = $true
        for ($i = 0; $i -lt 90 -and -not $app; $i++) {
            Start-Sleep 2
            try { $app = [Runtime.InteropServices.Marshal]::GetActiveObject("Inventor.Application") } catch { }
        }
        if (-not $app) { throw "Inventor no ha arrancado en 3 min" }
    }
    for ($i = 0; $i -lt 120 -and -not $app.Ready; $i++) { Start-Sleep 1 }
    $ai = $app.ApplicationAddIns | Where-Object { $_.DisplayName -match "Planos" }
    Write-Output ("Inventor {0}; complemento: {1} (activado: {2})" -f $app.SoftwareVersion.DisplayVersion, $ai.DisplayName, $ai.Activated)

    $doc = $app.Documents.Open($Pieza, $true); $doc.Activate()
    Ejecutar $app "TFG.GenerarPlano" @("ok", "incompleto")
    $dib = $app.Documents.Open($plano.FullName, $true); $dib.Activate()
    Ejecutar $app "TFG.RevisarPlano" @("revisado")
    Ejecutar $app "TFG.RevisarCarpeta" @("revisado")
    Ejecutar $app "TFG.AprenderEstilo" @("aprendido")
    try { $dib.Close($true); $doc.Close($true) } catch { }
    if ($Conjunto) {
        $conj = $app.Documents.Open([IO.Path]::GetFullPath($Conjunto), $true); $conj.Activate()
        Ejecutar $app "TFG.PlanoConjunto" @("ok", "con errores")
        try { $conj.Close($true) } catch { }
    }
}
finally {
    [IO.File]::WriteAllBytes($cfgPath, $bytes)
    if ($arrancado -and $app) {
        $sucios = @($app.Documents | Where-Object { $_.Dirty -and $_.Views.Count -gt 0 })
        if ($sucios.Count -eq 0) { $app.SilentOperation = $true; try { $app.Quit() } catch { } }
    }
}
Write-Output $(if ($fallos -eq 0) { "Producto: los botones probados funcionan." } else { "Producto: $fallos boton(es) con fallo." })
exit $fallos
