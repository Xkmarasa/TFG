"""Pruebas del lector de PMI semántica AP242 (E-042) con un fragmento mínimo: una cota de Ø en pulgadas con valor
nominal (entidad compleja), una de situación en mm con solo límites, una angular, una tolerancia de posición
(entidad compleja con su supertipo GEOMETRIC_TOLERANCE), una de planitud, una ± y un datum."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
from drawing_ai.validation.referencias_pmi import cotas_pmi, humanas_pmi, resumen_pmi  # noqa: E402

STEP = """ISO-10303-21;
HEADER;
ENDSEC;
DATA;
#1=(LENGTH_UNIT()NAMED_UNIT(*)SI_UNIT(.MILLI.,.METRE.));
#2=(CONVERSION_BASED_UNIT('INCH',#3)LENGTH_UNIT()NAMED_UNIT(#4));
#3=LENGTH_MEASURE_WITH_UNIT(LENGTH_MEASURE(25.4),#1);
#4=DIMENSIONAL_EXPONENTS(1.,0.,0.,0.,0.,0.,0.);
#5=(NAMED_UNIT(*)PLANE_ANGLE_UNIT()SI_UNIT($,.RADIAN.));
#10=DIMENSIONAL_SIZE(#90,'diameter');
#11=(LENGTH_MEASURE_WITH_UNIT()MEASURE_REPRESENTATION_ITEM()MEASURE_WITH_UNIT(LENGTH_MEASURE(0.25),#2)
REPRESENTATION_ITEM('nominal value'));
#12=SHAPE_DIMENSION_REPRESENTATION('',(#11),#80);
#13=DIMENSIONAL_CHARACTERISTIC_REPRESENTATION(#10,#12);
#20=DIMENSIONAL_LOCATION('linear distance','',#91,#92);
#21=(LENGTH_MEASURE_WITH_UNIT()MEASURE_REPRESENTATION_ITEM()MEASURE_WITH_UNIT(LENGTH_MEASURE(9.9),#1)
REPRESENTATION_ITEM('lower limit'));
#22=(LENGTH_MEASURE_WITH_UNIT()MEASURE_REPRESENTATION_ITEM()MEASURE_WITH_UNIT(LENGTH_MEASURE(10.1),#1)
REPRESENTATION_ITEM('upper limit'));
#23=SHAPE_DIMENSION_REPRESENTATION('',(#21,#22),#80);
#24=DIMENSIONAL_CHARACTERISTIC_REPRESENTATION(#20,#23);
#30=ANGULAR_SIZE(#90,'angle',.EQUAL.);
#31=(MEASURE_REPRESENTATION_ITEM()MEASURE_WITH_UNIT(PLANE_ANGLE_MEASURE(1.5707963267949),#5)
PLANE_ANGLE_MEASURE_WITH_UNIT()REPRESENTATION_ITEM('nominal value'));
#32=SHAPE_DIMENSION_REPRESENTATION('',(#31),#80);
#33=DIMENSIONAL_CHARACTERISTIC_REPRESENTATION(#30,#32);
#40=(GEOMETRIC_TOLERANCE('','',#41,#93)GEOMETRIC_TOLERANCE_WITH_DATUM_REFERENCE((#50))POSITION_TOLERANCE());
#41=LENGTH_MEASURE_WITH_UNIT(LENGTH_MEASURE(0.1),#1);
#42=FLATNESS_TOLERANCE('','',#41,#94);
#43=PLUS_MINUS_TOLERANCE(#44,#10);
#44=TOLERANCE_VALUE(#41,#41);
#50=DATUM('','',#95,.F.,'A');
ENDSEC;
END-ISO-10303-21;
"""


def test_cotas_unidades_y_limites():
    cotas = {c.nombre: c for c in cotas_pmi(STEP)}
    assert cotas["diameter"].clase == "tamaño" and abs(cotas["diameter"].valor - 6.35) < 1e-6      # 0,25 in
    assert cotas["linear distance"].clase == "situación" and abs(cotas["linear distance"].valor - 10.0) < 1e-6
    assert cotas["angle"].clase == "angular" and abs(cotas["angle"].valor - 90.0) < 1e-3


def test_resumen_cuenta_una_tolerancia_por_entidad():
    r = resumen_pmi(STEP)
    assert r["cotas"] == 3
    assert r["tolerancias"] == {"POSITION_TOLERANCE": 1, "FLATNESS_TOLERANCE": 1}
    assert r["tolerancias_dimensionales"] == 1 and r["datums"] == 1


def test_humanas_sin_angulares():
    h = humanas_pmi(STEP)
    assert sorted((x.simbolo, round(x.valor, 2)) for x in h) == [("", 10.0), ("Ø", 6.35)]
