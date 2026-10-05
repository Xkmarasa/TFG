# AUDIT_04 — CADENA CAUSAL REAL: del modelo CAD al plano

> La pregunta del §1 del plan: **¿existe una cadena causal completa, coherente y verificable entre el
> modelo CAD y el plano profesional?** Respuesta corta: **sí en la ruta de PIEZA, con un eslabón
> ausente; y parcial en las otras tres rutas.**

## La cadena, etapa a etapa, medida

| # | Etapa esperada | Componente real | Estado |
|---|---|---|---|
| 1 | MODELO CAD | `AssemblyReader` / `InventorConnector` | ✅ |
| 2 | EXTRACCIÓN | `InventorFeatureReader` · `ModelCardReader` (1.732 fichas) · `SnapshotReader` | ✅ |
| 3 | REPRESENTACIÓN GEOMÉTRICA | `SheetSnapshot` (Core puro, sin COM) + `SnapshotQueries` | ✅ **la mejor pieza del sistema** |
| 4 | SEMÁNTICA | `DimensionSemanticClassifier` · `SemanticBridge` · `FeatureSemanticBridge` | ✅ calcula · 🟡 su efecto es un **suelo de peso**, no una elección |
| 5 | INTENCIÓN / PROPÓSITO | `DrawingPurposeAnalyzer` → `PlaneDocumentKind` | ✅ |
| 6 | PLANIFICACIÓN | `DocumentPlanner` → `DocumentPlan` | ⛔ **solo en la ruta PIEZA** (F-02) |
| 7 | DECISIONES DE VISTAS | `ViewLayoutPlanner.PlanPartGrid` + política `MaxViewCount` + receta por estrato | 🟡 tres fuentes se componen; la rejilla es FIJA (4+iso) |
| 8 | DECISIONES DE COTAS | `PartDimensionPipeline` (11 fases) | ⛔ **FILTRA lo que Retrieve da; no ELIGE qué medir** (F-06) |
| 9 | DETALLES / SECCIONES | política en Core (`DetailConfig`, `EffectiveSections`) · ejecución y clústeres en COM | 🟡 (F-07) |
| 10 | LAYOUT | `DimensionLayoutOptimizer` (Core puro, 15 knobs) | ✅ |
| 11 | GENERACIÓN INVENTOR | `PartDrawingBuilder` / `StructureDrawingBuilder` / `SheetMetalDrawingBuilder` / `DrawingCreator` | ✅ |
| 12 | POSTPROCESADO | escalada de hoja + bucle QA + peldaños | ✅ |
| 13 | QA | `DrawingQualityAnalyzer` + checks del perfil | ✅ |
| 14 | SCORE | `QualityReport` + `HierarchicalScores` (J1) + gate J2 | ✅ |
| 15 | CALIBRACIÓN | `CalibrationParameterBinder` (15 knobs) + `--auto-calibrar` | ✅ pero **optimiza SIMILITUD, no score** (ver AUDIT_08) |
| 16 | APRENDIZAJE | `DraftingPatternMiner` → `politicas.json` · `--minar-decisiones` · PKE | ✅ |

## Las once preguntas del §1, respondidas con evidencia

1. **¿Cada etapa recibe lo que necesita?** Sí, con una excepción medida: la etapa 8 no recibe un
   *esquema de acotación* porque nadie lo produce (F-06).
2. **¿Cada etapa produce algo que otra usa?** No siempre: `alineacion_cotas` (ALIGN A1) y los ejes del
   Behaviour se producen y **nadie decide con ellos** (F-04). En ALIGN es deliberado y declarado.
3. **¿Alguna etapa decide lo de otra?** Sí: escala, globos y clústeres de detalle se deciden en la capa
   COM (F-07). Ninguna contamina el plano; es deuda arquitectónica.
4. **¿Dos componentes con decisiones incompatibles?** Uno confirmado y **ya declarado** por el
   proyecto: la política `uso-seccion` dice «sí» y el requisito de oclusión del perfil lo anula ⇒ el
   conjunto no crea sección. Está en PENDIENTES §I2/E2.
5. **¿Datos que se calculan y se pierden?** Sí: features 3D → recomendación → **no llegan a ser cota**
   (es DELTA-1). Y `ModelCard.InteriorFeatures` alimenta un consumidor real que hoy no dispara.
6. **¿Decisiones sin fuente?** No se ha encontrado ninguna decisión sin fuente declarada. Las
   políticas llevan soporte y confianza; los deltas se declaran en catálogo (`DeltaRuleCatalog`),
   nunca se deducen en código.
7. **¿Parámetros que cambian el resultado sin estar registrados?** No: 24 flags (0 sin consumidor, 0
   contradiciendo su comentario) y 15 knobs (mapeo 1:1 a un campo real). **Pero** la corrida no
   registra con qué valores se generó (F-10).
8. **¿El QA mide lo que el sistema pretende optimizar?** **No del todo — es el hallazgo central**
   (F-01): el QA mide la hoja; el objetivo declarado es parecerse al delineante; y solo el QA gatea.
9. **¿La calibración optimiza señales válidas?** Sí (distancia de estilo contra la biblioteca), y es
   coherente con el objetivo profesional — más que el score. Ver AUDIT_08.
10. **¿El PKE contamina el canon?** **No.** 0 caminos LLM→política. Ver AUDIT_09.
11. **¿El resultado se puede explicar?** Parcialmente: composición y consumo sí; el **por qué de cada
    cota**, no (91 % de la diferencia con el humano queda «sin mecanismo» — y el sistema lo **declara**,
    que es la parte sana).
