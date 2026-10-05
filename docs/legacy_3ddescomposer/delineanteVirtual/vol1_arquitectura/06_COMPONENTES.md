# 06 — Componentes

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: I · Estado: ✅ (mapa de componentes reales) · Código real: `Core/` + `Inventor/`

## 1. Objetivo
Catálogo de módulos del Delineante Virtual con responsabilidad, entradas, salidas y estado. El
detalle por componente (según la plantilla) vive en los Volúmenes II-IV; aquí el índice.

## 2. Aprendizaje (Vol II)
| Componente | Responsabilidad | Entrada→Salida | Estado |
|---|---|---|---|
| `Drafting/DocumentFingerprintExtractor` | Firma de documento | SheetSnapshot→DocumentFingerprint | ✅ |
| `Drafting/DraftingDecisionExtractor` | Decisión por cota | SheetSnapshot→DraftingDecisionSet | ✅ |
| `Calibration/FeatureExtractor` (+ADN) | Layout fingerprint | SheetSnapshot→FeatureVector | ✅ |
| `DecisionMining/DraftingPatternMiner` | Patrones (decisión+documento) | dataset→KnowledgeBase | ✅ |
| `Calibration/DecisionMiningEngine` | Decisiones típicas por familia | biblioteca→perfiles minados | ✅ |
| `Knowledge/DraftingKnowledgeBase` | Almacén de patrones | patrones→consulta por confianza | ✅ |

## 3. Inteligencia (Vol III)
| Componente | Responsabilidad | Estado |
|---|---|---|
| `Semantics/ProductSemanticEngine`, `EngineeringOntology`, `SemanticVocabularyEngine` | Comprender la pieza | ✅ |
| `Rules/EngineeringIntentEngine` | Intención de fabricación | ✅ |
| `Rules/AssemblyGrammarEngine` | Comprender el montaje | ✅ |
| `Documentation/AssemblyDocumentationPlanner` (ADP) | Estrategia de documento | ✅ (embrión del Document Strategy Engine) |
| `Optimization/DocumentationStrategyOptimizer` (DSO) | Variantes de estrategia | ✅ |
| `BehaviourQA/BehaviourQualityAnalyzer` + `Draftsman/DecisionComparator` + `Drafting/DocumentComparator` | Behaviour QA | ✅ |
| **Document/Drafting/Layout Strategy Engine** (decidir desde la KB) | Decidir vistas/cotas | ⛔ Roadmap (gated) |
| **Virtual Drafter** (DraftingPlan desde la KB) | Motor de decisión | ⛔ Roadmap |
| **Learning Loop** pleno | Re-entreno continuo | ⛔ Roadmap |

## 4. Ejecución (Inventor)
`DrawingCreator`, `PartDrawingBuilder`, `StructureDrawingBuilder`, `PartDimensionPipeline`,
`SnapshotReader`, `DrawingFeatureReader`, `InventorFeatureReader`. Traducen COM ↔ dominio.

## Referencias
- Detalle fichero a fichero: `ARQUITECTURA_SISTEMA.md`. Estado IDES↔sistema:
  [../IDES_EN_EL_SISTEMA.md](../IDES_EN_EL_SISTEMA.md).
