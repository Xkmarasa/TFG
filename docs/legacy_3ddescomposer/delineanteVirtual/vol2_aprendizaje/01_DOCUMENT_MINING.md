# Document Mining

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: II · Estado: ✅ · Código real: `Core/Drafting/DocumentFingerprint.cs`

## 1. Objetivo
Aprender cómo el delineante ORGANIZA el documento (no cómo acota): cuántas vistas, de qué tipo, si
usa isométrica, cuál es la vista principal, cuánto ocupa la hoja y cómo la equilibra.

## 2. Responsabilidades
- Extraer la firma de documento de una hoja. **No** decide nada; solo describe.
- No mide cotas (eso es Decision/Layout Mining).

## 3. Entradas
`SheetSnapshot` (vistas con `ViewKind`/bounds/escala + `SheetInfo`).

## 4. Salidas
`DocumentFingerprint` (record) → viaja en `DraftingDecisionSet.Document` y en las métricas
`document_*` del `FeatureVector` (peso 0).

## 5. Arquitectura
Core puro (sin COM). Consume el snapshot que produce `SnapshotReader` (capa Inventor).

## 6. Modelo de datos
`DocumentFingerprint(ViewCount, OrthoCount, DetailCount, IsoCount, SectionCount, HasIsometric,
MainViewAreaPct, SheetOccupationPct, HorizontalBalancePct, VerticalBalancePct, ScaleModal)`.
`SectionCount` = 0 (gated: el snapshot no tipifica secciones).

## 7. Algoritmo
1. Cuenta vistas por `ViewKind`; iso = `Iso` o nombre que contenga «iso».
2. Área por vista = `Bounds.Width × Height`; vista principal = la de mayor área.
3. Ocupación = Σ áreas de vista / área de hoja (borde, o envolvente de vistas).
4. Balance = fracción del área a un lado del centro de hoja (50 = equilibrado).
5. Escala modal = la escala más frecuente.

## 8. Pseudocódigo
`DocumentFingerprint Extract(SheetSnapshot s)` — ver `DocumentFingerprintExtractor.Extract`.

## 9. Diagramas
```mermaid
flowchart LR
  S[SheetSnapshot] --> E[DocumentFingerprintExtractor] --> F[DocumentFingerprint]
  F --> V[document_* peso 0] --> Lib[biblioteca 227]
  F --> DS[DraftingDecisionSet.Document]
```

## 10. Interfaces
`static DocumentFingerprint Extract(SheetSnapshot)` · `static DocumentFingerprint? FromVector(FeatureVector)`.

## 11. Ejemplos
Una placa: 2 vistas (Frontal + ISO), vista principal 66 % del área, 1 iso → `HasIsometric=true`.

## 12. Integración
Lo consume `DocumentComparator` (Vol III Behaviour QA) y el `DraftingPatternMiner` (patrones de iso
por familia). Se compara con el delineante en `--comparar-decisiones` (Document Similarity).

## 13. Casos límite
Hoja sin vistas → fingerprint neutro (balance 50). Sin borde → ocupación sobre la envolvente.

## 14. Errores
Puro; sin excepciones esperadas (el snapshot ya viene blindado de COM).

## 15. Métricas
`document_*` con peso 0 en `SimilarityWeights` (D7). La Document Similarity mide su coincidencia.

## 16. Roadmap
Iso/secciones PRECISAS: hoy iso por kind/nombre, secciones=0 → requiere que `SnapshotReader` tipifique
Iso/Section por COM (cambia `vistas_orto`, corrida — PENDIENTES §V6).

## 17. Referencias
`PLAN_ACCION_EVOLUCION_DELINEANTE_VIRTUAL.md` Fase 1/4 · HISTORIAL §87ª-quater · Vol III `09_BEHAVIOUR_QA.md`.
