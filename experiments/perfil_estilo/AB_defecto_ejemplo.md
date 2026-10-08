# Comparación A/B: perfil por defecto frente a perfil de ejemplo

Mismas semillas; QA de 3DDescomposer (`DrawingQualityAnalyzer`). 40 planos comunes.

| Familia | Planos | Puntuación media perfil por defecto | Puntuación media perfil de ejemplo | perfil de ejemplo mejor | igual | perfil de ejemplo peor |
|---|---|---|---|---|---|---|
| bridas | 10 | 100.0 | 100.0 | 0 | 10 | 0 |
| ejes | 10 | 99.4 | 98.9 | 0 | 9 | 1 |
| placas | 20 | 99.9 | 99.9 | 1 | 18 | 1 |

**Planos con al menos una incidencia de cada categoría** (perfil por defecto → perfil de ejemplo):

| Categoría | bridas | ejes | placas |
|---|---|---|---|
| texto-sobre-linea | 0 → 0 | 0 → 1 | 0 → 0 |
| solape | 0 → 0 | 0 → 0 | 0 → 0 |
| invade-vista | 0 → 0 | 0 → 0 | 0 → 0 |
| cruce-linea | 0 → 0 | 3 → 3 | 1 → 1 |
| fuera-de-hoja | 0 → 0 | 0 → 0 | 0 → 0 |
| cobertura | 0 → 0 | 0 → 0 | 0 → 0 |
| redundancia | 0 → 0 | 0 → 0 | 0 → 0 |
| duplicados | 0 → 0 | 0 → 0 | 0 → 0 |
| consistencia-geometrica | 0 → 0 | 0 → 0 | 0 → 0 |
| pro-jerarquia-invertida | 0 → 0 | 0 → 0 | 8 → 8 |
| pro-agrupacion-familias | 2 → 3 | 7 → 8 | 8 → 10 |
| pro-estilo-lineas | 5 → 5 | 10 → 10 | 20 → 20 |

**Planos donde perfil de ejemplo empeora más** (para revisar):

- EJE-S-0004: 100 → 95
- PLA-S-0007: 100 → 98
