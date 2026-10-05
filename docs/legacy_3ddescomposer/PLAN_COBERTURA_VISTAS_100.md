# PLAN — Cobertura 100 % de vistas de plano a partir del modelo 3D

> **Estado: GUÍA DE DISEÑO, NO IMPLEMENTACIÓN** (decisión del usuario, 30ª entrega,
> 2026-08-06): *«no implementaría ahora la capa completa de "100 % de cobertura para
> cualquier figura" — dejaría este diseño como guía y la activaría cuando tengas datos claros
> de qué tipos de piezas adicionales piden más inteligencia de vistas»*.
> Lo vigente HOY es el Paso 1 (§5.2), ⚡ ADOPTADO; los Pasos 2-4 se activan POR DATOS, cada
> uno con su A/B. Este documento fija el vocabulario y el contrato para cuando toquen.

## 1. Objetivo

Definir los datos mínimos a leer del modelo 3D (Inventor) para decidir, de forma determinista
y completa, qué vistas de plano necesita cualquier tipo de pieza (chapa plegada, sólidos,
conjuntos), y cómo conectan con el sistema de resolución de vistas (`ViewAuthorityEngine`).

La semilla ya medida (30ª): *la señal en espacio de MODELO ya existe en producción* — el
`InventorFeatureReader` lee el cuerpo PLEGADO de toda pieza y sus caras cilíndricas llevan
eje+radio+extensión; la cara cilíndrica de un pliegue ES el eje del pliegue en modelo.

## 2. Datos mínimos necesarios (el contrato de entrada)

| Grupo | Dato | Descripción | Estado hoy |
|---|---|---|---|
| Geometría básica | **Tipo** | Sólido · chapa · superficie · ensamblaje | ✅ (`ComponentType` + `TryClassify`) |
| | **B-Rep** | Caras/aristas/vértices con tipo geométrico (plano·cilindro·cono·esfera·toro·NURBS / línea·arco·spline) | 🟡 PARCIAL: `Body3D` solo plano+cilindro; **cónicas y NURBS se OMITEN** (la hipótesis del cuerpo-null de P004) |
| Parámetros clave | **Cilindros** | Eje (vector) · radio · extensión | 🟡 la extensión asume vuelta completa (`área/(2π·r)`) — cara PARCIAL de θ infravalorada ÷(2π/θ) (B3.1) |
| | **Planos** | Normal · punto · área | ✅ |
| | **Espesor** | De la chapa (sheet metal) | ✅ (`SheetMetalPlan.ThicknessMm`) |
| | **BoundingBox** | Envolvente X·Y·Z (orientación dominante) | ✅ (`BoundingAccumulator` aproximado) |
| Semántica de features | **TipoFeature** | Pliegue · rolada · taladro · corte · nervio · pestaña · chaflán · redondeo · patrón | 🟡 taladros/patrones/chaflanes/cajeras/ejes ✅ (motores §3.6b); pliegue/rolada ✅ vía B3; corte/pestaña 🔴 |
| | **BendParams** | Ángulo · radio · eje · longitud de pestaña | 🟡 ángulo ✅ (`FlatBendResults`, espacio de DESARROLLO) · eje en MODELO ✅ (cilindros, B3) · longitud de pestaña 🔴 |
| | **HoleParams** | Eje · Ø · profundidad · pasante/ciego | ✅ (`HoleFeature`) |
| | **Scope** | Qué caras/aristas pertenecen a cada feature | 🔴 (hoy la relación es implícita: por filtros geométricos) |
| Decisión de vistas | **EjesDominantes** | Ejes de pliegues · taladros · simetrías | 🟡 pliegues+taladros ✅ · simetrías 🔴 (la señal `HasSymmetry` existe sin productor 3D) |
| | **AxisToView** | Z⇒Top · Y⇒Front · X⇒Right · `AxisAlignmentCos ≥ 0,94` | ✅ (`HoleViewSelector` + `BendViewSelector`, misma convención) |
| | **Discriminadores** | Pliegue vs punzonado: extensión > 1,5×espesor · cross-check 2 caras/pliegue | ✅ (B3, medidos en corrida) |
| | **CoverageFlags** | Los casos SIN señal legible, declarados explícitamente | ✅ (el resolutor declara: cuerpo-null · todo-punzonado · oblicuos — D7) |
| Metadatos | **Material** · **CustomProps** · **Suppression** · **DocRole** | Contexto para reglas futuras | 🟡 material ✅ · resto 🔴 (sin consumidor hoy) |

## 3. Extracción desde Inventor

**Vía API estándar** (cuando existe): `BRepReader` (recorrer caras/aristas — hoy
`InventorFeatureReader`), `FeatureReader` (colecciones de features — la lección de B1:
`Bend` NO responde a ángulo/radio en el typelib 2027; `FlatBendResults` SÍ), `DocProps`
(material/espesor/props).

**Si la API no expone la semántica** (la vía que B3 validó): `GeoRecognition` — pares de
cilindros opuestos con extensión comparable ⇒ pliegue · cilindros cortos ⇒ punzonado;
`Heuristics` — extensión vs espesor · orientación vs envolvente; `NameHints` — nombres de
features/props como pista; `Preprocess` — pipeline offline que precalcule ejes, clasificación
y flags de cobertura. ⭐ **Regla vigente**: «no responde» ≠ «no existe» — sondear las vías
alternativas y declarar qué responde (INVENTOR_BUGS §Chapa).

## 4. Conexión con el sistema de vistas

- **BendViewInput** (contrato de entrada al resolutor): lista de features por pieza con tipo,
  eje, extensión, espesor, radio, ángulo y flags de cobertura. Hoy: parámetros sueltos de
  `BendViewSelector.Decide(cilindros, espesor, pliegues)`; formalizar el récord cuando el
  Paso 3 añada más tipos.
- **ViewResolver**: evaluar ejes dominantes → `AxisToView` → declarar `Required`. Hoy:
  `HoleViewSelector` (taladros) + `BendViewSelector` (pliegues) — un selector por regla de
  oficio, nunca un decisor monolítico.
- **ViewAuthorityEngine**: resuelve los conflictos (Required vs supresión → rechazo declarado;
  techo rechazando gemelos con la Plegada compuesta). ✅ EN PRODUCCIÓN, casos 13/13-bis.
- **DryRun**: el resolutor corre SIEMPRE en observación (`plegado_required`) y solo el flag
  consume; `plegado_required_decisor` cuenta al decisor en producción. ✅ Patrón establecido —
  **todo selector futuro entra igual**: dry-run primero, A/B después.

## 5. Estrategia incremental (el orden de activación)

| Paso | Qué | Estado | Gate de activación |
|---|---|---|---|
| **1. B3/B4** | Pliegues con la señal actual + gemelo rechazado por techo | ⚡ **ADOPTADO (30ª)**: A/B positiva en Document (P002 +5 · P008 +16 · P018 +6, no tocados +0) | — |
| **2. CoverageMap** | Medir cobertura real: qué piezas quedan sin señal y qué geometrías aparecen | ✅ **CERRADO (30ª tarde, B2b)**: canario 5/7 · Tolva 4/6 · Depósito 2/2 = **11/15 Bent (73 %)**; los 4 huecos = los DOS modos del lector, sin tercer modo. Primera línea base de Tolvas (18 pares) | — |
| **3. FeatureRecognition** | Reconocimiento para los huecos: cónicas · extensión de caras parciales (B3.1) | ⏸️ **IMPLEMENTADO Y MEDIDO (30ª tarde)**: `EnableBendFaceReading` OFF esperando orden — **cobertura 15/15 (100 %)** en la A/B quirúrgica, banco sin rojos nuevos, matiz Virola declarado. Quedan fuera: esferas/toros/NURBS (sin caso medido que los pida) | la orden de adopción |
| **4. Generalization** | Sólidos con ejes dominantes · conjuntos con piezas clave · ⭐ **y la CHAPA PLANA, que este plan no contemplaba** | 🟡 **GATE CUMPLIDO POR PRIMERA VEZ (C2, 30ª)** — ver §7 | ~~necesidad medida en producción~~ ✅ **medida**; falta la precondición de §7 |

## 7. ⭐⭐ LO QUE C2 CAMBIA EN ESTE PLAN (30ª) — y por qué el Paso 4 ya no es «futuro»

**La medida** (PENDIENTES §1.8 C2): cruzados los `OrthoCount` de motor y humano en las **9
chapas con par humano** de Tolva 1000L `_110134`, **el motor va por debajo en las 9, sin excepción** —
**Bent 1,80 vs 3,40** · **Flat 1,00 vs 2,25**.

**Lo que eso le dice a este plan, mitad por mitad:**

- **La mitad BENT: este plan ya hizo lo suyo y no le queda margen.** Los Pasos 1-3 responden
  *QUÉ vista* hace falta y están cerrados con **cobertura 15/15**: toda Bent tiene decisión. El
  déficit que queda (2 contra 3,40) no es de SEÑAL sino de **CUÁNTAS**, y eso es S2/S3 por el
  reparto ya escrito (*B3 = la vista mínima · S2/S3 = cuántos perfiles quiere el delineante*).
  Más reconocimiento geométrico **no** produciría una tercera vista.

- **La mitad FLAT: aquí sí, y el hueco es de este plan.** Verificado en código
  (`PartDrawingBuilder:489`): `var techo = 1` **para las dos clases**, y el techo gobierna
  **solo las `AdditionProposals`**. La Bent llega a 2 porque la **Plegada entra como `Required`**
  y el engine nunca veta un Required. **La Flat no tiene NINGÚN productor de `Required`** ⇒ una
  ortogonal, siempre, **por construcción**. Ninguna cantidad de reconocimiento de pliegues
  arregla eso: una chapa plana no tiene pliegues. Y el corpus contradice ese tope en **4 de 4**.

**El mecanismo ya está definido en §4 y no exige tocar el techo**: un selector nuevo *por regla
de oficio* (nunca un decisor monolítico) que emita `Required` con motivo geométrico, con
**dry-run primero y A/B después**. Precedente en la casa para la regla: la 21ª ya estableció
**«espesor de placa» (proporción ≥4)** como exigencia de vista respaldada por dato — vive en la
matriz de cobertura y **no tiene productor que emita `Required`**. ⚠️ Importante: entrar por la
vía `Required` evita **subir el techo**, que resucitaría el desarrollo GEMELO que la 28ª mató.

~~🔴 **LA PRECONDICIÓN, y hoy es bloqueante**~~ ✅ **EJECUTADA (30ª)**: los **227 humanos
re-extraídos con `OrthoOrientations`** (`--decisiones` sobre el corpus; copia previa en
`backup/decisions_humanas_20260806/`). Y al leerlos apareció **una segunda capa que nadie había
visto** — §8.

## 8. 🔤 EL DEFECTO DE MEDIDA QUE ESCONDÍA LA PRECONDICIÓN (30ª)

**El dato crudo, sobre el CORPUS ENTERO** (215 planos humanos, 630 ortogonales): **el 65 % de las
ortogonales del delineante NO son canónicas** (`Z-` 146 · `X-` 102 · `Y+` 55 · `Z+` 52 · `Y-` 27 ·
`X+` 25, contra 223 canónicas), mientras el **motor sale 100 % canónico** (45 de 45). *El reparto
35/65 salió idéntico en la muestra parcial de 68 planos: no es ruido.* La lectura tentadora —*«el delineante usa vistas que el motor ni sabe
nombrar»*— **es FALSA**, y habría mandado a diseñar un selector de vistas auxiliares que nadie
pide.

**La causa, leída en el código** (`SnapshotReader.OrientationOf`): Inventor solo devuelve
`kFrontViewOrientation`&co. para vistas con orientación **EXPLÍCITA**. Para una vista
**PROYECTADA** —que es exactamente como un delineante hace su 2ª y 3ª ortogonal, arrastrándola de
la base— devuelve `kArbitraryViewOrientation`, y el lector cae al respaldo geométrico: el **eje
dominante de la mirada**. El motor crea CADA ortogonal como vista base con orientación explícita,
así que nunca pasa por ese respaldo. ⇒ **no son dos estilos de dibujo: son dos vocabularios.**

✅ **Reconciliados**: `Core/Drafting/ViewOrientationVocabulary` (nuevo, con tests sobre los datos
reales) baja los dos al **EJE de modelo** con la convención que ya comparten `HoleViewSelector` y
`BendViewSelector` (**Z⇒Top · Y⇒Front · X⇒Right**). ⚠️ **No afirma el SIGNO** (D7): que una
proyectada mire `X+` o `X-` depende del lado al que se arrastró. La unidad comparable es
*cuántos EJES DISTINTOS cubre el plano*. **Observación pura: nadie lo consume** — el juez de
Behaviour no se toca sin su propio gate.

### 8.1 ⭐⭐ C2 RE-MEDIDO EN EJES — el frente se parte en dos

| | recuento (crudo) | **ejes (comparable)** | planos con déficit |
|---|---|---|---|
| **Bent** n=5 | 1,80 vs 3,40 (**+1,60**) | 1,60 vs 2,60 (**+1,00**) | 4 de 5 |
| **Flat** n=4 | 1,00 vs 2,25 (**+1,25**) | 1,00 vs 2,25 (**+1,25**) | **4 de 4** |

- **El déficit de la FLAT sobrevive intacto** — ninguna parte era artefacto de vocabulario. Es el
  frente real de este plan (Paso 4), y su causa está localizada: sin productor de `Required`, el
  techo la deja en una ortogonal **por construcción**.
  ✅ **Y sin la salvedad de la «cota inferior» (31ª)**: re-medido contra la corrida de Tolva del
  código de hoy (`20260807_102244`), **B3.1 no toca ninguna de las 4 Flat** —siguen en
  `Desarrollo`, una sola ortogonal— así que **1,00 vs 2,25 (4 de 4) se sostiene sin asterisco**.
  En la mitad **Bent** sí sube: el motor pasa de 1,80 a **2,00** (Cono 1 y Escudo vibrante ganan
  la Plegada) y el hueco de recuento baja de +1,60 a **+1,40**.
- **El de la BENT se encoge un 37 %**: parte del hueco eran vistas del humano **repetidas sobre
  el mismo eje** (`Front,Front,Right` en Cartela · `Front,Front,Left,Top` en Soporte MVE ·
  `Bottom…Z-` en P008, donde 4 ortogonales son solo 3 ejes). La **Virola** pasa a **2 ejes contra
  2**: coincide con el motor.
- ⚠️ **Roza —pero NO reabre— la muerte del gemelo (28ª)**: el delineante repite EJE, y de ahí no
  se sigue que repita FIGURA (pueden ser Front y Back, o una parcial). El extractor no lo
  distingue. Es medida pendiente, no conclusión.

### 8.2 El siguiente paso concreto, ya sin bloqueos

**Selector de la chapa FLAT**, por el contrato de §4 (selector de oficio → `Required` → dry-run →
A/B), **sin tocar el techo** (subirlo resucitaría el gemelo). La regla candidata tiene precedente
medido en la casa: **«espesor de placa» (proporción ≥4)**, establecida en la 21ª como exigencia de
vista respaldada por dato, viva en la matriz de cobertura y **sin productor que emita `Required`**.
### 8.3 ✅ LA LECTURA PREVIA, HECHA (31ª, 07-08) — la regla sale limpia en 3 de 4

Cruzadas las orientaciones de **motor y humano** en los 4 pares Flat:

| Pieza | Motor | Humano | Eje que AÑADE el humano |
|---|---|---|---|
| Deflector | `Top` (Z) | `Top · Y+` (Z, Y) | **Y** |
| Boca 02 | `Top` (Z) | `Top · Y+` (Z, Y) | **Y** |
| Boca 03 | `Top` (Z) | `Top · Y+` (Z, Y) | **Y** |
| Anclaje Puente Grúa | `Front` (Y) | `X- · Y- · Z+` (X, Y, Z) | X **y** Z |

En 3 de 4, motor y humano COINCIDEN en la vista base (`Top`, la cara de la chapa) y el delineante
añade EXACTAMENTE UNA vista sobre el eje perpendicular (Y). Para una chapa plana vista de cara,
esa vista es **el CANTO**: la que enseña el espesor — la regla **«espesor de placa»** que la 21ª
estableció por dato y que nunca tuvo productor.

⛔ **Y AQUÍ SE PARÓ, porque el dato no llega para escribir la regla.** Con n=3 parecía que la
regla era «mira por el eje perpendicular», pero hay DOS ejes perpendiculares y hay que elegir.
Contrastadas las tres hipótesis razonables contra **19 placas humanas del corpus / 24 vistas
añadidas** (fichas de modelo + `.decisions.json`, sin abrir Inventor):

| hipótesis | aciertos |
|---|---|
| mira por el eje en-plano **CORTO** (enseñar el canto largo) | 14/24 = **58 %** |
| mira por el eje en-plano **LARGO** | 10/24 = **42 %** |
| es **siempre Y** ⇒ no sería oficio sino convención de modelado | 13/24 = **54 %** |

**58/42 es una moneda al aire.** Ninguna regla geométrica sostiene la elección, y el 54 % descarta
también la explicación de convención. ⭐ El par que lo prueba solo: **Boca 02** (194×**992**×5) y
**Boca 03** (681×**194**×5) — en las dos el humano añade `Y`, pero en una la Y es el eje LARGO y
en la otra el CORTO.

### 8.4 🙋 LA DECISIÓN QUE QUEDA PENDIENTE (y es del delineante, no del dato)

**Lo que SÍ está decidido y no se toca**: que a la chapa plana le falta una vista está medido
(4 de 4 con par; 19 placas humanas del corpus llevan cara + al menos otra) y su causa está
localizada (`techo = 1` + sin productor de `Required`).

**Lo que NO se puede decidir con lo que hay**: **CUÁL de los dos cantos**. ⇒ **no se escribe el
selector** — hacerlo sería inventar (D7).

**Sembrado mientras tanto** (observación pura, sin consumidor): `Core/Layout/FlatPlateViewCandidates`
+ tests — reconoce la PLACA por la proporción ≥4 de la 21ª y **declara los dos cantos candidatos
con su extensión, sin elegir**. Así la maquinaria está lista para el día que la elección tenga
criterio.

### 8.5 🙋 EL CRITERIO, FORMULADO POR EL USUARIO (31ª) — no es ruido, es FALTA DE SEÑAL

> *«La envolvente no contiene la razón por la que el delineante elige un canto. Solo te dice
> largo, ancho y espesor. No te dice dónde hay taladros, chaflanes, cajeras, nervios, soldaduras,
> cortes ni zonas funcionales. **El delineante no elige el canto por proporciones: lo elige por
> CONTENIDO** — el canto que contiene información funcional o de fabricación.»*

⇒ **El 58/42 deja de ser un resultado decepcionante y pasa a ser un DIAGNÓSTICO**: no es que las
hipótesis midan mal, es que **se están midiendo sobre la señal equivocada**. Y explica de un
plumazo el par Boca 02 / Boca 03: en las dos el humano añade `Y` con proporciones invertidas
porque **no está eligiendo por proporción**.

**Lo que falta, según ese marco** (y coincide con los 🔴 de §2): reconocimiento de features para
placas (cortes · pestañas · nervios) · el **`Scope`** (qué caras pertenecen a qué feature) ·
**`EjesDominantes`** para features no cilíndricos · y una señal explícita de *«contenido
relevante en ESTE canto»*.

### 8.6 🔎 DOS MATICES QUE ESTRECHAN EL BLOQUEO (verificados en código, 31ª)

**(a) La señal de taladro SÍ existe, y nadie le hace esta pregunta.** `HoleFeature` lleva
**`Axis` y `Position`** (`Core/Features/HoleRecognitionEngine`) y está **en producción**: es lo
que consume `HoleViewSelector`. Un taladro cuyo eje cae **EN el plano de la placa** es
literalmente *un taladro de canto*. Nadie pregunta eso hoy — pero se puede preguntar sin API
nueva. ⇒ **el bloqueo no es total: hay un experimento barato antes de esperar a las features que
no existen.**

**El experimento**: `Core/Layout/FlatPlateEdgeContent` (puro, con tests) localiza la CARA de la
placa —normal de la cara plana de mayor área— y reparte cada taladro en *de cara* (eje ‖ normal)
o **de canto** (eje EN el plano), por eje; los oblicuos se declaran aparte. Traza `[Canto]` en la
ruta de chapa `Flat`, **sin flag: observación pura**, salida idéntica.

### 8.7 ⛔ EL EXPERIMENTO, CORRIDO Y **CERRADO EN NEGATIVO** (Tolva 1000L `20260807_102244` + canario `20260807_104856`)

| Proyecto | Placa | taladros de CARA | canto A | canto B |
|---|---|---|---|---|
| Tolva | Brida 01 | 12 | 0 | 0 |
| Tolva | Brida 02 | 7 | 0 | 0 |
| Tolva | **Deflector** | **0** | 0 | 0 |
| Tolva | Boca 02 | 1 | 0 | 0 |
| Tolva | Boca 03 | 1 | 0 | 0 |
| Tolva | Anclaje Puente Grúa (8 mm, la más gruesa) | 3 | 0 | 0 |
| canario | **P010** | **27** | 0 | 0 |
| canario | P006 | 13 | 0 | 0 |
| canario | P009 | 12 | 0 | 0 |
| canario | P017 | 9 | 0 | 0 |
| canario | P012 | 6 | 0 | 0 |
| canario | P020 | 5 | 0 | 0 |
| canario | P021 · P022 | 3 · 3 | 0 | 0 |
| canario | P013 · P015 | 1 · 1 | 0 | 0 |
| canario | P016 · P019 | 0 · 0 | 0 | 0 |

**CERO taladros de canto en 18 de 18 placas**, en DOS proyectos (Tolva 1000L `20260807_102244` + canario `20260807_104856`).

⭐ **Y el control que impide leerlo como un fallo del lector**: encontró **104 taladros de cara**
repartidos de forma desigual (hasta 27 en un solo plano; 12·7·0·1·1·3 en la Tolva). El lector FUNCIONA — **no hay nada que leer en los
cantos**. La razón es física y se ve al decirla: *a una chapa de 5 mm no se le taladra el canto,
porque no hay material donde hacerlo*. Ni siquiera la de 8 mm.

⇒ **El resultado no es «insuficiente», es ESTRUCTURALMENTE VACÍO para esta clase de pieza.** La
hipótesis de los taladros queda **descartada con medida**, no aparcada. Y el caso que lo cierra
solo: el **Deflector no tiene NINGÚN taladro** y el delineante le añade la vista `Y` igualmente —
ninguna regla basada en taladros puede explicar una elección en una pieza sin taladros.

✅ **Lo que esto CONFIRMA y ESTRECHA del diagnóstico del usuario (§8.5)**: el contenido que
distingue un canto de otro en chapa **no puede ser taladros**. Solo puede estar en lo que hoy
NO se lee — **cortes del contorno · pestañas · rebajes · nervios · preparaciones de soldadura** —
más el **`Scope`** feature→caras. Es decir, los 🔴 de §2 de este plan, ahora con una medida
detrás en vez de una conjetura.

**Qué se conserva**: la traza `[Canto]` y su motor se quedan **como observación** — no cuestan
nada, no cambian la salida y volverán a servir el día que existan esas features (entonces la
misma pregunta se hará sobre ellas, no sobre los taladros).

⚠️ **(b) La sub-pregunta que el criterio de contenido NO cubre, y conviene verla venir**: las
**19 placas humanas llevan cara + al menos otra vista**, pero no todas tendrán contenido en
ningún canto. Si una placa es lisa por los cuatro lados, el criterio de contenido **no da
respuesta** — y el delineante dibuja la segunda vista igualmente. ⇒ probablemente hay **dos
reglas encadenadas**: una que decide *que hace falta un canto* (¿espesor siempre visible?) y otra
que decide *cuál* (contenido). Medir solo la segunda dejaría la primera sin dueño.

## 6. La decisión (30ª, orden del usuario)

**AHORA**: consolidar B3/B4 (hecho: adoptado), estabilizar el pipeline de chapas y medir
cobertura y huecos (Paso 2 con B2b). **DESPUÉS**: la capa semántica general de este documento,
por fases — primero un par de tipos de pieza con necesidad real, luego generalizar. Los
motivos, declarados: complejidad (reconocimiento genérico = más casos límite), superficie de
riesgo (la lectura de modelo afecta a piezas hoy estables) y beneficio inmediato limitado (el
dolor estaba en las Bent, ya resuelto).
