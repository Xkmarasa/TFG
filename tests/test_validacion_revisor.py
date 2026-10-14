"""Pruebas de la hoja de validación del revisor con planos reales (V8, E-085)."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
from drawing_ai.revision.validacion import NO_SENALADOS, a_csv, de_csv, filas, precision  # noqa: E402


def _informe(plano, **listas):
    hoja = {"hoja": "Hoja:1", "errores": [], "sin_acotar": [], "escala": [], "estilo": [], "cajetin": [], "avisos": []}
    hoja.update(listas)
    return {"plano": plano, "hojas": [hoja]}


def test_una_fila_por_aviso_y_otra_por_plano_para_lo_no_senalado():
    fs = filas([_informe("A", errores=["Texto sobre una línea"], sin_acotar=["Circunferencia de Ø 8 mm sin cota"]),
                _informe("B")])
    assert [f["tipo"] for f in fs] == ["legibilidad", "cota que falta", NO_SENALADOS, NO_SENALADOS]
    assert [f["plano"] for f in fs] == ["A", "A", "A", "B"]


def test_csv_con_punto_y_coma_y_bom_ida_y_vuelta():
    fs = filas([_informe("A", errores=["El texto de '10; 20' pisa una vista"])])
    texto = a_csv(fs)
    assert texto.startswith("﻿") and ";" in texto.splitlines()[0]
    assert de_csv(texto)[0]["aviso"] == "El texto de '10; 20' pisa una vista"     # el «;» dentro del texto no rompe la fila


def test_precision_por_tipo_y_cobertura():
    fs = filas([_informe("A", errores=["e1", "e2"], sin_acotar=["s1"]), _informe("B", avisos=["a1"])])
    marcas = {"e1": "sí", "e2": "no", "s1": "Si", "a1": ""}
    for f in fs:
        if f["aviso"] in marcas:
            f["correcto (sí/no)"] = marcas[f["aviso"]]
        elif f["tipo"] == NO_SENALADOS and f["plano"] == "A":
            f["correcto (sí/no)"] = "2"
    r = precision(de_csv(a_csv(fs)))
    assert r["por_tipo"]["legibilidad"] == {"avisos": 2, "marcados": 2, "correctos": 1, "precision": 0.5}
    assert r["por_tipo"]["cota que falta"]["precision"] == 1.0
    assert r["por_tipo"]["aviso"]["marcados"] == 0 and r["por_tipo"]["aviso"]["precision"] is None   # sin marcar: no cuenta
    assert r["marcados"] == 3 and r["correctos"] == 2 and r["no_senalados"] == 2
    assert r["cobertura"] == 0.5 and r["planos_marcados"] == 1
