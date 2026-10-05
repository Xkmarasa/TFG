"""Comparador por DECISIONES (validador B, docs/VALIDACION_TRES_NIVELES.md §4.4) — prototipo V2.

Empareja las cotas de un plano de REFERENCIA con las de un plano GENERADO por intención (tipo + valor ±0,01 mm +
feature normalizada), NO por identificador ni por posición, y calcula:
  · Dimension Recall    = cotas de la referencia con pareja / cotas de la referencia
  · Dimension Precision = cotas generadas con pareja / cotas generadas
  · Acuerdo de decisiones por eje, sobre las parejas: misma vista (rol), misma representación (tipo), misma zona
    respecto a la vista (§10) y misma serie/grupo (si ambos planos lo registran).
Hoy funciona sobre pieza.json (dataset sintético: v0.9 frente a v1.0). Para referencias humanas usará links.json.

Uso: .venv\\Scripts\\python scripts\\validacion\\comparar_decisiones.py <raíz_referencia> <raíz_generado> <salida.md>
"""
import json
import re
import sys
from collections import defaultdict
from pathlib import Path

TOL = 0.01
TIPOS_COTA = {"lineal", "diametro", "radio", "nota", "rugosidad", "angular", "linea_centros"}


def norm_feature(f):
    return re.sub(r"\s+", " ", f.lower()).strip()


def cotas(pieza):
    return [c for c in pieza.get("cotas") or [] if c["Tipo"] in TIPOS_COTA and c["Vista"] != "general"]


def emparejar(ref, gen):
    """Emparejamiento voraz 1:1: primero tipo+valor+feature, luego valor+feature (cambio de representación)."""
    libres = list(range(len(gen)))
    pares = []
    for estricto in (True, False):
        for i, r in enumerate(ref):
            if any(p[0] == i for p in pares):
                continue
            for j in libres:
                g = gen[j]
                if abs(r["ValorEsperadoMm"] - g["ValorEsperadoMm"]) > TOL or norm_feature(r["Feature"]) != norm_feature(g["Feature"]):
                    continue
                if estricto and r["Tipo"] != g["Tipo"]:
                    continue
                pares.append((i, j)); libres.remove(j); break
    return pares


def comparar(ref, gen):
    R, G = cotas(ref), cotas(gen)
    pares = emparejar(R, G)
    ejes = defaultdict(lambda: [0, 0])  # eje -> [coincidencias, comparables]
    for i, j in pares:
        r, g = R[i], G[j]
        for eje, a, b in (("vista", r.get("Vista"), g.get("Vista")), ("representación", r["Tipo"], g["Tipo"]),
                          ("zona", r.get("Zona"), g.get("Zona")), ("serie", r.get("Grupo"), g.get("Grupo"))):
            if a is None or b is None:
                continue
            ejes[eje][1] += 1
            ejes[eje][0] += a == b
    return {"recall": len(pares) / len(R) if R else 1.0, "precision": len(pares) / len(G) if G else 1.0,
            "ejes": ejes, "n_ref": len(R), "n_gen": len(G)}


def cargar(raiz):
    return {json.loads(f.read_text(encoding="utf-8"))["id"]: json.loads(f.read_text(encoding="utf-8"))
            for f in Path(raiz).glob("*/*/pieza.json") if "OldVersions" not in f.parts}


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    ref, gen, salida = cargar(sys.argv[1]), cargar(sys.argv[2]), Path(sys.argv[3])
    comunes = sorted(set(ref) & set(gen))
    fam = defaultdict(list)
    for k in comunes:
        fam[k.split("-")[0]].append(comparar(ref[k], gen[k]))
    L = ["# Comparación por decisiones", "", f"Referencia: `{sys.argv[1]}` · generado: `{sys.argv[2]}` · {len(comunes)} planos.", "",
         "| Familia | Planos | Recall | Precision | Misma vista | Misma representación | Misma zona | Misma serie |", "|---|---|---|---|---|---|---|---|"]
    for f, rs in sorted(fam.items()):
        def pct(eje):
            a = sum(r["ejes"][eje][0] for r in rs); b = sum(r["ejes"][eje][1] for r in rs)
            return f"{100 * a / b:.0f} %" if b else "—"
        L.append(f"| {f} | {len(rs)} | {100 * sum(r['recall'] for r in rs) / len(rs):.1f} % | {100 * sum(r['precision'] for r in rs) / len(rs):.1f} % | "
                 f"{pct('vista')} | {pct('representación')} | {pct('zona')} | {pct('serie')} |")
    salida.write_text("\n".join(L) + "\n", encoding="utf-8")
    print("\n".join(L))


if __name__ == "__main__":
    main()
