"""Revisor automático de planos (V8, E-073): juicio de estilo frente al perfil de la empresa e informe de revisión.

Entrada: el <plano>.revision.json que escribe `SyntheticGen --revisar` (código propio): por cada hoja, la legibilidad
(control propio), las circunferencias que ninguna cota o nota define y las evidencias de estilo. Con un perfil de estilo
(el que aprende drawing_ai.estilo.aprender de los planos de la empresa), señala además lo que se aparta de su forma de
acotar. No cambia nada del plano: da una lista para revisar.
"""
from __future__ import annotations

import html

from drawing_ai.estilo.aprender import NOMBRE_LADO, evidencias

TOL_FILA_CM = 0.2      # 2 mm: una primera fila más cerca o más lejos se nota a simple vista
TOL_PASO_CM = 0.15     # 1,5 mm entre filas


def _n(x: float, decimales: int | None = 1) -> str:
    """Número con coma decimal (mm), como en el plano."""
    return (f"{x:.{decimales}f}" if decimales is not None else f"{x:g}").replace(".", ",")


def desviaciones_estilo(estilo: dict, perfil: dict) -> list[str]:
    """Lo que se aparta del perfil de la empresa en una hoja: primera fila y paso de las series, lado de las series, texto
    de Ø y radios, tolerancia general y rugosidad general."""
    ev = evidencias([{"estilo": estilo}])
    norma = perfil.get("Norma") or {}
    out = []
    pf, pa = norma.get("PrimeraFilaCm"), norma.get("PasoFilaCm")
    if pf is not None:
        for d in ev["primera_fila_cm"]:
            if abs(d - pf) > TOL_FILA_CM:
                out.append(f"Primera fila de una serie a {_n(d * 10)} mm de la vista; la empresa la pone a {_n(pf * 10)} mm.")
    if pa is not None:
        malos = [p for p in ev["paso_fila_cm"] if abs(p - pa) > TOL_PASO_CM]
        if malos:
            out.append(f"{len(malos)} paso(s) entre filas distinto(s) de {_n(pa * 10)} mm (p. ej., {_n(malos[0] * 10)} mm).")
    for lados, clave, que in ((ev["lado_horizontales"], "LadoHorizontales", "horizontales"),
                              (ev["lado_verticales"], "LadoVerticales", "verticales")):
        esperado = norma.get(clave)
        otros = [x for x in lados if esperado and NOMBRE_LADO[x] != esperado]
        if otros:
            out.append(f"{len(otros)} serie(s) de cotas {que} por {otros[0]}; la empresa las pone por {esperado.lower()}.")
    th = perfil.get("TextoRadialHorizontal")
    if th is not None and ev["texto_radial_horizontal"] and ev["texto_radial_horizontal"][0] != th:
        out.append("Texto de Ø y radios " + ("alineado con la directriz" if th is False else "no horizontal")
                   + f"; la empresa lo pone {'horizontal' if th else 'alineado con la directriz'}.")
    tg = perfil.get("ToleranciaGeneral")
    if tg:
        if not ev["tolerancia_general"]:
            out.append(f"El plano no indica la tolerancia general (la de la empresa es «{tg}»).")
        elif all(t != tg for t in ev["tolerancia_general"]):
            out.append(f"Tolerancia general «{ev['tolerancia_general'][0]}»; la de la empresa es «{tg}».")
    ra = perfil.get("RugosidadGeneralRa")
    if ra is not None and ev["rugosidad_general_ra"] and all(abs(x - ra) > 1e-6 for x in ev["rugosidad_general_ra"]):
        out.append(f"Rugosidad general Ra {_n(ev['rugosidad_general_ra'][0], None)}; la de la empresa es Ra {_n(ra, None)}.")
    return out


def informe(revision: dict, perfil: dict | None = None) -> dict:
    """Informe de revisión de un plano: por hoja, errores y avisos de legibilidad, circunferencias sin acotar y
    desviaciones del estilo de la empresa, con una nota global."""
    hojas = []
    for h in revision.get("hojas") or []:
        inc = (h.get("legibilidad") or {}).get("Incidencias") or []
        errores = [i.split(": ", 1)[-1] for i in inc if i.startswith("Error/")]
        avisos = [i.split(": ", 1)[-1] for i in inc if not i.startswith("Error/")]
        sin_acotar = [f"{'Circunferencia de centros' if s.get('centros') else 'Circunferencia'} de Ø {_n(s['diametro_mm'], None)} mm sin cota ni nota que la defina, en la vista {s['vista']}"
                      + (f" ({s['circunferencias']} iguales)" if s.get("circunferencias", 1) > 1 else "") + "."
                      for s in h.get("sin_acotar") or []]
        sin_acotar += [f"Cilindro de Ø {_n(c['diametro_mm'], None)} mm de la pieza sin cota ni nota que lo defina en el plano." for c in h.get("cilindros_sin_cota") or []]
        avisos += [f"Cota repetida: el Ø {_n(c['diametro_mm'], None)} mm del mismo cilindro está acotado {c['veces']} veces (UNE-EN ISO 129-1: cada medida, una sola vez)."
                   for c in h.get("cotas_repetidas") or []]
        estilo = desviaciones_estilo(h.get("estilo") or {}, perfil) if perfil else []
        if h.get("sin_cotas"):
            avisos.insert(0, "La hoja no tiene ninguna cota: no es un plano de fabricación acotado y no se buscan las cotas que faltan.")
        hojas.append({"hoja": h.get("hoja"), "cotas": h.get("cotas"), "errores": errores, "avisos": avisos,
                      "sin_acotar": sin_acotar, "estilo": estilo})
    graves = sum(len(x["errores"]) + len(x["sin_acotar"]) for x in hojas)
    estilo = sum(len(x["estilo"]) for x in hojas)
    avisos = sum(len(x["avisos"]) for x in hojas)
    nota = "Revisar" if graves else ("Revisar el estilo" if estilo else ("Con avisos" if avisos else "Sin incidencias"))
    return {"plano": revision.get("plano"), "archivo": revision.get("archivo"), "fecha": revision.get("fecha"),
            "perfil": (perfil or {}).get("Nombre"), "hojas": hojas,
            "resumen": {"nota": nota, "graves": graves, "estilo": estilo, "avisos": avisos}}


CSS = """body{font-family:system-ui,Segoe UI,Arial,sans-serif;margin:0;background:#f6f7f9;color:#1d2330}
main{max-width:980px;margin:0 auto;padding:24px 16px}h1{font-size:22px;margin:0 0 4px}h2{font-size:17px;margin:24px 0 8px}
.sub{color:#5b6475;font-size:13px}.nota{display:inline-block;padding:4px 10px;border-radius:12px;font-weight:600}
.ok{background:#e3f4e8;color:#17663a}.rev{background:#fdecea;color:#a3271c}.est{background:#fff4e0;color:#8a5a00}
ul{margin:4px 0 0 18px;padding:0}li{margin:3px 0}.vacio{color:#5b6475}"""


def a_html(inf: dict) -> str:
    e = lambda v: html.escape(str(v))
    r = inf["resumen"]
    cls = {"Sin incidencias": "ok", "Con avisos": "ok", "Revisar el estilo": "est"}.get(r["nota"], "rev")
    h = ["<!doctype html><html lang='es'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>",
         f"<title>Revisión {e(inf['plano'])}</title><style>{CSS}</style></head><body><main>",
         f"<h1>Revisión del plano · {e(inf['plano'])}</h1>",
         f"<p class='sub'>{e(inf['archivo'])} · {e(inf['fecha'])} · perfil de estilo: {e(inf['perfil'] or 'sin perfil (solo norma y legibilidad)')}</p>",
         f"<p><span class='nota {cls}'>{e(r['nota'])}</span></p>"]
    secciones = (("errores", "Legibilidad: errores"), ("sin_acotar", "Posibles cotas que faltan"),
                 ("estilo", "Desviaciones del estilo de la empresa"), ("avisos", "Avisos"))
    for hoja in inf["hojas"]:
        if len(inf["hojas"]) > 1:
            h.append(f"<h2>Hoja {e(hoja['hoja'])}</h2>")
        for clave, titulo in secciones:
            items = hoja[clave]
            h.append(f"<h2>{titulo}</h2>" + ("<ul>" + "".join(f"<li>{e(x)}</li>" for x in items) + "</ul>" if items
                                             else "<p class='vacio'>Nada que señalar.</p>"))
    h.append("<p class='sub'>Revisión automática: señala lo que conviene mirar; la decisión es de quien firma el plano.</p>")
    h.append("</main></body></html>")
    return "".join(h)
