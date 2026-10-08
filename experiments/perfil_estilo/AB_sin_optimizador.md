# Comparación A/B: v1.0 (con el optimizador reutilizado) frente a sin el optimizador reutilizado

Mismas semillas; QA de 3DDescomposer (`DrawingQualityAnalyzer`). 240 planos comunes.

| Familia | Planos | Puntuación media v1.0 (con el optimizador reutilizado) | Puntuación media sin el optimizador reutilizado | sin el optimizador reutilizado mejor | igual | sin el optimizador reutilizado peor |
|---|---|---|---|---|---|---|
| bridas | 50 | 99.9 | 99.9 | 0 | 50 | 0 |
| casquillos | 20 | 100.0 | 100.0 | 0 | 20 | 0 |
| ejes | 50 | 99.3 | 98.8 | 1 | 34 | 15 |
| escuadras | 40 | 99.2 | 99.2 | 0 | 40 | 0 |
| placas | 80 | 99.5 | 97.8 | 3 | 60 | 17 |

**Planos con al menos una incidencia de cada categoría** (v1.0 (con el optimizador reutilizado) → sin el optimizador reutilizado):

| Categoría | bridas | casquillos | ejes | escuadras | placas |
|---|---|---|---|---|---|
| texto-sobre-linea | 1 → 1 | 0 → 0 | 1 → 0 | 0 → 0 | 3 → 3 |
| solape | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| invade-vista | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| cruce-linea | 0 → 0 | 0 → 0 | 16 → 31 | 1 → 1 | 11 → 23 |
| fuera-de-hoja | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| cobertura | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| redundancia | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| duplicados | 0 → 0 | 0 → 0 | 0 → 0 | 10 → 10 | 0 → 0 |
| consistencia-geometrica | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| pro-jerarquia-invertida | 0 → 0 | 0 → 0 | 1 → 1 | 0 → 0 | 30 → 32 |
| pro-agrupacion-familias | 14 → 12 | 7 → 6 | 36 → 37 | 36 → 36 | 29 → 34 |
| pro-estilo-lineas | 28 → 28 | 10 → 10 | 50 → 50 | 12 → 12 | 80 → 80 |

**Planos donde sin el optimizador reutilizado empeora más** (para revisar):

- PLA-S-0072: 96 → 70
- PLA-S-0080: 96 → 70
- PLA-S-0007: 100 → 82
- PLA-S-0014: 100 → 84
- PLA-S-0018: 100 → 84
- PLA-S-0071: 100 → 84
- EJE-S-0003: 100 → 98
- EJE-S-0005: 100 → 98
