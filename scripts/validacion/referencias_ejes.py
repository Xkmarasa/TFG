"""Compara los planos reales de piezas de revolución de Precious Plastic (ejes, separadores, bridas, boquillas) con lo
que acotarían las reglas del generador (R-E2 a R-E6, R-B2b/R-B4/R-B5, R-C2 a R-C4). Continúa E-034 (Leister) con
otra fuente y con ejes.

Entrada: experiments/referencias_externas/inventor/pares.json (pares STEP + plano validados en Inventor, E-037/E-038).
Selección: grado de revolución ≥ 0,6 y las dos dimensiones de la caja transversales al eje entre 0,8 y 1,25 veces el
mayor Ø (o hexágono); sin piezas con más del 25 % de caras no analíticas (filetes helicoidales de un husillo).
Uso:  python scripts/validacion/referencias_ejes.py
Salida: experiments/referencias_externas/ejes_pp.{json,md}
"""
import json
import os
import sys
from collections import Counter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.validation.referencias_ejes import (comparar_eje, cotas_pdf_solidworks, familia,  # noqa: E402
                                                    fraccion_libre, geometria_eje, grado_revolucion)

OUT = os.path.join(RAIZ, "experiments", "referencias_externas")
GRADO_MIN, RATIO, LIBRE_MAX = 0.6, (0.8, 1.1), 0.25


def candidatos():
    pares = json.load(open(os.path.join(OUT, "inventor", "pares.json"), encoding="utf-8"))
    for x in pares:
        if "preciousplastic" not in x["modelo"] or not x.get("plano") or not x.get("caja_mm"):
            continue
        texto = open(os.path.join(RAIZ, x["modelo"]), encoding="latin-1").read()
        grado = grado_revolucion(texto)
        if grado < GRADO_MIN or fraccion_libre(texto) > LIBRE_MAX:   # sin husillos (filetes helicoidales)
            continue
        ge = geometria_eje(texto)
        ext = [D for D, lado, _ in ge.base.diametros if lado == "ext"]
        # pieza de revolución: dos dimensiones de la caja ≈ su mayor Ø (o su hexágono); la tercera es el eje
        caja = sorted(x["caja_mm"])
        if not ext:
            continue
        dmax = max(ext + [sw for sw, _ in ge.entrecaras])
        cruzadas = [v for v in caja if abs(v - ge.base.longitud) > 0.5] or caja[:2]
        if len(cruzadas) < 2 or not all(RATIO[0] * dmax <= v <= 1.25 * dmax for v in cruzadas[:2]):
            continue
        yield x, ge, grado


def main():
    res, clases, solo, fams = {}, Counter(), Counter(), Counter()
    for x, ge, grado in candidatos():
        nombre = os.path.splitext(os.path.basename(x["modelo"]))[0].replace(" - QTY_1", "")
        humanas = cotas_pdf_solidworks(os.path.join(RAIZ, x["plano"]))
        if not humanas:
            res[nombre] = {"omitida": "el plano no tiene cotas legibles"}
            continue
        r = comparar_eje(ge, humanas)
        r.update({"familia": familia(ge), "grado_revolucion": round(grado, 2), "caja_coincide": x.get("coincide"),
                  "modelo": x["modelo"], "plano": x["plano"]})
        res[nombre] = r
        fams[r["familia"]] += 1
        clases.update(f["clase"] for f in r["humanas"])
        solo.update(s["tipo"] for s in r["solo_reglas"])
    json.dump(res, open(os.path.join(OUT, "ejes_pp.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    ok = [r for r in res.values() if "omitida" not in r]
    H = sum(r["cotas_humanas"] for r in ok); R = sum(r["cotas_reglas"] for r in ok); C = sum(r["coinciden"] for r in ok)
    equivalentes = ("coincide con las reglas", "longitud desde otra referencia (cadena)", "Ø acotado sin símbolo (medida transversal)",
                    "profundidad t1 del chavetero (las reglas dan d − t1)", "chavetero por distancia entre centros (las reglas dan la longitud total)",
                    "situación del chavetero por el centro de su extremo (las reglas, por el extremo)", "mitad de un Ø (cota desde el eje)",
                    "Ø acotado como radio (misma información)")
    E = sum(clases[c] for c in equivalentes)
    Rd = sum(r["reglas_coinciden"] for r in ok)    # reglas distintas que el delineante acota igual
    Rc = sum(r["reglas_cubiertas"] for r in ok)    # reglas distintas cubiertas, también de forma equivalente
    md = ["# Referencias externas: piezas de revolución de Precious Plastic frente a las reglas del generador", "",
          "Generado por `scripts/validacion/referencias_ejes.py` (E-039). Geometría leída del STEP (superficies analíticas, "
          "chaflanes, entrecaras y chaveteros); cotas del plano PDF de SolidWorks (el Ø es un trazo, las tolerancias se descartan). "
          "Reglas: R-E2 a R-E6 en ejes; R-B2b/R-B5 y R-C2 a R-C4 en discos y casquillos; R-B4 en taladros. Cada pieza se compara "
          "desde sus dos extremos y se toma la referencia que más cotas explica (R-E3 dice «desde la cara izquierda», que depende "
          "de cómo se dibuje). Emparejamiento por valor (±0,06 mm, o el redondeo de la cota mostrada).", "",
          f"**Piezas comparadas:** {len(ok)} ({', '.join(f'{v} {k}s' for k, v in fams.items())}). **Cotas humanas:** {H}. "
          f"**Cotas que propondrían las reglas:** {R}. **Coinciden:** {C}.", "",
          f"- De lo que acota el delineante, las reglas también lo acotan en un **{100 * C / H:.0f} %**." if H else "",
          f"- De lo que acotarían las reglas, el delineante acota igual el **{100 * Rd / R:.0f} %** de las cotas distintas "
          f"({100 * C / R:.0f} % contando filas, como en E-034) y el **{100 * Rc / R:.0f} %** contando las que da de otra forma "
          f"equivalente (p. ej. el Ø como radio)." if R else "",
          f"- Contando como equivalentes las formas que dan la misma información (cadena, Ø sin símbolo, t1 en lugar de d − t1, "
          f"chavetero por centros, cota desde el eje, Ø dado como radio): **{100 * E / H:.0f} %**." if H else "", "",
          "| Pieza | Familia | Humanas | Reglas | Coinciden | Cotas humanas que las reglas no reproducen |", "|---|---|---|---|---|---|"]
    for n, r in sorted(res.items()):
        if "omitida" in r:
            md.append(f"| {n} | — | — | — | — | omitida: {r['omitida']} |"); continue
        otras = "; ".join(f"{f['cota']} ({f['clase']})" for f in r["humanas"] if f["clase"] != "coincide con las reglas")
        md.append(f"| {n} | {r['familia']} | {r['cotas_humanas']} | {r['cotas_reglas']} | {r['coinciden']} | {otras or '—'} |")
    md += ["", "## Clases de las cotas humanas", "", "| Clase | Cotas |", "|---|---|"]
    md += [f"| {c} | {k} |" for c, k in clases.most_common()]
    md += ["", "## Cotas que las reglas añadirían y el delineante no pone", "", "| Tipo | Cotas |", "|---|---|"]
    md += [f"| {t} | {k} |" for t, k in solo.most_common()]
    open(os.path.join(OUT, "ejes_pp.md"), "w", encoding="utf-8").write("\n".join(l for l in md if l is not None) + "\n")
    print(f"piezas {len(ok)} {dict(fams)}; humanas {H}, reglas {R}, coinciden {C}"
          + (f" ({100 * C / H:.0f} % de lo humano; reglas: {100 * Rd / R:.0f} % distintas, {100 * C / R:.0f} % por filas;"
             f" equivalentes {100 * E / H:.0f} % / {100 * Rc / R:.0f} %)" if H and R else ""))


if __name__ == "__main__":
    main()
