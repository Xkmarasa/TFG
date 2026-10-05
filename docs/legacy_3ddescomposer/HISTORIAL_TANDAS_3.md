# HISTORIAL DE TANDAS — TOMO 3 (desde la 99ª, 2026-08-03)

> Continuación de [HISTORIAL_TANDAS_2.md](HISTORIAL_TANDAS_2.md) (tandas 54ª-98ª, sellado a
> ~330 KB — mismo motivo que el corte 1→2: un tomo de bitácora manejable por los agentes).
> El HISTORIAL es **bitácora**: registra, no gobierna — si algo de aquí contradice la tabla ⛔ de
> CONTEXTO o PENDIENTES, ganan ellos.

## 99ª tanda (2026-08-03, continua de la 98ª) — La cadena de vistas: observación → contrato → semilla

**Pasos 1-3 del plan de la 99ª ejecutados el mismo día en que se fijaron** (6ª entrega del usuario):

1. **Orientaciones de vista en el extractor**: `ViewInfo.Orientation` (cámara canónica o eje
   dominante; null antes que afirmar) → `DocumentFingerprint.OrthoOrientations` → `.decisions.json`.
   Motivo medido: el eje `vistas` del comparador era CIEGO a intercambios (Fijacion 80 daba 100 %
   con Lateral↔Superior cambiadas). Solo observación: ningún juez la consume aún.
2. **Observación humano-vs-motor de taladros** (motor + 8 humanos de Soportación re-extraídos):
   ⭐⭐ el humano de Fijacion 80 compone **Right+Top** — TIENE la vista redonda (la regla
   `Geometry→Requirement` validada por el delineante) pero el motor sacrificó la víctima
   equivocada (quitó Lateral, que el humano conserva; el humano prescinde de Frontal). El orden
   `Frontal>Lateral>Superior` es dogma, no decisión por pieza. Composiciones humanas COMPACTAS
   (1-3 ortos) frente al trío fijo.
3. **`ViewRequirement` formalizado + ViewPlan sembrado** (`Core/Layout/ViewPlanner.cs`, 3 casos
   de suite): Required/Preferred/Optional/Forbidden **con motivo obligatorio**, `Unmet()` declara
   el déficit (jamás lo arregla). Cableado observacional en `PartDrawingBuilder` (`[ViewPlan]` en
   el log SIEMPRE que hay taladros; la acción de reponer sigue OFF tras su A/B negativa).

**⚠️ Incidente de método propio, cazado y corregido**: un `Select-Object -Last 2` se tragó el
error de compilación del proyecto Inventor → la suite pasó (Core.Tests no lo referencia) y una
«corrida de control» corrió con binario VIEJO (banco verde y cero `[ViewPlan]` — falso control).
Variante de build del falso verde de INVENTOR_BUGS §3. Regla reforzada: builds de validación SIN
filtro de errores + verificación por timestamp del binario.

**🪧 Orden del usuario**: la banda de información de pieza **no se coloca** en fabricación hasta
nueva orden (`EnablePartInfoTable = false`; el mecanismo se conserva entero — planner, QA,
reserva). Su corrida de validación y el efecto en el banco, en el registro del cierre.

**📚 Desglose documental**: este tomo 3 nace (el 2 sellado en la 98ª); el desglose de CONTEXTO
(vigente vs histórico) queda planificado en RESUMEN_98_Y_PLAN_99.

**🪧 Corrida sin tabla (`20260803_103918`) — el precio de la orden, medido**: 0 bandas colocadas ✅ ·
banco MIXTO: 4 regresiones (P010 94→**75** con cruce-linea 3→10 — la franja que la tabla reservaba
la ocupa ahora el layout sin plan y se cruza; P004 −4 · P012 −2 · P022 −5) y 3 mejoras (P011 y
P016 → 100, P021 +2: a esas piezas la tabla les estorbaba). ⭐ La tabla actuaba de OBSTÁCULO
ESTRUCTURADOR: espacio liberado sin plan no mejora nada (mismo patrón que el alcance sin
gradiente). El banco queda ROJO en 4 planos como PRECIO DECLARADO de la orden (como la 0.1);
decisión del usuario pendiente: re-referenciar banco · reactivar tabla · o esperar al SheetPlan
(la franja es exactamente una zona que el plan de hoja debería asignar).

**📚 CONTEXTO desglosado por orden del usuario (mismo día)**: CONTEXTO_PROYECTO 1.941→~240 líneas
(solo vigente; tabla ⛔ intacta) + CONTEXTO_HISTORICO.md (28 secciones, excluido del detector como
bitácora). Detector: 25 docs, 0 contradicciones.

---

## 100ª (2026-08-03, continua — entregas 12ª-14ª del usuario) — La autoridad de composición, medida y arbitrada

**100.1 ✅** `CompositionDecisionTrace`: `[Composicion] planned→applied` con mutaciones ATRIBUIDAS
por módulo y métricas (`composition_decision_mutations` · `composition_authority_owners` ·
`authority_conflict`). Control canario: mutations=0 — «limpio en ESTE caso» (sin receta), no
arquitectura limpia. ⚠️ Incidente propio: dos flips con `Set-Content` corrompieron el encoding de
`DrawingLayoutHelpers.cs` (1.187 mojibake); reparado con roundtrip cp1252/latin1 por línea (0
residuales). **Regla nueva: los fuentes solo se tocan con Edit — jamás Set-Content.**

**100.2 ✅ EL MAPA** (Soportación `20260803_125543`): con flags vigentes la **Receta es el ÚNICO
mutador** — 12/12 piezas con `Receta −Superior · −Trasera`, owners=1, conflicto módulo-vs-módulo
NO. ⭐⭐ El cruce con los `[ViewPlan]` declarados: **5/12 piezas (42 %) con MUTACIÓN REAL contra un
`Required:Top`** (403 · 405 · 407 · **402 Fijacion 80** · 404) — decisión contra requisito, el
mecanismo que la A/B de taladros sufrió a ciegas, ahora medido y atribuido. Reglas congeladas
(13ª): no se elimina autoridad sin demostrar traslado por trace · complementación ≠ mutación.

**100.3 🔄 EL ÁRBITRO implementado** (14ª entrega, diseño exacto): `ViewPlanner.Resolve` en Core
(REQUIRED>PREFERRED>DEFAULT · decisión explicable con motivo por vista · Required conservado
AÑADIENDO, no sustituyendo · receta sigue influyendo · insatisfacible se declara; 4 casos de
suite) + señal `ArbitrationRequiredView` AISLADA (no reactiva la atribución del Ø) + etiqueta
propia en la traza (`ViewPlan +X`) + `viewplan_resolucion` en log/informe. **Su A/B en Soportación
EN VUELO** (criterio: required_preserved=YES · preferred_applied=YES · 0 mutaciones posteriores ·
gate R1; el humano de Fijacion 80 usa Right+Top — el árbitro acerca justo hacia ahí). Nombre
disciplinado: «autoridad de RESOLUCIÓN», no «única» — chapa/estructura sin traza aún (100.4).

**También en esta era**: revisión visual del usuario (20 hallazgos → REVISION_VISUAL_CANARIOS,
ninguno pide optimizador) · `cruces_extension_contorno` observacional (techo crudo: 36/29/14 en
conjunto/E01/P010) · FICHAS_CANARIOS con el lado motor pre-rellenado (P100: 21 retrieved, 14
borradas por repetición — la evidencia de RepetitionPolicy) · CONTEXTO desglosado (240 líneas
vigentes + CONTEXTO_HISTORICO) · doc al día: ARQUITECTURA §24 · CONTEXTO foto 03-08.

**⭐⭐ 100.3-A/B/C CERRADAS EN POSITIVO** (B `20260803_130913` · gate contra base `banco-behaviour`):
el árbitro actuó EXACTO en las 5 piezas del conflicto (`ViewPlan +Superior`, traza atribuida),
receta viva en las 12, resolución explicable por vista (`viewplan_resolucion` en cada informe), y
**gate R1 OK — 80·70·87·82, la línea base EXACTA**. El contraste que lo dice todo: la
sustitución-parche de la 98ª suspendió este mismo gate (Fijacion 80 Doc 85→68); el árbitro añade
la MISMA vista Required y **Fijacion 80 mantiene Doc 85→85**. Criterios de la 14ª entrega TODOS
cumplidos (required_preserved=YES · preferred_applied=YES · 0 mutaciones posteriores · gate OK).
Flag **OFF a la espera de la orden de adopción** (disciplina P1.b). Siguiente: 100.4 (trazas de
chapa y estructura) antes de declarar «autoridad única».

**100.4 ✅ EL MAPA DE CHAPA Y ESTRUCTURA** (misma tarde; corridas `20260803_134224` canario ·
`20260803_135118` Soportación): traza `[Composicion]` extendida a las DOS rutas que faltaban —
chapa (planned = clasificación Flat/Bent/Complex) y estructura (snapshots planificada →
Perfil/Política → poda persistida → secciones, cruzados con la hoja GUARDADA; toda resta sin
etapa sale como `???`). **Validación: 45/45 planos con score idéntico a sus bases** (`_124353` ·
`_125543`) — observación pura. Resultados: **chapa = la ruta limpia** (1 mutación en 18 planos:
P008 `Escalada +Desarrollo B`; detalles agresivos armados 3 veces por `escalada-chapa`, 0 por el
bucle QA) · **estructura = autoridad repartida POR TERRENO** (Soportación: `Perfil/Politica
−Superior` 10/10, era el PERFIL — sin `consumo_delineante`; canario: `PodaTardia −Trasera` en
E01·E02·E03 y el conjunto la conserva) · **0 `???` en 45 planos** — no hay decisores fuera del
mapa. Las 12 piezas de Soportación REPRODUCEN exacto el cruce de la 100.2 (`Receta −Superior ·
−Trasera`). Corrección de método sobre la marcha: la etiqueta «Politica» afirmaba más de lo
medido → el código emite `Perfil/Politica` desde ya (las 2 corridas de hoy llevan la etiqueta
vieja). Detalle completo: AUDITORIA_AUTORIDAD §FASE 100.4. Build 0/0 · suite 79 · sin commits.

**16ª-17ª entregas (misma tarde) — el recorrido congelado y el giro a fabricación**: la lectura
del usuario sobre la 100.4 («no unificar todo indiscriminadamente: unificar el CONTRATO, no
reescribir los generadores» · «authority_conflict=no NO demuestra autoridad única» · la pregunta
correcta: *¿por qué Perfil/Política tiene permiso para eliminar una vista requerida?*) fija el
orden 100.3-adopción → 100.5.1-6 → 100.6, y después el giro: propósito por vista → P100 canario
de composición → matriz de cobertura → DimensionPlan → solo entonces Layout. Ejecutado hoy:
· **Check 2 de la adopción 100.3 ✅** (`20260803_142824` vs `_134224`): árbitro ON e INERTE —
  25/25 scores idénticos, 0 `ViewPlan +`, resolución explicable; flag DEVUELTO a OFF (reversible
  hasta la orden; falta el check humano: las 5 piezas de `_130913`).
· **100.5.1 ✅ + 100.5.2 ✅**: `Core/Layout/CompositionPlan.cs` — el modelo de la composición
  decidida ANTES del layout (Views R/P/O · Primary · Secondary · Auxiliary · Detail · Suppressed
  · **Purpose por vista** (17ª: `define_form`/`define_holes`/… — «esta vista existe porque
  necesito representar X») · Constraints · Reasons · AuthorityTrace), inmutable, con la frontera
  como CONTRATO: complementación permitida y registrada · supresión de un Required ⇒
  `AuthorityConflict=YES` con la contradicción en la traza, jamás silencio · dominancia de P100
  expresable sin coordenadas. Alimentado desde `ViewPlanner.Resolve` (`FromResolution`). NINGÚN
  generador lo consume (candidato a frontera, no autoridad única). Suite **80 bloques** (el
  nuevo: el caso real de Soportación + caso C como contrato + P100 + inmutabilidad).
· **P100 promovido a canario de COMPOSICIÓN** (FICHAS_CANARIOS): triple cruce
  Motor/CompositionPlan/Delineante — la columna del delineante queda en el §7 del usuario
  (0 ficheros `*P100*` en 227_idw: no hay plano humano que leer).
Congelado de la 17ª intacto: LocalPressure · HeatMap · P1.b · QaActionLoop · P2/P3 · reglas
por-plano · PodaTardia · optimizadores nuevos. Build 0/0 · suite 80 · sin commits.

**18ª entrega (misma tarde) — PLAN_GOBIERNO_AUTORIDAD.md**: los 5 problemas del usuario
(autoridad fragmentada · acota-de-menos · complejidad sin gobierno · COM inestable · QA vs
Behaviour) COTEJADOS punto por punto contra AUDITORIA/PENDIENTES/planes y el código, con cada
elemento marcado ✅/🟡/⛔/🔴/🧊 y su evidencia. Los hallazgos del cotejo: el «ViewAuthorityEngine»
pedido YA nace por el camino disciplinado (Resolve+CompositionPlan+100.5.3-6 — 5 de sus 6
métricas ya existen y se miden) · el «Delta-1 de cotas faltantes» es ALIGN-A5 re-priorizado
DESPUÉS de matriz de cobertura y DimensionPlan · del gobierno ya existe el embrión (mapa vivo +
gate 6 preguntas + detector) y falta el inventario de MUERTE de módulos · de los 5 watchdogs, 2
existen (F28) y PERF-5 cubre el plano entero · las métricas del delineante van
observación→eje→gate con R1 vigilando y DESPUÉS de 100.5.x (no se cambia al juez a mitad de
A/B). El plan cierra con EL ORDEN ÚNICO (17ª+18ª fundidas, 12 pasos). Sin commits.

**Auditoría F1·F2·F5·F7 contra el código (petición del usuario, misma tarde)**: los cuatro son
🟡 PARCIALES y ninguno completo; los bloqueos declarados en la tabla F siguen VIGENTES —
verificados en el código, no en los .md. F1: datum funcional GRUESO ✅ (`DatumSelectionEngine` +
caras montaje/apoyo), el fino mecanizada-vs-corte sin señal por cara. F2: cajera CILÍNDRICA ✅
(85ª-bis) y simetrías de relación ✅; rectangular y fillet cóncavo ⛔ (los propios motores lo
declaran: lazos de aristas). F5: las 3 métricas catalogadas pero **NotAvailable** en el
colector; ⭐ hallazgo — la señal de «información exclusiva por vista» YA existe y se consume
(aristas exclusivas del `DecideMuteViews`): cablear `view_unique_information_pct` es lo más
barato de la fila. F7: base ✅ (`EngineeringReasoningEngine` por grado+portante); `ProductNode`
sigue sin bbox ni cadenas ⇒ ampliación bloqueada tal cual declara el propio motor; si se retoma,
que alimente `CompositionPlan.WithPrimary`, no otro decisor. Filas de PENDIENTES §F actualizadas
con la evidencia.

**19ª entrega (misma tarde) — `ViewAuthorityEngine` IMPLEMENTADO** (`Core/Layout/`, suite **81
bloques**): la autoridad de resolución que unifica TODAS las señales tipadas (grid · receta ·
perfil/política · Required de features · propuestas de poda · info exclusiva del snapshot · E9 ·
dominancia del reasoning · propósitos · simetría · suelo) y produce UN `CompositionPlan` con
traza completa. Reglas: Required nunca en silencio · el perfil INFORMA (un Required vetado se
conserva con conflicto resuelto — la respuesta implementada a la pregunta de la 16ª) · la poda
PROPONE y el engine juzga con 3 vetos declarados (Required=caso C · información exclusiva>0 —
la Trasera de 24 aristas — · suelo 97ª) · E9 subordinado · P100/propósitos/simetría estampados.
Test de consistencia: `engine ≡ ViewPlanner.Resolve` en el caso de las 12 piezas. **Sin
consumidores en producción** — es la autoridad CANDIDATA; las rutas se conectan en 100.5.3-6 con
A/B y gate R1. F1/F2/F5/F7 tienen ya su consumidor declarado (señal tipada cada uno; PENDIENTES
§F apunta a ellas). `baseline` excluido a propósito (es DimensionPlan, no vistas). Diseño
completo: PLAN_GOBIERNO_AUTORIDAD §19ª. Build 0/0 · suite 81 · sin commits.

**⚡ 100.3 ADOPTADA (03-08 tarde, orden del usuario tras su inspección visual)**: el veredicto
sobre las 5 piezas de `_130913` — «la Superior aporta y debe estar (Required por geometría; el
árbitro hizo lo correcto añadiéndola) · la Lateral no sobra (espesor, posición vertical de
taladros; el humano la conserva) · **la Frontal SÍ sobra** (sin información exclusiva; el humano
compone Right+Top) — pero quitarla NO es tarea del árbitro: es propuesta de supresión para el
CompositionPlan». `EnableViewPlanArbitration = true` (evidencia completa: A/B `_130913` gate R1
exacto + no-regresión `_142824` inerte + ojo del usuario). Corrida de confirmación pendiente de
que Inventor quede libre.

**100.5.3 IMPLEMENTADO tras `EnableCompositionAuthority` (OFF — su A/B pendiente)**: la ruta de
pieza compone vía `ViewAuthorityEngine` — receta=Preferred · taladros=Required · **suelo 2** (el
veredicto: la composición humana es de 2 vistas) · y el peldaño POST-COTAS propone la supresión
de las mudas (0 cotas por ancla, clasificadas como pidió el usuario) que el engine juzga contra
la información exclusiva del snapshot; si acepta, la vuelta se repite en el MISMO tamaño con la
composición decidida. `[ViewAuthority] planned→resolved` en log/Statistics y la traza
`[Composicion]` vigila mutaciones POST-resolución (criterio 100.5.4: cero; toda resta posterior
sale como `??? (¡POST-resolución!)`). Los mutadores históricos (árbitro suelto · reposición de
taladros · E9) quedan FUERA de la vía: son señales. Suite 81 verde; A/B en Soportación con gate
R1 = el siguiente disparo.

**⚡ ADOPCIÓN 100.3 CONFIRMADA EN CORRIDA** (`20260803_152139`, Inventor recién libre): 20/20
scores IDÉNTICOS a `_130913` · árbitro exacto en las 5 (`ViewPlan +Superior` ×5) · **gate R1 =
línea base EXACTA (80·70·87·82, −0 en los 4 ejes)**. Nota de método: `--banco` no aplica a
corridas de solo-Soportación (el banco se regeneró desde el canario; exit 1 «planos no
listados» es esperable, no fallo).

**⛔ A/B 100.5.3 NEGATIVA Y REVERTIDA** (brazo B `20260803_153130` vs A `_152139`): el gate R1
disparó (exit 3) — **Document 70→69 · Layout 82→80** con score neto +4 (17/20 idénticos;
+4/+2/−2 en 3 planos): el patrón score-sube-Behaviour-baja, otra vez. ⭐ **La causa, AISLADA por
la traza**: la parte del engine es CORRECTA (las 5 piezas del árbitro idénticas al brazo A ·
`Autoridad −Trasera` atribuida · **0 mutaciones POST-resolución** — el criterio 100.5.4 se
cumplió) — lo que regresa es la **RE-PLANIFICACIÓN de rejilla** para las 12 piezas recortadas
por receta: el brazo A FILTRA dejando las celdas originales; la vía B re-repartía la hoja.
**El reparto de hoja es una decisión de SheetPlan (100.6), no un efecto colateral de conectar
autoridad.** Y el segundo dato: **la propuesta post-cotas no disparó** (0 vistas mudas por
ancla — la Frontal LLEVA cotas porque el dedup le asigna por importancia) ⇒ suprimir la Frontal
(el veredicto visual del usuario) exige REASIGNAR sus cotas a Superior/Lateral = **DimensionPlan
(paso 10)**, exactamente la frontera que la 17ª ya había señalado. Flag revertido; condiciones
de re-prueba en el comentario del flag y en PLAN_GOBIERNO. Build 0/0 · suite 81 · sin commits.

---

## 100ª-bis (2026-08-04) — 20ª entrega: baseline congelado y la matriz de cobertura sembrada

La lectura del usuario sobre la A/B negativa fija el rumbo: el problema está DESPUÉS de la
autoridad (en cómo la rejilla recompone — SheetPlan) y **la Frontal no se puede apagar** (sus
cotas tienen que ir a algún sitio = DimensionPlan). **Baseline CONGELADO** (arbitration ON ·
authority OFF, no se reabre) y secuencia fijada: matriz de cobertura → DimensionPlan →
reasignación → solo entonces cae la vista redundante — con el criterio-contrato: *«todas las
cotas necesarias de Frontal pueden representarse equivalente-o-mejor en Lateral/Superior»* se
DEMUESTRA fila a fila, no a ojo.

**Hecho (04-08): paso 9 sembrado** — `InformationCoverageEngine` en Core (agujeros por Ø ·
espesor · envolvente por eje → vista/cota/referencia necesarias → Covered/Partial/Missing/
NoSignal con evidencia declarada; emparejamiento por VALOR al 1 % declarado como heurística —
la asociación real sigue siendo F5) + bloque de suite (**82**). Sin consumidores: el cableado
`[Cobertura]` observacional en corrida y el DimensionPlan (paso 10) son la siguiente fase.
Build 0/0 · suite 82 · baseline verificado tras el reinicio (e507f05 · 68 ficheros · flags
correctos) · sin commits.

**Hecho (04-08, «hazlo»): pasos 9-10 cableados y sembrados** — `[Cobertura]` observacional en
`PartDrawingBuilder` (holes3d + vista redonda + envolvente + espesor + valores de cotas finales
por `EffectiveModelValue`; log + `cobertura_informacion`/`cobertura_sin_cubrir` en Statistics,
score intacto) · **`DimensionPlanner` en Core** (paso 10, semilla): la matriz → cotas
PLANIFICADAS con vista/referencia/motivo (la lista del «Delta-1»), déficits de composición
DECLARADOS, y **el criterio-contrato de la Frontal EJECUTABLE** (`TrySuppressView`: solo cae la
vista que ninguna característica exige y con lo flexible alojado con motivo; la Superior queda
protegida por los taladros que la exigen — caso de suite). Corrección medida sobre la marcha: la
fila del espesor decía `Lateral/perpendicular…` como vista exigida y no casaba con la
composición (falso déficit) → vista canónica `Lateral`, el matiz a la referencia. Suite **83**.

**⚡ COMMITEADO Y PUSHEADO: `796ff97`** (04-08, orden del usuario) — las tandas 96ª-100ª-bis
completas (72 ficheros, +11.249/−2.404), incluye el push del `e507f05` que llevaba desde la 96ª
sin publicar. ⚠️ El hook de pre-commit saltó la CI a propósito (corrida de cobertura del canario
en vuelo, regla 50ª): **`.\tools\CI.ps1` pendiente al quedar Inventor libre**.

**Corrida de LECTURA de cobertura (canario `20260804_091335`) ✅ + primera corrección medida**:
25/25 scores idénticos a `_142824` (el cableado es observación pura) y las matrices `[Cobertura]`
vivas en los 25 informes. ⭐ La primera lectura ya corrigió la herramienta: en P100 la matriz
decía «agujero Ø300 sin cubrir» y el QA real (`cobertura_agujeros_pct=100`) lo refutaba — el
emparejamiento solo-Ø era CIEGO a las cotas RADIALES (R150). **v1.1 el mismo día**: valor o
mitad-como-radio, con la evidencia declarándolo («como RADIO»); suite 83. Las filas de
envolvente sin cubrir quedan como señal real a re-leer con la heurística nueva.

**CI FORMAL tras el commit (la pendiente del hook) — verde salvo el PRECIO DECLARADO**: build
0/0 · suite completa OK · detector 37 flags/29 docs OK · **banco: REGRESIÓN en exactamente los
4 planos DECLARADOS de la orden de la tabla** (P010 75/94 · P004 94/98 · P012 98/100 · P022
85/90 — las magnitudes de la 99ª, ninguna nueva; mejoras: P011/P016/P021) · framework 24
pass / 7 fail, los fails agrupados en el mismo precio declarado (+ P006 SimilarityCost 457,9 vs
≤440 a vigilar). La decisión del usuario de la 99ª sigue abierta: re-referenciar banco ·
reactivar tabla · o esperar al SheetPlan.

**Re-lectura del canario con la v1.1 (`20260804_093039`) ✅**: 25/25 idénticos (tercera vez que
la instrumentación demuestra ser inocua en el canario) y **la corrección validada con dato**:
P100 pasa de «Ø300 sin cubrir» (falso, refutado por el QA) a «parcial (como RADIO)» — y lo que
queda es la señal REAL y accionable: **envolventes X/Z (316 mm) del anillo SIN cota de tamaño
total** — la primera fila legítima de la lista «Delta-1» del DimensionPlan.

**Los dos paralelos de la 18ª ejecutados (sin tocar salida)**: `tools\Watchdog-Corrida.ps1`
(el F28 extraído a herramienta: log parado ≥N min Y sin Inventor.exe → exit 998; con Inventor
vivo jamás mata — ahora protege CUALQUIER corrida, no solo las nocturnas) ·
**`view_unique_information_pct` CABLEADA** (F5: sale de la lista NotAvailable del colector y se
calcula del snapshot — % de ortogonales con ≥1 arista exclusiva; sin EdgeKeys se declara).
Suite 83 verde.

**`[DimensionPlan]` observacional implementado** (paso 10 cableado a lectura): por plano, el
plan desde la matriz (déficits incluidos) + **el veredicto de supresión por información de CADA
ortogonal junto a su colocación real** (cotas por ancla) — las dos columnas del
criterio-contrato: cuántas cotas habría que MOVER y si la información lo permite. A verificar
en las corridas siguientes (canario + Soportación).

**Lectura de Soportación con v1.1 + métrica F5 (`20260804_093923`) ✅**: 20/20 idénticos a
`_152139`. Las matrices de las piezas del árbitro: **Placa 80 · Fijacion 80 · Placa viga =
cobertura COMPLETA** (3 cubiertas + Ø parcial — solo falta la asociación de posición, F5);
**Placa Riostra: envolventes Y/Z (148,5 mm) SIN cubrir** — segunda entrada legítima del
«Delta-1». Y la métrica nueva HABLA con el veredicto visual: **las piezas del conflicto dan
`view_unique_information_pct = 66,7 %`** (una de sus 3 ortogonales sin información exclusiva —
la Frontal del veredicto del usuario, ahora con número); los montajes dan 100 % (cada vista
enseña algo propio) y la arandela DIN 125 da 0 % (simetría pura: ninguna vista aporta aristas
exclusivas — la candidata natural a composición mínima).

**⭐ CORRIDAS DE VEREDICTOS (`20260804_094827` Soportación · `_095532` canario) — el
criterio-contrato de la Frontal, MEDIDO por plano** (45/45 scores idénticos, cuarta y quinta
demostración de inocuidad):
· **Fijacion 80**: `Superior: 7 cotas · NO suprimible (los taladros la exigen)` — protege
  exactamente lo que el usuario dictó · `Frontal: 5 cotas · suprimible POR INFORMACIÓN = SÍ,
  con 3 flexibles con destino declarado` — las DOS columnas del contrato: la información lo
  permite y hay 5 cotas que MOVER (la reasignación es el trabajo real).
· **P100**: Superior protegida (4 cotas + exigida) · Trasera 1 cota · 3 required planificadas
  (posición del Ø + envolventes X/Z del anillo).
· ⚠️ **REFUTACIÓN HONESTA cazada por el propio instrumento**: `Lateral: suprimible=SÍ`
  CONTRADICE al humano (la conserva para el ESPESOR). Causa: la matriz v1 no modela «espesor de
  pieza no-chapa» como característica que EXIGE vista (solo chapa lleva fila de espesor; la
  envolvente es flexible). **El gap es la siguiente característica a modelar** — hasta entonces,
  ningún veredicto «suprimible» de la matriz se ejecuta (observación, como todo).
Estado final del día: build 0/0 · suite 83 · 5 corridas de lectura con 0 desviaciones de score ·
todo lo nuevo tras el commit `796ff97` SIN commitear (esperando orden).

**⭐⭐ 21ª ITERACIÓN («realízalo») — LA REFUTACIÓN DE LA LATERAL, RESUELTA POR MODELO** (corridas
`20260804_101449` Soportación · `_102155` canario; 45/45 idénticos — 6ª y 7ª demostración de
inocuidad): la matriz gana **vistas-permitidas-POR-EJE** (`CoverageRow.AllowedViews`; Frontal/
Trasera→X-Z · Lateral→Y-Z · Superior→X-Y) y la característica **«espesor de placa» para
no-chapa** (proporción mediana:mínima ≥4, parámetro declarado). El veredicto de supresión pasa a
la regla honesta: *una vista solo cae si NINGUNA característica queda huérfana* — y bloquea a la
ÚLTIMA vista compuesta que muestre cada eje. **El resultado que valida el camino entero: tras
caer la Frontal, el espesor PROTEGE la Lateral por dato, y la composición mínima derivada es
Lateral+Superior — Right+Top, la del delineante humano de Fijacion 80** (caso de suite 3-bis; en
corrida, Fijacion 80 da `Frontal: suprimible → destinos Superior+Lateral · Lateral: suprimible
(con Frontal viva — hay relevo) → Superior+Frontal · Superior: NO`). La elección ENTRE los dos
pares válidos (L+S vs F+S) es preferencia del delineante — la columna del §7, no del dato.
Los veredictos llevan ya la PROPUESTA de reasignación (destinos por característica; la
asociación cota-a-cota sigue siendo F5). Suite **83** · sin commits tras `796ff97`.

**21ª-bis («continúa con el plan») — LA REASIGNACIÓN COTA-A-COTA + LA PARIDAD GEOMÉTRICA
implementadas**: (b) `DimensionPlanner.ProposeReassignments` — cada cota de la vista candidata
se asocia por VALOR (Ø-o-radio, heurística declarada) a su característica y HEREDA el destino;
las huérfanas se declaran «sin asociación (F5)» — el número exacto de lo que falta para que la
supresión sea ejecutable. Emitido como `[Reasignacion]` observacional (p. ej. «Frontal: 5
cota(s) → 3 con destino [80mm→Superior · 5mm→Lateral …] · 2 sin asociación»). (c) la vía
`EnableCompositionAuthority` gana la **paridad geométrica** que exigió la A/B negativa: conjunto
igual al recorte de la receta ⇒ celdas FILTRADAS (geometría exacta de la vía vigente);
re-planificar SOLO cuando la decisión cambia el conjunto (Required añadido = lo que ya hace el
árbitro adoptado). Suite 83 con los casos nuevos. Re-prueba en vuelo: A′ (OFF) → B (ON) →
gate R1.

**⭐⭐ RE-PRUEBA DE 100.5.3 POSITIVA (A′ `20260804_103744` · B `_104618`)**: con la paridad
geométrica, **20/20 scores idénticos B-vs-A′ · gate R1 = línea base EXACTA (80·70·87·82, −0 en
los 4 ejes) · 0 mutaciones post-resolución** · trazas con `celdas=recorte(paridad)` en las
piezas de solo-receta y `celdas=re-plan` exactamente en las 5 del Required. Lo que la v1 compró
con regresión (Doc −1/Lay −2), la v2 lo consigue GRATIS: **el ViewAuthorityEngine decide TODA la
composición de pieza sin cambiar ni un plano**. Flag OFF por disciplina P1.b — **candidato a
adopción con el criterio COMPLETO cumplido; falta solo la orden del usuario**.

**Y el primer dato de la reasignación real (A′)**: Fijacion 80 — `Frontal: 5 cotas → 1 con
destino [15mm→Superior] · 4 SIN ASOCIACIÓN (F5)` · `Lateral: 2 → 2 con destino`. La heurística
de valor mueve 1 de 5: **la asociación cota↔característica real (F5) es EL bloqueo cuantificado
de la supresión ejecutable** — 4 cotas de posición/geometría local que ningún valor de
característica empareja.

**22ª (misma tarde) — EL SEGUNDO ESCALÓN DE ASOCIACIÓN, con las tres vías descartadas por el
usuario ANTES de construir**: ❌ registrar arista en creación (las huérfanas vienen de Retrieve,
que no expone geometría del modelo) · ❌ `ModelToSheetSpace` desde Core (capa equivocada; el
snapshot YA trae la geometría proyectada) · ❌ reutilizar ALIGN-A1 (mide cobertura cota↔arista,
no asocia a taladros; puente 0-45 % en piezas). **La solución: nueva y LOCAL AL SNAPSHOT** —
una cota huérfana por valor cuyo ANCLA cae sobre un CÍRCULO COMPLETO de radio ≈ taladro (las
curvas del snapshot llevan centro/radio proyectados) es la POSICIÓN de ese taladro y hereda su
destino, con certeza declarada «N-geom» (jamás como hecho). `ProposeReassignments` sobrecargada
(anclas + círculos), el bloque del builder pasa a UNA lectura de snapshot (y de paso la
atribución por ancla sustituye el bucle COM de AnchorPoints), caso de suite nuevo. Suite 83.

**El 2º escalón (ancla-sobre-círculo) verificado y REFUTADO en su terreno** (`20260804_110258`,
20/20 idénticos): 0 asociaciones — causa de CONSTRUCCIÓN, no bug: en la Frontal los taladros se
ven de PERFIL (sin círculos); los círculos viven en la Superior, que nunca es la suprimible.
Las huérfanas de la Frontal miden ARISTAS ⇒ **tercer escalón: ARISTA COMPARTIDA por `EdgeKey`**
(la arista que la cota ancla en su vista, vista también en una superviviente, da el destino —
identidad de arista pura, sin semántica de característica).

**⭐⭐ CIERRE DE LA CADENA (corrida `20260804_111248`, 20/20 idénticos)**: Fijacion 80 —
**`Frontal: 5 cotas → 5 CON DESTINO · 0 sin asociación`** (la de 15 mm por valor; las CUATRO de
22 mm —posiciones— por arista compartida: ×2→Superior, ×2→Lateral) · `Lateral: 2→2`. Con esto,
**la composición humana es DERIVABLE de punta a punta con datos**: la Superior protegida por los
taladros · la Frontal suprimible por información Y con cada cota sabiendo adónde ir · la Lateral
protegida por el espesor en cuanto la Frontal cae ⇒ **Lateral+Superior (Right+Top)**. Lo único
que el dato NO decide —cuál de los dos pares válidos— es preferencia del delineante (§7).
La EJECUCIÓN de la supresión+movimiento sigue gateada (cambia salida ⇒ su A/B, tras la adopción
del authority). Suite 83 · 8 corridas de lectura en el día con 0 desviaciones de score.

---

## 100ª-ter (04-08, 23ª entrega) — 100.5.4-EJECUCIÓN: la supresión informada FÍSICA

**La orden**: demostrar que la cadena (DimensionPlan → reasignación → supresión) puede
EJECUTARSE sin romper el plano. Experimento MÍNIMO (nada más entra a la vez) · **primer gate =
CONSERVACIÓN documental, no el score** (cotas antes = después · 0 perdidas · Required intactas —
si falla, B falla aunque el score suba) · canario = Fijacion 80 (la cadena 5/5 ya demostrada) ·
**separado del authority a propósito** (su adopción es otra decisión; la supresión va por
`EnableInformedViewSuppression`, flag propio OFF) · y la lección conceptual: el sistema no debe
aprender «Frontal = mala» sino «una vista puede desaparecer cuando TODA su información está
cubierta y ninguna exigencia geométrica la requiere».

**Implementación (en curso, documentada por tramos)**:
· Tramo 1 ✅ — `EnableInformedViewSuppression` (OFF) + `PartSuppressedViews` en
  DrawingLayoutHelpers; la rejilla EXCLUYE la vista decidida y re-planifica para ≥2
  supervivientes (re-plan correcto aquí: la composición cambia a propósito); la traza
  `[Composicion]` atribuye `Supresion −X (informada: reasignación completa)` — nunca un hueco
  sin dueño.
· Tramo 2 ✅ — el peldaño de DECISIÓN post-cotas (una vez por plano, solo-snapshot): veredicto
  del DimensionPlanner (nada huérfano) + TODAS las cotas de la candidata con destino (cadena
  valor→círculo→arista) + suelo ≥2. **Orden de candidatas DECLARADO**: Trasera → Frontal (la
  evidencia humana) → Lateral → Superior; una cota sin destino = la vista NO se toca. Registra
  los VALORES pre-supresión y repite la vuelta (re-producción sobre supervivientes, el
  mecanismo que el arranque mínimo ya validó). `[Supresion] DECIDIDA: …` con la lista de
  destinos en el log.
· Tramo 3 ✅ — **GATE 100.5.4-A (conservación), por delante del score**: multiset de valores
  antes-vs-después; `conservacion=OK` o `FALLO · PERDIDAS=[…]` en `[Supresion] GATE` +
  Statistic `supresion_informada` (+ `supresion_conservacion_fallo=YES` si pierde) — si falla,
  B falla aunque el score suba (la orden de la 23ª, contra el patrón score↑/Behaviour↓).

**⭐⛔ LA A/B 100.5.4 — REVERTIDA POR EL GATE, CON EL MECANISMO VALIDADO AL 100 %** (B
`20260804_113352` vs A `_111248`; suite 83 antes y después; predicciones escritas antes):
· **El mecanismo, PERFECTO**: 5 supresiones decididas (403 · 405_MIR1 · 407 · 402 · 404, todas
  'Frontal', todas con destinos completos declarados) · **GATE DE CONSERVACIÓN OK 5/5** — 0
  cotas perdidas (dos piezas GANAN una: 14→15, la re-producción encontró más) · los 15 planos
  sin supresión IDÉNTICOS al brazo A (el cambio no salpica) · **Fijacion 80 físicamente en
  `applied=Lateral+Superior`** — la composición humana en el .idw — con la cadena entera
  atribuida (`Receta −S −T · ViewPlan +Superior · Supresion −Frontal`) y score 94→96.
· **El gate R1: exit 3 — Document 70→68 (⛔), Layout 82→84 (+2), Drafting +1, Behaviour =**.
  Atribución plano a plano: TODO el −2 es Fijacion 80 — que a la vez MEJORA global 91→**95**
  (cumple el umbral), layout 78→**96** (+18) y saca `agrupaciones` de sus fallos… pero su eje
  documento cae **85→68: LOS MISMOS NÚMEROS que la A/B negativa de la 98ª**, ahora con la
  composición que el humano USA (Right+Top).
· ⭐ **EL HALLAZGO ES SOBRE EL JUEZ**: el eje documento del Behaviour penaliza la composición
  humana de Fijacion 80 — algo de lo que ese eje compara (fingerprint) castiga tener 2 vistas
  como el humano. **NO se re-prueba la supresión sin entender ANTES qué compara ese eje ahí**
  (ajustar el cambio a un juez sin entender = el anti-patrón de la casa). Flag revertido con la
  historia completa en su comentario. Los scores: +2 Fijacion · +2 Riostra · **−4 Pilar
  80x80_MIR1** (el caso «la Frontal no debía desaparecer»… o el layout de 2 vistas mal
  calibrado — segundo análisis pendiente).

**⭐⭐ EL ENIGMA RESUELTO (24ª entrega, misma tarde — investigación SIN tocar nada)**: los 7
aspectos del `DocumentComparator` reconstruidos con los fingerprints crudos (medias exactas:
A=84,7 · B=68,5). **El juez NO penaliza la composición humana**: los −17 son **−14,3 del
aspecto `detalles`** (el re-produce sobre 2 vistas migró UNA cota a un detalle por umbral
natural de clúster — humano 0 detalles, `CountMatch(0,1)=0`, el aspecto entero a cero; por eso
`cotas 14→15`) **−2,4 del `balance`** (el humano es asimétrico V=32; B quedó simétrico V=100).
**Contrafactual: sin ese detalle de 1 cota, Document B ≈86 > A y el gate pasaba.** El −4 del
Pilar MIR1 es causa INDEPENDIENTE (tipo B: 2 `cruce-linea` nuevos del layout de 2 vistas; 0
detalles en ambos brazos). Observaciones sobre el juez NOMBRADAS sin corregirlo (granularidad
de `detalles` con referencia 0 · semántica del `balance` que premia parecerse a la asimetría
humana) — mide hechos reales. **La palanca de la re-prueba es el DetailPlan** (evitar la
migración en composiciones suprimidas), no el juez. Adenda completa: INFORME_100_5_4.

**⭐ LA RAMA RESUELTA (25ª entrega, mismo día — el log tenía la respuesta)**: la pregunta única
(«¿cabía la cota o el umbral la expulsó?») se responde con agravante — **el DETALLE A de
Fijacion 80-B quedó VACÍO**: creado para un clúster de 3 cotas en Lateral, la migración fracasó
al completo (guardias del migrador: identidad de arista ×2 · sin punto anclable ×3), las 3
cotas se quedaron en su vista, `detalle=0`, y el propio `[E9-geom]` lo marca como vista MUDA —
sin que nadie lo revierta. El −14,3 del juez lo causó una vista vacía. **La corrección dictada
NO es de umbral: guardia de ROLLBACK (0 cotas migradas ⇒ el detalle se revierte — el patrón
desarmar-si-la-guardia-revierte ya existente); su A/B ES la re-prueba de 100.5.4** (el
contrafactual da Document B ≈86 > A ⇒ R1 pasa). Pregunta separada del CRITERIO (el clúster de 3
en una composición de 2 vistas — umbral de densidad, PLAN_DETALLE P2) queda abierta como
análisis. La próxima sesión abre DIRECTAMENTE ahí (orden del usuario: sin re-recorrer 100.5.4).
Estado sellado de la 25ª: mecanismo ✅ · conservación 5/5 ✅ · reasignación 5/5 ✅ · composición
humana física ✅ · 15/15 no afectados ✅ · R1 ❌ (detalle vacío + balance) · DocumentComparator
✅ explicado sin defecto demostrado · Pilar −4 ✅ independiente · supresión 🔴 OFF · authority
🟡 OFF esperando orden.

**26ª entrega — LA GUARDIA DE ROLLBACK DEL DETALLE VACÍO (Tramo 1 ✅)**: la cadena causal
sellada por el usuario (cluster → Detail A → migración fracasa ×3 → 0 migradas → MUDA →
sin rollback → −14,3) dicta una guardia de CONSISTENCIA, no un ajuste del 0,35:
`EnableEmptyDetailRollback` en `PartDimensionPipeline` — tras `Migrate`, si el total migrado es
0, `detail.Delete()` (la valla y etiqueta caen con él) + `return false`: **una decisión de
creación que no se materializa no contamina el plano**. No toca el criterio del planner (P2 =
investigación separada). Build 0/0 · suite 83 · detector OK. Tramo 2 (su A/B con el «Detail
integrity gate») en vuelo: A=`_113352` (detalle vacío presente) vs B=supresión+rollback.

**⭐⭐⭐ TRAMO 2 — LA A/B POSITIVA QUE CIERRA 100.5.4 (B `20260804_120709`)**: TODOS los gates:
· **Integridad de detalles PASS**: 2 rollbacks ejecutados (Fijacion 80 y Placa 80 — el mismo
  clúster fantasma de 3 en Lateral), **0 MUDA-DETALLE en planos finales**, 1 detalle legítimo
  (con migradas) conservado.
· **Conservación PASS 5/5** (misma serie: 14→15 ·8→8 ·8→8 ·14→15 ·17→17).
· **Fijacion 80 — el resultado del proyecto**: fingerprint `ViewCount=3 · OrthoCount=2 ·
  DetailCount=0` ⇒ **documento 85 RECUPERADO** · **global 96 % (el mejor plano del comparador,
  umbral superado)** · layout 96 · score 96 · composición Lateral+Superior física. (Matiz: la
  Statistic `detalle_vistas=1` es contador acumulativo pre-rollback — anotado.)
· **No salpica**: 19/20 idénticos al brazo anterior; solo mejoran las 2 piezas del rollback
  (Placa 80 94→96).
· **GATE R1: PASA (exit 0)** — Document 70 (−0) · Layout 84 (+2) · Drafting 88 (+1) ·
  Behaviour 80 (+1). **La primera A/B de cambio real de composición del proyecto que pasa el
  gate completo.**
Ambos flags devueltos a OFF (disciplina P1.b): **la adopción del PAQUETE
(supresión informada + rollback del detalle vacío) queda GATEADA a la orden del usuario, con el
criterio técnico completo por primera vez**. P2 (por qué el planner propuso ese clúster) sigue
como investigación separada. Build 0/0 · suite 83.

**27ª entrega (04-08, tarde) — LAS ADOPCIONES + P2 ANALIZADA + CI DEL HOOK**: sesión abierta
sobre el handoff de la 26ª; los cuatro puntos del plan, ejecutados:
· **CI del hook ✅** (verde salvo el precio declarado): build 0/0 · suite 83 · detector 39
  flags/20 knobs/30 docs OK · cotejo 17 grupos 0 discrepancias · banco contra la corrida
  canario `_102155` = **exactamente los 4 DECLARADOS** (P010 75 · P004 94 · P012 98 · P022 85;
  mejoras P011/P016/P021) · framework 84 pass/6 fail — los mismos fallos agrupados en el precio
  declarado (+ P006 SimilarityCost 457,9 «a vigilar»). Ninguna señal nueva. ⚠️ Aviso operativo:
  el nivel 3 de `CI.ps1` toma la corrida más reciente — si es de Soportación, el banco (canario)
  da «25 ausentes» por construcción; pasarle `-Corrida` canario.
· **P2 RESUELTA EN ANÁLISIS ✅** (INFORME Adenda 4, sin tocar el criterio): (1) el clúster lo
  creó la PROPIA supresión — en A la Lateral llevaba 2 cotas (imposible clúster de 3); la
  reasignación (2× 22mm→Lateral) creó la concentración, por eso disparó exactamente en las 2
  piezas suprimidas; (2) la densidad NUNCA intervino — hoja al 5 % contra el umbral 0,35, que
  solo RELAJA el mínimo (3→2), **no es precondición de creación**; (3) el vecindario del 12 %
  del lado MAYOR hace vecinas casi por construcción a las lineales cortas de una vista-tira, y
  la escalada consumió el hueco de la Frontal (`DetalleHueco 0/6` al radio ampliado, detalle a
  13,4 cm del origen); (4) los miembros (lineales cortas) son los PEORES migrables — 0/3 en las
  dos suprimidas y **1/3 en el «detalle legítimo» de Placa viga**: el gate de integridad no
  cubre el fracaso parcial. Palancas listadas y GATEADAS (precondición de saturación ·
  pre-chequeo de anclabilidad · gate al fracaso parcial), cada una con su A/B futura.
· **Matiz `detalle_vistas` ✅ corregido como observación**: el rollback retira la vista de
  `_context.DetailViews` (la Statistic decía 1 con DetailCount 0 y los barridos posteriores
  iteraban una vista COM borrada). Inerte salvo rollback.
· **⚡⚡ LAS ADOPCIONES (orden del usuario)**: `EnableCompositionAuthority=true` +
  `EnableInformedViewSuppression=true` + `EnableEmptyDetailRollback=true` (el paquete, como se
  midió), cada flag con su nota ⚡ ADOPTADO; el detector cazó 3 líneas de .md diciendo «OFF» y
  se corrigieron. **Corrida de confirmación `20260804_124145` — la primera con authority y
  supresión JUNTOS en producción; predicción escrita antes (la paridad del authority no añade
  cambios ⇒ idéntica a `_120709`) y CUMPLIDA**: veredicto IDENTICAS (20/20) · 5 supresiones
  `conservacion=OK` · 2 rollbacks · 11 trazas `[ViewAuthority]` · **gate R1 ACTIVO exit 0
  (Doc 70 −0 · Lay 84 +2 · Draft 88 +1 · Beh 80)**. La composición humana EN PRODUCCIÓN; el
  ViewAuthorityEngine, punto único de la ruta de pieza.
· **Decisión del banco 99ª (usuario): ESPERAR AL SHEETPLAN** — la CI sigue «verde salvo precio
  declarado» hasta entonces.
Estado: build 0/0 · suite 83 · sin commits sobre `796ff97` (sin orden). **Siguiente: 100.5.5
(estructura al contrato — el Perfil pasa de mutador a señal) → 100.5.6 (chapa) → SheetPlan.**

**27ª entrega (continuación, tarde) — 100.5.5: LA RUTA DE ESTRUCTURA AL CONTRATO, A/B DE
PARIDAD POSITIVA — y los TRES hallazgos de las corridas**:
· **Implementación** (tras leer el mapa 100.4 y el patrón de pieza): el `ViewAuthorityEngine`
  decide la rejilla estándar con `ProfileAllowed` = el recorte del perfil (DEJA DE MUTAR:
  informa — la respuesta a la pregunta de la 16ª) y la PodaTardia como PROPUESTA juzgada
  (`DecideMuteViews` propone con sus datos; el engine acepta/rechaza con motivo). Las 3
  decisiones de paridad: celdas del recorte CONSERVADAS salvo cambio de conjunto (lección de la
  v1) · **el criterio POR NIVEL viaja en las SEÑALES** (exclusivas = criterio de conjunto; en
  montaje manda la cota y el dato se declara sin vetar — la Trasera podada de E0x lleva 11/13/4
  aristas propias y vetarla revertiría los +3/+2/+3 de la 97ª; caso 10 de la suite) · Seccion
  FUERA del contrato declarada. `EnableStructureCompositionAuthority` (flag 40 del detector).
  Detalle: ARQUITECTURA §25.2.
· **A/B POSITIVA**: Soportación B `20260804_130736` vs A `_124145` — **IDENTICAS 20/20**,
  `[ViewAuthority] estructura … celdas=recorte(paridad)`, atribución `Autoridad −Superior` ·
  canario B `_131626` vs A′ `_132653` — **IDENTICAS 25/25** (líneas clave incluidas),
  `Autoridad/Poda −Trasera` en E01-E03, conjunto 0 mutaciones. **Flag OFF por P1.b — GATEADO a
  la orden** (ver PENDIENTES).
· ⚠️ El primer control del canario (B vs `_102155` pre-adopción) DIFERÍA en P014/P100 — el
  sujeto estaba mal: el canario nunca se había re-corrido con el paquete adoptado. El brazo A′
  (flags adoptados, estructura OFF) aisló las dos causas y de paso fue la CONFIRMACIÓN
  pendiente de la adopción sobre el canario.
· **Hallazgo 1 — atribución de pieza incompleta** (pre-existente desde `_124145`): con
  authority+supresión juntos, la supresión informada sale como `??? −X (¡POST-resolución!)` en
  la traza de pieza (la rama `sAutoridad` no conoce `PartSuppressedViews`). Solo atribución;
  corrección de 1 condición, pendiente como observación.
· **Hallazgo 2 — el precio del paquete en el canario** (A′ vs `_102155`): 2 supresiones nuevas
  (P014 · P100, `Trasera`, conservación 7=7 y 10=10 OK) ⇒ **banco 4→5 rojos** (P014 96/100 por
  un cruce-línea de la re-producción) · P100 MEJORA en todo (leader 84,6→57,7 · avisos 8→3) ·
  P014 Document **+2**. Las adopciones NO regresan el Behaviour del canario.
· ⚠️⚠️ **Hallazgo 3 — el gate R1 del canario estaba ROJO sin que nadie lo supiera**: Document
  71 vs base 75 (−4, exit 3), IDÉNTICO pre y post adopción. Plano a plano: **P011 94→71 · P004
  68→54** (P018 −3 · P008 −2 · P014 +2). Prueba decisiva: la REF `20260731_141954` re-medida
  HOY da la base EXACTA (84·75·88·88, exit 0) ⇒ código de medida estable, deriva REAL de los
  dibujos entre el 31-07 y el 03/04-08 — coincide con el estado tabla-OFF, cuyo lado Behaviour
  nunca se midió (las A/B gateaban en Soportación). Decisión LIGADA al banco 99ª (esperar al
  SheetPlan).
Estado del cierre: build 0/0 · suite 83 · detector 40 flags OK · flag 100.5.5 OFF ·
adopciones 27ª intactas en producción · sin commits sobre `796ff97`. **Siguiente: orden de
adopción 100.5.5 → 100.5.6 (chapa) → SheetPlan** (que hereda el banco 99ª Y la base R1 del
canario).

**27ª entrega (cierre) — LA ATRIBUCIÓN QUE PIDIÓ EL USUARIO (la pregunta concreta, respondida
en código)**: ¿qué genera las `Trasera` POST-resolución y por qué `ViewAuthority` no es el
último escritor? — **El escritor es el EJECUTOR de la supresión informada**
(`DrawingLayoutHelpers` ~697), que corre DESPUÉS de la resolución del engine (~553); las
señales del engine llevan `PartAuthorityProposals` (mudas por ancla) pero NO
`PartSuppressedViews`: la 100.5.4 se implementó a propósito independiente del authority (23ª,
«no mezclar la adopción con este experimento») y al adoptarse los dos JUNTOS quedó como
escritor residual. La traza hace bien en marcar `???`. El arreglo de contrato (GATEADO, no
implementado): la supresión entra al engine como SEÑAL PROPIA — juez = matriz de cobertura, NO
el veto de aristas exclusivas (criterio de la 23ª); Required y suelo sí aplican — y
ViewAuthority vuelve a ser el último escritor con `mutations_after_resolution=0` y geometría
idéntica por construcción. NI MuteViewPruner NI el criterio de estructura se tocan (orden del
usuario). El informe queda SEPARADO en tres (marco del usuario): contrato (esto) · regresión
medida (P014 100→96, +3 warnings — fila propia, sin mezclar con el banco 99ª, que sigue
CONGELADO esperando al SheetPlan) · mejora colateral (P100 7→3 warnings). 100.5.5 queda
**GATEADA, no adoptada**.

**27ª entrega (cierre real, tarde-noche) — 100.5.5-R1: EL CONTRATO CERRADO, VERIFICADO**:
ejecutado el orden que fijó el usuario (paso 1 y 2 de su lista) — *no cambiar el criterio, solo
mover la decisión al authority y eliminar el segundo escritor*.
· **Implementación (3 puntos, ni `MuteViewPruner` ni el criterio de estructura tocados)**:
  `ViewAuthoritySignals.SuppressionDecisions` (señal PROPIA — NO un `PruneProposal`: su juez es
  la MATRIZ, así que el veto de aristas exclusivas no le aplica; Required y suelo sí) ·
  `ViewAuthorityEngine` §5-bis que la juzga e incorpora (`WithSuppressed("Supresion", …)`) ·
  ejecutor de `PartSuppressedViews` **subordinado** (`&& !EnableCompositionAuthority`). Suite 83
  con el caso 11 (los tres comportamientos de la señal). Build 0/0 · detector 40 flags OK.
· **VERIFICACIÓN COMPLETA — la checklist del usuario, entera** (B Soportación `20260804_141725` ·
  B canario `20260804_142652`): **gate principal `mutations_after_resolution = 0`** ✅ (0 líneas
  `POST-resolución` en las dos corridas; antes 5 y 2) · atribución `Autoridad/Supresion −X` ×5 y
  ×2 · **Soportación `Resumen_Corrida.csv` IDÉNTICO plano a plano** (el comparador solo marcó una
  línea de log: 3 relanzamientos RPC extra —bug conocido— que duplicaron un renglón de «radial
  añadida» en el Tubo; mismo plano final) · **canario IDENTICAS 25/25** · P014 y P100 sin cambio ·
  supresiones 5/5 y 2/2 con `conservacion=OK` · Fijacion 80 `vistas 3 · detalle_vistas 0`
  (Lateral+Superior) · **gate R1 exit 0 con los números EXACTOS de la adopción** (Doc 70 −0 ·
  Lay 84 +2 · Draft 88 +1 · Beh 80) · banco con los mismos 5 rojos.
  ⇒ **La propiedad buscada, demostrada: el cambio arquitectónico no alteró gratuitamente ni una
  cifra del comportamiento ya medido.**
· ⚠️ **Hallazgo 4 (GATEADO)**: el contador de dueños parte por el primer espacio ⇒
  `Autoridad/Supresion` y `Autoridad` cuentan como dos y `authority_conflict=YES` es FALSO en los
  5 planos suprimidos — la métrica que certifica lo que R1 demuestra. Corrección de 1 línea (el
  dueño es el token anterior a `/`); cambia `.quality.txt` ⇒ su corrida.
Estado del cierre de la 27ª: build 0/0 · suite 83 · detector 40 · 4 flags adoptados en
producción · `EnableStructureCompositionAuthority` OFF (paridad positiva, GATEADA) · sin commits
sobre `796ff97`. **Con R1 en verde, la 100.5.5 tiene base sólida: la orden de adopción es del
usuario (paso 3 de su lista).**

---

## 🌅 28ª ENTREGA (2026-08-05) — adopción de la 100.5.5 · la deriva del canario EXPLICADA · el detector aprende las tablas

**Apertura**: árbol intacto tras el apagado (build 0/0 · suite 83 · detector 40 · `796ff97` sin
commits encima · 25 ficheros modificados). Dos órdenes del usuario: **adoptar la 100.5.5** (con
corrida de confirmación) e **investigar P011/P004** antes de tocar la base R1 del canario.

### 1. ⚡ `EnableStructureCompositionAuthority` ADOPTADO — la ruta de estructura al contrato
Corrida de confirmación **`20260805_091923`** (Soportación) vs la R1 `_141725`:
· **`Resumen_Corrida.csv` IDÉNTICO plano a plano (20/20)** — el comparador solo señala 1 línea de
  log, por los relanzamientos RPC (8 vs 7; ruido conocido de INVENTOR_BUGS §RPC)
· **10 trazas `[ViewAuthority] estructura`** con `celdas=recorte(paridad)`
· atribución **`Autoridad −Superior`** en los planos de estructura (el Perfil ya no muta: INFORMA)
· **0 `POST-resolución`** (el contrato de la R1 se mantiene con la vía de estructura encendida)
· **gate R1 exit 0**: Document 70 (−0) · Layout 84 (+2) · Drafting 88 (+1) · Behaviour 80.
⇒ **El `ViewAuthorityEngine` decide ya DOS de las tres rutas** (pieza y estructura/conjunto).
Solo CHAPA (100.5.6) queda fuera del contrato.

### 2. 🔍 LA DERIVA DEL CANARIO, EXPLICADA (investigación ordenada por el usuario)
La pregunta era *por qué* Document del canario está en 71 con base 75 (P011 94→71 · P004 68→54).
**Causa raíz atribuida, con la cadena completa medida**:

| Eslabón | Evidencia |
|---|---|
| La **tabla de pieza** se desactivó por orden del usuario (99ª, estado EXPERIMENTAL) | `TableCount 1 → 0` en el fingerprint de TODOS los planos del canario |
| Sin tabla, la hoja de las chapas plegadas **deja de estar saturada** | log de la REF: «*Chapa plegada SATURADA: se añade desarrollo GEMELO para repartir cotas y radios*» — hoy ese renglón NO aparece en esas piezas |
| ⇒ el peldaño del **desarrollo GEMELO** deja de dispararse | **3 planos con gemelo en la REF → 1 hoy** (P004 y P011 lo pierden; P008 lo conserva) |
| ⇒ esas dos piezas pasan de `ViewCount 3 / OrthoCount 2` a `2 / 1` | fingerprints `Document` de `20260731_141954` vs `_132653` |
| ⇒ se mueven a la vez **cinco** aspectos del `DocumentComparator` | vistas · vista_principal 46→97 · ocupación 14→31 · balance 46/0→97/97 · escala (`ScaleModal` 0,46→0,20: **la moda cambia al caer la 2ª vista**, sin que nada se redibuje) |
| ⇒ **Document P011 94→71 · P004 68→54** ⇒ eje global 75→71 | `decisiones-coincidencia.csv`; los demás ejes (selección · referencias · agrupaciones · orden) **intactos** |

**No es de las adopciones** (idéntico pre y post) **ni del código de medida** (la REF re-medida con
el binario de hoy da la base EXACTA). Es el **precio Behaviour de la tabla-OFF**, que se declaró en
scores del banco (4 rojos) y cuyo lado Behaviour nunca se había medido.

⭐ **El matiz de oficio que esto abre**: en la REF el motor **coincidía en RECUENTO con el humano**
(P011: motor `VC3/Ortho2` = humano `VC3/Ortho2`) pero lo hacía con **dos vistas `Front` IDÉNTICAS**
(`OrthoOrientations:["Front","Front"]` — el gemelo duplicado). Parte de aquel Document 75 era
**coincidencia numérica sin equivalencia de contenido**. ⚠️ **No se puede cerrar el juicio**: los
`.decisions.json` del humano del 14142 son anteriores al extractor con orientaciones (deber ya
declarado en FICHAS_CANARIOS) ⇒ **re-extraerlos** y comparar orientaciones es la medida que falta.

⇒ **Consecuencia para la decisión**: la base R1 del canario y los rojos del banco 99ª **COMPARTEN
CAUSA**. Re-basar ahora consagraría el efecto de una decisión declarada EXPERIMENTAL y reversible.
**NO se re-basa**: se rehace cuando se decida la tabla (SheetPlan). Hasta entonces, gate de canario
plano a plano.

### 3. 🛡️ El detector aprende a leer las TABLAS (deuda documental D1, cerrada)
La auditoría de la 27ª cazó A MANO dos knobs falsos en la tabla §7.2 de ARQUITECTURA
(`LocalPressureCost` decía 0 con **60** real · `ComfortDepthCostPerCm` 0 con **12**) que
`Flags-Obsoletos.ps1` no veía: su disciplina excluía a propósito los números de tabla («un número
suelto cerca del nombre NO es una afirmación»). **Ahora sí lee la fila `| \`Knob\` | VALOR | …`**,
con la exclusión original respetada: una celda de DOS valores («0 / 60», la columna
vigente/default) sigue sin marcarse. **Probado por su LADO MALO, como manda la casa**:
· fila con valor falso y sin narrativa ⇒ **CAZADA** (`DimensionBudgetLimit = 120 pero el .md
  escribe = 999`) · celda «0 / 60» ⇒ **no marcada** · árbol real ⇒ **OK, 0 falsos positivos**.
⚠️ **Límite honesto**: si la fila contiene un giro narrativo (una flecha `→`, «REVERT», «antes…»)
sigue clasificándose como RELATO y no como error — pero **ahora aparece contada en la línea de
relato** («1 línea con un knob en RELATO»), donde antes era invisible del todo. El primer intento
de este arreglo **falló su propia prueba** (el patrón exigía `|` o `(` justo tras el número y la
celda real lleva «⚠️ *(» en medio): quedó corregido y re-probado.

**Estado del cierre**: build 0/0 · suite **83** · detector **40 flags OK** (con la pasada de
tablas nueva) · **5 flags EN PRODUCCIÓN** (los 4 de la 27ª + `EnableStructureCompositionAuthority`)
· sin commits sobre `796ff97`.

### 4. 🏛️ 100.5.6 — LA TERCERA RUTA AL CONTRATO (chapa): A/B de PARIDAD POSITIVA
**Diseño** (gate de 6 preguntas respondido: el decisor único de chapa era la escalada, y su
decisión —el gemelo— no estaba atribuida a ninguna autoridad): dos señales nuevas en
`ViewAuthoritySignals`, ambas nacidas de esta ruta —
· **`AdditionProposals`**: propuestas de AÑADIR vista con motivo. Productor real: el **desarrollo
  GEMELO** de la escalada (30ª), el único mutador de chapa del mapa 100.4 (`Escalada +Desarrollo B`).
· **`MaxOrthos`**: el TECHO que declara la clasificación — **Flat ⇒ 1** (la orden del usuario del
  2026-07-10: la plana conserva UNA vista y descarga en DETALLES) · **Bent ⇒ 2**.
Con eso, la regla «la plana no crece» deja de ser un `if (Kind == Flat)` en el ejecutor y pasa a
ser un DATO que el engine aplica y **explica**. Suite: caso 12 (plegada acepta · plana rechaza por
techo · el techo NO recorta lo ya compuesto: solo veta adiciones).

**A/B (B `20260805_094031` vs A `20260804_131626` — el canario con estructura YA ON, para aislar
solo el cambio de chapa)**:
· **IDENTICAS 25/25** · `Resumen_Corrida.csv` idéntico plano a plano · **0 POST-resolución**
· 1 `Autoridad/Adicion +Desarrollo B` (P008, la plegada que se satura) y **3 «Adicion RECHAZADA:
  rompería el techo de 1 ortogonal(es) que declara la clasificación»** (las planas)
· la decisión es la MISMA que tomaba el `if`, ahora atribuida y con motivo.
**`EnableSheetMetalCompositionAuthority` OFF esperando la ORDEN** (disciplina P1.b).
⇒ Con esta, **las TRES rutas tienen contrato** y las 11 señales del engine tienen productor real.

### 5. 🧭 100.6.1 — el SheetPlan arranca por OBSERVAR (su propio gate lo obliga)
El **gate de 6 preguntas** aplicado al SheetPlan responde **SÍ** a la 4 («¿existe otro decisor?»):
el tamaño de hoja lo deciden `ChooseSheetSizeAndScale` **y** el bucle de escalada, con peldaños
que se arman entre sí. La regla de la casa es explícita: *si la 4 es «sí» → no se implementa; se
consolida en observación primero*. Por eso 100.6 **no** empieza con un SheetPlan decisor sino con
`[HojaPlan]`: `elegida=<tamaño> → peldaño:… → crece→<tamaño> (conflictos=N · borde=M) → aplicada=<tamaño>
· crecimientos=N · decisor=eleccion-inicial|escalada`, más `hoja_plan`/`hoja_crecimientos` en las
Statistics. Observación pura; su validación es una corrida IDENTICAS. Responde por plano la
pregunta que el SheetPlan necesita antes de existir: **¿el tamaño lo ELIGIÓ alguien o EMERGIÓ?**
⭐ Y ya tiene su primer caso real, regalado por la investigación de la deriva: el peldaño del
gemelo **acopla la TABLA (decisión de hoja) con la COMPOSICIÓN (nº de vistas)** — quitar la tabla
cambió el número de vistas de dos planos sin que nadie lo decidiera. Es la mezcla de capas que el
SheetPlan debe romper, y está medida.

**⭐ LA PRIMERA LECTURA DEL `[HojaPlan]` (canario `20260805_095013`, IDENTICAS 25/25 — la
instrumentación es inocua)** y ya corrige una afirmación vigente:

| Dato | Medida |
|---|---|
| Tamaño decidido por la **elección inicial** (0 crecimientos) | **21 de 25 planos (84 %)** |
| Tamaño **EMERGIDO de la escalada** | **4 de 25 (16 %)** — 3 con un crecimiento, 1 con **tres** (A3→A2→A1→A0, arrancando con 17 conflictos) |
| Peldaños que intentaron evitar crecer | `layout-alternativo` ×4 · `vistas` ×2 |

⚠️ **Matiz medido a una afirmación de la 97ª**: «el tamaño de hoja EMERGE de si las cotas caben»
es cierto **solo en el 16 % de los planos del canario**; en el 84 % el tamaño lo fija
`ChooseSheetSizeAndScale` y nadie lo vuelve a tocar. La frase no era falsa —describía un
mecanismo real— pero **sobreestimaba su alcance**, y el SheetPlan se estaba diseñando contra esa
idea. Alcance honesto del dato: **un proyecto (el canario, 25 planos)**; falta medirlo en
Soportación y Depósito antes de generalizar.
⭐ Y aparece el caso que el SheetPlan debería resolver de entrada: **el plano que sube tres
tamaños** — tres pipelines completos pagados para llegar a un A0 que la elección inicial podría
haber previsto. También queda una pregunta con dato: de las 4 veces que se armó el
`layout-alternativo` (el peldaño que existe para NO crecer), **2 acabaron creciendo igual**.

### 6. ⚔️ EL GEMELO MUERE COMO FIGURA Y SOBREVIVE COMO SEÑAL (orden del usuario, 05-08)

**El veredicto del usuario**, tras leer el mecanismo: *«El gemelo duplicado no debería existir
como figura en un sistema gobernado. Como señal (100.5.6): sí — declarada, trazada, arbitrada,
rechazada por techo cuando toca. Como figura duplicada: no.»* Sus seis razones, cotejadas contra
lo medido antes de aceptarlas:

| Razón del usuario | Estado |
|---|---|
| No aporta geometría | ✅ **MEDIDO (P008)**: `Desarrollo:3c/**0p**` · `Desarrollo B:1c/**0p**` — **cero aristas propias en ambas** |
| No aporta legibilidad | ✅ **MEDIDO en este caso** (n=1): reparto **3 cotas contra 1** — una figura entera de hoja para UNA cota (el R25), disparada por **UN solo conflicto**. El patrón del detalle vacío de la 26ª |
| No coincide con el oficio | ⚠️ **NO MEDIDO**: los `.decisions.json` del humano del 14142 no llevan orientaciones (deber declarado). Queda pendiente |
| Distorsiona Document | ✅ **MEDIDO (28ª)**: cuenta como 2ª ortogonal (`["Front","Front"]`) y hacía que el motor cuadrase el recuento con el humano **por accidente** — es la mitad de la deriva del canario |
| Depende de la tabla | ✅ **MEDIDO**: 3 planos con gemelo con tabla → **1 sin ella**. Una decisión de HOJA cambiaba el nº de vistas |
| Es ruido en la autoridad | ✅ juicio arquitectónico compartido |

**La implementación, y por qué es limpia**: no se borra el gemelo — **se mata por DATO**. El techo
de la plegada pasa de 2 a **1**, así que el engine rechaza la adición SIEMPRE y el ejecutor cae en
la rama que ya existe y está adoptada para la chapa plana (**detalles ampliados**); si aun así no
cabe, la escalada crece de hoja como siempre. La señal sigue declarada, trazada y arbitrada — y si
una medida futura pide el gemelo, **vuelve subiendo el techo**, sin resucitar código. Esto respeta
la regla de la 13ª («no se elimina autoridad sin demostrar traslado»): aquí no se elimina, se
subordina a un dato.

⚠️ **DEUDA DE MEDIDA, DECLARADA CON SU NOMBRE**: va **SIN A/B por orden expresa del usuario**
(*«implementalo sin medirlo»*). Cambia la salida en las plegadas saturadas, y **hoy no afecta solo
porque el flag 100.5.6 sigue OFF**. Al adoptar ese flag se adoptan DOS cosas a la vez: el contrato
(paridad medida) y el techo 1 (sin medir). Su A/B pendiente, con gates y sujeto, en PENDIENTES
§GATEADOS. Suite 83 · build 0/0 · detector 41 OK.

### 7. 🧭 EL MAPA DE LA DECISIÓN DE HOJA, EN DOS PROYECTOS (100.6.1)

Segunda medida con `[HojaPlan]`, Soportación `20260805_101159` (**Resumen idéntico plano a plano
20/20** frente a `_091923` — la instrumentación y el techo-1 son inertes aquí: Soportación no
tiene chapa y el flag 100.5.6 está OFF):

| Proyecto | `decisor=eleccion-inicial` | `decisor=escalada` | Total |
|---|---|---|---|
| Canario `_095013` | **21 (84 %)** | 4 (16 %) | 25 |
| Soportación `_101159` | **15 (71 %)** | 6 (29 %) | 21 |
| **Los dos** | **36 (78 %)** | **10 (22 %)** | **46** |

⇒ La proporción varía por proyecto, pero **la conclusión aguanta en los dos**: en ~4 de cada 5
planos el tamaño lo fija `ChooseSheetSizeAndScale` y nadie vuelve a tocarlo. La frase de la 97ª
(«el tamaño de hoja EMERGE de si las cotas caben») describe un mecanismo real de **una quinta
parte** de los planos.

**⭐ Los dos hallazgos que este mapa regala al SheetPlan:**

1. **El umbral de crecimiento es hipersensible.** Los 6 planos de Soportación que crecen lo hacen
   con **conflictos = 0 ó 1** — uno crece de A3 a A2 con **CERO conflictos** y una sola cota «en
   el borde» (`crece→kA2 (conflictos=0 · borde=1)`). Se paga un tamaño de hoja entero —y engordar
   todo el texto— por una cota al límite. Es justo la decisión que un SheetPlan debería tomar con
   criterio en vez de por umbral.
2. **⭐⭐ El orden de capas está invertido: se paga la HOJA antes de simplificar la COMPOSICIÓN.**
   En 4 de los 6 la secuencia es `crece→kA2 … → peldaño:vistas`: la hoja crece PRIMERO y la
   supresión informada quita una vista DESPUÉS. Queda la pregunta —medible— de si con la vista ya
   suprimida habría cabido en A3. Si la respuesta es sí, el SheetPlan no solo debe decidir el
   tamaño: debe decidirlo **después** de que la composición esté cerrada.
   *(Los 5 `peldaño:vistas` de Soportación son exactamente las 5 supresiones informadas conocidas
   — la instrumentación cuadra con lo ya medido.)*

### 8. ⚡ 100.5.6 ADOPTADA — y la medida del techo 1 (lo que iba SIN medir), leída entera

**Adopción** (orden del usuario): `EnableSheetMetalCompositionAuthority = true`. **Con ella las
TRES rutas quedan bajo contrato y se CIERRA el PROBLEMA 1** (autoridad de composición
fragmentada). Confirmación `20260805_102610` vs `_094031` (el mismo canario con el gemelo aún
vivo) — y como esa corrida lleva también el techo 1, **midió de facto la A/B que iba sin medir**:

| Gate | Resultado |
|---|---|
| Contrato / atribución | ✅ 4 «Adicion RECHAZADA por techo» (las 3 planas **+ P008**, la plegada) · 0 POST-resolución |
| Conservación de cotas | ✅ P008 sigue con `finales=4` |
| ¿Crece de hoja? | ✅ **NO** — `[HojaPlan] elegida=kA3 → peldaño:layout-alternativo → aplicada=kA3`. El riesgo que se temía (crecer engorda el texto) **no se materializó**: cayó en la vía de la chapa plana (`[DetailCluster] detalles agresivos`) |
| No salpicar | ✅ 24 de 25 planos idénticos |
| **Score** | ⛔ **P008 100 → 96**: aparecen **2 `cruce-linea`** (R6 cruza R25 · R6 cruza 144,63) — sin el gemelo las 4 cotas caen en una sola figura |
| **Behaviour** | ⛔ **Document 71 → 69** · global 83 → 82 (Layout y Drafting intactos). Plano a plano: **todo el daño es P008, Document 77 → 62 (−15)** |

**⚠️ Y aquí la lectura que importa, porque la primera intuición era falsa**: NO es el espejismo de
P011/P004. Los fingerprints de P008 lo dicen:

| | ViewCount | Ortho | Balance | Ocupación |
|---|---|---|---|---|
| **Humano** | 5 | **4** | 43,6 | 16,6 % |
| Motor **con** gemelo | 3 | 2 | **46,7** | 3,0 % |
| Motor **sin** gemelo | 2 | **1** | 87,7 | 1,6 % |

El humano usa **4 ortogonales**; el gemelo (2 figuras) se le parecía más que 1, y su balance era
casi clavado (46,7 vs 43,6). ⇒ **La razón «no aporta legibilidad» era FALSA en este plano**: el
gemelo evitaba 2 cruces y sostenía el balance.

**La síntesis honesta — el gemelo era un SÍNTOMA, no la enfermedad**: la enfermedad es que el
motor documenta P008 con **1-2 ortogonales donde el delineante usa 4**. El gemelo tapaba ese
hueco con una figura REPETIDA —parecido superficial sin información nueva, que es justo lo que el
usuario señaló— y al quitarlo el déficit queda **a la vista**, no creado. Los −15 no dicen «el
plano ha empeorado»: dicen «se ha quitado el maquillaje». La cura no es devolver el gemelo, es
**dar a P008 la información que le falta** (frente de cobertura / DimensionPlan).
⇒ Decisión operativa: **el techo 1 se mantiene** (adoptado), y el déficit de composición de P008
—1 orto contra 4 del humano— queda abierto en PENDIENTES con su medida.

### 9. ⚡ S1 DEL SHEETPLAN — ADOPTADO (la hoja se decide DESPUÉS de la composición)

**La causa, localizada en el código** (no era un orden «casual»): el peldaño de vistas
(`tryGrowViews`, con la SUPRESIÓN INFORMADA dentro) vive **DENTRO del bloque
`if (fits || !canGrow)`** — es decir, **solo corre cuando el plano YA CABE**. Por eso el mapa
observó `crece→kA2 … → peldaño:vistas`: la composición no tenía forma de evitar el crecimiento.

**S1** (`EnableComposeBeforeGrow`): al no caber y poder crecer, se cierra la composición UNA vez
(bandera `composeBeforeGrowDone` — misma concesión única que garantiza la terminación del bucle),
se repite en el MISMO tamaño y solo si sigue sin caber se crece. **No cambia ningún criterio** —
ni el de supresión, ni el umbral de «no cabe», ni la elección inicial: cambia el ORDEN.

**A/B (B `20260805_104032` vs A `20260805_101159`, Soportación)** — los tres números que fijó el
usuario, más los gates de la casa:

| Medida | A | B |
|---|---|---|
| **Document** | 70 | **70 (−0)** |
| **Layout** | 84 | **84 (+2 sobre base)** |
| **Texto** (Placa Riostra) | 5,0 mm (A2) | **3,5 mm (A3)** |
| Score (Resumen plano a plano) | — | **IDÉNTICO 20/20** |
| Gate R1 | — | ✅ **exit 0** (Draft 88 +1 · Beh 80) |
| Crecimientos de hoja | 6 | **5** |

S1 actuó en 4 planos; en 3 el crecimiento seguía siendo necesario (y se hizo) y en **uno —
`11543-10-407 Placa Riostra` — dejó de hacer falta**: mismo plano, misma calidad, **una hoja
menos y texto más pequeño**. ⇒ Criterio del usuario («si mejora o se mantiene → adoptar»)
**cumplido** ⇒ **ADOPTADO**. Build 0/0 · suite 83 · detector 42.

### 10. 🔍 REVISIÓN DE LOS 9 FLAGS EN OFF (petición del usuario)

Cotejo de cada flag apagado contra su **condición de reapertura escrita** y contra lo que ha
cambiado hoy:

| Flag | Condición escrita | Veredicto HOY |
|---|---|---|
| **`EnablePrunePreLayout`** | *«si se decide preferir hoja menor»* | ⭐⭐ **SU CONDICIÓN ACABA DE CUMPLIRSE**: al adoptar S1 el proyecto ha decidido, con medida, que **prefiere hoja menor a cambio de cerrar antes la composición**. Su medida vieja (E03: 4 vueltas hasta A2 1:10 con poda tardía · **1 vuelta y se queda en A3 1:20** con la previa) es *literalmente el efecto de S1*. Costaba −1 de Document en un régimen que ya no existe (sin contrato, sin supresión informada) ⇒ **re-medir** |
| **`EnableDetailPlacementPlanner`** (P1.b) | moratoria del optimizador | ⭐ **La premisa de la moratoria se ha movido**: era *«hasta que la cadena DocumentPlan→ViewPlan→DimensionPlan→SheetPlan→Layout esté limpia»*, y hoy las **3 rutas están bajo contrato**, el DimensionPlan existe y el SheetPlan ha arrancado. Además P1.b **no es afinar el optimizador**: es el DÓNDE del detalle — capa DetailPlan, la correcta según la propia regla de capas. Positivo medido y sin adoptar (P010 75→84, leader 237→186) ⇒ **candidato real** |
| `EnableStratumPolicies` | *«tras la corrección de 1 línea por llamador»* | 🔵 barato y pendiente; sin relación con lo de hoy |
| `EnableHoleViewSelection` | — | ⚰️ **candidato a BORRADO, no a encendido**: su mitad benigna viaja como `Required` al árbitro **adoptado** ⇒ el traslado está DEMOSTRADO y la regla de la 13ª permite retirar el cadáver |
| `EnableRowContract` | bajar coste a ~800 **o** el paso 3 del reparto | ❌ ninguna hecha |
| `EnableMinimalViewStart` (E9) | re-medida con rejilla N vistas | ❌ **no reabrir**: la rejilla existe, pero su objetivo lo cubre ya la **supresión informada**, que decide con la matriz de cobertura en vez de adivinar |
| `EnableBaselineScheme` | re-diseño + corrida | ❌ no hecho |
| `EnableRecipeBudget` | techo por estrato FINO | ❌ no hecho (y el motor acota de menos) |
| `EnablePartInfoTable` | decisión del usuario | 🙋 suya — y hoy sabemos que su OFF causó la deriva del canario |

### 11. 🔧 FRENTE ABIERTO: PLEGADOS ⇒ VISTAS REQUIRED (B1→B4, orden del usuario)

**B1 — leer `smd.Bends` (observación pura) ✅ implementado**: `ProbeBendSignals` en
`SheetMetalDrawingBuilder` emite `[Plegado] pliegues=N · angulos=… · radios=…` y la Estadística
`plegado_señales`. Cada propiedad se lee **blindada por separado** (INVENTOR_BUGS: «comprobar TODO
valor devuelto por COM»), de modo que si el typelib de 2027 no expone alguna se pierde ESA y no la
lectura entera; lo que no se lee **se declara ausente** (`sin_angulo=` / `sin_radio=`), nunca se
inventa (D7). **Nadie la consume**: su consumidor sería B3.

**B2a — el hueco, medido con los datos que YA existían** (los tres pares de chapa `Bent` del
canario, humano vs motor):

| Plano (chapa Bent) | Humano | Motor |
|---|---|---|
| P004 | **3** ortogonales | **1** |
| P008 | **4** ortogonales | **1** |
| P011 | **2** ortogonales | **1** |

⇒ **El hueco es sistemático, no un caso**: el motor da SIEMPRE una ortogonal acotable en `Bent`
(el Desarrollo; la isométrica plegada no se acota) y el delineante usa entre 2 y 4.
Contexto del corpus humano (Tolvas + Depósitos, 81 planos con fingerprint): **1 ortogonal solo en
el 27 %**; el 73 % lleva ≥2 (3 ortogonales es la moda, 24 planos). ⚠️ **Alcance honesto**: esa
distribución es de TODO el corpus, no solo de chapa — el fingerprint no marca la familia, así que
**no vale como medida de chapa**; sirve de contexto. La medida de chapa son los 3 pares de arriba,
y **B2b (Tolvas y Depósito) sigue pendiente** para ampliarla.

### 12. ♻️ LOS DOS FLAGS REABIERTOS (orden del usuario) — predicciones ESCRITAS antes de medir

**(a) `EnablePrunePreLayout` — podar ANTES de colocar.**
· *Por qué se reabre*: su condición escrita era *«si se decide preferir hoja menor»*, y **S1 es
  esa decisión, ya adoptada con medida**. Además su medida vieja es del régimen de la 97ª: sin
  contrato de composición, sin supresión informada y sin S1.
· *Qué midió entonces*: no perdía cotas (2ª A/B, con el umbral de ancla ya corregido) pero
  costaba **−1 de Document** y no mejoraba el banco ⇒ «no aporta». Su mecanismo: podar antes
  libera sitio ⇒ **el plano deja de crecer de hoja** (E03: 4 vueltas hasta A2 1:10 con poda
  tardía · **1 vuelta y se queda en A3 1:20** con la previa).
· **PREDICCIÓN**: con S1 ya adoptado, parte del efecto «no crecer» **ya está capturado**, así que
  el margen de la poda previa debería ser MENOR que en la 97ª. Dos salidas posibles y las dos
  informativas: (1) sigue costando Document ⇒ se cierra definitivamente con dos medidas en dos
  regímenes distintos; (2) ya no cuesta ⇒ el −1 era del régimen viejo y el flag entra.
· *Gates*: Document/Layout plano a plano · banco · `[HojaPlan]` (¿cuántos dejan de crecer?).

**(b) `EnableDetailPlacementPlanner` (P1.b) — el DÓNDE del detalle.**
· *Por qué se reabre*: lo retenía la **moratoria del optimizador**, cuya premisa era *«hasta que
  la cadena DocumentPlan→ViewPlan→DimensionPlan→SheetPlan→Layout esté limpia»*. Hoy las **tres
  rutas están bajo contrato**, el DimensionPlan existe y el SheetPlan ha arrancado. Y P1.b **no
  es afinar el optimizador**: es el DÓNDE del detalle — capa DetailPlan, que es la correcta según
  la propia regla de capas de la casa.
· *Qué midió*: **positivo sin adoptar** — P010 75→84, leader máximo 237→186 mm.
· **PREDICCIÓN**: el efecto debería **mantenerse o mejorar**, porque las composiciones de hoy son
  más limpias que las de entonces (menos vistas mudas, sin gemelo, sin detalles vacíos). Riesgo
  declarado: P1.b mueve detalles y **el rollback del detalle vacío (26ª) ya está en producción**
  — hay que vigilar que no interactúen (un detalle bien colocado pero sin cotas migradas seguiría
  revirtiéndose, que es lo correcto).
· *Gates*: banco · gate R1 · `detalle_origin_distance` · integridad de detalles (0 vacíos).

### 13. 🚧 B1 — EL BLOQUEO DEL LECTOR, CAZADO ANTES DE CONSTRUIR B3

**Lo medido (canario `20260805_110115`, IDENTICAS 25/25 — la instrumentación es inocua)**:

| Chapas `Bent` leídas | Señal |
|---|---|
| 6 planos | `pliegues=1 · angulos=— · radios=— · sin_angulo=1 · sin_radio=1` |
| 1 plano | `pliegues=2 · angulos=— · radios=— · sin_angulo=2 · sin_radio=2` |

⇒ **7 de 7 chapas: el CONTEO de pliegues se lee (por eso funciona la clasificación
Flat/Bent/Complex) y la GEOMETRÍA del pliegue no**. Ninguno de los seis nombres candidatos
(`Angle`/`BendAngle`/`AngleValue` · `Radius`/`BendRadius`/`InnerRadius`) devolvió valor.

⭐ **B1 ha hecho exactamente aquello para lo que existía**: detectar el bloqueo **ANTES** de
construir el resolutor. Es el patrón **WELDMENT** de la 93ª-sexies —*«la señal que el resolutor
esperaba no existe»*, 0 de 180 `.iam`— pero cazado a tiempo en vez de después de escribir B3.

⚠️ **Alcance HONESTO de la conclusión** (importa para no cerrar el frente de más): lo demostrado
es que **el objeto `Bend` no responde a esos seis nombres**. Que la geometría del pliegue no
exista en el typelib de 2027 es la explicación más probable, pero **no está probada**: podría ser
que la colección devuelva un tipo distinto del esperado, o que el acceso sea por otra vía. Por eso
la sonda se amplió para registrar **el tipo y el mensaje de la excepción** — esa línea distingue
«no existe» de «existe y se accede de otro modo», que es la diferencia entre cerrar el frente y
reabrirlo por otra puerta.

**Consecuencia inmediata sobre el plan B** (orden del usuario): **B3 NO es implementable con la
señal actual** — sin el eje del pliegue no se puede decidir *qué* vista es Required, *en qué eje*
ni *cuántas* ortogonales plegadas generar. B2 sigue siendo útil (el hueco humano↔motor se mide
igual), pero no desbloquea B3.

### 14. 🔎 B1.2 — ¿ES EL EJE RECUPERABLE POR OTRA VÍA? (el paso que decide si B3 existe)

Sonda implementada y en corrida (`20260805_111233`), en dos niveles y **sin consumir nada**:
1. **Qué responde el FLAT PATTERN**: se interroga `FlatBendResults` · `BendEdges` · `Edges` ·
   `Faces` · `Body` · `PunchResults`, declarando cuáles viven y con qué recuento.
2. **Si `FlatBendResults` responde**, se interroga su primer elemento por `BendAngle` · `Angle` ·
   `BendRadius` · `Radius` · `BendDirection` · `Edge` · `BendAxis` · `Direction` · `KFactor` —
   porque si el ángulo y el radio viven ahí, **B3 es viable SIN reconstruir el eje desde las
   aristas**, que es bastante más caro.

**Los dos desenlaces posibles, escritos antes de leer el resultado**:
· **Viable** ⇒ B3 se diseña (`RequiredViewFromBends` → `Required` al `ViewAuthorityEngine`, la
  misma vía de los taladros) y el motor podrá generar ortogonales plegadas reales.
· **No viable** ⇒ escalón siguiente: aristas del flat pattern (caras adyacentes con distinto
  ángulo → dirección de la arista de plegado), que **ya es ampliación del LECTOR**. Y si tampoco,
  **el frente B se cierra como «no implementable con Inventor 2027» y se documenta igual que
  WELDMENT** — con su medida, para que nadie lo reabra sin señal nueva.

⚙️ La sonda viaja en la MISMA corrida que la A/B de `EnablePrunePreLayout` (es observación pura:
no se contaminan) — una ejecución, dos respuestas.

**⭐⭐ VEREDICTO DE B1.2: VIABLE — el frente B NO se cierra** (corrida `20260805_111233`):

```
[Plegado-B1.2] flatpattern: FlatBendResults=2 · Body=OK
[Plegado-B1.2] FlatBendResult[1]: Angle=OK · Edge=OK · KFactor=OK
```

**La geometría del pliegue existe: no en `smd.Bends`, sino en `smd.FlatPattern.FlatBendResults`.**
Cada elemento expone **`Angle`** (el ángulo que `Bend` negaba) y **`Edge`** — *la arista del
pliegue*, de la que sale la DIRECCIÓN, que es exactamente el eje que B3 necesita. No responden
`BendAngle` · `BendRadius` · `Radius` · `BendDirection` · `BendAxis` · `Direction` · `Name` ·
`DeveloppedLength`; del flat pattern responde además `Body` (y **no** `BendEdges`/`Edges`/`Faces`/
`PunchResults`, así que para recorrer aristas hay que bajar por `Body`).

⇒ **B3 DESBLOQUEADO**: `RequiredViewFromBends` es implementable con `Angle` + dirección de `Edge`.

⭐ **Y la lección de método, que vale más que el dato**: la conclusión cómoda tras B1 —«es el
patrón WELDMENT, la señal no existe en el typelib 2027»— **habría sido FALSA**. La señal existía,
en otro objeto. Lo que salvó el frente fue declarar el **alcance honesto** («lo probado es que
`Bend` no responde a esos seis nombres, no que la señal no exista») y sondear la vía alternativa
antes de cerrar. **Regla nueva: «no responde» ≠ «no existe»** — antes de cerrar un frente por
falta de señal, sondear las alternativas y declarar qué responde y qué no (INVENTOR_BUGS §Chapa).

**B1.2 confirmado en las 7 chapas** (`20260805_111233`): `FlatBendResult[1]: Angle=OK · Edge=OK ·
KFactor=OK` en las 7, con `FlatBendResults` = **2** en seis chapas y **4** en una.
⚠️ **Y ahí aparece el detalle que hay que resolver ANTES de B3**: `smd.Bends.Count` daba **1** (o
2) y `FlatBendResults.Count` da **2** (o 4) — **el doble exacto**. Lo más probable es que el flat
pattern registre un resultado por cada lado/línea del pliegue, pero **no está comprobado**:
contar pliegues con esa colección duplicaría la cuenta. Anotado en INVENTOR_BUGS §Chapa como
precondición de B3.

### 15. 🔬 COHERENCIA DE `EnablePrunePreLayout` CON EL SISTEMA DE HOY — verificada contra el código

Análisis de coherencia propuesto por el usuario, **cotejado punto por punto** (no aceptado sin
comprobar). Tres de sus seis puntos necesitan corrección, y la corrección es la parte útil:

| Afirmación | Veredicto |
|---|---|
| «Actúa ANTES del layout» | ✅ **CIERTO**: el bloque está en `DrawingLayoutHelpers:3742` y el cálculo de ocupación/layout (`ComputeDimensionArrangement`) en `:3846` |
| «Ya existe la composición informada» | ❌ **NO en esta ruta**: la supresión informada (100.5.4) vive en `PartDrawingBuilder` (**pieza**) y `prunePreLayoutLevel` **solo lo pasa `StructureDrawingBuilder`** (`:196`). Son rutas distintas: la poda previa nunca ve una composición informada |
| «Ya están decididas las Required» | ❌ **En estructura NADIE declara Required** (medido en 100.4). Los Required de taladros son de pieza |
| «Ya están suprimidas las vistas mudas» | ❌ **Al revés**: con el flag ON la poda TARDÍA no corre (`PruneMuteViews` sale con 0 si `EnablePrunePreLayout`). No es que ya estén suprimidas — es que se suprimen **aquí**, antes, en vez de después |
| «Coherente con S1» | ✅ **pero no por convivencia: por DISYUNCIÓN**. `StructureDrawingBuilder` **no pasa `tryGrowViews`** ⇒ **S1 nunca actúa en estructura**; y `prunePreLayoutLevel` solo lo pasa estructura ⇒ **PrunePreLayout nunca actúa en pieza**. **Los dos mecanismos no se encuentran jamás** |
| «No toca Required ⇒ B3 seguro» | ✅ **CIERTO, pero por accidente de rutas, no por diseño**: `MuteViewPruner` **no conoce los Required** (0 menciones en su código). Hoy es seguro porque no corre donde viven; ⚠️ **si algún día se pasara `prunePreLayoutLevel` desde la ruta de pieza, podría borrar una vista Required**. Riesgo latente, declarado |
| «Hay que vigilar el score» | ✅ y ya medido (abajo) |

⭐ **La verificación tiene confirmación EMPÍRICA en la propia A/B**: las únicas diferencias entre
brazos aparecieron en **E01 · E02 · E03** — las tres ESTRUCTURAS del canario. Ninguna pieza
cambió. El código y la medida dicen lo mismo: **el flag solo actúa en la ruta de estructura**.

**Conclusión de coherencia**: el flag es coherente con el sistema de hoy —limpia ruido antes del
layout, no toca información y no puede colisionar con S1 ni con B3— **pero su alcance es mucho
más estrecho de lo que sugería el análisis**: una sola ruta, sin Required que respetar y sin
composición informada con la que coordinarse. Eso también acota lo que puede ganar: **solo puede
ahorrar escaladas en estructura**.

### 16. 🔬 POR QUÉ BAJA E03 — la investigación, y lo que destapa sobre S1

**A/B de `EnablePrunePreLayout` (3ª medida, B `20260805_111233` vs A `_110115`)**:
· ✅ Cumple lo que promete: un plano deja de crecer y otro baja de 3 a 2 escalones.
· ⛔ Score **E01 81→79**; warnings E03 5→6 (E02 mejora 1); **Document E03 90→85 (−5)**.
· ⚠️ **Los cuatro ejes GLOBALES salen idénticos** (82·69·88·89): el −5 de un plano entre diez
  redondea a cero. *Un promedio no protege del daño concentrado* — el veredicto salió del cierre
  plano a plano, como manda la casa.

**⭐ LA CAUSA, y es contraintuitiva: E03 NO pierde por podar.** El fingerprint lo descarta —
`ViewCount 4 · OrthoCount 3` **en los DOS brazos** (la Trasera se poda igual en ambos; la
diferencia es solo *cuándo*). Lo que cambia es la ESCALA:

| E03 | Ocupación | ScaleModal | Secuencia real (log) |
|---|---|---|---|
| **A** (tardía) | 8,73 % | 0,0858 (≈1:12) | `kA3 1:20` → 1 conflicto → **crece a kA2 y RE-ESCALA a 1:10** |
| **B** (previa) | **4,46 %** | **0,0436** (≈1:23) | poda la Trasera → **cabe en kA3** → se queda **a 1:20** |
| **Humano** | **28,07 %** | **0,125** (1:8) | — |

⇒ **Crecer de hoja no era solo un coste: era lo que permitía DOBLAR la escala del dibujo.** Al
evitar el crecimiento, el plano se queda a la mitad de tamaño y ocupa la mitad de hoja — y el
delineante dibuja GRANDE (28 % de ocupación, 1:8). El daño no es de la poda: es de **no crecer**.

⇒ **`EnablePrunePreLayout` CERRADO con dos medidas en dos regímenes** (97ª y 28ª). Y con la causa
por fin entendida: no era «no aporta», era **que el crecimiento de hoja aporta**.

### 17. ⚠️ EL AGUJERO QUE ESTO DESTAPA EN LA VALIDACIÓN DE S1 (autocrítica, y es accionable)

**S1 hace exactamente lo mismo que la poda previa: evitar un crecimiento de hoja.** Y su A/B se
cerró con (a) el `Resumen_Corrida.csv` **score** plano a plano —idéntico— y (b) el gate R1
**agregado** (Document 70 −0). **Pero NO con el Document plano a plano**: el brazo A
(`20260805_101159`) no tiene `.decisions.json` extraídos, así que **el Document de `Placa Riostra`
—el plano que S1 dejó sin crecer— nunca se comparó**.

Y acabo de demostrar, en esta misma sesión, que **el eje agregado puede esconder un −5 en un
plano**. Así que la validación de S1 tiene el mismo punto ciego que este análisis ha destapado.

**Lo que sí se sabe de `Placa Riostra` en el brazo S1**: `OrthoCount 2 · ocupación 4,6 % ·
ScaleModal 0,2`. Falta su gemelo del brazo A para saber si la escala cayó como en E03.

⇒ **PENDIENTE PRIORITARIO (primero de la próxima sesión)**: extraer decisiones del brazo A
`20260805_101159` y comparar el Document de **Placa Riostra** entre brazos. Dos desenlaces:
· **Sin cambio** ⇒ S1 confirmado, y la diferencia con la poda previa es que S1 solo evita el
  crecimiento cuando la composición ya cerró (no arrastra la escala).
· **Cae** ⇒ **S1 tiene el mismo defecto** y hay que revisarlo: evitar crecer sería bueno para el
  coste y malo para el parecido, y la decisión pasaría a ser del SheetPlan con criterio propio.

⚠️ **Y la lección de método, aplicada a mí mismo**: cerrar una A/B con el eje agregado + el score
plano a plano **no basta** cuando el cambio afecta al tamaño de hoja — hay que cerrar el
**Document plano a plano**. La regla de la casa existía; el que no la aplicó entero fui yo.

### 18. 📋 CIERRE DE LA 28ª — lo adoptado, lo cerrado y lo que queda

**Adoptado y confirmado con corrida** (7 flags en producción):
| Adopción | Medida |
|---|---|
| **100.5.5** estructura al contrato | `_091923`: Resumen idéntico 20/20 · gate R1 exit 0 |
| **100.5.6** chapa al contrato + techo 1 | `_102610`: 24/25 idénticos · P008 score −4 y Doc −15 (el maquillaje retirado; §28ª-8) |
| **S1** del SheetPlan | `_104032`: score idéntico 20/20 · gate R1 exit 0 · un crecimiento de hoja ahorrado |
⇒ **PROBLEMA 1 CERRADO**: las TRES rutas de composición bajo el mismo contrato.

**Cerrado con medida**: `EnablePrunePreLayout` (3ª A/B) — **negativo, y con la causa por fin
entendida**: no era «no aporta», era que **el crecimiento de hoja aporta** (§28ª-16).

**Instrumentación nueva, toda validada IDENTICAS**: `[HojaPlan]` (100.6.1) · `[Plegado]` +
`[Plegado-B1.2]` (B1) · `plegado_señales` · el detector aprendiendo a leer tablas (D1).

**Los tres hallazgos de método que deja la 28ª**:
1. **«no responde» ≠ «no existe»** — la señal de plegado estaba en `FlatBendResults`, no en
   `Bends`; cerrar el frente por la primera lectura habría sido un error (§28ª-13/14).
2. **No todo crecimiento de hoja es un coste** — crecer para ganar escala es beneficio
   documental; la pregunta es *¿ruido o información?* (§28ª-16, regla en PENDIENTES §7).
3. **Un promedio no protege del daño concentrado** — verificado dos veces el mismo día (el −15
   de P008 y el −5 de E03, ambos invisibles en el eje agregado). Y aplicado contra el propio
   trabajo: **la validación de S1 tiene ese punto ciego y queda abierta como S0** (§28ª-17).

**Lo que queda, en orden**: **S0** (cerrar S1 plano a plano) → **B3** (Required por eje de
plegado, desbloqueado) → **B2b** (Tolvas/Depósito) → **B4** (techo) → P1.b · «PrunePreLayout 2.0»
(§1.7-ter, detrás de B3) · S2-S4 del SheetPlan (en observación) · hallazgo 4 · C1/C2 · D2/D3.
🙋 Del usuario: banco 99ª · base R1 del canario · §7 P100 · **el commit** (04 y 05-08 sin
commitear sobre `796ff97`).

---

## 🌅 29ª ENTREGA (2026-08-05, tarde) — S0 cerrado · S1.1 nacido de la medida y ADOPTADO · B3 lee los ejes · commit `d360659`

**Apertura**: por el handoff — S0 primero. Inventor libre; binario recompilado antes de lanzar
(la regla del verbo desconocido, verificada contra `Program.cs`).

### 1. 🔬 S0 — LA VALIDACIÓN DE S1, CERRADA (y lo que destapó)

Extracción `--decisiones` del brazo A `20260805_101159` (37/37) y comparación completa:
- **Los 10 emparejados: Document y Layout IDÉNTICOS +0 plano a plano** — el agregado no
  escondía nada *en lo que el comparador ve*.
- ⚠️ **Pero `Placa Riostra` — el ÚNICO plano que S1 tocó — está FUERA de la cobertura**
  (Soportación 10/20, sin plano humano): su Document no es medible en ningún brazo. La A/B de
  S1 se cerró sobre un cambio que el comparador no podía ver.
- **El fingerprint entre brazos mostró el patrón E03 EXACTO**: composición idéntica
  (Lateral+Superior+iso, 8 cotas) pero **A2 modal 0,5 (1:2) contra A3 modal 0,2 (1:5)** — el
  log lo remata: en A, al crecer, la escala SUBE de 1:5 a 1:2 (bruta 1:1); en B las vistas se
  REDUCEN por celda para caber. **El crecimiento evitado compraba 2,5× de escala.**
- ⭐ El matiz que reordena S2: el disparador de ese crecimiento era JUSTO el caso
  «hipersensible» (0 conflictos · 1 cota al borde) ⇒ **ruido e información no se separan por el
  DISPARADOR — se separan por el RESULTADO** (¿re-escala el dibujo al crecer?).

⇒ Veredicto «cae»: el único efecto medible de S1 era suprimir un crecimiento beneficioso.
**Decisión del usuario: mantener S1 (el orden de capas es correcto) y refinar el criterio (S1.1).**

### 2. 🔧 S1.1 — CINCO CORRIDAS PARA UN CRITERIO (la medida diseñó el mecanismo)

| # | Corrida | Qué enseñó |
|---|---|---|
| 1ª `_124427` | v1 (moda por valor exacto, evaluada ANTES de cerrar composición): no dispara. Sí valida el refactor: **scores 20/20 idénticos a producción con la válvula armada-sin-disparar** |
| 2ª `_125701` | v2 (moda por peldaño más cercano): tampoco — y sin traza, «no dispara» era indistinguible de «no se evaluó» |
| 3ª `_130632` | **traza `[S1.1]`** (entradas + veredicto SIEMPRE que se evalúa) → la causa raíz: pre-composición las vistas están a `[0,5·0,315·0,332]` — **0,316 es el punto medio geométrico entre los peldaños 0,2 y 0,5** (√(0,2·0,5)): cualquier criterio ahí es un cara o cruz. La compresión real a 0,2 llega DESPUÉS, en la vuelta re-planificada tras la supresión |
| 4ª `_131728` | válvula movida al momento ASENTADO (tras el repeat de S1) → dos fallos nuevos: la moda empata `[0,315·0,5]` y **esconde la vista dañada** · y un falso positivo — un plano a 1:25 creció A2→A1 por un cruce marginal de peldaño (1:25→1:20, +25 %) |
| 5ª `_133028` | **criterio final: la PEOR vista debe ganar al menos UN PASO DE HOJA** (`predicha ≥ peor × razón-de-lado`, √2 de ISO 216 — sin umbrales inventados). Dispara **1 de 7** evaluaciones (solo Placa Riostra) · rechaza el 1:25→1:20 · fingerprint final de Placa Riostra = **brazo A EXACTO** (modal 0,5 · ocupación 4,391) · **score 20/20 · Behaviour +0 plano a plano · gate R1 exit 0 con los números exactos** (Doc 70 −0 · Lay 84 +2 · Draft 88 +1) |

Implementación: `SheetEscalationPlanner.GrowthBuysScale` (Core, con sus tests — suite 83) ·
recolector COM `GrowthWouldRescaleDrawing` + traza `[S1.1]` · flag `EnableScaleAwareGrow`.

### 3. ⚡ S1.1 ADOPTADO (orden del usuario) + CONFIRMACIÓN

`EnableScaleAwareGrow = true` · confirmación **`20260805_134302`**: scores IDÉNTICOS 20/20 al
brazo B″ y la misma traza única de S1.1. El detector cazó en el acto el PENDIENTES desactualizado
(flag ON vs «OFF esperando orden») — corregido; **43 flags · 0 contradicciones**.

### 4. 🐤 CANARIO — la adopción validada plano a plano (y P021, declarado)

Corrida **`20260805_135309`** vs base `_110115` (los 7 flags de producción):
- **24/25 scores idénticos** · Behaviour **Document/Layout +0 en los 10 emparejados** · ejes
  globales **82·69·88·89 EXACTOS a los de la 28ª** (el exit 3 del gate R1 es la deriva
  pre-existente de la base desfasada, no de S1.1).
- **P021 94→92, el único movimiento — y es la válvula haciendo su trabajo**: en mitad de la
  escalada (A3→A2 por conflictos), a A2 el plano cabía COMPRIMIDO (1 ortogonal a 1:5, bruta
  0,39) → S1.1 cede → A1 a 1:2 → borde → **A0 a 1:2**. Escala ×2,5; precio: leaders 39→73 mm y
  cruces 1→3; ganancia: alineación 43→57. **NO es regresión de banco** (mismos 6 rojos
  declarados: P004·P008·P010·P012·P014·P022). ⚠️ P021 tampoco tiene par humano — **la
  cobertura del comparador vuelve a dejar fuera el plano tocado, segunda vez en un día**.

### 5. 🧭 B3-OBSERVACIÓN — los ejes de plegado LEÍDOS (y el doble recuento resuelto)

Sonda `[Plegado-B3]` (reflexión blindada, estilo B1.2) sobre las 7 chapas Bent del canario:
- ⭐ **El doble recuento de la 28ª queda RESUELTO**: `pares=si` — `FlatBendResults` da **2
  resultados por pliegue (las dos caras)**; contar pliegues = resultados/2 (o `Bends.Count`).
- **Ángulo legible por pliegue**: 360° (las chapas ROLADAS — los cilindros), 70°, 22°.
- **Eje legible**: dirección de `Edge` vía `Geometry.Direction` (LineSegment) — todas `(0,1,0)`
  en el espacio del DESARROLLO. ⚠️ Implicación de diseño para B3: ese espacio agrupa pliegues
  paralelos dentro del plano, pero el mapeo eje→vista (alas→Lateral · arco→Trasera) exigirá
  espacio de MODELO o razonar por ángulos+conteo.
- Defecto cazado y corregido: el canónico partía un par por el signo de −0,00 (×3/×1 en vez de
  ×2/×2) — clavado de casi-cero; valida en la próxima corrida IDENTICAS.
- Estadística nueva: `plegado_ejes` (viaja junto a `plegado_señales`; nadie la consume).

### 6. 🩹 MENORES CERRADOS EN PARALELO (mientras corrían las corridas)

- **Hallazgo 4** (`authority_conflict` FALSO): corregido en los TRES sitios (pieza · estructura ·
  chapa) — dueño = token antes de `/` (`Autoridad/Supresion` ≡ `Autoridad/Poda` ≡
  `Autoridad/Adicion` ≡ `Autoridad`). ✅ **VALIDADO** con corrida `20260805_140841` vs `_134302`:
  scores IDÉNTICOS 20/20 · `authority_conflict` pasa de `5 YES falsos + 36 no` a **41/41 `no`**.
- **D2**: cuerpos de los pasos 2/3/5 de PLAN_EJECUCION_98 sellados con su veredicto real ·
  cifras Behaviour pre-31-07 de PLAN_EJECUCION_94 selladas (el hallazgo cualitativo, conservado).
- **D3**: RESUMEN_98_Y_PLAN_99 sellado como foto de la 98ª.
- **CS8605 ×2** (sonda B1.2, 28ª): cazados por el `-warnaserror` de la CI — **el «build 0/0» de
  la 28ª nunca había pasado el listón real** (el hook saltó la CI por corrida activa). Corregidos.
- **CI completa**: Nivel 0 ✅ (0/0 real) · suite ✅ · detector ✅ · cotejo ✅ · Nivel 3 banco =
  los 6 rojos DECLARADOS (congelado hasta SheetPlan) — «verde salvo precio declarado», como la 27ª.

### 7. 📦 COMMIT Y PUSH (orden del usuario)

**`d360659`** sobre `796ff97` (31 ficheros, +5222/−157): todo el 04-08 y 05-08 — adopciones,
contrato de las 3 rutas, S1+S1.1, S0, sondas B1-B3, INFORME y PLAN_SHEETPLAN. *(Lo posterior al
commit — hallazgo 4, D2/D3, fixes B3/CS8605, adopción S1.1 en código — espera la siguiente orden.)*

### 8. 📕 REVISIÓN DE RETIRADA DE LOS 13 PLANES (orden del usuario, cierre de sesión)

Cotejo de TODOS los `PLAN_*.md` contra PENDIENTES §3. **Veredicto: NINGUNO retirable** (el de la
27ª, re-verificado tras los cierres de la 28ª-29ª) — acta completa en **CONTEXTO_HISTORICO
§documentos retirados**. Marcado ejecutado: **PROBLEMA 1 CERRADO** en PLAN_GOBIERNO_AUTORIDAD
(chapa ⚡ adoptada en la tabla + nota 29ª) · estado por capas en PLAN_SEPARACION (capa 4 ✅ EN
PRODUCCIÓN · capas 3/5 🟡 · capa 6 subordinada) · actualización 29ª en PLAN_LEGIBILIDAD_CHAPA
(la composición de chapa ya tiene dueño; L1 subordinado a B1-B4) · condición de reapertura de
P1.b declarada en PLAN_DETALLE_DELINEANTE.

### 9. 📐 LAS REGLAS DE MÉTODO QUE DEJA LA 29ª

1. ⭐ **La moda/media esconde la unidad dañada** — el mismo error del eje agregado, medido HOY a
   dos escalas: la moda de vistas escondía la vista comprimida (4ª corrida) como el promedio de
   planos escondía el plano dañado (28ª). La señal es siempre la PEOR unidad.
2. ⭐ **El momento de medir es parte del criterio**: pre-composición las escalas están en
   tránsito (y justo en el punto medio entre peldaños); asentadas, el mismo criterio decide sin
   ambigüedad. Medido con las corridas 3ª y 4ª.
3. ⭐ **La cobertura del comparador, tercera y cuarta vez**: Placa Riostra y P021 — los DOS
   planos que S1/S1.1 tocaron — están fuera de los emparejados. Un cambio de hoja/escala debe
   cerrarse con fingerprint entre brazos cuando el Document no existe.
4. **Un «no dispara» sin traza es indistinguible de un «no se evaluó»**: la traza `[S1.1]` con
   entradas y veredicto convirtió dos corridas mudas en el diagnóstico que diseñó el criterio.

## 🌅 30ª ENTREGA (2026-08-06, mañana) — B3: el resolutor `Required` por eje de plegado, diseñado, medido y con A/B POSITIVA en comportamiento

**Apertura**: por el handoff — B3 (diseño del resolutor; la observación de la 29ª delante).
Inventor libre; binario recompilado con `-warnaserror` antes de lanzar nada.

### 1. 🧭 EL DISEÑO — la señal de MODELO ya estaba en producción

El problema declarado en la 29ª: el eje de `FlatBendResults` vive en espacio de DESARROLLO
(todas las chapas dan `(0,1,0)`) y no mapea eje→vista. La solución NO exigió COM nueva:
**las caras CILÍNDRICAS del cuerpo PLEGADO** — que `InventorFeatureReader` lee para toda
pieza desde la 83ª — llevan el eje del pliegue en espacio de MODELO (cada pliegue = cara
interior + exterior, el MISMO emparejamiento 2-caras que los pares de la 29ª; la ROLADA es
el caso extremo: su cilindro es casi todo el cuerpo, sin rama especial).

`Core/Layout/BendViewSelector.cs` — espejo exacto de `HoleViewSelector`:
- **Regla de oficio**: el ÁNGULO de un pliegue se ve mirando A LO LARGO de su eje (el perfil).
  Convención idéntica a taladros: Z→Top · Y→Front · X→Right · `AxisAlignmentCos=0,94` ·
  oblicuos declarados sin exigir · desempate determinista Z>Y>X.
- **Discriminador pliegue/punzonado**: extensión a lo largo del eje > 1,5×espesor (un
  punzonado nunca es más profundo que el espesor; ratio en MODELO, inmune a escala — la
  lección del umbral de anclas).
- **El recuento 2-caras/pliegue como cross-check DECLARADO** (nunca bloquea).
- 10 casos en la suite (**84 bloques**) + casos 13/13-bis del `ViewAuthorityEngine`: la
  Plegada Required se compone sin conflicto, el techo rechaza al gemelo CON ella compuesta
  (**B4 validado de rebote**), y una supresión contra ella se RECHAZA con conflicto declarado.

**Emisión — la vía de los taladros**: con `EnableBendRequiredViews` (nuevo, OFF), la
decisión entra como `Required "Plegada"` al engine en resolución de PLAN (capacidad
declarada `Desarrollo+Plegada`, `MinOrthosFloor=1`) y el ejecutor la materializa ACOTABLE
con el reparto de Complex (la base de escala ya usaba ese peor caso — sin divergencia).
Con el flag OFF el resolutor corre en DRY-RUN (Estadística `plegado_required`) y la salida
es idéntica. `plegado_required_decisor` (petición del usuario) cuenta al decisor en la A/B.

### 2. 🔬 IDENTICAS (flag OFF) + observación — corrida `20260806_090107`

- **IDENTICAS 25/25** vs `20260805_135309` · banco = los 6 rojos DECLARADOS exactos ·
  build 0/0 real · detector **44 flags · 0 contradicciones**.
- ⚠️ Primer intento de comparación contra `_140841` (Soportación): la lección de la 27ª
  aplicada en caliente — la referencia se elige por PROYECTO.
- **Fix del canónico B3 VALIDADO con dato**: P008 pasa de `×3/×1` (par partido por −0,00)
  a `×2/×2 · pares=si`.
- **La observación (dry-run en las 7 Bent)**: 5 con decisión unánime (P008 eje X ⇒ Right
  con 6 punzonados filtrados y 4=2/pliegue · P002 5 caras Y ⇒ Front · P005 Y ⇒ Front ·
  P018/P023 X ⇒ Right) y **2 declaradas sin señal**: P004 (el lector devuelve cuerpo null —
  sin línea de feature recognition en el log) y P011 (las 6 cilíndricas caen como punzonado).
- ⭐ **P008 confirma que los dos espacios difieren**: eje Y en DESARROLLO · eje X en MODELO.
- 🔍 **Hallazgo de LECTOR (gateado, no tocado)**: `InventorFeatureReader` calcula
  `extensión = área/(2π·r)` — asume vuelta COMPLETA; una cara de pliegue PARCIAL de ángulo θ
  queda infravalorada por θ/2π (22° = ×16) — la hipótesis exacta de P011. Y las
  cónicas/spline se omiten (posible P004). Arreglarlo toca pasante/taladros en producción ⇒
  frente propio con su A/B.

### 3. ⚗️ LA A/B (B `20260806_091648`, flag ON) — POSITIVA EN COMPORTAMIENTO

| Gate | Resultado |
|---|---|
| Aislamiento | **20/25 idénticos**; cambian EXACTAMENTE los 5 con decisión · `mutations=0` y `authority_conflict=no` en los 5 · decisor `B3: +Plegada(...)` ×5 |
| **Document plano a plano (el juez)** | **P002 56→61 (+5) · P008 62→78 (+16) · P018 55→61 (+6)** — y los 7 emparejados NO tocados **+0 EXACTOS** (efecto atribuido, cero salpicadura) |
| Score (el precio) | P002 100→94 (3 cruces) · P008 96→92 · P005/P023/P018 sin cambio de score |
| Lo que compra | P002 (rolada Ø1000): cobertura de información **1/6 → 6/6** — el Ø y el espesor POR FIN acotados (en A el «plano perfecto» de score 100 tenía 2 cotas y 5 características sin cubrir) · P008: 4→9 cotas · leaders 92→69 mm · alineación 50→67 |
| Banco | 6 rojos declarados **+ P002 nuevo** (94 vs 100) — precio de información, mismo patrón que P014 en la 27ª |
| ⚠️ El borde | **P008 escala A3→A2→A1→A0 por CONFLICTOS (2·1·1)** — no por la válvula S1.1 (que trabajó bien: 2 evaluaciones, P021 su caso conocido) — y aún deja una cota fuera de hoja ⇒ **Layout 96→82. Es el umbral hipersensible de S2 con sujeto VIVO** |

**El patrón, otra vez y en espejo**: quitar información subía el score alejando del
delineante (94ª, S0); **añadir la información que falta BAJA el score y ACERCA** (+27 de
Document concentrados en los 3 pares tocados). El score no es el juez de la composición.

**Flag DEVUELTO a `false` · esperando la ORDEN de adopción** (la mejora es de
comportamiento; score y banco pagan — decisión del usuario). Sin commits (orden pendiente).

### 4. 📐 LAS REGLAS DE MÉTODO QUE DEJA LA 30ª

1. ⭐ **Antes de leer señal nueva por COM, mirar qué lee ya el sistema**: el eje en MODELO
   llevaba desde la 83ª en producción (cilindros del feature reader) — B3 no necesitó ni una
   llamada COM nueva, solo consumir lo existente.
2. ⭐ **La cobertura parcial se DECLARA y no bloquea**: 5/7 con señal limpia venció a esperar
   el 7/7 — los 2 huecos quedaron diagnosticados (lector) con su frente propio y gateado.
3. **El dry-run como observación previa**: la misma corrida validó IDENTICAS y produjo el
   mapa completo de decisiones sin cambiar la salida — una corrida, dos entregables.

### 5. ⚡ ADOPCIÓN (mismo 06-08, orden del usuario) + CONFIRMACIÓN + la revisión de los 5

**Orden recibida en sesión**: adoptar B3 tal como está medido — `EnableBendRequiredViews =
true` por defecto (*«el sistema normal es Bent con Required de plegado siempre activo»*),
conservar `plegado_required_decisor`, y dejar B3.1/S2 como trabajo futuro. No había rutas de
experimento que limpiar: el único condicional era el flag y el sufijo dry-run de la nota.

| Gate de adopción | Resultado |
|---|---|
| Build/suite/detector con el flag de serie | 0/0 `-warnaserror` · 84 bloques · 44 flags · 0 contradicciones |
| **Confirmación `20260806_101806`** vs brazo B `_091648` | **IDENTICAS 25/25 · 76/76 líneas clave** — lo commiteado ES lo medido |
| Banco en estado normal | **REGRESIÓN = los 7 rojos DECLARADOS exactos** (los 6 congelados + **P002 94, el 7º, precio de B3 asumido en la orden**) · 0 ausentes · P011/P016 por encima |

**La revisión de los 5 planos (por datos)** dejó el hallazgo que reordena S2:
- ⭐⭐ **P008-B aterriza EXACTO en los números del humano**: ocupación 18,2 % (humano 16,6) ·
  escala modal 0,5 = 0,5 (el brazo A estaba a 1,6 % y ≈1:12). La escalada A3→A0 «cara» compró
  el TAMAÑO DE DIBUJO del delineante ⇒ **el destino era correcto; el coste de S2/S3 es el
  CAMINO (3 pipelines), no el resultado** — S2 debe abaratar el camino sin romper el destino.
- **P002/P018**: la Plegada cierra la mitad del hueco de ortos (1→2; humano 3) y acota el Ø de
  la rolada (Ø1000 · Ø150) — pero la ocupación sigue a 2-5 % contra el 18 % humano: **el
  siguiente tramo del hueco es ESCALA, no vistas** (no crecieron; patrón E03).
- Gemelo rechazado donde disparó (P008, `plan ‖ saturación`) · P005/P023 (+vista, score
  intacto) · el +1 de P018 es `pro-*` (no gatea). ⚠️ La ORIENTACIÓN de la Plegada no se pudo
  cotejar contra el humano: sus decisions son pre-orientaciones (el pendiente conocido de
  re-extraer — ahora con un consumidor concreto).

**Y el marco de futuro quedó escrito**: `PLAN_COBERTURA_VISTAS_100.md` (30ª) captura el diseño
del usuario de la capa semántica general (datos mínimos del 3D · extracción · capas
RawModelReader/SemanticModel/ViewRules · Pasos 1-4) como **GUÍA, no implementación** — decisión
del usuario: se activa por datos, fase a fase; el Paso 1 (B3/B4) es lo adoptado hoy y el
Paso 2 (CoverageMap) es B2b, el punto de entrada de la próxima sesión.

**NUEVE flags en producción** · commit de adopción (incluye el resto de la 29ª, inseparable
del estado medido).

### 6. 🗺️ B2b — EL COVERAGEMAP DEL CORPUS (Paso 2 del plan de cobertura) + el fix del planificador

**Sujetos** (elegidos por pares humanos): Tolva polvo 1000L (`20260806_110134`, 27 planos,
18 pares) · Depósito pulmón cocederas (`_112804`, 28 planos) · canario (ya medido).

- **CoverageMap con B3 (antes de B3.1): 11/15 Bent deciden (73 %)** — canario 5/7 · Tolva 4/6 ·
  Depósito 2/2. Los 4 huecos caen TODOS en los dos modos del lector (ningún tercer modo).
- **Primera línea base de Behaviour de Tolvas**: 18 pares, Document de chapa 53-89. El hueco de
  ortos con B3: el humano usa O2-O4; el motor alcanza O2 donde B3 decide (Cartela/Boca 01/
  Virola: 1→2 de 3) y O1 donde no. **El techo O3/O4 es de S2/S3** (marco del usuario): B3 =
  *qué vista mínima hace falta para ver el plegado* · S2/S3 = *cuántas vistas de perfil hacen
  falta para que el delineante esté contento*.
- 🧹 **Fix del PLANIFICADOR (orden del usuario en sesión)**: la Tolva encolaba decenas de
  miembros VIRTUALES de factoría (`*LocalDocs*` sin fichero) como «pieza suelta» y cada uno
  quemaba reintentos + hasta 3 relanzamientos de Inventor («No existe el archivo», ~55 tandas
  medidas). `SoloConFichero` en Program.cs: se EXCLUYEN antes de numerar y se DECLARAN todos en
  el log. Validado en su sujeto: **28 excluidos · 0 «No existe» · corrida 23 min** (la
  defectuosa se mató a mitad tras ~1 h de arrastre). Inerte donde todos los ficheros existen
  (canario/Soportación/Depósito: 0 exclusiones).
- ⚠️ De paso: `Watchdog-Corrida.ps1` no arranca bajo PS 5.1 (UTF-8 sin BOM → parser roto por
  los em-dash) — tarea aparte abierta; la vigilancia de la sesión se hizo con el criterio F28
  en monitor propio. Y la MISMA trampa mordió una vez en sesión (Get-Content/Set-Content sobre
  el lector) — reparado con round-trip por línea; regla: los fuentes con acentos se editan con
  herramientas UTF-8, jamás con Get/Set-Content de PS 5.1.

### 7. 🔬 B3.1 — LOS DOS MODOS DEL LECTOR, RESUELTOS Y MEDIDOS (flag OFF esperando orden)

`EnableBendFaceReading` (lector): (1) caras CÓNICAS leídas como `FaceKind.Conical` (eje+radio
base+área; solo el `BendViewSelector` las consume — la rolada CÓNICA por fin tiene eje);
(2) extensión axial MEDIDA (vértices de las aristas proyectados al eje; la fórmula
`área/(2π·r)` asumía vuelta completa e infravaloraba una cara parcial de θ por θ/2π). Suite:
casos 11/11-bis (cono rolado ⇒ Top · avellanado corto NO vota). **A/B QUIRÚRGICA con
`--resume`** (preparación por orden del usuario: solo se regeneran los planos afectados —
carpetas `0_b31_tolva`/`0_b31_canario`, 13 planos en vez de 52).
🧹 **Esas dos carpetas se BORRARON en la 31ª** (orden del usuario, tanda de limpieza): con B3.1
**adoptado**, el brazo B **es la producción**, así que eran duplicados. Verificado antes de
borrar: el `Resumen_Corrida` de `0_b31_canario` es **IDÉNTICO** al de la confirmación
**`20260806_120426`**, que sigue en disco — el artefacto equivalente al brazo B es ese. Los
números de la A/B, abajo, no dependen de las carpetas:

| Gate | Tolva (A `_110134` vs B) | Canario (A `_101806` vs B) |
|---|---|---|
| Aislamiento | 24/27 idénticos | **23/25 idénticos** |
| Los sin-señal GANAN decisión | **Cono 1 ⇒ Top (por CÓNICAS)**: cotas 3→8 · `sin_cubrir` 4→2 (los Ø40 y la envolvente X por fin cubiertos) · score 100→87 (precio información) · **Escudo ⇒ Front**: +1 vista, score 100 intacto | **P004 ⇒ Front** (2/pliegue exacto, la rolada cuerpo-null) · **P011 ⇒ Right** (4/6 caras, grupo ⊥ declarado — el pliegue de 22° rescatado) · P011 98 = su listón EXACTO del banco |
| Los decididos NO cambian | Cartela · Boca 01 · Soporte MVE intactos · ⚠️ **Virola RE-FUNDA su decisión**: de 2 caras dudosas (Top) a las 16 caras REALES de la rolada (Right) — score 92→96, pero cobertura de Ø grandes baja (mixto DECLARADO para la adopción) | **los 5 intactos** (P002·P005·P008·P018·P023) |
| Banco | (Tolva sin banco) | **los MISMOS 7 rojos declarados, 0 nuevos** |

⇒ **CoverageMap con B3.1: 15/15 Bent deciden (100 %)**. Nota de atribución corregida en acta:
el Cono 1 era el «todo-punzonado» (su piel es cónica; solo veía 2 cilindritos ≤ espesor) y el
Escudo el «sin caras» — el diagnóstico de sesión los tenía cruzados; el fix cubre ambos.
**OFF esperando la ORDEN** — con el matiz de la Virola encima de la mesa.

### 8. ⚡ B3.1 ADOPTADO (orden del usuario) + confirmación · y S2 arranca por su gate

**Adopción**: `EnableBendFaceReading = true` EN PRODUCCIÓN — el lector ve las CÓNICAS y mide la
extensión REAL, así que **B3 decide en el 100 % de las chapas Bent medidas** (15/15). Efecto
declarado y aceptado en la orden: la **Virola** re-funda su decisión sobre las 16 caras reales
de la rolada (Top→Right, score 92→96) con su cobertura de Ø grandes a la baja — si ese plano
necesita las DOS vistas de perfil, es trabajo de S2/S3.

| Gate de adopción | Resultado |
|---|---|
| Build/suite/detector con el flag de serie | 0/0 `-warnaserror` · 84 bloques · **45 flags** · 0 contradicciones |
| **Confirmación `20260806_120426`** vs brazo B `0_b31_canario` *(carpeta ya borrada en la 31ª; su Resumen era idéntico al de esta confirmación, que es el artefacto que se conserva)* | **los 25 `.quality.txt` IDÉNTICOS** (la única diferencia es el recuento de líneas de log: el brazo B era `--resume` y su log acumula el de la corrida copiada) |
| Banco en estado normal | **los 7 rojos DECLARADOS exactos · 0 nuevos** · 0 ausentes |

⇒ **DIEZ flags en producción.** Con B3 (30ª mañana) + B3.1 (30ª tarde), la cadena de plegado
queda cerrada de punta a punta: *señal en modelo → resolutor → Required → engine → vista
acotable*, con cobertura total en los tres proyectos medidos.

### 9. 🔍 S2 — LA OBSERVACIÓN QUE EXIGE SU GATE (y la sospecha que la ordena)

Antes de tocar el umbral (doctrina «observar antes de restringir», PENDIENTES §7), se leyó el
criterio REAL en el código, y el hallazgo reordena el frente:

> `Result.NeedsMoreSpace = UnresolvedConflicts > 0 || ExhaustedCandidates > 0` — **UN solo
> conflicto o UNA sola cota «al borde» compra una hoja entera**. Y `ExhaustedCandidates` NO
> mide «no cabe»: cuenta las cotas cuyo índice elegido es **el ÚLTIMO de su lista de
> candidatos** (`current[i] == candidates[i].Length - 1`) — una posición que puede ser
> perfectamente cómoda. Esa es la explicación candidata del «crece A3→A2 con 0 conflictos y 1
> cota al borde» de la 28ª… y del camino A3→A0 de P008 (30ª).

**Implementado (observación PURA, nadie la consume)**: `DimensionLayoutOptimizer.PressureDetail`
(Core, determinista: por cota → tipo `duro`/`solape`/`borde`, coste unario y conflictos propios)
+ traza **`[S2]`** que, en el instante de crecer, declara **QUÉ cota** fuerza la hoja con su
VALOR. El criterio de «no cabe» sigue **INTACTO** — la corrida de lectura dirá si el «borde» es
presión real o un artefacto del orden de candidatos, y solo entonces se propondrá criterio con
su A/B. Sujetos vivos: P008 (A3→A0) · Virola · los hipersensibles de Soportación.

### 10. ⭐⭐ S2 LEÍDO — la observación REFUTA la hipótesis y reordena el frente

Dos corridas de lectura (`20260806_121807` Soportación · `_122838` canario), **18 crecimientos
de hoja con traza `[S2]`**, clasificados por la NATURALEZA de su presión:

| Naturaleza | Nº | Qué significa |
|---|---|---|
| **DURO** (fuera de hoja / pisa vista) | **11** | La cota no cabe de verdad — costes 4029…23146 |
| **SOLAPE** (texto contra texto) | **6** | Presión real de anotación |
| **BORDE PURO** (sin ningún conflicto) | **1** | ⚠️ El caso hipersensible: `'8mm' borde (coste 140)` compra un A3→A2 en *Marco superior* |

⇒ **El umbral hipersensible EXISTE pero es MARGINAL: 1 de 18 (5,6 %)**. La hipótesis con la que
se abrió S2 —que el criterio blando explicaba los crecimientos caros— **queda refutada por su
propia observación**: 17 de 18 crecimientos tienen presión genuina.

⭐ **El marcador que lo prueba**: los costes de las cotas «al borde» salen **[140, 140, 140,
140, 846, 1060]** — el 140 EXACTO se repite en cuatro planos distintos (es la firma de «última
posición de la lista», no de apretura), mientras las dos apretadas de verdad marcan 846 y 1060.
`ExhaustedCandidates` etiqueta igual a la cómoda y a la ahogada; ese es su defecto, y es real —
pero mueve un caso de cada dieciocho.

⭐⭐ **EL HALLAZGO QUE NADIE BUSCABA (y que sí tiene retorno): la escalada NO CONVERGE.** En los
casos caros el crecimiento **no reduce** la presión que lo motivó:
- **P008** (`'266,9mm'` fuera de hoja): **15764 → 23146 → 19923** por A2 → A1 → A0. Es la cota
  que el QA ya marcaba (*«se sale 1147 mm del borde útil»*). Tres pipelines completos contra un
  problema que la hoja no puede arreglar — y el primer salto la EMPEORA.
- El plano de las dos cotas `'1800mm'`: **12037/12188 → 11603/11573 → 16283/16773** — baja un
  pelo y vuelve a subir.
⇒ **S3 deja de ser «coste de tiempo» y pasa a ser un criterio de PARADA con dato**: si tras
crecer la presión que motivó el crecimiento no BAJA, crecer otra vez no la va a arreglar. Es
«juzgar por el RESULTADO» (la regla de S0) aplicado a la escalada, y su sujeto está medido.

**Reordenación propuesta al usuario** (decisión suya): **S3 antes que S2** — S2 mueve 1 de 18
crecimientos; S3 ataca 11 de 18 y ahorra pipelines completos. *(Al escribirse esta sección nada
estaba implementado; el criterio de «no cabe» sigue INTACTO y `[S2]` es observación pura. Lo que
vino después, en §30.11.)*

### 11. 🛑 S3 IMPLEMENTADO Y GATEADO — y el dry-run que tumbó su primer diseño

**El criterio, sin knobs** (`Core/Layout/SheetEscalationPlanner.GrowthRelievedPressure`, con sus
tests): se recuerda la **cota CULPABLE** con la que se creció y en la vuelta siguiente se
compara su coste. Baja o desaparece ⇒ alivió, la escalada sigue. Sube o se queda igual ⇒
**STOP**. Ejecutor en `DrawingLayoutHelpers` bajo `EnableGrowthStopsWhenNoRelief` (**OFF**), con
traza `[S3]` emitida SIEMPRE que se evalúa. Identidad de la cota = su **VALOR** (el mismo
emparejamiento del gate de conservación 100.5.4-A: sobrevive al borrado/recreación entre
vueltas).

⭐⭐ **LA LECCIÓN DE LA TANDA: el primer diseño era el AGREGADO, y su propio dry-run lo tumbó.**
`20260806_124659` juzgaba por pico global + recuento. En P008 el recuento bajaba (2→1: se
resolvió un solape) mientras la cota culpable EMPEORABA (15764→23146) ⇒ veredicto «ALIVIÓ», y
el criterio **solo paraba en A0, cuando ya no quedan hojas: ahorro CERO**. Es, otra vez, el
patrón de la 28ª y de S1.1 — **un agregado no protege del daño concentrado**; aquí la unidad de
juicio tenía que ser LA COTA.

**Dry-run del criterio por cota** (`20260806_125915`, flag OFF). ⚠️ La corrida murió a mitad
(Inventor reventó a las 13:03 —3ª caída del día, patrón RPC— y el proceso App cayó tras ella,
con 18 de 30 planos); se **reanudó con `--resume`**, que omitió los 18 hechos y generó los 12
que faltaban, entre ellos los dos sujetos:

| Plano | Salto | Culpable | Coste | Veredicto |
|---|---|---|---|---|
| E01 Acotado | A3→A2 | `'72mm'` | 4261→113 | ALIVIÓ |
| E01 Acotado | A2→A1 | `'103,5mm'` | 171→**(resuelta)** | ALIVIÓ |
| E01 Acotado | A1→A0 | `'307mm'` | 4077→**(resuelta)** | ALIVIÓ |
| **P008** | A3→A2 | `'266,9mm'` | 15764→**23146** | 🛑 **NO alivió** |
| P008 | A2→A1 | ídem | 23146→19923 | ALIVIÓ |
| P008 | A1→A0 | ídem | 19923→**35723** | NO alivió |
| **P011** | A3→A2 | `'1800mm'` | 12188→11603 | ALIVIÓ |
| P011 | A2→A1 | ídem | 11603→**16773** | 🛑 **NO alivió** |
| P011 | A1→A0 | ídem | 16773→**25490** | NO alivió |

⇒ **3 crecimientos ahorrados de 9** (P008 pararía en A2 · P011 en A1) y **los 3 sanos de la
estructura intactos**. **Paridad**: `Resumen_Corrida.csv` **IDÉNTICO** al brazo A `_124659` y
banco = **los 7 rojos declarados, 0 nuevos, 0 ausentes** ⇒ la observación no mueve una cifra.

⭐ **El dato que valida seguir a la COTA por encima del agregado**: en el 2º salto de la
estructura el **pico global SUBE** (171→4077) porque aparece OTRA cota, mientras la culpable
**desaparece**. El agregado solo lo dejó pasar porque el recuento bajaba — por cota se acierta
*por la razón correcta*, no por suerte.

⚠️ **Límite DECLARADO del alcance (leído en la misma corrida)**: **S3 no juzga las escaladas
donde S1.1 interviene**. P021 crece A3→A2→A1→A0 y **no recibe ni un voto**: en A2 el plano
CABÍA (S3 no juzga un crecimiento que ya resolvió el «no cabe»), el salto A2→A1 lo hace S1.1
por ESCALA —rama protegida a propósito— y ese salto **borra la memoria** de la culpable, así
que el A1→A0 no tiene con qué compararse. Su culpable `'1040mm'` fue **10412 → 12496** sin que
nadie lo mirara. Es conservador (la duda favorece al comportamiento actual), pero hay que
saberlo antes de leer la A/B.

⚠️⚠️ **LA TENSIÓN DE DISEÑO, ESCRITA ANTES DE MEDIR** (y es la que decide la adopción): la
revisión de los 5 planos de esta misma tanda (§30.5) midió que **P008 aterriza en los números
del humano precisamente en A0** —ocupación 18,2 % contra 16,6 · escala modal 0,5 = 0,5— y dejó
escrito que *«lo que queda de S2/S3 es el CAMINO, no el destino»*. **S3 tal y como está no
acorta el camino: cambia el destino a A2.** ⇒ el gate decisivo de su A/B **no es el nº de
pipelines ahorrados sino el Document de P008 y P011**. Mecánica completa: ARQUITECTURA §30.5.

### 12. ⛔ LA A/B DE S3 — CORRIDA, Y **NEGATIVA** (la predicción escrita se cumplió)

**Brazo B `20260806_133359`** (flag ON) contra **A `20260806_125915`** (producción). Orden del
usuario: *«correr la A/B tal cual y que decida el Document»*.

**El mecanismo hizo EXACTAMENTE lo diseñado** — no hay nada que arreglar en la implementación:

| Gate | Resultado |
|---|---|
| Disparo | P008 `S3-para-sin-alivio ('266,9mm' 15764→23146)` ⇒ para en **A2** · P011 ídem `('1800mm' 11603→16773)` ⇒ para en **A1** — los dos en el salto exacto que predijo el dry-run |
| Crecimientos | **14 → 11** (3 ahorrados) · hojas: 4 planos en A0/3 pasan a 2 en A0/3 + 1 en A1/2 + 1 más en A2/1 |
| Aislamiento | **23 de 25 planos IDÉNTICOS**; cambian EXACTOS los 2 que S3 tocó |
| Score | **SUBE**: P008 **92→96** (warnings 12→9) · P011 98→98 (warnings 9→7) · suma +4 |
| 🔴 **Document (el gate)** | **P008 78→69 · P011 80→78** · **los otros 8 emparejados +0 EXACTOS** · media **73→72** |
| Ejes globales | Behaviour 83 · Drafting 88 · Layout 88 — **idénticos** (el −1 de Document se diluye) |

⇒ **`EnableGrowthStopsWhenNoRelief` queda en `false`.** S3 corre la misma suerte que S2: **lo
refuta su propia medida**.

⭐⭐ **LAS DOS LECCIONES, y la segunda es la que vale:**

1. **El score subió mientras el Behaviour bajaba** — la firma exacta del daño que ya cazó la
   28ª (100.5.3-v1: score +4 con Doc 70→69, revertida). Un plano más «limpio» no es un plano
   más parecido al delineante. **Tercera vez que este patrón decide una adopción.**
2. ⭐⭐ **La predicción escrita ANTES de medir se cumplió punto por punto**, y eso convierte el
   negativo en dirección: el destino A0 de P008 era CORRECTO y **parar en seco cambia el
   DESTINO cuando lo que sobraba era el CAMINO**. ⇒ **S3 debería SALTAR, no PARAR**: si la
   escalada no va a converger, ir **directo a la hoja final en UNA vuelta** — mismo destino
   (Document intacto), dos pipelines menos. **La maquinaria ya existe** y está en el mismo
   bucle: `SALTO DE ESCALADA: la densidad predicha condena N tamaño(s) intermedio(s) — directo
   a X`. S3-v2 sería alimentar ESE salto con la señal de no-convergencia en vez de frenar.

⚠️ **Y el aviso de alcance sigue vivo para v2**: P021 escala A3→A0 sin recibir un voto (en A2
cabía y el salto por ESCALA de S1.1 borra la memoria de la culpable) — cualquier v2 que quiera
cubrir ese caso tiene que decidir qué hacer con la interacción S1.1/S3, que hoy es «no tocar».

### 13. 🗺️ C2 Y EL PLAN DE COBERTURA — el frente de chapa, medido dos veces

**C2 (PENDIENTES §1.8), la primera medida**: cruzados los `OrthoCount` de motor y humano en las
**9 chapas con par humano** (todos de la Tolva 1000L `_110134`), **el motor va por debajo en
las 9, sin una sola excepción** — Bent **1,80 vs 3,40** · Flat **1,00 vs 2,25**. ⇒ **C1 deja de
ser una hipótesis sobre P008**: el déficit es sistemático.

**Y la causa de la mitad Flat, verificada en código**: `var techo = 1` (`PartDrawingBuilder:489`)
para las DOS clases, y el techo gobierna **solo `AdditionProposals`**. La Bent llega a 2 porque
la Plegada entra como `Required` —que el engine nunca veta—; **la Flat no tiene ningún productor
de `Required`**, así que se queda en una ortogonal **por construcción**. Ninguna cantidad de
reconocimiento de pliegues lo arregla: una chapa plana no tiene pliegues. ⇒ el gate del **Paso 4
del PLAN_COBERTURA** («necesidad medida en producción») **se cumple por primera vez**.

**La precondición, ejecutada**: los **227 humanos re-extraídos con `OrthoOrientations`** (deuda
declarada desde la 28ª; copia previa en `backup/decisions_humanas_20260806/`).

⭐⭐ **Y AHÍ APARECIÓ UN DEFECTO DE MEDIDA QUE CASI DIRIGE UN DISEÑO** (la lección de la tanda).
El dato crudo: **65 % de las ortogonales del humano no son canónicas** (`X-` 34 · `Z-` 33 · `Z+`
18 · `Y+` 18 · `Y-` 15 · `X+` 7) contra un motor **100 % canónico** (45/45). La conclusión fácil
—*«el delineante usa vistas que el motor ni sabe nombrar»*— **habría sido FALSA**. La causa está
en `SnapshotReader.OrientationOf`: Inventor solo da nombre canónico con orientación EXPLÍCITA;
para una vista **PROYECTADA** —como hace el delineante su 2ª y 3ª ortogonal— devuelve
`kArbitraryViewOrientation` y el lector cae al eje dominante. El motor crea cada ortogonal como
vista BASE y nunca pasa por el respaldo. **Son dos vocabularios, no dos estilos de dibujo.**

**Sembrado (observación pura, nadie lo consume)**: `Core/Drafting/ViewOrientationVocabulary` +
sus tests (**suite 84 → 85**) — baja los dos vocabularios al **EJE de modelo** con la convención
de `Hole`/`BendViewSelector` y **no afirma el signo** (D7). El juez de Behaviour **no se toca**:
hacerlo movería cifras ya medidas y exige su propio gate.

**C2 re-medido en ejes, y el frente se parte en dos**:

| | recuento (crudo) | **ejes (comparable)** | con déficit |
|---|---|---|---|
| **Bent** n=5 | 1,80 vs 3,40 (+1,60) | 1,60 vs 2,60 (**+1,00**) | 4 de 5 |
| **Flat** n=4 | 1,00 vs 2,25 (+1,25) | 1,00 vs 2,25 (**+1,25**) | **4 de 4** |

- **La FLAT sobrevive intacta** — nada era artefacto. Frente real, con causa localizada.
- **La BENT se encoge un 37 %**: parte del hueco eran vistas del humano **repetidas sobre el
  mismo eje** (Cartela `Front,Front,Right` · Soporte MVE `Front,Front,Left,Top` · P008, cuyas 4
  ortogonales son **3 ejes**). La **Virola** pasa a **2 ejes contra 2**: coincide con el motor.
- ⚠️ Roza —**y no reabre**— la muerte del gemelo (28ª): repetir EJE no implica repetir FIGURA, y
  el extractor no lo distingue. Medida pendiente, no conclusión.

⭐ **La regla de método que deja, hermana de «no responde ≠ no existe»**: **antes de comparar dos
medidas, comprobar que hablan el mismo vocabulario.** Aquí el motor y el humano producían la
misma magnitud con dos convenciones distintas, y la diferencia parecía oficio cuando era
instrumentación.

---

## 🌅 31ª ENTREGA (2026-08-07) — el agujero del planificador · el experimento del CANTO, cerrado en negativo · commits `b655737` + `e41f9cb` PUSHEADOS

### 1. 📦 LA 30ª, COMMITEADA (y el árbol al día tras cinco commits sin pushear)

`b655737` recoge la 30ª entera (S3 medido y rechazado · vocabulario de orientaciones · C2 · la
auditoría documental de 12 ficheros). Con `e41f9cb` encima, el push llevó **5 commits** a
`origin/main` (`d360659..e41f9cb`): los tres de ayer llevaban commiteados pero nunca salieron.

### 2. 🔎 LA REGLA DEL CANTO, BUSCADA Y **NO ENCONTRADA** (y por qué eso es un resultado)

Con la tabla de los 4 pares Flat parecía escribible: en 3 de 4 el motor y el humano coinciden en
la vista base (`Top`) y el delineante añade UNA vista sobre el eje perpendicular. Pero hay **dos**
ejes perpendiculares y el selector tiene que elegir. Contrastadas las tres hipótesis razonables
contra **19 placas humanas / 24 vistas añadidas** (fichas de modelo × `.decisions.json`, sin
abrir Inventor):

| hipótesis | aciertos |
|---|---|
| eje en-plano **CORTO** (enseñar el canto largo) | 14/24 = **58 %** |
| eje en-plano **LARGO** | 10/24 = **42 %** |
| **siempre Y** ⇒ sería convención de modelado, no oficio | 13/24 = **54 %** |

⭐ **El par que lo prueba solo**: **Boca 02** (194×**992**×5) y **Boca 03** (681×**194**×5) — en
las dos el humano añade `Y`, pero en una la Y es el eje LARGO y en la otra el CORTO. **58/42 es
una moneda al aire** ⇒ el selector NO se escribe: elegir sería inventar (D7).

**Sembrado en su lugar**: `Core/Layout/FlatPlateViewCandidates` + tests — reconoce la PLACA por la
proporción ≥4 («espesor de placa», criterio de la 21ª que llevaba desde entonces en la matriz de
cobertura **sin productor**) y **declara los dos cantos candidatos sin elegir**.

### 3. 🙋 EL DIAGNÓSTICO DEL USUARIO — «no es ruido, es falta de señal»

> *«La envolvente no contiene la razón por la que el delineante elige un canto. El delineante no
> elige por proporciones: elige por CONTENIDO — el canto que contiene información funcional o de
> fabricación.»*

Eso convierte el 58/42 de resultado decepcionante en **diagnóstico**: las hipótesis se estaban
midiendo sobre la señal equivocada.

### 4. ⛔ EL EXPERIMENTO DEL CANTO — CORRIDO Y CERRADO EN NEGATIVO (`20260807_093900`)

Verificado en código que **la señal de taladro SÍ existe** (`HoleFeature` lleva `Axis` +
`Position`, en producción desde `HoleRecognitionEngine`), se montó lo que sí se podía preguntar
hoy: `Core/Layout/FlatPlateEdgeContent` (puro, con tests) localiza la CARA —normal de la cara
plana de mayor área— y reparte cada taladro en *de cara* o **de canto** (eje EN el plano),
declarando los oblicuos; traza **`[Canto]`** en la ruta `Flat`, **sin flag: observación pura**.

| Placa | taladros de CARA | canto A | canto B |
|---|---|---|---|
| Brida 01 | 12 | 0 | 0 |
| Brida 02 | 7 | 0 | 0 |
| Deflector | **0** | 0 | 0 |
| Boca 02 | 1 | 0 | 0 |
| Boca 03 | 1 | 0 | 0 |
| Anclaje Puente Grúa (8 mm) | 3 | 0 | 0 |

**CERO taladros de canto en 18 de 18.** ⭐ **Con su control**: el lector encontró **104 de CARA**
repartidos desigual (hasta 27 en un solo plano; 12·7·0·1·1·3 en la Tolva) ⇒ **funciona; no hay nada que leer en los cantos**, y la razón
es física — *a una chapa de 5 mm no se le taladra el canto*. El caso que lo cierra solo: el
**Deflector no tiene NINGÚN taladro** y el delineante le añade la vista igualmente.

⇒ La hipótesis queda **descartada CON MEDIDA, no aparcada**, y el diagnóstico sale **confirmado y
estrechado**: el contenido que distingue cantos solo puede vivir en lo que hoy NO se lee —cortes
del contorno · pestañas · rebajes · nervios · preparaciones de soldadura— más el **`Scope`**
feature→caras. La traza se **conserva como observación**: no cuesta nada y volverá a servir
cuando esas features existan.

### 5. 🧹 EL AGUJERO DEL PLANIFICADOR (orden del usuario: *arreglar ANTES de commitear*)

`SoloConFichero` (30ª) filtraba las PIEZAS, pero **la colección de ESTRUCTURAS no pasaba por
ningún filtro**: un miembro virtual de factoría que aparece como SUBENSAMBLAJE se encolaba y
reventaba al crear su carpeta (el `*` de `…iam*LocalDocs*…` no es válido en rutas Windows).
⚠️ **Estaba ya en la corrida de la 30ª** (`_110134`): *el «0 errores» que se le atribuyó a aquel
fix era de su mitad medida —las piezas—, no del planificador entero.* Es el mismo patrón que la
auditoría documental venía cazando en los `.md`, esta vez en código.

**El fix**: `EstructurasConFichero` filtra las de primer nivel **Y las anidadas** (`SubStructures`
es recursivo — un miembro virtual puede estar a cualquier profundidad; el bug solo asomó en el
primer nivel por casualidad), rechaza rutas inexistentes o con caracteres inválidos y **declara
cada exclusión**.
⚠️ **Dónde va el filtro importa**: en los BUCLES DE GENERACIÓN, **no** donde se construye
`structures` — esa lista alimenta el `PartsList` del plano de CONJUNTO y la regla de la 30ª es que
**el BOM no se toca**. Filtrar allí habría borrado el componente del BOM: un fix sin impacto
convertido en cambio de salida con su A/B.
**Validado en su sujeto** (Tolva 1000L, `20260807_102244`): `[Planificacion] SIN FICHERO —
estructura … no se encola` + su recuento, y **0 `IOException`** donde ayer había una.
⚠️ **La suite NO alcanza este código** (`App/Program.cs` sin cobertura unitaria): su gate es la
corrida, no los 87 bloques.

### 6. 📐 LAS REGLAS DE MÉTODO QUE DEJA LA 31ª

- ⭐⭐ **«No encontrar la regla» es un resultado, no un fracaso** — siempre que se mida. El 58/42
  con n=19 vale más que una regla escrita con n=3 que habría entrado en producción sin oposición.
- ⭐ **Un experimento necesita su CONTROL**: los **104 taladros de cara** son lo que impide leer
  el «0 en cantos» como un fallo del lector. Sin ese número, el negativo no habría probado nada.
- ⭐ **Un fix se cierra por su gate, no por el gate que haya a mano**: 87 bloques verdes no dicen
  nada de `App/Program.cs`. Declararlo evita que el próximo «0 errores» vuelva a ser parcial.
- ⭐ **Al arreglar, mirar qué MÁS come esa lista**: el filtro obvio (donde nace `structures`)
  habría tocado el BOM. El sitio correcto era tres pantallas más abajo.

### 7. 🧹 LA TANDA DE LIMPIEZA (orden del usuario: *«cerrar deuda técnica y trampas de medida antes de abrir frente nuevo»*)

**`EnableHoleViewSelection` borrado** con `RequiredHoleView`, `LastHoleViewNote`, la
reposición-parche y su traza. Motivo: **inerte por construcción**, no solo OFF — ver ARQUITECTURA
§31.1. Validado como no-op: canario `20260807_111536` **idéntico plano a plano** a `_104856`.

⭐⭐ **LA CORRECCIÓN DEL USUARIO, QUE MEJORÓ EL RESULTADO**: yo iba a dejar `EsRedonda` devolviendo
`false` —behaviouralmente idéntico, porque `RequiredHoleView` ya era null siempre—. Su matiz:
*«borrar el flag es correcto, borrar la SEÑAL no»*. Y tenía razón: `EsRedonda` es reconocimiento de
taladros, parte del contrato de `HoleViewSelector`, alimentando al planner REAL de Core. Se
conserva, se re-cablea a `ArbitrationRequiredView` y se gatea el CONSUMO
(`EnableHoleDiameterViewAttribution`, OFF).
⇒ **La A/B de §0.4 pasa de imposible a posible.** Un frente que llevaba desde la 98ª *muerto y
disfrazado de pendiente* queda *vivo y medible*.
⚠️ De paso, la rama legacy `!EnableGlobalViewAssignment` consumía `EsRedonda` **sin gatear**: no
corre hoy, pero habría dejado un cambio de comportamiento **escondido en un camino apagado**.

**`0_b31_*` eliminadas** (24 MB) — pero solo tras **verificar que eran duplicados**: el `Resumen` de
`0_b31_canario` es idéntico al de `20260806_120426`, que se conserva, y con B3.1 adoptado el brazo B
**es** la producción. Las referencias del HISTORIAL se actualizaron ANTES de borrar.

### 8. ⚗️ EL TECHO 1, MEDIDO — y el marco de la 28ª, desmontado

Detalle y tabla: **ARQUITECTURA §31.3**. Lo esencial: con techo 2 el gemelo vuelve en **3 planos,
todos `Flat`**, y **las `Bent` lo siguen rechazando** porque su `Desarrollo+Plegada` ya llena las
plazas ⇒ **desde B3, el techo 1 no es lo que mata al gemelo en la plegada**; solo lo mantiene fuera
de la plana. Cambia **un plano** (P010) y **P010 no tiene par humano** ⇒ el `Document`, que es el
gate, **no puede verlo**. **Queda en 1**, con el límite escrito.

⭐ **La regla que esto refuerza (tercera vez en dos días)**: *una A/B no se cierra sobre un cambio
que el comparador no puede ver* — S0 con `Placa Riostra`, la deriva del canario, y ahora el techo.
Y su corolario nuevo: **cuando un mecanismo se justifica con una razón y el sistema cambia, la
justificación caduca aunque la decisión siga siendo correcta.** El techo 1 se defendía por la
plegada; hoy se sostiene por la plana.

### 9. 🎯 S3-v2 — IMPLEMENTADO Y GATEADO

`EnableGrowthJumpsWhenNoRelief` (OFF) + traza `SALTO S3`: la misma señal de v1 con la conclusión
opuesta —**saltar a la hoja mayor en una vuelta**, en vez de parar—. Solo puede **adelantar** el
destino, nunca rebajarlo, que es exactamente donde v1 se rompió. Diseño, predicción y gate:
ARQUITECTURA §31.4 · PLAN_SHEETPLAN §5-bis.

### 10. ✅ S3-v2 — A/B POSITIVA (la primera de este frente)

**B `20260807_114249` vs A `_111536`**, y cumple su gate EXACTO — que era el más exigente de los
tres que se han corrido en este frente, porque exigía **identidad**, no mejora:

| Gate | Resultado |
|---|---|
| `Resumen_Corrida` plano a plano | **IDÉNTICO** (score · errores · warnings) |
| Destino de P008 | **A0 en los dos brazos** — no se mueve |
| Camino de P008 | `kA2 → kA1 → kA0` (3) ⇒ `kA2 → **S3-salta-a-kA0** → kA0` (**2**) |
| Crecimientos totales | **14 → 13** |
| Saltos disparados | **1**, exactamente el plano predicho |
| Estructura E01 · P011 | **intactos** (sus saltos alivian) |

⇒ **Mismo plano, un pipeline menos.** Donde v1 cambiaba el destino y lo pagaba con
`Document 78→69`, v2 **no lo toca**: por construcción solo puede ADELANTARLO, nunca rebajarlo.

⭐⭐ **La lección de método, y es la que más vale de las tres tandas de S3**: el mismo hallazgo
—«la escalada no converge»— dio un resultado NEGATIVO y uno POSITIVO según **qué se hacía con
él**. La señal era correcta desde el principio; lo que estaba mal en v1 era la conclusión
(parar ⇒ cambiar el destino). ⇒ **antes de descartar un hallazgo por una A/B negativa, separar la
SEÑAL de la ACCIÓN**: puede que solo sobre la segunda.

⚠️ **Honestidad sobre el tamaño**: 1 pipeline ahorrado en 25 planos. Se declaró antes de medir para
no venderlo después como más de lo que es, y la comparación con «los 3 crecimientos de v1» sería
tramposa — aquellos se pagaban con el destino del plano.
⚠️ **P021 sigue fuera** (escala A3→A0 sin recibir un voto: S1.1 borra la memoria en su salto).
🙋 **Flag OFF esperando orden de adopción.**

### 11. ⚡ S3-v2 ADOPTADO — y el frente S3 queda CERRADO

**Orden del usuario (07-08)**: `EnableGrowthJumpsWhenNoRelief = true` **EN PRODUCCIÓN** ⇒ **ONCE
flags**. Con ello el frente S3 se cierra entero: **v1 refutado por su A/B · v2 adoptado por la
suya**, y las dos midiendo la MISMA señal.

⭐⭐ **El razonamiento de la orden, que es la lección de la tanda**:
> *«La escalada no converge era señal CORRECTA. Parar era acción INCORRECTA. Saltar es acción
> correcta.»*

⇒ La regla de método que deja, y que aplica más allá de S3: **antes de descartar un hallazgo
porque su A/B salió negativa, separar la SEÑAL de la ACCIÓN.** Puede que solo sobre la segunda.
S3 estuvo a punto de morir entero con v1 llevándose por delante un diagnóstico que era bueno.

**Y por qué v2 es arquitectónicamente la opción correcta**, no solo la que mide mejor: respeta la
semántica de *«crecer hasta converger»*, la separación señal/acción, la disciplina de pipeline y
la regla de **no cambiar el destino salvo decisión explícita**. v1 la violaba —cambiaba el destino
como efecto colateral de un criterio de coste— y lo pagó con `Document 78→69`.

### 12. ✅ ¿FALTA SEÑAL DE TALADROS EN CHAPA? — NO: sería INERTE (medido, 31ª)

**La pregunta** (del usuario, al preparar la A/B del Ø): `ArbitrationRequiredView` solo se rellena
si `sheetMetal == null` ⇒ **la exigencia de taladros no existe en chapa**. ¿Hay que arreglarlo?

**Medido en vez de opinado**, extendiendo `[Canto]` de plana a TODA la chapa y corriendo
**quirúrgico** (`--resume` sobre `0_canto_bent`: **7 planos en vez de 30**, la técnica de B3.1):

| Pieza `Bent` | Lectura |
|---|---|
| P002 · P005 · P011 | cara Y · 1-2 taladros de cara · **0 en ambos cantos** |
| P023 | cara X · 1 de cara · **0** |
| **P018 · P004 · P008** | **«placa no reconocida»** (cara plana mayor no alineada con eje) — declarado |

⇒ **4 de 4 plegadas legibles: CERO taladros de canto**, igual que las 18 planas ⇒ **22 piezas
medidas, 0 de canto** contra ~109 de cara.

**La conclusión, y cierra el frente sin escribir una regla**: todo taladro medido **atraviesa la
cara** ⇒ su vista redonda **es la de cara** ⇒ que en chapa es el **`Desarrollo`, la vista
principal, que siempre está** ⇒ la regla **no tendría a quién corregir**. La ausencia de señal en
chapa **no es un hueco: es que sería INERTE** — el mismo caso que `EnableHoleViewSelection` contra
la rejilla completa. ⭐ *La mejor manera de cerrar un frente es demostrar que no hace falta.*

⚠️ **Límite declarado — y AFINADO al mirar los planos (aportación del usuario)**. Las 3 «no
reconocidas» tenían el mismo mensaje y **NO la misma causa**; el primer `Describe` las confundía.
Separadas las causas y re-leídas (3 planos con `--resume`):
| Pieza | Causa REAL |
|---|---|
| **P004** | **no es una PLACA: superficie de REVOLUCIÓN** (4 caras cilíndricas/cónicas, **0 planas**) — es el CONO cuyo desarrollo es semicircular; su vista la decide `BendViewSelector`, no este lector. **La pregunta del canto no le aplica** |
| **P018** | cara plana mayor **OBLICUA** — tubo rolado cortado en ángulo: su mayor cara plana es **el corte**, genuinamente oblicuo |
| **P008** | cara plana mayor **OBLICUA** — plegada real con alas inclinadas |
⇒ **el hueco son 2 plegadas** (P018·P008), no 3: a P004 no se le puede preguntar porque no es una
placa. ⭐ **Y la distinción no es cosmética**: «oblicua» sugiere un problema de MODELADO que
alguien intentaría corregir enderezando la pieza; «rolada» dice que la pregunta **no aplica**.
⚠️ **Dos correcciones mías en el camino, para el acta**: primero atribuí las 3 a «cara oblicua»
(falso para P004); luego, al ver los planos, dije que P004 **y P018** no eran placas — y la
medida solo lo confirma para P004. El marco del usuario acertaba en 2 de 3; el mío en 1.
⭐ **La lección**: los logs no podían distinguir estas causas y las imágenes sí. *Cuando una
lectura agrupa casos bajo un mismo mensaje, sospechar del mensaje antes que de los casos.*

⭐ **La regla de método**: la pregunta no era *«¿implemento la señal que falta?»* sino *«¿la señal
que falta haría algo?»*. Responder la segunda costó una corrida de 7 planos y evitó un frente
entero.
