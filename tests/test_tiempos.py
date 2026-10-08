"""Pruebas del cálculo del tiempo ahorrado (V1) con registros construidos para la prueba (no son medidas reales)."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
from drawing_ai.validation.tiempos import ahorro, intervalo, leer, resumen  # noqa: E402

CABECERA = "fecha;evaluador;pieza;familia;modo;minutos;aceptado_sin_cambios;falta;sobra;valor;vista;legibilidad;estilo;otra;notas\n"


def _csv(tmp_path, filas):
    p = tmp_path / "r.csv"
    p.write_text(CABECERA + "".join(filas), encoding="utf-8")
    return str(p)


def test_ahorro_e_intervalo():
    man, rev = [20, 22, 24, 30], [6, 8, 10, 12]
    assert abs(ahorro(man, rev) - (1 - 9 / 23)) < 1e-9
    lo, hi = intervalo(man, rev)
    assert lo <= ahorro(man, rev) <= hi and 0 < lo and hi < 1


def test_lectura_valida_y_errores(tmp_path):
    ruta = _csv(tmp_path, [
        "2026-10-08;E1;EJE-S-0001;Ejes;manual;25,5;;;;;;;;;\n",
        "2026-10-08;E1;EJE-S-0002;ejes;revision;8;no;1;0;0;0;2;1;0;\n",
        "2026-10-08;E1;EJE-S-0003;ejes;revision;5;si;0;0;0;0;0;0;0;\n",
        "2026-10-08;E1;EJE-S-0004;ejes;revisar;5;si;;;;;;;;\n",           # modo que no existe
        "2026-10-08;E1;EJE-S-0006;ejes;revisión;6;si;0;0;0;0;0;0;0;\n",   # con tilde también vale
        "2026-10-08;E1;EJE-S-0005;ejes;revision;5;si;1;0;0;0;0;0;0;\n",    # aceptado con correcciones
    ])
    medidas, errores = leer([ruta])
    assert len(medidas) == 4 and len(errores) == 2
    assert medidas[0].minutos == 25.5 and medidas[0].familia == "ejes"
    assert medidas[1].correcciones["legibilidad"] == 2 and medidas[1].aceptado is False


def test_resumen_sin_ahorro_con_pocas_medidas(tmp_path):
    filas = [f"x;E1;P{i};placas;manual;{20 + i};;;;;;;;;\n" for i in range(3)]
    filas += [f"x;E2;Q{i};placas;revision;{5 + i};si;0;0;0;0;0;0;0;\n" for i in range(2)]
    r = resumen(leer([_csv(tmp_path, filas)])[0])
    assert r["placas"]["ahorro"] is None and r["placas"]["aceptados"] == 2
    filas.append("x;E2;Q9;placas;revision;7;no;0;0;1;0;0;0;0;\n")
    r = resumen(leer([_csv(tmp_path, filas)])[0])
    assert r["placas"]["ahorro"] is not None and abs(r["placas"]["correcciones_por_plano"]["valor"] - 1 / 3) < 1e-9
