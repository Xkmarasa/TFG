# Regenera la MEMORIA del TFG: capitulos/*.md -> .docx (docx-js) y actualiza el índice con Word.
# Uso: powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_memoria.ps1
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$docx = Join-Path (Split-Path -Parent $here) "Memoria_TFG.docx"

Push-Location $here
try { node generar_memoria.js } finally { Pop-Location }
if ($LASTEXITCODE -ne 0) { throw "Fallo al generar el .docx" }

# El indice (TOC) es un campo: docx-js lo deja vacío y Word lo rellena al actualizarlo.
try {
    $word = New-Object -ComObject Word.Application
    $word.Visible = $false
    $doc = $word.Documents.Open($docx)
    foreach ($toc in $doc.TablesOfContents) { $toc.Update() }
    $doc.Save()
    $doc.Close()
    $word.Quit()
    Write-Host "Indice actualizado con Word."
} catch {
    Write-Warning "No se pudo actualizar el indice con Word ($($_.Exception.Message)). Actualizalo a mano: clic derecho sobre el indice -> Actualizar campo."
}
