# Reconocimiento de elementos en piezas reales (V9, E-063)

Generado por `scripts/ml/reconocimiento_reales.py`. 202 caras de 23 piezas reales (Precious Plastic y Leister; uso de investigación en el TFG) que su lector con reglas reconoce por completo. Las etiquetas son las de esa lectura (validadas: coinciden con las del generador en 3.503 de 3.503 caras sintéticas).

Familias: brida 2, casquillo 9, eje 2, placa 10. Clases: base 170, taladro 19, chaflan 13.

| Entrenamiento | Exactitud | F1 macro (clases presentes) | ECE | Confianza media |
|---|---|---|---|---|
| Solo genéricas | 0.723 | 0.90 | 0.117 | 0.79 |
| Genéricas + cinco familias | 0.752 | 0.94 | 0.107 | 0.81 |

Revisión de las caras dudosas (solo genéricas, confianza calibrada):

| Umbral | Caras a revisar | Exactitud del resto | Errores que van a revisión |
|---|---|---|---|
| 0.5 | 6 % | 0.737 | 11 % |
| 0.6 | 22 % | 0.783 | 39 % |
| 0.7 | 37 % | 0.913 | 80 % |
| 0.8 | 50 % | 1.000 | 100 % |
| 0.9 | 58 % | 1.000 | 100 % |

Revisión de las caras dudosas (genéricas + cinco familias, confianza calibrada):

| Umbral | Caras a revisar | Exactitud del resto | Errores que van a revisión |
|---|---|---|---|
| 0.5 | 5 % | 0.770 | 12 % |
| 0.6 | 19 % | 0.847 | 50 % |
| 0.7 | 36 % | 0.953 | 88 % |
| 0.8 | 45 % | 1.000 | 100 % |
| 0.9 | 50 % | 1.000 | 100 % |

Por clase (solo genéricas, F1):

| Clase | Precisión | Exhaustividad | F1 | Caras |
|---|---|---|---|---|
| base | 1.00 | 0.67 | 0.80 | 170 |
| chaflan | 1.00 | 1.00 | 1.00 | 13 |
| taladro | 0.83 | 1.00 | 0.91 | 19 |
| chavetero | 0.00 | 0.00 | 0.00 | 0 |
| ranura | 0.00 | 0.00 | 0.00 | 0 |
