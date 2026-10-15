# Zonas de las etiquetas de corte medidas en los PDF (E-092)

La API de Inventor no da la posición de las etiquetas de las líneas de corte («A / .B4»). El control reservaba una caja de ±1,7 × ±1,1 cm centrada en cada extremo de la línea, que casi no se superpone con la etiqueta real. E-092 la sustituye por las zonas medidas en 232 extremos de los PDF de Inventor 2027 (`Planos.Geometria.EtiquetaCorte`): del lado de la vista en corte, o del que pone Inventor por defecto (derecha o abajo), sin los márgenes de la fuente.

Es un cambio del instrumento de medida (el control, que también usa el revisor con planos de clientes) y de la generación, así que se evaluó en tres partes (2026-10-15, Inventor 2027.1, modo producto, mismas semillas).

## 1. Instrumento: los 280 planos de referencia revisados con el control actual y con el nuevo

| Familia | Planos | Legibilidad antes → después | Errores | Planos con error | Mejor / igual / peor |
|---|---|---|---|---|---|
| BRI | 50 | 98.6 → 98.6 | 5 → 5 | 3 → 3 | 0 / 50 / 0 |
| CAS | 20 | 99.9 → 99.9 | 0 → 0 | 0 → 0 | 0 / 20 / 0 |
| EJE | 50 | 98.9 → 98.3 | 3 → 6 | 2 → 5 | 0 / 47 / 3 |
| ESC | 40 | 99.7 → 99.7 | 0 → 0 | 0 → 0 | 0 / 40 / 0 |
| PLA | 80 | 99.6 → 99.2 | 3 → 6 | 3 → 6 | 3 / 71 / 6 |
| PLG | 40 | 99.3 → 99.3 | 1 → 1 | 1 → 1 | 0 / 40 / 0 |
| **Total** | 280 | 99.3 → 99.1 | 12 → 18 | 9 → 15 | 3 / 268 / 9 |

Verdad, medida en los PDF con `experiments/pendiente/herramientas/evaluar_modelo_etiquetas.py`: 16 planos tienen algo sobre una etiqueta real, 3 con texto de cota y 13 con línea.

| | Control actual | Control nuevo |
|---|---|---|
| Planos reales detectados | 0 de 16 | 9 de 16 |
| Falsas alarmas | 3 (PLA-S-0050, 0059, 0068) | 0 |

Los 7 que el nuevo no ve:
- 4 ejes: entra en la etiqueta la prolongación de la auxiliar por encima de la línea de cota, que el `Medidor` no modela;
- 3 placas: son directrices de notas, que esta regla no mide.

Los errores «nuevos» de la tabla son defectos reales que antes no se veían.

## 2. Revisor: evaluación de defectos inyectados de E-078

Igual con los dos controles: 344 de 353 detectados (97 %), 0 falsas alarmas en los 60 planos limpios.

## 3. Generación: E-091 frente a E-091 + E-092, los dos lotes medidos con el control nuevo

| Familia | Planos | Legibilidad antes → después | Errores | Planos con error | Mejor / igual / peor |
|---|---|---|---|---|---|
| BRI | 50 | 99.6 → 99.6 | 0 → 0 | 0 → 0 | 0 / 50 / 0 |
| CAS | 20 | 99.9 → 99.9 | 0 → 0 | 0 → 0 | 0 / 20 / 0 |
| EJE | 50 | 98.3 → 99.2 | 6 → 3 | 5 → 2 | 9 / 41 / 0 |
| ESC | 40 | 99.7 → 99.7 | 0 → 0 | 0 → 0 | 0 / 40 / 0 |
| PLA | 80 | 99.2 → 99.2 | 6 → 6 | 6 → 6 | 0 / 80 / 0 |
| PLG | 40 | 99.3 → 99.3 | 1 → 1 | 1 → 1 | 0 / 40 / 0 |
| **Total** | 280 | 99.2 → 99.4 | 13 → 10 | 12 → 9 | 9 / 271 / 0 |

- Los 3 ejes con un texto sobre la etiqueta (EJE-S-0014, 0026 y 0032) quedan limpios. Las 6 placas con una auxiliar sobre ella siguen igual: la auxiliar va fijada al taladro y mover el texto no la aparta.
- En la salida nueva, la verdad del PDF baja de 16 a 13 planos con algo sobre una etiqueta.
- Revisados a ojo:
  - EJE-S-0014: el «185» ya no pisa la etiqueta, pero queda pegado a ella; mejor que antes, aunque no ideal.
  - EJE-S-0002: el «4» del chavetero sube de encima del contorno de la sección a su sitio, bajo el extremo de la línea de corte.

**Decisión:** adoptado (ningún plano peor; el control deja de dar falsas alarmas y ve defectos reales).

**Pendiente:** margen para los textos junto a las etiquetas (el caso de EJE-S-0014); la prolongación de las auxiliares en el `Medidor`; las directrices de notas sobre etiquetas; las etiquetas de vista («A-A») como obstáculo, porque la API da su caja.
