"""Aprender el perfil de estilo (V6, docs/PLAN_COMERCIAL.md) a partir de unos pocos planos de quien lo usa.

Entrada: el bloque «estilo» de las huellas (SyntheticGen --huella): por cada cota lineal, orientación, vista, lado y
distancia de su línea de cota a la vista, y qué lados de la vista tienen otra vista al lado; el estilo del texto de Ø y
radios; las notas y las rugosidades; las vistas con su escala y el borde útil, para la isométrica (E-077); y los campos
del cajetín con su valor (E-078).

Salida: un perfil con los mismos campos que PerfilEstilo (cad/tools/SyntheticGen.Intenciones/Perfil.cs), que el
generador puede cargar con --perfil, y la confianza de cada parámetro (cuántas evidencias y cuánto coinciden). Es un
perfil de pocos parámetros y legible: una empresa da 5–20 planos, no miles, y tiene que poder revisarlo.
"""
from __future__ import annotations

import re
import statistics
from collections import Counter

LADOS_H = ("arriba", "abajo")
LADOS_V = ("izquierda", "derecha")
NOMBRE_LADO = {"arriba": "Arriba", "abajo": "Abajo", "izquierda": "Izquierda", "derecha": "Derecha"}
MISMA_FILA_CM = 0.05      # dos líneas de cota a menos de 0,5 mm están en la misma fila
PASO_MAX_CM = 2.5         # un salto mayor entre filas no es un paso de fila (otra serie, otra zona)
# Inventor devuelve el texto de la nota sin el salto de línea («…(ISO 2768-m).Plano…»): el punto final va seguido de
# espacio, fin o mayúscula.
_TOL = re.compile(r"Tolerancias generales\s+(.+?)\.(?=\s|$|[A-ZÁÉÍÓÚÑ])", re.I)
_ISO2768 = re.compile(r"ISO\s*2768-?\s*([fmcv])\b", re.I)
_RA = re.compile(r"Ra\s*([0-9]+(?:[.,][0-9]+)?)")


# Campos de aprobación: se rellenan al revisar y aprobar el plano, así que un plano en revisión los tiene vacíos aunque la
# empresa los use siempre. No se aprenden como obligatorios; se pueden añadir a mano al perfil para revisar planos ya
# aprobados.
CAMPOS_APROBACION = {"Checked By", "Date Checked", "Engr Approved By", "Engr Date Approved", "Mfg Approved By", "Mfg Date Approved"}
OBLIGATORIO = 0.9         # un campo es obligatorio si se rellena en el 90 % de los planos que lo tienen
MIN_PLANOS_CAMPO = 3


def _filas(distancias: list[float]) -> list[float]:
    """Filas distintas de una pila de cotas paralelas (las que caen a menos de 0,5 mm se funden)."""
    out = []
    for d in sorted(distancias):
        if not out or d - out[-1] > MISMA_FILA_CM:
            out.append(d)
    return out


def _nivel(n: int, acuerdo: float) -> str:
    if n >= 5 and acuerdo >= 0.8:
        return "alta"
    if n >= 2 and acuerdo >= 0.6:
        return "media"
    return "baja"


def _numerico(valores: list[float]) -> tuple[float | None, dict]:
    if not valores:
        return None, {"evidencias": 0, "nivel": "baja"}
    m = statistics.median(valores)
    cerca = sum(1 for v in valores if abs(v - m) <= 0.051) / len(valores)
    return m, {"evidencias": len(valores), "acuerdo": round(cerca, 2), "nivel": _nivel(len(valores), cerca)}


def _categorico(valores: list) -> tuple[object | None, dict]:
    if not valores:
        return None, {"evidencias": 0, "nivel": "baja"}
    v, k = Counter(valores).most_common(1)[0]
    acuerdo = k / len(valores)
    return v, {"evidencias": len(valores), "acuerdo": round(acuerdo, 2), "nivel": _nivel(len(valores), acuerdo)}


def _isometrica(e: dict) -> dict | None:
    """Isométrica de una hoja: si la hay, su esquina, su escala respecto a la primera vista que no lo es y si está
    sombreada. None si la hoja no trae sus vistas (evidencias anteriores a E-077)."""
    vistas = e.get("vistas")
    if not vistas:
        return None
    iso = next((v for v in vistas if v.get("tipo") == "iso"), None)
    if iso is None:
        return {"hay": False}
    base = next((v for v in vistas if v.get("tipo") != "iso" and (v.get("escala") or 0) > 0), None)
    x0, x1, y0, y1 = e.get("borde_util") or [min(v["caja"][0] for v in vistas), max(v["caja"][1] for v in vistas),
                                              min(v["caja"][2] for v in vistas), max(v["caja"][3] for v in vistas)]
    cx, cy = (iso["caja"][0] + iso["caja"][1]) / 2, (iso["caja"][2] + iso["caja"][3]) / 2
    esquina = ("Arriba" if cy >= (y0 + y1) / 2 else "Abajo") + ("Derecha" if cx >= (x0 + x1) / 2 else "Izquierda")
    rel = iso["escala"] / base["escala"] if base and iso.get("escala") else None
    return {"hay": True, "esquina": esquina, "escala_relativa": rel, "sombreada": bool(iso.get("sombreada"))}


def evidencias(huellas: list[dict]) -> dict:
    primeras, pasos, lado_h, lado_v, radial, tol, ra = [], [], [], [], [], [], []
    iso_hay, iso_esquina, iso_rel, iso_sombreada = [], [], [], []
    campos: dict[str, list[bool]] = {}
    for h in huellas:
        e = h.get("estilo") or {}
        for c in e.get("cajetin") or []:
            if c["campo"].startswith("Derivada:") or c["campo"] in CAMPOS_APROBACION:
                continue
            campos.setdefault(c["campo"], []).append(bool((c.get("valor") or "").strip()))
        if (iso := _isometrica(e)) is not None:
            iso_hay.append(iso["hay"])
            if iso["hay"]:
                iso_esquina.append(iso["esquina"])
                iso_sombreada.append(iso["sombreada"])
                if iso["escala_relativa"]:
                    iso_rel.append(iso["escala_relativa"])
        pilas, vecinas = {}, {}
        for c in e.get("lineales") or []:
            if c["lado"] == "dentro":
                continue
            k = (c["vista"], c["orientacion"], c["lado"])
            pilas.setdefault(k, []).append(c["distancia_cm"])
            vecinas[k] = set(c.get("vecinas") or [])
        for (vista, orient, lado), ds in pilas.items():
            filas = _filas(ds)
            if len(filas) < 2:
                continue
            # Una serie encajada entre su vista y otra vista vecina de ese lado no es evidencia de estilo: sus filas las
            # impone el hueco entre las dos, igual que su lado (§10). Con las cotas de los cortes (E-100) quedan fuera así
            # los Ø del corte de la brida, la serie de debajo del eje y la del casquillo con engrase (E-105).
            if lado in vecinas[(vista, orient, lado)]:
                continue
            # Una serie (dos filas o más): su primera fila y sus pasos son estilo.
            primeras.append(filas[0])
            pasos += [b - a for a, b in zip(filas, filas[1:]) if b - a <= PASO_MAX_CM]
            # Lado preferente: un voto por serie, y solo si ninguno de los dos lados posibles tiene otra vista al lado
            # (si lo tiene, el lado lo impone la composición: §10 «salvo vista vecina»). Las cotas sueltas no votan:
            # su lado suele depender del elemento que miden, no del estilo.
            opciones = LADOS_H if orient == "H" else LADOS_V
            if lado in opciones and not set(opciones) & vecinas[(vista, orient, lado)]:
                (lado_h if orient == "H" else lado_v).append(lado)
        if e.get("texto_radial"):
            radial.append(e["texto_radial"] == "kInlineHorizontalDimensionText")
        for n in e.get("notas") or []:
            m = _TOL.search(n) or None
            if m:
                tol.append(m.group(1).strip())
            elif (m2 := _ISO2768.search(n)):
                tol.append(f"ISO 2768-{m2.group(1).lower()}")
        for r in e.get("rugosidades") or []:
            if r.get("general") and (m := _RA.search(r.get("ra") or "")):
                ra.append(float(m.group(1).replace(",", ".")))
    return {"primera_fila_cm": primeras, "paso_fila_cm": pasos, "lado_horizontales": lado_h, "lado_verticales": lado_v,
            "texto_radial_horizontal": radial, "tolerancia_general": tol, "rugosidad_general_ra": ra,
            "isometrica": iso_hay, "isometrica_esquina": iso_esquina, "isometrica_escala_relativa": iso_rel,
            "isometrica_sombreada": iso_sombreada, "campos_cajetin": campos}


def aprender(huellas: list[dict], nombre: str = "Perfil aprendido", base: dict | None = None) -> dict:
    """Perfil aprendido (campos de PerfilEstilo) y confianza de cada parámetro. Lo que no tiene evidencias se queda con
    el valor de `base` (por defecto, el de SyntheticGen 1.0) y confianza baja."""
    base = base or {"Norma": {"PrimeraFilaCm": 1.2, "PasoFilaCm": 0.8, "LadoHorizontales": "Abajo", "LadoVerticales": "Derecha",
                              "SeparacionMinTextoCm": 0.2, "MargenRadialCm": 1.3},
                    "TextoRadialHorizontal": True, "ToleranciaGeneral": "UNE-EN 22768-1 (ISO 2768-m)", "RugosidadGeneralRa": 3.2}
    ev = evidencias(huellas)
    conf = {}
    pf, conf["PrimeraFilaCm"] = _numerico(ev["primera_fila_cm"])
    pa, conf["PasoFilaCm"] = _numerico(ev["paso_fila_cm"])
    lh, conf["LadoHorizontales"] = _categorico(ev["lado_horizontales"])
    lv, conf["LadoVerticales"] = _categorico(ev["lado_verticales"])
    tr, conf["TextoRadialHorizontal"] = _categorico(ev["texto_radial_horizontal"])
    tg, conf["ToleranciaGeneral"] = _categorico(ev["tolerancia_general"])
    rg, conf["RugosidadGeneralRa"] = _categorico(ev["rugosidad_general_ra"])
    hay_iso, conf["Isometrica"] = _categorico(ev["isometrica"])
    isometrica = base.get("Isometrica")
    if hay_iso is not None:
        isometrica = None
        if hay_iso:
            esq, conf["Isometrica.Esquina"] = _categorico(ev["isometrica_esquina"])
            rel, conf["Isometrica.EscalaRelativa"] = _numerico(ev["isometrica_escala_relativa"])
            som, conf["Isometrica.Sombreada"] = _categorico(ev["isometrica_sombreada"])
            # El generador no la pone mayor que las vistas ni por debajo de 0,1 (PerfilEstilo.Validar).
            isometrica = {"Esquina": esq, "EscalaRelativa": round(min(1.0, max(0.1, rel if rel is not None else 0.5)), 2),
                          "Sombreada": bool(som)}
    norma = dict(base["Norma"])
    if pf is not None:
        norma["PrimeraFilaCm"] = round(pf, 2)
    if pa is not None:
        norma["PasoFilaCm"] = round(pa, 2)
    if lh is not None:
        norma["LadoHorizontales"] = NOMBRE_LADO[lh]
    if lv is not None:
        norma["LadoVerticales"] = NOMBRE_LADO[lv]
    # Campos del cajetín que la empresa rellena siempre (E-078).
    obligatorios = sorted(k for k, v in ev["campos_cajetin"].items() if len(v) >= MIN_PLANOS_CAMPO and sum(v) / len(v) >= OBLIGATORIO)
    n_caj = max((len(v) for v in ev["campos_cajetin"].values()), default=0)
    conf["CamposCajetin"] = {"evidencias": n_caj, "nivel": _nivel(n_caj, 1.0) if n_caj >= MIN_PLANOS_CAMPO else "baja"}
    perfil = {
        "Nombre": nombre,
        "Descripcion": f"Aprendido de {len(huellas)} planos (drawing_ai.estilo.aprender).",
        "Norma": norma,
        # V3 (E-098): el lado aprendido se aplica también en bridas, casquillos y escuadras si se aprendió con confianza
        # media o alta; si no, cada familia sigue con su composición.
        "LadoHorizontalesEnTodas": lh is not None and conf["LadoHorizontales"]["nivel"] != "baja",
        "LadoVerticalesEnTodas": lv is not None and conf["LadoVerticales"]["nivel"] != "baja",
        "TextoRadialHorizontal": base["TextoRadialHorizontal"] if tr is None else bool(tr),
        "ToleranciaGeneral": tg or base["ToleranciaGeneral"],
        "RugosidadGeneralRa": rg if rg is not None else base["RugosidadGeneralRa"],
        "Plantilla": None,
        "Isometrica": isometrica,
        "CamposCajetin": obligatorios if n_caj >= MIN_PLANOS_CAMPO else base.get("CamposCajetin"),
    }
    return {"perfil": perfil, "confianza": conf, "planos": len(huellas)}


def comparar(aprendido: dict, verdadero: dict) -> dict:
    """Error de cada parámetro frente al perfil verdadero: mm en los numéricos, acierto en los categóricos."""
    a, v = aprendido, verdadero
    out = {}
    for k in ("PrimeraFilaCm", "PasoFilaCm"):
        out[k] = round(abs(a["Norma"][k] - v["Norma"][k]) * 10, 2)        # mm
    for k in ("LadoHorizontales", "LadoVerticales"):
        out[k] = a["Norma"][k] == v["Norma"][k]
    for k in ("TextoRadialHorizontal", "ToleranciaGeneral", "RugosidadGeneralRa"):
        out[k] = a[k] == v[k]
    ia, iv = a.get("Isometrica"), v.get("Isometrica")
    out["Isometrica"] = (ia is None) == (iv is None) and (ia is None or (ia["Esquina"] == iv["Esquina"]
                                                                      and ia["Sombreada"] == iv["Sombreada"]))
    return out
