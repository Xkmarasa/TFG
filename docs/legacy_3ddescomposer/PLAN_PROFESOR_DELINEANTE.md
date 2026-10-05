# PLAN — «El Profesor»: aprender como aprende un delineante junior (fase 2 del PLS)

> **Origen**: idea del usuario (2026-07-28, 90ª, segunda entrega). **Se ejecuta DESPUÉS de**
> [PLAN_PROFESSIONAL_LEARNING_SYSTEM.md](PLAN_PROFESSIONAL_LEARNING_SYSTEM.md) (PLS): el PLS
> construye la infraestructura (corpus, casos, link geometría↔decisión); este plan define el
> PROCESO DE APRENDIZAJE que corre encima. Referenciado en [PENDIENTES.md](PENDIENTES.md) §🧠.
>
> ## 📌 ESTADO (2026-08-03, cotejo con PENDIENTES §3)
> ✅ **P1·P2·P4·P6 HECHOS** (90ª, en suite junto a PLS-4a). ⏳ **P5 `ExceptionMiner`** (la joya
> causal — bloqueada por ALIGN-A2 + volumen) · **P7** (`DifferenceMiner`→LearningLoop — volumen).
> ⭐ La pregunta del Profesor («¿por qué el humano rompió aquí su propia regla?») reaparece en la
> FASE 100 como el criterio de las fichas de canarios (§7: «antes de colocar nada habría…»).

## Tesis

Un delineante junior no memoriza 10.000 reglas: ve cientos de planos e interioriza patrones
(«las bridas siempre desde este eje», «los soportes nunca en cadena»). Tras 2.000 planos ya no
piensa — reconoce. La frase que gobierna este plan:

> **No entrenar al sistema para copiar planos. Entrenarlo para RECONSTRUIR el razonamiento que
> llevó al delineante a dibujar ese plano.**

Hoy el sistema aprende `plano → score → ajustar pesos` (calibración). El Profesor añade la vía
`plano → entender las decisiones → entender el motivo → generalizar → crear conocimiento`.

---

## Los 7 pasos, mapeados contra el sistema real

### Paso 1 — Convertir cada pieza en una «clase» (ficha completa antes de comparar cotas)

Familia · proceso · material · bounding box · features (agujeros/ranuras/chaflanes/rebajes/
radios) · simetría · patrón · complejidad.

- ✅ Casi todo EXISTE disperso: `PartFamilyClassifier`, `ProductSemanticEngine`
  (proceso), `PartSignature` (material+medidas), `FeatureSignal` (features 3D reales),
  `SemanticVocabularyEngine`, fichas FAB (F26).
- ✗ Falta: **consolidarlo en la FICHA DE CLASE del caso** (es la mitad «ENTRADA» del
  `CaseLibrary` de PLS-4a) · simetría (F2 pendiente del lector) · «complejidad» como escala
  definida (derivable: nº features + uniones).

### Paso 2 — Extraer el «plan de acotación» mental (no las cotas)

Vista principal → referencia principal/secundaria → qué vistas usa Y CUÁLES NO → detalle
sí/no → sección sí/no → cómo acota agujeros/roscas/ranuras → la longitud total al final.

- ◐ Parcial: `DocumentFingerprint` (vistas/iso/secciones — PRECISO desde C2/E7),
  `DraftingDecisionExtractor` (categoría/orden/grupos/datum v1 posicional),
  `DimensioningDna` (cadenas/baseline/direcciones), `DimensionStrategyMiner`.
- ✗ Falta: **`AcotationPlanReconstructor`** — el objeto PLAN reconstruido por plano del
  delineante (jerarquía de referencias real ← F24 datum; «no usa lateral» = señal NEGATIVA,
  hoy no se registra; orden de intención, no solo de lectura). Es la mitad «SALIDA» del caso.

### Paso 3 — Crear el CASO (entrada: clase · salida: plan)

= **PLS-4a `CaseLibrary`** con las dos mitades de los pasos 1-2. Miles de casos = la biblioteca.
Sin trabajo nuevo aquí: este paso FIJA el contrato del caso (Clase → Plan, no vector → coste).

### Paso 4 — Aprender PATRONES con porcentaje (nadie escribe las reglas)

«92 % de los soportes usan cara inferior como referencia principal · 95 % no usan lateral ·
98 % acotan agujeros desde ejes».

- ◐ EXISTE el mecanismo exacto a nivel de POLÍTICA: `DraftingPatternMiner` (soporte mínimo 8,
  confianza, por familia) — las 42 políticas de fabricación son ya esto.
- ✗ Falta: minar sobre los ASPECTOS DEL PLAN del paso 2 (referencia principal, vistas
  negativas, orden por tipo de feature) cuando existan — el miner es generalizable, la señal no
  existe aún.

### Paso 5 — Buscar EXCEPCIONES y su causa geométrica (lo más potente)

«Los soportes no llevan sección… pero 120 SÍ. ¿Qué tienen en común? Alojamiento interno →
regla condicional aprendida.»

- ✗ NUEVO: **`ExceptionMiner`** — para cada patrón mayoritario, aislar el subgrupo que lo
  contradice y buscar el rasgo geométrico/semántico COMÚN del subgrupo (features del paso 1)
  → regla condicional CON EVIDENCIA («si alojamiento interno → sección, soporte 120, confianza
  X»). Depende de: link geometría↔decisión (PLS-3) + volumen (Nivel 1 del PLS). Es la
  generalización causal que ninguna regla escrita a mano da.

### Paso 6 — VOTACIÓN de expertos (CBR a lo grande)

Pieza nueva → 100 casos más parecidos → cada caso «opina» → 96 % dicen cara inferior → elegir.

- = **PLS-4b `DecisionPredictor`** elevado de top-N a VOTACIÓN ponderada por similitud.
  La infraestructura de similitud existe (`SimilarityEngine`, `FindNearest`); la votación por
  aspecto del plan es nueva y PURA (testeable sin corrida). Consumo real en `DocumentPlan` =
  gate E2 (corrida por promoción, como siempre).

### Paso 7 — Aprender cuando se EQUIVOCA (del delta a la regla)

«Profesional 22 cotas, sistema 31 → las 9 eran redundantes → en soportes, las exteriores se
reducen cuando ya están definidas por referencias» → conocimiento permanente.

- ◐ La COMPARACIÓN existe (`--comparar-decisiones`, Behaviour Score, delta 0 ×3 diagnosticado);
  `RedundancyAdvisor` ya detecta redundantes en el plano propio.
- ✗ Falta: **cerrar el bucle** = `DifferenceMiner` (PLS-5b) que EXPLICA la diferencia (¿qué
  clase de cotas sobran/faltan? ¿en qué familias, sistemáticamente?) y la propone como política
  candidata al `LearningLoop` — promoción SOLO con medida (doctrina D6/D7).

---

## El componente nuevo: `ProfessorEngine` (el Profesor)

Orquestador del proceso completo por plano profesional — no genera nada:

```
Plano profesional → Analizador (snapshot+decisiones+fingerprint)
                  → ¿Qué decidió? (plan de acotación reconstruido, Paso 2)
                  → ¿Por qué?     (causa geométrica: features ↔ decisiones, PLS-3 / Paso 5)
                  → ¿Con qué geometría? (la clase de la pieza, Paso 1)
                  → GUARDAR (caso + patrones + excepciones → conocimiento)
```

Convive con la calibración (score→pesos sigue siendo el juez de CALIDAD); el Profesor es el
maestro de CRITERIO. Todo explicable: cada regla aprendida lleva su evidencia (casos, %,
excepción que la matiza).

## Orden de ejecución (tras el PLS; cada punto con su gate)

1. **P1** — Ficha de CLASE consolidada (puro; junto a PLS-4a). Sin corrida.
2. **P2** — `AcotationPlanReconstructor` v1 con la señal ya disponible (fingerprint E7 + DNA +
   decisiones; señales negativas de vistas). Puro. El datum real llega con F24 (PLS-3).
3. **P4** — Miner de patrones sobre aspectos del plan (extensión del `DraftingPatternMiner`).
   Puro; su VALOR crece con el volumen del Nivel 1.
4. **P5** — `ExceptionMiner` (tras PLS-3 y con volumen). La joya causal.
5. **P6** — Votación de expertos en el `DecisionPredictor` (puro) → consumo gated E2 (corrida).
6. **P7** — `DifferenceMiner` → `LearningLoop` (promociones solo con medida).

## ANEXO DE EJECUCIÓN

- **P1 (ficha de clase) + P2 (reconstructor) + P4 (miner de patrones) + P6 (mecanismo de
  votación) — v1 HECHOS (90ª, misma sesión que el registro del plan)**, en `Core/Learning/`:
  - `PieceClass` (P1 v1: familia + extensión + contexto observable; features 3D con PLS-3) y
    `AcotationPlanReconstructor` (P2 v1: vista principal por concentración de decisiones,
    datums por moda de `ReferenceGeometry`, esquema Chain/Baseline/Mixed desde la firma,
    iso/sección/detalle del fingerprint C2/E7 con respaldo, y **señales NEGATIVAS**
    `UnusedStandardViews` — heurístico documentado).
  - `PlanPatternMiner` (P4 v1): patrones POR FAMILIA con % y soporte (MinSupport=8,
    confianza mínima 75%) + `Exceptions()` que AÍSLA los casos discrepantes (la antesala del
    ExceptionMiner P5 — la causa geométrica común sigue gated a PLS-3).
  - `CaseLibrary.Vote` (P6 v1): votación por aspecto (los casos sin señal no votan).
  - Todo puro y testeado (`CaseLibraryTests`, 4 casos); build 0/0 + suite verde en copia
    aislada (Inventor abierto, regla 50ª). SIN consumo en generación (gate E2 intacto).
- **PRIMERA EJECUCIÓN REAL (90ª-ter, mismo día)** — verbo `--casos` sobre los 227 del
  delineante (binario aislado, corrida E7 del usuario en marcha): **227 casos** (131 fabricación
  / 68 conjunto-montaje / 28 sin extensión — cuadra con la partición F25) y **18 patrones de
  plan** con excepciones aisladas. Muestras: Estructuras `referencia-principal = cara-izquierda`
  (75% de 36, 9 excepciones) · Estructuras/Tolvas `esquema = Chain` (84%/82%) · `usa-detalle =
  no` en todas las familias (82-95%) con las excepciones nominadas (la lista que el
  ExceptionMiner P5 investigará). ⚠️ HONESTO (en su momento): los aspectos iso/sección salían de
  decision sets PRE-E7 — «100% no» en todas las familias.
- **RE-EXTRACCIÓN POST-E7 HECHA (90ª-duodecies, mismo día)** — 227/227 con el binario E7,
  re-minado (41 políticas fabricación + 49 conjunto/montaje) y `casos.json` regenerado. **La
  ceguera del lector viejo queda DEMOSTRADA con números**: ahora el delineante
  **SÍ secciona los Depósitos (100% de 8, iso 88%)**, **SÍ pone iso en Tolvas (89% de 73)** y
  Estructuras tiene **24 planos seccionados** (antes invisibles; el «no» baja a 78%). Los
  patrones estables (cara-izquierda 75%, cadena 84/82%, pocos detalles) NO se movieron —
  coherencia que valida la medición. Los 14 patrones nuevos son la primera foto REAL del
  criterio documental del delineante. Backup pre-E7: `227_idw_decisions_preE7_backup`.
- Pendientes del plan: P5 causa geométrica (PLS-3) · P7 `DifferenceMiner`.

## Qué NO se hace

- Reglas inventadas a mano donde el miner pueda descubrirlas con % y evidencia.
- Promover conocimiento sin soporte mínimo (8 por patrón) ni sin medida (66ª/D6/D7).
- Sustituir el score/QA: el Profesor añade criterio, no relaja la calidad medida.
