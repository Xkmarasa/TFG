# AUDIT_12 — MATRIZ DE HALLAZGOS

> Auditoría del 2026-07-30 (94ª). **Todo hallazgo lleva su evidencia medida**; donde solo hay
> sospecha, se dice. Severidades del plan: **P0** contamina el plano · **P1** puede producir
> decisiones profesionales incorrectas · **P2** reduce calidad o aprendizaje · **P3** arquitectura ·
> **P4** documentación.

---

## F-01 — ✅ **CERRADO (94ª, R1)** — `SCORE CONTAMINATION`: el score y el parecido al delineante se mueven en sentidos opuestos, y **solo el score gatea**

> **RESUELTO**: `Core/Quality/BehaviourBaseline.cs` (Core puro) + `banco-behaviour.csv` + cableado en
> `--comparar-decisiones` + `EnforceBehaviourGate = true` + bloque de suite (71 bloques).
> **Validado con las tres corridas reales, sin gastar ninguna**: acepta la referencia
> `20260730_102224` (exit 0) y **rechaza** `20260730_122449` (exit 3, Document −6 / Layout −4) y
> `20260730_142851` (exit 3, Document −3 / Layout −15) — las dos A/B que el banco habría aprobado.
> ⚠️ **Alcance**: no corre en `CI.ps1` (necesita `.decisions.json` + corpus); protege el protocolo de
> A/B. Línea base con **un solo ámbito** hasta ahora. Detalle: PENDIENTES §R1.

| Campo | Contenido |
|---|---|
| **Categoría** | Score / QA — el §16 del plan de auditoría lo define como **CRÍTICO** |
| **Componente** | `QualityBaseline` (banco) · `DecisionComparator` (Behaviour) · protocolo de A/B |
| **Severidad** | **P1** (no contamina un plano ya generado, pero puede aprobar cambios que empeoran el plano) |

**Descripción.** El banco (`--banco`, el único juez que **gatea**) decide por score, errores/warnings de
gating y violaciones normativas. El **Behaviour Score** —los cuatro ejes que miden si el plano se
parece al del delineante— es explícitamente informativo (ARQUITECTURA §21: «No — informa el estilo»).
Por tanto **un cambio que sube el score y aleja del delineante pasa el gate**.

**Evidencia — dos A/B medidas, no una hipótesis:**

| A/B | Score | Behaviour | Veredicto real | ¿Lo habría cazado el gate? |
|---|---|---|---|---|
| `EnableRecipeBudget` (93ª-septies) | 96,0 → 96,2 (neutro-mejor) | **83 → 80** | REVERTIDA | **No** |
| `EnableMinimalViewStart` / E9 (94ª) | 96,05 → **96,45** (mejor) | **83 → 76** · Document 77→72 · Layout 88→**73** | REVERTIDA | **No** |

Las dos se salvaron por **lectura humana** del Behaviour, no por un gate.

**Causa raíz** (medida, no supuesta): el motor **hace DE MENOS** que el delineante (3,5 cotas vs 8,3;
y el humano usa más vistas). El QA premia la **hoja despejada** — quitar información sube el score.
El delineante no dibuja hojas despejadas: dibuja las vistas y cotas que hacen falta.

**Impacto.** Cualquier mecanismo futuro que RECORTE información tiene vía libre en el gate. Ya han
sido dos. Es la explicación estructural de por qué «subir el score» dejó de correlacionar con «mejor
plano» a partir del score ~96.

**Solución propuesta.** Añadir el Behaviour al gate como **no-regresión** (igual que J2 hizo con las
violaciones normativas): `--banco` ya lista las violaciones; que liste y gatee `Behaviour.Document` y
`Behaviour.Layout` contra su línea base, con tolerancia declarada. **No** convertirlo en el objetivo
(eso sería el error simétrico): solo impedir que una mejora de score compre una regresión de estilo.

**Cómo validarlo.** Re-jugar las dos A/B ya medidas contra el gate nuevo: **debe rechazar las dos**.
Es un test de regresión con datos reales ya en disco (`20260730_122449` y `20260730_142851`).

---

## F-02 — El `DocumentPlan` gobierna **una de las cuatro** rutas de generación

| Campo | Contenido |
|---|---|
| **Categoría** | Arquitectura / responsabilidades (§11 del plan) |
| **Componente** | `DocumentPlanner` · `StructureDrawingBuilder` · `SheetMetalDrawingBuilder` · `DrawingCreator` |
| **Severidad** | **P1** |

**Descripción.** El plan de auditoría pide que el `DocumentPlan` sea «el centro de la decisión
documental». Medido: `DocumentPlanner.Plan` tiene **un único llamador en producción**.

| Ruta | Fichero | Líneas | Refs a `DocumentPlan` | Llama a `DocumentPlanner.Plan` |
|---|---|---|---|---|
| **Pieza** | `PartDrawingBuilder` | 1.099 | 19 | **SÍ** (`:234`) |
| **Estructura** | `StructureDrawingBuilder` | 844 | **0** | no |
| **Chapa** | `SheetMetalDrawingBuilder` | 370 | **0** | no (y **0** refs al perfil) |
| **Conjunto** | `DrawingCreator` | 1.055 | 1 (no lo construye) | no |

**Impacto — y esto explica un síntoma abierto del proyecto.** El Depósito genera **4 isométricas, 0
ortogonales, 0 secciones y 0 cotas** donde el humano dibuja 12 vistas, 6 ortogonales, 2 secciones y 46
cotas; y PENDIENTES §I2/E2 concluyó que «el gate no está llegando a la generación» del conjunto. La
razón estructural es ésta: **la ruta de conjunto no tiene plan documental que gatear**. El consumo del
conocimiento (`EffectiveViews`/`EffectiveSections`) entra por otra puerta y solo puede ABRIR el planner
del perfil, conservando el requisito de oclusión.

**Solución propuesta.** Extender `DocumentPlanner.Plan` a las cuatro rutas, **una por tanda y con su
A/B**, empezando por **conjunto** (es donde el delta contra el humano es mayor y está medido). No
tocar la ruta de pieza: es la única calibrada.

**Cómo validarlo.** Behaviour del Depósito (hoy 75·61·71·94) y `criterion-deltas` con menor % sin
explicar. El banco (canario de piezas) debe quedarse **idéntico** — si se mueve, el cambio se ha
colado en la ruta de pieza.

---

## F-03 — Nueve huérfanos, no seis: la lista documentada está incompleta

| Campo | Contenido |
|---|---|
| **Categoría** | Arquitectura / inventario |
| **Severidad** | **P3** |

**Descripción.** PENDIENTES §HUÉRFANOS lista 6 componentes a 0 referencias. La medición sobre el árbol
(740 tipos, 334 ficheros) confirma esos 6 y encuentra **3 más**:

| Componente | Refs producción | Refs test | ¿Documentado? |
|---|---|---|---|
| `KnowledgeInferenceEngine` | 0 | 4 | sí |
| `RobustMetricNormalizer` | 0 | 6 | sí |
| `EngineeringContextEngine` | 0 | 6 | sí |
| `ProfessionalRecommendationEngine` | 0 | 3 | sí |
| `QualityCompatibilityChecker` | 0 | 2 | sí |
| `ProjectJob` | 0 | **0** | sí — y es el único **sin un solo consumidor, ni de test** |
| **`DecisionGraphBuilder`** | 0 | 2 | **NO** |
| **`ProfessionalKnowledgeGraphBuilder`** | 0 | 2 | parcial (E4 aparcado) |
| **`MultiReferenceConsensus`** | 0 | 3 | parcial (B6, «aparcado con motivo») |

**Nota de método (importante para no fabricar hallazgos)**: la primera pasada marcó **134** tipos como
«muertos». Al refinar, **115 eran `record`/`struct`/`enum` consumidos por `var`** (su nombre nunca
aparece fuera de su fichero) y **54** eran clases usadas por una factoría en su propio fichero. El
número real es **9**. Un inventario sin este refinamiento habría producido 134 hallazgos falsos.

**Solución propuesta.** Añadir los 3 a la tabla de PENDIENTES con su decisión (usar o retirar).
`ProjectJob` es el candidato limpio a retirada: 0 referencias absolutas.

---

## F-04 — Métricas críticas sin consumidor automático

| Campo | Contenido |
|---|---|
| **Categoría** | QA (§15 «METRICS WITHOUT CONSUMER») |
| **Severidad** | **P2** |

Medido en `AUDIT_07_QUALITY_COVERAGE.csv`:

| Métrica | Se calcula | Peso | Gatea |
|---|---|---|---|
| Eje **Layout** del Behaviour | sí | 0,0 | **no** — cayó 88→73 en E9 y el banco diría verde |
| Eje **referencias** del Behaviour | sí | 0,0 | no — y es de los más bajos (72-90 %) |
| `adn_acotacion` (grupos desde datum común) | sí | 0,0 (doctrina D7) | no |
| Coste de similitud | sí | umbral 440 **solo en el banco 7** | no en el banco principal |

Es la otra cara de F-01: hay medida profesional de sobra y **casi nada de ella tiene efecto**.

---

## F-05 — Calidad importante SIN métrica: proximidad excesiva y leader como obstáculo

| Campo | Contenido |
|---|---|
| **Categoría** | QA (§15 «IMPORTANT QUALITY WITHOUT METRIC») |
| **Severidad** | **P2** |

Dos huecos verificados (0 referencias en el árbol):
1. **Cotas demasiado juntas sin solapar**: no existe regla. La norma declara
   `MinDimensionSpacingMm = 7,0` (ISO 129-1) **sin un solo consumidor**.
2. **El leader (o la línea de cota) como obstáculo** frente a otras anotaciones: ninguna regla lo
   trata. `EnforceGeometryInsideSheet` es otra cosa (que no se salga del borde útil).

Es exactamente el **PASO 2 del PLAN_EJECUCION_94**, que queda **sin ejecutar** en esta sesión y
confirmado como hueco real por la auditoría.

---

## F-06 — La decisión de acotar salta de la geometría al plano sin plan de acotación

| Campo | Contenido |
|---|---|
| **Categoría** | Cotas (§8, la auditoría PRIORITARIA) |
| **Severidad** | **P1** |

El flujo profesional que el plan exige es
`geometría → qué fabricar → qué montar → qué inspeccionar → referencias → esquema → selección`.
El flujo real de la pieza es:

```
Retrieve Dimensions (Inventor decide) → 11 fases de FILTRADO → cotas del plano
```

Es decir: **el sistema no ELIGE qué acotar, FILTRA lo que Inventor le da**. Las 11 fases son todas
sustractivas o correctivas (normalizar, perfil, dedup, validar, redundantes, presupuesto…) más dos
aditivas locales (radiales, ⌀ interiores, contorno). No hay una fase «esquema de acotación» que
decida, desde la función de la pieza, qué medidas debe llevar el plano.

**Evidencia convergente**: el motor pone 3,5 cotas donde el humano pone 8,3; los features 3D se
extraen y solo producen **recomendaciones**; `DatumSelectionEngine` existe y tiene **una sola llamada**
desde el builder; el eje **referencias** del Behaviour es de los más bajos.

Esto **no es un defecto nuevo**: es DELTA-1 / **PASO 3** del plan 94, ya identificado como «el
pendiente central». La auditoría lo confirma y añade la lectura arquitectónica: no es que falten
cotas, es que **falta el propietario de la decisión «qué debe medir este plano»**.

---

## F-07 — Decisiones de planificación que viven en la capa COM

| Campo | Contenido |
|---|---|
| **Categoría** | Arquitectura (§14 `RESPONSIBILITY LEAK`) |
| **Severidad** | **P3** |

| Decisión | Dónde vive | Debería |
|---|---|---|
| Clústeres de detalle | `Inventor/DetailClusterPlanner` | la política está en Core (`DocumentPlanner.DetailConfig`); el clúster decide en COM |
| Escala y escalada de hoja | `Inventor/DrawingLayoutHelpers` (25 refs) | es decisión documental, se toma en el ejecutor |
| Globos | `Inventor/DrawingCreator` (48 refs) | idem |
| Los **15 knobs** de calibración | apuntan **todos** a `DrawingLayoutHelpers` / `PartDimensionPipeline`, ambos en la capa Inventor | la calibración modula el ejecutor, no la decisión |

**Matiz honesto**: no es incoherencia gratuita — el layout necesita medidas reales de COM y el
proyecto lo documenta. Se registra como deuda arquitectónica, **no** como defecto que contamine el
plano. Y hay contraejemplo bueno: `MinimalViewPlanner`, `AlignmentMatcher` y `DimensionLayoutOptimizer`
son Core puro y testeable.

---

## F-08 — El borrado de cotas está repartido en 5 ficheros de la capa Inventor

| Campo | Contenido |
|---|---|
| **Categoría** | Interferencia (§23-B) |
| **Severidad** | **P2** (sospecha acotada, no confirmada como defecto) |

`.Delete()` sobre cotas aparece en `DrawingLayoutHelpers` (19), `DetailDimensionMigrator` (5),
`PartDimensionPipeline` (3), `PartDrawingBuilder` (3), `SheetMetalDrawingBuilder` (3) = **33 puntos**.

Buena parte son **reconstrucción** legítima (la escalada borra todo y repite en la misma hoja: es el
idioma declarado de los peldaños), no poda profesional. **Lo que la auditoría no puede afirmar** es
que ninguno de los 33 borre una cota que una fase anterior había marcado como crítica —eso exige
instrumentar el borrado. Queda como **acción de verificación**, no como hallazgo confirmado.

**Cómo cerrarlo**: registrar en el informe, por cota borrada, quién la borró y con qué motivo
(`consumo_delineante` ya demostró que esa observabilidad es barata y decisiva).

---

## F-09 — El CI no ejecutaba sus propios detectores y su suite podía ser vieja

| Campo | Contenido |
|---|---|
| **Categoría** | Proceso / reproducibilidad (§27, §28) |
| **Severidad** | **P2** — **YA CORREGIDO en esta misma sesión** |

1. `Flags-Obsoletos.ps1` y `--cotejar-conocimiento` existían desde la 93ª-octies con **0 referencias**
   en `CI.ps1`: dependían de que alguien se acordase.
2. El Nivel 1 corría `Core.Tests` con **`--no-build`**, y `src\Core.Tests` **no está en la .sln** ⇒ el
   Nivel 0 no lo recompilaba: la suite podía dar verde **sobre el binario de la última compilación
   manual**.

**Corregido y probado por su lado malo**: flag contradictorio inyectado ⇒ CI exit 1; corpus con la
legenda `v` permutada ⇒ 10 discrepancias / 17 grupos ⇒ CI exit 1; corpus ausente ⇒ omitido en amarillo
y CI verde. Detalle en PLAN_EJECUCION_94 §PASO 0.

---

## F-10 — Reproducibilidad: la corrida no registra el commit que la generó

| Campo | Contenido |
|---|---|
| **Categoría** | Reproducibilidad (§28 `REPRODUCIBILITY GAP`) |
| **Severidad** | **P2** |

Una corrida deja `corrida.log`, `Resumen_Corrida.csv/html`, `.quality.txt/json`, `.features.csv`,
`.decisions.json` y el plan documental. **No deja el commit de git, ni el hash de `politicas.json` /
`recetas-vistas-pke.json` / `calibracion-perfiles.csv` que la gobernaron.** Reconstruir «con qué
conocimiento se generó esto» exige inferirlo por fecha.

Esta sesión pagó el coste en pequeño: hubo que **verificar por hash** que un `.decisions.json` de la
referencia no cambiaba con el binario nuevo, porque nada en la corrida lo declaraba.

**Solución propuesta.** Un `corrida.meta.json` con commit, hashes de los 3 artefactos de conocimiento,
valores de los 24 flags y de los 15 knobs. Es baratísimo y cierra el GATE de reproducibilidad.

---

## Recuento

| Severidad | Nº | IDs |
|---|---|---|
| **P0** | **0** | — |
| **P1** | 3 | F-01 · F-02 · F-06 |
| **P2** | 5 | F-04 · F-05 · F-08 · F-09 (corregido) · F-10 |
| **P3** | 2 | F-03 · F-07 |
| **P4** | 0 | — |

**No hay P0**: no se ha encontrado ningún mecanismo que contamine directamente un plano ya generado.
Los tres P1 son, los tres, **huecos de decisión** (falta un propietario o falta un gate), no errores de
cálculo. Y los tres estaban ya insinuados en la documentación del proyecto: la auditoría los convierte
en estructura, no los descubre de cero.
