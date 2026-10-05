# AUDITORÍA DE AUTORIDAD — quién decide qué, medido contra el código (99ª, 2026-08-03)

> **8ª entrega del usuario**: *«coged cada decisión que toma el sistema y clasificadla; el
> objetivo es encontrar decisiones DUPLICADAS. Si dos módulos pueden decidir lo mismo, no se
> implementa la siguiente funcionalidad»*. Esta auditoría se hizo el mismo día, con el código
> delante y las medidas de la 98ª-99ª como evidencia. Gobierna la FASE 99 (RESUMEN_98_Y_PLAN_99).

## LA TABLA (autoridad debida · quién decide HOY · duplicidades)

| Decisión | Debería decidir | Quién decide HOY (código real) | Duplicidad |
|---|---|---|---|
| **Qué vistas necesita el plano** | ViewPlan | **CINCO mecanismos**: receta de estrato (`EffectiveViewsForLevel`) · rejilla estándar (`BuildPartGridViews`/`PlanStandardGridViews`) · `MinimalViewsAllowed` (E9, OFF) · reposición de taladros (`ComputePartGridCells`, OFF tras A/B) · poda de mudas tardía (`MuteViewPruner`, estructura) | 🔴 **×5** |
| **Importancia de una vista** | ViewPlan (por pieza) | Tabla FIJA `Frontal>Lateral>Superior>Trasera` (`PartDimensionPipeline.ViewPriority`) + `GrowthOrder` de E9 + «la menos importante» del selector de taladros | 🔴 **×3, y dogmática** — Fijacion 80: el humano conserva Lateral y prescinde de Frontal |
| **Qué cotas deben existir** | DimensionPlan | El embudo del pipeline: Retrieve (única fuente) → perfil (`FilterBySemantics`) → suelo semántico → dedup → validación → presupuesto (120) → redundancia ISO 129 → migración a detalle. **7 llamadores de borrado** (hoy trazados por `[BorradoCota]`) | 🟠 filtros en serie, sin propietario único (R3/F-06) |
| **Repetición de cotas** | DimensionPlan (`RepetitionPolicy`: CanRepeat · Reason · PreferredView) | `MaxCopiesPerDimensionValue = 1` — **prohibición en SELECCIÓN** | 🔴 regla en capa equivocada (corpus: humano repite 37 % vs motor 12,5 %) |
| **Vista propietaria de una cota** | DimensionPlan | ✅ `DimensionViewAssignmentPlanner` (Core) — desde la 98ª TAMBIÉN la regla del Ø (`MatchesHoleView`) | 🟢 **única autoridad** (de las pocas limpias) |
| **Qué merece detalle** | DetailPlan | `DetailClusterPlanner` (densidad 0,35) + **trigger de saturación** (presión ≥1 ⇒ mínimo 2) | 🟠 ×2 disparadores, ambos de presentación |
| **Dónde va el detalle** | DetailPlan (sobre zonas del SheetPlan) | `SearchSpot` (6 posiciones fijas) + `DetailPlacementPlanner` P1 (OFF: sin material) + **`MoveDetailViewsOffTable`** (reposición post-hoc) | 🔴 **×3** |
| **Zonas de la hoja** | SheetPlan | **NADIE** — emergente: la tabla era «obstáculo estructurador» (quitar la banda: P010 94→75), cajetín y márgenes son const | 🔴 capa ausente |
| **Tamaño de hoja / escala** | SheetPlan | La ESCALADA («la primera vuelta que cabe») + `AdjustScalesToFit` + salto por densidad (PERF-4) | 🔴 el layout decide composición (§22.4 medido) |
| **Posición final de cada texto** | Layout | `DimensionLayoutOptimizer` ✅ … pero DESPUÉS recolocan `DimensionTextAligner`, rescates y reubicación a regiones libres (fuera de la función de coste) | 🟡 post-pasadas sin coste — aceptable, vigilar |
| **Si el resultado cumple** | QA | ✅ QA + banco + gate R1 | 🟢 limpia (y R1 ya disparó su primer rechazo real) |
| **Cómo corregir** | El planner responsable | **VARIAS capas**: escalada (crece hoja) · rescates · reubicación · ⚠️ **`EnableQaActionLoop` (ON desde la 79ª)** — el QA realimentando al layout = *el QA decidiendo cómo arreglar*, la violación literal de la tabla de autoridades | 🔴 **×4, una de ellas doctrinalmente prohibida** |

## Los tres hallazgos que la tabla destapa

1. **La composición de vistas tiene 5 decisores y ninguno es dueño** — por eso el parche de
   taladros falló como falló: era el sexto.
2. **⚠️ `EnableQaActionLoop` lleva ON desde la 79ª y contradice la autoridad del QA** («dice si
   cumple, no decide cómo arreglarlo»). No se toca sin A/B — pero es el candidato nº 1 a medir
   cuando la moratoria del optimizador se levante: apagarlo es EXACTAMENTE la separación.
3. **Las dos autoridades ya limpias** (vista propietaria · el juicio del QA/gates) son las dos
   piezas movidas/armadas esta misma tanda — la dirección funciona.

## Consecuencia operativa (regla del usuario)

*Si dos módulos deciden lo mismo, no se implementa la siguiente funcionalidad.* ⇒ El ViewPlan
observacional (FASE 99.2) no añade un sexto decisor: **consolida en observación** lo que los cinco
deciden hoy (declarar, comparar, medir divergencia) y solo después sustituye. Ídem DimensionPlan
(99.3) con los 7 borradores ya trazados, y SheetPlan (99.4) con las zonas.

## 🔍 Revisión visual — los 5 canarios y LA PREGUNTA (para el usuario, con Inventor)

Corrida experimental vigente (sin tabla): `output\20260803_103918`. La pregunta en cada plano NO es
«¿dónde está mal esta cota?» sino **«si yo fuera el delineante, ¿qué decisión habría tomado ANTES
de colocar la primera cota?»**:

| Plano | Por qué está en la lista |
|---|---|
| `01.02_…P010` | Máximo problema de composición (75; cruces 3→10 sin tabla; la exiliada de 29 cm) |
| `03.01_…P004` | Comportamiento de hoja/escala (94; leader 50→78 en la A/B de alcance) |
| `02_…P011` y `01.05_…P016` | Donde QUITAR la tabla mejoró (→100): ¿qué hacía la tabla ahí? |
| `01.09_…P100` | El de taladros (1 agujero; `[ViewPlan] Required:Top` declarado) |
| `01.08_…P019` | El limpio (~98-100): ¿qué decidió bien el sistema sin saberlo? |

---

## 🗺️ MAPA DE AUTORIDAD VIVO (9ª entrega — se actualiza en cada tanda; el «Estado» es la columna que importa)

| Decisión | Decisor actual | Evidencia | Decisor futuro | Estado |
|---|---|---|---|---|
| Vistas necesarias | ×5 | A/B taladros + logs + **traza en las 3 rutas (100.4)** | ViewPlan | **Observación completa** (`[ViewPlan]` + déficit + `[Composicion]` en pieza·chapa·estructura) |
| Importancia de vista | ×3 (tabla fija) | Fijacion 80 | ViewPlan | Observación (falta importancia por pieza) |
| Cotas existentes | pipeline (embudo) | `[BorradoCota]` | DimensionPlan | **Instrumentando** |
| Repetición | `MaxCopies=1` | corpus 37 %/12,5 % | DimensionPlan (`RepetitionPolicy`) | Pendiente → observación |
| Qué merece detalle | ×2 (densidad+saturación) | corpus / A-B | DetailPlan | Pendiente |
| Posición de detalle | SearchSpot + planner (OFF) | P010, caso C | DetailPlan | P1.b (99.7, tras SheetPlan) |
| Zonas de hoja | **nadie** | tabla OFF (94→75) | SheetPlan | **Ausente → 99.4 observacional** |
| Hoja/escala | escalada | §22.4 | SheetPlan | Pendiente |
| Posición de texto | Optimizer + post-pasadas | A/B alcance | Layout | Moratoria |
| Corrección | QA-loop + rescates + escalada | arquitectura | planner responsable | **Crítico → A/B 99.5** |

## 🚦 EL GATE DE ARQUITECTURA (obligatorio antes de CUALQUIER cambio nuevo)

Todo cambio responde ANTES de escribirse:
1. ¿Qué decisión introduce? · 2. ¿Quién es su propietario? · 3. ¿Quién la toma HOY? ·
4. ¿Existe OTRO decisor? · 5. ¿Qué evidencia tiene el propietario nuevo? · 6. ¿Cómo se medirá
la sustitución?
**Si la respuesta a la 4 es «sí» → no se implementa** (se consolida en observación primero).

## La A/B del `EnableQaActionLoop` (99.5) — diseñada, no lanzada

A = ON (vigente desde la 79ª) · B = OFF. Métricas: score · cruces · solapes · leaders ·
composición · escala · vistas · cotas · detalles · banco · R1. **Y la que importa**: ¿QUÉ
decisiones cambia el QA? — `QA detecta X → acción Y → ¿quién debería haber decidido Y?`.
«QA mueve cota» = violación · «QA informa y el plan cambia el requisito» = arquitectura correcta.

## ⚠️ La precaución que gobierna todo (9ª entrega)

**«Hemos creado ViewPlan» ≠ «ViewPlan ya sabe decidir».** Hoy ViewPlan es un observador formal de
decisiones que sigue tomando el sistema antiguo — y así debe seguir: mejor unas tandas con un
ViewPlan «tonto pero honesto» que 20 añadiendo reglas listas que dupliquen autoridad. El objetivo
de la 99ª NO es acotar mejor: es demostrar, decisión a decisión, quién decide hoy y qué tendría
que decidir el delineante artificial.

---

## 🗺️ FASE 100.2 — EL MAPA REAL DE AUTORIDAD (13ª entrega; en construcción con corridas)

**Regla CONGELADA (13ª entrega)**: *no se elimina autoridad duplicada porque un módulo «parezca»
redundante — solo tras demostrar mediante `CompositionDecisionTrace` que otro módulo puede asumir
su decisión SIN pérdida de información*. Los cinco (Recipe·Grid·Taladros·E9·Pruner) pueden tener
CONOCIMIENTO de vistas; solo uno podrá decidirlas — el conocimiento se traslada como señal
(`PreferredViews/RequiredViews/ForbiddenViews + Reason`), jamás se borra.

**La distinción que gobierna la lectura de cada mutación**: ¿la segunda decisión CONTRADICE una
decisión ya tomada (mutación real, p. ej. `Receta +Lateral · Taladros −Lateral` sobre la MISMA
entidad) o COMPLETA una no tomada (complementación)? Son arquitectónicamente opuestas — el
snapshot por etapas existe para separarlas.

**Métricas**: `composition_decision_mutations` (cuántas) + `composition_authority_owners`
(cuántos módulos distintos — 1×3 mutaciones ≠ 3×1) + `authority_conflict`.

### Mapa (se rellena con las corridas de la 100.2)

| Plano | planned | Mutaciones | Módulos | Conflicto | Lectura |
|---|---|---|---|---|---|
| Canario (piezas no-chapa, `20260803_124353`) | F+L+S+T | **0** | 0 | no | Sin receta de familia ⇒ nadie recorta — «limpio en ESTE caso», no arquitectura limpia |
| Canario 18 chapas (`20260803_134224`) | según clasificación (Flat/Bent) | **1 en total: P008 `Escalada +Desarrollo B`** (gemelo por saturación); 17/18 con 0 | ≤1 (Escalada) | no | La CLASIFICACIÓN es la única autoridad de arranque en chapa (receta/taladros/E9 no aplican por construcción); el único mutador posterior es el peldaño de saturación, declarado |
| Estructuras E01·E02·E03 (`20260803_134224`) | F+L+T+S | **1 por plano: `PodaTardia −Trasera`** (conjunto acotado: 0 — el criterio por nivel la conserva) | 1 (MuteViewPruner tardío) | no | El régimen vigente (96ª + suelo 3) actúa DESPUÉS de acotar — el mutador conocido, ahora medido y atribuido |
| Soportación 10 estructuras (`20260803_135118`) | F+L+T+S | **1 por plano: `Perfil/Politica −Superior`** (en la corrida la etiqueta dice «Politica») | 1 (Perfil→EffectiveViews) | no | Quien recorta aquí es el PERFIL documental de montaje (sin `consumo_delineante` en el informe ⇒ el conocimiento NO actuó); la Trasera lleva cotas y la poda no la toca |
| Soportación 12 piezas no-chapa (`20260803_125543`; **reproducido exacto en `_135118`**) | F+L+S+T | **2 por pieza, IDÉNTICAS: `Receta −Superior · Receta −Trasera`** | **1 (Receta)** | módulo-vs-módulo: **no** (los demás mutadores están OFF tras sus A/B) | ⭐⭐ ver el cruce de abajo |

### ⭐⭐ EL RESULTADO DE LA 100.2 — el cruce Required × mutaciones (caso C, medido)

Con los flags vigentes, **la Receta es el ÚNICO mutador efectivo** de la composición de pieza
(owners=1 en las 12). No hay conflicto módulo-vs-módulo… pero el cruce con los `[ViewPlan]`
declarados destapa el conflicto REAL — **decisión contra REQUISITO**:

| Required declarado (taladros) | Piezas | ¿La Receta lo elimina? |
|---|---|---|
| **Top** | 403 Placa 80 · 405 Pilar · 407 Placa Riostra · **402 Fijacion 80** · 404 Placa viga | 🔴 **SÍ — las 5** (`Receta −Superior` elimina la vista Required) |
| Front | 406 · 408 · 401 · IPE 180 · L50 | 🟢 sobrevive (Frontal se conserva) |
| Right | DIN 125 | 🟢 sobrevive (Lateral) |

**5 de 12 piezas (42 %) con MUTACIÓN REAL contradiciendo un requisito declarado** — no
complementación: la Receta decide sin que el Required ni participe. Es exactamente el mecanismo
que la A/B de taladros sufrió a ciegas (Fijacion 80 está entre las 5) — ahora medido, atribuido
y por plano, con todos los flags en su estado vigente. **El diseño de la 100.3 queda dictado por
el dato**: ViewPlan único no es «quitar la Receta» — es el árbitro donde la Receta aporta su
Preferred (estadística del delineante) y los taladros su Required (geometría), y el conflicto
Top-vs-recorte se RESUELVE una vez, con motivo, en lugar de ganarlo siempre quien muta el último
(o el único que queda encendido). ~~Pendiente de la 100.2: trazas de chapa y estructura.~~
**Hecho en la 100.4 (abajo).**

---

## 🗺️ FASE 100.4 — EL MAPA DE CHAPA Y ESTRUCTURA (con corridas, 03-08 tarde)

**Instrumento**: la traza `[Composicion]` extendida a las dos rutas que faltaban — chapa
(`PartDrawingBuilder`, planned = la CLASIFICACIÓN Flat/Bent/Complex) y estructura/conjunto
(`StructureDrawingBuilder`, snapshots en `BuildStandardGridViews`: planificada → Perfil/Política →
poda persistida → secciones, cruzados con la hoja GUARDADA). Toda resta que ninguna etapa explica
sale como `???` — el decisor desconocido es lo que se busca. **Solo observación, y validado como
tal: 25/25 planos del canario (`_134224` vs `_124353`) y 20/20 de Soportación (`_135118` vs
`_125543`) con score IDÉNTICO plano a plano.** Build 0/0 · suite 79 bloques.

### La respuesta a LA pregunta (*¿quién puede modificar la composición después del plan?*)

| Ruta | Autoridad de arranque | Mutadores con capacidad EFECTIVA (medidos) | Mutadores latentes (no actuaron) |
|---|---|---|---|
| **Chapa** | Clasificación (Flat/Bent/Complex) — receta, taladros y E9 NO aplican por construcción (`sheetMetal == null` los condiciona a todos) | **Escalada** (gemelo por saturación): 1/18 planos (P008 `+Desarrollo B`) | El **bucle QA (F9)** puede armar los detalles agresivos — hoy los armó siempre `escalada-chapa` (P010·P021·P022), nunca el QA-loop |
| **Estructura** | Rejilla estándar (F+L+T+S) | **Perfil→EffectiveViews** (Soportación: `−Superior` en 10/10) · **MuteViewPruner tardío** (canario: `−Trasera` en E01·E02·E03) | **Sección** (la A-A borra la Trasera — 0 secciones en estas corridas) · política del conocimiento (solo con consumo activo) · poda previa (OFF tras sus 2 A/B) |

### Los tres hallazgos de la 100.4

1. **La chapa es la ruta LIMPIA del sistema**: una sola autoridad de arranque (la clasificación),
   un solo mutador posterior (el peldaño de saturación de la escalada, declarado y con motivo), 0
   conflictos en 18 planos. La única duplicidad es LATENTE: la palanca de detalles agresivos tiene
   DOS brazos (reintento de chapa plana · bucle QA) — hoy solo actuó el primero.
2. **La estructura tiene la autoridad REPARTIDA POR TERRENO, no en conflicto**: en el mismo
   binario y con los mismos flags, quién muta depende del proyecto — el perfil recorta la Superior
   en Soportación (montaje = 3 vistas) y el Pruner tardío quita la Trasera muda en el canario. Por
   plano owners=1 y conflicto=no en TODOS, pero la decisión «qué vistas lleva una estructura»
   tiene **tres módulos con capacidad efectiva** (Perfil/Política · Pruner · Sección) y ninguno
   conoce a los otros. Es la misma enfermedad que la ruta de pieza en fase temprana — sin el caso
   C (nadie contradice un Required aquí porque en estructura NADIE declara requisitos todavía).
3. **Ningún `???` en 45 planos**: no existe ningún decisor de composición fuera de este mapa en
   las rutas medidas. El inventario de la tabla de la 99ª queda VERIFICADO por corrida, no por
   lectura de código.

### Formulación disciplinada (como la de la 100.3)

«El mapa de decisores de composición está COMPLETO para las tres rutas (pieza · chapa ·
estructura), con cada mutación medida y atribuida.» Lo que los datos aún NO soportan: que el
conflicto decisión-contra-requisito exista fuera de la ruta de pieza (en estructura no hay
Required declarados que contradecir — el equivalente del caso C solo podrá medirse cuando el
ViewPlan observacional llegue a esa ruta). Corridas: `20260803_134224` (canario) ·
`20260803_135118` (Soportación). ⚠️ En los `.quality.txt` de estas dos corridas la etiqueta dice
`Politica −X`; desde `796ff97` el código emite `Perfil/Politica −X` (medido: era el
perfil — sin `consumo_delineante`, el conocimiento no actuó).

---

## 🧊 16ª ENTREGA — la lectura del usuario sobre la 100.4 y EL RECORRIDO CONGELADO

**La lectura que gobierna**: la arquitectura NO tiene el mismo problema en las tres rutas —
piezas tienen candidato real a autoridad de resolución (árbitro 100.3 probado) · chapa está casi
limpia (no necesita reescritura) · **estructura es el problema arquitectónico principal**
(autoridad repartida). Y la precaución que lo acompaña: **`authority_conflict=no` NO demuestra
autoridad única** — demuestra solo que en esas corridas no hubo dos módulos actuando a la vez
sobre la misma composición (owners=1 por plano ≠ un solo dueño).

**La pregunta correcta para la 100.5** (no mover la PodaTardia detrás del ViewPlan — eso sería
arreglar el síntoma): *¿por qué Perfil/Política tiene PERMISO para eliminar una vista que forma
parte de la composición requerida?* La frontera arquitectónica es el **CompositionPlan**:
ViewPlan decide QUÉ vistas deben existir; CompositionPlan decide CÓMO se compone conceptualmente
ese conjunto (dominante · subordinadas · detalles · suprimidas); el DÓNDE físico sigue siendo de
SheetPlan/Layout. El dato de P100 (revisión humana: «la vista circular dominante, las laterales
subordinadas») es EXACTAMENTE una decisión de composición que este modelo debe poder expresar
sin coordenadas (`PrimaryView=Top · Supporting=… · Iso=Auxiliary`).

**Formulación disciplinada**: «CompositionPlan será el CANDIDATO a frontera de autoridad de
composición» — NO «la autoridad única». Antes debe demostrar que representa las decisiones de
pieza, las preferencias de chapa, las restricciones de estructura, los detalles y las
excepciones; y sobre todo que distingue **complementación** (Receta añade `Preferred:Right` —
permitida) de **mutación** (Receta elimina `Required:Top` — produce `authority_conflict=YES` o
resolución explícita, **jamás desaparece en silencio**).

**El recorrido congelado (orden exacto del usuario)**:
1. **100.3**: inspección visual 5 canarios (🙋) → A/B no-regresión (canario, flag ON, árbitro
   INERTE) → adopción.
2. **100.4**: ✅ cerrada como observacional; los mutadores medidos NO se tocan (PodaTardia ·
   Perfil · Política · Escalada · QaActionLoop · LocalPressure · SheetHeatMap).
3. **100.5.1** ✅ CompositionPlan como MODELO, sin cambiar comportamiento
   (`Core/Layout/CompositionPlan.cs`: Views R/P/O · PrimaryView · SecondaryViews ·
   AuxiliaryViews · DetailViews · SuppressedViews · Constraints · Reasons · AuthorityTrace ·
   la frontera complementación≠mutación como contrato de tipo; inmutable; 8 casos de suite).
4. **100.5.2** ✅ alimentado desde `ViewPlanner.Resolve()` (`FromResolution`; solo Core+tests,
   ningún generador lo consume).
5. **100.5.3** conectar PIEZAS primero (la ruta con 100.3 positivo) → **100.5.4** comprobar que
   la composición no puede mutarse después → **100.5.5** estructura al mismo contrato (con
   Soportación como canario de la fase: `Required:Superior` vs `Perfil −Superior` es el caso
   real) → **100.5.6** chapa al mismo contrato.
6. Solo después: **100.6** reabrir lo congelado.

**La conclusión de la 100.4 que este recorrido conserva**: unificar el CONTRATO de composición,
no reescribir los generadores. Doctrina intacta: observar → localizar autoridad → demostrar
conflicto → trasladar autoridad → medir → adoptar.

---

## ✅ CHECK 2 DE LA ADOPCIÓN 100.3 — CUMPLIDO (corrida `20260803_142824`)

Canario con `EnableViewPlanArbitration=ON` contra la base `_134224` (mismo binario, un cambio
por corrida): **25/25 scores idénticos plano a plano · 0 mutaciones `ViewPlan +` · resolución
explicable en P100/P014** (`required_preserved=YES · conflicts_resolved=0`; `preferred_applied=NO`
es lo CORRECTO aquí — sin receta no hay Preferred que aplicar) · mismas mutaciones que la base
(PodaTardia ×3 · gemelo P008). **El árbitro es INERTE donde no hay conflicto** — el flag vuelve a
OFF y la adopción queda REVERSIBLE hasta la orden explícita del usuario. Los 4 criterios técnicos
(los dos primeros medidos en la A/B `_130913`, los dos últimos aquí) están cumplidos; **falta el
check humano**: la inspección visual de las 5 piezas — una métrica perfecta no demuestra que la
composición sea profesional.

## 🧭 17ª ENTREGA — el giro a FABRICACIÓN: propósito, P100 y el orden nuevo

**El cambio de pregunta**: ya no «¿quién muta?» (respondido: 100.4 cerrada; no se instrumenta más
autoridad salvo contradicción real) sino **«¿qué necesita saber CompositionPlan para producir la
composición que elegiría un delineante para un plano de fabricación?»**.

**`Purpose` en el modelo (✅ hecho)**: cada vista puede declarar PARA QUÉ está
(`ViewPurpose` + vocabulario sugerido `define_form · define_thickness · define_holes ·
define_local_geometry · visual_reference`, abierto — lo prohibido es no tener porqué). El paso
de pensar «Top, Front, Right…» a pensar «esta vista existe porque necesito representar X». Un
propósito sobre vista no compuesta se declara como dogma en la traza, jamás se añade.

**El orden congelado tras la corrida (11 pasos de la 17ª)**: 1 ✅ no-regresión → 2 🙋 inspección
visual → 3 adopción (orden del usuario) → 4 ✅ 100.4 cerrada observacional → 5 ✅ CompositionPlan
completo (con Purpose) → 6 ✅ alimentado desde `Resolve()` → 7 **P100 como canario de
COMPOSICIÓN** (ficha en FICHAS_CANARIOS) → 8 triple cruce Motor / CompositionPlan / Delineante →
9 **matriz de cobertura de información** (característica fabricable → vista necesaria → cota →
referencia → ¿cubierta?) → 10 **DimensionPlan** (la cadena: qué fabricar → geometría funcional →
qué comunicar → en qué vista → referencias → cotas necesarias → redundantes → distribución — el
sistema está avanzado en la última pregunta y verde en las primeras) → 11 solo entonces
recalibrar Layout (LocalPressure, leaders, márgenes…): *colocar profesionalmente una decisión ya
tomada*, no descubrirla con el optimizador.

**Congelado explícito de la 17ª (no tocar)**: LocalPressureCost · HeatMap · P1.b · QaActionLoop ·
P2/P3 · reglas específicas P010/P100/P019 · PodaTardia · optimizadores nuevos.


## 🏛️ 27ª ENTREGA (2026-08-04) — EL MAPA DESPUÉS DE LAS ADOPCIONES Y DE LA 100.5.5

**Ruta de PIEZA — RESUELTA EN PRODUCCIÓN**: `EnableCompositionAuthority=true` (orden del
usuario, 27ª) — el `ViewAuthorityEngine` es el punto único; la Receta/taladros/propuestas entran
como señales y la supresión informada (100.5.4, también adoptada) ejecuta la composición humana
con gate de conservación. Confirmado: Soportación `_124145` (R1 exit 0) · canario A′ `_132653`
(P014/P100 suprimen Trasera con conservación OK; P014 Document +2).

**Ruta de ESTRUCTURA/CONJUNTO — ⚡ CONTRATO ADOPTADO (28ª, 05-08, orden del usuario)**:
`EnableStructureCompositionAuthority` **=true EN PRODUCCIÓN**, confirmado en `20260805_091923`
(Resumen idéntico 20/20 · 10 `[ViewAuthority] estructura` · `Autoridad −Superior` · 0
POST-resolución · gate R1 exit 0). **El engine decide DOS de las tres rutas; solo CHAPA queda
fuera.** El detalle de su diseño, tal como se implementó y midió, era: el Perfil pasa de MUTADOR a señal
`ProfileAllowed` (la pregunta de la 16ª, respondida en código: NO tiene permiso — informa) y la
PodaTardia pasa de borrar a PROPONER (el engine juzga; el criterio POR NIVEL del usuario viaja
en las señales: exclusivas = criterio de conjunto · en montaje manda la cota). Paridad medida:
Soportación 20/20 · canario 25/25 IDENTICAS, atribución `Autoridad −Superior` /
`Autoridad/Poda −Trasera`. La Seccion queda FUERA del contrato, declarada.

**Ruta de PIEZA — CONTRATO CERRADO (100.5.5-R1, verificado)**: la supresión informada era el
ÚLTIMO escritor residual (escribía DESPUÉS de la resolución del engine, de ahí los
`??? −X POST-resolución` de las corridas `_124145`-`_132653`). Desde R1 entra al engine como
señal PROPIA — su juez es la MATRIZ de cobertura, no el veto de aristas exclusivas (que sigue
siendo el juez de las propuestas de PODA: dos mecanismos distintos, así quedan) — y el ejecutor
queda subordinado. **`mutations_after_resolution = 0` medido en Soportación y canario, con el
gate R1 exit 0 en los números exactos de la adopción.** ⇒ En la ruta de pieza, `ViewAuthority`
es la autoridad ÚNICA **y el último escritor**.

~~**Ruta de CHAPA — la única sin contrato**~~ ⚡ **CERRADA (28ª, 05-08): `EnableSheetMetalCompositionAuthority`
ADOPTADO** — la clasificación declara el **techo** (`MaxOrthos`) y el desarrollo **GEMELO** entra
como `AdditionProposals` que el engine juzga. A/B de paridad positiva (IDENTICAS 25/25 · 0
POST-resolución · 1 `Autoridad/Adicion` + 3 «RECHAZADA por techo»).
⇒ **✅ PROBLEMA 1 CERRADO: las TRES rutas bajo contrato** y las 11 señales del engine con
productor real.

## 🏛️ ACTUALIZACIÓN 30ª (2026-08-06) — lo que cambia en esta tabla

- **«Qué vistas necesita el plano» (la fila 🔴×5)**: entra un decisor **nuevo y legítimo**, el
  **`BendViewSelector`** (⚡ADOPTADO), pero **no suma duplicidad**: no decide por su cuenta —
  emite `Required "Plegada"` al `ViewAuthorityEngine`, que es quien resuelve. Es el patrón que
  esta auditoría pedía: *un selector por regla de oficio, la autoridad en el engine*. Mismo
  contrato que `HoleViewSelector`.
- ⚰️ **Una duplicidad se puede BORRAR**: la «reposición de taladros» (`EnableHoleViewSelection`,
  OFF) no solo está apagada — es **inerte por construcción**: sus dos consumidores exigen
  `!EnableCompositionAuthority` y `!EnableGlobalViewAssignment`, **ambos ON en producción**.
  Encenderla no haría nada ⇒ es una **trampa de medida**. Su relevo (`ArbitrationRequiredView`)
  está vivo y verificado. ⇒ la fila baja de **×5 a ×4** en cuanto se ejecute el borrado.
- ⚠️ **Y una autoridad que la 30ª descubre SIN dueño**: **cuántas ortogonales lleva una chapa**.
  El `techo = 1` está escrito a mano en `PartDrawingBuilder:489` para las dos clases, y **C2
  midió que el corpus lo contradice en 9 de 9 pares**. Hoy no lo decide un plan: lo decide una
  constante. Frente: PLAN_COBERTURA_VISTAS_100 §7.

⚠️ **La medida que este mapa debe recordar (hallazgo 3 de la 27ª)**: la base R1 del canario en
`banco-behaviour.csv` está DESFASADA de los dibujos actuales (Doc 71 real vs 75 base; deriva
P011/P004 desde la ref 31-07, lado Behaviour del tabla-OFF nunca medido — el código de medida
re-produce la base EXACTA sobre la ref). Hasta la decisión (ligada al banco 99ª / SheetPlan),
todo gate R1 de canario se cierra PLANO A PLANO.
