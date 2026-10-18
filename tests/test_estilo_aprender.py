"""Pruebas del aprendizaje del perfil de estilo (V6) con huellas construidas para la prueba."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
from drawing_ai.estilo.aprender import _filas, aprender, comparar, evidencias  # noqa: E402


def _huella(primera=1.0, paso=0.7, lado="arriba", vecinas=(), radial="kInlineAlignedDimensionText",
            nota="Cotas en mm. Escala 1:1. Tolerancias generales UNE-EN 22768-1 (ISO 2768-f).\nPlano…", ra="Ra 6,3"):
    lineales = [{"orientacion": "H", "vista": 0, "lado": lado, "distancia_cm": primera + paso * i, "vecinas": list(vecinas)}
                for i in range(4)]
    lineales.append({"orientacion": "H", "vista": 0, "lado": lado, "distancia_cm": primera + paso * 3 + 0.01, "vecinas": list(vecinas)})
    lineales += [{"orientacion": "V", "vista": 0, "lado": "derecha", "distancia_cm": primera + paso * i, "vecinas": []} for i in range(3)]
    lineales.append({"orientacion": "V", "vista": 0, "lado": "dentro", "distancia_cm": 0, "vecinas": []})
    return {"estilo": {"lineales": lineales, "texto_radial": radial, "notas": [nota],
                       "rugosidades": [{"general": True, "ra": ra}, {"general": False, "ra": "Ra 0,8"}]}}


VERDAD = {"Norma": {"PrimeraFilaCm": 1.0, "PasoFilaCm": 0.7, "LadoHorizontales": "Arriba", "LadoVerticales": "Derecha"},
          "TextoRadialHorizontal": False, "ToleranciaGeneral": "UNE-EN 22768-1 (ISO 2768-f)", "RugosidadGeneralRa": 6.3}


def test_filas_funde_las_lineas_de_la_misma_fila():
    assert _filas([1.2, 2.0, 2.0, 2.81, 2.8]) == [1.2, 2.0, 2.8]


def test_aprende_un_perfil_conocido():
    r = aprender([_huella() for _ in range(5)])
    errores = comparar(r["perfil"], VERDAD)
    assert errores["PrimeraFilaCm"] < 0.1 and errores["PasoFilaCm"] < 0.1
    assert all(v for k, v in errores.items() if not k.endswith("Cm"))
    assert r["confianza"]["PasoFilaCm"]["nivel"] == "alta"


def test_el_lado_impuesto_por_una_vista_vecina_no_cuenta():
    # serie arriba porque abajo hay otra vista: no es evidencia de preferencia
    ev = evidencias([_huella(lado="arriba", vecinas=["abajo"])])
    assert ev["lado_horizontales"] == [] and ev["lado_verticales"] == ["derecha"]      # un voto por serie
    r = aprender([_huella(lado="arriba", vecinas=["abajo"])])
    assert r["perfil"]["Norma"]["LadoHorizontales"] == "Abajo" and r["confianza"]["LadoHorizontales"]["nivel"] == "baja"


def test_una_serie_encajada_entre_dos_vistas_no_es_evidencia_de_filas():
    # E-105: la serie de debajo con otra vista debajo (como la del eje, junto al corte A-A) no cuenta para las filas; la de
    # arriba, sin vista vecina, sí. Ninguna vota el lado: con un lado ocupado, ir al otro no es preferencia (§10).
    lineales = [{"orientacion": "H", "vista": 0, "lado": "abajo", "distancia_cm": 1.6 + 0.8 * i, "vecinas": ["abajo"]} for i in range(3)]
    lineales += [{"orientacion": "H", "vista": 0, "lado": "arriba", "distancia_cm": 1.2 + 0.8 * i, "vecinas": ["abajo"]} for i in range(3)]
    ev = evidencias([{"estilo": {"lineales": lineales, "notas": [], "rugosidades": []}}])
    assert ev["primera_fila_cm"] == [1.2] and all(abs(p - 0.8) < 1e-9 for p in ev["paso_fila_cm"])
    assert ev["lado_horizontales"] == []


def test_el_lado_aprendido_se_aplica_a_todas_las_familias_solo_con_confianza():
    # V3 (E-098): con 5 planos, los dos lados se aprenden con confianza alta y se aplican también a bridas, casquillos y
    # escuadras; con el lado impuesto por una vista vecina no hay evidencia y cada familia sigue con su composición.
    r = aprender([_huella() for _ in range(5)])["perfil"]
    assert r["LadoHorizontalesEnTodas"] and r["LadoVerticalesEnTodas"]
    r = aprender([_huella(lado="arriba", vecinas=["abajo"])])["perfil"]
    assert not r["LadoHorizontalesEnTodas"]
    r = aprender([_huella()])["perfil"]            # un solo plano: un voto por lado, confianza baja
    assert not r["LadoHorizontalesEnTodas"] and not r["LadoVerticalesEnTodas"]


def test_sin_evidencias_queda_la_base_con_confianza_baja():
    r = aprender([{"estilo": {"lineales": [], "notas": [], "rugosidades": []}}])
    assert r["perfil"]["Norma"]["PrimeraFilaCm"] == 1.2 and r["confianza"]["PrimeraFilaCm"]["nivel"] == "baja"
    assert r["perfil"]["ToleranciaGeneral"].endswith("(ISO 2768-m)")


def _vistas(iso: bool, esquina=("derecha", "arriba"), rel=0.5, sombreada=False):
    """Vistas de una hoja A3 (borde útil 2..40 × 2..27): alzado a 1:2 y, si se pide, una isométrica en una esquina."""
    vistas = [{"indice": 0, "tipo": "orto", "escala": 0.5, "sombreada": False, "caja": [5, 20, 10, 20]}]
    if iso:
        x = (33, 39) if esquina[0] == "derecha" else (3, 9)
        y = (21, 26) if esquina[1] == "arriba" else (3, 8)
        vistas.append({"indice": 1, "tipo": "iso", "escala": 0.5 * rel, "sombreada": sombreada, "caja": [*x, *y]})
    return {"vistas": vistas, "borde_util": [2, 40, 2, 27]}


def test_aprende_la_isometrica_esquina_escala_y_estilo():
    hs = [_huella() for _ in range(5)]
    for h in hs[:4]:
        h["estilo"].update(_vistas(True, ("izquierda", "abajo"), 0.4, True))
    hs[4]["estilo"].update(_vistas(False))
    r = aprender(hs)
    assert r["perfil"]["Isometrica"] == {"Esquina": "AbajoIzquierda", "EscalaRelativa": 0.4, "Sombreada": True}
    assert r["confianza"]["Isometrica"]["acuerdo"] == 0.8
    assert comparar(r["perfil"], {**VERDAD, "Isometrica": {"Esquina": "AbajoIzquierda", "EscalaRelativa": 0.5, "Sombreada": True}})["Isometrica"]


def test_sin_isometrica_en_la_mayoria_no_la_pide_y_sin_evidencias_queda_la_base():
    hs = [_huella() for _ in range(3)]
    for h, iso in zip(hs, (True, False, False)):
        h["estilo"].update(_vistas(iso))
    assert aprender(hs)["perfil"]["Isometrica"] is None
    base = {**VERDAD, "Isometrica": {"Esquina": "ArribaDerecha", "EscalaRelativa": 0.5, "Sombreada": False}}
    base["Norma"] = {**VERDAD["Norma"], "SeparacionMinTextoCm": 0.2, "MargenRadialCm": 1.3}
    assert aprender([_huella()], base=base)["perfil"]["Isometrica"] == base["Isometrica"]   # huella sin vistas


def test_campos_del_cajetin_que_la_empresa_rellena_siempre():
    def caj(material, checked):
        return [{"campo": "Part Number", "etiqueta": "PART NUMBER", "valor": "PZ"},
                {"campo": "Material", "etiqueta": "MATERIAL", "valor": material},
                {"campo": "Checked By", "etiqueta": "CHECKED BY", "valor": checked},
                {"campo": "Company", "etiqueta": "COMPANY", "valor": ""},
                {"campo": "Derivada:29704", "etiqueta": "Sheet number", "valor": "1"}]
    hs = [_huella() for _ in range(10)]
    for i, h in enumerate(hs):
        h["estilo"]["cajetin"] = caj("S275" if i else "", "AB")
    r = aprender(hs)
    # Material relleno en 9 de 10 (90 %): obligatorio. Checked By es de aprobación y Company va vacío: no.
    assert r["perfil"]["CamposCajetin"] == ["Material", "Part Number"]
    assert r["confianza"]["CamposCajetin"]["nivel"] == "alta"
    assert aprender([_huella()])["perfil"]["CamposCajetin"] is None      # sin cajetín en las evidencias

