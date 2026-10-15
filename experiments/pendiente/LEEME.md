# Cambios pendientes de validar

Cambios que no están en el código hasta pasar su prueba (CLAUDE.md: cambios en el generador, con A/B con las mismas semillas y el mismo control). Para aplicar uno: `git apply experiments/pendiente/<parche>.patch`. El de abajo se aplica sobre `HEAD` (que ya lleva E-091).

Herramientas (`herramientas/`):

- `ab.sh <bin> <salida>`: el lote de las 280 piezas en modo producto, por familias.
- `comparar_ab.py <antes> <después>`: tabla del A/B a partir de los `pieza.json`.
- `comparar_revisiones.py <rev_antes> <rev_después>`: lo mismo con las revisiones (`--revisar`), para medir dos lotes con el MISMO control.
- `medir_etiquetas.py` y `verdad_etiquetas.py`: medida de las etiquetas de corte en los PDF. Usan PyMuPDF, así que son solo de investigación y no entran en el producto.

Referencia guardada (fuera de git): `output/ab/base_e090`, las 280 piezas generadas con el código de `HEAD` (E-090). Sirve como «antes» de los dos A/B sin regenerarlo.

**Para seguir (fuera de git, en `output/ab`):**
- Compilaciones ya hechas: `bin_head` (HEAD), `bin_e091b` (HEAD + E-091) y `bin_e092b` (HEAD + E-091 + E-092).
- Cola completa, unas 3 h 40 min con Inventor libre, desde la raíz del repositorio y con el bash de **Git**: `bash output/ab/cola_e092.sh > output/ab/cola_e092.log 2>&1`. Antes, borrar `output/ab/e091b` si quedó a medias.
  - Desde PowerShell, `bash` es el de WSL: el 2026-10-15 la cola terminó en 2 minutos sin generar nada («cygpath: command not found», «The path is empty»). Hay que usar `& "C:\Program Files\Git\bin\bash.exe" output/ab/cola_e092.sh > output/ab/cola_e092.log 2>&1`.
  - Los scripts ya no dependen de `cygpath`.
  - Relanzada el 2026-10-15 a las 18:05.
- `output/ab/e091` es el primer A/B de E-091, el de antes de la corrección; sirve solo de consulta.
- Si se recompila desde los parches, aplicar E-091 y E-092 en ese orden y copiar las compilaciones como arriba.

## E-092: zonas de las etiquetas de corte medidas (`E-092_etiquetas_de_corte.patch`)

**Problema.** La API no da la posición de las etiquetas de las líneas de corte («A / .B4»; solo da la de las etiquetas de vista). El control reservaba una caja de ±1,7 × ±1,1 cm centrada en cada extremo de la línea, que casi no se superpone con la etiqueta real. La verdad medida en los PDF de las 280 piezas de referencia (líneas de cota de 0,72 pt y textos) es esta:
- **16 planos con algo sobre una etiqueta real:** en 3 ejes (EJE-S-0014, 0026 y 0032) un texto de la serie de longitudes («A / .C4185»), y en 13 planos (4 ejes y 9 placas, p. ej. PLA-S-0025) una línea de cota que la cruza. El control actual no ve ninguno.
- **3 falsas alarmas** del control actual en placas (PLA-S-0050, 0059 y 0068): la auxiliar pasa junto al extremo, donde no hay etiqueta.

**Medida** (232 extremos, `herramientas/medir_etiquetas.py`): la etiqueta va junto a la flecha, que está a 0,55 cm del extremo hacia dentro.
- Línea vertical (190 extremos): siempre a la derecha, de 1,0 a 3,3 cm de la línea.
- Línea horizontal (42): siempre debajo, de 1,0 a 1,8 cm de la línea.

**Primer modelo, descartado (2026-10-15).** Reservaba los dos lados cuando la vista en corte no quedaba claramente a uno (los ejes), con márgenes generosos y una caja para la flecha. Revisando la referencia con `--revisar`, añadía 88 errores en 45 planos: muchas falsas alarmas. Además, la «verdad» de entonces buscaba las líneas con el grosor equivocado (0,54 pt), así que solo veía los 3 textos.

**Modelo ajustado** (`Planos.Geometria.EtiquetaCorte.Cajas`):
- el lado de la vista en corte si queda claramente a uno; si no, el que pone Inventor por defecto (derecha o abajo);
- cajas sin los márgenes de la fuente y sin la caja de la flecha.

Evaluado sin Inventor sobre la geometría de los PDF (`herramientas/evaluar_modelo_etiquetas.py output/ab/base_e090`), marca exactamente los 16 planos reales: 0 de más y 0 que se escapen. La prueba de `SyntheticGen.Tests` usa las etiquetas medidas de PLA-S-0059 y BRI-S-0009 (37/37).

**Paso 1, instrumento: hecho** (`output/ab/instrumento_e092c.md`). Revisando la referencia con `--revisar` y el control ajustado, el control:
- marca 9 planos nuevos, todos reales: los 3 ejes con texto sobre la etiqueta y 6 placas con una línea de cota sobre ella;
- quita las 3 falsas alarmas de PLA-S-0050, 0059 y 0068;
- no marca nada que no exista. El actual no veía ninguno de los 16.

Se le escapan 7 de los 16 casos que da el PDF:
- **4 ejes** (EJE-S-0010, 0024, 0030 y 0043): lo que entra en la etiqueta es la prolongación de la auxiliar por encima de la línea de cota (unos 3 mm), que el `Medidor` no dibuja, porque modela la auxiliar solo hasta la línea de cota. Es un hueco del modelo de cotas en general (posible E-094: la prolongación en `FormaCota.Lineal`).
- **3 placas** (PLA-S-0020, 0023 y 0054): son directrices de notas, que esta regla del control no mide.

**Evaluación en marcha** (`output/ab/cola_e092c.sh`, desde el 2026-10-15 a las 19:49; registro en `output/ab/cola_e092c.log`):
1. **Instrumento:** `comparar_revisiones.py output/ab/rev/base_head output/ab/rev/base_e092c`. Deben aparecer los 16 planos y desaparecer las 3 falsas alarmas.
2. **Revisor:** `scripts/revision/evaluar_revisor.py` con `output/ab/rev/v8_limpios_X` y `v8_defectos_X;v8_doc_X` (con `output/v8/defectos/defectos.json;output/v8/defectos_doc/defectos.json`), para X = `head` y `e092c`. No debe bajar la detección ni aparecer falsas alarmas.
3. **Generación:** `comparar_revisiones.py output/ab/rev/e091b_e092c output/ab/rev/e092c_e092c`, los dos lotes medidos con el control nuevo. Además, `evaluar_modelo_etiquetas.py output/ab/e092c` debe dar 0 planos con algo sobre una etiqueta.
4. Si todo va bien: adoptarlo, con su entrada en la bitácora y la actualización de los criterios (tabla R-G3), de los capítulos 5 y 6 y del revisor (V8) en ESTADO. Después, recompilar el producto y pasar `Probar-Producto.ps1`.

## Hechos

- **E-085, hoja de validación del revisor con planos reales:** adoptada el 2026-10-14 (`src/drawing_ai/revision/validacion.py`, `scripts/revision/validar_revisor.py`).
- **E-086, segunda pasada de la reparación:** adoptada el 2026-10-14 tras el A/B de 280 planos en modo producto (2 mejor, 278 igual, 0 peor; `experiments/colocacion/AB_reparacion_segunda_pasada.md`).
- **E-090, símbolos apoyados en la superficie atravesados:** adoptado el 2026-10-14 (5 mejor, 275 igual, 0 peor; `experiments/colocacion/AB_simbolos_atravesados.md`).
- **E-091, símbolos con directriz atravesados:** adoptado el 2026-10-15 (3 mejor, 277 igual, 0 peor; `experiments/colocacion/AB_simbolos_con_directriz.md`). Su primera versión movía también el símbolo rozado por un texto y empeoraba CAS-S-0015 (sobre la etiqueta «A-A»); idea para después (E-093): las etiquetas de vista como obstáculo, porque la API da su caja (`DrawingView.Label.RangeBox`).
