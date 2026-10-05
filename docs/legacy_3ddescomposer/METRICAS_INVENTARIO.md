# Inventario de métricas y contratos (Fase 0 del plan de integración, 86ª-quater, 2026-07-23)

> Entregable de la Fase 0 del documento "Integración del sistema integral de métricas de calidad
> y calibración". Tabla existente → reutilizado/ampliado/nuevo, colisiones y unidades.

## 1. Tipos existentes → decisión

| Existente | Papel actual | Decisión |
|---|---|---|
| `QualityReport`/`QualityIssue` | score oficial + incidencias + Statistics (string) | REUTILIZADO tal cual — el score oficial NO cambia; el resultado multinivel lo ENVUELVE |
| `DrawingQualityAnalyzer` | QA de solo lectura, CategoryPenalties | REUTILIZADO — ninguna métrica nueva entra en CategoryPenalties |
| `QualityProfessionalRules`/`SemanticQualityRules`/`FunctionalQualityRules` | pro-*/sem-*/fun-* no puntúan | REUTILIZADOS como fuentes de findings Informational |
| `QualityRunSummary`/`QualityBaseline` | resumen + banco mantener-o-mejorar | REUTILIZADOS — el veredicto de --banco no cambia |
| `FeatureExtractor`/`FeatureVector` | ~58 métricas por hoja (mm/%), CSV `;` | REUTILIZADO como fuente primaria del collector — NO se duplica extractor |
| `SimilarityEngine`/`ReferenceLibrary` | coste + emparejamiento (proposito_montaje) | REUTILIZADOS — la distancia profesional descompuesta se construye ENCIMA |
| `DimensioningDna`+`Compare` | ADN estructural (86ª) | REUTILIZADO/AMPLIABLE (ADN referencial/espacial/semántico = pendiente F3a/corrida) |
| `SnapshotDimensionChains`/`RedundancyAdvisor` | cadenas/baseline/cadena-cerrada | REUTILIZADOS (closed_chain_count, chained_pct) |
| `DrawnPlanAuditor` (86ª-ter) | plan vs plano dibujado | REUTILIZADO — semilla de adp_execution v1 de pieza |
| `AssemblyDocumentPlan`/ADP/Critic/DSO | plan razonado + variantes | REUTILIZADOS — `AdpExecutionEvaluator` NUEVO los mide contra snapshot |
| `ValidationFramework` | bancos por capa | REUTILIZADO — el gate futuro (§14 del plan) se declara aparte, NO activo |
| `QualityDiagnosisEngine`/`DecisionReportEngine` | explicabilidad | REUTILIZADOS (evidencia) |

## 2. Colisiones de nombre detectadas

- `QualityContext` (plan §3.2) — NO existe en el repo: se crea. Sin colisión.
- `DrawingQualityResult` — nuevo, sin colisión.
- "Score" — el `OverallScore` oficial (0-100) NO se toca; los 5 scores nuevos viven en
  `DrawingQualityResult` con nombres propios (Technical/Documentation/Dimensioning/
  Presentation/ProfessionalSimilarity) y son **Informational** hasta calibración.
- `MetricPolicy.HardGate` — los detectores actuales (fuera-de-hoja, etc.) YA penalizan score;
  su promoción a hard gate no-compensable queda como `InformationalCandidateGate` (plan §5.1).

## 3. Unidades vigentes (a respetar por el catálogo)

- `FeatureVector`: longitudes en **mm**, fracciones en **%**, áreas cm² (`area_util_cm2`),
  recuentos absolutos. Snapshot/planners: **cm** y radianes.
- El catálogo declara `Unit` por métrica; el collector convierte SOLO al mapear (cm→mm ×10).

## 4. Contrato canónico decidido (Fase 1)

- `Core/Quality/QualityMetricsModel.cs` — records/enums del plan §3.2 (nombres del plan).
- `Core/Quality/QualityMetricCatalog.cs` — registro declarativo (ids snake_case estables).
- `Core/Quality/QualityVersioning.cs` — `QualityVersionStamp` + `QualityCompatibilityChecker`
  + `HardGateEvaluator` (estructura; NINGÚN gate activo — todos InformationalCandidateGate).
- `Core/Quality/QualityMetricCollector.cs` — Fase 2: snapshot+FeatureVector+QualityReport →
  métricas con Status/Confidence (ausente = NotAvailable, jamás 0).
- `Core/Documentation/AdpExecutionEvaluator.cs` — Fase 4 v1 (puro): plan ADP vs snapshot.
- JSON = fuente completa (`System.Text.Json`, cultura invariante, texto construido en Core);
  Infrastructure solo escribe (atómico: temporal+replace). CSV = proyección plana.
- Lectores antiguos intactos: los artefactos nuevos son FICHEROS NUEVOS
  (`.quality.json`, `.metrics.csv`) — `.quality.txt`/`.features.csv` no cambian de forma.

## 5. Estado por fase del plan (se mantiene al día en PENDIENTES §F1e)

| Fase | Estado 2026-07-23 |
|---|---|
| 0 Inventario | ✅ este documento |
| 1 Contratos/catálogo/versionado | ✅ implementada (peso 0, aditivo) |
| 2 Métricas objetivas observables | ✅ v1 (collector sobre snapshot/vector/report; leaders p90/p95, cadenas, solapes/cruces aprox) |
| 3 Consumo F1a | ✅ ya implementada en la 86ª-ter (switches ON; corrida de validación PROPIA pendiente) |
| 4 Medición F1d | ◐ v1: `DrawnPlanAuditor` (pieza) + `AdpExecutionEvaluator` (puro, testeado); CABLEADO al despiece real pendiente (COM, tras la corrida en curso) |
| 5 Claridad/composición | ◐ lo ya extraído (presión/entropía/balance del FeatureExtractor) se surfacea como Informational; trayectoria de lectura = pendiente (C3) |
| 6 Biblioteca regenerada + IQR/MAD + re-medir 320 | ⛔ corrida A2 versionada (la cadena de HOY ya regenera con propósito; IQR/MAD por familia×propósito = siguiente) |
| 7 Validación humana | ⛔ C1/C3 (sesión con el delineante, 10-15 pares ciegos) |
| 8 Promoción de métricas | ⛔ requiere 6+7 + decisión registrada (D7) |
