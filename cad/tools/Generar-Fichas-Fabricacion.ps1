# Generar-Fichas-Fabricacion.ps1 (F26, 88ª-duodecies) - ID FAB-NNNNNN + ficha de metadatos por
# plano del corpus de fabricacion. Sin build; lee los *.decisions.json.
param([string]$Corpus = 'C:\Users\jordinana\Desktop\Camarasa\Dataset\particion\fabricacion',
      [string]$Salida = 'C:\Users\jordinana\Desktop\Camarasa\Dataset\fichas-fabricacion.csv')
$i = 0
$rows = Get-ChildItem $Corpus -Recurse -Filter *.decisions.json | Sort-Object FullName | ForEach-Object {
    $i++
    $j = Get-Content $_.FullName -Raw | ConvertFrom-Json
    $dims = @($j.Decisions).Count
    $tol  = @($j.Decisions | Where-Object { $_.SemanticCategory -eq 'Inspection' }).Count
    $vistas = if ($j.Document) { $j.Document.ViewCount } else { '' }
    $iso    = if ($j.Document) { $j.Document.HasIsometric } else { '' }
    [PSCustomObject]@{
        ID       = 'FAB-{0:D6}' -f $i
        Plano    = ($_.Name -replace '\.idw\.decisions\.json$','' -replace '\.decisions\.json$','')
        Familia  = Split-Path (Split-Path $_.FullName -Parent) -Leaf
        Cotas    = $dims
        Toleradas= $tol
        Vistas   = $vistas
        Iso      = $iso
        Fichero  = $_.FullName
    }
}
$rows | Export-Csv $Salida -NoTypeInformation -Encoding UTF8
"$i ficha(s) -> $Salida"
