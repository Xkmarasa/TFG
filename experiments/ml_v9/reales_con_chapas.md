# Reconocimiento de elementos en piezas reales con chapas en el entrenamiento (V9, E-064)

Generado por `scripts/ml/reconocimiento_reales.py`. 202 caras de 23 piezas reales (Precious Plastic y Leister; uso de investigación en el TFG) que su lector con reglas reconoce por completo. Las etiquetas son las de esa lectura (validadas: coinciden con las del generador en 3.503 de 3.503 caras sintéticas).

Familias: brida 2, casquillo 9, eje 2, placa 10. Clases: base 170, taladro 19, chaflan 13.

| Entrenamiento | Exactitud | F1 macro (clases presentes) | ECE | Confianza media |
|---|---|---|---|---|
| Solo genéricas | 0.936 | 0.95 | 0.043 | 0.93 |
| Genéricas + cinco familias | 0.955 | 0.98 | 0.025 | 0.95 |

Revisión de las caras dudosas (solo genéricas, confianza calibrada):

| Umbral | Caras a revisar | Exactitud del resto | Errores que van a revisión |
|---|---|---|---|
| 0.5 | 2 % | 0.939 | 8 % |
| 0.6 | 8 % | 0.973 | 62 % |
| 0.7 | 11 % | 0.994 | 92 % |
| 0.8 | 14 % | 1.000 | 100 % |
| 0.9 | 18 % | 1.000 | 100 % |

Revisión de las caras dudosas (genéricas + cinco familias, confianza calibrada):

| Umbral | Caras a revisar | Exactitud del resto | Errores que van a revisión |
|---|---|---|---|
| 0.5 | 0 % | 0.960 | 11 % |
| 0.6 | 4 % | 0.974 | 44 % |
| 0.7 | 7 % | 0.995 | 89 % |
| 0.8 | 10 % | 1.000 | 100 % |
| 0.9 | 14 % | 1.000 | 100 % |

Por clase (solo genéricas, F1):

| Clase | Precisión | Exhaustividad | F1 | Caras |
|---|---|---|---|---|
| base | 1.00 | 0.92 | 0.96 | 170 |
| chaflan | 1.00 | 1.00 | 1.00 | 13 |
| taladro | 0.79 | 1.00 | 0.88 | 19 |
| ranura | 0.00 | 0.00 | 0.00 | 0 |
