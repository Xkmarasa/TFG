# Particionar-Dataset.ps1 (F25 fallback, 88ª-duodecies) - particiona los *.decisions.json del
# delineante por EXTENSION del modelo emparejado por nombre en proyectos3d (.ipt=fabricacion /
# .iam=conjunto-montaje). NO compila nada; copia a un staging de particion.
param(
    [string]$Decisiones = 'C:\Users\jordinana\Desktop\Camarasa\227_idw',
    [string]$Modelos    = 'C:\Users\jordinana\Desktop\Camarasa\proyectos3d',
    [string]$Salida     = 'C:\Users\jordinana\Desktop\Camarasa\Dataset\particion'
)
$ipt = @{}; $iam = @{}
Get-ChildItem $Modelos -Recurse -Filter *.ipt | ForEach-Object { $ipt[$_.BaseName.ToLower()] = 1 }
Get-ChildItem $Modelos -Recurse -Filter *.iam | ForEach-Object { $iam[$_.BaseName.ToLower()] = 1 }
$dirs = @{}
foreach ($k in 'fabricacion','conjunto_montaje','sin_modelo') {
    $d = Join-Path $Salida $k; New-Item -ItemType Directory -Force $d | Out-Null; $dirs[$k] = $d }
$n = @{fabricacion=0; conjunto_montaje=0; sin_modelo=0}
Get-ChildItem $Decisiones -Recurse -Filter *.decisions.json | ForEach-Object {
    $base = ($_.Name -replace '\.idw\.decisions\.json$','' -replace '\.decisions\.json$','').ToLower()
    $familia = Split-Path (Split-Path $_.FullName -Parent) -Leaf
    $clase = if ($ipt.ContainsKey($base)) { 'fabricacion' }
             elseif ($iam.ContainsKey($base)) { 'conjunto_montaje' } else { 'sin_modelo' }
    $destDir = Join-Path $dirs[$clase] $familia
    New-Item -ItemType Directory -Force $destDir | Out-Null
    Copy-Item $_.FullName $destDir -Force
    $n[$clase]++
}
"fabricacion (.ipt): $($n['fabricacion'])  conjunto_montaje (.iam): $($n['conjunto_montaje'])  sin_modelo: $($n['sin_modelo'])"
"Particion en $Salida"
