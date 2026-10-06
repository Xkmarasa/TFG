# Primeros modelos (Fase 6) sobre el dataset sintético

Dataset: `dataset\synthetic` · 240 piezas · 3145 intenciones · 1822 medidas candidatas (Modelo 1).
Validación cruzada agrupada por pieza (5 pliegues). **Con datos sintéticos solo se aprenden las reglas del generador.**

## Modelo 1 — Necesidad de cota (placas)

35.3 % de positivas. Las candidatas son solo distancias entre posiciones notables; con todas las aristas del modelo el desbalance sería mucho mayor (5–9 cotas por vista frente a cientos de aristas, según el proyecto previo).

| Modelo | PR-AUC | Precision | Recall | F1 |
|---|---|---|---|---|
| mayoritaria | 0.353 | 0.0 | 0.0 | 0.0 |
| arbol | 1.0 | 1.0 | 1.0 | 1.0 |
| xgboost | 0.984 | 0.985 | 1.0 | 0.992 |
| regla «desde el canto de origen» | — | 0.958 | 1.0 | 0.979 |

Árbol de profundidad 3 entrenado con todo (para leer qué ha aprendido):

```
|--- a_tipo_canto <= 0.50
|   |--- b_tipo_taladro <= 0.50
|   |   |--- class: 0
|   |--- b_tipo_taladro >  0.50
|   |   |--- class: 0
|--- a_tipo_canto >  0.50
|   |--- b_tipo_cajera <= 0.50
|   |   |--- class: 1
|   |--- b_tipo_cajera >  0.50
|   |   |--- b_rel <= 0.50
|   |   |   |--- class: 1
|   |   |--- b_rel >  0.50
|   |   |   |--- class: 0
```

## Modelos 2–4 y estilo de colocación

| Decisión | Clases | Mayoritaria (exactitud) | Árbol (exactitud / F1 macro) | XGBoost (exactitud / F1 macro) |
|---|---|---|---|---|
| Tipo de cota | 6 | 0.646 | 0.978 / 0.949 | 0.995 / 0.981 |
| Vista | 8 | 0.346 | 0.941 / 0.879 | 0.945 / 0.914 |
| Importancia | 3 | 0.47 | 0.987 / 0.991 | 0.996 / 0.997 |
| Lado (estilo) | 7 | 0.668 | 0.89 / 0.686 | 0.897 / 0.709 |
