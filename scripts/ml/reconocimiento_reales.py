"""E-063: acierto del reconocimiento de elementos en piezas reales, con etiquetas de la lectura con reglas.

Uso:  python scripts/ml/reconocimiento_reales.py <caras_genericas.jsonl> <caras_familias.jsonl> <caras_reales_etiquetadas.jsonl>…
Las caras reales llevan «etiqueta_lectura» (SyntheticGen --etiquetar-lectura): solo piezas que su lector reconoce por
completo. Se comparan dos entrenamientos: solo genéricas y genéricas + las cinco familias.
Salida: experiments/ml_v9/reales.{md,json} (agregados; las piezas son de terceros, uso de investigación en el TFG).
"""
import json
import os
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
import pandas as pd  # noqa: E402

from drawing_ai.ml.reconocimiento import CLASES, cargar, evaluar_reales  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "ml_v9")


def main():
    args = sys.argv[1:]
    nombre = "reales"
    if "--salida" in args:
        i = args.index("--salida"); nombre = args[i + 1]; del args[i:i + 2]
    gen = cargar(args[0].split("+")); gen = gen[gen["etiqueta"].isin(CLASES)]     # varios archivos unidos con «+»
    fam = cargar([args[1]]); fam = fam[fam["etiqueta"].isin(CLASES)]
    reales = cargar(args[2:]); reales = reales[reales["etiqueta_lectura"].isin(CLASES)]
    res = {"caras": len(reales), "piezas": int(reales["pieza"].nunique()),
           "clases": reales["etiqueta_lectura"].value_counts().to_dict(),
           "familias": reales.groupby("familia")["pieza"].nunique().to_dict(),
           "solo_genericas": evaluar_reales(gen, reales),
           "genericas_y_familias": evaluar_reales(pd.concat([gen, fam]), reales)}
    md = ["# Reconocimiento de elementos en piezas reales (V9, E-063)", "",
          f"Generado por `scripts/ml/reconocimiento_reales.py`. {res['caras']} caras de {res['piezas']} piezas reales (Precious Plastic y "
          "Leister; uso de investigación en el TFG) que su lector con reglas reconoce por completo. Las etiquetas son las de esa "
          "lectura (validadas: coinciden con las del generador en 3.503 de 3.503 caras sintéticas).", "",
          "Familias: " + ", ".join(f"{k} {v}" for k, v in res["familias"].items()) + ". Clases: "
          + ", ".join(f"{k} {v}" for k, v in res["clases"].items()) + ".", "",
          "| Entrenamiento | Exactitud | F1 macro (clases presentes) | ECE | Confianza media |", "|---|---|---|---|---|"]
    for clave, titulo in (("solo_genericas", "Solo genéricas"), ("genericas_y_familias", "Genéricas + cinco familias")):
        r = res[clave]
        md.append(f"| {titulo} | {r['metricas']['exactitud']:.3f} | {r['metricas']['f1_macro_clases_reales']:.2f} | {r['ece']:.3f} | {r['confianza_media']:.2f} |")
    for clave, titulo in (("solo_genericas", "solo genéricas"), ("genericas_y_familias", "genéricas + cinco familias")):
        md += ["", f"Revisión de las caras dudosas ({titulo}, confianza calibrada):", "",
               "| Umbral | Caras a revisar | Exactitud del resto | Errores que van a revisión |", "|---|---|---|---|"]
        for x in res[clave]["revision"]:
            ea = x["exactitud_automaticas"]
            md.append(f"| {x['umbral']:.1f} | {100 * x['revisadas']:.0f} % | {ea:.3f} | {100 * x['errores_detectados']:.0f} % |" if ea is not None
                      else f"| {x['umbral']:.1f} | {100 * x['revisadas']:.0f} % | — | {100 * x['errores_detectados']:.0f} % |")
    md += ["", "Por clase (solo genéricas, F1):", "", "| Clase | Precisión | Exhaustividad | F1 | Caras |", "|---|---|---|---|---|"]
    for c, v in res["solo_genericas"]["metricas"]["por_clase"].items():
        md.append(f"| {c} | {v['precision']:.2f} | {v['recall']:.2f} | {v['f1-score']:.2f} | {int(v['support'])} |")
    os.makedirs(OUT, exist_ok=True)
    json.dump(res, open(os.path.join(OUT, f"{nombre}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1, default=str)
    open(os.path.join(OUT, f"{nombre}.md"), "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
