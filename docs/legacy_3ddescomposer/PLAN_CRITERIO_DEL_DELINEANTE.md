# PLAN — Del corpus heterogéneo a los PRINCIPIOS de decisión

> **Origen**: revisión metodológica del segundo analista (2026-07-29, canal manual de
> [conocimiento.md](conocimiento.md)). No es una crítica técnica: es una crítica al **método**, y
> se acepta entera. Este plan la convierte en fases con criterio de aceptación.

> ## 📌 ESTADO (2026-08-03, cotejo con PENDIENTES §3)
> ✅ **Fase E CERRADA** (estratificar: minado con estrato + degradación declarada, re-medido tras
> el bug de la legenda — 85 patrones/65 finos) · ✅ **Fase D CERRADA** (delta explicado con
> productor automático `CriterionDeltaProducer`/CRIT-D) · ⛔ **Fase P (principios) BLOQUEADA por
> CAUSALIDAD**: 0 % de hechos con porqué, listón ≥60 % — la llave es PKE-P2.
> ⏳ Restos en PENDIENTES §3: **DELTA-3** (sin evidencia: era la legenda permutada; re-medir con
> señal real) · **DELTA-5** (reformular: el reparto en dos planos exige comparar CONJUNTOS) ·
> **CRIT-E-resto** (re-correr sobre los 176 limpios) · **PKE-P2** (el re-análisis causal).
> ⭐ Conexión con la era actual: el `Reason` obligatorio de `ViewRequirement`/`CompositionPlan`
> (FASE 100) es la MISMA doctrina causal de este plan aplicada a la composición.
>
> **La tesis**: hoy el sistema supone que los 227 planos representan «la forma correcta» de
> acotar. Pero pueden contener estilos, delineantes, épocas, empresas y criterios distintos —
> y mezclarlos produce **patrones contradictorios**. Antes de extraer conocimiento hay que
> **homogeneizar los grupos**; después, explotar lo que casi nadie tiene: un motor que genera
> planos *y* una biblioteca de planos humanos, para preguntarse **por qué difieren**.

> ## ✅ ESTADO (93ª-septies): FASE E y FASE D CERRADAS · FASE P pendiente de causalidad
>
> | Fase | Estado | Evidencia |
> |---|---|---|
> | **E — Estratificar** | ✅ **CERRADA** | `CorpusStratum` + `StratifiedMiner` + verbo `--minar-estratificado`; re-medido con los datos corregidos: **176 planos, 85 patrones, 65 en estrato más fino, 6 contradicciones** (conocimiento.md §6.9). Y el estrato llegó a **los 4 mineros** (§6.9-bis) |
> | **D — El delta como artefacto** | ✅ **CERRADA** | `CriterionDelta` + `CriterionDeltaRanker` + **`CriterionDeltaProducer`** con catálogo declarado, cableado en `--comparar-decisiones` → `criterion-deltas.json`; y **consumido** por el informe de decisiones de cada plano (`CriterionDeltaRegistry`). Medido en 4 corridas: DELTA-1 ×5 planos, DELTA-4 en Depósito y Tolva |
> | **P — Principios** | ⏳ pendiente | Sigue bloqueada por lo mismo: **causalidad** (0 % de hechos con porqué; listón ≥60 %). No es código: es análisis |
>
> ⚠️ **Dos lecciones de método que esta ejecución añadió al plan** (y que valen más que las fases):
> 1. **La legenda de un array posicional es una trampa**: el minero estratificado leyó el array de
>    vistas del digest PERMUTADO y fabricó conocimiento falso plausible durante una sesión entera
>    («la sección es el idioma del oficio, 88 %» era el % de ISO). conocimiento.md §6.10.
> 2. **Cruzar dos artefactos que miden lo mismo es el detector**: lo cazó la discrepancia entre las
>    recetas (campos con nombre) y el minado estratificado (array posicional). Hacerlo a propósito.

---

## 0. Por qué se acepta: los números de hoy ya la respaldan

La revisión no es una hipótesis, es un diagnóstico que el propio sistema ya había empezado a
confirmar sin darle nombre:

| Evidencia medida (93ª) | Qué demuestra |
|---|---|
| **51 de 227 ficheros eran COPIAS EXACTAS** (22 %); el corpus real son **176 planos** | El corpus no estaba ni siquiera deduplicado: se minaba ruido como si fuera criterio |
| **36 denominaciones duplicadas** con contenido distinto | El `PlanoId` no identifica un plano; agrupar por nombre mezcla planos diferentes |
| Al quitar las copias, **las recetas de vistas CAMBIAN** (`Estructuras×fab` pierde la iso: `o2+i1`→`o2+i0`) | Un 22 % de ruido movía la prescripción que iba a consumir el generador |
| La partición por **NIVEL** cambió el criterio: misma familia, pieza 3 vistas/9 cotas vs conjunto 4/17 | **Estratificar mejora el patrón** — ya está demostrado en un eje |
| Familia de PLANO (proyecto) ≠ familia de CALIBRACIÓN (geometría): «Estructuras» tiene 54 planos de PIEZA | Los ejes que hoy se usan como uno son **dos ejes ortogonales** |
| De 541 hechos, **0 llevan cadena causal** | Se ha clasificado mucho y explicado poco: no hay «porqué» que promover |

**Conclusión**: la homogeneidad no es un refinamiento, es una **precondición**. Y el eje que más
ha rendido hasta ahora (el nivel) se descubrió por accidente, no por método.

> ### ⭐ La AUDITORÍA de la 94ª confirma la tesis, y le pone la causa estructural
>
> Este plan sostiene que hace falta **criterio**, no más reglas. La auditoría integral (AUDIT_12 §F-06)
> localiza **por qué** falta, y es una frase corta: **el flujo real es**
> `Retrieve (lo decide Inventor) → 11 fases de FILTRADO → plano`.
> Las once fases son sustractivas o correctivas (normalizar, perfil, dedup, validar, redundantes,
> presupuesto…) más dos aditivas locales. **No existe la fase «esquema de acotación»** que decida, desde
> la función de la pieza, qué medidas debe llevar el plano. El sistema **filtra; no elige**.
>
> Evidencia convergente: los features 3D se extraen y solo producen **recomendaciones** ·
> `DatumSelectionEngine` existe y tiene **una sola llamada** desde el builder · el eje `referencias` del
> Behaviour está entre los más bajos (72-90 %) · el motor pone **3,5 cotas donde el humano pone 8,3**.
>
> ⚠️ **Y un aviso que este plan debe incorporar** (AUDIT_12 §F-01): **quitar información SUBE el score y
> ALEJA del delineante**. Medido dos veces (techo de cotas y arranque mínimo de vistas). Cualquier
> principio que se formule en la Fase P y que PODE algo tiene que justificar por qué no cae ahí.

---

## 1. Lo que YA existe (no se reinventa nada)

| Pieza | Dónde vive | Qué aporta a este plan |
|---|---|---|
| Deduplicación y homónimos | `Core/Pke/CorpusIdentity` | Base de todo: sin esto, cualquier estrato cuenta copias |
| Nivel de plano (fabricación/conjunto/montaje) | `Core/Pke/ViewSelectionKnowledge` | **Un eje de estratificación ya funcionando y validado** |
| Familia de calibración (geometría de la pieza) | `Core/Calibration/CalibrationFamilyResolver` | El eje «tipo de pieza», con su hueco declarado (P3b) |
| Método de fabricación | `Core/Rules/ProductSemanticEngine` (`ManufacturingMethod`) | El eje «proceso», deducible de `ComponentType` |
| Procedencia por corpus | `Policy.Source`, `KnowledgeFusionEngine` | El eje «empresa/fuente», ya soportado a nivel de política |
| Norma como objeto | `Core/Rules/DraftingStandards` | El eje «norma», declarado pero sin saber cuál usó cada plano |
| Comparador generado↔humano | `--comparar-decisiones`, `DecisionComparator`, `BehaviourScore` | **El delta, en su versión v1**: mide QUÉ difiere por eje |
| Delta de FORMA medido | Fase 5 (Depósito): motor `o0+i4+s0+d0` 0 cotas · humano `o6+i3+s2+d1` 46 cotas | El prototipo del «delta de criterio» — ya existe el caso |
| Salvaguardas | `LlmFact` · `KnowledgeValidator.ValidateFacts` · `FactMiner` (soporte ≥20) · F15 | La disciplina que este plan NO toca |

---

## 2. FASE E — Estratificación del corpus (la precondición)

**Objetivo**: que cada patrón se mine dentro de un grupo homogéneo, y que el grupo se declare.

### E.1 — Los seis ejes, con la señal que HOY existe

| # | Eje | Señal disponible | Estado |
|---|---|---|---|
| 1 | **Empresa / fuente** | `Policy.Source` por corpus; los 227 son de UNA sola | ⚠️ Trivial hoy (un solo emisor) — **importa al fusionar corpus externos**. Declararlo ya evita mezclarlos mañana sin darse cuenta |
| 2 | **Familia (proyecto)** | Carpeta bajo `proyectos3d` | ✅ Existe. **OJO**: es proyecto, no geometría |
| 3 | **Tipo de pieza** | `PartFamilyClassifier` (Placa/Eje/Chapa/Brida/Soporte) | ⛔ Bloqueado por **P3b**: falta la caja envolvente del `.ipt` (131 planos) y la soldadura del `.iam` (68) |
| 4 | **Proceso de fabricación** | `ProductSemanticEngine.ManufacturingMethod` | ✅ Deducible; **sin cablear** al estrato |
| 5 | **Complejidad** | nº de cotas, vistas, features 3D, `DimensioningDna` | ⚠️ Señales sueltas: falta **declararlo como eje** con cortes medidos (no inventados) |
| 6 | **Norma** | `DraftingStandards.Current` | ⛔ No se sabe qué norma usó cada plano del delineante. Candidato: inferirla del cajetín/tipografía (lector COM) |

### E.2 — `CorpusStratum`: el estrato como objeto

Un tipo puro en `Core/DecisionMining` (el minado es del núcleo, no del PKE — regla v4/E2):

```
CorpusStratum( Fuente, Familia, Nivel, TipoPieza?, Proceso?, Complejidad?, Norma? )
```

**Regla innegociable, la de la casa**: un eje sin señal va **null y se declara**, jamás se rellena
por descarte. Un estrato con ejes nulos sigue siendo minable — simplemente es menos específico, y
su patrón lo dirá.

### E.3 — Minado ESTRATIFICADO con degradación explícita

El minero busca el patrón en el estrato **más específico** con soporte suficiente y, si no llega,
**degrada un eje cada vez** dejando constancia del camino:

```
(familia × nivel × tipo × proceso)  → sin soporte
(familia × nivel × tipo)            → sin soporte
(familia × nivel)                   → ✅ soporte 39 · el patrón se emite CON su estrato
```

Así el patrón nunca miente sobre su alcance, y se ve de un vistazo qué eje habría hecho falta.

- **Criterio de aceptación**: sobre los 176 planos, el minado estratificado debe (a) reproducir los
  patrones actuales en su estrato, y (b) mostrar **al menos un patrón nuevo** que hoy la mezcla
  esconde, o demostrar con números que no lo hay.
- **Precondición**: P3b (ficha del modelo) para los ejes 3 y 4.

### E.4 — Detector de CONTRADICCIONES entre estratos

La consecuencia directa de la crítica: si dos estratos del mismo eje responden distinto a la misma
pregunta con soporte alto, **eso es la señal más informativa del corpus** — o hay dos escuelas, o
el eje que las separa aún no está declarado. Se reporta, no se promedia.
`KnowledgeValidator` ya audita contradicciones entre políticas: se extiende a estratos.

---

## 3. FASE D — El DELTA DE CRITERIO como artefacto de primera clase

> «Modelo CAD → Plano generado → Plano humano → Comparador → ¿POR QUÉ son distintos?»

Es la idea con más recorrido del plan, y **el sistema ya tiene las cuatro piezas**: el modelo, el
motor, la biblioteca humana y un comparador. Lo que falta es el último paso: pasar de *qué*
difiere a *qué decisión explica* la diferencia.

### D.1 — De la métrica al caso

Hoy `--comparar-decisiones` da porcentajes por eje (Behaviour 83 % · Document 70 %…). Un
porcentaje no es un criterio: dice cuánto, no por qué. Se define el **CriterionDelta**:

```
CriterionDelta(
    Plano, Estrato,
    Aspecto,                 // vistas · referencias · agrupación · orden · tablas
    QueHizoElMotor,          // p.ej. "o0+i4+s0+d0, 0 cotas"
    QueHizoElHumano,         // p.ej. "o6+i3+s2+d1, 46 cotas"
    DecisionQueLoExplica,    // ⭐ la pieza nueva
    KnobOMecanismo,          // dónde se tocaría (o "ninguno lo expresa" = candidato a knob)
    Evidencia )
```

El campo `DecisionQueLoExplica` es lo que convierte una diferencia en conocimiento. Y el campo
`KnobOMecanismo` es el que ya produjo el hallazgo D9 («ningún knob expresa *acota el conjunto*»)
sin que existiera el tipo: formalizarlo hace sistemático lo que hoy es anecdótico.

### D.2 — El delta manda las preguntas al analista

El PKE deja de preguntar «en abstracto»: para cada plano con delta, el grupo **K** del catálogo se
lanza **con el delta delante** (`CaseContext.DeltaReady`, hoy 0 de 227 por P3b). La pregunta pasa
de «¿qué estrategia sigue?» a «**el motor hizo A y el humano B: ¿qué decisión lo explica?**».

### D.3 — Priorizar por magnitud

No todos los deltas valen igual: se ordenan por **cuánto separan** al motor del humano y se ataca
por arriba. El caso Depósito (0 vs 46 cotas) encabeza hoy esa lista, y de él ya salió D9.

- **Criterio de aceptación**: los 10 deltas mayores del corpus, cada uno con su decisión
  explicativa y su knob (o el «ninguno lo expresa» que abre un candidato).

---

## 4. FASE P — Pocos cientos de PRINCIPIOS, no miles de reglas

> «Situación → Objetivo → Criterio → Decisión → Resultado»

Es cómo razona un profesional y **encaja con lo que ya existe**: `ObjectiveVocabulary` (8
objetivos) es la columna «Objetivo»; `WhyChain` es la columna «Criterio»; la respuesta canónica es
la «Decisión»; el estrato es la «Situación»; y el Behaviour Score / banco es el «Resultado».

### P.1 — `DecisionPrinciple`

```
DecisionPrinciple(
    Situacion,   // CorpusStratum + condición observable ("pieza con patrón de taladros")
    Objetivo,    // ObjectiveVocabulary
    Criterio,    // la cadena causal (WhyChain consolidada)
    Decision,    // la respuesta canónica
    Resultado,   // qué se midió al aplicarlo (o "sin medir" — jamás se finge)
    Soporte, Confianza, Procedencia )
```

**Nace SOLO de la minería** sobre hechos validados, nunca de una respuesta única: es exactamente
la regla que ya aplica `FactPattern` (v4/E1, donde `Principle` se eliminó como nivel por ser el
patrón con otra ropa). Este tipo **no lo revive**: lo que hace es añadirle las columnas que le
faltan —Situación (estrato), Objetivo y Criterio— para que sea un principio y no una frecuencia.

### P.2 — El listón: **cientos, no miles**

Objetivo declarado: **~200-400 principios sólidos** cubriendo el criterio real, en vez de miles de
reglas frágiles. Un principio sin `Criterio` (cadena causal) es un patrón, no un principio: cuenta
aparte. Hoy el corpus daría **0 principios** (0 % causal) — y ese cero es el punto de partida
honesto.

- **Criterio de aceptación**: ≥60 % de los hechos del próximo análisis con cadena causal (listón
  v4/E5) y el primer bloque de principios con las cinco columnas rellenas.

---

## 5. La disciplina, que NO cambia

La revisión insiste en ella y este plan la subraya:

> **Ninguna conclusión del LLM se convierte en comportamiento del motor sin evidencia, repetición
> y validación.**

Es la doctrina vigente y sigue intacta: contrato del hecho (evidencia citada + confianza) →
`KnowledgeValidator.ValidateFacts` (¿la evidencia es CIERTA?) → minería con umbral duro (soporte
≥20, consistencia ≥75 %) → **promoción solo con medida** (F15, Behaviour Score antes/después) →
interruptor + corrida A/B + banco. Estratificar y buscar principios **no relaja ningún listón**:
al contrario, un estrato más específico tiene MENOS soporte, así que la tentación de bajar el
umbral aparecerá — y hay que resistirla. Si un estrato no llega a soporte, el patrón se queda como
candidato y se dice.

---

## 6. Orden de ejecución (y por qué este)

| Paso | Qué | Depende de |
|---|---|---|
| **1** | **P3b** — ficha del MODELO (caja del `.ipt` + soldadura del `.iam`) | Inventor libre. Desbloquea los ejes 3 y 4 **y** el grupo K |
| **2** | **E.2 + E.3** — `CorpusStratum` + minado estratificado con degradación | Paso 1; puro |
| **3** | **D.1** — `CriterionDelta` sobre los planos con pareja generado↔humano | Paso 1 (estrato) + corrida de generación |
| **4** | **E.4** — detector de contradicciones entre estratos | Paso 2 |
| **5** | **D.2 + P.1** — re-análisis con el delta delante y los principios | Pasos 2-4; es el trabajo de analista (PKE-P2) |
| **6** | **F15** — promoción de los primeros principios, con medida | Todo lo anterior |

**Por qué este orden**: sin el paso 1 no hay estratos finos (dos de los seis ejes están ciegos);
sin estratos, los deltas se comparan contra un promedio que no es de nadie; y sin deltas, el
analista sigue preguntando en abstracto — que es exactamente cómo se llegó al 0 % de causalidad.

---

## 7. Lo que este plan NO hace

- **No promete que los 227 sean homogéneos**: promete **medir** su heterogeneidad y declararla.
- **No baja ningún umbral** para que salgan patrones en estratos pequeños.
- **No sustituye** al PKE ni al PLS: los estratifica (PKE) y les da la columna que les falta (PLS).
- **No convierte a Claude en fuente de verdad**: sigue siendo el analista que propone hipótesis
  trazables; el canon lo fija la medida.
