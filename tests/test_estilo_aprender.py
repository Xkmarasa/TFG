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


def test_sin_evidencias_queda_la_base_con_confianza_baja():
    r = aprender([{"estilo": {"lineales": [], "notas": [], "rugosidades": []}}])
    assert r["perfil"]["Norma"]["PrimeraFilaCm"] == 1.2 and r["confianza"]["PrimeraFilaCm"]["nivel"] == "baja"
    assert r["perfil"]["ToleranciaGeneral"].endswith("(ISO 2768-m)")
