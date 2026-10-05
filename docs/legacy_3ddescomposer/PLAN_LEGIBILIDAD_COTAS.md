# PLAN — COTAS CORRECTAS PERO DEMASIADO JUNTAS (legibilidad del acotado)

> **Origen**: segundo análisis externo aportado por el usuario (2026-07-31). Su premisa —«las cotas
> son correctas y están en el sitio correspondiente; el problema es que están demasiado juntas y a
> veces ilegibles»— **acota el problema al LAYOUT FÍSICO**, no a la semántica ni al plan de acotado.
> Esa acotación es valiosa y este plan la asume.
>
> ⚠️ **No he visto el plano.** El diagnóstico del caso concreto no está verificado por mí. Lo que sí
> está verificado, una a una, es cada afirmación técnica del análisis (§1).

---

## §1 — VERIFICACIÓN del análisis, afirmación por afirmación

| Afirmación | Estado REAL medido | Veredicto |
|---|---|---|
| «El sospechoso es `AutoArrangeDimensions`» | **NO EXISTE**. Tampoco `DimensionPlacement`, `CollisionDetection` ni `DimensionLayoutContext`. El motor real es **`Core/Layout/DimensionLayoutOptimizer`** | ❌ **nombres de otro sistema** — el diagnóstico puede valer, la ubicación no |
| «No debería ser `distance > 0` sino `distance >= minimumSpacing`» | **Ya es así**: `LayoutBox.IntersectsInflated(other, gap)` y el parámetro **`DimensionGap`**, hoy `2 × MinDimensionTextSpacingCm + DimensionClearanceBoostCm` ≈ **≥2,6 cm** entre textos de cota (más exigente que frente a vistas, a propósito) | ⚠️ **YA HECHO** |
| «El mínimo debería depender de la escala del plano» | El **paso** del optimizador (`StepCm`) ya escala con el tamaño del texto de la hoja (comentario propio: en A0 un paso fijo separaba peor). El **gap** no escala | 🟡 **parcial** — el gap fijo sí es candidato |
| «Considera solo la posición del texto, no la caja real de la anotación» | ⭐ **Ver §2: es correcta en la práctica, y por una razón muy concreta** | ⭐ **EL HALLAZGO** |
| «Faltan como objeto espacial la línea de cota, auxiliares, flechas, leader» | El Core **YA los admite**: parámetro `Shape` = «geometría que la cota dibuja además del texto (línea de cota + auxiliares, leader, arco)» | ⚠️ existe… pero ver §2 |
| «Solape entre líneas auxiliares que hace ilegible el plano» | **Sin regla**: nada trata el leader ni la línea de cota como obstáculo frente a otras anotaciones (0 referencias, verificado en la 93ª-octies) — es el hallazgo **F-05** de la auditoría | ✅ **correcta** |
| «Estrategia de apilamiento por zonas en vez de desplazar +10, +20, +30» | El optimizador no apila linealmente: hace descenso coordinado con coste de desplazamiento, dirección preferente por tipo de cota y peso por importancia (`DisplacementWeight`) | ❌ **la premisa no se sostiene** |
| «Colisiones como restricciones DURAS, no como coste a minimizar» | Hoy son **coste** (`DimensionOverlapCost`, `ViewOverlapCost = 4000`) | ✅ **correcta como descripción**; ver §3 antes de cambiarlo |
| «No lo arreglaría subiendo `FillFraction = 0.90`» | `FillFraction` existe (2 refs) | ✅ **de acuerdo, y por partida doble** — ver §3 |

---

## ⛔⛔ §2 — RETRACTADO (31-07): EL HALLAZGO ERA FALSO

> **Lo que afirmé**: que el optimizador colocaba las cotas viendo **solo cajas de texto**, porque
> `Shape:` aparecía **0 veces** en `src\Inventor`.
>
> **Por qué era falso**: busqué la sintaxis de **argumento con NOMBRE** (`Shape:`) y el código lo pasa
> **POSICIONALMENTE** — `DrawingLayoutHelpers.cs:1485`:
> `new DimensionLayoutOptimizer.Item(m.Box, HorizontalText: …, m.DirX, m.DirY, m.Shape, weights[i])`.
> El propio código lo dice en un comentario tres líneas antes: *«La forma real (shape) SÍ se pasa»*.
>
> **Lo que el optimizador SÍ tiene, verificado**: construye la forma real de cada cota
> (`TryGetDimensionShape` → `LinearShape`/`LeaderShape`/`AngularShape`, con línea de cota, anclajes,
> leader y arco) · penaliza **cruces entre geometrías** (`ShapesCross` + `LineCrossingCost`) ·
> penaliza la **longitud del leader** (`LeaderLengthCost`) · y penaliza la **profundidad de confort**:
> *«más allá del umbral, cada cm de alejamiento de la línea respecto a sus anclajes paga, aunque no
> haya ningún conflicto»* (`EnableComfortDepth`, ON).
>
> ⇒ **No falta modelado. Y por tanto el «paso 3º: cablear Shape» NO EXISTE como trabajo.**
>
> **La tercera vez en esta sesión que un recuento/grep mío produce un hallazgo falso creíble** (134
> tipos «muertos» que eran 9 · «60-67 cruces» que eran 28-42 · esto). El patrón es siempre el mismo:
> *ausencia de coincidencias en un grep ≠ ausencia del mecanismo*. Un grep sin refutación no es un
> hallazgo, y aquí llegó a sostener una sección entera del plan.

### Entonces, ¿por qué el plano se lee mal?

La pregunta correcta ya no es «¿qué le falta al optimizador?» sino **«¿por qué, teniéndolo todo, deja
auxiliares de 29 cm y leaders de 737 mm?»**. Con lo medido, las hipótesis vivas son de **calibración**,
no de mecanismo:

1. **Los umbrales/pesos son demasiado permisivos** para estos casos (`LineCrossingCost` está declarado
   como *menor* que el de solape a propósito: «un cruce de líneas es un defecto menor que un solape»).
2. **La geometría no deja sitio mejor** y el óptimo alcanzable es ése — en cuyo caso el problema es de
   COMPOSICIÓN (vistas/escala/hoja), no de layout.
3. ⭐ **P010 es CHAPA**, y la decisión **B4** lleva abierta desde la 87ª con atribución cerrada: *«sin
   calibración P010=94; con la fila Chapa=80»*. La fila **Chapa** de `calibracion-perfiles.csv` es
   sospechosa desde hace tandas y **nadie la ha retirado ni recalibrado**.

**Lo que sobrevive intacto de este plan**: la línea base medida (§2-ter), el hecho de que **PRO-05 ve
la auxiliar de 29,4 cm y no puntúa** (§2-bis), y que **P010 saca 94 siendo inservible**.

<details><summary>§2 original (FALSO — se conserva por trazabilidad)</summary>

## §2 — ⭐ EL HALLAZGO: el optimizador y el juez NO miran el mismo objeto

`DimensionLayoutOptimizer` acepta un parámetro **`Shape`** con la geometría que la cota dibuja además
del texto, y su propia documentación avisa:

> «**Sin forma, la cota participa solo por su caja de texto.**»

**Medido**: `Shape:` aparece **0 veces en `src\Inventor`**. La única construcción con forma está en
`Core/Quality/QualityProfessionalRules.cs` — es decir, **en el QA**.

⇒ **El optimizador COLOCA las cotas viendo solo cajas de texto, y el QA las JUZGA después viendo la
geometría completa.** Optimizador y juez trabajan sobre objetos distintos.

**Y esto explica el síntoma exacto que describe el usuario**: dos cotas pueden tener sus textos a
≥2,6 cm —el optimizador las da por bien separadas— y aun así cruzar sus líneas de cota, auxiliares y
leaders, que él nunca vio. *Las cotas están en el sitio correcto y el plano se lee mal.*

**No es un motor que falte: es un cable que no está puesto.** Y es coherente con la interferencia
tipo **G** de la auditoría (información que se calcula y no llega a su consumidor).

### ⭐⭐ Y el juez que SÍ puntúa mide justo lo que el optimizador no ve

`cruce-linea` **es una categoría que PUNTÚA** (peso 2, en `DrawingQualityAnalyzer`, no en las `pro-*`)
y su definición es literal: «**parejas cuyas geometrías dibujadas se cruzan**». Mientras tanto,
`QualityProfessionalRules` —el único sitio donde `Shape` sí está cableado— es **`pro-*` y NO puntúa**.

⇒ **La forma de la cota está conectada exactamente donde no tiene consecuencia, y desconectada donde
sí la tiene.** El optimizador es penalizado por cruces que nunca pudo evitar porque no los modelaba.

### La medida que lo convierte en hecho

| Corrida | Planos | `cruce-linea` | Planos afectados | Solapes de TEXTO |
|---|---|---|---|---|
| Depósito `20260731_092531` | 28 | **67** | 13 (**46 %**) | **2** |
| Canario `20260730_144641` | 25 | **60** | 13 (**52 %**) | **0** |
| Soportación `20260730_102224` | 20 | 10 | 4 (20 %) | **0** |

**La asimetría es la prueba**: los textos casi **nunca** se solapan (0-2 en 73 planos) y las geometrías
se cruzan **60-67 veces**, en la **mitad** de los planos. El optimizador resuelve con precisión lo que
modela y falla sistemáticamente en lo que no ve. Es difícil explicar esa asimetría de otro modo.

⚠️ **Lo que esto NO prueba todavía**: que sea la causa del plano concreto del usuario (no lo he visto)
y que cablear `Shape` reduzca los cruces — eso lo dirá **C1 y su A/B**. El recuento de arriba es la
línea base contra la que medirlo: **67 · 60 · 10**.

---

</details>

## §2-bis — EL PLANO REAL (P010): lo que SÍ se sostiene

El usuario aportó una imagen de **`01.02_14142-9077-301-P010`** («Tapa secundaria», AISI 304 LC, 6 mm),
visualmente inservible: líneas de cota atravesando la hoja entera, un racimo de textos ilegibles abajo
a la izquierda y un detalle enorme suelto a la derecha.

**Su informe de calidad real** (corrida `20260730_144641`):

```
Score: 94
- [cruce-linea] La línea de la cota '250,00' cruza la de '448,43'.        (×3, SÍ puntúa, peso 2)
- [pro-estilo-lineas] Auxiliar de '250,00' de 29,4 cm (> 10) —
                      la cota vive lejos de su elemento (PRO-05).          (×8, NO puntúa)
- [pro-agrupacion-familias] Fila con familias mezcladas…                   (×6, NO puntúa)
- leader_longitud_max_mm: 237,2 · cruces_aprox: 6 · solapes_texto: 1 · separacion_min_mm: 23,1
```

⭐ **El sistema VE el defecto exacto y lo describe mejor que nosotros** — «la cota vive lejos de su
elemento», auxiliares de **29,4 cm**— y le pone **94 sobre 100**, porque `pro-*` no puntúa ni gatea.

⚠️ **Corrección (31-07)**: aquí afirmé que el optimizador «no ve» la forma. **Es falso** — ver §2
retractado. El optimizador la ve, penaliza cruces, longitud de leader **y** profundidad de confort.

**Lo que SÍ se sostiene, y sigue siendo un hallazgo real:**
- **PRO-05 ve la auxiliar de 29,4 cm y NO puntúa** (`pro-*`: no entra en el score ni en el gating del
  banco). El sistema describe el defecto mejor que nosotros y no le da consecuencia **en el score**.
  ⚠️ Matiz honesto: sí tiene consecuencia **en el layout**, vía la profundidad de confort del
  optimizador — así que no es un bucle abierto, es un coste que **no está bastando**.
- **P010 saca Score 94 y es inservible.** Eso no lo toca ninguna corrección de mi diagnóstico.

**Criterio para cualquier intento**: `pro-estilo-lineas` **baja** (hoy 8 avisos en P010) ·
`leader_longitud_max_mm` baja de 237,2 · banco verde · gate **R1** en verde.

⚠️ **Y el dato que reordena todo el proyecto**: **P010 puntúa 94 y es inservible**. Ninguna cantidad de
optimización del score va a arreglar este plano, porque el score ya dice que está bien. Es **F-01 y
F-04 en su forma más literal**, y con una imagen delante.

---

## §2-ter — ✅ PASO 1 EJECUTADO: LÍNEA BASE DE LEGIBILIDAD (31-07)

Medida sobre **72 planos** de tres corridas. Datos crudos en
[`auditoria/C1_LEGIBILIDAD_BASELINE.csv`](auditoria/C1_LEGIBILIDAD_BASELINE.csv). **Solo mide; no toca
nada.** Es la línea base contra la que se juzgarán los pasos 3º y 4º.

| Corrida | Planos | `[cruce-linea]` | Auxiliares LARGAS (PRO-05) | `solapes_texto` | `separacion_min` media |
|---|---|---|---|---|---|
| Canario `20260730_144641` | 25 | **28** (13 planos) | **18** (8 planos) | 7 | 42,8 mm |
| Depósito `20260731_092531` | 27 | **42** (13 planos) | **18** (7 planos) | 4 | 39,9 mm |
| Soportación `20260730_102224` | 20 | 7 (4 planos) | **14** (6 planos) | 0 | 45,2 mm |

**Los peores planos:**

| Score | Cruces | Aux. largas | Leader máx | Plano |
|---|---|---|---|---|
| **65** | **14** | 3 | — | `12659-20-300 Deposito…_Conjunto_Acotado` |
| **82** | 5 | 3 | **737 mm** | `06_12659-20-349 Virola` |
| **94** | 3 | 3 | 237 mm | `01.02_14142-9077-301-P010` ← el de la imagen |

### ⚠️ Dos correcciones que salen de medir bien

1. **Mi recuento anterior estaba inflado.** Dije «60-67 cruces» contando toda línea que mencionara
   `cruce-linea` —incluidas las de `diagnostico_causa`—. Filtrando solo las incidencias `[cruce-linea]`
   reales son **28 · 42 · 7**. Siguen siendo el defecto dominante frente a 0-7 solapes de texto, pero
   el número correcto es la mitad. *(Segunda vez en esta sesión que un recuento automático mío sale
   inflado: la regla «un recuento no es un hallazgo hasta refutarlo» se gana el sueldo.)*

2. ⭐ **«Demasiado juntas» NO es lo que dice la medida.** La separación mínima media es de **40-45 mm**,
   muy por encima de los **7 mm** de la norma. **Las cotas no están juntas: lo que satura el plano son
   las líneas que lo atraviesan** — auxiliares de 29 cm y leaders de hasta **737 mm** (la Virola, con
   score 82). El plano se lee mal por **LONGITUD**, no por **PROXIMIDAD**.

**Consecuencia directa para el orden del plan**, y es un cambio real:
- El paso **2º (regla `pro-proximidad-anotaciones`)** BAJA de prioridad: mediría un problema que **no
  existe** con estos datos. Se conserva como red normativa, no como remedio.
- Los pasos **3º (cablear `Shape`)** y **4º (PRO-05 al coste)** son los de mayor valor: son los dos que
  atacan **longitud**, que es lo que la medida señala.

---

## §2-quater — TERCER ANÁLISIS EXTERNO (31-07): «islas de información». Revisión punto por punto

| Propuesta | Estado REAL verificado |
|---|---|
| **1. Agrupar en bloques/islas** («estas 4 cotas son del agujero, ponlas juntas») | ⚠️ **LA REGLA YA EXISTE Y DETECTA**: `pro-agrupacion-familias` (PRO-03/04) — *«Fila con familias mezcladas (LinealHorizontal+LinealVertical): '250,00', '448,43', '1,00' — un delineante las agruparía»*. **~9 avisos en P010.** Pero es `pro-*`: **no puntúa ni realimenta al optimizador**. No hay que crearla — hay que **darle consecuencia** |
| **2. Priorizar las cotas críticas** | ✅ **YA EXISTE**: `DisplacementWeight` + suelo semántico (`EnableSemanticLayoutPriority`). El código lo dice: *«las funcionales llevan peso alto — cuesta más moverlas y el descenso coordinado prefiere ajustar las auxiliares a su alrededor»* |
| **3. Acercar el DETALLE a lo que detalla** (las diagonales larguísimas del Detalle E) | ⭐ **HUECO REAL, el único de los cuatro**. Lo único que existe es `MoveDetailViewsOffTable` — apartar detalles **de la tabla**. **Nada optimiza la posición de un detalle respecto a su elemento**, y sus líneas de referencia son precisamente las que cruzan la hoja |
| **4. «No esconder el desarrollo: el taller lo necesita»** | ✅ **De acuerdo**, y refuerza dejar **L1 en baja prioridad**. Además **L2 ya cubre el argumento**: el taller tiene su DXF de corte, así que la discusión «ocultar o no» dejó de ser urgente |
| **Diagnóstico: «el optimizador juntó todo sin orden y se montan unas encima de otras»** | ❌ **CONTRADICHO POR LA MEDIDA**: separación mínima media **40-45 mm** (norma: 7) y **0-7 solapes de texto** en 72 planos. Las cotas **no están apiñadas**. Lo que satura son las **líneas largas** — §2-ter |

⭐ **El patrón que emerge, y es el hallazgo de fondo**: van **DOS reglas `pro-*`** que **ven** defectos
reales del plano de P010 y **no tienen consecuencia en el score**:

| Regla | Qué ve en P010 | ¿Puntúa? |
|---|---|---|
| **PRO-03/04** `pro-agrupacion-familias` | ~9 filas con familias mezcladas | **no** |
| **PRO-05** `pro-estilo-lineas` | 8 auxiliares «la cota vive lejos de su elemento» (hasta 29,4 cm) | **no** |

Es **F-04 de la auditoría con nombres y apellidos**: el sistema diagnostica el plano mejor de lo que
lo puntúa. Y encaja con **H1**: no falta criterio, falta que el criterio **pese**.

**Se añade al plan como C6** (después de H1, porque comparten arreglo): que la señal de agrupación
entre en el coste del optimizador, no solo en el informe. Y **C7**: optimizar la posición del detalle
respecto a su elemento (el hueco real del punto 3).

## §2-quinquies — VISTAS SIN INFORMACIÓN en conjunto/montaje: el instrumento estaba roto

> **Petición del usuario (96ª)**: *«en los planos de montaje y de conjunto, aquella vista que no tenga
> información relevante (cotas o elementos que no aparezcan en otras vistas) no se debe ni dibujar»*.

**Regla de oficio correcta.** Pero el instrumento con el que se iba a decidir **mentía**: la estadística
`vistas_minimas` atribuía las cotas por la **posición del TEXTO** (`DimensionInfo.OwnerViewIndex`), y el
optimizador saca los textos fuera de su vista **legítimamente**. Resultado: el conjunto del Depósito,
con **32 cotas** y 5 vistas, reportaba *«4 ortogonales, 4 SIN cota; faltan por expresar 32»* — el
**100 %** de las cotas sin atribuir. No eran cuatro vistas mudas: era la atribución fallando entera.

✅ **ARREGLADO (96ª)**: `MinimalViewReport` atribuye ahora por **ANCLA**, reutilizando
`DimensionInfo.Anchors` que **ya viaja en el snapshot** — sin una sola llamada COM nueva. Es el mismo
arreglo que la 94ª hizo en `tryGrowViews`, en el sitio donde había quedado pendiente.

**Re-medido en el canario `20260731_110728`:**

| Plano | Antes (por TEXTO) | **Ahora (por ANCLA)** |
|---|---|---|
| `14142-9077-301_Conjunto_Acotado` | 4 orto, **4 SIN cota**, 22 sin expresar | 4 orto, **1 SIN cota** · cotas en Superior, Frontal, Lateral |
| `E01_Acotado` | 4 orto, **4 SIN cota** | 4 orto, **1 SIN cota** |
| `E02_Acotado` | 4 orto, **4 SIN cota** | 4 orto, **1 SIN cota** |
| `E03_Acotado` | 4 orto, **4 SIN cota** | 4 orto, **1 SIN cota** |

⭐ **El margen real de la regla: 1 vista de 4, no 4 de 4** — pero es **consistente en los cuatro planos**
y ya no queda ninguna cota sin atribuir. Hay un frente auténtico, y ahora con su tamaño medido.

**Control**: **25/25 planos idénticos** a la referencia `20260730_144641` ignorando el reloj y la
estadística corregida ⇒ el arreglo es **informativo puro**, como debía ser. *(Y matiza algo que yo había
dicho con demasiado énfasis: el instrumento mentía, sí, pero **no dirigía ninguna decisión** —
`vistas_minimas` no la consume nadie ni entra en el score. El riesgo era futuro, no presente.)*

### Lo que TODAVÍA no se mide: el segundo criterio del usuario

*«…o elementos que no aparezcan en otras vistas»*. Una vista sin cotas pero con **geometría única** SÍ
informa, y eso **no se mide en absoluto** hoy: E9 solo cuenta cotas. Antes de borrar esa 4ª vista hay
que comprobar que tampoco aporta geometría propia — si no, se destruiría información en vez de ruido.
**Ese es el trabajo pendiente de esta regla**, y va antes que cualquier cableado.

## §2-sexies — 98ª (03-08): OBSERVAR ANTES DE RESTRINGIR — el corpus juzga a las reglas

> **Revisión del usuario (98ª)** sobre las reglas PRO, aceptada e implementada: las reglas no
> tienen todas la misma certeza, y **ninguna se convierte en coste/restricción sin medir antes si
> el delineante la respeta** (la lección RowContract: primero observar, medir y aprender la regla).
> El cableado de `pro-agrupacion-familias` al coste del optimizador que este plan traía como C6
> queda **GATED a esa medición** — y el piloto sugiere que se habría implementado un error.

**Implementado ese día** (build 0/0, suite 76 OK, salida de generación intacta):

1. **`ProConfidence` (High/Medium/Low) en `ProFinding`**, asignada regla a regla: PRO-01/02 y
   PRO-07 y PRO-11 **High** (defecto objetivo) · PRO-03/04 **Medium** (señal con excepciones
   legítimas — el delineante puede mezclar `Ø20 · 120 · 250` si es lo más claro) · PRO-05 **Medium**
   (umbral fijo sin calibrar) · PRO-09 **Medium** (proximidad geométrica ≠ fila funcional) ·
   PRO-14/16 **Low** (heurística sin la semántica que necesita). Los mensajes no cambian; la
   confianza es dato para la estadística, no para el score.
2. **`--pro-corpus <carpeta> [--max N]`** (`ProCorpusAuditor` + refactor
   `DrawingQualityAnalyzer.ExtractProfessionalFindings`): los MISMOS analizadores PRO del QA de
   generación ejecutados sobre los .idw HUMANOS — anti-divergencia por construcción. Salida:
   `pro-corpus.csv` (hoja × categoría × confianza, con denominador) + resumen.
3. **El alcance como knob** (`layout.max_stagger_attempts`, antes `const` 12): la restricción
   ACTIVA que H2 confirmó, por fin medible (12 = comportamiento exacto; con
   `comfort_depth_cost_per_cm` ya expuesto, el experimento «alcance + gradiente» es de dos knobs).

**⭐⭐ EL BARRIDO COMPLETO (227/227 planos · 237 hojas · 221 con cotas), cruzado con la corrida
generada de referencia (`20260731_141954`, 25 planos) — la tabla que CIERRA el frente:**

| Regla | Humano (% hojas) | Motor (% planos) | Veredicto |
|---|---|---|---|
| `pro-agrupacion-familias` [Medium] | **43 %** (378 avisos) | 52 % | Los dos mezclan por igual ⇒ **penalizar alejaría del estilo**. Cerrado en negativo |
| `pro-estilo-lineas` PRO-07 [High] | **49 %** (311) | ~56 % (40 avisos las dos) | Auxiliares largas y cruces son **oficio normal** ⇒ sin coste |
| `pro-estilo-lineas` PRO-05 [Medium] | **38 %** (254) | (incluido arriba) | Ídem — el umbral 10 cm marca al humano casi tanto como al motor |
| `pro-jerarquia-invertida` [High] | **32 %** (284) | **4 %** (1 aviso) | ⭐ Invertido: **el motor respeta la jerarquía MÁS que el humano**. La regla es más estricta que el oficio — bajar a Medium es candidato |
| `pro-vistas-desalineadas` [Medium] | **44 %** (160) | **0 %** | El humano desalinea; la rejilla no. Irrelevante como palanca |
| `pro-detalle-colocacion` [High] | **3 %** (8) | 0 % | Limpios los dos ⇒ **única regla validada como defecto real** (High merecido) |
| `pro-tolerancias` [Low] | **0 %** | 0 % | Sin señal en el corpus — Low confirmado; sigue como red |

**Conclusiones que reordenan el plan** (03-08):
1. ⛔ **«PRO-\* al coste» (C6) CERRADO EN NEGATIVO por medida** — ninguna regla muestra el patrón
   *humano-limpio / motor-sucio* que justificaría un coste. La 2ª revisión del usuario evitó
   implementar un error: el coste de agrupación habría empujado al motor lejos del delineante.
2. ⭐ **El gap real con el humano sigue siendo la LONGITUD**: leader_media humano ~40 mm vs 70+ del
   motor (E10) y las auxiliares exiliadas de P010. Eso no lo mide ninguna categoría PRO como gap —
   lo miden `leader_media_mm`/`leader_longitud_max_mm`. **El candidato nº 1 pasa a ser el
   experimento alcance + gradiente** (`layout.max_stagger_attempts` + `comfort_depth_cost_per_cm`).
   ⛔ **CERRADO EN NEGATIVO el mismo día (2 corridas, predicciones escritas)**: alcance 24 solo =
   banco rojo (escapatorias lejanas baratas); 24 + confort 36 = **P010 leader_max 237,2 IDÉNTICO y
   la auxiliar de 29,4 cm inmóvil** — el camino de vuelta está **bloqueado por la geometría**
   (cruzaría la pila de cotas intermedia). 3ª confirmación de H2, esta vez con alcance y gradiente
   simultáneos: ni el precio ni el alcance eran la restricción — lo es la COMPOSICIÓN. Knobs
   revertidos a 12 (quedan expuestos para calibración). **El testigo pasa al DETALLE**:
   [PLAN_DETALLE_DELINEANTE.md](PLAN_DETALLE_DELINEANTE.md) (P1 = DetailPlacementPlanner).
   ⭐ **La tabla plano a plano de los 5 regresados añade el matiz decisivo** (hipótesis A
   confirmada, no B): el gradiente SÍ actuó pero **solo sobre las cotas móviles, apretándolas
   entre sí** — `separacion_min` P010 **23,1→1,2 mm** (bajo la norma de 7) y P004 66,7→17,3;
   P004 leader_max incluso empeoró (50→78) — mientras la exiliada seguía congelada. Un confort
   intermedio (24) queda **descartado sin gastarlo**: la métrica objetivo es inmóvil (bloqueo
   geométrico), cualquier precio solo gradúa el daño colateral. P010/P019 están además fuera de
   la cobertura del comparador (Behaviour no medible para ellos).
3. Datos crudos: `227_idw\pro-corpus.csv` (hoja × categoría × confianza, con denominador).
   ⚠️ Los totales de «avisos» humanos son SUELO (el Cap recorta a 3+resumen por categoría y hoja);
   los % de hojas afectadas no se ven afectados por el Cap.

---

## §3 — LO QUE NO SE HACE (y por qué)

1. **No se sube `FillFraction` ni se separan las cotas «más»**. El análisis acierta, y hay un motivo
   más fuerte que el suyo: **quitar o alejar información SUBE el score y ALEJA del delineante**,
   medido dos veces (techo de cotas: Behaviour 83→80 · arranque mínimo de vistas: 83→76). Separar por
   separar cae en el mismo sitio. Desde R1 el **gate de comportamiento** lo rechazaría solo.
2. **No se convierten las colisiones en restricciones DURAS de entrada.** El proyecto ya pagó esa
   lección: la guardia QA-alineada del multi-arranque existe porque *«descruzar dos cotas nunca debe
   comprarse al precio de un leader kilométrico»*. Una restricción dura sin válvula de escape produce
   exactamente eso. Se puede endurecer **después** de medir, y con su A/B.
3. **No se toca `SemanticRole`, `DimensionPlan`, Retrieve ni la selección de vistas** — el análisis lo
   dice y se comparte: si las cotas son correctas, esa parte no es el problema.

---

## 📌 ESTADO DE §4-§5 (cotejo 2026-08-03 contra PENDIENTES) — el frente MIGRÓ a composición

- **C1 (cablear Shape)**: ⛔ NO EXISTÍA como trabajo (§2 retractado — ya estaba cableado).
- **Paso 2º (atribuir el defecto)**: ✅ CERRADO — cadena completa medida: H1 refutada (precio) →
  H2 confirmada (alcance) → 98ª: alcance+gradiente ⛔ (bloqueo GEOMÉTRICO) → 99ª: **P1.b demostró
  que era la POSICIÓN DEL DETALLE** (P010 75→84, leader 237→186, sin adopción). El defecto de
  P010 tiene causa atribuida y mecanismo validado; su solución de producción espera al SheetPlan.
- **C2 (`pro-proximidad-anotaciones`)**: DESPRIORIZADA con medida (separación real 40-45 mm vs
  norma 7 — §2-ter) y hoy además CONGELADA (17ª: no más reglas antes de la autoridad).
- **C3 (recuento de interferencias)**: 🟡 PARCIAL — `cruces_extension_contorno` (99ª,
  observacional, techo crudo 36/29/14) cubre extensión→contorno; el recuento leader→texto sigue
  sin hacer y sigue siendo prerrequisito de cualquier regla (R6/R7 de PENDIENTES §2).
- **C4 (coste por vecindad)**: ⛔ CONGELADO — moratoria del optimizador + la medida dice que no
  hay problema de proximidad. C6 (PRO-al-coste) ⛔ cerrado por el corpus (§2-sexies) · C7
  (posición del detalle) ✅ absorbido y VALIDADO por P1/P1.b (PLAN_DETALLE_DELINEANTE).
- El relevo de este plan lo llevan: PLAN_DETALLE_DELINEANTE (detalle) · PLAN_SEPARACION /
  PLAN_GOBIERNO_AUTORIDAD (composición) · la matriz de cobertura de información (17ª, futura).

## §4 — EL PLAN

### C1 ⭐⭐⭐ — Cablear `Shape` desde la capa Inventor al optimizador *(el cable que falta)*

**Qué**: que `DrawingLayoutHelpers` construya cada `Dimension` **con su forma** (línea de cota,
auxiliares, leader, arco) igual que ya hace `QualityProfessionalRules`, en vez de solo con la caja de
texto. El Core no necesita cambios: el parámetro existe, documentado y usado por el QA.

**Por qué primero**: es la causa localizada, es un cable y no un motor, y **sin él cualquier ajuste de
separación es a ciegas** — se estaría afinando un gap sobre objetos que no representan lo que se ve.

**Riesgo declarado**: cambia el layout de TODOS los planos ⇒ A/B completa. Y ojo al **coste COM**: la
forma se lee por cota; la lección de PERF-3 (leer COM una vez) aplica.

**Criterio de aceptación**: banco **verde** · `solapes_texto` y `cruces_leader_aprox` **bajan** ·
`separacion_min_mm` se acerca a la del delineante · **gate R1 en verde** (Document y Layout sin
regresar). Si el score baja pero el Layout del Behaviour sube, **gana el Behaviour**: es el caso que
R1 existe para arbitrar.

### C2 ⭐⭐ — Regla QA `pro-proximidad-anotaciones` *(= PASO 2.1 del plan 94; cierra F-05)*

**Qué**: avisar cuando dos cotas quedan por debajo de un umbral **sin llegar a solaparse** — hoy no
existe esa regla. Y dar consumidor a **`MinDimensionSpacingMm = 7,0`** (ISO 129-1), que está
**declarada en `DraftingStandards.cs` y no la usa nadie** (verificado: 2 referencias, su declaración
y un test).

**Categoría `pro-*` a propósito**: informa y **no toca el score ni el gating del banco** ⇒ entra sin
arriesgar. Es la forma de la casa para reglas nuevas de oficio.

**Criterio**: el aviso aparece en los planos que un delineante llamaría «apretados». Si no aparece
donde debe, el umbral está mal — no la regla.

### C3 ⭐ — Recuento previo de interferencias de leader *(barato, y va ANTES de C4)*

Contar en 2-3 planos densos cuántos leaders/líneas auxiliares cruzan textos o líneas de otras cotas.
⛔ **No se añade ninguna regla de leader-como-obstáculo sin este recuento**: si el número es bajo, el
frente se cierra con su cifra y no se toca el optimizador.

### C4 — Coste por VECINDAD *(= PASO 2.2 del plan 94)*

Knob **`layout.neighbor_proximity_cost`** (**verificado: no existe todavía**), **default 0 =
comportamiento previo EXACTO**, función **convexa** (suave al acercarse, severa al pegarse) y
ponderada por importancia. ⚠️ Declarar su frontera con **`LocalPressureCost = 60`**, que penaliza por
**ZONA**: sin esa frontera, los dos se compensarán y ninguno será interpretable.

**Cómo se elige el número, sin inventarlo**: `--auto-calibrar <.iam> --por-familia --evaluaciones 12`,
que minimiza la distancia de estilo contra la biblioteca del delineante.

**Gated a C1**: sin la forma cableada, un coste por vecindad mide vecindad de cajas de texto — que es
justo lo que no representa el problema.

---

## §5 — ORDEN Y PROTOCOLO

> 🧊 **CONDICIÓN DEL USUARIO (31-07): EL COMPARADOR QUEDA CONGELADO durante toda la calibración de
> C1.** La 96ª acaba de darle una base de medición fiable (emparejamiento 4/11 → 11/11, y acotado
> contra acotado); tocarlo a mitad de calibración destruiría la causalidad
> `comparador corregido → baseline fiable → cambio de layout → medición → evidencia`.
> Cualquier cambio al comparador **espera a que C1 tenga veredicto**.
>
> ⛔ **Y no se toca la lógica de DECISIÓN de cotas**: primero se mide y se corrige **solo el layout
> físico**. Si las cotas son correctas y están en la vista correcta, esa parte no es el problema.

**ORDEN DE EJECUCIÓN DEFINITIVO** (alineado con la secuencia que fijó el usuario el 31-07; la
numeración `C1..C4` de §4 se escribió por *importancia*, ésta es por *orden de ejecución*):

| Orden | Paso | Riesgo | Estado |
|---|---|---|---|
| **1º** | **MEDIR la legibilidad actual** | ninguno | ✅ **HECHO** (§2-ter): 28·42·7 cruces · 40-45 mm de separación · leaders hasta 737 mm |
| ~~2º~~ | ~~Cablear `Shape`~~ | — | ⛔ **NO EXISTE**: ya estaba cableado (§2 retractado) |
| **2º** | **Atribuir el defecto en P010 y la Virola** | ninguno | ⏳ **SIGUIENTE** — ver abajo |
| **3º** | Lo que la atribución diga (calibración, composición o coste) | según | pendiente de 2º |
| **4º** | Regla QA `pro-proximidad-anotaciones` | ninguno (`pro-*`) | baja prioridad: la medida dice que **no hay problema de proximidad** (40-45 mm vs 7 de norma) |
| **5º** | Knob `layout.neighbor_proximity_cost` | medio | idem: sin evidencia que lo pida |

### ⏳ PASO 2º — ATRIBUIR antes de tocar nada (el que toca ahora)

Con el mecanismo descartado como causa, hay **tres hipótesis vivas** y hay que separarlas **con medida**,
no con opinión:

| # | Hipótesis | Cómo se distingue |
|---|---|---|
| H1 | **Calibración permisiva**: los costes existen pero no bastan | Subir `EnableComfortDepth`/`LineCrossingCost` en una A/B y ver si las auxiliares bajan de 29 cm |
| H2 | **La geometría no deja sitio**: el óptimo alcanzable es ése | Si con costes agresivos NO mejora, el problema es de **composición** (vistas/escala/hoja), no de layout |
| H3 | ~~La fila Chapa de `calibracion-perfiles.csv`~~ | ⛔ **DESCARTADA — ver abajo** |

### ⛔ H3 DESCARTADA (31-07), sin gastar una corrida

**Las corridas de hoy YA van SIN calibración.** `output\20260730_144641\corrida.log` no contiene **ni
una** línea `[Calibración]`, y P010 puntúa **94** — exactamente la cifra «sin calibración» que la 87ª
atribuyó. ⇒ **La fila Chapa no es la causa del plano ilegible**: el defecto está ahí *sin* ella.

⭐ **Y de paso, la decisión B4 queda casi vacía de contenido**: comparada knob a knob, la fila Chapa y
los valores vigentes **han CONVERGIDO** —los defaults se movieron hacia los calibrados desde la 79ª—.
De sus 15 parámetros, **solo uno difiere**:

| Knob | Fila Chapa | Vigente | |
|---|---|---|---|
| `layout.pro_leader_high_cost` | **800** | **700** | única diferencia real |
| los otros 14 (`comfort_depth`, `local_pressure_cost=60`, `dimension_budget_limit=120`, `pro_order_inversion_cost=1500`…) | — | — | **idénticos** |

Curiosamente, el único knob que difiere es **precisamente el que penaliza los leaders largos**, que es
el defecto medido (hasta **737 mm**). Aplicar la fila Chapa hoy significaría subir esa penalización de
700 a 800 — un empujón pequeño **en la dirección correcta**, no la causa del problema.
⇒ **B4 deja de ser «retirar la fila Chapa» y pasa a ser «¿subimos `pro_leader_high_cost`?»**, que es
una pregunta de calibración normal y barata.

### ✅ Hallazgo colateral CERRADO (97ª): `MaxScaleReductionRungs` y la 3ª pasada del detector

El código lleva `MaxScaleReductionRungs = 1` (en todo el histórico de git, y en los cinco perfiles de
`calibracion-perfiles.csv`); CONTEXTO (×2), PENDIENTES y la auditoría afirmaban `= 0`. **Corregidas
las cuatro** en la 97ª — y la guardia «que no existe» según CONTEXTO
(`DimensionLayoutOptimizer.AcceptScaleReduction`) **sí existe** y revierte el peldaño si empeora.

El hueco del detector quedó cerrado el mismo día: **3ª pasada de `Flags-Obsoletos.ps1`** sobre los
knobs `static int/double` (17 vigilados; forma explícita `Knob = N`, números a la española, el relato
se aparta y se enseña con `-Detalle`). Probada por su lado malo, y su estreno cazó además
`DefaultMaxCost` (440 real vs 320 escrito, ×2 documentos).

### ⭐⭐⭐ H1 CONFIRMADA (31-07) — los costes existen y están NEUTRALIZADOS por aritmética

No es que falte el mecanismo (§2) ni que la calibración estorbe (H3). Es que **la fuerza que atrae la
cota hacia su pieza y la que se resiste a moverla están calibradas AL MISMO PRECIO**:

| Coste | Valor | Qué hace |
|---|---|---|
| `ComfortDepthCostPerCm` | **12** /cm más allá de 3,0 cm | tira de la cota HACIA su elemento |
| `DisplacementCostPerCm` | **12** /cm | se resiste a moverla de donde está |
| `LineCrossingCost` | **800** | por cada cruce de geometrías |
| `DimensionOverlapCost` | **2000** | por pareja de cotas solapadas |
| `ViewOverlapCost` | **4000** | por vista cuya geometría se pisa |

**La cuenta, y sale peor de lo que parece.** Mover una cota desde una distancia `d` hasta los 3 cm que
el confort da gratis:
- **ahorra** `(d − 3) × ComfortDepthCostPerCm` = `(d − 3) × 12`
- **paga** `(d − 3) × DisplacementCostPerCm` = `(d − 3) × 12`
- **Neto: EXACTAMENTE CERO**, sea `d` = 10 cm o `d` = 50 cm.

Y si intentara acercarse **más** de esos 3 cm, el neto se vuelve **negativo** (`−3 × 12 = −36`): entrar
en la zona de confort cuesta y no ahorra nada.

⚠️ *(Corrección de mi primera versión de esta cuenta, que decía «beneficio neto ≤ 36». No es un techo
pequeño: es un **empate exacto**. El error era mío y la conclusión sale reforzada, no debilitada.)*

⇒ **El gradiente es PLANO.** El optimizador no distingue entre dejar la cota a 29 cm o traerla a 4: le
cuesta lo mismo. Y en cuanto mover implique el más mínimo riesgo —un cruce vale **800**, invadir una
vista **4000**— quedarse quieto es estrictamente mejor. *No está fallando: está resolviendo
correctamente un problema mal planteado.*

**El comentario del código lo dice sin darse cuenta**: *«ComfortDepthCostPerCm = 12; **mismo orden que
DisplacementCostPerCm**»*. Ese «mismo orden» es exactamente el empate que anula el gradiente.

### Qué se hace con esto

**Subir `ComfortDepthCostPerCm` por encima de `DisplacementCostPerCm`** para que exista un gradiente
real hacia la pieza. Con 30-40/cm, la ganancia neta de acercar pasa de 36 a ~90-120 puntos: sigue sin
comprar una invasión de vista (4000, y así debe ser) pero ya compite con un cruce.

✅ **R9 HECHO (96ª)**: `ComfortDepthCostPerCm` pasa de `private const` a `internal static` y se registra
como knob **`layout.comfort_depth_cost_per_cm`**, rango **[12, 120]**, default **12 = comportamiento
previo EXACTO**. Ya lo alcanzan `CalibrationParameterBinder` y `--auto-calibrar --por-familia`.

### ⚠️ PREDICCIÓN REGISTRADA ANTES DE MEDIR (para no racionalizar después)

El comentario de `EnableComfortDepth` guarda una medida de la 66ª: *«la bisección midió que el confort
causaba la regresión de P010 (**82** con confort → **94** al apagarlo)»*.

⇒ **Se espera que subir el confort BAJE el score y SUBA la legibilidad.** Y ese es exactamente el
arbitraje para el que existe R1:
- Si **el eje Layout del Behaviour sube** y **el banco no regresa** ⇒ se adopta, aunque el score baje.
- Si **el banco regresa** ⇒ no se adopta, por mucho que mejoren las auxiliares.
- Si **nada se mueve** ⇒ queda descartada H1 y confirmada **H2** (alcance/composición): con
  `StepCm 0,8 × 12 pasos ≈ 9,6 cm`, una cota a 29 cm no puede llegar aunque el precio sea correcto.

**Los tres desenlaces están declarados de antemano**, que es la única forma de que una A/B signifique
algo.

### 📊 A/B EJECUTADA — 1ª ronda (Soportación): el mecanismo ACTÚA, pero la prueba estaba mal elegida

| Config | Score | Mín | `[cruce-linea]` | Auxiliares largas | Leader máx |
|---|---|---|---|---|---|
| **A** `C=12` `20260731_103613` | 96,05 | 88 | 7 | **14** | 71 mm |
| **B** `C=36` `20260731_104404` | **96,15** | 88 | 8 | **12** | 84 mm |

**Control previo, y vale la pena subrayarlo**: A con el binario de hoy reproduce **exactamente** la
referencia histórica `20260730_102224` (96,05 / 88 / 7 / 14) ⇒ **todo lo hecho en la 94ª y la 96ª es
inerte en la generación**, probado por corrida y no por construcción.

⚠️ **Mi predicción registrada FALLÓ**: dije que el score bajaría (por la bisección de la 66ª) y **subió
+0,10**. La dejo escrita porque una predicción que solo se cita cuando acierta no vale nada.

**Lectura**: el knob **no es inerte** —las auxiliares largas bajan de 14 a 12— pero triplicar el precio
movió solo **2 de 14**. Respuesta débil.

### ⛔ A/B CERRADA — 2ª ronda (CANARIO): **H1 REFUTADA · H2 CONFIRMADA · REVERT a 12**

| | Score | Mín | `[cruce-linea]` | Aux. largas | Leader máx |
|---|---|---|---|---|---|
| **A** `C=12` `20260730_144641` | 96,92 | 88 | 28 | 18 | **237 mm** |
| **B** `C=36` `20260731_105153` | **96,52** | **86** | **31** | 19 | **237 mm** |

**P010, el plano de la imagen**: score **94 → 88** (−6) · leader máx **237,2 → 237,2 mm**, *idéntico
hasta el decimal* · auxiliares largas 3 → 3.

⭐ **Triplicar el precio no movió el defecto ni un milímetro** y degradó todo lo demás. Y la aritmética
lo explica: con `C=36` el incentivo para una cota a 29,4 cm ya era **634 puntos**, comparable a los 800
de un cruce. Si con eso no se movió, **el precio no era la restricción activa**.

⇒ **La restricción es el ALCANCE**: `StepCm 0,8 × 12 pasos ≈ 9,6 cm`, y el defecto está a **23,7 cm**.
La cota **no puede llegar**. Subir el coste solo hace que se muevan mal las que sí alcanzan (+3 cruces).
**El frente se traslada a COMPOSICIÓN** (vistas / escala / hoja).

*(Aquí mi predicción registrada SÍ acertó —el score baja, como decía la bisección de la 66ª—; en
Soportación había fallado. Las dos quedan escritas.)*

**El knob se CONSERVA expuesto** (R9): sigue siendo calibrable por `--auto-calibrar --por-familia`, y
ahora con su medida en contra documentada.

⛔ **Y hay un error de método MÍO que condiciona el resultado de la 1ª ronda: elegí el banco de pruebas equivocado.**
Soportación es el proyecto donde el defecto es **más leve** de los tres medidos (7 cruces y leader máx
**71 mm**, frente a 28/42 cruces y **237/737 mm** del canario y el Depósito). Medí el arreglo justo
donde casi no había nada que arreglar. ⇒ **2ª ronda sobre el CANARIO**, que es donde vive **P010**, el
plano de la imagen del usuario. Sin eso, ni adoptar ni descartar sería honesto.

**Criterio de aceptación**: auxiliares largas (PRO-05) **bajan** de 18·18·14 · `leader_longitud_max_mm`
baja de 237 (P010) y 737 (Virola) · **banco verde** · **gate R1 verde**. Si el score baja pero el eje
Layout del Behaviour sube, **manda el Behaviour**: es el arbitraje para el que R1 existe.

⚠️ **Y la duda honesta que queda**: con **`StepCm 0,8 × 12 pasos ≈ 9,6 cm`** de alcance por eje (en
hojas grandes escala con la altura del texto), puede que una cota a 29 cm **no pueda llegar** a su sitio
aunque el precio sea el correcto. Eso sería **H2**, y se distingue solo: si al subir el coste las
auxiliares **no** bajan, el problema es de **alcance/composición**, no de precio.

**H2 (la geometría no deja sitio) sigue viva** y se resuelve con el mismo experimento.

**La causalidad que este orden preserva**, y que es su único motivo:
`comparador corregido → baseline fiable → cambio de layout → medición → evidencia`.

```
A = referencia vigente   ·   B = misma entrada + el cambio
Jueces: --banco · --validacion · Behaviour · --similitud · tiempos
        + GATE R1 (Behaviour.Document y .Layout como NO-REGRESIÓN, exit 3)
Adoptar solo si: el banco no regresa Y el eje objetivo mejora Y R1 pasa
```

⚠️ **Precondición de medida**: `--decisiones <carpeta>` **antes** de `--comparar-decisiones`, o el
comparador dice «0 generado(s)» y sale exit 2 (parece avería y es un paso que falta).

## §6 — LO QUE ESTE PLAN NO PUEDE AFIRMAR

- **No he visto el plano**: no está verificado que el caso concreto sea C1 y no densidad pura. Antes de
  C1 conviene medir en ese plano `separacion_min_mm`, `solapes_texto`, `cruces_leader_aprox` y su eje
  **Layout** del Behaviour.
- **No está medido el coste COM de leer la forma por cota.** Si resultara caro, C1 necesita la misma
  caché que PERF-3 (~114 ms por cota en llamadas cross-process: no es despreciable).
