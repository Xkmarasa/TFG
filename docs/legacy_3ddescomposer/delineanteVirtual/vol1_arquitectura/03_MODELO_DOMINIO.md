# 03 — Modelo de Dominio

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: I · Estado: ✅ · Código real: `Core/`

## 1. Objetivo
Definir cada concepto del sistema con su record real y su significado.

## 2. Conceptos y su tipo real

| Concepto | Record real | Significado |
|---|---|---|
| **SheetSnapshot** | `Core/Snapshot/SheetSnapshot.cs` | Fotografía inmutable de una hoja (vistas + cotas + hoja), en cm/rad. La frontera con COM |
| **DimensionInfo** | `Core/Snapshot/SheetSnapshot.cs` | Una cota: tipo, valor, caja de texto, origen, anclas, vista propietaria, **texto** (87ª) |
| **ViewInfo** | `Core/Snapshot/SheetSnapshot.cs` | Una vista: índice, nombre, `ViewKind` (Ortho/Flat/Detail/Iso/Other), bounds, escala, curvas |
| **DocumentFingerprint** | `Core/Drafting/DocumentFingerprint.cs` | Firma del DOCUMENTO: nº vistas/tipo/iso/vista principal/ocupación/balance/escala |
| **DecisionSignature** | `Core/Draftsman/DecisionSignature.cs` | Firma de DECISIÓN (5 ejes: selección/referencias/agrupación/orden/vistas + semántica) |
| **DraftingDecision** | `Core/Drafting/DraftingDecision.cs` | UNA decisión de acotación por cota: categoría/intención/vista/grupo/orden/importancia/razón/confianza |
| **DraftingDecisionSet** | `Core/Drafting/DraftingDecision.cs` | Todas las decisiones de un plano + `DecisionSignature` + `DocumentFingerprint`. Serializado a `*.decisions.json` |
| **DraftingPattern** | `Core/Knowledge/DraftingKnowledgeBase.cs` | Un patrón aprendido: tipo/ámbito/clave→valor/confianza/ocurrencias/soporte/familias |
| **DraftingKnowledgeBase** | `Core/Knowledge/DraftingKnowledgeBase.cs` | Colección de patrones (el conocimiento reutilizable) |
| **FeatureVector** | `Core/Calibration/FeatureVector.cs` | ~60 métricas por plano (presentación + `adn_*` + `decision_*` + `document_*`) |
| **DimensioningDna** | `Core/Dimensioning/DimensioningDna.cs` | ADN de acotación (cadenas/baseline/direcciones/posición de texto) |
| **QualityReport** | `Core/Quality/QualityReport.cs` | `QualityIssue` (severidad Info/Warning/Error + peso) — el QA |
| **AssemblyDocumentPlan** | `Core/Documentation/AssemblyDocumentationPlanner.cs` | Plan documental del ADP (objetivos→vistas, cobertura, eficiencia) |
| **DocumentPlan** | `Core/Layout/DocumentPlanner.cs` | Composición del plano por perfil (14 flags: vistas/secciones/detalles/reservas) + Strategy |
| **BehaviourQualityReport** | `Core/BehaviourQA/BehaviourQualityReport.cs` | Coincidencia por eje con el delineante + indicadores §10 |

## 3. Firmas (los «fingerprints» del MASTER)
- **Document Fingerprint** = `DocumentFingerprint` (Vol II).
- **Drafting Fingerprint** = `DecisionSignature` (Vol II).
- **Layout Fingerprint** = las métricas `adn_*` + presentación del `FeatureVector` (Vol II).
- **Behaviour Fingerprint** = la comparación agregada (`BehaviourAggregate`) (Vol III).

## Referencias
- Definiciones completas en cada fichero de `Core/`; glosario en [08_GLOSARIO.md](08_GLOSARIO.md).
