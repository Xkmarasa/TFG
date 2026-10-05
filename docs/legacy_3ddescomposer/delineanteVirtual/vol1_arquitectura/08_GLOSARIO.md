# 08 — Glosario

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: I · Estado: ✅

- **Delineante Virtual**: el sistema que aprende y reproduce el criterio de un delineante.
- **Document Mining**: aprender cómo el delineante organiza el DOCUMENTO (vistas/iso/secciones).
- **Decision Mining**: aprender qué y cómo ACOTA (selección/referencias/orden/agrupaciones).
- **Layout Mining**: aprender el ESTILO de colocación (espaciado/leaders/alineación/densidad).
- **Fingerprint / Firma**: representación compacta de un plano en un eje: Document (vistas),
  Drafting (`DecisionSignature`), Layout (`adn_*`), Behaviour (comparación agregada).
- **Pattern / Patrón**: regla generalizada con evidencia (confianza, ocurrencias, familias).
- **Knowledge Base**: colección de patrones reutilizables (`DraftingKnowledgeBase`).
- **Behaviour QA**: medir la coincidencia de DECISIONES con el delineante (no solo geometría).
- **Document/Drafting/Layout Similarity**: los tres ejes del Behaviour QA.
- **Strategy Engine**: motor que DECIDE (vistas/cotas) desde la knowledge base. ⛔ Roadmap.
- **Virtual Drafter**: el motor que produce un `DraftingPlan` (decisiones, no cotas). ⛔ Roadmap.
- **Learning Loop**: el bucle plano-humano→mining→KB→drafter→nuevo-plano→comparación. ◐/⛔.
- **ADN de acotación** (`DimensioningDna`): magnitudes del criterio (cadenas/baseline/direcciones).
- **ADP** (`AssemblyDocumentationPlanner`): plan documental por objetivos (embrión Doc Strategy Engine).
- **DSO** (`DocumentationStrategyOptimizer`): variantes A/B/C del plan del ADP + puntuación.
- **F1a**: la corrida de consumo donde el plan decide y el pipeline ejecuta (86ª-ter).
- **Peso 0 / D7**: una métrica nueva no puntúa en el coste hasta que una MEDIDA lo justifique.
- **§10**: los indicadores de éxito (selección/referencias ≥95%, orden/agrupaciones ≥90%).
- **227**: los planos acotados a mano del delineante (`227_idw`), un `.iam` por `.idw`.

## Referencias
- Todos los términos con código real en `03_MODELO_DOMINIO.md` y `06_COMPONENTES.md`.
