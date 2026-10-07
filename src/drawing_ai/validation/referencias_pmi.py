"""Lectura de la PMI semántica de un STEP AP242 (cotas y tolerancias enlazadas al modelo) y su conversión en «cotas
humanas» para compararlas con las reglas del generador (E-042, piezas del NIST).

En AP242 cada cota es una entidad DIMENSIONAL_SIZE (tamaño: diámetro, radio, longitud, espesor…) o
DIMENSIONAL_LOCATION (distancia entre dos elementos), con una DIMENSIONAL_CHARACTERISTIC_REPRESENTATION que apunta a una
SHAPE_DIMENSION_REPRESENTATION. Sus elementos son medidas con unidad propia; a veces son entidades complejas
«(LENGTH_MEASURE_WITH_UNIT() MEASURE_REPRESENTATION_ITEM() MEASURE_WITH_UNIT(LENGTH_MEASURE(0.234),#u)
REPRESENTATION_ITEM('nominal value'))». La unidad de cada medida manda: en CTC-03, FTC-06 y FTC-09 del NIST hay cotas
en pulgadas aunque el contexto del archivo declare mm.
"""
from __future__ import annotations

import re
from dataclasses import dataclass

from .referencias_externas import CotaHumana

_ENT = re.compile(r"#(\d+)\s*=\s*(.*?);\s*(?=#\d+\s*=|ENDSEC)", re.S)
_TOLERANCIAS = re.compile(r"\b([A-Z_]+_TOLERANCE)\s*\(")


def entidades(texto: str) -> dict[int, str]:
    """Todas las entidades de la sección DATA, también las complejas (que empiezan por «(»)."""
    datos = texto.split("DATA;", 1)[1]
    return {int(m.group(1)): " ".join(m.group(2).split()) for m in _ENT.finditer(datos)}


def _refs(s: str) -> list[int]:
    return [int(x) for x in re.findall(r"#(\d+)", s)]


def _factor_unidad(ents: dict[int, str], uid: int, visto=None) -> tuple[str, float]:
    """('longitud'|'angulo', factor a mm o a grados) de una unidad."""
    visto = visto or set()
    u = ents.get(uid, "")
    if uid in visto:
        return ("?", 1.0)
    visto.add(uid)
    if "PLANE_ANGLE_UNIT" in u:
        if "RADIAN" in u and "CONVERSION_BASED_UNIT" not in u:
            return ("angulo", 57.29577951308232)
        return ("angulo", 1.0)                                  # grados
    if "LENGTH_UNIT" in u:
        if re.search(r"CONVERSION_BASED_UNIT\s*\(\s*'INCH'", u, re.I):
            return ("longitud", 25.4)
        if re.search(r"SI_UNIT\s*\(\s*\.MILLI\.\s*,\s*\.METRE\.", u):
            return ("longitud", 1.0)
        if re.search(r"SI_UNIT\s*\(\s*\$\s*,\s*\.METRE\.", u):
            return ("longitud", 1000.0)
        if "CONVERSION_BASED_UNIT" in u:                     # otra unidad convertida: seguir a su medida base
            for r in _refs(u):
                k, f = _factor_unidad(ents, r, visto)
                if k != "?":
                    return k, f
    return ("?", 1.0)


def _valor_medida(ents: dict[int, str], mid: int) -> tuple[float | None, str, str]:
    """(valor en mm o grados, 'longitud'|'angulo', calificador: 'nominal value', 'upper limit'…)."""
    s = ents.get(mid, "")
    m = re.search(r"(LENGTH_MEASURE|PLANE_ANGLE_MEASURE|POSITIVE_LENGTH_MEASURE)\s*\(\s*([-+0-9.Ee]+)\s*\)\s*,\s*#(\d+)", s)
    if not m:
        return None, "?", ""
    tipo, f = _factor_unidad(ents, int(m.group(3)))
    calif = re.search(r"REPRESENTATION_ITEM\s*\(\s*'([^']*)'", s)
    return float(m.group(2)) * f, tipo, calif.group(1) if calif else ""


@dataclass
class CotaPMI:
    clase: str        # 'tamaño' | 'situación' | 'angular'
    nombre: str       # 'diameter', 'radius', 'length', 'linear distance'…
    valor: float      # mm o grados (nominal; si no hay, media de los límites)


def cotas_pmi(texto: str) -> list[CotaPMI]:
    ents = entidades(texto)
    out = []
    for i, s in ents.items():
        if not s.startswith("DIMENSIONAL_CHARACTERISTIC_REPRESENTATION"):
            continue
        r = _refs(s)
        if len(r) < 2:
            continue
        dim, rep = ents.get(r[0], ""), ents.get(r[1], "")
        if "ANGULAR_SIZE" in dim or "ANGULAR_LOCATION" in dim:
            clase = "angular"
        elif "DIMENSIONAL_SIZE" in dim:
            clase = "tamaño"
        elif "DIMENSIONAL_LOCATION" in dim:
            clase = "situación"
        else:
            continue
        nombres = re.findall(r"'([^']*)'", dim)
        nombre = next((n for n in nombres if n), "")
        items = _refs(rep.split("(", 2)[2] if rep.count("(") >= 2 else rep)[:-1] if rep else []
        valores = [_valor_medida(ents, k) for k in items]
        nominal = [v for v, t, c in valores if v is not None and c == "nominal value"]
        limites = [v for v, t, c in valores if v is not None and c != "nominal value"]
        if nominal:
            v = nominal[0]
        elif limites:
            v = sum(limites) / len(limites)
        else:
            continue
        out.append(CotaPMI(clase, nombre, round(v, 3)))
    return out


def resumen_pmi(texto: str) -> dict:
    """Recuento de la PMI semántica: cotas por clase y nombre, tolerancias geométricas por tipo (una por entidad: en las
    complejas, el tipo concreto y no el supertipo GEOMETRIC_TOLERANCE), tolerancias dimensionales (±) y datums."""
    cotas = cotas_pmi(texto)
    tol, dimensionales = {}, 0
    for s in entidades(texto).values():
        tipos = set(_TOLERANCIAS.findall(s))
        if not tipos:
            continue
        if "PLUS_MINUS_TOLERANCE" in tipos:
            dimensionales += 1
            continue
        concretos = tipos - {"GEOMETRIC_TOLERANCE", "UNEQUALLY_DISPOSED_GEOMETRIC_TOLERANCE"}
        t = min(concretos) if concretos else "GEOMETRIC_TOLERANCE"
        tol[t] = tol.get(t, 0) + 1
    por_nombre = {}
    for c in cotas:
        k = f"{c.clase}: {c.nombre}"
        por_nombre[k] = por_nombre.get(k, 0) + 1
    return {"cotas": len(cotas), "por_clase": por_nombre, "tolerancias": tol, "tolerancias_dimensionales": dimensionales,
            "datums": len(re.findall(r"=\s*DATUM\s*\(", texto))}


def humanas_pmi(texto: str) -> list[CotaHumana]:
    """Cotas de la PMI como cotas «humanas» para los comparadores (sin las angulares)."""
    out = []
    for c in cotas_pmi(texto):
        if c.clase == "angular":
            continue
        sim = "Ø" if "diameter" in c.nombre.lower() else "R" if "radius" in c.nombre.lower() else ""
        out.append(CotaHumana(abs(c.valor), sim, f"{sim}{abs(c.valor):g} ({c.clase}: {c.nombre})", ()))
    return out
