"""E-058 (V11): calibración de la confianza del reconocimiento de elementos en familias que el modelo no ha visto.

Uso:  python scripts/ml/confianza_caras.py <caras_familias.jsonl> <caras_genericas.jsonl>
Salida: experiments/ml_v9/confianza.{md,json}
"""
import json
import os
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))

from drawing_ai.ml.reconocimiento import CLASES, cargar, confianza_por_familias  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "ml_v9")


def main():
    fam = cargar([sys.argv[1]]); fam = fam[fam["etiqueta"].isin(CLASES)]
    gen = cargar([sys.argv[2]]); gen = gen[gen["etiqueta"].isin(CLASES)]
    r = confianza_por_familias(fam, gen)
    md = ["# Confianza del reconocimiento de elementos (V11, E-058)", "",
          "Generado por `scripts/ml/confianza_caras.py`. Modelo entrenado solo con las piezas genéricas (E-055) y probado con "
          "cada familia, que no ha visto. «Crudo»: probabilidad del bosque aleatorio; «calibrado»: regresión isotónica con "
          "validación cruzada agrupada por piezas de las genéricas. ECE: error de calibración esperado (10 tramos; 0 es perfecto).", "",
          "| Familia de prueba | Exactitud | Confianza media (cruda / calibrada) | ECE crudo | ECE calibrado |", "|---|---|---|---|---|"]
    for f, v in r.items():
        md.append(f"| {f} | {v['crudo']['exactitud']:.2f} | {v['crudo']['confianza_media']:.2f} / {v['calibrado']['confianza_media']:.2f} | "
                  f"{v['crudo']['ece']:.3f} | {v['calibrado']['ece']:.3f} |")
    for nombre in ("crudo", "calibrado"):
        md += ["", f"Revisión de las caras con confianza por debajo del umbral, todas las familias ({nombre}):", "",
               "| Umbral | Caras a revisar | Exactitud del resto | Errores que van a revisión |", "|---|---|---|---|"]
        for x in r["todas"][nombre]["revision"]:
            md.append(f"| {x['umbral']:.1f} | {100 * x['revisadas']:.0f} % | {x['exactitud_automaticas']:.3f} | {100 * x['errores_detectados']:.0f} % |")
    os.makedirs(OUT, exist_ok=True)
    json.dump(r, open(os.path.join(OUT, "confianza.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(os.path.join(OUT, "confianza.md"), "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
