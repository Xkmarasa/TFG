# Delineante Virtual — Documentación técnica oficial

Versión: 2.0 · Estado: VIGENTE (actualizado 2026-07-27, 87ª-unvicies)
**Estado actual autoritativo: [00_ESTADO_ACTUAL.md](00_ESTADO_ACTUAL.md)** (los planes originales fueron absorbidos; pendientes SOLO en ../PENDIENTES.md)

> **Qué es esto.** La especificación oficial del sistema **Delineante Virtual** — el subsistema que
> aprende el criterio de un delineante profesional a partir de sus planos y lo reproduce sobre
> piezas nuevas. Es la *single source of truth*: cada documento debe permitir implementar su módulo
> sin consultar otra cosa.
>
> **Diferencia con `documentacion/IDES`.** IDES documenta un *Industrial Knowledge Graph*
> (ontología + grafo + inferencia), en su mayoría aspiracional. Esta carpeta documenta el
> **Delineante Virtual** (cadena Mining → Fingerprints → Knowledge Base → Strategy Engines), que
> mapea al código REAL de `src/`. Ver el mapeo IDES↔código en [IDES/00_Estado_de_partida.md](../IDES/00_Estado_de_partida.md).

## Leyenda de estado

Cada documento y componente lleva su estado frente al código real:

- ✅ **Implementado** — existe en `src/`, compilado y testeado.
- ◐ **Parcial** — el núcleo existe; falta cableado, consumo o volumen de datos.
- ⛔ **Roadmap** — diseñado, no implementado (cambia la generación → corrida, o falta dato/volumen).

## Los cinco volúmenes

| Vol | Título | Contenido | Estado global |
|---|---|---|---|
| [I](vol1_arquitectura/) | Arquitectura Global | Visión, principios, arquitectura, dominio, pipelines, componentes, comunicación, glosario | ✅ escrito (semilla) |
| [II](vol2_aprendizaje/) | Motores de Aprendizaje | Document/Decision/Layout Mining, Pattern Mining, Knowledge Extraction, Fingerprints, Policy Extraction, Learning Pipeline | ✅ TODO implementado (Policy Extraction ✅ 87ª-quinquies; +DimensionStrategyMiner/DecisionGraph 87ª-duodecies) |
| [III](vol3_inteligencia/) | Inteligencia | Engineering Understanding, Manufacturing/Assembly Intent, Strategy Engines, Policy Engine, Knowledge Bases, Behaviour QA, Learning Loop | ◐ TODO como RECOMENDACIÓN (VirtualDrafter/DocumentStrategy/Planning/Recommendation ✅); que la generación lo CONSUMA = gated I2/E2 |
| [IV](vol4_implementacion/) | Implementación | Namespaces, interfaces, DTOs, JSON, algoritmos, testing, deployment | ◐ mapea la estructura real de `src/` |
| [V](vol5_entrenamiento/) | Entrenamiento y Evolución | Dataset, incorporación de planos, versionado, calibración, validación, métricas, benchmark | ◐ el flujo real (227 planos, `corrida_nocturna`) documentado |

## Formato obligatorio

Todo documento sigue la [PLANTILLA_DOCUMENTO.md](PLANTILLA_DOCUMENTO.md): Objetivo · Responsabilidades ·
Entradas · Salidas · Arquitectura · Modelo de datos · Algoritmo · Pseudocódigo · Diagramas · Interfaces ·
Ejemplos · Integración · Casos límite · Errores · Métricas · Roadmap · Referencias.

## Estado de la semilla (2026-07-24)

Esta primera generación cubre: el índice (este fichero), la plantilla, el **Volumen I completo**
(arquitectura real) y los **índices de los Volúmenes II-V** con el mapeo a código real y el estado
por documento. Los ~60-90 documentos de detalle por componente del MASTER son la **siguiente fase de
escritura** (cada uno según la plantilla); los que describen componentes ✅ ya implementados se
escriben con contenido real, los ⛔ como especificación de diseño. El grueso del sistema real que
documentan estos volúmenes vive en `src/Core/Drafting/`, `src/Core/DecisionMining/`,
`src/Core/Knowledge/`, `src/Core/BehaviourQA/`, `src/Core/Calibration/`, `src/Core/Dimensioning/` y
los verbos CLI `--decisiones`/`--minar-decisiones`/`--comparar-decisiones`/`--explicar`/`--fusionar-politicas`/`--indexar`/`--descubrir|--descargar|--evaluar-documentacion`/`--aprender-formacion` (ver 00_ESTADO_ACTUAL.md).
