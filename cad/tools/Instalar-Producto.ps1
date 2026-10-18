# Instala (o desinstala) el complemento del PRODUCTO en Inventor 2027 y posteriores (E-076, E-083, E-097). Lo ejecuta el
# autor o el cliente: cambia la configuración de Inventor.
#
# - Comprueba que Inventor está cerrado (si no, no puede cargar la DLL nueva).
# - El paquete es trasladable: se puede copiar la carpeta dist\producto a cualquier sitio del equipo del cliente. Al
#   instalar se escriben las rutas reales: en el manifiesto, la DLL de esa carpeta; en SyntheticGen.AddIn.json, su carpeta
#   python\ y el intérprete de Python: el de -Python; si no, el incluido en el paquete (python\runtime, tarea P4); si no,
#   el primero que se encuentre en el equipo. Sin Python, los planos y las revisiones se hacen igual, pero sin los
#   informes HTML.
# - Copia el manifiesto a %APPDATA%\Autodesk\Inventor 20xx\Addins de cada versión instalada desde la 2027 (tarea P6,
#   E-097; si no encuentra ninguna, a la de 2027), guardando antes una copia del que hubiera (p. ej., el de la versión de
#   investigación) con la extensión .anterior. Las versiones anteriores a la 2027 no se admiten: el complemento usa .NET 8
#   y la API de Inventor 2027.
# - Con -Desinstalar, quita el manifiesto de cada versión y, si existe, restaura el anterior.
# - Con -Simular, solo dice qué rutas escribiría: no cambia nada ni hace falta cerrar Inventor.
#
# Uso (desde la carpeta del producto o desde el repositorio):
#   powershell -ExecutionPolicy Bypass -File Instalar-Producto.ps1 [-Producto <carpeta>] [-Python <python.exe>] [-Simular] [-Desinstalar]
param([string]$Producto, [string]$Python, [switch]$Simular, [switch]$Desinstalar)

$ErrorActionPreference = "Stop"
$nombre = "Autodesk.SyntheticGen.AddIn.addin"

# Versiones de Inventor instaladas desde la 2027 (P6): carpetas «Inventor 20xx» con Inventor.exe en Archivos de programa y
# la que registra Inventor.Application. Sin ninguna, la 2027.
$versiones = @(Get-ChildItem (Join-Path $env:ProgramFiles "Autodesk") -Directory -Filter "Inventor 20??" -ErrorAction SilentlyContinue |
    Where-Object { Test-Path (Join-Path $_.FullName "Bin\Inventor.exe") } | ForEach-Object { [int]$_.Name.Substring(9) })
try {
    $com = (Get-ItemProperty "Registry::HKEY_CLASSES_ROOT\CLSID\{B6B5DC40-96E3-11D2-B774-0060B0F159EF}\LocalServer32" -ErrorAction Stop).'(default)'
    if ($com -match 'Inventor (20\d\d)\\') { $versiones += [int]$Matches[1] }
} catch { }
$antiguas = @($versiones | Where-Object { $_ -lt 2027 } | Sort-Object -Unique)
$versiones = @($versiones | Where-Object { $_ -ge 2027 } | Sort-Object -Unique)
if ($antiguas) { Write-Warning "Inventor $($antiguas -join ', '): versiones anteriores a la 2027, que el complemento no admite." }
if (-not $versiones) { $versiones = @(2027) }
$destinos = @($versiones | ForEach-Object { Join-Path $env:APPDATA "Autodesk\Inventor $_\Addins\$nombre" })

if (-not $Simular -and (Get-Process Inventor -ErrorAction SilentlyContinue)) { Write-Error "Cierra Inventor antes de instalar o desinstalar el complemento." }

if ($Desinstalar) {
    foreach ($destino in $destinos) {
        $anterior = "$destino.anterior"
        if ($Simular) { Write-Host "Simulación: quitaría $destino$(if (Test-Path $anterior) { ' y restauraría el anterior' })"; continue }
        if (Test-Path $destino) { Remove-Item $destino }
        if (Test-Path $anterior) { Move-Item $anterior $destino; Write-Host "Restaurado el complemento anterior en $(Split-Path $destino)." }
    }
    if (-not $Simular) { Write-Host "Complemento del producto desinstalado de Inventor $($versiones -join ', ')." }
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
    foreach ($destino in $destinos) { Write-Host "  manifiesto: $destino → <Assembly>$dll</Assembly>" }
    Write-Host "  configuración: $config → Repositorio $(Join-Path $Producto 'python'), Python $(if ($Python) { $Python } else { '(ninguno)' })"
    return
}

# Configuración: se conservan la carpeta de salida, el perfil y la carpeta de planos; se fijan las rutas de este equipo.
$c = if (Test-Path $config) { Get-Content $config -Raw -Encoding UTF8 | ConvertFrom-Json } else { [pscustomobject]@{ Salida = "%USERPROFILE%\Documents\Planos TFG"; Perfil = $null } }
$c | Add-Member -NotePropertyName Repositorio -NotePropertyValue (Join-Path $Producto "python") -Force
$c | Add-Member -NotePropertyName Python -NotePropertyValue $Python -Force
[System.IO.File]::WriteAllText($config, ($c | ConvertTo-Json), (New-Object System.Text.UTF8Encoding($false)))

# Manifiesto con la ruta de la DLL de esta carpeta (el del paquete no se toca).
$m = [System.IO.File]::ReadAllText($manifiesto)
$m = [regex]::Replace($m, "<Assembly>[^<]*</Assembly>", "<Assembly>$dll</Assembly>")
foreach ($destino in $destinos) {
    $anterior = "$destino.anterior"
    New-Item -ItemType Directory -Force (Split-Path $destino) | Out-Null
    if ((Test-Path $destino) -and -not (Test-Path $anterior)) { Copy-Item $destino $anterior; Write-Host "Copia del complemento anterior: $anterior" }
    [System.IO.File]::WriteAllText($destino, $m, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "Complemento del producto instalado: $destino"
}
Write-Host "  DLL: $dll"
Write-Host "  Python para los informes: $(if ($Python) { $Python } else { '(ninguno)' })"
Write-Host "Abre Inventor: «Generar plano» (piezas) y «Revisar plano», «Revisar carpeta» y «Aprender estilo» (dibujos) están en Herramientas > Planos TFG."
