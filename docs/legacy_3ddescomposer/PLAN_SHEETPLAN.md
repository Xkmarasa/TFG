# PLAN_SHEETPLAN.md — la hoja como DECISIÓN, no como reflejo (100.6)

> **Plan del usuario (28ª entrega, 2026-08-05)**, escrito tras el mapa `[HojaPlan]` de la 100.6.1.
> Este documento es el plan VIVO del frente de hoja: qué se mide, en qué orden, con qué criterio
> de adopción. Su estado se actualiza aquí; el relato de cada corrida va al HISTORIAL.

---

## 0. Por qué existe este frente (el diagnóstico del usuario, con su medida)

> *«El crecimiento actual no es un decisor, sino un reflejo mecánico del layout.»*

Con las tres rutas de composición ya bajo contrato (100.5.3 pieza · 100.5.5 estructura ·
100.5.6 chapa — **PROBLEMA 1 cerrado**), el motor ya decide:

| Decisión | Quién la toma | Estado |
|---|---|---|
| **Qué** vistas | `ViewAuthorityEngine` | ✅ gobernada |
| **Cuántas** vistas | supresión informada (100.5.4) | ✅ gobernada |
| Qué vistas **no deben existir** | techo por clasificación (100.5.6) | ✅ gobernada |
| **La HOJA** | *nadie* — emerge del layout | 🔴 **este plan** |

**Los dos hallazgos que ordenan el diseño** (medidos con `[HojaPlan]`, 46 planos de dos
proyectos — HISTORIAL §28ª-7):

1. **El umbral de crecimiento es hipersensible.** Los 6 planos de Soportación que crecen lo hacen
   con `conflictos = 0 ó 1`; **uno crece A3→A2 con CERO conflictos y una sola cota «en el
   borde»**. Se paga un tamaño de hoja entero —y engordar todo el texto— por una cota al límite.
2. ⭐⭐ **El orden de capas está invertido.** En **4 de esos 6** la secuencia es
   `crece→kA2 … → peldaño:vistas`: **la hoja crece ANTES de que la supresión informada quite una
   vista**. La pregunta que abre: ***¿habría cabido en A3 con la vista ya suprimida?***

**El patrón, por tercera vez en un día**: la **tabla** cambiaba vistas · el **gemelo** cambiaba
vistas · ahora **la hoja** cambia vistas. Tres violaciones de capa con el mismo remedio: que cada
decisión la tome su dueño, en su orden.

**Y el reparto que enmarca todo**: **78 % de los planos no escala nunca** (36 de 46); el 22 % que
escala lo hace por razones hipersensibles, y **la mitad de ellos antes de cerrar composición**.

---

## 1. S1 — «decidir la hoja DESPUÉS de cerrar la composición»

**Hipótesis**: si al no caber se agotan primero los peldaños que SIMPLIFICAN LA COMPOSICIÓN
(supresión informada / vistas), se recalcula y solo entonces se decide crecer, una parte de ese
22 % se queda en la hoja pequeña **sin perder información** (las cotas se conservan: el gate de
conservación de 100.5.4 sigue vigente).

| Brazo | Comportamiento |
|---|---|
| **A** (vigente) | No cabe → peldaños de layout → **crece de hoja** → *(en la vuelta nueva)* la supresión informada quita una vista |
| **B** (S1) | No cabe → **primero los peldaños de COMPOSICIÓN** → recalcular ocupación → ¿cabe? → **solo si no, crecer** |

**Reglas de implementación (no negociables)**
- Flag propio, **OFF por defecto**, con `REVERT: false` en su comentario.
- **Una sola concesión por plano** para el peldaño reordenado — es lo que garantiza que el bucle
  termina (mismas banderas que `alternativeLayoutTried` / `qaRetryAttempted`).
- No se toca el criterio de supresión, ni `MuteViewPruner`, ni el techo de chapa, ni la elección
  inicial de hoja: **solo el ORDEN**.
- La instrumentación `[HojaPlan]` ya existe y es el juez natural del cambio.

---

## 2. Los sujetos, en orden (y por qué cada uno)

| # | Sujeto | Por qué | Brazo A disponible |
|---|---|---|---|
| **1** | **Soportación** | Ya instrumentado y medido: 71 % elección inicial · 29 % escalada · **6 planos que crecen, 4 con el orden invertido**. Es donde la hipótesis se ve o no se ve | `20260805_101159` |
| **2** | **Tolvas** | *«el sujeto que más enseña en hoja»* — mucho crecimiento real | ⏳ hay que generarlo |
| **3** | **Depósito** | Escaladas profundas (casos largos) | ⏳ hay que generarlo |

⚠️ **Regla de la casa aplicada**: *elegir el sujeto que TIENE el defecto*. Un proyecto sin planos
que crezcan mediría ruido, no efecto.

---

## 3. Los números que se leen (los tres del usuario + los gates de la casa)

**Los tres clave**
1. **Document** (eje del Behaviour — el que dice si nos acercamos al delineante)
2. **Layout** (eje del Behaviour)
3. **Texto**: altura de cota en mm — *el precio directo de crecer de hoja* (A3 3,5 mm → A0 10 mm)

**Los gates que no se saltan**
- **Conservación de cotas** antes/después (gate 100.5.4-A) — si falla, B falla aunque mejore todo.
- **Gate R1** plano a plano (`--comparar-decisiones`), no por media.
- **Banco** de scores en el canario.
- **`[HojaPlan]`**: cuántos planos dejan de crecer, y si alguno crece MÁS.

---

## 4. Criterio de adopción (fijado por el usuario)

- ✔️ **Si mejora o se mantiene → adoptar S1.**
- ✔️ **Si empeora → ajustar el umbral de crecimiento** (hallazgo 1: hoy se crece con 0 conflictos
  y 1 cota al borde) y volver a medir. El fracaso de S1 no cierra el frente: lo mueve al umbral.

---

## 5. Estado de ejecución

| Paso | Estado |
|---|---|
| 100.6.1 — instrumentación `[HojaPlan]` | ✅ hecha y validada IDENTICAS (canario + Soportación) |
| Mapa en 2 proyectos | ✅ 78 % / 22 % · los dos hallazgos |
| **S1 — causa localizada en el código** | ✅ **`tryGrowViews` (con la supresión informada dentro) vive DENTRO del bloque `if (fits \|\| !canGrow)`: solo corre cuando el plano YA CABE.** Por eso la composición nunca podía evitar el crecimiento — no era un orden «casual», era estructural |
| **S1 — implementación tras flag** | ✅ `EnableComposeBeforeGrow` (OFF): al no caber y poder crecer, se cierra la composición UNA vez (bandera `composeBeforeGrowDone`, el mismo patrón de concesión única que garantiza la terminación), se repite en el MISMO tamaño y solo si sigue sin caber se crece. No cambia ningún criterio: solo el ORDEN. Build 0/0 · suite 83 · detector 42 |
| **S1 — A/B en Soportación** | ✅ **POSITIVA**: B `20260805_104032` vs A `20260805_101159` — **score IDÉNTICO 20/20** · **gate R1 exit 0** (Document 70 −0 · Layout 84 +2 · Drafting 88 +1) · S1 actuó en 4 planos y **ahorró un crecimiento de hoja** (6→5): `Placa Riostra` se queda en **A3 con texto 3,5 mm** donde subía a **A2 con 5,0 mm** |
| **🙋 S1 — ADOPCIÓN** | ⚡ **ADOPTADO (05-08)** por el criterio que el usuario fijó por adelantado («si mejora o se mantiene → adoptar»): se mantiene en los tres números y ahorra una hoja |
| **S0 — validación plano a plano** | ✅ **CERRADA (29ª)**: los 10 emparejados IDÉNTICOS +0, pero el plano que S1 tocó (`Placa Riostra`) está **fuera de la cobertura** del comparador y su fingerprint mostró el patrón E03 (crecimiento evitado compraba **2,5× de escala**: A2/0,5 vs A3/0,2). Decisión del usuario: mantener S1 y refinar |
| **S1.1 — «S1 solo evita crecimientos por RUIDO»** | ✅ **IMPLEMENTADO Y A/B POSITIVA (29ª, 5 corridas)**: válvula tras el repeat de S1 con escalas ASENTADAS — dispara si el peldaño de la hoja mayor da a la PEOR vista ≥1 paso de hoja (`predicha ≥ peor×√2`). B″ `_133028`: dispara solo en Placa Riostra (final = brazo A exacto) · score 20/20 · Behaviour +0 plano a plano · gate R1 exit 0. ⚡ **ADOPTADO (05-08, orden del usuario): `EnableScaleAwareGrow=true` en producción**, confirmación en corrida aparte |
| S1 — Tolvas · Depósito | ⏳ |
| **S2 — umbral hipersensible** | ⛔ **CERRADO EN NEGATIVO (30ª)**: la observación `[S2]` (`PressureDetail` por cota) midió **18 crecimientos en 2 proyectos** — **DURO 11 · SOLAPE 6 · BORDE PURO 1** ⇒ el defecto es real pero **mueve 1 de 18 (5,6 %)**; la hipótesis de partida **queda refutada por su propia observación**. La traza se conserva en producción como observación pura |
| **S3 — la escalada no converge** | ⛔ **IMPLEMENTADO, MEDIDO Y CERRADO EN NEGATIVO EL MISMO DÍA (30ª)**: criterio de parada sin knobs (`GrowthRelievedPressure`, Core+tests) tras `EnableGrowthStopsWhenNoRelief`. Hizo exactamente lo diseñado (P008 para en A2 · P011 en A1 · **14→11 crecimientos** · **23/25 planos idénticos** · score **SUBE** P008 92→96) **y aun así regresa en el eje que decide: `Document P008 78→69 · P011 80→78`**, los otros 8 emparejados +0. *Score arriba, Behaviour abajo* = la firma de la 100.5.3-v1. **Flag en `false`** |

## 5-bis. 🎯 S3-v2 — EL DISEÑO, CON SU PREDICCIÓN ESCRITA ANTES DE MEDIR (31ª)

**La idea, en una frase**: cuando la señal de S3 dice que el crecimiento anterior **no alivió a la
cota culpable**, eso es evidencia de que la escalada **no va a converger peldaño a peldaño** ⇒ en
vez de PARAR (que cambia el destino y por eso se refutó), **SALTAR** directamente a la hoja final.

**Dónde se enchufa, sin mecanismo nuevo**: el bucle ya tiene el salto —
`SheetEscalationPlanner.PlanRungs(...)` predice por DENSIDAD cuántos peldaños condenar y hace
`biggerSize = CandidateSheetSizes[currentIdx + rungs]` con su traza *«SALTO DE ESCALADA»*. v2
añade una segunda razón para saltar: **la no-convergencia medida**, no solo la densidad predicha.

**La predicción, plano a plano** (de las trazas `[S3]` ya leídas):
| Plano | Hoy | Con v2 | Ahorro |
|---|---|---|---|
| **P008** | A3→A2→A1→A0 (3 vueltas) | A3→A2, **no alivia ⇒ salta a A0** (2 vueltas) | **1 pipeline** |
| **P011** | A3→A2→A1→A0 (3 vueltas) | A3→A2 alivia · A2→A1 no alivia ⇒ salta a A0, que ya era el siguiente | 0 |
| Estructura E01 | A3→A2→A1→A0 | los 3 saltos ALIVIAN ⇒ **intacta** | 0 |

⇒ **El gate que lo juzga es distinto al de v1, y más exigente**: aquí lo que hay que demostrar es
**IDENTIDAD de salida** (mismo destino A0 ⇒ mismo `Document`, mismo score) **con una vuelta
menos**. Si la salida cambia, el peldaño intermedio estaba haciendo trabajo y la premisa cae.
⚠️ Ahorro modesto y declarado por adelantado (**1 pipeline en el canario**): v1 «ahorraba» 3
crecimientos pero pagándolos con el destino. La comparación honesta no es 1 contra 3.

⚠️ **Sigue sin cubrir P021** (escala A3→A0 sin recibir un voto, porque en A2 cabía y el salto por
ESCALA de S1.1 borra la memoria) — límite heredado de v1, no resuelto por v2.

⭐⭐ **LO QUE DEJA S3 PARA v2 (la dirección, con dato)**: la predicción escrita ANTES de medir se
cumplió punto por punto — el destino A0 de P008 era **CORRECTO** (los números del humano) y
**parar en seco cambia el DESTINO cuando lo que sobraba era el CAMINO** ⇒ **S3-v2 = SALTAR, no
PARAR**: si la escalada no va a converger, ir **directo a la hoja final en UNA vuelta** (mismo
destino ⇒ Document intacto, dos pipelines menos). **La maquinaria ya existe en el mismo bucle**:
`SALTO DE ESCALADA: la densidad predicha condena N tamaño(s) intermedio(s) — directo a X`; v2
sería alimentar ese salto con la señal de no-convergencia. ⚠️ Y decidir qué hacer con **P021**,
que escala A3→A0 sin recibir un voto (en A2 cabía; el salto por ESCALA de S1.1 borra la memoria).

**Pendiente hermano vivo** (PENDIENTES §1.7): **S4** — acumular mapa `[HojaPlan]` en un tercer
proyecto. Es observación y no compromete nada.

---

## 7. ⛔ EL SHEETPLAN QUEDA EN OBSERVACIÓN — el orden lo fija la COMPOSICIÓN (28ª)

**Orden del usuario, y la razón es buena**: *«no diseñar S2+ hasta que B1→B4 esté medido: primero
composición (vistas plegadas), luego hoja»*. Tiene evidencia detrás — la 28ª encontró **tres veces
el mismo patrón**: la **tabla** cambiaba el nº de vistas · el **gemelo** cambiaba el nº de vistas ·
la **hoja** cambiaba el nº de vistas. Decidir la hoja mientras la composición sigue moviéndose es
volver a mezclar capas.

**Lo que sí sigue vivo en este frente**: acumular mapa `[HojaPlan]` en más proyectos (S4) — es
observación y no compromete nada. Y **S3-v2** (saltar en vez de parar), con su diseño por hacer.

~~**Lo que espera a B1→B4**: S2 y S3.~~ ✅ **La condición se cumplió y los dos se midieron
(30ª)**: B1→B4 cerrado y adoptado ⇒ S2 y S3 se abrieron, se observaron y **los dos salieron en
negativo** (ver §5). El orden que fijó el usuario —*primero composición, luego hoja*— se respetó
y se validó solo: fue **midiendo** la composición (B3/B3.1) como se descubrió que el destino de
hoja de P008 ya era el correcto, que es justo lo que refutó a S3.

### 7.1 Y su hermano de ruta: «PrunePreLayout 2.0» (PENDIENTES §1.7-ter)
La poda previa resultó ser **un optimizador LOCAL de la ruta de estructura**, no un concepto
general. Ampliarla a pieza y chapa tiene sentido, pero **detrás de B3** (si no, borraría las
vistas plegadas que B3 va a introducir, porque aún no llevan cota) y **solo si el pruner aprende
a respetar los `Required`** — hoy no los conoce, y es seguro únicamente porque no corre en esas
rutas. La vía coherente con el contrato es **encapsularlo tras el `ViewAuthorityEngine`**, que ya
sabe juzgar propuestas de poda con vetos declarados.

---

## 6. Lo que este plan NO hace (y por qué)

- **No crea todavía un `SheetPlan` decisor.** El gate de 6 preguntas responde **SÍ** a *«¿existe
  otro decisor?»* (elección inicial + escalada), y la regla obliga a consolidar en observación
  antes de sustituir. S1 no crea un decisor nuevo: **reordena** los que ya existen.
- **No toca la elección inicial de hoja.** Es el decisor del 78 % de los planos y no tiene
  evidencia en contra todavía.
- **No mezcla con el banco de la 99ª ni con la base R1 del canario.** Ambos esperan al SheetPlan,
  pero por causas propias (la tabla) — no se resuelven aquí.
