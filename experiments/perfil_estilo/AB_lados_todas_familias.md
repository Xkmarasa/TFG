# El lado de las series del perfil en bridas, casquillos y escuadras (V3, E-098)

Hasta ahora, el lado preferente del perfil de estilo (`Norma.LadoHorizontales` y `LadoVerticales`) solo lo seguían las placas. En las demás familias el lado lo fijaba la composición de cada una. Así, un perfil aprendido de los planos de una empresa no cambiaba el lado en sus bridas, y el revisor, con ese mismo perfil, marcaba como desviación de estilo un plano generado por el propio producto.

**Cambio.** Dos opciones nuevas del perfil, `LadoHorizontalesEnTodas` y `LadoVerticalesEnTodas`, que por defecto valen `false` (v1.0). Con `true`, el lado preferente se aplica también a las series que pueden ir a los dos lados de su vista sin pisar otra vista ni salirse de la hoja:

| Familia | Serie | v1.0 | Con el perfil |
|---|---|---|---|
| Brida | espesores del corte (E1, E2) | arriba | arriba o debajo; debajo, la etiqueta «A-A» baja por debajo de la serie y las auxiliares salen del trozo de cara de abajo |
| Casquillo sin engrase | longitudes del corte (C1, C5) | arriba | arriba o debajo; debajo, las auxiliares salen de la pared de abajo, el símbolo del agujero pasa arriba y la etiqueta «A-A» baja |
| Escuadra | situaciones Z de la planta (Z, B1) | izquierda | izquierda o derecha; las auxiliares salen de la columna de taladros más cercana |

Se quedan en su lado:
- los Ø del corte de la brida: a su derecha están el símbolo del agujero y la nota del chaflán;
- la serie del casquillo con taladro de engrase: su situación se acota desde el eje del taladro, en la pared de arriba, y encima está la vista superior;
- las demás series de la escuadra: tienen al otro lado una vista vecina o el borde de la hoja.

«Aprender estilo» (`aprender.py`) pone las dos opciones a `true` cuando aprende el lado con confianza media o alta.

Evaluado el 2026-10-18 (Inventor 2027.1, modo producto, mismas semillas). El perfil de prueba es `cad/perfiles/prueba_lados_todas.json`: el de v1.0 con el lado preferente de §10 (horizontales debajo, verticales a la derecha) en todas las familias.

## 1. Perfil por defecto

Las 280 piezas salen iguales a la referencia de E-094 (`output/ab/e094c`): mismas posiciones de todas las cotas y la misma puntuación del control. Se comprobó con cada versión y, al final, con las 280 otra vez (`output/ab/e098e`).

## 2. Perfil con los lados de la norma

Medido con el mismo control que la referencia.

| Familia | Planos | Legibilidad v1.0 → perfil | Errores | Mejor / igual / peor | Planos con el lado cambiado |
|---|---|---|---|---|---|
| BRI | 50 | 99.6 → 99.6 | 0 → 0 | 0 / 50 / 0 | 50 (espesores debajo) |
| CAS | 20 | 99.9 → 99.9 | 0 → 0 | 0 / 20 / 0 | 13 (los 7 con engrase siguen arriba) |
| ESC | 40 | 99.7 → 100.0 | 0 → 0 | 4 / 36 / 0 | 40 (serie Z a la derecha) |
| **Total** | 110 | 99.7 → 99.8 | 0 → 0 | 4 / 106 / 0 | 103 |

Revisados a ojo BRI-S-0001, BRI-S-0002, BRI-S-0016, CAS-S-0001 y ESC-S-0003.

![BRI-S-0002 con el perfil por defecto y con el de los lados de la norma](../../docs/memoria/img/2026-10-18_e098_lados_brida.png)

**Intentos descartados.** Los cuatro primeros eran peores a ojo o según el control:
- **Brida, primera versión.** Los Ø del corte se movían también a su derecha. Allí están el símbolo del agujero y la nota del chaflán, y la reparación metía los Ø dentro del corte. Los espesores, debajo, pisaban la etiqueta «A-A». En 13 de las primeras 40 bridas el control bajaba.
- **Casquillo, primera versión.** Las auxiliares de la serie salían de la pared de arriba y cruzaban toda la pieza, y el símbolo del agujero, debajo, quedaba entre las líneas de la serie. Empeoraban 6 de 20.
- **Brida, segunda versión.** Con 9 mejor y ninguno peor según el control, la auxiliar del espesor salía del trozo de cara de arriba y cruzaba todo el corte. El control no lo ve, porque no comprueba las auxiliares sobre su propia vista; se vio en la revisión a ojo.
- **Brida, tercera versión.** Con las auxiliares desde el trozo de abajo, BRI-S-0016 empeoraba. El corte pasa por dos taladros y parte las caras, y el borde de abajo se tomaba del trozo más largo de cada cara: la serie caía dentro de la pieza. Ahora se toma el borde real. Arriba pasa lo mismo desde v1.0, y se deja así para no cambiar el perfil por defecto. Queda como pendiente.

## 3. Aprender el estilo de esos planos

Evidencias de estilo (`SyntheticGen --estilo`) y perfil aprendido (`aprender_perfil.py`) de cada familia, con los dos lotes:
- **Escuadras:** se recupera el lado usado con confianza alta (19 series): a la izquierda en v1.0 y a la derecha con el perfil, y `LadoVerticalesEnTodas` queda a `true`.
- **Bridas y casquillos:** no hay evidencias. El extractor de estilo no lee ninguna cota lineal de una vista en corte, porque el punto de anclaje que da la API (`PointOnSheet`) falla en ellas y la cota se descarta. Se corrige en E-100.

**Decisión:** adoptado. El perfil por defecto no cambia nada; con el de los lados, el lado cambia en 103 de los 110 planos y ninguno empeora.
