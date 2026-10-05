# Volumen II — Motores de Aprendizaje

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

El volumen más importante: cómo APRENDE el sistema. Índice de documentos (cada uno según la
[plantilla](../PLANTILLA_DOCUMENTO.md)); ✅ = escribible con código real, ⛔ = especificación de diseño.

| Doc | Componente real | Estado |
|---|---|---|
| `01_DOCUMENT_MINING.md` | `Core/Drafting/DocumentFingerprintExtractor.cs` — estructura documental, vistas, escalas, iso, secciones (gated), ocupación, balance | ✅ |
| `02_DECISION_MINING.md` | `Core/Drafting/DraftingDecisionExtractor.cs` — selección, referencias (datum gated), agrupaciones, intención, prioridades, por vista | ✅ |
| `03_LAYOUT_MINING.md` | `Core/Calibration/FeatureExtractor.cs` + `Core/Dimensioning/DimensioningDna.cs` — espaciados, leaders, alineaciones, offsets, distribución, cadenas/baseline, posición de texto | ✅ |
| `04_PATTERN_MINING.md` | `Core/DecisionMining/DraftingPatternMiner.cs` — patrones de decisión y de documento por familia (iso-usage, nº vistas, categoría por geometría) | ✅ |
| `05_KNOWLEDGE_EXTRACTION.md` | `Core/Calibration/DecisionMiningEngine.cs` + el miner — generaliza, no memoriza (soporte mín. 8, confianza mín. 0,6) | ✅ |
| `06_FINGERPRINTS.md` | `DocumentFingerprint` + `DecisionSignature` + `adn_*` + `BehaviourAggregate` — las cuatro firmas | ✅ |
| `07_POLICY_EXTRACTION.md` | Convertir patrones en decisiones aplicables | ⛔ (embrión: `DocumentationExecutionPolicy`) |
| `08_LEARNING_PIPELINE.md` | El aprendizaje completo (verbos `--decisiones`→`--minar-decisiones`→`--comparar-decisiones`) | ◐ (medición ✅, re-entreno ⛔) |

## Resumen de estado
La **extracción** (mining) y las **firmas** están implementadas y validadas sobre los 227 planos
reales. Lo que falta es la **Policy Extraction** (patrones→decisiones ejecutables) y cerrar el
**Learning Pipeline** como re-entreno (hoy es medición). Ambos dependen de los Strategy Engines
(Vol III) y de volumen de datos.
