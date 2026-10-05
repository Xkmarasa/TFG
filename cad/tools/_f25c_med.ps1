Set-Location 'C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer'
$dll='src\App\bin\Debug\net8.0-windows\App.dll'; $log='logs\f25c_medicion.log'
$c='C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260728_114346'
"[MED] decisiones (ruta ABSOLUTA)" | Out-File $log -Encoding utf8
& dotnet $dll --decisiones $c 2>&1 | Out-File $log -Append -Encoding utf8
& dotnet $dll --comparar-decisiones $c 'C:\Users\jordinana\Desktop\Camarasa\227_idw' 2>&1 | Out-File $log -Append -Encoding utf8
New-Item -ItemType File -Force 'logs\f25c_medicion.FIN' | Out-Null
