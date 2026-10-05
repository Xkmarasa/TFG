# RESUMEN DE LA 98ª Y PLAN DE LA 99ª

> Escrito el **2026-08-03** durante la 98ª (sesión larga, 5 entregas de análisis del usuario).
> ⚠️ **HISTÓRICO — foto de la 98ª (sellado en la 29ª, D3)**: para el estado vigente,
> [CONTEXTO_PROYECTO.md](CONTEXTO_PROYECTO.md) y [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md).
> Sus cifras y estados son de su tanda; sirven de bitácora, no dirigen trabajo.
> Lo anterior: [RESUMEN_97_Y_PLAN_98.md](RESUMEN_97_Y_PLAN_98.md).
> Regla que gobernó el día y queda de doctrina: **OBSERVAR ANTES DE RESTRINGIR** (PENDIENTES §7).

## PARTE 1 — IMPLEMENTADO (todo con build 0/0 · suite 77 bloques · detector de flags OK)

| Qué | Motivo / evidencia |
|---|---|
| **Banco REGENERADO** desde `20260731_141954` (25 planos, incluye el conjunto) + **gate R1 del canario armado** (`banco-behaviour.csv`: 84·75·88·88) | Orden del usuario (0.1 adoptada): las reglas de ancla rescatan unión real (E01 6/15→9/15); su precio deja de ser veto y pasa a defecto visible |
| `structure.minimum_edge_model_cm` y `layout.max_stagger_attempts` en el **binder** | §15 del plan de separación (calibrable por familia) y H2 (el alcance, medible) |
| **`ProConfidence`** (High/Medium/Low) por regla PRO + herencia en el Cap | 2ª entrega: no todas las reglas tienen la misma certeza; PRO-14/16 Low · PRO-03/04·05·09 Medium |
| **`--pro-corpus`** (`ProCorpusAuditor` + refactor `ExtractProfessionalFindings`) | El instrumento de «observar antes de restringir»: los MISMOS analizadores del QA sobre los .idw humanos |
| **P1 `DetailPlacementPlanner`** (Core puro, 4 casos de suite) + sobrecarga con origen + **`detail_origin_distance`** | Plan de detalles: el DÓNDE como preferencia con vía de escape (lección RowContract) |
| **Diagnóstico `[DetalleHueco]`** (qué mata cada candidata: vista/tabla/cajetín/borde) | Investigación P1.b: separar los casos A-D (hoja llena vs candidatas mal generadas) |
| Guardias reclasificadas en comentario (`DimensionBudgetLimit`, `MaxCopiesPerDimensionValue`) | §3/§7: guardia de seguridad ≠ regla de delineación |
| **4 documentos de plan**: [PLAN_SEPARACION_PLANNER_LAYOUT](PLAN_SEPARACION_PLANNER_LAYOUT.md) · [PLAN_DETALLE_DELINEANTE](PLAN_DETALLE_DELINEANTE.md) · adendas ARQUITECTURA §23 · conocimiento §6.12 | Las 5 entregas del usuario, cotejadas contra el código ANTES de implementar (la 93ª enseñó por qué) |

## PARTE 2 — DESCARTADO CON MEDIDA (nada se descartó por opinión)

| Qué | La medida que lo mató | Se reabre si… |
|---|---|---|
| **`EnableRowContract`** | Cruces E01 **8→11** (score 81→79); unión y Behaviour intactos. Coste sin válvula ⇒ el conflicto reaparece como cruce | El planner gana el paso 3 (subir de fila) o `RowViolationCost`≈800 |
| **Umbral de ancla 1,5 / 4,5** | 1,5: cruces +2 sin ganar unión · 4,5: idéntico con menos margen. **La unión fue INSENSIBLE al rango** | Solo si la calibración por familia lo mueve con medida |
| **PRO-\* al coste** (C6 del plan de legibilidad) | Corpus 227: **ninguna regla separa humano-limpio/motor-sucio** (familias 43 % humano vs 52 % motor · jerarquía ¡32 % vs 4 %! · desalineadas 44 % vs 0 %). Penalizar habría ALEJADO del estilo | Solo `pro-detalle-colocacion` quedó validada (3 % humano) — y ya es contrato duro |
| **Alcance 24 solo** | Banco rojo 5 planos: escapatorias lejanas baratas sin gradiente | — (era el control que aísla) |
| **Alcance 24 + confort 36** | P010 leader_max **237,2→237,2 idéntico**; `separacion_min` desplomada (23,1→**1,2 mm**): el gradiente apretó a las móviles y la exiliada siguió **bloqueada por la GEOMETRÍA** | El desbloqueo es de composición (detalle), no de precio ni alcance |
| **Confort intermedio 24** | Descartado SIN gastarlo: la métrica objetivo es inmóvil ⇒ cualquier precio solo gradúa el daño | — |
| **P1 activado** (`EnableDetailPlacementPlanner`) | A/B limpia: actuó 8/8 y eligió mejor donde había alternativas, pero la salida final fue **idéntica** — `single_free_candidate`: **la limitación es el CONJUNTO de 6 posiciones fijas, no la política** | ⭐ P1.b (candidatas alrededor del origen) — la política ya está validada y esperando material |

## ⭐ EL ORDEN DE LA 99ª (6ª entrega del usuario, tras la A/B de taladros)

> *«La A/B negativa no es un fracaso de la idea: es la prueba de que la decisión se toma en la
> capa equivocada»* — el selector repone lo que la receta recortó = un componente arreglando la
> decisión de otro. La cadena de vistas se cierra ANTES de P1.b/P2/P3 (no en paralelo).

1. **Ampliar el extractor de decisiones con las ORIENTACIONES de vista** (hoy `.decisions.json`
   solo guarda recuentos ⇒ el eje `vistas` del comparador es **CIEGO a intercambios** — Fijacion
   80 daba `vistas=100` con Lateral↔Superior cambiadas; «el juez tiene que VER el mecanismo»).
2. ✅ **Observación humano-vs-motor HECHA** (paso 1 implementado el mismo día: `ViewInfo.Orientation`
   + `DocumentFingerprint.OrthoOrientations` persistidos en `.decisions.json`, solo observación;
   mapeo de cámara Front⇒Y+ · Top⇒Z− · Right⇒X−). ⭐⭐ **El veredicto de Fijacion 80**: el humano
   compone **Right+Top** — TIENE la vista redonda (la regla geométrica `Geometry→Requirement`
   queda VALIDADA por el delineante) y conserva la Lateral. El motor exigió bien Top pero
   **sacrificó la víctima equivocada** (quitó Lateral, que el humano conserva, en vez de Frontal,
   que el humano NI USA): el orden `Frontal>Lateral>Superior` es un dogma fijo, no una decisión
   por pieza. Y el corpus muestra composiciones humanas COMPACTAS (1-3 ortos, a menudo solo `X−`)
   frente al trío fijo del motor. ⇒ El ViewPlan necesita **importancia por pieza**, no tabla fija.
   ⚠️ Sigue vigente: `MatchesHoleView` no se convierte en `Required` automático.
3. ✅ **`ViewRequirement` FORMALIZADO y ViewPlan SEMBRADO (mismo día)**:
   `Core/Layout/ViewPlanner.cs` — `ViewRequirement(Orientation, Level, Reason)` con
   Required/Preferred/Optional/Forbidden, `Plan()` (taladros→Required con motivo ·
   composición→Preferred), `Unmet()` (el DÉFICIT se declara, jamás se «arregla» aquí) y 3 casos
   de suite. Cableado **OBSERVACIONAL** en `PartDrawingBuilder`: las necesidades se declaran
   SIEMPRE (`[ViewPlan]` en el log, salida intacta — la acción de reposición sigue gated al flag,
   que está OFF). El log medirá cuántas composiciones violan un Required — el dato del paso 4.
4. **Re-hacer la A/B de taladros como decisión de COMPOSICIÓN** (no como parche de reposición).
5. Solo entonces: P1.b (candidatas de detalle) → P2/P3.

## PARTE 3 — PENDIENTE, con su gate

1. ⏳ **Investigación P1.b** (corrida de observación con `[DetalleHueco]` lanzada): ¿por qué mueren
   5 de 6 candidatas en la config. final? → separa caso A (hoja llena ⇒ SheetPlan) · B (el buscador
   descarta pronto) · C (hay huecos que no son candidatas ⇒ P1.b) · D (huecos inservibles ⇒
   `AllowedPlacementZones`).
2. **P1.b** (gated a 1): generador de candidatas alrededor del origen sobre `SheetOccupancyGrid`,
   sin convertir cualquier hueco en candidato. Salida tipo «Candidates: 1..N — free/blocked-by —
   Selected — Reason».
3. **P2/P3 detalles** (gated a P1.b): `DetailCandidate` + `DetailReason` + `detail_blocking_reason`
   → contenido semántico.
4. **El objetivo principal**: separación con **AUTORIDAD EXCLUSIVA** por capa (tabla en el plan) +
   los contratos `Requirement` ANTES que más reglas + QA→diagnóstico causal. **⛔ MORATORIA**: no
   se afina más el `DimensionLayoutOptimizer` hasta que la cadena esté limpia.
5. **A/B baratas en cola** (no bloqueadas): 0.4 taladros (predicción escrita) · 0.5
   `MaxCopiesPerDimensionValue` 1→2 en Soportación (destino final: `RepetitionPolicy`) · E9
   re-medido con regrid.
6. Auditoría: R2 (DocumentPlan a conjunto) · R3/F-06 (quién decide qué cota) · R5 (instrumentar el
   borrado) · R6/R7 (recuento antes de regla).
7. Decisiones del usuario sin fecha: B1/B4/B5/B6/B8 · sesión con el delineante (C0-C3).

## PARTE 4 — IMPLEMENTABLE YA (sin esperar veredictos ni decisiones)

| # | Qué | Estado (cierre de la 98ª) |
|---|---|---|
| 1 | **Investigación P1.b** | ✅ **CERRADA**: caso **C dominante con componente A** (P010: 0 libres de 6 en vueltas tempranas — Desarrollo+Iso+tabla+cajetín; la única libre siempre es la esquina LEJANA; hay huecos que las 6 posiciones no muestrean). Diagnóstico `[DetalleHueco]` cableado permanente. **P1.b confirmado como el paso correcto** → implementarlo es lo primero de la 99ª |
| 2 | **R5 — borrado instrumentado** | ✅ `[BorradoCota] '<texto>' — <motivo>` en el único embudo (`TryDeleteDimension`, 7 llamadores) |
| 3 | `DimensionSource` | 🟡 **PARCIAL declarado**: los 4 orígenes ya se loguean al crearse; el enum sin consumidor sería huérfano — consolidación con la fase B |
| 4 | **`PickOwnerView` → Core** | ✅ La regla del Ø redondo movida a `DimensionViewAssignmentPlanner` (`MatchesHoleView`, precedencia en el planner) + 3 casos de equivalencia en suite |
| 5 | **QA diagnóstico causal v1** | ✅ `LayerOf(categoría)` → seleccion/composicion/colocacion + estadística `diagnostico_capa` (capa dominante por peso). Atribución fina de bloqueos = P2 |
| 6 | A/B 0.4 (taladros) | ⛔ **NEGATIVA y revertida**: primer disparo real del gate R1 (exit 3). Fijacion 80 Doc 85→**68** (la reposición puso Superior; el humano usa Lateral); media −2 escondía −17. Re-probar como estado del ViewPlan o la atribución del Ø SOLA (PENDIENTES 0.4) |

## Estado del árbol al escribir esto

`e507f05` sin pushear · 96ª-98ª sin commitear (sin orden) *(⚡ 04-08: RESUELTO — `796ff97` commiteado y pusheado)* · build 0/0 · suite **77 bloques** ·
detector OK (34 flags · 20 knobs · 24 docs) · banco VERDE sobre su referencia nueva · corridas de
la 98ª: `070403` (RowContract ON, rechazada) · `074056`/`075131` (sondas umbral) · `081339`/`082420`
(alcance, rechazadas) · `085845`/`090855` (A/B P1) · observación `[DetalleHueco]` en curso.

## ACTUALIZACIÓN — 99ª en curso (03-08, tarde)

- **Pasos 1-3 del orden de la 99ª: HECHOS** (ver arriba, marcados ✅). Detalle: HISTORIAL_TANDAS_3.
- ⚠️ **Incidente de método propio**: un filtro de salida (`-Last 2`) se tragó un error de build del
  proyecto Inventor → suite verde (Core.Tests no lo referencia) + «control» con binario VIEJO
  (falso control: banco verde y cero `[ViewPlan]`). Regla reforzada: **builds de validación sin
  filtro + timestamp del binario verificado**. El control real se relanzó con binario comprobado.
- 🪧 **Orden del usuario**: `EnablePartInfoTable = false` — la banda de información de pieza NO se
  coloca en fabricación hasta nueva orden (mecanismo conservado entero; `RecreatePartInfoTable`
  devuelve null = camino «sin tabla» preexistente). ⚠️ Cambia la salida ⇒ su corrida dirá el
  efecto en el banco; si regresa, el rojo es PRECIO DECLARADO de la orden, no un defecto.
- 📚 **Desglose documental EJECUTADO**: HISTORIAL_TANDAS_2 **sellado** (~330 KB) y
  **HISTORIAL_TANDAS_3** abierto. Y **CONTEXTO desglosado el mismo día por orden del usuario**:
  CONTEXTO_PROYECTO **1.941 → ~240 líneas** (Qué es · Estado vigente · tabla ⛔ · Revalidación ·
  Cómo ejecutar · Operativa · Referencias) + **CONTEXTO_HISTORICO.md** (28 secciones, 1.724
  líneas de registro, excluido del detector como bitácora — mismo criterio que el HISTORIAL).
  Tabla ⛔ verificada intacta; preámbulo actualizado a los tres tomos. *(El plan original decía:)*
  dejar en CONTEXTO_PROYECTO solo lo VIGENTE (Qué es · Estado · tabla ⛔ · Cómo ejecutar ·
  Operativa · Referencias, ~400 líneas) y mover a `CONTEXTO_HISTORICO.md` todo lo marcado
  «registro histórico / RESUELTO» y los bloques RESULTADOS AUTOMATICOS (~1.500 líneas). Hacerlo
  al ABRIR una sesión (no a mitad): es cirugía de referencias y la tabla ⛔ debe seguir donde la
  memoria y los docs la citan.

## 7ª ENTREGA (99ª, cierre) — veredicto sobre la tabla y el contrato del SheetPlan

- **La tabla se queda EXPERIMENTAL**: ni re-referenciar banco, ni reactivar, ni «esperar» como
  decisión — el rojo de 4 planos es precio declarado y el resultado es **dato de diseño del
  SheetPlan** (la tabla era un obstáculo estructurador: su franja ordenaba sin autoridad).
- **El roadmap NO se desvía**: 4) re-A/B taladros como composición → 5) P1.b/P2/P3 → **6) SheetPlan
  con `SheetZone`** (ZoneType·Bounds·Owner·Priority·Allowed/ForbiddenContent·Reserved; InfoZone,
  DimensionZone, ViewZone, DetailZone, TitleBlockZone) — contrato completo en
  PLAN_SEPARACION_PLANNER_LAYOUT §🗺️.
- ⭐ **La síntesis de la tanda**: tabla, taladros, vistas y detalles revelaron EL MISMO defecto
  desde ángulos distintos — composición sin autoridad explícita. La cadena
  DocumentPlan→ViewPlan→DimensionPlan→DetailPlan→SheetPlan→Layout es el camino; no más
  heurísticas al optimizador.

## 8ª ENTREGA (99ª) — LA FASE 99: auditoría de autoridad y el orden congelado

> *«El sistema todavía empieza a mover cosas antes de haber decidido qué plano quiere construir.»*
> El proyecto se CONGELA en este roadmap; P2/P3 fuera hasta nueva orden.

| # | Paso | Estado |
|---|---|---|
| 99.1 | **Auditoría de autoridad** → **[AUDITORIA_AUTORIDAD.md](AUDITORIA_AUTORIDAD.md)** | ✅ **HECHA el mismo día**: composición de vistas con **5 decisores**, importancia de vista **×3 y dogmática**, dónde-detalle **×3**, hoja/zonas **sin dueño**, corrección **×4** — ⚠️ incluida **`EnableQaActionLoop` ON desde la 79ª** (el QA decidiendo cómo arreglar = violación literal; candidato nº1 a A/B cuando se levante la moratoria). Autoridades ya limpias: vista propietaria (Core) y el juicio QA/gates |
| 99.2 | **ViewPlan observacional completo** | ✅ **VALIDADO** (control `20260803_105734`: salida idéntica al estado experimental — los 4 rojos declarados exactos — y `[ViewPlan]` declarando Required+Preferred; el DÉFICIT se ejercitará en Soportación, el canario no tiene receta que recorte). Falta solo la señal de «importancia por pieza» (va con la batería de decisiones humanas). 🔄 antes decía: `[ViewPlan]` declara ya taladros-Required + receta-Preferred (traducida a orientación canónica) y el **DÉFICIT** cuando la receta recorta la vista exigida — «se declara, no se corrige». Control corriendo. Falta: importancia por pieza (señales del corpus) |
| 99.3 | **DimensionPlan observacional** (ownership · repetition · source) | ⏳ ownership ya en Core (98ª) · borrados trazados (`[BorradoCota]`) · falta `RepetitionPolicy` observacional y `DimensionSource` consolidado |
| 99.4 | **SheetPlan** (zonas · reservas · propietarios) | ⏳ contrato `SheetZone` especificado (PLAN_SEPARACION §🗺️); la tabla queda EXPERIMENTAL como evidencia |
| 99.5 | **P1.b** (CandidateGenerator + PlacementPlanner sobre hoja planificada) | ⏳ gated a 99.4: recibe zonas, no descubre espacio sobre la marcha |
| 99.6 | **A/B de composición** | ⏳ |
| 99.7 | **Optimizer como solucionador** — antes/después: medir cuántos problemas DE COMPOSICIÓN recibe | ⏳ |
| ∥ | **Batería de planos humanos por DECISIONES** (no coordenadas: cadenas, datums, funcionales, propietarias, porqué de cada detalle) | ⏳ paralela; el extractor de orientaciones (99ª paso 1) es su primera pieza |
| ∥ | **Revisión visual de 5 canarios** con LA PREGUNTA («¿qué habría decidido el delineante ANTES de la primera cota?») | 🙋 **del usuario** — lista y protocolo en AUDITORIA_AUTORIDAD §🔍 (corrida `20260803_103918`) |

## CIERRE DE LA FASE 99 (10ª entrega aplicada) — el estado conceptual final

| Paso | Veredicto |
|---|---|
| 99.1 ¿Quién decide? | ✅ auditoría + mapa vivo + gate de 6 preguntas |
| 99.2 ¿Qué requeriría ViewPlan? | ✅ declara Required/Preferred con motivo, inocuo |
| 99.3 ¿Qué pasa con las cotas? | ✅ `[CotasPlan]` retrieved/finales/detalle + desglose de borrados por motivo (21 planos) |
| 99.4 ¿Qué zonas existen? | ✅ `[SheetPlan]` zonas de facto + `InfoZone:AUSENTE` declarada |
| 99.5 ¿QA interviene? | ✅ **durmiente-vigilado**: 0 disparos en canario Y Soportación (contador permanente = log `QA ACTIVO`; si algún día dispara, se convierte en sujeto de A/B automáticamente) |
| 99.6 ¿Quién recorta? | 🔴 **descubierto y ya observable**: dos fuentes de verdad (ViewPlan miraba `docPlan.AllowedViewNames`; el recorte vive en `ComputePartGridCells`). Nuevo `[Composicion] planificada → aplicada · decisores` + estadística `composicion_efectiva` — el prerrequisito de la re-A/B de taladros. **La unificación de autoridad es EL trabajo prioritario** |
| 99.7 ¿Hay mejores candidatas? | ⭐⭐ **A/B POSITIVA COMO EXPERIMENTO DE COMPOSICIÓN, SIN ADOPCIÓN** (10ª entrega): anillo 8×2 → P010 **75→84**, cruces 10→**6**, distancias 46,8/65,4/47,5 → **7,1/12,3/10,8**… y el leader_max INAMOVIBLE en todas las A/B previas **por fin se movió: 237,2→185,7 mm**. La hipótesis «el exilio era la posición del detalle» VALIDADA. ⚠️ Y el riesgo declarado apareció: `sep_min` 0,6 mm — el predicado no ve COTAS como obstáculo ⇒ P1.b definitivo necesita las zonas del SheetPlan (`DimensionZone`). Flag OFF; corridas A=`111747` · B=`113530`; inspección visual del usuario pendiente antes de cualquier producción |

**La frase que resume la fase** (corregida por la 11ª entrega): no se construyó el delineante
artificial — se desmontó el sistema hasta ver QUÉ decide de verdad. ⚠️ **La cadena completa NO
está demostrada**: lo demostrado es concreto — (a) el planner de detalle elegía bien pero no
tenía acceso a posiciones buenas (P1.b: material ≠ validez, y `sep_min 0,6` prueba que «libre ≠
válido»); (b) los 237 mm de leader no eran un fallo del optimizador sino un detalle en una región
conceptualmente mala — *arreglar en Layout una decisión de SheetPlan/DetailPlan*.

## ⭐⭐ FASE 100 — AUTORIDAD DE COMPOSICIÓN (11ª entrega; el orden congelado siguiente)

> **Regla de arquitectura CONGELADA**: *ningún optimizador puede solucionar mediante geometría una
> decisión que pertenece a una capa superior* (vista incorrecta/sobrante→ViewPlan · detalle mal
> situado→DetailPlan/SheetPlan · zona→SheetPlan · cota que sobra/falta→DimensionPlan · solape entre
> cotas válidas / texto cerca / leader algo largo→Layout). También en PENDIENTES §7.

1. **Unificar la autoridad de composición**: mapa de los 5 mecanismos (`EffectiveViewsForLevel` ·
   `BuildPartGridViews` · `ComputePartGridCells` · `MinimalViewsAllowed` · `MuteViewPruner`) y LA
   pregunta: *¿quién puede modificar cada decisión DESPUÉS de que ViewPlan la tome?* Respuesta
   «más de uno» = eliminar la duplicidad antes de seguir. `[Composicion]` es el instrumento.
2. **ViewPlan único dueño** de las vistas.
3. **Formalizar SheetPlan** (zonas con propietario).
4. **Zonas profesionalmente VÁLIDAS** («libre ≠ válido»: FREE · ALIGNED · WITHIN_ALLOWED_ZONE ·
   LEADER_ACCEPTABLE · NO_VIEW/DIMENSION/BORDER/TITLEBLOCK/SEMANTIC_CONFLICT — solo entonces
   compite la candidata).
5. **P1.b profesional**: `DetailCandidate` con AllowedPlacementZone · BlockReason ·
   CompositionCost · Professional validity — el anillo queda como experimento validado.
6. **Solo entonces**: re-A/B de taladros y detalles.
∥ **Fichas de los 5 canarios** (7 secciones; la 7ª es la que importa: «antes de colocar nada, el
delineante habría…») → FICHAS_CANARIOS.md, lado motor pre-rellenado.
⛔ P2/P3 y optimización agresiva siguen congelados.

## 12ª ENTREGA — LA FASE 100 GRANULAR (y la 100.1 ya ejecutada)

**Orden**: 100.1 instrumentar TODAS las mutaciones de composición → 100.2 mapa real de decisores →
100.3 ViewPlan autoridad única → 100.4 los demás pasan a señales/propuestas (Recipe=información ·
Hole=requerimiento · Grid=capacidad · Pruner=propuesta · Scale=restricción) → 100.5
CompositionPlan único → 100.6 SheetPlan formal → 100.7 validar P100/P010/P004/P019 → 100.8
recalibrar Layout → 100.9 re-A/B P1.b. **P100 = canario PRINCIPAL de la fase** (autoridad);
P010 queda para presión/detalle/representación. ⛔ Congelado: LocalPressure, HeatMap-política,
P1.b, QaActionLoop, P2/P3, reglas por-plano, `cruces_extension_contorno` como gate.

✅ **100.1 EJECUTADA**: `[Composicion]` es ahora TRAZA DE AUTORIDAD — snapshots por etapa
(planned → Receta → Taladros → E9 → applied), mutaciones atribuidas (`Receta −X · Taladros +Y…`)
y las métricas `composition_decision_mutations` + `authority_conflict` en cada informe. Los 20
hallazgos visuales quedan como REQUISITOS clasificados (Composición/Representation/Cobertura/
Layout-calibración/QA) en REVISION_VISUAL_CANARIOS — observaciones para descubrir decisiones,
no 20 reglas.

⚠️ **Incidente de método (y regla nueva)**: dos flips de flag con `Get-Content|Set-Content`
corrompieron el encoding de `DrawingLayoutHelpers.cs` (PS 5.1 lee UTF-8-sin-BOM como ANSI; 1.187
mojibake). Reparado con roundtrip cp1252/latin1 por línea (0 residuales, build limpio).
**REGLA: los fuentes solo se tocan con Edit/python — jamás con Set-Content.**
