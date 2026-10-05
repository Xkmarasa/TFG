# ============================================================================
# corrida_nocturna.ps1 (87a-ter) - VALIDACION CONTRA EL DELINEANTE (PLAN v2)
# ----------------------------------------------------------------------------
# DOS CORRIDAS por TODOS los planos (los 227 proyectos .iam, uno por cada .idw
# del delineante) + todo el flujo + calibraciones, y APAGA al terminar.
#
# Las dos corridas son BASELINE vs CALIBRADO, para medir si calibrar acerca el
# criterio del generador al del delineante:
#   Pasada 1 (sin_calibracion): --generate            -> decisiones -> comparar
#   Pasada 2 (con_calibracion): --generate --con-calibracion -> decisiones -> comparar
# La comparacion empareja *.decisions.json POR NOMBRE contra 227_idw y mide la
# coincidencia por eje (seleccion/referencias/orden/agrupaciones/vistas/semantica).
#
# Fases: (0) ESPERAR a que Inventor y toda corrida de App terminen; (0b) backups;
# (1) build 0/0 + suite; (2) decisiones del delineante (227_idw, una vez);
# (3) opcional -Recalibrar: --auto-calibrar --por-familia (HORAS); (4) descubrir
# los proyectos; (5) Pasada 1 baseline; (6) Pasada 2 calibrada; (7) informe con
# la coincidencia de cada pasada y su delta; (8) APAGAR.
#
# COSTE: son 227 generaciones x 2 pasadas -> ESCALA DE HORAS (dia). Usar -Max N
# o -SoloUno para acotar.
#
# CALIBRACION (regla 87ª-quinvicies): por defecto la nocturna USA LO YA CALIBRADO
# (calibracion-perfiles.csv, que incluye las adopciones Soporte/Eje del 26-07) y va
# DIRECTA a las pasadas de medicion. -Recalibrar es EXCEPCIONAL: medido en real,
# con -Evaluaciones 96 costo 17,5 h + 38,5 h en solo 2 proyectos y se comio el fin
# de semana SIN llegar a medir. Solo recalibrar con motivo (biblioteca regenerada,
# knob nuevo) y con -Evaluaciones moderado (<=32).
#
# IMPORTANTE: lanzar desde PowerShell NORMAL (no admin): el COM de Inventor FALLA
# con 0x80080005 si el proceso cliente es ELEVADO. shutdown /s NO necesita admin.
#
# WATCHDOG (2026-07-27): un job en segundo plano cierra solo los DIALOGOS de
# error de Inventor (clase '#32770') que bloquearian la corrida esperando un
# clic (WM_CLOSE -> OK -> CANCELAR; registro en watchdog.log). El proyecto cuyo
# dialogo se cierra queda como FALLO y la corrida sigue. -SinWatchdog lo apaga;
# -WatchdogSeg N cambia el sondeo (default 15 s).
# ============================================================================
param(
    [string[]]$Proyectos,    # rutas .iam explicitas (si no, se descubren los 227 bajo la raiz)
    [int]$Max = 0,           # limitar a los primeros N proyectos (0 = todos)
    [switch]$SoloUno,        # solo el primero (humo)
    [switch]$Recalibrar,     # re-lanzar --auto-calibrar --por-familia antes (anade horas)
    [int]$Evaluaciones = 32, # profundidad de la calibracion POR FAMILIA. Solo con -Recalibrar.
                             # AVISO: 96 evals = dias de Inventor (medido 24-26/07); mantener <=32.
    [switch]$SinDataset,     # reutilizar los *.decisions.json del delineante si ya existen
    [switch]$ConDelineante,  # 3a pasada con --con-delineante (I2/E2: aplica la estrategia
                             # documental aprendida — iso por politica). Mide su efecto en el Behaviour.
    [switch]$NoApagar,       # no apagar al terminar (por defecto SI apaga)
    [int]$WatchdogSeg = 15,  # cada cuantos segundos el watchdog busca dialogos de Inventor (0 = nunca)
    [switch]$SinWatchdog     # desactivar el watchdog de dialogos
)

$ErrorActionPreference = 'Continue'
$repo = Split-Path -Parent $PSScriptRoot
$dll  = Join-Path $repo 'src\App\bin\Debug\net8.0-windows\App.dll'
$manualIdw = 'C:\Users\jordinana\Desktop\Camarasa\227_idw'
$proyectosRoot = 'C:\Users\jordinana\Desktop\Camarasa\proyectos3d'

# Proyectos representativos para la calibracion por familia (si -Recalibrar).
# Cuantos MAS proyectos (con familias distintas), MEJOR se entrena cada familia: la calibracion
# por familia memoiza las generaciones y comparte el coste. Anade aqui mas .iam de los 227.
$iamsCalibracion = @(
    'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\14142-9077-301\14142-9077-301.iam',
    'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\Tolvas\12224 Tolva de envasado\Workspaces\Espacio de trabajo\20 Tolvas\200 Tolva envasado\01 Ensamblajes\12224-20-200 Tolva pulmón de envasado.iam',
    'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\Depositos\12659 Pulmon cocederas\12659-20-300 Deposito pulmon cocederas.iam',
    'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\Estructuras\11543 Soportación polipasto\Workspaces\Espacio de trabajo\10 Estructuras\10-400 Soportacion polipasto\11543-10-400 Soportacion polipasto.iam'
)

$logDir = Join-Path $repo ("logs\nocturna_{0}" -f (Get-Date -Format 'yyyyMMdd_HHmmss'))
New-Item -ItemType Directory -Force $logDir | Out-Null
$logFile = Join-Path $logDir 'corrida-nocturna.log'
$decisiones = New-Object System.Collections.Generic.List[string]
$mapa = New-Object System.Collections.Generic.List[string]
function Map([string]$que, [string]$donde, [string]$analizar) { $mapa.Add("| $que | ``$donde`` | $analizar |") }

function Log($m) {
    $l = "[{0}] {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $m
    $l | Out-File $logFile -Append -Encoding utf8; Write-Host $l
}
function Run-App([string]$label, [string[]]$a) {
    Log ("PASO {0}: App.dll {1}" -f $label, ($a -join ' '))
    & dotnet $dll @a 2>&1 | Out-File (Join-Path $logDir "paso_$label.log") -Encoding utf8
    $c = $LASTEXITCODE; Log ("PASO {0}: exit {1}" -f $label, $c); return $c
}

# ── WATCHDOG de dialogos de Inventor ─────────────────────────────────────────
# Un job en segundo plano sondea cada $WatchdogSeg s las ventanas de DIALOGO
# (clase Win32 '#32770') que pertenezcan a Inventor.exe y las CIERRA solas:
# 1º intento WM_CLOSE (equivale a la X/Cancelar); si el mismo dialogo sigue,
# 2º intento boton OK (WM_COMMAND IDOK); despues CANCELAR (IDCANCEL). Cerrar el
# modal hace FALLAR la llamada COM del proyecto en curso -> la App lo anota como
# fallo y la corrida SIGUE con el siguiente (antes: toda la noche parada
# esperando un clic). Solo toca dialogos de Inventor.exe — jamas su ventana
# principal ni otras apps. Registro: watchdog.log. Desactivar: -SinWatchdog.
$watchdogJob = $null
if (-not $SinWatchdog -and $WatchdogSeg -gt 0) {
    $watchdogJob = Start-Job -Name 'wd-dialogos' -ArgumentList $WatchdogSeg, (Join-Path $logDir 'watchdog.log') -ScriptBlock {
        param($poll, $wlog)
        Add-Type @"
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class WdWin32 {
    public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr lp);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet=CharSet.Auto)] public static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll", CharSet=CharSet.Auto)] public static extern int GetWindowText(IntPtr h, StringBuilder sb, int n);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr wp, IntPtr lp);
}
"@
        $WM_CLOSE = 0x0010; $WM_COMMAND = 0x0111  # IDOK=1, IDCANCEL=2
        $intentos = @{}
        function WLog($m) { "[{0}] {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $m | Out-File $wlog -Append -Encoding utf8 }
        WLog "Watchdog de dialogos iniciado (sondeo cada $poll s)."
        while ($true) {
            try {
                $pids = @(Get-Process Inventor -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Id)
                if ($pids.Count -gt 0) {
                    $dialogos = New-Object System.Collections.Generic.List[IntPtr]
                    $cb = [WdWin32+EnumProc] {
                        param($h, $lp)
                        [uint32]$wpid = 0
                        [void][WdWin32]::GetWindowThreadProcessId($h, [ref]$wpid)
                        if (($pids -contains [int]$wpid) -and [WdWin32]::IsWindowVisible($h)) {
                            $cls = New-Object System.Text.StringBuilder 256
                            [void][WdWin32]::GetClassName($h, $cls, 256)
                            if ($cls.ToString() -eq '#32770') { $dialogos.Add($h) }
                        }
                        return $true
                    }
                    [void][WdWin32]::EnumWindows($cb, [IntPtr]::Zero)
                    foreach ($h in $dialogos) {
                        $t = New-Object System.Text.StringBuilder 512
                        [void][WdWin32]::GetWindowText($h, $t, 512)
                        $titulo = $t.ToString()
                        $clave = "$h"
                        $n = 0; if ($intentos.ContainsKey($clave)) { $n = $intentos[$clave] }
                        $intentos[$clave] = $n + 1
                        if ($n -eq 0) {
                            [void][WdWin32]::PostMessage($h, $WM_CLOSE, [IntPtr]::Zero, [IntPtr]::Zero)
                            WLog "CERRADO dialogo (WM_CLOSE): '$titulo'"
                        } elseif ($n -eq 1) {
                            [void][WdWin32]::PostMessage($h, $WM_COMMAND, [IntPtr]1, [IntPtr]::Zero)
                            WLog "CERRADO dialogo (boton OK): '$titulo'"
                        } else {
                            [void][WdWin32]::PostMessage($h, $WM_COMMAND, [IntPtr]2, [IntPtr]::Zero)
                            WLog "CERRADO dialogo (boton CANCELAR): '$titulo'"
                        }
                    }
                }
            } catch { WLog "aviso: $_" }
            Start-Sleep -Seconds $poll
        }
    }
    Log "Watchdog de dialogos de Inventor ACTIVO (sondeo cada $WatchdogSeg s; registro en watchdog.log). Desactivar: -SinWatchdog."
}
function Apagar([string]$estado) {
    # CENTINELA de fin (89ª-ter): fichero vacío, inmune a encodings — lo vigilan los monitores.
    New-Item -ItemType File -Force (Join-Path $logDir 'FIN.marker') | Out-Null
    # Parar el watchdog y resumir su trabajo en el informe (cuantos dialogos cerro).
    if ($watchdogJob) {
        $wlogPath = Join-Path $logDir 'watchdog.log'
        $cerrados = 0
        if (Test-Path $wlogPath) {
            $cerrados = (Select-String $wlogPath -Pattern 'CERRADO dialogo' -ErrorAction SilentlyContinue | Measure-Object).Count
        }
        if ($cerrados -gt 0) {
            $decisiones.Add("Watchdog: cerro $cerrados dialogo(s) de Inventor (titulos en watchdog.log) - los proyectos afectados constan como fallo y la corrida siguio.")
        }
        try { Stop-Job $watchdogJob -ErrorAction Stop } catch {}
        try { Remove-Job $watchdogJob -Force -ErrorAction Stop } catch {}
    }
    $decisiones.Add("Estado final: $estado")
    Actualizar-Docs
    if ($NoApagar) { Log 'Fin (sin apagar: -NoApagar).'; return }
    Log 'APAGANDO el equipo en 60 s. Cancelar: shutdown /a'
    shutdown /s /t 60
}
function Actualizar-Docs {
    $fecha = Get-Date -Format 'yyyy-MM-dd HH:mm'
    $m = @()
    $m += "# Coincidencia con el delineante (PLAN v2) - corrida_nocturna ($fecha)"
    $m += ""
    $m += "> Dos corridas (sin/con calibracion) por TODOS los proyectos, comparadas por NOMBRE"
    $m += "> con los planos del delineante (227_idw). Analisis: empezar por el delta de coincidencia."
    $m += ""
    $m += "## Resultados"
    foreach ($d in $decisiones) { $m += "- $d" }
    $m += ""
    $m += "## Donde esta cada cosa"
    $m += "| Que | Donde | Que analizar |"
    $m += "|---|---|---|"
    foreach ($fila in $mapa) { $m += $fila }
    $m += "| Logs de todos los pasos | ``logs\$(Split-Path -Leaf $logDir)\`` | paso_*.log |"
    $mapaPath = Join-Path $repo 'documentacion\COINCIDENCIA_DELINEANTE_NOCHE.md'
    ($m -join "`r`n") + "`r`n" | Out-File $mapaPath -Encoding utf8
    Log "Informe escrito: $mapaPath"

    $bloque = @()
    $bloque += ""
    $bloque += "## COINCIDENCIA con el delineante - corrida_nocturna.ps1 ($fecha)"
    $bloque += ""
    $bloque += "> Detalle: [COINCIDENCIA_DELINEANTE_NOCHE.md](COINCIDENCIA_DELINEANTE_NOCHE.md)"
    $bloque += ""
    foreach ($d in $decisiones) { $bloque += "- $d" }
    $texto = ($bloque -join "`r`n") + "`r`n"
    Add-Content -Path (Join-Path $repo 'documentacion\CONTEXTO_PROYECTO.md') -Value $texto -Encoding UTF8
    Log 'CONTEXTO_PROYECTO.md actualizado con la coincidencia.'
}

# Una PASADA sobre todos los proyectos: genera (con o sin calibracion), extrae
# decisiones y compara contra el delineante. Devuelve la media de coincidencia.
function Pasada([string]$etiqueta, [bool]$conCalibracion, $listaProyectos, [bool]$conDelineante = $false) {
    Log ("=== PASADA '{0}' sobre {1} proyecto(s) ===" -f $etiqueta, $listaProyectos.Count)
    $coincidencias = New-Object System.Collections.Generic.List[double]
    $i = 0
    foreach ($p in $listaProyectos) {
        $i++
        $safe = ("{0}_{1:D3}_{2}" -f $etiqueta, $i, ($p.Name -replace '[^\w\-]', '_'))
        $genArgs = @($p.Iam, '--generate')
        if ($conCalibracion) { $genArgs += '--con-calibracion' }
        if ($conDelineante) { $genArgs += '--con-delineante' }  # I2/E2: aplica la estrategia documental aprendida
        $c = Run-App ("gen_$safe") $genArgs
        if ($c -ne 0) { $decisiones.Add("[$etiqueta] $($p.Name): generacion FALLO (exit $c)."); continue }
        $corrida = (Get-ChildItem (Join-Path $repo 'output') -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName

        if ((Run-App ("dec_$safe") @('--decisiones', $corrida)) -ne 0) {
            $decisiones.Add("[$etiqueta] $($p.Name): --decisiones (generado) FALLO."); continue
        }
        Run-App ("cmp_$safe") @('--comparar-decisiones', $corrida, $manualIdw) | Out-Null
        $linea = Select-String -Path (Join-Path $logDir "paso_cmp_$safe.log") -Pattern 'coincidencia global media' | Select-Object -Last 1
        if ($linea -and $linea.Line -match '(\d+(?:[.,]\d+)?)\s*%') {
            $val = [double]($matches[1] -replace ',', '.')
            $coincidencias.Add($val)
            Log ("[$etiqueta] $($p.Name): coincidencia $val %")
        } else {
            Log ("[$etiqueta] $($p.Name): sin planos casados por nombre")
        }
    }
    if ($coincidencias.Count -gt 0) {
        $media = [math]::Round(($coincidencias | Measure-Object -Average).Average, 1)
        $decisiones.Add("PASADA '$etiqueta': coincidencia media $media % sobre $($coincidencias.Count) proyecto(s) con planos casados.")
        return $media
    }
    $decisiones.Add("PASADA '$etiqueta': ningun proyecto caso por nombre.")
    return -1
}

Set-Location $repo
Log '=== CORRIDA NOCTURNA (dos corridas por todos los planos) INICIADA ==='

# ── 0) ESPERAR a que Inventor y cualquier corrida de App terminen ────────────
Log 'Esperando a que terminen Inventor y las corridas de App en marcha...'
while ($true) {
    $app = Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" | Where-Object { $_.CommandLine -match 'App\.dll' }
    $inv = Get-Process Inventor -ErrorAction SilentlyContinue
    if ($null -eq $app -and $null -eq $inv) { break }
    $que = @()
    if ($app) { $que += "corrida App.dll (PID $($app.ProcessId))" }
    if ($inv) { $que += "Inventor.exe (PID $(($inv | Select-Object -First 1).Id))" }
    Log ("En marcha: {0} - esperando 120 s..." -f ($que -join ', '))
    Start-Sleep -Seconds 120
}
Log 'Inventor cerrado y sin corridas de App: se puede compilar y generar.'

# ── 0b) Backups ──────────────────────────────────────────────────────────────
$backupDir = Join-Path $repo 'backup'
New-Item -ItemType Directory -Force $backupDir | Out-Null
foreach ($f in @('calibracion-referencias.csv', 'calibracion-perfiles.csv')) {
    $src = Join-Path $repo $f
    if (Test-Path $src) { Copy-Item $src (Join-Path $backupDir ("{0}_{1}" -f (Get-Date -Format 'yyyyMMdd_HHmmss'), $f)) -Force }
}
Log 'Backups en backup\.'

# ── 1) Build 0/0 + suite ─────────────────────────────────────────────────────
Log 'Compilando la solucion...'
& dotnet build (Join-Path $repo 'InventorDrawingAutomation.sln') -v q -nologo 2>&1 | Out-File (Join-Path $logDir 'build.log') -Encoding utf8
if ($LASTEXITCODE -ne 0) { $decisiones.Add('BUILD FALLO (revisar build.log).'); Apagar 'ABORTADO en build'; exit 1 }
& dotnet run --project (Join-Path $repo 'src\Core.Tests') 2>&1 | Out-File (Join-Path $logDir 'suite.log') -Encoding utf8
if ($LASTEXITCODE -ne 0) { $decisiones.Add('SUITE EN ROJO (revisar suite.log).'); Apagar 'ABORTADO en suite'; exit 1 }
$decisiones.Add('Build 0/0 y suite verde.')

# ── 2) Decisiones del DELINEANTE (227_idw) una sola vez ──────────────────────
if (-not (Test-Path $manualIdw)) { $decisiones.Add("227_idw no existe: imposible comparar."); Apagar 'ABORTADO sin dataset manual'; exit 1 }
$yaHay = (Get-ChildItem $manualIdw -Recurse -Filter '*.decisions.json' -ErrorAction SilentlyContinue | Measure-Object).Count
if ($SinDataset -and $yaHay -gt 0) {
    $decisiones.Add("Decisiones del delineante: REUTILIZADAS ($yaHay presentes).")
} else {
    if ((Run-App 'delineante_decisiones' @('--decisiones', $manualIdw)) -ne 0) { $decisiones.Add('--decisiones sobre 227_idw FALLO.'); Apagar 'ABORTADO en decisiones del delineante'; exit 1 }
    $decisiones.Add('Decisiones del delineante extraidas (227).')
}
Map 'Decisiones del delineante (ground truth)' $manualIdw '*.decisions.json por plano manual'

# ── 2b) Knowledge Base + POLITICAS del delineante (87a-septies): mina los *.decisions.json en
# patrones + politicas (PolicyRepository → politicas.json) — el conocimiento explicito para la
# interpretacion/calibracion posterior. No abre Inventor.
if ((Run-App 'delineante_minar' @('--minar-decisiones', $manualIdw)) -eq 0) {
    $decisiones.Add('Knowledge base + politicas del delineante minadas (politicas.json en 227_idw).')
    Map 'KnowledgeBase + politicas del delineante' (Join-Path $manualIdw 'politicas.json') 'patrones por familia (Document/Drafting) + politicas con evidencia por plano y confianza'
}

# ── 3) Calibracion por familia (opcional) ────────────────────────────────────
if ($Recalibrar) {
    Log ("AVISO -Recalibrar: coste medido {0} evals = HORAS/DIA por proyecto (24-26/07: 17,5h+38,5h con 96). Cancelar: Ctrl+C ahora." -f $Evaluaciones)
    $refCsv = Join-Path $repo 'calibracion-referencias.csv'
    foreach ($extraIam in $iamsCalibracion) {
        if (-not (Test-Path $extraIam)) { $decisiones.Add("Calibracion: no existe '$extraIam' (saltada)."); continue }
        $nombre = [System.IO.Path]::GetFileNameWithoutExtension($extraIam) -replace '[^\w\-]', '_'
        Run-App ("calibrar_$nombre") @($extraIam, '--auto-calibrar', '--referencia', $refCsv, '--por-familia', '--evaluaciones', "$Evaluaciones") | Out-Null
        $decisiones.Add("Calibracion por familia con ${nombre} ($Evaluaciones evals): adopciones en paso_calibrar_$nombre.log.")
    }
} else {
    $decisiones.Add('Calibracion: usando la VIGENTE (calibracion-perfiles.csv, con adopciones Soporte/Eje del 26-07) - directo a MEDIR. -Recalibrar solo con motivo.')
    Log 'Calibracion VIGENTE en uso (sin recalibrar): las pasadas empiezan ya.'
}

# ── 4) Descubrir los proyectos (los 227 .iam, o el override) ─────────────────
if ($Proyectos -and $Proyectos.Count -gt 0) {
    $lista = $Proyectos | ForEach-Object { @{ Name = [System.IO.Path]::GetFileNameWithoutExtension($_); Iam = $_ } }
} elseif (Test-Path $proyectosRoot) {
    $lista = Get-ChildItem $proyectosRoot -Recurse -Filter *.iam -ErrorAction SilentlyContinue |
        Sort-Object FullName | ForEach-Object { @{ Name = $_.BaseName; Iam = $_.FullName } }
} else {
    $decisiones.Add("No hay -Proyectos ni existe $proyectosRoot."); Apagar 'ABORTADO sin proyectos'; exit 1
}
if ($SoloUno) { $lista = @($lista[0]) }
elseif ($Max -gt 0 -and $lista.Count -gt $Max) { $lista = $lista[0..($Max - 1)] }
$decisiones.Add("Proyectos a generar: $($lista.Count) (raiz $proyectosRoot).")
Log ("Descubiertos {0} proyecto(s)." -f $lista.Count)

# ── 5-6) DOS PASADAS: baseline y calibrada ───────────────────────────────────
$mediaBase = Pasada 'sin_calibracion' $false $lista
$mediaCal  = Pasada 'con_calibracion' $true  $lista

# 3a pasada OPCIONAL (I2/E2): calibrada + --con-delineante = la generacion APLICA la estrategia
# documental aprendida (iso por politica). Mide si CONSUMIR el conocimiento acerca al delineante.
if ($ConDelineante) {
    $mediaDel = Pasada 'con_delineante' $true $lista $true
    if ($mediaCal -ge 0 -and $mediaDel -ge 0) {
        $deltaDel = [math]::Round($mediaDel - $mediaCal, 1)
        $signoD = if ($deltaDel -ge 0) { '+' } else { '' }
        $decisiones.Add("DELTA de consumo I2 (--con-delineante): $signoD$deltaDel puntos (con_delineante=$mediaDel % vs con_calibracion=$mediaCal %). >0 = CONSUMIR el conocimiento acerca al delineante -> candidato a activar EnableConsumption.")
    }
} else { $decisiones.Add('Consumo I2 (--con-delineante): NO probado (usar -ConDelineante para medir su efecto).') }

if ($mediaBase -ge 0 -and $mediaCal -ge 0) {
    $delta = [math]::Round($mediaCal - $mediaBase, 1)
    $signo = if ($delta -ge 0) { '+' } else { '' }
    $decisiones.Add("DELTA de calibracion: $signo$delta puntos de coincidencia (con=$mediaCal % vs sin=$mediaBase %). >0 = calibrar ACERCA al delineante.")
}
Map 'Corridas de las dos pasadas' (Join-Path $repo 'output') 'output\<ts> por proyecto; decisiones-coincidencia.csv (por plano) en cada corrida'

Apagar 'COMPLETADO'
