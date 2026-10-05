# PLAN_GOBIERNO_AUTORIDAD.md — los 5 problemas de la 18ª entrega, cotejados contra lo hecho

> **18ª entrega del usuario (03-08, tarde)**: cinco problemas —autoridad fragmentada · el motor
> acota de menos · complejidad sin capa de gobierno · COM inestable · QA vs Behaviour— con sus
> soluciones propuestas (ViewAuthorityEngine · densidad de cotas · Plan de Gobierno · watchdogs ·
> QA que mida lo que el delineante valora). Este documento los coteja **punto por punto** contra
> AUDITORIA_AUTORIDAD, PENDIENTES, PLAN_SEPARACION_PLANNER_LAYOUT, PLAN_DETALLE_DELINEANTE y el
> código, marca lo ya realizado con su evidencia, y funde lo que falta en el orden vigente
> (16ª-17ª entregas) sin romper ninguna regla congelada.
>
> **Leyenda**: ✅ hecho con evidencia · 🟡 parcial (existe la señal/mecanismo, falta consumo o
> gate) · ⛔ medido EN NEGATIVO (no se repite sin cambiar condiciones) · 🔴 pendiente real ·
> 🧊 congelado por orden (17ª) · 🙋 del usuario.

---

## 🧩 PROBLEMA 1 — Autoridad fragmentada → «ViewAuthorityEngine»

**La lectura del cotejo: el ViewAuthorityEngine pedido YA ESTÁ NACIENDO con otro nombre y por el
camino disciplinado** — `ViewPlanner.Resolve` (el árbitro, 100.3 POSITIVO) + `CompositionPlan`
(la frontera, 100.5.1-2 hechas) + el recorrido congelado 100.5.3-6 (conectar pieza → estructura →
chapa al contrato). Crearlo «de golpe» como módulo nuevo violaría dos reglas congeladas: el gate
de 6 preguntas (AUDITORIA §gate) y *«no se elimina autoridad sin demostrar traslado por trace»*
(13ª). El nombre es lo de menos; el contrato es lo que cuenta.

### Las señales que debe unificar — estado real de cada una

| Señal (lista del usuario) | Estado HOY | Evidencia |
|---|---|---|
| Receta | ✅ ya entra como **Preferred** en `Resolve()` | 100.3: receta viva en las 12 piezas (`preferred_applied=YES`) |
| Taladros/geometría | ✅ ya entra como **Required** (`ArbitrationRequiredView`, aislada a propósito) | 100.3: `ViewPlan +Superior` exacto en las 5 del conflicto |
| Perfil | 🔴 **muta directo** en estructura (`EffectiveViews`) — LA pregunta de la 16ª: *¿por qué tiene permiso?* | 100.4: `Perfil/Politica −Superior` 10/10 en Soportación |
| Política (conocimiento) | 🟡 solo actúa con consumo activo; hoy inerte | 100.4: sin `consumo_delineante` en los informes |
| Árbitro | ✅ `ViewPlanner.Resolve` — REQUIRED>PREFERRED>DEFAULT con motivo | A/B `_130913` + no-regresión `_142824` (INERTE sin conflicto) |
| Poda (MuteViewPruner) | 🔴 muta tardío; destino declarado: **propuesta**, no decisión | 100.4: `PodaTardia −Trasera` E01-E03; 12ª entrega: «Pruner=propuesta» |
| Grid (rejilla estándar) | ✅ ya es el **DEFAULT** del árbitro (capacidad, no decisión) | `Resolve(plannedDefault, …)` |
| MinimalViewPlanner (E9) | ⛔ OFF con medida (el crecimiento devolvía 3 vistas y −0,2/−2) | A/B 93ª-octies, `20260730_133502/134236` |
| Snapshot signals | 🟡 existen y alimentan poda/E9 (`OwnerViewIndex`, aristas exclusivas) | SnapshotQueries; DecideMuteViews |
| Feature signals | 🟡 reconocimiento 3D ✅ (holes/patterns/surfaces/chaflanes/cajeras) → hoy solo Required de taladros y recomendaciones | `HoleRecognitionEngine` y 4 engines más; FeatureSemanticBridge |
| CompositionPlan | ✅ modelo + alimentación desde `Resolve()` — **candidato a frontera, sin consumidores** | 100.5.1-2, suite 80 (caso C como contrato de tipo) |
| ViewPlan (R/P/O) | ✅ vocabulario formal con motivo obligatorio + déficit declarado | `ViewRequirement`, 99ª paso 3 |

### Las salidas/métricas pedidas — casi todas EXISTEN ya

| Pedida | Existe como | Estado |
|---|---|---|
| `[ViewAuthority] planned → resolved → applied` | `[Composicion] planned→applied` (3 rutas, 100.1+100.4) + `[ViewPlan] resolución` (resolved) | ✅ — falta solo unificar los dos renglones cuando las rutas consuman el contrato (100.5.3+) |
| `authority_conflict` | `authority_conflict` en traza + Statistics | ✅ |
| `authority_owner` | `composition_authority_owners` | ✅ |
| `required_preserved` / `preferred_applied` | en `viewplan_resolucion` | ✅ |
| `mutations_after_resolution = 0` | fue EL criterio de cierre de la 100.3-A/B | ✅ (medido: 0 en las 12 piezas) |

### Lo que de verdad falta (y ya está en el orden congelado)

1. 🔴 **100.5.3** — la ruta de PIEZA consume `CompositionPlan` (la que tiene el árbitro positivo).
2. 🔴 **100.5.4** — demostrar que tras el plan NADIE muta (la traza con `mutations=0` es el juez).
3. 🔴 **100.5.5** — ESTRUCTURA al contrato: el Perfil pasa de mutador a señal (Soportación =
   canario; `Required:Superior` vs `Perfil −Superior` es el caso real). La PodaTardia pasa a
   PROPUESTA que el plan acepta o rechaza con motivo.
4. 🔴 **100.5.6** — CHAPA al contrato (la clasificación como señal; el gemelo como propuesta de la
   escalada). Es la ruta limpia: se hace la última y valida el contrato por contraste.
5. 🔴 Las decisiones que la lista pide y HOY NADIE toma — escala/hoja («qué vistas se escalan»)
   y bloqueos — pertenecen al **SheetPlan** (100.6, tras el contrato): hoy el tamaño de hoja
   EMERGE de si las cotas caben (precondición descubierta en la 97ª, PENDIENTES §1.5).

---

## 🧩 PROBLEMA 2 — El motor acota DE MENOS (3,5 vs 8,3 por vista)

**Diagnóstico ✅ CONFIRMADO tres veces con medida** (DELTA-1 · techo por receta ⛔ Behaviour 83→80 ·
E9 ⛔ · «quitar información SUBE el score y ALEJA del delineante», 2 A/B revertidas). La lista de
palancas del usuario, cotejada:

| Palanca | Estado | Evidencia / dónde está |
|---|---|---|
| ALIGN A1 (enlace cota↔arista) | ✅ **CERRADO como medida** (46 % de lineales con enlace EXACTO en el canario; N1>N2>N3, N3 jamás como hecho) | 93ª-octies; ARQUITECTURA §21. ⚠️ A1 mide — no genera |
| **Consumo en generación** (generar las cotas que faltan) | ⏸ era **ALIGN-A5 APLAZADO** («exige enlace exacto sobre corpus humano») — **este plan lo RE-PRIORIZA sobre los GENERADOS** (72 % de puente medido, A0-bis), pero DESPUÉS de la matriz de cobertura y el DimensionPlan (pasos 9-10 de la 17ª): primero saber QUÉ falta, luego generarlo | PENDIENTES §5 ALIGN-A5; A0-bis: conjuntos 100 % ⇒ N2 viable · piezas 32 % ⇒ manda N1 |
| N2 para conjuntos | ✅ viabilidad MEDIDA (conjuntos acotados 100 % con `Edge/Face` reales) | ALIGN-A0-bis (93ª-septies) |
| N1 para piezas | ✅ criterio fijado (los intents de Retrieve traen Geometry null ⇒ N1 manda) | ídem |
| RepetitionPolicy | 🔴 **destino fijado** (QUALITY/PREFERENCE, jamás en selección) + parche barato listo: `MaxCopiesPerDimensionValue` 1→2 con su A/B en Soportación pendiente | PENDIENTES 0.5; evidencia por-plano: P100 tira el 67 % de lo recuperado por repetición (FICHAS §P100); corpus: humano repite 37 % vs motor 12,5 % |
| Feature-based dimensioning | 🟡 el RECONOCIMIENTO existe (5 engines 3D + patrones + recomendaciones en el plan documental); **ninguno genera cotas todavía** | PartDrawingBuilder (features3d, DatumSelectionEngine); FeatureSemanticBridge.Recommend |
| BaselineSchemePlanner | ⛔ **REVERTIDO CON MEDIDA** — regresión de cobertura-unión (E01 98→85, E03 96→91: las cumulativas desde el datum se cruzan y quedan sin colocar) | PENDIENTES §flags: `EnableBaselineScheme`; re-diseño exigido antes de re-medir |

**La cadena que ordena todo esto (17ª entrega, pasos 9-10)**: matriz de cobertura de información
(característica fabricable → vista necesaria → cota necesaria → referencia → ¿cubierta?) →
**DimensionPlan** (qué comunicar y dónde) → solo entonces generar las cotas que faltan (el
Delta-1 del usuario = ALIGN-A5 re-priorizado sobre generados). Generar ANTES de saber qué falta
repetiría el error del techo: tocar la cantidad sin tocar el criterio.

---

## 🧩 PROBLEMA 3 — La complejidad supera la capacidad humana → Plan de Gobierno

**El embrión del gobierno YA EXISTE, repartido** — lo que falta es exactamente lo que este
documento hace: un solo lugar que lo enlace y le añada lo que no tiene.

| Función del gobierno pedida | Estado | Dónde vive |
|---|---|---|
| «Quién decide qué» | ✅ mapa VIVO medido por corrida (3 rutas, 0 `???` en 45 planos) | AUDITORIA_AUTORIDAD (tabla + §100.2 + §100.4) |
| Precedencias | 🟡 formales SOLO en pieza (REQUIRED>PREFERRED>DEFAULT en `Resolve`); estructura/chapa las tendrán al entrar al contrato (100.5.5-6) | ViewPlanner.Resolve |
| Eliminar módulos redundantes | 🟡 la REGLA existe («solo tras demostrar traslado por trace») y hay candidatos YA MEDIDOS: poda previa (no aporta), E9-crecimiento (daña), HoleViewSelection (dañó; su mitad benigna ya es señal del árbitro), QaActionLoop (durmiente, 0 disparos — candidato nº1 post-moratoria) | 13ª entrega; PENDIENTES 0.4, §1.1 |
| Unificar señales | 🔴 = 100.5.3-6 (Problema 1) | este plan §1 |
| Evitar contradicciones | ✅ detector automático en CI (36 flags · 20 knobs · 28 docs · 0 contradicciones) + tabla ⛔ de conocimiento descartado | Flags-Obsoletos.ps1; CONTEXTO tabla ⛔ |
| Estabilizar Behaviour/QA/composición | 🟡 gate R1 armado en los 3 proyectos + banco + regla «plano a plano» — lo que falta es el §5 de este plan | banco-behaviour.csv; memoria de método |
| Reducir complejidad | 🔴 sin inventario de MUERTE de módulos: qué flag/mecanismo se BORRA (no solo se apaga) cuando su sustituto demuestre traslado. Primer listado: poda previa · E9 crecimiento · HoleViewSelection-reposición · (tras 100.5.5) el recorte directo del Perfil | — |

**Regla nueva que este plan propone (para la orden del usuario)**: cada A/B que cierre en negativo
un mecanismo debe dejar escrito **qué lo mataría del todo** (borrado de código) además de qué lo
reabriría — el detector de flags ya avisa de contradicciones, pero nadie retira los cadáveres, y
36 flags × 20 knobs es la mitad del coste de comprensión del sistema.

---

## 🧩 PROBLEMA 4 — Inventor COM inestable → watchdogs

| Watchdog pedido | Estado | Evidencia |
|---|---|---|
| Por crecimiento del log | ✅ **F28** (stall ≥10 min sin avance de log) | Corridas-Pendientes.ps1 (exit 998; estrenado tras el RPC-hang del 28-07) |
| Por ausencia de Inventor.exe | ✅ mismo F28 (solo mata si Inventor AUSENTE — pieza lenta ≠ cuelgue) | ídem |
| Por timeout de llamada COM | 🟡 parcial: **PERF-5** acota el PLANO entero (guardia 300 s, degrada refinados) — no la llamada individual. El timeout POR LLAMADA es investigación real (COM es síncrono; exige thread vigilante o proceso separado) | PERF-5 ON desde la 93ª; INVENTOR_BUGS §RPC HANG |
| Por working set | 🔴 no existe (hay `ReleaseInventorComPressure` como paliativo) | DrawingLayoutHelpers |
| Por heartbeat de sesión | 🟡 pasivo: `FIN.marker` centinela + logs con timestamp; no hay latido activo | protocolo 89ª-ter |

**Pendiente concreto (paralelo, NO toca la salida — puede hacerse en cualquier tanda)**:
1. 🔴 Extraer F28 del script de corridas a `tools\Watchdog-Corrida.ps1` reutilizable (hoy solo
   protege las corridas nocturnas; las corridas de sesión —como las 3 de hoy— van sin él).
2. 🔴 Working-set: umbral + log (observación primero, como todo).
3. 🔴 Investigación del timeout COM por llamada (declararla; no prometer plazo).

---

## 🧩 PROBLEMA 5 — QA vs Behaviour (el QA premia limpieza; el delineante, información)

**El diagnóstico es doctrina de la casa desde la 95ª** (memoria: «quitar información SUBE el
score»; por eso el gate R1 EXISTE — dos A/B se habrían adoptado mal sin él). Cotejo de las
métricas pedidas:

| Métrica pedida | Estado | Evidencia / hueco |
|---|---|---|
| Densidad por familia | 🟡 MEDIDA (pro-corpus 227: familias 43 % humano vs 52 % motor; DELTA-1 3,5-vs-8,3) — **no es gate** | ProCorpusAuditor; criterion-deltas |
| Vistas por familia | ✅ medida y CONSUMIDA (recetas por estrato ×15, aplicándose) | conocimiento §6.6 |
| Redundancia útil | 🔴 el eje `agrupaciones` ya suspende (63·57·52) y su palanca espera A/B; el destino es RepetitionPolicy | PENDIENTES 0.5 |
| Composición humana | 🟡 orientaciones por vista YA en `.decisions.json` (el eje `vistas` era CIEGO a intercambios — arreglado en observación); ningún juez las consume aún | 99ª paso 1 |
| Transmisión de intención | 🟡 Engineering Intent existe como Estadística (objetivo + cotas críticas + grupos funcionales) — no puntúa | PartDrawingBuilder (70ª/83ª) |
| Cobertura semántica | 🟡 el eje semántica se OMITE sin señal (corregido 93ª-septies: antes regalaba un eje); D9 conjunto acotado 38→65 | conocimiento §6.9-ter |
| Feature-based | 🔴 sin métrica (los features existen; nadie mide «agujero detectado sin cota de Ø») — **esto ES la matriz de cobertura del paso 9** | 17ª entrega |
| Información exclusiva por vista | 🟡 ⭐ la señal YA existe y se consume (aristas exclusivas de `DecideMuteViews`, estadística `vistas_geometria`); la métrica `view_unique_information_pct` está catalogada pero NotAvailable — **cablearla es el paso más barato de este frente** (auditoría F5, 03-08) | PENDIENTES §F5 |

**La guardia que ordena este frente**: *ajustar el QA es cambiar al JUEZ* — cada cambio de QA
exige su propia A/B, y NO puede solaparse con las A/B de composición (un juez que cambia a mitad
invalida la comparación). Por eso va DESPUÉS de 100.5.x en el orden único (abajo), y una métrica
nueva entra siempre primero como OBSERVACIÓN (como `cruces_extension_contorno`), después como eje
informativo, y solo al final como gate — con el R1 vigilando que el nuevo juez no premie otra vez
la limpieza vacía.

---

## 🗺️ EL ORDEN ÚNICO RESULTANTE (17ª entrega + 18ª fundidas — nada se adelanta, nada se duplica)

| # | Paso | Problema que ataca | Estado |
|---|---|---|---|
| 1 | No-regresión 100.3 ON | P1 | ✅ (`_142824`: INERTE, 25/25) |
| 2 | 🙋 Inspección visual 5 piezas (`_130913`) | P1 | ✅ (veredicto: Superior aporta · Lateral se queda · **Frontal sobra → propuesta al CompositionPlan**) |
| 3 | 🙋 Orden de adopción 100.3 | P1 | ✅ **ADOPTADA** (`EnableViewPlanArbitration=true`; confirmación de corrida pendiente de Inventor libre) |
| 4 | 100.4 cerrada observacional | P1 | ✅ |
| 5-6 | CompositionPlan modelo + Purpose + `FromResolution` | P1 | ✅ (suite 80) |
| 7-8 | P100 canario de composición + triple cruce | P1+P2 | 🟡 (ficha lista; columna humana = 🙋 §7) |
| 9 | **Matriz de cobertura de información** | P2+P5 | 🔴 — LA herramienta nueva |
| 10 | **DimensionPlan** (la cadena de 8 preguntas) | P2 | 🔴 |
| 10-bis | Generar cotas faltantes sobre generados (ALIGN-A5 re-priorizado = «Delta-1») | P2 | 🔴 (tras 9-10) |
| ∥ | 100.5.3→.4→.5→.6 (rutas al contrato) | P1+P3 | **.3 ✅ re-prueba con PARIDAD positiva** (`_104618`: 20/20 · gate exacto · 0 post-resolución — esperando orden) · **.4 ⭐⭐ COMPLETA EN POSITIVO (26ª)**: supresión informada + rollback del detalle vacío — `_120709` pasa TODOS los gates (conservación 5/5 · 0 detalles vacíos · Fijacion 80 documento 85 + global 96 % + L+S física · **R1 exit 0**) — paquete esperando orden · .5/.6 🔴 (tras las adopciones) |
| ∥ | Watchdogs (F28 extraído · working set · investigación COM-timeout) | P4 | 🔴 paralelo, sin tocar salida |
| 11 | Métricas del delineante al QA (observación→eje→gate, con R1 vigilando) | P5 | 🔴 tras 100.5.x |
| 12 | Solo entonces: recalibrar Layout (LocalPressure, leaders, márgenes) | — | 🧊 |

**🧊 Congelado intacto (17ª)**: LocalPressureCost · HeatMap · P1.b · QaActionLoop · P2/P3 ·
reglas específicas P010/P100/P019 · PodaTardia · optimizadores nuevos · no instrumentar más
autoridad salvo contradicción real.

**Las tres reglas que este plan NO permite saltarse**: gate de 6 preguntas antes de cualquier
código nuevo · ninguna autoridad se elimina sin traslado demostrado por trace · toda A/B con gate
R1 y cierre plano a plano.

---

## 🏛️ 19ª ENTREGA — ViewAuthorityEngine: DISEÑADO E IMPLEMENTADO (Core, sin consumidores)

**La orden**: crear la autoridad única de vistas que unifique todas las señales, integrar
reasoning/features en CompositionPlan, y solo después completar F1/F2/F5/F7 «cuando haya un
consumidor estable». **Ejecutado el mismo día** en `Core/Layout/ViewAuthorityEngine.cs` +
`ViewAuthorityEngineTests` (suite **81 bloques**), respetando el gate de 6 preguntas: el engine
NO es un decisor más en producción — es la autoridad CANDIDATA, pura y testeada, que las rutas
consumirán en 100.5.3-6 cada una con su A/B.

### Arquitectura (cotejada con lo actual — cada input es un tipo que YA existe o existía a medias)

```
                    ViewAuthoritySignals (todas tipadas, todas con motivo)
  Grid ────────────── PlannedDefault        ← ViewLayoutPlanner (capacidad)
  Receta ──────────── RecipePreferred       ← EffectiveViewsForLevel
  Perfil/Política ─── ProfileAllowed        ← EffectiveViews (deja de mutar: INFORMA)
  Features/taladros ─ Required[]            ← HoleViewSelector.Decide (F1/F2 entrarán aquí)
  Poda ─────────────── PruneProposals[]     ← MuteViewPruner.Decide (deja de borrar: PROPONE)
  Snapshot ─────────── ExclusiveInfo{}      ← aristas exclusivas (DecideMuteViews — F5)
  E9 ────────────────── MinimalStartAllowed ← MinimalViewPlanner (OFF; si se re-mide, entra aquí)
  Reasoning ─────────── PrimaryHint         ← EngineeringReasoningEngine/P100 (F7 alimentará esto)
  Features/17ª ──────── Purposes[]          ← ViewPurpose (define_form/define_holes/…)
  Context ───────────── HasSymmetry         ← EngineeringContext.HasSymmetry
  97ª ───────────────── MinOrthosFloor      ← el suelo medido (default 3)
                              │
                    ViewAuthorityEngine.Decide()
              (precedencias: REQUIRED > PREFERRED > PERFIL > E9 > PODA)
                              │
                       CompositionPlan
        (decisión + Primary + Suppressed + Purposes + Constraints + AuthorityTrace)
                              │
              [ViewAuthority] planned → resolved   (Summary())
              [Composicion]  planned → applied     (la traza a posteriori ya existente)
              mutations_after_resolution = 0       (el criterio de la conexión, 100.5.4)
```

⚠️ **`baseline` (BaselineSchemePlanner) queda FUERA a propósito**: es un esquema de COTAS
(DimensionPlan), no de vistas — meterlo aquí repetiría la mezcla de capas que este plan combate.
Entra en el paso 10 (DimensionPlan), y sigue ⛔ con medida (regresión de cobertura-unión).

### Las reglas de resolución (cada una con su evidencia de origen)

1. **REQUIRED nunca desaparece en silencio** — se conserva AÑADIENDO (100.3; la sustitución fue
   la A/B negativa de la 98ª) o se declara INSATISFACIBLE (eje oblicuo).
2. **La receta elige el conjunto de partida** y sus recortes se respetan salvo Required (el
   conocimiento no se destruye — regla 13ª).
3. **El perfil INFORMA, no muta** — un Required vetado por el perfil se conserva con el conflicto
   RESUELTO Y DECLARADO. Es la respuesta implementada a la pregunta de la 16ª (*¿por qué el
   perfil tiene permiso?* — no lo tiene).
4. **La poda PROPONE y el engine juzga** con tres vetos declarados: Required (caso C → conflicto)
   · información exclusiva >0 (la Trasera de 24 aristas del conjunto — el criterio por nivel del
   usuario, ahora como juicio con dato) · suelo ≥3 (97ª).
5. **E9 subordinado** a Required y suelo (si algún día se re-mide, entra como propuesta tipada).
6. **Dominancia (P100), propósitos (17ª) y simetría** se estampan al final sobre lo compuesto.

### Integraciones (estado real)

| Con | Cómo | Estado |
|---|---|---|
| CompositionPlan | ES su salida — el engine construye el plan con la traza completa | ✅ |
| Árbitro 100.3 | Generalización probada: caso de suite exige `engine ≡ ViewPlanner.Resolve` en el caso de las 12 piezas | ✅ (test de consistencia) |
| QA | `[ViewAuthority]`/Statistics cuando una ruta lo consuma (100.5.3+); el QA no cambia hasta el paso 11 | 🔴 gated |
| Behaviour | el gate R1 juzga cada conexión de ruta (como juzgó la 100.3) | ✅ mecanismo listo |
| Snapshot | `ExclusiveInfo` — la señal de F5 ya consumida como juez de la poda | ✅ |
| Features | `Required` + `Purposes` + (futuro) `PrimaryHint` geométrico | 🟡 taladros hoy; F1/F2 cuando existan |
| Reasoning | `PrimaryHint` (portante/dominancia) | 🟡 tipo listo; F7 lo alimentará |

### F1/F2/F5/F7 — ya tienen consumidor declarado

| F | Su señal en el engine | Qué falta (solo el productor) |
|---|---|---|
| F1 datum fino | `Purposes` (cara mecanizada → propósito/datum de la vista que la muestra) | señal de acabado por cara (lector) |
| F2 cajera/simetrías/fillet | `Required`/`Purposes` (cajera → vista que la define) + `HasSymmetry` | lazos de aristas (lector) |
| F5 exclusiva-por-vista | `ExclusiveInfo` — **YA CONSUMIDA** por el juicio de poda | cablear `view_unique_information_pct` (barato) |
| F7 reasoning ampliado | `PrimaryHint` | bbox/cadenas en `ProductNode` |

### El orden NO cambia

El engine no adelanta nada: la conexión de rutas sigue siendo 100.5.3 (pieza) → .4 (inmutabilidad
medida) → .5 (estructura — Soportación canario) → .6 (chapa), cada una con su A/B y el gate R1, y
solo tras la orden de adopción de la 100.3. Lo que cambia es que **ya existe el punto único al
que trasladar** cada autoridad cuando su corrida lo demuestre.

---

## 🧮 20ª ENTREGA — el baseline congelado y la matriz de cobertura (tras la A/B negativa de 100.5.3-v1)

**La lectura del usuario sobre la A/B**: el problema no está en la autoridad — está DESPUÉS, en
cómo la rejilla/SheetPlan recompone; y **la Frontal no se puede «apagar»**: si lleva cotas por el
dedup, eliminarla obliga a responder *¿dónde pasan ahora esas cotas?* — que ya no es decisión de
vistas sino de **DimensionPlan**.

**El BASELINE congelado** (no se reabre `CompositionAuthority`):
`ViewPlanArbitration=ON ✅ · CompositionAuthority=OFF ✅` → **matriz de cobertura** → ¿qué
información aporta cada cota? → ¿qué vista puede alojarla? → **DimensionPlan** → reasignación de
cotas → eliminar vista redundante → composición humana.

**El criterio-contrato de la Frontal** (la heurística visual convertida en demostración): la
Frontal solo cae cuando se demuestre que *«todas sus cotas necesarias pueden representarse de
forma equivalente o mejor en Lateral/Superior»* — fila a fila en la matriz, no a ojo.

**Paso 9 SEMBRADO (04-08)**: `Core/Dimensioning/InformationCoverageEngine.cs` + suite (**82
bloques**) — característica fabricable (agujeros agrupados por Ø · espesor · envolvente por eje)
→ vista necesaria → cota necesaria → referencia → estado (Covered/Partial/Missing/**NoSignal**)
con EVIDENCIA declarada en cada fila. Límite honesto v1: la única asociación disponible es el
**emparejamiento por valor** (1 %, estilo N3 — se declara como heurística, jamás como hecho; la
asociación real cota↔feature sigue siendo el bloqueo F5). Sin lectura de cotas → NoSignal; sin
señal → fila inexistente (D7). **Sin consumidores todavía**: cablear `[Cobertura]` observacional
en la corrida es el primer trabajo de la siguiente fase, y el DimensionPlan (paso 10) su
consumidor real.

**La transición que este camino persigue** (la formulación de la 20ª): de «generar vistas →
recuperar cotas → ordenar cotas» a «comprender pieza → decidir qué documentar → decidir vistas →
decidir qué información aporta cada vista → asignar cotas a vistas → componer → ordenar».

### Ejecución completa del paso 9 + semilla del 10 (04-08, «hazlo» + «hasta el final») — RESULTADOS

| Pieza construida | Corrida que la validó | Resultado |
|---|---|---|
| `[Cobertura]` cableada (pieza+chapa) | canario `_091335` (25/25 idénticos) | matrices vivas; 1ª lectura refutó la heurística solo-Ø (P100) → **v1.1 Ø-o-radio** el mismo día |
| v1.1 confirmada | canario `_093039` (25/25) | P100: Ø300 empareja como radio; queda la señal REAL: envolventes X/Z 316 sin cota |
| `view_unique_information_pct` (F5 → real) | Soportación `_093923` (20/20) | piezas del conflicto = **66,7 %** · montajes 100 % · DIN 125 **0 %** (simetría pura) |
| `Watchdog-Corrida.ps1` (F28 → herramienta) | — (no toca salida) | protege cualquier corrida, no solo nocturnas |
| `[DimensionPlan]` + veredictos por vista | Soportación `_094827` · canario `_095532` (45/45) | **Fijacion 80: Superior NO suprimible (taladros) · Frontal suprimible-por-información con 5 cotas a MOVER** — el contrato, medido |
| ⚠️ Refutación cazada | ídem | `Lateral: suprimible=SÍ` contradice al humano (espesor) ⇒ **la matriz necesita la característica «espesor/forma de pieza no-chapa»** antes de que ningún veredicto sea ejecutable |

### 🧪 22ª-ter — LA A/B DE EJECUCIÓN DE LA SUPRESIÓN, DISEÑADA (predicciones escritas ANTES; falta UN criterio del usuario)

**Qué mediría**: el primer cambio de salida del nuevo régimen — suprimir la vista suprimible-por-
información Y mover/regenerar sus cotas según la reasignación (la cadena ya da destino a 5/5 en
Fijacion 80). **Sujeto**: Soportación (las 5 piezas del árbitro — TIENEN el defecto) + canario
como control de no-regresión. **Gates**: R1 plano a plano + banco-scores + composiciones
esperadas por pieza. **Mecanismo**: propuestas informadas → `ViewAuthorityEngine` (los jueces ya
existen: Required · exclusivas · suelo 2) → re-producción sobre supervivientes (el arranque
mínimo ya midió que re-producir con menos vistas GANA en pieza).

**La PREDICCIÓN, con el dato en la mano** (`vistas_geometria` de `_111248`): las 4 piezas leídas
dan **`Frontal: 1 arista propia`** (Lateral 1p · Superior 0p) ⇒
· **Brazo B1 (veto vigente: exclusivas > 0 bloquea)**: la supresión se RECHAZA en todas — la A/B
  saldría «sin cambio» por construcción. Honesto pero estéril.
· **Brazo B2 (veto relajado: suprimible si exclusivas ≤ 1 Y reasignación completa)**: Fijacion 80
  y hermanas → **Lateral+Superior** (la composición humana).

**✅ EL CRITERIO, RESUELTO POR LA 23ª ENTREGA**: *«una vista puede desaparecer cuando TODA su
información está cubierta y ninguna exigencia geométrica la requiere»* — el juez es la MATRIZ DE
COBERTURA (características + destinos completos), no el recuento crudo de aristas exclusivas
(que sigue vigente como veto de la poda de MUDAS del authority — son dos mecanismos distintos y
así quedan). El flujo ordenado: baseline congelado → 100.5.4-canary (Fijacion 80) → las 5 →
A/B completo con **GATE DE CONSERVACIÓN PRIMERO** (cotas antes=después, 0 perdidas, Required
intactas — si falla, B falla aunque el score suba) → solo después R1/banco → 100.5.5 estructura
→ 100.5.6 chapa (sin asumir que las reglas de pieza maciza sirven para sheet metal) → SheetPlan.
La adopción del `EnableCompositionAuthority` queda SEPARADA a propósito (no se mezcla con este
experimento; la supresión corre tras `EnableInformedViewSuppression`, flag propio).
**Implementado el 04-08 (tramos 1-3 en HISTORIAL §100ª-ter); A/B en vuelo.**

**Lo siguiente, con el gap nombrado**: 1) ✅ **HECHO (21ª)** — espesor-de-placa modelado con
vistas-por-eje (`AllowedViews`): la Lateral queda protegida POR DATO en cuanto la Frontal cae, y
la composición mínima derivada es la humana (Lateral+Superior); los veredictos llevan destinos
(`→ Superior+Lateral`). Validado en corrida (45/45 idénticos) y en suite (caso 3-bis). 2) ✅
**HECHO (21ª-bis)** — `ProposeReassignments` cota-a-cota por valor + `[Reasignacion]`
observacional; medido: Fijacion 80 Frontal 5→1 con destino, **4 sin asociación = F5
cuantificado** (el candidato: asociación por GEOMETRÍA, ALIGN-A2). 3) ✅ **RE-PRUEBA DE 100.5.3
POSITIVA** (paridad geométrica: B `_104618` vs A′ `_103744` — 20/20 idénticos · gate R1 exacto ·
0 post-resolución) — **`EnableCompositionAuthority` OFF esperando la ORDEN de adopción**; al
adoptar, el ViewAuthorityEngine es el punto único de decisión de la ruta de pieza y 100.5.4
queda demostrado en producción. La elección entre los dos pares válidos (Lateral+Superior vs
Frontal+Superior) sigue siendo PREFERENCIA del delineante → §7/minería, no dato geométrico.

---

## 🏛️ 28ª ENTREGA (2026-08-05) — las TRES rutas bajo contrato y el arranque del SheetPlan

### El estado del PROBLEMA 1 (autoridad fragmentada), cerrado por rutas

| Ruta | Contrato | Cómo |
|---|---|---|
| **Pieza** | ⚡ ADOPTADO (27ª) | 100.5.3 + supresión informada (100.5.4) + R1: el engine es también el ÚLTIMO escritor (`mutations_after_resolution = 0`) |
| **Estructura / conjunto** | ⚡ ADOPTADO (28ª) | 100.5.5: el Perfil INFORMA (`ProfileAllowed`) · la PodaTardia PROPONE y el engine juzga (el criterio POR NIVEL viaja en las señales) |
| **Chapa** | ⚡ **ADOPTADO (28ª tarde, orden del usuario)** | 100.5.6: la clasificación declara el **techo** (`MaxOrthos`: plana 1 · plegada **1** — el gemelo muere como figura) y el **desarrollo GEMELO** entra como `AdditionProposals`; el `if` del ejecutor pasa a ser DATO + juicio explicable |

Con las tres, **las 11 señales del engine tienen productor real** y el mapa de autoridad de la
100.4 queda cerrado: ningún módulo decide composición por su cuenta en ninguna de las tres rutas.
**⇒ ✅ EL PROBLEMA 1 QUEDÓ CERRADO EN LA 28ª** (las tres rutas adoptadas en producción).

> **(Actualización 29ª, 05-08)**: la métrica que certifica este cierre volvió a ser veraz — el
> **hallazgo 4** (`authority_conflict=YES` falso: `Autoridad/Supresion` y `Autoridad` contaban
> como dos dueños) se corrigió en las tres rutas y validó con corrida (`5 YES falsos → 41/41
> no`; ARQUITECTURA §29.3). Y el SheetPlan dio sus dos primeros pasos de ORDEN sin crear decisor
> (fiel al gate de abajo): **S1** (la hoja se decide tras cerrar la composición) y **S1.1** (solo
> se crece si la PEOR vista gana ≥1 paso de hoja — la válvula ruido/información), los dos
> ADOPTADOS con su A/B (ARQUITECTURA §28.1/§29.1 · PLAN_SHEETPLAN).

### 🚦 100.6 — SheetPlan: el GATE DE 6 PREGUNTAS, respondido ANTES de escribir código

| # | Pregunta | Respuesta |
|---|---|---|
| 1 | ¿Qué decisión introduce? | **El tamaño de hoja y el reparto de zonas** como decisión propia, en vez de subproducto de «si las cotas caben» (precondición descubierta en la 97ª) |
| 2 | ¿Quién sería su propietario? | Un `SheetPlan` — la capa que falta entre DimensionPlan y Layout |
| 3 | ¿Quién la toma HOY? | `ChooseSheetSizeAndScale` (elección inicial) **y** el bucle de escalada (`SheetEscalationPlanner` + los peldaños: gemelo de chapa · detalles agresivos · crecer de hoja) |
| 4 | **¿Existe OTRO decisor?** | **SÍ — al menos dos, y con peldaños que se arman entre sí** |
| 5 | ¿Qué evidencia tendría el propietario nuevo? | Hoy, ninguna medida propia: `[SheetPlan]` (99.4) solo declara las zonas DE FACTO de la hoja terminada |
| 6 | ¿Cómo se mediría la sustitución? | No procede todavía |

⇒ **El gate lo dicta: NO se implementa un SheetPlan decisor. Se CONSOLIDA EN OBSERVACIÓN
primero** — exactamente lo que hicieron 100.1/100.4 con la composición antes de tocarla.

**100.6.1 (el paso que sí toca)**: instrumentar la DECISIÓN de hoja como se instrumentó la de
composición — `[HojaPlan] elegida → vueltas → aplicada`, con **el disparador de cada vuelta
atribuido** (¿creció por cotas que no caben? ¿por el gemelo? ¿por detalles?) y el tamaño final
frente al inicial. Observación pura, validada con corrida IDENTICAS. Solo con ese mapa se sabrá
si el tamaño de hoja lo decide UNO o —como sospecha la 97ª— **emerge** de varios.

⭐ **La 28ª ya le entregó su primer caso real**: la deriva del canario demostró que el peldaño del
**gemelo acopla la TABLA (decisión de hoja) con la COMPOSICIÓN (nº de vistas)** — quitar la tabla
cambió el número de vistas de dos planos sin que nadie lo decidiera. Es la mezcla de capas que el
SheetPlan debe romper, y ya tiene su medida.
