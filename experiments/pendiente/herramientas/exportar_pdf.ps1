# Exporta a PDF (con el traductor de Inventor, como Batch) los planos .idw dados, para medir su verdad en el PDF cuando la
# carpeta no los trae (p. ej., output/v8/limpios). No cambia los .idw: los abre sin ventana y los cierra sin guardar.
# Uso (Inventor abierto y libre): powershell -ExecutionPolicy Bypass -File exportar_pdf.ps1 -Salida <carpeta> <plano.idw> [...]
param([Parameter(Mandatory)][string]$Salida, [Parameter(ValueFromRemainingArguments)][string[]]$Planos)
$app = [Runtime.InteropServices.Marshal]::GetActiveObject("Inventor.Application")
$app.SilentOperation = $true
New-Item -ItemType Directory -Force $Salida | Out-Null
$pdf = $app.ApplicationAddIns.ItemById("{0AC6FD96-2F4D-42CE-8BE0-8AEA580399E4}")
try {
    foreach ($p in $Planos) {
        $doc = $null
        try {
            $doc = $app.Documents.Open((Resolve-Path $p).Path, $false)
            $ctx = $app.TransientObjects.CreateTranslationContext(); $ctx.Type = 13059   # kFileBrowseIOMechanism
            $opts = $app.TransientObjects.CreateNameValueMap()
            $medio = $app.TransientObjects.CreateDataMedium()
            $medio.FileName = Join-Path (Resolve-Path $Salida).Path ([IO.Path]::GetFileNameWithoutExtension($p) + ".pdf")
            $pdf.SaveCopyAs($doc, $ctx, $opts, $medio)
            Write-Host "PDF: $($medio.FileName)"
        }
        catch { Write-Warning "$p : $($_.Exception.Message)" }
        finally { if ($doc) { $doc.Close($true) } }
    }
}
finally { $app.SilentOperation = $false }
