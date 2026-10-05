# Pruebas y resultados

## Estrategia de verificación

| Nivel | Qué comprueba | Herramienta |
|---|---|---|
| Autovalidación | Cada cota mide en el modelo lo que el generador esperaba | Registro de cada cota (valor esperado frente a valor medido) |
| Pruebas unitarias | Capa de intención, plan de vistas, asignación, colocación y norma configurable | `SyntheticGen.Tests` (17 casos) |
| No regresión | Las intenciones reproducen las cotas de la versión anterior | Prueba de equivalencia con las 240 piezas |
| Completitud 3D→plano | Cada intención derivada del modelo tiene su cota | `completitud.py`, que es independiente del generador |
| Calidad del plano | Solapes, invasión de vistas, cruces, fuera de hoja, redundancia, cobertura, reglas profesionales | Analizador de calidad reutilizado y extractor de métricas |
| Comparación entre versiones | Efecto de un cambio con las mismas piezas | A/B con las mismas semillas (`comparar_ab.py`) |

## Dataset sintético

| Familia | Piezas | Cotas registradas | Autovalidadas |
|---|---|---|---|
| Ejes | 50 | 884 | 884 |
| Bridas y discos | 50 | 444 | 444 |
| Casquillos | 20 | 164 | 164 |
| Placas | 80 | 1.044 | 1.044 |
| Escuadras | 40 | 609 | 609 |
| **Total** | **240** | **3.145** | **3.145** |

**Completitud.** Se derivaron de los parámetros de cada pieza 2.909 intenciones (tamaño y posición de cada característica, dimensiones generales, ajustes, roscas y rugosidades). **Ninguna quedó sin cubrir.**

La primera ejecución de la comprobación sí encontró un fallo real que los controles de legibilidad no veían: en 11 placas, el agujero central coincidía en X con una columna de taladros y el generador fusionaba ambas cotas, así que el agujero quedaba situado solo por alineación implícita. Se corrigió acotándolo explícitamente y añadiendo una línea de centros común.

## Evolución de la legibilidad (versiones 0.7 a 0.9)

Medido con el extractor de métricas del proyecto previo sobre los 240 planos:

| Métrica | v0.7 | v0.8 | v0.9 |
|---|---|---|---|
| Planos con solape de texto | 19 | 0 | 0 |
| Planos con cruces de líneas de cota | 0 | 0 | 0 |
| Planos con separación mínima entre textos < 2 mm | 7 | 1 | 2 |
| Cotas con prioridad, fuente, posición y zona registradas | 0 | todas | todas |

## Arquitectura v1.0 frente a v0.9 (A/B)

Las mismas piezas (mismas semillas) se generaron con v0.9 y con v1.0 y se midieron con el **mismo** analizador de calidad reutilizado, cuya puntuación va de 0 a 100.

**Resultado definitivo (240 planos).** Antes de comparar, los planos v0.9 se re-midieron con el QA final (modo `--reqa`), de modo que las dos versiones se puntúan con las mismas reglas, incluida la regla R-G3 del autor (ningún número sobre líneas ni otros elementos):

| Familia | Planos | Puntuación v0.9 | Puntuación v1.0 | Mejor / igual / peor |
|---|---|---|---|---|
| Placas | 80 | 92,0 | 99,3 | 52 / 27 / 1 |
| Ejes | 50 | 94,8 | 99,2 | 38 / 12 / 0 |
| Bridas y discos | 50 | 91,7 | 96,1 | 33 / 17 / 0 |
| Casquillos | 20 | 96,0 | 100,0 | 14 / 6 / 0 |
| Escuadras | 40 | 97,0 | 97,0 | 0 / 40 / 0 |
| **Total** | **240** | **93,7** | **98,3** | **137 / 102 / 1** |

| Planos con al menos un caso de… | v0.9 | v1.0 |
|---|---|---|
| Número sobre líneas de otras cotas, de centros o de notas (R-G3) | 77 | 8 |
| Texto sobre geometría de una vista | 95 | 4 |
| Cruce de líneas de cota | 130 | 67 |
| Solape de textos | 0 | 0 |
| Texto fuera del borde útil | 0 | 1 |
| Medida repetida en dos vistas | 41 | 41 |

En los 240 planos v1.0, el optimizador movió 228 de 2.353 cotas, la guardia deshizo 7 movimientos que empeoraban la posición real y la reparación recolocó 73 cotas. **16 planos conservan alguna violación dura**: en su mayoría, placas pequeñas a escala 1:2 con agujero central con ajuste, donde el texto con tolerancia no cabe limpio. La comparación por decisiones confirma que la arquitectura v1.0 no cambia qué se acota: recall y precision del 100 %, misma vista y misma representación en el 100 % de las parejas de cotas.

Los defectos que quedan son **reales y estructurales**:

- en las bridas, las cotas Ø concéntricas de la vista circular se cruzan en el centro (50 de 50 planos);
- en las escuadras, la posición Z de los taladros se acota en dos vistas (40 de 40).

[PENDIENTE: la caja orientada con que se mide el texto de los Ø subestima su longitud. En PLA-S-0001 el inicio del texto «Ø20» toca la circunferencia del agujero y el QA le da 100. Las cifras de «texto sobre geometría» de los Ø son, por tanto, optimistas hasta calibrarla.]

La Figura 1 y la Figura 2 muestran el mismo plano en las dos versiones. En v0.9, las líneas auxiliares de las columnas de taladros parten de la fila inferior y cruzan toda la placa. En v1.0, el `Colocador` elige el taladro equivalente más cercano a la serie y las líneas auxiliares son cortas.

![Placa PLA-S-0001 generada con v0.9: las líneas auxiliares de la serie superior atraviesan la placa desde la fila inferior de taladros.](img/2026-09-30_v09_PLA-S-0001.png)

![La misma placa generada con v1.0: anclas equivalentes en la fila superior, líneas auxiliares cortas, cotas en su fila y símbolo de rugosidad en un hueco libre. El inicio del texto Ø20 aún toca la circunferencia (pendiente).](img/2026-10-01_v10_PLA-S-0001_RG3.png)

## Incidencias de los validadores

La comparación A/B reveló que el analizador reutilizado produce **falsos positivos**. Se verificaron por separado antes de descartarlos:

| Aviso del analizador | Causa real | Verificación |
|---|---|---|
| Taladro «sin acotar» | Está definido por la nota «N× Ø», que es la práctica ISO para elementos repetidos | La nota cubre ese diámetro (±0,1 mm; en roscas, el Ø de la tabla de roscas) |
| Diámetro «sin acotar» en la vista circular | Se acota con una cota lineal Ø en la vista longitudinal o en el corte, práctica válida en piezas de revolución | Existe una cota Ø o M de ese valor en el plano |
| «Jerarquía invertida» en series (de 9 a 31 planos en placas) | El analizador mide la profundidad de cada cota respecto a sus anclajes, que en v1.0 están a distinta altura | Ordenadas por posición absoluta, **0 de 160 series** están invertidas |

| Texto de cota «sobre geometría» en Ø y radios | El analizador usa la caja del texto alineada con los ejes; en un texto en diagonal es mucho mayor que el texto | Con la caja orientada del texto no toca nada |

**La revisión humana encontró lo que no veía ningún control automático.** Al comparar planos a simple vista, el autor señaló un texto de cota sobre la línea auxiliar de otra cota, un caso que no comprobaba ningún validador; se convirtió en la regla dura R-G3. Más tarde, una regla de colocación que el control puntuaba con 100 resultó peor al mirar los planos (una directriz cruzaba el texto de un símbolo de rugosidad) y se retiró. **La puntuación automática no sustituye a mirar el plano.**

Además, el primer intento de usar el optimizador reutilizado **empeoró** la calidad de 90 a 82, porque su configuración estaba calibrada para el estilo de otra empresa (capítulo 5). Estas incidencias respaldan la decisión de validar en tres niveles independientes (capítulo 4).
