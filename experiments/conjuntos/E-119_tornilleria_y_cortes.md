# Tornillería propia en el conjunto de demostración y tornillería sin cortar a lo largo (E-119)

Del 2026-10-25. Quedaban dos puntos de los planos de montaje:
- el conjunto de demostración no llevaba sus uniones;
- en los cortes, la tornillería y los ejes salían rayados a lo largo. UNE-EN ISO 128-3 no lo admite: tornillos, tuercas, pasadores, chavetas y ejes no se cortan longitudinalmente.

## Tornillería propia (`ConjuntoDemo.cs`)

Cuatro piezas compradas, modeladas con medidas nominales de catálogo:
- M8, con entrecaras 13, cabeza 5,3 y tuerca 6,8;
- arandela Ø8,4 × Ø16 × 1,6;
- sin la rosca: el vástago va a Ø8.

Las medidas están pendientes de contrastar con ISO 4017, ISO 4032 e ISO 7089 en AENORmás. Cada pieza lleva:
- «no participar en los cortes» en su documento (`AllowSectioningThruPart = false`);
- la estructura de lista de materiales «comprada»;
- su número y su descripción.

Van en su propia carpeta (`normalizadas`), para que el producto no intente hacer su plano de fabricación.

| Número | Pieza | Uso | Cantidad |
|---|---|---|---|
| SOP-007 | Tornillo hexagonal M8 × 20 | escuadras a la base, en taladros roscados M8 de la base | 4 |
| SOP-008 | Tornillo hexagonal M8 × 35 | escuadras a los montantes, con tuerca por dentro | 4 |
| SOP-009 | Arandela M8 | bajo cada cabeza y bajo cada tuerca | 12 |
| SOP-010 | Tuerca hexagonal M8 | — | 4 |

La base tiene ahora taladros roscados M8 para las escuadras, en lugar de pasantes Ø9: con tuercas por debajo, la máquina se apoyaría en ellas.

**Resultado.** El conjunto tiene 35 apariciones.
- **Interferencias:** el análisis de Inventor solo encuentra las cuatro de la rosca, 162 mm³ por tornillo (vástago Ø8 en la broca Ø6,8 de un taladro roscado). Es la que se espera en un modelo sin la rosca modelada.
- **Planos de pieza:** los seis salen como antes. El de la base acota los taladros roscados en su tabla («M8-6H pasante»).
- **Plano de montaje:** A3 a 1:5, con lista de piezas de 10 filas y 10 globos de 10, control 100. Las piezas se añaden por tipos para que los números de la lista sigan a los de pieza (SOP-007 a SOP-010 son los elementos 7 a 10).

## Sin cortar a lo largo (`PlanoConjunto.NoCortarALoLargo`)

Qué hay ya y qué falta:
- Las piezas de Content Center ya quedaban fuera de los cortes (`StandardPartsSectionBehavior`).
- La tornillería propia queda fuera por su ajuste. Comprobado con un corte por Z = 55 que atraviesa los tornillos de los montantes: se rayan montantes, escuadras y brida, pero ningún tornillo, arandela ni tuerca, y el tornillo aparece entero en el corte.
- La tornillería de un cliente (por ejemplo, importada de un STEP) no se puede tocar en su archivo, y la API no tiene la participación de cada componente en un corte. Solo está `AllowSectioningThruPart`, que cambiaría el archivo del cliente.

**Cómo se hace.** Desde el navegador del plano, como a mano: se selecciona el componente bajo la vista en corte y se ejecuta el comando `AllowNoneParticipation`. Es un ajuste del plano, que queda guardado en él. Tres cosas que hicieron falta:
- **Visibilidad:** en un plano oculto el navegador no selecciona nada. Hay que abrir una ventana del plano y no cerrarla: si se cierra la única ventana de un documento, se cierra el documento.
- **Selección:** el nodo tiene que estar desplegado y visible (`EnsureVisible`) para que `DoSelect` lo seleccione.
- **Búsqueda:** recorrer el navegador entero por cada pieza tardaba 10 minutos con la trituradora Pro. Ahora se recorren solo hojas y vistas, y bajo el corte un nivel de componentes: un minuto desde fuera de Inventor.

**Qué piezas.** Las de primer nivel cuyo nombre, número o descripción las identifica:
- tornillo, tuerca, arandela, pasador, chaveta o eje, en español, inglés o alemán, o por su norma ISO o DIN;
- y solo si el corte es longitudinal: el plano de corte contiene el eje de la pieza (el lado largo de su caja si es alargada, su espesor si es plana) y la atraviesa;
- una pieza cortada en transversal se raya, como pide la norma.

Comprobado en el plano guardado de la trituradora Pro:
- sin la regla, el corte B-B rayaba sus 4 tornillos M10 y sus 4 tuercas;
- con ella, ninguno;
- el plano sigue con 15 globos de 15 y control 100.

En la extrusora Pro, la tornillería que atraviesa el corte A-A va en transversal y se raya.

## Resultados con los nueve conjuntos

Código de E-119, el mismo día que E-116 (los segundos no se comparan entre sesiones):

| Conjunto | Corte | Globos | Control | Piezas quitadas de los cortes | Segundos |
|---|---|---|---|---|---|
| Caja MTC del NIST (con tornillería) | A-A | 8/8 | 100 | 10 (su tornillería de McMaster-Carr) | 22 |
| Caja MTC del NIST sin tornillería | — | 4/4 | 100 | — | 3 |
| Inyectora v2.0 | — | 10/10 | 100 | — | 4 |
| Extrusora v2.0 | — | 6/6 | 100 | — | 7 |
| Prensa de compresión v2.0 | A-A | 7/7 | 100 | 0 | 13 |
| Trituradora v2.0 | — | 4/4 | 100 | — | 9 |
| Prensa de láminas | A-A | 13/13 | 100 | 24 (tornillos, tuercas y arandelas) | 48 |
| Extrusora Pro | A-A | 9/9 | 100 | 0 (su tornillería va de través al corte) | 49 |
| Trituradora Pro | A-A, B-B | 15/15 | 100 | 8 (tornillos y tuercas M10) | 175 |

- Los nueve siguen con control 100 y todos sus globos.
- En la prensa de láminas, el corte A-A pasa de 48 componentes rayados a 24. Las arandelas pasan de 12 a 0. Los ocho tornillos M8 × 100 que siguen rayados van de través al corte.

**Pruebas automáticas:** C# 48/48. La prueba nueva cubre los nombres reales de la tornillería de los conjuntos y piezas que no lo son, y el corte longitudinal frente al transversal de tornillos y arandelas. La regla por nombre y la decisión longitudinal están en `Planos.Geometria/Cortes.cs`, sin Inventor.

## Producto

Recompilado con E-119: los cinco botones pasan `Probar-Producto.ps1` con la brida BRI-S-0001 y el soporte de eje con su tornillería, y el instalador rehecho pasa la simulación. El plano del soporte no lleva corte, porque no tiene piezas ocultas. Por eso quitar piezas de un corte se ha probado con el programa de investigación y no todavía dentro del producto.

## Pendiente

- Probar en el producto que la tornillería se quita de los cortes, con un conjunto propio que tenga corte (por ejemplo, un cubo de accionamiento con chaveta en el extremo del eje).

- La tornillería que va dentro de un subconjunto: hoy solo se miran los componentes de primer nivel.
- Reconocer la tornillería por su forma y no solo por su nombre; un tornillo sin nombre que lo diga se corta.
- Contrastar las medidas de la tornillería propia con sus normas.
