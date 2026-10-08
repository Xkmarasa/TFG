"""Reconocimiento de elementos por caras (V9, E-053): entrenamiento con las piezas sintéticas, evaluación por piezas y
por familias, y predicción sobre piezas reales sin etiquetas.

Uso:  python scripts/ml/reconocimiento_caras.py <caras_sinteticas.jsonl> [<caras_reales.jsonl>…]
Salida: experiments/ml_v9/resultados.{md,json} (y predicciones_reales.md si hay piezas reales)
"""
import json
import os
import sys
from collections import Counter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.ml.reconocimiento import CLASES, cargar, predecir, validacion_por_familias, validacion_por_piezas  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "ml_v9")


def tabla_clases(m):
    filas = ["| Clase | Precisión | Exhaustividad | F1 | Caras |", "|---|---|---|---|---|"]
    for c, v in m["por_clase"].items():
        filas.append(f"| {c} | {v['precision']:.2f} | {v['recall']:.2f} | {v['f1-score']:.2f} | {int(v['support'])} |")
    return filas


def main():
    os.makedirs(OUT, exist_ok=True)
    df = cargar([sys.argv[1]])
    df = df[df["etiqueta"].isin(CLASES)]
    n_piezas = df["pieza"].nunique()
    vp = validacion_por_piezas(df)
    vf = validacion_por_familias(df)
    res = {"caras": len(df), "piezas": n_piezas, "clases": dict(Counter(df["etiqueta"])), "por_piezas": vp, "por_familias": vf}
    md = ["# Reconocimiento de elementos por caras (V9)", "",
          f"Generado por `scripts/ml/reconocimiento_caras.py`. {len(df)} caras de {n_piezas} piezas sintéticas; etiqueta = "
          "función de Inventor que creó la cara. Bosque aleatorio (300 árboles, clases equilibradas).", "",
          "Clases: " + ", ".join(f"{c} {k}" for c, k in Counter(df["etiqueta"]).most_common()) + ".", "",
          "## Validación cruzada por piezas (5 grupos)", "",
          "| Método | F1 macro | Exactitud |", "|---|---|---|",
          f"| Clase mayoritaria | {vp['mayoritaria']['f1_macro']:.2f} | {vp['mayoritaria']['exactitud']:.2f} |",
          f"| Heurística por tipo de superficie | {vp['heuristica']['f1_macro']:.2f} | {vp['heuristica']['exactitud']:.2f} |",
          f"| Bosque aleatorio | {vp['modelo']['f1_macro']:.2f} | {vp['modelo']['exactitud']:.2f} |", ""]
    md += tabla_clases(vp["modelo"])
    md += ["", f"Confianza media (probabilidad de la clase elegida): {vp['confianza_media_aciertos']} en los aciertos y "
           f"{vp['confianza_media_fallos']} en los fallos.", "",
           "## Una familia entera fuera del entrenamiento", "",
           "| Familia de prueba | F1 macro modelo | F1 macro heurística | Clases que solo tiene esa familia | F1 macro del modelo en las clases vistas |",
           "|---|---|---|---|---|"]
    for fam, v in vf.items():
        cv = v["modelo_clases_vistas"]
        md.append(f"| {fam} | {v['modelo']['f1_macro']:.2f} | {v['heuristica']['f1_macro']:.2f} | "
                  f"{', '.join(v['clases_no_vistas']) or '—'} | {cv['f1_macro'] if cv else '—'} |")
    reales = sys.argv[2:]
    if reales:
        dr = cargar(reales)
        pred = predecir(df, dr)
        res["reales"] = {p: {"caras": int(len(g)), "predicciones": dict(Counter(g["prediccion"])),
                             "confianza_media": round(float(g["confianza"].mean()), 3),
                             "caras_dudosas": int((g["confianza"] < 0.6).sum())} for p, g in pred.groupby("pieza")}
        md += ["", "## Piezas reales (sin etiquetas)", "",
               "Predicción del modelo entrenado con todas las piezas sintéticas. Caras dudosas: confianza menor que 0,6.", "",
               "| Pieza | Caras | Predicciones | Confianza media | Caras dudosas |", "|---|---|---|---|---|"]
        for p, v in sorted(res["reales"].items()):
            pr = ", ".join(f"{c} {k}" for c, k in sorted(v["predicciones"].items(), key=lambda x: -x[1]))
            md.append(f"| {p} | {v['caras']} | {pr} | {v['confianza_media']:.2f} | {v['caras_dudosas']} |")
    json.dump(res, open(os.path.join(OUT, "resultados.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(os.path.join(OUT, "resultados.md"), "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
