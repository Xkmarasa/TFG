"""E-055: reconocimiento de elementos entrenando con piezas genéricas (geometría de partida al azar, sin familias).

Uso:  python scripts/ml/reconocimiento_genericas.py <caras_familias.jsonl> <caras_genericas.jsonl> [--aleatorias <caras_aleatorias.jsonl>] [<caras_reales.jsonl>…]
Salida: experiments/ml_v9/genericas.{md,json}
"""
import json
import os
import sys
from collections import Counter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
import pandas as pd  # noqa: E402

from drawing_ai.ml.reconocimiento import (CLASES, cargar, predecir, validacion_con_genericas,  # noqa: E402
                                          validacion_por_familias, validacion_por_piezas)

OUT = os.path.join(RAIZ, "experiments", "ml_v9")


def main():
    args = sys.argv[1:]
    nombre = "genericas"
    if "--salida" in args:
        i = args.index("--salida"); nombre = args[i + 1]; del args[i:i + 2]
    ale_ruta = None
    if "--aleatorias" in args:
        i = args.index("--aleatorias"); ale_ruta = args[i + 1]; del args[i:i + 2]
    fam = cargar([args[0]]); fam = fam[fam["etiqueta"].isin(CLASES)]
    gen = cargar(args[1].split("+")); gen = gen[gen["etiqueta"].isin(CLASES)]     # varios archivos unidos con «+»
    ale = None
    if ale_ruta:
        ale = cargar([ale_ruta]); ale = ale[ale["etiqueta"].isin(CLASES)]
    reales = args[2:]

    base = validacion_por_familias(fam)
    con = validacion_con_genericas(fam, gen, ale)
    propia = validacion_por_piezas(gen)
    res = {"caras_genericas": len(gen), "piezas_genericas": gen["pieza"].nunique(),
           "clases_genericas": dict(Counter(gen["etiqueta"])),
           "genericas_por_piezas": {k: propia[k] for k in ("modelo", "heuristica", "mayoritaria")},
           "por_familia": {f: {"solo_familias": base[f]["modelo"], **con[f]} for f in con}}
    tres = ale is not None
    md = ["# Reconocimiento de elementos con piezas genéricas (V9, E-055)", "",
          f"Generado por `scripts/ml/reconocimiento_genericas.py`. {len(gen)} caras de {gen['pieza'].nunique()} piezas genéricas "
          "(prisma, perfil en L, U o T, o cuerpo de revolución con medidas al azar, más elementos de mecanizado al azar). Clases: "
          + ", ".join(f"{c} {k}" for c, k in Counter(gen["etiqueta"]).most_common()) + ".", "",
          f"Validación cruzada por piezas dentro de las genéricas: F1 macro {propia['modelo']['f1_macro']:.2f} "
          f"(heurística {propia['heuristica']['f1_macro']:.2f}, clase mayoritaria {propia['mayoritaria']['f1_macro']:.2f}).", "",
          "En la familia de prueba, que nunca está en el entrenamiento: F1 macro sobre las clases que la familia tiene "
          "de verdad / F1 macro contando también las clases ajenas predichas (exactitud).", "",
          "| Familia de prueba | Heurística | Cuatro familias | Solo genéricas | Genéricas + cuatro familias |"
          + (" Genéricas + cuatro familias + aleatorias de otras bases |" if tres else ""),
          "|---|---|---|---|---|" + ("---|" if tres else "")]

    def c(m):
        return f"{m['f1_macro_clases_reales']:.2f} / {m['f1_macro']:.2f} ({m['exactitud']:.2f})"
    for f, v in con.items():
        md.append(f"| {f} | {c(v['heuristica'])} | {c(base[f]['modelo'])} | {c(v['solo_genericas'])} | {c(v['genericas_y_familias'])} |"
                  + (f" {c(v['genericas_familias_y_aleatorias'])} |" if tres else ""))
    clave = "genericas_familias_y_aleatorias" if tres else "genericas_y_familias"
    md += ["", f"Por clase, {'genéricas + cuatro familias + aleatorias' if tres else 'genéricas + cuatro familias'} (F1):", "",
           "| Familia de prueba | " + " | ".join(CLASES) + " |", "|---|" + "---|" * len(CLASES)]
    for f, v in con.items():
        pc = v[clave]["por_clase"]
        md.append(f"| {f} | " + " | ".join(f"{pc[k]['f1-score']:.2f}" if k in pc else "—" for k in CLASES) + " |")
    md += ["", "Por clase, solo genéricas (F1):", "", "| Familia de prueba | " + " | ".join(CLASES) + " |", "|---|" + "---|" * len(CLASES)]
    for f, v in con.items():
        pc = v["solo_genericas"]["por_clase"]
        md.append(f"| {f} | " + " | ".join(f"{pc[k]['f1-score']:.2f}" if k in pc else "—" for k in CLASES) + " |")

    if reales:
        dr = cargar(reales)
        entreno = pd.concat([fam, gen] + ([ale] if tres else []))
        pred = predecir(entreno, dr)
        res["reales"] = {p: {"caras": int(len(g)), "predicciones": dict(Counter(g["prediccion"])),
                             "confianza_media": round(float(g["confianza"].mean()), 3),
                             "caras_dudosas": int((g["confianza"] < 0.6).sum())} for p, g in pred.groupby("pieza")}
        md += ["", "## Piezas reales (modelo con familias, genéricas" + (" y aleatorias)" if tres else ")"), "",
               "| Pieza | Caras | Predicciones | Confianza media | Caras dudosas |", "|---|---|---|---|---|"]
        for p, v in sorted(res["reales"].items()):
            pr = ", ".join(f"{k} {n}" for k, n in sorted(v["predicciones"].items(), key=lambda x: -x[1]))
            md.append(f"| {p} | {v['caras']} | {pr} | {v['confianza_media']:.2f} | {v['caras_dudosas']} |")
    os.makedirs(OUT, exist_ok=True)
    json.dump(res, open(os.path.join(OUT, f"{nombre}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(os.path.join(OUT, f"{nombre}.md"), "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
