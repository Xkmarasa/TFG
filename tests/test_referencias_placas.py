"""Pruebas del lector y del comparador de placas (E-040) con un STEP mínimo: placa 100 × 60 × 10 con un taladro Ø10
en (30, 20), girada 30° en su plano (la orientación de área mínima debe recuperar 100 × 60)."""
import math
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
from drawing_ai.validation.referencias_externas import CotaHumana  # noqa: E402
from drawing_ai.validation.referencias_placas import comparar_placa, geometria_placa  # noqa: E402

GIRO = math.radians(30)


def _rot(x, y):
    return x * math.cos(GIRO) - y * math.sin(GIRO), x * math.sin(GIRO) + y * math.cos(GIRO)


def _step():
    L = []
    n = [100]

    def e(txt):
        n[0] += 1; L.append(f"#{n[0]} = {txt};"); return n[0]

    def pt(x, y, z):
        X, Y = _rot(x, y); return e(f"CARTESIAN_POINT('', ({X}, {Y}, {z}))")

    def dirn(x, y, z):
        X, Y = _rot(x, y) if z == 0 else (x, y); return e(f"DIRECTION('', ({X}, {Y}, {z}))")

    def ax(o, dz, dx):
        return e(f"AXIS2_PLACEMENT_3D('', #{pt(*o)}, #{dirn(*dz)}, #{dirn(*dx)})")

    def vertice(x, y, z):
        return e(f"VERTEX_POINT('', #{pt(x, y, z)})")

    def linea(a, b):
        return e(f"EDGE_CURVE('', #{a}, #{b}, #{e('LINE(' + chr(39) + chr(39) + ', #' + str(pt(0, 0, 0)) + ', #' + str(dirn(1, 0, 0)) + ')')}, .T.)")

    def circulo(cx, cy, z, r):
        v = vertice(cx + r, cy, z)
        c = e(f"CIRCLE('', #{ax((cx, cy, z), (0, 0, 1), (1, 0, 0))}, {r})")
        return e(f"EDGE_CURVE('', #{v}, #{v}, #{c}, .T.)")

    def bucle(aristas, exterior):
        oes = ", ".join(f"#{e(f'ORIENTED_EDGE({chr(39)}{chr(39)}, *, *, #{a}, .T.)')}" for a in aristas)
        lp = e(f"EDGE_LOOP('', ({oes}))")
        return e(f"{'FACE_OUTER_BOUND' if exterior else 'FACE_BOUND'}('', #{lp}, .T.)")

    def cara(sup, sentido, bounds):
        e(f"ADVANCED_FACE('', ({', '.join('#' + str(b) for b in bounds)}), #{sup}, {sentido})")

    for z in (0.0, 10.0):
        vs = [vertice(x, y, z) for x, y in ((0, 0), (100, 0), (100, 60), (0, 60))]
        ext = bucle([linea(vs[i], vs[(i + 1) % 4]) for i in range(4)], True)
        hueco = bucle([circulo(30, 20, z, 5.0)], False)
        cara(e(f"PLANE('', #{ax((0, 0, z), (0, 0, 1), (1, 0, 0))})"), ".T." if z else ".F.", [ext, hueco])
    for (x0, y0), (x1, y1), nrm in (((0, 0), (100, 0), (0, -1, 0)), ((100, 0), (100, 60), (1, 0, 0)),
                                    ((100, 60), (0, 60), (0, 1, 0)), ((0, 60), (0, 0), (-1, 0, 0))):
        vs = [vertice(x0, y0, 0), vertice(x1, y1, 0), vertice(x1, y1, 10), vertice(x0, y0, 10)]
        lado = bucle([linea(vs[i], vs[(i + 1) % 4]) for i in range(4)], True)
        cara(e(f"PLANE('', #{ax((x0, y0, 0), nrm, (0, 0, 1))})"), ".T.", [lado])
    cil = e(f"CYLINDRICAL_SURFACE('', #{ax((30, 20, 0), (0, 0, 1), (1, 0, 0))}, 5.0)")
    cara(cil, ".F.", [bucle([circulo(30, 20, 0.0, 5.0)], True), bucle([circulo(30, 20, 10.0, 5.0)], False)])
    return "ISO-10303-21;\nHEADER;\nENDSEC;\nDATA;\n" + "\n".join(L) + "\nENDSEC;\nEND-ISO-10303-21;\n"


def test_geometria_placa_girada():
    gp = geometria_placa(_step())
    assert (gp.largo, gp.ancho, gp.espesor) == (100.0, 60.0, 10.0)
    assert len(gp.taladros) == 1
    cu, cv, D = gp.taladros[0]
    assert D == 10.0 and {round(cu), round(cv)} <= {30, 20, 70, 40}


def test_simetria_y_coliso_por_centro():
    from drawing_ai.validation.referencias_placas import GeometriaPlaca
    # placa 200 × 100 con un taladro en (150, 30) y un coliso de 20 × 8 con esquina en (10, 10)
    gp = GeometriaPlaca(200.0, 100.0, 10.0, 0.0, 0.0, [(150.0, 30.0, 8.0)], [], [(10.0, 10.0, 20.0, 8.0)])
    clase = lambda v: comparar_placa(gp, [CotaHumana(v, "", str(v), ())])["humanas"][0]["clase"]
    assert clase(-20.0) == "situación desde el centro (eje de simetría)"     # 30 − 100/2, con signo (tabla de taladros)
    assert clase(14.0) == "situación de una ventana o coliso por su centro"  # 10 + 8/2


def test_comparar_placa():
    gp = geometria_placa(_step())
    humanas = [CotaHumana(100, "", "100", ()), CotaHumana(60, "", "60", ()), CotaHumana(10, "Ø", "Ø10", ()),
               CotaHumana(30, "", "30", ()), CotaHumana(20, "", "20", ()), CotaHumana(10, "espesor", "t=10", ()),
               CotaHumana(5, "R", "R5", ())]
    r = comparar_placa(gp, humanas)
    clases = [f["clase"] for f in r["humanas"]]
    assert clases[:6] == ["coincide con las reglas"] * 6
    assert clases[6] == "Ø acotado como radio (misma información)"
