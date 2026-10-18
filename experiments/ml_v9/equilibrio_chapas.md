# Cuántas chapas en el entrenamiento del reconocimiento de elementos (V9, E-104)

Generado por `scripts/ml/equilibrio_chapas.py`. Entrenamiento: 8625 caras de piezas genéricas más una parte de las 3394 caras de 200 chapas (por piezas, semilla 20261018). Piezas reales: 202 caras de 23 piezas, con las etiquetas de su lectura con reglas (Precious Plastic y Leister, uso de investigación). Familias sintéticas: cada una sin estar en el entrenamiento.

| Entrenamiento | Exactitud reales | F1 reales | ECE reales | Revisadas (0,8) | Errores a revisión (0,8) | bridas | casquillos | ejes | escuadras | placas | Media familias |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 0 % de las chapas (0 piezas) | 0.723 | 0.90 | 0.117 | 50 % | 100 % | 0.94 | 0.93 | 0.78 | 0.69 | 0.97 | 0.86 |
| 25 % de las chapas (50 piezas) | 0.941 | 0.96 | 0.068 | 13 % | 100 % | 0.94 | 0.84 | 0.76 | 0.69 | 0.86 | 0.82 |
| 50 % de las chapas (100 piezas) | 0.936 | 0.95 | 0.057 | 12 % | 100 % | 0.94 | 0.87 | 0.74 | 0.69 | 0.88 | 0.82 |
| 75 % de las chapas (150 piezas) | 0.936 | 0.95 | 0.036 | 14 % | 100 % | 0.94 | 0.80 | 0.76 | 0.69 | 0.86 | 0.81 |
| 100 % de las chapas (200 piezas) | 0.936 | 0.95 | 0.043 | 14 % | 100 % | 0.94 | 0.83 | 0.76 | 0.69 | 0.88 | 0.82 |
| todas las chapas con peso 0.25 (sin calibrar) | 0.896 | 0.94 | 0.112 | 48 % | 100 % | 0.94 | 0.93 | 0.78 | 0.69 | 0.87 | 0.84 |
| todas las chapas con peso 0.5 (sin calibrar) | 0.896 | 0.93 | 0.112 | 27 % | 100 % | 0.94 | 0.86 | 0.75 | 0.69 | 0.87 | 0.82 |
| todas las chapas con peso 1 (sin calibrar) | 0.891 | 0.92 | 0.103 | 29 % | 96 % | 0.94 | 0.83 | 0.76 | 0.69 | 0.88 | 0.82 |
| todas las chapas, con los colisos como clase propia | 0.916 | 0.94 | 0.060 | 14 % | 100 % | 0.94 | 0.81 | 0.76 | 0.69 | 0.96 | 0.83 |

**Lectura.**
- Con el 25 % de las chapas se gana ya todo en las piezas reales, y las familias pierden lo mismo que con todas. Pesarlas menos mejora las familias (0,84 con peso 0,25), pero empeora las reales (0,90). La cantidad no resuelve el compromiso.
- **Placas.** Sin chapas, 11 caras de cajera se predicen como «chavetero»; con ellas, 65. Los colisos de las chapas son de la clase «chavetero», y sus paredes se parecen a las de una cajera. Con los colisos como clase propia, las placas vuelven a 0,96 (cajera: de 0,54 a 0,87), pero las piezas reales bajan de 0,936 a 0,916.
- **Casquillos.** El F1 de «taladro» baja de 0,93 a 0,70 por los taladros de las chapas finas, y no cambia con la etiqueta del coliso.

No se cambia nada en el entrenamiento. El siguiente paso sería un rasgo de cara que distinga un elemento pasante de uno ciego (bitácora E-104).
