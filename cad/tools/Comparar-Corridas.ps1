# Comparador de corridas (mejora 36a tanda).
#
# Automatiza el criterio de validacion del refactor: dos corridas son equivalentes si sus
# *.quality.txt coinciden 1:1 (mismos planos, mismo Score, mismos Errores/Warnings) y, si ambas
# tienen corrida.log (36a+), las lineas CLAVE del log (vallas, banda, detalles, contornos,
# radiales) son identicas en contenido y orden.
#
# Uso:
#   .\tools\Comparar-Corridas.ps1 -Referencia 20260710_135317 -Corrida 20260713_101500
#   .\tools\Comparar-Corridas.ps1 -Referencia <carpeta> -Corrida <carpeta> -Detalle
#
# Las carpetas pueden ser nombres bajo output\ o rutas completas. -Detalle compara ademas el
# TEXTO completo de cada quality.txt (no solo score y contadores).
# Codigo de salida: 0 = identicas, 1 = difieren, 2 = error de uso.
#
# (Script deliberadamente sin acentos: PowerShell 5.1 lee UTF-8 sin BOM como ANSI.)

param(
    [Parameter(Mandatory = $true)][string]$Referencia,
    [Parameter(Mandatory = $true)][string]$Corrida,
    [switch]$Detalle
)

$ErrorActionPreference = 'Stop'

$repoRoot  = Split-Path -Parent $PSScriptRoot
$outputDir = Join-Path $repoRoot 'output'

function Resolve-RunFolder([string]$value) {
    if (Test-Path $value -PathType Container) { return (Resolve-Path $value).Path }
    $candidate = Join-Path $outputDir $value
    if (Test-Path $candidate -PathType Container) { return (Resolve-Path $candidate).Path }
    return $null
}

$refFolder = Resolve-RunFolder $Referencia
$runFolder = Resolve-RunFolder $Corrida
if ($null -eq $refFolder) { Write-Host "No existe la carpeta de referencia: $Referencia"; exit 2 }
if ($null -eq $runFolder) { Write-Host "No existe la carpeta de corrida: $Corrida"; exit 2 }

Write-Host "Referencia: $refFolder"
Write-Host "Corrida:    $runFolder"
Write-Host ""

# ── 1. Mapa relpath → datos de cada quality.txt ─────────────────────────────
function Get-QualityMap([string]$folder) {
    $map = @{}
    Get-ChildItem -Path $folder -Recurse -Filter '*.quality.txt' | ForEach-Object {
        $rel  = $_.FullName.Substring($folder.Length).TrimStart('\', '/')
        $text = Get-Content -Raw -Path $_.FullName
        $score = $null; $errores = $null; $warnings = $null
        if ($text -match '(?m)^Score: (\d+)')    { $score    = [int]$Matches[1] }
        if ($text -match '(?m)^Errores: (\d+)')  { $errores  = [int]$Matches[1] }
        if ($text -match '(?m)^Warnings: (\d+)') { $warnings = [int]$Matches[1] }
        $map[$rel] = @{ Score = $score; Errores = $errores; Warnings = $warnings; Text = $text }
    }
    return $map
}

$refMap = Get-QualityMap $refFolder
$runMap = Get-QualityMap $runFolder

$differences = New-Object System.Collections.Generic.List[string]

foreach ($rel in ($refMap.Keys | Sort-Object)) {
    if (-not $runMap.ContainsKey($rel)) { $differences.Add("FALTA en la corrida: $rel") }
}
foreach ($rel in ($runMap.Keys | Sort-Object)) {
    if (-not $refMap.ContainsKey($rel)) { $differences.Add("SOBRA en la corrida (no estaba en la referencia): $rel") }
}

$common = @($refMap.Keys | Where-Object { $runMap.ContainsKey($_) } | Sort-Object)
foreach ($rel in $common) {
    $a = $refMap[$rel]; $b = $runMap[$rel]
    if ($a.Score -ne $b.Score) {
        $differences.Add(("SCORE distinto en {0}: {1} -> {2}" -f $rel, $a.Score, $b.Score))
    }
    elseif ($a.Errores -ne $b.Errores -or $a.Warnings -ne $b.Warnings) {
        $differences.Add(("INCIDENCIAS distintas en {0}: errores {1}->{2}, warnings {3}->{4}" -f `
            $rel, $a.Errores, $b.Errores, $a.Warnings, $b.Warnings))
    }
    elseif ($Detalle -and ($a.Text -replace "`r", '') -ne ($b.Text -replace "`r", '')) {
        $differences.Add("TEXTO del informe distinto en ${rel} (mismo score y contadores).")
    }
}

Write-Host ("Quality reports: {0} en referencia, {1} en corrida, {2} comunes." -f `
    $refMap.Count, $runMap.Count, $common.Count)

# ── 2. Lineas clave de corrida.log (si ambas corridas lo tienen, 36a+) ──────
$keyPatterns = 'Valla del detalle|Vista de detalle |cota\(s\) de contorno|radial\(es\) anadida|radial\(es\) añadida|Banda de informaci|migradas'
$refLog = Join-Path $refFolder 'corrida.log'
$runLog = Join-Path $runFolder 'corrida.log'

if ((Test-Path $refLog) -and (Test-Path $runLog)) {
    function Get-KeyLines([string]$path) {
        Get-Content -Path $path |
            Where-Object { $_ -match $keyPatterns } |
            ForEach-Object { $_ -replace '^\[[^\]]+\] \[\w+\] ', '' }
    }

    $refLines = @(Get-KeyLines $refLog)
    $runLines = @(Get-KeyLines $runLog)
    Write-Host ("Lineas clave de log: {0} en referencia, {1} en corrida." -f $refLines.Count, $runLines.Count)

    if ($refLines.Count -ne $runLines.Count) {
        $differences.Add(("LOG: numero de lineas clave distinto ({0} -> {1})." -f $refLines.Count, $runLines.Count))
    }
    $max = [Math]::Min($refLines.Count, $runLines.Count)
    for ($i = 0; $i -lt $max; $i++) {
        if ($refLines[$i] -ne $runLines[$i]) {
            $differences.Add(("LOG linea {0}:`n  ref: {1}`n  run: {2}" -f ($i + 1), $refLines[$i], $runLines[$i]))
            break  # la primera divergencia basta; a partir de ahi todo puede estar desplazado
        }
    }
}
else {
    Write-Host "corrida.log no disponible en ambas carpetas: se comparan solo los quality reports."
}

# ── 3. Veredicto ────────────────────────────────────────────────────────────
Write-Host ""
if ($differences.Count -eq 0) {
    Write-Host "VEREDICTO: IDENTICAS (criterio de validacion cumplido)." -ForegroundColor Green
    exit 0
}

Write-Host ("VEREDICTO: DIFIEREN ({0} diferencia(s)):" -f $differences.Count) -ForegroundColor Red
foreach ($d in $differences) { Write-Host " - $d" }
Write-Host ""
Write-Host "Como bisecar: score/valla/banda/detalle/contorno/radial -> planner de Core (34a);"
Write-Host "orden o ausencia de pasos del pipeline -> PartDimensionPipeline (35a)."
exit 1
