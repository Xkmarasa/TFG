"""Compara dos lecturas de las mismas piezas (salidas de SyntheticGen --leer-*), p. ej. antes y después de cambiar un
lector: piezas con otros parámetros y piezas con otros elementos sin reconocer (E-111).

Uso:  python scripts/lectura/comparar_lecturas.py <antes.json> <después.json>
"""
import json
import ntpath
import sys


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    antes = {p["archivo"]: p for p in json.load(open(sys.argv[1], encoding="utf-8"))}
    despues = {p["archivo"]: p for p in json.load(open(sys.argv[2], encoding="utf-8"))}
    comunes = sorted(set(antes) & set(despues))
    params = [a for a in comunes if antes[a].get("parametros") != despues[a].get("parametros")]
    norec = [a for a in comunes if antes[a].get("no_reconocido") != despues[a].get("no_reconocido")]
    print(f"piezas: {len(comunes)} (solo antes {len(set(antes) - set(despues))}, solo después {len(set(despues) - set(antes))})")
    print(f"con otros parámetros: {len(params)}")
    for a in params:
        print("  ", ntpath.basename(a))
    print(f"con otros elementos sin reconocer: {len(norec)}")
    for a in norec:
        print("  ", ntpath.basename(a), "| antes:", antes[a].get("no_reconocido"), "| después:", despues[a].get("no_reconocido"))


if __name__ == "__main__":
    main()
