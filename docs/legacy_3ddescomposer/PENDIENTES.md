# Pendientes del proyecto — SOLO lo que queda por hacer

> **Regla de este documento** (depuración de la 97ª, orden del usuario): aquí vive **únicamente** lo
> pendiente, lo **gateado** y lo **revertido con motivo**. Todo lo adoptado, aplicado o cerrado se
> borra — su relato está en [HISTORIAL_TANDAS_2.md](HISTORIAL_TANDAS_2.md), su estado vigente en
> [CONTEXTO_PROYECTO.md](CONTEXTO_PROYECTO.md) y su mecánica en
> [ARQUITECTURA_SISTEMA.md](ARQUITECTURA_SISTEMA.md). **Al cerrar un punto, BORRARLO de aquí.**
>
> **Foto (2026-08-07, 31ª entrega)**: build 0/0 `-warnaserror` · suite **87 bloques** · detector
> **47 flags · 21 knobs · 32 docs** en verde · **⚡ ONCE flags en producción** (+`EnableGrowthJumpsWhenNoRelief`,
> S3-v2) · banco = los **7 rojos declarados**, 0 nuevos · **todo pusheado**.
> **La 31ª cerró**: frente **S3 entero** (v1 refutado · v2 adoptado) · limpieza estructural
> (`EnableHoleViewSelection` borrado por inerte, planificador, CI, `0_b31_*`) · **techo 1 MEDIDO**
> (sin cerrar: P010 no tiene par humano) · **la señal de taladros en chapa NO falta: sería inerte**.
> 🔴 **El cuello de botella ya no es código, son PLANOS HUMANOS** — ver SIGUIENTE_SESION.
> *(Foto anterior, 30ª: suite 84 · detector 46/20/32 · último commit `4cfbf09`)*
> (S2 leído); **sin commitear: S3 completo** — criterio en Core + tests + flag + traza
> · **⚡ DIEZ FLAGS EN PRODUCCIÓN** (todos por orden del usuario): `EnableViewPlanArbitration` ·
> `EnableCompositionAuthority` · `EnableInformedViewSuppression` + `EnableEmptyDetailRollback`
> (paquete 100.5.4) · `EnableStructureCompositionAuthority` (100.5.5) ·
> `EnableSheetMetalCompositionAuthority` (100.5.6 ⇒ **PROBLEMA 1 CERRADO**: las 3 rutas bajo
> contrato) · `EnableComposeBeforeGrow` (S1) · `EnableScaleAwareGrow` (S1.1) ·
> `EnableBendRequiredViews` (B3) · `EnableBendFaceReading` (B3.1 ⇒ **cobertura 15/15 Bent**)
> · **⛔ GATEADO**: `EnableGrowthStopsWhenNoRelief` (S3) — dry-run leído, **A/B pendiente**
> · ⚠️ banco canario **7 rojos DECLARADOS** (P010 · P004 · P012 · P022 · P014 · P008 · P002),
> verificados en `_125915`: **0 nuevos · 0 ausentes** — todos precio de información sobre score
> · ⚠️⚠️ **gate R1 del canario ROJO PRE-EXISTENTE** (Doc 71 vs base 75; causa raíz ATRIBUIDA en
> la 28ª: el precio Behaviour de la tabla de pieza OFF — ver GATEADOS; **no se re-basa hasta el
> SheetPlan**) · Soportación **80·70·87·82** (Doc 70 · Lay 84 · Draft 88 vigentes, gate exit 0).
>
> **Punto de entrada de la próxima sesión**: [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md) ·
> el orden vigente: [PLAN_GOBIERNO_AUTORIDAD.md](PLAN_GOBIERNO_AUTORIDAD.md) (orden único 17ª-18ª).
>
> ## 🙋 GATEADOS ESPERANDO ORDEN DEL USUARIO (04-08 — la evidencia está completa)
>
> ~~Adoptar `EnableCompositionAuthority`~~ ✅ **ADOPTADO (27ª, orden del 04-08)** ·
> ~~Adoptar el PAQUETE 100.5.4~~ ✅ **ADOPTADO (27ª, orden del 04-08)** — los dos confirmados
> en la corrida `20260804_124145` (IDENTICAS a `_120709` · gate R1 exit 0); relato en
> INFORME_100_5_4_SUPRESION y HISTORIAL §100ª. Desbloqueado: **100.5.5 (estructura) → 100.5.6
> (chapa) → SheetPlan**.
>
> | Decisión | Evidencia | Qué desbloquea |
> |---|---|---|
> | ~~🛑 **S3 — `EnableGrowthStopsWhenNoRelief`**~~ ⛔ **A/B CORRIDA Y NEGATIVA (30ª, orden del usuario «que decida el Document»)** — **queda en `false`; ya NO espera orden.** B `20260806_133359` vs A `_125915`: el mecanismo hizo lo diseñado (P008 para en A2 · P011 en A1 · **14→11 crecimientos** · **23/25 idénticos** · score **SUBE**, P008 92→96) y **aun así REGRESA en el eje que decide: `Document P008 78→69 · P011 80→78`, los otros 8 emparejados +0 EXACTOS, media 73→72**. Score arriba y Behaviour abajo = la firma del daño de la 100.5.3-v1 (3ª vez que este patrón decide una adopción). ⭐⭐ **Lo que deja: la dirección de S3-v2 — SALTAR, no PARAR** (si no va a converger, ir directo a la hoja final en UNA vuelta: mismo destino, dos pipelines menos; la maquinaria existe ya — `SALTO DE ESCALADA: la densidad predicha condena N tamaños intermedios`). Detalle: HISTORIAL §30.12 · ARQUITECTURA §30.5. *Fila conservada por su evidencia; la descripción original, abajo.* **La escalada PARA cuando crecer no ALIVIA a la cota culpable.** El criterio, sin knobs, vive en `SheetEscalationPlanner.GrowthRelievedPressure` (Core, con tests sobre los números REALES de la traza); el flag solo EJECUTA. **OFF esperando su A/B** — cambia la salida | **Dos dry-runs, y el primero tumbó el primer diseño**: con el criterio AGREGADO (pico global + recuento), `20260806_124659` disparaba TARDE — en P008 el recuento bajaba (2→1, se resolvió un solape) mientras la culpable EMPEORABA (15764→23146) ⇒ solo paraba en A0, **ahorro CERO**. Rediseñado **por COTA** (identidad = su VALOR, que sobrevive al borrado/recreación entre vueltas): dry-run `20260806_125915` ⇒ **3 crecimientos ahorrados de 9** (P008 pararía en **A2** · P011, el de las `'1800mm'`, en **A1**) · **los 3 sanos de la estructura INTACTOS** (dos, porque la culpable DESAPARECE) · **Resumen IDÉNTICO al brazo A** y **banco = los 7 rojos declarados, 0 nuevos** ⇒ la observación no mueve una cifra. Detalle: ARQUITECTURA §30.5 | ⚠️⚠️ **LA TENSIÓN QUE LA A/B TIENE QUE RESOLVER, escrita ANTES de medir**: la revisión de los 5 planos (30ª) midió que **P008 aterriza en los números del humano precisamente en A0** (ocupación 18,2 % vs 16,6 · escala modal 0,5 = 0,5) y dejó dicho que *«lo que queda de S2/S3 es el CAMINO, no el destino»*. **S3 tal y como está NO acorta el camino: cambia el destino a A2.** ⇒ el gate decisivo **no** es el nº de pipelines ahorrados sino el **Document de P008** (y el de P011). Gates: crecimientos ahorrados · score plano a plano · **Document de los pares** · banco = 7 rojos. **Brazo A ya disponible**: `_124659` o `_125915` (los dos con el flag OFF ⇒ salida de producción). ⚠️ **Límite DECLARADO del alcance**: S3 **no juzga las escaladas donde S1.1 interviene** — P021 crece A3→A0 y no recibe ni un voto, porque en A2 el plano CABÍA (S3 no juzga un crecimiento que ya resolvió) y el salto por ESCALA de S1.1 borra la memoria de la culpable. Es conservador a propósito, pero hay que saberlo: su culpable `'1040mm'` fue 10412→12496 sin que nadie lo mirara |
> | ✅ **TECHO 1 — MEDIDO (31ª), con su límite declarado.** Entró SIN A/B en la 28ª (orden expresa: *«implementalo sin medirlo»*) y la 30ª corrigió que **NO estaba inerte** (`EnableSheetMetalCompositionAuthority` lleva `true` desde la 28ª). Convertido en knob `SheetMetalMaxOrthos` (REVERT 1) y corrida su A/B **invertida** (hoy el techo 1 ES producción): **B `20260807_112713` (techo 2) vs A `_111536`**.
> ⭐⭐ **El resultado DESMONTA el marco de la decisión**: con techo 2 el gemelo vuelve en **3 planos, TODOS `Flat`** — y **las `Bent` lo siguen rechazando**, porque su `Desarrollo+Plegada` ya llena las dos plazas. ⇒ lo que B4 vio «de rebote» es un **MECANISMO**: desde que B3 compone la Plegada, **el techo 1 ya no es lo que mata al gemelo en la plegada** — lo único que hace hoy es mantenerlo fuera de la **PLANA**, que no es lo que se decidió en la 28ª.
> **Efecto**: cambia **UN solo plano**, P010 (plana saturada), score 75→78 · warnings 20→22.
> ⛔ **Y ahí se para, por honestidad: P010 NO tiene par humano** ⇒ su **Document no es medible en ningún brazo**, y el Document es el gate que decide. **Mismo agujero de cobertura que cazó S0 con `Placa Riostra`**: la A/B se cierra sobre un cambio que el comparador no ve. El score +3 no vale como criterio — tres adopciones ya se decidieron por *score arriba, Behaviour abajo*.
> ⇒ **Queda en 1.** La deuda pasa de «sin medir» a **«medida en lo medible, con su límite escrito»**. 🔴 **Lo que falta para cerrarla de verdad**: un sujeto de **chapa plana SATURADA con plano humano** — de Tolvas o Depósito, no del canario. *(Texto original de la deuda, abajo.)* ⚠️⚠️ **DEUDA DE MEDIDA DECLARADA — el TECHO 1 en chapa plegada va SIN A/B** (28ª, orden expresa del usuario: *«implementalo sin medirlo»*). Mata el **desarrollo GEMELO como FIGURA** conservándolo como SEÑAL (se rechaza siempre por techo; el código no se borra — vuelve subiendo el techo). **Cambia la salida** en las plegadas saturadas (canario: P008) ⇒ **no está medido** · 🔴 **CORRECCIÓN (auditoría 30ª): esta fila decía «hoy solo NO afecta porque el flag 100.5.6 está OFF» — FALSO desde la 28ª**, `EnableSheetMetalCompositionAuthority` lleva `true` (adoptado con la orden del 05-08) ⇒ **la deuda está VIVA y en producción**, no inerte. Lo que la tapaba: B4 validó de rebote que con la Plegada `Required` compuesta el techo rechaza el gemelo *y el plano no lo echa de menos* (nota `plan ‖ saturación`), así que el efecto temido —crecer y engordar el texto— no se ha observado; pero **medido, sigue sin estarlo** | Lo que SÍ está medido (28ª, P008): `Desarrollo:3c/**0p** · Desarrollo B:1c/**0p**` (cero aristas propias en ambas: no aporta geometría) · reparto **3 cotas contra 1** disparado por **1 solo conflicto** · cuenta como 2ª ortogonal y distorsionaba el juez · **3 planos con gemelo con tabla → 1 sin ella** (dependía de una decisión de HOJA) | **Su A/B, pendiente**: A `20260805_094031` (techo 2 = vigente) vs B (techo 1). Gates: conservación de cotas · score · **Document del Behaviour** · `[HojaPlan]` (¿el plano crece de hoja al perder el peldaño?) — el riesgo real es ese: crecer engorda el texto, que es justo lo que el gemelo evitaba. ⚠️ **Sujeto pobre**: el canario tiene UN caso ⇒ añadir un proyecto con más chapa (Depósito / Tolvas). Falta además la razón NO medida: si el delineante reparte en dos vistas DISTINTAS (re-extraer el humano con orientaciones) |
> | ~~⭐⭐ **Adoptar `EnableSheetMetalCompositionAuthority` (100.5.6)**~~ ⚡ **ADOPTADO (28ª, 05-08, orden del usuario)** — el código lleva `true`; **PROBLEMA 1 CERRADO**: las TRES rutas bajo contrato. *(Fila conservada por su evidencia; la deuda del techo 1 que viajaba con este flag sigue viva, arriba.)* La TERCERA y última ruta al contrato: la clasificación declara el **techo** (`MaxOrthos`: plana 1 · plegada 2) y el **desarrollo GEMELO** entra como `AdditionProposals` que el engine juzga. La regla «la plana conserva UNA vista» deja de ser un `if` en el ejecutor y pasa a ser dato + juicio explicable | **A/B de PARIDAD POSITIVA (28ª)**: B `20260805_094031` vs A `20260804_131626` (canario con estructura ya ON, para aislar solo el cambio de chapa) — **IDENTICAS 25/25** · Resumen idéntico plano a plano · **0 POST-resolución** · 1 `Autoridad/Adicion +Desarrollo B` (P008) + 3 «RECHAZADA: rompería el techo de 1 ortogonal» (las planas) · suite caso 12 | **Cierra el PROBLEMA 1** (autoridad fragmentada): las TRES rutas bajo contrato y las 11 señales del engine con productor real ⇒ el frente pasa al **SheetPlan (100.6)** |
> ~~Adoptar `EnableStructureCompositionAuthority` (100.5.5)~~ ⚡ **ADOPTADO (28ª, 05-08, orden del
> usuario)** — confirmación `20260805_091923`: Resumen IDÉNTICO 20/20 · 10 trazas
> `[ViewAuthority] estructura` · `Autoridad −Superior` · 0 POST-resolución · **gate R1 exit 0**.
> El engine decide ya DOS de las tres rutas ⇒ **desbloqueado 100.5.6 (CHAPA al contrato)**.
> | ⚠️ **Hallazgo 4 — el contador de dueños da un `authority_conflict` FALSO** (destapado por R1): la atribución se parte por el primer espacio, así que `Autoridad/Supresion` y `Autoridad` cuentan como DOS dueños ⇒ YES en los 5 planos suprimidos cuando ya solo hay una autoridad. Es la métrica que certifica lo que R1 demuestra | corridas `_141725`/`_142652`; el valor no cambió respecto a antes de R1 (eran `Autoridad` y `???`) pero ahora es falso positivo | ✅ **CERRADO (29ª) con su corrida**: corregido en los TRES sitios (pieza · estructura · chapa/rejilla) — dueño = token antes de `/`. Validación `20260805_140841` vs `_134302`: **scores IDÉNTICOS 20/20 · `authority_conflict` 5 YES falsos → 41/41 `no`**. Detalle: ARQUITECTURA §29.3 |
> | **Banco de la 99ª** — decisión del usuario 27ª (CONFIRMADA): **ESPERAR AL SHEETPLAN, congelado**. No se mezcla con el rojo nuevo de P014 (fila aparte, abajo) | tabla OFF por orden; magnitudes estables desde la 99ª | se re-referencia (o se reactiva la tabla) cuando el SheetPlan decida la composición de hoja |
> | **P014 — la regresión medida del paquete** (SEPARADA del banco 99ª por orden del usuario): la supresión de su Trasera deja 96/100 + 3 warnings (cruce-línea de la re-producción a 3 vistas) = **5º rojo del banco**, con conservación OK y Document **+2** (score baja, Behaviour sube). Mejora colateral en P100 (7→3 warnings · leader 84,6→57,7) | A′ `_132653` vs `_102155` | decidir si el cruce de P014 se trabaja (frente layout-2-vistas, mismo patrón que el Pilar de la 24ª) o se asume como precio declarado |
> | ⚠️⚠️ **Base R1 del canario** — ✅ **CAUSA RAÍZ ATRIBUIDA (28ª, 05-08; investigación ordenada por el usuario)**: la deriva NO es de las adopciones ni del código de medida — **es el precio Behaviour de la TABLA DE PIEZA DESACTIVADA** (orden de la 99ª). Cadena medida: sin tabla la hoja deja de estar saturada ⇒ el peldaño **«chapa plegada SATURADA: se añade desarrollo GEMELO»** deja de dispararse (**3 planos con gemelo en la REF → 1 hoy**; P004 y P011 lo pierden, P008 lo conserva) ⇒ esas dos piezas pasan de `ViewCount 3 / OrthoCount 2` a `2 / 1` ⇒ se mueven a la vez los aspectos vistas · vista_principal (46→97) · ocupación (14→31) · balance (46/0→97/97) · escala (`ScaleModal` 0,46→0,20, la moda cambia al caer la 2ª vista) ⇒ **Document P011 94→71 · P004 68→54** ⇒ el eje global 75→71. Los demás ejes (selección/referencias/agrupaciones/orden/vistas-global) están INTACTOS | fingerprints `Document` de `20260731_141954` vs `_132653` · logs `[SheetMetal]`/`[PartDrawingBuilder]` de ambas · humano P011 `VC3/Ortho2/Table2` · P004 `VC3/Ortho3` | ⛔ **NO re-basar todavía**: la base R1 del canario y los rojos del banco 99ª **comparten causa** (la tabla OFF, declarada EXPERIMENTAL y reversible) — re-basar consagraría el efecto de una decisión que puede revertirse. Se rehace cuando se decida la tabla (**SheetPlan**); hasta entonces, gate de canario **plano a plano** |
> | 🔍 **El matiz de oficio que abre este hallazgo** (medida pendiente, barata): en la REF el motor **coincidía en RECUENTO con el humano** (P011: motor `VC3/Ortho2` = humano `VC3/Ortho2`) pero lo hacía con **dos vistas `Front` IDÉNTICAS** (`OrthoOrientations:["Front","Front"]` — el gemelo duplicado), no con dos vistas distintas ⇒ parte de aquel Document 75 era **coincidencia numérica sin equivalencia de contenido** | `OrthoOrientations` del motor en ambas corridas | ⚠️ NO se puede cerrar el juicio todavía: los `.decisions.json` del humano del 14142 son **anteriores al extractor con orientaciones** (deber ya declarado en FICHAS_CANARIOS) ⇒ **re-extraerlos con `--decisiones`** y comparar orientaciones. Solo entonces se sabrá si el humano reparte en dos vistas DISTINTAS (y el motor está peor de lo que decía el 75) o no |
> | **§7 de P100 + fichas** (la preferencia entre pares válidos — L+S vs F+S — que el dato no decide) | el triple cruce montado en FICHAS_CANARIOS §P100 | calibrar los veredictos de supresión con criterio humano |
> | ~~Umbral de exclusivas para la supresión~~ ✅ **RESUELTO por la 23ª entrega**: el criterio es la MATRIZ («toda su información cubierta y ninguna exigencia la requiere»), no el recuento crudo de aristas; el veto de aristas queda para la poda de MUDAS del authority | mecanismo implementado tras `EnableInformedViewSuppression` (OFF) con GATE DE CONSERVACIÓN primero; **su A/B en vuelo** (PLAN_GOBIERNO §22ª-ter · HISTORIAL §100ª-ter) | el primer cambio real de salida del nuevo régimen |

---

## ⭐⭐ FASE 99 — EL ORDEN VIGENTE (8ª entrega del usuario, 03-08; el proyecto se CONGELA en esto)

> Gobierna sobre todo lo demás de este documento. Detalle y estados:
> [RESUMEN_98_Y_PLAN_99.md](RESUMEN_98_Y_PLAN_99.md) §8ª entrega · auditoría:
> **[AUDITORIA_AUTORIDAD.md](AUDITORIA_AUTORIDAD.md)** (✅ hecha: 5 decisores de vistas · hoja sin
> dueño · ⚠️ `EnableQaActionLoop` ON viola la autoridad del QA — candidato nº1 a A/B post-moratoria).
> **Regla**: si dos módulos deciden lo mismo, no se implementa la siguiente funcionalidad — los
> planes nuevos CONSOLIDAN EN OBSERVACIÓN antes de sustituir.
>
> **Orden REORDENADO por la 9ª entrega** (consolidar observación ANTES de sustituir decisores;
> «ViewPlan creado ≠ ViewPlan sabe decidir» — mejor tandas de plan «tonto pero honesto»):
> 99.1 auditoría ✅ (+ mapa de autoridad VIVO + gate de 6 preguntas, en la auditoría) →
> 99.2 ViewPlan observacional 🔄 → 99.3 `DimensionSource`+`RepetitionPolicy` **en observación** →
> 99.4 **SheetPlan OBSERVACIONAL** (MUY IMPORTANTE: el vacío también se interpreta como decisión —
> tabla OFF lo midió) → 99.5 **A/B `EnableQaActionLoop`** (diseñada en la auditoría; métrica clave:
> ¿QUÉ decisiones cambia el QA?) → 99.6 re-A/B taladros como ViewPlan → 99.7 P1.b (tras
> instrumentar SheetPlan; `DetailCandidate` rico, no «buscar más posiciones»).
> ∥ batería de planos humanos por DECISIONES · ∥ revisión visual de 5 canarios (🙋 usuario).
> ⛔ P2/P3 congelados. 🪧 tabla de pieza EXPERIMENTAL (banco rojo 4 declarado). Y el QA de cada
> corrida debe ir dando TODA la información necesaria para visualizar y medir estas decisiones.

## 0. LO QUE HAY QUE DECIDIR O MEDIR YA (97ª → 98ª)

| # | Qué | Estado | Qué falta |
|---|---|---|---|
| **0.1** ⭐ | **Reglas de «no descartar una cota de montaje»** (los tres flags de ancla) | ✅ **ADOPTADAS por orden del usuario (98ª, 03-08)** asumiendo el precio declarado. **Banco REGENERADO** desde `20260731_141954` (25 planos, verde) y línea base del canario añadida a `banco-behaviour.csv` (84·75·88·88) ⇒ el gate R1 del canario queda ARMADO | Los `cruce-linea` de E01 son ahora el defecto VISIBLE a trabajar (contrato de fila con válvula, PRO-* al coste, E10) — ya no un veto del banco |
| **0.2** ⭐ | **`MinimumEdgeModelCm = 3,0`** | ✅ **CALIBRADO POR DESCARTE (98ª, canario)**: 1,5 añade cruces sin ganar unión (E01 8→10, banco rojo) · 4,5 idéntica con menos margen de anclas (93 vs 111 admitidas) · **la unión fue INSENSIBLE al rango [1,5-4,5]**. Dos predicciones falladas anotadas (ni 1,5 ganó unión ni 4,5 la perdió). Además queda **calibrable por familia** (`structure.minimum_edge_model_cm`, binder) | Nada — se reabre solo si la calibración por familia lo mueve con medida |
| **0.3** ⭐ | **`RowConstraint`: la fila es un contrato** — `Item.RowBandCm` + `RowViolationCost` + `EnableRowContract` | ⛔ **A/B NEGATIVA (98ª) — flag a `false`**: los `cruce-linea` de E01 **subieron 8→11** (score 81→79) en vez de bajar; unión intacta y Behaviour idéntico (E01 Documento +2). Detalle y condiciones de re-prueba: **§6** | Decidir si se re-prueba con `RowViolationCost` ≈ 800 o tras darle al planificador el paso 3 (subir de fila) |
| **0.4** | **Selector de vista por TALADROS** (`EnableHoleViewSelection`) | ⛔ la REPOSICIÓN-parche sigue a `false` (A/B negativa de la 98ª: sustituía la vista equivocada). ✅ **Su re-prueba «como estado del ViewPlan» YA OCURRIÓ Y SE ADOPTÓ**: la señal `Required` viaja al árbitro (`ArbitrationRequiredView`) y `EnableViewPlanArbitration=true` está EN PRODUCCIÓN (100.3: conserva AÑADIENDO — Fijacion 80 Doc 85→85 donde el parche costaba −17) | Queda SOLO la mitad benigna sin medir aparte: la atribución del Ø (`MatchesHoleView`, en el planner de Core) — su A/B propia sigue pendiente. ⚰️ **Y el veredicto sobre BORRAR el flag, ya con la cadena leída entera (30ª)**: `EnableHoleViewSelection` no está solo OFF — **es INERTE POR CONSTRUCCIÓN**. Lo único que escribe es `RequiredHoleView`, y sus **dos** consumidores viven tras condiciones que la producción de hoy no cumple: `DrawingLayoutHelpers:677` exige `!EnableCompositionAuthority` (ON desde la 27ª) y `PartDimensionPipeline:922` vive dentro de `if (!EnableGlobalViewAssignment)` (ON desde la 79ª). ⇒ **volver a ponerlo en `true` no cambiaría NADA**, y ahí está el peligro: es una **trampa de medida** — quien lo encienda medirá «sin efecto» y concluirá que el mecanismo da igual. El relevo sí está vivo y verificado: `ArbitrationRequiredView` se consume en `DrawingLayoutHelpers:597` y entra al `ViewAuthorityEngine` como `reqNombre` de `ViewAuthoritySignals` ⇒ **el Required de taladros llega al engine por la vía buena; no hay regresión escondida**. ⚰️ **BORRADO EJECUTADO (31ª, orden del usuario)**: se van el flag, `RequiredHoleView`, `LastHoleViewNote`, la reposición-parche y su traza `[Taladros]`/`vista_taladros`. ⭐⭐ **Y el matiz del usuario cambió el alcance a mejor** — *«borrar el flag es correcto, borrar la SEÑAL no»*: `EsRedonda` no era residuo del parche sino **reconocimiento de taladros**, parte del contrato de `HoleViewSelector`, alimentando al planner REAL de Core vía `MatchesHoleView`. Así que **la señal se conserva y se RE-CABLEA a la fuente viva** (`ArbitrationRequiredView`) y lo que se gatea es su **consumo**, con flag nuevo **`EnableHoleDiameterViewAttribution` (OFF)**. ⇒ **el saldo de la limpieza es que la A/B de esta fila pasa de IMPOSIBLE a POSIBLE**: antes su productor estaba muerto, ahora está vivo detrás de un interruptor. Con OFF la salida es idéntica; con ON, medible. ⚠️ De paso se gateó también la rama legacy `!EnableGlobalViewAssignment`, que consumía `EsRedonda` **sin gatear**: hoy no corre, pero habría dejado un cambio de comportamiento escondido en un camino apagado — el mismo patrón del techo 1 que se creía inerte |
| **0.5** | **`MaxCopiesPerDimensionValue`** (1→2): el eje `agrupaciones` suspende en los TRES proyectos (**63·57·52**, umbral 90) y el humano repite 37 % de cotas frente al 12,5 % del motor | ✅ Knob expuesto, default 1 = comportamiento exacto. 🏛️ 4ª entrega: destino = **`RepetitionPolicy`** (Forbidden/Allowed/Preferred/Required) en QUALITY/PREFERENCE — el mismo «20» puede ser posición Y longitud Y montaje: información distinta con igual número | Su A/B en **Soportación** (el parche barato mientras no existe la política). ⚠️ Vigilar el defecto que motivó el dedup: textos apilados / fuera de hoja |

---

## 1. FRENTES ABIERTOS DEL MOTOR

### 1.1 🌳 Poda de vistas mudas — adoptada, con una disyuntiva sin decidir

Vigente: `EnablePruneMuteViews = true` con **suelo de 3 ortogonales** (validado en canario y
Soportación). ⛔ **`EnablePrunePreLayout` = false, medido dos veces**:

| | Behaviour | banco | E03 unión Y/Z | E03 score |
|---|---|---|---|---|
| Poda TARDÍA + suelo 3 | **84·75·89·87** | **OK** | 1 de 4 · 2 de 6 | **96** |
| Poda PREVIA (1ª A/B, umbral de ancla aún en papel) | 83·74·88·87 | rojo | 2 de 4 · 3 de 6 | 94 |
| Poda PREVIA (2ª A/B, ya con el umbral arreglado) | 83·74·88·88 | rojo | **1 de 4 · 2 de 6** | **96** |

⭐ **La 2ª A/B confirmó la predicción**: con el umbral de ancla corregido, la poda previa **ya no
pierde cotas de unión** — el argumento fuerte en contra desapareció. Pero **sigue costando 1 punto de
Document** y no mejora el banco ⇒ *no aporta*, que es distinto de *daña*. Queda OFF.

**El mecanismo, que vale más que el flag**: podar antes libera sitio ⇒ **el plano deja de crecer de
hoja** (E03: 4 vueltas hasta A2 1:10 con poda tardía · 1 vuelta y se queda en A3 1:20 con la previa).
⇒ **Disyuntiva de oficio sin decidir**: hoja A2 con una vista muda, o A3 sin ella. Detalle:
ARQUITECTURA §22.4.

### 1.2 🧱 Lo que queda del contrato de fila (tras implementar `RowConstraint`)

El reparto que fija, y que conviene no volver a mezclar: **1. el planificador decide la fila ·
2. el optimizador coloca DENTRO de ella · 3. si no hay sitio, el planificador sube la cota a la
siguiente — cambiar de fila es decisión del planificador, NUNCA del optimizador.**

Pendiente: hoy solo las cotas de **posición** traen contrato. Las de **pieza** no tienen planificador
de filas que lo emita — si algún día lo tienen, se les pasa `RowBandCm` y nada más cambia.

### 1.3 ⛔ QA CIEGO A LA PODA

El informe de calidad se construye **antes** de `PruneMuteViews` ⇒ score, banco y `Resumen_Corrida`
no ven la poda (el mismo `.quality.txt` dice `vistas: 5` y enumera 3). El «banco verde» con que la
96ª respaldó la poda estaba **garantizado por construcción**. Arreglo posible: re-puntuar tras podar
(como ya hace la cobertura de unión) — **cambia la salida ⇒ su A/B**.

### 1.4 El frente de LEGIBILIDAD, ya localizado

**[PLAN_LEGIBILIDAD_COTAS.md](PLAN_LEGIBILIDAD_COTAS.md)**. H1 refutada, **H2 confirmada**: subir el
precio del confort (12→36) no movió el defecto (leader 237,2 → 237,2) y degradó lo demás ⇒ revertido.
La restricción es el **ALCANCE** (`StepCm 0,8 × 12 pasos ≈ 9,6 cm` contra un defecto a 23,7 cm)
⇒ **el frente es de COMPOSICIÓN, no de layout**.

⭐ **REORDENADO en la 98ª (revisión del usuario): OBSERVAR ANTES DE RESTRINGIR.** Ninguna regla
`pro-*` se convierte en coste/restricción sin antes medir si el delineante la respeta — la lección
RowContract hecha doctrina. Hecho ese día: **`--pro-corpus`** (los MISMOS analizadores PRO del QA
sobre los .idw humanos, `ProCorpusAuditor`) + **`ProConfidence`** (High/Medium/Low por regla:
PRO-14/16 Low · PRO-03/04, PRO-05, PRO-09 Medium) + **alcance como knob**
(`layout.max_stagger_attempts`, 12 = exacto). ⭐ El PILOTO (12 planos humanos) ya habla: el
delineante «viola» `pro-agrupacion-familias` en el **83 %** de sus hojas y PRO-05 en el 83 % ⇒
mezclar familias es OFICIO, no defecto. Candidatos, por orden:

1. ✅ **Estadística `--pro-corpus` HECHA (227/227, 03-08)** y cruzada con el motor: **ninguna regla
   PRO muestra el patrón humano-limpio/motor-sucio** ⇒ ⛔ «PRO-\* al coste» CERRADO EN NEGATIVO
   (familias 43 % humano vs 52 % motor · jerarquía ¡32 % humano vs 4 % motor! · desalineadas 44 %
   vs 0 %). Única validada: `pro-detalle-colocacion` (3 % vs 0 %). Detalle: PLAN_LEGIBILIDAD
   §2-sexies. Candidato a seguir: bajar `pro-jerarquia-invertida` a Medium (más estricta que el
   oficio).
2. ⛔ **A/B alcance + gradiente CERRADA EN NEGATIVO (03-08, 2 corridas, predicciones escritas)**:
   24 solo = banco rojo 5 planos (escapatorias lejanas baratas) · 24+confort 36 = **la auxiliar de
   29,4 cm de P010 NO SE MUEVE** (leader_max 237,2 idéntico) y banco rojo. ⭐ El hallazgo: el
   camino de vuelta está **bloqueado por la geometría** (cruzaría la pila de cotas intermedia) —
   3ª confirmación de H2. Knobs revertidos a 12. **El exilio de cotas es un problema de
   COMPOSICIÓN y su herramienta es el DETALLE bien decidido y colocado** ⇒ el frente pasa al punto 3
3. ⭐⭐ **EL DETALLE COMO DECISIÓN DE DELINEANTE — [PLAN_DETALLE_DELINEANTE.md](PLAN_DETALLE_DELINEANTE.md)**
   (plan del usuario, 03-08): 🟢 **P1 `DetailPlacementPlanner`** (el DÓNDE del detalle: candidatas +
   coste de preferencia CON vía de escape — las diagonales kilométricas del Detalle E, evidencia
   real) · 🟢 P2 `Density→Candidate` con `DetailReason`+confianza (observacional, salida intacta) ·
   🟡 P3 señales semánticas · 🟡 P4 escala por contenido · 🔴 intocables: seguridad de migración,
   ≤3, ISO 5455, no-invasión (PRO-11, la validada por el corpus)

⛔ **Cuatro diagnósticos DESCARTADOS** (se dejan escritos porque volverían a proponerse): «al
optimizador le falta la geometría de la cota» (**falso**: `Shape` se pasa posicionalmente) · «60-67
cruces» (**eran 28-42**) · «la culpa es la fila Chapa de la calibración» (**falso**: las corridas van
sin calibración y el defecto sigue) · «el precio del confort» (H1).

### 1.5 🏛️ DIRECTIVA DE ARQUITECTURA (orden del usuario) — el marco de las próximas tandas

> *«Evitar TODAS las regeneraciones innecesarias: la información se **extrae o produce**, se
> **clasifica, ordena y jerarquiza**, y sobre esos datos se hace la colocación y la escalada.»*

Medido tres veces que regenerar pierde cotas (RecipeBudget · E9 · poda previa v1).

⭐ **98ª (03-08): la directiva tiene ya su plan arquitectónico completo —
[PLAN_SEPARACION_PLANNER_LAYOUT.md](PLAN_SEPARACION_PLANNER_LAYOUT.md)** (plan del usuario cotejado
punto por punto contra el código: qué existe ✅, qué es parcial 🟡, qué se implementa 🔨 con su A/B,
y cómo se REUTILIZA la maquinaria del RowContract para los tiers del DimensionPlan). Hecho ese día
sin tocar salida: guardias reclasificadas (`DimensionBudgetLimit`, `MaxCopiesPerDimensionValue`) y
`structure.minimum_edge_model_cm` en el catálogo de calibración. Las fases A-D del plan fijan el
orden; la CAPA 5 (SheetPlan) es este mismo cuadro de abajo.

⭐⭐ **4ª entrega (98ª tarde) — EL OBJETIVO PRINCIPAL y la MORATORIA**: separar definitivamente
`DocumentPlan → ViewPlan → DimensionPlan → SheetPlan → Layout` (los 6 problemas estructurales, cada
uno con su evidencia medida, en el plan §4ª entrega). **⛔ Hasta que esa cadena esté limpia, NO se
afina más el `DimensionLayoutOptimizer`** — RowContract, confort y alcance ya midieron en negativo
usar el layout para decisiones de composición. Consecuencias concretas: `HoleViewSelection` (0.4)
debe evolucionar a estado del ViewPlan (`Optional→Required`), y `MaxCopiesPerDimensionValue` (0.5)
tiene destino `RepetitionPolicy` en QUALITY/PREFERENCE, no en selección.

| Qué | Hoy | Debería |
|---|---|---|
| **Cotas** | `Retrieve` + dedup + poda + radiales **en cada vuelta** de la escalada (y es el coste COM dominante) | Extraer y clasificar **UNA vez**; las vueltas re-COLOCAN |
| **Vistas de pieza** | Se reutilizan (reescalar + recolocar) | ✅ ya cumple |
| **Vistas de estructura/conjunto** | Se **recrean** enteras cada vuelta | Reutilizar como en pieza |

⚠️ **Precondición descubierta en la 97ª**: hoy **el tamaño de hoja EMERGE** de si las cotas caben.
Adelantar decisiones de composición cambia el punto donde el plano «ya cabe» ⇒ la reordenación exige
**decidir el tamaño de hoja con criterio propio**, no como subproducto.

---

## 1.6 🧹 DEUDA DOCUMENTAL — lo que destapó la auditoría de los 34 documentos (27ª, 04-08)

> Auditoría multi-agente de TODA la carpeta `documentacion/` contra el estado real del sistema.
> **Veredicto global: ningún plan es retirable todavía** — todos conservan al menos una fase
> pendiente o una lección que solo vive ahí (el más cercano, `PLAN_EJECUCION_94.md`, es la
> FUENTE ÚNICA de dos pendientes que este documento cita por nombre: «PASO 3 del
> PLAN_EJECUCION_94» y «PASO 2.1 del plan 94»). Lo corregido en el acto está abajo; lo que queda
> es trabajo de marcado, no de decisión.

| # | Qué queda | Detalle |
|---|---|---|
| ~~**D1**~~ | ✅ **CERRADO (28ª)**: el detector ya lee la fila `\| \`Knob\` \| VALOR \| …`, respetando la exclusión original (una celda de DOS valores — «0 / 60», la columna vigente/default — sigue sin marcarse). **Probado por su lado malo**: fila falsa sin narrativa ⇒ cazada · celda «0 / 60» ⇒ no marcada · árbol real ⇒ OK. ⚠️ Límite declarado: una fila con giro narrativo (`→`, «REVERT», «antes…») sigue contando como RELATO — pero **ahora sale contada**, donde antes era invisible | — |
| ~~**D2**~~ | ✅ **CERRADO (29ª)**: cuerpos de los pasos 2/3/5 de `PLAN_EJECUCION_98.md` sellados con su veredicto real («no ejecutar») y las cifras Behaviour pre-31-07 de las dos tablas de `PLAN_EJECUCION_94.md` selladas (el hallazgo cualitativo se conserva vigente; los números no deciden) | — |
| ~~**D3**~~ | ✅ **CERRADO (29ª)**: `RESUMEN_98_Y_PLAN_99.md` sellado como foto de la 98ª (94/96/97 ya llevaban sello de tandas anteriores) | — |

**Pendientes HUÉRFANOS que la auditoría rescató** (vivían solo dentro de un documento; se
recogen aquí para que no se pierdan):

| # | Qué | De dónde sale |
|---|---|---|
| **H1** | **Las 3 palancas de P2 del detalle**, cada una con su A/B: (a) precondición de SATURACIÓN para crear detalle (hoy el umbral 0,35 solo RELAJA el mínimo, no condiciona la creación: se crearon detalles con la hoja al 5 %) · (b) **pre-chequeo de anclabilidad** de los miembros del clúster ANTES de materializar la vista (el plan-primero de la casa aplicado al detalle) · (c) extender el gate de integridad al **fracaso PARCIAL** (hoy un detalle con 1 de 3 cotas migradas sobrevive — Placa viga) | INFORME §Adenda 4 |
| **H2** | La etapa **SECCIÓN** queda fuera del contrato del `ViewAuthorityEngine` a propósito (declarada en la traza): su entrada como señal es trabajo futuro **con su propia medida** | ARQUITECTURA §25.2 |
| **H3** | **PDFs de los 227** con el verbo `--exportar-pdf` (existe y nadie lo ha corrido en volumen) | PLAN_EJECUCION_94 §PASO 5.4 |
| **H4** | ⚠️ **B5 de §5 repite la referencia vieja del banco** (`20260723_195041`): al decidir el banco (SheetPlan) hay que releerlo con la referencia real, `20260731_141954` | §5 B5 de este documento |

**Corregido en el acto (27ª)**: 13 referencias rotas a «PENDIENTES §PLANES CERRADOS» (sección
eliminada en la depuración de la 97ª) ahora apuntan al **registro de documentos retirados** de
CONTEXTO_HISTORICO · enlace roto a `PLAN_CALIBRACION_AUTOMATICA.md` en la cabecera de ARQUITECTURA ·
`HISTORIAL_TANDAS_2` → `_3` en la operativa de cierre de sesión de CONTEXTO · detector 36/28 → 40/30 ·
banco «4 rojos» → 5 · suite 66/79 → 83 · la referencia de revalidación (ya no es una lista fija:
se elige por proyecto y cercanía) · base R1 del canario marcada como desfasada en CONTEXTO.

## 1.7 🧭 SHEETPLAN (100.6) — lo que queda tras medir S0-S3

> **DEPURADO (30ª).** S0 · S1 · S1.1 están **adoptados y en producción**; **S2 y S3 se midieron y
> los dos salieron NEGATIVOS**. Se borran de aquí; su relato vive en HISTORIAL §29ª-2/3, §30.9-12
> y su mecánica en ARQUITECTURA §29.1 y §30.4-30.5. Estado del frente en PLAN_SHEETPLAN §5.

**Lo adoptado** (⚡ en producción): `EnableComposeBeforeGrow` (**S1**: la hoja se decide DESPUÉS
de cerrar la composición — causa localizada: `tryGrowViews` vivía dentro de `if (fits ||
!canGrow)` y solo corría cuando el plano YA cabía) · `EnableScaleAwareGrow` (**S1.1**: se permite
crecer si el peldaño de la hoja mayor da a la PEOR vista ≥1 paso de hoja de escala — la válvula
RUIDO/INFORMACIÓN, evaluada con las escalas ASENTADAS).

**Lo medido en negativo, y por qué no se repite sin cambiar condiciones**:
- ⛔ **S2 (umbral hipersensible)**: 18 crecimientos en 2 proyectos ⇒ **DURO 11 · SOLAPE 6 · BORDE
  PURO 1**. El defecto de `ExhaustedCandidates` es real —etiqueta igual la cota cómoda y la
  ahogada— pero **mueve 1 de 18**. La traza `[S2]` se conserva como observación pura.
- ⛔ **S3 (parar la escalada que no alivia)**: hizo exactamente lo diseñado y **aun así regresó en
  el eje que decide** (`Document P008 78→69 · P011 80→78`, los otros 8 pares +0) mientras el
  **score SUBÍA** (P008 92→96). `EnableGrowthStopsWhenNoRelief` queda en `false`.

| # | Qué queda | Por qué |
|---|---|---|
| ~~**S3-v2**~~ ⚡ | ⚡ **ADOPTADO (31ª, 07-08, orden del usuario) — `EnableGrowthJumpsWhenNoRelief = true` EN PRODUCCIÓN.** ⇒ **EL FRENTE S3 QUEDA CERRADO**: S3-v1 refutado por su A/B · S3-v2 adoptado por la suya. El razonamiento de la orden, que vale más que el ahorro: *«la escalada no converge era señal CORRECTA; parar era acción INCORRECTA; saltar es acción correcta»*. **A/B POSITIVA (31ª):** B `20260807_114249` vs A `_111536`: **`Resumen` IDÉNTICO plano a plano** · **P008 conserva su destino A0 con UNA VUELTA MENOS** (`crece→kA2 → S3-salta-a-kA0 → crece→kA0` contra `kA2→kA1→kA0`) · **crecimientos 14→13** · 1 salto, el plano predicho · estructura y P011 intactos. ⚠️ Ahorro **modesto y declarado por adelantado**: 1 pipeline en 25 planos — la comparación honesta NO es «1 contra los 3 de v1», que se pagaban con el destino. ⚠️ Sigue sin cubrir P021. *(Descripción original abajo.)* **SALTAR, no PARAR**: si la escalada no va a converger, ir **directo a la hoja final en UNA vuelta** en vez de frenarla | Es la dirección que deja el negativo de S3, **con dato**: el destino A0 de P008 era CORRECTO (los números del humano: ocupación 18,2 vs 16,6 · escala 0,5 = 0,5) y parar cambia el DESTINO cuando lo que sobraba era el CAMINO. **La maquinaria ya existe** en el mismo bucle: `SALTO DE ESCALADA: la densidad predicha condena N tamaño(s) intermedio(s) — directo a X` ⇒ v2 = alimentar ese salto con la señal de no-convergencia. Mismo destino (Document intacto), dos pipelines menos. ⚠️ Decidir además qué hacer con **P021**, que escala A3→A0 **sin recibir un voto** (en A2 cabía —S3 no juzga un crecimiento que ya resolvió— y el salto por ESCALA de S1.1 borra la memoria de la culpable) |
| **S4** | Medir `[HojaPlan]` en el **tercer proyecto** (Depósito) | Dos proyectos dan 78 %/22 % pero con reparto distinto (84/16 vs 71/29): falta saber si la variación es de familia. Es observación y no compromete nada |


## 1.7-bis ✅ CRITERIO DE VISTAS PARA CHAPA PLEGADA — **FRENTE CERRADO Y ADOPTADO (30ª)**

> **SELLADO.** Los siete pasos (B1 · B1.2 · B2a · B2b · B3 · B4 · B3.1) están hechos, medidos y
> **en producción**. Se borran de aquí por la regla de este documento; su relato completo vive en
> **HISTORIAL §30ª (1-8)** y su mecánica en **ARQUITECTURA §30.1-30.3**.

**El resultado, en tres líneas**: el eje del pliegue se lee en espacio de MODELO (caras
cilíndricas del cuerpo plegado, sin COM nueva) → `BendViewSelector` decide la vista → entra como
`Required "Plegada"` al `ViewAuthorityEngine`, que **nunca veta un Required** → el ejecutor la
construye ACOTABLE. Con `EnableBendRequiredViews` + `EnableBendFaceReading` (los dos ⚡ADOPTADOS
el 06-08): **cobertura 15/15 Bent (100 %)** en los tres proyectos medidos · Document P002 56→61 ·
**P008 62→78** · P018 55→61, los no tocados +0 · precio declarado: P002 y P008 al banco.
**B4 validado de rebote**: con la Plegada compuesta, el techo rechaza el gemelo y el plano no lo
echa de menos.

⭐ **Las dos reglas de método que deja, y que sí sobreviven al cierre**:
- **«no responde» ≠ «no existe»** — `smd.Bends` no daba la geometría y la conclusión cómoda
  («patrón WELDMENT, la señal no existe») habría sido FALSA: estaba en
  `smd.FlatPattern.FlatBendResults`. Antes de cerrar un frente por falta de señal, sondear las
  vías alternativas y **declarar qué responde y qué no** (INVENTOR_BUGS §Chapa).
- **El orden del plan se validó solo**: B1 (leer) antes que B3 (regla) evitó construir el
  resolutor sobre una señal mal localizada.

⚠️ **Lo que NO cerró y sigue vivo**: el hueco de **cuántas** ortogonales — ver §1.8 (C2 medido) y
**PLAN_COBERTURA_VISTAS_100 §7**.


## 1.7-ter 🧹 «PrunePreLayout 2.0» — ampliar la poda previa a PIEZA y CHAPA (plan del usuario, 28ª)

> **De dónde sale**: la verificación de coherencia (HISTORIAL §28ª-15) demostró que la poda previa
> **no es un concepto universal sino un optimizador LOCAL de la ruta de estructura**. La pregunta
> natural —*¿tiene sentido ampliarla a las otras rutas?*— tiene respuesta **sí, pero no ahora**, y
> con tres condiciones que hay que cumplir **en este orden**.

**Por qué tendría sentido**: en pieza y chapa también nacen vistas mudas o duplicadas antes del
layout (saturación, ortogonales repetidas, restos de composición) y hoy **solo se podan tarde**.

| Condición | Qué exige | Estado |
|---|---|---|
| **A. B3 primero** | Si se activa en chapa **antes** de B3, la poda previa podría borrar justo **las vistas plegadas que B3 va a introducir** — el pruner las vería «mudas» porque aún no llevan cota | 🔴 **bloqueante**: B3 va delante, sin excepción |
| **B. El pruner debe RESPETAR los Required** | Hoy `MuteViewPruner` **no los conoce** (0 menciones). Tres vías: (1) enseñarle la señal `Required`, (2) **encapsularlo tras el `ViewAuthorityEngine`** — que ya sabe juzgar propuestas de poda con vetos declarados, y es la vía coherente con el contrato, (3) limitarlo a vistas sin geometría propia | 🔴 sin la (1) o la (2), activarlo en pieza/chapa **rompería la autoridad** |
| **C. Medir por ruta, como se midió en estructura** | Reduce escaladas · no baja Document · no toca Required. Nada se adopta sin su A/B | 🔴 |

⚠️ **El riesgo, dicho con precisión**: hoy la poda previa es segura en pieza/chapa **porque no
corre allí**, no porque respete nada. El día que se le pase `prunePreLayoutLevel` desde la ruta de
pieza sin cumplir (B), puede borrar una vista `Required`.

## 1.8 ⚠️ EL DÉFICIT DE COMPOSICIÓN QUE DESTAPÓ EL TECHO 1 (28ª)

Al matar el gemelo, **P008 quedó con 1 ortogonal donde el delineante usa 4** (humano `VC5/Ortho4`
· motor `VC2/Ortho1`), y su Document cayó 77→62. El gemelo NO era la causa: era el **maquillaje**
que tapaba el hueco (una figura repetida, sin información nueva, que sostenía el balance en 46,7
frente a los 43,6 del humano). **Quitarlo no empeoró el plano: hizo visible el déficit.**

| # | Qué | Dónde encaja |
|---|---|---|
| **C1** ⭐⭐ | ~~¿Por qué el motor documenta P008 con 1-2 ortogonales cuando el humano usa 4?~~ **REFORMULADO POR DATO (30ª)**: ya no es una pregunta sobre P008 — **C2 midió que el déficit es sistemático** (9 de 9 pares) y **B3/B3.1 demostraron que no es falta de señal** (cobertura 15/15). Lo que queda es **una autoridad sin dueño: cuántas ortogonales lleva una chapa**, hoy decidida por `var techo = 1` escrito a mano en `PartDrawingBuilder:489` | ⇒ El frente ya no es «cobertura de información / DimensionPlan» sino **PLAN_COBERTURA_VISTAS_100 §7**, cuyo Paso 4 acaba de cumplir su gate. Dos mitades distintas: la **Bent** (llega a 2 vía `Required`; falta la 3ª — territorio S2/S3) y la **Flat** (clavada en 1 **por construcción**: no tiene productor de `Required`). ⚠️ **El mecanismo NO es subir el techo** (resucitaría el gemelo que la 28ª mató) sino **un selector nuevo que emita `Required`**, que el engine nunca veta. 🔴 Precondición ✅ desbloqueada (humanos re-extraídos con orientaciones) — y su primera lectura **cambia el diseño**: las ortogonales «de más» del humano son en buena parte **por EJE (`X-`,`Y-`,`Z-`)**, no las canónicas |
| ~~**C2**~~ ✅ | Medir cuántas chapas del corpus tienen ese patrón (humano ≫ motor en ortogonales) antes de generalizar de un plano | **MEDIDO (30ª): la tesis NO se refuta — se AMPLÍA.** 9 pares de chapa con humano (TODOS de la Tolva 1000L `_110134` — el Depósito `_112804` aporta **0 pares**; cruzando `Document.OrthoCount` del motor contra el del `.decisions.json` humano) y **el motor va por debajo en los 9. Cero excepciones.** · **Bent n=5**: motor **1,80** ortogonales de media contra **3,40** del humano (Escudo vibrante 1 vs 4 · Soporte MVE 2 vs 4 · Cartela/Boca 01/Virola 2 vs 3) · ⭐⭐ **Flat n=4**: motor **1,00** contra **2,25** — *la chapa PLANA tiene el mismo déficit*, y ahí no hay hueco de lector que valga: **el techo `MaxOrthos: plana 1` (100.5.6) es una decisión de diseño que el corpus contradice en 4 de 4**. ⇒ **C1 deja de ser una hipótesis sobre P008**: el déficit de ortogonales es sistemático en chapa, plegada Y plana. ⚠️ **Límite declarado**: n=9 (12 con los 3 del canario, que van en la misma dirección: motor 1 vs humano 3·4·2) y las dos corridas eran **anteriores a la adopción de B3.1** ⇒ el lado del motor era una **cota INFERIOR**. ✅ **RE-MEDIDO (31ª)** con la corrida de Tolva del código de hoy (`20260807_102244`), comparando composiciones `[Composicion] chapa(...)` contra `_110134`: **B3.1 mueve 2 de las 6 Bent** —**Cono 1** y **Escudo vibrante** pasan de `Desarrollo` a `Desarrollo+Plegada`— y **no toca NINGUNA de las 4 Flat**. ⇒ **(a)** en la mitad **BENT** el motor sube de **1,80 a 2,00** ortogonales y el hueco baja de **+1,60 a +1,40** (el Escudo pasa de −3 a −2, exactamente lo previsto); **(b)** ⭐ en la mitad **FLAT la salvedad se disuelve: la medida ya era EXACTA** —las 4 siguen en `Desarrollo`, una sola ortogonal— así que **1,00 vs 2,25 (4 de 4) se sostiene sin asterisco**, y es justo la mitad donde vive el frente. ⚠️ Lo re-medido es el RECUENTO (de las composiciones aplicadas); el reparto por EJES exigiría re-extraer decisiones de esa corrida |

## 1.9 ✅ EL AGUJERO DEL PLANIFICADOR — CAZADO Y ARREGLADO (31ª)

> **ARREGLADO el mismo día** (orden del usuario: *«primero arreglar el planificador, después
> commitear»* — código nuevo no se apila sobre un árbol roto). `EstructurasConFichero` filtra las
> estructuras **de primer nivel Y las anidadas** (`SubStructures`, recursivo: un miembro virtual
> puede aparecer a cualquier profundidad), rechazando rutas inexistentes o con caracteres
> inválidos (`Path.GetInvalidPathChars()` + `*`), y **declarando cada exclusión** en el log.
> ⚠️ **Dónde va el filtro importa**: en los BUCLES DE GENERACIÓN, **no** donde se construye
> `structures` — esa lista alimenta también el `PartsList` del plano de CONJUNTO, y la regla de la
> 30ª es que **el BOM no se toca** (el componente existe en el ensamblaje; lo que no existe es su
> fichero). Así el único efecto es dejar de intentar un plano imposible.
> ⚠️ **La suite NO alcanza este código** (`App/Program.cs` no tiene cobertura unitaria): su gate
> es la corrida sobre la Tolva 1000L, el único sujeto con el caso.

**El defecto, para el registro:**

`SoloConFichero` (30ª) excluye los miembros virtuales de factoría (`*LocalDocs*`) **solo donde se
llamó**: `structure.Parts` y las piezas sueltas. **La colección `structures` NO pasa por él**, así
que un miembro virtual que aparece como SUBENSAMBLAJE sí se encola y revienta al crear su carpeta
—el `*` no es un carácter válido en rutas Windows—:

```
No se pudo generar la estructura '…Tolva polvo 1000L.iam*LocalDocs*xA*swb505_mm_s2_w_stabilizer_asm.iam':
System.IO.IOException: El nombre de archivo, el nombre de directorio o la sintaxis … no son correctos.
```

**No es una regresión nueva**: el mismo error está en la corrida de la 30ª (`_110134`), donde
pasó desapercibido porque la corrida sigue adelante y el recuento «28 excluidos» era de piezas.
⇒ el «0 errores» que se le atribuyó al fix era **de su mitad medida**, no del planificador entero.

**Arreglo**: pasar `structures` por el mismo filtro antes de recorrerlas (o filtrar por ruta
válida en `Path.GetInvalidPathChars`), y declararlo igual en el log. Barato y sin A/B: no cambia
ningún plano — solo deja de intentar uno imposible. ⚠️ Verificar de paso si el mismo agujero
existe en la ruta de CONJUNTO.

## 1.10 ✅ PAPERCUT DEL CI — ARREGLADO (31ª)

> **CERRADO el mismo día.** `CI.ps1` elige ahora la corrida más reciente **cuyo proyecto coincide
> con el del banco** (la carpeta única bajo `Planos`, mismo criterio que `ScopeOfRun`), y si no
> hay ninguna **omite los niveles 3 y V DECLARANDO por qué** —en amarillo, como ya hacía el
> cotejo sin corpus— en vez de validar contra un proyecto ajeno.
> **Probado por su lado malo** (la disciplina de la casa, con las corridas reales del día):
> · banco del canario con una **Tolva MÁS RECIENTE** por delante ⇒ elige el canario ✅
> · banco de Tolva ⇒ elige la Tolva ✅ *(el inverso, para que no sea un filtro que acierta por
>   casualidad siempre devolviendo lo mismo)*
> · banco de un proyecto **sin corridas** ⇒ **OMITE declarando**, no se cuela otro ✅
> Efecto inmediato: el nivel 3 pasó de «REGRESIÓN — 25 ausentes, 27 nuevos» (falso) a
> **«7 planos por debajo, 0 ausentes»** — los rojos declarados, que es el estado real.

**El defecto, para el registro:**

`CI.ps1` elige *«la corrida más reciente completa»* y le pasa `--banco`. Pero **el banco está
construido sobre el canario (14142-9077-301)** y la corrida más reciente puede ser de cualquier
proyecto. El 07-08, con una corrida de Tolva por delante, el CI escupió:

```
Veredicto: REGRESIÓN — 0 planos por debajo del banco, 25 ausentes.
Planos nuevos no listados en el banco (27): …
```

**Ni un plano por debajo**: son dos proyectos distintos. El rojo es 100 % falso.

⚠️ **Por qué merece arreglo y no una nota**: un rojo espectacular y falso o hace perder el rato, o
—peor— **enseña a ignorar el rojo del banco**, que es justo la salvaguarda que no debe perder
credibilidad. Es el mismo daño que la documentación obsoleta: no deja un hueco, **dirige mal**.

**Arreglo**: que el nivel de banco elija la corrida más reciente **cuyo `ScopeOfRun` coincida con
el proyecto del banco** (`ScopeOfRun` ya existe en `Program.cs`), y si no hay ninguna, **saltarse
el nivel declarando por qué** (amarillo), como ya hace el cotejo de conocimiento cuando no hay
corpus. Sin A/B: es utillaje, no motor.

## 1.11 ✅ LA SEÑAL DE TALADROS EN CHAPA — NO FALTA: SERÍA INERTE (31ª)

`ArbitrationRequiredView` solo existe si `sheetMetal == null`. **Medido antes de arreglarlo**
(`[Canto]` extendida a toda la chapa, corrida quirúrgica de 7 planos): **22 piezas de chapa,
0 taladros de canto, ~109 de cara**. Todo taladro atraviesa la CARA ⇒ su vista redonda es la de
cara ⇒ en chapa esa es el `Desarrollo`, **la vista principal, que siempre está** ⇒ la regla no
tendría a quién corregir. **No se implementa: sería inerte** (como `EnableHoleViewSelection`
contra la rejilla completa). ⚠️ Límite: **3 de 7 plegadas «no reconocidas»** (cara mayor oblicua)
y son **P004 y P008**, las que ya costaron al lector en B3 — sobre ellas no se afirma nada.
Detalle: HISTORIAL §31.12.

## 2. AUDITORÍA INTEGRAL (94ª) — lo que sigue accionable

> 15 entregables en **[auditoria/](auditoria/)**; empezar por [AUDIT_FINAL.md](auditoria/AUDIT_FINAL.md).
> **0 hallazgos P0.** (R1/R4/R8/R9 cerrados y borrados de aquí.)

| # | Hallazgo | Sev. | Acción | Bloqueo |
|---|---|---|---|---|
| **R2** 🟢 | **F-02**: `DocumentPlanner.Plan` tiene **UN SOLO llamador** (`PartDrawingBuilder`). `StructureDrawingBuilder` (844 líneas) y `SheetMetalDrawingBuilder` (370) tienen **0** | **P1** | Extender el `DocumentPlan` a las 4 rutas, **una por tanda con su A/B**, empezando por **CONJUNTO** | ✅ Desbloqueado. ⚠️ El Depósito casa **1 plano de 28** y es justo el conjunto: es el sujeto correcto para esta tanda **y solo para ella** |
| **R3** | **F-06**: «qué cota debe llevar este plano» **no tiene propietario** — el flujo es `Retrieve → 11 fases de filtrado → plano`: el sistema **FILTRA, no ELIGE** | **P1** | PASO 3 del PLAN_EJECUCION_94 (productor de las cotas que faltan) | Después de R1 sin excepción: añadir cotas mueve score y Behaviour a la vez |
| **R5** | **F-08**: el borrado de cotas está en **33 puntos de 5 ficheros**; no se puede afirmar que ninguno borre una cota crítica | P2 | Instrumentar el borrado: quién y por qué | Ninguno |
| **R6/R7** | **F-05**: sin métrica de **proximidad excesiva** (`MinDimensionSpacingMm = 7,0` declarado **sin consumidor**) ni del **leader como obstáculo** | P2 | PASO 2.1 del plan 94. ⛔ El recuento de leaders que cruzan textos va **antes** de escribir la regla | Ninguno |
| — | **F-07**: decisiones de planificación en la capa COM y los 15 knobs apuntando al ejecutor | P3 | Deuda **declarada**, no defecto del plano. Sin acción | — |

### 🧭 REFERENCIA VIVA del gate de comportamiento (para poder medir)

**Líneas base** (`banco-behaviour.csv`; Behaviour · Document · Drafting · Layout):
Soportación `11543-10-400` → **80·70·87·82** (ref `20260730_102224`) ·
Depósito `12659-20-300` → **81·67·78·97** (ref `20260731_092531`) ·
Canario `14142-9077-301` → **84·75·88·88** (ref `20260731_141954`, añadida en la 98ª al adoptar 0.1).

**Veredicto**: `--comparar-decisiones` sale **0** si ni Document ni Layout regresan más de **1 punto**,
y **3** si alguno lo hace. Precondición: `--decisiones <corrida>` **antes**, o dice «0 generado(s)» y
sale 2.

⚠️ **Lo que el gate NO cubre**: mide solo los planos que el comparador **empareja**, y esa cobertura
cambia por proyecto — canario **10/25** · Soportación **10/20** · Tolva **2** · **Depósito 1 de 28**.
Un exit 0 sobre cobertura pobre puede ser **delta 0 por inacción**.

---

## 3. FASES PENDIENTES DE LOS PLANES VIVOS

> ⚠️ Las fases del Alignment se escriben `ALIGN-A2…A5` porque `A1/A3/A4` significan otra cosa en §5.

| Fase | Plan | Qué falta | Bloqueado por |
|---|---|---|---|
| **ALIGN-A2** | Alignment | Matcher de proximidad pleno (N3 declarado, jamás presentado como hecho) | — |
| **ALIGN-A3** | Alignment | Integrar con el Profesor: `PieceClass` con features reales | ALIGN-A2 |
| **ALIGN-A5** ⏸ | Alignment | Consumo en generación (plan de acotación guiado) — **APLAZADO**: exige enlace exacto sobre el corpus HUMANO, que hoy no existe | Decisión |
| **PLS-1** | PLS | Cosecha en volumen + clasificación por proceso | Sesiones + decisión del usuario |
| **PLS-4b** | PLS | `DecisionPredictor` CBR: recomendación → consumo | Gate E2 (corrida) |
| **PLS-5b** | PLS | `DifferenceMiner` + Learning Loop con caudal real | Volumen |
| **P5** | Profesor | `ExceptionMiner` (la joya causal: por qué se rompe la regla) | ALIGN-A2 + volumen |
| **P7** | Profesor | `DifferenceMiner` → `LearningLoop` (promociones solo con medida) | Volumen |
| **J3** | Scores | `ManufacturingScore` v1 sobre la señal existente | ALIGN-A2 |
| **J4** | Scores | Selección jerárquica en el DSO (4 filtros en cascada) | E2 + PLS-4b |
| **J5** | Scores | Árbol de N planes candidatos filtrados en cascada | J4 |
| **CRIT-P** | Criterio | `DecisionPrinciple` (Situación→Objetivo→Criterio→Decisión→Resultado); ~200-400 sólidos | Causalidad ≥60 % (hoy **0 %**) |
| **PKE-P2** | PKE | Re-analizar los 227 preguntando en orden **CAUSAL**. Criterio: ≥60 % de hechos con porqué | Fases E y D del criterio |
| **PKE-P5** | PKE | Consenso manual con ChatGPT vía `conocimiento.md` | Del usuario |
| **PKE-P6** | PKE | Promoción F15 del primer candidato que cruce (`repetidas-espejo` 18/18, faltan 2 casos) | Volumen |
| **E9** ⛔ | Vistas mínimas | **CERRADO EN NEGATIVO (94ª)**: quitar vistas sube el score y ALEJA (Document 77→72/74, Layout 88→73). Flag OFF | ⭐ **Re-medir (P2 de la 98ª)**: aquel Layout se hundió por los **huecos**, y la re-planificación ya existe. Vigilar la **cobertura de unión** |
| **D9-resto** | Motor | Layout de posiciones + **ANGULARES de bocas** (19-24 % de las cotas de conjunto humano en Tolvas) | Corrida |
| **DELTA-3** | Criterio | Re-medir «cavidad/taladro ciego ⇒ corte»: su evidencia era la legenda permutada | Medida interior↔sección real |
| **DELTA-5** | Criterio | Reformular: el reparto en DOS planos no lo ve un comparador plano a plano | Diseño: comparar CONJUNTOS de planos |
| **CRIT-E-resto** | Criterio | Re-correr el minado estratificado sobre los 176 limpios y comprobar ≥1 patrón que la mezcla escondía | Corrida data-only |
| **ESTRATO-POLÍTICAS** | Conocimiento | A/B de `EnableStratumPolicies`: falta **1 línea por llamador** (pasar el nivel) + su corrida. Hoy **0 de 20 planos** cambian | Corrida |
| **MINEROS-ESTRATO** | Conocimiento | A/B del flag + re-medir sobre el corpus limpio de 176 | Corrida |
| **POLÍTICA-PROVISIONAL** | Conocimiento | Una política `Provisional` (67 %) decide igual que una `Active`; dejar de consumirlas **cambia la salida** | Su A/B |
| **COMPLEJIDAD-proxy** | Conocimiento | Calibrar el proxy de complejidad contra la banda real de nº de cotas | Corrida que compare ambas |
| **ESTRUCTURA-vs-CONJUNTO** | Conocimiento | Elegir discriminante: el weldment de Inventor **no existe** en el corpus (0/180) | Diseño (carpeta del proyecto · piezas soldadas dentro) |
| **PKE-P3b-resto** | PKE | Re-medir soldadura (el `SubType` corregido) y el grupo K | Corrida data-only |

---

## 4. IMPLEMENTADO PERO SIN VALIDAR (que compile no cierra un punto)

| # | Qué | Qué falta |
|---|---|---|
| **V-recetas v2** 🟡 | Receta = COMPOSICIÓN: `MaxOrthoCount` hace que el recorte caiga sobre ORTOGONALES, y sección en el plano de PIEZA con doble llave (receta + geometría interior) | **Su corrida**: medir si Soportación recupera el documento 73→62 |
| **Geom-hoja** ⛔ | Cotas y radios dentro del margen (`SheetGeometry` + violación dura) | **A/B HECHA, NO adoptado**: destapa un defecto real (P008: cota fuera 358 mm) pero el optimizador no puede corregirlo ⇒ banco regresa permanente. **Decisión del usuario** (regenerar banco con QA estricto) o arreglar antes el rescate de anclas lejanas |
| **`HoleViewSelector` composición** | La mitad de composición de la regla de taladros | Un caso donde muerda: hoy las 3 orientaciones estándar sobreviven al recorte |

---

## 5. POR TIPO DE BLOQUEO

### A. Solo requieren LANZAR CORRIDAS (código listo)

| # | Qué | Coste |
|---|---|---|
| A1 | **Medición §10 completa**: 2 pasadas (baseline vs calibrada) sobre los 227 → Behaviour y delta. Hoy solo sobre 6 planos del 14142 | Horas/día; `-Max N` para acotar |
| A3 | Motores gateados a miniproyecto COM: contacto FINO por coplanaridad · 1ª corrida del perfil Assembly **[⏸ Fase II]** · `SheetMetal` desde el flujo de pieza | 1 sesión cada uno |
| A4 | Corrida F.1b residual: un `.iam` con eje+rodamiento y una pieza ROSCADA | 1 corrida sobre un modelo que los tenga |

### B. Decisiones de ESTILO/ESTRATEGIA (del usuario)

> ⛔ **NO HACER CASO a las medidas atadas a PLANOS CONCRETOS** (P010, P015, P019…): se tomaron con el
> sistema prematuro y **no son criterio de nada**. Mover un knob exige **medida NUEVA**.

| # | Qué | Dato disponible |
|---|---|---|
| B1 | Adoptar o no `EnableSemanticLayoutPriority = false` por estilo | Score-neutral (+2), dirección del delineante |
| B3 | Destino fino de `LocalPressureCost` | A 150 regresó; hoy 60; si se bisecta, valores <150 o solo familias no-Chapa |
| B4 | **¿Subir `pro_leader_high_cost` de 700 a 800?** (la fila Chapa quedó descartada como causa: las corridas van sin calibración y el defecto sigue) | En la dirección del defecto medido (leaders de hasta 737 mm) |
| B5 | Referencia del banco: CON calibración vs SIN, al regenerarlo | El banco vigente es `20260723_195041`; decisión al hacer `--banco-crear` |
| B6 | IA híbrida · gemelo digital · 2ª fuente de consenso multi-experto | Diseño en PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR; falta tu decisión de API/coste |
| B7 | Ergonomía Desktop (WPF) · Track IDES Vol II | Decisiones de rumbo/UX |
| **B8** | **Fase II**: `politicas-montaje-conjunto.json` (49 políticas) y el perfil Assembly | Decisión de rumbo: hoy el foco es FABRICACIÓN |

### C. Requieren al DELINEANTE (sesión humana)

| # | Qué | Por qué importa |
|---|---|---|
| C0 | **Acotar 5 samples como referencia propia** (~3 h Inventor) → `Samplescotados\` + README de criterio | Al existir, la calibración vs acotados y el banco corren solos |
| C1 | **Sesión con 10-15 planos impresos**: cada marca suya → regla/umbral/perfil | El pendiente más antiguo; valida el estilo aprendido |
| C2 | Vocabulario/reglas de oficio (secciones por utilidad, detalles por prioridad, globos, BOM fino) | Solo esa sesión da ese conocimiento |
| C3 | Métricas de claridad + validación humana ciega A/B/C/D | Definir «claridad» sin sesgo exige calibrar contra él |

### D. Requieren DATOS ACUMULADOS o VOLUMEN

| # | Qué | Qué falta |
|---|---|---|
| D1 | **Learning Loop pleno**: el mecanismo está hecho; la mejora sostenida necesita caudal | Soporte mínimo por patrón = **8**; hoy Estructuras 69 · Tolvas 50 · Dis. mecánico 25 · Depósitos 8. Para que MUEVA el conocimiento: **50-100+ por familia**, meses de producción |
| D2 | Estrategias/memoria/aprendizaje continuo · Experience Repository | Que `conocimiento.csv` acumule MESES |
| D4 | Mining de FIRMAS por familia · Assembly Grammar generativa | Volumen; sustratos listos |
| D5 | Optimización probabilística (beam/MCTS/annealing) | **Medida** de que el descenso actual se queda corto — no existe |
| D6 | NÚMEROS que solo una medida fija: pesos del QA semántico/funcional, `StrategyScore`, `adn_*`/`decision_*` (hoy 0) | Inventarlos DEGRADA — exige medida contra el delineante |

### E. Código GATED a CORRIDA (cambia la salida del generador calibrado)

| # | Qué |
|---|---|
| E2 | **Document Strategy Engine pleno**: que el `DocumentPlan` DECIDA vistas/iso/escala desde la KB, no del perfil |
| E3 | **Layout v3**: vaciar el Layout de decisiones (solo organiza) + peso de score del QA semántico |
| E4 | **F1a residuo**: secciones del conjunto por la ganadora del DSO; vistas del despiece **[⏸ Fase II]** |
| E5 | **F1d pleno**: DSO Fase 2 (simular con claridad/QA), % real de información por vista, Critic que RE-PLANIFICA |
| E6 | Detalles post-layout (bucle presión→detalle→re-layout) · optimización multinivel |
| E8 🟡 | `DraftingStandards`: lo que queda **no es migración sino A/B** — la serie ISO 5455 pura quitaría las escalas 0,005 y 0,04 que el motor usa |
| E10 | **Cotas/radios demasiado lejos**: experimento de calibración sobre `DisplacementCostPerCm`/`LeaderLengthHighCost`/`LeaderCostFactor`. Referencia: leader_media humano ~40 mm vs 70+ del generador |

### F. Código AMPLIABLE (sin corrida; valor menor o bloqueado por el lector COM)

| # | Qué | Bloqueo |
|---|---|---|
| F1 🟡 | Datum FUNCIONAL fino (cara mecanizada vs corte) — **AUDITADO contra el código (03-08)**: el datum funcional GRUESO ya existe (`DatumSelectionEngine` elige A/B/C desde caras de montaje/apoyo + eje, con razón; `FunctionalSurfaceRecognitionEngine` distingue SupportPlane vs MountingFace). Lo que falta es EXACTAMENTE el «fino»: mecanizada-vs-corte exige señal de acabado/proceso POR CARA que ningún lector da | Feature recognition (bloqueo VIGENTE, verificado). **Consumidor listo (19ª): `ViewAuthorityEngine.Purposes`** |
| F2 🟡 | Feature recognition: cajera rectangular, simetrías, fillet cóncavo — **AUDITADO (03-08)**: cajera/resalte CILÍNDRICOS ✅ (`PocketAndBossRecognitionEngine`, 85ª-bis — era el «F.2a no escrito»); simetrías 🟡 a nivel RELACIÓN/producto (`GeometricRelationEngine` simetría+concentricidad · `EngineeringContextEngine.HasSymmetry` por repeticiones+patrones); cajera RECTANGULAR ⛔ («exige lazos de aristas», declarado en el propio motor) y fillet CÓNCAVO ⛔ (hoy lo captura `HoleRecognitionEngine` como agujero, declarado en `ChamferAndFilletRecognitionEngine`) | Adyacencia/lazos de aristas — bloqueo VIGENTE, verificado en los dos motores. **Consumidor listo (19ª): `ViewAuthorityEngine.Required/Purposes/HasSymmetry`** |
| F3 | Fuentes extra del vocabulario (iProperties CUSTOM, campos de BOM) | Ampliación del LECTOR COM |
| F4 | Mapeos geométricos de FUNCIÓN adicionales | Cuando haya casos reales |
| F5 🟢🟡 | Métricas de asociación fina — **PARCIALMENTE RESUELTA (04-08)**: ✅ `view_unique_information_pct` CABLEADA Y VIVA (`.metrics.csv`; piezas del conflicto 66,7 % · DIN 125 0 %) · ✅ la asociación cota↔característica tiene ya TRES escalones solo-snapshot implementados y en suite (valor Ø-o-radio · ancla-sobre-círculo N-geom · **arista compartida por `EdgeKey` N-geom-arista**), consumidos por `[Reasignacion]`; **dato final (corrida `_111248`): Fijacion 80 Frontal 5→5 CON DESTINO, 0 sin asociación** — la cadena valor→círculo→arista resuelve el caso completo | Quedan: toleradas-en-cadena y `reading_path_cost` (siguen NotAvailable — mining fino real). **Consumidores vivos: `ViewAuthorityEngine.ExclusiveInfo` + `DimensionPlanner.ProposeReassignments`** |
| F6 | Métricas §5 sin señal (claridad narrativa, composición fina, runtime) | Cada una entra cuando su evidencia exista |
| F7 🟡 | Engineering Reasoning ampliado (principal/secundaria por bbox, cadenas de fabricación) — **AUDITADO (03-08)**: la BASE existe (`EngineeringReasoningEngine.Understand`: Principal/Secondary por GRADO del grafo + función portante; consumido por `EngineeringContextEngine`, 7 ejes). La ampliación NO: `ProductNode(Reference, Name, Type, Function)` sigue SIN bbox/volumen y no hay cadenas de fabricación — el propio motor lo declara («ampliación cuando esa señal viaje al grafo»). ⚠️ Cruce con la 17ª: la DOMINANCIA de vista (P100) ya es expresable en `CompositionPlan.WithPrimary` — si F7 se retoma, que alimente ESO, no otro decisor | Que bbox/cadenas viajen a `ProductNode` (bloqueo VIGENTE, verificado). **Consumidor listo (19ª): `ViewAuthorityEngine.PrimaryHint`** |
| F8 | **Decision Priority Engine**: qué elimina/mueve/mantiene el delineante en conflicto | Lo OMITIDO no es observable en un `.idw` terminado |
| F10 | GeometryLinkEngine + AnnotationExtractor (soldaduras, rugosidades, datums-marco) | Ampliación del lector; absorbido como ALIGN-A1/A2 |
| F11 | Knowledge Graph de DATASET con query | Aditivo; tanda propia |
| F12 | `DecisionSequenceMiner` pleno (secuencia temporal del delineante) | NO observable en un `.idw`; solo la sesión §C1 |
| F13 | Condiciones nuevas de inferencia (pieza alargada, material, espesor) | Que esa señal viaje al `DraftingDecisionSet` |
| F14 · F16 · F21 · F22 | Cosecha documental: GrabCAD (login manual), cosecha real en volumen, portales con login, APIs restantes | Login/licencias/decisión del usuario. ⚠️ **Prioridad relativa BAJA** desde el Alignment: mejor extractor sobre pares trazables > 50.000 PDFs |
| F17 | Procedencia ENRIQUECIDA por política (Empresa/Proyecto/Universidad) | Aditivo |
| F18 | PCTKE: pre-score de FORMACIÓN, parser estructural, patrones en inglés, corpus de normas | Licencias = decisión del usuario |
| F19 | **Lector SolidWorks** (.sldprt/.sldasm/.slddrw) | Dependencia/licencia = decisión del usuario |
| F20 | Validation Framework documental (calidad documental fina) | Análisis vectorial fino de PDF + volumen |
| G1 · G2 | ~50 docs de detalle del MASTER_DOCUMENTATION_PLAN + diagramas UML | 6 clave ya escritos |

---

## 6. INACTIVOS CON MOTIVO (revertidos o durmientes — referencia rápida)

| Inactivo | Motivo (evidencia) | Se enciende cuando |
|---|---|---|
| ⭐⭐ `EnablePrunePreLayout` — ⚠️ **NO es un mecanismo general: es un OPTIMIZADOR LOCAL DE LA RUTA DE ESTRUCTURA** (verificado en código y confirmado por la A/B, 28ª: `prunePreLayoutLevel` solo lo pasa `StructureDrawingBuilder`; las únicas diferencias entre brazos salieron en E01/E02/E03). **Sustituye** a la poda tardía, no la complementa. **No convive con S1** (`StructureDrawingBuilder` no pasa `tryGrowViews` ⇒ S1 nunca actúa en estructura). **No toca Required por accidente de rutas, no por diseño** — `MuteViewPruner` no los conoce | Medido **dos veces**: no pierde cotas (2ª A/B) pero **no aportaba** — Document −1 y banco sin mejorar | **SU CONDICIÓN SE CUMPLIÓ EL 05-08 (28ª)**: al adoptar **S1** el proyecto decidió, con medida, que **prefiere hoja menor** a cambio de cerrar antes la composición. Su medida vieja (E03: 4 vueltas hasta A2 1:10 con poda tardía vs **1 vuelta quedándose en A3 1:20** con la previa) es *literalmente* el efecto de S1, y el −1 de Document se midió en un régimen que ya no existe (sin contrato de composición, sin supresión informada, sin S1) ⇒ **RE-MEDIR** |
| `EnableRowContract` | ⛔ **A/B NEGATIVA (98ª)**: los `cruce-linea` de E01 **SUBEN 8→11** (score 81→79) — confinar la cota a su banda quita la escapatoria vertical y el conflicto reaparece como cruce. Unión intacta (E01 9/15 · E03 3/6), Behaviour idéntico 84·75·88·88 (E01 Documento 77→**79**, único delta). Corridas `20260803_070403` (ON) vs `20260731_141954` (OFF) | Bajar `RowViolationCost` hacia 800 (rango [800,2000]) **o** implementar el paso 3 del reparto (el planificador SUBE de fila si no hay sitio), que hoy no existe |
| `EnableMinimalViewStart` (E9) | Quitar vistas sube el score y ALEJA del delineante | ❌ **NO reabrir (revisión 28ª)**: la rejilla para N vistas ya existe, pero su objetivo lo cubre mejor la **supresión informada** — que decide con la matriz de cobertura en vez de adivinar el arranque. Su señal sigue tipada (`MinimalStartAllowed`) por si una medida futura la resucita |
| ⚰️ `EnableHoleViewSelection` | La reposición-parche sustituía la vista equivocada (A/B negativa 98ª); sigue **false** | **Candidato a BORRADO (revisión 28ª)** — no a reactivarse: su mitad benigna viaja como `Required` al árbitro **ADOPTADO** ⇒ el traslado está DEMOSTRADO por trace y la regla de la 13ª ya permite retirar el cadáver. Primer nombre del inventario de MUERTE de módulos (PLAN_GOBIERNO §P3) |
| `EnableBaselineScheme` | REVERTIDO con medida: regresión de cobertura-unión en E01/E03 | Re-diseño + corrida que pase el banco |
| ~~`EnableCompositionAuthority`~~ · ~~`EnableInformedViewSuppression` + `EnableEmptyDetailRollback`~~ | ⚡ **YA NO SON INACTIVOS — ADOPTADOS en la 27ª (04-08, orden del usuario)** con confirmación `20260804_124145` (IDENTICAS · gate R1 exit 0). El relato completo de sus A/B (v1 negativa → paridad · `_113352` negativa → enigma del juez → detalle vacío → rollback → `_120709` positiva) vive en INFORME_100_5_4_SUPRESION.md y HISTORIAL §100ª | — |
| `EnableRecipeBudget` | **Behaviour 83→80**: la mediana del estrato es un OBJETIVO, no un techo | Solo con un techo por estrato FINO, sin probar |
| `EnableStratumPolicies` | 0 de 20 planos cambian (el puente pedía el nivel equivocado) | Tras la corrección de 1 línea por llamador |
| Pesos `adn_*`/`decision_*`/StrategyScore/QA sem-fun | Inventarlos DEGRADÓ — doctrina D6/D7 | Medida contra el delineante que los fije |
| Reutilización de vistas (PartGrid) | Durmiente: sin caso real | Aparezca el caso |
| `politicas-montaje-conjunto.json` · perfil Assembly · contacto fino · SheetMetal-desde-pieza | Escritos, JAMÁS corridos | Fase II / su sesión de validación |
| `EnableSemanticLayoutPriority` | Decisión de ESTILO del usuario (B1) | Tu decisión |

---

## 7. REGLAS DE MÉTODO VIGENTES (lo que gobierna cualquier tanda)

| Regla | Su medida |
|---|---|
| **Un promedio no protege del daño concentrado** | Soportación pasó el gate con «−1, dentro de tolerancia» mientras un plano perdía **8**. Toda A/B se cierra **plano a plano** con `decisiones-coincidencia.csv` × la estadística del mecanismo |
| **La cobertura del comparador manda quién puede juzgar** | Canario 10/25 · Soportación 10/20 · Tolva 2 · **Depósito 1/28**. Si los planos que el cambio TOCA no están emparejados, el exit 0 es **inacción** |
| ⭐ **NO TODO CRECIMIENTO DE HOJA ES UN COSTE: crecer para GANAR ESCALA es un beneficio documental** (28ª) | **E03 medido**: la Trasera se poda en los DOS brazos (`ViewCount 4 · OrthoCount 3` idénticos), pero con poda TARDÍA el plano no cabe en A3 → **crece a A2 y RE-ESCALA de 1:20 a 1:10** (ocupación 8,7 %), y con poda PREVIA cabe en A3 y **se queda a 1:20** (ocupación 4,5 %). El humano dibuja a **1:8 con 28 % de ocupación** ⇒ **Document 90→85**. El daño no vino de podar: vino de **NO crecer**. ⇒ La pregunta correcta nunca es «¿cabe?» sino **«¿se crece por RUIDO o por INFORMACIÓN?»** — evitar un crecimiento inútil está bien; evitar uno que doblaba la escala, no |
| **Decidir la composición antes de acotar hace perder cotas** | Tercera medición (RecipeBudget · E9 · poda previa) |
| **El juez tiene que VER el mecanismo** | El QA se construía antes de la poda y su «verde» no significaba nada |
| **La mediana del estrato es un OBJETIVO, no un TECHO** | El motor acota DE MENOS (3,5 vs 8,3): un techo solo lo aleja |
| **El canario no valida recetas** | `14142` no tiene receta de familia: el resultado «idéntico» es inacción, no inocuidad |
| **Depósitos no tiene receta en ningún nivel** | El outlier más informativo es el que el soporte deja fuera. Alternativa: agrupar por **tipo de pieza** |
| **Un recuento automático no es un hallazgo** hasta intentar refutarlo | 134 tipos «muertos» eran **9** |
| **Un motor sin consumidores no cambia nada** | `HoleViewSelector` llevaba una tanda escrito sin un solo llamador |
| **Un flag ON no es un flag que actúa** | Probarlo por log o por salida; costó dos A/B |
| ⭐ **NO SE ELIMINA AUTORIDAD «APARENTEMENTE» REDUNDANTE** (13ª entrega, 100.2): solo tras demostrar con `CompositionDecisionTrace` que otro módulo asume la decisión SIN pérdida de información | El conocimiento se traslada como señal (Preferred/Required/Forbidden + Reason), jamás se borra — evita que la limpieza arquitectónica elimine saber del sistema |
| ⭐ **NINGÚN OPTIMIZADOR SOLUCIONA POR GEOMETRÍA UNA DECISIÓN DE CAPA SUPERIOR** (11ª entrega, FASE 100) | Los 237 mm de P010 no eran fallo del optimizador: el detalle estaba en una región conceptualmente mala — P1.b lo demostró moviendo el detalle (+9, leader 237→186). Vista incorrecta→ViewPlan · detalle mal situado→DetailPlan/SheetPlan · cota que sobra/falta→DimensionPlan · solape entre cotas válidas→Layout |
| ⭐ **OBSERVAR ANTES DE RESTRINGIR** (98ª, 2ª revisión del usuario): ninguna regla se convierte en coste/restricción sin medir antes si el delineante la respeta | El RowContract (cruces 8→11 por confinar sin válvula) y el corpus PRO (mezclar familias = 43 % de las hojas HUMANAS: el coste a medio implementar habría alejado del estilo). El instrumento es `--pro-corpus` |
| **Un coste sin vía de escape provoca el defecto vecino** | RowContract: la cota confinada no puede subir de fila (el paso 3 del planner no existe) y el conflicto reaparece como cruce. Todo contrato nuevo necesita su válvula ANTES de encenderse |
| **Trampas de comparación** | No comparar `.quality.txt` por hash (`tiempo_analisis_ms` es un reloj) · no juzgar por exit code · `--comparar-decisiones` exige `--decisiones` antes · en PS 5.1 **`$a` ES `$A`** |
