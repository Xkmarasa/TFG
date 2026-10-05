# Verificar-Samples.ps1 (Plan Afinacion F1.2) - inventario rapido de .idw SIN abrir Inventor
param([string]$Root = "C:\Users\Public\Documents\Autodesk\Inventor 2027\Samples")
Get-ChildItem $Root -Recurse -Filter "*.idw" | ForEach-Object {
    $hasDims = Select-String -Path $_.FullName -Pattern "Dimension" -Quiet
    [PSCustomObject]@{
        Plano = $_.FullName.Replace($Root, "")
        TieneCotas = if ($hasDims) { "PROBABLE" } else { "NO (vista de diseno)" }
        Recomendacion = if ($hasDims) { "Usar como referencia" } else { "Acotar manualmente" }
    }
} | Format-Table -AutoSize
