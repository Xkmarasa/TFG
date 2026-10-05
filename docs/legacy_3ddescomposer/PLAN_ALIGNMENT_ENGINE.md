# PLAN — Alignment Engine v2 (reescrito 2026-07-30 tras el veredicto de A0)

> **Origen**: idea del usuario (90ª) · **Reescrito** el 30-07 (93ª-sexies) con la medida de A0 en
> la mano y con la propuesta del segundo analista integrada — **corrigiendo los dos puntos donde
> la medida y la propuesta no coinciden** (§1.2). Referenciado en PENDIENTES §🧠.
> Estado: **A0 CERRADO (medido)** · **A0-bis CERRADO (93ª-septies, veredicto POSITIVO — §1.4)** ·
> **A1 CERRADO Y VALIDADO (93ª-octies — §1.5)** · **A2-A4 rediseñados, sin ejecutar**.
>
> ## 📌 ACTUALIZACIÓN (2026-08-03, cotejo con PENDIENTES §3): sin cambios de ejecución en la era
> 98ª-100ª (el foco fue autoridad de composición), pero **ALIGN-A2 GANÓ PESO**: ahora es
> prerrequisito doble — de **J3** (ManufacturingScore) y de los **requisitos nuevos del
> DimensionPlan** que dejó la revisión visual (radio de arcos internos · ángulos de inclinadas ·
> el flujo «requisito→¿existe?→generar»). **A5 sigue ⏸ APLAZADO** (exige enlace exacto sobre
> corpus humano). Cuando la FASE 100 llegue al DimensionPlan, este plan es el primero en volver.

> ## ✅ §1.5 — A1 HECHO (93ª-octies): la cobertura, generalizada y con certeza declarada
>
> No se construyó nada paralelo: el §5 del `DrawingQualityAnalyzer` ya emparejaba cota↔arista **para
> circulares** desde la 84ª. A1 añadió las tres piezas que faltaban:
>
> | Pieza | Dónde |
> |---|---|
> | Matcher de aristas **RECTAS** con los tres niveles (N1/N2/N3) | `Core/Alignment/AlignmentMatcher` (puro, 5 casos de prueba) |
> | Registro **N1** — la curva que el generador ya conocía al crear la cota | `Inventor/AlignmentRegistry` (por HOJA; no persiste, porque el `TransientKey` no sobrevive a reabrir) |
> | Lectura **N2** por intent (arista directa o vía `DrawingCurve.ModelGeometry`) | `DrawingFeatureExporter` |
>
> **Medido en el canario** (`output\20260730_131919`, banco VERDE y **0 regresiones** — es aditivo):
> **N1=3 · N2=3 · N3=0 · sin enlace 7 ⇒ 46 % de las cotas lineales con enlace EXACTO**. El conjunto
> pasó de `sin enlace 3` a **`N2 3`** al cablear la lectura del intent, tal como A0-bis predijo.
>
> **Lo que la medida deja claro para A2 y para el proyecto**: en piezas el enlace sigue flojo porque
> **la mayoría de sus cotas las crea *Retrieve*, no el motor** — no hay N1 posible para ellas. Acotar
> como el delineante exige **generar nosotros las cotas que faltan** (DELTA-1), no solo enlazar las
> que hay. Dos salvaguardas por si alguien reusa esto: si los recuentos COM↔snapshot no cuadran se
> **descarta el N1 entero** (un «exacto» falso es peor que un hueco), y un **N3 nunca** cuenta como
> exacto.

---

## 1. Lo que la medida dice (y lo que NO dice)

### 1.1 A0 — la medida, eslabón a eslabón

`--align-a0` sobre planos **MANUALES** del delineante (`227_idw`), 30-07:

| Eslabón | Resultado | Lectura |
|---|---|---|
| cota → `GeometryIntent` | **338/338 (100 %)** | la cota SÍ declara a qué se engancha |
| `intent.Geometry` → tipo | **DrawingCurve, 100 %** | y es geometría de VISTA, no un punto suelto |
| `curve.ModelGeometry` | **0** | aquí se rompe la cadena |
| identidad estable (`GetReferenceKey`) | **0** | consecuencia del anterior |

Control aplicado: se repitió **abriendo el modelo referenciado**; sigue dando 0. Detalle en
INVENTOR_BUGS §ALIGN-A0.

### 1.2 ⚠️ Dos correcciones al diagnóstico que circulaba

**(a) `Intent.Geometry` NO es null — es un `DrawingCurve`, el 100 % de las veces.**
La hipótesis original del plan («las cotas manuales sí exponen su intent») **era CORRECTA**. Lo
que falla es el salto SIGUIENTE (curva→modelo). La consecuencia es grande: **el enlace exacto
cota→curva de vista YA EXISTE y no lo estamos usando**. Cualquier diseño basado en «emparejar por
proximidad porque no hay enlace» estaría sustituyendo una señal exacta por una heurística.

**(b) El 0 se midió en el corpus HUMANO, no en los planos que genera el motor.**
Extrapolarlo a todo sería pasarse de la evidencia. Dos hechos lo desaconsejan:
- `curve.ModelGeometry is EdgeProxy` **funciona en producción** hoy, en la sonda de oclusión de
  ensamblajes (`ProbeOccludedOccurrences`). La API no está rota.
- En los planos que genera el motor, la cota se crea con
  `sheet.CreateGeometryIntent(curve, intent)`: **el generador SABE, en el momento de crear, a qué
  curva engancha cada cota**. Ahí no hace falta descubrir nada — basta con no tirar el dato.

**Por qué falla entonces en el corpus humano**: sin aislar. Candidatos: la vista no re-asocia su
modelo al abrirlo por separado, rutas de modelo que no resuelven, o versión de Inventor con la
que se guardaron. **Es una pregunta abierta, no una conclusión.**

### 1.3 Lo que sí es una conclusión firme

- **El delineante NO acota de forma exhaustiva**: 5-9 cotas de media frente a cientos de aristas.
  Cualquier diseño que asuma «una cota por arista relevante» parte de un supuesto falso.
- **La posición en papel NO identifica una arista**: dos cotas de 100 mm en vistas distintas
  pueden ser la misma arista o dos. La proximidad es una PISTA, nunca una identidad.
- ✅ `CurveInfo.EdgeKey` **SÍ se puebla y SÍ se consume** — el plan anterior tenía razón.
  `SnapshotReader.ReadCurves` hace `curve.ModelGeometry as Edge` → `edge.TransientKey`, y lo
  consumen 5 sitios (`DetailAnchorResolver`, `DetailClusterPlanner`, `DetailDimensionMigrator`,
  `DrawingQualityAnalyzer`).
  *(Corrección de la primera versión de este documento, 30-07: afirmé lo contrario a partir de un
  grep sensible a mayúsculas que no vio la variable local `edgeKey`. El dato bueno es este.)*

### 1.4 A0-bis — MEDIDO (93ª-septies): en NUESTROS planos el puente SÍ existe

`--align-a0` sobre una corrida GENERADA (`output\20260730_101244`, 6 planos). Detalle:
INVENTOR_BUGS §ALIGN-A0bis.

| Tipo de plano generado | cotas | llegan al MODELO | clave estable |
|---|---|---|---|
| Conjunto acotado (`_Conjunto_Acotado`, `E01_Acotado`) | 41 | **41 (100 %)** | 0 |
| Pieza (`P010`, `P009`) | 28 | **9 (32 %)** | 0 |
| **TOTAL** | **69** | **50 (72 %)** | **0** |

`ModelGeometry` devuelve `Edge` y `Face` reales. **La hipótesis (b) de §1.2 queda confirmada con
medida**: el 0/338 era del corpus humano, no de la API ni de nuestro flujo.

**Lo que esto decide, y es el propósito del paso:**

| Ámbito | Nivel de certeza que manda | Por qué |
|---|---|---|
| Conjuntos que generamos | **N2 (exacto por intent)** | 100 % del puente ya resuelto — no hay que construir nada |
| Piezas que generamos | **N1 (registrar al crear)** | los intents de las cotas de *Retrieve Dimensions* traen `Geometry` **null** (medido: el conjunto de tipos sale vacío, no es «otro tipo») |
| Corpus HUMANO | **N3 (proximidad), y declarado como tal** | ahí el puente no existe; A5 sigue aplazado |

**Y un límite que no se compra por esta vía**: la identidad ESTABLE sigue en **0 de 50** —
`GetReferenceKey` sobre el proxy `Edge`/`Face` no da clave persistible. Dentro de la sesión el
`TransientKey` (ya en uso desde la 84ª) basta para A1; **entre sesiones no hay identidad**, y ese
es un problema aparte que A2 debe declarar en vez de dar por resuelto.

---

### 1.4 ⭐ Buena parte de ALIGN v2 YA ESTÁ EN PRODUCCIÓN (hallazgo de la revisión)

`DrawingQualityAnalyzer` §5 «Cobertura» lleva desde la 84ª haciendo **exactamente** lo que la
propuesta de ALIGN v2 planteaba como nuevo:

- recorre las curvas YA dibujadas de cada vista (las mismas que ve un delineador),
- construye `dimensionedKeys` (aristas CON cota) y `visibleCircularEdges` (aristas visibles),
- y avisa de las circulares **sin cota**.

Y resolvió el mismo problema con **las mismas dos vías** que proponía el rediseño:
1. **por IDENTIDAD** — `intent.Geometry is Edge` → `TransientKey` (el N2 de §3);
2. **por VALOR de radio** como respaldo — «una cota R/⌀ cubre todas las aristas de ese radio»,
   con su límite ASUMIDO y documentado (no distingue dos agujeros iguales donde solo uno la tiene).

Está medido desde 2026-07-06 (miniproyecto CoverageDiag) que en cotas RECUPERADAS
`Intent.Geometry` da null y por eso hizo falta la vía (2).

**Consecuencia para este plan**: ALIGN v2 NO empieza de cero ni debe construir un emparejador
paralelo. Lo que falta es **generalizar** lo que ya funciona:

| Ya existe | Falta |
|---|---|
| cobertura de aristas CIRCULARES (radios/⌀) | aristas RECTAS (lineales) — el límite declarado del QA |
| respaldo por valor de radio | respaldo por valor para lineales |
| aviso «arista sin cota» en el QA | el enlace explícito en `informe_decisiones` (explicabilidad) |
| uso interno del QA | exponerlo a CRIT-D y a J2 |

## 2. Qué es ALIGN v2 (y qué no)

**Misión**: responder «¿a qué entidad corresponde este elemento del plano?» **allí donde la señal
lo permita**, y DECLARAR dónde no. No es un motor de generación ni de predicción.

| ALIGN v2 SÍ hace | ALIGN v2 NO hace | Quién lo hace |
|---|---|---|
| Explicar por qué una cota está donde está | Predecir qué se acotará | V-recetas / PKE |
| Diagnosticar aristas sin cota | Corregir la posición de una cota | el optimizador |
| Alimentar el porqué de CRIT-D | Aprender el criterio | el minado estratificado |
| Dar al QA la regla «cota sin referencia» | Generar planos | el generador |

**Doctrina que se conserva del plan original**: el activo son los **pares `.ipt`↔`.idw`**, y el
cuello de botella es el pipeline de extracción, no conseguir más planos.

---

## 3. El diseño, en TRES niveles de certeza

La clave del rediseño: no hay UNA correspondencia, hay tres, con garantías distintas — y cada
consumidor debe saber cuál está usando.

| Nivel | Enlace | Garantía | Disponibilidad |
|---|---|---|---|
| **N1 — EXACTO por construcción** | el generador registra la curva al crear la cota | **certeza total** | solo planos del motor |
| **N2 — EXACTO por intent** | `dim.Intent.Geometry` → `DrawingCurve` → (si resuelve) `ModelGeometry` → `EdgeKey` | certeza si `ModelGeometry` resuelve | motor ✅ · humano ⚠️ 0 medido |
| **N3 — PROBABLE por proximidad** | curva más cercana compatible en tipo y valor | **hipótesis, nunca identidad** | siempre |

**Regla innegociable**: cada alineamiento viaja con su NIVEL. Un N3 jamás se presenta como un
hecho; es «candidata», y quien lo consuma debe poder distinguirlo. Es la misma disciplina que el
resto de la casa (null ≠ 0; hipótesis ≠ medida).

---

## 4. Fases (revisadas)

### A0 ✅ CERRADO — la medida está hecha (§1.1)

### A0-bis ⭐ NUEVO y BARATO — ¿funciona N2 en NUESTROS planos? (½ día)
Correr `--align-a0` sobre una corrida **generada** (p. ej. `output\20260730_094107`). Decide si
el corpus humano es un caso especial o si la cadena está rota en general.
- **Si funciona**: N2 es viable para todo lo que el motor produce → ALIGN v2 nace con enlace
  exacto y la proximidad queda como respaldo marginal.
- **Si no funciona**: N1 pasa a ser la vía principal y el corpus humano se queda en N3.

**Es la pieza que decide el diseño, cuesta media jornada y no se puede saltar** (la lección de A0:
medir antes de construir).

### A1 — GENERALIZAR la cobertura que ya existe (1 día)
No se construye nada paralelo: se amplía `DrawingQualityAnalyzer` §5.
- **Aristas RECTAS**, hoy fuera («no cubre longitud general ausente… límite conocido»): mismo
  patrón que las circulares (identidad + respaldo por valor).
- **Registrar el enlace N1**: el generador ya llama a `CreateGeometryIntent(curve, intent)` —
  basta con no tirar ese dato y volcarlo al `.quality.json`.
- **Criterio**: la cobertura deja de ser solo circular; cada cota lleva su nivel (N1/N2/N3).

> ✅ **A1 CERRADO (93ª-octies)** y con una **corrección de la 94ª que conviene leer antes de A2**:
> la atribución cota→vista NO puede ir por la caja del **TEXTO** (el optimizador lo saca fuera de la
> vista de forma **legítima**), sino por el **ANCLA** — `InventorDimensions.AnchorPoints` =
> `IntentX.PointOnSheet`, que está sobre la geometría dibujada y por tanto cae dentro de su vista
> siempre. De paso se unificaron las **dos** formas de leer anclajes que había (`SnapshotReader`
> delega ahora en el helper). Medido: la señal falsa «cotas sin vista» pasó de **7-8 por plano a 0-1**.
> Es más barato además: 1-2 lecturas COM por cota en vez de una caja de texto por cota **y por vista**.
> ⇒ **A2 debe usar el ancla, no el texto**, y su nivel N3 (proximidad) tiene que declarar contra qué
> mide. Evidencia: PLAN_EJECUCION_94 §PASO 1 · ARQUITECTURA §21.

### A2 — `Core/Alignment/AlignmentMatcher` (puro, 2 días)
```csharp
// Enlace de UNA cota, con su nivel de certeza declarado
AlignmentLink Match(DimensionInfo dim, ViewInfo view, IReadOnlyList<CurveInfo> curves);
// Cobertura de una vista: qué está acotado y qué no
AlignmentReport AnalyzeView(ViewInfo view, IReadOnlyList<DimensionInfo> dims,
                            IReadOnlyList<CurveInfo> curves);
```
- N1/N2 si el enlace viene dado; N3 (proximidad **filtrada por tipo**: lineal→recta, radial→arco,
  angular→dos rectas) solo como respaldo, y marcado como tal.
- `AlignmentReport` incluye **aristas sin cota**, con el aviso explícito de que la mayoría lo
  estarán (§1.3): el dato útil no es «cuántas», es **cuáles y de qué feature**.
- **Criterio de aceptación**: sobre un plano del motor, N1+N2 cubren ≥80 % de las cotas. Si hay
  que apoyarse en N3 para llegar, se declara y NO se cuenta como cobertura exacta.

### A3 — Consumo en QA y explicabilidad (1 día)
- `informe_decisiones`: «la cota X acota la arista Y (nivel N2)».
- Estadística `aristas_sin_cota_pct` — **informativa**, jamás gate: el delineante no acota todo.
- Regla `cota-sin-referencia` (candidata a normativa ISO 129) **solo con enlace N1/N2**: con N3 no
  se acusa a nadie a partir de una hipótesis.

### A4 — Alimentar CRIT-D (½ día)
El delta DELTA-1 («el motor acota de menos») deja de ser un recuento y pasa a decir **qué
features quedaron sin cota** en el motor y sí las tiene el humano.

### A5 — Consumo en generación ⏸ APLAZADO
Guiar la acotación por precedentes alineados exige N1/N2 sobre el corpus HUMANO, que hoy es
justo lo que no tenemos. **No se planifica hasta que A0-bis diga algo distinto.**

---

## 5. Qué cambia respecto al plan anterior

| Antes | Ahora | Por qué |
|---|---|---|
| A0 «¿existe Intent.Geometry?» | ✅ Sí (100 %) — se rompe en el salto siguiente | medido |
| «`EdgeKey` ya viaja en el snapshot» | Falso: el campo existe y nadie lo puebla | verificado |
| Un solo tipo de correspondencia | **Tres niveles con su garantía declarada** | la certeza no es uniforme |
| A1 = ampliar el lector COM | A1 = **registrar lo que el generador ya sabe** | más barato y exacto |
| Consumo en generación en A4 | **Aplazado a A5** | depende de una señal que hoy falta |
| Objetivo: correspondencia total | Objetivo: **diagnóstico y explicabilidad** | el resto lo cubren otros motores |

## 6. Qué NO se hace

- Sustituir un enlace exacto por proximidad «porque es más fácil» (§1.2a).
- Extrapolar el 0 del corpus humano a los planos del motor sin medirlo (§1.2b, A0-bis).
- Aprender montaje del `.iam` (Fase II).
- Construir A2 antes de A0-bis (la lección de A0: medir antes de diseñar).
