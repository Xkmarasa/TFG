# A/B E-068: colocación propia frente a v1.0 (optimizador reutilizado)

- **A:** dataset v1.0 (`dataset/synthetic`, con el optimizador de 3DDescomposer) y placas generales de E-061, vueltos a medir con el lector corregido (`--reqa` sobre una copia en `output/ab_v10_qa_e068`).
- **B:** los mismos planos regenerados con `--sin-optimizador` (`output/ab_propio`): Colocador, reparación y resolución de cruces del Medidor, y esquina teórica en las placas con radio.
- Mismas semillas y mismo QA (`DrawingQualityAnalyzer` con el lector de auxiliares corregido y las reglas propias).

| Familia | Planos | QA v1.0 (optimizador reutilizado) | QA propio | Mejor / igual / peor | Planos con cruces | Textos sobre líneas |
|---|---|---|---|---|---|---|
| Bridas | 50 | 97,6 | 98,9 | 20 / 30 / 0 | 20 → 10 | 15 → 5 |
| Casquillos | 20 | 99,5 | 99,9 | 1 / 19 / 0 | 0 → 1 | 2 → 0 |
| Ejes | 50 | 92,8 | 98,8 | 39 / 11 / 0 | 36 → 3 | 53 → 9 |
| Escuadras | 40 | 98,9 | 98,9 | 0 / 40 / 0 | 4 → 4 | 0 → 0 |
| Placas | 80 | 98,1 | 99,7 | 29 / 51 / 0 | 30 → 3 | 5 → 3 |
| Placas generales | 40 | 97,7 | 99,4 | 20 / 20 / 0 | 22 → 4 | 1 → 1 |
| **Total** | **280** | **97,2** | **99,3** | **109 / 171 / 0** | **112 → 25** | **76 → 18** |

Planos que empeoran: ninguno.

Todos los planos de B quedan en estado «ok», con todas sus cotas comprobadas en el modelo.
**Planos con al menos una incidencia de cada categoría** (v1.0 vuelto a medir → colocación propia):

| Categoría | bridas | casquillos | ejes | escuadras | placas | placas_generales |
|---|---|---|---|---|---|---|
| texto-sobre-linea | 13 → 3 | 1 → 0 | 22 → 6 | 0 → 0 | 5 → 3 | 1 → 1 |
| solape | 0 → 2 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| invade-vista | 0 → 0 | 0 → 0 | 0 → 1 | 0 → 0 | 0 → 0 | 0 → 0 |
| cruce-linea | 20 → 10 | 0 → 1 | 36 → 3 | 4 → 4 | 30 → 3 | 22 → 4 |
| fuera-de-hoja | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| cobertura | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| redundancia | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| duplicados | 0 → 0 | 0 → 0 | 0 → 0 | 10 → 10 | 0 → 0 | 0 → 0 |
| consistencia-geometrica | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| pro-jerarquia-invertida | 1 → 11 | 0 → 1 | 0 → 0 | 35 → 35 | 57 → 61 | 18 → 19 |
| pro-agrupacion-familias | 23 → 22 | 8 → 6 | 37 → 38 | 36 → 36 | 32 → 32 | 3 → 7 |
| pro-estilo-lineas | 20 → 15 | 7 → 6 | 34 → 38 | 4 → 4 | 38 → 29 | 23 → 22 |

**Planos donde colocación propia empeora más** (para revisar):

- ninguno
