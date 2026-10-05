# AUDIT_09 — PKE: ¿fuente de conocimiento o fuente de decisiones?

> El §19 exige que el PKE sea **fuente de conocimiento** y nunca **fuente directa de decisiones**.
> Cualquier bypass `LLM → Policy` es **CRÍTICO**.

## GATE F: **PASS**, con la búsqueda declarada

**Qué se buscó y qué se encontró:**

| Búsqueda | Resultado |
|---|---|
| `Pke…new Policy` / `new Policy…Pke` (bypass directo) | **0 coincidencias** |
| Quién escribe `politicas.json` | `App/Program.cs`, `DraftingPatternMiner`, `DraftingKnowledgeBase`, `EvidenceRepository`, `Policy`, `PolicyConsumption`, `DrawingCreator` — **ningún fichero de `Core/Pke`** |
| `Promote` / `promoción` | 6 apariciones: `Program.cs` (2), `FactMining` (2), `KnowledgeGraph` (1), `PartDimensionPipeline` (1) — la promoción vive en `DecisionMining`, **no en Pke** |

**La frontera E2 se respeta en el código, no solo en el documento**: `FactMiner` se mudó a
`Core/DecisionMining/FactMining.cs` precisamente para que el PKE «no decida, no mine y no promueva», y
la medición confirma que ningún fichero de `Core/Pke` escribe canon.

## La cadena del §19, medida

```
227 ficheros → 176 planos distintos (51 copias fuera)
        ↓  CaseBundle / CaseContext (--pke-bundles, --pke-contexto)
        ↓  LLM = SOLO Claude (analista; ChatGPT por canal MANUAL en conocimiento.md)
   541 HECHOS  ← 541/541 validados materialmente, 661 evidencias verificadas, 0 falsas
        ↓  FactMining (Core/DecisionMining) con umbral DURO
   0 PROMOVIBLES  ·  8 candidatos cerca (candidatos-pke.json)
        ↓  validación + medida (F15)
   0 POLÍTICAS nuevas desde el PKE
```

**El número más sano de toda la auditoría: 0 promovibles.** Con 541 hechos válidos y un umbral duro, el
sistema promovió **cero**. El candidato que encabeza (`cotas-eliminables=repetidas-espejo`, 18/18 =
100 %) se queda fuera por soporte (18 < 20) y **no se bajó el listón para dejarlo entrar**.

## Las tres salvaguardas que protegen el canon

| Salvaguarda | Qué impide | Estado medido |
|---|---|---|
| Umbral duro de promoción | que un patrón con poco soporte entre al canon | 0 promovibles, 8 cerca y **declarados** |
| `KnowledgeValidator.ValidateFacts` | que un hecho sin evidencia material se mine | 541/541, 0 falsas |
| **`--cotejar-conocimiento`** (93ª-octies) | que dos artefactos que miden lo mismo se contradigan en silencio | 17 grupos, 0 discrepancias — **y desde la 94ª corre en el CI** |

El cotejo merece subrayado: nació porque una **legenda posicional mal escrita** (el array `v` del
digest) fabricó conocimiento falso *plausible* durante una sesión entera («la sección es el idioma del
oficio, 88 % en Tolvas» — ese 88 % era la ISO). La auditoría comprobó que ese detector **caza el bug
original**: con el corpus permutado a propósito da 10 discrepancias sobre 17 grupos.

## Riesgos que quedan (ninguno es un bypass)

1. **Causalidad 0 %** — 0 de 541 hechos llevan porqué; el listón para principios es ≥60 %. Bloquea
   CRIT-P. Es materia de análisis (PKE-P2), no de código.
2. **Conocimiento descartado que sigue escrito** — la tabla §⛔ de CONTEXTO lista 10 piezas que ya no
   pueden usarse para decidir, pero **siguen en el HISTORIAL** (correcto: es la bitácora). El riesgo es
   que un lector futuro las tome por vigentes. Mitigación existente: «si un dato de esa tabla aparece
   en cualquier documento, **gana la tabla**». Es una regla, no un mecanismo.
3. **v1 y v2 coexisten** (`ProfessionalKnowledgeExtractor` y `…V2`): sin efecto en el plano, pero
   `AnalysisQuestionSet` v1 solo lo usan los tests. Candidato a retirada.
4. **Knowledge Graph aparcado con motivo** (E4, hasta ≥1.000 casos): `ProfessionalKnowledgeGraphBuilder`
   figura como huérfano en la medición. Aparcado ≠ olvidado, pero conviene que la tabla de huérfanos
   lo diga (F-03).

## Veredicto

**El PKE es la parte del sistema con mejor disciplina epistémica.** No hay bypass, la validación es
material, la promoción es honesta y hasta tiene un detector propio contra el conocimiento falso. El
hueco no está en el mecanismo: está en que **lo extraído no tiene porqué**.
