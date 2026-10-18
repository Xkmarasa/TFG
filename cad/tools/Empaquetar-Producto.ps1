# Empaqueta el PRODUCTO (dist\producto) en un solo instalador .exe (tarea P4), sin herramientas de terceros: usa IExpress,
# que viene con Windows.
#
# - IExpress no admite carpetas: el paquete va como producto.zip junto con instalar.cmd.
# - Al ejecutarlo, el .exe extrae los dos a una carpeta temporal y lanza instalar.cmd, que:
#     1. descomprime el producto en %LOCALAPPDATA%\Programs\PlanosTFG (sin permisos de administrador; si ya existe, lo
#        sustituye);
#     2. ejecuta desde ahi Instalar-Producto.ps1, que escribe las rutas reales en el manifiesto y en la configuracion, usa el
#        Python incluido y guarda el complemento anterior como .anterior.
#   Inventor tiene que estar cerrado (lo comprueba Instalar-Producto.ps1).
# - Para desinstalar: %LOCALAPPDATA%\Programs\PlanosTFG\Instalar-Producto.ps1 -Desinstalar.
# - Sin firma de codigo (tarea P7), Windows avisara de que el programa es de un editor desconocido.
#
# Uso: powershell -ExecutionPolicy Bypass -File cad\tools\Empaquetar-Producto.ps1 [-Producto <carpeta>] [-Salida <exe>]
# Prueba sin instalar: <exe> /C /T:<carpeta> extrae sin ejecutar; despues, «instalar.cmd simular» en esa carpeta.
param([string]$Producto, [string]$Salida)
$ErrorActionPreference = "Stop"
if (-not $Producto) { $Producto = Join-Path $PSScriptRoot "..\..\dist\producto" }
if (-not $Salida) { $Salida = Join-Path $PSScriptRoot "..\..\dist\PlanosTFG-Instalador.exe" }
$Producto = [IO.Path]::GetFullPath($Producto); $Salida = [IO.Path]::GetFullPath($Salida)
if (-not (Test-Path (Join-Path $Producto "SyntheticGen.AddIn.dll"))) { Write-Error "No esta el producto en $Producto (compilalo con Construir-Producto.ps1)." }
if (-not (Test-Path (Join-Path $Producto "Instalar-Producto.ps1"))) { Write-Error "Falta Instalar-Producto.ps1 en $Producto." }
$iexpress = Join-Path $env:SystemRoot "System32\iexpress.exe"
if (-not (Test-Path $iexpress)) { Write-Error "No se encuentra IExpress ($iexpress)." }

$tmp = Join-Path ([IO.Path]::GetTempPath()) ("planos-empaquetar-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
New-Item -ItemType Directory $tmp | Out-Null
try {
    # 1. El paquete comprimido (sin los .pdb de depuracion)
    $copia = Join-Path $tmp "producto"
    Copy-Item $Producto $copia -Recurse
    Get-ChildItem $copia -Recurse -Filter *.pdb | Remove-Item
    Compress-Archive -Path (Join-Path $copia "*") -DestinationPath (Join-Path $tmp "producto.zip")
    Remove-Item $copia -Recurse -Force

    # 2. instalar.cmd (ASCII: lo ejecuta cmd.exe)
    $cmd = @'
@echo off
setlocal
set "DESTINO=%LOCALAPPDATA%\Programs\PlanosTFG"
set "SIMULAR="
if /i "%~1"=="simular" (
  set "DESTINO=%TEMP%\PlanosTFG-prueba"
  set "SIMULAR=-Simular"
)
echo Instalando Planos TFG en %DESTINO% ...
if exist "%DESTINO%" rmdir /s /q "%DESTINO%"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Expand-Archive -LiteralPath '%~dp0producto.zip' -DestinationPath '%DESTINO%' -Force"
if errorlevel 1 (
  echo No se pudo descomprimir el producto.
  pause
  exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%DESTINO%\Instalar-Producto.ps1" %SIMULAR%
set "RC=%ERRORLEVEL%"
echo.
if "%RC%"=="0" (echo Listo. Abre Inventor: los botones estan en Herramientas, Planos TFG.) else (echo La instalacion no ha terminado: revisa el mensaje de arriba.)
if not defined SIMULAR pause
exit /b %RC%
'@
    [IO.File]::WriteAllText((Join-Path $tmp "instalar.cmd"), $cmd.Replace("`n", "`r`n"), [Text.Encoding]::ASCII)

    # 3. Definicion de IExpress (SED)
    $sed = @"
[Version]
Class=IEXPRESS
SEDVersion=3
[Options]
PackagePurpose=InstallApp
ShowInstallProgramWindow=1
HideExtractAnimation=1
UseLongFileName=1
InsideCompressed=0
CAB_FixedSize=0
CAB_ResvCodeSigning=0
RebootMode=N
InstallPrompt=
DisplayLicense=
FinishMessage=
TargetName=$Salida
FriendlyName=Planos TFG para Inventor
AppLaunched=cmd /c instalar.cmd
PostInstallCmd=<None>
AdminQuietInstCmd=
UserQuietInstCmd=
SourceFiles=SourceFiles
[Strings]
FILE0="producto.zip"
FILE1="instalar.cmd"
[SourceFiles]
SourceFiles0=$tmp\
[SourceFiles0]
%FILE0%=
%FILE1%=
"@
    $sedPath = Join-Path $tmp "planos.sed"
    [IO.File]::WriteAllText($sedPath, $sed, [Text.Encoding]::ASCII)
    if (Test-Path $Salida) { Remove-Item $Salida }
    $p = Start-Process $iexpress -ArgumentList "/N", "/Q", $sedPath -Wait -PassThru
    if (-not (Test-Path $Salida)) { Write-Error "IExpress no ha creado el instalador (codigo $($p.ExitCode))." }
    $mb = [Math]::Round((Get-Item $Salida).Length / 1MB, 1)
    Write-Host "Instalador creado: $Salida ($mb MB)"
}
finally { Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue }
