"""Informe de justificación de un plano (V2, con D3): para cada cota, por qué está (regla y norma), cómo se ha decidido
cada aspecto (nivel A/B/C), si su valor se ha medido en el modelo y qué avisos de calidad la afectan; para el plano, las
vistas con su motivo y la nota de calidad (QA y validador A).

Solo lee lo que el generador ya registra en pieza.json, el catálogo de reglas (docs/normativa/catalogo_reglas.json) y la
fila del scorecard del validador A. No inventa apartados de norma: mientras el autor no los contraste, salen como
pendientes.
"""
from __future__ import annotations

import html
import re

NIVEL = {"Restriccion": "A", "Heuristica": "B", "Estilo": "C"}
NOMBRE_NIVEL = {"A": "restricción", "B": "heurística", "C": "estilo"}
DECISIONES = [("existencia", "Existencia"), ("representacion", "Representación"), ("vista", "Vista"),
              ("referencia", "Referencia"), ("colocacion", "Colocación")]
# columnas del scorecard del validador A que se muestran como nota de calidad
SCORECARD = [("completitud_pct", "Completitud (%)"), ("correccion_geom_pct", "Valores correctos (%)"),
             ("redundancia", "Cotas redundantes"), ("duplicados", "Cotas duplicadas"),
             ("texto_sobre_linea", "Textos sobre líneas (R-G3)"), ("solape", "Solapes de texto"),
             ("cruce_linea", "Cruces de líneas"), ("fuera_de_hoja", "Fuera de la hoja")]
# Lo que decide «Revisar». Los duplicados se muestran pero no cuentan: en las escuadras, la situación Z en dos vistas es
# un falso positivo documentado del validador (ESTADO, D6).
GRAVES = ("texto_sobre_linea", "solape", "fuera_de_hoja")
IMPORTANCIA = {"Funcional": "funcional", "Fabricacion": "fabricación", "Inspeccion": "inspección", "Informativa": "informativa"}


def texto_visible(cota: dict) -> str:
    """Texto de la cota como se lee en el plano: Inventor guarda el Ø de las cotas diametrales como «n» (fuente GDT)."""
    t = cota.get("Texto") or ""
    if cota.get("Tipo") == "diametro" and re.match(r"n\d", t):
        return "Ø" + t[1:]
    return t


def _regla_id(texto: str | None) -> str:
    return (texto or "").split(" ")[0]


def _avisos(cota: dict, incidencias: list[str]) -> list[str]:
    t = cota.get("Texto")
    if not t:
        return []
    return [re.sub(r"^\w+/[\w-]+:\s*", "", x) for x in incidencias if f"'{t}'" in x]


PERFIL_DEFECTO = "UNE-EN ISO (TFG, SyntheticGen 1.0)"
NORMA_TOLERANCIA = "UNE-EN 22768-1"
CAMPO_APROBACION = "«Approved by» del cajetín (UNE-EN ISO 7200)"
NO_GARANTIA = ("Este informe registra cómo se ha hecho el plano y con qué normas y ediciones; no certifica su conformidad "
               "con ellas. La aprobación es de quien firma el cajetín.")


def registro(pieza: dict, catalogo: dict | None, cotas: list[dict]) -> dict:
    """Registro de revisión del plano (E-118): versiones del motor, del catálogo y de los perfiles; ediciones de las
    normas usadas; reglas aplicadas con su severidad; avisos, y el campo del cajetín de quien lo aprueba. Sirve como
    evidencia de un sistema de calidad (ISO 9001); no es una garantía de conformidad con las normas."""
    cat = catalogo or {}
    reglas = {r["id"]: r for r in cat.get("reglas", [])}
    ediciones = {e["norma"]: e for e in cat.get("normas", [])}
    aplicadas = sorted({c["regla"] for c in cotas if c.get("regla")})
    usadas = {n.strip() for rid in aplicadas for norma in reglas.get(rid, {}).get("normas", []) for n in norma.split("/")}
    usadas |= {n.strip() for c in cotas for n in (c.get("norma") or "").split("/") if n.strip()}
    usadas.add(NORMA_TOLERANCIA)                      # la de la nota general, en todos los planos
    avisos = []
    tg = pieza.get("tolerancia_general") or {}
    if not pieza.get("sintetico") and not tg.get("declarada"):
        avisos.append(f"La empresa no ha declarado su tolerancia general en el perfil: la nota del plano dice "
                      f"«{tg.get('texto') or 'la del perfil por defecto'}», que es la del perfil por defecto. Compruébala antes de "
                      "aprobar el plano.")
    if tg.get("admitida") is False:
        avisos.append(f"La tolerancia general «{tg.get('texto')}» no es una clase de la ISO 2768-1 (f, m, c o v).")
    for n in sorted(usadas):
        e = ediciones.get(n)
        if not e:
            continue
        if e.get("anulada"):
            avisos.append(f"{n}: la {e.get('edicion_iso')} está anulada en ISO; la sustituye {e.get('sustituta_iso')}. "
                          "Comprueba la norma UNE vigente.")
        elif e.get("sustituta_iso"):
            avisos.append(f"{n}: la {e.get('edicion_iso')} se va a sustituir ({e.get('sustituta_iso')}). Cuando se "
                          "publique, hay que revisar las reglas y la nota que la citan.")
    norma = pieza.get("norma")
    return {
        "motor": pieza.get("generador"),
        "catalogo": cat.get("version"),
        "ediciones_version": cat.get("ediciones_version"),
        "perfil_estilo": pieza.get("perfil") or PERFIL_DEFECTO,
        "perfil_norma": (f"{norma.get('sistema')}, {norma.get('proyeccion')}, {norma.get('unidades')} "
                         f"(perfil de norma {norma.get('version')})") if norma else None,
        "normas": [{"norma": n, "edicion_iso": (ediciones.get(n) or {}).get("edicion_iso") or "[PENDIENTE: comprobar]",
                    "edicion_une": (ediciones.get(n) or {}).get("edicion_une") or "[PENDIENTE: comprobar]",
                    "estado_iso": (ediciones.get(n) or {}).get("estado_iso")} for n in sorted(usadas)],
        "reglas_aplicadas": [{"id": rid, "severidad": reglas.get(rid, {}).get("severidad"),
                              "version": reglas.get(rid, {}).get("version")} for rid in aplicadas],
        "avisos": avisos,
        "aprobacion": {"campo": CAMPO_APROBACION, "valor": pieza.get("aprobado_por")},
    }


def informe(pieza: dict, catalogo: dict | None = None, scorecard: dict | None = None) -> dict:
    cat = {r["id"]: r for r in (catalogo or {}).get("reglas", [])}
    intenciones = {i.get("Id"): i for i in pieza.get("intenciones") or []}
    # Control de calidad: el propio del producto (E-069) si el plano lo tiene; si no, el QA reutilizado que usa la
    # investigación del TFG (campo «qa_3ddescomposer» de los planos de investigación).
    qa = pieza.get("control") or pieza.get("qa_3ddescomposer") or {}
    instrumento = "control propio" if pieza.get("control") else ("QA de investigación (reutilizado)" if qa else None)
    incidencias = qa.get("Incidencias") or []
    cotas = []
    for c in pieza.get("cotas") or []:
        # Las filas de una tabla de taladros (TT-A1…) heredan la intención de la tabla (TT), E-061.
        i = intenciones.get(c.get("Id")) or intenciones.get(str(c.get("Id")).split("-")[0], {})
        rid = _regla_id(c.get("Regla"))
        r = cat.get(rid, {})
        niveles = {k: NIVEL.get(v, "?") for k, v in (i.get("NivelesDecision") or {}).items()}
        cotas.append({
            "id": c.get("Id"),
            "texto": texto_visible(c),
            "tipo": c.get("Tipo"),
            "elemento": c.get("Feature"),
            "vista": c.get("Vista"),
            "zona": c.get("Zona"),
            "valor_esperado_mm": c.get("ValorEsperadoMm"),
            "valor_medido_mm": c.get("ValorMedidoMm"),
            "medida_ok": bool(c.get("Ok")),
            "estado": c.get("Estado") or i.get("Estado"),
            "motivo": c.get("Motivo"),
            "regla": rid,
            "regla_texto": r.get("descripcion") or (c.get("Regla") or "")[len(rid):].strip(),
            "norma": c.get("Norma"),
            "apartado": r.get("apartado"),
            "contrastada": bool(r.get("contrastada")),
            "fuente": c.get("FuenteRegla"),
            "niveles": niveles,
            "importancia": i.get("Importancia"),
            "prioridad": c.get("Prioridad"),
            "historial": i.get("Historial") or [],
            "movida_mm": c.get("MovidaMm"),
            "avisos": _avisos(c, incidencias),
        })
    glob = pieza.get("colocacion_global") or {}
    validadas = sum(1 for c in cotas if c["estado"] == "Validada" and c["medida_ok"])
    sc = {k: scorecard.get(k) for k, _ in SCORECARD} if scorecard else {}
    graves = sum(_num(sc.get(k)) for k in GRAVES) + int(glob.get("ConViolacionDura") or 0) + int(qa.get("Errores") or 0)
    # Pieza leída de un modelo que el generador no hizo (E-051): lo no reconocido no está acotado.
    lectura = pieza.get("lectura") or None
    no_reconocido = (lectura or {}).get("no_reconocido") or []
    # Una intención aceptada que no acaba validada es una cota prevista que el plano no tiene o cuyo valor no coincide con
    # el modelo (en los 240 sintéticos no ocurre; sí en piezas leídas, E-052).
    pendientes = [{"id": i.get("Id"), "feature": i.get("Feature"), "estado": i.get("Estado"), "motivo": i.get("Motivo")}
                  for i in intenciones.values() if i.get("Estado") not in (None, "Validada", "Rechazada")]
    revisar = graves > 0 or validadas < len(cotas) or bool(no_reconocido) or bool(pendientes)
    niveles_c = sum(1 for c in cotas for v in c["niveles"].values() if v == "C")
    return {
        "pieza": pieza.get("id"),
        "familia": pieza.get("familia"),
        "generador": pieza.get("generador"),
        "perfil": pieza.get("perfil"),         # perfil de estilo (V3); los planos anteriores a E-046 no lo registran
        "fecha": pieza.get("fecha"),
        "sintetico": bool(pieza.get("sintetico")),
        "verificado_por_humano": bool(pieza.get("verificado_por_humano")),
        "hoja": pieza.get("hoja") or {},
        "vistas": [{"rol": v.get("Rol"), "corte": bool(v.get("EsCorte")), "motivo": v.get("Motivo")}
                   for v in pieza.get("plan_vistas") or []],
        "escalas": sorted({v.get("Escala") for v in pieza.get("vistas") or [] if v.get("Escala")}),
        "cotas": cotas,
        "resumen": {
            "cotas": len(cotas),
            "medidas_en_modelo": validadas,
            "reglas": len({c["regla"] for c in cotas if c["regla"]}),
            "reglas_contrastadas": len({c["regla"] for c in cotas if c["contrastada"]}),
            "decisiones_de_estilo": niveles_c,
            "qa_puntuacion": qa.get("Puntuacion"),
            "qa_errores": qa.get("Errores"),
            "qa_avisos": qa.get("Avisos"),
            "qa_instrumento": instrumento,
            "violaciones_duras": glob.get("ConViolacionDura"),
            "conflictos_sin_resolver": glob.get("ConflictosSinResolver"),
            "scorecard": sc,
            "nota": ("Sin plano (error)" if pieza.get("estado") == "error"
                     else "Sin plano (no es de la familia)" if pieza.get("estado") == "no_leida"
                     else "Revisar" if revisar else "Sin incidencias graves"),
        },
        "avisos_qa": incidencias,
        "origen": pieza.get("origen"),
        "lectura": lectura,
        "pendientes": pendientes,
        "registro": registro(pieza, catalogo, cotas),
    }


def _num(v) -> float:
    try:
        return float(str(v).replace(",", "."))
    except (TypeError, ValueError):
        return 0.0


def escala(s) -> str:
    """1 → «1:1», 2 → «2:1», 0,5 → «1:2»."""
    return f"{s:g}:1".replace(".", ",") if s >= 1 else f"1:{1 / s:g}".replace(".", ",")


def _e(v) -> str:
    return html.escape("" if v is None else str(v))


def _mm(v) -> str:
    if v is None:
        return "—"
    return f"{v:g}".replace(".", ",")


CSS = """
:root{--tinta:#172126;--papel:#FBFAF6;--linea:#D9D3C5;--suave:#5E676B;--acento:#B8400E;--azul:#1F5F99;--ok:#2E6B3A;--fondo:#F4F1EA}
*{box-sizing:border-box}body{margin:0;background:var(--fondo);color:var(--tinta);font:15px/1.45 'Segoe UI',Arial,sans-serif}
main{max-width:1180px;margin:0 auto;padding:32px 24px 64px}
h1{font-size:28px;margin:0 0 4px}h2{font-size:19px;margin:32px 0 12px;border-bottom:2px solid var(--tinta);padding-bottom:4px}
.sub{color:var(--suave);margin:0 0 20px}.tarjetas{display:grid;grid-template-columns:repeat(auto-fit,minmax(170px,1fr));gap:12px}
.t{background:var(--papel);border:1px solid var(--linea);border-radius:10px;padding:12px 14px}.t b{display:block;font-size:24px}
.t span{color:var(--suave);font-size:13px}.nota{display:inline-block;padding:4px 12px;border-radius:999px;font-weight:600}
.nota.ok{background:#DDEBDD;color:var(--ok)}.nota.rev{background:#F6DED2;color:var(--acento)}
table{width:100%;border-collapse:collapse;background:var(--papel);font-size:13.5px}th,td{border:1px solid var(--linea);padding:6px 8px;vertical-align:top;text-align:left}
th{background:#E9E4D8;position:sticky;top:0}td.n{white-space:nowrap}.niv{font-family:Consolas,monospace;white-space:nowrap}
.A{color:var(--tinta);font-weight:700}.B{color:var(--azul);font-weight:700}.C{color:var(--acento);font-weight:700}
.pend{color:var(--acento)}.mini{color:var(--suave);font-size:12.5px}.av{color:var(--acento);font-size:12.5px}details{font-size:12.5px;color:var(--suave)}
.leyenda{display:flex;gap:12px;flex-wrap:wrap;font-size:13px;margin:8px 0}.leyenda span{background:var(--papel);border:1px solid var(--linea);border-radius:8px;padding:4px 10px}
.tabla{overflow-x:auto;margin:0 0 8px}.tabla table{min-width:760px}
.aviso{background:#FFF7E8;border:1px solid #E9C98B;border-radius:10px;padding:10px 14px;font-size:13.5px}
@media print{body{background:#fff}th{position:static}main{padding:0}}
"""


def a_html(inf: dict) -> str:
    r = inf["resumen"]
    nota_cls = "ok" if r["nota"] == "Sin incidencias graves" else "rev"
    tarjetas = [
        (f"{r['medidas_en_modelo']}/{r['cotas']}", "cotas medidas en el modelo 3D"),
        (_e(r["qa_puntuacion"]), f"puntuación de calidad ({_e(r['qa_errores'])} errores, {_e(r['qa_avisos'])} avisos)"),
        (_e(r["violaciones_duras"] if r["violaciones_duras"] is not None else "—"), "infracciones de la regla de legibilidad"),
        (f"{r['reglas_contrastadas']}/{r['reglas']}", "reglas contrastadas con el texto de la norma"),
        (_e(r["decisiones_de_estilo"]), "decisiones de estilo (nivel C), configurables"),
    ]
    h = ["<!doctype html><html lang='es'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>",
         f"<title>Justificación {_e(inf['pieza'])}</title><style>{CSS}</style></head><body><main>",
         f"<h1>Informe de justificación · {_e(inf['pieza'])}</h1>",
         f"<p class='sub'>{_e(inf['familia'])} · {_e(inf['generador'])} · {_e(inf['fecha'])} · hoja {_e(inf['hoja'].get('formato'))}"
         f" · escala {', '.join(escala(s) for s in inf['escalas']) or '—'}"
         f" · perfil de estilo: {_e(inf['perfil'] or 'UNE-EN ISO (TFG, SyntheticGen 1.0)')}</p>",
         f"<p><span class='nota {nota_cls}'>{_e(r['nota'])}</span></p>"]
    if not inf["verificado_por_humano"]:
        h.append("<p class='aviso'>Plano generado automáticamente y todavía no verificado por una persona. Las reglas se basan en "
                 "principios de las normas UNE-EN ISO; el apartado concreto de cada norma se indicará cuando se haya contrastado "
                 "con su texto.</p>")
    if inf.get("lectura"):
        lec = inf["lectura"]
        h.append("<h2>Lectura de la pieza</h2>"
                 f"<p class='sub'>Modelo de origen: {_e(inf.get('origen'))} · eje de revolución en {_e(lec.get('eje_original'))}</p>")
        if lec.get("no_reconocido"):
            h.append("<p class='aviso'><b>Elementos no reconocidos: el plano no los acota.</b></p><ul>" +
                     "".join(f"<li>{_e(x)}</li>" for x in lec["no_reconocido"]) + "</ul>")
        if lec.get("avisos"):
            h.append("<p><b>Avisos de la lectura</b></p><ul>" + "".join(f"<li>{_e(x)}</li>" for x in lec["avisos"]) + "</ul>")
    if inf.get("pendientes"):
        h.append("<p class='aviso'><b>Cotas previstas que el plano no tiene o cuyo valor no coincide con el modelo:</b></p><ul>" +
                 "".join(f"<li>{_e(x['id'])} · {_e(x['feature'])} ({_e(x['estado'])}: {_e(x['motivo'])})</li>" for x in inf["pendientes"]) + "</ul>")
    h.append("<div class='tarjetas'>" + "".join(f"<div class='t'><b>{v}</b><span>{_e(t)}</span></div>" for v, t in tarjetas) + "</div>")
    reg = inf.get("registro")
    if reg:
        h.append("<h2>Registro de revisión</h2>")
        if reg["avisos"]:
            h.append("<div class='aviso'><b>Avisos</b><ul>" + "".join(f"<li>{_e(a)}</li>" for a in reg["avisos"]) + "</ul></div>")
        ap = reg["aprobacion"]
        filas = [("Motor", reg["motor"]), ("Catálogo de reglas", reg["catalogo"] and f"versión {reg['catalogo']}"),
                 ("Ediciones de las normas", reg["ediciones_version"] and f"versión {reg['ediciones_version']}"),
                 ("Perfil de estilo", reg["perfil_estilo"]),
                 ("Perfil de norma", reg["perfil_norma"] or "no consta (plano anterior a E-118)"),
                 ("Aprobado por", f"{ap['valor'] or 'sin aprobar'} · campo {ap['campo']}")]
        h.append("<div class='tabla'><table>" + "".join(f"<tr><th>{_e(k)}</th><td>{_e(v if v else '—')}</td></tr>" for k, v in filas)
                 + "</table></div>")
        h.append("<div class='tabla'><table><tr><th>Norma</th><th>Edición ISO</th><th>Edición UNE</th><th>Estado en ISO</th></tr>" +
                 "".join(f"<tr><td>{_e(n['norma'])}</td><td>{_e(n['edicion_iso'])}</td><td class='mini'>{_e(n['edicion_une'])}</td>"
                         f"<td class='mini'>{_e(n['estado_iso'] or '—')}</td></tr>" for n in reg["normas"]) + "</table></div>")
        if reg["reglas_aplicadas"]:
            h.append("<p class='mini'>Reglas aplicadas: " + ", ".join(
                f"{_e(r['id'])} ({_e(r['severidad'] or '—')}, v{_e(r['version'] or '—')})" for r in reg["reglas_aplicadas"]) + "</p>")
        h.append(f"<p class='mini'>{_e(NO_GARANTIA)}</p>")
    h.append("<h2>Vistas</h2><div class='tabla'><table><tr><th>Vista</th><th>Tipo</th><th>Por qué está</th></tr>")
    for v in inf["vistas"]:
        h.append(f"<tr><td>{_e(v['rol'])}</td><td>{'corte' if v['corte'] else 'vista'}</td><td>{_e(v['motivo'])}</td></tr>")
    h.append("</table></div>")
    h.append("<h2>Cotas</h2><div class='leyenda'><span><b class='A'>A</b> restricción: define la pieza o lo exige la norma</span>"
             "<span><b class='B'>B</b> heurística: práctica habitual, admite excepciones</span>"
             "<span><b class='C'>C</b> estilo: preferencia de la empresa, configurable</span>"
             "<span>Niveles en orden: existencia · representación · vista · referencia · colocación</span></div>")
    h.append("<div class='tabla'><table><tr><th>Cota</th><th>Elemento</th><th>Por qué está (regla)</th><th>Norma</th><th>Niveles</th>"
             "<th>Vista</th><th>Comprobación</th></tr>")
    for c in inf["cotas"]:
        niv = " ".join(f"<span class='{v}' title='{_e(n)}: {_e(NOMBRE_NIVEL.get(v, v))}'>{v}</span>"
                       for (k, n) in DECISIONES for v in [c["niveles"].get(k, "·")])
        apartado = (_e(c["apartado"]) if c["apartado"] else "<span class='pend'>apartado pendiente de contraste</span>")
        medida = (f"medida {_mm(c['valor_medido_mm'])} mm = esperada" if c["medida_ok"] and c["valor_medido_mm"] is not None
                  else _e(c["motivo"]) if c["medida_ok"] else f"<span class='pend'>{_e(c['motivo'])}</span>")
        avisos = "".join(f"<div class='av'>⚠ {_e(a)}</div>" for a in c["avisos"])
        hist = ("<details><summary>historial</summary>" + "<br>".join(_e(x) for x in c["historial"]) + "</details>"
                if c["historial"] else "")
        h.append(f"<tr><td class='n'><b>{_e(c['texto'])}</b><br><span class='mini'>{_e(c['id'])} · {_e(c['tipo'])}</span></td>"
                 f"<td>{_e(c['elemento'])}<br><span style='color:var(--suave)'>{_e(IMPORTANCIA.get(c['importancia'], c['importancia'] or ''))} {_e(c['prioridad'] or '')}</span></td>"
                 f"<td><b>{_e(c['regla'])}</b> {_e(c['regla_texto'])}<details><summary>fuente</summary>{_e(c['fuente'])}</details></td>"
                 f"<td>{_e(c['norma'])}<br>{apartado}</td><td class='niv'>{niv}</td>"
                 f"<td>{_e(c['vista'])}<br><span style='color:var(--suave)'>{_e(c['zona'])}</span></td>"
                 f"<td>{medida}{avisos}{hist}</td></tr>")
    h.append("</table></div>")
    sc = r["scorecard"]
    if sc:
        h.append("<h2>Calidad del plano (validador A)</h2><div class='tabla'><table><tr><th>Medida</th><th>Valor</th></tr>")
        for k, nombre in SCORECARD:
            h.append(f"<tr><td>{_e(nombre)}</td><td>{_e(sc.get(k))}</td></tr>")
        h.append("</table></div>")
    if inf["avisos_qa"]:
        h.append("<h2>Avisos del control de calidad</h2><ul>" + "".join(f"<li>{_e(a)}</li>" for a in inf["avisos_qa"]) + "</ul>")
    h.append("</main></body></html>")
    return "\n".join(h)


def indice_html(filas: list[dict]) -> str:
    """Índice de los informes de un lote: una fila por plano con su nota."""
    h = ["<!doctype html><html lang='es'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>",
         f"<title>Informes de justificación</title><style>{CSS}</style></head><body><main>",
         f"<h1>Informes de justificación</h1><p class='sub'>{len(filas)} planos</p>",
         "<div class='tabla'><table><tr><th>Plano</th><th>Familia</th><th>Cotas medidas</th><th>Calidad</th><th>Nota</th></tr>"]
    for f in filas:
        r = f["resumen"]
        cls = "ok" if r["nota"] == "Sin incidencias graves" else "rev"
        h.append(f"<tr><td><a href='{_e(f['enlace'])}'>{_e(f['pieza'])}</a></td><td>{_e(f['familia'])}</td>"
                 f"<td>{r['medidas_en_modelo']}/{r['cotas']}</td><td>{_e(r['qa_puntuacion'])}</td>"
                 f"<td><span class='nota {cls}'>{_e(r['nota'])}</span></td></tr>")
    h.append("</table></div></main></body></html>")
    return "\n".join(h)
