# Policy Engine + Policy Repository + Learning Loop

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: III · Estado: ✅ engine / ◐ consumo gated · Código real: `Core/Knowledge/PolicyEngine.cs`, `Policy.cs`, `LearningLoop.cs`

## 1. Objetivo
Fusionar el conocimiento aprendido (políticas) en un `DecisionContext` explicable para un componente,
y evolucionarlo con cada plano nuevo. Es el núcleo previsto por EVOLUCION_IDES_REMANENTE §5.

## 2. Responsabilidades
- `PolicyRepository`: almacenar y servir políticas (por dominio, por antecedente).
- `PolicyEngine`: resolver el `DecisionContext` de un contexto (familia+función).
- `LearningLoop`: incorporar un plano humano → re-minar → repositorio actualizado.
- **NO** genera cotas ni cambia (aún) la salida — el consumo en generación es gated.

## 3. Entradas
`PolicyRepository` (de `PolicyExtractor`) + contexto (`family`, `ComponentFunction`).

## 4. Salidas
`DecisionContext(Family, Function, Decisions[])` — cada `PolicyDecision` cita su política (`PolicyId`).

## 5. Arquitectura
Core puro. `PolicyRepository` (§8) ← `PolicyExtractor` ← `DraftingKnowledgeBase`. `PolicyEngine`
consulta el repositorio; `LearningLoop` reusa el miner.

## 6. Modelo de datos
`DecisionContext`, `PolicyDecision(Aspect, Value, Confidence, PolicyId)`, `Policy` (ver Vol II
`04_PATTERN_MINING`), `PolicyRepository(Policies)`.

## 7. Algoritmo
`PolicyEngine.Resolve`: por dominio (Document, Drafting), por antecedente aplicable a la familia (o
global), elige la política de mayor prioridad (familia sobre global) con confianza ≥ 0,6 → decisión.
`LearningLoop.Incorporate`: añade el plano al dataset, re-mina, extrae políticas; `DescribeChange`
reporta cuántas políticas nuevas / con confianza movida.

## 8. Pseudocódigo
`DecisionContext Resolve(PolicyRepository, family, function)` ·
`(Dataset, Knowledge, Policies) Incorporate(dataset, family, planName, human)`.

## 9. Diagramas
```mermaid
flowchart TD
  KB[DraftingKnowledgeBase] --> PX[PolicyExtractor] --> PR[PolicyRepository]
  PR --> PE[PolicyEngine.Resolve] --> DC[DecisionContext]
  DC -. GATED: consumo en generacion .-> GEN[Document/Drafting/Layout Strategy Engine]
  HUM[Plano humano] --> LL[LearningLoop.Incorporate] --> PR
```

## 10. Interfaces
`PolicyRepository.OfDomain/Resolve` · `PolicyEngine.Resolve` · `LearningLoop.Incorporate/DescribeChange`.

## 11. Ejemplos
`Resolve(repo, "Placa", InterfazMontaje)` → `[Placa/InterfazMontaje] Document:uso-isometrica=iso=no (90%)`.

## 12. Integración
`--minar-decisiones` produce el repositorio (`politicas.json`). El consumo por los Strategy Engines
de decisión (que la generación DECIDA desde el `DecisionContext`) es el pendiente que cierra el círculo.

## 13. Casos límite
Sin política aplicable → `DecisionContext` vacío (Principio 1: no decide «porque sí»).

## 14. Errores
Puro. Ids únicos evitan colisión en el repositorio.

## 15. Métricas
Cada decisión lleva confianza + política de respaldo (explicabilidad). El «Behaviour Learning» mide
si incorporar planos mejora la coincidencia (Behaviour QA).

## 16. Roadmap
- **§I2/V5 (gated a corrida)**: que la GENERACIÓN consuma el `DecisionContext` — cambia la salida del
  generador calibrado.
- **§I4 (volumen)**: Policy Refinement online + mejora sostenida (meses de planos).
- Fusión con Engineering Intent + Semantic/Behaviour QA (Policy Engine pleno §5).

## 17. Referencias
`EVOLUCION_IDES_REMANENTE.md` §5/§7/§8/§10 · HISTORIAL §87ª-quinquies/septies · PENDIENTES §I.
