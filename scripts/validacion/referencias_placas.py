"""Compara los planos reales de PLACAS de Precious Plastic con lo que acotarían las reglas del generador (R-P2, R-P3,
R-P5, R-P6, R-P7). Continúa E-039 (piezas de revolución).

Entrada: experiments/referencias_externas/inventor/pares.json (pares STEP + plano validados en Inventor).
Selección: piezas planas (espesor ≤ 15 % del ancho, caras perpendiculares al espesor en ≤ 4 niveles) que no son de
revolución. Cada plano se clasifica por su tolerancia general del cajetín: ISO 2768-m (mecanizado) o ISO 2768-c
(chapa o corte por láser, definida por su DXF).
Uso:  python scripts/validacion/referencias_placas.py
Salida: experiments/referencias_externas/placas_pp.{json,md}
"""
import json
import os
import re
import sys
from collections import Counter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.validation.referencias_ejes import cotas_pdf_solidworks  # noqa: E402
from drawing_ai.validation.referencias_externas import _dot, _unit, superficies_step  # noqa: E402
from drawing_ai.validation.referencias_placas import comparar_placa, geometria_placa  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "referencias_externas")


def tolerancia_general(pdf):
    import pymupdf
    m = re.search(r"ISO\s*2768-?\s*([fmcv])", " ".join(p.get_text() for p in pymupdf.open(pdf)))
    return f"ISO 2768-{m.group(1)}" if m else "?"


def es_placa(texto, gp):
    if gp.ancho <= 0 or gp.espesor > 0.15 * gp.ancho:
        return False
    caras = superficies_step(texto)
    planos = [c for c in caras if c.tipo == "plano"]
    if not planos:
        return False
    # normal del espesor: la de las caras más repetidas a lo largo de la menor extensión
    puntos = [p for c in caras for p in c.puntos]
    dirs = []
    for c in planos:
        n = _unit(c.eje)
        if not any(abs(abs(_dot(n, m)) - 1) < 1e-4 for m in dirs):
            dirs.append(n)
    ext = lambda d: max(_dot(p, d) for p in puntos) - min(_dot(p, d) for p in puntos)
    n = min(dirs, key=ext)
    niveles = {round(_dot(c.origen, n), 1) for c in planos if abs(abs(_dot(_unit(c.eje), n)) - 1) < 1e-4}
    return len(niveles) <= 4


def main():
    pares = json.load(open(os.path.join(OUT, "inventor", "pares.json"), encoding="utf-8"))
    ejes = set(json.load(open(os.path.join(OUT, "ejes_pp.json"), encoding="utf-8")))
    res, clases, solo, tols = {}, Counter(), Counter(), Counter()
    for x in pares:
        if "preciousplastic" not in x["modelo"] or not x.get("plano"):
            continue
        nombre = os.path.splitext(os.path.basename(x["modelo"]))[0].replace(" - QTY_1", "").replace("_QTY-1", "")
        if nombre in ejes:
            continue
        texto = open(os.path.join(RAIZ, x["modelo"]), encoding="latin-1").read()
        try:
            gp = geometria_placa(texto)
        except (ValueError, KeyError, IndexError):
            continue
        if not es_placa(texto, gp):   # las piezas de revolución ya están fuera (E-039, por nombre)
            continue
        humanas = cotas_pdf_solidworks(os.path.join(RAIZ, x["plano"]))
        if not humanas:
            continue
        r = comparar_placa(gp, humanas)
        tol = tolerancia_general(os.path.join(RAIZ, x["plano"]))
        r.update({"tolerancia_general": tol, "L": gp.largo, "W": gp.ancho, "t": gp.espesor, "taladros": len(gp.taladros),
                  "ventanas": len(gp.ventanas or []), "caja_coincide": x.get("coincide"), "modelo": x["modelo"], "plano": x["plano"]})
        r["esquina"] = list(r["esquina"])
        res[nombre] = r
        tols[tol] += 1
        clases.update(f["clase"] for f in r["humanas"])
        solo.update(s["tipo"] for s in r["solo_reglas"])
    json.dump(res, open(os.path.join(OUT, "placas_pp.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    def resumen(vs):
        H = sum(r["cotas_humanas"] for r in vs); R = sum(r["cotas_reglas"] for r in vs)
        C = sum(r["coinciden"] for r in vs); Rd = sum(r["reglas_coinciden"] for r in vs); Rc = sum(r["reglas_cubiertas"] for r in vs)
        return H, R, C, Rd, Rc

    md = ["# Referencias externas: placas de Precious Plastic frente a las reglas del generador", "",
          "Generado por `scripts/validacion/referencias_placas.py` (E-040). Geometría del STEP: espesor (dirección de menor "
          "extensión), largo y ancho (orientación de área mínima), taladros (contornos interiores circulares de las caras de la "
          "placa), ventanas (contornos interiores con rectas) y radios de esquina. Cotas del plano PDF de SolidWorks. Reglas: "
          "R-P2 (L, W y situación en paralelo desde la esquina de referencia), R-P3 (Ø por nota), R-P5 (ventanas como cajeras), "
          "R-P6 (radios de esquina) y R-P7 (espesor). Se prueban las cuatro esquinas y se toma la que más cotas explica.", "",
          "| Tolerancia general | Planos | Cotas humanas | Reglas | Coinciden | Lo humano que reproducen las reglas | Reglas distintas que acota el delineante |",
          "|---|---|---|---|---|---|---|"]
    filas_tot = []
    for tol in sorted(tols):
        vs = [r for r in res.values() if r["tolerancia_general"] == tol]
        H, R, C, Rd, Rc = resumen(vs)
        md.append(f"| {tol} | {len(vs)} | {H} | {R} | {C} | {100 * C / H:.0f} % | {100 * Rd / R:.0f} % |")
        filas_tot.append((tol, len(vs), H, R, C, Rd))
    H, R, C, Rd, Rc = resumen(list(res.values()))
    md.append(f"| **Total** | **{len(res)}** | **{H}** | **{R}** | **{C}** | **{100 * C / H:.0f} %** | **{100 * Rd / R:.0f} %** |")
    eq = ("coincide con las reglas", "distancia entre taladros (cadena)", "situación desde otro canto",
          "Ø acotado como radio (misma información)", "Ø acotado sin símbolo (medida transversal)",
          "situación desde el centro (eje de simetría)", "situación de una ventana o coliso por su centro")
    E = sum(clases[c] for c in eq)
    md += ["", f"Con formas equivalentes (cadena entre taladros, situación desde otro canto, Ø como radio o sin símbolo), "
               f"lo humano explicado por las reglas sube al **{100 * E / H:.0f} %**.", "",
           "| Pieza | Tolerancia | L × W × t | Taladros | Humanas | Reglas | Coinciden | Cotas humanas que las reglas no reproducen |",
           "|---|---|---|---|---|---|---|---|"]
    for n, r in sorted(res.items()):
        otras = "; ".join(f"{f['cota']} ({f['clase']})" for f in r["humanas"] if f["clase"] != "coincide con las reglas")
        md.append(f"| {n} | {r['tolerancia_general']} | {r['L']:g} × {r['W']:g} × {r['t']:g} | {r['taladros']} | {r['cotas_humanas']} | "
                  f"{r['cotas_reglas']} | {r['coinciden']} | {otras or '—'} |")
    md += ["", "## Clases de las cotas humanas", "", "| Clase | Cotas |", "|---|---|"] + [f"| {c} | {k} |" for c, k in clases.most_common()]
    md += ["", "## Cotas que las reglas añadirían y el delineante no pone", "", "| Tipo | Cotas |", "|---|---|"] + [f"| {t} | {k} |" for t, k in solo.most_common()]
    open(os.path.join(OUT, "placas_pp.md"), "w", encoding="utf-8").write("\n".join(md) + "\n")
    for tol, k, h, r_, c, rd in filas_tot:
        print(f"{tol}: {k} planos; humanas {h}, reglas {r_}, coinciden {c} ({100 * c / h:.0f} % / {100 * rd / r_:.0f} %)")
    print(f"total {len(res)}: humanas {H}, reglas {R}, coinciden {C} ({100 * C / H:.0f} % / {100 * Rd / R:.0f} %; equivalentes {100 * E / H:.0f} %)")


if __name__ == "__main__":
    main()
