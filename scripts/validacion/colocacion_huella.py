"""Colocación de las cotas (vista y lado) en los planos sintéticos frente a los planos de pieza de Autodesk (E-043).

Lee el bloque «colocacion» de las huellas (SyntheticGen --huella): para cada cota, la vista a la que pertenece
(atribuida por sus anclajes), el tipo de vista, el lado donde queda su texto respecto al rectángulo de la vista
(dentro, arriba, abajo, izquierda, derecha) y la distancia. Compara por grupos:
  - sintéticos por familia (benchmark/results/v1.0/huellas);
  - planos de pieza de los Inventor Sample Files (huellas locales; solo se publican agregados, condiciones de Autodesk).
Uso:  python scripts/validacion/colocacion_huella.py
Salida: experiments/referencias_externas/colocacion_huella.md
"""
import glob
import json
import os
import statistics
from collections import Counter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SINT = os.path.join(RAIZ, "benchmark", "results", "v1.0", "huellas")
ADSK = os.path.join(RAIZ, "experiments", "referencias_externas", "inventor", "autodesk", "huellas")
OUT = os.path.join(RAIZ, "experiments", "referencias_externas", "colocacion_huella.md")
FAMILIAS = {"BRI": "bridas", "CAS": "casquillos", "EJE": "ejes", "ESC": "escuadras", "PLA": "placas"}
# planos de pieza acotados de los Inventor Sample Files (fichas.json de autodesk); el resto son conjuntos o sin cotas
ADSK_PLACAS = ["Vertical Plate", "Switch Mold_MB_SA-S-AP", "Switch Mold_MB_SA-S-BP"]
ADSK_OTRAS = ["Fan Cover Mold_Fan Cover_IN1_1_1", "Fan Cover Mold_Fan Cover_IN2_1_1", "Hard Drive Bracket", "Mounting Bracket",
              "Back Bracket", "Engine Case", "Oil Pan", "Rim"]
LADOS = ["dentro", "arriba", "abajo", "izquierda", "derecha"]
TIPOS = {"Linear": "lineales", "Diameter": "Ø", "Radius": "R", "Angular": "angulares"}


def hojas(h):
    """Bloques de colocación y documento de todas las hojas de un plano."""
    yield h.get("colocacion"), h["documento"]
    for x in h.get("hojas_adicionales") or []:
        yield x.get("colocacion"), x["documento"]


def perfil(huellas):
    cotas, vistas, iso, cortes, detalles, n_planos, por_vista = [], [], 0, 0, 0, 0, []
    for h in huellas:
        n_planos += 1
        con_iso = False
        for col, doc in hojas(h):
            if not col:
                continue
            cotas += col["detalle"]
            vistas.append(doc["OrthoCount"])
            con_iso |= bool(doc["HasIsometric"])
            cortes += doc["SectionCount"]
            detalles += doc["DetailCount"]
            acotables = max(doc["ViewCount"] - doc["IsoCount"], 1)
            por_vista.append(col["cotas"] / acotables)
        iso += con_iso
    n = len(cotas)
    lados = Counter(c["lado"] for c in cotas)
    fuera = [c["distancia_mm"] for c in cotas if c["lado"] != "dentro"]
    por_tipo = {}
    for t in TIPOS:
        ct = [c for c in cotas if c["tipo"] == t]
        if ct:
            k = Counter(c["lado"] for c in ct)
            por_tipo[t] = (len(ct), {l: 100 * k[l] / len(ct) for l in LADOS})
    en_vista = Counter(c["vista"] for c in cotas)
    return {
        "planos": n_planos, "cotas": n,
        "lados": {l: 100 * lados[l] / n if n else 0 for l in LADOS},
        "distancia_mediana_mm": statistics.median(fuera) if fuera else None,
        "por_tipo": por_tipo,
        "vistas": {k: 100 * v / n for k, v in en_vista.items()} if n else {},
        "orto_media": statistics.mean(vistas) if vistas else 0,
        "iso_pct": 100 * iso / n_planos if n_planos else 0,
        "cortes": cortes, "detalles": detalles,
        "cotas_por_vista": statistics.mean(por_vista) if por_vista else 0,
    }


def cargar(carpeta, nombres=None, prefijo=None):
    out = []
    for f in sorted(glob.glob(os.path.join(carpeta, "*.huella.json"))):
        nombre = os.path.basename(f)[:-len(".huella.json")]
        if nombres is not None and nombre not in nombres:
            continue
        if prefijo is not None and not nombre.startswith(prefijo):
            continue
        out.append(json.load(open(f, encoding="utf-8")))
    return out


def fila(nombre, p):
    l = p["lados"]
    d = p["distancia_mediana_mm"]
    d = f"{d:.1f}" if d is not None else "—"
    return (f"| {nombre} | {p['planos']} | {p['cotas']} | {p['cotas_por_vista']:.1f} | {l['dentro']:.0f} % | {l['arriba']:.0f} % | "
            f"{l['abajo']:.0f} % | {l['izquierda']:.0f} % | {l['derecha']:.0f} % | {d} |")


def main():
    grupos = {f"Sintéticos: {fam}": perfil(cargar(SINT, prefijo=pre + "-")) for pre, fam in FAMILIAS.items()}
    grupos["Sintéticos: todos"] = perfil(cargar(SINT))
    adsk = os.path.isdir(ADSK)
    if adsk:
        grupos["Autodesk: placas mecanizadas"] = perfil(cargar(ADSK, ADSK_PLACAS))
        grupos["Autodesk: todos los planos de pieza"] = perfil(cargar(ADSK, ADSK_PLACAS + ADSK_OTRAS))
    md = ["# Colocación de las cotas: sintéticos frente a planos de pieza de Autodesk", "",
          "Generado por `scripts/validacion/colocacion_huella.py` (E-043) a partir del bloque `colocacion` de las huellas "
          "(`SyntheticGen --huella`). Cada cota se atribuye a la vista que contiene sus anclajes; el lado es dónde queda el "
          "centro de su texto respecto al rectángulo de esa vista. De Autodesk solo se publican agregados.", "",
          "| Grupo | Planos | Cotas | Cotas por vista | Dentro | Arriba | Abajo | Izquierda | Derecha | Distancia mediana fuera (mm) |",
          "|---|---|---|---|---|---|---|---|---|---|"]
    md += [fila(k, p) for k, p in grupos.items()]
    md += ["", "## Lado por tipo de cota", "", "| Grupo | Tipo | Cotas | Dentro | Arriba | Abajo | Izquierda | Derecha |",
           "|---|---|---|---|---|---|---|---|"]
    for k, p in grupos.items():
        for t, (n, l) in p["por_tipo"].items():
            md.append(f"| {k} | {TIPOS[t]} | {n} | " + " | ".join(f"{l[x]:.0f} %" for x in LADOS) + " |")
    md += ["", "## Vistas", "", "| Grupo | Vistas ortogonales por hoja | Con isométrica | Cortes | Detalles | Cotas en cortes | Cotas en detalles |",
           "|---|---|---|---|---|---|---|"]
    for k, p in grupos.items():
        v = p["vistas"]
        md.append(f"| {k} | {p['orto_media']:.1f} | {p['iso_pct']:.0f} % | {p['cortes']} | {p['detalles']} | "
                  f"{v.get('Section', 0):.0f} % | {v.get('Detail', 0):.0f} % |")
    if not adsk:
        md += ["", "Sin las huellas locales de Autodesk: solo se muestran los sintéticos."]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    open(OUT, "w", encoding="utf-8", newline="\n").write("\n".join(md) + "\n")
    print("\n".join(md))


if __name__ == "__main__":
    main()
