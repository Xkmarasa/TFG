# ============================================================================
# Calibracion-Completa.ps1 — flujo COMPLETO de calibración contra el delineante
# (86ª tanda). Ejecuta, uno detrás de otro y con parada en el primer fallo:
#
#   1. --referencias-crear <CarpetaIdw>   → biblioteca calibracion-referencias.csv
#                                           (con proposito_montaje: 0=.ipt, 1=.iam)
#   2. --features <CarpetaIdw>            → *.features.csv por plano (métricas adn_*)
#   3. --patrones <CarpetaIdw>            → patrones por familia + decision mining
#   4. ENSAYO --auto-calibrar (cd)        → SIN persistir (no existe --dry-run: se
#                                           emula con backup/restore de perfiles;
#                                           candidato en <log>\perfiles_ensayo.csv)
#   5. --auto-calibrar --por-familia      → SÍ persiste calibracion-perfiles.csv
#   6. <Iam> --generate --con-calibracion → corrida de CONSUMO
#   7. --validacion + --banco             → jueces (exit codes al log)
#      (SIN --umbral: en --validacion ese flag sustituye el coste máximo 320 de
#       ProfessionalReference — pasarle 3 tumbaba los 24 planos, falso rojo del 23-07)
#
# NUNCA ejecuta --banco-crear: adoptar la corrida nueva como referencia es una
# decisión del usuario (igual que decidir los knobs de la 79ª si el banco regresa).
#
# Uso típico:
#   .\tools\Calibracion-Completa.ps1 -CarpetaIdw C:\...\227_idw -Iam C:\...\proyecto.iam
#   .\tools\Calibracion-Completa.ps1 ... -SaltarBiblioteca   (reutiliza la biblioteca)
#   .\tools\Calibracion-Completa.ps1 ... -SaltarEnsayo       (directo al por-familia)
#
# Requiere: solución compilada (dotnet build) y NINGUNA corrida en marcha — el
# script ABORTA si ya hay un App.dll corriendo (regla 50ª: no molestar corridas).
# ============================================================================
param(
    [Parameter(Mandatory = $true)] [string]$CarpetaIdw,
    [Parameter(Mandatory = $true)] [string]$Iam,
    [int]$EvaluacionesEnsayo = 12,
    [int]$EvaluacionesPorFamilia = 24,
    [switch]$SaltarBiblioteca,
    [switch]$SaltarEnsayo
)

$ErrorActionPreference = 'Continue'
$repo = Split-Path -Parent $PSScriptRoot
$dll = Join-Path $repo 'src\App\bin\Debug\net8.0-windows\App.dll'
$refCsv = Join-Path $repo 'calibracion-referencias.csv'
$perfiles = Join-Path $repo 'calibracion-perfiles.csv'
$logDir = Join-Path $repo ("logs\calibracion_{0}" -f (Get-Date -Format 'yyyyMMdd_HHmmss'))
New-Item -ItemType Directory -Force $logDir | Out-Null
$logFile = Join-Path $logDir 'orquestador.log'

function Log($msg) {
    $line = "[{0}] {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $msg
    $line | Out-File -FilePath $logFile -Append -Encoding utf8
    Write-Host $line   # Write-Host a propósito: el return de Run-App debe ser SOLO el exit code
}

function Run-App([string]$label, [string[]]$appArgs) {
    Log ("PASO {0}: dotnet App.dll {1}" -f $label, ($appArgs -join ' '))
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    & dotnet $dll @appArgs 2>&1 | Out-File -FilePath (Join-Path $logDir ("paso_{0}.log" -f $label)) -Encoding utf8
    $code = $LASTEXITCODE
    $sw.Stop()
    Log ("PASO {0}: exit {1} ({2:0.0} min)" -f $label, $code, $sw.Elapsed.TotalMinutes)
    return $code
}

# ── Guardias ──────────────────────────────────────────────────────────────────
if (-not (Test-Path $dll)) { Write-Host "No existe $dll — compilar primero (dotnet build)."; exit 2 }
if (-not (Test-Path $CarpetaIdw)) { Write-Host "No existe la carpeta $CarpetaIdw."; exit 2 }
if (-not (Test-Path $Iam)) { Write-Host "No existe el ensamblaje $Iam."; exit 2 }
$busy = Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" |
    Where-Object { $_.CommandLine -match 'App\.dll' }
if ($null -ne $busy) { Write-Host "Ya hay una corrida de App en marcha (regla 50ª) — abortado."; exit 2 }

Set-Location $repo
Log ("=== CALIBRACION COMPLETA === idw={0} iam={1} log={2}" -f $CarpetaIdw, $Iam, $logDir)

# ── 1) Biblioteca del delineante (con propósito comercial/montaje) ───────────
if (-not $SaltarBiblioteca) {
    $c = Run-App 'referencias' @('--referencias-crear', $CarpetaIdw)
    if ($c -ne 0) { Log 'ABORTO: --referencias-crear fallo.'; exit 1 }
    $sello = (Select-String -Path $refCsv -Pattern 'proposito_montaje' | Measure-Object).Count
    Log ("Biblioteca: {0} planos con proposito declarado." -f $sello)
} else { Log 'Biblioteca: SALTADA (se reutiliza la existente).' }

# ── 2) Vectores individuales ──────────────────────────────────────────────────
$c = Run-App 'features' @('--features', $CarpetaIdw)
if ($c -ne 0) { Log 'ABORTO: --features fallo.'; exit 1 }

# ── 3) Patrones (informativo) ─────────────────────────────────────────────────
$c = Run-App 'patrones' @('--patrones', $CarpetaIdw)
if ($c -ne 0) { Log 'AVISO: --patrones exit distinto de 0 (informativo, se continua).' }

# ── 4) Ensayo sin persistir ───────────────────────────────────────────────────
if (-not $SaltarEnsayo) {
    $habia = Test-Path $perfiles
    if ($habia) { Copy-Item $perfiles (Join-Path $logDir 'perfiles_backup.csv') -Force }
    $c = Run-App 'ensayo' @($Iam, '--auto-calibrar', '--referencia', $refCsv,
        '--evaluaciones', "$EvaluacionesEnsayo", '--algoritmo', 'cd')
    if (Test-Path $perfiles) { Copy-Item $perfiles (Join-Path $logDir 'perfiles_ensayo.csv') -Force }
    if ($habia) {
        Copy-Item (Join-Path $logDir 'perfiles_backup.csv') $perfiles -Force
        Log 'Ensayo: perfiles RESTAURADOS (candidato en perfiles_ensayo.csv).'
    } elseif (Test-Path $perfiles) {
        Remove-Item $perfiles -Force -Confirm:$false
        Log 'Ensayo: perfiles del ensayo RETIRADOS (candidato en perfiles_ensayo.csv).'
    }
    if ($c -ne 0) { Log 'ABORTO: el ensayo fallo.'; exit 1 }
} else { Log 'Ensayo: SALTADO.' }

# ── 5) Por familia (persiste) ─────────────────────────────────────────────────
$c = Run-App 'porfamilia' @($Iam, '--auto-calibrar', '--referencia', $refCsv,
    '--por-familia', '--evaluaciones', "$EvaluacionesPorFamilia")
if ($c -ne 0) { Log 'ABORTO: auto-calibrar --por-familia fallo.'; exit 1 }
if (Test-Path $perfiles) { Copy-Item $perfiles (Join-Path $logDir 'perfiles_porfamilia.csv') -Force }

# ── 6) Corrida de consumo ─────────────────────────────────────────────────────
$c = Run-App 'generate' @($Iam, '--generate', '--con-calibracion')
if ($c -ne 0) { Log 'ABORTO: --generate --con-calibracion fallo.'; exit 1 }
$corrida = (Get-ChildItem (Join-Path $repo 'output') -Directory |
    Sort-Object Name -Descending | Select-Object -First 1).FullName
Log ("Corrida de consumo: {0}" -f $corrida)

# ── 7) Jueces ─────────────────────────────────────────────────────────────────
$vVal = Run-App 'validacion' @('--validacion', $corrida)
$vBan = Run-App 'banco' @('--banco', $corrida)

Log ("RESULTADO FINAL: --validacion exit {0} | --banco exit {1}" -f $vVal, $vBan)
if ($vVal -eq 0 -and $vBan -eq 0) {
    Log 'TODO EN VERDE: perfiles por familia persistidos. --banco-crear (adoptar como referencia) queda a decision del usuario.'
    exit 0
}
Log 'HAY DESVIACION: nada mas se toca. Revisar paso_banco.log/paso_validacion.log. Recordar: los knobs de la 79ª pueden explicar la regresion (P008/P021). Decidir: revert de perfiles (perfiles_backup.csv), biseccion de knobs, o adoptar con --banco-crear.'
exit 1
