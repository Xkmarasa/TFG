"""Comprobación de COMPLETITUD de los planos sintéticos (especificación de acotación §50, §53, §88).

Para cada pieza, deriva de sus parámetros (el modelo 3D) la lista de «intenciones» que el plano debe definir
(tamaño y posición de cada feature, dimensiones generales, ajustes, roscas, rugosidades funcionales) y comprueba
que cada una tiene al menos una cota en `pieza.json` cuya feature la cubra. Lo que falte se marca como
MissingFunctionalDimension (si es P0) o MissingDimension.

Es una comprobación INDEPENDIENTE del generador: el emparejamiento se hace por el valor esperado y el texto de la
feature, no por los identificadores de cota que asigna el propio generador.

Salida: dataset/synthetic/COMPLETITUD.md (+ completitud.csv con una fila por intención).
Uso: .venv\\Scripts\\python scripts\\verificacion\\completitud.py
"""
import csv
import json
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
DATASET = RAIZ / "dataset" / "synthetic"
TOL = 0.01


def intenciones(fam, q):
    """(intención, prioridad, predicado sobre una cota). El predicado mira valor y texto de la feature."""
    I = []
    def req(nombre, prio, valor=None, contiene=(), tipo=None):
        def pred(c):
            f = c["Feature"].lower()
            if valor is not None and (c["ValorEsperadoMm"] is None or abs(c["ValorEsperadoMm"] - valor) > TOL):
                return False
            if tipo and c["Tipo"] != tipo:
                return False
            return all(t in f for t in contiene)
        I.append((nombre, prio, pred))

    if fam == "ejes":
        x = 0
        for i, t in enumerate(q["Tramos"]):
            roscado = q.get("Rosca") and i == len(q["Tramos"]) - 1
            req(f"tramo {i+1}: {'rosca' if roscado else 'Ø'}{t['D']:g}", "P0" if i == q["TramoAjuste"] or roscado else "P1",
                t["D"], (f"tramo {i+1}",))
            x += t["L"]
            req(f"tramo {i+1}: situación del extremo x={x:g}", "P1", x)
        if q["Chaflan"]:
            req("chaflanes de los extremos", "P1", q["Chaflan"], ("chaflán",))
        if len(q["Tramos"]) > 1:
            req("radios de acuerdo", "P1", q["Redondeo"], ("redondeo",))
        if q.get("Chavetero"):
            ch = q["Chavetero"]
            req("chavetero: longitud", "P0", ch["Largo"], ("chavetero",))
            req("chavetero: ancho b", "P0", ch["B"], ("chavetero",))
            req("chavetero: profundidad (d − t1)", "P0", q["Tramos"][ch["Tramo"]]["D"] - ch["T1"], ("chavetero",))
            req("chavetero: situación", "P0", None, ("chavetero (situación)",))
        if q.get("Ranura"):
            r = q["Ranura"]
            req("ranura DIN 471: situación", "P0", r["X"])
            req("ranura DIN 471: ancho m", "P0", r["M"], ("ranura",))
            req("ranura DIN 471: Ø de fondo d2", "P0", r["D2"], ("ranura",))
        req("rugosidad del asiento h6", "P0", 0.8, ("asiento",), "rugosidad")
    elif fam == "bridas":
        req("Ø exterior", "P1", q["D"], ("exterior",))
        req("agujero central H7", "P0", q["DAgujero"], ("agujero central",))
        req("espesor del disco", "P1", q["E"], ("espesor",))
        if q.get("DCubo"):
            req("Ø del cubo", "P1", q["DCubo"], ("cubo",))
            req("altura total (disco + cubo)", "P1", q["E"] + q["HCubo"], ("altura",))
        req("Ø primitivo del patrón", "P0", q["DPrimitivo"], ("primitiva",))
        req("nota de taladros (N× Ø)", "P0", q["DTaladro"], ("taladros",), "nota")
        req("chaflán exterior", "P1", q["Chaflan"], ("chaflán",))
        req("rugosidad del agujero H7", "P0", 1.6, ("agujero",), "rugosidad")
    elif fam == "casquillos":
        req("longitud total", "P1", q["L"], ("longitud",))
        req("Ø exterior", "P1", q["De"], ("exterior",))
        req("Ø interior H7", "P0", q["Di"], ("agujero",))
        if q.get("Dv"):
            req("Ø de valona", "P1", q["Dv"], ("valona",))
            req("espesor de valona", "P1", q["Tv"], ("valona",))
        req("chaflanes", "P1", q["Chaflan"], ("chaflan",))
        if q.get("DEngrase"):
            req("taladro de engrase: Ø", "P0", q["DEngrase"], ("engrase",))
            req("taladro de engrase: situación", "P0", q["XEngrase"], ("engrase",))
        req("rugosidad del agujero", "P0", 0.8, ("agujero",), "rugosidad")
    elif fam == "placas":
        req("longitud L", "P1", q["L"], ("longitud",))
        req("anchura W", "P1", q["W"], ("anchura",))
        req("espesor", "P1", q["T"], ("espesor",))
        for x in sorted(set(q["Xs"])):
            req(f"columna de taladros x={x:g}", "P0", x, ("columna",))  # también vale la línea de centros común (R-P2b)
        for y in sorted(set(q["Ys"])):
            req(f"fila de taladros y={y:g}", "P0", y, ("fila",))
        req("nota de taladros (N× Ø / M)", "P0", q["DTaladro"], ("taladros",), "nota")
        if q.get("DCentral"):
            req("agujero central: Ø H7", "P0", q["DCentral"], ("agujero central (ajuste)",))
            req("agujero central: situación X", "P0", q["L"] / 2, ("centro",))
            req("agujero central: situación Y", "P0", q["W"] / 2, ("centro",))
            req("rugosidad del agujero central", "P0", 1.6, ("agujero",), "rugosidad")
        if q.get("CajeraL"):
            req("cajera: largo", "P1", q["CajeraL"], ("cajera (largo)",))
            req("cajera: ancho", "P1", q["CajeraW"], ("cajera (ancho)",))
            req("cajera: profundidad", "P1", q["CajeraProf"], ("cajera (profundidad)",))
            req("cajera: situación X", "P1", q["L"] / 2 - q["CajeraL"] / 2, ("cajera",))
            req("cajera: situación Y", "P1", q["W"] / 2 - q["CajeraW"] / 2, ("cajera",))
            if q.get("CajeraRadio"):
                req("cajera: radios interiores", "P1", q["CajeraRadio"], ("cajera",))
        if q.get("RadioEsquina"):
            req("radios de esquina", "P1", q["RadioEsquina"], ("esquina",))
    elif fam == "escuadras":
        req("longitud del ala horizontal", "P1", q["Lh"], ("ala horizontal",))
        req("altura del ala vertical", "P1", q["Lv"], ("ala vertical",))
        req("espesor", "P1", q["T"], ("espesor",))
        req("anchura B", "P1", q["B"], ("anchura",))
        if q.get("Ri"):
            req("radio interior", "P1", q["Ri"], ("radio interior",))
        for x in sorted(set(q["XsHorizontal"])):
            req(f"taladro ala horizontal x={x:g}", "P0", x, ("ala horizontal (situación x)",))
        for y in sorted(set(q["YsVertical"])):
            req(f"taladro ala vertical y={y:g}", "P0", y, ("ala vertical (situación y)",))
        for z in sorted(set(q["Zs"])):
            req(f"taladros: situación z={z:g}", "P0", z, ("situación z",))
        req("nota de taladros del ala horizontal", "P0", q["DTaladro"], ("ala horizontal",), "nota")
        req("nota de taladros del ala vertical", "P0", q["DTaladro"], ("ala vertical",), "nota")
    req("rugosidad general", "P3", 3.2, ("resto",), "rugosidad")
    return I


def main():
    filas, resumen = [], {}
    for meta in sorted(DATASET.glob("*/*/pieza.json")):
        if "OldVersions" in meta.parts:
            continue
        d = json.loads(meta.read_text(encoding="utf-8"))
        fam = meta.parent.parent.name
        cotas = d.get("cotas") or []
        r = resumen.setdefault(fam, {"planos": 0, "completos": 0, "intenciones": 0, "faltan": 0, "faltan_p0": 0, "ejemplos": []})
        r["planos"] += 1
        faltan = 0
        for nombre, prio, pred in intenciones(fam, d["parametros"]):
            ok = any(pred(c) for c in cotas)
            r["intenciones"] += 1
            if not ok:
                faltan += 1
                r["faltan"] += 1
                r["faltan_p0"] += prio == "P0"
                if len(r["ejemplos"]) < 8:
                    r["ejemplos"].append(f"{d['id']}: {nombre} ({prio})")
            filas.append([d["id"], fam, nombre, prio, "sí" if ok else ("MissingFunctionalDimension" if prio == "P0" else "MissingDimension")])
        r["completos"] += faltan == 0

    with open(DATASET / "completitud.csv", "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f, delimiter=";")
        w.writerow(["plano", "familia", "intencion", "prioridad", "cubierta"])
        w.writerows(filas)

    L = ["# Completitud de los planos sintéticos", "",
         "Intenciones derivadas del modelo (parámetros de cada pieza) frente a las cotas de `pieza.json` "
         "(especificación §50, §53 y §88). Detalle por intención en `completitud.csv`.", "",
         "| Familia | Planos | Planos completos | Intenciones | Sin cubrir | Sin cubrir P0 |", "|---|---|---|---|---|---|"]
    tot = [0] * 5
    for fam, r in sorted(resumen.items()):
        L.append(f"| {fam} | {r['planos']} | {r['completos']} | {r['intenciones']} | {r['faltan']} | {r['faltan_p0']} |")
        for i, k in enumerate(["planos", "completos", "intenciones", "faltan", "faltan_p0"]):
            tot[i] += r[k]
    L.append(f"| **Total** | **{tot[0]}** | **{tot[1]}** | **{tot[2]}** | **{tot[3]}** | **{tot[4]}** |")
    for fam, r in sorted(resumen.items()):
        if r["ejemplos"]:
            L += ["", f"**{fam}**, ejemplos sin cubrir:", ""] + [f"- {e}" for e in r["ejemplos"]]
    (DATASET / "COMPLETITUD.md").write_text("\n".join(L) + "\n", encoding="utf-8")
    print("\n".join(L))


if __name__ == "__main__":
    main()
