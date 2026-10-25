"""Pruebas del informe de justificación (V2) y del catálogo de reglas (D3) con un pieza.json mínimo."""
import importlib.util
import os
import sys

RAIZ = os.path.join(os.path.dirname(__file__), "..")
sys.path.insert(0, os.path.join(RAIZ, "src"))
from drawing_ai.informes.justificacion import a_html, escala, informe, texto_visible  # noqa: E402

_spec = importlib.util.spec_from_file_location("catalogo_reglas", os.path.join(RAIZ, "scripts", "informes", "catalogo_reglas.py"))
catalogo_reglas = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(catalogo_reglas)

NIVELES = {"existencia": "Restriccion", "representacion": "Heuristica", "vista": "Heuristica",
           "referencia": "Estilo", "colocacion": "Estilo"}
PIEZA = {
    "id": "EJE-T-0001", "familia": "Eje escalonado", "generador": "SyntheticGen 1.0", "fecha": "2026-10-07",
    "sintetico": True, "verificado_por_humano": False, "hoja": {"formato": "A3"},
    "vistas": [{"Nombre": "VIEW1", "Escala": 0.5}],
    "plan_vistas": [{"Rol": "alzado", "EsCorte": False, "Motivo": "vista principal de la familia"}],
    "cotas": [
        {"Id": "L1", "Tipo": "lineal", "Texto": "55", "Feature": "hombro", "Vista": "alzado", "Zona": "superior",
         "ValorEsperadoMm": 55, "ValorMedidoMm": 55, "Ok": True, "Estado": "Validada", "Motivo": "medida = esperada",
         "Regla": "R-E3 cotas en paralelo", "Norma": "UNE-EN ISO 129-1", "FuenteRegla": "Heurística", "Prioridad": "P1"},
        {"Id": "D3", "Tipo": "diametro", "Texto": "n20", "Feature": "asiento", "Vista": "corte A-A", "Zona": "izquierda",
         "ValorEsperadoMm": 20, "ValorMedidoMm": 20, "Ok": True, "Estado": "Validada", "Motivo": "medida = esperada",
         "Regla": "R-E2b Ø en el corte", "Norma": "UNE-EN ISO 129-1", "FuenteRegla": "Heurística", "Prioridad": "P1"},
    ],
    "intenciones": [{"Id": "L1", "NivelesDecision": NIVELES, "Importancia": "Fabricacion", "Historial": ["Candidata→Aceptada"]},
                    {"Id": "D3", "NivelesDecision": NIVELES, "Importancia": "Funcional", "Historial": []}],
    "colocacion_global": {"ConViolacionDura": 0, "ConflictosSinResolver": 0},
    "qa_3ddescomposer": {"Puntuacion": 98, "Errores": 0, "Avisos": 1,
                         "Incidencias": ["Warning/cruce-linea: La línea de la cota 'n20' cruza la de '16,5'."]},
}
CATALOGO = {"reglas": [{"id": "R-E3", "descripcion": "Longitudes en paralelo desde la cara izquierda",
                        "apartado": "§ 9.3 (ejemplo)", "contrastada": True},
                       {"id": "R-E2b", "descripcion": "Ø del tramo con chavetero en el corte", "apartado": None, "contrastada": False}]}


def test_informe_niveles_reglas_y_avisos():
    inf = informe(PIEZA, CATALOGO, {"texto_sobre_linea": "0", "duplicados": "2"})
    l1, d3 = inf["cotas"]
    assert l1["niveles"] == {"existencia": "A", "representacion": "B", "vista": "B", "referencia": "C", "colocacion": "C"}
    assert l1["regla"] == "R-E3" and l1["regla_texto"].startswith("Longitudes") and l1["apartado"] == "§ 9.3 (ejemplo)"
    assert d3["texto"] == "Ø20" and d3["apartado"] is None and len(d3["avisos"]) == 1 and "cruza" in d3["avisos"][0]
    r = inf["resumen"]
    assert r["medidas_en_modelo"] == 2 and r["reglas"] == 2 and r["reglas_contrastadas"] == 1
    assert r["decisiones_de_estilo"] == 4
    assert r["nota"] == "Sin incidencias graves"          # los duplicados no deciden (falso positivo conocido)


def test_informe_revisar_si_hay_texto_sobre_linea_o_cota_sin_medir():
    assert informe(PIEZA, CATALOGO, {"texto_sobre_linea": "1"})["resumen"]["nota"] == "Revisar"
    p = dict(PIEZA, cotas=[dict(PIEZA["cotas"][0], Ok=False, Motivo="medida 54 ≠ 55")])
    assert informe(p, CATALOGO)["resumen"]["nota"] == "Revisar"


def test_html_escapa_y_marca_pendiente():
    p = dict(PIEZA, familia="Eje <script>")
    h = a_html(informe(p, CATALOGO))
    assert "<script>" not in h and "Eje &lt;script&gt;" in h
    assert "apartado pendiente de contraste" in h and "§ 9.3 (ejemplo)" in h
    assert "escala 1:2" in h and "fabricación" in h


def test_utilidades():
    assert texto_visible({"Tipo": "diametro", "Texto": "n16"}) == "Ø16"
    assert texto_visible({"Tipo": "lineal", "Texto": "n16"}) == "n16"
    assert escala(1) == "1:1" and escala(2) == "2:1" and escala(0.2) == "1:5"


def test_catalogo_conserva_lo_contrastado_por_el_autor():
    criterios = "### Ejes (EJE)\n| Regla | Criterio |\n|---|---|\n| R-E1 | Vista principal: alzado |\n| R-E3 | Longitudes **en paralelo** |\n"
    normas = {"R-E3": {"UNE-EN ISO 129-1": 5}}
    from collections import Counter, defaultdict
    n = defaultdict(Counter, {k: Counter(v) for k, v in normas.items()})
    f = defaultdict(Counter, {"R-E3": Counter({"heurística": 5})})
    previo = {"reglas": [{"id": "R-E3", "apartado": "§ 9.3", "contrastada": True, "nota_contraste": "revisado"}]}
    cat = catalogo_reglas.construir(criterios, n, f, Counter({"R-E3": 5}), previo)
    r = {x["id"]: x for x in cat["reglas"]}
    assert r["R-E3"]["descripcion"] == "Longitudes en paralelo" and r["R-E3"]["apartado"] == "§ 9.3" and r["R-E3"]["contrastada"]
    assert r["R-E1"]["normas"] == ["UNE-EN ISO 128"] and r["R-E1"]["apartado"] is None
    assert "R-G3" in r


def test_pieza_leida_con_elementos_no_reconocidos_es_revisar():
    p = dict(PIEZA, origen="eje_cliente.step",
             lectura={"eje_original": "Z", "no_reconocido": ["agujero interior Ø14 en 0–200 mm"], "avisos": ["sin ajustes"]})
    inf = informe(p, CATALOGO)
    assert inf["resumen"]["nota"] == "Revisar" and inf["lectura"]["eje_original"] == "Z"
    h = a_html(inf)
    assert "Elementos no reconocidos" in h and "agujero interior" in h and "eje_cliente.step" in h


def test_intencion_prevista_sin_validar_es_revisar():
    intenciones = [dict(i) for i in PIEZA["intenciones"]] + [{"Id": "C1", "Estado": "Aceptada", "Feature": "longitud total",
                                                               "Motivo": "vista natural", "NivelesDecision": NIVELES}]
    inf = informe(dict(PIEZA, intenciones=intenciones), CATALOGO)
    assert inf["resumen"]["nota"] == "Revisar" and [x["id"] for x in inf["pendientes"]] == ["C1"]
    assert "Cotas previstas que el plano no tiene" in a_html(inf)


def test_filas_de_tabla_heredan_la_intencion_de_la_tabla():
    """E-061: las filas TT-A1… de una tabla de taladros no tienen intención propia; heredan la de la tabla (TT)."""
    pieza = {"id": "PLG-S-0001", "estado": "ok", "qa_3ddescomposer": {"Puntuacion": 100, "Errores": 0, "Incidencias": []},
             "intenciones": [{"Id": "TT", "Estado": "Validada", "NivelesDecision": {}}],
             "cotas": [{"Id": "TT", "Tipo": "tabla", "Ok": True, "Regla": "R-P8 tabla", "Texto": "TALADROS"},
                       {"Id": "TT-A1", "Tipo": "tabla", "Ok": True, "Regla": "R-P8 tabla", "Texto": "A1: X 20 · Y 20"}]}
    r = informe(pieza)
    assert r["resumen"]["medidas_en_modelo"] == 2 and r["resumen"]["nota"] == "Sin incidencias graves"


def test_control_propio_tiene_preferencia_sobre_el_qa_reutilizado():
    """E-069: el informe del producto usa el control propio; el QA de 3DDescomposer solo si el plano no tiene control."""
    inf = informe(PIEZA, CATALOGO)
    assert inf["resumen"]["qa_instrumento"] == "QA de investigación (reutilizado)" and inf["resumen"]["qa_puntuacion"] == 98
    control = {"Puntuacion": 90, "Errores": 1, "Avisos": 0,
               "Incidencias": ["Error/texto-sobre-linea: El texto de 'n20' queda sobre una línea de la cota '55'."]}
    inf = informe(dict(PIEZA, control=control), CATALOGO)
    r = inf["resumen"]
    assert r["qa_instrumento"] == "control propio" and r["qa_puntuacion"] == 90 and r["nota"] == "Revisar"
    assert "queda sobre" in inf["cotas"][1]["avisos"][0]


# --- Registro de revisión y catálogo con ediciones (E-118) ---
EDICIONES = {"version": "1.0", "fecha_comprobacion": "2026-10-25", "normas": [
    {"norma": "UNE-EN ISO 129-1", "edicion_iso": "ISO 129-1:2018", "estado_iso": "vigente", "edicion_une": "[PENDIENTE: comprobar en AENORmás]"},
    {"norma": "UNE-EN ISO 1302", "edicion_iso": "ISO 1302:2002", "estado_iso": "anulada", "sustituta_iso": "ISO 21920-1:2021",
     "edicion_une": "[PENDIENTE: comprobar en AENORmás]", "anulada": True},
    {"norma": "UNE-EN 22768-1", "edicion_iso": "ISO 2768-1:1989", "estado_iso": "vigente, en revisión",
     "sustituta_iso": "ISO 2768 (edición 2), en publicación", "edicion_une": "[PENDIENTE: comprobar en AENORmás]", "en_revision": True},
]}
CATALOGO_ED = {"version": "1.1", "ediciones_version": "1.0 (2026-10-25)", "normas": EDICIONES["normas"],
               "reglas": [{"id": "R-E3", "normas": ["UNE-EN ISO 129-1"], "severidad": "recomendada", "version": 1},
                          {"id": "R-E2b", "normas": ["UNE-EN ISO 129-1"], "severidad": "recomendada", "version": 1}]}


def test_registro_de_revision():
    inf = informe(PIEZA, CATALOGO_ED)
    reg = inf["registro"]
    assert reg["motor"] == "SyntheticGen 1.0" and reg["catalogo"] == "1.1" and reg["ediciones_version"] == "1.0 (2026-10-25)"
    assert reg["perfil_estilo"] == "UNE-EN ISO (TFG, SyntheticGen 1.0)"
    assert [r["id"] for r in reg["reglas_aplicadas"]] == ["R-E2b", "R-E3"]
    normas = {n["norma"]: n for n in reg["normas"]}
    assert normas["UNE-EN ISO 129-1"]["edicion_iso"] == "ISO 129-1:2018"
    assert "PENDIENTE" in normas["UNE-EN ISO 129-1"]["edicion_une"]
    # La nota general cita la tolerancia: su norma va siempre, y avisa de que la van a sustituir.
    assert "UNE-EN 22768-1" in normas and any("ISO 2768" in a for a in reg["avisos"])
    # En los sintéticos del TFG no se avisa de la tolerancia general.
    assert not any("tolerancia general" in a for a in reg["avisos"])
    assert reg["aprobacion"]["valor"] is None and "Approved by" in reg["aprobacion"]["campo"]
    h = a_html(inf)
    assert "Registro de revisión" in h and "no certifica su conformidad" in h and "sin aprobar" in h


def test_registro_avisa_de_la_tolerancia_no_declarada_y_de_normas_anuladas():
    leida = dict(PIEZA, sintetico=False, tolerancia_general={"texto": "UNE-EN 22768-1 (ISO 2768-m)", "declarada": False, "admitida": True},
                 norma={"version": "1.0", "sistema": "ISO", "proyeccion": "PrimerDiedro", "unidades": "mm"})
    cat = dict(CATALOGO_ED, reglas=CATALOGO_ED["reglas"] + [{"id": "R-G1", "normas": ["UNE-EN ISO 1302"], "severidad": "recomendada"}])
    leida["cotas"] = PIEZA["cotas"] + [dict(PIEZA["cotas"][0], Id="R1", Regla="R-G1 rugosidad general", Norma="UNE-EN ISO 1302")]
    reg = informe(leida, cat)["registro"]
    assert any("no ha declarado su tolerancia general" in a for a in reg["avisos"])
    assert any("ISO 1302:2002 está anulada" in a for a in reg["avisos"])
    assert reg["perfil_norma"] == "ISO, PrimerDiedro, mm (perfil de norma 1.0)"
    declarada = dict(leida, tolerancia_general={"texto": "UNE-EN 22768-1 (ISO 2768-f)", "declarada": True, "admitida": True})
    assert not any("tolerancia general" in a for a in informe(declarada, cat)["registro"]["avisos"])
    rara = dict(declarada, tolerancia_general={"texto": "DIN 7168-m", "declarada": True, "admitida": False})
    assert any("no es una clase de la ISO 2768-1" in a for a in informe(rara, cat)["registro"]["avisos"])


def test_catalogo_con_edicion_severidad_ambito_version_y_excepciones():
    criterios = ("## Ejes escalonados (EJE)\n| R-E3 | Longitudes en paralelo |\n"
                 "## Rugosidad superficial (todas las familias)\n| R-G1 | Rugosidad general Ra 3,2 |\n")
    import collections
    def contador(d):
        c = collections.defaultdict(collections.Counter)
        for k, v in d.items():
            c[k].update(v)
        return c
    normas = contador({"R-E3": {"UNE-EN ISO 129-1": 3}, "R-G1": {"UNE-EN ISO 1302": 2}})
    fuentes = contador({"R-E3": {"heurística": 3}, "R-G1": {"heurística": 2}})
    cat = catalogo_reglas.construir(criterios, normas, fuentes, collections.Counter({"R-E3": 3, "R-G1": 2}), None, EDICIONES)
    r = {x["id"]: x for x in cat["reglas"]}
    assert cat["version"] and cat["normas"] == EDICIONES["normas"]
    assert r["R-E3"]["edicion"] == ["ISO 129-1:2018"] and r["R-E3"]["severidad"] == "recomendada"
    assert r["R-E3"]["ambito"] == "ejes escalonados" and r["R-E3"]["version"] == 1 and r["R-E3"]["excepciones"] == []
    assert "anulada" in r["R-G1"]["edicion"][0]
    assert r["R-G3"]["severidad"] == "obligatoria"
    assert not any(k in x for x in cat["reglas"] for k in ("condicion", "accion"))
    # Lo que el autor complete a mano se conserva.
    previo = {"reglas": [dict(r["R-E3"], severidad="obligatoria", excepciones=["ejes con un solo tramo"])]}
    cat2 = catalogo_reglas.construir(criterios, normas, fuentes, collections.Counter(), previo, EDICIONES)
    e3 = next(x for x in cat2["reglas"] if x["id"] == "R-E3")
    assert e3["severidad"] == "obligatoria" and e3["excepciones"] == ["ejes con un solo tramo"]
