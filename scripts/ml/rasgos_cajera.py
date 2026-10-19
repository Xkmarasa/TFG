"""E-106 y E-107: rasgos nuevos de cara para separar la cajera de las placas del chavetero (V9).

E-104 vio que, con las chapas en el entrenamiento, las caras de las cajeras de las placas sintéticas se predicen como
«chavetero». Se prueban dos rasgos que trae la extracción de caras desde E-106 y E-107:
· «entre_opuestas» (E-106): la cara queda entre dos caras planas vecinas con normales opuestas en la dirección más corta de
  la pieza (pasante o ciego);
· «barrido_deg» (E-107): barrido mayor de las aristas en arco de la cara (90° la esquina de una cajera, 180° el extremo de
  un chavetero o un coliso, 360° un taladro).
Se entrena con las genéricas, y con las genéricas y las chapas, con ninguno, cada uno y los dos rasgos, y se mide:
· en las piezas reales con etiquetas de la lectura: exactitud, F1, ECE y la revisión con umbral 0,8;
· en cada familia sintética fuera del entrenamiento: F1 macro sobre sus clases, y el F1 de la cajera en las placas.

Uso:  python scripts/ml/rasgos_cajera.py <genericas.jsonl> <chapas.jsonl> <familias.jsonl> <reales.jsonl>[+<reales2.jsonl>…]
Salida: experiments/ml_v9/rasgos_cajera.{md,json}
"""
import json
import os
import sys

import numpy as np
import pandas as pd

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
import drawing_ai.ml.reconocimiento as R  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "ml_v9")
BASE = [c for c in R.NUMERICOS if c not in ("entre_opuestas", "barrido_deg", "vec_cil_convexo", "vec_cil_concavo")]   # los de antes de E-106
CASOS = (("ninguno", []), ("pasante o ciego", ["entre_opuestas"]), ("barrido", ["barrido_deg"]),
         ("los dos", ["entre_opuestas", "barrido_deg"]))


def caso(nombre, ent, fam, reales):
    r = R.evaluar_reales(ent, reales)
    m = R.modelo().fit(R.matriz(ent), ent["etiqueta"].values)
    fams, cajera = {}, None
    for f in sorted(fam["familia"].unique()):
        s = fam[fam["familia"] == f]
        met = R._metricas(s["etiqueta"].values, m.predict(R.matriz(s)))
        fams[f] = round(met["f1_macro_clases_reales"], 3)
        if f == "placas" and "cajera" in met["por_clase"]:
            cajera = met["por_clase"]["cajera"]["f1-score"]
    fams["media"] = round(float(np.mean(list(fams.values()))), 3)
    rev = next(x for x in r["revision"] if x["umbral"] == 0.8)
    return {"caso": nombre, "exactitud_reales": r["metricas"]["exactitud"], "f1_reales": r["metricas"]["f1_macro_clases_reales"],
            "ece_reales": r["ece"], "revisadas_08": rev["revisadas"], "errores_cazados_08": rev["errores_detectados"],
            "cajera_placas": cajera, "familias": fams}


def main():
    gen = R.cargar([sys.argv[1]]); gen = gen[gen["etiqueta"].isin(R.CLASES)]
    cha = R.cargar([sys.argv[2]]); cha = cha[cha["etiqueta"].isin(R.CLASES)]
    fam = R.cargar([sys.argv[3]]); fam = fam[fam["etiqueta"].isin(R.CLASES)]
    reales = R.cargar(sys.argv[4].split("+"))
    filas = []
    for etiqueta, g in (("genéricas", gen), ("genéricas + chapas", pd.concat([gen, cha]))):
        for nombre, extra in CASOS:
            R.NUMERICOS = BASE + extra
            filas.append(caso(f"{etiqueta}; rasgos nuevos: {nombre}", g, fam, reales))
            print(filas[-1])
    R.NUMERICOS = BASE
    fams = sorted(fam["familia"].unique())
    md = ["# Rasgos nuevos de cara para la cajera de las placas (V9, E-106 y E-107)", "",
          "Generado por `scripts/ml/rasgos_cajera.py`. Rasgos: «entre_opuestas» (pasante o ciego) y «barrido_deg» (barrido de las "
          f"aristas en arco). Entrenamiento: {len(gen)} caras de piezas genéricas y {len(cha)} de chapas. Piezas reales: {len(reales)} "
          f"caras de {reales['pieza'].nunique()} piezas con las etiquetas de su lectura (uso de investigación). Familias sintéticas: "
          "cada una fuera del entrenamiento.", "",
          "| Entrenamiento | Exactitud reales | F1 reales | ECE reales | Revisadas (0,8) | Errores a revisión (0,8) | Cajera en placas | "
          + " | ".join(fams) + " | Media familias |",
          "|---|---|---|---|---|---|---|" + "---|" * len(fams) + "---|"]
    for r in filas:
        md.append(f"| {r['caso']} | {r['exactitud_reales']:.3f} | {r['f1_reales']:.2f} | {r['ece_reales']:.3f} | {100 * r['revisadas_08']:.0f} % | "
                  f"{100 * r['errores_cazados_08']:.0f} % | {r['cajera_placas']:.2f} | " + " | ".join(f"{r['familias'][f]:.2f}" for f in fams)
                  + f" | {r['familias']['media']:.2f} |")
    os.makedirs(OUT, exist_ok=True)
    json.dump(filas, open(os.path.join(OUT, "rasgos_cajera.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(os.path.join(OUT, "rasgos_cajera.md"), "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
