# Comparación A/B: v1.0 frente a perfil por defecto

Mismas semillas; QA de 3DDescomposer (`DrawingQualityAnalyzer`). 240 planos comunes.

| Familia | Planos | Puntuación media v1.0 | Puntuación media perfil por defecto | perfil por defecto mejor | igual | perfil por defecto peor |
|---|---|---|---|---|---|---|
| bridas | 50 | 99.9 | 99.9 | 0 | 50 | 0 |
| casquillos | 20 | 100.0 | 100.0 | 0 | 20 | 0 |
| ejes | 50 | 99.3 | 99.3 | 0 | 50 | 0 |
| escuadras | 40 | 99.2 | 99.2 | 0 | 40 | 0 |
| placas | 80 | 99.5 | 99.5 | 0 | 80 | 0 |

**Planos con al menos una incidencia de cada categoría** (v1.0 → perfil por defecto):

| Categoría | bridas | casquillos | ejes | escuadras | placas |
|---|---|---|---|---|---|
| texto-sobre-linea | 1 → 1 | 0 → 0 | 1 → 1 | 0 → 0 | 3 → 3 |
| solape | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| invade-vista | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| cruce-linea | 0 → 0 | 0 → 0 | 16 → 16 | 1 → 1 | 11 → 11 |
| fuera-de-hoja | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| cobertura | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| redundancia | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| duplicados | 0 → 0 | 0 → 0 | 0 → 0 | 10 → 10 | 0 → 0 |
| consistencia-geometrica | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| pro-jerarquia-invertida | 0 → 0 | 0 → 0 | 1 → 1 | 0 → 0 | 30 → 30 |
| pro-agrupacion-familias | 14 → 14 | 7 → 7 | 36 → 36 | 36 → 36 | 29 → 29 |
| pro-estilo-lineas | 28 → 28 | 10 → 10 | 50 → 50 | 12 → 12 | 80 → 80 |

**Planos donde perfil por defecto empeora más** (para revisar):

- ninguno
