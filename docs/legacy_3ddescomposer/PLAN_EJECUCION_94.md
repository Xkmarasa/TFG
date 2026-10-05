# PLAN DE EJECUCIÓN 94ª — que el plano PAREZCA hecho por el delineante

> Escrito el 2026-07-30 al cierre de la 93ª-octies. Cubre **todo lo pendiente** del inventario y los
> dos frentes nuevos del usuario: **vistas innecesarias (E9)** y **cotas solapadas o demasiado
> juntas**. Cada paso lleva: qué se toca · criterio de aceptación · cómo se mide · qué documentar.

> ## 📌 ESTADO DEL PLAN (2026-08-03) — **HISTÓRICO: ejecutado o absorbido; no dirigir trabajo desde aquí**
> · **PASO 0 ✅** (94ª): los dos detectores en `CI.ps1`, probados por su lado malo; agujero del
>   `--no-build` cerrado.
> · **PASO 1 (E9) ⛔** cerrado en negativo (94ª: quitar vistas sube score y ALEJA — Layout 88→73);
>   su re-medida con regrid sigue en PENDIENTES §3, hoy subordinada a la cadena
>   ViewPlan/CompositionPlan (FASE 100).
> · **PASO 2.1 (regla de proximidad)** — DESPRIORIZADO con medida (97ª-98ª: separación real
>   40-45 mm vs norma 7: el problema es LONGITUD, no proximidad; PLAN_LEGIBILIDAD §2-ter).
>   **PASO 2.2 (coste por vecindad)** — CONGELADO por la moratoria del optimizador.
> · **PASO 3 (productor de cotas que faltan / R3-F06)** — ABSORBIDO por el **DimensionPlan** de la
>   FASE 100 (requisitos nuevos de la revisión visual: radio de arcos internos, ángulos de
>   inclinadas, `Representation`). ALIGN-A2 sigue en PENDIENTES §3 como su prerrequisito.
> · La auditoría que este plan encargó vive en `auditoria/` (0 P0) y sus restos accionables en
>   PENDIENTES §2 (R2 · R3 · R6/R7; **R5 HECHO** en la 99ª: `[BorradoCota]`).
> El marco vigente: AUDITORIA_AUTORIDAD · PLAN_GOBIERNO_AUTORIDAD · RESUMEN_98_Y_PLAN_99.
>
> **Reglas que gobiernan el documento** (las de la casa, no negociables):
> nada que cambie la salida se adopta sin su A/B con banco + jueces · ningún número se inventa (D7) ·
> lo que no se mide, no se afirma · un cambio por corrida · **un flag ON no es un flag que actúa**
> (hay que probarlo por log o por salida) · sin commits sin orden del usuario.

---

## 🚦 EMPEZAR AQUÍ (arranque de la sesión, en este orden)

**1. Leer, en este orden y solo esto** (15 minutos):

| # | Documento | Qué sacar |
|---|---|---|
| 1 | [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md) §93ª-octies | El último estado y los tres flags revertidos con su porqué |
| 2 | [CONTEXTO_PROYECTO.md](CONTEXTO_PROYECTO.md) §📍ESTADO VIGENTE y **§⛔CONOCIMIENTO DESCARTADO** | La foto de un minuto y **lo que ya no se puede usar para decidir** |
| 3 | [ARQUITECTURA_SISTEMA.md](ARQUITECTURA_SISTEMA.md) §21 | Los **cinco sistemas de medida** y las cuatro trampas de comparación |
| 4 | [PENDIENTES.md](PENDIENTES.md) §🆕 93ª-septies/octies | Lo abierto con su bloqueo real |
| 5 | Este documento, §PASO 0 | Por dónde empezar |

⚠️ **No leer** las medidas atadas a planos concretos (P010, P008, P015…) ni nada de la tabla de
CONOCIMIENTO DESCARTADO: son de cuando el sistema era prematuro y **dirigen mal**.

**2. Comprobar el estado del árbol** (2 minutos):

```bash
git -C . status --short
```

Al escribir esto hay **44 ficheros sin commitear** sobre `1eae251`. **El commit es del usuario**:
preguntar antes de tocar nada. ✅ **Resuelto**: commiteado y pusheado como **`8884982`** (45 ficheros)
por orden del usuario — el árbol arranca la 94ª LIMPIO sobre ese commit (ver U1).

⚠️ **Y una precaución nueva, aprendida en la propia 94ª**: hay **sesiones en paralelo sobre este mismo
plan**. `8884982` apareció a mitad de la verificación de salud, en otra sesión. Antes de dar un paso por
pendiente, **releer `git log` y `git status`**: puede estar hecho ya.

**3. Verificar salud antes de cambiar nada** (5 minutos, sin Inventor):

```bash
./tools/CI.ps1 -Corrida 20260730_131919
```

```bash
./tools/Flags-Obsoletos.ps1
```

```bash
dotnet src/App/bin/Debug/net8.0-windows/App.dll --cotejar-conocimiento "C:\Users\jordinana\Desktop\Camarasa\227_idw"
```

Esperado: CI **TODO OK** · flags **24 revisados, 0 contradicciones** · cotejo **17 grupos, 0
discrepancias**. Si alguno falla, ESO es la sesión.

✅ **PASADO en la 94ª (30-07)**: CI **TODO OK** (build 0/0 · suite **70 bloques** · banco verde ·
framework **89 pass / 0 fail / 1 skip**, corrida `20260730_131919`) · flags **24, 0 contradicciones** ·
cotejo **17 grupos, 0 discrepancias**. Árbol sano ⇒ la sesión es el plan, no una reparación.

**4. Empezar por el PASO 0** (los dos detectores al CI) y seguir en orden. Los pasos 1 y 2 son los
dos frentes que pidió el usuario; el 3 es el pendiente central del proyecto.

---

## PASO 0 — Los dos detectores nuevos, al CI ✅ **HECHO (94ª)** ⭐ *deuda mía, la primera*

**Por qué primero**: `Flags-Obsoletos.ps1` y `--cotejar-conocimiento` existen desde la 93ª-octies y
**no están en `CI.ps1`** (0 referencias). Dependen de que alguien se acuerde — que es exactamente el
fallo que pretenden evitar.

**Dónde**: `tools/CI.ps1`, dos pasos nuevos tras la suite.

**Criterio**: el CI sigue saliendo verde y **falla** si un flag contradice su comentario o si recetas
y minado discrepan. Ojo: el cotejo devuelve **exit 1** cuando hay discrepancias (no es un crash) —
tratarlo como aviso duro, no como error de build.

**Documentar**: ARQUITECTURA §21 (que el CI los ejecuta) · CONTEXTO (que la salud incluye ya los dos).

### ✅ Ejecutado — qué quedó y con qué prueba

Pasos **[F]** y **[K]** en `tools/CI.ps1`, tras el Nivel 1 y **antes** del corte de `-SoloDominio`
(ninguno abre Inventor ni necesita corrida, así que el camino rápido también los corre). Parámetro
nuevo `-Corpus` (default `..\..\227_idw`, que es donde vive el corpus).

**Los tres exits del cotejo, tratados distinto a propósito**: `0` OK · `1` **FALLO** como aviso duro
(«uno de los dos artefactos está mal») · `2` **OMITIDO en amarillo** — que no haya corpus en esta
máquina no es un fallo del árbol, y callarlo sería afirmar un cotejo que no se hizo.

**Probado por su lado malo** (un detector que no se ha visto detectar no está probado):

| Ensayo | Resultado |
|---|---|
| Árbol sano, `-SoloDominio` | ✅ verde: build 0/0 · suite · flags 24/0 · cotejo 17 grupos/0 |
| Corpus con la **legenda `v` permutada** (el bug real de la 93ª-septies, iso↔sección) | ✅ **10 discrepancias sobre 17 grupos** ⇒ CI **exit 1** |
| Flag con comentario contradictorio inyectado en `src\Core` | ✅ «25 revisados, 1 contradicción» ⇒ CI **exit 1** (build seguía 0/0) |
| Corpus inexistente | ✅ OMITIDO en amarillo, CI verde |
| CI completo con corrida `20260730_131919` tras el cambio | ✅ **TODO OK** |

⭐ **Hallazgo de propina, del mismo género que el paso**: el Nivel 1 corría `Core.Tests` con
**`--no-build`**, y `src\Core.Tests` **no está en la .sln** ⇒ el Nivel 0 no lo recompilaba y la suite
podía dar verde —o faltarle bloques— **sobre el binario de la última compilación manual**. Un juez que
no ve el código de hoy no es un juez. Corregido (Core.Tests se compila en su paso). Es exactamente el
mismo fallo que motivó el PASO 0: un control que depende de que alguien se acuerde.

---

## PASO 1 — VISTAS INNECESARIAS (E9): generación en dos pasadas ⭐⭐

### Lo que YA está hecho y medido (no repetirlo)

| Pieza | Estado |
|---|---|
| `MinimalViewPlanner` (Core, decide qué vistas hacen falta) | ✅ hecho y testeado desde la 90ª |
| Diagnóstico cableado (`vistas_minimas` + log `[E9]`) | ✅ **1-4 ortogonales SIN una sola cota en casi todos los planos** (E01/E02/E03: cuatro cada uno) |
| Peldaño `tryGrowViews` en la escalada (mismo idioma que los otros peldaños) | ✅ hecho |
| Arranque mínimo (`EnableMinimalViewStart` + `MinimalViewsAllowed`) | ✅ hecho, **flag OFF** |
| **A/B completa** | ✅ hecha — ver la tabla siguiente |

**Los tres números que hay que tener delante** (Soportación, 20 planos):

| | Referencia (OFF) | Arranque mínimo **sin** crecer | E9 pleno (22 crecimientos) |
|---|---|---|---|
| Vistas/plano | 3,00 | **2,50** | 3,00 |
| Score medio | 96,05 | **96,45** | 95,85 |
| Score mínimo | 88 | 88 | **86** |

**Lectura**: **media vista por plano no aportaba nada** (quitarla SUBE el score). El crecimiento, tal
como se decidió, devuelve el plano a 3 vistas y pierde calidad.

### La corrección, con la causa ya identificada

⚠️ **Precisión importante sobre el diagnóstico**: la señal `acotacion-general` **no fue la culpable**.
Lo que disparó los 22 crecimientos fue la OTRA señal que se le pasaba, `dimensionsWithoutView`,
calculada por **contención estricta** del texto en la caja de la vista — y el optimizador saca textos
fuera de la vista de forma **legítima**. El log lo dice literalmente: «faltan por expresar 7 cota(s)»,
que es ese contador. Así que:

1. **Quitar la señal mala**: `dimensionsWithoutView` por contención se descarta. O se pasa **0** (y
   decide solo `acotacion-general`), o se atribuye la cota a su vista con
   `SnapshotQueries.OwnerViewIndex` (proximidad/propiedad, que es el criterio del snapshot).
2. **Dejar que decida `acotacion-general`**: el QA avisa cuando el TAMAÑO TOTAL no está acotado, y con
   una sola orientación el tercer eje de la envolvente no se puede acotar. Esa es la señal buena.
3. **Dos pasadas de verdad**: hoy el peldaño vive **junto al reintento QA** porque necesita el QA
   hecho. Eso ya ES dos pasadas (dibujar → medir → crecer → redibujar). No hace falta arquitectura
   nueva: la escalada de hoja ya era un bucle que recrea vistas y cotas.

**Dónde se toca**: `PartDrawingBuilder` (el callback `tryGrowViews`) · `DrawingLayoutHelpers`
(`EnableMinimalViewStart`, `MinimalViewsAllowed`).

**Criterio de aceptación** (los tres a la vez):
- **Vistas medias < 3,00** (hoy 3,00; el suelo medido es 2,50).
- **Score medio ≥ 96,05** y **mínimo ≥ 88** (no perder lo que la referencia ya tiene).
- **Behaviour**: el eje **Document** no baja (es el que mide «¿usa el mismo número de vistas?»).

**Riesgo declarado y su plan B**: al recortar, las celdas conservan la posición de la rejilla COMPLETA
⇒ quedan **huecos** en la hoja. Es el mismo límite que ya tienen las V-recetas adoptadas. Si el score
no llega al criterio, el plan B es **re-planificar la rejilla para N vistas** (`ViewLayoutPlanner.
PlanPartGrid` acepta hoy solo la rejilla fija) — tanda propia, porque toca el layout calibrado.

**Plan C, si nada de lo anterior cierra**: **adoptar solo el arranque reducido** (sin crecimiento).
Ya midió mejor que la rejilla completa, y es la opción más barata de todas.

**Cómo se mide**:
```bash
dotnet src/App/bin/Debug/net8.0-windows/App.dll "<.iam de Estructuras o Tolvas>" --generate
```
⚠️ **NO en el canario 14142**: no tiene receta de familia (11 planos, ninguno llega al soporte 8), así
que cualquier prueba que dependa de recetas sale «idéntica» **por inacción**.

**Documentar**: PENDIENTES (fila E9) · PLAN_VISTAS_MINIMAS (§estado) · ARQUITECTURA §21 · el veredicto
en el comentario del propio flag, con su evidencia.

### ⛔ EJECUTADO (94ª) — la causa era REAL, pero el techo NO estaba ahí

**Lo que se hizo**: la atribución cota→vista pasa de la caja del **TEXTO** al **ANCLA**
(`InventorDimensions.AnchorPoints` = `IntentX.PointOnSheet`, + `SnapshotQueries.OwnerViewIndex`). El
ancla está sobre la geometría dibujada ⇒ cae dentro de su vista siempre; el texto no, porque el
optimizador lo saca fuera legítimamente. De paso se unificaron las **dos** formas de leer anclajes que
había (`SnapshotReader.ReadAnchors` delega ahora en el helper) y el log declara las señales por
separado (`sin-vista(ancla)=…, qa=…`) para poder atribuir cada crecimiento.

**A/B completa, Soportación, los mismos 20 planos:**

> ⚠️ **CIFRAS SELLADAS (29ª, D2)**: las columnas Behaviour/Document/Drafting/Layout de estas dos
> tablas son **pre-31-07** — el comparador de entonces emparejaba 4 de 11 planos (corregido en la
> 96ª; CONTEXTO §CONOCIMIENTO DESCARTADO). El HALLAZGO cualitativo de abajo («quitar vistas sube
> el score y aleja del delineante») sigue vigente y re-confirmado; los NÚMEROS no valen para decidir.

| Config | Crecim. | Vistas | Score | Mín | Behaviour | Document | Drafting | Layout |
|---|---|---|---|---|---|---|---|---|
| Referencia OFF `20260730_102224` | – | 3,00 | 96,05 | 88 | **83** | **77** | 85 | **88** |
| (a) `sinVista=0`, decide el QA `20260730_133502` | 2 | **2,50** | **96,45** | 88 | 76 | 72 | 84 | 73 |
| (b) `sinVista` por **ANCLA** (94ª) `20260730_142851` | **4** | 2,55 | 96,15 | 86 | 77 | 74 | 84 | 73 |
| (c) `sinVista` por TEXTO (viejo) `20260730_134236` | 22 | 3,00 | 95,85 | 86 | n/m | n/m | n/m | n/m |

**La corrección funciona**: señal falsa 7-8 → **0-1** por plano · crecimientos **22 → 4** · score medio
+0,3 sobre (c). **Y aun así el criterio de aceptación NO se cumple**, y falla siempre lo mismo:

| Criterio | (a) | (b) |
|---|---|---|
| Vistas medias < 3,00 | ✅ 2,50 | ✅ 2,55 |
| Score medio ≥ 96,05 | ✅ 96,45 | ✅ 96,15 |
| Score mínimo ≥ 88 | ✅ 88 | ❌ 86 |
| **Document no baja** | ❌ 72 | ❌ 74 |

⭐ **EL HALLAZGO, que vale más que el flag**: **quitar vistas SUBE el score y ALEJA del delineante**
(Document 77→72/74, Layout 88→**73** en las dos variantes). Es el **mismo patrón exacto** que la A/B de
`EnableRecipeBudget` (score neutro, Behaviour peor) y es coherente con **DELTA-1**: el motor ya hace DE
MENOS que el humano, así que RECORTAR lo aleja más. **El QA premia la hoja despejada; el delineante no
dibuja hojas despejadas, dibuja las vistas que hacen falta.** Y esto refuta por medida una predicción
escrita en PLAN_VISTAS_MINIMAS («el Document debería ACERCARSE al delineante parco»).

**El Layout 88→73 pone número al riesgo que este plan ya declaraba** (al recortar, las celdas conservan
la posición de la rejilla COMPLETA ⇒ huecos) ⇒ **el techo real es el layout de la rejilla**:
- **Plan B es el único camino con sentido**: `ViewLayoutPlanner.PlanPartGrid` re-planificando para N
  vistas. **6 puntos de Layout (re-medido en la 96a; eran "15" con el comparador roto) en juego.** Tanda propia (toca layout calibrado).
- **Plan C DESCARTADO con medida**: «adoptar solo el arranque reducido» es la variante (a), la que
  **más** baja Document (72). Lo que en la 93ª parecía la opción barata es la peor de las dos.

**REVERT aplicado**: `EnableMinimalViewStart = false`, con toda la tabla en su comentario.
**Inercia PROBADA por medida, no por construcción**: canario nuevo `20260730_144641` ⇒ **25/25 planos
idénticos** a `20260730_131919` (ignorando `tiempo_analisis_ms`), `--banco` **verde** (2 mejoras, 22
iguales) y framework **89 pass / 0 fail / 1 skip**. Y control extra: `.decisions.json` **byte-idéntico**
al re-extraer un plano de la referencia con el binario nuevo ⇒ el refactor de anclas es neutro.

⚠️ **Trampa de método nueva (costó un exit 2 que parecía avería)**: `--comparar-decisiones` exige que la
corrida tenga sus `*.decisions.json`, y esos los produce **`--decisiones <carpeta>`** en una pasada COM
aparte. Sin ese paso dice «0 generado(s), ningún plano casó» y sale exit 2. Las corridas de referencia
ya lo tenían hecho; una corrida NUEVA, no. **Añadida a las trampas del final de este documento.**

---

## PASO 2 — COTAS SOLAPADAS Y DEMASIADO JUNTAS ⭐⭐

> Este paso tiene **dos frentes distintos** y conviene no mezclarlos: uno es **dureza** (¿detectamos
> todos los choques?) y el otro es **percepción** (¿parece ordenado?).

### 2.0 — Antes de tocar nada: la línea de base (obligatorio, 1 hora)

```bash
dotnet src/App/bin/Debug/net8.0-windows/App.dll --similitud "output/<corrida>"
```
```bash
dotnet src/App/bin/Debug/net8.0-windows/App.dll --comparar-decisiones "output/<corrida>" "C:\Users\jordinana\Desktop\Camarasa\227_idw"
```

Anotar, para los planos problemáticos: **`separacion_min_mm`**, **`texto_a_vista_media_mm`**,
`solapes_texto`, `cruces_leader_aprox`, `leader_media_mm`, `alineacion_pct`, y el eje **Layout** del
Behaviour. Sin esta línea de base, nada de lo que sigue es medible.

### 2.1 — FRENTE DUREZA: lo que hoy NO se detecta (corregir una premisa)

⚠️ **Aclaración necesaria**: `EnforceGeometryInsideSheet` **no** hace que el leader sea obstáculo para
otras cotas. Lo que hace (medido y adoptado en la 93ª-sexies) es que **la geometría dibujada de la
cota no se salga del BORDE ÚTIL de la hoja** — leader del radio y línea de la lineal incluidos. Es
otra cosa. Verificado hoy: **no existe ninguna regla que trate el leader o la línea de cota como
obstáculo frente a otras anotaciones** (0 referencias en el árbol).

**Acción 1 — medir si eso importa**: tomar 2-3 planos densos y contar cuántos leaders cruzan textos o
líneas de otras cotas. Si el recuento es alto, hay defecto real invisible; si es bajo, se cierra con
su número y se pasa al frente de percepción. **No añadir la regla sin este recuento.**

**Acción 2 — aviso de PROXIMIDAD EXCESIVA (no de solape)**: una regla de QA nueva
`pro-proximidad-anotaciones` que avise cuando la distancia entre las cajas de dos cotas baja de un
umbral. Punto de partida honesto: `MinDimensionTextSpacingCm = 1.3` (el que ya usa el alineador), y
la norma tiene además `MinDimensionSpacingMm = 7,0` (ISO 129-1) **declarada y sin consumidor**.
- **Categoría `pro-*` a propósito**: informa y **no toca el score** ni el gating del banco (así entra
  sin arriesgar el banco, que es la disciplina de la casa para reglas nuevas de oficio).
- **Criterio**: el banco sigue VERDE (por construcción, al ser `pro-*`) y el aviso aparece en los
  planos que un delineante llamaría «apretados». Si no aparece donde debe, el umbral está mal.

### 2.2 — FRENTE PERCEPCIÓN: el coste por vecindad (el knob nuevo)

**Estado real de las palancas** (verificado hoy, para no inventar):

| Palanca | Valor vigente | Qué hace |
|---|---|---|
| `DisplacementCostPerCm` | **12** | coste de alejar una cota de su sitio ideal |
| `LocalPressureCost` | **60** (ON desde la 79ª; 150 regresó en la 66ª) | penaliza ZONAS calientes (por zona, no por vecino) |
| `MinDimensionTextSpacingCm` | **1,3** | separación mínima que aplica el alineador |
| `LeaderLengthHighCost` | 700 (>10 cm) | leaders kilométricos |

**Lo que falta es el coste POR VECINDAD** (no por zona): una penalización que crezca cuando la
distancia entre las cajas de **dos cotas concretas** baja de un umbral. Diseño:

- Knob nuevo **`layout.neighbor_proximity_cost`**, **default 0 = comportamiento previo EXACTO**, en
  `DimensionLayoutOptimizer.Settings` y registrado en `CalibrationParameterBinder`.
- **Función convexa**, no lineal: suave al acercarse, severa al pegarse. Un coste lineal reproduce el
  problema que ya tiene `LocalPressureCost`.
- **Ponderado por importancia**: una cota crítica paga más por estar apretada que una auxiliar (el
  suelo semántico por cota ya existe y el optimizador ya lo consume).

**Cómo se elige el número — SIN inventarlo** (esto es la clave del paso):
```bash
dotnet src/App/bin/Debug/net8.0-windows/App.dll --auto-calibrar "<.iam>" --por-familia --evaluaciones 12
```
La auto-calibración busca el valor que **minimiza la distancia de estilo contra la biblioteca del
delineante**, y `--por-familia` da un valor por familia — que es justo lo que el usuario intuye
(Tolvas admite más apiñamiento que Estructuras).

**Criterio de aceptación**:
- `--banco` **verde** (el knob no compra errores).
- **`separacion_min_mm` se acerca a la del delineante** (dirección correcta, medida).
- El eje **Layout** del Behaviour no baja.
- Si sale ambiguo: **queda a 0** con los números en la mesa. Nada se adopta «porque parece mejor».

### 2.3 — Estilo de colocación por estrato (largo plazo, tras 2.2)

La receta por estrato ya dice **cuántas** cotas y **qué** vistas. El siguiente escalón es que diga
**cómo colocarlas**: separación típica y distancia cota-pieza por estrato (`texto_a_vista_media_mm` ya
se mide en los 227). Camino: enriquecer el `DocumentPlan` con una «receta de colocación» que el
optimizador consuma. **Gated** hasta que 2.2 tenga veredicto: sin el coste por vecindad, un estilo por
estrato no tiene con qué expresarse.

---

## PASO 3 — El pendiente CENTRAL: que el motor GENERE las cotas que faltan (DELTA-1) ⭐⭐⭐

**Por qué es el central**: el motor acota **3,5 cotas de media** donde el delineante pone **8,3**. Y
hoy quedó demostrado que **no se arregla desde los otros lados**:
- Un **techo** de cotas lo empeora (`EnableRecipeBudget`: Behaviour 83→80).
- **Enlazar** las cotas que hay (ALIGN A1, hecho) no crea las que faltan: en piezas el enlace es flojo
  precisamente porque **sus cotas las crea *Retrieve***, no el motor (N1 imposible para ellas).

**Qué hay que construir**: un generador de las cotas que el delineante pone y *Retrieve* no trae —
**posiciones de taladros, espesores, alturas de resalte**. Materia prima disponible: la señal 3D
(`HoleRecognitionEngine`, `PatternRecognitionEngine`, `FunctionalSurfaceRecognitionEngine`), el
`AlignmentRegistry` (N1 al crear) y la cobertura del §5 del QA para saber qué falta.

**Criterio de aceptación**: la **mediana de cotas por plano se acerca a la del estrato** (2 en
`Estructuras×Chapa×simple`, 5 en Tolvas, 23 en `Chapa×media`) **por adición**, con banco verde y el
eje **Drafting** del Behaviour subiendo. Es tanda propia (2-3 días) y es la respuesta real a «cómo se
acotan bien los planos de fabricación automáticamente».

---

## PASO 4 — Cerrar lo que está a una línea o a una medida

| # | Pendiente | Qué falta exactamente |
|---|---|---|
| 4.1 | **Estrato en políticas** (`EnableStratumPolicies`) | **1 línea por llamador**: que el camino de conjunto/estructura declare su nivel al llamar a `EffectiveViews`/`EffectiveSections` (hoy pasan null y **sin nivel no hay estrato**, por diseño). Luego su A/B en Estructuras |
| 4.2 | **DELTA-3 re-medir** | El eje es **tipo de pieza** (`Estructuras×Placa×simple` secciona el **92 %**), no la geometría interior. Medir interior del modelo ↔ sección real |
| 4.3 | **DELTA-5 reformular** | Describe un **reparto en DOS planos** y el comparador empareja plano a plano: hay que comparar conjuntos de planos del mismo modelo |
| 4.4 | **Re-medir el estrato sobre el corpus LIMPIO** | Las 10 contradicciones se midieron sobre los 227 (con 22 % de copias); rehacerlo sobre los 176 |
| 4.5 | **ALIGN A2** | Matcher de proximidad pleno con los tres niveles ya declarados; y que un N3 nunca se presente como hecho (ya garantizado por tipo) |
| 4.6 | **Depósitos sin receta** | El outlier más informativo (10 vistas · iso 88 % · sección 100 %) no alcanza soporte en ningún nivel: agrupar por **tipo de pieza** en vez de por proyecto |

---

## PASO 5 — Corridas pendientes (horas de Inventor, código listo)

| # | Corrida | Qué da |
|---|---|---|
| 5.1 | **A1 §10**: `corrida_nocturna.ps1`, 2 pasadas sobre los 227 | Behaviour y delta REALES a escala (hoy solo medido en 3 proyectos) |
| 5.2 | **A3**: perfil Assembly · contacto fino · SheetMetal-desde-pieza | Tres motores **escritos y jamás corridos** — el riesgo más alto del árbol |
| 5.3 | **D9 v2** | Angulares de bocas (19-24 % de las cotas del conjunto humano) + hoja/escala de arranque para conjuntos grandes |
| 5.4 | **PDFs de los 227** | `--exportar-pdf` (verbo nuevo, ya listo) |

---

## PASO 6 — Bloqueado por señal o por volumen (no forzar)

**CRIT-P** (principios): exige causalidad **≥60 %**, hoy **0 %** — es análisis, no código ·
**Norma por plano**: el eje 6 del estrato sigue ciego (leerla del cajetín) ·
**Estructura-vs-Conjunto**: el weldment **no existe** en el corpus (0/180), hace falta otro
discriminante · **Inspection**: ciega (**0/218** toleradas) · **Learning Loop pleno**: meses de planos.

---

## DECISIONES DEL USUARIO (pendientes, no técnicas)

| # | Decisión | Estado |
|---|---|---|
| U1 | ~~**El commit** de las 44 modificaciones~~ | ✅ **HECHO por orden del usuario: `8884982`** (45 ficheros, +4.517/−178), pusheado a `main`; hook pre-commit verde |
| U2 | **Fase II** (`politicas-montaje-conjunto.json`, 49 políticas) | **Decidido: esperar** a que la Fase I (fabricación) esté fina |
| U3 | **6 huérfanos** a 0 referencias | **Decidido: mantener** documentados con su consumidor previsto |
| U4 | **B5**: regenerar el banco con el QA estricto | Con Geom-hoja adoptado, el banco vigente se queda corto |
| U5 | **C1/C2/C3**: sesiones con el delineante | El pendiente más antiguo del proyecto |

---

## PROTOCOLO DE CADA A/B (para no repetirlo en cada paso)

```
A = referencia vigente (banco + corrida de referencia)
B = misma entrada + el flag/knob a prueba
Jueces: --banco · --validacion · Behaviour (--comparar-decisiones) · --similitud · tiempos
Adoptar solo si: el banco no regresa Y el eje objetivo mejora
Si sale ambigua: queda OFF con los números en la mesa. El REVERT va SIEMPRE en el comentario
                 del flag, con la evidencia que lo justificó.
```

**Y comprobar SIEMPRE que el mecanismo actuó** (la lección más cara de la 93ª): busca su huella en el
log (`consumo_delineante`, `[E9]`, `Presupuesto de cotas POR RECETA`) o en la salida (nº de vistas,
nº de cotas). Un flag ON que no deja huella **no ha actuado**, y su A/B no vale.

**Las cinco trampas ya pagadas**: juzgar por exit code · comparar `.quality.txt` por hash
(`tiempo_analisis_ms` es un reloj) · `CI.ps1` sin `-Corrida` · compilar con Inventor abierto (regla
50ª) · **usar el canario para A/B de recetas** (no tiene receta: «idéntico» es inacción).

**Y la 9ª, de la 96ª — ELEGIR EL SUJETO DE LA A/B**:
9. ⭐ **Una A/B sobre un proyecto SANO mide el ruido del sistema, no el efecto de la palanca.** El
   coste de confort se probó primero en **Soportación** (7 cruces, leader máx **71 mm**) y dio un
   movimiento mínimo — pero es que ahí casi no había defecto que corregir. Los proyectos con el
   problema son el **canario** (P010: leader **237 mm**) y el **Depósito** (Virola: **737 mm**).
   ⇒ **Antes de lanzar una A/B, comprobar que el sujeto TIENE el defecto que se quiere arreglar**, y
   cuantificarlo. El margen de mejora varía por proyecto tanto como el efecto que se busca.

**Y las tres que se pagaron en la 94ª**:
6. **`--comparar-decisiones` sin `--decisiones` antes**: exige los `*.decisions.json` de la corrida, que
   los crea `--decisiones <carpeta>` en una pasada COM aparte. Sin ellos: «0 generado(s), ningún plano
   casó» y **exit 2** — parece avería y es un paso que falta. Las corridas viejas ya lo tenían hecho.
7. **En PowerShell `$a` ES `$A`**: un script de comparación usó `$a`/`$b` de bucle teniendo parámetros
   `$A`/`$B` y los pisó ⇒ tabla con **todos los deltas a 0**, o sea un falso «no hay diferencias». Se
   cazó porque el encabezado imprimió un objeto donde esperaba un nombre de corrida.
8. **El detector de flags dispara DURANTE una A/B** (poner a `true` un flag cuyo comentario dice «OFF
   por defecto»). Es correcto: el estado de A/B es transitorio ⇒ se compila con `dotnet build` directo
   y el CI verde se exige al estado FINAL. ⛔ **No debilitar el detector por esto.**
