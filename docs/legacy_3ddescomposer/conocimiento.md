# conocimiento.md — Exportación del conocimiento PKE para análisis externo (ChatGPT)

> **Qué es esto**: la exportación LEGIBLE de todo el conocimiento extraído por el
> ProfessionalKnowledgeExtractor (PKE) de los 227 planos reales de Camarasa, más los cambios
> realizados en el sistema. **El conocimiento del sistema NO vive aquí** — vive en
> `227_idw\pke\` (`hechos-llm.json` 541 hechos, `candidatos-pke.json`, `patrones-pke.json`,
> `hechos-compact-1..5.txt`) y este documento es una COPIA de trabajo: el usuario se lo pasa a
> ChatGPT por separado para tener una segunda opinión de modelo, sin API. Actualizado: 2026-07-29 (92ª).

## 1. Cómo usar este documento con ChatGPT (protocolo de segundo analista)

El sistema practica la doctrina **hechos, no reglas**: un LLM jamás es fuente de verdad; solo
la repetición consistente (soporte ≥20 casos, consistencia ≥75%) promueve un patrón, y solo la
medida (protocolo F15) lo convierte en política del motor. De momento el analista es **solo
Claude**; ChatGPT entra como segundo analista MANUAL con este protocolo:

1. Pega a ChatGPT las secciones 2-5 (contexto + vocabulario + preguntas) y la sección que
   quieras contrastar (hallazgos, candidatos…).
2. Pídele que responda como analista: por cada afirmación, **respuesta del vocabulario
   canónico + confianza [0-1] + evidencia citada + porqué** (nada de reglas nuevas).
3. Trae sus respuestas de vuelta a Claude. El sistema tiene implementado el consenso
   (`Consensus`, Core/Pke v2): solo lo que AMBOS modelos responden igual entra al almacén como
   `consenso:claude+gpt`, con la confianza MÍNIMA de los dos. Las discrepancias se auditan
   (también son señal: pregunta ambigua o mal formulada).

## 2. Contexto del sistema (lo mínimo que ChatGPT necesita saber)

- El proyecto es un **motor determinista** que genera planos de Inventor (vistas, cotas,
  detalles, secciones) a partir de modelos 3D, calibrado por familia con **knobs**
  (`layout.*`/`pipeline.*` en `calibracion-perfiles.csv`) y medido con métricas
  (Behaviour/Document/Drafting/Layout, banco de regresión, jueces).
- Los **227 planos** son dibujos REALES de delineantes humanos (proyectos de estructuras,
  tolvas, depósitos…). El PKE los analiza para capturar el conocimiento tácito del delineante.
- Cada plano se condensó en un **digest** de una línea (vistas, escala, % área de la vista
  principal, nº cotas, % encadenadas/repetidas, cotas con valor y grupo, datums). El analista
  responde preguntas concretas sobre el digest y emite **hechos** con confianza y evidencia.
- Partición **F25**: los planos se separan por tipo — `fabricacion` (pieza) vs
  `conjunto-montaje` (ensamblaje) vs `sin-modelo` — porque el criterio de acotación de
  fabricación no debe diluirse con el de montaje.

## 3. Las preguntas (catálogo)

**v1 (las 6 originales, con las que se analizaron los 227):** estrategia-acotacion ·
referencias-principales (datums) · cotas-funcionales · cotas-eliminables · patron-normativo ·
secuencia-delineante.

**v2+v3 (65 preguntas en 13 grupos — implementadas, pendientes de ejecutar):**
A Referencias · B Orden/secuencia · C Función · D Fabricación · E Inspección · F Layout ·
G Normativa (ISO 129) · H Detalles/secciones · I Vistas · J Errores/omisiones ·
K Delta sistema-vs-humano (¿en qué difiere el motor del humano y qué knob lo acercaría?) ·
**L Objetivo e intención** (¿qué intenta CONSEGUIR con la referencia/vista/detalle/estrategia?)
· **M Oficio** (¿por qué esta complejidad de vistas? ¿densidad adecuada? ¿cuándo rompe la
simetría? ¿flujo de lectura?).
Además, 6 pasadas por plano: describe → explica → critica → alternativas → ISO → experto.
**Niveles de conocimiento — TRES** (simplificados en la revisión v4; antes eran cuatro y se
mezclaban con estados de otros subsistemas): **Observation** (objetivo, verificable contra el
digest) → **Inference** (interpretación con confianza; si es especulativa se marca
`speculative` y no alimenta la minería) → **Validated Knowledge** (solo nace del validador +
la minería, jamás de una respuesta del modelo). «Consenso» es procedencia, «candidato» es
estado de la minería y «política» es estado del canon: no son niveles.

⚠️ **Lo más importante que falta hoy**: de los 541 hechos, **0 llevan cadena causal**. Se ha
clasificado mucho y explicado poco — la respuesta canónica es solo el índice; **el porqué es el
contenido**. El próximo análisis tiene como criterio ≥60% de hechos con `why` y `obj`.
**Vocabulario de OBJETIVOS** (el «para qué», más reutilizable que la acción):
`minimizar-tolerancias` · `mostrar-operaciones` · `legibilidad` · `identificacion` ·
`reutilizacion-plantilla` · `facilitar-montaje` · `facilitar-inspeccion` · `economia-de-cotas`.

## 4. Vocabulario canónico de respuestas (NO inventar claves nuevas)

- **estrategia-acotacion (e)**: `directa-minima` (≤7 cotas sueltas) · `directa` (sin cadenas) ·
  `chain-parcial` (~15-30% encadenadas) · `chain` (≥35%) · `mixta` (baseline + cadenas) ·
  `baseline` · `sin-cotas`.
- **referencias (r)**: `cara-izquierda` · `cara-derecha` · `cara-superior` · `cara-inferior` ·
  `eje-central` · `sin-señal`.
- **cotas-funcionales (f)**: `envolvente-critica` · `envolvente-y-espesor` ·
  `envolvente-y-patron` · `envolvente-y-diametros` · `patron-taladros[-r]` · `patron-peldanos` ·
  `patron-montantes` · `posiciones-montaje` · `posiciones-bocas` · `criticas-dobles` ·
  `criticas-multiples` · `diametros-virola` · `espesor-y-radio` · `angulos-de-corte`.
- **cotas-eliminables (x)**: `repetidas-espejo` · `repetidas-parciales`.
- **secuencia-delineante (s)**: `principal-envolvente-posiciones` · `principal-envolvente-patron` ·
  `principal-seccion-cotas` · `principal-secciones-cotas` · `principal-secciones-detalles` ·
  `principal-patron-detalle` · `principal-detalles-multiples` · `principal-diametros-angulos` ·
  `multivista-por-caras` · `vista-principal-dominante` · `vista-unica-directa`.

## 5. El corpus: qué se analizó

227 planos → ~150 únicos tras excluir duplicados de subcarpetas y OldVersions → **541 hechos
válidos, 0 rechazados** (cada hecho: pregunta + respuesta canónica + confianza + rationale ≤12
palabras + evidencia citada del digest). Familias: Estructuras (~100), Tolvas (~50),
Depósitos (8), 14142-9077-301 (11), 04 Diseño mecánico (13).

## 6. CONOCIMIENTO EXTRAÍDO

### 6.1 Resultado de la minería (umbral duro: soporte ≥20 Y consistencia ≥75%)

**0 patrones promovibles** — resultado honesto: dentro de cada familia las respuestas se
reparten LEGÍTIMAMENTE según el tamaño/subtipo de pieza. La partición que generalizará es más
fina que familia×tipo (p.ej. familia×tipo×tamaño o subfamilia).

### 6.2 Los 8 candidatos CERCA del umbral (lo más valioso — para contrastar con ChatGPT)

| # | Ámbito | Pregunta | Mayoría | Voto | ¿Qué le falta? |
|---|--------|----------|---------|------|----------------|
| 1 | Estructuras | cotas-eliminables | **repetidas-espejo** | **18/18 (100%)** | 2 casos de soporte (18<20) |
| 2 | Estructuras×conjunto | cotas-eliminables | repetidas-espejo | 13/13 (100%) | 7 de soporte |
| 3 | 04DM×fabricacion | secuencia | principal-envolvente-posiciones | 8/10 (80%) | 10 de soporte |
| 4 | 14142 | estrategia | directa | 8/11 (73%) | soporte y 2% |
| 5 | 04DM×fabricacion | estrategia | directa-minima | 7/10 (70%) | soporte y 5% |
| 6 | Estructuras | referencias | cara-izquierda | 14/21 (67%) | 8% de consistencia |
| 7 | Tolvas×fabricacion | estrategia | directa-minima | 26/41 (63%) | 12% de consistencia |
| 8 | 04DM | secuencia | principal-envolvente-posiciones | 8/13 (62%) | soporte y 13% |

### 6.3 Distribuciones completas (grupos con soporte ≥15)

- [Estructuras] estrategia: directa 29/75 · chain-parcial 14/75 · directa-minima 13/75 (39%)
- [Estructuras] cotas-funcionales: envolvente-y-patron 17/69 · envolvente-critica 13/69 ·
  posiciones-montaje 13/69 (25%)
- [Estructuras] secuencia: principal-envolvente-posiciones 22/75 · multivista-por-caras 18/75 ·
  vista-unica-directa 14/75 (29%)
- [Estructuras×conjunto] estrategia: chain-parcial 9/28 · directa 8/28 · chain 5/28 (32%)
- [Estructuras×conjunto] cotas-funcionales: posiciones-montaje 12/28 (43%)
- [Estructuras×fabricacion] estrategia: directa 18/39 · directa-minima 10/39 · sin-cotas 6/39 (46%)
- [Estructuras×fabricacion] cotas-funcionales: envolvente-y-patron 13/33 · envolvente-critica 11/33 (39%)
- [Estructuras×fabricacion] secuencia: vista-unica-directa 13/39 · multivista-por-caras 12/39 (33%)
- [Tolvas] estrategia: directa-minima 27/51 · directa 16/51 (53%)
- [Tolvas] cotas-funcionales: envolvente-y-diametros 11/50 · envolvente-critica 10/50 ·
  envolvente-y-patron 10/50 (22%)
- [Tolvas] secuencia: principal-envolvente-posiciones 20/51 · principal-seccion-cotas 9/51 (39%)
- [Tolvas×fabricacion] secuencia: principal-envolvente-posiciones 20/41 (49%)

### 6.4 Hallazgos tácitos por familia (con evidencia — el «oficio» capturado)

**Estructuras:**
- **Suelos = plantilla externa**: 7 planos de suelo con UNA vista y CERO cotas (o solo 2:
  envolvente+ancho) — el corte va por plantilla, el plano solo identifica (`n0; v[1,1,0,0,0]`).
- **Plantillas repetidas de barandilla**: montantes en g0 (100-116) + espesores 0,8 —
  misma estructura de cotas en Barandilla 01/02/03 (`patron-montantes`).
- **Escaleras = patrón de peldaños + espejo**: grupo g0 alternando (45/92/5) repetido 7-16
  veces, 50-77% de cotas repetidas (`patron-peldanos` + `repetidas-espejo`), 8-13 ortogonales.
- **Perfiles DIN**: o 80% encadenado (corte de perfil normalizado) o 2-3 cotas
  (largo + ángulos de corte, `angulos-de-corte`), siempre `vista-unica-directa`.
- **Chapas soporte (12224)**: plantilla clara — 7 vistas TODAS ortogonales, envolvente crítica
  + 2 grupos de posición ×3-4 (`envolvente-y-patron` + `multivista-por-caras`), 8 planos casi
  idénticos.
- **Soportes netzsch (conjuntos 12224)**: plantilla de documento — 3 secciones + 2 isos
  (`v[7,2,0,2,3]`), críticas de posición entre componentes (`posiciones-montaje`), ~55%
  repetidas (espejo).
- **Plataformas grandes (12659)**: las únicas con encadenado fuerte (36-46% en 28-125 cotas,
  `chain`) y datums abundantes; 6 detalles o 3 secciones descargan el conjunto.
- **Pilares/pórticos gemelos**: misma plantilla de taladros D1,8 ×3 + posiciones 4 ×4-5 con
  envolvente 471 crítica (Pilar trasero = Pilar frontal), `mixta` (1 baseline + cadenas).

**Tolvas:**
- **Piezas parcas**: bocas/virolas/cierres con 2-5 cotas (`directa-minima` 26/41) — virola =
  D180 + largo + espesor (`diametros-virola`); boca = envolvente crítica + espesor.
- **Fondo Campsa**: `espesor-y-radio` (R300/R5,4 + espesor 0,5) en UNA vista.
- **Torneados comerciales** (CASQUILLO/CUERPO ROSCADO/ESTRELLA/VALVULA): sección + iso a
  escala 1:1-4:1, `principal-seccion-cotas`; AIRPUSH comercial va SIN cotas (solo referencia).
- **Tolvas gemelas**: Tolva 01/02/03/407 comparten plantilla exacta (161 crítica + par 68 en
  grupo) — el delineante reutiliza el plano cambiando la variante.
- **Pulmones grandes (12224-20)**: `posiciones-bocas` (D135/D123/D80) + 4 secciones + hasta 3
  detalles con 16% de cotas descargadas; datums por las 4 caras; 1 baseline puntual.

**Depósitos** (lotes 1-2): `posiciones-bocas` sistemático (críticas de boca + ángulos en
grupos), secciones SIEMPRE (política sección=sí 100% — la que discrepa del perfil del motor),
variante `_soldadura` con solo 2 cotas de cordón, variante `_dimensional` duplicando criterio.

**14142-9077-301**: virolas por diámetros (D104/D100, `diametros-virola` /
`principal-diametros-angulos`), conjunto con 5 detalles (`principal-detalles-multiples`),
`directa` 8/11 — proyecto de calderería fina con poca cadena.

**04 Diseño mecánico**: chapas de pesaje/polipasto — `directa`/`directa-minima` con críticas
dobles (12+133), patrones de radios R2,5, `principal-envolvente-posiciones` 8/10; escalera de
plataforma con `mixta` (3 baseline + 26% cadenas) y patrón g11 ×8.

### 6.4-bis Delta humano↔motor MEDIDO (fase 5 completa — 2026-07-29)

Los **tres** proyectos discrepantes medidos con y sin consumo de conocimiento
(Behaviour · Document · Drafting · Layout):

| Proyecto | CON consumo | SIN consumo | Delta |
|---|---|---|---|
| Depósito 12659-20-300 | 75 · 61 · 71 · 94 | 75 · 61 · 71 · 94 | **0** |
| Tolva 12224-20-200 | 71 · 71 · 73 · 69 | 71 · 71 · 73 · 69 | **0** |
| Soportación 11543-10-400 | 79 · 73 · 87 · 76 | 79 · 73 · 87 · 76 | **0** |

Se eligieron precisamente los proyectos donde las políticas aprendidas CHOCAN con el perfil del
motor (Depósitos: sección=sí en el 100%; Tolvas: iso=sí en el 89%) y aun así el consumo no mueve
nada. Conclusión honesta: **el gate no llega a la generación**, no que el conocimiento sea inerte.

Detalle del caso Depósito (conjunto) — el delta que importa es contra el HUMANO:

| Dimensión | Delineante | Motor | Lectura |
|---|---|---|---|
| Vistas | 12 (6 orto + 3 iso + 2 secciones + 1 detalle) | 4 (0 orto, 4 iso) | el motor trata el conjunto como «vista general»; el humano como plano ACOTADO |
| Cotas | 46 (74% lin, 13% diám, 7 grupos repetidos) | 0 | falta el modo «conjunto acotado» (posiciones de bocas) — ningún knob actual lo expresa |
| Secciones | 2 | 0 | la política sección=sí no dispara: el gate solo abre perfiles con oclusión; el punto de aplicación correcto es la vista general |
| Hoja | 51% a 1:20 | 25% a 1:11,5 | síntoma de lo anterior (menos vistas y sin cotas) |

Hechos registrados en `227_idw\pke\hechos-delta-k.json` (grupo K; incluye 1 Hypothesis — la de
escala — separada de las Inference, doctrina D2).

### 6.6 SELECCIÓN DE VISTAS por familia × NIVEL (medido sobre los 227 — replicable)

Los planos se clasifican ahora en **tres niveles** (no dos): **fabricación** (pieza .ipt) ·
**conjunto** (.iam acotado: posiciona con cotas) · **montaje** (.iam de despiece: identifica con
globos). Reparto sobre los 227 ficheros: 131 fabricación · 65 conjunto · 3 montaje · 28 sin-señal
(sin modelo emparejado; jamás se adivina) — **sobre los 176 planos DISTINTOS: 97 · 53 · 1 · 25**.

Recetas minadas (soporte ≥8, medida determinista — no LLM). Formato `oN+iN+sN+dN` =
ortogonales + isométricas + secciones + detalles:

> ⚠️ **CORREGIDO (92ª-nonies, D7c)**: el corpus tenía **51 copias EXACTAS** del mismo plano en
> carpetas distintas (22% de los ficheros). El corpus real son **176 planos distintos**, no 227, y
> las copias sesgaban las recetas. La tabla de abajo es la MEDIDA LIMPIA; el reparto real por nivel
> pasa a **97 fabricación · 53 conjunto · 1 montaje · 25 sin-señal**.

| Familia × nivel | Forma dominante | Receta | Escala | Vista princ. | Hoja | Cotas | Sección | Detalle | Iso |
|---|---|---|---|---|---|---|---|---|---|
| Estructuras × fabricación (39) | multivista-ortogonal 31% | **o2+i0**+s0+d0 (3 vistas) | 0,333 | 56% | 15% | 9 | 15% | 3% | **49%** |
| Tolvas × fabricación (42) | principal-mas-iso 60% | **o3+i1**+s0+d0 (4 vistas) | 0,1 | 48% | 22% | 6 | 17% | 2% | 88% |
| 04DM × fabricación (10) | multivista-ortogonal 50% | o4+i1+s0+d0 (4 vistas) | 0,1 | 47% | 16% | 7 | 0% | 0% | 60% |
| Estructuras × conjunto (33) | principal-mas-iso 48% | **o2+i1**+s0+d0 (4 vistas) | 0,2 | 40% | 21% | **17** | 27% | 9% | 82% |
| **Tolvas × conjunto (8)** | **principal-mas-seccion 63%** | **o2+i2+s1+d0 (6 vistas)** | 0,1 | 26% | **43%** | 26 | **88%** | **50%** | 88% |

*(En negrita lo que CAMBIÓ al quitar las copias. El caso más llamativo: la receta de
Estructuras×fabricación pierde la isométrica —de `o2+i1` a `o2+i0`, iso del 56% al 49%— porque los
duplicados eran mayoritariamente planos con iso. Un 22% de ruido movía la prescripción.)*

Lecturas del oficio que salen de aquí:
1. **El nivel manda sobre la familia**: la misma familia cambia de receta al pasar de pieza a
   conjunto (Estructuras: 9 cotas y 3 vistas → 28 cotas y 4 vistas; más detalles y secciones).
2. **El conjunto de Tolvas es otro animal**: secciona el 88% de las veces, mete detalle en la
   mitad, llena el 43% de la hoja y baja la vista principal al 26% — el plano de conjunto de un
   recipiente se lee por dentro, no por fuera.
3. **La isométrica es norma, no adorno**: 56-89% de los planos la llevan en todos los niveles.
4. **La sección NO es de fabricación**: ~21-24% en piezas frente al 88% en conjuntos de tolvas.
5. Grupos por debajo del soporte (no generalizan aún, pero se ven): Depósitos×conjunto (5),
   14142×fabricación (6), 14142×conjunto (4), Tolvas×montaje (3), 04DM×conjunto (3).

**Contraste con el motor** (caso Depósito 12659, §6.4-bis): el motor produce `o0+i4+s0+d0` con
0 cotas para un plano de **conjunto**; ninguna receta humana de conjunto tiene esa forma
(`solo-isometricas` no aparece en la tabla). El delta es de FORMA, no de ajuste fino.

### 6.6-bis ¿La partición en tres niveles desbloquea patrones? Todavía no — y se sabe por qué

Prueba hecha (`tools/pke_nivel.py`): se reproyectaron los 541 hechos cambiando la partición F25
v1 (`fabricacion` / `conjunto-montaje`) por el **nivel fino** y se volvió a minar. Reparto de los
hechos: **296 fabricación · 185 conjunto · 2 montaje · 58 sin-señal**. Resultado: **los mismos 8
candidatos, sin ninguno nuevo cruzando el umbral** (el único cambio real es
`Estructuras×conjunto cotas-eliminables` 13/13 → 12/12, por el plano que cambia de saco).

La conclusión NO es que la partición sobre: es que **el nivel «montaje» está prácticamente
vacío** (2 hechos) porque su señal fuerte —globos y tabla de piezas— todavía no se lee. Separar
conjunto de montaje solo puede aportar cuando haya planos de montaje que separar. Es la
justificación más concreta de por qué la re-extracción D7 es el siguiente paso y no un adorno.

### 6.7 TABLAS de información — MEDIDO sobre los 227 (re-extracción D7, 29-07 10:58)

Tras re-extraer los 227 con el lector ampliado (antes solo veía las tablas «custom» y solo su
rectángulo: **las listas de piezas eran invisibles**), esto es lo que hace la casa:

| Familia × nivel | Tabla dominante | Cobertura | ¿Pisa las figuras? | Otras tablas |
|---|---|---|---|---|
| 04DM × fabricación (10) | `partslist@inf-centro` 100% | 100% con tabla | 0% | — |
| Estructuras × fabricación (54) | `partslist@inf-centro` 56% | 100% | 7% | 30 centro / 24 derecha · 1 revisión |
| Estructuras × conjunto (45) | `partslist@inf-der` 78% | 93% | 5% | 4 `revision@sup-der` |
| Tolvas × fabricación (61) | `partslist@inf-centro` 80% | 100% | 3% | 49 centro / 12 derecha |
| Tolvas × conjunto (8) | `partslist@inf-der` 75% | 100% | 25% | 5 `custom@inf-der` · 1 revisión |

**Las columnas son una plantilla fija de la casa**, idéntica en todas las familias y niveles:
`POS. · CTD. · DENOMINACIÓN · MATERIAL · ALTO · ANCHO · Ø · e`
(en los conjuntos de Tolvas aparece además **PESO**). Ese es el «con qué información está
detallada»: el delineante siempre da posición, cantidad, denominación, material y las tres
medidas de despiece (alto, ancho, diámetro) más el espesor.

**Lo que se aprende del oficio:**
1. **Todos los planos llevan lista de piezas**, incluidos los de FABRICACIÓN de una sola pieza
   (100% en Tolvas y 04DM, 93% en conjuntos de Estructuras). No es una tabla de montaje: es la
   ficha de material del plano.
2. **La colocación depende del NIVEL, no de la familia**: en fabricación va abajo al **centro**
   (56-100%), en conjunto se desplaza abajo a la **derecha** (75-78%). Mismo dibujante, criterio
   distinto según qué documenta.
3. **La tabla respeta las figuras**: solo pisa vistas en el 0-7% de los planos… salvo en los
   conjuntos de Tolvas (25%), que son los más saturados (43% de ocupación de hoja, §6.6).
4. Las **tablas de revisión** son excepcionales (`revision@sup-der`, 6 planos de 227) y siempre
   arriba a la derecha.

⚠️ **Lo que la re-extracción NO resolvió**: el nivel «montaje» sigue con 3 planos. La razón, ahora
demostrada con datos: **la lista de piezas no discrimina** (está en el 93-100% de TODO, también
en fabricación). La señal que separa un despiece de un conjunto acotado sigue siendo la de
**GLOBOS**, que el lector aún no captura — ese, y no la tabla, es el paso que falta.

Y peor de lo que parecía: **los 3 planos de «montaje» son EL MISMO PLANO** (AIRPUSH, repetido
tres veces en el corpus, `v=[3,1,0,1,1]`, 0 cotas, `partslist@inf-izq`). El soporte real del
nivel montaje es **1**, no 3.

### 6.7-bis El nombre de plano NO es una clave única (36 de 227) — regla para el analista

Descubierto al validar los 541 hechos contra el digest (92ª-octies): el fichero de digests tiene
**227 líneas pero solo 170 nombres distintos**. Hay **36 denominaciones duplicadas** — el mismo
nombre de plano en carpetas distintas y con **contenido diferente**. Ejemplos medidos:

| Plano | Gemelo A | Gemelo B |
|---|---|---|
| `11543-10-500 Acceso tamiz` | `v=[6,5,0,1,0]` · 14 cotas · cad 0% | `v=[4,3,0,1,0]` · 17 cotas · cad 35% |
| `11543-10-150 Pilar` | `v=[4,2,0,1,1]` · 11 cotas | `v=[5,3,1,1,0]` · 15 cotas |
| `11543-10-100 Estructura 2 tolvas` | `v=[4,1,0,1,2]` · 17 cotas | `v=[4,3,0,0,1]` · **84 cotas** |

**Consecuencia práctica**: 7 hechos correctos fueron rechazados por «evidencia falsa» en la
primera pasada del validador, porque se comparaban contra el gemelo equivocado. Corregido
(la evidencia se juzga contra el homónimo que encaja), el resultado real es
**541/541 aceptados · 661 evidencias verificadas · 0 falsas**.

Para ChatGPT y para cualquier minado futuro: **agrupar por nombre de plano mezcla planos
distintos**. La identidad fiable es la RUTA, no la denominación.

**Y la otra mitad del problema: 51 de los 227 ficheros son COPIAS EXACTAS** (mismo nombre y mismo
contenido en carpetas distintas). No son casos nuevos: inflaban el soporte del minado, que en esta
casa cuenta *planos distintos*. Corregido en `--pke-vistas` y `--pke-digest` (regla pura en
`CorpusIdentity`, que conserva los homónimos con contenido distinto y descarta solo las copias),
el corpus real es de **176 planos** y **las recetas de vistas cambian** — ver el aviso de §6.6.
El caso extremo: el nivel «montaje» pasa de 3 planos a **1**, porque los tres eran el mismo
AIRPUSH triplicado.

### 6.5 Lecciones transversales (candidatas a pregunta v2 mejor formulada)

1. La **repetición espejo** es EL rasgo dominante de Estructuras: el delineante acota una
   mitad/lado y duplica — 100% de los casos donde se preguntó (18/18).
2. El **tamaño de la pieza** parte la estrategia dentro de cada familia (piezas ≤7 cotas →
   directa-minima; conjuntos grandes → chain): la generalización útil será por
   familia×tipo×tamaño.
3. Las **plantillas de proyecto** (netzsch, chapas soporte, tolvas gemelas, pilares gemelos)
   son conocimiento reutilizable: mismo esquema de vistas y mismos grupos de cotas con valores
   distintos — un CBR (razonamiento por casos) natural.
4. La **sección** aparece ligada a familia (Depósitos 100%, torneados pequeños) y NO a tamaño.
5. Los planos **sin cotas** existen y son deliberados (plantilla externa, comerciales de
   referencia) — un motor que «siempre acota» se equivocaría en ellos.

## 7. Cambios realizados en el sistema (tanda 92ª, 2026-07-29)

1. **K3 completado**: lotes 3-5 (líneas 97-227 del digest) → los 227 planos analizados,
   541 hechos válidos minados (`--pke-minar`).
2. **PKE v2 implementado** (`Core/Pke/ProfessionalKnowledgeExtractorV2.cs`, revisión del
   usuario): ContextBuilder/CaseContext (contexto completo por plano + knobs + huecos
   inventariados), catálogo de 55 preguntas en 11 grupos (incluido K: delta sistema-vs-humano),
   6 pasadas de análisis, consenso entre modelos (`Consensus` — listo para el protocolo manual
   con ChatGPT de la sección 1), trazabilidad completa (`AnalysisTrace`), cadena de porqués
   (`WhyChain`), niveles Observation/Inference/Principle (un Principle SOLO nace de la minería).
3. **Miner con distribuciones**: `--pke-minar` ahora escribe `candidatos-pke.json` — los «casi»
   ya no quedan escondidos tras un «0 promovibles».
4. **Verbo `--pke-contexto`**: inventario de contexto de los 227 (`contextos-pke.json`).
   Hallazgo: el mapeo familias-plano ↔ familias-calibración está pendiente (vía clasificador E3).
5. **Decisión vigente**: analista = SOLO Claude. El debate multi-modelo queda como protocolo
   MANUAL vía este documento (usuario ↔ ChatGPT); el runner API sigue gated a decisión B.
6. **Fix del emparejamiento generado↔manual** (`--comparar-decisiones`): el conjunto generado
   lleva sufijo `_Conjunto` que el manual no tiene — arreglado; primera medición real del
   discrepante Depósito 12659-20-300 CON consumo vs delineante: Behaviour 75% · Document 61% ·
   Drafting 71% · Layout 94% (los huecos: agrupaciones 32%, orden 50%).
7. **v3 (92ª-bis, segunda revisión)**: campo `Objective` en cada hecho + vocabulario de 8
   objetivos; nivel `Hypothesis` (válido, auditado, NO minable); grupos L (objetivo) y M
   (oficio: complejidad/densidad/legibilidad/simetría/flujo) → catálogo de 65 preguntas;
   **Knowledge Graph del criterio del delineante** (`--pke-grafo`): nodos plano/familia/
   decisión/motivo/objetivo/evidencia con relaciones tipadas (pertenece-a, tiene-estrategia,
   usa-referencia, porque→porque, objetivo, soportado-por). **Grafo real de los 541 hechos:
   624 nodos y 1.315 aristas — 158 planos convergen en 42 decisiones compartidas** (top:
   estrategia=directa ×63, secuencia=principal-envolvente-posiciones ×53, directa-minima ×51,
   repetidas-espejo ×27). Las rutas «porque» y «objetivo» se poblarán al re-analizar con el
   catálogo nuevo — ahí el grafo dejará de ser un índice de respuestas y pasará a ser el
   razonamiento explícito del delineante.
8. Build 0/0 + suite verde (tests nuevos de catálogo/consenso/niveles/contexto/distribuciones/
   hipótesis/grafo). Todo sin commitear desde `5e8efa6` (orden del usuario pendiente).

## 7-bis. El problema abierto más importante (para plantearlo también a ChatGPT)

El motor **conoce** la política correcta (Depósitos seccionan el 100%; el conjunto se acota) y
aun así **no la ejecuta**: el punto de aplicación de secciones solo abre el planner de perfiles
conservando el requisito de oclusión, y un plano de conjunto no tiene ningún perfil que la pida;
y no existe ningún knob que exprese «acota el conjunto» (46 cotas del humano vs 0 del motor).
Pregunta abierta: **¿cómo se modela un “modo conjunto acotado” y una sección sobre la vista
general sin romper lo que ya funciona en los planos de pieza?** Cualquier propuesta debe poder
medirse con el Behaviour Score antes/después (protocolo F15), no adoptarse por convicción.

## 8. Qué pedirle a ChatGPT (sugerencias concretas)

1. **Contrastar los 8 candidatos** (§6.2): ¿coincide en la respuesta mayoritaria? ¿con qué
   confianza y evidencia? (formato de la sección 1 — solo el consenso entrará al almacén).
2. **Criticar el vocabulario canónico** (§4): ¿falta alguna clave que un delineante usaría?
   ¿sobra o se solapa alguna?
3. **Criticar las lecciones transversales** (§6.5): ¿cuáles son oficio real y cuáles artefacto
   del muestreo?
4. **Proponer particiones**: ¿qué corte (tamaño, nº cotas, subfamilia) haría generalizar las
   distribuciones de §6.3?
5. **Responder el grupo K**: con los hallazgos de §6.4, ¿qué knobs/métricas debería tener un
   motor generador para reproducir ese oficio (p.ej. «modo plantilla-externa», «espejo de
   cotas», «plantilla de proyecto»)?

## 6.8 Nocturna 93ª-quinquies (29-07) — el estilo del delineante, medido por estrato

Con el corpus LIMPIO (176 planos, 51 copias fuera) y el nivel documental por globos (D7b), los
rasgos del oficio quedan medidos (detalle y hechos: `227_idw\pke\delta-criterio-nocturna.md` +
`hechos-causal-nocturna.json`):

1. ~~**La sección es el idioma del oficio**: Tolvas fabricación 88 % (37/42), montajes 83-100 %.~~
   ⛔ **FALSO — corregido en la 93ª-septies**: ese 88 % (37/42) es el % de **ISO** de Tolvas, no de
   sección. La legenda del array de vistas del digest estaba PERMUTADA en el minero estratificado
   (detalle: §6.10). Medida real: **Tolvas fabricación NO secciona en el 83 % (35/42)** y
   Estructuras fabricación tampoco (85 %, 33/39); las recetas —que leen los `decisions.json`
   directamente y por tanto nunca se vieron afectadas— lo confirman: sección 0-17 % en fabricación.
2. ~~**La iso NO va en fabricación** (2/97 planos)~~ ⛔ **FALSO por la misma causa.** Medida real:
   la iso de fabricación **depende de la FAMILIA** — Tolvas 88 % (37/42) y Diseño mecánico 60-67 %
   SÍ la usan; Estructuras casi no (32-49 %, y solo 25 % en Chapa media). Esto no invalida
   V-recetas: la refuerza, porque su mecanismo es precisamente por estrato (en Estructuras
   prescribe «no», en Tolvas «sí»).
3. **El plano de fabricación es sobrio** (mediana 5,5-9 cotas) y el volumen vive en el conjunto
   (Tolvas conjunto: mediana 79, y 19-24 % ANGULARES = orientaciones de bocas).
4. **La vista principal ocupa ~la mitad de la hoja** (mediana 46-56 % por estrato) — objetivo
   calibratable de escala; el D9 v1 falló justo aquí (vistas diminutas → Score 38).
5. **Montaje = globos+tabla+cotas en UN plano** (24/24 con globos; 0/9 conjuntos) y **tabla en
   todo nivel** (38/39, 42/42).
6. **La mitad del plano son repetidas-espejo** en Estructuras/Diseño (rep% 53-63) — acota una
   mitad, la simetría lee la otra.
7. **Tolerancias numéricas: 0/176** — la categoría Inspection no tiene señal en este corpus.

## 6.9 CRIT-E — El minado ESTRATIFICADO responde a la crítica del método (93ª-sexies, **re-medido en la 93ª-septies**)

`--minar-estratificado` sobre los **176 planos** con digest (1056 observaciones, **85 patrones**).
**El criterio de aceptación del plan se cumple: 65 patrones viven en un estrato MÁS FINO que
(familia × nivel)**, el alcance que el sistema usaba hasta hoy. Estratificar SÍ revela criterio
que la mezcla escondía.

> ⚠️ Las cifras de la 93ª-sexies (168 planos · 76 patrones · 60 finos) salían de un minero con **dos
> defectos** ya corregidos (§6.10): la legenda del array de vistas PERMUTADA y 8 digests (los planos
> **sin tabla**) descartados en silencio. Las de aquí son las del minero corregido.

### Las 6 CONTRADICCIONES encontradas (la señal más informativa del corpus)

Se reportan, no se promedian. Todas con soporte a ambos lados:

| Pregunta | Estrato A | Estrato B | Eje que las separa |
|---|---|---|---|
| `numero-vistas` | Estructuras×fab×Chapa×simple: **1-2** (8) | Tolvas×fab×Chapa×simple: **3-4** (20) | familia |
| `uso-iso` | Estructuras×fab×Chapa×simple: **no** (8) | Tolvas×fab×Chapa×simple: **sí** (22) | familia |
| `numero-vistas` | Estructuras×fab×Chapa×**media**: 5+ (10) | Estructuras×fab×Chapa×**simple**: 1-2 (8) | complejidad |
| `numero-vistas` | Diseño mecánico×fab×Chapa×simple: 3-4 (6) | Estructuras×fab×Chapa×simple: 1-2 (8) | familia |
| `uso-iso` | Diseño mecánico×fab×Chapa×simple: sí (6) | Estructuras×fab×Chapa×simple: no (8) | familia |
| `uso-globos` | Estructuras×**conjunto**: no (9) | Estructuras×**montaje**: sí (24) | nivel |

**Lectura**: la MISMA chapa simple se dibuja distinto según la familia — 1-2 vistas **sin iso** en
Estructuras, 3-4 **con iso** en Tolvas. No es ruido a promediar: son dos criterios distintos para
el mismo tipo de pieza, y la familia es lo que los separa. Un patrón minado sobre «chapa» a secas
mentiría a las dos. (En la versión permutada estas dos filas aparecían como `uso-seccion`; el
hallazgo —«el eje familia parte el criterio»— es el mismo, la magnitud partida es otra.)

**Y el eje COMPLEJIDAD manda dentro de una misma familia**: Estructuras×fabricación×Chapa pasa de
1-2 vistas (simple) a 5+ (media). Era el eje 5 del plan, hasta hoy «señales sueltas sin declarar».

**La sexta es una comprobación de salud**: globos sí en montaje (24) y no en conjunto (9) — el
discriminante D7b reaparece solo desde los datos, por el eje NIVEL.

### Consecuencia directa para V-recetas

Sigue en pie con la magnitud correcta: donde `Estructuras×fabricación` daba **iso** ambiguo (49 %),
estratificar lo separa —Chapa-media 25 % («no») vs Tolvas-Chapa-simple 88 % («sí»)— y eso es
exactamente lo que la receta por estrato (adoptada en la 93ª-sexies) consume. Lo que **no** sostiene
el corpus es la sección en fabricación (0-17 %): con el listón de `StrongYesPct = 75 %`, el camino
«sección en el plano de pieza» cableado en V-recetas v2 **hoy no se dispara nunca** — está
construido y probado, pero inerte con estos datos.

## 6.9-bis MINEROS-ESTRATO — el minero de POLÍTICAS por estrato: 10 criterios que la familia escondía (93ª-septies)

`--minar-decisiones` sobre los 227 `.decisions.json` + las 1422 fichas, con el minero de documento
emitiendo a TRES alcances (familia · familia×nivel · familia×nivel×tipo×complejidad):
**40 patrones de estrato, de los cuales 10 CONTRADICEN a su familia**. El criterio de aceptación del
paso se cumple con margen — y con nombres concretos:

| Estrato | Dice | La familia decía |
|---|---|---|
| `Estructuras×fabricacion×Chapa×media` | **7 vistas** (18/18) · **iso=no** (13/18) | 4 vistas · iso=sí |
| `Estructuras×fabricacion×Chapa×simple` | **1 vista** (15/15) | 4 vistas |
| `Estructuras×fabricacion×Placa×simple` | **sección=SÍ (12/13 = 92 %)** · 3 vistas | sección=no (86/110) |
| `Tolvas×fabricacion×Soporte×simple` | 3 vistas (9/9) | 4 vistas |
| `Estructuras×fabricacion` (solo nivel) | 3 vistas (54/54) | 4 vistas |
| `Tolvas×montaje` | **sección=SÍ** (7/8) · 3 vistas | sección=no (49/73) |

**El hallazgo que corrige a §6.9 y a mi propia lectura de esta misma sesión**: dije que «la sección
en fabricación es 0-17 % ⇒ el camino de sección de V-recetas está inerte». Eso es cierto **a nivel de
familia**, y falso en el estrato: **`Estructuras×fabricacion×Placa×simple` secciona el 92 %**. Es
decir, la sección de pieza SÍ tiene un criterio real en este corpus, solo que no es «Tolvas» (donde
el 88 % era la iso, §6.10) ni la familia entera: es **el tipo de pieza**. Las recetas vigentes no lo
ven porque sus estratos finos con soporte fueron `Chapa` y `Conjunto` — `Placa` no llegó a soporte
sobre el corpus limpio de 176.

**Consecuencia práctica**: DELTA-3 no era una hipótesis vacía, era una hipótesis con el EJE
equivocado (geometría interior en vez de tipo de pieza). Y el camino de sección ya cableado en
V-recetas v2 pasaría de inerte a activo en cuanto la receta de `Placa×simple` alcance soporte.

⚠️ **Dos límites de esta medida, declarados**: (a) se mina sobre los **227** planos, que incluyen el
**22 % de copias** que el corpus limpio (176) descarta — hay que re-medirlo sobre el limpio antes de
promover nada; (b) el consumo de estas políticas está **OFF**
(`PolicyConsumptionGate.EnableStratumPolicies`), así que hoy no cambian ninguna decisión: el
`politicas.json` de la RAÍZ **no se ha tocado** (verificado por hash).

## 6.9-ter La FIRMA COGNITIVA del delineante — lectura de `politicas.json` (segundo analista, 93ª-septies)

Las 108 políticas no son una base de datos: son **su árbol de decisión**, y leídas así dicen tres
cosas —lo que afirman, lo que callan y lo que implican para el sistema.

**El árbol, tal como está minado hoy:**

```
1. ¿Qué TIPO de cota es?      Linear → Manufacturing (100 %, 3716 casos)
                              Angular → Assembly · Diameter/Radius → Manufacturing
2. ¿De qué FAMILIA?           Tolvas      iso=sí (89 %, Active)   · sección=no (67 %, Provisional)
                              Estructuras iso 67 % (Provisional)  · sección=no (78 %)
                              04 Diseño   iso 64 % (Provisional)  · sección=no (92 %)
                              14142       iso 64 % (Provisional)  · sección=no (91 %)
                              Depositos   iso=sí (88 %)           · sección=SÍ (100 %) · 10 vistas
```

- **La familia es el primer modulador**, no un detalle: la regla global («las lineales son de
  fabricación») es casi universal, y la familia la matiza donde el caso es específico.
- **`Normal` es el default de importancia** (88-100 %): en estos planos **no se distingue una cota
  crítica de una normal**. La distinción existe en nuestro modelo, no en su corpus.
- **`Ortho` es el idioma base** (92-97 %); la isométrica es **herramienta de claridad**, no regla.
- **Depósitos es el outlier valioso**: 10 vistas, iso 88 %, sección 100 %. Rompe sus propias reglas
  porque la pieza lo exige — y el sistema lo captura. Es la prueba de que el minado ve los extremos.

**Los silencios, con su medida (y su consecuencia ya aplicada):**

| Silencio | Medida | Consecuencia |
|---|---|---|
| **Tolerancias** | **0 de 218** planos con firma semántica | La categoría *Inspection* está CIEGA. En el coste de calibración su peso ya era **0,0** (`decision_toleradas_pct`, doctrina D6/D7) |
| **Roscas** | **4 de 218** (media 0,22 %) | No es un fallo del extractor: el delineante SÍ las marca, rarísima vez. Peso en el coste: **0,0** |
| **Excepciones «pero si…»** | ninguna política las lleva | Sus excepciones **no son dentro de una familia: son la familia entera** — y eso es exactamente lo que el minado por estrato convierte en regla fina (§6.9-bis) |

⚡ **Y una consecuencia que esta sesión SÍ aplicó, en el JUEZ**: el eje `semántica` del
`DecisionComparator` comparaba toleradas y roscas siempre que ambos lados tuvieran texto — con el
delineante a cero, eso **regalaba un eje al Behaviour Score** (100 % de acuerdo por dos ceros) y
penalizaba al motor por poner una cota de rosca, que es **normativa, no estilística**. Ahora el eje
se **omite cuando ninguno de los dos lados tiene señal**, misma doctrina que ya regía («un lado sin
texto no se compara; omitir ≠ coincidir»), extendida: *dos ceros tampoco son coincidencia*.
**Medido en el 14142**: Drafting 90 → **89 %**, Behaviour 83 → **82 %**. ⚠️ Los Behaviour históricos
son ~1 punto más optimistas que los de ahora sobre los mismos datos.

**Lo que queda de esta lectura, pendiente de su A/B**: hoy una política **Provisional** (67 %) decide
igual que una **Active** (100 %). La explicabilidad ya lo DECLARA (las notas del plan documental
dicen «iso=sí (67 %, Provisional)»), pero dejar de consumirlas cambiaría la salida ⇒ su A/B.

## 6.10 ⛔ El bug de la LEGENDA del digest (encontrado y corregido en la 93ª-septies)

El array `v` de `digests-pke.jsonl` lo escribe `--pke-digest` como
**`[total, ortogonales, DETALLES, ISO, SECCIONES]`** — y así lo leen `PkeDigest.IsoCount/
SectionCount/DetailCount` y el `KnowledgeValidator`. El minero `--minar-estratificado` de la
93ª-sexies declaraba `[total, orto, iso, secciones, detalles]` y leía los **tres últimos
permutados**: minaba `uso-iso` de los DETALLES, `uso-seccion` de las ISOS y `uso-detalle` de las
SECCIONES.

**Qué contaminó** (todo re-medido ya):
- Los porcentajes de sección/iso/detalle de §6.8 y §6.9 y la tabla a mano de
  `227_idw\pke\delta-criterio-nocturna.md`.
- **DELTA-2** («0/6 piezas humanas con iso»): la fuente primaria dice 3/6 sin iso y 3/6 con ella.
- **DELTA-3** («el delineante secciona piezas con geometría interior: 3/6 del 14142, 88 % de
  Tolvas»): **se queda sin evidencia** — esas 3 piezas llevan ISO, no sección, y el 88 % era iso.

**Qué NO contaminó** (comprobado, no supuesto): las **recetas de vistas** (`recetas-vistas-pke.json`,
las 15 adoptadas) se minan de los `*.decisions.json` con campos CON NOMBRE, nunca del array — de
ahí que sus números y los del minero corregido coincidan hoy exactamente. Ninguna decisión de
generación adoptada dependía del array permutado.

**Segundo defecto del mismo minero**: `tab` es `null` en los planos sin tabla y `TryGetProperty`
sobre un null LANZA → los 8 planos sin tabla se caían enteros del minado dentro de un `catch {}`
mudo (176 → 168). Corregido, y el descarte ahora se cuenta y se declara en la salida.

**Lección de método** (la que vale para la próxima): un array posicional sin nombres es una legenda
que hay que repetir en cada lector, y basta que uno la escriba mal para fabricar conocimiento
falso que suena plausible. Los campos con nombre del `decisions.json` no tuvieron el problema.
Corolario práctico: cuando dos artefactos midan lo mismo (recetas y minado estratificado),
**cruzarlos** — la discrepancia es el detector.

## 6.11 ⭐ El eje que suspende en LOS TRES proyectos: `agrupaciones` (97ª, 2026-07-31)

Medido el mismo día, con el comparador ya arreglado, sobre los tres proyectos con línea base:

| Eje del **Drafting** | Canario | Soportación | Depósito | Umbral |
|---|---|---|---|---|
| vistas | 100 ✓ | 100 ✓ | 97 ✓ | 95 |
| orden | 95 ✓ | 100 ✓ | 50 ✗ | 90 |
| referencias | 100 ✓ | 81 ✗ | 100 ✓ | 90 |
| selección | 85 ✗ | 95 ✗ | 92 ✗ | 95 |
| **agrupaciones** | **63 ✗** | **57 ✗** | **52 ✗** | 90 |

**`agrupaciones` es el único que suspende en los tres**, y por el margen más ancho. La señal concreta
que lo alimenta está medida en el Depósito: **`repetidas-pct` motor 12,5 % vs humano 37 %** — el
delineante **repite** la misma medida en varias vistas mucho más que el motor.

**Y la causa está localizada en el código, no supuesta**: la *2ª vía por (tipo, valor)* del
`PartDimensionPipeline` conserva **UNA sola** copia de cada medida entre vistas distintas
(«7 cota(s) duplicada(s) entre vistas eliminadas» aparece en casi todos los logs). ⚠️ **No es un
descuido**: nació de un defecto real —el `1800` de P011 recuperado en las 4 vistas apilaba los cuatro
textos y el optimizador los echaba de la hoja—, y **no tiene flag**.

⇒ El experimento honesto **no es apagarla** sino **permitir N copias en vez de 1** (knob nuevo, del
tamaño de R9) y medir `agrupaciones`. Encaja con lo que este proyecto lleva midiendo todo el mes:
**quitar información sube el score y aleja del delineante** (RecipeBudget, E9, poda por debajo de 3
ortogonales — las tres revertidas o acotadas por la misma razón).

⛔ **Ojo con la palanca equivocada**: `EnableRedundancyPruning` **no** es este dedup — es la poda de
cadena cerrada (ISO 129, el eslabón derivable). Tocarlo no movería este eje.

## 6.12 ⭐⭐ Las reglas PRO, medidas sobre el DELINEANTE — el corpus juzga a las reglas (98ª, 2026-08-03)

> **Método** (2ª revisión del usuario, 98ª: *observar antes de restringir*): antes de convertir
> ninguna regla `pro-*` en coste del optimizador, se ejecutaron LOS MISMOS analizadores PRO del QA
> sobre los **227 planos humanos** (`--pro-corpus`, `ProCorpusAuditor`, anti-divergencia por
> construcción) y se cruzaron con la corrida generada de referencia (`20260731_141954`).
> Datos crudos: `227_idw\pro-corpus.csv` (237 hojas, 221 con cotas; avisos = SUELO por el Cap 3+resumen,
> los % de hojas afectadas no se ven afectados).

| Regla | Humano (% hojas) | Motor (%) | Lectura |
|---|---|---|---|
| `pro-agrupacion-familias` [Medium] | **43 %** | 52 % | Mezclar familias en fila/columna **es oficio normal** — la regla es señal de estilo, no defecto |
| `pro-estilo-lineas` PRO-07 cruces [High] | **49 %** | ~56 % | Las auxiliares se cruzan también en el corpus humano — común a los dos |
| `pro-estilo-lineas` PRO-05 aux>10cm [Medium] | **38 %** | (junto) | El umbral fijo 10 cm marca al humano casi tanto como al motor — pide calibración de corpus |
| `pro-jerarquia-invertida` [High] | **32 %** | **4 %** | ⭐ INVERTIDO: el motor respeta la jerarquía MÁS que el humano — la regla es **más estricta que el oficio** (candidata a Medium) |
| `pro-vistas-desalineadas` [Medium] | **44 %** | **0 %** | El humano desalinea; la rejilla del motor no — irrelevante como palanca |
| `pro-detalle-colocacion` [High] | **3 %** | 0 % | ✅ **La única validada como defecto real** — el delineante la respeta |
| `pro-tolerancias` [Low] | 0 % | 0 % | Sin señal en el corpus (0 de 218 con toleradas) — Low confirmado |

**Las tres consecuencias:**
1. ⛔ **«PRO-\* al coste» cerrado en NEGATIVO por medida**: ninguna regla presenta el patrón
   *humano-limpio / motor-sucio* que justificaría un coste. Penalizar familias-mezcladas (que estaba
   a medio implementar) habría **alejado** al motor del estilo del delineante.
2. Las reglas PRO llevan desde la 98ª **confianza declarada** (`ProConfidence` High/Medium/Low) y su
   destino es este bucle: corpus → estadística → umbrales calibrados → solo entonces coste.
3. **El gap real con el humano es la LONGITUD, no la organización**: leader_media ~40 mm humano vs
   70+ motor (E10) y auxiliares exiliadas (P010, 29,4 cm). El experimento vigente es
   **alcance + gradiente** (`layout.max_stagger_attempts` × `layout.comfort_depth_cost_per_cm`).
