"""Comparación de planos de fabricante (referencias externas) con las reglas del generador.

Para piezas de revolución (bridas, casquillos, adaptadores) con un STEP y su plano PDF vectorial:

1. ``geometria_step``: lee el STEP (superficies analíticas) y obtiene el eje principal, los Ø coaxiales
   (exteriores e interiores), los taladros paralelos al eje (Ø y circunferencia de taladros) y las
   posiciones axiales de caras y escalones.
2. ``cotas_pdf``: extrae del PDF las cotas del autor humano (texto con la fuente de cotas de Solid Edge;
   el símbolo Ø o □ va en una fuente de símbolos aparte).
3. ``cotas_reglas``: lo que acotarían las reglas del generador (R-B2b/R-C2: todos los Ø coaxiales;
   R-B4: Ø de taladro y circunferencia de taladros; R-B5/R-C3: longitudes desde una misma cara de referencia).
4. ``comparar``: empareja por valor y clasifica cada cota humana y cada cota de las reglas.

Los archivos de los fabricantes no se publican; este módulo solo los lee.
"""
from __future__ import annotations

import math
import re
from dataclasses import dataclass, field

TOL = 0.06  # mm: tolerancia entre valores de la geometría


def _tol_cota(texto: str) -> float:
    """Media unidad de la última cifra mostrada: «78» admite 77,5–78,5; «52,5», 52,45–52,55."""
    m = re.search(r"\d+(?:[.,](\d+))?\s*$", texto)
    dec = len(m.group(1)) if m and m.group(1) else 0
    return 0.5 * 10 ** -dec + 0.01

# ───────────────────────────── STEP ─────────────────────────────

_ENT = re.compile(r"#(\d+)\s*=\s*([A-Z0-9_]+)\s*\((.*)\)\s*$", re.S)


def _leer_step(texto: str) -> dict[int, tuple[str, str]]:
    datos = texto.split("DATA;", 1)[1].split("ENDSEC;", 1)[0]
    ents = {}
    for trozo in datos.split(";"):
        m = _ENT.match(trozo.strip())
        if m:
            ents[int(m.group(1))] = (m.group(2), m.group(3))
    return ents


def _refs(args: str) -> list[int]:
    return [int(x) for x in re.findall(r"#(\d+)", args)]


def _nums(args: str) -> list[float]:
    return [float(x) for x in re.findall(r"(?<![#\w])[-+]?\d+\.\d*(?:[Ee][-+]?\d+)?|(?<![#\w.])[-+]?\d+(?:[Ee][-+]?\d+)?(?![\w.])", args)]


@dataclass
class Superficie:
    tipo: str            # cil, cono, plano
    origen: tuple
    eje: tuple
    radio: float = 0.0
    sentido: bool = True  # ADVANCED_FACE same_sense
    puntos: list = field(default_factory=list)  # vértices y centros de circunferencias de la cara


def _vec(ents, i):
    t, a = ents[i]
    return tuple(_nums(a.split("(", 1)[1]))[:3]


def _placement(ents, i):
    r = _refs(ents[i][1])
    return _vec(ents, r[0]), _vec(ents, r[1])


def _puntos_cara(ents, bounds: list[int]) -> list[tuple]:
    pts, pila, vistos = [], list(bounds), set()
    while pila:
        i = pila.pop()
        if i in vistos or i not in ents:
            continue
        vistos.add(i)
        t, a = ents[i]
        if t == "CARTESIAN_POINT":
            pts.append(_vec(ents, i))
        elif t in ("FACE_BOUND", "FACE_OUTER_BOUND", "EDGE_LOOP", "ORIENTED_EDGE", "EDGE_CURVE", "VERTEX_POINT"):
            pila.extend(_refs(a))
        elif t == "CIRCLE":
            pila.append(_refs(a)[0])
        elif t == "AXIS2_PLACEMENT_3D":
            pila.append(_refs(a)[0])
    return pts


def _sub(a, b): return tuple(x - y for x, y in zip(a, b))
def _dot(a, b): return sum(x * y for x, y in zip(a, b))
def _norm(a): return math.sqrt(_dot(a, a))
def _unit(a):
    n = _norm(a); return tuple(x / n for x in a)
def _paralelo(a, b): return abs(abs(_dot(_unit(a), _unit(b))) - 1) < 1e-4
def _dist_recta(p, o, d):
    v = _sub(p, o); t = _dot(v, d)
    return _norm(tuple(vi - t * di for vi, di in zip(v, d)))


def superficies_step(texto: str) -> list[Superficie]:
    ents = _leer_step(texto)
    caras = []
    for t, a in ents.values():
        if t != "ADVANCED_FACE":
            continue
        r = _refs(a)
        surf = r[-1]
        sentido = a.strip().endswith(".T.")
        st, sa = ents.get(surf, ("COMPLEJA", ""))  # B-splines como entidad compleja: no se analizan
        if st not in ("CYLINDRICAL_SURFACE", "CONICAL_SURFACE", "PLANE"):
            caras.append(Superficie("otra", (0.0, 0.0, 0.0), (0.0, 0.0, 1.0), 0.0, sentido))
            caras[-1].puntos = _puntos_cara(ents, r[:-1])
            continue
        o, d = _placement(ents, _refs(sa)[0])
        if st == "CYLINDRICAL_SURFACE":
            caras.append(Superficie("cil", o, _unit(d), _nums(sa)[-1], sentido))
        elif st == "CONICAL_SURFACE":
            caras.append(Superficie("cono", o, _unit(d), _nums(sa)[-2], sentido))
        else:
            caras.append(Superficie("plano", o, _unit(d), 0.0, sentido))
        caras[-1].puntos = _puntos_cara(ents, r[:-1])
    return caras


@dataclass
class Geometria:
    eje_o: tuple
    eje_d: tuple
    diametros: list            # [(Ø, 'ext'|'int', (a0, a1))]
    taladros: list             # [(Ø, PCD, n)]
    posiciones: list           # posiciones axiales relevantes (caras planas perpendiculares y extremos de cilindros)
    longitud: float
    referencia: float          # posición axial de la cara de referencia
    conos: list                # [(Ø menor, Ø mayor, (a0, a1))]
    otros: int                 # cilindros no coaxiales ni paralelos (p. ej. tornillo de apriete)


def geometria_step(texto: str) -> Geometria:
    caras = superficies_step(texto)
    cils = [c for c in caras if c.tipo == "cil"]
    principal = max(cils, key=lambda c: c.radio)
    o, d = principal.origen, principal.eje
    ax = lambda p: _dot(_sub(p, o), d)
    todos = [p for c in caras for p in c.puntos]
    a_min, a_max = min(map(ax, todos)), max(map(ax, todos))

    diam, hol, otros, pos, conos = {}, {}, 0, set(), []
    for c in caras:
        rango = (min(map(ax, c.puntos)), max(map(ax, c.puntos))) if c.puntos else (0.0, 0.0)
        if c.tipo == "cil" and _paralelo(c.eje, d) and _dist_recta(c.origen, o, d) < 0.01:
            D = round(2 * c.radio, 2)
            lado = "ext" if c.sentido else "int"
            if (D, lado) not in diam or rango[1] - rango[0] > diam[(D, lado)][1] - diam[(D, lado)][0]:
                diam[(D, lado)] = rango
            pos.update(rango)
        elif c.tipo == "cil" and _paralelo(c.eje, d):
            k = (round(2 * c.radio, 2), round(2 * _dist_recta(c.origen, o, d), 2))
            hol[k] = hol.get(k, 0) + 1
        elif c.tipo == "cil":
            otros += 1
        elif c.tipo == "plano" and _paralelo(c.eje, d):
            pos.add(ax(c.origen))
        elif c.tipo == "cono" and _paralelo(c.eje, d) and c.puntos:
            rs = [r for r in (_dist_recta(p, o, d) for p in c.puntos) if r > 0.01]  # sin los centros, que están en el eje
            if rs:
                conos.append((round(2 * min(rs), 2), round(2 * max(rs), 2), rango))
            pos.update(rango)
    pos = sorted({round(p, 2) for p in pos})
    # cara de referencia: el extremo axial más cercano a la cara plana más grande (el ala)
    planos = [c for c in caras if c.tipo == "plano" and _paralelo(c.eje, d) and c.puntos]
    if planos:
        grande = max(planos, key=lambda c: max(_dist_recta(p, o, d) for p in c.puntos))
        pa = ax(grande.origen)
        ref = a_min if abs(pa - a_min) <= abs(pa - a_max) else a_max
    else:
        ref = a_min
    return Geometria(o, d, sorted([(k[0], k[1], v) for k, v in diam.items()]),
                     sorted([(k[0], k[1], n) for k, n in hol.items()]), pos,
                     round(a_max - a_min, 2), round(ref, 2), conos, otros)


# ───────────────────────────── PDF ─────────────────────────────

_NUM = re.compile(r"^\d+(?:,\d+)?$")
_ROSCA = re.compile(r"^(G|M|Rp|R)\s*(\d+(?:[/,.]\d+)?)")
# Ø nominal (mayor) de las roscas Whitworth de tubo (ISO 228) más habituales, en mm
_ROSCA_G = {"1/8": 9.728, "1/4": 13.157, "3/8": 16.662, "1/2": 20.955, "3/4": 26.441, "1": 33.249}


@dataclass
class CotaHumana:
    valor: float
    simbolo: str   # '', 'Ø', '□', 'SW' (entrecaras), 'rosca'
    texto: str
    bbox: tuple
    dir: tuple | None = None   # sentido de lectura del texto en el PDF (las cotas van alineadas con su línea)


def cotas_pdf(ruta: str) -> list[CotaHumana]:
    import pymupdf
    pag = pymupdf.open(ruta)[0]
    spans = []
    for b in pag.get_text("dict")["blocks"]:
        for l in b.get("lines", []):
            for s in l["spans"]:
                spans.append((s["text"].strip(), s["font"], tuple(round(v) for v in l["dir"]), s["bbox"]))
    cotas = []
    for t, f, _, bb in spans:
        m = _ROSCA.match(t)
        if "SolidEdgeISO" in f and "Symbols" not in f and m:
            nominal = _ROSCA_G.get(m.group(2).rstrip('"')) if m.group(1) == "G" else float(m.group(2).replace(",", "."))
            cotas.append(CotaHumana(nominal or 0.0, "rosca", t, bb))
    nums = [s for s in spans if "SolidEdgeISO" in s[1] and "Symbols" not in s[1] and _NUM.match(s[0])]
    simb = [s for s in spans if ("Symbols" in s[1] and s[0] in ("O", "q", "Ø")) or s[0] == "SW"]
    for t, _, dr, bb in nums:
        sim = ""
        for st, _, sd, sb in simb:
            if sd != dr:
                continue
            # el símbolo va justo antes del número en el sentido de lectura (dir = sentido de la línea)
            if dr == (-1, 0):
                cerca = 0 <= sb[0] - bb[2] < 12 and min(bb[3], sb[3]) - max(bb[1], sb[1]) > 3
            elif dr == (0, -1):
                cerca = 0 <= sb[1] - bb[3] < 12 and min(bb[2], sb[2]) - max(bb[0], sb[0]) > 3
            elif dr == (1, 0):
                cerca = 0 <= bb[0] - sb[2] < 12 and min(bb[3], sb[3]) - max(bb[1], sb[1]) > 3
            else:
                cerca = 0 <= bb[1] - sb[3] < 12 and min(bb[2], sb[2]) - max(bb[0], sb[0]) > 3
            if cerca:
                sim = {"O": "Ø", "Ø": "Ø", "q": "□", "SW": "SW"}[st]
                break
        cotas.append(CotaHumana(float(t.replace(",", ".")), sim, (sim + " " if sim == "SW" else sim) + t, bb, dr))
    return cotas


def cotas_dxf(ruta: str) -> list[CotaHumana]:
    """Cotas de un DXF con entidades DIMENSION (cuando el fabricante no da el PDF 2D).

    El valor mostrado está en el bloque anónimo de la cota (``DMBLKn``); el símbolo, en el texto
    sustituto de la entidad (``%%C`` = Ø; ``q`` en la fuente de símbolos = □).
    """
    import io as _io
    lineas = _io.open(ruta, encoding="latin-1").read().splitlines()
    pares = [(lineas[i].strip(), lineas[i + 1].rstrip()) for i in range(0, len(lineas) - 1, 2)]
    seccion, ent, bloque, textos, dims, actual = None, None, None, {}, [], None
    for c, v in pares:
        if c == "0" and v == "SECTION":
            seccion = "?"; continue
        if c == "2" and seccion == "?":
            seccion = v; continue
        if c == "0":
            ent = v
            if seccion == "ENTITIES" and v == "DIMENSION":
                actual = {}; dims.append(actual)
            continue
        if seccion == "BLOCKS":
            if c == "2" and ent == "BLOCK":
                bloque = v
            elif c == "1" and ent in ("TEXT", "MTEXT") and bloque:
                textos.setdefault(bloque, []).append(v)
        elif seccion == "ENTITIES" and ent == "DIMENSION" and c in ("1", "2"):
            actual[c] = v
    cotas = []
    for d in dims:
        nums = [t for t in textos.get(d.get("2", ""), []) if _NUM.match(t.strip())]
        if not nums:
            continue
        sust = d.get("1", "")
        sim = "Ø" if "%%C" in sust.upper() else "□" if ";q}" in sust else ""
        t = nums[0].strip()
        cotas.append(CotaHumana(float(t.replace(",", ".")), sim, sim + t, ()))
    return cotas


# ──────────────────────── reglas y comparación ────────────────────────

@dataclass
class CotaRegla:
    valor: float
    tipo: str      # 'Ø', 'Ø taladro', 'Ø circ. taladros', 'longitud'
    regla: str


def cotas_reglas(g: Geometria) -> list[CotaRegla]:
    out, vistos = [], set()

    def add(v, tipo, regla):
        k = (round(v, 1), tipo)
        if v > TOL and k not in vistos:
            vistos.add(k); out.append(CotaRegla(round(v, 2), tipo, regla))

    for D, lado, _ in g.diametros:
        add(D, "Ø", "R-B2b/R-C2 (Ø coaxial " + ("exterior" if lado == "ext" else "interior") + ", en el corte)")
    for D, pcd, n in g.taladros:
        add(D, "Ø taladro", f"R-B4 (nota {n}× Ø)")
        add(pcd, "Ø circ. taladros", "R-B4 (circunferencia de taladros)")
    for p in g.posiciones:
        add(abs(p - g.referencia), "longitud", "R-B5/R-C3 (desde la cara de referencia)")
    return out


def _igual(a, b): return abs(a - b) <= TOL


def comparar(g: Geometria, humanas: list[CotaHumana]) -> dict:
    reglas = cotas_reglas(g)
    usadas = set()
    filas = []
    difs = {round(abs(a - b), 2) for a in g.posiciones for b in g.posiciones if a != b}
    diam = [D for D, _, _ in g.diametros]
    # dirección de las cotas de Ø del plano: un número sin símbolo escrito igual es más probable que sea un Ø
    dirs_o = [tuple(abs(x) for x in h.dir) for h in humanas if h.simbolo == "Ø" and h.dir]
    dir_o = max(set(dirs_o), key=dirs_o.count) if dirs_o else None

    def clasificar(h, tol):
        """Devuelve (clase, índice de la regla que cubre la cota o None); None si no encaja con esta tolerancia."""
        cerca = lambda a, b: abs(a - b) <= tol
        libre = lambda cand: next((j for j in cand if j not in usadas), cand[0]) if cand else None
        if h.simbolo == "rosca":
            k = libre([i for i, r in enumerate(reglas) if r.tipo == "Ø" and abs(r.valor - h.valor) <= 0.1])
            return ("coincide con las reglas", k) if k is not None else ("rosca sin Ø coaxial reconocido", None)
        if h.simbolo == "SW":
            return "entrecaras de hexágono (las reglas no lo tratan)", None
        k = libre([i for i, r in enumerate(reglas) if cerca(r.valor, h.valor)
                   and ((h.simbolo == "Ø") == r.tipo.startswith("Ø") or r.tipo == "Ø circ. taladros")])
        if k is not None:
            return "coincide con las reglas", k
        if h.simbolo == "Ø" and any(cerca(h.valor, c) for c0, c1, _ in g.conos for c in (c0, c1)):
            return "Ø de un cono (las reglas no tratan conos)", None
        es_cadena = h.simbolo == "" and any(cerca(h.valor, v) for v in difs)
        es_diam = h.simbolo == "" and any(cerca(h.valor, D) for D in diam + [t[0] for t in g.taladros])
        transversal = dir_o is not None and h.dir is not None and tuple(abs(x) for x in h.dir) == dir_o
        if es_cadena and not (es_diam and transversal):
            return "longitud desde otra referencia (cadena)", None
        if es_diam:
            # es la misma cota que la regla del Ø, escrita como lineal
            k = libre([j for j, r in enumerate(reglas) if r.tipo.startswith("Ø") and cerca(r.valor, h.valor)])
            return "Ø acotado sin símbolo (medida transversal)", k
        if h.simbolo == "" and any(cerca(h.valor, abs(a - b) / 2) for a in diam for b in diam if a != b):
            return "espesor de pared (las reglas lo dejan implícito en los Ø)", None
        if h.simbolo == "□" and any(cerca(h.valor, pcd / math.sqrt(2)) for _, pcd, n in g.taladros if n == 4):
            return "separación de taladros en cuadrado (las reglas dan la circunferencia)", None
        if h.simbolo == "□":
            return "contorno cuadrado (las familias de revolución no lo tienen)", None
        return None

    for h in humanas:
        # primero con la tolerancia de la geometría; si no encaja, con la del redondeo de la cota mostrada
        res = clasificar(h, TOL) or clasificar(h, _tol_cota(h.texto)) or ("no explicada por la geometría", None)
        clase, k = res
        regla = None
        if k is not None:
            usadas.add(k)
            if clase == "coincide con las reglas":
                regla = reglas[k].regla + ("; el delineante pone la designación de la rosca en lugar del Ø" if h.simbolo == "rosca" else "")
        filas.append({"cota": h.texto, "clase": clase, "regla": regla})
    faltan = [{"valor": r.valor, "tipo": r.tipo, "regla": r.regla} for i, r in enumerate(reglas) if i not in usadas]
    n = len(humanas)
    coinc = sum(f["clase"] == "coincide con las reglas" for f in filas)
    return {
        "cotas_humanas": n,
        "cotas_reglas": len(reglas),
        "coinciden": coinc,
        "cobertura_reglas": round(coinc / n, 3) if n else None,       # parte de lo que acota el humano que las reglas también acotan
        "precision_reglas": round(coinc / len(reglas), 3) if reglas else None,  # parte de lo que acotarían las reglas que el humano acota
        "humanas": filas,
        "solo_reglas": faltan,
    }
