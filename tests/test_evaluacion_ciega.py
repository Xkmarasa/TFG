"""α de Krippendorff: casos de referencia conocidos."""
import math

from drawing_ai.validation.evaluacion_ciega import alfa_krippendorff


def test_acuerdo_perfecto_vale_1():
    assert alfa_krippendorff([["A", "A"], ["B", "B"], ["A", "A"]]) == 1.0


def test_desacuerdo_sistematico_es_negativo():
    assert alfa_krippendorff([["A", "B"], ["B", "A"], ["A", "B"], ["B", "A"]]) < 0


def test_ejemplo_krippendorff_nominal():
    # Ejemplo clásico (Krippendorff, 2011, «Computing Krippendorff's Alpha-Reliability»): 4 evaluadores, 12 unidades,
    # datos nominales con faltantes → α ≈ 0,743.
    datos = [
        [1, 1, None, 1], [2, 2, 3, 2], [3, 3, 3, 3], [3, 3, 3, 3], [2, 2, 2, 2], [1, 2, 3, 4],
        [4, 4, 4, 4], [1, 1, 2, 1], [2, 2, 2, 2], [None, 5, 5, 5], [None, None, 1, 1], [None, None, 3, None],
    ]
    assert math.isclose(alfa_krippendorff(datos), 0.743, abs_tol=0.001)
