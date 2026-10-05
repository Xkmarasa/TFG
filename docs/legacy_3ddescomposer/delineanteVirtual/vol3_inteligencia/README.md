# Volumen III — Inteligencia

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Donde vive (o vivirá) el Delineante Virtual: los motores que COMPRENDEN y DECIDEN.

| Doc | Componente real | Estado |
|---|---|---|
| `01_ENGINEERING_UNDERSTANDING.md` | `Core/Semantics/ProductSemanticEngine`, `EngineeringOntology`, `SemanticVocabularyEngine`, `Features/*` (feature recognition) | ✅ |
| `02_MANUFACTURING_INTENT.md` | `Core/Rules/EngineeringIntentEngine.cs` + `ComponentFunctionEngine.cs` + `DrawingPurposeAnalyzer.cs` | ✅ |
| `03_ASSEMBLY_GRAMMAR.md` | `Core/Rules/AssemblyGrammarEngine.cs` + `ProductGraphEngine.cs` + `FeatureGraphBridge.cs` | ✅ |
| `04_DOCUMENT_STRATEGY_ENGINE.md` | Decide vistas/escalas/iso/detalles → DocumentPlan | ◐ **`VirtualDrafterEngine` RECOMIENDA** (parte Document) desde las políticas; el CONSUMO en generación gated (§I2) |
| `05_DRAFTING_STRATEGY_ENGINE.md` | Decide qué acotar/referencias/orden/agrupaciones → DraftingPlan | ◐ **`Core/VirtualDrafter/VirtualDrafter.cs`**: `VirtualDrafterEngine.Plan` recomienda (Document+Drafting) desde el `PolicyRepository`; consumo gated |
| `06_LAYOUT_STRATEGY_ENGINE.md` | Decide colocación/alineación/distribución | ◐ (`DimensionLayoutOptimizer` calibrado; «solo organiza» = pla_sematica F5, gated) |
| `07_POLICY_ENGINE.md` | Fusiona todo el conocimiento en decisiones | ✅ `Core/Knowledge/PolicyEngine.cs` (→ `DecisionContext`); consumo en generación gated (§I2). Ver [07_POLICY_ENGINE.md](07_POLICY_ENGINE.md) |
| `08_KNOWLEDGE_BASES.md` | `DraftingKnowledgeBase` (documento/decisión) + `PolicyRepository` (`politicas.json`) + `Quality/KnowledgeBase` (conocimiento.csv) | ✅ |
| `09_BEHAVIOUR_QA.md` | Behaviour Score de 3 ejes (Document/Drafting/Layout Similarity). Ver [09_BEHAVIOUR_QA.md](09_BEHAVIOUR_QA.md) | ✅ |
| `10_LEARNING_LOOP.md` | Re-entreno continuo | ◐ mecanismo `LearningLoop.cs`; mejora sostenida = volumen (§I4) |

## Resumen de estado (87ª-octies)
Comprensión ✅ · Behaviour QA (3 ejes) ✅ · Policy Engine + Repository (63 políticas reales de los 227)
✅ · Virtual Drafter (recomendador) ✅ · Learning Loop (mecanismo) ◐. **El único ⛔ que cierra el
círculo**: que la GENERACIÓN CONSUMA el `DecisionContext`/recomendación del Virtual Drafter (decida
vistas/cotas desde el conocimiento en vez del perfil) — gated a corrida porque cambia la salida del
generador calibrado (PENDIENTES §I2/V5).
