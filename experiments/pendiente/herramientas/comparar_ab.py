"""A/B de la colocación (E-086, E-090…): mismas semillas, modo producto, mismo control propio. Compara el pieza.json de
cada plano de dos lotes (puntuación del control, errores y posición de cada cota) y lista los planos que cambian.
Uso: python comparar_ab.py <carpeta antes> <carpeta despues>   (cada una con <familia>/<ID>/pieza.json)"""
import glob
import json
import os
import sys
from collections import Counter, defaultdict

A, B = sys.argv[1], sys.argv[2]
fam = defaultdict(Counter)
cambios = []
for f in sorted(glob.glob(os.path.join(B, "*", "*", "pieza.json"))):
    rel = os.path.relpath(f, B)
    fa = os.path.join(A, rel)
    if not os.path.exists(fa):
        continue
    a = json.load(open(fa, encoding="utf-8"))
    b = json.load(open(f, encoding="utf-8"))
    ca, cb = a["control"], b["control"]
    pa = {c["Id"]: (round(c.get("TextoX") or 0, 2), round(c.get("TextoY") or 0, 2)) for c in a["cotas"]}
    pb = {c["Id"]: (round(c.get("TextoX") or 0, 2), round(c.get("TextoY") or 0, 2)) for c in b["cotas"]}
    k = fam[a["familia"]]
    k["planos"] += 1
    k["antes"] += ca["Puntuacion"]
    k["despues"] += cb["Puntuacion"]
    k["err_antes"] += ca["Errores"]
    k["err_despues"] += cb["Errores"]
    k["con_err_antes"] += ca["Errores"] > 0
    k["con_err_despues"] += cb["Errores"] > 0
    k["mejor"] += cb["Puntuacion"] > ca["Puntuacion"]
    k["peor"] += cb["Puntuacion"] < ca["Puntuacion"]
    k["iguales_pos"] += pa == pb
    if pa != pb or ca["Puntuacion"] != cb["Puntuacion"]:
        cambios.append((a["id"], ca["Puntuacion"], cb["Puntuacion"], [i[:90] for i in cb["Incidencias"] if i not in ca["Incidencias"]][:2]))

print("| Familia | Planos | Control antes → después | Errores antes → después | Planos con error | Mejor / igual / peor | Cotas en la misma posición |")
print("|---|---|---|---|---|---|---|")
t = Counter()
for nombre, k in fam.items():
    t.update(k)
    n = k["planos"]
    print(f"| {nombre} | {n} | {k['antes'] / n:.1f} → {k['despues'] / n:.1f} | {k['err_antes']} → {k['err_despues']} | {k['con_err_antes']} → {k['con_err_despues']} | {k['mejor']} / {n - k['mejor'] - k['peor']} / {k['peor']} | {k['iguales_pos']} |")
n = t["planos"]
print(f"| **Total** | {n} | {t['antes'] / n:.1f} → {t['despues'] / n:.1f} | {t['err_antes']} → {t['err_despues']} | {t['con_err_antes']} → {t['con_err_despues']} | {t['mejor']} / {n - t['mejor'] - t['peor']} / {t['peor']} | {t['iguales_pos']} |")
print()
for c in cambios:
    print(*c)
