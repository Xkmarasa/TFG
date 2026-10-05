Set-Location 'C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer'
$dll='src\App\bin\Debug\net8.0-windows\App.dll'
"[A2C] generate --con-delineante" | Out-File $env:A2CLOG -Append
& dotnet $dll 'C:\Users\jordinana\Desktop\Camarasa\proyectos3d\14142-9077-301\14142-9077-301.iam' --generate --con-calibracion --con-delineante *>> $env:A2CLOG
"[A2C] generate exit $LASTEXITCODE" | Out-File $env:A2CLOG -Append
$c=(Get-ChildItem output -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
"[A2C] corrida $c" | Out-File $env:A2CLOG -Append
& dotnet $dll --decisiones $c *>> $env:A2CLOG
& dotnet $dll --comparar-decisiones $c 'C:\Users\jordinana\Desktop\Camarasa\227_idw' *>> $env:A2CLOG
"[A2C] FIN comparacion exit $LASTEXITCODE" | Out-File $env:A2CLOG -Append
