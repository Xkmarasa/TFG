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
