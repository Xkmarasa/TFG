"""Reconocimiento de elementos en la B-rep con aprendizaje automático (V9, E-053).

Cada cara se describe con rasgos invariantes a la posición (SyntheticGen --caras) y se clasifica en el elemento que la
creó: base, chaflán, redondeo, taladro, chavetero, ranura o cajera. Se entrena SOLO con piezas sintéticas propias (sin
problemas de licencia) y se evalúa:
  · por piezas (validación cruzada agrupada: una pieza nunca está a la vez en entrenamiento y en prueba);
  · por familias (se deja fuera una familia entera: ¿reconoce elementos en piezas de un tipo que no ha visto?);
  · frente a dos referencias: la clase mayoritaria y una heurística por tipo de superficie.
"""
from __future__ import annotations

import json

import numpy as np
import pandas as pd
from sklearn.dummy import DummyClassifier
from sklearn.ensemble import RandomForestClassifier
from sklearn.metrics import classification_report, confusion_matrix, f1_score
from sklearn.model_selection import GroupKFold

NUMERICOS = ["area_rel", "area_mm2", "radio_mm", "radio2_mm", "radio_rel", "dir_larga", "dir_media", "dir_corta",
             "convexidad", "coaxial", "aristas", "bucles", "vecinas", "vec_plano", "vec_cilindro", "vec_cono", "vec_toro",
             "vec_otras", "pos_larga", "pos_media", "pos_corta", "extension_rel",
             # E-106 y E-107: entre dos caras planas opuestas en la dirección más corta (pasante o ciego) y barrido de las
             # aristas en arco (90° la esquina de una cajera, 180° el extremo de un chavetero, 360° un taladro).
             "entre_opuestas", "barrido_deg",
             # E-109: vecinas cilíndricas convexas y cóncavas (el resalte de un eje frente al fondo de un taladro).
             "vec_cil_convexo", "vec_cil_concavo"]
TIPOS = ["plano", "cilindro", "cono", "toro", "esfera", "libre"]
CLASES = ["base", "chaflan", "redondeo", "taladro", "chavetero", "ranura", "cajera"]


def cargar(rutas) -> pd.DataFrame:
    filas = []
    for r in rutas:
        with open(r, encoding="utf-8") as fh:
            filas += [json.loads(x) for x in fh if x.strip()]
    return pd.DataFrame(filas)


def matriz(df: pd.DataFrame) -> pd.DataFrame:
    # Los rasgos que traiga la tabla: las caras extraídas antes de E-107 y E-109 no traen todos los rasgos. Entrenar y
    # predecir con extracciones distintas no vale (tienen columnas distintas); hay que extraer de nuevo.
    X = df[[c for c in NUMERICOS if c in df.columns]].astype(float).copy()
    for t in TIPOS:
        X[f"tipo_{t}"] = (df["tipo"] == t).astype(float)
    return X


def heuristica(df: pd.DataFrame) -> np.ndarray:
    """Referencia sin aprendizaje: cono → chaflán; toro → redondeo; cilindro cóncavo no coaxial → taladro; resto, base."""
    out = np.full(len(df), "base", dtype=object)
    out[(df["tipo"] == "cono").values] = "chaflan"
    out[(df["tipo"] == "toro").values] = "redondeo"
    out[((df["tipo"] == "cilindro") & (df["convexidad"] < 0) & (df["coaxial"] == 0)).values] = "taladro"
    return out


def modelo() -> RandomForestClassifier:
    return RandomForestClassifier(n_estimators=300, class_weight="balanced", min_samples_leaf=2, random_state=0, n_jobs=-1)


def _metricas(y, p) -> dict:
    etiquetas = [c for c in CLASES if c in set(y) | set(p)]
    rep = classification_report(y, p, labels=etiquetas, output_dict=True, zero_division=0)
    reales = [c for c in CLASES if c in set(y)]
    return {"f1_macro": round(f1_score(y, p, labels=etiquetas, average="macro", zero_division=0), 3),
            # F1 medio de las clases que la familia tiene de verdad: no cuenta como clase aparte cada clase ajena predicha
            # (esos errores ya bajan la exhaustividad de la clase verdadera).
            "f1_macro_clases_reales": round(f1_score(y, p, labels=reales, average="macro", zero_division=0), 3),
            "exactitud": round(float(np.mean(np.asarray(y) == np.asarray(p))), 3),
            "por_clase": {c: {k: round(rep[c][k], 3) for k in ("precision", "recall", "f1-score", "support")} for c in etiquetas},
            "confusion": {"etiquetas": etiquetas, "matriz": confusion_matrix(y, p, labels=etiquetas).tolist()}}


def validacion_por_piezas(df: pd.DataFrame, k: int = 5) -> dict:
    X, y, g = matriz(df), df["etiqueta"].values, df["pieza"].values
    pred = np.empty(len(df), dtype=object); prob = np.zeros(len(df))
    for tr, te in GroupKFold(n_splits=k).split(X, y, g):
        m = modelo().fit(X.iloc[tr], y[tr])
        pred[te] = m.predict(X.iloc[te]); prob[te] = m.predict_proba(X.iloc[te]).max(axis=1)
    dummy = DummyClassifier(strategy="most_frequent").fit(X, y).predict(X)
    return {"modelo": _metricas(y, pred), "mayoritaria": _metricas(y, dummy), "heuristica": _metricas(y, heuristica(df)),
            "confianza_media_aciertos": round(float(prob[pred == y].mean()), 3),
            "confianza_media_fallos": round(float(prob[pred != y].mean()), 3) if (pred != y).any() else None}


def validacion_por_familias(df: pd.DataFrame) -> dict:
    """Se entrena con todas las familias menos una y se prueba con ella."""
    X, y = matriz(df), df["etiqueta"].values
    out = {}
    for fam in sorted(df["familia"].unique()):
        te = (df["familia"] == fam).values
        m = modelo().fit(X[~te], y[~te])
        pred = m.predict(X[te])
        # Una clase que solo existe en la familia de prueba (chavetero y ranura en ejes, cajera en placas) no puede
        # aprenderse: se informa aparte el F1 sobre las caras de clases vistas en el entrenamiento.
        vistas = set(y[~te])
        k = np.isin(y[te], list(vistas))
        out[fam] = {"modelo": _metricas(y[te], pred), "heuristica": _metricas(y[te], heuristica(df[te])),
                    "clases_no_vistas": sorted(set(y[te]) - vistas),
                    "modelo_clases_vistas": _metricas(y[te][k], pred[k]) if k.any() else None}
    return out


def validacion_con_aleatorias(df_fam: pd.DataFrame, df_ale: pd.DataFrame) -> dict:
    """E-054: ¿mejoran las piezas aleatorias (elementos cruzados entre familias) la generalización?
    · «familias + aleatorias»: se entrena con las aleatorias y cuatro familias y se prueba con la quinta;
    · «solo aleatorias»: se entrena solo con las aleatorias y se prueba con cada familia."""
    Xa, ya = matriz(df_ale), df_ale["etiqueta"].values
    Xf, yf = matriz(df_fam), df_fam["etiqueta"].values
    # Cada pieza aleatoria parte del modelo de una familia (ALE-<letra>-…). Para que la familia de prueba sea de verdad
    # nueva, se quitan también las aleatorias construidas sobre ella; si no, el modelo ya ha visto su geometría base.
    letra = {"bridas": "B", "casquillos": "C", "ejes": "E", "escuadras": "S", "placas": "P"}
    base_ale = df_ale["pieza"].str.split("-").str[1].values
    out = {}
    for fam in sorted(df_fam["familia"].unique()):
        te = (df_fam["familia"] == fam).values
        otras = base_ale != letra.get(fam, "?")
        solo = modelo().fit(Xa[otras], ya[otras])
        m = modelo().fit(pd.concat([Xa[otras], Xf[~te]]), np.concatenate([ya[otras], yf[~te]]))
        con_misma = modelo().fit(pd.concat([Xa, Xf[~te]]), np.concatenate([ya, yf[~te]]))
        out[fam] = {"familias_y_aleatorias": _metricas(yf[te], m.predict(Xf[te])),
                    "solo_aleatorias": _metricas(yf[te], solo.predict(Xf[te])),
                    "con_aleatorias_de_la_misma_base": _metricas(yf[te], con_misma.predict(Xf[te])),
                    "heuristica": _metricas(yf[te], heuristica(df_fam[te]))}
    return out


def validacion_con_genericas(df_fam: pd.DataFrame, df_gen: pd.DataFrame, df_ale: pd.DataFrame | None = None) -> dict:
    """E-055: piezas genéricas (prismas, perfiles y cuerpos de revolución al azar, sin el modelo de ninguna familia).
    Para cada familia de prueba:
    · «solo genéricas»: el modelo no ha visto ninguna pieza de las familias;
    · «genéricas + cuatro familias»: se añaden las otras cuatro familias;
    · «genéricas + cuatro familias + aleatorias»: se añaden también las piezas de E-054 construidas sobre otras familias.
    Como las genéricas no parten de ninguna familia, no hay fuga de la familia de prueba."""
    Xg, yg = matriz(df_gen), df_gen["etiqueta"].values
    Xf, yf = matriz(df_fam), df_fam["etiqueta"].values
    solo = modelo().fit(Xg, yg)
    letra = {"bridas": "B", "casquillos": "C", "ejes": "E", "escuadras": "S", "placas": "P"}
    out = {}
    for fam in sorted(df_fam["familia"].unique()):
        te = (df_fam["familia"] == fam).values
        m = modelo().fit(pd.concat([Xg, Xf[~te]]), np.concatenate([yg, yf[~te]]))
        r = {"solo_genericas": _metricas(yf[te], solo.predict(Xf[te])),
             "genericas_y_familias": _metricas(yf[te], m.predict(Xf[te])),
             "heuristica": _metricas(yf[te], heuristica(df_fam[te]))}
        if df_ale is not None and len(df_ale):
            otras = df_ale["pieza"].str.split("-").str[1].values != letra.get(fam, "?")
            Xa, ya = matriz(df_ale[otras]), df_ale["etiqueta"].values[otras]
            m3 = modelo().fit(pd.concat([Xg, Xf[~te], Xa]), np.concatenate([yg, yf[~te], ya]))
            r["genericas_familias_y_aleatorias"] = _metricas(yf[te], m3.predict(Xf[te]))
        out[fam] = r
    return out


def ece(confianza: np.ndarray, acierto: np.ndarray, bins: int = 10) -> float:
    """Error de calibración esperado: media, pesada por el número de caras, de |exactitud − confianza| en cada tramo."""
    confianza, acierto = np.asarray(confianza, float), np.asarray(acierto, float)
    bordes = np.linspace(0, 1, bins + 1)
    e = 0.0
    for a, b in zip(bordes[:-1], bordes[1:]):
        k = (confianza > a) & (confianza <= b) if a > 0 else (confianza >= a) & (confianza <= b)
        if k.any():
            e += k.mean() * abs(acierto[k].mean() - confianza[k].mean())
    return round(float(e), 4)


def revision(confianza: np.ndarray, acierto: np.ndarray, umbrales=(0.5, 0.6, 0.7, 0.8, 0.9)) -> list[dict]:
    """Si se mandan a revisar las caras con confianza < umbral: qué parte se revisa, qué exactitud queda en el resto y
    qué parte de los errores se ha mandado a revisar."""
    confianza, acierto = np.asarray(confianza, float), np.asarray(acierto, bool)
    out = []
    for u in umbrales:
        aut = confianza >= u
        out.append({"umbral": u, "revisadas": round(float((~aut).mean()), 3),
                    "exactitud_automaticas": round(float(acierto[aut].mean()), 3) if aut.any() else None,
                    "errores_detectados": round(float((~acierto & ~aut).sum() / max(1, (~acierto).sum())), 3)})
    return out


def confianza_por_familias(df_fam: pd.DataFrame, df_gen: pd.DataFrame, k: int = 5) -> dict:
    """V11 (E-058): ¿se puede fiar la confianza del modelo en una familia que no ha visto?
    Se entrena con las genéricas y se prueba con cada familia, con la probabilidad del bosque tal cual y calibrada por
    regresión isotónica con validación cruzada agrupada por piezas de las genéricas (CalibratedClassifierCV). Se informa
    del error de calibración (ECE) y de la curva de revisión (qué se revisa a cada umbral y cuántos errores se cazan)."""
    from sklearn.calibration import CalibratedClassifierCV

    Xg, yg, gg = matriz(df_gen), df_gen["etiqueta"].to_numpy(dtype=object), df_gen["pieza"].to_numpy(dtype=object)
    crudo = modelo().fit(Xg, yg)
    cal = CalibratedClassifierCV(modelo(), method="isotonic", cv=list(GroupKFold(n_splits=k).split(Xg, yg, gg))).fit(Xg, yg)
    out, todos = {}, {"crudo": ([], []), "calibrado": ([], [])}
    for fam in sorted(df_fam["familia"].unique()):
        te = (df_fam["familia"] == fam).values
        Xf, yf = matriz(df_fam[te]), df_fam["etiqueta"].to_numpy(dtype=object)[te]
        r = {}
        for nombre, m in (("crudo", crudo), ("calibrado", cal)):
            pr = m.predict_proba(Xf)
            pred = m.classes_[pr.argmax(axis=1)]; conf = pr.max(axis=1); ok = pred == yf
            todos[nombre][0].extend(conf); todos[nombre][1].extend(ok)
            r[nombre] = {"exactitud": round(float(ok.mean()), 3), "confianza_media": round(float(conf.mean()), 3),
                         "ece": ece(conf, ok), "revision": revision(conf, ok)}
        out[fam] = r
    out["todas"] = {n: {"exactitud": round(float(np.mean(a)), 3), "confianza_media": round(float(np.mean(c)), 3),
                        "ece": ece(np.array(c), np.array(a)), "revision": revision(np.array(c), np.array(a))}
                    for n, (c, a) in todos.items()}
    return out


def evaluar_reales(df_entreno: pd.DataFrame, df_reales: pd.DataFrame, calibrar: bool = True, k: int = 5) -> dict:
    """E-063: acierto en piezas reales con etiquetas «de plata» (las de la lectura con reglas en piezas que su lector
    reconoce por completo, columna «etiqueta_lectura»). Devuelve las métricas, las de cada pieza y la curva de revisión
    con la confianza calibrada (isotónica, validación agrupada por piezas del entrenamiento)."""
    from sklearn.calibration import CalibratedClassifierCV

    X, y, g = matriz(df_entreno), df_entreno["etiqueta"].to_numpy(dtype=object), df_entreno["pieza"].to_numpy(dtype=object)
    m = CalibratedClassifierCV(modelo(), method="isotonic", cv=list(GroupKFold(n_splits=k).split(X, y, g))) if calibrar else modelo()
    m.fit(X, y)
    pr = m.predict_proba(matriz(df_reales))
    pred = m.classes_[pr.argmax(axis=1)]; conf = pr.max(axis=1)
    yr = df_reales["etiqueta_lectura"].to_numpy(dtype=object); ok = pred == yr
    piezas = {}
    for p in sorted(df_reales["pieza"].unique()):
        s = (df_reales["pieza"] == p).to_numpy()
        piezas[p] = {"familia": df_reales["familia"].to_numpy()[s][0], "caras": int(s.sum()),
                     "exactitud": round(float(ok[s].mean()), 3), "errores": int((~ok[s]).sum())}
    return {"metricas": _metricas(yr, pred), "ece": ece(conf, ok), "revision": revision(conf, ok), "piezas": piezas,
            "confianza_media": round(float(conf.mean()), 3)}


def predecir(df_entreno: pd.DataFrame, df_nuevo: pd.DataFrame) -> pd.DataFrame:
    """Predicción y confianza (probabilidad de la clase elegida) de cada cara nueva."""
    m = modelo().fit(matriz(df_entreno), df_entreno["etiqueta"].values)
    proba = m.predict_proba(matriz(df_nuevo))
    out = df_nuevo[["pieza", "cara", "tipo"]].copy()
    out["prediccion"] = m.classes_[proba.argmax(axis=1)]
    out["confianza"] = proba.max(axis=1).round(3)
    return out


def cargar_modelo(ruta: str) -> dict:
    """Modelo guardado por scripts/ml/entrenar_modelo.py (E-113): {"modelo": clasificador calibrado, "meta": metadatos}."""
    import joblib
    return joblib.load(ruta)


def predecir_con(paquete: dict, df_nuevo: pd.DataFrame) -> pd.DataFrame:
    """Predicción y confianza calibrada de cada cara con un modelo guardado, con las columnas con que se entrenó."""
    m, cols = paquete["modelo"], paquete["meta"]["rasgos"]
    X = matriz(df_nuevo).reindex(columns=cols, fill_value=0.0)
    proba = m.predict_proba(X)
    out = df_nuevo[["pieza", "cara", "tipo"]].copy()
    out["prediccion"] = m.classes_[proba.argmax(axis=1)]
    out["confianza"] = proba.max(axis=1).round(3)
    return out
