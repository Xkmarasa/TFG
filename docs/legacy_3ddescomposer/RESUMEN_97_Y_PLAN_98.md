# RESUMEN DE LA 97ª Y PLAN DE LA 98ª

> Escrito el **2026-07-31** durante la 97ª. ⚠️ **SUPERADO (03-08)**: el punto de entrada vigente es
> [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md) → [RESUMEN_98_Y_PLAN_99.md](RESUMEN_98_Y_PLAN_99.md).
> Lo anterior: [RESUMEN_96_Y_PLAN_97.md](RESUMEN_96_Y_PLAN_97.md).

> ## 📌 ESTADO DE SU «PARTE 2» (cotejo 03-08): P0 taladros ⛔ (gate R1 exit 3; superado por el
> árbitro 100.3, positivo/OFF) · P1 agrupaciones ⏳ (PENDIENTES 0.5, destino `RepetitionPolicy`) ·
> P2 E9 ⏳ (subordinado a FASE 100) · P2-bis RowConstraint ⛔ (A/B negativa, PENDIENTES §6 —
> su maquinaria se REUTILIZÓ: patrón de los tiers y del árbitro) · P3 PRO-al-coste ⛔ (cerrado
> por el corpus 227) · P4 R2/F-06/R5/L1: **R5 hecho** (`[BorradoCota]`), resto absorbido por
> DimensionPlan/CompositionPlan · P5 directiva 🏛️ → desarrollada en
> [PLAN_SEPARACION_PLANNER_LAYOUT.md](PLAN_SEPARACION_PLANNER_LAYOUT.md) y en ejecución (FASE 100).
> Los «interruptores al cerrar la 97ª» de abajo NO son el estado vigente (taladros y RowContract
> volvieron a false con medida; la tabla de pieza está desactivada por orden).

## 🚦 EMPEZAR AQUÍ

1. `git log --oneline -3` y `git status` — **hay sesiones en paralelo**.
2. `./tools/CI.ps1` → debe salir **TODO OK**.
3. ⏩ **El paso a paso está en [PLAN_EJECUCION_98.md](PLAN_EJECUCION_98.md)**, que empieza por los
   **cinco reverts de la 97ª y qué tendría que cambiar para volver a probar cada uno**.

**Estado del árbol**: último commit `e507f05` (⚠️ **SIN PUSHEAR**) + 96ª y 97ª **sin commitear**.
> ⚡ *Actualización 04-08 (100ª-bis)*: **RESUELTO** — todo commiteado y pusheado en `796ff97`.
Build 0/0 · suite **76 bloques** · CI TODO OK · banco **ROJO en 3 planos** (precio declarado de las
reglas de ancla — decisión pendiente del usuario).

**Interruptores al cerrar la 97ª**: `EnablePruneMuteViews` **ON** (suelo ≥3) · `EnableHoleViewSelection`
**ON** (por orden del usuario, sin A/B) · `EnableScaleAwareAnchorFilter` · `EnableAnchorSearchWidening`
· `EnableRelocateOnCrossing` · `EnableRowContract` **ON** (sin A/B) · `EnablePrunePreLayout` **OFF**
(medido dos veces) · `MinimumEdgeModelCm = 3,0` (sin calibrar) · `MaxCopiesPerDimensionValue = 1`.

---

## PARTE 1 — LO QUE SE HIZO (97ª)

### 1.1 ✅ P1 ejecutado — y la confirmación se convirtió en corrección

- **Depósito: delta 0 por INACCIÓN.** Exit 0 en los 4 ejes, pero el comparador casa **1 plano de
  28** (el conjunto, donde la poda declara «no se poda ninguna»). La corrida no podía decidir.
- **Atribución plano a plano en el canario**: el «+1 en el borde del ruido» de la 96ª era **efecto
  real** — suben exactamente los 3 planos podados (Document **+3/+2/+3**) y los otros 7 emparejados
  salen idénticos.
- **Soportación destapó el daño oculto**: media «−1, dentro de tolerancia» escondiendo **−8** (hoja
  3→1 ortogonales), **−5** (3→2) y **+5** (3→2, su gemela). El signo con ≤2 supervivientes es una
  moneda al aire.
- ✅ **SUELO ≥3 adoptado** (`MuteViewPruner.minOrthosAfterPrune`), con las DOS predicciones escritas
  antes de medir cumplidas al punto: canario **84·75·89·87** + banco OK · Soportación
  **80·70·87·82** = su línea base exacta.

### 1.2 ⛔ Dos afirmaciones de la 96ª, corregidas con el código delante

1. **«Re-planifica la rejilla» era falso**: el regrid colgaba de `EnableMinimalViewStart` (OFF) ⇒
   inalcanzable; en `StructureDrawingBuilder` —donde la poda actúa— nadie re-planificaba.
2. **El QA era CIEGO a la poda**: el informe se construía antes de podar (el mismo `.quality.txt`
   decía `vistas: 5` y enumeraba 3). El «score idéntico / banco verde» estaba garantizado por
   construcción — no era evidencia. El único juez que veía la poda era el Behaviour.

### 1.3 ⭐ El ORDEN de la generación (diagnóstico y orden del usuario)

*«Primero extraer las cotas, después clasificarlas en su vista, después descartar las vistas sin
cotas, y ya después calcular la colocación.»* Confirmado contra el código y contra la medida — el
daño de la poda tardía era **el hueco**, no el recorte. Implementado:

- **`ViewLayoutPlanner.PlanStandardGridViews(…, orthoNames, includeIso)`** (Core puro, 7 casos): la
  rejilla estándar para N vistas que **montaje/conjunto no tenían**. Con 4 = histórica idéntica al
  cm; con 3, la inferior a todo el ancho; con ≤2, una fila a altura completa.
- **Peldaño de poda previa** (`EnablePrunePreLayout`) en la escalada, tras `produceDimensions`.
  ⛔ **MEDIDO Y RECHAZADO — flag a `false`**, y es el hallazgo más útil del día. Las **dos**
  variantes dan resultado **idéntico** (83·74·88·87 · banco rojo · E03 unión 2 de 4 y 3 de 6):
  v1 regenerando las cotas y v2 **sin regenerar nada** (moviendo las vistas con `view.Position`).
  ⇒ mi hipótesis inicial («regenerar pierde cotas») era **falsa**.
  ⭐ **La causa real, trazada en el log**: podar libera sitio, así que **el plano deja de crecer de
  hoja**. E03 con poda tardía hace **4 vueltas** (A3 1:20 → redistribución revertida por la guardia
  → **crece a A2** → cabe a **1:10**); con poda previa hace **1** y se queda en **A3 1:20**. Era la
  hoja mayor —no la vista— la que daba sitio a las cotas de unión. Y `unionCoverage` se sobrescribe
  cada vuelta, así que el informe refleja la última. Es una **disyuntiva de oficio** (A2 con vista
  muda y más cotas de montaje vs A3 sin ella y menos), no un bug. ARQUITECTURA §22.4.
- **Taladros cableados** (`EnableHoleViewSelection`, OFF hasta su A/B): (1) composición — reponer la
  vista donde se ven redondos si el recorte se la llevó, sustituyendo a la menos importante; (2)
  **atribución del Ø** — `PickOwnerView` prefiere la vista del eje para diámetros (antes ganaba la
  menos cargada). Predicción escrita: la mitad 1 saldrá inerte con las recetas de hoy (las 3
  orientaciones estándar están); la mitad 2 es la que puede verse.

### 1.4 ✅ P5 y hallazgos de método

- **3ª pasada de `Flags-Obsoletos.ps1`**: knobs numéricos (`static int/double`) de los `.md` contra
  el código — 17 vigilados, entiende números a la española, separa el RELATO (visible con
  `-Detalle`). Probada por su lado malo. **5 afirmaciones vivas falsas corregidas**:
  `MaxScaleReductionRungs` ×3 (lleva **1** en todo el git y en los 5 perfiles; la guardia
  `AcceptScaleReduction` existe) · `DefaultMaxCost` ×2 (**440**, no 320).
- **Reglas nuevas de la casa** (en CONTEXTO/PENDIENTES/memoria): la **cobertura del comparador**
  manda quién puede juzgar (canario 10/25 · Soportación 10/20 · Tolva 2 · **Depósito 1/28**) · **un
  promedio no protege del daño concentrado** (toda A/B se cierra plano a plano con
  `decisiones-coincidencia.csv` × la estadística del mecanismo).
- **`agrupaciones`**: único eje que suspende en los TRES proyectos (**63·57·52**, umbral 90); señal
  `repetidas-pct` motor 12,5 % vs humano 37 %. Palanca localizada y expuesta:
  **`MaxCopiesPerDimensionValue`** (dedup por valor; default 1 = exacto). ⛔ `EnableRedundancyPruning`
  NO es esa palanca. Detalle: conocimiento.md §6.11.

### 1.5 Documentación puesta al día

ARQUITECTURA **§22** (el orden de la generación + trampas 5 y 6 de comparación) · CONTEXTO tabla ⛔
(+6 filas) · HISTORIAL §97ª · PENDIENTES (§🌳 poda, §🧭 referencia viva del gate, limpieza de lo
cerrado) · conocimiento **§6.11** · memoria del proyecto (2 fichas nuevas).

---

## PARTE 2 — LO QUE QUEDA, EN ORDEN (el 1º-3º lo fijó el usuario)

### P0 — Cerrar lo único que queda abierto de la 97ª (1 corrida)
**A/B de taladros** (`EnableHoleViewSelection = true`, hoy OFF): Soportación (tiene receta ⇒ recorta
composición) + canario de control. Criterio: gate R1 + banco; el log debe mostrar `[Taladros]`.
Predicción ya escrita: la mitad de *composición* saldrá inerte (las 3 orientaciones estándar están
presentes con las recetas de hoy); lo observable es la **atribución del Ø**.
*(La poda previa ya está cerrada en negativo — ver 1.3.)*

### P1 ⭐ — AGRUPACIONES (orden del usuario)
`MaxCopiesPerDimensionValue` 1→**2** y medir `agrupaciones` (63·57·52 hoy). Sujeto: **Soportación**
(cobertura 10/20 y el eje en 57). Criterio: `agrupaciones` sube **sin** que Document/Layout regresen
(gate R1) y banco verde. ⚠️ Vigilar el defecto que motivó el dedup: textos apilados/fuera-de-hoja
(P011 histórico) — si reaparece, el knob baja a 1 y el camino es otro (repetir solo en vistas con
sitio).

### P2 — RE-MEDIR E9 (orden del usuario)
El rechazo de E9 (Layout 88→73) se midió **sin** re-planificación — hoy se sabe que ese desplome era
el hueco. `EnableMinimalViewStart = true` + `EnableRegridOnFewerViews` ya ON: el regrid de pieza
(`PlanPartGrid(…, orthoNames)`) por fin actúa. Medir con banco + gate + plano a plano.
⚠️ La lección de la poda previa v1 aplica igual aquí: si el crecimiento regenera cotas, vigilar la
**cobertura de unión** — es donde se pierde.

### P2-bis 🧱 — `RowConstraint`: que el optimizador respete la fila del planner (diseño del usuario)
Cierra el círculo de las dos reglas de anclas de la 97ª. Verificado en el código: el planner decide la
fila (`LevelSpans`) y esa intención **se pierde** — `DimensionLayoutOptimizer.Item` no tiene campo de
fila, y su `DirX/DirY` declara que *«cambiar de fila es el movimiento natural»*. Añadir
`RowConstraint (int?)` al `Item` + `RowViolationCost` en el coste; rellenarlo solo en las cotas de
POSICIÓN. Reparto que fija: **planner decide la fila · optimizador coloca DENTRO de ella · el
rescatador sube de fila, y esa decisión es del planner, nunca del optimizador**. Detalle y matices en
PENDIENTES §🧱.

### P3 — PRO-\* AL COSTE (orden del usuario)
`pro-agrupacion-familias` (~9 avisos) y `pro-estilo-lineas` (auxiliares 29,4 cm) ven el defecto y no
pesan. Convertir el aviso en coste del optimizador (knob nuevo, OFF por defecto) + su A/B. Enlaza
con P1: uno de los dos avisos es de agrupación.

### P4 — Lo que sigue del plan anterior
**R2.1 conjunto** (`DocumentPlan` en la ruta de conjunto; el Depósito es SU juez — 1/28 pero es el
plano correcto) · **F-06/R3** (quién decide qué cota) · **R5** (instrumentar el borrado) ·
**L1 chapa** (`SheetMetalDrawingBuilder` al `DocumentPlan`).

### P5 🏛️ — LA DIRECTIVA DE ARQUITECTURA (orden del usuario, 31-07; tanda propia)
*«Evitar TODAS las regeneraciones innecesarias: la información se extrae o produce, se clasifica,
ordena y jerarquiza, y sobre esos datos se hace la colocación y la escalada.»* El porqué está medido
tres veces (regenerar pierde cotas). Inventario y orden objetivo en PENDIENTES §🏛️: el mayor
infractor es el **Retrieve por vuelta**; vistas de estructura se recrean (pieza ya reutiliza); la
decisión de poda ya se persiste. Cuando esta tanda se haga, el suelo ≥3 y las guardias se
simplifican solas.

---

## PARTE 3 — REGLAS QUE ESTA SESIÓN DEJÓ ESCRITAS

1. **La cobertura del comparador manda quién puede juzgar.** Depósito casa 1 plano de 28: un exit 0
   ahí es inacción, no inocuidad.
2. **Un promedio no protege del daño concentrado.** «−1, dentro de tolerancia» escondía un −8.
   Cerrar toda A/B plano a plano.
3. **Decidir la composición antes de acotar hace perder cotas** — tercera medición (RecipeBudget,
   E9, poda previa v1). El orden correcto extrae las cotas UNA vez y luego recoloca.
4. **Un motor sin consumidores no cambia nada** — `HoleViewSelector` llevaba una tanda escrito y sin
   un solo llamador.
5. **El juez tiene que VER el mecanismo**: el QA se construía antes de la poda y su «verde» no
   significaba nada. Comprobar siempre QUÉ ve cada juez antes de citar su veredicto.

## Cierre

Corridas de la 97ª: `20260731_121454` (Depósito, poda tardía) · `_122837` (Soportación, tardía sin
suelo) · `_124258`/`_125307` (canario/Soportación con **suelo**, las líneas nuevas de referencia) ·
`_130419`/`_131525` (poda previa **v1**, rechazada) · las de la v2 al cierre.
`e507f05` **sin pushear**; 96ª y 97ª **sin commitear**. Sin orden de commit.
