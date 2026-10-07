"""Contrasta la caja de cada modelo medida en Inventor con las cotas de su plano (como en E-033).

Entrada: experiments/referencias_externas/inventor/inspeccion.jsonl (scripts/inventor/referencias_externas.ps1
inspeccionar). Para cada modelo con código de pieza (Precious Plastic) busca el plano PDF con el mismo código, extrae
sus números y comprueba cuántas dimensiones de la caja aparecen como cota (±0,6 mm o ±1 %).

Uso:  python scripts/validacion/pares_inventor.py
Salida: experiments/referencias_externas/inventor/pares.{json,md}
"""
import glob
import json
import os
import re
import sys
from collections import Counter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.validation.inventario_externo import clave_pieza  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "referencias_externas", "inventor")
NUM = re.compile(r"(?<![\w.,])(\d+(?:[.,]\d+)?)(?![\w])")
UNIDADES = {"kMillimeterLengthUnits": "mm", "kInchLengthUnits": "pulgada", "kCentimeterLengthUnits": "cm",
            "kMeterLengthUnits": "m"}


def numeros_pdf(ruta):
    import pymupdf
    vals = []
    for pag in pymupdf.open(ruta):
        for m in NUM.finditer(pag.get_text()):
            try:
                vals.append(float(m.group(1).replace(",", ".")))
            except ValueError:
                pass
    return vals


def coincide(d, vals):
    return any(abs(v - d) <= max(0.6, 0.01 * d) for v in vals)


def planos_por_clave():
    res = {}
    for p in glob.glob(os.path.join(RAIZ, "dataset", "externo", "preciousplastic", "**", "*"), recursive=True):
        if p.lower().endswith(".pdf"):
            k = clave_pieza(p)
            if k and k not in res:
                res[k] = p
    return res


def main():
    filas = [json.loads(l) for l in open(os.path.join(OUT, "inspeccion.jsonl"), encoding="utf-8") if l.strip()]
    planos = planos_por_clave()
    res, resumen = [], Counter()
    for f in filas:
        # Caja ajustada por facetas si existe: RangeBox se infla con las superficies B-spline (husillo: 792,3 × 37 frente a 790 × 29,7)
        r = {"modelo": os.path.relpath(f["ruta"], RAIZ).replace("\\", "/"),
             "unidad": UNIDADES.get(f.get("unidad"), f.get("unidad")),
             "caja_mm": f.get("caja_facetas_mm") or f.get("caja_mm"), "caja_rangebox_mm": f.get("caja_mm"),
             "cuerpos": f.get("cuerpos"), "caras": f.get("caras"), "error": f.get("error")}
        k = clave_pieza(f["ruta"])
        if k and not r["error"]:
            r["clave"] = k
            plano = planos.get(k)
            if plano:
                vals = numeros_pdf(plano)
                caja = sorted(r["caja_mm"] or [], reverse=True)
                ok = [coincide(d, vals) for d in caja]
                r["plano"] = os.path.relpath(plano, RAIZ).replace("\\", "/")
                r["dims_en_plano"] = f"{sum(ok)}/{len(ok)}"
                r["coincide"] = bool(caja) and ok[0] and sum(ok) >= 2
                resumen["coincide" if r["coincide"] else "revisar"] += 1
            else:
                resumen["sin plano"] += 1
        elif r["error"]:
            resumen["error"] += 1
        res.append(r)
    json.dump(res, open(os.path.join(OUT, "pares.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    md = ["# Modelos externos medidos en Inventor", "",
          "Generado por `scripts/validacion/pares_inventor.py` a partir de `inspeccion.jsonl` (Inventor 2027). La caja es la "
          "ajustada a las facetas del sólido (tolerancia 0,1 mm); `RangeBox` se infla con las superficies B-spline. Una pieza "
          "«coincide» si la mayor dimensión de la caja y al menos otra aparecen como cota en su plano (±0,6 mm o ±1 %).", "",
          "Resumen: " + ", ".join(f"{k} {v}" for k, v in sorted(resumen.items())), "",
          "| Modelo | Unidad | Caja (mm) | Cuerpos | Caras | Dims en el plano | Coincide |", "|---|---|---|---|---|---|---|"]
    for r in res:
        caras = ", ".join(f"{k} {v}" for k, v in sorted((r.get("caras") or {}).items(), key=lambda x: -x[1]))
        caja = " × ".join(f"{d:g}" for d in (r["caja_mm"] or [])) if not r["error"] else "error: " + r["error"][:60]
        md.append(f"| {os.path.basename(r['modelo'])} | {r['unidad'] or '—'} | {caja} | {r['cuerpos'] if r['cuerpos'] is not None else '—'} "
                  f"| {caras} | {r.get('dims_en_plano', '—')} | {('sí' if r.get('coincide') else 'revisar') if 'coincide' in r else '—'} |")
    open(os.path.join(OUT, "pares.md"), "w", encoding="utf-8").write("\n".join(md) + "\n")
    print("resumen:", dict(resumen))


if __name__ == "__main__":
    main()
