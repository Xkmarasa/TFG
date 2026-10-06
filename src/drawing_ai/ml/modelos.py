"""Primeros modelos (Fase 6 del plan) sobre el dataset sintético, frente a líneas base.

Modelos:
  1. Necesidad de cota (placas): clasificación binaria muy desbalanceada → PR-AUC, precision, recall y F1.
  2. Tipo de cota, 3. Vista y 4. Importancia: clasificación multiclase → exactitud y F1 macro.
  (+) Lado de colocación: decisión de ESTILO (nivel C), incluida para medir qué aprende un modelo de un estilo fijo.

Protocolo:
  * validación cruzada AGRUPADA por pieza (GroupKFold, 5 pliegues): ninguna pieza aparece a la vez en
    entrenamiento y prueba, para no inflar las métricas con piezas casi iguales;
  * líneas base: clase mayoritaria y, en el Modelo 1, la regla «solo cotas desde el canto de origen»;
  * modelos: árbol de decisión (interpretable) y gradient boosting (XGBoost).

Advertencia (docs/DRAWING_INTENT.md): con datos SINTÉTICOS los modelos solo pueden aprender las reglas del propio
generador. Estos resultados validan el circuito de aprendizaje y la ausencia de fugas, no la calidad profesional.

Uso: python -m drawing_ai.ml.modelos <raíz_dataset> <carpeta_resultados>
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import numpy as np
import pandas as pd
from sklearn.dummy import DummyClassifier
from sklearn.metrics import accuracy_score, average_precision_score, f1_score, precision_score, recall_score
from sklearn.model_selection import GroupKFold
from sklearn.tree import DecisionTreeClassifier, export_text
from xgboost import XGBClassifier

from drawing_ai.ml.datos import tabla_intenciones, tabla_necesidad

SEMILLA = 0


def _matriz(df: pd.DataFrame, cols: list[str]) -> pd.DataFrame:
    return pd.get_dummies(df[cols], dtype=float)


def _cv(X: pd.DataFrame, y: np.ndarray, grupos: np.ndarray, hacer_modelo, binaria: bool):
    pred = np.empty_like(y); prob = np.zeros(len(y))
    for tr, te in GroupKFold(n_splits=5).split(X, y, grupos):
        m = hacer_modelo()
        m.fit(X.iloc[tr], y[tr])
        pred[te] = m.predict(X.iloc[te])
        if binaria:
            prob[te] = m.predict_proba(X.iloc[te])[:, 1]
    if binaria:
        return {"pr_auc": round(float(average_precision_score(y, prob)), 3), "precision": round(float(precision_score(y, pred, zero_division=0)), 3),
                "recall": round(float(recall_score(y, pred, zero_division=0)), 3), "f1": round(float(f1_score(y, pred, zero_division=0)), 3)}
    return {"exactitud": round(float(accuracy_score(y, pred)), 3), "f1_macro": round(float(f1_score(y, pred, average="macro", zero_division=0)), 3)}


def necesidad(tn: pd.DataFrame) -> dict:
    cols = ["eje", "a_rel", "b_rel", "span_rel", "a_tipo", "b_tipo", "n_entre", "desde_origen", "hasta_final"]
    X = _matriz(tn, cols); y = tn["y_acotada"].astype(int).to_numpy(); g = tn["pieza"].to_numpy()
    res = {
        "filas": int(len(tn)), "positivas_pct": round(100 * float(y.mean()), 1),
        "mayoritaria": _cv(X, y, g, lambda: DummyClassifier(strategy="most_frequent"), True),
        "arbol": _cv(X, y, g, lambda: DecisionTreeClassifier(max_depth=4, class_weight="balanced", random_state=SEMILLA), True),
        "xgboost": _cv(X, y, g, lambda: XGBClassifier(n_estimators=200, max_depth=4, learning_rate=0.1, eval_metric="logloss",
                                                      scale_pos_weight=float((1 - y.mean()) / max(y.mean(), 1e-9)), random_state=SEMILLA), True),
    }
    # Regla de referencia: «se acota toda medida desde el canto de origen» (estilo en paralelo desde una referencia).
    regla = tn["desde_origen"].astype(int).to_numpy()
    res["regla_desde_origen"] = {"precision": round(float(precision_score(y, regla, zero_division=0)), 3),
                                 "recall": round(float(recall_score(y, regla, zero_division=0)), 3), "f1": round(float(f1_score(y, regla, zero_division=0)), 3)}
    arbol = DecisionTreeClassifier(max_depth=3, class_weight="balanced", random_state=SEMILLA).fit(X, y)
    res["arbol_explicado"] = export_text(arbol, feature_names=list(X.columns))
    return res


def multiclase(ti: pd.DataFrame, etiqueta: str, cols: list[str]) -> dict:
    df = ti[ti[etiqueta].notna()].copy()
    X = _matriz(df, cols); g = df["pieza"].to_numpy()
    clases = sorted(df[etiqueta].unique()); idx = {c: i for i, c in enumerate(clases)}
    y = df[etiqueta].map(idx).to_numpy()
    res = {"filas": int(len(df)), "clases": clases,
           "mayoritaria": _cv(X, y, g, lambda: DummyClassifier(strategy="most_frequent"), False),
           "arbol": _cv(X, y, g, lambda: DecisionTreeClassifier(max_depth=6, random_state=SEMILLA), False)}
    if len(clases) > 1:
        res["xgboost"] = _cv(X, y, g, lambda: XGBClassifier(n_estimators=200, max_depth=4, learning_rate=0.1, random_state=SEMILLA), False)
    return res


def main():
    raiz = Path(sys.argv[1] if len(sys.argv) > 1 else "dataset/synthetic")
    out = Path(sys.argv[2] if len(sys.argv) > 2 else "experiments/ml_v0"); out.mkdir(parents=True, exist_ok=True)
    ti, tn = tabla_intenciones(raiz), tabla_necesidad(raiz)
    rasgos = ["familia", "clase", "valor_rel", "valor_mm", "tam_pieza_mm", "escala", "n_intenciones", "en_serie", "n_vistas_candidatas"]
    resultados = {
        "modelo1_necesidad": necesidad(tn),
        "modelo2_tipo": multiclase(ti, "y_tipo", rasgos),
        "modelo3_vista": multiclase(ti, "y_vista", rasgos),
        "modelo4_importancia": multiclase(ti, "y_importancia", rasgos),
        "estilo_lado": multiclase(ti, "y_lado", rasgos),
    }
    (out / "resultados.json").write_text(json.dumps(resultados, ensure_ascii=False, indent=2), encoding="utf-8")
    L = ["# Primeros modelos (Fase 6) sobre el dataset sintético", "",
         f"Dataset: `{raiz}` · {ti['pieza'].nunique()} piezas · {len(ti)} intenciones · {len(tn)} medidas candidatas (Modelo 1).",
         "Validación cruzada agrupada por pieza (5 pliegues). **Con datos sintéticos solo se aprenden las reglas del generador.**", "",
         "## Modelo 1 — Necesidad de cota (placas)", "",
         f"{resultados['modelo1_necesidad']['positivas_pct']} % de positivas. Las candidatas son solo distancias entre posiciones notables; con todas las aristas del modelo el desbalance sería mucho mayor (5–9 cotas por vista frente a cientos de aristas, según el proyecto previo).", "",
         "| Modelo | PR-AUC | Precision | Recall | F1 |", "|---|---|---|---|---|"]
    m1 = resultados["modelo1_necesidad"]
    for k in ("mayoritaria", "arbol", "xgboost"):
        r = m1[k]; L.append(f"| {k} | {r['pr_auc']} | {r['precision']} | {r['recall']} | {r['f1']} |")
    r = m1["regla_desde_origen"]; L.append(f"| regla «desde el canto de origen» | — | {r['precision']} | {r['recall']} | {r['f1']} |")
    L += ["", "Árbol de profundidad 3 entrenado con todo (para leer qué ha aprendido):", "", "```", m1["arbol_explicado"].rstrip(), "```", "",
          "## Modelos 2–4 y estilo de colocación", "", "| Decisión | Clases | Mayoritaria (exactitud) | Árbol (exactitud / F1 macro) | XGBoost (exactitud / F1 macro) |", "|---|---|---|---|---|"]
    for nombre, k in (("Tipo de cota", "modelo2_tipo"), ("Vista", "modelo3_vista"), ("Importancia", "modelo4_importancia"), ("Lado (estilo)", "estilo_lado")):
        r = resultados[k]; xg = r.get("xgboost", {"exactitud": "—", "f1_macro": "—"})
        L.append(f"| {nombre} | {len(r['clases'])} | {r['mayoritaria']['exactitud']} | {r['arbol']['exactitud']} / {r['arbol']['f1_macro']} | {xg['exactitud']} / {xg['f1_macro']} |")
    (out / "resultados.md").write_text("\n".join(L) + "\n", encoding="utf-8")
    print("\n".join(L))


if __name__ == "__main__":
    main()
