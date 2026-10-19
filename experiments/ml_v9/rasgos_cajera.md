# Rasgos nuevos de cara para la cajera de las placas (V9, E-106 y E-107)

Generado por `scripts/ml/rasgos_cajera.py`. Rasgos: «entre_opuestas» (pasante o ciego) y «barrido_deg» (barrido de las aristas en arco). Entrenamiento: 8625 caras de piezas genéricas y 3394 de chapas. Piezas reales: 255 caras de 26 piezas con las etiquetas de su lectura (uso de investigación). Familias sintéticas: cada una fuera del entrenamiento.

| Entrenamiento | Exactitud reales | F1 reales | ECE reales | Revisadas (0,8) | Errores a revisión (0,8) | Cajera en placas | bridas | casquillos | ejes | escuadras | placas | Media familias |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| genéricas; rasgos nuevos: ninguno | 0.780 | 0.93 | 0.093 | 40 % | 100 % | 0.89 | 0.94 | 0.93 | 0.78 | 0.69 | 0.97 | 0.86 |
| genéricas; rasgos nuevos: pasante o ciego | 0.800 | 0.94 | 0.060 | 39 % | 96 % | 0.82 | 0.94 | 0.87 | 0.77 | 0.69 | 0.95 | 0.84 |
| genéricas; rasgos nuevos: barrido | 0.796 | 0.94 | 0.092 | 37 % | 88 % | 0.88 | 0.94 | 0.91 | 0.76 | 0.93 | 0.97 | 0.90 |
| genéricas; rasgos nuevos: los dos | 0.780 | 0.93 | 0.080 | 34 % | 84 % | 0.86 | 0.94 | 0.93 | 0.75 | 0.82 | 0.96 | 0.88 |
| genéricas + chapas; rasgos nuevos: ninguno | 0.949 | 0.97 | 0.030 | 12 % | 100 % | 0.54 | 0.94 | 0.83 | 0.76 | 0.69 | 0.88 | 0.82 |
| genéricas + chapas; rasgos nuevos: pasante o ciego | 0.945 | 0.97 | 0.041 | 12 % | 100 % | 0.52 | 0.94 | 0.82 | 0.76 | 0.69 | 0.88 | 0.82 |
| genéricas + chapas; rasgos nuevos: barrido | 0.933 | 0.97 | 0.052 | 12 % | 100 % | 0.76 | 0.94 | 0.80 | 0.75 | 0.90 | 0.92 | 0.86 |
| genéricas + chapas; rasgos nuevos: los dos | 0.937 | 0.97 | 0.043 | 13 % | 100 % | 0.87 | 0.94 | 0.79 | 0.75 | 0.91 | 0.96 | 0.87 |

**Lectura.**
- **«entre_opuestas» solo (E-106).** No cambia nada con las chapas (cajera 0,52 frente a 0,54). En las piezas genéricas los chaveteros también son ciegos, como las cajeras (501 caras ciegas y 230 «entre opuestas»), así que no los separa.
- **Las caras de cajera confundidas** son sobre todo cilindros (52 de 68): los radios de las esquinas, parecidos a los extremos redondos de un chavetero o de un coliso. El barrido de sus aristas los separa: 90° frente a 180°.
- **Con los dos rasgos y las chapas,** las familias pasan de 0,82 a 0,87: la cajera, de 0,54 a 0,87; las escuadras, de 0,69 a 0,91, porque su radio interior se reconoce ya; las placas, de 0,88 a 0,96. Las reales bajan de 0,949 a 0,937, unas 3 de 255 caras. Se adoptan los dos rasgos (E-107).
- **Los casquillos siguen peor** con las chapas (0,79 frente a 0,93 sin ellas), por los taladros de las chapas finas.
