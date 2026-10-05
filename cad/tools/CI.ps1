# ============================================================================
# CI.ps1 - Pipeline de CI LOCAL completo (69a tanda; plan_preubas.md s7-s8).
#
# Ejecuta en orden los niveles automatizables del plan de pruebas:
#   [0] Build de la solucion COMPLETA (0 advertencias / 0 errores; -warnaserror)
#   [1] Suite de dominio (bloques encadenados; criterio = exit code)
#   [F] Flags-Obsoletos.ps1     (comentario de flag vs VALOR del flag)
#   [K] Cotejo de conocimiento  (--cotejar-conocimiento: recetas vs minado)
#   [3] Banco de pruebas        (--banco <corrida>;      mantener-o-mejorar)
#   [V] Validation Framework v2 (--validacion <corrida>; 7 bancos)
#
# Los niveles 3 y V leen una corrida EXISTENTE (no abren Inventor). Sin corrida
# disponible (o con -SoloDominio) se ejecutan solo [0]+[1]+[F]+[K].
#
# Por que [F] y [K] van AQUI y no en la memoria de nadie (94a, PASO 0): los dos
# detectores nacieron en la 93a-octies porque dos fallos costaron una sesion cada
# uno - un comentario de flag caducado que DIRIGIO MAL un plan externo, y una
# legenda permutada que fabrico conocimiento falso plausible. Dejarlos fuera del
# CI los hacia depender de que alguien se acuerde, que es EXACTAMENTE el fallo
# que pretenden evitar. Ninguno de los dos abre Inventor ni necesita corrida.
#
# Uso:
#   .\tools\CI.ps1                       # corrida = la mas reciente COMPLETA de output/
#   .\tools\CI.ps1 -Corrida 20260722_072308
#   .\tools\CI.ps1 -SoloDominio          # build + suite + los dos detectores (rapido)
#   .\tools\CI.ps1 -Corpus D:\otro_corpus   # corpus del cotejo (default: ..\..\227_idw)
#
# Guardias de disciplina (50a): si Inventor esta abierto (posible corrida en
# marcha) el script NO compila y sale con error - nunca pisar DLLs en caliente.
# ============================================================================
[CmdletBinding()]
param(
    [string]$Corrida,
    [string]$Corpus,
    [switch]$SoloDominio
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
Set-Location $repo

function Paso([string]$nombre) { Write-Host ""; Write-Host "=== [CI] $nombre ===" -ForegroundColor Cyan }
function Fallo([string]$msg) { Write-Host "[CI] FALLO: $msg" -ForegroundColor Red; exit 1 }

# -- Guardia: nunca compilar con Inventor abierto (regla de la 50a) ----------
$inventor = Get-Process -Name Inventor -ErrorAction SilentlyContinue
if ($inventor) {
    Fallo "Inventor esta abierto (PID $($inventor.Id -join ', ')) - posible corrida en marcha. Cerrarlo (o esperar a que termine) antes de correr el CI."
}
$desktop = Get-Process -Name Desktop -ErrorAction SilentlyContinue
if ($desktop) {
    Fallo "La app Desktop esta abierta - cerrarla antes de compilar (pisa los DLLs)."
}

# -- [0] Build solucion completa, 0/0 ----------------------------------------
Paso "Nivel 0 - build de la solucion (warnings = error)"
dotnet build InventorDrawingAutomation.sln -c Debug -warnaserror --nologo -v minimal
if ($LASTEXITCODE -ne 0) { Fallo "build con errores o advertencias." }

# -- [1] Suite de dominio -----------------------------------------------------
# SIN --no-build a proposito: `src\Core.Tests` NO forma parte de la .sln, asi que el
# Nivel 0 no lo recompila. Con --no-build el CI ejecutaba el binario de tests de la
# ULTIMA vez que alguien lo compilo a mano y podia dar verde -o faltarle bloques- en
# silencio. Un juez que no ve el codigo de hoy no es un juez.
Paso "Nivel 1 - suite de dominio (bloques encadenados; Core.Tests se compila aqui)"
dotnet run --project src/Core.Tests/Core.Tests.csproj -c Debug
if ($LASTEXITCODE -ne 0) { Fallo "suite de dominio en rojo." }

# -- [F] Detector de documentacion de flag caducada (93a-octies) --------------
Paso "Detector de flags - comentario vs valor (Flags-Obsoletos.ps1)"
& (Join-Path $PSScriptRoot 'Flags-Obsoletos.ps1')
if ($LASTEXITCODE -ne 0) {
    Fallo "hay flag(s) cuyo comentario contradice su valor. La documentacion obsoleta no deja un hueco: DIRIGE MAL el trabajo (arreglar el comentario o el valor, no silenciar el detector)."
}

# -- [K] Cotejo de conocimiento: recetas vs minado estratificado (93a-octies) --
# Dos artefactos miden el MISMO corpus por caminos distintos (campos CON NOMBRE del
# decisions.json vs array POSICIONAL del digest). Si difieren, uno esta mal.
# Exit del verbo: 0 = coinciden · 1 = DISCREPANCIAS (aviso duro, no crash) · 2 = uso
# (falta el corpus o sus ficheros). El 2 no es un fallo del arbol: es que en esta
# maquina no hay corpus que cotejar - se DECLARA en amarillo y no se afirma nada.
Paso "Cotejo de conocimiento - recetas vs minado (--cotejar-conocimiento)"
if (-not $Corpus) { $Corpus = Join-Path $repo '..\..\227_idw' }
dotnet run --project src/App/App.csproj -c Debug --no-build -- --cotejar-conocimiento $Corpus
switch ($LASTEXITCODE) {
    0 { }
    1 { Fallo "recetas y minado estratificado DISCREPAN (ver cotejo-conocimiento.txt): uno de los dos artefactos esta mal y el conocimiento derivado no es de fiar." }
    2 { Write-Host "[CI] Cotejo OMITIDO: sin corpus en '$Corpus' (recetas o digests ausentes). El cotejo no se afirma." -ForegroundColor Yellow }
    default { Fallo "el cotejo de conocimiento fallo con exit $LASTEXITCODE." }
}

if ($SoloDominio) {
    Write-Host ""; Write-Host "[CI] OK (solo dominio: build + suite + flags + cotejo)." -ForegroundColor Green
    exit 0
}

# -- Resolver la corrida: la indicada, o la mas reciente COMPLETA DEL PROYECTO DEL BANCO ----
#
# 31a: antes se cogia "la mas reciente completa" a secas, SIN mirar de que proyecto era. El
# banco esta construido sobre UN proyecto (el canario), asi que bastaba una corrida de Tolva
# por delante para que el nivel 3 escupiera un rojo espectacular y COMPLETAMENTE FALSO:
#     "Veredicto: REGRESION - 0 planos por debajo del banco, 25 ausentes."
#     "Planos nuevos no listados en el banco (27): ..."
# Ni un plano por debajo: son dos proyectos distintos. Y un rojo falso o hace perder el rato
# o -peor- ENSENA A IGNORAR el rojo del banco, que es justo la salvaguarda que no puede
# perder credibilidad (el mismo dano que la documentacion obsoleta: no deja un hueco, DIRIGE
# MAL). Ahora se elige la mas reciente CUYO PROYECTO coincida con el del banco, y si no hay
# ninguna se omiten los niveles 3 y V DECLARANDO por que, como ya hace el cotejo sin corpus.
if (-not $Corrida) {
    # El proyecto del banco: el prefijo comun de los planos que lista banco-pruebas.csv.
    # Una fila es "14142-9077-301-P002.ipt;..." y la carpeta de la corrida es "14142-9077-301".
    $bancoPath = Join-Path $repo 'banco-pruebas.csv'
    $proyectoBanco = $null
    if (Test-Path $bancoPath) {
        $primera = (Get-Content $bancoPath | Select-Object -Skip 1 -First 1)
        if ($primera) {
            $plano = ($primera -split ';')[0]
            $proyectoBanco = [System.IO.Path]::GetFileNameWithoutExtension($plano)
        }
    }

    $completas = Get-ChildItem (Join-Path $repo 'output') -Directory |
        Sort-Object Name -Descending |
        Where-Object { Test-Path (Join-Path $_.FullName 'Resumen_Corrida.csv') }

    # El proyecto de una corrida es la unica carpeta bajo Planos (mismo criterio que
    # ScopeOfRun en Program.cs). Se acepta si el plano del banco cuelga de ella.
    # OJO: $proyectoBanco sale del nombre del PLANO ("14142-9077-301-E01"), no del proyecto
    # ("14142-9077-301"). Por eso se compara con StartsWith contra la carpeta de la corrida, y
    # el nombre que se MUESTRA es el de la carpeta que casa - no el del plano, que confundiria.
    $carpetaProyecto = $null
    $completa = $completas | Where-Object {
        $planos = Join-Path $_.FullName 'Planos'
        if (-not (Test-Path $planos)) { return $false }
        if (-not $proyectoBanco) { return $true }   # sin banco legible, no se filtra
        $subs = @(Get-ChildItem $planos -Directory)
        if ($subs.Count -ne 1) { return $false }
        if ($proyectoBanco.StartsWith($subs[0].Name)) { $script:carpetaProyecto = $subs[0].Name; return $true }
        return $false
    } | Select-Object -First 1

    if (-not $completa) {
        if ($completas -and $proyectoBanco) {
            Write-Host "[CI] OMITIDOS niveles 3 y V: no hay corrida completa del proyecto del banco ('$proyectoBanco'). La mas reciente es de otro proyecto - el banco no aplica." -ForegroundColor Yellow
        } else {
            Write-Host "[CI] Sin corrida completa en output/ - niveles 3 y V omitidos (equivale a -SoloDominio)." -ForegroundColor Yellow
        }
        Write-Host "[CI] OK (build + suite + flags + cotejo)." -ForegroundColor Green
        exit 0
    }
    $Corrida = $completa.Name
    $etiqueta = if ($carpetaProyecto) { $carpetaProyecto } else { '(sin filtrar)' }
    Write-Host "[CI] Corrida mas reciente completa del proyecto del banco ('$etiqueta'): $Corrida"
}

# -- [3] Banco de pruebas -----------------------------------------------------
Paso "Nivel 3 - banco de pruebas (--banco $Corrida)"
dotnet run --project src/App/App.csproj -c Debug --no-build -- --banco $Corrida
if ($LASTEXITCODE -ne 0) { Fallo "el banco detecta regresion (o error de uso)." }

# -- [V] Validation Framework v2 ---------------------------------------------
Paso "Validation Framework v2 (--validacion $Corrida)"
dotnet run --project src/App/App.csproj -c Debug --no-build -- --validacion $Corrida
if ($LASTEXITCODE -ne 0) { Fallo "algun banco del framework en rojo." }

Write-Host ""
Write-Host "[CI] TODO OK - build 0/0, suite verde, flags coherentes, cotejo sin discrepancias, banco verde, framework verde (corrida $Corrida)." -ForegroundColor Green
exit 0
