"""Las piezas del NIST (MBD: modelo con PMI semántica, sin plano ortográfico) frente a las reglas del generador.

Para cada pieza se lee la PMI semántica del STEP AP242 (cotas de tamaño y de situación, tolerancias geométricas, datums)
y se comprueba qué elemento de la geometría mide cada cota:
  - Ø o radio de un cilindro (lo acotan todas las familias del generador: R-P3, R-B4, R-E2, R-C2);
  - distancia entre dos planos paralelos, entre un eje y un plano o entre dos ejes (R-P2, R-E3, R-B5: situaciones y
    longitudes desde una cara de referencia).
Uso:  python scripts/validacion/referencias_nist.py
Salida: experiments/referencias_externas/nist_pmi.{json,md}
"""
import glob
import itertools
import json
import re
import os
import sys
from collections import Counter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.validation.inventario_externo import unidad_step  # noqa: E402
from drawing_ai.validation.referencias_ejes import PASO_GRUESO  # noqa: E402
from drawing_ai.validation.referencias_externas import _dist_recta, _dot, _norm, _sub, _unit, superficies_step  # noqa: E402
from drawing_ai.validation.referencias_ejes import comparar_eje, familia, fraccion_libre, geometria_eje, grado_revolucion  # noqa: E402
from drawing_ai.validation.referencias_placas import comparar_placa, geometria_placa  # noqa: E402
from drawing_ai.validation.referencias_pmi import cotas_pmi, humanas_pmi, resumen_pmi  # noqa: E402
sys.path.insert(0, os.path.dirname(__file__))
from referencias_placas import es_placa  # noqa: E402

OUT = os.path.join(RAIZ, "experiments", "referencias_externas")
TOL = 0.06
_TORO = re.compile(r"TOROIDAL_SURFACE\s*\(\s*'[^']*'\s*,\s*#\d+\s*,\s*([-+0-9.Ee]+)\s*,\s*([-+0-9.Ee]+)\s*\)")


def _circulo(a, b, c):
    """Diámetro de la circunferencia por tres puntos (None si están alineados)."""
    ab, ac, bc = _norm(_sub(b, a)), _norm(_sub(c, a)), _norm(_sub(c, b))
    s = (ab + ac + bc) / 2
    area2 = max(s * (s - ab) * (s - ac) * (s - bc), 0.0)
    return None if area2 < 1e-9 else ab * ac * bc / (2 * area2 ** 0.5)


def diametros_patron(cils, f):
    """Ø de las circunferencias de taladros (PCD): ≥3 ejes paralelos de igual radio sobre una misma circunferencia."""
    grupos = {}
    for c in cils:
        d = _unit(c.eje)
        k = next((g for g in grupos if abs(g[0] - c.radio) < 1e-4 and abs(abs(_dot(g[1], d)) - 1) < 1e-4), (c.radio, d))
        o = tuple(oi - _dot(c.origen, d) * di for oi, di in zip(c.origen, d))      # proyección del eje
        if all(_norm(_sub(o, q)) > 1e-4 for q in grupos.get(k, [])):
            grupos.setdefault(k, []).append(o)
    out = set()
    for pts in grupos.values():
        if not 3 <= len(pts) <= 24:
            continue
        for a, b, c in itertools.combinations(pts, 3):
            D = _circulo(a, b, c)
            if D:
                out.add(round(D * f, 3))
    return out


def candidatos(texto):
    """Valores geométricos que una cota puede medir (mm)."""
    f = {"pulgada": 25.4, "m": 1000.0}.get(unidad_step(texto), 1.0)
    caras = superficies_step(texto)
    cils = [c for c in caras if c.tipo == "cil"]
    planos = [c for c in caras if c.tipo == "plano"]
    diam = {round(2 * c.radio * f, 3) for c in cils}
    radios = {round(c.radio * f, 3) for c in cils} | {round(float(m.group(2)) * f, 3) for m in _TORO.finditer(texto)}
    pcd = diametros_patron(cils, f)
    # distancias entre planos paralelos
    grupos = {}
    for p in planos:
        n = _unit(p.eje)
        k = next((g for g in grupos if abs(abs(_dot(g, n)) - 1) < 1e-4), n)
        grupos.setdefault(k, set()).add(round(_dot(p.origen, k) * f, 3))
    dist = set()
    for n, offs in grupos.items():
        offs = sorted(offs)
        dist |= {round(abs(a - b), 3) for a, b in itertools.combinations(offs, 2)}
    # eje de cilindro a plano paralelo al eje, y entre ejes paralelos
    for c in cils:
        d = _unit(c.eje)
        for n, offs in grupos.items():
            if abs(_dot(n, d)) < 1e-4:
                dist |= {round(abs(_dot(c.origen, n) * f - o), 3) for o in offs}
    for a, b in itertools.combinations(cils, 2):
        if abs(abs(_dot(_unit(a.eje), _unit(b.eje))) - 1) < 1e-4:
            dist.add(round(_dist_recta(a.origen, b.origen, _unit(b.eje)) * f, 3))
    return diam, radios, dist, pcd


def clasificar(c, diam, radios, dist, pcd):
    cerca = lambda v, s: any(abs(v - x) <= max(TOL, 0.002 * v) for x in s)
    n = c.nombre.lower()
    if c.clase == "angular":
        return "ángulo (fuera de la comparación)"
    if "diameter" in n:
        if cerca(c.valor, diam):
            return "Ø de un cilindro (R-P3, R-B4, R-E2, R-C2)"
        paso = PASO_GRUESO.get(int(round(c.valor))) if abs(c.valor - round(c.valor)) < 1e-3 else None
        if paso and cerca(c.valor - 1.0825 * paso, diam):
            return "Ø nominal de rosca; el modelo tiene el Ø de núcleo (rosca no modelada)"
        if cerca(c.valor, pcd):
            return "Ø de la circunferencia de taladros (R-B4)"
        return "Ø no reconocido en la geometría"
    if "radius" in n:
        return "radio de un cilindro o redondeo (R-P6, R-E5)" if cerca(c.valor, radios) else "radio no reconocido"
    if "curve length" in n:
        return "longitud de arco (fuera de las reglas)"
    if cerca(abs(c.valor), dist):
        return ("situación entre elementos (R-P2, R-E3, R-B5)" if c.clase == "situación"
                else "tamaño entre caras paralelas: espesor, ancho, longitud (R-P7, R-P2, R-E3)")
    return "no reconocida en la geometría"


def familia_generador(texto, caja_mm):
    """Familia del generador a la que se parece la pieza (mismos filtros que E-039 y E-040), o None. caja_mm: la caja
    ajustada de Inventor (E-038), porque los vértices del STEP no alcanzan el contorno de un disco."""
    if grado_revolucion(texto) >= 0.6 and fraccion_libre(texto) <= 0.25:
        ge = geometria_eje(texto)
        ext = [D for D, lado, _ in ge.base.diametros if lado == "ext"]
        if ext:
            # de revolución si dos dimensiones de la caja ≈ su mayor Ø o hexágono (filtro de E-039)
            f = {"pulgada": 25.4, "m": 1000.0}.get(unidad_step(texto), 1.0)
            dmax = max(ext + [sw for sw, _ in ge.entrecaras]) * f
            if sum(0.8 * dmax <= v <= 1.25 * dmax for v in caja_mm) >= 2:
                return familia(ge), ge
    try:
        gp = geometria_placa(texto)
    except (ValueError, KeyError, IndexError):
        return None, None
    return ("placa", gp) if es_placa(texto, gp) else (None, None)


def comparar_reglas(texto, caja_mm):
    """Cotas de la PMI frente a las reglas de la familia (solo si el modelo está en mm, como las reglas)."""
    fam, g = familia_generador(texto, caja_mm)
    if fam is None:
        return {"familia": None}
    if unidad_step(texto) != "mm":
        return {"familia": fam, "nota": "modelo en pulgadas: no se compara"}
    humanas = humanas_pmi(texto)
    r = comparar_placa(g, humanas) if fam == "placa" else comparar_eje(g, humanas)
    r = {k: v for k, v in r.items() if k not in ("esquina", "ref")}
    r["familia"] = fam
    return r


def main():
    res, clases, tol_tot = {}, Counter(), Counter()
    fichas = json.load(open(os.path.join(RAIZ, "dataset", "externo", "nist", "fichas.json"), encoding="utf-8"))["piezas"]
    cajas = {x["piece_id"].replace("NIST-", ""): [float(v.replace(",", ".")) for v in re.findall(r"[\d.,]+", x["caja_inventor_mm"])]
             for x in fichas if x.get("caja_inventor_mm")}
    for f in sorted(glob.glob(os.path.join(RAIZ, "dataset", "externo", "nist", "*", "nist_*_ap242-e*.stp"))):
        if "-tg" in f:
            continue
        pieza = os.path.basename(os.path.dirname(f))
        texto = open(f, encoding="latin-1").read()
        resumen = resumen_pmi(texto)
        cand = candidatos(texto)
        filas = [{"clase_pmi": c.clase, "nombre": c.nombre, "valor_mm": c.valor, "explicacion": clasificar(c, *cand)}
                 for c in cotas_pmi(texto)]
        res[pieza] = {"archivo": os.path.relpath(f, RAIZ).replace("\\", "/"), "resumen": resumen, "cotas": filas,
                      "reglas": comparar_reglas(texto, cajas.get(pieza, []))}
        clases.update(x["explicacion"] for x in filas)
        tol_tot.update(resumen["tolerancias"])
    json.dump(res, open(os.path.join(OUT, "nist_pmi.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    piezas = list(res)
    N = sum(len(res[k]["cotas"]) for k in piezas)
    T = sum(sum(res[k]["resumen"]["tolerancias"].values()) for k in piezas)
    TD = sum(res[k]["resumen"]["tolerancias_dimensionales"] for k in piezas)
    tam = sum(1 for k in piezas for x in res[k]["cotas"] if x["clase_pmi"] == "tamaño")
    sit = sum(1 for k in piezas for x in res[k]["cotas"] if x["clase_pmi"] == "situación")
    diam_n = sum(1 for k in piezas for x in res[k]["cotas"] if "diameter" in x["nombre"].lower())
    expl = sum(1 for k in piezas for x in res[k]["cotas"] if "no reconoc" not in x["explicacion"] and "ángulo" not in x["explicacion"] and "arco" not in x["explicacion"])
    comp = sum(1 for k in piezas for x in res[k]["cotas"] if "ángulo" not in x["explicacion"] and "arco" not in x["explicacion"])
    md = ["# Piezas del NIST (MBD) frente a las reglas del generador", "",
          "Generado por `scripts/validacion/referencias_nist.py` (E-042). Cotas de la PMI semántica de los STEP AP242 (cada medida "
          "en su unidad, convertida a mm) y elemento geométrico que mide cada una: Ø o radio de un cilindro; distancia entre planos "
          "paralelos, entre eje y plano o entre ejes. Los modelos son de dominio público.", "",
          f"**Piezas FTC/CTC:** {len(piezas)}. **Cotas semánticas:** {N}: {tam} de tamaño ({diam_n} Ø) y {sit} de situación. "
          f"**Tolerancias geométricas:** {T}; **dimensionales (±):** {TD}. Explicadas por la geometría: {expl} de las {comp} "
          f"comparables ({expl / comp:.0%}; sin ángulos ni longitudes de arco).", "",
          "| Pieza | Cotas | Tamaño / situación | Tolerancias geométricas | ± | Datums |", "|---|---|---|---|---|---|"]
    for k, r in sorted(res.items()):
        cs = r["cotas"]
        md.append(f"| {k} | {len(cs)} | {sum(x['clase_pmi'] == 'tamaño' for x in cs)} / {sum(x['clase_pmi'] == 'situación' for x in cs)} | "
                  f"{sum(r['resumen']['tolerancias'].values())} | {r['resumen']['tolerancias_dimensionales']} | {r['resumen']['datums']} |")
    md += ["", "## Qué mide cada cota (FTC y CTC)", "", "| Elemento medido | Cotas |", "|---|---|"]
    md += [f"| {c} | {k} |" for c, k in clases.most_common()]
    md += ["", "## Piezas que encajan en una familia del generador", "",
           "Filtros de E-039 (revolución: grado ≥ 0,6, ≤ 25 % de caras libres y dos dimensiones de la caja ≈ su mayor Ø) y de "
           "E-040 (placa: espesor ≤ 15 % del ancho y ≤ 4 niveles de caras). Se compara con el mismo comparador que las "
           "referencias con plano, pero las cotas humanas son las de la PMI.", "",
           "| Pieza | Familia | Cotas PMI | Coinciden con las reglas | Reglas distintas que coinciden / reglas | Resto |",
           "|---|---|---|---|---|---|"]
    for k, r in sorted(res.items()):
        g = r["reglas"]
        if not g.get("familia"):
            continue
        if "cotas_humanas" not in g:
            md.append(f"| {k} | {g['familia']} | {len(r['cotas'])} | — | — | {g.get('nota', '')} |")
            continue
        resto = Counter(h["clase"] for h in g["humanas"] if h["clase"] != "coincide con las reglas")
        md.append(f"| {k} | {g['familia']} | {g['cotas_humanas']} | {g['coinciden']} ({g['cobertura_reglas']:.0%}) | "
                  f"{g['reglas_coinciden']} / {g['cotas_reglas']} | " + "; ".join(f"{c}: {n}" for c, n in resto.most_common()) + " |")
    fuera = [k for k, r in sorted(res.items()) if not r["reglas"].get("familia")]
    md += ["", f"Fuera de las familias del generador: {', '.join(fuera)} ({len(fuera)} de {len(res)}).", ""]
    md += ["", "## Tolerancias geométricas (FTC y CTC)", "", "| Tipo | Nº |", "|---|---|"]
    md += [f"| {t.replace('_TOLERANCE', '').lower()} | {k} |" for t, k in tol_tot.most_common()]
    open(os.path.join(OUT, "nist_pmi.md"), "w", encoding="utf-8").write("\n".join(md) + "\n")
    print(f"piezas {len(piezas)}: cotas {N} (tamaño {tam}, Ø {diam_n}, situación {sit}), tolerancias {T} + ±{TD}, explicadas {expl}")
    print(clases.most_common())


if __name__ == "__main__":
    main()
