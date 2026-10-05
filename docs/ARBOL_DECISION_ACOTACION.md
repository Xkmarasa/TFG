# Árbol de decisión de la acotación (SyntheticGen v1.0)

Cómo decide hoy el programa qué cota poner, en qué vista y dónde. Cada decisión indica el código que la toma. Fecha: 2026-10-01.

```
PIEZA (parámetros de la familia)
│
├─ 1. ¿QUÉ SE ACOTA?  (Intenciones*.cs — sin Inventor)
│   Por cada característica de la pieza se crea una intención con su regla:
│   ├─ Dimensiones generales (longitud, anchura, espesor, Ø exterior) ........ siempre
│   ├─ Elementos repetidos iguales (taladros, radios, chaflanes) .............. UNA sola nota o cota «N×»
│   ├─ Posición de cada elemento (columnas, filas, hombros, cajera) ........... serie en paralelo desde una referencia
│   │    └─ ¿Dos elementos comparten la misma posición?
│   │         ├─ sí → una sola cota al elemento funcional + línea de centros común
│   │         └─ no → una cota por posición
│   ├─ Superficie con ajuste (H7 / h6) ........................................ Ø con ajuste + rugosidad funcional
│   ├─ Rosca .................................................................. designación M (no Ø)
│   ├─ Chavetero / ranura ..................................................... valores de tabla DIN
│   └─ Resto de superficies ................................................... rugosidad general del plano
│
├─ 2. ¿QUÉ PRIORIDAD TIENE?  (Clasificacion.cs)
│   ├─ ¿Es la rugosidad general? ............................................. sí → P3 (informativa)
│   ├─ ¿Es un ajuste, un asiento o una rugosidad funcional? .................. sí → P0 (funcional)
│   ├─ ¿Es chavetero, rosca, ranura, agujero central, patrón o cajeado? ...... sí → P0
│   ├─ ¿Sitúa un taladro o un agujero? ....................................... sí → P0
│   └─ en otro caso .......................................................... P1 (fabricación)
│
├─ 3. ¿QUÉ VISTAS HACEN FALTA?  (PlanVistas)
│   ├─ Vista principal de la familia ......................................... siempre
│   ├─ ¿Alguna intención SOLO se puede mostrar en un corte?
│   │    ├─ sí → se crea el corte A-A
│   │    └─ no → vista proyectada normal (sin corte)
│   └─ ¿Alguna intención exige otra vista? (taladro radial → vista superior) . sí → se añade
│
├─ 4. ¿EN QUÉ VISTA VA CADA COTA?  (AsignadorVistas)
│   ├─ ¿Existe su vista natural? ............................................. sí → ACEPTADA en ella
│   ├─ no → ¿existe otra vista admisible? .................................... sí → ACEPTADA en esa
│   ├─ no → ¿tiene alternativa (p. ej. nota)? ................................ sí → ACEPTADA como nota
│   └─ no → RECHAZADA con motivo (no se crea)
│
├─ 5. ¿DÓNDE SE COLOCA AL PRINCIPIO?  (Colocador + NormaDibujo)
│   ├─ ¿Es una cota lineal de una serie?
│   │    ├─ Lado: horizontales ABAJO, verticales a la DERECHA
│   │    │    └─ ¿Ese lado lo ocupa una vista vecina? .... sí → lado opuesto
│   │    ├─ Fila: por valor creciente (la menor junto a la pieza, la total por fuera)
│   │    ├─ Distancia: 1.ª fila a 12 mm, cada fila siguiente a +8 mm
│   │    └─ Ancla: de los elementos equivalentes, el más cercano al lado de la serie
│   ├─ ¿Es un Ø? ............ texto en la dirección más despejada de taladros vecinos
│   ├─ ¿Es un radio de esquina? ... en la esquina a la que no llega ninguna serie
│   ├─ ¿Es de una cajera? ... largo dentro del hueco; ancho justo fuera; radio dentro
│   └─ Escala: la mayor normalizada con la que caben las vistas y sus series
│
├─ 6. CREACIÓN EN INVENTOR  (builders)
│   ├─ ¿Se encuentra la geometría de la cota? ................................ no → RECHAZADA (geometría no resuelta)
│   └─ sí → se crea → ¿mide en el modelo lo esperado? ........................ sí → Ok · no → aviso
│
├─ 7. ¿HAY QUE MOVERLA?  (Pipeline.Optimizar + Medidor)
│   ├─ ¿Hay conflictos según la función de coste? ............................ no → se queda donde está
│   ├─ sí → el optimizador mueve el texto
│   │    ├─ Las P0 cuestan más de mover que las P1 y P3
│   │    └─ Una cota de serie se desliza por su fila, pero no cambia de fila
│   ├─ GUARDIA: ¿la posición REAL queda peor que antes? ...................... sí → se deshace el movimiento
│   └─ ¿Queda alguna violación dura?
│        (fuera de hoja · texto sobre geometría · texto sobre texto ·
│         texto sobre líneas de otra cota o de centros · líneas sobre otro texto)
│        ├─ no → VALIDADA
│        └─ sí → REPARACIÓN: probar posiciones y medir cada una en Inventor
│             ├─ serie ........ deslizar a lo largo de su fila
│             ├─ Ø o radio .... anillo de posiciones alrededor
│             ├─ resto ........ ambos ejes
│             └─ ¿Hay una posición sin violaciones?
│                  ├─ sí → VALIDADA en la posición nueva
│                  └─ no → queda la menos mala y cuenta como ERROR en el QA
│
└─ 8. CALIDAD DEL PLANO  (Pipeline.Analizar + completitud.py)
    ├─ Cada cota mide lo que debe ............................................ autovalidación
    ├─ Cada característica de la pieza está definida ......................... completitud 3D → plano
    ├─ Reglas duras de legibilidad ........................................... errores e incidencias
    └─ Puntuación 0–100 e incidencias por categoría .......................... pieza.json
```

## Lo que hoy NO decide el programa (limitaciones)

- **Qué acotar lo fijan reglas escritas por familia**, no un modelo aprendido. Es la línea base que los modelos de aprendizaje automático deberán igualar o mejorar.
- La **colocación inicial** de ejes, bridas, casquillos y escuadras aún la calcula cada familia por su cuenta (etapa 2 pendiente). Los pasos 1–4 y 6–8 sí son comunes.
- Los **textos de notas y de símbolos de rugosidad** sobre líneas no se miden todavía.
- No hay tolerancias geométricas (fuera del alcance del MVP).
