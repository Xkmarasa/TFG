# La serie de espesores de la brida sobre el borde real del corte (E-101)

**Problema.** En el corte A-A de la brida, el agujero parte en dos trozos cada cara del disco, y el corte, si pasa por dos taladros, en más. Para el borde de arriba de la serie de espesores (E1, E2) se tomaba el trozo más largo de cada cara, y las auxiliares salían de él. Si ese trozo no era el de arriba, la serie caía dentro del agujero o entre los taladros. Pasaba en 29 de las 50 bridas de la referencia (`output/ab/e094c`), y el control no lo veía: el texto queda en el hueco blanco y no toca ninguna línea. Se vio al revisar a ojo las bridas de E-098.

**Cambio.** El borde de arriba es el de la pieza (el máximo de todos los trozos), y las auxiliares salen del trozo de cara de arriba, como ya hacía E-098 abajo.

Evaluado el 2026-10-18 (Inventor 2027.1, modo producto, mismas semillas, las 50 bridas).

| | Referencia (`e094c`) | E-101 |
|---|---|---|
| Bridas con la serie de espesores por debajo del borde de arriba del corte | 29 | 0 |
| Control (mismo control): mejor / igual / peor | | 0 / 50 / 0 |
| Bridas con alguna cota en otra posición | | 34 |
| Con el perfil de los lados de la norma (frente a E-098) | | 50 iguales |

- De las 34, 29 son las de la serie dentro del corte. En otras 3 (BRI-S-0003, 0015 y 0049) el espesor estaba apenas 1 mm por encima del corte y ahora queda a su distancia de fila. En las 2 restantes (BRI-S-0001 y BRI-S-0009) se mueve el Ø exterior, que la reparación ya llevaba dentro del agujero desde v1.0: queda como pendiente.
- Revisados a ojo BRI-S-0001, BRI-S-0003, BRI-S-0005 y BRI-S-0021.
- Brida real del motor de Precious Plastic (solo investigación). Antes, el espesor quedaba dentro del corte, con QA 100. Ahora queda encima, con QA 96: la auxiliar de la altura total, que sale del extremo del cubo (Ø132,5), cruza la del Ø139,7. Es un cruce real, el mismo que avisa el control en 10 bridas sintéticas con cubo.

![BRI-S-0021 antes y después](../../docs/memoria/img/2026-10-18_e101_espesor_brida.png)

**Decisión:** adoptado. Los planos que cambian quedan bien a ojo, ninguno empeora según el control y el perfil de los lados no cambia.
