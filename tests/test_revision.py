"""Pruebas del revisor de planos (V8, E-073): juicio de estilo frente al perfil e informe."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
from drawing_ai.revision.revisar import a_html, campos_vacios, desviaciones_estilo, escala_incoherente, indice_html, informe, resumen_carpeta  # noqa: E402

PERFIL = {"Nombre": "Empresa", "Norma": {"PrimeraFilaCm": 1.2, "PasoFilaCm": 0.8, "LadoHorizontales": "Abajo", "LadoVerticales": "Derecha"},
          "TextoRadialHorizontal": True, "ToleranciaGeneral": "UNE-EN 22768-1 (ISO 2768-m)", "RugosidadGeneralRa": 3.2}


def serie(lado, distancias, orientacion="H"):
    return [{"orientacion": orientacion, "vista": 0, "lado": lado, "distancia_cm": d, "vecinas": []} for d in distancias]


def estilo(lineales, notas=("Tolerancias generales UNE-EN 22768-1 (ISO 2768-m). Plano",), ra="Ra 3,2"):
    return {"lineales": lineales, "texto_radial": "kInlineHorizontalDimensionText", "notas": list(notas),
            "rugosidades": [{"general": True, "ra": ra}]}


def test_un_plano_con_el_estilo_de_la_empresa_no_tiene_desviaciones():
    assert desviaciones_estilo(estilo(serie("abajo", [1.2, 2.0, 2.8])), PERFIL) == []


def test_primera_fila_paso_y_lado_distintos_se_senalan():
    d = desviaciones_estilo(estilo(serie("arriba", [0.7, 1.1, 1.5])), PERFIL)
    assert any(x.startswith("Primera fila") and "7,0 mm" in x for x in d)
    assert any("paso" in x for x in d)
    assert any("por arriba" in x for x in d)


def test_tolerancia_y_rugosidad_generales():
    d = desviaciones_estilo(estilo(serie("abajo", [1.2, 2.0]), notas=[], ra="Ra 6,3"), PERFIL)
    assert any("no indica la tolerancia general" in x for x in d)
    assert any("Ra 6,3" in x for x in d)


def test_isometrica_que_falta_o_en_otra_esquina():
    perfil = {**PERFIL, "Isometrica": {"Esquina": "ArribaDerecha", "EscalaRelativa": 0.5, "Sombreada": False}}
    alzado = {"indice": 0, "tipo": "orto", "escala": 0.5, "sombreada": False, "caja": [5, 20, 10, 20]}
    sin_iso = {**estilo(serie("abajo", [1.2, 2.0, 2.8])), "vistas": [alzado], "borde_util": [2, 40, 2, 27]}
    assert any("no tiene vista isométrica" in x for x in desviaciones_estilo(sin_iso, perfil))
    abajo = {**sin_iso, "vistas": [alzado, {"indice": 1, "tipo": "iso", "escala": 0.2, "sombreada": False, "caja": [33, 39, 3, 8]}]}
    assert any("abajo a la derecha" in x for x in desviaciones_estilo(abajo, perfil))
    arriba = {**sin_iso, "vistas": [alzado, {"indice": 1, "tipo": "iso", "escala": 0.2, "sombreada": False, "caja": [33, 39, 21, 26]}]}
    assert desviaciones_estilo(arriba, perfil) == []
    assert desviaciones_estilo(sin_iso, PERFIL) == []      # el perfil no la pide


def test_escala_indicada_frente_a_la_de_las_vistas():
    vistas = [{"tipo": "orto", "escala": 0.5}, {"tipo": "corte", "escala": 0.5}, {"tipo": "iso", "escala": 0.25}, {"tipo": "detalle", "escala": 2}]
    bien = {"notas": ["Cotas en mm. Escala 1:2. Tolerancias generales…"], "vistas": vistas}
    assert escala_incoherente(bien) == []
    mal = {**bien, "notas": ["Cotas en mm. Escala 1:1."]}
    assert escala_incoherente(mal) == ["El plano indica escala 1:1 y ninguna vista está a esa escala (las vistas: 1:2)."]
    # en el cajetín, un campo de escala con su valor
    cajetin = {"vistas": vistas, "cajetin": [{"campo": "Prompt:SCALE", "etiqueta": "SCALE", "valor": "1 : 5"}]}
    assert len(escala_incoherente(cajetin)) == 1
    assert escala_incoherente({"notas": ["Escala 1:2"], "vistas": []}) == []        # sin vistas no se juzga


def test_campos_del_cajetin_vacios():
    perfil = {"CamposCajetin": ["Part Number", "Material"]}
    estilo_caj = {"cajetin": [{"campo": "Part Number", "etiqueta": "PART NUMBER", "valor": "PZ-001"},
                          {"campo": "Material", "etiqueta": "MATERIAL", "valor": ""}]}
    assert campos_vacios(estilo_caj, perfil) == ["Campo «MATERIAL» del cajetín sin rellenar; la empresa lo rellena siempre."]
    otro = {"cajetin": [{"campo": "Part Number", "etiqueta": "PART NUMBER", "valor": "PZ-001"}]}
    assert "no tiene el campo «Material»" in campos_vacios(otro, perfil)[0]
    assert campos_vacios({"cajetin": []}, perfil) == []                               # hoja sin cajetín
    rev = {"plano": "P", "hojas": [{"hoja": "Hoja:1", "cotas": 3, "estilo": {**estilo(serie("abajo", [1.2, 2.0])), **estilo_caj}}]}
    r = informe(rev, {**PERFIL, **perfil})
    assert r["resumen"]["nota"] == "Completar el cajetín" and r["resumen"]["cajetin"] == 1


def test_informe_nota_y_html():
    rev = {"plano": "P1", "archivo": "P1.idw", "fecha": "hoy", "hojas": [{
        "hoja": "Hoja:1", "cotas": 5,
        "legibilidad": {"Incidencias": ["Error/solape: El texto de '40' se solapa con el de '25'.",
                                        "Aviso/cruce-linea: La línea de la cota '40' cruza la de '25'."]},
        "sin_acotar": [{"vista": "VIEW1", "diametro_mm": 6.6, "circunferencias": 4}],
        "estilo": estilo(serie("abajo", [1.2, 2.0]))}]}
    inf = informe(rev, PERFIL)
    h = inf["hojas"][0]
    assert inf["resumen"]["nota"] == "Revisar" and inf["resumen"]["graves"] == 2 and inf["resumen"]["avisos"] == 1
    assert h["sin_acotar"][0].startswith("Circunferencia de Ø 6,6 mm") and "(4 iguales)" in h["sin_acotar"][0]
    limpio = informe({"plano": "P2", "hojas": [{"hoja": "1", "legibilidad": {"Incidencias": []}, "sin_acotar": [],
                                                 "estilo": estilo(serie("arriba", [0.7, 1.5]))}]}, PERFIL)
    assert limpio["resumen"]["nota"] == "Revisar el estilo"
    html = a_html(inf)
    assert "Posibles cotas que faltan" in html and "&#x27;40&#x27;" in html


def test_hoja_sin_cotas_un_solo_aviso():
    rev = {"plano": "P3", "hojas": [{"hoja": "1", "cotas": 0, "sin_cotas": True, "legibilidad": {"Incidencias": []},
                                     "sin_acotar": [], "cilindros_sin_cota": [], "estilo": estilo([])}]}
    inf = informe(rev, None)
    assert inf["resumen"]["nota"] == "Con avisos" and inf["hojas"][0]["avisos"][0].startswith("La hoja no tiene ninguna cota")


def test_cilindros_sin_cota_y_cotas_repetidas():
    rev = {"plano": "P4", "hojas": [{"hoja": "1", "cotas": 6, "legibilidad": {"Incidencias": []}, "sin_acotar": [],
                                     "cilindros_sin_cota": [{"diametro_mm": 12.0, "completo": True}],
                                     "cotas_repetidas": [{"diametro_mm": 17.0, "veces": 2}], "estilo": estilo([])}]}
    h = informe(rev, None)["hojas"][0]
    assert h["sin_acotar"] == ["Cilindro de Ø 12 mm de la pieza sin cota ni nota que lo defina en el plano."]
    assert h["avisos"][0].startswith("Cota repetida: el Ø 17 mm") and "2 veces" in h["avisos"][0]


def test_esquema_con_marcas_numeradas():
    from drawing_ai.revision.revisar import esquema_svg
    dibujo = {"ancho": 42, "alto": 29.7, "util": [1, 41, 1, 28.7], "tramos": [[5, 5, 15, 5], [5, 5, 5, 10]],
              "cotas": [{"texto": "40", "caja": [8, 9, 11, 11.4], "lineas": [[5, 12, 15, 12]]}], "notas": []}
    marcas = [{"tipo": "error", "mensaje": "texto sobre línea", "caja": [8, 9, 11, 11.4]},
              {"tipo": "falta", "mensaje": "Ø20 sin cota", "caja": [19, 21, 9, 11], "circulo": [20, 10, 1]}]
    svg = esquema_svg(dibujo, marcas)
    assert svg.startswith("<svg") and "viewBox='0 0 42 29.7'" in svg
    assert ">1</text>" in svg and ">2</text>" in svg and "#6a1b9a" in svg and ">40</text>" in svg


def test_resumen_e_indice_de_una_carpeta():
    limpio = informe({"plano": "A", "hojas": [{"hoja": "Hoja:1", "cotas": 3, "estilo": estilo(serie("abajo", [1.2, 2.0, 2.8]))}]}, PERFIL)
    con_error = informe({"plano": "B", "hojas": [{"hoja": "Hoja:1", "cotas": 3, "estilo": estilo(serie("abajo", [1.2, 2.0, 2.8])),
                                                   "legibilidad": {"Incidencias": ["Error/solape: El texto de '10' se solapa con el de '20'."]},
                                                   "sin_acotar": [{"vista": "VIEW1", "diametro_mm": 8, "circunferencias": 4}]}]}, PERFIL)
    r = resumen_carpeta([limpio, con_error])
    assert r["planos"] == 2 and r["por_nota"]["Revisar"] == 1 and r["por_nota"]["Sin incidencias"] == 1
    assert r["tipos"]["errores"] == {"problemas": 1, "planos": 1} and r["tipos"]["sin_acotar"] == {"problemas": 1, "planos": 1}
    h = indice_html([limpio, con_error])
    assert h.index("B.html") < h.index("A.html")          # el que hay que revisar, primero
    assert "posibles cotas que faltan" in h

