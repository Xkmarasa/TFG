# Conjunto de demostración con piezas propias y planos de piezas leídas listos para un cliente (E-117)

Del 2026-10-25. Hasta ahora, las demostraciones del plano de montaje dependían de conjuntos de terceros, y los que se pueden enseñar son pocos (la caja del NIST sin tornillería). Esta entrada crea una máquina con piezas propias y la lleva por la cadena entera del producto. También corrige lo que un cliente vería mal en los planos de sus piezas.

## Soporte de eje con dos casquillos (`--conjunto-demo <carpeta>`, `ConjuntoDemo.cs`)

Seis piezas propias, con medidas que casan entre sí:

| Número | Pieza | Familia | Apariciones | Medidas |
|---|---|---|---|---|
| SOP-001 | Base | placa general | 1 | 360 × 160 × 15; 4 taladros Ø9 para las escuadras y 4 de anclaje Ø11 |
| SOP-002 | Montante | placa | 2 | 120 × 150 × 15; agujero central Ø35 para el casquillo y 2 taladros Ø9 |
| SOP-003 | Escuadra | escuadra | 4 | L 60 × 60 × 8, ancho 30; un taladro Ø9 en cada ala |
| SOP-004 | Casquillo | casquillo | 2 | Ø35 × Ø25 × 25, valona Ø45 × 5 |
| SOP-005 | Eje | eje | 1 | Ø20 / Ø25 / Ø30 / Ø25 / Ø20, 340 de largo; chavetero 6 × 3,5 en el extremo de accionamiento |
| SOP-006 | Brida de arrastre | brida | 1 | Ø90 × 12, cubo Ø40 × 15, agujero Ø20, 4 × Ø9 sobre Ø65 |

Las escuadras unen cada montante a la base: un taladro del ala vertical coincide con el del montante y uno de la horizontal con el de la base. Los casquillos encajan en los montantes, con la valona por fuera. El eje pasa por los casquillos con su tramo Ø25 y los resaltes del Ø30 quedan entre ellos. La brida va en el extremo izquierdo del eje, con el cubo hacia el casquillo. El análisis de interferencias de Inventor entre las 11 apariciones no encuentra ninguna.

Después hace lo que haría el producto con el conjunto de un cliente:

| Plano | Familia leída | Lectura (volumen leído/real) | Control |
|---|---|---|---|
| SOP-001 Base | placa | 1,00 | 100 |
| SOP-002 Montante | placa | 1,00 | 100 |
| SOP-003 Escuadra | escuadra | 1,00 | 100 |
| SOP-004 Casquillo | casquillo | 1,01 | 100 |
| SOP-005 Eje | eje | 1,00 | 96 (2 avisos de agrupación) |
| SOP-006 Brida de arrastre | brida | 1,00 | 100 |
| SOP-000 Plano de montaje | — | — | 100 (A3 a 1:5, 6 globos de 6) |

Las seis piezas se reconocen enteras y con su familia, y los siete planos salen sin errores. En el plano de la brida, el Ø90 y el Ø40 no caben en el alzado y van al corte A-A, donde quedan acotados.

**Revisión a ojo.**
- El plano de montaje parece el de una máquina: cuatro vistas, la lista de piezas con números, descripciones y cantidades, y el número SOP-000 en el cajetín.
- Los planos de las piezas están completos.
- Como en toda pieza leída, faltan los ajustes que no están en la geometría (h6 del eje, H7 de los montantes), que el delineante tiene que añadir.

## Lo que un cliente vería mal en los planos de sus piezas, corregido

- **La nota decía «Plano SINTÉTICO»** también en el plano de una pieza leída. Ahora solo la llevan las piezas del generador (identificador `XXX-S-0000`). Las leídas dicen «Plano generado automáticamente a partir del modelo, pendiente de verificación», con el identificador en otra línea para no meterse en el cajetín.
- **El número del plano** era el identificador entero («EXT-SOP-006-Brida-de-arrastre») y se salía del cajetín. Ahora es el número de pieza del modelo si cabe (SOP-006) y, si no, el identificador recortado a lo que cabe (22 caracteres). El límite está en un solo sitio (`DrawingKit.MaxNumeroCajetin`), que usa también el plano de montaje.

## Letras de dos cortes cercanos

Si la línea del corte B-B queda a menos de 1,5 cm de la del A-A en el alzado, se alarga 1 cm más por cada lado: sus flechas y letras quedan escalonadas en lugar de apiladas. Con la trituradora Pro se leen las dos, y sigue con 15 globos de 15 y control 100.

## A/B de los planos de pieza

Las 280 piezas de siempre salen con el mismo control (99,3; 12 errores), todas las cotas en la misma posición y el mismo texto en los 280 PDF que la referencia (`output/ab/e115` → `output/ab/e117`). Era lo esperado: los cambios solo tocan las piezas leídas y los cortes de los planos de montaje. El binario del A/B (`output/ab/bin_e117`) es anterior a partir la nota de las piezas leídas en dos líneas, que tampoco afecta a las sintéticas. `output/ab/e117` es la referencia del próximo A/B.

## Pendiente

- Recompilar el producto con E-116 y E-117 (Inventor cerrado) y pasar `Probar-Producto.ps1` con el soporte de eje.
- Para una demostración, rehacer el soporte con la licencia comercial: es un único comando (`--conjunto-demo`).
- Tornillería propia (tornillos y tuercas sencillos) para que el soporte lleve sus uniones.
