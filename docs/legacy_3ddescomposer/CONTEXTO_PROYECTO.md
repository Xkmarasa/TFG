# Contexto del proyecto — estado actual

> **Punto de entrada de cada sesión.** Este documento es COMPACTO a propósito (36ª tanda;
> re-desglosado en la 99ª: aquí solo lo VIGENTE, el registro en CONTEXTO_HISTORICO.md):
> - Bitácora completa en TRES tomos: tandas 1ª-50ª → [HISTORIAL_TANDAS_1.md](HISTORIAL_TANDAS_1.md)
>   (congelado); 51ª-98ª → [HISTORIAL_TANDAS_2.md](HISTORIAL_TANDAS_2.md) (sellado); 99ª+ →
>   [HISTORIAL_TANDAS_3.md](HISTORIAL_TANDAS_3.md) (las nuevas se APPENDEAN allí al cerrar sesión).
> - Bugs y semántica real de la API COM de Inventor → [INVENTOR_BUGS.md](INVENTOR_BUGS.md)
>   (**leer antes de escribir cualquier llamada COM nueva**).
> - Mapa estructural del sistema (fichero a fichero, relaciones y TODOS los mandos de calidad
>   con valores y fichero:línea) → [ARQUITECTURA_SISTEMA.md](ARQUITECTURA_SISTEMA.md) (54ª,
>   con adenda 55ª-59ª).
> - Plan de refactor arquitectónico: COMPLETADO en código; su documento (PLAN_REFACTOR.md) se
>   retiró del árbol en `fb9130c` — la disciplina vive en las skills del proyecto y en
>   ARQUITECTURA_SISTEMA.md.

> ⛔ **AVISO TRANSVERSAL (orden del usuario, 93ª)**: todas las medidas de este documento atadas a
> **PLANOS CONCRETOS** (P010, P015, P019, P006, P008, P021…) son de cuando el sistema estaba
> **demasiado prematuro** (banco pequeño, sin señal E7, sin partición por nivel, corpus con un
> 22 % de copias). **No se les hace caso**: valen como relato de por qué se decidió algo, nunca
> como criterio para decidir hoy. Cualquier cambio de knob, perfil o gate exige **medida NUEVA**
> con el banco, la biblioteca y el corpus vigentes.

## Qué es

Motor de generación automática de documentación técnica para Autodesk Inventor 2027
(`InventorDrawingAutomation.sln`): dado un `.iam`, produce plano de conjunto, planos de
estructura (acotado + despiece con globos), planos individuales de pieza (vistas, Retrieve
Dimensions, cotas completadas, optimización de layout, QA con score) y Excel de listado.
Arquitectura por capas: `Core` (dominio puro, testeado) → `Infrastructure` (E/S) →
`Inventor` (ejecutores COM) → `App` (consola) / `Desktop` (WPF).

## 📍 ESTADO VIGENTE (2026-08-07, 31ª entrega) — la foto de un minuto

> ## 🧹 LA TANDA DE LIMPIEZA Y LAS DOS MEDIDAS DE LA TARDE (detalle: ARQUITECTURA §31)
> **Pusheado**: `b655737` (30ª) · `e41f9cb` · `7c33606` · `3e642f6` · `6d14759`.
> Build **0/0** `-warnaserror` · suite **87 bloques** · banco = los 7 rojos declarados.
>
> · ⚰️ **`EnableHoleViewSelection` BORRADO** (inerte por construcción = **trampa de medida**), y
>   ⭐⭐ **la señal NO se fue con él**: matiz del usuario —*«borrar el flag es correcto, borrar la
>   SEÑAL no»*— ⇒ `EsRedonda` se conserva, se re-cablea a `ArbitrationRequiredView` y se gatea su
>   consumo (`EnableHoleDiameterViewAttribution`, OFF). **La A/B de §0.4 pasa de IMPOSIBLE a
>   POSIBLE.** Validado no-op: canario `_111536` idéntico a `_104856`.
> · 🧹 **Planificador**: `EstructurasConFichero` — el fix de la 30ª filtraba PIEZAS y dejaba pasar
>   las ESTRUCTURAS virtuales (`IOException` 1→0, `Resumen` idéntico). · **CI**: el nivel de banco
>   elegía corrida sin mirar el PROYECTO (rojo falso «25 ausentes»); ahora casa proyecto y **omite
>   declarando** si no hay. Probado por su lado malo. · **`0_b31_*` borradas** tras verificarlas
>   como duplicados de `20260806_120426`.
> · ⚗️ **EL TECHO 1, MEDIDO** (knob `SheetMetalMaxOrthos`, A/B invertida): con techo 2 el gemelo
>   vuelve en **3 planos, TODOS `Flat`**; **las `Bent` lo siguen rechazando** porque su
>   `Desarrollo+Plegada` ya llena las plazas ⇒ **desde B3, el techo 1 NO es lo que mata al gemelo
>   en la plegada** — solo lo mantiene fuera de la plana, que **no es lo que se decidió en la 28ª**.
>   Cambia **un plano** (P010) y **P010 no tiene par humano** ⇒ el `Document`, que es el gate, no
>   puede verlo (**mismo agujero que S0 con `Placa Riostra`**). **Queda en 1**, con su límite escrito.
> · ⚡ **S3-v2 ADOPTADO** (`EnableGrowthJumpsWhenNoRelief = true`, orden del usuario 07-08) ⇒
>   **ONCE flags en producción** y **el frente S3 CERRADO**: v1 refutado por su A/B, v2 adoptado
>   por la suya. Misma señal, conclusión opuesta — **saltar a la hoja mayor en una vuelta** en vez
>   de parar; solo puede ADELANTAR el destino, nunca rebajarlo (donde v1 se rompió).
>   **A/B positiva**: `Resumen` IDÉNTICO plano a plano · P008 conserva su A0 **con una vuelta
>   menos** · crecimientos **14→13** · 1 salto, el predicho · E01 y P011 intactos.
> · ✅ **¿FALTA LA EXIGENCIA DE TALADROS EN CHAPA? NO: SERÍA INERTE** (medido antes de
>   implementarla, corrida quirúrgica de 7 planos): **22 piezas de chapa · 0 taladros de canto ·
>   ~109 de cara**. Todo taladro atraviesa la CARA ⇒ su vista redonda es la de cara ⇒ en chapa
>   esa es el **`Desarrollo`, la vista principal, que siempre está** ⇒ la regla no tendría a quién
>   corregir. ⭐ *La mejor manera de cerrar un frente es demostrar que no hace falta.*
> · 🔍 **Y `Describe` confundía TRES causas** bajo un mismo mensaje. Separadas y re-leídas:
>   **P004 = no es una PLACA** (superficie de REVOLUCIÓN: 4 caras cilíndricas/cónicas, 0 planas —
>   el cono) · **P018 y P008 = cara plana mayor OBLICUA**. ⭐ *«Oblicua» sugiere un problema de
>   MODELADO que alguien intentaría corregir enderezando la pieza; «rolada» dice que la pregunta
>   NO aplica* ⇒ el hueco son **2 plegadas, no 3**. **Los logs no distinguían esas causas; los
>   PLANOS sí** — la revisión visual del usuario aportó lo que ninguna traza daba.
>   ⭐ El razonamiento de la orden: *«la escalada no converge era señal CORRECTA; parar era acción
>   INCORRECTA; saltar es acción correcta»* — v1 y v2 comparten señal y solo difieren en la ACCIÓN.


> **⚡ LA 30ª QUEDÓ COMMITEADA** en **`b655737`** (S3 medido y rechazado · vocabulario de
> orientaciones · C2 · la auditoría documental). ✅ **PUSHEADA** — junto con toda la 31ª;
> `origin/main` en **`7e69d19`**, árbol limpio.
> Build **0/0** `-warnaserror` · suite **87 bloques** · detector **47 flags · 21 knobs · 32 docs**,
> 0 contradicciones · banco = los **7 rojos declarados**, 0 nuevos.
>
> ## 🙋 LA DECISIÓN ABIERTA DE LA 31ª — **qué canto lleva la chapa PLANA** (es de oficio, no de dato)
> **Decidido y cerrado por medida** (no se reabre): a la chapa `Flat` **le falta una vista**.
> `techo = 1` (`PartDrawingBuilder:489`) gobierna solo `AdditionProposals`; la `Bent` llega a 2
> porque su Plegada entra como `Required` —que el engine nunca veta— y **la plana no tiene ningún
> productor de `Required`** ⇒ una ortogonal **por construcción**. El corpus la contradice en
> **4 de 4** pares, y **19 placas humanas** llevan cara + al menos otra vista.
>
> ⛔ **PENDIENTE, y por eso NO se ha escrito el selector**: **CUÁL de los dos cantos**. Las tres
> hipótesis razonables, contrastadas contra **19 placas / 24 vistas añadidas**:
> | hipótesis | aciertos |
> |---|---|
> | eje en-plano **CORTO** (enseña el canto largo) | 14/24 = **58 %** |
> | eje en-plano **LARGO** | 10/24 = **42 %** |
> | **siempre Y** ⇒ sería convención de modelado, no oficio | 13/24 = **54 %** |
> **58/42 es una moneda al aire.** El par que lo prueba solo: **Boca 02** (194×**992**×5) y
> **Boca 03** (681×**194**×5) — en las dos el humano añade `Y`, pero en una es el eje LARGO y en
> la otra el CORTO. **Elegir aquí sería inventar (D7).**
> **Sembrado mientras tanto**: `Core/Layout/FlatPlateViewCandidates` + tests — reconoce la placa
> (proporción ≥4, el criterio de la 21ª que nunca tuvo productor) y **declara los dos candidatos
> sin elegir**. Observación pura, sin consumidor.
> 🙋 **EL DIAGNÓSTICO DEL USUARIO (31ª), que convierte ese 58/42 en información**: *«el delineante
> no elige el canto por proporciones, lo elige por **CONTENIDO** — el canto que contiene
> información funcional o de fabricación»*. ⇒ **no es ruido: es falta de señal.** Las hipótesis se
> midieron sobre la ENVOLVENTE, que no sabe dónde hay taladros, cortes, nervios ni soldaduras.
> **Y explica el par Boca 02 / Boca 03 de un plumazo**: añaden la misma `Y` con proporciones
> invertidas porque la proporción no es el criterio.
>
> ⛔ **EL EXPERIMENTO QUE LO PUSO A PRUEBA, CORRIDO Y CERRADO EN NEGATIVO** (`20260807_093900`,
> orden del usuario): `Core/Layout/FlatPlateEdgeContent` + traza **`[Canto]`** (observación pura,
> sin flag) preguntan lo que la señal ACTUAL sí puede responder — *¿hay taladros con el eje EN el
> plano de la placa, o sea de CANTO, y en cuál de los dos?*
> **Resultado: CERO taladros de canto en 18 de 18 placas**, en DOS proyectos (Tolva 1000L
> `20260807_102244` — 6 placas — y canario `20260807_104856` — 9 más, entre ellas P010 con 27
> taladros de cara). ⭐ **Con su control**: el lector encontró **104 taladros de CARA** repartidos
> desigual (0 a 27 por plano) ⇒ **funciona; no hay NADA que leer en los cantos**, y la razón es
> física: *a una chapa de 5 mm no se le taladra el canto*. El caso que lo cierra solo: el
> **Deflector no tiene NINGÚN taladro** y el delineante le añade la vista igualmente.
> ⇒ La hipótesis de los taladros queda **descartada CON MEDIDA**, no aparcada, y el diagnóstico
> del usuario sale **confirmado y estrechado**: el contenido que distingue cantos solo puede estar
> en lo que hoy NO se lee —**cortes · pestañas · rebajes · nervios · preparaciones de soldadura**—
> más el **`Scope`** feature→caras (los 🔴 de PLAN_COBERTURA §2). La traza se **conserva como
> observación**: no cuesta nada y volverá a servir cuando existan esas features.
> ⚠️ **Sub-pregunta viva**: una placa lisa por los cuatro cantos no tiene contenido que elegir y el
> delineante **dibuja la segunda vista igual** ⇒ probablemente son **dos reglas encadenadas** (una
> decide *que* hace falta canto; otra, *cuál*).
> Detalle: **ARQUITECTURA §30.8** · **PLAN_COBERTURA §8.3-8.7**.

## 📍 Estado de la 30ª (2026-08-06, FASE 100 — cierre de la 30ª entrega)

> **La 30ª en una línea** (detalle: HISTORIAL_TANDAS_3 §30ª · SIGUIENTE_SESION): **B3 COMPLETO Y
> MEDIDO** — `BendViewSelector` (Core; el eje del pliegue en espacio de MODELO desde las caras
> cilíndricas del cuerpo plegado que el feature reader ya leía; regla espejo de taladros: mirar
> A LO LARGO del eje) emite `Required "Plegada"` al engine por la vía de los taladros y el
> ejecutor la construye ACOTABLE · IDENTICAS `_090107` 25/25 + fix canónico validado (×2/×2
> pares=si) · observación: **5/7 Bent deciden**, 2 declaradas sin señal (límite del LECTOR:
> extensión θ/2π + cuerpo null — B3.1 gateado) · **A/B `_091648` POSITIVA en comportamiento:
> Document P002 56→61 · P008 62→78 (+16) · P018 55→61, los 7 emparejados no tocados +0
> EXACTOS · mutations=0** · precio declarado: score P002 100→94 · P008 96→92 (escalada A3→A0
> por 1-2 conflictos ⇒ **S2 con sujeto vivo**) · banco 6+P002 · B4 de rebote (techo rechaza
> gemelo con Plegada) · suite **84** · detector **44 flags** · **⚡ `EnableBendRequiredViews`
> ADOPTADO (orden del usuario, mismo 06-08) ⇒ NUEVE flags en producción y P002 = 7º rojo
> DECLARADO del banco** · la revisión de los 5 planos por datos: **P008-B aterriza en los
> números del humano** (occ 18,2 vs 16,6 · escala 0,5 = 0,5) y en P002/P018 el siguiente tramo
> del hueco es ESCALA, no vistas · **PLAN_COBERTURA_VISTAS_100.md** nuevo (la capa semántica
> general como GUÍA, no implementación — se activa por datos, Pasos 2-4) · commit de adopción
> `276a770` (incluye el resto de la 29ª). **La tarde de la 30ª** (HISTORIAL §30.6-7): **B2b
> CERRADO** (CoverageMap 11/15 Bent · primera base de Tolvas con 18 pares · fix del
> planificador: los miembros virtuales de factoría ya no se encolan, se declaran) y **B3.1
> IMPLEMENTADO, MEDIDO Y ⚡ ADOPTADO** (`EnableBendFaceReading=true`: cónicas + extensión real
> ⇒ **cobertura 15/15 Bent**; confirmación `20260806_120426` **25/25 quality idénticos** ·
> banco = 7 rojos declarados, 0 nuevos; matiz Virola aceptado en la orden) ⇒ **DIEZ flags en
> producción** y la cadena de plegado cerrada de punta a punta · detector **46 flags** ·
> **S2 ARRANCADO por su gate**: el criterio de «no cabe» leído en código —`ExhaustedCandidates`
> NO mide que no quepa, cuenta cotas en el ÚLTIMO candidato de su lista— y traza `[S2]`
> observacional en producción. **⭐⭐ Y LEÍDO** (`_121807` Soportación · `_122838` canario, 18
> crecimientos): **DURO 11 · SOLAPE 6 · BORDE PURO 1** ⇒ el umbral hipersensible es real pero
> **mueve 1 de 18** — *la hipótesis de partida queda refutada por su propia observación*, y el
> retorno está en **S3**. **⭐⭐ S3 IMPLEMENTADO Y GATEADO** (`EnableGrowthStopsWhenNoRelief`,
> **OFF**): la escalada **NO CONVERGE** —crecer no baja la presión que lo motivó— así que
> `SheetEscalationPlanner.GrowthRelievedPressure` para cuando el crecimiento no ALIVIA a la
> **cota culpable**. Dos dry-runs: el agregado (`_124659`) disparaba TARDE (solo en A0, ahorro
> cero) ⇒ rediseñado **por cota**, y su dry-run `_125915` da **3 crecimientos ahorrados de 9**
> (P008 pararía en A2 · el de las `'1800mm'` en A1) **con los 3 sanos de la estructura
> intactos** y **Resumen IDÉNTICO** al brazo A. ⚠️ **La A/B decide sobre el Document de P008,
> no sobre los pipelines ahorrados**: la revisión de la 30ª midió que P008 aterriza en los
> números del humano precisamente **en A0** ⇒ S3 no acorta el camino, **cambia el destino**
> (detalle: ARQUITECTURA §30.4-30.5).
>
> **⛔ Y LA A/B DE S3 SE CORRIÓ EL MISMO DÍA, CON VEREDICTO NEGATIVO** (B `20260806_133359` vs A
> `_125915`, orden del usuario *«que decida el Document»*): el mecanismo hizo **exactamente** lo
> diseñado —P008 para en A2 · P011 en A1 · **14→11 crecimientos** · **23/25 planos idénticos** ·
> **score SUBE** (P008 92→96)— **y aun así REGRESA en el eje que decide**: `Document P008 78→69 ·
> P011 80→78`, los otros 8 emparejados **+0 exactos**, media 73→72. *Score arriba, Behaviour
> abajo* = la firma del daño de la 100.5.3-v1 (**3ª vez** que este patrón decide una adopción).
> `EnableGrowthStopsWhenNoRelief` **queda en `false`**; la traza `[S3]` se conserva como
> observación. ⭐⭐ **La dirección que deja: S3-v2 = SALTAR, no PARAR** (ir directo a la hoja final
> en UNA vuelta: mismo destino, dos pipelines menos; la maquinaria del salto ya existe).
>
> **⭐⭐ C2 MEDIDO — el déficit de vistas de chapa deja de ser una hipótesis sobre P008**: en las
> **9 chapas con par humano** (Tolva 1000L `_110134`) **el motor va por debajo en las 9, sin excepción** —
> **Bent 1,80 vs 3,40** ortogonales · **Flat 1,00 vs 2,25**. Verificado en código: `techo = 1`
> para las DOS clases y **solo gobierna adiciones**; la Bent llega a 2 porque la Plegada entra
> como `Required`, y **la Flat no tiene productor de `Required`** ⇒ clavada en 1 **por
> construcción**. ⇒ frente y mecanismo en **PLAN_COBERTURA_VISTAS_100 §7** (su Paso 4 tenía gate
> *«necesidad medida en producción»* y **C2 lo cumple por primera vez**).
>
> **✅ PRECONDICIÓN DESBLOQUEADA (deuda declarada desde la 28ª)**: los **227 humanos re-extraídos
> con `OrthoOrientations`** (copia previa en `backup/decisions_humanas_20260806/`).
>
> 🔴 **Y AL LEERLOS APARECIÓ UN DEFECTO DE MEDIDA QUE CASI DIRIGE UN DISEÑO.** Sobre el corpus
> entero (**215 planos · 630 ortogonales**): **el 65 % de las ortogonales del humano no son
> canónicas** (`Z-` 146 · `X-` 102 · `Y+` 55 · `Z+` 52 · `Y-` 27 · `X+` 25) mientras **el motor
> sale 100 % canónico** (45/45) — y el reparto 35/65 salió idéntico en la muestra parcial. La lectura fácil —«el delineante usa vistas
> que el motor ni sabe nombrar»— **es FALSA**: `SnapshotReader.OrientationOf` solo obtiene nombre
> canónico cuando Inventor da orientación EXPLÍCITA; para una vista **PROYECTADA** (así hace el
> delineante su 2ª y 3ª ortogonal) devuelve `kArbitraryViewOrientation` y cae al **eje dominante**.
> El motor crea cada ortogonal como vista BASE ⇒ nunca pasa por el respaldo. **Son dos
> vocabularios, no dos estilos de dibujo.**
> ✅ **Reconciliados en `Core/Drafting/ViewOrientationVocabulary`** (nuevo, con tests; **nadie lo
> consume todavía** — el juez de Behaviour NO se toca sin su gate): baja ambos vocabularios al
> **EJE de modelo** con la convención de `Hole`/`BendViewSelector` (Z⇒Top·Y⇒Front·X⇒Right) y
> **no afirma el SIGNO** (D7: depende del lado al que se arrastró la proyectada).
>
> ⭐⭐ **C2 RE-MEDIDO EN EJES — y el resultado se parte en dos**:
> | | recuento (crudo) | **ejes (comparable)** |
> |---|---|---|
> | **Bent** n=5 | 1,80 vs 3,40 (+1,60) | **1,60 vs 2,60 (+1,00)** — 4 de 5 |
> | **Flat** n=4 | 1,00 vs 2,25 (+1,25) | **1,00 vs 2,25 (+1,25)** — **4 de 4** |
> ⇒ **el déficit de la FLAT sobrevive intacto** (frente real, PLAN_COBERTURA §7) y **el de la
> BENT se encoge un 37 %**: parte del hueco eran vistas del humano **repetidas sobre el mismo
> eje** (`Front,Front,Right` en Cartela · `Front,Front,Left,Top` en Soporte MVE). ⚠️ Y eso roza
> una decisión ya tomada —el **gemelo** que la 28ª mató por «figura repetida sin información
> nueva»— pero **no la reabre**: el eje repetido NO implica figura idéntica (pueden ser Front y
> Back, o una parcial), y el extractor no lo distingue. Medida honesta pendiente, no conclusión.
> Detalle: **FICHAS_CANARIOS** · **PLAN_COBERTURA §7**.

> **La 29ª en una línea** (detalle: HISTORIAL_TANDAS_3 §29ª · ARQUITECTURA §29 · SIGUIENTE_SESION):
> **S0 cerrado** (los 10 emparejados +0; Placa Riostra fuera de cobertura, patrón E03: el
> crecimiento evitado compraba 2,5× de escala) ⇒ **S1.1 nacido de la medida y ⚡ ADOPTADO**
> (`EnableScaleAwareGrow`: crecer solo si la PEOR vista gana ≥1 paso de hoja, evaluado con
> escalas ASENTADAS — **OCHO flags en producción**; validado Soportación 20/20 + Behaviour +0 y
> canario 24/25 + Behaviour +0, P021 94→92 = la válvula, no regresión de banco) · **B3-observación
> LEÍDA** (`[Plegado-B3]`: 2 resultados/pliegue = las dos caras ⇒ doble recuento RESUELTO ·
> ángulos 360°/70°/22° · eje en espacio de DESARROLLO) · **hallazgo 4 CERRADO** con su corrida
> (`authority_conflict` 5 YES falsos → 41/41 no) · D2/D3 cerrados · CS8605 ×2 corregidos (el
> «0/0» de la 28ª no había pasado `-warnaserror`) · CI «verde salvo precio declarado» (6 rojos
> del banco, congelado hasta SheetPlan) · **commit `d360659` PUSHEADO** (lo posterior de la 29ª
> sin commitear, esperando orden). **Siguiente: B3 — el resolutor `Required` por eje de plegado.**

| Dimensión | Dónde está |
|---|---|
| **Calidad de la salida** | Banco **regenerado en la 98ª** desde `20260731_141954` (**25 planos**, incluye el conjunto) · estado EXPERIMENTAL: tabla de pieza NO se coloca (orden del usuario) ⇒ **banco rojo declarado en 7 planos** (los 4 de la orden — P010 75 · P004 94 · P012 98 · P022 85 — **+ P014 96** desde el paquete 100.5.4 (27ª) **+ P008 92** desde techo-1/B3 **+ P002 94 desde la adopción de B3 (30ª)** — todos precio de información sobre score; P011/P016 → 100) · build 0/0 · suite **84 bloques** (30ª) |
| **Jueces activos** | `--banco` · `--validacion` · Behaviour + **gate R1 armado en los 3 proyectos** (Soportación **80·70·87·82** vigente y verde · Depósito 81·67·78·97 · ⚠️ **canario 84·75·88·88 DESFASADA de los dibujos**: el real es Doc 71, deriva P011/P004 desde el 31-07 — decisión abierta en PENDIENTES §GATEADOS) · J2 duro · detector de flags (**47 flags · 21 knobs · 32 docs**, 31ª — corrida y en verde: 0 contradicciones) |
| **El marco (98ª-100ª)** | **MORATORIA sobre el optimizador** + doctrina «**observar antes de restringir**» + regla de capas (*ningún optimizador soluciona por geometría una decisión de capa superior*) + gate de 6 preguntas + «no se elimina autoridad sin demostrar traslado» — todas en PENDIENTES §7 |
| **FASE 100 (autoridad de composición)** | 100.1 ✅ `CompositionDecisionTrace` (`[Composicion]` planned→applied con mutaciones atribuidas + `composition_decision_mutations`/`authority_owners`/`authority_conflict`) · 100.2 ✅ **mapa medido**: con flags vigentes la **Receta es el ÚNICO mutador** (12/12 piezas de Soportación: `−Superior · −Trasera`) y **5/12 (42 %) contradicen un `Required` declarado** (caso C real) · 100.3 ✅ **árbitro POSITIVO** (`ViewPlanner.Resolve`; A/B/C cerradas: actuó exacto en las 5 piezas del conflicto, `Fijacion 80 Doc 85→85` donde el parche de la 98ª costaba −17, gate R1 = línea base exacta; **OFF a la espera de la orden de adopción**) · 100.4 ✅ **mapa de chapa y estructura** (corridas `_134224`/`_135118`, 45/45 scores idénticos: chapa = ruta limpia — 1 mutación `Escalada +Desarrollo B` en 18 planos; estructura = autoridad repartida por terreno — `Perfil/Politica −Superior` en Soportación · `PodaTardia −Trasera` en E0x; **0 decisores fuera del mapa**; AUDITORIA §100.4) |
| **Observabilidad (98ª-99ª)** | `[ViewPlan]` (Required/Preferred + déficit) · `[CotasPlan]` (retrieved/finales/detalle + `[BorradoCota]` por motivo) · `[SheetPlan]` (zonas de facto) · `[DetalleHueco]`/`detail_origin_distance` · `cruces_extension_contorno` · PRO con `ProConfidence` · orientaciones de vista en `.decisions.json` |
| **Cerrado con medida (98ª-99ª)** | RowContract ⛔ · umbral ancla=3,0 ✅ · PRO-al-coste ⛔ (corpus 227: ninguna regla separa humano/motor) · alcance+gradiente ⛔ (bloqueo geométrico) · taladros-reposición ⛔ (R1 exit 3; Fijacion 80 −17) · P1.b ⭐ positivo SIN adopción (P010 75→84, leader 237→186 — composición validada) · QaActionLoop durmiente (0 disparos) |
| **El frente (17ª-26ª entregas, foto 04-08 tarde)** | ~~100.3~~ ⚡ **ADOPTADA** (`EnableViewPlanArbitration=true`, gate exacto) · ~~100.4~~ ✅ mapa 3 rutas · ~~100.5.1-2~~ ✅ CompositionPlan+Purpose · ~~ViewAuthorityEngine~~ ✅ · ~~100.5.3~~ ✅ **re-prueba con paridad POSITIVA** (20/20 · gate exacto · 0 post-resolución — esperando orden de adopción) · ~~matriz de cobertura + DimensionPlanner + reasignación en 3 escalones solo-snapshot~~ ✅ (valor→círculo→arista `EdgeKey`; Fijacion 80: 5/5 cotas con destino; Lateral protegida por espesor-de-placa por eje) · **⭐⭐ ~~100.5.4~~ COMPLETA EN POSITIVO (26ª)**: supresión informada + guardia de ROLLBACK del detalle vacío — B `20260804_120709` pasa TODOS los gates (integridad 0-vacíos · conservación 5/5 · **Fijacion 80 = Lateral+Superior física, documento 85 recuperado, global 96 % el mejor plano** · 19/20 sin salpicar · **R1 exit 0**: Doc −0 · Lay +2 · Draft +1 · Beh +1) — **⚡ ADOPTADO en la 27ª (04-08, orden del usuario) JUNTO CON el authority**: `EnableCompositionAuthority=true` · `EnableInformedViewSuppression=true` · `EnableEmptyDetailRollback=true` — confirmado en Soportación (`_124145`: IDENTICAS · gate R1 exit 0) y canario (A′ `_132653`: solo P014/P100 — las 2 supresiones nuevas, conservación OK, P100 mejora, P014 Document +2) — **la composición humana EN PRODUCCIÓN y el ViewAuthorityEngine punto único de la ruta de pieza** · ~~P2~~ ✅ analizada (INFORME Adenda 4) · **~~100.5.5~~ ✅ A/B de PARIDAD POSITIVA (27ª-tarde)**: la ruta de ESTRUCTURA al contrato — Perfil INFORMA · PodaTardia PROPONE y el engine juzga (criterio por nivel en las señales) — Soportación 20/20 + canario 25/25 IDENTICAS con atribución `Autoridad −Superior` / `Autoridad/Poda −Trasera`; **⚡ `EnableStructureCompositionAuthority` ADOPTADO en la 28ª (05-08, orden del usuario)** — confirmación `20260805_091923`: Resumen IDÉNTICO 20/20 · 10 trazas `[ViewAuthority] estructura` · `Autoridad −Superior` · 0 POST-resolución · **gate R1 exit 0** ⇒ **el engine decide ya DOS de las tres rutas; solo CHAPA (100.5.6) queda fuera del contrato** · **⭐ ~~100.5.5-R1~~ ✅ VERIFICADA (27ª cierre)**: el CONTRATO cerrado — la supresión informada entra al `ViewAuthorityEngine` como señal propia (juez = matriz, no el veto de aristas) y el ejecutor queda subordinado ⇒ **`mutations_after_resolution = 0`** en las dos corridas (`_141725` Soportación idéntica plano a plano · `_142652` canario IDENTICAS 25/25), atribución `Autoridad/Supresion −X`, conservación 5/5 + 2/2, Fijacion 80 intacta y **gate R1 exit 0 con los números EXACTOS de la adopción** — *el cambio arquitectónico no alteró ni una cifra ya medida* · ⚠️ banco canario ahora **5 rojos** (+P014 96, precio del paquete: score baja, Behaviour sube) · ✅ **hallazgo 3 RESUELTO (28ª): la deriva del canario tiene CAUSA RAÍZ** — es el **precio Behaviour de la TABLA DE PIEZA OFF**: sin tabla la hoja deja de estar saturada ⇒ el peldaño «chapa plegada SATURADA → **desarrollo GEMELO**» deja de dispararse (3 planos con gemelo → 1) ⇒ P004 y P011 pasan de `VC3/Ortho2` a `2/1` ⇒ se mueven cinco aspectos del DocumentComparator (vistas · vista_principal · ocupación · balance · escala, cuya *moda* cambia al caer la 2ª vista) ⇒ Doc 94→71 y 68→54. **No es de las adopciones ni del código de medida.** ⇒ la base R1 del canario y los rojos del banco **comparten causa** ⛔ **no se re-basa**: se rehace al decidir la tabla (**SheetPlan**) · **⭐ ~~100.5.6~~ (CHAPA, la TERCERA ruta) IMPLEMENTADA con A/B de PARIDAD POSITIVA** (28ª): `AdditionProposals` + `MaxOrthos` (techo por clasificación: plana 1 · plegada 2) — el **desarrollo GEMELO** de la escalada pasa de `if` en el ejecutor a PROPUESTA que el engine juzga; B `20260805_094031` vs A `_131626` **IDENTICAS 25/25** · 0 POST-resolución · `Autoridad/Adicion +Desarrollo B` ×1 y «RECHAZADA por techo» ×3. **Flag OFF esperando ORDEN**: al adoptarlo se **cierra el PROBLEMA 1** (las 3 rutas bajo contrato) · ⚔️ **el GEMELO muere como FIGURA y sobrevive como SEÑAL** (orden del usuario 05-08): el techo de la plegada baja a 1 ⇒ el engine lo rechaza siempre y cae en la vía de la plana (detalles) — se mata **por DATO**, sin borrar código (vuelve subiendo el techo). Evidencia: `Desarrollo:3c/0p · Desarrollo B:1c/0p` (0 aristas propias), reparto 3-contra-1 por 1 conflicto, distorsionaba el juez, dependía de la tabla. ⚠️ **SIN A/B por orden expresa** — hoy inerte porque el flag está OFF; **adoptar el flag adopta también esto** (deuda declarada en PENDIENTES) · **⭐ SheetPlan (100.6) ARRANCADO por su gate**: la pregunta 4 sale SÍ ⇒ prohibido implementar decisor ⇒ `[HojaPlan]` observacional (100.6.1), validado **IDENTICAS 25/25**, medido ya en DOS proyectos (canario `_095013` + Soportación `_101159`): **36 de 46 planos (78 %) `decisor=eleccion-inicial` · 10 (22 %) `decisor=escalada`** — lo que **matiza con dato** la premisa de la 97ª («el tamaño de hoja EMERGE»: vale para una quinta parte). ⭐ Dos hallazgos para el diseño: **umbral hipersensible** (un plano crece A3→A2 con 0 conflictos y una cota «en el borde») y **⭐⭐ el orden de capas invertido** (en 4 de 6, la hoja crece ANTES de que la supresión quite una vista ⇒ ¿habría cabido sin crecer?). **⚡ S1 ADOPTADO (05-08)**: la hoja se decide DESPUÉS de cerrar la composición (`EnableComposeBeforeGrow`) — causa localizada: `tryGrowViews` vivía dentro de `if (fits || !canGrow)` y **solo corría cuando el plano ya cabía**. A/B `_104032`: **score idéntico 20/20 · gate R1 exit 0 · un crecimiento de hoja ahorrado** (Placa Riostra A2/5,0 mm → **A3/3,5 mm**). Pendientes S2-S4 en PENDIENTES §1.7 · **⭐ el frente nuevo: criterio de vistas para CHAPA PLEGADA (§1.7-bis B1-B4)** — el motor da a Bent UNA ortogonal acotable donde el humano usa 4 (hueco SISTEMÁTICO: los 3 pares del canario dan motor 1 vs humano 3·4·2). ⭐⭐ **B1 midió que `smd.Bends` NO da la geometría** (7 de 7 chapas: solo el conteo) y **B1.2 la encontró en `smd.FlatPattern.FlatBendResults`** — cada pliegue expone **`Angle`** y **`Edge`** (la arista ⇒ su dirección es el EJE) ⇒ **B3 DESBLOQUEADO**. ⭐ **Regla nueva: «no responde» ≠ «no existe»** — la conclusión cómoda («patrón WELDMENT, la señal no existe») habría sido falsa; lo que salvó el frente fue declarar el alcance honesto y sondear la vía alternativa. Detalle: INVENTOR_BUGS §Chapa. Suite **83** · detector **43 flags** (29ª) · **`d360659` pusheado** (lo posterior de la 29ª sin commitear). Congelado 17ª intacto. *(Lo de la 29ª — S1.1 adoptado, B3-observación, hallazgo 4 — en la nota de cabecera de esta sección)* |

> Los planes de la era: **[PLAN_GOBIERNO_AUTORIDAD.md](PLAN_GOBIERNO_AUTORIDAD.md)** (18ª entrega:
> los 5 problemas cotejados + el orden único) · [PLAN_SEPARACION_PLANNER_LAYOUT.md](PLAN_SEPARACION_PLANNER_LAYOUT.md) ·
> [PLAN_DETALLE_DELINEANTE.md](PLAN_DETALLE_DELINEANTE.md) · [AUDITORIA_AUTORIDAD.md](AUDITORIA_AUTORIDAD.md)
> (mapa vivo) · [REVISION_VISUAL_CANARIOS.md](REVISION_VISUAL_CANARIOS.md) · [FICHAS_CANARIOS.md](FICHAS_CANARIOS.md).

<details><summary>📍 Estado anterior (2026-07-30, cierre de la 93ª-septies — histórico)</summary>

| Dimensión | Dónde está |
|---|---|
| **Calidad de la salida** | Score medio **96** (Soportación), mínimo 88 · **banco de 24 planos VERDE** · el Inkjet (117 planos) termina en 3h30 · build 0/0 · suite **69 bloques** verde |
| **Jueces activos** | `--banco` · `--validacion` (**89 pass / 0 fail / 1 skip**) · **Behaviour vs delineante 82 %** · métricas de presentación · **gate normativo J2 DURO ACTIVO** (0 violaciones en la referencia) |
| **Conocimiento minado** | **108 políticas** (68 familia/global + **40 de estrato**) · **15 recetas** de vistas por estrato · **1.732 fichas** de modelo · **541 hechos** validados (0 rechazados) · **176 digests** limpios · 85 patrones estratificados con 6 contradicciones |
| **Criterio del delineante** | Fase **E** (estratificar) y Fase **D** (delta explicado, con productor automático) **CERRADAS**; Fase **P** (principios) bloqueada por CAUSALIDAD (0 % de hechos con porqué, listón ≥60 %) |
| **El frente abierto** | «Acotar como el delineante» exige (a) reordenar la generación a **DOS PASADAS** —planificar vistas y cotas antes de dibujar— y (b) **ALIGN A1**, para GENERAR las cotas que faltan. Las dos con su medida ya tomada |

</details>

**Cerrado también el 30-07 (93ª-octies)**: **ALIGN A1** — cobertura cota↔arista generalizada a rectas
con los tres niveles de certeza; medido: **46 % de cotas lineales con enlace EXACTO** (banco verde, 0
regresiones). Y **tres salvaguardas** contra los fallos del día: observabilidad del consumo
(`consumo_delineante`), **`--cotejar-conocimiento`** (17 grupos, 0 discrepancias) y
**`tools\Flags-Obsoletos.ps1`** (24 flags, 0 contradicciones).

**La SALUD del árbol ya incluye los dos detectores (94ª, PASO 0)**: `tools\CI.ps1` corre ahora, además
de build + suite + banco + framework, el **detector de flags** ([F], fallo si un comentario contradice
su valor) y el **cotejo de conocimiento** ([K], fallo si recetas y minado discrepan; omitido en
amarillo si no hay corpus). Los dos van **antes** del corte de `-SoloDominio` —no abren Inventor ni
necesitan corrida— y los dos están **probados por su lado malo** (flag contradictorio inyectado y
corpus con la legenda `v` permutada ⇒ CI en rojo las dos veces). De paso se cerró un agujero del propio
CI: el Nivel 1 usaba `--no-build` sobre `Core.Tests`, que **no está en la .sln**, así que la suite podía
dar verde sobre un binario viejo. Detalle: ARQUITECTURA §21.

**Los tres flags que se midieron el 30-07 y volvieron a OFF, con su porqué** (el tercero es
`EnableMinimalViewStart`: el **arranque mínimo mide MEJOR** —2,50 vistas y score 96,45 frente a 3,00 y
96,05— pero el **crecimiento** vuelve a 3 vistas y baja a 95,85, porque la señal «cotas sin vista» se
medía por contención estricta del texto y el optimizador saca textos fuera legítimamente): `EnableRecipeBudget`
(techo de cotas por receta) — **Behaviour 83→80 %**, porque el motor ya acota de menos y un techo solo
lo aleja; y `EnableStratumPolicies` (políticas por estrato) — **sin efecto medible**, porque en el
camino de PIEZA la **receta** ya decide por estrato y las políticas son redundantes ahí (y porque el
puente pedía el nivel equivocado, ya corregido). Ninguno de los dos es código roto: los dos son
mecanismos correctos en el sitio equivocado, y así queda escrito en sus comentarios.

**CUATRO hechos medidos que conviene no olvidar** (y que ya han desmentido TRES planes razonables):
1. El motor **acota DE MENOS** que el delineante (3,5 vs 8,3 de media) ⇒ **un techo de cotas lo ALEJA**:
   la A/B del presupuesto por receta salió NEGATIVA (Behaviour 83→80 %) y está revertida.
2. **Casi todos los planos llevan de 1 a 4 ortogonales sin una sola cota** (medida de E9, 30-07).
3. **El canario `14142-9077-301` no puede validar recetas** (11 planos, ninguno alcanza el soporte 8), y
   **Depósitos —el outlier que más enseña— tampoco tiene receta en ningún nivel**.
4. ⭐ **QUITAR VISTAS SUBE EL SCORE Y ALEJA DEL DELINEANTE** (94ª, medido en tres configuraciones de E9):
   con 2,50-2,55 vistas por plano el score medio SUBE (96,05 → 96,15/96,45) pero el eje **Document** del
   Behaviour BAJA (77 → 72/74) y el eje **Layout** se hunde (88 → **73**). Es el mismo patrón que el
   punto 1 y la misma raíz: el motor ya hace DE MENOS que el humano, así que **recortar lo aleja**.
   Corolario que gobierna los planes: **el QA premia la hoja despejada; el delineante no dibuja hojas
   despejadas, dibuja las vistas que hacen falta.** ⇒ La vía es AÑADIR (DELTA-1 / PASO 3), no recortar.

**⚠️ Consecuencia metodológica de los puntos 1 y 4**: dos planes razonables (techo de cotas, arranque
mínimo de vistas) han salido NEGATIVOS por la misma causa. Antes de proponer cualquier mecanismo que
QUITE información del plano, hay que justificar por qué no cae en el mismo sitio.

## ⛔ CONOCIMIENTO DESCARTADO — registro único (93ª-octies, 2026-07-30)

> **Por qué existe esta sección** (orden del usuario): buena parte del conocimiento del proyecto se
> extrajo cuando el sistema aún era **prematuro** — banco pequeño, corpus con un **22 % de copias**,
> lector sin señal de iso/sección (pre-E7), niveles sin la señal de globos (pre-D7b) y un minero que
> leía el array de vistas del digest con la **legenda permutada**. Ese conocimiento sigue escrito en
> el HISTORIAL porque es la bitácora, pero **NO PUEDE usarse para decidir hoy**. Aquí está la lista,
> con su causa y su sustituto. **Si un dato de esta tabla aparece en cualquier documento o
> comentario, gana esta tabla.**

| Conocimiento DESCARTADO | Por qué se descarta | Qué manda hoy |
|---|---|---|
| «**La sección es el idioma del oficio**: Tolvas fabricación **88 %** (37/42), montajes 83-100 %» | **Legenda permutada** del array `v` del digest: ese 88 % es el **% de ISO** de Tolvas | Sección en fabricación **0-17 %** por familia · **92 %** en el estrato `Estructuras×Placa×simple` (conocimiento.md §6.9-bis/§6.10) |
| «**La iso NO va en fabricación**» (2/97 planos · 0/6 del 14142) | Misma permutación + tabla a mano leída con esa legenda | La iso **depende de la FAMILIA**: Tolvas 88-90 %, Diseño mecánico 60-67 %, Estructuras 32-49 % (25 % en Chapa media) |
| **DELTA-3** «cavidad o taladro ciego ⇒ corte» con su evidencia (3/6 del 14142, 88 % de Tolvas) | Las dos cifras eran la misma permutación | Hipótesis **SIN soporte medido**; el eje que sí parte la sección es el **tipo de pieza**, no la geometría interior |
| Niveles del corpus «**131 fabricación / 65 conjunto / 3 montaje / 28 sin-señal**» y «**5 recetas**» | Medidos **antes de D7b** (globos) y **antes de limpiar el 22 % de copias**: el nivel montaje pasó de **3 → 36 planos** | **176 digests limpios** · **15 recetas por estrato** · reparto por nivel de conocimiento.md §6.9 |
| «Receta `Tolvas×conjunto` = `o2+i2+s1`, secciona el 88 %» | Ese estrato **ya no alcanza soporte** con el corpus limpio (3 planos < 8) | Las 15 recetas vigentes de `recetas-vistas-pke.json` |
| Todo número atado a **PLANOS CONCRETOS** (P010=80, P008 90→100, P015 −2, P019 96, P021…) | Banco pequeño, sin señal E7, sin partición por nivel, corpus con copias (aviso transversal de la 93ª, ya vigente) | Solo medida NUEVA con banco, biblioteca y corpus actuales |
| Cifras de **Behaviour anteriores al 30-07** (83 % global, 80/63/91/87…) | El eje `semántica` regalaba un punto: comparaba toleradas/roscas cuando el delineante tiene **0 de 218** y **4 de 218** | Los actuales son ~1 punto **menos** optimistas sobre los mismos datos (Behaviour 82 %) |
| **TODAS las cifras de Behaviour anteriores al 31-07** (Soportación 83·77·85·88 · Depósito 75·61·71·94) | El comparador emparejaba **4 de los 11 planos medibles** (solo normalizaba `_Conjunto`, no `_Acotado`) y en los conjuntos comparaba el plano **SIN cotas**, dejando fuera el `_Conjunto_Acotado` | Método corregido en la 96ª ⇒ Soportación **80·70·87·82** · Depósito **81·67·78·97** (`banco-behaviour.csv`) |
| «El motor genera **0 cotas** de conjunto frente a las **46** del humano» | Artefacto de emparejamiento: el juez miraba el `_Conjunto` (overview con globos) y no el `_Conjunto_Acotado`, que las lleva | **32 vs 46**, en un plano aparte. El hueco es real pero **mucho menor**; y el conjunto YA se acota desde que D9 se adoptó |
| «El **canario 14142** valida las recetas / control intacto = inocuo» | El canario **no tiene receta de familia** (11 planos = 6+4+1, ninguno llega al soporte 8): el resultado «idéntico» es **inacción**, no inocuidad | Las A/B de recetas se hacen en **Estructuras / Tolvas / Diseño mecánico** |
| «`EnableGlobalViewAssignment` está apagado por defecto» (comentario del código) | Llevaba **ON desde la 79ª**; el comentario caducó y **dirigió mal** un plan externo | Vigila `tools\Flags-Obsoletos.ps1` (**46 flags + 20 knobs numéricos + 32 documentos**, 0 contradicciones — 30ª). ⚰️ **Y el mismo patrón vuelve a estar vivo en `EnableHoleViewSelection`**: no solo está OFF, es **inerte por construcción** (sus dos consumidores exigen `!EnableCompositionAuthority` y `!EnableGlobalViewAssignment`, ambos ON) ⇒ encenderlo mediría «sin efecto» y engañaría igual. Ver PENDIENTES §0.4 |
| «El **+1** de la poda de vistas mudas está en el borde del ruido» (96ª) | Medido plano a plano en la 97ª: suben **exactamente** los 3 planos podados (+3/+2/+3) y los otros 7 emparejados salen **idénticos** ⇒ **efecto atribuido**, no ruido | El signo depende de **cuántas ortogonales quedan**: 4→3 mejora · dejar ≤2 podando al final **empeora** (−5, −8) |
| «La poda **re-planifica la rejilla** para que no queden huecos» (96ª) | **Falso**: el regrid vivía en `ComputePartGridCells` gobernado por `EnableMinimalViewStart`, que está **OFF** ⇒ inalcanzable; y la poda actúa en `StructureDrawingBuilder`, donde nada re-planificaba | Desde la 97ª sí lo hace: `PlanStandardGridViews(…, orthoNames)` + poda **antes** de colocar (ARQUITECTURA §22) |
| «**Score idéntico / banco verde** ⇒ la poda es inocua» (96ª) | El informe de calidad se construía **antes** de podar ⇒ score y banco eran **ciegos** por construcción: no podían moverse | El juez de la poda es el **Behaviour** (relee el `.idw` guardado). Con la poda previa el QA vuelve a ver la hoja final |
| «`MaxScaleReductionRungs = 0`, apagado con medida» (CONTEXTO ×2, PENDIENTES, auditoría) | El código lleva **1** en todo el histórico de git disponible y **los cinco perfiles** de `calibracion-perfiles.csv` también; además la guardia que se declaraba inexistente (`AcceptScaleReduction`) **sí existe** | El peldaño está **ACTIVO con guardia**; lo caza la 3ª pasada de `Flags-Obsoletos.ps1` (97ª) |
| «`DefaultMaxCost = 320` medido» (ARQUITECTURA, CONTEXTO) | Es el valor **histórico** de la biblioteca vieja (peor caso 311,0) | **440** desde que se repuntuó con la biblioteca de los 227 (peor caso 424,9 + ~3 % de margen) |
| «Los tramos de unión sin cota (`sin_ancla`/`cruce`) son un **límite de la geometría**: la pieza no tiene arista donde anclar» | **Falso en parte, y la parte falsa es grande**: el umbral que decide qué arista puede anclar (`MinimumEdgeLengthCm = 0,3`) estaba en cm de **PAPEL**, así que valía **3 cm de modelo a 1:10 y 6 cm a 1:20** — la arista existe, pero el filtro la borra por dibujarse pequeña | El umbral se declara en el **modelo** y se convierte con la escala (ARQUITECTURA §22.5). ⚠️ Toda cifra de cobertura de unión anterior al 31-07 está medida con el filtro dependiente de la escala |
| «El **contrato de fila** ordenará los `cruce-linea` de E01» (97ª, expectativa del PASO 1 de la 98ª) | **A/B NEGATIVA (98ª)**: los cruces **SUBEN 8→11** — confinar la cota sin darle al planner la válvula del paso 3 (subir de fila) convierte el conflicto en cruce | `EnableRowContract = false` con su medida; condiciones de re-prueba en PENDIENTES §6. La maquinaria (`RowBandCm` + coste acotado por suite) queda como patrón para futuros contratos |
| «Los avisos `pro-*` describen DEFECTOS del plano» / «**PRO-\* al coste** es la palanca de legibilidad» (plan de legibilidad C6, PASO 6 del plan 98) | ⭐ **Medido sobre los 227 planos HUMANOS (98ª, `--pro-corpus`)**: el delineante «viola» familias-mezcladas en el **43 %** de sus hojas (motor 52 %), estilo-líneas 49 %+38 % (motor 56 %), jerarquía **32 % (motor ¡4 %!)**, vistas desalineadas **44 % (motor 0 %)** — ninguna regla separa humano-limpio/motor-sucio | Las `pro-*` son **descripciones de estilo con confianza** (`ProConfidence`), no defectos: solo `pro-detalle-colocacion` queda validada (3 % humano). La palanca de legibilidad real es la **LONGITUD** (leader ~40 mm humano vs 70+ motor) ⇒ alcance+gradiente. PLAN_LEGIBILIDAD §2-sexies |
| «Inventor no está instalado / no se puede validar con corrida» (61ª-62ª) | Corregido en la **63ª**: sí está instalado y las corridas se ejecutan a diario | — |
| Avisos «⚠️ SIN COMPILAR» de las tandas 70ª-82ª | Eran de proceso, no de estado; todo eso compila desde la 83ª | Build 0/0 y suite verde en cada cierre |

**Bugs de INVENTOR_BUGS ya arreglados** (se conservan por su REGLA, no por su síntoma): §1 verbo
desconocido abre Inventor (arreglado D8) · §1-bis el catch se comía la traza (arreglado 93ª) · §2
`_Conjunto` sin emparejar (arreglado 92ª). Y **§ALIGN-A0 no se descarta pero no se lee solo**: su
0/338 es de planos MANUALES; en los GENERADOS el puente existe (§ALIGN-A0bis, 72 %).

## Revalidación genérica (cualquier cambio del generador)

Compilar con Desktop CERRADA → generar → `.\tools\Comparar-Corridas.ps1 -Referencia <la ÚLTIMA
corrida buena del MISMO proyecto> -Corrida <nueva>`.
⚠️ **La referencia se elige por PROYECTO y por cercanía, no de una lista fija** (lección de la
27ª: comparar el canario contra una corrida pre-adopción mezcló dos causas y hubo que rehacer el
brazo A′). Hoy: canario → `20260804_142652` · Soportación → `20260804_141725`. La referencia
histórica `20260723_195041` (87ª, pre-F1a) ya **no** sirve como base de comparación directa.
**+ `--banco <nueva>`** (solo tiene sentido con el CANARIO: el banco son sus 25 planos)
(validación absoluta contra `banco-pruebas.csv`, 12 columnas). Para un refactor mecánico el veredicto debe ser IDENTICAS; para una mejora
de comportamiento, leer las diferencias (los scores objetivo deben SUBIR sin degradar el resto)
y, si se aprueba como nueva referencia, rehacer el banco (`--banco-crear`).

## Cómo ejecutar

```bash
# Análisis + generación completa (carpeta nueva output/yyyyMMdd_HHmmss):
dotnet run --project src/App/App.csproj -- "C:\ruta\al\ensamblaje.iam" --generate

# REANUDAR una corrida interrumpida (omite planos con .idw ya generado;
# sin carpeta explícita usa la más reciente de output/):
dotnet run --project src/App/App.csproj -- "C:\ruta\al\ensamblaje.iam" --generate --resume [carpeta]

# Reinicio preventivo de Inventor cada N planos (sesiones largas, ver INVENTOR_BUGS.md §RPC):
dotnet run --project src/App/App.csproj -- "C:\ruta\al\ensamblaje.iam" --generate --restart-every 25

# Solo el informe agregado de una corrida ya hecha (no abre Inventor):
dotnet run --project src/App/App.csproj -- --resumen [carpeta]

# Comparar dos corridas (validación automática):
.\tools\Comparar-Corridas.ps1 -Referencia <carpeta> -Corrida <carpeta> [-Detalle]

# Validar una corrida contra el BANCO DE PRUEBAS (banco-pruebas.csv; no abre Inventor;
# exit 0 = mantiene o mejora, 1 = regresión/ausentes, 2 = error de uso):
dotnet run --project src/App/App.csproj -- --banco [carpeta]

# Rehacer el banco al aprobar una nueva corrida de referencia:
dotnet run --project src/App/App.csproj -- --banco-crear <carpeta-referencia>

# ── Calibración automática (plan 2026-07-15) ──
# Vectores de características de planos .idw existentes (p.ej. del delineante; abre Inventor):
dotnet run --project src/App/App.csproj -- --features <ruta.idw|carpeta>

# ARCHIVO DE CALIBRACIÓN único desde TODOS los planos acotados del delineante (abre Inventor);
# después: --auto-calibrar ... --referencia calibracion-referencias.csv (empareja por similitud):
dotnet run --project src/App/App.csproj -- --referencias-crear <carpeta con .idw acotados>

# Comparar vectores (ficheros o carpetas casadas por nombre de plano; no abre Inventor):
dotnet run --project src/App/App.csproj -- --similitud <generado> <referencia>

# Patrones umbral en una biblioteca de *.features.csv (informativo; no abre Inventor):
dotnet run --project src/App/App.csproj -- --patrones [carpeta]

# Plantilla de pesos de la función de coste (calibracion-pesos.csv; no abre Inventor):
dotnet run --project src/App/App.csproj -- --calibracion-pesos-crear

# Ciclo completo de auto-calibración (UNA generación completa por evaluación — caro):
dotnet run --project src/App/App.csproj -- "C:\ruta\al\ensamblaje.iam" --auto-calibrar --referencia <carpeta> [--evaluaciones 12] [--algoritmo cd|nm]

# Generar APLICANDO la calibración aprendida por familia (calibracion-perfiles.csv; OFF por
# defecto — sin el flag la corrida es reproducible frente al banco/referencia como siempre):
dotnet run --project src/App/App.csproj -- "C:\ruta\al\ensamblaje.iam" --generate --con-calibracion

# Tests de dominio:
dotnet run --project src/Core.Tests

# Desktop (WPF):
dotnet run --project src/Desktop/Desktop.csproj
```

Cada corrida deja en su carpeta: `Planos/` (idw + `.quality.txt` por plano), `corrida.log`,
`Resumen_Corrida.html/.csv` (peor score primero) y `Listado_Piezas.xlsx`.

## Operativa y disciplina (no negociables)

- **Recompilar la solución con Desktop CERRADA** antes de cualquier corrida.
- **NUNCA recompilar la solución mientras corre una corrida** (aprendida a las malas, 50ª):
  los DLLs del bin se pisan en caliente y la corrida muere o se cuelga en silencio.
- **Un commit por tanda + tag** (`tanda-NN`): si una corrida detecta regresión, se revierte la
  tanda con git, no a mano. No hay push automático.
- **Lo puro va a Core con tests; la capa Inventor es ejecutora** (ver skills del proyecto; el
  PLAN_REFACTOR se retiró del árbol al completarse — registro en CONTEXTO_HISTORICO §documentos
  retirados). Los comentarios de workaround viajan con el código al moverlo.
- **Medir antes de optimizar** (el profiler ya evitó tres optimizaciones equivocadas).
- Al cerrar sesión: appendear la tanda a **[HISTORIAL_TANDAS_3.md](HISTORIAL_TANDAS_3.md)** (el
  tomo ACTIVO desde la 99ª; el 1 y el 2 están sellados), actualizar este estado, y si se
  descubrió un bug COM nuevo, añadirlo a INVENTOR_BUGS.md.
- **Cerrar el proceso de la corrida al terminar** (27ª): `App.dll` lanzado con `Start-Process`
  queda vivo reteniendo `Inventor.dll` y **bloquea el siguiente build** (visto dos veces el
  04-08). Matarlo antes de compilar, junto con `Inventor.exe`.

## Referencias rápidas

- **Proyectos de prueba**: `proyectos3d\14142-9077-301\14142-9077-301.iam` (24 piezas,
  3 estructuras — el habitual) y `proyectos3d\04 Diseño mecánico\10 Estructura\01 Ensamblajes\
  12997-10-100 Conjunto estructura pesaje y polipasto.iam` (127 piezas, 7 estructuras).
- **Corrida de referencia del BANCO (vigente)**: **`output/20260731_141954`** — el banco de 25
  planos se REGENERÓ desde ella en la 98ª (al adoptar las reglas de ancla) y es también la
  referencia del gate R1 del canario. ⚠️ Su base de Behaviour está DESFASADA de los dibujos
  actuales (Doc 71 real vs 75; ver PENDIENTES §GATEADOS).
  *(Histórica: `20260723_195041`, 87ª — fue la referencia del banco de 12 columnas con P010 base
  80, **superada** por la regeneración de la 98ª.)* Otras históricas: `20260720_113107` (54ª
  paquete B — referencia del código pre-F1a/pre-knobs),
  `20260714_101423` (49ª paso A, referencia del gate del lote), `20260714_100243` (48ª, con
  ruido de crash-reintento en P022 en su log), `20260713_131854`
  (tandas 43–44), `20260713_120916` (tanda 41), `20260713_114808` (tanda 40), `20260713_110629`
  (tanda 38), `20260713_101757` (pre-interruptores), `20260710_135317` (Fase B aprobada).
- Norma de acotación UNE 1-039-94 / ISO 129 y plano de referencia hecho a mano: ver raíz del
  repo y `referencia/`.
- Parámetros clave (márgenes, costes del optimizador, penalizaciones de QA, alturas de texto):
  tabla §12 de [HISTORIAL_TANDAS_1.md](HISTORIAL_TANDAS_1.md); limitaciones conocidas: §10.


## 📦 Registro histórico — movido a CONTEXTO_HISTORICO.md (99ª, 2026-08-03)

> Todo lo marcado «registro histórico / RESUELTO / CERRADO» (tandas 46ª-93ª: estados antiguos,
> planes ejecutados, notas de activación resueltas y los bloques RESULTADOS AUTOMATICOS) vive en
> **[CONTEXTO_HISTORICO.md](CONTEXTO_HISTORICO.md)** — mismo criterio que el corte de los
> HISTORIALES: este documento queda con lo VIGENTE, tratable por los agentes de una lectura.
> Regla intacta: si algo del histórico contradice la tabla ⛔ de arriba, **gana la tabla**.
