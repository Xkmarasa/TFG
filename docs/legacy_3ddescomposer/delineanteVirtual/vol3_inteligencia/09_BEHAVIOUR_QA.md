# Behaviour QA

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: III · Estado: ✅ (3 ejes) · Código real: `Core/BehaviourQA/`, `Core/Draftsman/DecisionComparator.cs`, `Core/Drafting/DocumentComparator.cs`, `LayoutComparator.cs`

## 1. Objetivo
Medir la calidad por COMPORTAMIENTO, no solo por geometría: ¿el plano generado toma las mismas
decisiones que el delineante? En tres ejes: Document, Drafting y Layout.

## 2. Responsabilidades
- Comparar dos planos (generado vs delineante) por sus firmas.
- Producir un `BehaviourScore` de 3 ejes y evaluar los indicadores de éxito §10.
- **NO** cambia geometría ni score de layout: es medición.

## 3. Entradas
Dos `DraftingDecisionSet` emparejados por nombre (sus firmas: `DecisionSignature`,
`DocumentFingerprint`, `DimensioningDna`).

## 4. Salidas
`BehaviourScore(DocumentPct, DraftingPct, LayoutPct)` + `BehaviourQualityReport` (§10) +
`BehaviourAggregate` (dataset).

## 5. Arquitectura
Core puro. Tres comparadores análogos: `DecisionComparator` (drafting, 5-6 ejes de decisión),
`DocumentComparator` (documento, 7 aspectos), `LayoutComparator` (layout, 6 aspectos del ADN).

## 6. Modelo de datos
`BehaviourScore` (media de ejes disponibles, null≠0) · `DecisionComparison`/`DocumentComparison`/
`LayoutComparison` (coincidencia por aspecto) · `BehaviourAxisResult`/`BehaviourAggregate`.

## 7. Algoritmo
Por aspecto: `PctMatch = 100 − |a−r|` (métricas 0-100), `CountMatch` (recuentos relativos),
`BoolMatch` (iso sí/no). Cada comparador promedia sus aspectos; el `BehaviourScore` promedia los ejes
DISPONIBLES. `BehaviourQualityAnalyzer` evalúa umbrales §10 (sel/ref ≥95, orden/agrup ≥90).

## 8. Pseudocódigo
`BehaviourQualityReport Evaluate(ref, actual)` · `BehaviourAggregate Aggregate(reports)` ·
`{Document,Layout}Comparator.Compare(ref, actual)`.

## 9. Diagramas
```mermaid
flowchart TD
  M[Delineante *.decisions.json] & G[Generado *.decisions.json] --> C{comparar por nombre}
  C --> DR[DecisionComparator → Drafting %]
  C --> DO[DocumentComparator → Document %]
  C --> LA[LayoutComparator → Layout %]
  DR & DO & LA --> BS[BehaviourScore 3 ejes]
```

## 10. Interfaces
`BehaviourQualityAnalyzer.Evaluate/Aggregate` · `DecisionComparator/DocumentComparator/LayoutComparator.Compare`.

## 11. Ejemplos
`--comparar-decisiones <gen> 227_idw` → `Behaviour 92% · Document 97% · Drafting 94% · Layout 89%`.

## 12. Integración
Verbo `--comparar-decisiones` (App). Los scripts `corrida_nocturna.ps1` (2 pasadas por los 227) y
`Corridas-Pendientes.ps1` (bloque Behaviour QA) lo ejecutan y vuelcan `decisiones-coincidencia.csv`.

## 13. Casos límite
Un lado sin firma de documento/layout/semántica → ese eje se OMITE (no cuenta como 0).

## 14. Errores
Puro. Solo compara planos que casan por nombre.

## 15. Métricas
Los indicadores §10 son el criterio de éxito del proyecto. Es la calibración por comportamiento
(EVOLUCION_IDES_REMANENTE §7): mide si generamos como el delineante, no si minimizamos cruces.

## 16. Roadmap
Cerrado en su medición. La ACCIÓN sobre el resultado (Policy Refinement) = §I4 (volumen).

## 17. Referencias
`PLAN_ACCION_...md` Fase 11 · `EVOLUCION_IDES_REMANENTE.md` §9 · HISTORIAL §87ª-bis/ter/sexies.
