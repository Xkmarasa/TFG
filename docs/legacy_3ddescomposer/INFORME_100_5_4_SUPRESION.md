# INFORME — 100.5.4: la primera prueba de cambio real de salida (04-08-2026)

> ⚡ **DESENLACE (adendas 3-4)**: con la guardia de rollback del detalle vacío (26ª), la
> A/B `20260804_120709` **PASA TODOS LOS GATES** — integridad de detalles · conservación 5/5 ·
> composición humana con `DetailCount=0` · **Fijacion 80 documento 85 recuperado y global 96 %
> (el mejor plano del comparador)** · **R1 exit 0 (Doc −0 · Lay +2 · Draft +1 · Beh +1)**.
> **⚡ ADOPTADO en la 27ª (04-08, orden del usuario) junto con `EnableCompositionAuthority`** —
> confirmación `20260804_124145` (authority + supresión JUNTOS por primera vez): IDENTICAS a
> `_120709` · gate R1 exit 0 (detalle al final de la adenda 4).

> Informe de resultados y observaciones pedido por el usuario al cierre de la ejecución
> (entregas 20ª-23ª). Cubre desde el baseline congelado hasta la A/B de supresión física.
> Toda cifra citada tiene su corrida; ninguna afirmación sin medida.

## 1. Qué se quería demostrar

La cadena de razonamiento (matriz de cobertura → DimensionPlan → reasignación) estaba
demostrada sobre el papel; faltaba demostrar que **puede ejecutarse físicamente en Inventor sin
romper el plano**: suprimir la vista suprimible-por-información, mover su información, y
conservar TODAS las cotas — con la conservación documental como PRIMER gate, por delante del
score (la orden de la 23ª, contra el patrón histórico score↑/Behaviour↓).

## 2. Lo construido (todo con suite, todo tras flag, todo documentado por tramos)

| Pieza | Qué hace | Estado |
|---|---|---|
| Matriz de cobertura (`InformationCoverageEngine`) | característica → vista necesaria (por EJE) → cota → referencia → ¿cubierta?, con evidencia declarada | ✅ viva en corrida (`[Cobertura]`) |
| `DimensionPlanner` + veredictos | cotas planificadas · déficits declarados · `TrySuppressView` (nada huérfano) | ✅ vivo (`[DimensionPlan]`) |
| Asociación cota↔característica en 3 escalones SOLO-SNAPSHOT | valor (Ø-o-radio) → ancla-sobre-círculo → **arista compartida (`EdgeKey`)** | ✅ Fijacion 80: **5/5 cotas de la Frontal con destino** |
| `EnableInformedViewSuppression` (100.5.4) | decide UNA vista por plano (veredicto + destinos completos + suelo ≥2, orden de candidatas declarado), la excluye, repite la vuelta y re-produce en supervivientes | ✅ mecanismo · ⛔ revertido tras la 1ª A/B → ⚡ **ADOPTADO en la 27ª** (paquete con el rollback, orden del 04-08) |
| GATE 100.5.4-A (conservación) | multiset de valores antes=después · 0 perdidas · si falla, B falla aunque el score suba | ✅ implementado y ejercitado |

Separación respetada: `EnableCompositionAuthority` NO participó (su adopción es otra decisión,
pendiente de orden; su re-prueba con paridad ya es positiva: 20/20 · gate exacto · 0
post-resolución).

## 3. Resultados de la A/B (B `20260804_113352` vs A `_111248`; predicciones escritas antes)

### Lo que el mecanismo demostró — TODO lo que la 23ª exigía

| Gate de la 23ª | Resultado |
|---|---|
| Conservación (cotas antes = después, 0 perdidas) | ✅ **OK en las 5 supresiones** (403 · 405_MIR1 · 407 · 402 · 404); dos piezas GANAN una cota (14→15) |
| Composición esperada en el .idw | ✅ **Fijacion 80: `applied=Lateral+Superior`** — Right+Top, la composición humana, físicamente en el papel |
| Las 5 cotas una a una | ✅ todas con destino declarado ANTES de suprimir (`15mm→Superior · 22×2→Superior · 22×2→Lateral`) y presentes después |
| Mutaciones atribuidas | ✅ cadena completa en la traza: `Receta −S −T · ViewPlan +Superior · Supresion −Frontal (informada)` |
| No salpicar | ✅ los 15 planos sin supresión IDÉNTICOS al brazo A |
| «No aprender Frontal=mala» | ✅ los 3 perfiles DIN (2 vistas) y el resto: sin cambio — solo cayó donde TODO tenía destino |

### El gate normativo — y por qué B queda revertida

**R1: exit 3 — Document 70→68 (⛔) · Layout 82→84 · Drafting 87→88 · Behaviour 80→80.**

Atribución plano a plano: **el −2 entero es Fijacion 80**, que simultáneamente:
- global **91→95 %** (cumple el umbral del comparador por primera vez),
- layout **78→96** (+18), `agrupaciones` sale de sus fallos, score 94→96…
- …y su **eje documento cae 85→68 — LOS MISMOS NÚMEROS que la A/B negativa de la 98ª**, ahora
  con la composición que el humano usa.

## 4. Observaciones (las tres que importan)

1. **El mecanismo está validado al 100 %.** La supresión informada funciona físicamente:
   decide con motivo, conserva todo, no salpica, y produce la composición humana. El fracaso
   del gate NO es del mecanismo.
2. ⭐ **El hallazgo es sobre el JUEZ**: el eje documento del Behaviour penaliza con −17 la
   composición de 2 vistas de Fijacion 80 **que es exactamente la del delineante humano
   (Right+Top)**. Algo de lo que ese eje compara castiga esta forma — y hasta entenderlo,
   cualquier re-prueba estaría ajustando el motor a un juez que no se comprende (el anti-patrón
   que la casa lleva evitando desde la 95ª). **Primer trabajo siguiente: leer el desglose del
   comparador para Fijacion 80** (qué campos del fingerprint difieren A vs B vs humano).
3. **Pilar 80x80_MIR1 −4 de score** con conservación OK: segundo análisis pendiente —
   ¿supresión indebida (una Frontal que el humano conservaría en un tubo cuadrado) o layout de
   2 vistas mal calibrado? Es el caso que la 23ª pidió buscar («dónde la Frontal no debe
   desaparecer») y llegó a la primera.

## 5. Estado final y siguientes pasos

**Estado**: build 0/0 · suite **83 bloques** · `EnableViewPlanArbitration=true` (adoptado) ·
`EnableCompositionAuthority=false` (re-prueba positiva, esperando TU orden) ·
`EnableInformedViewSuppression=false` (revertida con la historia en su comentario) · baseline
`_111248` intacto · sin commits tras `796ff97`.

**Siguientes pasos, en orden**:
1. **Entender el eje documento** en Fijacion 80 (desglose del fingerprint A vs B vs humano) —
   bloquea la re-prueba de 100.5.4.
2. Analizar el **−4 de Pilar 80x80_MIR1** (¿criterio o layout?).
3. 🙋 Decisiones abiertas del usuario: adopción del authority · banco de la 99ª · §7 de P100.
4. Tras 1-2: re-prueba de 100.5.4 → 100.5.5 estructura → 100.5.6 chapa → SheetPlan.

**Corridas de la jornada** (todas con sus números en HISTORIAL §100ª-bis/-ter): `_091335` ·
`_093039` · `_093923` · `_094827` · `_095532` · `_101449` · `_102155` · `_103744` · `_104618` ·
`_110258` · `_111248` · `_113352` — 11 de lectura con 0 desviaciones y 1 A/B de cambio real.

---

## ADENDA (misma tarde, 24ª entrega) — EL ENIGMA DEL EJE DOCUMENTO, RESUELTO

**El juez NO penaliza la composición humana.** Reconstrucción de los 7 aspectos del
`DocumentComparator` con los fingerprints crudos (las medias cuadran exactas: A=84,7≈85 ·
B=68,5≈68):

| Aspecto | A | B | Lectura |
|---|---|---|---|
| vistas | 75 | 75 | humano VC=3; A=4 (3 ortos+iso) · B=4 (2 ortos+**detalle**+iso) |
| isométrica | 100 | 100 | — |
| **detalles** | **100** | **0** | **humano 0 detalles · B creó 1** ⇒ el aspecto entero a cero = **−14,3 de los −17** |
| vista_principal | 95,8 | 97,7 | B mejora |
| ocupación | 98,2 | 99,3 | B mejora |
| **balance** | 74,2 | 57,4 | el humano es MUY asimétrico (V=32); B quedó simétrico perfecto (V=100) = **−2,4** |
| escala | 50 | 50 | gap preexistente: el humano dibuja a 1:2, el motor a 1:1 |

**La causa física del detalle**: al re-producir sobre 2 vistas, el planner de clústeres (umbral
natural de densidad) migró **UNA cota** a una vista de detalle (`en detalle 7 %`) — por eso
`cotas 14→15` y `ViewCount` se quedó en 4. **Contrafactual**: sin ese detalle de 1 cota,
Document B ≈ 86 > A (85) y el gate habría pasado limpio.

**Pilar 80x80_MIR1 (−4): causa INDEPENDIENTE (tipo B — layout)**: sin detalle (0 en ambos);
B gana **2 incidencias `cruce-linea`** en el layout de 2 vistas. No contamina el diagnóstico
de Fijacion.

**Observaciones sobre el juez (para decidir DESPUÉS, no ahora)**:
1. Granularidad del aspecto `detalles`: con referencia 0, `CountMatch(0,1)=0` — un detalle de
   UNA cota cuesta 1/7 del eje entero. El hecho que mide es real; el peso es discutible.
2. El aspecto `balance` premia parecerse a la ASIMETRÍA del humano — un plano «perfectamente
   equilibrado» puntúa peor si el humano no lo era. Semántica deliberada («parecerse al
   delineante»), pero conviene tenerla nombrada.
3. La palanca REAL para la re-prueba no es el juez: es evitar la migración a detalle en
   composiciones suprimidas (la cota cabía o no — decisión del DetailPlan, PLAN_DETALLE P1/P2)
   y los 2 cruces del layout de 2 vistas (frente congelado del optimizador).

**Conclusión de la adenda**: mecanismo PASS · conservación PASS · reasignación PASS ·
composición humana PASS · **juez ENTENDIDO** (no corregido: mide hechos reales con dos matices
de peso nombrados). La re-prueba de 100.5.4 queda condicionada a decidir la palanca del detalle
— con el §7 del usuario como criterio de fondo.

---

## ADENDA 2 (25ª entrega) — LA RAMA RESUELTA: el DetailPlanner FALLA, y peor de lo previsto

La pregunta única de la 25ª («¿la cota cabía en Right+Top o el umbral la expulsó
prematuramente?») tiene respuesta con el log del brazo B, y es la rama izquierda con agravante:

```
[PartDimensionPipeline] Vista de detalle Ø3,0 'A' creada para un clúster de 3 cotas en
                        'Lateral': 0 radiales, 0 angulares y 0 lineales migradas
[DetailMigrator] 22,0 no migró (identidad de arista / sin punto anclable) ×2
[DetailMigrator] 13,8 no migró (sin punto anclable) — se queda en la vista principal
[CotasPlan]      detalle=0
[E9-geom]        1 ortogonal MUDA (sin cota ni arista propia): DETALLE A
```

**El detalle no se llevó ninguna cota: quedó VACÍO.** Se creó para un clúster de 3 en Lateral,
la migración fracasó al completo (las guardias del migrador — identidad de arista, punto
anclable — hicieron su trabajo), las 3 cotas se quedaron donde estaban… y la vista de detalle
huérfana se quedó en el plano. El propio sistema la detecta (`[E9-geom]: MUDA`) y nadie actúa.
El −14,3 del eje documento lo causó **una vista vacía que no aporta nada a nadie**.

**La corrección que esto dicta NO es de umbral** (la advertencia de la 25ª se cumple sola):
es una **guardia de ROLLBACK — si la migración de un detalle fracasa por completo (0 cotas
migradas), el detalle se revierte** — el mismo patrón desarmar-si-la-guardia-lo-revierte que ya
usa el reintento agresivo. Cambia salida ⇒ SU A/B (que es, de facto, la re-prueba de 100.5.4:
sin el detalle vacío, el contrafactual da Document B ≈86 > A y R1 pasa). La 2ª pregunta
(¿por qué el clúster de 3 se formó en una Lateral de 2 cotas… con umbral de densidad en una
composición reducida?) queda ABIERTA para el análisis del criterio — separada de la guardia.

---

## ADENDA 3 (26ª entrega) — LA A/B DE LA GUARDIA: POSITIVA. 100.5.4 COMPLETA.

**Implementación (Tramo 1)**: `EnableEmptyDetailRollback` en `PartDimensionPipeline` — tras
`Migrate`, `0 migradas ⇒ detail.Delete() + return false`. No toca el criterio del planner.
Build 0/0 · suite 83 · detector OK.

**A/B (Tramo 2, B `20260804_120709` = supresión + rollback)** — la tabla de gates de la 26ª:

| Gate | Resultado |
|---|---|
| Detail integrity (migradas>0 O no existe) | ✅ 2 rollbacks (Fijacion 80 · Placa 80) · **0 MUDA-DETALLE** · 1 detalle legítimo intacto |
| Conservación | ✅ 5/5 (0 cotas perdidas) |
| Composición humana | ✅ Fijacion 80: `ViewCount=3 · OrthoCount=2 · DetailCount=0` — Lateral+Superior limpio |
| Documento de Fijacion 80 | ✅ **85 — recuperado exacto** (el contrafactual se cumplió); global **96 %** (mejor plano del comparador); layout 96 |
| No salpicar | ✅ 19/20 idénticos al brazo anterior (solo mejoran las 2 del rollback: Placa 80 94→96) |
| **R1** | ✅ **PASA (exit 0)**: Document 70 (−0) · Layout 84 (+2) · Drafting 88 (+1) · Behaviour 80 (+1) |

**La primera A/B de cambio real de composición del proyecto que pasa el gate completo.**

**Estado**: ambos flags OFF por disciplina P1.b — **la adopción del PAQUETE (supresión
informada + rollback del detalle vacío) es la decisión gateada al usuario**, con el criterio
técnico completo. Matiz menor anotado: la Statistic `detalle_vistas` cuenta creaciones
acumuladas (dice 1 con DetailCount final 0) — candidata a corregirse como observación.
**P2 sigue separada**: ¿por qué el DetailClusterPlanner propuso un clúster de 3 en la Lateral
de una composición de 2 vistas? (densidad 0,35 · candidatos · espacio real — PLAN_DETALLE P2).

---

## ADENDA 4 (27ª entrega, 04-08) — P2 RESUELTA EN ANÁLISIS: el clúster de 3 en la Lateral

> Solo análisis, como pedía la 26ª — ningún criterio del planner se toca. Datos del brazo B
> `20260804_120709` contrastados con el A `_111248`; la CI pendiente del hook quedó corrida el
> mismo día (verde salvo el precio declarado — los 4 del banco + P006 457,9 «a vigilar», los
> mismos números de la mañana).

**1. Los candidatos los creó la propia supresión.** En el brazo A la Lateral de Fijacion 80
lleva **2 cotas** (`vistas_geometria: Frontal:5c · Lateral:2c · Superior:7c`) — con mínimo 3,
ningún clúster es posible y A no crea detalle. La supresión reasigna 2× «22 mm» de la Frontal a
la Lateral (`[Supresion] … 22mm→Lateral · 22mm→Lateral`); en la vuelta re-producida la Lateral
concentra ≥3 lineales cortas (22,0 · 22,0 · 13,8 en Fijacion 80; 22,0 · 22,0 · 18,0 en
Placa 80) y el detector dispara. **El clúster no preexistía: es un subproducto de la
reasignación** — por eso apareció exactamente en las 2 piezas suprimidas y en su Lateral.

**2. La densidad (0,35) NO intervino — y esa es la observación estructural.** La hoja estaba al
**5 %** de densidad de anotaciones (`densidad_anotaciones: 5 %`, ambos brazos) y en toda la
corrida no hay una sola traza `[DetailCluster]` de relajación ni de valla ampliada: el umbral
`DenseThreshold = 0,35` solo RELAJA el mínimo (3→2) cuando la hoja está saturada — **no es
precondición de creación**. El criterio base (≥3 cotas locales en un vecindario de ±12 % de la
vista; `DetailClusterMinDims=3` · `DetailClusterViewFraction=0.12`) dispara igual con la hoja
casi vacía. El propósito documentado del mecanismo («descargar densidad de la vista») no se
comprueba en la decisión.

**3. La geometría del vecindario favorece el falso positivo en vistas-tira.** El radio del
vecindario es el 12 % del lado MAYOR de la caja de la vista (`extent = max(ancho, alto)`); en
la Lateral de una placa —una tira estrecha— tres lineales cortas ancladas en la misma zona caen
dentro casi por construcción. Y la composición reducida agrava el «espacio real»: la escalada
re-agranda las supervivientes hasta llenar el A2 (`sheet.Update ×11`), el hueco que dejó la
Frontal se consume, y el buscador de huecos encuentra `r=11,0: 0 libres de 6 · r=7,8: 2
libres` — detalle colocado a **13,4-13,6 cm** de su origen (`detail_origin_distance`).

**4. Los miembros elegidos son los PEORES migrables.** El clúster se formó solo con lineales
cortas — exactamente la familia que las guardias del migrador (identidad de arista · punto
anclable) más rechazan; las radiales migran por valor+curva. Resultado en la corrida: 0/3
migradas en Fijacion 80 y Placa 80 (→ rollback de la 26ª) y **1/3 en el «detalle legítimo» de
Placa viga** (B 12:13:18; también 1/3 en A `_111248` 11:18:59) — un detalle de UNA cota, el
mismo patrón que costó −14,3 en `_113352`. ⚠️ La guardia de rollback cubre el fracaso TOTAL
(0 migradas); el fracaso PARCIAL (1 de 3, con 2 quedándose en el padre) sobrevive hoy.

**Conclusión — la causa raíz es de CRITERIO, no de umbral**: la creación de detalle decide por
concentración local pura, sin comprobar (a) la saturación real de la hoja como PRECONDICIÓN,
(b) la viabilidad de migración de los miembros ANTES de materializar la vista (el principio
plan-primero de la casa aplicado al detalle), ni (c) el contexto de composición recién
reducida. Palancas candidatas SI el usuario abre ese frente, cada una con su A/B y en este
orden: precondición de saturación (densidad o presión local) · pre-chequeo de anclabilidad de
los miembros del clúster · extender el gate de integridad al fracaso parcial (hoy un detalle
1/3 permanece). Ninguna se implementa sin orden — el criterio del planner queda INTACTO.

**Matiz de la 26ª CORREGIDO como observación (mismo día)**: el rollback ahora retira la vista
revertida de `_context.DetailViews` — la Statistic `detalle_vistas` deja de contar creaciones
deshechas (decía 1 con `DetailCount=0`) y los barridos posteriores
(`MoveDetailViewsOffTable` / `DeleteStaleDetailViews`) ya no iteran una vista COM borrada.
Build 0/0 · suite 83 verde. Solo actúa dentro del rollback.

**⚡ LA ADOPCIÓN (misma tarde, orden del usuario)**: `EnableCompositionAuthority=true` +
`EnableInformedViewSuppression=true` + `EnableEmptyDetailRollback=true` (el paquete, como se
midió). **Corrida de confirmación `20260804_124145`** — la primera con authority y supresión
JUNTOS en producción; predicción escrita antes (idéntica a `_120709`: la paridad del authority
no añade cambios) y **CUMPLIDA**: veredicto IDENTICAS (20/20 quality reports) · 5 supresiones
`GATE 100.5.4-A conservacion=OK` · 2 rollbacks · 11 trazas `[ViewAuthority]` · **gate R1
ACTIVO exit 0: Document 70 (−0) · Layout 84 (+2) · Drafting 88 (+1) · Behaviour 80** — los
números exactos de la A/B de la 26ª. La composición humana queda EN PRODUCCIÓN y el
ViewAuthorityEngine es el punto único de decisión de la ruta de pieza. Siguiente: 100.5.5
(estructura) → 100.5.6 (chapa) → SheetPlan.

---

## ADENDA 5 (27ª, tarde) — 100.5.5-R1: EL CONTRATO CERRADO (el engine vuelve a ser el ÚLTIMO escritor)

**La orden del usuario**: no cambiar el criterio de supresión — solo mover su decisión al authority
y eliminar el segundo escritor. Gate principal `mutations_after_resolution = 0`, y después
comprobar que las decisiones siguen siendo las esperadas.

**Lo implementado** (3 puntos, sin tocar `MuteViewPruner` ni el criterio de estructura):
1. `ViewAuthoritySignals.SuppressionDecisions` — la supresión informada entra al engine como
   **señal PROPIA**. A propósito NO es un `PruneProposal`: su juez es la **matriz de cobertura**
   (veredicto del DimensionPlanner + reasignación completa, criterio de la 23ª), de modo que el
   veto de `ExclusiveInfo` **no le aplica**. Los vetos que SÍ le aplican: Required (rechazo con
   conflicto declarado) y suelo.
2. `ViewAuthorityEngine` §5-bis — juzga esas decisiones y las incorpora a la resolución
   (`WithSuppressed("Supresion", …)`): **la resolución ya sale sin la vista**.
3. El ejecutor de `PartSuppressedViews` queda **subordinado** (`&& !EnableCompositionAuthority`):
   con la vía de autoridad activa NO corre — si el engine rechaza una supresión, rechazada queda.
   La atribución pasa a `Autoridad/Supresion −X (informada: reasignación completa)`.
Suite: caso 11 nuevo (la señal no la vetan las aristas · Required la rechaza con conflicto ·
el suelo la rechaza declarándolo). Build 0/0 · suite **83** · detector 40 flags OK.

**LA VERIFICACIÓN — la checklist del usuario, entera** (B Soportación `20260804_141725` ·
B canario `20260804_142652`):

| Comprobación | Resultado |
|---|---|
| **`mutations_after_resolution = 0`** (el gate principal) | ✅ **0 líneas `POST-resolución`** en las DOS corridas (antes: 5 en Soportación · 2 en canario) |
| Atribución nueva | ✅ `Autoridad/Supresion −Frontal` ×5 (Soportación) · ×2 (canario) — un solo dueño declarado |
| Soportación 20/20 | ✅ `Resumen_Corrida.csv` **idéntico plano a plano** vs `_124145`. El comparador solo señaló 1 línea de log: 3 relanzamientos RPC extra (bug conocido, INVENTOR_BUGS §RPC) que duplicaron un renglón de «radial añadida» en el Tubo — mismo plano final |
| Canario 25/25 | ✅ **IDENTICAS** vs A′ `_132653` (líneas clave incluidas) |
| P014 · P100 | ✅ sin cambio (96 y su mejora, dentro del Resumen idéntico) |
| Supresiones 5/5 | ✅ Soportación 5 decididas · canario 2 (P014 · P100) |
| Conservación | ✅ `GATE 100.5.4-A conservacion=OK` en las 5 + las 2 |
| Composición física de Fijacion 80 | ✅ `vistas: 3` (Lateral+Superior+iso) · `detalle_vistas: 0` |
| **Gate R1** | ✅ **exit 0 con los números EXACTOS de la adopción**: Document 70 (−0) · Layout 84 (+2) · Drafting 88 (+1) · Behaviour 80 |
| Banco (canario) | ✅ los mismos 5 (4 declarados + P014): el arreglo de contrato no añade ni quita rojos |

**La propiedad que se buscaba, demostrada**: el cambio arquitectónico **no alteró
gratuitamente ni una sola cifra** del comportamiento ya medido. `ViewAuthority` vuelve a ser el
último escritor de la ruta de pieza.

**⚠️ Hallazgo 4 (nuevo, NO corregido — cambia salida y exige su medida)**: el contador de dueños
de la traza parte el texto por el primer espacio, así que `Autoridad/Supresion` y `Autoridad`
cuentan como **dos dueños** ⇒ `authority_conflict=YES` en los 5 planos suprimidos cuando ya solo
hay UNA autoridad (el valor no cambió respecto a antes de R1 —antes eran `Autoridad` y `???`—,
pero ahora es un FALSO positivo: es justo la métrica que certifica lo que R1 demuestra).
Corrección de una línea: contar el dueño como el token anterior a `/` (vale igual para
`Autoridad/Poda` de estructura). Verificación: corrida esperando scores idénticos y
`authority_conflict=no` en esos 5. Queda GATEADO por disciplina: `.quality.txt` es salida.
