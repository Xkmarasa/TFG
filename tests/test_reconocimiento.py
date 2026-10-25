"""Pruebas del reconocimiento de elementos por caras (V9) con caras construidas para la prueba."""
import os
import sys

import pandas as pd

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "src"))
from drawing_ai.ml.reconocimiento import (NUMERICOS, ece, heuristica, matriz, revision,  # noqa: E402
                                          validacion_con_aleatorias, validacion_con_genericas, validacion_por_familias)


def _cara(pieza, familia, tipo, etiqueta, convexidad=1, coaxial=1, radio=10.0):
    d = {c: 0.0 for c in NUMERICOS}
    d.update({"pieza": pieza, "familia": familia, "cara": 0, "tipo": tipo, "etiqueta": etiqueta,
              "convexidad": convexidad, "coaxial": coaxial, "radio_mm": radio})
    return d


def test_matriz_y_heuristica():
    df = pd.DataFrame([_cara("a", "f", "cono", "chaflan"), _cara("a", "f", "toro", "redondeo"),
                       _cara("a", "f", "cilindro", "taladro", convexidad=-1, coaxial=0), _cara("a", "f", "plano", "base")])
    X = matriz(df)
    assert X.shape == (4, len(NUMERICOS) + 6) and X["tipo_cono"].tolist() == [1, 0, 0, 0]
    assert heuristica(df).tolist() == ["chaflan", "redondeo", "taladro", "base"]


def test_familia_fuera_informa_las_clases_no_vistas():
    filas = []
    for i in range(6):
        filas += [_cara(f"e{i}", "ejes", "cilindro", "base"), _cara(f"e{i}", "ejes", "plano", "chavetero", radio=0)]
        filas += [_cara(f"p{i}", "placas", "cilindro", "base"), _cara(f"p{i}", "placas", "cono", "chaflan", radio=2)]
    r = validacion_por_familias(pd.DataFrame(filas))
    assert r["ejes"]["clases_no_vistas"] == ["chavetero"] and r["ejes"]["modelo_clases_vistas"] is not None
    assert r["placas"]["clases_no_vistas"] == ["chaflan"]


def test_aleatorias_de_la_misma_base_quedan_fuera():
    """Las piezas aleatorias construidas sobre la familia de prueba (ALE-E-… para ejes) no entran en el entrenamiento."""
    fam, ale = [], []
    for i in range(6):
        fam += [_cara(f"e{i}", "ejes", "cilindro", "base"), _cara(f"e{i}", "ejes", "plano", "chavetero", radio=0)]
        fam += [_cara(f"p{i}", "placas", "cilindro", "base"), _cara(f"p{i}", "placas", "cono", "chaflan", radio=2)]
        # Solo las aleatorias sobre ejes tienen la clase «ranura», con las mismas caras que el chavetero de los ejes.
        ale += [_cara(f"ALE-E-{i:04d}", "x", "cilindro", "base"), _cara(f"ALE-E-{i:04d}", "x", "plano", "ranura", radio=0)]
        ale += [_cara(f"ALE-P-{i:04d}", "x", "cilindro", "base"), _cara(f"ALE-P-{i:04d}", "x", "cono", "chaflan", radio=2)]
    r = validacion_con_aleatorias(pd.DataFrame(fam), pd.DataFrame(ale))["ejes"]
    assert "ranura" not in r["solo_aleatorias"]["por_clase"]
    assert "ranura" in r["con_aleatorias_de_la_misma_base"]["por_clase"]


def test_genericas_dan_las_tres_variantes():
    fam, gen, ale = [], [], []
    for i in range(6):
        fam += [_cara(f"e{i}", "ejes", "cilindro", "base"), _cara(f"e{i}", "ejes", "cono", "chaflan", radio=2)]
        fam += [_cara(f"p{i}", "placas", "plano", "base"), _cara(f"p{i}", "placas", "cilindro", "taladro", convexidad=-1, coaxial=0)]
        gen += [_cara(f"GEN-P-{i:04d}", "x", "plano", "base"), _cara(f"GEN-P-{i:04d}", "x", "cono", "chaflan", radio=2)]
        ale += [_cara(f"ALE-P-{i:04d}", "x", "plano", "base"), _cara(f"ALE-P-{i:04d}", "x", "cilindro", "taladro", convexidad=-1, coaxial=0)]
    r = validacion_con_genericas(pd.DataFrame(fam), pd.DataFrame(gen), pd.DataFrame(ale))
    assert set(r) == {"ejes", "placas"}
    assert {"solo_genericas", "genericas_y_familias", "genericas_familias_y_aleatorias", "heuristica"} <= set(r["ejes"])
    assert r["ejes"]["solo_genericas"]["por_clase"]["chaflan"]["f1-score"] == 1.0


def test_ece_y_revision():
    # Bien calibrado: 80 % de confianza y 80 % de aciertos → ECE 0.
    conf = [0.8] * 10
    ok = [True] * 8 + [False] * 2
    assert ece(conf, ok) == 0.0
    # Sobreconfiado: 100 % de confianza y 50 % de aciertos → ECE 0,5.
    assert ece([1.0] * 4, [True, False, True, False]) == 0.5
    # Revisar por debajo de 0,7: se revisan las dos caras dudosas, que son los dos errores.
    r = revision([0.95, 0.9, 0.6, 0.5], [True, True, False, False], umbrales=(0.7,))[0]
    assert r == {"umbral": 0.7, "revisadas": 0.5, "exactitud_automaticas": 1.0, "errores_detectados": 1.0}


def test_modelo_guardado_predice_con_sus_columnas(tmp_path):
    """E-113: un modelo guardado con sus metadatos se carga y predice con las columnas con que se entrenó, aunque a las
    caras nuevas les falte algún rasgo."""
    import joblib
    from sklearn.ensemble import RandomForestClassifier

    from drawing_ai.ml.reconocimiento import cargar_modelo, predecir_con
    filas = []
    for i in range(8):
        filas += [_cara(f"x{i}", "f", "cono", "chaflan"), _cara(f"x{i}", "f", "cilindro", "taladro", convexidad=-1, coaxial=0)]
    df = pd.DataFrame(filas)
    X = matriz(df)
    m = RandomForestClassifier(n_estimators=10, random_state=0).fit(X, df["etiqueta"])
    ruta = tmp_path / "modelo.joblib"
    joblib.dump({"modelo": m, "meta": {"version": "prueba", "rasgos": list(X.columns)}}, ruta)
    nuevas = df.drop(columns=["radio_mm"]).head(2)          # le falta un rasgo
    p = predecir_con(cargar_modelo(str(ruta)), nuevas)
    assert p["prediccion"].tolist() == ["chaflan", "taladro"] and p["confianza"].between(0, 1).all()
