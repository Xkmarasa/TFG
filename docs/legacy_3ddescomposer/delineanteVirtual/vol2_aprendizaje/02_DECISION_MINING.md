# Decision Mining

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: II · Estado: ✅ · Código real: `Core/Drafting/DraftingDecision.cs`

## 1. Objetivo
Traducir cada COTA de un plano en la DECISIÓN que la explica: qué categoría, con qué intención, en
qué vista, en qué grupo, en qué orden, desde qué cara, con qué importancia y por qué.

## 2. Responsabilidades
- Producir un `DraftingDecision` por cota y agregarlas en un `DraftingDecisionSet`.
- Componer motores existentes (clasificación, cadenas, ADN); no reinventar.

## 3. Entradas
`SheetSnapshot` (cotas con tipo/valor/anclas/**texto**, 87ª).

## 4. Salidas
`DraftingDecisionSet(Decisions, Signature, Document, Layout)` → `*.decisions.json`.

## 5. Arquitectura
Core puro. Reutiliza `DimensionClassificationEngine` (categoría/tags/razón/confianza),
`SnapshotDimensionChains` (grupos), `DecisionSignatureExtractor` (firma), `DimensioningDnaExtractor`
(layout), `DocumentFingerprintExtractor` (documento).

## 6. Modelo de datos
`DraftingDecision(DecisionId, DimensionId, ViewIndex, ViewName, ViewKind, Geometry, Value,
SemanticCategory, ManufacturingIntent, AssemblyIntent, ReferenceGeometry, DimensionOrder, GroupId,
Importance, Reason, Confidence, Tags)`.

## 7. Algoritmo
1. Grupos: cadenas (`SnapshotDimensionChains`) + valor repetido.
2. Orden por vista: la cota más lejana del centro se lee primero (envolvente).
3. Categoría: `DimensionClassificationEngine.Classify(kind, text)`; tolerancia → Inspección.
4. **Datum** (`ReferenceGeometry`, V4 v1): cara izq/der/inf/sup por la posición del ancla de referencia.
5. Importancia: crítica si tolerada/Inspección o envolvente.

## 8. Pseudocódigo
`DraftingDecisionSet Extract(SheetSnapshot)` — ver `DraftingDecisionExtractor.Extract`.

## 9. Diagramas
```mermaid
flowchart TD
  S[SheetSnapshot] --> EX[DraftingDecisionExtractor]
  EX --> D[DraftingDecision por cota]
  EX --> SIG[DecisionSignature]
  EX --> DOC[DocumentFingerprint]
  EX --> LAY[DimensioningDna]
  D & SIG & DOC & LAY --> SET[DraftingDecisionSet → *.decisions.json]
```

## 10. Interfaces
`static DraftingDecisionSet Extract(SheetSnapshot)`.

## 11. Ejemplos
Cota «90 ±0,1» horizontal, ancla ref en x=0 → categoría Inspección, crítica, datum «cara-izquierda».

## 12. Integración
Producido por `--decisiones` (Inventor) y por la generación (cada plano). Lo minan
`DraftingPatternMiner` y lo comparan los tres Similarity del Behaviour QA.

## 13. Casos límite
Cota sin texto → categoría por tipo (sin elevar a Inspección). Sin anclas → sin datum (null).

## 14. Errores
Puro. El texto ilegible llega ya como null desde el snapshot (blindado en `SnapshotReader`).

## 15. Métricas
`decision_*` (peso 0). La Drafting Similarity mide la coincidencia con el delineante.

## 16. Roadmap
Datum FUNCIONAL fino (cara mecanizada vs corte): requiere geometría 3D del modelo (feature
recognition) — PENDIENTES §V4 ampliación.

## 17. Referencias
`PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md` Fase 1 · HISTORIAL §87ª-bis/septies.
