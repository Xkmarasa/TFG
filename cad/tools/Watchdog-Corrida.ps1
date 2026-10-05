# Watchdog-Corrida.ps1 — el F28 extraído a herramienta reutilizable (18ª entrega, problema 4).
#
# HISTORIA: el watchdog de progreso nació dentro de Corridas-Pendientes.ps1 (90ª-nonies) tras el
# incidente del RPC HANG (INVENTOR_BUGS): el App queda VIVO esperando a un Inventor MUERTO sin
# lanzar excepción, y el paso colgaba hasta el tope global. Solo protegía las corridas nocturnas;
# las corridas de sesión iban sin red. Esta herramienta es el MISMO criterio, para cualquier
# corrida:
#   señal fiable de cuelgue = log SIN CRECER >= StallMinutes  Y  Inventor.exe AUSENTE.
#   Con Inventor vivo JAMÁS se mata (las piezas lentas son legítimas — la lección del F28).
#
# USO (desde otra consola o script, tras lanzar la corrida):
#   .\tools\Watchdog-Corrida.ps1 -LogFile logs\mi_corrida.log -TargetPid <pid del dotnet/App>
#   .\tools\Watchdog-Corrida.ps1 -LogFile ... -TargetPid ... -StallMinutes 15 -PollSeconds 30
#
# SALIDAS: 0 = el proceso terminó solo (sin intervención) · 998 = MATADO por el watchdog
# (RPC hang: log parado e Inventor ausente) · 2 = parámetros inválidos.
# El veredicto se escribe también en <LogFile>.watchdog.log — la corrida no se toca.

param(
    [Parameter(Mandatory = $true)][string]$LogFile,
    [Parameter(Mandatory = $true)][int]$TargetPid,
    [int]$StallMinutes = 10,
    [int]$PollSeconds = 30
)

$ErrorActionPreference = 'Continue'
$wdLog = "$LogFile.watchdog.log"
function WdLog($m) {
    $l = "[{0}] {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $m
    $l | Out-File $wdLog -Append -Encoding utf8
    Write-Host $l
}

$p = Get-Process -Id $TargetPid -ErrorAction SilentlyContinue
if (-not $p) { WdLog "PID $TargetPid no existe — nada que vigilar."; exit 2 }
# PS 5.1: sin cachear el Handle, ExitCode devuelve vacío (bug cazado en la 90ª-noche).
$null = $p.Handle

WdLog "Vigilando PID $TargetPid · log '$LogFile' · stall $StallMinutes min · poll $PollSeconds s."

while (-not $p.HasExited) {
    Start-Sleep -Seconds $PollSeconds
    $ageMin = if (Test-Path $LogFile) {
        ((Get-Date) - (Get-Item $LogFile).LastWriteTime).TotalMinutes
    } else { 0 }
    $invVivo = @(Get-Process Inventor -ErrorAction SilentlyContinue).Count -gt 0
    if ($ageMin -ge $StallMinutes -and -not $invVivo) {
        try { $p.Kill() } catch {}
        WdLog ("MATADO por watchdog de PROGRESO: {0:0} min sin avance de log e Inventor AUSENTE " -f $ageMin)
        WdLog "(RPC hang — App vivo, Inventor muerto; INVENTOR_BUGS). Exit 998."
        exit 998
    }
}

WdLog "El proceso $TargetPid terminó solo (exit $($p.ExitCode)) — sin intervención."
exit 0
