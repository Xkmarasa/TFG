# Confianza del reconocimiento de elementos (V11, E-058)

Generado por `scripts/ml/confianza_caras.py`. Modelo entrenado solo con las piezas genéricas (E-055) y probado con cada familia, que no ha visto. «Crudo»: probabilidad del bosque aleatorio; «calibrado»: regresión isotónica con validación cruzada agrupada por piezas de las genéricas. ECE: error de calibración esperado (10 tramos; 0 es perfecto).

| Familia de prueba | Exactitud | Confianza media (cruda / calibrada) | ECE crudo | ECE calibrado |
|---|---|---|---|---|
| bridas | 0.93 | 0.92 / 0.95 | 0.081 | 0.032 |
| casquillos | 0.84 | 0.79 / 0.87 | 0.065 | 0.070 |
| ejes | 0.73 | 0.73 / 0.81 | 0.099 | 0.068 |
| escuadras | 0.95 | 0.92 / 0.97 | 0.068 | 0.031 |
| placas | 0.98 | 0.85 / 0.91 | 0.123 | 0.065 |
| todas | 0.90 | 0.84 / 0.90 | 0.054 | 0.032 |

Revisión de las caras con confianza por debajo del umbral, todas las familias (crudo):

| Umbral | Caras a revisar | Exactitud del resto | Errores que van a revisión |
|---|---|---|---|
| 0.5 | 10 % | 0.936 | 45 % |
| 0.6 | 18 % | 0.972 | 78 % |
| 0.7 | 24 % | 0.995 | 97 % |
| 0.8 | 30 % | 0.999 | 100 % |
| 0.9 | 39 % | 1.000 | 100 % |

Revisión de las caras con confianza por debajo del umbral, todas las familias (calibrado):

| Umbral | Caras a revisar | Exactitud del resto | Errores que van a revisión |
|---|---|---|---|
| 0.5 | 3 % | 0.944 | 20 % |
| 0.6 | 10 % | 0.976 | 68 % |
| 0.7 | 16 % | 0.988 | 85 % |
| 0.8 | 21 % | 0.995 | 95 % |
| 0.9 | 26 % | 0.998 | 98 % |
