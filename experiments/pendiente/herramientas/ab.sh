# Lote de un A/B de la colocación: las 280 piezas de siempre, en modo producto, por familias, con un SyntheticGen dado.
# Uso: bash ab.sh <carpeta con SyntheticGen.exe> <carpeta de salida>   (Inventor abierto y libre; ~35–50 min)
# Desde PowerShell, con el bash de Git: & "C:\Program Files\Git\bin\bash.exe" ab.sh … (el «bash» de PowerShell es el de WSL).
# Copiar antes la compilación a una carpeta aparte (cad/tools/SyntheticGen/bin/Release/net8.0-windows), para que
# recompilar no la cambie a mitad del lote.
BIN="$1"; OUT="$2"
win() { if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else echo "$1"; fi; }   # sin cygpath (WSL), la ruta tal cual
for fn in "eje 50" "brida 50" "casquillo 20" "escuadra 40" "placa 80" "placa-general 40"; do
  set -- $fn
  echo "== $1 $(date +%T)"
  "$BIN/SyntheticGen.exe" --lote $1 1 $2 "$(win "$OUT")" --producto 2>&1 | grep -a "Lote \|Unhandled" | tail -3
done
echo FIN
