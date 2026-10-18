"""E-104: cuántas chapas poner en el entrenamiento del reconocimiento de elementos (V9).

Las chapas (E-064) suben el acierto en piezas reales (exactitud de 0,72 a 0,94), pero bajan el de las familias sintéticas
que el modelo no ha visto (F1 medio de 0,86 a 0,82). Aquí se entrena con las genéricas más una parte de las chapas, por
piezas y con semilla fija (0, 25, 50, 75 y 100 %), o con todas pesando menos (pesos 0,25 y 0,5). Para cada caso se mide:
· en las piezas reales (caras con «etiqueta_lectura»): exactitud, F1 macro, ECE (confianza calibrada) y la revisión con
  umbral 0,8;
· en cada familia sintética, que nunca está en el entrenamiento: F1 macro sobre sus clases y la media de las cinco.

Uso:  python scripts/ml/equilibrio_chapas.py <genericas.jsonl> <chapas.jsonl> <familias.jsonl> <reales.jsonl>[+<reales2.jsonl>…]
Salida: experiments/ml_v9/equilibrio_chapas.{md,json} (agregados; las piezas reales son de terceros, uso de investigación).
"""
import json
import os
import random
import sys

import numpy as np
import pandas as pd

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.ml.reconocimiento import CLASES, _metricas, cargar, ece, evaluar_reales, matriz, modelo, revision  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "ml_v9")
FRACCIONES = (0.0, 0.25, 0.5, 0.75, 1.0)
PESOS = (0.25, 0.5)
SEMILLA = 20261018


def familias_fuera(entreno: pd.DataFrame, fam: pd.DataFrame, pesos=None) -> dict:
    """F1 macro (clases que la familia tiene) en cada familia sintética, con un modelo que no ha visto ninguna."""
    m = modelo().fit(matriz(entreno), entreno["etiqueta"].values, sample_weight=pesos)
    out = {}
    for f in sorted(fam["familia"].unique()):
        s = fam[fam["familia"] == f]
        out[f] = round(_metricas(s["etiqueta"].values, m.predict(matriz(s)))["f1_macro_clases_reales"], 3)
    out["media"] = round(float(np.mean([v for k, v in out.items()])), 3)
    return out


def reales_ponderado(entreno: pd.DataFrame, reales: pd.DataFrame, pesos) -> dict:
    """Como evaluar_reales, pero con pesos por cara (sin calibrar: CalibratedClassifierCV no los pasa al bosque)."""
    m = modelo().fit(matriz(entreno), entreno["etiqueta"].values, sample_weight=pesos)
    pr = m.predict_proba(matriz(reales))
    pred = m.classes_[pr.argmax(axis=1)]; conf = pr.max(axis=1)
    yr = reales["etiqueta_lectura"].to_numpy(dtype=object); ok = pred == yr
    return {"metricas": _metricas(yr, pred), "ece": ece(conf, ok), "revision": revision(conf, ok)}


def fila(nombre, r, f):
    m = r["metricas"]; rev = next(x for x in r["revision"] if x["umbral"] == 0.8)
    return {"caso": nombre, "exactitud_reales": round(m["exactitud"], 3), "f1_reales": round(m["f1_macro_clases_reales"], 3),
            "ece_reales": r["ece"], "revisadas_08": rev["revisadas"], "errores_cazados_08": rev["errores_detectados"],
            "familias": f}


def main():
    gen = cargar([sys.argv[1]]); gen = gen[gen["etiqueta"].isin(CLASES)]
    cha = cargar([sys.argv[2]]); cha = cha[cha["etiqueta"].isin(CLASES)]
    fam = cargar([sys.argv[3]]); fam = fam[fam["etiqueta"].isin(CLASES)]
    reales = cargar(sys.argv[4].split("+"))
    piezas = sorted(cha["pieza"].unique())
    filas = []
    for fr in FRACCIONES:
        elegidas = set(random.Random(SEMILLA).sample(piezas, round(fr * len(piezas))))
        ent = pd.concat([gen, cha[cha["pieza"].isin(elegidas)]])
        filas.append(fila(f"{int(fr * 100)} % de las chapas ({len(elegidas)} piezas)", evaluar_reales(ent, reales), familias_fuera(ent, fam)))
        print(filas[-1])
    ent = pd.concat([gen, cha])
    for w in PESOS:
        pesos = np.concatenate([np.ones(len(gen)), np.full(len(cha), w)])
        filas.append(fila(f"todas las chapas con peso {w} (sin calibrar)", reales_ponderado(ent, reales, pesos), familias_fuera(ent, fam, pesos)))
        print(filas[-1])
    # Referencia sin calibrar para comparar con los casos ponderados
    filas.append(fila("todas las chapas con peso 1 (sin calibrar)", reales_ponderado(ent, reales, None), familias_fuera(ent, fam)))
    # Diagnóstico: los colisos de las chapas están etiquetados como «chavetero» y en las placas las caras de las cajeras se
    # confunden con ellos. Con los colisos como clase propia («coliso», que ninguna familia tiene):
    cha2 = cha.copy(); cha2.loc[cha2["etiqueta"] == "chavetero", "etiqueta"] = "coliso"
    CLASES.append("coliso")
    ent2 = pd.concat([gen, cha2])
    filas.append(fila("todas las chapas, con los colisos como clase propia", evaluar_reales(ent2, reales), familias_fuera(ent2, fam)))
    CLASES.remove("coliso")
    fams = sorted(fam["familia"].unique())
    md = ["# Cuántas chapas en el entrenamiento del reconocimiento de elementos (V9, E-104)", "",
          f"Generado por `scripts/ml/equilibrio_chapas.py`. Entrenamiento: {len(gen)} caras de piezas genéricas más una parte de "
          f"las {len(cha)} caras de {len(piezas)} chapas (por piezas, semilla {SEMILLA}). Piezas reales: {len(reales)} caras de "
          f"{reales['pieza'].nunique()} piezas, con las etiquetas de su lectura con reglas (Precious Plastic y Leister, uso de "
          "investigación). Familias sintéticas: cada una sin estar en el entrenamiento.", "",
          "| Entrenamiento | Exactitud reales | F1 reales | ECE reales | Revisadas (0,8) | Errores a revisión (0,8) | "
          + " | ".join(fams) + " | Media familias |",
          "|---|---|---|---|---|---|" + "---|" * len(fams) + "---|"]
    for r in filas:
        md.append(f"| {r['caso']} | {r['exactitud_reales']:.3f} | {r['f1_reales']:.2f} | {r['ece_reales']:.3f} | {100 * r['revisadas_08']:.0f} % | "
                  f"{100 * r['errores_cazados_08']:.0f} % | " + " | ".join(f"{r['familias'][f]:.2f}" for f in fams) + f" | {r['familias']['media']:.2f} |")
    os.makedirs(OUT, exist_ok=True)
    json.dump(filas, open(os.path.join(OUT, "equilibrio_chapas.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(os.path.join(OUT, "equilibrio_chapas.md"), "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
