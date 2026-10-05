# Scorecard del validador A — v1.0

Planos: `dataset\synthetic` · 240 planos. Sin nota única: cada columna es una dimensión.

| Familia | Planos | Corrección geométrica | Completitud | Completitud P0 | Planos con texto sobre línea | con solape | con invasión de vista | con cruce | fuera de hoja | con redundancia | Puntuación QA media |
|---|---|---|---|---|---|---|---|---|---|---|---|
| bridas | 50 | 100.0 % | 100.0 % | 100.0 % | 1 | 0 | 0 | 50 | 0 | 0 | 96.1 |
| casquillos | 20 | 100.0 % | 100.0 % | 100.0 % | 0 | 0 | 0 | 0 | 0 | 0 | 100.0 |
| ejes | 50 | 100.0 % | 100.0 % | 100.0 % | 3 | 0 | 0 | 12 | 0 | 0 | 99.2 |
| escuadras | 40 | 100.0 % | 100.0 % | 100.0 % | 0 | 0 | 0 | 1 | 0 | 0 | 97.0 |
| placas | 80 | 100.0 % | 100.0 % | 100.0 % | 4 | 0 | 4 | 4 | 1 | 0 | 99.3 |

La puntuación QA es la del `DrawingQualityAnalyzer` reutilizado, con el filtro de falsos positivos de cobertura por nota. Se muestra como referencia, no como nota final.
