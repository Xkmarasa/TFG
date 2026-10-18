# Cambios pendientes de validar

Cambios que no están en el código hasta pasar su prueba (CLAUDE.md: cambios en el generador, con A/B con las mismas semillas y el mismo control). Para aplicar uno: `git apply experiments/pendiente/<parche>.patch`. 

Herramientas (`herramientas/`):

- `ab.sh <bin> <salida>`: el lote de las 280 piezas en modo producto, por familias.
- `comparar_ab.py <antes> <después>`: tabla del A/B a partir de los `pieza.json`.
- `comparar_revisiones.py <rev_antes> <rev_después>`: lo mismo con las revisiones (`--revisar`), para medir dos lotes con el MISMO control.
- `medir_etiquetas.py` y `verdad_etiquetas.py`: medida de las etiquetas de corte en los PDF. Usan PyMuPDF, así que son solo de investigación y no entran en el producto.

- `evaluar_modelo_etiquetas.py`: evalúa un modelo de zonas de etiquetas contra la geometría de los PDF, sin Inventor (E-092).
- `posiciones_simbolos.ps1`, `medir_simbolos.py`, `evaluar_modelo_simbolos.py` (`--lista`, los símbolos pisados) y `verdad_textos_sobre_simbolos.py`: la verdad del PDF de los símbolos de rugosidad (E-093, E-094). Las posiciones salen de la API, con Inventor.
- `exportar_pdf.ps1 -Salida <carpeta> <plano.idw> …`: el PDF de planos que no lo traen (p. ej., `output/v8/limpios`), para medir su verdad (E-094).

**Cómo lanzar un A/B:**
- Con Inventor abierto y libre, desde la raíz del repositorio y con el bash de **Git**. Desde PowerShell, `bash` es el de WSL y no sirve; hay que usar `& "C:\Program Files\Git\bin\bash.exe" <script>`.
- Copiar antes la compilación a `output/ab/bin_<nombre>`.
- La referencia «antes» del próximo cambio es `output/ab/e094c`, fuera de git: las 280 piezas con el código de E-094, que sigue igual salvo en las bridas (E-101: `output/ab/e101`). Sus revisiones con el control actual están en `output/ab/rev/e094c_e094c` y `output/ab/rev/e101_e101`.
- Si el cambio toca el control, hay que medir los dos lotes con el MISMO control: `--revisar` + `comparar_revisiones.py`.

## E-100: evidencias de estilo de las vistas en corte (`E-100_estilo_vistas_en_corte.patch`, no adoptado)

El extractor de estilo no lee ninguna cota lineal de una vista en corte: toma su vista de `PointOnSheet`, que falla en ellas. El parche toma los anclajes de las auxiliares dibujadas, como el `Medidor`. Resultados en `experiments/estilo/E-100_vistas_en_corte.md`:
- lee 2,3 veces más cotas;
- aprende bien el lado horizontal del perfil de ejemplo, que antes salía mal;
- pero el revisor pasa de 0 a 13 falsas desviaciones de estilo en los 60 planos limpios, y de 12 a 9 defectos de «primera fila» detectados.

La causa está en los planos del generador: no tienen un único estilo. La serie de longitudes de un eje empieza más lejos que las demás, y los espesores de una brida, más cerca. Para adoptarlo:
- unificar la primera fila y el paso del generador, o comparar cada serie con las de su mismo tipo de vista;
- probarlo con planos humanos.

## E-103: rebaje de centrado del agujero en las bridas leídas (`E-103_rebaje_agujero_brida.patch`, sin validar)

La brida del husillo de Precious Plastic tiene el agujero Ø55 y un rebaje de centrado Ø80 × 2 mm en la cara de apoyo. El parche añade:
- la lectura del rebaje (dos Ø interiores, el mayor solo en la cara de apoyo);
- el volumen del rebaje en la detección;
- las intenciones R1 (Ø) y R2 (profundidad, primera fila de la serie de espesores), regla R-B8;
- su dibujo en el corte.

El lector reconoce el rebaje, pero esa brida tampoco encaja por otra razón: tiene 14 taladros en dos circunferencias, y la familia admite una. Sin ninguna pieza real ni sintética con rebaje, el dibujo queda sin probar. Se retomará cuando lo pida la pieza de un piloto, añadiendo el rebaje a las bridas sintéticas para validarlo con la verdad exacta.

## Hechos

- **E-085, hoja de validación del revisor con planos reales:** adoptada el 2026-10-14 (`src/drawing_ai/revision/validacion.py`, `scripts/revision/validar_revisor.py`).
- **E-086, segunda pasada de la reparación:** adoptada el 2026-10-14 tras el A/B de 280 planos en modo producto (2 mejor, 278 igual, 0 peor; `experiments/colocacion/AB_reparacion_segunda_pasada.md`).
- **E-090, símbolos apoyados en la superficie atravesados:** adoptado el 2026-10-14 (5 mejor, 275 igual, 0 peor; `experiments/colocacion/AB_simbolos_atravesados.md`).
- **E-091, símbolos con directriz atravesados:** adoptado el 2026-10-15 (3 mejor, 277 igual, 0 peor; `experiments/colocacion/AB_simbolos_con_directriz.md`). Su primera versión movía también el símbolo rozado por un texto y empeoraba CAS-S-0015 (sobre la etiqueta «A-A»); idea para después (E-093): las etiquetas de vista como obstáculo, porque la API da su caja (`DrawingView.Label.RangeBox`).
- **E-092, zonas de las etiquetas de corte medidas en los PDF:** adoptado el 2026-10-15 (`experiments/colocacion/AB_etiquetas_de_corte.md`). Su primer modelo, que reservaba los dos lados, se descartó por dar muchas falsas alarmas.
- **E-093, caja medida de los símbolos de rugosidad y etiquetas de vista:** adoptado el 2026-10-18 (`experiments/colocacion/AB_simbolos_y_etiquetas_de_vista.md`). Sus intentos descartados: una primera verdad que cruzaba las cajas de las líneas, en lugar de las líneas; una caja estimada del símbolo entero, y la recolocación de notas, que no tenía casos reales.
- **E-094, prolongación de las auxiliares y de la línea de cota hasta su texto:** adoptado el 2026-10-18 (12 ejes mejor, 268 igual, 0 peor; `experiments/colocacion/AB_prolongacion_de_lineas.md`). Se descartaron dos intentos: usar las líneas largas también entre cotas, que daba falsas alarmas, y la primera generación, que dejaba el texto del Ø h6 sobre la silueta en 7 ejes.
- **E-097, plantilla de la instalación y varias versiones de Inventor:** adoptado el 2026-10-18 (280 iguales con las mismas semillas).
- **E-098, V3: el lado de las series del perfil en bridas, casquillos y escuadras:** adoptado el 2026-10-18 (por defecto, 280 iguales; con el perfil de los lados, 4 mejor y 0 peor en 110; `experiments/perfil_estilo/AB_lados_todas_familias.md`). Tres intentos descartados, en bridas y casquillos.
- **E-101, la serie de espesores de la brida sobre el borde real del corte:** adoptado el 2026-10-18 (29 bridas arregladas, 0 peor; `experiments/colocacion/AB_espesores_brida.md`).
- **E-102, chaflán de la boca del agujero en las bridas leídas:** adoptado el 2026-10-18 (las 50 bridas sintéticas iguales y con lectura exacta; 3 bridas reales más reconocidas por completo; `experiments/lectura/chaflan_agujero_bridas.md`).
