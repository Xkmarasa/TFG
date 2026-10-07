# Piezas del NIST (MBD) frente a las reglas del generador

Generado por `scripts/validacion/referencias_nist.py` (E-042). Cotas de la PMI semántica de los STEP AP242 (cada medida en su unidad, convertida a mm) y elemento geométrico que mide cada una: Ø o radio de un cilindro; distancia entre planos paralelos, entre eje y plano o entre ejes. Los modelos son de dominio público.

**Piezas FTC/CTC:** 11. **Cotas semánticas:** 145: 102 de tamaño (94 Ø) y 41 de situación. **Tolerancias geométricas:** 221; **dimensionales (±):** 122. Explicadas por la geometría: 139 de las 142 comparables (98%; sin ángulos ni longitudes de arco).

| Pieza | Cotas | Tamaño / situación | Tolerancias geométricas | ± | Datums |
|---|---|---|---|---|---|
| CTC-01 | 8 | 7 / 0 | 6 | 6 | 3 |
| CTC-02 | 7 | 7 / 0 | 22 | 7 | 10 |
| CTC-03 | 9 | 8 / 1 | 13 | 8 | 6 |
| CTC-04 | 10 | 6 / 3 | 7 | 7 | 8 |
| CTC-05 | 6 | 1 / 5 | 10 | 2 | 4 |
| FTC-06 | 24 | 14 / 10 | 28 | 19 | 10 |
| FTC-07 | 17 | 12 / 5 | 27 | 16 | 5 |
| FTC-08 | 10 | 9 / 1 | 33 | 9 | 11 |
| FTC-09 | 22 | 14 / 8 | 31 | 21 | 8 |
| FTC-10 | 26 | 19 / 7 | 40 | 23 | 11 |
| FTC-11 | 6 | 5 / 1 | 4 | 4 | 2 |

## Qué mide cada cota (FTC y CTC)

| Elemento medido | Cotas |
|---|---|
| Ø de un cilindro (R-P3, R-B4, R-E2, R-C2) | 90 |
| situación entre elementos (R-P2, R-E3, R-B5) | 39 |
| radio de un cilindro o redondeo (R-P6, R-E5) | 6 |
| Ø nominal de rosca; el modelo tiene el Ø de núcleo (rosca no modelada) | 3 |
| ángulo (fuera de la comparación) | 2 |
| no reconocida en la geometría | 2 |
| tamaño entre caras paralelas: espesor, ancho, longitud (R-P7, R-P2, R-E3) | 1 |
| Ø no reconocido en la geometría | 1 |
| longitud de arco (fuera de las reglas) | 1 |

## Piezas que encajan en una familia del generador

Filtros de E-039 (revolución: grado ≥ 0,6, ≤ 25 % de caras libres y dos dimensiones de la caja ≈ su mayor Ø) y de E-040 (placa: espesor ≤ 15 % del ancho y ≤ 4 niveles de caras). Se compara con el mismo comparador que las referencias con plano, pero las cotas humanas son las de la PMI.

| Pieza | Familia | Cotas PMI | Coinciden con las reglas | Reglas distintas que coinciden / reglas | Resto |
|---|---|---|---|---|---|
| CTC-05 | eje | 6 | — | — | modelo en pulgadas: no se compara |
| FTC-09 | placa | 22 | 14 (64%) | 10 / 73 | Ø no reconocido (agujero que toca el contorno o ranura): 5; distancia entre taladros (cadena): 3 |
| FTC-11 | disco | 6 | 3 (50%) | 3 / 16 | radio de acuerdo o de contorno (no se reconoce en el 3D): 2; no explicada por la geometría: 1 |

Fuera de las familias del generador: CTC-01, CTC-02, CTC-03, CTC-04, FTC-06, FTC-07, FTC-08, FTC-10 (8 de 11).


## Tolerancias geométricas (FTC y CTC)

| Tipo | Nº |
|---|---|
| position | 94 |
| surface_profile | 70 |
| perpendicularity | 22 |
| flatness | 13 |
| parallelism | 6 |
| circular_runout | 4 |
| straightness | 2 |
| roundness | 2 |
| total_runout | 2 |
| cylindricity | 2 |
| line_profile | 1 |
| angularity | 1 |
| concentricity | 1 |
| symmetry | 1 |
