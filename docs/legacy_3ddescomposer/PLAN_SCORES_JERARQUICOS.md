# PLAN — Scores jerárquicos separados: Normativa filtra, Fabricación gatea, Delineante elige, Layout organiza

> **Origen**: idea del usuario (2026-07-28, 90ª, cuarta entrega). Referenciado en
> [PENDIENTES.md](PENDIENTES.md) §🧠 (fase 4 del ciclo de planes) con el análisis de CUÁNDO
> conviene cada fase.
>
> **Estado (93ª-septies): J1 ✅ HECHO · J2 ✅ HECHO Y ENCENDIDO · J3/J4/J5 vivos, sin ejecutar.**
>
> ## 📌 ACTUALIZACIÓN (2026-08-03): J3 sigue bloqueado por ALIGN-A2; J4/J5 gated (E2 + PLS-4b).
> El esquema de jueces se COMPLETÓ por otra vía en la 98ª: **gate R1 de Behaviour armado en los
> 3 proyectos** (no-regresión Document/Layout, tolerancia 1; primer disparo real: taladros) — la
> pieza «el delineante elige» ya gatea de facto. Y la FASE 100 añadió el diagnóstico por CAPA
> (`diagnostico_capa`) — germen del veredicto jerárquico que J5 pedía.
> El gate normativo duro está ACTIVO (`QualityBaseline.EnforceNormativeGate = true`) con su medida:
> 0 de 25 planos con violaciones en la corrida de referencia ⇒ banco verde con el gate ON y con el
> gate OFF (A/B). Detalle en el ANEXO DE EJECUCIÓN.

## Tesis

No mezclar en un único valor cosas que responden preguntas DISTINTAS:

| Score | Pregunta | ¿Aprende? | ¿Debe fallar si es bajo? |
|---|---|---|---|
| **NormativeScore** (hard) | ¿Es correcto? (cumple/no cumple + LISTA de violaciones, no un %) | No | SÍ — filtra |
| **ManufacturingScore** | ¿Se puede fabricar e inspeccionar? | Parcialmente | SÍ — penaliza mucho |
| **ProfessionalSimilarityScore** | ¿Lo habría hecho así un delineante? | SÍ (dataset) | No |
| **LayoutScore** | ¿Se lee bien? (legibilidad, distribución) | Sí | No |

**Prohibido el promedio ponderado** (`0.2·ISO + 0.8·Delineante` aprueba un plano con ISO 60):
la decisión es **JERÁRQUICA** — normativa filtra → fabricación gatea → entre las válidas gana
la más parecida al delineante → el layout SOLO organiza la mejor decisión. Ventaja para el
aprendizaje: el estilo puede evolucionar sin poner en riesgo el cumplimiento (desacoplados).

## Mapeo honesto contra el sistema (lo sorprendente: la ESTRUCTURA ya existe)

- **El armazón multinivel YA está construido**: `QualityMetricsModel`/`QualityMetricCollector`
  (86ª-quater) — resultado multinivel por plano, catálogo declarativo, **hard-gate-evaluator SIN
  gates activos** (esperaba su doctrina: ES ESTA), artefactos `.quality.json`. Este plan no crea
  el sistema de scores: lo ORGANIZA en los 4 ejes y ENCIENDE la jerarquía.
- **NormativeScore**: los checks ya existen dispersos en el score único — duplicados,
  redundancia (cadena cerrada ISO 129 = `RedundancyAdvisor`), consistencia geométrica,
  fuera-de-hoja, `DraftingStandards` (ISO 3098/129-1/5455, declarativo sin consumo E8).
  Trabajo = RECLASIFICARLOS como violaciones enumeradas (formato lista, como pide el plan).
- **ManufacturingScore — «el gran olvidado»**: señal parcial dispersa: `EngineeringIntent`
  (críticas/inspección/montaje), `FunctionalQualityRules` (`fun-*`: roscados sin cota de rosca),
  cobertura de agujeros/radios/envolvente/uniones (QA), `DatumSelectionEngine` (¿referencias
  fabricables?), tags de tolerancia. Falta el AGREGADOR con la pregunta correcta («¿permite
  inspección?») y su calibración (números = D6, solo con medida).
- **ProfessionalSimilarityScore**: ya existe por tres vías — coste `SimilarityEngine` (227),
  Behaviour Score (80/63/91/87) y ahora `CaseLibrary` (caso 487 → coincidencia 93% por aspecto
  = exactamente `CaseLibrary.Vote` + `--comparar-decisiones`). Es el eje que APRENDE.
- **LayoutScore**: el score actual ES mayormente layout (solapes/cruces/leaders) — se queda como
  último nivel, ya calibrado contra el banco.
- **El árbol de decisión (50 planes → filtros → 3 → layout)**: el `DocumentationStrategyOptimizer`
  (DSO, variantes A/B/C con `StrategyScore`) es el embrión; escalarlo a N con filtros
  jerárquicos es el territorio E2/E5 y cambia el papel del optimizador («ya no arregla malas
  decisiones — organiza la mejor encontrada») → coincide con pla_sematica F5 (Layout solo
  organiza), que siempre estuvo gated a corrida.

## Fases y CUÁNDO conviene cada una (lo pedido)

1. **J1 — Desglose en 4 ejes, INFORMATIVO (aditivo)**: clasificar cada check/issue existente en
   su eje y emitir `NormativeViolations` (lista) + los 4 scores en `.quality.json`/Estadísticas,
   SIN tocar el score oficial ni el banco. **Cuándo: tras cerrar el ciclo E7** (banco nuevo
   asentado; es puro+aditivo, no exige corrida de comportamiento — solo no ensuciar el análisis
   E7 en curso).
2. **J2 — Hard-gate NORMATIVO en el banco**: violación normativa = fallo, por encima del score
   («la normativa no compite con el estilo: filtra»). Enciende el hard-gate-evaluator dormido.
   **Cuándo: tras J1 + una corrida que confirme 0 violaciones en el banco vigente** (si el banco
   actual las tuviera, primero decidir si son deuda o falsos positivos — no gatear a ciegas).
3. **J3 — ManufacturingScore v1**: agregador sobre la señal existente (cobertura funcional,
   datums, inspección); informativo primero, gate «penaliza mucho» tras medirlo. **Cuándo: tras
   el Alignment Engine A2** (la cobertura por FEATURE — «¿el agujero 5 es inspeccionable?» —
   es su señal buena; antes solo habría proxies).
4. **J4 — Selección jerárquica en el DSO**: los 4 filtros en cascada sobre las variantes del
   plan (normativa descarta → fabricación descarta → similitud elige → layout organiza).
   **Cuándo: con E2/PLS-4b** (consumo CBR) — es la misma corrida de reestructura del planner.
5. **J5 — Árbol de N planes**: generar decenas de planes candidatos y filtrar en cascada.
   **Cuándo: tras J4 medido** (es su generalización; coste de cómputo por plano a medir).

### ✅ J2-bis — EL BEHAVIOUR AL GATE: **HECHO Y VALIDADO (94ª)**

`Core/Quality/BehaviourBaseline.cs` (Core puro, 71º bloque de la suite) + `banco-behaviour.csv` +
cableado en `--comparar-decisiones` + flag `EnforceBehaviourGate = true`. **Gatean Document y Layout**
(los dos que regresaron en las A/B; `Drafting` SUBIÓ en una de ellas y no cuenta), tolerancia 1 punto,
exit **3**. Criterio cumplido **sin gastar una corrida**: acepta la referencia `20260730_102224` y
**rechaza** `20260730_122449` y `20260730_142851`, las dos A/B que el banco habría aprobado.
⚠️ No corre en `CI.ps1` (necesita `.decisions.json` + corpus): protege el **protocolo de A/B**.

<details><summary>Diseño y evidencia (histórico)</summary>

### ⭐ J2-bis — EL BEHAVIOUR AL GATE (nace de la AUDITORÍA de la 94ª; es el **R1** del plan de la 95ª)

**Por qué entra en ESTE plan**: la tesis de arriba dice que la normativa **filtra** y el delineante
**elige**. Hoy el gate hace lo primero (J2 activo) y **no hace nada de lo segundo**: el banco decide por
score, errores/warnings y violaciones normativas, y el **Behaviour es explícitamente informativo**. Es
decir, el eje «el delineante elige» **no gatea nada**.

**La evidencia que lo convierte en trabajo y no en teoría** (AUDIT_12 §F-01, `SCORE CONTAMINATION`): dos
A/B medidas subieron el score y **alejaron** del delineante, y el gate las habría aprobado —

| A/B | Score | Behaviour | ¿La caza el gate de hoy? |
|---|---|---|---|
| `EnableRecipeBudget` (93ª-septies) | 96,0 → 96,2 | **83 → 80** | **no** |
| `EnableMinimalViewStart`/E9 (94ª) | 96,05 → **96,45** | **83 → 76** · Document 77→72 · Layout 88→**73** | **no** |

Las dos se revirtieron por **lectura HUMANA**. Causa raíz medida: el motor hace DE MENOS que el
delineante (3,5 cotas vs 8,3) ⇒ **quitar información sube el score**.

**Diseño**: `Behaviour.Document` y `Behaviour.Layout` al gate como **NO-REGRESIÓN** contra su línea base
(exactamente el patrón con que J2 metió las violaciones normativas), tolerancia declarada — arrancar en
−1 punto, que es el ruido conocido tras el arreglo del eje `semántica`. Flag propio **OFF** y su A/B: la
disciplina de la casa se aplica también a los jueces.

⛔ **Lo que NO se hace**: convertir el Behaviour en objetivo a maximizar. Sería el error simétrico —el
corpus mezcla estilos, épocas y delineantes—. Solo **impedir que una mejora de score compre una regresión
de estilo**.

**Cuándo**: **ya**; no depende de J3/J4/J5 y **los protege a todos**. **Criterio de aceptación sin gastar
una corrida** (los datos están en `output/`): debe **RECHAZAR** `20260730_122449` y `20260730_142851`, y
**ACEPTAR** `20260730_102224` y `20260730_144641`.

</details>

## ANEXO DE EJECUCIÓN

- **J1 HECHO (90ª, misma sesión que el registro)** — se pudo adelantar porque es aditivo puro y
  no entra en binarios hasta el próximo build de main (post-corrida E7):
  - `Core/Quality/HierarchicalScores.cs`: `HierarchicalScoreEngine` — clasificación de las
    categorías REALES del QA en los 3 ejes (duplicados/redundancia/consistencia/fuera-de-hoja/
    tabla-colocacion → Normativa · cobertura/cobertura-union/acotacion-general/fun-*/sem-* →
    Fabricación · resto y lo DESCONOCIDO → Layout, conservador: lo no clasificado jamás filtra),
    `NormativeViolations` como LISTA y veredicto jerárquico (DESCARTAR/PENALIZAR/VÁLIDO).
    Las Info nunca cuentan.
  - Cableado ADITIVO en `PartDrawingBuilder` (tras `QualityDiagnosisEngine.ApplyTo`, QA ya
    completo): Estadísticas `score_normativo`/`score_fabricacion`/`score_layout` (calculados
    con el **Rescore OFICIAL por eje** — misma tabla de penalizaciones, cero números nuevos,
    D6), `veredicto_jerarquico` y `violaciones_normativas`. Score oficial y banco INTACTOS.
  - Tests `HierarchicalScoresTests`; build 0/0 + suite verde (copia aislada).
- **J2 HECHO Y ENCENDIDO (93ª-septies)** — el gate normativo duro está ACTIVO:
  - `QualityBaseline.EnforceNormativeGate = true`: una `violaciones_normativas` es REGRESIÓN por
    encima del score («Normativa FILTRA»; nunca se compensa con promedio).
  - La condición que el plan exigía se COMPROBÓ antes de encenderlo: **0 de 25 planos con
    violaciones** en `20260730_101244` y en `20260730_094107` ⇒ `--banco` **exit 0 con el gate OFF
    y con el gate ON**; CI formal completa en verde. Fuera del banco el gate sí tiene trabajo
    (Depósito `20260730_095028`: 1 `[duplicados]` + 1 `[fuera-de-hoja]`, ambas CORREGIBLES — que es
    exactamente lo que debe ver). REVERT: `false`.
  - Su primer detector normativo activo es Geom-hoja (`EnforceGeometryInsideSheet`, adoptado en la
    93ª-sexies); sin él el gate habría sido vacuo, que es por lo que esperó.
- Pendientes: **J3** (Manufacturing pleno, tras Alignment A2) · **J4/J5** (selección jerárquica en
  el DSO y árbol de candidatos).

## Reglas

- El score OFICIAL del banco no cambia hasta J2 (y J2 = decisión de banco con corrida propia,
  `--banco-crear` si procede). Compatibilidad total mientras tanto.
- Números nuevos (pesos de Manufacturing, umbrales) = D6: solo con medida contra el delineante.
- Ningún promedio entre ejes, nunca — la jerarquía es el contrato.
