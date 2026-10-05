# 04 — Pipeline de Generación

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: I · Estado: ✅ (con los Strategy Engines de decisión ⛔) · Código real: `Inventor/` + `Core/`

## 1. Objetivo
Describir el flujo completo modelo CAD → plano.

## 2. Flujo
```mermaid
flowchart TD
  CAD[Modelo CAD .iam/.ipt] --> READ[InventorFeatureReader / lectura del conjunto]
  READ --> SEM[Semántica: ProductSemanticEngine, EngineeringIntentEngine, ontología]
  SEM --> DOC[Estrategia de documento: DocumentPlanner perfil + ADP]
  DOC --> DRAFT[Estrategia de acotación: DimensionClassificationEngine, ProfessionalDimensioningEngine]
  DRAFT --> LAY[Layout: PartDimensionPipeline + DimensionLayoutOptimizer]
  LAY --> INV[Inventor: builders COM crean vistas/cotas/tablas]
  INV --> QA[QA: DrawingQualityAnalyzer + reglas pro/sem/fun]
  QA --> OUT[.idw + .quality.txt + .features.csv + .decisions.json + .adp-execution.json]
```

## 3. Estado por etapa
- **Semántica → estrategia documental**: ✅ real (perfil + ADP; el ADP decide objetivos→vistas).
- **Estrategia de acotación**: ✅ clasificador + esquema (F1a: el plan decide, el pipeline ejecuta).
- **Layout**: ✅ optimizador calibrado (12 knobs).
- **⛔ Lo que falta (Strategy Engines de decisión que consumen la knowledge base)**: que el
  `DocumentPlan`/`DraftingPlan` se DECIDAN desde los patrones aprendidos del delineante en vez de
  desde el perfil. Gated a corrida (cambia la salida). Ver Vol III.

## 4. Principio 2 en el pipeline
F1a (86ª-ter) ya movió decisiones del Layout al Plan (detalles/esquema/BOM). El destino es que el
Layout solo ejecute — `pla_sematica F5`, gated.

## Referencias
- `ARQUITECTURA_SISTEMA.md` §2 (flujos maestros). `05_PIPELINE_APRENDIZAJE.md`.
