"""Comparación A/B de dos versiones del generador con el QA de 3DDescomposer (DrawingQualityAnalyzer).

Lee `qa_3ddescomposer` (y `colocacion_global` si existe) de cada pieza.json de dos carpetas generadas con las MISMAS
semillas y escribe una tabla Markdown por familia: puntuación media, planos con cada categoría de incidencia y
comparación plano a plano (mejor / igual / peor).

Uso: .venv\\Scripts\\python scripts\\verificacion\\comparar_ab.py <carpeta_A> <carpeta_B> <salida.md> [etiqueta_A] [etiqueta_B]
"""
import json
import re
import sys
from collections import Counter, defaultdict
from pathlib import Path

CATS = ["texto-sobre-linea", "solape", "invade-vista", "cruce-linea", "fuera-de-hoja", "cobertura", "redundancia", "duplicados",
        "consistencia-geometrica", "pro-jerarquia-invertida", "pro-agrupacion-familias", "pro-estilo-lineas"]


def cargar(raiz):
    out = {}
    for f in Path(raiz).glob("*/*/pieza.json"):
        if "OldVersions" in f.parts:
            continue
        d = json.loads(f.read_text(encoding="utf-8"))
        qa = d.get("qa_3ddescomposer")
        if not qa:
            continue
        cats = Counter()
        for inc in qa["Incidencias"]:
            m = re.match(r"\w+/([\w-]+):", inc)
            if m:
                cats[m.group(1)] += 1
        out[d["id"]] = {"familia": f.parent.parent.name, "score": qa["Puntuacion"], "cats": cats,
                        "movidas": (d.get("colocacion_global") or {}).get("Movidas")}
    return out


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    a, b, salida = sys.argv[1], sys.argv[2], Path(sys.argv[3])
    ea = sys.argv[4] if len(sys.argv) > 4 else "A"
    eb = sys.argv[5] if len(sys.argv) > 5 else "B"
    A, B = cargar(a), cargar(b)
    comunes = sorted(set(A) & set(B))
    por_fam = defaultdict(list)
    for k in comunes:
        por_fam[A[k]["familia"]].append(k)
    L = [f"# Comparación A/B: {ea} frente a {eb}", "",
         f"Mismas semillas; QA de 3DDescomposer (`DrawingQualityAnalyzer`). {len(comunes)} planos comunes.", "",
         f"| Familia | Planos | Puntuación media {ea} | Puntuación media {eb} | {eb} mejor | igual | {eb} peor |",
         "|---|---|---|---|---|---|---|"]
    for fam, ks in sorted(por_fam.items()):
        sa = sum(A[k]["score"] for k in ks) / len(ks)
        sb = sum(B[k]["score"] for k in ks) / len(ks)
        mej = sum(B[k]["score"] > A[k]["score"] for k in ks)
        peo = sum(B[k]["score"] < A[k]["score"] for k in ks)
        L.append(f"| {fam} | {len(ks)} | {sa:.1f} | {sb:.1f} | {mej} | {len(ks) - mej - peo} | {peo} |")
    L += ["", f"**Planos con al menos una incidencia de cada categoría** ({ea} → {eb}):", "",
          "| Categoría | " + " | ".join(sorted(por_fam)) + " |", "|---|" + "---|" * len(por_fam)]
    for c in CATS:
        celdas = []
        for fam, ks in sorted(por_fam.items()):
            na = sum(A[k]["cats"][c] > 0 for k in ks)
            nb = sum(B[k]["cats"][c] > 0 for k in ks)
            celdas.append(f"{na} → {nb}")
        L.append(f"| {c} | " + " | ".join(celdas) + " |")
    peores = sorted(comunes, key=lambda k: B[k]["score"] - A[k]["score"])[:8]
    L += ["", f"**Planos donde {eb} empeora más** (para revisar):", ""]
    L += [f"- {k}: {A[k]['score']} → {B[k]['score']}" for k in peores if B[k]["score"] < A[k]["score"]] or ["- ninguno"]
    salida.write_text("\n".join(L) + "\n", encoding="utf-8")
    print("\n".join(L))


if __name__ == "__main__":
    main()
