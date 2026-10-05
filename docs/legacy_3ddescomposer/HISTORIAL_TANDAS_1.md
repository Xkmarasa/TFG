# Historial de tandas — PARTE 1 (tandas 1ª-50ª + secciones de referencia §1-§12)

> Bitacora COMPLETA e INTACTA del desarrollo hasta la 50ª tanda, mas las secciones de referencia
> originales (§1-§12: arquitectura de la epoca, lecciones, como ejecutar, parametros clave).
> **Las tandas 51ª en adelante viven en [HISTORIAL_TANDAS_2.md](HISTORIAL_TANDAS_2.md)** (las
> nuevas se APPENDEAN alli al cerrar sesion; este archivo esta CONGELADO — no reescribir).
> El estado actual vive en CONTEXTO_PROYECTO.md (compacto) y el conocimiento duro de la API en
> INVENTOR_BUGS.md. (Division en dos partes: 67ª tanda, 2026-07-22, para acortar los archivos.)

---

# Contexto actual del proyecto

> **═══ 2026-07-13 (35ª tanda) — COORDINADOR DEL PIPELINE DE COTAS EXTRAÍDO · A FALTA DE VALIDAR (corrida la lanza el USUARIO) ═══**
>
> **Extracción del coordinador de `produceDimensions`** (el "candidato post-validación" de la 34ª;
> el usuario decidió agrupar TODO en una única corrida de validación que lanzará él):
> - Nuevo [src/Inventor/PartDimensionPipeline.cs](src/Inventor/PartDimensionPipeline.cs):
>   coordinador del pipeline de cotas COMPLETO — retrieve → normalizar → perfil → dedup →
>   validar-geometría → radiales que faltan → ⌀ interiores → abanico concéntricos → detalles de
>   clústeres → contorno del blank — con todos sus métodos, records (`NormalizedDimension`,
>   `RadialCandidate`, `ContourExtreme`) y constantes. Movimiento MECÁNICO de comportamiento
>   idéntico: código y comentarios de workaround copiados verbatim; **los mensajes de log
>   conservan el prefijo `[PartDrawingBuilder]` DELIBERADAMENTE** para que la corrida compare
>   1:1 (unificar el prefijo = cambio cosmético post-validación).
> - `PartDrawingBuilder` queda de ORQUESTADOR: **771 líneas** (antes 2231; ~3070 al inicio de la
>   32ª) — `Build` (214), escalada, banda de información, chequeos finales de tabla,
>   `DeleteStaleDetailViews` (ciclo de vida de detalles entre vueltas) y `GetExtraObstacles`.
>   El pipeline se instancia POR BUILD junto al `PartBuildContext` (comparten contexto:
>   tabla + vistas de detalle). El reajuste final de tabla recoloca detalles con el MISMO
>   buscador de huecos (`_pipeline.FindFreeSpotForDetailView`).
> - `InventorViews.Name(view)`: lectura COM blindada del nombre de vista (compartida por dedup
>   del pipeline y reajuste de tabla del builder; antes `ViewName` privado duplicable).
> - **Auditoría Fases D/F — SIN trabajo pendiente** (no se fuerza churn, mismo criterio que el
>   #2 catch de la 32ª): ningún método con ≥2 flags bool (twinView/aggressive/distributeBalloons/
>   logIfStillOut son flags únicos); cero LINQ sobre colecciones COM; nombres de nivel de fase ya
>   describen intención. Único método >200 líneas era `Build` (263) — resuelto con esta extracción
>   (214, mayormente comentarios y delegados de escalada).
> - Build 0/0 (solución completa) + 9 suites de Core.Tests en verde.
>
> **⚠️ VALIDACIÓN PENDIENTE (la corrida la lanza el usuario; misma vara que la Fase C):**
> los **24 scores de QA idénticos 1:1** a `20260710_135317`, mismas vallas/banda/detalles/
> contornos/radiales en el log. La corrida valida DE UNA VEZ la Fase C (C.1–C.4, 34ª) y esta
> extracción (35ª). Si algo difiere: comparar el .quality.txt de la pieza y bisecar por dominio
> — vallas/banda/vistas/contorno/radiales → planner de Core (34ª); orden o ausencia de pasos del
> pipeline → esta extracción (35ª). RECORDAR: recompilar la SOLUCIÓN con Desktop CERRADA.
>
> **PLAN DE REFACTOR CERRADO EN CÓDIGO (35ª tanda, cont.):** la **Fase E queda CERRADA POR
> DATOS** aplicando su propio criterio — el prerrequisito se midió en `_135317` (vistas ~35 % /
> pipeline ~28 % / optimizador+QA ~36 %, SIN dominante único) y la fase manda optimizar "el
> dominante que revele el dato": no lo hay, así que no se optimiza nada a ciegas (el profiler ya
> evitó #8 y `sheet.Update`; esta habría sido la tercera). Las candidatas puntuales (detalles
> 8,4 s×3 en P010 — no recrear detalles por vuelta; vistas en multi-vuelta — crear una vez y
> reescalar) quedan como seguimiento POST-plan: exigen ciclo medir→cambiar→medir con corridas
> nuevas y romperían la comparación 1:1 de la validación pendiente. Las Fases D y F quedaron
> auditadas SIN trabajo pendiente. **`PLAN_REFACTOR.md` actualizado con el estado final de todas
> las fases (tabla de estado global al inicio, mapa revisión→acción con resultado por punto y
> métricas de éxito evaluadas).**
>
> **QUEDA (post-validación):** unificar el prefijo de log del pipeline; candidatas de perf de la
> Fase E condicionadas a nuevas mediciones (`detalles` en patológicas, `vistas` en multi-vuelta);
> C.3-StandardGrid y builders de conjunto/estructuras (fuera de alcance deliberado).

> **═══ 2026-07-10 (34ª tanda, cont.) — FASE C COMPLETA EN CÓDIGO (C.1–C.4) · A FALTA DE VALIDAR ═══**
>
> **C.3 — Layout de VISTAS (planner/executor):**
> - Nuevo [src/Core/Layout/ViewLayoutPlanner.cs](src/Core/Layout/ViewLayoutPlanner.cs) (PURO):
>   enums de dominio `PlannedViewOrientation`/`PlannedViewStyle`, record `PlannedViewCell` y
>   `PlanPartGrid(border, tableTopY, márgenes)` — la L de fabricación (iso reservada arriba-dcha,
>   Frontal/Lateral arriba, Superior/Trasera abajo, rejilla levantada sobre la banda). La
>   fracción de iso (0,30) vive aquí.
> - Nuevo [src/Core/Layout/SheetMetalLayoutPlanner.cs](src/Core/Layout/SheetMetalLayoutPlanner.cs)
>   (PURO): `LayoutCell` + `PlanFlat`/`PlanBent` (con gemela)/`PlanComplex` — toda la geometría de
>   celdas de chapa (base levantada sobre la banda, iso de esquina, columna derecha, gemelas).
>   Las FRACCIONES siguen en DrawingLayoutHelpers y llegan por parámetro: la base de escala y la
>   construcción usan los mismos números (anti-divergencia).
> - Ejecutores: `DrawingLayoutHelpers.ComputePartGridCells` es fachada del planner (mapea
>   dominio→enums COM con `ToComOrientation`/`ToComStyle`; la base de escala PartGrid consume el
>   MISMO plan); `SheetMetalDrawingBuilder.BuildViews` consume los tres planes conservando orden
>   de creación, nombres, estilos y `AdjustScalesToFit`. StandardGrid (estructuras) queda FUERA
>   del alcance, como en la Fase B.
> - Tests `ViewLayoutPlannersTests` (34ª): valores a mano de A3 (celdas, iso, elevación sobre
>   banda) y de chapa (plana con banda, plegada gemela, compleja).
>
> **C.4 — Generación de COTAS (planner/executor de las decisiones):**
> - Nuevo [src/Core/Layout/ContourDimensionPlanner.cs](src/Core/Layout/ContourDimensionPlanner.cs)
>   (PURO): banda de envolvente (`ValueNear`), **regla del disco** (`IsOverallDimensioned` — un ⌀
>   solo cuenta como tamaño total si la pieza es redonda, caso P012), tramo ya cubierto
>   (`HasDimensionSpanning`) y decisión por eje (`ShouldDimensionSpan`, mínimo 0,5 cm).
>   `DrawingLayoutHelpers` queda de FACHADA COM (`ToContourDims` blinda la lectura; QA y
>   generador consumen el MISMO criterio — anti-divergencia); constantes aliasadas.
> - Nuevo [src/Core/Layout/RadialCandidatePlanner.cs](src/Core/Layout/RadialCandidatePlanner.cs)
>   (PURO): `UseDiameter` (agujero → ⌀; gran curvatura/arco → RADIO, umbrales 0,5·vista y 10 cm)
>   y `PickLeastLoadedOption` (asignación de cada radio a la vista MENOS cargada, desempate
>   estable por prioridad). `CollectRadialCandidates` queda de ejecutor (escaneo COM + creación).
> - El resto de decisiones de cotas YA estaba en Core de tandas previas: perfil
>   (DimensionProfileFilter), prioridad (DimensionPriorityAnalyzer), abanico (RadialFanPlanner),
>   leaders (LeaderPlanner), alineación (DimensionTextAligner), optimizador
>   (DimensionLayoutOptimizer), migración (DetailMigrationPlanner + DetailFencePlanner).
> - Tests `DimensionPlannersTests` (34ª): regla del disco (P012), tramos cubiertos/mínimos,
>   ⌀-vs-RADIO (⌀7 agujero, ⌀1040 rodado, arco, r=8 bajo el piso), menos-cargada con desempate.
>
> Todo refactor MECÁNICO de comportamiento idéntico (misma aritmética, tests de valores
> conocidos). Build 0/0 (solución completa, DLL de Desktop actualizado); 9 suites de Core.Tests
> en verde. `PartDrawingBuilder` baja a **1961 líneas** (~3070 al inicio de la 32ª).
>
> **⚠️ A FALTA DE VALIDAR EN CORRIDA REAL (criterio de aprobación de toda la Fase C):**
> los **24 scores de QA idénticos 1:1** a la corrida `20260710_135317`, con las mismas vallas
> (`[DetailCluster] Valla … ampliada`), la misma banda (`N columnas … cm`), los mismos detalles
> (`Vista de detalle ×… creada`) y las mismas cotas de contorno/radiales en el log. Si algún
> score difiere → comparar el .quality.txt de esa pieza y revisar el planner correspondiente
> (valla/banda/vistas/contorno/radiales) contra su versión previa.
>
> **QUEDA (post-Fase C):** C.3-StandardGrid y builders de conjunto/estructuras (fuera de alcance
> deliberado); Fase E de perf con los datos ya medidos (sin dominante único; `detalles` en
> patológicas, `vistas` en multi-vuelta); Fases D/F se siguen aplicando dentro de cada extracción.

> **═══ 2026-07-10 (34ª tanda) — VALIDACIÓN Fase B + FASE C ARRANCADA (C.1 y C.2) ═══**
>
> **1) Validación previa (corrida `20260710_135317`)**: Fase B lado-lectura APROBADA — DLL
> verificado por marcador, 24 scores idénticos 1:1 a `_133331`, 21/21 `snapshot ≡ COM`,
> 0 errores, 0 RPC. La **sonda temporal de validación se RETIRÓ** de `PartDrawingBuilder.Build`
> (2 corridas limpias; `SnapshotReader.LogValidation` queda disponible para re-enchufar).
> **Dato de perf** (prerrequisito Fase E): en pieza típica el medio de escalada se reparte
> `vistas` ~35 % / `pipeline` ~28 % / optimizador+QA ~36 % — SIN dominante único; en P010
> (patológica) domina `detalles` (8,4 s×3). Decisión de Fase E pospuesta a después de la Fase C.
>
> **2) Fase C.1 — Plan de VALLA de detalle (planner/executor):**
> - Nuevo [src/Core/Layout/DetailFencePlanner.cs](src/Core/Layout/DetailFencePlanner.cs) (PURO):
>   `ComputeFence` (centro = promedio de puntos del clúster; radio = máx dist+extra + holgura),
>   `ExpandForDensity` (expansión por densidad con topes por zoom legible y fracción de vista),
>   `ZoomCandidates` (escalas ISO 5455 + reserva histórica) y el record **`DetailFencePlan`**
>   (centro, radio base, radio expandido, zooms del expandido Y del base para el fallback).
>   Constantes del dimensionado movidas aquí. Tests: `Core.Tests/DetailFencePlannerTests.cs`
>   (valores conocidos: centro/radio, absorción de vecinas, topes, candidatos de zoom).
> - `DetailClusterPlanner.PlanFence(cluster, target, free*)` prepara los datos (radial →
>   centro+r×escala; angular → vértice; lineal → 2 anclajes) y delega la aritmética en Core;
>   sus `ExpandFenceForDensity`/`BuildZoomCandidates` y las 6 constantes se ELIMINAN.
> - `PartDrawingBuilder.TryCreateDetailForCluster` pasa a EJECUTOR: consume `DetailFencePlan`
>   (fallback ampliada→mínima con `plan.BaseRadiusCm`/`FallbackZoomCandidates`, sin recomputar);
>   el bloque de matemática de valla inline desaparece; `targetDiameter` vía `InventorSheet.TryBorder`.
>
> **3) Fase C.2 — Plan de BANDA de información (planner/executor):**
> - Nuevo [src/Core/Layout/PartInfoTablePlanner.cs](src/Core/Layout/PartInfoTablePlanner.cs)
>   (PURO): `Plan(part, besideWidth, fullWidth)` → **`PartInfoTablePlan`** (título, cabeceras,
>   valores YA truncados al ancho final, anchos YA escalados, escala de columna) + `FitToColumn`.
>   Política completa de la banda (columnas por dato, omisión de vacíos, encogido mín. 0,6,
>   métrica de truncado) testeable sin Inventor: `Core.Tests/PartInfoTablePlannerTests.cs`
>   (8 columnas, omisión de vacíos, escala a beside, "subir en vez de encoger ilegible", truncado).
> - `RecreatePartInfoTable` pasa a EJECUTOR: mide franjas (COM), llama al planner, crea la
>   CustomTable con el plan; la decisión inline + `FitToColumn` + 6 constantes se ELIMINAN de
>   PartDrawingBuilder.
>
> Ambas sub-fases son refactor MECÁNICO de comportamiento idéntico (misma aritmética, verificada
> por tests de valores conocidos). Build 0/0 (solución completa, DLL de Desktop actualizado),
> Core.Tests con 2 suites nuevas en verde.
>
> **PENDIENTE:**
> - **Validar C.1+C.2 en corrida real** (criterio: 24 scores idénticos a `_135317`, mismas vallas
>   `[DetailCluster] Valla del detalle ampliada …` y misma banda `N columnas … cm`).
> - **Fase C.3 (Vistas)**: `ViewLayoutPlan` en Core (partir de `ComputePartGridCells`/celdas de
>   chapa, que ya son casi puras) + ejecutor COM. **Fase C.4 (Cotas)**: `DimensionPlan` sobre el
>   snapshot — la más grande; requiere el lado de ESCRITURA (crear cotas desde el plan).
> - **Fase E (perf)**: sin dominante único en pieza típica; el mayor premio puntual es `detalles`
>   en piezas patológicas (P010 8,4 s×3 — candidato: no recrear detalles por vuelta de escalada)
>   y `vistas` en multi-vuelta (crear una vez y reescalar). Decidir tras cerrar C.
> - Fases D/F: se aplican dentro de cada extracción (ya se viene haciendo).

> **═══ RESUMEN DE ESTADO — 32ª tanda (sesión 2026-07-10) ═══**
>
> **HECHO (compila 0/0, Core.Tests OK; validado en corrida real salvo donde se indique):**
> - **Migración a detalle repartida** en clases propias y con emparejado por IDENTIDAD de arista:
>   [DetailDimensionMigrator](src/Inventor/DetailDimensionMigrator.cs) (radios/ángulos/lineales +
>   abanico), [DetailAnchorResolver](src/Inventor/DetailAnchorResolver.cs) (anclajes padre→detalle,
>   candidatos + punto medio), [DetailMigrationPlanner](src/Core/Layout/DetailMigrationPlanner.cs)
>   (matemática pura, con tests), [DetailMigrationEntries](src/Inventor/DetailMigrationEntries.cs)
>   (registros). VALIDADO: lineales ya migran (antes 0).
> - **[SheetMetalDrawingBuilder](src/Inventor/SheetMetalDrawingBuilder.cs)** (#6): clasificación,
>   sondeo de cara, construcción de vistas y nota de chapa.
> - **[DetailClusterPlanner](src/Inventor/DetailClusterPlanner.cs)**: DETECCIÓN de clústeres
>   (Resolve*Entries + CollectDenseClusters) y DIMENSIONADO de valla (ExpandFenceForDensity +
>   BuildZoomCandidates). Solo lee geometría + math, no escribe en la hoja.
> - **[PartBuildContext](src/Inventor/PartBuildContext.cs)** (#5): estado mutable por-build.
> - **[SheetBoxes](src/Inventor/SheetBoxes.cs)** (#3) + `sheet.Update()` en sondeo de chapa (#7).
> - **Perf/observabilidad**: [BuildProfiler](src/Inventor/BuildProfiler.cs) (#10) +
>   [SheetUpdateMeter](src/Inventor/SheetUpdateMeter.cs). Fases medidas: abrir-modelo, vistas,
>   pipeline, retrieve, dedup, radiales, detalles, escalada, sheet.Update, guardar.
> - **#2 catch**: auditado — la disciplina ya era correcta; 1 fix (GetExtraObstacles ya no traga
>   en silencio una llamada a lógica propia). **#8 GeometryCache DESCARTADO por datos.**
> - `PartDrawingBuilder`: de ~3070 a **2045 líneas**.
>
> **PENDIENTE (por prioridad de VALOR, según los datos del profiler):**
> 1. **PERF — hallar el dominante del "medio de escalada" (~1300–1700 ms/pieza)**: `sheet.Update`
>    quedó descartado (13–68 ms). La próxima corrida traerá las fases nuevas **`vistas`** y
>    **`pipeline`**; escalada − vistas − pipeline − sheet.Update = optimizador + QA. Optimizar el
>    dominante. Idea si es `vistas`: crear las vistas UNA vez y reescalar en la escalada en vez de
>    borrarlas y recrearlas por vuelta (AddBaseView proyecta el modelo entero, es caro).
> 2. **Refinamientos de migración** (ya codificados, medir en corrida): quedan lineales
>    `35/60 mm "sin punto anclable"` y `19,5→10,5` — ver si el punto medio + combinaciones ya las
>    recuperan; si no, mirar anclas que no caen en extremo/centro/medio.
> 3. **`abrir-modelo`** (273–5139 ms, muy variable): es Inventor cargando el .ipt; difícil sin
>    arriesgar el crash por presión RPC (§5). Baja prioridad.
> 4. Refactors incrementales restantes: nada crítico; PartDrawingBuilder ya es manejable.
>
> **IMPORTANTE (operativa)**: recompilar la SOLUCIÓN completa con Desktop CERRADA para que
> `src/Desktop/bin/.../Inventor.dll` reciba los cambios — si Desktop está abierta, la corrida usa
> el DLL viejo (pasó en `_11:44`, diagnóstico por fecha de DLL vs timestamp del log).


> **2026-07-10 (32ª tanda, PERF — `sheet.Update` NO es el cuello; instrumentación más fina).**
> Corrida validada con el DLL correcto (11:53). Hallazgos:
> - **Migraciones OK con el binario nuevo**: mensaje nuevo `combinación(es) de anclaje verifica`
>   presente, lineales migrando (`… y 1 lineal(es) migradas`). Los refinamientos (extremos +
>   punto medio) están vivos.
> - **`sheet.Update` DESCARTADO como bottleneck**: el medidor da **13–68 ms totales** (4–5
>   llamadas/pieza, ~3–15 ms cada una). La hipótesis "quitar updates redundantes" NO se sostiene
>   — sería otra optimización equivocada (como #8). El profiler ya ha evitado DOS.
> - **El cuello real sigue oculto en `escalada`**: escalada ~1300–1900 ms, de los que
>   retrieve/dedup/radiales/detalles/sheet.Update suman <300 ms → **~1300–1700 ms** son
>   creación de vistas (`AddBaseView`) + optimizador (ICM) + QA. CAMBIO PERTINENTE: instrumentar
>   sin tocar DrawingLayoutHelpers, envolviendo los delegados `buildViews`→fase **`vistas`** y
>   `produceDimensions`→fase **`pipeline`**. La próxima corrida separará: escalada − vistas −
>   pipeline − sheet.Update = optimizador + QA. PENDIENTE: leer esas fases y optimizar la
>   dominante (si es `vistas`, ver si se pueden crear las vistas UNA vez y reescalar en vez de
>   recrearlas por vuelta; si es optimizador/QA, mirar su coste por cota).

> **2026-07-10 (32ª tanda, #2 catch — revisado, la disciplina YA era correcta).** Auditoría de
> los 137 `catch {}` vacíos de la capa Inventor: son TODOS legítimos (sondas COM por-propiedad,
> limpieza `.Delete()`, lecturas con fallback tipo `catch { return 0 }`, cuerpos de bucle de
> miles de curvas). CERO `catch {}` a nivel de método que trague una operación en silencio; las
> 57 capturas de operación que importan YA loggean. Un barrido masivo a `catch (COMException)` o
> con log habría INUNDADO el log (bucles calientes) y roto el patrón defensivo intencionado —
> justo lo contrario del objetivo. ÚNICO cambio: `GetExtraObstacles` tragaba en silencio una
> llamada a NUESTRA lógica (`CorrectPartInfoTablePlacement`) — un bug ahí quedaba oculto; ahora
> loggea. Conclusión: #2 estaba esencialmente cumplido; no se fuerza churn.

> **2026-07-10 (32ª tanda, VALIDACIÓN corrida `_11:3x` + #8 DESCARTADO por datos).** El usuario
> confirma que la ejecución funciona. Lo que dice el log real:
> - **Migraciones OK**: las LINEALES ya migran (`3 radial(es), 0 angular(es) y 1 lineal(es)
>   migradas` — antes 0). Calidad de planos 94–100/100, 0 errores. El refactor de migración +
>   identidad de arista cumplió su objetivo.
> - **Profiler (#10) revela el bottleneck REAL** y CAMBIA el plan: las fases de escaneo de curvas
>   son DIMINUTAS (retrieve 25–64 ms, dedup 0–12, radiales 8–93, detalles 13–118, todas ×1). El
>   grueso es `abrir-modelo` (273–2973 ms) y el hueco de la ESCALADA (creación de vistas +
>   optimizador + QA + sheet.Update): en P013, de 2827 ms totales, ~2057 ms (73 %) están ahí.
> - **#8 GeometryCache DESCARTADO**: la premisa ("escanear curvas varias veces es caro, cachea")
>   NO se sostiene con los datos — el escaneo de curvas son decenas de ms. Cachearlo ahorraría
>   ~10–20 ms/pieza mientras el 73 % del tiempo está en otro sitio. Sería optimización prematura.
>   En su lugar se instrumenta `escalada` como fase (stopwatch explícito + `BuildProfiler.Record`
>   público) para que la PRÓXIMA corrida separe creación-de-vistas / optimizador / QA y se optimice
>   lo que de verdad pesa (candidatos por conocimiento del código: los múltiples `sheet.Update()`
>   por vuelta y `AddBaseView`).
> - **Refinamientos de migración APLICADOS** (sobre el diagnóstico del log; compilan 0/0, tests OK):
>   (a) **intercambio de extremos** — `DetailAnchorResolver.ResolveCandidates` devuelve ahora
>   VARIOS candidatos por anclaje (todos los intents de la arista identificada + puntos mapeados),
>   ordenados por cercanía a la imagen; `DetailDimensionMigrator.TryMigrateLinear` prueba
>   combinaciones (≤9, mejor primero) y conserva la primera cuyo VALOR verifica — recupera el
>   19,5→10,5 mm en vez de perderlo. (b) **punto medio** — `CollectAnchorPoints`/`IntentOptions`
>   añaden `kMidPointIntent` (verificado en el interop): recupera lineales que anclan al medio de
>   una arista (casos 35/60 mm "sin punto anclable"). La verificación de valor sigue siendo la red
>   de seguridad: ninguna combinación errónea crea cota falsa (se borra). Pendiente ver en corrida
>   real cuántas de las que fallaban ahora migran.
> - **Estabilidad**: 1 caída RPC ("Inventor no responde") en P005 y en el despiece E03 — issue
>   PRE-EXISTENTE conocido (Inventor bajo presión, ver §5), se recuperó (P005 → score 100). No es
>   de estos cambios.

> **2026-07-10 (32ª tanda, refactors #5 y #10) — BuildContext + timings por fase.**
> - **#5 BuildContext**: [src/Inventor/PartBuildContext.cs](src/Inventor/PartBuildContext.cs) —
>   los campos mutables sueltos `_partInfoTable`/`_detailViews` se agrupan en un contexto con
>   ciclo de vida explícito: `_context = new PartBuildContext()` al principio de cada `Build`.
>   `PartDrawingBuilder` se instancia por pieza (`new PartDrawingBuilder(...).Build(job)`), así
>   que no había bug de reentrada; el valor es de claridad/estado explícito. Se eligió la forma
>   de campo-contexto reseteado por build (no threading de parámetro por ~13 métodos) por menor
>   riesgo; `Report`/`Views` del ejemplo del usuario ya eran locales, no estado compartido.
> - **#10 timings**: [src/Inventor/BuildProfiler.cs](src/Inventor/BuildProfiler.cs) — cronómetro
>   que ACUMULA por fase (necesario: la escalada corre el pipeline varias veces por pieza).
>   Instrumentado en `Build`: abrir-modelo, retrieve, dedup, radiales, detalles, guardar + total.
>   Log al final: `[Profiler] <pieza>: total N ms | retrieve Xms×k | dedup … | detalles …`.
> Compila 0/0, `Core.Tests` OK. DIFERIDOS a DESPUÉS de validar en Inventor real (behavioral, sin
> cobertura de test COM): #8 GeometryCache (necesita invalidación por vuelta de escalada — las
> curvas cambian al reescalar) y #2 catch selectivo (cambia propagación de errores).

> **2026-07-10 (32ª tanda, refactor #6) — SUBSISTEMA DE CHAPA extraído a su propia clase
> (revisión del usuario: "el código de chapa merece su propia clase"; "empieza ya").**
> Nuevo [src/Inventor/SheetMetalDrawingBuilder.cs](src/Inventor/SheetMetalDrawingBuilder.cs)
> (336 líneas) con los tipos `SheetMetalViewKind`/`SheetMetalPlan` (ahora internos top-level) y
> `TryClassify` + `ProbeFaceOrientation` + `BuildViews` + `AddNote` (antes
> `TryClassifySheetMetal`/`BuildSheetMetalViews`/`AddSheetMetalNote` + los `Safe*`/`ClassifyKind`
> privados). `PartDrawingBuilder` solo decide chapa-sí/chapa-no y delega
> (`_sheetMetal.TryClassify/ProbeFaceOrientation/BuildViews/AddNote`); la escalada de hoja, el
> retrieve/dedup y el QA siguen siendo suyos. Log propio `[SheetMetal]`. Se QUEDA en
> PartDrawingBuilder `AddOverallContourDimensions` (+ `MinOverallSpanCm`): es parte del pipeline
> general de cotas (produceDimensions), no de la construcción de vistas de chapa.
> `PartDrawingBuilder` baja de 2693 a **2381 líneas**. Compila 0/0, `Core.Tests` OK.
> PENDIENTE (roadmap acordado, tras validar en Inventor real): #5 BuildContext, #8 GeometryCache,
> #10 timings, #2 catch selectivo.

> **2026-07-10 (32ª tanda, mejoras de revisión) — dos observaciones del usuario aplicadas
> (seguras y autocontenidas); el resto valorado y diferido a después de la validación real:**
> - **#3 utilidad de cajas**: nuevo [src/Inventor/SheetBoxes.cs](src/Inventor/SheetBoxes.cs)
>   (`FromRange`/`FromView`/`TryFromView`/`TryFromTable`/`TryFromDimensionText`) — centraliza el
>   `new LayoutBox(min.X,max.X,min.Y,max.Y)` / `(Left,Left+Width,Top-Height,Top)` que se repetía
>   ~15 veces. Adoptado en el reajuste final de tabla, obstáculo de tabla, densidad y abanico.
> - **#7 `ProbeFaceOrientation`**: crea las 3 vistas de sondeo, hace `sheet.Update()` y LUEGO
>   mide el área (antes medía Width/Height recién creadas, sujetas a la misma mentira de RangeBox
>   pre-update de la tabla). Más lento pero fiable.
> - DIFERIDO/matizado (ver respuesta al usuario): #2 catch (empty-catch es correcto en los bucles
>   de sondeo COM por-propiedad; solo los catch de OPERACIÓN deben loggear — cambio selectivo, no
>   barrido); #4 tolerancias (NO fusionar literales coincidentes pero semánticamente distintos;
>   los constantes con nombre ya están bien); #5 BuildContext, #6 SheetMetalDrawingBuilder, #8
>   GeometryCache (refactors grandes — hacerlos DESPUÉS de validar la migración en Inventor real,
>   no encadenados sobre código sin correr); #10 timings (útil; pendiente decidir dónde medir
>   dado el bucle de escalada).


> **2026-07-10 (32ª tanda) — chapa plana: UNA sola vista + detalles agresivos (fuera la vista
> gemela para Flat), y la tabla de información pasa a la esquina inferior IZQUIERDA. Dos
> peticiones del usuario en la misma sesión:**
>
> **(a) "Si la figura es plana, que se quede con UNA vista; si hay gran densidad de cotas en un
> punto, se extrae el DETALLE de esa parte y se amplía para poner ahí las cotas
> (radios/diámetros/medidas) y ahorrarlas en la vista".** Nota de historia: primero pidió dos
> vistas de distinta perspectiva (planta/alzado/perfil calculadas por sondeo Retrieve) — se
> implementó y en la misma sesión lo RETIRÓ a favor de los detalles; no queda rastro en código.
> - El peldaño `tryAlternativeLayout` de la escalada (30ª) se BIFURCA por tipo:
>   · **Flat**: ya NO crea ninguna vista añadida (se elimina su rama de vista gemela en
>     `BuildSheetMetalViews`). El reintento en el MISMO tamaño activa `aggressiveDetailsActive`:
>     `TryMoveDenseClustersToDetailViews` gana el parámetro `aggressive` que baja SIEMPRE el
>     mínimo de cotas por clúster a 2 (sin esperar al umbral de densidad de la 24ª) — la
>     congestión puntual migra a vistas de detalle ampliadas (hasta 3, mecanismo existente) y
>     la vista única se descarga.
>   · **Bent**: conserva el desarrollo GEMELO de la 30ª (un flat pattern no tiene otra
>     perspectiva). Complex sigue sin peldaño.
> - Flags renombradas: `twinViewTried` → `alternativeLayoutTried` (+ `aggressiveDetailsActive`).
>
> **(b) "La tabla de información sigue dando conflictos: colócala PRIMERO en la esquina inferior
> IZQUIERDA y que nada ocupe su espacio — ni cotas, ni ángulos, ni el detalle".**
> - `RecreatePartInfoTable` y `CorrectPartInfoTablePlacement` (re-encaje absoluto en 3 pasadas)
>   ahora anclan a `border.MinPoint.X + margen`; la base es el borde inferior útil y el cajetín
>   (que vive abajo a la DERECHA) solo manda si su caja invade la franja horizontal de la tabla.
>   La extensión devuelta pasa de `(LeftX, TopY)` a **`(RightX, TopY)`**.
> - Los layouts respetan la nueva esquina: `ComputePartGridCells`/`BuildPartGridViews`
>   (`tableLeftX` → `tableRightX`) arrancan la fila inferior (Superior/Trasera) a la DERECHA de
>   la tabla; en chapa, Flat/Bent/Complex ya no recortan el ancho de la celda principal sino que
>   LEVANTAN su base por encima de la tabla (`faceBottom`/`mainBottom` = TopY + gap), y la
>   columna derecha de Complex recupera el tramo completo (la tabla ya no vive ahí).
> - `ApplyPartInfoTableChecks`: el chequeo `tabla-colocacion` del cajetín pasa a SOLAPE 2D real
>   (estar por debajo del techo del cajetín ya no es pisarlo si no hay solape horizontal).
> - `FindFreeSpotForDetailView` gana el **CAJETÍN como obstáculo**: la tabla en la esquina
>   inferior derecha lo protegía indirectamente; al moverla, un detalle podía caer encima. La
>   tabla sigue siendo obstáculo (la esquina inferior izquierda ahora la filtra ella) y los
>   detalles siguen prefiriendo la franja DERECHA (23ª) — lejos de la tabla por construcción.
>
> **(c) "Al realizarse el detalle de una figura, que no solo pasen los RADIOS: también las
> cotas asociadas a esa parte de la figura detallada".** Causa: solo migraban las cotas que
> FORMARON el clúster de detección, y una lineal solo entraba si sus dos anclajes caían en el
> vecindario de detección (12 % de la vista) — las posiciones/distancias locales de la zona se
> quedaban en la vista principal. Arreglo — barrido de COTAS ASOCIADAS en
> `TryCreateDetailForCluster`, tras fijar la valla y antes del zoom: toda cota de la vista
> padre cuya geometría cae ENTERA dentro de la valla (mayor que el vecindario) se suma a la
> migración — lineales con ambos anclajes en la valla, angulares con el vértice, radiales/⌀
> cuyo círculo completo cabe (su curva existe seguro en el detalle). Se resuelven contra el
> estado actual de `dims` (mismos Resolve*Entries), no amplían la valla (caben por
> construcción, zoom y hueco no cambian) y cada migración conserva su verificación de valor.
> Guarda anti-duplicado: `alreadyMigrated` (ReferenceEquality) compartido entre los ≤3
> detalles — el barrido de un detalle puede absorber miembros de un clúster posterior y ningún
> original migra dos veces. Log: "N cota(s) asociadas a la zona del detalle se suman…".
>
> **(d) "Al finalizar el plano, comprobar si alguna LÍNEA o solape queda sobre la tabla — de
> cotas, radios, diámetros, detalles o medidas — y reajustar".** Dos huecos que el rescate de
> la 31ª no cubría: (1) las LÍNEAS dibujadas (línea de cota, auxiliares, leaders, arcos
> angulares) cruzando la tabla no se comprobaban en ningún sitio — solo las cajas de TEXTO; y
> (2) el RE-ENCAJE definitivo de la tabla en Build() corre DESPUÉS de los rescates del bucle:
> si mueve la tabla, los solapes nuevos quedaban sin corregir. Arreglo —
> `ResolveFinalTableOverlaps` (PartDrawingBuilder), llamado tras `CorrectPartInfoTablePlacement`
> final y ANTES de `ApplyPartInfoTableChecks` (el QA puntúa el estado ya corregido): hasta 3
> pasadas con `sheet.Update()` entre ellas (patrón del rescate iterado de la 29ª) que revisan
> contra la caja REAL de la tabla:
> - **Detalles**: vista de detalle que pisa la tabla → recolocada con
>   `FindFreeSpotForDetailView` (mismo buscador que en su creación: evita vistas, tabla y
>   cajetín); sus cotas acompañan a la vista y la pasada siguiente las revisa.
> - **Cotas** (lineales, radios, ⌀, ángulos): pisa si su TEXTO solapa la tabla O si algún
>   segmento de su `DimensionShape` real (misma geometría que optimizador/QA, con `SegmentsAt`)
>   cruza la tabla inflada 0,1 cm. Salida: la más corta más allá de cada lado de la tabla cuya
>   caja quede dentro del borde útil, fuera de la tabla, y cuya geometría REDIBUJADA
>   (`SegmentsAt(dx,dy)` — la línea sigue al texto, el arco crece con él) ya no cruce. Una
>   escritura nativa por cota. Sin salida limpia (p.ej. auxiliar que nace al otro lado de la
>   tabla): se conserva, se avisa en el log y lo puntúa el QA.
>
> **(e) "Al calcular el detalle, que intente llevarse las cotas necesarias para que la densidad
> de la figura quede aceptable" (revisión sobre captura real de P010: el DETALLE B a 1:1 salía
> con UNA sola cota — ⌀10,5 — mientras sus vecinas seguían apiñadas en la vista).** Causa: la
> valla se ajustaba al mínimo del clúster (+0,5 cm), dejando justo fuera las cotas de la misma
> zona. Arreglo — `ExpandFenceForDensity` en `TryCreateDetailForCluster`: cada cota disponible
> de la vista aporta el radio de valla que la contendría por completo (radiales: centro+radio;
> angulares: vértice; lineales: ambos anclajes) y la valla crece hasta la candidata más lejana
> que (a) siga admitiendo ampliación legible dentro del ~¼ de hoja (tope
> `targetDiameter/(2·zoom_mínimo_estándar)`) y (b) no supere `MaxExpandedFenceViewFraction`
> (0,35) del lado mayor de la vista — contornos y grandes curvaturas exigen radios enormes y
> quedan fuera solos. Las absorbidas las migra el barrido de cotas asociadas (que ahora corre
> DESPUÉS de crear el detalle, filtrando contra la valla FINAL). Red de seguridad: si la valla
> ampliada no encuentra hueco (detalle mayor), se reintenta con la valla mínima
> (`SearchSpot`/`BuildZoomCandidates` extraídos para reutilizarse) — mejor un detalle pequeño
> que ninguno. LÍMITE CONOCIDO: una cota de POSICIÓN cuyo anclaje de referencia queda lejos de
> la zona (60/200 de P010 anclan al borde) no puede vivir en un detalle que no muestra esa
> referencia — se queda en la vista por naturaleza; su mejora es de ordenación, no de migración.
>
> **(f) Tabla de información TRANSPUESTA — "más columnas y menos filas", banda horizontal en la
> parte inferior.** `RecreatePartInfoTable` pasa de 2 columnas × N filas a UNA columna por dato
> (cabecera corta + una única fila de valores: Pieza/Ref./Descripción/Material/Medidas/Espesor/
> Cant./Masa) pegada al borde inferior izquierdo. Si la banda no cabe a la izquierda del
> cajetín, las columnas se encogen hasta `PartInfoMinColumnScale` (0,6); si ni así, sube encima
> del cajetín (misma lógica safeBottom). Devuelve solo el TECHO (`double?`): los layouts ya no
> recortan por la derecha — `ComputePartGridCells`/`BuildPartGridViews` pierden `tableRightX` y
> la rejilla ENTERA levanta su base por encima de la banda; chapa ya lo hacía. `FitToColumn`
> trunca cada valor a UNA línea de su columna. Corrida `_101116`: los valores largos seguían
> partiéndose en 2-3 líneas (banda triple) → métrica conservadora (char 0,30 cm, padding 0,6)
> y anchos redimensionados (Pieza/Medidas 7,0 cm — el nº de pieza y L×W×H son ~20 caracteres).
>
> **(g) Diagnóstico corrida `_101116` (captura del usuario: "¿qué hace que esas cotas no se
> trasladen al detalle?") — las lineales y angulares NUNCA migraban ("… 3 radial(es),
> 0 angular(es) y 0 lineal(es) migradas" en TODOS los detalles de P010, y sin una sola línea
> de log explicándolo). Dos causas + arreglos:**
> - **Mapeo valla→detalle descalibrado (lineales)**: `TryGetViewCenter(detail)` usa el centro
>   de la CAJA de la vista, pero la caja del detalle incluye su etiqueta "DETALLE X (n:1)" —
>   el centro queda desplazado varios mm respecto a la imagen real del centro de la valla, y
>   multiplicado por el zoom (×2,7…×6) TODOS los anclajes mapeados caían fuera de la
>   tolerancia de 0,3 cm. Arreglo: origen CALIBRADO con los círculos ya emparejados por valor
>   (`mappingSamples`: origen = centro_detalle − (centro_padre − valla)·zoom, promedio;
>   `CollectCirclesOfView` expone ahora el centro de cada círculo); sin muestras, se recae en
>   el centro de caja. Además la tolerancia de emparejado ESCALA con el zoom
>   (max(0,3, 0,08·zoom) — las features del detalle también quedan ×zoom más separadas).
> - **Fallos EN SILENCIO**: `TryMigrateLinearToDetail`/`TryMigrateAngularToDetail` devolvían
>   false sin log en todos los caminos de fallo (sin punto anclable, mismo punto, valor
>   equivocado; <2 rectas, sin pareja de apertura — ahora con la mejor desviación vista —,
>   otro sector). Todos loggean ya el motivo y el valor de la cota — la próxima corrida dirá
>   exactamente qué queda sin migrar y por qué.
>
> **(h) REFACTOR de la migración a detalle + solución por IDENTIDAD de arista (petición del
> usuario tras la corrida `_102438`: "la migración continúa así — mira si primero refactorizando
> encuentras una mejor solución").** El log de `_102438` demostró que la calibración de (g) no
> bastaba: `"La lineal de 19,5 mm no migró: sin punto anclable a 0,48 cm de su anclaje
> mapeado"` — los anclajes de `LinearShape` son las RAÍCES de las líneas auxiliares, que
> Inventor dibuja con un hueco respecto a la feature; ese hueco ×zoom se come cualquier
> tolerancia razonable. El mapeo por proximidad es un callejón. Reparto de responsabilidades:
> - **[src/Core/Layout/DetailMigrationPlanner.cs](src/Core/Layout/DetailMigrationPlanner.cs)**
>   (NUEVO, puro): calibración del origen, mapeo de puntos, tolerancias (base 0,3 + 0,08·zoom)
>   y vecino más cercano. Con **tests** (`DetailMigrationPlannerTests`, registrados en el Main):
>   el caso principal reproduce el bug real — la calibración recupera el origen verdadero
>   aunque el centro de caja esté desplazado por la etiqueta.
> - **[src/Inventor/DetailAnchorResolver.cs](src/Inventor/DetailAnchorResolver.cs)** (NUEVO,
>   responsabilidad única): correspondencia de anclajes padre→detalle en dos niveles.
>   **1º IDENTIDAD DE ARISTA**: anclaje → punto anclable más cercano de SU PROPIA vista
>   (tolerancia 0,35 cm en papel del padre, sin multiplicar por zoom — absorbe el hueco de la
>   auxiliar) → misma arista en el detalle por `Edge.TransientKey` (el mecanismo de identidad
>   del QA de cobertura); el intent (inicio/fin/centro) se elige por cercanía a la imagen
>   mapeada porque el orden start/end no se conserva entre vistas. **2º mapeo calibrado** como
>   reserva (siluetas sin ModelGeometry). Cachea los escaneos COM (una pasada por vista).
> - `PartDrawingBuilder.TryMigrateLinearToDetail` delega en el resolver (log con la VÍA usada o
>   el motivo por anclaje); fuera `FindNearestAnchorPoint`, `CollectAnchorPointsOfView` y la
>   tolerancia fija — el origen calibrado se calcula ahora con
>   `DetailMigrationPlanner.CalibrateOrigin` sobre pares (centro_padre, centro_detalle).
> - ROADMAP del reparto (acordado con el usuario): siguiente paso natural es extraer el
>   `DetailDimensionMigrator` completo (bucles radial/angular/lineal + abanico) y aplicar
>   TransientKey también al emparejado radial (distinguiría dos agujeros del mismo radio).
>
> Estado: `Inventor.csproj` compila (0 avisos/0 errores) y `Core.Tests` OK (incluida la suite
> nueva de migración). El build de la solución completa no pudo copiar DLLs porque la app
> Desktop estaba ABIERTA (bloquea Inventor.dll) — recompilar Desktop/App con la app cerrada.
> PENDIENTE corrida real:
>
> **(i) REPARTO COMPLETO de la migración a detalle + radios por identidad de arista (continuación
> del refactor de (h), pedido por el usuario: "implementa el reparto").** Se extrae toda la
> mecánica de migración de `PartDrawingBuilder` a clases dedicadas:
> - **[src/Inventor/DetailDimensionMigrator.cs](src/Inventor/DetailDimensionMigrator.cs)** (400
>   líneas): motor de migración — recreación de radios/⌀, ángulos y lineales, abanico monótono y
>   verificación por valor. `PartDrawingBuilder` ahora solo DETECTA el clúster y CREA la vista;
>   la migración es `_detailMigrator.Migrate(...)` → recuento por tipo para el log.
> - **[src/Inventor/DetailMigrationEntries.cs](src/Inventor/DetailMigrationEntries.cs)**: los
>   registros `RadialFanEntry`/`AngularDetailEntry`/`LinearDetailEntry`/`DenseCluster`, antes
>   anidados, ahora internos top-level (compartidos entre detección y migración).
> - **[src/Inventor/DetailViewGeometry.cs](src/Inventor/DetailViewGeometry.cs)**: `RadialExitDistance`,
>   `TryGetViewCenter`, `NormalizeDir` compartidos; `PartDrawingBuilder` conserva wrappers finos
>   para no tocar sus otros llamadores (FanConcentric, RelocateInsideDiameter).
> - **RADIOS por IDENTIDAD de arista**: `RadialFanEntry` gana `SourceEdgeKey` (TransientKey de la
>   arista del padre, capturado en `ResolveRadialEntries`); `MatchDetailCircle` empareja primero
>   por esa identidad (distingue dos agujeros del MISMO radio, que el emparejado por valor
>   confundía) y cae al valor solo si no hay arista. Cierra el mismo hueco que ya se cerró para
>   las lineales en (h).
> - `PartDrawingBuilder` baja de ~3070 a 2693 líneas; borrados los métodos muertos
>   (`TryMigrateAngularToDetail`, `TryMigrateLinearToDetail`, `CollectCirclesOfView`,
>   `FindNearestAnchorPoint`, `CollectAnchorPointsOfView`).
> PENDIENTE corrida real (además de lo de abajo): confirmar que el log ahora dice
> `[DetailMigrator]` en los fallos/éxitos de migración y que los radios no se cruzan entre
> agujeros del mismo tamaño.
>
> PENDIENTE corrida real de las tandas anteriores:
> (a) chapas planas saturadas con UNA vista + detalles desde 2 cotas (log "detalles agresivos");
> (b) tabla abajo-izquierda en todas las hojas, sin `tabla-colocacion` ni `solape-tabla`;
> (c) fila inferior del PartGrid arrancando a la derecha de la tabla sin encoger de más en A3;
> (d) ningún detalle sobre el cajetín; (e) detalles llevándose TAMBIÉN las lineales/ángulos de
> su zona (log de cotas asociadas) sin duplicar ninguna cota entre vista y detalle;
> (f) log "Reajuste final sobre la tabla" actuando cuando algo la pise y planos sin ninguna
> línea de cota cruzando la tabla.

> **2026-07-09 (31ª tanda) — los ÁNGULOS ya no pisan la tabla de información (petición del
> usuario: "algunos ángulos solapan con la tabla al colocarse") + rescate general de zonas
> vedadas. Dos agujeros cerrados:**
>
> **(a) Escalonado angular consciente de obstáculos**: `StaggerAngularDimensionsByVertex` (27ª)
> empujaba los textos por su bisectriz SIN mirar obstáculos — si la bisectriz apuntaba a la
> esquina de la tabla, el anillo aterrizaba encima. Ahora recibe las zonas VEDADAS (las cajas
> plenas de los obstáculos extra — hoy la tabla; filtro `Segments.Count == 0`, las vistas de
> detalle llevan curvas y no cuentan) y salta anillos (hasta 4, `LandsOnVeto`: caja del texto
> trasladada rígidamente + margen de seguridad) — si toda la bisectriz útil está bloqueada, la
> cota se queda quieta (mejor que sobre la tabla).
>
> **(b) `RescueOutOfSheetTexts` ampliado a zonas vedadas**: además del borde, cualquier texto
> cuya caja REAL (post-render) quede sobre la tabla se expulsa por la salida más corta
> (izda/dcha/arriba/abajo) que quede dentro del borde útil — mismas 3 pasadas iteradas con
> re-render. Red de seguridad para TODO tipo de cota; remata también el `solape-tabla` del R10
> de P010 que resistió en `_140652`. Las zonas se obtienen UNA vez por vuelta
> (`extraZones`, tras produceDimensions — incluye los detalles recién creados) y las comparten
> escalonado, optimizador, QA y rescate (anti-divergencia).
>
> Estado: `Inventor.csproj` compila (0/0); el build de App y la corrida combinada esperan a que
> termine la validación de la vista gemela (30ª) en curso — no se solapan ejecuciones de
> Inventor (lección de `_134014`/`_134129`: dos automatizaciones simultáneas entrelazan el log
> y el runner puede relanzar el Inventor de la otra).

> **2026-07-09 (30ª tanda) — VISTA GEMELA para chapas de una vista saturadas (petición del
> usuario tras el análisis: "¿valdría la pena usar más vistas donde hay mucho solape?" →
> "implementalo"): peldaño nuevo en la escalada `1 vista → 2 vistas → hoja mayor`.**
>
> **Mecanismo — sin migración nueva**: `Retrieve` trae las cotas en AMBAS vistas y el reparto
> lo hacen mecanismos que ya existían: el dedup por carga (2ª tanda) reparte las recuperadas y
> `CollectRadialCandidates` (22ª/27ª) manda cada radio a la vista menos cargada.
> - `BuildViewsAndArrangeDimensionsWithSheetEscalation` gana `tryAlternativeLayout`
>   (callback opcional): con conflictos sin resolver, ANTES de crecer de hoja (o de conservar
>   el mejor resultado en A0) se le da al llamador una oportunidad de cambiar el layout en el
>   MISMO tamaño; el callback devuelve true solo la primera vez (muta su estado) — sin bucles.
> - `BuildSheetMetalViews` gana `twinView`: en Flat parte la celda de la cara en dos vistas
>   idénticas lado a lado ("Desarrollo" y "Desarrollo B", misma orientación, Retrieve activo en
>   ambas); en Bent, dos desarrollos gemelos; Complex no aplica (ya tiene 2 acotables).
> - `PartDrawingBuilder.Build`: flags `twinViewActive`/`twinViewTried` capturadas por los
>   delegados; el callback solo actúa en chapas Flat/Bent y una única vez.
> Las 18 piezas que ya salen 98–100 con una vista NO cambian (el peldaño solo se pisa con
> conflictos). Validación en curso al escribir esto.
>
> **Validación de la 29ª (corrida `_140652`, total 2231→2245, +14, cero regresiones)**:
> - P017 84→94: el rescate ITERADO eliminó el fuera-de-hoja del ⌀240 (una pasada no bastaba —
>   el re-render devolvía el texto al filo).
> - P010 66→70: el corredor del detalle liberó al R7 (ya no pisa ni invade); quedó R10 con el
>   único `solape-tabla` de toda la corrida → lo remata la 31ª.

> **2026-07-09 (29ª tanda) — validación de la 28ª (corrida `_135830`: P012 88→98, +10, total
> 2231, cero regresiones) y dos refinamientos sobre lo que resistió:**
>
> **(a) Rescate del borde ITERADO** (P017, ⌀240 seguía fuera): una sola pasada no basta — al
> reescribir Text.Origin, Inventor re-renderiza la cota unos milímetros más allá y las del filo
> vuelven a salirse. `RescueOutOfSheetTexts` itera hasta 3 pasadas con `sheet.Update()` entre
> ellas, hasta que ninguna caja REAL quede fuera o no haya progreso (mismo patrón que el
> re-encaje de la tabla de la 26ª).
>
> **(b) Corredor del detalle ANTES que el zoom** (P010, R7 seguía pisando la tabla): la
> búsqueda probaba corredor y ajustado POR CADA zoom — un ×5,0 sin sitio para textos ganaba a
> un ×2,7 holgado. Ahora dos rondas: primero TODOS los zooms con corredor (3 cm), y solo si
> ninguno cabe se aceptan huecos ajustados (con aviso en log "hueco AJUSTADO"): un detalle algo
> menor con sitio para sus textos vale más que uno grande asfixiado.
>
> PENDIENTE: corrida de validación en curso (P017 sin fuera-de-hoja, P010 sin solape-tabla).
> PROPUESTA ACEPTADA A FALTA DE CONFIRMACIÓN: vista GEMELA para chapas planas saturadas
> (peldaño nuevo en la escalada: 1 vista → 2 vistas → hoja mayor, con reparto semántico
> lineales/radiales y la migración por valor+ancla ya construida) — el usuario preguntó
> "¿valdría la pena?", análisis entregado, esperando el "adelante".

> **2026-07-09 (28ª tanda) — ataque a P012 (98→88 en `_134129`) y P010 (66): rescate
> post-render del borde y corredor de textos alrededor del detalle. Petición: "deja Inventor
> como está y ataca el P012 y P010".**
>
> **P012 — causa raíz medida**: el texto del ⌀1040 quedó a **−0,72 cm** del borde útil
> (`distancia_min_texto_borde_cm: -0,72`; en la corrida vieja vivía al filo, +0,49). Es la
> misma clase de fallo que la tabla de la 26ª: la caja que el optimizador traslada en memoria
> se leyó ANTES de mover los textos, y al renderizar (`sheet.Update`) la cota se recoloca unos
> milímetros — al filo del borde eso la saca fuera y el QA la castiga con el error más caro
> (fuera-de-hoja, −10). Afectaba igual al ⌀240 de P017.
> **Arreglo — `RescueOutOfSheetTexts`** (DrawingLayoutHelpers, tras `ApplyDimensionArrangement`
> y antes del QA): `sheet.Update()` y recolocación de TODO texto cuya caja real quede fuera del
> borde útil — mismo borde y misma inflación de caja angular que el QA (anti-divergencia), una
> escritura nativa por cota rescatada. Mata la CLASE de error, no el caso.
>
> **P010 — el `solape-tabla` + `invade-vista` de R7**: las cotas migradas al detalle salen en
> abanico alrededor de la vista de detalle, pero el hueco se buscaba solo para la CAJA del
> detalle (+1 cm) — los textos acababan pisando la tabla o la vista vecina. **Arreglo**: la
> búsqueda de hueco prueba primero con corredor de textos (`DetailDimCorridorCm` = 3 cm) y cae
> al ajustado de siempre si no hay sitio tan holgado.
>
> Los 9 cruce-linea restantes de P010 (60×⌀305 etc.) son de anclaje (estructurales) — no se
> tocan en esta tanda. Build 0 errores, tests OK. PENDIENTE: validar con la corrida en curso
> que P012 vuelve a ≥96, P017 pierde su fuera-de-hoja y P010 pierde el solape-tabla.

> **2026-07-09 (27ª tanda) — prioridad FUNCIONAL de cotas, cadenas como bloque y leaders por
> tramos: las tres primeras propuestas del documento de mejoras del usuario (nº1, nº3 y nº8),
> con el hallazgo de que la nº2 (coste global) YA estaba: el ratio solapes:cruces que propone
> (50:20) es exactamente el actual (2000:800); faltaban los términos de leader (esta tanda) y
> alineación (la cubre el aligner de la 24ª).**
>
> **Arquitectura (los dos módulos nuevos que pidió el usuario, SRP)**:
> - [src/Core/Layout/DimensionChainDetector.cs](src/Core/Layout/DimensionChainDetector.cs) —
>   cadenas de lineales: paralelas + misma fila (línea de cota real a <0,8 cm perpendicular) +
>   anclaje compartido (<0,2 cm); union-find, (a,b)+(b,c) → {a,b,c}. Opera sobre las
>   LinearShape REALES compartidas con optimizador/QA.
> - [src/Core/Layout/DimensionPriorityAnalyzer.cs](src/Core/Layout/DimensionPriorityAnalyzer.cs)
>   — única fuente del criterio de prioridad: GENERALES (lineales en banda ≥0,7 del mayor valor
>   lineal del plano, coherente con IsOverallDimensioned) peso 3; miembros de CADENA peso 2;
>   resto peso 1 (el "material de ajuste"). Pesos multiplicativos, no prohibiciones.
>
> **Optimizador** (DimensionLayoutOptimizer):
> - `Item.DisplacementWeight` (declarado en la sesión interrumpida) ahora SE USA: multiplica el
>   coste de moverse (desplazamiento + recargo de eje); los costes de conflicto NO escalan (una
>   violación dura es igual de grave la cause quien la cause).
> - **Orden de evaluación del ICM: las LIGERAS primero** — hallazgo del test: el descenso es
>   secuencial y quien se evalúa primero ante un conflicto es quien se aparta; sin este orden,
>   la funcional se movía ella misma aunque mover la auxiliar costara menos (ambos son mínimos
>   locales y el ICM no revierte). Orden estable por peso ascendente.
> - **Leaders por tramos** (propuesta nº8): candidatas con LeaderShape pagan por la longitud
>   REAL del leader resultante — <3 cm gratis / 3–6 +60 / 6–10 +180 / >10 +450 (siempre <
>   LineCrossingCost 800: descruzar no se compra con leaders kilométricos, pero un cruce
>   evitable tampoco justifica >10 cm).
>
> **Inventor**: `ComputeDimensionArrangement` construye en dos fases (metadatos → cadenas →
> pesos → items); el valor lineal se lee con EffectiveModelValue (guardado; ≤0 = no participa).
> Log: "N cadena(s) de cotas detectadas".
>
> **Tests** (`DimensionPriorityTests`): cadena de 3 detectada / misma-fila obligatoria / pesos
> (general>cadena>resto) / la funcional NO se mueve y la auxiliar sí / leader de 12 cm se
> retrae fuera del tramo caro. `dotnet run Core.Tests` → OK; build 0 errores 0 avisos.
>
> **ROADMAP de las propuestas restantes del documento** (dónde encajan cuando toquen):
> - nº4 (distribución uniforme): extender `AnnotationDensity` (25ª) con ocupación ANGULAR
>   alrededor de cada vista y un término de equilibrio en el coste unario.
> - nº5 (agrupación semántica): zonas preferentes por familia (radios/⌀/ángulos) como sesgo de
>   candidatas — apoyarse en RadialFanPlanner/LeaderPlanner existentes.
> - nº6 (simetría): detector de ejes de simetría en Core (anclas especulares) → candidatas
>   espejo con descuento de coste.
> - nº7 (optimización iterativa): YA existe — el ICM itera hasta convergencia (MaxPasses 20,
>   converge en 2-3); la mejora real sería re-perturbar (restart) tras converger con conflictos.
> - nº9 (mapa de espacio libre): generalizar los obstáculos a un mapa de ocupación de hoja
>   completo que genere candidatas no radiales en zonas vacías.
> - nº10 (estrategias por familia de pieza): Strategy en la capa de perfiles (IPlaneProfile ya
>   decide por propósito; la familia geométrica sería otra dimensión del perfil).
> - Avanzadas (SA/genéticos/NSGA-II): sustituir el corazón ICM por un `ILayoutSolver` — la
>   interfaz Item/Settings/Result ya lo permite sin tocar a los llamadores.

> **2026-07-09 (26ª tanda) — diagnóstico de la corrida `_122824` (la primera con 24ª+25ª):
> P010 sigue en 70 y la causa raíz del grueso perdido es la TABLA que miente al optimizador.
> Petición: "verifica los informes de calidad de la última ejecución y mira por qué con el
> sistema nuevo continúa dando error en P010".**
>
> **Lo que SÍ funcionó en `_122824` (P010/A2, score 78 del QA, 0 errores)**: detalle 'A' creado
> (×3,6) con 3 radiales migradas, 2 Ø fuera de la pieza con leader corto, abanico con
> orientación por coste, 9 textos alineados, 4 lineales reordenadas, estadística
> `densidad_anotaciones` en el informe. La escalada paró en A2 (antes A0): el detalle ya
> descarga la vista.
>
> **Diagnóstico de los 3 defectos restantes:**
>
> **(a) solape-tabla R10/R2 (78 → 70, los 8 puntos)** — cadena confirmada: la tabla se crea en
> buildViews y su RangeBox MIENTE hasta `sheet.Update()` (causa raíz ya documentada en la 23ª,
> `_112903`); el optimizador leía el obstáculo con la caja falsa y colocaba los textos migrados
> del detalle (abanicados hacia abajo, el detalle vive en la franja derecha sobre la tabla) en
> sitio "libre"; el QA hace update → la tabla enseña su extensión real → solape. Además el
> RE-ENCAJE final movía la tabla DESPUÉS de escribir las cotas (divergencia en el otro
> sentido). **Arreglo doble**: (1) `sheet.Update()` en el bucle de escalada tras
> produceDimensions y ANTES de leer obstáculos (un update por vuelta; el del QA se mantiene);
> (2) `GetExtraObstacles(sheet)` re-encaja la tabla (`CorrectPartInfoTablePlacement`) con la
> geometría ya comprometida ANTES de leer su caja — el optimizador esquiva la posición FINAL.
> El re-encaje post-QA queda de red de seguridad (debería ser no-op).
>
> **(b) 2 de 5 cotas del clúster no migraron EN SILENCIO** (el Ø7 se quedó en la vista
> principal cruzando el 1059 — warning `cruce-linea`): el emparejado por valor usaba solo
> tolerancia absoluta (0,05 mm) y el fallo hacía `continue` sin log. **Arreglo**: tolerancia
> RELATIVA además de la absoluta (máx(0,05 mm, 1% del radio)) y log explícito del fallo de
> emparejado.
>
> **(c) el detalle salió a ×3,6 = "0,72:1" (no estándar)**: con la vista a 1:5, la escalera
> {5,3,2} necesita zoom ≥10 y excede el ¼ de hoja → caía a la fórmula histórica. **Arreglo**:
> `DetailStandardScales` gana el **1:1** como último estándar — a 1:5 un detalle 1:1 ya es ×5 y
> la etiqueta es normativa (en P010/A2: zoom 5, ~12,5 cm de papel ≤ objetivo 20).
>
> **Cruces restantes de P010 (9)**: mayormente ESTRUCTURALES (auxiliares de posiciones 250/60/200
> que nacen dentro de la pieza y cruzan las filas exteriores 448/1059; R520 ídem) — el arreglo
> real sería sacar las posiciones al lado opuesto de la vista (candidato a tanda propia, junto
> al motor de niveles por categoría). El `448×1059` es el cruce de esquina de los dos contornos.
>
> Compila limpio (0 avisos) + Core.Tests OK. PENDIENTE relanzar generación y comprobar en P010:
> (a) sin `solape-tabla`; (b) las 5 del clúster migradas (o su fallo en el log); (c) etiqueta
> "ESCALA 1:1" en el detalle; (d) que el update extra por vuelta no dispara el tiempo de corrida.

> **2026-07-09 (25ª tanda) — revisión de DELINEANTE sobre P010 (ISO 129/ASME Y14.5): 10 cambios
> concretos, "6/10 en presentación, con estos cambios ~9,5/10". El plano revisado era ANTERIOR a
> la 24ª (el detalle "escala 0,75" y los leaders cruzados son de corridas previas), así que
> varios puntos ya estaban cubiertos; aquí se implementa lo genuinamente nuevo.**
>
> **Implementado en esta tanda:**
>
> **(pto 2) Escala ESTÁNDAR del detalle** (`TryCreateDetailForCluster`): el detalle busca una
> ampliación estándar ISO 5455 respecto al MODELO — `DetailStandardScales = {5:1, 3:1, 2:1}`, de
> mayor a menor — apuntando a ~¼ de hoja (diámetro objetivo = mitad del lado útil menor); si
> ninguna estándar cabe o no deja hueco (`FindFreeSpotForDetailView` se prueba por candidata,
> reintento descendente), se recae en la fórmula histórica (DetailViewTargetCm 9 cm, tope ×6).
> Fin de las etiquetas "ESCALA 0,75:1" y de los detalles enanos donde las cotas no cabían.
>
> **(pto 3) Leaders del detalle SIN cruces por construcción** — nuevo
> `RadialFanPlanner.PlanDirectionsMonotone(angles)` (Core): los slots del abanico se asignan en
> el MISMO orden angular que las anclas (desviación normalizada respecto a la media circular);
> anclas y textos conservan el orden circular → los leaders no pueden cruzarse. Usado en el
> abanico de las cotas migradas al detalle (donde la ausencia de cruces pesa más que la
> convención "mayor al extremo" del abanico por familias). Test `RunMonotoneCase`.
>
> **(ptos 5+10) Ø con el texto DENTRO de la pieza → fuera con leader corto** — nuevo
> `RelocateInsideDiameterTexts` (PartDrawingBuilder), llamado tras AddMissingRadialDimensions y
> ANTES del abanico: todo DiameterGeneralDimension cuyo texto cae dentro del rectángulo de su
> vista (Retrieve suele dejarlo en el centro del círculo — el Ø305 de P010 atravesaba la pieza)
> sale por el rayo centro-de-vista→ancla hasta justo fuera de la vista (`RadialExitDistance`).
> Una escritura nativa por cota; abanico y optimizador parten de ahí y lo conservan salvo
> conflicto. Efecto colateral deseado: los Ø de agujeros quedan pegados a la vista (≈ "nivel 2
> agujeros" del pto 4).
>
> **Ya cubierto por tandas anteriores (validar en corrida, no se tocó):** (1+9) "todo lo pequeño
> al detalle, solo generales en la vista principal" = migración completa de la 24ª (lineales
> cortas + radiales pequeñas + angulares; las grandes curvaturas nunca migran); (6) abanico con
> separación constante y sin mezclar R520 con pequeños = familias de la 24ª;
> (7) el 150° entre radios = escalonado angular de la 22ª + optimizador; (8) la tabla YA vive
> encima del cajetín abajo-derecha con el detalle preferido en la franja derecha media (18ª/23ª)
> — coincide con el boceto del delineante.
>
> **Parcial/diferido:** (pto 4) niveles por CATEGORÍA (pequeños→agujeros→radios grandes→
> generales): aproximado hoy por la suma de mecanismos (lineales por tamaño de la 17ª = generales
> al exterior; Ø fuera pegados a la vista; radios por abanico); un motor de filas por categoría
> para TODAS las anotaciones queda anotado como candidato de tanda propia, junto con la
> optimización global (nº5 de la 24ª).
>
> **Verificación**: Inventor.csproj compila (0 avisos); `dotnet run --project src/Core.Tests` →
> OK (cierra también el pendiente de la 24ª: las 4 suites nuevas + regresiones pasan).
> PENDIENTE la corrida real: (a) P010 con detalle(s) "2:1"/"3:1" de ~¼ de hoja y leaders del
> detalle sin cruces; (b) Ø305 con texto fuera y leader corto; (c) todo lo de la 24ª
> (migración de lineales, rotación de abanicos, alineación, densidad).

> **2026-07-09 (24ª tanda) — calidad de acotación en figuras densas (casos tipo P010): 8 mejoras
> pedidas por el usuario "priorizando legibilidad, no solo ausencia de solapes". Implementadas
> las nº 1, 2, 3, 4, 6 y 8 por su orden de prioridad; la 7 resulta estar ya cumplida por diseño
> (análisis abajo) y la 5 queda parcial/diferida.**
>
> **(1) MÚLTIPLES vistas de detalle** — `TryMoveDenseClusterToDetailView` →
> `TryMoveDenseClustersToDetailViews` + `CollectDenseClusters` + `TryCreateDetailForCluster`
> (PartDrawingBuilder): hasta `MaxDetailViewsPerSheet = 3` detalles por plano (antes 1), UN
> clúster geométrico por detalle. Los clústeres se extraen DISJUNTOS por vista (extracción
> iterativa: semilla más poblada → sus miembros salen del pool → siguiente) y se atienden por
> densidad de cotas descendente. Nombre ÚNICO por detalle ("DETALLE A/B/C" — dos vistas con el
> mismo nombre pueden hacer fallar AddDetailView). `FindFreeSpotForDetailView` ya evita los
> detalles anteriores (enumera sheet.DrawingViews en cada llamada) y `GetExtraObstacles` ya
> exponía la lista `_detailViews` completa a optimizador y QA.
>
> **(2) Migración COMPLETA de cotas locales** — nuevo `LinearDetailEntry` +
> `ResolveLinearEntries` (anclajes reales vía la misma LinearShape del optimizador/QA; vista
> propietaria = la que contiene AMBOS anclajes) y `TryMigrateLinearToDetail`: una lineal corta
> entra en el clúster solo si sus DOS anclajes caen en el vecindario (migrable entera); se
> recrea en el detalle mapeando los anclajes (centro de valla → centro del detalle, distancias
> ×zoom), emparejando contra los puntos anclables reales (`CollectAnchorPointsOfView`: extremos
> de curvas + centros de círculos, try/catch por propiedad; tolerancia
> `DetailLinearAnchorToleranceCm = 0,3`), conservando el TIPO (horizontal/vertical/alineada,
> `linear.DimensionType`) y VERIFICANDO el valor creado (>máx(0,2 mm, 1%) de error → se borra la
> nueva, la original no se toca — mismo patrón que la migración angular de la 23ª). Ranuras,
> chaflanes y patrones de taladros = lineales cortas + radiales pequeñas → quedan cubiertos; los
> ⌀ pequeños ya migraban (rama DiameterGeneralDimension). Con esto la vista principal tiende a
> conservar solo dimensiones generales, como pide la tanda. La valla (fence) del clúster ahora
> abarca también los anclajes de las lineales.
>
> **(3) Leaders inteligentes** — nuevo motor Core PURO
> [src/Core/Layout/LeaderPlanner.cs](src/Core/Layout/LeaderPlanner.cs) (`Score`: cruces
> leader×leader 400, leader×curva de pieza 120 — barato adrede, un leader que nace dentro de la
> pieza cruza el contorno sí o sí —, texto×texto 800, texto×curva 200).
> `FanConcentricRadialDimensions` evalúa ahora 7 ORIENTACIONES candidatas del abanico completo
> (giros de 15° hasta ±45°, `FanRotationStepRad`/`FanRotationSteps`) contra las curvas reales de
> la vista (ReadViewObstacles), las cajas de texto del resto de cotas y los abanicos YA
> decididos (placedLeaders/placedBoxes — dos grupos vecinos no eligen orientaciones cruzadas), con
> recargo `FanRotationPenaltyPerRad = 60` por desviarse de la natural. Solo gira cuando elimina
> cruces/solapes de verdad.
>
> **(4) Alineación automática de textos** — nuevo motor Core PURO
> [src/Core/Layout/DimensionTextAligner.cs](src/Core/Layout/DimensionTextAligner.cs): tras el
> optimizador, los textos con centros CASI alineados (tolerancia 0,75×altura de texto — siempre
> menor que el paso entre filas: no puede fusionar filas del escalonado) se ajustan a la Y/X
> media de su grupo, con guardas: ni solapes NUEVOS (gap = el MISMO DimensionGap del optimizador)
> ni salirse del borde útil; el miembro que violaría algo se queda quieto.
> `ComposeTextAlignment` (DrawingLayoutHelpers) COMPONE los ajustes con los Placements del
> optimizador antes de `ApplyDimensionArrangement` — sigue habiendo UNA escritura nativa por
> cota (restricción §5). `ComputeDimensionArrangement` devuelve ahora también los `Items` (las
> cajas leídas) para poder reconstruir las posiciones finales sin re-leer COM.
>
> **(6) Familias de radios en el abanico** — `FanDirectionsCore` SUBE a Core como
> [src/Core/Layout/RadialFanPlanner.cs](src/Core/Layout/RadialFanPlanner.cs) (lógica pura
> testeable; PartDrawingBuilder conserva el wrapper `FanDirections`): los radios se parten en
> FAMILIAS de tamaño (salto >2,5× abre familia) y cada familia recibe su propio sector separado
> `FamilySeparationRad` (~29°) — un R520 y un R10 concéntricos ya no se entremezclan. Con UNA
> familia el reparto es EXACTAMENTE el histórico (test de regresión).
>
> **(8) Densidad de anotaciones** — nuevo Core PURO
> [src/Core/Layout/AnnotationDensity.cs](src/Core/Layout/AnnotationDensity.cs):
> densidad = área de anotaciones / (hoja útil − vistas − tabla), umbral `DenseThreshold = 0,35`.
> Dos consumidores: (a) gate del detalle (`ComputeSheetAnnotationDensity`, PartDrawingBuilder) —
> con la hoja saturada el mínimo de cotas por clúster baja de 3 a 2 (crear detalle ANTES de
> recolocar indefinidamente); (b) estadística `densidad_anotaciones` en el .quality.txt
> (`ComputeFinalAnnotationDensity`, bucle de escalada).
>
> **(7) Regla de cotas exteriores — YA flexible por diseño, sin cambio de código**: la regla se
> impone como PRE-ordenación (`OrderLinearDimensionsBySize`) y el optimizador puede romperla
> pagando solo el coste de desplazamiento (~19 pts por invertir dos filas a paso 0,8) frente a
> 800 por cruce (`LineCrossingCost`) — invertir filas para eliminar un cruce ya es rentable, que
> es exactamente lo que pide la tanda ("penalizar ligeramente, no prohibir"). No se tocó nada.
>
> **(5) Optimización global — PARCIAL/diferida**: la alineación entra como post-pasada
> compuesta (nº4) y el ICM ya optimiza conjuntamente solapes+cruces+distancia; la función de
> coste ÚNICA con alineación/prioridad/longitud de leader integradas (rediseño del optimizador)
> queda anotada como pendiente para una tanda propia.
>
> **Tests nuevos** (registrados en el Main de Core.Tests): `RadialFanPlannerTests` (rayo natural,
> regresión de familia única, separación de familias), `LeaderPlannerTests` (cruce
> leader×leader, desempate por curva de pieza, solape de textos), `DimensionTextAlignerTests`
> (snap de fila/columna, guarda de solapes, idempotencia, filas distintas no se fusionan),
> `AnnotationDensityTests` (números conocidos, recorte al borde, hoja llena, vacío).
>
> **Estado de verificación**: Inventor.csproj compila limpio (0 avisos — confirma
> `LinearGeneralDimension.DimensionType` y la firma de `AddLinear` contra el interop 2027).
> **PENDIENTE: `dotnet run --project src/Core.Tests` (interrumpido por el usuario, sin ejecutar)
> y la corrida real** — validar (a) P010 con sus clústeres repartidos en 1–3 detalles legibles y
> las lineales cortas migradas con el valor correcto; (b) que la rotación de abanicos reduce
> cruces sin efectos raros; (c) que la alineación no introduce solapes (las guardas deberían
> impedirlo); (d) la estadística `densidad_anotaciones` en los .quality.txt y el gate de detalle
> en hojas saturadas.

> **2026-07-09 (23ª tanda) — detalle también para ÁNGULOS apiñados (con el "globo" que pide el
> usuario = la valla+etiqueta nativa del detalle), preferencia por la DERECHA, y el arreglo REAL
> de la tabla sobre el cajetín (re-encaje final post-update). Peticiones: "si existen muchas
> cotas y ángulos juntos, un globo marcando que se detalla a la derecha, y a la derecha se
> dibuja la parte con conflictos" + los defectos visibles de la captura de P010.**
>
> **Detalle mixto radios+ángulos** (PartDrawingBuilder): `ResolveAngularEntries` (vértices
> reales vía la misma AngularShape del optimizador/QA); la detección de clúster denso cuenta
> centros radiales Y vértices angulares juntos; `TryMigrateAngularToDetail` recrea el ángulo
> sobre la pareja de rectas del detalle con la misma apertura (o su suplementario — entre
> RECTAS el ángulo vive en [0°,90°]), vértice dentro del detalle, texto sobre la bisectriz, y
> **verifica el valor creado** (si Inventor eligió otro sector, se borra la nueva y la original
> no se toca). El "globo" que marca la zona es la valla circular + etiqueta que Inventor dibuja
> en la vista padre para todo detalle (ShowLabel=true). `FindFreeSpotForDetailView` prueba
> primero las tres candidatas de la DERECHA (media/superior/inferior).
>
> **Diagnóstico de la captura del usuario (corrida `_112122`, P010 a 76)** — tres defectos:
> (1) tabla sobre el cajetín → el QA nuevo lo cazó (`tabla-colocacion`); (2) nota de chapa
> "Espesor/Material" FUERA del marco derecho — se colocaba en `tb.MaxPoint.X + 1` y el cajetín
> ya toca el marco; además duplicaba a la tabla → ahora solo se crea como respaldo si la tabla
> falló, en la franja inferior-izquierda; (3) etiqueta "DETALLE .D2" en mitad del plano = vista
> de detalle HUÉRFANA de la vuelta A2 de la escalada (el borrado fallaba en silencio) →
> `DeleteStaleDetailViews(sheet)` ahora registra fallos y además BARRE la hoja eliminando
> cualquier `kDetailDrawingViewType` superviviente (todas las de un plano de pieza son nuestras).
>
> **Tabla sobre el cajetín — causa raíz confirmada en `_112903`**: la corrección multi-pasada al
> CREAR la tabla convergía sin diagnóstico… y el QA seguía marcando `tabla-colocacion` — el
> RangeBox de una CustomTable recién creada NO refleja su geometría renderizada hasta el
> `sheet.Update()` (que hace el QA). Arreglo: `CorrectPartInfoTablePlacement` (multipasada
> absoluta reutilizable) se llama al crearla Y como **RE-ENCAJE FINAL** tras el optimizador,
> justo antes de `ApplyPartInfoTableChecks` — con la geometría ya actualizada.
>
> PENDIENTE: validar con la corrida en curso que (a) P010 pierde el `tabla-colocacion` y los
> restos de detalle huérfanos, (b) la nota de chapa ya no aparece, (c) la migración angular no
> rompe nada donde no hay clústeres angulares.

> **2026-07-09 (22ª tanda) — los tres "sigue siendo mejorable" del usuario: (1) escalonado de
> ÁNGULOS por vértice, (2) vista de DETALLE para clústeres densos tipo P010, (3) selección de la
> vista MENOS CARGADA para las radiales añadidas.**
>
> **(1) `DrawingLayoutHelpers.StaggerAngularDimensionsByVertex`** — el "abanicado" de los
> ángulos, pendiente exacto del 07/07 ("pre-escalonar radios por clúster de vértice antes de
> optimizar"): las angulares que comparten vértice (±0,5 cm, vía `AngularShape` real) salen cada
> una a un ANILLO distinto sobre su propia bisectriz (separación = max(stepCm, 2·margen de arco
> + espaciado)). Llamado en el bucle de escalada junto a la ordenación por tamaño (aplica a
> piezas Y estructuras); el optimizador (que mueve angulares por su eje radial) parte del
> escalonado. Una escritura nativa por cota movida.
>
> **(2) Vista de DETALLE para clústeres densos** (`TryMoveDenseClusterToDetailView`,
> PartDrawingBuilder) — la solución correcta anotada desde la 4ª tanda para P010: si una vista
> concentra ≥3 cotas radiales PEQUEÑAS (radio en papel < vecindario) en un vecindario del 12 %
> de la vista, se crea una vista de detalle circular ampliada (zoom 1,8–6×, objetivo ~9 cm de
> papel) en un hueco libre (`FindFreeSpotForDetailView`: franja derecha/esquinas, evitando
> vistas y tabla) y esas cotas MIGRAN: se recrean sobre las curvas del detalle (emparejadas por
> valor de radio) y las originales se borran solo si la nueva se creó bien. Firma de
> `AddDetailView` VERIFICADA por reflexión contra el interop 2027 (ruta real:
> `C:\Program Files\Autodesk\Inventor 2027\...`): `AddDetailView(ParentView, Position,
> ViewStyle, CircularFence, FenceCenterOrCornerOne, FenceRadiusOrCornerTwo, [AttachPoint],
> [Scale], [ShowLabel], [Name])` — devuelve `DetailDrawingView` (cast explícito a DrawingView).
> Ciclo de vida como la tabla: `_detailViews` se borra/recrea por vuelta de escalada
> (`DeleteStaleDetailViews` en buildViews); el detalle entra como obstáculo del optimizador/QA
> (`GetExtraObstacles` — el parámetro `extraObstacle` pasó a lista `extraObstacles`).
> Conservador: máx. 1 detalle por plano, grandes curvaturas nunca migran, cualquier fallo deja
> el estado original. **SEMÁNTICA RUNTIME SIN VALIDAR** (¿fence en coords de hoja?, ¿Retrieve
> del detalle?, ¿borrado en escalada?) — el candidato nº1 a miniproyecto si la primera corrida
> falla.
>
> **(3) Selección de vista por CARGA para radiales añadidas** (`CollectRadialCandidates`
> reescrito): antes ganaba siempre la primera vista por prioridad donde el radio fuera visible;
> ahora se recogen OPCIONES por valor de radio (una por vista) y gana la vista con MENOS cotas
> (carga inicial = cotas existentes cuyo texto cae en la vista o su corredor; desempate estable
> por prioridad). Complementa el "reparto por carga" que las recuperadas ya tenían en
> `DeduplicateAcrossViews` (2ª tanda).
>
> PENDIENTE de validar con corrida real: (a) los pares angulares de P010/P021/P022 separados en
> anillos; (b) P010 con su clúster R10/R2/R7 migrado a un "DETALLE" legible (y si AddDetailView
> falla en runtime, el log lo dirá sin romper el plano); (c) que el reparto por carga no manda
> radiales a vistas raras (el desempate por prioridad debería contenerlo).

> **2026-07-09 (21ª tanda, verificación) — corrida `_104753` valida la 20ª: tabla ESTABLE en el
> redimensionado y P010 62→72→84. Petición: "asegura que la tabla al redimensionar no quede
> fuera del plano y revisa la calidad de cotas del P010".**
>
> **Tabla ✓**: en toda la corrida, 26 tablas de 10×5,9–7,2 cm (P010 por hoja: A3 6,4 / A2 6,4 /
> A1 6,8 / A0 7,2 — antes 7,7→14,4→22,4), cero avisos de "no cabe". Los tamaños de texto propios
> + truncado de la 20ª resolvieron el crecimiento; el clamp queda de red de seguridad. Fix menor
> de paso: la estadística `vistas` del informe contaba la tabla como vista (obstáculo extra) —
> ahora cuenta las vistas REALES (`allViews.Length`).
>
> **P010 (84, 0 errores, cobertura 100%)**: abanico actuó (3 radiales concéntricas), 4 lineales
> reordenadas, distancia texto-texto 0,70→1,90 cm, sin invade-vista ni solapes. Los 8 cruces
> restantes son mayormente ESTRUCTURALES: las cotas de contorno 1059,57/448,43 (fila exterior)
> cruzadas por leaders de features interiores (R520/R10/⌀7) — un leader que nace dentro de la
> pieza cruza el contorno sí o sí. Sigue escalando a A0 por 1 conflicto (−2 pts): candidato a
> umbral "no escalar por ≤N conflictos".
>
> **Hallazgo colateral — E01 70→62**: los cruces pasaron de 9 a 13 entre `_095301` y `_103132`
> (la envolvente 1020, ahora en fila exterior por la ordenación por tamaño, es cruzada por las
> líneas de tramos interiores de otras filas) + los 2 errores de cobertura-union de siempre
> (6 tramos sin_ancla). Revisar si conviene eximir a las ESTRUCTURAS de la reordenación o tratar
> los cruces de cadena↔envolvente como redundancia aceptada.

> **2026-07-09 (20ª tanda) — abanico también para los radios RECUPERADOS concéntricos (caso
> P010 R10/R2) y tabla de información SIEMPRE dentro del plano. Petición del usuario: "revisa la
> acotación de radios pequeños y concéntricos como los de la figura del contexto y asegura que
> la tabla de información se encuentre dentro del plano; después con el espacio sobrante se
> disponen las vistas y cotas".**
>
> **1. Radios pequeños/concéntricos** — el pendiente de la 4ª tanda ("los radios diminutos
> adyacentes de P010 son RECUPERADOS, el abanicado no los toca") queda cerrado:
> `FanConcentricRadialDimensions` (nuevo, PartDrawingBuilder) abanica TODAS las cotas
> radiales de cada vista — recuperadas incluidas — tras `AddMissingRadialDimensions`. El centro
> de una recuperada no sale de `Intent.Geometry` (null): se resuelve contra las curvas
> circulares de su vista emparejando por VALOR de radio y exigiendo que el ancla esté SOBRE la
> curva (|dist(ancla,centro) − r×escala| < 0,15 cm — distingue dos agujeros del mismo radio).
> Una pasada de escaneo por vista (no por cota); grupos de ≥2 por (vista, centro ±0,5 cm);
> `FanDirectionsCore` extraído del abanico de creación (mismo criterio para añadidas y
> recuperadas); una escritura nativa por cota movida ANTES del optimizador (mismo patrón que la
> ordenación por tamaño de la 17ª).
>
> **2. Tabla dentro del plano** — diagnóstico con el log de `_103132`: la tabla salía de
> 10×7,7 cm en A3 pero crecía a **14,4 (A1) y 22,4 cm (A0)** — hereda el estilo de texto ACTIVO
> del documento, que `ApplyDimensionTextHeightForSheet` agranda en cada vuelta de la escalada
> (A1/A0: 7/10 mm). Tres arreglos en `RecreatePartInfoTable`:
> (a) tamaños de texto PROPIOS de la tabla (título 4 / cabecera 3 / datos 3 mm), independientes
> del texto de cota; (b) valores truncados a 32 caracteres (los largos partían la celda en
> varias líneas y multiplicaban la altura); (c) clamp final: si la caja real sobresale del borde
> útil por la derecha o por arriba se desplaza hacia dentro, y si no cabe entre cajetín y borde
> queda avisado en el log. El layout ya usaba la extensión REAL de la tabla, así que al
> encogerse la tabla el espacio sobrante vuelve automáticamente a vistas y cotas.
>
> PENDIENTE de validar: (a) P010 con R10/R2 abanicados y legibles; (b) tablas de 10×~7 cm
> constantes en TODAS las hojas del log (ninguna >8 cm); (c) que el emparejado por valor no
> mueve una cota radial a un agujero equivocado (la condición ancla-sobre-curva debería
> impedirlo).

> **2026-07-09 (19ª tanda) — planos de fabricación de UNA vista (chapa plana): isométrica de
> ESQUINA proporcional a la hoja y la vista única con todo el resto del espacio. Petición del
> usuario: "que la isométrica se muestre en la esquina superior derecha con un tamaño acorde al
> del plano y el resto del espacio, sin contar el de la tabla, se utilice para el dibujo de la
> vista y la organización de cotas".**
>
> **Antes**: el caso Flat reservaba una COLUMNA derecha entera del 30 % (la iso solo usaba su
> mitad superior) y la escala salía del peor caso multi-vista (58 % — 14ª tanda), así que la
> vista única no aprovechaba ni su propia celda.
>
> **Ahora**:
> - Nuevo `ViewLayoutKind.SheetMetalSingleView`: fracciones de esquina compartidas
>   (`SingleViewIsoWidthFraction` 0,24 × `SingleViewIsoHeightFraction` 0,30 del área útil) entre
>   la base de escala y `BuildSheetMetalViews` (anti-divergencia). En A0 la esquina es 26×22 cm;
>   en A3, 7,7×5,9 — proporcional a la hoja.
> - Caso Flat: la CARA (vista única acotada, Retrieve activo) tiene celda a ALTURA COMPLETA con
>   ancho hasta la esquina de la iso, recortada además por la izquierda de la tabla de
>   información. El hueco bajo la iso queda libre para cotas. Escala en A3 de P010: 1:10 → **1:5**
>   (la base pasa de 18,6 a 22,8 cm de celda).
> - `BuildSheetMetalViews` recibe ahora la extensión completa de la tabla `(LeftX, TopY)`:
>   Bent/Complex también recortan su celda principal por la izquierda de la tabla en hojas
>   pequeñas (la tabla es de ancho fijo ~10 cm y en A3 invadía ~1,4 cm del desarrollo de Bent).
>
> PENDIENTE de validar: (a) P010/P012 y demás Flat con la vista casi a hoja completa y la iso de
> esquina legible; (b) que la iso de esquina no queda demasiado pequeña para piezas muy 3D (la
> IsoSafetyFactor ya reduce −38 %); (c) que el hueco bajo la iso lo aprovecha el optimizador.

> **2026-07-09 (18ª tanda) — tabla de INFORMACIÓN DE PIEZA abajo a la derecha en todo plano de
> fabricación: la tabla se integra PRIMERO y las vistas/cotas usan el espacio restante. Petición
> del usuario (mensaje interrumpido por la 17ª y retomado): "integrar abajo a la derecha una
> tabla con la información de cada pieza; primero se integra la tabla y después con el espacio
> restante se colocan las vistas y cotas". La otra mitad del mensaje (reutilizar planos entre
> piezas con medidas exactas iguales) YA existía — 11ª tanda, PartSignature+PartDrawingReuseTracker.**
>
> **`PartDrawingBuilder.RecreatePartInfoTable`** (nuevo): `sheet.CustomTables.Add` (mismo
> mecanismo probado de la tabla del despiece, incl. `kBottomUpDirection` + reposicionado sobre
> el cajetín), 2 columnas Dato/Valor (3,2+6,8 cm), filas con lo disponible de
> `InventorComponentInfo`: Pieza, Referencia, Descripción, Material, Medidas L×W×H,
> Espesor (solo chapa), Cantidad, Masa — las vacías se omiten. Colocada encima del cajetín
> (fallback: borde inferior). Vive como CAMPO y se borra/recrea en cada vuelta de la escalada de
> hoja (la crea el delegado buildViews, ANTES de las vistas). Si falla, se sigue sin tabla.
>
> **El layout respeta la tabla**:
> - `ComputePartGridCells`/`BuildPartGridViews` aceptan la extensión de la tabla: la fila
>   inferior (Superior/Trasera) se detiene a su izquierda. La celda superior (base de la escala
>   PartGrid) no cambia → el cálculo de escala sigue válido sin re-plumbing.
> - `BuildSheetMetalViews` acepta `tableTopY`: en Complex la columna derecha (iso + plegada) se
>   reparte el tramo POR ENCIMA de la tabla; en Flat/Bent la iso ya vive en la mitad superior y
>   no choca.
> - **La tabla es OBSTÁCULO del optimizador y del QA**: nuevo parámetro `extraObstacle` de
>   `BuildViewsAndArrangeDimensionsWithSheetEscalation` — un `ViewObstacles` sin segmentos (caja
>   completa) construido desde el RangeBox real de la tabla, añadido a la MISMA lista que
>   consumen optimizador y QA (anti-divergencia): ninguna cota se coloca encima y si acaba ahí
>   puntúa `invade-vista`.
>
> PENDIENTE de validar con corrida real: (a) tabla legible en A3–A0 (el texto usa el estilo de
> plantilla — si en A0 queda pequeño, dimensionarlo como ApplyOverviewAnnotationStyles);
> (b) que la fila inferior recortada no encoge de más Superior/Trasera en A3; (c) que Delete()
> de la tabla funciona entre vueltas de escalada (si no, tablas duplicadas).

> **2026-07-09 (17ª tanda) — regla de delineación: dentro de cada lado de una vista, la medida
> MENOR pegada a la vista y la MAYOR en la fila exterior. Petición del usuario: "las medidas más
> grandes deben quedar más al exterior y las más pequeñas más cerca de la vista".**
>
> **`DrawingLayoutHelpers.OrderLinearDimensionsBySize`** (nuevo), llamado en el bucle de
> escalada tras `produceDimensions` y ANTES de leer cajas/optimizar — así el optimizador parte
> del orden correcto y su `DisplacementCostPerCm` lo preserva salvo conflicto real:
> - Clasifica cada cota LINEAL por (vista más cercana, lado arriba/abajo/izda/dcha) usando su
>   línea real dibujada (`LinearGeneralDimension.DimensionLine`, hallazgo §4). Las cotas cuya
>   línea queda DENTRO de la vista no se tocan (acotan entre features, territorio del
>   optimizador); radios/diámetros/angulares tampoco.
> - Dentro de cada lado: orden ascendente por `EffectiveModelValue`; una cota solo sube de fila
>   cuando su tramo SOLAPA con el de una menor ya colocada (las no solapadas comparten fila,
>   como un delineante). Filas a `BaseDimensionOffsetCm + fila × stepCm` del borde de la vista
>   (mismo `stepCm` escalado con el texto que usa el optimizador).
> - UNA escritura nativa (`Text.Origin`) por cota reordenada, movida solo en perpendicular (la
>   línea sigue al texto) — mismo volumen de escrituras que `ApplyDimensionArrangement`, no una
>   ráfaga por candidata (restricción §5 de ráfagas `DLxMoveDrawingDimTextRequest`).
> - Aplica a piezas Y estructuras (bucle compartido): las cadenas de posición de estructura ya
>   se apilaban por longitud; esto las normaliza al mismo criterio (envolvente total → fila más
>   exterior).
>
> PENDIENTE de validar con corrida real: (a) que las cotas grandes (contornos 1059/448 de P010)
> salen a filas exteriores y las pequeñas quedan pegadas a la vista; (b) que el optimizador no
> deshace el orden al resolver solapes; (c) efecto en los scores (los cruces de P010 deberían
> bajar al dejar de cruzar las cotas pequeñas por dentro de las grandes).
>
> NOTA — pendiente de la misma sesión, interrumpido por esta petición: tabla de información de
> pieza abajo a la derecha en los planos de fabricación (primero la tabla, después vistas/cotas
> en el espacio restante). La REUTILIZACIÓN de planos entre piezas idénticas que pedía el mismo
> mensaje YA existe desde la 11ª tanda (PartSignature + PartDrawingReuseTracker, conectada en
> App y Desktop).

> **2026-07-09 (16ª tanda) — globos del DESPIECE repartidos equitativamente entre las vistas.
> Petición del usuario: "en los subconjuntos .iam formados por piezas, que los globos queden
> distribuidos entre las vistas con reparto equitativo entre los elementos que se vean por cada
> vista; si no se ve en esa vista no debe mostrarse el globo ni el número".**
>
> **Comportamiento por tipo de plano** (nuevo parámetro `distributeBalloons` de
> `CreateBalloonedAssemblyDrawing`):
> - **Despiece de estructura** (`CreateStructureOverviewDrawing`) → `true`: **UN solo globo por
>   componente**, colocado en la vista donde se ve que MENOS globos lleva hasta ese momento
>   (`TryAddDistributedBalloon`: candidatas = vistas con curva PROPIA del componente
>   — `FindOwnedCurve`, la curva queda resuelta y no se re-escanea al colocar — ordenadas por
>   carga real, desempate estable por orden de vista). Si el componente no se ve en una vista,
>   ahí no aparece ni globo ni número. Solo si NINGUNA vista muestra curva propia se cae a la
>   nota por bbox proyectado (nivel 2 del fallback), también a la vista menos cargada.
> - **Conjunto raíz** (`CreateAssemblyOverviewDrawing`) → `false`: se mantiene el marcado en
>   TODAS las vistas donde la subestructura es visible (petición explícita del 2026-07-08) vía
>   `AddBalloonToAllVisibleViews` (el bucle de siempre). Fácil de unificar si el usuario quiere
>   el reparto también aquí.
>
> **La "carga" de una vista es su lista `placedByView`** — los puntos que
> `ComputeBalloonPointOutsideView` va registrando al colocar cada globo/nota: la equidad se mide
> contra lo realmente colocado, no contra intenciones. De paso, `TryAddBalloonForPart` (140
> líneas, dos responsabilidades) se dividió en `TryAddNativeBalloon` (globo con leader sobre
> curva propia) + `TryAddFallbackNote` (nota por bbox), y el original queda como composición de
> ambos para el modo todas-las-vistas.
>
> PENDIENTE de validar: regenerar y comprobar en los `_Despiece.idw` que cada número aparece UNA
> vez, que las 4 vistas llevan un nº similar de globos y que ninguna pieza oculta en una vista
> recibe globo ahí. Los despieces anidados (12ª tanda) heredan el reparto automáticamente.

> **2026-07-09 (15ª tanda) — fuera la "Jerarquía documental" del plano de conjunto. Petición del
> usuario: "quita la lista de jerarquía documental en el .iam; que esté solo la tabla de
> subconjuntos y las vistas con los globos de los subconjuntos".**
>
> **Cambios** ([src/Inventor/DrawingCreator.cs](src/Inventor/DrawingCreator.cs)): el parámetro
> `showLegend` de `CreateBalloonedAssemblyDrawing` desaparece (su único uso era el conjunto);
> `AddHierarchyLegend` eliminado; la nota de "piezas sin globo" pasa a ocupar el arranque de la
> franja inferior-izquierda (antes se desplazaba +40 cm a la derecha de la leyenda). La franja
> `LegendStripCm` (7 cm) SE CONSERVA: sigue siendo el sitio determinista de esa nota de fallback
> y el suelo de las vistas del layout en L. También borrados `Core/Rules/AssemblyHierarchyFormatter.cs`
> y `AssemblyHierarchyNode.cs` (código muerto: la leyenda era su único consumidor).
>
> Compila limpio (Inventor/App/Core/Core.Tests, 0 avisos); el .sln completo solo falla al copiar
> Desktop.dll si la app WPF está abierta (mismo aviso de la 14ª tanda). PENDIENTE: regenerar el
> `_Conjunto.idw` y confirmar que queda tabla + 4 isométricas con globos, sin el bloque de texto
> "Jerarquía documental" abajo a la izquierda.

> **2026-07-09 (14ª tanda) — la ESCALA de los planos de chapa se calcula contra su celda REAL:
> las vistas de los planos de 1 vista dejan de salir diminutas con la hoja vacía. Petición del
> usuario tras revisar la corrida `_091137`: "en los planos de fabricación de una vista, que el
> tamaño de la vista y de la isométrica vayan acorde al plano para que no sobre tanto espacio y
> las cotas puedan estar más repartidas".**
>
> **Diagnóstico (informes + log de `_091137`)**: P010 (chapa Flat, desarrollo 1060×469 mm) salía
> en A3 a **1:25** — vista de ~4×2 cm dentro de una celda real del 70 % del ancho (~19 cm). La
> causa: `ChooseSheetSizeAndScale`/`RescaleForLargerSheet` calculaban la escala de chapa con la
> celda de la REJILLA de 4 columnas (¼ del ancho ≈ 5 cm en A3), no con la celda de su layout.
> Con la vista diminuta, las 16 cotas se amontonaban alrededor (10 conflictos), la escalada
> subía A3→A2→A1→A0 arrastrando la MISMA base minúscula (A0 a 1:5 en hoja de 119 cm) y los
> informes lo delataban: `distancia_min_texto_borde` 4–7 cm de margen muerto, cruces
> concentrados junto a la vista (P010 62, P021 86, P022 83). `AdjustScalesToFit` solo encoge,
> nunca agranda — la vista jamás crecía hasta su celda.
>
> **Cambio**: `ViewLayoutKind` gana **`SheetMetal`** — la escala ortogonal se calcula contra la
> vista principal REAL (58-70 % del ancho útil a toda altura; peor caso Complex 0,58) y la iso
> contra la franja lateral. Las fracciones (0,70 Flat/Bent, 0,58 Complex) viven ahora como
> constantes compartidas en `DrawingLayoutHelpers` (`SheetMetalMainWidthFraction*`) y
> `BuildSheetMetalViews` las consume — mismo principio anti-divergencia que
> `TryGetCurveRadiusCm`. `PartDrawingBuilder` pasa `SheetMetal` cuando hay chapa (escala inicial
> + escalada de hoja). Resultado esperado en P010/A3: 1:25 → **1:5** (vista ~19 cm llenando su
> celda), cotas con sitio real para repartirse alrededor.
>
> **Confirmación de la 12ª tanda en `_091137`**: `cobertura-union` ya penaliza — E03 con 0 cotas
> pasó de 100 vacuo a **82** (3 ejes sin cota × −6), E01 70. Los .quality.txt de estructura
> traen las estadísticas `union_eje_x/y/z`.
>
> PENDIENTE de validar (relanzar generación): (a) P010/P021/P022 y demás chapas con vista
> llenando la hoja y menos cruces; (b) que las chapas PEQUEÑAS no salgan a escalas de ampliación
> raras (NormalizeScaleDown limita a escalas estándar ≤10:1); (c) que la escalada de hoja se
> dispare menos (con la vista grande, las cotas tienen espacio en A3). NOTA: el build del .sln
> completo falla al copiar Desktop si la app WPF está abierta — cerrar Desktop y recompilar
> (Inventor.csproj y App.csproj compilan limpio).

> **2026-07-09 (13ª tanda) — layout de plano de FABRICACIÓN (.ipt): isométrica GARANTIZADA
> arriba a la derecha y las demás vistas repartidas en el espacio restante, con las cotas
> naciendo pegadas a su vista. Petición del usuario: "cuando sea plano de fabricación asegura
> que exista una vista isométrica arriba a la derecha y las otras se repartan entre el espacio
> restante, haciendo que las cotas queden bien distribuidas sin alejarse demasiado de la figura".**
>
> **Diagnóstico**: la rejilla de 4 columnas (`AllViews`/`ComputeGridLayout`) ya ponía la iso en
> la 4ª columna, pero la fila inferior tenía UNA sola vista a la izquierda y ~3 celdas vacías, y
> las 5 celdas eran iguales y estrechas (A3: 5 cm de ancho útil por celda) — vistas pequeñas y
> cotas empujadas lejos por falta de espacio. En chapa, `Complex` ponía la iso ABAJO-derecha y
> `Flat` no tenía isométrica.
>
> **`ViewLayoutKind { StandardGrid, PartGrid }`** (DrawingLayoutHelpers): el layout nuevo de
> fabricación convive con la rejilla de siempre — las ESTRUCTURAS no cambian (siguen con
> `BuildStandardGridViews`).
>
> **`ComputePartGridCells` + `BuildPartGridViews`** (nuevos): isométrica en celda RESERVADA
> arriba a la derecha (30 % del ancho útil) y las 4 ortogonales en L — Frontal/Lateral en la
> fila superior izquierda, Superior/Trasera en la fila inferior a TODO el ancho. En A3 la celda
> ortogonal pasa de 5 cm a 7,2 (arriba) y 14 (abajo) → escala ortogonal base +44 %; con vistas
> mayores y sin celdas muertas, las cotas (que nacen a `BaseDimensionOffsetCm` del borde de su
> vista y cuyo optimizador penaliza el alejamiento por `DisplacementCostPerCm`) quedan pegadas a
> la figura. No se tocó ninguna constante del optimizador.
>
> **Escala acorde al layout real**: `ChooseSheetSizeAndScale`, `RescaleForLargerSheet`,
> `ComputeScalesForCurrentSheetSize` y `BuildViewsAndArrangeDimensionsWithSheetEscalation` ganan
> un `ViewLayoutKind` (por defecto StandardGrid — cero cambios para estructuras): con PartGrid
> la ortho se calcula contra la celda ortogonal MÁS PEQUEÑA del layout nuevo y la iso contra su
> celda propia. `PartDrawingBuilder` pasa PartGrid en piezas no-chapa (vistas + escala + escalada
> de hoja); la chapa conserva su base de escala de rejilla (conservadora, documentada en la 6ª
> tanda) porque construye sus propias vistas.
>
> **Chapa — la esquina de la isométrica es fija**: `Complex` intercambia iso ↔ plegada (iso
> arriba-dcha, plegada acotada abajo-dcha); **`Flat` pasa de 1 a 2 vistas** — la cara (Retrieve
> activo, 70 % del ancho) + isométrica arriba-dcha solo visual. Esto AFINA la norma de la 7ª
> tanda ("plana → 1 vista"): la vista ACOTADA sigue siendo una sola; la iso es apoyo visual,
> como la del caso Bent. `Bent` ya cumplía.
>
> PENDIENTE de validar con ejecución real: (a) que las piezas no-chapa salen con la iso
> arriba-dcha y las 4 ortogonales en L sin solapes (AdjustScalesToFit media si el bbox es muy
> apaisado); (b) que la escala mayor no dispara escaladas de hoja inesperadas; (c) el aspecto de
> los planos de chapa Flat con la iso nueva (¿molesta en piezas muy anchas?).

> **2026-07-09 (12ª tanda) — cierre de los 4 huecos de la revisión "¿las subestructuras .iam
> llevan las cotas necesarias para el montaje?", implementados por orden pedido por el usuario:
> 4 (QA de unión) → 2 (reintento de ancla) → 5 (cota rota no aborta) → 1 (recursión anidada).**
>
> **(4) El QA ya mide la cobertura de unión** — cierra la deuda anotada el 06/07 ("E03 con 0
> cotas puntuaba 100"). `UnionCoverage` se movió de clase interna de `StructureDrawingBuilder` a
> [src/Core/Quality/UnionCoverage.cs](src/Core/Quality/UnionCoverage.cs) (contadores puros, sin
> COM, testeables): por eje, Expected/Placed/Dedup/NoAnchor/NoView/TooShort y el nuevo `Failed`
> (error COM al crear la cota). `ApplyTo(QualityReport)` añade UNA incidencia (Error) por eje con
> huecos reales — `MissingCount = sin_ancla + sin_vista + error`; cortos (omitidos adrede) y
> dedup NO penalizan — más una estadística `union_eje_x/y/z` por eje.
> `DrawingQualityAnalyzer` gana la categoría **`cobertura-union` (−6, mismo peso que
> `cobertura`)** y un `Rescore(report)` público (la puntuación sigue siendo autoridad única del
> analizador; el generador no conoce pesos). `StructureDrawingBuilder.Build` captura la cobertura
> de la ÚLTIMA vuelta de la escalada de hoja (cada vuelta regenera todo), la vuelca al informe y
> re-puntúa — el `.quality.txt` de estructura ya no puede dar 100 "vacuamente limpio".
>
> **(2) Reintento de tramos sin ancla en la otra vista candidata**: el round-robin de
> `Distribute` asigna cada tramo por punto medio, no por disponibilidad de anclas — un tramo que
> caía en una vista sin arista/centro cerca de sus extremos se PERDÍA aunque la otra candidata sí
> pudiera anclarlo. Ahora la pasada principal encola esos fallos (si hay 2ª vista candidata) y
> una pasada de rescate los intenta en la otra; `sin_ancla` solo se cuenta al fallo definitivo.
> Nuevo `ViewPlacementState` (pares de aristas usados + filas de escalonado) por vista,
> compartido entre ambas pasadas — sin él, la 2ª pasada podía duplicar un par de anclas o pisar
> una fila.
>
> **(5) Una cota rota ya no aborta el lote** (misma lección que "cota rota = pieza perdida" del
> 07/07, que solo estaba aplicada en piezas): `AddTargetsToView` envolvía el bucle entero en un
> try/catch — un `AddLinear` con error COM perdía TODOS los tramos restantes de esa vista sin
> clasificarlos. Ahora el try/catch es POR TRAMO; las claves de dedup (`edgeKey`/`modelKey`) y la
> fila de escalonado se marcan solo TRAS crear la cota, así el tramo fallido queda libre para el
> reintento en la otra vista (o cuenta como `error` en la cobertura). Igual en `AddAnglesToView`:
> catch por ángulo, y el ángulo fallido no se marca en `placedAngles` (una vista posterior del
> mismo plano puede reintentarlo).
>
> **(1) Recursión real de subestructuras anidadas** — cumple la regla de la jerarquía ("un IAM
> genera plano de ensamblaje y continúa; cada nodo documenta a sus hijos directos"): antes solo
> el primer nivel tenía plano de montaje y las medidas de unión internas de un .iam anidado no
> existían en NINGÚN plano (se aplanaba como un bloque bbox en el Acotado del padre — lo cual es
> correcto para el padre, pero nadie documentaba su interior). Cambios:
> - `StructureInfo.SubStructures` (árbol recursivo de .iam internos).
> - `AssemblyReader.ReadOccurrenceRecursive` acepta una PILA de ámbitos + recolector de
>   subestructuras, en la MISMA pasada única de siempre (cero traversals nuevos — la semántica
>   de `Quantity` no cambia): cada pieza se indexa en todos los ámbitos ancestros (las piezas de
>   un .iam anidado siguen en `Parts` del primer nivel, que es quien genera sus planos de pieza)
>   y cada subensamblaje nuevo abre su propio ámbito.
> - **Reutilización**: `documentedStructurePaths` PRE-SEMBRADO con las estructuras de primer
>   nivel antes de recorrer — un mismo fichero .iam genera UNA sola documentación aunque aparezca
>   anidado en otra estructura anterior o repetido en varias.
> - `Program.cs` y `MainWindow.xaml.cs`: función local recursiva `GenerateNestedStructureDrawings`
>   tras las piezas de cada estructura — genera `{NN.MM}_{nombre}_Acotado.idw` + `_Despiece.idw`
>   bajo `Estructuras/NN_.../Subestructuras/NN.MM_.../` (prefijo jerárquico `NN.MM.PP...`). Las
>   piezas NO se regeneran, y los globos del despiece anidado coinciden con los planos de pieza
>   del padre (mismas instancias ya numeradas por `AssignReferenceNumbers(piecesToDraw)`).
>
> **Tests nuevos**: `UnionCoverageTests` (cobertura completa sin errores, 1 error por eje con
> huecos, cortos/dedup no penalizan, aritmética de MissingCount). `dotnet build` → 0 errores,
> `dotnet run --project src/Core.Tests` → OK.
>
> PENDIENTE: validar con ejecución real — (a) contra `14142-9077-301.iam` confirmar que los
> scores de estructura reflejan `cobertura-union` (E03 debería bajar de 100 si sigue sin cotas)
> y que el reintento recupera tramos `sin_arista`; (b) contra un .iam con anidamiento ≥3 niveles
> (el conjunto de prueba actual solo tiene primer nivel) confirmar carpetas `Subestructuras/`,
> numeración `NN.MM` y reutilización de .iam repetidos.
> compartir plano, globo y renglón de BOM aunque procedan de ficheros .ipt distintos. Petición del
> usuario: "que al analizar los .iam se detecten piezas iguales para reutilizar planos... y
> representarlas igual con los globos (varias instancias del mismo objeto con el mismo material y
> medidas deben contarse como un grupo, no como objetos distintos)".**
>
> **Diagnóstico**: la agrupación de piezas (`AssemblyReader.ReadOccurrenceRecursive`) solo
> deduplicaba por identidad de FICHERO (`Document.FullFileName`) — dos ocurrencias del MISMO .ipt
> ya colapsaban en una fila con `Quantity` acumulada, pero dos .ipt DISTINTOS que resultan ser la
> misma pieza física (p.ej. dos pletinas cortadas iguales guardadas con nombres distintos) siempre
> quedaban como dos renglones de BOM, dos globos con números distintos y dos planos generados por
> separado en Inventor. No existía ningún concepto de "firma de pieza" en el dominio.
>
> **`PartSignature`** (nuevo, [src/Core/Rules/PartSignature.cs](src/Core/Rules/PartSignature.cs)):
> huella de una pieza como objeto físico — mismo `ComponentType` + mismo material (normalizado:
> mayúsculas, espacios colapsados) + mismas medidas dentro de una tolerancia (0,5 mm por defecto).
> Las tres dimensiones del bounding box (`LengthMm`/`WidthMm`/`HeightMm`) se comparan ORDENADAS, no
> eje a eje: dependen de cómo esté rotada la ocurrencia en el ensamblaje, así que una pieza girada
> 90° tendría Length/Width intercambiados pero sigue siendo la misma pieza. `ThicknessMm` (espesor
> real de chapa, no del bounding box) se compara aparte. Record de C# → igualdad estructural
> gratis, usable directamente como clave de diccionario.
>
> **`PartGroupingEngine`** ([src/Core/Rules/PartGroupingEngine.cs](src/Core/Rules/PartGroupingEngine.cs))
> agrupa una lista de piezas —siempre dentro del mismo ámbito de BOM (una estructura o las piezas
> sueltas; nunca mezcla piezas de estructuras distintas, ver skill Assembly Hierarchy: "cada
> ensamblaje tiene su propia BOM")— por `PartSignature` en `PartGroup`
> ([src/Core/Model/PartGroup.cs](src/Core/Model/PartGroup.cs): representante + miembros + cantidad
> total sumada).
>
> **`PartNumberer.AssignReferenceNumbers` reescrito**: agrupa antes de numerar — todos los
> miembros de un grupo reciben el MISMO `ReferenceNumber`, sin cambiar la firma pública del método
> (mismo comportamiento 1..N de siempre cuando no hay duplicados cruzados, verificado por test).
> Así el mismo número aparece en los globos de TODAS las ocurrencias del grupo sin tocar
> `DrawingCreator.AddReferenceBalloons` (que ya coloca un globo por ocurrencia usando
> `ReferenceNumber`, sin cambios).
>
> **`AddPartsListTable` (DrawingCreator) colapsa filas por `ReferenceNumber`**: en vez de un
> renglón por pieza, agrupa `parts` por `ReferenceNumber` (ya asignado por `PartNumberer`) y suma
> `Quantity` — un único renglón de BOM por objeto físico, con la cantidad total. Evita duplicar la
> lógica de tolerancia en la capa Inventor: no vuelve a llamar a `PartGroupingEngine`, confía en la
> numeración ya hecha.
>
> **Reutilización real del plano — `IPartDrawingReuseTracker`/`PartDrawingReuseTracker`** (nuevo,
> `Core/Interfaces` + [src/Infrastructure/PartDrawingReuseTracker.cs](src/Infrastructure/PartDrawingReuseTracker.cs)):
> registro en memoria, vivo durante toda la ejecución (entre estructuras y también entre ficheros
> de un lote en `Desktop`), que copia los ficheros de salida (.idw/.pdf/.dwg) de la primera pieza
> generada con una firma dada a cualquier pieza posterior con la MISMA firma, en vez de volver a
> abrir Inventor — mismo principio que la reutilización de planos de subensamblajes repetidos
> (skill Assembly Hierarchy, "Reutilización"), extendido ahora a piezas por firma en vez de por
> fichero. Conectado en [src/App/Program.cs](src/App/Program.cs) y
> [src/Desktop/MainWindow.xaml.cs](src/Desktop/MainWindow.xaml.cs), en los dos bucles de
> generación de plano individual (piezas de estructura y piezas sueltas).
>
> **No se toca la numeración de estructuras** (overload de `PartNumberer` para `StructureInfo`):
> el alcance de esta tanda es piezas, no subensamblajes — cada estructura conserva su propio
> número, como pide "cada ensamblaje tiene su propia BOM".
>
> **Tests nuevos** (`Core.Tests`, convención existente sin framework — `Run()` que lanza
> `Exception` si falla): `PartSignatureTests` (independencia de orientación, borde de tolerancia,
> normalización de material, tipo/material/espesor distintos rompen la coincidencia),
> `PartGroupingEngineTests` (suma de cantidades, determinismo del representante, firmas distintas
> quedan separadas), `PartNumbererTests` (piezas idénticas comparten número; sin duplicados el
> comportamiento sigue siendo 1..N). `dotnet run --project src/Core.Tests` → OK.
>
> **Aparte — error de compilación preexistente corregido** (no relacionado con lo anterior,
> hallado al verificar que la solución completa compilaba tras estos cambios):
> `StructureDrawingBuilder.cs` tenía una variable `coverage` (tipo `UnionCoverage`, ver su
> comentario: señal honesta de cobertura de cotas de posición, antes solo reconstruible leyendo el
> log) usada en `AddPositionDimensions` y pasada a `AddTargetsToView` sin haberse declarado nunca
> — quedó a medio cablear en una sesión anterior. Completado: se instancia `coverage` al principio
> del método, se incrementa `coverage.NoView[axis]` en la rama donde ningún eje tiene vista
> candidata (el caso que ese contador documentaba y nunca incrementaba), y se añade un log de
> resumen de cobertura por eje al final (colocadas/esperadas + dedup/sin_ancla/corto/sin_vista).
> `dotnet build InventorDrawingAutomation.sln` → 0 errores.
>
> PENDIENTE: validar con una ejecución real contra un .iam con piezas físicamente idénticas
> guardadas en ficheros .ipt distintos (hoy no hay ningún caso de prueba real de esto en el
> proyecto) — confirmar que el plano se copia correctamente y que el globo/BOM muestran el grupo
> como se espera.

> **2026-07-08 (10ª tanda, cierre de sesión) — revisión de los .idw UNO POR UNO (fabricabilidad
> real, no solo score) y criterio de "tamaño total acotado" consciente de discos. Corridas de esta
> tanda (todas lanzadas y revisadas en sesión, exit 0, 3/3+5/5): `_121614` (9ª tanda), `_123321`
> (solo fix radios), `_123701` (+ guard contorno v1), `_124955` (banda v2), **`_125831` (final,
> criterio disco-aware)**.**
>
> **Hallazgo central (enumerando las cotas REALES de cada .idw con el miniproyecto `DimsLineDiag`
> reutilizado como enumerador)**: el score NO garantizaba fabricabilidad. P021/P022 puntuaban 96/98
> con **CERO cotas lineales** (solo ⌀1000/⌀1040 del cilindro rodado + agujeros + ángulos): sin
> largo/ancho del blank, imposibles de cortar. P012 igual (1 lineal '10', sin el largo 901). Causa:
> el criterio "cubre la envolvente" contaba cualquier lineal/⌀ GRANDE — y el ⌀ del cilindro rodado
> es mayor que el desarrollado sin ser su tamaño. Dos correcciones intermedias fallidas lo
> demostraron: (a) convertir círculos grandes añadidos a R no tocaba los ⌀ RECUPERADOS por Retrieve
> (fix inefectivo, documentado en `_123321`); (b) una banda 0,7–1,25×envolvente seguía dejando
> pasar ⌀1040 con envolvente 901 (P012 en `_124955`).
>
> **Criterio definitivo — `DrawingLayoutHelpers.IsOverallDimensioned(dims, extentMax, extentMin)`**
> (compartido generador↔QA, mismo patrón anti-divergencia de siempre): el tamaño total está
> acotado solo si hay una **LINEAL** del orden del largo (banda 0,7–1,25), o un **⌀** únicamente si
> la pieza es un **DISCO** (`extentMax/extentMin ≤ 1,3` — solo entonces el ⌀ ES su tamaño). Un ⌀ de
> curvatura/rodado nunca cuenta. Lo usan: el guard de `AddOverallContourDimensions` (decide si
> AÑADIR el contorno lineal) y `AnalyzeOverallDimensions` del QA (decide si AVISAR
> `acotacion-general`). También en esta tanda: círculos completos GRANDES añadidos por nosotros
> salen como RADIO con leader corto en vez de ⌀ de línea completa (`RadialCandidate.UseDiameter`,
> umbrales `LargeCurvatureViewFraction` 0,5 y `LargeCurvatureMinRadiusCm` 10), y el contorno NO se
> añade si el tamaño ya está acotado — antes P010 recibía spans diagonales de bbox (1059/448) que
> cruzaban todo por no deduplicarse con sus cotas reales.
>
> **Resultado de `_125831` (verificado por enumeración de cotas, no solo score)**:
> - **P021/P022 FABRICABLES**: de 0 lineales → `780 × 450,33` (largo×ancho del blank) + agujeros +
>   ángulos + nota espesor/material. Score 86/83 — lo que queda son cruces de esas lineales con el
>   ⌀1000/⌀1040 (LEGIBILIDAD, no fabricabilidad).
> - **P012 arreglada** (96): el guard disco-aware ya no se traga el ⌀1040 y añadió su contorno.
> - **P006 (disco)** correcta por ⌀395 (=su tamaño); P002/P005/P100… 100.
> - **P009 (92, 1 aviso `acotacion-general`) — caso abierto HONESTO**: 1040×570 no es disco → su
>   ⌀1040 ya no cuenta, y el contorno lineal no llegó a cubrir el largo (lineal mayor 75,5).
>   Investigar por qué `AddOverallContourDimensions` no lo cubrió (¿vértices extremos en la misma
>   curva? ¿AddLinear falló en contorno curvo?).
> - **P010 (62) — pendiente de LEGIBILIDAD, no de fabricación**: bien acotada (16 cotas, contorno
>   448/1059 incluido) pero saturada — 15 cruces en una vista densa de 1060 mm. El arreglo real es
>   vista de detalle ampliada para su zona densa o repartir en 2 vistas; el abanicado no aplica
>   (sus cotas son recuperadas, no añadidas).
>
> **Veredicto de la revisión pieza a pieza**: 22 de 24 planos fabricables y legibles (score 83–100,
> env≈cmax o disco, 0 errores); P009 con hueco de contorno real avisado; P010 fabricable pero
> apretada. PENDIENTE próxima sesión: contorno de P009, legibilidad de P010 (detalle/2 vistas), y
> los cruces lineal↔⌀rodado de P021/P022 si molestan en el papel.

> **2026-07-08 (9ª tanda) — piezas de chapa que NO se podían fabricar con las vistas generadas:
> diagnóstico y tres arreglos. El `acotacion-general` de la 8ª tanda destapó el problema (muchas
> piezas con "cota lineal mayor 0 mm" en `_115412`).**
>
> **Diagnóstico (log de `_115412`)**: sobre la vista de flat pattern (`SheetMetalFoldedModel=false`),
> **`Retrieve Dimensions` devuelve 0 cotas** — las Model Dimensions no se proyectan ahí. Así, las
> chapas quedaban SOLO con radios/diámetros (de `AddMissingRadialDimensions`) y sin ninguna cota
> lineal: sin contorno ni posiciones de agujeros → no fabricables. Además `AddOverallContourDimensions`
> fallaba en contornos curvos/girados (buscaba solo aristas H/V; el desarrollo de una rodada es un
> sector con aristas curvas). Y el QA daba falso positivo en discos (P006 ⌀395 = envolvente, pero
> solo miraba lineales).
>
> **Arreglo 1 — chapa PLANA usa la CARA plegada, no el flat pattern especial** (`ProbeFaceOrientation`
> + caso Flat de `BuildSheetMetalViews`): para una chapa plana la cara plegada y el desarrollo son la
> MISMA forma, pero sobre una vista plegada **Retrieve SÍ funciona** → recupera contorno, agujeros y
> sus POSICIONES. Se sondea la orientación de mayor área (la cara). Esto arregla el grueso de las
> piezas problemáticas (P009/P012/P021/P006/P017/P019/P020… todas Flat).
>
> **Arreglo 2 — `AddOverallContourDimensions` robusto**: ancla la cota de largo/ancho a los VÉRTICES
> extremos del contorno (mín/máx X e Y con su intent inicio/fin), no a aristas H/V — funciona con
> contornos rectos, curvos o girados. Dedup contra lineal O diámetro ya presente (un disco no
> necesita lineal redundante). Aplica al blank de las chapas plegadas/rodadas (donde Retrieve=0).
>
> **Arreglo 3 — QA cuenta diámetros** (`AnalyzeOverallDimensions`): la envolvente se cubre por una
> lineal (contorno) o un DIÁMETRO (un disco se acota por su ⌀); un RADIO no cuenta (el radio de
> curvado no dice el largo desarrollado). Quita el falso positivo de los discos.
>
> **Límite conocido**: en chapas PLEGADAS (Bent), el blank (flat pattern) recibe contorno + agujeros
> por valor, pero las POSICIONES de los agujeros sobre el desarrollo siguen sin venir (Retrieve=0 en
> flat pattern); la vista plegada Retrieve sí las trae en la forma plegada. PENDIENTE de validar que
> las planas salen completas y decidir si las plegadas necesitan también posiciones sobre el blank.

> **2026-07-08 (8ª tanda) — pasada de COHERENCIA del QA con todo lo construido, en tres frentes
> (petición del usuario): solapación de cotas/ángulos, vistas, y recolección de todas las cotas
> necesarias para fabricar.**
>
> **1. Solapación de ÁNGULOS coherente con el optimizador**: el optimizador reserva alrededor de
> cada cota angular el área del ARCO (infla su caja por `AngularDimensionExtraMarginCm +
> DimensionTextSafetyMarginCm`), pero el QA medía solapes con la caja de texto CRUDA — así el QA
> no veía crowding del arco que el optimizador sí evita. Corregido: `ReadTextBoxes` infla la caja
> angular con el MISMO margen, de modo que lo que el optimizador organiza y lo que el QA puntúa
> usan el mismo criterio. Los cruces de línea/arco ya eran coherentes (misma `DimensionShape`
> compartida generador↔optimizador↔QA).
>
> **2. Completitud para FABRICAR — cota general de contorno** (`AnalyzeOverallDimensions`, nueva,
> categoría `acotacion-general`, −4, solo en planos de pieza): además de agujeros/radios
> (cobertura), comprueba que la ENVOLVENTE de la pieza esté acotada — compara la cota lineal mayor
> contra la extensión de la pieza en la vista (`view.Width/Height ÷ escala`); si ninguna cubre
> ~la envolvente (fracción 0,7), avisa "posible falta de cota general de contorno". Warning, no
> Error (una pieza acotada por cadena puede quedarse algo por debajo). Coherente con el generador:
> las chapas ya reciben su contorno vía `AddOverallContourDimensions`, así que no se autoavisan.
>
> **3. Vistas y estadísticas coherentes**: el QA recibe las vistas acotables y los obstáculos de
> vista de la MISMA fuente que el optimizador (`ReadViewObstacles`), así que "invade-vista" y el
> coste de invasión miden lo mismo. Nuevas estadísticas en el informe: `cotas_angulares`,
> `envolvente_mm`, `cota_mayor_mm` — para poder juzgar de un vistazo si la pieza está acotada por
> completo. La estadística `vistas` refleja el nº real de vistas del plano (1/2/3 en chapa).
>
> **Estado del QA (resumen coherente)**: categorías y pesos — `fuera-de-hoja` −10 /
> `consistencia-geometrica` −8 / `cobertura` −6 / `solape` (texto-texto) −5 / `invade-vista` −4 /
> `acotacion-general` −4 / `redundancia` −3 / `duplicados` −3 / `cruce-linea` −2. Todo se mide
> sobre la geometría REAL dibujada (líneas de cota reales, arcos angulares, curvas de vista), con
> el mismo borde útil y los mismos obstáculos que el optimizador. El QA nunca modifica el plano.

> **2026-07-08 (7ª tanda) — clasificación de chapa en 1/2/3 vistas según norma del usuario, cotas
> de contorno del desarrollo y nota espesor/material. Sustituye al sondeo de degeneración de la 6ª
> tanda (que era un proxy) por la señal correcta: pliegues/features.**
>
> **Norma del usuario** (aplicada tal cual): chapa PLANA sin pliegues → **1 vista** (desarrollo)
> que debe acotar la pieza por completo (contorno, taladros, ranuras, radios, chaflanes,
> posiciones) + nota espesor/material; con PLIEGUES → **2 vistas** (desarrollo para fabricar +
> plegada para montaje); con EMBUTICIONES/nervios → **3 vistas** (desarrollo + plegada + detalle).
>
> **API verificada**: `smd.Bends.Count` (nº de pliegues), `smd.Features.EmbossFeatures.Count` /
> `.RibFeatures.Count` (embutición/nervio), `smd.Thickness.Value` (espesor, cm), `smd.Material.Name`.
> **`ClassifySheetMetal`**: emboss/rib → Complex(3); bends>0 → Bent(2); si no → Flat(1).
> **`BuildSheetMetalViews`** monta 1/2/3 vistas según el tipo (el desarrollo siempre principal y
> acotado; en Complex también se acota la frontal plegada). El sondeo de degeneración de la 6ª
> tanda (`CountDegenerateOrthoViews`) se ELIMINÓ — la clasificación por pliegues es directa y no
> gasta vistas de prueba.
>
> **Cotas que la 1 vista no debe perder** (`AddOverallContourDimensions`): Retrieve casi nunca trae
> el CONTORNO (largo×ancho del blank), así que se añade explícitamente anclado a las aristas
> extremas del desarrollo (con dedup por valor contra lo ya recuperado). Taladros/radios los cubre
> `AddMissingRadialDimensions`; ranuras/chaflanes salen de Retrieve. **`AddSheetMetalNote`** añade
> "Espesor: X mm / Material: Y" junto al cajetín.
>
> **Cotas de estructura acorde a los ejes del CONJUNTO** (`StructureDrawingBuilder`, elección del
> usuario): ya se acotaba con `kHorizontal/kVertical` (nunca diagonales) a lo largo de los ejes del
> ensamblaje sondeados con `ModelToSheetSpace`. Afinado: un eje solo se acota en una vista donde se
> proyecta LIMPIAMENTE alineado con un eje de hoja (coseno ≥ 0,97, ~14°) — así la cota ortogonal
> mide la distancia REAL del eje y no una componente sesgada; si en una vista proyecta en diagonal,
> se acota en otra donde salga limpio (`AxisAlignmentMinCosine`).
>
> PENDIENTE: (a) validar que las chapas planas salen con 1 vista bien acotada (contorno + taladros)
> y las plegadas con 2; (b) confirmar que ninguna pierde cotas por ir a 1 vista.

> **2026-07-08 (6ª tanda) — plano por DESARROLLO (flat pattern) para piezas de CHAPA. Motivación
> del usuario: capturas de P011/P021 (chapas grandes finas/curvadas) que salían fatal a pesar de
> scores decentes — 3 de las 5 vistas ortogonales eran líneas de canto inútiles y la hoja quedaba
> medio vacía. El usuario eligió la opción "desarrollo de chapa (flat pattern)".**
>
> **Diagnóstico previo** (por qué el score no lo reflejaba): el QA mide legibilidad de COTAS
> (solapes, fuera-de-hoja, cobertura, cruces), no UTILIDAD del plano — no sabe que una vista es una
> línea degenerada, ni que la hoja está vacía. Por eso una chapa fina con 3 vistas de canto puntúa
> 86. (Las comprobaciones de "vista degenerada / fuera de hoja / leader largo" quedan como opción
> no elegida esta vez.)
>
> **API verificada por reflexión** (interop 2027): detección por
> `PartDocument.ComponentDefinition is SheetMetalComponentDefinition`; `smd.HasFlatPattern` /
> `smd.Unfold()` (crea el desarrollo si falta); `smd.FlatPattern.Length`/`.Width` (tamaño del blank,
> cm); la vista de desarrollo se crea con `DrawingViews.AddBaseView(..., ModelViewName="",
> ArbitraryCamera=Type.Missing, AdditionalOptions)` donde `AdditionalOptions` es un `NameValueMap`
> con `SheetMetalFoldedModel=false` — el único modo que da la vista PLANA en vez de la plegada.
>
> **Cambios**:
> - **`DrawingLayoutHelpers`**: el bucle `BuildViewsAndArrangeDimensionsWithSheetEscalation` ya no
>   construye las vistas él mismo — recibe un `BuildViewsDelegate buildViews(sheet, orthoScale,
>   isoScale) → (vistas acotables, todas las vistas)`. Así el MISMO bucle de escalada/optimización/QA
>   sirve para el layout ortogonal estándar y para el de chapa. `BuildStandardGridViews` es el
>   delegado de siempre (5 vistas); lo usan estructura y piezas no-chapa.
 - **`PartDrawingBuilder`**: `TryPrepareSheetMetal` detecta chapa, asegura el desarrollo y devuelve
>   un `InventorComponentInfo` con el tamaño del BLANK (que pasa a mandar la escala, en vez del
>   envolvente plegado — que para una chapa rodada es el diámetro rodado). `BuildFlatPatternViews`
>   crea el DESARROLLO (~70 % del ancho, acotado) + una ISOMÉTRICA plegada (esquina, solo visual).
>   El resto del flujo (Retrieve/normalize/dedup/validate/AddMissingRadial/optimizar/QA) es el mismo
>   sobre la vista de desarrollo. Si no es chapa o no hay desarrollo, cae al plano ortogonal
>   estándar sin romper nada.
> - **SELECCIÓN afinada (corrección tras 1ª prueba)**: el layout de desarrollo NO se usa en TODA
>   chapa — solo cuando la pieza es de chapa Y sus vistas ortogonales DEGENERAN. La primera versión
>   lo aplicaba a toda chapa y, en un proyecto donde casi todo es chapa, redujo a una vista piezas
>   que necesitaban varias (feedback del usuario: "has reducido todas las figuras a una vista y no
>   todas deberían"). La degeneración se MIDE (`CountDegenerateOrthoViews`): se construyen 3 vistas
>   base de sondeo (Frontal/Lateral/Superior, escala arbitraria — la relación de aspecto es
>   invariante de escala) y se cuenta cuántas proyectan como línea (aspecto < 0,12); ≥2 → chapa
>   plana/laminar → desarrollo; si no → multivista estándar. Es la única señal fiable: el bbox de
>   una chapa rodada es 3D pero su silueta de canto sigue siendo una línea, así que un criterio por
>   bbox fallaría en los rodados. Coste: +3 vistas construidas/borradas por pieza de chapa (acotado
>   a ese subconjunto). Una chapa "con forma" (plegados en varias direcciones) conserva sus vistas.
> - El modelo se cierra con `Close(true)` (sin guardar): el `Unfold()` transitorio no modifica el
>   `.ipt` del usuario; Inventor regenera el desarrollo al reabrir el `.idw` (los flat patterns son
>   deterministas).
>
> PENDIENTE de validar: (a) que P011/P021 y demás chapas salen ahora como desarrollo + isométrica
> legibles; (b) que Retrieve trae cotas útiles sobre el desarrollo (si no, añadir cotas de blank
> overall + posiciones de agujeros y anotaciones de plegado es el siguiente paso); (c) afinar la
> escala del desarrollo (hoy se estima con la celda de rejilla, no con la celda ancha real — sale
> algo conservadora pero `AdjustScalesToFit` evita desbordes). Las piezas curvas que NO estén
> modeladas como chapa (revolve/loft) seguirán con el plano ortogonal (no tienen flat pattern).

> **2026-07-08 (5ª tanda) — globos del conjunto/despiece FUERA de las vistas y en las 4 vistas +
> corrección de una regresión de cobertura del abanicado. Peticiones del usuario: "que los globos
> de los .iam no solapen con las vistas para que se vean claramente y que señalen los componentes
> en las 4 vistas" y revisar los informes de la última ejecución (`_095759`).**
>
> **Revisión de `_095759`**: el abanicado (4ª tanda) funcionó — **P004 81→91** (solo queda el par
> R500/R497,4, casi idénticos). PERO destapó una **regresión mía**: P100 94→82, P021 98→86,
> P022 →90 con errores de COBERTURA nuevos (R150/R152/R158 de P100, R4,5 de P021/P022). Causa: al
> refactorizar `AddMissingRadialDimensions` empecé a DESCARTAR (`continue`) los candidatos cuyo
> `CenterPoint`/`MidPoint`/`StartPoint` venían null — típico de **círculos completos** (agujeros:
> StartPoint null) y de algunas proyecciones. El código viejo caía a `center` como ancla y creaba
> la cota igual; el mío la perdía → reaparecía como "radio sin cota". **Corregido**: `RadialCandidate`
> guarda `Center`/`OnCurve` como nullable y NUNCA se descarta un candidato; los que tienen geometría
> completa se agrupan y abanican (paso 2a), los que no se crean con una colocación de reserva
> (paso 2b, `ComputeFallbackRadialTextPoint`) que el optimizador recoloca. Lo imprescindible es que
> la cota EXISTA (cobertura).
>
> **Globos fuera de las vistas** (`DrawingCreator` + `DrawingLayoutHelpers.ComputeBalloonPointOutsideView`):
> antes el globo se colocaba con `FindNonCollidingTextPoint`, que evitaba otros globos pero NO el
> rectángulo de la vista → podían caer encima de la geometría. Ahora la burbuja sale por el borde
> de la vista más cercano al ancla + 2,5 cm y se desplaza a lo largo de ese borde hasta un hueco
> libre dentro de hoja; el leader (creado sobre la geometría) queda apuntando desde el componente
> hacia el número en el margen, nunca sobre la vista. Aplica al globo nativo y a la nota de
> fallback.
>
> **Globos en las 4 vistas** (`AddReferenceBalloons`): antes se ponía el globo en la PRIMERA vista
> donde el componente era visible (`break`); ahora se marca en TODAS las vistas donde aparece
> (sin `break`), con una lista de globos colocados POR vista para descolisionar cada margen por
> separado. El ancla del globo cae a `StartPoint → MidPoint → CenterPoint` (robusto ante círculos).
> Coste: `FindOwnedCurve` (escaneo de curvas) se llama hasta 4× por componente — asumible por el
> nº reducido de estructuras/componentes.
>
> PENDIENTE de validar: (a) que P100/P021/P022 recuperan cobertura 100% con el fix; (b) que en los
> `_Conjunto.idw`/`_Despiece.idw` los globos se leen claros en el margen de cada una de las 4
> vistas sin pisar geometría.

> **2026-07-08 (4ª tanda) — abanicado de radios concéntricos + plano de despiece por
> subestructura. Peticiones del usuario: "realiza el abanicado/detalle de radios concéntricos" y
> "que los .iam formados por .ipt también tengan un plano como el de los globos con la tabla
> marcando todos los componentes de la subestructura."**
>
> **Cambio 1 — abanicado de radios concéntricos** (`PartDrawingBuilder.AddMissingRadialDimensions`,
> reescrito): antes cada radio añadido salía por el rayo de su propio punto medio; para arcos
> CONCÉNTRICOS (mismo centro) esos rayos son casi iguales y los textos se agolpaban (P004
> R125/R500/R497 de la virola). Ahora se recolectan primero todos los candidatos
> (`RadialCandidate`: curva + centro + punto sobre ella, en hoja), se agrupan por vista + centro
> (`GroupConcentric`, tolerancia 0,5 cm) y cada grupo de ≥2 recibe un ABANICO de direcciones de
> salida (`FanDirections`): repartidas simétricamente respecto a la dirección media, separación
> ~34° y apertura ≤140°. Cada texto sale por un rayo distinto → dejan de amontonarse; los leaders
> siguen apuntando hacia fuera del centro. Un radio solo conserva su rayo natural. Se eliminó
> `ComputeRadialTextPoint` (su lógica quedó inline). **Límite**: los radios diminutos adyacentes de
> P010 (R10/R2 en una cara pequeña) son RECUPERADOS del modelo, no añadidos — el abanicado no los
> toca; su caso real es una vista de detalle ampliada (pendiente §7).
>
> **Cambio 2 — plano de despiece por subestructura** (`DrawingCreator`): `CreateAssemblyOverviewDrawing`
> se refactorizó en un `CreateBalloonedAssemblyDrawing(job, tableTitle, showLegend)` compartido;
> el nuevo `CreateStructureOverviewDrawing` lo reutiliza para generar, por cada estructura, un
> `{estructura}_Despiece.idw` (A0) con vistas isométricas, globos a cada componente y tabla
> "LISTADO DE COMPONENTES" — el equivalente del plano de conjunto un nivel más abajo. El número de
> globo coincide con el del plano individual de cada pieza (misma numeración local
> `AssignReferenceNumbers(piecesToDraw)`). Conectado en `Program.cs` y `MainWindow.xaml.cs` dentro
> del bucle de estructuras (solo si la estructura tiene piezas). La leyenda de jerarquía se omite
> en el despiece (la tabla ya lista los componentes); el conjunto raíz la conserva. Nuevo método en
> `IDrawingCreator`.
>
> **Estructura de salida actualizada**: cada `Estructuras/NN_.../` tiene ahora `NN_..._Acotado.idw`
> (posiciones) **y** `NN_..._Despiece.idw` (globos + componentes), además de `Piezas/`.
> PENDIENTE de validar: legibilidad del abanicado en P004 y de los planos de despiece.

> **2026-07-08 (3ª tanda) — visibilidad de los globos de subestructura y de la tabla en el plano
> de CONJUNTO (A0). Motivación del usuario: "mejora la visibilidad de los globos que señalan las
> diferentes subestructuras y la tabla con estas."**
>
> **Contexto**: el plano de conjunto es A0 FIJO y sus anotaciones usaban el tamaño de plantilla
> (~2,5 mm) → globos y (cuando estaba activa) tabla diminutos e ilegibles a esa escala. La tabla
> de subconjuntos estaba además DESACTIVADA desde 2026-07-02.
>
> **Cambios en `DrawingCreator.CreateAssemblyOverviewDrawing`**:
> 1. **`ApplyOverviewAnnotationStyles`** (nuevo): sobre los estilos ACTIVOS del documento, antes de
>    crear tabla/globos, fija globo 14 mm + círculo Ø26 mm (`BalloonStyle.TextStyle.FontSize`,
>    `ScaleToTextHeight`, `BalloonDiameter`) y nota general 10 mm (`GeneralNoteStyle`, para la
>    leyenda y los globos de fallback sin arista). Verificado por reflexión contra el interop real.
> 2. **Tabla de subconjuntos reactivada** (`AddPartsListTable`, antes comentada): lista las
>    estructuras (`parts = structures.Select(s => s.Info)`), título "LISTADO DE SUBCONJUNTOS",
>    texto título 11 / cabecera 9 / datos 8 mm (`TitleTextStyle`/`ColumnHeaderTextStyle`/
>    `DataTextStyle`) y anchos de columna ×1,9 para que el texto grande no desborde. Envuelta en
>    try/catch: si falla (p.ej. plantilla sin cajetín) se sigue sin tabla, no tumba el plano.
> 3. **Separación de globos**: `FindNonCollidingTextPoint` gana un parámetro `minSpacingCm`
>    (compatible hacia atrás, por defecto el de siempre); los globos del conjunto usan 3 cm (antes
>    1,3 cm, insuficiente para círculos de 26 mm) y más alcance de recolocación (12 cm).
>
> **Verificación de Desktop**: confirmado que `Desktop` (WPF) y `App` (consola) comparten TODA la
> tubería — `DrawingCreator.CreatePartDrawing`/`CreateStructureDimensionedDrawing` delegan en
> `PartDrawingBuilder`/`StructureDrawingBuilder`, y el conjunto en `CreateAssemblyOverviewDrawing`.
> Los cambios de las 3 tandas del 08/07 (QA, texto, reparto, globos/tabla) aplican a AMBOS al
> recompilar; no hay código específico de Desktop que tocar.
>
> **Comparativa de scores por versión** (misma pieza): `_140927` (QA viejo) → `_090042` (QA nuevo
> + texto grande) → `_091359` (+ reparto + alcance): P008 82→71→**89**, P100 80→75→**94**, P009
> —→82→**96**, P013 90→90→**100**, P004 80→73→**81**. El reparto por carga + alcance recuperaron
> la regresión del texto grande en casi todo; solo **P010 62** sigue bajo (radios concéntricos
> diminutos en una sola vista → pendiente de abanicado radial / vista de detalle). PENDIENTE de
> validar esta 3ª tanda: legibilidad de globos y tabla en el `_Conjunto.idw` sobre A0.

> **2026-07-08 (2ª tanda) — reparto de cotas por CARGA entre vistas + alcance del optimizador
> escalado con el texto, tras subir el tamaño de número. Motivación del usuario: "ahora el número
> se ve perfectamente pero las cotas, radios y ángulos aparecen más solapados; mira si sería
> interesante repartir mejor las cotas entre las vistas." Diagnóstico sobre `_090042` (texto ya
> grande): scores bajaron por el apretado (P010 96→63, P008 88→71).**
>
> **Diagnóstico con el log** (`logs/app.log`): P010 recuperó Frontal 9 / Lateral 6 / Trasera 9 /
> **Superior 19** — muy desbalanceado. El dedup entre vistas conservaba SIEMPRE la copia de la
> vista de mayor prioridad (`Frontal>Lateral>Superior>Trasera`), así que amontonaba en Superior
> aunque Trasera tuviera hueco. Además, tras subir el texto, P010 escaló A3→A2→A1→**A0** (texto
> 3,5→10 mm) y aún dejó 2 conflictos: en A0 el paso fijo del optimizador (`0,8 cm × 12 = 9,6 cm`)
> es diminuto frente a la hoja y separa mal las cotas grandes.
>
> **Cambio 1 — reparto por carga en `DeduplicateAcrossViews`** (petición directa del usuario):
> cuando una cota es válida en varias vistas (su grupo de dedup abarca varias), se conserva la
> copia de la vista con MENOS cotas hasta ahora (desempate por prioridad), no la de mayor
> prioridad. Aplica a las DOS vías (por arista y por valor — esta última es la que de verdad
> agrupa lo recuperado). **No mueve cotas entre vistas** (una `GeneralDimension` está anclada a su
> vista): solo decide qué copia YA EXISTENTE conservar, sin recreación COM ni riesgo añadido. Las
> estructuras ya repartían por round-robin (`Distribute`), no necesitaban cambio.
>
> **Cambio 2 — alcance del optimizador escalado con el texto**: `StepCm` del
> `DimensionLayoutOptimizer` pasa de fijo (0,8 cm) a `0,8 × max(1, alturaTexto/0,35)` — A3 0,8 /
> A2 1,14 / A1 1,6 / A0 2,29 cm (alcance 9,6→27 cm). Así las hojas grandes con texto grande tienen
> margen para separar cotas amontonadas, en vez de moverlas a pasos minúsculos.
>
> **Límite conocido que estos cambios NO resuelven** (honesto): los clústeres de **radios
> concéntricos/adyacentes en una ÚNICA vista** (P004 R125/R500/R497 de la virola; P010 R10/R2 en
> una cara circular diminuta) no se reparten entre vistas porque solo son visibles en una — sus
> leaders salen por rayos casi iguales y se agolpan. El arreglo correcto es **abanicar los rayos
> radiales de un clúster** (pendiente, ya anotado el 07/07) y, para features muy pequeños, **vistas
> de detalle ampliadas** (pendiente de §7). PENDIENTE de validar la próxima corrida: que el reparto
> por carga descongestiona las piezas tipo caja (P009/P100) y que el alcance mayor recupera parte
> del score perdido por el texto grande.

> **2026-07-08 — precisión del QA reescrita sobre la geometría REAL de cada cota + escalado del
> tamaño de texto con la hoja. Motivación del usuario: "los quality reports no son tan precisos
> como deberían" y "al redimensionar la hoja no se ve suficiente el número de las cotas/ángulos".
> Corrida de validación parcial del usuario: `_084916` (con la reescritura del QA/optimizador,
> ANTES del ajuste de texto y de revertir la dirección lineal).**
>
> **Hallazgo de API clave** (miniproyecto `DimsLineDiag`, patrón §4, contra los `.idw` de
> `_140927`): la línea que una cota DIBUJA se lee directa de la API, no hay que aproximarla.
> `LinearGeneralDimension.DimensionLine` es en runtime el `LineSegment2d` de la **línea de cota
> real** (desplazada a la altura del texto, NO la cuerda entre anclajes) y `ExtensionLineOne/Two`
> son las auxiliares reales (`LineSegment2d`); `AngularGeneralDimension.DimensionLine` es el
> `Arc2d` real (Center=vértice, con `StartAngle`/`SweepAngle`); en radios `DimensionLine` es el
> propio leader (los radios NO declaran `ExtensionLine*` → `DISP_E_UNKNOWNNAME`); en diámetros es
> el tramo sobre el círculo. Esto invalida la aproximación anterior del QA y del optimizador (la
> cuerda anclaje→anclaje, que cae DENTRO de la pieza): generaba **cruces fantasma** irresolubles
> (P002 '500×500'/'500×1100' que quizá ni se veían) y era ciega a los cruces reales a la altura
> del texto.
>
> **Modelo geométrico nuevo en `Core` (aritmética pura, testeable sin Inventor)**:
> `Core/Layout/SheetGeometry.cs` (cruce de segmentos, segmento×caja por Liang-Barsky,
> discretización de arco) y `Core/Layout/DimensionShapes.cs` — `DimensionShape` parametrizada por
> el desplazamiento del texto: `LinearShape` (línea de cota + 2 auxiliares; al mover el texto
> perpendicular la línea le sigue, como Inventor), `LeaderShape` (radio/diámetro), `AngularShape`
> (arco que crece con el radio texto↔vértice) y `ViewObstacles` (bbox + curvas reales de la
> vista). Con desplazamiento (0,0) reproducen la geometría dibujada que analiza el QA; con otros,
> aproximan cómo Inventor la redibujaría — que es lo que evalúa el optimizador en memoria.
>
> **`DimensionLayoutOptimizer` reescrito** (`Core/Layout`): `Item` lleva ahora una
> `DimensionShape` (no un `LayoutSegment`+bool). Las candidatas precalculan sus segmentos y su
> coste unario. **`ViewOverlapCost` pasa a medirse contra las CURVAS reales de la vista, no su
> rectángulo** (`ViewObstacles.Invades`): un texto en el espacio vacío interior de una vista
> (esquina libre, interior de un círculo grande) ya no paga coste ni se mueve — es delineación
> válida. Fallback al bbox entero si las curvas no se pudieron leer. Los cruces se calculan entre
> las formas dibujadas reales.
>
> **`DrawingQualityAnalyzer` reescrito** — las 7 correcciones pedidas:
> 1. **Cruces** contra la línea de cota REAL (misma `DimensionShape` que el optimizador, vía
>    `DrawingLayoutHelpers.TryGetDimensionShape` — única fuente compartida, principio
>    anti-divergencia de `TryGetCurveRadiusCm`). Categoría propia `cruce-linea` (−2).
> 2. **`invade-vista`** (−4) contra curvas reales, no el rectángulo — separada de `solape` (−5,
>    texto-texto, medida exacta). El score deja de mezclar medidas de fiabilidad distinta bajo
>    una sola categoría.
> 3. **Vista isométrica incluida** en el optimizador Y el QA (antes solo las ortogonales: un
>    texto empujado sobre la isométrica no generaba coste ni aviso — punto ciego).
> 4. **Borde útil unificado**: el QA usa ahora `border − OuterMarginCm`, el mismo que el
>    optimizador (antes el border crudo: una cota a 0,6 cm del borde era conflicto para escalar
>    de hoja pero puntuaba 100).
> 5. **Duplicados por valor entre vistas**: red de seguridad que espeja la 2ª vía real del dedup
>    (`TryGetDimensionValueKey`, compartida) — la que de verdad falló en P011; antes solo miraba
>    por arista (null en Retrieve), ciega al caso que motivó el dedup.
> 6. **Redundancia con geometría de cadena**: además de que los valores sumen, exige misma vista,
>    mismo eje y que los dos sumandos COMPARTAN anclaje en papel y el total abarque la unión — la
>    coincidencia numérica sola ya no basta. Desactivada en estructuras (`QualityChecks`): su
>    generador añade a propósito la envolvente total tras la cadena (`BuildChainTargets`) —
>    penalizar en QA lo que el generador produce por diseño era una contradicción (E02 97→100).
> 7. **`QualityChecks`** (record en `Core/Quality`) sustituye al `bool checkCoverage`: pieza =
>    todas; estructura = sin cobertura, sin redundancia, sin duplicados-por-valor. Menores:
>    `SafeText` cae al valor de modelo formateado (no `'(cota)'` anónimo); cobertura/dedup usan el
>    valor EFECTIVO (`OverrideModelValue` si `ValidateAgainstGeometry` corrigió).
>
> **Tamaño de texto por hoja** (`ApplyDimensionTextHeightForSheet`): la plantilla fija ~2,5 mm,
> pensado para A3; en A0 el número queda minúsculo. Ahora la altura del texto de cota (y el
> tamaño de flecha) se fija según el tamaño ACTUAL de la hoja — A3 3,5 mm / A2 5 mm / A1 7 mm /
> A0 10 mm — sobre los estilos de cota activos (Linear/Angular/Diameter/Radial vía
> `ActiveObjectDefaults`), ANTES de crear las cotas, de modo que al escalar la hoja el número
> crece con ella y su `Text.RangeBox` ya lo refleja cuando el optimizador lee las cajas. Aplica
> tanto a piezas como a estructuras (los ángulos crecen igual — `AngularDimensionStyle`).
>
> **Resultados de `_084916`** (QA reescrito, antes del ajuste de texto): scores agregados
> claramente mejores — P002 75→94, P010 80→96, E02 97→100, P008 82→88; categorías nuevas
> visibles (`invade-vista`/`cruce-linea` separadas). **Regresión detectada y corregida** (aún
> sin re-validar): aparecieron `fuera-de-hoja` nuevos (P011 `R30`, P013 `35,00` a −12 cm del
> borde) por haber dado a las lineales una dirección preferente = perpendicular a su línea real,
> que restringía su rescate a esa única recta y atrapaba las alineadas (diagonales) cerca del
> borde. **Revertido**: las lineales vuelven a explorar los ejes X/Y de hoja (comportamiento
> robusto de `_140927`); la forma real se sigue pasando, pero solo alimenta la detección de
> cruces, no la generación de candidatas. Solo las angulares conservan dirección radial.
> **PENDIENTE**: relanzar `App --generate` contra `14142-9077-301.iam` y confirmar (a) que los
> `fuera-de-hoja` de P011/P013 desaparecen con la reversión, (b) que el texto se ve legible en
> las hojas grandes y (c) que el tamaño mayor no reabre solapes que el optimizador no pueda
> resolver (con cajas de texto mayores puede hacer falta escalar hoja antes).

> **2026-07-07 (tarde, 2ª tanda) — mejoras de layout y sesión aplicadas tras el diagnóstico de
> la tanda anterior. VALIDADO con run4 `_140927` (exit 0, 3/3 estructuras, 21/21 piezas, 0
> jobs perdidos, 0 fuera-de-hoja).**
>
> **1. Health check pre-job** en [src/Inventor/InventorJobRunner.cs](src/Inventor/InventorJobRunner.cs):
> `RunResilient` comprueba `IsInventorAlive()` ANTES de ejecutar cada job y relanza
> preventivamente si la sesión amaneció muerta — sin consumir presupuesto del job (una sesión
> muerta heredada no es culpa del job entrante). Motivo: en runs `_134047`/`_135059` Inventor
> murió tras completar jobs pesados y el siguiente quemaba un intento entero solo para
> descubrir el cadáver (cadena P004→P005→P006).
>
> **2. Pares angulares casi colineales: VERIFICADO RESUELTO** — cierra el pendiente de la
> entrada de las angulares (margen 0,75). En run3 `_135059` hay CERO warnings de solape con
> `°` en los 24 quality reports (antes: P010 45↔22,5; P021 36↔144 y 36↔60; P022 36↔60).
> Verificación por quality reports; el AngDiag geométrico sobre los .idw queda como opcional.
>
> **3. Coste de cruces de línea en el optimizador**
> ([src/Core/Layout/DimensionLayoutOptimizer.cs](src/Core/Layout/DimensionLayoutOptimizer.cs)):
> nuevo `LayoutSegment` por item (`Item.Line` + `Item.LineFollowsText`) y
> `LineCrossingCost=800` (< `DimensionOverlapCost`: un cruce es warning de legibilidad, nunca
> debe ganar a deshacer un solape de textos). **Hallazgo clave del análisis**: el QA aproxima
> la línea de lineales/angulares con el segmento ANCLAJE→ANCLAJE (`Intent*.PointOnSheet`),
> que NO se mueve con el texto — solo el leader de radios/diámetros (anclaje→`Text.Origin`)
> sigue al texto. Por eso: (a) el coste solo participa en parejas con ≥1 leader móvil (un
> cruce lineal×lineal es geometría de anclajes, irresoluble moviendo textos — P002 '500×500'
> y '500×1100', P008 '78,40×36,00' quedan como warnings estructurales); (b) los cruces NO
> cuentan en `UnresolvedConflicts` (no disparan escalada de hoja). La extracción del segmento
> (`TryGetLayoutLine` en [src/Inventor/DrawingLayoutHelpers.cs](src/Inventor/DrawingLayoutHelpers.cs))
> es espejo deliberado de `DrawingQualityAnalyzer.TryGetDimensionLineSegment` — mismo
> principio anti-divergencia que `TryGetCurveRadiusCm`. Test nuevo `RunLineCrossingCase` en
> [src/Core.Tests/DimensionLayoutOptimizerTests.cs](src/Core.Tests/DimensionLayoutOptimizerTests.cs):
> el leader baja >6 cm para descruzarse y la cota fija no se mueve.
>
> **4. Punto de texto radial: salida de la vista por el rayo radial**
> (`ComputeRadialTextPoint` + `RadialExitDistance` en PartDrawingBuilder): nacer a 1,5 cm de
> la curva dejaba el texto DENTRO de la vista en arcos interiores grandes (R506 de P008,
> R10/R2 de P010) y el optimizador no podía rescatarlo — su alcance máximo es
> `StepCm×MaxStaggerAttempts` = 0,8×12 = 9,6 cm, insuficiente para escapar de una vista
> grande, así que todas las candidatas pagaban la misma invasión y el texto se quedaba donde
> nació. Ahora el punto inicial sale del rectángulo de la vista por el rayo radial (método de
> losas, +1,5 cm de holgura), manteniendo la convención de delineación (leader apuntando al
> centro). Salvaguarda: si el rayo cruzaría el borde útil de la hoja antes de salir de la
> vista (a <2 cm), se conserva el punto cercano — invadir vista es warning, fuera de hoja es
> error.
>
> **Validación (run4 `_140927` vs run3 `_135059`)**: P008 72→82 (el R506 ya NO invade la
> vista — la salida por rayo radial funcionó en el arco grande — y desapareció el cruce
> 165×R25), P002 70→75, P021 95→100, **P011 estable en 90** (el dedup por valor no interactúa
> mal con el coste de cruces), 0 `fuera-de-hoja` (la salvaguarda de hoja no produjo errores
> nuevos). Global: invade-vista 10→7, cruces 16→15. Contras menores: P100 y P004 85→80
> (descruzar un leader puede crear un roce texto-texto nuevo: solapes texto-texto 4→6
> global — neto claramente positivo, +10 puntos agregados). **P010 sin cambios (80)**: sus
> R10/R2 son arcos casi concéntricos — ambos rayos radiales salen casi por el mismo sitio y
> los textos se reencuentran fuera (o la salvaguarda mantiene el punto cercano en su hoja
> pequeña); resolverlo pediría abanicar los rayos de radiales concéntricas (pendiente si
> molesta). Los cruces lineal×lineal restantes (78,40×36,00 en P008, 500×500 y 500×1100 en
> P002) son estructurales de anclajes, como se predijo. **Salud de sesión**: 3 muertes de
> Inventor a mitad de job (recuperadas por el mecanismo de siempre), 0 últimos-recursos (el
> `E_INVALIDARG` de E01 de runs 3-4 no reapareció), y 0 disparos del health check pre-job —
> las muertes ocurren DURANTE el primer acceso pesado del job (Documents.Open), no en un
> estado detectable entre jobs: el check queda como red de seguridad barata pero este modo de
> fallo lo esquiva.

> **2026-07-07 (tarde) — diagnóstico de la ejecución completa de `14142-9077-301` y tres
> correcciones: cotas rotas que perdían la pieza entera (E_FAIL determinista), divergencia
> generador↔QA en radios sin geometría 3D resoluble, y sesión muerta heredada por el job
> siguiente.** Ejecución de referencia: `output/20260707_131558` (exit 0, 3/3 estructuras,
> 19/21 piezas — P002 y P004 PERDIDAS, 8 planos 100/100, peores: P008 53 y P010 60).
>
> **Hallazgo 1 — cota rota = pieza perdida (P002/P004, reproducible al 100%)**: una cota
> recuperada cuyo objeto COM lanza `E_FAIL (0x80004005)` al leer `.Text.Text` sobrevivía a
> `RemoveReferenceDimensions` (su lectura estaba blindada y la conservaba con texto null,
> "mejor una de más") y reventaba DOS líneas después en la clasificación, donde el texto se
> re-leía SIN blindar; además el emparejado metadato→cota tras `ApplyProfile` era por TEXTO
> (`First(e => e.Dim.Text.Text == d.Name)`) — otra re-lectura sin blindar y ambigua entre
> cotas con el mismo valor. Resultado observado: 9 intentos idénticos (3 transitorios × 3
> relanzamientos, siempre el mismo punto: justo tras el log del Retrieve de la 4ª vista),
> degradando la sesión hasta RPC caído. **Fix** en [src/Inventor/PartDrawingBuilder.cs](src/Inventor/PartDrawingBuilder.cs):
> `NormalizeRetrievedDimensions` — UNA sola pasada COM por cota que lee el texto UNA vez y lo
> cachea en un record `NormalizedDimension (Dim, View, Text, Classification)`; elimina cotas
> ROTAS (texto ilegible → `Delete()` + fuera del flujo; la cobertura del QA avisa si faltaba
> algo), REFERENCIA (paréntesis, igual que antes) y DEGENERADAS (|valor| < 0,005 mm — la
> `'0,00'` vista en P010, ruido de aristas coincidentes; constante
> `DegenerateDimensionToleranceCm=0.0005`, deliberadamente menor que
> `GeometryMismatchToleranceCm` para no tocar medidas pequeñas legítimas). El perfil se aplica
> sobre metadatos construidos una vez y el emparejado de vuelta es por POSICIÓN con
> `ReferenceEqualityComparer` (¡`DimensionMetadata` es un record con igualdad por VALOR: un
> `HashSet` por defecto colapsaría cotas con el mismo texto!). `InferClassification` ahora
> recibe el texto cacheado — nadie aguas abajo vuelve a leer `Dim.Text`.
>
> **Hallazgo 2 — errores de cobertura incorregibles por diseño (P008, 4× "Agujero o radio
> visible en 'Superior' sin cota")**: esos 4 errores salen de la rama `radiusCm == null` del
> QA — aristas que se PROYECTAN como círculo/arco pero cuyo `Edge.GeometryType` 3D no es
> círculo/arco (borde de chapa curvada), así que `TryGetEdgeRadiusCm` da null. El QA las
> marcaba como error… y `AddMissingRadialDimensions` las saltaba en silencio por el mismo
> motivo (`if (radiusCm is not double r) continue;`): el generador JAMÁS podía satisfacer al
> QA. **Fix**: nueva vía de rescate compartida
> `DrawingQualityAnalyzer.TryGetCurveRadiusCm(curve, viewScale)` — radio medido sobre la curva
> proyectada en hoja (distancia centro↔`MidPoint`/`StartPoint`, propiedades ya usadas por
> `ComputeRadialTextPoint`) dividido por la escala de la vista; solo válido porque en
> proyecciones exactamente circulares proyección = modelo × escala. La usan AMBOS
> (`TryGetEdgeRadiusCm(edge) ?? TryGetCurveRadiusCm(curve, viewScale)`) para que generador y
> QA no diverjan nunca — mismo patrón que ya obligó a hacer `TryGetEdgeRadiusCm` internal.
>
> **Hallazgo 3 — el job siguiente hereda la sesión difunta**: cuando P002 agotó todos sus
> presupuestos con la sesión ya muerta (RPC caído), la excepción se propagó y P004 arrancó
> contra esa instancia difunta — su primer intento se quemó solo para descubrir que Inventor
> no respondía. **Fix** en [src/Inventor/InventorJobRunner.cs](src/Inventor/InventorJobRunner.cs):
> catch final (sin `when`, solo se alcanza con todos los presupuestos agotados) que comprueba
> `IsInventorAlive()` y relanza ANTES de `throw;` — cada job empieza siempre con sesión sana.
> El relanzamiento de cortesía va en try/catch propio para no enmascarar la excepción real.
>
> **P010 (score 60, cobertura 100%)**: su problema NO es cobertura sino 8 solapes de layout
> (textos invadiendo vistas, `R520` de virola, distancia texto-texto 0,00 cm) más la cota
> degenerada `'0,00'` (ya eliminada por el fix 1). Los solapes son tuning del
> `DimensionLayoutOptimizer` — NO tocado en esta sesión (tiene además cambios sin commitear
> de la sesión de las angulares, ver entrada anterior).
>
> **Hallazgo 4 (destapado por el fix 1 en la ejecución de validación) — dedup entre vistas
> INOPERANTE para cotas de Retrieve**: `DeduplicateAcrossViews` agrupaba solo por identidad
> de arista (`Intent.Geometry`), que en cotas recuperadas devuelve null (mismo hallazgo que
> documenta `AnalyzeCoverage`) — NUNCA agrupó nada de lo recuperado. Nadie lo notó porque el
> emparejado por texto del bug 1 colapsaba las repetidas POR ACCIDENTE (`First` por texto +
> `DistinctBy`): al corregirlo, P011 cayó 90→25 con su `1800` recuperado en las 4 vistas y
> los 4 textos apilados expulsados de la hoja por el optimizador (fuera-de-hoja ×4, texto a
> −31 cm del borde). **Fix**: 2ª vía de deduplicación en `DeduplicateAcrossViews` por clave
> `(tipo, valor redondeado)` (misma resolución que `TryGetSourceKey`), SOLO entre vistas
> distintas — dos medidas iguales en la MISMA vista (ancho y alto de pieza cuadrada) son
> legítimas y se conservan. La magnitud era sistémica: 4–15 duplicadas eliminadas POR PIEZA
> en toda la ejecución.
>
> **Validación (3 ejecuciones completas del mismo IAM)**: compila sin avisos, `Core.Tests`
> OK. Revisión adversarial multi-agente del diff: 12/12 hallazgos verificados resultaron
> falsos positivos. Scores (run1 `_131558` sin fixes / run2 `_134047` fixes 1-3 / run3
> `_135059` + fix 4): **P002 perdida→42→70, P004 perdida→50→85** (3 y 5 "cota rota
> descartada" respectivamente, determinista), **P008 53→39→72** (0 errores de cobertura
> desde run2 — el fallback funciona; el 39 fue el precio de las cotas extra hasta el fix 4),
> **P011 90→25→90** (regresión corregida), **P010 60→75→80** (la `'0,00'` eliminada),
> P018 82→95→100, P012/P021 90→100. Run3: 25 IDW, 3/3 estructuras, 5/5 sueltas, exit 0,
> **cero `fuera-de-hoja` en todo el proyecto**. Los 3 pares angulares casi colineales del
> margen 0,75 (entrada anterior) quedan pendientes de verificación con `AngDiag`.
>
> **Patrón operativo nuevo a vigilar**: en las ejecuciones 2 y 3 Inventor murió (RPC) al
> abrir la pieza SIGUIENTE tras completar un job pesado (P004→P005→P006 en cadena, y E01
> con `E_INVALIDARG`→relanzamiento en ambas ejecuciones) — el runner recupera siempre, pero
> cada muerte cuesta ~10-15 s. Mejora candidata: health check (o relanzamiento preventivo)
> ENTRE jobs en el bucle de `Program.cs`, no solo dentro de `RunResilient`.

> **2026-07-07 — evolución de perfiles de plano aplicada en el flujo general**: la primera parte de la evolución ya está activa en el programa general. Se añadió una capa de clasificación básica de cotas en el pipeline de piezas y el generador general ya usa ese filtro al crear planos de pieza desde [src/Inventor/PartDrawingBuilder.cs](src/Inventor/PartDrawingBuilder.cs), manteniendo un comportamiento de fabricación más limpio y dejando fuera las cotas de montaje/derivadas. La mejora se valida con la prueba ejecutable de [src/Core.Tests/DimensionProfileFilterTests.cs](src/Core.Tests/DimensionProfileFilterTests.cs) y queda preparada para extenderse a estructuras y a una clasificación más rica con el tiempo.

> **2026-07-07 — segunda evolución en progreso**: el programa general ya recorre el árbol jerárquico del ensamblaje mediante [src/Inventor/AssemblyReader.cs](src/Inventor/AssemblyReader.cs) y genera planos de estructura y de pieza a partir de ese árbol desde [src/App/Program.cs](src/App/Program.cs) y [src/Desktop/MainWindow.xaml.cs](src/Desktop/MainWindow.xaml.cs). Se ha dado el siguiente paso de avance: el plano de conjunto ahora añade una leyenda textual de jerarquía documental en la hoja, basada en los componentes directos del ensamblaje, para reforzar la navegación documental del documento general. La lógica de colocación de cotas ya está aplicada en la generación real desde [src/Inventor/DrawingLayoutHelpers.cs](src/Inventor/DrawingLayoutHelpers.cs): antes de guardar cada plano se calcula el layout de cotas con el optimizador de coste mínimo, se eliminan conflictos de solape y se mueven las etiquetas solo cuando hace falta. El siguiente punto de mejora es reforzar la correspondencia visual entre el plano de conjunto, las referencias del BOM y la jerarquía del árbol.

> **2026-07-07 — cotas angulares ancladas a su vértice real: el texto se coloca y se mueve
> según el CENTRO del ángulo (petición del usuario: "que los ángulos se muestren según el
> centro extraído de la figura, marcando desde dónde se aplica el ángulo, y que no se solapen
> entre sí"). Probado contra `14142-9077-301` (34 angulares reales en 11 planos).**
>
> **Hallazgo de API clave** (miniproyecto `AngDiag`, patrón §4, contra los `.idw` ya generados
> de `output/20260706_145503`): **`AngularGeneralDimension.DimensionLine` es en runtime un
> `Arc2d` cuyo `Center` es exactamente el vértice del ángulo en papel** — funciona tanto para
> angulares recuperadas con Retrieve Dimensions como para las creadas con `AddAngular` (34/34
> observadas). `ExtensionLineOne/Two` son `LineSegment2d` (parten del vértice);
> `Intent*.Geometry` devuelve `null` en las recuperadas (mismo síntoma que radios, ver entrada
> 2026-07-06 2ª sesión) pero no hace falta: el arco basta. Con esto la "vía más precisa no
> implementada" de la entrada de las angulares del 06/07 dejó de ser necesaria — no hay que
> aproximar la cuña, el vértice se lee directo.
>
> **Cambios implementados** (compilan sin avisos; `Core`/`Inventor`/`App`):
> 1. **`DimensionLayoutOptimizer.Item` gana dirección preferente `DirX/DirY`**: cuando está
>    presente (solo angulares), las candidatas NO se generan por ejes X/Y de hoja sino por los
>    ejes propios del ángulo — eje natural **radial** (alejarse del vértice sin recargo, agranda
>    el arco sin dejar de apuntar al vértice; acercarse con recargo `SecondaryAxisCost`) y eje
>    secundario **tangencial** (perpendicular al rayo = girar la etiqueta alrededor del vértice
>    manteniendo el radio, con recargo). El texto queda SIEMPRE sobre un rayo que sale del
>    vértice: se conserva "desde dónde se aplica" por construcción, mueva lo que mueva el
>    optimizador.
> 2. **`DrawingLayoutHelpers.TryGetAngularVertexOnSheet`** (nuevo, público): vértice vía
>    `DimensionLine as Arc2d`. `ComputeDimensionArrangement` calcula la dirección radial
>    (vértice→centro de texto) de cada angular y la pasa al optimizador; si el arco no resuelve
>    o el texto está a <0,5 cm del vértice, la angular se trata como cota normal (fallback).
> 3. **`StructureDrawingBuilder.AddAnglesToView`**: el punto de texto inicial ya no es el punto
>    medio entre las dos aristas ancla — se calcula el **vértice real** (intersección de las
>    rectas de ambas aristas, nuevo `SheetLine` con extremos + `ComputeAngularTextPoint`) y el
>    texto se coloca **sobre la bisectriz** del sector donde viven las aristas, a radio
>    `max(1,5 cm, 0,8×min(dist a los puntos medios))` — el punto de texto es además lo que le
>    dice a Inventor QUÉ sector acotar, así que bisectriz correcta = sector correcto. El log
>    registra vértice y radio ("vértice (7,4, 19,9) cm, texto sobre su bisectriz a 1,5 cm").
> 4. **`AngularDimensionExtraMarginCm` 2,0 → 0,75**: con 2,0 la caja inflada de un texto de
>    4×1 cm era 8×5, y con `DimensionGap` la separación exigida entre dos textos angulares
>    reales era 6,6 cm — **geométricamente imposible en un clúster polar** (P021/P022: 6
>    angulares compartiendo vértice, borde de hoja cerca), así que el optimizador ACEPTABA el
>    solape (2000) como mal menor en vez de resolverlo. Con el vértice ya conocido y los ejes
>    radial/tangencial, basta un corredor fino de arco. **⚠ SIN VALIDAR**: la ejecución de
>    validación de este último cambio se cortó a petición del usuario antes de terminar.
>
> **Validación** (2 ejecuciones completas, `output/20260707_083853` con solo eje radial y
> `output/20260707_084912` con radial+tangencial; ambas 3/3 estructuras + 5/5 piezas, exit 0,
> con 1 relanzamiento automático de Inventor en P010 en la primera):
> - **AngDiag ampliado** (verificación geométrica leyendo los `.idw` finales): las 34 angulares
>   tienen el texto sobre su arco (|dist(texto,vértice) − R| ≤ 0,46 cm, el propio alto del
>   texto) apuntando al vértice; la de estructura E01 (60° real → cota 120° del sector
>   complementario correcto) clavada: vértice (7,40, 19,95), desvío respecto a la bisectriz del
>   arco 0,0°. El optimizador escalona radios en los clústeres (P021: radios 8,4–16,9 desde el
>   mismo vértice) — el comportamiento "de delineador" buscado.
> - **Solapes angular-angular restantes tras `_084912`**: P010 `45°↔22,5°`, P021 `36°↔144°` y
>   `36°↔60°`, P022 `36°↔60°`. Diagnóstico cerrado: son pares del MISMO vértice con bisectrices
>   casi colineales (1–2° de diferencia de rayo) con el rayo bloqueado (borde de hoja hacia
>   fuera, vista hacia dentro), y la inflación de 2 cm hacía la separación tangencial también
>   imposible — es el motivo del cambio 4. Test aritmético puro (`OptTest`, scratchpad, 7
>   checks) reproduce el bloqueo y confirma que con ejes propios + margen fino se resuelve.
> - `15,00°` de P006 invade su vista (2 avisos): ángulo con vértice dentro de la silueta de la
>   pieza — puede ser irresoluble sin sacar la cota de la vista (un delineador también acota
>   ángulos de plegado dentro de la vista); revisar tras validar el margen 0,75.
>
> **Pendiente inmediato**: relanzar `App.csproj --generate` contra
> `...\proyectos3d\14142-9077-301\14142-9077-301.iam` y verificar con los quality reports +
> `AngDiag` (scratchpad de la sesión 2026-07-07) que los 3 pares casi colineales se separan con
> el margen 0,75. Si algún par persiste: ampliar el alcance radial solo de las angulares (más
> pasos que `MaxStaggerAttempts`) o pre-escalonar radios por clúster de vértice antes de
> optimizar. `AngularDimensionExtraMarginCm` es la única constante tocada — revertir a 2,0 si
> el margen fino resultara insuficiente como corredor del arco.

> **2026-07-06 (tarde, 3ª tanda) — nueva semántica pedida por el usuario y aplicada: pieza =
> SOLO medidas de fabricación propia; .iam = medidas de UNIÓN entre piezas (posiciones + ángulos
> de montaje). Tres cambios de código y un hallazgo estructural grave corregido (el mapeo de
> ejes de las vistas era una suposición falsa).** Ejecuciones de validación: `20260706_142847`
> (cotas radiales automáticas), `_143812` (filtro de referencias + angulares), `_144942` (mapeo
> por cámara), `_145503` (tramos entre límites). Todas con mecánica 3/3 + 5/5 y 0 fallos de job.
>
> 1. **Paso 3b en `PartDrawingBuilder` — cotas radiales que Retrieve Dimensions no trae**
>    (petición "hazlo" del usuario sobre el pendiente de la tanda anterior): tras
>    `ValidateAgainstGeometry`, se escanean las aristas circulares visibles (mismo criterio que
>    `AnalyzeCoverage`, emparejado por VALOR de radio) y a cada radio sin cota se le añade UNA
>    cota — círculo completo → `AddDiameter`, arco → `AddRadius` — en la vista más prioritaria
>    donde sea visible, con texto provisional que luego recoloca el optimizador.
>    `TryGetEdgeRadiusCm` pasó a internal para que generador y QA compartan criterio.
>    **Resultado validado**: cobertura 100% en 19 de 21 piezas (antes 10); P005/P023 a 100/100.
>    Solo quedan huecos en P008 (71%) y P018 (40%) por aristas circulares cuya geometría de
>    modelo no es círculo/arco resoluble (probable silueta de cilindro) — no se les puede añadir
>    cota por esta vía ni emparejarlas por valor. Pendiente menor de investigar.
> 2. **Paso 3a en `PartDrawingBuilder` — descartar cotas de REFERENCIA**: el plano de pieza debe
>    llevar solo medidas de fabricación propia; Inventor marca entre paréntesis las cotas
>    conducidas (driven — derivadas de otras cotas o del modelado en contexto de ensamblaje).
>    No hay propiedad COM que las distinga (probado por reflexión con miniproyecto `DimsDiag`:
>    `Reference`/`Driven` no existen en `GeneralDimension`), pero el formato '(...)' del texto lo
>    pone el propio Inventor y es inequívoco. Se eliminan tras Retrieve; si el texto no se puede
>    leer se CONSERVA la cota (conservador). **Resultado**: 2-11 referencias fuera por pieza;
>    P016 70→100 (sus 6 avisos de solape eran todos contra '(79,53)'/'(6,00)'), P019 80→100,
>    P100 40→100, P015/P021/P022 a 85-90.
> 3. **Hallazgo grave en estructuras: los planos de posición llevaban 1/0/0 cotas** (E01/E02/E03)
>    y su score 100 era vacuamente limpio — casi todos los tramos caían en `sin_arista`.
>    Diagnóstico con miniproyecto `StructDiag` contra E02 real: **el mapeo de ejes que asumía
>    `AddTargetsToView` (Frontal=X-Z, Superior=X-Y, Lateral=Y-Z) es falso para modelos Y-arriba**
>    — en E02 'Frontal' proyecta X-Y, 'Superior' X-Z y 'Lateral' lleva Z en horizontal. Además
>    'Superior' de E02 no tiene NI UNA arista axial (las virolas proyectan círculos).
>    **Corregido en dos partes**: (a) el mapeo modelo→papel ya no se supone — se sondea por
>    vista con `DrawingView.ModelToSheetSpace` (centro + 1 punto unitario por eje →
>    `ViewAxisMapping` con cm-de-papel por cm-de-modelo de cada eje); cada eje se acota en las
>    ≤2 vistas donde de verdad se proyecta Y hay ≥2 aristas ancla (prioridad
>    Frontal/Lateral/Superior/Trasera, desempate por nº de anclas); (b) los tramos se construyen
>    entre LÍMITES de pieza (caras min/max de bbox), no entre centros — la unión de dos piezas
>    se define por dónde empiezan/terminan y esas posiciones sí coinciden con aristas visibles.
>    **Resultado** (`20260706_145503`, 4m21s de tubería completa): E01 1→6 cotas, E02 0→6
>    (score 97), E03 sigue 0 — **limitación conocida**: las 3 piezas
>    de E03 son curvas (P004/P005/P006) y no hay aristas rectas axiales que sirvan de ancla en
>    las vistas donde el eje Y/Z se proyecta. Pendiente: anclar también a centros/cuadrantes de
>    círculos proyectados.
> 4. **Cotas angulares de montaje en `StructureDrawingBuilder` (`AddAngularDimensions`)**: los
>    ángulos salen de la rotación real de cada ocurrencia (`occurrence.Transformation`, columnas
>    de la matriz proyectadas a los 3 planos principales; <1° de 0/90 se considera ortogonal);
>    qué plano muestra cada vista se sondea con `ModelToSheetSpace` (`ProbeViewPlane`), NO se
>    supone; el ancla en papel es la arista inclinada más larga con esa pendiente + la ortogonal
>    más cercana (`AddAngular`); una cota por ángulo distinto por plano, máx. 4 por vista, dedup
>    global. **En este conjunto las 3 estructuras son ortogonales** ("Todas las piezas están en
>    ejes ortogonales" en el log), así que el mecanismo queda SIN VALIDAR contra un caso real
>    con piezas inclinadas — pendiente de probar con un .iam que tenga diagonales.
> 5. **Deuda de QA detectada de paso**: el analizador de calidad no mide "cobertura de unión"
>    para estructuras (cuántas relaciones pieza-pieza quedaron acotadas vs posibles) — por eso
>    E03 con 0 cotas puntúa 100. El dato honesto hoy es el log (`colocados` vs `sin_arista` vs
>    `ninguna vista`). Añadir esa métrica al informe de estructura sería el equivalente del
>    chequeo de cobertura de pieza.
>
> **Estado neto para la pregunta del usuario ("¿los planos llevan lo necesario?")**: piezas —
> sí en 19/21 con las cotas justas de fabricación (sin referencias, radios de curvado
> incluidos); estructuras — E01/E02 llevan ahora sus posiciones de unión (6 y 6 cotas), E03 no
> lleva ninguna (piezas curvas, ver punto 3), ángulos de montaje: mecanismo listo pero este
> conjunto no tiene ninguno que acotar.

> **2026-07-06 (tarde, 2ª sesión) — la métrica de cobertura de piezas era un falso positivo
> estructural: `Intent.Geometry` devuelve `null` en cotas recuperadas. Corregido con
> emparejamiento por VALOR de radio; tras el fix, 10 de 21 piezas quedan al 100% de cobertura y
> los hallazgos restantes son déficits de acotación con sentido físico.** A petición del usuario
> ("¿las medidas de los planos bastan para fabricar cada pieza?"): 3 ejecuciones completas de
> `App.csproj --generate` contra `14142-9077-301.iam` (outputs `20260706_140554`, `_141348` y
> `_141928`, las tres con mecánica perfecta: 3/3 estructuras, 5/5 piezas sueltas, 0 fallos).
>
> 1. **Fix de `checkCoverage` en estructuras (sesión anterior) validado**: E01/E02/E03 pasan de
>    0/0/52 a **100/100/100**. Los planos de posición ya no arrastran ruido de cobertura.
> 2. **Bug real encontrado**: en la 1ª ejecución TODAS las piezas daban `cobertura_agujeros_pct`
>    0 o 100, nunca intermedio — incluso P013, que tiene `R17,50` y `⌀12` acotados y visibles.
>    Aislado con miniproyecto `CoverageDiag` (patrón §4, scratchpad) contra el `.idw` real de
>    P013: para cotas traídas por **Retrieve Dimensions**, `RadiusGeneralDimension.Intent.Geometry`
>    (y el de diámetro) devuelve **`null`** — nunca una `Edge` — así que `dimensionedKeys`
>    quedaba siempre vacío y toda arista circular se marcaba "sin cota" aunque la tuviera.
>    El mismo patrón `Intent.Geometry as Edge` de `TryGetSourceKey` (dedup de lineales) sí
>    funciona para `LinearGeneralDimension`; el fallo es específico de radio/diámetro recuperadas.
> 3. **Corregido en `DrawingQualityAnalyzer.AnalyzeCoverage`** con doble vía: (a) por
>    `TransientKey` cuando `Intent.Geometry` sí da `Edge`; (b) por **valor de radio**
>    (`ModelValue`, ⌀/2 para diámetros, tolerancia `CoverageRadiusToleranceCm` = 0,01 mm) —
>    coherente con la práctica de delineación (una cota cubre todos los agujeros idénticos);
>    asumido que no distingue dos agujeros del mismo radio si solo uno "lleva" la cota. Además,
>    el informe agrupa las incidencias por valor de radio (una cota ausente = UNA incidencia
>    aunque haya N aristas con ese radio; el `pct` sigue contando por arista) y el mensaje
>    incluye ahora el radio en mm — P010 pasó de 5 errores idénticos (−30 pts) a 1 accionable.
> 4. **Resultado final (`20260706_141928`) — respuesta a la pregunta del usuario**: 10/21 piezas
>    con cobertura 100%; las incidencias restantes son reales y de dos familias: (a) **contornos
>    curvos de chapa rodada sin cota de radio** — R497-520 en P002/P004/P010/P011/P012 (la
>    virola ~⌀1000), R125-158 en P004/P005/P100, R53-73 en P018/P023 — Retrieve Dimensions no
>    trae el radio de rodillo/curvado, y ese dato SÍ es necesario para fabricar; (b) **agujeros
>    y radios pequeños sin cota** — R6 en P008 (que apenas recupera cotas: 29% de cobertura),
>    R4 en P014, R4,5 en P021/P022. Aparte quedan 7 incidencias "(sin radio)" en P008/P018
>    (aristas cuya geometría de modelo no es círculo/arco — probable silueta de cilindro; no
>    clasificadas). Los scores bajos que quedan (P002 0, P004 0, P008 14, P010 34, P011 23) son
>    mayormente **solapes** ya conocidos de los casos límite del optimizador, no cobertura.
>    **Pendiente**: decidir si el generador debe añadir por sí mismo la cota de radio de curvado
>    de chapa rodada (familia (a) — es LA cota ausente sistemática en este conjunto), e
>    investigar las 7 incidencias sin radio de P008/P018.

> **2026-07-06 (noche) — primera ejecución completa con `DrawingQualityAnalyzer` activo: veredicto
> "NO, los planos no son conformes todavía" — pero por motivos ya identificados, uno corregido en
> el momento, el resto ya conocido de antes.** A petición del usuario: tubería completa
> (`App.csproj --generate`) contra `14142-9077-301.iam` (24 piezas, 3 estructuras),
> `output/20260706_122846/`. **Mecánica de la tubería: perfecta** — 3/3 estructuras, 5/5 piezas
> sueltas, **0 fallos de job** en toda la ejecución (ni el `E_INVALIDARG` intermitente de la
> sesión de esta tarde ni ningún crash; la escalada de hoja y el relanzamiento forzado no
> necesitaron intervenir de forma dramática). Pero los `.quality.txt` generados junto a cada
> `.idw` mostraron puntuaciones muy bajas en general (varios en 0/100, el resto entre 17 y 88) —
> se investigó la causa antes de aceptarlo como "así es la pieza real":
>
> 1. **Bug de diseño real, corregido**: el chequeo de cobertura (agujero/radio visible sin cota)
>    se disparaba también en los planos de **estructura**, donde no tiene sentido — un plano de
>    posición muestra piezas enteras acotadas por POSICIÓN, nunca por feature; cualquier
>    tornillo/agujero visible en la vista de conjunto está, por diseño, sin su propia cota de
>    diámetro (esa cota vive en el plano de esa pieza, no en el de la estructura). Las 3
>    estructuras concentraban 63+19+8 = **90 errores solo por este motivo**, dejando su score en
>    0 sin ningún problema real. **Corregido**: `DrawingQualityAnalyzer.Analyze` gana el parámetro
>    `checkCoverage` — `StructureDrawingBuilder` pasa `false`, `PartDrawingBuilder` pasa `true`.
>    Compila sin avisos.
> 2. **No es un bug, es una confirmación de algo ya sabido**: varios planos de pieza siguen con
>    puntuación baja por **solapes reales** — p.ej. `14142-9077-301-P004.idw` tuvo 33 avisos de
>    solape, `P002.idw` 14. Estas son justo las piezas que esta misma tarde ya se habían
>    identificado como casos límite del optimizador (P002 y P004 escalaron hasta A0 sin resolver
>    todos los conflictos — 6 y 13 respectivamente, ver entrada de esta tarde). El analizador de
>    calidad está haciendo su trabajo: confirmar objetivamente, con un número, que esos planos
>    concretos siguen sin estar del todo bien — no es ruido nuevo, es la misma limitación ya
>    documentada (el pasillo de colocación no crece con la hoja) vista ahora desde el informe de
>    calidad en vez de solo desde el log de la escalada.
> 3. **Cobertura en planos de pieza**: sigue apareciendo (7-42 casos según la pieza) tras el fix
>    del punto 1. Comprobado con un diagnóstico puntual contra `02.01_..._P002.idw`: los 2 casos
>    de esa pieza corresponden a arcos reales de radio ~497-500 mm (probablemente el contorno
>    exterior de la chapa, no ruido de redondeo) — parecen hallazgos genuinos, no falsos
>    positivos técnicos, pero no se ha revisado el resto de piezas con recuentos mucho más altos
>    (p.ej. 42 en una) para descartar que ahí sí influyan chaflanes/radios de plegado pequeños que
>    no deberían contar como "agujero sin acotar". Pendiente de revisar con más muestras antes de
>    confiar en el número de cobertura como definitivo.
> 4. **Anomalía menor sin explicar**: varios avisos del informe muestran la etiqueta `'(cota)'`
>    en vez del valor real (el *fallback* de `SafeText` cuando `dim.Text.Text` lanza excepción) —
>    visto en `P002.idw` para varias cotas de solape/redundancia. No impide que la detección
>    funcione (la geometría de la caja sí se pudo leer), pero deja el informe menos legible para
>    esas cotas concretas. No investigado a fondo esta sesión — queda como pendiente.
>
> **Conclusión honesta a la pregunta "¿son conformes los planos?": no del todo, pero la mayor
> parte de lo detectado es señal real, no ruido del analizador** — salvo el punto 1 (ya corregido)
> y con la reserva del punto 3 en piezas con recuentos altos. Score no es la métrica para decidir
> "aceptar/rechazar" un plano automáticamente (el propio diseño del usuario lo dice: "no se usa
> para modificar nada, solo para comparar versiones") — sirve para priorizar qué planos revisar a
> mano primero. **Pendiente**: relanzar esta misma tubería con el fix de `checkCoverage` aplicado
> para ver puntuaciones de estructura representativas; revisar a mano al menos un plano de pieza
> con score alto (p.ej. `P005.idw`/`P023.idw`, 88/100) y uno bajo (`P004.idw`, 0/100) para
> confirmar que el número se corresponde con lo que ve un humano al abrir el `.idw`.

> **2026-07-06 (noche) — nueva fase de aseguramiento de calidad: `DrawingQualityAnalyzer`.** A
> petición del usuario, que aportó un diseño completo por escrito. Objetivo explícito del propio
> diseño (y respetado tal cual): **no decide qué cotas deben existir** — eso lo sigue haciendo
> `Retrieve Dimensions`/`AddPositionDimensions`, que sigue siendo la fuente semántica principal —
> sino que analiza el plano YA generado y organizado (justo tras `ApplyDimensionArrangement`,
> antes de `SaveAs`) y produce un informe. **Nunca mueve texto, nunca crea ni borra cotas, nunca
> toca geometría** — coherente con §8 (no se reintroduce el pipeline de inferencia heurística
> abandonado; esto es QA sobre el resultado, no generación).
>
> **Implementado**: `Core/Quality/QualityReport.cs` (modelo puro, sin COM: `QualitySeverity`,
> `QualityIssue`, `QualityReport` con `ToText()`) + `Inventor/Quality/DrawingQualityAnalyzer.cs`
> (las comprobaciones reales, COM-dependientes). Los 8 puntos del diseño, con las decisiones
> concretas donde el documento dejaba margen:
> 1. **Solapes**: texto-texto y texto-vista por intersección real de `LayoutBox` (reutiliza el
>    mismo tipo del optimizador de esta mañana); línea de cota-línea de cota aproximada como el
>    segmento entre los dos `GeometryIntent.PointOnSheet` de cada cota (centro-texto para
>    radio/diámetro) con test de intersección de segmentos por orientación. "Texto sobre
>    geometría visible" no se distingue de "texto sobre vista" en esta versión — limitación
>    conocida, anotada en el código.
> 2. **Fuera de hoja**: `LayoutBox.ContainedIn` del texto contra `Sheet.Border.RangeBox`. Error.
> 3. **Repetidas**: mismo criterio que `PartDrawingBuilder.DeduplicateAcrossViews` (par de
>    `Edge.TransientKey` + valor) — en condiciones normales debería dar siempre 0 (el dedup ya
>    corre antes); esta comprobación es la red de seguridad que lo confirma, no un mecanismo nuevo.
> 4. **Cadenas redundantes** (p.ej. 20+30+50=100): deliberadamente acotado a pares+trío, no
>    búsqueda de subconjuntos completa — es el mismo tipo de heurística geométrica que este
>    proyecto evita reintroducir (§8), aceptable aquí solo porque es un aviso para revisión
>    humana, nunca una decisión automática. **Bug real encontrado y corregido en la validación en
>    vivo** (ver más abajo): la tolerancia inicial (0,5 mm) era del mismo orden que valores
>    minúsculos reales del modelo, así que casi cualquier cota "cuadraba" con otra sumándole ese
>    valor pequeño — contra una pieza real generó 58 avisos, la mayoría falsos positivos
>    (`'0,50' + '0,50' ≈ '0,50'`). Corregido con un piso mínimo de magnitud para participar como
>    sumando (`RedundancyMinAddendCm`, 5 mm) y deduplicación por VALORES en vez de por índices
>    (el mismo triple de valores aparecía una vez por cada combinación de cotas equivalentes en
>    piezas con features repetidos) — la misma pieza pasó de 58 avisos a 1, y ese uno sí es un
>    caso legítimo.
> 5. **Cobertura**: no descubre features nuevos — recorre las curvas YA dibujadas en cada vista
>    (`DrawingCurve.ProjectedCurveType`, `kCircleCurve2d`/`kCircularArcCurve2d`) y comprueba si su
>    arista de modelo (`TransientKey`) ya tiene una cota de radio/diámetro enganchada. No cubre
>    "longitud general ausente" en esta primera versión — límite conocido, anotado en el código.
> 6. **Consistencia geométrica** — el punto donde el diseño del usuario, tomado literalmente
>    ("no modificar automáticamente la cota"), entra en tensión con lo ya implementado esta misma
>    mañana (`PartDrawingBuilder.ValidateAgainstGeometry`, que SÍ corrige el valor vía
>    `OverrideModelValue`). Resuelto sin contradecir ninguna de las dos decisiones: el analizador
>    **no vuelve a medir geometría** (evita llamadas COM redundantes a `MeasureTools`) — solo hace
>    transparente lo que ya ocurrió, reportando como aviso cualquier cota con
>    `ModelValueOverridden = true` (mostrando el valor de diseño original y el corregido). Así la
>    corrección de esta mañana sigue vigente (la geometría real sigue siendo la fuente de verdad
>    para fabricación) y el informe de calidad deja constancia trazable de cada corrección. Para
>    `StructureDrawingBuilder` (sin `ValidateAgainstGeometry`) este chequeo simplemente no
>    encuentra nada que reportar, sin necesidad de casos especiales.
> 7. **Legibilidad**: distancia mínima texto-texto, texto-vista y texto-borde, como estadísticas
>    (`Statistics`), no como incidencias.
> 8. **Calidad global**: score empezando en 100, con las penalizaciones que el propio diseño fijó
>    donde las daba (solape −5, fuera de hoja −10, discrepancia −8, redundancia −3) y las que dejó
>    implícitas se fijaron por analogía de severidad (duplicados −3, cobertura −6) — constantes
>    ajustables, no se usan para modificar el plano, solo para comparar versiones del algoritmo.
>
> **Integración**: `DrawingLayoutHelpers.BuildViewsAndArrangeDimensionsWithSheetEscalation`
> (compartida por pieza y estructura) pasa de `void` a devolver `QualityReport` — corre el
> análisis justo tras `ApplyDimensionArrangement`, antes de que el llamador guarde el `.idw`.
> `PartDrawingBuilder`/`StructureDrawingBuilder` vuelcan el resumen al log (mismo formato que el
> resto de la tubería) y persisten el informe completo junto al plano:
> `{OutputIdwPath}.quality.txt`. De paso, `MeasureLinearDistance`/`MeasureRadius` (antes privados
> en `PartDrawingBuilder`) se movieron a `DrawingLayoutHelpers` como helpers compartidos — los usa
> tanto `ValidateAgainstGeometry` (corrige) como, indirectamente, este análisis (que no vuelve a
> llamarlos, ver punto 6).
>
> **Validado con miniproyecto de consola** (patrón §4) contra una pieza real
> (`14142-9077-301-P002.ipt`, la misma de la sesión de esta tarde): la tubería completa corrió sin
> excepciones, generó el `.idw` y el `.quality.txt` junto a él, y detectó problemas reales de
> layout — aunque hay que leerlos con matices: la prueba aislada no pasó por `AssemblyReader`
> (usó un `InventorComponentInfo` con `LengthMm/WidthMm/HeightMm` a 0), así que `ChooseSheetSizeAndScale`
> cayó en su fallback de escala 1:1 en vez de una escala realista — los "fuera de hoja"/"solapes"
> detectados son reales dado ESE forzado 1:1, no necesariamente representativos de una ejecución
> normal vía `AssemblyReader`, pero confirman que las comprobaciones detectan lo que dicen
> detectar. Compila sin avisos (`Core`/`Inventor`/`App` — `Desktop` no se pudo recompilar en esta
> sesión por tener el `.exe` abierto y bloqueando el DLL, no se tocó nada específico de ese
> proyecto). **Pendiente**: relanzar contra una pieza real vía la tubería completa (con
> `AssemblyReader`, escala real) para ver un informe representativo; considerar si "línea de cota
> cruza línea de cota" y el margen fijo de cotas angulares (entrada de esta misma noche, más
> abajo) deberían unificarse en una sola noción de "área ocupada por una cota" en vez de dos
> mecanismos distintos que no se conocen entre sí.

> **2026-07-06 (noche) — las cotas angulares siguen solapando otras cotas: el optimizador solo
> conocía el `Text.RangeBox`, no el arco.** A petición del usuario, que seguía viendo solapes
> tras la reescritura del optimizador de esta mañana. Causa: `DimensionLayoutOptimizer` decide
> huecos comparando únicamente las cajas de **texto** (`Text.RangeBox`) de cada cota — funciona
> bien para lineales/radio/diámetro, cuyo texto es representativo de todo lo que ocupan, pero una
> **cota angular dibuja un arco entre el vértice del ángulo y su etiqueta**, que puede extenderse
> bastante más allá del propio número — el optimizador no tenía forma de saberlo y dejaba que
> otras cotas se colocaran justo al lado del arco real, aunque los textos no se tocaran entre sí.
> No hay una forma barata de calcular el arco exacto (geometría de modelo, no de hoja — el
> `DimensionLine` de una `AngularGeneralDimension` es un `Object` sin `RangeBox` accesible
> directamente por reflexión). **Corregido con una aproximación pragmática**: nuevo
> `LayoutBox.Inflate(margin)` en `Core/Layout/DimensionLayoutOptimizer.cs` (aritmética pura, crece
> la caja en las 4 direcciones sin mover su centro — el desplazamiento `Dx/Dy` que decide el
> optimizador sigue aplicándose tal cual al `Text.Origin` real, la inflación no lo afecta); en
> `DrawingLayoutHelpers.ComputeDimensionArrangement`, si `dim is AngularGeneralDimension` se infla
> su caja `AngularDimensionExtraMarginCm` (2 cm) antes de pasarla al optimizador — así el hueco
> de exclusión alrededor de una cota angular es mayor que su simple etiqueta, reduciendo el solape
> más habitual (otra cota pegada justo al arco). Es una aproximación (margen fijo, no el arco
> real con su radio/ángulo exactos) — no elimina el solape en todos los casos (arcos muy grandes o
> ángulos muy abiertos pueden seguir necesitando más margen del fijado), pero cubre el caso más
> frecuente sin necesitar geometría de modelo adicional. Compila sin avisos. **Pendiente**:
> validar visualmente contra una pieza real con varias cotas angulares próximas entre sí; si 2 cm
> no basta, subir `AngularDimensionExtraMarginCm` es el único ajuste necesario (constante única,
> sin tocar lógica). Si el solape persistiera de forma notable, la vía más precisa (no
> implementada) sería leer `IntentOne/IntentTwo/IntentThree` de cada `AngularGeneralDimension` vía
> `GeometryIntent.PointOnSheet` (confirmado que existe por reflexión) para aproximar la cuña real
> del ángulo en vez de un margen fijo — descartado por ahora por complejidad frente al beneficio
> esperado.

> **2026-07-06 (noche) — `InventorJobRunner` gana un tercer nivel de recuperación: relanzamiento
> forzado cuando se agotan los reintentos transitorios aunque Inventor diga estar "vivo".** A
> petición del usuario ("¿hay forma de que los archivos que dieron error no fallen, o que al
> reabrir Inventor los analice bien?"): dado que el crash nativo en sí no es arreglable (es un bug
> de Inventor, ver entradas de hoy más abajo), la mejora posible es que la red de seguridad le dé
> a cada job **una oportunidad real en sesión limpia** antes de rendirse, no solo cuando detecta
> que Inventor ha muerto. Antes, si un job fallaba repetidamente con Inventor "vivo" según la
> comprobación trivial (`Application.SoftwareVersion`) — exactamente lo que le pasó a `E01`/`E02`/
> `E03` en la ejecución real de esta tarde: 4 intentos cada una, siempre "con Inventor vivo",
> nunca relanzado — se agotaban los `MaxTransientRetries` (3) y el job se daba por perdido de
> verdad. **Corregido**: nuevo tercer `catch` en `RunResilient` — si se agotan los reintentos
> transitorios pero aún queda presupuesto de `MaxRelaunches` (reutiliza el mismo contador que el
> caso "Inventor muerto"), se fuerza un relanzamiento completo de todos modos y se reinician los
> reintentos transitorios. Motivo: la comprobación trivial puede seguir respondiendo aunque la
> sesión esté ya degradada de cara a operaciones pesadas (`SaveAs`, `Documents.Add`) — visto en la
> ejecución aislada de esta tarde, donde `E01` se generó sin problema en sesión recién arrancada
> mientras que en la ejecución real (con conjunto + reintentos previos ya consumidos) fallaba. Con
> esto, el peor caso por job pasa de 4 intentos (1 + 3 transitorios) a hasta 3 ciclos completos de
> "3 transitorios + relanzamiento" antes de rendirse de verdad — sigue acotado, no es un bucle sin
> límite. **Validado**: relanzada la prueba aislada de esta tarde (miniproyecto de consola, ahora
> pasando por `InventorJobRunner` en vez de llamar `StructureDrawingBuilder.Build` directo, igual
> que hace `Program.cs`) contra las mismas 3 estructuras de `14142-9077-301` que fallaron en
> producción: **3/3 generadas correctamente** en este intento — confirma que los ficheros en sí no
> tienen nada malo (ninguna "pieza corrupta"), es la inestabilidad intermitente ya documentada. No
> hizo falta que el nuevo relanzamiento forzado entrara en acción esta vez (nada falló), así que
> esta ejecución no ejercita ese camino nuevo directamente — dada la naturaleza intermitente del
> crash, no se puede forzar bajo demanda para probarlo con certeza total; queda como mejora
> razonada y compilando sin avisos, pendiente de confirmarse la próxima vez que un job agote sus
> reintentos transitorios en una ejecución real.

> **2026-07-06 (noche) — confirmado: "Software Graphics Mode" ya NO aparece en esta máquina, y
> aun así el crash nativo sigue ocurriendo — descarta también esa hipótesis, no solo la de la
> VM.** Tras corregir el dato de máquina (ver entrada de corrección justo abajo:
> `jordinana`/`gmadrid-13` es hardware real, no VM), quedaba la duda de si Inventor seguía cayendo
> en renderizado por software por otro motivo (driver no certificado, gráficos híbridos de
> portátil). Antes solo se sabía que el diálogo existía porque `InventorDialogWatcher` lo cerraba
> **en silencio** — no quedaba registro. **Corregido**: `InventorDialogWatcher.Start` acepta ahora
> un `Action<string>? log` (antes sin parámetros) y registra qué regla de diálogo detectó y cerró
> cada vez (`[InventorDialogWatcher] Diálogo detectado y cerrado: '{nombre}'`); enchufado en los
> tres sitios que llaman a `InventorConnector.StartInventor` (`Program.cs`, `MainWindow.xaml.cs`,
> `InventorJobRunner.RelaunchInventor`) y en `IInventorConnector`/`InventorConnector.StartInventor`
> (nuevo parámetro opcional, mismo patrón). Verificado con un miniproyecto de consola aislado
> (arrancar Inventor, esperar 8 s, cerrar): **no aparece ningún log de diálogo** — el aviso de
> "Software Graphics Mode" no se disparó en esta sesión. Combinado con que el crash de `SaveAs`
> contra `E02` (ver entrada de esta tarde, más abajo) ocurrió en esta misma máquina sin que
> saltara ese diálogo, la conclusión es más fuerte que "no es una VM": **tampoco es el modo de
> render por software** — Inventor está usando la GPU real en esta máquina y el crash nativo
> sigue produciéndose de todos modos. Esto apunta a que la inestabilidad es un bug genuino de
> Inventor 2027 bajo automatización COM sostenida (crear/cerrar cientos de documentos/vistas
> seguidos), independiente del modo de render — ya no quedan hipótesis de entorno (VM, GPU)
> pendientes de descartar; el origen es el propio Inventor. La mitigación sigue siendo la misma
> (`InventorJobRunner`: relanzar + reintentar, no depende de cuál sea la causa real). **Pendiente**:
> nada que investigar más por esta vía salvo que en algún momento se quiera repetir la comprobación
> tras un reinicio de Windows (por si el diálogo solo aparece una vez por sesión de Windows, no
> por cada arranque de Inventor) o en la máquina de producción (i7-13850HX/64GB, distinta de esta).
>
> **2026-07-06 (noche, tarde) — ejecución real contra `14142-9077-301` con los cambios de hoy: las
> 3 estructuras fallaron con `E_INVALIDARG`; aislado con miniproyecto de consola (patrón §4) y
> confirmado que es la misma inestabilidad nativa ya documentada en §5, no una regresión de los
> cambios de sesión — con un hallazgo colateral real corregido de paso.** Log de la ejecución vía
> `Desktop`: plano de conjunto OK, pero **E01/E02/E03 fallaron las tres** con "El parámetro no es
> correcto (0x80070057 E_INVALIDARG)" agotando los 3 reintentos en la misma sesión, y justo
> después la primera pieza suelta (`P002`) encontró Inventor totalmente muerto (RPC no
> disponible) y tuvo que relanzarse. Se aisló con un miniproyecto de consola descartable (fuera
> del repo, en el patrón de `BalloonTest`/`FailTest` — ver §4): Inventor recién arrancado,
> `ReadAssemblyTree` sobre el mismo `.iam`, y `StructureDrawingBuilder.Build()` llamado
> **directamente sobre las 3 estructuras, sin `DrawingCreator` de conjunto antes y sin
> `InventorJobRunner` de por medio** (para ver la excepción .NET cruda, no solo el `.Message` que
> registra `RunResilient`). Resultado: **E01 se generó perfectamente** (todo el nuevo código de
> escalada de hoja + optimizador se ejecutó sin problema, aunque no hizo falta escalar). **E02
> hizo morir a Inventor de verdad** (`COMException 0x800706BE` en `DrawingDocument.SaveAs`, con
> el documento sin ninguna cota que colocar — `coste 0 → 0, 0 cotas` — descartando de raíz que
> fuera el optimizador de cotas de hoy la causa) y **E03 encadenó** el mismo fallo porque Inventor
> ya estaba muerto. Como `E01` atravesó exactamente el mismo código nuevo sin fallar, y el crash
> de `E02` ocurre en un `SaveAs` sin ninguna cota de por medio, se descarta que la escalada de
> hoja o `DimensionLayoutOptimizer` de esta sesión sean la causa — es la misma inestabilidad
> nativa de esta instalación de Inventor bajo automatización COM sostenida (hipótesis de la VM
> sin GPU, ver §5), con `SaveAs` sumándose a la lista de operaciones distintas que ya han
> disparado el mismo tipo de crash (`DLxMoveDrawingDimTextRequest`, `DLxViewRequest`,
> `DLxTableEditRequest`, `Documents.Add`...). El síntoma que vio el usuario en la ejecución real
> (`E_INVALIDARG`, Inventor "vivo") y el que reprodujo el aislado (RPC muerto en `SaveAs`) no son
> el mismo — consistente con que cada ejecución real de esta instalación falla por un lado
> distinto, ya documentado.
>
> **Hallazgo colateral corregido**: para llegar a la traza real de arriba hubo que arreglar antes
> un bug de enmascaramiento de excepciones — `drawingDocument.Close(true)` en el `finally` de
> `PartDrawingBuilder.Build`/`StructureDrawingBuilder.Build` **no estaba protegido con try/catch**
> (a diferencia de `CloseModelDocumentSafely`, que sí lo estaba). Si el bloque `try` ya está
> propagando una excepción porque Inventor murió a mitad de `SaveAs`, ese `Close` sin proteger
> **también falla** (Inventor sigue muerto) y .NET sustituye la excepción original por la de ese
> `finally` — se pierde la traza real del crash y solo queda un `COMException` en `Close()` que
> apunta al sitio equivocado (esto es lo que vio primero el aislado, antes del fix: la traza
> apuntaba a `DrawingDocument.Close`, no a `SaveAs`). **Corregido**: nuevo
> `CloseDrawingDocumentSafely` (mismo patrón que `CloseModelDocumentSafely`: try/catch propio,
> registra y no relanza) en ambos builders — a partir de ahora, si Inventor muere durante el
> `try`, la excepción que llega a `InventorJobRunner`/al log es la real, no una enmascarada por el
> cierre posterior. Este fix es independiente de los cambios de hoy sobre escalada de hoja/
> optimizador y mejora el diagnóstico de **cualquier** crash futuro, no solo este. Compila sin
> avisos. **Pendiente**: no hay nada que "arreglar" en el crash en sí (es el mismo bug nativo de
> Inventor de siempre, fuera de nuestro control, ya mitigado por `InventorJobRunner`); sí queda
> pendiente confirmar en la próxima ejecución real que los logs de fallo ahora sí apuntan a la
> llamada real (`SaveAs`, `Documents.Add`, etc.) en vez de a `Close`.

> **2026-07-06 (noche) — nueva filosofía de acotación: la geometría final del sólido es la
> fuente de verdad, no la Model Dimension.** A petición del usuario, tras detectar que algunos
> modelos contienen cotas paramétricas históricas o de construcción que ya no representan la
> geometría final (el objetivo del plano de fabricación es documentar la pieza real, no la
> intención de diseño original). **Decisión explícita, tras discutir alcance con el usuario**: no
> se reemplaza `Retrieve Dimensions` por un motor propio de reconocimiento de features desde el
> B-Rep (agujeros/ranuras/chaflanes/filetes/patrones detectados desde cero) — se descartó por ser
> el mismo tipo de apuesta frágil que el pipeline de inferencia geométrica ya abandonado en su día
> (ver §8), pero multiplicada por varios tipos de feature, cada uno con sus propios casos límite.
> En su lugar: **`Retrieve Dimensions` sigue siendo quien decide QUÉ acotar** (qué arista/cara, qué
> tipo de cota — lineal/radio/diámetro) sin reimplementar esa semántica, pero el **valor mostrado
> deja de asumirse fiable por defecto**. `PartDrawingBuilder.ValidateAgainstGeometry` (nuevo paso,
> tras `DeduplicateAcrossViews` y antes de optimizar el layout) mide la geometría real a la que
> cada cota recuperada está anclada — vía la propia API de medición de Inventor, no heurísticas
> propias: `Application.MeasureTools.GetMinimumDistance` para cotas lineales (mismo motor que la
> herramienta "Medir" de la UI, evita replicar a mano la proyección horizontal/vertical/alineada
> de cada tipo), y lectura directa de `Circle`/`Arc3d.Radius` (arista circular) o
> `Cylinder.Radius` (cara cilíndrica) para radios/diámetros. Si la geometría medida diverge de
> `dim.ModelValue` más de `GeometryMismatchToleranceCm` (0,1 mm — ruido de redondeo por debajo de
> eso), se corrige con el mecanismo **nativo** de Inventor para valores de cota forzados
> (`GeneralDimension.OverrideModelValue` + `.ModelValueOverridden = true` — el mismo que usa un
> delineador al teclear manualmente un valor distinto del calculado; Inventor lo muestra con su
> propio formato de valor sobrescrito, así queda visualmente marcado que no es el valor nominal
> de diseño). Cotas angulares y cualquier geometría no resoluble (intent que no resuelve a Edge o
> a Face cilíndrica) se dejan tal cual devuelve Inventor — mejor no corregir que corregir mal.
> Verificado contra el `Autodesk.Inventor.Interop.dll` real instalado (`MeasureTools`, `Cylinder`,
> `Face.SurfaceType`, `OverrideModelValue`/`ModelValueOverridden` con setter, todo confirmado por
> reflexión antes de escribir el código, no supuesto). Solo aplica a `PartDrawingBuilder` —
> `StructureDrawingBuilder` ya deriva sus cotas de posición de bboxes reales, no de Model
> Dimensions, así que no tenía este problema. **Compila** sin avisos. **Pendiente**: validar con
> piezas reales que tengan cotas de construcción desactualizadas (aún no se ha confirmado
> visualmente que el valor corregido se vea bien formateado en el plano); cada corrección es una
> escritura COM adicional por cota (`OverrideModelValue`/`ModelValueOverridden`), en principio rara
> (solo dispara ante discrepancia real) pero de la misma familia de operación que ya ha sido
> origen de crashes de Inventor en el pasado (ver §5) — vigilar en ejecuciones largas.

> **2026-07-06 (tarde) — el tamaño de hoja ahora escala con el nº real de cotas, no solo con el
> bbox de la pieza/estructura; `StructureDrawingBuilder` migrado al mismo `DimensionLayoutOptimizer`
> que `PartDrawingBuilder`.** A petición del usuario: hasta ahora `ChooseSheetSizeAndScale` elegía
> hoja (A3→A0) mirando solo si la **escala** seguía siendo legible para el bbox del componente —
> una pieza pequeña con muchas Model Dimensions podía quedarse en A3 igual que una con pocas, y el
> optimizador de cotas (ver entrada de esta mañana) hacía lo que podía en ese espacio fijo: si no
> cabían, no cabían. **Corregido**: `DimensionLayoutOptimizer.Result` gana un campo
> `UnresolvedConflicts` (`Core/Layout/DimensionLayoutOptimizer.cs`) — cuenta las violaciones
> "duras" que sobreviven tras optimizar (fuera de hoja / invade vista / solapa otra cota), a
> propósito **sin mezclar el coste progresivo de desplazamiento** (que sí puede acumularse solo
> por tener muchas cotas movidas lejos de su origen, y daría falsos positivos si se usara
> `FinalScore` directamente como umbral). `DrawingLayoutHelpers` incorpora el bucle de escalada:
> `BuildViewsAndArrangeDimensionsWithSheetEscalation` construye vistas → el llamador genera sus
> cotas (`Retrieve Dimensions` en pieza, `AddLinear` de posición en estructura) → se calcula el
> layout óptimo en memoria (`ComputeDimensionArrangement`) → si `UnresolvedConflicts > 0` y todavía
> queda una hoja mayor en `CandidateSheetSizes`, se borran vistas y cotas (`DrawingView.Delete()`/
> `GeneralDimension.Delete()`) y se reintenta el plano entero en la hoja mayor
> (`RescaleForLargerSheet`); si no, se aplica el layout con `ApplyDimensionArrangement` (misma
> restricción de siempre: como mucho una escritura de `Text.Origin` por cota movida). Tope natural
> de 3 escaladas (A3→A2→A1→A0, `CandidateSheetSizes.Length`).
>
> De paso, **`StructureDrawingBuilder` deja de tener su propio mecanismo de colocación de texto**
> (`TryFindNonCollidingTextPoint` + `placedTextPoints`, que simplemente descartaba una cota entera
> si no encontraba hueco libre cerca de su ancla) y pasa a compartir el mismo
> `DimensionLayoutOptimizer` que las piezas: `AddTargetsToView` ahora solo elige un punto de
> arranque razonable (mismo escalonado por `levelSpans` de siempre, más barato que dejarlo todo al
> optimizador) y **devuelve** las `GeneralDimension` creadas en vez de colocarlas de forma greedy;
> `AddPositionDimensions` agrega el resultado de las tres cadenas de eje y lo entrega a
> `BuildViewsAndArrangeDimensionsWithSheetEscalation`. Con esto, tanto el plano de pieza como el de
> estructura comparten exactamente el mismo criterio de "qué es una cota bien colocada" y la misma
> escalada automática de hoja — antes solo la pieza tenía optimizador, y ninguno de los dos tenía
> escalada de hoja basada en nº de cotas. `AdjustScalesToFit` (ajuste de escala de vistas para que
> no se solapen entre sí ni desborden su celda) ya era compartido de antes vía `BuildViews`, sin
> cambios. **Compila** `Core`/`Inventor`/`App`/`Desktop` sin avisos. **Pendiente**: validar con una
> ejecución real (piezas con muchas Model Dimensions y estructuras con muchas piezas internas) que
> la escalada dispara cuando debe y no de más; cada reintento de escalada añade una ronda extra de
> creación/borrado de vistas en Inventor (recrear vistas es la misma familia de operación COM que
> ya ha volcado Inventor en el pasado, ver §5), así que conviene vigilar si aumenta la frecuencia
> de crashes en ejecuciones reales largas.

> **2026-07-06 — colocación de cotas reescrita como optimizador de coste mínimo
> (`DimensionLayoutOptimizer`).** A petición del usuario, la colocación del texto de cotas en
> los planos de pieza deja de ser greedy ("primera posición válida por cota, en orden") y pasa
> a resolverse como un problema de optimización: cada cota tiene varias posiciones candidatas
> (la original + desplazamientos escalonados en ambos ejes y sentidos, `MaxStaggerAttempts` ×
> `DimensionOffsetStepCm`), cada posición tiene un **coste** (fuera de hoja 10000, invadir una
> vista 4000, solapar otra cota 2000 por pareja, alejarse del elemento acotado 12/cm, eje no
> natural +25) y se busca la combinación de posiciones de coste total mínimo mediante
> **descenso coordinado (ICM)**: partiendo de todas en su posición original, se reasigna cada
> cota a su candidata de menor coste local dadas las demás, y se repite mientras el coste total
> mejore (converge siempre — costes de pareja simétricos → monótono decreciente — y es
> determinista, sin aleatoriedad). Ventaja concreta sobre el greedy anterior: las cotas ya
> colocadas pueden **recolocarse** en pasadas posteriores para hacer hueco a las que no lo
> tenían, y "casi válido barato" gana a "válido carísimo" (antes una cota sin hueco perfecto se
> quedaba en su sitio aunque pisara una vista). Implementación: `Core/Layout/
> DimensionLayoutOptimizer.cs` (+ `LayoutBox`, sustituye a la `FlatBox` privada) — **aritmética
> pura en `Core`, sin ninguna dependencia COM**, lo que además lo hace testeable sin Inventor;
> `PartDrawingBuilder.AutoArrangeDimensions` queda reducido a: leer `Text.RangeBox` una vez por
> cota → `Arrange()` en memoria → aplicar `Text.Origin` **una única vez por cota movida** (cero
> para las que no se mueven). **Se conserva intacta la restricción crítica de §5** (las ráfagas
> de `DLxMoveDrawingDimTextRequest` vuelcan Inventor): el bucle completo de optimización corre
> en memoria y el número de escrituras nativas es ≤ que antes. Mismos criterios geométricos que
> la versión anterior (borde con `OuterMarginCm`, vistas con `MinDimensionTextSpacingCm`,
> entre cotas 2×). El log de cada pieza imprime ahora `coste inicial → final, pasadas, N
> movidas` — sirve como `EvaluateLayout()` observable para calibrar los pesos con planos
> reales. Verificado: compilan `Core`/`Inventor`/`App` sin avisos, y 12 comprobaciones en un
> mini-proyecto de consola descartable (patrón §4, sin Inventor): sin conflictos nadie se
> mueve, solapes se resuelven con separación real moviendo solo lo imprescindible, una cota
> sobre una vista sale de ella sin salirse de hoja, cadena de 3 solapes acaba con 0, dos
> ejecuciones dan resultado idéntico, y 40 cotas imposibles en hoja minúscula terminan en 4 ms
> sin empeorar el coste. **Pendiente**: relanzar la tubería real y validar visualmente (P6);
> calibrar los pesos de coste si hace falta; extender el mismo optimizador a
> `StructureDrawingBuilder` (filas escalonadas `levelSpans`) y a la colocación de globos de
> `DrawingCreator` si se ve valor tras la validación visual.

> **2026-07-03 (13:02–13:11) — ejecución completa de referencia en la máquina de `jordinana`
> con el fix de `RepoPaths` ya en vigor: TERMINÓ ENTERA.** Consola (`App.csproj --generate`)
> contra el ensamblaje de referencia de 127 piezas. Resultado en `output/20260703_130213/`
> (dentro del repo, como debía): **7/7 estructuras, 4/4 piezas sueltas, 118 `.idw` en disco**,
> con línea de resumen final — a diferencia de la ejecución de las 12:11, no hubo corte.
> **Duración total: ~9,5 min** (responde en parte a P7), incluidos **6 relanzamientos
> automáticos de Inventor** (RPC 0x800706BA/0x800706BE, detectados y recuperados solos por
> `InventorJobRunner` a las 13:04, 13:05, 13:06 ×2, 13:09 y 13:10). Esta vez **ningún
> `_Acotado` de estructura falló** (la racha de 4 estructuras seguidas de la ejecución de las
> 12:11 no se repitió). Fallos reales de pieza: **5 jobs (4 piezas únicas)**, todos con 3/3
> reintentos transitorios agotados:
> - `Plate Esquinas empalmadas (mm) 1733902732534.ipt` (E01) y `...1734091561086.ipt` (falló
>   en E01 **y** en E02 — la misma pieza compartida por dos estructuras) — `E_FAIL 0x80004005`.
> - `12997-10-112_01 Tubo cuadrado 01.ipt` y `12997-10-112_02 Placa union 01.ipt` (E03 `112
>   Tope de seguridad 01`) — `E_INVALIDARG 0x80070057`. **Son exactamente las mismas 2 piezas
>   que fallaron en la ejecución de las 12:11**: dos ejecuciones seguidas, mismo par de piezas,
>   mismo error — ya no parece ruido aleatorio; hay algo reproducible en esas piezas o en el
>   estado de la sesión justo tras el `_Acotado` de esa estructura. Merece aislarse en
>   miniproyecto (patrón §4) antes de atribuirlo a la inestabilidad general.
> Anomalía menor observada: `07.05_12997-10-132_04 Varilla lisa 01` eligió hoja con **"escala
> ortho 1:0 (bruta 1:0)"** en el log — posible bug de redondeo/formateo de escala en
> `ChooseSheetSizeAndScale` con piezas muy esbeltas (el plano se generó igualmente; revisar).
> **Pendiente** (sigue): subir `MaxTransientRetries` y/o reintento a nivel de estructura;
> investigar el par reproducible de E03 y las `Plate Esquinas empalmadas`; validación visual
> (P2/P3/P6/P8) sobre este conjunto completo de 118 documentos.

> **2026-07-03 (noche) — primera ejecución en la máquina de `jordinana` (`gmadrid-13`):
> rutas hardcodeadas corregidas, y una nueva variante de la racha de fallos intermitentes
> observada contra el ensamblaje real de 127 piezas.** Esta es la primera vez que el
> proyecto se ejecuta en este equipo (antes se desarrollaba/probaba con la cuenta
> `Administrador` en otra máquina). Dos rutas estaban hardcodeadas a esa cuenta y rompían la
> ejecución aquí: (1) `Program.cs`/`MainWindow.xaml.cs` escribían `output/`/`logs/` en
> `C:\Users\Administrador\Documents\Camarasa\3D`, carpeta inexistente y sin permiso de
> creación para `jordinana` (`Directory.CreateDirectory` lanzaba "Acceso denegado"); (2) el
> `HintPath` del interop de Inventor ya estaba corregido a `C:\Program Files\Autodesk\...`
> en los `.csproj` (no había que tocarlo). **Corregido**: nuevo `RepoPaths.FindRepoRoot()`
> en `Core/RepoPaths.cs` — sube desde `AppContext.BaseDirectory` hasta encontrar
> `InventorDrawingAutomation.sln` y usa esa carpeta como raíz; `output/` y `logs/` quedan
> ahora dentro del propio repo (`3DDescomposer/output`, `3DDescomposer/logs`), no en el
> perfil de un usuario concreto — funciona igual para `App.csproj` (consola) y
> `Desktop.csproj` (WPF) sin importar qué máquina o cuenta lo ejecute.
>
> Con el fix de rutas ya aplicado, se lanzó "Generar planos" desde el `Desktop` WPF contra
> el ensamblaje de referencia de 127 piezas
> (`...\proyectos3d\04 Diseño mecánico\10 Estructura\01 Ensamblajes\12997-10-100 Conjunto
> estructura pesaje y polipasto.iam`). Resultado (carpeta
> `output/20260703_121109/`, generada aún con la ruta antigua de `Documents`, antes del fix
> de `RepoPaths`): plano de conjunto OK; estructuras 1 y 2 (`110 Estructura polipasto
> inferior`, `111 Estructura polipasto superior`) completas (31/31 y 23/23 piezas); **4
> crashes nativos de Inventor** (`ACCESS_VIOLATION`, mismos de siempre) detectados y
> recuperados solos por `InventorJobRunner` a las 12:13, 12:14, 12:15 y 12:17. Pero entre
> medias, a las 12:15:09–12:15:33, aparece una **racha nueva y más severa que la
> documentada hasta ahora**: la estructura 3 (`112 Tope de seguridad 01`) generó su
> `_Acotado.idw` bien pero **sus 2 piezas fallaron las dos** (E_INVALIDARG, 3/3 reintentos
> agotados cada una), y a continuación **4 estructuras seguidas** (`113 Viga carrilera`,
> `120 Escalera plataforma`, `131 Barandilla 01`, `132 Barandilla 02`) **fallaron su propio
> plano `_Acotado` por completo** (E_FAIL, 3/3 reintentos agotados cada una, con Inventor
> vivo todo el rato según la comprobación trivial) — 6 fallos reales consecutivos en ~24
> segundos, muy por encima del presupuesto de 3 reintentos transitorios por job. Como el
> `try/catch` de cada estructura envuelve tanto el `_Acotado` como el bucle de sus piezas,
> cuando el `_Acotado` falla **ninguna pieza de esa estructura se dibuja como "pieza de
> estructura"** — sí caen luego al fallback de "piezas sueltas" (`coveredPaths` nunca las
> registra porque la excepción corta la ejecución antes de esa línea), así que no se pierden
> del todo, pero sí pierden su carpeta/numeración de estructura. La ejecución se cortó por
> completo hacia las 12:18–12:26 (sin línea de resumen final ni volcado de crash adicional;
> el proceso `Inventor.exe` y el `dotnet.exe` de la tubería ya no estaban vivos al
> comprobarlo, aunque la ventana `Desktop.exe` seguía abierta) — no se ha confirmado la causa
> exacta del corte (¿cierre manual de la ventana, quinto crash sin volcado, u otra cosa?).
> **Conclusión: el presupuesto de 3 reintentos transitorios (`MaxTransientRetries`, ver
> entradas de abajo) no basta para ráfagas de esta magnitud** — la hipótesis de la VM sin
> GPU (ver más abajo) sigue siendo la explicación de fondo más plausible, pero el patrón
> observado esta vez (varias estructuras completas seguidas, no solo piezas sueltas) es peor
> que el "2-5 fallos" ya documentado. **Pendiente**: subir el presupuesto de reintentos y/o
> añadir un reintento a nivel de estructura completa (no solo por job individual), y
> relanzar contra este mismo ensamblaje con el fix de `RepoPaths` ya en vigor para tener una
> ejecución completa de referencia en esta máquina.

> **2026-07-03 (tarde) — probado contra un proyecto nuevo (`14142-9077-301`), encontrado y
> corregido un segundo modo de fallo intermitente.** A petición del usuario se ejecutó la
> tubería contra `C:\Users\Administrador\Documents\Camarasa\proyectos3d\14142-9077-301\
> 14142-9077-301.iam` (24 piezas únicas, 3 estructuras) — un proyecto distinto al de
> referencia de 127 piezas, sin `.ipj` propio ni Vault (comprobado, no es la causa). El plano
> de conjunto se generó bien, pero **todas** las estructuras y piezas siguientes fallaban con
> `System.ArgumentException: El parámetro no es correcto (0x80070057 E_INVALIDARG)`. Con el
> reintento transitorio de la ronda anterior (1 solo reintento) no bastaba — seguía fallando
> igual. Se añadió registro de excepción completo (`{ex}` en vez de `{ex.Message}` en los
> `catch` de `Program.cs`) y se relanzó: la traza confirmó que el fallo está en
> **`Inventor.Documents.Add(kDrawingDocumentObject, templatePath, true)`**, es decir, al crear
> el documento de plano de CADA pieza/estructura (no al abrir el modelo origen). Aislado con
> miniproyectos de consola descartables (mismo patrón que `BalloonTest`/`FailTest`, ver §4): se
> reprodujo el mismo `Documents.Open` de origen funcionando bien en aislado repetidas veces, así
> que no es un problema de apertura de documento — descartadas también las hipótesis de
> "documento raíz de `ReadAssemblyTree` sigue abierto" y "el conjunto deja el árbol en mal
> estado" (ambas reproducidas manualmente sin fallo). Lo revelador: en la ejecución real, tras
> el conjunto, fallaron **E01, E02, E03, P002 y P004** seguidos, y **P005 se generó bien** sin
> cambiar nada — no es un límite duro ("solo funciona una vez"), es **intermitente**, igual que
> el crash nativo ya documentado, solo que aquí se manifiesta como fallo puntual de una llamada
> (`Documents.Add`) en vez de tumbar el proceso entero. Es la misma inestabilidad general de
> esta instalación de Inventor bajo automatización COM sostenida (ver hipótesis de la VM sin GPU
> más abajo), con otra cara. **Corregido**: `InventorJobRunner.RunResilient` reescrito con dos
> presupuestos de reintento independientes (`relaunches` para cuando Inventor muere,
> `transientRetries` para cuando sigue vivo pero la llamada falla) en un `while(true)` sin
> límite de iteraciones compartido — antes había un bug sutil donde ambos presupuestos
> compartían el mismo contador de iteración del bucle `for`, así que si un job necesitaba
> agotar ambos tipos de reintento a la vez, el bucle podía acabarse **sin lanzar excepción y sin
> haber completado el job**, un fallo silencioso. `MaxTransientRetries` subido de 1 a 3, con
> espera creciente (500 ms × intento). **Pendiente**: relanzar la tubería completa contra este
> proyecto nuevo para confirmar que con 3 reintentos transitorios el patrón intermitente
> observado (2-5 fallos seguidos, luego éxito) queda cubierto de verdad.
>
> **Hipótesis de fondo sobre la causa del crash nativo (`ACCESS_VIOLATION` en `SM.dll`, ver §5):
> el equipo donde corre esta automatización es una máquina virtual sin GPU real asignada.**
> Autodesk Inventor 2027 necesita renderizado por hardware (DirectX/OpenGL sobre una GPU) para
> su motor gráfico habitual; al no encontrar una GPU real, cae automáticamente en **"Software
> Graphics Mode"** (renderizado por software, sobre CPU) — el propio aviso que
> `InventorDialogWatcher` autocierra al arrancar (ver §5) es la confirmación de que esto ocurre
> en cada sesión. El modo software es conocido por ser bastante menos estable que el
> renderizado por GPU, especialmente bajo automatización COM sostenida que crea/cierra cientos
> de vistas y documentos seguidos (justo el patrón de esta tubería). Encaja con toda la
> evidencia ya recogida: crashes con firmas nativas distintas en operaciones COM distintas
> (`DLxViewRequest`, `DLxTableEditRequest`, `DLxMoveDrawingDimTextRequest`, ver §5), sin fuga de
> memoria/handles visible antes de morir (§5), y un perfil de crash de Inventor con menos de la
> mitad de sus arranques históricos cerrados limpiamente (`session_clean_close_count="12"` de
> `session_start_count="28"`) — es decir, la inestabilidad no es exclusiva de esta
> automatización, es el comportamiento general de esta instalación de Inventor en esta máquina.
> **No verificado de forma directa** (no se ha confirmado explícitamente si el host es una VM ni
> si tiene GPU pasada en passthrough) — es la explicación más plausible dado lo observado, no un
> hecho comprobado. Si en algún momento se pudiera ejecutar esta misma tubería en una máquina
> con GPU dedicada real, sería la prueba definitiva: si los crashes desaparecen o se vuelven
> mucho más raros, confirma la hipótesis. Mientras tanto, la mitigación (`InventorJobRunner`,
> ver más abajo) no depende de esta causa siendo cierta — funciona igual sea cual sea el origen
> real de la inestabilidad nativa.
>
> **CORRECCIÓN (2026-07-06): esta hipótesis queda invalidada.** El usuario confirma que la
> máquina de pruebas (`jordinana`/`gmadrid-13`, donde se han diagnosticado todos los crashes de
> este documento) **no es una VM** — es un equipo físico con AMD Ryzen 7 5800H, 24 GB de RAM y
> GPU dedicada de 4 GB. La "prueba definitiva" que este párrafo pedía ("ejecutar en una máquina
> con GPU dedicada real") ya está de hecho satisfecha, y los crashes (ver entrada de esta misma
> noche, más arriba: `SaveAs` matando Inventor con `E02`) **siguen ocurriendo** — así que la causa
> no es "VM sin GPU". Sigue siendo posible que Inventor caiga en "Software Graphics Mode" por otro
> motivo (driver no certificado por Autodesk para esta GPU en concreto, gráficos híbridos/Optimus
> en un portátil, etc.) — no se ha comprobado directamente si el aviso de "Software Graphics Mode"
> sigue apareciendo en esta máquina (`InventorDialogWatcher` lo autocierra sin dejar log, ver
> `src/Inventor/InventorDialogWatcher.cs`); sería el primer paso para saber si el modo software
> sigue siendo el mecanismo del crash aunque ya no sea "por falta de GPU". Aparte, **las máquinas
> donde se desplegará este proyecto en producción son otras, con especificaciones mayores**: 64 GB
> de RAM e Intel Core i7-13850HX (13ª gen) — distintas de esta máquina de desarrollo/pruebas. Todo
> el diagnóstico de crashes de este documento (§5, `InventorJobRunner`) se ha hecho en la máquina
> de pruebas; queda pendiente confirmar si la inestabilidad nativa se reproduce igual en una
> máquina de especificaciones de producción, lo que ayudaría a distinguir "bug general de
> Inventor 2027 bajo automatización COM sostenida" (se reproduciría en ambas) de "algo específico
> de esta máquina de pruebas en concreto" (driver de GPU, portátil vs. sobremesa, etc.).
>
> **2026-07-03 (tarde) — P11 investigado y corregido.** Las 2 piezas que fallaban con
> `0x80004005 E_FAIL` (`Croquis estructura.ipt`, `Placa candelero 01.ipt`) se aislaron en un
> miniproyecto de consola descartable (mismo patrón que `BalloonTest`, ver §4): se leyó solo la
> estructura `12997-10-120 Escalera plataforma.iam` con `ReadAssemblyTree`, se filtró a esas 2
> piezas y se les llamó `PartDrawingBuilder.Build()` directamente con Inventor recién abierto —
> **ambas generaron su plano sin ningún error**. Esto descarta piezas corruptas. Comparando con
> el log de la ejecución real: los dos fallos ocurrieron **2 segundos después** de que
> `StructureDrawingBuilder` guardara el `_Acotado.idw` de esa misma estructura — son,
> literalmente, las 2 primeras piezas procesadas justo a continuación; la tercera pieza ya
> funcionó con normalidad. Diagnóstico: condición de carrera transitoria justo tras cerrar los
> documentos de un job anterior y el `GC.Collect()+WaitForPendingFinalizers()` forzado
> (`ReleaseInventorComPressure`, ver entrada de abajo) — Inventor puede quedar momentáneamente
> ocupado liberando esas referencias COM cuando llega la siguiente llamada. **Corregido**:
> `InventorJobRunner.RunResilient` ahora concede un **reintento único en la misma sesión** (sin
> relanzar Inventor) tras una pausa de 500 ms, para cualquier fallo con Inventor vivo — solo si
> ese reintento también falla se propaga como fallo real de la pieza, igual que antes.
>
> Ronda anterior (mismo día, antes) — PRIMERA EJECUCIÓN COMPLETA DE PRINCIPIO A FIN. Con `InventorJobRunner` ya
> conectado (ver entrada de abajo), se relanzó la tubería completa contra el ensamblaje real de
> 127 piezas y **terminó**: `Estructuras generadas: 7/7. Piezas sueltas: 4/4` — **119 ficheros
> `.idw` únicos en disco** (`output/20260703_085311/`), sin ninguno perdido. Durante la
> ejecución Inventor murió y se relanzó automáticamente **6 veces** (siempre el mismo
> `ACCESS_VIOLATION` nativo en `SM.dll` ya diagnosticado, ver más abajo) — cada vez
> `InventorJobRunner` lo detectó, mató el proceso zombi, relanzó Inventor 2027 y reintentó el
> job en curso con éxito, sin intervención manual. Solo **2 piezas** (`Croquis estructura.ipt` y
> `Placa candelero 01.ipt`, ambas de la estructura `12997-10-120 Escalera plataforma`) fallaron
> con un error genuino no relacionado con la caída de Inventor (`0x80004005 E_FAIL`,
> "Error no especificado") — Inventor seguía vivo, así que `RunResilient` correctamente NO
> reintentó (no era su muerte) y las dejó como fallo real registrado en el log, igual que
> cualquier otro fallo de pieza de siempre. **Pendiente**: investigar esas 2 piezas en concreto
> (¿corruptas? ¿geometría particular que rompe `Retrieve Dimensions`/`BuildViews`?) y validar
> visualmente una muestra de los 119 `.idw` generados (sigue pendiente todo el apartado
> "Pendiente de validar" de §6 — esta ejecución confirma que el proceso *termina*, no que el
> *contenido* de cada plano sea correcto).

> Generado el 2026-06-26. Última actualización: **2026-07-03 — auto-recuperación implementada
> (`InventorJobRunner`)**. El fix de `AutoArrangeDimensions` (ver más abajo) redujo la ráfaga de
> `DLxMoveDrawingDimTextRequest` pero **no eliminó el crash**: se relanzó la tubería una vez más
> y volvió a morir, con la misma firma `ACCESS_VIOLATION` en `SM.dll` de siempre, aunque esta vez
> con la ráfaga de "mover texto" ya mezclada con otras peticiones (`DLxViewRequest`,
> `DLxRetrieveAnnotationsRequest`) en vez de ser 20 seguidas — confirma que el fix funcionó como
> se pretendía (menos llamadas de movimiento) pero que el bug nativo de Inventor es más amplio de
> lo que ese único patrón sugería: cualquier secuencia sostenida de operaciones de plano puede
> disparar la misma corrupción interna en el motor de Inventor, no solo el movimiento de cotas.
> Como ya no es razonable perseguir más variantes de la causa nativa exacta, se implementó la
> red de seguridad decidida con el usuario: **`InventorJobRunner`** (`src/Inventor/`) envuelve
> cada job (conjunto, plano de estructura, plano de pieza) en `RunResilient(descripción, job)` —
> si el job falla Y una llamada trivial de comprobación (`Application.SoftwareVersion`) también
> falla, se asume que Inventor ha muerto: se mata cualquier proceso `Inventor.exe` residual, se
> relanza con `InventorConnector.StartInventor`, y se **reintenta el mismo job** con la instancia
> nueva (hasta 3 relanzamientos por job). Si Inventor sigue vivo pero el job falló por otra razón
> real (pieza corrupta, etc.), la excepción se propaga igual que antes — no se enmascaran errores
> genuinos, solo se recupera de la muerte del proceso. Conectado en `Program.cs` y
> `MainWindow.xaml.cs`: ambos crean cada `DrawingCreator` fresco dentro del propio job (función
> local `Creator(app)`), nunca reutilizando una instancia atada a un `Application` que pueda
> haber muerto. **Pendiente confirmar con una ejecución real completa** si esto permite terminar
> los 115 documentos pese a los crashes intermitentes (ver §6/§7).
>
> Ronda anterior (mismo día, antes) — causa raíz confirmada y corregida
> del crash nativo.** La ronda de liberación de COM/GC forzado (ver más abajo) no evitó el
> crash — se relanzó la tubería y volvió a morir, esta vez incluso antes (pieza 01.03 en vez de
> 01.08-01.12). Se comparó el volcado WER de este nuevo crash con el anterior: **firma
> idéntica** (`ACCESS_VIOLATION` en `SM.dll`, misma dirección de módulo, mismos 20
> `DLxMoveDrawingDimTextRequest` justo antes) — confirma que el disparador real es la ráfaga de
> movimientos de texto de cota, no la presión general de COM/memoria. Causa exacta: la ronda de
> `AutoArrangeDimensions` de la tarde anterior escribía `Text.Origin` y releía `Text.RangeBox`
> en **cada intento** de recolocación (hasta `MaxStaggerAttempts × 2` = **24 llamadas nativas de
> movimiento por una sola cota conflictiva**) — con piezas de 19+ cotas en una hoja A3 apretada
> (mucha colisión), eso dispara ráfagas largas de `DLxMoveDrawingDimTextRequest` seguidas, que es
> justo lo que aparece en los dos volcados. **Corregido de raíz**: como el tamaño del cuadro de
> texto no cambia al mover su origen (solo se traslada), `PartDrawingBuilder.AutoArrangeDimensions`
> ahora evalúa TODAS las posiciones candidatas en aritmética pura en memoria (`FlatBox`, una
> struct sin ningún objeto COM) y solo escribe `Text.Origin` **una vez por cota**, con la
> posición final ya decidida — como mucho 1 llamada nativa de movimiento por cota en vez de hasta
> 24. Pendiente confirmar con una ejecución real completa si esto elimina el crash (ver §6/§7);
> si persiste, la auto-recuperación (relanzar Inventor + reanudar, decidida con el usuario) sigue
> siendo la red de seguridad pendiente de implementar.
>
> Ronda anterior (mismo día, antes) — liberación
> explícita de objetos COM transitorios + GC forzado por job, a partir del diagnóstico de
> abajo (crash nativo de Inventor en `SM.dll` tras una racha de `DLxMoveDrawingDimTextRequest`).
> Sin poder arreglar el bug nativo en sí, se atacó la presión de referencias COM que probablemente
> lo agrava: `DrawingCreator.FindOwnedCurve` escaneaba hasta 4000 curvas por vista (una llamada
> por pieza/estructura con globo) creando proxies `ModelGeometry`/`ContainingOccurrence`/
> `Definition`/`Document` transitorios sin liberar nunca — ahora se liberan explícitamente
> (`Marshal.ReleaseComObject`, vía el helper `ReleaseComObjectSafely`) en cuanto se comprueban y
> no son la curva que se devuelve. Lo mismo en `CollectLeafPaths` (recorre el árbol completo de
> una estructura por cada pieza/globo, solo necesita los `FullFileName` como string — el proxy
> `Document` de cada nivel se libera tras extraer el path). Además, los tres builders
> (`PartDrawingBuilder`, `StructureDrawingBuilder`, `DrawingCreator`) llaman ahora a
> `DrawingLayoutHelpers.ReleaseInventorComPressure()` (`GC.Collect()` +
> `WaitForPendingFinalizers()` + `GC.Collect()`) en su bloque `finally`, tras cerrar los
> documentos de cada job — así los RCWs de las decenas de vistas/cotas/textos creados para esa
> pieza se liberan de verdad hacia Inventor antes de abrir la siguiente, en vez de acumularse sin
> límite hasta que el GC normal decida pasar por ahí. **Pendiente confirmar con una ejecución
> real si esto reduce o evita el crash** — el diagnóstico de §5 ya advierte que puede no ser
> suficiente por sí solo, ya que el crash es un bug nativo dentro de Inventor; la auto-
> recuperación (relanzar + reanudar) sigue siendo la red de seguridad decidida con el usuario y
> continúa pendiente de implementar (ver §7).
>
> Ronda anterior (mismo día, noche) — diagnóstico definitivo del `RPC no está disponible
> (0x800706BA)` en cascada. El fix de cierre de documentos de la
> ronda anterior (ver más abajo) era un bug real y se mantiene, **pero no era la causa de este
> crash concreto** — tras aplicarlo, el pipeline volvió a morir en el mismo punto aproximado
> (dos ejecuciones más, siempre ~5 min después de arrancar Inventor, siempre dentro de las
> primeras ~8-12 piezas de la primera estructura). Se monitorizó `HandleCount`/memoria de
> `Inventor.exe` durante una ejecución real: **totalmente planos** (handles ~1950, memoria
> subiendo ~30 MB/min de forma lineal y sana) hasta que el proceso **desaparece de golpe** —
> no hay fuga progresiva visible antes de la muerte, así que no es agotamiento de recursos
> acumulado. Se buscó en `%LOCALAPPDATA%\Temp\Inventor*.dmp` (volcados de Windows Error
> Reporting que Inventor genera él mismo al morir) y se encontró la causa real: **`ACCESS_VIOLATION`
> (0xC0000005) por lectura de puntero casi nulo dentro de `SM.dll`** (módulo nativo del propio
> motor de Inventor), justo después de una racha de 20 `DLxMoveDrawingDimTextRequest` seguidas
> (la petición COM que dispara `Text.Origin = ...` en `AutoArrangeDimensions`). Comparando con
> volcados de crashes anteriores de días previos (26/06, 29/06, 30/06 — **antes de todos los
> cambios de esta sesión**) se confirmó que **no es un bug de una llamada nuestra en concreto**:
> cada crash histórico murió en una operación COM distinta (creación de vistas, edición de
> tabla, mover texto de cota...). Conclusión: esta instalación de Inventor 2027 en este equipo
> es **inestable de forma general bajo automatización COM sostenida** (consistente con estar
> forzada a "Software Graphics Mode" por no tener GPU real — el aviso que ya se autocierra al
> arrancar, ver más abajo). El propio perfil de crash de Inventor lo confirma:
> `session_start_count="28"` pero `session_clean_close_count="12"` — menos de la mitad de sus
> arranques históricos han cerrado limpiamente, con o sin nuestra automatización. **No es
> arreglable desde nuestro código** (es un bug nativo dentro de Inventor). Decisión con el
> usuario (`AskUserQuestion`): en vez de perseguir la causa nativa, la tubería debe
> **auto-recuperarse** — detectar que Inventor murió (RPC no disponible), relanzarlo y reanudar
> desde la primera pieza/estructura pendiente. **Esta auto-recuperación todavía no está
> implementada** — es el siguiente paso pendiente, ver §7.
>
> Ronda anterior (mismo día, tarde) — bug real, se mantiene, pero no resuelve lo de arriba:
> **`PartDrawingBuilder`, `StructureDrawingBuilder` y `DrawingCreator` abrían el documento de
> modelo (`Documents.Open`) pero nunca lo cerraban** — solo cerraban el documento de plano
> (`drawingDocument.Close`). Cada pieza/estructura generada dejaba su `.ipt`/`.iam` de origen
> abierto en la sesión de Inventor. Además `DrawingExporter` reabría cada `.idw` ya guardado
> para exportar a PDF/DWG y tampoco lo cerraba nunca — doblando el problema. Corregido: los tres
> builders cierran `modelDocument` en su bloque `finally` (con `try/catch` propio para no tumbar
> el job si el cierre falla), y `DrawingExporter` cierra el documento reabierto tras cada
> exportación. **Se ha quitado además toda la exportación a PDF y DWG** (a petición del usuario,
> como parte del mismo diagnóstico): ahora el pipeline solo genera y guarda `.idw` — ni
> `Program.cs` ni `MainWindow.xaml.cs` llaman ya a `DrawingExporter`; la clase se deja
> implementada por si se retoma más adelante, pero no se invoca. `DrawingJob.OutputPdfPath(2)`/
> `OutputDwgPath(2)` siguen presentes en el modelo (se siguen rellenando por si acaso) pero no
> se usan.
>
> Ronda anterior (mismo día, tarde): `AutoArrangeDimensions`
> (pieza) ahora valida cada posición candidata de texto de cota contra **tres** criterios, no
> solo el de separación entre cotas: (1) debe caer dentro del borde de la hoja (con margen
> `OuterMarginCm`), (2) no debe invadir el rectángulo de ninguna vista (mismo criterio
> `Left/Top/Width/Height` que `DrawingLayoutHelpers.ViewsOverlap`, con margen
> `MinDimensionTextSpacingCm`), y (3) no debe solapar ninguna cota ya colocada (igual que antes).
> El barrido de reintento ahora prueba ambos sentidos (+/−) en cada paso de desplazamiento para
> maximizar la probabilidad de encontrar hueco libre; si tras `MaxStaggerAttempts` no lo
> encuentra, se deja la última posición probada (prioriza separación entre cotas, el caso más
> frecuente) — ver §3.2 y §5.
>
> Ronda anterior (mismo día, madrugada): además de todo lo de la ronda "estructura" (ver más
> abajo), `PartDrawingBuilder` ya **deduplicaba cotas entre vistas** (una misma cota de modelo
> puede salir en más de una vista al hacer `Retrieve`; se identifica por la arista real de
> modelo a la que está anclada y se conserva solo la de la vista "mejor" según `ViewPriority`,
> borrando el resto). Además: separación mínima real entre cotas (no solo "que no se toquen"),
> y la elección de hoja/escala empieza en A3 (no A4) con más margen de holgura (`FillFraction`
> 0,90 en vez de 0,98) para que las vistas no queden encogidas al límite nada más crearse.
>
> Ronda "estructura" (mismo día, antes): `AssemblyReader.ReadAssemblyTree` lee el árbol en
> **una única pasada** (antes se reabría cada subensamblaje con `ReadAssembly` por separado —
> ver §5); las estructuras tienen identidad propia (`StructureInfo`, no un
> `InventorComponentInfo` reutilizado); las cotas de cada plano de estructura salen de la
> **posición real de cada pieza** (bbox de su ocurrencia) en vez de detección de aristas en el
> papel, y se reparten entre vistas con deduplicación global en espacio de modelo — ninguna
> cota se repite en dos vistas (`StructureDrawingBuilder`, ver §3.3); los ficheros de pieza
> dentro de una estructura llevan el prefijo `{estructura}.{pieza}` para no ser ambiguos fuera
> de su carpeta; cada ejecución crea su propia carpeta con marca de tiempo dentro de
> `output/` (nada se mezcla entre ejecuciones); y **`GenerateDrawing` excluye ensamblajes**
> (un `Frame ...iam` de Frame Generator anidado dentro de una estructura se estaba dibujando
> como si fuera una pieza, volcando 614 cotas de todo su árbol interno — bug real encontrado y
> corregido en el camino, ver §5 y §6). Pipeline semántico anterior (`Core/Analysis`) sigue
> eliminado; `Balloons.Add` y el diálogo de "Software Graphics Mode" depurados y validados
> contra Inventor 2027 real (ver §4 y §5).

## 1. Misión

Aplicación en C# / .NET 8 que usa la API COM de Autodesk Inventor para automatizar la
documentación de fabricación a partir de un ensamblaje (`.iam`): leer todas las piezas únicas,
clasificarlas, exportar un listado en Excel y generar **tres niveles de plano**:

1. Un **plano de conjunto** del `.iam`: varias vistas isométricas (sin cotas) con globos de
   referencia numérica — uno por cada **estructura** (subensamblaje de primer nivel real, no
   comercial/tornillería).
2. Un **plano de estructura por cada subensamblaje de primer nivel**: vistas estándar con cotas
   de **posición entre sus piezas internas** (no Model Dimensions).
3. Un **plano de fabricación por cada pieza única** (no comercial): vistas estándar acotadas
   con las Model Dimensions del propio modelo de esa pieza, organizado dentro de la carpeta de
   su estructura (o en una carpeta de piezas sueltas si no pertenece a ninguna).

Sustituye al enfoque anterior (un único plano A0 del conjunto acotado con un pipeline
semántico de inferencia geométrica), que queda descartado — ver §9 para el porqué.

## 2. Arquitectura real (la que existe hoy)

Solución `InventorDrawingAutomation.sln` en la raíz, con 5 proyectos:

```text
src/
├── Core/            Core.csproj            (net8.0, sin dependencias de Inventor)
│   ├── Model/        InventorComponentInfo  (+ MinXCm/MaxXCm/.../MaxZCm, ReferenceNumber)
│   │                 ComponentType, DrawingJob, ProjectJob, StructureInfo (ver §3.3)
│   ├── Interfaces/   IAssemblyReader, IComponentClassifier, IDrawingCreator,
│   │                 IDrawingExporter, IInventorConnector, IReportExporter,
│   │                 ILoggerService, IFileSystemService
│   ├── Rules/        ComponentClassifier, PartNumberer
│   └── RepoPaths     FindRepoRoot(): sube desde AppContext.BaseDirectory hasta encontrar
│                     InventorDrawingAutomation.sln — output/ y logs/ quedan dentro del
│                     repo, no en la carpeta de un usuario concreto (ver entrada 2026-07-03
│                     noche, corrige el hardcodeo a C:\Users\Administrador\...)
│
├── Infrastructure/  Infrastructure.csproj  (net8.0, depende de Core)
│   ├── LoggerService
│   ├── FileSystemService
│   └── ExcelExporter      (ClosedXML)
│
├── Inventor/        Inventor.csproj        (net8.0-windows, depende de Core)
│   │                HintPath: C:\Program Files\Autodesk\Inventor 2027\Bin\Public
│   │                Assemblies\Autodesk.Inventor.Interop.dll (hardcodeado por máquina,
│   │                ver §10 — antes E:\Inventor 2027\..., corregido 2026-07-03 noche)
│   ├── InventorConnector       (Activator.CreateInstance + ProgID; arranca InventorDialogWatcher)
│   ├── InventorDialogWatcher   (sondea ventanas nativas cada 400ms; pulsa OK/Cancelar)
│   ├── InventorJobRunner       (RunResilient: relanza Inventor si muere y reintenta el job en
│   │                            la misma sesión si falla con Inventor vivo, ver §7)
│   ├── AssemblyReader          (recorre árbol .iam; ApplyBoundingBox guarda posiciones 3D;
│   │                            ReadAssemblyTree: pasada única, sin reabrir documentos, ver §3.3)
│   ├── IPartReader / PartReader
│   ├── DrawingLayoutHelpers    (layout/escala/geometría de hoja, compartido, ver §3.0 —
│   │                            incluye ChooseSheetSizeAndScale/BuildViews compartidos)
│   ├── DrawingCreator          (plano de conjunto: isométricas + globos + listado, ver §3.1)
│   ├── PartDrawingBuilder      (plano de pieza: vistas + Retrieve Dimensions, ver §3.2)
│   ├── StructureDrawingBuilder (plano de estructura: vistas + cotas de posición, ver §3.3)
│   └── DrawingExporter         (PDF vía translator add-in, DWG nativo — implementado pero no
│                                invocado desde Program.cs/MainWindow.xaml.cs, ver §6)
│
├── App/             App.csproj (net8.0-windows, consola)
│   └── Program.cs   Lee → clasifica → Excel → detecta estructuras → numera → plano de
│                     conjunto → por estructura: plano acotado + planos de sus piezas →
│                     piezas sueltas restantes
│
└── Desktop/         Desktop.csproj (net8.0-windows, WPF)
    ├── MainWindow.xaml(.cs)  Botones "Analizar con Inventor" y "Generar planos" (misma
    │                         orquestación de 3 niveles que Program.cs)
    ├── InventorThread        Cola de trabajo en un único hilo dedicado (COM)
    ├── UiLoggerService
    └── SelectedInventorFile
```

**Eliminado el 2026-07-02**: todo `src/Core/Analysis/` (`StructuralAnalyzer`,
`ConstructionAnalyzer`, `DimensionPlanner`, `CoverageChecker`, `DimensionPlan` y tipos
asociados — 15 ficheros). Ese pipeline de 5 capas inferían qué cotas poner en el plano de
conjunto a partir de la geometría; con el nuevo enfoque el conjunto no lleva cotas (solo
globos) y cada pieza se acota con sus propias Model Dimensions, así que el pipeline quedó sin
ningún llamador. Igual suerte corrió, dentro de `DrawingCreator.cs`, todo el bloque de
detección de cotas por clústeres de aristas (`AddGeneralDimensions`,
`AddClusterDimensions`, `AddPlanDrivenDimensions`, `PlanContainsSpan`,
`AddDistinctEdgeDimensionsAcrossViews`, `TryAddOverallDimension`, etc.).

## 3.0 `DrawingLayoutHelpers` — infraestructura compartida

Clase estática interna en `src/Inventor/`, sin estado, usada tanto por `DrawingCreator` (plano
de conjunto) como por `PartDrawingBuilder` (plano de pieza). Contiene todo lo que **no** es
específico de acotar ni de si el documento es un ensamblaje o una pieza:

- `ComputeGridLayout` / `GridLayout` / `AllViews` / `ViewSpec`: disposición de 4 columnas
  (Frontal | Lateral | Trasera | Isométrica) + 1 fila inferior (Superior), igual que el plano
  general antiguo — ahora reutilizada para el plano de cada pieza.
- `ComputeScale`: escala a partir del bbox completo de la pieza/ensamblaje y el hueco
  disponible.
- `AdjustScalesToFit`: reduce la escala de vistas que desbordan su celda o se solapan entre sí
  (ver lecciones §5).
- `ViewsOverlap`, `SuppressUnresolvedReferences`, `ResolveTemplatePath`.
- `TryFindNonCollidingTextPoint` / `FindNonCollidingTextPoint`: colocación de texto en filas
  escalonadas evitando colisiones — reutilizado para reordenar cotas recuperadas
  (`PartDrawingBuilder`) y para colocar globos (`DrawingCreator`).

## 3.0.1 Capa de utilidades COM (Fase A del refactor, 33ª tanda)

Cuatro clases estáticas internas en `src/Inventor/` que aíslan el **"cómo" atómico** de leer y
medir geometría de Inventor — no deciden nada, solo convierten COM en tipos del dominio
(`LayoutBox`) o en aritmética pura, con las lecturas que pueden fallar blindadas. Nacen de la
Fase A del `PLAN_REFACTOR.md` (separar el "qué" del "cómo") absorbiendo lo que la 32ª tanda había
dejado en `SheetBoxes` y `DetailViewGeometry` (ambas **eliminadas**):

- `InventorViews` — caja/centro de una vista (`Box`/`TryBox`/`TryCenter`), `NormalizeDir` y la
  regla de salida de rayos `RadialExitDistance` (compartida por el generador de detalles y el
  migrador). El cálculo `(Left, Left+Width, Top−Height, Top)` estaba repetido a mano por todo el
  builder.
- `InventorSheet` — conversión base `Box(Box2d)`, `TryBorder`/`TryTitleBlock` y **`UsableRect`**
  (el rectángulo útil = borde − `OuterMarginCm`, que aparecía copiado en tabla, reajuste final,
  densidad, QA y búsqueda de huecos). El `sheet.Update()` medido sigue en `SheetUpdateMeter`.
- `InventorTables` / `InventorDimensions` — lectores de caja blindados (`TryBox` de tabla,
  `TryTextBox` de cota). Sembradas finas; crecen en la Fase C (creación de cotas, `TablePlan`).

Consumidores migrados: `PartDrawingBuilder`, `DetailDimensionMigrator`, `DrawingLayoutHelpers`,
`DrawingQualityAnalyzer`, `SheetMetalDrawingBuilder`. Refactor **mecánico y de comportamiento
idéntico**: validado con la corrida `20260710_124636`, cuyos 24 scores de QA salen **iguales uno
a uno** a la corrida inmediatamente anterior (E01 72, P010 77, P009 89…) — misma geometría final,
sin excepciones nuevas. Regla que se mantiene: un solo patrón COM, un solo sitio; la capa Inventor
no decide.

## 3.0.2 Snapshot de dominio de la hoja (Fase B del refactor, 33ª tanda — EN CURSO)

Modelo interno que fotografía UNA hoja para dejar de preguntarle lo mismo a Inventor una y otra
vez. Dos partes:

- **Core (sin COM), `src/Core/Snapshot/`:** `SheetSnapshot` = `SheetInfo` (borde, cajetín, cajas de
  tablas) + lista de `ViewInfo` (índice, nombre, `ViewKind`, `Bounds`, escala, curvas) + lista de
  `DimensionInfo` (`DimensionKind`, valor efectivo, caja de texto, origen, anclajes, índice de
  vista propietaria). `CurveInfo` lleva tipo, extremos, centro, radio, si es círculo completo y el
  `EdgeKey` (`TransientKey` de la arista, para emparejar padre↔detalle). `SnapshotQueries` guarda
  las consultas PURAS (hoy `OwnerViewIndex` — vista propietaria de un punto), testeadas en
  `Core.Tests/SheetSnapshotTests.cs`. **Unidades: cm en todo** (nativas de la API y del resto del
  proyecto), ángulos en radianes — nada de mm, para no convertir en cada frontera.
- **Inventor, `src/Inventor/SnapshotReader.cs`:** lee la hoja de UNA pasada (vistas, cotas, curvas,
  borde/cajetín/tablas) y llena el snapshot reusando las utilidades de la Fase A; toda lectura COM
  blindada. `Read(sheet, includeCurves:false)` omite el escaneo de curvas (lo caro) cuando no hace
  falta. `LogValidation` reléé COM de forma independiente y compara (cajas/escala de vista, nº y
  valor de cotas, borde) — la validación que pide el plan.

Estado: **sonda READ-ONLY** cableada en `PartDrawingBuilder.Build` (antes de guardar) que registra
`[SnapshotReader] Validación snapshot: … snapshot ≡ COM (0 discrepancias).` — no modifica el plano,
por eso los scores no cambian. **Validado en corrida `20260710_131111`: las 21 piezas dan 0
discrepancias y los 24 scores de QA quedan idénticos a la corrida anterior** (el reader es fiel y la
sonda no perturba el plano). Siguiente paso: mover consumidores (detección de clústeres, QA, layout)
a razonar sobre el snapshot en vez de sobre `DrawingView`/`DrawingCurve`, un consumidor por vez;
cuando el snapshot alimente al pipeline, la sonda temporal se retira.

Nota operativa: la corrida siguió mostrando el intermitente `No se pudo cerrar el documento de
origen: El servidor RPC no está disponible` — es el síntoma de presión RPC ya conocido (§5),
defensivo (se registra y se sigue), presente en el historial desde el 2026-07-06 y ajeno al
snapshot; sin efecto en la salida (scores idénticos).

**Primeros consumidores migrados a `CurveInfo`/snapshot (pendiente de corrida):** el escaneo COM de
`view.DrawingCurves` se aísla en `SnapshotReader.ReadViewCurves(view)` → `IReadOnlyList<CurveInfo>`
(mismo límite 4000, misma cascada de radio, mismo orden que el escaneo directo). Sobre él:
(1) `ComputeSheetAnnotationDensity` toma borde/vistas/tablas del snapshot (las cotas siguen del
conjunto de trabajo por su caja); (2) `DetailClusterPlanner.ResolveRadialEntries` construye sus
círculos filtrando `CurveInfo` circulares con centro y radio; (3) `DrawingQualityAnalyzer.AnalyzeCoverage`
recorre `CurveInfo` (circular + `EdgeKey`) en vez de `DrawingCurve`. Migración mecánica de
comportamiento idéntico, **validada en la corrida `20260710_133331`** (DLL con los cambios
verificado por símbolo): 24 scores idénticos, 4 detalles / 4 clústeres idénticos,
`cobertura_agujeros_pct` idéntico pieza a pieza, 21 piezas `snapshot ≡ COM`, 0 errores. Aún operan
por-vista (una lectura de curvas por llamada); compartir un único snapshot por vuelta de escalada
para AHORRAR llamadas COM es trabajo de la Fase E (perf con datos), no de aquí.

**Lado de LECTURA de la Fase B — VALIDADO en corrida `20260710_135317` (34ª tanda):** DLL de la
app verificado por marcador (`CurveObstacles` en Core.dll 13:51); **24 scores de QA idénticos 1:1**
a `_133331`; **21/21 piezas `snapshot ≡ COM (0 discrepancias)`**; 0 errores y 0 caídas RPC. La
Fase B (lado de lectura) queda CERRADA; la sonda temporal de validación se retira (2 corridas
limpias; ahorra una lectura+relectura de hoja por pieza).

**Dato de PERF completo (prerrequisito Fase E, corrida `_135317`):** en pieza típica (1 vuelta,
P013: escalada 1799 ms) el reparto es **`vistas` ~640 ms (35 %) + `pipeline` ~510 ms (28 %) +
residuo optimizador/QA/obstáculos/orden ~650 ms (36 %)** — NO hay dominante único; optimizar solo
uno da como mucho ~⅓. En la pieza patológica (P010: 26,8 s, 3 vueltas) domina `detalles`
(8432 ms×3 — creación/migración de detalles, incluye AddDetailView + búsqueda de hueco). Piezas
multi-vuelta pagan `vistas` ~650 ms POR VUELTA (P009/P015/P019: ~1900 ms×3) → la idea
"crear vistas una vez y reescalar" ahorraría `vistas`×(n−1) solo en multi-vuelta. Decisión Fase E
pospuesta a después de la Fase C (el refactor puede cambiar el perfil de `detalles`).

**Lado de LECTURA de la Fase B completado (detalle técnico):** `ReadViewObstacles` (los
obstáculos de vista que usan el optimizador y el QA) también escanea `CurveInfo` y construye sus
segmentos con `Core/Snapshot/CurveObstacles.cs` — construcción **pura y testeada** (recta → 1
segmento; círculo/arco → polilínea con radio EN PAPEL = distancia centro→punto; elipse/spline →
aproximación gruesa). Para ello `CurveInfo` pasó a tener sus cuatro puntos NULLABLES (Start/End/Mid/
Center) y se le añadió `Mid`: los obstáculos distinguen "no hay punto" de "(0,0)". Los rects de vista
del planner (`ResolveAngular/LinearEntries`, `CollectDenseClusters`, `ExpandFenceForDensity`) pasan a
`InventorViews.Box`. **Frontera con la Fase C (deliberada):** lo que aún lee `DrawingCurve` directo
necesita el objeto COM VIVO para ESCRIBIR y por eso es Fase C — generación de cotas
(`AddMissingRadialDimensions`/`CollectRadialCandidates`, contorno) y el ejecutor de detalle
(`DetailDimensionMigrator`, `DetailAnchorResolver`). El lado de LECTURA de layout/QA/detección
(densidad, detección, cobertura, obstáculos) ya razona sobre el snapshot. Los builders de conjunto y
estructuras quedan fuera de este alcance.

## 3.1 Plano de conjunto (`DrawingCreator.CreateAssemblyOverviewDrawing`)

- Hoja **A0** fija.
- **4 vistas isométricas** en grid 2×2 (`ComputeIsoGridLayout`, propio de `DrawingCreator`):
  `kIsoTopRight/TopLeft/BottomRight/BottomLeft`, todas `kShadedDrawingViewStyle`. Ninguna
  lleva cotas.
- **Listado de piezas** (`AddPartsListTable`, `CustomTable`): mismas columnas que antes
  (Descripción, Material, Largo, Ancho, e, Nº pieza, Cantidad, Masa) + una nueva primera
  columna **"Ref."** = `InventorComponentInfo.ReferenceNumber`.
- **Globos de referencia** (`AddReferenceBalloons`), ahora **uno por estructura**, no por
  pieza — `job.PartsList` en el job de conjunto pasa a ser `structures.Select(s => s.Info)`
  (ver §3.3; `StructureInfo.Info` es el `InventorComponentInfo` de la estructura, sincronizado
  con `StructureInfo.ReferenceNumber` por `PartNumberer`), no las 127 piezas. Cadena de
  fallback por estructura:
  1. Busca una arista/cara de **alguna pieza hoja perteneciente a esa estructura** (no de la
     estructura en sí — un subensamblaje no tiene aristas propias dibujables) visible en alguna
     de las 4 isométricas. `GetMemberPaths(part, occurrence)`: si la ocurrencia es de un
     `AssemblyDocument`, recorre recursivamente sus hijos y devuelve el conjunto de rutas de
     todas sus piezas hoja; `FindOwnedCurve` acepta ahora ese conjunto (antes comparaba una
     única ruta exacta). Con la arista encontrada crea un **globo nativo real**
     (`Sheet.Balloons.Add`) con la única combinación de parámetros que Inventor acepta (ver §4
     y §5 — costó una ronda de depuración en vivo).
  2. Si no hay geometría propia visible, `Balloons.Add` no es viable (exige un
     `GeometryIntent` real): se proyecta el centro del bbox de la estructura sobre la vista con
     `DrawingView.ModelToSheetSpace` y se coloca ahí una **nota de texto** con el número
     (`GeneralNotes.AddFitted`), no un `Balloon` nativo — visualmente similar pero sin leader
     asociado a BOM.
  3. Si ni eso cae dentro del recuadro de ninguna de las 4 vistas, la estructura no recibe marca
     en la isométrica: sigue siendo localizable por su carpeta `Estructuras/{NN}_{Nombre}/`.
  - El número mostrado se **fuerza siempre** a `ReferenceNumber` de la estructura: en los
    globos nativos vía `BalloonValueSet.Static = true` + `.OverrideValue`; en las notas de
    texto, directamente es el texto de la nota. Así coincide con el nombre de la carpeta de esa
    estructura (no se deja que Inventor use su numeración de BOM interna).

## 3.2 Plano de pieza (`PartDrawingBuilder`)

Clase separada de `DrawingCreator` porque distintos tipos de pieza (chapa plegada, soldadura,
mecanizado, torneado) previsiblemente necesitarán variantes de este flujo más adelante. Por
ahora es una única clase con 5 pasos:

1. **`ChooseSheetSizeAndScale`**: prueba tamaños **A3→A0** en orden creciente (antes empezaba
   en A4 — A4 se quedaba corta para 5 vistas + márgenes de cota, y `AdjustScalesToFit` acababa
   encogiendo la vista nada más crearse; ver §5), fijando `sheet.Size` y leyendo el
   `Border.RangeBox` **real** de cada uno (nada de fórmulas propias de dimensiones de hoja).
   Calcula la escala ortogonal bruta con `ComputeScale` (bbox completo, con `FillFraction` 0,90
   — deja un 10 % de holgura, antes 0,98 dejaba la vista pegada al borde de su celda) y la
   redondea hacia abajo a la escala normalizada de dibujo técnico más próxima (`StandardScales`:
   1:200 … 10:1). Se queda con el primer tamaño cuya escala normalizada siga siendo legible
   (≥ 1:200), o con A0 como mejor esfuerzo.
2. **`BuildViews`**: las mismas 5 vistas de siempre (Frontal/Lateral/Trasera/Isométrica/
   Superior) vía `DrawingLayoutHelpers.AllViews` + `ComputeGridLayout` + `AdjustScalesToFit`.
3. **`RetrieveDimensions`**: por cada vista ortogonal, `sheet.DrawingDimensions
   .GeneralDimensions.Retrieve(view, Type.Missing)` — el comando nativo "Retrieve Dimensions"
   de Inventor. Trae las **Model Dimensions** (cotas de boceto/feature que ya controlan la
   geometría), no los User Parameters sueltos: un parámetro no ligado a ninguna cota de modelo
   no aparece, correctamente. Ahora devuelve `(GeneralDimension, DrawingView)` — hace falta
   saber de qué vista vino cada una para el siguiente paso.
4. **`DeduplicateAcrossViews`** (nuevo): la misma cota de modelo puede salir recuperada en más
   de una vista (p.ej. una arista visible tanto en Frontal como en Trasera). Se agrupan por la
   **arista real de modelo** a la que está anclada cada cota lineal (`Edge.TransientKey` de sus
   dos extremos vía `LinearGeneralDimension.IntentOne/IntentTwo.Geometry`, + el valor) y de cada
   grupo con más de una cota se conserva solo la de la vista "mejor" según `ViewPriority`
   (`Frontal > Lateral > Superior > Trasera` — Trasera es espejo de Frontal, la menos
   informativa), borrando el resto (`GeneralDimension.Delete()`). Cotas no lineales (radio,
   diámetro, ángulo) o cuya geometría no se puede determinar no participan en la deduplicación
   — mejor conservarlas de más que borrar algo por error.
5. **`AutoArrangeDimensions`** (reescrito 2026-07-06 como optimizador, ver la entrada de esa
   fecha): postprocesado — Retrieve Dimensions es el origen de datos, no el resultado final
   (puede dejar texto solapado, fuera de hoja o encima de una vista). Delega en
   `Core/Layout/DimensionLayoutOptimizer` (aritmética pura, sin COM): cada cota tiene como
   candidatas su posición original + desplazamientos escalonados (`DimensionOffsetStepCm` ×
   1..`MaxStaggerAttempts`, ambos sentidos, eje natural perpendicular al texto y eje
   secundario con recargo), cada candidata se puntúa con costes —
   1. **Fuera del borde de hoja** (10000) — `sheet.Border.RangeBox` reducido por `OuterMarginCm`.
   2. **Invadir una vista** (4000 por vista) — mismo rectángulo `Left/Top/Width/Height` que
      `DrawingLayoutHelpers.ViewsOverlap`, con separación `MinDimensionTextSpacingCm`.
   3. **Solapar otra cota** (2000 por pareja) — separación exigida 2×`MinDimensionTextSpacingCm`
      (equivale a inflar ambas cajas, mismo criterio que la versión anterior).
   4. **Alejarse del elemento acotado** (12/cm de desplazamiento + 25 fijo si es por el eje
      secundario) — aproxima "leader largo / mala legibilidad".

   — y un descenso coordinado (ICM) busca la combinación de coste total mínimo: mientras el
   coste mejore, se reasigna cada cota a su mejor candidata dadas las demás (las ya colocadas
   pueden recolocarse para hacer hueco — el greedy anterior no podía). Determinista y monótono
   decreciente; converge en 2-3 pasadas (tope `MaxPasses` 20). Todo el bucle corre en memoria;
   `Text.Origin` se escribe una única vez por cota movida (restricción crítica de §5). El log
   imprime `coste inicial → final, pasadas, N movidas`. **No** elimina ni oculta cotas —
   ocultar redundantes (p.ej. una cota total ya implícita en una cadena) queda pendiente como
   mejora futura si al probar contra piezas reales se ve ruido significativo.

## 3.3 Estructuras: `AssemblyTree`, `StructureInfo` y `StructureDrawingBuilder`

**Lectura en una única pasada** (`AssemblyReader.ReadAssemblyTree`): sustituye al primer diseño
(`ReadTopLevelStructures` + un `ReadAssembly` extra por cada estructura, reabriendo documentos
ya recorridos — señalado como ineficiente y corregido en la misma sesión). Ahora un único
recorrido recursivo desde el `.iam` raíz construye a la vez:
- `AllParts`: el listado plano de piezas únicas (igual que `ReadAssembly` de siempre).
- `Structures`: la agrupación por subensamblaje de primer nivel, **sin volver a llamar a
  `Documents.Open`** — los subensamblajes ya están resueltos en memoria como parte del mismo
  árbol COM, así que agruparlos es solo pasar un diccionario "de la estructura actual" hacia
  abajo en la misma recursión (`ReadOccurrenceRecursive(occurrence, allParts, structureScope)`).
  Las instancias de `InventorComponentInfo` de `StructureInfo.Parts` son las **mismas** que las
  de `AllParts` (no copias) — clasificar `AllParts` una vez (`ComponentClassifier`) ya se
  refleja automáticamente en cada estructura.
- Deduplicación de estructuras repetidas: si el mismo fichero de subensamblaje aparece más de
  una vez como ocurrencia de primer nivel (p.ej. dos piezas simétricas), solo se procesa la
  primera — `seenStructurePaths`. **Se detectó y corrigió un bug real** en la primera versión:
  sin esta deduplicación, "estructuras detectadas" pasó de 7/12 a 7/79 (cada tornillería
  repetida contaba una vez por cada una de sus ~10-30 instancias).

**`StructureInfo`** (`Core/Model/StructureInfo.cs`): identidad propia, no un
`InventorComponentInfo` reutilizado con doble sentido — `Name`, `FullPath`,
`ReferenceNumber` (número de globo, 1..N estructuras), `Info` (bbox/descripción de la
estructura), `Parts` (piezas únicas recursivas, sin incluir la estructura en sí),
`IsRecognizedStructure` (`Parts.Any(p => p.GenerateDrawing)` — así las tornillerías, que solo
contienen piezas comerciales, quedan excluidas sin listarlas por nombre). `PartNumberer` tiene
una sobrecarga para `IReadOnlyList<StructureInfo>` que numera y sincroniza `ReferenceNumber`
en `Info` a la vez (es `Info` lo que consume `DrawingCreator` para los globos).

**Numeración de ficheros de pieza dentro de una estructura**: `{estructura:D2}.{pieza:D2}_
{nombre}` (p.ej. `01.03_Placa union soporte 01.idw`) — la numeración de pieza es **local a su
estructura** (se reinicia en cada una), así que el prefijo de estructura es necesario para que
el nombre de fichero siga siendo inequívoco si se saca de su carpeta `Estructuras/*/Piezas/`.
Las piezas sueltas (fuera de cualquier estructura) mantienen el `{pieza:D2}_{nombre}` simple de
antes, en `Piezas/` de nivel raíz.

**`StructureDrawingBuilder`**: mismo patrón que `PartDrawingBuilder` (`ChooseSheetSizeAndScale`
+ `BuildViews`, compartidos en `DrawingLayoutHelpers`), pero en vez de `RetrieveDimensions`
llama a **`AddPositionDimensions`** — rediseñada tras revisión para partir de **datos, no de
detección geométrica en el papel**:
1. Lee el bbox real (`occurrence.RangeBox`) de cada ocurrencia **hija directa** de la
   estructura (sin recursión — subestructuras internas cuentan como un único bloque).
2. Por cada eje (X, Y, Z): funde centros casi idénticos (piezas alineadas, tolerancia 1 cm),
   encadena tramos consecutivos entre piezas vecinas y añade el total de envolvente como último
   tramo (mayor longitud → acaba en la fila exterior al ordenarse por longitud ascendente al
   colocar).
3. Reparte los tramos de cada eje en **round-robin por punto medio** entre las vistas que
   pueden mostrarlo (X → Frontal/Superior, Y → solo Lateral, Z → Frontal/Lateral) — cada tramo
   va a UNA sola vista, nunca a varias.
4. Para cada tramo ya asignado a una vista: convierte la posición de modelo a papel (mismo
   mapeo que usaba el `AddPlanDrivenDimensions` eliminado esta sesión: `paperPos = viewCenter +
   sign×(modelPos − centroEstructura)×escala`), busca la arista visible más cercana a cada
   extremo dentro de un radio de búsqueda, y coloca la cota si encuentra ambas.
5. **Deduplicación global** (`dimensionedModelKeys`, una única `HashSet<(eje, pos1, pos2)>`
   compartida entre las tres llamadas de eje y las cuatro vistas): el primer tramo que se
   coloca en una vista "gana" — garantiza que ningún tramo se dibuje dos veces en vistas
   distintas (a diferencia del `AddClusterDimensions` original, que hacía dedup por posición de
   *papel*, no de *modelo*, así que no protegía de verdad entre vistas con orígenes distintos).
6. Filas escalonadas (`levelSpans`, igual que `AddPlanDrivenDimensions`) evitan que dos cotas se
   solapen dentro de la misma vista.

Sustituye al primer diseño (`AddClusterDimensions` puro, detección de clústeres de aristas en
el papel sin saber a qué pieza pertenecía cada una) — ese seguía sin resolver "reparto entre
vistas sin duplicar" de forma fiable, y no usaba la posición real de cada pieza como fuente.

## 4. API de Inventor: firmas (reflexión) y semántica real (prueba en vivo)

Antes de escribir las llamadas COM más inciertas, se inspeccionó directamente
`E:\Inventor 2027\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll` por reflexión de .NET
(sin necesidad de tener Inventor abierto) para obtener las firmas reales en vez de adivinarlas.
Esto dio tipos/orden/parámetros opcionales correctos — compiló a la primera — pero **no** dijo
qué combinaciones de valores acepta cada método en tiempo de ejecución; eso solo lo dice
Inventor al ejecutarlo. `Balloons.Add` fue el caso claro: la firma por reflexión era correcta,
pero la primera implementación (con esa firma) fallaba con E_INVALIDARG en el 100% de las
piezas al ejecutar contra el ensamblaje real. Se aisló la causa con un miniproyecto de consola
descartable (`BalloonTest`, fuera del repo) que abría una pieza pequeña y probaba variantes de
la llamada en segundos en vez de esperar la tubería completa (127 piezas) para cada intento.

| Necesidad | API real (firma) | Semántica real (solo se ve ejecutando) |
|---|---|---|
| Recuperar cotas de modelo | `GeneralDimensions.Retrieve(Object ViewOrSketch, Object DimensionsToRetrieve)` — **no** existe `DrawingView.RetrieveDimensions`. | Confirmado que compila y ejecuta contra vistas reales (pendiente de validar qué trae exactamente, ver §6). |
| Pieza dueña de una arista/cara en vista de ensamblaje | `EdgeProxy.ContainingOccurrence` / `FaceProxy.ContainingOccurrence`. | Confirmado que `DrawingCurve.ModelGeometry` es uno de estos proxies en vista de ensamblaje real. |
| Proyectar punto 3D de modelo a 2D de hoja | `DrawingView.ModelToSheetSpace(Point ModelCoordinate) : Point2d`. | Funciona tal cual. |
| Mover/leer el texto de una cota ya colocada | `GeneralDimension.Text` → `DimensionText.Origin` (settable), `DimensionText.RangeBox`. | Sin validar aún contra piezas reales (ver §6). |
| **Crear un globo** | `Sheet.Balloons.Add(ObjectCollection LeaderPoints, Object? VirtualComponent, Object? Level, Object? NumberingScheme, Object? BalloonStyle, Object? Layer)`. | **`LeaderPoints` debe contener EXCLUSIVAMENTE un único `GeometryIntent`** (nunca un segundo punto de posición, nunca un `Point2d` suelto) **y `VirtualComponent` debe ir `Type.Missing`** (pasar la ocurrencia ahí da E_INVALIDARG). Con 2 puntos en `LeaderPoints`, cualquier combinación de los demás parámetros da E_INVALIDARG. Con 1 solo `GeometryIntent` pero de una arista que NO pertenece a la ocurrencia esperada, da E_FAIL en vez de E_INVALIDARG (síntoma útil: indica que ya pasó la validación de argumentos y falló en la resolución de a qué pieza pertenece). Inventor infiere solo la fila de BOM a partir de la geometría intencionada — no hace falta (ni funciona) pasarle la ocurrencia. |
| Forzar el número mostrado en un globo | `BalloonValueSets[1].OverrideValue = "texto"` (crear la entrada con `.Add(occurrence)` si `Count == 0` — normalmente ya viene creada sola). | **Hace falta además `BalloonValueSet.Static = true`** — sin eso, `.Value` sigue mostrando el ítem de BOM calculado en vez del override (probado con y sin `Update()` del documento). |
| Mover un globo ya creado | `Balloon.Position = Point2d` (settable). | Funciona tal cual, después de `Balloons.Add`. |
| Nota de texto suelta en la hoja | `Sheet.DrawingNotes.GeneralNotes.AddFitted(Point2d, String, Object? TextStyle)`. | Funciona tal cual. |
| Comando de UI "Auto Balloon" | `CommandManager.ControlDefinitions["DrawingBalloonAllCmd"].Execute2(true)`. | **Abre un diálogo modal interactivo** ("Select View Set" + OK) — no sirve para automatización headless aunque se llame síncrono; descartado a favor de `Balloons.Add` directo. |

**Técnica reutilizable para la firma**: cargar el interop por reflexión antes de escribir código:

```powershell
$asm = [Reflection.Assembly]::LoadFrom("E:\Inventor 2027\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll")
$asm.GetType("Inventor.NombreDelTipo").GetMethods() | ForEach-Object { ... }
```

**Técnica reutilizable para la semántica**: si una llamada compila pero falla en tiempo de
ejecución (E_INVALIDARG/E_FAIL) y no hay forma de saber por qué solo con la firma, no iterar
sobre la tubería completa (lenta: cada intento fallido puede tardar 10-15 s y hay que repetirlo
por cada pieza/vista). En su lugar, crear un miniproyecto de consola aparte que:
1. Referencie el interop real (y opcionalmente el proyecto `Inventor.csproj` para reutilizar
   `InventorConnector`, que ya trae el `InventorDialogWatcher` puesto en marcha).
2. Abra un documento pequeño una sola vez.
3. Pruebe variantes de la llamada en el mismo proceso, imprimiendo `[OK]`/`[FAIL]` con el
   mensaje de excepción de cada una.

Así cada ronda de "cambiar un parámetro y volver a probar" cuesta segundos, no minutos.

## 5. Lecciones acumuladas (no repetir)

- **`AddProjectedView` no acepta nombre como 4º parámetro** — fijar con `view.Name` después.
- **Formato nativo depende de la instalación** — en este equipo es `.dwg`; `.idw` falla con E_FAIL.
- **No era un problema de hilos** — `InventorThread` se mantiene como buena práctica COM.
- **Referencias rotas tumban `AddBaseView`** con E_INVALIDARG → suprimirlas en memoria antes
  (`SuppressUnresolvedReferences`).
- **`CustomTable` celda a celda cuelga Inventor** con muchas filas → si el listado de piezas
  vuelve a crecer mucho, rellenar con `Contents` en bloque en vez de fila a fila.
- **`kAlignedDimensionType` entre vértices a distinta profundidad** da diagonal sin sentido →
  usar siempre `kHorizontal/kVerticalDimensionType`.
- **No toda recta visible es arista real** — siluetas de caras curvas también proyectan.
  Filtrar con `curve.ModelGeometry is Edge` y `Edge.GeometryType == kLineSegmentCurve` si se
  vuelve a necesitar detección geométrica de aristas.
- **`kFlatPatternViewOrientation` no existe** en Inventor 2027 → usar `ModelViewName: "Flat Pattern"`.
- **Rendimiento COM muy variable** (7–248 s en la misma operación). Cerrar procesos `Inventor.exe`
  sobrantes entre pruebas.
- **`occurrence.RangeBox` devuelve coordenadas absolutas de mundo**, no solo dimensiones —
  se guarda todo vía `ApplyBoundingBox` en `AssemblyReader`.
- **`AdjustScalesToFit` con margen extra en la detección de celdas** hacía que vistas que no
  solapaban se encogiesen; y `ViewsOverlapWithMargin` detectaba pares "cercanos" pero el
  overlap interno era 0 → se usa `ViewsOverlap()` directo sin margen (así quedó, en
  `DrawingLayoutHelpers`).
- **`DrawingView.RetrieveDimensions` no existe** — el método real está en
  `GeneralDimensions.Retrieve(ViewOrSketch, DimensionsToRetrieve)`. Confirmado por reflexión
  antes de escribir código, ver §4.
- **`Balloons.Add` con `VirtualComponent = ocurrencia` y 2 puntos en `LeaderPoints` falla
  siempre con E_INVALIDARG**, sin importar qué combinación se pruebe en los demás parámetros
  (probadas 10 variantes distintas, todas fallaron igual). La combinación que sí funciona es
  la opuesta a la intuitiva: `LeaderPoints` con **un único** `GeometryIntent` y
  `VirtualComponent = Type.Missing` — Inventor deduce la fila de BOM de la propia geometría
  intencionada. Ver tabla completa en §4.
- **`Balloons.Add` además exige que la hoja tenga ya un `PartsList` nativo**, aunque no se use
  `VirtualComponent` ni se muestre ninguna tabla: la misma llamada, con y sin un `PartsList`
  previo en la hoja, solo funciona con él presente (comprobado con y sin, en el mismo proceso).
  `DrawingCreator.EnsurePartsListForBalloons` crea uno con `sheet.PartsLists.Add(view, point,
  PartsListLevelEnum.kPartsOnly)` — `kPartsOnly` para que cada pieza única de cualquier nivel
  de anidamiento tenga su propia fila (el nivel por defecto, "Structured", colapsa cada
  subensamblaje de primer nivel en una sola fila) — y lo coloca bien fuera del borde imprimible
  (`border.MaxPoint + 200cm`) para que no aparezca en el plano ni al exportar a PDF. Es un
  objeto puramente interno: no tiene relación con `AddPartsListTable` (el listado visible,
  desactivado por ahora) ni con el recuento de 127 piezas únicas de `AssemblyReader` — solo
  existe para que el mecanismo de globos tenga un BOM al que engancharse.
- **`DrawingCurve.StartPoint` puede devolver `null`** para curvas sin un "inicio" bien definido
  (arcos/círculos de perfiles redondos en proyección isométrica) — pasó desapercibido porque no
  lanza excepción, simplemente da `null`, y usarlo luego sin comprobar (`anchorPoint.X`) tira un
  `NullReferenceException` de .NET (no un `COMException`) más adelante, en un punto del código
  que parece no tener relación. Cualquier valor devuelto por una propiedad COM que en teoría
  siempre "debería" tener un objeto puede venir nulo — comprobar antes de usarlo.
- **`BalloonValueSet.OverrideValue` no se refleja en `.Value` sin `Static = true`** — se probó
  también forzando `drawingDocument.Update()` y tampoco bastaba; hace falta marcar el value set
  como estático.
- **El comando de UI "Auto Balloon" (`DrawingBalloonAllCmd`) abre un diálogo modal** aunque se
  ejecute vía `ControlDefinition.Execute2(true)` desde código — no es apto para automatización
  headless. Si aparece inesperadamente un diálogo de Inventor bloqueando la sesión, cerrarlo
  con el mismo patrón de `InventorDialogWatcher` (EnumWindows + EnumChildWindows +
  `SendMessage(BM_CLICK)` sobre el botón "Cancel"/"OK") antes de seguir.
- **`InventorDialogWatcher` comparaba las palabras clave solo contra el título de la ventana**
  (p. ej. "Autodesk Inventor Professional"), pero el texto distintivo de diálogos como el aviso
  de "Software Graphics Mode has been activated..." está en un control hijo (la etiqueta del
  mensaje), no en el título → nunca coincidía y el diálogo se quedaba bloqueando la
  automatización indefinidamente. Corregido: ahora concatena título + texto de todos los
  descendientes (`EnumChildWindows` recursivo) antes de buscar las palabras clave.
- **Cuando una llamada COM falla en tiempo de ejecución sin pista clara del porqué, no depurar
  dentro de la tubería completa** (cada intento fallido de `Balloons.Add` tardaba 10-15 s × 127
  piezas × 4 vistas = horas). Aislar en un miniproyecto de consola descartable que abre un
  documento pequeño una vez y prueba variantes en el mismo proceso — ver técnica en §4.
- **No reabrir documentos ya recorridos**: la primera versión de la detección de estructuras
  llamaba a `ReadAssembly` una vez por el árbol completo y luego otra vez por cada
  subensamblaje de primer nivel (`Documents.Open` repetido sobre documentos que ya estaban
  resueltos en memoria como parte del mismo árbol COM). Corregido con `ReadAssemblyTree`: una
  única recursión que construye a la vez el listado plano y la agrupación por estructura,
  pasando un diccionario "de la estructura actual" hacia abajo en la misma llamada recursiva.
- **Deduplicar por ruta de fichero, no solo por ocurrencia, al agrupar "de primer nivel"**: sin
  deduplicar, una estructura repetida como varias ocurrencias (o una tornillería con ~10-30
  instancias) se procesaba una vez por cada instancia — "estructuras detectadas" pasó de 7/12 a
  7/79 hasta añadir `seenStructurePaths` (mismo tipo de bug, en un sitio distinto, que ya había
  aparecido con `occurrenceByPath`/`CollectOccurrences` en la ronda de globos: en el árbol de
  Inventor, "ocurrencia" y "fichero único" son cosas distintas — Quantity puede ser > 1).
- **La deduplicación de cotas por posición de *papel* no protege de verdad entre vistas
  distintas** (`ModelPositionKey` original dividía la posición de papel por la escala, pero no
  restaba el centro de cada vista — dos vistas con orígenes distintos casi nunca coinciden en
  esa clave aunque acoten el mismo tramo de modelo). Para deduplicar de verdad entre vistas hay
  que comparar en **espacio de modelo** (la posición real de la pieza), no en espacio de papel
  — así quedó `AddPositionDimensions` de `StructureDrawingBuilder` (§3.3).
- **`GenerateDrawing` debe excluir explícitamente los ensamblajes, no solo lo comercial** — un
  subensamblaje anidado dentro de una estructura (p.ej. un `Frame ....iam` de Frame Generator,
  que Inventor inserta como pieza auxiliar dentro de estructuras soldadas) pasaba el filtro
  `Type is not (Commercial or StandardPart)` igual que una pieza real, y `CreatePartDrawing`
  intentaba dibujarlo como si fuera una única pieza: `RetrieveDimensions` sobre un ensamblaje
  completo trae las cotas de **todo su árbol interno** (614 cotas de golpe en el caso real, ver
  §6), ninguna de las cuales corresponde a "una pieza". Corregido en las tres llamadas que fijan
  `GenerateDrawing` (`Program.cs`, `MainWindow.xaml.cs` ×2): `!component.IsAssembly && ...`.
- **`Retrieve Dimensions` llamado vista a vista puede traer la misma cota más de una vez** — no
  hay garantía de que Inventor "consuma"/marque como usada una cota de modelo tras recuperarla
  en una vista; llamar a `Retrieve` en las 4 vistas ortogonales por separado puede devolver la
  misma cota en dos o más de ellas. Como el `GeneralDimension` resultante de cada llamada es un
  objeto de anotación NUEVO (no una referencia compartida), no sirve comparar por identidad del
  propio objeto — hay que comparar por la **arista de modelo** a la que está anclado
  (`IntentOne/IntentTwo.Geometry as Edge` → `Edge.TransientKey`, patrón ya usado en el código
  eliminado `AddDistinctEdgeDimensionsAcrossViews`) y borrar (`.Delete()`) los duplicados,
  quedándose con el de la vista preferida.
- **"Que no se solapen" no es lo mismo que "que tengan separación"** — el primer
  `AutoArrangeDimensions` solo movía el texto si las cajas llegaban a tocarse
  (`BoxesOverlap` sin margen), lo que podía dejar dos cotas visualmente pegadas aunque
  técnicamente no solaparan. Se infla la comparación por `MinDimensionTextSpacingCm` a cada
  lado para exigir una separación mínima real, no solo ausencia de solape.
- **Evitar solape entre cotas no evita que una cota quede fuera de hoja o encima de una
  vista** — son tres restricciones independientes. `DrawingView` expone `Left`/`Top`/`Width`/
  `Height` en espacio de hoja de forma nativa (el mismo par de propiedades que ya usaba
  `DrawingLayoutHelpers.ViewsOverlap` para vistas entre sí), así que construir el rectángulo de
  cada vista y comprobar solape contra `Text.RangeBox` no requiere geometría COM adicional
  (`Box2d` no tiene constructor público accesible sin `TransientGeometry.CreateBox2d`, así que
  se comparan directamente los 4 doubles en vez de instanciar un `Box2d` nuevo). El
  reintento de recolocación ahora prueba +/− en cada paso de desplazamiento (antes solo un
  sentido), porque limitar a un único sentido reducía a la mitad las posiciones candidatas justo
  cuando más falta hacía encontrar hueco (cerca de una vista o del borde).
- **`Documents.Open(...)` sin `Close` emparejado es un bug real que hay que corregir de todas
  formas, aunque no fuera la causa de este crash concreto** — los tres builders
  (`PartDrawingBuilder`, `StructureDrawingBuilder`, `DrawingCreator`) solo cerraban el
  **documento de plano** (`drawingDocument.Close`), nunca el **documento de modelo**
  (`modelDocument`) abierto para leer/anotar; `DrawingExporter.OpenDrawing` tampoco cerraba el
  `.idw` que reabría para exportar. Corregido (ver más abajo por qué no bastó). La lección:
  en automatización COM de Inventor con volumen, cada `Documents.Open`/`Documents.Add` debe
  tener su `Close` emparejado explícito, no solo el documento "principal" de cada método.
- **Ojo con confirmar una hipótesis de causa solo porque el fix "parece" sensato — hay que
  volver a reproducir después de aplicarlo** — tras el fix de cierre de documentos de arriba,
  se relanzó la tubería completa dos veces más y **volvió a morir en el mismo punto
  aproximado** (misma pieza casi exacta, mismo ~5 min de ejecución). Eso por sí solo ya
  desmontaba la hipótesis (si fuera acumulación de documentos, con menos documentos abiertos el
  punto de fallo debería haberse movido más adelante, no quedarse igual).
- **Técnica nueva: los volcados de Windows Error Reporting que Inventor genera él mismo al
  morir son la fuente de verdad, no hay que adivinar** — cuando un proceso nativo (no gestionado,
  no capturable con `try/catch` de C#) muere en seco, `%LOCALAPPDATA%\Temp\Inventor*.dmp` +
  ficheros compañeros (`InventorYYYYMMDDHHMMSS.txt`, `InventorYYYYMMDDHHMMSS_data.tmp`,
  `InventorYYYYMMDDHHMMSS.tmp`) contienen un XML (`CERData`) con la excepción real
  (`<Exception code="0xC0000005" text="ACCESS_VIOLATION" address="..." extraInfo="module:...">`,
  con `accessing_null_ptr="true"` cuando aplica) y la **secuencia exacta de comandos/peticiones
  COM** que llevó al crash (`<Commands>`/`<Requests last="..." state="...">` — las últimas ~20
  peticiones antes de morir). Mucho más preciso que inferir desde el log de la aplicación o
  desde `HandleCount`/memoria del proceso (que en este caso no mostraron ninguna fuga: totalmente
  planos hasta morir de golpe, lo que por sí solo ya apuntaba a que no era agotamiento de
  recursos). Diagnóstico: `Exception code="0xC0000005"` en `SM.dll` (motor nativo de Inventor),
  justo tras 20 `DLxMoveDrawingDimTextRequest` seguidas (la petición COM que dispara
  `Text.Origin = ...` dentro de `AutoArrangeDimensions`).
- **Comparar el volcado del crash actual contra volcados de crashes de sesiones anteriores
  descarta o confirma si la causa es una operación concreta** — se compararon los volcados de
  esta sesión con volcados de tres días previos (26/06, 29/06, 30/06 — antes de todos los
  cambios de esta sesión, con código completamente distinto). Cada uno murió en una **operación
  COM distinta** (`DLxViewRequest`, `DLxTableEditRequest`, `DLxMoveDrawingDimTextRequest`) — la
  conclusión no es "mover texto de cota está roto", es que **esta instalación de Inventor 2027
  en este equipo es inestable de forma general bajo automatización COM sostenida**, muy
  probablemente por estar forzada a "Software Graphics Mode" (sin GPU real — el mismo aviso que
  ya se autocierra al arrancar, ver más abajo). El propio perfil de crash de Inventor lo
  corrobora sin necesidad de más pruebas: `session_start_count="28"` pero
  `session_clean_close_count="12"` en los datos embebidos del volcado — menos de la mitad de
  sus arranques históricos han cerrado limpiamente, con o sin nuestra automatización de por
  medio. Un bug nativo dentro de Inventor no es arreglable desde nuestro código; la respuesta
  correcta es hacer la tubería resiliente (detectar la muerte, relanzar, reanudar), no perseguir
  la causa nativa exacta.

## 6. Estado de validación

**Compila** (2026-07-02): `Core`, `Inventor`, `App` y `Desktop` compilan sin errores ni avisos
contra el interop real de Inventor 2027 tras el cambio de enfoque.

**Validado contra Inventor 2027 real, en aislado (2026-07-02, sesión de depuración con
`BalloonTest`)**:
- `Sheet.Balloons.Add` con la combinación correcta (§4) crea un globo real anclado a una arista
  de una ocurrencia concreta, sin error.
- `BalloonValueSet.Static = true` + `.OverrideValue` fuerza el número mostrado.
- `Balloon.Position` reposiciona el globo ya creado.
- `Sheet.PartsLists.Add(view, point)` crea una lista de piezas nativa sin problema (no se usa
  en el flujo actual — se sigue con `CustomTable`/`AddPartsListTable`, pero queda confirmado
  como alternativa viable si hiciera falta más adelante).
- `InventorDialogWatcher` corregido: el diálogo de "Software Graphics Mode" ya se cierra solo.

**Validado contra Inventor 2027 con ensamblajes reales (enfoque anterior, referencia
histórica)**: el layout de 5 vistas, el ajuste de escala y la exportación PDF/DWG ya
funcionaban con el ensamblaje de 127 piezas — esa infraestructura se reutiliza sin cambios de
comportamiento en `DrawingLayoutHelpers`.

**Desactivado temporalmente a petición del usuario (2026-07-02)**: la llamada a
`AddPartsListTable` en `CreateAssemblyOverviewDrawing` está comentada — el plano de conjunto se
genera sin tabla de listado por ahora. El método sigue implementado; solo hay que descomentar
la llamada (3 líneas, ver el propio método) para reactivarlo.

**Validado contra el ensamblaje real de 127 piezas, tubería completa (2026-07-02 madrugada,
tras la reescritura con `ReadAssemblyTree`)**: `--generate` detecta correctamente **7
estructuras de 12** subensamblajes de primer nivel (el mismo número que antes de la reescritura
— confirma que la pasada única + dedup por ruta reproduce el resultado correcto, tras detectar
y corregir en el camino un bug real que las contaba 79 veces por las tornillerías repetidas, ver
§3.3 y §5), genera el plano de conjunto sin errores en la carpeta con marca de tiempo del
`output/` de esta ejecución, y generó el plano acotado + las primeras ~28 piezas de la primera
estructura sin errores con el nuevo `AddPositionDimensions` basado en posición real — **hasta
que se detectó el bug de `Frame ...iam`** (614 cotas ajenas volcadas al tratar un subensamblaje
anidado como si fuera una pieza, ver §5). Corregido (`GenerateDrawing` excluye ensamblajes) y
confirmado en una repetición posterior: el `Frame` ya no aparece, y en su lugar sale
directamente la siguiente pieza real que contenía. **Recuento esperado con este ensamblaje**:
127 piezas únicas − 5 comerciales − 15 ensamblajes (12 de primer nivel + 3 `Frame` anidados) =
**107 piezas individuales** + 7 planos de estructura + 1 conjunto = **115 documentos** (cada uno
en `.idw`, desde que se quitó la exportación PDF/DWG).

**P0 — RESUELTO (2026-07-03).** La tubería murió en 5 intentos consecutivos previos (2026-07-02,
tarde y noche), siempre dentro de la primera estructura, por el mismo `ACCESS_VIOLATION` nativo
dentro de Inventor descrito en §5 — no por ningún bug identificado en nuestro código, y no
arreglable desde nuestro lado. Con `InventorJobRunner` (auto-relanzado + reintento del job) ya
conectado, la ejecución del 2026-07-03 **completó las 7 estructuras y las 4 piezas sueltas**
(119 `.idw` en disco), pese a que Inventor siguió muriendo 6 veces durante esa misma ejecución —
cada muerte se detectó y recuperó sola. El crash nativo en sí **sigue sin arreglo posible**
(bug dentro de Inventor); lo que cambió es que ya no tumba la ejecución completa.

**Pendiente de validar** (lo de abajo es lo que aún no se ha comprobado visualmente abriendo los
`.idw` generados — con la ejecución del 2026-07-03 ya hay un conjunto completo de 119 documentos
sobre el que hacerlo, cosa que antes no existía):

| # | Qué | Riesgo |
|---|-----|--------|
| P2 | `DeduplicateAcrossViews`: ¿elimina de verdad los duplicados sin quitar cotas válidas? (mecánica nueva, implementada pero sin confirmar visualmente) | Alto |
| P3 | `ChooseSheetSizeAndScale` desde A3: ¿el tamaño/escala elegidos son razonables en piezas alargadas vs. compactas, y las vistas ya no quedan "reducida" nada más crearse? | Medio |
| P6 | `AutoArrangeDimensions` (pieza) con las 3 restricciones (borde de hoja, rectángulo de vistas, separación entre cotas) y el cálculo en aritmética pura: ¿deja las cotas legibles, dentro de hoja y sin pisar las vistas? | Medio |
| P7 | Tiempo total de la tubería completa (119 documentos, con 6 relanzamientos de Inventor incluidos): confirmado que termina, pendiente medir cuánto tarda de más cada relanzamiento | Bajo |
| P8 | `AddPositionDimensions` (estructura): ¿las cotas de posición entre piezas internas salen con sentido? ¿de verdad no hay ninguna repetida entre vistas? | Medio (mecánica de deduplicación ya validada en el log — 0 duplicados en la primera estructura — falta confirmación visual) |
| P9 | Recuento final: 119 `.idw` únicos en disco en la ejecución del 2026-07-03 (`output/20260703_085311/`), `Estructuras generadas: 7/7. Piezas sueltas: 4/4` | Bajo — confirmado, sin ningún `Frame`/ensamblaje colado |
| P10 | Numeración `{estructura}.{pieza}` en los nombres de fichero: ¿se ve bien, sin colisiones? | Bajo (confirmado en el log en varias estructuras) |
| P11 | RESUELTO — condición de carrera transitoria justo tras cerrar los documentos de una estructura + `GC.Collect()` forzado, no piezas corruptas (aisladas y confirmadas OK). Corregido con reintento único en la misma sesión en `InventorJobRunner`. Pendiente confirmar con otra ejecución real completa que ya no vuelve a aparecer | Bajo |

## 7. Objetivo: sistema de acotación al nivel de un delineador

### 7.1 Próximos pasos sugeridos (retomar aquí)

1. **(P7, P9)** Dejar terminar la ejecución completa (7 estructuras) y comprobar que
   `Estructuras/*/Piezas/` + `Piezas/` raíz cubren, entre las dos, todas las piezas no
   comerciales del ensamblaje.
2. **(P8)** Abrir un `*_Acotado.idw` de estructura y comprobar visualmente las cotas de
   posición entre piezas internas.
3. **(P2, P6)** Abrir un par de planos de pieza generados y comprobar visualmente qué trajo
   `Retrieve Dimensions` y si `AutoArrangeDimensions` dejó el texto legible.
4. Abrir el plano de conjunto y comprobar los globos de estructura: ¿el número coincide con el
   nombre de la carpeta `Estructuras/{NN}_...`?
5. **(P3)** Probar con al menos una pieza/estructura muy alargada (tipo perfil) además de una
   compacta para validar `ChooseSheetSizeAndScale`.
6. Si `Retrieve Dimensions` trae ruido significativo, añadir el paso de ocultar redundantes en
   `AutoArrangeDimensions` (mencionado como pendiente en §3.2) — igual aplica a
   `AddPositionDimensions` de estructura si hace falta.
7. Reactivar el listado de piezas (`AddPartsListTable`, ver "Desactivado temporalmente" arriba)
   cuando el usuario lo pida.
8. Vistas adicionales (secciones, detalles) y anotaciones de material quedan para más adelante.

## 8. Por qué se abandonó el enfoque anterior

El plano general acotado dependía de un pipeline de 5 capas
(`StructuralAnalyzer → ConstructionAnalyzer → DimensionPlanner → CoverageChecker →
DimensionPlan`) que **inferían** qué distancias acotar a partir de heurísticas geométricas
(elongación, agrupación de aristas por clúster, rol estructural Column/Beam/Plate...). Es
frágil por construcción: cualquier ensamblaje con geometría atípica podía generar cotas sin
sentido o dejar huecos sin acotar, y no hay forma de que esas heurísticas coincidan
exactamente con las cotas de fabricación reales de cada pieza.

El nuevo enfoque traslada la responsabilidad de "qué se acota" al sitio donde ya vive esa
información de verdad: el propio modelo de Inventor de cada pieza (Model Dimensions ligadas a
sus bocetos/features). El plano de conjunto deja de intentar acotar el envolvente y pasa a ser
solo un mapa de referencias (globos) hacia los planos de pieza, que es donde está la
información de fabricación real.

## 9. Cómo ejecutar

Consola:
```bash
dotnet run --project src/App/App.csproj -- "C:\ruta\al\ensamblaje.iam"
# Con generación automática de planos (conjunto + una pieza por cada tipo único no comercial):
dotnet run --project src/App/App.csproj -- "C:\ruta\al\ensamblaje.iam" --generate
```

Desktop (WPF):
```bash
dotnet run --project src/Desktop/Desktop.csproj
```

Compilar solución (sin Desktop si está abierto):
```bash
dotnet build src/Core/Core.csproj
dotnet build src/Inventor/Inventor.csproj
dotnet build src/App/App.csproj
```

**Cada ejecución crea su propia carpeta con marca de tiempo** dentro de `output/`
(`yyyyMMdd_HHmmss`) — nada se mezcla ni se sobrescribe entre ejecuciones distintas, ni siquiera
del mismo ensamblaje. El Excel y la carpeta `Planos/` de esa ejecución quedan dentro.

Salida generada (solo `.idw` — la exportación a PDF/DWG está implementada en
`DrawingExporter` pero no se invoca desde `Program.cs`/`MainWindow.xaml.cs`, ver §6):
```
output/
└── <yyyyMMdd_HHmmss>/                                    (una por ejecución)
    ├── Listado_Piezas.xlsx           (solo si se pulsó "Analizar con Inventor" antes;
    │                                  "Generar planos" solo, sin análisis previo, no lo crea)
    └── Planos/
        └── <NombreEnsamblaje>/
            ├── <NombreEnsamblaje>_Conjunto.idw   (isométricas + globos DE LAS ESTRUCTURAS)
            ├── Estructuras/
            │   ├── 01_<NombreEstructura>/
            │   │   ├── 01_<NombreEstructura>_Acotado.idw    (posiciones internas)
            │   │   ├── 01_<NombreEstructura>_Despiece.idw   (isométricas + globos + tabla DE SUS COMPONENTES)
            │   │   └── Piezas/
            │   │       ├── 01.01_<NombrePieza>.idw   ("{estructura}.{pieza}",
            │   │       ├── 01.02_<NombrePieza>.idw    numeración de pieza local
            │   │       └── ...                        a esta estructura)
            │   └── 02_<NombreEstructura>/...
            └── Piezas/                                     (piezas sueltas / tornillerías)
                ├── 01_<NombrePieza>.idw
                └── ...
```

## 10. Limitaciones conocidas

- Solo se procesan archivos `.iam`; `.ipt`/`.idw` sueltos se omiten.
- `InventorConnector` arranca siempre una instancia **nueva** de Inventor.
- No existen tests automatizados.
- `output/`/`logs/` ya no dependen de una máquina/usuario concreto (`RepoPaths.FindRepoRoot`,
  ver §2 y la entrada 2026-07-03 noche) — quedan dentro del propio repo. El `HintPath` del
  interop de Inventor en los `.csproj` sí sigue hardcodeado por máquina (ruta de instalación
  de Inventor 2027), habría que tocarlo a mano si se cambia de equipo otra vez.
- Rendimiento COM muy variable (ver §5). Generar un plano por cada pieza única implica abrir y
  cerrar un documento de plano por pieza — con ensamblajes de muchos tipos únicos distintos,
  el tiempo total puede ser considerable; no se ha medido aún (ver P7).
- Piezas compartidas por dos estructuras distintas (mismo fichero referenciado desde dos
  subensamblajes de primer nivel — caso raro, no visto en el ensamblaje de prueba): como ahora
  `StructureInfo.Parts` de estructuras distintas pueden apuntar a la **misma instancia** de
  `InventorComponentInfo` (compartida vía `AssemblyTree.AllParts`), numerarla para la estructura
  B sobrescribe el `ReferenceNumber` que tenía para la estructura A. No corrompe los ficheros ya
  generados (cada uno se guarda con el número vigente en el momento de dibujarlo, y las
  estructuras se procesan secuencialmente), pero el valor final en el objeto en memoria solo
  refleja la última estructura que lo tocó.
- `CoverageChecker` (verificación de que cada tipo único de pieza tiene cotas suficientes para
  fabricarse) ya no existe: con Retrieve Dimensions, la cobertura depende enteramente de que el
  modelo de cada pieza tenga sus bocetos bien acotados. Si una pieza está modelada con
  geometría no controlada por cotas de sketch, su plano puede salir sin apenas cotas — no hay
  detección automática de este caso todavía.
- `AddReferenceBalloons` nivel 2 (bbox proyectado) no comprueba si el punto queda oculto detrás
  de otra pieza en la vista (solo que caiga dentro del recuadro de la vista) — puede colocar un
  globo con leader apuntando a un punto no visible en piezas muy tapadas por otras.
- **Heurística de "estructura"** (`.Any(GenerateDrawing)` entre las piezas recursivas de un
  subensamblaje de primer nivel) es una asunción razonable, no una regla del usuario explícita
  con nombre — si algún subensamblaje real solo tiene piezas comerciales (caso límite no visto
  en el ensamblaje de prueba) quedaría excluido incorrectamente como si fuera tornillería.
- Piezas sueltas de primer nivel y contenido de tornillerías siguen generando su plano
  individual (en `Piezas/` de nivel raíz) pero **no** llevan globo propio en el conjunto — así
  se acordó con el usuario, pero es una asunción a confirmar si echa en falta alguna.
- `StructureDrawingBuilder.AddPositionDimensions` acota los **hijos directos** de la estructura
  (no recursivo dentro de sub-subensamblajes anidados) — si una estructura tiene a su vez
  subensamblajes internos, esos aparecerán como un único bloque en las cotas, no desglosados.

## 11. Referencias

- Norma de acotación: `norma-une-1-039-98-dibujos-tc389cnicos-acotacic393n.pdf`
  (UNE 1-039-94 / ISO 129:1985).
- Plano de referencia hecho a mano (objetivo de calidad):
  `referencia/12997-10-100 Conjunto estructura pesaje y polipasto.pdf` e `.idw`.
- Notas de arquitectura a largo plazo: `plan_agentes.md.txt`.
- Plan del cambio de enfoque (2026-07-02): guardado como plan de sesión en
  `C:\Users\Administrador\.claude\plans\peaceful-wobbling-mochi.md`.
- **Proyectos de prueba** (ensamblajes `.iam` reales contra los que validar la tubería):
  1. `C:\Users\jordinana\Desktop\Camarasa\proyectos3d\04 Diseño mecánico\10 Estructura\
     01 Ensamblajes\12997-10-100 Conjunto estructura pesaje y polipasto.iam` — el ensamblaje
     de referencia de 127 piezas / 7 estructuras (ver §6 y la entrada 2026-07-03 noche).
  2. `C:\Users\jordinana\Desktop\Camarasa\proyectos3d\14142-9077-301\14142-9077-301.iam` —
     proyecto más pequeño (24 piezas, 3 estructuras) usado para aislar el segundo modo de
     fallo intermitente (ver entrada 2026-07-03 tarde, `Documents.Add` con E_INVALIDARG).

## 12. Parámetros clave (referencia rápida)

> ⚠️ **Tabla HISTÓRICA** (anterior a la 54ª): los VIGENTES actuales viven en
> ARQUITECTURA_SISTEMA.md §7 y CONTEXTO. Cambios posteriores que esta tabla no refleja:
> `EnableComfortDepth=false` (gate 54ª, paquete B), `LocalPressureCost=150` (post-59ª),
> catálogo del binder con 12 knobs, y `DetailFencePlanner.StandardScales` leído del motor de
> normas `DraftingStandards` (59ª).

| Parámetro | Valor | Dónde |
|-----------|-------|-------|
| `OuterMarginCm` | 1,0 cm | DrawingLayoutHelpers |
| `DimensionMarginCm` | 4,0 cm | DrawingLayoutHelpers — espacio reservado para cotas alrededor de cada vista |
| `GapCm` | 1,5 cm | DrawingLayoutHelpers — separación tabla/hoja, y entre isométricas del conjunto |
| `BaseDimensionOffsetCm` | 1,2 cm | DrawingLayoutHelpers — offset inicial de texto |
| `DimensionOffsetStepCm` | 0,8 cm (base A3; escala ×altura_texto/0,35 en el optimizador → A0 ≈ 2,3 cm) | DrawingLayoutHelpers — paso/alcance del optimizador; mayor en hojas grandes con texto grande |
| `MinDimensionTextSpacingCm` | 1,3 cm | DrawingLayoutHelpers — distancia mínima entre textos |
| `StandardScales` | 1:200 … 10:1 | DrawingLayoutHelpers — escalas normalizadas para hoja automática (piezas y estructuras) |
| `CandidateSheetSizes` | A3 → A0 | DrawingLayoutHelpers — orden de prueba de tamaño de hoja (A4 se quitó: se quedaba corta) |
| `FillFraction` | 0,90 | DrawingLayoutHelpers — holgura al calcular la escala bruta (antes 0,98, dejaba la vista pegada al borde) |
| `MaxCurvesScannedPerView` | 4000 | DrawingCreator / PartDrawingBuilder / StructureDrawingBuilder — límite de aristas escaneadas por vista |
| `TotalDimOuterOffsetCm` | 3,2 cm | StructureDrawingBuilder — fila exterior para totales de envolvente |
| `ViewPriority` | Frontal > Lateral > Superior > Trasera | PartDrawingBuilder — qué vista se conserva cuando `Retrieve` trae la misma cota repetida |
| Costes del layout de cotas | fuera de hoja 10000 / vista 4000 / solape 2000 / cruce de línea 800 / desplazamiento 12·cm / eje secundario +25 / `MaxPasses` 20 | Core/Layout/DimensionLayoutOptimizer (`Settings`, valores por defecto) — el coste de vista se mide contra las curvas reales (`ViewObstacles`), no el rectángulo |
| Penalizaciones del score de QA | fuera-de-hoja −10 / consistencia −8 / cobertura −6 / solape-texto −5 / invade-vista −4 / acotacion-general −4 / redundancia −3 / duplicados −3 / cruce-línea −2 | Inventor/Quality/DrawingQualityAnalyzer — todo medido sobre geometría real dibujada (líneas de cota reales, arcos angulares, curvas de vista), mismo borde/obstáculos que el optimizador; solo comparan versiones, no modifican el plano |
| Altura de texto de cota por hoja | A3 3,5 mm / A2 5 mm / A1 7 mm / A0 10 mm (flecha = altura×0,9) | DrawingLayoutHelpers.`ApplyDimensionTextHeightForSheet` — crece al escalar la hoja para que el número siga siendo legible |
| Tamaño total acotado (fabricabilidad) | banda 0,7–1,25 × extensión mayor; ⌀ solo cuenta si disco (`extentMax/extentMin ≤ 1,3`) | DrawingLayoutHelpers.`IsOverallDimensioned` — compartido generador (añadir contorno) ↔ QA (`acotacion-general`) |
| Círculo grande añadido → RADIO (no ⌀) | 2·R > 0,5×extensión de vista y R > 100 mm | PartDrawingBuilder (`LargeCurvatureViewFraction`/`LargeCurvatureMinRadiusCm`) — evita ⌀ de línea completa cruzando toda la vista |

---

> **═══ 2026-07-13 (36ª tanda) — MEJORAS DE PROCESO (sin corridas; verificadas con datos históricos) ═══**
>
> Implementadas las mejoras 1–6 propuestas tras cerrar el plan de refactor. Todo ADITIVO u
> opt-in: el flujo por defecto de generación no cambia (la corrida de validación pendiente
> sigue comparando 1:1 contra `20260710_135317`).
>
> 1. **Comparador de corridas** — `tools/Comparar-Corridas.ps1`: diff automático de los
>    `*.quality.txt` (conjunto de planos, Score, Errores, Warnings; `-Detalle` compara el texto
>    completo) + líneas clave de `corrida.log` si ambas corridas lo tienen. VERIFICADO con
>    datos reales: `_133331` vs `_135317` → IDENTICAS (como documentó la 34ª);
>    `20260709_140652` vs `_135317` → DIFIEREN con las 8 diferencias de score listadas.
> 2. **Git por tanda**: commit `663862c` + tag `tanda-35` (todo el refactor 33ª–35ª que estaba
>    sin versionar) y commit+tag `tanda-36` con estas mejoras. Revertir una tanda vuelve a ser
>    una operación de git, no cirugía manual.
> 3. **Documentación partida**: `CONTEXTO_PROYECTO.md` queda COMPACTO (estado + pendiente +
>    cómo ejecutar + disciplina); la bitácora íntegra 1–35 vive en `HISTORIAL_TANDAS_1.md` (este
>    archivo — las tandas nuevas se appendan aquí); el conocimiento duro de la API COM en
>    `INVENTOR_BUGS.md` (consolidado de §4/§5: RPC/crashes nativos, Retrieve, RangeBox que
>    miente, Balloons.Add, nulls COM, técnicas de diagnóstico).
> 4. **Reanudación y reinicio preventivo** — `Program.cs`: `--resume [carpeta]` reutiliza la
>    carpeta de salida (o la más reciente) y OMITE los planos cuyo `.idw` ya existe (el .idw
>    solo existe si SaveAs terminó → marcador de completado); las piezas omitidas se registran
>    en el `PartDrawingReuseTracker` para que las idénticas posteriores las copien igual.
>    `--restart-every N` reinicia Inventor preventivamente cada N planos GENERADOS (los
>    omitidos/reutilizados no desgastan sesión) vía `InventorJobRunner.RestartSessionPreventively`.
> 5. **Log por corrida** — `LoggerService` multi-destino (params string[]): además de
>    `logs/app.log`, cada corrida escribe `corrida.log` DENTRO de su carpeta. Un destino que
>    falle no tumba la generación. Es la base de la comparación de logs del punto 1.
> 6. **Informe agregado** — `Core/Quality/QualityRunSummary.cs` (parser PURO de quality.txt +
>    orden de revisión peor-primero, con tests de ida-y-vuelta contra `QualityReport.ToText`) y
>    `Infrastructure/QualityRunSummaryWriter` (`Resumen_Corrida.html` + `.csv` con ';' y BOM
>    para Excel español). Se genera al final de `--generate` (en `finally`: también en corridas
>    parciales) y bajo demanda con `--resumen [carpeta]` (no abre Inventor). VERIFICADO sobre
>    `_135317`: 24 planos, media 93,6, 3 con errores, ordenado de peor a mejor.
> 7. **Rule Engine de clasificación** — `Core/Rules/DimensionClassificationEngine.cs`:
>    `IDimensionClassificationRule` (prioridad, confianza, razón) + `RetrievedDimensionKind`;
>    el juego de reglas por defecto reproduce la heurística previa EXACTAMENTE (paréntesis →
>    Reference manda sobre el tipo; radio/⌀ → Manufacturing; angular → Assembly; resto →
>    Manufacturing) — contrato verificado por `DimensionClassificationEngineTests`.
>    `PartDimensionPipeline.InferClassification` queda de mapeador COM→dominio. Las reglas
>    semánticas nuevas (tolerancias → Inspection…) se añaden POST-validación registrando otra
>    regla, sin tocar el pipeline.
>
> Build 0/0 · 11 suites de Core.Tests en verde (2 nuevas: motor de clasificación, resumen de
> corrida). Fase E del plan: SIN tocar (cerrada por datos; candidatas exigen medir→cambiar→medir).
> PENDIENTE (usuario): la corrida de validación descrita en CONTEXTO_PROYECTO.md.

---

> **═══ 2026-07-13 (validación) — REFACTOR APROBADO EN CORRIDA REAL ═══**
>
> El usuario lanzó la corrida `20260713_101757` desde la app de Desktop (Desktop.exe cargó el
> `Inventor.dll` del build de las 09:49, con el refactor completo — verificado: DLL más nuevo
> que la última fuente de Inventor). Resultado con `tools/Comparar-Corridas.ps1`:
> **VEREDICTO IDENTICAS** — 24 quality reports 1:1 con la referencia `20260710_135317`
> (misma media 93,6; los mismos 3 planos con errores). Queda validado de una vez:
> - Fase C (planners de Core: valla/banda/vistas/contorno/radiales) — 34ª tanda.
> - `PartDimensionPipeline` (coordinador; PartDrawingBuilder 2231→771 líneas) — 35ª tanda.
> - Mejoras de proceso + Rule Engine de clasificación (comportamiento idéntico) — 36ª tanda.
> El refactor NO alteró el comportamiento del generador. PLAN_REFACTOR.md cerrado; Fase C
> marcada como validada. Peores scores (E01 72 / P010 77 / E03 82): margen de calidad de
> acotación de estructuras y de la pieza patológica, NO regresión (mismos valores que la
> referencia). Nota operativa: Desktop no escribe `corrida.log` ni `Resumen_Corrida.*` (solo la
> consola App); el resumen se generó a posteriori con `--resumen 20260713_101757`.

---

> **═══ 2026-07-13 (37ª tanda) — StructureDrawingBuilder al patrón planner/executor (a falta de validar) ═══**
>
> Último builder que quedaba fuera del patrón planner/executor (el refactor de pieza — Fase C —
> ya estaba validado). Objetivo doble: cerrar la deuda arquitectónica y crear la PRECONDICIÓN
> testeable para mejorar después la calidad de acotación de estructuras (los peores scores de la
> corrida `20260713_101757`: E03 con 0 cotas, E01/E02 con tramos sin_ancla).
>
> **Extraído a Core (decisiones puras, con tests):**
> - `Core/Layout/StructurePositionPlanner.cs`: `BuildChainTargets` (fusión de posiciones casi
>   idénticas + tramos encadenados + envolvente), `Distribute` (round-robin por punto medio) y
>   `SelectAxisCandidates` (filtro magnitud/pool/alineación ≥0,97, orden por prioridad y nº de
>   anclas, máximo 2). Constantes `MergeTolCm`/`AxisAlignmentMinCosine` movidas aquí.
> - `Core/Layout/StructureAnglePlanner.cs`: `TryPlaneAngle` (fold a [0,90°] + descarte de
>   ortogonales) y `ComputeAngularTextPoint` (vértice + bisectriz, con caída a punto medio si las
>   aristas son paralelas). Constantes `OrthogonalToleranceDeg`/`DedupToleranceDeg`/
>   `MinAngularTextRadiusCm` aquí.
> - `Core.Tests/StructurePlannersTests.cs`: valores a mano (fusión+envolvente, reparto alterno,
>   filtro/orden de candidatas, fold de ángulo, texto sobre la bisectriz a ~22,5°).
>
> **`StructureDrawingBuilder` queda de EJECUTOR**: aporta la geometría COM (bbox de ocurrencias,
> sondeo de `ModelToSheetSpace`, curvas ancla, `AddLinear`/`AddAngular`) y consume las decisiones;
> el reparto por eje mapea nombre→mapping (anti-divergencia, como `ComputePartGridCells` en la
> Fase C). 921→814 líneas. Los tramos viajan como `StructurePositionPlanner.ChainSpan` (era
> tupla — mismos accesores `.Pos1/.Pos2`, cuerpos intactos). Refactor MECÁNICO de comportamiento
> idéntico: código y comentarios de workaround verbatim; logs sin tocar.
>
> Build 0/0 · 12 suites de Core.Tests en verde (1 nueva). **PENDIENTE (usuario):** corrida de
> validación → debe dar `VEREDICTO IDENTICAS` contra `20260713_101757` (comparador). Tras validar,
> queda habilitada la MEJORA de cobertura de estructuras (sin_ancla/sin_vista de E01/E03), que sí
> será cambio de comportamiento — se probará en los planners y su corrida ya NO dará idénticas.

---

> **═══ 2026-07-13 (37ª tanda, cont.) — plan de evolución: auditoría + punto 13 (multi-arranque) ═══**
>
> El usuario aportó `plan de evolucion.md` (14 propuestas para elevar la calidad de la acotación).
> **Auditoría (regla de las tres preguntas):** ~8 de 14 puntos YA estaban implementados en tandas
> 24ª/27ª (la propuesta original era casi idéntica): priorización (`DimensionPriorityAnalyzer`),
> función de coste global y optimización iterativa (`DimensionLayoutOptimizer` ICM multi-criterio),
> cadenas (`DimensionChainDetector`), distribución angular (`RadialFanPlanner`), migración a
> detalle (`DetailClusterPlanner`/`DetailFencePlanner`/`DetailMigrationPlanner`), calidad
> tipográfica (`DimensionTextAligner`), leaders por longitud (`LeaderPlanner`+coste por tramos).
> Estado completo en la bitácora de `plan de evolucion.md`.
>
> **Implementado (punto 13 — el hueco genuino de mejor valor/riesgo):** multi-arranque del
> optimizador. `DimensionLayoutOptimizer` extrae el ICM a `RunIcm(candidatas, arranque, orden)` y
> `Arrange` lo corre desde el arranque original (comportamiento de siempre) más `RestartCount`
> arranques DETERMINISTAS dispersos (`ScatterConfig`, hash entero — sin aleatoriedad), quedándose
> con el de menor coste total. **Seguro por construcción**: el arranque 0 siempre compite → el
> mejor de N nunca puntúa peor que la corrida única. **Off por defecto** (`RestartCount=0` →
> resultado byte-idéntico al actual), así que NO interfiere con la validación pendiente de la 37ª.
> Tests `LayoutMultiStartTests`: (a) RestartCount=0 idéntico, (b) mejor-de-N nunca peor, (c)
> determinista. Build 0/0, 13 suites de Core.Tests en verde.
>
> **Pendiente (cambios de comportamiento, corrida dedicada tras validar la 37ª):** activar el
> multi-arranque en los llamadores y medir; punto 4 (sembrar en región libre) y 11 (densidad
> enriquecida); 6/8 diferidos por riesgo. Ninguno se aborda a ciegas: se prueba en Core y se mide
> con `Comparar-Corridas.ps1` (ahora buscando que los scores SUBAN, no idénticas).

---

> **═══ 2026-07-13 (37ª tanda, cont.) — plan de evolución punto 4: aprovechamiento del espacio libre ═══**
>
> **Construido (Core + tests) y CABLEADO gated-OFF:**
> - `Core/Layout/SheetOccupancyGrid.cs`: mapa de ocupación de la hoja (rejilla gruesa, ocupación
>   por área de vistas/tablas/anotaciones) que devuelve los centros de las regiones MÁS LIBRES,
>   dispersos (supresión espacial) y con el texto contenido. Puro y determinista. Combina el
>   criterio de área de `AnnotationDensity` con la geometría de `SheetGeometry`/`LayoutBox`, como
>   pedía el punto 4.
> - `DimensionLayoutOptimizer.Settings.FreeRegionPoints` (default null): candidatas EXTRA que
>   reubican el texto a un hueco, añadidas SOLO a radios/diámetros (`LeaderShape`) y textos sin
>   forma — NUNCA a lineales/angulares (estirarían su línea de cota/arco por la hoja). La misma
>   función de coste global arbitra: el salto solo gana si baja el coste total (típico: la cota
>   estaba fuera de hoja o solapando). Vacío/null → comportamiento idéntico.
> - Cableado en `DrawingLayoutHelpers.ComputeDimensionArrangement` vía `ComputeFreeRegionPoints`
>   (ocupado = `views[].Bounds` + cajas de `items`), tras el interruptor
>   `EnableFreeRegionRelocation` (const, **OFF**). Off → `FreeRegionPoints=null` → idéntico.
> - Tests: `SheetOccupancyGridTests` (encuentra el lado libre, dispersión, determinismo, texto que
>   no cabe) y `LayoutFreeRegionTests` (un radio atrapado se reubica, una lineal NO, sin puntos no
>   cambia nada). Build 0/0, 15 suites de Core.Tests en verde.
>
> **Para ACTIVAR y medir** (tras validar la 37ª como IDENTICAS): `EnableFreeRegionRelocation = true`,
> recompilar con Desktop cerrada, generar, comparar con `Comparar-Corridas.ps1` (ahora los
> `cruce-linea`/`fuera-de-hoja` de los planos densos deben BAJAR, ya no se busca idénticas).
> Ajustables: `FreeRegionMaxPoints` y la celda/supresión en `ComputeFreeRegionPoints`.

---

> **═══ 2026-07-13 (37ª tanda, cont.) — plan de evolución punto 11: densidad enriquecida ═══**
>
> **Construido (Core + tests) y CABLEADO gated-OFF:**
> - `AnnotationDensity` enriquecido: nuevo `DensityReport` (AreaDensity, TextCount, LeaderCount,
>   AvgLeaderLengthCm, CrossingCount, EffectiveDensity) y `ComputeDetailed(...)`. La densidad
>   EFECTIVA suma a la de área el "corredor" que barre cada leader (longitud × 0,4 cm) y una
>   penalización por cruce (4 cm²): una hoja con pocos textos pero muchos leaders largos ya cuenta
>   como saturada — el hueco que el punto 11 nombraba. `Compute` (densidad de área) queda INTACTO
>   (delegado a `ComputeDetailed(...).AreaDensity` con listas vacías → mismo valor histórico).
> - Cableado en `PartDimensionPipeline.ComputeSheetAnnotationDensity` tras el interruptor
>   `EnableEnrichedDensity` (**static readonly false** — no const, para no dejar código
>   inaccesible). Con él ON, calcula las longitudes ancla→texto de los leaders (vía
>   `DrawingLayoutHelpers.TryGetDimensionShape → LeaderShape`) y usa `EffectiveDensity`; los
>   cruces se pasan como 0 (documentado — el corredor de leaders es la señal dominante). OFF →
>   `AnnotationDensity.Compute` → idéntico a hoy.
> - Tests ampliados en `AnnotationDensityTests`: sin leaders/cruces la efectiva == área == valor
>   histórico; con 2 leaders de 8 cm y 1 cruce la efectiva sube a 0,154 (número a mano); métricas
>   de leader correctas. Los 4 casos previos de `Compute` siguen dando 0,2/0,02/1/0.
> - Inventor build 0/0 (sin avisos), 15 suites de Core.Tests en verde.
>
> **Para ACTIVAR y medir** (tras validar la 37ª): `EnableEnrichedDensity = true` + corrida; se
> esperan más vistas de detalle en piezas con muchos radios de leader largo (P010 y similares) y
> menor densidad final. Ampliable: contar cruces reales.

---

> **═══ 2026-07-13 (38ª tanda) — ACTIVADOS los 3 interruptores de layout del plan de evolución ═══**
>
> La 37ª (refactor de estructura al patrón planner/executor) quedó VALIDADA como IDENTICAS. Con
> esa base limpia, se ACTIVARON los tres puntos del plan de evolución construidos en la 37ª (Core
> + tests, hasta ahora gated-OFF):
> - **Punto 4** — `DrawingLayoutHelpers.EnableFreeRegionRelocation = true`: los radios/⌀ atrapados
>   se reubican a las regiones libres de la hoja (`SheetOccupancyGrid`). No afecta a lineales/
>   angulares (excluidas por construcción), así que las cotas de posición de estructura no se ven.
> - **Punto 13** — `DrawingLayoutHelpers.LayoutMultiStartRestarts = 4`: el optimizador corre 4
>   arranques deterministas extra y se queda con el de menor coste. Seguro por construcción (nunca
>   peor que la corrida única); aplica a pieza Y estructura.
> - **Punto 11** — `PartDimensionPipeline.EnableEnrichedDensity = true`: la densidad de la hoja
>   suma el corredor de los leaders → más vistas de detalle en piezas con muchos radios largos.
> Cada interruptor tiene su neutro (`false`/`0`) para aislar su efecto. El default del `record`
> `DimensionLayoutOptimizer.Settings.RestartCount` se dejó en 0 (semántica "off"); la activación
> vive en el ejecutor (`ComputeDimensionArrangement` pasa `RestartCount: LayoutMultiStartRestarts`).
> Inventor build 0/0 (sin avisos), 15 suites de Core.Tests en verde (los interruptores no cambian
> el dominio puro; los tests siguen fijando el comportamiento neutro).
>
> **PENDIENTE (usuario): corrida de MEDIDA** — ya NO se busca IDENTICAS. Compilar con Desktop
> cerrada, generar y `Comparar-Corridas.ps1 -Referencia 20260713_101757 -Corrida <nueva>`: las
> diferencias esperadas son SUBIDAS de score en los planos densos (E01, P010, P021/P022…) sin
> bajadas en los limpios. Si algún plano empeora, aislar el interruptor culpable poniendo los
> otros dos en neutro.

> **── 2026-07-13 (38ª, MEDIDA) — corrida `20260713_110629` vs referencia `20260713_101757` ──**
> Resultado de activar los 3 interruptores: **7 planos mejoran, 1 empeora, +34 neto**.
> P010 77→92 (+15, la patológica), P100 94→100, P012 94→100, P009 89→92, P021 92→94, P022 88→90,
> P008 94→96; ÚNICA regresión P019 98→96 (−2). Estructuras (E01/E02/E03) con score IDÉNTICO
> (la reubicación excluye lineales/angulares; el multi-arranque nunca empeora el coste). Ninguna
> pieza queda ya por debajo de 90.
> **P019 (−2) diagnosticado = multi-arranque (nº13):** sus cotas son lineales (no reubicación ni
> densidad). El multi-arranque halló un layout de MENOR coste de optimizador que el QA puntúa 2
> peor — un cruce-linea de más (coste optimizador 800 vs penalización QA −2: divergencia
> coste↔score). Sigue siendo aviso, no error; pieza en 96. Aceptable frente al +34 neto. Si se
> quisiera recuperar: guardar el multi-arranque para no aceptar un reinicio que AÑADA cruces a
> igualdad de coste cercano (tuning con corrida), o subir LineCrossingCost (afecta a todos).

---

> **═══ 2026-07-13 (39ª tanda) — cobertura de estructuras: diagnóstico + experimento REVERTIDO ═══**
>
> Objetivo: subir los peores scores (estructuras E01 72 / E03 82 / E02 90 por `cobertura-union`).
> Corrida de diagnóstico con `corrida.log` fresco (`20260713_111849`):
> - **Causa raíz confirmada (E01 y E03):** el acotado de posición ancla SOLO a aristas
>   ortogonales; E01 (barras a 30/60°) y E03 (piezas a 45°) son bastidores GIRADOS y no tienen
>   aristas ortogonales en los límites de pieza → `sin_ancla`; y como el filtro de vista exige ≥2
>   anclas, E03 daba `sin_vista` (0 cotas).
>
> **Experimento (ScanPositionAnchors: anclar también a los VÉRTICES de toda arista):** medido en
> `20260713_112818` vs referencia `20260713_101757`. Resultado **NET-NEGATIVO en estructuras**:
> E02 90→94 (completó un eje), E03 82→82 (sin_vista RESUELTO, pasa de 0 a 2 cotas, pero los 3
> ejes siguen con huecos), **E01 72→66** (cobertura parcial + 3 cruce-linea nuevos, 22 cotas y 11
> warnings — plano saturado). Neto −2 y E01 visiblemente peor. **REVERTIDO** (`git checkout` del
> builder al estado tanda-38); Inventor 0/0.
>
> **Lección (clave para el próximo intento):** el QA puntúa `cobertura-union` como **un error por
> EJE con CUALQUIER tramo sin cota** (todo-o-nada por eje). Por eso una cobertura PARCIAL no sube
> el score, mientras las cotas de más añaden cruces (−2 c/u) → mejorar la cobertura sin COMPLETAR
> ejes es net-negativo. Un intento válido debe (a) completar ejes enteros (cero huecos) —
> requiere resolver también los `sin_ancla` residuales y los `corto`— y/o (b) suavizar la
> penalización todo-o-nada del QA a proporcional por-tramo, y (c) controlar los cruces que generan
> las cotas de posición en hojas apretadas. Es un trabajo dedicado, no un ajuste de una tanda.
> Las mejoras de pieza de la 38ª siguen intactas (P010 92, etc.).

---

> **═══ 2026-07-13 (40ª tanda) — QA PROPORCIONAL de cobertura de unión (pata 2 del mini-proyecto) ═══**
>
> Implementada la lección de la 39ª: la penalización todo-o-nada por eje castigaba el progreso
> parcial de cobertura. Ahora es PROPORCIONAL:
> - `Core/Quality/QualityReport.cs`: `QualityIssue.Weight` (double, default 1.0) — gradúa cuánto
>   del defecto hay; `AddError` acepta peso opcional. Todo lo demás emite 1.0 → histórico intacto.
> - `Core/Quality/UnionCoverage.ApplyTo`: la incidencia de cada eje lleva peso = fracción de
>   tramos faltantes (missing/Expected, clamp [0,1]). Eje totalmente vacío pesa 1 (techo
>   histórico); cubrir la mitad pesa la mitad.
> - `DrawingQualityAnalyzer.ComputeScore`: `score −= max(1, round(penalización × peso))` — suelo
>   de 1 punto: un defecto real nunca sale gratis. Redondeo AwayFromZero.
> - Test nuevo en `UnionCoverageTests` (pesos 2/14, 1, 0,5; y que las incidencias sin peso siguen
>   en 1.0). Build 0/0, 15 suites en verde.
>
> **Medido en corrida `20260713_114808` vs `20260713_110629`: PREDICCIÓN EXACTA 3/3** —
> E01 72→80, E02 90→95, E03 82→86; las 21 piezas IDÉNTICAS (cero efectos colaterales; el
> multi-arranque es determinista y solo la cobertura de unión emite pesos <1). ⚠️ RECALIBRACIÓN
> DELIBERADA de la vara de medir: los scores de estructura ya no son comparables 1:1 con corridas
> anteriores a esta tanda. **Nueva corrida de referencia vigente: `20260713_114808`.**
>
> Con esto, del mini-proyecto de cobertura de estructuras: pata 2 (QA proporcional) HECHA — el
> progreso parcial ya puntúa. Quedan pata 1 (completar ejes: anclas a vértices —ya probado
> mecánicamente— + sin_ancla residuales) y pata 3 (controlar los cruces de las cotas de posición
> nuevas). Ahora un intento tipo el de la 39ª ya NO sería net-negativo en score de cobertura,
> pero sigue pendiente resolver los cruces que añade (E01).

> **── 2026-07-13 (40ª, cont.) — PLAN DE EVOLUCIÓN CERRADO FORMALMENTE ──**
> Bitácora de `plan de evolucion.md` actualizada al estado final: 11/14 puntos hechos (8 ya
> existían de las tandas 24/27; los puntos 4, 11 y 13 construidos, ACTIVADOS y MEDIDOS en la 38ª
> con +34 neto). Los puntos 6 (agrupación semántica), 8 (simetría), resto del 9 (paralelismo/
> separación de leaders) y el extra del 11 (contar cruces en la densidad) quedan **DESCARTADOS
> SALVO EVIDENCIA DE CORRIDA** — no se construyen por adelantado; solo se reabren si planos
> reales muestran el defecto que resolverían. El margen de calidad restante es la cobertura de
> estructuras (patas 1 y 3 del mini-proyecto; la pata 2 se hizo en esta misma tanda).

---

> **═══ 2026-07-13 (41ª tanda) — cobertura de estructuras: VÉRTICES + CONTROL DE CRUCES (patas 1+3) ═══**
>
> Retomado el mini-proyecto tras la pata 2 (QA proporcional, 40ª). Las dos patas restantes van
> JUNTAS a propósito: la 39ª demostró que los vértices solos añaden cruces (E01 −6) y el QA
> proporcional solo arregla la mitad del problema (la cobertura parcial puntúa, pero los cruces
> siguen costando 2 c/u).
>
> **Pata 1 — anclas a VÉRTICES** (`StructureDrawingBuilder.ScanPositionAnchors`): además de los
> centros de círculos/arcos, los DOS vértices de toda arista recta visible entran como anclas,
> cada uno con su intent (inicio/fin) y con su coordenada PERPENDICULAR (`AnchorCurve.Perp`) —
> necesaria para trazar la línea auxiliar real. Subsume las aristas ortogonales históricas y da
> anclas a los bastidores girados (E01 30/60°, E03 45°) que caían en sin_ancla/sin_vista.
> Pools renombrados a `AnchorsByX`/`AnchorsByY` (ya no son solo aristas).
>
> **Pata 3 — control de CRUCES en creación**
> (`Core/Layout/StructurePositionPlanner.SelectNonCrossingAnchorPair`, puro y testeado): para
> cada tramo se consideran hasta 5 anclas candidatas por extremo (25 pares, ordenados por
> cercanía a los extremos teóricos) y gana el PRIMER par cuya geometría dibujada (auxiliar A +
> auxiliar B + línea de cota a la altura real del texto) NO cruza las cotas de posición ya
> colocadas. Los segmentos colocados se comparten POR VISTA entre los TRES ejes
> (`placedSegmentsByView` en `AddPositionDimensions`) — los cruces reales de E01 eran entre la
> cadena horizontal y la vertical de la MISMA vista. Si todos los pares cruzan, el tramo se
> SACRIFICA: nuevo contador `UnionCoverage.CrossingSkipped` (cuenta en `MissingCount`, visible
> como `cruce:N` en el resumen del eje y en el mensaje de error) — con el QA proporcional un
> hueco cuesta ~6/esperados y un cruce 2, así que sacrificar es la jugada correcta. Antes de
> darse por perdido, el tramo sacrificado va a la cola de REINTENTO de la otra vista candidata.
> Par degenerado (mismo punto físico) descartado por `SamePointToleranceCm`.
>
> Tests: `StructurePlannersTests.SelectNonCrossingAnchorPair_elige_y_sacrifica` (par limpio más
> cercano, esquiva de cruce vía alternativa, sacrificio con todos cruzados, degenerado, cadena
> vertical) + `UnionCoverageTests` (cruce en MissingCount y en DescribeAxis). Build 0/0,
> 15 suites de Core.Tests en verde. Log por vista/eje ampliado con `-N cruce`.
>
> **⚠️ MEDIDA EN CURSO** (corrida lanzada contra la referencia `20260713_114808`). Criterio:
> E01/E03 SUBEN por la cobertura nueva (que ya puntúa gracias al QA proporcional) SIN warnings
> de cruce-linea nuevos en estructuras (a diferencia del experimento de la 39ª) y con las piezas
> idénticas. Si el balance fuera negativo, se revierte (misma disciplina que la 39ª) — el
> resultado se anota a continuación de esta entrada.

> **── 2026-07-13 (41ª, MEDIDA) — corrida `20260713_120916` vs `20260713_114808`: ÉXITO ──**
> **E01 80→98 (+18) · E03 86→96 (+10) · E02 95→97 (+2). Las 21 piezas idénticas** (único diff en
> los quality.txt: `tiempo_analisis_ms`). El mecanismo funcionó EXACTAMENTE como se diseñó:
> - E01: de 8 warnings `cruce-linea` a **0** — el planner de pares esquivó los cruces y sacrificó
>   solo 3 tramos en Z (`cruce:3`, coste 1 punto con el QA proporcional) a cambio de eliminar
>   todos los cruces; eje X COMPLETO (0 faltantes; antes 2 sin_ancla); eje Y de 4 faltantes a 1.
> - E03: de 12 faltantes (4/4/4) a 3 (0 X, 1 Y sin_ancla, 1 Z sin_ancla + 1 Z cruce), 0 warnings.
> - Los tres verdes del criterio: estructuras SUBEN, CERO cruces nuevos, piezas idénticas.
> El mini-proyecto de cobertura de estructuras queda **COMPLETO** (patas 1+2+3). Los peores
> planos del proyecto pasan de {66–72, 82, 90} (antes de la 38ª) a **{96, 97, 98}**; ya no queda
> NINGÚN plano por debajo de 90 (mínimo global: P010 y P022 en 90–92).
> **Nueva corrida de referencia vigente: `20260713_120916`.** Residuales menores (2 sin_ancla,
> 4 cruce entre E01/E03): margen fino, solo si el delineante lo pide.

---

> **═══ 2026-07-13 (42ª tanda) — PLAN DE EVOLUCIÓN v2 (auditado) + BANCO DE PRUEBAS (Fase 4) ═══**
>
> `plan de evolucion.md` REESCRITO por petición del usuario como "PLAN DE ACCIÓN — Evolución del
> motor de generación automática de planos" (visión: motor de documentación técnica, 17 puntos,
> roadmap en 5 fases). El plan anterior ("Propuestas de mejora…") ya estaba CERRADO desde la 38ª;
> su cierre queda documentado en las entradas 37ª–38ª de este historial.
>
> **Auditoría del plan nuevo contra el código** (tabla completa en la bitácora del propio plan):
> la mayor parte de las Fases 1–3 YA existía — puntos 4,5,6,7,8,11,13 hechos y medidos (tandas
> 24ª/27ª/32ª–38ª), 9 suficiente, 1–3 hechos en lo esencial (planner/executor, PLAN_REFACTOR).
> Siguen vigentes los descartes salvo evidencia de la 38ª (simetría, paralelismo de leaders,
> densidad/simetría como coste). Los pesos de coste del plan (50/30/20/…) son ORIENTATIVOS: los
> vigentes están medidos — no recalibrar sin corrida. Huecos genuinos: banco de pruebas (§14,
> hecho en esta tanda), métricas nuevas de QA (§12, requiere corrida para activarse), snapshot
> como fuente única del layout (§2, refactor mecánico → corrida IDENTICAS), perfiles-objeto
> (§15, Fase 5/YAGNI).
>
> **Banco de pruebas (§14) — construido y validado offline** (no necesita Inventor):
> - `Core/Quality/QualityBaseline.cs` (puro, con tests `QualityBaselineTests`): entrada por
>   plano (score esperado + máx errores/warnings), CSV ida-y-vuelta (';' + orden por nombre para
>   diffs de git estables; banco corrupto LANZA — no debe ocultar regresiones), comparación
>   "mantener o mejorar" (regresión = score por debajo O más errores/warnings; plano del banco
>   AUSENTE en la corrida = fallo; plano nuevo = informativo) y `ToText()`.
> - `Infrastructure/QualityRunReader.cs`: escaneo de `*.quality.txt` EXTRAÍDO de
>   `QualityRunSummaryWriter` (regla de no duplicar; el writer ahora lo reutiliza) +
>   `Infrastructure/QualityBaselineFile.cs` (crear/validar el fichero).
> - App: `--banco [carpeta]` y `--banco-crear [carpeta]` (como `--resumen`: no abren Inventor;
>   exit 0 = OK, 1 = regresión/ausentes, 2 = error de uso).
> - `banco-pruebas.csv` creado desde la referencia vigente `20260713_120916` (24 planos) y
>   VERSIONADO en git — complementa a `Comparar-Corridas.ps1`: el comparador es relativo entre
>   dos corridas; el banco es absoluto contra la mejor referencia aprobada.
>
> **Validación**: 16 suites de Core.Tests en verde (nueva incluida) · autochequeo
> `--banco 20260713_120916` → OK 24/24 iguales, exit 0 · chequeo negativo
> `--banco 20260713_114808` (corrida de la 40ª) → REGRESIÓN exactamente en E01 (80<98),
> E02 (95<97) y E03 (86<96) — los tres planos que la 41ª mejoró — exit 1. Sin corrida nueva:
> esta tanda no cambia el comportamiento del generador (solo herramienta + docs).
>
> **Método al aprobar una futura referencia**: medir la mejora (Comparar-Corridas + --banco),
> y si se acepta, `--banco-crear <nueva referencia>` + commit del CSV (el diff del banco
> documenta qué expectativa cambió y por qué tanda).

---

> **═══ 2026-07-13 (43ª tanda) — PUNTO 12: MÉTRICAS DE PRESENTACIÓN EN EL QA (código; falta MEDIR) ═══**
>
> Cierre en CÓDIGO del punto 12 del plan de evolución. El QA ya emitía score + cruces/solapes/
> fuera-de-hoja/cobertura/distancias mínimas + `densidad_anotaciones`; faltaban tres métricas:
> **longitud de leaders**, **alineación tipográfica** y **% migrado a detalles**. Todo es ADITIVO
> a `Statistics` del `.quality.txt` y **NO toca el score** (`ComputeScore` solo suma penalizaciones
> de `Issues` con categoría conocida; esta tanda no añade incidencias ni categorías, solo lecturas).
>
> - **Core** [src/Core/Quality/LayoutMetrics.cs](src/Core/Quality/LayoutMetrics.cs) (puro, con
>   `LayoutMetricsTests`): `Leaders(longitudes)` → count/media/máx (ignora ≤0); `AlignedFraction(
>   cajas, tolerancia)` → fracción de textos que comparten fila (centro Y) o columna (centro X)
>   con otro dentro de la tolerancia (la misma noción de "casi a la misma altura" que optimiza
>   `DimensionTextAligner`). Sin COM.
> - **Inventor** — solo extracción de la geometría real ya dibujada:
>   - `DrawingLayoutHelpers.ReadLeaderLengths(dims)`: "longitud de leader" (ancla→texto de las
>     `LeaderShape`) EXTRAÍDA para compartirla con la densidad enriquecida — el pipeline la consume
>     ahora, densidad IDÉNTICA (regla de no duplicar).
>   - `DrawingQualityAnalyzer.AddPresentationMetrics`: vuelca `leaders`, `leader_longitud_media_mm`,
>     `leader_longitud_max_mm`, `alineacion_pct` (tolerancia 0,75×altura mediana de las cajas del
>     plano). Aplica a piezas Y estructuras.
>   - `detalle_migracion_pct`/`detalle_vistas`: el generador los conoce (el QA no distingue detalle
>     de ortogonal), así que `PartDimensionPipeline.LastDetailMigratedCount` (reinicio por vuelta de
>     escalada; suma radiales+angulares+lineales en `TryCreateDetailView`) alimenta la estadística
>     desde `PartDrawingBuilder` — patrón "el generador añade, no el analizador". Solo piezas.
> - **Validación offline**: solución completa compila 0/0 · **17 suites de Core.Tests en verde**
>   (nueva `LayoutMetricsTests`: leaders vacío/mezcla/todo-≤0, alineación trivial/tolerancia-0/
>   fila-parcial/todas/escalera).
>
> **FALTA MEDIR** (gate del punto 12): corrida contra `14142-9077-301.iam` con Desktop cerrada →
> `Comparar-Corridas.ps1 -Referencia 20260713_120916 -Corrida <nueva>` + `--banco <nueva>`. Se
> espera **IDENTICAS en score** (cambio score-neutral por construcción); la referencia vigente NO
> cambia si así es (el banco solo mira score/errores/warnings). Leer entonces los valores reales de
> las métricas nuevas y, como paso siguiente, AMPLIAR el banco con ellas (exige que
> `QualityReportText`/`QualityBaseline` parseen y comparen esas estadísticas).

---

> **═══ 2026-07-13 (44ª tanda) — PUNTO 2: EL OPTIMIZADOR CONSUME EL SNAPSHOT (código; falta MEDIR) ═══**
>
> La entrada por cota del optimizador de layout deja de leer COM ad-hoc y sale del modelo del
> snapshot. Es un **refactor de la RUTA CALIENTE** (la que produce cruces/solapes/fuera-de-hoja),
> así que su gate es **corrida IDENTICAS OBLIGATORIA** — construido para ser bit-idéntico
> (relocalización de la lectura, cero cambios en la lógica pura).
>
> - **Hallazgo de alcance** (revisado contra el código): el enunciado del plan ("Item/obstáculos
>   desde SheetSnapshot, una sola lectura COM") NO es literal — (a) el optimizador REESCRIBE
>   posiciones sobre la lista COM (`ApplyDimensionArrangement`), así que la cota COM debe viajar en
>   paralelo (el snapshot es puro); (b) la hoja MUTA entre optimizar→aplicar→QA, así que el QA
>   relee. Lo que se unifica es la EXTRACCIÓN. Los obstáculos de vista YA salían del snapshot (Fase
>   B: `ReadViewObstacles`→`SnapshotReader.ReadViewCurves`+`CurveObstacles`).
> - **Core** `Core/Snapshot/DimensionLayoutInput.cs`: record de dominio (caja de texto SIN inflar,
>   `DimensionShape`, `IsAngular`/`IsLinear`, valor de las lineales). Sin COM.
> - **Inventor** `SnapshotReader.TryReadLayoutInput(dim)`: UNA cota COM → `DimensionLayoutInput` con
>   EXACTAMENTE las mismas llamadas que el bucle inline (`InventorDimensions.TryTextBox` ≡
>   `InventorSheet.Box(dim.Text.RangeBox)`; `TryGetDimensionShape`; `EffectiveModelValue` solo
>   lineales). null ⟺ caja ilegible ⟺ el bucle antes la saltaba.
> - **Inventor** `DrawingLayoutHelpers.ComputeDimensionArrangement`: el bucle de lectura llama a
>   `TryReadLayoutInput`; TODO lo demás (inflado por tipo, dirección angular vértice→texto umbral
>   0,5, `HorizontalText`, `DimensionChainDetector`, `DimensionPriorityAnalyzer`, `Settings`,
>   `Arrange`) intacto. La cota COM se mantiene en `dims` en paralelo para el write-back.
> - **Equivalencia**: caja = misma conversión; centro para la dirección angular idéntico (Inflate
>   simétrico, `RawTextBox`=`Box(RangeBox)`); valor lineal igual; orden y descarte iguales. Única
>   diferencia observable: el log de una cota corrupta (ruta de error) es fijo, sin `ex.Message`.
> - **Validación offline**: compila 0/0 · 17 suites de Core.Tests en verde (sin cambios; refactor de
>   capa Inventor).
>
> **FALTA MEDIR** (gate del punto 2): corrida `14142-9077-301.iam` con Desktop cerrada → **DEBE
> salir IDENTICAS** vs `20260713_120916`. Si NO, revertir la tanda con git — en un refactor
> mecánico no se acepta una diferencia. Nota: una sola corrida valida a la vez la 43ª (stats
> aditivas, score-neutral) y la 44ª (layout bit-idéntico): ambas deben dar scores IDENTICAS.

---

> **═══ 2026-07-13 (medición 43ª+44ª) — CORRIDA `20260713_131854`: IDENTICAS + BANCO OK ═══**
>
> Corrida lanzada por el usuario tras las tandas 43 (métricas de presentación) y 44 (optimizador
> consume el snapshot). Una sola corrida validaba ambas:
> - `Comparar-Corridas.ps1 -Referencia 20260713_120916 -Corrida 20260713_131854` →
>   **VEREDICTO: IDENTICAS** (24 quality reports comunes, criterio cumplido).
> - `--banco 20260713_131854` → **OK — todo igual o mejora (0 mejoras, 24 iguales)**, exit 0.
> - Métricas nuevas pobladas y plausibles: P010 = 7 leaders (media 77,0 mm, máx 237,2),
>   alineación 81 %, 31 % migrado a 2 detalles (único plano con detalles); P008 = leader medio
>   más largo (108,2 mm); estructuras E01–E03 = alineación 77–88 %, sin métricas de detalle
>   (por diseño); piezas de pocas cotas = alineación 0 % (observación, no defecto).
>
> **Referencia vigente promovida a `20260713_131854`** (mismos scores que `20260713_120916` y
> sus `.quality.txt` incluyen las métricas de la 43ª, necesarias para ampliar el banco). El
> banco (score/errores/warnings) NO cambia — 24/24 iguales.

---

> **═══ 2026-07-13 (45ª tanda) — PUNTO 12 CERRADO: EL BANCO REGISTRA LAS MÉTRICAS (informativas) ═══**
>
> Último fleco del punto 12 del plan de evolución: el banco de pruebas registra las métricas de
> presentación y muestra sus deltas. **Decisión de diseño: NO son gating** — el veredicto/exit
> code del banco sigue dependiendo solo de score/errores/warnings (lección de la 39ª: el
> todo-o-nada castiga el progreso; son observaciones continuas cuya dirección "mejor" depende
> del contexto). Con esta tanda, las Fases 1–4 del roadmap del plan quedan COMPLETAS.
>
> - `QualityReportText.Parse` parsea la sección `Estadísticas:` → `QualitySummaryEntry.Statistics`
>   (param opcional; compatible con todos los constructores existentes).
> - `QualityBaseline`: `BaselineMetrics` + `FromStatistics` (lectura TOLERANTE: coma o punto,
>   sufijos «4 %», ilegible → null); 5 columnas CSV nuevas con decimales de PUNTO
>   (InvariantCulture: el banco es versionado — regenerarlo en otra máquina no debe cambiar el
>   diff); `ParseCsv` tolera el formato antiguo de 4 columnas (cabecera por prefijo) y celdas
>   vacías, y una métrica corrupta LANZA (regla de fallo alto intacta); `Compare` emite
>   `MetricDelta`s (tolerancia 0,05) solo si ambos lados tienen la métrica; `ToText` los lista
>   como "informativo, no afecta al veredicto".
> - Banco regenerado desde la referencia vigente `20260713_131854` (24 planos con métricas;
>   estructuras con celdas de detalle vacías). Infrastructure/App sin cambios.
> - **Validación**: 17 suites en verde (QualityBaselineTests +5 bloques, QualityRunSummaryTests
>   round-trip de estadísticas) · `--banco 20260713_131854` OK 24/24 exit 0 · `--banco
>   20260713_120916` (pre-métricas) OK exit 0 · `--banco 20260713_114808` (tanda 40) REGRESIÓN
>   E01/E02/E03 exit 1 + delta informativo real `densidad_pct 2→0` (E03) sin tocar el veredicto.
>   Sin cambios en el generador: no requiere corrida nueva.

---

> **═══ 2026-07-14 (46ª tanda) — FASE 5, PUNTO 15: PERFILES-OBJETO (`IPlaneProfile`) — código hecho, GATE PENDIENTE ═══**
>
> Gate YAGNI levantado por el usuario el 2026-07-13; esta tanda implementa el diseño traspasado
> en `plan de evolucion.md` § "Fase 5 en curso". **Matiz resuelto: interfaz MÍNIMA** (Name + Qa +
> FilterDimensions) — ISP/YAGNI: hoy no existe variación real de Layout/Export/Balloons/Views
> por perfil; la spec completa de la skill plane-profiles se ampliará cuando un perfil real la
> necesite, con implementación real detrás.
>
> - `src/Core/Rules/PlaneProfiles.cs` (nuevo): `IPlaneProfile` (Name, Qa, FilterDimensions),
>   `ManufacturingProfile` (delega en `DimensionProfileFilter.ApplyProfile(Manufacturing)` +
>   `QualityChecks.ForPart` — cero duplicación), `StructureProfile` (identidad + `ForStructure`;
>   las estructuras acotan por POSICIÓN, no Retrieve: no hay metadatos que filtrar),
>   `PlaneDocumentKind` (Part/SheetMetal/Structure) y `PlaneProfileSelector` (Part y
>   SheetMetal→Manufacturing — la chapa comparte el flujo de pieza hoy —, Structure→Structure,
>   forzable: un perfil explícito gana siempre).
> - Cableado (los 3 hardcodes previstos): `PartDimensionPipeline` recibe el perfil por ctor y
>   usa `_profile.FilterDimensions` (el emparejado metadato→cota sigue siendo por identidad de
>   referencia); `PartDrawingBuilder` y `StructureDrawingBuilder` usan `checks: _profile.Qa`.
>   El perfil se DECIDE donde se decide el tipo de documento (`DrawingCreator.CreatePartDrawing`
>   / `CreateStructureDimensionedDrawing`) y se INYECTA. La línea de log del filtro interpola
>   ahora `_profile.Name` ("perfil Manufacturing" en vez de "perfil de fabricación") — no es
>   línea clave del comparador.
> - Tests: `PlaneProfileTests` (Manufacturing filtra EXACTAMENTE igual que el filtro previo y
>   devuelve las mismas instancias — identidad de referencia; Structure no filtra; Qa por
>   perfil; selector + forzado) registrada en el runner — **18 suites en verde**. App/Core.Tests
>   compilan 0 warnings 0 errores.
> - **GATE PENDIENTE**: Desktop estaba ABIERTA (bloqueaba las DLLs del build de la solución) →
>   falta recompilar la SOLUCIÓN con Desktop cerrada y la corrida de validación del usuario:
>   IDENTICAS vs `20260713_131854` + `--banco` OK. Si no sale IDENTICAS → revertir la tanda
>   con git.

> **── 2026-07-14 (46ª, MEDIDA) — corrida `20260714_092522` vs `20260713_131854`: IDENTICAS ──**
> **24/24 quality reports idénticos + `--banco` OK (0 mejoras, 24 iguales, exit 0)** — mover la
> configuración a perfiles-objeto no cambió ninguna decisión, como exigía el gate. Matices:
> - El comparador no encontró `corrida.log` en ambas carpetas y comparó solo los quality
>   reports — que son el criterio del veredicto; las líneas clave de log son un extra 36ª+.
> - La referencia vigente **SIGUE siendo `20260713_131854`** y el banco no se regenera (la
>   corrida nueva no aporta nada que el banco necesite).
> Con esto, **la Fase 5 punto 15 queda CERRADA**; del roadmap restan los menores, la ampliación
> de `IPlaneProfile` cuando un plano real la pida, e IA/otros CAD (futuro).

---

> **═══ 2026-07-14 (47ª tanda) — guardia del multi-arranque MEDIDA: INOCUA; P019 NO recuperable por esta vía ═══**
>
> Objetivo: recuperar P019 (98→96 en la 38ª, atribuido entonces al multi-arranque). Dos
> iteraciones de la guardia de aceptación de reinicios en `DimensionLayoutOptimizer`, ambas
> puras en Core (`AcceptRestart` + `CountLineCrossings`) y con corrida:
>
> 1. **Umbral por margen** (un reinicio con más cruces exige mejora > `LineCrossingCost` por
>    cruce añadido) → corrida `20260714_094353` **IDENTICAS**: no recupera P019 (el ahorro
>    QA-invisible del reinicio supera cualquier margen razonable).
> 2. **Guardia QA-alineada** (definitiva, sin parámetros): un reinicio de menor coste solo gana
>    si no empeora lo QA-visible — violaciones DURAS primero (fuera de hoja / pisa vista /
>    solape) y, a igualdad, CRUCES; los ahorros invisibles (desplazamiento, leaders, eje) no
>    compran cruces por grandes que sean, pero arreglar una dura sí puede costar uno. El score
>    de QA del layout elegido queda MONÓTONO al aceptar reinicios. Corrida `20260714_095317`
>    **IDENTICAS + `--banco` OK 24/24**.
>
> **Hallazgo que corrige a la 38ª: los 2 cruces de P019 ya están en el ARRANQUE 0** (el descenso
> único) — ningún reinicio los introduce, así que ninguna política de aceptación puede quitarlos.
> La atribución de la 38ª (interruptores medidos en bloque, atribución por descarte) ya no
> describe el código actual. **Recuperar P019 exigiría trabajo de layout más profundo (por qué
> el descenso único cruza '70,00'/'95,40' con '52,20') — solo si el delineante lo pide.**
>
> **Decisión: la guardia SE QUEDA** — inocua medida 2× en el banco, 40 líneas puras con 7 casos
> de test (`LayoutMultiStartTests`), y elimina de raíz el modo de fallo real medido en la 38ª
> (comprar un warning visible con ahorros invisibles) para cualquier proyecto futuro. Las tres
> propiedades del multi-arranque (RestartCount=0 idéntico, mejor-de-N-nunca-peor en coste,
> determinismo) intactas. Referencia vigente sin cambios. Commits `ab05597`+`20a98e2`
> (tag `tanda-47`).

---

> **═══ 2026-07-14 (48ª tanda) — PLAN v3 punto 1: prefijo de log unificado + REFERENCIA PROMOVIDA ═══**
>
> El usuario SUSTITUYÓ `plan de evolucion.md` por el **plan v3** (6 puntos: prefijo, detalles sin
> recrear, vistas sin recrear, reglas semánticas, ampliar IPlaneProfile, StandardGrid a
> planner/executor) y ordenó ejecutarlo. Punto 1 en esta tanda:
>
> - Prefijo de log del pipeline de cotas unificado `[PartDrawingBuilder]` → `[PartDimensionPipeline]`
>   (35 literales; los 6 restantes son referencias reales a la clase en comentarios). Solo
>   observabilidad — sin cambio de comportamiento.
> - **Gate**: corrida `20260714_100243` **IDENTICAS** (24/24 quality reports) vs `20260713_131854`
>   + `--banco` OK 24/24 exit 0.
> - **Referencia vigente promovida a `20260714_100243`** — primera referencia CON `corrida.log`
>   desde la 42ª (la `_131854` no lo tenía: se lanzó desde Desktop), así que la comparación de
>   líneas clave vuelve a funcionar en futuras tandas. Banco regenerado (`--banco-crear`) sin
>   cambios de contenido (mismos scores y métricas).
> - Corridas de esta máquina ~6 min/24 planos. ⚠️ CORRECCIÓN (descubierta en la 49ª): la corrida
>   `20260714_100243` SÍ tuvo un crash RPC (0x800706BA) durante P022, resuelto por
>   `RunResilient` (relanzar+reintentar, quality final intacto) — pero dejó 2 líneas clave
>   extra del intento abortado en su corrida.log, que ensuciaban la comparación de logs de toda
>   corrida futura. Por eso en la 49ª la referencia se movió a `20260714_101423` (log limpio).

---

> **═══ 2026-07-14 (49ª-50ª tandas) — PLAN v3 COMPLETO EN CÓDIGO (puntos 2-6); VALIDACIÓN DE LOTE ORDENADA AL FINAL ═══**
>
> El usuario ordenó "aplica el resto de cambios antes de validar" y después "acaba el plan de
> evolución antes de validar" → los puntos 2-6 se implementaron en LOTE (excepción deliberada al
> un-cambio-por-corrida; cada punto en su commit para poder bisecar) y la corrida de validación
> se hace UNA al final.
>
> - **Punto 2 (49ª)** — instrumentación de subfases de `detalles` + medida de P010 (migrar 4,8 s,
>   plan 3,3 s, detect 1,8 s, densidad 1,2 s, **AddDetailView solo 252 ms** — el mecanismo
>   literal del enunciado, "reutilizar la vista de detalle", apuntaba a la parte BARATA; se
>   documenta y se optimiza lo caro). Optimización: `DetailEntrySet`/`ResolveAllEntries` — las
>   cotas locales se resuelven UNA vez por vuelta y detección+clústeres comparten el conjunto
>   (cada clúster re-escaneaba las curvas COM de su vista). La referencia se movió a
>   `20260714_101423` (gate del paso A: IDENTICAS + banco OK; log limpio).
> - **Punto 3** — vistas reutilizadas entre vueltas de la escalada, SOLO PartGrid (emparejado
>   por nombre, reescalar+recolocar, fallback a recrear ante cualquier fallo; interruptor
>   `DrawingLayoutHelpers.EnableViewReuseOnEscalation`). Chapas (mutan su set de vistas) y
>   estructuras (resuelven en una vuelta) conservan el borrado de siempre.
> - **Punto 4** — etiquetado semántico en el motor (`IDimensionTaggingRule`: «tolerancia» por
>   ±/ajuste ISO/límites apilados, «rosca» por M/G/UNC-UNF); las etiquetas se ACUMULAN y NUNCA
>   cambian la categoría primaria (contrato: planos idénticos), y viajan hasta
>   `DimensionMetadata.Tags` vía la normalización. Contacto→Assembly y control→QA quedan
>   pospuestos A PROPÓSITO: exigen contexto geométrico que el motor no recibe (kind+texto) y
>   añadir esa superficie sin consumidor real sería especulativo.
> - **Punto 5** — `IPlaneProfile` ampliado con Views/Export/Balloons/Details como miembros con
>   implementación por defecto (defaults = comportamiento actual; OCP: los perfiles declaran
>   solo lo distinto). El pipeline consume `Details` (gate de migración + umbral de densidad);
>   `SheetMetalProfile` propio que delega en fabricación, mapeado en el selector (el flujo de
>   pieza aún pasa Part — cableado del kind pendiente de evidencia real).
> - **Punto 6** — rejilla estándar a planner/executor: `PlanStandardGrid` (aritmética 1:1 de
>   `ComputeGridLayout`), `StandardGridViewSpecs` (identidad+orden de las 5 vistas — fuente
>   única) y `PlanStandardGridViews` en Core con tests a mano; `ComputeGridLayout`/`BuildViews`
>   quedan como fachada/ejecutor COM y la tabla `AllViews` desaparece de Inventor.
> - 18 suites de Core.Tests en verde; build 0/0. Commits por punto: `872303b` (2), `f53a15e`
>   (3), `7afbcf0` (4-5), `beae752` (6), + cableado de tags. Tags `tanda-49`/`tanda-50`.
> - **GATE DE LOTE PENDIENTE**: corrida IDENTICAS-o-mejor vs `20260714_101423` + `--banco`
>   exit 0 + tiempos de P010/P021/P006 (2-3 son de rendimiento; buscar «vista(s) reutilizadas»
>   en el log). Si falla, bisecar por interruptores (EnableViewReuseOnEscalation primero) y por
>   commits. Si mejora tiempos con scores idénticos, promover referencia + `--banco-crear`.

<!-- Nota: la entrada 51ª-52ª de abajo precede en el fichero a la medida de la 50ª (misma
     fecha, sesión continua); leer por los títulos, no por la posición. -->

