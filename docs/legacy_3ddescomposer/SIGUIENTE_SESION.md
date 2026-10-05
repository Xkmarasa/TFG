# SIGUIENTE_SESION.md — Handoff vigente

> # ⏩ PUNTO DE ENTRADA (próxima sesión): **🙋 EL CUELLO DE BOTELLA YA NO ES CÓDIGO — SON PLANOS HUMANOS.** Tres frentes distintos se pararon hoy en el MISMO sitio: el juez que decide (`Document`) no puede ver el cambio porque el plano tocado no tiene par humano.

## 🔴🔴 LO QUE HACE FALTA PARA SEGUIR — planos humanos, por tipo y por frente

**El patrón, medido tres veces en dos días**: S0 con `Placa Riostra` · el **techo 1** con P010 ·
y el riesgo que acecha a la A/B del Ø. En los tres, el mecanismo se pudo implementar y medir en
score… y **el eje que decide, `Document`, estaba ciego**, porque solo se puede juzgar contra un
plano del delineante. **El canario tiene 25 planos y solo 10 con par humano.**

| Frente parado | Qué plano humano hace falta | Por qué ese y no otro |
|---|---|---|
| **Techo 1** (deuda de la 28ª, medida pero no cerrable) | **CHAPA PLANA SATURADA** con su `.idw` humano | Con techo 2 el gemelo vuelve **solo en `Flat`**, y el único sujeto saturado del canario (**P010**) **no tiene par**. Sin un plano humano de plana saturada, la A/B es inmedible por diseño |
| **A/B de la atribución del Ø** (§0.4, por fin posible) | **PIEZA MECANIZADA (NO chapa)** con **taladros** y par humano | `ArbitrationRequiredView` **solo existe si `sheetMetal == null`** ⇒ los 4 pares de chapa del canario (P002·P004·P008·P011) **no sirven**. Hacen falta piezas de fabricación con Ø |
| **C2 / déficit de vistas en chapa** | **MÁS CHAPA `Bent` Y `Flat` con par**, de proyectos DISTINTOS | Los 9 pares actuales salen **todos de la Tolva 1000L**; el Depósito aportó **0**. n=9 de UN proyecto no distingue oficio de costumbre de ese conjunto |
| **Chapa plana — qué canto** | 🙋 **Tu respuesta de oficio** (§7), o placas humanas con contenido en un canto | Las 3 hipótesis de envolvente dan 58/42/54 — moneda al aire — y los taladros salieron **0 de canto en 22 piezas**. El dato actual **no puede** decidirlo |

⭐ **Y una petición concreta que desbloquea dos frentes a la vez**: si el corpus puede crecer con
**una tolva o depósito COMPLETO** (chapa plana y plegada + alguna pieza mecanizada con taladros),
se cubren el techo, C2 y la A/B del Ø de una vez.
⚠️ Y al añadirlos, **extraer sus decisiones** (`--decisiones`): los 227 ya están re-extraídos con
orientaciones, pero un plano nuevo sin extraer es invisible para el juez.

## ✅ LO QUE CERRÓ LA 31ª (todo pusheado, `origin/main` limpio)

| Frente | Estado |
|---|---|
| **S3** | ⚡ **CERRADO ENTERO**: v1 refutado por su A/B · **v2 ADOPTADO** (`EnableGrowthJumpsWhenNoRelief`) ⇒ **ONCE flags**. Mismo destino, una vuelta menos |
| **Limpieza** | ⚰️ `EnableHoleViewSelection` borrado (inerte = trampa de medida) · 🧹 planificador y estructuras virtuales · CI que elegía corrida de otro proyecto · `0_b31_*` |
| **Techo 1** | ⚗️ **MEDIDO** — y el marco de la 28ª desmontado: desde B3 no mata al gemelo en la plegada, solo en la plana. **Queda en 1**, sin cerrar por falta de par humano |
| **Señal de taladros en chapa** | ✅ **No falta: sería INERTE** (22 piezas, 0 taladros de canto, ~109 de cara) |

## 🎯 SIGUIENTE, EN ORDEN (cuando haya con qué medir)

1. **A/B de la atribución del Ø** — la limpieza la dejó posible por primera vez
   (`EnableHoleDiameterViewAttribution`, OFF). **Antes de correrla, dos pasos baratos**:
   (a) la pregunta de oficio sobre las **49 cotas de Ø con `ViewIndex` mapeable** —*¿pone el
   delineante el Ø en la vista redonda?*— y (b) **la comprobación de cobertura** de la tabla de
   arriba. Si (b) sale vacía, **no se corre**.
2. **S4** — mapa `[HojaPlan]` en el tercer proyecto. Observación pura, no necesita pares.
3. **Chapa plana** — bloqueada por decisión de oficio. No tocar código.
4. Menores: **P1.b** (A/B pendiente) · re-medir C2 con corrida post-B3.1 de más proyectos.

## 📐 LAS REGLAS DE MÉTODO QUE DEJA LA 31ª

- ⭐⭐ **Separar la SEÑAL de la ACCIÓN antes de descartar un hallazgo.** «La escalada no converge»
  dio negativo (v1, parar) y positivo (v2, saltar). La señal era buena desde el principio.
- ⭐ **Una decisión puede sobrevivir a su justificación.** El techo 1 se defendía por la plegada;
  desde B3 se sostiene por la plana. Quien lea las actas de la 28ª razonará sobre una premisa
  caducada.
- ⭐ **Antes de implementar la señal que falta, preguntar si HARÍA algo.** Costó 7 planos y evitó
  un frente entero.
- ⭐ **Cuando una lectura agrupa casos bajo un mismo mensaje, sospechar del MENSAJE.** Los logs no
  distinguían «rolada» de «oblicua»; los planos sí.
- ⭐ **Un experimento necesita su CONTROL.** Los 104 taladros de cara son lo que impide leer el
  «0 en cantos» como un fallo del lector.

<details><summary>Punto de entrada anterior (31ª mañana — el selector de la chapa Flat; ejecutado)</summary>

> # ⏩ PUNTO DE ENTRADA (próxima sesión): **🙋 EL SELECTOR DE LA CHAPA FLAT** — es el único frente con causa localizada, gate cumplido y precondición ya desbloqueada. Detrás: **S3-v2 (saltar, no parar)**.

## 📸 LA FOTO DE 30 SEGUNDOS (cierre 06-08, 30ª entrega COMPLETA)
Build **0/0 REAL** (`-warnaserror`) · suite **85 bloques** · detector **46 flags · 20 knobs ·
32 docs, 0 contradicciones** · **⚡ DIEZ flags en producción** · banco = **7 rojos DECLARADOS,
0 nuevos, 0 ausentes** (verificado en `_125915`) · último commit **`4cfbf09`**; **SIN COMMITEAR**:
S3 completo (gateado en `false`), `ViewOrientationVocabulary`, el BOM del watchdog y toda la
documentación de esta tanda.

## ✅ LO QUE CERRÓ LA 30ª TARDE (cada cosa con su medida)
| Frente | Veredicto |
|---|---|
| **S2** — umbral hipersensible | ⛔ **REFUTADO POR SU PROPIA OBSERVACIÓN**: 18 crecimientos ⇒ DURO 11 · SOLAPE 6 · **BORDE PURO 1**. Mueve 1 de 18 |
| **S3** — parar la escalada que no alivia | ⛔ **IMPLEMENTADO, MEDIDO Y DESCARTADO EL MISMO DÍA**. Hizo lo diseñado (P008→A2 · P011→A1 · 14→11 crecimientos · 23/25 idénticos · score **sube** 92→96) y **regresó donde decide**: `Document P008 78→69 · P011 80→78`, los otros 8 pares **+0** |
| **C2** — ¿es P008 un caso o un patrón? | ✅ **PATRÓN**: 9 pares de chapa, el motor por debajo en **los 9** |
| **Precondición del corpus** (deuda de la 28ª) | ✅ **227 humanos re-extraídos con `OrthoOrientations`** (copia en `backup/decisions_humanas_20260806/`) |
| **Vocabulario de orientaciones** | ✅ `Core/Drafting/ViewOrientationVocabulary` sembrado con tests (**observación pura, sin consumidor**) |

## ⭐⭐ LOS DOS HALLAZGOS QUE ORDENAN LO SIGUIENTE

**1. El déficit de vistas de chapa es REAL, y al medirlo bien se parte en dos.**
| | recuento (crudo) | **ejes (comparable)** | con déficit |
|---|---|---|---|
| **Bent** n=5 | 1,80 vs 3,40 (+1,60) | 1,60 vs 2,60 (**+1,00**) | 4 de 5 |
| **Flat** n=4 | 1,00 vs 2,25 (+1,25) | 1,00 vs 2,25 (**+1,25**) | **4 de 4** |

**2. Y un DEFECTO DE MEDIDA que estuvo a punto de dirigir el diseño.** El corpus dice que el
**65 % de las ortogonales del humano no son canónicas** (215 planos · 630 ortogonales) contra un
motor **100 % canónico**. La lectura fácil —*«usa vistas que el motor ni sabe nombrar»*— **es
FALSA**: Inventor devuelve `kArbitraryViewOrientation` para las vistas **PROYECTADAS** (así hace
el delineante su 2ª y 3ª ortogonal) y el lector cae al eje dominante; el motor crea cada
ortogonal como vista BASE. **Son dos vocabularios, no dos estilos de dibujo.**
⇒ Regla nueva, hermana de «no responde ≠ no existe»: **antes de comparar dos medidas, comprobar
que hablan el mismo vocabulario.**

## 🎯 SIGUIENTE, EN ORDEN

1. ⭐⭐ **EL SELECTOR DE LA CHAPA FLAT** (PLAN_COBERTURA §8.2 — su Paso 4 cumplió el gate por
   primera vez). **La causa está localizada en código**: `var techo = 1` (`PartDrawingBuilder:489`)
   para las dos clases, y el techo gobierna **solo adiciones**; la Bent llega a 2 porque la
   Plegada entra como `Required` —que el engine nunca veta— y **la Flat no tiene ningún productor
   de `Required`** ⇒ se queda en una ortogonal **por construcción**.
   · ⚠️ **NO subir el techo** (resucitaría el gemelo que la 28ª mató): la vía es un **selector de
     oficio que emita `Required`**, por el contrato §4 del plan (**dry-run primero, A/B después**).
   · Regla candidata con precedente medido: **«espesor de placa» (proporción ≥4)**, establecida en
     la 21ª, viva en la matriz de cobertura y **sin productor**.
   · 🔎 **Lectura barata que va ANTES de escribir código** (los datos ya están en disco): en los
     4 pares Flat, ¿qué EJE añade el humano? El patrón `Top,Y+` sale en **3 de 4**
     (Deflector · Boca 02 · Boca 03); el cuarto (Anclaje Puente Grúa) es `X-,Y-,Z+`.
2. **S3-v2 — SALTAR, NO PARAR.** La predicción escrita antes de medir se cumplió punto por punto:
   el destino A0 de P008 era CORRECTO (ocupación 18,2 vs 16,6 · escala 0,5 = 0,5) y parar cambia
   el DESTINO cuando lo que sobraba era el CAMINO ⇒ ir **directo a la hoja final en UNA vuelta**.
   **La maquinaria ya existe** en el mismo bucle: `SALTO DE ESCALADA: la densidad predicha condena
   N tamaño(s) intermedio(s) — directo a X`. ⚠️ Decidir qué hacer con **P021**, que escala A3→A0
   **sin recibir un voto** (en A2 cabía y el salto por ESCALA de S1.1 borra la memoria).
3. **La Bent, con su matiz nuevo**: el hueco en ejes es +1,00 y parte del crudo eran vistas
   humanas **repetidas sobre el mismo eje** (Cartela `Front,Front,Right`). ⚠️ Roza —y **no
   reabre**— la muerte del gemelo: repetir EJE no implica repetir FIGURA, y el extractor no lo
   distingue. **Medida pendiente, no conclusión.**
4. **Menores**: ⚰️ **`EnableHoleViewSelection` listo para BORRAR** — no solo está OFF, es
   **inerte por construcción** (sus dos consumidores exigen `!EnableCompositionAuthority` y
   `!EnableGlobalViewAssignment`, **ambos ON**) ⇒ encenderlo no haría nada: es una **trampa de
   medida**; su relevo `ArbitrationRequiredView` está vivo y verificado · **S4** (mapa `[HojaPlan]`
   en el tercer proyecto) · **P1.b** (A/B pendiente) · limpiar `0_b31_*` (A/B ya archivada) ·
   re-medir C2 con una corrida de Tolva POST-B3.1 (las actuales son cota inferior del motor).
5. 🙋 **Del usuario**: §7 de P100 · fichas §7 · P019 · **el commit** (todo lo posterior a
   `4cfbf09`) · banco 99ª y base R1 del canario (siguen esperando al SheetPlan).

## ⚠️ DEUDA VIVA QUE NO HAY QUE PERDER DE VISTA
**El techo 1 de la chapa plegada sigue SIN A/B** (orden expresa de la 28ª: *«implementalo sin
medirlo»*) y —corregido en esta auditoría— **NO está inerte**: `EnableSheetMetalCompositionAuthority`
lleva `true` desde la 28ª, así que la deuda está **viva y en producción**. Lo que la tapa es que
B4 validó de rebote que con la Plegada `Required` el plano no echa de menos al gemelo.

</details>

<details><summary>Punto de entrada anterior (30ª tarde — S3 y su A/B; ejecutado y cerrado en negativo)</summary>

> # ⏩ PUNTO DE ENTRADA (próxima sesión): **🙋 S3-v2 — SALTAR, NO PARAR** (la A/B de S3 se corrió y salió **NEGATIVA**: el Document de P008 cae 78→69 al cambiarle el destino) · y el frente que C2 acaba de abrir: **el déficit de ortogonales en CHAPA, plegada Y plana**
>
> ## ⛔ S3 — MEDIDO Y DESCARTADO EL MISMO DÍA (HISTORIAL §30.12)
> B `20260806_133359` vs A `_125915`. El mecanismo **hizo exactamente lo diseñado** (P008 para
> en A2 · P011 en A1 · **14→11 crecimientos** · **23/25 planos idénticos** · score **SUBE**:
> P008 92→96) **y aun así regresa donde importa**: **`Document P008 78→69 · P011 80→78`**, los
> otros 8 emparejados **+0 exactos**, media 73→72. *Score arriba, Behaviour abajo* = la firma
> del daño de la 100.5.3-v1 — **3ª vez que este patrón decide una adopción**.
> ⭐⭐ **La predicción escrita ANTES de medir se cumplió punto por punto**, y por eso el negativo
> deja dirección: el destino A0 de P008 era CORRECTO (los números del humano) y **parar en seco
> cambia el DESTINO cuando lo que sobraba era el CAMINO** ⇒ **S3-v2 = SALTAR**: si la escalada
> no va a converger, ir **directo a la hoja final en UNA vuelta** (mismo destino, dos pipelines
> menos). **La maquinaria ya existe** en el mismo bucle: `SALTO DE ESCALADA: la densidad
> predicha condena N tamaño(s) intermedio(s) — directo a X`.
> ⚠️ Alcance a decidir en v2: **P021 escala A3→A0 sin recibir un voto** (en A2 cabía, y el salto
> por ESCALA de S1.1 borra la memoria de la culpable).
>
> ## ⭐⭐ EL FRENTE QUE ABRE C2 (medido hoy, PENDIENTES §1.8 · PLAN_COBERTURA §7)
> 9 pares de chapa con humano (Tolva 1000L `_110134`): **el motor va por debajo en los 9, sin
> excepción** — **Bent 1,80 vs 3,40 · Flat 1,00 vs 2,25** ortogonales. ⇒ **C1 deja de ser una
> hipótesis sobre P008**: el déficit es sistemático. Y el reparto queda claro: la **Bent** es
> S2/S3 (cuántos perfiles), la **Flat** es del PLAN_COBERTURA — su Paso 4 tenía gate *«necesidad
> medida en producción»* y **C2 lo cumple por primera vez**. Verificado en código: `techo = 1`
> para las dos clases y **solo gobierna adiciones**; la Bent llega a 2 porque la Plegada entra
> como `Required` — **la Flat no tiene productor de `Required`**, así que está clavada en 1 por
> construcción. El mecanismo no exige tocar el techo (subirlo resucitaría el gemelo).
> 🔴 **PRECONDICIÓN BLOQUEANTE**: los `.decisions.json` humanos de Tolvas y Depósito **también**
> traen `OrthoOrientations = None` — el desfase del extractor es de TODO el corpus, no del
> canario. Sabemos **cuántas** vistas usa el delineante, no **cuáles** ⇒ **re-extraer los
> humanos con orientaciones deja de ser un «menor»: es el primer paso de este frente.**
>
> ## ⭐⭐ LO QUE MIDIÓ LA TRAZA `[S2]` (18 crecimientos, 2 proyectos — HISTORIAL §30.10)
> | Naturaleza de la presión | Nº | |
> |---|---|---|
> | **DURO** (fuera de hoja / pisa vista) | **11** | costes 4029…23146 |
> | **SOLAPE** real | **6** | |
> | **BORDE PURO** (sin conflicto) | **1** | el hipersensible: `'8mm' borde (coste 140)` |
> · **S2 queda REFUTADO como frente grande**: el defecto es real (los costes de borde salen
>   [140,140,140,140,846,1060] — el 140 exacto en 4 planos es la firma de «última posición de
>   la lista», no de apretura) pero mueve **1 de 18**.
> · ⭐⭐ **S3 REDEFINIDO Y CON RETORNO: la escalada NO CONVERGE.** P008 (`'266,9mm'` fuera de
>   hoja): **15764 → 23146 → 19923** por A2→A1→A0 — el primer salto la EMPEORA; el plano de las
>   `'1800mm'`: 12037 → 11603 → **16283**. **Criterio**: si tras crecer la presión que lo motivó
>   NO baja, no seguir creciendo (S0 aplicado a la escalada).
>
> ## ⭐⭐ S3 — IMPLEMENTADO, GATEADO Y CON SU DRY-RUN LEÍDO (HISTORIAL §30.11 · ARQUITECTURA §30.5)
> `SheetEscalationPlanner.GrowthRelievedPressure` (Core + tests) · flag
> **`EnableGrowthStopsWhenNoRelief` OFF** · traza `[S3]` siempre que se evalúa.
> · **El primer diseño (AGREGADO) lo tumbó su propio dry-run** `_124659`: en P008 el recuento
>   bajaba (2→1) mientras la culpable EMPEORABA ⇒ paraba solo en A0, **ahorro CERO**. La unidad
>   de juicio tenía que ser **LA COTA** — un agregado no protege del daño concentrado (3ª vez).
> · **Dry-run por cota `_125915`**: **3 crecimientos ahorrados de 9** (P008 pararía en **A2** ·
>   P011 en **A1**) · **los 3 sanos de la estructura INTACTOS** · **Resumen IDÉNTICO** al brazo A
>   y **banco = 7 rojos declarados, 0 nuevos** ⇒ la observación no mueve una cifra.
> · ⚠️ **Límite declarado**: S3 **no juzga las escaladas donde S1.1 interviene** (P021 crece
>   A3→A0 sin recibir un voto: en A2 cabía, y el salto por escala borra la memoria).
> · ⚠️⚠️ **LO QUE DECIDE LA ADOPCIÓN, escrito antes de medir**: la revisión de los 5 planos midió
>   que **P008 aterriza en los números del humano precisamente en A0** (occ 18,2 vs 16,6 · escala
>   0,5 = 0,5) y que *«lo que queda de S2/S3 es el CAMINO, no el destino»*. **S3 no acorta el
>   camino: cambia el destino.** ⇒ el gate es el **Document de P008 y P011**.
>
> ## ⚡ DECISIONES CERRADAS EL 06-08 (órdenes del usuario): **B3 y B3.1 ADOPTADOS**
> **DIEZ flags en producción.** `EnableBendRequiredViews` (mañana) + `EnableBendFaceReading`
> (tarde) ⇒ la cadena de plegado cerrada de punta a punta: *señal en MODELO → resolutor →
> Required → engine → vista acotable*, con **cobertura 15/15 Bent** en los tres proyectos
> medidos. Confirmación de B3.1 `20260806_120426`: **25/25 quality idénticos** al brazo B ·
> banco = **7 rojos declarados, 0 nuevos**. Efecto aceptado en la orden: la Virola re-funda su
> decisión (Top→Right, score 92→96, cobertura de Ø grandes a la baja) — si pide DOS perfiles,
> es S2/S3.
>
> ## ⭐⭐ EL HALLAZGO QUE ORDENA S2 (leído en el código, no de memoria — HISTORIAL §30.9)
> `NeedsMoreSpace = UnresolvedConflicts > 0 || ExhaustedCandidates > 0` ⇒ **UNA sola cota
> compra una hoja entera**. Y **`ExhaustedCandidates` NO mide «no cabe»**: cuenta las cotas
> cuyo índice elegido es **el ÚLTIMO de su lista de candidatos** — que puede ser una posición
> cómoda. Es la explicación candidata del «crece con 0 conflictos y 1 al borde» (28ª) y del
> camino A3→A0 de P008 (30ª).
> **Ya en producción (observación PURA, nadie la consume)**: `PressureDetail` en el optimizador
> + traza **`[S2]`** que declara, al crecer, QUÉ cota fuerza la hoja (valor · tipo
> `duro`/`solape`/`borde` · coste). El criterio sigue INTACTO.
>
> ## SIGUIENTE, en orden
> 1. ~~🙋 **LA DECISIÓN DE ORDEN**: diseñar **S3**~~ ✅ **DISEÑADO, IMPLEMENTADO Y LEÍDO** (ver
>    la cabecera de arriba y HISTORIAL §30.11). Lo que queda es **🙋 SU A/B**: el flag
>    `EnableGrowthStopsWhenNoRelief` está **OFF** y el brazo B hay que correrlo volteándolo —
>    brazo A ya disponible (`_124659` o `_125915`, los dos con el flag en su valor de serie).
>    ⚠️ El reparto se respetó: **S1.1 permite crecer cuando compra ESCALA** y S3 no lo toca
>    (tanto que P021, cuya escalada pasa por S1.1, no recibe ni un voto). S2 (1 de 18) queda
>    detrás, como pulido.
> 2. ⭐⭐ **EL TECHO O3/O4 — ya no es una pregunta, es una MEDIDA (C2 cerrado, 30ª)**: cruzados
>    los `OrthoCount` de motor y humano en las **9 chapas con par** de Tolva 1000L `_110134`, **el
>    motor va por debajo en las 9, sin una sola excepción** — **Bent 1,80 vs 3,40** de media
>    (Escudo vibrante 1 vs 4 · Soporte MVE 2 vs 4) y **⭐ Flat 1,00 vs 2,25**. La **Virola**
>    queda respondida con dato: humano **3** ortogonales, motor 2 ⇒ *sí, pide más perfil*.
>    ⭐⭐ Y el hallazgo que reordena el frente: **la chapa PLANA tiene el mismo déficit**, y ahí
>    no hay hueco de lector — **el techo `MaxOrthos: plana 1` (100.5.6) es una decisión de
>    diseño que el corpus contradice en 4 de 4**. ⇒ el siguiente frente de chapa no es el
>    lector (B3.1 lo cerró) sino **el TECHO**, y toca a las dos clases. ⚠️ Límite: n=9 (12 con
>    el canario) y las corridas son PRE-B3.1 ⇒ el lado del motor es cota INFERIOR.
> 3. Menores: re-extraer humanos con orientaciones · ~~C2~~ ✅ (arriba) · **C1 deja de ser
>    hipótesis**: el déficit es sistemático, no de P008 · P1.b · ⚰️ `EnableHoleViewSelection`
>    · limpiar `0_b31_*` (la A/B de B3.1 ya está archivada en ARQUITECTURA §30.3 ⇒ **liberado
>    para borrar, decisión del usuario**).
> 🙋 Del usuario: §7 de P100 · fichas §7 · P019 · banco 99ª y base R1 (esperan al SheetPlan).

</details>

<details><summary>Lo que quedó medido en la 30ª tarde (B2b + B3.1; ejecutado y adoptado)</summary>

> ## Detalle (HISTORIAL §30.6-9)
> · **B2b/CoverageMap (Paso 2 del plan) CERRADO**: canario 5/7 · Tolva 4/6 · Depósito 2/2 =
>   **11/15 Bent (73 %)** con B3; los 4 huecos eran los DOS modos del lector. Primera línea
>   base de Tolvas (18 pares, Document chapa 53-89). El techo O3/O4 es de **S2/S3** (marco del
>   usuario): B3 = vista mínima · S2/S3 = cuántos perfiles quiere el delineante.
> · **B3.1 IMPLEMENTADO Y MEDIDO** (`EnableBendFaceReading`, OFF esperando ORDEN): cónicas
>   leídas + extensión axial real. A/B quirúrgica con `--resume` (13 planos regenerados, no 52):
>   **los 4 sin-señal GANAN decisión** (Cono 1 ⇒ Top con `sin_cubrir` 4→2 · Escudo ⇒ Front ·
>   P004 ⇒ Front · P011 ⇒ Right) ⇒ **cobertura 15/15 (100 %)** · canario 23/25 idénticos con
>   los 5 decididos INTACTOS · banco = los MISMOS 7 rojos, 0 nuevos. ⚠️ **El matiz para la
>   orden**: la Virola RE-FUNDA su decisión sobre las 16 caras reales de la rolada (Top→Right,
>   score 92→96) pero su cobertura de Ø grandes BAJA — mirar ese plano antes de adoptar.
> · 🧹 **Fix del PLANIFICADOR** (orden del usuario, validado): miembros virtuales de factoría
>   (`*LocalDocs*` sin fichero) ya NO se encolan — se declaran todos en el log
>   (`[Planificacion] SIN FICHERO`). Tolva: 28 excluidos · 0 «No existe» · corrida 23 min.
> · ⚠️ El watchdog `.ps1` con BOM va en tarea aparte (PS 5.1 no parsea UTF-8 sin BOM).

</details>

<details><summary>Punto de entrada anterior (mismo 06-08, mediodía — B2b; ejecutado)</summary>

> # ⏩ PUNTO DE ENTRADA (superado): **B2b — CoverageMap del corpus (Paso 2 de [PLAN_COBERTURA_VISTAS_100.md](PLAN_COBERTURA_VISTAS_100.md))**: generar Tolvas y Depósito para medir el hueco de chapa con pares humanos
>
> ## ⚡ DECISIÓN CERRADA (06-08, orden del usuario): **B3 ADOPTADO**
> **`EnableBendRequiredViews = ADOPTADO (ON por defecto)`** — el sistema normal es *Bent con
> `Required` de plegado siempre activo* (el brazo B `_091648` es el comportamiento vigente).
> Precio declarado y asumido: **P002 = 7º rojo declarado del banco** (94 vs 100; información
> sobre score, patrón P014-27ª). `plegado_required_decisor` se conserva en producción.
> **B3.1 (lector) y S2 (precio de P008) quedan como trabajo FUTURO gateado — no de esta sesión.**
>
> ## La foto de 30 segundos (cierre 06-08 — 30ª entrega)
> Build **0/0 REAL** (`-warnaserror`) · suite **84** · detector **44 flags** OK · **⚡ NUEVE
> flags en producción** (los 8 de la 29ª + `EnableBendRequiredViews`) · **⭐⭐ B3 ADOPTADO con
> su A/B positiva en Document** (P002 56→61 · P008 62→78 · P018 55→61 · no tocados +0) ·
> **[PLAN_COBERTURA_VISTAS_100.md](PLAN_COBERTURA_VISTAS_100.md) nuevo**: la capa semántica
> general (datos mínimos del 3D · extracción · capas · Pasos 1-4) queda como GUÍA — decisión
> del usuario: NO implementarla ahora; se activa por datos, fase a fase.
>
> ## ⭐⭐ LO QUE CERRÓ LA 30ª (detalle: HISTORIAL §30ª)
> · **El diseño que faltaba**: el eje en espacio de MODELO ya estaba en producción — las caras
>   CILÍNDRICAS del cuerpo plegado (feature reader, 83ª). Regla de oficio espejo de taladros:
>   el ángulo se ve mirando A LO LARGO del eje (Z→Top·Y→Front·X→Right); punzonados filtrados
>   por extensión ≤1,5×espesor; rolada = mismo caso (su cilindro manda). Sin COM nueva.
> · **IDENTICAS `_090107` 25/25** (banco = 6 rojos declarados exactos) + fix del canónico B3
>   VALIDADO (P008 ×3/×1 → ×2/×2 pares=si) + observación: **5/7 Bent con decisión unánime**,
>   2 sin señal DECLARADAS (P004 cuerpo null · P011 todo-punzonado — límite del LECTOR).
> · **A/B `_091648` (ON) vs `_090107` (OFF)**: 20/25 idénticos; cambian EXACTOS los 5 con
>   decisión (`mutations=0` · conflict=no · decisor B3 ×5) · **Document plano a plano:
>   P002 56→61 · P008 62→78 (+16) · P018 55→61 — y los 7 emparejados no tocados +0 EXACTOS** ·
>   precio: score P002 100→94 y P008 96→92 · banco 6+**P002 nuevo** · P002 (rolada) pasa de
>   cobertura 1/6 a 6/6 (el Ø1000 por fin acotado) · **B4 de rebote: el techo rechaza el gemelo
>   con la Plegada compuesta**. El patrón en espejo de la 94ª: añadir información BAJA el score
>   y ACERCA al delineante.
> · ⚠️ **El borde: P008 escala A3→A0 por CONFLICTOS (2·1·1)** — S1.1 no interviene (bien) —
>   y deja 1 cota fuera de hoja ⇒ Layout 96→82. **S2 (umbral hipersensible) tiene sujeto VIVO.**
>
> ## 🔍 LA REVISIÓN DE LOS 5 PLANOS (paso 4 de la orden de adopción, por datos)
> · **P008-B aterriza EXACTO en el humano**: ocupación 18,2 % (humano 16,6) · escala modal 0,5
>   (humano 0,5) — la escalada A3→A0 compró el TAMAÑO DE DIBUJO del delineante; lo que queda de
>   S2/S3 es el CAMINO (3 pipelines), no el destino. Ortogonales 1→2 (humano 4).
> · **P002/P018**: la Plegada cierra la mitad del hueco de ortos (1→2 de 3) y acota el Ø de la
>   rolada (Ø1000 · Ø150) — pero la escala sigue comprimida (occ 2-5 % vs 18 % humano): **el
>   siguiente tramo del hueco es ESCALA, no vistas** (no crecieron; el patrón E03).
> · Gemelo rechazado donde disparó (P008, nota `plan ‖ saturación`) · P005/P023 sin par, +vista
>   con score intacto · el +1 de P018 es un `pro-*` (no gatea) y trae el Ø150 acotado.
>
> ## SIGUIENTE, en orden
> 1. ⭐ **B2b / Paso 2 del plan (CoverageMap)** — generar **Tolvas y Depósito**: pares humanos
>    de chapa para medir el hueco en el CORPUS (y la cobertura del resolutor fuera del canario).
> 2. **S2 con su sujeto** (futuro, optimización de PRECIO no de cobertura): P008 paga 3 hojas
>    por 1-2 conflictos — pero ⚠️ el destino era CORRECTO (números del humano): revisar el
>    CAMINO («¿no cabe?») sin romper el destino. Recordar S0: juzgar por el RESULTADO.
> 3. **B3.1 — el frente del LECTOR (gateado, PENDIENTES §1.7-bis)**: subiría B3 de 5/7 a 7/7 —
>    (a) `extensión = área/(2π·r)` asume vuelta completa (cara parcial de θ ÷(2π/θ); 22° = ×16,
>    P011); (b) P004 devuelve cuerpo null (spline/cónicas omitidas). ⚠️ Toca pasante/taladros
>    en producción ⇒ su propia A/B. El marco general: PLAN_COBERTURA_VISTAS_100 (Paso 3).
> 4. Menores vivos: re-extraer el humano del canario con orientaciones (habría permitido cotejar
>    la ORIENTACIÓN de la Plegada contra el humano en la revisión) · C1/C2 (§1.8) · P1.b ·
>    ⚰️ `EnableHoleViewSelection` candidato a borrado (decisión del usuario).
> 🙋 Del usuario: §7 de P100 · fichas §7 · P019 · banco 99ª y base R1 del canario (esperan al
> SheetPlan). *(El commit de adopción de la 30ª incluye todo lo posterior a `d360659`.)*

</details>

<details><summary>Punto de entrada anterior (29ª cierre — B3 diseño; ejecutado y medido en la 30ª)</summary>

> # ⏩ PUNTO DE ENTRADA (superado): **B3 — Required por eje de plegado** (diseño del resolutor; la observación ya está hecha)
>
> ## La foto de 30 segundos (cierre 05-08 tarde — 29ª entrega)
> Build **0/0 REAL** (con `-warnaserror`: la CI cazó 2 CS8605 que el «0/0» de la 28ª nunca vio) ·
> suite **83** · detector **43 flags** OK · **⚡ OCHO flags en producción**: los 7 de la 28ª +
> **`EnableScaleAwareGrow` (S1.1)** · CI «verde salvo precio declarado» (banco = los 6 rojos
> declarados, congelado hasta SheetPlan) · **commit `d360659` PUSHEADO** (todo el 04/05-08;
> lo posterior — hallazgo 4, D2/D3, fixes B3/CS8605, flip S1.1 — SIN commitear, esperando orden).
>
> ## ⭐⭐ LO QUE CERRÓ LA 29ª (detalle: HISTORIAL §29ª)
> · **S0**: los 10 emparejados +0 plano a plano, pero `Placa Riostra` (el plano que S1 tocó)
>   estaba FUERA de cobertura y su fingerprint mostró el patrón E03 (el crecimiento evitado
>   compraba **2,5× de escala**). Decisión del usuario: mantener S1, refinar el criterio.
> · **S1.1 nacido de la medida (5 corridas) y ADOPTADO**: la válvula se evalúa TRAS el repeat de
>   S1 (escalas ASENTADAS — pre-composición están en el punto medio geométrico entre peldaños y
>   el veredicto es un cara o cruz) y dispara si **la PEOR vista gana ≥1 paso de hoja**
>   (`predicha ≥ peor×√2`, ISO 216; la moda escondía la vista dañada — el error del eje agregado
>   a escala de plano). B″ `_133028`: dispara 1/7 · score 20/20 · Behaviour +0 · gate R1 exit 0
>   exacto · confirmación `_134302` idéntica · **canario `_135309`: 24/25 idénticos + Behaviour
>   +0 en los 10; P021 94→92 = la válvula (A2@1:5→A0@1:2, ×2,5) — NO es regresión de banco
>   (mismos 6 rojos) y tampoco tiene par humano (cobertura, 2ª vez en el día)**.
> · **B3-observación LEÍDA**: `[Plegado-B3]` en las 7 Bent — **pares=si (el doble recuento de la
>   28ª son las DOS CARAS del pliegue** ⇒ pliegues = resultados/2) · ángulos 360° (roladas)/70°/
>   22° · eje por `Edge.Geometry.Direction`, todos `(0,1,0)` en espacio de DESARROLLO.
> · Menores: **hallazgo 4 CERRADO con su corrida** (`_140841`: scores 20/20 · `authority_conflict`
>   5 YES falsos → 41/41 `no`) · D2/D3 cerrados · CS8605 ×2 corregidos · fix del canónico B3.
>
> ## SIGUIENTE, en orden
> 1. ⭐⭐ **B3 — diseñar el resolutor `Required` por eje**, con los datos de la observación
>    delante: (a) el eje en espacio de DESARROLLO no basta para mapear eje→vista (alas→Lateral ·
>    arco→Trasera): llevarlo a espacio de MODELO o razonar por ángulos+conteo (360°=rolada ⇒
>    ¿vista de la curva?; 70°/22°=alas ⇒ vista lateral del plegado); (b) el conteo real =
>    resultados/2; (c) emitirlo por la vía de los taladros (`ArbitrationRequiredView` — el engine
>    nunca veta un Required) con su A/B. ⚠️ Recordar el reparto: **S1.1 permitirá los
>    crecimientos que las vistas plegadas provoquen** (ya está en producción — encaja solo).
> 2. **B2b** — medir el hueco en el CORPUS con pares de chapa: generar Tolvas y Depósito.
> 3. Validación pendiente menor: corrida IDENTICAS del fix del canónico B3 (cosmético) — puede ir
>    montada en cualquier corrida de canario futura. *(El hallazgo 4 quedó CERRADO con su corrida
>    `_140841`: scores 20/20 · `authority_conflict` 41/41 `no` — ARQUITECTURA §29.3.)*
> 4. **SheetPlan S2-S4** siguen en observación (orden 28ª: composición antes que hoja). S2 hereda
>    el matiz de S0: el umbral no puede juzgar por el DISPARADOR, solo por el RESULTADO.
> 5. Menores vivos: re-extraer el humano del canario con orientaciones · C1/C2 (§1.8) · P1.b
>    (`EnableDetailPlacementPlanner`, A/B pendiente) · ⚰️ `EnableHoleViewSelection` candidato a
>    borrado (decisión del usuario).
> 🙋 Del usuario: §7 de P100 · fichas §7 · P019 · **el commit de lo posterior a `d360659`** ·
> banco 99ª y base R1 del canario (esperan al SheetPlan).

</details>

<details><summary>Punto de entrada anterior (28ª cierre — B1-B4 chapa plegada; S0 y B3-observación ejecutados en la 29ª)</summary>

> # ⏩ PUNTO DE ENTRADA (superado): **CRITERIO DE VISTAS PARA CHAPA PLEGADA** (B1-B4 de PENDIENTES §1.7-bis) — el hueco real que destapó P008
>
> ## La foto de 30 segundos (cierre 05-08 — 28ª entrega)
> Build 0/0 · suite **83** · detector **42 flags** OK · **⚡ SIETE flags en producción**: los 4 de
> la 27ª + **`EnableStructureCompositionAuthority`** + **`EnableSheetMetalCompositionAuthority`**
> (⇒ **PROBLEMA 1 CERRADO: las TRES rutas bajo contrato**) + **`EnableComposeBeforeGrow` (S1 del
> SheetPlan)** · `PLAN_SHEETPLAN.md` nuevo · sin commits sobre `796ff97`.
>
> ## ⭐⭐ EL HALLAZGO QUE CIERRA LA 28ª: *a veces crecer de hoja es lo que GANA Document*
> La re-medida de `EnablePrunePreLayout` (3ª A/B) salió **negativa**, pero la causa no era la que
> nadie esperaba. **E03 no pierde por podar**: la Trasera se poda en los DOS brazos (`ViewCount 4 ·
> OrthoCount 3` idénticos). Pierde **por NO crecer**:
> | E03 | Ocupación | Escala | Secuencia (log) |
> |---|---|---|---|
> | A (tardía) | 8,73 % | ≈1:12 | `kA3 1:20` → conflicto → **crece a kA2 y RE-ESCALA a 1:10** |
> | B (previa) | **4,46 %** | **≈1:23** | poda antes → **cabe en kA3** → se queda a **1:20** |
> | **Humano** | **28,07 %** | **1:8** | — |
> ⇒ **El crecimiento de hoja era lo que permitía DOBLAR la escala del dibujo.** Evitarlo dejó el
> plano a la mitad de tamaño ⇒ **Document 90→85**. ⚠️ Y **los cuatro ejes globales salían
> IDÉNTICOS** (82·69·88·89): el −5 de un plano entre diez redondea a cero — *un promedio no
> protege del daño concentrado*, otra vez.
> **REGLA NUEVA (PENDIENTES §7)**: la pregunta correcta no es «¿cabe?» sino **«¿se crece por RUIDO
> o por INFORMACIÓN?»**. Reparto de papeles: **S1 evita crecimientos por ruido · B3 justificará
> crecimientos por información** (las vistas plegadas suben ocupación y escala: hay que
> PERMITIRLOS).
>
> ## Lo que se adoptó hoy, con su medida
> | Adopción | Medida |
> |---|---|
> | **100.5.5** estructura al contrato | `_091923`: Resumen idéntico 20/20 · gate R1 exit 0 |
> | **100.5.6** chapa al contrato **+ techo 1** (el gemelo muerto como figura) | `_102610`: 24/25 idénticos · **P008 score 100→96 y Document 77→62** (ver abajo) |
> | **S1 del SheetPlan** (la hoja se decide DESPUÉS de la composición) | `_104032`: **score idéntico 20/20 · gate R1 exit 0 · un crecimiento de hoja ahorrado** (Placa Riostra: A2/5,0 mm → **A3/3,5 mm**) |
>
> ## ⭐ EL HALLAZGO DEL DÍA: el gemelo era maquillaje, y al quitarlo apareció la enfermedad
> El techo 1 costó **−15 de Document en P008**, y al buscar por qué, el dato desmontó la hipótesis
> fácil (no es el espejismo de recuento de P011/P004):
> | | ViewCount | Ortho | Balance |
> |---|---|---|---|
> | **Humano** | 5 | **4** | 43,6 |
> | Motor **con** gemelo | 3 | 2 | **46,7** |
> | Motor **sin** gemelo | 2 | **1** | 87,7 |
> El humano usa **4 ortogonales**; el gemelo (2 figuras) se le parecía más que 1. **Pero era una
> figura REPETIDA**: parecido superficial sin información nueva. ⇒ **El gemelo tapaba que el motor
> documenta P008 con 1 ortogonal donde el delineante usa 4.** Quitarlo no empeoró el plano: hizo
> visible el déficit. **La cura no es devolver el gemelo** — es darle a la chapa plegada las
> vistas que le faltan.
>
> ## SIGUIENTE, en orden (el diagnóstico del usuario, verificado contra el código)
> 0-bis. 🔴🔴 **LO PRIMERO DE TODO (barato y bloqueante de una conclusión ya escrita): cerrar la
>    validación de S1 plano a plano** — PENDIENTES §1.7 **S0**. Su A/B se cerró con el score plano
>    a plano y el gate R1 **AGREGADO**, pero **el Document de `Placa Riostra` (el plano que S1
>    dejó sin crecer) nunca se comparó**: el brazo A `20260805_101159` no tiene `.decisions.json`.
>    Y la 28ª acaba de demostrar que el agregado esconde un −5. Acción: extraer decisiones de
>    `_101159` y comparar ese plano. **Sin cambio** ⇒ S1 confirmado · **Cae** ⇒ S1 comparte el
>    defecto de la poda previa y la decisión de hoja pasa al SheetPlan con criterio propio.
> 0. ⭐⭐ **B3 ESTÁ DESBLOQUEADO — empezar por ahí (tras S0).** B1 midió que en **7 de 7** chapas `Bent` el
>    conteo de pliegues se lee y la geometría no (`smd.Bends` sin ángulo ni radio, 6 nombres). La
>    conclusión cómoda era «patrón WELDMENT: la señal no existe»… y **habría sido FALSA**:
>    **B1.2 la encontró en `smd.FlatPattern.FlatBendResults`** — cada pliegue expone **`Angle`** y
>    **`Edge`** (la arista ⇒ su dirección **es el EJE**) + `KFactor`. Del flat pattern responde
>    también `Body`; no responden `BendEdges`/`Edges`/`Faces`/`PunchResults` (para recorrer
>    aristas, bajar por `Body`).
>    **Siguiente paso concreto de B3**: leer `Angle` + dirección de `Edge` por pliegue
>    (observación, corrida IDENTICAS) → agrupar por eje → emitir `Required` al
>    `ViewAuthorityEngine` (la vía de los taladros; el engine **nunca veta un Required**) → A/B.
>    ⭐ **REGLA NUEVA que deja este episodio: «no responde» ≠ «no existe»** — antes de cerrar un
>    frente por falta de señal, sondear las vías alternativas y declarar qué responde y qué no.
>    Detalle: INVENTOR_BUGS §Chapa · HISTORIAL §28ª-13/14.
> 1. ⭐ **CRITERIO DE VISTAS PARA CHAPA PLEGADA — PENDIENTES §1.7-bis (B1→B4)**. Verificado: el
>    motor usa `Front` (no Top) · la clasificación **sí** decide vistas, pero **las 2 de Bent son
>    Desarrollo + Isométrica, y la isométrica NO es acotable** ⇒ Bent tiene UNA ortogonal · **los
>    pliegues se leen pero solo se cuentan** (`smd.Bends.Count > 0`), con ángulos/radios/ejes
>    disponibles y sin consumir. ⚠️ **Subir el techo a 2 NO resuelve nada**: devuelve el gemelo,
>    no una vista de la pieza plegada. El camino es `Required` por eje de plegado — la misma vía
>    por la que ya entran los taladros, y el engine **nunca veta un Required**.
>    Orden: **B1** leer las señales de plegado (observación) → **B2** medir el hueco en el CORPUS
>    (no en un plano) → **B3** emitir Required por eje con su A/B → **B4** solo entonces, el techo.
>    Sujetos: **Tolvas y Depósito**.
> 2. **Los dos flags OFF cuya condición de reapertura SE HA CUMPLIDO** (revisión de los 9,
>    HISTORIAL §28ª-10):
>    · ⭐⭐ **`EnablePrunePreLayout`** — **re-medido en la 28ª** (A `20260805_110115` vs B
>      `_111233`). ⚠️ **Y la verificación de coherencia cambió su naturaleza** (HISTORIAL §28ª-15):
>      **NO es un mecanismo general, es un optimizador LOCAL de la ruta de ESTRUCTURA** — solo
>      `StructureDrawingBuilder` pasa `prunePreLayoutLevel`, **sustituye** a la poda tardía (no la
>      complementa), **nunca coincide con S1** (estructura no pasa `tryGrowViews`) y **no toca
>      Required por accidente de rutas, no por diseño** (`MuteViewPruner` no los conoce). La A/B lo
>      confirmó sola: las únicas diferencias salieron en **E01/E02/E03**, las tres estructuras.
>    · ⭐ **`EnableDetailPlacementPlanner`** (P1.b: positivo medido, retenido por una moratoria cuya
>      premisa —«hasta que la cadena esté limpia»— ya se ha movido). **Su A/B sigue pendiente.**
>    · ⚰️ **`EnableHoleViewSelection`**: candidato a **BORRADO** (traslado al árbitro demostrado).
>    · 🧹 **«PrunePreLayout 2.0»** (PENDIENTES §1.7-ter): ampliarlo a pieza y chapa tiene sentido
>      **pero DETRÁS de B3** (si no, borraría las vistas plegadas que B3 va a introducir, porque
>      aún no llevan cota) y **solo si el pruner aprende a respetar `Required`** — la vía coherente
>      es encapsularlo tras el `ViewAuthorityEngine`, que ya juzga propuestas de poda con vetos.
> 3. **SheetPlan S2-S4** (PENDIENTES §1.7): umbral hipersensible · el plano del canario que paga
>    tres pipelines · tercer proyecto.
> 4. Menores vivos: hallazgo 4 (`authority_conflict` falso) · re-extraer el humano del canario con
>    orientaciones · deuda documental D2/D3 · **C1/C2** (§1.8, el déficit de P008).
> 🙋 Del usuario: §7 de P100 · fichas §7 · P019 · **el commit** (04-08 y 05-08 sin commitear).

</details>

<details><summary>Punto de entrada anterior (28ª mañana — 100.5.6 y SheetPlan; ejecutado)</summary>

> # ⏩ PUNTO DE ENTRADA (superado): **100.5.6 — CHAPA al contrato** → **SheetPlan (100.6)**
>
> ## La foto de 30 segundos (cierre 05-08 — 28ª entrega)
> Build 0/0 · suite **83** · detector **40 flags** OK (ya lee las tablas) ·
> **⚡ CINCO flags en producción**: los 4 de la 27ª + **`EnableStructureCompositionAuthority`
> ADOPTADO hoy** (confirmación `20260805_091923`: Resumen IDÉNTICO 20/20 · 10 trazas
> `[ViewAuthority] estructura` · `Autoridad −Superior` · 0 POST-resolución · **gate R1 exit 0**)
> ⇒ el engine decide DOS de las tres rutas · **⭐ 100.5.6 (CHAPA, la tercera) IMPLEMENTADA con
> A/B de PARIDAD POSITIVA — IDENTICAS 25/25, flag OFF esperando TU ORDEN** (al adoptarla se
> cierra el PROBLEMA 1 de autoridad fragmentada) · **⭐ SheetPlan ARRANCADO** (`[HojaPlan]`
> 100.6.1, validado IDENTICAS y con su primera lectura, abajo) ·
> **✅ la deriva del canario tiene CAUSA RAÍZ** (ver abajo) · **✅ deuda D1 cerrada**: el detector
> aprendió a leer las filas de tabla, probado por su lado malo · **sin commits sobre `796ff97`**.
>
> ## 🔍 LA DERIVA DEL CANARIO, EXPLICADA (la investigación que ordenaste)
> **Es el precio Behaviour de la TABLA DE PIEZA OFF** — no de las adopciones ni del código de
> medida. Cadena medida de punta a punta:
> `tabla OFF` → la hoja de la chapa plegada **deja de estar saturada** → el peldaño «chapa plegada
> SATURADA: se añade **desarrollo GEMELO**» **no dispara** (3 planos con gemelo en la REF → 1 hoy;
> P004 y P011 lo pierden, P008 lo conserva) → esas piezas pasan de `ViewCount 3/OrthoCount 2` a
> `2/1` → se mueven **cinco** aspectos del DocumentComparator a la vez (vistas · vista_principal
> 46→97 · ocupación 14→31 · balance 46/0→97/97 · **escala**, cuya *moda* salta de 0,46 a 0,20 al
> caer la 2ª vista **sin que nada se redibuje**) → **Document P011 94→71 · P004 68→54** → eje
> global **75→71**. Los demás ejes, intactos.
> ⭐ **El matiz de oficio**: en la REF el motor coincidía en RECUENTO con el humano (`VC3/Ortho2`
> los dos) pero con **dos vistas `Front` IDÉNTICAS** — el gemelo duplicado. Parte de aquel 75 era
> **coincidencia numérica sin equivalencia de contenido**. ⚠️ Para cerrarlo falta **re-extraer los
> `.decisions.json` del humano del 14142** (son anteriores al extractor con orientaciones) y
> comparar orientaciones — medida barata, ya declarada en FICHAS_CANARIOS.
> ⇒ **Decisión derivada**: la base R1 del canario y los rojos del banco 99ª **COMPARTEN CAUSA**.
> **NO se re-basa** — se rehace cuando se decida la tabla (SheetPlan). Hasta entonces, gate de
> canario **plano a plano**.
>
> ## SIGUIENTE, en orden
> 1. 🙋 **LA ORDEN sobre la 100.5.6** (`EnableSheetMetalCompositionAuthority`, GATEADA).
>    ⚠️ **OJO: bajo ese flag viven ahora DOS cosas, y solo una está medida**:
>    · **(a) EL CONTRATO — medido**: A/B de PARIDAD POSITIVA (B `20260805_094031` vs A
>      `20260804_131626`): IDENTICAS 25/25 · 0 POST-resolución · `Autoridad/Adicion` ×1 +
>      «RECHAZADA por techo» ×3. Al adoptarlo se **cierra el PROBLEMA 1** (3 rutas bajo contrato).
>    · **(b) EL TECHO 1 EN PLEGADA — SIN MEDIR**, por orden expresa tuya del 05-08: mata el
>      **desarrollo GEMELO como FIGURA** conservándolo como SEÑAL (se rechaza siempre por techo;
>      el código no se borra — vuelve subiendo el techo). **Cambia la salida** en plegadas
>      saturadas. Su A/B pendiente está diseñada en PENDIENTES §GATEADOS (gates: conservación ·
>      score · **Document** · `[HojaPlan]` para ver si el plano crece de hoja; riesgo: crecer
>      engorda el texto, que es lo que el gemelo evitaba; sujeto pobre: n=1 en el canario).
>    **Adoptar el flag adopta las dos a la vez** — o se mide (b) antes, o se adopta asumiéndolo.
> 2. **SheetPlan (100.6)** — arrancado por donde su gate obliga: `[HojaPlan]` observacional
>    (100.6.1), **ya validado IDENTICAS 25/25 y con su primera lectura**:
>    **21 de 25 planos (84 %) `decisor=eleccion-inicial`** · **4 (16 %) `decisor=escalada`**
>    (uno sube TRES tamaños: A3→A2→A1→A0 desde 17 conflictos) · peldaños `layout-alternativo` ×4
>    y `vistas` ×2, de los cuales **2 acabaron creciendo igual**.
>    ✅ **Ya medido en DOS proyectos** (canario `_095013` + Soportación `_101159`, ambas con
>    Resumen idéntico plano a plano): **36 de 46 (78 %) `eleccion-inicial` · 10 (22 %) `escalada`**
>    (canario 84/16 · Soportación 71/29). ⚠️ **Matiza con dato la premisa de la 97ª** sobre la que
>    se estaba diseñando el SheetPlan («el tamaño EMERGE»): vale para **una quinta parte**.
>    **⭐ Y el mapa regala los dos hallazgos que deberían ordenar el diseño**:
>    · **El umbral de crecimiento es hipersensible**: los 6 de Soportación crecen con
>      **conflictos = 0 ó 1** — uno crece A3→A2 con **CERO conflictos** y una cota «en el borde».
>      Se paga una hoja entera (y engordar todo el texto) por una cota al límite.
>    · **⭐⭐ El orden de capas está invertido**: en 4 de esos 6, `crece→kA2 … → peldaño:vistas` —
>      **la hoja crece ANTES de que la supresión informada quite una vista**. Queda la pregunta
>      medible: *¿habría cabido en A3 con la vista ya suprimida?* Si sí, el SheetPlan debe decidir
>      el tamaño **después** de cerrar la composición, no antes.
>    **Siguiente escalón**: responder esa pregunta (es una A/B barata: reordenar el peldaño) y
>    medir el tercer proyecto (Depósito). Y atacar el caso caro del canario: el plano que paga
>    **tres** pipelines completos (A3→A2→A1→A0) para llegar a un A0 previsible.
>    Resuelve de raíz los tres pendientes que comparten causa: la tabla de pieza, los rojos del
>    banco 99ª y la base R1 del canario.
> 3. Pendientes menores vivos: **hallazgo 4** (`authority_conflict` falso, 1 línea + su corrida) ·
>    re-extraer el humano del canario con orientaciones · deuda documental D2/D3 (marcado).
> 🙋 Del usuario: §7 de P100 · fichas §7 restantes · P019 ¿20+95≠100? · **el commit** (todo el
> 04-08 y el 05-08 sin commitear sobre `796ff97`).
>
> ## Estado de flags (28ª mañana): `EnableViewPlanArbitration` · `EnableCompositionAuthority` ·
> `EnableInformedViewSuppression` · `EnableEmptyDetailRollback` · **`EnableStructureCompositionAuthority`**
> — los CINCO en producción. *(Al cierre son **SIETE**: + `EnableSheetMetalCompositionAuthority`
> + `EnableComposeBeforeGrow`.)* Resto del congelado 17ª INTACTO.

</details>

<details><summary>Punto de entrada anterior (27ª — adopciones, 100.5.5 y su R1; ejecutado)</summary>

> # ⏩ PUNTO DE ENTRADA (superado): **🙋 LA ORDEN de adopción de la 100.5.5** (su R1 ya está verificada) → base R1 del canario → 100.5.6 chapa → SheetPlan
>
> ## La foto de 30 segundos (cierre 04-08 noche — 27ª entrega COMPLETA)
> Build 0/0 · suite **83 bloques** · detector **40 flags** OK · **⚡⚡ ADOPTADOS EN PRODUCCIÓN
> (órdenes del usuario, 27ª): `EnableCompositionAuthority` + el PAQUETE 100.5.4
> (`EnableInformedViewSuppression`+`EnableEmptyDetailRollback`)** — confirmados en Soportación
> (gate R1 exit 0) Y canario · **⭐ 100.5.5 A/B de PARIDAD POSITIVA** (estructura al contrato;
> flag OFF esperando TU ORDEN) · **⭐⭐ 100.5.5-R1 VERIFICADA: el CONTRATO CERRADO** — la supresión
> informada decide DENTRO del engine y el segundo escritor queda subordinado:
> **`mutations_after_resolution = 0`** con Soportación idéntica plano a plano, canario IDENTICAS
> 25/25 y **gate R1 exit 0 en los números exactos de la adopción** · P2 analizada (INFORME
> Adenda 4) · CI del hook corrida (verde salvo precio declarado) · ⚠️ banco canario **5 rojos**
> (+P014, precio del paquete) · ⚠️⚠️ **gate R1 del canario ROJO PRE-EXISTENTE** (deriva P011/P004
> desde el 31-07) · ⚠️ **hallazgo 4**: `authority_conflict` falso (1 línea, gateado) ·
> **sin commits sobre `796ff97`** (todo el día sin commitear, esperando orden).
>
> ## CAMBIOS EJECUTADOS ↔ CORRIDAS (la 27ª entera, cada afirmación con su corrida)
> | Cambio | Corrida/juez | Resultado |
> |---|---|---|
> | Adopción authority+paquete (pieza) | confirmación `20260804_124145` vs `_120709` + gate R1 | ✅ IDENTICAS 20/20 · 5 supresiones conservación OK · 2 rollbacks · 11 `[ViewAuthority]` · **R1 exit 0 (Doc 70 −0 · Lay 84 +2 · Draft 88 +1)** — authority y supresión JUNTOS por primera vez |
> | Adopción sobre el CANARIO (faltaba) | A′ `20260804_132653` vs `_102155` pre-adopción | ✅ solo P014/P100 cambian — 2 supresiones nuevas de `Trasera` (conservación 7=7 · 10=10) · **P100 MEJORA en todo** (leader 84,6→57,7 · avisos 8→3) · **P014 Document +2** pero score 100→96 (cruce-línea nuevo) ⇒ **banco 4→5 rojos** |
> | **100.5.5**: estructura al contrato (Perfil INFORMA · PodaTardia PROPONE, criterio por nivel EN LAS SEÑALES) | B Soportación `_130736` vs A `_124145` · B canario `_131626` vs A′ `_132653` | ✅ **IDENTICAS 20/20 y 25/25** · `[ViewAuthority] estructura … celdas=recorte(paridad)` · atribución `Autoridad −Superior` ×10 · `Autoridad/Poda −Trasera` E01-E03 · caso 10 en suite · **flag OFF esperando orden** |
> | Datación de la deriva del canario | gate R1 sobre `_102155` · `_132653` · re-medida de la REF `20260731_141954` | ⚠️⚠️ Doc **71 vs base 75 (exit 3)** IDÉNTICO pre/post adopción ⇒ NO es de las adopciones. **La REF re-medida HOY da la base EXACTA (84·75·88·88, exit 0)** ⇒ código de medida estable, deriva REAL de dibujos: **P011 94→71 · P004 68→54** (coincide con tabla-OFF, cuyo lado Behaviour nunca se midió) |
> | P2 (criterio del clúster) + matiz `detalle_vistas` | análisis sobre `_120709`/`_111248` + fix observacional | ✅ INFORME Adenda 4: el clúster lo creó la PROPIA reasignación · densidad 5 % ≪ 0,35 (el umbral solo RELAJA, no es precondición) · miembros = los peores migrables (un detalle 1/3 sobrevive en Placa viga) · Statistic corregida (visible: P012 `detalle_vistas 1→0`) |
> | **100.5.5-R1**: supresión informada DENTRO del engine (señal propia) + ejecutor subordinado | B Soportación `20260804_141725` vs `_124145` · B canario `20260804_142652` vs `_132653` · gate R1 · banco | ✅ **`mutations_after_resolution = 0`** (0 `POST-resolución`, antes 5 y 2) · Soportación **Resumen idéntico plano a plano** · canario **IDENTICAS 25/25** · conservación 5/5 + 2/2 · Fijacion 80 `vistas 3 · detalle 0` · **gate R1 exit 0 (Doc 70 −0 · Lay 84 +2 · Draft 88 +1)** · banco = los mismos 5 rojos ⇒ **contrato cerrado sin alterar una sola cifra medida** |
>
> ## El informe de la 27ª-tarde, EN TRES COSAS SEPARADAS (marco del usuario)
> 1. ~~**CONTRATO ARQUITECTÓNICO — la mutación POST-resolución**~~ ✅ **ATRIBUIDA Y CERRADA EN
>    LA MISMA SESIÓN (100.5.5-R1)**: el escritor era el EJECUTOR de la supresión informada
>    (`DrawingLayoutHelpers` ~697, corría tras la resolución de ~553; las señales del engine
>    llevaban las propuestas de mudas pero NO `PartSuppressedViews` — la 100.5.4 nació
>    independiente del authority a propósito, 23ª, y al adoptarse JUNTOS quedó como escritor
>    residual). Corregido: la supresión entra como SEÑAL PROPIA (juez = matriz de cobertura, NO
>    el veto de aristas; Required y suelo sí) y el ejecutor queda subordinado ⇒ **ViewAuthority
>    es de nuevo el ÚLTIMO escritor**, `mutations_after_resolution = 0` MEDIDO. Ni
>    `MuteViewPruner` ni el criterio de estructura se tocaron. Detalle: ARQUITECTURA §25.4.1 y
>    **§25.5** · INFORME **Adenda 5**.
> 2. **REGRESIÓN MEDIDA — P014**: 100→96 con 3 warnings (cruce-línea de la re-producción a 3
>    vistas) = 5º rojo del banco. Conservación OK y Document +2. **Fila PROPIA en PENDIENTES,
>    separada del banco 99ª** (que sigue CONGELADO esperando al SheetPlan — no se mezclan).
> 3. **MEJORA COLATERAL — P100**: 7→3 warnings · leader 84,6→57,7 mm · cruces 1→0.
>
> Y el hallazgo de MEDIDA (independiente): la base R1 del canario está desfasada de los dibujos
> (Doc real 71 vs base 75; deriva P011 −23 · P004 −14 desde la ref 31-07; la ref re-medida hoy
> da la base EXACTA ⇒ código estable). Hasta decidirla: **todo gate R1 de canario se cierra
> plano a plano**.
>
> ## SIGUIENTES PASOS — EL ORDEN FIJADO POR EL USUARIO (pasos 1-2 EJECUTADOS en la 27ª)
> 1. ~~**100.5.5-R1 — corregir el CONTRATO**~~ ✅ **HECHA Y VERIFICADA (27ª cierre)**: la
>    supresión informada entra al engine como señal PROPIA (juez = matriz de cobertura, NO el
>    veto de aristas; Required y suelo sí la vetan) y el ejecutor de ~697 queda SUBORDINADO.
>    Criterio de supresión intacto · `MuteViewPruner` intacto · criterio de estructura intacto.
> 2. ~~**Comparar contra la evidencia anterior**~~ ✅ **LA CHECKLIST ENTERA, CUMPLIDA**
>    (B Soportación `20260804_141725` · B canario `20260804_142652`):
>    · **Gate principal `mutations_after_resolution = 0`** ✅ (0 `POST-resolución`; antes 5 y 2)
>    · Soportación **20/20** ✅ (`Resumen_Corrida.csv` idéntico plano a plano; la única
>      diferencia del comparador es 1 línea de log por 3 relanzamientos RPC — bug conocido)
>    · Canario **25/25** ✅ IDENTICAS · **P014** ✅ y **P100** ✅ sin cambio
>    · **Supresiones 5/5** ✅ (+2 en canario) · **Conservación** ✅ `conservacion=OK` en todas
>    · **Fijacion 80** ✅ `vistas 3 · detalle_vistas 0` (Lateral+Superior)
>    · **Gate R1 exit 0** ✅ con los números EXACTOS de la adopción (Doc 70 −0 · Lay 84 +2 ·
>      Draft 88 +1 · Beh 80) · banco con los mismos 5 rojos
>    ⇒ *el cambio arquitectónico no alteró gratuitamente ni una cifra del comportamiento medido.*
> 3. 🙋 **AQUÍ EMPIEZA LA PRÓXIMA SESIÓN — la orden sobre la 100.5.5**
>    (`EnableStructureCompositionAuthority`, GATEADA; paridad 20/20 + 25/25 en la tabla
>    GATEADOS de PENDIENTES). **R1 ha pasado ⇒ la base para adoptar estructura al contrato es
>    sólida**, como fijaste.
> 4. 🙋 Después → **base R1 del canario** (fila propia en GATEADOS) — totalmente SEPARADA de los
>    cuatro rojos de la 99ª: la tabla NO se reactiva antes de que el SheetPlan la vuelva a
>    referenciar. Y el **hallazgo 4** (`authority_conflict` falso, 1 línea + su corrida).
> 5. **100.5.6 — CHAPA al contrato** → después **SheetPlan (100.6)**, que además es el punto
>    que puede resolver de forma natural el problema del banco antiguo.
>
> **El marco (palabras del usuario)**: ya no se acumulan reglas de acotación — se cierra QUIÉN
> tiene autoridad para cada decisión y se eliminan los escritores residuales. La 100.5.5-R1
> debe demostrar precisamente eso.
> 🙋 Del usuario además: §7 de P100 (el triple cruce) · fichas §7 restantes · P019 ¿20+95≠100? ·
> ⚠️ **TODO el día 04-08 sin commitear sobre `796ff97`** (adopciones + 100.5.5 + docs — commit
> solo con tu orden).
>
> ## Estado de flags (cierre 27ª): `EnableViewPlanArbitration=true` · `EnableCompositionAuthority=true` ·
> `EnableInformedViewSuppression=true` · `EnableEmptyDetailRollback=true` (⚡ los 4 EN PRODUCCIÓN) ·
> **`EnableStructureCompositionAuthority=false` (✅ paridad positiva, esperando orden)** · resto del
> congelado 17ª INTACTO.
>
> ## 🧹 AUDITORÍA DOCUMENTAL COMPLETA (27ª — los 34 documentos, uno a uno)
> **Veredicto: NINGÚN plan es retirable todavía** — todos conservan una fase pendiente o una
> lección que solo vive ahí. El más cercano, `PLAN_EJECUCION_94.md`, es la **fuente única** de
> dos pendientes que PENDIENTES cita por nombre. *(El registro de documentos ya retirados en
> tandas anteriores —PLAN_REFACTOR · PLAN_CALIBRACION_AUTOMATICA · MAPA_RESULTADOS_NOCHE ·
> PLAN_SIGUIENTE_SESION · contexto_ausente— vive ahora en **CONTEXTO_HISTORICO §documentos
> retirados**, sección creada hoy.)*
> **Corregido en el acto**: 13 referencias rotas a una sección de PENDIENTES que la depuración de
> la 97ª eliminó · enlace roto en la cabecera de ARQUITECTURA · `HISTORIAL_TANDAS_2`→`_3` en la
> operativa de cierre · dos knobs FALSOS de ARQUITECTURA §7.2 (`LocalPressureCost` decía 0 con 60
> real · `ComfortDepthCostPerCm` 0 con 12) · detector 36/28→40/30 · banco 4→5 rojos · suite→83 ·
> la referencia de revalidación (ya no es lista fija: por proyecto y cercanía).
> **Lo que queda es marcado, no decisión**: PENDIENTES **§1.6 DEUDA DOCUMENTAL** (D1: enseñar al
> detector el formato de la tabla §7.2 — no cazó esos dos knobs, y esa salvaguarda existe justo
> para eso · D2/D3: sellar cuerpos de planes agotados y cabeceras de los RESUMEN_9x).
>
> **Mapa documental**: [PLAN_GOBIERNO_AUTORIDAD.md](PLAN_GOBIERNO_AUTORIDAD.md) (el orden único)
> · **ARQUITECTURA §25** (adopciones + vía estructura + los 3 hallazgos + **§25.5 el contrato
> cerrado**) · AUDITORIA_AUTORIDAD §27ª (el mapa tras las adopciones) ·
> [INFORME_100_5_4_SUPRESION.md](INFORME_100_5_4_SUPRESION.md) (**5 adendas**) · HISTORIAL_3 §27ª
> (los números de las 10 corridas del día) · PENDIENTES (GATEADOS + §1.6) · CONTEXTO (foto 04-08).

<details><summary>Punto de entrada anterior (giro a fabricación — ejecutado en las entregas 20ª-27ª)</summary>

> # ⏩ PUNTO DE ENTRADA (superado): **el giro a FABRICACIÓN — matriz de cobertura → DimensionPlan** (el camino de la Frontal pasa por ahí)
>
> ## La foto de 30 segundos (cierre 03-08 noche — sesión de las entregas 15ª-19ª COMPLETA)
> Build 0/0 · suite **83 bloques** · **⚡ 100.3 ADOPTADA Y CONFIRMADA en corrida** · 100.4 ✅ ·
> CompositionPlan+Purpose ✅ · ViewAuthorityEngine ✅ · **⛔ 100.5.3-v1 A/B NEGATIVA y revertida
> CON el hallazgo que ordena lo siguiente** · matriz de cobertura + DimensionPlanner sembrados
> (20ª). **COMMITEADO Y PUSHEADO: `796ff97`** (96ª-100ª-bis, 72 ficheros — orden del usuario
> 04-08). ⚠️ El hook saltó la CI por corrida activa: **correr `.\tools\CI.ps1` al quedar libre**.
>
> ## CAMBIOS EJECUTADOS ↔ RESULTADOS DE LAS CORRIDAS (lo uno frente a lo otro)
> | Cambio | Corrida/juez | Resultado |
> |---|---|---|
> | Traza `[Composicion]` en chapa+estructura (100.4) | `_134224` (canario) · `_135118` (Soportación) vs bases | ✅ 45/45 scores idénticos; mapa completo: chapa limpia (1 mutación/18) · estructura repartida por terreno (`Perfil/Politica −Superior` · `PodaTardia −Trasera`) · 0 `???` |
> | Árbitro 100.3 ON (adopción, tras veredicto visual del usuario) | `_152139` vs `_130913` + gate R1 | ✅ 20/20 idénticos · `ViewPlan +Superior` ×5 · **gate 80·70·87·82 EXACTO** ⇒ `EnableViewPlanArbitration=true` EN PRODUCCIÓN |
> | `EnableCompositionAuthority` v1 (100.5.3: engine compone la pieza + propuesta post-cotas, suelo 2) | `_153130` (B) vs `_152139` (A) + gate R1 | ⛔ **exit 3: Doc 70→69 · Lay 82→80** (score +4 — score-sube-Behaviour-baja) ⇒ v1 revertida. El ENGINE es correcto: 5 piezas idénticas al A · `Autoridad −Trasera` atribuida · **0 mutaciones POST-resolución (el 100.5.4 se cumplió de rebote)**. La regresión era de la **RE-PLANIFICACIÓN de rejilla** de las 12 recortadas por receta (A filtra dejando celdas; B re-repartía) — la v2 con paridad salió POSITIVA y el flag está **⚡ ADOPTADO en la 27ª (04-08)** |
> | Peldaño post-cotas (¿muere la Frontal?) | misma `_153130` | **0 propuestas**: ninguna vista queda muda por ancla — la Frontal LLEVA cotas (el dedup le asigna por importancia) ⇒ suprimirla exige REASIGNAR cotas = **DimensionPlan** |
>
> ## Los DOS hallazgos que ordenan la siguiente sesión
> 1. **El reparto de la hoja es una decisión de SheetPlan**, no un efecto colateral: conectar
>    autoridad de composición NO debe cambiar el layout de rebote. Re-prueba de 100.5.3: paridad
>    geométrica con el filtro, o SheetPlan (100.6) decidiendo el reparto A PROPÓSITO.
> 2. **El camino hacia la composición humana (Lateral+Superior, el veredicto del usuario) pasa
>    por las COTAS, no por las vistas**: la Frontal no está muda — hay que decidir QUÉ información
>    pertenece a cada vista y reasignar. Eso es la matriz de cobertura + DimensionPlan (pasos
>    9-10 del orden único de PLAN_GOBIERNO_AUTORIDAD).
>
> ## SIGUIENTES PASOS (en este orden — 20ª entrega: baseline CONGELADO, `CompositionAuthority`
> ## NO se reabre; el criterio-contrato de la Frontal en PLAN_GOBIERNO §20ª)
> 1. ~~Matriz de cobertura (paso 9)~~ ✅ **COMPLETA Y LEÍDA EN LAS 5 CORRIDAS** (04-08, 45+45
>    planos con 0 desviaciones de score): v1.1 Ø-o-radio validada · P100: envolventes X/Z (316)
>    sin cota = primera fila del «Delta-1» · Placa Riostra: envolventes Y/Z (148,5) ídem.
> 2. ~~DimensionPlanner + veredictos~~ ✅ **MEDIDOS POR PLANO** (`_094827`/`_095532`,
>    `dimension_plan_supresion` en Statistics): **Fijacion 80 — Superior NO suprimible (los
>    taladros la exigen) · Frontal suprimible-por-información con 5 cotas a MOVER** — el
>    criterio-contrato con sus dos columnas. ⚠️ **La refutación que ordena lo siguiente**:
>    `Lateral: suprimible=SÍ` contradice al humano (espesor) — la matriz aún no modela
>    «espesor/forma de pieza no-chapa» como exigencia de vista ⇒ **ningún veredicto es
>    ejecutable todavía**.
> 3. ~~Paralelos~~ ✅: `view_unique_information_pct` REAL en los `.metrics.csv` (66,7 % en las
>    piezas del conflicto · 0 % en DIN 125) · `tools\Watchdog-Corrida.ps1` (F28 reutilizable).
> 4. ~~(a) espesor/forma como característica~~ ✅ **HECHO Y VALIDADO (21ª, corridas
>    `_101449`/`_102155`, 45/45 idénticos)**: `AllowedViews` por eje + «espesor de placa»
>    (proporción ≥4) — **tras caer la Frontal, la Lateral queda PROTEGIDA POR DATO y la
>    composición mínima derivada es Lateral+Superior (Right+Top del humano)**; veredictos con
>    destinos (`Frontal → Superior+Lateral`). La elección entre los dos pares válidos es
>    preferencia del delineante (§7/minería), no dato.
>    ~~(b) reasignación cota-a-cota~~ ✅ **IMPLEMENTADA Y MEDIDA** (`[Reasignacion]`, A′
>    `_103744`): Fijacion 80 — Frontal 5 cotas → 1 con destino · **4 sin asociación (F5)** — el
>    bloqueo de la supresión ejecutable, ahora CUANTIFICADO. ~~(c) re-prueba 100.5.3~~ ✅
>    **POSITIVA** (B `_104618`: 20/20 idénticos · gate R1 EXACTO · 0 post-resolución ·
>    paridad en trazas) — **`EnableCompositionAuthority` OFF esperando TU ORDEN de adopción**
>    (criterio completo cumplido; al adoptar, el engine es el punto único de la ruta de pieza).
>    ~~(2) asociación por geometría~~ ✅ **RESUELTA solo-snapshot (22ª-bis, `_111248`)**: la
>    cadena valor→círculo→**arista compartida (`EdgeKey`)** deja Fijacion 80 en
>    **`Frontal: 5 cotas → 5 CON DESTINO · 0 sin asociación`** — la composición humana
>    (Lateral+Superior) es DERIVABLE de punta a punta con datos; la EJECUCIÓN de
>    supresión+movimiento sigue gateada (cambia salida ⇒ su A/B, tras adoptar el authority).
>    ~~A/B de EJECUCIÓN de la supresión (100.5.4)~~ ⛔✅ **CORRIDA Y REVERTIDA CON EL MECANISMO
>    VALIDADO AL 100 %** (B `_113352`: conservación OK 5/5 · Fijacion 80 físicamente en
>    Lateral+Superior con global 91→95 y layout +18 · 15 sin-supresión idénticos · gate R1
>    Doc 70→68 por UN solo plano — **cuyo eje documento cae 85→68, los números de la 98ª, CON
>    la composición humana**). INFORME completo:
>    [INFORME_100_5_4_SUPRESION.md](INFORME_100_5_4_SUPRESION.md).
>    ~~(1) entender el eje documento~~ ✅ **RESUELTO (24ª, sin tocar nada)**: el juez NO
>    penaliza la composición humana — los −17 son el **DETALLE de 1 cota** que el re-produce
>    creó (aspecto `detalles` 100→0; humano sin detalles) + el `balance` (humano asimétrico
>    V=32 vs B simétrico V=100). **Sin ese detalle, Document B ≈86 > A y el gate pasaba.**
>    ~~(2) el −4 del Pilar~~ ✅ causa INDEPENDIENTE: 2 `cruce-linea` del layout de 2 vistas.
>    Adenda completa: [INFORME_100_5_4_SUPRESION.md](INFORME_100_5_4_SUPRESION.md).
>    ~~la pregunta del DetailPlan~~ ✅ **RESUELTA CON EL LOG (25ª, adenda 2 del INFORME)**: la
>    rama es «DetailPlanner falla», con agravante — **el DETALLE A quedó VACÍO** (creado para un
>    clúster de 3 en Lateral; la migración fracasó completa por las guardias del migrador —
>    identidad de arista/punto anclable — y las 3 cotas se quedaron en su vista; `detalle=0`;
>    el propio `[E9-geom]` lo marca MUDA y nadie actúa). El −14,3 del juez lo causó una vista
>    vacía.
>    ~~Guardia de rollback + su A/B~~ ⭐⭐ **HECHA Y POSITIVA (26ª, B `20260804_120709`) —
>    100.5.4 COMPLETA**: TODOS los gates (integridad 0-vacíos · conservación 5/5 · Fijacion 80
>    documento 85 RECUPERADO + global 96 % mejor plano + L+S con `DetailCount=0` · 19/20 sin
>    salpicar · **R1 exit 0: Doc −0 · Lay +2 · Draft +1 · Beh +1**) — la primera A/B de cambio
>    real de composición que pasa el gate completo. Ambos flags OFF por P1.b.
>    **SIGUIENTE SESIÓN** *(ejecutada en la 27ª, 04-08 — resultados en línea)*:
>    1. ~~🙋 LA DECISIÓN GRANDE~~ ✅ **ADOPTADOS LOS DOS por orden del usuario (27ª)**:
>       `EnableCompositionAuthority` + el PAQUETE 100.5.4 (`EnableInformedViewSuppression` +
>       `EnableEmptyDetailRollback`). **Confirmación `20260804_124145` (primera corrida con
>       authority y supresión JUNTOS): IDENTICAS a `_120709` (20/20) · 5 supresiones con
>       conservación OK · 2 rollbacks · 11 trazas `[ViewAuthority]` · gate R1 exit 0 (Doc 70 −0
>       · Lay 84 +2 · Draft 88 +1 · Beh 80)** — predicción escrita antes y cumplida. Banco 99ª:
>       decisión del usuario = **esperar al SheetPlan**. Quedan del usuario: §7 P100 + fichas.
>    2. ~~P2~~ ✅ **RESUELTA EN ANÁLISIS** (INFORME Adenda 4): el clúster lo creó la PROPIA
>       reasignación (en A la Lateral llevaba 2 cotas); densidad 5 % ≪ 0,35 — el umbral solo
>       RELAJA el mínimo, no es precondición de creación; los miembros (lineales cortas) son los
>       peores migrables; un detalle 1/3 migrado sobrevive hoy (Placa viga) — palancas listadas
>       y GATEADAS, criterio del planner intacto.
>    3. ~~Matiz `detalle_vistas`~~ ✅ corregido como observación (el rollback retira la vista de
>       `_context.DetailViews`; inerte salvo rollback).
>    4. **SIGUIENTE de verdad: 100.5.5 (estructura al contrato — Soportación canario: el Perfil
>       pasa de mutador a señal) → 100.5.6 (chapa) → SheetPlan** (donde espera el banco 99ª).
> 5. 🙋 Decisión de la 99ª aún abierta (la CI la recuerda: banco ROJO en los 4 DECLARADOS de la
>    tabla): re-referenciar banco · reactivar tabla · o esperar al SheetPlan.
> 🙋 Del usuario: §7 de P100 (las 7 preguntas — llenan la columna «delineante» del triple cruce) ·
> fichas §7 restantes · P019 ¿20+95≠100? · ⚠️ lo posterior a `796ff97` está SIN commitear.
>
> ## Estado de flags (tras la 27ª, 04-08): `EnableViewPlanArbitration=true` (ADOPTADO) ·
> **`EnableCompositionAuthority=true` (⚡ ADOPTADO 27ª: paridad positiva + orden del usuario)** ·
> **`EnableInformedViewSuppression=true` + `EnableEmptyDetailRollback=true` (⚡ ADOPTADO 27ª como
> PAQUETE: A/B `_120709` con todos los gates + orden del usuario)** · resto del congelado 17ª
> INTACTO.
>
> **Mapa documental**: [PLAN_GOBIERNO_AUTORIDAD.md](PLAN_GOBIERNO_AUTORIDAD.md) (los 5 problemas
> + orden único + §19ª engine — LEER PRIMERO) · AUDITORIA_AUTORIDAD (§100.4 · §16ª-19ª) ·
> HISTORIAL_3 §100ª (los números de todas las corridas) · FICHAS_CANARIOS §P100 · CONTEXTO ·
> PENDIENTES (§F auditada · flags revertidos).

</details>

</details>

<details><summary>Punto de entrada anterior (adopción 100.3 + A/B authority, ejecutado el mismo 03-08)</summary>

> # ⏩ PUNTO DE ENTRADA (superado): **A/B del `EnableCompositionAuthority` (100.5.3) → el giro a FABRICACIÓN**
>
> ## ⚡ ADOPTADA LA 100.3 (03-08 tarde, orden del usuario tras su inspección visual)
> `EnableViewPlanArbitration = true` EN PRODUCCIÓN. Su veredicto sobre las 5 piezas: la Superior
> aporta (Required por geometría) · la Lateral se queda · **la Frontal SOBRA** (el humano compone
> Right+Top) — y quitarla NO era tarea del árbitro: es la propuesta que juzga el
> `ViewAuthorityEngine`. **100.5.3 IMPLEMENTADO** tras `EnableCompositionAuthority` (OFF): engine
> compone la pieza (suelo 2) + peldaño post-cotas que propone suprimir las mudas, juzgadas contra
> la información exclusiva. **Pendiente al cierre**: corrida de confirmación de la adopción +
> **A/B del authority en Soportación con gate R1** (¿muere la Frontal? ¿composición humana
> Lateral+Superior?) — Inventor estaba ocupado por el usuario; monitor armado.
>
> ## La foto de 30 segundos (cierre 03-08 tarde: 100.4 ✅ · no-regresión ✅ · CompositionPlan ✅ · ViewAuthorityEngine ✅)
> Build 0/0 · suite **81 bloques** · traza `[Composicion]` en las TRES rutas (pieza · chapa ·
> estructura) con **45/45 planos idénticos a sus bases** (corridas `_134224` · `_135118`) ·
> **check 2 de la adopción 100.3 CUMPLIDO** (`_142824`: árbitro ON e INERTE — 25/25 idénticos,
> 0 `ViewPlan +`; flag DEVUELTO a OFF, reversible) · `Core/Layout/CompositionPlan.cs` modelado
> con **Purpose por vista** (17ª entrega), alimentado desde `Resolve()`, SIN consumidores ·
> **`ViewAuthorityEngine` (19ª) IMPLEMENTADO**: la autoridad de resolución que unifica las 11
> señales tipadas → CompositionPlan con traza (perfil INFORMA · poda PROPONE y se juzga contra
> la info exclusiva · consistente con el árbitro por test) — candidata, sin consumidores; las
> rutas se conectan en 100.5.3-6 con A/B · F1/F2/F5/F7 auditados 🟡 con su consumidor declarado ·
> P100 promovido a canario de composición (FICHAS_CANARIOS §P100). Sin commits desde `e507f05`.
>
> ## 🙋 LO ÚNICO QUE BLOQUEA LA ADOPCIÓN 100.3: tu inspección visual de las 5 piezas
> (`_130913`: 403 · 405 · 407 · 402 Fijacion 80 · 404 — ¿Top era la decisión correcta? el humano
> de Fijacion 80 usa Right+Top). Los 4 criterios técnicos están cumplidos y medidos; una métrica
> perfecta no demuestra que la composición sea profesional. Con tu visto bueno: **la orden de
> adopción es tuya** (`EnableViewPlanArbitration=true`, hoy OFF y reversible).
>
> ## El orden congelado (16ª-17ª entregas, AUDITORIA §16ª-17ª): tras la adopción →
> **100.5.3** conectar PIEZAS al contrato CompositionPlan (la ruta con el árbitro positivo) →
> **100.5.4** demostrar que la composición no puede mutarse después → **100.5.5** estructura
> (Soportación = canario: `Required:Superior` vs `Perfil −Superior` es el caso real; la pregunta
> NO es mover la PodaTardia — es *¿por qué el Perfil tiene permiso para eliminar una vista
> requerida?*) → **100.5.6** chapa → después el giro a fabricación: **P100 triple cruce**
> (Motor/CompositionPlan/Delineante — tu §7 llena la columna humana; no hay plano humano de P100
> en el corpus) → **matriz de cobertura de información** (característica fabricable → vista →
> cota → referencia → ¿cubierta?) → **DimensionPlan** → solo entonces recalibrar Layout.
>
> ## Congelado de la 17ª (NO tocar): LocalPressureCost · HeatMap · P1.b · QaActionLoop · P2/P3 ·
> reglas específicas P010/P100/P019 · PodaTardia · optimizadores nuevos. Y no se instrumenta más
> autoridad salvo contradicción real.
>
> ## 🙋 Deberes del usuario: inspección visual 5 piezas (`_130913`) + orden de adopción · §7 de
> P100 (las 7 preguntas de composición de su ficha) · fichas §7 restantes · P019 ¿20+95≠100?
>
> **Mapa documental**: **[PLAN_GOBIERNO_AUTORIDAD.md](PLAN_GOBIERNO_AUTORIDAD.md)** (18ª entrega:
> los 5 problemas cotejados contra lo hecho + EL ORDEN ÚNICO — leerlo primero) ·
> AUDITORIA_AUTORIDAD (§100.4 + §16ª-17ª) · FICHAS_CANARIOS §P100 (triple cruce) ·
> HISTORIAL_3 §100ª · CONTEXTO (frente al día) · ARQUITECTURA §24.

</details>

<details><summary>Punto de entrada anterior (decisión 100.3 + 100.5, superado el mismo 03-08)</summary>

> # ⏩ PUNTO DE ENTRADA (superado): **decisión 100.3 + FASE 100.5 (CompositionPlan)**
>
> ## La foto de 30 segundos (cierre 03-08 tarde, 100.4 EJECUTADA)
> Build 0/0 · suite **79 bloques** · **la 100.4 está HECHA la misma tarde del handoff**: traza
> `[Composicion]` en las TRES rutas (pieza · chapa · estructura), corridas `20260803_134224`
> (canario) y `20260803_135118` (Soportación), **45/45 planos con score idéntico a sus bases**
> (`_124353` · `_125543`) — observación pura demostrada. Sin commits desde `e507f05`.
>
> ## ⭐ Lo que la 100.4 midió (mapa completo en AUDITORIA_AUTORIDAD §FASE 100.4):
> · **Chapa = la ruta LIMPIA**: la clasificación (Flat/Bent/Complex) es la única autoridad de
>   arranque (receta/taladros/E9 no aplican por construcción); único mutador medido: **P008
>   `Escalada +Desarrollo B`** (gemelo por saturación, 1 de 18). Duplicidad LATENTE: la palanca
>   de detalles agresivos tiene dos brazos (escalada-chapa ×3 · bucle QA ×0 hoy).
> · **Estructura = autoridad REPARTIDA POR TERRENO, sin conflicto por-plano**: Soportación —
>   `Perfil/Politica −Superior` 10/10 (era el PERFIL: sin `consumo_delineante`); canario —
>   `PodaTardia −Trasera` en E01·E02·E03 (el conjunto la conserva: criterio por nivel). Tres
>   módulos con capacidad efectiva (Perfil/Política · Pruner tardío · Sección latente) y ninguno
>   conoce a los otros. El caso C (decisión-contra-Required) NO existe aquí: nadie declara
>   Required en estructura todavía.
> · **0 `???` en 45 planos** — ningún decisor de composición fuera del mapa. Las 12 piezas de
>   Soportación reprodujeron EXACTO el cruce de la 100.2 (`Receta −Superior · −Trasera`).
> · ⚠️ Etiquetas: en las corridas de hoy la traza de estructura dice `Politica −X`; el código ya
>   emite `Perfil/Politica −X` (corrección medida: era el perfil, no el conocimiento).
>
> ## 🙋 La DECISIÓN pendiente del usuario (criterio CERRADO desde la 100.3, sin mezclar con 100.5):
> adoptar `EnableViewPlanArbitration` tras los 2 checks: **inspección visual de las 5 piezas del
> árbitro** (`_130913`; el humano de Fijacion 80 usa Right+Top) y **canario de no-regresión con
> flag ON** (el árbitro debe ser INERTE sin receta — la corrida `_134224` de hoy vale como base
> fresca). Con los dos confirmados: dar la orden y activar.
>
> ## La 100.5 (siguiente trabajo): CompositionPlan único
> Con el mapa completo de las 3 rutas, diseñar el plan de composición que consolida los decisores
> OBSERVADOS (pieza: Receta/Taladros/E9/árbitro · chapa: clasificación+gemelo · estructura:
> Perfil/Pruner/Sección) en señales sobre una sola autoridad — el patrón de la 100.3: los módulos
> INFORMAN (Preferred/Required/propuesta), uno RESUELVE con motivo. ⛔ Sin eliminar autoridad sin
> demostrar traslado por trace (regla congelada 13ª) y con el gate de 6 preguntas antes de
> cualquier código.
>
> ## Congelado (intacto): LocalPressureCost · SpacePressure · SheetHeatMap-política · P1.b ·
> QaActionLoop · P2/P3 · reglas específicas por plano · optimizador (moratoria).
>
> ## 🙋 Deberes del usuario pendientes: los 2 checks de adopción 100.3 (arriba) · fichas §7
> restantes · verificación P019 ¿20+95≠100?
>
> **Mapa documental**: CONTEXTO (foto 03-08) · ARQUITECTURA §24 (traza 3 rutas) ·
> AUDITORIA_AUTORIDAD **§FASE 100.4** (el mapa nuevo) · HISTORIAL_3 §100ª · RESUMEN_98_Y_PLAN_99.

</details>

<details><summary>Punto de entrada anterior (100.4, ejecutado el mismo 03-08)</summary>

> # ⏩ PUNTO DE ENTRADA (próxima sesión): **FASE 100.4 — mapa de autoridad de CHAPA y ESTRUCTURA**
>
> ## La foto de 30 segundos (cierre 03-08, tandas 98ª-100ª)
> Build 0/0 · suite **79 bloques** · detector 36 flags/28 docs limpio · banco **25 planos** con
> rojo EXPERIMENTAL declarado en 4 (tabla de pieza desactivada por orden) · gate R1 armado en los
> 3 proyectos · TODOS los flags experimentales OFF con su medida · sin commits desde `e507f05`.
>
> ## ⭐⭐ Lo que la 100.3 dejó demostrado (15ª entrega — la conclusión NO es el R1):
> **«La misma decisión conceptual (Top) puede obtenerse SIN degradar Document cuando se resuelve
> en la capa correcta»** — la regla de capas, validada experimentalmente. Las seis evidencias:
> Required preservado 5/5 (la geometría ya no puede ser anulada por la Receta) · Preferred 12/12
> (cero conocimiento perdido) · 0 mutaciones posteriores (existe un punto de autoridad real) ·
> R1 = línea base exacta (la mejora no se compró al juez conceptual) · **Fijacion 80 Doc 85→85
> donde el parche de la 98ª costaba −17** (el parche actuaba en capa equivocada) · explicabilidad
> por vista (la decisión deja de ser consecuencia opaca del layout).
> Y la distinción a conservar: **P1.b demostró que mejor composición MEJORA el resultado; 100.3
> demuestra CÓMO se toma una decisión de composición sin contaminar otra capa** — evidencias
> distintas y complementarias.
>
> ## 🎯 100.3 = POSITIVO / OFF / CANDIDATO A ADOPCIÓN — criterio CERRADO (no esperar a 100.4):
> ✅ 5/5 Required preservados · ✅ 12/12 Preferred conservados · ✅ 0 mutaciones posteriores ·
> ✅ R1 sin empeorar · 🙋 **inspección visual de las 5 piezas** (¿Top era la decisión correcta?
> — el humano de Fijacion 80 usa Right+Top) · ⏳ **control de no-regresión en canarios fuera del
> conflicto** (canario con flag ON: el árbitro debe ser INERTE — sin receta no hay conflicto).
> Con los dos pendientes confirmados: **dar la orden y activar** — sin mezclarlo con 100.4.
>
> ## La 100.4 (siguiente trabajo): SOLO mapa, sin tocar código de comportamiento
> La única pregunta: *¿quién puede modificar la composición después de determinarse el ViewPlan?*
> — sobre CHAPA (P010 · P004 · P019: composición por clasificación Flat/Bent + gemelo + detalles
> agresivos) y ESTRUCTURA (E0x del canario y Soportación: rejilla estándar + **MuteViewPruner
> tardío**, su mutador conocido). Mismo método que la 100.2: instrumentar traza → corridas →
> mutaciones atribuidas → complementación vs mutación → mapa en AUDITORIA_AUTORIDAD. ⛔ El
> objetivo NO es que chapa/estructura usen `Resolve()` todavía: es demostrar dónde están sus
> decisores y si existe la misma autoridad duplicada.
>
> ## Formulación disciplinada (no inflar el éxito)
> «ViewPlan ha demostrado ser una autoridad de resolución VÁLIDA para la ruta de piezas que
> atraviesa `ComputePartGridCells`». **«Autoridad única» es una afirmación que los datos aún no
> soportan** — la soportarán (o no) las trazas de la 100.4.
>
> ## Congelado (intacto): LocalPressureCost · SpacePressure · SheetHeatMap-política · P1.b ·
> QaActionLoop · P2/P3 · reglas específicas por plano · optimizador (moratoria).
>
> ## 🙋 Deberes del usuario pendientes: inspección visual de las 5 piezas del árbitro (`_130913`)
> · fichas §7 restantes · verificación P019 ¿20+95≠100? · decisión de adopción 100.3 tras los checks.
>
> **Mapa documental**: CONTEXTO (foto 03-08) · ARQUITECTURA §24 · AUDITORIA_AUTORIDAD (mapa vivo)
> · RESUMEN_98_Y_PLAN_99 (las 15 entregas) · HISTORIAL_3 · REVISION_VISUAL + FICHAS_CANARIOS.

</details>

<details><summary>Estado intermedio de la 100ª (histórico)</summary>

> # ⏩ ESTADO (100ª en curso, 03-08 tarde): 100.1 ✅ · 100.2 ✅ · **100.3 A/B en cierre**
> El mapa (100.2): con flags vigentes la **Receta es el ÚNICO mutador** y **5/12 piezas de
> Soportación contradicen un Required declarado** (caso C real, Fijacion 80 incluida).
> El árbitro (100.3, `ViewPlanner.Resolve`) ya corrió su brazo B: actúa EXACTO en las 5
> (`ViewPlan +Superior`), receta viva en las 12, resolución explicable
> (`required_preserved=YES · preferred_applied=YES`). Falta el veredicto del gate R1
> (decisiones+comparar del brazo `20260803_130913` vs base `_125543`). Después: 100.4 trazas
> chapa/estructura → 100.5 CompositionPlan → 100.6 SheetPlan. Doc al día: CONTEXTO foto 03-08 ·
> ARQUITECTURA **§24** · HISTORIAL_3 §100ª · AUDITORIA (mapa vivo).

</details>

<details><summary>Punto de entrada anterior (100ª, apertura)</summary>

> # ⏩ PUNTO DE ENTRADA (100ª): **[RESUMEN_98_Y_PLAN_99.md](RESUMEN_98_Y_PLAN_99.md) §FASE 100**
> La FASE 99 está CERRADA (los 7 pasos con veredicto). La 100ª = **AUTORIDAD DE COMPOSICIÓN**:
> 1) unificar los 5 decisores (instrumento: `[Composicion]`) → 2) ViewPlan único dueño →
> 3) SheetPlan formal → 4) zonas VÁLIDAS («libre ≠ válido») → 5) P1.b profesional → 6) re-A/B
> taladros/detalles. Regla congelada: *ningún optimizador soluciona por geometría una decisión de
> capa superior* (PENDIENTES §7). ⭐ P1.b midió +9 en P010 (leader 237→186) SIN adoptarse — la
> evidencia de composición. 🙋 Del usuario: **[FICHAS_CANARIOS.md](FICHAS_CANARIOS.md)** (lado
> motor pre-rellenado; la §7 de cada ficha es la pregunta que importa).

</details>

<details><summary>Punto de entrada anterior (99ª)</summary>

> # ⏩ PUNTO DE ENTRADA (99ª): **[RESUMEN_98_Y_PLAN_99.md](RESUMEN_98_Y_PLAN_99.md)**
> Todo lo implementado, descartado (con su medida) y pendiente (con su gate) de la 98ª. Doctrina:
> **observar antes de restringir** + **moratoria sobre el optimizador**.
> **El orden de la 99ª está fijado por el usuario** (§⭐ del resumen): 1) orientaciones de vista
> en el extractor (el eje `vistas` del comparador es CIEGO a intercambios) → 2) observación
> humano-vs-motor de taladros → 3) `ViewRequirement` + ViewPlan → 4) re-A/B de taladros como
> COMPOSICIÓN → 5) solo entonces P1.b/P2/P3. El gate R1 disparó su primer rechazo real (taladros:
> media −2 escondía −17 en Fijacion 80).

</details>

<details><summary>Actualización de media sesión (98ª, histórico)</summary>

> # ⏩ ESTADO 98ª EN CURSO (03-08) — actualización de media sesión
>
> **Los pasos 0.1/0.2/0.3 del [PLAN_EJECUCION_98.md](PLAN_EJECUCION_98.md) están CERRADOS** (los
> tres con predicción escrita): contrato de fila ⛔ NEGATIVO revertido (cruces E01 8→11) · reglas
> de ancla ✅ ADOPTADAS (banco **regenerado** desde `20260731_141954`, 25 planos, verde; gate R1
> del canario ARMADO: 84·75·88·88) · umbral de ancla ✅ **3,0 calibrado por descarte** (la unión
> fue insensible al rango 1,5-4,5).
>
> ⭐ **El foco lo movió el usuario a FABRICACIÓN (limpieza/perfección de cotas), con dos planes
> suyos integrados**: [PLAN_SEPARACION_PLANNER_LAYOUT.md](PLAN_SEPARACION_PLANNER_LAYOUT.md)
> (las 6 capas cotejadas contra el código) y la doctrina **«observar antes de restringir»** —
> que paró a tiempo el «PRO-\* al coste»: medido sobre los **227 planos humanos**
> (`--pro-corpus`, verbo nuevo), **ninguna regla PRO separa humano-limpio/motor-sucio**
> (familias 43 % humano vs 52 % motor · jerarquía ¡32 % vs 4 %! · desalineadas 44 % vs 0 %) ⇒
> cerrado en negativo. El gap real con el delineante es la **LONGITUD** (leader ~40 mm vs 70+).
>
> ⛔ **A/B alcance+gradiente CERRADA EN NEGATIVO** (2 corridas, predicciones escritas): la
> auxiliar de 29,4 cm de P010 NO se mueve ni con alcance 19,2 cm + confort ×3 — **bloqueo
> GEOMÉTRICO** (3ª confirmación de H2: composición). Knobs revertidos a 12.
> ⭐ **El testigo pasa al DETALLE**: 3er plan del usuario integrado —
> **[PLAN_DETALLE_DELINEANTE.md](PLAN_DETALLE_DELINEANTE.md)** — con P1 =
> **`DetailPlacementPlanner`** (el DÓNDE del detalle, preferencia con vía de escape) como
> siguiente implementación. **Después**: taladros (0.4) · agrupaciones (0.5, Soportación) · E9.
>
> Detalle completo: HISTORIAL **§98ª** · ARQUITECTURA **§23** · conocimiento **§6.12** ·
> PLAN_LEGIBILIDAD **§2-sexies** · CONTEXTO tabla ⛔ (+2).

</details>

<details><summary>Punto de entrada original de la 98ª (cerrado en su mayor parte)</summary>

> El paso a paso, y empieza por lo que más importa: **los cinco reverts de la 97ª con qué tendría que
> cambiar para volver a probar cada uno**. El contexto (lo hecho y por qué) está en
> **[RESUMEN_97_Y_PLAN_98.md](RESUMEN_97_Y_PLAN_98.md)**; el inventario depurado, en
> [PENDIENTES.md](PENDIENTES.md).
>
> **Orden de los pasos**: contrato de fila (A/B) → calibrar el umbral de ancla → taladros (A/B) →
> **agrupaciones** → E9 re-medido → PRO-\* al coste → auditoría (R2/R3/R5/R6-R7).

</details>
>
> **Los cuatro titulares de la 97ª:**
> · ✅ **La poda de la 96ª, medida PLANO A PLANO**: el «+1» era efecto real atribuido (+3/+2/+3 en
>   los 3 planos podados) — pero dejando ≤2 ortogonales daña (**−8**, −5) y la media lo escondía.
>   **SUELO ≥3 adoptado**, con dos predicciones escritas antes de medir y cumplidas al punto.
> · ⛔ **Dos afirmaciones de la 96ª eran falsas**: la poda NO re-planificaba nada (el regrid era
>   inalcanzable con E9 OFF) y **el QA era CIEGO a la poda** (informe construido antes de podar ⇒ su
>   «banco verde» no era evidencia).
> · ⭐ **El ORDEN del usuario implementado**: extraer cotas → clasificar por vista → descartar mudas
>   → COLOCAR. Rejilla estándar para N vistas nueva (montaje/conjunto). La v1 (regenerar cotas) la
>   **tumbaron dos jueces** — pierde cotas de unión; la v2 (**mover, no recrear**) quedó con su A/B
>   lanzada. Taladros cableados en composición + atribución del Ø (A/B pendiente).
> · ⭐ **`agrupaciones` suspende en los TRES proyectos** (63·57·52; humano repite 37 % de cotas, el
>   motor 12,5 %): palanca expuesta `MaxCopiesPerDimensionValue`. Y 3ª pasada del detector: **5
>   afirmaciones falsas de knobs corregidas** en los .md.
>
> **Estado**: build 0/0 · suite **75 bloques** · CI TODO OK · `e507f05` **SIN PUSHEAR**; 96ª y 97ª
> **sin commitear**.

<details><summary>Punto de entrada anterior (97ª)</summary>

> # ⏩ PUNTO DE ENTRADA (97ª): **[RESUMEN_96_Y_PLAN_97.md](RESUMEN_96_Y_PLAN_97.md)**
> Lo hecho en la 96ª y los pasos de la 97ª en orden. **Empezar por P1**: confirmar la poda de vistas
> mudas en el Depósito — se adoptó con **+1 punto sobre un solo proyecto**, que es el ruido declarado.
>
> **Los tres titulares de la 96ª:**
> · ✅ **Comparador de Behaviour REPARADO**: emparejaba 4 de 11 planos y comparaba el conjunto SIN
>   cotas. Líneas base re-medidas; **R1 revalidado 4/4**. Murió la cifra «0 cotas de conjunto vs 46»:
>   son **32 vs 46**.
> · ⛔ **Coste de confort: H1 REFUTADA, H2 CONFIRMADA.** Triplicar el precio no movió el defecto ni un
>   milímetro (leader de P010: 237,2 → 237,2). La restricción es el **alcance** (9,6 cm contra 23,7)
>   ⇒ el frente de legibilidad es de **COMPOSICIÓN**.
> · ✅ **PODA DE VISTAS MUDAS — primera A/B positiva**: criterio por NIVEL (montaje→cotas,
>   conjunto→elementos). Document 74→**75**, banco verde. Funciona donde E9 falló porque poda
>   **después** de acotar y **re-planifica la rejilla** en vez de dejar huecos.
>   ⚠️ *Corregido en la 97ª: ni re-planificaba (regrid inalcanzable) ni el banco podía verla (QA
>   ciego). Los números eran válidos; la explicación causal, no.*
>
> **Estado**: build 0/0 · suite **74 bloques** · banco verde · `e507f05` **SIN PUSHEAR** y la 96ª
> **sin commitear**.

</details>

<details><summary>Punto de entrada anterior (95ª)</summary>

> # ⏩ PUNTO DE ENTRADA (95ª): **[RESUMEN_94_Y_PLAN_95.md](RESUMEN_94_Y_PLAN_95.md)**
> Todo lo hecho en la 94ª y **los pasos de la 95ª en orden**. Con ese documento y
> **[auditoria/AUDIT_FINAL.md](auditoria/AUDIT_FINAL.md)** se arranca sin leer nada más.
>
> **Lo que hay que saber en 30 segundos:**
> · **PASO 0 del plan 94 ✅**: los dos detectores ya corren en `CI.ps1`, probados **por su lado malo**
>   (flag contradictorio y corpus con la legenda permutada ⇒ CI en rojo las dos veces). Y se cerró un
>   agujero del propio CI: la suite corría con `--no-build` sobre un proyecto que **no está en la .sln**.
> · **PASO 1 (E9) ⛔ CERRADO EN NEGATIVO**, con la corrección buena y el hallazgo grande:
>   **quitar vistas SUBE el score y ALEJA del delineante** (Document 77→72/74, Layout 88→**73**). Plan C
>   descartado con medida; **Plan B** (re-planificar la rejilla para N vistas) es lo único que queda:
>   6 puntos de Layout (re-medido en la 96a; eran "15" con el comparador roto) en juego.
> · **AUDITORÍA INTEGRAL ✅**: 15 entregables en `documentacion/auditoria/`. **0 P0** · **3 P1** ·
>   gates E y F **PASS**, C y D **FAIL**. El primer paso de la 95ª es **R1: meter el Behaviour en el
>   gate del banco** — dos A/B ya medidas lo habrían necesitado y se salvaron por lectura humana.
> · **Estado**: build 0/0 · suite 70 bloques · banco verde · framework 89/0/1 · **CI TODO OK** ·
>   **sin commitear** sobre `8884982`.

</details>

> ## ➡️ Plan de ejecución vigente (94ª, con PASO 0 y PASO 1 ya cerrados): **[PLAN_EJECUCION_94.md](PLAN_EJECUCION_94.md)**
> Empieza por su §🚦 EMPEZAR AQUÍ: qué leer (5 documentos, 15 min), cómo verificar la salud del árbol
> (CI + los dos detectores) y por dónde arrancar. Cubre los dos frentes nuevos —**vistas innecesarias
> (E9)** y **cotas apretadas**— más todo el inventario pendiente, cada paso con su criterio de
> aceptación y su forma de medirlo.

## 🌃 93ª-octies (30-07, cierre) — LEER PRIMERO

> **ALIGN A1 ✅ CERRADO Y VALIDADO**: cobertura cota↔arista generalizada a **rectas** con los tres
> niveles de certeza (N1 construcción · N2 intent · N3 proximidad, que **nunca** se presenta como
> hecho). Medido en el canario (banco verde, **0 regresiones**): **46 % de cotas lineales con enlace
> EXACTO** (N1=3 · N2=3 · N3=0 · sin enlace 7). Detalle: ARQUITECTURA §21 · PENDIENTES §ALIGN-A1.
>
> **E9 ⛔ REVERTIDO, con el hallazgo más útil del día**: el **arranque mínimo GANA** (2,50 vistas y
> score **96,45** frente a 3,00 / 96,05 de la referencia — media vista por plano no aportaba nada),
> pero el **crecimiento** devuelve el plano a 3 vistas y baja a 95,85 (mínimo 86). Causa identificada:
> la señal «cotas sin vista» se medía por contención estricta del texto en la caja de la vista, y el
> optimizador saca textos fuera **legítimamente**. Antes de reintentarlo: atribuir con
> `SnapshotQueries.OwnerViewIndex`, o **adoptar solo el arranque reducido**, que ya mide mejor.
>
> **Tres salvaguardas nuevas, las tres estrenadas**:
> · **Observabilidad del consumo** (`consumo_delineante` + log) — porque *un flag ON no es un flag que
>   actúa*, y hoy eso costó dos A/B.
> · **`--cotejar-conocimiento`** — cruza recetas ↔ minado estratificado (mismo corpus, caminos
>   distintos): **17 grupos, 0 discrepancias**. Habría cazado la legenda permutada el primer día.
> · **`tools\Flags-Obsoletos.ps1`** — **24 flags, 0 contradicciones** (nació porque un comentario
>   caducado dirigió mal un plan externo).
>
> **⛔ CONOCIMIENTO DESCARTADO**: registro único en CONTEXTO — diez piezas que ya **no pueden usarse
> para decidir** (la sección «88 % en Tolvas» era la ISO · «la iso no va en fabricación» · DELTA-3 ·
> niveles pre-D7b · el canario como control de recetas · los Behaviour anteriores al 30-07…). Si un
> dato de esa tabla aparece en cualquier documento o comentario, **gana la tabla**.
>
> **Estado**: build 0/0 · suite **70 bloques** verde · banco verde con J2 ON · **sin commitear**.

## 📍 ESTADO DEL PROYECTO al cierre del 30-07 (leer esto primero, 60 segundos)

**Qué es**: motor de documentación técnica automática para Inventor 2027 — de un `.iam` salen planos de
conjunto, estructura y pieza, con acotado, layout optimizado, QA con score y Excel de listado.

**Dónde está hoy**, en una frase por capa:

| Capa | Estado |
|---|---|
| **Generación** | Sólida y calibrada: score medio 96 en Soportación, mínimo 88; banco de 24 planos VERDE; el Inkjet (117 planos) TERMINA en 3h30 |
| **Jueces** | Cuatro: `--banco` (mantener-o-mejorar) · `--validacion` (89 pass / 0 fail / 1 skip) · Behaviour vs delineante (**82 %** global) · métricas de presentación. **Gate normativo J2 DURO ACTIVO** |
| **Conocimiento** | 108 políticas (68 familia/global + **40 de estrato**) · 15 recetas de vistas por estrato · 1.732 fichas de modelo · 541 hechos validados · 176 digests limpios |
| **Criterio del delineante** | Fases **E y D CERRADAS** (estrato + delta explicado con productor automático). Fase P (principios) bloqueada por CAUSALIDAD: 0 % de hechos con porqué |
| **Lo que falta para «acotar como el delineante»** | Reordenar la generación a **dos pasadas** (planificar → ejecutar) y **ALIGN A1** (generar las cotas que faltan). Ambos con su medida ya tomada |

**Las tres cosas que hoy sabemos y ayer no**:
1. El motor **acota DE MENOS** que el delineante (3,5 vs 8,3) ⇒ **un techo de cotas lo ALEJA**: la A/B
   del presupuesto por receta salió NEGATIVA (Behaviour 83→80) y está revertida.
2. **Casi todos los planos llevan 1-4 vistas ortogonales sin una sola cota** (medida de E9).
3. **El canario 14142 no puede validar recetas** (no tiene: 11 planos, ninguno llega al soporte 8), y
   **Depósitos —el caso que más enseña— tampoco tiene receta en ningún nivel**.

**Disciplina que gobierna todo**: nada que cambie la salida se adopta sin A/B con banco + jueces ·
ningún número se inventa (D7) · lo que no se mide, no se afirma · sin commits sin orden.

## 🌇 93ª-septies (30-07, tarde) — LEER PRIMERO

> **Detalle completo**: HISTORIAL §93ª-septies · ARQUITECTURA §19 · conocimiento.md **§6.10** ·
> PENDIENTES §🆕 93ª-septies · PLAN_SIGUIENTE_SESION.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)* (pasos 1 y 2
> marcados HECHOS).
>
> **EJECUTADO el handoff de la mañana, los pasos 1 y 2 del plan**:
> · **PASO 1 ✅ CRIT-D tiene productor**: `CriterionDeltaProducer` + `DeltaRuleCatalog`
>   (DELTA-1..5 **declaradas**, nunca deducidas por el código) cableado en `--comparar-decisiones`
>   → `criterion-deltas.json` + informe con el **% de diferencia SIN explicar**. Medido en 4
>   corridas: DELTA-1 ×5 planos, DELTA-2 ×3, DELTA-4 en Depósito y Tolva. Los deltas dejan de
>   escribirse a mano.
> · **PASO 2 ✅ gate J2 DURO ENCENDIDO** (`EnforceNormativeGate = true`): 0/25 violaciones en la
>   referencia ⇒ banco **verde con el gate ON**; el Depósito (fuera del banco) sí trae 2 violaciones
>   corregibles, que es el trabajo que el gate debe hacer.
> · **CI formal ✅** (`.\tools\CI.ps1 -Corrida 20260730_101244`): build 0/0 · suite 69 bloques ·
>   banco verde · framework **89 pass / 0 fail / 1 skip**.
>
> ⛔ **HALLAZGO QUE CORRIGE CONOCIMIENTO YA ESCRITO** (conocimiento.md §6.10): el minero
> `--minar-estratificado` leía el array de vistas del digest con la **legenda PERMUTADA** (`v` es
> `[total, orto, detalles, iso, secciones]`) → minaba `uso-iso` de los detalles y `uso-seccion` de
> las isos, y además descartaba **8 de 176** digests en silencio (los planos sin tabla). Corregido y
> re-medido: **85 patrones, 65 finos, 6 contradicciones**. Consecuencias: «la sección es el idioma
> del oficio (88 % en Tolvas)» **es falso** —ese 88 % es la ISO; la sección real en fabricación es
> 0-17 %—, **DELTA-3 se queda sin evidencia** y **DELTA-2 se matiza** (la iso depende de la FAMILIA:
> Tolvas 88 % sí, Estructuras 32-49 % no). **Las recetas adoptadas NO estaban contaminadas** (se
> minan de campos con nombre) y ninguna decisión de generación dependía del array.
>
> **Árbol SIN COMMITEAR** sobre `1eae251` (7 ficheros: 1 nuevo de Core, Program.cs, QualityBaseline,
> tests y 4 .md) · build 0/0 · suite verde · banco verde · CI verde.
>
> **Y DESPUÉS, por el inventario de deuda** (levantado barriendo las 244 clases del código, no los
> .md — tabla en PLAN_SIGUIENTE_SESION §INVENTARIO):
> · **Prioridad 1 ✅ ALIGN A0-bis — POSITIVO**: en NUESTROS planos el puente cota→modelo existe
>   (**50/69 = 72 %**, con `Edge`/`Face` reales) frente al 0/338 del corpus manual. **Conjuntos
>   acotados 100 % ⇒ N2 viable**; **piezas 32 % ⇒ en piezas manda N1** (los intents de *Retrieve*
>   traen `Geometry` null). La **identidad estable sigue en 0/50** ⇒ entre sesiones no hay identidad.
>   **A1 desbloqueado.** (INVENTOR_BUGS §ALIGN-A0bis · PLAN_ALIGNMENT_ENGINE §1.4)
> · **Prioridad 2 🟡 MINEROS-ESTRATO, 1 de 4**: `DraftingPatternMiner` emite a tres alcances +
>   `ResolveMasEspecifica` (por especificidad, no por prioridad) + consumo tras
>   `EnableStratumPolicies` (**OFF**, idéntico por construcción). **Medido: 40 patrones de estrato,
>   10 CONTRADICEN a su familia** (conocimiento.md §6.9-bis) ⇒ criterio de aceptación cumplido.
>   ⭐ Y eso **corrige una lectura de esta misma sesión**: la sección de pieza SÍ tiene criterio real
>   —`Estructuras×fab×Placa×simple` secciona el **92 %**—; DELTA-3 tenía el EJE equivocado (tipo de
>   pieza, no geometría interior). El `politicas.json` de la raíz NO se tocó (verificado por hash).
>
> · **Firma cognitiva de `politicas.json`** (lectura del 2º analista, conocimiento.md §6.9-ter) — dos
>   consecuencias APLICADAS: (a) el eje `semántica` del juez **dejaba de medir y regalaba un eje**
>   (0 de 218 planos con toleradas, 4 con roscas) → ahora se **omite si ninguno de los dos lados
>   tiene señal**; medido: Drafting 90→**89 %**, Behaviour 83→**82 %** ⚠️ los históricos son ~1 punto
>   optimistas. (b) Una política **`Provisional` (67 %) decidía igual que una `Active`** y no se veía:
>   la explicabilidad ya lo **declara** («iso=sí (67 %, Provisional)»). Dejar de consumirlas cambia
>   la salida ⇒ su A/B (PENDIENTES §POLÍTICA-PROVISIONAL).
>
> · **A/B del presupuesto por receta (`EnableRecipeBudget`): ⛔ NEGATIVA y REVERTIDA.** Soportación:
>   score neutro (96,0→96,2) pero **Behaviour 83→80 %** (Document 77→71). Coherente con DELTA-1 — el
>   motor ya acota DE MENOS (3,5 vs 8,3), así que un TECHO solo lo aleja: **la mediana del estrato es
>   un OBJETIVO, no un techo**. Acercarse exige GENERAR las cotas que faltan (ALIGN A1/F24).
> · ⚠️ **Regla nueva: el canario NO sirve para A/B de recetas.** `14142-9077-301` no tiene receta de
>   familia (11 planos = 6+4+1, ninguno llega al soporte 8) ⇒ la prueba sale «idéntica» porque el
>   mecanismo **no actúa**. Esas A/B van en Estructuras / Tolvas / Diseño mecánico. Y **Depósitos, el
>   outlier más informativo, tampoco tiene receta en ningún nivel**.
> · **El orden de la generación, analizado contra el código**: de los 6 pasos que propuso el analista,
>   **cuatro ya estaban hechos** y `EnableGlobalViewAssignment` (su «paso 1 de 1 minuto») **llevaba ON
>   desde la 79ª** — lo que engañaba era un comentario obsoleto del propio código, ya corregido. El
>   único trabajo real es **reordenar a dos pasadas** (planificar → ejecutar), y E9 ya le puso número.
>
> · **A/B de `EnableStratumPolicies`: ⛔ SIN EFECTO MEDIBLE y revertida.** Con las 40 políticas de
>   estrato en la raíz (control: las 68 de familia/global **idénticas**, verificadas una a una),
>   **0 de 20 planos cambian** y el score medio es el mismo (96,05). Dos causas: (a) en **PIEZA las
>   políticas de estrato son REDUNDANTES** —compone `EffectiveViewsForLevel`, que decide por RECETA y
>   no consulta políticas—; (b) el puente pedía el **nivel equivocado** (sus llamadores son el camino
>   de conjunto/estructura). Corregido: el nivel se recibe y **sin nivel no hay estrato**. Para volver
>   a medirlo: 1 línea por llamador + corrida. **La raíz se queda con las 108 políticas** (las 40 de
>   estrato son inertes con el flag OFF; ningún consumidor mira contextos `Estrato=`).
>
> **Siguiente**: **E9 pleno en dos pasadas**
> (1 día, medido) · **ALIGN A1** (1-2 días, desbloqueado) · miniproyectos **A3** · y dos decisiones
> tuyas: **Fase II** (`politicas-montaje-conjunto.json`) y qué hacer con los **6 huérfanos** que
> siguen a 0 referencias.

---

## ☀️ 93ª-sexies (30-07, mañana)

> **Detalle completo**: HISTORIAL §93ª-sexies · ARQUITECTURA §18 · conocimiento.md §6.9 ·
> INVENTOR_BUGS §ALIGN-A0 y §WELDMENT · contexto_ausente.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)* (la nocturna).
>
> **ADOPTADO hoy, con A/B y banco VERDE**: Geom-hoja (rescate de geometría + severidad; P008
> 90→100) · D9 conjunto acotado (38→45→**65**) · V-recetas **v2 = composición** (Soportación
> documento 73→62→**77**) · recetas **por ESTRATO** (5→15 recetas) ⏳ *su A/B quedó corriendo*.
>
> **CERRADO con veredicto NEGATIVO — cambia planes**:
> · **ALIGN-A0**: el puente cota→modelo NO existe (0/338 aun con el modelo abierto). **A1-A4 hay
>   que replantearlos**.
> · **WELDMENT**: 0 de 180 `.iam`. La señal que el resolutor de familia esperaba **no existe**;
>   Estructura-vs-Conjunto necesita otro discriminante.
>
> **DESCUBIERTO y anotado en PENDIENTES §🆕**: los otros mineros (`DraftingPatternMiner`,
> `FactMiner`, `DecisionMining`, `PlanPatternMiner`) agrupan por (familia × nivel) — el mismo
> alcance que acabamos de demostrar que MEZCLA criterios. Es el siguiente frente natural.
>
> **COMMITEADO Y PUSHEADO: `1eae251`** · build 0/0 · suite verde · banco verde
> (14142 `20260730_101244`). ✅ **CI formal PASADA**: build 0/0 · suite · banco · framework (89 pass / 0 fail / 1 skip).

> ➡️ **PLAN DE EJECUCIÓN PASO A PASO: PLAN_SIGUIENTE_SESION.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)***
> (cablear · validar · consumir · poblar, con criterio de aceptación y qué documentar en cada paso).

### Orden acordado con el usuario — LOS TRES HECHOS (93ª-septies)
1. ✅ Minar recetas por estrato.
2. ✅ **Productor automático de CRIT-D** desde `--comparar-decisiones`.
3. ✅ **J2 duro encendido** (`EnforceNormativeGate=true`), con su A/B y banco verde.
Después (sigue pendiente): decidir la jerarquía E9 vs V-recetas, y replantear ALIGN (A0-bis primero).

---

## (histórico) Handoff de la 92ª — PKE K3 + PKE v2

## 🌙 NOCTURNA 93ª-quinquies (29-07 14:00-03:00) — LEER PRIMERO: contexto_ausente.md

> **Todo el estado de la noche vive en contexto_ausente.md *(doc. RETIRADO en la 94a — registro en [CONTEXTO_HISTORICO](CONTEXTO_HISTORICO.md) §documentos retirados)*** (diario por
> ciclos + mapeo de datos + análisis). Resumen de 30 segundos:
> **ADOPTADO con A/B**: PERF-2 (presupuesto 120) · PERF-4 (salto escalada) · V-recetas (piezas al
> estilo del delineante) — y **F23 CERRADO** (el Inkjet TERMINA: 117 planos, 3h30).
> **NO adoptado con evidencia**: Geom-hoja (destapa defecto real; decisión B5 tuya) · D9 (funciona
> de punta a punta a Score 38; tanda propia definida) · gate J2 duro (cableado, sin detector activo).
> **Conocimiento**: montaje 1→36 planos (D7b) · digests limpios 176 (P1c) · delta de criterio con
> 11 hechos causales (`227_idw\pke\delta-criterio-nocturna.md`).
> **Árbol SIN COMMITEAR, validado en verde** (build 0/0 · suite · banco · validación, corrida
> `20260729_210000`). ⚠️ La calibración escribió `calibracion-perfiles.csv` (mecanismo propio).
> El equipo se apagó a las 03:00 por orden del usuario.

> **PUNTO DE ENTRADA de la próxima sesión.** Build 0/0 + suite verde en COPIA AISLADA
> `build-pke-v2` (scratchpad de la 92ª) con TODO: F23 + PKE v1+v2 + consumo + fase 5.
> ⚠️ **CAMBIOS SIN COMMITEAR** desde `5e8efa6`: fix F23 · módulo PKE completo (v1 + **v2**:
> `ProfessionalKnowledgeExtractorV2.cs`, verbo `--pke-contexto`, tests) · consumo ON +
> `--sin-delineante` + secciones · script fase 5 + fixes. Commits SOLO bajo orden del usuario.

## ⚡ Actualización 93ª-quater (29-07 tarde) — fabricada≠comercial + palancas PERF (leer antes del resto)

**Se añade a lo sin commitear**: corrección de concepto (`DrawingPurposeAnalyzer` decide por
`ComponentType`, no por extensión — neutro en salida) + 5 palancas PERF contra el estancamiento
del Cartridge Seat (979 cotas → 19 min, medido en el stress del Inkjet). Detalle: HISTORIAL
§93ª-quater · PENDIENTES §PERF · ARQUITECTURA §16. Build 0/0 + suite verde en copia `build-93`.
**TODO COMMITEADO Y PUSHEADO: `6e9ec44`** (el aviso de «cambios sin commitear» de arriba queda
histórico). ⚠️ CI saltada por el hook (Inventor abierto): correr `.\tools\CI.ps1` al quedar libre.

**Qué valida la PRÓXIMA corrida (sin decidir nada nuevo)**:
1. **IDÉNTICAS para PERF-3** (caché COM, ON) — la prueba normal / canario 14142 debe dar planos
   idénticos a la referencia. Si difiere: `PartDimensionPipeline.EnableTextBoxCache=false` y avisar.
2. **PERF-5 en observación** (guardia 300 s, ON) — buscar `GUARDIA DE TIEMPO` /
   `presupuesto_tiempo_agotado` en el log: solo debe aparecer en piezas patológicas.
3. **El log debe decir «perfil Manufacturing»** en piezas mecanizadas (antes mentía con Commercial).

**Decisiones que quedan para el usuario (A/B, apagadas hasta entonces)**:
`pipeline.dimension_budget_limit` (sugerido 120 pieza/200 conjunto) y
`layout.enable_density_sheet_jump`. Ambos knobs ya en `CalibrationParameterBinder`.

## FRENTE 1 — Corrida diurna: ✅ TERMINADA Y REPARADA (10:20)

**Resultado central: el consumo da DELTA 0 en los TRES discrepantes** — Depósito
75·61·71·94 · Tolva 71·71·73·69 · Soportación 79·73·87·76, idénticos CON y SIN
(Behaviour·Document·Drafting·Layout). Los dos pasos que salieron exit 2 (banco/métricas sin
calibración por la carpeta accidental, y los `_beh` por el bug `_Conjunto`) están **reparados a
mano** con el binario de la copia aislada. Diagnóstico y palanca nueva (D9): PENDIENTES §I2.
Queda por hacer, si se quiere: cerrar el Inventor que quedó abierto (PID 18356).

<details><summary>Protocolo original del frente (histórico)</summary>

Sigue el protocolo de siempre: `FIN.marker` + «RESULTADOS AUTOMATICOS» en PENDIENTES; lo primero
son las líneas `[Discrepante] <proyecto> (con/sin)` — el delta con-vs-sin = efecto real del
consumo (Depósito 12659 = donde sección=sí choca con el perfil).
⚠️ **CONTAMINACIÓN CONOCIDA (incidente 92ª)**: a las 08:59:39 un App.dll accidental (binario de
main SIN verbos PKE) creó `output\20260729_085939` vacío y el script lo tomó como corrida B →
**`f1a_banco_sincal` y `metricas_b_vs_a` salieron exit 2 SIN SER FALLOS REALES**. La corrida B
real (sin calibración) es **`output\20260729_085304`** y está intacta; la carpeta accidental se
movió fuera de `output\`. **REPARACIÓN tras FIN.marker** (binario de la copia aislada):
`--banco output\20260729_085304` y `--metricas output\20260729_085304 --referencia-corrida
output\20260729_084604`. Además quedó un **Inventor huérfano PID 23380** (08:59:39, sin
documentos) — cerrarlo a mano si sigue vivo.
⚠️ **SEGUNDO ARREGLO (fase 5)**: los pasos `disc_*_beh` de esta corrida salen **exit 2 por un
BUG del emparejamiento** (el conjunto generado lleva sufijo `_Conjunto`; la normalización no lo
quitaba) — **YA ARREGLADO en `--comparar-decisiones`** (binario aislado `build-pke-v2`).
Re-lanzar cada `_beh` con ese binario: `--comparar-decisiones <output de cada disc_> 227_idw`.
**Depósito YA reparado (con Y sin): delta con-vs-sin = 0** — ambos 75/61/71/94. El delta REAL
es contra el humano: motor = 4 isos SIN cotas ni secciones; humano = 12 vistas, 46 cotas,
2 secciones (análisis completo en [conocimiento.md](conocimiento.md) §6.4-bis; hechos grupo K
en `227_idw\pke\hechos-delta-k.json`).

</details>

## 🔴 RELEVO — EJECUCIÓN EN CURSO al cerrar esta sesión (29-07 ~11:15)

> Escrito para el agente que recoja la ejecución. **No hay que relanzar nada**: dos scripts
> corren desacoplados y dejan marcadores. Carpeta de trabajo (todos los logs):
> `…\scratchpad\canario\` bajo el temporal de la sesión `b373e2f4…`.

| Qué corre | Script | Marcador de fin | Log |
|---|---|---|---|
| Stress F23 (Brewmain ✅ → Fishing ⏳ → **Inkjet**) | `stress-f23.ps1` | `FIN_STRESS.marker` | `stress.log` + `paso2_<sample>.log` |
| CI diferida (espera al stress **y** a que no quede Inventor) | `ci-cuando-libre.ps1` | `FIN_CI.marker` | `ci.log` + `ci_salida.log` |

**Criterio de veredicto del F23** (lo único que falta para cerrarlo):
- ✅ **Identidad: YA PASADA** — F1a del 14142 (`output\20260729_103405`) da 24 planos idénticos a
  `output\20260729_084604` salvo el campo de reloj `tiempo_analisis_ms`.
- ✅ **Brewmain: PASA** — 14 min, 1682 líneas, 24 planos, media 91,0.
- ⏳ **Fishing** (~40 min) y ⏳ **Inkjet** (~1-2 h, el objetivo real).
- **Cómo juzgar el Inkjet**: `exit -1073741571` = sigue el stack overflow, el fix NO vale.
  `exit 0` **+ el log con planos generados** = validado. ⚠️ **Nunca por el exit code solo**: el
  primer intento dio `exit 0` en 20 s SIN generar nada (bug de comillas, INVENTOR_BUGS §3).
- **Si valida**: reactivar el Inkjet en el bloque de stress de `tools\Corridas-Pendientes.ps1`,
  cerrar la fila F23 de PENDIENTES y actualizar su entrada de INVENTOR_BUGS.

⚠️ **El árbol tiene cambios SIN COMMITEAR de OTRA sesión** (el refactor v4 del PKE: `Validated`,
`Speculative`, `FactDigest`, `KnowledgeValidator.ValidateFacts`, tests nuevos). Lo último
commiteado y pusheado es **`4868207`**. Si la CI diferida sale en rojo, **comprobar primero si
es por ese trabajo en curso** antes de atribuirlo al commit.

## FRENTE 2 — Canario F23 y re-extracción D7: EN CURSO desde las 10:33

**Estado real (no el que dice el log del primer intento):**

| Paso | Veredicto |
|---|---|
| Build + suite EN MAIN | ✅ 0/0 y verde (10:34, con TODO dentro) |
| **F1a 14142 idéntico** (el juez que mató al C1) | ✅ **PASA** — 24 vs 24 planos, los 24 `.quality.txt` idénticos salvo `tiempo_analisis_ms` |
| Brewmain · Fishing · **Inkjet** | ⏳ **PENDIENTE** — el 1er intento NO se ejecutó (falso verde, ver abajo); relanzado |
| Re-extracción D7 de los 227 | ⏳ en marcha desde 10:42, backup de 227 ficheros verificado |

⚠️ **Dos trampas propias, ya documentadas en INVENTOR_BUGS §3 y §4** — leerlas antes de repetir
el canario: (a) `Start-Process -ArgumentList @(...)` no entrecomilla, y las rutas de los samples
llevan espacios → el App salió `exit 0` **sin generar nada** (falso verde: verificar SIEMPRE por
contenido del log, no solo por exit code); (b) los `.quality.txt` llevan `tiempo_analisis_ms`, un
campo de reloj: compararlos por hash completo da 24 falsas diferencias.

**Al recoger**: si el Inkjet TERMINA de verdad (log con planos generados, no «ruta no válida»),
el F23 queda validado → reactivar el Inkjet en el bloque de stress de `Corridas-Pendientes.ps1`
y cerrar la fila F23 de PENDIENTES. Si vuelve a caer con `-1073741571`, el fix no vale.
**Después de D7**: `--pke-vistas ... --modelos ...` y poblar §6.7 de conocimiento.md con las
tablas reales.

## FRENTE 3 — PKE: K3 COMPLETADO ✅ · v2 implementado · siguientes pasos

- **K3 cerrado (92ª)**: 227/227 planos → **541 hechos válidos, 0 rechazados**
  (`227_idw\pke\hechos-compact-1..5.txt` → `hechos-llm.json` → `--pke-minar`). **0 promovibles**
  con umbral duro — honesto. Los **8 candidatos cerca** quedan ahora PERSISTIDOS en
  `227_idw\pke\candidatos-pke.json` (`FactMiner.Distributions`, mejora 92ª del miner):
  encabezan `cotas-eliminables=repetidas-espejo` **18/18 (100%, soporte 18<20)** y su corte
  conjunto-montaje 13/13 (100%); `referencias=cara-izquierda` 14/21 (67%) ·
  `Tolvas×fab estrategia=directa-minima` 26/41 (63%).
- **v2+v3 (revisiones del usuario, §v2/§v3 del plan) IMPLEMENTADOS en Core**: contexto completo
  (`CaseContext`/`ContextBuilder` + `--pke-contexto`), catálogo **65 preguntas/13 grupos A-M**
  (K delta sistema-vs-humano · L objetivo/intención · M oficio), 6 pasadas, consenso entre
  modelos, trazabilidad, WhyChain, `Objective`+vocabulario de 8 objetivos, niveles
  Observation/Inference/**Hypothesis (no minable)**/Principle, y **Knowledge Graph**
  (`--pke-grafo` → `grafo-pke.json`: 624 nodos/1.315 aristas de los 541 hechos). Analista =
  SOLO Claude; canal manual a ChatGPT vía [conocimiento.md](conocimiento.md). Tests verdes.
- **v3/D6+D7 (92ª-ter) — VISTAS a tres niveles y TABLAS**: `--pke-vistas` clasifica cada plano
  en **fabricación · conjunto · montaje** (señal guardada, `sin-senal` si no hay modelo) y mina
  la RECETA replicable por familia×nivel. **Ejecutado**: 131/65/3/28 y **5 recetas**
  (`227_idw\recetas-vistas-pke.json`; tabla completa en conocimiento.md §6.6). Tablas (D7)
  implementadas de punta a punta —lector COM incluido— pero **sin datos hasta re-extraer**.
- ⭐ **CORRECCIÓN DE RUMBO v4 registrada (92ª-sexies)** — tercera revisión del usuario, con
  PRIORIDAD sobre cualquier funcionalidad nueva del PKE: **E1** niveles de 8 conceptos a TRES
  (Observation→Inference→Validated; Hypothesis pasa a flag) · **E2 LA FRONTERA** («el PKE no
  decide, no mina y no promueve»: `FactMiner` se muda a `Core/DecisionMining`) · **E3** extender
  el `KnowledgeValidator` que YA EXISTE en el núcleo para validar HECHOS (geometría/semántica/
  normativa/coherencia) antes de minar · **E4** Knowledge Graph APARCADO hasta ≥1.000 casos ·
  **E5** causalidad antes que etiquetas (**0 de 541 hechos llevan porqué**; objetivo ≥60%).
- **HOJA DE RUTA completa para otra sesión**: §🚩 del
  [plan](PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR.md) — P0 recoger la ejecución · **P1-bis refactor
  v4 (primero)** · P1 explotar D7 · P2 re-análisis causal · P3 mapeo E3 · P4 cambio D9 ·
  P5 consenso manual · P6 promoción F15. Cada paso con precondición, comando, criterio y qué
  documentar.
- **Siguiente**: (a) ⭐ **re-extraer los 227 con `--decisiones`** (COM, con Inventor libre —
  mismo hueco que el canario F23): puebla las TABLAS D7 y afina el nivel montaje; (b) mapeo
  familia-plano→familia-calibración (E3) para desbloquear `DeltaReady`/grupo K; (c) decisión B
  del usuario (API/coste/2º proveedor) para el runner multi-pasada + debate; (d) piloto 10-15
  planos con contexto v2 ANTES de re-analizar los 227; (e) exportar PDFs de los 227.

## Después (cola)

E9 cableado (vistas mínimas) · E10 (cotas alejadas) · J2 · PLS-3/A0 · C0.

## Reglas de la casa

Regla 50ª (no compilar en main con Inventor/corrida activos; copia aislada robocopy en
scratchpad) · un cambio por corrida · rutas COM absolutas · salida de nativos a FICHERO (jamás
`Select-Object -First` en vivo) · `$null=$p.Handle` para ExitCode en PS 5.1 · **verbos PKE solo
con binario que LOS TENGA (el incidente 92ª: un verbo desconocido cae al modo por defecto y
ABRE INVENTOR)** · SIN commits sin orden.
