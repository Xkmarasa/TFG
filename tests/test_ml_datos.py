"""Coherencia de las tablas de aprendizaje con el dataset (sin Inventor)."""
import json
from pathlib import Path

import pytest

from drawing_ai.ml.datos import clase_geometrica, tabla_intenciones, tabla_necesidad

RAIZ = Path(__file__).resolve().parents[1] / "dataset" / "synthetic"
hay_dataset = pytest.mark.skipif(not RAIZ.exists(), reason="sin dataset sintético")


def test_clase_geometrica():
    assert clase_geometrica("agujero central (ajuste)") == "ajuste"
    assert clase_geometrica("taladros pasantes 6×Ø9") == "taladro"
    assert clase_geometrica("chavetero (longitud)") == "chavetero"
    assert clase_geometrica("longitud total") == "general"


@hay_dataset
def test_necesidad_positivas_igual_a_cotas_de_serie():
    """Cada cota de serie de una placa aparece exactamente una vez como candidata positiva."""
    tn = tabla_necesidad(RAIZ)
    for f in sorted(RAIZ.glob("placas/*/pieza.json"))[:20]:
        d = json.loads(f.read_text(encoding="utf-8"))
        series = sum(1 for c in d["cotas"] if c.get("Grupo") in ("serie-x", "serie-y"))
        assert int(tn[tn.pieza == d["id"]]["y_acotada"].sum()) == series, d["id"]


@hay_dataset
def test_intenciones_sin_texto_de_regla():
    ti = tabla_intenciones(RAIZ)
    assert not any("regla" in c.lower() for c in ti.columns), "la regla no debe ser un rasgo"
    assert ti["pieza"].nunique() == 240
