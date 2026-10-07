"""Comparación de planos reales de piezas de revolución (ejes, separadores, bridas torneadas) con las reglas del
generador para EJES (R-E2 a R-E6) y de Ø interiores y taladros (R-C2, R-B4). Amplía ``referencias_externas`` (Leister,
bridas y casquillos) sin cambiarlo.

1. ``geometria_eje``: además de la geometría de revolución de ``geometria_step``, reconoce chaflanes (conos cortos),
   entrecaras (grupos de planos paralelos al eje a la misma distancia), chaveteros (cilindros perpendiculares al eje
   con su fondo plano) y agrupa las posiciones de roscas modeladas (decenas de escalones a menos de 1 mm).
2. ``cotas_pdf_solidworks``: extrae las cotas de los planos PDF de SolidWorks (Precious Plastic): el símbolo Ø no es
   texto sino un trazo de unos 56 segmentos delante del número; las tolerancias son números sueltos apilados; los
   ajustes van pegados («30 g9»); las notas, en inglés («Chamfer 1x1 mm», «Keyway depth 4 mm», «M50 x 1,5»).
3. ``cotas_reglas_eje``: lo que acotarían las reglas para esa geometría desde una cara de referencia.
4. ``comparar_eje``: prueba las dos caras extremas como referencia (la «izquierda» de R-E3 depende de cómo se dibuje)
   y clasifica cada cota del plano.
"""
from __future__ import annotations

import math
import re
from dataclasses import dataclass, field

from .referencias_externas import (TOL, CotaHumana, Geometria, _dist_recta, _dot, _paralelo, _sub, _tol_cota,
                                   geometria_step, superficies_step)

CHAFLAN_MAX = 5.0      # mm: un cono coaxial de longitud axial ≤ 5 mm en un extremo o escalón es un chaflán
ROSCA_PASO = 1.0       # mm: posiciones más juntas que esto son los filetes de una rosca modelada


@dataclass
class Chavetero:
    ancho: float           # b
    longitud: float        # de extremo a extremo
    entre_centros: float   # distancia entre los centros de los extremos redondeados
    inicio: float          # posición axial del extremo más cercano a a_min
    t1: float              # profundidad desde la generatriz
    d_menos_t1: float      # cota del corte A-A según R-E6
    d: float               # Ø del tramo


@dataclass
class GeometriaEje:
    base: Geometria
    a_min: float
    a_max: float
    posiciones: list            # posiciones axiales de escalones, sin filetes de rosca ni bordes de chaflán
    chaflanes: list             # exteriores: longitudes axiales c (c×45°)
    entrecaras: list            # [(SW, (a0, a1))]
    chaveteros: list = field(default_factory=list)
    chaflanes_int: list = field(default_factory=list)   # interiores (entrada de agujeros, avellanados)
    planos_paralelos: dict = field(default_factory=dict)  # distancia al eje -> nº de planos paralelos al eje


def _agrupar(pos: list[float], paso: float) -> list[float]:
    """Une las posiciones separadas menos de ``paso`` y conserva solo los extremos de cada grupo."""
    pos = sorted(pos)
    if not pos:
        return []
    grupos, actual = [], [pos[0]]
    for p in pos[1:]:
        if p - actual[-1] < paso:
            actual.append(p)
        else:
            grupos.append(actual); actual = [p]
    grupos.append(actual)
    out = []
    for g in grupos:
        out += [g[0]] if len(g) == 1 or g[-1] - g[0] < 0.05 else [g[0], g[-1]]
    return out


def geometria_eje(texto: str) -> GeometriaEje:
    g = geometria_step(texto)
    caras = superficies_step(texto)
    o, d = g.eje_o, g.eje_d
    ax = lambda p: _dot(_sub(p, o), d)
    todos = [p for c in caras for p in c.puntos]
    a_min, a_max = min(map(ax, todos)), max(map(ax, todos))

    coaxial = lambda c: c.puntos and _paralelo(c.eje, d) and _dist_recta(c.origen, o, d) < 0.01
    planos_perp = {round(ax(c.origen), 2) for c in caras if c.tipo == "plano" and _paralelo(c.eje, d)}
    extremos = {round(a_min, 2), round(a_max, 2)}
    en_cara = lambda p: any(abs(p - q) < 0.02 for q in planos_perp | extremos)

    # Chaflanes: conos coaxiales cortos a 45° (axial ≈ radial) que salen de una cara o de un escalón.
    # Exteriores: R-E4; interiores (entrada de un agujero, avellanado): R-C4. El otro borde del chaflán no es
    # una posición acotable. Un cono interior que no sale de una cara es la punta de un taladro ciego: su borde
    # de menor profundidad es la profundidad del taladro y el otro se descarta.
    chaflanes, chaflanes_int, descartes, profundidades = [], [], set(), set()
    for c in caras:
        if c.tipo != "cono" or not coaxial(c):
            continue
        # sin los centros de las circunferencias, que están sobre el eje (radio 0)
        pts = [p for p in c.puntos if _dist_recta(p, o, d) > 0.01]
        if not pts:
            continue
        c0, c1 = min(map(ax, pts)), max(map(ax, pts))
        rs = [_dist_recta(p, o, d) for p in pts]
        axial, radial = c1 - c0, max(rs) - min(rs)
        if not 0 < axial <= CHAFLAN_MAX:
            continue
        sale_de_cara = en_cara(round(c0, 2)) or en_cara(round(c1, 2))
        if sale_de_cara and abs(axial - radial) <= 0.2:
            (chaflanes if c.sentido else chaflanes_int).append(round(axial, 2))
            descartes.update(b for b in (round(c0, 2), round(c1, 2)) if not en_cara(b))
        elif not c.sentido and not sale_de_cara:
            # punta de broca: la profundidad del taladro es el borde más cercano a la boca (el de mayor radio)
            r_c0 = [r for p, r in zip(pts, rs) if abs(ax(p) - c0) < 0.01]
            r_c1 = [r for p, r in zip(pts, rs) if abs(ax(p) - c1) < 0.01]
            boca, fondo = (c0, c1) if (max(r_c0, default=0) >= max(r_c1, default=0)) else (c1, c0)
            profundidades.add(round(boca, 2)); descartes.add(round(fondo, 2))

    # entrecaras: ≥ 4 planos paralelos al eje a la misma distancia (hexágono, cuadrado)
    dist_planos: dict[float, list] = {}
    for c in caras:
        if c.tipo == "plano" and abs(_dot(c.eje, d)) < 1e-3 and c.puntos:
            h = round(abs(_dot(_sub(c.origen, o), c.eje)), 2)
            dist_planos.setdefault(h, []).append((min(map(ax, c.puntos)), max(map(ax, c.puntos))))
    entrecaras = [(round(2 * h, 2), (min(r[0] for r in rs), max(r[1] for r in rs)))
                  for h, rs in dist_planos.items() if len(rs) >= 4]

    # chaveteros: dos cilindros perpendiculares al eje, mismo radio, misma distancia al eje, separados a lo largo
    perp = [c for c in caras if c.tipo == "cil" and abs(_dot(c.eje, d)) < 1e-3 and c.puntos]
    chaveteros, usados = [], set()
    for i, a in enumerate(perp):
        for j, b in enumerate(perp):
            if j <= i or i in usados or j in usados:
                continue
            if abs(a.radio - b.radio) > 0.01 or abs(_dist_recta(a.origen, o, d) - _dist_recta(b.origen, o, d)) > 0.05:
                continue
            p0, p1 = sorted((ax(a.origen), ax(b.origen)))
            if p1 - p0 < 0.5:
                continue
            r = a.radio
            # fondo: plano paralelo al eje cuyo tramo axial cubre el chavetero
            fondo = [h for h, rs in dist_planos.items() for (r0, r1) in rs
                     if r0 <= p0 + 0.1 and r1 >= p1 - 0.1 and len(rs) < 4]
            tramo = [D for D, lado, (c0, c1) in g.diametros if lado == "ext" and c0 - 0.1 <= p0 and c1 + 0.1 >= p1]
            if not fondo or not tramo:
                continue
            h, D = max(fondo), max(tramo)
            if h >= D / 2:
                continue
            chaveteros.append(Chavetero(round(2 * r, 2), round(p1 - p0 + 2 * r, 2), round(p1 - p0, 2), round(p0 - r, 2),
                                        round(D / 2 - h, 2), round(D / 2 + h, 2), D))
            usados.update({i, j})

    # Posiciones: caras perpendiculares, extremos de cilindros coaxiales y profundidades de taladros ciegos; sin los
    # bordes de chaflanes ni de puntas de broca, y con las roscas modeladas agrupadas.
    pos = set(planos_perp) | extremos | profundidades
    for c in caras:
        if c.tipo == "cil" and coaxial(c):
            pos.update({round(min(map(ax, c.puntos)), 2), round(max(map(ax, c.puntos)), 2)})
    pos = [p for p in pos if p not in descartes or p in extremos]
    pos = _agrupar(pos, ROSCA_PASO)
    return GeometriaEje(g, round(a_min, 2), round(a_max, 2), sorted({round(p, 2) for p in pos}),
                        sorted(set(chaflanes)), entrecaras, chaveteros, sorted(set(chaflanes_int)),
                        {h: len(rs) for h, rs in dist_planos.items() if len(rs) < 4})


# ───────────────────────────── PDF de SolidWorks ─────────────────────────────

_NUM_SW = re.compile(r"^(\d+(?:[.,]\d+)?)(?:\s*([A-Za-z]{1,2}\d{1,2}))?$")    # «47», «30 g9», «45 g6»
_ESPESOR = re.compile(r"^t\s*=\s*(\d+(?:[.,]\d+)?)\s*(?:mm)?$")                        # «t=3» (chapa)
_TIPICA = re.compile(r"^(\d+(?:[.,]\d+)?)\s*TYP\.?$", re.I)                            # «9,00 TYP»
_RADIO = re.compile(r"^R\s*(\d+(?:[.,]\d+)?)(?:\s*[A-Za-z]{1,2}\d{1,2})?$")      # «R22,6», «R22,5 G7»
_CHAFLAN = re.compile(r"^(\d+(?:[.,]\d+)?)\s*[xX×]\s*(?:45\s*°|(\d+(?:[.,]\d+)?)\s*mm)$")
_ROSCA_M = re.compile(r"^M\s*(\d+(?:[.,]\d+)?)(?:\s*[xX×]\s*\d+(?:[.,]\d+)?)?(?:\s*-\s*\d[A-Za-z])?$")
_MM = re.compile(r"^(\d+(?:[.,]\d+)?)\s*mm$")
_PASO = re.compile(r"[xX×]\s*(\d+(?:[.,]\d+)?)")
# Paso grueso ISO 261 (mm): una rosca interior «M10» se modela en el 3D con su taladro previo (Ø 10 − 1,5 = 8,5)
PASO_GRUESO = {3: 0.5, 4: 0.7, 5: 0.8, 6: 1.0, 8: 1.25, 10: 1.5, 12: 1.75, 14: 2.0, 16: 2.0, 18: 2.5, 20: 2.5,
               22: 2.5, 24: 3.0, 27: 3.0, 30: 3.5, 33: 3.5, 36: 4.0, 42: 4.5, 48: 5.0}


def _f(t: str) -> float:
    return float(t.replace(",", "."))


def _glifo_diametro(d) -> bool:
    """El Ø de SolidWorks exportado a PDF: trazo sin relleno de muchos segmentos en una caja de ~9 × 11 pt."""
    r = d["rect"]
    lados = sorted((r.width, r.height))
    return d.get("fill") is None and len(d["items"]) >= 20 and 6 <= lados[0] <= 12 and 8 <= lados[1] <= 14


def cotas_pdf_solidworks(ruta: str, margen: float = 30.0) -> list[CotaHumana]:
    import pymupdf
    pag = pymupdf.open(ruta)[0]
    W, H = pag.rect.width, pag.rect.height
    spans = []
    for b in pag.get_text("dict")["blocks"]:
        for l in b.get("lines", []):
            for s in l["spans"]:
                t = s["text"].strip()
                bb = s["bbox"]
                # fuera del marco (letras y números de la cuadrícula) o en la fuente del cajetín
                if not t or bb[0] < margen or bb[2] > W - margen or bb[1] < margen or bb[3] > H - margen:
                    continue
                if "Varela" in s["font"]:
                    continue
                spans.append((t, tuple(round(v) for v in l["dir"]), bb))
    glifos = [d["rect"] for d in pag.get_drawings() if _glifo_diametro(d)]

    def antes(bb, dr, objetos, hueco=4.0):
        """¿Hay un objeto justo antes del texto en su sentido de lectura?"""
        for r in objetos:
            x0, y0, x1, y1 = (r.x0, r.y0, r.x1, r.y1) if hasattr(r, "x0") else r
            if dr == (1, 0):
                ok = -2 <= bb[0] - x1 <= hueco and min(bb[3], y1) - max(bb[1], y0) > 3
            elif dr == (0, -1):   # se lee de abajo arriba: lo anterior está debajo
                ok = -2 <= y0 - bb[3] <= hueco and min(bb[2], x1) - max(bb[0], x0) > 3
            elif dr == (-1, 0):
                ok = -2 <= x0 - bb[2] <= hueco and min(bb[3], y1) - max(bb[1], y0) > 3
            elif dr == (0, 1):
                ok = -2 <= bb[1] - y1 <= hueco and min(bb[2], x1) - max(bb[0], x0) > 3
            else:
                # texto en diagonal (cotas de Ø y radios con directriz): el objeto está detrás del texto a lo largo de
                # su sentido de lectura y cerca de su línea
                n = math.hypot(*dr); ux, uy = dr[0] / n, dr[1] / n
                tcx, tcy = (bb[0] + bb[2]) / 2, (bb[1] + bb[3]) / 2
                ocx, ocy = (x0 + x1) / 2, (y0 + y1) / 2
                s = (ocx - tcx) * ux + (ocy - tcy) * uy
                perp = abs((ocx - tcx) * uy - (ocy - tcy) * ux)
                largo = abs((bb[2] - bb[0]) * ux) + abs((bb[3] - bb[1]) * uy)
                ok = s < 0 and largo / 2 - 8 <= -s <= largo / 2 + 14 and perp <= 9
            if ok:
                return True
        return False

    signos = [bb for t, _, bb in spans if t in ("+", "-", "±", "−")]
    cotas = []
    textos = [t for t, _, _ in spans]
    for k, (t, dr, bb) in enumerate(spans):
        m = _ROSCA_M.match(t)
        if m:
            cotas.append(CotaHumana(_f(m.group(1)), "rosca", t, bb, dr)); continue
        m = _CHAFLAN.match(t)
        if m:
            cotas.append(CotaHumana(_f(m.group(1)), "chaflán", t, bb, dr)); continue
        m = _RADIO.match(t)
        if m:
            cotas.append(CotaHumana(_f(m.group(1)), "R", t, bb, dr)); continue
        m = _ESPESOR.match(t)
        if m:
            cotas.append(CotaHumana(_f(m.group(1)), "espesor", t, bb, dr)); continue
        m = _TIPICA.match(t)
        if m:
            cotas.append(CotaHumana(_f(m.group(1)), "", t, bb, dr)); continue
        m = _MM.match(t)
        if m:
            previo = textos[k - 1].lower() if k else ""
            sim = "t1" if "keyway" in previo or "depth" in previo else "nota"
            cotas.append(CotaHumana(_f(m.group(1)), sim, t, bb, dr)); continue
        m = _NUM_SW.match(t)
        if not m:
            continue
        v = _f(m.group(1))
        # tolerancias: valores ≤ 0,1, o números precedidos de un signo, o apilados sobre otro número
        if v <= 0.1 or antes(bb, dr, signos, hueco=3):
            continue
        apilado = any(abs(bb[0] - ob[0]) < 2 and 8 < abs(bb[1] - ob[1]) < 16 and _NUM_SW.match(ot) and _f(_NUM_SW.match(ot).group(1)) <= 1
                      for ot, _, ob in spans if ob is not bb)
        if apilado and v <= 1:
            continue
        sim = "Ø" if antes(bb, dr, glifos) else ""
        cotas.append(CotaHumana(v, sim, sim + t, bb, dr))
    return cotas


# ───────────────────────────── reglas de ejes y comparación ─────────────────────────────

@dataclass
class CotaReglaEje:
    valor: float
    tipo: str      # 'Ø', 'Ø interior', 'longitud', 'chaflán', 'chavetero', 'Ø taladro', 'Ø circ. taladros'
    regla: str


def familia(ge: GeometriaEje) -> str:
    """'eje' si es más largo que su mayor Ø; si no, 'disco' (bridas, separadores, casquillos con valona)."""
    ext = [D for D, lado, _ in ge.base.diametros if lado == "ext"] or [0]
    return "eje" if ge.base.longitud >= max(ext) else "disco"


def cotas_reglas_eje(ge: GeometriaEje, ref: float) -> list[CotaReglaEje]:
    out, vistos = [], set()
    eje = familia(ge) == "eje"

    def add(v, tipo, regla):
        k = (round(v, 1), tipo)
        if v > TOL and k not in vistos:
            vistos.add(k); out.append(CotaReglaEje(round(v, 2), tipo, regla))

    for D, lado, _ in ge.base.diametros:
        if lado == "ext":
            add(D, "Ø", "R-E2 (Ø de cada tramo)" if eje else "R-B2b/R-C2 (Ø coaxial exterior, en el corte)")
        else:
            add(D, "Ø interior", "R-C2/R-B3 (Ø interior)")
    for p in ge.posiciones:
        add(abs(p - ref), "longitud", "R-E3 (longitudes en paralelo desde la cara de referencia)" if eje
            else "R-B5/R-C3 (desde la cara de referencia)")
    for c in ge.chaflanes:
        add(c, "chaflán", "R-E4 (chaflán por nota c×45°)")
    for c in ge.chaflanes_int:
        add(c, "chaflán", "R-C4 (chaflán interior por nota)")
    for k in ge.chaveteros:
        add(k.longitud, "chavetero", "R-E6 (longitud del chavetero)")
        add(abs(k.inicio - ref) if abs(k.inicio - ref) < abs(k.inicio + k.longitud - ref) else abs(k.inicio + k.longitud - ref),
            "longitud", "R-E6 (situación del chavetero)")
        add(k.ancho, "chavetero", "R-E6 (ancho b, en el corte A-A)")
        add(k.d_menos_t1, "chavetero", "R-E6 (d − t1, en el corte A-A)")
    for D, pcd, n in ge.base.taladros:
        add(D, "Ø taladro", f"R-B4 (nota {n}× Ø)")
        add(pcd, "Ø circ. taladros", "R-B4 (circunferencia de taladros)")
    return out


def _clasificar_eje(h: CotaHumana, ge: GeometriaEje, reglas, usadas, tol):
    cerca = lambda a, b: abs(a - b) <= tol
    libre = lambda cand: next((j for j in cand if j not in usadas), cand[0]) if cand else None
    g = ge.base
    if h.simbolo == "rosca":
        # exterior: el 3D lleva el Ø nominal (R-E8); interior: el Ø del taladro previo, nominal − paso
        k = libre([i for i, r in enumerate(reglas) if r.tipo == "Ø" and abs(r.valor - h.valor) <= 0.3])
        if k is not None:
            return "coincide con las reglas", k
        m = _PASO.search(h.texto)
        paso = _f(m.group(1)) if m else PASO_GRUESO.get(int(round(h.valor)))
        if paso:
            k = libre([i for i, r in enumerate(reglas) if r.tipo in ("Ø interior", "Ø taladro")
                       and abs(r.valor - (h.valor - paso)) <= 0.3])
            if k is not None:
                return "coincide con las reglas", k
        return "rosca sin Ø reconocido", None
    if h.simbolo == "chaflán":
        k = libre([i for i, r in enumerate(reglas) if r.tipo == "chaflán" and cerca(r.valor, h.valor)])
        return ("coincide con las reglas", k) if k is not None else ("chaflán no reconocido en el 3D", None)
    if h.simbolo == "t1":
        if any(cerca(h.valor, c.t1) for c in ge.chaveteros):
            return "profundidad t1 del chavetero (las reglas dan d − t1)", None
        return "nota con medida no explicada", None
    if h.simbolo == "R":
        # el delineante acota un agujero o un contorno circular por su radio: misma información que el Ø
        k = libre([i for i, r in enumerate(reglas) if r.tipo in ("Ø", "Ø interior") and cerca(r.valor / 2, h.valor)])
        if k is not None:
            return "Ø acotado como radio (misma información)", k
        return "radio de acuerdo o de contorno (no se reconoce en el 3D)", None
    if h.simbolo == "nota":
        if any(cerca(h.valor, c) for c in ge.chaflanes + ge.chaflanes_int):
            k = libre([i for i, r in enumerate(reglas) if r.tipo == "chaflán" and cerca(r.valor, h.valor)])
            return "coincide con las reglas", k
        return "nota con medida no explicada", None
    k = libre([i for i, r in enumerate(reglas) if cerca(r.valor, h.valor)
               and ((h.simbolo == "Ø") == r.tipo.startswith("Ø") or r.tipo == "Ø circ. taladros")])
    if k is not None:
        return "coincide con las reglas", k
    if h.simbolo == "" and any(cerca(h.valor, sw) for sw, _ in ge.entrecaras):
        return "entrecaras (las reglas no lo tratan)", None
    if h.simbolo == "" and any(cerca(h.valor, c.entre_centros) for c in ge.chaveteros):
        return "chavetero por distancia entre centros (las reglas dan la longitud total)", None
    if h.simbolo == "" and any(cerca(h.valor, c.t1) for c in ge.chaveteros):
        return "profundidad t1 del chavetero (las reglas dan d − t1)", None
    if h.simbolo == "Ø" and any(cerca(h.valor, c) for c0, c1, _ in g.conos for c in (c0, c1)):
        return "Ø de un cono o chaflán", None
    difs = {round(abs(a - b), 2) for a in ge.posiciones for b in ge.posiciones if a != b}
    diam = [D for D, _, _ in g.diametros]
    if h.simbolo == "" and any(cerca(h.valor, D) for D in diam + [t[0] for t in g.taladros]):
        k = libre([j for j, r in enumerate(reglas) if r.tipo.startswith("Ø") and cerca(r.valor, h.valor)])
        return "Ø acotado sin símbolo (medida transversal)", k
    if h.simbolo == "" and any(cerca(h.valor, v) for v in difs):
        return "longitud desde otra referencia (cadena)", None
    centros = [c.inicio + c.ancho / 2 for c in ge.chaveteros] + [c.inicio + c.longitud - c.ancho / 2 for c in ge.chaveteros]
    if h.simbolo == "" and any(cerca(h.valor, abs(cc - p)) for cc in centros for p in ge.posiciones):
        return "situación del chavetero por el centro de su extremo (las reglas, por el extremo)", None
    if h.simbolo == "" and any(cerca(h.valor, D / 2) for D, lado, _ in g.diametros if lado == "ext"):
        return "mitad de un Ø (cota desde el eje)", None
    # chavetero interior (en el agujero): dos paredes a b/2 del plano axial y un fondo más allá del radio del agujero
    r_int = [D / 2 for D, lado, _ in g.diametros if lado == "int"]
    if h.simbolo == "" and r_int and any(n == 2 and cerca(h.valor, 2 * hh) for hh, n in ge.planos_paralelos.items()):
        return "chavetero interior: ancho (las reglas no lo tratan)", None
    if h.simbolo == "" and r_int and any(n == 1 and hh > min(r_int) and cerca(h.valor, hh) for hh, n in ge.planos_paralelos.items()):
        return "chavetero interior: fondo desde el eje (las reglas no lo tratan)", None
    if h.simbolo == "" and any(cerca(h.valor, abs(a - b) / 2) for a in diam for b in diam if a != b):
        return "espesor de pared (las reglas lo dejan implícito en los Ø)", None
    return None


def comparar_eje(ge: GeometriaEje, humanas: list[CotaHumana]) -> dict:
    """Compara con las reglas desde cada extremo y se queda con la referencia que más cotas explica."""
    mejor = None
    for ref in (ge.a_min, ge.a_max):
        reglas = cotas_reglas_eje(ge, ref)
        usadas, filas, coinc_reglas = set(), [], set()
        for h in humanas:
            res = (_clasificar_eje(h, ge, reglas, usadas, TOL) or _clasificar_eje(h, ge, reglas, usadas, _tol_cota(h.texto))
                   or ("no explicada por la geometría", None))
            clase, k = res
            regla = None
            if k is not None:
                usadas.add(k)
                if clase == "coincide con las reglas":
                    regla = reglas[k].regla
                    coinc_reglas.add(k)
            filas.append({"cota": h.texto, "clase": clase, "regla": regla})
        coinc = sum(f["clase"] == "coincide con las reglas" for f in filas)
        if mejor is None or coinc > mejor["coinciden"]:
            n = len(humanas)
            mejor = {
                "referencia": "a_min" if ref == ge.a_min else "a_max",
                "cotas_humanas": n, "cotas_reglas": len(reglas), "coinciden": coinc,
                "cobertura_reglas": round(coinc / n, 3) if n else None,
                # como en E-034 (filas; dos cotas iguales del plano pueden caer en la misma regla)
                "precision_reglas": round(coinc / len(reglas), 3) if reglas else None,
                # reglas DISTINTAS que el delineante acota igual, y las que cubre también de forma equivalente
                "reglas_coinciden": len(coinc_reglas), "reglas_cubiertas": len(usadas),
                "humanas": filas,
                "solo_reglas": [{"valor": r.valor, "tipo": r.tipo, "regla": r.regla} for i, r in enumerate(reglas) if i not in usadas],
            }
    return mejor


def fraccion_libre(texto: str) -> float:
    """Proporción de caras no analíticas (B-spline): filetes helicoidales de un husillo, superficies libres."""
    caras = superficies_step(texto)
    return sum(1 for c in caras if c.tipo == "otra") / len(caras) if caras else 0.0


def grado_revolucion(texto: str) -> float:
    """Proporción de caras analíticas compatibles con una pieza de revolución respecto al eje del mayor cilindro:
    cilindros y conos coaxiales, planos perpendiculares, planos paralelos (entrecaras, chaveteros) y cilindros
    paralelos fuera del eje (taladros de una brida)."""
    caras = superficies_step(texto)
    cils = [c for c in caras if c.tipo == "cil"]
    if not cils:
        return 0.0
    p = max(cils, key=lambda c: c.radio)
    o, d = p.origen, p.eje
    an = [c for c in caras if c.tipo in ("cil", "cono", "plano")]
    ok = sum(1 for c in an if (c.tipo in ("cil", "cono") and _paralelo(c.eje, d)) or
             (c.tipo == "plano" and (_paralelo(c.eje, d) or abs(_dot(c.eje, d)) < 1e-3)))
    return ok / len(an) if an else 0.0
