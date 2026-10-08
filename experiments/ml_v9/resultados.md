# Reconocimiento de elementos por caras (V9)

Generado por `scripts/ml/reconocimiento_caras.py`. 3503 caras de 240 piezas sintéticas; etiqueta = función de Inventor que creó la cara. Bosque aleatorio (300 árboles, clases equilibradas).

Clases: base 1593, taladro 1099, redondeo 270, chaflan 210, chavetero 160, cajera 126, ranura 45.

## Validación cruzada por piezas (5 grupos)

| Método | F1 macro | Exactitud |
|---|---|---|
| Clase mayoritaria | 0.09 | 0.46 |
| Heurística por tipo de superficie | 0.49 | 0.83 |
| Bosque aleatorio | 1.00 | 0.99 |

| Clase | Precisión | Exhaustividad | F1 | Caras |
|---|---|---|---|---|
| base | 0.99 | 0.99 | 0.99 | 1593 |
| chaflan | 1.00 | 1.00 | 1.00 | 210 |
| redondeo | 1.00 | 1.00 | 1.00 | 270 |
| taladro | 0.99 | 0.99 | 0.99 | 1099 |
| chavetero | 1.00 | 1.00 | 1.00 | 160 |
| ranura | 1.00 | 1.00 | 1.00 | 45 |
| cajera | 1.00 | 1.00 | 1.00 | 126 |

Confianza media (probabilidad de la clase elegida): 0.973 en los aciertos y 0.698 en los fallos.

## Una familia entera fuera del entrenamiento

| Familia de prueba | F1 macro modelo | F1 macro heurística | Clases que solo tiene esa familia | F1 macro del modelo en las clases vistas |
|---|---|---|---|---|
| bridas | 0.89 | 0.94 | — | 0.886 |
| casquillos | 1.00 | 1.00 | — | 1.0 |
| ejes | 0.26 | 0.48 | chavetero, ranura | 0.461 |
| escuadras | 0.73 | 0.64 | — | 0.735 |
| placas | 0.47 | 0.41 | cajera | 0.611 |

## Piezas reales (sin etiquetas)

Predicción del modelo entrenado con todas las piezas sintéticas. Caras dudosas: confianza menor que 0,6.

| Pieza | Caras | Predicciones | Confianza media | Caras dudosas |
|---|---|---|---|---|
| EXTPRO-V1 1100.01-A Nozzle | 29 | base 16, cajera 5, redondeo 4, chavetero 3, ranura 1 | 0.72 | 6 |
| EXTPRO-V1 1100.03-A Screw tip | 14 | base 7, redondeo 4, chaflan 1, ranura 1, cajera 1 | 0.61 | 10 |
| EXTPRO-V1 1120.02-A Coupling shaft | 19 | base 9, cajera 5, chaflan 4, taladro 1 | 0.76 | 6 |
| EXTPRO-V1 1121.01-A Transition Piece | 52 | chavetero 14, taladro 13, chaflan 10, cajera 8, base 7 | 0.62 | 27 |
| EXTPRO-V1 1130.01-A Barrel inlet | 10 | base 4, chavetero 3, chaflan 2, cajera 1 | 0.81 | 1 |
| EXTPRO-V1 1140.01-A Barrel | 6 | base 4, chaflan 2 | 0.83 | 0 |
| EXTPRO-V1 1200.03-A Insulation | 10 | base 6, chavetero 3, cajera 1 | 0.67 | 4 |
| SHRPRO-V1 1110.13-A Tube box | 4 | base 2, ranura 2 | 0.65 | 2 |
| SHRPRO-V1 1110.14-A M12 Threaded rod box 1 | 5 | base 3, chaflan 2 | 0.94 | 0 |
| SHRPRO-V1 1110.15-A M12 Threaded rod box 2 | 5 | base 3, chaflan 2 | 0.96 | 0 |
| SHRPRO-V1 1120.13-A Shaft 1 | 37 | base 22, redondeo 8, cajera 5, chaflan 2 | 0.74 | 12 |
| SHRPRO-V1 1130.02-A Shaft 2 | 42 | base 22, cajera 10, redondeo 8, chaflan 2 | 0.73 | 12 |
