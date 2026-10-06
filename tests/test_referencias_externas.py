"""Pruebas del comparador de referencias externas con un STEP mínimo (casquillo con valona)."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
from drawing_ai.validation.referencias_externas import CotaHumana, comparar, cotas_reglas, geometria_step  # noqa: E402


def _step():
    # Casquillo: Ø20 exterior (0..30), Ø30 valona (0..5), Ø12 interior; eje Z.
    L = []
    n = [100]

    def e(txt):
        n[0] += 1; L.append(f"#{n[0]} = {txt};"); return n[0]

    def pt(x, y, z): return e(f"CARTESIAN_POINT('', ({x}, {y}, {z}))")
    dz = e("DIRECTION('', (0., 0., 1.))"); dx = e("DIRECTION('', (1., 0., 0.))")

    def ax(z): return e(f"AXIS2_PLACEMENT_3D('', #{pt(0., 0., z)}, #{dz}, #{dx})")

    def circ(r, z): return e(f"CIRCLE('', #{ax(z)}, {r})")

    def edge(r, z):
        v = e(f"VERTEX_POINT('', #{pt(r, 0., z)})")
        return e(f"EDGE_CURVE('', #{v}, #{v}, #{circ(r, z)}, .T.)")

    def face(surf, sense, aristas):
        oes = ", ".join(f"#{e(f'ORIENTED_EDGE({chr(39)}{chr(39)}, *, *, #{a}, .T.)')}" for a in aristas)
        loop = e(f"EDGE_LOOP('', ({oes}))")
        b = e(f"FACE_OUTER_BOUND('', #{loop}, .T.)")
        e(f"ADVANCED_FACE('', (#{b}), #{surf}, {sense})")

    face(e(f"CYLINDRICAL_SURFACE('', #{ax(0.)}, 10.)"), ".T.", [edge(10., 5.), edge(10., 30.)])
    face(e(f"CYLINDRICAL_SURFACE('', #{ax(0.)}, 15.)"), ".T.", [edge(15., 0.), edge(15., 5.)])
    face(e(f"CYLINDRICAL_SURFACE('', #{ax(0.)}, 6.)"), ".F.", [edge(6., 0.), edge(6., 30.)])
    face(e(f"PLANE('', #{ax(0.)})"), ".F.", [edge(15., 0.), edge(6., 0.)])
    face(e(f"PLANE('', #{ax(5.)})"), ".T.", [edge(15., 5.), edge(10., 5.)])
    face(e(f"PLANE('', #{ax(30.)})"), ".T.", [edge(10., 30.), edge(6., 30.)])
    return "ISO-10303-21;\nHEADER;\nENDSEC;\nDATA;\n" + "\n".join(L) + "\nENDSEC;\nEND-ISO-10303-21;\n"


def test_geometria_y_reglas():
    g = geometria_step(_step())
    assert g.longitud == 30.0
    assert [(D, l) for D, l, _ in g.diametros] == [(12.0, "int"), (20.0, "ext"), (30.0, "ext")]
    assert g.referencia == 0.0  # la cara de la valona es la mayor
    valores = sorted((r.tipo, r.valor) for r in cotas_reglas(g))
    assert ("longitud", 5.0) in valores and ("longitud", 30.0) in valores and ("Ø", 12.0) in valores


def test_comparar_clasifica():
    g = geometria_step(_step())
    h = [CotaHumana(30.0, "Ø", "Ø30", ()), CotaHumana(25.0, "", "25", ()), CotaHumana(20.0, "", "20", ()), CotaHumana(4.0, "", "4", ())]
    r = comparar(g, h)
    clases = [f["clase"] for f in r["humanas"]]
    assert clases[0] == "coincide con las reglas"
    assert clases[1] == "longitud desde otra referencia (cadena)"   # 30 - 5
    assert clases[2] == "Ø acotado sin símbolo (medida transversal)"
    assert clases[3] == "espesor de pared (las reglas lo dejan implícito en los Ø)"  # (20 - 12) / 2
    assert all(x["valor"] != 20.0 for x in r["solo_reglas"])  # el Ø20 sin símbolo cuenta como esa cota
