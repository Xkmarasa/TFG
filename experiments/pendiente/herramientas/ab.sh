# Lote de un A/B de la colocación: las 280 piezas de siempre, en modo producto, por familias, con un SyntheticGen dado.
# Uso: bash ab.sh <carpeta con SyntheticGen.exe> <carpeta de salida>   (Inventor abierto y libre; ~35–50 min)
# Copiar antes la compilación a una carpeta aparte (cad/tools/SyntheticGen/bin/Release/net8.0-windows), para que
# recompilar no la cambie a mitad del lote.
BIN="$1"; OUT="$2"
for fn in "eje 50" "brida 50" "casquillo 20" "escuadra 40" "placa 80" "placa-general 40"; do
  set -- $fn
  echo "== $1 $(date +%T)"
  "$BIN/SyntheticGen.exe" --lote $1 1 $2 "$(cygpath -w "$OUT")" --producto 2>&1 | grep -a "Lote \|Unhandled" | tail -3
done
echo FIN
