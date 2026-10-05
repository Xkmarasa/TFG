# Pattern Mining + Policy Extraction

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: II · Estado: ✅ · Código real: `Core/DecisionMining/DraftingPatternMiner.cs`, `Core/Knowledge/Policy.cs`

## 1. Objetivo
Generalizar el dataset de decisiones en PATRONES con evidencia estadística («no memoriza, generaliza»)
y convertirlos en POLÍTICAS consultables.

## 2. Responsabilidades
- Minar patrones de decisión (Selection/View/Importance) y de documento (iso/nº vistas) por ámbito
  Global y Familia, con soporte y confianza mínimos.
- Convertir patrones → políticas (`PolicyExtractor`).

## 3. Entradas
`IReadOnlyList<FamilyDecisionSet>` (familia + nombre de plano + `DraftingDecisionSet`).

## 4. Salidas
`DraftingKnowledgeBase` (patrones) · `PolicyRepository` (políticas) → `politicas.json`.

## 5. Arquitectura
Core puro. `DraftingPatternMiner` (mining) → `DraftingKnowledgeBase` → `PolicyExtractor` → `PolicyRepository`.

## 6. Modelo de datos
`DraftingPattern(Type, Scope, Key, Value, Confidence, Occurrences, Support, Families, Evidence)`.
`Policy(Id, Domain, Context, Conditions, Decision, Probability, Confidence, Priority, Origin,
Evidence, Occurrences, Version, State)`.

## 7. Algoritmo
- **MinePattern**: por antecedente (Key), el valor dominante es patrón si `Support ≥ 8` y
  `Confidence ≥ 0,6`. Evidencia = planos que sostienen el valor.
- Ámbitos: Global (todas las familias) + Family (una familia con soporte).
- **PolicyExtractor**: patrón → política (View→dominio Document, resto→Drafting; prioridad =
  confianza × soporte; excepción = política de baja frecuencia `Provisional`).

## 8. Pseudocódigo
`DraftingKnowledgeBase Mine(dataset, minSupport=8)` · `PolicyRepository FromKnowledgeBase(kb)`.

## 9. Diagramas
```mermaid
flowchart LR
  DS[*.decisions.json] --> M[DraftingPatternMiner] --> KB[DraftingKnowledgeBase]
  KB --> PX[PolicyExtractor] --> PR[PolicyRepository → politicas.json]
```

## 10. Interfaces
`DraftingPatternMiner.Mine` · `PolicyExtractor.FromKnowledgeBase` · `PolicyRepository.OfDomain/Resolve`.

## 11. Ejemplos
«Placas: iso=no (confianza 0,9, 10 planos de evidencia)» → política `View/Familia=Placa/uso-isometrica`.

## 12. Integración
`--minar-decisiones` produce la KB + `politicas.json`. El `PolicyEngine` (Vol III) consulta el repositorio.

## 13. Casos límite
Grupo con soporte < 8 → sin patrón (no especula). Sin nombres de plano → evidencia = familias.

## 14. Errores
Puro. Ids de política únicos (Type:Scope:Familia:Key) para no colisionar.

## 15. Métricas
Confianza y ocurrencias por patrón; la evidencia da trazabilidad (qué planos lo sostienen).

## 16. Roadmap
Reference/Order patterns con datum real (F3a); mining de firmas por familia (F2e); frequent-subgraph
mining de la Assembly Grammar generativa (volumen).

## 17. Referencias
`PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md` Fase 3/4 · `EVOLUCION_IDES_REMANENTE.md` §6/§8 · HISTORIAL §87ª-bis/quinquies/septies.
