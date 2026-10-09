"""Revisor automático de planos (V8, E-073): juicio de estilo frente al perfil de la empresa e informe de revisión.

Entrada: el <plano>.revision.json que escribe `SyntheticGen --revisar` (código propio): por cada hoja, la legibilidad
(control propio), las circunferencias que ninguna cota o nota define y las evidencias de estilo. Con un perfil de estilo
(el que aprende drawing_ai.estilo.aprender de los planos de la empresa), señala además lo que se aparta de su forma de
acotar y los campos del cajetín que la empresa rellena siempre y están vacíos. Comprueba también que la escala que indica
el plano (nota o cajetín) sea la de sus vistas (E-078). No cambia nada del plano: da una lista para revisar.
"""
from __future__ import annotations

import html
import re

from drawing_ai.estilo.aprender import NOMBRE_LADO, evidencias

TOL_FILA_CM = 0.2      # 2 mm: una primera fila más cerca o más lejos se nota a simple vista
TOL_PASO_CM = 0.15     # 1,5 mm entre filas


def _n(x: float, decimales: int | None = 1) -> str:
    """Número con coma decimal (mm), como en el plano."""
    return (f"{x:.{decimales}f}" if decimales is not None else f"{x:g}").replace(".", ",")


_ESCALA_NOTA = re.compile(r"(?:escala|scale)\s*:?\s*(\d+(?:[.,]\d+)?)\s*:\s*(\d+(?:[.,]\d+)?)", re.I)
_ESCALA = re.compile(r"^\s*(\d+(?:[.,]\d+)?)\s*:\s*(\d+(?:[.,]\d+)?)\s*$")
TOL_ESCALA = 0.005     # relativa: 1:2 frente a 0,5 con redondeos


def _num(t: str) -> float:
    return float(t.replace(",", "."))


def _escala(s: float) -> str:
    return f"{_n(s, None)}:1" if s >= 1 else f"1:{_n(round(1 / s, 3), None)}"


def escalas_indicadas(estilo: dict) -> list[float]:
    """Escalas que el plano dice tener: «Escala 1:2» en una nota, o un campo de escala del cajetín con un valor «1:2»."""
    out = []
    for n in estilo.get("notas") or []:
        out += [_num(a) / _num(b) for a, b in _ESCALA_NOTA.findall(n) if _num(b) > 0]
    for c in estilo.get("cajetin") or []:
        if re.search(r"escala|scale", f"{c.get('campo', '')} {c.get('etiqueta', '')}", re.I) and (m := _ESCALA.match(c.get("valor") or "")):
            if _num(m.group(2)) > 0:
                out.append(_num(m.group(1)) / _num(m.group(2)))
    return sorted(set(round(x, 6) for x in out))


def escala_incoherente(estilo: dict) -> list[str]:
    """Escalas indicadas que no tiene ninguna vista principal (ni isométrica ni de detalle, que llevan su propia escala)."""
    vistas = [v["escala"] for v in estilo.get("vistas") or [] if v.get("tipo") in ("orto", "corte") and (v.get("escala") or 0) > 0]
    if not vistas:
        return []
    reales = sorted(set(round(v, 6) for v in vistas))
    return [f"El plano indica escala {_escala(s)} y ninguna vista está a esa escala (las vistas: {', '.join(_escala(v) for v in reales)})."
            for s in escalas_indicadas(estilo) if not any(abs(v / s - 1) <= TOL_ESCALA for v in reales)]


def campos_vacios(estilo: dict, perfil: dict) -> list[str]:
    """Campos del cajetín que la empresa rellena siempre (perfil) y en este plano están vacíos o no existen."""
    cajetin = {c["campo"]: c for c in estilo.get("cajetin") or []}
    if not cajetin:
        return []
    out = []
    for campo in perfil.get("CamposCajetin") or []:
        c = cajetin.get(campo)
        if c is None:
            out.append(f"El cajetín no tiene el campo «{campo}», que la empresa rellena siempre (¿otra plantilla?).")
        elif not (c.get("valor") or "").strip():
            out.append(f"Campo «{c.get('etiqueta') or campo}» del cajetín sin rellenar; la empresa lo rellena siempre.")
    return out


def desviaciones_estilo(estilo: dict, perfil: dict) -> list[str]:
    """Lo que se aparta del perfil de la empresa en una hoja: primera fila y paso de las series, lado de las series, texto
    de Ø y radios, tolerancia general, rugosidad general y vista isométrica."""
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
    # Isométrica (E-077): solo si el perfil la pide (un perfil sin ella puede ser uno sin evidencias).
    iso = perfil.get("Isometrica")
    if iso and ev["isometrica"] == [False]:
        out.append(f"El plano no tiene vista isométrica; la empresa la pone ({_ESQUINA.get(iso.get('Esquina'), iso.get('Esquina'))}).")
    elif iso and ev["isometrica_esquina"] and ev["isometrica_esquina"][0] != iso.get("Esquina"):
        out.append(f"Isométrica {_ESQUINA.get(ev['isometrica_esquina'][0])}; la empresa la pone {_ESQUINA.get(iso.get('Esquina'), iso.get('Esquina'))}.")
    return out


_ESQUINA = {"ArribaDerecha": "arriba a la derecha", "ArribaIzquierda": "arriba a la izquierda",
            "AbajoDerecha": "abajo a la derecha", "AbajoIzquierda": "abajo a la izquierda"}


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
        escala = escala_incoherente(h.get("estilo") or {})
        cajetin = campos_vacios(h.get("estilo") or {}, perfil) if perfil else []
        if h.get("sin_cotas"):
            avisos.insert(0, "La hoja no tiene ninguna cota: no es un plano de fabricación acotado y no se buscan las cotas que faltan.")
        hojas.append({"hoja": h.get("hoja"), "cotas": h.get("cotas"), "errores": errores, "avisos": avisos,
                      "sin_acotar": sin_acotar, "estilo": estilo, "escala": escala, "cajetin": cajetin,
                      "marcas": h.get("marcas") or [], "dibujo": h.get("dibujo")})
    # La escala equivocada es grave (se mediría mal sobre el papel); un campo del cajetín vacío, no: se completa.
    graves = sum(len(x["errores"]) + len(x["sin_acotar"]) + len(x["escala"]) for x in hojas)
    estilo = sum(len(x["estilo"]) for x in hojas)
    cajetin = sum(len(x["cajetin"]) for x in hojas)
    avisos = sum(len(x["avisos"]) for x in hojas)
    nota = ("Revisar" if graves else "Revisar el estilo" if estilo else "Completar el cajetín" if cajetin
            else "Con avisos" if avisos else "Sin incidencias")
    return {"plano": revision.get("plano"), "archivo": revision.get("archivo"), "fecha": revision.get("fecha"),
            "perfil": (perfil or {}).get("Nombre"), "hojas": hojas,
            "resumen": {"nota": nota, "graves": graves, "estilo": estilo, "cajetin": cajetin, "avisos": avisos}}


CSS = """body{font-family:system-ui,Segoe UI,Arial,sans-serif;margin:0;background:#f6f7f9;color:#1d2330}
main{max-width:980px;margin:0 auto;padding:24px 16px}h1{font-size:22px;margin:0 0 4px}h2{font-size:17px;margin:24px 0 8px}
.sub{color:#5b6475;font-size:13px}.nota{display:inline-block;padding:4px 10px;border-radius:12px;font-weight:600}
.ok{background:#e3f4e8;color:#17663a}.rev{background:#fdecea;color:#a3271c}.est{background:#fff4e0;color:#8a5a00}
ul{margin:4px 0 0 18px;padding:0}li{margin:3px 0}.vacio{color:#5b6475}
ol.marcas{margin:8px 0 0 22px;padding:0}ol.marcas li{margin:3px 0}.m{display:inline-block;width:10px;height:10px;border-radius:5px;margin-right:6px}"""


COLOR_MARCA = {"error": "#c62828", "falta": "#6a1b9a", "aviso": "#e07b00"}


def esquema_svg(dibujo: dict, marcas: list[dict]) -> str:
    """Esquema de la hoja (curvas de las vistas, líneas y textos de las cotas, notas) con las marcas numeradas encima."""
    w, h = dibujo["ancho"], dibujo["alto"]
    y = lambda v: round(h - v, 3)
    e = lambda v: html.escape(str(v))
    p = [f"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {w} {h}' style='width:100%;height:auto;background:#fff;border:1px solid #dde'>",
         f"<rect x='0' y='0' width='{w}' height='{h}' fill='none' stroke='#c8ccd4' stroke-width='0.04'/>"]
    u = dibujo.get("util")
    if u:
        p.append(f"<rect x='{u[0]}' y='{y(u[3])}' width='{round(u[1] - u[0], 3)}' height='{round(u[3] - u[2], 3)}' fill='none' stroke='#dfe3ea' stroke-width='0.03' stroke-dasharray='0.3 0.2'/>")
    p.append("<g stroke='#8a939e' stroke-width='0.025' fill='none'>" + "".join(
        f"<line x1='{t[0]}' y1='{y(t[1])}' x2='{t[2]}' y2='{y(t[3])}'/>" for t in dibujo.get("tramos") or []) + "</g>")
    p.append("<g stroke='#7c9cc0' stroke-width='0.015' fill='none'>" + "".join(
        f"<line x1='{t[0]}' y1='{y(t[1])}' x2='{t[2]}' y2='{y(t[3])}'/>" for c in dibujo.get("cotas") or [] for t in c.get("lineas") or []) + "</g>")
    for c in (dibujo.get("cotas") or []) + (dibujo.get("notas") or []):
        cj = c.get("caja")
        if cj:
            alto = max(0.18, min(0.45, (cj[3] - cj[2]) * 0.8))
            p.append(f"<text x='{round((cj[0] + cj[1]) / 2, 3)}' y='{y((cj[2] + cj[3]) / 2 - alto * 0.35)}' font-size='{round(alto, 3)}' "
                     f"text-anchor='middle' fill='#33475b' font-family='Arial'>{e((c.get('texto') or '')[:40])}</text>")
    for i, m in enumerate(marcas, 1):
        col = COLOR_MARCA.get(m.get("tipo"), "#c62828")
        if m.get("circulo"):
            cx, cy, r = m["circulo"]
            p.append(f"<circle cx='{cx}' cy='{y(cy)}' r='{max(r, 0.25) + 0.12}' fill='none' stroke='{col}' stroke-width='0.07'/>")
            lx, ly = cx + max(r, 0.25) + 0.2, y(cy) - max(r, 0.25) - 0.1
        else:
            x0, x1, y0, y1 = m["caja"]
            p.append(f"<rect x='{round(x0 - 0.1, 3)}' y='{y(y1 + 0.1)}' width='{round(x1 - x0 + 0.2, 3)}' height='{round(y1 - y0 + 0.2, 3)}' "
                     f"fill='none' stroke='{col}' stroke-width='0.07' rx='0.1'/>")
            lx, ly = x1 + 0.25, y(y1 + 0.15)
        p.append(f"<circle cx='{round(lx, 3)}' cy='{round(ly, 3)}' r='0.28' fill='{col}'/>"
                 f"<text x='{round(lx, 3)}' y='{round(ly + 0.12, 3)}' font-size='0.34' text-anchor='middle' fill='#fff' font-family='Arial' font-weight='bold'>{i}</text>")
    p.append("</svg>")
    return "".join(p)


def a_html(inf: dict) -> str:
    e = lambda v: html.escape(str(v))
    r = inf["resumen"]
    cls = {"Sin incidencias": "ok", "Con avisos": "ok", "Revisar el estilo": "est", "Completar el cajetín": "est"}.get(r["nota"], "rev")
    h = ["<!doctype html><html lang='es'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>",
         f"<title>Revisión {e(inf['plano'])}</title><style>{CSS}</style></head><body><main>",
         f"<h1>Revisión del plano · {e(inf['plano'])}</h1>",
         f"<p class='sub'>{e(inf['archivo'])} · {e(inf['fecha'])} · perfil de estilo: {e(inf['perfil'] or 'sin perfil (solo norma y legibilidad)')}</p>",
         f"<p><span class='nota {cls}'>{e(r['nota'])}</span></p>"]
    secciones = (("errores", "Legibilidad: errores"), ("sin_acotar", "Posibles cotas que faltan"), ("escala", "Escala"),
                 ("estilo", "Desviaciones del estilo de la empresa"), ("cajetin", "Cajetín"), ("avisos", "Avisos"))
    for hoja in inf["hojas"]:
        if len(inf["hojas"]) > 1:
            h.append(f"<h2>Hoja {e(hoja['hoja'])}</h2>")
        if hoja.get("dibujo"):
            marcas = hoja.get("marcas") or []
            h.append("<h2>Dónde están</h2>" + esquema_svg(hoja["dibujo"], marcas))
            if marcas:
                h.append("<ol class='marcas'>" + "".join(
                    f"<li><span class='m' style='background:{COLOR_MARCA.get(m.get('tipo'), '#c62828')}'></span>{e(m['mensaje'])}</li>" for m in marcas) + "</ol>")
        for clave, titulo in secciones:
            items = hoja.get(clave) or []
            h.append(f"<h2>{titulo}</h2>" + ("<ul>" + "".join(f"<li>{e(x)}</li>" for x in items) + "</ul>" if items
                                             else "<p class='vacio'>Nada que señalar.</p>"))
    h.append("<p class='sub'>Revisión automática: señala lo que conviene mirar; la decisión es de quien firma el plano.</p>")
    h.append("</main></body></html>")
    return "".join(h)


NOTAS = ("Revisar", "Revisar el estilo", "Completar el cajetín", "Con avisos", "Sin incidencias")
CLASE_NOTA = {"Sin incidencias": "ok", "Con avisos": "ok", "Revisar el estilo": "est", "Completar el cajetín": "est"}
TIPOS = (("errores", "errores de legibilidad"), ("sin_acotar", "posibles cotas que faltan"), ("escala", "escalas que no son las de las vistas"),
         ("estilo", "desviaciones del estilo"), ("cajetin", "campos del cajetín sin rellenar"), ("avisos", "avisos (cruces, cotas repetidas…)"))


def resumen_carpeta(informes: list[dict]) -> dict:
    """Resumen de la revisión de una carpeta (E-084): planos por nota, problemas de cada tipo y en cuántos planos aparecen."""
    por_nota = {n: sum(1 for i in informes if i["resumen"]["nota"] == n) for n in NOTAS}
    tipos = {}
    for clave, _ in TIPOS:
        cuenta = [sum(len(h.get(clave) or []) for h in i["hojas"]) for i in informes]
        tipos[clave] = {"problemas": sum(cuenta), "planos": sum(1 for c in cuenta if c)}
    return {"planos": len(informes), "por_nota": por_nota, "tipos": tipos}


def indice_html(informes: list[dict]) -> str:
    """Índice de la revisión de una carpeta: resumen y planos ordenados de más a menos grave, con enlace a su informe."""
    e = lambda v: html.escape(str(v))
    r = resumen_carpeta(informes)
    orden = sorted(informes, key=lambda i: (NOTAS.index(i["resumen"]["nota"]) if i["resumen"]["nota"] in NOTAS else 0,
                                            -i["resumen"]["graves"], -i["resumen"]["estilo"], i["plano"] or ""))
    h = ["<!doctype html><html lang='es'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>",
         f"<title>Revisión de planos</title><style>{CSS} table{{border-collapse:collapse;width:100%}}td,th{{padding:6px;border-bottom:1px solid #dde;text-align:left}}"
         ".tarjetas{display:flex;flex-wrap:wrap;gap:12px;margin:12px 0}.tarjeta{background:#fff;border:1px solid #dde;border-radius:10px;padding:10px 14px;min-width:150px}"
         ".cifra{font-size:24px;font-weight:700}</style></head><body><main>",
         f"<h1>Revisión de {r['planos']} planos</h1>",
         "<div class='tarjetas'>" + "".join(
             f"<div class='tarjeta'><div class='cifra'>{r['por_nota'][n]}</div><span class='nota {CLASE_NOTA.get(n, 'rev')}'>{e(n)}</span></div>"
             for n in NOTAS if r["por_nota"][n]) + "</div>",
         "<h2>Problemas encontrados</h2><table><tr><th>Tipo</th><th>Problemas</th><th>Planos</th></tr>" + "".join(
             f"<tr><td>{e(t)}</td><td>{r['tipos'][k]['problemas']}</td><td>{r['tipos'][k]['planos']}</td></tr>" for k, t in TIPOS) + "</table>",
         "<h2>Planos</h2><table><tr><th>Plano</th><th>Nota</th><th>Errores y cotas que faltan</th><th>Estilo</th><th>Cajetín</th><th>Avisos</th></tr>"]
    for inf in orden:
        s = inf["resumen"]
        h.append(f"<tr><td><a href='{e(inf['plano'])}.html'>{e(inf['plano'])}</a></td>"
                 f"<td><span class='nota {CLASE_NOTA.get(s['nota'], 'rev')}'>{e(s['nota'])}</span></td>"
                 f"<td>{s['graves']}</td><td>{s['estilo']}</td><td>{s.get('cajetin', 0)}</td><td>{s['avisos']}</td></tr>")
    h.append("</table><p class='sub'>Revisión automática: señala lo que conviene mirar; la decisión es de quien firma el plano.</p></main></body></html>")
    return "".join(h)
