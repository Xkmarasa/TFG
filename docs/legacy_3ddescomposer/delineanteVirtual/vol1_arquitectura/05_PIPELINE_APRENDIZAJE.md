# 05 — Pipeline de Aprendizaje

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: I · Estado: ✅ mining/comparación · ◐ Learning Loop pleno · Código real: `Core/` + verbos CLI

## 1. Objetivo
Describir cómo el sistema aprende del delineante y se compara con él.

## 2. Flujo
```mermaid
flowchart TD
  IDW[Planos del delineante 227_idw] --> DEC[--decisiones: DraftingDecisionExtractor]
  IDW --> FEAT[--features / --referencias-crear: FeatureExtractor]
  DEC --> DS[Dataset *.decisions.json]
  FEAT --> LIB[calibracion-referencias.csv]
  DS --> MINE[--minar-decisiones: DraftingPatternMiner]
  MINE --> KB[DraftingKnowledgeBase]
  GEN[Plano generado] --> CMP[--comparar-decisiones]
  DS --> CMP
  CMP --> BQA[Behaviour QA: coincidencia por eje + §10]
  BQA -.gated.-> LEARN[Learning Loop: ajustar conocimiento]
```

## 3. Verbos CLI (la interfaz del aprendizaje)
| Verbo | Qué hace | Abre Inventor |
|---|---|---|
| `--referencias-crear <carpeta>` | Biblioteca de features de los 227 (`calibracion-referencias.csv`) | Sí |
| `--features <idw\|carpeta>` | Features de planos existentes | Sí |
| `--decisiones <idw\|carpeta>` | `*.decisions.json` por plano (Document + Decision fingerprint) | Sí |
| `--minar-decisiones <carpeta>` | Mina la `DraftingKnowledgeBase` de los `*.decisions.json` | No |
| `--comparar-decisiones <gen> <manual>` | Behaviour QA + Document Similarity generado vs delineante | No |
| `--similitud <gen> <ref>` | Coste de similitud + coincidencia de decisiones | No |
| `--patrones [carpeta]` | Patrones umbral de la biblioteca | No |

## 4. Estado
- **Mining + fingerprints + comparación**: ✅ real, runnable sobre los 227.
- **Learning Loop pleno** (cada plano nuevo re-entrena el modelo que GENERA): ⛔ — necesita los
  Strategy Engines de decisión (Vol III) + volumen (meses). Hoy el bucle es medición, no re-entreno.

## Referencias
- `PLAN_ACCION_...md` Fase 12; `tools/corrida_nocturna.ps1` (medición §10 sobre los 227).
