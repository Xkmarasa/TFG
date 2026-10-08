"""E-054: reconocimiento de elementos con piezas aleatorias (elementos cruzados entre familias) en el entrenamiento.

Uso:  python scripts/ml/reconocimiento_aleatorias.py <caras_familias.jsonl> <caras_aleatorias.jsonl> [<caras_reales.jsonl>…]
Salida: experiments/ml_v9/aleatorias.{md,json}
"""
import json
import os
import sys
from collections import Counter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
import pandas as pd  # noqa: E402

from drawing_ai.ml.reconocimiento import CLASES, cargar, predecir, validacion_con_aleatorias, validacion_por_familias  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "ml_v9")


def main():
    fam = cargar([sys.argv[1]]); fam = fam[fam["etiqueta"].isin(CLASES)]
    ale = cargar([sys.argv[2]]); ale = ale[ale["etiqueta"].isin(CLASES)]
    base = validacion_por_familias(fam)
    con = validacion_con_aleatorias(fam, ale)
    res = {"caras_aleatorias": len(ale), "piezas_aleatorias": ale["pieza"].nunique(), "clases_aleatorias": dict(Counter(ale["etiqueta"])),
           "por_familia": {f: {"solo_familias": base[f]["modelo"], **con[f]} for f in con}}
    md = ["# Reconocimiento de elementos con piezas aleatorias (V9, E-054)", "",
          f"Generado por `scripts/ml/reconocimiento_aleatorias.py`. {len(ale)} caras de {ale['pieza'].nunique()} piezas aleatorias "
          "(modelo de una familia más 1–3 elementos de otras). Clases: " +
          ", ".join(f"{c} {k}" for c, k in Counter(ale["etiqueta"]).most_common()) + ".", "",
          "En la familia de prueba: F1 macro sobre las clases que la familia tiene de verdad / F1 macro contando también las "
          "clases ajenas predichas. Ni la familia ni las piezas aleatorias construidas sobre su modelo están en el "
          "entrenamiento (salvo en la última columna, que muestra el efecto de esa fuga).", "",
          "| Familia de prueba | Heurística | Cuatro familias | Solo aleatorias de otras bases | Cuatro familias + aleatorias de otras bases | Con aleatorias de la misma base (fuga) |",
          "|---|---|---|---|---|---|"]
    def c(m):
        return f"{m['f1_macro_clases_reales']:.2f} / {m['f1_macro']:.2f}"
    for f, v in con.items():
        md.append(f"| {f} | {c(v['heuristica'])} | {c(base[f]['modelo'])} | {c(v['solo_aleatorias'])} | "
                  f"{c(v['familias_y_aleatorias'])} | {c(v['con_aleatorias_de_la_misma_base'])} |")
    md += ["", "Por clase, cuatro familias + aleatorias de otras bases (F1):", "", "| Familia de prueba | " + " | ".join(CLASES) + " |",
           "|---|" + "---|" * len(CLASES)]
    for f, v in con.items():
        pc = v["familias_y_aleatorias"]["por_clase"]
        md.append(f"| {f} | " + " | ".join(f"{pc[c]['f1-score']:.2f}" if c in pc else "—" for c in CLASES) + " |")
    reales = sys.argv[3:]
    if reales:
        dr = cargar(reales)
        pred = predecir(pd.concat([fam, ale]), dr)
        res["reales"] = {p: {"caras": int(len(g)), "predicciones": dict(Counter(g["prediccion"])),
                             "confianza_media": round(float(g["confianza"].mean()), 3),
                             "caras_dudosas": int((g["confianza"] < 0.6).sum())} for p, g in pred.groupby("pieza")}
        md += ["", "## Piezas reales (modelo con familias y aleatorias)", "",
               "| Pieza | Caras | Predicciones | Confianza media | Caras dudosas |", "|---|---|---|---|---|"]
        for p, v in sorted(res["reales"].items()):
            pr = ", ".join(f"{c} {k}" for c, k in sorted(v["predicciones"].items(), key=lambda x: -x[1]))
            md.append(f"| {p} | {v['caras']} | {pr} | {v['confianza_media']:.2f} | {v['caras_dudosas']} |")
    os.makedirs(OUT, exist_ok=True)
    json.dump(res, open(os.path.join(OUT, "aleatorias.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(os.path.join(OUT, "aleatorias.md"), "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
