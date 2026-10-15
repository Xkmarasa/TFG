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

**Problema.** La API no da la posición de las etiquetas de las líneas de corte («A / .B4»), y el control reservaba una caja de ±1,7 × ±1,1 cm centrada en cada extremo. Medido en los PDF de las 280 piezas, con 232 extremos, esa caja casi no se superpone con la etiqueta real. Así salen las dos clases de error:
- **Falsas alarmas:** 3 placas (PLA-S-0050, 0059 y 0068) tienen error «una línea de cota pasa sobre una nota o símbolo» por una auxiliar que pasa junto al extremo, donde no hay etiqueta.
- **Defectos que no se ven:** en 3 ejes (EJE-S-0014, 0026 y 0032) un texto de la serie de longitudes («185», «140», «275») está ENCIMA de la etiqueta real y el control no lo detecta. Se ve en el PDF: «A / .C4185».

**Medida.** La etiqueta va del lado de la vista en corte, centrada junto a la flecha, que está a 0,55 cm del extremo hacia dentro:
- con la línea vertical (bridas, casquillos y ejes: 190 extremos), de 1,0 a 3,3 cm de la línea y desde el extremo hasta 1 cm hacia dentro;
- con la horizontal (placas y casquillos: 42), de 1,0 a 1,8 cm de la línea y de 0,7 cm por fuera a 1,65 cm por dentro.

**Cambio.**
- `Planos.Geometria.EtiquetaCorte.Cajas` pone esas zonas, más una caja pequeña para la flecha, del lado de la vista en corte; si el lado no está claro, en los dos.
- `Pipeline.EtiquetasDeCorte` la usa con el centro de la vista en corte hija. Mejora posible: emparejar cada línea con su corte por `SectionDrawingView.SectionLineSketch`, en vez de tomar el primer corte de la vista padre.
- Prueba nueva en `SyntheticGen.Tests` con las etiquetas medidas de PLA-S-0059 y BRI-S-0009 (37/37).

**Evaluación preparada** (`output/ab/cola_e092.sh`, pasos 2 a 4, con E-091b debajo; parada antes de empezar). **Falta.** Es un cambio del instrumento de medida, y el revisor lo usa también con planos de clientes:
1. **El instrumento:** revisar `output/ab/base_e090` con `--revisar`, con el control de `HEAD` y con el del parche (`comparar_revisiones.py`). Comprobar con `verdad_etiquetas.py` que desaparecen las 3 falsas alarmas y aparecen los 3 ejes.
2. **La generación:** A/B de las 280 piezas, midiendo los dos lotes con el control NUEVO (`--revisar` + `comparar_revisiones.py`). Comprobar con `verdad_etiquetas.py` que ninguna etiqueta queda con un texto encima.
3. Con el revisor: volver a pasar la evaluación de defectos inyectados (E-078) para confirmar que no aparecen falsas alarmas.
4. Si todo va bien: adoptarlo, con su entrada en la bitácora y la actualización de los criterios de acotación (tabla R-G3) y de los capítulos 5 y 6.

## Hechos

- **E-085, hoja de validación del revisor con planos reales:** adoptada el 2026-10-14 (`src/drawing_ai/revision/validacion.py`, `scripts/revision/validar_revisor.py`).
- **E-086, segunda pasada de la reparación:** adoptada el 2026-10-14 tras el A/B de 280 planos en modo producto (2 mejor, 278 igual, 0 peor; `experiments/colocacion/AB_reparacion_segunda_pasada.md`).
- **E-090, símbolos apoyados en la superficie atravesados:** adoptado el 2026-10-14 (5 mejor, 275 igual, 0 peor; `experiments/colocacion/AB_simbolos_atravesados.md`).
- **E-091, símbolos con directriz atravesados:** adoptado el 2026-10-15 (3 mejor, 277 igual, 0 peor; `experiments/colocacion/AB_simbolos_con_directriz.md`). Su primera versión movía también el símbolo rozado por un texto y empeoraba CAS-S-0015 (sobre la etiqueta «A-A»); idea para después (E-093): las etiquetas de vista como obstáculo, porque la API da su caja (`DrawingView.Label.RangeBox`).
