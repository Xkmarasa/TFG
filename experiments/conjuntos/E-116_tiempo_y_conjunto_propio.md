# Planos de montaje en el producto: tiempo, poda del anclaje, corte B-B y conjunto propio de prueba (E-116)

Continuación de E-115, el 2026-10-25. Primero se recompiló el producto con el quinto botón y se probó. Después se buscó por qué los planos de montaje tardaban hasta 113 s.

## Producto recompilado con el quinto botón

`Construir-Producto.ps1` (0 avisos, sin bibliotecas de 3DDescomposer ni de Autodesk) y `Probar-Producto.ps1 -Conjunto` con el conjunto del NIST sin tornillería: los cinco botones funcionan. «Plano de conjunto» da el plano en A3 a 1:2, con 4 globos de 4 y control 100, en 3 s.

El complemento anotó «Periodo de prueba hasta el 24/11/2026», cuando la fecha del primer uso guardada era el 18/10. No es un fallo del producto. La sesión de trabajo corre dentro del contenedor de la aplicación de escritorio, que redirige `%APPDATA%`: el archivo del 18/10 lo escribió un Inventor arrancado desde ese contenedor, y el Inventor abierto a mano no lo ve. En el equipo de un cliente no pasa.

## Dónde se va el tiempo

Segundos por fase en `conjunto.json` (`tiempos`). En la trituradora Pro, 212 de 269 s eran del anclaje de los globos: la búsqueda de la curva visible más larga de cada componente en cada vista.

Medido aparte, cada lectura de una propiedad de una curva desde fuera de Inventor cuesta de 5 a 10 ms, igual en el plano pequeño del NIST que en el grande. Es el coste de cada llamada entre procesos, no el trabajo de Inventor, y el anclaje hace miles. Pedir la colección de curvas de un componente y su número cuesta unos 10 ms; leer el tipo y los extremos de cada curva es lo caro.

Con el mismo código (E-115), el mismo conjunto y en la misma sesión:

| | Segundos |
|---|---|
| Programa de investigación (`SyntheticGen.exe`, fuera de Inventor) | 33,7 |
| Botón del producto (complemento, dentro de Inventor) | 11,2 |

Conjunto propio de 30 piezas: 30 globos de 30 y control 100 en los dos. El tiempo de 113 s de E-115 era sobre todo del programa de investigación. En el producto, el plano de un conjunto de 30 piezas tarda unos 11 s.

## Cambios

1. **Poda del anclaje.** Ninguna curva visible de un componente en una vista puede ser más larga que la diagonal de su caja proyectada en esa vista. Las parejas (vista, aparición) se recorren de mayor a menor diagonal y se para en cuanto la siguiente no puede mejorar la mejor curva encontrada. La proyección se calcula con la matriz de cada vista, que se pide una vez y se contrasta con `ModelToSheetSpace` en el primer punto.
2. **Largo de cada curva en dos llamadas** (`Evaluator2D.GetEndPoints`) en lugar de siete (tipo, dos puntos y sus cuatro coordenadas). Se contrasta con `StartPoint` y `EndPoint` en la primera curva. Con las mismas curvas del plano del NIST: 10,7 s frente a 20,1 s, sin excepciones en las circunferencias, que dan largo 0.
3. **Corte B-B.** Pedía 1 cm más de alto para su designación, que ya cabe en el margen de sus globos. En la trituradora Pro faltaban 0,4 cm; ahora entra y deja ver las tuercas M10.
4. **Conjunto propio de prueba** (`scripts/inventor/conjunto_propio.ps1`): copia unas piezas propias a una carpeta y las coloca en una cuadrícula, en un .iam. Con 30 piezas sintéticas del A/B (5 de cada familia) queda un conjunto grande sin datos de terceros. Vale para las pruebas del producto y para medir; para una demostración se rehace con la licencia comercial.

**Programa de investigación, mismo conjunto propio y misma sesión:** 33,7 s con el código de E-115 y 18,7 s con el de E-116 (anclaje: 8 s; se recorren 81 de las 120 parejas). El plano sale igual salvo un globo. La brida BRI-S-0003 mide lo mismo en el perfil y en la vista inferior, y con el nuevo orden su globo va a la vista inferior, con una directriz corta en lugar de una larga que cruzaba tres piezas. Es el mismo criterio con otro desempate.

## Resultados con los nueve conjuntos

Programa de investigación, código de E-116 (el mismo día, con un Inventor que respondía más despacio que el de E-115, así que los segundos no se comparan con los de E-115):

| Conjunto | Hoja y escala | Corte | Globos | Control | Segundos | Anclaje (s) | Parejas recorridas |
|---|---|---|---|---|---|---|---|
| Caja MTC del NIST (con tornillería) | A3 1:2 | A-A | 8/8 | 100 | 48 | 23 | 87/112 |
| Caja MTC del NIST sin tornillería | A3 1:2 | — | 4/4 | 100 | 14 | 8 | 14/16 |
| Inyectora v2.0 | A1 1:10 | — | 10/10 | 100 | 18 | 8 | 29/40 |
| Extrusora v2.0 | A2 1:10 | — | 6/6 | 100 | 22 | 14 | 21/24 |
| Prensa de compresión v2.0 | A2 1:10 | A-A | 7/7 | 100 | 34 | 12 | 24/28 |
| Trituradora v2.0 | A2 1:10 | — | 4/4 | 100 | 22 | 15 | 16/16 |
| Prensa de láminas | A1 1:10 | A-A | 13/13 | 100 | 66 | 52 | 137/156 |
| Extrusora Pro | A2 1:10 | A-A | 9/9 | 100 | 128 | 88 | 125/140 |
| Trituradora Pro | A2 1:10 | A-A, B-B | 15/15 | 100 | 287 | 206 | 142/165 |

- Los nueve planos salen con control 100. La trituradora Pro pasa de 90 a 100 con el corte B-B, que deja ver las tuercas M10 de su soporte.
- En estas máquinas la poda se salta pocas parejas (del 10 al 30 %). Cuando las piezas son parecidas, la diagonal de la siguiente casi siempre supera la mejor curva encontrada.
- En el programa de investigación el tiempo sigue siendo largo con los conjuntos grandes. No es el del producto: con el mismo código, dentro de Inventor tarda la tercera parte (tabla de arriba).

**Revisión a ojo** (trituradora Pro): el corte B-B queda en el hueco de abajo, con sus globos, sin pisar nada. Defecto: las dos líneas de corte quedan a 0,75 cm una de otra en el alzado, y las letras A y B se apilan en cada extremo; se leen, pero están apretadas.

## Pendiente

- Recompilar el producto con E-116 (Inventor cerrado) y medir el botón con el conjunto propio.
- Separar las letras de dos líneas de corte cercanas en el alzado, o dar al segundo corte otra dirección.
- No cortar a lo largo las tuercas, tornillos y ejes importados de STEP. La API no tiene la participación en el corte de cada componente; solo `StandardPartsSectionBehavior`, para las piezas de Content Center. Habría que hacerlo desde el navegador del plano o con un comando.
- Un conjunto propio que parezca una máquina (piezas montadas unas con otras) para las demostraciones, en lugar de una cuadrícula.
