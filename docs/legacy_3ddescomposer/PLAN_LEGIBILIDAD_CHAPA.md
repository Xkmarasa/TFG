# PLAN — LEGIBILIDAD DEL PLANO DE CHAPA (planos «llenos de líneas»)

> **Origen**: análisis externo aportado por el usuario (2026-07-31) sobre un plano de chapa ilegible.

> ## 🔄 ACTUALIZACIÓN 30ª (2026-08-06) — el frente de chapa se ha movido entero
> · **B1→B4 CERRADO Y ADOPTADO**: `EnableBendRequiredViews` + `EnableBendFaceReading` ⇒ la
>   cadena de plegado va de punta a punta (señal en MODELO → resolutor → `Required` → engine →
>   vista acotable) con **cobertura 15/15 Bent**. La Bent ya no tiene UNA sola ortogonal acotable.
> · ⭐⭐ **Y el hueco que queda está MEDIDO (C2)**: en las **9 chapas con par humano** de
>   Tolva 1000L `_110134` **el motor va por debajo en las 9** — **Bent 1,80 vs 3,40** ortogonales ·
>   **Flat 1,00 vs 2,25**. ⇒ el problema de la chapa **ya no es legibilidad de un plano lleno de
>   líneas: es que faltan VISTAS**, y en la plana es estructural (`techo = 1`, sin productor de
>   `Required`). Frente y mecanismo: **PLAN_COBERTURA_VISTAS_100 §7**.
> · Lo de abajo (L1/L2) sigue vigente tal cual; solo cambia el contexto en que se lee.
>
> ## 📌 ESTADO (2026-08-03, cotejo con PENDIENTES)
> ✅ **L2 HECHO** (94ª): DXF del DESARROLLO para la máquina de corte (`--exportar-dxf`) — y con él
> la discusión «ocultar o no el desarrollo» dejó de ser urgente (el taller tiene su fichero).
> ⏳ **L1 en BAJA prioridad** (confirmada por la revisión visual: «no esconder el desarrollo»).
> ⭐ Lo nuevo de la era 98ª-100ª que TOCA a chapa: P010 (chapa) es el canario de
> presión/detalle/representación (P1.b positivo sin adopción) · la **tabla de pieza está
> desactivada** (experimental — P010 94→75 al liberar su franja) · la traza `[Composicion]` de la
> 100.4 midió chapa como **la ruta LIMPIA** (1 mutación en 18: el gemelo por saturación de P008).
> Reglas nuevas de chapa: CONGELADAS por la 17ª hasta cerrar la autoridad de composición.
> **(Actualización 29ª, 05-08)**: la autoridad de composición de chapa quedó CERRADA — 100.5.6
> ADOPTADA (chapa al contrato del `ViewAuthorityEngine`, techo por clasificación, el gemelo muerto
> como figura) y el frente vigente de chapa es **B1-B4 (PENDIENTES §1.7-bis)**: criterio de vistas
> para chapa PLEGADA (Required por eje de plegado — B3 con la observación ya leída, ARQUITECTURA
> §29.2). L1 de este plan queda subordinado a ese frente (la composición de chapa ya tiene dueño).
>
> ⚠️ **Dos avisos de honestidad antes de empezar**:
> 1. **No he visto la imagen.** El diagnóstico del plano concreto no está verificado por mí; lo que sí
>    he verificado es cada afirmación técnica del análisis contra el árbol, una a una (tabla §1).
> 2. **Más de la mitad de lo propuesto YA ESTÁ HECHO**, y una parte **contradice lo ya medido**. Este
>    plan conserva lo que la evidencia sostiene y descarta lo demás **con su número**, que es la
>    disciplina de la casa.

---

## §1 — VERIFICACIÓN del análisis externo, afirmación por afirmación

| Afirmación del análisis | Estado REAL medido | Veredicto |
|---|---|---|
| «`DimensionLayoutOptimizer` decide dónde van las cotas vía `DimensionOverlapCost` / `LineCrossingCost`» | Existen y actúan (**7** y **9** referencias de producción) | ✅ **correcta** |
| «`QualityDiagnosisEngine` / `QualityActionAdvisor` detectan la saturación» | Existen (**3** y **4** refs) | ✅ **correcta** |
| «`RedundancyResolutionPlanner` debe estar SIEMPRE activo» | Existe (4 refs) **y su flag `EnableRedundancyPruning` ya está en `true`** — y no solo avisa: **BORRA** el eslabón derivable (ISO 129) | ⚠️ **YA HECHO** |
| «Activar `DimensionBudgetPlanner` con límite agresivo (110)» | `DimensionBudgetLimit = 120` **ya activo** desde PERF-2, con A/B: el Inkjet pasó de morir a terminar en 3h30 con score idéntico | ⚠️ **YA HECHO** — y ver §2, el endurecimiento está **contraindicado** |
| «Activar `SheetEscalationPlanner` / saltos de densidad» | `EnableDensitySheetJump = true` y PERF-4 adoptado con A/B (2 saltos en el Inkjet, 0 en el canario) | ⚠️ **YA HECHO** |
| «`EnableQaActionLoop` haría que el sistema rehiciera el layout» | `= true` desde la **79ª** | ⚠️ **YA HECHO** |
| «El problema de rendimiento de `cartridge seat.ipt` (19 min) es peligroso» | Corregido: 25 → **16,4 min** con PERF-2, y el Inkjet completo termina (117 planos, 3h30) | ⚠️ **YA RESUELTO** |
| «`DimensionSchemePlanner` es el salvavidas: datum + esquema cadena/base» | **Existe** y lo consume `ProfessionalDimensioningEngine` — pero éste tiene solo **2** referencias de producción y `DatumSelectionEngine` **una sola llamada** desde el builder | 🟡 **existe, cableado FINO** — coincide con el hallazgo **F-06** de la auditoría |
| «Falta una `SimplificationEngine` que oculte líneas de plegado» | **NO EXISTE** (0 referencias) | ⭐ **propuesta NUEVA y válida** |
| «El desarrollo (flat pattern) es la vista principal y es una pesadilla visual» | **CONFIRMADO en el código**, literalmente: *«el desarrollo (flat pattern) es SIEMPRE la…»* (`SheetMetalDrawingBuilder.cs:25`) | ⭐ **correcta y verificable** |
| «El desarrollo debería ir a DXF, no a PDF» | Solo existe `--exportar-pdf`. **No hay exportador DXF** | ⭐ **propuesta NUEVA y válida** |

### ⭐ La convergencia que da valor a este plan

El análisis externo llegó, **mirando la salida**, al mismo subsistema que la auditoría de la 94ª señaló
**mirando el código**: `SheetMetalDrawingBuilder` (370 líneas) tiene **0 referencias al `DocumentPlan`
y 0 al perfil** (AUDIT_12 §**F-02**). Es decir: **la ruta de chapa no tiene plan documental que la
gobierne**, y por eso planta el desarrollo como vista principal sin que nadie decida si eso es lo que
el plano necesita. Dos caminos independientes apuntando al mismo sitio es la mejor señal que hay de que
el sitio es el correcto.

---

## §2 — ⛔ LO QUE NO SE HACE, Y POR QUÉ (con su medida)

**«Endurecer el presupuesto de cotas a 110 por hoja»** — **contraindicado por medida directa**:

| A/B | Score | Behaviour |
|---|---|---|
| `EnableRecipeBudget` (techo de cotas por receta, 93ª-septies) | 96,0 → 96,2 (neutro) | **83 → 80** (Document 77→**71**) |

El motor **ya acota DE MENOS** que el delineante (**3,5 cotas frente a 8,3**). Un techo más agresivo no
limpia el plano: lo **aleja** más del oficio. La mediana del estrato es un **OBJETIVO, no un techo**.
Y lo mismo salió al quitar VISTAS (E9: score **subió** a 96,45 y el Behaviour cayó a 76).

⚠️ **Regla que gobierna este plan entero**: **quitar información SUBE el score y ALEJA del delineante.**
Ya ha desmentido dos planes razonables. Cualquier propuesta de este documento que PODE algo tiene que
justificar por qué no cae en el mismo sitio.

⭐ **Y hay un dato nuevo que lo hace automático**: desde **R1** (94ª) el **gate de comportamiento** está
activo. Si alguien hubiera implementado el «presupuesto agresivo a 110», el gate lo habría **rechazado
solo** (`exit 3`), sin depender de que un humano leyera el Behaviour. Esta propuesta externa es, de
hecho, **el primer caso real que R1 habría cazado**.

---

## §3 — EL PLAN (lo que sí queda en pie, priorizado)

### L1 ⭐⭐⭐ — La ruta de CHAPA, gobernada por el `DocumentPlan` *(es R2 de la auditoría, aplicado a chapa)*

**El problema, en una frase**: hoy `SheetMetalDrawingBuilder` decide **solo**, sin plan documental y sin
perfil, y su decisión fija es *«el desarrollo es SIEMPRE la vista principal»*.

**Qué se hace**: extender `DocumentPlanner.Plan` a la ruta de chapa, de modo que la composición
(principal plegada vs desarrollo, secundarias, detalles) sea una **decisión documental** y no una
constante del ejecutor. La pregunta que el plan debe responder es la del análisis externo, y es buena:
*«¿el operario necesita el desarrollo en el plano impreso, o le basta el contorno y los taladros?»*.

**Criterio de aceptación**: eje **Document** del Behaviour de las piezas de chapa **sube** · banco
**verde** · **gate R1 en verde** (no-regresión de Document y Layout). Si el desarrollo deja de ser la
principal, hay que comprobar que el corte por láser sigue teniendo su fuente (→ **L2**).

**Riesgo**: alto. La chapa es un tercio del corpus. **Una tanda propia, con su A/B.**

### ✅ L2 — HECHO Y VALIDADO (94ª, 31-07)

**Verbo `--exportar-dxf <carpeta | fichero.ipt> [--max N] [--salida <carpeta>]`** +
`DrawingExporter.ExportFlatPatternToDxf`. **Sale del FLAT PATTERN del modelo, no del `.idw`**: un plano
traducido arrastra cajetín, cotas y marco, que la cortadora no sabe leer. Formato
`FLAT PATTERN DXF?AcadVersion=2000&OuterProfileLayer=IV_OUTER_PROFILE`.

**Validado con 5 piezas de chapa REALES** (`10-300 Escalera\02 Despiece`) y **por contenido, no por
exit code** —que es la trampa nº1 de esta casa—:

| Pieza | Entidades | En `IV_OUTER_PROFILE` |
|---|---|---|
| `12997-10-219_03 Peldaño escalera` | 10 | 4 |
| `12997-10-219_06 Placa 1 freno` | 9 | 8 |
| `12997-10-300_03 Suelo 2` | 30 | 21 |
| `12997-10-300_04 Suelo 3` | 39 | 27 |
| `12997-10-300_05 Rodapié 1` | 20 | 9 |

Cabecera DXF válida · **AC1015** (AutoCAD 2000) · capas nativas del desarrollo `IV_OUTER_PROFILE`,
`IV_BEND`, `IV_BEND_DOWN`, `IV_TANGENT` ⇒ es el desarrollo, no una traducción del plano.
**Todas llevan contorno exterior**, que es lo único que la máquina necesita de verdad.

⭐ **Control que no había que olvidar**: `Unfold()` MODIFICA el documento, así que el exportador cierra
con `Close(true)` (sin guardar). **Verificado**: los `.ipt` de origen conservan su fecha original
(03/07/2026) tras la exportación — el modelo del usuario queda intacto.

**Recuento honesto**: «no ser chapa» se cuenta **aparte** de los fallos (5 de 6, 1 no era chapa,
0 fallos). Y el exit solo es 2 si había chapas y **ninguna** salió: si no hay chapas, no hay nada que
fallar. **Aditivo puro**: no toca ningún plano ⇒ CI **TODO OK** sin A/B, como estaba previsto.

<details><summary>Diseño original de L2 (histórico)</summary>

### L2 ⭐⭐ — Exportador **DXF** del desarrollo (el que de verdad necesita la máquina)

**Por qué es la pieza que desbloquea L1**: mover el desarrollo fuera de la vista principal solo es
aceptable si su información **no se pierde**. El DXF es el formato que consume la máquina de corte; el
PDF nunca lo fue.

**Qué se hace**: verbo `--exportar-dxf`, hermano de `--exportar-pdf` (que ya existe y cuyo
`DrawingExporter` ya está completo). Alcance: el desarrollo de cada pieza de chapa.

**Criterio**: un DXF por pieza de chapa, abierto y verificado en al menos 3 piezas reales. **No cambia
ningún plano** ⇒ es aditivo puro y **no necesita A/B**: es la pieza más barata y la primera a hacer.

</details>

### L3 ⭐ — `SimplificationEngine`: ocultar la geometría interna que no aporta

**Qué se hace**: motor de Core (puro, testeable) que decide qué capas de geometría se muestran —líneas
de plegado, aristas internas— según el propósito del plano. **Decide en Core, ejecuta la capa COM.**

⚠️ **Aquí es donde más hay que vigilar la regla de §2**: ocultar es quitar. Va con **flag OFF**, su A/B
y el **gate R1**. Criterio: el eje **Layout** del Behaviour **sube** (menos maraña) **sin** que baje
Document. Si sale ambiguo: **queda OFF con los números en la mesa.**

### L4 — Cerrar el cableado fino del `DimensionSchemePlanner` *(= F-06 / PASO 3, ya en la cola)*

El análisis acierta al señalarlo: el esquema de acotación (datum + cadena/base) **existe** y está
**flojamente conectado** (`DatumSelectionEngine`: una sola llamada desde el builder). No se duplica
aquí: es el **PASO 3 del PLAN_EJECUCION_94** y el hallazgo **F-06** de la auditoría. Este plan solo
registra que un segundo analista, por su cuenta, llegó a la misma conclusión.

---

## §4 — ORDEN Y PROTOCOLO

```
L2 (DXF, aditivo, sin A/B)  ──►  L1 (chapa con DocumentPlan, tanda propia)  ──►  L3 (simplificación)
                                          │
                                          └── L4 vive en el PASO 3 del plan 94, no aquí
```

**Protocolo de cada A/B** (el de la casa, más el gate nuevo):
```
A = referencia vigente   ·   B = misma entrada + el cambio
Jueces: --banco · --validacion · Behaviour (--comparar-decisiones) · --similitud · tiempos
        + GATE R1: Behaviour.Document y .Layout como NO-REGRESIÓN (exit 3)
Adoptar solo si: el banco no regresa Y el eje objetivo mejora Y R1 pasa
Si sale ambigua: queda OFF con los números en la mesa
```

⚠️ **Precondición de medida**: para que el Behaviour de una corrida nueva se pueda calcular hace falta
`--decisiones <carpeta>` **antes** de `--comparar-decisiones` (pasada COM aparte). Sin eso el comparador
dice «0 generado(s)» y sale exit 2, que **parece avería y es un paso que falta**.

⚠️ **Y el canario no vale aquí**: `14142-9077-301` no tiene receta de familia, así que cualquier prueba
que dependa de recetas sale «idéntica» **por inacción**. Estas A/B van en proyectos con chapa real.

---

## §5 — LO QUE ESTE PLAN NO PUEDE AFIRMAR

- **No he visto la imagen**: el diagnóstico del plano concreto no está verificado. Antes de L1 conviene
  **identificar el plano** y medir su `separacion_min_mm`, `solapes_texto`, `cruces_leader_aprox` y su
  eje Layout — para saber si el problema es composición (L1) o densidad (que es otro frente, el PASO 2
  del plan 94: proximidad excesiva, hoy **sin métrica**).
- **No está medido** cuántas cotas redundantes sobreviven hoy: `EnableRedundancyPruning` ya poda, y el
  análisis supone que no. Antes de tocar nada por ahí: **contar** lo que poda (`LastRedundantPrunedCount`
  ya existe) en 2-3 planos densos.
