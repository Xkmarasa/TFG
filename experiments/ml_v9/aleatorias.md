# Reconocimiento de elementos con piezas aleatorias (V9, E-054)

Generado por `scripts/ml/reconocimiento_aleatorias.py`. 5820 caras de 300 piezas aleatorias (modelo de una familia más 1–3 elementos de otras). Clases: base 2041, taladro 1533, chaflan 1047, chavetero 458, redondeo 355, ranura 253, cajera 133.

En la familia de prueba: F1 macro sobre las clases que la familia tiene de verdad / F1 macro contando también las clases ajenas predichas. Ni la familia ni las piezas aleatorias construidas sobre su modelo están en el entrenamiento (salvo en la última columna, que muestra el efecto de esa fuga).

| Familia de prueba | Heurística | Cuatro familias | Solo aleatorias de otras bases | Cuatro familias + aleatorias de otras bases | Con aleatorias de la misma base (fuga) |
|---|---|---|---|---|---|
| bridas | 0.94 / 0.94 | 0.89 / 0.89 | 0.92 / 0.69 | 0.92 / 0.69 | 0.96 / 0.96 |
| casquillos | 1.00 / 1.00 | 1.00 / 1.00 | 0.99 / 0.75 | 0.98 / 0.73 | 1.00 / 0.75 |
| ejes | 0.57 / 0.48 | 0.36 / 0.26 | 0.48 / 0.40 | 0.48 / 0.35 | 1.00 / 1.00 |
| escuadras | 0.64 / 0.64 | 0.73 / 0.73 | 0.64 / 0.39 | 0.64 / 0.48 | 1.00 / 1.00 |
| placas | 0.41 / 0.41 | 0.58 / 0.47 | 0.47 / 0.27 | 0.52 / 0.35 | 0.99 / 0.99 |

Por clase, cuatro familias + aleatorias de otras bases (F1):

| Familia de prueba | base | chaflan | redondeo | taladro | chavetero | ranura | cajera |
|---|---|---|---|---|---|---|---|
| bridas | 0.88 | 1.00 | — | 0.86 | — | 0.00 | — |
| casquillos | 0.94 | 1.00 | — | 1.00 | — | 0.00 | — |
| ejes | 0.65 | 1.00 | 0.00 | 0.00 | 0.74 | 0.04 | 0.00 |
| escuadras | 0.98 | 0.00 | 0.00 | 0.95 | — | — | — |
| placas | 0.95 | 0.00 | 0.18 | 0.96 | 0.00 | — | 0.00 |

## Piezas reales (modelo con familias y aleatorias)

| Pieza | Caras | Predicciones | Confianza media | Caras dudosas |
|---|---|---|---|---|
| EXTPRO-V1 1100.01-A Nozzle | 29 | base 9, ranura 8, chavetero 8, redondeo 2, taladro 1, cajera 1 | 0.64 | 11 |
| EXTPRO-V1 1100.03-A Screw tip | 14 | base 7, chaflan 2, ranura 2, redondeo 2, chavetero 1 | 0.64 | 7 |
| EXTPRO-V1 1120.02-A Coupling shaft | 19 | base 8, chaflan 4, chavetero 3, cajera 2, taladro 1, ranura 1 | 0.80 | 4 |
| EXTPRO-V1 1121.01-A Transition Piece | 52 | taladro 21, chaflan 10, cajera 6, chavetero 6, ranura 5, base 4 | 0.66 | 21 |
| EXTPRO-V1 1130.01-A Barrel inlet | 10 | chavetero 4, base 4, chaflan 2 | 0.73 | 4 |
| EXTPRO-V1 1140.01-A Barrel | 6 | base 4, chaflan 2 | 0.89 | 0 |
| EXTPRO-V1 1200.03-A Insulation | 10 | chavetero 5, base 4, ranura 1 | 0.56 | 4 |
| SHRPRO-V1 1110.13-A Tube box | 4 | base 2, ranura 2 | 0.78 | 0 |
| SHRPRO-V1 1110.14-A M12 Threaded rod box 1 | 5 | base 3, chaflan 2 | 0.90 | 0 |
| SHRPRO-V1 1110.15-A M12 Threaded rod box 2 | 5 | base 3, chaflan 2 | 0.94 | 0 |
| SHRPRO-V1 1120.13-A Shaft 1 | 37 | base 16, chavetero 10, redondeo 4, cajera 3, chaflan 2, ranura 2 | 0.67 | 17 |
| SHRPRO-V1 1130.02-A Shaft 2 | 42 | base 16, chavetero 13, cajera 5, redondeo 4, chaflan 2, ranura 2 | 0.65 | 21 |
