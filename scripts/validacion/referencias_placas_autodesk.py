"""Compara las placas MECANIZADAS de los Inventor Sample Files (Autodesk) con las reglas de placas del generador
(R-P2, R-P3, R-P5, R-P6, R-P7). Completa E-040, donde Precious Plastic solo tenía 3 placas mecanizadas.

Entradas (generadas con Inventor abierto, scripts/inventor/referencias_externas.ps1):
  - experiments/referencias_externas/inventor/autodesk/cotas.jsonl  (modo «cotas»: cotas del .idw y tablas de taladros)
  - <carpeta_step>: copias STEP temporales de las piezas (modo «exportar»), fuera del proyecto
Uso:  python scripts/validacion/referencias_placas_autodesk.py <carpeta_step>
Salida: detalle por pieza en experiments/referencias_externas/inventor/autodesk/placas_adsk.{json,md} (solo local: las
condiciones de Autodesk no permiten redistribuir información derivada) y el agregado en
experiments/referencias_externas/placas_autodesk_resumen.md.
"""
import json
import ntpath
import os
import re
import sys
from collections import Counter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.validation.referencias_externas import CotaHumana  # noqa: E402
from drawing_ai.validation.referencias_placas import comparar_placa, geometria_placa  # noqa: E402

LOCAL = os.path.join(RAIZ, "experiments", "referencias_externas", "inventor", "autodesk")
SIMBOLO = {"lineal": "", "coordenada": "", "diametro": "Ø", "radio": "R"}
NUM = re.compile(r"\d+(?:[.,]\d+)?")


def humanas_de(d):
    out = []
    for c in d.get("cotas", []):
        t = c["texto"].strip()
        if c["tipo"] not in SIMBOLO or (t.startswith("(") and t.endswith(")")):   # angulares y cotas de referencia
            continue
        out.append(CotaHumana(round(c["valor"], 3), SIMBOLO[c["tipo"]], t, ()))
    for fila in d.get("tablas_taladros", []):
        for col in ("XDIM", "YDIM"):
            if fila.get(col) and abs(float(fila[col].replace(",", "."))) > 0.01:   # sin el origen de la tabla (0, 0)
                out.append(CotaHumana(float(fila[col].replace(",", ".")), "", f"{fila.get('HOLE', '')} {col} {fila[col]}", ()))
        # descripción: «n8,80 THRUv n15 x 9» → Ø8,8 (la «n» es el Ø en la fuente de símbolos)
        desc = fila.get("DESCRIPTION", "")
        m = re.match(r"\s*n\s*(\d+(?:[.,]\d+)?)", desc)
        if m:
            out.append(CotaHumana(float(m.group(1).replace(",", ".")), "Ø", f"{fila.get('HOLE', '')} Ø{m.group(1)}", ()))
    return out


def main(carpeta_step):
    filas = [json.loads(l) for l in open(os.path.join(LOCAL, "cotas.jsonl"), encoding="utf-8") if l.strip()]
    res, clases, solo = {}, Counter(), Counter()
    for d in filas:
        nombre = ntpath.basename(d["ruta"])[:-4]
        step = os.path.join(carpeta_step, nombre + ".stp")
        if not os.path.exists(step):
            res[nombre] = {"omitida": "sin STEP exportado"}; continue
        gp = geometria_placa(open(step, encoding="latin-1").read())
        humanas = humanas_de(d)
        r = comparar_placa(gp, humanas)
        r.update({"esquina": list(r["esquina"]), "L": gp.largo, "W": gp.ancho, "t": gp.espesor, "taladros": len(gp.taladros)})
        res[nombre] = r
        clases.update(f["clase"] for f in r["humanas"])
        solo.update(s["tipo"] for s in r["solo_reglas"])
    os.makedirs(LOCAL, exist_ok=True)
    json.dump(res, open(os.path.join(LOCAL, "placas_adsk.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    ok = [r for r in res.values() if "omitida" not in r]
    H = sum(r["cotas_humanas"] for r in ok); R = sum(r["cotas_reglas"] for r in ok); C = sum(r["coinciden"] for r in ok)
    Rd = sum(r["reglas_coinciden"] for r in ok); Rc = sum(r["reglas_cubiertas"] for r in ok)
    eq = ("coincide con las reglas", "distancia entre taladros (cadena)", "situación desde otro canto",
          "Ø acotado como radio (misma información)", "Ø acotado sin símbolo (medida transversal)",
          "situación desde el centro (eje de simetría)", "situación de una ventana o coliso por su centro")
    E = sum(clases[c] for c in eq)
    det = ["# Placas mecanizadas de Autodesk frente a las reglas (detalle local, no se publica)", "",
           "| Pieza | L × W × t | Taladros | Humanas | Reglas | Coinciden | Otras |", "|---|---|---|---|---|---|---|"]
    for n, r in sorted(res.items()):
        if "omitida" in r:
            det.append(f"| {n} | — | — | — | — | — | {r['omitida']} |"); continue
        otras = "; ".join(f"{f['cota']} ({f['clase']})" for f in r["humanas"] if f["clase"] != "coincide con las reglas")
        det.append(f"| {n} | {r['L']:g} × {r['W']:g} × {r['t']:g} | {r['taladros']} | {r['cotas_humanas']} | {r['cotas_reglas']} | {r['coinciden']} | {otras or '—'} |")
    open(os.path.join(LOCAL, "placas_adsk.md"), "w", encoding="utf-8").write("\n".join(det) + "\n")
    agr = ["# Placas mecanizadas de los Inventor Sample Files frente a las reglas del generador (agregado)", "",
           "Generado por `scripts/validacion/referencias_placas_autodesk.py` (E-041). Solo resultados agregados: las condiciones "
           "de Autodesk no permiten redistribuir sus materiales ni la información derivada (el detalle queda en local).", "",
           f"**Placas:** {len(ok)} (mecanizadas, con plano nativo .idw). **Cotas humanas:** {H} (cotas del plano y filas de la "
           f"tabla de taladros; sin las de referencia). **Cotas de las reglas:** {R}. **Coinciden:** {C}.", "",
           f"- Lo que acota el delineante y reproducen las reglas: **{100 * C / H:.0f} %** ({100 * E / H:.0f} % con formas equivalentes)." if H else "",
           f"- Reglas distintas que el delineante acota igual: **{100 * Rd / R:.0f} %** ({100 * C / R:.0f} % por filas; "
           f"{100 * Rc / R:.0f} % con formas equivalentes)." if R else "", "",
           "| Clase de las cotas humanas | Cotas |", "|---|---|"] + [f"| {c} | {k} |" for c, k in clases.most_common()] + \
          ["", "| Cotas que las reglas añadirían y el delineante no pone | Cotas |", "|---|---|"] + [f"| {t} | {k} |" for t, k in solo.most_common()]
    open(os.path.join(RAIZ, "experiments", "referencias_externas", "placas_autodesk_resumen.md"), "w", encoding="utf-8").write("\n".join(agr) + "\n")
    print(f"placas {len(ok)}: humanas {H}, reglas {R}, coinciden {C}"
          + (f" ({100 * C / H:.0f} % de lo humano, {100 * E / H:.0f} % con equivalentes; reglas distintas {100 * Rd / R:.0f} %, "
             f"por filas {100 * C / R:.0f} %, con equivalentes {100 * Rc / R:.0f} %)" if H and R else ""))
    for n, r in sorted(res.items()):
        if "omitida" not in r:
            print(f"  {n}: L×W×t {r['L']}×{r['W']}×{r['t']}, taladros {r['taladros']}, {r['coinciden']}/{r['cotas_humanas']} (reglas {r['cotas_reglas']})")


if __name__ == "__main__":
    main(sys.argv[1])
