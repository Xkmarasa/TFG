# ============================================================================
# Corridas-Pendientes.ps1 (87a) — corridas pendientes + comparacion + decision +
# actualizacion de PENDIENTES/CONTEXTO + APAGADO del equipo.
# Fases: (0) esperar a que no haya corridas de App en marcha; (0b) backups;
# (1) build 0/0 + suite verde (activa F1a/86-ter, metricas/86-quater y firma de
# decision/87a); (1b) A2 — regenerar la biblioteca de los 227 con el binario
# nuevo (ganan adn_* + decision_* + semantica toleradas/roscas del texto);
# (1c) calibracion multi-proyecto por familia (-SaltarCalibracion para omitirla:
# es el paso de HORAS); (2) DOS CORRIDAS CONSECUTIVAS del generador —
# corrida A: F1a --con-calibracion (la de la decision de banco) y
# corrida B: F1a SIN calibracion (aisla KNOBS de PERFILES: la medida limpia que
# pedia la decision de la 79a — P010 dio 80 con knobs+perfiles y 94 con knobs
# solos); (3) jueces --validacion/--banco de A + --banco de B + --metricas
# cruzadas; (4) DECISION (conservadora: banco solo si ambos jueces de A en
# verde); (5) anexar resultados a PENDIENTES/CONTEXTO; (6) apagado.
# NO bisecta knobs uno a uno (la corrida B ya separa knobs de perfiles) ni corre
# A4 (falta modelo con eje+rodamiento+rosca).
# ============================================================================
# 86a-septies: + --metricas (run-*.csv, F1e-4), + 3 corridas --estrategia A|B|C
# del DSO (-SaltarEstrategias para omitirlas), + biblioteca VERSIONADA (F1e-6).
# 87a: SIN --umbral en --validacion (pisaba el tope 320 de ProfessionalReference
# — falso rojo del 23-07); + paso A2; + corrida B sin calibracion.
# 87a-bis: -ConDecisiones opt-in — DATASET de decisiones (PLAN v2 Fase 2: --decisiones
# sobre los 227, ~15 min, abre Inventor) + KnowledgeBase minada (--minar-decisiones).
# NOTA: shutdown /s no requiere admin en sesion propia; si tu equipo lo pide, lanza este
# script desde una PowerShell elevada. NUNCA se almacenan contrasenas aqui.
param([switch]$SaltarEstrategias, [switch]$SaltarCalibracion, [switch]$ConDecisiones, [switch]$NoApagar, [switch]$Apagar,
      [int]$MaxHoras = 12,
      [switch]$SinWatchdog,
      [string]$SamplesRoot = 'C:\Users\Public\Documents\Autodesk\Inventor 2027\Samples',
      # 90ª (cambio 2): proyectos DISCREPANTES — donde las políticas E7 chocan con el perfil
      # (Depósito: sección=sí 100% · Tolva: iso=sí 89% · Soportación/Estructuras: nº-vistas).
      # Cada uno se genera CON y SIN consumo y se mide el Behaviour de ambos (delta real).
      # @() = fase saltada.
      [string[]]$ProyectosMedicion = @(
          'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\Depositos\12659 Pulmon cocederas\12659-20-300 Deposito pulmon cocederas.iam',
          'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\Tolvas\12224 Tolva de envasado\Workspaces\Espacio de trabajo\20 Tolvas\200 Tolva envasado\01 Ensamblajes\12224-20-200 Tolva pulmón de envasado.iam',
          'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\Estructuras\11543 Soportación polipasto\Workspaces\Espacio de trabajo\10 Estructuras\10-400 Soportacion polipasto\11543-10-400 Soportacion polipasto.iam'))
$fechaLimite = (Get-Date).AddHours($MaxHoras)
function QuedaTiempo { return ((Get-Date) -lt $script:fechaLimite) }
$idw227 = 'C:\Users\jordinana\Desktop\Camarasa\227_idw'

$ErrorActionPreference = 'Continue'
$repo = Split-Path -Parent $PSScriptRoot
$dll  = Join-Path $repo 'src\App\bin\Debug\net8.0-windows\App.dll'
$iam  = 'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\14142-9077-301\14142-9077-301.iam'

# Proyectos ADICIONALES de calibracion (multi-.iam, 86a-octies): sus planos manuales estan en
# los 227 -> emparejamiento por NOMBRE EXACTO y cobertura de familias (Tolvas/Depositos/
# Estructuras) que el 14142 no tiene. Se calibran POR FAMILIA (mantener-o-mejorar) ANTES de la
# corrida F1a, para que esta use los perfiles enriquecidos.
$iamsCalibracion = @(
    'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\Tolvas\12224 Tolva de envasado\Workspaces\Espacio de trabajo\20 Tolvas\200 Tolva envasado\01 Ensamblajes\12224-20-200 Tolva pulmón de envasado.iam',
    'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\Depositos\12659 Pulmon cocederas\12659-20-300 Deposito pulmon cocederas.iam',
    'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\Estructuras\11543 Soportación polipasto\Workspaces\Espacio de trabajo\10 Estructuras\10-400 Soportacion polipasto\11543-10-400 Soportacion polipasto.iam'
)
$logDir = Join-Path $repo ("logs\pendientes_{0}" -f (Get-Date -Format 'yyyyMMdd_HHmmss'))
New-Item -ItemType Directory -Force $logDir | Out-Null
$logFile = Join-Path $logDir 'corridas-pendientes.log'
$decisiones = New-Object System.Collections.Generic.List[string]
# MAPA de resultados (86a-nonies): que se genero y DONDE — para el analisis del dia siguiente.
$mapa = New-Object System.Collections.Generic.List[string]
function Map([string]$que, [string]$donde, [string]$analizar) {
    $mapa.Add("| $que | ``$donde`` | $analizar |")
}

function Log($m) {
    $l = "[{0}] {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $m
    $l | Out-File $logFile -Append -Encoding utf8; Write-Host $l
}
function Run-App([string]$label, [string[]]$a) {
    if (-not (QuedaTiempo)) { Log ("PASO {0}: OMITIDO - tope de {1}h alcanzado" -f $label, $MaxHoras); $script:decisiones.Add("[$label] OMITIDO por tope de $MaxHoras h."); return 1 }
    Log ("PASO {0}: App.dll {1}" -f $label, ($a -join ' '))
    # F28 (90ª-nonies, incidente 28-07): WATCHDOG DE PROGRESO. El RPC hang deja al App VIVO
    # esperando a un Inventor MUERTO sin lanzar excepción (INVENTOR_BUGS §RPC HANG) —
    # RunResilient no lo cubre y el paso se quedaba colgado hasta el tope global. Señal fiable:
    # log del paso SIN CRECER >= $stallMin minutos Y Inventor.exe AUSENTE -> matar el paso
    # (exit 998) y que el script siga. Con Inventor vivo JAMAS se mata (piezas lentas son
    # legítimas). stderr va a paso_<label>.log.err (Start-Process no permite unificarlos).
    $pasoLog = Join-Path $logDir "paso_$label.log"
    $args2 = @($dll) + $a
    $argStr = ($args2 | ForEach-Object { if ($_ -match '[\s"]') { '"' + ($_ -replace '"', '\"') + '"' } else { $_ } }) -join ' '
    $p = Start-Process -FilePath 'dotnet' -ArgumentList $argStr -RedirectStandardOutput $pasoLog `
        -RedirectStandardError ($pasoLog + '.err') -PassThru -NoNewWindow
    # BUG ARREGLADO (90ª-noche): sin cachear el Handle, $p.ExitCode devuelve VACÍO en PS 5.1 y
    # los "exit " en blanco hicieron que pasos COMPLETADOS (A2 227/227) se reportaran FALLO
    # ($null -ne 0 es true). Leer .Handle una vez lo cachea y ExitCode se vuelve legible.
    $null = $p.Handle
    $stallMin = 10
    while (-not $p.HasExited) {
        Start-Sleep -Seconds 30
        if (-not (QuedaTiempo)) {
            try { $p.Kill() } catch {}
            Log ("PASO {0}: MATADO por tope global de {1}h." -f $label, $MaxHoras)
            $script:decisiones.Add("[$label] MATADO por tope de $MaxHoras h.")
            return 997
        }
        $ageMin = if (Test-Path $pasoLog) { ((Get-Date) - (Get-Item $pasoLog).LastWriteTime).TotalMinutes } else { 0 }
        $invVivo = @(Get-Process Inventor -ErrorAction SilentlyContinue).Count -gt 0
        if ($ageMin -ge $stallMin -and -not $invVivo) {
            try { $p.Kill() } catch {}
            Log ("PASO {0}: MATADO por watchdog de PROGRESO ({1:0} min sin avance de log e Inventor ausente - RPC hang, INVENTOR_BUGS)." -f $label, $ageMin)
            $script:decisiones.Add("[$label] MATADO por watchdog de progreso (F28): RPC hang (App vivo, Inventor muerto).")
            return 998
        }
    }
    $p.WaitForExit() # drena el estado del proceso; con el Handle cacheado, ExitCode es fiable
    $c = $p.ExitCode
    if ($null -eq $c) { $c = 0; Log ("PASO {0}: ExitCode ilegible - se asume 0 (proceso terminó solo)." -f $label) }
    Log ("PASO {0}: exit {1}" -f $label, $c); return $c
}
function Detener-Watchdog { Get-Job -Name 'wd-dialogos' -ErrorAction SilentlyContinue | Stop-Job -PassThru | Remove-Job -Force }
function Apagar([string]$estado) {
    Detener-Watchdog
    # CENTINELA de fin (89ª-ter): fichero vacío, inmune a encodings — lo vigilan los monitores.
    New-Item -ItemType File -Force (Join-Path $logDir 'FIN.marker') | Out-Null
    $decisiones.Add("Estado final: $estado")
    Actualizar-Docs
    if (-not $Apagar) { Log 'Fin SIN APAGAR (por defecto desde 88ª-septies; usar -Apagar para apagar al terminar).'; return }
    Log 'APAGANDO el equipo en 60 s (orden del usuario). Cancelar: shutdown /a'
    shutdown /s /t 60
}
function Actualizar-Docs {
    $fecha = Get-Date -Format 'yyyy-MM-dd HH:mm'

    # ── MAPA DE RESULTADOS: un unico fichero con donde esta cada output ──
    $m = @()
    $m += "# Mapa de resultados de la noche ($fecha) — Corridas-Pendientes.ps1"
    $m += ""
    $m += "> Generado automaticamente. Analisis del dia siguiente: empezar por las DECISIONES,"
    $m += "> despues run-regressions.csv de la corrida F1a, despues los paso_*.log citados."
    $m += ""
    $m += "## Decisiones tomadas"
    foreach ($d in $decisiones) { $m += "- $d" }
    $m += ""
    $m += "## Donde esta cada cosa"
    $m += "| Que | Donde | Que analizar |"
    $m += "|---|---|---|"
    foreach ($fila in $mapa) { $m += $fila }
    $m += "| Logs de todos los pasos | ``logs\$(Split-Path -Leaf $logDir)\`` | paso_*.log (salida completa de cada comando) |"
    $m += "| Backups previos | ``backup\`` | referencias/perfiles con timestamp, por si hay que revertir |"
    $m += ""
    $m += "## Orden de analisis sugerido"
    $m += "1. Decisiones de arriba + run-regressions.csv de la corrida A (severidad por plano)."
    $m += "2. ATRIBUCION knobs vs perfiles: paso_f1a_banco.log (A) contra paso_f1a_banco_sincal.log (B) y contra 20260722_124016 (knobs solos) — mirar P010/P008/P021."
    $m += "3. Resumen_Corrida.html de la corrida A (peor plano primero) + auditoria_plan/redundancia_podadas/firma_decision en los .quality.txt."
    $m += "4. paso_calibrar_*.log: que familias ADOPTARON con cada proyecto (Tolva/Deposito/Estructura)."
    $m += "5. .adp-execution.json / .dso-evaluation.json de los despieces (fidelidad ADP, predicciones DSO)."
    $m += "6. Estrategias A/B/C: comparar sus run-quality-summary.csv (error/regret del DSO)."
    $m += "7. Decidir: knobs/perfiles (con la atribucion del punto 2), banco (--banco-crear) y pesos adn_*/decision_* (D7)."
    $mapaPath = Join-Path $repo 'documentacion\MAPA_RESULTADOS_NOCHE.md'
    ($m -join "`r`n") + "`r`n" | Out-File $mapaPath -Encoding utf8
    Log "Mapa de resultados escrito: $mapaPath"

    $bloque = @()
    $bloque += ""
    $bloque += "## RESULTADOS AUTOMATICOS de Corridas-Pendientes.ps1 ($fecha)"
    $bloque += ""
    $bloque += "> **MAPA COMPLETO de outputs para el analisis: [MAPA_RESULTADOS_NOCHE.md](MAPA_RESULTADOS_NOCHE.md)**"
    $bloque += ""
    foreach ($d in $decisiones) { $bloque += "- $d" }
    $bloque += "- Log completo: logs\$(Split-Path -Leaf $logDir)\ (paso_*.log)."
    $bloque += "- Knobs vs perfiles: la corrida B (sin calibracion) da la atribucion sin bisectar knob a knob. A4 no corrio (sin modelo)."
    $texto = ($bloque -join "`r`n") + "`r`n"
    Add-Content -Path (Join-Path $repo 'documentacion\PENDIENTES.md') -Value $texto -Encoding UTF8
    Add-Content -Path (Join-Path $repo 'documentacion\CONTEXTO_PROYECTO.md') -Value $texto -Encoding UTF8
    Log 'PENDIENTES.md y CONTEXTO_PROYECTO.md actualizados con resultados, decisiones y mapa.'
}

Set-Location $repo
Log '=== CORRIDAS PENDIENTES + DECISION INICIADO ==='

# ── 0) Esperar a que no haya corridas de App en marcha (regla de la 50a: jamas
# compilar con una corrida viva — los DLL del bin se pisan en caliente) ──
while ($true) {
    $busy = Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" |
        Where-Object { $_.CommandLine -match 'App\.dll' }
    if ($null -eq $busy) { break }
    Start-Sleep -Seconds 120
}
Log 'Sin corridas de App en marcha.'

# ── 0b) Backups (plan_calibracion_nocturna Fase 0) ───────────────────────────
$backupDir = Join-Path $repo 'backup'
New-Item -ItemType Directory -Force $backupDir | Out-Null
foreach ($f in @('calibracion-referencias.csv', 'calibracion-perfiles.csv')) {
    $src = Join-Path $repo $f
    if (Test-Path $src) {
        Copy-Item $src (Join-Path $backupDir ("{0}_{1}" -f (Get-Date -Format 'yyyyMMdd_HHmmss'), $f)) -Force
    }
}
Log 'Backups de calibracion-referencias/perfiles en backup\.'

# ── 1) Build 0/0 + suite (activa F1a + metricas) ─────────────────────────────
Log 'Compilando la solucion (activa 86-ter/quater)...'
& dotnet build (Join-Path $repo 'InventorDrawingAutomation.sln') -v q -nologo 2>&1 |
    Out-File (Join-Path $logDir 'build.log') -Encoding utf8
if ($LASTEXITCODE -ne 0) { $decisiones.Add('BUILD FALLO: nada mas se ejecuto (revisar build.log).'); Apagar 'ABORTADO en build'; exit 1 }
& dotnet run --project (Join-Path $repo 'src\Core.Tests') 2>&1 |
    Out-File (Join-Path $logDir 'suite.log') -Encoding utf8
if ($LASTEXITCODE -ne 0) { $decisiones.Add('SUITE EN ROJO: no se lanzo la corrida F1a (revisar suite.log).'); Apagar 'ABORTADO en suite'; exit 1 }

# -- WATCHDOG de dialogos: cierra ventanas #32770 (dialogos modales) de Inventor cada 45 s --
if (-not $SinWatchdog) {
    Start-Job -Name 'wd-dialogos' -ScriptBlock {
        Add-Type -TypeDefinition 'using System;using System.Runtime.InteropServices;using System.Text;public class WD{public delegate bool CB(IntPtr h,IntPtr l);[DllImport("user32.dll")]public static extern bool EnumWindows(CB cb,IntPtr l);[DllImport("user32.dll")]public static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);[DllImport("user32.dll")]public static extern int GetClassName(IntPtr h,StringBuilder s,int n);[DllImport("user32.dll")]public static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);}'
        while ($true) {
            $ids = @(Get-Process Inventor,senddmp,WerFault,CER,DWWIN -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Id)
            if ($ids.Count -gt 0) {
                $cb = [WD+CB]{ param($h,$l)
                    $sb = New-Object System.Text.StringBuilder 64; [void][WD]::GetClassName($h,$sb,64)
                    if ($sb.ToString() -eq '#32770') { $wpid = [uint32]0; [void][WD]::GetWindowThreadProcessId($h,[ref]$wpid)
                        if ($ids -contains [int]$wpid) { [void][WD]::PostMessage($h,0x0010,[IntPtr]::Zero,[IntPtr]::Zero) } }
                    return $true }
                [void][WD]::EnumWindows($cb,[IntPtr]::Zero)
            }
            Start-Sleep -Seconds 45
        }
    } | Out-Null
    Log ("Watchdog de dialogos ACTIVO + tope global {0}h (fin previsto {1:HH:mm}). -SinWatchdog para desactivar." -f $MaxHoras, $fechaLimite)
}

# -- ANEXO Plan Afinacion: F3 stress-test de samples + F4 calibracion vs acotados (si existen) --
if (Test-Path $SamplesRoot) {
    # ⚠️ BUG ARREGLADO (90ª, 28-07): este bloque PISABA la variable global $iam (la del 14142,
    # línea 38) — al salir del foreach, la corrida A/B/estrategias iban contra el ÚLTIMO sample
    # (Inkjet → stack overflow F23). Variables propias del bloque, jamás $iam.
    $stressIams = @()
    foreach ($proj in @('Brewmain_drawing','Fishing Rod','Inkjet Printer Prototype')) {
        $d = Join-Path $SamplesRoot $proj
        if (Test-Path $d) { $stressFound = Get-ChildItem $d -Recurse -Filter *.iam | Sort-Object Length -Descending | Select-Object -First 1
            if ($stressFound) { $stressIams += $stressFound.FullName } }
    }
    foreach ($stressIam in $stressIams) {
        $safe = [IO.Path]::GetFileNameWithoutExtension($stressIam) -replace '[^\w\-]','_'
        $c = Run-App ("stress_$safe") @($stressIam,'--generate')
        $decisiones.Add("[Anexo F3] stress-test ${safe}: exit $c" + $(if ($c -ne 0) {' (revisar log)'} else {' OK'}))
    }
    $acotados = Join-Path $SamplesRoot 'acotados'
    if ((Test-Path $acotados) -and (Get-ChildItem $acotados -Filter *.idw -ErrorAction SilentlyContinue)) {
        $c = Run-App 'anexo_refs_samples' @('--referencias-crear',$acotados)
        if ($c -eq 0 -and $stressIams.Count -gt 0) {
            $c2 = Run-App 'anexo_calibrar_samples' @($stressIams[0],'--auto-calibrar','--referencia',$acotados,'--por-familia','--evaluaciones','12','--algoritmo','cd')
            $decisiones.Add("[Anexo F4] calibracion por familia vs acotados: exit $c2 (12 evals).")
        }
    } else { $decisiones.Add('[Anexo F4] SALTADA: no hay acotados\*.idw (F2 del plan pendiente del usuario).') }
} else { $decisiones.Add("[Anexo] Samples no encontrado en $SamplesRoot - F3/F4 saltadas.") }
$decisiones.Add('Build 0/0 y suite verde con F1a (86-ter) + metricas (86-quater) + firma de decision (87a) activos.')

# ── 1b) A2: regenerar la biblioteca de los 227 con el binario NUEVO ──────────
# Los 227 ganan adn_* + decision_* + semantica toleradas/roscas (el snapshot ya
# conserva el texto de cota, 87a) -> el comparador de decisiones tiene lado de
# referencia real y --similitud imprime coincidencia de criterio. ~17 min medidos.
$refCsv2 = Join-Path $repo 'calibracion-referencias.csv'
$c = Run-App 'a2_referencias' @('--referencias-crear', 'C:\Users\jordinana\Desktop\Camarasa\227_idw')
if ($c -ne 0) {
    $decisiones.Add("A2 (--referencias-crear) FALLO (exit $c): se sigue con la biblioteca previa (backup ya hecho).")
} else {
    $decisiones.Add('A2 HECHO: biblioteca 227 regenerada con firma de decision + semantica (decision_*).')
    Map 'Biblioteca A2 (227 con decision_* y semantica)' $refCsv2 'paso_a2_referencias.log (227 escritos); recordar re-medir el tope 320 (checklist A2)'
}

# ── 1b2) PLAN v2 Fase 2/3/4 (opt-in): dataset de decisiones + KnowledgeBase minada ──
# Inventor ya esta caliente tras A2. Produce *.decisions.json (F2) sobre los 227 y mina la KB
# (F3/F4) — el arranque real del Virtual Drafting Intelligence sobre datos del delineante.
if ($ConDecisiones) {
    if (Test-Path $idw227) {
        $c = Run-App 'v2_decisiones' @('--decisiones', $idw227)
        $decisiones.Add("PLAN v2 dataset (--decisiones 227): exit $c (*.decisions.json junto a cada .idw).")
        $c = Run-App 'v2_minar' @('--minar-decisiones', $idw227)
        $decisiones.Add("PLAN v2 KnowledgeBase (--minar-decisiones): exit $c (patrones en paso_v2_minar.log).")
        Map "KnowledgeBase del delineante (v2 F3/F4)" (Join-Path $logDir 'paso_v2_minar.log') "patrones Selection/View/Importance por Global y Familia con confianza/ocurrencias"
    } else { $decisiones.Add("PLAN v2 dataset: SALTADO (no existe $idw227).") }
} else { $decisiones.Add('PLAN v2 dataset/KB: no solicitado (-ConDecisiones para producirlo, ~15 min).') }

# ── 1c) Calibracion MULTI-PROYECTO por familia (86a-octies): Tolvas/Depositos/Estructuras ──
if ($SaltarCalibracion) { $decisiones.Add('Calibracion multi-proyecto: SALTADA (-SaltarCalibracion).'); $iamsCalibracion = @() }
foreach ($extraIam in $iamsCalibracion) {
    $nombre = [System.IO.Path]::GetFileNameWithoutExtension($extraIam) -replace '[^\w\-]', '_'
    if (-not (Test-Path $extraIam)) {
        Log ("AVISO: no existe '{0}' - se salta (revisar ruta/extension)." -f $extraIam)
        $decisiones.Add("Calibracion ${nombre}: SALTADA (ruta no encontrada).")
        continue
    }
    $c = Run-App ("calibrar_$nombre") @($extraIam, '--auto-calibrar', '--referencia', $refCsv2, '--por-familia', '--evaluaciones', '24')
    $decisiones.Add("Calibracion por familia con ${nombre}: exit $c (mantener-o-mejorar; adopciones en paso_calibrar_$nombre.log).")
    $ultimaCal = (Get-ChildItem (Join-Path $repo 'output') -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
    Map "Calibracion $nombre (evals + adopciones)" $ultimaCal "eval_NN\*.features.csv + paso_calibrar_$nombre.log (que familias ADOPTARON y coste)"
}
if (Test-Path (Join-Path $repo 'calibracion-perfiles.csv')) {
    Copy-Item (Join-Path $repo 'calibracion-perfiles.csv') (Join-Path $logDir 'perfiles_multiproyecto.csv') -Force
}

# ── 2) DOS CORRIDAS CONSECUTIVAS del generador ───────────────────────────────
# Corrida A: F1a + perfiles por familia (--con-calibracion) — la de la decision de banco.
$c = Run-App 'f1a_generate' @($iam, '--generate', '--con-calibracion')
if ($c -ne 0) { $decisiones.Add('CORRIDA A (F1a con calibracion) FALLO (exit '+$c+'): sin decision de banco.'); Apagar 'ABORTADO en corrida A'; exit 1 }
$corrida = (Get-ChildItem (Join-Path $repo 'output') -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
$decisiones.Add("Corrida A (F1a + calibracion): $corrida (poda de redundantes + BOM ordenada + DSO; BASELINE REVERTIDO en 87a-quater tras regresion E01/E03).")
Map "CORRIDA A — F1a con calibracion (la de la decision)" $corrida "Resumen_Corrida.html; .quality.txt (auditoria_plan, redundancia_podadas, estrategia_acotacion, firma_decision); .quality.json/.metrics.csv; .adp-execution.json/.dso-evaluation.json del despiece"
Map "Perfiles tras multi-proyecto" (Join-Path $logDir 'perfiles_multiproyecto.csv') "que familias quedaron con punto propio"

# Corrida B: F1a SIN calibracion — mismo binario, sin perfiles por familia. Separa el efecto
# KNOBS (79a) del efecto PERFILES adoptados (Soporte 170,9): P010 dio 80 con ambos y 94 con
# knobs solos (22-jul) — comparar B contra ambas cierra la atribucion sin bisectar knob a knob.
$cB = Run-App 'f1a_generate_sincal' @($iam, '--generate')
if ($cB -ne 0) {
    $decisiones.Add("CORRIDA B (F1a sin calibracion) FALLO (exit $cB): la atribucion knobs-vs-perfiles queda sin medir.")
    $corridaB = $null
} else {
    $corridaB = (Get-ChildItem (Join-Path $repo 'output') -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
    $decisiones.Add("Corrida B (F1a sin calibracion): $corridaB (aisla knobs de perfiles).")
    Map "CORRIDA B — F1a sin calibracion (atribucion knobs vs perfiles)" $corridaB "comparar su --banco con el de A: si B recupera P010 el culpable es el PERFIL adoptado; si no, son los knobs"
}

# ── 3) Jueces ─────────────────────────────────────────────────────────────────
# SIN --umbral: en --validacion ese flag sustituye el coste máximo 320 de ProfessionalReference
# (pasarle 3 tumbó los 24 planos la noche del 23-07 — falso rojo; el umbral de solapes del
# Layout es fijo, LayoutThresholds.AcceptedReference, y no se toca desde la CLI).
$vVal = Run-App 'f1a_validacion' @('--validacion', $corrida)
$vBan = Run-App 'f1a_banco' @('--banco', $corrida)
$decisiones.Add("Jueces corrida A: --validacion exit $vVal | --banco exit $vBan.")
if ($corridaB) {
    $vBanB = Run-App 'f1a_banco_sincal' @('--banco', $corridaB)
    $decisiones.Add("Juez corrida B (sin calibracion): --banco exit $vBanB (numeros plano a plano en paso_f1a_banco_sincal.log).")
    Run-App 'metricas_b_vs_a' @('--metricas', $corridaB, '--referencia-corrida', $corrida) | Out-Null
    Map "Metricas B vs A (efecto de los perfiles)" $corridaB "run-regressions.csv de B con referencia A: que planos cambian SOLO por la calibracion"
}

# Comparacion contra la referencia vigente (87a: la nocturna 20260723_195041 ADOPTADA por el
# usuario — banco rehecho desde ella; la historica 20260720_113107 queda en Referencias rapidas).
& powershell -NoProfile -File (Join-Path $repo 'tools\Comparar-Corridas.ps1') `
    -Referencia (Join-Path $repo 'output\20260723_195041') -Corrida $corrida 2>&1 |
    Out-File (Join-Path $logDir 'comparar_vs_referencia.log') -Encoding utf8

# ── 3b) BEHAVIOUR QA (87a-septies): coincidencia de DECISIONES con el delineante (3 ejes:
# Document + Drafting + Layout) — la medida de «¿genera como el delineante?», que las metricas
# de layout no dan. Requiere que 227_idw tenga *.decisions.json (producir una vez con
# --decisiones 227_idw, o el flag -ConDecisiones). Aditivo, informativo.
$decJson227 = (Get-ChildItem $idw227 -Recurse -Filter '*.decisions.json' -ErrorAction SilentlyContinue | Measure-Object).Count
if ($decJson227 -gt 0) {
    if ((Run-App 'f1a_decisiones_gen' @('--decisiones', $corrida)) -eq 0) {
        Run-App 'f1a_behaviour' @('--comparar-decisiones', $corrida, $idw227) | Out-Null
        $bh = Select-String -Path (Join-Path $logDir 'paso_f1a_behaviour.log') -Pattern 'Behaviour ' | Select-Object -Last 1
        if ($bh) { $decisiones.Add("Behaviour QA vs delineante: $($bh.Line.Trim())") }
        Map "Behaviour QA (coincidencia de criterio con el delineante)" $corrida "decisiones-coincidencia.csv (Document/Drafting/Layout por plano) + paso_f1a_behaviour.log (Behaviour Score)"
    }
} else {
    $decisiones.Add("Behaviour QA: SALTADO (227_idw sin *.decisions.json; correr --decisiones 227_idw o -ConDecisiones).")
}

# ── 3b) F1e-4: agregacion multinivel de la corrida F1a ───────────────────────
$c = Run-App 'metricas_f1a' @('--metricas', $corrida)
$decisiones.Add("Agregacion --metricas F1a: exit $c (run-quality/purpose-summary.csv en la corrida).")
Map "Agregacion multinivel F1a" $corrida "run-quality-summary.csv (distribuciones y peor plano) + run-purpose-summary.csv (comercial vs montaje)"
Map "Jueces F1a" (Join-Path $logDir 'paso_f1a_banco.log') "veredicto plano a plano del banco; paso_f1a_validacion.log (umbral 3 y coste vs 320); comparar_vs_referencia.log"

# ── 3c) F1e-6: biblioteca VERSIONADA (copia inmutable de la regenerada hoy) ──
$refCsv = Join-Path $repo 'calibracion-referencias.csv'
if (Test-Path $refCsv) {
    $version = Join-Path $repo ("calibracion-referencias_v{0}.csv" -f (Get-Date -Format 'yyyyMMdd'))
    if (-not (Test-Path $version)) { Copy-Item $refCsv $version }
    $decisiones.Add("Biblioteca VERSIONADA: $(Split-Path -Leaf $version) (F1e-6; analisis IQR/MAD y re-medir 320 = pasada siguiente con RobustMetricNormalizer).")
    Map "Biblioteca versionada (227 + adn_* + proposito)" $version "base del analisis IQR/MAD por familia x proposito y de re-medir el umbral 320"
}

# ── 3d) F1e-2 pleno: las 3 estrategias del DSO, corridas comparables ─────────
if (-not $SaltarEstrategias) {
    $porEstrategia = @{}
    foreach ($e in @('A', 'B', 'C')) {
        $c = Run-App ("estrategia_$e") @($iam, '--generate', '--con-calibracion', '--estrategia', $e)
        if ($c -ne 0) { $decisiones.Add("Estrategia ${e}: corrida FALLO (exit $c)."); continue }
        $porEstrategia[$e] = (Get-ChildItem (Join-Path $repo 'output') -Directory |
            Sort-Object Name -Descending | Select-Object -First 1).FullName
        Run-App ("metricas_estrategia_$e") @('--metricas', $porEstrategia[$e], '--referencia-corrida', $corrida) | Out-Null
        Map "Estrategia DSO $e" $porEstrategia[$e] "run-quality-summary.csv + run-regressions.csv (vs corrida F1a) + .dso-evaluation.json (prediccion vs observado)"
    }
    if ($porEstrategia.Count -ge 2) {
        $decisiones.Add("DSO EvaluateAllStrategies: corridas por estrategia -> " +
            (($porEstrategia.GetEnumerator() | ForEach-Object { "$($_.Key)=$(Split-Path -Leaf $_.Value)" }) -join ' | ') +
            ". Error/regret: comparar sus run-quality-summary.csv y .dso-evaluation.json (decision de pesos = humana, D7).")
    }
} else { $decisiones.Add('Estrategias A/B/C: SALTADAS (-SaltarEstrategias).') }

# ── 4) DECISION (regla conservadora, registrada) ─────────────────────────────
if ($vVal -eq 0 -and $vBan -eq 0) {
    $c = Run-App 'banco_crear' @('--banco-crear', $corrida)
    $decisiones.Add("DECISION: ambos jueces en verde -> banco REGENERADO desde la corrida F1a (exit $c). La salida F1a queda como referencia.")
} else {
    $decisiones.Add('DECISION: hay regresion medida (ESPERADA: F1a cambia la salida a proposito). El banco NO se toca; la adopcion (--banco-crear) o el revert de switches (ARQUITECTURA 7.2b) queda como DECISION HUMANA con los numeros de paso_f1a_banco.log.')
}

# ── 5) PROYECTOS DISCREPANTES (90ª, cambio 2): el delta del CONSUMO donde las políticas
# chocan de verdad con el perfil (Depósitos sección=sí 100% E7, Tolvas iso=sí 89%, Estructuras
# nº-vistas). Por proyecto: pasada CON consumo (default 90ª) y pasada --sin-delineante →
# --decisiones (rutas ABSOLUTAS, F27) → Behaviour vs 227 de AMBAS → el DELTA con-vs-sin por
# proyecto queda en las decisiones. Va DESPUÉS de la decisión de banco a propósito: estas
# corridas no tocan $corrida ni el banco (los proyectos no están en banco-pruebas.csv).
foreach ($proyIam in $ProyectosMedicion) {
    if (-not (Test-Path $proyIam)) { $decisiones.Add("[Discrepante] SALTADO (no existe): $proyIam"); continue }
    $proyNombre = [IO.Path]::GetFileNameWithoutExtension($proyIam) -replace '[^\w\-]','_'
    $behFmt = '(sin Behaviour: revisar paso_disc_*.log)'
    foreach ($modo in @('con','sin')) {
        $argsGen = @($proyIam, '--generate', '--con-calibracion')
        if ($modo -eq 'sin') { $argsGen += '--sin-delineante' }
        $c = Run-App ("disc_${proyNombre}_$modo") $argsGen
        if ($c -ne 0) { $decisiones.Add("[Discrepante] ${proyNombre} ($modo): generacion FALLO (exit $c)."); continue }
        $outDisc = (Get-ChildItem (Join-Path $repo 'output') -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
        $c2 = Run-App ("disc_${proyNombre}_${modo}_dec") @('--decisiones', $outDisc)
        if ($c2 -ne 0) { $decisiones.Add("[Discrepante] ${proyNombre} ($modo): --decisiones FALLO (exit $c2)."); continue }
        $c3 = Run-App ("disc_${proyNombre}_${modo}_beh") @('--comparar-decisiones', $outDisc, 'C:\Users\jordinana\Desktop\Camarasa\227_idw')
        $behLine = (Select-String -Path (Join-Path $logDir "paso_disc_${proyNombre}_${modo}_beh.log") -Pattern 'Behaviour' |
            Select-Object -Last 1)
        $behTxt = if ($behLine) { $behLine.Line.Trim() } else { $behFmt }
        $decisiones.Add("[Discrepante] ${proyNombre} ($modo consumo): $behTxt ($outDisc)")
        Map "Discrepante ${proyNombre} ($modo)" $outDisc "Resumen_Corrida.html + decisiones-coincidencia.csv (delta con-vs-sin = efecto REAL del consumo)"
    }
}

Apagar 'COMPLETADO'
