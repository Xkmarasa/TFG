# Cambios pendientes de validar

Cambios que no están en el código hasta pasar su prueba (CLAUDE.md: cambios en el generador, con A/B con las mismas semillas y el mismo control). Para aplicar uno: `git apply experiments/pendiente/<parche>.patch`. 

Herramientas (`herramientas/`):

- `ab.sh <bin> <salida>`: el lote de las 280 piezas en modo producto, por familias.
- `comparar_ab.py <antes> <después>`: tabla del A/B a partir de los `pieza.json`.
- `comparar_revisiones.py <rev_antes> <rev_después>`: lo mismo con las revisiones (`--revisar`), para medir dos lotes con el MISMO control.
- `medir_etiquetas.py` y `verdad_etiquetas.py`: medida de las etiquetas de corte en los PDF. Usan PyMuPDF, así que son solo de investigación y no entran en el producto.

- `evaluar_modelo_etiquetas.py`: evalúa un modelo de zonas de etiquetas contra la geometría de los PDF, sin Inventor (E-092).

**Cómo lanzar un A/B:**
- Con Inventor abierto y libre, desde la raíz del repositorio y con el bash de **Git**. Desde PowerShell, `bash` es el de WSL y no sirve; hay que usar `& "C:\Program Files\Git\bin\bash.exe" <script>`.
- Copiar antes la compilación a `output/ab/bin_<nombre>`.
- La referencia «antes» del próximo cambio es `output/ab/e093`, fuera de git: las 280 piezas con el código actual (E-093). Sus revisiones con el control actual están en `output/ab/rev/e093_e093`.
- Si el cambio toca el control, hay que medir los dos lotes con el MISMO control: `--revisar` + `comparar_revisiones.py`.

## E-094: prolongación de las auxiliares y de la línea de cota hasta su texto (`E-094_prolongacion_de_lineas.patch`)

**Problema.** El `Medidor` dibuja cada cota lineal con sus auxiliares solo hasta la línea de cota, y la línea de cota solo entre las auxiliares. En el PDF de Inventor hay dos cosas más:
- las auxiliares pasan la línea de cota 0,30–0,32 cm, la mediana en los 280 planos;
- con el texto fuera de las auxiliares, la línea de cota llega hasta el extremo del texto.

Por eso el control no veía dos tipos de defecto, comprobados con la verdad del PDF de la referencia `output/ab/e093`:
- 4 ejes (EJE-S-0010, 0024, 0030 y 0043) con la prolongación de una auxiliar sobre la etiqueta de corte (`evaluar_modelo_etiquetas.py`);
- 14 ejes con la línea del Ø h6, que llega a su texto bajo la pieza, sobre el texto del símbolo girado (`evaluar_modelo_simbolos.py`).

**Primer intento, descartado.** Las líneas largas se usaban en todas las comprobaciones. Revisando la referencia, el control añadía 32 errores, incluidos 15 «el texto de una cota queda sobre una línea de otra», sobre todo en placas, y avisos de cruce en 10 bridas. Contra el PDF, 14 de esos 15 textos no los cruza ninguna línea: el `Medidor` mide los textos de cota con la caja de Inventor, que incluye los márgenes de la fuente, y con los 3 mm de prolongación toca textos que en el dibujo quedan separados.

**Cambio adoptado en el parche.**
- `FormaCota.Lineal` admite la caja del texto y la prolongación (`FormaCota.ProlongacionAuxiliarCm` = 0,30).
- `LectorHoja.LineasDe` da las líneas «cortas» (como antes) y las «largas» (como las dibuja Inventor).
- El `Medidor` usa las largas solo contra las anotaciones (etiquetas, símbolos y notas) y las cortas entre cotas.
- Prueba nueva en `SyntheticGen.Tests` (39/39).

**Paso 1, instrumento: hecho** (`output/ab/instrumento_e094.md`). Revisando la referencia `output/ab/e093`, el control añade 17 errores, todos en ejes y del tipo «línea de cota sobre una etiqueta o un símbolo». No cambia nada más: ni las placas, ni las bridas, ni los avisos de cruce.
- Los 17 son reales: la verdad del PDF da 18 ejes, 4 con la prolongación sobre la etiqueta de corte y 14 con la línea del Ø h6 sobre el símbolo.
- Se escapa EJE-S-0046.

**Evaluación en marcha, pasos 2 y 3** (`output/ab/cola_e094.sh`, desde el 2026-10-18 a las 16:10; registro en `output/ab/cola_e094.log`):
1. **Revisor:** `evaluar_revisor.py` con `output/ab/rev/v8_*_e094` frente a `v8_*_e093`.
2. **Generación:** `comparar_revisiones.py output/ab/rev/e093_e094 output/ab/rev/e094_e094`, más la verdad del PDF de `output/ab/e094` (para los símbolos, sus posiciones con `posiciones_simbolos.ps1`).
3. Revisar a ojo los planos que cambian, y adoptarlo o descartarlo.

## Hechos

- **E-085, hoja de validación del revisor con planos reales:** adoptada el 2026-10-14 (`src/drawing_ai/revision/validacion.py`, `scripts/revision/validar_revisor.py`).
- **E-086, segunda pasada de la reparación:** adoptada el 2026-10-14 tras el A/B de 280 planos en modo producto (2 mejor, 278 igual, 0 peor; `experiments/colocacion/AB_reparacion_segunda_pasada.md`).
- **E-090, símbolos apoyados en la superficie atravesados:** adoptado el 2026-10-14 (5 mejor, 275 igual, 0 peor; `experiments/colocacion/AB_simbolos_atravesados.md`).
- **E-091, símbolos con directriz atravesados:** adoptado el 2026-10-15 (3 mejor, 277 igual, 0 peor; `experiments/colocacion/AB_simbolos_con_directriz.md`). Su primera versión movía también el símbolo rozado por un texto y empeoraba CAS-S-0015 (sobre la etiqueta «A-A»); idea para después (E-093): las etiquetas de vista como obstáculo, porque la API da su caja (`DrawingView.Label.RangeBox`).
- **E-092, zonas de las etiquetas de corte medidas en los PDF:** adoptado el 2026-10-15 (`experiments/colocacion/AB_etiquetas_de_corte.md`). Su primer modelo, que reservaba los dos lados, se descartó por dar muchas falsas alarmas.
- **E-093, caja medida de los símbolos de rugosidad y etiquetas de vista:** adoptado el 2026-10-18 (`experiments/colocacion/AB_simbolos_y_etiquetas_de_vista.md`). Sus intentos descartados: una primera verdad que cruzaba las cajas de las líneas, en lugar de las líneas; una caja estimada del símbolo entero, y la recolocación de notas, que no tenía casos reales.
