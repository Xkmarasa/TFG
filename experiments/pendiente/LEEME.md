# Cambios pendientes de validar (2026-10-09)

Dos cambios que se dejaron a medias al cerrar la sesión. **No están en el código**: van aquí como parches, para no adoptar nada sin su prueba (CLAUDE.md: cambios en el generador, con A/B con las mismas semillas y el mismo control).

Para aplicarlos: `git apply experiments/pendiente/<parche>.patch`.

## E-085: segunda pasada de la reparación (`E-085_reparacion_segunda_pasada.patch`)

**Problema.** En modo producto, 2 de 8 bridas (BRI-S-0004 y BRI-S-0007) tienen un error: el texto «Ø20 H7» (con la tolerancia apilada mide 4 cm) se solapa con el del Ø180. Muy probablemente son los «2 solapes de texto» en bridas que ya anotaba el capítulo 6 tras la colocación propia (E-068).

**Causa** (vista con `SG_DEBUG=1`). Al empezar, el Ø180 estaba limpio. La reparación (`Medidor.Reparar`) mueve el Ø20 H7 20 mm de lado: para él es mejor (de 4 a 2 violaciones), pero lo deja encima del Ø180. El Ø180 no estaba en la lista de cotas por reparar, que se calcula al principio, así que nadie lo arregla.

**Cambio.** Una segunda pasada: tras la primera, se reparan una vez las cotas que han quedado con violaciones y no se habían intentado.

**Resultado parcial.** BRI-S-0004 y BRI-S-0007 pasan de 88 a 98 (sin el error; queda un aviso de cruce) y el plano se lee bien.

**Falta.** El A/B completo con las mismas semillas, en modo producto (`--producto`), de las 280 piezas (eje 1–50, brida 1–50, casquillo 1–20, placa 1–80, escuadra 1–40, placa-general 1–40), antes y después, comparando la puntuación del control, los errores y las posiciones de las cotas. Si no empeora ningún plano: adoptarlo como E-085 y actualizar el párrafo del capítulo 6 que habla de los 2 solapes en bridas.

Nota: en la primera prueba se ordenó la segunda fase de la reparación «primero a lo largo de la línea»; no ayudaba en este caso (la sección tiene cotas arriba y abajo) y se descartó.

## E-086: hoja de validación del revisor con planos reales (`E-086_hoja_validacion_borrador.patch`)

**Para qué.** Con planos de una empresa no hay verdad conocida. Quien conoce los planos marca cada aviso del revisor como correcto o no, y anota por plano los defectos que no señaló. De ahí salen la precisión por tipo y una cobertura estimada: es la medida que pide el piloto (A10/A11) y el TFG (revisor con planos humanos).

**Hecho.** `src/drawing_ai/revision/validacion.py`: `filas` (una fila por aviso y una por plano para los no señalados), `a_csv`/`de_csv` (CSV con «;» y BOM, se abre en Excel) y `precision`.

**Falta.** El script de consola `scripts/revision/validar_revisor.py` (subcomandos `hoja <informes> <hoja.csv>` y `precision <hoja.csv> [resultado.json]`), las pruebas en `tests/`, y añadirlo a `docs/producto/GUIA_DE_USO.md` y a la tarea A11.
