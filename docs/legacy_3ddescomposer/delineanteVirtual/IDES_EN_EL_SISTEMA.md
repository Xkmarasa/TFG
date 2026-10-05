# IDES en el sistema — qué conceptos de IDES SÍ están implementados hoy

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Versión: 2.0 · Fecha: 2026-07-24 (87ª-quater) · Actualiza a
[IDES/00_Estado_de_partida.md](../IDES/00_Estado_de_partida.md) (v1.0, 2026-07-21)

> **Por qué esta revisión.** El mapeo original de IDES (21-jul) marcaba como «no existe» casi todos
> los planners y motores del Volumen II. Desde entonces (tandas 81ª-87ª) se han construido gran parte
> de esos componentes. Este documento reescribe el mapeo con el estado REAL de hoy: qué conceptos de
> IDES tienen ya código, cuáles parcialmente y cuáles siguen siendo aspiracionales.
>
> Leyenda: ✅ existe · ◐ existe embrión/parcial · ⛔ sigue sin existir.

## 1. Ontología, grafo y semántica (IDES Vol II cap. 1-4)

| Concepto IDES | Estado | Componente real |
|---|---|---|
| Ontología industrial | ✅ | `Core/Semantics/EngineeringOntology.cs` — 9 categorías + `OntologyProfile` (prioridades documental/fabricación/montaje) |
| Modelo formal del grafo / Knowledge Graph | ✅ | `Core/Rules/ProductGraphEngine.cs` (grafo producto: nodos=componentes+función, aristas repetición/contacto/geométricas) + `Core/DocumentationGrammar/DocumentationGraph.cs` (grafo familia→necesidades documentales) |
| Vocabulario / clasificación semántica | ✅ | `Core/Semantics/SemanticVocabularyEngine.cs` (categoría por vocabulario multi-fuente, noisy-OR, ampliable sin recompilar) |
| Motor de relaciones | ✅ | `Core/Semantics/SemanticRelationshipEngine.cs` + `ProductSemanticEngine.cs` + `DocumentationSemanticEngine.cs` |

## 2. Inferencia y razonamiento (IDES Vol II cap. 5-6)

| Concepto IDES | Estado | Componente real |
|---|---|---|
| Reasoning/Inference Engine (reglas con prioridad/confianza/motivo) | ◐ | `Core/Rules/DimensionClassificationEngine.cs` (reglas con prioridad, confianza y razón por cota); `Core/Calibration/DecisionMiningEngine.cs` + `Core/DecisionMining/DraftingPatternMiner.cs` (minado de patrones con confianza). Falta el motor de inferencia GENERAL sobre el grafo (aspiracional) |
| Assembly Grammar / gramática de montaje | ✅ | `Core/Rules/AssemblyGrammarEngine.cs` (uniones atornilladas/transmisión/grupos/contacto desde el grafo) |

## 3. Document Planner y Specialized Planners (IDES Vol II cap. 7-8)

> **Aquí está el cambio grande frente al 21-jul.** El mapeo original decía «ninguno de estos nombres
> existe». Hoy existen casi todos como planners reales de `Core/Layout/` y `Core/Documentation/`.

| Concepto IDES | Estado | Componente real |
|---|---|---|
| Document Planner | ✅ | `Core/Layout/DocumentPlanner.cs` (`DocumentPlan`, 14 flags de composición) + `Core/Documentation/AssemblyDocumentationPlanner.cs` (ADP: objetivos→vistas, Coverage/Information Efficiency, Critic) |
| View Planner | ✅ | `Core/Layout/ViewIntentPlanner.cs` + `ViewLayoutPlanner.cs` |
| Detail Planner | ✅ | `Core/Layout/DetailFencePlanner.cs` + `DetailMigrationPlanner.cs` |
| Dimension Planner | ✅ | `Core/Rules/DimensionClassificationEngine.cs` + `Core/Layout/StructurePositionPlanner.cs`/`ContourDimensionPlanner.cs`/`RadialFanPlanner.cs`/`RadialCandidatePlanner.cs` |
| Table Planner | ✅ | `Core/Layout/PartInfoTablePlanner.cs` + `Core/Rules/BomPlanner.cs` |
| Leader Planner | ✅ | `Core/Layout/LeaderPlanner.cs` |
| Layout Planner | ✅ | `Core/Layout/DimensionLayoutOptimizer.cs` + `ViewLayoutPlanner.cs` + `SheetMetalLayoutPlanner.cs` |
| Dimension→View assignment | ✅ | `Core/Layout/DimensionViewAssignmentPlanner.cs` |
| Balloon Planner | ◐ | La numeración/orden vive en `Core/Rules/PartNumberer.cs`+`BomPlanner.cs`; la colocación de globos es COM en los builders. No hay clase `BalloonPlanner` aislada |
| Section Planner | ◐ | Repartido: perfil (`EnableSections`/`MaxSections`) + builder. Sin clase aislada (candidato «Adaptar») |

## 4. Semantic QA Engine (IDES Vol II cap. 9)

| Concepto IDES | Estado | Componente real |
|---|---|---|
| QA estructural/geométrico ponderado | ✅ | `Inventor/Quality/DrawingQualityAnalyzer.cs` + `Core/Quality/QualityReport.cs` (severidad + peso [0,1]) + `QualityProfessionalRules.cs` |
| Semantic QA (significado, no solo geometría) | ✅ | `Core/Quality/SemanticQualityRules.cs` (avisos `sem-*`) + `FunctionalQualityRules.cs` (`fun-*`: roscado 3D sin cota de rosca) + `UnionCoverage.cs` (cobertura de montaje) |
| QA activo (propone acciones) | ✅ | `Core/Calibration/QualityActionAdvisor.cs` (acciones sugeridas) + `EnableQaActionLoop` (bucle QA activo, 79ª) |
| **Behaviour QA (comparar comportamiento, no geometría)** | ✅ | **NUEVO (87ª): `Core/BehaviourQA/` + `Core/Draftsman/DecisionComparator.cs` + `Core/Drafting/DocumentComparator.cs`** — mide coincidencia de DECISIONES con el delineante. Va más allá de lo que IDES cap. 9 pedía |

## 5. Learning Engine y explicabilidad (IDES Vol II cap. 10-11)

| Concepto IDES | Estado | Componente real |
|---|---|---|
| Learning Engine / minado de conocimiento | ◐ | `Core/Calibration/DecisionMiningEngine.cs` (decisiones típicas por familia) + `Core/DecisionMining/DraftingPatternMiner.cs` (patrones de decisión y de documento) + `Core/Knowledge/DraftingKnowledgeBase.cs`. Embrión real; falta el Learning Loop pleno (volumen/meses) |
| Explainability Framework | ✅ | `Core/Quality/DecisionReportEngine.cs` (`informe_decisiones`) + `QualityDiagnosisEngine.cs` (causa dominante de baja calidad) |

## 6. Persistencia, versionado y repositorio de conocimiento (IDES Vol II cap. 12)

| Concepto IDES | Estado | Componente real |
|---|---|---|
| Versionado de métricas/conocimiento | ✅ | `Core/Quality/QualityVersioning.cs` (`QualityVersionStamp`, comparador Incompatible) + biblioteca versionada (`calibracion-referencias_v<fecha>.csv`) |
| Repositorio de conocimiento acumulativo | ✅ | `Core/Quality/KnowledgeBase.cs` + `conocimiento.csv` (score/debilidades/acciones/plan por corrida) |

## 7. Lo que SIGUE sin existir en IDES (aspiracional puro)

| Concepto IDES | Estado | Nota |
|---|---|---|
| Industrial Knowledge Graph como grafo de inferencia general | ⛔ | Hay grafos concretos (producto, documental) pero no un IKG con motor de inferencia general |
| RuleBook / Catálogo de Excepciones / Casuísticas (miles de reglas) | ⛔ | `plan..txt` fases 3-9; sin punto de apoyo en el código |
| Policy Engine que fusiona TODO el conocimiento | ◐→⛔ | Embrión en `DocumentationExecutionPolicy`+`StrategyExecutionMapper`+`DocumentationStrategyOptimizer`; el «fusiona todo» pleno es roadmap |
| Reasoning Engine general (elegir entre alternativas globalmente) | ⛔ | Hoy la decisión vive repartida en clasificadores/perfiles/DSO, no un motor único |
| Seguridad/gobernanza/observabilidad en producción (cap. 15-16) | ⛔ | Ninguna relación con el código; son operación industrial futura |

## 8. Conclusión

El mapeo del 21-jul («casi todo aspiracional») **ha quedado obsoleto**: la capa de **planners
especializados, ontología, grafo, semántica, QA (incluido Behaviour QA nuevo), explicabilidad y
versionado de IDES YA tiene código real** — repartida en `Core/Layout/`, `Core/Semantics/`,
`Core/Rules/`, `Core/Quality/`, `Core/DecisionMining/`, `Core/Knowledge/`, `Core/Draftsman/`,
`Core/Drafting/`, `Core/BehaviourQA/`. Lo que sigue siendo aspiracional es el **Industrial Knowledge
Graph como motor de inferencia general**, el **Policy Engine que fusiona todo**, y los **catálogos
masivos de reglas** (miles de casos), que dependen de volumen de datos y de una sesión con el
delineante. La convergencia entre IDES (visión grafo) y el Delineante Virtual (cadena mining) es que
ambos apuntan al mismo destino por caminos complementarios; el Delineante Virtual es el que tiene la
implementación real más avanzada hoy.
