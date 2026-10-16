# Medida (E-093): posicion y directriz de cada simbolo de rugosidad de los planos de una carpeta, leidas con la API de
# Inventor, para cruzarlas con su texto en el PDF (medir_simbolos.py). Escribe un CSV: plano;x;y;nodos;texto
# Uso (Inventor abierto y libre): powershell -ExecutionPolicy Bypass -File posiciones_simbolos.ps1 -Carpeta <carpeta> -Salida <csv>
param([Parameter(Mandatory)][string]$Carpeta, [Parameter(Mandatory)][string]$Salida)
$app = [Runtime.InteropServices.Marshal]::GetActiveObject("Inventor.Application")
$app.SilentOperation = $true
$filas = New-Object System.Collections.Generic.List[string]
$filas.Add("plano;x;y;nodos;texto")
try {
    foreach ($f in Get-ChildItem $Carpeta -Recurse -Filter *.idw | Where-Object { $_.FullName -notmatch "OldVersions" }) {
        $doc = $null
        try {
            $doc = $app.Documents.Open($f.FullName, $false)
            foreach ($s in $doc.ActiveSheet.SurfaceTextureSymbols) {
                $nodos = @()
                try { foreach ($n in $s.Leader.AllNodes) { $nodos += ("{0:F3},{1:F3}" -f $n.Position.X, $n.Position.Y) } } catch { }
                $t = ""; try { $t = $s.MaximumRoughness } catch { }
                $filas.Add(("{0};{1:F3};{2:F3};{3};{4}" -f $f.BaseName, $s.Position.X, $s.Position.Y, ($nodos -join " "), $t))
            }
        }
        catch { Write-Output "fallo $($f.Name): $($_.Exception.Message)" }
        finally { if ($doc) { $doc.Close($true) } }
    }
}
finally { $app.SilentOperation = $false }
[IO.File]::WriteAllLines($Salida, $filas, (New-Object Text.UTF8Encoding($false)))
Write-Output "$($filas.Count - 1) simbolos en $Salida"
