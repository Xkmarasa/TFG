# El cilindro de referencia de «coaxial», el exterior de la pieza (V9, E-108)

El rasgo «coaxial» dice si una cara comparte eje con el cilindro mayor de la pieza, que en una pieza torneada es su
superficie exterior. En una chapa no hay superficie exterior cilíndrica: el cilindro mayor era un taladro, y 187 de sus
470 caras de taladro salían como «coaxiales», igual que el agujero de un casquillo. Desde E-108 la referencia es el mayor
cilindro **convexo**; en una chapa no hay ninguno, y ninguna cara es coaxial.

Caras extraídas de nuevo con los rasgos de E-107 (output/caras_e108); misma evaluación que `rasgos_cajera.md`, el
2026-10-19. Piezas reales: 255 caras de 26 piezas (uso de investigación).

| Entrenamiento | Extracción | Exactitud reales | ECE reales | Revisadas (0,8) | Errores a revisión (0,8) | bridas | casquillos | ejes | escuadras | placas | Media familias |
|---|---|---|---|---|---|---|---|---|---|---|---|
| genéricas | E-107 | 0.780 | 0.080 | 34 % | 84 % | 0.94 | 0.93 | 0.75 | 0.82 | 0.96 | 0.88 |
| genéricas | E-108 | 0.780 | 0.099 | 34 % | 82 % | 1.00 | 0.95 | 0.73 | 0.87 | 0.97 | 0.90 |
| genéricas + chapas | E-107 | 0.937 | 0.043 | 13 % | 100 % | 0.94 | 0.79 | 0.75 | 0.91 | 0.96 | 0.87 |
| **genéricas + chapas** | **E-108** | **0.941** | **0.039** | **11 %** | **100 %** | **1.00** | **0.93** | **0.79** | **0.95** | **0.96** | **0.93** |

**Lectura.** Con las chapas ya no hay que elegir. En E-064, las chapas subían las piezas reales de 0,72 a 0,94 a costa de
las familias, que bajaban de 0,86 a 0,82. Con los rasgos de E-107 y la referencia convexa de E-108, el entrenamiento con
chapas da 0,94 en las reales y 0,93 en las familias. Los casquillos, que eran los que más perdían, quedan en 0,93.

**Decisión:** adoptado. Las caras de referencia pasan a ser las de E-108 (output/caras); las de antes de E-107 quedan en
output/caras_v1.
