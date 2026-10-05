# 07 — Modelo de Comunicación

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: I · Estado: ✅ · Código real: transversal

## 1. Objetivo
Cómo se comunican los motores. El sistema NO usa mensajería/eventos: es una **cadena de
transformaciones puras** (funciones Core) + **artefactos en disco** entre procesos.

## 2. Comunicación en memoria (dentro de una corrida)
Los motores de Core se llaman por composición directa (sin eventos): cada uno recibe un record
inmutable y devuelve otro. Ejemplo: `SnapshotReader.Read` → `DraftingDecisionExtractor.Extract` →
`DraftingPatternMiner.Mine`. Contrato: **inmutabilidad** (records) y **pureza** (sin efectos).

## 3. Comunicación por artefactos (entre corridas/procesos)
| Artefacto | Productor | Consumidor |
|---|---|---|
| `<plano>.features.csv` | `DrawingFeatureExporter` | `--similitud`, `--patrones`, calibración |
| `calibracion-referencias.csv` | `--referencias-crear` | comparación, mining, `--validacion` |
| `<plano>.decisions.json` | `--decisiones` | `--minar-decisiones`, `--comparar-decisiones` |
| `<plano>.quality.txt/.json` | builders + QA | `--resumen`, `--metricas`, banco |
| `<plano>.adp-execution.json` | `DrawingCreator` (ADP) | análisis F1e |
| `conocimiento.csv` | `KnowledgeBaseFile.Append` | histórico/aprendizaje |
| `banco-pruebas.csv` | `--banco-crear` | `--banco` (mantener-o-mejorar) |

## 4. Serialización
- CSV estable (punto decimal, orden de inserción) para vectores/biblioteca.
- JSON invariante (`System.Text.Json` + `JsonStringEnumConverter`) para decisiones/métricas/ADP.

## Referencias
- `05_PIPELINE_APRENDIZAJE.md` (verbos). `Infrastructure/` (lectores/escritores).
