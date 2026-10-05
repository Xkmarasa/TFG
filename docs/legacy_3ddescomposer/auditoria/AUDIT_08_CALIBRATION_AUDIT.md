# AUDIT_08 — CALIBRACIÓN

> Datos crudos en `AUDIT_08b_FLAGS.csv` (24 flags) y `AUDIT_08c_KNOBS.csv` (15 knobs).

## El grafo KNOB → COMPONENTE → COMPORTAMIENTO → MÉTRICA

Los 15 knobs de `CalibrationParameterBinder`, con su destino **verificado uno a uno**:

| Knob | Componente destino | Qué modula |
|---|---|---|
| `layout.pro_order_inversion_cost` | `DrawingLayoutHelpers.ProOrderInversionCost` | orden de cotas |
| `layout.pro_leader_high_cost` | `DrawingLayoutHelpers.ProLeaderHighCost` | leaders largos |
| `layout.enable_comfort_depth` | `DrawingLayoutHelpers.EnableComfortDepth` | profundidad cómoda |
| `layout.enable_noble_free_regions` | `DrawingLayoutHelpers.EnableNobleFreeRegions` | zonas nobles |
| `layout.max_scale_reduction_rungs` | `DrawingLayoutHelpers.MaxScaleReductionRungs` | peldaño de escala (**0**: net-negativo medido) |
| `layout.local_pressure_cost` | `DrawingLayoutHelpers.LocalPressureCost` | presión por ZONA (60) |
| `layout.enable_heatmap_free_regions` | `DrawingLayoutHelpers.EnableHeatMapFreeRegions` | huecos por mapa de calor |
| `layout.enable_qa_action_loop` | `DrawingLayoutHelpers.EnableQaActionLoop` | bucle QA |
| `layout.enable_density_sheet_jump` | `DrawingLayoutHelpers.EnableDensitySheetJump` | salto de hoja por densidad |
| `layout.plane_time_budget_s` | `DrawingLayoutHelpers.PlaneTimeBudgetMs` | guardia de tiempo (300 s, PERF-5) |
| `pipeline.enable_semantic_layout_priority` | `PartDimensionPipeline.EnableSemanticLayoutPriority` | suelo semántico |
| `pipeline.detail_target_sheet_fraction` | `PartDimensionPipeline.DetailTargetSheetFraction` | tamaño objetivo de detalle |
| `pipeline.enable_global_view_assignment` | `PartDimensionPipeline.EnableGlobalViewAssignment` | reasignación cota→vista (**ON desde la 79ª**) |
| `pipeline.enable_saturation_detail_trigger` | `PartDimensionPipeline.EnableSaturationDetailTrigger` | detalle por saturación |
| `pipeline.dimension_budget_limit` | `PartDimensionPipeline.DimensionBudgetLimit` | presupuesto de cotas (**120**, PERF-2) |

## Los cuatro chequeos del §17

**1. ¿Knobs sin efecto?** **Ninguno**: los 15 mapean 1:1 a un campo real que el flujo lee. Y los 24
flags tienen **0 sin consumidor** (medido: cada uno se lee al menos una vez en producción).

**2. ¿Knobs duplicados o que se pisan?** Uno a vigilar: `layout.local_pressure_cost` penaliza presión
**por ZONA** y el knob que el PASO 2.2 del plan 94 propone (`layout.neighbor_proximity_cost`)
penalizaría **por VECINO**. Verificado: `neighbor_proximity_cost` **no existe todavía** ⇒ no hay
duplicidad hoy, pero al crearlo hay que declarar la frontera entre los dos o se compensarán.

**3. ¿Knobs que compensan bugs de otro componente?** Uno con historia documentada:
`MaxScaleReductionRungs = 0` está a cero porque el peldaño era **net-negativo** (compraba cruces con
figura a 1:100). No compensa un bug: apaga un mecanismo medido como malo, y lo dice.
La fila **Chapa** de `calibracion-perfiles.csv` sí es sospechosa (atribución cerrada en la 87ª: sin
calibración P010=94, con Chapa=80) y está registrada como decisión B4 pendiente del usuario.

**4. ¿Knobs que deberían ser DECISIONES y no parámetros?** Sí, dos:
- `pipeline.dimension_budget_limit` — la 93ª-septies midió que un **techo** de cotas aleja del
  delineante (Behaviour 83→80). La mediana del estrato es un **objetivo**, no un techo: eso no es un
  knob, es una decisión documental.
- `pipeline.enable_global_view_assignment` — reasignar cota→vista es una decisión de oficio, no un
  parámetro de coste. Además su comentario estuvo **14 tandas caducado** («apagado por defecto»
  llevando ON) y dirigió mal un plan externo. Hoy lo vigila `Flags-Obsoletos.ps1`, ya en el CI.

## ⚠️ El objetivo de la calibración no es el score

`--auto-calibrar` busca **minimizar la distancia de similitud contra la biblioteca del delineante**
(`SimilarityEngine` / `ProfessionalReferenceBank`, umbral 440), **no** maximizar el score de QA.

Esto es **bueno** —el objetivo de la calibración está mejor alineado con «parecerse al delineante» que
el propio score— y a la vez es la prueba de que el sistema convive con **tres funciones objetivo
distintas**:

| Nivel | Optimiza | ¿Gatea? |
|---|---|---|
| Optimizador de layout | coste de layout (15 knobs) | no |
| Banco (`--banco`) | **score + violaciones normativas** | **SÍ** |
| Auto-calibración | distancia de similitud al delineante | no |
| Behaviour | 4 ejes de parecido | **no** ← F-01 |

Que el único que gatea sea el score es exactamente el hallazgo **F-01**. La calibración ya apunta al
sitio correcto; el gate, no.

## Cobertura de tests de los knobs y flags

De 107 componentes que **deciden**: 71 con test, 31 con cobertura mínima, 5 sin test (y solo 1 en Core:
`CachedEvaluator`, un ayudante de infraestructura). Los flags no tienen test propio —son interruptores—
pero sí lo tiene su detector de coherencia, y desde la 94ª corre en el CI.
