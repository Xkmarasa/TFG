"""Genera el informe de justificación (V2) de cada plano: HTML para leerlo y JSON para otras herramientas.

Uso:
  python scripts/informes/informe_justificacion.py                      # todo dataset/synthetic → output/informes
  python scripts/informes/informe_justificacion.py <pieza.json|carpeta> [--salida <carpeta>]
Lee el catálogo de reglas (docs/normativa/catalogo_reglas.json, scripts/informes/catalogo_reglas.py) y el scorecard del
validador A (benchmark/results/v1.0/scorecard.csv) si existen.
"""
import argparse
import csv
import glob
import json
import os
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.informes.justificacion import a_html, indice_html, informe  # noqa: E402

CATALOGO = os.path.join(RAIZ, "docs", "normativa", "catalogo_reglas.json")
SCORECARD = os.path.join(RAIZ, "benchmark", "results", "v1.0", "scorecard.csv")


def piezas(rutas):
    for r in rutas:
        if os.path.isdir(r):
            yield from sorted(f for f in glob.glob(os.path.join(r, "**", "pieza.json"), recursive=True)
                              if "OldVersions" not in f)
        else:
            yield r


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("rutas", nargs="*", default=[os.path.join(RAIZ, "dataset", "synthetic")])
    ap.add_argument("--salida", default=os.path.join(RAIZ, "output", "informes"))
    a = ap.parse_args()
    catalogo = json.load(open(CATALOGO, encoding="utf-8")) if os.path.exists(CATALOGO) else None
    score = {}
    if os.path.exists(SCORECARD):
        score = {f["plano"]: f for f in csv.DictReader(open(SCORECARD, encoding="utf-8-sig"), delimiter=";")}
    filas = []
    for f in piezas(a.rutas):
        p = json.load(open(f, encoding="utf-8"))
        inf = informe(p, catalogo, score.get(p.get("id")))
        fam = os.path.basename(os.path.dirname(os.path.dirname(f)))
        destino = os.path.join(a.salida, fam)
        os.makedirs(destino, exist_ok=True)
        base = os.path.join(destino, str(p.get("id")))
        open(base + ".html", "w", encoding="utf-8", newline="\n").write(a_html(inf))
        with open(base + ".json", "w", encoding="utf-8", newline="\n") as fh:
            json.dump(inf, fh, ensure_ascii=False, indent=1)
        filas.append({"pieza": inf["pieza"], "familia": fam, "resumen": inf["resumen"],
                      "enlace": f"{fam}/{inf['pieza']}.html"})
    os.makedirs(a.salida, exist_ok=True)
    open(os.path.join(a.salida, "index.html"), "w", encoding="utf-8", newline="\n").write(indice_html(filas))
    revisar = sum(1 for x in filas if x["resumen"]["nota"] != "Sin incidencias graves")
    medidas = sum(x["resumen"]["medidas_en_modelo"] for x in filas)
    cotas = sum(x["resumen"]["cotas"] for x in filas)
    print(f"{len(filas)} informes en {a.salida}: {medidas}/{cotas} cotas medidas en el modelo; {revisar} planos a revisar")


if __name__ == "__main__":
    main()
