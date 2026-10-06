"""Compara los planos de fabricante de dataset/externo con lo que acotarían las reglas del generador.

Uso:  python scripts/validacion/referencias_externas.py
Salida: experiments/referencias_externas/resultados.{json,md}
"""
import glob
import io
import json
import os
import sys
from collections import Counter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.validation.referencias_externas import comparar, cotas_pdf, geometria_step  # noqa: E402

EXT = os.path.join(RAIZ, "dataset", "externo")
OUT = os.path.join(RAIZ, "experiments", "referencias_externas")


def piezas():
    for d in sorted([p for p in glob.glob(os.path.join(EXT, "leister", "*")) if os.path.isdir(p)] + [os.path.join(EXT, "traceparts", "LEISTER-125316")]):
        stp = glob.glob(os.path.join(d, "*.stp"))
        pdf = [p for p in glob.glob(os.path.join(d, "*.pdf")) if ("_2D" in p or "Flange connection" in p) and "(1)" not in p]
        nombre = "LEISTER-" + os.path.basename(d).replace("LEISTER-", "").replace("125316", "125.316")
        if stp and pdf:
            yield nombre, stp[0], pdf[0]
        else:
            yield nombre, None, None


def main():
    os.makedirs(OUT, exist_ok=True)
    res, clases, solo = {}, Counter(), Counter()
    for nombre, stp, pdf in piezas():
        if not stp:
            res[nombre] = {"omitida": "falta el STEP o el PDF 2D"}
            continue
        g = geometria_step(io.open(stp, encoding="latin-1").read())
        r = comparar(g, cotas_pdf(pdf))
        r["geometria"] = {"longitud": g.longitud, "diametros": [[D, l] for D, l, _ in g.diametros],
                          "taladros": [list(t) for t in g.taladros], "conos": [[a, b] for a, b, _ in g.conos]}
        res[nombre] = r
        clases.update(f["clase"] for f in r["humanas"])
        solo.update(x["tipo"] for x in r["solo_reglas"])
    io.open(os.path.join(OUT, "resultados.json"), "w", encoding="utf-8").write(json.dumps(res, ensure_ascii=False, indent=1))

    ok = {k: v for k, v in res.items() if "omitida" not in v}
    nh = sum(v["cotas_humanas"] for v in ok.values()); nr = sum(v["cotas_reglas"] for v in ok.values())
    nc = sum(v["coinciden"] for v in ok.values())
    ne = nc + clases["Ø acotado sin símbolo (medida transversal)"] + clases["longitud desde otra referencia (cadena)"]
    L = ["# Referencias externas: planos de Leister frente a las reglas del generador", "",
         "Generado por `scripts/validacion/referencias_externas.py`. Geometría leída del STEP; cotas humanas extraídas del PDF vectorial; "
         "cotas de las reglas según R-B2b/R-C2 (Ø coaxiales), R-B4 (taladros) y R-B5/R-C3 (longitudes desde una cara de referencia). "
         "El emparejamiento es por valor (±0,06 mm).", "",
         f"**Piezas comparadas:** {len(ok)}. **Cotas humanas:** {nh}. **Cotas que propondrían las reglas:** {nr}. **Coinciden:** {nc}.", "",
         f"- De lo que acota el delineante, las reglas también lo acotan en un **{nc / nh:.0%}**.",
         f"- De lo que acotarían las reglas, el delineante lo acota en un **{nc / nr:.0%}**.",
         f"- Contando como equivalentes los Ø escritos sin símbolo y las longitudes desde otra cara (misma información): **{ne / nh:.0%}**.", "",
         "| Pieza | Humanas | Reglas | Coinciden | Humanas que las reglas no reproducen |", "|---|---|---|---|---|"]
    for k, v in res.items():
        if "omitida" in v:
            L.append(f"| {k} | — | — | — | omitida: {v['omitida']} |"); continue
        otras = "; ".join(f"{f['cota']} ({f['clase']})" for f in v["humanas"] if f["clase"] != "coincide con las reglas") or "—"
        L.append(f"| {k} | {v['cotas_humanas']} | {v['cotas_reglas']} | {v['coinciden']} | {otras} |")
    L += ["", "## Clases de las cotas humanas", "", "| Clase | Cotas |", "|---|---|"] + [f"| {c} | {n} |" for c, n in clases.most_common()]
    L += ["", "## Cotas que las reglas añadirían y el delineante no pone", "", "| Tipo | Cotas |", "|---|---|"] + [f"| {c} | {n} |" for c, n in solo.most_common()]
    io.open(os.path.join(OUT, "resultados.md"), "w", encoding="utf-8").write("\n".join(L) + "\n")
    print("\n".join(L))


if __name__ == "__main__":
    main()
