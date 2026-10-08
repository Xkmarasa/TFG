"""Resumen del tiempo ahorrado y de las correcciones (V1). Protocolo: docs/PROTOCOLO_MEDIDA_TIEMPO.md.

Uso:  python scripts/validacion/tiempos.py [<carpeta o csv>…]      (por defecto, benchmark/tiempos/registros)
Salida: benchmark/results/tiempos.md
"""
import glob
import json
import os
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.validation.tiempos import MIN_MEDIDAS, TIPOS, leer, resumen  # noqa: E402

SALIDA = os.path.join(RAIZ, "benchmark", "results", "tiempos.md")


def archivos(rutas):
    for r in rutas:
        if os.path.isdir(r):
            yield from sorted(glob.glob(os.path.join(r, "*.csv")))
        else:
            yield r


def segundos_maquina(piezas):
    """Tiempo del generador (pieza.json) de las piezas sintéticas medidas, si están en el dataset."""
    out = []
    for p in piezas:
        for f in glob.glob(os.path.join(RAIZ, "dataset", "synthetic", "*", p, "pieza.json")):
            s = json.load(open(f, encoding="utf-8")).get("segundos")
            if s:
                out.append(float(s))
    return out


def pct(v):
    return "—" if v is None else f"{100 * v:.0f} %"


def main():
    rutas = sys.argv[1:] or [os.path.join(RAIZ, "benchmark", "tiempos", "registros")]
    medidas, errores = leer(list(archivos(rutas)))
    md = ["# Tiempo ahorrado y correcciones (V1)", "",
          "Generado por `scripts/validacion/tiempos.py` según `docs/PROTOCOLO_MEDIDA_TIEMPO.md`.", ""]
    if errores:
        md += ["**Filas con errores (no se cuentan):**", ""] + [f"- {e}" for e in errores] + [""]
    if not medidas:
        md += ["Todavía no hay registros. [PENDIENTE: medidas del autor y de los evaluadores (A7) o del piloto.]"]
    else:
        r = resumen(medidas)
        md += [f"Medidas: {len(medidas)}. El ahorro solo se calcula con al menos {MIN_MEDIDAS} medidas en cada modo.", "",
               "| Grupo | Manual (n, mediana min) | Revisión (n, mediana min) | Ahorro | IC 95 % | Aceptados sin cambios |",
               "|---|---|---|---|---|---|"]
        for g, x in r.items():
            ic = f"{pct(x['ahorro_ic95'][0])} – {pct(x['ahorro_ic95'][1])}" if x["ahorro_ic95"] else "—"
            mm = f"{x['manual_n']}, {x['manual_mediana']:.1f}" if x["manual_n"] else "0"
            rm = f"{x['revision_n']}, {x['revision_mediana']:.1f}" if x["revision_n"] else "0"
            ac = f"{x['aceptados']} de {x['revision_n']}" if x["revision_n"] else "—"
            md.append(f"| {g} | {mm} | {rm} | {pct(x['ahorro'])} | {ic} | {ac} |")
        md += ["", "**Correcciones por plano revisado:**", "", "| Grupo | " + " | ".join(TIPOS) + " |",
               "|---|" + "---|" * len(TIPOS)]
        for g, x in r.items():
            if x["revision_n"]:
                md.append(f"| {g} | " + " | ".join(f"{x['correcciones_por_plano'][t]:.2f}" for t in TIPOS) + " |")
        seg = segundos_maquina({m.pieza for m in medidas})
        if seg:
            md += ["", f"Tiempo del generador en esas piezas: {sum(seg) / len(seg):.1f} s de media ({len(seg)} piezas)."]
    os.makedirs(os.path.dirname(SALIDA), exist_ok=True)
    open(SALIDA, "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print(f"{len(medidas)} medidas, {len(errores)} filas con errores → {SALIDA}")


if __name__ == "__main__":
    main()
