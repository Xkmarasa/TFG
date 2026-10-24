"""Resumen de la detección de familia en las piezas de los conjuntos de prueba con licencia comercial (E-111).

Lee las salidas de `SyntheticGen --detectar` (output/conjuntos/deteccion/*.json) y, si existen, los inventarios de los
conjuntos (output/conjuntos/*.json de scripts/inventor/conjunto.ps1). Por conjunto: piezas, piezas con familia,
reconocidas por completo (sin elementos sin reconocer) y reparto por familias. En las máquinas Pro de Precious Plastic
cuenta aparte sus piezas propias (prefijos SHRPRO, EXTPRO y SPR), las únicas de uso comercial.

Uso:  python scripts/lectura/resumen_conjuntos.py [carpeta_deteccion] [salida.md]
"""
import collections
import glob
import json
import ntpath
import os
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PROPIAS = ("SHRPRO", "EXTPRO", "SPR-")


def resumen(archivo):
    datos = json.load(open(archivo, encoding="utf-8"))
    nombre = os.path.splitext(os.path.basename(archivo))[0]
    filas = []
    for subconjunto, filtro in ((nombre, lambda p: True),
                                (nombre + " (piezas propias)", lambda p: ntpath.basename(p["archivo"]).upper().startswith(PROPIAS))):
        sel = [p for p in datos if filtro(p)]
        if not sel or (subconjunto != nombre and len(sel) == len(datos)):
            continue
        fams = collections.Counter(p.get("familia") for p in sel if p.get("familia"))
        completas = [p for p in sel if p.get("familia") and p.get("no_reconocidos") == 0]
        errores = sum(1 for p in sel if "error" in p)
        filas.append({
            "caso": subconjunto, "piezas": len(sel), "con_familia": sum(fams.values()), "completas": len(completas),
            "errores": errores, "familias": dict(fams.most_common()),
            "completas_nombres": sorted(ntpath.basename(p["archivo"]) for p in completas),
        })
    return filas


def main():
    carpeta = sys.argv[1] if len(sys.argv) > 1 else os.path.join(RAIZ, "output", "conjuntos", "deteccion")
    salida = sys.argv[2] if len(sys.argv) > 2 else os.path.join(RAIZ, "output", "conjuntos", "deteccion", "resumen.md")
    filas = [f for a in sorted(glob.glob(os.path.join(carpeta, "*.json"))) for f in resumen(a)]
    md = ["# Detección de familia en los conjuntos de prueba (E-111)", "",
          "| Conjunto | Piezas | Con familia | Reconocidas por completo | Errores al abrir | Familias |",
          "|---|---|---|---|---|---|"]
    for f in filas:
        md.append(f"| {f['caso']} | {f['piezas']} | {f['con_familia']} | {f['completas']} | {f['errores']} | "
                  + ", ".join(f"{k} {v}" for k, v in f["familias"].items()) + " |")
    planos = os.path.join(os.path.dirname(carpeta), "planos")
    if os.path.isdir(planos):
        md += ["", "## Planos automáticos de las piezas reconocidas por completo (`--plano-auto`, ejecutable del producto)", "",
               "| Conjunto | Planos | ok / incompleto / otro | Control medio | Errores | Avisos | Cotas | Segundos por plano |",
               "|---|---|---|---|---|---|---|---|"]
        total = collections.Counter()
        for caso in sorted(os.listdir(planos)):
            piezas = [json.load(open(p, encoding="utf-8")) for p in glob.glob(os.path.join(planos, caso, "*", "*", "pieza.json"))]
            if not piezas:
                continue
            est = collections.Counter(p.get("estado") for p in piezas)
            ctl = [p["control"]["Puntuacion"] for p in piezas if p.get("control")]
            err = sum(p["control"]["Errores"] for p in piezas if p.get("control"))
            avi = sum(p["control"]["Avisos"] for p in piezas if p.get("control"))
            cot = sum(p.get("n_cotas", 0) for p in piezas)
            seg = [p["segundos"] for p in piezas if p.get("segundos")]
            md.append(f"| {caso} | {len(piezas)} | {est.get('ok', 0)} / {est.get('incompleto', 0)} / {len(piezas) - est.get('ok', 0) - est.get('incompleto', 0)} | "
                      f"{sum(ctl) / len(ctl):.1f} | {err} | {avi} | {cot} | {sum(seg) / len(seg):.1f} |")
            total.update({"planos": len(piezas), "ok": est.get("ok", 0), "err": err, "avi": avi, "cot": cot, "ctl": sum(ctl), "nctl": len(ctl)})
        if total["planos"]:
            md.append(f"| **Total** | {total['planos']} | {total['ok']} ok | {total['ctl'] / total['nctl']:.1f} | {total['err']} | {total['avi']} | {total['cot']} | |")
    md += ["", "## Piezas reconocidas por completo", ""]
    for f in filas:
        if f["completas_nombres"]:
            md.append(f"- **{f['caso']}:** " + "; ".join(f["completas_nombres"]))
    texto = "\n".join(md) + "\n"
    open(salida, "w", encoding="utf-8", newline="\n").write(texto)
    sys.stdout.reconfigure(encoding="utf-8")
    print(texto)


if __name__ == "__main__":
    main()
