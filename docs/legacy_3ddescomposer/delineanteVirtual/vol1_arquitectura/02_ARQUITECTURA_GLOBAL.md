# 02 — Arquitectura Global

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: I · Estado: ✅ · Código real: `src/`

## 1. Objetivo
Describir cómo se organiza todo el sistema: capas, motores, dependencias y flujo.

## 2. Capas (dependencia unidireccional)
```
App / Desktop   (CLI, WPF)            — orquesta
   │
Inventor        (ejecutores COM)      — traduce COM ↔ dominio (SnapshotReader, builders, readers)
   │
Infrastructure  (E/S de disco)        — CSV, JSON, ficheros de calibración
   │
Core            (dominio puro, testeado) — TODA la inteligencia
```
Regla: Core no conoce Inventor. La inteligencia del Delineante Virtual vive ENTERA en Core.

## 3. Los motores del Delineante Virtual (todos en Core)
```mermaid
flowchart TD
  SNAP[SheetSnapshot] --> DFE[DocumentFingerprintExtractor]
  SNAP --> DDE[DraftingDecisionExtractor]
  SNAP --> FE[FeatureExtractor / ADN]
  DFE --> DDS[DraftingDecisionSet]
  DDE --> DDS
  DDS --> PM[DraftingPatternMiner]
  PM --> KB[DraftingKnowledgeBase]
  DDS --> BQA[BehaviourQualityAnalyzer]
  DDS --> DCOMP[DocumentComparator]
  KB -.gated.-> VD[Virtual Drafter / Strategy Engines]
```

## 4. Motores por volumen
- **Vol II (aprendizaje)**: `DocumentFingerprintExtractor`, `DraftingDecisionExtractor`,
  `FeatureExtractor`+ADN, `DraftingPatternMiner`, `DecisionMiningEngine`, `DraftingKnowledgeBase`.
- **Vol III (inteligencia)**: `ProductSemanticEngine`, `EngineeringIntentEngine`,
  `AssemblyGrammarEngine`, `AssemblyDocumentationPlanner` (ADP), `DocumentationStrategyOptimizer`
  (DSO), `BehaviourQualityAnalyzer`+`DecisionComparator`+`DocumentComparator`. Strategy Engines de
  decisión ⛔.
- **Ejecución (Inventor)**: `DrawingCreator`, `PartDrawingBuilder`, `StructureDrawingBuilder`,
  `PartDimensionPipeline`, `SnapshotReader`, `DrawingFeatureReader`.

## 5. Flujo general
Generación: modelo CAD → semántica/intención → plan documental (ADP/perfil) → pipeline de cotas →
optimizador → QA → `.idw` + `.quality.txt` + `.features.csv` + `.decisions.json`.
Aprendizaje: planos del delineante → `--decisiones`/`--features` → dataset → `--minar-decisiones` →
knowledge base → `--comparar-decisiones` (behaviour QA).

## Referencias
- `ARQUITECTURA_SISTEMA.md` (mapa fichero a fichero, §1-§14).
- `04_PIPELINE_GENERACION.md`, `05_PIPELINE_APRENDIZAJE.md`, `06_COMPONENTES.md`.
