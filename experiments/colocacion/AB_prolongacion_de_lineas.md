# Prolongación de las auxiliares y de la línea de cota hasta su texto (E-094)

El `Medidor` dibujaba cada cota lineal con sus auxiliares solo hasta la línea de cota, y la línea de cota solo entre las auxiliares. En el PDF de Inventor hay dos tramos más:
- las auxiliares pasan la línea de cota 0,30–0,32 cm (la mediana en los 280 planos);
- con el texto fuera de las auxiliares, la línea de cota llega hasta el extremo del texto.

Por eso el control no veía dos tipos de defecto, comprobados con la verdad del PDF de la referencia `output/ab/e093`:
- 4 ejes con la prolongación de una auxiliar sobre la etiqueta de corte;
- 14 ejes con la línea del Ø h6, que llega a su texto bajo la pieza, sobre el texto del símbolo de rugosidad girado.

**Cambio.**
- `FormaCota.Lineal` admite la caja del texto y la prolongación (`FormaCota.ProlongacionAuxiliarCm` = 0,30).
- `LectorHoja.LineasDe` da las líneas «cortas» (como antes) y las «largas» (como las dibuja Inventor).
- El `Medidor` usa las largas solo contra las anotaciones (etiquetas, símbolos y notas). Entre cotas sigue usando las cortas: con las largas en todas las comprobaciones (primer intento) daba 15 falsos «texto sobre una línea», sobre todo en placas, porque la caja del texto de Inventor incluye los márgenes de la fuente.
- Al reparar, la prolongación sobre el texto de un símbolo que se puede apartar no cuenta. El símbolo se aparta después por su arista (`RecolocarSimbolos`, E-090), ahora con 1 mm de holgura a los lados.

Evaluado como E-093 (2026-10-18, Inventor 2027.1, modo producto, mismas semillas).

## 1. Instrumento: la referencia `output/ab/e093` revisada con el control de E-093 y con el de E-094

| Familia | Planos | Legibilidad antes → después | Errores | Planos con error | Mejor / igual / peor |
|---|---|---|---|---|---|
| BRI | 50 | 99.6 → 99.6 | 0 → 0 | 0 → 0 | 0 / 50 / 0 |
| CAS | 20 | 99.9 → 99.9 | 0 → 0 | 0 → 0 | 0 / 20 / 0 |
| EJE | 50 | 99.8 → 96.4 | 0 → 17 | 0 → 17 | 0 / 33 / 17 |
| ESC | 40 | 99.7 → 99.7 | 0 → 0 | 0 → 0 | 0 / 40 / 0 |
| PLA | 80 | 99.2 → 99.2 | 6 → 6 | 6 → 6 | 0 / 80 / 0 |
| PLG | 40 | 99.3 → 99.3 | 1 → 1 | 1 → 1 | 0 / 40 / 0 |
| **Total** | 280 | 99.5 → 98.9 | 7 → 24 | 7 → 24 | 0 / 263 / 17 |

Los 17 errores nuevos son reales. La verdad del PDF da 18 ejes; se escapa EJE-S-0046. No cambia nada más: ni las placas, ni las bridas, ni los avisos de cruce.

## 2. Revisor: evaluación de defectos inyectados de E-078

Igual: 344 de 353 (97 %), 0 falsas alarmas en las categorías que mide la evaluación. En los 60 planos limpios el control ve errores reales de legibilidad en 10, frente a 9. El nuevo, CAS-S-0003, es real: exportado su PDF (`exportar_pdf.ps1`), una línea de cota y el «)» de la tolerancia pisan «Ra 0,8».

## 3. Generación

**Primer intento, descartado (`output/ab/e094`).** Con el control: 6 mejor, 274 igual, 0 peor. Pero en 7 ejes el error solo cambió de tipo: el texto del Ø h6 se quedaba dentro de la pieza, sobre la silueta, en lugar de debajo con su línea sobre «Ra 0,8». A ojo no es mejor.
- **Causa.** El texto nace dentro de la pieza y la reparación lo saca. Con la prolongación, el sitio de fuera costaba lo mismo que el de dentro, porque su línea pasa por el texto del símbolo, así que no se movía.
- **Segundo intento, también descartado (`output/ab/e094b`).** Se apartaba el símbolo antes de reparar, pero no sirve: el cruce solo aparece cuando la reparación saca el texto.

**Cambio adoptado (`output/ab/e094c`).** Al reparar, esa prolongación no cuenta. Después se aparta el símbolo, con 1 mm de holgura; sin ella, su esquina quedaba sobre la línea de cota. Los dos lotes se miden con el control de E-094 (el de la referencia, revisado con este control: 280 iguales al de E-094).

| Familia | Planos | Legibilidad antes → después | Errores | Planos con error | Mejor / igual / peor |
|---|---|---|---|---|---|
| BRI | 50 | 99.6 → 99.6 | 0 → 0 | 0 → 0 | 0 / 50 / 0 |
| CAS | 20 | 99.9 → 99.9 | 0 → 0 | 0 → 0 | 0 / 20 / 0 |
| EJE | 50 | 96.4 → 98.8 | 17 → 5 | 17 → 5 | 12 / 38 / 0 |
| ESC | 40 | 99.7 → 99.7 | 0 → 0 | 0 → 0 | 0 / 40 / 0 |
| PLA | 80 | 99.2 → 99.2 | 6 → 6 | 6 → 6 | 0 / 80 / 0 |
| PLG | 40 | 99.3 → 99.3 | 1 → 1 | 1 → 1 | 0 / 40 / 0 |
| **Total** | 280 | 98.9 → 99.3 | 24 → 12 | 24 → 12 | 12 / 268 / 0 |

- Solo cambian de sitio los 12 símbolos apartados; todas las cotas quedan en la misma posición que en E-093.
- **Verdad del PDF:**
  - símbolos con algo sobre su texto: de 16 a 3. Quedan tres que ya estaban:
    - EJE-S-0046, la tolerancia del Ø h6;
    - PLG-S-0015, una etiqueta de la tabla de taladros;
    - PLG-S-0021, la directriz de un Ø, que pasa por «Ra 1,6». El control no la ve;
  - textos sobre un símbolo: 2 y 2;
  - planos con algo sobre una etiqueta de corte: 13 y 13.
- **Quedan 5 errores en ejes:**
  - 4 auxiliares sobre la etiqueta de corte (EJE-S-0010, 0024, 0030 y 0043), reales. Para quitarlos habría que mover la línea de corte o su etiqueta;
  - EJE-S-0048 es una falsa alarma. Allí el símbolo no cabe en otro sitio y se rehace en el mismo, e Inventor interrumpe la línea de cota alrededor de «Ra 0,8», como pide la norma. En el PDF el texto queda limpio, pero el control modela la línea entera.
- **Revisados a ojo:** EJE-S-0004, 0007 y 0036. El texto del Ø h6 queda vertical bajo la pieza, como en E-093, y el símbolo se aparta unos 2 cm por la misma arista, sin tocar la línea.

![EJE-S-0007 antes y después](../../docs/memoria/img/2026-10-18_e094_simbolo_apartado.png)

**Decisión:** adoptado. Ningún plano empeora, el instrumento ve defectos reales que antes no veía y la generación quita 12 de ellos.
