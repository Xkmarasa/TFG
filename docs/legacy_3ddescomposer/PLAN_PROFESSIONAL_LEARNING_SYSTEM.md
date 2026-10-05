# PLAN — Professional Learning System (PLS): aprender del delineante como núcleo propio

> **Origen**: idea del usuario (2026-07-28, 90ª): «la forma tradicional de entrenar una IA no es
> la adecuada para este proyecto — el sistema ya sabe generar planos; lo que le falta es tomar
> las mismas decisiones que un delineante». Registrado como plan de ejecución y referenciado en
> [PENDIENTES.md](PENDIENTES.md) §🧠. (Este documento fija el mapeo contra lo existente y el
> orden; cada fase se ejecuta con la disciplina de siempre: aditivo, gate por corrida, revert si
> empeora).
>
> ## 📌 ESTADO (2026-08-03, cotejo con PENDIENTES §3/§5.D)
> ✅ **PLS-4a HECHO** (90ª): `CaseLibrary` CBR + patrones de plan desde `*.decisions.json`
> (`--casos`), en suite. ⏳ **PLS-1** (cosecha en volumen — decisión del usuario) · **PLS-4b**
> (`DecisionPredictor`, gated a E2) · **PLS-5b** (`DifferenceMiner` + Learning Loop — necesita
> caudal: soporte mínimo 8/patrón, hoy Estructuras 69 · Tolvas 50; para MOVER conocimiento,
> 50-100+/familia). ⭐ La «batería de planos humanos por DECISIONES» de la FASE 99-100 (extractor
> con orientaciones, fichas, triple cruce de P100) es la vía de entrada moderna a este plan.

## Tesis

No entrenar un LLM/Transformer, no visión artificial para copiar dibujos (cientos de miles de
ejemplos, decisiones inexplicables). En su lugar: **una base de decisiones** — observar miles de
planos profesionales, extraer CÓMO razona el delineante y convertirlo en conocimiento
reutilizable y explicable. El corazón es **Case-Based Reasoning (CBR)**: pieza nueva → recuperar
los N casos más parecidos → extraer cómo fueron acotados → construir el plan de acotación por
precedentes, no solo por reglas.

**Reparto recomendado del próximo año**: 60 % sistema de aprendizaje (recopilación, extracción
de decisiones, biblioteca de casos, métricas) · 20 % análisis geométrico/feature recognition
para ligar geometría↔decisión · 20 % integración del conocimiento en `DocumentPlan`.

---

## Los 5 niveles, mapeados contra el sistema real (2026-07-28)

### Nivel 1 — Corpus del delineante (miles de planos clasificados por proceso)

| Qué pide | Estado real |
|---|---|
| Colección masiva de planos de fabricación (PDF vale) | ◐ **227 .idw medidos** (`calibracion-referencias.csv`, v20260728) + partición F25 (131 fabricación · 68 conjunto/montaje) + 97 fichas FAB (F26) + `Dataset\Fabricacion\{9 procesos}` (estructura creada, 88ª-octies) |
| Clasificación Mecanizado/Soldadura/Chapa/Fundición… | ◐ La señal existe (`ProductSemanticEngine.ManufacturingMethod`, `SemanticVocabularyEngine`, `PartFamilyClassifier`); falta aplicarla EN MASA al corpus |
| Escalar a miles | ✗ **El cuello real es la COSECHA**: crawler DSpace hecho (`--descubrir/--descargar-documentacion`), GrabCAD manual (F14), portales con login (F21), APIs (F22), cosecha real pendiente (F16) |

**Acción PLS-1**: sesión(es) de cosecha + clasificación automática por proceso al ingestar
(staging → `--fuente <corpus>` → carpeta por proceso). Sin código nuevo grande; es VOLUMEN + el
pipeline existente. Gate: licencias/login por sitio (decisión B).

### Nivel 2 — Cada plano convertido en DECISIONES (no en dibujo)

| Qué pide | Estado real |
|---|---|
| «Guardar cómo pensó el delineante» (elige vista X porque…, referencia Y, no usa Z, detalle porque…) | ◐ **`DraftingDecisionExtractor`** (`--decisiones` → `*.decisions.json`: categoría, intención, vista, grupo, orden, importancia, razón, confianza) + `DocumentFingerprint` + `DimensioningDna` + minado a políticas (`politicas-fabricacion.json`, 42) |
| El PORQUÉ causal (porque existen 4 agujeros → frontal) | ✗ Hoy `Reason` viene del clasificador de la COTA; el porqué ligado a la GEOMETRÍA es el Nivel 3 (link cota↔feature, F10/F24) |
| Desde qué referencia mide | ◐ Datum v1 posicional (cara izq/der/inf/sup); el datum REAL geométrico es **F24** (spec lista, tras C2/E7) |
| Decisiones desde PDF | ✗ Solo .idw hoy; el análisis vectorial fino de PDF está bloqueado (F20) |

**Acción PLS-2**: ninguna nueva — este nivel ES la cadena `--decisiones`/`--minar-decisiones` ya
operativa. Su mejora viene de F24 (datum real) y del Nivel 3.

### Nivel 3 — Relacionar decisión con GEOMETRÍA (feature ← cómo/por qué/desde dónde fue acotada)

| Qué pide | Estado real |
|---|---|
| Body → features (taladros, ranuras, chaflanes, roscas, planos, cilindros, patrones) | ✅ **Feature Recognition completo** (82ª-85ª: holes/patterns/functional surfaces/chamfer/fillet/pocket/boss/shaft + `InventorFeatureReader` validado en corrida) |
| **Feature → cómo fue acotada → por qué → desde qué referencia** | ✗ **EL ESLABÓN NUEVO del plan**: cruzar `FeatureSignal`/`Body3D` con `DraftingDecision` — exige el link cota→arista/cara/feature (**F10 GeometryLinkEngine**, mismo cauce COM que F24/F.3a) |

**Acción PLS-3 (la pieza 20 % geometría)**: tanda F24+F10 — ancla de cota → arista/cara del
modelo → feature reconocida → la decisión gana `FeatureRef` («este ⌀18 acota el taladro nº2 del
patrón circular»). Gate: lector COM + corrida propia. **Desbloquea el porqué causal del Nivel 2.**

### Nivel 4 — Aprendizaje por COMPARACIÓN (CBR: memoria, no red neuronal)

| Qué pide | Estado real |
|---|---|
| Pieza nueva → N casos más parecidos → cómo fueron acotados → plan | ◐ Las piezas existen sueltas: `ReferenceLibrary.FindNearest` (similitud ESTRUCTURAL, hoy top-1 para coste), `SimilarityEngine`, `KnowledgeInferenceEngine`, `StrategyLibrary`/`DecisionGraph`/PKG, Virtual Drafter + `DocumentStrategyEngine` (⭐I2) |
| Biblioteca de CASOS (modelo+plano+decisiones+features como unidad) | ✗ Hoy son ficheros paralelos (vector, decisions.json, ficha FAB); falta el CASO formal recuperable |
| Adaptar precedentes al plan de acotación (`DocumentPlan` guiado por casos, no solo reglas) | ✗ Es **E2 pleno** (Document Strategy Engine que DECIDE) con recuperación top-N — el 20 % de integración |

**Acción PLS-4**: (a) `CaseLibrary` — formalizar el caso (puro: agrupa lo ya emitido por plano;
similitud ampliada con features 3D cuando PLS-3 exista); (b) `DecisionPredictor` — top-N casos →
coincidencias → plan de acotación propuesto → `DocumentPlan.Recommendations` primero (aditivo),
decisión real después (gate E2, corrida).

### Nivel 5 — Aprender de las DIFERENCIAS (iterativo)

| Qué pide | Estado real |
|---|---|
| Generar → comparar con el profesional → detectar diferencias | ✅ `--comparar-decisiones` + **Behaviour Score** (80 % · 63/91/87, delta 0 ×3 diagnosticado) + `conocimiento.csv` + `QualityDiagnosisEngine` |
| «En piezas tipo soporte los delineantes eliminan redundantes» → pasa a la base | ◐ El mecanismo existe (`LearningLoop.Incorporate`, D1) pero la GENERALIZACIÓN de una diferencia sistemática a política nueva es hoy manual; el volumen falta (soporte mínimo 8 por patrón) |
| Medición precisa de la diferencia | ◐ **C2/E7 EN CURSO (90ª)**: tipificación real de iso/secciones — el eje Document 63 % medía con señal imprecisa |

**Acción PLS-5**: (a) cerrar C2/E7 (corrida pendiente); (b) `DifferenceMiner` — diferencias
sistemáticas por familia/aspecto entre corrida y corpus → candidatas a política con soporte y
confianza (informativo primero, promoción con medida); (c) volumen (Nivel 1 + meses, D1/D2).

---

## El módulo arquitectónico PLS — mapeo componente a componente

Núcleo independiente del generador cuya única misión es aprender. **La mayoría ya existe
dispersa**; el plan lo CONSOLIDA como sistema con nombre propio, no lo reescribe:

| Módulo PLS | Componente real | Estado |
|---|---|---|
| Plano Collector | Crawler DSpace + staging multi-fuente + F14/F16/F21/F22 | ◐ (cosecha real pendiente) |
| Drawing Parser | `DrawingFeatureReader` (.idw) · `ProfessionalDocMining` (PDF) | ◐ (PDF fino = F20) |
| Feature Extractor | `FeatureExtractor` + `DecisionSignature`/`DocumentFingerprint`/`DimensioningDna` | ✅ |
| Decision Extractor | `DraftingDecisionExtractor` (`--decisiones`) | ✅ v1 |
| Reference Analyzer | `ComputeDatum` v1 → **F24 datum real** | ◐ |
| Manufacturing Intent Learner | `EngineeringIntentEngine` + partición F25 + `ManufacturingMethod` | ◐ |
| Case Library | vector+decisions+ficha por plano → **CASO formal (PLS-4a)** | ✗ |
| Similarity Engine | `SimilarityEngine` + `ReferenceLibrary.FindNearest` (+features 3D tras PLS-3) | ◐ |
| Decision Predictor | `KnowledgeInferenceEngine`/`DocumentStrategyEngine` → **CBR top-N (PLS-4b)** | ✗ |
| Continuous Learning | `LearningLoop` (D1) + **DifferenceMiner (PLS-5b)** | ◐ (volumen) |

## Orden de ejecución propuesto (dependencias reales)

1. **PLS-0** — cerrar C2/E7 (en curso, 90ª): medición precisa del eje Document. GATE: corrida.
2. **PLS-4a** — `CaseLibrary` (puro, aditivo, sin corrida): el caso formal sobre los 131 de
   fabricación. Primer entregable barato del 60 %.
3. **PLS-3** — F24+F10 (cota↔feature, datum real): tanda COM+corrida propia. El eslabón que da
   el «porqué» causal. GATE: lector COM + corrida.
4. **PLS-1** — cosecha en volumen + clasificación por proceso (sesiones; decisiones de
   licencia). En paralelo con todo lo demás.
5. **PLS-4b** — `DecisionPredictor` CBR: primero como recomendación (aditivo), después
   decidiendo en `DocumentPlan` (= E2). GATE: corrida por cada promoción.
6. **PLS-5b** — `DifferenceMiner` + Learning Loop con caudal real. GATE: volumen (D1).

## ANEXO DE EJECUCIÓN

- **PLS-4a `CaseLibrary` v1 — HECHO (90ª, misma sesión)**: `Core/Learning/` nuevo —
  `DrawingCase` (caso formal: `PieceClass` entrada + `AcotationPlan` salida),
  `AcotationPlanReconstructor` (P2 del Profesor) y `CaseLibrary` (`FindSimilar` top-N con
  familia dura + FRONTERA de extensión .ipt/.iam como `proposito_montaje` + contexto relativo;
  `Vote` = mecanismo P6). Puro, testeado (`CaseLibraryTests`), build 0/0 + suite verde (copia
  aislada, Inventor abierto). El CONSUMO en generación sigue gated E2, como manda el plan.
- **Profesor P4 `PlanPatternMiner` v1 — HECHO** (misma sesión): ver anexo de
  [PLAN_PROFESOR_DELINEANTE.md](PLAN_PROFESOR_DELINEANTE.md).
- Pendiente natural siguiente: verbo CLI que construya la biblioteca de casos desde los
  `*.decisions.json` de los 131 de fabricación (aditivo, App) — tras la corrida E7 para no
  mezclar cambios.

## Qué NO se hace (registrado a propósito)

- Entrenar LLM/Transformer/visión artificial para copiar dibujos.
- Números inventados: toda promoción (pesos, umbrales, políticas nuevas) exige medida contra el
  delineante (doctrina D6/D7; el precedente de la 66ª sigue vigente).
- Reescrituras: cada módulo PLS consolida componentes existentes; jamás grandes reescrituras.
