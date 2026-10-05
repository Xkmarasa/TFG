# RESUMEN DE LA 94ª Y PLAN DE LA 95ª

> ⚠️ **HISTÓRICO — SUPERADO (03-08)**: el punto de entrada vigente es
> [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md). Sus pasos quedaron: R1 gate ✅ (95ª-96ª, armado en
> los 3 proyectos en la 98ª) · R4 ✅ · R8/R9 ✅ · el resto absorbido por los planes de la era
> (FASE 99-100). No dirigir trabajo desde aquí.
>
> Escrito el **2026-07-30** al cerrar la 94ª, con el usuario ausente y orden de apagar el equipo al
> terminar. Era el punto de entrada de la 95ª: leyendo este documento y
> [AUDIT_FINAL.md](auditoria/AUDIT_FINAL.md) se podía arrancar sin leer nada más.
>
> **Estado del árbol al cerrar**: build 0/0 · suite 70 bloques · flags 24/0 · cotejo 17/0 · banco VERDE
> (2 mejoras, 22 iguales) · framework 89 pass / 0 fail / 1 skip · **CI TODO OK** con la corrida
> `20260730_144641`. **SIN COMMITEAR** sobre `8884982` (los commits son del usuario).

---

## 🚦 EMPEZAR AQUÍ (95ª)

1. `git -C . status --short` y `git log --oneline -3` — **hay sesiones en paralelo**: en la 94ª apareció
   el commit `8884982` de otra sesión a mitad de la verificación de salud. Comprobar qué está hecho ya.
2. `./tools/CI.ps1 -Corrida 20260730_144641` — debe salir **TODO OK**. Ya incluye los dos detectores.
3. Leer **[AUDIT_FINAL.md](auditoria/AUDIT_FINAL.md)** (7 min) y
   **[AUDIT_13_REMEDIATION_PLAN.md](auditoria/AUDIT_13_REMEDIATION_PLAN.md)**.
4. Empezar por **R1**. Está abajo, con su diseño y su criterio.

---

## PARTE 1 — QUÉ SE HIZO EN LA 94ª

### 1.1 PASO 0 del plan 94 — los dos detectores, al CI ✅

`tools/CI.ps1` ejecuta ahora, tras la suite y **antes** del corte de `-SoloDominio` (ninguno abre
Inventor ni necesita corrida):

| Paso | Qué | Exit → qué hace el CI |
|---|---|---|
| **[F]** | `tools\Flags-Obsoletos.ps1` | `1` ⇒ **FALLO** |
| **[K]** | `--cotejar-conocimiento` (param nuevo `-Corpus`, default `..\..\227_idw`) | `1` ⇒ **FALLO** (aviso duro) · `2` ⇒ **OMITIDO en amarillo** · otro ⇒ fallo |

**Probados por su lado malo** — un detector que no se ha visto detectar no está probado:

| Ensayo | Resultado |
|---|---|
| Flag contradictorio inyectado en `src\Core` | «25 revisados, 1 contradicción» ⇒ CI **exit 1** (build seguía 0/0) |
| Corpus con la legenda `v` **permutada** (el bug real de la 93ª-septies) | **10 discrepancias / 17 grupos** ⇒ CI **exit 1** |
| Corpus inexistente | OMITIDO en amarillo, CI verde |
| Árbol sano | verde |

⭐ **Y de propina, un juez que no veía el código de hoy**: el Nivel 1 corría `Core.Tests` con
**`--no-build`** y `src\Core.Tests` **no está en la .sln** ⇒ el Nivel 0 no lo recompilaba y la suite podía
dar verde —o faltarle bloques— sobre el binario de la última compilación manual. **Corregido.**

### 1.2 PASO 1 del plan 94 — E9, cerrado con veredicto NEGATIVO ⛔

**Lo que se corrigió**: la atribución cota→vista pasa de la caja del **TEXTO** al **ANCLA**
(`InventorDimensions.AnchorPoints` = `IntentX.PointOnSheet` + `SnapshotQueries.OwnerViewIndex`). El ancla
está sobre la geometría dibujada ⇒ cae dentro de su vista siempre; el texto no, porque el optimizador lo
saca fuera **legítimamente**. De paso se unificaron las **dos** formas de leer anclajes que había.

| Config | Crecim. | Vistas | Score | Mín | Behaviour | Document | Layout |
|---|---|---|---|---|---|---|---|
| Referencia OFF `20260730_102224` | – | 3,00 | 96,05 | 88 | **83** | **77** | **88** |
| (a) `sinVista=0`, decide el QA `20260730_133502` | 2 | **2,50** | **96,45** | 88 | 76 | 72 | 73 |
| (b) por **ANCLA**, 94ª `20260730_142851` | **4** | 2,55 | 96,15 | 86 | 77 | 74 | 73 |
| (c) por TEXTO, viejo `20260730_134236` | 22 | 3,00 | 95,85 | 86 | n/m | n/m | n/m |

La corrección **funciona** (señal falsa 7-8 → 0-1 por plano; crecimientos 22 → 4; +0,3 de score sobre la
variante vieja). Pero **ninguna variante cumple el criterio de aceptación**: falla el mínimo en (b) y,
sobre todo, **el eje Document baja en las dos**.

⭐ **EL HALLAZGO, que vale más que el flag**: **quitar vistas SUBE el score y ALEJA del delineante.**
Mismo patrón exacto que la A/B de `EnableRecipeBudget`, y coherente con DELTA-1: el motor ya hace DE
MENOS que el humano, así que recortar lo aleja más. *El QA premia la hoja despejada; el delineante no
dibuja hojas despejadas, dibuja las vistas que hacen falta.*

- **Plan C DESCARTADO con medida**: «adoptar solo el arranque reducido» es la variante (a), la que **más**
  baja Document (72). Lo que en la 93ª parecía la opción barata es la peor de las dos.
- **Plan B es el único camino**: re-planificar la rejilla para N vistas (`ViewLayoutPlanner.PlanPartGrid`).
  El Layout 88→73 pone número al riesgo ya declarado (huecos por celdas en la rejilla completa):
  **6 puntos de Layout (re-medido en la 96a; eran "15" con el comparador roto) en juego.**

**REVERT aplicado** (`EnableMinimalViewStart = false`) con toda la tabla en su comentario. **Inercia
probada por medida, no por construcción**: canario nuevo `20260730_144641` ⇒ **25/25 planos idénticos** a
`20260730_131919`, banco verde, framework 89/0/1. Y control extra: `.decisions.json` **byte-idéntico** al
re-extraer un plano de la referencia con el binario nuevo.

### 1.3 La AUDITORÍA INTEGRAL — 15 entregables en `documentacion/auditoria/`

Método: **extracción programática** sobre 334 ficheros `.cs` / 740 tipos + lectura dirigida de las rutas
críticas + corridas reales. Ningún número estimado.

**Veredicto**: **0 hallazgos P0** ⇒ la regla de parada del §33 no se activa. **3 P1**, y los tres son
*huecos de decisión*, no errores de cálculo:

| ID | Hallazgo | Evidencia dura |
|---|---|---|
| **F-01** | `SCORE CONTAMINATION`: score y Behaviour en sentidos opuestos y **solo el score gatea** | Dos A/B medidas (RecipeBudget y E9) que el gate habría aprobado y se revirtieron por lectura HUMANA |
| **F-02** | El `DocumentPlan` gobierna **1 de 4** rutas | `DocumentPlanner.Plan` tiene **un solo llamador** (`PartDrawingBuilder:234`). Structure (844 líneas) y SheetMetal (370) tienen **0** refs |
| **F-06** | «Qué cota debe llevar este plano» **sin propietario** | El flujo real es `Retrieve → 11 filtros → plano`: **filtra, no elige**. Causa del 3,5 vs 8,3 |

**Gates**: E (Calibración) **PASS** · F (PKE) **PASS** · A, B, G **PARCIAL** · C (Cotas) y D (QA) **FAIL**.

**Lo que la auditoría certifica como sano**: PKE sin un solo bypass LLM→política (0 coincidencias,
541/541 hechos validados, **0 promovibles** sin bajar el listón) · 15 knobs **todos** con consumidor real
· 24 flags **ninguno** sin consumidor ni contradiciendo su comentario · layout y snapshot en Core puro ·
71 de 107 componentes que deciden con test.

**Hallazgos menores nuevos**: son **9 huérfanos, no 6** — `DecisionGraphBuilder`,
`ProfessionalKnowledgeGraphBuilder` y `MultiReferenceConsensus` no estaban en la lista de PENDIENTES; y
`ProjectJob` es el único con 0 referencias absolutas (ni de test).

⚠️ **Autocrítica de método, por si alguien repite el inventario**: la primera pasada marcó **134 tipos
como muertos**. Al refinar, **115 eran `record`/`struct`/`enum` consumidos por `var`** y **54** clases
usadas por una factoría en su propio fichero. **El número real es 9.** Sin ese refinamiento la auditoría
habría entregado 134 hallazgos falsos perfectamente creíbles.

### 1.4 Documentación actualizada

`PLAN_EJECUCION_94.md` (PASO 0 ✅, PASO 1 ⛔ con las 4 corridas y 3 trampas nuevas) ·
`PLAN_VISTAS_MINIMAS.md` (§ESTADO VIGENTE + una predicción propia refutada por medida) ·
`ARQUITECTURA_SISTEMA.md` §21 (detectores en el CI + E9 de la 94ª) ·
`CONTEXTO_PROYECTO.md` (4º hecho medido + la salud incluye los dos detectores) ·
`PENDIENTES.md` (fila E9 cerrada + tabla «🆕 Descubiertos en la 94ª» con 6 entradas) ·
`documentacion/auditoria/` (15 entregables) · este documento.

---

## PARTE 2 — LOS PASOS DE LA 95ª, EN ORDEN

### ✅ R1 — HECHO Y VALIDADO (31-07). Lo siguiente es **R4 · R8 → R2.1 → R3**

`Core/Quality/BehaviourBaseline.cs` (Core puro) + `banco-behaviour.csv` + cableado en
`--comparar-decisiones` + flag `EnforceBehaviourGate` **ON** + bloque de suite (**71 bloques**).
**Criterio cumplido sin gastar una corrida**: referencia `20260730_102224` → exit **0** (acepta) ·
`20260730_122449` → exit **3** (rechaza, Document −6 / Layout −4) · `20260730_142851` → exit **3**
(rechaza, Document −3 / Layout −15). Gatean **Document y Layout**, no la media: en la A/B del
presupuesto `Drafting` SUBIÓ (85→86) y no debe contar como regresión.

⚠️ **Alcance honesto**: vive en `--comparar-decisiones` (exige `.decisions.json` + corpus) ⇒ **NO corre
en `CI.ps1`**. Protege el **protocolo de A/B**, no el CI. Y la línea base tiene **un solo ámbito**
(Soportación): cada proyecto a gatear necesita su fila medida.

⏳ **Paso mecánico pendiente**: validado en **copia aislada** (el usuario tenía Inventor abierto —
regla 50ª). **Compilar en main y correr `.\tools\CI.ps1` con Inventor libre.**

<details><summary>Diseño original de R1 (histórico)</summary>

### ⭐ R1 — El Behaviour al gate del banco (medio día, riesgo bajo) — **PRIMERO**

**Por qué primero**: no mejora ningún plano por sí solo, pero **protege a R2 y R3**. Sin él, cualquier
trabajo sobre cotas o plan documental vuelve a jugar a ciegas la partida perdida dos veces.

**Qué se toca**: `QualityBaseline` (el banco ya lista `violaciones_normativas`: mismo patrón que J2).

**Diseño**: `Behaviour.Document` y `Behaviour.Layout` al gate como **no-regresión** contra línea base,
tolerancia declarada (arrancar en −1 punto = el ruido conocido tras el arreglo del eje `semántica`). Flag
propio **OFF** y su A/B — la disciplina se aplica también a los jueces.
⛔ **NO** convertir el Behaviour en objetivo a maximizar: el corpus mezcla estilos y épocas.

**Criterio de aceptación, y no cuesta ni una corrida** (los datos están en disco): el gate debe
**RECHAZAR** `20260730_122449` (RecipeBudget) y `20260730_142851` (E9) y **ACEPTAR** `20260730_102224`
(referencia) y `20260730_144641` (canario).

</details>

### ✅ R4 y R8 — HECHOS Y VALIDADOS (31-07)

**R4** (`corrida.meta.json`): `Core/Quality/RunProvenance.cs` (Core puro) + `App/RunProvenanceCollector.cs`.
Cada corrida —también las **parciales**— deja commit + rama + **árbol limpio/sucio** + **SHA-256 de los
5 artefactos** que la gobiernan + **31 interruptores y 14 parámetros** capturados **por reflexión**
(superconjunto de los 25 de `Flags-Obsoletos.ps1`; a mano se habría quedado obsoleto en silencio).
Verbo hermano **`--procedencia <corrida>`**, data-only, para probarlo sin Inventor y retroajustar.

⚠️ **Corrección importante detectada al probarlo**: sellar una corrida VIEJA grababa los flags de HOY
—`20260730_142851` corrió con `EnableMinimalViewStart = true` y hoy está en `false`—, o sea
**procedencia falsa**. Corregido: los sellados retroactivos llevan `Retrofitted: true` y un `Warning`
explícito. Las 5 corridas de referencia están selladas **y marcadas como aproximadas**.

**R8**: lista de huérfanos re-medida (**8 vivos**, no 6 — faltaban `DecisionGraphBuilder`,
`ProfessionalKnowledgeGraphBuilder`, `MultiReferenceConsensus`) y **`ProjectJob` retirado** (0 refs
absolutas). Decisión U3 vigente: los 8 se mantienen documentados.

**Estado tras R1+R4+R8**: build 0/0 · suite **71 bloques** · flags 25/0 · cotejo 17/0 · banco verde ·
framework 89/0/1 · **CI TODO OK**.

### Lo que sigue: **R2.1** (conjunto) → **R3** (cotas) · y el plan de **legibilidad de chapa**

<details><summary>Diseño original de R4/R8 (histórico)</summary>

### R4 — `corrida.meta.json` (1-2 h) · R8 — los 3 huérfanos (30 min)

R4: commit de git + hash de `politicas.json`, `recetas-vistas-pke.json` y `calibracion-perfiles.csv` +
los 24 flags + los 15 knobs. Cierra el `REPRODUCIBILITY GAP` (F-10). Coste real ya pagado en la 94ª: para
afirmar que un refactor era neutro hubo que comparar hashes a mano.
R8: añadir los 3 huérfanos a PENDIENTES y retirar `ProjectJob`.

</details>

### ✅ 96ª — PRECONDICIONES DE R2.1 CERRADAS (31-07). **R2.1 desbloqueado y medible**

1. **Detector doc-vs-código** (`Flags-Obsoletos.ps1`, 2ª pasada, en el CI). Nació de un caso real:
   PENDIENTES decía «D9: Flag OFF» y `EnableConjuntoAcotado` llevaba `true` desde la 93ª-sexies.
2. **Línea base del conjunto**: corrida `20260731_092531` (Depósito, 28 planos, media 91,2).
3. ⭐ **Comparador ARREGLADO**: normalizaba solo `_Conjunto`, así que emparejaba **4 de 11** planos
   medibles y, en los conjuntos, **el plano SIN cotas**. Ahora quita también `_Acotado` y, ante
   colisión del lado generado, **gana el de más cotas**.
4. **Líneas base re-medidas**: Soportación 83·77·85·88 → **80·70·87·82** · Depósito 75·61·71·94 →
   **81·67·78·97**.
5. **R1 revalidado 4/4** con el método nuevo, y cada A/B mala la caza **un eje distinto** (Document
   para RecipeBudget, Layout para E9) ⇒ gatear los dos era correcto.

⛔ **Y una cifra que muere**: «el motor genera **0 cotas** de conjunto frente a 46 del humano» era un
artefacto de emparejamiento. Son **32 vs 46**, en un plano aparte. El hueco es real y **mucho menor**.

### 📌 ORDEN DECIDIDO POR EL USUARIO (31-07, tras cerrar la 96ª)

**C1 + C1-bis ANTES que R2.1.** Razón: la evidencia apunta a que las cotas son correctas y están en la
vista correcta, y lo que falla es la **separación, legibilidad y proximidad a la geometría** ⇒ C1 ataca
el problema **observable** del plano (P010 con Score 94 e inservible).

**Secuencia obligatoria:**
```
COMMIT (infraestructura de medida)
  ↓
C1      — medir la legibilidad ACTUAL (solo medir)
  ↓
C1-bis  — resolver spacing/colisión
  ↓
comparar Behaviour  →  validar que la legibilidad MEJORA
  ↓
R2.1
```

⛔ **DOS CONDICIONES QUE NO SE NEGOCIAN:**
1. **No se toca la lógica de DECISIÓN de cotas.** Primero se mide y se corrige **solo el layout
   físico**. Si las cotas son correctas, esa parte no es el problema.
2. 🧊 **EL COMPARADOR QUEDA CONGELADO mientras se calibra C1.** Acabamos de conseguir una base de
   medición fiable (4/11 → 11/11, acotado contra acotado); cambiarla a mitad de calibración
   destruiría la causalidad. **Cualquier cambio al comparador espera a que C1 tenga veredicto.**

La causalidad que esto preserva, y que es el motivo de todo el orden:
`comparador corregido → baseline fiable → cambio de layout → medición → evidencia`.

### R2.1 — `DocumentPlan` en la ruta de CONJUNTO (1 tanda, riesgo alto)

La mayor ganancia medida. **Precondición**: línea base propia del conjunto ANTES de tocar nada (no hay
banco de conjuntos). Criterio: Behaviour del Depósito mejora sobre 75·61·71·94 · el % sin explicar de
`criterion-deltas` baja · **y el banco de piezas queda IDÉNTICO** (si se mueve, se ha colado en la ruta
de pieza, la única calibrada). Después: estructura y chapa, una por tanda.

### R3 — El productor de cotas que faltan (2-3 días) = **PASO 3 del plan 94**

El pendiente central. Materia prima verificada por la auditoría: `HoleRecognitionEngine`,
`PatternRecognitionEngine`, `FunctionalSurfaceRecognitionEngine` (hoy solo producen recomendaciones),
`AlignmentRegistry` y la cobertura del §5 del QA. Criterio: la mediana de cotas se acerca a la del
estrato **POR ADICIÓN** (2 en `Estructuras×Chapa×simple`, 5 en Tolvas, 23 en `Chapa×media`), banco verde
y eje **Drafting** subiendo. ⚠️ **Después de R1**, sin excepción.

### En paralelo, sin dependencias

| # | Acción |
|---|---|
| R6 | Regla QA `pro-proximidad-anotaciones` (categoría `pro-*` ⇒ no toca score ni banco) + consumidor para `MinDimensionSpacingMm = 7,0`, hoy declarado y sin usar = **PASO 2.1** del plan 94 |
| R7 | Recuento de leaders que cruzan textos en 2-3 planos densos. ⛔ **No añadir la regla sin el recuento** |
| R9 | Exponer como knob `MinDimensionTextSpacingCm` y `LeaderLengthHighCost` para que la auto-calibración los alcance |
| — | **PASO 2.2** del plan 94: knob `layout.neighbor_proximity_cost` (verificado: **no existe aún**). Ojo a la frontera con `local_pressure_cost`, que penaliza por ZONA |
| — | **Plan B de E9**: re-planificar la rejilla para N vistas — 6 puntos de Layout (re-medido en la 96a; eran "15" con el comparador roto) en juego |

### Sigue pendiente del usuario (no técnico)

**U1 commit de la 94ª** (nunca por iniciativa propia) · **U4** regenerar el banco con QA estricto (B5) ·
**U5** sesiones con el delineante (C1/C2/C3) · **B4** la fila Chapa de `calibracion-perfiles.csv`.

---

## PARTE 3 — LAS TRAMPAS, TODAS JUNTAS

Las cinco ya conocidas: juzgar por exit code · comparar `.quality.txt` por hash (`tiempo_analisis_ms` es
un reloj) · `CI.ps1` sin `-Corrida` · compilar con Inventor abierto (regla 50ª) · usar el canario para
A/B de recetas (no tiene receta: «idéntico» es inacción).

**Y las tres que se pagaron en la 94ª**:
6. **`--comparar-decisiones` exige `--decisiones` antes**: necesita los `*.decisions.json` de la corrida,
   que los crea `--decisiones <carpeta>` en una pasada COM aparte. Sin ellos: «0 generado(s), ningún
   plano casó» y **exit 2** — parece avería y es un paso que falta.
7. **En PowerShell `$a` ES `$A`**: un script de comparación usó `$a`/`$b` de bucle teniendo parámetros
   `$A`/`$B`, los pisó, y la tabla salió con **todos los deltas a 0** = un falso «no hay diferencias».
8. **El detector de flags dispara DURANTE una A/B** (poner a `true` un flag cuyo comentario dice «OFF por
   defecto»). Es correcto: se compila con `dotnet build` directo y el CI verde se exige al estado FINAL.
   ⛔ **No debilitar el detector por esto.**

**Y la regla nueva más importante de la 94ª**: *un recuento automático no es un hallazgo hasta que se ha
intentado refutar* (134 «muertos» → 9 reales).

---

## Cierre de la sesión

Inventor cerrado · CI **TODO OK** (`20260730_144641`) · equipo apagado por orden expresa al terminar.

**Sin commitear sobre `8884982`** (el commit es del usuario): **15 modificados** —`tools/CI.ps1`, 4 de
`src/Inventor` (`DrawingLayoutHelpers`, `InventorDimensions`, `PartDrawingBuilder`, `SnapshotReader`),
7 `.md` de documentación y `conocimiento.csv` (lo appendea cada corrida)— **y 2 nuevos**:
`documentacion/RESUMEN_94_Y_PLAN_95.md` y `documentacion/auditoria/` (18 ficheros).

**Corridas nuevas de la 94ª, por si hacen falta**: `20260730_142851` (E9 con ancla, Soportación) y
`20260730_144641` (canario de control, 25/25 idénticos). Las de referencia siguen intactas.
