# Planos de montaje: componentes ocultos, isométrica y conjunto sin tornillería de proveedor (E-115)

Segunda versión del plano de montaje de E-114. Resuelve lo que quedó pendiente: los componentes que no se ven en ninguna vista se quedaban sin globo, y la isométrica no cabía cuando la lista de piezas ocupaba la columna de la derecha. Corrige además cuatro defectos encontrados al revisar los planos a ojo y separa, para lo comercial, el conjunto del NIST de su tornillería de McMaster-Carr. Probado el 2026-10-25 con los ocho conjuntos de E-111 y la copia del NIST sin tornillería.

## Cambios

1. **Corte para los componentes ocultos.** Antes de poner los globos se buscan los elementos que no tienen ninguna curva visible en las vistas. Si hay alguno, la planta se sustituye por el corte A-A, por el plano horizontal del alzado que pasa más cerca del centro de esos elementos (`Planos.Geometria/Cortes.cs`). Las piezas normalizadas de Content Center no se cortan. Si después siguen quedando ocultos, se añade un segundo corte, B-B, en el mayor hueco libre de la hoja.
   - Primero se eligió el plano que cortaba más cajas de componentes ocultos. En la trituradora Pro pasaba por las tuercas del soporte y rozaba el borde de los casquillos cónicos, que seguían sin verse.
   - Pasando por el centro de los componentes, como hace el delineante (por sus ejes), se ven el acoplamiento y los dos casquillos. Las tuercas, que quedan a otra altura, van en el corte B-B.
2. **Globo en la vista en la que mejor se ve cada componente:** la de su curva visible más larga en la hoja, no la primera en la que aparece. En la caja del NIST, el globo de la caja apuntaba a una circunferencia que asomaba por un taladro de la placa; ahora va a su contorno en la planta.
3. **Isométrica en el mayor hueco libre de la hoja** (`Planos.Geometria/Huecos.cs`), fuera de los anillos de globos de las otras vistas, de la lista, del cajetín y de la franja de la nota. Antes solo se probaba el hueco a la derecha del perfil, encima de la lista.
4. **Defectos vistos a ojo y corregidos:**
   - la nota de una línea se metía en el cajetín: ahora va en tres líneas, apoyada en el borde, y el control comprueba que no pise nada;
   - el número del plano (el identificador entero) se salía del cajetín: ahora es el número de pieza del conjunto si cabe y, si no, el identificador recortado;
   - las letras de la línea de corte llevaban la hoja y la zona («A / .C8»): ahora solo la letra, también en los cortes de los planos de pieza;
   - con la búsqueda en todas las vistas, el plano del NIST tardaba 50 s porque cada circunferencia lanzaba una excepción al pedirle sus extremos: ahora se saltan por su tipo.
5. **Conjunto del NIST sin tornillería** (`scripts/inventor/quitar_componentes.ps1`). La tornillería del conjunto MTC son modelos de McMaster-Carr, que no pueden entrar en lo comercial. El script guarda una copia del conjunto sin las apariciones cuyo archivo coincide con un patrón (aquí, los números de McMaster: 32 apariciones de 4 archivos). Queda `nist_mtc_sin_tornilleria.iam`, con las cuatro piezas del NIST, que se lee entero. Es el conjunto para las pruebas del producto (`Probar-Producto.ps1 -Conjunto`). Para una demostración se rehará con la licencia comercial (P1). Las máquinas de Precious Plastic también llevan modelos de proveedores (tornillería de McMaster-Carr en la extrusora Pro, motores, electrónica), así que sus planos de montaje sirven para investigar, no para enseñarlos fuera.

## Resultados

Mismos conjuntos, antes (binario de E-114) y después:

| Conjunto | Hoja y escala | Corte | Globos antes | Globos después | Control antes → después | Segundos antes → después |
|---|---|---|---|---|---|---|
| Caja MTC del NIST (con tornillería) | A3 1:2 | A-A | 8/8 | 8/8 | 100 → 100 | 5 → 26 |
| Caja MTC del NIST sin tornillería | A3 1:2 | — | 4/4 | 4/4 | 100 → 100 | 2 → 6 |
| Inyectora v2.0 | A1 1:10 | — | 10/10 | 10/10 | 100 → 100 | 5 → 7 |
| Extrusora v2.0 | A2 1:10 | — | 6/6 | 6/6 | 100 → 100 | 9 → 21 |
| Prensa de compresión v2.0 | A2 1:10 | A-A | 6/7 | 7/7 | 90 → 100 | 19 → 22 |
| Trituradora v2.0 | A2 1:10 | — | 4/4 | 4/4 | 100 → 100 | 10 → 17 |
| Prensa de láminas | A1 1:10 | A-A | 12/13 | 13/13 | 90 → 100 | 15 → 60 |
| Extrusora Pro | A2 1:10 | A-A | 7/9 | 9/9 | 80 → 100 | 35 → 111 |
| Trituradora Pro | A2 1:10 | A-A | 11/15 | 14/15 | 60 → 90 | 44 → 113 |

- Ocho de nueve planos con control 100 (antes, cinco).
- En la trituradora Pro falta el globo de las tuercas M10 de su soporte: el corte A-A por el eje del acoplamiento no las corta y el corte B-B no encontró hueco. A ojo parece haber sitio en el centro de la hoja, abajo, así que hay que revisar las cajas de las vistas: el registro dice ahora el mayor hueco encontrado y el que hacía falta.
- La trituradora Pro tiene ahora isométrica, en el hueco del centro de la hoja.
- La caja del NIST con tornillería tiene ahora un corte: con la isométrica en otro sitio, una pieza de tornillería deja de verse en las vistas exteriores.

**Revisión a ojo** (caja del NIST sin tornillería, prensa de compresión, prensa de láminas, extrusora Pro y trituradora Pro):
- Los cortes dejan ver lo que tapaban las vistas exteriores: la placa superior de la prensa de compresión, el acoplamiento, los casquillos cónicos y los separadores de la trituradora Pro, y las tuercas de la extrusora Pro.
- La línea de corte lleva solo la letra.
- La nota y el número del plano no salen del cajetín.
- En la caja del NIST, cada globo va en la vista en la que se ve su pieza.
- Defectos que quedan:
  - la letra derecha de la línea de corte de la prensa de compresión cae sobre el contorno del alzado;
  - en las máquinas grandes, algunas directrices largas cruzan media vista;
  - los planos tardan más (hasta 113 s), porque se buscan los anclajes en todas las vistas.

**Tiempo.** La búsqueda del mejor anclaje recorre las curvas de cada componente en todas las vistas, hasta 8 apariciones por elemento. En los conjuntos con subconjuntos grandes son miles de llamadas a Inventor. Saltar las circunferencias por su tipo bajó la extrusora Pro de 206 a 108 s. Para el botón del producto habría que bajarlo más, por ejemplo con menos apariciones o con una primera pasada que mida solo la caja de cada componente en cada vista.

![Plano de montaje de la prensa de compresión v2.0 de Precious Plastic (CC BY-SA 4.0): el corte A-A sustituye a la planta y deja ver la placa superior de la prensa (globo 6), que no se ve en las demás vistas](../../docs/memoria/img/2026-10-25_e115_plano_conjunto_corte.png)

**Planos de pieza** (la letra de la línea de corte también cambia en ellos): A/B con las 280 piezas de siempre, mismas semillas y mismo control. Las 280 salen con el mismo control (99,3; 12 errores) y todas las cotas en la misma posición que la referencia (`output/ab/e112` → `output/ab/e115`). La letra de la línea de corte llevaba la zona en 116 de los 280 planos y ahora no la lleva en ninguno. Adoptado: `output/ab/e115` (binario en `output/ab/bin_e115`) es la referencia del próximo A/B.

## Pendiente

- Componentes que no se ven ni en un corte horizontal: cortes por otros planos (vertical, escalonado).
- Las tuercas, tornillos y ejes no deberían cortarse longitudinalmente (UNE-EN ISO 128-50). Hoy solo se respeta en las piezas de Content Center; las importadas de STEP se cortan.
- Leer los planos de montaje en el revisor.
- Recompilar el paquete del producto (necesita Inventor cerrado) y pasar `Probar-Producto.ps1 -Conjunto` con el conjunto sin tornillería.
