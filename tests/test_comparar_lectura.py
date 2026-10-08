"""Comparación de la lectura de placas con sus parámetros verdaderos (E-056)."""
import importlib.util
import os

_r = os.path.join(os.path.dirname(__file__), "..", "scripts", "lectura", "comparar_lectura.py")
_spec = importlib.util.spec_from_file_location("comparar_lectura", _r)
cl = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(cl)

VERDAD = {"L": 150, "W": 65, "T": 15, "Nx": 3, "Mx": 15, "Px": 60, "My": 10, "DTaladro": 5, "DCentral": 20, "CajeraL": None,
          "CajeraW": None, "CajeraProf": None, "RadioEsquina": None, "CajeraRadio": None, "Rosca": "M6"}


def test_placa_exacta():
    assert cl.comparar_placa(dict(VERDAD), VERDAD) == []


def test_placa_con_diferencias():
    leido = dict(VERDAD, Px=59.5, DCentral=None, Rosca=None)
    difs = cl.comparar_placa(leido, VERDAD)
    assert any(d.startswith("Px") for d in difs) and any(d.startswith("DCentral") for d in difs)
    assert any(d.startswith("Rosca") for d in difs) and len(difs) == 3


def test_brida_angulo_modulo_paso():
    verdad = {"D": 120, "E": 12, "DAgujero": 40, "DCubo": None, "HCubo": None, "N": 6, "DTaladro": 9, "DPrimitivo": 90,
              "AnguloInicial": 90, "Chaflan": 1, "DCajeado": 15, "ProfCajeado": 8.6}
    # 90° y 30° dan el mismo juego de 6 taladros (paso 60°).
    assert cl.comparar_brida(dict(verdad, AnguloInicial=30), verdad) == []
    assert cl.comparar_brida(dict(verdad, AnguloInicial=0), verdad)[0].startswith("AnguloInicial")


def test_placa_general_por_conjunto_de_taladros():
    verdad = {"L": 200, "W": 100, "T": 10, "DCentral": None, "CajeraL": None, "CajeraW": None, "CajeraProf": None,
              "RadioEsquina": None, "CajeraRadio": None,
              "Taladros": [{"X": 20, "Y": 20, "D": 9, "Rosca": None}, {"X": 170, "Y": 80, "D": 6.8, "Rosca": "M8"}]}
    leido = dict(verdad, Taladros=list(reversed(verdad["Taladros"])))     # el orden no importa
    assert cl.comparar_placa(leido, verdad) == []
    leido = dict(verdad, Taladros=[{"X": 20, "Y": 20, "D": 9, "Rosca": None}, {"X": 170, "Y": 80, "D": 6.75, "Rosca": "M8"}])
    assert cl.comparar_placa(leido, verdad) == ["taladro en (170.0, 80.0): Ø6.75 M8 leído, Ø6.8 M8 real"]
