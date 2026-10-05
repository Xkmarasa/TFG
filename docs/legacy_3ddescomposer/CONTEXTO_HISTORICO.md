# Contexto del proyecto — REGISTRO HISTÓRICO (desglosado en la 99ª, 2026-08-03)

> Secciones movidas desde [CONTEXTO_PROYECTO.md](CONTEXTO_PROYECTO.md) para que el documento de
> entrada quede con lo VIGENTE. Esto es registro: estados antiguos, planes ya ejecutados y
> resultados de corridas de julio de 2026. **Nada de aquí puede usarse para decidir hoy** — si
> contradice la tabla ⛔ de CONTEXTO_PROYECTO o PENDIENTES, ganan ellos.

---

## 📕 DOCUMENTOS RETIRADOS DEL ÁRBOL — registro único (creado en la 27ª, 2026-08-04)

> **Por qué existe esta sección**: cuando un plan se ejecuta ENTERO, se valida y su conocimiento
> queda escrito en otro sitio, el documento se retira — un plan cumplido que sigue en la carpeta
> se lee como trabajo pendiente y **dirige mal**. Aquí queda su acta: qué era, qué se ejecutó y
> dónde vive hoy su conocimiento.
>
> ⚠️ Las referencias antiguas del tipo *«ver PENDIENTES sección PLANES CERRADOS»* apuntan a una
> sección que la depuración de la 97ª eliminó (PENDIENTES solo guarda lo PENDIENTE, por su propia
> regla). **El registro de retirados es ESTA sección** — es aquí donde hay que mirar.

| Documento retirado | Cuándo | Qué era y qué se ejecutó | Dónde vive hoy su conocimiento |
|---|---|---|---|
| `PLAN_REFACTOR.md` | `fb9130c` | Refactor arquitectónico por capas (Core puro / Infrastructure / Inventor ejecutor / App) | COMPLETADO en código; la disciplina vive en las skills del proyecto y en ARQUITECTURA_SISTEMA.md |
| `PLAN_CALIBRACION_AUTOMATICA.md` | 54ª | Calibración automática por familia: vectores de características, biblioteca de referencia, `--auto-calibrar`, perfiles | EJECUTADO ENTERO (entrenado con los 227 planos humanos). Verbos vivos en CONTEXTO_PROYECTO §Cómo ejecutar · `calibracion-perfiles.csv` · registro en este documento (§PLAN DE CALIBRACIÓN AUTOMÁTICA) |
| `MAPA_RESULTADOS_NOCHE.md` | 94ª | Mapa de outputs de las corridas nocturnas para su análisis | Corridas analizadas y cerradas; su relato en HISTORIAL_TANDAS_2 |
| `PLAN_SIGUIENTE_SESION.md` | 94ª | Handoff de la 93ª-septies (cablear · validar · consumir · poblar) | Sus pasos 1-2 se ejecutaron (CRIT-D con productor · gate J2 duro); el handoff vigente es SIEMPRE [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md) |
| `contexto_ausente.md` | 94ª | Análisis nocturno de contexto ausente | Absorbido en PENDIENTES y en el mapa de autoridad |

**Revisión de retirada — 29ª (2026-08-05, orden del usuario)**: los 13 planes de la carpeta
revisados uno a uno cotejando con PENDIENTES §3 (fases pendientes de los planes vivos).
**Veredicto: NINGUNO retirable todavía** — el mismo de la auditoría de la 27ª, re-verificado tras
los cierres de la 28ª-29ª: Alignment (A2/A3/A5) · PLS (1/4b/5b) · Profesor (P5/P7) · Scores
(J3/J4/J5) · Criterio (CRIT-P, DELTA-3/5, CRIT-E-resto) · PKE (P2/P5/P6/P3b-resto) conservan
fases pendientes con fila propia en §3; DETALLE_DELINEANTE (P1.b congelado + P2-P4),
LEGIBILIDAD_CHAPA (L1/L3/L4), LEGIBILIDAD_COTAS (F-05/R6-R7), SEPARACION (capas 3/5
incompletas), GOBIERNO_AUTORIDAD (problemas 2-5), SHEETPLAN (S2-S4, vivo) y EJECUCION_94/98
(fuente única de pendientes citados por nombre desde PENDIENTES) siguen dirigiendo trabajo.
**Lo marcado en esta pasada**: PROBLEMA 1 CERRADO en GOBIERNO_AUTORIDAD (las 3 rutas adoptadas) +
nota 29ª (hallazgo 4, S1/S1.1) · estado por capas en SEPARACION (capa 4 ✅ en producción) ·
actualización 29ª en LEGIBILIDAD_CHAPA (composición de chapa con dueño; L1 subordinado a B1-B4) ·
condición de reapertura de P1.b declarada en DETALLE_DELINEANTE · D2/D3 (sellos de
EJECUCION_94/98 y RESUMEN_98) cerrados el mismo día.

**Depuración — 30ª (2026-08-06, orden del usuario: «depura todos los planes y archivos con
componentes ya implementados y validados… todo lo eliminado referéncialo aquí»)**. Sigue sin
retirarse ningún documento entero: lo depurado son **secciones agotadas dentro de PENDIENTES**,
por su propia regla (*«al cerrar un punto, BORRARLO de aquí»*). Acta de lo borrado y su destino:

| Borrado de PENDIENTES | Qué contenía | Dónde vive hoy |
|---|---|---|
| **§1.7-bis completa** (tabla B1 · B1.2 · B2a · B2b · B3 · B4 · B3.1, 58 líneas → 27 de sello) | El frente «criterio de vistas para chapa plegada»: la sonda de plegado, el hallazgo de `FlatBendResults`, el CoverageMap del corpus, el resolutor `Required` por eje y el lector de cónicas | **HISTORIAL §30ª (1-8)** (relato y números de las corridas) · **ARQUITECTURA §30.1-30.3** (mecánica) · las **dos reglas de método** («no responde» ≠ «no existe» · leer antes que reglar) se conservan EN el sello, porque sobreviven al frente |
| **§1.7 — filas S0 · S1 · S1.1** | La validación plano a plano de S1, la causa estructural (`tryGrowViews` dentro de `if (fits \|\| !canGrow)`) y la válvula RUIDO/INFORMACIÓN | **HISTORIAL §29ª-1/2/3** · **ARQUITECTURA §29.1** · PLAN_SHEETPLAN §5. Los dos flags están ⚡ADOPTADOS y su descripción vive en el código |
| **§1.7 — filas S2 y S3** (las dos largas, con toda su evidencia) | El umbral hipersensible y el criterio de parada de la escalada | **HISTORIAL §30.9-30.12** · **ARQUITECTURA §30.4-30.5** · PLAN_SHEETPLAN §5. **Los dos cerrados EN NEGATIVO** — se resumen en §1.7 con la razón, para que nadie los reabra sin cambiar condiciones |
| **§GATEADOS — fila «Adoptar `EnableSheetMetalCompositionAuthority`»** | Esperaba orden desde la 28ª… **estando ya adoptada** | Marcada como ADOPTADA en su sitio (fila conservada por su evidencia de A/B) |

⚠️ **Y una CORRECCIÓN, no una depuración** (la más importante de la pasada): PENDIENTES afirmaba
que la deuda sin medir del **techo 1** «hoy solo NO afecta porque el flag 100.5.6 está OFF» —
**ese flag lleva `true` desde la 28ª**, así que la deuda estaba **viva y en producción** mientras
el documento la daba por inerte. Corregido en su fila. Es el mismo patrón que motivó
`Flags-Obsoletos.ps1`, y el detector **no puede cazarlo** porque la frase no es una tabla
`flag = valor`.

**Cerrado también en esta pasada**: **C2** (§1.8) — el déficit de ortogonales en chapa deja de ser
una hipótesis sobre P008 y pasa a medida: **9 pares, el motor por debajo en los 9**. Y
`EnableHoleViewSelection` queda documentado como **inerte por construcción** (trampa de medida),
listo para borrado con su orden.

## Estado consolidado (2026-07-14, tras tandas 46ª-52ª — detalle en HISTORIAL)

- **Arquitectura completa en planner/executor**: pieza (32ª-35ª), estructura (37ª), rejilla
  estándar (50ª). Todas las decisiones en Core con tests; la capa Inventor ejecuta COM.
- **Calidad medida**: los peores planos pasaron de {66-72} a {96-98}; mínimo global ≈ 90.
  Infraestructura de validación: comparador de corridas + banco de pruebas versionado
  (`--banco`, mantener-o-mejorar) + métricas de presentación informativas + asesor de
  calibración cableado a la salida del banco.
- **Perfiles de plano** (46ª-51ª): `IPlaneProfile` completo (filtro semántico, QA, Views/
  Export/Balloons/Details/Sections/Style, AllowCategory/ForceDetailFor/PriorityOrder) con
  perfiles Manufacturing, SheetMetal, Structure, Inspection y ProfessionalAssembly (conjunto
  con sección A-A — semántica COM de `AddSectionView` VALIDADA por miniproyecto).
- **Semántica de cotado** (51ª): clasificador que eleva sobre clasificación+tags (tolerancia,
  rosca, envolvente, funcional vía `cotas-funcionales.csv`); las críticas llevan suelo de peso
  3,0 en el optimizador (`EnableSemanticLayoutPriority`).
- **Multi-arranque con guardia QA-alineada** (47ª) — nunca compra cruces con ahorros
  invisibles. **Tabla de información**: obstáculo SÓLIDO (ninguna línea la cruza) y SIEMPRE a
  pie de página (suelta Ref.→Masa→Descripción antes de subirse al cajetín).
- **Activo CON GUARDIA** (corregido en la 97ª): peldaño de redistribución de escala
  (`MaxScaleReductionRungs = 1` — y los cinco perfiles de `calibracion-perfiles.csv` llevan
  `layout.max_scale_reduction_rungs=1`). El net-negativo medido en la 66ª (cruces con figura a
  1:100) es lo que motivó la **guardia** `DimensionLayoutOptimizer.AcceptScaleReduction`, no un
  apagado: el knob lleva `1` en todo el histórico de git disponible. **Durmiente**: reutilización de vistas
  (PartGrid-only; las multi-vuelta del banco son chapas). P019 96 cerrado como no-accionable
  (sus cruces nacen en el arranque 0, no del multi-arranque).
- Commits/tags `tanda-35`…`tanda-54` (gate del lote 51-54 cerrado en `80f9113`) · suite en
  verde (34 bloques al cierre de la 54ª) · build 0/0.

## ✅ 55ª-59ª TANDAS (2026-07-20, modo autónomo) — v2 COMPLETA + v3/v4 en v1

Encargo del usuario ejecutado sin intervención ("termina el plan2, pasa al 3 y al 4"). Detalle:
HISTORIAL §56ª-59ª y bitácoras de plan_evolucion2/3/4. Cada tanda validada con corrida
IDENTICAS vs `20260720_113107` + banco exit 0 + commit/tag (`tanda-55`…`tanda-59`).

- **plan_evolucion2 (v2): COMPLETO — 9/9 fases en v1+** (55ª-57ª): perceptuales
  (entropía/contraste), asesor completo, huecos fríos del heatmap, detalles por saturación
  local, patrones POR FAMILIA (+4 métricas de posición), presión en la asignación cota→vista,
  Document Planner («[Plan documental]» por plano) y bucle QA ACTIVO con guardia.
- **plan_evolucion3 (v3): F1+F5+F8 en v1** (58ª): **`conocimiento.csv`** — base de conocimiento
  acumulativa por corrida (score/debilidades/acciones/plan por plano); explicabilidad en el
  informe. Resto GATED con motivo (volumen, medida, segunda referencia).
- **plan_evolucion4 (v4): F1+F9 en v1** (59ª): perfiles Mounting/Installation/Commercial/
  General + kinds nuevos (selector cubre TODO) y **DraftingStandards** (norma como objeto con
  selección por proyecto). Resto GATED.
- **12 knobs calibrables** · suite 36 bloques · TODO apagado por defecto (corridas
  reproducibles). **Experimentos recomendados**: presión local vs confort (P010) → bucle QA
  activo → re-entrenar con 12 knobs (búsqueda por familia) → regenerar biblioteca
  (`--referencias-crear`) para dotar a los 227 de las métricas nuevas.

## 🧵 PLAN DE REANUDACIÓN (2026-07-20 ~16:30) — encargo del usuario, en 3 partes — ✅ CERRADO (2026-07-21 ~10:xx, otra sesión en paralelo)

Encargo: revisar alineación de TODA la documentación y corregirla. Estado final:
1. **Parte 1 — sincronización de .md del proyecto: ✅ HECHA** (commit `a3f7812`): enlaces
   rotos arreglados, secciones históricas del CONTEXTO marcadas RESUELTAS, ARQUITECTURA §7 con
   los 12 knobs y vigentes reales + adenda §11 (componentes 55ª-59ª), tablas de estado de
   plan_calidad/v3/v4 y "Lo que FALTA" del plan de calibración refrescados, nota en HISTORIAL §12.
2. **Parte 2 — revisión de IDES: ✅ HECHA**. Veredicto: `estructura.txt` y `plan..txt` etiquetan
   con precisión Vol. I = sistema actual / Vol. II = arquitectura futura, sin confusión real de
   alcance. Barrido de colisiones de nombre entre los 16 capítulos de vol2 (+ vol1) y `src/**/*.cs`:
   `DocumentPlan` (cap. 7) choca con el record real de `Core/Layout/DocumentPlanner.cs` (mismo
   nombre, forma distinta); `KnowledgeBase` (cap. 3 / vol1 doc2 §4.2) choca con
   `Core/Quality/KnowledgeBase.cs` (alcance muy distinto: CSV acumulativo puro vs. grafo de
   conocimiento); `QualityActionAdvisor` (cap. 9) es el único caso donde IDES referencia el
   componente real por nombre y define una ruta de integración correcta (adapter, sin reescribir).
   Resto de "Planners"/"Engines" del Vol. II: sin equivalente en el código actual (aspiracional
   puro). 2 contradicciones doctrinales confirmadas en vol1 (orden Optimización/QA no es idéntico
   entre doc1 §1.3, doc1 §3 y doc2 §5; dos modelos de aprendizaje distintos entre doc1 Principio 4
   y doc2 §4.9) — no bloqueantes, documentos en estado "Borrador".
3. **Parte 3 — HECHA**: `documentacion/IDES/00_Estado_de_partida.md` creado — tabla de mapeo
   concepto IDES → componente real → estado (Existe/Colisión/No existe), las 2 contradicciones
   doctrinales con cita de línea, y clasificación Conservar/Adaptar por componente. Próximo paso
   natural si se retoma IDES: Fase 1 de `plan..txt` (formatos canónicos), no más volúmenes
   conceptuales.

## 🧭 `pla_sematica.md` (2026-07-21) — plan de evolución de la semántica: Fases 1-5+7 HECHAS, Fase 6 GATED (60ª-61ª)

Propuesta nueva y separada de IDES/plan v4: convertir la semántica de "clasificador de
categorías" a "proveedor de decisiones de planificación" (roadmap propio, Fases 1-7).

- **Fase 1** (mantener el sistema actual): ya estaba cumplida.
- **Fase 2** (60ª): `SemanticRole` en `DimensionSemanticInfo` — metadato puro, sin consumidor.
- **Fase 3** (61ª): `SemanticRelationshipEngine` — descubre `RepeatedPattern` (cotas repetidas
  por texto+clasificación); único tipo de relación con señal real disponible sin geometría.
- **Fase 4** (61ª): `SemanticRecommendationEngine` — traduce `RepeatedPattern` → "Agrupar
  patrón" (confianza 1,0, determinista).
- **Fase 5** (61ª): `SemanticReportBridge`, CABLEADO REAL en `PartDrawingBuilder.cs` — vuelca
  patrones/recomendaciones como Estadísticas del `.quality.txt` (nunca incidencias, score
  intacto). NO integrado en `DocumentPlan` (se construye antes de que existan las cotas).
- **Fase 7** (61ª): `SemanticQualityRules` — regla de QA semántico lista en Core, a propósito
  **GATED** (no cableada en `DrawingQualityAnalyzer`: cambiaría el score sin corrida).
- **Fase 6 — NO IMPLEMENTADA, con motivo**: "Layout deja de decidir, solo organiza" reestructura
  el optimizador YA CALIBRADO (banco de 227 planos) — exige una corrida de validación que esta
  sesión no puede ejecutar (sin Inventor real). Ver `pla_sematica.md §16` (revisión de
  viabilidad completa del plan) y HISTORIAL_TANDAS_2.md §61ª.

Build 0/0, suite 37→41 bloques verde. Próximo paso si se retoma: decidir si se ejecuta la
corrida de calibración que habilitaría Fase 6/7 activa, o se deja así indefinidamente (es una
decisión de usuario, no técnica).

## 🧭 `pla_sematica.md` v3 (62ª, 2026-07-21) — el usuario sustituyó el plan por uno más ambicioso

Nueva versión del documento ("Semántica del Producto y reasignación de responsabilidades del
Layout"), con una Fase 5 que pide explícitamente lo que la v2 dejaba GATED (vaciar el Layout de
decisiones). Encargo: "vuelve a revisar pla_sematica y ejecuta el nuevo plan". Mismo criterio
aplicado de nuevo pese a la insistencia — el motivo técnico (no hay Inventor real para validar
un cambio que altera la generación) no cambia porque se repita la petición:

- **Hechas**: Fase 1 `ProductSemanticEngine` (método de fabricación desde `ComponentType`),
  Fase 2 `ProductRelationshipEngine` (componentes repetidos, reutiliza `PartGroupingEngine`),
  Fase 3 `DocumentationSemanticEngine` (compone Fase 2 + recomendaciones de cota de la 61ª),
  Fase 7 `QualityDiagnosisEngine` (explica la causa dominante de baja calidad).
- **Parcial**: Fase 4 (Planner) — motor listo, sin cablear: el `DocumentPlan` se construye antes
  de que existan las cotas, y la lista de componentes vive en otro momento del pipeline sin
  `QualityReport` a mano.
- **No implementada, con motivo**: Fase 5 (vaciar el Layout) — reestructura el optimizador YA
  CALIBRADO (banco de 227 planos); Fase 6 (QA semántico activo) — sigue GATED por el mismo
  motivo que la 61ª (cambiaría el score sin corrida).

Build 0/0, suite 41→45 bloques verde. Detalle completo: `pla_sematica.md` (estado por fase
anotado inline) y HISTORIAL_TANDAS_2.md §62ª.

**Actualización 63ª**: Inventor SÍ está instalado y en ejecución en esta máquina (PID 15940) —
corrige la suposición de que no se podía validar con una corrida real. El usuario, preguntado
explícitamente, pidió NO lanzar la corrida y en su lugar cablear lo ya construido: `DocumentPlan`
gana `Recommendations`+`WithRecommendations()` (2ª pasada, `Core/Layout/DocumentPlanner.cs`) y
`PartDrawingBuilder.cs` la usa de verdad — la Fase 4 del plan queda hecha para cotas (sigue sin
componentes, lista vacía documentada). Cero riesgo geométrico: la composición del plan sigue
decidiéndose antes, desde el perfil: solo se AÑADE información, nada que un ejecutor lea cambió.
Build 0/0, suite 45 bloques verde. Detalle: HISTORIAL_TANDAS_2.md §63ª.

**Actualización 64ª**: (1) Fase 4 componentes CABLEADA — `DrawingJob.PartsList` de los `pieceJob`
lleva las hermanas de la pieza (misma estructura / sueltas del nivel); `DocumentationSemanticEngine`
detecta componentes repetidos. (2) Fase 5 PRIMER PASO — la decisión de detalles se movió del
Layout al Plan: `DocumentPlan.DetailConfig` transporta la política (`ProfileDetailConfig`) y
`PartDimensionPipeline.Produce` la ejecuta en vez de leer `_profile.Details`. Activo por defecto
(el usuario rechazó el flag apagado), IDÉNTICO POR CONSTRUCCIÓN (plan = perfil, verificado por
test) → seguro sin corrida. Lo pendiente de Fase 5 (cambiar los VALORES/heurísticas, salida
distinta) sigue necesitando corrida. Build 0/0, suite 45 verde. Detalle: HISTORIAL_TANDAS_2.md §64ª.

**Actualización 65ª**: nuevo **Validation Framework v2** en `Core/Validation/` (plan_preubas.md
§8 + ARQUITECTURA §3.7): 7 bancos de prueba por capa. 4 de dominio puro funcionando con casos
semilla en cada build (Semantic/Planning/Decision/Layout), 3 con harness gateado a corrida
(Regression adaptador sobre `QualityBaseline`, ProfessionalReference vía `SimilarityEngine`,
Calibration). Casos semilla en `SeedValidationBanks.cs`. Lo no evaluable hoy (Función/proceso sin
motor; hojas reales sin corrida) se marca Skip, no Pass. Build 0/0, suite 46 verde
(`ValidationFrameworkTests`). Sin CI/CD (el §14 del v2 sigue siendo manual). Detalle:
HISTORIAL_TANDAS_2.md §65ª.

**Actualización 66ª (2026-07-22)**: `plan_preubas.md` ejecutado HASTA EL FINAL (encargo del
usuario). Niveles 0-1 en verde (build 0/0, suite exit 0); Nivel 3 sanity sobre `20260720_130517`
exit 0. **El experimento nº1 (presión local 150 como sustituto del confort) quedó MEDIDO Y
REVERTIDO**: la corrida `20260722_071403` dio `--banco` exit 1 con regresión QA-visible en P010
(94→88, 6 cruces-linea, warnings 6 > máx 3) aunque las métricas de estilo mejoraban — aplicado
el protocolo de la nota de activación: `LocalPressureCost = 0` (REVERT) y corrida de confirmación
`20260722_072308` → `--banco` exit 0 (24/24) y comparador vs `20260720_113107` **IDENTICAS**.
La referencia vigente y el banco NO cambian. La hipótesis "presión local sustituye al confort"
queda desacreditada con medida para Chapa a valor 150; el knob sigue calibrable ([0,400]) para
valores menores o por familia. Detalle: HISTORIAL_TANDAS_2.md §66ª.

**Actualización 67ª (2026-07-22)**: (1) HISTORIAL_TANDAS partido en dos
(HISTORIAL_TANDAS_1.md = tandas ≤50ª + referencia §1-§12, congelado; HISTORIAL_TANDAS_2.md =
51ª+, donde se appendea), enlaces de todos los .md actualizados. (2) **Validation Framework v2
CABLEADO ENTERO a datos reales — verbo nuevo `--validacion [carpeta] [--umbral X]`** (sin
Inventor): dominio puro + Regression (banco) + Layout sobre hojas REALES
(`RunOnVectors` sobre los `*.features.csv`; umbral del estado aceptado = 3 solapes) +
**ProfessionalReference contra la biblioteca de los 227**
(`ProfessionalReferenceLibraryAdapter`: nombre → similitud estructural ≤0,75 → Skip;
`DefaultMaxCost = 320` medido entonces — hoy `DefaultMaxCost = 440`: costes de la corrida
aceptada 22,4-311,0 con la biblioteca vieja; 424,9 al repuntuar con la de los 227). Primera ejecución
sobre `20260722_072308`: **TODO OK — 87 pass, 0 fail, 1 skip**. Sigue gateado con motivo: Banco
7 Calibration (exige parejas de corridas medidas), Banco 2 pleno (motores inexistentes), CI/CD.
Build 0/0, suite 46 verde (4 casos nuevos en `ValidationFrameworkTests`). Detalle:
HISTORIAL_TANDAS_2.md §67ª.

**Actualización 68ª (2026-07-22)**: **búsqueda POR FAMILIA implementada** (ampliación nº6 del
plan de calibración, la que el compromiso global de la 54ª pedía a gritos):
`Core/Calibration/FamilyParameterSearch.cs` (puro, testeado) + flag **`--por-familia`** de
`--auto-calibrar`. Cada familia corre SU optimización (coste = media de SUS planos, desde los
vigentes) y adopta SU punto; las generaciones se MEMOIZAN por punto canónico y se comparten
entre búsquedas (una generación → costes de todas las familias), así el coste real crece mucho
menos que familias×evaluaciones. `--evaluaciones` = presupuesto POR FAMILIA. Familia ausente en
un punto = coste máximo (nunca se adopta). El modo global queda intacto (sin flag = idéntico).
Build 0/0, suite 46→47 bloques verde (`FamilyParameterSearchTests`). **Pendiente su primera
corrida real** — el comando de A1 en PENDIENTES.md ya lleva `--por-familia`. Detalle:
HISTORIAL_TANDAS_2.md §68ª.

**Actualización 69ª (2026-07-22)**: **CI/CD implementado** (§14 del Validation Framework v2 —
era el punto D8 de PENDIENTES) en 3 capas honestas: (1) `.github/workflows/ci.yml` — GitHub
Actions contra el remoto `Xkmarasa/3DDescomposer`: build de Core+Core.Tests con `-warnaserror` +
suite de 47 bloques en cada push/PR (solo DOMINIO: las capas COM exigen el interop local de
Autodesk y no compilan en un runner); (2) **`tools/CI.ps1`** — pipeline local completo: build
sln 0/0 → suite → `--banco` → `--validacion` sobre la corrida completa más reciente, con
GUARDIA que aborta si Inventor/Desktop están abiertos (regla 50ª — se estrenó bloqueando de
verdad: había corrida en marcha); (3) **hook pre-commit versionado** (`tools/hooks/` +
`Instalar-Hooks.ps1` → `core.hooksPath`): build dominio + suite antes de cada commit, salto
`SKIP_CI=1`, y con Inventor abierto NO compila (commit pasa con aviso). ⚠️ **Activación
pendiente al cierre** (corrida del usuario en marcha, nada se ejecuta): correr
`tools\Instalar-Hooks.ps1` y un humo de `.\tools\CI.ps1` al terminar. Detalle:
HISTORIAL_TANDAS_2.md §69ª.

**Actualización 70ª (2026-07-22) — cableado pendiente + plan_ev.md ejecutado (SIN corridas)**:
(1) **`pla_sematica.md` Fase 7 CABLEADA**: `QualityDiagnosisEngine.ApplyTo` volcado en
`PartDrawingBuilder` y `StructureDrawingBuilder` tras el Rescore final (QA completo) →
estadística `diagnostico_causa[_N]`, aditivo puro. (2) **`plan_ev.md` ejecutado hasta el final**
con la disciplina de siempre: su única fase con señal real nueva, **Fase 2 "Engineering Intent
Engine", IMPLEMENTADA** — `Core/Rules/EngineeringIntentEngine.cs` (agregador puro: objetivo de
fabricación + cotas críticas/inspección/montaje + grupos funcionales), cableado ADITIVO en
`PartDrawingBuilder` (`intencion_documental`). El resto de las 11 fases: mapeadas como YA HECHAS
bajo otro nombre (1,7 + base de 3,4,5,10), primer paso (6) o GATED con motivo (5,6,9,11) — tabla
completa en la cabecera de `plan_ev.md`. Todo ADITIVO (Estadísticas, score intacto → gate
IDENTICAS por construcción). ⚠️ **SIN COMPILAR** (corrida A2+A1 en marcha): build+suite (48
bloques) es el paso 0 del checklist post-corrida de PENDIENTES.md. Tests nuevos:
`EngineeringIntentEngineTests` + 2 casos en `QualityDiagnosisEngineTests`. Detalle:
HISTORIAL_TANDAS_2.md §70ª.

**Actualización 71ª (2026-07-22) — "terminar 3,4,5,6,8,10,11" bajo NO-corridas**: reexaminadas
las 7 fases pedidas de `plan_ev.md`. Veredicto honesto: **solo la Fase 8 admitía cierre seguro
sin corrida** — hecho. `SemanticQualityRules` CABLEADO en `PartDrawingBuilder` como aviso
`sem-*` **NO-GATING** (visible, sin score, excluido del gating del banco igual que `pro-*`;
`QualityRunSummary` cuenta `sem-` como no-gating). Es corrida-safe (no cambia el veredicto del
banco) y hoy nunca dispara por construcción (test) → salida idéntica; queda como red de
seguridad activa (resuelve el bloqueo de la Fase 6 de pla_sematica). **Fases 3,4,5,6,10,11 NO
cerrables sin corrida** (cambian la salida generada) o sin el delineante (3/10/11 de estilo) —
razones por fase en la cabecera de `plan_ev.md`; NO se fabricó estructura sin consumidor. Todo
ADITIVO/no-gating. ⚠️ **SIN COMPILAR** (corrida A2+A1 en marcha): build+suite (48 bloques) sigue
siendo el paso 0 del checklist. Tests: +1 caso en `QualityRunSummaryTests` (sem- no-gating).
Detalle: HISTORIAL_TANDAS_2.md §71ª.

**Actualización 72ª (2026-07-22) — "implementar TODO lo gated, yo me fío"**: el usuario autoriza
implementar sin corrida. Hecho lo que tiene camino REAL sin fabricar: (1) **`DocumentSetEngine`**
(plan_ev Fase 3, Core puro): documento primario por tipo + Inspección si hay toleradas; surface
aditivo `documentos_recomendados`. (2) **QA semántico PROMOVIDO a Error GATING** (pla_sematica
Fase 6): `SemanticQualityRules` deja de ser aviso no-gating (71ª) → sus hallazgos entran como
Errores reales (banco los cuenta); nunca dispara hoy (test) → banco intacto. **Lo demás gated NO
es código que falte**: (a) 7 KNOBS de comportamiento YA existen y están OFF — activar es
calibración con corrida, a ciegas regresó P010 en la 66ª (inventario en PENDIENTES §KNOBS); (b)
reasignación de dueño de decisión (ViewPlan/DimensionPlan) exige build+test que no puedo hacer
mid-corrida (sin compilador, no sin corrida); (c) sin señal (Función/Zonas, claridad, valores de
calibración, documentos por propósito) = no fabricable. **`plan_calidad.md` revisado: sin deuda
de código** — sus pendientes son knobs OFF + calibración (anexo del propio plan). ⚠️ SIN COMPILAR
(49 bloques). Tests: `DocumentSetEngineTests`. Detalle: HISTORIAL_TANDAS_2.md §72ª.

**Actualización 73ª (2026-07-22) — DRAWING PURPOSE ANALYZER ACTIVADO (⚠️ cambia TODA la salida)**:
el usuario aportó la señal que faltaba (v4 F1 estaba gated por "¿quién pide el plano?") como
REGLA por EXTENSIÓN: **`.ipt` → Comercial, `.iam` → Montaje**. Implementado
`Core/Rules/DrawingPurposeAnalyzer.cs` (`Enabled=true`) y cableado en los 3 puntos de perfil de
`DrawingCreator` (pieza/estructura/conjunto profesional). **⚠️ CONSECUENCIA GRANDE**: el
`CommercialProfile` no muestra NINGUNA cota → **todas las piezas `.ipt` saldrán sin acotar**; los
`.iam` pasan al perfil de Montaje. **El banco REGRESARÁ masivamente vs `20260720_113107`** — es
INTENCIONAL (la salida cambia a propósito), no un bug; si se adopta como estándar hay que rehacer
el banco (`--banco-crear`), y si no, REVERT `DrawingPurposeAnalyzer.Enabled=false`. El plano de
CONJUNTO de globos (overview) no se toca (no es flujo de cotas por perfil). ⚠️ SIN COMPILAR
(corrida A2+A1 en marcha, 50 bloques). Tests: `DrawingPurposeAnalyzerTests`. Detalle:
HISTORIAL_TANDAS_2.md §73ª.

**Actualización 74ª (2026-07-22) — SEMÁNTICA de los perfiles corregida (comercial=fabricación,
montaje=montaje)**: la 73ª había asumido "comercial = sin cotas" (perfil legado); el usuario
aclaró que **comercial lleva cotas de FABRICACIÓN y montaje cotas de MONTAJE**. Redefinidos dos
perfiles en `PlaneProfiles.cs`: **`CommercialProfile` ahora es funcionalmente IDÉNTICO a
`ManufacturingProfile`** (QA de pieza, filtro de fabricación, contexto Part) → **las piezas
`.ipt` salen EXACTAMENTE igual que antes — SIN regresión** (corrige el aviso de la 73ª de que
saldrían sin acotar). **`MountingProfile` pasa a contexto `Structure`** para que las cotas de
posición lineales (que si no caerían a Manufacturing y se filtrarían) se clasifiquen como
Structure y sobrevivan → los `.iam` muestran las cotas de montaje de verdad. **Solo los `.iam`
cambian de salida** (perfil Montaje vs Structure/ProfessionalAssembly: ganan globos+BOM, el
conjunto pierde la sección A-A) → el banco regresa SOLO en los `.iam`, no en las piezas.
`ExpertProfilesTests` actualizado. ⚠️ SIN COMPILAR (50 bloques). Detalle: HISTORIAL_TANDAS_2.md §74ª.

**Actualización 75ª (2026-07-22) — plan_evolucion3.md (delineante virtual) al máximo sin corrida**:
verificada fase por fase. Su F1/F5/F8 ya estaban en v1 (58ª); el resto está gated por MATERIA
PRIMA inexistente (no por código): F2/F4/F10 (meses de `conocimiento.csv`), F3 (estrategias de
F2), F6 (medida de que el optimizador se queda corto), F7/F12 (decisión de IA del usuario), F11
(proyectos de tuberías/instalaciones). **Lo único con código construible hoy = la pieza de la
F9**: `Core/Calibration/MultiReferenceConsensus.cs` (nuevo, puro, testeado) — agrega el coste de
similitud contra VARIAS bibliotecas de delineante (`ExpertConsensus`: media/mejor/peor/dispersión).
La PIEZA DE CÓDIGO de F9 queda cerrada; su MATERIA PRIMA sigue gated (hoy solo hay 1 biblioteca —
el valor real aparece con un 2º delineante, sesión humana). No se fabricó ningún cascarón vacío.
⚠️ SIN COMPILAR (51 bloques). Tests: `MultiReferenceConsensusTests`. Detalle: HISTORIAL_TANDAS_2.md §75ª.

**Actualización 76ª (2026-07-22) — `.iam` doble plano confirmado + revisión de plan_evolucion4.md**:
(1) **CONFIRMADO sin cambio**: cada estructura `.iam` YA genera `_Acotado.idw` (cotas de MONTAJE)
**y** `_Despiece.idw` (GLOBOS + tabla); el conjunto raíz, `_Conjunto.idw` (globos). El Drawing
Purpose Analyzer solo tocó el perfil del Acotado, no el Despiece → el plano de globos se sigue
generando. No hay nada pendiente en esto. (2) **plan_evolucion4 revisado**: F1 (tipos de plano)
ya avanzada por el Drawing Purpose Analyzer (73ª); F12 (consenso) por `MultiReferenceConsensus`
(75ª); **F8 "motor inteligente de BOM" IMPLEMENTADO** — `Core/Rules/BomPlanner.cs` (puro,
testeado): clasifica fabricación vs comercial y ordena (fabricación por referencia, comerciales
al final); es la LÓGICA, cablearla a la tabla nativa del despiece es el siguiente paso COM. El
resto de v4 sigue gated por materia prima (delineante/datos/calibración). ⚠️ SIN COMPILAR (52
bloques). Tests: `BomPlannerTests`. Detalle: HISTORIAL_TANDAS_2.md §76ª.

**Actualización 77ª (2026-07-22) — F2 v1 (función del componente)**: a la pregunta "¿no se puede
implementar lo gated?", una PARTE sí. `Core/Rules/ComponentFunctionEngine.cs` (nuevo, puro,
testeado): función del componente (Acceso/Seguridad/Elevación/InterfazMontaje/Comercial/
Estructura/Unknown) por palabra clave del nombre — vocabulario que da el PROPIO plan_evolucion4
(Escalera→acceso…) — + tipo comercial. Sin palabra clave → Unknown (no inventa). Lo que sigue
SIN poder implementarse (falta de ENTRADA, no conservadurismo): función por GEOMETRÍA (feature
recognition inexistente), NÚMEROS de claridad/penalización/calibración (solo una medida contra
el delineante los fija), aprendizaje (meses de `conocimiento.csv`), consenso real (2ª fuente),
IA/gemelo (decisión del usuario). ⚠️ SIN COMPILAR (53 bloques). Tests:
`ComponentFunctionEngineTests`. Detalle: HISTORIAL_TANDAS_2.md §77ª.

**Actualización 78ª (2026-07-22) — "implementa lo que se pueda, documenta lo que no"**: (1)
CABLEADO SEGURO — `BomPlanner` + `ComponentFunctionEngine` ahora VIVOS en el flujo real del
despiece (`DrawingCreator.CreateBalloonedAssemblyDrawing`) como salida de LOG/explicabilidad (BOM
planificada + función de cada componente); no cambian el plano (aditivo, log). (2) **ROADMAP
CONSOLIDADO en PENDIENTES.md §🗺️** — todo lo pendiente en 3 cajones: 🟢 código (motores con señal
TODOS hechos; queda cablearlos a la generación = necesita compilar), 🟡 activar knobs (necesita
corrida de medida, uno por uno), 🔴 imposible por falta de ENTRADA (feature recognition, números
de calibración, meses de datos, 2ª fuente de delineante, decisiones de IA del usuario). ⚠️ SIN
COMPILAR (53 bloques, sin bloque nuevo). Detalle: HISTORIAL_TANDAS_2.md §78ª.

**Actualización 79ª (2026-07-22) — ⚡ KNOBS DE COMPORTAMIENTO ACTIVADOS (orden del usuario)**: los
6 knobs que estaban OFF pasan a ON — `EnableComfortDepth`, `EnableQaActionLoop`,
`EnableHeatMapFreeRegions` (DrawingLayoutHelpers), `EnableGlobalViewAssignment`,
`EnableSaturationDetailTrigger` (PartDimensionPipeline), y `LocalPressureCost` = 0→**60** (bajo:
150 regresó P010 en la 66ª). `EnableSemanticLayoutPriority` ya estaba en true. **⚠️ La próxima
corrida NO será idéntica a `20260720_113107` y el `--banco` REGRESARÁ casi seguro** — varios de
estos ya regresaron P010 por SEPARADO (66ª); ahora van los 6 a la vez → NO habrá bisección. Al
validar: apagar uno a uno (REVERT en §KNOBS/ARQUITECTURA §7.2) para localizar el culpable, o
`--banco-crear` si el resultado gusta pese al score. Aviso de ingeniería dado y aceptado por el
usuario. ⚠️ SIN COMPILAR (53 bloques). Detalle: HISTORIAL_TANDAS_2.md §79ª.

**Actualización 80ª (2026-07-22) — F13 v1 (informe de decisiones)**: encargo "termina los ◐ que no
sean compilación ni corrida". El único con trabajo puro-Core surfaceable era la **F13
(explicabilidad)** = plan_evolucion3 F8: `Core/Quality/DecisionReportEngine.cs` (nuevo, puro,
testeado) CONSOLIDA las razones que ya se calculaban dispersas (plan documental, documentos,
intención, diagnóstico, recomendaciones) en una clave `informe_decisiones` del `.quality.txt`,
cableada aditiva en `PartDrawingBuilder`. El resto de ◐ está bloqueado por lo que el usuario dijo
dejar: COMPILACIÓN (cablear al ejecutor: F5/F6/F7 geometría, F8 tabla nativa) o ROJO/falta de
entrada (F2 geométrica, F10/F11/F12/F14). ⚠️ SIN COMPILAR (54 bloques). Tests:
`DecisionReportEngineTests`. Detalle: HISTORIAL_TANDAS_2.md §80ª.

**Actualización 81ª (2026-07-22) — plan_ev__automatic.md (Decision Mining / Assembly Grammar)**:
el plan MÁS aspiracional (aprender el criterio del delineante por mining sobre un grafo de
ensamblaje). El 95% es rojo (feature recognition inexistente + análisis de planos manuales por
COM + volumen de datos). **Único construible: la BASE F1** — `Core/Rules/ProductGraphEngine.cs`
(nuevo, puro, testeado): grafo con nodos = componentes+tipo+**función** (`ComponentFunctionEngine`)
y aristas de **repetición** (`ProductRelationshipEngine`) y **contacto** (`ContactDetector`, cajas
3D). Compone motores existentes. El resto (F1 geométrica, F2-F12) trasladado a pendiente en el
anexo del plan: feature recognition, mining de los .idw manuales (COM), o meses de datos.
⚠️ SIN COMPILAR (55 bloques). Tests: `ProductGraphEngineTests`. Detalle: HISTORIAL_TANDAS_2.md §81ª.

**Actualización 82ª (2026-07-22) — FEATURE RECOGNITION: capa pura IMPLEMENTADA (FeatureRecognition.md)**:
el usuario aportó el diseño del subsistema (documento nuevo `FeatureRecognition.md`) y pidió
seguirlo hasta el final. Como está diseñado para ser DOMINIO PURO sobre un modelo neutral, el
grueso SÍ era implementable ya: **`Core/Geometry3D/`** (`Vec3`, `Body3D`/`Face3D`/`Edge3D`),
**`Core/Features/`** (`HoleRecognitionEngine` — pasante/ciego/roscado; `PatternRecognitionEngine`
— patrones lineales/circulares de taladros; `FunctionalSurfaceRecognitionEngine` — planos de
apoyo/caras de montaje), **`Core/GeometryRelations/`** (`GeometricRelationEngine` —
paralelo/perpendicular/coaxial), **`Core/Rules/FeatureSemanticBridge.cs`** (features →
`FeatureSignal` + recomendaciones "Agrupar patrón de taladros"), `EngineeringIntent` gana
`CriticalFeatureCount` (señal 3D opcional, 0 = comportamiento previo) y `ProductGraph.WithEdges`
(arista `Geometric`). **PENDIENTE (COM/corrida)**: el adaptador `InventorFeatureReader`
(SurfaceBody→Body3D) — sin él los motores solo ven cuerpos sintéticos; y el paso 7 (que
`DocumentPlanner` DECIDA con esta señal) sigue gated a corrida. Pocket/Boss/Chamfer/Fillet:
puros, no escritos aún (ampliación natural). ⚠️ SIN COMPILAR (56 bloques). Tests:
`FeatureRecognitionTests` (6 casos con cuerpos sintéticos). Detalle: HISTORIAL_TANDAS_2.md §82ª.

**Actualización 83ª (2026-07-22) — FEATURE RECOGNITION TERMINADO Y CABLEADO (adaptador COM + grafo
geométrico)**: encargo "termina FeatureRecognition.md sin compilar (corrida en marcha), conecta
todo el sistema y adelanta lo que puedas de plan_ev__automatic gracias a ello". Cerrado el único
punto ROJO que dejó la 82ª. **(1) `Inventor/InventorFeatureReader.cs`** (adaptador COM, paso 1):
traduce `SurfaceBody→Body3D` neutral — caras planas (normal+punto+área) y cilíndricas
(eje+radio+área→extensión); INTERNO (agujero) por la NORMAL de la cara (`SurfaceEvaluator.GetNormalAtPoint`,
respaldo por tamaño); PASANTE por extensión axial vs grosor del cuerpo. **Firmas COM fijadas por
REFLEXIÓN sobre el interop** (técnica de INVENTOR_BUGS, NO abre Inventor → no molesta la corrida).
Blindado (fallo→null→comportamiento previo). **(2) `Core/Rules/FeatureGraphBridge.cs`** (puro,
testeado): uniones de MONTAJE entre componentes por taladros COAXIALES de Ø comparable →
aristas `ProductRelationKind.Geometric`. **(3) CABLEADO**: en `PartDrawingBuilder` la señal 3D
alimenta `EngineeringIntent.CriticalFeatureCount` + recomendaciones de patrón al plan documental +
Estadística `features_3d`; en `DrawingCreator` (despiece) el Product Graph se enriquece con las
aristas geométricas reales sobre los bodies de cada ocurrencia (log de explicabilidad). Interruptor
maestro `InventorFeatureReader.Enabled` (REVERT=false → salida EXACTA previa). **plan_ev__automatic
F1 DESBLOQUEADA**: su grafo pasa de repetición+contacto a llevar UNIONES geométricas reales — la
materia prima que F2/F3 pedían; el bloqueo restante de F2/F3 es VOLUMEN de datos, ya no el
subsistema. Todo ADITIVO (Estadísticas/log/aristas; geometría y score intactos → `--banco`
IDENTICAS por construcción; solo cambia el texto de `intencion_documental`/`features_3d` en piezas
con features). ✅ **COMPILA 0/0** (solución entera, 5 proyectos) y **suite 56 bloques VERDE** (el 7º
caso de Feature Recognition va DENTRO de `FeatureRecognitionTests`, no es bloque nuevo) — validado al
terminar la corrida del usuario. Lo ÚNICO que queda es VALIDAR la SEMÁNTICA de runtime del
`SurfaceEvaluator` en una corrida de GENERACIÓN real (¿la normal sale con el signo esperado? ¿el área
en cm²?): buscar en el log `[PartDrawingBuilder] Feature recognition 3D: …` y `[DrawingCreator]
Product graph: … aristas de montaje geométrico` con recuentos plausibles; si el interno sale
invertido, cambiar el signo del `Dot` en `InventorFeatureReader.ProbeInternal`; REVERT total
`InventorFeatureReader.Enabled=false`. Tests: +1 caso en `FeatureRecognitionTests` (`FeatureGraphBridge`).
Detalle: HISTORIAL_TANDAS_2.md §83ª.

**Actualización 84ª (2026-07-22) — VALIDACIÓN EN CORRIDA + grammar.md + vocabulario.md**: (1)
**Feature recognition VALIDADO EN RUNTIME** — corrida de la escalera `12997-10-300`
(`output/20260722_111701`): el lector reconoció sobre geometría REAL `4 agujero(s); 1 patrón(es); 4-6
plano(s) de apoyo` por pieza (la detección de interno por la normal es correcta, no invertida),
13/13 piezas, **media 94,3, 0 errores → SIN regresión** (aditivo confirmado). El grafo geométrico del
despiece no se ejercitó (la escalera no tiene subestructuras) — validado por test, pendiente de un
.iam con subconjuntos. (2) **`grammar.md` ejecutado** (Documentation Grammar): núcleo puro
`Core/DocumentationGrammar/DocumentationGrammarEngine` — estrategia documental típica por familia
(vistas/secciones/detalles/prioridad de cotas), keyed por `ComponentFunction`; cableado ADITIVO
(Estadística `gramatica_documental` + log del despiece). Decision Mining / Experience Repository /
Critic → GATED (planos manuales del delineante + volumen). (3) **`vocabulario.md` ejecutado**
(Ontología Semántica): `Core/Semantics/EngineeringOntology` (9 categorías + perfil documental) y
`SemanticVocabularyEngine` — categoría por vocabulario MULTI-FUENTE (descripción/nombre/fichero/part
number) con **confianza noisy-OR**, término más largo, sinónimos, normalización sin acentos y
**diccionario ampliable sin recompilar** (`FromLines`); cableado ADITIVO (Estadística
`vocabulario_semantico` + log). Aprendizaje automático del vocabulario + consumo que cambia la salida
→ GATED. Todo ADITIVO (score/geometría intactos). ✅ **COMPILA 0/0** (solución entera) y **suite 58
bloques VERDE** (2 bloques nuevos: `DocumentationGrammarTests`, `SemanticVocabularyEngineTests`).
Anexos de ejecución en grammar.md y vocabulario.md. Detalle: HISTORIAL_TANDAS_2.md §84ª.

**Actualización 85ª (2026-07-22) — delineante.md ejecutado + planes sincronizados**: encargo
"actualiza todos los planes con los puntos ya realizados y ejecuta delineante.md". (1) **delineante.md
es el ROADMAP MAESTRO** (Fases 1-11). Auditado: Fases 1-5 son código REAL (81ª-84ª); **la Fase 6
"Decision Mining" que el plan marcaba "Completado" NO existe** (gated: planos manuales del delineante +
volumen) — corregido en su anexo para no arrastrar falsa base. Pieza pura construida = **Fase 9
"Documentation Knowledge Graph"**: `Core/DocumentationGrammar/DocumentationGraph.cs` (proyecta la
gramática en un grafo familia→necesidades documentales con prioridad), cableado ADITIVO (Estadística
`grafo_documental`), test `DocumentationGraphTests` (bloque 60). Fases 7/8/10/11 (ADI/Learning/Critic/
Assembly-Grammar/Human-AI) → GATED por volumen de datos + planos manuales + corrida (mismo frontier que
plan_ev__automatic/grammar). (2) **Planes sincronizados** con los puntos hechos: plan_evolucion4 (F2:
vocabulario rico + función-por-geometría desbloqueada), pla_sematica (F1: Función/Zonas por geometría
ya con señal), plan_ev (CriticalFeatures/MainFunction desbloqueados). ✅ **COMPILA 0/0**, **suite 60
bloques VERDE** (+`DocumentationGraphTests`; la 84ª ya sumó `ComponentClassifierTests` E3, bloque 59).
Detalle: HISTORIAL_TANDAS_2.md §85ª.

**Actualización 85ª-bis (2026-07-22) — PLAN_SESION_85.txt ejecutado (F.2a + F.2b-puro + D7)**:
los 3 candidatos puros de PENDIENTES. (1) **`ChamferAndFilletRecognitionEngine`** cerrado con su
test: fillet = cilindro EXTERNO r≤1 cm, chamfer = plano pequeño oblicuo a las dominantes;
`FeatureSignal.ChamferCount/FilletCount` (defaults 0), cableado aditivo en `PartDrawingBuilder`.
(2) **`FeatureGraphBridge` generalizado a pares de FIJACIÓN roscado+pasante**: coaxiales de Ø
distinto unen si uno es `Threaded` o si menor/mayor ∈ [0,6, 0,98] (banda de par tornillo,
documentada); test `ParDeFijacionRoscadoPasante`. (3) **`DraftingStandards` ampliado (D7,
declarativo)**: tipografía ISO 3098 (3,5/5,0 mm), separación 7 mm (ISO 129-1), margen 10 mm,
`SheetScales` ISO 5455 — SIN consumidores (los planners siguen con sus consts; consumo = migración
gated a corrida IDÉNTICAS); test `DraftingStandardsTests` (bloque 61). ✅ COMPILA 0/0 y suite 61
bloques VERDE (`Core.Tests` no está en la .sln: ejecutar con build propio, no `--no-build`).
Los .md de planes retirados del árbol por el usuario (consolidación en `evolucion.md`). F2b quedó
CERRADO ENTERO el mismo día: `InventorFeatureReader.ProbeThread` emite el tag "rosca" desde el
árbol de features (`Face.CreatedByFeature` = `ThreadFeature`/`HoleFeature.Tapped`, firmas por
reflexión, blindado). Detalle: HISTORIAL_TANDAS_2.md §85ª-bis.

**Actualización 85ª-ter (2026-07-22) — evolucion.md (v3) EJECUTADO**: el documento maestro nuevo
del usuario, ejecutado en lo puro/aditivo (anexo con tabla de estado por sección en el propio
evolucion.md). (1) **§4 Feature Recognition v2 COMPLETO**: `PocketAndBossRecognitionEngine`
(cajera/resalte por proporciones) + `ShaftRecognitionEngine` (tramo de eje esbelto);
`FeatureSignal.PocketCount/BossCount`. (2) **§6 aristas de TRANSMISIÓN**:
`FeatureGraphBridge.DiscoverTransmissionEdges` — eje en alojamiento coaxial de AJUSTE
(ratio ≥0,9); `ProductRelationKind.Transmission`. (3) **§7 ASSEMBLY GRAMMAR v1**:
`AssemblyGrammarEngine` — unión atornillada/transmisión/grupo repetido/contacto estructural desde
las aristas del grafo (log del despiece; la generativa sigue gated a mining). (4) **§12 QA
FUNCIONAL v1**: `FunctionalQualityRules` — roscados 3D sin cota de rosca → aviso `fun-*`
NO-GATING (patrón `pro-*`/`sem-*`; `QualityRunSummary` ampliado). GATED con motivo: §3 Body3D
universal (pipeline+corrida), §5 simetría (adyacencia del lector), §9-11 planners que DECIDEN
(corrida), §13 calibración funcional (medida). ✅ COMPILA 0/0, **suite 62 bloques VERDE**
(+`AssemblyGrammarTests`). Validación runtime pendiente en §F.1b. Detalle: HISTORIAL §85ª-ter.

**Actualización 85ª-quater (2026-07-22) — CORRIDA DE VALIDACIÓN + ADP (evolucion_documental.md)**:
(1) **Corrida `20260722_124016`** (14142-9077-301, 1ª con los 6 knobs de la 79ª ON): media 97,0.
**§F.1b validado en runtime** — aristas de montaje geométrico reales (1+6+1) y Assembly Grammar
nombrando uniones atornilladas reales; cajeras/redondeos/resaltes disparan sobre geometría real;
transmisión 0 (sin ejes esbeltos en el modelo) y rosca 0 (sin señal para juzgar el tag — falta
pieza con rosca). **`--banco` exit 1 — la regresión ESPERADA de los knobs, ya con medida**:
P008 98→94 y P021 94→92 (por warnings); P012 98→100. ⚠️ **DECISIÓN DE USUARIO PENDIENTE**
(protocolo 79ª): bisección knob a knob o `--banco-crear` — no se tocó nada. (2) **ADP ejecutado**
(`evolucion_documental.md`, anexo con tabla): `Core/Documentation/AssemblyDocumentationPlanner.cs`
— objetivos documentales desde ontología+grafo+gramática, vistas COMO CONSECUENCIA (sin objetivos
no hay vista), detalles por complejidad de uniones, secciones por información oculta, estrategias
de acotación por vista, **Coverage Score** + **Information Efficiency**, y `DocumentationPlanCritic`
(Paso 10) — todo surfaceado en el log del despiece. El objeto es `AssemblyDocumentPlan` (NO
`DocumentPlan`: colisión IDES). Fase 4 plena (ejecutar el plan) y Fase 5 (mining) GATED.
✅ COMPILA 0/0, **suite 63 bloques VERDE**. Detalle: HISTORIAL §85ª-quater.

**Actualización 85ª-quinquies (2026-07-22, cierre de la tanda) — DECISION MINING v1 + DSO + puros
finales + PENDIENTES DEPURADO**: (1) **F2c/F2d puros**: función por GEOMETRÍA cuando el nombre
calla (`Describe(component, FeatureSignal?)` — caras de montaje → InterfazMontaje) y fuentes
`Material`/`carpeta` en el vocabulario. (2) **Decision Mining v1** (orden: "usa los .idw del
banco"): `DecisionMiningEngine` mina las decisiones típicas POR FAMILIA de
`calibracion-referencias.csv` (= los 227 .idw reales del delineante ya medidos) — salida en
`--patrones` y consumido por el Critic del ADP. **Minado real: detalles solo en el 5-18 % de sus
planos (62 % en Depósitos)** — primera regla de oficio con medida. (3) **optimizador.md (DSO)
creado y ejecutado** (Fases 1-3 v1): `DocumentationStrategyOptimizer` — variantes A/B/C del plan
del ADP, `StrategyScore` (cobertura+eficiencia+similitud estratégica−Critic), con el delineante
parco en detalles GANA el plan compacto (test); mejor estrategia al log del despiece.
(4) **evolucion_documental.md revisado a fondo** — todo su residuo rastreado en PENDIENTES.
(5) **PENDIENTES.md DEPURADO por orden del usuario**: solo lo VIVO, reorganizado (⚡knobs
medidos-decisión → A corridas → B decisiones → C delineante → D datos/medidas → F conocimiento
documental → G plan_calidad); lo cerrado vive solo en HISTORIAL/CONTEXTO. ✅ Estado final de la
tanda: **COMPILA 0/0, suite 65 bloques VERDE**, sin commits. La cadena completa razona en Core:
geometría → función → objetivos → plan (ADP) → variantes (DSO) → puntuación contra el estilo
minado del delineante. Siguiente salto: corrida de CONSUMO (PENDIENTES §F.1a/F1d) tras decidir
los knobs. Detalle: HISTORIAL §85ª-quater (puntos 3-6).

**Actualización 86ª (2026-07-23) — siguientes.txt: PROFESSIONAL DIMENSIONING ENGINE + ADN del
delineante**: el plan nuevo del usuario ("modelar el criterio de acotación, no añadir más
motores") ejecutado en lo puro/aditivo. Capa nueva **`Core/Dimensioning/`**:
`DatumSelectionEngine` (Datum A = montaje/apoyo/plano mayor, B = perpendicular, C = eje de
revolución/roscado — desde la señal 3D real; sin señal no inventa), `DimensionSchemePlanner`
(toleradas→BASELINE, chapa→CHAIN, montaje→BASELINE, con razón), `SnapshotDimensionChains`
(cadenas y grupos baseline sobre el plano DIBUJADO; fila por posición del texto),
`RedundancyAdvisor` (cadena-cerrada ISO 129 + valor-repetido — solo informa),
`DimensioningDna`+`Compare` (ADN de criterio por hoja con penalización relativa: «delineante 34
/ sistema 58 → penalización») y `ProfessionalDimensioningEngine` (Intent→Datums→Esquema =
`DimensioningStrategy`). Cableado ADITIVO: Estadística `estrategia_acotacion`
(`PartDrawingBuilder`), `adn_acotacion`+`redundancia_*` vía `DimensioningReportBridge` en
`DrawingFeatureExporter` (pieza y estructura), 5 métricas **`adn_*`** en el `FeatureVector` con
**peso 0** en `SimilarityWeights.Default` (coste intacto hoy y tras A2; al regenerar la
biblioteca los 227 ganan su ADN gratis), y pregunta nueva en `DecisionReportEngine`. Los motores
1 (clasificador semántico) y 5 (legibilidad/optimizador) del plan ya existían. GATED: acotar
SEGÚN la estrategia (§F.1a), primar magnitudes del ADN (D7), datums/orden como métricas finas
(F3a). ✅ COMPILA 0/0, **suite 66 bloques VERDE** (+`ProfessionalDimensioningTests`). Detalle:
HISTORIAL_TANDAS_2.md §86ª.

**🌙 RELEVO NOCTURNO ARMADO (2026-07-23 ~14:20) — LEER AL ABRIR LA PRÓXIMA SESIÓN**: (1) cadena
de calibración v2 EN MARCHA (por-familia del 14142 desde 13:06, ~9 min/evaluación; luego corrida
de consumo + jueces; ensayo previo: coste 159,7, Soporte adoptó, candidato con
`local_pressure_cost=10` — señal de que el 60 vigente puede ser alto). (2) Al terminarla arranca
SOLO `tools\Corridas-Pendientes.ps1` (ya lanzado por el usuario en consola elevada, esperando el
marcador): backups → build+suite (ACTIVA F1a 86ª-ter + métricas 86ª-quater — primera compilación
de todo lo del día) → calibración por familia con Tolva 12224-20-200 + Depósito 12659-20-300 +
Soportación 11543-10-400 → corrida F1a → `--metricas` → estrategias DSO A/B/C → jueces →
decisión conservadora de banco → **APPENDEA resultados a este fichero y a PENDIENTES** →
**MAPA_RESULTADOS_NOCHE.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)*** (punto de entrada del análisis) →
apagado. (3) Mañana: seguir el orden de análisis del mapa; decisiones abiertas = knobs ⚡
(bisección o adoptar, con la señal del 10 vs 60), banco (--banco-crear si procede) y pesos
adn_* (D7). Si el build nocturno FALLARA, el script lo deja anotado y no corre nada más.

**Actualización 87ª (2026-07-24) — BUILD NOCTURNO ARREGLADO + PLAN_EVOLUCION_DELINEANTE_VIRTUAL
ejecutado + auditoría de precisión**: (1) **El build que abortó la noche del 23 queda VERDE** —
eran 3 errores encadenados del código escrito sin compilar (86ª-ter/quater/sexies):
`AdpExecutionEvaluator` (concatenación dentro de `FormattableString.Invariant`),
`PruneClosedChainRedundancy` (firma de tuplas vs lista plana) y `ForcedStrategy`
(`internal`→`public`); + 2 tests de `ExecutionConsumptionTests` corregidos en su PRIMERA
ejecución real (caso frontera de `MergeTolCm` en baseline; la numeración BOM sigue el orden
ALFABÉTICO del agrupador, no el de aparición — comentario de `PartNumberer` corregido).
(2) **FALSO ROJO de los jueces nocturnos identificado y corregido**: los scripts pasaban
`--umbral 3` a `--validacion` creyendo que era el umbral de solapes del Layout; en realidad
sustituye el coste máximo 320 de ProfessionalReference → 0/24 planos «lejos del estilo» era
artefacto. Quitado de `Calibracion-Completa.ps1` y `Corridas-Pendientes.ps1`. Las regresiones
REALES de la noche siguen siendo solo P008 94/P010 80/P021 92 (knobs 79ª — decisión ⚡ abierta).
(3) **PLAN_EVOLUCION_DELINEANTE_VIRTUAL.md (plan nuevo del usuario) integrado y ejecutado**:
capa **`Core/Draftsman/`** — `DecisionSignature` (firma de decisión por hoja, 5 ejes:
selección/referencias/agrupación/orden/vistas; el orden vía proxy observable «envolvente en fila
exterior»), `DecisionSignatureExtractor` (snapshot y `FromVector`) y **`DecisionComparator`**
(F10: coincidencia % por eje). Cableado ADITIVO: métricas **`decision_*`** en el vector (peso 0,
contrato `adn_*`), estadística `firma_decision` (bridge) y coincidencia de decisiones en
`--similitud` (avisa «sin firma» con biblioteca antigua). (4) **Auditoría de huecos de precisión**
(encargo del usuario) en el anexo del plan: los 3 primeros son la misma llave — datos del lado
del delineante (texto de cota en snapshot §F.3a, regenerar biblioteca A2 con `decision_*`,
mining de firmas F2e); orden real = sesión humana; pesos a 0 = decisión D7. **A2 vuelve a ser
la corrida más rentable** (~17 min). (5) **Misma tarde — hueco nº1 CERRADO**: `DimensionInfo.Text`
(captura COM blindada en `SnapshotReader`) + eje semántico toleradas/roscas en la firma
(`decision_toleradas/roscas_pct`, null-compatible; eje «semántica» condicional del comparador) —
se estrena sobre los 227 en el próximo A2; huecos nº2/nº3 en PENDIENTES por orden del usuario.
Logs nocturnos cruzados con PENDIENTES: **A1 cerrado** (Soporte adoptó; queda decisión ⚡ con la
medida nueva P010 80 knobs+perfiles), la corrida nocturna NO lleva F1a (binario de la mañana —
su corrida de validación sigue pendiente), y D2 gana su materia prima (72 evals con features).
✅ COMPILA 0/0, **suite 69 bloques VERDE** (+`DraftsmanModelTests`). Sin commits (regla de
sesión). Detalle: HISTORIAL_TANDAS_2.md §87ª.

**Actualización 87ª-bis (2026-07-24) — PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2 (Virtual Drafting
Intelligence, fundación)**: plan nuevo del usuario integrado/ejecutado con una corrida F1a EN
MARCHA (todo SIN COMPILAR — build+suite es el paso 0). **Fundación pura ADITIVA**: `Core/Drafting/`
(`DraftingDecisionExtractor` — decisión POR cota, F1; real gracias al texto del snapshot),
`Core/DecisionMining/DraftingPatternMiner.cs` + `Core/Knowledge/DraftingKnowledgeBase.cs` (mina
Selection/View/Importance por Global/Familia con confianza+evidencia, F3/F4),
`Core/BehaviourQA/` (envuelve el comparador 87ª + indicadores de éxito §10, F8), verbos
**`--decisiones`** (F2, produce `*.decisions.json`) y **`--minar-decisiones`** (F3/F4). Tests
`DraftingModelTests` (bloque 70). GATED en PENDIENTES §V: Virtual Drafter (F5 — KB poblada),
Planner v2/Layout v3 (F6/F7 — corrida), Learning Loop/Calibration 2.0 (F9/F10 — volumen), datum
real (F1 `ReferenceGeometry`, §F.3a). Paso más rentable **V0: `--decisiones 227_idw`** (~15 min,
enciende F3/F4/F8 sobre datos reales). Script `Corridas-Pendientes.ps1` gana flag opt-in
`-ConDecisiones`. ⚠️ SIN COMPILAR. Detalle: HISTORIAL §87ª-bis + anexo del plan v2.

**Actualización 87ª-ter (2026-07-24) — medición §10 patrón-oro + script nocturno + fix de
automatización**: (1) el usuario tiene los PROYECTOS (.iam) de los 227 planos ya acotados (hay
**227 `.iam` bajo `proyectos3d`, uno por `.idw`**) → posible medir la coincidencia generado-vs-
delineante que el §10 exige. Verbo **`--comparar-decisiones <gen> <manual>`** (empareja
`*.decisions.json` por nombre, QA de comportamiento por eje + agregado
`BehaviourQualityAnalyzer.Aggregate`, escribe `decisiones-coincidencia.csv`) + **`tools/
corrida_nocturna.ps1`**: espera a que Inventor/App terminen → build+suite → decisiones del
delineante → **DOS CORRIDAS por todos los 227: baseline (`--generate`) vs calibrada
(`--con-calibracion`)**, mide el DELTA de coincidencia → **APAGA** (`-Max N`/`-SoloUno`/
`-Recalibrar`/`-NoApagar`). (2) **Fix de automatización**: los scripts pedían Enter entre pasos —
`Program.cs` hacía `Console.ReadKey()` al final de `--generate` protegido solo por
`!IsInputRedirected`; corregido a `!IsInputRedirected && !IsOutputRedirected` (encadena solo en
cualquier script). Activa en el PRÓXIMO build. (3) **COMMIT** `9b261de` en `main` ("sistema
realizado con calibracion y delineante virtual", 106 ficheros) — SIN CI (Inventor abierto; correr
`tools\CI.ps1` al terminar), NO empujado al remoto. ⚠️ SIN COMPILAR. Detalle: HISTORIAL §87ª-bis
(puntos finales) + ARQUITECTURA §14.

**Actualización 87ª-quater (2026-07-24) — Document Mining (PLAN_ACCION) + review corrida F1a**:
(1) capa nueva **la dimensión de VISTAS** (complementaria a la de cotas): `Core/Drafting/
DocumentFingerprint.cs` (firma de documento: nº vistas/tipo/iso/vista principal/ocupación/balance/
escala, Fase 1/4), `DocumentComparator.cs` (Document Similarity, Fase 11), patrones de documento por
familia en `DraftingPatternMiner` (iso-usage, nº vistas, Fase 6); `document_*` en el vector (peso 0),
`DocumentFingerprint` en `DraftingDecisionSet`, Document Similarity en `--comparar-decisiones`.
GATED §V (V5 Document Strategy Engine, V6 iso/secciones precisas por COM, V7 Layout Similarity).
✅ **COMPILA 0/0, suite verde** (la corrida ya había terminado — TODO lo committeado SIN CI queda
VALIDADO). (2) **Review de la corrida del usuario (`20260724_112025`, PRIMERA F1a real)**: resuelve
la corrida de validación F1a (4 `.adp-execution.json`+24 `.quality.json` — F1e-1/-4 OK; estrategias
A/B/C — F1e-2). **⚡ P010 ATRIBUIDO al perfil de Chapa** (corrida B sin calibración da P010=94 vs
banco 80), no a los knobs. **REGRESIÓN NUEVA F1a**: E01 85 / E03 91 con 3 errores `cobertura-union`
— el esquema BASELINE deja uniones sin cota → PENDIENTES §A0 (REVERT `EnableBaselineScheme` o
corregir `StructurePositionPlanner`). Detalle: HISTORIAL §87ª-quater + anexo del PLAN_ACCION.

**Actualización 87ª-sexies/septies (2026-07-24) — §A0 confirmado + EVOLUCION_IDES_REMANENTE ejecutado
+ V0**: (1) **§A0 CONFIRMADO** (corrida `20260724_125403`, `--banco` OK): el revert del baseline
restauró E01→98/E03→96; el flujo F1a (poda+BOM+DSO, sin baseline) NO regresa. (2) **Implementado lo
construible de PENDIENTES §I** (todo puro, build 0/0, suite 56 verde; la ACTIVACIÓN que cambia la
generación queda GATED): `Core/Drafting/LayoutComparator.cs` (Layout Similarity → **Behaviour Score de
3 ejes**, cierra V7/I5), `Core/Rules/EngineeringReasoningEngine.cs` (principal/secundaria, I1),
`Core/Knowledge/PolicyEngine.cs` (Policy Repository→`DecisionContext`, I2/V5 — consumo gated),
`Core/Knowledge/LearningLoop.cs` (I4 — mecanismo), evidencia por plano + `politicas.json` (I3),
datum v1 `ReferenceGeometry` por posición (V4). (3) **V0 lanzado** (`--decisiones 227_idw`, background):
dataset real con Document+Drafting+Layout+datum. Pendiente REAL que cierra el círculo: **I2 — que la
generación CONSUMA el `DecisionContext`** (corrida). Detalle: HISTORIAL §87ª-sexies/septies.

**Actualización 87ª-octies/nonies (2026-07-24) — Virtual Drafter + I2 cableado + primer Behaviour
Score + PENDIENTES limpiado**: (1) **V0 completado (227/227)** → `--minar-decisiones` → **63
políticas reales** del delineante (`politicas.json`). (2) **Virtual Drafter** (`VirtualDrafterEngine`)
recomienda documento+acotado desde las políticas; **I2 CABLEADO gated**: la generación carga
`politicas.json` y LOGuea la recomendación por componente (`PolicyConsumption`/`PolicyConsumptionGate`,
`EnableConsumption=false` → salida idéntica; activar = corrida). `--minar-decisiones` deja
`politicas.json` en la raíz (flujo mina→genera automático). (3) **Guardia de Inventor en todos los
verbos batch** (`--features`/`--decisiones` resilientes). (4) **Primer Behaviour Score REAL**
(generado vs delineante, tras arreglar el emparejamiento por nombre): **80 % · Document 63 / Drafting
91 / Layout 87**. (5) **PENDIENTES.md limpiado** (solo lo vivo). ✅ COMPILA 0/0, suite 56 verde.
Detalle: HISTORIAL §87ª-octies/nonies.

**Actualización 87ª-decies (2026-07-24) — Document Strategy Engine + APLICACIÓN de I2 (para la
nocturna)**: (1) **Document Strategy Engine v1** (`Core/VirtualDrafter/DocumentStrategyEngine.cs`,
puro/testeado): decide `IncludeIsometric` y `RecommendedViewCount` de un componente desde las
políticas de DOCUMENTO por familia (`uso-isometrica`, `numero-vistas`); `FamilyFromPath` deduce la
familia del `.iam`. (2) **Aplicación de I2** (`PolicyConsumptionGate.EffectiveViews`): sobrescribe el
`IncludeIsometric` del perfil con la decisión aprendida en un único punto de inyección seguro
(`DrawingLayoutHelpers`, donde `ViewIntentPlanner` filtra la iso). **Con el consumo OFF (default) la
salida es IDÉNTICA — garantizado por test.** (3) **CLI `--con-delineante`** (con `--generate`): activa
`EnableConsumption=true` + fija la familia. (4) **`corrida_nocturna.ps1 -ConDelineante`**: 3ª pasada
(calibrada + `--con-delineante`) que mide el DELTA de Behaviour Score vs la calibrada → dice, con
medida, si consumir el conocimiento acerca al delineante ANTES de adoptarlo. **Dos avisos honestos**:
la política de iso hoy no es 100% fiable (depende de la detección de iso del snapshot, imprecisa —
V6/E7); el nº de vistas sí es robusto. Sigue **gated**: adoptar `EnableConsumption=true` por defecto
es una decisión de corrida (lanzar la nocturna, ver el DELTA + `--banco`; si acerca sin regresar, se
adopta). Doc: `delineanteVirtual/vol3_inteligencia/04_DOCUMENT_STRATEGY_ENGINE.md`. ✅ COMPILA 0/0,
suite 57 verde, `origin/main` al día (`2111a43`). Detalle: HISTORIAL §87ª-decies.

**Actualización 87ª-undecies/duodecies (2026-07-27) — ROADMAP fold-in + PLAN v3 (14 fases)**:
(1) **Fold-in a main** (Inventor cerrado) de los 3 componentes del ROADMAP hechos en worktree:
**Context Engine** (`EngineeringContextEngine`, 7 ejes), **Evidence Repository**
(`EvidenceRepository`, evidencia consultable) y **Explainability** (`DrafterExplainer`,
informe_decisiones). (2) **PLAN v3 de 14 fases** (PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v3.md, anexo
con la tabla completa): 8 fases ya existían/decididas; 4 huecos puros implementados — **Decision
Graph** (`DecisionGraphBuilder`: Hoja→Vista→Datum→Grupo→Decisión→Motivo), **Dimension Strategy
Miner** (secuencia de categorías por familia), **Professional Strategy Library** (estrategias, no
métricas) y **Professional Planning Engine** (el PLAN PROFESIONAL como recomendación explicable;
consumo gated I2/E2). (3) **Watchdog de diálogos** en `corrida_nocturna.ps1` (cierra solo los
diálogos de error de Inventor: WM_CLOSE→OK→CANCELAR, registro en watchdog.log, testeado en vivo;
`-SinWatchdog` lo apaga). La nocturna del finde se agotó en la Fase 3 (calibración -Evaluaciones 96:
17,5 h + 38,5 h en 2 de 4 proyectos, parada manual) SIN llegar a medir; adoptó Soporte
(local_pressure_cost 60→10, coste 170,9→68,7) y familia nueva Eje en `calibracion-perfiles.csv`
(sin validar con --banco). Mediciones pendientes: relanzar SIN -Recalibrar. ✅ build sln 0/0,
suite 60 bloques verde. SIN commits. Detalle: HISTORIAL §87ª-undecies/duodecies.

**Actualización 87ª-terdecies (2026-07-27) — PENDIENTES ejecutados + PIPELINE F1-F3 + A2 cerrado**:
(1) **CLI del conocimiento** (§F9): verbo **`--explicar <familia>`** (informe_decisiones real desde
politicas.json, con evidencia por plano) + `--minar-decisiones` persiste `evidence.json`/
`estrategias.json`. (2) **Professional Knowledge Graph** (§F8, `ProfessionalKnowledgeGraph.cs`):
producto+contexto+documento+políticas unificados. (3) **A5**: humo CI.ps1 completo — banco OK
(P010 mejora a 94). (4) **A2 CERRADO**: `DefaultMaxCost` 320→**440** (peor caso 424,9 + margen,
biblioteca v20260724) → Validation **TODO OK (87/0/1)**. (5) **PIPELINE F1-F3**
(PLAN_PIPELINE_EXTRACCION_CONOCIMIENTO_PROFESIONAL.md): `RepositoryIndexer` + verbo **`--indexar`**
(en vivo: 5 proyectos, 2514 ficheros, 253 planos). Gated del pipeline: F6 PDF vectorial
(dependencia externa, decisión B), F10/F11 (lector COM fino). ✅ build 0/0, suite 60 verde.
Detalle: HISTORIAL §87ª-terdecies.

**Actualización 87ª-quaterdecies (2026-07-27) — Capa de INFERENCIA del pipeline (fases 6-12)**:
el pipeline pasa de HECHOS a CONOCIMIENTO («compilador de conocimiento»): (1) **F6+F7**
`KnowledgeInferenceEngine` — reglas inferidas (SI familia ∧ condición ENTONCES decisión, con lift
sobre la base) y **excepciones** («normalmente X, PERO si toleradas → Y»), condiciones observables
patron/roscas/toleradas. (2) **F10** `KnowledgeValidator` — 5 preguntas (evidencia/consistencia/
contradicción/ámbito/excepción) → Aceptada/Provisional/Rechazada. (3) **F11**
`ProfessionalRecommendationEngine` — «¿qué habría hecho el delineante EN ESTE CASO?» por capas
política→regla→excepción, cada respuesta con su motivo. GATED: F8 secuencia temporal (no observable
en .idw → sesión C1), F9 query masiva multi-plano (§F), F12 cableado automático (volumen D1).
✅ build 0/0, suite 61 verde. Detalle: HISTORIAL §87ª-quaterdecies y anexo II del PLAN_PIPELINE.

**Actualización 87ª-quindecies (2026-07-27) — MULTI-FUENTE (EngineeringDL como fuente de
proyectos)**: tres niveles de conocimiento sin contaminar el estilo de la casa. (1) **Quality
Filter**: `QualityScore/QualityVerdict` por proyecto en `--indexar` (un STEP suelto → Descartar).
(2) **Source Manager**: `Policy.Source` (procedencia por corpus, retro-compatible) +
`OfSource/Sources`. (3) **Master/External**: `--minar-decisiones --fuente <corpus>` NO toca el
politicas.json de la raíz (verificado: hash intacto); `--sin-raiz` lo fuerza. (4) **Knowledge
Fusion Engine** + verbo `--fusionar-politicas`: consenso Alto/Medio/ÚnicaFuente/Contradicción,
confianza ponderada por soporte, diferencias entre corpus (en vivo: 63+10 → 68, 5 Alto). GATED:
crawler/downloader web (usuario) y promoción consenso→canon (decisión con medida). ✅ build 0/0,
suite 62 verde. Detalle: HISTORIAL §87ª-quindecies y anexo III del PLAN_PIPELINE.

**Actualización 86ª-sexies (2026-07-23) — F1e-1/-2 cableados + 🛠️ SCRIPT DE CORRIDAS PENDIENTES**:
(1) **`tools/Corridas-Pendientes.ps1`** — script de DECISIÓN nocturna para uso posterior: espera
el fin de la cadena de calibración (marcador), build 0/0 + suite, corrida de VALIDACIÓN F1a
(`--generate --con-calibracion`), jueces `--validacion`/`--banco` + comparador vs
`20260720_113107`, decisión conservadora (banco solo se regenera si AMBOS jueces en verde; con
regresión documenta y deja la adopción a decisión humana), APPENDEA resultados/decisiones a
PENDIENTES y CONTEXTO y APAGA el equipo (`shutdown /s /t 60`; cancelar `shutdown /a`). **Debe
lanzarlo el usuario** (el clasificador de permisos bloquea el apagado al agente):
`powershell -NoProfile -ExecutionPolicy Bypass -File tools\Corridas-Pendientes.ps1`. Logs en
`logs\pendientes_<ts>\`. NO bisecta knobs ni corre A4. **Ampliado (86ª-septies)**: +`--metricas`
sobre la corrida F1a (run-*.csv), +biblioteca VERSIONADA (`calibracion-referencias_v<fecha>.csv`),
+las 3 corridas `--estrategia A|B|C` del DSO comparadas entre sí (omitibles con
`-SaltarEstrategias`; `-NoApagar` desactiva el apagado). Si Windows pidiera elevación para el
apagado: lanzarlo desde PowerShell elevada (nunca se guardan contraseñas en el script). (2) **F1e-1 HECHO**: tras el `SaveAs` del
despiece, `DrawingCreator` fotografía la hoja real y `AdpExecutionEvaluator` mide el plan ADP
contra lo dibujado → log + `.adp-execution.json`; (3) **F1e-2 parcial**: `.dso-evaluation.json`
con predicciones por estrategia + observado (modo ObservedSelectedOnly; error/regret plenos =
corrida dedicada). ⚠️ SIN COMPILAR (cadena en marcha). Detalle: HISTORIAL §86ª-sexies.

**Actualización 86ª-quater (2026-07-23) — SISTEMA INTEGRAL DE MÉTRICAS (Fases 0-2+4v1)**: plan
del usuario ejecutado en lo aditivo. Contratos multinivel (`DrawingQualityResult`,
`QualityMetricResult` con Status/Confidence — ausente = NotAvailable, jamás 0), catálogo
declarativo (~35 métricas snake_case, TODAS Informational con peso 0 — D7), versionado
(`QualityVersionStamp` + comparador que marca Incompatible), `HardGateEvaluator` (estructura
+∞ no compensable, CERO gates activos), collector Fase 2 (FeatureVector mapeado sin duplicar +
leader p90/p95 + cadenas cerradas + poda F1a del snapshot) y artefactos nuevos por plano
`.quality.json`/`.metrics.csv` (atómicos; los antiguos intactos). `AdpExecutionEvaluator` (F1d
puro: plan ADP vs plano dibujado). Score oficial/banco/umbral 320 INTACTOS; sin --banco-crear.
Fases restantes con bloqueo explícito: PENDIENTES §F1e. Inventario:
[METRICAS_INVENTARIO.md](METRICAS_INVENTARIO.md). ⚠️ SIN COMPILAR (cadena de calibración en
marcha; build+suite al terminar, bloque 68 `QualityMetricsFrameworkTests`). Detalle: HISTORIAL
§86ª-quater.

**Actualización 86ª-ter (2026-07-23) — ⚡ F1a/F1d IMPLEMENTADOS (corrida de consumo: los motores
DECIDEN)**: encargo "implementar inmediatamente F1a/F1d". (1) **Poda de redundantes** ejecutada:
`RedundancyResolutionPlanner` (Core) + fase en `PartDimensionPipeline` que BORRA el eslabón
derivable de una cadena cerrada (ISO 129; críticas jamás; `EnableRedundancyPruning`). (2)
**Esquema BASELINE** ejecutado en estructuras: `BuildChainTargets(..., DimensionScheme)` — todo
desde el datum del eje (`EnableBaselineScheme`). (3) **BOM ordenada** ejecutada:
`PartNumberer.EnableBomOrder` — numeración = orden del `BomPlanner` (fabricación primero,
comerciales al final) → tabla y globos salen ordenados. (4) **Estrategia ganadora del DSO**
ejecutada: `StrategyExecutionMapper` → `DocumentationExecutionPolicy` → el plan de cada pieza del
conjunto recorta detalles (`DrawingCreator.EnableStrategyExecution`); secciones del conjunto
GATED (se dibuja antes del despiece que decide). (5) `DocumentPlan.Strategy` transporta
datums+esquema. (6) **F1d**: `DrawnPlanAuditor` — el plano DIBUJADO contra el plan
(detalles/esquema/redundancia) → `auditoria_plan` + log. Tests `ExecutionConsumptionTests`
(bloque 67). ⚠️ SIN COMPILAR (cadena de calibración en marcha): build+suite = paso 0 al
terminar. **⚠️ La salida CAMBIA a propósito: la primera corrida tras compilar necesita
validación PROPIA y decisión de banco** (el banco del día se creó con la salida previa). REVERT:
los 4 switches a false. Detalle: HISTORIAL_TANDAS_2.md §86ª-ter.

**Actualización 86ª-bis (2026-07-23) — APRENDIZAJE A DOS NIVELES (comercial/montaje)**: métrica
`proposito_montaje` (0 = .ipt/comercial, 1 = .iam/montaje) dentro del propio vector;
`ReferenceLibrary.FindNearest` con FRONTERA DURA (pieza jamás se empareja con referencia de
montaje ni viceversa; ausente = compatible con bibliotecas antiguas; peso 0 SIEMPRE en el coste).
La estampan `DrawingFeatureReader` (por el modelo que referencia la vista del .idw) y
`DrawingFeatureExporter` (por el tipo de componente del builder). Cubre de golpe auto-calibración,
Banco 5 y consenso multi-experto. Test `RunNearestNeverCrossesPurpose`. Biblioteca y features
re-sellados en la sesión de calibración del día (orquestador v2). Build 0/0, suite 66 verde.
Detalle: HISTORIAL_TANDAS_2.md §86ª-bis.

## 📋 APARTADOS A FUTURO (consolidado al cierre de la 59ª) — QUÉ falta y POR QUÉ no se ha hecho

> **Vista consolidada y al día: [PENDIENTES.md](PENDIENTES.md)** (67ª — agrupado por qué bloquea
> cada punto). Esta sección se conserva como consolidado histórico de la 59ª con actualizaciones
> inline; al cerrar un punto, marcarlo en AMBOS.

**A. Activación de la maquinaria nueva (TODA apagada por defecto tras la 66ª)**
1. ~~Presión local como sustituto del confort~~ → **MEDIDO Y REVERTIDO (66ª, 2026-07-22)**: a
   valor 150 provoca regresión QA-visible en P010 (94→88, 6 cruces) — `LocalPressureCost = 0`
   de nuevo vigente, confirmado IDENTICAS vs referencia. Si se retoma: valores <150 o solo en
   familias no-Chapa vía calibración.
2. Bucle QA activo sobre P010 (`layout.enable_qa_action_loop`). *Por qué no:* cambia el
   comportamiento — exige corrida de validación con banco; activar sin medir viola la doctrina.
3. Asignación global cota→vista, huecos fríos del heatmap, saturación de detalles, crecimiento
   de detalles. *Por qué no:* ídem — cada uno es una corrida de calibración (o un
   `--auto-calibrar` que los explore juntos).

**B. Calibración y aprendizaje**
4. Re-entrenar `--auto-calibrar` contra la biblioteca con los 12 knobs (valorar búsqueda POR
   FAMILIA — ampliación nº6 del plan de calibración). *Por qué no:* ~2-5 h de corridas con
   Inventor; el punto global 1700/800 dañó a Chapa/P010 y la búsqueda por familia es la
   respuesta con medida.
5. Regenerar la biblioteca (`--referencias-crear` sobre los 227). *Por qué no:* ~1 h de
   Inventor abriendo los 227; hasta entonces los patrones por familia no ven las métricas
   nuevas (posición/presión/perceptuales).
6. Adoptar o no `EnableSemanticLayoutPriority=false` por estilo (medido: score-neutral/+2).
   *Por qué no:* es una decisión de estilo del usuario, no técnica.
7. P015 −2 residual. *Por qué no:* resistió a las 4 bisecciones individuales — exige corridas
   de COMBINACIONES (2^n) o aceptarla; coste/beneficio dudoso por 2 puntos.

**C. Fases gated de los planes v3/v4 (bitácoras respectivas con detalle)**
8. v3 F2 estrategias · F4 memoria de experiencias · F10 aprendizaje continuo. *Por qué no:*
   necesitan que `conocimiento.csv` ACUMULE meses de corridas reales — nació hoy con 24 filas.
9. v3 F6 optimización probabilística (beam/MCTS/annealing). *Por qué no:* la doctrina exige
   MEDIDA de que CD/Nelder-Mead se quedan cortos; no existe esa medida.
10. v3 F9 / v4 F12 consenso multi-experto. *Por qué no:* falta una SEGUNDA fuente de planos de
    referencia (otro delineante); la estructura (Reference por perfil, bibliotecas separadas)
    ya lo soporta.
11. v3 F7 IA híbrida · F12 gemelo digital. *Por qué no:* decisiones estratégicas del usuario
    (integración de IA, delineante objetivo).
12. v4 F2 motor semántico de conjuntos (función del componente: acceso/seguridad/elevación).
    *Por qué no:* necesita vocabulario del delineante/proyecto (sesión humana).
13. v4 F3 planificación de la información · F5-F8 planners específicos (secciones por
    utilidad completa, detalles por prioridad funcional, globos planificados, BOM inteligente).
    *Por qué no:* piden reglas de oficio que solo la sesión con el delineante puede dar; la
    señal de oclusión ya es el primer factor de F5.
14. ~~v4 F1 "Drawing Purpose Analyzer"~~ → **ACTIVADO (73ª)**: el usuario aportó la señal que
    faltaba como REGLA por extensión (`.ipt`→Comercial, `.iam`→Montaje) —
    `Core/Rules/DrawingPurposeAnalyzer.cs`, `Enabled=true`. Ya no depende de "¿quién pide el
    plano?". ⚠️ Cambia toda la salida (Comercial = sin cotas); banco a rehacer o REVERT.
15. v4 F9 ampliar el motor de normas (alturas de texto, espaciados, escala de hoja al
    `DraftingStandards`). *Por qué no:* migración mecánica pero amplia — merece tanda propia
    con corrida IDENTICAS.
16. v4 F11 evaluación documental (claridad/facilidad de lectura como métricas). *Por qué no:*
    definir "claridad" sin sesgo exige calibrar contra el delineante (nuevas métricas + pesos).

**D. Pendientes históricos que siguen vivos**
17. Sesión con el delineante (10-15 planos impresos → reglas/umbrales/perfiles + validar el
    estilo aprendido). *Por qué no:* requiere al usuario y al delineante.
18. Motores gateados a miniproyecto: contacto FINO por coplanaridad, 1ª corrida real del perfil
    Assembly (`CreateProfessionalAssemblyDrawing`), `PlaneDocumentKind.SheetMetal` desde el
    flujo de pieza. *Por qué no:* disciplina COM — cada uno exige miniproyecto/corrida propios.
19. Ergonomía Desktop (WPF: selector de perfil, vista previa, resaltado de críticas). *Por qué
    no:* decisiones de UX del usuario.
20. Limpiezas menores: `Infrastructure/FileSystemService.cs` sin consumidores;
    `Rules/ComponentClassifier` sin test propio.

## ⚡ NOTA DE ACTIVACIÓN (2026-07-20): PRESIÓN LOCAL COMO SUSTITUTO DEL CONFORT — ✅ RESUELTA EN LA 66ª (medida y REVERTIDA; registro histórico)

El usuario ordenó ejecutar el experimento nº1 sin corrida de validación. Aplicado:
`DrawingLayoutHelpers.LocalPressureCost = 150` pasa a VIGENTE (antes 0/apagada; radio 6 cm;
confort sigue OFF desde el gate B). Razonamiento del valor: 150 queda entre el tramo bajo y
medio del leader (60/180), muy por debajo del cruce (800) y del solape (2000) — reparte textos
apelotonados sin poder comprar jamás un defecto visible (y las guardias lo garantizan además
por conteo). REVERT: 0. Sigue calibrable (`layout.local_pressure_cost` [0,400]).
**Desenlace (66ª, 2026-07-22)**: la corrida `20260722_071403` + `--banco` midió regresión
QA-visible (P010 94→88 por 6 cruces-linea) pese a mejorar el estilo → aplicado el protocolo de
esta misma nota: `LocalPressureCost = 0` y corrida de confirmación `20260722_072308` (banco
exit 0, IDENTICAS vs `20260720_113107`). Detalle: HISTORIAL §66ª.

## ✅ 54ª TANDA COMPLETADA (2026-07-20) — resumen ejecutivo

**Todo validado al cierre: build 0/0, suite 34 bloques en verde.** *(El "sin commit" de la
retención terminó ese mismo día: `fb9130c` + `80f9113`/tag `tanda-54` — ver el punto "LOTE
COMMITEADO" al final de esta sección.)*

1. **`--con-calibracion`**: el generador LEE `calibracion-perfiles.csv` y aplica por familia.
2. **Biblioteca 227/227 verificada** + `--patrones` (umbral humano de leader ~40/78 mm).
3. **ENTRENAMIENTO contra los 227 COMPLETADO** (`20260720_092516`, 12 evals, exit 0): mejor
   punto 130,07 (−2,3 %) = jerarquía 1700 + leader 800 + **semántica de layout OFF** + confort
   y nobles ON. HALLAZGOS: contra el delineante, apagar nobles/confort EMPEORA (contrario a la
   1ª auto-calibración — la pista del gate "apagar nobles" queda desacreditada); apagar la
   semántica de layout es lo que MÁS acerca al estilo humano Y es interruptor de bisección del
   gate — ambas señales apuntan al mismo mando. Soporte (311) es la familia más lejana.
4. **BUG ARREGLADO — listón entre referencias**: los perfiles del día 15 (costes contra la
   referencia vieja) bloqueaban la adopción. `CalibratedProfile.Reference` (CSV 6 columnas,
   retrocompatible): un cambio de referencia REINICIA el listón. Las 4 familias adoptaron el
   punto del delineante (reconstrucción determinista desde el log).
5. **Plan "planificación visual" (usuario) EVALUADO E IMPLEMENTADO el hueco real** (54ª):
   presión LOCAL en el coste del optimizador + crecimiento de detalles calibrable (detalle en
   la sección siguiente) → knobs `layout.local_pressure_cost` y
   `pipeline.detail_target_sheet_fraction`.
6. **plan_calidad.md (usuario) CREADO Y EJECUTADO P1+P2+F3v1+F7v1**: `SheetHeatMap` (mapa de
   calor unificado), `DimensionViewAssignmentPlanner` (asignación global cota→vista, OFF,
   knob `pipeline.enable_global_view_assignment`), métricas `presion_max/media` +
   `celdas_calientes_pct` en el vector/informes, y `QualityActionAdvisor` (el QA propone
   acciones `accion_sugerida_N` en el .quality.txt). Catálogo del binder: 9 knobs.
7. **ARQUITECTURA_SISTEMA.md creado**: mapa fichero a fichero + mandos de calidad completos.

**CORRIDAS DE VALIDACIÓN EJECUTADAS (mismo día — detalle en HISTORIAL §54ª):**
- `--con-calibracion` (`20260720_110029`): el estilo del delineante SE NOTA (leaders 108→37 mm
  en P008, detalles nuevos en P012/P013, alineación arriba); P008/P019 → 100, P004 → 98; pero
  **P010 92→76** (jerarquía 1700+leader 800 castigan a Chapa). Neto −8.
- **Bisección `EnableSemanticLayoutPriority=false`** (`20260720_110902`): las 3 regresiones del
  gate NO cambian (P010 82, P011 98, P015 98 idénticas) y P008 sube a 100 → **interruptor
  EXONERADO del gate; apagarlo es score-neutral (+2) y es la dirección del delineante**.
  Revertido a true; build 0/0 + suite verificados.

**BISECCIÓN COMPLETADA — DIAGNÓSTICO CERRADO (matriz completa en HISTORIAL §54ª):**
- **P010 −10 ← EnableComfortDepth** (OFF a solas: 82→94, por encima del banco; coste P012 −2).
- **P011 −2 ← tabla sólida** (`BlocksDimensionLines`; no-sólida recupera el 100 — pero la
  solidez fue petición explícita del usuario 2026-07-14).
- **P015 −2 ← RESIDUAL** (resiste a semántica/jerarquía/confort/tabla).
- Semántica OFF y jerarquía 600 EXONERADAS (y semántica OFF sube P008 a 100 = gratis por estilo).
- **🎯 GATE CERRADO — PAQUETE B ADOPTADO por el usuario (2026-07-20)**: lote completo +
  `EnableComfortDepth = false` como vigente. Scores del paquete: P010 94 (por encima del banco
  pre-lote), P019 100, P004/P008/P011/P012/P015 98 — neto ≈ +4, mínimo del proyecto sube.
  **Nueva corrida de REFERENCIA: `output/20260720_113107`**; banco REHECHO desde ella
  (12 columnas, `--banco` sanity exit 0). El trade-off de estilo del confort queda anotado:
  probar PRESIÓN LOCAL como sustituto es el primer experimento de la próxima calibración.
  Semántica OFF sigue disponible gratis (no incluida en B; adoptable en otra decisión).
- **LOTE COMMITEADO** — la retención terminó: commit `80f9113` (tag `tanda-54`) sobre
  `fb9130c` (commit del propio usuario desde su cuenta Xkmarasa, 10:13, con el lote 51-53 +
  mañana de la 54ª). Árbol limpio. Los .md viven ahora en `documentacion/` (reorganización
  del usuario, incluida en el commit).

**Decisiones que estaban pendientes — desenlace**: (a) gate → ✅ RESUELTO: el usuario eligió el
paquete B ("b"); (c) plan v2 → ✅ EJECUTADO por tandas 55ª-57ª (y v3/v4 en v1, 58ª-59ª).
Siguen ABIERTAS: adoptar o no semántica OFF por estilo (score-neutral), y re-entrenar con los
12 knobs con búsqueda POR FAMILIA (el daño de `--con-calibracion` en P010 venía de aplicar
1700/800 a Chapa; alternativa: retirar la fila Chapa de calibracion-perfiles.csv) — ambas en
«📋 APARTADOS A FUTURO».

## 🔄 54ª TANDA (registro de sesión original) — ✅ CERRADA; todo lo "EN CURSO" de esta sección terminó y está validado (registro histórico)

**Hecho en esta tanda (bitácora 54ª en PLAN_CALIBRACION_AUTOMATICA.md):**
- Biblioteca del delineante VERIFICADA COMPLETA: `calibracion-referencias.csv` con 227/227
  planos (Estructuras 110 · Tolvas 73 · Diseño mecánico 25 · 14142 11 · Depósitos 8).
- `--patrones` sobre los 227 ejecutado (Fase 8 con datos reales): umbral humano de leader
  ~40 mm (migrar a detalle) y ~78 mm (largo); detalle presente en 205/227 planos.
- **Pendiente 3 EJECUTADO — `--con-calibracion`**: el generador LEE `calibracion-perfiles.csv`
  y aplica por familia (`Core/Calibration/FamilyParameterResolver.cs` nuevo + cableado en
  `App/Program.cs`; OFF por defecto; con `--auto-calibrar` se ignora). 2 tests nuevos en
  `CalibrationProfilesTests`; suite en verde, build 0/0 ANTES de lanzar la corrida.

**EN CURSO — NO COMPILAR HASTA QUE TERMINE** (regla de la 50ª): entrenamiento
`--auto-calibrar 14142-9077-301.iam --referencia calibracion-referencias.csv --evaluaciones 12
--algoritmo cd` en corrida `output/20260720_092516` (arrancó 09:25). Al terminar:
1. Leer del log la evolución del coste, el emparejamiento (nombre/similitud/sin referencia,
   auditado en eval 1) y las familias ADOPTADAS en `calibracion-perfiles.csv`.
2. Cerrar la bitácora 54ª del plan con la tabla de evaluaciones y appendear la 54ª al HISTORIAL.
3. Compilar/testear lo que quedara pendiente de validar (plan de planificación visual, abajo).
4. Siguiente experimento natural: corrida `--generate --con-calibracion` y comparar contra el
   banco (los planos de familias calibradas deberían acercarse al estilo del delineante).

**PLAN "planificación visual" (pegado por el usuario 2026-07-20) — EVALUADO E IMPLEMENTADO EL
HUECO REAL (⚠️ SIN COMPILAR NI TESTEAR — esperar al fin de la corrida):**
- Veredicto contra el código: puntos 2 (migrar todo lo contenido en el detalle) y 5 (caja de
  texto reservada) YA EXISTÍAN; el hueco real eran 3+4 (presión LOCAL en el coste — SpacePressure
  y AnnotationDensity son globales y la rejilla solo daba 8 puntos-destino) y 6 (los detalles
  no crecen: objetivo fijo 0,5 × lado menor útil).
- Implementado: término de PRESIÓN LOCAL de pareja en `DimensionLayoutOptimizer` (Settings
  `LocalPressureRadiusCm`/`LocalPressureCost`, simétrico → descenso sigue monótono; coste
  invisible al QA, las guardias siguen mandando), interruptores
  `DrawingLayoutHelpers.LocalPressureCost = 0` entonces, hoy `LocalPressureCost = 60` (79ª) y
  `LocalPressureRadiusCm = 6`, mando `PartDimensionPipeline.DetailTargetSheetFraction = 0.5`
  (vigente exacto; subirlo deja crecer detalles SOLO si SearchSpot encuentra hueco), y 2 knobs
  nuevos en el binder: `layout.local_pressure_cost` [0,400] y
  `pipeline.detail_target_sheet_fraction` [0.4,0.8] — la PRÓXIMA auto-calibración ya puede
  explorarlos hacia el estilo del delineante. Tests: `RunLocalPressureCases` en
  `DimensionLayoutOptimizerTests`.
- NO implementado (siguiente peldaño, con medida): 2º nivel de detalles post-layout (bucle
  zona saturada → detalle → re-layout en la misma vuelta) y asignación cota→vista global.

## Sin acciones bloqueantes — estado de calidad global

Los peores planos del proyecto pasan de {66–72, 82, 90} a **{96, 97, 98}**; mínimo global del
proyecto: **94 (P010, tras el paquete B del gate — antes ≈90/82)**. Residuales finos (2 `sin_ancla`, 4 tramos sacrificados por `cruce`
entre E01/E03): abordar solo si el delineante lo pide al revisar los planos reales.

## ➡️ PLAN v5 EJECUTADO — ✅ RESUELTO (la validación llegó con el gate de la 54ª, paquete B; sección conservada como registro)

Fases 1 y 4 COMPLETAS (oclusión validada por miniproyecto y cableada a las secciones del
perfil Assembly; contacto v1 logueado en estructuras; reutilización de vistas extendida a
CHAPA); Fase 2 = calibración con corridas; **Fase 3 requiere al usuario** (sesión con el
delineante); Fase 5 solo queda la ergonomía Desktop (WPF, decisiones de UX). Detalle y gate
esperado: bitácora v5 del plan. El lote 51-52+v5 sigue SIN COMMIT con la decisión de las tres
regresiones −2 (P010/P100/P011) pendiente de su validación.

## ⚠️ ESTADO 2026-07-14 ~12:30 — ✅ RESUELTO (lote validado y commiteado en la 54ª; registro histórico)

**Medido ya** (corrida `20260714_115241`, banco exit 1): el peldaño de REDISTRIBUCIÓN con 2
reducciones fue **net-negativo** (P021 −6, P012 −6, P100 −2, P011 −2; P019 +2 y P004 +4
mejoran) — la figura a 1:50/1:100 disparaba cruces y leaders. **Apagado**
**con guardia, no apagado** (`MaxScaleReductionRungs = 1`): la guardia que este párrafo pedía
**YA EXISTE** desde entonces — `DimensionLayoutOptimizer.AcceptScaleReduction` evalúa la vuelta
reducida y **restaura la escala previa** si no baja la presión o empeora cruces/leaders
(`DrawingLayoutHelpers` §3012-3041). Corregido en la 97ª: el texto anterior decía «apagado
(`= 0`) … guardia que no existe» y las dos mitades eran falsas.

**Añadido después y pendiente del gate en curso**: (a) tabla SIEMPRE a pie de página — si no
cabe junto al cajetín al 60 %, el planner SUELTA columnas prescindibles (Ref.→Masa→Descripción;
las 5 de fabricación nunca) antes de subirla (`PartInfoTablePlanner.DroppableHeaders`, tests);
(b) puente final: `FunctionalDimensionRegistry` (cotas-funcionales.csv junto al modelo →
etiqueta «funcional» por valor de modelo → crítica), `ContactDetector` v1 (cajas de mundo,
puro, SIN cablear a estructuras aún) y `SemanticCalibrationAdvisor` (recomienda umbrales, no
los aplica). Señal de oclusión: miniproyecto COM pendiente.

**Última medida (corrida `20260714_121241`, peldaño ya apagado)**: P012 y P021 RECUPERADOS
(el peldaño era su causa), P019 96→98 y P004 94→98 se mantienen; quedan 3 regresiones de −2
(P010 92→90, P100 100→98, P011 100→98) atribuibles a suelos semánticos y/o tabla sólida —
banco exit 1. Métricas positivas del mismo lote: P019 alineación 33→83, P010 alineación
81→100, P012 gana un detalle (14 % migrado); P100 leaders 84→105 mm (el asesor ya lo señala).
**El USUARIO hará la validación final** ("continúa con el plan hasta el final y ya después lo
validaré yo") — para bisecar las 3 regresiones: `EnableSemanticLayoutPriority = false` o quitar
`BlocksDimensionLines` de la tabla, una por corrida. El asesor de calibración está CABLEADO a
la salida de `--banco` (recomendaciones informativas). 23 bloques de test en verde; commit de
tandas 51-52 RETENIDO.

## ➕ PLAN v6 "delineante pro" AÑADIDO AL LOTE (2026-07-14 ~13:15, plan pegado por el usuario)

Implementado SOBRE el lote retenido (bitácora v6 del plan con la auditoría completa):
jerarquía endurecida (`ProOrderInversionCost` 1500), leader kilométrico a 700, profundidad de
CONFORT (3 cm, 12/cm×peso — `EnableComfortDepth`), **peldaño de redistribución REACTIVADO (=1)
con la guardia que exigía `_115241`** (`AcceptScaleReduction`: presión baja estrictamente sin
comprar cruces/leaders, o se REVIERTE la escala), huecos nobles (arriba-derecha a igual
ocupación), `plano_saturado` en Statistics, y carácter por perfil
(`ProfileStyleConfig.LeaderCostFactor`/`OrderStrictnessFactor`). `Result` expone
`LineCrossings`/`LongLeaders`/`SpacePressure`. 23 bloques en verde (el test de jerarquía del
lote tenía un artefacto de cruce en su escenario — aislado con `LineCrossingCost: 0`).
⚠️ Las corridas `20260714_125511`/`_130241` NO llevan esta capa; la próxima corrida valida
TODO el lote. En `_130241` (comparada): P019 96→100 y P004 94→98, P100/P011 −2 conocidas,
**P010 92→86 (peor que el −2 conocido — mirar qué interruptor tocó esa corrida)**.

## 🎯 GATE DEL LOTE EJECUTADO — corrida `20260714_135546` — ✅ RESUELTO EN LA 54ª (paquete B, ver arriba; sección conservada como registro)

Corrida del lote COMPLETO (51-52+v5+v6+v7) vs `20260714_101423` → `--banco` exit 1 con **3
regresiones de score** (neto −4): **P010 92→82** (5 cruces nuevos; hipótesis: jerarquía 1500 +
confort — la inversión '250'↔'448' NI se resuelve, las PRO la denuncian), **P015 100→98**
(cruce nuevo, leaders 40→70 — ¿zonas nobles?), **P011 100→98** (conocida del lote previo).
**Mejoras: P019 96→100 (objetivo histórico logrado), P004 +4, P008 +2**; leaders más cortos en
8 planos (P008 108→46 mm). **La guardia del peldaño funcionó** (8 disparos: 3 aceptados, 5
revertidos — ninguna compra de cruces). **Las PRO son score-neutrales y no gatean, confirmado**
(E01 0→6 warnings sin regresión). Bisección sugerida y detalle: plan §"GATE DEL LOTE
EJECUTADO". Commit RETENIDO; decide el usuario: aceptar neto o bisecar (1º
`ProOrderInversionCost→600`, 2º `EnableNobleFreeRegions→false`, 3º `EnableComfortDepth→false`).

## ➕ PLAN v7 "reglas profesionales" AÑADIDO AL LOTE (2026-07-14 ~13:45)

Checks de oficio PRO-01…18 (bitácora v7 del plan): warnings `pro-*` VISIBLES pero sin
penalización de score y EXCLUIDOS del gating del banco (`ProWarningCount` en el parser,
`gatingWarnings = total − pro` en `Compare`, columna `ProAvisos` + delta). Core:
`QualityProfessionalRules.cs` (jerarquía invertida final, familias mezcladas, auxiliares
largas/cruzadas, vistas desalineadas, detalle pisando vista/tabla, tolerancias
dispersas/mezcladas — tope 3/categoría). QA: `AnalyzeProfessionalRules` con interruptor
`EnableProfessionalRules`. Diferidos con motivo: PRO-06/08/10/12/13/15 (señales del generador
o calibradas). Suite en verde + build 0/0. ⚠️ Ojo al validar: los `.quality.txt` llevarán
avisos `pro-*` nuevos (a propósito) — `--banco` seguirá exit 0.

## Lo que HABÍA sin commitear en el árbol — ✅ RESUELTO (todo commiteado: `fb9130c` + `80f9113`/tag `tanda-54`; registro histórico del contenido del lote)

**Añadido 2026-07-15 (plan de calibración automática, ver su bitácora)**: `Core/Calibration/*`
(FeatureVector, FeatureExtractor, SimilarityEngine, ParameterSpace, ParameterOptimizer,
PartFamilyClassifier, ProfileLearner, PatternAdvisor) + 5 bloques de test;
`Inventor/CalibrationParameterBinder.cs`, `Inventor/DrawingFeatureExporter.cs` (emisión de
`*.features.csv` en builders de pieza y estructura; interruptor `EnableFeatureExport`, REVERT
false), `Inventor/DrawingFeatureReader.cs`; `Infrastructure/FeatureVectorFile.cs` y
`Infrastructure/CalibrationFiles.cs`; `App/AutoCalibrationMode.cs` + verbos CLI nuevos en
`Program.cs`; los interruptores del catálogo del binder pasaron de `static readonly` a
mutables (defaults intactos). Ampliación informes: `Core/Calibration/CalibrationReportBridge.cs`
(estadísticas del plan en el `.quality.txt`, builders reordenados para enriquecer antes de
persistir), `BaselineMetrics`/banco con columnas `CrucesAprox`/`SolapesTexto` (informativas,
retrocompatibles) y 2 consejos nuevos en `SemanticCalibrationAdvisor`. Memoria (2026-07-15,
ver INVENTOR_BUGS §Memoria): barrido de documentos huérfanos en
`ReleaseInventorComPressure(app, log)` (los 3 builders pasan app) + guardia de reinicio
preventivo por WorkingSet en `InventorJobRunner` (`MaxInventorWorkingSetBytes`, default 8 GB);
lectura inicial del conjunto tras `RunResilient` y `--features` cierra su Inventor.
Biblioteca del delineante (2026-07-15): `Core/Calibration/ReferenceLibrary.cs` + tests,
`ReferenceLibraryFile`, verbo `--referencias-crear` (archivo `calibracion-referencias.csv`) y
emparejamiento por similitud estructural en `AutoCalibrationMode` (`MaxContextDistance`).

Todo el lote "delineante": v4 Fases 2-3 (intención de vistas, sección A-A validada, estilo por
perfil), PLAN_SEMANTICA completo (Overall/Functional, PriorityOrder, InspectionProfile,
umbrales por perfil), suelo semántico al optimizador, tabla sólida + pie de página con soltado
de columnas, puente final (cotas-funcionales.csv, ContactDetector v1, asesor de calibración en
`--banco`), el peldaño de redistribución APAGADO tras medirse, **y el plan v5 ejecutado**:
señal de OCLUSIÓN cableada (la sección A-A del perfil Assembly solo con componentes ocultos —
`ProbeOccludedOccurrences`/`RequireOcclusionSignal`), contacto v1 logueado en estructuras
(`LogContactPairs`), reutilización de vistas EXTENDIDA A CHAPA (`TryReuse` por nombre en
`SheetMetalDrawingBuilder` + la escalada/reintento conservan vistas de chapa), y la consola de
diagnóstico `tools/ViewDiag` (fuera de la sln). Interruptores para bisecar las 3 regresiones
−2: `PartDimensionPipeline.EnableSemanticLayoutPriority` y `ViewObstacles.BlocksDimensionLines`
(tabla); para la chapa: `DrawingLayoutHelpers.EnableViewReuseOnEscalation`. Mandos de detalle
por perfil (P010): `MaxDetailViews`/`LocalNeighborhoodFraction`/`AggressiveMigration` —
defaults vigentes, activarlos es calibración. Detalle completo:
PLAN_SEMANTICA_Y_REGLAS_DE_ACOTADO.md §9, bitácora v5 del plan y HISTORIAL §51ª-52ª.

## ➡️ PLAN DE CALIBRACIÓN AUTOMÁTICA — EJECUTADO ENTERO — ✅ OBJETIVO CUMPLIDO EN LA 54ª (entrenado con los 227; biblioteca COMPLETA; registro histórico)

**Objetivo vigente**: entrenar el sistema con los **227 planos acotados a mano de
`C:\Users\jordinana\Desktop\Camarasa\227_idw`** (fuente canónica de la biblioteca desde la 86ª;
Estructuras 110 · Tolvas 73 · Diseño mecánico 25 · 14142 11 · Depósitos 8):
`--referencias-crear` construye `calibracion-referencias.csv` (EN CONSTRUCCIÓN al cierre de la
53ª) y `--auto-calibrar --referencia <ese fichero>` ajusta los parámetros hacia el estilo del
delineante emparejando por similitud estructural; lo aprendido se acumula por familia en
`calibracion-perfiles.csv`. Detalle del flujo: plan §"OBJETIVO VIGENTE"; sesión completa:
HISTORIAL §53ª.

**Implementado entero en una tanda** ([PLAN_CALIBRACION_AUTOMATICA.md](PLAN_CALIBRACION_AUTOMATICA.md),
bitácora completa allí): módulo nuevo `Core/Calibration` (puro, 5 bloques de test nuevos —
suite 28/28 en verde, build 0/0) con los 4 componentes del plan: **FeatureExtractor** (~45
métricas por plano desde `SheetSnapshot` — idénticas para plano generado y de referencia —
incluidas las visuales de la Fase 9), **SimilarityEngine** (coste ponderado configurable en
`calibracion-pesos.csv`), **ParameterOptimizer** (descenso coordinado + Nelder-Mead,
deterministas, con límites, presupuesto y caché) y **ProfileLearner** (calibración por familia
con mantener-o-mejorar, persistida en `calibracion-perfiles.csv`) + **PatternAdvisor** (Fase 8,
informativo). Cableado: cada corrida emite `<plano>.idw.features.csv` junto al `.quality.txt`
(interruptor `DrawingFeatureExporter.EnableFeatureExport`, REVERT false); CLI nueva:
`--features <idw|carpeta>` (vectores de planos del delineante), `--similitud <gen> <ref>`,
`--patrones [carpeta]`, `--calibracion-pesos-crear` y `--auto-calibrar <iam> --referencia
<carpeta> [--evaluaciones N] [--algoritmo cd|nm]` (una generación completa por evaluación;
restaura los vigentes al acabar). Parámetros calibrables v1 (`CalibrationParameterBinder`,
único escritor de los interruptores — que pasaron de `readonly` a mutables con defaults
INTACTOS): pro_order_inversion_cost, pro_leader_high_cost, enable_comfort_depth,
enable_noble_free_regions, max_scale_reduction_rungs, enable_semantic_layout_priority.

**Ampliación (mismo día)**: los informes de calidad quedan actualizados al plan —
`CalibrationReportBridge` vuelca en las Estadísticas de cada `.quality.txt` las métricas que el
QA clásico no medía (`cruces_aprox`, `solapes_texto`, `separacion_min_mm`, equilibrio/
homogeneidad/espacio negativo/margen…; observaciones, el score NO cambia y no pisa claves del
analizador); el banco gana 2 columnas informativas (`CrucesAprox`, `SolapesTexto`) con
compatibilidad total hacia atrás (banco de 10 columnas → null, sin deltas fantasma), y el
asesor de calibración recomienda sobre ambas. Bitácora: sección "Ampliación" del plan.

**Primera corrida de auto-calibración COMPLETADA (2026-07-15, `20260715_101736`)**: 6
evaluaciones (una generación completa por evaluación) contra la referencia pre-lote
`20260714_101423` convertida a vectores. Coste 38,23 → **25,66** (−33 %); el descenso encontró
que apagar `EnableNobleFreeRegions` es lo que MÁS acerca el lote a la referencia (37,0→25,7) —
dato directo para la bisección del gate (P010/P015/P011). Perfiles por familia persistidos en
`calibracion-perfiles.csv` (Placa 0 · Estructura 8,80 · Chapa 27,38 · Soporte 69,29);
parámetros vigentes restaurados. Detalle e interpretación: bitácora del plan. Arreglos de la
corrida: lectura inicial del conjunto tras `RunResilient` (bug RPC entre corridas) y
`--features` cierra su Inventor al acabar.

**Corrida de prueba `20260715_123916` (2026-07-15, tras los arreglos de memoria)**: media
96,8; `--banco` reproduce EXACTAMENTE el estado conocido del gate — las 3 regresiones
(P010 82, P011 98, P015 98) y las mismas mejoras (P019 100, P004 98, P008 98) que la corrida
del gate `20260714_135546` → todo lo añadido hoy (features, bridge de informes, memoria) NO
mueve ningún score. Inventor terminó en 1,8 GB (guardia de 8 GB sin disparar — corrida corta
con 2 relanzamientos RPC que resetean memoria); el barrido de huérfanos cerró 0 en jobs sanos
(ver INVENTOR_BUGS §Memoria). La decisión del gate sigue siendo la única pendiente.

**Validación pendiente (usuario, mediante corrida)**: los scores deben salir IDÉNTICOS a
`20260714_101423` — la emisión de features no toca el pipeline. Diferencias INTENCIONALES:
`*.features.csv` nuevos, líneas `[Features]` en el log y líneas nuevas en la sección
Estadísticas de cada `.quality.txt` (cruces_aprox, solapes_texto, equilibrio…). `--banco`
contra el banco vigente: sin deltas de las métricas nuevas (solo comparan si ambos lados las
tienen). Al aprobar y rehacer el banco, el CSV pasa a 12 columnas. Este código se SUMA al lote
retenido (51-52+v5+v6+v7): un solo gate valida todo.

**Pendiente que sigue vivo tras esta tanda**: 1) decisión del gate del lote (bloquea el
commit); 2) sesión con el delineante — ahora produce además las REFERENCIAS del calibrador
(`--features` sobre sus planos); 3) calibraciones finas → sustituidas por `--auto-calibrar`
cuando haya referencias; 4) motores gateados a miniproyecto (contacto fino, corrida real del
perfil Assembly, `PlaneDocumentKind.SheetMetal` desde el flujo de pieza, perfiles
Inspection/Assembly consumiendo Tags); 5) ergonomía Desktop; 6) ampliaciones del calibrador
solo con medida: más métricas (objetivo 100-200), CMA-ES/annealing, búsqueda separada por
familia.

## Todo lo PENDIENTE (consolidado tras el plan v5) — ⚠️ SUSTITUIDO por «📋 APARTADOS A FUTURO» (arriba); registro histórico

1. **Decisión del usuario al VALIDAR** (bloquea el commit de todo el árbol): corrida vs
   `20260714_101423` + `--banco`. Esperar DIFERENCIAS intencionales (tiempos de chapa a la
   baja con «vista(s) reutilizadas»; sin secciones donde no hay ocultos; bandas de tabla con
   columnas soltadas y NINGUNA elevada) y las 3 regresiones −2 conocidas (P010/P100/P011):
   aceptarlas o bisecar por interruptor (una corrida por interruptor).
2. **Sesión con el delineante** (plan v5 Fase 3 — REQUIERE al usuario): 10-15 planos impresos;
   cada marca → regla/umbral/perfil, con el asesor de `--banco` guiando.
3. **Calibraciones** (Fase 2; una por corrida): espaciados, `MinDimsPerCluster`, escalas de
   detalle, `AggressiveMigration` para P010.
4. **Motores nuevos gateados a miniproyecto**: contacto FINO (coplanaridad/agujeros
   enfrentados — base probada) y su consumidor semántico (mapeo cota→par de piezas); primera
   corrida real del perfil Assembly (`CreateProfessionalAssemblyDrawing`); cablear
   `PlaneDocumentKind.SheetMetal` desde el flujo de pieza.
5. **Ergonomía Desktop** (Fase 5, única pieza del plan v5 sin código): selector de perfil,
   vista previa de secciones, resaltado de críticas — WPF con decisiones de UX.

## ESTADO VIGENTE (2026-07-29, cierre de la 92ª) — leer esto primero

**Punto de entrada operativo**: [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md) (3 frentes con su
protocolo exacto). Resumen del estado:

- **Código**: build 0/0 + suite verde **en copia aislada** (`scratchpad\build-pke-v2`), no en
  main — la corrida diurna ocupó Inventor toda la mañana. ⚠️ **TODO sin commitear desde
  `5e8efa6`**: fix F23 (AssemblyReader iterativo) · módulo PKE completo (v1+v2+v3) · consumo ON
  por defecto + `--sin-delineante` + secciones · fase 5 del script y sus fixes. Commits solo bajo
  orden del usuario.
- **Corrida diurna `pendientes_20260729_082759`: COMPLETADA** (08:28→10:20). A2 (227/227),
  F1a con y sin calibración, jueces, banco regenerado, estrategias A/B/C y **la fase 5 de
  discrepantes entera**. Dos pasos salieron exit 2 por causas ajenas al motor (ver «bugs del
  día») y se han REPARADO a mano con el binario corregido.
- **Resultado central del día — el consumo de conocimiento da DELTA 0 también en los tres
  proyectos discrepantes** (Depósito 75·61·71·94 · Tolva 71·71·73·69 · Soportación 79·73·87·76,
  idénticos con y sin). No es que el conocimiento sea inerte: **el gate no llega a la
  generación**. El diagnóstico fino está en PENDIENTES §I2 y la palanca nueva es D9 (punto de
  aplicación de secciones en el conjunto + modo «conjunto acotado»).
- **PKE (fase 5 del ciclo) — el frente que más avanzó**: K3 COMPLETADO (227/227 planos → 541
  hechos válidos, 0 rechazados; 0 patrones promovibles con el umbral duro pero 8 candidatos
  cerca, encabezados por `repetidas-espejo` 18/18 al 100%). Implementadas las DOS revisiones del
  usuario: contexto completo, catálogo de **75 preguntas en 15 grupos A-O**, 6 pasadas, consenso
  entre modelos, trazabilidad, objetivo («para qué»), **4 niveles** (Observation/Inference/
  **Hypothesis**/Principle), **Knowledge Graph** (624 nodos, 1.315 aristas), **vistas a TRES
  niveles** (fabricación/conjunto/montaje → 5 recetas replicables minadas) y **tablas**
  (aparición, colocación respecto a las figuras y columnas). Detalle de arquitectura:
  [ARQUITECTURA_SISTEMA.md](ARQUITECTURA_SISTEMA.md) §15.
- **Decisión vigente del usuario**: el analista es **SOLO Claude**. El contraste con ChatGPT se
  hace por canal MANUAL a través de **[conocimiento.md](conocimiento.md)** — la exportación
  legible de todo el conocimiento extraído (el almacén real sigue en `227_idw\pke\*.json`).
- **Bugs propios encontrados hoy** (los tres en [INVENTOR_BUGS.md](INVENTOR_BUGS.md)):
  (1) un verbo desconocido hace que `App.dll` caiga al modo por defecto y **abra Inventor**,
  contaminando la corrida en marcha; (2) `--comparar-decisiones` no emparejaba el plano de
  conjunto por el sufijo `_Conjunto` (0 planos casados → exit 2), ARREGLADO; (3) `sheet.CustomTables`
  no incluye listas de piezas/revisiones/taladros — **las BOM de los 227 eran invisibles**,
  ARREGLADO en el lector.
- **Canario F23 y re-extracción D7: LANZADOS a las 10:33** (ver SIGUIENTE_SESION §FRENTE 2 para
  el estado exacto). Lo ya cerrado: build+suite verdes **en main** y **el juez de identidad del
  F23 PASA** — el F1a del 14142 da 24 planos idénticos a la referencia salvo el campo de reloj
  `tiempo_analisis_ms`, o sea que la reescritura iterativa del `AssemblyReader` **no cambió el
  orden de recorrido**. Pendiente: que el Inkjet TERMINE (el 1er intento fue un falso verde por
  un bug propio de comillas; relanzado) y la re-extracción D7 de las tablas.

## RESULTADOS AUTOMATICOS de Corridas-Pendientes.ps1 (2026-07-23 19:59)

> **MAPA COMPLETO de outputs para el analisis: MAPA_RESULTADOS_NOCHE.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)***

- Cadena de calibracion previa: [2026-07-23 19:57:31] RESULTADO FINAL: --validacion exit 1 | --banco exit 1
- BUILD FALLO: nada mas se ejecuto (revisar build.log).
- Estado final: ABORTADO en build
- Log completo: logs\pendientes_20260723_140717\ (paso_*.log).
- NO se biseccionaron knobs (F1a activo contaminaria la medida) ni corrio A4 (sin modelo).


## RESULTADOS AUTOMATICOS de Corridas-Pendientes.ps1 (2026-07-24 12:16)

> **MAPA COMPLETO de outputs para el analisis: MAPA_RESULTADOS_NOCHE.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)***

- Build 0/0 y suite verde con F1a (86-ter) + metricas (86-quater) + firma de decision (87a) activos.
- A2 HECHO: biblioteca 227 regenerada con firma de decision + semantica (decision_*).
- Calibracion multi-proyecto: SALTADA (-SaltarCalibracion).
- Corrida A (F1a + calibracion): C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260724_112025 (primera con poda de redundantes + baseline + BOM ordenada + DSO ejecutado).
- Corrida B (F1a sin calibracion): C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260724_114832 (aisla knobs de perfiles).
- Jueces corrida A: --validacion exit 1 | --banco exit 1.
- Juez corrida B (sin calibracion): --banco exit 1 (numeros plano a plano en paso_f1a_banco_sincal.log).
- Agregacion --metricas F1a: exit 0 (run-quality/purpose-summary.csv en la corrida).
- Biblioteca VERSIONADA: calibracion-referencias_v20260724.csv (F1e-6; analisis IQR/MAD y re-medir 320 = pasada siguiente con RobustMetricNormalizer).
- DSO EvaluateAllStrategies: corridas por estrategia -> C=20260724_120858 | A=20260724_115544 | B=20260724_120231. Error/regret: comparar sus run-quality-summary.csv y .dso-evaluation.json (decision de pesos = humana, D7).
- DECISION: hay regresion medida (ESPERADA: F1a cambia la salida a proposito). El banco NO se toca; la adopcion (--banco-crear) o el revert de switches (ARQUITECTURA 7.2b) queda como DECISION HUMANA con los numeros de paso_f1a_banco.log.
- Estado final: COMPLETADO
- Log completo: logs\pendientes_20260724_110500\ (paso_*.log).
- Knobs vs perfiles: la corrida B (sin calibracion) da la atribucion sin bisectar knob a knob. A4 no corrio (sin modelo).


**Nota 87ª-quindecies-bis (2026-07-27)**: EngineeringDL CAÍDO → fuente pública activa: **GrabCAD**
(`grabcad.com/library/software/autodesk-inventor`). Sin cambios de código (el corpus es el
parámetro `--fuente GrabCAD`); PENDIENTES §F14 y anexo III del PLAN_PIPELINE actualizados.

**Actualización 87ª-sexdecies (2026-07-27) — PDME: Documentation Mining (aprender SIN el CAD)**:
tercera pata del corpus — documentación técnica (TFG/memorias/planos PDF). Nuevo
`Core/DocMining/ProfessionalDocumentationMiner.cs`: **Professional Score** (pesos del plan: empresa
+40 · planos +20 · memoria +15 · BOM +10 · normativa +20 · docente −30; sin planos → Descartar),
**MemorySemanticEngine** (texto → normativa/procesos/materiales/empresa), snapshot documental y
**miner → políticas Manufacturing con Source** (fusionables con `--fusionar-politicas`). Verbo
**`--evaluar-documentacion <carpeta> [--fuente]`** (score + CSV + politicas.json del corpus; raíz
intacta). En vivo: el ejemplo del plan puntúa 105/Aceptar → 3 políticas RIUNET. GATED: crawler
universitario (F14), lectura vectorial de planos PDF (F5→§F9), reconstrucción plena de vistas (F7).
✅ build 0/0, suite 63 verde. Detalle: HISTORIAL §87ª-sexdecies y PLAN_PDME_DOCUMENTATION_MINING.md.

**Actualización 87ª-septdecies (2026-07-27) — F16+F17 EJECUTADOS**: crawler universitario
(`--descubrir-documentacion` RIUNET/UPCommons con pre-score → CSV; `--descargar-documentacion` con
firma %PDF) + lectura REAL de PDF (PdfPig MIT en Infrastructure → `PdfVectorReader`;
`PdfDrawingAnalyzer` puro: cajetín/vistas/escalas/secciones/normas). `--evaluar-documentacion` lee
los PDF de verdad. EN VIVO: 8 TFG reales descubiertos (7 Candidato). RESIDUAL: embargos/login por
ítem (PENDIENTES §F16 cosecha real). ✅ build 0/0, suite 63 verde. Detalle: HISTORIAL §87ª-septdecies.

**Actualización 87ª-vicies (2026-07-27) — PCTKE: el sistema aprende de la FORMACIÓN de
delineantes**: cuarta fuente de conocimiento (Inventor + repos CAD + proyectos PDF + FORMACIÓN).
`TrainingKnowledgeEngine` extrae REGLAS (no texto) de manuales/normas/apuntes por patrones
prescriptivos, consolida entre fuentes (confianza por nº de fuentes), marca CONTRADICCIONES (nunca
borra) y produce políticas Origin=formacion/Context=Global fusionables — el «por qué» explícito
junto al «qué» observado. Verbo `--aprender-formacion <carpeta>`. Re-cosecha limpia tras cerrar el
Excel: Depositos +4 ficheros reales (hangar 103 MB, amoniaco Sagunto). ✅ build 0/0, suite 63
verde. Detalle: HISTORIAL §87ª-vicies y PLAN_PCTKE_TRAINING_KNOWLEDGE.md.

**Actualización 87ª-unvicies (2026-07-27) — LIMPIEZA DOCUMENTAL**: 15 planes ABSORBIDOS eliminados
de documentacion/ (criterio: todas las fases hechas o su residuo ya en PENDIENTES; los anexos de
ejecución perviven en HISTORIAL). PENDIENTES curado antes del borrado: F9 PdfVectorExtractor
CERRADO (hecho), F14 reescrito (DSpace hecho; queda GrabCAD manual), traspasados F19 (lector
SolidWorks) y F20 (Validation Framework documental). documentacion/ queda: los 4 protegidos +
INVENTOR_BUGS + METRICAS_INVENTARIO + MAPA_RESULTADOS_NOCHE + COSECHA_DOCUMENTAL + subcarpetas.
Detalle: HISTORIAL §87ª-unvicies.

**Actualización 87ª-duovicies (2026-07-27)**: carpeta `delineanteVirtual/` puesta al día — nuevo
`00_ESTADO_ACTUAL.md` autoritativo (4 fuentes, motores, verbos, gated), README v2.0 y banner de
vigencia en los 22 docs. Detalle: HISTORIAL §87ª-duovicies.

**Actualización 87ª-tervicies (2026-07-27)**: quinta pata de adquisición — **NASA NTRS** integrada
(`--repositorio nasa`, pre-score bilingüe) + **FUENTES_PROYECTOS.md** (registro de las 5 fuentes
fiables: Autodesk/SolidWorks/Siemens = login manual §F21; NTRS/RIUNET/UPCommons = API hecha;
NIST/DTIC/UPM = §F22). Detalle: HISTORIAL §87ª-tervicies.

**Actualización 87ª-quatervicies (2026-07-27) — Autodesk samples**: la carpeta local Samples de
Inventor 2027 no trae modelos; el ZIP de Punchtool extraído por el usuario NO vale (16 punzones
.ipt, 0 planos — Quality Filter lo descartó). Identificados los ZIP CORRECTOS (público, sin login):
⭐ «Inventor 2022 Sample Files.zip» (~480 MB) + Car_Seat/Fishing_Rod/Inkjet_Printer/BrewMain (todos
«assembly and drawing»). PENDIENTE del usuario: descargar/extraer → la cadena AutodeskEdu está
lista (indexar→decisiones→minar --fuente AutodeskEdu→fusionar vs las 63 políticas). Detalle:
HISTORIAL §87ª-quatervicies y FUENTES_PROYECTOS.md.

**Actualización 87ª-quinvicies (2026-07-27)**: (1) **Nocturna usa lo YA CALIBRADO por defecto** —
comando recomendado SIN -Recalibrar: `powershell -NoProfile -ExecutionPolicy Bypass -File
tools\corrida_nocturna.ps1 -SinDataset -ConDelineante` (la calibración vigente incluye Soporte/Eje
del 26-07; -Recalibrar queda excepcional con aviso de coste y default 32 evals). (2) **Fuente #1
CERRADA**: 42/42 planos oficiales Autodesk → 18 políticas AutodeskEdu → fusión: 7 consenso Alto,
**0 contradicciones** con las 63 del delineante. Detalle: HISTORIAL §87ª-quinvicies.

**Actualización 87ª-sexvicies (2026-07-27)**: PLAN_AFINACION_DATOS_REALES integrado (operativo, sin
código): F1 inventario ✅ (Verificar-Samples.ps1 + INVENTARIO.md; los 42 .idw SÍ tienen cotas —
probado por COM, el grep del plan da falso negativo); F3 evidencia parcial (42/42 sin crash);
F2/F4-F7 = acotar 5 samples + calibrar por familia (12 evals) + validar vs Camarasa + knobs 1/noche
+ GrabCAD. Detalle: HISTORIAL §87ª-sexvicies.

**Actualización 87ª-septvicies (2026-07-27)**: `Corridas-Pendientes.ps1` ejecuta el ANEXO del Plan
Afinación (F3 stress-test samples + F4 calibración vs acotados si existen) antes de su flujo F1a
habitual, con **tope global -MaxHoras 12** (los pasos que no quepan se OMITEN y anotan) y
**watchdog de diálogos** de Inventor (cierra modales #32770 cada 45 s; -SinWatchdog). Apaga al
terminar. Sintaxis validada. Detalle: HISTORIAL §87ª-septvicies.

## RESULTADOS AUTOMATICOS de Corridas-Pendientes.ps1 (2026-07-28 06:50)

> **MAPA COMPLETO de outputs para el analisis: MAPA_RESULTADOS_NOCHE.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)***

- [Anexo F3] stress-test brewing-main: exit 0 OK
- [Anexo F3] stress-test _Fishing_Reel_Assembly: exit 0 OK
- [Anexo F3] stress-test Inkjet_Printer_Prototype: exit -1073741571 (revisar log)
- [Anexo F4] SALTADA: no hay acotados\*.idw (F2 del plan pendiente del usuario).
- Build 0/0 y suite verde con F1a (86-ter) + metricas (86-quater) + firma de decision (87a) activos.
- A2 HECHO: biblioteca 227 regenerada con firma de decision + semantica (decision_*).
- PLAN v2 dataset/KB: no solicitado (-ConDecisiones para producirlo, ~15 min).
- Calibracion por familia con 12224-20-200_Tolva_pulmón_de_envasado: exit 0 (mantener-o-mejorar; adopciones en paso_calibrar_12224-20-200_Tolva_pulmón_de_envasado.log).
- Calibracion por familia con 12659-20-300_Deposito_pulmon_cocederas: exit 0 (mantener-o-mejorar; adopciones en paso_calibrar_12659-20-300_Deposito_pulmon_cocederas.log).
- [calibrar_11543-10-400_Soportacion_polipasto] OMITIDO por tope de 12 h.
- Calibracion por familia con 11543-10-400_Soportacion_polipasto: exit 1 (mantener-o-mejorar; adopciones en paso_calibrar_11543-10-400_Soportacion_polipasto.log).
- [f1a_generate] OMITIDO por tope de 12 h.
- CORRIDA A (F1a con calibracion) FALLO (exit 1): sin decision de banco.
- Estado final: ABORTADO en corrida A
- Log completo: logs\pendientes_20260727_143456\ (paso_*.log).
- Knobs vs perfiles: la corrida B (sin calibracion) da la atribucion sin bisectar knob a knob. A4 no corrio (sin modelo).


**Actualización 88ª (2026-07-28)**: nocturna analizada — stress OK 2/3 (**Inkjet: stack overflow en
ReadAssemblyTree → F23**), A2 re-regenerada, Placa ADOPTADA (87,1), tope 12h funcionó (F1a omitida).
**Siguiente noche**: `Corridas-Pendientes.ps1 -SaltarCalibracion` → directo a validación F1a+banco.
Detalle: HISTORIAL §88ª.

**Actualización 88ª-bis (2026-07-28)**: plan de cambios en curso — **F23 diagnosticado** (probable
CICLO de referencias en Inkjet, no profundidad; fix diseñado: depth-limit 64 + guarda de ciclo) y
**bloqueado solo por regla 50ª** (Inventor abierto): aplicar+validar ~3 min al cerrarse. Nocturna
recomendada: `Corridas-Pendientes.ps1 -SaltarCalibracion -SaltarEstrategias` (~2 h) → banco de las
adopciones. Después: re-medir umbral 440 (biblioteca A2 nueva). Detalle: HISTORIAL §88ª-bis.

**Actualización 88ª-ter (2026-07-28)**: PLAN_MEJORA_LECTOR.md creado — los 3 cambios de código
acordados (C1 F23 robustez · C2 V6/E7 vistas reales, ataque al Document 63 % · C3 F.3a datum real),
especificados con anclas de código y gates. APLICACIÓN BLOQUEADA solo por Inventor abierto (50ª):
C1 se aplica y valida en ~15 min al cerrarse. Detalle: HISTORIAL §88ª-ter.

**Actualización 88ª-quater (2026-07-28)**: **C1/F23 APLICADO** (guarda de ciclo + depth 64 en
`ReadOccurrenceRecursive`, aditivo) **sin compilar** (Inventor abierto; orden del usuario) — el
primer build lo valida (CI.ps1 o Fase 1 de la nocturna). C2/C3 esperan su tanda propia: aplicarlos
antes del banco de esta noche contaminaría la validación (un cambio por corrida). Detalle:
HISTORIAL §88ª-quater.

**Actualización 88ª-quinquies (2026-07-28)**: PLAN_VALIDACION_CRITERIO.md creado (5 prioridades +
filtros A-E del análisis del usuario) y **filtro E EJECUTADO**: políticas coherentes (12 decisiones
respaldadas/familia, 0 contradicciones) → luz verde para el paso 4 (--con-delineante) en cuanto el
banco de la nocturna #2 salga verde. Detalle: HISTORIAL §88ª-quinquies.

## RESULTADOS AUTOMATICOS de Corridas-Pendientes.ps1 (2026-07-28 10:26)

> **MAPA COMPLETO de outputs para el analisis: MAPA_RESULTADOS_NOCHE.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)***

- [Anexo F3] stress-test brewing-main: exit 0 OK
- [Anexo F3] stress-test _Fishing_Reel_Assembly: exit 0 OK
- [Anexo F3] stress-test Inkjet_Printer_Prototype: exit -1073741571 (revisar log)
- [Anexo F4] SALTADA: no hay acotados\*.idw (F2 del plan pendiente del usuario).
- Build 0/0 y suite verde con F1a (86-ter) + metricas (86-quater) + firma de decision (87a) activos.
- A2 HECHO: biblioteca 227 regenerada con firma de decision + semantica (decision_*).
- PLAN v2 dataset/KB: no solicitado (-ConDecisiones para producirlo, ~15 min).
- Calibracion multi-proyecto: SALTADA (-SaltarCalibracion).
- CORRIDA A (F1a con calibracion) FALLO (exit -1073741571): sin decision de banco.
- Estado final: ABORTADO en corrida A
- Log completo: logs\pendientes_20260728_091121\ (paso_*.log).
- Knobs vs perfiles: la corrida B (sin calibracion) da la atribucion sin bisectar knob a knob. A4 no corrio (sin modelo).


**Actualización 88ª-septies (2026-07-28)**: `Corridas-Pendientes.ps1` ya NO apaga el equipo por
defecto — apagar requiere `-Apagar` explícito. Detalle: HISTORIAL §88ª-septies.

**Actualización 88ª-octies (2026-07-28) — RUMBO: FASE I FABRICACIÓN**: el aprendizaje se centra en
planos de fabricación de PIEZA; montaje/estructuras → Fase II/III (⏸ en PENDIENTES A3/E4).
PLAN_FASE_FABRICACION.md mapea el plan (todo el motor ya existía; deltas F25 filtro
solo-fabricacion y F26 fichas FAB-NNNNNN). Dataset\Fabricacion\{9 procesos} creado. La validación
en curso (A0b→A2c --con-delineante) ES el corazón de esta fase. Detalle: HISTORIAL §88ª-octies.

**Actualización 88ª-duodecies (2026-07-28)**: FASE I con corpus REAL — partición fallback ejecutada
(131 .ipt / 68 .iam / 28 s.m.), **politicas-fabricacion.json (64) y politicas-montaje-conjunto.json
(91) minados** (raíz intacta), fusión demuestra 61 criterios exclusivos (la mezcla diluía), y F26
cerrado (97 fichas FAB-NNNNNN). F25 nativo pendiente de build. Detalle: HISTORIAL §88ª-duodecies.

## RESULTADOS AUTOMATICOS de Corridas-Pendientes.ps1 (2026-07-28 11:06)

> **MAPA COMPLETO de outputs para el analisis: MAPA_RESULTADOS_NOCHE.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)***

- [Anexo] Samples no encontrado en C:\no-samples - F3/F4 saltadas.
- Build 0/0 y suite verde con F1a (86-ter) + metricas (86-quater) + firma de decision (87a) activos.
- A2 HECHO: biblioteca 227 regenerada con firma de decision + semantica (decision_*).
- PLAN v2 dataset/KB: no solicitado (-ConDecisiones para producirlo, ~15 min).
- Calibracion multi-proyecto: SALTADA (-SaltarCalibracion).
- Corrida A (F1a + calibracion): C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260728_105200 (poda de redundantes + BOM ordenada + DSO; BASELINE REVERTIDO en 87a-quater tras regresion E01/E03).
- Corrida B (F1a sin calibracion): C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260728_105844 (aisla knobs de perfiles).
- Jueces corrida A: --validacion exit 0 | --banco exit 0.
- Juez corrida B (sin calibracion): --banco exit 0 (numeros plano a plano en paso_f1a_banco_sincal.log).
- Behaviour QA vs delineante: === Behaviour 80% · Document 63% · Drafting 91% · Layout 87% ===
- Agregacion --metricas F1a: exit 0 (run-quality/purpose-summary.csv en la corrida).
- Biblioteca VERSIONADA: calibracion-referencias_v20260728.csv (F1e-6; analisis IQR/MAD y re-medir 320 = pasada siguiente con RobustMetricNormalizer).
- Estrategias A/B/C: SALTADAS (-SaltarEstrategias).
- DECISION: ambos jueces en verde -> banco REGENERADO desde la corrida F1a (exit 0). La salida F1a queda como referencia.
- Estado final: COMPLETADO
- Log completo: logs\pendientes_20260728_103406\ (paso_*.log).
- Knobs vs perfiles: la corrida B (sin calibracion) da la atribucion sin bisectar knob a knob. A4 no corrio (sin modelo).


**Actualización 89ª/89ª-bis (2026-07-28) — DÍA DE VALIDACIÓN COMPLETO**: (1) Nocturna en verde
TOTAL: validación+banco exit 0 → **BANCO REGENERADO desde F1a (nueva referencia)**; adopciones
Soporte-10/Eje/Placa-87 VALIDADAS; umbral 440 con margen (peores ~110). (2) **A2c medida**:
--con-delineante → **DELTA 0** (neutro: el punto iso coincide con el perfil; inocuo pero inerte).
El camino para mover el Behaviour: F25 nativo (consumo del corpus puro politicas-fabricacion, 64)
+ más puntos de aplicación + C2/E7 (Document 63%). A0b/A2b/A2c cerrados. Detalle: HISTORIAL §89ª/bis.

**Actualización 89ª-quinquies (2026-07-28)**: **F25 NATIVO v1 OPERATIVO** — `--minar-decisiones
--modelos proyectos3d` particiona en un solo paso: mezclado 63 + **fabricación 42 (131 planos)** +
conjunto/montaje 49 (68). Build 0/0, suite verde. Residual: señal COM (28 sin modelo), split
globos, y el CONSUMO por tipo de plano (siguiente corrida de medición). HISTORIAL §89ª-quinquies.

**Actualización 89ª-septies (2026-07-28)**: corrida F25-c COMPLETA (primera generación con corpus
puro: «Corpus FABRICACIÓN cargado: 42») · incidente de medición resuelto — **`Documents.Open` COM
exige ruta ABSOLUTA** (relativa → E_INVALIDARG en TODO plano + bucle de relanzamientos del runner);
regla en INVENTOR_BUGS y mejora candidata `Path.GetFullPath` en verbos batch. Medición relanzada
(absoluta, centinela FIN); Behaviour F25-c pendiente de su cierre. Detalle: HISTORIAL §89ª-septies.

**Actualización 89ª-octies (2026-07-28) — CIERRE DEL DÍA**: medición F25-c limpia (28/28) →
**Behaviour 80% también con corpus puro (delta 0 ×2)**. Conclusión con evidencia doble: el cuello
es la SUPERFICIE DE APLICACIÓN (solo iso hoy), no el conocimiento — siguientes palancas: aplicar
nº-vistas (E2 parcial) y C2/E7 (vistas reales; el 63% de Document también es límite de MEDICIÓN).
Balance del día: banco REGENERADO verde · adopciones validadas · F25 completo (partición triple +
consumo puro) · 2 mediciones · 3 incidentes resueltos y documentados. Detalle: HISTORIAL §89ª-octies.

**Actualización 89ª-decies (2026-07-28)**: **nº-VISTAS APLICADO** (2º punto de consumo, E2-parcial):
MaxViewCount en el perfil + tope en FilterAllowed (ISO cae primero) + EffectiveViews aplicando
numero-vistas. Gate OFF=idéntico (test). Build 0/0, suite verde. PENDIENTES §G nuevo: INACTIVOS con
motivo. Pendiente: 3ª medición --con-delineante (ahora con superficie real). HISTORIAL §89ª-decies.

**Nota 89ª-decies-bis (2026-07-28)**: **3ª MEDICIÓN EN CURSO** (lanzada por el usuario): corrida
--con-delineante con DOS decisiones aplicándose (iso + nº-vistas del corpus puro). Vigilante armado
(Resumen_Corrida → cadena de medición automática con rutas ABSOLUTAS + centinela). ARQUITECTURA
actualizada con el estado I2/F25/F27.

**Actualización 89ª-undecies (2026-07-28) — CIERRE**: 3ª medición = Behaviour 80% (delta 0 ×3).
Diagnóstico fino: la política de nº-vistas no DISCREPA del perfil en el 14142 (ausente para esa
familia en el corpus puro o coincidente) → conocimiento y generador YA coinciden en lo capturado;
el hueco (20%) está en lo que aún no es política (secciones/detalles/escala; agrupaciones 65%) y en
la medición E7. SIGUIENTE PALANCA ÚNICA con triple evidencia: **C2/E7 vistas reales** (su tanda
dedicada); alternativa barata: medir sobre familia discrepante (Estructuras). HISTORIAL §89ª-undecies.

*(Histórico: aquí apuntaba al handoff `SIGUIENTE_SESION_C2E7.md`, borrado en la 92ª por estar
CERRADO ENTERO en la 90ª. Su ejecución está contada en HISTORIAL §90ª y siguientes; el handoff
vigente es siempre [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md).)*

**Actualización 90ª (2026-07-28) — C2/E7 IMPLEMENTADO (corrida EN MARCHA) + PLS/Profesor + Core/Learning**:
(1) **C2/E7 «vistas reales» CÓDIGO COMPLETO**: `ViewKind.Section` nuevo; `SnapshotReader.ClassifyView`
tipifica por COM real (sección por `kSectionDrawingViewType` — verificado por reflexión — e iso por
la CÁMARA, no por nombre); `DocumentFingerprint.SectionCount` real + `document_seccion_count` (peso
0 explícito); ADP Section↔Section. La GENERACIÓN no cambia (verificado consumidor a consumidor);
cambia SOLO la medición. Build 0/0 + suite verde en COPIA AISLADA (Inventor abierto, regla 50ª).
**La corrida de validación E7 la lanzó el usuario** (`Corridas-Pendientes.ps1 -SaltarCalibracion
-SaltarEstrategias`, logs `pendientes_20260728_125856`); al terminar: re-minar políticas + 4ª
medición `--con-delineante`. (2) **Dos planes estratégicos del usuario REGISTRADOS** (PENDIENTES
§🧠): PLAN_PROFESSIONAL_LEARNING_SYSTEM.md (base de decisiones + CBR, 5 niveles, 60/20/20) y
PLAN_PROFESOR_DELINEANTE.md (fase 2: el proceso de aprendizaje — reconstruir el razonamiento, no
copiar planos). (3) **Primeras piezas EJECUTADAS (puras)**: capa nueva **`Core/Learning/`** —
`DrawingCase` (caso CBR: `PieceClass`+`AcotationPlan` con señales negativas),
`AcotationPlanReconstructor` (P2), `CaseLibrary` (`FindSimilar` con frontera .ipt/.iam + `Vote` P6)
y `PlanPatternMiner` (P4: patrones por familia con %/soporte≥8/confianza≥75% + `Exceptions()`);
**verbo CLI `--casos <carpeta>`** (sin Inventor: casos.json + patrones-plan.json desde los
*.decisions.json; `--solo-fabricacion`). Suite verde con bloque NUEVO `CaseLibraryTests`
(62→63 bloques impresos). SIN commits. Detalle: HISTORIAL §90ª/§90ª-bis/§90ª-ter.

**Actualización 90ª-bis (2026-07-28, cierre de sesión) — CICLO DE 4 PLANES + primeras piezas ejecutadas**:
continuación de la 90ª (mismo día; la corrida E7 del usuario EN MARCHA todo el rato — todo se
validó en copia aislada, main intacto). (1) **Ciclo completo de planes estratégicos del usuario
en PENDIENTES §🧠**, cada uno mapeado contra lo existente: PLS (base de decisiones+CBR) →
PROFESOR (proceso de aprendizaje) → **ALIGNMENT ENGINE** (pares .ipt↔.idw como activo central;
F24+F10 absorbidos; DOCTRINA nueva: extractor sobre pares > cosecha masiva; paso A0 = miniproyecto
COM sobre `Intent.Geometry` en cotas MANUALES) → **SCORES JERÁRQUICOS** (4 scores separados,
normativa FILTRA — el armazón ya existía: QualityMetricsModel 86ª-quater). (2) **Ejecutado lo
puro de cada uno**: `Core/Learning/` (caso CBR + reconstructor + biblioteca + miner P4) con
**resultado REAL: 227 casos y 18 patrones de oficio** (Estructuras cara-izquierda 75%, cadena
84%; excepciones nominadas — ojo: iso/sección al «100% no» es señal PRE-E7) · verbo **`--casos`**
· **E9 vistas mínimas** (petición del usuario: arrancar con principal+iso y crecer por necesidad
— motor `MinimalViewPlanner` HECHO, cableado gated en PLAN_VISTAS_MINIMAS.md) · **E10 registrado**
(cotas/radios alejados al reorganizar: experimento de calibración con palancas existentes) ·
**J1 HECHO** (`HierarchicalScoreEngine` + Estadísticas `score_normativo/fabricacion/layout` +
`veredicto_jerarquico`, con el Rescore oficial por eje — banco intacto). ✅ Estado final: build
0/0 (0 advertencias), suite verde con 3 bloques nuevos (CaseLibrary, MinimalViewPlanner,
HierarchicalScores). SIN commits. **Al terminar la corrida E7**: resultados automáticos en
PENDIENTES + FIN.marker → re-extraer los 227 con el binario nuevo (`--decisiones`) → re-minar →
regenerar `--casos` → 4ª medición `--con-delineante` → después E9/E10/J2 según sus gates.
Detalle: HISTORIAL §90ª-quater…octies.

## RESULTADOS AUTOMATICOS de Corridas-Pendientes.ps1 (2026-07-28 14:11)

> **MAPA COMPLETO de outputs para el analisis: MAPA_RESULTADOS_NOCHE.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)***

- [Anexo F3] stress-test brewing-main: exit 0 OK
- [Anexo F3] stress-test _Fishing_Reel_Assembly: exit 1 (revisar log)
- [Anexo F3] stress-test Inkjet_Printer_Prototype: exit -1073741571 (revisar log)
- [Anexo F4] SALTADA: no hay acotados\*.idw (F2 del plan pendiente del usuario).
- Build 0/0 y suite verde con F1a (86-ter) + metricas (86-quater) + firma de decision (87a) activos.
- A2 HECHO: biblioteca 227 regenerada con firma de decision + semantica (decision_*).
- PLAN v2 dataset/KB: no solicitado (-ConDecisiones para producirlo, ~15 min).
- Calibracion multi-proyecto: SALTADA (-SaltarCalibracion).
- CORRIDA A (F1a con calibracion) FALLO (exit -1073741571): sin decision de banco.
- Estado final: ABORTADO en corrida A
- Log completo: logs\pendientes_20260728_125856\ (paso_*.log).
- Knobs vs perfiles: la corrida B (sin calibracion) da la atribucion sin bisectar knob a knob. A4 no corrio (sin modelo).


## RESULTADOS AUTOMATICOS de Corridas-Pendientes.ps1 (2026-07-28 14:46)

> **MAPA COMPLETO de outputs para el analisis: MAPA_RESULTADOS_NOCHE.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)***

- [Anexo] Samples no encontrado en C:\no-samples - F3/F4 saltadas.
- Build 0/0 y suite verde con F1a (86-ter) + metricas (86-quater) + firma de decision (87a) activos.
- A2 HECHO: biblioteca 227 regenerada con firma de decision + semantica (decision_*).
- PLAN v2 dataset/KB: no solicitado (-ConDecisiones para producirlo, ~15 min).
- Calibracion multi-proyecto: SALTADA (-SaltarCalibracion).
- Corrida A (F1a + calibracion): C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260728_143247 (poda de redundantes + BOM ordenada + DSO; BASELINE REVERTIDO en 87a-quater tras regresion E01/E03).
- Corrida B (F1a sin calibracion): C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260728_143855 (aisla knobs de perfiles).
- Jueces corrida A: --validacion exit 0 | --banco exit 0.
- Juez corrida B (sin calibracion): --banco exit 0 (numeros plano a plano en paso_f1a_banco_sincal.log).
- Behaviour QA vs delineante: === Behaviour 80% · Document 63% · Drafting 91% · Layout 87% ===
- Agregacion --metricas F1a: exit 0 (run-quality/purpose-summary.csv en la corrida).
- Biblioteca VERSIONADA: calibracion-referencias_v20260728.csv (F1e-6; analisis IQR/MAD y re-medir 320 = pasada siguiente con RobustMetricNormalizer).
- Estrategias A/B/C: SALTADAS (-SaltarEstrategias).
- DECISION: ambos jueces en verde -> banco REGENERADO desde la corrida F1a (exit 0). La salida F1a queda como referencia.
- Estado final: COMPLETADO
- Log completo: logs\pendientes_20260728_141526\ (paso_*.log).
- Knobs vs perfiles: la corrida B (sin calibracion) da la atribucion sin bisectar knob a knob. A4 no corrio (sin modelo).


**Actualización 90ª-ter (2026-07-28, cierre del ciclo E7) — EL DELTA SE MOVIÓ: Behaviour 83% · Document 70%**:
ciclo completo ejecutado (corrida E7 verde → banco/biblioteca E7 → 227 decision sets re-extraídos
→ re-minado → 4ª medición). **La ceguera del lector viejo, demostrada y corregida**: el delineante
SÍ secciona los Depósitos (100%) y SÍ pone iso en Tolvas (89%) — antes «100% no» en todo. La 4ª
medición (primera con señal E7 en ambos lados): **Behaviour 83% · Document 70% · Drafting 91% ·
Layout 87%** (tres mediciones anteriores: 80·63·91·87), banco 24/24 intacto. ATRIBUCIÓN limpia:
el salto es de la MEDICIÓN (la imprecisión valía +7 Document); el consumo --con-delineante sigue
delta 0 ×4 en el 14142 (inocuo, pero sus políticas discrepantes viven en Depósitos/Tolvas).
El nuevo suelo de medición es 83/70/91/87. DECISIÓN B abierta: adoptar EnableConsumption.
Palancas siguientes: proyecto discrepante + punto de aplicación de secciones. Detalle: HISTORIAL
§90ª-undecies…terdecies.

**Actualización 90ª-quater (2026-07-28, tarde) — CONSUMO ADOPTADO + SECCIONES + NOCTURNA DE DISCREPANTES**:
los tres cambios de la orden del usuario, con build 0/0 + suite verde EN MAIN (Inventor cerrado):
(1) **⭐I2 cerrado**: `EnableConsumption=true` POR DEFECTO (inocuo ×4; REVERT `--sin-delineante`);
familia SIEMPRE desde la ruta. (2) **Tercer punto de aplicación**: política `uso-seccion` (señal
E7, minada: Depósitos sección=sí 100%) → `EffectiveSections` habilita el planner de secciones
SOLO en dirección positiva, conservando el requisito de oclusión. (3) **Fase 5 nueva en
Corridas-Pendientes.ps1**: proyectos DISCREPANTES (Depósito/Tolva/Soportación) generados CON y
SIN consumo + Behaviour de ambos = el delta real del consumo, listo para la nocturna. Detalle:
HISTORIAL §90ª-quaterdecies.

**➡️ PRÓXIMA SESIÓN (vigente desde el cierre de la 90ª)**: empezar por
[SIGUIENTE_SESION.md](SIGUIENTE_SESION.md) — PASO 1: analizar la NOCTURNA (deltas con-vs-sin
consumo de los 3 proyectos DISCREPANTES, calibración E7, banco, estrategias); PASO 2: **TANDA
F23** (fix iterativo de `AssemblyReader` con stress inmediato — encargada explícitamente por el
usuario). El handoff de C2E7 queda histórico (ciclo cerrado: banco/biblioteca E7, Behaviour
83%/Document 70%, consumo ADOPTADO con 3 puntos de aplicación).

## RESULTADOS AUTOMATICOS de Corridas-Pendientes.ps1 (2026-07-29 03:39)

> **MAPA COMPLETO de outputs para el analisis: MAPA_RESULTADOS_NOCHE.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)***

- [Anexo] Samples no encontrado en C:\no-samples - F3/F4 saltadas.
- Build 0/0 y suite verde con F1a (86-ter) + metricas (86-quater) + firma de decision (87a) activos.
- A2 (--referencias-crear) FALLO (exit ): se sigue con la biblioteca previa (backup ya hecho).
- PLAN v2 dataset (--decisiones 227): exit  (*.decisions.json junto a cada .idw).
- PLAN v2 KnowledgeBase (--minar-decisiones): exit  (patrones en paso_v2_minar.log).
- Calibracion por familia con 12224-20-200_Tolva_pulmón_de_envasado: exit  (mantener-o-mejorar; adopciones en paso_calibrar_12224-20-200_Tolva_pulmón_de_envasado.log).
- [calibrar_12659-20-300_Deposito_pulmon_cocederas] MATADO por tope de 12 h.
- Calibracion por familia con 12659-20-300_Deposito_pulmon_cocederas: exit 997 (mantener-o-mejorar; adopciones en paso_calibrar_12659-20-300_Deposito_pulmon_cocederas.log).
- [calibrar_11543-10-400_Soportacion_polipasto] OMITIDO por tope de 12 h.
- Calibracion por familia con 11543-10-400_Soportacion_polipasto: exit 1 (mantener-o-mejorar; adopciones en paso_calibrar_11543-10-400_Soportacion_polipasto.log).
- [f1a_generate] OMITIDO por tope de 12 h.
- CORRIDA A (F1a con calibracion) FALLO (exit 1): sin decision de banco.
- Estado final: ABORTADO en corrida A
- Log completo: logs\pendientes_20260728_153907\ (paso_*.log).
- Knobs vs perfiles: la corrida B (sin calibracion) da la atribucion sin bisectar knob a knob. A4 no corrio (sin modelo).


**Actualización 91ª (2026-07-29, cierre de chat) — NOCTURNA ANALIZADA + F23 CÓDIGO + PKE EJECUTADO + 3 FRENTES**:
(1) **Nocturna del 28**: el tope de 12 h dejó a medias — hecho: A2 (227 E7), dataset v2 completo,
calibración de Tolva entera (7 h, SIN adopciones nuevas: los óptimos del 27 aguantan); pendiente:
corridas A/B + DISCREPANTES (relanzados de día, logs `pendientes_20260729_082759`). Bug del
reporte cazado y arreglado (ExitCode vacío en PS 5.1 sin cachear Handle). (2) **F23 CÓDIGO
HECHO**: `AssemblyReader` recursivo → ITERATIVO con pila explícita (orden idéntico por
construcción, tope de profundidad 128 = aviso, jamás crash); build 0/0 + suite verde en copia
aislada; **stress pendiente** (triple canario). (3) **PKE (plan nuevo del usuario, fase 5 del
ciclo §🧠) REGISTRADO Y EJECUTADO**: `Core/Pke/` (preguntas versionadas, bundles, `LlmFact` con
salvaguarda como contrato, `FactMiner` con umbral de decenas y doble ámbito familia/familia×tipo)
+ verbos `--pke-bundles/--pke-digest/--pke-minar` + **K3 en marcha con protocolo token-óptimo**
(227 digests = 78 KB; lotes 1-2 analizados: ~60 planos únicos → 218 hechos válidos, checkpoint
en `227_idw\pke\`). Primeros hallazgos tácitos: suelos SIN cotas (plantilla), plantilla común de
barandillas, perfiles DIN 80% encadenados, secciones sistemáticas en pletinas. **➡️ TODO el
estado de arranque del próximo chat vive en [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md)** (3
frentes: discrepantes · stress F23 · K3 desde la línea 97). ⚠️ Sin commitear desde `5e8efa6`.
Detalle: HISTORIAL §91ª/§91ª-bis/§91ª-ter.

**Actualización 93ª-quater (2026-07-29, tarde) — FABRICADA ≠ COMERCIAL corregido + 5 palancas PERF contra el estancamiento**:
(1) **Corrección de CONCEPTO (orden del usuario)**: `DrawingPurposeAnalyzer.Resolve` ya NO decide
por extensión — recibe el `ComponentType` del clasificador y un `.ipt` solo es Comercial si es
pieza COMPRADA (`Commercial`/`StandardPart`); la fabricada va a Part→Manufacturing. La regla de
la 73ª (extensión) queda superada; la equivalencia Commercial≡Manufacturing de la 74ª queda
INTACTA → **neutro en salida** (además las compradas ni generan plano). El log deja de decir
«perfil Commercial» en piezas mecanizadas. (2) **Diagnóstico del estancamiento** (`cartridge
seat.ipt`, 19 min vs 77 s su hermana): 979 cotas × 5 vueltas de escalada × COM. Cinco palancas:
**PERF-2** presupuesto de cotas por hoja (`DimensionBudgetPlanner` cableado ANTES del dedup,
críticas intocables, descartadas declaradas; knob `pipeline.dimension_budget_limit`, **OFF** —
A/B pendiente) · **PERF-3** leer COM una vez (caché `TryTextBox` + snapshot sin cotas en
densidad/presión; **ON**, no cambia decisiones, validar IDÉNTICAS) · **PERF-4** salto de
peldaños de la escalada por densidad predicha (`SheetEscalationPlanner`, Core testeado; knob
`layout.enable_density_sheet_jump`, **OFF** — A/B) · **PERF-5** guardia de tiempo por plano
(**ON a 300 s**: degrada el pulido —multi-arranque/redistribución/reintento QA—, jamás la
corrección; knob `layout.plane_time_budget_s`) · PERF-1 DESCARTADO (premisa falsa). Los 3 knobs
en `CalibrationParameterBinder`. Build 0/0 + suite verde en copia aislada. ⚠️ Sin commitear.
Detalle: HISTORIAL §93ª-quater.

**Actualización 93ª-sexies (2026-07-30, mañana) — P3b y ALIGN-A0 RESUELTOS · la receta pasa a ser COMPOSICIÓN y luego ESTRATO · Geom-hoja y D9 ADOPTADOS**:
(1) **P3b cerrado**: `ModelCard` + `--fichas-modelo` → 1732 fichas (1654 con caja, 243 chapas,
237 con geometría interior). **Hallazgo negativo importante: 0 de 180 `.iam` usan el subtipo
WELDMENT de Inventor** — la señal que el resolutor de familia llevaba meses esperando NO EXISTE
en este corpus. (2) **ALIGN-A0 cerrado con veredicto NEGATIVO**: la cota declara su intent y su
curva de vista al 100 %, pero `DrawingCurve.ModelGeometry` da **0 de 338** incluso abriendo el
modelo — **A1-A4 hay que replantearlos**. (3) **Geom-hoja ADOPTADO** tras añadir el rescate de
GEOMETRÍA y la severidad según lo que el generador podía hacer (P008 90→100, banco verde).
(4) **D9 ADOPTADO**: su Score 38 era de la elección de HOJA, no del acotado; criterio de
ocupación acotado al conjunto (Depósito 38→45→**65**). (5) **V-recetas v2**: la receta es una
COMPOSICIÓN (orto/iso/sección por separado), la iso deja de caer primero, y la **sección se
genera en el plano de PIEZA** con doble llave (receta + geometría interior). Soportación:
documento 73→62→**77**. (6) **CRIT-E** (desbloqueado por P3b): estrato, minado con degradación
declarada y contradicciones + verbo `--minar-estratificado`. Sobre 168 planos: **60 patrones en
estrato más fino que (familia × nivel) y 5 CONTRADICCIONES** — el criterio de aceptación del plan
se cumple. (7) **CRIT-D**: el tipo del delta explicado (falta su productor). (8) **Recetas por
ESTRATO**: 5 → **15**; las «3 vistas» de `Estructuras×fabricación` eran el promedio de piezas que
llevan 1, 4 y 7. ⚠️ Sin commitear. Detalle: HISTORIAL §93ª-sexies · ARQUITECTURA §18 ·
conocimiento.md §6.9.

**Actualización 93ª-septies (2026-07-30, tarde) — handoff EJECUTADO + corrección de conocimiento**:
(1) **CRIT-D CERRADO**: `CriterionDeltaProducer` + catálogo declarado DELTA-1..5 cableado en
`--comparar-decisiones` → `criterion-deltas.json` y el **% de diferencia SIN explicar** como métrica
de cabecera (DELTA-1 reproducido en 5 planos, DELTA-4 en Depósito y Tolva). (2) **Gate J2 DURO
ENCENDIDO** (`EnforceNormativeGate=true`) con su medida: 0/25 violaciones en la referencia → banco
verde con el gate ON. (3) **CI formal en verde** (`CI.ps1 -Corrida 20260730_101244`: 89 pass / 0
fail / 1 skip). (4) ⛔ **Bug de datos que corrige conocimiento ya escrito**: `--minar-estratificado`
leía el array de vistas del digest **permutado** (y descartaba 8 de 176 digests en silencio) → «la
sección es el idioma del oficio, 88 % en Tolvas» **es falso** (ese 88 % es la ISO; sección real
0-17 %), **DELTA-3 pierde su evidencia** y **DELTA-2 se matiza** (la iso depende de la familia). Las
**recetas adoptadas NO estaban contaminadas** (se minan de campos con nombre) y ninguna decisión de
generación dependía del array. CRIT-E re-medido: 176 planos, **85 patrones, 65 finos, 6
contradicciones**. ⚠️ Sin commitear. Detalle: HISTORIAL §93ª-septies · ARQUITECTURA §19 ·
conocimiento.md **§6.10**.

**Actualización 93ª-septies (tarde) — inventario de deuda EJECUTADO**: (1) **ALIGN A0-bis POSITIVO**:
en los planos que GENERAMOS el puente cota→modelo existe (**50/69 = 72 %**, `Edge`/`Face` reales)
frente al 0/338 del corpus manual — conjuntos acotados 100 % (⇒ N2 viable), piezas 32 % (⇒ manda N1),
identidad estable 0/50 (⇒ entre sesiones no hay identidad). **A1 desbloqueado**. (2) **MINEROS-ESTRATO
CERRADO**: los CUATRO mineros emiten por estrato con degradación, `ResolveMasEspecifica` resuelve por
especificidad (no por prioridad) y el consumo va tras `EnableStratumPolicies` (OFF). Medido: **40
patrones de estrato, 10 contradicen a su familia**. (3) **Presupuesto de cotas POR RECETA**
(`EnableRecipeBudget`, OFF): el techo pasa de un 120 único a la **mediana medida del estrato** (2/5/23)
— la Fase 1 del acotado automático. (4) **Huérfanos cableados**: E9 como diagnóstico medido (1-4
ortogonales sin cota en casi todos los planos), `criterion-deltas` consumidos en el informe de
decisiones, `DraftingStandards` consumido (idéntico por construcción), `LearningLoop` con su primer
llamador, `DrawingExporter` con verbo `--exportar-pdf`, y `FileSystemService` **retirado**.
(5) **Corrida de validación** `20260730_114901`: banco VERDE con J2 ON y **0 regresiones** vs la
referencia. ⚠️ Sin commitear. Detalle: HISTORIAL §93ª-septies · ARQUITECTURA §19-§20 ·
conocimiento.md §6.9-bis/§6.9-ter/§6.10 · PLAN_SIGUIENTE_SESION §🎯 (la pregunta central: cómo acotar
bien los planos de fabricación).

**Actualización 93ª-septies (cierre) — la A/B que desmiente lo razonable**: el **presupuesto de cotas
por receta** (`EnableRecipeBudget`) se implementó, se midió y se **REVIRTIÓ**: score neutro
(96,0→96,2) pero **Behaviour 83→80 %** (Document 77→71). La causa estaba medida desde la nocturna —
DELTA-1: el motor **acota DE MENOS** que el delineante (3,5 vs 8,3), así que un TECHO solo lo aleja.
**La mediana del estrato es un OBJETIVO, no un techo.** Además, dos límites nuevos que condicionan
cualquier A/B futura: (a) el canario `14142-9077-301` **no tiene receta de familia** (11 planos =
6+4+1, ninguno alcanza el soporte 8) ⇒ **no puede validar nada que dependa de recetas** — la prueba
sale «idéntica» porque el mecanismo no actúa, lo que explica retroactivamente el «control 14142
intacto» de las V-recetas; (b) **Depósitos, el outlier más informativo del corpus, tampoco tiene
receta en ningún nivel**. Y del roadmap de «planificar antes de dibujar»: **cuatro de sus seis pasos
ya estaban hechos** y `EnableGlobalViewAssignment` llevaba **ON desde la 79ª** (engañaba un comentario
obsoleto del código, ya corregido) — el único trabajo real es **reordenar a dos pasadas**. Detalle:
HISTORIAL §93ª-septies (cierre real) · PLAN_SIGUIENTE_SESION §🔄.

## RESULTADOS AUTOMATICOS de Corridas-Pendientes.ps1 (2026-07-29 10:20)

> **MAPA COMPLETO de outputs para el analisis: MAPA_RESULTADOS_NOCHE.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)***

- [Anexo] Samples no encontrado en C:\no-samples - F3/F4 saltadas.
- Build 0/0 y suite verde con F1a (86-ter) + metricas (86-quater) + firma de decision (87a) activos.
- A2 HECHO: biblioteca 227 regenerada con firma de decision + semantica (decision_*).
- PLAN v2 dataset/KB: no solicitado (-ConDecisiones para producirlo, ~15 min).
- Calibracion multi-proyecto: SALTADA (-SaltarCalibracion).
- Corrida A (F1a + calibracion): C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260729_084604 (poda de redundantes + BOM ordenada + DSO; BASELINE REVERTIDO en 87a-quater tras regresion E01/E03).
- Corrida B (F1a sin calibracion): C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260729_085939 (aisla knobs de perfiles).
- Jueces corrida A: --validacion exit 0 | --banco exit 0.
- Juez corrida B (sin calibracion): --banco exit 2 (numeros plano a plano en paso_f1a_banco_sincal.log).
- Behaviour QA vs delineante: === Behaviour 83% � Document 70% � Drafting 91% � Layout 87% ===
- Agregacion --metricas F1a: exit 0 (run-quality/purpose-summary.csv en la corrida).
- Biblioteca VERSIONADA: calibracion-referencias_v20260729.csv (F1e-6; analisis IQR/MAD y re-medir 320 = pasada siguiente con RobustMetricNormalizer).
- DSO EvaluateAllStrategies: corridas por estrategia -> C=20260729_091836 | A=20260729_090406 | B=20260729_091106. Error/regret: comparar sus run-quality-summary.csv y .dso-evaluation.json (decision de pesos = humana, D7).
- DECISION: ambos jueces en verde -> banco REGENERADO desde la corrida F1a (exit 0). La salida F1a queda como referencia.
- [Discrepante] 12659-20-300_Deposito_pulmon_cocederas (con consumo): (sin Behaviour: revisar paso_disc_*.log) (C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260729_092607)
- [Discrepante] 12659-20-300_Deposito_pulmon_cocederas (sin consumo): (sin Behaviour: revisar paso_disc_*.log) (C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260729_093507)
- [Discrepante] 12224-20-200_Tolva_pulmón_de_envasado (con consumo): === Behaviour 87% � Document 82% � Drafting 86% � Layout 93% === (C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260729_094537)
- [Discrepante] 12224-20-200_Tolva_pulmón_de_envasado (sin consumo): === Behaviour 87% � Document 82% � Drafting 86% � Layout 93% === (C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260729_095308)
- [Discrepante] 11543-10-400_Soportacion_polipasto (con consumo): === Behaviour 81% � Document 74% � Drafting 90% � Layout 80% === (C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260729_100108)
- [Discrepante] 11543-10-400_Soportacion_polipasto (sin consumo): === Behaviour 81% � Document 74% � Drafting 90% � Layout 80% === (C:\Users\jordinana\Desktop\Camarasa\3D\3DDescomposer\output\20260729_101038)
- Estado final: COMPLETADO
- Log completo: logs\pendientes_20260729_082759\ (paso_*.log).
- Knobs vs perfiles: la corrida B (sin calibracion) da la atribucion sin bisectar knob a knob. A4 no corrio (sin modelo).

