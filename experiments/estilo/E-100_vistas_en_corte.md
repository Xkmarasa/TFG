# Evidencias de estilo de las vistas en corte (E-100, no adoptado)

**Problema.** El extractor de estilo (`EstiloPlano`, usado por «Aprender estilo» y por el revisor) no lee ninguna cota lineal de una vista en corte. Toma la vista de cada cota de sus anclajes (`PointOnSheet`), que fallan en esas cotas, y la cota se descarta. En los planos de E-098 leía 0 cotas en 50 bridas y en 20 casquillos, y 260 en 40 escuadras. Los planos de los clientes tienen cortes, así que esas evidencias se pierden.

**Cambio probado** (`experiments/pendiente/E-100_estilo_vistas_en_corte.patch`): los anclajes salen de las auxiliares que Inventor dibuja (`LectorHoja.Anclajes`, la misma lectura que usa el `Medidor` desde E-068) y, si no se pueden leer, de `PointOnSheet`. No cambia la generación: las 280 piezas salen iguales (`output/ab/e098e`).

## 1. Aprendizaje del estilo con una verdad coherente

Tres perfiles conocidos con el lado en todas las familias (V3, E-098): `cad/perfiles/prueba_lados_todas.json` y, en `experiments/estilo/perfiles_e100/`, el de ejemplo y el holgado. Se usaron 10 piezas de cada familia (ejes, bridas, casquillos, escuadras y placas), y las evidencias se sacaron con el extractor de antes y con el nuevo (`validacion_v6_e100_antes.md` y `validacion_v6_e100_despues.md`).

| | Antes | Después |
|---|---|---|
| Cotas lineales leídas en los 50 planos de cada perfil | 148 | 345 |
| Lado horizontal del perfil de ejemplo (arriba) con 20 / 50 planos | 33 % / 0 % (6 evidencias) | 100 % / 100 % (22) |
| Lado horizontal del perfil de los lados de la norma con 3 / 10 planos | 100 % / 100 % | 87 % / 97 % |
| Primera fila con todos los planos | exacta, confianza media | exacta, confianza baja (acuerdo 0,54) |

En los perfiles en los que el lado horizontal es «abajo», votan en contra los ejes, que ponen siempre su serie arriba por composición. La primera fila baja de confianza porque la serie de espesores de bridas y casquillos empieza 2 mm más cerca (`PrimeraFilaCortaCm`), por regla del generador.

## 2. Revisor: evaluación de defectos inyectados de E-078

| | Antes (`rev/v8_*_e094`) | Después (`rev/v8_*_e100`) |
|---|---|---|
| Defectos detectados | 344 de 353 | 341 de 353 |
| «primera_fila» | 12 de 21 | 9 de 21 |
| Desviaciones de estilo en los 60 planos limpios | 0 | **13** |

El revisor aprende el perfil de cada familia de sus planos limpios y compara cada plano con él. Con las cotas de los cortes, ese perfil cambia:
- ejes: la primera fila pasa de 16 a 12 mm;
- bridas: la primera fila pasa de 12 a 10 mm, y el paso, de 8 a 12 mm.

Las series que no coinciden se marcan como desviación. El problema no es el extractor. Los planos del generador no tienen un único estilo: la serie de longitudes de un eje empieza más lejos que las demás, y los espesores de una brida, más cerca.

**Decisión:** no se adopta por ahora. Para adoptarlo hace falta una de dos cosas:
- que el generador use la misma primera fila y el mismo paso en todas las series del perfil;
- que el aprendizaje y el revisor comparen cada serie con las de su mismo tipo de vista (alzado, corte).

Se probará también con planos humanos, que es para lo que sirve: los de Autodesk, solo en investigación.

## 3. De dónde viene la falta de un único estilo

Series de dos filas o más en los 50 planos del perfil de los lados de la norma (primera fila 1,2 cm, paso 0,8), medidas con el extractor nuevo. Las cifras son la primera fila y el paso más frecuentes:

| Familia | Vista | Serie | Primera fila (cm) | Paso (cm) | Por qué |
|---|---|---|---|---|---|
| Ejes | alzado | longitudes, arriba | 1,2 | 0,8 | sigue el perfil |
| Placas | planta | todas | 1,2 | 0,8 | sigue el perfil |
| Escuadras | lateral y planta | serie Z, a la derecha | 1,2 | 0,8 | sigue el perfil |
| Bridas | corte | espesores | 1,0 | 0,8 | primera fila «corta» (`PrimeraFilaCortaCm`), aunque sean dos filas |
| Casquillos | corte | longitudes | 1,0 | 0,8 | ídem |
| Escuadras | perfil y lateral | horizontales de abajo | 1,0 | 0,8 | ídem |
| Ejes | alzado | debajo (ranura, chavetero) | 1,6 | 0,8 | composición: el constructor del eje pone esas cotas a 1,6 cm (debajo van también la ranura, el chavetero y el corte A-A) |
| Bridas | corte | Ø, a la izquierda | 0,8 | 1,2 | sin explicar todavía: puede ser la caja de la vista que se toma como referencia o la reparación |

**Siguiente paso.** La primera fila «corta» es una regla del generador para las cotas sueltas junto a una vista, y se aplica también a series de dos filas. Hay dos caminos:
- aplicar la primera fila del perfil a esas series, lo que cambia v1.0 y pide un A/B de esas familias;
- que el aprendizaje y el revisor cuenten la primera fila «corta» (la del perfil menos 2 mm) como parte del mismo estilo.

Las series compuestas por la familia, como la de debajo del eje o los Ø de la brida, habría que excluirlas como evidencia de la primera fila, igual que ya se hace con el lado cuando hay una vista vecina.

**Prueba de la exclusión (2026-10-18, sin adoptar).** En el aprendizaje y en el revisor se dejaron fuera las series encajadas entre su vista y otra vista vecina de ese lado. Se evaluó sin Inventor, con las revisiones guardadas:
- las falsas desviaciones de estilo en los 60 planos limpios bajan a 0, con el extractor de antes y con el nuevo;
- los defectos de «primera fila» detectados bajan de 12 a 6 de 21, también con los dos extractores. En los ejes, la inyección (`--inyectar-defectos`) mueve la serie de debajo, que está junto al corte A-A y queda excluida.

Con el extractor nuevo, la serie de longitudes de arriba de los ejes sí se lee (1,2 / 0,8), y con el de antes no. Para seguir:
- que la inyección mueva una serie de estilo y no una encajada;
- o comparar cada serie solo con las de su mismo tipo y posición.
