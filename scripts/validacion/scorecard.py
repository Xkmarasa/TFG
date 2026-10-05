"""Scorecard del validador A (normativo) por plano — docs/VALIDACION_TRES_NIVELES.md §4.3, fase V1.

Una fila por plano con dimensiones SEPARADAS (sin nota única):
  corrección geométrica · completitud 3D→plano (total y P0) · necesidad (redundancia/duplicados) · colocación
  (solape, invasión, cruce, fuera de hoja) · agrupación (jerarquía, familias mezcladas) · estilo de líneas ·
  puntuación del DrawingQualityAnalyzer (solo como referencia) · cotas movidas por el optimizador.
La completitud reutiliza la derivación independiente de scripts/verificacion/completitud.py.

Salida: benchmark/results/<versión>/scorecard.csv y resumen.md
Uso: .venv\\Scripts\\python scripts\\validacion\\scorecard.py <raíz_planos> <versión>
"""
import csv
import json
import re
import sys
from collections import Counter, defaultdict
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(RAIZ / "scripts" / "verificacion"))
from completitud import intenciones  # noqa: E402

COLS = ["plano", "familia", "cotas", "correccion_geom_pct", "completitud_pct", "completitud_p0_pct", "sin_cubrir",
        "redundancia", "duplicados", "texto_sobre_linea", "solape", "invade_vista", "cruce_linea", "fuera_de_hoja", "consistencia_geom",
        "jerarquia_invertida", "familias_mezcladas", "estilo_lineas", "qa_puntuacion", "cotas_movidas"]


def fila(meta):
    d = json.loads(meta.read_text(encoding="utf-8"))
    fam = meta.parent.parent.name
    cotas = d.get("cotas") or []
    medibles = [c for c in cotas if c["Tipo"] in ("lineal", "diametro", "radio")]
    ints = intenciones(fam, d["parametros"])
    cub = [any(pred(c) for c in cotas) for _, _, pred in ints]
    p0 = [ok for (_, prio, _), ok in zip(ints, cub) if prio == "P0"]
    qa = d.get("qa_3ddescomposer") or {}
    cats = Counter()
    for inc in qa.get("Incidencias", []):
        m = re.match(r"\w+/([\w-]+):", inc)
        if m:
            cats[m.group(1)] += 1
    return {
        "plano": d["id"], "familia": fam, "cotas": len(cotas),
        "correccion_geom_pct": round(100 * sum(c["Ok"] for c in medibles) / len(medibles), 1) if medibles else 100.0,
        "completitud_pct": round(100 * sum(cub) / len(cub), 1) if cub else 100.0,
        "completitud_p0_pct": round(100 * sum(p0) / len(p0), 1) if p0 else 100.0,
        "sin_cubrir": sum(not x for x in cub),
        "redundancia": cats["redundancia"], "duplicados": cats["duplicados"], "texto_sobre_linea": cats["texto-sobre-linea"], "solape": cats["solape"],
        "invade_vista": cats["invade-vista"], "cruce_linea": cats["cruce-linea"], "fuera_de_hoja": cats["fuera-de-hoja"],
        "consistencia_geom": cats["consistencia-geometrica"], "jerarquia_invertida": cats["pro-jerarquia-invertida"],
        "familias_mezcladas": cats["pro-agrupacion-familias"], "estilo_lineas": cats["pro-estilo-lineas"],
        "qa_puntuacion": qa.get("Puntuacion", ""), "cotas_movidas": (d.get("colocacion_global") or {}).get("Movidas", ""),
    }


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    raiz, version = Path(sys.argv[1]), sys.argv[2]
    filas = [fila(m) for m in sorted(raiz.glob("*/*/pieza.json")) if "OldVersions" not in m.parts]
    out = RAIZ / "benchmark" / "results" / version
    out.mkdir(parents=True, exist_ok=True)
    with open(out / "scorecard.csv", "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=COLS, delimiter=";")
        w.writeheader(); w.writerows(filas)
    fam = defaultdict(list)
    for r in filas:
        fam[r["familia"]].append(r)
    L = [f"# Scorecard del validador A — {version}", "", f"Planos: `{raiz}` · {len(filas)} planos. Sin nota única: cada columna es una dimensión.", "",
         "| Familia | Planos | Corrección geométrica | Completitud | Completitud P0 | Planos con texto sobre línea | con solape | con invasión de vista | con cruce | fuera de hoja | con redundancia | Puntuación QA media |",
         "|---|---|---|---|---|---|---|---|---|---|---|---|"]
    for f, rs in sorted(fam.items()):
        n = len(rs)
        def m(k): return sum(r[k] for r in rs) / n
        def c(k): return sum(r[k] > 0 for r in rs)
        qs = [r["qa_puntuacion"] for r in rs if r["qa_puntuacion"] != ""]
        L.append(f"| {f} | {n} | {m('correccion_geom_pct'):.1f} % | {m('completitud_pct'):.1f} % | {m('completitud_p0_pct'):.1f} % | "
                 f"{c('texto_sobre_linea')} | {c('solape')} | {c('invade_vista')} | {c('cruce_linea')} | {c('fuera_de_hoja')} | {c('redundancia')} | "
                 f"{(sum(qs) / len(qs)) if qs else float('nan'):.1f} |")
    L += ["", "La puntuación QA es la del `DrawingQualityAnalyzer` reutilizado, con el filtro de falsos positivos de cobertura por nota. "
          "Se muestra como referencia, no como nota final."]
    (out / "resumen.md").write_text("\n".join(L) + "\n", encoding="utf-8")
    print("\n".join(L))


if __name__ == "__main__":
    main()
