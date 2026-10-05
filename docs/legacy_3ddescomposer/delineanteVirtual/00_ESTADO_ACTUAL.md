# 00_ESTADO_ACTUAL.md — El Delineante Virtual TAL COMO ES (2026-07-27, 87ª-unvicies)

> **Documento AUTORITATIVO de estado.** Si cualquier otro documento de esta carpeta contradice a
> este, MANDA ESTE. Los planes originales fueron absorbidos (87ª-unvicies): lo pendiente vive SOLO
> en [PENDIENTES.md](../PENDIENTES.md); la historia en [HISTORIAL_TANDAS_2.md](../HISTORIAL_TANDAS_2.md);
> el mapa fichero-a-fichero en [ARQUITECTURA_SISTEMA.md](../ARQUITECTURA_SISTEMA.md).
> Foto (28-07): build 0/0 · suite 63 verde · **BANCO REGENERADO desde F1a (nueva referencia, 89ª)** ·
> corpus Fase I: politicas-fabricacion.json (64) / politicas-montaje-conjunto.json (91) · A2c medida:
> --con-delineante DELTA 0 (inocuo; el delta vendrá de F25 nativo + C2/E7) · SIN commits.

## Las CUATRO fuentes de conocimiento (todas operativas)

| Fuente | Entrada | Verbos | Corpus real hoy |
|---|---|---|---|
| 1. Planos Inventor propios | `.idw` del delineante (227) | `--decisiones` → `--minar-decisiones` | **63 políticas** (politicas.json raíz = CANON) |
| 2. Repositorios CAD públicos | GrabCAD (descarga manual, login) | `--indexar` (Quality Filter) → mismo cauce | staging por crear |
| 3. Proyectos PDF sin CAD (PDME) | TFG/memorias (RIUNET/UPCommons) | `--descubrir/--descargar/--evaluar-documentacion` | 5 PDF reales (DisenoMecanico 1, Depositos 4) |
| 4. FORMACIÓN de delineantes (PCTKE) | manuales/normas/apuntes | `--aprender-formacion` | motor listo; corpus = licencias (usuario) |

Cada corpus lleva su **Source**; solo el maestro toca la raíz. Fusión: `--fusionar-politicas`
(consenso Alto/Medio/ÚnicaFuente/Contradicción). Explicación: `--explicar <familia>`.

## Motores implementados (todos puros, testeados; consumo en generación GATED a corrida I2/E2)

- **Comprensión**: `ProductGraphEngine` · `EngineeringReasoningEngine` · `EngineeringContextEngine`
  (7 ejes) · Feature Recognition (6 motores) — `Core/Rules/`, `Core/Features/`.
- **Mining**: `DraftingDecisionExtractor` · `DraftingPatternMiner` · `DimensionStrategyMiner`
  (secuencias) · `DecisionGraphBuilder` (Hoja→Vista→Datum→Grupo→Decisión→Motivo).
- **Conocimiento**: `Policy`+`PolicyRepository` (con Source) · `PolicyEngine` · `EvidenceRepository`
  · `ProfessionalStrategyLibrary` · `KnowledgeInferenceEngine`+excepciones · `KnowledgeValidator`
  · `KnowledgeFusionEngine` · `ProfessionalKnowledgeGraph` · `LearningLoop` (mecanismo).
- **Decisión/explicación**: `VirtualDrafterEngine` · `DocumentStrategyEngine` (aplicable con
  `--con-delineante`, gated) · `ProfessionalPlanningEngine` (Plan Profesional) ·
  `ProfessionalRecommendationEngine` (razonado por caso) · `DrafterExplainer` (informe_decisiones).
- **QA**: Behaviour Score de 3 ejes (Document+Drafting+Layout) — primer valor real 80 %.
- **Adquisición documental**: `RepositoryIndexer` (Quality Filter) · `DocumentationCrawler` (DSpace
  + pre-score) · `PdfVectorReader` (PdfPig MIT, Infrastructure) · `PdfDrawingAnalyzer` ·
  `MemorySemanticEngine` · `ProfessionalProjectScorer` · `DocumentationKnowledgeMiner` ·
  `TrainingKnowledgeEngine` (PCTKE) — `Core/DocMining/`.

## Lo que NO está (vive en PENDIENTES, no aquí)

⭐ Validar el consumo I2/E2 (nocturna `-ConDelineante`) · Strategy Engines plenos (corrida) ·
Learning Loop pleno (volumen) · sesión con el delineante (C) · GrabCAD/licencias/SolidWorks/
validación documental fina (B/F). Detalle y bloqueos: [PENDIENTES.md](../PENDIENTES.md).
