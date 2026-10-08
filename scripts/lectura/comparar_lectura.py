"""Compara los parámetros leídos (SyntheticGen --leer-eje / --leer-casquillo / --leer-placa) con los verdaderos de cada
pieza sintética (E-051, E-052, E-056, E-059).

Uso:  python scripts/lectura/comparar_lectura.py <lectura.json> [<salida.md>]
Cada pieza leída tiene su pieza.json al lado del .ipt, con los parámetros con los que se generó. Los ajustes (h6, H7) no
están en la geometría y no se comparan; la posición del chavetero solo se compara si la pieza verdadera la fija.
"""
import json
import os
import sys

TOL = 0.01   # mm
CASQUILLO = ("De", "Di", "L", "Dv", "Tv", "Chaflan", "DEngrase", "XEngrase")
BRIDA = ("D", "E", "DAgujero", "DCubo", "HCubo", "N", "DTaladro", "DPrimitivo", "Chaflan", "DCajeado", "ProfCajeado")
PLACA = ("L", "W", "T", "Nx", "Mx", "Px", "My", "DTaladro", "DCentral", "CajeraL", "CajeraW", "CajeraProf", "RadioEsquina", "CajeraRadio")


def igual(a, b):
    return abs(float(a) - float(b)) <= TOL


def comparar_eje(leido, verdad):
    difs = []
    tl, tv = leido["Tramos"], verdad["Tramos"]
    if len(tl) != len(tv):
        difs.append(f"tramos: {len(tl)} leídos, {len(tv)} reales")
    else:
        for i, (a, b) in enumerate(zip(tl, tv)):
            if not (igual(a["D"], b["D"]) and igual(a["L"], b["L"])):
                difs.append(f"tramo {i + 1}: Ø{a['D']}×{a['L']} leído, Ø{b['D']}×{b['L']} real")
    for k in ("Chaflan", "Redondeo"):
        if not igual(leido[k], verdad[k]):
            difs.append(f"{k}: {leido[k]} leído, {verdad[k]} real")
    for k, campos in (("Chavetero", ("Tramo", "B", "T1", "Largo")), ("Ranura", ("Tramo", "X", "D2", "M"))):
        a, b = leido.get(k), verdad.get(k)
        if (a is None) != (b is None):
            difs.append(f"{k}: {'leído' if a else 'no leído'}, {'existe' if b else 'no existe'}")
        elif a and b and not all(igual(a[c], b[c]) for c in campos):
            difs.append(f"{k}: {a} leído, {b} real")
    if (leido.get("Rosca") or None) != (verdad.get("Rosca") or None):
        difs.append(f"Rosca: {leido.get('Rosca')} leída, {verdad.get('Rosca')} real")
    return difs


def comparar_casquillo(leido, verdad):
    difs = []
    for k in CASQUILLO:
        a, b = leido.get(k), verdad.get(k)
        if (a is None) != (b is None) or (a is not None and not igual(a, b)):
            difs.append(f"{k}: {a} leído, {b} real")
    return difs


def comparar_placa(leido, verdad):
    if verdad.get("Taladros") is not None:
        return comparar_placa_general(leido, verdad)
    difs = comparar_casquillo_campos(leido, verdad, PLACA)
    if (leido.get("Rosca") or None) != (verdad.get("Rosca") or None):
        difs.append(f"Rosca: {leido.get('Rosca')} leída, {verdad.get('Rosca')} real")
    return difs


def comparar_placa_general(leido, verdad):
    """Placa general (E-060): el contorno y los elementos comunes, y los taladros como conjunto (posición, Ø y rosca)."""
    comunes = ("L", "W", "T", "DCentral", "CajeraL", "CajeraW", "CajeraProf", "RadioEsquina", "CajeraRadio")
    difs = comparar_casquillo_campos(leido, verdad, comunes)
    if leido.get("Taladros") is None:
        return difs + ["Taladros: leída como rejilla, real general"]
    def clave(h):
        return (round(float(h["X"]), 1), round(float(h["Y"]), 1))
    lt = {clave(h): h for h in leido["Taladros"]}
    vt = {clave(h): h for h in verdad["Taladros"]}
    for k in sorted(set(vt) - set(lt)):
        difs.append(f"taladro en {k} no leído")
    for k in sorted(set(lt) - set(vt)):
        difs.append(f"taladro en {k} leído de más")
    for k in sorted(set(lt) & set(vt)):
        a, b = lt[k], vt[k]
        if not igual(a["D"], b["D"]) or (a.get("Rosca") or None) != (b.get("Rosca") or None):
            difs.append(f"taladro en {k}: Ø{a['D']} {a.get('Rosca') or ''} leído, Ø{b['D']} {b.get('Rosca') or ''} real")
    return difs


ESCUADRA = ("Lh", "Lv", "T", "B", "Ri", "DTaladro")


def comparar_escuadra(leido, verdad):
    difs = comparar_casquillo_campos(leido, verdad, ESCUADRA)
    for k in ("XsHorizontal", "YsVertical", "Zs"):
        a, b = sorted(leido.get(k) or []), sorted(verdad.get(k) or [])
        if len(a) != len(b) or any(not igual(x, y) for x, y in zip(a, b)):
            difs.append(f"{k}: {a} leído, {b} real")
    return difs


def comparar_brida(leido, verdad):
    difs = comparar_casquillo_campos(leido, verdad, BRIDA)
    # El ángulo del primer taladro solo importa módulo el paso: el mismo juego de taladros admite varios «primeros».
    paso = 360 / verdad["N"]
    d = (float(leido["AnguloInicial"]) - float(verdad["AnguloInicial"])) % paso
    if min(d, paso - d) > 0.01:
        difs.append(f"AnguloInicial: {leido['AnguloInicial']} leído, {verdad['AnguloInicial']} real")
    return difs


def comparar_casquillo_campos(leido, verdad, campos):
    difs = []
    for k in campos:
        a, b = leido.get(k), verdad.get(k)
        if (a is None) != (b is None) or (a is not None and not igual(a, b)):
            difs.append(f"{k}: {a} leído, {b} real")
    return difs


def main():
    lectura = json.load(open(sys.argv[1], encoding="utf-8"))
    salida = sys.argv[2] if len(sys.argv) > 2 else None
    filas, exactas, familia = [], 0, "?"
    for r in lectura:
        pid = os.path.splitext(os.path.basename(r["archivo"]))[0]
        meta = os.path.join(os.path.dirname(r["archivo"]), "pieza.json")
        if "error" in r or not r.get("parametros") or not os.path.exists(meta):
            filas.append((pid, ["no leída: " + "; ".join(r.get("no_reconocido") or [r.get("error", "?")])]))
            continue
        verdad = json.load(open(meta, encoding="utf-8"))["parametros"]
        if "Tramos" in verdad:
            familia, difs = "ejes", comparar_eje(r["parametros"], verdad)
        elif "XsHorizontal" in verdad:
            familia, difs = "escuadras", comparar_escuadra(r["parametros"], verdad)
        elif "DPrimitivo" in verdad:
            familia, difs = "bridas", comparar_brida(r["parametros"], verdad)
        elif "Nx" in verdad:
            familia, difs = "placas", comparar_placa(r["parametros"], verdad)
        else:
            familia, difs = "casquillos", comparar_casquillo(r["parametros"], verdad)
        difs += [f"no reconocido: {x}" for x in r.get("no_reconocido") or []]
        exactas += not difs
        filas.append((pid, difs))
    md = [f"# Lectura de {familia} sintéticas (E-051 a E-062)", "",
          f"Piezas: {len(filas)}. Lectura exacta (±{TOL} mm; sin los ajustes, que no están en la geometría): **{exactas}**.", ""]
    md += [f"- **{pid}:** " + "; ".join(difs) for pid, difs in filas if difs]
    texto = "\n".join(md) + "\n"
    if salida:
        open(salida, "w", encoding="utf-8", newline="\n").write(texto)
    print(texto)


if __name__ == "__main__":
    main()
