# PLAN — ProfessionalKnowledgeExtractor (PKE): Claude como ANALISTA del conocimiento tácito (fase 5 del ciclo)

> **Origen**: idea del usuario (2026-07-29, 91ª). Encaja como **fase 5 del ciclo de planes** de
> [PENDIENTES.md](PENDIENTES.md) §🧠 (tras PLS → Profesor → Alignment → Scores) y CONCRETA la
> decisión B6 («IA híbrida»), que siempre estuvo esperando diseño: aquí lo tiene.
>
> ## 📌 ESTADO (2026-08-03, cotejo con PENDIENTES §3) — **EJECUTADO EN SU MAYOR PARTE (91ª-93ª)**
> ✅ K1-K4 (227/227 → **541 hechos**, 0 promovibles con umbral duro — honesto; candidatos
> persistidos) · ✅ v2+v3 (contexto/consenso/grafo · vistas a 3 niveles · **15 recetas por
> estrato** · tablas D7) · ✅ v4 (E1 niveles · E2 frontera · E3 validador · E5 doctrina causal) ·
> ✅ digests **176 limpios** + minado estratificado (85 patrones) + `--cotejar-conocimiento` en CI.
> ⏳ Pendiente (PENDIENTES §3): **PKE-P2** (re-análisis CAUSAL, gate ≥60 % de porqués — bloquea
> CRIT-P) · **PKE-P5** (consenso manual ChatGPT, del usuario) · **PKE-P6** (promoción F15, falta
> volumen) · **P3b-resto** (soldadura re-medida). ⚠️ Prioridad relativa BAJA durante la FASE 100
> (autoridad de composición) — este plan vuelve cuando el DimensionPlan pida principios.

## Tesis

El proyecto ya no tiene un problema de ingeniería de software — tiene un problema de **captura
de conocimiento tácito** («¿por qué el delineante puso esta cota aquí? ¿por qué esa vista? ¿qué
intentaba comunicar?»). La forma CORRECTA de usar Claude no es «extrae reglas» (saldrían cientos:
redundantes, contradictorias, ingeneralizables) sino como **delineante virtual que ANALIZA**:
preguntas concretas sobre datos completos → **HECHOS con confianza y evidencia** (no reglas) →
la minería DESPUÉS decide qué patrones repetidos y consistentes se promueven. Claude propone
hipótesis; **jamás es fuente de verdad** — una regla entra al motor solo cuando se repite en
decenas de casos (la doctrina MinSupport/D6 que el sistema ya practica).

## Los 5 niveles, mapeados contra lo existente

| Nivel | Qué pide | Estado real |
|---|---|---|
| 1 — Extracción del sistema | geometría, features, vistas, cotas, grammar, semántica, QA, score | ✅ EXISTE entero (es el pipeline) |
| 2 — Paquete multimodal por plano | PDF + IDW + modelo + JSON del sistema, juntos para Claude | ◐ Los JSON existen (`*.decisions.json`, `casos.json`, vector, ficha FAB); FALTA el **empaquetador** (`CaseBundle`: por plano, un bundle autocontenido; los PDF de los 227 se generan de sus .idw) |
| 3 — Preguntas CONCRETAS (análisis, no creatividad) | «¿qué estrategia de acotación sigue?» «¿qué referencias usa primero?» «¿qué cotas sobran?» «¿qué secuencia seguiría?» | ✗ NUEVO: el **catálogo de preguntas** (empezar por las 6 del plan; cada una con su esquema de respuesta JSON forzado) |
| 4 — HECHOS con confianza+evidencia | `{"reference":"left face","confidence":0.97}` — hechos, no reglas | ◐ La ESTRUCTURA existe (`Policy` lleva Evidence/confidence; `EvidenceRepository`); FALTA el tipo `LlmFact` con procedencia `claude` + evidencia citada (qué geometría/cotas la sustentan) — SIEMPRE separado del conocimiento minado determinista |
| 5 — Minería sobre miles de decisiones | «94% de placas con >4 agujeros → cara izquierda»; solo la frecuencia consistente se promueve | ✅ El mecanismo EXISTE (`DraftingPatternMiner`/`PlanPatternMiner`: MinSupport 8, confianza mínima) — se le da una FUENTE nueva (los hechos LLM) con umbral MÁS duro (decenas de casos) |

**La base «Situación → Decisión → Resultado → Calidad»**: es exactamente `CaseLibrary`
(PLS-4a, ya construida: clase→plan) + el eslabón Calidad (las métricas del vector del plano) —
el PKE la ENRIQUECE con el «porqué» inferido, no la sustituye.

## El módulo (compone, no reescribe)

```
ProfessionalKnowledgeExtractor
  ├─ CaseBundleBuilder     (Nivel 2: PDF+JSON del sistema por plano — puro + export PDF)
  ├─ AnalysisQuestionSet   (Nivel 3: catálogo versionado de preguntas + esquemas de respuesta)
  ├─ LlmFactStore          (Nivel 4: hechos con confianza/evidencia/procedencia, JSON aparte)
  ├─ FactMiner             (Nivel 5: el miner existente sobre hechos; umbral decenas)
  └─ PolicyPromoter        (solo patrones frecuentes+consistentes → PolicyState candidata,
                            fuente "ClaudeAnalista" — la RAÍZ jamás se toca sin medida, F15)
```

## Salvaguardas (innegociables, doctrina de la casa)

- Claude = hipótesis. Cada hecho lleva: confianza, evidencia CITADA (geometría/cotas/disposición)
  y frecuencia posterior en los 227. Sin las tres, no entra ni a la minería.
- Promoción a política: solo patrones con **decenas** de casos consistentes (más duro que el
  MinSupport 8 del minado determinista, porque la fuente es más ruidosa) + medida Behaviour
  antes de tocar el canon (protocolo F15 Validated Policies).
- El conocimiento LLM vive en su corpus con fuente propia (patrón multi-fuente ya existente:
  la raíz protegida de corpus externos aplica tal cual).
- Coste/infra: el análisis de 227 planos × N preguntas es consumo de API — **decisión B del
  usuario** (cuenta, modelo, presupuesto) antes de la fase E2 de ejecución.

## Fases de ejecución

1. **K1 — `CaseBundleBuilder` (puro + PDF)**: bundle autocontenido por plano (JSON del sistema
   + ruta PDF/IDW/modelo). Los PDF de los 227 se generan una vez (`DrawingExporter` sobre los
   .idw — sesión COM corta). Sin LLM todavía.
2. **K2 — Catálogo de preguntas + esquemas** (puro): las 6 preguntas del plan como contrato
   versionado (pregunta → esquema JSON de respuesta con confianza+evidencia obligatorias).
3. **K3 — Runner de análisis** (`--extraer-conocimiento <carpeta> [--max N]`): llama a la API
   (Claude) con cada bundle × pregunta → `hechos-llm.json`. GATE: decisión B (API/coste). Piloto
   con 10-15 planos ANTES de los 227 (validar que los hechos citan evidencia real).
4. **K4 — `FactMiner` + promoción**: minería de los hechos (frecuencia/consistencia) →
   candidatas con fuente propia → medición Behaviour → decisión de promoción (F15).
5. **K5 — Escala**: el mismo pipeline sobre 1.000+ planos futuros (la razón de fondo del plan:
   deja de depender de escribir reglas a mano).

**Cuándo**: K1/K2 son puros y baratos — tras cerrar F23 y los discrepantes. K3+ tras la decisión
B de API/coste. El valor del PKE se MULTIPLICA con el Alignment Engine (fase 3 del ciclo): con
cota↔feature, la «evidencia citada» de Claude se puede VERIFICAR contra el modelo — el candado
que convierte hipótesis en conocimiento auditable.

## ANEXO DE EJECUCIÓN

- **K1+K2+K4 HECHOS (91ª, mismo día del registro)** — `Core/Pke/ProfessionalKnowledgeExtractor.cs`:
  `AnalysisQuestionSet` v1 (las 6 preguntas, versionado), `CaseBundle` (inventario multimodal
  con `DataReady`/`MissingPieces`), `LlmFact` con la SALVAGUARDA como contrato del tipo
  (`IsValid`: sin evidencia citada o confianza fuera de rango → rechazado) y `FactMiner`
  (soporte ≥20 «decenas», consistencia ≥75%, inválidos descartados ANTES de contar + auditoría
  `Rejected`). Verbos `--pke-bundles` y `--pke-minar` (sin Inventor). Tests `PkeTests`.
  Build 0/0 + suite verde (copia aislada).
- **K1 EJECUTADO en real**: 227/227 bundles inventariados — TODOS listos en modo SOLO-DATOS,
  0 con PDF (la exportación de los .idw es la sesión COM pendiente) → `bundles-pke.json`.
- **K3 MICRO-PILOTO HECHO** (2 planos reales × 3 preguntas, análisis del propio Claude sobre
  sus decision JSONs): 6 hechos con evidencia citada → `hechos-llm-piloto.json` → `--pke-minar`:
  **6 válidos, 0 rechazados, 0 promovibles** — la salvaguarda funcionando exactamente como el
  plan manda (soporte 2-3 ≪ 20). **Hallazgos del piloto**: (a) el formato de respuesta de
  `estrategia-acotacion` se queda CORTO para piezas triviales — respuesta honesta nueva
  `directa-minima` (3-4 cotas sin cadenas ni baseline; ampliar el catálogo en v2);
  (b) `referencias-principales` da `sin-señal` en placas simples (ReferenceGeometry null) —
  la CONFIRMACIÓN empírica de que el valor del PKE se multiplica con el Alignment Engine.
- **K3 EN VOLUMEN — EN MARCHA con protocolo token-óptimo (91ª-ter, orden del usuario: esta
  cuenta como analista)**: verbo `--pke-digest` (227 planos → 78 KB de digests JSONL, ~20k
  tokens frente a ~2M de los JSON crudos) + análisis por LOTES en formato compacto
  (~30 tokens/plano) + `tools/pke_expand.py` + minería por FAMILIA y **FAMILIA×TIPO** (partición
  F25 integrada: `LlmFact.PlanoType`, doble ámbito en `FactMiner` — el criterio de fabricación
  no se diluye con el de conjunto/montaje). **Estado: lotes 1-2 (líneas 1-96) = ~60 planos
  únicos → 218 hechos válidos** (`227_idw\pke\`; checkpoint minado). Reglas del analista y
  vocabulario canónico: [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md) FRENTE 3 — **continuar en la
  línea 97**.
- **K3 COMPLETADO (92ª)**: lotes 3-5 hechos (líneas 97-227; dups/OldVersions excluidos) →
  **227/227 planos, 541 hechos válidos, 0 rechazados** (`hechos-compact-1..5.txt` →
  `pke_expand` → `hechos-llm.json` → `--pke-minar`). **0 promovibles con el umbral duro —
  honesto**; candidatos cerca: `cotas-eliminables=repetidas-espejo` 18/18 (100%, soporte 18<20),
  `referencias=cara-izquierda` 14/21 (67%<75), `Tolvas×fab estrategia=directa-minima` 26/41
  (63%). Lección: dentro de familia las respuestas se reparten LEGÍTIMAMENTE por tamaño/
  subfamilia — la partición que minará es familia×tipo×algo-más (v2/C2 lo aborda con preguntas
  más pequeñas).
- **v2 INFRAESTRUCTURA HECHA (92ª)** — `Core/Pke/ProfessionalKnowledgeExtractorV2.cs`:
  `CaseContext`+`ContextBuilder` (C1), catálogo v2 55 preguntas/11 grupos con el grupo K
  delta sistema-vs-humano (C2), pasadas C3, `Consensus` C4 (solo ≥2 modelos distintos con la
  misma respuesta canónica; confianza mínima), `AnalysisTrace` C5, `WhyChain` C6,
  `KnowledgeLevel` C7 (Principle SOLO desde minería — `IsValid` lo rechaza como hecho;
  `Principle.FromPattern` único constructor). `LlmFact` ampliado con opcionales (los 541 v1
  siguen válidos). Verbo `--pke-contexto` → `contextos-pke.json` (227 solo-datos; 0 delta-ready:
  **las familias del 227 —por proyecto— no casan con las de calibración —por pieza—; el mapeo
  familia-plano→familia-calibración va vía clasificador E3, pendiente**). Build 0/0 + suite
  verde (4 bloques de tests v2).
- **Miner con DISTRIBUCIONES (92ª)**: `FactMiner.Distributions`/`FactDistribution.NearMiss` —
  `--pke-minar` escribe también `candidatos-pke.json` (los «casi» ≥60%/soporte ≥10, solo
  informativos). Sobre los 541: 8 candidatos, con `repetidas-espejo` 18/18 (100%) en cabeza.
- **v3 IMPLEMENTADO (92ª-bis)**: `Objective`+`ObjectiveVocabulary` (D1), nivel `Hypothesis`
  no-minable (D2, `FactMiner.Hypotheses`), grupos L (objetivo) y M (oficio) → catálogo 65/13
  (D3), **`KnowledgeGraph` + verbo `--pke-grafo`** (D5): grafo real de los 541 → **624 nodos,
  1.315 aristas** (158 planos convergen en 42 decisiones; `grafo-pke.json`). Las rutas
  porque/objetivo se poblarán cuando el análisis corra con el catálogo v2/v3.
- **D6+D7 IMPLEMENTADOS y D6 EJECUTADO (92ª-ter)** — `Core/Pke/ViewSelectionKnowledge.cs` y
  `Core/Pke/TableKnowledge.cs`, verbo **`--pke-vistas`**, digest con `nivel`+`tab`, grupos N y O
  (catálogo 75 preguntas / 15 grupos), lector COM de tablas ampliado (BOM/revisiones/taladros).
  **RESULTADO REAL sobre los 227**: niveles = 131 fabricación · 65 conjunto · 3 montaje ·
  28 sin-señal; **5 recetas de vistas minadas** (ver `recetas-vistas-pke.json` y §6.6 de
  conocimiento.md). El nivel MONTAJE sale casi vacío porque su señal fuerte (globos+tabla)
  exige la re-extracción D7 — pendiente de Inventor libre.
- Pendiente: **re-extraer los 227 con `--decisiones`** (COM) para poblar las tablas D7 y afinar
  el nivel montaje · mapeo de familias para `DeltaReady` (E3) · runner multi-pasada + debate real
  (decisión B: API/coste/2º proveedor) · exportar PDFs (COM) · re-análisis de los 227 con
  contexto v2 enriquecido · K4 promoción F15 cuando haya decenas por (familia, pregunta).

## v2 — Revisión del usuario (2026-07-29, 92ª): más contexto, más pasadas, menos alucinación

> Valoración del usuario sobre v1: arquitectura 10/10, integración 10/10, escalabilidad 10/10,
> riesgo de alucinaciones 7/10, aprovechamiento del LLM 8/10. La v2 ataca los dos últimos.
> **Se mantiene intacto lo esencial**: Claude analista (no genera, no decide), hechos-no-reglas,
> y la minería posterior como único camino a regla.

### C1 — `ContextBuilder` (fase previa al CaseBundle): el analista nunca deduce lo que el sistema ya sabe

Un delineante no trabaja con el plano aislado: ve la pieza, el ensamblaje, los vecinos, la
función, la fabricación y el montaje. El bundle v2 deja de ser «plano» y pasa a ser
**plano + modelo + assembly grammar + features + relaciones + semántica + QA + ficha de
fabricación + árbol del ensamblaje + plan documental generado**, MÁS el estado actual del motor:

- **Cómo dibuja HOY el sistema**: el `*.decisions.json` del plano (las decisiones que el motor
  tomó/leyó) y, cuando exista, el plano GENERADO equivalente — el delta humano-vs-sistema es
  una pregunta de primera clase del catálogo v2 (grupo K).
- **Los knobs vigentes**: el perfil de la familia en `calibracion-perfiles.csv`
  (`layout.*`/`pipeline.*`) — para que la crítica del analista pueda aterrizar en «qué knob
  moverías y por qué», que es la forma en que este sistema convierte conocimiento en conducta.
- **Las métricas**: vector del plano (`*.features.csv`), coste/juez/banco de la corrida — el
  analista opina CONTRA la medida, no en el vacío.

Cuanto más contexto, menos inventa. `CaseContext` (K1-bis, puro) inventaría qué piezas existen
y cuáles faltan, igual que `CaseBundle.MissingPieces()`.

### C2 — Catálogo v2: de 6 preguntas a ~55 pequeñas, en 11 grupos

Cada pregunta devuelve un JSON pequeño (respuesta canónica corta + confianza + evidencia). Eso
estabiliza el análisis y hace minable cada dimensión por separado. Grupos: **A Referencias ·
B Orden/secuencia · C Función · D Fabricación · E Inspección · F Layout · G Normativa (ISO 129)
· H Detalles/secciones · I Vistas · J Errores/omisiones · K Delta sistema-vs-humano** (este
último es la petición explícita del usuario: comparar lo que el motor dibujó/decidiría con lo
que hizo el humano, y proponer el ajuste de knob/métrica correspondiente). El vocabulario
canónico del K3 v1 (SIGUIENTE_SESION FRENTE 3) se conserva como base del grupo A/B/F/I.

### C3 — Multi-pasada: describe → explica → critica → alternativas → ISO → experto

No una pasada única. Seis pasadas por plano (cada una barata, sobre el mismo contexto):
1. **Describe** (observación pura — sin interpretar), 2. **Explica** (por qué está así),
3. **Critica** (qué está mal/sobra/falta), 4. **Alternativas** (cómo lo haría distinto),
5. **ISO** (contraste con ISO 129/oficio), 6. **Experto** (¿qué haría un delineante senior?).
Cada pasada emite hechos con su `Pass` en la traza — la minería puede cruzar pasadas (p.ej.
una crítica que se repite en decenas de planos es un candidato a knob).

### C4 — Debate entre modelos: solo entra el consenso

`Claude → GPT → Claude → GPT`: cada modelo responde el mismo catálogo sobre el mismo contexto y
critica la respuesta del otro. **Solo los hechos donde ambos coinciden** (misma respuesta
canónica) pasan al almacén como `consenso:*`; el resto queda auditado como discrepancia (que
también es señal: las preguntas sistemáticamente discrepantes son ambiguas o mal formuladas).
Reduce alucinaciones de raíz.
**DECISIÓN vigente (92ª, orden del usuario): el analista es SOLO CLAUDE de momento.** El debate
se hace por el **canal MANUAL**: todo el conocimiento extraído se exporta a
[conocimiento.md](conocimiento.md) (copia legible — el conocimiento del sistema sigue intacto
en `227_idw\pke\*.json`), el usuario se lo pasa a su ChatGPT por separado y trae las respuestas;
`Consensus` (ya implementado) admite esas opiniones como segundo modelo. El runner API
automatizado sigue gated a la decisión B.

### C5 — Trazabilidad completa: cada hecho es regenerable

Cada hecho lleva su `AnalysisTrace`: pregunta (id+versión del catálogo) → pasada → modelo →
fragmentos del contexto realmente usados → fecha → coste (tokens) → confianza. Dentro de un
año se puede regenerar el corpus entero con un modelo mejor y comparar.

### C6 — El «porqué» (la pieza más valiosa): `WhyChain`

No guardar solo «referencia = cara izquierda» sino la cadena de motivos:
`es la superficie mecanizada → es la funcional → las demás cotas dependen de ella → reduce
acumulación de tolerancias`. El porqué es lo que diferencia al delineante del algoritmo
geométrico — y es lo que permite GENERALIZAR un patrón a familias nuevas con criterio.

### C7 — Tres niveles de conocimiento: Observation → Inference → Principle

- **Observation**: objetivo, verificable contra el digest/modelo («hay 8 taladros»).
- **Inference**: interpretación con confianza («la referencia probablemente es la cara izq.»).
- **Principle**: SOLO sale de la minería («94% de placas con cara funcional la toman como
  referencia» — soporte ≥20, consistencia ≥75%). Un Principle jamás nace de una respuesta
  única; las tres capas no se mezclan (campo `Level` en el hecho; los Principle viven en
  `patrones-pke.json`/promoción F15, no en el almacén de hechos).

## v3 — Segunda revisión (2026-07-29, 92ª-bis): del «qué hace» al «qué intenta conseguir»

> Diagnóstico de la revisión: el cuello de botella ya no son mejores reglas de acotación, sino
> una **base de conocimiento profesional suficientemente rica para que las reglas EMERJAN de
> los datos**. Cinco adiciones:

### D1 — El OBJETIVO: cada decisión lleva su «para qué»

El documento aprende *qué hace* el delineante pero poco *qué intenta conseguir*. Cada hecho
puede llevar ahora un **`Objective`** (vocabulario canónico corto): `minimizar-tolerancias` ·
`mostrar-operaciones` · `legibilidad` · `identificacion` (plano-plantilla) ·
`reutilizacion-plantilla` · `facilitar-montaje` · `facilitar-inspeccion` · `economia-de-cotas`.
Ejemplos: referencia=cara-izquierda → objetivo=minimizar-tolerancias; detalle → objetivo=
legibilidad (la escala principal no deja leer las cotas). El objetivo es MÁS reutilizable que
la acción: generaliza a familias nuevas. Grupo L nuevo del catálogo (5 preguntas de intención).

### D2 — Cuatro niveles: Observation → Inference → **Hypothesis** → Validated Principle

Claude no SABE por qué el delineante hizo algo — solo lo infiere, y no toda inferencia vale lo
mismo. Nivel nuevo **`Hypothesis`** (especulativa, sin evidencia fuerte): se ALMACENA y audita
pero **no cuenta para la minería** (solo Observation+Inference alimentan patrones; un
Principle solo nace de la minería, como antes). La deriva que esto previene: tratar toda
respuesta del LLM como hecho del mismo rango.

### D3 — Seis dimensiones de OFICIO nuevas (lo difícil de modelar)

**Complejidad** (¿por qué 7 vistas aquí y 1 allí?) · **Densidad** (cotas por dm²) ·
**Legibilidad** (espacio libre) · **Simetría** (¿cuándo decide romperla?) · **Distribución**
(% de cotas fuera de la vista principal) · **Flujo visual** (orden natural de lectura).
Doctrina de reparto: lo COMPUTABLE (densidad, distribución, % área, espacio) se calcula
DETERMINISTA y entra al digest/contexto como Observation sin gastar LLM; lo que exige JUICIO
(por qué esta complejidad, cuándo romper simetría, flujo de lectura) va al catálogo — grupo M
nuevo (5 preguntas).

### D4 — Aprender del CASO COMPLETO (no solo del plano)

La cadena entera: `Modelo CAD → plano humano → decisiones detectadas → resultado → calidad →
por qué → qué habría hecho el sistema → DIFERENCIA`. El último eslabón — **Delta Humano↔Motor**
— es el conocimiento ACCIONABLE: deja de decir «así trabaja un delineante» y dice «aquí es
exactamente donde mi motor aún se comporta distinto». Ya hay cimientos (grupo K, `CaseContext`,
`GeneratedDrawingPath`, la CaseLibrary de PLS-4a); lo que falta: generar con el motor el plano
equivalente de cada uno de los 227 y persistir el delta por plano como hechos de primera clase
(la fase 5 de discrepantes de hoy es el prototipo a 3 proyectos: Behaviour 75% · agrupaciones
32% · orden 50% en el Depósito = deltas accionables reales).

### D5 — KNOWLEDGE GRAPH del criterio del delineante (la evolución recomendada)

No un almacén de respuestas: una representación EXPLÍCITA del razonamiento — nodos
(plano, familia, estrategia, referencia, objetivo, patrón, motivo) y **relaciones tipadas**:
`pertenece-a` · `tiene-estrategia` · `usa-referencia` · `porque` (cadena de motivos) ·
`objetivo` · `genera` (patrón de cotas) · `soportado-por` (evidencia). Con miles de nodos
conectados, las reglas emergen de RUTAS del grafo («las piezas con cara mecanizada → usan esa
cara → porque superficie funcional → objetivo minimizar tolerancias»), no de la intuición.
Módulo `KnowledgeGraph` (puro) + verbo `--pke-grafo` (hechos → grafo JSON); el grafo se
construye DESDE los hechos (los 541 ya alimentan) y crece con WhyChain/Objective.

### D6 — SELECCIÓN DE VISTAS a TRES NIVELES (fabricación · conjunto · montaje)

Orden del usuario (92ª-ter): el extractor debe capturar **qué vistas se han elegido y por qué**
para poder REPLICAR el comportamiento al generar, y eso es a **tres** niveles, no a dos: la
partición F25 vigente mete «conjunto-montaje» en un solo saco y eso DILUYE el criterio — un
plano de conjunto ACOTADO (posiciona con cotas) y uno de despiece/MONTAJE (identifica con
globos y tabla) se dibujan distinto.

- **Clasificador de nivel** con las señales que hay, por orden de fuerza: sufijo del nombre
  (`_Despiece`→montaje, `_Acotado`→conjunto) · extensión del modelo (`.ipt`→fabricación) ·
  cotas en un `.iam` (con cotas→conjunto, sin cotas→montaje). Guarda la SEÑAL usada y su
  confianza; sin extensión de modelo devuelve `sin-senal` — **jamás adivina**. La señal
  definitiva del nivel montaje (globos + tabla de piezas) llega con D7.
- **Receta de vistas** por plano: forma canónica minable (`vista-unica` · `multivista-ortogonal`
  · `principal-mas-iso` · `solo-isometricas` · `principal-mas-seccion` · `multiseccion` ·
  `principal-mas-detalle` · `multidetalle`) + la fórmula replicable `oN+iN+sN+dN` + escala,
  ocupación y cotas medianas.
- **Minería por (familia × nivel)** con el listón determinista de la casa (soporte ≥8) — esto
  NO es conocimiento LLM sino medida sobre los planos del delineante: sale una PRESCRIPCIÓN
  directamente consumible por el generador.
- **Delta de receta humano↔motor** (`ViewRecipeMiner.Delta`): la forma de aterrizar D4 en vistas.
- El **porqué** de cada vista es el grupo N del catálogo (5 preguntas: nivel, razón por vista,
  por qué esa principal, mínimo viable, diferencia entre niveles).

### D7 — TABLAS: aparición, colocación respecto a las figuras e información que detallan

Orden del usuario (92ª-ter): la referencia buena son los 227. Tres cosas por tabla — **qué es**
(BOM/revisiones/taladros/plegados/custom), **dónde está** (zona de la rejilla 3×3 del borde +
si pisa las figuras + si crece sobre el cajetín) y **con qué información está detallada**
(títulos de columna y nº de filas).

- `TableInfo` en el snapshot (tipo + caja + columnas + filas) y **lector COM ampliado**: hasta
  ahora solo se leían las `CustomTables` y solo su caja — las listas de piezas, revisiones y
  taladros eran invisibles.
- `DocumentFingerprint` gana `TableCount`/`TableSignatures` (`partslist@inf-der`)/`TableColumns`/
  `TablesOverlapViews` — **opcionales**, los JSON anteriores no las llevan y se declaran como
  «sin señal» en vez de como cero.
- `TableRecipe` + `TableRecipeMiner` por (familia × nivel) → prescripción con zonas y columnas
  frecuentes. Grupo O del catálogo para el porqué (por qué esa tabla en este nivel, qué falta).

### Fases v2 (ejecutables ya vs gated)

- **V1 (puro, ya)**: tipos v2 (`KnowledgeLevel`, `AnalysisTrace`, `WhyChain`, `Pass`),
  `AnalysisQuestionSetV2` (grupos A-K), `CaseContext`+`ContextBuilder`, consenso
  (`ModelOpinion`/`Consensus`), tests. Compatibilidad total con los 541 hechos v1 (campos
  nuevos opcionales; el miner no cambia de contrato).
- **V2 (gated a decisión B)**: runner multi-pasada + debate real con segundo proveedor;
  piloto 10-15 planos con el contexto ENRIQUECIDO antes de re-analizar los 227.
- **V3**: los Principles minados alimentan la edición de knobs/métricas (grupo K → propuesta
  de knob → corrida A/B → F15). El ciclo completo: conocimiento → conducta → medida.

## v4 — CORRECCIÓN DE RUMBO (2026-07-29, 92ª-sexies): menos capas, fronteras y causalidad

> ✅ **EJECUTADO en la 92ª-octies** (E1+E2+E3+E5; E4 = decisión, no código). Build 0/0 + suite
> verde en copia aislada. Resultados reales sobre los 541 hechos:
> **541/541 aceptados · 661 evidencias verificadas · 0 falsas · los MISMOS 8 candidatos**
> (criterio del P1-bis: el refactor no cambia resultados) y **0% causal / 0% con objetivo**, la
> línea base que la revisión anticipó. Detalle en HISTORIAL §92ª-octies.
>
> ⚠️ **Un falso positivo propio, medido y corregido**: la primera pasada rechazó 7 hechos por
> «evidencia falsa» que era CIERTA — el corpus tiene **36 nombres de plano duplicados** (227
> líneas de digest → 170 nombres) y se comparaba contra el gemelo equivocado. Regla nueva para
> el analista y para cualquier minado: **el PlanoId no es una clave única** (PENDIENTES §D7c).

> Tercera revisión del usuario, y la más importante: **el PKE está empezando a convertirse en un
> microproyecto dentro del proyecto**. Riesgo de sobrearquitectura 7/10 y complejidad conceptual
> 8/10 en su valoración. Estas cinco correcciones son **de obligado cumplimiento** y tienen
> prioridad sobre cualquier funcionalidad nueva del plan; lo que no las respete se poda.

### E1 — Un hecho tiene TRES niveles, no ocho

Habían aparecido ocho conceptos mezclados (Observation · Inference · Hypothesis · Validated
Principle · Consensus · Candidate · Policy · Behaviour). Eso no es mantenible. Se colapsa a:

```
Observation  →  Inference  →  Validated Knowledge
```

Todo lo demás **deja de ser un nivel** y pasa a ser lo que realmente es:

| Concepto | Qué es de verdad | Dónde vive |
|---|---|---|
| `Hypothesis` | un **flag** de una Inference especulativa (`Speculative=true`, no minable) | campo del hecho |
| `Consensus` | **procedencia** (`Source = consenso:m1+m2`) | campo del hecho |
| `Candidate` | **estado de la minería** (distribución que roza el umbral) | `candidatos-pke.json` |
| `Policy` | **estado del canon** (F15) | `politicas.json` |
| `Behaviour` | **medida**, no conocimiento | corrida/banco |

`Validated Knowledge` **jamás nace de un hecho del LLM**: sale del validador + la minería. Por
eso el contrato del tipo debe rechazarlo como hecho, igual que hoy rechaza `Principle`.

### E2 — LA FRONTERA: el PKE extrae; el núcleo valida, mina, promueve y decide

Es la desviación de fondo. Regla nueva, innegociable:

> **El PKE no decide, no mina y no promueve: entrega hechos trazables y se aparta.**
> Ningún módulo de `Core/Pke` puede referenciar políticas, score, banco ni generación.

| Responsabilidad | Dueño | Estado |
|---|---|---|
| Contexto del caso, catálogo de preguntas, pasadas, hechos con evidencia/traza/porqué, consenso, digests, expansor | **PKE** (`Core/Pke`) | correcto donde está |
| **Validar** hechos antes de minar | **NÚCLEO** — `Core/Knowledge/KnowledgeValidator` (ya existe: audita políticas con 5 preguntas) | E3: extenderlo a hechos |
| **Minar** frecuencias/consistencia/distribuciones | **NÚCLEO** — `Core/DecisionMining` | mover `FactMiner`+`FactDistribution` desde `Core/Pke` |
| **Promover** a política y **medir** | **NÚCLEO** — PolicyExtractor/PolicyEngine + F15 + Behaviour | ya está |

Refactor concreto (sin cambio funcional): `FactMiner`/`FactPattern`/`FactDistribution` →
`Core/DecisionMining/FactMining.cs`; `Principle` desaparece (lo sustituye el patrón minado).
El PKE se queda en: contexto · preguntas · hechos · consenso · trazabilidad · digest.

### E3 — Knowledge Validator DE HECHOS (en el núcleo, reutilizando el que existe)

La pieza que pedía la revisión. **No se crea un módulo nuevo**: se extiende
`Core/Knowledge/KnowledgeValidator` con `ValidateFacts(...)`, mismo estilo (puro, no borra nada:
clasifica y explica). Cuatro comprobaciones automáticas **antes** de la minería:

1. **Geometría**: cada evidencia citada existe de verdad en el digest/`decisions.json` del plano
   (si el hecho cita `L294:C`, esa cota existe y es crítica). Mata la evidencia inventada.
2. **Semántica**: la respuesta no contradice lo que el sistema ya sabe (no vale `sin-cotas` en un
   plano con `n>0`, ni `usa-seccion` donde `SectionCount=0`).
3. **Normativa (ISO/QA)**: no contradice las reglas de la casa ni las incidencias del QA.
4. **Coherencia**: no choca con hechos ya aceptados del mismo plano ni con la misma pregunta.

Veredicto por hecho (`Aceptado | Provisional | Rechazado`) y **solo los aceptados entran a
minar**. Con esto la salvaguarda deja de ser solo formal («¿trae evidencia?») y pasa a ser
material («¿la evidencia es CIERTA?»).

### E4 — El Knowledge Graph queda APARCADO hasta tener volumen

Se acepta la objeción: **modelar conocimiento que aún no es estable cristaliza errores**. El
grafo está construido y testeado, pero queda **congelado**: no alimenta decisiones, no se
documenta como activo y no se amplía. **Disparador explícito para retomarlo** (los tres a la vez):

- ≥1.000 casos analizados · ≥10.000 hechos válidos · ≥1 patrón promovido CON medida.

Hasta entonces, la relación causal se guarda en el propio hecho (`WhyChain`), que es suficiente
para minar y no obliga a mantener un modelo aparte.

### E5 — CAUSALIDAD antes que etiquetas (la incoherencia señalada)

La crítica es correcta y los números la confirman: **de los 541 hechos, 0 llevan cadena causal**.
Se ha clasificado mucho y explicado poco. Correcciones:

- Una **Inference sin `WhyChain` es un hecho de segunda**: se admite, pero cuenta aparte.
- **Métrica de salud del corpus** (nueva, se publica en `--pke-minar`): `% de hechos con cadena
  causal` y `% con objetivo`. Hoy: **0% y 0%**. Objetivo del próximo análisis: **≥60%**.
- El catálogo se **reordena por prioridad**: primero lo que produce CAUSAS (grupo L objetivo,
  N2/N3 por qué cada vista, M1 por qué esta complejidad, `a3/a5` por qué esa referencia); las
  preguntas de clasificación pasan a ser el soporte de evidencia, no el fin.
- Regla del analista: **la respuesta canónica es el índice; el porqué es el contenido**.

### Lo que NO se toca (confirmado por la revisión)

«El conocimiento no vive en Claude»: hechos con procedencia y trazabilidad, umbral duro,
promoción solo con medida. Mañana se sustituye el modelo y el sistema es el mismo.

## 🚩 HOJA DE RUTA — siguientes pasos TRAS la ejecución del 29-07 (para otra sesión)

> Escrito para que otra sesión lo ejecute sin arqueología. Cada paso: **precondición ·
> comando exacto · criterio de aceptación · qué documentar**. El orden importa: P0 y P1
> dependen de la ejecución lanzada el 29-07 a las 10:33 (canario F23 + re-extracción D7).
> Estado del árbol: build 0/0 + suite verde EN MAIN; **todo sin commitear desde `5e8efa6`**.

### P0 — Recoger la ejecución lanzada (canario F23 + re-extracción D7)

- **Precondición**: existe `scratchpad\canario\FIN.marker` (o al menos `FIN_CANARIO.marker`).
- **Comando**: leer `scratchpad\canario\canario.log` (líneas `CANARIO 14142`, `INKJET`, `D7:`).
- **Criterio de aceptación y decisión**:
  - `CANARIO 14142: IDENTICO` **e** `INKJET: TERMINO exit 0` → **F23 validado**: reactivar el
    Inkjet en el bloque de stress de `tools/Corridas-Pendientes.ps1`, cerrar la fila F23 de
    PENDIENTES y actualizar la entrada de INVENTOR_BUGS («stack overflow» → resuelto, con fecha).
  - `CANARIO 14142: N DIFERENCIA(S)` → **NO commitear el F23**: los ficheros que difieren están
    listados en el log; el sospechoso es el orden de apilado de hijos o el post-orden del
    `CloseItem` en `AssemblyReader.ReadOccurrenceRecursive`.
  - `INKJET: SIGUE CAYENDO` → el fix no vale; reabrir F23 con el log del paso.
- **Documentar en**: HISTORIAL (tanda nueva), PENDIENTES (F23), INVENTOR_BUGS.

### P1 — Explotar la re-extracción D7 (tablas reales + nivel «montaje»)

- **Precondición**: P0 con la re-extracción terminada y `227_idw_decisions_pre_D7_backup` con
  ≥200 ficheros (si el backup falló, el script NO re-extrajo: hacerlo a mano con backup).
- **Comandos** (sin Inventor; el script ya lanzó los dos primeros):

```bash
dotnet src/App/bin/Debug/net8.0-windows/App.dll --pke-vistas "C:/Users/jordinana/Desktop/Camarasa/227_idw" --modelos "C:/Users/jordinana/Desktop/Camarasa/proyectos3d"
```

```bash
python tools/pke_nivel.py "C:/Users/jordinana/Desktop/Camarasa/227_idw/digests-pke.jsonl" "C:/Users/jordinana/Desktop/Camarasa/227_idw/pke/hechos-llm.json" "C:/Users/jordinana/Desktop/Camarasa/227_idw/pke/hechos-llm-nivel.json"
```

- **Criterio**: las recetas de tablas dejan de decir «sin señal» (aparecen `partslist@<zona>` y
  columnas reales) **y** el reparto de niveles mueve planos de `conjunto` a `montaje`.
- **Ojo**: `--pke-minar` escribe sus salidas en la carpeta del fichero de entrada — tras minar
  la variante por nivel, **volver a minar `hechos-llm.json`** para dejar los artefactos canónicos.
- **Documentar en**: conocimiento.md §6.6-bis y §6.7 (sustituir el «pendiente» por los datos).

### P1-bis — ⭐ REFACTOR DE RUMBO v4 (E1+E2+E3): hacerlo ANTES de re-analizar

Es el paso que evita que el PKE siga creciendo en la dirección equivocada. **Precondición**:
el canario terminado (no se puede recompilar main mientras corre). Trabajo, todo puro:

1. **E1 — niveles a tres**: `KnowledgeLevel { Observation, Inference, Validated }`;
   `Hypothesis` → campo `Speculative` (bool) de la Inference; `LlmFact.IsValid` rechaza
   `Validated` (el conocimiento validado no es un hecho del LLM); `Principle` se elimina (lo
   sustituye el patrón minado). Actualizar `FactMiner` (excluye `Speculative`) y los tests.
2. **E2 — frontera**: mover `FactMiner`/`FactPattern`/`FactDistribution` de `Core/Pke` a
   `Core/DecisionMining/FactMining.cs` (sin cambio funcional) y comprobar que **ningún** fichero
   de `Core/Pke` referencia políticas/score/generación.
3. **E3 — validador de hechos**: `KnowledgeValidator.ValidateFacts(hechos, digests)` con las
   cuatro comprobaciones (geometría · semántica · normativa · coherencia) y veredicto por hecho;
   `--pke-minar` pasa a minar **solo los aceptados** e imprime el recuento por veredicto.
4. **E5 — métrica de salud**: `--pke-minar` publica `% con cadena causal` y `% con objetivo`.
- **Criterio de aceptación**: build 0/0 + suite verde; `--pke-minar` sobre los 541 da los mismos
  8 candidatos (el refactor no cambia resultados) y reporta 0% causal (la línea base honesta).
- **Documentar**: ARQUITECTURA §15 (mover la tabla de responsabilidades), historial y §v4.

### P2 — Re-analizar los 227 con el catálogo v2/v3 (el trabajo de analista)

Es el paso que convierte la infraestructura nueva en conocimiento. **Prioridad: grupos N
(vistas por nivel) y O (tablas)** — son los que alimentan directamente al generador; después
L (objetivo) y M (oficio).

- **Entrada**: `227_idw\digests-pke.jsonl` (ya trae `nivel`, `nivelSenal` y `tab`).
- **Reglas del analista**: las de siempre (saltar OldVersions `.00NN` y repeticiones del mismo
  id; vocabulario canónico; rationale ≤12 palabras; evidencia citando campos del digest).
- **Formato compacto AMPLIADO** (`tools/pke_expand.py` ya lo soporta, probado):
  `id|fam|nivel|q=answer~conf~rationale~ev1;ev2[~obj:<objetivo>][~lvl:<observation|hypothesis>][~why:m1>m2]`
  — los ids del catálogo v2 (`n1-…`, `o2-…`) marcan solos `pke-v2`; los alias cortos v1 siguen valiendo.
- **Cadena**: `pke_expand.py` → `--pke-minar` → `--pke-grafo`.
- **Criterio (v4/E5)**: **≥60% de los hechos nuevos con cadena causal (`why`) y objetivo (`obj`)**
  — hoy es 0%, y esa es la desviación que corrige la revisión: clasificar no es entender.
  Vigilar además si algún candidato cruza soporte ≥20 y consistencia ≥75%.
- **El grafo NO se toca** (v4/E4: aparcado hasta ≥1.000 casos, ≥10.000 hechos y ≥1 patrón
  promovido con medida).

### P3 — Mapeo de familias (E3) para desbloquear el grupo K

Las familias del 227 son por PROYECTO (Estructuras/Tolvas/Depósitos) y las de calibración por
PIEZA (Chapa/Eje/Estructura/Placa/Soporte): por eso `--pke-contexto` da **0 delta-ready**. Hay
que mapear vía el clasificador E3 (no con un hack singular/plural). Desbloquea `DeltaReady` y
con él las 5 preguntas del grupo K (delta sistema-vs-humano → knob concreto).

### P4 — D9: el cambio de generación que el conocimiento ya está pidiendo

El consumo da delta 0 ×7 porque el gate no llega: `EffectiveSections` solo abre el planner de
perfiles con oclusión y un conjunto no tiene ninguno; y **ningún knob expresa «acota el
conjunto»** (46 cotas del humano vs 0 del motor). Trabajo: llevar las secciones a la vista
GENERAL del conjunto + modo «conjunto acotado». **Tanda propia con corrida A/B y protocolo F15**
(jamás adoptar sin medida). Es la palanca con más recorrido medido hoy.

### P5 — Consenso con el segundo analista (canal manual)

Pasar [conocimiento.md](conocimiento.md) a ChatGPT con el protocolo de su §1, traer las
respuestas y quedarse **solo con lo coincidente** (`Consensus.ToConsensusFact` → fuente
`consenso:claude+gpt`, confianza = la mínima). Las discrepancias se auditan: una pregunta
sistemáticamente discrepante está mal formulada.

### P6 — Promoción (F15), cuando toque

Vigilar `candidatos-pke.json`: el más cerca es `Estructuras cotas-eliminables = repetidas-espejo`
**18/18 al 100%** — le faltan 2 casos de soporte. Cuando cruce: candidata con fuente propia →
medición Behaviour → decisión de promoción. **Jamás sin medida.**

### Cabos sueltos menores (cualquier sesión, sin dependencias)

- **D8**: validar los verbos en `Program.cs` (un `--verbo` desconocido cae al modo por defecto y
  **abre Inventor**; debería ser exit 2). Ver INVENTOR_BUGS §BUGS PROPIOS.
- Exportar los PDF de los 227 (sesión COM) → completa el bundle multimodal del PKE.
- Runner multi-pasada + debate automático: sigue **gated a la decisión B** (API/coste/2º
  proveedor). Mientras tanto, el canal manual de P5 cubre la función.

## Qué NO se hace

- «Claude, extrae reglas» a pelo (el anti-patrón que el propio plan descarta).
- Promover nada al canon por sugerencia única del LLM, sin frecuencia ni medida.
- Un motor nuevo que duplique el miner/las políticas: el PKE es una FUENTE más del sistema
  multi-fuente existente.
