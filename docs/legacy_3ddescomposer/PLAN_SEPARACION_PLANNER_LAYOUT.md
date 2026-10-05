# PLAN — SEPARACIÓN DE RESPONSABILIDADES: PLANNER / LAYOUT

> **Origen**: plan de cambio aportado por el usuario el **2026-08-03** (98ª), cotejado punto por
> punto contra el código real ese mismo día. Es la versión arquitectónica completa de la
> **directiva P5 de la 97ª** («la información se extrae o produce, se clasifica, ordena y
> jerarquiza, y sobre esos datos se hace la colocación y la escalada») — no la sustituye: la
> desarrolla. Inventario operativo: [PENDIENTES.md](PENDIENTES.md) §🏛️ y §0.
>
> **La tesis**: no eliminar reglas — **cambiar el lugar y el momento en que se aplican**.
> Las reglas que deciden QUÉ debe aparecer pertenecen al `DimensionPlan`; las que deciden DÓNDE
> colocarlo pertenecen al `Layout`.
>
> ## 📌 ESTADO (29ª, 05-08 — cotejo contra lo adoptado en la FASE 100)
> · **CAPA 4 (VIEW PLAN)** ✅ **REALIZADA Y EN PRODUCCIÓN**: `ViewAuthorityEngine` decide las
>   TRES rutas (100.5.3/5/6 adoptadas — PROBLEMA 1 cerrado) y es el ÚLTIMO escritor
>   (`mutations_after_resolution = 0`, 100.5.5-R1).
> · **CAPA 3 (DIMENSION PLAN)** 🟡 sembrada: matriz de cobertura + `DimensionPlanner` +
>   reasignación cota-a-cota (`EdgeKey`) miden y la supresión informada EJECUTA con gate de
>   conservación; el productor de cotas que faltan (R3/PASO 3) sigue pendiente.
> · **CAPA 5 (SHEET PLAN)** 🟡 arrancada por su gate: `[HojaPlan]` observacional + **S1/S1.1
>   ADOPTADOS** (la hoja se decide TRAS la composición; solo se crece si la PEOR vista gana ≥1
>   paso de hoja) — el «criterio propio» de esta capa empieza a existir SIN crear decisor
>   (PLAN_SHEETPLAN · ARQUITECTURA §28.1/§29.1).
> · **CAPA 6 (LAYOUT)** subordinada por contrato en pieza/estructura/chapa.
> · Lo que sigue vigente de este plan: §12 detalles (PLAN_DETALLE_DELINEANTE) · §18/§22
>   (el optimizador no decide supervivencia — vigilado por R5/[BorradoCota]) · el resto del
>   inventario en PENDIENTES.

## La arquitectura objetivo (capas 1-6)

```
CAPA 1 EVIDENCE        Snapshot + Retrieved + Features + Relationships
CAPA 2 UNDERSTANDING   Clasificación · semántica · tags · features
CAPA 3 DIMENSION PLAN  required/preferred/optional/forbidden · vista propietaria ·
                       repetición · cobertura · generadas · candidatos a detalle
CAPA 4 VIEW PLAN       vistas por cobertura de información, no por receta fija
CAPA 5 SHEET PLAN      tamaño de hoja y escala CON CRITERIO PROPIO (hoy: emerge de la escalada)
CAPA 6 LAYOUT          solo «¿cómo lo coloco legible?» — jamás decide qué información lleva el plano
                       → QA → Behaviour → Calibración
```

## El principio rector que este plan añade (y la medida lo avala)

**El optimizador no debe decidir qué cotas sobreviven** (§18) y **el layout jamás decide qué
información necesita el plano** (§8/§22). Coincide con lo ya medido tres veces: decidir la
composición ANTES de acotar pierde cotas (RecipeBudget, E9, poda previa v1) y el cuello de botella
ACTUAL es de espaciado/legibilidad, no de selección (§19) — el frente de COMPOSICIÓN de
[PLAN_LEGIBILIDAD_COTAS.md](PLAN_LEGIBILIDAD_COTAS.md).

---

## ⭐⭐ 4ª ENTREGA DEL USUARIO (98ª, tarde) — LOS 6 PROBLEMAS ESTRUCTURALES Y EL OBJETIVO PRINCIPAL

> El diagnóstico que ordena todo lo anterior: *los módulos son buenos; el problema es **quién tiene
> autoridad sobre qué decisión y en qué momento***. Hoy el sistema hace «generar → intentar colocar
> → arreglar → escalar → comprobar»; debe hacer «**entender → planificar → componer → colocar →
> verificar**». Y cada problema tiene ya su evidencia en nuestras A/B:

| # | Problema estructural | Evidencia medida que lo confirma |
|---|---|---|
| 1 | **La hoja se decide demasiado tarde**: es consecuencia del éxito del layout, no decisión de composición (SheetPlan) | §22.4: la poda previa cambió dónde el plano «ya cabe» y perdió la hoja A2 que daba sitio a las cotas de unión |
| 2 | **DocumentPlan no cierra las vistas de verdad**: `HoleViewSelection` «repone» vistas después ⇒ falta el `ViewPlan` con estados (Main/Required/Preferred/Optional/Forbidden). Taladros debe ser `Optional→Required` y volver al planner, no un parche posterior | El propio flag 0.4 quedó como salvaguarda «esperando su caso» — señal de capa ausente |
| 3 | **Las cotas se producen demasiado pronto**: Retrieve→filtrado→dedup→layout es un embudo que obliga al layout a resolver problemas ya decididos | Las tres A/B negativas de composición (RecipeBudget · E9 · poda previa) |
| 4 | **`MaxCopiesPerDimensionValue=1` es una prohibición donde debía ser preferencia**: el mismo «20» puede ser posición de agujero Y longitud Y distancia de montaje — información distinta con igual número. Destino: `RepetitionPolicy` (Forbidden/Allowed/Preferred/Required) en QUALITY, no en SELECCIÓN | El corpus: humano repite 37 % vs motor 12,5 %; `agrupaciones` suspende en los TRES proyectos (63·57·52) |
| 5 | **«La primera vuelta donde cabe» decide el plano**: factible ≠ la composición que elegiría un delineante. Objetivo: generar candidatas factibles → evaluar composición → elegir la mejor | TODO el historial reciente encaja: RowContract (el layout no podía cambiar la composición ⇒ cruce), alcance+confort (la cota seguía bloqueada), detalles (redistribuir información SÍ es el mecanismo correcto) |
| 6 | **El QA verifica pero no participa en decidir**: con candidatas A/B/C se podría puntuar preferencia profesional ANTES de guardar (el QA final sigue independiente) | El QA ciego a la poda (97ª) fue el caso extremo del mismo defecto |

**🎯 OBJETIVO ARQUITECTÓNICO PRINCIPAL (fijado por el usuario):** separar definitivamente
`DocumentPlan → ViewPlan → DimensionPlan → SheetPlan → Layout`. **⛔ MORATORIA sobre el
optimizador**: hasta que esa cadena esté limpia, no se invierte en afinar
`DimensionLayoutOptimizer` — el riesgo es seguir usando el layout para resolver decisiones de
composición (exactamente lo que RowContract, confort y alcance midieron en negativo). P1/P2 del
plan de detalles SÍ siguen: son composición, no layout.

### ⚠️ Las tres salvaguardas de la 5ª entrega (98ª) — cómo NO ejecutar la separación

**1. AUTORIDAD EXCLUSIVA, no cinco módulos pasándose objetos.** El riesgo declarado: una
arquitectura aparentemente limpia que siga tomando las mismas decisiones en otro sitio. La pregunta
de cada capa es *¿qué decisión tiene autoridad EXCLUSIVA aquí?*:

| Capa | Autoridad exclusiva |
|---|---|
| `DocumentPlan` | Qué información debe contener el documento |
| `ViewPlan` | Qué vistas/representaciones son necesarias |
| `DimensionPlan` | Qué requisitos de acotación existen y cómo se representan |
| `SheetPlan` | Cómo se compone la hoja para alojar todo lo anterior |
| `Layout` | Cómo resolver ESPACIALMENTE esa composición |
| `QA` | Si el resultado cumple — **no decide cómo arreglarlo** |

**2. El concepto `Requirement` ANTES que más reglas** — la lección RowContract generalizada:
*nunca una restricción sin la política que diga qué hacer cuando entra en conflicto*. Los tres
contratos a introducir (metadatos primero, consumo gated):
`DimensionRequirement` (Value · SemanticRole · ManufacturingImportance · Priority · AllowedViews ·
PreferredView · Representation · CanMoveToDetail · **CanRepeat**) ·
`ViewRequirement` (Function · Required/Preferred/Optional/Forbidden · **Reason**) ·
`DetailCandidate` (Reason · Content · SourceDimensions · Confidence · PreferredOrigin ·
AllowedPlacementZones).

**3. El QA evoluciona a DIAGNÓSTICO CAUSAL**: no «score 90, 3 cruces, leader 237» (qué salió mal)
sino «FAILURE → composition blockage → required dimension sin owner view válida → detail candidate
disponible» (**qué decisión anterior fue incorrecta**). `QualityDiagnosisEngine` (62ª) es la
semilla; el destino es que el diagnóstico apunte a la CAPA responsable.

### Protocolo de validación de P1 (antes de tocar P2/P3)

P1 debe demostrar UNA cosa concreta: *¿cambiar la posición del detalle modifica realmente el
problema?* Tabla A/B específica de P010: distancia detalle-origen · leader máx · auxiliar
problemática · cruces · separación mínima · score · warnings · banco · gate R1 — **más
`detail_blocking_reason`** (por qué mejora o no mejora; p. ej. `intermediate_dimension_stack` vs
`none`). Y **mirar el plano VISUALMENTE además de las métricas**: se valida una decisión de
composición, no solo una cifra geométrica. ⛔ No se asume que P1 es correcto por ser
arquitectónicamente correcto.

---

## 📌 EJECUCIÓN DEL PLAN A 03-08 (cotejo contra PENDIENTES; las fases A-D de abajo, marcadas)

- **Fase A**: A.1 umbral de ancla ✅ (3,0 por descarte, 0.2 cerrada) · A.2 MaxCopies ⏳ (0.5;
  destino `RepetitionPolicy`) · A.3 taladros ⛔ como parche (R1 exit 3) → ⭐ **superado por el
  árbitro 100.3** (positivo/OFF/candidato a adopción).
- **Fase B**: B.4 `PickOwnerView`→Core ✅ **HECHO** (regla del Ø en `DimensionViewAssignmentPlanner`
  con equivalencia probada) · B.5 `DimensionSource` 🟡 parcial (`[CotasPlan]` consolida; etiqueta
  formal pendiente) · B.6 R5 ✅ **HECHO** (`[BorradoCota]` por motivo, embudo único) — R3 sigue
  (PENDIENTES §2, absorbido por DimensionPlan).
- **Fase C** (tras el gate observar-antes, que EVITÓ el error PRO-al-coste): §5 tiers →
  ✅ **`ViewRequirement` + `Resolve()` implementados y VALIDADOS** (100.3: gate R1 = línea base;
  Fijacion 80 Doc 85→85) · §12 detalle → plan propio (PLAN_DETALLE_DELINEANTE; P1/P1.b positivos
  sin adopción) · §11 señal R por modelo · §14 round-robin · §2 ALIGN A1: ⏳ pendientes/congelados.
- **Fase D (SheetPlan)**: contrato `SheetZone` especificado (§🗺️) + `[SheetPlan]` observacional
  emitiendo zonas de facto + **`CompositionPlan` modelado con Purpose por vista** (100.5.1-2,
  suite 80 — sin consumidores aún, candidato a frontera). La ejecución sigue el orden de
  **[PLAN_GOBIERNO_AUTORIDAD.md](PLAN_GOBIERNO_AUTORIDAD.md)** (18ª entrega), que asume el mando
  operativo de esta fase.

## COTEJO PUNTO POR PUNTO CONTRA EL SISTEMA REAL (verificado en código, 2026-08-03)

Leyenda: ✅ YA EXISTE · 🟡 PARCIAL (existe la pieza, falta moverla/consumirla) · 🔨 IMPLEMENTAR
(cambia salida ⇒ su A/B) · 📝 HECHO HOY (98ª, sin cambio de salida).

| § | Propuesta del plan | Estado real | Veredicto |
|---|---|---|---|
| 1 | Separar SELECCIÓN / PLANIFICACIÓN / COLOCACIÓN | `DocumentPlan` existe y ya TRANSPORTA decisiones (política de detalles consumida desde la 64ª; `DimensioningStrategy` desde la 86ª); pero selección/asignación/detalle siguen DENTRO de `PartDimensionPipeline` | 🟡 la dirección ya es esta; falta migrar consumidores |
| 2 | `Retrieve` = **candidatos**, no verdad documental | Hoy Retrieve ES la fuente (por eso 3,5 vs 8,3 cotas). El contrapeso existe a medias: `ContourDimensionPlanner` (ejes de envolvente que faltan), radiales/Ø generados, y **ALIGN A1** (generar las que faltan) está desbloqueado y pendiente | 🟡 el concepto; 🔨 el generador de requisitos (= ALIGN A1/F24) |
| 3 | `DimensionBudgetLimit=120` = **guardia**, no regla | Ya funcionaba como guardia (críticas jamás se recortan, descarte declarado). Reclasificado en su comentario | 📝 HECHO ([PartDimensionPipeline.cs:150](../src/Inventor/PartDimensionPipeline.cs)) |
| 4 | Clasificación ≠ decisión documental | Ya separadas: `DimensionClassificationEngine` (qué es) vs `FilterBySemantics` del perfil (si va en ESTE documento) | ✅ |
| 5 | Tiers `Required/Preferred/Optional/Forbidden` en el plan; el layout los respeta con costes, no los descubre por pesos | Hoy: `ShouldBeOmitted` (≈Forbidden) + `IsCritical`+suelo semántico ≥3 (≈Required, vía peso). No existe el tier EXPLÍCITO en un `DimensionPlan` | 🔨 — y es donde se REUTILIZA el RowContract (ver abajo) |
| 6-7 | `MaxCopiesPerDimensionValue` = límite de seguridad; la regla real es «se repite si hay razón documental» (37 % humano vs 12,5 % motor) | El knob existe (97ª) como palanca bruta; la decisión por razón documental (identidad+propósito+rol de vista) no existe | 📝 comentario reclasificado · 🔨 la A/B 1→2 sigue siendo el paso barato (PENDIENTES 0.5) · 🔨 `RepetitionPolicy` del plan es la versión buena, entrenable con los 227 |
| 8 | `PickOwnerView` sube al planner (asignar vista = decisión documental) | Vive en `PartDimensionPipeline` ([:874](../src/Inventor/PartDimensionPipeline.cs)) sobre objetos COM. La regla del Ø redondo (97ª) se queda — cambia QUIÉN la ejecuta | 🟡 refactor puro posible (extraer criterio a Core con test de equivalencia), consumo idéntico |
| 9 | Validación geométrica ≠ decisión | Ya es así: `ValidateAgainstGeometry` solo valida (0,01 cm) | ✅ |
| 10 | Categorías de origen: `Retrieved/Derived/RequiredGenerated/DetailGenerated` | Los cuatro orígenes EXISTEN de facto (retrieve, radiales/abanico, contorno/blank, detalle) pero sin etiqueta común de origen | 🟡 etiqueta = metadato puro, sin A/B; el flujo «requisito→¿existe?→generar» es ALIGN A1 |
| 11 | R por curvatura: criterio de ingeniería, no «≥10 cm en papel» | `RadialCandidatePlanner.LargeCurvatureMinRadiusCm=10` es papel-driven — el MISMO defecto conceptual que el umbral de ancla en papel (§22.5, corregido en la 97ª) | 🔨 pasar la señal a modelo/feature; el tamaño en papel queda como señal secundaria |
| 12 | Detalle: densidad = señal, no decisión (`DetailCandidate → DetailPlan`) | `DetailClusterPlanner` decide por densidad pura (≥3 cotas, >0,35); el CONTENIDO (¿taladros? ¿tolerancias? ¿interfaz?) no pesa | 🔨 |
| 13 | Estructuras con arquitectura propia | Así es hoy (`StructurePositionPlanner`) | ✅ |
| 14 | Round-robin = fallback, no criterio; la vista se elige por comprensión/referencia/ambigüedad | El reparto es round-robin ordenado por punto medio ([StructurePositionPlanner.cs:93](../src/Core/Layout/StructurePositionPlanner.cs)); no hay criterio de «dónde se entiende mejor» | 🔨 |
| 15 | `MinimumEdgeModelCm` calibrable por familia/contexto | Era `internal static` suelto. **Añadido al catálogo del binder** (`structure.minimum_edge_model_cm`, rango 1,0-6,0 que cubre las sondas 1,5/4,5 del plan de la 98ª). La calibración del VALOR sigue pendiente (PENDIENTES 0.2) | 📝 HECHO ([CalibrationParameterBinder.cs](../src/Inventor/CalibrationParameterBinder.cs)) |
| 16 | AnchorWidening/RelocateOnCrossing: mantener, con frontera planner-elige-ancla / layout-coloca | Activas y medidas (unión E01 6/15→9/15). La frontera formal es parte de la migración de capas | ✅ mecanismo · 🟡 frontera |
| 17 | Poda de vistas por VALOR DOCUMENTAL, sin volver a la poda previa por estética arquitectónica | Exactamente lo medido: poda tardía + suelo ≥3 vigente; previa rechazada DOS veces. El plan lo confirma, no lo contradice | ✅ (y §22.4: la disyuntiva de hoja sigue sin decidir) |
| 18 | El optimizador recibe el plan CERRADO; no elimina cotas | Hoy el camino borra en varios sitios (redundantes, presupuesto, sacrificio de anclas) — mapeado en R3/F-06 («quién decide QUÉ cota») y R5 («instrumentar el borrado») de la auditoría | 🔨 = R3+R5, ya inventariados |
| 19 | No arreglar la legibilidad tocando la selección | Es la conclusión medida de la 96ª (H2: el alcance, no el precio) — el frente es PRO-* al coste + espaciado | ✅ doctrina vigente |
| 20-21 | Las 6 capas; `SheetPlan` con criterio propio | CAPAS 1-2 ✅ sólidas (Snapshot/Rules) · CAPA 3 🟡 (`DimensioningStrategy` describe, no manda) · CAPA 4 🟡 (`ViewIntentPlanner`+recetas+`MinimalViewPlanner` E9) · **CAPA 5 ❌ NO EXISTE** — la hoja emerge de «si caben las cotas» (§22.4) · CAPA 6 ✅ el optimizador ya es puro | 🔨 SheetPlan es EL hueco grande |
| 22 | Mantener todo lo listado | Coincide: nada de lo listado se toca | ✅ |

---

## ♻️ REUTILIZACIÓN DEL ROWCONTRACT (orden del usuario: tenerlo en cuenta)

La A/B del contrato de fila salió **negativa** (98ª: E01 `cruce-linea` 8→11, PENDIENTES §6), pero
la **maquinaria queda y es exactamente lo que la CAPA 3→6 necesita**:

1. **`Item.RowBandCm` (double?)** es el prototipo de *restricción blanda por cota que el planner
   emite y el optimizador respeta* — el mismo patrón que necesitan los tiers del §5:
   `Required` → coste alto de descarte/desplazamiento · `Preferred` → penalización media ·
   `Optional` → sacrificable. El campo nullable con `null` = sin contrato = comportamiento
   idéntico es el patrón de adopción segura ya probado.
2. **`RowViolationCost` acotado por la suite** (entre cruce 800 y solape 2000, el test fija ambos
   límites) enseñó el método para PONER PRECIO a cualquier contrato nuevo: el tier de una cota
   debe costar más que el defecto que evita y menos que el que provocaría.
3. **La lección de su A/B negativa es de diseño, no de descarte**: un contrato duro SIN vía de
   escape (el paso 3 del reparto — «si no hay sitio, el PLANNER sube la cota de fila» — no está
   implementado) convierte el conflicto en cruce. Cualquier tier futuro necesita su válvula en el
   planner antes de encenderse. No repetir el error.
4. `_rowContracted` (marcar cotas al crearlas) es el patrón para etiquetar el ORIGEN del §10
   (`Retrieved/Derived/RequiredGenerated/DetailGenerated`) sin tocar la salida.

---

## ORDEN DE EJECUCIÓN (cada 🔨 con su A/B; un cambio por corrida)

**Hecho hoy (98ª), sin cambio de salida:**
- 📝 §3 y §7: `DimensionBudgetLimit` y `MaxCopiesPerDimensionValue` reclasificados como guardias
  en su comentario (el detector de flags los coteja).
- 📝 §15: `structure.minimum_edge_model_cm` en el catálogo de calibración.
- 📝 Este documento (el mapa completo).

**Fase A — cerrar lo barato que ya está en PENDIENTES (sin arquitectura nueva):**
1. PENDIENTES 0.2 — calibrar `MinimumEdgeModelCm` (sondas 1,5/4,5; ahora también por familia).
2. PENDIENTES 0.5 — A/B `MaxCopiesPerDimensionValue` 1→2 (el parche barato del §7 mientras no
   existe `RepetitionPolicy`).
3. PENDIENTES 0.4 — A/B de taladros (la regla del Ø ya está donde el plan la quiere conservar).

**Fase B — la separación (refactors de equivalencia, corrida idéntica como criterio):**
4. §8: extraer el criterio de `PickOwnerView` a Core (planner puro + test de equivalencia);
   el pipeline lo consume. Salida idéntica por construcción.
5. §10: etiqueta `DimensionSource` en los metadatos (puro, informativo, alimenta R5).
6. §18: R3/F-06 + R5 de la auditoría — inventariar y centralizar QUIÉN borra cotas; el borrado
   se instrumenta ANTES de moverlo.

**Fase C — los planners que faltan (cambian salida ⇒ A/B cada uno):**

> ⚠️ **GATE previo a TODA la fase C (2ª revisión del usuario, 98ª): observar antes de restringir.**
> Ninguna regla/tier se convierte en coste sin medir antes en el corpus humano (`--pro-corpus`) si
> el delineante la respeta. El piloto ya tumbó una: mezclar familias aparece en el 83 % de las
> hojas humanas ⇒ el «PRO-03/04 al coste» habría sido un error. Detalle:
> [PLAN_LEGIBILIDAD_COTAS.md](PLAN_LEGIBILIDAD_COTAS.md) §2-sexies.

7. §5: tiers en el plan + costes en el optimizador (reutilizando el patrón RowBandCm, CON su
   válvula de planner — lección RowContract).
8. §12: `DetailPlan` por contenido (densidad como señal) — ⭐ desarrollado en plan propio del
   usuario (03-08): **[PLAN_DETALLE_DELINEANTE.md](PLAN_DETALLE_DELINEANTE.md)** (P1
   `DetailPlacementPlanner` → P2 candidatos con motivo → P3 semántica → P4 escala).
9. §14: criterio de vista para tramos de estructura (round-robin queda de fallback).
10. §11: señal de R/Ø por modelo, no por papel.
11. §2: el generador de requisitos (ALIGN A1/F24) — «¿existe? → reutilizar · no → generar».

**Fase D — CAPA 5 (la grande, tanda propia):**
12. `SheetPlan`: la hoja/escala con criterio propio. Prerrequisito medido: §22.4 — cualquier
    reordenación debe fijar la hoja ANTES, porque adelantar decisiones cambia dónde la escalada
    «ya cabe». Es la misma tanda que la directiva de no-regeneración (PENDIENTES §🏛️).

**Regla de cierre** (de [PLAN_EJECUCION_98.md](PLAN_EJECUCION_98.md) §🧭): predicción escrita →
un cambio por corrida → cierre plano a plano → el sujeto debe VER el cambio → lo adoptado se borra
de PENDIENTES, lo revertido va a §6 con su medida.

---

## 🗺️ EL CONTRATO DEL SHEETPLAN — `SheetZone` (7ª entrega del usuario, 99ª)

> **La síntesis que ordena la tanda entera**: la tabla, los taladros, las vistas y los detalles
> revelaron **el mismo defecto desde ángulos distintos** — varias partes del sistema intentan
> controlar la composición final **sin que exista una autoridad explícita sobre la composición**.
> No son reglas pequeñas mal calibradas: es la capa ausente.

**Evidencia acumulada (toda de la 98ª-99ª, medida):**
- La **tabla** era un *obstáculo estructurador*: quitarla (orden experimental vigente) liberó una
  franja que nadie gobierna → P010 94→75 con cruces 3→10, mientras P011/P016 suben a 100. El
  espacio sin plan no mejora nada.
- Los **taladros** reponían vistas fuera del plan (A/B negativa, Fijacion 80).
- Los **detalles** solo tenían 6 posiciones fijas y la libre siempre era la lejana (caso C).
- La **cota exiliada** de P010 no vuelve por precio ni alcance: su sitio es una decisión de zona.

**El contrato (cuando toque — DESPUÉS de ViewPlan/DimensionPlan, sin desviar el roadmap):**

```
SheetZone
    ZoneType · Bounds · Owner · Priority
    AllowedContent · ForbiddenContent · Reserved

InfoZone       owner=PartInfoTable   reserved=true   ← la franja que hoy está huérfana
DimensionZone  owner=DimensionPlan   allowed=Dimensions,Leaders
ViewZone       owner=ViewPlan        allowed=Views
DetailZone     owner=DetailPlan      allowed=Details ← las AllowedPlacementZones de P1.b
TitleBlockZone owner=SheetPlan       reserved=true
```

**Decisión vigente sobre la tabla (7ª entrega)**: NO se adopta ninguna de las tres salidas
(re-referenciar banco · reactivar · esperar) como definitiva — el estado queda EXPERIMENTAL con su
rojo declarado, y este resultado es dato de diseño del SheetPlan: la `InfoZone` existe aunque la
tabla no esté (reservada = la franja deja de ser tierra de nadie).
