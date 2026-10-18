# Caja medida de los símbolos de rugosidad y etiquetas de vista (E-093)

La API de Inventor no da la caja de un símbolo de rugosidad, y el control usaba una aproximada respecto a su posición (de −0,1 a +1,6 cm en x y de −0,1 a +0,7 en y). Las etiquetas de vista («A-A») no estaban entre los obstáculos. E-093 cambia tres cosas:
- mide la caja del símbolo en los 447 símbolos de los 280 planos de referencia, cruzando su posición de la API con el PDF (`Planos.Geometria.SimboloRugosidad`). Normal: texto de +1,06 a +2,36 cm en x y de +0,80 a +1,06 en y. Girado 180° si se apoya en la superficie bajo una arista inferior;
- añade las etiquetas de vista con la caja que da la API;
- añade al control el error `sobre-etiqueta`: una nota o un símbolo, o su directriz, sobre una etiqueta de vista.

Evaluado como E-092 (2026-10-16 y 18, Inventor 2027.1, modo producto, mismas semillas).

## 1. Instrumento: la referencia (`output/ab/e092c`) revisada con el control de E-092 y con el de E-093

| Familia | Planos | Legibilidad antes → después | Errores | Planos con error | Mejor / igual / peor |
|---|---|---|---|---|---|
| BRI | 50 | 99.6 → 99.6 | 0 → 0 | 0 → 0 | 0 / 50 / 0 |
| CAS | 20 | 99.9 → 92.4 | 0 → 15 | 0 → 11 | 0 / 9 / 11 |
| EJE | 50 | 99.2 → 97.2 | 3 → 13 | 2 → 13 | 1 / 38 / 11 |
| ESC | 40 | 99.7 → 99.7 | 0 → 0 | 0 → 0 | 0 / 40 / 0 |
| PLA | 80 | 99.2 → 98.7 | 6 → 10 | 6 → 8 | 0 / 78 / 2 |
| PLG | 40 | 99.3 → 99.3 | 1 → 1 | 1 → 1 | 0 / 40 / 0 |
| **Total** | 280 | 99.4 → 98.4 | 10 → 39 | 9 → 33 | 1 / 255 / 24 |

Verdad del PDF: 26 planos.
- 9 casquillos con el símbolo del agujero sobre «A-A».
- 19 planos con un texto sobre un símbolo, en su mayoría la tolerancia «−0,011» del Ø h6 sobre el símbolo girado bajo la silueta del eje.

El control nuevo marca 25 planos nuevos, y 23 son reales (92 %). Los 2 falsos (CAS-S-0018 y EJE-S-0047) vienen de la línea reconstruida de una cota y de la caja rectangular del símbolo. No ve PLG-S-0015, donde una etiqueta de la tabla de taladros pisa el símbolo, porque no es una cota.

El control de E-092 no veía ninguno de los 26 casos y daba una falsa alarma en EJE-S-0047. Contra la verdad de líneas y textos sobre el texto «Ra», la caja aproximada acertaba 8 de 18 y la medida, los 18.

## 2. Revisor: evaluación de defectos inyectados de E-078

Igual: 344 de 353 (97 %), 0 falsas alarmas en las categorías que mide la evaluación. En los 60 planos limpios, el control ve errores reales de legibilidad en 9, frente a 3: son las mismas piezas y casos que la verdad del PDF.

## 3. Generación: E-092 frente a E-093, los dos lotes medidos con el control de E-093

| Familia | Planos | Legibilidad antes → después | Errores | Planos con error | Mejor / igual / peor |
|---|---|---|---|---|---|
| BRI | 50 | 99.6 → 99.6 | 0 → 0 | 0 → 0 | 0 / 50 / 0 |
| CAS | 20 | 92.4 → 99.9 | 15 → 0 | 11 → 0 | 11 / 9 / 0 |
| EJE | 50 | 97.2 → 99.8 | 13 → 0 | 13 → 0 | 13 / 37 / 0 |
| ESC | 40 | 99.7 → 99.7 | 0 → 0 | 0 → 0 | 0 / 40 / 0 |
| PLA | 80 | 98.7 → 99.2 | 10 → 6 | 8 → 6 | 2 / 78 / 0 |
| PLG | 40 | 99.3 → 99.3 | 1 → 1 | 1 → 1 | 0 / 40 / 0 |
| **Total** | 280 | 98.4 → 99.5 | 39 → 7 | 33 → 7 | 26 / 254 / 0 |

Verdad del PDF en la salida nueva:
- etiquetas de vista pisadas: de 9 a 0;
- planos con un texto sobre un símbolo: de 19 a 2. Quedan la tolerancia de EJE-S-0046 y la etiqueta «A3» de PLG-S-0015.

Revisados a ojo:
- CAS-S-0015: el símbolo sale de encima de «A-A» y la tolerancia del Ø10 H7 se lee entera;
- EJE-S-0004: la tolerancia del Ø h6 ya no tapa el símbolo. Su línea de cota, prolongada hasta el texto exterior, roza el final de «Ra 0,8». El `Medidor` no modela esa prolongación (queda para E-094).

**Rendimiento.** Revisar 50 ejes en la misma sesión de Inventor: con el control de E-092, 157 s; con el de E-093, 149 y 171 s. No hay pérdida.

**Decisión:** adoptado (ningún plano peor; el instrumento ve defectos reales que antes no veía).
