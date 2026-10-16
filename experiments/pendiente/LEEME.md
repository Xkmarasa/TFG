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
- La referencia «antes» del próximo cambio es `output/ab/e092c`, fuera de git: las 280 piezas con el código actual (E-091 y E-092). Sus revisiones con el control actual están en `output/ab/rev/e092c_e092c`.
- Si el cambio toca el control, hay que medir los dos lotes con el MISMO control: `--revisar` + `comparar_revisiones.py`.

## E-093: caja medida de los símbolos de rugosidad y etiquetas de vista (`E-093_simbolos_y_etiquetas_de_vista.patch`)

**Problema 1, la caja del símbolo.** La API no da la caja de un símbolo de rugosidad, y el control usaba una aproximada respecto a su posición: de −0,1 a +1,6 cm en x y de −0,1 a +0,7 en y.
- Medido en los 447 símbolos de los 280 planos de referencia (`posiciones_simbolos.ps1` con la API + `medir_simbolos.py` con los PDF), el texto va de +1,06 a +2,36 cm en x y de +0,80 a +1,06 en y.
- Está girado 180° solo cuando el símbolo se apoya en la superficie bajo una arista inferior (el asiento h6 de los ejes, 18 símbolos): de −2,52 a −1,22 en x y de −1,07 a −0,81 en y.
- Contra la verdad del PDF (`evaluar_modelo_simbolos.py`), la caja de antes acierta 8 de los 18 símbolos con algo encima y se le escapan 10. La medida acierta los 18, sin ninguno de más.

**Problema 2, las etiquetas de vista («A-A»).** No estaban entre los obstáculos ni entre las anotaciones. Con la verdad del PDF (`verdad_etiquetas_vista.py`, cruzando cada línea como segmento):
- 9 casquillos tienen el símbolo «Ra 0,8» del agujero, o su directriz, sobre «A-A»;
- ningún texto ni línea de cota pisa una etiqueta de vista;
- una primera versión de la verdad cruzaba la caja de cada línea con la etiqueta y daba también 8 bridas, que eran falsos cruces.

**Cambio.**
- `Planos.Geometria.SimboloRugosidad`: caja del texto y del símbolo entero; si va girado, se ve en la directriz de longitud nula y en el contorno que tiene encima.
- `Pipeline`: el modelo sustituye a la caja aproximada en los obstáculos (símbolo entero), las anotaciones (texto) y la recolocación de E-090 y E-091.
- Las etiquetas de vista, con su caja de `DrawingView.Label.RangeBox`, entran en los obstáculos y las anotaciones.
- Control: error nuevo `sobre-etiqueta` cuando una nota o un símbolo, o su directriz, pisa una etiqueta de vista. También lo usa el revisor.
- Generación: un símbolo cuya directriz pisa una etiqueta de vista se recoloca, como en E-091.
- Prueba en `SyntheticGen.Tests` con los símbolos medidos de CAS-S-0015 (normal) y EJE-S-0004 (girado): 38/38.
- Prueba rápida: CAS-S-0005, 0010 y 0015 quedan con 0 etiquetas pisadas según el PDF.

**Caja del símbolo entero, medida.** La primera versión la estimaba. Medida en el trazo del PDF de 167 símbolos (`medir_simbolo_entero.py`):
- normal: de −0,37 a +2,40 cm en x y de 0 a +1,38 en y;
- girado: de −2,56 a +0,22 en x y de −1,39 a 0.

**Paso 1, instrumento: hecho** (`output/ab/instrumento_e093.md`). La verdad del PDF son 26 planos:
- 9 con una etiqueta de vista pisada (`verdad_etiquetas_vista.py`);
- 19 con un texto sobre un símbolo (`verdad_textos_sobre_simbolos.py`). Sobre todo la tolerancia «−0,011» del Ø h6, que cae sobre el símbolo girado bajo la silueta del eje.

El control nuevo marca 25 planos nuevos, de los que 23 son reales (92 %):
- las 9 etiquetas y 14 textos sobre un símbolo;
- falsos: CAS-S-0018 (por la línea reconstruida del Ø18) y EJE-S-0047 (la caja rectangular cubre el hueco junto al triángulo);
- no ve PLG-S-0015, donde la etiqueta «A3» de una tabla pisa el símbolo, porque no es una cota.

El control actual no veía ninguno de los 26 y daba una falsa alarma en EJE-S-0047.

**Paso 2, revisor: hecho** (`output/ab/evaluacion_revisor_e093.md`). La detección de defectos inyectados no cambia: 344 de 353 (97 %), y sigue sin falsas alarmas en las categorías que mide la evaluación. En los 60 planos limpios, el control ve errores reales de legibilidad en 9 en lugar de 3. Los 6 nuevos (CAS-S-0003, 0005, 0008 y 0010, EJE-S-0004 y 0007, PLA-S-0005) son las mismas piezas y los mismos casos que da la verdad del PDF en la referencia: tolerancias sobre el símbolo girado, símbolos sobre «A-A» y paréntesis sobre el texto del símbolo. No son falsas alarmas.

**Paso 3, generación: falta.** Se paró el 2026-10-16 a las 13:15 a petición del autor, con 54 de las 280 piezas generadas. Para seguir:
1. Con Inventor abierto y libre, desde la raíz del repositorio y con el bash de Git: `bash output/ab/cola_e093.sh > output/ab/cola_e093.log 2>&1`. Desde PowerShell, `& "C:\Program Files\Git\bin\bash.exe" output/ab/cola_e093.sh > output/ab/cola_e093.log 2>&1`. Borra antes `output/ab/e093`, genera las 280 piezas con `output/ab/bin_e093` (unos 25 minutos) y las revisa con el control nuevo (de 17 a 27 minutos).
2. Comparar con la referencia medida con el mismo control: `python experiments/pendiente/herramientas/comparar_revisiones.py output/ab/rev/e092c_e093 output/ab/rev/e093_e093`.
3. Verdad del PDF en la salida nueva: `verdad_etiquetas_vista.py output/ab/e093` debe dar 0. Para `verdad_textos_sobre_simbolos.py` hacen falta antes las posiciones de sus símbolos: `posiciones_simbolos.ps1 -Carpeta output\ab\e093 -Salida output\ab\simbolos_e093.csv`.
4. Revisar a ojo los planos que cambian, en especial los ejes cuya tolerancia del Ø h6 pisaba el símbolo girado.
5. Si ningún plano empeora: `git apply experiments/pendiente/E-093_simbolos_y_etiquetas_de_vista.patch`, pasar las pruebas (38/38), la entrada E-093 de la bitácora, los criterios (tabla R-G3), los capítulos 5 y 6 de la memoria, ESTADO, recompilar el producto y pasar `Probar-Producto.ps1`.

**Rendimiento.** La revisión de 280 planos tardó 27 minutos con el control nuevo, frente a 11–17 con el anterior. Puede ser el estado de Inventor: la primera pasada con el control nuevo tardó 17. Medirlo con los dos controles en la misma sesión de Inventor antes de adoptarlo, porque «Revisar carpeta» es un botón del producto.

## Hechos

- **E-085, hoja de validación del revisor con planos reales:** adoptada el 2026-10-14 (`src/drawing_ai/revision/validacion.py`, `scripts/revision/validar_revisor.py`).
- **E-086, segunda pasada de la reparación:** adoptada el 2026-10-14 tras el A/B de 280 planos en modo producto (2 mejor, 278 igual, 0 peor; `experiments/colocacion/AB_reparacion_segunda_pasada.md`).
- **E-090, símbolos apoyados en la superficie atravesados:** adoptado el 2026-10-14 (5 mejor, 275 igual, 0 peor; `experiments/colocacion/AB_simbolos_atravesados.md`).
- **E-091, símbolos con directriz atravesados:** adoptado el 2026-10-15 (3 mejor, 277 igual, 0 peor; `experiments/colocacion/AB_simbolos_con_directriz.md`). Su primera versión movía también el símbolo rozado por un texto y empeoraba CAS-S-0015 (sobre la etiqueta «A-A»); idea para después (E-093): las etiquetas de vista como obstáculo, porque la API da su caja (`DrawingView.Label.RangeBox`).
- **E-092, zonas de las etiquetas de corte medidas en los PDF:** adoptado el 2026-10-15 (`experiments/colocacion/AB_etiquetas_de_corte.md`). Su primer modelo, que reservaba los dos lados, se descartó por dar muchas falsas alarmas.
