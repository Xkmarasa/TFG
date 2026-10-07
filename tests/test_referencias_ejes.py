"""Pruebas de la comparación de piezas de revolución con las reglas de ejes (E-039)."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
sys.path.insert(0, os.path.dirname(__file__))
from drawing_ai.validation.referencias_ejes import (GeometriaEje, _agrupar, _clasificar_eje,  # noqa: E402
                                                    cotas_pdf_solidworks, cotas_reglas_eje, geometria_eje)
from drawing_ai.validation.referencias_externas import CotaHumana, Geometria  # noqa: E402
from test_referencias_externas import _step  # noqa: E402  (casquillo con valona: Ø20, Ø30, Ø12; 30 de largo)


def test_agrupar_rosca_modelada():
    # filetes cada 0,25 mm entre 10 y 25: quedan solo los extremos del grupo
    pos = [0.0] + [10 + 0.25 * i for i in range(61)] + [40.0]
    assert _agrupar(pos, 1.0) == [0.0, 10.0, 25.0, 40.0]


def _pdf(tmp_path):
    import pymupdf
    doc = pymupdf.open()
    pag = doc.new_page(width=842, height=595)
    escribe = lambda x, y, t: pag.insert_text((x, y), t, fontname="helv", fontsize=12)

    def diametro(x, y):   # glifo Ø de SolidWorks: UN trazo de muchos segmentos en ~9 × 11 pt, justo antes del número
        forma = pag.new_shape()
        for i in range(30):
            forma.draw_line((x + i * 0.3, y - 10), (x + i * 0.3 + 0.1, y))
        forma.finish(width=0.3)
        forma.commit()
    diametro(100, 200); escribe(110, 200, "47")            # Ø47
    escribe(200, 200, "30 g9")                               # ajuste pegado
    escribe(300, 200, "+"); escribe(308, 200, "0,06")        # tolerancia precedida de signo
    escribe(400, 200, "0,01")                                # valor de tolerancia
    escribe(100, 300, "R22,6"); escribe(200, 300, "M10"); escribe(300, 300, "3x45°")
    escribe(100, 400, "Keyway depth"); escribe(200, 400, "4 mm")
    escribe(400, 300, "t=3"); escribe(500, 300, "9,00 TYP")
    # Ø en diagonal (cota con directriz a 45°): glifo antes del número, a lo largo de su sentido de lectura
    import pymupdf as _p
    forma = pag.new_shape()
    for i in range(30):
        forma.draw_line((600 + i * 0.3, 450), (600 + i * 0.3 + 0.1, 440))
    forma.finish(width=0.3); forma.commit()
    pag.insert_text((611, 446), "15,50", fontname="helv", fontsize=12, morph=(_p.Point(611, 446), _p.Matrix(-45)))
    escribe(5, 100, "7")                                     # número de la cuadrícula del marco
    ruta = tmp_path / "plano.pdf"
    doc.save(ruta)
    return ruta


def test_extractor_solidworks(tmp_path):
    cotas = {(c.texto, c.simbolo) for c in cotas_pdf_solidworks(str(_pdf(tmp_path)))}
    assert ("Ø47", "Ø") in cotas
    assert ("30 g9", "") in cotas
    assert ("R22,6", "R") in cotas and ("M10", "rosca") in cotas and ("3x45°", "chaflán") in cotas
    assert ("4 mm", "t1") in cotas
    assert ("t=3", "espesor") in cotas and ("9,00 TYP", "") in cotas
    assert ("Ø15,50", "Ø") in cotas
    assert not any(t in ("0,06", "0,01", "7") for t, _ in cotas)


def _ge(diametros, planos=None, entrecaras=None):
    g = Geometria((0, 0, 0), (0, 0, 1), diametros, [], [0.0, 30.0], 30.0, 0.0, [], 0)
    return GeometriaEje(g, 0.0, 30.0, [0.0, 30.0], [], entrecaras or [], [], [], planos or {})


def test_clases_rosca_interior_radio_entrecaras():
    ge = _ge([(8.5, "int", (0, 24.5)), (45.0, "ext", (0, 30))], entrecaras=[(50.0, (0, 10))])
    reglas = cotas_reglas_eje(ge, 0.0)
    clase = lambda h: _clasificar_eje(h, ge, reglas, set(), 0.06)[0]
    assert clase(CotaHumana(10.0, "rosca", "M10", ())) == "coincide con las reglas"        # Ø8,5 = 10 − 1,5
    assert clase(CotaHumana(22.5, "R", "R22,5", ())) == "Ø acotado como radio (misma información)"
    assert clase(CotaHumana(50.0, "", "50", ())) == "entrecaras (las reglas no lo tratan)"


def test_chavetero_interior():
    ge = _ge([(45.0, "int", (0, 30)), (65.0, "ext", (0, 30))], planos={7.5: 2, 26.6: 1})
    reglas = cotas_reglas_eje(ge, 0.0)
    clase = lambda v: _clasificar_eje(CotaHumana(v, "", str(v), ()), ge, reglas, set(), 0.06)[0]
    assert clase(15.0) == "chavetero interior: ancho (las reglas no lo tratan)"
    assert clase(26.6) == "chavetero interior: fondo desde el eje (las reglas no lo tratan)"


def test_geometria_casquillo():
    ge = geometria_eje(_step())
    assert ge.posiciones == [0.0, 5.0, 30.0]
    assert {D for D, _, _ in ge.base.diametros} == {12.0, 20.0, 30.0}
    assert not ge.chaflanes and not ge.chaveteros and not ge.entrecaras
