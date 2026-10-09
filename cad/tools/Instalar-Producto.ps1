# Instala (o desinstala) el complemento del PRODUCTO en Inventor 2027 (E-076). Lo ejecuta el autor o el cliente: cambia la
# configuración de Inventor.
#
# - Comprueba que Inventor está cerrado (si no, no puede cargar la DLL nueva).
# - Copia el manifiesto de dist\producto (que apunta a la DLL del producto) a %APPDATA%\Autodesk\Inventor 2027\Addins,
#   guardando antes una copia del que hubiera (p. ej., el de la versión de investigación) con la extensión .anterior.
# - Con -Desinstalar, quita el manifiesto y, si existe, restaura el anterior.
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File cad\tools\Construir-Producto.ps1      (antes, para tener dist\producto)
#   powershell -ExecutionPolicy Bypass -File cad\tools\Instalar-Producto.ps1 [-Producto <carpeta>] [-Desinstalar]
param([string]$Producto = (Join-Path $PSScriptRoot "..\..\dist\producto"), [switch]$Desinstalar)

$ErrorActionPreference = "Stop"
$nombre = "Autodesk.SyntheticGen.AddIn.addin"
$addins = Join-Path $env:APPDATA "Autodesk\Inventor 2027\Addins"
$destino = Join-Path $addins $nombre
$anterior = "$destino.anterior"

if (Get-Process Inventor -ErrorAction SilentlyContinue) { Write-Error "Cierra Inventor antes de instalar o desinstalar el complemento." }

if ($Desinstalar) {
    if (Test-Path $destino) { Remove-Item $destino }
    if (Test-Path $anterior) { Move-Item $anterior $destino; Write-Host "Restaurado el complemento anterior." }
    Write-Host "Complemento del producto desinstalado."
    return
}

$Producto = [System.IO.Path]::GetFullPath($Producto)
$manifiesto = Join-Path $Producto $nombre
$dll = Join-Path $Producto "SyntheticGen.AddIn.dll"
if (-not (Test-Path $manifiesto) -or -not (Test-Path $dll)) { Write-Error "No está el producto en $Producto. Ejecuta antes Construir-Producto.ps1." }
if (-not (Select-String -Path $manifiesto -SimpleMatch $dll -Quiet)) { Write-Error "El manifiesto no apunta a $dll. Vuelve a ejecutar Construir-Producto.ps1." }

New-Item -ItemType Directory -Force $addins | Out-Null
if ((Test-Path $destino) -and -not (Test-Path $anterior)) { Copy-Item $destino $anterior; Write-Host "Copia del complemento anterior: $anterior" }
Copy-Item $manifiesto $destino -Force
Write-Host "Complemento del producto instalado: $destino"
Write-Host "Abre Inventor: «Generar plano» (piezas) y «Revisar plano» (dibujos) están en Herramientas > Planos TFG."
