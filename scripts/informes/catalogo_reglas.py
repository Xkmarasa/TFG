"""Catálogo de las reglas R-* del generador con su norma y su apartado (D3, base del informe de justificación V2).

Lee las tablas de reglas de docs/criterios_acotacion_sinteticos.md y las normas que cada regla registra en los pieza.json
del dataset, y escribe docs/normativa/catalogo_reglas.json. Si el catálogo ya existe, conserva lo que el autor haya
completado a mano: «apartado», «contrastada» y «nota_contraste» (el contraste con el texto de la norma en AENORmás es la
tarea A4 del autor; el generador no lo inventa).

Uso:  python scripts/informes/catalogo_reglas.py
"""
import collections
import glob
import json
import os
import re
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CRITERIOS = os.path.join(RAIZ, "docs", "criterios_acotacion_sinteticos.md")
SALIDA = os.path.join(RAIZ, "docs", "normativa", "catalogo_reglas.json")
MANUALES = ("apartado", "contrastada", "nota_contraste")

# Norma por defecto cuando ninguna cota del dataset registra la regla (reglas de vistas, ajustes, roscas…), según la
# tabla «Normas de referencia» de los criterios.
POR_DEFECTO = [
    (re.compile(r"\bvista principal\b|\bvista frontal\b|\bcorte\b.*\+|^Vista", re.I), "UNE-EN ISO 128"),
    (re.compile(r"\bH7\b|\bh6\b|ajuste", re.I), "UNE-EN ISO 286-1"),
    (re.compile(r"rosca|M\d+-6", re.I), "UNE-EN ISO 6410-1"),
    (re.compile(r"rugosidad|\bRa\b", re.I), "UNE-EN ISO 1302"),
]


def reglas_criterios(texto):
    """[(id, familia, descripción)] de las filas «| R-… | … |» de los criterios, con la sección en la que aparecen."""
    out, seccion = [], ""
    for linea in texto.splitlines():
        if linea.startswith("#"):
            seccion = linea.lstrip("#").strip()
            continue
        m = re.match(r"\|\s*(R-[A-Z]\d+[a-z]?)\s*\|\s*(.+?)\s*\|\s*$", linea)
        if m:
            desc = re.sub(r"\*\*(.+?)\*\*", r"\1", m.group(2))
            out.append((m.group(1), seccion, desc))
    return out


def uso_dataset():
    """Normas y fuente que registra cada regla en las cotas del dataset sintético."""
    normas, fuentes, n = collections.defaultdict(collections.Counter), collections.defaultdict(collections.Counter), collections.Counter()
    for f in glob.glob(os.path.join(RAIZ, "dataset", "synthetic", "*", "*", "pieza.json")):
        for c in json.load(open(f, encoding="utf-8")).get("cotas") or []:
            rid = (c.get("Regla") or "").split(" ")[0]
            if not rid.startswith("R-"):
                continue
            n[rid] += 1
            if c.get("Norma"):
                normas[rid][c["Norma"]] += 1
            fuente = c.get("FuenteRegla") or ""
            fuentes[rid]["tabla normalizada" if fuente.startswith("Valores de tabla") else "heurística"] += 1
    return normas, fuentes, n


def construir(criterios_texto, normas, fuentes, n, previo):
    anterior = {r["id"]: r for r in (previo or {}).get("reglas", [])}
    reglas = []
    filas = reglas_criterios(criterios_texto)
    filas.append(("R-G3", "Regla dura de legibilidad del autor",
                  "Cualquier número se coloca en un sitio sin líneas ni otros elementos"))
    for rid, familia, desc in filas:
        lista = [k for k, _ in normas[rid].most_common()]
        if not lista and rid != "R-G3":
            lista = [next((norma for patron, norma in POR_DEFECTO if patron.search(desc)), "UNE-EN ISO 129-1")]
        f = fuentes[rid]
        fuente = ("regla del autor (legibilidad)" if rid == "R-G3"
                  else "mixta" if len(f) > 1 else next(iter(f), "heurística"))
        r = {"id": rid, "familia": familia, "descripcion": desc, "normas": lista, "fuente": fuente,
             "cotas_en_dataset": n[rid], "apartado": None, "contrastada": False, "nota_contraste": ""}
        for k in MANUALES:                       # lo que haya completado el autor manda
            if k in anterior.get(rid, {}):
                r[k] = anterior[rid][k]
        reglas.append(r)
    return {
        "descripcion": "Reglas R-* del generador con su norma de referencia. «apartado» y «contrastada» los completa el "
                       "autor al contrastar cada regla con el texto de la norma en AENORmás (tarea A4); mientras tanto, "
                       "el informe de justificación muestra el apartado como pendiente.",
        "fuente_reglas": "docs/criterios_acotacion_sinteticos.md",
        "reglas": reglas,
    }


def main():
    previo = json.load(open(SALIDA, encoding="utf-8")) if os.path.exists(SALIDA) else None
    normas, fuentes, n = uso_dataset()
    cat = construir(open(CRITERIOS, encoding="utf-8").read(), normas, fuentes, n, previo)
    os.makedirs(os.path.dirname(SALIDA), exist_ok=True)
    with open(SALIDA, "w", encoding="utf-8", newline="\n") as fh:
        json.dump(cat, fh, ensure_ascii=False, indent=1)
        fh.write("\n")
    contrastadas = sum(r["contrastada"] for r in cat["reglas"])
    print(f"{len(cat['reglas'])} reglas; {contrastadas} contrastadas con el texto de la norma; {SALIDA}")
    sin_uso = [r["id"] for r in cat["reglas"] if not r["cotas_en_dataset"]]
    if sin_uso:
        print("sin cotas en el dataset (reglas de vistas o de presentación):", ", ".join(sin_uso))


if __name__ == "__main__":
    sys.exit(main())
