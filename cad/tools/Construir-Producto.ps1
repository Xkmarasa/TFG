# Compila el PRODUCTO (complemento de Inventor) solo con código propio (E-069).
#
# - Producto=true quita de SyntheticGen la referencia a cad/src (3DDescomposer) y las herramientas de investigación del
#   TFG que la usan (optimizador, QA y huella reutilizados). Si algo del producto vuelve a necesitar ese código, la
#   compilación falla.
# - Usa carpetas intermedias propias (obj\producto, en cad/tools/Directory.Build.props), para no mezclarse con la
#   compilación de investigación.
# - Al final comprueba que en la salida no hay ninguna biblioteca de 3DDescomposer.
#
# Uso: powershell -ExecutionPolicy Bypass -File cad\tools\Construir-Producto.ps1 [-Salida <carpeta>]
param([string]$Salida = (Join-Path $PSScriptRoot "..\..\dist\producto"))

$ErrorActionPreference = "Stop"
$proyecto = Join-Path $PSScriptRoot "SyntheticGen.AddIn\SyntheticGen.AddIn.csproj"
$Salida = [System.IO.Path]::GetFullPath($Salida)

dotnet build $proyecto -c Release -p:Producto=true -o $Salida
if ($LASTEXITCODE -ne 0) { Write-Error "La compilación del producto ha fallado." }

$ajenas = Get-ChildItem $Salida -Filter "InventorDrawingAutomation*.dll"
if ($ajenas) { Write-Error ("El producto contiene bibliotecas de 3DDescomposer: " + ($ajenas.Name -join ", ")) }

Write-Host "Producto compilado en $Salida, sin bibliotecas de 3DDescomposer:"
Get-ChildItem $Salida -Filter "*.dll" | ForEach-Object { Write-Host "  $($_.Name)" }
