# Volumen V — Entrenamiento y Evolución

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Cómo se entrena y evoluciona el sistema. Anclado al flujo REAL sobre los 227 planos del delineante.

| Doc | Contenido | Estado |
|---|---|---|
| `01_DATASET.md` | Los 227 `.iam` (uno por `.idw`) en `proyectos3d`; los `.idw` acotados en `227_idw`. Emparejamiento por NOMBRE. Construcción del dataset de decisiones (`--decisiones 227_idw`) | ✅ |
| `02_INCORPORACION_PLANOS.md` | Pipeline para un plano nuevo del delineante: `--decisiones` → dataset → `--minar-decisiones` → KB | ✅ |
| `03_VERSIONADO.md` | Biblioteca versionada (`calibracion-referencias_v<fecha>.csv`), `QualityVersioning` (stamp + comparador Incompatible), `conocimiento.csv` acumulativo | ✅ |
| `04_CALIBRACION.md` | `--auto-calibrar --por-familia` (12 knobs), perfiles por familia, banco mantener-o-mejorar (`--banco`/`--banco-crear`) | ✅ |
| `05_VALIDACION.md` | `--validacion` (Validation Framework v2: dominio + Regression + Layout real + ProfessionalReference), indicadores §10 vía `--comparar-decisiones` | ✅ |
| `06_METRICAS.md` | Precisión/recall/cobertura/similitud: hoy coincidencia por eje (`BehaviourQualityAnalyzer`), coste de similitud, cobertura de unión. Precision/recall de selección de cotas ⛔ (necesita datum real) | ◐ |
| `07_BENCHMARK.md` | Comparación con el delineante: `corrida_nocturna.ps1` — dos corridas (baseline vs calibrada) por todos los 227, delta de coincidencia | ✅ |
| `08_APRENDIZAJE_INCREMENTAL.md` | Cómo evoluciona: cada plano nuevo → mining → KB. Re-entreno del generador ⛔ (Strategy Engines) | ◐ |

## El flujo de entrenamiento hoy (real)
1. `--referencias-crear 227_idw` (~17 min) → biblioteca de features.
2. `--decisiones 227_idw` (~15 min) → dataset de decisiones (Document + Drafting fingerprint).
3. `--minar-decisiones 227_idw` → knowledge base (patrones por familia).
4. Generar + `--comparar-decisiones` vs `227_idw` → coincidencia §10 (Behaviour QA).
5. `corrida_nocturna.ps1` orquesta 2-4 sobre todos los proyectos y mide el delta baseline-vs-calibrado.

## Indicadores de éxito (§10)
Selección ≥95% · Referencias ≥95% · Orden ≥90% · Agrupaciones ≥90% · Behaviour QA ≥95% · un
delineante no distingue de forma consistente un plano generado de uno manual por el criterio de acotación.
