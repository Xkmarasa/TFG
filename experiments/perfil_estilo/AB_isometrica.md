# A/B de la vista isométrica del perfil de estilo (E-077)

**Qué se compara.** Los mismos 40 planos sintéticos (8 por familia, semillas 1–8, modo producto) generados con el perfil por defecto y con un perfil que solo añade una isométrica (`{"Isometrica": {"Esquina": "ArribaDerecha", "EscalaRelativa": 0.5}}`). Mismo control de calidad propio (`Control`).

| Familia | Planos | Cotas iguales | Control con / sin | Control igual | Con isométrica |
|---|---|---|---|---|---|
| Brida o disco | 8 | 8 | 96,8 / 96,8 | 8 | 8 |
| Casquillo | 8 | 8 | 100,0 / 100,0 | 8 | 8 |
| Eje escalonado | 8 | 8 | 98,8 / 98,8 | 8 | 8 |
| Escuadra en L | 8 | 8 | 100,0 / 100,0 | 8 | 8 |
| Placa con taladros | 8 | 8 | 100,0 / 100,0 | 8 | 8 |
| **Total** | 40 | 40 | 99,1 / 99,1 | 40 | 40 |

- **Cotas iguales:** mismo identificador, valor medido y posición del texto en los dos planos. La isométrica se añade al final y no mueve nada.
- **Control igual:** la misma puntuación en los dos planos.
- **Escala de la isométrica:** la de las vistas por 0,5 en 37 planos (1:1, 1:2 o 1:4); en 2 se aumentó hasta el mínimo legible (4 cm de lado mayor) y en 1 se redujo para que cupiera. En 4 planos la esquina pedida estaba ocupada y quedó en el hueco libre más cercano, en otro cuadrante.

**Versiones descartadas.** Con escalas solo de la serie normalizada (1:2, 1:5…), la isométrica cabía en 18 de los 40 planos: entre 1:2 y 1:5 no hay término medio, y o no cabía o quedaba por debajo del mínimo legible. Como la isométrica es una vista ilustrativa, sin cotas ni escala indicada, se pasó a reducir la escala un 15 % en cada intento. Aun así salían 18: la comprobación final con la caja real exigía que la vista quedara dentro del borde útil sin tolerancia, y una vista pegada al borde se descartaba por redondeo. Con 0,5 mm de tolerancia y un segundo intento con el tamaño real, 40 de 40.

**Revisor (V8) con el perfil de la isométrica.** Mismos errores, avisos y cotas que faltan en los 40 planos con y sin isométrica (0 diferencias). Señala como desviación de estilo la falta de isométrica en los 40 planos sin ella y la esquina distinta en los 4 en que no cupo en la pedida.

**Aprendizaje (V6).** Con `SyntheticGen --estilo` y `scripts/estilo/aprender_perfil.py`:

- de los 40 planos con isométrica: `{"Esquina": "ArribaDerecha", "EscalaRelativa": 0.5, "Sombreada": false}`, el perfil usado, con confianza alta en los cuatro parámetros (la esquina, con un acuerdo de 0,9);
- de los 40 sin ella: sin isométrica, con confianza alta.

**Isométrica sombreada a la escala de las vistas** (`{"Esquina": "AbajoDerecha", "EscalaRelativa": 1, "Sombreada": true}`): puesta en los 10 planos probados (2 por familia), reducida en 5 para que cupiera.

**Planos de pieza de Autodesk (solo investigación, en local).** De los 11 planos de pieza acotados de los Inventor Sample Files, 7 llevan isométrica (64 %), todas en la mitad derecha de la hoja y 6 de 7 sombreadas; 4 a la escala de las vistas, 2 a la mitad y 1 a 2/3. El perfil aprendido la pide con confianza media; la esquina y la escala salen con confianza baja, porque los planos no coinciden entre sí, y el sombreado con confianza alta.
