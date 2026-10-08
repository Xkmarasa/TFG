# Reconocimiento de elementos con piezas genéricas y chapas (V9, E-064)

Generado por `scripts/ml/reconocimiento_genericas.py`. 12019 caras de 600 piezas genéricas (prisma, perfil en L, U o T, o cuerpo de revolución con medidas al azar, más elementos de mecanizado al azar). Clases: base 5718, taladro 1410, chaflan 1255, redondeo 1182, chavetero 1103, cajera 884, ranura 467.

Validación cruzada por piezas dentro de las genéricas: F1 macro 0.82 (heurística 0.33, clase mayoritaria 0.09).

En la familia de prueba, que nunca está en el entrenamiento: F1 macro sobre las clases que la familia tiene de verdad / F1 macro contando también las clases ajenas predichas (exactitud).

| Familia de prueba | Heurística | Cuatro familias | Solo genéricas | Genéricas + cuatro familias |
|---|---|---|---|---|
| bridas | 0.94 / 0.94 (0.93) | 0.89 / 0.89 (0.85) | 0.94 / 0.70 (0.92) | 0.94 / 0.70 (0.92) |
| casquillos | 1.00 / 1.00 (1.00) | 1.00 / 1.00 (1.00) | 0.83 / 0.62 (0.79) | 0.89 / 0.67 (0.84) |
| ejes | 0.57 / 0.48 (0.77) | 0.36 / 0.26 (0.48) | 0.76 / 0.54 (0.71) | 0.77 / 0.55 (0.76) |
| escuadras | 0.64 / 0.64 (0.93) | 0.73 / 0.73 (0.95) | 0.69 / 0.52 (0.95) | 0.69 / 0.52 (0.95) |
| placas | 0.41 / 0.41 (0.75) | 0.58 / 0.47 (0.82) | 0.88 / 0.59 (0.94) | 0.86 / 0.57 (0.91) |

Por clase, genéricas + cuatro familias (F1):

| Familia de prueba | base | chaflan | redondeo | taladro | chavetero | ranura | cajera |
|---|---|---|---|---|---|---|---|
| bridas | 0.89 | 1.00 | — | 0.93 | — | 0.00 | — |
| casquillos | 0.85 | 1.00 | — | 0.82 | — | 0.00 | — |
| ejes | 0.79 | 1.00 | 1.00 | 0.00 | 0.89 | 0.20 | 0.00 |
| escuadras | 1.00 | — | 0.07 | 1.00 | 0.00 | — | — |
| placas | 0.97 | — | 0.98 | 0.98 | 0.00 | 0.00 | 0.51 |

Por clase, solo genéricas (F1):

| Familia de prueba | base | chaflan | redondeo | taladro | chavetero | ranura | cajera |
|---|---|---|---|---|---|---|---|
| bridas | 0.89 | 1.00 | — | 0.94 | — | 0.00 | — |
| casquillos | 0.79 | 1.00 | — | 0.70 | — | 0.00 | — |
| ejes | 0.72 | 1.00 | 1.00 | 0.00 | 0.86 | 0.20 | 0.00 |
| escuadras | 1.00 | — | 0.07 | 1.00 | 0.00 | — | — |
| placas | 0.99 | — | 0.98 | 1.00 | 0.00 | 0.00 | 0.54 |
