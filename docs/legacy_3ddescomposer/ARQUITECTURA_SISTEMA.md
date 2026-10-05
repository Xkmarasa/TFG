# Arquitectura del sistema — InventorDrawingAutomation

> **Mapa estructural de referencia** (generado 2026-07-20, 54ª tanda, verificado contra el código
> real fichero a fichero). Complementa — no sustituye — a:
> [CONTEXTO_PROYECTO.md](CONTEXTO_PROYECTO.md) (estado vigente), [HISTORIAL_TANDAS_1.md](HISTORIAL_TANDAS_1.md), [HISTORIAL_TANDAS_2.md](HISTORIAL_TANDAS_2.md) y
> [HISTORIAL_TANDAS_3.md](HISTORIAL_TANDAS_3.md) (bitácora) y [INVENTOR_BUGS.md](INVENTOR_BUGS.md) (semántica COM real).
> *(El plan de calibración automática se ejecutó entero en la 54ª y su documento se retiró del
> árbol — registro en [CONTEXTO_HISTORICO.md](CONTEXTO_HISTORICO.md) §documentos retirados.)*
> Mantenimiento: al mover/añadir un fichero o mando de calidad, actualizar aquí su entrada.
> **⚠️ Estado del documento (28ª, 05-08-2026)**: el cuerpo §1-§16 es el mapa de la 54ª (sigue
> siendo estructuralmente válido); **lo VIGENTE de la era FASE 100 está en las adendas §24-§28** —
> si una tabla del cuerpo contradice a una adenda, **gana la adenda más reciente** (y la tabla ⛔
> de CONTEXTO). Índice rápido de las adendas nuevas: **§25** adopciones 27ª + 100.5.5-R1 (el
> contrato cerrado) · **§26** estructura al contrato + la deriva del canario + el detector ·
> **§27** chapa al contrato (100.5.6) + el gemelo + `[HojaPlan]` · **§28** S1 en el bucle de
> escalada + la sonda de plegado + **el criterio de hoja corregido** (*crecer puede ganar
> Document*) · **§29** S1.1 (la válvula ruido/información: crecer si la PEOR vista gana un paso
> de hoja) + los ejes de plegado leídos (B3-observación) + el dueño de la atribución (hallazgo 4) ·
> **§30** B3 completo (`BendViewSelector`: `Required` por eje de plegado con el eje en MODELO
> desde los cilindros del cuerpo plegado · A/B positiva en Document · flag OFF esperando orden).

Solución `InventorDrawingAutomation.sln` (~150 ficheros, ~22.000 líneas): motor de generación
automática de documentación técnica para Autodesk Inventor 2027. De un `.iam` produce plano de
conjunto, planos de estructura (acotado + despiece con globos), planos individuales de pieza y
Excel de listado, con QA con score por plano y un sistema de calibración automática que aprende
del estilo del delineante.

---

## 1. Capas y regla de dependencias

```
Desktop (WPF)  ──┐
                 ├──►  App (CLI) ──►  Infrastructure (E/S disco) ──►  Core (dominio puro)
                 └──►  Inventor (ejecutor COM)  ─────────────────────►  Core
```

| Proyecto | Ficheros / líneas | Papel | Regla |
|---|---|---|---|
| **Core** | 68 / 6.400 | Dominio puro: planners, reglas, QA, calibración, snapshot | CERO dependencias COM; todo testeable en memoria |
| **Core.Tests** | 35 / 3.900 | Suite propia (sin framework); `Run()` por bloque, excepción = fallo | Solo cubre Core |
| **Inventor** | 29 / 9.600 | ÚNICO lugar donde vive la API COM; traduce decisiones de Core a llamadas reales | Nunca almacena COM; una escritura nativa por cota |
| **Infrastructure** | 9 / 440 | E/S de disco (CSV, Excel, logs); el parseo vive en Core | Nunca toca Inventor |
| **App** | 2 / 1.030 | CLI: parseo de verbos, orquestación de corridas y auto-calibración | — |
| **Desktop** | 6 / 620 | WPF (subconjunto: analizar + generar); hilo COM dedicado | — |

**Patrones transversales**: *planner/executor* (la decisión en Core con tests; la ejecución COM en
Inventor) y *anti-divergencia* (generador y QA consumen los MISMOS planners y `DimensionShape` —
lo que el optimizador penaliza es exactamente lo que el QA mide).

---

## 2. Flujos maestros

### 2.1 CLI (`App/Program.cs`)

Modos sin Inventor se despachan primero: `--resumen`, `--banco`, `--banco-crear`,
`--validacion [carpeta] [--umbral X]` (67ª: Validation Framework v2 completo sobre una corrida),
`--similitud`, `--patrones`, `--calibracion-pesos-crear`, `--casos <carpeta>` (90ª, PLS-4a:
biblioteca de casos CBR + patrones de plan desde *.decisions.json), y los del PKE (91ª):
`--pke-bundles`, `--pke-digest`, `--pke-minar`. Con `--generate`: el consumo del delineante va
ON por defecto (⭐I2 adoptado) — `--sin-delineante` lo apaga para mediciones A/B. Modos con Inventor: posicional `<ruta.iam>` +
`--generate`, `--resume [carpeta]`, `--restart-every N`, `--con-calibracion`, `--features`,
`--referencias-crear`, `--auto-calibrar --referencia <csv|carpeta> [--evaluaciones N] [--algoritmo cd|nm]`.
Salida: `output/<yyyyMMdd_HHmmss>/`; log doble (`logs/app.log` + `runFolder/corrida.log`).
**D8 (92ª-octies)**: antes de despachar nada se valida que TODOS los `--flag` estén en el catálogo
— uno desconocido (o el correcto contra un binario viejo) sale **exit 2 sin tocar COM** en vez de
caer al modo por defecto y abrir una sesión de Inventor huérfana; `--con-delineante` se acepta
como obsoleto con aviso.

### 2.2 Generación completa (`GenerateDrawings`)

1. `ReadOverallInfo` (tras `RunResilient`) → 2. plano de **conjunto** (globos de estructuras) →
3. por **estructura** reconocida: Acotado → Despiece → Piezas (prefijo `NN.NN_`) → Subestructuras
anidadas recursivas (Acotado+Despiece; piezas NO se regeneran) → 4. **piezas sueltas** →
5. `finally`: restaurar parámetros vigentes + `Resumen_Corrida.html/csv`.
Reutilización: `PartDrawingReuseTracker` copia los ficheros de piezas con la misma `PartSignature`.
Con `--con-calibracion`, antes de cada plano `ApplyCalibrationFor(familia)` aplica el mejor conjunto
aprendido de su familia (`FamilyParameterResolver` + `CalibrationParameterBinder`).

### 2.3 Plano de PIEZA (`PartDrawingBuilder` → `PartDimensionPipeline` → optimizador → QA)

1. Abrir modelo, clasificar chapa (`SheetMetalDrawingBuilder.TryClassify`), elegir hoja+escala (A3→).
2. **Bucle de escalada** (`DrawingLayoutHelpers.BuildViewsAndArrangeDimensionsWithSheetEscalation`),
   por cada hoja probada:
   - `buildViews`: tabla de pieza (`PartInfoTablePlanner`) + rejilla en L (iso + ortogonales,
     reuso de vistas por nombre) + `AdjustScalesToFit`.
   - `PartDimensionPipeline.Produce` (las 11 fases de cotas): Retrieve → Normalize (blinda
     `Dim.Text`) → clasificar (`DimensionClassificationEngine`) + filtrar por perfil
     (`FilterBySemantics`) → suelo semántico → dedup entre vistas (TransientKey + (tipo,valor)) →
     `ValidateAgainstGeometry` → radiales que faltan → ⌀ interiores → abanico concéntrico →
     **migrar clústeres densos a detalles** (`DetailClusterPlanner`+`DetailDimensionMigrator`) →
     contorno del blank (chapa).
   - Pre-orden (lineales por tamaño, angulares escalonadas) → **`DimensionLayoutOptimizer.Arrange`**
     (ICM determinista + multi-arranque con guardia) → si no cabe: layout alternativo / peldaño de
     redistribución (guardia `AcceptScaleReduction`) / crecer de hoja → `DimensionTextAligner` →
     `ApplyDimensionArrangement` (1 escritura por cota) → **`DrawingQualityAnalyzer.Analyze`**.
3. Post-QA de tabla → `SaveAs` → `.features.csv` + `.quality.txt` → `ReleaseInventorComPressure`.

### 2.4 Plano de ESTRUCTURA (`StructureDrawingBuilder`)

Rejilla estándar 4+1 vistas; `produceDimensions` = posiciones entre piezas (bbox de mundo →
`StructurePositionPlanner`: tramos por eje, round-robin entre vistas, par de anclas sin cruce o
sacrificio) + ángulos de montaje (`StructureAnglePlanner`, rotación real de la ocurrencia). Mismo
optimizador + QA; `UnionCoverage` penaliza tramos de unión sin cota. El conjunto profesional
acotado (perfil Assembly, sección A-A con señal de oclusión) reusa este motor.

### 2.5 Auto-calibración (`App/AutoCalibrationMode`)

Generar en `eval_NN/` → leer `.features.csv` → emparejar contra la referencia (nombre exacto
primero; si no, similitud ESTRUCTURAL `ReferenceLibrary.FindNearest`, umbral `MaxContextDistance
0,75`) → coste `SimilarityEngine` → `ParameterOptimizer` mueve los knobs del binder → al final
`ProfileLearner.Learn` por familia (mantener-o-mejorar) → `calibracion-perfiles.csv`; `finally`
restaura los vigentes SIEMPRE. **Con `--por-familia` (68ª)**: `FamilyParameterSearch` corre una
optimización POR FAMILIA (coste = media de sus planos; `--evaluaciones` = presupuesto por
familia) con las generaciones memoizadas por punto y compartidas entre búsquedas; cada familia
adopta SU mejor punto propio.

---

## 3. Core — dominio puro

### 3.1 Raíz, Model, Interfaces

- **`RepoPaths.cs`** — raíz del repo subiendo hasta el `.sln`.
- **`Model/`** (namespace `Core.Models`): `ComponentType` (enum de 9), `InventorComponentInfo`
  (DTO central: dims mm, flags IsAssembly/IsWeldment/IsSheetMetal, `Type`, `GenerateDrawing`,
  `ReferenceNumber`, bbox de mundo en cm), `AssemblyTree` (AllParts + Structures), `StructureInfo`
  (recursivo, `IsRecognizedStructure`), `PartGroup`, `DrawingJob` (rutas idw/pdf/dwg + PartsList),
  `ProjectJob`.
- **`Interfaces/`** (9): `IAssemblyReader`, `IComponentClassifier`, `IDrawingCreator`,
  `IDrawingExporter`, `IFileSystemService`, `ILoggerService`, `IReportExporter`,
  `IInventorConnector`, `IPartDrawingReuseTracker`.

### 3.2 Rules — clasificación, perfiles, identidad

| Fichero | Responsabilidad | Parámetros clave |
|---|---|---|
| `DimensionProfileFilter.cs` | Tipos base (`DimensionClassification`, `DimensionMetadata`) + filtro v1 legado (solo tests) | Manufacturing→{Manufacturing}; Inspection→{Manufacturing,Inspection} |
| `DimensionClassificationEngine.cs` | Rule Engine de clasificación básica + tags; `HasToleranceText` compartido con QA PRO | Reglas por prioridad: paréntesis→Reference (1.0) > radial→Manufacturing (0.9) > angular→Assembly (0.6) > default→Manufacturing (0.5); tags `tolerancia` (±, ajuste ISO, límites) y `rosca` (M/G/UNC) |
| `DimensionSemantics.cs` | Clasificador SEMÁNTICO: eleva básica+tags+contexto a `DimensionSemanticCategory` con `IsCritical`/`ShouldMigrateToDetail`/`ShouldBeOmitted`/**`Role`** (pla_sematica.md Fase 2 — 60ª: `SemanticRole` = "¿qué función cumple?", metadato puro, aún sin consumidor) | `SemanticPriority.CriticalWeightFloor = 3.0` (L44); `CreatorTags` `envolvente`/`funcional`; cadena: Reference→omitida (Role Derived); envolvente→crítica (Envelope); funcional→crítica (FunctionalInterface); Structure/Assembly→crítica (Positioning); tolerancia→Inspection crítica (Inspection); default→Manufacturing (Machining) |
| `SemanticRelationshipEngine.cs` | pla_sematica.md Fase 3 (61ª): descubre `RepeatedPattern` — cotas del mismo plano con igual `Name`+`Classification` — sobre la lista completa (no por cota aislada, SRP frente al clasificador) | `MinGroupSize = 2`; determinista (orden de primera aparición) |
| `SemanticRecommendationEngine.cs` | pla_sematica.md Fase 4 (61ª): traduce `RepeatedPattern` → recomendación "Agrupar patrón", confianza 1,0 (detección determinista, sin calibrar) | Solo traduce `RepeatedPattern`; sin datos de densidad/zona no fabrica más acciones |
| `SemanticReportBridge.cs` | pla_sematica.md Fase 5 (61ª): vuelca patrones+recomendaciones en Estadísticas del QA (`patron_semantico_N`/`recomendacion_semantica_N`) — nunca incidencias, score intacto; mismo contrato que `CalibrationReportBridge` (no pisa claves existentes) | Cableado real: `PartDrawingBuilder.cs` sobre `PartDimensionPipeline.LastKeptDimensionMetadata` |
| `SemanticQualityRules.cs` | pla_sematica.md Fase 7 (61ª): regla de QA semántico — ninguna cota `FunctionalInterface` debe estar `ShouldBeOmitted`. GATED a propósito: NO cableada en `DrawingQualityAnalyzer` (cambiaría el score sin corrida de calibración) | Por construcción del clasificador, nunca dispara hoy (verificado por test) — red de seguridad, no check activo |
| `ProductSemanticEngine.cs` | pla_sematica.md v3 Fase 1 (62ª): `ManufacturingMethod` (flags) deducido de `ComponentType` — única señal real; NO cubre Función/Zonas a nivel de pieza (sin reconocimiento de features) | SheetMetal→Cutting\|Bending, Weldment→Welding, Shaft→Turning, Profile→Cutting, MachinedPart→Machining, Commercial/StandardPart→Purchased |
| `ProductRelationshipEngine.cs` | pla_sematica.md v3 Fase 2 (62ª): relaciones entre COMPONENTES de un ensamblaje — reutiliza `PartGroupingEngine` (no reimplementa), traduce grupos ≥2 a `RepeatedComponent` | "Contacto" ya lo cubre `SemanticBridge.ContactDetector`, no se duplica |
| `DocumentationSemanticEngine.cs` | pla_sematica.md v3 Fase 3 (62ª): compone recomendaciones de componente (Fase 2) + de cota (`SemanticRelationshipEngine`/`SemanticRecommendationEngine`, 61ª) en `DocumentationRecommendation` unificadas | Solo Agrupaciones/Simplificación; NO decide vistas/escalas (sigue siendo Layout) |
| `PlaneProfiles.cs` | Perfiles v2 (`IPlaneProfile`): qué se muestra y qué QA aplica; nunca crean/clasifican. `PlaneProfileSelector`: Part→Manufacturing, SheetMetal→SheetMetal, Structure→Structure, Assembly→ProfessionalAssembly | `ProfileDetailConfig`: `MigrateDenseClusters=true`, `DenseDensityThreshold=0.35`, `MinDimsPerCluster=3`, `MaxDetailViews=3`, `LocalNeighborhoodFraction=0.12`, `AggressiveMigration=false`. `ProfileStyleConfig`: `LeaderCostFactor`/`OrderStrictnessFactor`=1.0. `ProfileSectionConfig`: `RequireOcclusionSignal=true`. `DefaultPriorityOrder`: Inspection>Functional>Overall>Structure>Assembly>Manufacturing>DetailCandidate>Reference |
| `FunctionalDimensionRegistry.cs` | CSV humano `cotas-funcionales.csv` (`pieza;valor_mm`) → tag `funcional` | `DefaultToleranceMm = 0.05` |
| `ComponentClassifier.cs` | Clasifica componente por ruta/nombre/flags (Commercial, StandardPart, Weldment, ...) | Sin test propio (hueco) |
| `PartSignature.cs` | Huella física (tipo+material+buckets de medidas, rotación-invariante) | `DefaultToleranceMm = 0.5` (bucket) |
| `PartGroupingEngine.cs` / `PartNumberer.cs` | Agrupación por firma / números de referencia (mismo nº = misma fila BOM y globo); estructuras NO se agrupan | — |

### 3.3 Layout — planners y optimizador (el corazón de la calidad)

| Fichero | Responsabilidad | Parámetros clave (valor, línea) |
|---|---|---|
| `SheetGeometry.cs` | Primitivas 2D: cruce de segmentos, Liang-Barsky, poligonizar arcos. **`SegmentsInside`/`OutsideOvershootCm`** (93ª): ¿la geometría DIBUJADA de una cota cabe en la hoja? — hasta la 93ª tanto el optimizador como el QA miraban solo la caja del TEXTO, así que el leader de un radio podía salirse del borde sin coste ni incidencia | `ArcMaxStepRad=0.35` (73), `ArcMaxSegments=36` (74) |
| `DimensionLayoutOptimizer.cs` | `LayoutBox` + **optimizador central** (ICM determinista, multi-arranque, guardias `AcceptRestart`/`AcceptScaleReduction` compartidas con QA) | Ver §7.1 (tabla de costes) |
| `DimensionShapes.cs` | Geometría que cada cota DIBUJA (Leader/Linear/Angular) parametrizada por desplazamiento; `ViewObstacles` (+`BlocksDimensionLines` para la tabla sólida) | `MinSegmentLength=1e-6` |
| `DimensionPriorityAnalyzer.cs` | Peso de desplazamiento por función | `GeneralWeight=3.0`, `ChainWeight=2.0`, `DefaultWeight=1.0`, `GeneralBandFraction=0.7` |
| `DimensionChainDetector.cs` | Union-find de cadenas de lineales | `AnchorToleranceCm=0.2`, `RowToleranceCm=0.8`, `ParallelTolerance=0.05` |
| `AnnotationDensity.cs` | Densidad de hoja (área + enriquecida con leaders/cruces) — GLOBAL | `DenseThreshold=0.35`, `LeaderCorridorWidthCm=0.4`, `CrossingPenaltyAreaCm2=4.0` |
| `SheetOccupancyGrid.cs` | Rejilla que localiza regiones libres (candidatas de reubicación) | `preferNobleZones` (arriba-derecha); celda/tope los fija el llamador |
| `LeaderPlanner.cs` | Puntuación de disposiciones de leaders | Cruce leader-leader 400, leader-curva 120, texto-texto 800, texto-curva 200 |
| `RadialFanPlanner.cs` | Abanicos de radiales concéntricos (+variante monótona para detalles) | `FanStepRad=0.6`, `FanTotalRad=2.44`, `FamilyRatio=2.5`, `FamilySeparationRad=0.5` |
| `RadialCandidatePlanner.cs` | ⌀ (agujero) vs radio (gran curvatura); vista menos cargada | `LargeCurvatureViewFraction=0.5`, `LargeCurvatureMinRadiusCm=10.0` |
| `ContourDimensionPlanner.cs` | ¿Envolvente ya acotada? ¿qué ejes faltan? (generador Y QA) | Banda 0.7–1.25, `DiscAspectRatioMax=1.3`, `MinOverallSpanCm=0.5`, `SpanMatchToleranceCm=0.1` |
| `StructureAnglePlanner.cs` | Qué inclinación merece cota angular; texto en bisectriz | `OrthogonalToleranceDeg=1.0`, `DedupToleranceDeg=0.1`, `MinAngularTextRadiusCm=1.5` |
| `StructurePositionPlanner.cs` | Tramos de unión por eje, reparto entre vistas, anclas sin cruce | `MergeTolCm=1.0`, `AxisAlignmentMinCosine=0.97` |
| `ViewLayoutPlanner.cs` | Celdas de vistas (rejilla en L de pieza; estándar 4 col + planta) | `PartIsoWidthFraction=0.30`, `cols=4` |
| `ViewIntentPlanner.cs` | Filtro de vistas por perfil + `SectionPlanner` (A-A corta Frontal, ocupa Trasera) | Manda el perfil |
| `PartInfoTablePlanner.cs` | Banda de información: columnas, escalado, soltado (`DroppableHeaders`: Ref./Masa/Descripción), truncado | Textos 0.40/0.30/0.30 cm, `CharWidthCm=0.30`, `MinColumnScale=0.6` |
| `DetailFencePlanner.cs` | Valla del detalle: centro/radio, expansión por densidad, zooms ISO 5455 | `ViewTargetCm=9.0`, `MinZoomFactor=1.8`, `MaxZoomFactor=6.0`, `MaxExpandedFenceViewFraction=0.35`, `StandardScales={5,3,2,1}` |
| `DetailMigrationPlanner.cs` | Mapeo valla→detalle (calibración de origen, emparejado por cercanía) | `BaseAnchorToleranceCm=0.3`, `AnchorTolerancePerZoom=0.08` |
| `SheetMetalLayoutPlanner.cs` | Celdas de chapa (Flat/Bent/Complex); fracciones desde `DrawingLayoutHelpers` (fuente única) | mínimo de celda 2.0 cm, iso 0.25·usableH |
| `DimensionTextAligner.cs` | 2ª pasada: alinear filas/columnas casi alineadas sin crear solapes | `snapTolerance`/`gap` del llamador |
| `SemanticBridge.cs` | `ContactDetector` (contacto por cajas 3D, regla anti-esquina) + `SemanticCalibrationAdvisor` (recomienda, no aplica) | umbrales del asesor en los `case` |
| `MinimalViewPlanner.cs` (90ª, E9) | DECISIÓN de vistas mínimas para fabricación: dado el uso real por vista + cotas sin vista + ejes sin cubrir → vistas necesarias, `SingleViewSufficient` (una + iso) y `NextViewToGrow`. SIN consumidores en generación (cableado = E9, gated a corrida — PLAN_VISTAS_MINIMAS.md) | `GrowthOrder` = Frontal→Lateral→Superior→Trasera; la iso nunca entra en la decisión |
| `BendViewSelector.cs` (30ª, B3) | Vista por EJE DE PLEGADO (espejo de `HoleViewSelector`): el ángulo de un pliegue se ve mirando A LO LARGO de su eje — el eje sale de las caras CILÍNDRICAS del cuerpo PLEGADO (espacio de MODELO, feature reader); punzonados filtrados por extensión ≤1,5×espesor; rolada = mismo caso (su cilindro manda); recuento 2 caras/pliegue como cross-check declarado. Consumo: `Required "Plegada"` al `ViewAuthorityEngine` bajo `EnableBendRequiredViews` (OFF, A/B positiva en Document — ADENDA §30); con OFF, dry-run (`plegado_required`) | `AxisAlignmentCos=0.94` (el de taladros) · `BendExtentThicknessFactor=1.5` · Z→Top·Y→Front·X→Right, desempate Z>Y>X |

### 3.4 Quality — QA (valida, nunca modifica)

| Fichero | Responsabilidad | Parámetros clave |
|---|---|---|
| `QualityReport.cs` | `QualityIssue(Severity, Category, Message, Weight∈[0,1])` proporcional; `QualityChecks.ForPart=(true,true,true)` / `ForStructure=(false,false,false)` | Score = 100 − Σ(penalización×peso) — los valores viven en `DrawingQualityAnalyzer` (§7.3) |
| `UnionCoverage.cs` | Cobertura de tramos de unión por eje (estructuras); error con peso = fracción faltante | categoría `cobertura-union` |
| `LayoutMetrics.cs` | Estadísticas de presentación (leaders, alineación) — nunca penalizan | — |
| `QualityProfessionalRules.cs` | Reglas PRO-01..16 de oficio → warnings `pro-*` VISIBLES, sin score, excluidos del gating | `AuxLongCm=10.0`, `AuxShortCm=0.5`, `MisalignmentMinCm=0.1`, `DispersionCm=15.0`, `MaxFindingsPerCategory=3` |
| `QualityRunSummary.cs` | Parser inverso de `.quality.txt` (`QualityReportText.Parse`), orden peor-primero, `ProWarningCount` | — |
| `QualityBaseline.cs` | Banco "mantener o mejorar": regresión si score baja o errores/warnings-gating suben; `gatingWarnings = total − pro`. Métricas informativas (12 col CSV, retrocompatible con 10) | `MetricDeltaTolerance=0.05` |
| `QualityMetricsModel.cs` / `QualityMetricCatalog.cs` / `QualityVersioning.cs` / `QualityMetricCollector.cs` | **Sistema integral de métricas (86ª-quater)**: resultado multinivel por plano (5 scores + coste, TODOS informativos), catálogo declarativo peso 0, versionado+compatibilidad, hard-gate-evaluator SIN gates activos, collector snapshot/vector→métricas (ausente=NotAvailable). Artefactos `.quality.json`/`.metrics.csv` (exporter, atómicos). Fases restantes: PENDIENTES §F1e | Pesos 0 (D7); score oficial intacto |
| `QualityDiagnosisEngine.cs` | pla_sematica.md v3 Fase 7 (62ª): agrega `Issues` por categoría+gravedad, `Summarize()` da la causa DOMINANTE en una frase — "por qué", no solo "qué". Puro, nunca toca el score | Cableado (70ª) en ambos builders tras el Rescore final |
| `HierarchicalScores.cs` (90ª, J1 de PLAN_SCORES_JERARQUICOS) | `HierarchicalScoreEngine`: clasifica las incidencias en 3 ejes (Normativa=duplicados/redundancia/consistencia/fuera-de-hoja/tabla-colocacion · Fabricación=cobertura*/acotacion-general/fun-*/sem-* · Layout=resto y lo DESCONOCIDO), `NormativeViolations` como LISTA y veredicto jerárquico (DESCARTAR/PENALIZAR/VÁLIDO). INFORMATIVO: cableado aditivo en `PartDrawingBuilder` (Estadísticas `score_normativo/fabricacion/layout` con el Rescore OFICIAL por eje + `veredicto_jerarquico`); score oficial y banco intactos — el gate real es J2 | Lo no clasificado jamás filtra; Info nunca cuenta |

### 3.5 Calibration — aprender del delineante (informa, nunca aplica solo)

| Fichero | Responsabilidad | Parámetros clave |
|---|---|---|
| `FeatureVector.cs` | Vector clave→valor de un plano; CSV `;` punto decimal, fallo alto | — |
| `FeatureExtractor.cs` | `SheetSnapshot` → ~48 métricas (estructura, ocupación, leaders, tipografía, visuales Fase 9). MISMO extractor para generado y referencia | `AlignmentToleranceCm=0.2`, `LongLeaderCm=10.0` |
| `SimilarityEngine.cs` | Coste ponderado entre vectores; pesos versionables (`calibracion-pesos.csv`) | Defaults: cruces/solapes 5×, leader_larga 4×, leader_media/densidad/separación 3×, alineación/equilibrio 2×, peso 0 = excluida (área, curvas, círculos) |
| `ParameterSpace.cs` / `ParameterOptimizer.cs` | Espacio de búsqueda (`ParameterDefinition` con límites/paso/entero, `ParameterSet`, caché por clave canónica) + descenso coordinado y Nelder-Mead deterministas | `OptimizationSettings(MaxEvaluations=24, MinStepFraction=0.05)` |
| `PartFamilyClassifier.cs` | `PartFamily` (Placa/Eje/Brida/Soporte/Chapa/Estructura/Conjunto) por reglas ordenadas con razón | `SlenderRatio=4.0`, `CompactSectionRatio=2.0`, `ThinRatio=8.0`, `SquarishRatio=1.6`, `FlangeMinHoles=4` |
| `ProfileLearner.cs` | Calibración POR FAMILIA, mantener-o-mejorar; persistencia `calibracion-perfiles.csv` | — |
| `FamilyParameterSearch.cs` | **Búsqueda SEPARADA por familia (68ª, ampliación nº6)**: una optimización por familia sobre `ParameterOptimizer`, generaciones memoizadas por punto canónico y COMPARTIDAS entre búsquedas (una generación → costes de todas las familias); familia ausente en un punto = coste máximo (nunca se adopta) | Presupuesto por familia = `OptimizationSettings.MaxEvaluations`; familias = las del punto inicial |
| `FamilyParameterResolver.cs` | Al generar (`--con-calibracion`): aprendido FUSIONADO sobre vigentes, o vigentes; expone `Baseline` para restaurar | — |
| `ReferenceLibrary.cs` | Biblioteca del delineante (`calibracion-referencias.csv`, formato largo); `FindNearest` por CONTEXTO estructural (nunca presentación). **Dos niveles (86ª-bis)**: métrica `proposito_montaje` (0=.ipt comercial, 1=.iam montaje) en el vector → FRONTERA DURA en el emparejamiento (declarados y distintos jamás casan; ausente = compatible); la estampan `DrawingFeatureReader` (modelo referenciado por la vista) y `DrawingFeatureExporter` (tipo de componente) | `ContextMetrics` = vistas/cotas/círculos/escala/área; `PurposeMetric` peso 0 siempre |
| `PatternAdvisor.cs` | Descubre patrones umbral en la biblioteca — solo informa | `MinConfidence=0.9`, `MinSupportPerSide=3` |
| `CalibrationReportBridge.cs` | Vuelca métricas curadas (cruces_aprox, solapes_texto, equilibrio…) en las Estadísticas del `.quality.txt`; score intacto | — |

### 3.6 Snapshot — la frontera con COM

`SheetSnapshot.cs` (modelo inmutable de UNA hoja: `ViewInfo`/`DimensionInfo`/`CurveInfo`/`SheetInfo`;
**cm y radianes en todo**), `SnapshotQueries.cs` (`OwnerViewIndex`), `CurveObstacles.cs` (segmentos
que cada curva OCUPA; radio en papel), `DimensionLayoutInput.cs` (lo que el optimizador necesita
por cota; la MISMA `DimensionShape` que analiza el QA). La capa Inventor lee COM **una vez**
(`SnapshotReader`) y a partir de ahí clasificación, semántica, perfiles, QA y calibración operan
puros — un plano de referencia externo se mide con el mismo código que uno generado.
**C2/E7 (90ª)**: `ViewKind` gana `Section` y `SnapshotReader.ClassifyView` tipifica por COM REAL
— sección por `DrawingView.ViewType` (`kSectionDrawingViewType`) e ISO por la CÁMARA
(`ViewOrientationType` kIso* + respaldo Eye→Target), nunca por nombre. Cambia SOLO la medición
(vistas_orto, fingerprint, decisiones); la generación no lee `Kind` en ningún punto del pipeline.

### 3.6d Learning — biblioteca de casos CBR (90ª, PLS-4a / Profesor P1-P2-P4-P6)

`Core/Learning/` — el CASO formal del Case-Based Reasoning (PLAN_PROFESSIONAL_LEARNING_SYSTEM.md
+ PLAN_PROFESOR_DELINEANTE.md). Puro, informativo; el consumo en generación es E2 (gated):

| Fichero | Papel |
|---|---|
| `DrawingCase.cs` | `PieceClass` (ficha P1: familia+extensión+contexto observable; features 3D con PLS-3) + `AcotationPlan` (plan mental P2, con señales NEGATIVAS `UnusedStandardViews`) + `DrawingCase` (clase→plan) |
| `AcotationPlanReconstructor.cs` | Decisiones → plan: vista principal por concentración, datums por moda de `ReferenceGeometry`, esquema Chain/Baseline/Mixed desde la firma, composición del fingerprint (C2/E7) con respaldo para JSON antiguos |
| `CaseLibrary.cs` | `FindSimilar` top-N determinista (familia dura `FamilyMismatchPenalty=10` + FRONTERA de extensión .ipt/.iam como `proposito_montaje` + contexto relativo) y `Vote` (P6: votación por aspecto; sin señal = no vota) |
| `PlanPatternMiner.cs` | Patrones POR FAMILIA con % (`MinSupport=8`, `MinConfidencePct=75`) + `Exceptions()` — aísla discrepantes (antesala del ExceptionMiner P5, gated a PLS-3) |

CLI: `--casos <carpeta> [--modelos <raíz>] [--solo-fabricacion]` → `casos.json` +
`patrones-plan.json` junto al dataset (raíz intacta).

### 3.6b Geometry3D / Features / GeometryRelations — Feature Recognition (82ª-84ª, FeatureRecognition.md)

Subsistema de feature recognition: capa pura (82ª) + adaptador COM (83ª) **VALIDADO en corrida real**
(84ª, escalera: agujeros/patrones/caras de apoyo reconocidos, sin regresión). La geometría 3D real
entra SOLO por `InventorFeatureReader`; los motores puros nunca ven COM. Todo ADITIVO (no cambia
geometría ni score):

| Fichero | Papel |
|---|---|
| `Geometry3D/Vec3.cs` | Vector 3D puro: dot/cross/paralelo/perpendicular/distancia a recta |
| `Geometry3D/Body3D.cs` | Modelo NEUTRAL: `Face3D` (plana/cilíndrica/cónica; la señal topológica — IsInternal/IsThrough/"rosca" — la pone el LECTOR), `Edge3D`, `Body3D` |
| `Features/HoleRecognitionEngine.cs` | Cara cilíndrica interna → `HoleFeature` (Ø/prof/pasante-ciego-roscado/posición/eje) |
| `Features/PatternRecognitionEngine.cs` | Agujeros del mismo Ø → patrón LINEAL (colineal, paso uniforme) o CIRCULAR (equidistantes); mínimo 3 |
| `Features/FunctionalSurfaceRecognitionEngine.cs` | Plano grande → APOYO; con ≥2 taladros perpendiculares → cara de MONTAJE |
| `Features/ChamferAndFilletRecognitionEngine.cs` (85ª-bis) | Transiciones §3.3: FILLET = cara cilíndrica EXTERNA r≤1 cm (eje grande NO); CHAMFER = cara plana pequeña (<15 % de la mayor) OBLICUA a las normales dominantes. `FeatureSignal.ChamferCount/FilletCount` (defaults 0) |
| `Features/PocketAndBossRecognitionEngine.cs` (85ª-ter, evolucion §4) | CAJERA = ciego más ancho que hondo (Ø≥2·prof, Ø≥1 cm); RESALTE = cilindro externo corto (≤1·Ø, radio (1,5] cm). `FeatureSignal.PocketCount/BossCount` (defaults 0). Candidatos por proporciones (sin adyacencia) |
| `Features/ShaftRecognitionEngine.cs` (85ª-ter, evolucion §6) | Tramo de EJE = cara cilíndrica externa ESBELTA (longitud ≥1,5·Ø, radio ≥1 cm) → `ShaftFeature` — la señal de las aristas de transmisión |
| `GeometryRelations/GeometricRelationEngine.cs` | Paralelo/perpendicular (planos), coaxial (cilindros) |
| `Rules/FeatureSemanticBridge.cs` | Features → `FeatureSignal` (críticos = roscados+montaje) + recomendaciones "Agrupar patrón de taladros"; `EngineeringIntent.CriticalFeatureCount` |
| `Rules/FeatureGraphBridge.cs` (83ª, ampliado 85ª-bis/ter) | Taladros COAXIALES ENTRE componentes → aristas `ProductRelationKind.Geometric` de MONTAJE para `ProductGraph.WithEdges`. Une por: Ø comparable (±0,2 cm), señal de ROSCA (`HoleKind.Threaded`), o banda de PAR TORNILLO menor/mayor ∈ [0,6, 0,98] (roscado/tap-drill + agujero de paso). **`DiscoverTransmissionEdges` (85ª-ter, evolucion §6)**: eje (`ComponentShafts`) en alojamiento coaxial de AJUSTE (Øeje/Øbore ≥0,9, entra con juego) → arista `Transmission` |
| **`Inventor/InventorFeatureReader.cs`** (83ª, capa COM; rosca 85ª-bis) | Adaptador `SurfaceBody→Body3D`: caras planas (normal/punto/área) y cilíndricas (eje/radio/área→extensión); INTERNO por la normal (`SurfaceEvaluator.GetNormalAtPoint`, respaldo por tamaño); PASANTE por extensión vs grosor; **ROSCA** por árbol de features (`Face.CreatedByFeature` = `ThreadFeature` o `HoleFeature.Tapped` → tag "rosca"; pendiente validar en corrida). Interruptor `Enabled` (REVERT false). Cableado en `PartDrawingBuilder` (señal 3D→intención+Estadísticas) y `DrawingCreator` (grafo geométrico del despiece) |

### 3.6c Dimensioning — Professional Dimensioning Engine (86ª, siguientes.txt)

Capa del CRITERIO de acotación («¿qué información transmitir y desde qué referencias?» antes de
colocar cotas). Todo puro, aditivo (Estadísticas/log/vector; score y geometría intactos); el
consumo que cambie la salida está gated a corrida (PENDIENTES §F.1a):

| Fichero | Papel |
|---|---|
| `Dimensioning/DatumSelectionEngine.cs` | Referencias A/B/C desde la señal 3D: A = cara de MONTAJE mayor > plano de APOYO > cara plana mayor; B = plano mayor ⊥ A; C = eje (tramo de eje > roscado mayor > agujero mayor). Sin señal → `DatumPlan.Empty` |
| `Dimensioning/DimensionSchemePlanner.cs` | Esquema BASELINE/CHAIN desde `EngineeringIntent`: toleradas/críticas→Baseline; chapa (corte/plegado) sin inspección→Chain; montaje→Baseline; neutro→Baseline |
| `Dimensioning/SnapshotDimensionChains.cs` | Cadenas + grupos baseline sobre el plano DIBUJADO (snapshot): anclaje compartido + paralelismo + fila por posición del TEXTO (`AnchorToleranceCm=0.2`, `RowToleranceCm=0.8`, `MinBaselineGroupSize=3`). Complementa al `DimensionChainDetector` del optimizador |
| `Dimensioning/RedundancyAdvisor.cs` | «¿Aporta información nueva?»: cadena-cerrada (ISO 129, suma de eslabones ≈ lineal que abarca sus extremos, `SumToleranceCm=0.05`) + valor-repetido (≥3 mismo tipo+valor). Solo informa |
| `Dimensioning/DimensioningDna.cs` | ADN de acotación por hoja (cotas/vista, composición, cadenas, % encadenadas, grupos baseline, direcciones H/V) + `Compare` con penalización RELATIVA por magnitud (pesos 1 — primar exige medida, D7) |
| `Dimensioning/ProfessionalDimensioningEngine.cs` | Compone Intent (motor existente) → Datums → Esquema en `DimensioningStrategy` (Estadística `estrategia_acotacion`) |
| `Dimensioning/DimensioningReportBridge.cs` | Estadísticas `adn_acotacion` + `redundancia_avisos`/`redundancia_N` (contrato de los bridges: nunca pisa claves, score intacto). Lo llama `DrawingFeatureExporter` (pieza Y estructura) |

`FeatureExtractor` emite además 5 métricas **`adn_*`** (cadenas, % encadenadas, grupos
referencia, direcciones H/V) con **peso 0** en `SimilarityWeights.Default` — no puntúan en el
coste vigente ni tras regenerar la biblioteca (A2) hasta que el usuario decida primarlas.

### 3.7 Validation — Validation Framework v2 (bancos por capa)

`Core/Validation/` (65ª, plan_preubas.md §8): valida cada capa por separado. Tipos base en
`ValidationTypes.cs` (`ValidationOutcome` Pass/Fail/**Skip**, `ValidationFinding`,
`ValidationBankReport` con `Accuracy = Pass/(Pass+Fail)`, `ValidationReport` global,
`IValidationBank<TCase>`). Los Skip = comprobaciones no evaluables hoy (dependen de corrida o de
un motor que no existe) — no penalizan. Un banco = una responsabilidad:

| Banco | Fichero | Dominio puro | Valida |
|---|---|---|---|
| Regression | `RegressionValidationBank.cs` | adaptador | Traduce `BaselineComparison` (banco Nivel 3) al informe global |
| Semantic | `SemanticValidationBank.cs` | ✅ | `ProductSemanticEngine` (método de fabricación); Función/Zonas = Skip |
| Planning | `PlanningValidationBank.cs` | ✅ | Decisiones de `DocumentPlanner` (migrar detalles, reservar BOM) |
| Layout | `LayoutValidationBank.cs` | ✅ | Umbrales pass/fail (solapes/cruces/separación/margen) vía `FeatureExtractor`; **`RunOnVectors` (67ª)**: mismas comprobaciones sobre los `*.features.csv` de una corrida (hojas reales, sin Inventor); `LayoutThresholds.AcceptedReference` = máx 3 solapes (peor plano aceptado, `20260722_072308`) |
| ProfessionalReference | `ProfessionalReferenceBank.cs` + **`ProfessionalReferenceLibraryAdapter.cs` (67ª)** | ✅ | CABLEADO a `calibracion-referencias.csv` (227): empareja por nombre o `ReferenceLibrary.FindNearest` (≤0,75; sin referencia = Skip), puntúa con `SimilarityEngine`; `DefaultMaxCost = 440` MEDIDO (peor caso aceptado 424,9 + ~3 % de margen, con la biblioteca de los 227 puntuando; el `320` fue el histórico de la biblioteca vieja, peor caso 311,0) |
| Decision | `DecisionValidationBank.cs` | ✅ | Situación→decisión sobre `SemanticRelationship/RecommendationEngine`; densidad→detalle = Skip |
| Calibration | `CalibrationValidationBank.cs` + **`CalibrationRunAdapter.cs` (90ª, D3)** | ✅ | **CABLEADO**: `--validacion` sobre una carpeta con `eval_NN` agrega score medio (.quality.txt) + solapes medios (features) por evaluación y juzga LA ADOPCIÓN (vigente = 1ª evaluación vs MEJOR candidato posterior, desempate por solapes) con mantener-o-mejorar. 1ª ejecución real (corrida 20260727_225300, 73 evals): score PASA, solapes +0,01 → Fail honesto |

`ValidationFramework.RunPureDomain(SeedValidationBanks.All)` corre los 4 bancos puros con sus
casos semilla (`SeedValidationBanks.cs` = el contenido inicial de los bancos, en código) y agrega
en un `ValidationReport`; `.With(...)` añade los bancos gateados. Cubierto por
`ValidationFrameworkTests`. **No hay CI/CD**: "cada build corre los bancos" = ese bloque de test.

---

## 4. Inventor — capa ejecutora COM

### 4.1 Orquestadores

- **`DrawingCreator.cs`** — fachada `IDrawingCreator`. Genera CONJUNTO y despieces (A0 fija,
  globos con cadena de fallback arista→nota-bbox→nota-sin-globo, `EnsurePartsListForBalloons`
  obligatorio off-sheet); delega pieza en `PartDrawingBuilder` y estructura/conjunto-profesional
  en `StructureDrawingBuilder`. Consts A0: globo 1.4/2.6 cm, tabla 1.1/0.9/0.8, `BalloonSpacingCm=3.0`.
- **`PartDrawingBuilder.cs`** — orquestador del plano de pieza (flujo §2.3). Post-QA de tabla:
  `CorrectPartInfoTablePlacement` → `ResolveFinalTableOverlaps` (holguras 0.10/0.15 cm) →
  `ApplyPartInfoTableChecks` + `Rescore`.
- **`StructureDrawingBuilder.cs`** — plano de estructura (flujo §2.4). `MinimumEdgeLengthCm=0.3`,
  `_minEdgeLengthCm≈1.5` (recalculado por pieza), `AngleMatchToleranceDeg=0.75`,
  `MaxAngularDimensionsPerView=4`. `LogContactPairs` = contacto v1 (solo observabilidad).
- **`SheetMetalDrawingBuilder.cs`** — chapa: clasifica Flat/Bent/Complex, vistas por desarrollo,
  nota de espesor/material; reusa vistas por nombre entre vueltas de escalada.

### 4.2 Pipeline de cotas

- **`PartDimensionPipeline.cs`** — coordina las 11 fases de cotas (§2.3.2). Consts:
  `GeometryMismatchToleranceCm=0.01`, `DegenerateDimensionToleranceCm=0.0005`,
  `ConcentricCenterToleranceCm=0.5`, abanico `π/12`×3 pasos. Mutables calibrables:
  `EnableSemanticLayoutPriority=true`, `DetailTargetSheetFraction=0.5`.
  `LastKeptDimensionMetadata` (pla_sematica.md Fase 5, 61ª): metadatos de dominio de la vuelta
  final que sobrevivieron el filtro de perfil — mismo criterio de "última vuelta" que
  `LastDetailMigratedCount`; lo lee `PartDrawingBuilder` para `SemanticReportBridge`.
  **`Produce(..., ProfileDetailConfig detailPolicy)`** (pla_sematica.md v3 Fase 5, 64ª): la
  política de detalles ya NO se lee de `_profile.Details` aquí — la MANDA el `DocumentPlan`
  (`docPlan.DetailConfig`) y el pipeline la ejecuta. El QUIÉN decide cambió (plan, no layout);
  el QUÉ (los valores) es idéntico por construcción.
- **`DetailClusterPlanner.cs`** — detección de clústeres densos (`DetailClusterMinDims=3`,
  relajado a 2 si saturada/aggressive; vecindario `0.12`·lado) y plan de valla (delega en
  `DetailFencePlanner`).
- **`DetailDimensionMigrator.cs`** — migra el clúster + toda cota fresca contenida en la valla
  final; recrea sobre el detalle (identidad `TransientKey`, mapeo calibrado de reserva), abanica
  monótono, borra el original SOLO si la recreada verifica su valor.
- **`DetailAnchorResolver.cs`** — correspondencia padre↔detalle (`ParentMatchToleranceCm=0.35`).
- **`DetailMigrationEntries.cs`** / **`PartBuildContext.cs`** — tipos compartidos / estado mutable
  de una generación (tabla + detalles vivos entre vueltas).

### 4.3 Hub compartido y QA

- **`DrawingLayoutHelpers.cs`** (~2.280 líneas) — hub: hoja/escala (`ChooseSheetSizeAndScale`,
  `RescaleForLargerSheet`), vistas (`BuildPartGridViews`, `BuildStandardGridViews`,
  `AdjustScalesToFit` — solo REDUCE), cotas (pre-orden, `ComputeDimensionArrangement` → puente al
  optimizador de Core, `ApplyDimensionArrangement`, rescates), **bucle de escalada** completo,
  higiene COM (`ReleaseInventorComPressure` = GC + `CloseAll(UnreferencedOnly)`), plantillas.
  Mandos en §7.2.
- **`Quality/DrawingQualityAnalyzer.cs`** — QA de solo lectura antes de `SaveAs`; mide contra la
  MISMA geometría que optimizó el layout. Chequeos: fuera-de-hoja, solapes, cruces, duplicados,
  redundancia, consistencia geométrica, cobertura (agujeros/radios/envolvente/uniones), tabla,
  reglas `pro-*` (interruptor `EnableProfessionalRules=true`, REVERT false). Penalizaciones en §7.3.

### 4.4 Utilidades COM, lectura, exportación, sesión

- **Atómicas**: `InventorSheet` (borde/título/útil), `InventorViews` (cajas/centros/salidas
  radiales), `InventorTables`, `InventorDimensions` (`TryTextBox` blindado), `SnapshotReader`
  (COM → `SheetSnapshot`/`DimensionLayoutInput`, una pasada).
- **Modelo**: `AssemblyReader` — **F23 (91ª): recorrido ITERATIVO con pila explícita en el heap**
  (`VisitItem`/`CloseItem`; hijos apilados en orden inverso = orden de visita idéntico al
  recursivo, cierre de subestructuras en post-orden; `MaxTraversalDepth=128` convierte un ciclo
  hipotético en AVISO, jamás stack overflow — el crash 0xC00000FD del Inkjet). Un `.iam` nunca
  produce dos `StructureInfo`. ⚠️ Stress de validación PENDIENTE (triple canario en
  SIGUIENTE_SESION.md FRENTE 2). `PartReader` (masa, chapa, espesor).
- **Exportación/calibración**: `DrawingExporter` (PDF translator + DWG SaveAs),
  `DrawingFeatureExporter` (features + bridge al informe; `EnableFeatureExport=true`, REVERT false),
  `DrawingFeatureReader` (mismo extractor sobre `.idw` existentes),
  **`CalibrationParameterBinder`** (catálogo de 12 knobs tras la 59ª, único escritor legítimo de los mutables — §7.2).
- **Sesión**: `InventorConnector` (arranque con `SilentOperation` + watcher), **`InventorJobRunner`**
  (`RunResilient`: health-check pre-job con relanzamiento gratis, guardia de memoria
  `MaxInventorWorkingSetBytes=8 GB` mutable, reintentos `MaxRelaunches=3`/`MaxTransientRetries=3`
  con backoff, relanzamiento forzado de último recurso), `InventorDialogWatcher` (Win32 cada
  400 ms: "software graphics"→OK, "resolve link"→Cancelar).
- **Instrumentación**: `BuildProfiler` (tiempos por fase), `SheetUpdateMeter` (contador de
  `sheet.Update()`, la llamada COM más cara).

---

## 5. Infrastructure — E/S de disco

CSV para Excel español = BOM UTF-8 + `;`. Parseo en Core; aquí solo E/S.

| Fichero | Lee/escribe | Fallo |
|---|---|---|
| `ExcelExporter.cs` | `Listado_Piezas.xlsx` (ClosedXML) | propaga |
| `PartDrawingReuseTracker.cs` | copia `.idw/.pdf/.dwg` por `PartSignature` | copia ausente se omite |
| `LoggerService.cs` | consola + N ficheros (`app.log` + `corrida.log`) | destino roto se traga sin tumbar |
| `QualityRunReader.cs` | lee `*.quality.txt` recursivo | ilegible se omite con aviso |
| `QualityRunSummaryWriter.cs` | `Resumen_Corrida.csv/.html` (peor primero, colores) | sin reports → null |
| `QualityBaselineFile.cs` | `banco-pruebas.csv` (crear/validar) | ausente → null (error de uso) |
| `FeatureVectorFile.cs` | `*.features.csv` (identidad = nombre de plano) | ilegible se omite con aviso |
| `CalibrationFiles.cs` | `calibracion-pesos.csv` (ausente→defaults con aviso), `calibracion-referencias.csv` (corrupto=fallo ALTO), `calibracion-perfiles.csv` (ausente=vacío; corrupto=fallo ALTO) | ver cada uno |
| `FileSystemService.cs` | utilidad genérica (sin consumidores actuales) | — |

---

## 6. App y Desktop

- **`App/Program.cs`** — catálogo CLI completo y flujo maestro (§2.1–2.2).
- **`App/AutoCalibrationMode.cs`** — ciclo de auto-calibración (§2.5); `MaxContextDistance=0.75` mutable.
- **Desktop** — WPF "J-TEC Material Handling": selección de ficheros, Analizar (Excel) y Generar
  planos (réplica del flujo CLI SIN calibración/reanudación/resumen/reinicio preventivo).
  `InventorThread` (hilo COM dedicado — reutilizar `Application` entre hilos da E_FAIL),
  `UiLoggerService` (fichero + UI). Pendiente de ergonomía (plan v5 Fase 5).

---

## 7. MAPA DE MANDOS DE CALIDAD (lo que se puede afinar)

> ⛔ **Las justificaciones que citan PLANOS CONCRETOS (P010, P015, P019…) NO son criterio hoy**
> (orden del usuario, 93ª): se midieron con el sistema **prematuro** —banco pequeño, sin señal
> E7, sin partición por nivel, corpus con un 22 % de copias— y solo se conservan para explicar
> POR QUÉ un valor está donde está. **Ningún knob se mueve ni se mantiene por ellas**: cualquier
> cambio exige medida NUEVA con el banco, la biblioteca y el corpus vigentes.

### 7.1 Función de coste del optimizador (`DimensionLayoutOptimizer.Settings`, defaults)

| Coste | Valor | Efecto |
|---|---|---|
| `OutOfSheetCost` | 10000 | fuera del borde útil (+conflicto duro) |
| `ViewOverlapCost` | 4000 | pisa geometría de vista/tabla (+duro) |
| `DimensionOverlapCost` | 2000 | solape de textos de cota (+duro) |
| `LineCrossingCost` | 800 | cruce de geometrías (warning QA) |
| `OrderInversionCost` | 600 (vigente 1500 vía knob) | jerarquía de anidadas invertida |
| `LeaderLengthHighCost` | 450 (vigente 700 vía knob) | leader >10 cm; tramos 60/180 en 3–6/6–10 cm |
| `SecondaryAxisCost` | 25 | eje no natural |
| `DisplacementCostPerCm` | 12 | alejamiento del origen |
| `ComfortDepthCostPerCm` | **12** ⚠️ *(esta tabla decía 0 «confort OFF» hasta la 27ª: caducado — el confort está ACTIVO; su A/B de subirlo a 36 salió negativa en la 98ª y volvió a 12)* | profundidad >3 cm × peso |
| `LocalPressureCost` | **60** ⚠️ *(esta tabla decía 0 hasta la 27ª: caducado — ⚡79ª ACTIVADO por el usuario a 60, valor bajo; a 150 sí regresó P010 94→88 en la 66ª; radio 6 cm)* | presión local: reparte zonas cargadas |
| `RestartCount` | 0 (vigente 4) | multi-arranque con guardia `AcceptRestart` |

Regla de oro de la jerarquía de costes: `solape (2000) > jerarquía (1500) > cruce (800) >
leader alto (700) ≥ presión local (tope 400) > confort/desplazamiento (12/cm)` — deshacer un
defecto visible siempre gana a un ahorro invisible, y las guardias lo garantizan además por conteo.

### 7.2 Knobs CALIBRABLES (catálogo `CalibrationParameterBinder`, único escritor legítimo — **12 knobs** tras las tandas 55ª-59ª; vigentes actualizados al cierre del gate 54ª + activación post-59ª)

| Knob | Rango | Interruptor destino | Vigente / REVERT |
|---|---|---|---|
| `layout.pro_order_inversion_cost` | [400,2000] | `DrawingLayoutHelpers.ProOrderInversionCost` | 1500 / 600 |
| `layout.pro_leader_high_cost` | [200,800] | `DrawingLayoutHelpers.ProLeaderHighCost` | 700 / 450 |
| `layout.enable_comfort_depth` | 0/1 | `DrawingLayoutHelpers.EnableComfortDepth` | **⚡ON (79ª, usuario)** / false |
| `layout.enable_noble_free_regions` | 0/1 | `DrawingLayoutHelpers.EnableNobleFreeRegions` | ON / false |
| `layout.max_scale_reduction_rungs` | [0,2] | `DrawingLayoutHelpers.MaxScaleReductionRungs` | 1 / 0 |
| `pipeline.enable_semantic_layout_priority` | 0/1 | `PartDimensionPipeline.EnableSemanticLayoutPriority` | ON / false (OFF = estilo delineante, score-neutral — decisión abierta) |
| `layout.local_pressure_cost` | [0,400] | `DrawingLayoutHelpers.LocalPressureCost` | **⚡60 (79ª, usuario; 150 regresó P010 en la 66ª)** / 0 |
| `pipeline.detail_target_sheet_fraction` | [0.4,0.8] | `PartDimensionPipeline.DetailTargetSheetFraction` | 0.5 |
| `pipeline.enable_global_view_assignment` | 0/1 | `PartDimensionPipeline.EnableGlobalViewAssignment` | **⚡ON (79ª, usuario)** / false |
| `layout.enable_heatmap_free_regions` | 0/1 | `DrawingLayoutHelpers.EnableHeatMapFreeRegions` | **⚡ON (79ª, usuario)** / false |
| `pipeline.enable_saturation_detail_trigger` | 0/1 | `PartDimensionPipeline.EnableSaturationDetailTrigger` | **⚡ON (79ª, usuario)** / false |
| `layout.enable_qa_action_loop` | 0/1 | `DrawingLayoutHelpers.EnableQaActionLoop` | **⚡ON (79ª, usuario)** / false |

> ⚡ **79ª (2026-07-22)**: el usuario ordenó activar los knobs de comportamiento. Los 6 OFF pasan a
> ON (`LocalPressureCost`=60). **La corrida NO será idéntica a `20260720_113107` y el `--banco`
> regresará** — varios ya regresaron P010 por separado (66ª). ✅ **RESUELTO 87ª (2026-07-24)**: el
> usuario ADOPTÓ la corrida `20260723_195041` (knobs ON + perfiles por familia) como base; el banco
> vigente se rehízo desde ella (P010 base 80). Los 6 knobs quedan ON de forma definitiva.

Mutables NO calibrables (bisección manual): `DrawingLayoutHelpers.LocalPressureRadiusCm=6.0`,
`QaActionSaturationPressure=1.2`, `PartDimensionPipeline.SaturationDetailPressure=1.0`,
`EnableViewReuseOnEscalation=true`, `InventorJobRunner.MaxInventorWorkingSetBytes=8 GB`,
`AutoCalibrationMode.MaxContextDistance=0.75`, `DrawingQualityAnalyzer.EnableProfessionalRules=true`,
`DrawingFeatureExporter.EnableFeatureExport=true`, `DraftingStandards.Current` (norma activa).
Const relevantes (activables solo editando): `EnableFreeRegionRelocation=true`,
`FreeRegionMaxPoints=8`, `LayoutMultiStartRestarts=4`.

### 7.2b Interruptores de EJECUCIÓN de la corrida de consumo (F1a/F1d, 86ª-ter — ⚡ TODOS ON)

| Interruptor | Fichero | Qué ejecuta | REVERT |
|---|---|---|---|
| `EnableRedundancyPruning` | `PartDimensionPipeline.cs` | BORRA el eslabón derivable de una cadena cerrada (decisión: `RedundancyResolutionPlanner`, Core) | false |
| `EnableBaselineScheme` | `StructureDrawingBuilder.cs` | posiciones de estructura desde el DATUM del eje (`BuildChainTargets(..., Baseline)`) | false |
| `PartNumberer.EnableBomOrder` | `Core/Rules/PartNumberer.cs` | numeración = orden BOM del `BomPlanner` (fabricación primero, comerciales al final) | false |
| `DrawingCreator.EnableStrategyExecution` | `DrawingCreator.cs` | la ganadora del DSO recorta el presupuesto de detalles de las piezas del conjunto (`StrategyExecutionMapper`) | false |

> ⚠️ Estos 4 cambian la SALIDA a propósito (F1a). La primera corrida con ellos exige validación
> propia y decisión de banco. El auditor post-dibujo (F1d, `DrawnPlanAuditor` → `auditoria_plan`)
> verifica plan vs plano real y es solo observación.

### 7.3 Penalizaciones de score del QA (`DrawingQualityAnalyzer`, score = 100 − Σ pen×peso)

**93ª**: `fuera-de-hoja` deja de mirar solo la caja del TEXTO — con `EnforceGeometryInsideSheet`
ON, la GEOMETRÍA dibujada (leader del radio, línea de la lineal) que cruce el borde útil también
es error, y el optimizador la cuenta como violación DURA (dispara escalada de hoja). Ambos lados
cuelgan del MISMO interruptor: si no, el QA marcaría un defecto que el generador no evita.

`fuera-de-hoja` 10 · `consistencia-geometrica` 8 · `tabla-colocacion` 8 · `cobertura`/
`cobertura-union` 6 · `solape` 5 · `invade-vista`/`solape-tabla`/`acotacion-general` 4 ·
`redundancia`/`duplicados` 3 · `cruce-linea` 2. Las categorías `pro-*` NO penalizan ni gatean
(`gatingWarnings = total − pro` en el banco).

### 7.4 Espaciados y márgenes (const en `DrawingLayoutHelpers`)

`OuterMarginCm=1.0` · `DimensionMarginCm=4.0` · `GapCm=1.5` · `FillFraction=0.90` ·
`BaseDimensionOffsetCm=1.2` · `DimensionOffsetStepCm=0.8` · `MinDimensionTextSpacingCm=1.3` ·
`DimensionTextSafetyMarginCm=0.45` · `DimensionClearanceBoostCm=0.65` (gap efectivo entre textos
= 2×1.3+0.65 = 3.25 cm) · `AngularDimensionExtraMarginCm=0.75` · `MaxStaggerAttempts` (desde la
98ª ya no es const sino KNOB `layout.max_stagger_attempts` — el alcance; valor de referencia 12,
en sonda durante su A/B, ver §23.2) · chapa `0.70/0.58`, iso-single `0.24/0.30`.

### 7.5 Pesos de la función de coste de calibración (`SimilarityWeights.Default`)

`cruces_leader_aprox` 5 · `solapes_texto` 5 · `leader_larga_pct` 4 · `leader_media_mm` 3 ·
`densidad_anotaciones_pct` 3 · `separacion_min_mm` 3 · `alineacion_pct`/`texto_a_vista_media_mm`/
`cotas_en_detalle_pct`/`equilibrio_h/v` 2 · `homogeneidad`/`espacio_negativo`/`vistas_detalle`/
`escala_principal` 1 · excluidas (0): `area_util_cm2`, `curvas_total`, `circulos_completos`.
Personalizables en `calibracion-pesos.csv`.

---

## 8. Tests: cobertura y huecos

**83 bloques** (cifra de la 27ª; esta sección se escribió con **66**) encadenados desde
`Program.Main` (en `DimensionProfileFilterTests.cs`; 36 al
generarse este mapa; +27 hasta la 85ª-quater — semántica/planes v3-v4, feature recognition,
product graph, gramática documental, ontología/vocabulario, grafo documental, clasificador de
componentes, normas `DraftingStandardsTests`, `AssemblyGrammarTests`,
`AssemblyDocumentationPlannerTests`; +1 en la 86ª — `ProfessionalDimensioningTests`). ⚠️ `Core.Tests` NO forma parte de la .sln: la suite se corre con
`dotnet run --project src\Core.Tests` (con build propio — `--no-build` tras compilar solo la
solución ejecuta un binario viejo).
**Cubierto**: todo Layout, Rules, Quality, Calibration, Snapshot y el sistema de conocimiento
documental de Core (incl. guardias del optimizador, banco, resolutor de familias). **Huecos en Core**
(sin bloque propio): `SheetGeometry` (indirecto), `Quality/QualityReport` (de refilón), `Model/*`,
`RepoPaths`. *(85ª: `Rules/ComponentClassifier` DEJÓ de ser hueco — `ComponentClassifierTests`,
bloque 59.)* **La capa Inventor entera se valida por CORRIDA, no por test** — su lógica pura está
extraída a Core; la validación es `Comparar-Corridas.ps1` + `--banco` (disciplina del gate), y el
feature recognition se validó además con la corrida de la escalera (84ª).

---

## 9. Artefactos y cadena de validación

Cada corrida (`output/<ts>/`): `Planos/**` (.idw/.pdf/.dwg), `*.quality.txt` por plano,
`*.features.csv` por plano, `corrida.log`, `Resumen_Corrida.html/.csv`, `Listado_Piezas.xlsx`;
`eval_NN/` en auto-calibración. En la raíz del repo (versionables): `banco-pruebas.csv`,
`calibracion-pesos.csv`, `calibracion-referencias.csv` (227 planos del delineante),
`calibracion-perfiles.csv`, `cotas-funcionales.csv`.

Validación: `tools/Comparar-Corridas.ps1 -Referencia A -Corrida B` (quality + líneas clave del
log) · `--banco` (mantener-o-mejorar) · `--validacion` (framework v2 completo, 67ª) ·
`--similitud`/`--patrones` (estilo vs delineante) · asesor de calibración (recomendaciones en la
salida del banco).

**Flujo completo de calibración (86ª): `tools/Calibracion-Completa.ps1`** — orquesta de una vez
`--referencias-crear` (biblioteca con `proposito_montaje`) → `--features` → `--patrones` →
ensayo `--auto-calibrar` SIN persistir (no existe `--dry-run`: backup/restore de perfiles,
candidato en el log) → `--auto-calibrar --por-familia` (persiste) → corrida
`--generate --con-calibracion` → `--validacion --umbral 3` + `--banco`. Parada en el primer
fallo, guardia anti-corrida-en-marcha (regla 50ª), logs por paso en `logs/calibracion_<ts>/`.
NUNCA ejecuta `--banco-crear` (decisión de usuario). Parámetros: `-CarpetaIdw`, `-Iam`,
`-EvaluacionesEnsayo` (12), `-EvaluacionesPorFamilia` (24), `-SaltarBiblioteca`, `-SaltarEnsayo`.

**CI/CD (69ª, plan_preubas §8)**: `.github/workflows/ci.yml` (GitHub Actions: build+suite del
DOMINIO con `-warnaserror` en cada push/PR — las capas COM no compilan en un runner);
`tools/CI.ps1` (pipeline local completo: build sln 0/0 → suite → `--banco` → `--validacion`,
con guardia que aborta si Inventor/Desktop están abiertos); `tools/hooks/pre-commit`
(versionado; `tools/Instalar-Hooks.ps1` fija `core.hooksPath`; salto `SKIP_CI=1`; guardia de
Inventor → commit sin CI con aviso).

---

## 10. La cadena de decisión de una cota (resumen semántico)

```
COM (una pasada) ─► SheetSnapshot/DimensionLayoutInput          [frontera]
  ─► DimensionClassificationEngine (categoría + tags)           [Rules]
  ─► + FunctionalDimensionRegistry / CreatorTags                 [etiquetas humanas/creador]
  ─► DimensionSemanticClassifier (+contexto del documento)       [semántica, IsCritical]
  ─► IPlaneProfile.FilterBySemantics (qué se muestra)            [perfil]
  ─► DimensionPriorityAnalyzer + suelo semántico (peso)          [prioridad]
  ─► DimensionLayoutOptimizer (dónde vive el texto)              [layout]
  ─► DrawingQualityAnalyzer (mismos shapes → score)              [QA]
  ─► FeatureExtractor → SimilarityEngine → ProfileLearner        [calibración: cerrar el bucle]
```

Una cota se clasifica UNA vez; el perfil decide qué se muestra; el optimizador decide dónde; el
QA mide con los mismos criterios; la calibración ajusta los mandos del optimizador hacia el
estilo del delineante — y `--con-calibracion` cierra el círculo aplicando lo aprendido por
familia al generar.

---

## 11. ADENDA 55ª-59ª (2026-07-20) — componentes añadidos tras generar este mapa

Ficheros NUEVOS (detalle en las bitácoras de plan_calidad/plan_evolucion2/3/4):

| Fichero | Papel |
|---|---|
| `Core/Layout/SheetHeatMap.cs` | Mapa de calor de presión visual (texto/líneas/leaders/vistas por celda); `PeakPressure`/`MeanPressure`/`HotCellFraction`/`FindCoolPoints` + perceptuales `SpatialEntropy`/`ZoneContrast` |
| `Core/Layout/DimensionViewAssignmentPlanner.cs` | Asignación global cota→vista por puntuación (carga+escala+prioridad+presión); consumido por `DeduplicateAcrossViews` tras `EnableGlobalViewAssignment` |
| `Core/Layout/DocumentPlanner.cs` | `DocumentPlan`: plan documental consolidado por plano (vistas/secciones/detalles/reservas); línea «[Plan documental]» + estadística `plan_documental`. **`Recommendations`+`WithRecommendations()`** (pla_sematica.md v3 Fase 4, 63ª-64ª): 2ª pasada que enriquece el plan YA construido con `DocumentationSemanticEngine` una vez clasificadas las cotas — la composición sigue decidiéndose antes; componentes = hermanas vía `DrawingJob.PartsList` (64ª). **`DetailConfig`** (Fase 5, 64ª): el plan TRANSPORTA la política de detalles (`ProfileDetailConfig`) que el layout ejecuta — antes el pipeline la leía del perfil; idéntico por construcción |
| `Core/Calibration/QualityActionAdvisor.cs` | El QA PROPONE acciones (`accion_sugerida_N`): saturación→detalle, leader→vista, cruces→redistribuir, desequilibrio→recolocar, detalle pequeño→escala, vista sobrecargada→migrar |
| `Core/Calibration/FamilyParameterResolver.cs` | `--con-calibracion`: lo aprendido por familia FUSIONADO sobre vigentes (54ª) |
| `Core/Quality/KnowledgeBase.cs` + `Infrastructure/KnowledgeBaseFile.cs` | Base de conocimiento `conocimiento.csv` (acumulativa por corrida; score/debilidades/acciones/plan por plano) |
| `Core/Rules/DraftingStandards.cs` | Motor de normas v1 (UNE 1-039-94/ISO 129/ISO 5455 como objeto; `Current` por proyecto; `DetailFencePlanner.StandardScales` lee de aquí). **Ampliado 85ª-bis (D7)**: tipografía ISO 3098 (cota 3,5 / notas 5,0 mm), `MinDimensionSpacingMm`=7 (ISO 129-1), `OuterMarginMm`=10, `SheetScales` ISO 5455 — DECLARADOS sin consumidor (consumo = migración gated a corrida IDÉNTICAS) |
| Perfiles nuevos en `Core/Rules/PlaneProfiles.cs` | `Inspection`/`Mounting`/`Installation`/`Commercial`/`General` con `PlaneDocumentKind` propio — el selector cubre TODOS los tipos |

Cambios de comportamiento del mapa original: `ProfileLearner`/`CalibratedProfile` ganan
`Reference` (CSV 6 columnas — el listón mantener-o-mejorar se reinicia al cambiar de
referencia); `FeatureExtractor` añade métricas de presión (`presion_max/media`,
`celdas_calientes_pct`), perceptuales (`entropia_espacial_pct`, `contraste_zonas_pct`) y de
POSICIÓN (`detalle_x/y_pct`, `radiales_derecha_pct`, `cotas_inferiores_pct`); `--patrones`
descubre además POR FAMILIA (carpeta raíz de la biblioteca); la escalada gana el peldaño de
SATURACIÓN del bucle QA activo (guardia `AcceptSaturationRetry`); artefacto nuevo por corrida
de generación: fila(s) en `conocimiento.csv` (§9 queda ampliado con él).

## 12. ADENDA 81ª-85ª (2026-07-22) — Product Graph + Sistema de CONOCIMIENTO DOCUMENTAL

Ficheros NUEVOS (detalle en FeatureRecognition.md, grammar.md, vocabulario.md, delineante.md,
plan_ev__automatic.md; bitácoras §81ª-85ª). El feature recognition (§3.6b) ya está integrado arriba;
aquí el resto de la cadena de conocimiento. **Todo puro/ADITIVO** (Estadística/log; score y geometría
intactos), COMPILA 0/0, suite 65 bloques verde (al cierre de la 85ª).

| Fichero | Papel |
|---|---|
| `Core/Rules/ComponentFunctionEngine.cs` (77ª) | Función del componente por keyword del nombre + tipo (Acceso/Seguridad/Elevacion/InterfazMontaje/Comercial/Estructura/Unknown) |
| `Core/Rules/ProductGraphEngine.cs` (81ª) | **Product Graph** (plan_ev__automatic F1): nodos = componentes+tipo+función; aristas de REPETICIÓN (`ProductRelationshipEngine`) + CONTACTO (`ContactDetector`, cajas 3D) + GEOMÉTRICAS (83ª, vía `FeatureGraphBridge`, `WithEdges`) |
| `Core/Semantics/EngineeringOntology.cs` (84ª) | Ontología del dominio: 9 categorías (Estructural/Funcional/Montaje/Seguridad/Instrumentación/Movimiento/Protección/Comercial/Auxiliar) + `OntologyProfile` (prioridades documental/fabricación/montaje, interfaz crítica, necesidades típicas) |
| `Core/Semantics/SemanticVocabularyEngine.cs` (84ª) | Categoría por VOCABULARIO multi-fuente (descripción/nombre/fichero/part number) con confianza **noisy-OR**, término más largo, sinónimos, normalización sin acentos; `SemanticVocabulary` con diccionario por defecto embebido + **`FromLines` ampliable sin recompilar** (`termino;Categoria`) |
| `Core/DocumentationGrammar/DocumentationGrammarEngine.cs` (84ª, grammar.md) | Gramática documental DESCRIPTIVA: `DocumentationPattern` por familia (`ComponentFunction`) — vistas/secciones/detalles/prioridad de cotas/notas |
| `Core/DocumentationGrammar/DocumentationGraph.cs` (85ª, delineante.md F9) | Grafo de conocimiento documental: proyecta la `DocumentationPattern` en nodos/aristas familia→necesidades documentales con prioridad (análogo documental del Product Graph); substrato del futuro Documentation Critic |
| `Core/Rules/AssemblyGrammarEngine.cs` (85ª-ter, evolucion §7) | **Assembly Grammar v1 descriptiva**: traduce aristas con señal real a configuraciones con nombre — unión atornillada (Geometric), transmisión (Transmission), grupo repetido, contacto estructural (Contact entre `Estructura`). Log del despiece (tope 10). La generativa (frecuencias→documentación) gated a mining/volumen |
| `Core/Quality/FunctionalQualityRules.cs` (85ª-ter, evolucion §12) | **QA funcional v1**: roscados 3D reconocidos sin cota con tag "rosca" → aviso `fun-rosca-sin-cota` (Warning VISIBLE, sin score, NO-GATING — `QualityRunSummary` excluye `fun-` igual que `pro-`/`sem-`). Cableado en `PartDrawingBuilder` (+`qa_funcional_avisos`) |
| `Core/Calibration/DecisionMiningEngine.cs` (85ª, delineante.md F6 v1) | **Decision Mining v1** sobre la biblioteca del delineante (sus 227 .idw medidos): decisiones típicas POR FAMILIA (uso/nº de detalles, escala modal, % cotas en detalle, densidad; soporte ≥8). Salida en `--patrones`; consumido por `DocumentationPlanCritic` (contraste del plan ADP). Mining fino cota-a-cota sigue gated (COM+volumen) |
| `Core/Optimization/DocumentationStrategyOptimizer.cs` (85ª, optimizador.md) | **DSO**: variantes deterministas del plan del ADP (completo/compacto/mínimo), `StrategyScore` (cobertura + 10·eficiencia + similitud estratégica minada − 5·Critic, pesos v1) y ranking explicable; la mejor al log del despiece. Ejecutar la ganadora / simular con QA real / aprender pesos → gated (§F.1a, corrida, §F.3b) |
| `Core/Documentation/AssemblyDocumentationPlanner.cs` (85ª-quater, evolucion_documental.md) | **Assembly Documentation Planner (ADP)**: objetivos documentales (`DocumentationGoal`, prioridad de la ontología; oculto→sección) → vistas COMO CONSECUENCIA (`PlannedViewSpec` con estrategia de acotación; sin objetivos no hay vista), detalles por complejidad de uniones (umbral 3), `AssemblyDocumentPlan` (⚠️ NO `DocumentPlan` — colisión con `Core/Layout`) con **Coverage Score** e **Information Efficiency**, y `DocumentationPlanCritic` (huecos/redundancias/poco aporte). Cableado ADITIVO: log del despiece (`Plan documental ADP` + `ADP Critic`). Fase 4 plena (EJECUTAR el plan) gated a corrida |

**Cableado ADITIVO** (todo en `PartDrawingBuilder`/`DrawingCreator`, solo Estadísticas/log): la pieza
gana `features_3d`, `gramatica_documental`, `vocabulario_semantico`, `grafo_documental` (además de
`intencion_documental` con `CriticalFeatureCount` de la señal 3D); el despiece loguea función +
gramática + semántica por componente y el Product Graph con sus aristas de montaje geométrico.

**GATED (no en este mapa porque NO existe código)**: el mining FINO cota-a-cota, Experience
Repository/Learning, el Critic PLENO sobre el plano dibujado, la Assembly Grammar GENERATIVA
(frecuencias→documentación) y el aprendizaje del vocabulario — todo en **PENDIENTES.md §F.3**
(bloqueo: volumen de datos / planos manuales del delineante / corrida). *(Sus versiones v1 SÍ
existen y están en las tablas de arriba: `DecisionMiningEngine`, `AssemblyGrammarEngine`,
`DocumentationPlanCritic`, ADP y DSO — 85ª.)*

## 13. ADENDA 86ª-87ª (2026-07-23/24) — Professional Dimensioning · Sistema de métricas · Modelo del Delineante Virtual

Todo **puro/ADITIVO** (Estadística/log/métricas de peso 0; score, geometría y banco intactos por
construcción salvo donde se indica). COMPILA 0/0, **suite 69 bloques verde** al cierre de la 87ª.

**86ª (siguientes.txt) — Professional Dimensioning** (ya en §3.6c arriba: `Core/Dimensioning/`,
ADN de acotación por hoja). En la 86ª-quater-sexies se sumó:

| Fichero | Papel |
|---|---|
| `Core/Quality/QualityMetricsModel.cs` + `QualityMetricCatalog.cs` + `QualityMetricCollector.cs` + `QualityAggregator.cs` + `QualityVersioning.cs` (86ª-quater) | **Sistema integral de métricas**: contratos multinivel (`QualityMetricResult` con Status/Confidence — ausente = NotAvailable, jamás 0), catálogo declarativo (~35 métricas snake_case, TODAS Informational peso 0 — D7), `HardGateEvaluator` (estructura +∞ no compensable, CERO gates activos), collector Fase 2 y versionado con comparador Incompatible. Artefactos por plano `.quality.json`/`.metrics.csv` (atómicos; los antiguos intactos). Score/banco/umbral 320 INTACTOS |
| `Core/Documentation/AdpExecutionEvaluator.cs` (86ª-quater/sexies, F1d/F1e-1) | Plan ADP vs plano DIBUJADO (fidelidad, críticos cubiertos, PlannedMissing). Cableado tras el `SaveAs` del despiece → `.adp-execution.json`/`.dso-evaluation.json` |
| `Core/Quality/RobustMetricNormalizer.cs` (86ª-sexies, F1e-6) | Mediana + IQR/MAD por segmento, saturación y detección de constantes — base del re-análisis de umbrales (pendiente de corrida) |
| ADN espacial (86ª-sexies) en `DimensioningDna` | texto debajo/encima/izq/dcha de su vista + radiales a la derecha (`adn_texto_*`, `adn_radiales_derecha_pct`, peso 0) |

CLI nueva (86ª-sexies): **`--metricas <corrida> [--referencia-corrida <c>]`** (agrega
`*.quality.json` → `run-quality/purpose/regressions.csv`, F1e-4) y **`--estrategia A|B|C`** (fuerza
la variante ganadora del DSO — `DrawingCreator.ForcedStrategy`; una corrida por estrategia, F1e-2).

**87ª (PLAN_EVOLUCION_DELINEANTE_VIRTUAL.md) — Modelo del Delineante Virtual**:

| Fichero | Papel |
|---|---|
| `Core/Draftsman/DecisionSignature.cs` | **Firma de decisión** por hoja (Fases 1/9): 5 ejes — selección (reparto por tipo), referencias (encadenadas/baseline vía `SnapshotDimensionChains`), agrupación (valores repetidos, «4 taladros Ø18»), orden (proxy `EnvelopeOutsidePct` — la mayor en la fila exterior; la secuencia temporal no existe en un .idw terminado), vistas (% en detalle, radiales en detalle) + **eje SEMÁNTICO** (toleradas/roscas, 87ª tarde — null si el snapshot no trae texto). `FromVector` reconstruye desde `*.features.csv`; null con biblioteca antigua (nunca firma vacía) |
| `Core/Draftsman/DecisionComparator.cs` | **Comparador IA vs delineante** (Fase 10): coincidencia % por eje + global, ejes con peso IGUAL (primar = medida, D7). El eje semántico solo cuando AMBOS lados llevan texto |

Cambio en **§3.6 Snapshot**: `DimensionInfo` gana **`Text`** (nullable) — `SnapshotReader` captura
`dim.Text.Text` blindado POR COTA (E_FAIL → null sin perder la cota); habilita clasificar
semánticamente las cotas del DELINEANTE (`HasToleranceText`/`HasThreadText` compartidos con el
clasificador). Es el hueco nº1 de la auditoría del plan, CERRADO.

**Cableado ADITIVO**: `FeatureExtractor` emite `decision_*` (envolvente/repetidos/radiales-detalle +
toleradas/roscas si hay texto) con **peso 0** en `SimilarityWeights.Default` (§7.5 — al regenerar la
biblioteca los 227 los ganan sin código); `DimensioningReportBridge` añade `firma_decision` al
`.quality.txt`; **`--similitud`** imprime `[Decisiones] coincidencia…` cuando ambos vectores llevan
firma. El comparador se enciende de verdad tras **A2** (regenerar `calibracion-referencias.csv`).

**Referencia vigente actualizada (§9)**: el banco de pruebas se rehízo desde **`20260723_195041`**
(87ª, ADOPTADA — knobs 79ª ON + perfiles por familia); `20260720_113107` pasa a histórica (código
pre-F1a). Los scripts `Corridas-Pendientes.ps1` (87ª: A2 + DOS corridas A/B) y `Calibracion-Completa.ps1`
ya no pasan `--umbral 3` a `--validacion` (pisaba el tope 320 de ProfessionalReference — falso rojo).

**GATED**: mining de firmas por familia (F2e — tras A2), datum real por cota (F3a — ancla→arista COM
+ volumen), activar pesos `decision_*`/`adn_*` (D7 — decisión con la línea base que dará `--similitud`
post-A2), Delineante Virtual pleno y calibración por comportamiento (volumen). Todo en PENDIENTES.

## 14. ADENDA 87ª-bis (2026-07-24) — Virtual Drafting Intelligence (PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md)

Fundación pura del nuevo subsistema. **Todo ADITIVO** (la generación no cambia); ⚠️ SIN COMPILAR al
escribirse (corrida F1a en marcha) — build+suite pendiente (bloque 70 `DraftingModelTests`). El
Virtual Drafter y las fases que cambian la generación quedan GATED (PENDIENTES §V).

| Fichero | Papel |
|---|---|
| `Core/Drafting/DraftingDecision.cs` | **Fase 1**: `DraftingDecision` (decisión POR cota — categoría/intención fab-montaje/vista/grupo/orden/importancia/razón/confianza) + `DraftingDecisionSet` + `DraftingDecisionExtractor` desde `SheetSnapshot`. Compone motores existentes (`DimensionClassificationEngine` categoría+elevación tolerancia→Inspection, `SnapshotDimensionChains` grupos, proxy espacial «envolvente lejos del centro» orden). `ReferenceGeometry` (datum real) = GATED null v1 (§V4/F3a) |
| `Core/Knowledge/DraftingKnowledgeBase.cs` | **Fase 4**: `DraftingPattern` (tipo/ámbito Global-Familia/confianza/ocurrencias/soporte/familias) + `DraftingKnowledgeBase` (patrones por evidencia; `OfType` sirve el más fiable). Nuevo núcleo del sistema; se puebla con el dataset real (V0) |
| `Core/DecisionMining/DraftingPatternMiner.cs` | **Fase 3**: mina Selection/View/Importance en ámbito Global y Familia (soporte ≥8, `MinConfidence` 0,6 — Principio 1: no aplica patrones dudosos). Reference/Order finos → tras datum real (F3a) |
| `Core/BehaviourQA/BehaviourQualityReport.cs` | **Fase 8**: envuelve `DecisionComparator` (§13) en el informe por eje + evalúa los INDICADORES DE ÉXITO §10 (selección/referencias ≥95, orden/agrupaciones ≥90, global ≥95). Números del PLAN, no inventados. **`BehaviourQualityAnalyzer.Aggregate`** (87ª-ter): media global/por eje sobre N planos + cuántos cumplen §10 (la medición del dataset) |
| `Inventor/DrawingFeatureReader.ReadDecisions` | Fotografía un .idw existente → `DraftingDecisionSet` (mismo cauce que `ReadFeatures`) — el lado del delineante para el dataset |

**CLI nueva**: **`--decisiones <idw|carpeta>`** (Fase 1/2: escribe `*.decisions.json` por plano vía
`DrawingFeatureReader.ReadDecisions`; abre Inventor) y **`--minar-decisiones <carpeta>`** (Fase 3/4:
lee los JSON, mina la `DraftingKnowledgeBase`, la imprime; NO abre Inventor). Serialización
System.Text.Json con `JsonStringEnumConverter`. Cadena runnable end-to-end sobre los 227:
`--decisiones 227_idw` → `--minar-decisiones 227_idw`.

**Verbo `--comparar-decisiones <gen> <manual>`** (87ª-ter, Fase 8/9/§10): empareja los
`*.decisions.json` por NOMBRE de plano y mide la coincidencia GENERADO vs DELINEANTE por eje +
agregado; escribe `decisiones-coincidencia.csv`. Es la medición patrón-oro (¿coincide el criterio
del generador con el humano?), posible porque hay **227 `.iam` bajo `proyectos3d`, uno por `.idw`**.

**Scripts**: `Corridas-Pendientes.ps1` gana flag opt-in **`-ConDecisiones`** (tras A2:
`--decisiones` + `--minar-decisiones`, ~15 min). **`tools/corrida_nocturna.ps1`** (87ª-ter): espera
a que Inventor/App terminen → build+suite → decisiones del delineante → **DOS CORRIDAS por todos los
227 (baseline vs calibrada)**, mide el delta de coincidencia → **apaga** (`-Max`/`-SoloUno`/
`-Recalibrar`/`-NoApagar`). **Fix de automatización**: la pausa `Console.ReadKey()` de `Program.cs`
al final de `--generate` ahora se salta si la entrada O la salida están redirigidas
(`!IsInputRedirected && !IsOutputRedirected`) → los scripts encadenan sin pedir Enter. Ambos
scripts en BOM UTF-8.

**GATED (PENDIENTES §V)**: V1 Virtual Drafter (F5 — KB poblada), V2 Documentation Planner v2 + Layout
v3 (F6/F7 — corrida; F7 = pla_sematica F5), V3 Learning Loop + Calibration 2.0 (F9/F10 — volumen +
D7), V4 datum real (F3a). Paso más rentable: **V0 `--decisiones 227_idw`** (~15 min); medición §10:
`corrida_nocturna.ps1` (227×2 generaciones, escala de horas).

**Document Mining (87ª-quater, PLAN_ACCION_EVOLUCION_DELINEANTE_VIRTUAL.md) — la dimensión de VISTAS**:

| Fichero | Papel |
|---|---|
| `Core/Drafting/DocumentFingerprint.cs` | **Fase 1/4**: firma del DOCUMENTO desde el snapshot — nº vistas, por tipo, iso (`ViewKind.Iso`+nombre), vista principal (área), ocupación de hoja, balance H/V, escala modal. Secciones GATED (el snapshot no las tipifica). `FromVector` desde `document_*` |
| `Core/Drafting/DocumentComparator.cs` | **Fase 11 Document Similarity**: coincidencia por aspecto (vistas/iso/detalles/vista_principal/ocupación/balance/escala), análogo de documento del `DecisionComparator` |
| `DraftingPatternMiner` (ampliado) | **Fase 6**: patrones de DOCUMENTO por familia — uso de iso («estructuras 95%/placas nunca») y nº de vistas típico, junto a los de decisión |

Cableado ADITIVO: `document_*` en el `FeatureVector` (peso 0 — los 227 la ganan al regenerar),
`DocumentFingerprint` en `DraftingDecisionSet` (viaja en `*.decisions.json`), Document Similarity en
`--comparar-decisiones`. Tests: `FirmaDeDocumento`/`DocumentSimilarity`. GATED (PENDIENTES §V5-V7):
Document Strategy Engine (decide vistas → corrida), iso/secciones precisas por COM (cambia
`vistas_orto` → corrida), Layout Similarity como 3er informe del Behaviour QA.

**IDES remanente + IDES-como-ingeniería (87ª-quinquies/sexies/septies, EVOLUCION_IDES_REMANENTE.md)**:

| Fichero | Papel |
|---|---|
| `Core/Knowledge/Policy.cs` | `Policy` (Id/Domain/Context/Conditions/Decision/Probability/Confidence/Priority/Origin/Evidence/Occurrences/Version/State) + `PolicyRepository` (OfDomain/Resolve) + `PolicyExtractor` (patrones→políticas; excepciones = políticas de baja frecuencia, §2/§8) |
| `Core/Knowledge/PolicyEngine.cs` | **Policy Engine** (§5): `PolicyRepository`→`DecisionContext` explicable por familia+función. Consumo en generación GATED (§I2) |
| `Core/Knowledge/LearningLoop.cs` | **Learning Loop** (§7/§10): `Incorporate` (plano→re-minar→políticas) + `DescribeChange`. Mecanismo; mejora=volumen (§I4) |
| `Core/BehaviourQA/BehaviourScore.cs` + `Core/Drafting/LayoutComparator.cs` | **Behaviour Score de 3 ejes** (§9): Document + Drafting + **Layout** Similarity (ADN en `DraftingDecisionSet.Layout`) |
| `Core/Rules/EngineeringReasoningEngine.cs` | **Engineering Reasoning** (§4): piezas principal/secundaria por grado en `ProductGraph` o función portante; NO decide cotas/vistas |
| `Core/Knowledge/PolicyEngine.cs` + `LearningLoop.cs` | **Policy Engine** (§5, →`DecisionContext`) + **Learning Loop** (§7/§10, `Incorporate`/`DescribeChange`) |
| `Core/VirtualDrafter/VirtualDrafter.cs` | **Virtual Drafter** (FASE 9): `VirtualDrafterEngine.Plan` → recomendación Document+Drafting desde las políticas, cada una con su política de respaldo |
| `Core/VirtualDrafter/PolicyConsumption.cs` | **⭐I2 ADOPTADO (90ª-quaterdecies)**: `PolicyConsumptionGate` con **`EnableConsumption=true` POR DEFECTO** (inocuo ×4 medido; REVERT false o verbo `--sin-delineante`); la FAMILIA se fija SIEMPRE desde la ruta del `.iam`. TRES puntos de aplicación: **`EffectiveViews`** (iso + `MaxViewCount`) y **`EffectiveSections`** (90ª: política `uso-seccion` con señal E7 — SOLO dirección positiva: sección=sí habilita el planner CONSERVANDO el requisito de oclusión; sección=no jamás apaga nada sin medida). Puntos de inyección: `DrawingLayoutHelpers` (FilterAllowed + SectionPlanner.Plan) |
| **`Core/VirtualDrafter/ViewRecipeStrategy.cs`** (93ª, petición del usuario) | **Las vistas de los planos de FABRICACIÓN mandan**: traduce la receta minada por (familia × NIVEL) —`ViewRecipePattern`, soporte ≥8— a `DocumentDecision`. **Tres estados honestos** para la iso: ≥75 % sí · ≤25 % no · **en medio null** (el caso que lo obliga es `Estructuras×fabricación` al 49 %); nº de vistas por MEDIANA; sección solo en dirección POSITIVA. Lo consume `PolicyConsumptionGate.EffectiveViewsForLevel` (receta del nivel → política de familia → perfil) y lo aplica `ComputePartGridCells` — **primer punto de consumo del plano de PIEZA**, que hasta la 93ª no consultaba nada. Interruptor `EnableViewRecipes` OFF (corrida A/B) |
| `Core/VirtualDrafter/DocumentStrategyEngine.cs` | **Document Strategy Engine** (87ª-decies + 90ª): `DocumentDecision` (`IncludeIsometric`/`RecommendedViewCount`/**`IncludeSection`**, cada campo null = «el conocimiento no manda») desde las políticas Document por familia (`uso-isometrica`, `numero-vistas`, **`uso-seccion`** — el miner la emite desde C2/E7 con señal REAL; la advertencia histórica de iso imprecisa queda obsoleta); `FamilyFromPath`. Puro |
| `Core/Rules/EngineeringContextEngine.cs` | **Context Engine** (87ª-undecies, ROADMAP SEMANA 2): grafo de ingeniería → `EngineeringContext` (7 ejes: familia/complejidad/fabricación/montaje/referencias/restricciones/simetrías). Puro agregador; ENTRADA del Delineante Virtual. NO decide vistas/cotas/layout |
| `Core/Knowledge/EvidenceRepository.cs` | **Evidence Repository** (87ª-undecies, ROADMAP SEMANA 3): `ObservedEvidence` + repositorio consultable (Supporting/PlansFor/ByPlan/OfFamily) + `EvidenceExtractor.FromKnowledgeBase`. Sustrato de la explicabilidad |
| `Core/VirtualDrafter/DrafterExplainer.cs` | **Explainability** (87ª-undecies, ROADMAP SEMANA 4): `DrafterExplanation.ToReport()` = informe_decisiones + diagnóstico + políticas + evidencias (Policy Engine + Evidence Repository + Engineering Context). Puro |
| `Core/Drafting/DecisionGraph.cs` | **Decision Graph** (87ª-duodecies, PLAN v3 F2): `DecisionGraphBuilder` proyecta un `DraftingDecisionSet` en Hoja→Vista→Datum→Grupo→Decisión→Motivo (dedup, consultable `OfKind`/`Out`) — el análogo de DECISIÓN del ProductGraph |
| `Core/DecisionMining/DimensionStrategyMiner.cs` | **Dimension Strategy Miner** (87ª-duodecies, PLAN v3 F6): secuencia típica de categorías por familia (orden = primer `DimensionOrder`; confianza = acuerdo de pares). Observación, no regla |
| `Core/Knowledge/ProfessionalStrategyLibrary.cs` | **Professional Strategy Library** (87ª-duodecies, PLAN v3 F3): estrategia por familia — iso/nº vistas (políticas Document) + datum mayoritario + secuencia (F6). «Estrategias, no métricas» |
| `Core/VirtualDrafter/ProfessionalPlanningEngine.cs` | **Professional Planning Engine** (87ª-duodecies, PLAN v3 F12): el PLAN PROFESIONAL (iso/vistas/datum/orden/acotado + diagnóstico) compuesto de DocumentStrategyEngine + StrategyLibrary + VirtualDrafter + EngineeringContext. RECOMENDACIÓN; que el Layout solo lo ejecute = gated (I2/E2/E3) |
| `Core/Knowledge/ProfessionalKnowledgeGraph.cs` | **Professional Knowledge Graph** (87ª-terdecies, PLAN v3 F11 / PIPELINE F16): unifica ProductGraph + EngineeringContext + DecisionGraph + políticas en un grafo consultable (contiene/comprende/documenta/gobierna) |
| `Core/Knowledge/RepositoryIndexer.cs` | **Repository Crawler/Classifier/Indexer** (87ª-terdecies, PIPELINE F1-F3): clasificación por formato + índice de proyectos (proyecto=subcarpeta=categoría). Verbo **`--indexar <raíz>`** → `indice-repositorio.csv` |
| CLI `--explicar <familia> [--funcion F]` (87ª-terdecies, §F9) | informe_decisiones desde politicas.json (`EvidenceExtractor.FromPolicies` + `DrafterExplainer`); `--minar-decisiones` persiste además `evidence.json` y `estrategias.json` |
| `Core/Validation/ProfessionalReferenceLibraryAdapter.cs` (A2, 87ª-terdecies) | `DefaultMaxCost` re-medido 320→**440** (peor caso aceptado 424,9 + ~3% margen, corrida `20260724_125403` vs biblioteca v20260724 con `adn_*`/`decision_*` puntuando) |
| `Core/Knowledge/KnowledgeInferenceEngine.cs` | **Knowledge Inference + Exception Miner** (87ª-quaterdecies, PIPELINE F6/F7): `InferredRule` (condición REFUERZA la decisión: lift sobre la base de familia) + `StrategyException` (condición la CAMBIA). Condiciones observables: tiene-patron/tiene-roscas/tiene-toleradas; umbrales conf ≥0,7 · lift ≥0,15 · soporte ≥3 |
| `Core/Knowledge/KnowledgeValidator.cs` | **Knowledge Validator** (87ª-quaterdecies, PIPELINE F10): audita políticas con las 5 preguntas (evidencia/consistencia/contradicción/ámbito/excepción) → Aceptada/Provisional/Rechazada, explicado. **Ampliado a HECHOS (v4/E3, 92ª-octies)**: `ValidateFacts(hechos, digests)` con geometría (¿la evidencia citada existe en el plano? cotas ±1 mm, `n`, métricas, vector de vistas, datums) · semántica (¿la respuesta contradice el plano?) · normativa (vocabulario de objetivos; incidencias del QA = «sin señal», no se fingen) · coherencia (dos respuestas distintas a la misma pregunta) → solo los ACEPTADOS minan. **Los homónimos importan**: 36 de los 227 planos comparten denominación, así que el digest entra como LISTA y gana la mejor coincidencia (si no, se rechazan hechos ciertos — falso positivo medido) |
| `Core/VirtualDrafter/ProfessionalRecommendationEngine.cs` | **Professional Recommendation Engine** (87ª-quaterdecies, PIPELINE F11): recomendación RAZONADA por caso — capas política→regla-inferida→excepción (la más específica gana), cada valor con su motivo. Consumo gated (I2/E2) |
| `Core/Knowledge/KnowledgeFusionEngine.cs` | **Knowledge Fusion Engine** (87ª-quindecies, multi-fuente): `Fuse` (ganadora por soporte total, confianza ponderada, consenso Alto/Medio/ÚnicaFuente/Contradicción, fuentes+alternativas) + `OnlyIn` (diferencias entre corpus). Verbo `--fusionar-politicas <a> <b> [...]` |
| `Policy.Source` + `PolicyRepository.OfSource/Sources` (87ª-quindecies) | **Source Manager**: procedencia por corpus (DelineanteEmpresa/EngineeringDL/…), default retro-compatible. `--minar-decisiones --fuente <corpus>` estampa la fuente y NO toca la raíz (`--sin-raiz` lo fuerza) — niveles Master/External |
| `ProjectIndex.QualityScore/QualityVerdict` (87ª-quindecies) | **Quality Filter** del índice: planos 40 · ensamblaje 25 · piezas 20 · pdf/bom 5+5 · completos +5 → ≥60 Aceptar / ≥30 Revisar / <30 Descartar. En `--indexar` (consola+CSV) |
| `Core/DocMining/ProfessionalDocumentationMiner.cs` | **PDME** (87ª-sexdecies): `MemorySemanticEngine` (texto de memoria → normativa/procesos/materiales/empresa/docente), `ProfessionalProjectScorer` (pesos del plan, ej. oficial=105/Aceptar; sin planos→Descartar), `DocumentationDecisionSnapshot`, `DocumentationKnowledgeMiner` (→ políticas Manufacturing con Source, fusionables). Verbo `--evaluar-documentacion <carpeta> [--fuente]` → `documentacion-score.csv` + politicas.json del corpus (raíz intacta) |

Cableado: `DraftingPattern.Evidence` (nombres de plano, I3); `--minar-decisiones` escribe
`politicas.json`; `DraftingDecision.ReferenceGeometry` = datum v1 por posición (V4).
**⭐I2 CERRADO (90ª-quaterdecies, orden del usuario)**: el consumo va **ON POR DEFECTO**
(inocuo ×4: delta 0 en el 14142 y --banco 24/24 en las cuatro mediciones, la última con señal
E7 en ambos lados) — `--con-delineante` queda redundante e inofensivo; **`--sin-delineante`** lo
APAGA para las mediciones A/B (la fase 5 de discrepantes del script lo usa). La 4ª medición
(90ª-terdecies) fijó el suelo nuevo: **Behaviour 83% · Document 70% · Drafting 91% · Layout
87%** con atribución limpia (el salto fue de la MEDICIÓN E7; el delta del CONSUMO se mide en
proyectos discrepantes, donde las políticas E7 — Depósitos sección=sí 100%, Tolvas iso=sí 89% —
por fin chocan con el perfil). Tests: `DocumentStrategyYConsumo` (default ON, secciones
positiva/negativa, `FamilyFromPath`).
| `Core/DocMining/TrainingKnowledgeEngine.cs` | **PCTKE** (87ª-vicies): `TrainingDocumentClassifier` + `TrainingKnowledgeExtractor` (reglas por patrones prescriptivos, normas ancladas por frase) + `TrainingPatternBuilder` (consolidación 0,75/0,90/0,98 + Contradiction Engine + `ToPolicies` Origin=formacion/Global). Verbo `--aprender-formacion <carpeta> [--fuente]` → politicas.json del corpus (raíz intacta) |
| `tools/Corridas-Pendientes.ps1` (87ª-septvicies; 90ª-91ª) | Corrida nocturna de DECISIÓN: F3/F4 → A2 → calibración multi-proyecto → F1a A/B → jueces → banco → estrategias → **fase 5 DISCREPANTES (90ª): `-ProyectosMedicion` (Depósito/Tolva/Soportación) generados CON y SIN consumo (`--sin-delineante`) + Behaviour de ambos = delta real del consumo**. `-MaxHoras 12` (tope que además MATA el paso en curso, exit 997) + watchdog de diálogos + **watchdog de PROGRESO F28** (log ≥10 min sin crecer e Inventor ausente → mata el paso, exit 998 — el RPC hang de INVENTOR_BUGS). Fixes 90ª-91ª: bloque stress ya no pisa `$iam` (la F1a iba al Inkjet) y `$null=$p.Handle`+`WaitForExit` para que ExitCode no salga VACÍO en PS 5.1. BOM UTF-8 obligatorio; logs de nativos SIEMPRE a fichero (jamás `Select-Object -First` en vivo: mata el proceso) |
| **`Core/Pke/ProfessionalKnowledgeExtractor.cs`** (91ª, PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR) | **PKE — Claude como ANALISTA del conocimiento tácito**: `AnalysisQuestionSet` v1 (6 preguntas versionadas), `CaseBundle` (inventario multimodal por plano), `LlmFact` (la SALVAGUARDA como contrato: sin evidencia CITADA o confianza fuera de (0,1] → inválido) con **`PlanoType`** (partición F25), `FactMiner` (soporte ≥20 «decenas», consistencia ≥75%, DOBLE ámbito familia y familia×tipo, auditoría `Rejected`). Verbos: **`--pke-bundles`** (inventario), **`--pke-digest`** (227 planos → JSONL compacto ~78 KB, la optimización de tokens del análisis por lotes), **`--pke-minar`** (hechos→patrones; promoción = F15 con medida). Estado K3 y protocolo del analista: SIGUIENTE_SESION.md FRENTE 3 |
| Consumo I2 — estado 89ª (28-07) | `PolicyConsumptionGate`: `Policies` (mezclado) + **`FabricacionPolicies`** (corpus puro F25-c, las PIEZAS lo prefieren) + `Family`. **`EffectiveViews` aplica DOS decisiones**: `IncludeIsometric` y **`MaxViewCount`** (política numero-vistas, 89ª-decies) — tope ejecutado por `ViewIntentPlanner.FilterAllowed` (la ISO cae primero, luego las últimas del planner). Gate OFF=idéntico (tests `DocumentStrategyYConsumo`/`NumeroDeVistasAplicado`). Mediciones: delta 0 ×2 con solo-iso; 3ª medición con nº-vistas EN CURSO |
| `--minar-decisiones --modelos <raíz>` (F25, 89ª-quinquies) | PARTICIÓN nativa: puebla `DraftingDecisionSet.ModelExtension` por nombre y escribe politicas-fabricacion.json (.ipt, TAMBIÉN en raíz si maestro) + politicas-montaje-conjunto.json (.iam). 227 reales: 63 mezclado · 42 fabricación · 49 conjunto/montaje |
| Blindaje rutas COM (F27, 89ª-nonies) | `--decisiones`/`--features`/`--referencias-crear` normalizan a ABSOLUTA (`Path.GetFullPath`) — el E_INVALIDARG por ruta relativa (INVENTOR_BUGS 28-07) es irrepetible |

## 15. ADENDA 92ª (2026-07-29) — PKE v2/v3: contexto, consenso, grafo, VISTAS a tres niveles y TABLAS

Cierre del K3 (los 227 analizados) y **dos revisiones del usuario** incorporadas al
[PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR](PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR.md) (§v2 y §v3).
Todo **puro y ADITIVO**: la generación no cambia; los 541 hechos v1 siguen válidos porque los
campos nuevos son opcionales. Build 0/0 + suite verde en copia aislada.

| Fichero | Papel |
|---|---|
| `Core/Pke/ProfessionalKnowledgeExtractorV2.cs` | **v2**: `CaseContext`+`ContextBuilder` (bundle + estado del MOTOR: knobs de la familia desde `calibracion-perfiles.csv`, decisions, QA/grammar/semántica/ficha/plan documental; `MissingPieces` inventaría el hueco, `DeltaReady` gatea el grupo K) · **catálogo de 75 preguntas en 15 grupos A-O** · las 6 pasadas (`AnalysisPass`: describe→explica→critica→alternativas→ISO→experto) · **`Consensus`** (≥2 modelos DISTINTOS con la misma respuesta canónica; confianza = la MÍNIMA; fuente `consenso:m1+m2`) · `AnalysisTrace` (pregunta+pasada+modelo+fragmentos+fecha+coste = hecho REGENERABLE) · `ObjectiveVocabulary` (8 objetivos: el «para qué») |
| `Core/Pke/ProfessionalKnowledgeExtractor.cs` (ampliado) | `LlmFact` gana `Level`/`WhyChain`/`Trace`/`Objective`/`Speculative` (todos opcionales). **`KnowledgeLevel` de TRES niveles tras v4/E1 (92ª-octies)**: Observation → Inference → **Validated** (solo nace de la minería; `IsValid` lo RECHAZA como hecho, igual que antes con `Principle`, que se eliminó); la Hypothesis pasó a ser el flag **`Speculative`** — válida, auditada y NO minable. **`FactDigest`** (v4/E3): la línea del digest tipada, para comprobar los hechos contra el plano. Compatibilidad de JSON con `KnowledgeLevelJsonConverter` + `PkeJson.Options()` |
| **`Core/DecisionMining/FactMining.cs`** (v4/E2, 92ª-octies) | **LA FRONTERA**: `FactMiner`/`FactPattern`/`FactDistribution` VIVÍAN en `Core/Pke` y se mudaron al núcleo — «el PKE no decide, no mina y no promueve: entrega hechos trazables y se aparta». Umbral duro (soporte ≥20, consistencia ≥75%), doble ámbito familia y familia×tipo, `Rejected`/`Speculative` para auditoría, `Distributions`+`NearMiss` (los «casi»: ≥60% con soporte ≥10) y **`Health`/`CorpusHealth`** (v4/E5: % con cadena causal y % con objetivo — medido 0% y 0% sobre los 541; listón ≥60%). `FactPattern.Statement()` sustituye al antiguo `Principle` |
| `Core/Pke/KnowledgeGraph.cs` | **Knowledge Graph del criterio** (D5): nodos plano/familia/tipo/decision/motivo/objetivo/evidencia + relaciones TIPADAS y cerradas (`pertenece-a`/`es-tipo`/`tiene-estrategia`/`usa-referencia`/`responde`/`porque`/`objetivo`/`soportado-por`). La `WhyChain` se encadena como RUTA `porque→porque`; las decisiones iguales CONVERGEN en un nodo (ahí emergen las reglas). `TopDecisionPaths` = caminos más repetidos |
| **`Core/Pke/ViewSelectionKnowledge.cs`** (D6) | **SELECCIÓN DE VISTAS a TRES NIVELES**: `PlanoLevel` (fabricación · **conjunto** · **montaje** — la partición F25 los metía en un saco y diluía el criterio; `ToLegacyType` mantiene compatibilidad) · `PlanoLevelClassifier` (señales por orden de fuerza: sufijo `_Despiece`/`_Acotado` → extensión `.ipt` → cotas en un `.iam`; guarda SEÑAL y confianza y devuelve `sin-senal` sin modelo — **jamás adivina**) · `ViewRecipe` (forma canónica minable + fórmula replicable `oN+iN+sN+dN`) · `ViewRecipeMiner` por (familia × nivel) con listón determinista (soporte ≥8) → **prescripción consumible por el generador** · `Delta(humano, motor)` |
| **`Core/Pke/CorpusIdentity.cs`** (D7c, 92ª-nonies) | **La identidad de un plano en el corpus**: el nombre NO es clave única — 36 de los 227 la repiten y **51 ficheros son COPIAS EXACTAS (22 %)**. `ContentSignature` (nombre + composición del documento + nº de cotas) distingue el homónimo REAL de la copia; `WithoutExactCopies` filtra solo las copias, conservando el orden. Aplicado en `--pke-vistas` y `--pke-digest`: el soporte cuenta **planos distintos** (176), no ficheros — al limpiarlo, las recetas minadas CAMBIAN (Estructuras×fab pierde la iso) |
| **`Core/Calibration/CalibrationFamilyResolver.cs`** (PKE-P3, 92ª-nonies) | **Familia de CALIBRACIÓN de un plano**, que NO es la del proyecto: son ejes ortogonales (la carpeta «Estructuras» tiene 54 planos de PIEZA). Resuelve con la señal que hay (`.iam`+weldment→Estructura · `.iam`→Conjunto · `.ipt`+chapa→Chapa) y **declara la que falta**: caja envolvente del `.ipt` (131 planos) · iProperty de soldadura del `.iam` (68) · modelo emparejado (28). `HasProfile` avisa de que `Conjunto` no tiene perfil calibrado. Es el diagnóstico exacto del grupo K (→ pendiente P3b) |
| **`Core/Pke/TableKnowledge.cs`** (D7) | **TABLAS**: `TableZone` (rejilla 3×3 del borde) · `TablePlacementClassifier` (zona + ¿pisa las figuras? + ¿crece sobre el cajetín? + % de hoja) → firma minable `partslist@inf-der` · `TableRecipe` (forma + columnas = la INFORMACIÓN) · `TableRecipeMiner` por (familia × nivel) |
| `Core/Snapshot/SheetSnapshot.cs` (ampliado) | `TableKind` (PartsList/Revision/Hole/Bend/Custom) y **`TableInfo`** (tipo + caja + **columnas** + filas + título). `SheetInfo.Tables` es la versión RICA de `TableBoxes` (opcional: los snapshots anteriores no la llevan). **`SheetInfo.BalloonCount`** (D7b, 92ª-nonies): los GLOBOS, la señal que separa despiece de conjunto acotado — **nullable** (null = no leído, 0 = leído y no hay), leído por `InventorSheet.TryBalloonCount` y propagado a `DocumentFingerprint.BalloonCount` y al clasificador de nivel. La tabla NO sirve para eso: está en el 93-100 % de todos los planos |
| `Inventor/InventorTables.ReadAll` + `SnapshotReader.ReadSheet` | **Lector COM ampliado**: hasta hoy solo se leían las `CustomTables` y solo su rectángulo → las **listas de piezas, revisiones y taladros eran invisibles** (ver INVENTOR_BUGS §Globos y tablas). Ahora las cuatro colecciones con tipo/columnas/filas, cada familia en su try/catch. `TableBoxes` se deriva de la rica (nadie ve menos tablas que antes) |
| `Core/Drafting/DocumentFingerprint.cs` (ampliado) | `TableCount`/`TableSignatures`/`TableColumns`/`TablesOverlapViews` — **opcionales**: los `*.decisions.json` anteriores no las llevan y se declaran «sin señal», nunca como cero |

**CLI nueva (92ª)**: **`--pke-contexto <227_idw> [--knobs <csv>]`** → `contextos-pke.json` ·
**`--pke-grafo <hechos-llm.json>`** → `grafo-pke.json` · **`--pke-vistas <carpeta> [--modelos]`**
→ `recetas-vistas-pke.json` (recetas de vistas y tablas por familia×nivel). `--pke-minar` escribe
además `candidatos-pke.json`; `--pke-digest` añade `nivel`/`nivelSenal`/`tab` a cada línea.

**Resultados reales sobre los 227** (detalle legible en [conocimiento.md](conocimiento.md), que es
la exportación para el segundo analista externo): 541 hechos válidos · 0 patrones promovibles con
el umbral duro pero **8 candidatos cerca** · grafo de **624 nodos y 1.315 aristas** (158 planos →
42 decisiones compartidas) · niveles **131 fabricación / 65 conjunto / 3 montaje / 28 sin-señal**
y **5 recetas de vistas minadas** (p. ej. Tolvas×conjunto = `o2+i2+s1`, secciona el 88%, ocupa el
43% de la hoja; Estructuras×fabricación = `o2+i1`, 3 vistas, 9 cotas). Las tablas quedan «sin
señal» hasta re-extraer los 227 con `--decisiones` (COM) — pendiente declarado, no rellenado.

> ⛔ **DESCARTADO (93ª-octies) — este párrafo es HISTORIA, no estado.** Sus recuentos son
> **pre-D7b y pre-limpieza de copias**: el nivel montaje pasó de 3 a **36 planos** al leer los globos,
> el corpus limpio son **176** (no 227), las recetas son **15 por estrato** (no 5), y
> `Tolvas×conjunto` **ya no alcanza soporte** (3 planos < 8). El «secciona el 88 %» de Tolvas es
> además el **% de ISO** (legenda permutada del digest). Vigente: CONTEXTO §CONOCIMIENTO DESCARTADO
> y conocimiento.md §6.9/§6.9-bis/§6.10.

## 16. ADENDA 93ª-quater (2026-07-29) — Propósito documental por CLASIFICACIÓN + palancas PERF del pipeline de cotas

**Corrección de concepto** — `Core/Rules/DrawingPurposeAnalyzer.cs`: `Resolve(filePath,
ComponentType, fallback)`. Un `.ipt` solo resuelve a `Commercial` si el `ComponentClassifier` lo
clasificó COMPRADO (`Commercial`/`StandardPart`); pieza fabricada → propósito del flujo
(Part→Manufacturing); desconocida → fabricada. `.iam` → Mounting (sin cambios). Los 3 call sites
de `DrawingCreator` pasan `job.Component.Type` (ya viajaba en el job, coste 0). Neutro en salida
(Commercial≡Manufacturing, 74ª; las compradas no generan plano).

**Componentes nuevos de Core/Layout** (decisión pura, testeada — la ejecución COM queda en la
capa Inventor, patrón de siempre):

| Componente | Decisión que encapsula | Consumidor COM |
|---|---|---|
| `DimensionBudgetPlanner` | qué cotas entran en el presupuesto de la hoja (críticas de oficio; el resto compite por peso; descartadas declaradas; determinista) | `PartDimensionPipeline.ApplyDimensionBudget` — tras el filtro de perfil, ANTES del dedup |
| `SheetEscalationPlanner` | cuántos peldaños de hoja saltar (densidad predicha: área anotaciones × ratio² de texto / área libre nominal vs `DenseThreshold`) + **`GrowthBuysScale` (S1.1, 29ª)**: ¿crecer da a la PEOR vista ≥1 paso de hoja de escala? (§29.1) + **`GrowthRelievedPressure` (S3, 30ª)**: ¿el crecimiento anterior ALIVIÓ a la cota que lo motivó? Si no, STOP (§30.5; flag `EnableGrowthStopsWhenNoRelief`, **OFF esperando su A/B**) | `DrawingLayoutHelpers` en el punto de escalada, en la válvula S1.1 y en el criterio de parada S3 |

**Optimizaciones de la capa Inventor** (regla «leer COM una vez»):
- `PartDimensionPipeline._textBoxCache`: caja de texto por cota cacheada por vuelta; invalidada
  en cada escritura de `Text.Origin`; vaciada tras migrar a detalle. `EnableTextBoxCache` (ON).
- `SnapshotReader.Read(sheet, includeCurves, includeDimensions)`: densidad y presión piden
  `includeDimensions:false` — solo usan vistas/borde/tablas.
- Guardia de tiempo por plano en la escalada (`PlaneTimeBudgetMs`, 300 s): degrada multi-arranque,
  redistribución y reintento QA — nunca la escalada de hoja. Estadística
  `presupuesto_tiempo_agotado`.

**Interruptores nuevos (§7 del mapa de mandos)**:

| Interruptor / knob | Fichero | Default | Naturaleza |
|---|---|---|---|
| `DimensionBudgetLimit` (`pipeline.dimension_budget_limit`) | `PartDimensionPipeline.cs` | 0 = OFF | cambia salida → A/B |
| `EnableTextBoxCache` | `PartDimensionPipeline.cs` | true | mecánica; validar IDÉNTICAS |
| `EnableDensitySheetJump` (`layout.enable_density_sheet_jump`) | `DrawingLayoutHelpers.cs` | false | cambia elección de hoja → A/B |
| `PlaneTimeBudgetMs` (`layout.plane_time_budget_s`) | `DrawingLayoutHelpers.cs` | 300 000 ms | red de seguridad; REVERT 0 |

Tests: `SheetEscalationPlannerTests`, caso presupuesto en `DimensionPriorityTests`,
`DrawingPurposeAnalyzerTests` reescritos al concepto corregido.

## 17. ADENDA 93ª-quinquies (nocturna 2026-07-29) — estados tras las A/B de la noche

| Interruptor | Estado tras la nocturna | Evidencia |
|---|---|---|
| `PartDimensionPipeline.DimensionBudgetLimit` | **120 (ADOPTADO)** | Inkjet termina (117 planos/3h30) con score idéntico; 14142 intacto |
| `DrawingLayoutHelpers.EnableDensitySheetJump` | **true (ADOPTADO)** | 2 saltos en Inkjet, 0 en sano |
| `PolicyConsumptionGate.EnableViewRecipes` | **true (ADOPTADO)** | Soportación 94,7→95,1, piezas 3v sin iso (receta soporte 39) |
| `DrawingLayoutHelpers.EnforceGeometryInsideSheet` | false (evidencia guardada) | destapa defecto real P008 (358 mm); rescate no alcanza → decisión B5 |
| `DrawingCreator.EnableConjuntoAcotado` (D9, NUEVO) | false (primer disparo hecho) | Depósito `_Conjunto_Acotado`: 31 cotas/5v/secciones a Score 38 |
| `QualityBaseline.EnforceNormativeGate` (J2, NUEVO) | false (informativo SIEMPRE) | veredicto del banco lista `violaciones_normativas`; duro = regresión sobre el score |

Cadena nueva D9: `Program` (job `_Conjunto_Acotado`) → `DrawingCreator.CreateProfessionalAssemblyDrawing`
(fila A3, ya con llamador) → `StructureDrawingBuilder` + `ProfessionalAssemblyProfile`.
Cadena nueva J2: `PartDrawingBuilder` (estadística `violaciones_normativas`) → `QualitySummaryEntry.Statistics`
→ `QualityBaseline.Compare` (lista siempre; gate duro tras flag) → veredicto de `--banco`.

## 18. ADENDA 93ª-sexies (2026-07-30) — Ficha del modelo · minado estratificado · receta como composición

### Componentes NUEVOS de Core (decisión pura, testeada)

| Componente | Qué decide | Consumidor |
|---|---|---|
| `Calibration/ModelCard` | La FICHA del modelo: caja, chapa, soldadura y **geometría interior** (taladros ciegos + cajeras). `ModelCardIndex` empareja por nombre y ante duplicados gana la más completa | `CalibrationFamilyResolver.FromModelCard` · `PolicyConsumptionGate` · `CorpusStratumBuilder` |
| `DecisionMining/CorpusStratum` | El GRUPO homogéneo (6 ejes) dentro del cual un patrón tiene sentido. Los ejes sin señal van **null y se declaran**; `Degradar()` suelta uno cada vez, del más fino al más grueso; el suelo es (fuente × familia × nivel) | `StratifiedMiner` · `ViewRecipe` |
| `DecisionMining/StratifiedMiner` | El patrón en el estrato más específico CON soporte, **dejando constancia** de los ejes que soltó. `FindContradictions` detecta estratos que difieren en UN eje y responden distinto | verbo `--minar-estratificado` |
| `DecisionMining/CriterionDelta` | La diferencia motor↔humano EXPLICADA: aspecto, qué hizo cada uno, **decisión que lo explica** y knob (o `SinMecanismo`, que es resultado de primera clase). `CriterionDeltaRanker` prioriza por magnitud RELATIVA | (falta el productor automático) |
| `DecisionMining/ComplexityBands` | El eje «complejidad» con cortes MEDIDOS (conocimiento.md §6.8), no inventados | `CorpusStratum` · `ViewRecipe` |

### Componentes NUEVOS de la capa Inventor

| Componente | Qué lee | Notas |
|---|---|---|
| `ModelCardReader` | Caja, chapa, soldadura (por `ComponentDefinition` **y** `SubType`) y geometría interior | Blindado por modelo: un fichero corrupto devuelve nulls y el barrido continúa |
| `AlignmentProbe` | ALIGN-A0: la cadena cota→intent→curva→modelo→identidad, **en eslabones separados** | Miniproyecto, no producción. Abre el modelo referenciado para no medir un falso negativo |
| `RescueOutOfSheetGeometry` | — | Acerca la cota a su elemento hasta que su GEOMETRÍA entra en hoja; publica las irrescatables para que el QA baje su severidad |

### Cadenas nuevas de punta a punta

```
P3b:      --fichas-modelo → fichas-modelo.json → PolicyConsumptionGate.ModelCards
          → SetCurrentPart(pieza) → {interior?, tipo, complejidad}
          → ViewRecipeStrategy (estrato) · SectionPlanner (doble llave)

CRIT-E:   digests + fichas → CorpusStratumBuilder → StratifiedMiner
          → patrones con estrato declarado + contradicciones → minado-estratificado.txt

Receta:   --pke-vistas (+ fichas) → ViewRecipe CON estrato → ViewRecipeMiner (3 niveles)
          → recetas-vistas-pke.json → ViewRecipeStrategy.Find (más específica, degrada sola)
          → ProfileViewsConfig {MaxViewCount, MaxOrthoCount, SectionCount}
          → ViewIntentPlanner.FilterAllowed (recorta ORTOGONALES, la iso ya no cae primero)

Geom:     optimizador (coste) → RescueOutOfSheetGeometry (corrige) → QA (error vs pro-*)
          → violaciones_normativas → QualityBaseline (lista siempre; gatea con J2 duro)
```

### Verbos nuevos

| Verbo | Abre Inventor | Qué produce |
|---|---|---|
| `--fichas-modelo <raíz>` | sí | `fichas-modelo.json` (P3b) |
| `--align-a0 <idw\|carpeta> [--max N]` | sí | `align-a0-informe.txt` (miniproyecto) |
| `--minar-estratificado <corpus> [--fichas]` | **no** | `minado-estratificado.txt` (CRIT-E) |

### Interruptores tras esta sesión

| Interruptor | Estado | Evidencia |
|---|---|---|
| `EnforceGeometryInsideSheet` | **true (ADOPTADO)** | P008 90→100 con el rescate + severidad; banco verde |
| `EnableConjuntoAcotado` (D9) | **true (ADOPTADO)** | Depósito 38→45→65 |
| `EnableAssemblyOccupancySheet` | true, **acotado** a `ConjuntoAcotadoEnCurso` | ayuda al conjunto, estorba a estructuras (E02 97→96) |
| `EnableViewRecipes` | true (v2 = composición + estrato) | Soportación documento 62→77 |
| `EnforceNormativeGate` (J2) | **true (ENCENDIDO en la 93ª-septies)** | 0/25 violaciones en la referencia → banco verde con el gate ON (§19) |

---

## 19. ADENDA 93ª-septies (2026-07-30) — Productor de CRIT-D · gate J2 duro · la legenda del digest

### Componente NUEVO de Core

| Fichero | Qué hace |
|---|---|
| `Core/DecisionMining/CriterionDeltaProducer.cs` | **El productor que a CRIT-D le faltaba**: dos `DraftingDecisionSet` emparejados → `CriterionDelta` por aspecto, con estrato, magnitud relativa y la DECISIÓN que lo explica. La decisión y el knob NO los deduce el código: salen de `DeltaRuleCatalog.Vigente` (DELTA-1..5, las reglas ya medidas). Sin regla → `SinMecanismo`, que es resultado de primera clase. `Informe()` publica el % de diferencia SIN explicar |

Reglas de honestidad que implementa: un eje que un lado no trae (`Document` null, `BalloonCount`
null = pre-D7b) **no se compara** (null ≠ 0, lección D7b); por debajo de `UmbralMagnitud` (0,10
relativo) no se emite delta —es redondeo, no criterio—; y una regla solo aplica en el NIVEL para el
que se midió (DELTA-1 fabricación, DELTA-4 conjunto, DELTA-5 montaje).

### Cadena nueva de punta a punta

```
CRIT-D:   --comparar-decisiones <generado> <manual>
          → empareja por nombre (ya existía) + familia = 1ª subcarpeta del corpus
          → nivel = PlanoLevelClassifier (extensión del modelo, con RESPALDO en la ficha P3b
            — sin él el nivel salía `sin-senal` y ninguna regla podía aplicar)
          → CorpusStratumBuilder (tipo-pieza de la ficha, complejidad = nº de cotas del HUMANO)
          → CriterionDeltaProducer.Produce → CriterionDeltaRanker.Rank
          → criterion-deltas.json + criterion-deltas.txt (en la carpeta de la corrida)
```

**Medido al cerrarlo** (4 corridas × corpus de 227): 14142 34 deltas (91 % sin mecanismo) con
**DELTA-1 reproducido en 5 planos** y DELTA-2 en 3 · Depósito 9 deltas con **DELTA-4** (cotas 0 vs
46 y secciones 0 vs 2) · Tolva 15 con DELTA-4 + DELTA-1 · Soportación 16 con DELTA-1.

### Dos defectos de DATOS corregidos en `--minar-estratificado`

1. **Legenda del array `v` PERMUTADA**: el digest escribe `[total, orto, detalles, iso, secciones]`
   y el minero leía `[total, orto, iso, secciones, detalles]` → minaba `uso-iso` de los detalles y
   `uso-seccion` de las isos. Contaminó §6.8/§6.9 de conocimiento.md y DELTA-2/DELTA-3; **no** a las
   recetas adoptadas (se minan de campos CON NOMBRE del `decisions.json`). Detalle y re-medida:
   conocimiento.md §6.10.
2. **8 de 176 digests descartados en silencio**: `tab` es null en los planos sin tabla y
   `TryGetProperty` sobre null lanza, dentro de un `catch {}` mudo. Ahora el descarte se cuenta y se
   declara en la salida del verbo.

### MINEROS-ESTRATO — el minero de POLÍTICAS por estrato (1 de los 4)

| Pieza | Qué cambia |
|---|---|
| `PatternScope.Stratum` + `DraftingPattern.Stratum/Especificidad` | Un patrón puede declarar el grupo homogéneo en el que vale. Null = Global/Familia = todo lo anterior ⇒ los `politicas.json` ya escritos siguen válidos |
| `DraftingPatternMiner.MineDocumentPatterns` | Emite los MISMOS tres patrones (iso · nº de vistas · sección) a **tres alcances**: familia · familia×nivel · familia×nivel×tipo×complejidad. Una sola implementación de las métricas para los tres (si una se corrige, se corrige en todos — la lección de la legenda permutada) |
| `DraftingPatternMiner.Contradicciones` | El criterio de aceptación hecho código: patrones finos que dicen algo DISTINTO de su familia |
| `PolicyExtractor` | Las políticas de estrato viajan en un contexto propio `Estrato=…`, invisible para los consumidores previos |
| `PolicyRepository.ResolveMasEspecifica` | Resuelve por **ESPECIFICIDAD, no por prioridad**: un general con más soporte NO debe tapar al fino, porque el general es el promedio de dos criterios |
| `DocumentStrategyEngine.Decide(repo, family, stratum?)` | Lo consume tras `PolicyConsumptionGate.EnableStratumPolicies` — **OFF**: con el flag en false se prueba solo el contexto de familia ⇒ salida idéntica por construcción (fijado por test) |

```
MINEROS-ESTRATO:  --minar-decisiones (+ fichas P3b)
                  → FamilyDecisionSet CON estrato (nivel D6 · tipo · complejidad)
                  → DraftingPatternMiner (3 alcances) → Contradicciones (criterio de aceptación)
                  → PolicyExtractor (contexto «Estrato=…») → politicas.json
                  → [flag OFF] DocumentStrategyEngine + ResolveMasEspecifica
```

**Medido sobre los 227 + 1422 fichas**: 40 patrones de estrato, **10 contradicen a su familia**
(conocimiento.md §6.9-bis). La RAÍZ no se tocó (`--sin-raiz`, verificado por hash).

### ALIGN-A0bis — el puente cota→modelo, medido en corrida GENERADA

`--align-a0` sobre `output\20260730_101244`: **50/69 cotas (72 %)** llegan al modelo con `Edge`/`Face`
reales — **conjuntos acotados 100 %**, **piezas 32 %** (los intents de *Retrieve* traen `Geometry`
null), **identidad estable 0/50**. Decide el diseño: N2 en conjuntos, **N1 en piezas**, N3 solo en el
corpus humano; y el emparejamiento ENTRE SESIONES sigue sin señal. Detalle: INVENTOR_BUGS
§ALIGN-A0bis · PLAN_ALIGNMENT_ENGINE §1.4.

## 20. ADENDA 93ª-septies (tarde) — el estrato en TODOS los mineros · presupuesto por receta · huérfanos cableados

### Los CUATRO mineros por estrato (MINEROS-ESTRATO cerrado)

| Minero | Dónde | Qué emite ahora | Compatibilidad |
|---|---|---|---|
| `DraftingPatternMiner` | `Core/DecisionMining` | patrones de documento a **3 alcances** + `Contradicciones` | sin estrato en el dataset = idéntico |
| `PlanPatternMiner` | `Core/Learning` | patrones de plan por estrato + `Contradicciones` | sin `stratumOf` = idéntico |
| `DecisionMiningEngine` | `Core/Calibration` | `MinedDecisionProfile.Stratum` | sin `stratumOf` = idéntico |
| `FactMiner` | `Core/DecisionMining` | **tercer ámbito** (familia · familia×tipo · estrato) | sin `stratumOf` = idéntico |

Doctrina común, la de `ViewRecipeMiner`: se emite TODO lo que tenga soporte, de fino a general, y el
consumidor coge lo más específico y **degrada solo**. Nada se sustituye: se AÑADE.

**Resolución por ESPECIFICIDAD, no por prioridad** — `PolicyRepository.ResolveMasEspecifica` prueba
los contextos del más fino al más general y gana el primero que exista. Es la diferencia que importa:
un patrón general con mucho soporte **no debe tapar al fino**, porque el general es el promedio de dos
criterios. Consumo tras `PolicyConsumptionGate.EnableStratumPolicies` (**OFF** = idéntico por
construcción, fijado por test).

### Presupuesto de cotas POR RECETA del estrato (la Fase 1 del acotado automático)

```
PartDimensionPipeline → PolicyConsumptionGate.EffectiveDimensionBudget(techo, nivel)
   flag OFF → el techo de siempre (120)
   flag ON  → ViewRecipeStrategy.Find(estrato).MedianDimensions
              (2 en Estructuras×Chapa×simple · 5 en Tolvas · 23 en Chapa×media)
```

Números **medidos**, no inventados (D7). `EnableRecipeBudget` OFF: baja el techo de 120 a un puñado
de cotas ⇒ A/B obligatoria. Y una honestidad que va en el propio comentario del flag: esto corrige el
lado «el motor acota DE MÁS»; el DELTA-1 («acota de menos en promedio») no lo arregla un techo —
faltan cotas que *Retrieve* no trae, cauce ALIGN/F24.

### Huérfanos que pasan a tener consumidor

| Motor | Consumidor nuevo | Naturaleza |
|---|---|---|
| `MinimalViewPlanner` (E9) | `DrawingFeatureExporter` → Estadística `vistas_minimas` + log `[E9]` | **Diagnóstico medido**: 1-4 ortogonales sin cota en casi todos los planos |
| `CriterionDelta*` | `CriterionDeltaRegistry` → `DecisionReportEngine` («¿Qué NO sé explicar?») | Aditivo |
| `DraftingStandards` | `DrawingLayoutHelpers` (margen + 12 escalas) | Idéntico por construcción |
| `LearningLoop` | `--minar-decisiones` (`DescribeChange`) | Informativo |
| `DrawingExporter` | verbo `--exportar-pdf` | COM |
| ~~`FileSystemService`~~ | — | **RETIRADO** (0 referencias) |

### Corrida de validación de toda la adenda

`output\20260730_114901` (canario 14142, 9,2 min): **banco VERDE** (2 mejoras, 22 iguales, con el
gate J2 ON) y **0 regresiones** frente a la referencia `20260730_101244`. Es la corrida IDÉNTICAS que
valida el consumo de `DraftingStandards` y que confirma que todo lo nuevo con flag OFF es inocuo.

### Adenda al §20 — lo que la A/B enseñó sobre el presupuesto, y dos límites del corpus

**`EnableRecipeBudget` queda OFF con veredicto medido** (Soportación: Behaviour 83→80 %, Document
77→71, score neutro). El mecanismo está construido y probado; lo que la medida dice es que **un techo
no es el instrumento**: el motor acota DE MENOS que el delineante (DELTA-1), así que la mediana del
estrato debe usarse como OBJETIVO —algo que empuja a generar las cotas que faltan (ALIGN A1/F24)— y no
como recorte. Queda documentado en el propio flag para que nadie lo vuelva a encender sin leerlo.

**Dos límites del corpus que condicionan toda A/B de conocimiento** (medidos sobre los 176 digests):

| Límite | Medida | Consecuencia operativa |
|---|---|---|
| El canario no tiene receta | `14142-9077-301`: 6 fabricación + 4 montaje + 1 sin señal, ninguno ≥ soporte 8 | **Las A/B de recetas no se hacen en el canario**: el resultado «idéntico» es inacción, no inocuidad |
| Depósitos tampoco | 3 montaje + 2 conjunto + 3 sin señal | El outlier más informativo (10 vistas · iso 88 % · sección 100 %) se queda sin receta; alternativa = agrupar por **tipo de pieza**, no por proyecto |

**Y una nota de mantenimiento**: `DimensionViewAssignmentPlanner` documentaba «apagado por defecto»
cuando `EnableGlobalViewAssignment` llevaba ON desde la 79ª. Un analista externo lo leyó y propuso
«activarlo» como primer paso. Corregido — **la documentación del código también caduca, y cuando
caduca dirige mal el trabajo**.

### Adenda al §20 (bis) — el puente que faltaba para el estrato en las políticas

`DocumentStrategyEngine.Decide(repo, family, stratum?)` sabía resolver por estrato desde su cableado,
pero los dos puntos de consumo reales —`PolicyConsumptionGate.EffectiveViews` y `EffectiveSections`—
seguían llamándolo **sin estrato**, así que el flag `EnableStratumPolicies` era **inerte**. Se detectó
al revisar los llamadores (hecho del código, verificable en dos líneas); ⚠️ y NO por la ausencia de
marcas `Estrato=` en el log, que no prueba nada: **las `Notes` de `DocumentDecision` no se logan en
ningún punto de este camino** — el consumidor solo usa `IncludeIsometric`/`RecommendedViewCount`. Ese
hueco de observabilidad es real y conviene cerrarlo: hoy la única forma de comprobar que el estrato
decidió es **comparar la SALIDA** (nº de vistas / iso por plano) contra la corrida sin él. Añadido
`PolicyConsumptionGate.EstratoActual()`, que construye el estrato de la pieza en curso con los **mismos
dos ejes con los que se elige la receta** (`CurrentPartTipo` / `CurrentPartComplejidad`), para que
política y receta hablen del mismo grupo.

```
EffectiveViews / EffectiveSections
   → EstratoActual()  (tipo + complejidad de la ficha; null sin ficha)
   → DocumentStrategyEngine.Decide(repo, familia, estrato)
   → ResolveMasEspecifica: «Estrato=fam×nivel×tipo×compl» → «Estrato=fam×nivel» → «Familia=fam» → Global
```

⚠️ **La complejidad de generación es el PROXY** (rasgos del modelo) y la del minado es la banda real
(nº de cotas): cuando no coinciden, la resolución **degrada sola** al estrato `familia×nivel`. Es el
comportamiento honesto, no un fallo — y es el pendiente COMPLEJIDAD-proxy.

**Regla de método que sale de aquí**: *un flag ON no es un flag que actúa.* La prueba de que un
mecanismo se ejecutó tiene que estar en el log de la corrida, y verificarla es parte del A/B.

## 21. ADENDA 93ª-octies (2026-07-30) — ALIGN A1 · E9 · las tres salvaguardas · CÓMO SE MIDE

### Componentes nuevos

| Fichero | Qué hace |
|---|---|
| `Core/Alignment/AlignmentMatcher.cs` | **ALIGN A1**: cobertura cota↔arista **RECTA** con nivel de certeza declarado — **N1** construcción · **N2** intent · **N3** proximidad. Un N3 nunca es exacto; el `% de rectas sin cota` es informativo (el delineante acota 5-9 de cientos) |
| `Inventor/AlignmentRegistry.cs` | El enlace **N1**: guarda la curva que el generador ya conocía al crear la cota (antes se tiraba). Por HOJA, no persiste (el `TransientKey` no sobrevive a reabrir: A0-bis midió 0/50) |
| `Core/Pke/KnowledgeCrossCheck.cs` + verbo `--cotejar-conocimiento` | **El detector de conocimiento falso**: cotejo recetas ↔ minado estratificado (mismo corpus, caminos distintos). Primera ejecución: **17 grupos, 0 discrepancias** |
| `tools/Flags-Obsoletos.ps1` | Detector de comentarios de flag caducados. Estado (27ª): **40 flags · 20 knobs · 30 documentos, 0 contradicciones**. ⚠️ **Hueco conocido**: no cazó los dos knobs falsos de la tabla §7.2 de este documento (`LocalPressureCost`/`ComfortDepthCostPerCm` decían 0 con 60 y 12 reales) — el formato de esa tabla se le escapa. Anotado en PENDIENTES |
| `PolicyConsumptionGate.LastDecisionNotes` → `consumo_delineante` | **Observabilidad del consumo**: qué receta/política decidió, con su estrato y confianza, en el log y en el informe |

### Los dos detectores, DENTRO del CI (94ª, PASO 0) — ya no dependen de que alguien se acuerde

`tools/CI.ps1` ejecuta los dos como pasos propios **tras la suite** (antes del corte de
`-SoloDominio`, porque ninguno abre Inventor ni necesita corrida):

| Paso | Qué corre | Qué hace el CI con su exit |
|---|---|---|
| **[F]** | `tools\Flags-Obsoletos.ps1` — **dos pasadas desde la 96ª**: (a) el comentario del flag vs su valor · (b) los `.md` de `documentacion/` vs el valor real | `1` ⇒ **FALLO** del CI (una documentación caducada DIRIGE MAL el trabajo) |
| **[K]** | `--cotejar-conocimiento <corpus>` (default `..\..\227_idw`, override con `-Corpus`) | `1` ⇒ **FALLO** como *aviso duro*, no como error de build · `2` ⇒ **OMITIDO en amarillo** (sin corpus en esta máquina: no se afirma nada) · otro ⇒ fallo |

**La pasada de los `.md` (96ª) y su disciplina**, que es lo que la separa de un buscador de palabras:
el **HISTORIAL queda fuera** (es bitácora: «lo dejó OFF» allí es correcto, no una contradicción) · una
línea que afirma **las dos cosas** es relato legítimo · y una línea que **escribe el valor real** está
describiendo, no afirmando. ⚠️ Sus **tres primeros hallazgos fueron los tres FALSOS** —el patrón `ON`
no cazaba «ADOPTÓ» y la propia fila que documentaba el bug se autodenunciaba—; corregido antes de
darlo por bueno, porque *un detector que fabrica hallazgos falsos hace el daño que pretende evitar*.

**Probados por su lado malo**, que es la única forma de saber que un detector detecta (94ª):
· flag con comentario contradictorio inyectado ⇒ CI **exit 1** («25 flags revisados, 1 contradicción»)
· `.md` que afirma «Flag OFF» con el flag en `true` (el caso REAL de D9) ⇒ **exit 1** con fichero y línea
· corpus con la **legenda `v` permutada** —el bug real de la 93ª-septies— ⇒ **10 discrepancias sobre 17
grupos** y CI **exit 1** · corpus ausente ⇒ omitido y CI verde.

⚠️ **Y de paso, un juez que no veía el código de hoy**: el Nivel 1 corría con `--no-build` y
`src\Core.Tests` **no está en la .sln**, así que el Nivel 0 no lo recompilaba — la suite podía dar
verde (o faltarle bloques) sobre el binario de la última compilación manual. Corregido: Core.Tests se
compila en su propio paso.

### E9 en la 94ª — la atribución cota→vista, y por qué el techo NO estaba en el criterio de crecer

**Componente nuevo**: `InventorDimensions.AnchorPoints(dim)` — los `IntentX.PointOnSheet` de una cota,
cada lectura blindada. Absorbe el `SnapshotReader.ReadAnchors` privado (había **dos** formas de
preguntar por los anclajes y esa misma clase pedía por comentario que hubiera una sola).

**La regla de oficio que codifica**: para atribuir una cota a su vista se usa el **ANCLA**, no el
TEXTO. El ancla está sobre la geometría dibujada ⇒ cae dentro del rectángulo de su vista SIEMPRE; el
texto no, porque el optimizador lo saca fuera **legítimamente**. Y es más barato: 1-2 lecturas COM por
cota, en vez de una caja de texto por cota **y por vista**.

**Efecto medido** (Soportación, 20 planos): la señal falsa «cotas sin vista» baja de 7-8 por plano a
**0-1** y los crecimientos de **22 → 4**; el score medio recupera 0,3.

⭐ **Y el hallazgo que cierra el frente**: con las **dos** variantes buenas del criterio, el eje
**Document** del Behaviour BAJA (77 → 72/74) y el eje **Layout** se hunde (88 → **73**). **Quitar
vistas sube el score y ALEJA del delineante** — mismo patrón que `EnableRecipeBudget`, y coherente con
DELTA-1. El Layout 88→73 pone número al riesgo ya declarado (celdas en la posición de la rejilla
COMPLETA ⇒ huecos): el techo real es el **layout de la rejilla**, no el criterio de crecer. Tabla
completa y corridas en PLAN_VISTAS_MINIMAS §ESTADO VIGENTE y en el comentario del flag.

**Control de inercia** (no por construcción, por medida): canario nuevo `20260730_144641` con el flag
OFF ⇒ **25/25 planos idénticos** a `20260730_131919` ignorando `tiempo_analisis_ms`, banco verde (2
mejoras, 22 iguales) y framework 89/0/1. Y el refactor de anclas no altera la extracción:
`.decisions.json` **byte-idéntico** al re-extraer un plano de la referencia con el binario nuevo.

⚠️ **Trampa de método descubierta aquí**: `--comparar-decisiones` necesita que la corrida tenga sus
`*.decisions.json`, y esos los produce **`--decisiones <carpeta>`** en una pasada COM aparte. Sin ese
paso el comparador dice «0 generado(s)… ningún plano casó» y sale **exit 2** — que se lee como avería
y es solo un paso que falta. Las corridas de referencia lo tenían hecho; una corrida nueva, no.

### E9 — arranque mínimo: peldaño de la escalada, medido y revertido (93ª-octies, histórico)

El peldaño `tryGrowViews` vive en `BuildViewsAndArrangeDimensionsWithSheetEscalation` junto al
reintento QA (necesita el uso real de cada vista y el QA hecho) y usa el mismo idioma que los demás
peldaños: borrar cotas → `continue` en la MISMA hoja. La decisión es de Core (`MinimalViewPlanner`).
**Veredicto medido (Soportación, 20 planos)**: arranque mínimo SIN crecer **2,50 vistas / score 96,45**
(mejor que la referencia 3,00 / 96,05); **con** crecimiento vuelve a 3,00 y baja a 95,85 (mínimo 86).
Flag OFF con la causa identificada: la señal «cotas sin vista» se medía por contención estricta del
texto en la caja de la vista, y el optimizador saca textos fuera legítimamente.

### CÓMO SE MIDE Y SE COMPARA (los cinco sistemas, para no mezclarlos)

| Sistema | Qué produce | ¿Gatea? |
|---|---|---|
| **Score del plano** | `100 − Σ(penalización × peso)`; tabla: fuera-de-hoja 10 · consistencia 8 · tabla-colocación 8 · cobertura 6 · solape 5 · invade-vista 4 · acotación-general 4 · solape-tabla 4 · redundancia/duplicados 3 · cruce-línea 2. Suelo de 1 punto por defecto real | Sí (es el score) |
| **Ejes jerárquicos J1 + gate J2** | `score_normativo/fabricacion/layout` re-puntuados con la MISMA tabla + `veredicto_jerarquico` + lista `violaciones_normativas` | **J2 ACTIVO**: una violación normativa es regresión por encima del score |
| **Banco** (`--banco`) | Por plano: score, errores y warnings de **gating** (todos menos `pro-*`/`sem-*`/`fun-*`) vs su línea base; plano ausente = fallo | Sí — mantener-o-mejorar |
| **Behaviour** (`--comparar-decisiones`) | Media de los ejes disponibles: **Document** (vistas·iso·detalles·vista principal·ocupación·balance·escala) · **Drafting** (selección·referencias·agrupaciones·orden·vistas[·semántica]) · **Layout** (cadenas·encadenado·baseline·dirección·posición de texto·radiales). Umbrales 95/95/90/90/95/95 | No — informa el estilo |
| **Coste de similitud** | Distancia ponderada de métricas (cruces y solapes 5,0 · leaders 4,0/3,0 · densidad y separación 3,0 · … · **`adn_*`/`decision_*` en 0,0** por doctrina D7). Umbral del banco profesional: **440** | Solo en el banco 7 |

**Y las cuatro trampas de comparación**: no comparar `.quality.txt` por hash (`tiempo_analisis_ms` es
un reloj) · no juzgar por exit code · el canario no vale para A/B de recetas (no tiene receta) · **un
flag ON no es un flag que actúa** (probarlo por log o por salida).

⚠️ **Trampas 5 y 6, medidas en la 97ª**:
· **La cobertura del comparador cambia por proyecto** — canario **10/25** planos emparejados ·
  Soportación **10/20** · Tolva **2** · **Depósito 1 de 28**. Un exit 0 sobre un proyecto de
  cobertura pobre puede ser *delta 0 por inacción*: comprobar que los planos que el cambio TOCA
  están entre los emparejados.
· **El gate promedia** — Soportación pasó con «Document −1, dentro de tolerancia» mientras un plano
  perdía **8 puntos**. Toda A/B que toque planos concretos se cierra con la tabla **plano a plano**
  de `decisiones-coincidencia.csv`, cruzada con la estadística que el propio mecanismo escribe
  (p. ej. `vistas_podadas`), no con la media.

---

## 22. ADENDA 97ª (2026-07-31) — EL ORDEN DE LA GENERACIÓN: podar ANTES de colocar

> **Orden del usuario**, y la corrección más importante de esta tanda: *«primero se deben extraer
> las cotas, después clasificarlas cada una en la vista donde se va a dibujar, después descartar
> las vistas que no tengan cotas visibles asociadas y ya después es cuando se calcula la colocación
> de vistas y cotas sobre el plano»*.

### 22.1 Qué estaba mal, con su número

La poda de vistas mudas (96ª) era **el último paso**: se borraba la vista con la hoja ya compuesta y
ya puntuada. Consecuencias, las dos medidas:

| | Antes (poda tardía) | Ahora (poda previa) |
|---|---|---|
| Cuándo decide | al final | en cuanto las cotas existen y antes del optimizador |
| El hueco de la vista borrada | **se queda** — nadie recoloca | **no existe**: la rejilla se re-planifica |
| Qué ve el QA | la hoja **antes** de podar (score ciego a la poda) | la hoja final |
| Suelo de ortogonales | **3**, obligado por el daño medido | **1** (un plano necesita una vista) |

**La medida que lo dictó** (eje Document del Behaviour, plano a plano, 97ª): con 4 ortogonales
podando 1 → **+3 · +2 · +3**; dejando 2 → **+5 y −5** en dos hojas gemelas; dejando **1** → **−8**.
Los demás planos emparejados salieron **idénticos** ⇒ efecto atribuido, no ruido. *El daño no lo hace
quitar la vista: lo hace dejar su hueco.*

### 22.2 Piezas nuevas

| Componente | Capa | Qué hace |
|---|---|---|
| `ViewLayoutPlanner.PlanStandardGridViews(…, orthoNames, includeIso)` | Core puro | **Rejilla estándar para N vistas** — la que faltaba para **montaje y conjunto**, que es donde la poda actúa. Con 4 devuelve la histórica **idéntica al cm**; con 3, dos arriba + una abajo a todo el ancho; con ≤2, una fila a altura completa. Hermana de `PlanPartGrid(…, orthoNames)` (pieza) y con su mismo reparto |
| `MuteViewPruner.Decide(…, minOrthosAfterPrune)` | Core puro | El **suelo es parámetro**, no constante: depende de CUÁNDO se poda (3 con poda tardía, 1 con poda previa) |
| `DrawingLayoutHelpers.DecideMuteViews` | Inventor | La **decisión** separada del borrado: la usan los dos regímenes |
| Peldaño de **poda previa** en la escalada (`EnablePrunePreLayout`, **OFF**) | Inventor | Tras `produceDimensions`. ⛔ **RECHAZADO con las dos variantes** —v1 regenerando las cotas y v2 moviendo las vistas sin regenerar— que dan resultado **idéntico** (83·74·88·87, banco rojo). Ver §22.4: la causa no es lo que parecía. Detalle de implementación que sí vale: el reparto se decide **antes** de borrar, porque `SafeName` sobre un COM ya borrado devuelve vacío y el filtro posterior dejaba una vista fantasma en los arrays |
| `DrawingLayoutHelpers.SurvivingOrthoNames` / `PrunedPreLayoutCount` | Inventor | Estado por hoja + la prueba de que actuó (alimenta `vistas_podadas`) |

Interruptores: **`EnablePrunePreLayout`** (poda previa; OFF = régimen tardío de la 96ª con suelo 3) ·
`EnablePruneMuteViews` (REVERT total de la poda).

### 22.3 Selector de vista por TALADROS (petición del usuario)

*«En los planos de fabricación, si existen agujeros, una de las vistas seleccionadas debe ser aquella
en la que aparecen visibles»*. `Core/Layout/HoleViewSelector` existía desde la 96ª **sin un solo
consumidor**; en la 97ª se cablea en **dos** puntos, bajo `EnableHoleViewSelection`:

1. **Composición** (`ComputePartGridCells`): si el recorte se llevó la vista donde los taladros se ven
   redondos, se **repone sustituyendo a la menos importante** — el número de vistas lo decide la
   receta del delineante, no esta regla.
2. **Atribución del Ø** (`PartDimensionPipeline.PickOwnerView`): cuando la misma cota de diámetro
   aparece en varias vistas, gana la vista donde el agujero se ve **redondo**. Hasta ahora ganaba la
   **menos cargada**, criterio que no sabe nada de si el taladro se ve redondo o de perfil.

Observabilidad: `[Taladros] …` en el log y estadística `vista_taladros` en el informe.

### 22.4 ⭐ POR QUÉ la poda previa sale peor: **el plano deja de crecer de hoja**

Las dos variantes (regenerando cotas y moviendo vistas) dan **exactamente** el mismo resultado, lo
que ya descarta la explicación fácil («regenerar pierde cotas»). Trazado en el log del plano E03:

| | Poda **tardía** | Poda **previa** |
|---|---|---|
| Vueltas de la escalada | **4** | **1** |
| Recorrido | A3 1:20 con 1 conflicto → redistribución a 1:25 **revertida por la guardia** → sigue el conflicto → **crece a A2** → cabe a **1:10** | se poda, las 3 supervivientes se reparten la hoja, **ya cabe en A3 1:20** y termina |
| Hoja final | **A2 · 1:10** | **A3 · 1:20** |
| Cobertura de unión | 1 de 4 · 2 de 6 | 2 de 4 · 3 de 6 |
| Score | **96** | 94 |

**El hueco de la vista muda actuaba como presión que empujaba la escalada**, y era la hoja mayor —no
la vista— la que daba sitio a las cotas de unión. Y como `unionCoverage` se **sobrescribe en cada
vuelta** (`StructureDrawingBuilder`: `unionCoverage = coverage` dentro de `produceDimensions`), el
informe refleja siempre **la última**: en tardía la de A2, en previa la de A3.

⇒ No es un defecto de implementación sino una **disyuntiva de oficio**: hoja A2 con una vista muda y
más cotas de montaje, o hoja A3 sin vista muda y menos. Mientras nadie la decida, manda el juez que
gatea (el banco) y el régimen vigente es el tardío con suelo 3.

⚠️ **Consecuencia para la directiva de no-regeneración** (PENDIENTES §🏛️): adelantar decisiones de
composición **cambia el punto de la escalada donde el plano "ya cabe"**. Cualquier reordenación
futura debe fijar el tamaño de hoja con un criterio propio, no dejarlo emerger de si las cotas
caben — que es como se decide hoy.

### 22.5 ⭐⭐ LA CAUSA RAÍZ: el umbral de ancla estaba en centímetros de PAPEL

> Perseguida a instancias del usuario («*¿pero por qué se pierde el ancla a veces?*»), y es el
> hallazgo de más alcance de la tanda: explica por qué **la misma pieza pierde cotas de montaje solo
> por dibujarse a otra escala**.

**El defecto**, en `StructureDrawingBuilder.ScanPositionAnchors`:

```csharp
private const double MinimumEdgeLengthCm = 0.3;          // centímetros de PAPEL
var dx = end.X - start.X;                                 // StartPoint/EndPoint = coords de HOJA
if (Math.Sqrt(dx*dx + dy*dy) < MinimumEdgeLengthCm) continue;   // deja de ser ancla
```

Ese umbral decide **qué arista puede anclar una cota de posición**, y se compara contra la longitud
**dibujada**. Traducido al modelo, el criterio de «arista despreciable» cambia con la escala:

| Escala | 0,3 cm de papel equivalen a |
|---|---|
| 1:5 | 1,5 cm de modelo |
| **1:10** | **3 cm** |
| **1:20** | **6 cm** |
| 1:50 | 15 cm |

⇒ Al quedarse E03 en A3 1:20 en vez de crecer a A2 1:10, el criterio **se duplicó en el modelo** y
toda arista real de 3 a 6 cm —el ala de un angular, el canto de una chapa— **dejó de existir para el
buscador de anclas**. De ahí los dos síntomas medidos a la vez: `sin_ancla` (no hay candidata) y
`cruce` (con menos candidatas hay menos pares entre los que buscar uno limpio).

**Las tres reglas que lo cierran** (97ª, orden del usuario: *«no puedes descartar una cota elegida
como necesaria para montaje y fabricación por falta de ancla o por cruce»*):

| Regla | Interruptor | Qué hace |
|---|---|---|
| **Umbral en el MODELO** | `EnableScaleAwareAnchorFilter` | `minLen = max(0,05 papel; MinimumEdgeModelCm × escala)`. Una arista de 3 cm es despreciable —o no— **siempre**. A 1:10 la salida es **idéntica** (3 × 0,1 = 0,3, el valor de siempre) |
| **El ancla se busca** | `EnableAnchorSearchWidening` | Si un extremo no tiene candidata, el radio se dobla por pasos **con tope en `span/2`**: más allá, el ancla estaría más cerca del otro extremo y la cota **mediría otra cosa**. Se agota la búsqueda; no se inventa |
| **El cruce se recoloca** | `EnableRelocateOnCrossing` | La cota sube de fila hasta 4 veces; si aun así cruza, **se coloca igual** (`StructurePositionPlanner.NearestAnchorPair`, nuevo en Core). Invierte el criterio de la 41ª —«mejor un hueco honesto»— con este razonamiento: **un cruce es un defecto VISIBLE que el QA puntúa; una medida de montaje que falta no la ve nadie** |

**Que a escalas grandes entren MENOS anclas no es un efecto colateral: es la misma corrección.** A
1:5 el umbral viejo admitía como ancla de montaje aristas de **1,5 cm de modelo** —un chaflán, el
canto de una chapa—, que no son referencias de montaje; a 1:20 rechazaba aristas de 5 cm que sí lo
son. El filtro no era más permisivo o menos: **no significaba lo mismo en cada plano**. Ahora el
criterio es único y comprobable: en el canario a 1:5, *«'Frontal' anclas/X: 111 admitidas, 139
descartadas (umbral 0,60 cm de papel = 3,0 cm de modelo a escala 0,2)»* — esas 139 son aristas de
menos de 3 cm reales.

⚠️ **Lo que sí queda abierto es el VALOR**: `MinimumEdgeModelCm = 3,0` está tomado de lo que el
umbral de papel valía a 1:10 (la escala más común), **no medido**. Es la constante que la A/B tiene
que calibrar; candidato alternativo, el criterio relativo al tamaño que ya existe en la clase
(`_minEdgeLengthCm = max(1,5; maxDim × 0,03)`), que ajustaría el umbral a la pieza y no a una cifra
fija.

Observabilidad (para que la mejora sea comprobable y no casualidad): `anclas/X: N admitidas, M
descartadas (umbral … = … a escala …)` por vista, y `+N ancla_ampliada +N recolocada
+N cruce_aceptado` en la línea de cada eje.

**Medido en el canario** (`20260731_141954` vs `20260731_124258`): unión E01 eje Z **6/15 → 9/15**
(`cruce` 3→0) · E03 **2/6 → 3/6** (`sin_ancla` 1→0) · cotas totales E01 22→**25** · Behaviour
84·75·88·**88**. **Precio, sin adornos**: banco **ROJO** — E01 score 98→81 con **7 `cruce-linea`**
nuevos. Las cotas rescatadas están en el plano, pero cruzando. Es la disyuntiva que la regla del
usuario plantea, y el PASO 1 de la 98ª (contrato de fila) es el candidato a resolverla.

### 22.6 🧱 EL CONTRATO DE FILA — `RowConstraint` en el optimizador (diseño del usuario)

**El fallo, verificado**: `StructurePositionPlanner` decide la **fila** de cada cota de posición
(`ViewPlacementState.LevelSpans` → `offset = Base + fila × Step`) y esa intención **se perdía**: el
`DimensionLayoutOptimizer.Item` no tenía campo de fila ni la función de coste término alguno. Peor: el
contrato de `DirX`/`DirY` declara que para las lineales la dirección preferente es la perpendicular a
la línea de cota, *«**cambiar de fila es el movimiento natural**»*. El optimizador no ignoraba la
escalera: **estaba diseñado para cruzarla**, porque nadie le había dicho que fuera un contrato.

| Pieza | Dónde |
|---|---|
| `Item.RowBandCm` (`double?`) — semiancho de la banda, medido **perpendicularmente** a la línea de cota. `null` = sin contrato = comportamiento idéntico | Core |
| `Settings.RowViolationCost` — coste de salirse | Core |
| `EnableRowContract` + `_rowContracted` (marcado al crear cada cota de posición; banda = medio paso de escalonado) | Inventor |

⚠️ **El valor está ACOTADO por los de al lado, y lo fijó la suite antes de gastar una corrida**: tiene
que quedar **entre el cruce (800) y el solape (2000)**. Por debajo de 800 no defiende nada; **a 2000 o
más deja de ser coste y se vuelve VETO** — al optimizador le sale más barato dejar dos textos ENCIMA
que sacar uno de su fila, que es el fallo simétrico. Con el 4000 propuesto de partida el test falla
con un conflicto duro sin resolver. **Vigente: 1200**, y el test fija ambos límites.

**El reparto de responsabilidades que esto fija**, y que conviene no volver a mezclar:
**1. el planificador decide la fila · 2. el optimizador coloca DENTRO de ella · 3. si no hay sitio, el
planificador sube la cota a la siguiente fila — cambiar de fila es decisión del planificador, NUNCA
del optimizador.**

⛔ **A/B NEGATIVA (98ª)**: con el contrato ON los `cruce-linea` de E01 **suben 8→11** (score 81→79),
unión y Behaviour intactos. La causa encaja con el diseño: el paso 3 del reparto (subir de fila)
**no está implementado**, así que confinar la cota le quita al optimizador su única escapatoria y el
conflicto reaparece como cruce. `EnableRowContract = false`; condiciones de re-prueba en PENDIENTES §6.

---

## 23. ADENDA 98ª (2026-08-03) — Reverts medidos · banco re-referenciado · las reglas PRO ante el corpus

### 23.1 Veredictos de mecanismos (los tres con predicción escrita antes de medir)

| Mecanismo | Veredicto | Detalle |
|---|---|---|
| `EnableRowContract` (contrato de fila) | ⛔ **NEGATIVO y revertido**: E01 `cruce-linea` **8→11** (score 81→79), unión y Behaviour intactos. Causa de diseño: el paso 3 del reparto (el planner SUBE de fila) no existe — confinar sin válvula convierte el conflicto en cruce | §22.6 · PENDIENTES §6 |
| `MinimumEdgeModelCm` | ✅ **3,0 calibrado por descarte**: 1,5 añade cruces sin ganar unión; 4,5 idéntica con menos margen; la unión fue INSENSIBLE al rango [1,5-4,5] | PENDIENTES 0.2 (cerrada) |
| Reglas de ancla (0.1) | ✅ **ADOPTADAS por orden del usuario**: banco **regenerado** desde `20260731_141954` (**25 planos**, incluye ya el conjunto) y línea base del canario añadida a `banco-behaviour.csv` (84·75·88·88) ⇒ **gate R1 armado en los 3 proyectos** | SIGUIENTE_SESION |

### 23.2 Componentes nuevos

| Componente | Capa | Qué hace |
|---|---|---|
| `ProConfidence` (High/Medium/Low) en `ProFinding` | Core | Certeza POR REGLA (2ª revisión del usuario): PRO-01/02·07·11 High · PRO-03/04·05·09 **Medium** (señal con excepciones legítimas / umbral sin calibrar) · PRO-14/16 **Low** (heurística sin semántica). Mensajes intactos; el Cap hereda la confianza de su categoría. No toca score ni gating |
| `DrawingQualityAnalyzer.ExtractProfessionalFindings` | Inventor | La extracción PRO separada del informe: la MISMA lectura blindada + los MISMOS analizadores, invocables sobre una hoja cualquiera (anti-divergencia por construcción) |
| `ProCorpusAuditor` + verbo **`--pro-corpus <carpeta> [--max N]`** | Inventor/App | Ejecuta las reglas PRO sobre los .idw HUMANOS → `pro-corpus.csv` (hoja × categoría × confianza, con denominador) + resumen. El paso «observar» que va antes de cualquier coste |
| `layout.max_stagger_attempts` (antes `const MaxStaggerAttempts=12`) | Inventor/binder | **El ALCANCE como knob** [12,36]: la restricción activa que H2 confirmó (9,6 cm contra defectos a 23-29 cm). 12 = exacto |
| `structure.minimum_edge_model_cm` | Inventor/binder | El umbral de ancla, calibrable por familia [1,0-6,0] (plan de separación §15) |

### 23.3 ⭐⭐ El corpus juzga a las reglas (el resultado que reordena el frente de legibilidad)

`--pro-corpus` sobre los **227 planos humanos** (237 hojas) × la corrida generada de referencia:
**ninguna regla PRO presenta el patrón humano-limpio/motor-sucio** — familias mezcladas 43 % humano
vs 52 % motor · jerarquía invertida **32 % humano vs 4 % motor** (¡el motor es más estricto que el
oficio!) · vistas desalineadas 44 % vs 0 %. Única validada: `pro-detalle-colocacion` (3 % vs 0 %).
⇒ ⛔ «PRO-\* al coste» **cerrado en negativo por medida**; el gap real es la **LONGITUD** (leader
~40 mm humano vs 70+ motor). Tablas y consecuencias: conocimiento.md **§6.12** ·
PLAN_LEGIBILIDAD_COTAS **§2-sexies** · CONTEXTO tabla ⛔ (+2 filas).

### 23.4 El marco arquitectónico nuevo

**[PLAN_SEPARACION_PLANNER_LAYOUT.md](PLAN_SEPARACION_PLANNER_LAYOUT.md)** (plan del usuario,
cotejado punto a punto contra el código): capas Evidence → Understanding → DimensionPlan → ViewPlan
→ SheetPlan → Layout; qué existe ✅, qué es parcial 🟡 y qué se implementa 🔨 con su A/B; la
reutilización del RowContract (patrón `RowBandCm` para los tiers Required/Preferred/Optional) y el
**gate «observar antes de restringir»** delante de toda la fase C. `DimensionBudgetLimit` y
`MaxCopiesPerDimensionValue` reclasificados como **guardias de seguridad** en su comentario (§3/§7
del plan): no son reglas de delineación.

---

## 24. ADENDA 99ª-100ª (2026-08-03) — Observabilidad total · el árbitro de composición

> El marco: [PLAN_SEPARACION_PLANNER_LAYOUT.md](PLAN_SEPARACION_PLANNER_LAYOUT.md) (autoridad
> exclusiva por capa) · [AUDITORIA_AUTORIDAD.md](AUDITORIA_AUTORIDAD.md) (mapa vivo + gate de 6
> preguntas). Doctrina de la era: MORATORIA sobre el optimizador · observar antes de restringir ·
> ningún optimizador soluciona por geometría una decisión de capa superior.

### 24.1 Componentes nuevos de Core

| Componente | Qué hace |
|---|---|
| `Layout/ViewPlanner.cs` — `ViewRequirement` (Required/Preferred/Optional/Forbidden + **Reason**), `Plan()`, `Unmet()` | La SEMILLA del ViewPlan (99.2): necesidades declaradas con motivo; el déficit se DECLARA, jamás se corrige aquí |
| `ViewPlanner.Resolve()` + `ViewResolution` (**100.3, el ÁRBITRO**) | REQUIRED > PREFERRED > DEFAULT, decisión EXPLICABLE (motivo por vista) · el Required que la receta recortaría se conserva **AÑADIENDO** (la sustitución fue la A/B negativa de la 98ª) · `required_preserved`/`preferred_applied`/`conflicts_resolved` · Required insatisfacible se declara, nunca se inventa vista · 4 casos de suite |
| `Layout/DetailPlacementPlanner.cs` | P1 del plan de detalles: candidata libre más cercana/alineada al origen; empate ⇒ orden histórico; vacío ⇒ −1. A/B positiva SIN adopción (P010 75→84) — espera zonas del SheetPlan |
| `Quality/ProConfidence` en `ProFinding` | High/Medium/Low por regla PRO (2ª entrega); el Cap hereda; solo `pro-detalle-colocacion` validada por el corpus (3 % humano) |
| `QualityDiagnosisEngine.LayerOf` + `diagnostico_capa` | Diagnóstico causal v1: la CAPA responsable (seleccion/composicion/colocacion) por peso |
| `Snapshot/ViewInfo.Orientation` + `DocumentFingerprint.OrthoOrientations` | Orientaciones de cámara persistidas en `.decisions.json` — el eje `vistas` del comparador era CIEGO a intercambios (Fijacion 80: 100 % con Lateral↔Superior cambiadas) |

### 24.2 Capa Inventor — instrumentación y flags

| Pieza | Qué |
|---|---|
| **`CompositionDecisionTrace`** (100.1 pieza · **100.4 chapa+estructura**) | `[Composicion] planned→applied` con snapshots por etapa y mutaciones ATRIBUIDAS; métricas `composition_decision_mutations` · `composition_authority_owners` · `authority_conflict`. Etapas por ruta — pieza (`ComputePartGridCells`): Receta → **ViewPlan(árbitro)** → Taladros → E9 · chapa (`PartDrawingBuilder`): clasificación → Escalada(gemelo) + `detalles_agresivos=escalada-chapa\|qa-loop` · estructura (`StructureDrawingBuilder`+`BuildStandardGridViews`): planificada → Perfil/Política → poda persistida → Sección → PodaTardía, contra la hoja GUARDADA (resta sin etapa = `???`) |
| `[ViewPlan]`/`viewplan_resolucion` | Declaración de necesidades + resolución del árbitro (explicable) |
| `[CotasPlan]` + `[BorradoCota]` (R5) | retrieved/finales/detalle + TODO borrado con motivo (embudo único `TryDeleteDimension`, 7 llamadores) + `cotas_borradas_desglose` |
| `[SheetPlan]` | Zonas de facto (ViewZones con coordenadas · TitleBlockZone · `InfoZone:AUSENTE` con la tabla desactivada) |
| `[DetalleHueco]` + `detail_origin_distance` | Diagnóstico por candidata de detalle (qué la bloquea) + LA métrica de P1 |
| `cruces_extension_contorno` | Recuento observacional (revisión visual #2): segmentos de cota × curvas de vista — es TECHO crudo (incluye cruces legítimos); refinar antes de regla |
| `ProCorpusAuditor` + verbo `--pro-corpus` | Los MISMOS analizadores PRO del QA sobre los .idw humanos (el instrumento de «observar antes de restringir»; 227 medidos) |
| Flags de composición — **estado al cierre de la 28ª (05-08)** | ⚡ **SIETE EN PRODUCCIÓN**: `EnableViewPlanArbitration` (03-08) · `EnableCompositionAuthority` + `EnableInformedViewSuppression` + `EnableEmptyDetailRollback` (27ª) · `EnableStructureCompositionAuthority` + `EnableSheetMetalCompositionAuthority` (28ª ⇒ **las 3 rutas bajo contrato: PROBLEMA 1 cerrado**) · `EnableComposeBeforeGrow` (S1 del SheetPlan, 28ª — §28.1). **OFF con medida**: `EnableDetailPlacementPlanner` (P1.b positivo sin adoptar — su A/B **reabierta** en la 28ª) · `EnablePrunePreLayout` (**cerrado con 3ª A/B en la 28ª**, §28.3) · `EnablePartInfoTable` (false por orden del usuario) · `EnableHoleViewSelection` (⚰️ candidato a borrado: traslado al árbitro demostrado) · señal `ArbitrationRequiredView` (aislada a propósito) |
| **Instrumentación 20ª-26ª (pieza)** | `[Cobertura]` (matriz de información: característica→vista-por-EJE→cota→referencia→estado con evidencia; `InformationCoverageEngine`) · `[DimensionPlan]` (plan + veredictos de supresión por vista con colocación real) · `[Reasignacion]` (cota-a-cota por 3 escalones solo-snapshot: valor Ø-o-radio → ancla-sobre-círculo → **arista compartida por EdgeKey**) · `[Supresion]` (decisión + **GATE 100.5.4-A de conservación**: multiset de valores antes=después) · `[ViewAuthority]` (planned→resolved del engine) · `view_unique_information_pct` real (F5) |
| **Core nuevo (Dimensioning/Layout)** | `InformationCoverageEngine` (+`AllowedViews` por eje · espesor de placa ratio ≥4) · `DimensionPlanner` (Plan/TrySuppressView/ProposeReassignments) · `CompositionPlan` (+`Purpose` por vista) · `ViewAuthorityEngine` (11 señales → 1 decisión con precedencias declaradas) — todos con suite (**83 bloques**), consumo observacional o gated |
| Knobs nuevos en binder | `structure.minimum_edge_model_cm` [1,0-6,0] · `layout.max_stagger_attempts` [12-36] |

### 24.3 El estado de la autoridad de composición (medido, no supuesto)

Con los flags vigentes, **la Receta es el ÚNICO mutador efectivo** de la composición de pieza
(100.2: 12/12 en Soportación, `−Superior · −Trasera`), y **5/12 piezas (42 %) contradicen un
`Required:Top` declarado** — mutación real, no complementación (Fijacion 80 entre ellas: el caso
que la A/B de taladros sufrió a ciegas). El árbitro 100.3 existe para resolver EXACTAMENTE eso —
una vez, con motivo — sin destruir el conocimiento de la receta (regla congelada de la 13ª
entrega). **100.4 (03-08 tarde): las rutas de chapa y estructura YA emiten traza** — el mapa quedó
completo para las tres rutas con 45/45 planos de validación idénticos: chapa = ruta limpia (una
autoridad de arranque, un mutador declarado — el gemelo de la escalada), estructura = autoridad
repartida POR TERRENO (el Perfil recorta en Soportación · el Pruner tardío poda en el canario ·
la Sección latente), 0 decisores fuera del mapa. El caso C (decisión-contra-requisito) sigue
siendo EXCLUSIVO de la ruta de pieza: en estructura nadie declara Required todavía. Detalle:
AUDITORIA_AUTORIDAD §FASE 100.4.

## 25. ADENDA 27ª (2026-08-04) — Las ADOPCIONES en producción · la ruta de ESTRUCTURA al contrato (100.5.5)

### 25.1 Los flags adoptados (orden del usuario, 04-08) — el régimen vigente de la ruta de PIEZA

| Flag | Estado | Qué hace en producción |
|---|---|---|
| `EnableViewPlanArbitration` | ⚡ ON (03-08) | El árbitro Required>Preferred (dentro del engine cuando la vía de autoridad corre) |
| **`EnableCompositionAuthority`** | ⚡ **ON (27ª)** | El `ViewAuthorityEngine` es el punto ÚNICO de decisión de la composición de pieza: todas las señales entran, una decisión sale con traza; celdas en PARIDAD con el recorte salvo cambio de conjunto |
| **`EnableInformedViewSuppression`** | ⚡ **ON (27ª)** | Supresión informada post-cotas: UNA vista por plano, solo con veredicto del DimensionPlanner + TODAS sus cotas con destino; GATE de conservación (multiset antes=después) |
| **`EnableEmptyDetailRollback`** | ⚡ **ON (27ª)** | La guardia del detalle vacío: 0 cotas migradas ⇒ la vista de detalle se revierte (y sale de `DetailViews` — la Statistic `detalle_vistas` cuenta solo lo que PERMANECE) |

Confirmación de la adopción: corrida `20260804_124145` — IDENTICAS a la A/B positiva
(`_120709`), 5 supresiones con conservación OK, 2 rollbacks, gate R1 exit 0. La primera corrida
con authority y supresión JUNTOS.

### 25.2 La vía de autoridad de ESTRUCTURA/CONJUNTO (100.5.5 — `EnableStructureCompositionAuthority`, ✅ A/B de PARIDAD POSITIVA, OFF esperando orden)

> **Veredicto de la A/B (27ª, mismo día)**: Soportación B `20260804_130736` vs A `_124145` —
> **IDENTICAS 20/20** con `[ViewAuthority] estructura … celdas=recorte(paridad)` y atribución
> `Autoridad −Superior` en los planos de estructura · canario B `_131626` vs A′ `_132653` —
> **IDENTICAS 25/25** (líneas clave incluidas) con `Autoridad/Poda −Trasera` en E01-E03 y
> conjunto sin mutaciones. El engine decide TODO sin cambiar NADA, con atribución completa.

El mismo patrón que la 100.5.3 aplicó a pieza, sobre la rejilla estándar
(`BuildStandardGridViews` + `StructureDrawingBuilder`):

```
  PlannedDefault  = rejilla estándar completa (s0)          ← PlanStandardGridViews
  ProfileAllowed  = recorte del perfil±política (s1)        ← EffectiveViews (DEJA DE MUTAR: informa)
  PruneProposals  = veredicto de MuteViewPruner.Decide      ← la PodaTardia (DEJA DE BORRAR: propone)
  ExclusiveInfo   = aristas propias… SOLO en nivel conjunto ← el criterio POR NIVEL del usuario (96ª)
                          │
                ViewAuthorityEngine.Decide()  (dos llamadas: composición · poda post-cotas)
                          │
  celdas = recorte(paridad) si la decisión no cambia el conjunto  ·  [ViewAuthority] estructura: …
  [Composicion] atribuye:  Autoridad −X  ·  Autoridad/Poda −X  ·  ??? (¡POST-resolución!) si algo más toca
```

Las tres decisiones de diseño que preservan la PARIDAD (cada una con su evidencia):
1. **Sin Required en estructura** (medido 100.4: nadie lo declara) la decisión del engine
   coincide con el recorte del perfil ⇒ las celdas filtradas SE CONSERVAN (la lección de la v1
   de 100.5.3: re-planificar siempre cambió el layout de rebote y costó el gate).
2. **El criterio POR NIVEL de la poda viaja en las SEÑALES, no en el engine**: el veto de
   aristas exclusivas ES el criterio de conjunto; en montaje manda la COTA (decisión del
   usuario, 96ª) y el dato de aristas se declara en el motivo sin vetar — pasarlo vetaría las
   podas E01-E03 medidas +3/+2/+3 (la Trasera podada lleva 11/13/4 aristas propias). Caso 10 de
   la suite.
3. **La etapa Seccion queda FUERA del contrato a propósito** (declarada en la traza): su entrada
   al engine es trabajo futuro con su propia medida.

Contexto de poda expuesto para las señales: `DecideMuteViews` deja `LastMuteDecisionOrthos/
Cotas/Propias`; las podas aceptadas por el engine quedan en `LastAuthorityJudgedPrunes` para la
atribución. Suite: **83 bloques** (caso 10 nuevo en `ViewAuthorityEngineTests`).

### 25.3 Hueco de atribución DESCUBIERTO por la A/B (pre-existente, pendiente como observación)

Con `CompositionAuthority` + `InformedViewSuppression` juntos (desde `_124145`), la traza
`[Composicion]` de PIEZA atribuye la supresión informada como `??? −Frontal (¡POST-resolución!)`
en los 5 planos suprimidos — la rama de autoridad de la traza (s0 vs `sAutoridad` vs s3) no
conoce `PartSuppressedViews`. Con authority OFF decía `Supresion −Frontal (informada)`. Es SOLO
atribución (scores idénticos, la supresión es legítima y sancionada por el engine); la
corrección es enseñar `PartSuppressedViews` a esa rama.

### 25.4 Los hallazgos de la 27ª, SEPARADOS COMO PIDE EL USUARIO (contrato · regresión · mejora)

**1. CONTRATO ARQUITECTÓNICO — la mutación POST-resolución, ATRIBUIDA** (la pregunta «¿por qué
`ViewAuthority` no es el último escritor?», respondida en código): el escritor es el **ejecutor
de la supresión informada** (`DrawingLayoutHelpers.cs` ~697: `EnableInformedViewSuppression &&
PartSuppressedViews ⇒ re-plan`), que corre DESPUÉS de la resolución del engine (~553). Las
señales del engine incluyen las propuestas de mudas (`PartAuthorityProposals`) pero **NO**
`PartSuppressedViews` — la 100.5.4 se implementó a propósito independiente del authority (23ª:
«no mezclar la adopción con este experimento») y al adoptarse JUNTOS (27ª) quedó como segundo
escritor residual. La traza hace bien en marcar `??? −Trasera (¡POST-resolución!)`: lo ES.
**El arreglo de contrato (candidato, NO implementado — decisión gateada)**: la decisión de
supresión entra al engine como SEÑAL PROPIA — no como PruneProposal: su juez es la MATRIZ de
cobertura, no el recuento de aristas exclusivas (criterio de la 23ª); le aplican los vetos de
Required y suelo — con lo que `sAutoridad` sale sin la vista, el ejecutor solo MATERIALIZA el
plan, la atribución pasa a `Autoridad −X (supresión informada)` y `mutations_after_resolution`
vuelve a 0. Geometría idéntica por construcción ⇒ su verificación es una corrida esperando
IDENTICAS. Ni `MuteViewPruner` ni el criterio de estructura se tocan.

**2. REGRESIÓN MEDIDA — P014** (A′ `_132653` vs pre-adopción `_102155`): la supresión de su
`Trasera` (conservación 7=7 OK, Document **+2**) deja el score en **96/100 con 3 warnings**
(cruce-línea nuevo de la re-producción a 3 vistas) ⇒ **5º rojo del banco**. Es un rojo NUEVO y
SEPARADO del banco de la 99ª (que sigue congelado esperando al SheetPlan, decisión del
usuario): no mezclar los dos problemas.

**3. MEJORA COLATERAL — P100** (misma A/B): su supresión de `Trasera` (conservación 10=10)
mejora TODO lo medible — warnings 7→3 · leader 84,6→57,7 mm · cruces 1→0 · pro_avisos 8→3.

**Y el hallazgo de MEDIDA (independiente de los tres)** — la base R1 del canario estaba
desfasada sin que nadie corriera el gate: Document **71 vs base 75 (−4, exit 3)**, IDÉNTICO pre
y post adopción. Plano a plano: **P011 94→71 · P004 68→54** (P018 −3 · P008 −2; P014 +2). La
prueba decisiva: la REF `20260731_141954` re-medida con el binario de HOY da la base EXACTA
(84·75·88·88, exit 0) ⇒ código de medida estable, deriva REAL de los dibujos entre el 31-07 y
el 03/04-08 — coincide con el estado tabla-OFF, cuyo lado Behaviour nunca se midió. Mientras no
se decida (decisión propia, tampoco se mezcla), todo gate R1 de canario se cierra PLANO A PLANO.

### 25.5 🏛️ 100.5.5-R1 — EL CONTRATO CERRADO: ViewAuthority vuelve a ser el ÚLTIMO escritor

La orden del usuario tras la atribución de §25.4.1: *no cambiar el criterio de supresión — solo
mover su decisión al authority y eliminar el segundo escritor*. Implementado en tres puntos:

```
  ANTES (adopción 27ª):                          DESPUÉS (100.5.5-R1):
  ViewAuthorityEngine.Decide()  → resolución     ViewAuthorityEngine.Decide(
        ↓                                              …, SuppressionDecisions)  → resolución YA sin la vista
  ejecutor de PartSuppressedViews (~697)               ↓
        ↓  ← SEGUNDO ESCRITOR                    ejecutor SUBORDINADO (no corre con authority ON)
  applied  ⇒ `??? −X (¡POST-resolución!)`        applied  ⇒ `Autoridad/Supresion −X (informada)`
```

| Punto | Qué |
|---|---|
| `ViewAuthoritySignals.SuppressionDecisions` | La supresión informada como **señal propia**. NO es un `PruneProposal` a propósito: su juez es la **matriz de cobertura** (criterio de la 23ª) ⇒ el veto de `ExclusiveInfo` **no le aplica**. Sí le aplican Required (rechazo + conflicto declarado) y el suelo |
| `ViewAuthorityEngine` §5-bis | Juzga esas decisiones y las incorpora con `WithSuppressed("Supresion", …)` — la resolución sale sin la vista |
| Ejecutor (`DrawingLayoutHelpers` ~697) | **Subordinado** (`&& !EnableCompositionAuthority`): con la vía activa NO corre. Si el engine RECHAZA una supresión, rechazada queda — nadie escribe después del plan |

**Verificado (B Soportación `20260804_141725` · B canario `20260804_142652`)**: **0 líneas
`POST-resolución`** en ambas (antes 5 y 2) · atribución `Autoridad/Supresion −X` ×5 y ×2 ·
Soportación `Resumen_Corrida.csv` idéntico plano a plano · canario **IDENTICAS 25/25** ·
conservación 5/5 + 2/2 · Fijacion 80 = `vistas 3 · detalle_vistas 0` · **gate R1 exit 0 con los
números EXACTOS de la adopción** (Doc 70 −0 · Lay 84 +2 · Draft 88 +1 · Beh 80) · banco con los
mismos 5 rojos. Suite **83** (caso 11: la señal no la vetan las aristas · Required la rechaza con
conflicto · el suelo la rechaza declarándolo).

⚠️ **Hallazgo 4 (GATEADO, no corregido)**: `composition_authority_owners` parte la atribución por
el primer espacio ⇒ `Autoridad/Supresion` y `Autoridad` cuentan como DOS dueños y
`authority_conflict=YES` sale **falso** en los 5 planos suprimidos (el valor no cambió respecto a
antes de R1, pero ahora es un falso positivo — y es la métrica que certifica justo lo que R1
demuestra). Corrección de una línea: el dueño es el token anterior a `/` (vale igual para
`Autoridad/Poda`). Cambia `.quality.txt` ⇒ exige su corrida (scores idénticos +
`authority_conflict=no` en esos 5).

## 26. ADENDA 28ª (2026-08-05) — dos rutas bajo contrato · la deriva del canario · el detector y las tablas

### 26.1 `EnableStructureCompositionAuthority` ⚡ EN PRODUCCIÓN
Adoptado por orden del usuario tras la A/B de paridad (27ª) y la 100.5.5-R1. Confirmación
`20260805_091923`: Resumen IDÉNTICO 20/20 · 10 `[ViewAuthority] estructura` con
`celdas=recorte(paridad)` · `Autoridad −Superior` · **0 POST-resolución** · **gate R1 exit 0**
(Doc 70 −0 · Lay 84 +2 · Draft 88 +1). **El `ViewAuthorityEngine` decide DOS de las tres rutas**:

| Ruta | Estado del contrato |
|---|---|
| **Pieza** | ✅ bajo contrato y con el engine como ÚLTIMO escritor (100.5.3 + 100.5.4 + R1) |
| **Estructura / conjunto** | ✅ bajo contrato (100.5.5): el Perfil INFORMA · la PodaTardia PROPONE y el engine juzga |
| **Chapa** | 🔴 **la única fuera** — 100.5.6: la clasificación como señal, el gemelo de la escalada como propuesta |

### 26.2 La cadena que explica la deriva del canario (medida, 28ª)

```
  tabla de pieza OFF (orden 99ª)   →   la hoja de la chapa plegada deja de estar SATURADA
        │                                        │
        │                          →   el peldaño «desarrollo GEMELO» NO dispara  (3 planos → 1)
        │                                        │
        └─ TableCount 1→0          →   P004 y P011: ViewCount 3→2 · OrthoCount 2→1
                                                 │
                        cinco aspectos del DocumentComparator se mueven a la vez:
                        vistas · vista_principal 46→97 · ocupación 14→31 ·
                        balance 46/0→97/97 · escala (ScaleModal 0,46→0,20: la MODA
                        cambia al caer la 2ª vista, sin que nada se redibuje)
                                                 │
                                  Document P011 94→71 · P004 68→54  ⇒  eje global 75→71
```

**Lo que este mecanismo enseña, y va más allá del canario**: el **`ScaleModal`** del fingerprint es
una MODA — al perder una vista puede saltar sin que la geometría cambie. Y el peldaño del gemelo
acopla **la tabla** (decisión de hoja) con **la composición** (número de vistas): un caso de libro
de lo que el SheetPlan (100.6) debe separar. ⚠️ Además, la coincidencia de recuento con el humano
que exhibía la REF (`VC3/Ortho2` en ambos) se lograba con **dos vistas `Front` idénticas** — el
gemelo duplicado: recuento igual, contenido no. Pendiente de cerrar re-extrayendo el humano con
orientaciones (PENDIENTES §GATEADOS).

### 26.3 `Flags-Obsoletos.ps1` aprende a leer las tablas
Tercera pasada ampliada: además de `Knob = N`, ahora lee la fila `| \`Knob\` | VALOR | …`. La
exclusión que motivó su ausencia se conserva —una celda de DOS valores («0 / 60») es la columna
vigente/default y NO se marca— y el resto de guardias (valor real en la línea, narrativa) se
aplican igual. Probado por su lado malo: fila falsa sin narrativa **cazada**, celda de dos valores
**no marcada**, árbol real **OK**. Nació de los dos knobs que la auditoría de la 27ª tuvo que cazar
a mano en la tabla §7.2 de este mismo documento.

## 27. ADENDA 28ª-bis (2026-08-05) — CHAPA al contrato (100.5.6) y el arranque del SheetPlan (100.6.1)

### 27.1 `EnableSheetMetalCompositionAuthority` (100.5.6) — la tercera y última ruta

Dos señales nuevas en `ViewAuthoritySignals`, ambas nacidas de esta ruta:

| Señal | Qué modela | Productor real |
|---|---|---|
| `AdditionProposals` | Propuestas de **AÑADIR** vista con motivo | El **desarrollo GEMELO** de la escalada (30ª) — el único mutador de chapa según el mapa 100.4 (`Escalada +Desarrollo B`) |
| `MaxOrthos` | **Techo** de ortogonales que declara la clasificación | Flat ⇒ **1** (la orden del usuario del 2026-07-10: la chapa plana conserva UNA vista y descarga en DETALLES) · Bent ⇒ **2** (admite el gemelo) |

**Lo que cambia de verdad**: la regla «la plana no crece» era un `if (Kind == Flat)` en el
ejecutor — una decisión de composición tomada fuera de la autoridad y sin explicar. Ahora es un
DATO que el engine aplica y **declara**. Confirmado en corrida:

```
[ViewAuthority] chapa(Flat): planned=Desarrollo · resolved=Desarrollo · … · techo=1
[ViewAuthority]   Adicion de 'Desarrollo B' RECHAZADA: rompería el techo de 1 ortogonal(es)
                  que declara la clasificación (chapa Flat saturada: repartir cotas y radios)
```

PARIDAD por construcción (plana rechaza / plegada acepta = lo mismo que hacía el `if`), y la
traza pasa de `Escalada +Desarrollo B` a **`Autoridad/Adicion +Desarrollo B`**; cualquier otra
diferencia se marca `(¡POST-resolución!)`, igual que en pieza y estructura.

#### 27.1-bis ⚔️ El gemelo, muerto como FIGURA y vivo como SEÑAL (orden del usuario, 05-08)

Tras leer el mecanismo, el usuario dictó: *«el gemelo no debería existir como figura en un
sistema gobernado; como señal, sí»*. **El techo de la plegada baja de 2 a 1**, con lo que el
engine rechaza la adición SIEMPRE y el ejecutor cae en la rama ya adoptada para la chapa plana
(**detalles ampliados**); si aun así no cabe, la escalada crece de hoja como siempre.

**Se mata por DATO, no borrando código** — la señal sigue declarada, trazada y arbitrada, y el
gemelo vuelve subiendo el techo si una medida lo pide. Cumple la regla de la 13ª: no se elimina
autoridad, **se subordina a un dato**.

Evidencia que lo respalda (28ª, P008 — el único caso vivo del canario): `Desarrollo:3c/**0p**` ·
`Desarrollo B:1c/**0p**` (**cero aristas propias en ambas**) · reparto **3 cotas contra 1** por
**un solo conflicto** · cuenta como 2ª ortogonal y distorsionaba el juez · **3 planos con gemelo
con tabla → 1 sin ella** (una decisión de HOJA cambiaba el nº de vistas).

⚠️ **Va SIN A/B por orden expresa del usuario.** Cambia la salida en plegadas saturadas y hoy no
afecta solo porque el flag 100.5.6 está OFF; **al adoptar ese flag se adoptan las dos cosas a la
vez** (el contrato, con paridad medida, y el techo 1, sin medir). Su A/B pendiente —con gates,
riesgo (crecer de hoja engorda el texto) y la advertencia de sujeto pobre (n=1)— en PENDIENTES.

### 27.2 `[HojaPlan]` (100.6.1) — el SheetPlan empieza por OBSERVAR, porque su gate lo obliga

El gate de 6 preguntas responde **SÍ** a *«¿existe otro decisor?»* para el tamaño de hoja
(`ChooseSheetSizeAndScale` **y** el bucle de escalada, con peldaños que se arman entre sí) ⇒ la
regla de la casa prohíbe implementar el decisor y manda **consolidar en observación**. Eso es
100.6.1: la misma medicina que 100.1/100.4 aplicaron a la composición.

```
[HojaPlan] elegida=kA3 → peldaño:layout-alternativo (conflictos=1) → crece→kA2 (conflictos=3 · borde=5)
           → peldaño:vistas (repite en la misma hoja) → aplicada=kA2 · crecimientos=1 · decisor=escalada
```

Con `hoja_plan` y `hoja_crecimientos` en las Statistics. **Observación pura** — ninguna decisión
cambia; validado con corrida **IDENTICAS 25/25** (`20260805_095013`). Responde por plano la
pregunta que el SheetPlan necesita antes de existir: *¿el tamaño lo ELIGIÓ alguien, o EMERGIÓ de
la escalada?*

**El mapa, en DOS proyectos** (canario `_095013` 25 planos · Soportación `_101159` 21 planos,
las dos con Resumen idéntico plano a plano ⇒ instrumentación inerte):

| | `eleccion-inicial` | `escalada` |
|---|---|---|
| Canario | 21 (84 %) | 4 (16 %) — 3 con un crecimiento, **1 con tres** (A3→A2→A1→A0 desde 17 conflictos) |
| Soportación | 15 (71 %) | 6 (29 %) — **todos con uno**, y todos con `conflictos = 0 ó 1` |
| **Los dos** | **36 (78 %)** | **10 (22 %)** |

⚠️ **Matiza con dato** la afirmación de la 97ª («el tamaño de hoja EMERGE de si las cotas caben»):
describe un mecanismo real de **una quinta parte** de los planos; en el resto el tamaño lo fija la
elección inicial y nadie lo toca.

**Los dos hallazgos que ordenan el diseño del SheetPlan**:
1. **Umbral de crecimiento hipersensible**: un plano crece A3→A2 con **CERO conflictos** y una
   sola cota «en el borde» (`crece→kA2 (conflictos=0 · borde=1)`). Se paga una hoja entera —y
   engordar todo el texto— por una cota al límite.
2. **⭐ El orden de capas está invertido**: en 4 de los 6 de Soportación la secuencia es
   `crece→kA2 … → peldaño:vistas` — **la hoja crece ANTES de que la supresión informada quite una
   vista**. Pregunta abierta y medible: *¿habría cabido en A3 con la vista ya suprimida?* Si sí,
   el SheetPlan debe decidir el tamaño **después** de cerrar la composición.

## 28. ADENDA 28ª-ter (2026-08-05) — S1 en el bucle de escalada · la sonda de PLEGADO · el criterio de hoja

### 28.1 ⚡ `EnableComposeBeforeGrow` (S1) — el ORDEN del bucle de escalada, corregido

**El defecto era estructural, no un orden casual.** El peldaño de vistas `tryGrowViews` —que
desde 100.5.4 lleva dentro la **supresión informada**— vive **DENTRO del bloque
`if (fits || !canGrow)`**, así que **solo corría cuando el plano YA CABÍA**. La composición nunca
tenía ocasión de evitar el crecimiento de hoja.

```
  ANTES                                    CON S1 (EnableComposeBeforeGrow)
  ─────                                    ────────────────────────────────
  ¿cabe?                                   ¿cabe?
   ├─ NO → peldaños de LAYOUT               ├─ NO → peldaños de LAYOUT
   │        → CRECE de hoja ──┐             │        → ⭐ CERRAR COMPOSICIÓN (1 vez)
   │                          │             │             ├─ ¿ahora cabe? → sí ⇒ no crece
   └─ SÍ → …  tryGrowViews ◄──┘             │             └─ no ⇒ CRECE
            (aquí, tarde)                   └─ SÍ → … tryGrowViews
```

**Implementación** (`DrawingLayoutHelpers`, entre el peldaño de reducción de escala y el bloque
`fits`): con `!fits && canGrow`, una **sola concesión por plano** (`composeBeforeGrowDone`, el
mismo patrón que `alternativeLayoutTried`/`qaRetryAttempted` — es lo que garantiza que el bucle
termina), se construye el QA de esa vuelta, se llama a `tryGrowViews` y, si actúa, se repite en el
MISMO tamaño. **No cambia ningún criterio**: ni el de supresión, ni el umbral de «no cabe», ni la
elección inicial de hoja. Solo el ORDEN. Coste: una pasada extra de QA (lectura) en los planos que
no caben —el 22 % medido— y solo una vez.

**A/B (Soportación, B `20260805_104032` vs A `_101159`) ⇒ ADOPTADO**: score **idéntico 20/20** ·
gate R1 **exit 0** (Doc 70 −0 · Lay 84 +2) · **un crecimiento de hoja ahorrado** (`Placa Riostra`:
A2 con texto 5,0 mm → **A3 con 3,5 mm**). ⚠️ **Validación incompleta declarada**: el Document
**plano a plano** de ese plano no se comparó (el brazo A no tiene `.decisions.json`) — pendiente
**S0** en PENDIENTES §1.7. *(✅ S0 se cerró en la 29ª y destapó que ese crecimiento evitado
compraba 2,5× de escala — el remedio es la válvula S1.1, §29.1.)*

### 28.2 🧭 La sonda de PLEGADO (B1/B1.2) — instrumentación, y dónde vive la señal

`SheetMetalDrawingBuilder.ProbeBendSignals` (observación pura, sin consumidor): emite
`[Plegado] pliegues=N · angulos=… · radios=…` + Estadística `plegado_señales`, y `[Plegado-B1.2]`
con el sondeo del flat pattern. Cada propiedad se lee **blindada por separado** y lo que no
responde **se declara** (`sin_angulo`/`porque_angulo=«…»`), nunca se inventa (D7).

**Lo que midió** (7 chapas `Bent` del canario): `smd.Bends` da el **conteo** y NO la geometría;
**`smd.FlatPattern.FlatBendResults` SÍ** — `Angle` · `Edge` · `KFactor`. ⚠️ **Los recuentos no
coinciden** (`Bends` 1-2 vs `FlatBendResults` 2-4). Semántica COM completa en **INVENTOR_BUGS
§Chapa**; el consumidor será B3 (`Required` por eje de plegado).

### 28.3 ⭐ EL CRITERIO DE HOJA, corregido por la medida: *crecer puede GANAR Document*

La 3ª A/B de `EnablePrunePreLayout` (cerrada en negativo) dejó el hallazgo que más cambia el
entendimiento de la escalada:

**E03 no pierde por podar** —la Trasera se poda en los dos brazos, `ViewCount 4 · OrthoCount 3`
idénticos— **pierde por NO CRECER**: con poda tardía el plano no cabe en A3, **crece a A2 y
re-escala de 1:20 a 1:10**; con poda previa cabe en A3 y se queda pequeño. Ocupación **8,7 % →
4,5 %** contra el **28 % del humano** ⇒ Document **90→85**.

⇒ **El crecimiento de hoja no es solo un coste: es el mecanismo por el que el dibujo GANA
ESCALA.** La pregunta de diseño para el SheetPlan (100.6) no es «¿cabe?» sino **«¿se crece por
RUIDO o por INFORMACIÓN?»**:
· **S1** evita los crecimientos por RUIDO (composición aún sin cerrar).
· **B3** provocará crecimientos por INFORMACIÓN (vistas plegadas: más ocupación y más escala) y
  el sistema debe **permitirlos**.
· ⚠️ `PrunePreLayout` en pieza/chapa sin proteger `Required` rompería ambos a la vez.

⚠️ **Y el aviso de método que la acompaña**: los cuatro ejes globales de esa A/B salían
**idénticos** (82·69·88·89) — el −5 de un plano entre diez redondea a cero. *Un promedio no
protege del daño concentrado*: toda A/B que toque el tamaño de hoja se cierra con el **Document
plano a plano**, no con el eje agregado.

---

## §29 — ADENDA 29ª (05-08-2026): S1.1, los ejes de plegado y el dueño de la atribución

### 29.1 ⚡ `EnableScaleAwareGrow` (S1.1) — la válvula RUIDO/INFORMACIÓN del bucle de escalada

**De dónde sale**: S0 (el cierre plano a plano de S1) midió que el único plano que S1 tocó
(`Placa Riostra`) quedó a **1:5 donde la hoja mayor lo dibujaba a 1:2** — el patrón E03 de §28.3,
esta vez en pieza. El crecimiento evitado compraba **2,5× de escala**. Y el matiz de diseño: su
disparador era indistinguible del caso «hipersensible» de S2 (0 conflictos · 1 cota al borde) ⇒
**ruido e información no se separan por el disparador — se separan por el RESULTADO**.

**El criterio** (`Core/Layout/SheetEscalationPlanner.GrowthBuysScale`, testeado): la válvula
dispara si el peldaño normalizado ALCANZABLE en la hoja mayor da a la **PEOR vista ortogonal**
al menos la ganancia lineal de **UN PASO DE HOJA** (`predicha ≥ peor × razón-de-lado`; la razón
A(n)→A(n−1) ≈ √2 es de ISO 216, no un knob). Un crecimiento que rinde menos que su propio paso
es ruido. **La moda NO interviene**: escondía la vista dañada tras las sanas (el error del eje
agregado, a escala de plano — medido en la 4ª corrida de la A/B, empate `[0,315·0,5]`).

**El MOMENTO es parte del criterio, y está medido** (2 corridas fallidas antes de acertar):
pre-composición las escalas están en tránsito — y caían justo en el **punto medio geométrico
entre peldaños** (0,315·0,332 ≈ √(0,2·0,5)) — así que la válvula se evalúa **en la rama `fits`
del bucle, SOLO tras el repeat de S1** (`composeBeforeGrowDone` y escalas ASENTADAS), con una
concesión única (`s1ScaleRescueDone`, mismo patrón de terminación). Recolector COM:
`GrowthWouldRescaleDrawing` (escalas efectivas `view.Scale` post-reducción + bruta del border
real + razón de áreas nominales) con traza **`[S1.1]`** de entradas y veredicto SIEMPRE que se
evalúa — *un «no dispara» sin traza es indistinguible de un «no se evaluó»*.

**A/B (5 corridas, B″ `20260805_133028` vs producción `_104032`) ⇒ ADOPTADO (orden del usuario)**:
dispara **1 de 7** evaluaciones (solo Placa Riostra, que vuelve a A2 con el fingerprint del brazo
A EXACTO) · rechaza el cruce marginal 1:25→1:20 · score 20/20 · Behaviour **+0 plano a plano** ·
gate R1 **exit 0 exacto** · confirmación `_134302` idéntica. **Canario `_135309`**: 24/25
idénticos + Behaviour +0 en los 10 emparejados; el único movimiento (P021 94→92) es la válvula
comprando ×2,5 de escala en mitad de una escalada (A2@1:5→A0@1:2) — **no es regresión de banco**
(mismos 6 rojos declarados) y no tiene par humano (la cobertura del comparador, otra vez).

### 29.2 🧭 B3-OBSERVACIÓN — el eje de cada pliegue, leído y agrupado (`[Plegado-B3]`)

Extensión de `ProbeBendSignals` (§28.2), misma disciplina (reflexión blindada, ausencias
declaradas, sin consumidor): por cada `FlatBendResult` lee **`Angle`** y la **dirección de
`Edge`** (vía `Geometry.Direction`, respaldo por vértices), agrupa por **eje canónico** (v ≡ −v,
casi-cero clavado a 0) y emite `[Plegado-B3]` + Estadística **`plegado_ejes`**.

**Lo que midió (7 Bent del canario)**: ⭐ el recuento doble de la 28ª queda **RESUELTO** —
`pares=si`: **2 resultados por pliegue (las dos caras)** ⇒ pliegues reales = resultados/2 ·
ángulos **360°** (chapas roladas — los cilindros) / **70°** / **22°** · ejes todos `(0,1,0)` en
el espacio del **DESARROLLO**. ⚠️ Implicación para el resolutor B3: ese espacio agrupa pliegues
paralelos dentro del plano, pero el mapeo eje→vista (alas→Lateral · arco→Trasera) exigirá
espacio de MODELO o razonar por **ángulos+conteo** (360°=rolada · 70°/22°=alas).

### 29.3 🩹 El dueño de la atribución (hallazgo 4, cerrado con su corrida)

El contador de dueños de `[Composicion]` partía la atribución por el primer espacio, así que
`Autoridad/Supresion` y `Autoridad` contaban como DOS dueños ⇒ `authority_conflict=YES` **falso**
en los planos suprimidos. Corregido en los TRES sitios (pieza · estructura · chapa/rejilla):
**dueño = token antes de `/`**. Corrida de validación `20260805_140841` vs `_134302`: scores
IDÉNTICOS 20/20 y `authority_conflict` pasa de `5 YES + 36 no` a **41/41 `no`** — la métrica
vuelve a certificar lo que R1 demuestra.

*(De la misma tanda: los 2 CS8605 de la sonda B1.2 corregidos — el «build 0/0» de la 28ª nunca
había pasado el `-warnaserror` de la CI porque el hook la saltó por corrida activa. La CI queda
en su máximo honesto: verde salvo el banco declarado.)*

---

## 30. ADENDA (30ª entrega, 2026-08-06) — B3/B3.1: `Required` por eje de plegado · S2/S3: la escalada de hoja, observada y frenada

### 30.1 El mecanismo (la vía de los taladros, aplicada al plegado)

`Core/Layout/BendViewSelector.cs` (§3.3) decide QUÉ vista muestra el perfil de los plegados y
`PartDrawingBuilder` la emite como **`Required "Plegada"`** al `ViewAuthorityEngine` en
resolución de PLAN de la chapa Bent (capacidad declarada `Desarrollo+Plegada`,
`MinOrthosFloor=1`) — el engine jamás veta un Required (casos 13/13-bis de la suite: ni el
techo ni una supresión lo tocan; el conflicto se declara). El ejecutor
(`SheetMetalDrawingBuilder.BuildViews`, parámetro `foldedView`) la materializa ACOTABLE con el
reparto de `PlanComplex` (la base de escala del layout `SheetMetal` ya usaba ese peor caso —
anti-divergencia sin cambios). La traza `[Composicion]` usa el plan RESUELTO como `planned` ⇒
`mutations=0` medido en los 5 planos del brazo B. En saturación, las señales incluyen la
Plegada compuesta y el techo rechaza el gemelo (**B4 validado de rebote**, nota `plan ‖
saturación`).

**La señal**: el eje del pliegue en espacio de MODELO NO se lee con COM nueva — son las caras
cilíndricas del `Body3D` del cuerpo plegado que `InventorFeatureReader` produce desde la 83ª
(cada pliegue = cara interior + exterior; la rolada es su cilindro). Medido en corrida: el eje
de DESARROLLO (`FlatBendResults`) y el de MODELO difieren (P008: Y en desarrollo, X en modelo)
— la observación de la 29ª tenía razón en que aquel espacio no mapeaba a vistas.

### 30.2 Los números de la A/B (B `20260806_091648` vs A `20260806_090107`)

Aislamiento 20/25 idénticos (cambian EXACTOS los 5 con decisión) · **Document plano a plano:
P002 56→61 · P008 62→78 (+16) · P018 55→61 — los 7 emparejados no tocados +0** · precio: score
P002 100→94 (3 cruces; cobertura de información 1/6→6/6, el Ø1000 de la rolada por fin
acotado) · P008 96→92 con Layout 96→82 (escalada A3→A0 por 1-2 conflictos = S2 con sujeto
vivo; S1.1 no interviene y no debía) · banco = 6 rojos declarados + P002 nuevo.
**⚡ `EnableBendRequiredViews` ADOPTADO el mismo 06-08 (orden del usuario)** — el precio
asumido en la orden es P002 = 7º rojo DECLARADO del banco.

### 30.3 Los dos modos del LECTOR (B3.1) — ⚡ RESUELTOS Y ADOPTADOS la misma tarde

2 de 7 Bent salían **sin señal**, y los dos huecos eran del lector, no del resolutor: **P004** —
`TryReadPartBody` devolvía null (superficies no plano/cilindro, que el lector omitía — §166) ·
**P011** — las 6 cilíndricas caían como punzonado porque
`InventorFeatureReader.Materialize` calcula `extensión = área/(2π·r)`, que **asume vuelta
completa** e infravalora una cara PARCIAL de ángulo θ por θ/2π (22° ⇒ ×16).

**Corregidos bajo `EnableBendFaceReading`**: (a) las caras **CÓNICAS** entran como
`FaceKind.Conical` —solo las consume el `BendViewSelector`, así que la rolada cónica por fin
tiene eje— y (b) la extensión axial se **MIDE por vértices** en vez de derivarse del área.
⚠️ El motivo de que fuera flag propio y no un fix suelto: tocar la extensión mueve
`IsThrough`/taladros en producción.

**A/B quirúrgica con `--resume`** (13 planos regenerados, no 52): los **4 sin-señal GANAN
decisión** (Cono 1 ⇒ Top con `sin_cubrir` 4→2 · Escudo ⇒ Front · P004 ⇒ Front · P011 ⇒ Right)
⇒ **cobertura 15/15 Bent (100 %)** en los tres proyectos medidos · canario 23/25 idénticos con
los 5 ya decididos INTACTOS · banco = los MISMOS 7 rojos, 0 nuevos. **⚡ ADOPTADO (orden del
usuario, 06-08)**; confirmación `20260806_120426`: **25/25 quality idénticos**.
⚠️ Efecto declarado y aceptado en la orden: la **Virola** re-funda su decisión sobre las 16
caras reales de la rolada (Top→Right, score 92→96) con su cobertura de Ø grandes a la baja —
si ese plano pide DOS vistas de perfil, es trabajo de S2/S3, no del lector.

⇒ Con B3 (mañana) + B3.1 (tarde) la cadena de plegado queda cerrada de punta a punta:
*señal en MODELO → resolutor → `Required` → engine → vista acotable*.

### 30.4 🔍 S2 — la PRESIÓN que fuerza la hoja, observada (y la hipótesis refutada)

**El mecanismo de observación** (PURO: nadie lo consume, el criterio de «no cabe» sigue
INTACTO): `DimensionLayoutOptimizer.PressureDetail` (Core, determinista) descompone la presión
**cota a cota** — tipo `duro`/`solape`/`borde`, coste unario y conflictos propios — y la traza
**`[S2]`** la declara *en el instante de crecer*, identificando cada cota por su VALOR.

**Lo que había que comprobar antes de tocar nada** (doctrina «observar antes de restringir»):
`Result.NeedsMoreSpace = UnresolvedConflicts > 0 || ExhaustedCandidates > 0` ⇒ **UNA sola cota
compra una hoja entera**; y `ExhaustedCandidates` **no mide «no cabe»** — cuenta las cotas cuyo
índice elegido es el ÚLTIMO de su lista de candidatos (`current[i] == candidates[i].Length-1`),
que puede ser una posición perfectamente cómoda.

**El veredicto, con 18 crecimientos en dos proyectos** (`20260806_121807` Soportación ·
`_122838` canario): **DURO 11 · SOLAPE 6 · BORDE PURO 1**. El defecto es real pero **mueve 1 de
18 (5,6 %)** ⇒ *la hipótesis con la que se abrió S2 queda refutada por su propia observación*.
⭐ El marcador que lo prueba: los costes de «borde» salen **[140, 140, 140, 140, 846, 1060]** —
el 140 EXACTO repetido en cuatro planos distintos es la firma de «última posición de la lista»,
no de apretura, mientras las dos apretadas de verdad marcan 846 y 1060.

### 30.5 🛑 S3 — el criterio de PARADA de la escalada (implementado, GATEADO)

El hallazgo que nadie buscaba y que sí tiene retorno, salido de la misma traza `[S2]`: **la
escalada NO CONVERGE** — en los casos caros, crecer **no reduce** la presión que motivó el
crecimiento. Son pipelines completos gastados contra un problema que la hoja no puede arreglar:
*una cota cuya geometría dibujada no cabe no entra por agrandar la hoja*.

**El criterio, sin knobs** (`Core/Layout/SheetEscalationPlanner.GrowthRelievedPressure`, con sus
tests): se recuerda la **cota CULPABLE** con la que se creció (identidad = su VALOR, que
sobrevive al borrado/recreación de cotas entre vueltas) y en la vuelta siguiente se compara su
coste. Baja o desaparece ⇒ alivió, la escalada sigue. Sube o se queda igual ⇒ **STOP**: se
acepta la hoja actual. Es «juzgar por el RESULTADO» —la regla de S0— aplicado a la escalada.

⚠️ **No toca la vía de S1.1**: aquella rama permite crecer cuando el crecimiento compra ESCALA
(información) y se evalúa antes y aparte. S3 solo frena la escalada que ya demostró no aliviar.

**La unidad de juicio es LA COTA, no el agregado — y está MEDIDO por qué.** El primer diseño
juzgaba por el pico global + el recuento, y su dry-run (`20260806_124659`) lo tumbó: en P008 el
recuento bajaba (2→1, se resolvió un solape) mientras la cota culpable EMPEORABA
(15764→23146), así que el veredicto era «alivió» y **solo paraba en A0, con ahorro CERO**.

**Dry-run del criterio por cota** (`20260806_125915`, flag OFF ⇒ **Resumen IDÉNTICO** al del
brazo A `_124659`: la observación no cambia una sola cifra):

| Plano | Salto | Culpable | Coste | Veredicto |
|---|---|---|---|---|
| Estructura | A3→A2 | `'72mm'` | 4261→113 | ALIVIÓ |
| Estructura | A2→A1 | `'103,5mm'` | 171→**(resuelta)** | ALIVIÓ |
| Estructura | A1→A0 | `'307mm'` | 4077→**(resuelta)** | ALIVIÓ |
| **P008** | A3→A2 | `'266,9mm'` | 15764→**23146** | 🛑 **NO alivió** |
| P008 | A2→A1 | ídem | 23146→19923 | ALIVIÓ |
| P008 | A1→A0 | ídem | 19923→**35723** | NO alivió |
| **`'1800mm'`** | A3→A2 | `'1800mm'` | 12188→11603 | ALIVIÓ |
| `'1800mm'` | A2→A1 | ídem | 11603→**16773** | 🛑 **NO alivió** |
| `'1800mm'` | A1→A0 | ídem | 16773→**25490** | NO alivió |

⇒ **3 crecimientos ahorrados de 9** (P008 pararía en A2, no en A0 · el de las `'1800mm'` en A1)
y **los 3 sanos de la estructura intactos**. ⭐ Y el dato que valida seguir a la cota por encima
del agregado: en el 2º salto de la estructura el **pico global SUBE** (171→4077) porque aparece
OTRA cota, mientras la culpable **desaparece** — el agregado solo lo dejó pasar porque el
recuento bajaba; por cota, se acierta por la razón correcta.

**Estado**: ⛔ **`EnableGrowthStopsWhenNoRelief = false` — A/B CORRIDA Y NEGATIVA.** La traza
`[S3]` se emite SIEMPRE que se evalúa (lección de la 29ª) y **se conserva como observación**;
el criterio **no se adopta**.

**La A/B** (B `20260806_133359` vs A `_125915`): el mecanismo hizo exactamente lo diseñado —
P008 para en A2, P011 en A1, **14→11 crecimientos**, **23/25 planos idénticos** (cambian los 2
que tocó) y el **score SUBE** (P008 92→96). Y aun así:

| Eje | A | B |
|---|---|---|
| **Document P008** | 78 | **69** |
| **Document P011** | 80 | **78** |
| Document · los otros 8 emparejados | — | **+0 EXACTOS** |
| Document media | 73 | **72** |

⇒ **score arriba, Behaviour abajo**: la firma del daño que ya tumbó la 100.5.3-v1 (28ª). La
causa estaba escrita ANTES de medir: la revisión de los 5 planos midió que **P008 aterriza en
los números del humano precisamente en A0** (ocupación 18,2 % vs 16,6 · escala modal 0,5 = 0,5)
⇒ *el destino era correcto y lo que sobraba era el CAMINO*, y **parar en seco cambia el
destino**.

⭐⭐ **La dirección que deja el negativo (S3-v2): SALTAR, no PARAR.** Si la escalada no va a
converger, ir **directo a la hoja final en una sola vuelta** — mismo destino (Document intacto),
dos pipelines menos. La maquinaria ya existe en este mismo bucle: `SALTO DE ESCALADA: la
densidad predicha condena N tamaño(s) intermedio(s) — directo a X`; v2 sería alimentar ese salto
con la señal de no-convergencia en lugar de frenar la escalada.

### 30.7 🔤 `ViewOrientationVocabulary` — dos medidas que hablaban idiomas distintos

**Componente nuevo** (`Core/Drafting/ViewOrientationVocabulary`, con tests; **observación pura,
sin consumidor**). Nace de un defecto de MEDIDA cazado al re-extraer el corpus humano:

| | canónicas | por eje |
|---|---|---|
| **Motor** (45 ortogonales, corrida `_125915`) | **100 %** | 0 % |
| **Humano** (**630** ortogonales, **215 planos** = el corpus entero) | **35 %** | **65 %** |

*(El reparto 35/65 se mantuvo EXACTO entre la muestra parcial de 68 planos y el corpus completo:
no es ruido de muestreo. Por eje: `Z-` 146 · `X-` 102 · `Y+` 55 · `Z+` 52 · `Y-` 27 · `X+` 25.)*

**No son dos estilos de dibujo: son dos vocabularios.** `SnapshotReader.OrientationOf` solo
obtiene `Front`/`Top`/… cuando Inventor declara orientación **EXPLÍCITA**; para una vista
**PROYECTADA** —la forma normal en que un delineante hace su 2ª y 3ª ortogonal— devuelve
`kArbitraryViewOrientation` y el lector cae al **eje dominante de la mirada** (`X-`, `Z+`…). El
motor crea cada ortogonal como vista **base** con orientación explícita, así que jamás pasa por
ese respaldo.

**Qué hace**: `AxisOf` · `SameAxis` · `DistinctAxes` bajan ambos vocabularios al **EJE de
modelo**, con la convención que ya comparten `HoleViewSelector` y `BendViewSelector`
(**Z⇒Top · Y⇒Front · X⇒Right**). ⚠️ **No recupera el SIGNO** (D7): que una proyectada mire `X+`
o `X-` depende del lado al que se arrastró. La unidad comparable es *cuántos ejes distintos
cubre el plano*, y lo no clasificable **se declara** (`unclassified`), no desaparece.

⚠️ **Deliberadamente NO se cablea al comparador de Behaviour**: ese es un JUEZ, y cambiarlo
movería cifras ya medidas ⇒ exige su propio gate.

**Lo que ya corrigió** (§30.8 del HISTORIAL): el déficit de ortogonales de la **Bent** se encoge
un 37 % al medirse en ejes (+1,60 → **+1,00**) porque parte del hueco eran vistas humanas
**repetidas sobre el mismo eje**; el de la **Flat se mantiene intacto** (+1,25, **4 de 4**).

### 30.8 🙋 `FlatPlateViewCandidates` — y LA DECISIÓN QUE QUEDA PENDIENTE (31ª)

**Componente nuevo** (`Core/Layout/FlatPlateViewCandidates`, con tests sobre envolventes REALES;
**observación pura, sin consumidor**). Reconoce la **PLACA** por la proporción «espesor de placa»
**≥ 4** —el criterio que la 21ª estableció por dato, vivo en la matriz de cobertura y **sin
productor** hasta hoy— y **declara los dos cantos candidatos** (`ShortEdgeAxis`/`LongEdgeAxis`)
con su extensión.

**Lo que está DECIDIDO por medida** (no se reabre): a la chapa `Flat` **le falta una vista**.
`techo = 1` (`PartDrawingBuilder:489`) gobierna solo `AdditionProposals`; la `Bent` llega a 2
porque su Plegada entra como `Required` —que el engine nunca veta— y **la plana no tiene ningún
productor de `Required`** ⇒ una ortogonal **por construcción**. El corpus la contradice en **4 de
4 pares**, y **19 placas humanas** llevan cara + al menos otra vista.

🙋 **LO QUE QUEDA PENDIENTE, Y ES DECISIÓN DE OFICIO, NO DE DATO: CUÁL de los dos cantos.**
Contrastadas las tres hipótesis razonables contra **19 placas / 24 vistas añadidas**:

| hipótesis | aciertos |
|---|---|
| eje en-plano **CORTO** (enseña el canto largo) | 14/24 = **58 %** |
| eje en-plano **LARGO** | 10/24 = **42 %** |
| **siempre Y** (sería convención de modelado, no oficio) | 13/24 = **54 %** |

**58/42 es una moneda al aire** ⇒ ninguna regla geométrica la sostiene, y el 54 % descarta también
la convención. El par que lo prueba solo: **Boca 02** (194×**992**×5) y **Boca 03**
(681×**194**×5) — en las dos el humano añade `Y`, pero en una es el eje LARGO y en la otra el
CORTO.

⛔ **Por eso NO se ha escrito el selector**: elegir aquí sería inventar (D7). La clase declara y
no decide, a propósito.

🙋 **EL DIAGNÓSTICO DEL USUARIO (31ª), que convierte el 58/42 en información**: *«el delineante
no elige el canto por proporciones, lo elige por CONTENIDO — el canto que contiene información
funcional o de fabricación»*. ⇒ **no es ruido, es falta de señal**: las hipótesis se estaban
midiendo sobre la envolvente, que no sabe dónde hay taladros, cortes, nervios ni soldaduras.

**El experimento que lo puso a prueba** — `Core/Layout/FlatPlateEdgeContent` (puro, con tests) +
traza **`[Canto]`** en la ruta `Flat`, **sin flag: observación pura**. Localiza la CARA (normal de
la cara plana de mayor área) y reparte cada taladro en *de cara* o **de canto** (eje EN el plano),
declarando los oblicuos. Hipótesis: *si el delineante elige el canto con contenido, y el contenido
legible hoy son los taladros, el canto con taladros debería ser el suyo.*

⛔ **CORRIDO Y CERRADO EN NEGATIVO**, en DOS proyectos (Tolva 1000L `20260807_102244` +
canario `20260807_104856`): **cero taladros de canto en 18 de 18 placas**. ⭐ Con su control:
el lector encontró **104 taladros de CARA** repartidos desigual (de 0 a 27 por plano) ⇒
**funciona; no hay NADA que leer en los cantos**, y la razón es física — *a una chapa de 5 mm no
se le taladra el canto*. El caso que lo cierra solo: el **Deflector no tiene NINGÚN taladro** y el
delineante le añade la vista igualmente.
⇒ La hipótesis queda **descartada con medida**, no aparcada, y el diagnóstico del usuario sale
**confirmado y estrechado**: el contenido que distingue cantos en chapa solo puede estar en lo que
hoy NO se lee (**cortes · pestañas · rebajes · nervios · preparaciones**) más el **`Scope`**
feature→caras — los 🔴 de §2 del PLAN_COBERTURA. La traza se **conserva como observación**: no
cuesta nada y volverá a servir cuando existan esas features.

⚠️ **Sub-pregunta a no perder**: las 19 placas humanas llevan cara + otra vista, pero una placa
lisa por los cuatro cantos no tiene «contenido» que elegir y el delineante **la dibuja igual** ⇒
probablemente son **dos reglas encadenadas** (una decide que hace falta un canto; otra, cuál).
Detalle: PLAN_COBERTURA §8.4-8.6.

### 30.6 🧹 El PLANIFICADOR ya no encola lo que no existe (fix, orden del usuario)

Los miembros **VIRTUALES de factoría** (rutas `…iam*LocalDocs*…`, sin fichero en disco) y las
piezas cuyo fichero ya no existe se encolaban como «pieza suelta» y cada una gastaba su intento
de apertura antes de fallar. Ahora **no se encolan**, y —lo que importa para no cambiar un
descarte silencioso por otro— **se DECLARAN todos en el log** (`[Planificacion] SIN FICHERO`).
Medido en la Tolva 1000L: **28 excluidos · 0 «No existe»** y la corrida baja de **1 h a 23 min**.

---

## 31. ADENDA (31ª entrega, 2026-08-07) — limpieza estructural · el techo MEDIDO · S3-v2

### 31.1 ⚰️ `EnableHoleViewSelection` BORRADO — y la señal que NO se fue con él

Se van el flag, `RequiredHoleView`, `LastHoleViewNote`, la reposición-parche de la 97ª y su traza
`[Taladros]`/`vista_taladros`. **No estaba solo OFF: era INERTE POR CONSTRUCCIÓN** — sus dos
consumidores exigían `!EnableCompositionAuthority` (ON desde la 27ª) y `!EnableGlobalViewAssignment`
(ON desde la 79ª). Encenderlo no habría hecho nada, y quien lo midiera habría concluido que el
mecanismo da igual: **trampa de medida, peor que un hueco**. Su relevo está adoptado y verificado:
`ArbitrationRequiredView` → `ViewAuthorityEngine`, que **conserva AÑADIENDO** en vez de sustituir.

⭐⭐ **El matiz del usuario cambió el alcance, y a mejor**: *«borrar el flag es correcto, borrar la
SEÑAL no»*. `EsRedonda` no era residuo del parche — es **reconocimiento de taladros**, parte del
contrato de `HoleViewSelector`, alimentando al planner REAL de Core vía `MatchesHoleView`. Así que
**la señal se conserva y se RE-CABLEA a la fuente viva** y lo gateado es su **consumo**, con
`EnableHoleDiameterViewAttribution` (OFF).
⇒ **Saldo**: la A/B de PENDIENTES §0.4 pasa de **IMPOSIBLE** (su productor estaba muerto) a
**POSIBLE**. Con OFF la salida es idéntica; con ON, medible.
⚠️ Se gateó también la rama legacy `!EnableGlobalViewAssignment`, que consumía `EsRedonda` **sin
gatear**: no corre hoy, pero habría dejado un cambio de comportamiento **escondido en un camino
apagado** — el mismo patrón del techo 1 que se creía inerte.
**Validación**: canario `20260807_111536` **IDÉNTICO plano a plano** a `_104856` (antes del borrado).

### 31.2 🧹 El planificador y las ESTRUCTURAS virtuales · el papercut del CI

- **`EstructurasConFichero`**: `SoloConFichero` (30ª) filtraba las PIEZAS, pero la colección de
  ESTRUCTURAS no pasaba por ningún filtro ⇒ un miembro virtual de factoría como SUBENSAMBLAJE
  reventaba al crear su carpeta (el `*` de `…iam*LocalDocs*…` no es válido en rutas Windows).
  Ahora filtra primer nivel **y anidadas** y **declara** cada exclusión. ⚠️ Va en los BUCLES DE
  GENERACIÓN, **no** donde se construye `structures` — esa lista alimenta el `PartsList` del plano
  de CONJUNTO y **el BOM no se toca**. Validado: `Resumen` idéntico, `IOException` 1→0.
- **`CI.ps1`**: el nivel de banco elegía «la corrida más reciente» sin mirar el PROYECTO. Con una
  Tolva por delante daba «REGRESIÓN — 25 ausentes, 27 nuevos», **rojo 100 % falso**. Ahora escoge
  la más reciente cuyo proyecto coincide con el del banco, y si no hay ninguna **omite declarando**.
  Probado por su lado malo (canario · Tolva · proyecto inexistente).

### 31.3 ⚗️ EL TECHO 1, MEDIDO — y el marco de la 28ª, desmontado

`SheetMetalMaxOrthos` (knob, REVERT 1) convierte en medible la deuda que entró SIN A/B en la 28ª.
A/B **invertida** (hoy el techo 1 ES producción): **B `20260807_112713` (techo 2) vs A `_111536`**.

| | A (techo 1) | B (techo 2) |
|---|---|---|
| gemelo RECHAZADO | 5 | 2 |
| gemelo ACEPTADO | 0 | **3, TODAS `Flat`** |

⭐⭐ **Las `Bent` siguen rechazándolo incluso con techo 2**: su `Desarrollo+Plegada` ya llena las dos
plazas. ⇒ lo que B4 vio «de rebote» es un **MECANISMO**: desde que B3 compone la Plegada, **el
techo 1 ya no es lo que mata al gemelo en la plegada** — hoy solo lo mantiene fuera de la **PLANA**,
que no es lo que se decidió en la 28ª. La decisión sigue siendo defendible, pero **por una razón
distinta de la escrita**.

**Efecto**: cambia **UN plano**, P010 (plana saturada), score 75→78 · warnings 20→22.
⛔ **Y ahí se para: P010 NO tiene par humano** ⇒ su `Document` **no es medible en ningún brazo**, y
el Document es el gate que decide. **Mismo agujero de cobertura que cazó S0 con `Placa Riostra`**.
El score +3 no vale: tres adopciones ya se decidieron por *score arriba, Behaviour abajo*.
⇒ **Queda en 1.** Para cerrarla de verdad hace falta **chapa plana SATURADA con plano humano**
(Tolvas o Depósito, no el canario).

### 31.4 🎯 S3-v2 — SALTAR, NO PARAR

Misma señal que v1 («el crecimiento no alivió a la cota culpable»), conclusión opuesta: en vez de
frenar —que **cambia el destino**, y por eso v1 cayó con `Document P008 78→69`— se va **directo a
la hoja mayor en UNA vuelta**. No es mecanismo nuevo: el bucle ya salta por **densidad predicha**
(`PlanRungs`); v2 añade una segunda razón, la **no-convergencia MEDIDA**.
⭐ **Solo puede ADELANTAR el destino, nunca rebajarlo** — ahí está la diferencia con v1.
⚡ **ADOPTADO (31ª, orden del usuario): `EnableGrowthJumpsWhenNoRelief = true` EN PRODUCCIÓN**
— **ONCE flags** y **el frente S3 CERRADO** (v1 refutado por su A/B, v2 adoptado por la suya).
Traza `SALTO S3`. **A/B positiva**: `Resumen` IDÉNTICO plano a plano · P008 conserva su destino
A0 con **una vuelta menos** (`crece→kA2 → S3-salta-a-kA0 → crece→kA0`) · crecimientos **14→13**
· 1 salto, el plano predicho · E01 y P011 intactos.
⭐⭐ **El razonamiento de la orden, que vale más que el ahorro**: *«la escalada no converge era
señal CORRECTA; parar era acción INCORRECTA; saltar es acción correcta»*. v1 y v2 **comparten la
señal** y difieren solo en la ACCIÓN — por eso una salió negativa y la otra positiva. Respeta la
semántica de «crecer hasta converger», la separación señal/acción y la regla de **no cambiar el
destino salvo decisión explícita**.
**Gate**: **IDENTIDAD de salida con una vuelta menos**. Si la salida cambia, el peldaño intermedio
hacía trabajo y la premisa cae. Predicción escrita antes de medir: P008 de 3 vueltas a 2, mismo A0;
P011 y la estructura, intactos. Ahorro modesto y declarado: **1 pipeline**.

### 31.5 🕳️ ¿FALTA LA EXIGENCIA DE TALADROS EN CHAPA? — NO: sería INERTE

`ArbitrationRequiredView` solo se rellena si `sheetMetal == null` ⇒ **en chapa no existe**.
**Medido antes de arreglarlo**, extendiendo `[Canto]` a toda la chapa y corriendo **quirúrgico**
(`--resume`, 7 planos en vez de 30):

**22 piezas de chapa · 0 taladros de canto · ~109 de cara.** Todo taladro medido **atraviesa la
cara** ⇒ su vista redonda **es la de cara** ⇒ en chapa esa es el **`Desarrollo`, la vista
principal, que siempre está** ⇒ la regla **no tendría a quién corregir**. La ausencia **no es un
hueco: implementarla sería INERTE** — el mismo caso que `EnableHoleViewSelection` contra la
rejilla completa. ⭐ *La mejor manera de cerrar un frente es demostrar que no hace falta.*

### 31.6 🔍 `Describe` CONFUNDÍA TRES CAUSAS — y eso dirige mal el trabajo

Las piezas ilegibles devolvían todas *«sin cara plana alineada con un eje»*. Separadas
(`UnreadableReason`) y re-leídas con 3 planos:

| Pieza | Causa REAL |
|---|---|
| **P004** | **no es una PLACA: superficie de REVOLUCIÓN** (4 caras cilíndricas/cónicas, **0 planas**) — el CONO de desarrollo semicircular; su vista la decide `BendViewSelector` |
| **P018** | cara plana mayor **OBLICUA** — tubo rolado cortado en ángulo: su mayor cara plana es el CORTE |
| **P008** | cara plana mayor **OBLICUA** — plegada real con alas inclinadas |

⭐ **Por qué importa la distinción**: *«oblicua»* sugiere un problema de **MODELADO** que alguien
intentaría corregir **enderezando la pieza en el 3D**; *«rolada»* dice que **la pregunta no
aplica**. Mismas palabras en el log, trabajo opuesto en el taller.
⇒ El hueco de la medida son **2 plegadas** (P018·P008), no 3: a P004 no se le puede preguntar.

⭐⭐ **La regla de método**: *cuando una lectura agrupa casos distintos bajo un mismo mensaje,
sospechar del MENSAJE antes que de los casos.* Los logs no podían separar estas causas; los
PLANOS sí — la revisión visual del usuario aportó lo que ninguna traza daba.
