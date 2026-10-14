# Instala (o desinstala) el complemento del PRODUCTO en Inventor 2027 (E-076, E-083). Lo ejecuta el autor o el cliente:
# cambia la configuración de Inventor.
#
# - Comprueba que Inventor está cerrado (si no, no puede cargar la DLL nueva).
# - El paquete es trasladable: se puede copiar la carpeta dist\producto a cualquier sitio del equipo del cliente. Al
#   instalar se escriben las rutas reales: en el manifiesto, la DLL de esa carpeta; en SyntheticGen.AddIn.json, su carpeta
#   python\ y el intérprete de Python: el de -Python; si no, el incluido en el paquete (python\runtime, tarea P4); si no,
#   el primero que se encuentre en el equipo. Sin Python, los planos y las revisiones se hacen igual, pero sin los
#   informes HTML.
# - Copia el manifiesto a %APPDATA%\Autodesk\Inventor 2027\Addins, guardando antes una copia del que hubiera (p. ej., el
#   de la versión de investigación) con la extensión .anterior.
# - Con -Desinstalar, quita el manifiesto y, si existe, restaura el anterior.
# - Con -Simular, solo dice qué rutas escribiría: no cambia nada ni hace falta cerrar Inventor.
#
# Uso (desde la carpeta del producto o desde el repositorio):
#   powershell -ExecutionPolicy Bypass -File Instalar-Producto.ps1 [-Producto <carpeta>] [-Python <python.exe>] [-Simular] [-Desinstalar]
param([string]$Producto, [string]$Python, [switch]$Simular, [switch]$Desinstalar)

$ErrorActionPreference = "Stop"
$nombre = "Autodesk.SyntheticGen.AddIn.addin"
$addins = Join-Path $env:APPDATA "Autodesk\Inventor 2027\Addins"
$destino = Join-Path $addins $nombre
$anterior = "$destino.anterior"

if (-not $Simular -and (Get-Process Inventor -ErrorAction SilentlyContinue)) { Write-Error "Cierra Inventor antes de instalar o desinstalar el complemento." }

if ($Desinstalar) {
    if (Test-Path $destino) { Remove-Item $destino }
    if (Test-Path $anterior) { Move-Item $anterior $destino; Write-Host "Restaurado el complemento anterior." }
    Write-Host "Complemento del producto desinstalado."
    return
}

# Carpeta del producto: la indicada, la de este script si es la del paquete, o dist\producto del repositorio.
if (-not $Producto) {
    $Producto = if (Test-Path (Join-Path $PSScriptRoot "SyntheticGen.AddIn.dll")) { $PSScriptRoot } else { Join-Path $PSScriptRoot "..\..\dist\producto" }
}
$Producto = [System.IO.Path]::GetFullPath($Producto)
$manifiesto = Join-Path $Producto $nombre
$dll = Join-Path $Producto "SyntheticGen.AddIn.dll"
$config = Join-Path $Producto "SyntheticGen.AddIn.json"
if (-not (Test-Path $manifiesto) -or -not (Test-Path $dll)) { Write-Error "No está el producto en $Producto (falta $nombre o la DLL)." }

# Python para los informes: el indicado, el incluido en el paquete o el primero que responda con la versión 3.10 o
# posterior (lanzador py, python del PATH, incluido el de la Microsoft Store, y carpetas de instalación habituales). Se
# usa la ruta que da el propio intérprete.
function Probar([string]$exe, [string[]]$antes = @()) {
    try {
        $r = & $exe @antes -c "import sys; print(sys.executable if sys.version_info >= (3, 10) else '')" 2>$null
        if ($LASTEXITCODE -eq 0 -and $r) { return ([string]($r | Select-Object -First 1)).Trim() }
    } catch { }
    return $null
}
$incluido = Join-Path $Producto "python\runtime\python.exe"           # Python incluido en el paquete (P4)
if (-not $Python -and (Test-Path $incluido)) { $Python = Probar $incluido }
if (-not $Python) {
    $Python = Probar "py" @("-3")
    if (-not $Python -and (Get-Command python -ErrorAction SilentlyContinue)) { $Python = Probar "python" }
    if (-not $Python) {
        $cands = @((Join-Path $env:LOCALAPPDATA "Programs\Python\Python3*\python.exe"), (Join-Path $env:ProgramFiles "Python3*\python.exe")) |
            ForEach-Object { Get-ChildItem $_ -ErrorAction SilentlyContinue } | Sort-Object FullName -Descending
        foreach ($c in $cands) { $Python = Probar $c.FullName; if ($Python) { break } }
    }
}
if ($Python -and -not (Test-Path $Python)) { Write-Warning "No existe $Python; los informes HTML no se generarán."; $Python = $null }
if (-not $Python) { Write-Warning "No se ha encontrado Python 3: los planos y las revisiones se harán, pero sin los informes HTML. Instálalo y vuelve a ejecutar este script, o pásalo con -Python." }

if ($Simular) {
    Write-Host "Simulación (no se cambia nada):"
    Write-Host "  manifiesto: $destino → <Assembly>$dll</Assembly>"
    Write-Host "  configuración: $config → Repositorio $(Join-Path $Producto 'python'), Python $(if ($Python) { $Python } else { '(ninguno)' })"
    return
}

# Configuración: se conservan la carpeta de salida, el perfil y la carpeta de planos; se fijan las rutas de este equipo.
$c = if (Test-Path $config) { Get-Content $config -Raw -Encoding UTF8 | ConvertFrom-Json } else { [pscustomobject]@{ Salida = "%USERPROFILE%\Documents\Planos TFG"; Perfil = $null } }
$c | Add-Member -NotePropertyName Repositorio -NotePropertyValue (Join-Path $Producto "python") -Force
$c | Add-Member -NotePropertyName Python -NotePropertyValue $Python -Force
[System.IO.File]::WriteAllText($config, ($c | ConvertTo-Json), (New-Object System.Text.UTF8Encoding($false)))

# Manifiesto con la ruta de la DLL de esta carpeta (el del paquete no se toca).
New-Item -ItemType Directory -Force $addins | Out-Null
if ((Test-Path $destino) -and -not (Test-Path $anterior)) { Copy-Item $destino $anterior; Write-Host "Copia del complemento anterior: $anterior" }
$m = [System.IO.File]::ReadAllText($manifiesto)
$m = [regex]::Replace($m, "<Assembly>[^<]*</Assembly>", "<Assembly>$dll</Assembly>")
[System.IO.File]::WriteAllText($destino, $m, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Complemento del producto instalado: $destino"
Write-Host "  DLL: $dll"
Write-Host "  Python para los informes: $(if ($Python) { $Python } else { '(ninguno)' })"
Write-Host "Abre Inventor: «Generar plano» (piezas) y «Revisar plano», «Revisar carpeta» y «Aprender estilo» (dibujos) están en Herramientas > Planos TFG."
