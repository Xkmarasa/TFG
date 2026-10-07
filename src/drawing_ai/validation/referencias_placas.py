"""Comparación de planos reales de PLACAS (piezas planas de espesor constante, de corte o mecanizadas) con las reglas
del generador para placas (R-P2, R-P3, R-P6, R-P7). Completa ``referencias_ejes`` (piezas de revolución).

1. ``geometria_placa``: lee el STEP (superficies analíticas). El espesor es la dirección de menor extensión; el largo,
   la del canto más largo; los taladros, cilindros perpendiculares a la placa y cóncavos que no tocan el contorno; los
   radios de esquina, cilindros convexos perpendiculares a la placa.
2. ``cotas_reglas_placa``: L y W (cierran las series), situación de cada taladro en paralelo desde la esquina de
   referencia (R-P2), Ø de cada tipo de taladro por nota (R-P3), radios de esquina (R-P6) y espesor (R-P7).
3. ``comparar_placa``: prueba las cuatro esquinas como referencia y clasifica cada cota del plano.

Las cotas humanas salen de ``referencias_ejes.cotas_pdf_solidworks``.
"""
from __future__ import annotations

import math
from dataclasses import dataclass

from .referencias_ejes import PASO_GRUESO, _PASO, _f
from .referencias_externas import (TOL, CotaHumana, _dot, _leer_step, _nums, _placement, _refs, _tol_cota, _unit, _vec,
                                   superficies_step)


def _cruz(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


@dataclass
class GeometriaPlaca:
    largo: float
    ancho: float
    espesor: float
    u0: float          # mínimos de las coordenadas en el plano de la placa
    v0: float
    taladros: list     # [(u, v, Ø)] respecto a (u0, v0): contornos interiores circulares
    radios: list       # radios de esquina distintos (arcos convexos del contorno)
    ventanas: list = None   # [(u_min, v_min, largo, ancho)]: contornos interiores con rectas (ventanas, colisos)


def _curvas_bucle(ents, loop_id):
    """Curvas de un EDGE_LOOP: [('CIRCLE', centro, radio) | (tipo, None, 0)] y sus vértices."""
    curvas, vertices = [], []
    for oe in _refs(ents[loop_id][1]):
        if oe not in ents or ents[oe][0] != "ORIENTED_EDGE":
            continue
        ec = _refs(ents[oe][1])[-1]
        if ec not in ents:
            continue
        r = _refs(ents[ec][1])
        for vp in r[:2]:
            if vp in ents and ents[vp][0] == "VERTEX_POINT":
                vertices.append(_vec(ents, _refs(ents[vp][1])[0]))
        cid = r[2] if len(r) > 2 else None
        while cid in ents and ents[cid][0] in ("SURFACE_CURVE", "SEAM_CURVE"):
            cid = _refs(ents[cid][1])[0]
        if cid in ents and ents[cid][0] == "CIRCLE":
            centro, _ = _placement(ents, _refs(ents[cid][1])[0])
            curvas.append(("CIRCLE", centro, _nums(ents[cid][1].split(",")[-1])[-1]))
        else:
            curvas.append((ents[cid][0] if cid in ents else "?", None, 0.0))
    return curvas, vertices


def geometria_placa(texto: str) -> GeometriaPlaca:
    caras = superficies_step(texto)
    puntos = [p for c in caras for p in c.puntos]
    planos = [c for c in caras if c.tipo == "plano"]
    dirs = []
    for c in planos:
        n = _unit(c.eje)
        if not any(abs(abs(_dot(n, m)) - 1) < 1e-4 for m in dirs):
            dirs.append(n)
    ext = lambda d: max(_dot(p, d) for p in puntos) - min(_dot(p, d) for p in puntos)
    # espesor: la normal de plano con menor extensión
    n = min(dirs, key=ext)
    # ejes de la placa: entre las normales de canto, la orientación de área mínima (la placa puede estar girada en el
    # STEP); u es el lado largo
    cantos = [d for d in dirs if abs(_dot(d, n)) < 1e-4] or [_unit(_cruz(n, (1.0, 0.0, 0.0) if abs(n[0]) < 0.9 else (0.0, 1.0, 0.0)))]
    u = min(cantos, key=lambda d: ext(d) * ext(_unit(_cruz(n, d))))
    v = _unit(_cruz(n, u))
    if ext(v) > ext(u):
        u, v = v, u
    us = [_dot(p, u) for p in puntos]; vs = [_dot(p, v) for p in puntos]
    u0, u1, v0, v1 = min(us), max(us), min(vs), max(vs)

    # contornos de las caras planas de la placa: el exterior es el perfil; los interiores, taladros o ventanas
    ents = _leer_step(texto)
    taladros, ventanas = {}, {}
    for i, (tipo, args) in ents.items():
        if tipo != "ADVANCED_FACE":
            continue
        r = _refs(args)
        sup = r[-1]
        if sup not in ents or ents[sup][0] != "PLANE":
            continue
        _, normal = _placement(ents, _refs(ents[sup][1])[0])
        if abs(abs(_dot(_unit(normal), n)) - 1) > 1e-3:
            continue
        bucles = []
        for b in r[:-1]:
            if b in ents and ents[b][0] in ("FACE_BOUND", "FACE_OUTER_BOUND"):
                curvas, verts = _curvas_bucle(ents, _refs(ents[b][1])[0])
                pts = verts + [c[1] for c in curvas if c[0] == "CIRCLE"]
                if not pts:
                    continue
                pu = [_dot(p, u) for p in pts]; pv = [_dot(p, v) for p in pts]
                extension = (max(pu) - min(pu)) + (max(pv) - min(pv)) + sum(c[2] for c in curvas if c[0] == "CIRCLE")
                bucles.append((ents[b][0] == "FACE_OUTER_BOUND", extension, curvas, pu, pv))
        if not bucles:
            continue
        exterior = next((k for k, bl in enumerate(bucles) if bl[0]), max(range(len(bucles)), key=lambda k: bucles[k][1]))
        for k, (_, _, curvas, pu, pv) in enumerate(bucles):
            if k == exterior:
                continue
            circ = [c for c in curvas if c[0] == "CIRCLE"]
            if circ and len(circ) == len(curvas) and all(abs(c[2] - circ[0][2]) < 1e-3 for c in circ):
                cu, cv = _dot(circ[0][1], u) - u0, _dot(circ[0][1], v) - v0
                taladros[(round(cu, 2), round(cv, 2))] = round(2 * circ[0][2], 2)
            else:
                ventanas[(round(min(pu) - u0, 2), round(min(pv) - v0, 2))] = (round(max(pu) - min(pu), 2), round(max(pv) - min(pv), 2))
    radios = {round(c.radio, 2) for c in caras if c.tipo == "cil" and c.sentido and abs(abs(_dot(_unit(c.eje), n)) - 1) < 1e-3}
    return GeometriaPlaca(round(u1 - u0, 2), round(v1 - v0, 2), round(ext(n), 2), u0, v0,
                          sorted((cu, cv, D) for (cu, cv), D in taladros.items()), sorted(radios),
                          sorted((a, b, w, h) for (a, b), (w, h) in ventanas.items()))


@dataclass
class CotaReglaPlaca:
    valor: float
    tipo: str      # 'longitud', 'Ø taladro', 'radio', 'espesor'
    regla: str


def cotas_reglas_placa(gp: GeometriaPlaca, esquina: tuple[bool, bool]) -> list[CotaReglaPlaca]:
    """``esquina``: (desde u máximo, desde v máximo); (False, False) es la esquina (u0, v0)."""
    out, vistos = [], set()

    def add(v, tipo, regla):
        k = (round(v, 1), tipo)
        if v > TOL and k not in vistos:
            vistos.add(k); out.append(CotaReglaPlaca(round(v, 2), tipo, regla))

    add(gp.largo, "longitud", "R-P2 (L, cierra la serie)")
    add(gp.ancho, "longitud", "R-P2 (W, cierra la serie)")
    for cu, cv, _ in gp.taladros:
        add(gp.largo - cu if esquina[0] else cu, "longitud", "R-P2 (situación en paralelo desde la esquina de referencia)")
        add(gp.ancho - cv if esquina[1] else cv, "longitud", "R-P2 (situación en paralelo desde la esquina de referencia)")
    for D in sorted({D for _, _, D in gp.taladros}):
        add(D, "Ø taladro", "R-P3 (nota «N× Ø»)")
    for wu, wv, wl, wa in gp.ventanas or []:
        add(wl, "longitud", "R-P5 (largo de la ventana o cajera)")
        add(wa, "longitud", "R-P5 (ancho de la ventana o cajera)")
        add(gp.largo - wu - wl if esquina[0] else wu, "longitud", "R-P2 (situación de la ventana desde la esquina)")
        add(gp.ancho - wv - wa if esquina[1] else wv, "longitud", "R-P2 (situación de la ventana desde la esquina)")
    for r in gp.radios:
        add(r, "radio", "R-P6 (radios de esquina «4× R»)")
    add(gp.espesor, "espesor", "R-P7 (espesor)")
    return out


def _clasificar_placa(h: CotaHumana, gp: GeometriaPlaca, reglas, usadas, tol):
    cerca = lambda a, b: abs(a - b) <= tol
    libre = lambda cand: next((j for j in cand if j not in usadas), cand[0]) if cand else None
    if h.simbolo == "rosca":
        m = _PASO.search(h.texto)
        paso = _f(m.group(1)) if m else PASO_GRUESO.get(int(round(h.valor)))
        objetivos = [h.valor] + ([h.valor - paso] if paso else [])
        k = libre([i for i, r in enumerate(reglas) if r.tipo == "Ø taladro" and any(abs(r.valor - o) <= 0.3 for o in objetivos)])
        return ("coincide con las reglas", k) if k is not None else ("rosca sin taladro reconocido", None)
    if h.simbolo == "espesor":
        k = libre([i for i, r in enumerate(reglas) if r.tipo == "espesor" and cerca(r.valor, h.valor)])
        return ("coincide con las reglas", k) if k is not None else ("espesor distinto del 3D", None)
    if h.simbolo == "R":
        k = libre([i for i, r in enumerate(reglas) if r.tipo == "radio" and cerca(r.valor, h.valor)])
        if k is not None:
            return "coincide con las reglas", k
        k = libre([i for i, r in enumerate(reglas) if r.tipo == "Ø taladro" and cerca(r.valor / 2, h.valor)])
        if k is not None:
            return "Ø acotado como radio (misma información)", k
        return "radio de un contorno o ranura (no se reconoce en el 3D)", None
    if h.simbolo == "Ø":
        k = libre([i for i, r in enumerate(reglas) if r.tipo == "Ø taladro" and cerca(r.valor, h.valor)])
        return ("coincide con las reglas", k) if k is not None else ("Ø no reconocido (agujero que toca el contorno o ranura)", None)
    if h.simbolo in ("t1", "nota", "chaflán"):
        return "nota no aplicable a placas", None
    # cotas lineales sin símbolo
    k = libre([i for i, r in enumerate(reglas) if r.tipo in ("longitud", "espesor") and cerca(r.valor, h.valor)])
    if k is not None:
        return "coincide con las reglas", k
    if any(cerca(h.valor, D) for _, _, D in gp.taladros):
        k = libre([i for i, r in enumerate(reglas) if r.tipo == "Ø taladro" and cerca(r.valor, h.valor)])
        return "Ø acotado sin símbolo (medida transversal)", k
    us = sorted({cu for cu, _, _ in gp.taladros}); vs = sorted({cv for _, cv, _ in gp.taladros})
    entre = {round(abs(a - b), 2) for xs in (us, vs) for a in xs for b in xs if a != b}
    if any(cerca(h.valor, x) for x in entre):
        return "distancia entre taladros (cadena)", None
    otros_bordes = {round(x, 2) for cu, cv, _ in gp.taladros for x in (cu, gp.largo - cu, cv, gp.ancho - cv)}
    if any(cerca(h.valor, x) for x in otros_bordes):
        return "situación desde otro canto", None
    # placas simétricas (moldes): situación desde el centro, a veces con signo en una tabla de taladros (E-041)
    centros = [(cu, cv) for cu, cv, _ in gp.taladros] + [(wu + wl / 2, wv + wa / 2) for wu, wv, wl, wa in gp.ventanas or []]
    if any(cerca(abs(h.valor), abs(x)) for cu, cv in centros for x in (cu - gp.largo / 2, cv - gp.ancho / 2)):
        return "situación desde el centro (eje de simetría)", None
    # colisos y ventanas situados por su centro (las reglas, por su esquina)
    if any(cerca(h.valor, x) for wu, wv, wl, wa in gp.ventanas or []
           for x in (wu + wl / 2, gp.largo - wu - wl / 2, wv + wa / 2, gp.ancho - wv - wa / 2)):
        return "situación de una ventana o coliso por su centro", None
    return None


def comparar_placa(gp: GeometriaPlaca, humanas: list[CotaHumana]) -> dict:
    mejor = None
    for esquina in ((False, False), (True, False), (False, True), (True, True)):
        reglas = cotas_reglas_placa(gp, esquina)
        usadas, coinc_reglas, filas = set(), set(), []
        for h in humanas:
            clase, k = (_clasificar_placa(h, gp, reglas, usadas, TOL) or _clasificar_placa(h, gp, reglas, usadas, _tol_cota(h.texto))
                        or ("no explicada por la geometría", None))
            regla = None
            if k is not None:
                usadas.add(k)
                if clase == "coincide con las reglas":
                    regla = reglas[k].regla; coinc_reglas.add(k)
            filas.append({"cota": h.texto, "clase": clase, "regla": regla})
        coinc = sum(f["clase"] == "coincide con las reglas" for f in filas)
        if mejor is None or coinc > mejor["coinciden"]:
            n = len(humanas)
            mejor = {"esquina": esquina, "cotas_humanas": n, "cotas_reglas": len(reglas), "coinciden": coinc,
                     "cobertura_reglas": round(coinc / n, 3) if n else None,
                     "precision_reglas": round(coinc / len(reglas), 3) if reglas else None,
                     "reglas_coinciden": len(coinc_reglas), "reglas_cubiertas": len(usadas),
                     "humanas": filas,
                     "solo_reglas": [{"valor": r.valor, "tipo": r.tipo, "regla": r.regla} for i, r in enumerate(reglas) if i not in usadas]}
    return mejor
