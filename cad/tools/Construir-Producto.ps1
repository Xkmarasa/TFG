# Compila el PRODUCTO (complemento de Inventor) solo con código propio (E-069).
#
# - Producto=true quita de SyntheticGen la referencia a cad/src (3DDescomposer) y las herramientas de investigación del
#   TFG que la usan (optimizador, QA y huella reutilizados). Si algo del producto vuelve a necesitar ese código, la
#   compilación falla.
# - Usa carpetas intermedias propias (obj\producto, en cad/tools/Directory.Build.props), para no mezclarse con la
#   compilación de investigación.
# - Al final comprueba que en la salida no hay ninguna biblioteca de 3DDescomposer, monta el paquete Python del producto
#   (scripts/construir_paquete_python.py, con sus propias comprobaciones) y apunta a él la configuración del complemento.
# - Python incluido (tarea P4): si hay una distribución embebible de python.org (python-3.x.y-embed-amd64.zip, la de
#   -PythonEmbebido o la más reciente de cad\terceros), la descomprime en python\runtime y comprueba que importa los módulos
#   de los informes. El cliente no tiene que instalar Python. Su licencia (PSF) permite redistribuirla; el zip lleva el
#   texto de la licencia (LICENSE.txt), que queda en python\runtime.
# - Licencia (tarea P5, E-096): con -ConLicencia, el complemento exige una licencia firmada por el autor o el periodo de
#   prueba (cad/tools/Licencias). Sin ella, como en los pilotos, solo anota el estado de la licencia en el resultado.
#
# Uso: powershell -ExecutionPolicy Bypass -File cad\tools\Construir-Producto.ps1 [-Salida <carpeta>] [-PythonEmbebido <zip>] [-ConLicencia]
param([string]$Salida = (Join-Path $PSScriptRoot "..\..\dist\producto"), [string]$PythonEmbebido, [switch]$ConLicencia)

$ErrorActionPreference = "Stop"
$proyecto = Join-Path $PSScriptRoot "SyntheticGen.AddIn\SyntheticGen.AddIn.csproj"
$Salida = [System.IO.Path]::GetFullPath($Salida)

# Copias de la interop de Autodesk de compilaciones anteriores: el producto ya no la distribuye (P2, E-088).
Remove-Item (Join-Path $Salida "Autodesk.Inventor.Interop.*") -ErrorAction SilentlyContinue

$licencia = if ($ConLicencia) { "-p:Licencia=true" } else { "-p:Licencia=false" }
dotnet build $proyecto -c Release -p:Producto=true $licencia -o $Salida
if ($LASTEXITCODE -ne 0) { Write-Error "La compilación del producto ha fallado." }

$ajenas = Get-ChildItem $Salida -Filter "InventorDrawingAutomation*.dll"
if ($ajenas) { Write-Error ("El producto contiene bibliotecas de 3DDescomposer: " + ($ajenas.Name -join ", ")) }
$autodesk = Get-ChildItem $Salida -Filter "Autodesk.*.dll"
if ($autodesk) { Write-Error ("El producto contiene bibliotecas de Autodesk, que no se pueden redistribuir: " + ($autodesk.Name -join ", ")) }

# Parte Python (informe de justificación, aprendizaje del estilo y reconocimiento de elementos), con sus comprobaciones.
$raiz = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\.."))
$python = Join-Path $raiz ".venv\Scripts\python.exe"
if (-not (Test-Path $python)) { $python = "python" }
& $python (Join-Path $raiz "scripts\construir_paquete_python.py") (Join-Path $Salida "python")
if ($LASTEXITCODE -ne 0) { Write-Error "El paquete Python del producto no es válido." }

# Intérprete incluido (P4). Va después del paquete, porque construir_paquete_python.py rehace la carpeta python\.
if (-not $PythonEmbebido) {
    $PythonEmbebido = Get-ChildItem (Join-Path $PSScriptRoot "..\terceros") -Filter "python-3*-embed-amd64.zip" -ErrorAction SilentlyContinue |
        Sort-Object { [version]($_.Name -replace '^python-([\d.]+)-embed-amd64\.zip$', '$1') } -Descending |
        Select-Object -First 1 -ExpandProperty FullName
}
$incluido = $null
if ($PythonEmbebido) {
    if (-not (Test-Path $PythonEmbebido)) { Write-Error "No existe $PythonEmbebido." }
    $runtime = Join-Path $Salida "python\runtime"
    Expand-Archive -Path $PythonEmbebido -DestinationPath $runtime -Force
    $incluido = Join-Path $runtime "python.exe"
    # Los módulos que usan los botones (informe, revisión, hoja de validación y estilo) solo necesitan la biblioteca
    # estándar; el reconocimiento de elementos (numpy, scikit-learn) no se usa desde el complemento y no se comprueba aquí.
    $prueba = "import sys; assert sys.version_info >= (3, 10), sys.version; sys.path.insert(0, sys.argv[1]); " +
        "import drawing_ai.informes.justificacion, drawing_ai.estilo.aprender, drawing_ai.revision.revisar, drawing_ai.revision.validacion; print(sys.version.split()[0])"
    $v = & $incluido -I -B -c $prueba (Join-Path $Salida "python\src")
    if ($LASTEXITCODE -ne 0) { Write-Error "El Python incluido ($PythonEmbebido) no puede ejecutar los informes del producto." }
}
else {
    Write-Warning "Sin Python incluido: deja python-3.x.y-embed-amd64.zip (python.org) en cad\terceros o pásalo con -PythonEmbebido. El instalador buscará un Python 3.10+ en el equipo del cliente."
}

# Configuración del complemento: el informe se genera con el paquete Python del producto, no con el repositorio.
$cfg = Join-Path $Salida "SyntheticGen.AddIn.json"
$c = Get-Content $cfg -Raw -Encoding UTF8 | ConvertFrom-Json
$c.Repositorio = (Join-Path $Salida "python")
if ($incluido) { $c | Add-Member -NotePropertyName Python -NotePropertyValue $incluido -Force }   # el instalador lo reescribe
$c | ConvertTo-Json | Set-Content $cfg -Encoding UTF8

# Manifiesto del complemento: apunta a la DLL del producto (para instalarlo, copiarlo a %APPDATA%\Autodesk\Inventor 2027\Addins).
$addin = Join-Path $Salida "Autodesk.SyntheticGen.AddIn.addin"
$m = [System.IO.File]::ReadAllText($addin)
$m = [regex]::Replace($m, "<Assembly>[^<]*</Assembly>", "<Assembly>$(Join-Path $Salida 'SyntheticGen.AddIn.dll')</Assembly>")
[System.IO.File]::WriteAllText($addin, $m, (New-Object System.Text.UTF8Encoding($false)))

# Instalador y guía de uso dentro del paquete (E-083): se puede copiar la carpeta e instalar desde ella.
Copy-Item (Join-Path $PSScriptRoot "Instalar-Producto.ps1") $Salida -Force
Copy-Item (Join-Path $raiz "docs\producto\GUIA_DE_USO.md") $Salida -Force

Write-Host "Producto compilado en $Salida, sin bibliotecas de 3DDescomposer ni de Autodesk:"
Get-ChildItem $Salida -Filter "*.dll" | ForEach-Object { Write-Host "  $($_.Name)" }
Write-Host "  python\ (paquete Python del producto)"
if ($incluido) { Write-Host "  python\runtime\ (Python $v incluido, de $(Split-Path $PythonEmbebido -Leaf))" }
