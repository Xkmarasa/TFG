# Criterios de acotación de los planos sintéticos

Generador: `cad/tools/SyntheticGen` (versión 1.1, con colocación y control propios desde el 2026-10-08; el dataset sintético se generó con la 1.0, del 2026-09-30; arquitectura por capas descrita al final). Planos A3, método de proyección europeo (primer diedro), plantilla ISO de Inventor 2027.

> ⚠️ **Aviso de alcance.** Estas reglas aplican **principios generales** de las normas UNE-EN ISO de dibujo técnico, según el conocimiento del autor del generador. El texto oficial de las normas **todavía no** se ha consultado. Es **gratuito para estudiantes** a través de **AENORmás** (Biblioteca UPV; desde fuera del campus, con VPN): se debe contrastar cada regla y anotar el apartado antes de citarla como cumplida en la memoria (ver `VALIDACION_TRES_NIVELES.md`). Los planos son **sintéticos** y están **pendientes de verificación humana**.

## Normas de referencia

AENOR publica en España, como normas UNE, las normas ISO/EN de dibujo técnico:

| Norma | Tema | Uso en el generador |
|---|---|---|
| UNE-EN ISO 128 (partes 1–3, 40, 44) | Representación, vistas, cortes | Vistas mínimas, proyección europea, cortes A-A con designación |
| UNE-EN ISO 129-1 | Acotación: principios generales | Todas las reglas de cotas |
| UNE-EN ISO 1302 / 21920-1 | Indicación de la textura superficial | Símbolos Ra con arranque de viruta; rugosidad general del plano |
| UNE-EN ISO 6410-1 | Representación de roscas | Roscas cosméticas y designación M…-6g / M…-6H |
| UNE-EN ISO 5455 | Escalas | 5:1, 2:1, 1:1, 1:2, 1:5 |
| UNE-EN ISO 5457 / 7200 | Formatos y cuadro de rotulación | A3 con cajetín (plantilla ISO de Inventor) |
| UNE-EN ISO 286-1 | Sistema ISO de ajustes | h6 en asientos de eje, H7 en agujeros centrales |
| UNE-EN 22768-1 (ISO 2768-1) | Tolerancias generales | Nota «ISO 2768-m» |
| UNE-EN 20273 (ISO 273) | Agujeros de paso para tornillos | Ø6,6 / 9 / 11 / 13,5 / 17,5 |
| ISO 2306 | Brocas para roscar | Ø5 / 6,8 / 8,5 / 10,2 para M6 / M8 / M10 / M12 |
| DIN 6885-1 / UNE 17102-1 | Chavetas paralelas | Ancho b y profundidad t1 del chavetero según Ø |
| DIN 471 | Anillos elásticos para ejes | Ø de fondo d2 y ancho m de la ranura según Ø |
| DIN 974-1 / ISO 4762 | Cajeados para tornillos Allen | Ø y profundidad del cajeado según el taladro de paso |

## Principios comunes

1. **Cada cota una sola vez**, en la vista donde la forma se ve mejor.
2. **Sin cadenas cerradas**: las series de cotas parten de una **referencia común** (acotación en paralelo), y la cota total es la última de la serie.
3. **Cotas fuera de la pieza** cuando es posible; los diámetros de ejes van sobre la vista longitudinal.
4. **Elementos repetidos** con una nota «N× …»; con un solo elemento no se escribe «1×».
5. **Ajustes ISO** solo donde hay función (asientos y agujeros centrales); el resto, tolerancia general.
6. **Valores sin ceros decimales sobrantes** (80, R0,5). Las desviaciones de ajuste se muestran con 3 decimales para no falsear el valor (por ejemplo, h6 en Ø25 → 0/−0,013).
7. **Profundidades por corte**, no por nota: chaveteros, cajeras y agujeros se acotan en una vista en corte A-A cuando existen (v0.3).

## Regla dura de legibilidad del autor (R-G3, 2026-10-01)

> **Cualquier número se coloca en un sitio sin líneas ni otros elementos.**

Aplicación en el generador (`Medidor.cs`), con las cajas y las líneas **reales** que dibuja Inventor:

| Caso | ¿Restricción dura? | Desde |
|---|---|---|
| Texto de cota sobre el texto de otra cota | Sí | v0.8 |
| Texto de cota sobre geometría de una vista, notas, símbolos o cajetín | Sí | v1.0 |
| Texto de cota fuera del borde útil de la hoja | Sí | v1.0 |
| **Texto de cota sobre la línea de cota, las auxiliares o la directriz de otra cota** | **Sí** | v1.0 (R-G3) |
| **Texto de cota sobre una línea de centros** | **Sí** | v1.0 (R-G3) |
| **Líneas de una cota sobre el texto de otra** | **Sí** | v1.0 (R-G3) |
| **Líneas de una cota sobre el texto de una nota o de un símbolo de rugosidad** | **Sí** | v1.0 (R-G3). Desde E-093 la caja del símbolo es la medida en 447 símbolos (`Planos.Geometria.SimboloRugosidad`): la aproximada de antes dejaba fuera buena parte de su texto. Desde E-094 las líneas se comprueban como las dibuja Inventor: las auxiliares pasan 0,30 cm la línea de cota, y la línea de cota llega hasta su texto si está fuera. Al generar, si la que pasa por el texto de un símbolo es esa prolongación, se aparta el símbolo por su arista, con 1 mm de holgura |
| **Nota o símbolo de rugosidad, o su directriz, sobre la etiqueta de una vista** («A-A») | **Sí** | E-093 (error `sobre-etiqueta`). La caja de la etiqueta la da la API; las cotas tampoco pueden pisarla |
| Símbolo de rugosidad en un hueco sin cotas, líneas ni geometría | Se coloca buscando hueco libre (placas) | v1.0 |
| **Texto de cota sobre líneas de centros CIRCULARES** (circunferencia de taladros) | **Sí** | v1.0 (2026-10-06) |
| **Texto de cota sobre la directriz de una nota o de un símbolo de rugosidad** | **Sí** | v1.0 (2026-10-06) |
| **Texto de cota sobre la LÍNEA DE CORTE**, y líneas o textos sobre sus **etiquetas** («A / .B3») | **Sí** | v1.0 (2026-10-06). La API no da la caja de la etiqueta: se reserva una zona junto a cada extremo de la línea de corte. Desde E-092 (2026-10-15) la zona sale de la posición medida de las etiquetas en 232 extremos de los PDF, del lado de la vista en corte (`Planos.Geometria.EtiquetaCorte`): la anterior, centrada en el extremo, no cubría la etiqueta real. En los ejes, la línea de corte sale por fuera de las series de cotas para que sus etiquetas queden libres |
| Texto de una nota sobre el texto de otra nota | ⏳ Pendiente (no se ha visto en los planos) | — |

Cómo se cumple:

1. el `Colocador` pone cada cota en su lado, fila y distancia (en v1.0 actuaba además el optimizador reutilizado; el producto ya no lo usa, E-068);
2. una **guardia** deshace los movimientos que empeoran la posición real;
3. una **reparación** recoloca las cotas que aún incumplen, probando posiciones y midiendo cada una de verdad. Desliza la cota a lo largo de su fila si pertenece a una serie, la mueve en un anillo alrededor si es un Ø o un radio, y prueba ambos ejes en el resto. Una segunda pasada repara las cotas que la primera ha estropeado sin haberlas intentado (E-086);
4. con la colocación propia, los **símbolos de rugosidad** que atraviesa una línea de cota se rehacen en el punto libre más cercano: los apoyados en la superficie, por su misma arista (E-090); los que tienen directriz, moviendo su texto alrededor sin pisar ninguna vista, con la directriz al mismo punto (E-091). Si no hay hueco, vuelven a su sitio. Solo se mueven si los atraviesa una línea, no si los roza un texto: la caja del símbolo es aproximada, porque la API no la da. Las notas aún no se mueven.

El control propio (`Control.cs`, E-069) cuenta cada caso restante como error `texto-sobre-linea` (−10 puntos); el QA reutilizado, que se conserva solo como instrumento de la investigación, lo contaba con −5.

**Cómo se mide el texto.** Inventor solo da la caja del texto alineada con los ejes de la hoja. Para un texto en diagonal (los Ø y los radios se alinean con su directriz) esa caja es mucho mayor que el texto: 2,5 × 4 cm para un «Ø16 H7» con tolerancia. Por eso el `Medidor` reconstruye la **caja orientada** (ancho, alto y ángulo) y mide con ella. Con la caja alineada, casi cualquier posición «tocaba» algo y la reparación no encontraba sitio; el analizador reutilizado tiene el mismo sesgo en su aviso `invade-vista`, que se descarta cuando la caja orientada no toca nada.

**Texto de Ø y radios horizontal (v1.0, 2026-10-06).** El texto de las cotas de diámetro y radio se escribe **horizontal, en línea con la directriz**, en lugar de inclinado a lo largo de ella (estilo `kInlineHorizontalDimensionText` de Inventor). Se lee sin girar el plano, y la práctica ISO admite ambas formas, así que es una decisión de **estilo** (nivel C). Sobre todo, con el texto horizontal la caja que da Inventor es exacta, y la regla R-G3 se mide sin estimaciones. La caja orientada solo sigue haciendo falta para medir planos ajenos con texto inclinado, como los v0.9.

**Reparación de Ø y radios.** Las posiciones candidatas se generan en anillos alrededor del **centro del círculo** acotado (8 radios × 12 direcciones) y cada una se **aplica y se mide** en Inventor, porque el texto se reorienta al moverlo y ninguna predicción es fiable.

## Composición de la hoja (v1.0, 2026-10-06)

En las placas sin corte, la vista lateral puede ir **debajo** de la planta o a su **derecha**. Se elige la composición que permite la escala normalizada **mayor** (especificación §73–74); a igual escala, debajo. Con la vista a la derecha:

- las cotas horizontales van **abajo**, el lado preferente (§10);
- las verticales van a la **izquierda**;
- el espesor se acota en horizontal.

Resultado: 18 placas pasan de 1:2 a 1:1.

## Rugosidad superficial (todas las familias, v0.6)

| Regla | Descripción |
|---|---|
| R-G1 | Rugosidad general **Ra 3,2** junto al cuadro de rotulación, con el símbolo entre paréntesis («resto de superficies») |
| R-G2 | Superficies con ajuste: **Ra 0,8** en asientos h6 de ejes y agujeros de casquillos; **Ra 1,6** en agujeros H7 de bridas y placas. Si la vista principal está saturada (asiento con chavetero), se indica en el corte A-A |

## Reglas por familia

### Ejes escalonados (EJE)

| Regla | Descripción |
|---|---|
| R-E1 | Vista principal: alzado longitudinal con el eje horizontal (posición de mecanizado en torno) |
| R-E2 | Diámetro de cada tramo en la vista longitudinal, con símbolo Ø |
| R-E3 | Longitudes en paralelo desde la cara izquierda (hombros, ranuras y longitud total) |
| R-E4 | Chaflanes de los extremos por nota «c×45°» |
| R-E5 | Radios de acuerdo de los rincones con R |
| R-E2b | El Ø del tramo **con chavetero** (y su ajuste) se acota en el **corte A-A**, donde se ve como circunferencia. En la vista principal ese tramo concentra la línea de corte y las cotas del chavetero (v0.8; especificación §46) |
| R-E6 | Chavetero: longitud y situación en la vista principal; ancho b y profundidad como **d − t1** en el **corte A-A** |
| R-E7 | Tramo de asiento/chavetero con ajuste **h6** |
| R-E8 | Extremo roscado designado por su métrica (**M20-6g**) en lugar de Ø; rosca cosmética |
| R-E9 | Ranura para anillo elástico: situación en la serie de longitudes, ancho **m** y Ø de fondo **d2** |

### Bridas y discos (BRI)

| Regla | Descripción |
|---|---|
| R-B1 | Vista principal circular (muestra el patrón de taladros) + **corte A-A** por el eje |
| R-B2b | Ø **concéntricos** (exterior, cubo) acotados en el **corte**, en filas por magnitud junto al Ø H7 del agujero (§11): en la vista circular sus líneas se cruzaban en el centro (v1.0) |
| R-B2 | Diámetros exterior y de cubo en la vista circular con Ø |
| R-B3 | Agujero central con Ø y ajuste **H7**, acotado en el corte |
| R-B4 | Circunferencia de taladros como línea de centros con su Ø; nota «N× Ø… pasante, equidistantes» |
| R-B5 | En el corte: espesor del disco y altura total desde la misma cara (la altura del cubo se deduce). Fuera del corte, sobre su borde real, aunque el agujero o los taladros partan las caras (E-101) |
| R-B6 | Chaflán exterior por nota; el de la boca del agujero, con su propia nota en el corte (E-102, bridas leídas) |
| R-B7 | Taladros cajeados: nota con Ø de paso, Ø y profundidad del cajeado; el corte A-A pasa por dos taladros opuestos para mostrarlo |

### Placas con taladros (PLA)

| Regla | Descripción |
|---|---|
| R-P1 | Vista principal: la cara taladrada; **corte A-A** por el centro solo si hay cajera (su profundidad no se ve en planta); si no, vista proyectada. Un agujero pasante ya queda definido en planta (v0.9, §32) |
| R-P2 | Situación de taladros, agujero central y cajera **en paralelo desde la esquina de referencia**; L y W cierran cada serie |
| R-P2b | Si el agujero central coincide en X con una columna de taladros, la cota común va al **agujero central** y una **línea de centros común** une ambos (alineación explícita). La serie vertical se refiere a la columna **más cercana** a las cotas para acortar las líneas auxiliares (v0.9, §17) |
| R-P3 | Una nota «N× Ø… pasante», o «N× M…-6H pasante» si son roscados (rosca cosmética) |
| R-P4 | Agujero central con **H7** |
| R-P5 | Cajera: largo, ancho y radios interiores «4× R» en planta; **profundidad en el corte** |
| R-P6 | Radios de esquina iguales con una sola cota «4× R» |
| R-P7 | Espesor en la vista inferior (corte o proyección) |
| R-P8 | **Placa general** (taladros en cualquier posición, E-060/E-061): con 3 coordenadas distintas por serie o menos, R-P2 y R-P3 como arriba (una cota por coordenada y una nota por grupo de taladros iguales). Con más, **tabla de taladros**: una marca A1…An junto a cada taladro y una tabla con marca, X, Y y taladro, desde la esquina inferior izquierda. L y W siguen acotadas. **Chapas con huecos** (E-121): las ventanas, los colisos (marcas B1…), las entallas y las esquinas recortadas (C1…) van también en la tabla, con su posición medida en la vista y su tamaño («Ventana 40×40 R5», «Entalla 25×10 R2», «Esquina 25,5×52,5»), y entonces la tabla se pone aunque haya pocas coordenadas; con entallas o esquinas, L y W se miden desde la esquina teórica (UNE-EN ISO 129-1). Una esquina escalonada (chapas de unión por dientes, E-122) son varias esquinas recortadas anidadas, una fila cada una |

### Escuadras en L (ESC, v0.4)

| Regla | Descripción |
|---|---|
| R-L1 | Vista principal: perfil en L; vista superior (ala horizontal) y lateral (ala vertical) con sus taladros |
| R-L2 | En el perfil: longitud de cada ala desde la cara exterior de la otra, espesores y radio interior |
| R-L3 | Taladros de cada ala en paralelo desde la cara exterior de la otra ala y desde el canto de referencia |
| R-L4 | Anchura B una sola vez (vista superior); una nota de taladros por ala |

### Casquillos con valona (CAS, v0.5)

| Regla | Descripción |
|---|---|
| R-C1 | Vista frontal (circular) + corte longitudinal A-A, donde se acota la pieza |
| R-C2 | Ø exterior, Ø interior con **H7** y Ø de valona en el corte |
| R-C3 | Longitud total y espesor de valona desde la cara de la valona (referencia) |
| R-C4 | Chaflanes exterior e interior por nota |
| R-C5 | Taladro de engrase: **vista superior como base**, donde el taladro se ve como circunferencia, con llamada «Ø… engrase»; situación de su **eje** en el corte desde la cara de referencia (v0.9, §7) |

## Prioridad, fuente y colocación de cada cota (v0.8)

Cada cota de `pieza.json` incluye, además, estos campos (especificación §5, §58–59 y §91):

- `Prioridad`: **P0** funcional (ajustes, rugosidades funcionales, situación de taladros, roscas, chaveteros, ranuras, patrones), **P1** fabricación (resto de tamaños, espesores, radios, chaflanes, generales), **P3** informativa (rugosidad general). No hay P2 porque el MVP no incluye GD&T.
- `FuenteRegla`: «heurística basada en principios UNE-EN ISO (texto no contrastado)» o «valores de tabla normalizada DIN/ISO» (tamaños de chaveta, ranura, taladro de paso y desviaciones de ajuste). Ninguna regla de presentación se declara normativa verificada.
- `TextoX`/`TextoY` (cm de hoja), `VistaHoja`, `RelX`/`RelY` (relativas a la caja de la vista), `Zona` (superior/inferior/izquierda/derecha/interior) y `DistVistaMm`.
- Además, cada `pieza.json` guarda la lista de vistas (nombre, tipo, caja y escala) y el formato de la hoja.

## Arquitectura v1.0: intención → vista → colocación (acción 5)

Hasta la v0.9, cada builder decidía **en la misma línea de código** qué acotar, en qué vista y dónde (`k.Linear(id, vista, k.P(x, y), …)`), y registraba la cota *después* (especificación §3–4). Desde la v1.0 el generador separa las decisiones en capas:

| Capa | Dónde | Qué decide | Especificación |
|---|---|---|---|
| 1. Intención | `SyntheticGen.Intenciones/Intenciones*.cs` (sin Inventor) | Qué hay que definir: feature, valor, tipo, **prioridad P0–P3**, regla, norma, fuente, **vistas admisibles** por preferencia, **serie** (grupo) y referencia, alternativa si no hay vista | §4, §5, §91 |
| 2. Plan de vistas | `IntencionesPlaca.PlanVistas`, `IntencionesFamilias.PlanVistas` | Qué vistas hacen falta, **derivado de las intenciones**: un corte solo si alguna intención solo se ve en él; la vista superior del casquillo solo si hay taladro de engrase | §6–8, §32 |
| 3. Asignación | `AsignadorVistas` | En qué vista va cada intención: la natural si existe; si no, otra admisible o su **alternativa** (p. ej. profundidad → nota); si no, **rechazo con motivo** | §7, §76–78, §82 |
| 4. Colocación inicial | `Colocador` + `NormaDibujo` | Lado de cada serie (§10: horizontales abajo y verticales a la derecha salvo vista vecina), fila por magnitud (§11), distancia (§12), **ancla equivalente** más cercana al lado (§17), reserva de espacio para elegir la escala | §10–12, §17, §45 |
| 5. Creación | builders de Inventor | Solo **resuelven** las anclas sobre la geometría real y crean las cotas **aceptadas** | — |
| 6. Colocación global | `Pipeline.Optimizar`: reparación y resolución de cruces del `Medidor`, midiendo cada candidata en Inventor (E-068). La fila de una serie es un **contrato** (la cota se desliza a lo largo de su fila, pero no cambia de fila). En la investigación se puede añadir el optimizador reutilizado de 3DDescomposer (`DimensionLayoutOptimizer`, con peso de desplazamiento por prioridad: P0 = 3, P1 = 1,5, P3 = 1) para reproducir v1.0 | §46–47 |
| 7. Control | `Control.cs` (propio, E-069): legibilidad, cota medida igual a la esperada e intenciones colocadas; cierra el ciclo **Candidata → Aceptada → Colocada → Validada**. El QA reutilizado (`DrawingQualityAnalyzer`) queda como instrumento de medida de la investigación | §48, §82 |

**Norma de dibujo configurable (`NormaDibujo`, acción 6):**

- primera fila a 12 mm;
- paso entre filas de 8 mm;
- lado preferente de horizontales y verticales;
- separación mínima entre textos de 2 mm;
- margen radial de 13 mm.

Cuando se usa en la investigación, el optimizador reutilizado **no** usa su configuración original, calibrada para el estilo de la empresa del proyecto previo con 13 mm entre textos: con ella deshacía las series ISO (§5 de `VALIDACION_TRES_NIVELES.md`).

**Perfil de estilo de empresa (V3, E-046).** La `NormaDibujo` forma parte de un perfil de estilo (`PerfilEstilo`, en `SyntheticGen.Intenciones/Perfil.cs`). Reúne las decisiones de nivel C:

- filas y lados (desde E-098, si el perfil lo pide, el lado también en bridas, casquillos y escuadras: `LadoHorizontalesEnTodas`, `LadoVerticalesEnTodas`);
- texto de Ø y radios horizontal o alineado con la directriz;
- clase de tolerancia general de la nota;
- rugosidad general;
- plantilla con el cajetín;
- vista isométrica: esquina, escala relativa y sombreado (E-077);
- campos del cajetín que la empresa rellena siempre (los comprueba el revisor, E-078).

Se carga con `SyntheticGen --lote … --perfil <archivo.json>`. Hay dos perfiles en `cad/perfiles/`:

- `une_tfg.json`, que reproduce exactamente la v1.0 (es el perfil por defecto);
- `ejemplo_empresa.json` y `ejemplo_isometrica.json`, para demostraciones;
- `prueba_lados_todas.json`, el de v1.0 con el lado de la norma en todas las familias (prueba de E-098).

El perfil de una empresa se aprende de 5–20 de sus planos (`SyntheticGen --estilo` y `scripts/estilo/aprender_perfil.py`, o «Aprender estilo» en el complemento), con la confianza de cada parámetro.

Al cargar un perfil se rechaza si:

- pone la primera fila a menos de 10 mm o el paso a menos de 7 mm (§12);
- da un lado incoherente con la orientación;
- usa una rugosidad fuera de la serie preferente.

Un perfil no quita cotas ni relaja R-G3. Cada `pieza.json` registra el nombre del perfil con el que se generó.

**Estado de la migración:**

| Familia | Capas 1–3 (intención, vistas, asignación) | Capa 4 (colocación en el Colocador) | Capas 6–7 |
|---|---|---|---|
| Placas | ✅ | ✅ | ✅ |
| Ejes | ✅ | ✅ **etapa 2** (E-047): la serie de longitudes toma lado, fila y distancia del `Colocador`. El alzado reserva el lado de abajo para la ranura, el chavetero y el corte A-A | ✅ |
| Bridas, casquillos, escuadras | ✅ (**etapa 1**: el builder solo crea cotas aceptadas y las liga a su intención) | ◐ las **filas** salen del perfil (E-047); el **lado** lo fija todavía la composición de cada builder, que sigue §10 («salvo vista vecina») | ✅ |

**Garantía de no regresión:** `SyntheticGen.Tests` comprueba que las intenciones de las **240 piezas v0.9** coinciden una a una con las cotas que generó v0.9 (identificador, valor y, salvo en placas, feature), además de los casos de cada capa. Se ejecuta con:

```
dotnet run --project cad/tools/SyntheticGen.Tests
```

**Nuevos campos en `pieza.json` (v1.0):**

- `plan_vistas`, con el motivo de cada vista;
- `intenciones`: todas, con anclas, vistas admisibles, vista asignada, lado, fila, estado, motivo e historial de estados;
- `colocacion_global`: cotas movidas, coste inicial y final, conflictos y cruces;
- `control`: puntuación, errores, avisos e incidencias del control propio (E-069); en la investigación, también `qa_3ddescomposer`, el del QA reutilizado;
- `isometrica`: si se puso la vista isométrica del perfil, su escala y su caja (E-077);
- en cada cota: `Estado`, `Motivo`, `Grupo`, `Fila`, `Lado` y `MovidaMm`.

La opción `--v09` regenera con el generador anterior (conservado en `PlacaDrawingV09.cs`) para comparaciones A/B.

## Limitaciones conocidas (a valorar en la verificación)

- Las etiquetas de la línea de corte incluyen la **referencia de zona** de la plantilla ISO de Inventor («A / .B3»). La API no permite quitarla.
- Desde la v0.7 los taladros son *HoleFeature* nativos (pasantes, roscados con tabla ISO y cajeados), con recurso a extrusión de corte si Inventor no los acepta. Las **notas** de taladro siguen siendo texto con directriz en español, no notas asociativas (las asociativas de la plantilla salen en inglés: «THRU»).
- Las etiquetas del cajetín salen en inglés (plantilla en-US).
- La posición de los textos se decide con heurísticas. Pueden aparecer **solapes** puntuales, sobre todo a escala 1:2.
- Se usan escalas conservadoras: algunas piezas salen a 1:2 cuando podrían caber a 1:1 recolocando vistas.

## Autovalidación

Cada cota se crea sabiendo qué feature 3D acota (enlace **N1**, de construcción). Tras crearla se compara el valor que mide Inventor con el esperado por el generador (`Ok` en `pieza.json`). Durante el desarrollo, esta comprobación detectó, por ejemplo, una cota de espesor enganchada a la línea de un chaflán (1 mm en lugar de 18 mm).
