# Mangón y chaveta en el conjunto de demostración: el corte sin la tornillería, dentro del producto (E-120)

Del 2026-10-25. En E-119, quitar la tornillería y los ejes de los cortes se probó solo con el programa de investigación, que llama a Inventor desde fuera. El soporte de eje no tenía piezas ocultas, así que su plano no llevaba corte y el botón del producto no pasaba por ese camino. Probarlo con conjuntos de terceros no vale para el producto (reglas de licencias de `CLAUDE.md`).

## Qué se añade al soporte de eje (`ConjuntoDemo.cs`)

Dos piezas compradas, en la carpeta de la tornillería:

| Número | Pieza | Medidas | ¿Se corta? |
|---|---|---|---|
| SOP-011 | Mangón de acoplamiento | Ø50 × 30, agujero Ø20 con chavetero 6 × 2,8 (cubo, DIN 6885) | sí |
| SOP-012 | Chaveta 6 × 6 × 28, forma A (extremos redondeados) | en el chavetero del eje, de X 316 a 344 | no: como la tornillería, no participa en los cortes |

Las medidas del chavetero del cubo y de la chaveta son nominales, pendientes de contrastar con DIN 6885 en AENORmás.

- **Montaje:** el mangón va en el extremo de accionamiento del eje y tapa la chaveta entera, que queda oculta en todas las vistas.
- **Holguras:** entre la chaveta y el fondo del chavetero del cubo queda una holgura de 0,3 mm. El análisis de interferencias no encuentra ninguna nueva; solo siguen las de la rosca de los tornillos M8 × 20.

## Resultado

**Programa de investigación:**
- 37 apariciones y 12 elementos;
- la chaveta oculta lleva al corte A-A en lugar de la planta, por el eje;
- el eje se quita del corte desde el navegador del plano: es una pieza propia que se corta, y su nombre dice que es un eje;
- plano en A3 a 1:5, con 12 globos de 12 y control 100.

**Botón del producto** (`Probar-Producto.ps1`, dentro de Inventor): el mismo plano, con el mismo corte y el eje quitado de él, 12 globos de 12 y control 100, **en 3,1 s**. Los cinco botones funcionan.

**Rayado del corte A-A en el plano guardado**, el mismo con el programa y con el producto:
- rayados: los dos montantes, los dos casquillos, la brida y el mangón;
- sin rayar: el eje y la chaveta, que salen enteros, como pide UNE-EN ISO 128-3.

![Plano de montaje del soporte de eje con el mangón y la chaveta: el corte A-A por el eje no corta el eje ni la chaveta y sí el mangón, los casquillos, los montantes y la brida](../../docs/memoria/img/2026-10-25_e120_demo_corte_chaveta.png)

## Pendiente

- Contrastar las medidas del chavetero y de la chaveta con DIN 6885 en AENORmás.
