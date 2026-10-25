# Planos de montaje a partir de un conjunto (.iam) (E-114)

Primera versión de la capacidad nueva que pedían los conjuntos de E-111: el plano de montaje (de conjunto) de un .iam, con sus vistas, la lista de piezas y un globo por elemento. Orden `SyntheticGen --plano-conjunto <conjunto.iam|carpeta> <salida>` y quinto botón del complemento, «Plano de conjunto». Probado el 2026-10-25 con los conjuntos de prueba con licencia comercial (NIST y Precious Plastic).

## Cómo se hace (`PlanoConjunto.cs`, `Planos.Geometria/Globos.cs`)

1. **Nivel.** Si el conjunto solo contiene un subconjunto (un envoltorio), se baja a ese subconjunto: su plano tendría un único elemento.
2. **Lista de piezas** de primer nivel (estructurada), creada desde el conjunto antes que las vistas, medida y colocada sobre el cajetín, a la derecha.
3. **Hoja y escala.** La hoja más pequeña (A3 a A0) en la que cabe la lista y en la que las vistas (alzado, perfil a la derecha y planta debajo, con margen para los globos) caben a una escala normalizada de 1:10 o mayor, en el mayor hueco libre: a la izquierda de la lista o encima de ella.
4. **Vistas:** alzado (base), perfil y planta proyectados según la norma de la plantilla, y una isométrica en el hueco libre de la derecha si cabe.
5. **Globos:** uno por elemento de la lista, anclado en la curva visible más larga de una aparición del componente, en la primera vista en la que se vea (alzado, perfil, planta o isométrica). Se reparten alrededor de su vista: cada globo va donde el rayo desde el centro de la vista hacia su anclaje corta un anillo alrededor de ella; se separan lo justo para no solaparse y, si dos directrices aún se cruzan, los dos globos intercambian la posición. Lo que caería fuera de la hoja o sobre otra vista, la lista o el cajetín se desplaza por el anillo.
6. **Control propio del plano de conjunto:** globos fuera de la hoja, sobre una vista, la lista o el cajetín, o solapados; directrices que se cruzan; elementos sin globo; vistas fuera del marco.

El reparto de los globos tiene una prueba sin Inventor con 20 semillas y de 6 a 20 globos: ninguno se solapa, ninguno pisa lo ocupado y ninguna directriz cruza otra (`SyntheticGen.Tests`). En su primera versión la prueba encontró dos directrices cruzadas, y por eso se añadió el intercambio de posiciones.

## Resultados

| Conjunto | Hoja | Escala | Elementos | Globos | Control | Segundos |
|---|---|---|---|---|---|---|
| Caja MTC del NIST | A3 | 1:2 | 8 | 8 | 100 | 7 |
| Inyectora v2.0 | A1 | 1:10 | 10 | 10 | 100 | 5 |
| Extrusora v2.0 | A2 | 1:10 | 6 | 6 | 100 | 9 |
| Trituradora v2.0 (baja a su subconjunto) | A2 | 1:10 | 4 | 4 | 100 | 11 |
| Prensa de compresión v2.0 | A2 | 1:10 | 7 | 6 | 90 | 19 |
| Prensa de láminas | A1 | 1:10 | 13 | 12 | 90 | 17 |
| Extrusora Pro | A2 | 1:10 | 9 | 7 | 80 | 33 |
| Trituradora Pro | A2 | 1:10 | 15 | 11 | 60 | 49 |

Los elementos sin globo son componentes que no se ven en ninguna vista: tuercas, el acoplamiento y los casquillos cónicos de la trituradora Pro, un subconjunto de la prensa de compresión. El control los marca como error.

**Revisión a ojo.** En los planos de la caja del NIST, la prensa de láminas y la trituradora Pro, las vistas se leen bien, la lista queda sobre el cajetín y los globos rodean su vista sin solaparse ni cruzar sus directrices. Las directrices largas atraviesan a veces la geometría de la vista, lo que es normal en un plano de montaje con muchos elementos. En la trituradora Pro no cabe la isométrica, porque la lista ocupa la columna de la derecha.

![Plano de montaje de la caja MTC del NIST (piezas del NIST, de dominio público, y tornillería de McMaster-Carr, que solo sirve para investigar; para lo comercial está el conjunto sin tornillería, E-115): alzado, perfil, planta, isométrica, lista de piezas y 8 globos](../../docs/memoria/img/2026-10-25_e114_plano_conjunto_nist.png)

## Pendiente

- Los componentes ocultos: una vista en corte o una isométrica desde otro lado para sus globos.
- La isométrica cuando la lista ocupa la columna de la derecha.
- Leer los planos de montaje en el revisor (hoy revisa planos de pieza).
- El botón está en el código del complemento y se prueba con `Probar-Producto.ps1 -Conjunto`; falta recompilar el paquete del producto, que necesita Inventor cerrado.
