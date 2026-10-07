"""Pruebas del inventario de referencias externas (clasificación de archivos y grado de cada par)."""
import os
import sys
from pathlib import Path

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
from drawing_ai.validation.inventario_externo import (  # noqa: E402
    Archivo, clase_pdf, clave_pieza, grado, info_pdf, info_step_texto, inventariar, rol)


def _step(unidades: str, extra: str = "", esquema: str = "AP242_MANAGED_MODEL_BASED_3D_ENGINEERING_MIM_LF") -> str:
    return ("ISO-10303-21;\nHEADER;\nFILE_SCHEMA(('" + esquema + "'));\nENDSEC;\nDATA;\n" + unidades + extra
            + "#90=MANIFOLD_SOLID_BREP('',#91);\nENDSEC;\nEND-ISO-10303-21;\n")


MM = "#10=(LENGTH_UNIT()NAMED_UNIT(*)SI_UNIT(.MILLI.,.METRE.));\n"
# Pulgada definida a partir del mm (como en los FTC del NIST): manda la que asigna el contexto
PULGADA = (MM + "#11=LENGTH_MEASURE_WITH_UNIT(LENGTH_MEASURE(25.4),#10);\n"
           "#12=(CONVERSION_BASED_UNIT('INCH',#11)LENGTH_UNIT()NAMED_UNIT(*));\n"
           "#20=(GEOMETRIC_REPRESENTATION_CONTEXT(3)GLOBAL_UNIT_ASSIGNED_CONTEXT((#12))REPRESENTATION_CONTEXT('',''));\n")


def test_unidad_del_contexto():
    assert info_step_texto(_step(MM))["unidad"] == "mm"
    assert info_step_texto(_step(PULGADA))["unidad"] == "pulgada"


def test_pmi_semantica_y_solidos():
    pmi = "#30=DIMENSIONAL_SIZE(#1,'diameter');\n#31=FLATNESS_TOLERANCE('',$,#2,#3);\n#32=ANNOTATION_OCCURRENCE('',(),#4);\n"
    i = info_step_texto(_step(MM, pmi))
    assert i["ap"] == "AP242" and i["solidos"] == 1
    assert i["pmi_cotas"] == 1 and i["pmi_tolerancias"] == 1 and i["pmi_grafica"] == 1
    assert info_step_texto(_step(MM, esquema="CONFIG_CONTROL_DESIGN"))["pmi_semantica"] == 0


def test_clase_pdf():
    assert clase_pdf(numeros=20, glifos=372, trazos=1800, imagen_frac=0, es_3d=False) == "vectorial_trazos"  # NIST
    assert clase_pdf(numeros=13, glifos=16, trazos=400, imagen_frac=0, es_3d=False) == "vectorial_texto"    # Leister
    assert clase_pdf(numeros=0, glifos=0, trazos=0, imagen_frac=0.9, es_3d=False) == "raster"
    assert clase_pdf(numeros=0, glifos=0, trazos=0, imagen_frac=0, es_3d=True) == "3d"


def test_info_pdf_texto_y_trazos(tmp_path):
    import pymupdf
    doc = pymupdf.open()
    pag = doc.new_page()
    for i, v in enumerate(["Ø62", "35", "38,5", "53", "120"]):
        pag.insert_text((100, 200 + 30 * i), v)
    doc.save(tmp_path / "texto.pdf")
    assert info_pdf(tmp_path / "texto.pdf")["clase"] == "vectorial_texto"
    doc = pymupdf.open()
    pag = doc.new_page()
    for i in range(150):  # glifos dibujados: rellenos pequeños
        pag.draw_rect(pymupdf.Rect(50 + (i % 30) * 6, 100 + (i // 30) * 8, 54 + (i % 30) * 6, 105 + (i // 30) * 8), fill=(0, 0, 0))
    pag.insert_text((100, 500), "1 2 3 4 5")  # el cajetín también tiene números
    doc.save(tmp_path / "trazos.pdf")
    assert info_pdf(tmp_path / "trazos.pdf")["clase"] == "vectorial_trazos"


def _a(ruta, r, **info):
    return Archivo(ruta, Path(ruta).suffix.lower(), r, 1, info)


def test_grado():
    stp = _a("p.stp", "3d_neutro", pmi_semantica=0)
    assert grado([stp, _a("p.pdf", "plano_2d", clase="vectorial_texto")])[0] == "GOLD-A"
    assert grado([stp, _a("p.pdf", "plano_2d", clase="vectorial_trazos")])[0] == "GOLD-B"
    pmi = _a("p.stp", "3d_neutro", pmi_semantica=5, pmi_cotas=2, pmi_tolerancias=3)
    assert grado([pmi, _a("p.pdf", "plano_2d", clase="vectorial_trazos")])[0] == "MBD-PMI"
    assert grado([_a("p.jpg", "imagen", px=[3300, 2550])])[0] == "SOLO-PLANO"
    assert grado([stp, _a("p.bmp", "imagen", px=[200, 150])])[0] == "SOLO-3D"  # miniatura, no plano
    assert grado([_a("p.ipt", "3d_nativo"), _a("p.idw", "plano_nativo")])[0] == "GOLD-A"


def test_roles_y_clave():
    assert rol(Path("x.prt.5")) == "3d_nativo" and rol(Path("x.CATPart")) == "3d_nativo"
    assert rol(Path("x.idw")) == "plano_nativo" and rol(Path("x.dwfx")) == "plano_2d"
    assert clave_pieza("SHRPRO-V1 1120.13-A Shaft 1.step") == "SHRPRO-V1 1120.13"
    assert clave_pieza("Shredder V2.0 CAD.step") is None


def test_inventariar_por_nombre(tmp_path):
    for n in ["Placa.ipt", "Placa.idw", "Suelta.ipt", "notas.txt"]:
        (tmp_path / n).write_bytes(b"x")
    inv = inventariar(tmp_path, agrupar="nombre")
    grados = {p["pieza"].split("/")[-1]: p["grado"] for p in inv["piezas"]}
    assert grados == {"Placa": "GOLD-A", "Suelta": "SOLO-3D"}
