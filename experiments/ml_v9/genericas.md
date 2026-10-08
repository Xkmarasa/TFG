# Reconocimiento de elementos con piezas genéricas (V9, E-055)

Generado por `scripts/ml/reconocimiento_genericas.py`. 8625 caras de 400 piezas genéricas (prisma, perfil en L, U o T, o cuerpo de revolución con medidas al azar, más elementos de mecanizado al azar). Clases: base 3385, chaflan 1255, redondeo 963, taladro 940, cajera 884, chavetero 731, ranura 467.

Validación cruzada por piezas dentro de las genéricas: F1 macro 0.80 (heurística 0.33, clase mayoritaria 0.08).

En la familia de prueba, que nunca está en el entrenamiento: F1 macro sobre las clases que la familia tiene de verdad / F1 macro contando también las clases ajenas predichas (exactitud).

| Familia de prueba | Heurística | Cuatro familias | Solo genéricas | Genéricas + cuatro familias | Genéricas + cuatro familias + aleatorias de otras bases |
|---|---|---|---|---|---|
| bridas | 0.94 / 0.94 (0.93) | 0.89 / 0.89 (0.85) | 0.94 / 0.71 (0.93) | 0.94 / 0.70 (0.91) | 0.94 / 0.70 (0.91) |
| casquillos | 1.00 / 1.00 (1.00) | 1.00 / 1.00 (1.00) | 0.93 / 0.70 (0.84) | 0.94 / 0.71 (0.89) | 0.95 / 0.71 (0.91) |
| ejes | 0.57 / 0.48 (0.77) | 0.36 / 0.26 (0.48) | 0.78 / 0.56 (0.73) | 0.75 / 0.54 (0.72) | 0.78 / 0.56 (0.80) |
| escuadras | 0.64 / 0.64 (0.93) | 0.73 / 0.73 (0.95) | 0.69 / 0.52 (0.95) | 0.69 / 0.52 (0.95) | 0.71 / 0.53 (0.95) |
| placas | 0.41 / 0.41 (0.75) | 0.58 / 0.47 (0.82) | 0.97 / 0.65 (0.98) | 0.96 / 0.64 (0.95) | 0.96 / 0.64 (0.96) |

Por clase, genéricas + cuatro familias + aleatorias (F1):

| Familia de prueba | base | chaflan | redondeo | taladro | chavetero | ranura | cajera |
|---|---|---|---|---|---|---|---|
| bridas | 0.89 | 1.00 | — | 0.93 | — | 0.00 | — |
| casquillos | 0.92 | 1.00 | — | 0.93 | — | 0.00 | — |
| ejes | 0.82 | 1.00 | 1.00 | 0.00 | 0.94 | 0.14 | 0.00 |
| escuadras | 1.00 | — | 0.13 | 0.99 | 0.00 | — | — |
| placas | 0.96 | — | 1.00 | 0.97 | 0.00 | 0.00 | 0.91 |

Por clase, solo genéricas (F1):

| Familia de prueba | base | chaflan | redondeo | taladro | chavetero | ranura | cajera |
|---|---|---|---|---|---|---|---|
| bridas | 0.89 | 1.00 | — | 0.94 | — | 0.00 | — |
| casquillos | 0.85 | 1.00 | — | 0.93 | — | 0.00 | — |
| ejes | 0.75 | 1.00 | 1.00 | 0.00 | 0.85 | 0.28 | 0.00 |
| escuadras | 1.00 | — | 0.07 | 0.99 | 0.00 | — | — |
| placas | 0.99 | — | 1.00 | 1.00 | 0.00 | 0.00 | 0.89 |

## Piezas reales (modelo con familias, genéricas y aleatorias)

| Pieza | Caras | Predicciones | Confianza media | Caras dudosas |
|---|---|---|---|---|
| EXTPRO-V1 1100.01-A Nozzle | 29 | ranura 13, base 7, taladro 3, cajera 3, chavetero 3 | 0.63 | 16 |
| EXTPRO-V1 1100.03-A Screw tip | 14 | base 7, chaflan 2, ranura 2, redondeo 2, taladro 1 | 0.65 | 7 |
| EXTPRO-V1 1120.02-A Coupling shaft | 19 | base 9, chaflan 4, chavetero 3, cajera 2, taladro 1 | 0.78 | 5 |
| EXTPRO-V1 1121.01-A Transition Piece | 52 | taladro 21, cajera 11, chaflan 10, base 4, chavetero 4, ranura 2 | 0.70 | 20 |
| EXTPRO-V1 1130.01-A Barrel inlet | 10 | base 4, chaflan 2, chavetero 2, cajera 2 | 0.72 | 4 |
| EXTPRO-V1 1140.01-A Barrel | 6 | base 4, chaflan 2 | 0.81 | 1 |
| EXTPRO-V1 1200.03-A Insulation | 10 | chaflan 4, base 4, chavetero 2 | 0.51 | 6 |
| SHRPRO-V1 1110.13-A Tube box | 4 | base 2, ranura 2 | 0.67 | 2 |
| SHRPRO-V1 1110.14-A M12 Threaded rod box 1 | 5 | base 3, chaflan 2 | 0.90 | 0 |
| SHRPRO-V1 1110.15-A M12 Threaded rod box 2 | 5 | base 3, chaflan 2 | 0.92 | 0 |
| SHRPRO-V1 1120.13-A Shaft 1 | 37 | base 12, chavetero 9, ranura 7, redondeo 4, cajera 3, chaflan 2 | 0.62 | 17 |
| SHRPRO-V1 1130.02-A Shaft 2 | 42 | chavetero 15, base 12, ranura 8, redondeo 4, chaflan 2, cajera 1 | 0.62 | 18 |
