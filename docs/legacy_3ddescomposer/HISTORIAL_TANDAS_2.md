# Historial de tandas — PARTE 2 (tandas 51ª en adelante — las RECIENTES)

> Continuación de [HISTORIAL_TANDAS_1.md](HISTORIAL_TANDAS_1.md) (tandas 1ª-50ª + secciones de
> referencia §1-§12). **Las tandas nuevas se APPENDEAN AQUÍ al cerrar sesión**; no reescribir lo
> anterior. El estado actual vive en CONTEXTO_PROYECTO.md; la semántica COM real en
> INVENTOR_BUGS.md. (División en dos partes: 67ª tanda, 2026-07-22.)

---

> **═══ 2026-07-14 (51ª-52ª, SIN COMMIT — retención del usuario) — SEMÁNTICA DELINEANTE, TABLA SÓLIDA/PIE, REDISTRIBUCIÓN MEDIDA NEGATIVA, PUENTE FINAL ═══**
>
> Trabajo acumulado en el árbol (commit retenido por orden expresa; tanda-51 = solo Fase 1):
> - **v4 Fases 1-3 + PLAN_SEMANTICA_Y_REGLAS_DE_ACOTADO** (ver ese doc, con auditoría):
>   clasificador semántico sobre clasificación+tags, perfiles con AllowCategory/PriorityOrder/
>   configs (Inspection/SheetMetal/ProfessionalAssembly nuevos), intención de vistas, sección
>   A-A (firma AddSectionView por reflexión), estilo por perfil, umbrales de detalle por perfil
>   (MaxDetailViews/LocalNeighborhoodFraction/AggressiveMigration — P010 documentado).
> - **Suelo semántico → optimizador CONECTADO** (críticas resisten como generales) + contorno
>   etiquetado Overall en creación.
> - **Tabla de información**: obstáculo SÓLIDO (ninguna LÍNEA de cota la atraviesa —
>   `ViewObstacles.BlocksDimensionLines`, violación dura) y SIEMPRE a pie de página (el planner
>   suelta Ref.→Masa→Descripción antes de subirla sobre el cajetín).
> - **Peldaño de REDISTRIBUCIÓN (bajar escala en la misma hoja antes de crecer): MEDIDO
>   NET-NEGATIVO** en `20260714_115241` (banco exit 1: P021 −6, P012 −6, P100 −2, P011 −2,
>   P010 −2; P019 +2, P004 +4) — la figura a 1:50/1:100 dispara cruces (que "cabe" no cuenta,
>   a propósito) y leaders. APAGADO (`MaxScaleReductionRungs = 0`); reactivar = guardia
>   evaluar-y-revertir.
> - **Puente final**: `FunctionalDimensionRegistry` (cotas-funcionales.csv → tag «funcional»
>   por ModelValue), `ContactDetector` v1 (puro, sin cablear), `SemanticCalibrationAdvisor`
>   (recomienda, no aplica). Oclusión: miniproyecto pendiente.
> - Dos corridas murieron por crash RPC (App muerto + Inventor huérfano al 100 %) — patrón:
>   matar procesos y relanzar. 23 bloques de test en verde. **Gate del lote corregido EN CURSO**
>   al escribir esto; criterio scores ≥ `20260714_101423` + banco exit 0.
>
> **ADENDA (cierre de sesión)**:
> - Corrida `20260714_121241` (peldaño apagado): P012/P021 RECUPERADOS, P019 +2 y P004 +4 se
>   mantienen; quedan **3 regresiones −2 (P010/P100/P011)** atribuibles a suelos/tabla sólida —
>   banco exit 1; métricas de presentación claramente mejores (P019 alineación 33→83, P012
>   estrena detalle 14 %). **La validación final la hará el usuario** (dijo: "continúa con el
>   plan hasta el final y ya después lo validaré yo").
> - **Miniproyecto `AddSectionView` ÉXITO** (INVENTOR_BUGS §Secciones): línea de corte en
>   coordenadas de HOJA sobre sketch de la vista + 7 args posicionales → sección al primer
>   intento; el ejecutor de producción queda VALIDADO. Miniproyecto de OCLUSIÓN inconcluso
>   (límites del late-binding PS documentados; rehacer como consola C#).
> - **Puente final añadido**: `FunctionalDimensionRegistry` (cotas-funcionales.csv → tag
>   funcional por ModelValue), `ContactDetector` v1 (puro), `SemanticCalibrationAdvisor`
>   cableado a la salida de `--banco`. Tabla SIEMPRE a pie de página (suelta columnas).
> - **PLAN v5 "El delineante exigente" registrado** como roadmap vigente (5 fases; empezar por
>   oclusión). CONTEXTO consolidado con el estado y TODO lo pendiente.
>
> **ADENDA 2 — PLAN v5 EJECUTADO en la misma sesión** ("ejecuta el plan hasta el final, lo
> validaré yo"):
> - **Fase 1 ✅**: miniproyecto de oclusión como consola C# (`tools/ViewDiag`, fuera de la sln)
>   — ÉXITO: curva→ocurrencia vía `EdgeProxy.ContainingOccurrence`; "sin curvas visibles =
>   oculta" validado en E02 (BLOCKFLANGE 0 curvas); en C# early-bound las curvas están sin
>   `Update` (el Count=1 del PS era artefacto late-bound). Semántica → INVENTOR_BUGS §Oclusión.
>   CABLEADO: `ProbeOccludedOccurrences` + `ProfileSectionConfig.RequireOcclusionSignal` (true)
>   — la A-A del perfil Assembly solo se crea con componentes ocultos (y solo entonces cae la
>   Trasera). Contacto v1 cableado como OBSERVABILIDAD (`LogContactPairs` en estructuras,
>   tolerancia 1 mm); coplanaridad fina = base probada, motor pendiente.
> - **Fase 4 ✅**: reutilización de vistas EXTENDIDA A CHAPA (`TryReuse` por nombre en
>   `SheetMetalDrawingBuilder` con fallback y borrado de sobrantes; escalada y reintento de
>   gemela conservan vistas). Aquí está el ahorro real (multi-vuelta = chapas).
> - Fases 2 (calibración con corridas) y 3 (sesión con delineante) = del usuario; Fase 5 solo
>   queda ergonomía Desktop (WPF/UX). Build 0/0, 23 bloques de test en verde, SIN COMMIT.
> - Gate esperado (usuario): tiempos de chapa a la baja con «vista(s) reutilizadas», sin
>   secciones en planos sin ocultos, scores ≥ salvo las 3 regresiones −2 conocidas.

> **── 2026-07-14 (50ª, MEDIDA) — GATE DE LOTE: corrida `20260714_104814` vs `20260714_101423` — APROBADO ──**
> - **Quality reports 24/24 IDÉNTICOS + `--banco` OK exit 0** — el lote entero (puntos 2-6) no
>   cambia ningún score/error/warning.
> - Log: +2 líneas clave por un **crash RPC durante P015** (0x800706BE, `RunResilient` relanzó
>   al 1er intento, quality intacto — mismo fenómeno que P022 en `_100243`; la ubicación del
>   crash varía, coherente con la inestabilidad estructural de INVENTOR_BUGS). Fuera del ruido
>   del crash, las líneas clave son idénticas 1:1.
> - **Punto 2 MEDIDO**: P010 `detalles` 11 803 → **9 226 ms (−22 %)**, `pipeline` 18,1 → 15,9 s,
>   `escalada` 30,8 → 27,7 s. La caché de resoluciones (`DetailEntrySet`) rinde.
> - **Punto 3 — durmiente en este banco (hallazgo honesto)**: 0 reutilizaciones — TODAS las
>   piezas multi-vuelta del banco (P010/P021/P006…) son CHAPAS, excluidas por diseño del
>   alcance PartGrid. El código queda correcto y sin riesgo (la ruta no se ejecuta); se activará
>   cuando una pieza no-chapa escale de hoja. Extenderlo a los layouts de chapa exigiría tocar
>   la mutación del set de vistas (gemela/reintento) — solo con evidencia de que compense.
> - **La referencia SIGUE siendo `20260714_101423`** (la corrida nueva lleva el ruido del crash
>   en su log y no aporta nada al banco: 24 iguales). Banco sin regenerar.
> - **PLAN v3 COMPLETADO**: 6/6 puntos implementados y gateados. Dos corridas intermedias
>   murieron por recompilar la solución MIENTRAS corrían (los DLLs del bin se pisan en caliente)
>   — ⚠️ regla nueva de operativa: NUNCA compilar durante una corrida.

> **═══ 2026-07-15 (53ª, SIN COMMIT — se suma al lote retenido) — PLAN DE CALIBRACIÓN AUTOMÁTICA EJECUTADO ENTERO + BIBLIOTECA DEL DELINEANTE + MEMORIA MEDIDA ═══**
>
> Bitácora completa: PLAN_CALIBRACION_AUTOMATICA.md (este resumen enumera; aquel documento
> detalla). Suite 29 bloques en verde, build 0/0, TODO sin commit (mismo lote 51-52+v5+v6+v7).
>
> - **Módulo `Core/Calibration` completo** (las 10 fases del plan): `FeatureExtractor` (~45
>   métricas objetivas por plano desde `SheetSnapshot`, MISMO extractor para generado y
>   referencia — incluye las visuales de la Fase 9), `SimilarityEngine` (coste ponderado,
>   `calibracion-pesos.csv` versionable), `ParameterOptimizer` (descenso coordinado +
>   Nelder-Mead, deterministas, límites, caché de puntos — una evaluación = una generación),
>   `PartFamilyClassifier` + `ProfileLearner` (calibración por familia con mantener-o-mejorar
>   → `calibracion-perfiles.csv`), `PatternAdvisor` (Fase 8, informativo) y
>   `CalibrationReportBridge`. 6 bloques de test nuevos.
> - **Informes de calidad actualizados al plan** (petición explícita): el bridge vuelca en las
>   Estadísticas de cada `.quality.txt` lo que el QA clásico no medía (`cruces_aprox`,
>   `solapes_texto`, `separacion_min_mm`, equilibrio/homogeneidad/espacio negativo/margen…) —
>   observación pura, score intacto, sin pisar claves del analizador. Banco: +2 columnas
>   informativas (`CrucesAprox`/`SolapesTexto`) RETROCOMPATIBLES (banco de 10 columnas → null,
>   sin deltas fantasma); asesor con 2 consejos nuevos.
> - **Cableado**: cada corrida emite `<plano>.idw.features.csv` (interruptor
>   `EnableFeatureExport`, REVERT false); CLI nueva: `--features`, `--similitud`, `--patrones`,
>   `--calibracion-pesos-crear`, `--referencias-crear` y `--auto-calibrar <iam> --referencia
>   <carpeta|biblioteca> [--evaluaciones N] [--algoritmo cd|nm]` (App/AutoCalibrationMode:
>   restaura SIEMPRE los vigentes al acabar). Binder de 6 parámetros calibrables (interruptores
>   pasan de `readonly` a mutables, defaults INTACTOS, binder único escritor).
> - **1ª auto-calibración COMPLETADA** (`20260715_101736`, 6 evaluaciones contra la referencia
>   pre-lote vectorizada): coste 38,23 → **25,66 (−33 %)**. Hallazgo clave para el GATE:
>   apagar `EnableNobleFreeRegions` es lo que MÁS acerca el lote a la referencia (37,0→25,7) —
>   primer interruptor a mirar en la bisección de P010/P015/P011. Por familias: Placa 0 ·
>   Estructura 8,80 · Chapa 27,38 · Soporte 69,29 (donde el lote más se separa).
> - **Corrida de prueba `20260715_123916`**: `--banco` reproduce EXACTAMENTE el gate conocido
>   (P010 82, P011 98, P015 98 + mismas mejoras) → todo lo de esta tanda es NEUTRO para los
>   scores.
> - **Memoria (incidencia del usuario, MEDIDA)**: dentro de una sesión Inventor crece MONÓTONO
>   ~30-40 MB/plano y no baja al cerrar documentos; solo un relanzamiento la devuelve. Remedios:
>   barrido `Documents.CloseAll(UnreferencedOnly: true)` por job (medido: cierra 0 en este
>   código — la higiene de Close emparejado ya evitaba huérfanos; queda de red de seguridad) y
>   guardia `InventorJobRunner.MaxInventorWorkingSetBytes` (8 GB; aquí el RPC mata antes ~2,5 GB
>   — su valor real es en máquinas estables de producción). Línea `[Memoria] X GB` por job =
>   curva de la sesión en el log. INVENTOR_BUGS §Memoria.
> - **Robustez ganada a golpes**: la lectura inicial del conjunto (`ReadOverallInfo`) corría
>   FUERA de `RunResilient` y abortó la 1ª auto-calibración cuando Inventor amaneció muerto
>   entre evaluaciones → ahora va tras la red con reader fresco. `--features` y
>   `--referencias-crear` cierran su Inventor al acabar; el lote de referencias va plano a
>   plano tras `RunResilient`.
> - **BIBLIOTECA DEL DELINEANTE** (objetivo vigente): `ReferenceLibrary` +
>   `calibracion-referencias.csv` (formato largo, fallo alto) construida con
>   `--referencias-crear` desde los **227 planos acotados a mano** (entonces bajo `proyectos3d`;
>   fuente canónica desde la 86ª: `227_idw`)
>   (Estructuras 110 · Tolvas 73 · Diseño mecánico 25 · 14142 11 · Depósitos 8). Emparejamiento
>   por SIMILITUD ESTRUCTURAL (contexto: vistas/cotas/círculos/escala/hoja — NUNCA presentación,
>   sesgaría) con umbral `MaxContextDistance` 0,75 y auditoría del emparejamiento en la 1ª
>   evaluación; nombre exacto sigue teniendo prioridad. Al cierre de esta tanda la biblioteca
>   estaba CONSTRUYÉNDOSE (lote en marcha).
>
> **Lecciones de la sesión** (además de las de INVENTOR_BUGS §Memoria):
> - El ciclo de auto-calibración sirve también como INSTRUMENTO DE MEDIDA del lote retenido:
>   cuantificó qué interruptor separa más la presentación de la referencia sin tocar el QA.
> - "Menor coste" solo significa "más parecido a la referencia elegida": contra la referencia
>   pre-lote optimiza hacia el pasado; el aprendizaje de estilo real exige la biblioteca del
>   delineante — por eso el emparejamiento por similitud era imprescindible, no un extra.
> - Reemplazos masivos de texto con PowerShell 5.1 sobre ficheros UTF-8 sin BOM CORROMPEN la
>   codificación (doble UTF-8) — usar el editor con codificación explícita; detectado y
>   reparado en Program.cs invirtiendo la transformación (1252→UTF-8).
> - Los `.features.csv` de una corrida vieja se pueden fabricar A POSTERIORI con `--features`
>   sobre sus .idw: cualquier corrida histórica es convertible en referencia.
>
> **PENDIENTE al cierre**: (1) biblioteca terminando de construirse → `--auto-calibrar
> --referencia calibracion-referencias.csv` (ENTRENAR con los 227 = objetivo vigente);
> (2) `--patrones` sobre la biblioteca (Fase 8 con datos reales); (3) decisión del usuario del
> gate del lote (ahora con la pista de NobleFreeRegions); (4) cargar `calibracion-perfiles.csv`
> al generar (el generador aún no LEE lo aprendido); (5) resto de pendientes consolidados en
> CONTEXTO.

> **═══ 2026-07-20 (54ª, SIN COMMIT — se suma al lote retenido) — ENTRENAMIENTO CON LOS 227 DEL DELINEANTE + --con-calibracion + PLANIFICACIÓN VISUAL (plan_calidad P1/P2/F3/F7) + ARQUITECTURA_SISTEMA ═══**
>
> Bitácoras completas: PLAN_CALIBRACION_AUTOMATICA.md §54ª y plan_calidad.md (anexo). Suite 34
> bloques en verde, build 0/0, TODO sin commit (mismo lote 51-52+v5+v6+v7+calibración).
>
> - **Pendiente 3 EJECUTADO — `--con-calibracion`**: el generador LEE `calibracion-perfiles.csv`
>   y aplica por familia antes de cada plano (`Core/Calibration/FamilyParameterResolver` nuevo:
>   aprendido FUSIONADO sobre vigentes; el finally restaura SIEMPRE; con `--auto-calibrar` se
>   ignora). OFF por defecto — sin el flag la corrida es reproducible frente al banco.
> - **Biblioteca VERIFICADA COMPLETA** (227/227, distribución exacta) y **`--patrones`** sobre
>   ella: el delineante migra a detalle con leader >~40 mm, "largo" >~78 mm, detalle en 205/227.
> - **ENTRENAMIENTO COMPLETADO** (`20260720_092516`, 12 evals CD, ~7 min/generación, 0 muertes
>   RPC): mejor punto 130,07 (base 133,15) = jerarquía 1700 + leader 800 + **semántica de
>   layout OFF** + confort/nobles ON. Emparejamiento 24/24 por similitud (0,03–0,32).
>   **HALLAZGOS**: contra el delineante, apagar nobles (+1,96) o confort (+1,06) EMPEORA —
>   contrario a la 1ª auto-calibración (que optimizaba hacia el pasado del generador); la pista
>   del gate "apagar NobleFreeRegions" queda desacreditada. `EnableSemanticLayoutPriority=OFF`
>   es lo que MÁS acerca al estilo humano Y es interruptor de bisección del gate — las dos
>   señales apuntan al mismo mando (bisecarlo PRIMERO). Peldaño a 2 sigue siendo malo (140,2).
>   Familia más lejana: Soporte (311).
> - **BUG DE DISEÑO ARREGLADO — listón entre referencias**: ninguna familia adoptaba porque el
>   ProfileLearner comparaba costes de referencias DISTINTAS (0-69 contra el generador vs
>   127-311 contra el delineante). `CalibratedProfile.Reference` (CSV 6 columnas,
>   retrocompatible con 5): cambio de referencia = listón reiniciado; AutoCalibrationMode pasa
>   la identidad y loguea el reinicio. Las 4 familias adoptaron el punto del delineante
>   (reconstrucción determinista del CSV desde el log; evaluaciones acumuladas 30).
> - **Plan "planificación visual" (pegado por el usuario) — veredicto contra el código** (mapa
>   en ARQUITECTURA_SISTEMA.md): migrar-todo-lo-contenido y caja de texto reservada YA existían;
>   huecos reales = presión LOCAL (todo era global) y detalles que no crecen. Implementado:
>   término de PRESIÓN LOCAL de pareja en el optimizador (`LocalPressureCost`/`RadiusCm`,
>   simétrico → ICM sigue monótono; invisible al QA → las guardias siguen mandando; OFF) y
>   `DetailTargetSheetFraction` (0,5 vigente; subirlo deja crecer detalles SOLO si SearchSpot
>   encuentra hueco). Knobs: `layout.local_pressure_cost` [0,400] y
>   `pipeline.detail_target_sheet_fraction` [0.4,0.8].
> - **plan_calidad.md (usuario) CREADO y EJECUTADO P1+P2+F3v1+F7v1**: `SheetHeatMap` (Core —
>   mapa de calor unificado: texto por área, líneas/leaders por corredor, vistas de fondo;
>   PeakPressure/MeanPressure/HotCellFraction/FindCoolPoints), `DimensionViewAssignmentPlanner`
>   (asignación global cota→vista por puntuación carga+escala+prioridad+presión; cableado en
>   los 2 puntos de DeduplicateAcrossViews tras `EnableGlobalViewAssignment` OFF, knob
>   `pipeline.enable_global_view_assignment`), métricas `presion_max`/`presion_media`/
>   `celdas_calientes_pct` en FeatureExtractor→informes→banco→coste, y `QualityActionAdvisor`
>   (F7 v1: el QA PROPONE acciones `accion_sugerida_N` en las estadísticas — no ejecuta).
>   Bloque de test nuevo `VisualPlanningTests` (13 casos). Catálogo del binder: 9 knobs.
> - **ARQUITECTURA_SISTEMA.md NUEVO**: mapa estructural fichero a fichero (5 exploradores en
>   paralelo, verificado contra el código) — capas, flujos, ~110 ficheros, mapa COMPLETO de
>   mandos de calidad (§7), cobertura de tests y huecos. Enlazado desde CONTEXTO. Observaciones:
>   `Infrastructure/FileSystemService.cs` sin consumidores; `Rules/ComponentClassifier` sin test.
>
> **Lecciones de la sesión**:
> - "Menor coste = más parecido a la referencia ELEGIDA" tiene una consecuencia dura: los
>   perfiles aprendidos solo son comparables dentro de su referencia — el listón
>   mantener-o-mejorar necesita saber CONTRA QUÉ se midió (ya lo sabe).
> - Optimizar hacia el pasado del generador y hacia el delineante dan direcciones OPUESTAS en
>   nobles/confort: toda conclusión de calibración debe citar su referencia.
> - El mismo interruptor (`EnableSemanticLayoutPriority`) aparece como sospechoso del gate y
>   como mayor separación del estilo humano: priorizar su bisección.
>
> **CORRIDAS DE VALIDACIÓN (mismo día, tras el cierre — puntos 1 y 3 ejecutados):**
>
> - **Corrida 1 `--generate --con-calibracion`** (`20260720_110029`, media 96,6, banco exit 1):
>   el estilo del delineante SE NOTA — leaders desplomados en 8 planos (P008 108→37 mm, P006
>   72→43, P013 62→34), detalles NUEVOS donde no había (P012/P013 0→1 vista, P012 migra 14 %),
>   alineación arriba (P008 50→100 %). Scores: P008 96→100, P019 96→100, P004 94→98 (+12);
>   P011/P015 100→98 (las −2 conocidas del lote) y **P010 92→76** (11 warnings — la
>   combinación jerarquía 1700+leader 800+semántica OFF castiga al plano más difícil; P015/P021
>   empeoran leaders 40→70/39→76). Neto −8: el estilo mejora, P010 concentra el daño.
> - **Corrida 2 BISECCIÓN `EnableSemanticLayoutPriority=false` a solas** (`20260720_110902`,
>   media 96,9, banco exit 1): las 3 regresiones del gate **NO CAMBIAN** (P010 82, P011 98,
>   P015 98 — IDÉNTICAS al gate con semántica ON) y P008 sube 98→100. **VEREDICTO: el
>   interruptor queda EXONERADO como causa del gate**; apagarlo es score-neutral (+2 neto) y es
>   la dirección del delineante — se puede adoptar por estilo sin coste de score. Las
>   regresiones del gate tienen OTRA causa (siguientes sospechosos: ProOrderInversionCost 1500
>   y EnableComfortDepth — los huecos nobles ya quedaron desacreditados como remedio).
>   Interruptor REVERTIDO a true tras la corrida; build 0/0 y suite en verde re-verificados.
> - Comparando 1 vs 2: el daño EXTRA de P010 en la corrida 1 (76 vs 82) viene de jerarquía
>   1700 + leader 800 aplicados a la familia Chapa, no de la semántica. Remedio natural:
>   entrenamiento POR FAMILIA con más presupuesto, o retirar la familia Chapa de
>   calibracion-perfiles.csv hasta calibrarla mejor.
> - **Corrida 3 BISECCIÓN `ProOrderInversionCost=600` a solas** (`20260720_112303`, banco
>   exit 1): las 3 regresiones IDÉNTICAS (P010 82, P011 98, P015 98) — **jerarquía EXONERADA**.
> - **Corrida 4 BISECCIÓN `EnableComfortDepth=false` a solas** (`20260720_113107`, banco
>   exit 1): **P010 82→94, POR ENCIMA del banco (92)** — 🎯 **EL CONFORT ES EL CULPABLE de la
>   regresión de P010**. Coste de apagarlo: P012 100→98 (nueva −2) y P008 vuelve a 98.
>   P011/P015 −2 NO cambian (causa aparte). TRADE-OFF abierto: el entrenamiento dice que el
>   confort ACERCA al delineante (+1,06 al apagarlo) — score vs estilo; opción fina: confort
>   OFF por defecto y ON por familia vía calibración donde no dañe. Interruptor revertido.
> - **Corrida 5 BISECCIÓN tabla NO-sólida (`BlocksDimensionLines=false`) a solas**
>   (`20260720_113936`, banco exit 1): **P011 RECUPERA su 100** — 🎯 la tabla sólida es la
>   causa de su −2. P015 98 y P010 82 no cambian. La tabla sólida fue decisión deliberada del
>   usuario (2026-07-14): mantenerla y asumir la −2 es defendible. Revertida a sólida.
>
> **MATRIZ DE BISECCIÓN FINAL (todas las corridas del 2026-07-20, banco = pre-lote; tras cada
> corrida el interruptor se revirtió y build+suite quedaron verificados):**
>
> | Corrida | Interruptor aislado | P010 | P011 | P015 | Colaterales |
> |---|---|---|---|---|---|
> | Gate 135546 | (lote completo vigente) | 82 | 98 | 98 | P019 100, P004 98, P008 98 |
> | 2 `_110902` | Semántica OFF | 82 | 98 | 98 | P008 100 — EXONERADA (y estilo delineante) |
> | 3 `_112303` | Jerarquía 600 | 82 | 98 | 98 | P008 100 — EXONERADA |
> | 4 `_113107` | Confort OFF | **94** | 98 | 98 | P012 98, P008 98 — **CULPABLE de P010** |
> | 5 `_113936` | Tabla no-sólida | 82 | **100** | 98 | P008 98 — **CULPABLE de P011** |
>
> **DIAGNÓSTICO CERRADO**: P010 −10 ← confort · P011 −2 ← tabla sólida · P015 −2 ← RESIDUAL
> (ninguno de los 4 interruptores; probablemente interacción o capas 51-52). Paquetes de
> decisión del gate: (A) lote tal cual = neto −4 con P010 82; (B) lote + confort OFF = neto
> ≈ +4 con P010 94 y P012 98, pagando estilo (el confort acerca al delineante); (C) B + tabla
> no-sólida = recupera también P011 pero renuncia a una petición explícita del usuario.
> En cualquier paquete, semántica OFF es adoptable gratis por estilo. Candidato a resolver el
> trade-off del confort sin pagar score NI estilo: la PRESIÓN LOCAL (plan_calidad F2/F3) como
> sustituto — experimento de la siguiente tanda de calibración.
>
> **🎯 GATE CERRADO — PAQUETE B ADOPTADO por el usuario ("b", 2026-07-20 ~11:55)**:
> `EnableComfortDepth = false` pasa a VIGENTE (REVERT: true; sigue calibrable — el
> entrenamiento puede reactivarlo por familia). Build 0/0 + suite en verde con el default
> nuevo. **Nueva corrida de REFERENCIA: `20260720_113107`** (la corrida 4 de la bisección ES
> el paquete B ya medido); **banco REHECHO** desde ella (12 columnas) y sanity `--banco`
> exit 0 (24/24 iguales). La retención del lote 51-54 TERMINA aquí.
>
> **Notas del cierre**: (1) el commit `fb9130c` ("sistema de cotas con algoritmo d
> eaprtendizaje", 10:13) lo hizo el propio usuario desde su otra cuenta (Xkmarasa) e incluyó
> el lote 51-53 + la mañana de la 54ª; el commit de cierre del gate va ENCIMA con el resto de
> la 54ª. (2) El usuario reorganizó la documentación: los .md de la raíz viven ahora en
> `documentacion/` — actualizar cualquier enlace relativo que se encuentre roto al usarlos.
> (3) La corrida de referencia anterior (`20260714_101423`) queda como histórica.

> **═══ 2026-07-20 (55ª) — PLAN_EVOLUCION2 PRIMER LOTE: F8 perceptuales + F4 v2 + F3 v2 + F5 v1 ═══**
>
> Modo autónomo encargado por el usuario ("ves terminando el plan2 y pasa al 3 y al 4 sin mi
> interacción"). Bitácora detallada: plan_evolucion2.md §55ª. Todo OFF por defecto.
>
> - **F8**: `SpatialEntropy()` y `ZoneContrast()` en `SheetHeatMap` → `entropia_espacial_pct` y
>   `contraste_zonas_pct` en vector/`.quality.txt`/banco.
> - **F4 v2**: `QualityActionAdvisor` completa las acciones del plan (detalle pequeño→escala;
>   vista sobrecargada→migrar). Bucle cerrado pendiente (F9, 57ª).
> - **F3 v2**: `EnableHeatMapFreeRegions` (OFF) — huecos FRÍOS del mapa como puntos de
>   reubicación (pesa la tinta de líneas/leaders). Knob `layout.enable_heatmap_free_regions`.
> - **F5 v1**: `EnableSaturationDetailTrigger` (OFF) + `SaturationDetailPressure` (1,0) — la
>   saturación ZONAL dispara migración agresiva a detalles; sin coste apagado. Knob
>   `pipeline.enable_saturation_detail_trigger`.
> - Binder: 11 knobs · tests +2 casos (perceptuales a mano, asesor v2) · build 0/0 · suite verde.
> - **VALIDACIÓN**: corrida `20260720_121907` vs `20260720_113107` → IDENTICAS (24/24, log
>   102/102) + banco exit 0. Diferencia intencional: 2 estadísticas nuevas por informe.
>   Commit tag `tanda-55`.

> **═══ 2026-07-20 (56ª-59ª, modo autónomo) — v2 COMPLETA + v3 v1 + v4 v1 ═══**
>
> Cuatro tandas encadenadas sin intervención (encargo: "termina el plan2, pasa al 3 y al 4").
> CADA una: código+tests → build 0/0 → suite verde → corrida de validación IDENTICAS vs
> `20260720_113107` + banco exit 0 → commit con tag. Bitácoras detalladas en los planes.
>
> - **56ª** (`tanda-56`, corrida `_123118`): F7 v1 — 4 métricas de POSICIÓN en el vector +
>   `--patrones` POR FAMILIA del delineante (primeros patrones reales: Estructuras detalle con
>   >190 círculos; Diseño mecánico con >9,5 cotas/vista — valida el umbral del asesor); F2 v2 —
>   presión local como 4º factor de la asignación cota→vista; F6 resuelta documentalmente.
> - **57ª** (`tanda-57`, corrida `_124254`): **PLAN v2 COMPLETO (9/9 fases en v1+)**. F1
>   Document Planner (`DocumentPlan` consolida composición por plano, línea «[Plan documental]»)
>   + F9 bucle QA ACTIVO (peldaño de saturación post-layout: pico del campo colocado →
>   migración agresiva con guardia `AcceptSaturationRetry`, arm/disarm en el builder, OFF,
>   knob 12º).
> - **58ª** (`tanda-58`, corrida `_125404`): v3 F1+F5+F8 v1 — **BASE DE CONOCIMIENTO**
>   `conocimiento.csv` acumulativa (fila por plano: score, debilidades sin pro-*, acciones del
>   asesor, plan documental; solo generación real, la auto-calibración no contamina);
>   `plan_documental` también en las Estadísticas del informe. F2/F4/F6/F7/F9/F10/F11/F12
>   GATED con motivo (volumen de conocimiento, medida previa, segunda referencia, decisión).
> - **59ª** (`tanda-59`, corrida `_130517`): v4 F1+F9 v1 — clasificación documental COMPLETA
>   (`PlaneDocumentKind` +Inspection/Mounting/Installation/Commercial/General, perfiles con
>   reglas propias, selector total) y **Drafting Standards Engine** (`DraftingStandards` UNE/ISO
>   con selección por proyecto; el planner de detalles ya lee del motor). Resto de v4 GATED.
>
> **Estado al cierre**: suite 36 bloques, 12 knobs calibrables, banco/referencia
> `20260720_113107` intactos. TODA la maquinaria nueva está APAGADA por defecto — activarla es
> calibración con corrida. Experimentos recomendados (en orden): (1) presión local como
> sustituto del confort (P010); (2) bucle QA activo sobre P010; (3) re-entrenar
> `--auto-calibrar` con los 12 knobs contra la biblioteca (valorar búsqueda POR FAMILIA);
> (4) regenerar la biblioteca (`--referencias-crear`) para que los 227 lleven las métricas de
> posición/presión/perceptuales y los patrones por familia ganen esa dimensión.

> **═══ 2026-07-20 (post-59ª) — CONSOLIDADO DE FUTUROS EN CONTEXTO + ⚡ EXPERIMENTO Nº1 ACTIVADO POR EL USUARIO (SIN corrida) ═══**
>
> - CONTEXTO gana el apartado «📋 APARTADOS A FUTURO» (20 puntos, cada uno con su POR QUÉ no
>   se ha hecho: corridas pendientes, volumen de conocimiento, sesión con el delineante,
>   decisiones de usuario, miniproyectos COM).
> - **⚡ `LocalPressureCost` 0→150 VIGENTE** (radio 6 cm; confort sigue OFF del gate B) — el
>   usuario ordenó ejecutar el experimento nº1 sin corrida. Valor razonado (entre leader
>   bajo/medio 60/180, ≪ cruce 800); REVERT 0; sigue calibrable [0,400]. Build 0/0 + suite 36
>   en verde. **⚠️ La próxima corrida NO será idéntica a `20260720_113107` A PROPÓSITO** —
>   validarla con `--banco` (P010/P012/P015) y métricas de estilo; si empeora lo QA-visible,
>   REVERT y corrida de confirmación.
>
> **PENDIENTE al cierre**: (1) decisión del gate — con la bisección hecha: aceptar el neto, o
> seguir bisecando (ProOrderInversionCost→600 y EnableComfortDepth→false, una corrida cada
> uno); y decidir si se adopta semántica OFF por estilo (score-neutral); (2) re-entrenar con
> el binario de 9 knobs (presión local, crecimiento de detalles, asignación global entran en
> la búsqueda) — valorar búsqueda POR FAMILIA para arreglar Chapa/P010; (3) plan_evolucion2.md
> (v2): Document Planner, QA activo cerrado, detalles dinámicos, patrones, perceptuales;
> (4) resto consolidado en CONTEXTO.

> **═══ 2026-07-21 (60ª) — pla_sematica.md Fase 2: SemanticRole ═══**
>
> Encargo: "revisa pla_sematica.md y sigue el plan" — nuevo plan de evolución de la semántica
> (`documentacion/pla_sematica.md`, propuesta de evolución, no v4). Su Fase 1 ("mantener el
> sistema actual") ya estaba cumplida; esta tanda cierra su **Fase 2 — Añadir SemanticRole**.
>
> - `SemanticRole` (enum, `Core/Rules/DimensionSemantics.cs`): el "¿qué función cumple?" de una
>   cota, complementario a `DimensionSemanticCategory` ("¿qué es?"). 9 valores del plan
>   (`None`/`PrimaryReference`/`FunctionalInterface`/`Envelope`/`Positioning`/`Machining`/
>   `Inspection`/`PatternMember`/`LocalFeature`/`Derived`); solo se ASIGNAN los 6 que tienen
>   señal justificable hoy (Derived, Envelope, FunctionalInterface, Positioning×2, Inspection×2,
>   Machining) — `PatternMember`/`LocalFeature`/`PrimaryReference` quedan sin asignar (exigen
>   densidad/patrón/cadena, señal que hoy solo calcula el layout — mismo motivo por el que
>   `ShouldMigrateToDetail` tampoco se decide en el clasificador).
> - `DimensionSemanticInfo` gana `Role` con valor por defecto `SemanticRole.None` (parámetro
>   posicional final) — no rompe construcciones existentes ni el contrato de equivalencia
>   IDENTICAS: **nadie consume `Role` todavía** (ni perfiles ni layout), es metadato puro.
> - Tests: `DimensionSemanticClassifierTests.Rol_semantico_por_categoria` (7 casos, una rama
>   por branch del clasificador). Build 0/0, suite 36 bloques verde.
> - **Sin corrida de validación**: cambio aditivo puro (nuevo campo no leído por nadie), no
>   puede afectar la salida generada — no aplica el gate IDENTICAS de cambios de comportamiento.
> - **Roadmap del plan** (pla_sematica.md §13): Fase 1 ✔, **Fase 2 ✔ (esta tanda)**. Pendientes:
>   Fase 3 (`SemanticRelationshipEngine`), Fase 4 (`SemanticRecommendationEngine`), Fase 5
>   (integrar recomendaciones en el Planner), Fase 6 (Layout consume solo decisiones), Fase 7
>   (QA valida reglas semánticas) — cada una es un salto de diseño mayor (nuevo motor con
>   propósito propio), no una extensión de este commit; requieren decisión de usuario antes de
>   acometerse una por una.

> **═══ 2026-07-21 (61ª) — pla_sematica.md: Fases 3-5+7 (Fase 6 GATED con motivo) ═══**
>
> Encargo: "revisa que todas las ideas del pla_sematica se puedan integrar en mi sistema y
> complétalo hasta el final actualizando la documentación". Veredicto de viabilidad (detalle en
> pla_sematica.md §16): el plan mezcla (a) metadato puro sin consumidor — siempre integrable,
> (b) motores derivados con señal 100% real hoy — integrables SI se limitan a esa señal, sin
> fabricar heurísticas sin evidencia, y (c) cambios de responsabilidad entre motores YA
> calibrados — NO integrables sin una corrida de validación (cambian el score contra el banco de
> 227 planos, y esta sesión no puede ejecutar Inventor para calibrar). Se completó todo lo del
> grupo (a) y (b), y la parte de (c) que se puede hacer de forma no invasiva (Estadísticas, nunca
> incidencias activas). Se dejó explícitamente SIN hacer lo que sí cambiaría comportamiento sin
> poder validarlo — ver Fase 6 abajo.
>
> - **Fase 3 — `SemanticRelationshipEngine.cs`** (Core/Rules): descubre `RepeatedPattern` —
>   cotas del mismo plano con igual `Name`+`Classification` (candidatas al mismo rasgo repetido,
>   plan §7 "estos agujeros pertenecen al mismo patrón"). Único tipo de relación implementado:
>   es el único con señal real disponible sin geometría; el resto de ejemplos del plan (placa que
>   soporta perfil, caras que forman unión) ya los cubre `SemanticBridge.ContactDetector`
>   (Core/Layout, contacto por cajas 3D) y no se duplican. Puro, determinista (orden de primera
>   aparición), 4 tests.
> - **Fase 4 — `SemanticRecommendationEngine.cs`** (Core/Rules): traduce cada `RepeatedPattern`
>   en "Agrupar patrón" con confianza 1,0 (detección determinista, sin calibración todavía — el
>   día que se agrupe por criterios con ruido, la confianza pasará a depender de corrida, como
>   todo lo demás del sistema). 2 tests.
> - **Fase 5 — `SemanticReportBridge.cs`** (Core/Rules) + cableado REAL: `PartDimensionPipeline`
>   gana `LastKeptDimensionMetadata` (metadatos de dominio de la vuelta final, mismo criterio que
>   `LastDetailMigratedCount`); `PartDrawingBuilder.cs` llama al bridge junto al plan documental
>   → Estadísticas nuevas del `.quality.txt` (`patron_semantico_N`/`recomendacion_semantica_N`),
>   mismo contrato sin riesgo que `CalibrationReportBridge` (nunca incidencias, nunca pisa
>   claves, el score no se toca). **NO** se integró en `DocumentPlan`: se construye ANTES de que
>   existan las cotas del plano (línea 179 de `PartDrawingBuilder.cs`, previa al bucle de
>   escalada) — no hay relaciones que consumir en ese punto sin reordenar el pipeline. 3 tests.
> - **Fase 7 — `SemanticQualityRules.cs`** (Core/Rules): única regla con 100% de certeza sobre la
>   señal actual — ninguna cota `FunctionalInterface` debe estar `ShouldBeOmitted`. Por
>   construcción del clasificador nunca dispara hoy (verificado por test) — red de seguridad, no
>   check activo. **GATED a propósito**: NO cableada en `DrawingQualityAnalyzer` — activarla
>   cambiaría el score de planos reales sin una corrida de calibración que valide el cambio.
>   3 tests.
> - **Fase 6 — NO IMPLEMENTADA, con motivo documentado** en pla_sematica.md ("Layout deja de
>   decidir, solo organiza"): es una reestructuración del núcleo YA CALIBRADO del optimizador
>   (banco de 227 planos, score ≥90), no una capa nueva sin consumidores como el resto. Requiere
>   corrida de calibración que esta sesión no puede ejecutar (sin Inventor real) y, por el propio
>   roadmap del plan, depende de que la Fase 5 esté consumida de VERDAD por el Planner (hoy solo
>   es Estadística). Coherente con coding-standards ("nunca grandes reescrituras") y
>   ai-architecture-workflow (Arquitectura > velocidad).
> - Build 0/0 (solución completa) · suite 37→**41 bloques** verde (+4 clases de test nuevas:
>   relaciones, recomendaciones, puente de informe, reglas de QA semántico — el recuento previo
>   de "36" en tandas anteriores no incluía ya la 60ª, que ampliaba una clase existente sin
>   añadir bloque). Sin corrida de validación en Fases 3/4/7 (nada consumido por la
>   generación); Fase 5 SÍ toca la generación real pero solo añade Estadísticas — mismo criterio
>   ya usado en 55ª-58ª para features/plan documental/base de conocimiento (cambio de informe
>   esperado y documentado, no de geometría ni de score).

> **═══ 2026-07-21 (62ª) — pla_sematica.md v3: el usuario sustituye el plan por uno más ambicioso, "ejecuta el nuevo plan" ═══**
>
> El usuario reemplazó `pla_sematica.md` por una versión v3 ("Plan de evolución hacia una
> Semántica del Producto y reasignación de responsabilidades del Layout") — más radical que la
> v2 de la 60ª-61ª: su Fase 5 pide explícitamente vaciar de decisiones el Layout YA CALIBRADO
> (`DimensionLayoutOptimizer`, `DetailFencePlanner`, etc.), justo lo que la 61ª había dejado
> GATED como Fase 6. Encargo: "vuelve a revisar pla_sematica y ejecuta el nuevo plan". Mismo
> criterio de la 61ª aplicado de nuevo, sin cambiar de postura por la insistencia: se ejecuta
> todo lo que es aditivo y verificable (build+tests), y se sigue sin tocar lo que cambiaría
> comportamiento de un sistema calibrado sin poder correr una corrida real (no hay Inventor en
> esta sesión) — la petición repetida no sustituye la validación que falta.
>
> - **Fase 1 — `ProductSemanticEngine.cs`** (Core/Rules): `ManufacturingMethod` (flags: Cutting/
>   Bending/Welding/Machining/Turning/Purchased) deducido de `ComponentType` — única señal real
>   hoy. Recortada a propósito: "Función" (unión/soporte/guiado...) y "Zonas" a nivel de pieza no
>   tienen señal (sin reconocimiento de features) y no se fabrican. 6 tests.
> - **Fase 2 — `ProductRelationshipEngine.cs`** (Core/Rules): NO reimplementa agrupado — envuelve
>   `PartGroupingEngine` (ya existente, "reutilizar, no duplicar") y traduce sus grupos ≥2 a
>   `RepeatedComponent`. "Contacto" ya lo cubre `SemanticBridge.ContactDetector`. 3 tests.
> - **Fase 3 — `DocumentationSemanticEngine.cs`** (Core/Rules): compone recomendaciones de
>   componente (Fase 2) + de cota (`SemanticRelationshipEngine`/`SemanticRecommendationEngine`,
>   61ª) en `DocumentationRecommendation` (tipo nuevo, sin el campo `DimensionIndices` que solo
>   tendría sentido para la mitad de los casos — evita el "olor" de reutilizar un tipo a medias).
>   Solo Agrupaciones/Simplificación; Vistas/Escalas siguen siendo del Layout. 2 tests.
> - **Fase 4 — PARCIAL, motor listo sin cablear**: componente y cota conviven en momentos
>   distintos del pipeline real (`DocumentPlan` se construye antes de que existan las cotas;
>   la lista de componentes vive en `DrawingCreator.cs`/`PartNumberer`, sin `QualityReport` en
>   ese punto). Cablearlo de verdad exige reordenar el pipeline o verificar cada builder — no se
>   ha hecho esta tanda, documentado como pendiente en pla_sematica.md.
> - **Fase 5 — NO IMPLEMENTADA, mismo motivo que la Fase 6 de la 61ª** (ahora explícitamente
>   pedida en primer plano): vaciar el Layout de decisiones cambia lo que el generador PRODUCE,
>   rompe IDENTICAS hasta recalibrar, y esta sesión no puede ejecutar Inventor. Depende además de
>   que la Fase 4 esté consumida DE VERDAD (no solo lista) — no lo está.
> - **Fase 6 — GATED, sin cambios**: `SemanticQualityRules` (61ª) sigue siendo la única regla
>   verificable; sin cablear en `DrawingQualityAnalyzer` por el mismo motivo (score).
> - **Fase 7 — `QualityDiagnosisEngine.cs`** (Core/Quality): agrega `Issues` por categoría+
>   gravedad, `Summarize()` da la causa dominante en una frase. Puro, nunca toca el score.
>   **No cableado automáticamente**: llamarlo antes de que el QA termine de registrar sus
>   incidencias daría un diagnóstico incompleto — falta verificar el punto exacto de "QA ya
>   terminado" en cada builder, no se ha hecho esta tanda. 3 tests.
> - Build 0/0 (solución completa) · suite 41→**45 bloques** verde. Sin corrida de validación:
>   todo lo nuevo es Core puro sin consumidor en la generación real (ni siquiera Estadísticas
>   esta vez — a diferencia de la Fase 5 de la 61ª, aquí no se encontró un punto de cableado
>   seguro y verificado en el tiempo disponible).

> **═══ 2026-07-21 (63ª) — pla_sematica.md v3 Fase 4: el reordenamiento en DOS PASADAS, sin corrida ═══**
>
> Encargo: "aborda lo que ha quedado pendiente". Antes de tocar código se confirmó que Inventor
> SÍ está instalado y corriendo en esta máquina (PID 15940) — corrige la suposición de la 61ª/62ª
> de que no había forma de validar. Se preguntó al usuario si usar esa instancia para una corrida
> real; respuesta: NO lanzar corrida — cablear lo ya construido y hacer el reordenamiento que
> pla_sematica.md dejaba pendiente, sin abrir Inventor. Se hizo exactamente eso.
>
> - **`DocumentPlan` gana `Recommendations`** (`Core/Layout/DocumentPlanner.cs`): campo nunca
>   null (default `Array.Empty`) + `WithRecommendations(...)`, una SEGUNDA pasada que enriquece
>   un plan YA construido sin tocar ningún campo de composición (vistas/secciones/detalles
>   intactos — verificado por test). Es "dos pasadas", no "mover la construcción": la
>   composición se sigue decidiendo desde el perfil ANTES de que existan las cotas (sin cambios,
>   cero riesgo ahí); las recomendaciones se AÑADEN después, cuando ya se conocen.
> - **Cableado real en `PartDrawingBuilder.cs`**: justo donde ya vivía `_pipeline.LastKeptDimensionMetadata`
>   (61ª), ahora también se llama `DocumentationSemanticEngine.Recommend(componentes vacíos, cotas)`
>   y se enriquece `docPlan` antes de calcular `plan_documental`. `DocumentPlanner.Describe()`
>   menciona el recuento y las acciones cuando hay recomendaciones — crecimiento de texto
>   esperado en `.quality.txt`, mismo criterio ya usado en 55ª-61ª (nunca toca score).
> - **Sigue sin componentes, documentado sin fingir**: la lista completa del ensamblaje no vive
>   en el ámbito por-pieza de `PartDrawingBuilder` — se pasa una lista vacía a propósito
>   (`ProductRelationshipEngine` sobre vacío = sin relaciones, correcto, no una mentira). Cablear
>   el lado de componentes exige encontrar dónde esa lista y un `QualityReport` coexisten — no
>   se ha hecho.
> - Test nuevo `RunDocumentPlanRecommendationsCase` en `VisualPlanningTests.cs`: confirma que
>   `WithRecommendations` no muta el plan original (inmutabilidad de record), que no toca ningún
>   campo de composición, y que `Describe()` refleja el enriquecido.
> - Build 0/0 (solución completa) · suite 45 bloques verde (sin bloques nuevos: el test se
>   añadió dentro de un bloque existente). **Sin corrida real** — por decisión explícita del
>   usuario, no por falta de Inventor disponible (esta vez SÍ lo hay). El reordenamiento en dos
>   pasadas es, por diseño, un cambio sin riesgo geométrico: nada que un ejecutor ya lea cambió
>   de valor.

> **═══ 2026-07-21 (64ª) — pla_sematica.md v3: componentes (Fase 4) + reasignación del Layout (Fase 5, 1er paso) ═══**
>
> Encargo: "arregla lo de los componentes y realiza dsps la 5". El usuario, preguntado, autorizó
> "tócalo de verdad, acepto el riesgo sin corrida" para la Fase 5.
>
> - **Fase 4 — lado de COMPONENTES cableado**: `DrawingJob.PartsList` (que `App/Program.cs` y
>   `Desktop/MainWindow.xaml.cs` ya poblaban para el despiece) ahora también se rellena en los
>   `pieceJob` con las HERMANAS de la pieza (`piecesToDraw` de su estructura, o `looseParts` del
>   nivel raíz) — en los 4 puntos de creación (2 en App, 2 en Desktop). `PartDrawingBuilder` las
>   pasa a `DocumentationSemanticEngine.Recommend(job.PartsList, cotas)` →
>   `ProductRelationshipEngine` detecta componentes repetidos. No es la lista COMPLETA del
>   ensamblaje (esa vive en `DrawingCreator`), pero es señal real ya en memoria, sin coste COM.
>   Docstring de `DrawingJob.PartsList` actualizado (antes decía "no se usa en CreatePartDrawing").
> - **Fase 5 — 1er paso: reasignación de responsabilidad, IDÉNTICO POR CONSTRUCCIÓN.** La forma
>   responsable de "tocarlo de verdad" sin romper el sistema calibrado a ciegas es separar el
>   QUIÉN DECIDE del QUÉ SE DECIDE — y Fase 5 es en esencia arquitectónica ("el Layout deja de
>   decidir" = quién manda, no cambiar la salida). Hecho: `DocumentPlan` gana `DetailConfig`
>   (`ProfileDetailConfig` completo); `PartDimensionPipeline.Produce` recibe ahora
>   `ProfileDetailConfig detailPolicy` y sus 4 lecturas de `_profile.Details` (migrar sí/no,
>   umbral de densidad, mínimo por clúster, tope de vistas, agresividad) pasan a leer esa política
>   del PLAN. El pipeline (layout) ya no toca el perfil para decidir detalles — lo EJECUTA.
>   **Activo, por defecto, NO tras un flag** (el usuario rechazó el andamiaje apagado). Seguro sin
>   corrida porque `DocumentPlan.DetailConfig` = `profile.Details` (misma referencia, verificado
>   por test `RunDocumentPlanDetailPolicyCase`): el QUIÉN cambió, el QUÉ no — ningún valor que un
>   ejecutor lea cambió, IDENTICAS se mantiene por construcción.
> - **Lo que NO se hizo, con corrida innegociable pendiente**: cambiar el QUÉ (subir
>   `MinDimsPerCluster`, mover umbrales, sustituir heurísticas del optimizador por decisiones del
>   planner con salida DISTINTA). Eso altera lo que Inventor dibuja → rompe el banco de 227 hasta
>   recalibrar. El andamiaje ya está: como el planner es el dueño de la política, ese cambio es
>   ahora EN EL PLANNER, no cirugía en el layout.
> - Build 0/0 (solución completa) · suite 45 bloques verde (test nuevo dentro de un bloque
>   existente). Cambios en 5 ficheros de src (DocumentPlanner, PartDimensionPipeline,
>   PartDrawingBuilder, App/Program, Desktop/MainWindow) + DrawingJob docstring.

> **═══ 2026-07-21 (65ª) — Validation Framework v2: bancos de prueba por capa ═══**
>
> Encargo: revisar la alineación del `plan_preubas.md` con un plan v2 (sistema de validación
> multicapa, 7 bancos) e IMPLEMENTAR todo lo mencionado + generar los bancos de prueba. Mismo
> criterio de honestidad que las tandas 61ª-64ª: se implementa TODO como código real y tipado, y
> lo que exige corrida de Inventor o capacidad inexistente se marca **Skip** (no Pass falso).
>
> - **Nueva capa `Core/Validation/`** (9 ficheros): tipos base (`ValidationOutcome` Pass/Fail/Skip,
>   `ValidationFinding`, `ValidationBankReport` con `Accuracy`, `ValidationReport`,
>   `IValidationBank<TCase>`) + los 7 bancos del v2 + orquestador + casos semilla.
> - **4 bancos de DOMINIO PURO, funcionando con casos semilla en cada build**: Semantic
>   (`ProductSemanticEngine`; Función/Zonas = Skip, sin señal), Planning (`DocumentPlanner`),
>   Decision (situación→decisión sobre los motores semánticos de la 61ª; densidad→detalle = Skip,
>   aún lo decide el Layout), Layout (umbrales pass/fail sobre `FeatureExtractor`, hoja sintética).
> - **3 bancos con HARNESS listo, gateados a corrida**: Regression (adaptador sobre
>   `QualityBaseline` — no reimplementa), ProfessionalReference (coste de similitud vía
>   `SimilarityEngine`; necesita vectores extraídos de los .idw del delineante), Calibration
>   (mantener-o-mejorar por perfil; las mediciones salen de corridas).
> - **Bancos de prueba GENERADOS**: `SeedValidationBanks.cs` — el contenido inicial en código
>   (7 casos Semantic, 3 Planning, 2 Decision, 1 Layout). Crecer un banco = añadir un caso.
> - **Reutilización, no duplicación** (regla de las 3 preguntas): Regression envuelve
>   `QualityBaseline`; Layout y ProfessionalReference usan `FeatureExtractor`/`SimilarityEngine`
>   ya existentes; Decision usa los motores de la 61ª. Ningún motor nuevo de geometría.
> - Un dato semilla estaba mal (Assembly: `ProfessionalAssemblyProfile` NO sobreescribe `Details`
>   → hereda migrar=true, no false) — lo detectó el propio banco al correr; corregido el dato, no
>   el banco. Buen ejemplo de que el banco valida de verdad.
> - **Alineación documentada** en `plan_preubas.md §8`: tabla de los 7 bancos con su estado real,
>   mapa de vocabulario (5 niveles ↔ 7 bancos) y deuda honesta (poblar bancos con corridas;
>   Función/proceso sin motor; sin CI/CD). ARQUITECTURA gana §3.7 (capa Validation).
> - Build 0/0 · suite **46 bloques** verde (nuevo `ValidationFrameworkTests`). Todo Core puro,
>   sin tocar la generación real — cero riesgo, sin corrida necesaria.

> **═══ 2026-07-22 (66ª) — plan_preubas ejecutado hasta el final: experimento nº1 (presión local) MEDIDO y REVERTIDO ═══**
>
> Encargo: "revisa el plan_preubas.md y ejecútalo hasta el final". Ejecutados todos los niveles
> automatizables del plan, incluida la validación con corrida que estaba pendiente desde la
> activación post-59ª de `LocalPressureCost=150`.
>
> - **Nivel 0-1**: build 0/0 · suite 46 bloques, exit 0 (dos veces: antes y después del revert).
> - **Nivel 3 (sanity)**: `--banco 20260720_130517` (última completa previa) → exit 0, 24/24.
> - **⚡ EXPERIMENTO Nº1 MEDIDO — corrida `20260722_071403`** (24/24, media 97,0, con
>   `LocalPressureCost=150` vigente): `--banco` → **exit 1, REGRESIÓN QA-visible en P010:
>   94→88** (6 warnings `cruce-linea`, warnings 6 > máx 3 del banco). Las métricas de ESTILO del
>   mismo plano mejoraban (alineación 56→94, cruces_aprox 6→2, y en el resto de planos leaders y
>   alineación se movían hacia el delineante) — pero la doctrina es clara: un ahorro de estilo
>   nunca compra un defecto QA-visible.
> - **REVERT aplicado** (protocolo escrito en la nota de activación del CONTEXTO):
>   `DrawingLayoutHelpers.LocalPressureCost = 150 → 0`, comentario actualizado con la medida.
>   Sigue calibrable (`layout.local_pressure_cost` [0,400]); si se retoma, explorar valores <150
>   o activarla solo en familias no-Chapa vía `calibracion-perfiles.csv`.
> - **Corrida de CONFIRMACIÓN `20260722_072308`** (24/24, media 97,2): `--banco` → **exit 0,
>   24/24 iguales** y `Comparar-Corridas.ps1 -Referencia 20260720_113107` → **VEREDICTO:
>   IDENTICAS** — el revert reproduce exactamente el paquete B; el gate del Nivel 2 queda
>   cerrado y la referencia vigente SIGUE siendo `20260720_113107` (banco intacto, sin rehacer).
> - Detalle de P010 con presión local: los 6 cruces nacen de repartir texto en zonas que el
>   confort (OFF) ya no recoge — la hipótesis "presión local = sustituto del confort" queda
>   DESACREDITADA con medida para Chapa a valor 150.
> - La corrida `20260721_123217` del árbol (Tolva polvo 1000L, 22 planos, sin log/resumen) es de
>   otro proyecto lanzado desde Desktop por el usuario — no interviene en esta validación.
> - Niveles no ejecutables por diseño: 4 (auto-calibración, ~2-5 h, decisión de usuario — ver
>   APARTADOS A FUTURO nº4) y 5 (revisión visual del delineante).

> **═══ 2026-07-22 (67ª) — historial en 2 partes + Validation Framework v2 CABLEADO a datos reales (`--validacion`) ═══**
>
> Encargo del usuario en 3 partes: partir el historial, cablear el `ProfessionalReferenceBank` a
> la biblioteca, y revisar qué más quedaba por cablear.
>
> - **Historial partido**: HISTORIAL_TANDAS.md (4.840 líneas) → `HISTORIAL_TANDAS_1.md` (tandas
>   ≤50ª + secciones de referencia §1-§12, CONGELADO) y `HISTORIAL_TANDAS_2.md` (51ª+, aquí se
>   appendea). Corte en la 51ª = inicio de la era "delineante". Enlaces actualizados en CONTEXTO,
>   ARQUITECTURA, INVENTOR_BUGS y PLAN_CALIBRACION (0 referencias huérfanas).
> - **Banco 5 CABLEADO — `Core/Validation/ProfessionalReferenceLibraryAdapter.cs`** (nuevo,
>   dominio puro): corrida (`*.features.csv`) + `calibracion-referencias.csv` (227) → casos del
>   `ProfessionalReferenceBank`. Política de emparejamiento = la de la auto-calibración: nombre
>   exacto → `ReferenceLibrary.FindNearest` (distancia ≤0,75) → sin referencia razonable = Skip
>   (nunca puntúa contra una cualquiera). No reimplementa nada: emparejar es de
>   `ReferenceLibrary`, puntuar de `SimilarityEngine` vía el banco.
> - **Umbral MEDIDO, no inventado**: primera pasada con umbral provisional 200 → 5 "fails" que
>   eran el propio estado aceptado (costes de `20260722_072308` contra los 227: 22,4-311,0;
>   peores P100 311,0 · P006 256,5 · P015 240,7). `DefaultMaxCost = 320` = peor caso aceptado +
>   margen — el gate es "no alejarse del delineante más que lo ya aceptado"; acercarse a 0 es
>   trabajo del Nivel 4, no de este banco. Ajustable por corrida con `--umbral`.
> - **Lo demás que faltaba por cablear — hecho**: (a) Banco 4 Layout gana `RunOnVectors` —
>   mismas comprobaciones de umbral sobre los vectores que cada corrida ya emite = hojas REALES
>   sin Inventor; `LayoutThresholds.AcceptedReference` (máx 3 solapes = peor plano aceptado,
>   medido). (b) Banco 1 Regression, que solo existía como adaptador, ahora corre desde la CLI.
> - **Verbo nuevo `--validacion [carpeta] [--umbral X]`** (App, sin Inventor): dominio puro
>   (semillas) + Regression + Layout·hojas-reales + ProfessionalReference, informe global con
>   detalle de Fail/Skip y costes peor-primero; exit 0/1/2. Primera ejecución completa sobre
>   `20260722_072308`: **TODO OK — 87 pass, 0 fail, 1 skip** (el skip es densidad→detalle, que
>   sigue siendo del Layout — v2 Fase 5).
> - **Sigue gateado CON MOTIVO**: Banco 7 Calibration (sus `CalibrationMeasurement` baseline vs
>   candidato exigen DOS corridas con perfiles distintos; no hay fuente persistida de esas
>   parejas), Banco 2 pleno (Función/Zonas sin motor), CI/CD (§14, manual vía checklist §7).
>   Deuda visible: la biblioteca de los 227 no tiene las métricas nuevas 55ª-59ª hasta
>   `--referencias-crear` (~1 h Inventor); mientras, "solo en el resultado" no puntúa (sin coste
>   fantasma, regla del SimilarityEngine).
> - Tests: 4 casos nuevos en `ValidationFrameworkTests` (emparejamiento nombre/similitud, Skip
>   sin referencia, Fail sobre umbral, layout sobre vectores con Pass/Fail/Skip). Build 0/0 ·
>   suite 46 bloques verde · `--validacion` exit 0 sobre la corrida aceptada. Docs: plan_preubas
>   §3/§8, ARQUITECTURA §2.1/§3.7, CONTEXTO 67ª.

> **═══ 2026-07-22 (68ª) — BÚSQUEDA POR FAMILIA (`--por-familia`): la ampliación nº6 del plan de calibración, implementada ═══**
>
> Encargo: "implementalo" — tras explicar por qué no existía (doctrina medir-antes; la medida
> que lo justifica llegó en la 54ª: el óptimo global 1700/800 de Placa/Estructura daña a Chapa)
> y qué cambia que exista (cada familia adopta SU óptimo, no el compromiso que dominan las
> familias mayoritarias).
>
> - **`Core/Calibration/FamilyParameterSearch.cs`** (nuevo, dominio puro): una optimización POR
>   FAMILIA sobre el `ParameterOptimizer` existente (no reimplementa búsqueda). La clave del
>   coste: una generación con un punto dado produce los costes de TODAS las familias a la vez →
>   las generaciones se MEMOIZAN por punto canónico y se COMPARTEN entre búsquedas (el punto
>   inicial siempre; y todo solape de trayectoria). El coste real crece mucho menos que
>   familias×evaluaciones — sin necesidad de generación filtrada por familia (la capa Inventor
>   queda intacta). Familia ausente en un punto explorado → coste máximo (la búsqueda se aleja;
>   nunca se adopta). Familias a optimizar = las presentes en el punto inicial (vigentes).
> - **`AutoCalibrationMode`**: la medición de un punto se extrajo a un núcleo común
>   (`MeasurePoint` → media global + medias por familia); la ruta GLOBAL queda idéntica (mismo
>   comportamiento sin flag) y la rama `PerFamily` usa el motor nuevo y aprende con
>   `ProfileLearner.Learn(familia, SU punto, SU coste)` — mismo listón mantener-o-mejorar por
>   referencia de la 54ª. `--evaluaciones` pasa a ser presupuesto POR FAMILIA en este modo.
> - **CLI**: flag `--por-familia` de `--auto-calibrar` (Program.cs, ayuda incluida).
> - **Tests — `FamilyParameterSearchTests`** (suite 46→47 bloques): (1) dos familias con óptimos
>   opuestos (x=2 vs x=8 desde x=5) — cada una llega al SUYO exacto, el caso 54ª en miniatura;
>   (2) memoización: ningún punto se genera dos veces y generaciones < evaluaciones totales;
>   (3) familia que desaparece en parte del espacio converge a su borde sin romper ni adoptar
>   el punto donde no existe.
> - Build 0/0 · suite 47 verde. SIN corrida (dominio puro + orquestación; el modo global es
>   idéntico por construcción y el nuevo está apagado tras su flag). **Pendiente: primera
>   corrida real** — el comando A1 de PENDIENTES.md ya incluye `--por-familia` (tras A2,
>   regenerar biblioteca). Docs: PLAN_CALIBRACION (ampliación nº6 ✅ + tabla Fase 6),
>   PENDIENTES A1, ARQUITECTURA §2.5/§3.5, plan_preubas §3 (47 bloques), CONTEXTO 68ª.

> **═══ 2026-07-22 (69ª) — CI/CD implementado (§14 del v2, punto D8): Actions + CI.ps1 + hook pre-commit ═══**
>
> Encargo: "realiza el CI/CD y documentalo". Tres capas, cada una con su alcance honesto:
>
> - **`.github/workflows/ci.yml`** — GitHub Actions (el repo SÍ tiene remoto:
>   `Xkmarasa/3DDescomposer`): en cada push a main / PR / manual, build de `Core.Tests` (arrastra
>   Core) con **`-warnaserror`** (el 0/0 de la disciplina) + suite de 47 bloques en
>   `windows-latest`. SOLO el dominio: `Inventor.csproj` referencia el interop COM local
>   (`C:\Program Files\Autodesk\Inventor 2027\...`) — imposible en un runner; App/Desktop lo
>   arrastran. El push sigue siendo manual (disciplina), así que Actions corre cuando el usuario
>   decide publicar.
> - **`tools/CI.ps1`** — el pipeline LOCAL completo que el runner no puede dar: [0] build sln
>   `-warnaserror` → [1] suite → [3] `--banco` → [V] `--validacion`, sobre la corrida indicada o
>   la más reciente COMPLETA (con `Resumen_Corrida.csv`); `-SoloDominio` para el modo rápido.
>   GUARDIAS de la regla 50ª: aborta si Inventor o Desktop están abiertos (nunca pisar DLLs con
>   una corrida en marcha). **La guardia se estrenó en su primera ejecución**: bloqueó el humo
>   del propio CI porque el usuario tenía una corrida de Inventor en marcha — funciona.
> - **`tools/hooks/pre-commit`** (+ `tools/Instalar-Hooks.ps1` → `git config core.hooksPath
>   tools/hooks`) — CI rápido por commit: build del DOMINIO (Core.Tests; no toca las capas COM)
>   + suite, salida silenciada salvo fallo. `SKIP_CI=1` salta una vez; con Inventor abierto no
>   compila y el commit pasa CON AVISO (conservador con la 50ª). REVERT:
>   `git config --unset core.hooksPath`.
> - **⚠️ Validación PARCIAL a propósito** (corrida del usuario en marcha — orden explícita de no
>   ejecutar nada): la guardia de CI.ps1 está probada (bloqueó de verdad); el pipeline completo,
>   la instalación del hook y el primer run de Actions quedan pendientes de humo al terminar la
>   corrida. El hook NO se instaló aún — el commit de esta tanda no debía compilar nada.
> - Docs: plan_preubas §8 (fila CI/CD ✅ + deuda (c) resuelta), PENDIENTES D8, ARQUITECTURA §9,
>   CONTEXTO 69ª. Sin tocar src/ — cero riesgo sobre el generador.

> **═══ 2026-07-22 (70ª) — cablear lo pendiente (Fase 7 diagnóstico) + plan_ev.md ejecutado hasta el final (SIN corridas) ═══**
>
> Encargo: "cablea lo que falte, documentalo y pasa al plan_ev.md, ejecútalo hasta el final sin
> lanzar corridas". Corrida A2+A1 del usuario en marcha → **nada se compila ni se ejecuta**; el
> código nuevo queda SIN COMPILAR (precedente de retención 54ª), build+suite en el checklist
> post-corrida (PENDIENTES paso 0). Todo lo tocado es dominio puro o ADITIVO (Estadísticas del
> `.quality.txt`, score intacto → gate IDENTICAS por construcción, como los bridges 55ª-61ª).
>
> **(1) Cableado pendiente — `pla_sematica.md` Fase 7 (diagnóstico):**
> - Nuevo `QualityDiagnosisEngine.ApplyTo(report)` (Core) — mismo contrato que
>   `SemanticReportBridge` (solo Estadísticas `diagnostico_causa`+`diagnostico_causa_N`, no pisa
>   claves, score intacto). Invocado tras el Rescore FINAL en `PartDrawingBuilder` (tabla) y
>   `StructureDrawingBuilder` (cobertura de unión): ahí el QA ya terminó — era la única incógnita
>   que dejó la 62ª ("verificar el punto de QA-completo por builder"). `SheetMetalDrawingBuilder`
>   no persiste informe propio (chapa va por el flujo de pieza) → no necesita cableado.
> - `QualityDiagnosisEngineTests` gana 2 casos (solo-estadísticas/score-intacto; plano limpio no
>   escribe ni pisa claves).
>
> **(2) `plan_ev.md` ejecutado hasta el final** (11 fases, muy solapado con 55ª-68ª y pla_sematica):
> - **Fase 2 "Engineering Intent Engine" — ÚNICA con señal real nueva → IMPLEMENTADA**:
>   `Core/Rules/EngineeringIntentEngine.cs` (agregador PURO, no motor de conocimiento nuevo):
>   compone `ManufacturingGoal` (de `ProductSemanticEngine`), `CriticalDimensionCount`/
>   `HasInspectionGoal`/`HasAssemblyGoal` (clasificador semántico sobre las cotas conservadas),
>   `FunctionalGroupCount` (`SemanticRelationshipEngine`) y `PriorityMap` (roles). Cableado
>   ADITIVO en `PartDrawingBuilder` → estadística `intencion_documental`. Recortado CON MOTIVO:
>   `MainFunction` (sin feature recognition) y `HiddenInformation` (decisión de layout, GATED).
>   Tests: `EngineeringIntentEngineTests` (objetivo por tipo; inspección/críticas/grupos; pieza
>   sin señal = intención vacía).
> - **Resto de las 11 fases — mapeadas con honestidad** (tabla completa en la cabecera de
>   `plan_ev.md`): YA HECHAS bajo otro nombre (1 `ProductSemanticEngine`; 7 el optimizador de
>   presentación) + base existente (3 `PlaneProfileSelector`; 4 `ViewIntentPlanner`; 5
>   planners de cota; 10 `PlaneProfiles`+`DraftingStandards`); primer paso (6 = `DetailConfig`,
>   64ª); Fase 8 avanzada con el diagnóstico de arriba. **GATED con motivo** (cambian la salida
>   → corrida): 5 (unificar DimensionPlan), 6 (vaciar el layout), 9 (aprender decisiones —
>   `conocimiento.csv` sin meses de datos), 11 (bucle iterativo) y la ambición plena de 3/4/10.
> - **No se fabricó nada sin evidencia**: las capacidades sin señal (Función/Zonas de pieza,
>   claridad/narrativa como métrica) quedan explícitamente fuera, no como Pass falso.
>
> Tests nuevos: `EngineeringIntentEngineTests` (bloque 48) + 2 casos en
> `QualityDiagnosisEngineTests`. **SIN COMPILAR** (corrida en marcha) — build+suite (48 bloques)
> = paso 0 del checklist post-corrida. Docs: plan_ev (cabecera + Fases 2/8), pla_sematica (Fase 7
> ✔ CABLEADA + tabla), plan_preubas §3 (48 bloques), CONTEXTO 70ª, PENDIENTES paso 0.

> **═══ 2026-07-22 (71ª) — "terminar del todo 3,4,5,6,8,10,11" de plan_ev.md bajo NO-corridas: solo la Fase 8 era cerrable ═══**
>
> Encargo: "haz lo que puedas para terminar del todo los puntos 3,4,5,6,8,10,11". Reexaminada
> cada fase con la corrida A2+A1 en marcha (nada se compila/ejecuta) y la disciplina de siempre
> (no fabricar sin evidencia, no cambiar la generación sin corrida). **Veredicto honesto: solo
> la Fase 8 admitía avance seguro; el resto cambia la salida generada o necesita al delineante.**
>
> - **Fase 8 CERRADA al máximo posible sin delineante — QA documental ACTIVO**: `SemanticQualityRules`
>   (motor puro de la 61ª, hasta hoy GATED) CABLEADO en `PartDrawingBuilder` como aviso `sem-*`
>   **NO-GATING**: el motor puro se queda intacto (sigue emitiendo Error para su test / futuro
>   gating), pero el CABLEADO lo surfacea como Warning de categoría `sem-interfaz-oculta` —
>   visible, SIN penalizar el score (categoría no está en `CategoryPenalties`) y EXCLUIDO del
>   gating del banco. Para lo último, `QualityRunSummary` cuenta ahora `sem-` como no-gating
>   (junto a `pro-`, mismo `ProWarningCount`). **Corrida-safe por diseño**: no puede convertir una
>   corrida en regresión. Y por construcción del clasificador NUNCA dispara hoy (garantía de
>   `SemanticQualityRulesTests`) → la sección de warnings queda idéntica; solo se añade la
>   estadística `qa_semantico_avisos`. Resuelve el bloqueo histórico de la Fase 6 de pla_sematica
>   ("cablearlo cambia el score") — ahora NO lo cambia. Promover a Error gating = post-corrida.
> - **Fase 3** (varios documentos/proyecto): "qué documentos para esta PIEZA" daría casi siempre
>   "fabricación" (valor nulo); el contenido real es de nivel PROYECTO y exige señal "¿quién pide
>   el plano?" que no llega al generador. No se fabrica.
> - **Fases 4/5** (View/Dimension Planning dueños de la decisión): mover la decisión de
>   vistas/cotas del layout a un plan que el ejecutor consuma cambia lo que Inventor dibuja. El
>   paso "idéntico por construcción" (como `DetailConfig`, 64ª) es posible pero EXIGE build+test
>   para garantizar la identidad, imposible con la corrida en marcha → tanda con Inventor libre.
> - **Fase 6** (vaciar el layout): primer paso hecho (64ª); el resto reestructura el optimizador
>   calibrado (227) → corrida. (La parte de QA semántico de su enunciado sí se activó, arriba.)
> - **Fase 10** (perfil del delineante): 7 perfiles + `DraftingStandards` existen; que modulen
>   ViewPlan/DimensionPlan depende de que 4/5 sean reales (gated).
> - **Fase 11** (bucle iterativo): `EnableQaActionLoop` existe pero OFF; encenderlo cambia la
>   salida → corrida.
> - Tests: +1 caso en `QualityRunSummaryTests` (`sem-` cuenta como no-gating). Sin bloque nuevo
>   (48 bloques). **SIN COMPILAR** (corrida en marcha) — build+suite = paso 0 del checklist.
>   Cambios en `QualityRunSummary` (Core), `PartDrawingBuilder` (Inventor). Docs: plan_ev
>   (cabecera 2ª pasada + Fase 8), pla_sematica (Fase 6 ◐ + tabla), CONTEXTO 71ª, PENDIENTES.
> - **Honestidad**: "terminar del todo" 3/4/5/6/10/11 NO es posible sin corrida/delineante;
>   forzarlo sería fabricar estructura sin consumidor o cambiar la generación a ciegas. No se hizo.

> **═══ 2026-07-22 (72ª) — "implementar TODO lo gated, yo me fío" + revisión de plan_calidad.md ═══**
>
> Encargo: "todo lo gated implementalo, sin necesidad de corrida, yo me fío; al terminar pasa a
> plan_calidad.md y revisa lo que falte por cablear o implementar aunque esté gated". El usuario
> toma la propiedad del riesgo. Dos hechos físicos que "me fío" NO cambia, dichos por delante:
> (a) NO puedo compilar (recompilar mata la corrida A2+A1 → SIN COMPILAR, paso 0 del checklist);
> (b) lo que no tiene señal no se implementa sin inventar basura. Hecho lo que tiene camino real:
>
> - **plan_ev Fase 3 → `Core/Rules/DocumentSetEngine.cs`** (nuevo, puro, testeado): recomienda
>   documento primario por tipo (Part/SheetMetal/Assembly) + **Inspección si hay cotas toleradas**
>   (única recomendación extra con señal). Surface aditivo `documentos_recomendados` en
>   `PartDrawingBuilder`. Documentos por PROPÓSITO (Montaje/Comercial/Instalación) siguen sin
>   señal (Drawing Purpose Analyzer, v4 F1) — no fabricados.
> - **pla_sematica Fase 6 → QA semántico PROMOVIDO a Error GATING**: la 71ª lo activó como aviso
>   `sem-*` no-gating; con la autorización, sus hallazgos entran ahora como ERRORES REALES
>   (`qualityReport.Issues.Add(issue)` en `PartDrawingBuilder`) — el banco los cuenta en
>   ErrorCount, una interfaz funcional oculta ES un defecto gating. Nunca dispara hoy (garantía
>   del clasificador, test) → ErrorCount idéntico, banco intacto; red de seguridad viva. Lo único
>   aún gated: el PESO de penalización de SCORE (meter la categoría en `CategoryPenalties`) exige
>   medir contra el delineante. El parser `sem-*` no-gating (71ª) queda para futuros avisos.
> - **Lo demás gated NO es código que falte — es activación o fabricación** (documentado, no
>   ejecutado a ciegas):
>   1. **7 KNOBS de comportamiento YA implementados, OFF** (`LocalPressureCost`,
>      `EnableGlobalViewAssignment`, `EnableQaActionLoop`, `EnableSaturationDetailTrigger`,
>      `EnableHeatMapFreeRegions`, `EnableComfortDepth`, `EnableSemanticLayoutPriority`): activar
>      = CALIBRACIÓN con corrida, no código. **A ciegas ya regresó P010 en la 66ª**; encender
>      varios rompe la bisección. Inventario + cómo activar cada uno: PENDIENTES §KNOBS. NO se
>      flipó ninguno (sería repetir el error medido de la 66ª — "me fío" = confían en mi juicio,
>      y el juicio, con la medida de la 66ª, es que se activan de a uno midiendo).
>   2. **Reasignación dueño-de-decisión (Fases 4/5/6-layout)**: `ViewPlan`/`DimensionPlan`
>      idéntico-por-construcción es escribible pero exige build+test para garantizar identidad —
>      un refactor del pipeline COM que no puedo compilar sembraría un `.quality.txt` roto
>      indetectable. Es "sin compilador", no "sin corrida" → tanda con Inventor libre.
>   3. **Sin señal (no fabricable)**: Función/Zonas, claridad/narrativa, valores de calibración,
>      documentos por propósito.
> - **`plan_calidad.md` REVISADO** (encargo 2): anexo con veredicto — **sin deuda de cableado ni
>   de código**. Sus 10 fases están hechas (F1/F2/F3/F5/F6/F8/F9) o son knobs OFF (F4/F7/F10 =
>   `EnableSaturationDetailTrigger`/`EnableQaActionLoop`/`EnableHeatMapFreeRegions`); su frontera
>   es la calibración (pesos del heatmap, corrida), no la implementación.
> - Tests: `DocumentSetEngineTests` (bloque 49). **SIN COMPILAR** — build+suite (49 bloques) =
>   paso 0 del checklist. Cambios: `DocumentSetEngine` (Core nuevo), `PartDrawingBuilder`
>   (Inventor). Docs: plan_ev (3ª pasada + Fase 3), pla_sematica (Fase 6 ✅ + tabla), plan_calidad
>   (anexo de revisión), PENDIENTES §KNOBS, plan_preubas §3 (49), CONTEXTO 72ª.

> **═══ 2026-07-22 (73ª) — DRAWING PURPOSE ANALYZER activado por regla del usuario (.ipt→Comercial, .iam→Montaje) ═══**
>
> Encargo: "activa el drawing purpose analyzer para que los .ipt sean tratados como comerciales y
> los .iam como montaje". Esto DESGATEA la v4 F1 (que estaba bloqueada por falta de la señal
> "¿quién pide el plano?"): el usuario aporta la señal como REGLA EXPLÍCITA por extensión.
>
> - **`Core/Rules/DrawingPurposeAnalyzer.cs`** (nuevo, puro): `Resolve(filePath, fallback)` →
>   `.ipt`→`Commercial`, `.iam`→`Mounting`, resto/apagado→fallback. `Enabled=true` (REVERT false).
> - **Cableado en `DrawingCreator`** en los 3 puntos donde se elige perfil: `CreatePartDrawing`
>   (fallback Part), `CreateStructureDimensionedDrawing` (fallback Structure),
>   `CreateProfessionalAssemblyDrawing` (fallback Assembly). El plano de CONJUNTO de globos
>   (`CreateAssemblyOverviewDrawing`) NO se toca: es flujo de globos/BOM, no de cotas por perfil.
> - **⚠️ CONSECUENCIA GRANDE y AVISADA**: `CommercialProfile.AllowCategory` = false para TODO →
>   **las piezas `.ipt` salen SIN NINGUNA COTA** (presentación pura); los `.iam` pasan al perfil
>   Montaje (posiciones, globos+BOM, sin cotas de fabricación). Cambia la salida de TODOS los
>   planos. **El `--banco` REGRESARÁ masivamente vs `20260720_113107`** — es INTENCIONAL (no un
>   bug): si se adopta como estándar, rehacer el banco (`--banco-crear`) sobre una corrida nueva;
>   si no, `DrawingPurposeAnalyzer.Enabled=false`. Se avisó al usuario antes de implementar.
> - Tests: `DrawingPurposeAnalyzerTests` (bloque 50): .ipt→Comercial, .iam→Montaje, insensible a
>   mayúsculas, extensión desconocida→fallback, apagado→fallback. **SIN COMPILAR** (corrida A2+A1
>   en marcha) — build+suite (50 bloques) = paso 0 del checklist; y el `--banco` de la próxima
>   corrida saldrá exit 1 A PROPÓSITO (decidir entonces: rehacer banco o revertir).
> - Docs: plan_ev (Fase 3 + tabla), CONTEXTO 73ª (+ apartado futuro 14 desgateado), plan_preubas
>   §3 (50 bloques). Cambios: `DrawingPurposeAnalyzer` (Core nuevo), `DrawingCreator` (Inventor).

> **═══ 2026-07-22 (74ª) — semántica de los perfiles corregida: comercial=FABRICACIÓN, montaje=MONTAJE ═══**
>
> Encargo: "el comercial es con las cotas de fabricación, el de montaje con las cotas de montaje".
> La 73ª había tomado el `CommercialProfile` legado ("presentación SIN cotas") — el usuario aclara
> que en SU proyecto el comercial lleva cotas de fabricación. Redefinidos dos perfiles en
> `Core/Rules/PlaneProfiles.cs` espejando perfiles que YA funcionan (mínimo riesgo):
>
> - **`CommercialProfile` → idéntico a `ManufacturingProfile`**: QA `ForPart`, `FilterBySemantics`,
>   contexto Part (default), AllowCategory de fabricación (default). Antes: `AllowCategory=false`
>   (0 cotas), QA de estructura, contexto Commercial. **Consecuencia**: `.ipt`→Comercial produce
>   EXACTAMENTE la misma salida que el plano de pieza de fabricación → **las piezas NO regresan**
>   (corrige el aviso de la 73ª). El comercial es, funcionalmente, el plano de fabricación con
>   otro nombre (definición del usuario).
> - **`MountingProfile` → contexto `Structure`** (antes `Mounting`): un plano de montaje acota por
>   POSICIÓN entre componentes igual que una estructura. Bajo contexto Mounting, las cotas de
>   posición LINEALES se clasificaban Manufacturing (regla por defecto) y el filtro las
>   descartaba → el montaje salía casi vacío. Bajo contexto Structure toda cota no-referencia es
>   Structure (montaje) y sobrevive. AllowCategory/balloons/detalles sin cambio.
> - **Impacto de salida**: SOLO los `.iam` cambian (perfil Montaje vs Structure/ProfessionalAssembly:
>   ganan globos+BOM, el conjunto pierde la sección A-A). Las piezas `.ipt` quedan idénticas. El
>   `--banco` de la próxima corrida regresará SOLO por los `.iam` — decidir adoptar (`--banco-crear`)
>   o revertir el analyzer.
> - `ExpertProfilesTests` actualizado: comercial ahora conserva las mismas cotas que Manufacturing
>   (fabricación); montaje conserva las de posición (todas menos referencia). Sin bloque nuevo
>   (50 bloques). **SIN COMPILAR** (corrida A2+A1 en marcha) — build+suite = paso 0 del checklist.
> - Docs: plan_ev (Fase 3), CONTEXTO 74ª, PENDIENTES (checklist). Cambios: `PlaneProfiles.cs`
>   (Core), `ExpertProfilesTests.cs`.

> **═══ 2026-07-22 (75ª) — plan_evolucion3.md (delineante virtual) al máximo sin corrida: F9 (motor de consenso) ═══**
>
> Encargo (2ª parte): "pasa a plan_evolucion3.md hasta completarlo lo máximo posible dejando en
> pendientes lo que no puedas". v3 es el plan-VISIÓN más aspiracional (F1/F5/F8 ya en v1, 58ª).
> Verificado fase por fase: **el resto está gated por MATERIA PRIMA que no existe, no por código
> que falte** — y eso "confío en ti" no lo crea. Lo único con código real construible hoy:
>
> - **F9 "Calidad basada en expertos" → `Core/Calibration/MultiReferenceConsensus.cs`** (nuevo,
>   puro, testeado): agrega el coste de similitud de un plano contra VARIAS bibliotecas de
>   delineante y resume el acuerdo (`ExpertConsensus`: media/mejor/peor/spread/nº expertos).
>   Compone `ReferenceLibrary.FindNearest` + `SimilarityEngine`, no reimplementa. **La PIEZA DE
>   CÓDIGO de F9 queda cerrada.** GATED sigue la MATERIA PRIMA: hoy solo hay UNA biblioteca
>   (`calibracion-referencias.csv`) → el consenso se reduce a su coste (spread 0); el valor
>   aparece con una SEGUNDA fuente (otro delineante = sesión humana, no código). La bitácora del
>   propio plan ya lo anticipaba ("la estructura lo soporta; falta la 2ª fuente").
> - **El resto de v3 SIGUE GATED por materia prima** (revalidado, no fabricado): F2/F4/F10 (meses
>   de `conocimiento.csv` — nació con días), F3 (estrategias de F2), F5-pleno (idem), F6 (medida
>   de que CD/NM se quedan cortos), F7/F12 (decisión de IA del usuario), F11 (proyectos de
>   tuberías/instalaciones). Implementar cualquiera hoy = cascarón vacío, prohibido por disciplina.
> - Tests: `MultiReferenceConsensusTests` (bloque 51): 1 experto→spread 0; varios→media/dispersión;
>   sin comparable→consenso vacío. **SIN COMPILAR** (corrida A2+A1 en marcha) — build+suite (51
>   bloques) = paso 0 del checklist. Docs: plan_evolucion3 (bitácora 75ª), CONTEXTO 75ª,
>   plan_preubas §3 (51). Cambios: `MultiReferenceConsensus` (Core nuevo).
> - **Honestidad**: "completar v3" tiene techo real HOY = la pieza de código de F9. El resto no es
>   "sin corrida", es "sin los datos / el 2º delineante / la decisión estratégica" — tiempo o usuario.

> **═══ 2026-07-22 (76ª) — `.iam` doble plano (confirmado) + revisión de plan_evolucion4.md (F8 motor de BOM) ═══**
>
> Encargo: (1) el `.iam` debe generar un plano con cotas de montaje Y otro de globos; (2)
> actualizar docs con lo pendiente; (3) revisar plan_evolucion4.
>
> - **(1) `.iam` doble plano — YA FUNCIONA, sin cambio**: verificado en código y sobre una corrida
>   real (`output/20260722_072308`). Cada estructura `.iam` genera `_Acotado.idw` (cotas de MONTAJE,
>   perfil Mounting tras la 74ª) **y** `_Despiece.idw` (GLOBOS + tabla de piezas,
>   `CreateStructureOverviewDrawing`); el conjunto raíz genera `_Conjunto.idw` (globos de
>   subconjuntos). El Drawing Purpose Analyzer (73ª) solo cambió el perfil del ACOTADO — no toca el
>   Despiece, que sigue poniendo los globos. Son dos planos distintos (Acotado = cotas sin globos;
>   Despiece = globos sin cotas). No había nada que implementar; se documentó.
> - **(3) plan_evolucion4 revisado — F1 y F12 ya avanzadas, F8 implementada**:
>   - **F1 (tipos de plano)**: el "Drawing Purpose Analyzer" que la 59ª dejaba pendiente ya existe
>     (73ª). Avanzada.
>   - **F12 (consenso de expertos)**: `MultiReferenceConsensus` da el Consensus Score (75ª); falta
>     la 2ª fuente de delineante (materia prima), no código.
>   - **F8 (motor inteligente de BOM) → `Core/Rules/BomPlanner.cs`** (nuevo, puro, testeado):
>     clasifica cada componente fabricación/comercial (`ComponentType`) y ORDENA con la convención
>     del delineante (fabricación por referencia, comerciales agrupados al final). Es la LÓGICA de
>     la BOM; cablearla a la tabla nativa del despiece (hoy sin este orden) es el siguiente paso en
>     la capa COM (necesita compilar). Test `BomPlannerTests` (clasifica/agrupa, orden determinista,
>     recuentos).
>   - **Resto de v4 GATED por materia prima** (no código): F2 (función del componente — vocabulario
>     del delineante), F3 (tras F2), F5-F7 finos (factores funcionales/geometría que no llega),
>     F10 (calibración), F11 (métricas de claridad — delineante), F13 pleno/F14/F15 (datos+usuario).
>     F4/F9 ya cubiertos en esencia (categorías semánticas + AllowCategory; motor de normas).
> - Tests: `BomPlannerTests` (bloque 52). **SIN COMPILAR** (corrida A2+A1 en marcha) — build+suite
>   (52 bloques) = paso 0 del checklist. Docs: plan_evolucion4 (bitácora 76ª), CONTEXTO 76ª,
>   plan_preubas §3 (52). Cambios: `BomPlanner` (Core nuevo).

> **═══ 2026-07-22 (77ª) — "¿no se puede implementar lo gated?": F2 v1 (función del componente) SÍ, con el vocabulario del plan ═══**
>
> El usuario preguntó si lo gated no se puede implementar. Respuesta honesta: una PARTE sí — y la
> F2 de v4 es el ejemplo. Su vocabulario lo da el PROPIO plan (Escalera→acceso, Barandilla→
> seguridad, Polipasto→elevación, Placa→interfaz, Tornillería→comercial) y el NOMBRE del
> componente es señal real → no es fabricar.
>
> - **F2 v1 → `Core/Rules/ComponentFunctionEngine.cs`** (nuevo, puro, testeado): `ComponentFunction`
>   (Acceso/Seguridad/Elevacion/InterfazMontaje/Comercial/Estructura/Unknown) por palabra clave
>   del nombre (vocabulario del plan, en `Keywords`, EDITABLE) + `ComponentType` (comercial/
>   normalizado por tipo; perfil/weldment→estructura). Sin palabra clave conocida → Unknown (NO
>   inventa). Test `ComponentFunctionEngineTests`.
> - **El desglose honesto de lo gated** (dado al usuario): (a) IMPLEMENTABLE ya = motores con
>   señal existente o vocabulario que el plan/usuario da (F2 hecha; quedaría cablear engines a la
>   generación = uncompiled + tu riesgo); (b) ENABLE + corrida = los 7 knobs OFF (uno por corrida
>   para bisecar); (c) IMPOSIBLE sin ENTRADA que no existe = función por GEOMETRÍA (sin feature
>   recognition), NÚMEROS de claridad/penalización/calibración (solo una medida contra el
>   delineante los fija — inventarlos degrada, 66ª), aprendizaje (meses de `conocimiento.csv`),
>   consenso real (2ª fuente), IA/gemelo (decisión estratégica del usuario).
> - Tests: `ComponentFunctionEngineTests` (bloque 53). **SIN COMPILAR** (corrida A2+A1 en marcha)
>   — build+suite (53 bloques) = paso 0 del checklist. Docs: plan_evolucion4 (bitácora 77ª),
>   CONTEXTO 77ª, plan_preubas §3 (53). Cambios: `ComponentFunctionEngine` (Core nuevo).

> **═══ 2026-07-22 (78ª) — "implementa lo que se pueda, documenta lo que no": cableado seguro + roadmap consolidado ═══**
>
> - **CABLEADO SEGURO (log, no cambia el plano)**: `BomPlanner` + `ComponentFunctionEngine` — hasta
>   ahora testeados pero sin uso — pasan a estar VIVOS en `DrawingCreator.CreateBalloonedAssemblyDrawing`
>   (el despiece/conjunto): vuelca al log la BOM PLANIFICADA (fabricación primero, comerciales al
>   final) y la función deducida de cada componente. Aditivo puro (log + cálculo de dominio), no
>   toca la tabla nativa ni la geometría → seguro sin corrida. Es la semilla del "informe de
>   decisiones" (v3 F8/v4 F13).
> - **ROADMAP CONSOLIDADO — `PENDIENTES.md §🗺️`**: TODO lo pendiente de todos los planes en 3
>   cajones honestos: 🟢 **código** (los motores con SEÑAL están TODOS hechos, 70ª-77ª; lo que
>   queda de implementable es cablearlos a la GENERACIÓN — cambia la salida → necesita compilar,
>   imposible con la corrida en marcha: BomPlanner→tabla nativa, ViewPlan/DimensionPlan dueños de
>   decisión, peso de score del QA semántico); 🟡 **activar knobs** (7 OFF; una corrida de medida
>   por knob); 🔴 **imposible por falta de ENTRADA** (feature recognition inexistente, números de
>   claridad/penalización/calibración, meses de `conocimiento.csv`, 2ª fuente de delineante,
>   decisiones de IA del usuario, sesión con el delineante, dominios nuevos).
> - **Conclusión honesta**: no queda motor con señal por escribir. "Implementar más" = cablear a
>   la generación (necesita compilar) o activar knobs (necesita corrida). Lo 🔴 no es
>   conservadurismo: es que no hay entrada de la que calcular. **SIN COMPILAR** (53 bloques, sin
>   bloque nuevo — solo cableado de log). Docs: PENDIENTES §🗺️, CONTEXTO 78ª. Cambios:
>   `DrawingCreator.cs` (Inventor, log aditivo).

> **═══ 2026-07-22 (79ª) — ⚡ KNOBS DE COMPORTAMIENTO ACTIVADOS por orden del usuario ═══**
>
> Encargo: "deja los knobs activados". El usuario asume el riesgo; aviso de ingeniería dado antes
> (con los 6 a la vez no habrá bisección; varios ya regresaron P010 por separado en la 66ª).
> Activados:
> - `DrawingLayoutHelpers`: `EnableComfortDepth` false→**true**, `EnableQaActionLoop` false→**true**,
>   `EnableHeatMapFreeRegions` false→**true**, `LocalPressureCost` 0→**60** (bajo a propósito: 150
>   regresó P010 en la 66ª).
> - `PartDimensionPipeline`: `EnableGlobalViewAssignment` false→**true**,
>   `EnableSaturationDetailTrigger` false→**true**.
> - `EnableSemanticLayoutPriority` ya estaba en true (sin cambio; su "otra" posición es false =
>   estilo delineante).
> - Cada línea lleva marca inline `⚡79ª ACTIVADO (usuario); REVERT: <valor>`.
> - **⚠️ Consecuencia**: la próxima corrida NO será idéntica a `20260720_113107` y el `--banco`
>   REGRESARÁ casi seguro. Como van los 6 juntos, si regresa hay que apagarlos UNO A UNO (REVERT)
>   para localizar el culpable — o `--banco-crear` si el resultado gusta pese al score.
> - Docs: PENDIENTES §KNOBS + Cajón 2, ARQUITECTURA §7.2 (vigentes + aviso), CONTEXTO 79ª. **SIN
>   COMPILAR** (corrida A2+A1 en marcha) — build+suite + `--banco` = paso 0 del checklist, y esta
>   vez el `--banco` sale exit 1 A PROPÓSITO (decidir: revertir o adoptar). Cambios:
>   `DrawingLayoutHelpers.cs`, `PartDimensionPipeline.cs`.

> **═══ 2026-07-22 (80ª) — "termina los ◐ que no sean compilación ni corrida": F13 v1 (informe de decisiones) ═══**
>
> Encargo: cerrar los ◐ (amarillos) cuyo bloqueo NO sea compilación ni resultados de corrida.
> Revisados todos los ◐ de v3/v4 — el ÚNICO con trabajo puro-Core construible-y-surfaceable HOY
> sin cambiar la salida generada es la **F13 (Explicabilidad completa)** = plan_evolucion3 F8:
>
> - **`Core/Quality/DecisionReportEngine.cs`** (nuevo, puro, testeado): CONSOLIDA las razones de
>   decisión que ya se calculaban pero viajaban DISPERSAS en las Estadísticas (plan documental,
>   documentos recomendados, intención, diagnóstico, recomendaciones/acciones) en una sola clave
>   `informe_decisiones`, en orden de lectura. No recalcula ni fabrica. Cableado ADITIVO en
>   `PartDrawingBuilder` (tras el diagnóstico, cuando todas las razones ya están). Test
>   `DecisionReportEngineTests` (consolida en orden; agrega recomendaciones/acciones; sin razones
>   → vacío).
> - **Por qué el resto de ◐ NO se cierra — y es EXACTAMENTE lo que el usuario dijo dejar**: F5/F7
>   (factores de sección/globo) y F6 (prioridad de detalle) exigen GEOMETRÍA de hoja / reescritura
>   del pipeline = COMPILACIÓN; F8 (reordenar la tabla nativa) = COMPILACIÓN (COM); F2 geométrica /
>   F10 / F11 / F12 (2ª fuente) / F14 = ROJO (falta la ENTRADA: feature recognition, calibración,
>   delineante, datos). Ningún ◐ restante es "conservadurismo": todos caen en las dos categorías
>   que el usuario excluyó (compilación o corrida) o en rojo.
> - Tests: `DecisionReportEngineTests` (bloque 54). **SIN COMPILAR** (corrida A2+A1 en marcha) —
>   build+suite (54 bloques) = paso 0 del checklist. Docs: plan_evolucion4 (80ª), plan_evolucion3
>   (F8 v1), CONTEXTO 80ª, plan_preubas §3 (54). Cambios: `DecisionReportEngine` (Core nuevo),
>   `PartDrawingBuilder` (Inventor, aditivo).

> **═══ 2026-07-22 (81ª) — plan_ev__automatic.md (Decision Mining / Assembly Grammar): F1 Product Graph, el resto a pendiente ═══**
>
> Encargo: pasar a plan_ev__automatic.md, implementar lo construible ahora (si falta código,
> crearlo), trasladar el resto a pendiente. Es el plan MÁS aspiracional del proyecto: aprender el
> criterio documental del delineante por *decision mining* sobre un *assembly graph*. Verificado
> fase por fase: **el 95% depende de ENTRADA inexistente** (feature recognition + análisis de los
> planos manuales por COM + volumen de datos). Solo la BASE es código puro construible:
>
> - **F1 → `Core/Rules/ProductGraphEngine.cs`** (nuevo, puro, testeado): Product Graph con NODOS =
>   componentes (tipo + función vía `ComponentFunctionEngine`) y ARISTAS de SEÑAL REAL —
>   **repetición** (`ProductRelationshipEngine`/`PartGroupingEngine`) y **contacto**
>   (`ContactDetector`, cajas 3D de `InventorComponentInfo`). Compone motores existentes, no
>   reimplementa ni inventa. Test `ProductGraphEngineTests` (nodo con función; arista de contacto
>   entre cajas adyacentes; arista de repetición entre firmas iguales).
> - **Trasladado a PENDIENTE en el anexo del plan** (todo rojo, no código): F1 geométrica (coaxial/
>   paralelo/perpendicular/simetría = FEATURE RECOGNITION inexistente), F2 Assembly Grammar / F3
>   mining de subgrafos / F12 generalización (grafo rico + volumen), F4/F8/F9 mining del criterio
>   del delineante desde sus .idw MANUALES (COM/corrida), F5/F10 Knowledge Base de patrones
>   (datos acumulados), F6/F7 cotas/ángulos de montaje (parcial en `PatternAdvisor`; el mining por
>   patrón de grafo exige F1-F3), F11 probabilístico (sale del mining).
> - **Conclusión**: de 12 fases, solo la BASE F1 (aristas de señal real) es puro construible hoy —
>   hecha. El resto es feature recognition, análisis de planos manuales (COM) o volumen de datos.
>   Ninguna es conservadurismo. Tests: `ProductGraphEngineTests` (bloque 55). **SIN COMPILAR**
>   (corrida A2+A1 en marcha) — build+suite (55 bloques) = paso 0 del checklist. Docs:
>   plan_ev__automatic (anexo de ejecución nuevo), CONTEXTO 81ª, plan_preubas §3 (55). Cambios:
>   `ProductGraphEngine` (Core nuevo).

> **═══ 2026-07-22 (82ª) — FEATURE RECOGNITION: la capa pura del subsistema, implementada (FeatureRecognition.md) ═══**
>
> Encargo: el usuario pidió "realiza el feature recognition" y aportó el DISEÑO completo
> (`FeatureRecognition.md`, documento nuevo) con la orden de seguirlo hasta el final. El diseño
> es exactamente el correcto para este proyecto: DOMINIO PURO sobre un modelo neutral (`Body3D`),
> con el COM confinado a un adaptador. Eso convierte el "rojo" histórico (feature recognition
> inexistente) en implementable EN SU CAPA PURA — hecha entera:
>
> - **`Core/Geometry3D/`**: `Vec3` (dot/cross/paralelo/perpendicular/distancia a recta) y
>   `Body3D`/`Face3D`/`Edge3D` — el modelo neutral. `Face3D` lleva la señal que el LECTOR decide
>   desde topología real (IsInternal/IsThrough/Tags como "rosca") — los motores nunca la inventan.
> - **`Core/Features/HoleRecognitionEngine`** (paso 2): cara cilíndrica interna → `HoleFeature`
>   (Ø, profundidad, pasante/ciego/roscado, posición, eje).
> - **`Core/GeometryRelations/GeometricRelationEngine`** (paso 3): paralelo/perpendicular entre
>   planos (normales), coaxial entre cilindros (ejes paralelos + misma recta). Simetría/
>   concentricidad fina: ampliación con más señal del lector, no se aproximan flojas.
> - **`Core/Features/PatternRecognitionEngine`** (paso 5): agujeros del mismo Ø → patrón LINEAL
>   (colineales, paso uniforme) o CIRCULAR (equidistantes del centroide); mínimo 3.
> - **`Core/Features/FunctionalSurfaceRecognitionEngine`**: plano grande → APOYO; con ≥2 taladros
>   perpendiculares → cara de MONTAJE. "Sellado" exige señal de juntas — no se fabrica.
> - **`Core/Rules/FeatureSemanticBridge`** (paso 4): features → `FeatureSignal` (recuentos +
>   resumen; críticos = roscados + caras de montaje) y patrones → `DocumentationRecommendation`
>   ("Agrupar patrón de taladros", confianza 1,0). `EngineeringIntent` gana `CriticalFeatureCount`
>   (param opcional, 0 = comportamiento previo intacto). `ProductGraph.WithEdges` + arista
>   `Geometric` (paso 6, gancho para cuando haya bodies reales).
> - **PENDIENTE con motivo**: `InventorFeatureReader` (adaptador COM SurfaceBody→Body3D — necesita
>   compilar contra la API + corrida; hasta entonces los motores ven cuerpos sintéticos); paso 7
>   (el planner DECIDE con esta señal — cambia la salida → corrida); Pocket/Boss/Chamfer/Fillet
>   (puros, no escritos aún — ampliación natural con la misma disciplina).
> - Tests: `FeatureRecognitionTests` (bloque 56; 6 casos con cuerpos sintéticos: agujeros con
>   tipo, relaciones, patrones lineal+circular, caras funcionales, puente+intención, grafo).
>   **SIN COMPILAR** (corrida A2+A1 en marcha) — build+suite (56 bloques) = paso 0 del checklist.
>   Docs: FeatureRecognition.md (nuevo, con anexo de estado), CONTEXTO 82ª, plan_preubas §3 (56).
>   Cambios: 6 ficheros Core nuevos + `EngineeringIntentEngine`/`ProductGraphEngine` ampliados.
>
> **═══ 2026-07-22 (83ª) — FEATURE RECOGNITION TERMINADO Y CABLEADO: adaptador COM + grafo geométrico ═══**
>
> Encargo del usuario: "termina el plan FeatureRecognition.md SIN COMPILAR en toda la sesión (tengo
> una corrida en marcha y no quiero que pare), conecta todo el sistema, y revisa qué parte de
> plan_ev__automatic.md puedes adelantar gracias a la terminación de feature recognition". Antes de
> tocar nada, revisado contexto+historial+PENDIENTES (orden explícita del usuario a mitad de turno).
> Cerrado el ÚNICO punto ROJO de la 82ª (el adaptador COM) — el subsistema queda completo de punta a
> punta:
>
> - **`Inventor/InventorFeatureReader.cs`** (adaptador COM, paso 1 del roadmap): traduce
>   `SurfaceBody→Body3D` neutral. Caras PLANAS (`Plane.Normal`+`RootPoint`+`Evaluator.Area`) y
>   CILÍNDRICAS (`Cylinder.AxisVector`+`BasePoint`+`Radius`; extensión = área/(2π·r)). INTERNO
>   (agujero = material fuera) por la NORMAL de la cara vía `SurfaceEvaluator.GetNormalAtPoint`
>   (respaldo: bore = cilindro pequeño frente al lado menor del cuerpo). PASANTE = extensión axial ≥
>   0,85·grosor del cuerpo a lo largo del eje (bbox acumulado sin COM extra). Una pasada por cuerpo,
>   cada valor a un local, TODO blindado (fallo→null). **Firmas COM confirmadas por REFLEXIÓN sobre
>   el interop** (`Autodesk.Inventor.Interop.dll`), técnica de INVENTOR_BUGS que NO abre Inventor →
>   no interfiere con la corrida en marcha. Patrón `occ.SurfaceBodies→body.Faces→face.SurfaceType`
>   ya validado en el miniproyecto ViewDiag.
> - **`Core/Rules/FeatureGraphBridge.cs`** (puro, testeado, paso 6 / plan_ev F1): dos componentes
>   forman una arista `ProductRelationKind.Geometric` de MONTAJE si comparten un par de taladros
>   COAXIALES (mismo eje+recta, Ø comparable) — la coaxialidad del `GeometricRelationEngine` llevada
>   ENTRE cuerpos. Coaxial solo sería laxo; el filtro de Ø lo ancla a fijaciones reales. Roscado+
>   pasante (Ø distinto) queda como ampliación documentada.
> - **CABLEADO (conectar el sistema)**: (a) `PartDrawingBuilder` — tras abrir el modelo lee el
>   `Body3D`, reconoce agujeros→patrones→caras funcionales, y la `FeatureSignal` alimenta
>   `EngineeringIntent.Infer(features:…)` (CriticalFeatureCount = roscados+montaje), las
>   recomendaciones de patrón se unen al plan documental (`WithRecommendations`), y se añade la
>   Estadística `features_3d`. (b) `DrawingCreator` (despiece) — `LogGeometricProductGraph`
>   construye el Product Graph (81ª) y lo enriquece con las aristas geométricas de cada ocurrencia
>   (bodies en coordenadas de ensamblaje) vía `FeatureGraphBridge`, volcado al log de
>   explicabilidad. Ambos apagables con el interruptor maestro `InventorFeatureReader.Enabled`
>   (REVERT=false → comportamiento EXACTO previo).
> - **plan_ev__automatic F1 ADELANTADA**: su grafo pasa de repetición+contacto (81ª) a llevar
>   UNIONES geométricas reales — la materia prima de F2 (Assembly Grammar) / F3 (frequent subgraph
>   mining). El bloqueo restante de F2/F3 es VOLUMEN de proyectos, ya no el subsistema de
>   reconocimiento (que ahora existe y da señal real). Anexos de FeatureRecognition.md y
>   plan_ev__automatic.md actualizados en consecuencia.
> - Todo ADITIVO: Estadísticas + log + aristas de grafo; geometría y score INTACTOS → `--banco`
>   IDENTICAS por construcción (solo cambia el TEXTO de `intencion_documental`/`features_3d` en
>   piezas con features reconocidos). Tests: +1 caso `FeatureGraphBridge` en `FeatureRecognitionTests`
>   (sigue 56 bloques: el caso va DENTRO de `FeatureRecognitionTests`). **✅ COMPILADO al terminar la
>   corrida del usuario**: solución entera 0/0 (los 5 proyectos, incluida la capa Inventor con las
>   llamadas COM del evaluador) + suite 56 verde (exit 0). Queda solo VALIDAR la semántica
>   de runtime del `SurfaceEvaluator` en la 1ª corrida real = pasos 0 del checklist de PENDIENTES.
>   Cambios: 2 ficheros nuevos (`InventorFeatureReader`, `FeatureGraphBridge`) + `PartDrawingBuilder`/
>   `DrawingCreator` cableados + 1 test + 5 .md (FeatureRecognition, plan_ev__automatic, CONTEXTO,
>   HISTORIAL, PENDIENTES).
>
> **═══ 2026-07-22 (84ª) — VALIDACIÓN EN CORRIDA (feature recognition) + grammar.md + vocabulario.md ═══**
>
> Encargo del usuario: al terminar el feature recognition, lanzar una corrida para "probar lo que
> falte" y ejecutar `grammar.md` (antes) y `vocabulario.md` (después); luego revisar PENDIENTES.
>
> - **VALIDACIÓN EN RUNTIME del feature recognition** — corrida `--generate` de la escalera
>   `12997-10-300` (`output/20260722_111701`, en 2º plano mientras se escribía el resto). El log
>   confirma `[PartDrawingBuilder] Feature recognition 3D: 4 agujero(s) (0 roscado(s)); 1 patrón(es);
>   4-6 plano(s) de apoyo` por pieza → **la semántica COM del `SurfaceEvaluator` es correcta** (interno
>   por normal NO invertido, área plausible), 13/13 piezas, **media 94,3, 0 errores → aditivo sin
>   regresión**. El grafo geométrico del despiece no se ejercitó (la escalera tiene 0 subestructuras)
>   → validado por test, pendiente de un .iam con subconjuntos. **Regla 50ª respetada**: mientras la
>   corrida corría NO se compiló; el build+suite se hizo al terminar.
> - **`grammar.md` (Documentation Grammar & Decision Mining)** — auditado: mismo territorio que
>   plan_ev__automatic (aprender el criterio del delineante), grueso GATED por planos manuales +
>   volumen. Núcleo puro construible = la GRAMÁTICA DESCRIPTIVA: `Core/DocumentationGrammar/
>   DocumentationGrammarEngine` (`DocumentationPattern` por familia: vistas/secciones/detalles/
>   prioridad de cotas/notas, de los ejemplos del plan; keyed por `ComponentFunction`). Cableado
>   ADITIVO: Estadística `gramatica_documental` (pieza) + log del despiece. GATED: `DecisionMining`,
>   `ExperienceRepository` (el embrión es `conocimiento.csv`), `DocumentationGraph`,
>   `DocumentationCritic`, consumo por el Planner. Test `DocumentationGrammarTests` (bloque 57).
> - **`vocabulario.md` (Ontología Semántica)** — sólo existía `ComponentFunctionEngine` (12 keywords).
>   Construido el núcleo: `Core/Semantics/EngineeringOntology` (9 categorías + `OntologyProfile` con
>   prioridades/necesidades del plan) y `SemanticVocabularyEngine`+`SemanticVocabulary` (categoría por
>   VOCABULARIO multi-fuente con **confianza noisy-OR**, término más largo manda, sinónimos,
>   normalización sin acentos, **diccionario ampliable sin recompilar** `FromLines` termino;Categoria).
>   Cableado ADITIVO: Estadística `vocabulario_semantico` (pieza) + log del despiece. GATED:
>   aprendizaje automático del vocabulario (extractor + volumen) y consumo que cambia la salida. Test
>   `SemanticVocabularyEngineTests` (bloque 58).
> - Todo ADITIVO (score/geometría intactos). ✅ **COMPILA 0/0** (solución entera) y **suite 58 bloques
>   VERDE**. Percance de proceso: unos `Write` con ruta relativa cayeron en un árbol duplicado
>   `3DDescomposer/3DDescomposer/…` (el cwd de PowerShell contaminó la resolución) — DETECTADO al
>   fallar el build (CS0234) y SANEADO (ficheros movidos a su sitio, duplicado borrado). Cambios: 3
>   ficheros Core nuevos + 2 tests + `PartDrawingBuilder`/`DrawingCreator` (2 estadísticas + log) + 4
>   .md (grammar, vocabulario, CONTEXTO, HISTORIAL, PENDIENTES). Detalle abajo si se retoma mining:
>   ambos anexos (grammar.md/vocabulario.md) listan qué queda GATED y por qué.
>
> **═══ 2026-07-22 (85ª) — delineante.md (roadmap maestro) ejecutado + planes sincronizados ═══**
>
> Encargo: "actualiza todos los planes con los puntos ya realizados y ejecuta delineante.md".
>
> - **delineante.md auditado y ejecutado**: es el ROADMAP MAESTRO (11 niveles de madurez). Corrección
>   de honestidad clave: el plan marca **Fase 6 "Decision Mining — Completado" pero NO existe** (aprender
>   las decisiones de delineantes reales exige sus .idw manuales + volumen → gated); las Fases 1-5 SÍ son
>   código real (Feature Recognition, Product Graph, Semantic Vocabulary, Engineering Ontology,
>   Documentation Grammar — tandas 81ª-84ª). Su anexo lo deja escrito con tabla de estado real.
> - **Pieza pura construida — Fase 9 "Documentation Knowledge Graph"**: `Core/DocumentationGrammar/
>   DocumentationGraph.cs` proyecta la `DocumentationPattern` (gramática) en un grafo
>   familia→necesidades documentales (vistas/secciones/detalles/cotas/notas con prioridad) — el análogo
>   documental del Product Graph. Puro, testeado (`DocumentationGraphTests`, bloque 60). Cableado ADITIVO:
>   Estadística `grafo_documental` en `PartDrawingBuilder` (explicabilidad; substrato del futuro
>   Documentation Critic). GATED (sin fabricar cascarones, disciplina 72ª/80ª): Fase 7 ADI (Experience/
>   Learning/Confidence/Optimizer — volumen; embrión = `conocimiento.csv`), Fase 8 Critic (corrida +
>   referencia del delineante), Fase 10 Assembly Grammar (= mining de plan_ev__automatic §F2/F3, volumen),
>   Fase 11 Human AI (culminación).
> - **Planes SINCRONIZADOS con los puntos ya realizados** (notas ⚡ 82ª-85ª): plan_evolucion4 (F2 —
>   vocabulario rico configurable + "función por geometría" ya no gated por falta de subsistema),
>   pla_sematica (F1 — Función/Zonas por geometría ya tienen señal), plan_ev (Fase 1 CriticalFeatures y
>   Fase 2 MainFunction desbloqueados por el feature recognition/ontología). Los de esta ronda
>   (FeatureRecognition, grammar, vocabulario, plan_ev__automatic) ya estaban al día.
> - ✅ **COMPILA 0/0** (solución entera) y **suite 60 bloques VERDE** (85ª: +`DocumentationGraphTests`;
>   84ª había sumado `ComponentClassifierTests` E3 = bloque 59). Cambios: 1 fichero Core nuevo
>   (`DocumentationGraph`) + 1 test + `PartDrawingBuilder` (1 estadística) + 5 .md (delineante,
>   plan_evolucion4, pla_sematica, plan_ev, CONTEXTO, HISTORIAL).

> **═══ 2026-07-22 (85ª-bis) — PLAN_SESION_85.txt ejecutado: chaflanes/redondeos + pares de fijación + DraftingStandards ampliado ═══**
>
> Encargo: los 3 candidatos "puros" de PENDIENTES §F.2a/§F.2b/D7 ("el 1, 2 y 3"), según
> `PLAN_SESION_85.txt`. Nota de proceso: parte del nº1/nº2 la escribió una sesión paralela (misma
> mañana); esta sesión detectó la concurrencia por timestamps, esperó al silencio y completó el resto
> sin pisar nada.
>
> - **nº1 — `ChamferAndFilletRecognitionEngine`** (`Core/Features/`, FeatureRecognition §3.3): fillet =
>   cara cilíndrica EXTERNA de radio ≤1 cm (un eje r grande NO cuenta); chamfer = cara plana pequeña
>   (<15 % de la mayor) OBLICUA a las normales dominantes. `FeatureSignal` gana
>   `ChamferCount`/`FilletCount` (defaults 0 = comportamiento previo), `Summarize` acepta transiciones
>   opcionales y `PartDrawingBuilder` las pasa (aditivo — solo texto de `features_3d`). Test
>   `ChaflanesYRedondeos` (caso nuevo del bloque Feature Recognition).
> - **nº2 — pares de FIJACIÓN roscado+pasante** en `FeatureGraphBridge`: además del Ø comparable
>   (regla original), dos taladros coaxiales unen si (a) uno lleva señal de ROSCA (`HoleKind.Threaded`),
>   o (b) sin rosca, la relación menor/mayor de diámetros cae en la banda de par tornillo
>   [`FixationPairMinRatio`=0,6, `FixationPairMaxRatio`=0,98] (M8: rosca Ø8/paso Ø9 → 0,89; taladro
>   previo Ø6,8/paso Ø9 → 0,76). Fuera de banda y sin rosca (eje/alojamiento, respiradero) NO une.
>   Test `ParDeFijacionRoscadoPasante` (rosca fuera de banda → une; banda sin rosca → une; 0,33 → no).
> - **nº3 — `DraftingStandards` ampliado (D7, parte declarativa)**: la norma gana
>   `DimensionTextHeightMm`=3,5 / `NoteTextHeightMm`=5,0 (ISO 3098), `MinDimensionSpacingMm`=7,0
>   (ISO 129-1), `OuterMarginMm`=10,0 (coincide con `OuterMarginCm` vigente) y `SheetScales` (serie
>   principal ISO 5455, incluye 1:1). HOY solo DECLARADOS — los planners siguen con sus consts;
>   CONSUMIRLOS es la migración gated a corrida IDÉNTICAS (D7 residual). Test `DraftingStandardsTests`
>   (bloque 61).
> - Todo ADITIVO (score/geometría intactos). ✅ **COMPILA 0/0** (solución entera) y **suite 61 bloques
>   VERDE** (ojo: `Core.Tests` NO está en la .sln — un `dotnet run --no-build` tras compilar solo la
>   solución ejecuta un binario VIEJO; correr con build propio). Docs: los .md de planes
>   (FeatureRecognition/grammar/vocabulario/pla_sematica/plan_*) fueron RETIRADOS del árbol por el
>   usuario esta mañana (consolidación en `evolucion.md`) — las actualizaciones de cierre van a
>   PENDIENTES/CONTEXTO/HISTORIAL/ARQUITECTURA.
> - **Cerrado también el residuo de F2b — etiqueta de ROSCA en el LECTOR**: `InventorFeatureReader`
>   gana `ProbeThread` — tag "rosca" cuando `Face.CreatedByFeature` es `ThreadFeature` o
>   `HoleFeature` con `Tapped=true` (firmas confirmadas por REFLEXIÓN sobre el interop, sin abrir
>   Inventor; blindado: fallo → sin tag = comportamiento previo). Con ello `HoleKind.Threaded` puede
>   dispararse con geometría real y la regla (2) de los pares de fijación cobra señal. PENDIENTE de
>   VALIDAR en la próxima corrida ("N roscado(s)" en `features_3d` de piezas con rosca).

> **═══ 2026-07-22 (85ª-ter) — evolucion.md (v3) ejecutado: Feature Recognition v2 completo + Transmisión + Assembly Grammar v1 + QA funcional v1 ═══**
>
> Encargo: "una vez terminado de implementar todo lo posible, ejecuta el plan evolucion.md" (el
> documento maestro v3 que consolidó los planes retirados). Ejecutado lo PURO/ADITIVO; §9-11/§13
> (planners deciden, calibración funcional) GATED a corrida — tabla completa en el anexo de
> evolucion.md.
>
> - **§4 Feature Recognition v2 COMPLETO**: `Core/Features/PocketAndBossRecognitionEngine.cs`
>   (cajera = ciego más ANCHO que hondo, Ø≥1 cm; resalte = cilindro externo CORTO ≤1·Ø, radio
>   (1,5] cm) y `Core/Features/ShaftRecognitionEngine.cs` (tramo de EJE = externo ESBELTO,
>   longitud ≥1,5·Ø). `FeatureSignal` gana `PocketCount`/`BossCount` (defaults 0); `Summarize`
>   acepta volúmenes; `PartDrawingBuilder` los pasa (solo texto de `features_3d`). v1 honesto por
>   proporciones: cajera rectangular/simetrías sin señal de adyacencia → gated (lector).
> - **§6 Product Graph v2 — aristas de TRANSMISIÓN**: `ProductRelationKind.Transmission` +
>   `FeatureGraphBridge.DiscoverTransmissionEdges(ComponentShafts, ComponentHoles)` — eje de un
>   componente COAXIAL dentro del alojamiento de otro con Ø de AJUSTE (`TransmissionFitMinRatio`
>   0,9 ≤ Øeje/Øbore; entra con juego ≤ tolerancia). La unión eje–cubo/rodamiento/casquillo real.
> - **§7 ASSEMBLY GRAMMAR v1 (descriptiva)**: `Core/Rules/AssemblyGrammarEngine.cs` — traduce
>   aristas con señal real a CONFIGURACIONES con nombre: unión atornillada (Geometric),
>   transmisión (Transmission), grupo repetido (RepeatedComponent, agrupado), contacto estructural
>   (Contact entre dos `Estructura`). Nunca inventa sin arista. Cableado al LOG del despiece
>   (`DrawingCreator`, tope 10 líneas). La gramática GENERATIVA sigue gated a mining/volumen.
> - **§12 QA FUNCIONAL v1 (no-gating)**: `Core/Quality/FunctionalQualityRules.cs` — roscados 3D
>   reconocidos y NINGUNA cota con tag "rosca" en el plano → aviso `fun-rosca-sin-cota` (Warning
>   VISIBLE, sin score — su categoría no está en CategoryPenalties — y EXCLUIDO del gating del
>   banco: `QualityRunSummary` trata `fun-` como `pro-`/`sem-`). Cableado en `PartDrawingBuilder`
>   (+Estadística `qa_funcional_avisos`). Corrida-safe por construcción.
> - Todo ADITIVO (geometría/score intactos; el banco no cambia su veredicto). ✅ **COMPILA 0/0** y
>   **suite 62 bloques VERDE** (+`AssemblyGrammarTests` bloque 62; casos nuevos en
>   `FeatureRecognitionTests` — cajeras/resaltes/ejes, transmisión, QA funcional — y
>   `QualityRunSummaryTests` 1d fun- no-gating). PENDIENTE de corrida: validar transmisión/
>   gramática/fun-*/tag rosca en runtime (PENDIENTES §F.1b ampliado).

> **═══ 2026-07-22 (85ª-quater) — CORRIDA DE VALIDACIÓN 14142-9077-301 (1ª con los 6 knobs ON) + evolucion_documental.md (ADP) ejecutado ═══**
>
> **(1) CORRIDA `20260722_124016`** sobre `14142-9077-301.iam` (24 componentes, 3 estructuras —
> el modelo del banco), encargo "realiza la corrida". Media **97,0**, 3 planos con errores.
> - **§F.1b VALIDADO EN RUNTIME**: el grafo geométrico del despiece SÍ se ejercitó — aristas de
>   montaje reales (1+6+1 en las 3 estructuras) y la **Assembly Grammar nombrando uniones
>   atornilladas reales** (la clique P002–P012–P021–P022 con 6 uniones, P017–P018, P005–P006).
>   Los motores nuevos disparan sobre geometría real: "10 redondeo(s); 11 cajera(s)",
>   "1 resalte(s)". **Transmisión: 0 aristas** (el modelo no tiene tramos de eje esbeltos — no es
>   fallo). **Rosca: 0 en todo el modelo** → el tag del lector sigue SIN señal para juzgarse
>   (hace falta pieza con rosca); coherente: 0 avisos `fun-*`.
> - **`--banco` exit 1 — LA REGRESIÓN ESPERADA de la 79ª (knobs), primera MEDIDA del lote**:
>   P008 94 (esperado 98; warnings 3>1) y P021 92 (esperado 94; warnings 4>3); P012 MEJORA
>   98→100. Neto pequeño (−6 en 2 planos, +2 en 1, media 97,0). **Decisión del usuario
>   pendiente** (protocolo 79ª): bisección knob a knob (REVERT en ARQUITECTURA §7.2) o
>   `--banco-crear` si el estilo gusta pese al score. NO se tocó nada.
> - **`--validacion` exit 1, coherente con lo anterior**: bancos puros 100 % y **Layout sobre las
>   24 hojas REALES 24/24 pass** (sin defectos visibles); fallan Regression (los mismos P008/P021
>   del banco, por warnings) y ProfessionalReference (P100 coste 356>320 — pro_avisos 3→8 — y
>   P006 425>320 — leaders 43→73 mm): los knobs ALEJAN el estilo del delineante en esos planos.
>   Dato útil para la decisión: la 54ª ya midió que contra el delineante el confort ON acerca —
>   aquí el lote entero se aleja en 2 de 24. Nota CLI: `--banco`/`--validacion` no resuelven la
>   ruta relativa `output\<ts>` — usar la forma SIN argumento (última corrida).
>
> **(2) `evolucion_documental.md` (ADP) CREADO Y EJECUTADO** (encargo: "crea el documento y
> ejecuta el plan"). Fases 1-3 + Critic v1 HECHAS en puro; detalle en su anexo de ejecución:
> - **`Core/Documentation/AssemblyDocumentationPlanner.cs`**: `DocumentationGoal` (Paso 1, con
>   prioridad de la ONTOLOGÍA — interfaz crítica → objetivo propio MuyAlta; estructurales
>   agrupados), visible/oculto (Paso 2: transmisión → sección), vistas COMO CONSECUENCIA
>   (Pasos 4/7: solo nace la vista que cubre objetivos — sin objetivos no hay Lateral), detalles
>   por COMPLEJIDAD de uniones (Paso 5, umbral 3), estrategias de acotación por vista (Paso 6),
>   cobertura + **Documentation Coverage Score** y **Information Efficiency Score** (Paso 8),
>   `AssemblyDocumentPlan` (⚠️ NO `DocumentPlan` — colisión con `Core/Layout/DocumentPlanner.cs`,
>   criterio IDES "Adaptar") y **`DocumentationPlanCritic`** (Paso 10: huecos, redundancias, poco
>   aporte). Cableado ADITIVO al log del despiece (`Plan documental ADP` + `ADP Critic`).
> - **GATED con motivo**: Fase 4 plena (View/Dimension Planner EJECUTAN el plan, QA lo puntúa —
>   cambia la salida → corrida, §F.1a) y Fase 5 (Decision Mining §F.3a + comparación de
>   estrategia contra la biblioteca — ampliación del extractor).
> - ✅ **COMPILA 0/0**, **suite 63 bloques VERDE** (+`AssemblyDocumentationPlannerTests`).
>
> **(3) Barrido "¿qué más se puede implementar YA?" sobre PENDIENTES (mismo día)** — los dos
> puros que quedaban en §F.2:
> - **F2c HECHO**: `ComponentFunctionEngine.Describe(component, FeatureSignal?)` — nombre mudo +
>   caras de MONTAJE reconocidas → `InterfazMontaje` (única lectura geométrica honesta del enum);
>   el nombre/tipo siguen mandando y los agujeros sueltos no inventan. Cableado: la familia de
>   `gramatica_documental`/`grafo_documental` en `PartDrawingBuilder` ya ve la geometría.
> - **F2d parte PURA HECHA**: `SemanticVocabularyEngine` gana las fuentes `Material` (0,35) y
>   `carpeta` del `FullPath` (0,30, solo el directorio — el fichero ya era fuente) — el DTO ya
>   las transportaba, sin tocar COM. Queda iProperties custom/BOM (lector).
> - evolucion_documental.md marcado por fases (✅/◐/⛔) con checkboxes en el roadmap. Lo demás de
>   PENDIENTES sigue bloqueado por corrida-de-consumo (§F.1a, BomPlanner→tabla, ViewPlan/DimPlan
>   dueños), medida (pesos), datos/volumen (§F.3) o decisión de usuario (knobs, E2, IDES).
>   ✅ COMPILA 0/0, suite 63 bloques verde (casos nuevos en `ComponentFunctionEngineTests` y
>   `SemanticVocabularyEngineTests`).
>
> **(4) DECISION MINING v1 (encargo: "para el decision mining utiliza los .idw que se utilizan en
> el banco")** — la Fase 6 de delineante.md deja de estar TODA gated: la biblioteca
> `calibracion-referencias.csv` YA ES la medición de los 227 .idw reales del delineante
> (`--referencias-crear`), así que las decisiones GRUESAS se minan en PURO sin reabrir COM.
> - **`Core/Calibration/DecisionMiningEngine.cs`**: por FAMILIA (carpeta raíz, convención de
>   `--patrones`, soporte ≥8): tasa de USO de detalles, nº típico cuando los usa (mediana),
>   escala principal MODAL, mediana de % cotas en detalle y de densidad. Solo informa.
> - **Cableado**: `--patrones` imprime el mining tras los patrones por familia; y el
>   `DocumentationPlanCritic` del ADP acepta un `MinedDecisionProfile` — contrasta el plan con lo
>   típico del delineante (detalles de más: mediana+2; de menos: tasa ≥0,8 y plan sin detalles).
> - **MINADO REAL (227 planos)**: Estructuras (110) detalles solo en el 5 %; Tolvas (73) 8 %;
>   04 Diseño mecánico (25) 16 %; 14142-9077-301 (11) 18 %; **Depósitos (8) 62 %** — el
>   delineante es MUY parco en detalles salvo en depósitos; escalas modales 0,2/0,067/0,125.
>   Primera regla de oficio con MEDIDA para el futuro planner.
> - GATED que queda: mining FINO (cota a cota — releer .idw por COM con más señal) + volumen.
>   ✅ COMPILA 0/0, **suite 64 bloques VERDE** (+`DecisionMiningEngineTests`).
>
> **(5) optimizador.md (DSO) CREADO Y EJECUTADO** — Fases 1-3 en v1 puro (anexo con tabla en el
> propio plan): `Core/Optimization/DocumentationStrategyOptimizer.cs` — variantes deterministas
> del plan del ADP (A completo / B compacto / C mínimo que enseña el coste de recortar lo
> oculto), `StrategyScore` (cobertura + 10·eficiencia + similitud estratégica − 5·Critic; pesos
> v1 declarados), similitud ESTRATÉGICA contra el `MinedDecisionProfile` del Decision Mining
> (con el delineante parco en detalles GANA el compacto — verificado por test) y ranking
> explicable. Cableado aditivo: `[DrawingCreator] DSO: …` en el log del despiece. GATED: simular
> con claridad/QA del plano DIBUJADO (corrida), ejecutar la ganadora (§F.1a), aprendizaje de
> estrategias/pesos/Experience Repository (volumen, §F.3b). Barrido de PENDIENTES tras el mining:
> ningún otro punto se desbloquea — lo que el mining abría (similitud estratégica) queda DENTRO
> del DSO. ✅ COMPILA 0/0, **suite 65 bloques VERDE** (+`DocumentationStrategyOptimizerTests`).
>
> **(6) Cierre documental de la tanda**: evolucion_documental.md revisado A FONDO (Pasos 1-10, no
> solo el roadmap) — residuos rastreados con fila propia; y **PENDIENTES.md DEPURADO por orden del
> usuario** ("deja solo lo que queda por hacer"): fuera todas las filas ✅/tachadas (la historia
> vive aquí y en CONTEXTO), reorganizado con la decisión de KNOBS medida en cabecera, y
> renumerado (F2c = residuos puros ADP/DSO, F1d = ejecutar/medir el plan, A4 = corrida del modelo
> con eje+rodamiento+rosca). Referencias cruzadas de evolucion_documental/optimizador corregidas a
> la numeración nueva. CONTEXTO al día (85ª-quinquies). Estado final: build 0/0, suite 65 bloques,
> sin commits.

## 86ª tanda (2026-07-23) — siguientes.txt: PROFESSIONAL DIMENSIONING ENGINE (criterio de acotación) + ADN del delineante

> **Encargo**: "revisa contexto y arquitectura y ejecuta el plan de siguientes.txt". El plan
> nuevo del usuario cambia el foco: dejar de añadir motores semánticos y **modelar el CRITERIO de
> acotación del delineante** — 5 motores (reconocimiento funcional / datums / cadenas /
> redundancia / legibilidad) + un "ADN del delineante" extraído de sus planos y comparado con
> penalizaciones. De los 5, el 1 (clasificador semántico, v4 F1) y el 5 (optimizador de layout)
> YA existían; se construyó lo que faltaba, TODO Core puro y aditivo (Estadísticas/log/vector;
> score y geometría intactos). Capa nueva **`Core/Dimensioning/`** (6 ficheros):
>
> - **`DatumSelectionEngine`** (motor 2, «un delineante no empieza acotando: elige referencias»):
>   Datum A = cara de MONTAJE mayor > plano de APOYO mayor > cara plana mayor; Datum B = plano
>   mayor PERPENDICULAR al A; Datum C = eje (tramo de eje de revolución > agujero ROSCADO mayor >
>   agujero mayor). Consume la señal 3D real del feature recognition (82ª-84ª); sin señal → plan
>   vacío (no inventa). `DatumPlan.Summary()` legible con razón por datum.
> - **`DimensionSchemePlanner`** (motor 3, «200/150/100/50 o 50/50/50 depende del objetivo»):
>   toleradas/críticas → BASELINE (no acumular tolerancias); chapa corte/plegado sin inspección →
>   CHAIN (secuencia del proceso); montaje → BASELINE desde el datum de montaje; neutro → BASELINE.
> - **`SnapshotDimensionChains`**: cadenas y grupos baseline sobre el plano YA DIBUJADO
>   (snapshot): anclaje compartido + paralelismo + MISMA FILA aproximada por el TEXTO (sin fila,
>   la envolvente se fusionaría con su propia cadena). Complementa (no duplica) al
>   `DimensionChainDetector` del optimizador (que opera con `LinearShape` en la vuelta en curso).
> - **`RedundancyAdvisor`** (motor 4, «¿esta cota aporta información nueva?»): regla
>   **cadena-cerrada** (ISO 129: eslabones que suman una lineal que abarca sus extremos → sobra
>   un eslabón o la envolvente pasa a referencia) + **valor-repetido** (≥3 mismo tipo+valor →
>   candidato a nota N×). Solo informa.
> - **`DimensioningDna`** (hoja de ruta pasos 1 y 4): ADN de CRITERIO por hoja (cotas totales/por
>   vista, composición lineal/⌀/R/ang, cadenas, % encadenadas, grupos baseline, direcciones H/V) +
>   `Compare` con penalización relativa por magnitud («delineante 34 / sistema 58 → penalización»).
>   Los pesos entre magnitudes quedan a 1 (D7: primar sin medida degrada).
> - **`ProfessionalDimensioningEngine`**: compone Intent (motor 1 existente) → Datums → Esquema en
>   una `DimensioningStrategy` — responde «¿qué transmitir y desde dónde?» ANTES de colocar.
> - **Cableado ADITIVO**: `PartDrawingBuilder` → Estadística `estrategia_acotacion` (+ datums
>   calculados junto al feature recognition); `DrawingFeatureExporter` → `DimensioningReportBridge`
>   (Estadísticas `adn_acotacion`, `redundancia_avisos`, `redundancia_N` — pieza Y estructura);
>   `FeatureExtractor` → 5 métricas **`adn_*`** en el vector (cadenas, % encadenadas, grupos
>   baseline, direcciones) con **peso 0** en `SimilarityWeights.Default` (sin las entradas, tras
>   regenerar la biblioteca puntuarían solas con peso 1 y moverían el coste sin decisión del
>   usuario); `DecisionReportEngine` gana la pregunta «¿Desde qué referencias y con qué esquema?».
> - **Efecto en corrida**: coste de similitud INTACTO hoy (las adn_* solo están en el lado
>   generado → "no puntúan" por contrato del SimilarityEngine) y también tras A2 (peso 0);
>   `.quality.txt` gana Estadísticas nuevas; `.features.csv` gana 5 filas. Al regenerar la
>   biblioteca (A2) los 227 del delineante ganan su ADN sin código nuevo.
> - GATED con motivo: que el generador ACOTE según la estrategia (datums/esquema/eliminación por
>   redundancia) = corrida de consumo (§F.1a); primar las magnitudes del ADN = medida (D7);
>   posición de datums/orden de acotación como métricas finas = mining fino (§F3a).
> ✅ COMPILA 0/0 (solución entera) y **suite 66 bloques VERDE** (+`ProfessionalDimensioningTests`:
> datums, esquema, cadenas/baseline, cadena-cerrada, ADN y bridge). Sin commits (regla vigente).
>
> **86ª-bis — APRENDIZAJE A DOS NIVELES (comercial/montaje) garantizado en la calibración**:
> pregunta del usuario ("¿existe la diferenciación .ipt/.iam en calibración y bancos?") y encargo
> ("mejora el emparejamiento y la biblioteca para asegurarla"). Diagnóstico: la generación SÍ
> diferencia (Drawing Purpose Analyzer, 73ª-74ª) y los knobs también (familias Estructura/Conjunto
> vs resto en `--por-familia`), pero `ReferenceLibrary.FindNearest` emparejaba solo por similitud
> estructural — una pieza podía calibrarse contra un plano de montaje. Solución (un eje, no dos
> ficheros): métrica **`proposito_montaje`** (0 = comercial/.ipt, 1 = montaje/.iam) DENTRO del
> vector — la biblioteca única queda particionada lógicamente y el CSV no cambia de formato.
> - **Core**: `ReferenceLibrary.PurposeMetric`/`PurposeOf`; `FindNearest` con FRONTERA DURA
>   (ambos lados declarados y distintos → jamás se emparejan; ausente en cualquiera → compatible
>   con bibliotecas antiguas). Peso 0 SIEMPRE en `SimilarityWeights` (es eje de emparejamiento,
>   no estilo). Cobertura automática de los 3 consumidores: auto-calibración, Banco 5
>   (`ProfessionalReferenceLibraryAdapter`) y `MultiReferenceConsensus`.
> - **Inventor**: `DrawingFeatureReader.ProbePurposeIsAssembly` — el .idw del delineante declara
>   su nivel por el MODELO que referencia su vista (`ReferencedDocumentDescriptor.FullDocumentName`
>   → .iam/.ipt, sin abrir el modelo, blindado → null = sin declarar);
>   `DrawingFeatureExporter.TryWrite(..., montaje:)` — el generado lo declara su builder
>   (`PartDrawingBuilder`: `Component.IsAssembly`; `StructureDrawingBuilder`: siempre montaje).
> - Test: `RunNearestNeverCrossesPurpose` (gemela estructural del otro nivel NO se elige; solo
>   referencias del otro nivel → null; sin declarar → compatible). ✅ Build 0/0, suite 66 verde.
> - **Operativa**: biblioteca y features del día se RE-SELLARON con el binario nuevo
>   (orquestador v2: referencias-crear ≈18 min + features ≈16 min) antes de las calibraciones —
>   el aprendizaje de hoy ya corre con la frontera activa. El v1 abortó por bug PROPIO del script
>   (captura de output en PS), no del App (--features fue exit 0, 227/227).
> - **`tools/Calibracion-Completa.ps1` VERSIONADO en el proyecto** (orden del usuario: "debe
>   quedarse para futuras ejecuciones"): el flujo completo de calibración como herramienta
>   parametrizada — biblioteca→features→patrones→ensayo-sin-persistir→por-familia→corrida de
>   consumo→`--validacion`+`--banco`; guardia anti-corrida (regla 50ª), parada en el primer
>   fallo, logs por paso en `logs/calibracion_<ts>/`, jamás `--banco-crear` (decisión de
>   usuario). Documentado en ARQUITECTURA §9 y referenciado desde PENDIENTES A1.

## 86ª-ter (2026-07-23) — ⚡ F1a/F1d: CORRIDA DE CONSUMO IMPLEMENTADA (los motores DECIDEN)

> **Encargo**: "implementar inmediatamente F1a/F1d — que el generador ejecute realmente el plan".
> El salto grande de PENDIENTES: los motores dejan de informar. TODO con interruptor maestro ON
> (orden del usuario) y REVERT documentado. ⚠️ **SIN COMPILAR al escribirse** (cadena de
> calibración en marcha — compilar a mitad cambiaría el binario ENTRE pasos): build+suite = paso
> 0 al terminar la cadena. **⚠️ LA SALIDA CAMBIA A PROPÓSITO**: la próxima corrida tras compilar
> NO será comparable con el banco del día — F1a exige su corrida de validación PROPIA.
>
> Ejecutores nuevos (decisión en Core testeada, ejecución COM blindada):
> - **PODA DE REDUNDANTES** (siguientes.txt motor 4 ejecutado): `RedundancyResolutionPlanner`
>   (Core) decide QUÉ eslabón sobra en una cadena cerrada por su envolvente (el de MENOR valor
>   no crítico; ISO 129) y `PartDimensionPipeline.PruneClosedChainRedundancy` lo BORRA del plano
>   (fase nueva tras dedup+validación, geometría del snapshot = anti-divergencia; críticas jamás).
>   Switch `EnableRedundancyPruning` / stat `redundancia_podadas`.
> - **ESQUEMA BASELINE ejecutado** (motor 3): `StructurePositionPlanner.BuildChainTargets(...,
>   DimensionScheme)` — Baseline = todos los tramos desde el DATUM del eje (no acumula
>   tolerancias de montaje; omite el tramo que duplicaría la envolvente); Chain = consecutivos
>   (salida previa). `StructureDrawingBuilder.EnableBaselineScheme=true` (estructura = montaje).
>   La cobertura de unión sigue coherente (mide los tramos de ESTE plan).
> - **BOM ORDENADA ejecutada**: `PartNumberer.EnableBomOrder=true` — la numeración sigue el
>   criterio del `BomPlanner` (fabricación primero, comerciales al final; `IsCommercial` ahora
>   público, una sola definición). Como tabla y globos colapsan por `ReferenceNumber`, numerar
>   así ES ordenar la BOM real. OrderBy estable → orden relativo intacto dentro de cada clase.
> - **ESTRATEGIA GANADORA DEL DSO ejecutada**: `StrategyExecutionMapper` (Core) traduce la
>   ganadora a `DocumentationExecutionPolicy`; `DrawingCreator` la inyecta en cada
>   `PartDrawingBuilder` (las piezas van DESPUÉS de su despiece) y el plan documental de la
>   pieza recorta su presupuesto de detalles (ganadora compacta → 0). Solo hay recorte si alguna
>   candidata LLEVABA detalles. `DrawingCreator.EnableStrategyExecution=true`. GATED con motivo:
>   secciones del conjunto (su acotado se dibuja ANTES del despiece que decide — reordenar la
>   generación es tanda propia) y vistas del propio despiece (A0 de globos sin ejecutor).
> - **ESTRATEGIA PROFESIONAL transportada**: `DocumentPlan.Strategy` (`WithStrategy`, patrón
>   DetailConfig) — datums+esquema viajan EN el plan.
> - **F1d — AUDITOR POST-DIBUJO**: `DrawnPlanAuditor` (Core) compara el plano REALMENTE dibujado
>   (snapshot) contra el plan: presupuesto de detalles respetado, esquema ejecutado
>   (baseline↔cadenas reales), redundancia resuelta (ninguna cadena cerrada residual) →
>   Estadísticas `auditoria_plan[_N]` + log `[Auditor]`, score intacto. Cableado en
>   `DrawingFeatureExporter.TryWrite(plan:, prunedCount:)` desde `PartDrawingBuilder`.
> Tests: `ExecutionConsumptionTests` (poda/esquema/BOM/política/auditor — bloque 67).
> REVERT total: los 4 switches a false → salida previa. Detalle de switches en ARQUITECTURA §7.2b.

## 86ª-quater (2026-07-23) — SISTEMA INTEGRAL DE MÉTRICAS (plan del usuario, Fases 0-2+4v1)

> **Encargo**: "ejecuta este plan dejando en pendientes lo no implementable directamente".
> Ejecutadas las fases ADITIVAS respetando TODAS las reglas de seguridad del plan: score
> oficial/banco/umbral 320 intactos, pesos nuevos a 0 (D7), sin --banco-crear, sin gates activos.
> - **Fase 0**: [METRICAS_INVENTARIO.md](METRICAS_INVENTARIO.md) — tabla existente→decisión,
>   colisiones (QualityContext nuevo; los 5 scores NO tocan OverallScore), unidades.
> - **Fase 1 — contratos**: `Core/Quality/QualityMetricsModel.cs` (`DrawingQualityResult`
>   multinivel, `QualityMetricResult` con Status/Confidence — ausente=NotAvailable jamás 0;
>   Contribution = peso×distancia×confianza), `QualityMetricCatalog` (~35 ids snake_case
>   estables, TODOS Informational/CandidateGate peso 0), `QualityVersioning.cs`
>   (`QualityVersionStamp` 9 campos + `QualityCompatibilityChecker` — pesos/esquema/biblioteca
>   distintos = Incompatible, commit no + `HardGateEvaluator` — estructura con coste +∞ no
>   compensable, CERO gates activos hoy).
> - **Fase 2 — collector**: `QualityMetricCollector` — mapea FeatureVector (sin duplicar
>   extractor) + calcula del snapshot lo nuevo (leader p90/p95, closed_chain_count vía
>   RedundancyAdvisor, cadenas/baseline vía ADN, poda F1a) + candidatos a hard gate desde el QA
>   oficial (fuera-de-hoja, fun-*). Sin señal → NotAvailable con motivo. Artefactos NUEVOS por
>   plano: **`.quality.json`** (fuente completa versionada, STJ invariante) y **`.metrics.csv`**
>   (proyección plana), escritura ATÓMICA en `DrawingFeatureExporter` — los antiguos no cambian.
> - **Fase 4 v1**: `Core/Documentation/AdpExecutionEvaluator.cs` — plan ADP vs snapshot dibujado
>   (fidelidad ponderada por objetivos, críticos cubiertos, PlannedMissing/no-planificadas;
>   secciones no evaluables desde snapshot → desviación anotada). CABLEARLO al despiece real =
>   F1e-1 (COM).
> - **Fase 3 = F1a** ya ejecutada (86ª-ter). Fases 6-8 (biblioteca versionada+IQR/MAD+re-medir
>   320, validación humana, promoción de pesos) → PENDIENTES §F1e con bloqueo explícito.
> Tests: `QualityMetricsFrameworkTests` (bloque 68): ausente≠0, confianza 0 sin coste, gate no
> compensable, catálogo sin pesos inventados, compatibilidad, collector sintético, JSON/CSV
> invariante round-trip, ADP completo/parcial/extra. ⚠️ SIN COMPILAR (cadena de calibración en
> marcha) — build+suite al terminar, junto con el de la 86ª-ter.
>
> **86ª-quinquies — "realiza lo que puedas de pendientes" (mid-cadena)**: (1) **F1e-4 v1 PURO**:
> `Core/Quality/QualityAggregator.cs` — `RegressionClassifier` (crítica = cae <90 o −6; mayor
> −4; menor −1 — umbrales de LABORATORIO versionados, informativos) + distribuciones por métrica
> y segmento familia×propósito (media/mediana/mín/p10/p90/peor plano; NotAvailable EXCLUIDAS,
> jamás 0) + CSV plano; caso nuevo en `QualityMetricsFrameworkTests`. Cablearlo a `run-*.csv`
> reales = tras F1e-1. (2) **HOOKS DE CI ACTIVADOS** (checklist 69ª/A: `Instalar-Hooks.ps1` →
> `core.hooksPath=tools/hooks`; el humo de CI.ps1 queda para cuando Inventor cierre). El resto
> de PENDIENTES sigue bloqueado por corrida (en marcha), datos o decisión de usuario.
>
> **86ª-sexies — F1e-1/-2 cableados + script de corridas pendientes**: (1)
> `tools/Corridas-Pendientes.ps1` (decisión nocturna: espera cadena → build+suite → corrida F1a →
> jueces → decisión conservadora → appendea PENDIENTES/CONTEXTO → apaga el equipo; lo lanza el
> USUARIO — el clasificador bloquea el apagado al agente; referenciado en CONTEXTO). (2) F1e-1:
> `DrawingCreator` retiene `_lastAdpPlan`/`_lastDso` y tras el `SaveAs` del despiece mide el plan
> contra la hoja REAL (`AdpExecutionEvaluator`) → log + `.adp-execution.json` +
> `.dso-evaluation.json` (predicciones + observado, ObservedSelectedOnly; atómicos vía
> `WriteAtomicJson`). Blindado. ⚠️ SIN COMPILAR (cadena en marcha).
>
> **86ª-septies — "implementalo ya" (F1e-2/-4/-5/-6, lo puro)**: (1) **F1e-4 CERRADO**: verbo
> `--metricas <corrida> [--referencia-corrida <c>]` (sin Inventor) — agrega los `*.quality.json`
> en `run-quality-summary/purpose/regressions.csv`. (2) **F1e-2 mecanismo completo**: flag
> `--estrategia A|B|C` fuerza la variante del DSO (`DrawingCreator.ForcedStrategy`) — el modo
> EvaluateAllStrategies son 3 corridas comparables con --metricas; error/regret = con sus
> números. (3) **F1e-5 espacial**: `DimensioningDna` gana texto debajo/encima/izq/dcha de su
> vista + radiales a la derecha (defaults 0 = compatible; `adn_texto_debajo/derecha_pct`,
> `adn_radiales_derecha_pct` a peso 0). (4) **F1e-6 pieza**: `RobustMetricNormalizer`
> (mediana+IQR/MAD, saturación maxDistance, constantes marcadas) + test `NormalizadorRobusto`.
> Sigue gated: F1e-3 (lector/mining), lanzar las 3 corridas del DSO, análisis de biblioteca +
> re-medir 320, Fases 7-8. ⚠️ SIN COMPILAR (cadena en marcha; el script de corridas hace build).
>
> **86ª-CIERRE DE LA CADENA DE CALIBRACIÓN (23-jul 19:57, exit 0 de punta a punta)**: biblioteca
> 227/227 con propósito+adn_* (17 min) → features (17 min) → patrones → ENSAYO 12 ev cd (115
> min; mejor 159,7; candidato con `local_pressure_cost=10` — señal contra el 60 vigente) →
> **POR-FAMILIA 24 ev (13:06→19:50, ~6,7 h): Chapa 167,4 / Estructura 109,0 / Placa 154,8
> MANTIENEN la vigente; Soporte 170,9 ADOPTÓ punto propio** (con los knobs 79ª ON en su punto) →
> corrida de consumo `20260723_195041` (6,8 min) → **jueces: `--validacion` exit 1 y `--banco`
> exit 1 — la DESVIACIÓN ESPERADA del lote de knobs de la 79ª** (P008/P021 ya regresaban solos;
> detalle plano a plano en `logs/`/scratchpad `paso_banco.log`). El orquestador NO tocó banco ni
> perfiles de más (decisión humana). A continuación arrancó SOLO `Corridas-Pendientes.ps1` (build
> de F1a/métricas + Tolva/Depósito/Soportación + corrida F1a + estrategias + mapa + apagado) —
> sus resultados quedan en MAPA_RESULTADOS_NOCHE.md y appendeados a PENDIENTES/CONTEXTO.
> Decisiones abiertas para mañana: knobs ⚡ (bisección o adoptar; señal 10 vs 60), banco, pesos
> adn_* (D7).

## 87ª tanda (2026-07-24) — Build nocturno arreglado · falso rojo de los jueces · PLAN_EVOLUCION_DELINEANTE_VIRTUAL ejecutado

**Contexto de apertura**: la noche del 23 `Corridas-Pendientes.ps1` ABORTÓ en el build y los
jueces de la cadena habían dado `--validacion` exit 1 / `--banco` exit 1. Encargos: revisar los
outputs de las dos últimas ejecuciones de calibración (existen: cadena v2 completa —
`20260723_111143` ensayo, `20260723_130648` por-familia, `20260723_195041` consumo — y
pendientes abortado en build), arreglar el build, e integrar/ejecutar el plan nuevo con
auditoría de precisión por componente.

### 1. Build 0/0 recuperado (3 errores encadenados — primera compilación de la 86ª-ter/quater/sexies)

- `Core/Documentation/AdpExecutionEvaluator.cs`: `FormattableString.Invariant` recibía una
  CONCATENACIÓN de interpoladas (eso ya es `string`) → una única interpolada.
- `Inventor/PartDimensionPipeline.cs`: `PruneClosedChainRedundancy` declaraba tuplas
  `(Dim, View)` pero recibe la lista plana `deduped` (la vista no se usaba) → firma
  `List<GeneralDimension>`.
- `Inventor/DrawingCreator.cs`: `ForcedStrategy` era `internal` y `Program.cs` (App, otro
  ensamblado) lo asigna → `public static` (el idioma de todos los mandos CLI).
- Tests de `ExecutionConsumptionTests` en su PRIMERA ejecución real: (a) el caso «envolvente
  distinta» del baseline usaba margen = exactamente `MergeTolCm` (1 cm) — a ≤ tolerancia el
  planner funde posiciones (coherente); escenario movido a ±2 cm, código intacto; (b) la
  numeración BOM esperaba orden de aparición, pero `PartGroupingEngine` ordena grupos
  ALFABÉTICAMENTE por fichero (comportamiento establecido y validado por corridas) — test
  corregido (comercial «Arandela», alfabéticamente primera, para que ON/OFF de `EnableBomOrder`
  se distingan) y el comentario engañoso de `PartNumberer` arreglado.

### 2. Falso rojo de los jueces nocturnos (precisión de la medida)

En `--validacion`, `--umbral` SUSTITUYE el coste máximo (320, medido) de ProfessionalReference.
Los scripts (`Calibracion-Completa.ps1` paso 7 y `Corridas-Pendientes.ps1` jueces F1a) pasaban
`--umbral 3` creyendo que era el umbral de solapes del Layout (que es fijo,
`LayoutThresholds.AcceptedReference`) → ProfessionalReference 0/24 con costes 22,8-424,9,
comparables al rango aceptado 22,4-311: ARTEFACTO. Flag retirado de ambos scripts. Las
regresiones REALES de la noche son solo las del banco (P008 98→94, P010 94→80 con 10 warnings,
P021 94→92; mejora P012 98→100) — la desviación esperada del lote de knobs de la 79ª; la
decisión ⚡ (bisección / adoptar / `--banco-crear`) sigue abierta.

### 3. PLAN_EVOLUCION_DELINEANTE_VIRTUAL.md — integrado y ejecutado (lo puro/aditivo)

Documento del usuario en `documentacion/` con anexo de ejecución (tabla fase a fase) y
auditoría de precisión. Código nuevo (puro, aditivo; score/banco/geometría intactos):

- **`Core/Draftsman/DecisionSignature.cs`** (Fases 1/9): firma de decisión por hoja — 5 ejes:
  selección (reparto por tipo), referencias (encadenadas/baseline vía
  `SnapshotDimensionChains`), agrupación (valores repetidos, el patrón «4 taladros Ø18»),
  orden (proxy observable `EnvelopeOutsidePct` — % de pares donde la cota más lejos de su vista
  es la mayor; la secuencia TEMPORAL no existe en un .idw terminado, 50 = sin señal) y vistas
  (% en detalle, radiales en detalle). `FromVector` reconstruye desde `*.features.csv` y
  devuelve null con biblioteca antigua (jamás firma vacía).
- **`Core/Draftsman/DecisionComparator.cs`** (Fase 10, Etapa 2): coincidencia % por eje +
  global; ejes con peso IGUAL (primar unos = número que solo la medida fija, D7).
- **Cableado**: `FeatureExtractor` emite `decision_envolvente_fuera_pct`,
  `decision_valores_repetidos_pct`, `decision_grupos_repetidos`,
  `decision_radiales_en_detalle_pct` (peso 0 en `SimilarityWeights.Default`, contrato `adn_*`);
  `DimensioningReportBridge` añade `firma_decision` al `.quality.txt`; `--similitud` (fichero y
  carpeta) imprime `[Decisiones] coincidencia…` cuando AMBOS vectores llevan firma, con aviso
  honesto si no.
- **Tests**: `DraftsmanModelTests` (bloque 69) — extractor con señal conocida en los 5 ejes +
  neutralidad (50) sin pares, comparador (idéntico = 100 %, una desviación baja SOLO su eje),
  `FromVector` (reconstrucción y null).

Resto de fases: F7 grammar y F8 intención YA existían (85ª-ter, plan_ev F2, 51ª); F11
delineante virtual y §14 calibración por comportamiento GATED (volumen + decisión de pesos);
§15 «el optimizador solo organiza» es la dirección F1a ya tomada (86ª-ter); tabla completa con
motivo por fase en el anexo del plan.

### 4. Auditoría de precisión (encargo intermedio del usuario)

8 huecos ordenados por impacto (detalle en el anexo del plan). Los tres primeros son la MISMA
llave — datos del lado del delineante: (1) el snapshot no conserva el TEXTO de las cotas → sin
categoría semántica de las cotas del delineante (§F.3a: captura COM blindada por cota +
`DimensionClassificationEngine`); (2) la biblioteca del 23-jul no lleva `decision_*` → **A2
(~17 min medidos) es la corrida más rentable ahora mismo** — enciende el comparador de
decisiones; (3) mining de firmas por familia (F2e, solo tras A2 — antes sería cascarón).
Después: orden real = sesión humana (§C); datum real por cota (ancla→arista del modelo, mismo
cauce COM); pesos a 0 hasta decisión D7 con la línea base que dará `--similitud` post-A2;
volumen (`conocimiento.csv`) sin atajo honesto.

**Estado final**: build solución 0/0 · suite 69 bloques VERDE · sin commits (sesiones
paralelas, regla vigente). PENDIENTES actualizado: A2 reabierto con motivo, F2e nuevo, F3a
refinado con los dos huecos concretos.

### 5. (misma tarde) Hueco nº1 CERRADO + logs nocturnos cruzados con PENDIENTES

Encargo: «realiza el 1, deja el 2 y el 3 en pendientes, revisa si el log de la corrida de ayer
solventa algún punto de pendientes».

- **Hueco nº1 (texto de cota) IMPLEMENTADO**: `DimensionInfo.Text` (param opcional null =
  compatible), captura COM blindada POR COTA en `SnapshotReader` (`dim.Text.Text` try/catch —
  el E_FAIL de cota corrupta degrada a null sin perder la cota), `HasThreadText` público en
  `DimensionClassificationEngine` (anti-divergencia, patrón de `HasToleranceText`), eje
  SEMÁNTICO en `DecisionSignature` (`ToleratedPct`/`ThreadPct`, null = sin texto), métricas
  `decision_toleradas_pct`/`decision_roscas_pct` (peso 0, emitidas SOLO con texto) y eje
  «semántica» condicional en el comparador (ambos lados con texto o se omite). Caso nuevo
  `SemanticaDesdeTexto` en `DraftsmanModelTests`. Los huecos nº2 (A2) y nº3 (F2e mining de
  firmas) quedan en PENDIENTES por orden del usuario.
- **Cruce de los logs nocturnos con PENDIENTES**: (a) **A1 CERRADO** — por-familia terminó
  (Soporte 170,9 ADOPTÓ, resto mantiene; queda solo la decisión ⚡); (b) la corrida de consumo
  `20260723_195041` NO lleva F1a (binario de la mañana: sin «Redundante PODADA», sin
  `.quality.json`/`.adp-execution.json`) → la corrida de validación F1a SIGUE pendiente;
  (c) **medida nueva para la decisión ⚡**: P010 80 con knobs+perfiles (peor que 94 con knobs
  solos) — la sospecha se amplía al perfil de Soporte adoptado; bisección limpia = corrida sin
  `--con-calibracion`; (d) **D2 gana su materia prima**: 72 evaluaciones completas con
  `features.csv` + costes en el log (falta solo el adaptador del Banco 7); (e) checklist
  post-A2+A1: puntos 1 y 3 marcados hechos. Build 0/0, suite verde tras todo ello.

### 6. (mediodía) ⚡ RESUELTA: el usuario ADOPTA la nocturna como base + script de corridas 87ª

- **Corridas-Pendientes.ps1 reescrito (87ª)**: fase 0 simplificada (sin marcador del orquestador
  viejo), paso **A2** tras el build (regenerar los 227 con firma+semántica), **DOS corridas
  consecutivas** — A (`--con-calibracion`, la de la decisión) y B (sin calibración, atribución
  knobs-vs-perfiles) — con jueces y `--metricas` B-vs-A, flag `-SaltarCalibracion` (multi-proyecto
  es el paso de horas). Análisis de P010 nocturna vs 22-jul: el perfil de Chapa compra ESTILO
  (leaders 91→41 mm, cerca del delineante) pagando 10 cruces + 3 jerarquías invertidas — el
  patrón documentado de la 54ª.
- **DECISIÓN DEL USUARIO**: «la nocturna tiene scores más realistas y resultados más óptimos —
  parte de esa». Ejecutado: backup del banco del 20-jul en `backup\` → **`--banco-crear
  output\20260723_195041` (exit 0, 24 planos — P010 base 80)** → referencia del comparador del
  script y de CONTEXTO (§Referencias, §Revalidación) actualizadas a `20260723_195041`. Knobs 79ª
  y perfiles por familia (Chapa 127,2 / Estructura 94,4 / Placa 111,2 / Soporte 170,9) quedan
  VIGENTES como parte de la base. La 1ª corrida F1a se juzgará mantener-o-mejorar desde aquí.
- **Incidencia en las corridas del usuario (en marcha)**: A2 falló 2 veces con
  `0x80080005 CO_E_SERVER_EXEC_FAILURE` al activar el COM de Inventor — diagnóstico: consola
  ELEVADA (DCOM cruza integridades) o Inventor zombi; recomendado relanzar en consola normal
  (`-NoApagar` no necesita elevación). Al relanzar desde consola normal, **A2 exit 0** (~15 min):
  biblioteca de los 227 verificada con `decision_*` (1344 filas), semántica toleradas/roscas (436,
  = 218 planos con texto legible) y `adn_*` (1816) — el comparador y la semántica del delineante
  YA tienen lado de referencia real.

## 87ª-bis tanda (2026-07-24) — PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md: Virtual Drafting Intelligence (fundación)

Encargo: «integra este plan, ejecútalo, lo que no puedas déjalo en pendientes, ajusta el
programa de corridas pendientes si es afectado». Con una corrida F1a del usuario EN MARCHA
(regla 50ª) → todo escrito SIN COMPILAR; build+suite es el paso 0 al terminar la corrida.

**Fundación pura implementada** (ADITIVA; el optimizador y la generación NO cambian):
- **`Core/Drafting/DraftingDecision.cs`** (F1): `DraftingDecision` (decisión POR cota — categoría/
  intención fab-montaje/vista/grupo/orden/importancia/razón/confianza) + `DraftingDecisionSet` +
  `DraftingDecisionExtractor` desde `SheetSnapshot`. Compone motores existentes
  (`DimensionClassificationEngine` para categoría/tags/razón, `SnapshotDimensionChains` para
  grupos, proxy espacial «envolvente lejos del centro» para orden). Real gracias al TEXTO del
  snapshot (87ª). `ReferenceGeometry` (datum real) = campo GATED null v1 (COM fino, §V4/F3a).
- **`Core/Knowledge/DraftingKnowledgeBase.cs`** + **`Core/DecisionMining/DraftingPatternMiner.cs`**
  (F3/F4): el miner generaliza Selection/View/Importance en ámbito Global y Familia (confianza +
  ocurrencias + soporte mínimo 8; `MinConfidence` 0,6 — Principio 1: no aplica patrones dudosos);
  la KB los guarda con evidencia y los sirve por confianza (`OfType`).
- **`Core/BehaviourQA/BehaviourQualityReport.cs`** (F8): envuelve `DecisionComparator` (87ª) y
  evalúa los INDICADORES DE ÉXITO del §10 del plan (selección/referencias ≥95, orden/agrupaciones
  ≥90, global ≥95) — números del documento, no inventados.
- **CLI**: `--decisiones <idw|carpeta>` (F2: escribe `*.decisions.json` por plano vía
  `DrawingFeatureReader.ReadDecisions`, abre Inventor) y `--minar-decisiones <carpeta>` (F3/F4:
  lee los JSON, mina la KB, la imprime — no abre Inventor). Serialización System.Text.Json con
  `JsonStringEnumConverter`. Cadena runnable end-to-end sobre los 227.
- **Tests**: `DraftingModelTests` (extractor: envolvente crítica + tolerada Inspection + grupo por
  valor repetido + datum null; miner: ⌀→Manufacturing Global+Familia, soporte insuficiente = 0
  patrones; QA: idéntico cumple, orden desviado no cumple y aparece en `Failing`).

**GATED con motivo** (PENDIENTES §V): V1 Virtual Drafter (F5 — necesita la KB POBLADA, hoy
cascarón), V2 Documentation Planner v2 + Layout v3 (F6/F7 — cambian la generación → corrida;
F7 = pla_sematica F5), V3 Learning Loop + Calibration 2.0 (F9/F10 — volumen + D7), V4 datum real
(§F.3a). El paso más rentable es **V0: `--decisiones 227_idw`** (~15 min) — enciende F3/F4/F8
sobre datos reales del delineante.

**Script ajustado**: `Corridas-Pendientes.ps1` gana el flag **`-ConDecisiones`** (opt-in, ~15 min)
que tras A2 corre `--decisiones` sobre los 227 + `--minar-decisiones` (dataset F2 + KB F3/F4).
Apagado por defecto para no sumar tiempo a cada corrida.

**Medición contra el delineante (Fase 8/9/§10) — verbo + script nuevos**: el usuario aportó que
tiene los PROYECTOS (.iam) de los 227 planos ya acotados → posible la validación patrón-oro que el
§10 exige (¿cuánto coincide el criterio del generador con el del delineante, plano a plano?).
(1) **Verbo `--comparar-decisiones <generado> <manual>`**: empareja `*.decisions.json` por NOMBRE y
mide el QA de comportamiento por eje + agregado (`BehaviourQualityAnalyzer.Aggregate`, nuevo en
Core con test); escribe `decisiones-coincidencia.csv`. (2) **`tools/corrida_nocturna.ps1`
(87ª-ter)**: hay **227 `.iam` bajo `proyectos3d`, uno por cada `.idw` del delineante** → el script
**descubre los 227** y hace **DOS CORRIDAS por todos los planos: baseline (`--generate`) vs
calibrada (`--generate --con-calibracion`)** para medir si calibrar ACERCA al criterio humano
(delta de coincidencia). Flujo: espera a que Inventor y toda corrida de App terminen → build+suite
→ `--decisiones` sobre 227_idw (ground truth) → [opcional `-Recalibrar`: `--auto-calibrar
--por-familia`] → Pasada 1 y Pasada 2 (cada una: por proyecto genera → `--decisiones` →
`--comparar-decisiones` vs 227_idw, media de coincidencia) → informe con el DELTA
(`COINCIDENCIA_DELINEANTE_NOCHE.md`) → **APAGA el equipo**. Flags: `-Max N`/`-SoloUno` (acotar —
227×2 generaciones es ESCALA DE HORAS/día), `-Recalibrar`, `-SinDataset`, `-NoApagar`,
`-Proyectos <rutas>`. Ambos scripts con BOM UTF-8 (PS 5.1 leía sin BOM como ANSI y el guión largo
en cadenas rompía el parseo; los acentos de las rutas de proyecto también lo exigían).

**Fix de automatización (87ª-ter)**: los scripts pedían pulsar Enter entre pasos. Causa: al final
del flujo `--generate`, `Program.cs` hacía `Console.ReadKey()` («Pulsa una tecla para salir»)
protegido SOLO por `!Console.IsInputRedirected`; los scripts redirigen la SALIDA (`| Out-File`) pero
no la entrada, así que el pause se ejecutaba tras cada generación (corridas A/B, estrategias, y
sería fatal en la nocturna con 227×2). Corregido: la pausa se salta si la entrada O la SALIDA están
redirigidas (`!IsInputRedirected && !IsOutputRedirected`) → en consola interactiva sigue pausando,
en cualquier script encadena solo. Los scripts en sí no tienen `Read-Host`/`pause` (el único
`-Confirm:$false` de `Calibracion-Completa.ps1` justamente desactiva un prompt). ⚠️ El fix vive en
el CÓDIGO: activa en el PRÓXIMO build — la corrida en curso (binario viejo) sigue pausando.

⚠️ SIN COMPILAR (corrida F1a en marcha). Build+suite (bloque 70 `DraftingModelTests`, +caso
`AgregadoDeComportamiento`) = paso 0. Detalle: anexo de PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md.

## 87ª-quater tanda (2026-07-24) — Document Mining (PLAN_ACCION) + review de la corrida F1a

Encargo: integrar/ejecutar `PLAN_ACCION_EVOLUCION_DELINEANTE_VIRTUAL.md` (dejando lo requerido en
pendientes), actualizar doc, y revisar la corrida del terminal del usuario. La corrida ya había
TERMINADO → **build+suite validan todo** (incluido lo que se commiteó SIN CI).

**(1) Document Mining implementado** (la dimensión de VISTAS, complementaria a la de cotas):
- **`Core/Drafting/DocumentFingerprint.cs`** (Fase 1/4): firma del documento desde el snapshot —
  nº vistas, por tipo, iso (`ViewKind.Iso`+nombre), vista principal (área), ocupación de hoja,
  balance H/V, escala modal. Secciones gated (el snapshot no las tipifica → V6).
- **`Core/Drafting/DocumentComparator.cs`** (Fase 11 Document Similarity): coincidencia por aspecto.
- **`DraftingPatternMiner`** ampliado (Fase 6): patrones de DOCUMENTO por familia (uso de iso
  «estructuras 95%/placas nunca», nº vistas típico).
- Cableado ADITIVO: `document_*` en el vector (peso 0), `DocumentFingerprint` en
  `DraftingDecisionSet` (viaja en `*.decisions.json`), `--comparar-decisiones` imprime la Document
  Similarity junto a la §10. Tests `FirmaDeDocumento`+`DocumentSimilarity` en `DraftingModelTests`.
- GATED (PENDIENTES §V/V5-V7): F8 Document Strategy Engine (decide vistas → corrida), F9/F10/F12,
  iso/secciones precisas por COM (cambia `vistas_orto` → corrida), Layout Similarity como 3er informe.
- ✅ **COMPILA 0/0, suite verde (56 bloques al re-contar)** — la corrida ya no estaba viva.

**(2) Review de la corrida del usuario `pendientes_20260724_110500`** (Corridas-Pendientes 87ª,
doble pasada A/B — la PRIMERA corrida F1a real):
- **F1a HECHA** (`output/20260724_112025`): 4 `.adp-execution.json` + 24 `.quality.json` (F1e-1/F1e-4
  validados en corrida real), esquema baseline disparó 8 veces, poda 0 (14142 sin cadenas cerradas),
  estrategias A/B/C corridas (F1e-2). **Resuelve la corrida de validación F1a pendiente.**
- **⚡ ATRIBUCIÓN P010 CERRADA**: corrida B (sin calibración) → **P010 = 94** vs banco 80; con
  calibración (A) → 80. El 80 lo causa el **PERFIL de Chapa**, no los knobs ni F1a (confirma la 54ª).
- **REGRESIÓN NUEVA F1a en estructuras** (A0 en PENDIENTES): E01 98→85, **E03 96→91 con 3 errores
  `cobertura-union`** — el **esquema BASELINE** de F1a deja tramos de unión sin cota (mismo en A y B
  → no es la calibración). Acción: REVERT `EnableBaselineScheme=false` o corregir
  `StructurePositionPlanner`. Banco NO regenerado (regla conservadora, jueces exit 1).

Detalle: anexo de PLAN_ACCION_EVOLUCION_DELINEANTE_VIRTUAL.md + MAPA_RESULTADOS_NOCHE.md.

## 87ª-quinquies tanda (2026-07-24) — EVOLUCION_IDES_REMANENTE + documentación delineanteVirtual

Encargo: integrar/ejecutar `EVOLUCION_IDES_REMANENTE.md` (IDES→capa de ingeniería, Delineante
Virtual→capa documental, unión por Policy Engine), colocar lo faltante en pendientes, revisar lo que
ya existe y documentarlo.

**(1) Revisión "qué de IDES ya existe" + documentación**: creada la carpeta
`documentacion/delineanteVirtual/` (5 volúmenes, README maestro, plantilla, Volumen I completo,
índices II-V) y **`delineanteVirtual/IDES_EN_EL_SISTEMA.md`** — el mapeo del 21-jul («casi todo
aspiracional») quedó OBSOLETO: hoy existen la ontología (`EngineeringOntology`), el grafo
(`ProductGraphEngine`+`DocumentationGraph`), **casi todos los Specialized Planners** (View/Detail/
Dimension/Table/Leader/Layout, reales en `Core/Layout/`), el Semantic QA (`SemanticQualityRules`+
`FunctionalQualityRules`), un Behaviour QA nuevo, la explicabilidad (`DecisionReportEngine`) y el
versionado (`QualityVersioning`).

**(2) EVOLUCION_IDES_REMANENTE ejecutado** (puro/aditivo, build 0/0, suite verde):
- **`Core/Knowledge/Policy.cs`** (§6/§8): `Policy` (Id/Domain/Context/Conditions/Decision/Probability/
  Confidence/Priority/Origin/Evidence/Occurrences/Version/State) + `PolicyRepository` (OfDomain/
  Resolve) + `PolicyExtractor.FromKnowledgeBase` (patrones→políticas; View→Document, resto→Drafting;
  excepciones = políticas de baja frecuencia `Provisional`, §2 — no un módulo aparte).
- **`Core/BehaviourQA/BehaviourScore.cs`** (§9): consolida Document + Drafting + Layout Similarity
  (media de ejes DISPONIBLES, null≠0); cableado en `--comparar-decisiones`. Cierra la consolidación
  de PENDIENTES V7.
- Ya existían: Engineering Graph (§3 = `ProductGraphEngine`), Engineering Intent (§4 embrión =
  `EngineeringIntentEngine`). Test `PoliticasYBehaviourScore`.
- **GATED (PENDIENTES §I1-I5)**: Engineering Reasoning pleno (principal/secundaria), Policy Engine
  pleno (fusiona todo→DecisionContext, consume en generación → corrida), evidencia por plano +
  persistencia JSON, Behaviour Learning/Learning Loop (volumen), Layout Similarity en el score.

**(3) PENDIENTES**: §I (IDES remanente), §H (docs de detalle del Delineante Virtual, ~60-90 →
escritura), «Recomendación vigente» actualizada a 87ª-quater. ✅ COMPILA 0/0, suite 56 bloques verde.
Detalle: anexo de EVOLUCION_IDES_REMANENTE.md.

**(4) §A0 CONFIRMADO (corrida `20260724_125403`)**: `--generate` del 14142 + `--banco` con el revert
del baseline activo → **veredicto OK, "todo igual o mejora" (1 mejora, 23 iguales)**. E01 vuelve a
98, E03 a 96 (0 marcadores baseline), P010 94 (sin calibración, mejora sobre banco 80). Cierra la
regresión F1a de estructuras Y valida que poda+BOM+DSO (sin baseline) no regresan. El banco NO se
regeneró (la confirmación es sin calibración, el banco vigente es con calibración — decisión de
referencia pendiente, ver §A0). Con esto quedan RESUELTOS de PENDIENTES: knobs⚡, A1, A2, corrida F1a,
atribución P010, §A0. Vivo: V0 (dataset), V5/I2 (strategy/policy engines, gated), C1 (delineante),
H/I docs.

## 87ª-sexies tanda (2026-07-24) — implementar lo construible de PENDIENTES sin corrida

Encargo: «implementa lo que puedas ya». De PENDIENTES §I, dos puntos eran puros/construibles hoy:
- **I5 (Layout Similarity, cierra V7) HECHO**: `DimensioningDna` viaja en `DraftingDecisionSet.Layout`
  (calculado en el extractor); **`Core/Drafting/LayoutComparator.cs`** compara el ADN por aspecto
  (cadenas/encadenado/baseline/dirección/posición-texto/radiales); cableado en `--comparar-decisiones`
  → el **Behaviour Score queda COMPLETO con sus 3 ejes** (Document + Drafting + Layout). Test `LayoutSimilarity`.
- **I1 (Engineering Reasoning) HECHO**: `Core/Rules/EngineeringReasoningEngine.cs` — clasifica piezas
  Principal/Secundaria por GRADO de conectividad en el `ProductGraph` (tercio superior) o función
  portante (Estructura/Elevación); **no decide cotas/vistas/layout** (§4 del plan IDES remanente).
  Test `EngineeringReasoning`.
- Fix menor: `DraftingModelTests` necesitaba `using ...Core.Models` (ComponentType) — Core.Tests está
  FUERA de la .sln, por eso el build de la solución no lo detectaba.
- **GATED sin cambio**: I2 (Policy Engine pleno → corrida), I3 (evidencia por plano + JSON), I4
  (Learning Loop → volumen). ✅ COMPILA 0/0, suite 56 bloques verde. Detalle: EVOLUCION_IDES_REMANENTE.md anexo.

## 87ª-septies tanda (2026-07-24) — «realiza V0/I2/V5/I3/I4/V4» + doc

Encargo: realizar esos pendientes. Criterio: **construir todo el código puro** y **gatear la
ACTIVACIÓN de lo que cambia la generación calibrada** (activar a ciegas provocó las regresiones de
P010/baseline). Hecho, build 0/0, suite 56 verde:
- **I2/V5 — Policy Engine**: `Core/Knowledge/PolicyEngine.cs` — fusiona el `PolicyRepository` en un
  `DecisionContext` explicable (cada decisión cita su política) por familia+función. PURO; el
  CONSUMO en generación (que la salida se decida desde el DecisionContext) queda GATED a corrida (§I2).
- **I3 — evidencia por plano + persistencia**: `FamilyDecisionSet.Name` enhebrado por el miner →
  `DraftingPattern.Evidence` (nombres de plano); `--minar-decisiones` escribe `politicas.json`.
- **I4 — Learning Loop**: `Core/Knowledge/LearningLoop.cs` — `Incorporate` (plano humano→re-minar→
  políticas) + `DescribeChange` (qué aprendió). MECANISMO listo; la mejora la da el VOLUMEN.
- **V4 — datum v1**: `DraftingDecision.ReferenceGeometry` = cara izquierda/derecha/inferior/superior
  por posición del ancla respecto a la vista (PURO, sin COM). El datum funcional fino (mecanizada vs
  corte) sigue gated a geometría 3D.
- Tests: `PolicyEngineYLearning` (+ ajuste del datum en `ExtractorDeDecisiones`); fix de colisión de
  Id de política (antecedentes `uso-isometrica`/`numero-vistas` + Id con familia).
- **V0 LANZADO en background** (`--decisiones 227_idw`): produce el dataset real de decisiones con el
  binario nuevo (cada `.decisions.json` ahora lleva Document + Drafting + **Layout** + **datum**) —
  enciende Behaviour QA de 3 ejes y las políticas con evidencia real sobre los 227.
⚠️ Mientras V0 corre no se compila (regla 50ª). Detalle: EVOLUCION_IDES_REMANENTE.md anexo (estado por §).

## 87ª-octies tanda (2026-07-24) — Virtual Drafter + guardia Inventor en TODOS los verbos batch + V0 completado

- **V0 COMPLETADO (227/227, exit 0)**: `--decisiones` sobre los 227 produjo el dataset real (cada
  `.decisions.json` con Document+Drafting+**Layout**+**datum**). `--minar-decisiones` sobre él →
  **knowledge base + 63 POLÍTICAS reales** (`politicas.json`): Linear→Manufacturing (100 %, 3716
  casos, 163 planos de evidencia), Angular→Assembly (100 %), patrones por familia
  (Estructuras/Tolvas/Depósitos/Diseño mecánico). La cadena de aprendizaje funciona end-to-end sobre
  datos reales del delineante.
- **Virtual Drafter v1 (Vol III FASE 9)**: `Core/VirtualDrafter/VirtualDrafter.cs` —
  `VirtualDrafterEngine.Plan(repo, familia, función)` → `DraftingPlanRecommendation` (Document +
  Drafting) desde las políticas, cada recomendación con su política de respaldo. PURO; el CONSUMO en
  generación sigue GATED (§I2 — el único ⛔ que cierra el círculo). Test `VirtualDrafterPlan`.
- **GUARDIA de Inventor en TODOS los verbos batch (encargo del usuario)**: `--features` y
  `--decisiones` pasan a usar `InventorJobRunner.RunResilient` (health-check + guardia de memoria +
  relanzamiento y reintento por plano), igual que `--referencias-crear` ya hacía. Así ningún lote se
  queda a medias por una muerte de Inventor bajo COM sostenido (INVENTOR_BUGS §RPC). Los scripts la
  heredan (llaman a estos verbos). Fix: clase `VirtualDrafterEngine` (evitar namespace==clase).
- ✅ COMPILA 0/0, suite 56 bloques verde. Estado del sistema: la inteligencia del Delineante Virtual
  (mining→políticas→Virtual Drafter→Behaviour QA de 3 ejes) COMPLETA en Core sobre datos reales; el
  único pendiente que cierra el círculo es que la GENERACIÓN consuma la recomendación (I2, corrida).

**PRIMER BEHAVIOUR SCORE REAL (87ª-octies, generado vs delineante)**: al medir la corrida
`20260724_125403` contra los 227 con `--comparar-decisiones` afloró un BUG (no estaba en pendientes):
los planos GENERADOS llevan prefijo de posición (`03.03_14142-...`) y los manuales no → 0 casaban
por nombre. **ARREGLADO**: normalización que quita el prefijo `^\d+(\.\d+)*[_ ]+` en ambos lados.
Con el fix, la PRIMERA medición §10 real (6 planos casados del 14142):
**Behaviour 80 % · Document 63 % · Drafting 91 % · Layout 87 %** — el acotado ya coincide MUCHO
(orden/referencias/semántica/vistas 100 %; selección 84 %, agrupaciones 65 %); lo que más se aleja
es la organización del documento (63 %). Es la medida que el sistema entero se construyó para dar.
El fix beneficia también a `corrida_nocturna`/`Corridas-Pendientes` (usan el mismo verbo).

## 87ª-nonies tanda (2026-07-24) — I2 CABLEADO (consumo gated) + flujo completo en los scripts

Encargo: «realiza I2» + «que Corridas-Pendientes y corrida_nocturna cubran el flujo completo de
calibración y aprendizaje».
- **I2 cableado (gated OFF)**: `Core/VirtualDrafter/PolicyConsumption.cs` — `PolicyConsumption`
  (recomendación→`DocumentPolicyOverride`: iso sí/no + notas) + `PolicyConsumptionGate`
  (`EnableConsumption=false` + `Policies`). La generación (Program.cs) CARGA `politicas.json` de la
  raíz al arrancar; `DrawingCreator` LOGuea la recomendación del delineante virtual por componente
  (aditivo, salida IDÉNTICA). `--minar-decisiones` ahora escribe `politicas.json` también en la RAÍZ
  (canónica para la generación) → el flujo mina→genera es automático. La APLICACIÓN (que cambie
  vistas/cotas) va tras `EnableConsumption=true` = **decisión de corrida** (protocolo F1a). Test
  `PolicyConsumption`. El mecanismo I2 está COMPLETO; solo falta el interruptor validado por corrida.
- **Scripts al flujo completo**: `Corridas-Pendientes.ps1` (calibración: A2→features→auto-calibrar→
  F1a→banco/validación/métricas + Behaviour QA vs delineante + `-ConDecisiones` produce
  `politicas.json`); `corrida_nocturna.ps1` (aprendizaje: decisiones delineante→minar→políticas→
  generar 2 pasadas→Behaviour Score de 3 ejes). Ambos con la guardia de Inventor (verbos batch).
- ✅ COMPILA 0/0, suite 56 verde. Con esto **el círculo del Delineante Virtual está cerrado en
  código**: aprende (63 políticas)→recomienda (Virtual Drafter)→la generación lo carga y explica; lo
  único pendiente es ENCENDER la aplicación (corrida). Primer Behaviour Score real: 80 %.

## 87ª-decies tanda (2026-07-24) — Document Strategy Engine + aplicación de I2 (para la nocturna)

Encargo: «realiza los dos cambios y documéntalos para usarlos en la corrida nocturna».
- **Document Strategy Engine v1** (`Core/VirtualDrafter/DocumentStrategyEngine.cs`): decide
  `IncludeIsometric` y `RecommendedViewCount` desde las políticas de DOCUMENTO por familia
  (`uso-isometrica`, `numero-vistas`). `FamilyFromPath` deduce la familia de la ruta del `.iam`.
- **Aplicación de I2** (`PolicyConsumptionGate.EffectiveViews`): sobrescribe `IncludeIsometric` del
  perfil con la decisión aprendida, SOLO con el consumo ACTIVO. Punto de inyección único y seguro:
  `DrawingLayoutHelpers` (donde `ViewIntentPlanner.FilterAllowed` recibe `profile.Views`). Con el
  consumo OFF (default) devuelve el perfil TAL CUAL → **salida IDÉNTICA** (garantizado por test).
- **CLI `--con-delineante`** (con `--generate`): activa `EnableConsumption=true` + fija la familia.
- **`corrida_nocturna.ps1`**: flag **`-ConDelineante`** → 3ª pasada (calibrada + `--con-delineante`)
  que mide el DELTA de Behaviour Score vs la calibrada — así se VALIDA si consumir el conocimiento
  acerca al delineante antes de adoptarlo. + param `-Evaluaciones` (calibración más profunda) y más
  cobertura de familias (87ª-nonies).
- **Aviso honesto documentado**: la política de iso depende de la detección de iso (V6/E7 imprecisa
  hoy); el nº-de-vistas es más fiable. Doc de detalle: `delineanteVirtual/vol3_inteligencia/04_DOCUMENT_STRATEGY_ENGINE.md`.
- Test `DocumentStrategyYConsumo` (decisión + FamilyFromPath + EffectiveViews ON/OFF con reset del
  gate). ✅ COMPILA 0/0, suite 57 bloques verde. Sigue gated: ACTIVAR por defecto = corrida (§I2/E2).

## 87ª-undecies tanda (2026-07-27) — Fold-in del ROADMAP (Context/Evidence/Explainability) a main

Con Inventor CERRADO (ventana válida, regla 50ª), los 5 ficheros validados en el worktree
`wt/roadmap-delineante` (87ª — ver contexto_ausente.md) pasaron al árbol principal:
`Core/Rules/EngineeringContextEngine.cs` (Context Engine, 7 ejes), `Core/Knowledge/EvidenceRepository.cs`
(evidencia consultable por decisión/familia/plano), `Core/VirtualDrafter/DrafterExplainer.cs`
(informe_decisiones + diagnóstico + políticas + evidencias), + tests `EngineeringContextTests`/
`EvidenceAndExplainTests`. ✅ build sln 0/0, suite verde. Cierra el pendiente [Fold-in].

## 87ª-duodecies tanda (2026-07-27) — PLAN v3 (14 fases): Decision Graph + Strategy Library + Strategy Miner + Plan Profesional

Encargo: «revisa si contexto/arquitectura van alineados con este plan y de ser así ejecútalo».
Alineación VERIFICADA (el plan es la 3ª variante del linaje; guardado con anexo en
PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v3.md). De las 14 fases, 8 ya existían bajo otro nombre o
estaban decididas; los 4 huecos PUROS se implementaron (nada cambia la generación):
- **F2 Decision Graph** (`Core/Drafting/DecisionGraph.cs`): `DecisionGraphBuilder` proyecta un
  `DraftingDecisionSet` en el grafo Hoja→Vista→Datum→Grupo→Decisión→Motivo (datums y motivos
  deduplicados; consultable con `OfKind`/`Out`).
- **F6 Dimension Strategy Miner** (`Core/DecisionMining/DimensionStrategyMiner.cs`): secuencia
  típica de CATEGORÍAS por familia (orden = primer `DimensionOrder`; confianza = acuerdo de pares).
- **F3 Professional Strategy Library** (`Core/Knowledge/ProfessionalStrategyLibrary.cs`):
  estrategia por familia (iso/nº vistas desde políticas Document + datum mayoritario + secuencia F6)
  — «estrategias, no métricas».
- **F12 Professional Planning Engine** (`Core/VirtualDrafter/ProfessionalPlanningEngine.cs`): el
  PLAN PROFESIONAL (recomendación explicable: iso/vistas/datum/orden/acotado + diagnóstico del
  EngineeringContext), compuesto de lo existente. Que el Layout SOLO ejecute el plan = gated (I2/E2/E3).
- Tests: `ProfessionalPlanTests` (3 bloques). GATED con motivo: F5 learner (volumen D4), F7
  prioridades (señal no observable en .idw terminado), F9 imitar estética (pesos D6/D7), F11
  Knowledge Graph unificado (aditivo, tanda propia), F13 pleno (volumen D1).
✅ COMPILA sln 0/0 (-warnaserror), suite verde (60 bloques: +Context, +Evidence, +PlanProfesional).
SIN commits (regla). Watchdog de diálogos añadido a corrida_nocturna.ps1 (misma sesión, ver §arriba).

## 87ª-terdecies tanda (2026-07-27) — PENDIENTES ejecutables + PIPELINE F1-F3 + A2 + A5

- **§F9 CLI del conocimiento**: verbo **`--explicar <familia> [--funcion F]`** (politicas.json →
  `EvidenceExtractor.FromPolicies` → `DrafterExplainer` → informe_decisiones; EN VIVO: 12 decisiones
  para Estructuras citando hasta 170 planos) + `--minar-decisiones` persiste **evidence.json** y
  **estrategias.json** junto a politicas.json.
- **§F8 Professional Knowledge Graph** (`Core/Knowledge/ProfessionalKnowledgeGraph.cs`): unifica
  ProductGraph + EngineeringContext + DecisionGraph + políticas («contiene/comprende/documenta/
  gobierna»), consultable.
- **§A5 humo CI.ps1** (Inventor cerrado): build 0/0 · suite verde · banco OK (P010 MEJORA a 94 vs 80
  esperado) · validación destapó A2.
- **§A2 re-medido**: `DefaultMaxCost` 320→**440** (peor caso aceptado 424,9 + ~3%, mismo criterio
  que el 320 histórico; biblioteca regenerada puntuando `adn_*`/`decision_*`). Validación tras el
  ajuste: **TODO OK (87 pass, 0 fail, 1 skip)**.
- **PIPELINE F1-F3** (PLAN_PIPELINE_EXTRACCION_CONOCIMIENTO_PROFESIONAL.md, anexo completo):
  `Core/Knowledge/RepositoryIndexer.cs` (crawler+clasificador+índice, puro) + verbo **`--indexar`**
  (EN VIVO: 5 proyectos, 2514 ficheros, 253 planos → indice-repositorio.csv). 12 de 16 fases ya
  existían/hechas; gated: F6 PDF vectorial (dependencia externa), F10/F11 (lector COM).
✅ build sln 0/0, suite verde (60 bloques), Validation TODO OK. SIN commits.

## 87ª-quaterdecies tanda (2026-07-27) — Capa de INFERENCIA del pipeline (fases 6-12)

Encargo: ampliar el PLAN_PIPELINE con las fases 6-12 («compilador de conocimiento») y ejecutarlas.
- **F6+F7** (`Core/Knowledge/KnowledgeInferenceEngine.cs`): `InferredRule` (la condición REFUERZA la
  decisión de la familia: lift sobre la base) + `StrategyException` (la condición la CAMBIA:
  «normalmente cara-derecha, PERO con toleradas → cara-izquierda»). Condiciones observables v1
  (patron/roscas/toleradas), umbrales documentados (0,7/0,15/3).
- **F10** (`Core/Knowledge/KnowledgeValidator.cs`): auditoría de políticas con las 5 preguntas del
  plan → Aceptada/Provisional/Rechazada + comprobaciones explicadas (contradicciones incluidas).
- **F11** (`Core/VirtualDrafter/ProfessionalRecommendationEngine.cs`): recomendación RAZONADA por
  caso — capas política→regla→excepción, la más específica gana, cada valor con su motivo.
- GATED con motivo: F8 secuencia temporal (no observable en .idw → §C1), F9 query masiva multi-plano
  (pendiente §F), F12 cableado automático (volumen §D1 + corrida).
- Tests: `KnowledgeInferenceTests` (3 bloques). ✅ build sln 0/0, suite verde (61 bloques). SIN commits.

## 87ª-quindecies tanda (2026-07-27) — Multi-fuente: Quality Filter + Source Manager + Knowledge Fusion

Encargo: EngineeringDL como FUENTE de proyectos (no de conocimiento), tres niveles de políticas,
Quality Filter, procedencia y fusión con consenso. Ejecutado lo puro:
- **Quality Filter**: `ProjectIndex.QualityScore/QualityVerdict` en el índice (los planos son la
  fuente de aprendizaje: 40 puntos; un STEP suelto → Descartar). En `--indexar` + CSV.
- **Source Manager**: `Policy.Source` (default DelineanteEmpresa, retro-compatible) +
  `PolicyRepository.OfSource/Sources`; `PolicyExtractor.FromKnowledgeBase(kb, source)`.
- **Niveles Master/External**: `--minar-decisiones --fuente <corpus>` estampa la procedencia y NO
  escribe el politicas.json de la raíz (`--sin-raiz` lo fuerza). Verificado en vivo: raíz INTACTA.
- **Knowledge Fusion Engine** (`Core/Knowledge/KnowledgeFusionEngine.cs`): decisión ganadora por
  soporte total, confianza ponderada, consenso Alto/Medio/ÚnicaFuente/Contradicción, alternativas
  con su fuente, y `OnlyIn` (qué hay en un corpus que el otro no tiene). Verbo
  `--fusionar-politicas` — en vivo: 63+10 → 68 decisiones, 5 consenso Alto, 0 contradicciones.
- GATED: crawler/downloader web de EngineeringDL (acción/decisión del usuario); promoción del
  consenso a canon (Validated, nivel 3) = decisión con medida.
- Tests: `KnowledgeFusionTests` (3 bloques). ✅ build sln 0/0, suite verde (62 bloques). SIN commits.

## 87ª-sexdecies tanda (2026-07-27) — PDME: Documentation Mining (aprender sin el CAD)

Encargo: integrar el PLAN_PDME (aprender de TFG/memorias/planos PDF sin CAD). Ejecutado lo puro:
- **`Core/DocMining/ProfessionalDocumentationMiner.cs`**: `MemorySemanticEngine` (texto de memoria →
  normativa ISO/UNE/DIN/EN/ASME+GD&T, procesos fabricación/montaje, materiales, empresa, perfil
  docente), `ProfessionalProjectScorer` (pesos del plan; el ejemplo oficial da 105/Aceptar; sin
  planos → Descartar), `DocumentationDecisionSnapshot` y `DocumentationKnowledgeMiner` (→ políticas
  Manufacturing con Source, fusionables con el conocimiento Inventor).
- **CLI `--evaluar-documentacion <carpeta> [--fuente]`**: score por proyecto + CSV + politicas.json
  del corpus (raíz JAMÁS tocada). En vivo: sintético → 105/Aceptar → 3 políticas RIUNET.
- GATED con motivo: F1/F3 crawler-downloader universitario (= F14, acción del usuario), F5 lectura
  vectorial de planos PDF (dependencia PDFium/MuPDF, decisión B), F7 pleno (por qué esas vistas =
  F5), validación documental fina (F5 + volumen).
- Tests: `ProfessionalDocMiningTests` (3 bloques). ✅ build sln 0/0, suite verde (63 bloques). SIN commits.

## 87ª-septdecies tanda (2026-07-27) — F16+F17: crawler universitario + lectura real de PDF

- **F17 (PDF real)**: dependencia **UglyToad.PdfPig 1.7.0-custom-5 (MIT, managed)** en
  Infrastructure — `PdfVectorReader` (PDF → modelo neutro `PdfPageContent`; paths por acceso
  dinámico, texto por página; escaneados = sin señal) + `Core/DocMining/PdfDrawingAnalyzer` (PURO:
  cajetín por densidad en esquina, vistas por clusters de rejilla 8×8, escalas/secciones/normas por
  regex). `--evaluar-documentacion` ya LEE los PDF (texto de memorias + análisis de planos).
- **F16 (crawler)**: `Core/DocMining/DocumentationCrawler` (parser DSpace 7 + PreScore por
  metadatos, PURO) + verbos **`--descubrir-documentacion`** (consulta REST a RIUNET/UPCommons →
  `documentacion-candidatos.csv`) y **`--descargar-documentacion`** (vía pública de bitstreams +
  fallback API; firma %PDF obligatoria — el HTML de embargo/login se descarta).
- EN VIVO: RIUNET devolvió 8 TFG reales (7 Candidato, pre-score 105 el mejor); descarga probada
  (los 2 ítems probados estaban EMBARGADOS → aviso limpio, sin ficheros corruptos).
- Tests: +2 bloques en `ProfessionalDocMiningTests` (análisis vectorial sintético, parser+prescore).
- RESIDUAL: muchos TFG de RIUNET están embargados/login (la tasa de descarga útil depende del
  repositorio; UPCommons por probar) · PDF escaneados sin OCR = sin señal (fuera de alcance).
✅ build sln 0/0, suite verde (63 bloques). SIN commits.

## 87ª-octodecies tanda (2026-07-27) — Primera COSECHA real (UPCommons) + detección por contenido

- Descarga de los candidatos ≥80 del CSV (UPCommons): 1 TFG REAL bajado («prensa de dos rodillos»,
  16,8 MB, 320 págs); el resto embargado (la firma %PDF los descartó limpiamente).
- PdfPig leyó el TFG entero: 11 escalas reales, sección B-B, 23 normas DIN/ISO/EN extraídas.
- **Detección por CONTENIDO en el scorer** (los TFG son UN pdf combinado sin nombres descriptivos):
  planos = cajetín/vistas vectoriales O ≥2 escalas/≥1 sección por texto; memoria = ≥2000 chars.
  El TFG pasa de Descartar(0) a **Revisar(55)** — honesto: sin empresa colaboradora no llega a 60.
✅ build 0/0, suite 63 verde. SIN commits. Staging real: C:\...\Camarasa\TFG_staging.

## 87ª-novodecies tanda (2026-07-27) — Cosecha por FAMILIAS + registro COSECHA_DOCUMENTAL.md

- `--descargar-documentacion` gana **`--familia <F>`** (acumula en `TFG_staging\<Familia>\`).
- Descubrimientos por familia (Estructuras/Tolvas/Depositos/DisenoMecanico × RIUNET+UPCommons):
  corpus REAL hoy = 1 TFG completo (briquetas, DisenoMecanico); el resto EMBARGADO (esperado) o
  con pocos ≥80 en consultas nicho (Tolvas: material en franja Revisar).
- INCIDENCIA documentada: CSV de candidatos bloqueado por proceso externo → candidatos viejos
  contaminaron la descarga (4 duplicados; deduplicados). Regla: cerrar el CSV antes de descubrir.
- **COSECHA_DOCUMENTAL.md** nuevo: estado por familia + realidad de embargos + receta de acumulación.
- PENDIENTE nuevo (propuesta del usuario, §F17): procedencia ENRIQUECIDA por política (empresa/
  proyecto/universidad/ProfessionalScore como campos consultables — hoy: Source + Evidence + score
  en Description) y consultas «¿qué políticas vienen de EMPRESAS vs universidades?» — sustrato listo
  (OfSource/Fusion), campos nuevos = tanda propia.
✅ build 0/0, suite 63 verde. SIN commits.

## 87ª-vicies tanda (2026-07-27) — PCTKE (conocimiento de FORMACIÓN) + re-cosecha limpia

- **PCTKE** (`Core/DocMining/TrainingKnowledgeEngine.cs`): clasificador de docs de formación +
  extractor de REGLAS por patrones prescriptivos (ejemplo del plan validado: funcional-primero +
  ISO 129) + consolidación multi-fuente (0,75/0,90/0,98) + Contradiction Engine (conflicto marcado,
  fuera del canon) + conversión a políticas (Origin=formacion, Global). Verbo
  **`--aprender-formacion`**. Tests en ProfessionalDocMiningTests. GATED: crawler de formación,
  parser estructural (capítulos/figuras), corpus real (licencias = compra del usuario), inglés.
- **Re-cosecha SIN contaminación** (Excel cerrado): Tolvas 9 candidatos ≥20 (todos embargados),
  **Depositos 12 candidatos → 4 ficheros REALES** (hangar sismorresistente 103 MB, amoniaco
  Sagunto 4,6 MB…). El corpus real crece: DisenoMecanico 1 + Depositos 4.
✅ build 0/0, suite verde (63 bloques). SIN commits.

## 87ª-unvicies tanda (2026-07-27) — LIMPIEZA DOCUMENTAL: planes absorbidos eliminados

Revisión de TODOS los .md de documentacion/ contra el estado actual. **Criterio**: un plan se
elimina SOLO si todas sus fases están HECHAS o su residuo vive ya en PENDIENTES (nada se pierde:
los anexos de ejecución quedan registrados en este HISTORIAL y en ARQUITECTURA).
- **Curación de PENDIENTES previa al borrado**: F9 PdfVectorExtractor BORRADO (HECHO 87ª-septdecies,
  PdfPig); F14 reescrito (crawler DSpace HECHO — queda solo la descarga manual GrabCAD por login);
  TRASPASADOS los 2 residuos que no estaban: **F19 lector SolidWorks** (API/licencia, decisión B) y
  **F20 Validation Framework documental** (paths PDF finos + volumen). Foto actualizada (suite 63,
  4 fuentes de conocimiento).
- **15 planes ELIMINADOS** (absorbidos): PLAN_CALIBRACION_AUTOMATICA (ejecutado entero, 54ª),
  plan_calibracion_nocturna (vive en corrida_nocturna.ps1), PLAN_EVOLUCION_DELINEANTE_VIRTUAL
  v1/v2/v3, PLAN_ACCION_EVOLUCION_DELINEANTE_VIRTUAL, EVOLUCION_IDES_REMANENTE, PLAN_PIPELINE_
  EXTRACCION_CONOCIMIENTO_PROFESIONAL, PLAN_PDME_DOCUMENTATION_MINING, PLAN_PCTKE_TRAINING_
  KNOWLEDGE, contexto_ausente, delineante, evolucion, evolucion_documental, optimizador.
- **CONSERVADOS**: los 4 protegidos (CONTEXTO/ARQUITECTURA/PENDIENTES/HISTORIALES) + referencia
  viva: INVENTOR_BUGS (semántica COM), METRICAS_INVENTARIO, MAPA_RESULTADOS_NOCHE (registro),
  COSECHA_DOCUMENTAL (registro vivo del corpus), siguientes.txt y subcarpetas IDES/ y
  delineanteVirtual/ (sin tocar).
- Nota: enlaces a los planes borrados en textos históricos de CONTEXTO/HISTORIAL quedan como
  referencias de época (el contenido pervive en los anexos copiados aquí).

## 87ª-duovicies tanda (2026-07-27) — delineanteVirtual/ actualizado al estado presente

- **Nuevo `delineanteVirtual/00_ESTADO_ACTUAL.md`** (AUTORITATIVO): las 4 fuentes de conocimiento
  operativas con sus verbos y corpus real, el inventario completo de motores implementados (con
  rutas), y la regla de resolución («si otro doc contradice, manda este; lo pendiente SOLO en
  PENDIENTES.md»).
- **README raíz → v2.0 VIGENTE**: enlace al estado autoritativo, tabla de volúmenes corregida
  (Vol II TODO implementado incl. Policy Extraction; Vol III todo como RECOMENDACIÓN, consumo
  gated I2/E2), lista de verbos CLI completa; retirada la referencia al MASTER_DOCUMENTATION_PLAN
  absorbido.
- **Banner de VIGENCIA en los 22 documentos restantes** (vol1-vol5, IDES_EN_EL_SISTEMA, plantilla):
  remite a 00_ESTADO_ACTUAL.md ante cualquier contradicción — los detalles históricos quedan
  legibles sin poder inducir a error.

## 87ª-tervicies tanda (2026-07-27) — 5 fuentes fiables: NTRS integrada + registro FUENTES_PROYECTOS

- **NASA NTRS integrado**: `--descubrir-documentacion ... --repositorio nasa` (API pública
  /api/citations/search; parser `ParseNtrsSearch` puro) + **pre-score bilingüe** (machine/mechanism/
  assembly/drawing/manufactur… junto al vocabulario ES).
- **FUENTES_PROYECTOS.md** nuevo: registro de las 5 fuentes con su modo de acceso — #1 Autodesk Edu
  (LOGIN, ¡trae .idw = valor pleno!), #2 SolidWorks Edu (login + §F19), #3 Siemens NX (login),
  #4 NTRS (API HECHA; NIST/DTIC §F22), #5 RIUNET/UPCommons (HECHAS; UPM EPrints §F22).
- PENDIENTES: +F21 (portales con login) +F22 (APIs restantes). Ejecución de extracción lanzada
  sobre las automatizables (NASA + RIUNET + UPCommons). ✅ build 0/0, suite 63 verde. SIN commits.

## 87ª-quatervicies tanda (2026-07-27) — Fuente #1 Autodesk: ruta local verificada, ZIPs correctos identificados

- Ruta local `C:\Users\Public\Documents\Autodesk\Inventor 2027\Samples\` verificada: desde 2020+
  NO trae modelos (solo el HTML «Where are my samples»). El usuario extrajo el ZIP de PUNCHTOOL
  (4,4 MB, 16 .ipt de punzones de chapa, 0 .iam/.idw) → censado y DESCARTADO con razón por el
  Quality Filter (calidad 20): sin planos no hay decisiones que minar.
- **ZIPs CORRECTOS identificados** (página oficial de Autodesk Support, los que traen «assembly
  AND drawing»): ⭐ Inventor 2022 Sample Files.zip (~480 MB, paquete completo, compatible 2027) +
  Car_Seat + Fishing_Rod + Inkjet_Printer_Prototype + BrewMain-Drawing-ModelState. SIN valor:
  Punchtool/RubikCube (sin plano), Jet_Engine (solo ensamblaje).
- Cadena lista al descargar: --indexar (Aceptar con planos>0) → --decisiones → --minar-decisiones
  --fuente AutodeskEdu → --fusionar-politicas (criterio OFICIAL Autodesk vs las 63 del delineante).
- Credenciales: OFRECIDAS por el usuario y RECHAZADAS (prohibido manejarlas; además los samples
  correctos son descarga pública sin login).

## 87ª-sexvicies tanda (2026-07-27) — Plan de Afinación con Datos Reales: integrado + F1 ejecutada

Plan OPERATIVO del usuario (sin .cs nuevos) integrado con anexo en PLAN_AFINACION_DATOS_REALES.md.
Ejecutado lo automatizable: `tools/Verificar-Samples.ps1` (F1.2) + `Samples/INVENTARIO.md` (F1.3
cumplida — con el hallazgo de que el grep de cotas del plan da falso negativo en .idw binarios; la
prueba real es la extracción COM ya hecha: 42/42, 277 obs.). F3 con evidencia parcial (lectura COM
sin crash); F2/F4-F7 = usuario (acotar, corridas, nocturnas de knobs, GrabCAD). Checklist y árbol
de decisión del plan vigentes. ✅ build 0/0, suite 63 verde. SIN commits.

## 87ª-septvicies tanda (2026-07-27) — Corridas-Pendientes: anexo + tope 12h + watchdog de diálogos

`tools/Corridas-Pendientes.ps1` ampliado (sintaxis PS validada, 0 errores; BOM UTF-8 restaurado
también en corrida_nocturna — PS5.1 lee sin-BOM como ANSI y rompe):
- **`-MaxHoras 12`** (tope GLOBAL): `Run-App` no lanza ningún paso pasado el límite — lo OMITE y lo
  deja anotado en las decisiones; el flujo cae limpio hasta `Apagar` (nunca más una noche infinita).
- **Watchdog de DIÁLOGOS** (job `wd-dialogos`): cada 45 s cierra (WM_CLOSE) las ventanas #32770
  (diálogos modales de error) que pertenezcan a Inventor — un plano problemático ya no bloquea la
  noche. `-SinWatchdog` lo desactiva; se detiene en `Apagar`.
- **Fases del ANEXO del Plan Afinación**: F3 stress-test (`--generate` del .iam mayor de Brewmain/
  Fishing Rod/Inkjet, exit anotado por proyecto) + F4 calibración por familia vs
  `Samples\acotados\*.idw` (12 evals, SALTADA con aviso si F2 del usuario aún no existe) — antes de
  la corrida F1a de siempre; después jueces, decisión de banco, docs y APAGADO (ya existía).
Comando: `powershell -NoProfile -ExecutionPolicy Bypass -File tools\Corridas-Pendientes.ps1`
(por defecto: 12 h máx, watchdog ON, apaga al terminar).

## 88ª tanda (2026-07-28) — Análisis de la nocturna Corridas-Pendientes (14:34→06:50, tope 12h OK)

- **F3 stress-test (anexo)**: Brewmain ✅ exit 0 · Fishing Reel ✅ exit 0 · **Inkjet CRASH
  0xC00000FD (stack overflow) en `AssemblyReader.ReadAssemblyTree`** — el stress-test cumplió su
  función: primera geometría que rompe el lector (jerarquía 11 iam anidados). → INVENTOR_BUGS +
  PENDIENTES F23 (fix mínimo iterativo). F4 saltada (sin acotados, correcto).
- **A2 re-regenerada**: biblioteca 227 con `decision_*`+semántica (15:42) → re-medir umbral 440
  cuando corra la validación.
- **Calibración (fases previas del script)**: Tolva re-adoptó Eje 96,9/Soporte 68,7 (coherente con
  el finde); Deposito **ADOPTÓ Placa (coste 87,1)** — nueva. Chapa/Estructura se mantienen.
- **El tope de 12 h FUNCIONÓ**: omitió la 3ª calibración y el F1a (anotado), ABORTÓ controlado y
  APAGÓ. La validación F1a+jueces+banco quedó SIN ejecutar → próxima noche con
  **`-SaltarCalibracion`** (la calibración ya está hecha) para ir directo a la validación.
- Sin commits. Perfiles/biblioteca modificados en árbol (backups en backup\).

## 88ª-bis tanda (2026-07-28) — Plan de cambios sugeridos (4 puntos) + F23 diagnosticado y preparado

Plan acordado, por valor/riesgo: (1) **F23** fix del stack overflow — diagnóstico AFINADO leyendo
`AssemblyReader.ReadAssemblyTree`/`ReadOccurrenceRecursive`: 11 niveles de anidación no agotan una
pila → el culpable probable es un CICLO de referencias (A⊃B⊃A) en el sample Inkjet; fix mínimo
diseñado = límite de profundidad 64 + guarda de ruta visitada en el camino actual (aviso en log, no
crash). **Bloqueado por regla 50ª** (Inventor abierto, PID 12756): se aplica+valida en cuanto se
cierre (~3 min). (2) Re-stress de Inkjet: lo hace la nocturna. (3) Validación F1a+banco de las
adopciones (Soporte 10/Eje/Placa 87): nocturna con `-SaltarCalibracion -SaltarEstrategias` (~2 h).
(4) Re-medición del umbral 440 con la biblioteca A2 nueva: tras el banco. Sin código tocado (regla
respetada); documentación al día.

## 88ª-ter tanda (2026-07-28) — PLAN_MEJORA_LECTOR: los 3 cambios de código, especificados

«El cerebro creció más que los ojos»: plan de mejora del LECTOR con anclas concretas — C1 F23
(depth-limit 64 + guarda de ciclo en `ReadOccurrenceRecursive` L219, aditivo), C2 V6/E7
(`ClassifyView` con `ViewType` COM real → Iso/Section; gated E7, regenera biblioteca/banco; ataque
directo al eje Document 63 %), C3 F.3a (ancla→arista/cara real → `ReferenceGeometry` de verdad;
desbloquea Referencias §10/F1/F10-pipeline). Un cambio por corrida. SIN aplicar aún: Inventor
abierto (regla 50ª) — C1 listo para el momento del cierre.

## 88ª-quater tanda (2026-07-28) — C1/F23 APLICADO (sin compilar, orden del usuario)

`AssemblyReader.ReadOccurrenceRecursive`: +`depth` (corte >64 con aviso) + `currentPath` (guarda de
CICLO por camino actual, con unwind al salir del subensamblaje — ramas hermanas legítimas intactas);
log por Console (la clase no tenía logger); propagación `depth+1` en la recursión. ADITIVO:
jerarquías sanas idénticas. ⚠️ SIN COMPILAR (Inventor abierto, orden explícita del usuario): la
VALIDACIÓN queda en el primer build (CI.ps1 al cerrar Inventor, o la Fase 1 de la nocturna, que
aborta limpio si algo falla). C2 (V6/E7) y C3 (F.3a) NO aplicados a propósito: cambian métricas del
generador → aplicarlos ANTES del banco pendiente contaminaría la validación de esta noche (regla
«un cambio por corrida»); siguen especificados en PLAN_MEJORA_LECTOR.md para su tanda propia.

## 88ª-quinquies tanda (2026-07-28) — PLAN_VALIDACION_CRITERIO creado + filtro E ejecutado

Del análisis del usuario («cerrar el ciclo de validación»): plan de 5 prioridades + 5 filtros A-E
en PLAN_VALIDACION_CRITERIO.md. EJECUTADO hoy lo no-gated: **filtro E (coherencia de políticas)**
— `--explicar` sobre Estructuras/Tolvas/Depositos: **12 decisiones respaldadas por familia**, todas
con política+evidencia citadas; contradicciones: 0 (la fusión 63+18 AutodeskEdu ya lo confirmó) →
**luz verde para encender --con-delineante cuando el banco de la nocturna esté en verde** (paso 4).
Resto del plan: #2 nocturna -SaltarCalibracion -SaltarEstrategias (usuario, esta noche; valida
también C1) → #3 re-umbral 440 → #4 delta --con-delineante → #5 bisección P010 (Chapa,
EnableComfortDepth=false). Inventor abierto: nada compilado (regla 50ª).

## 88ª-sexies tanda (2026-07-28) — Corrida analizada: C1 REVERTIDO (protocolo «si empeora, revertir»)

Corrida 09:11 (-SaltarCalibracion): Brewmain ✅ · Fishing ✅ · A2 ✅ (biblioteca regenerada) · pero
**Inkjet SIGUIÓ crasheando (0xC00000FD) Y la corrida F1a del 14142 crasheó IGUAL — regresión NUEVA
introducida por C1** (el 14142 jamás había fallado; las trazas alternan entre las DOS sobrecargas de
`ReadOccurrenceRecursive` → el parche creó un bucle entre ellas o no cubrió el camino real).
**ACCIÓN: C1 REVERTIDO** (`git checkout AssemblyReader.cs`), build 0/0 + suite verde verificados.
F23 REABIERTO en PENDIENTES con el aprendizaje: el fix exige leer el fichero COMPLETO (todas las
sobrecargas y llamadas) y validarse con build+stress ANTES de cualquier nocturna — no aplicar a
ciegas. El banco de las adopciones (A0b) sigue SIN respuesta → repetir nocturna tras el fix bueno,
o lanzarla SIN samples (el F1a del 14142 con el código revertido vuelve a funcionar).

## 88ª-septies tanda (2026-07-28) — Corridas-Pendientes: SIN apagado por defecto

Por orden del usuario: el apagado del equipo pasa a ser OPT-IN — por defecto el script termina SIN
apagar (log «Fin SIN APAGAR»); apagar exige el flag explícito **`-Apagar`** (el viejo -NoApagar
queda inerte por compatibilidad). Sintaxis validada (0 errores).

## 88ª-octies tanda (2026-07-28) — FASE I FABRICACIÓN: plan integrado (con corrida en curso, sin compilar)

Decisión de rumbo: el aprendizaje se CENTRA en planos de FABRICACIÓN de pieza; montaje/conjuntos/
estructuras APLAZADOS a Fase II/III (marcados ⏸ en PENDIENTES A3/E4, no borrados). Mapeo completo
en PLAN_FASE_FABRICACION.md: las 7 fases del plan ya EXISTEN en el sistema (fuentes, clasificación,
--decisiones, DecisionGraph/PKG, StrategyLibrary, miner, Behaviour QA); los deltas nuevos quedan
como F25 (filtro --solo-fabricacion, exige build → corrida libre) y F26 (fichas FAB-NNNNNN, script
PS). Estructura del dataset CREADA: Dataset\Fabricacion\{9 procesos}. Coherencia señalada: la
palanca en validación (A2c --con-delineante) es EXACTAMENTE el corazón de Fase I (acotado de pieza).
NADA compilado (corrida del usuario en marcha, regla 50ª).

## 88ª-nonies tanda (2026-07-28) — Criterio Fase I afinado: .ipt=pieza / .iam=Fase II

Observación del usuario mirando la ejecución: la corrida trabaja sobre .ipt Y .iam. Aclarado y
documentado: (1) la corrida ACTUAL es de VALIDACIÓN (banco F1a) y DEBE generar el proyecto entero;
(2) el alcance Fase I aplica al APRENDIZAJE, y su criterio pasa a ser la EXTENSIÓN del modelo
(**.ipt sí / .iam no**) — mejor que la señal globos/BOM. F25 rediseñado: `--decisiones` registrará
`ModelExtension` en el decision set y `--minar-decisiones --solo-fabricacion` filtrará a .ipt
(fallback: emparejar nombre con .ipt/.iam vecino). Sin código (corrida en marcha).

## 88ª-decies tanda (2026-07-28) — F25 evoluciona: de filtro a PARTICIÓN (dos aprendizajes)

Propuesta del usuario adoptada: dos corpus separados — .ipt→politicas-fabricacion.json (canon Fase
I) y .iam→politicas-montaje.json (capturado pero aparcado, Fase II). Mejor que filtrar: no se
pierde conocimiento Y corrige la mezcla actual (políticas de familia promediando pieza+conjunto).
Consumo por tipo de plano vía PolicyConsumptionGate. Diseño en PENDIENTES F25 y PLAN_FASE_FABRICACION;
implementación al liberarse el build.

## 88ª-undecies tanda (2026-07-28) — F25 v3: TRES aprendizajes (fabricación / conjunto / montaje)

Refinamiento del usuario adoptado: dentro de .iam conviven DOS documentos con criterio propio —
conjunto/despiece (globos+BOM) y montaje/acotado (posicionamiento) — como ya refleja el propio
generador (_Acotado vs despiece). F25 pasa a partición TRIPLE con captura completa desde el primer
minado y consumo solo-fabricación en Fase I. Señales: ModelExtension + globos del snapshot
(fallback: convención de nombre; si el snapshot no los captura → primera ampliación del lector en
Fase II). Documentado en PENDIENTES/PLAN_FASE_FABRICACION.

## 88ª-duodecies tanda (2026-07-28) — F25-fallback + F26 EJECUTADOS (con la corrida en marcha, sin build)

Implementado todo lo implementable de PENDIENTES/plan sin tocar binarios:
- **F25 fallback OPERATIVO** (`tools/Particionar-Dataset.ps1`): 227 decisiones del delineante
  particionadas por modelo emparejado en proyectos3d → **131 fabricación (.ipt) · 68
  conjunto/montaje (.iam) · 28 sin modelo**. Minados ambos corpus con fuente propia (sin tocar la
  raíz): **politicas-fabricacion.json (64 políticas, fuente FabricacionPiezas)** — el PRIMER canon
  puro de Fase I — y **politicas-montaje-conjunto.json (91, ConjuntoMontaje, aparcado Fase II)**.
- **La partición demuestra su valor**: fusión fabricación↔conjunto = 46 criterios compartidos ·
  **61 EXCLUSIVOS de un corpus** · 0 contradicciones — el conocimiento mezclado diluía 61 criterios.
- **F26 CERRADO** (`tools/Generar-Fichas-Fabricacion.ps1`): 97 fichas FAB-000001..097 con
  familia/cotas/toleradas/vistas/iso → Dataset\fichas-fabricacion.csv.
- F25 nativo (COM: ModelExtension + globos, y consumo por tipo de plano) queda en PENDIENTES para
  corrida libre; los 28 «sin_modelo» se resolverán con esa señal.

## 89ª tanda (2026-07-28) — A0b/A2b CERRADOS: banco en verde y REGENERADO; adopciones VALIDADAS

Corrida 10:34→11:06 (COMPLETADO, sin apagar): build 0/0+suite · A2 biblioteca (versionada
v20260728) · Corrida A (F1a+calibración): **--validacion exit 0 Y --banco exit 0 (24/24)** ·
Corrida B (sin cal): banco OK, P010=94 · Behaviour 80% (63/91/87). **DECISIÓN AUTOMÁTICA del
script: ambos jueces verdes → BANCO REGENERADO desde la F1a — nueva referencia.** Las adopciones
(Soporte 10 · Eje · Placa 87) quedan VALIDADAS. A2b satisfecho de facto: la validación pasó entera
con umbral 440 sobre la biblioteca nueva. → SIGUIENTE: A2c (--con-delineante) LANZADA.

## 89ª-bis tanda (2026-07-28) — A2c MEDIDA: --con-delineante DELTA = 0 (neutro, sin riesgo)

Corrida 11:08 del 14142 con --con-calibracion --con-delineante + decisiones + comparación vs 227:
**Behaviour 80% · Document 63% · Drafting 91% · Layout 87% — IDÉNTICO a la calibrada (DELTA 0)**.
Lectura honesta: el único punto de aplicación hoy (override de ISO del perfil) coincide con lo que
el perfil ya hacía en este proyecto → salida igual. Conclusión: encender EnableConsumption es
INOCUO pero INERTE con un solo punto; para mover el Behaviour hacen falta (1) más puntos de
aplicación (nº-vistas) y (2) **el consumo del corpus PURO de fabricación por tipo de plano = F25
nativo** (los 64 de politicas-fabricacion.json vs las 63 mezcladas actuales), más (3) C2/E7 para
el eje Document (63%, el freno real). ⭐I2 actualizado en PENDIENTES con la medida. A2c cerrado.

## 89ª-ter tanda (2026-07-28) — Detección de fin de corrida: autopsia + centinela FIN.marker

Autopsia honesta de los fallos de detección: 2 veces sin vigilante armado (corridas del usuario,
sin visibilidad de sus procesos) y 1 vez vigilante ciego por ENCODING (log UTF-16 del Out-File
default de PS5.1 vs grep ASCII — el «[A2C] FIN» estaba, con bytes nulos intercalados). ARREGLO
ESTRUCTURAL: ambos scripts nocturnos escriben ahora **FIN.marker** (fichero vacío, inmune a
encodings) al terminar — los monitores pasan a vigilar EXISTENCIA de fichero (test binario) con
respaldo de «procesos muertos sin marcador». Regla nueva: logs de procesos propios siempre con
-Encoding utf8 explícito. Sintaxis PS validada (0 errores).

## 89ª-quater tanda (2026-07-28) — Plan de validación: 4/5 CERRADOS; F25 nativo en espera de build

PLAN_VALIDACION_CRITERIO actualizado con las medidas: #1 F23 (revert documentado, reabierto con
diseño), #2 nocturna VERDE+banco regenerado, #3 umbral 440 con margen, #4 A2c delta 0 — solo queda
#5 (bisección P010/Chapa, decisión B4 del usuario). 00_ESTADO_ACTUAL con la foto del día. **F25
nativo BLOQUEADO por Inventor abierto** (regla 50ª): primera acción al cerrarse — ModelExtension en
el decision set + partición nativa en --minar + consumo por tipo de plano (el paso que convierte el
delta 0 en delta positivo).

## 89ª-quinquies tanda (2026-07-28) — F25 NATIVO v1: partición integrada en el miner

Con Inventor cerrado (confirmado por el usuario): (1) `DraftingDecisionSet.ModelExtension` (campo
aditivo null-compatible); (2) `--minar-decisiones --modelos <raíz>` puebla la extensión por nombre
y PARTICIONA nativamente: además del corpus mezclado, escribe **politicas-fabricacion.json** (fuente
FabricacionPiezas) y **politicas-montaje-conjunto.json** (ConjuntoMontaje). ✅ build 0/0, suite
verde. EN VIVO sobre los 227: mezclado 63 · **fabricación 131 planos→42 políticas** · conjunto/
montaje 68→49 · 28 sin modelo (los resolverá la señal COM). Un solo comando produce ya los tres
repositorios. Residual en PENDIENTES F25-residual: señal COM + split globos + CONSUMO por tipo de
plano (el paso del delta>0). Los scripts fallback (Particionar-Dataset) quedan como herramienta.

## 89ª-sexies tanda (2026-07-28) — Limpieza de planes + F25-c: CONSUMO del corpus de fabricación

(1) Revisión de los 4 planes de ejecución vivos: residuo único traspasado (C0: acotar 5 samples) —
todo lo demás ya vivía en PENDIENTES — y los 4 ELIMINADOS (VALIDACION_CRITERIO, MEJORA_LECTOR,
AFINACION_DATOS_REALES, FASE_FABRICACION; cierres en HISTORIAL). (2) **F25-c IMPLEMENTADO**:
`PolicyConsumptionGate.FabricacionPolicies` — si el corpus puro existe, las PIEZAS lo consumen EN
VEZ del mezclado; `--minar-decisiones` (maestro) escribe politicas-fabricacion.json también en la
RAÍZ y `--generate` lo carga. ✅ build 0/0, suite verde; minado real: raíz con canon mezclado (63)
+ FABRICACIÓN (42). El delta>0 se mide con la próxima corrida `--con-delineante` (ahora sí con el
corpus puro). Gate OFF por defecto = salida idéntica, como siempre.

## 89ª-septies tanda (2026-07-28) — Corrida F25-c + incidente de RUTA RELATIVA (resuelto)

- **Corrida F25-c COMPLETA** (`output/20260728_114346`): primera generación de la historia con el
  corpus PURO consumiéndose — log: «Corpus FABRICACIÓN cargado: 42 política(s) (F25-c)» + consumo
  ACTIVO familia 14142.
- **INCIDENTE en la medición**: `--decisiones` falló 0/24 con E_INVALIDARG (0x80070057) y el runner
  resiliente relanzaba Inventor por cada reintento (el «se abre y se cierra todo el rato» que vio el
  usuario). Diagnóstico por DISCRIMINADOR: plano de la corrida VIEJA con binarios nuevos → también
  falla con ruta RELATIVA, funciona 1/1 con ABSOLUTA → **causa raíz: `Documents.Open` COM exige
  ruta ABSOLUTA**; el script desatendido pasaba `output\<ts>` relativo. El build F25 EXONERADO.
- Falsa alarma previa del monitor (PowerShell anidado en bash → «0 procesos») corregida con
  comprobación pura tasklist.
- ACCIONES: regla nueva en INVENTOR_BUGS (rutas siempre absolutas hacia COM; mejora candidata:
  `Path.GetFullPath` en los verbos batch) · medición RELANZADA con rutas absolutas + centinela FIN
  + monitor nuevo. Resultado del Behaviour F25-c: pendiente del cierre de la medición.

## 89ª-octies tanda (2026-07-28) — Medición F25-c: 28/28 leídos · Behaviour 80% (delta 0 CONFIRMADO)

Medición relanzada con rutas absolutas: **28/28 decisiones extraídas** (el lector, perfecto) →
comparación vs 227: **Behaviour 80% · Document 63% · Drafting 91% · Layout 87% — delta 0 también
con el corpus PURO**. CONCLUSIÓN AFINADA (dos mediciones coinciden): el cuello de botella NO es la
CALIDAD del conocimiento (mezclado vs puro da igual) sino la SUPERFICIE DE APLICACIÓN — hoy solo se
aplica IncludeIsometric, y esa decisión coincide con el perfil en el 14142. El delta>0 exige:
(1) aplicar **nº-vistas** (RecommendedViewCount, el siguiente punto robusto — E2 parcial),
(2) **C2/E7 vistas reales** (el eje Document 63% también está limitado por la MEDICIÓN imprecisa de
iso/secciones). ⭐I2 actualizado: consumo inocuo demostrado 2 veces; adopción aplazada hasta tener
superficie que mueva el número. El día cierra: banco nuevo VERDE, F25 completo (partición+consumo),
2 mediciones limpias, 3 incidentes resueltos y documentados (C1-revert, encoding, ruta relativa).

## 89ª-nonies tanda (2026-07-28) — F27 CERRADO: blindaje Path.GetFullPath en verbos COM

--decisiones/--features/--referencias-crear normalizan la ruta a ABSOLUTA al entrar. Build 0/0,
suite verde; retest con la MISMA ruta relativa del incidente: 1/1 OK. El E_INVALIDARG del 28-07 es
irrepetible por construcción.

## 89ª-decies tanda (2026-07-28) — SEGUNDO punto de aplicación: nº-VISTAS aplicado (E2-parcial)

El paso 1 del plan post-delta-0: (1) `ProfileViewsConfig.MaxViewCount` (aditivo, null=sin tope);
(2) `ViewIntentPlanner.FilterAllowed` aplica el tope con prioridad honesta (la ISO cae primero,
después las últimas del planner — su orden ya es importancia); (3) `EffectiveViews` aplica también
`RecommendedViewCount` de la política numero-vistas (la señal ROBUSTA). Gate OFF = perfil tal cual
(garantizado por test `NumeroDeVistasAplicado`, con restauración de estado del gate). ✅ build 0/0,
suite verde. Además: PENDIENTES gana la sección **G. INACTIVOS con motivo** (petición del usuario:
todos los interruptores apagados, su evidencia y su condición de encendido). LISTO para la 3ª
medición: misma corrida --con-delineante — ahora con DOS decisiones aplicándose.

## 89ª-undecies tanda (2026-07-28) — 3ª MEDICIÓN: Behaviour 80% (delta 0 ×3) — diagnóstico FINO

Corrida 121821 (iso + nº-vistas aplicándose) → Behaviour 80% · 63/91/87, idéntico. VERIFICACIÓN:
el corpus PURO no tiene política numero-vistas para la familia 14142 (o su Global coincide con lo
que el generador ya produce) → la superficie nueva NO llegó a discrepar del perfil en ESTE proyecto.
**Conclusión de triple evidencia**: en el 14142, conocimiento y generador calibrado YA COINCIDEN en
todo lo que las políticas capturan — el 20% restante vive en lo que AÚN no es política (secciones/
detalles/escala; agrupaciones 65% y selección 84% son los ejes con hueco real) y en la MEDICIÓN
imprecisa del documento (E7). PRÓXIMAS palancas, en orden: (1) **C2/E7 vistas reales** (mejora
política Y medición del Document 63%), (2) medir nº-vistas sobre una familia DISCREPANTE
(Estructuras: política vistas=4 vs planner con 5+), (3) políticas de secciones/detalles cuando E7
las haga medibles. La adopción de EnableConsumption queda como decisión trivial (inocua ×3) pero
sin valor hasta que una política DISCREPE. Documentado; sin más corridas hoy.

## 90ª tanda (2026-07-28) — C2/E7 «VISTAS REALES» IMPLEMENTADO (falta su corrida) + planes PLS/Profesor registrados

Ejecución del handoff SIGUIENTE_SESION_C2E7.md. **(1) C2/E7 CÓDIGO COMPLETO**: `ViewKind.Section`
nuevo (JSON por nombre → aditivo seguro para los decision sets); `SnapshotReader.ClassifyView`
tipifica por COM real — sección por `kSectionDrawingViewType` (=10503, verificado por REFLEXIÓN
sobre el interop sin abrir Inventor) e ISO por CÁMARA (`Camera.ViewOrientationType` kIso* +
respaldo geométrico Eye→Target con las 3 componentes de igual magnitud, tolerancia 15%; blindado
→ Ortho). `DocumentFingerprint.SectionCount` REAL (era 0 gated) + clave `document_seccion_count`
en el vector con peso 0 EXPLÍCITO en `SimilarityWeights.Default` (sin la entrada, tras regenerar
la biblioteca puntuaría sola con el default 1,0) + `FromVector` retrocompatible; el evaluador ADP
empareja Section↔Section (limitación v1 eliminada). VERIFICADO pre-implementación (lección del
revert C1): los usos del snapshot en `PartDimensionPipeline` solo leen `Bounds` → la GENERACIÓN
no cambia; `ContextMetrics` del emparejamiento (vistas_total/detalle) intactas → FindNearest no
se mueve; cambia SOLO la medición (vistas_orto/otras, escala_principal donde la mayor «orto» era
sección/iso, fingerprint, decisiones minadas). **(2) Regla 50ª respetada con Inventor ABIERTO**
(PID 10284): build+suite en COPIA AISLADA del árbol (scratchpad, robocopy sin bin/obj) —
✅ **build 0/0 (0 advertencias) y suite exit 0 (63 bloques)**; los binarios de main NO se
tocaron. Tests nuevos: sección en `FirmaDeDocumento` (DraftingModelTests) y Section↔Section
ejecutada/ausente en `EvaluadorAdp` (QualityMetricsFrameworkTests). **LO PENDIENTE = las
consecuencias E7** (PENDIENTES §E7 + cabecera del handoff): con Inventor cerrado, compilar en
main → `Corridas-Pendientes.ps1 -SaltarCalibracion -SaltarEstrategias` → biblioteca/banco si
jueces verdes → re-medir umbral 440 → RE-MINAR políticas → 4ª medición `--con-delineante`.
**(3) DOS PLANES ESTRATÉGICOS del usuario registrados** (PENDIENTES §🧠):
PLAN_PROFESSIONAL_LEARNING_SYSTEM.md (base de decisiones + CBR, 5 niveles mapeados contra lo
existente, reparto 60/20/20) y PLAN_PROFESOR_DELINEANTE.md (fase 2: el proceso de aprendizaje —
ficha de clase, plan de acotación mental, patrones con %, ExceptionMiner causal, votación de
expertos, aprender del error). SIN commits (orden del usuario pendiente).

## 90ª-bis tanda (2026-07-28) — PLS-4a + Profesor P1/P2/P4/P6 v1 (Core/Learning, puro)

Encargo «mientras, ve ejecutando los planes de pendientes». Implementado lo PURO sin corrida de
los dos planes registrados en la 90ª, en la capa nueva **`Core/Learning/`**: (1) **`DrawingCase`**
— el CASO formal del CBR (`PieceClass` ficha de clase v1: familia+extensión+contexto observable;
`AcotationPlan` con señales NEGATIVAS `UnusedStandardViews`); (2) **`AcotationPlanReconstructor`**
(P2): decisiones → plan mental (vista principal por concentración, datums por moda de
`ReferenceGeometry`, esquema desde la firma, composición del fingerprint C2/E7 con respaldo para
JSON antiguos); (3) **`CaseLibrary`** (PLS-4a): `FindSimilar` top-N determinista (familia dura +
FRONTERA de extensión .ipt/.iam — mismo contrato que `proposito_montaje` — + contexto relativo) y
`Vote` (P6: votación por aspecto; sin señal = no vota, jamás «no»); (4) **`PlanPatternMiner`**
(P4): patrones POR FAMILIA con % y soporte (MinSupport=8, confianza ≥75%) + `Exceptions()` que
aísla los discrepantes (antesala del ExceptionMiner P5, cuya causa geométrica sigue gated a
PLS-3). SIN consumo en la generación (gate E2 intacto) — salida idéntica por construcción.
✅ Build 0/0 (0 advertencias) y suite exit 0 con bloque nuevo `CaseLibraryTests` (62→63 bloques
impresos) — en COPIA AISLADA otra vez (Inventor sigue abierto, regla 50ª). Al usuario se le entregó el
comando de la corrida E7 (`tools\Corridas-Pendientes.ps1 -SaltarCalibracion -SaltarEstrategias`,
con Inventor CERRADO). SIN commits.

## 90ª-ter tanda (2026-07-28) — Verbo `--casos` + documentación sincronizada; corrida E7 EN MARCHA

(1) **CORRIDA E7 LANZADA POR EL USUARIO** (`Corridas-Pendientes.ps1 -SaltarCalibracion
-SaltarEstrategias`, logs `pendientes_20260728_125856`, Inventor relanzado por el script): main
quedó compilado por el propio script al arrancar — desde aquí, ningún build en main hasta que
termine (la copia aislada sigue siendo el banco de pruebas). (2) **Verbo CLI `--casos <carpeta>
[--modelos <raíz>] [--solo-fabricacion]`** (App, sin Inventor — despacho junto a los modos puros):
lee los *.decisions.json (familia = subcarpeta, MISMA convención que --minar-decisiones, mismo
fallback F25 de extensión por --modelos), construye la biblioteca de casos
(`AcotationPlanReconstructor`) y mina los PATRONES DE PLAN con excepciones aisladas →
`casos.json` + `patrones-plan.json` junto al dataset; la raíz y la generación NO se tocan.
✅ Build 0/0 (0 advertencias) + suite exit 0 en la copia aislada. (3) **Documentación al día**:
CONTEXTO Actualización 90ª, ARQUITECTURA §2.1 (verbo) + §3.6 (nota C2/E7) + §3.6d nueva
(Core/Learning), anexos de ejecución en ambos planes, PENDIENTES §🧠 con el avance. Al cierre de
la corrida: leer sus RESULTADOS AUTOMATICOS en PENDIENTES + FIN.marker, re-minar políticas
(`--minar-decisiones ... --modelos ...`) y 4ª medición `--con-delineante`; primer uso real del
verbo nuevo: `--casos <dataset> --solo-fabricacion` sobre los 131. SIN commits.

## 90ª-quater tanda (2026-07-28) — PRIMERA BIBLIOTECA DE CASOS REAL: 227 casos, 18 patrones de plan

`--casos C:\...\227_idw --modelos C:\...\proyectos3d` (binario de la copia aislada, exit 0; la
corrida E7 del usuario seguía corriendo en main sin interferencia): **227 casos** (131 fabricación
/ 68 conjunto-montaje / 28 sin extensión — VALIDA la partición F25 por una vía independiente) →
`casos.json` + `patrones-plan.json` en el dataset. **18 patrones descubiertos** (soporte ≥8,
confianza ≥75%), primeros números de oficio a nivel de PLAN: Estructuras acota desde
`cara-izquierda` (75% de 36) y en CADENA (84% de 62); Tolvas en cadena (82%); `usa-detalle = no`
dominante en TODAS las familias (82-95%) con las excepciones NOMINADAS plano a plano — la lista
de trabajo del ExceptionMiner (P5). ⚠️ Lectura honesta: iso/sección al «100% no» viene de decision
sets PRE-E7 (el lector viejo no los tipificaba) — señal real tras re-extraer los 227 con el
binario E7 (`--decisiones`, COM) cuando la corrida termine y decida el banco. Diseño mecánico
además concentra su acotación en `VISTA1` (82% de 11). SIN commits.

## 90ª-quinquies tanda (2026-07-28) — PLAN_ALIGNMENT_ENGINE registrado (pares .ipt↔.idw como activo central)

Tercera entrega estratégica del usuario, registrada como fase 3 del ciclo PLS→Profesor:
**PLAN_ALIGNMENT_ENGINE.md**. Tesis: el activo son los PARES problema→solución (.ipt↔.idw, 131 de
fabricación ya emparejados por F25), no el volumen de PDFs — **doctrina de inversión nueva**
(extractor excelente sobre pares > 50.000 planos sin trazabilidad; la cosecha F14/F16/F21/F22
baja de prioridad relativa). La pieza nueva, el **Alignment Engine** («¿qué entidad del modelo
corresponde a cada elemento del plano?»), se mapea honestamente como la concreción de F24+F10
(filas de PENDIENTES enlazadas al plan para no duplicar seguimiento) con materia prima COM ya
validada (curva→EdgeProxy→ocurrencia, EdgeKey en el snapshot, rosca por CreatedByFeature) y una
HIPÓTESIS que decide el diseño: `Intent.Geometry` = null se midió en cotas RECUPERADAS — las
MANUALES del delineante probablemente lo exponen → **paso A0 innegociable: miniproyecto COM**
sobre 2-3 pares reales antes de construir nada. Fases A0-A4 con gates; el consumo final sigue
E2. Desbloquea al ejecutarse: F8 (lo omitido SÍ es observable con el par), P5 del Profesor
(causa geométrica de excepciones) y la ficha de clase completa (P1 con features). SIN commits.

## 90ª-sexies tanda (2026-07-28) — E9 vistas mínimas (motor puro HECHO) + E10 cotas alejadas (registrado)

Dos peticiones del usuario sobre el comportamiento del generador en fabricación, tratadas con la
disciplina de gated-a-corrida (la corrida E7 seguía en marcha; nada tocó main):
(1) **E9 — VISTAS MÍNIMAS**: «empezar con menos vistas y crecer según necesidad; si todas las
cotas caben en una vista, solo esa + isométrica». Hoy la rejilla planta SIEMPRE iso+4 ortogonales
(`PlanPartGrid`). HECHO el motor de DECISIÓN puro: `Core/Layout/MinimalViewPlanner.cs`
(`Decide(uso por vista, cotas sin vista, ejes sin cubrir)` → vistas necesarias,
`SingleViewSufficient`, `NextViewToGrow` en orden Frontal→Lateral→Superior→Trasera; la iso NUNCA
se toca) + `MinimalViewPlannerTests` (bloque nuevo). Cableado diseñado fase a fase en
**PLAN_VISTAS_MINIMAS.md** (vuelta 0 reducida + crecimiento en la escalada existente, flag
`EnableMinimalViewStart` OFF, corrida propia tras cerrar el ciclo E7 — el banco regresará por
composición y se juzga con jueces + --con-delineante). La evidencia minada (nº-vistas del
delineante, patrones --casos) empuja en la misma dirección. ✅ Build 0/0 + suite verde (copia
aislada) con el bloque nuevo.
(2) **E10 — COTAS/RADIOS ALEJADOS al reorganizar**: registrado en PENDIENTES con las palancas
EXISTENTES (DisplacementCostPerCm 12, LeaderLengthHighCost 700, ComfortDepth, LeaderCostFactor
por perfil, migración a detalle >40 mm del delineante) y el protocolo de calibración con medida
(D6/66ª: números inventados degradan) — experimento por knob/por familia tras el ciclo E7.
SIN commits.

## 90ª-septies tanda (2026-07-28) — PLAN_SCORES_JERARQUICOS registrado (el JUEZ del ciclo de planes)

Cuarta entrega estratégica del usuario: **PLAN_SCORES_JERARQUICOS.md** — separar el juicio en 4
scores con preguntas distintas (Normativo hard con LISTA de violaciones · Fabricación «el gran
olvidado» · Similitud profesional —el único que aprende de verdad— · Layout) y decisión
JERÁRQUICA sin promedios (la normativa no compite con el estilo: FILTRA; el 0.2·ISO+0.8·estilo
aprobaría un ISO 60). Mapeo honesto: **el armazón ya existe** — QualityMetricsModel/Collector
(86ª-quater) es multinivel y su hard-gate-evaluator está SIN gates a propósito: este plan es su
doctrina; Normativa = reclasificar checks existentes; Manufacturing = agregar señal dispersa
(fun-*, cobertura, datums) con la pregunta «¿permite inspección?»; Similitud = SimilarityEngine+
Behaviour+CaseLibrary; el árbol de N planes = generalización del DSO y coincide con pla_sematica
F5 (Layout solo organiza). Fases J1-J5 con su CUÁNDO: J1 informativo tras cerrar el ciclo E7;
J2 gate normativo tras corrida limpia (no gatear deuda a ciegas); J3 tras Alignment A2 (cobertura
por feature); J4/J5 con E2/PLS-4b. Score oficial del banco INTACTO hasta J2 (decisión de banco
con corrida propia). Referenciado en PENDIENTES §🧠 como fase 4. SIN commits.

## 90ª-octies tanda (2026-07-28) — J1 EJECUTADO: desglose jerárquico de scores (aditivo)

A la pregunta «¿se puede realizar algo de esto ya?» — SÍ, la fase J1 del plan recién registrado,
porque es aditiva pura (y no entra en binarios hasta el próximo build de main, post-corrida E7):
**`Core/Quality/HierarchicalScores.cs`** — `HierarchicalScoreEngine` clasifica las incidencias
EXISTENTES del QA en los 3 ejes (Normativa: duplicados/redundancia/consistencia-geometrica/
fuera-de-hoja/tabla-colocacion · Fabricación: cobertura/cobertura-union/acotacion-general/fun-*/
sem-* · Layout: resto y toda categoría DESCONOCIDA — conservador: lo no clasificado jamás
filtra), emite `NormativeViolations` como LISTA (formato del plan) y el veredicto jerárquico
(DESCARTAR con violación normativa aunque el resto brille / PENALIZAR con hueco de fabricación /
VÁLIDO → comparar con el delineante). Cableado ADITIVO en `PartDrawingBuilder` tras el
diagnóstico (QA completo): Estadísticas `score_normativo`/`score_fabricacion`/`score_layout` —
calculados llamando al **Rescore OFICIAL sobre las incidencias de cada eje** (misma tabla de
penalizaciones: ningún número inventado, doctrina D6) — + `veredicto_jerarquico` +
`violaciones_normativas`. Score oficial, banco y geometría INTACTOS. Tests
`HierarchicalScoresTests` (bloque nuevo). ✅ Build 0/0 (0 advertencias) + suite exit 0 en la
copia aislada (la corrida E7 del usuario seguía en marcha). El eje 4 (similitud profesional) no
sale de incidencias: ya vive en coste/Behaviour/CaseLibrary. J2-J5 quedan gated según el plan.
SIN commits.

## 90ª-nonies tanda (2026-07-28) — Corrida E7 1ª pasada: RPC hang + BUG del script (F1a al Inkjet) ARREGLADO

La corrida E7 (12:58→14:11) dejó: build 0/0 + suite verde EN MAIN (primera compilación con TODO
lo de la 90ª) · **A2 HECHO — biblioteca de los 227 regenerada con el lector E7** (exit 0) · pero
ABORTÓ en la corrida A. DOS incidentes, ambos diagnosticados y documentados:
(1) **RPC hang sin excepción** (paso stress Fishing): Inventor murió en silencio y el App quedó
VIVO esperando una llamada COM que jamás retorna — `RunResilient` no cubre ese caso (su red actúa
cuando la llamada FALLA). Desatascado con `taskkill` del dotnet del paso (el script continuó
solo). Entrada nueva en INVENTOR_BUGS §RPC HANG + mejora F28 en PENDIENTES (watchdog de
PROGRESO). (2) **BUG del script `Corridas-Pendientes.ps1` — la F1a fue al INKJET**: el bloque de
stress PISABA la variable global `$iam` (la del 14142) con su `foreach ($iam in $stressIams)` →
al salir, corridas A/B/estrategias apuntaban al último sample (Inkjet → stack overflow F23,
exit -1073741571). INVISIBLE hasta hoy porque las corridas previas saltaban el stress
(`-SamplesRoot C:\no-samples`). **ARREGLADO**: variables propias del bloque
(`$stressFound`/`$stressIam`), sintaxis validada (0 errores), `$iam` queda solo en su definición
(L38) y sus 3 consumidores legítimos (f1a A/B + estrategias). El relanzamiento recomendado salta
el stress (los 3 resultados de hoy ya están medidos) para ir directo a A2+corridas+jueces.
SIN commits.

## 90ª-decies tanda (2026-07-28) — F28 y D3 CERRADOS mientras corre la 2ª pasada E7

Pregunta del usuario: «¿hay algo de PENDIENTES que se pueda avanzar antes del resultado?» — dos
puntos sin dependencia de corrida/Inventor, ambos cerrados (F23 descartado A PROPÓSITO: su
validación exige stress con Inventor inmediato y la lección del C1 prohíbe dejar ese código sin
probar en main). (1) **F28 — WATCHDOG DE PROGRESO en `Corridas-Pendientes.ps1`**: `Run-App` pasa
de espera ciega a `Start-Process` + sondeo cada 30 s — si el log del paso lleva ≥10 min sin
crecer Y no existe Inventor.exe → mata el paso (exit 998) y el script SIGUE (el RPC hang de hoy
se habría desatascado solo); también mata por tope global a mitad de paso (exit 997, antes solo
se comprobaba al inicio). Con Inventor vivo JAMÁS mata (piezas lentas legítimas). stderr a
`paso_*.log.err` (limitación de Start-Process). Sintaxis validada (0 errores). Residual F28b
(timeout por llamada COM en el runner) anotado. (2) **D3 — BANCO 7 CALIBRATION ACTIVO**:
`Core/Validation/CalibrationRunAdapter.cs` (puro, testeado) — evaluaciones YA MEDIDAS →
`CalibrationCase` (vigente = 1ª eval, candidato = MEJOR posterior por score, desempate por menos
solapes; un caso por corrida: se juzga LA ADOPCIÓN); cableado en `--validacion` (detecta
`eval_NN`, agrega .quality.txt + features). **1ª ejecución REAL** (corrida 20260727_225300, 73
evaluaciones): candidato eval_64 — score mantiene-o-mejora PASA, solapes medios 0,096→0,104 →
**Fail honesto del banco** (el criterio score/solapes es DISTINTO del de adopción por familia
—coste de similitud—, no invalida las adopciones del 27; da la segunda opinión que el banco 7
existía para dar). Era el último banco gateado del Validation Framework v2 (65ª/67ª).
✅ Build 0/0 + suite exit 0 (copia aislada; bloques nuevos `CalibrationRunAdapterTests` — 66º
impreso). La 2ª pasada E7 del usuario corría en paralelo (14:15→, script ya con el fix $iam y
el watchdog). SIN commits.

## 90ª-undecies tanda (2026-07-28) — CORRIDA E7 COMPLETADA EN VERDE: banco y biblioteca ya viven en el mundo E7

2ª pasada (14:15→14:46, con el fix $iam y el watchdog F28 en el script): **COMPLETADO**.
Corrida A = F1a del 14142 CORRECTO (`output/20260728_143247`) → **--validacion exit 0 Y --banco
exit 0**; corrida B (sin calibración) banco exit 0. **DECISIÓN AUTOMÁTICA: ambos jueces verdes →
BANCO REGENERADO desde la F1a E7** — la nueva referencia MIDE con vistas tipificadas de verdad
(vistas_orto sin iso/secciones dentro). Biblioteca 227 regenerada con E7 y versionada
(v20260728). El Behaviour de esta pasada (80% · 63/91/87) aún comparó contra los decision sets
VIEJOS del delineante (pre-E7) — por eso el ciclo continúa: backup de los 227 decision sets
pre-E7 (`227_idw_decisions_preE7_backup`), re-extracción con el binario E7 (`--decisiones`),
re-minado con partición (`--minar-decisiones --modelos`) y regeneración de `--casos` EN MARCHA;
después, la 4ª medición `--con-delineante` (la primera con señal de iso/secciones REAL en ambos
lados). El validador E7 queda así: PLS-0 cerrado de facto — política Y medición del eje Document
por fin miden lo mismo que el delineante dibujó.

## 90ª-duodecies tanda (2026-07-28) — RE-EXTRACCIÓN E7 de los 227: la ceguera del lector viejo, demostrada con números

Ciclo post-corrida ejecutado (backup pre-E7 → `--decisiones` 227/227 con binario E7 →
`--minar-decisiones --modelos` → `--casos`): **el conocimiento de iso/secciones CAMBIÓ de
verdad**. Antes (lector viejo): «usa-iso/usa-seccion = no al 100%» en TODAS las familias.
Ahora (señal real): **Depósitos usa-seccion = SÍ (100% de 8) e iso 88%** · **Tolvas usa-iso =
SÍ (89% de 73)** · Estructuras con **24 planos seccionados** (el «no» baja a 78%) · 14142
sección solo en E03. Los ejes que E7 no toca (cara-izquierda 75%, cadena 84%/82%, pocos
detalles) NO se movieron — la coherencia valida la medición. Políticas re-minadas: 41
fabricación (pura) + 49 conjunto/montaje + canon raíz actualizado; casos.json/patrones-plan.json
regenerados (14 patrones). **4ª MEDICIÓN `--con-delineante` EN MARCHA** — la primera con señal
E7 en ambos lados Y con políticas de iso/sección que por fin pueden DISCREPAR del perfil.

## 90ª-terdecies tanda (2026-07-28) — 4ª MEDICIÓN: el delta SE MOVIÓ (83% · 70/91/87) y la atribución es limpia

Cierre del ciclo E7 completo. (1) **Incidente propio confesado**: el primer intento de la 4ª
medición murió porque el envoltorio PS filtraba la salida del App en vivo con
`Select-Object -First N` — al enésimo match PowerShell CIERRA el pipeline y MATA el proceso
nativo (App exit -1, logs cortados en seco, Inventor huérfano). Lección a memoria de operativa:
salida de nativos SIEMPRE a fichero (`Out-File`), filtrar después; `-Last N` es seguro, `-First N`
jamás. (2) **4ª medición (corrida `20260728_151005`, --con-calibracion --con-delineante)**:
**Behaviour 83% · Document 70% · Drafting 91% · Layout 87%** — el 80%·63 estancado (delta 0 ×3)
POR FIN se movió — **con --banco 24/24 intacto** (el consumo no regresa nada). (3) **ATRIBUCIÓN
LIMPIA** (disciplina de la casa): la F1a SIN consumo (`20260728_143247`) contra los mismos 227-E7
da IDÉNTICO 83/70/91/87 → **el salto entero es de la MEDICIÓN E7** (la ceguera de iso/secciones
valía +7 de Document y +3 de Behaviour); el consumo sigue delta 0 (×4) en el 14142 — coherente:
las políticas que AHORA discrepan (Depósitos sección 100%, Tolvas iso 89%) no aplican a esta
familia. CONCLUSIONES: C2/E7 cumplió exactamente su promesa (política Y medición); el hueco
restante (Document 70, agrupaciones 65) es REAL; la decisión de adoptar EnableConsumption
(inocuo ×4) queda como decisión B del usuario; las palancas siguientes del delta de consumo:
proyecto DISCREPANTE (Depósitos/Tolvas/Estructuras) y punto de aplicación de SECCIONES.
⭐I2 de PENDIENTES actualizado con todo. SIN commits.

## 90ª-quaterdecies tanda (2026-07-28) — LOS TRES CAMBIOS IMPLEMENTADOS + nocturna de discrepantes preparada

Orden del usuario («implementa los tres cambios, continúa lo no-ejecutable y deja la nocturna
preparada»), con Inventor CERRADO — primer build directo en main del día:
(1) **⭐I2 ADOPTADO — `EnableConsumption = true` POR DEFECTO** (inocuo ×4, banco 24/24 en las
cuatro mediciones). La FAMILIA se fija SIEMPRE desde la ruta del .iam (antes solo con
--con-delineante, que queda redundante); verbo nuevo **`--sin-delineante`** para las mediciones
A/B. Tests actualizados a la doctrina nueva (reset del gate al default ON).
(2) **TERCER PUNTO DE APLICACIÓN — SECCIONES**: el miner emite **`uso-seccion`** (señal E7;
canon re-minado: 1 sí —Depósitos 100%— + 4 no; fabricación 41→44 políticas),
`DocumentDecision.IncludeSection` y **`PolicyConsumptionGate.EffectiveSections`** cableado en
`BuildStandardGridViews`: SOLO dirección POSITIVA (sección=sí habilita el planner CONSERVANDO
el requisito de oclusión del perfil — la política abre la puerta, los ocultos deciden);
sección=no JAMÁS apaga la A-A de un perfil que la pide (esa dirección exige su propia medida).
Test del gate ampliado (positiva aplica, negativa no toca).
(3) **NOCTURNA DE DISCREPANTES — fase 5 nueva en `Corridas-Pendientes.ps1`**: parámetro
`-ProyectosMedicion` (default: Depósito 12659-20-300 · Tolva 12224-20-200 · Soportación
11543-10-400, rutas REALES verificadas); por proyecto genera CON y SIN consumo
(`--sin-delineante`), extrae decisiones (rutas absolutas F27) y mide el Behaviour de ambas —
el DELTA con-vs-sin por proyecto es el efecto REAL del consumo, donde las políticas por fin
DISCREPAN (Depósitos sección=sí vs perfil sin secciones). Va tras la decisión de banco a
propósito (no contamina $corrida ni el banco). Sintaxis 0 errores.
✅ **Build 0/0 (0 advertencias) + suite exit 0 EN MAIN** con los tres cambios. SIN commits.

## 90ª-quindecies tanda (2026-07-28) — CIERRE DE SESIÓN: handoff nuevo (nocturna + F23)

Cierre de la 90ª (la sesión más larga del proyecto: C2/E7 entero + 6 planes registrados + PLS-4a/
Profesor v1 + casos reales + D3/F28 + 3 cambios de consumo + 2 incidentes de infraestructura
resueltos). **SIGUIENTE_SESION.md** creado como punto de entrada vigente (el de C2E7 queda
histórico, marcado): PASO 1 = analizar la nocturna (los deltas con-vs-sin de los DISCREPANTES son
lo primero — el efecto real del consumo; luego calibración E7, banco, estrategias); PASO 2 =
**TANDA F23** con la anatomía ya verificada (2 sobrecargas + 3 puntos de entrada de
`ReadOccurrenceRecursive`; fix iterativo con pila explícita preservando el ORDEN; stress
inmediato con el triple canario Inkjet-termina/Brewmain-Fishing-OK/14142-idéntico); después:
E9 cableado · E10 · J2 · PLS-3/A0 · C0. Fila F23 de PENDIENTES actualizada con el plan.
SIN commits (pendientes de orden del usuario con los números de la noche delante).

## 90ª-sexdecies (2026-07-28, último acto) — COMMIT Y PUSH de la tanda entera

Por orden del usuario: **commit `3978717`** («90a: C2/E7 vistas reales + consumo ADOPTADO…»,
122 ficheros, +42,5k líneas) **pusheado a `Xkmarasa/3DDescomposer` main** (2111a43..3978717).
`backup/` añadido a `.gitignore` antes del commit (copias locales del script, no versionables).
Árbol limpio y sincronizado; CI de GitHub (build dominio + suite) verde en local. La 90ª queda
COMMITEADA — la nota «sin commits» de las tandas anteriores queda superada por esta.

## 91ª tanda (2026-07-29, mañana) — Análisis de la nocturna + fix ExitCode + F23 CÓDIGO + plan PKE

(1) **NOCTURNA analizada**: el tope de 12 h se comió la mitad — ✅ build+suite, A2 (227/227),
dataset v2 completo (227 decisiones+KB), calibración de Tolva ENTERA (7 h, 24 evals/familia,
**sin adopciones nuevas**: los óptimos del 27 aguantan contra la biblioteca E7 — resultado
honesto; CSV solo suma contadores) · ⚠️ Depósito MATADO por tope (exit 997, el watchdog de tope
funcionó), Soportación/corridas A-B/jueces/banco/estrategias/DISCREPANTES omitidos. Los «FALLO
(exit )» en blanco eran un BUG de mi Run-App: `$p.ExitCode` VACÍO en PS 5.1 sin cachear el
Handle → pasos COMPLETADOS reportados como fallo. **ARREGLADO** (`$null = $p.Handle` +
`WaitForExit`, sintaxis 0 errores). (2) **Mitad pendiente RELANZADA de día** (desacoplada con
`Start-Process` — lección nueva: el task en background de la herramienta tiene tope 10 min; y
OTRA lección: al matar huérfanos por CommandLine hay que EXCLUIR el propio host, me maté mi
shell). Logs `pendientes_20260729_082759`. (3) **F23 CÓDIGO HECHO** (tanda planificada):
`AssemblyReader.cs` leído ENTERO (385 líneas, 2 sobrecargas + 3 entradas), recursión → ITERATIVA
con pila explícita en heap (`VisitItem`/`CloseItem`; hijos apilados en orden inverso = orden de
visita idéntico; cierre post-orden DEBAJO de los hijos; try/catch por item = por frame;
enumeración COM materializada antes de apilar) + `MaxTraversalDepth=128` (ciclo hipotético →
AVISO visible, jamás crash). ✅ Build 0/0 + suite verde en copia aislada. **Stress PENDIENTE**
(el juez real): al terminar la corrida diurna — Inkjet debe TERMINAR + Brewmain/Fishing OK +
F1a 14142 IDÉNTICO. (4) **Plan nuevo del usuario registrado**:
PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR.md (fase 5 del ciclo §🧠, concreta B6): Claude como
ANALISTA (hechos con confianza+evidencia, jamás reglas ni fuente de verdad; minería con umbral
de decenas; promoción solo con medida F15). SIN commits.

## 91ª-bis tanda (2026-07-29) — PKE EJECUTADO (K1/K2/K4 + micro-piloto real); corrida diurna en paralelo

«Realiza el plan» → PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR ejecutado en todo lo no-gated:
**`Core/Pke/`** — catálogo v1 de las 6 preguntas (versionado), `CaseBundle` (inventario
multimodal), **`LlmFact` con la salvaguarda como CONTRATO del tipo** (sin evidencia citada o
confianza inválida → `IsValid=false`, el almacén lo rechaza) y **`FactMiner`** (soporte ≥20
«decenas de casos», consistencia ≥75%, auditoría de rechazados) + verbos `--pke-bundles`/
`--pke-minar` + `PkeTests`. ✅ Build 0/0 + suite verde (copia aislada; la corrida diurna ocupaba
main). **EJECUCIÓN REAL**: 227/227 bundles listos en solo-datos (0 con PDF — COM pendiente);
micro-piloto de 2 planos reales × 3 preguntas analizados por Claude (este agente) sobre sus
decision JSONs → 6 hechos con evidencia citada → minería: **6 válidos / 0 rechazados /
0 promovibles — la salvaguarda del plan funcionando tal cual** (2-3 casos ≪ 20). Hallazgos del
piloto que ya pagan el viaje: el catálogo necesita `directa-minima` (piezas de 3-4 cotas sin
cadenas: ni baseline ni chain) y `referencias-principales` da `sin-señal` sin el Alignment
(confirmación empírica de la dependencia A0/F24). K3 en volumen = decisión B (API/coste) o
tandas de sesiones. SIN commits.

## 91ª-ter tanda (2026-07-29) — PKE K3 EN MARCHA (protocolo token-óptimo, lotes 1-2) + cierre de chat

«La fase K3 hazla también optimizando al máximo los tokens de esta cuenta, y por familias y por
tipo de plano»: (1) **Miner ampliado a FAMILIA×TIPO** (partición F25 dentro del conocimiento LLM:
`LlmFact.PlanoType`, doble ámbito en `FactMiner`, test del criterio-no-diluido) y **verbo
`--pke-digest`**: cada plano → UNA línea JSONL (~100-200 tokens) con lo interpretable — los 227
digests pesan 78 KB total (~20k tokens vs ~2M de los JSON crudos). (2) **Protocolo del analista**:
leo digests por lotes → anoto en FORMATO COMPACTO (`id|fam|tipo|q=answer~conf~rationale~ev`,
~30 tokens/plano) → `tools/pke_expand.py` los expande a LlmFact JSON. (3) **Lotes 1-2 HECHOS**
(líneas 1-96; OldVersions y duplicados de id EXCLUIDOS — sesgarían): ~60 planos únicos → **218
hechos válidos, 0 rechazados**, checkpoint minado (0 promovibles — correcto bajo el umbral de
decenas). Primeros hallazgos tácitos con evidencia: suelos SIN cotas (corte por plantilla),
plantilla repetida de barandillas (montantes g0 + espesores 0,8), perfiles DIN con 80%
encadenado, variante _soldadura de 2 cotas, secciones sistemáticas en pletinas/placas de la
familia Estructuras. (4) **Cierre de chat**: análisis trasladado a ubicación DURADERA
(`227_idw\pke\` + `tools/pke_expand.py`), SIGUIENTE_SESION.md reescrito con los 3 frentes
(corrida diurna/discrepantes · stress F23 · K3 lotes 3-5 desde la línea 97, con vocabulario
canónico y reglas del analista). ⚠️ TODO lo del día SIN COMMITEAR (desde 5e8efa6) — orden
pendiente. La corrida diurna seguía en marcha al cerrar.

## 92ª tanda (2026-07-29) — PKE K3 COMPLETADO (los 227 analizados y minados) + PKE v2 (revisión del usuario)

(1) **K3 TERMINADO — lotes 3-5** (líneas 97-227 del digest; dups/OldVersions excluidos igual que
en 1-2): lote 3 = 38 planos (Estructuras: soportes netzsch con plantilla de 3 secciones+2 isos,
chapas soporte 7-ortogonales con envolvente+patrón, suelos por plantilla), lote 4 = 28 (entra la
familia TOLVAS: bocas parcas, virolas D180, fondo Campsa espesor+radio, torneados CASQUILLO/
ESTRELLA/VALVULA con sección a escala 2-4), lote 5 = 31 (tolvas 401-410, pulmones 12224 con
posiciones-bocas y 4 secciones, gemelas Tolva 02/03 con plantilla idéntica 161+68). Total
**227/227 → 541 hechos válidos, 0 rechazados** (`pke_expand` + `--pke-minar`): **0 promovibles
con el umbral duro (soporte ≥20 y consistencia ≥75%) — resultado HONESTO**, con 3 candidatos
cerca que el minado no enseña: cotas-eliminables=repetidas-espejo **18/18 (100%, le faltan 2 de
soporte)**, referencias=cara-izquierda 14/21 (67%), Tolvas×fab estrategia=directa-minima 26/41
(63%). Lección de la distribución: las respuestas se REPARTEN legítimamente dentro de familia
(la partición útil para minar será familia×tipo×tamaño o subfamilia — anotado en el plan).
(2) **INCIDENTE confesado**: lancé `--pke-minar` con el binario de MAIN (08:28, SIN los verbos
PKE) → cayó al modo por defecto, abrió un Inventor huérfano (PID 23380, no lo puedo cerrar —
permiso denegado; SIGUE ABIERTO) y su `output\20260729_085939` vacío fue elegido por el script
como corrida B → **`f1a_banco_sincal` y `metricas_b_vs_a` exit 2 CONTAMINADOS** (la corrida real
sin calibración es `20260729_085304`, intacta). Carpeta accidental movida fuera de `output\`;
la reparación (banco+métricas contra la carpeta real) queda para después del FIN.marker.
(3) **PKE v2 — revisión del usuario REGISTRADA en el plan (§v2) e INFRAESTRUCTURA HECHA**
(`Core/Pke/ProfessionalKnowledgeExtractorV2.cs`): `ContextBuilder`/`CaseContext` (C1: bundle +
knobs de la familia + decisions + huecos inventariados; `DeltaReady` para el grupo K),
**catálogo v2 de 55 preguntas en 11 grupos A-K** (K = delta sistema-vs-humano aterrizado en
knobs/métricas — la petición explícita), las 6 pasadas C3 (describe→explica→critica→
alternativas→ISO→experto), **consenso entre modelos C4** (`Consensus`: ≥2 modelos DISTINTOS y
misma respuesta canónica; confianza = la mínima; fuente `consenso:m1+m2`), trazabilidad C5
(`AnalysisTrace`: pregunta+pasada+modelo+fragmentos+fecha+coste), `WhyChain` C6 y niveles C7
(`KnowledgeLevel`: Observation/Inference/**Principle solo nace de la minería** —
`LlmFact.IsValid` rechaza Principles como hecho; `Principle.FromPattern` es el único
constructor). `LlmFact` extendido con campos OPCIONALES (los 541 hechos v1 siguen válidos).
Verbo nuevo **`--pke-contexto`** (App): 227/227 contextos inventariados → `contextos-pke.json`
— 227 solo-datos, **0 delta-ready: las familias del 227 (por proyecto) NO casan con las de
calibración (Chapa/Eje/Estructura/Placa/Soporte, por pieza) — el mapeo es pendiente real**
(vía clasificador E3, no un hack singular/plural). ✅ Build 0/0 + suite verde con los 4 bloques
de tests v2 nuevos (copia aislada `build-pke-v2`; la corrida diurna ocupaba main). Ejecución
LLM multi-pasada/debate real: gated a decisión B (API/coste/2º proveedor).
(4) **Miner ampliado con DISTRIBUCIONES informativas** (`FactMiner.Distributions` +
`FactDistribution.NearMiss`; `--pke-minar` escribe además `candidatos-pke.json`): el hallazgo
del día —«0 promovibles» escondía un 18/18 al 100%— institucionalizado en la herramienta.
Sobre los 541: **8 candidatos cerca**, encabezados por `Estructuras cotas-eliminables=
repetidas-espejo 18/18 (100%)` y su corte `×conjunto-montaje 13/13 (100%)`; siguen
`04DM×fab secuencia=principal-envolvente-posiciones 8/10 (80%)`, `14142 estrategia=directa
8/11 (73%)`, `04DM×fab estrategia=directa-minima 7/10 (70%)`, `Estructuras referencias=
cara-izquierda 14/21 (67%)`, `Tolvas×fab estrategia=directa-minima 26/41 (63%)`. Solo
informan — la promoción sigue siendo Mine+F15. Test del near-miss añadido; build+suite verdes.
(5) **Decisión del usuario: analista SOLO CLAUDE + canal manual a ChatGPT** —
`documentacion/conocimiento.md` creado: exportación LEGIBLE de TODO el conocimiento extraído
(protocolo de segundo analista, vocabulario, 8 candidatos, distribuciones completas, hallazgos
tácitos por familia, lecciones transversales, cambios 92ª y qué pedirle a ChatGPT). Es COPIA:
el conocimiento del sistema sigue en `227_idw\pke\*.json`, nada se movió. El plan §C4
actualizado con la decisión.
(6) **FASE 5 — BUG de emparejamiento encontrado y ARREGLADO en su primera ejecución real**:
`disc_..._con_beh` exit 2 — «33 generados vs 170 manuales, CERO casaron» porque el conjunto
generado lleva el sufijo `_Conjunto` que el manual no tiene (la normalización solo quitaba
prefijos de posición). Fix en `--comparar-decisiones` (solo ese sufijo del generador — jamás
variantes reales `_dimensional`/`_soldadura`); build+suite verdes; re-ejecutado con el binario
aislado: **1 plano casado — Depósito 12659-20-300 CON consumo vs delineante: Behaviour 75% ·
Document 61% · Drafting 71% · Layout 94%** (fallan agrupaciones 32% y orden 50% — coherente
con el hueco conocido). Los `_beh` de la corrida en marcha seguirán saliendo exit 2 (binario
viejo); la reparación post-FIN los re-lanza todos con el fix. SIN commits.

## 92ª-bis tanda (2026-07-29) — PKE v3: objetivo, Hypothesis, oficio, caso completo y KNOWLEDGE GRAPH

Segunda revisión externa del usuario incorporada al plan (§v3) e implementada la parte pura:
(1) **D1 — el OBJETIVO** («qué intenta conseguir», no solo qué hace): `LlmFact.Objective`
opcional + `ObjectiveVocabulary` canónico (8: minimizar-tolerancias/mostrar-operaciones/
legibilidad/identificacion/reutilizacion-plantilla/facilitar-montaje/facilitar-inspeccion/
economia-de-cotas) + **grupo L** del catálogo (5 preguntas de intención).
(2) **D2 — nivel `Hypothesis`** entre Inference y Principle: la inferencia ESPECULATIVA se
almacena y audita (`FactMiner.Hypotheses`) pero **NO cuenta ni para Mine ni para
Distributions** — no toda inferencia vale lo mismo; test de 25 hipótesis idénticas que jamás
promueven. (3) **D3 — seis dimensiones de oficio** (complejidad/densidad/legibilidad/simetría/
distribución/flujo visual): lo computable irá al digest como Observation determinista; el
JUICIO es el **grupo M** nuevo (5 preguntas). Catálogo: **65 preguntas / 13 grupos A-M**.
(4) **D4 — caso completo** registrado en el plan (delta humano↔motor como conocimiento
accionable; la fase 5 de hoy es el prototipo). (5) **D5 — KNOWLEDGE GRAPH del criterio**
(`Core/Pke/KnowledgeGraph.cs`, puro): nodos plano/familia/tipo/decision/motivo/objetivo/
evidencia + relaciones tipadas CERRADAS (pertenece-a/es-tipo/tiene-estrategia/usa-referencia/
responde/porque/objetivo/soportado-por); la WhyChain se encadena como RUTA porque→porque; las
decisiones compartidas CONVERGEN en un solo nodo. Verbo **`--pke-grafo`** →
**GRAFO REAL de los 541 hechos: 624 nodos, 1.315 aristas** (158 planos → 42 decisiones
compartidas; top: directa ×63, principal-envolvente-posiciones ×53, directa-minima ×51) →
`227_idw\pke\grafo-pke.json`. `TopDecisionPaths` enseña los caminos más repetidos (informativo
— la promoción sigue siendo minería+F15). ✅ Build 0/0 + suite verde (bloques
`HipotesisYObjetivo` y `GrafoDeConocimiento` nuevos). SIN commits.

## 92ª-ter tanda (2026-07-29) — VISTAS a TRES NIVELES (D6) y TABLAS (D7): el conocimiento replicable

Orden del usuario: «que el extractor tenga en cuenta QUÉ VISTAS se han elegido y POR QUÉ para
replicar el comportamiento al generar — y esto es a tres niveles: fabricación, conjunto y
montaje» + «también la aparición de TABLAS, su colocación respecto a las figuras y con qué
información están detalladas; la buena es la de los 227».
(1) **D6 — TRES NIVELES** (`Core/Pke/ViewSelectionKnowledge.cs`): la partición F25 metía
«conjunto-montaje» en un saco y DILUÍA el criterio (el conjunto acotado posiciona con cotas; el
despiece identifica con globos). `PlanoLevelClassifier` decide con las señales que HAY, por
orden de fuerza (sufijo `_Despiece`/`_Acotado` → extensión `.ipt` → cotas en un `.iam`),
guardando SEÑAL y confianza y devolviendo `sin-senal` cuando no hay modelo — jamás adivina.
`ViewRecipe` (forma canónica minable + fórmula replicable `oN+iN+sN+dN` + escala/ocupación/
cotas) y `ViewRecipeMiner` por (familia × nivel) con el listón determinista de la casa
(soporte ≥8), más `Delta()` humano↔motor. Grupo N del catálogo para el PORQUÉ de cada vista.
⛔ **DESCARTADO (93ª-octies)**: los recuentos y recetas de este párrafo son **pre-D7b** (sin la señal
de globos: el nivel montaje pasó luego de 3 a **36** planos) y **pre-limpieza** del 22 % de copias
(corpus limpio = **176**). `Tolvas×conjunto` ya no alcanza soporte, y su «secciona el 88 %» es el
**% de ISO**. Vigente: CONTEXTO §CONOCIMIENTO DESCARTADO. Se conserva como bitácora.

**EJECUTADO sobre los 227**: niveles = **131 fabricación · 65 conjunto · 3 montaje · 28
sin-señal**; **5 recetas minadas** — Estructuras×fab `o2+i1+s0+d0` (3 vistas, 9 cotas),
Tolvas×fab `o2+i1` (4 vistas, 6 cotas, iso 89%), 04DM×fab `o4+i1`, Estructuras×conjunto `o3+i1`
(28 cotas), y la joya: **Tolvas×conjunto `o2+i2+s1` — secciona el 88%, detalle 50%, ocupa el
43% de la hoja** (el conjunto de un recipiente se lee por dentro). Confirma que **el NIVEL manda
sobre la familia** y sitúa el delta del motor: produce `solo-isometricas` sin cotas donde
ninguna receta humana de conjunto lo hace.
(2) **D7 — TABLAS** (`Core/Pke/TableKnowledge.cs` + snapshot + lector COM): `TableInfo`
(tipo/caja/columnas/filas) y **`InventorTables.ReadAll`** — hasta hoy el lector solo veía las
`CustomTables` y solo su rectángulo, así que **las listas de piezas, revisiones y taladros eran
invisibles**. `TablePlacementClassifier` (rejilla 3×3 del borde + pisa-vistas + sobre-cajetín) →
firma minable `partslist@inf-der`; `DocumentFingerprint` gana `TableCount`/`TableSignatures`/
`TableColumns`/`TablesOverlapViews` (OPCIONALES: los JSON viejos no mienten, declaran «sin
señal»); `TableRecipeMiner` por (familia × nivel). Grupo O del catálogo. **Estado honesto**: los
227 decisions.json son anteriores → 100% «sin-tablas»; poblarlo exige **re-extraer con
`--decisiones`** (COM, Inventor libre) — anotado como siguiente paso, sin rellenar con
suposiciones.
(3) Catálogo: **75 preguntas / 15 grupos A-O**. Digest regenerado con `nivel`+`nivelSenal`+`tab`
(backup del v1 en `pke\digests-pke-v1-backup.jsonl`). ✅ Build 0/0 (0 advertencias) + suite verde
con `NivelesDePlanoYRecetaDeVistas` y `ConocimientoDeTablas` nuevos (copia aislada). SIN commits.

## 92ª-quater tanda (2026-07-29) — CORRIDA CERRADA: el consumo da DELTA 0 también en los discrepantes

La corrida diurna terminó a las 10:20 y se repararon a mano los pasos contaminados
(`--banco`/`--metricas` contra la corrida B REAL `20260729_085304`, exit 0 los dos) y los cuatro
`_beh` restantes con el binario que lleva el fix `_Conjunto`. **RESULTADO CENTRAL — delta
con-vs-sin = 0 en los TRES proyectos elegidos por discrepantes**: Depósito 12659
**75·61·71·94** · Tolva 12224 **71·71·73·69** · Soportación 11543 **79·73·87·76** (idénticos con
y sin consumo). Se eligieron precisamente donde las políticas E7 CHOCAN con el perfil
(Depósitos sección=sí 100%, Tolvas iso=sí 89%) y aun así el consumo no mueve nada →
**el gate no está llegando a la generación**, que es distinto de «el conocimiento es inerte».
DIAGNÓSTICO con la receta de vistas D6 en la mano: para el conjunto del Depósito el motor
produce `o0+i4+s0+d0` con **0 cotas** y el delineante `o6+i3+s2+d1` con **46**; `EffectiveSections`
solo abre el planner de perfiles CONSERVANDO el requisito de oclusión y un conjunto no tiene
ningún perfil que la pida. **Palanca nueva D9** (sustituye a «medir en discrepantes», ya hecho):
llevar las secciones a la vista GENERAL del conjunto + modo «conjunto acotado» (posiciones de
bocas) — hoy ningún knob lo expresa (candidato a knob nuevo, grupo K del PKE).
**Documentación puesta al día por orden del usuario**: ARQUITECTURA §15 (todo el PKE v2/v3 con
ficheros y verbos), CONTEXTO §ESTADO VIGENTE (foto del día completa), PENDIENTES (§I2 con la
tabla de los tres discrepantes + entradas nuevas ⭐D7/D8/D9 y F25-residual actualizado),
INVENTOR_BUGS (tres bugs propios del día: verbo desconocido abre Inventor · emparejamiento
`_Conjunto` · `sheet.CustomTables` no ve las BOM) y SIGUIENTE_SESION reescrito. SIN commits.

## 92ª-quinquies tanda (2026-07-29) — Canario F23 lanzado + prueba de la partición fina

(1) **Canario F23 + re-extracción D7 LANZADOS** (10:33, script `canario-f23.ps1` desacoplado con
`Start-Process`, watchdog por paso y marcadores FIN). **Orden FAIL-FAST deliberado** (distinto del
handoff): primero el juez barato —F1a del 14142 con comparación MD5 de los 24 `.quality.txt`
contra `20260729_084604`, ~7 min, el canario que mató al C1— y el Inkjet (60-120 min, el objetivo
del fix) AL FINAL; así una regresión de orden se detecta en 10 min y no en 2 h. Detrás, encadenada
y con BACKUP previo (`227_idw_decisions_pre_D7_backup`, solo re-extrae si el backup tiene ≥200
ficheros), la re-extracción D7. ✅ **Build 0/0 + suite verde EN MAIN** (10:33-10:34, primera
compilación en main del día, con TODO: F23 + PKE v1/v2/v3 + consumo).
(2) **Prueba de la partición fina** (`tools/pke_nivel.py`, sin Inventor): se reproyectaron los 541
hechos con el NIVEL en vez de la partición F25 v1 y se volvió a minar → **296 fabricación · 185
conjunto · 2 montaje · 58 sin-señal** y **los MISMOS 8 candidatos, ninguno nuevo**. No es que la
partición sobre: el nivel «montaje» está vacío porque su señal (globos+tabla) aún no se lee — la
justificación más concreta de por qué la re-extracción D7 desbloquea y no adorna. Artefactos
canónicos restaurados (`--pke-minar` sobre el corpus original) y hallazgo en conocimiento.md
§6.6-bis. SIN commits.

## 92ª-sexies tanda (2026-07-29) — CORRECCIÓN DE RUMBO del PKE (§v4) + hoja de ruta para otra sesión

Tercera revisión del usuario, y la más importante: **«el PKE está empezando a convertirse en un
microproyecto dentro del proyecto»** (sobrearquitectura 7/10). Registrada como **§v4 del plan,
con prioridad sobre cualquier funcionalidad nueva**:
(1) **E1 — de ocho conceptos a TRES niveles**: `Observation → Inference → Validated Knowledge`;
`Hypothesis` pasa a ser un FLAG (`Speculative`) de la Inference y `Consensus`/`Candidate`/
`Policy`/`Behaviour` dejan de ser niveles para ser lo que son (procedencia · estado de la
minería · estado del canon · medida).
(2) **E2 — LA FRONTERA**, regla nueva innegociable: *el PKE no decide, no mina y no promueve:
entrega hechos trazables y se aparta*; ningún módulo de `Core/Pke` puede referenciar políticas,
score, banco ni generación. Refactor sin cambio funcional: `FactMiner`/`FactPattern`/
`FactDistribution` salen de `Core/Pke` hacia `Core/DecisionMining`.
(3) **E3 — Knowledge Validator DE HECHOS**: la revisión pedía un módulo nuevo, pero
**`Core/Knowledge/KnowledgeValidator` YA EXISTE** en el núcleo (audita políticas con 5
preguntas, puro, no borra nada) → se EXTIENDE con `ValidateFacts` (geometría · semántica ·
normativa · coherencia) y solo los hechos ACEPTADOS entran a minar. La salvaguarda pasa de
formal («¿trae evidencia?») a material («¿la evidencia es CIERTA?»).
(4) **E4 — Knowledge Graph APARCADO** (objeción aceptada: modelar conocimiento inestable
cristaliza errores). Queda construido y congelado, con disparador explícito para retomarlo:
≥1.000 casos · ≥10.000 hechos · ≥1 patrón promovido con medida.
(5) **E5 — causalidad antes que etiquetas**: la incoherencia señalada se confirma con números —
**de los 541 hechos, 0 llevan cadena causal**. Se añade métrica de salud del corpus (% causal y
% con objetivo) al `--pke-minar`, el catálogo se reordena poniendo delante las preguntas que
producen CAUSAS y el criterio del próximo análisis es ≥60%.
**Además**: `tools/pke_expand.py` ampliado para el formato v2/v3 (sufijos `~obj:` `~lvl:` `~why:`,
versión automática por id de pregunta, lectura `utf-8-sig` — un fichero con BOM rompía la
primera línea) y probado con líneas v1+v2 mezcladas; `tools/pke_nivel.py` nuevo. **HOJA DE RUTA
completa escrita en el plan** (P0 recoger la ejecución · **P1-bis refactor v4** · P1 explotar D7 ·
P2 re-análisis causal · P3 mapeo E3 · P4 el cambio D9 · P5 consenso manual · P6 promoción F15),
cada paso con precondición, comando exacto, criterio de aceptación y qué documentar. SIN commits.

## 92ª-septies tanda (2026-07-29) — CANARIO F23: el juez de identidad PASA; DOS falsos veredictos míos

Ejecución del canario (lanzado 10:33). Lo que de verdad pasó, con las dos correcciones:

**(1) ✅ EL JUEZ DE IDENTIDAD PASA — el fix F23 no altera el comportamiento.** F1a del 14142
(`20260729_103405`) vs la referencia de la mañana (`20260729_084604`): **24 planos vs 24, y los
24 `.quality.txt` idénticos salvo UNA línea, `tiempo_analisis_ms`** (446 vs 226 ms, reloj de
pared). Mismos scores, mismos errores, mismos warnings, mismo conjunto de planos. El orden de
recorrido del `AssemblyReader` iterativo es el mismo que el de la recursión — que era justo lo
que había que demostrar (y lo que mató al intento C1).

**(2) ⚠️ FALSO ROJO propio**: mi script comparaba por **hash MD5 del fichero completo** y cantó
«24 DIFERENCIAS - REVISAR ANTES DE COMMITEAR». Era el campo volátil de tiempo. Regla nueva en
INVENTOR_BUGS §4: al comparar quality reports hay que excluir `tiempo_analisis_ms` y cualquier
métrica de reloj ANTES de decidir. (Y una segunda lección de método: el primer intento de
verificación con rutas RELATIVAS + `Substring` comparó CERO ficheros y devolvió «0 diferencias
reales» — un cero que parecía bueno y no lo era; solo saltó porque el recuento de comparados
también era 0. **Si un contador de control sale a cero, la comparación no ha ocurrido**.)

**(3) ⚠️ FALSO VERDE propio, el grave**: los tres pasos de stress (Brewmain, Fishing, Inkjet)
**NUNCA SE EJECUTARON** y aun así salieron `exit 0` en 20 segundos, con mi script escribiendo
«INKJET: TERMINO exit 0 - el stack overflow esta MUERTO». Causa: `Start-Process -ArgumentList
@(...)` **no entrecomilla** los elementos, y las rutas de los samples llevan espacios
(`...\Inventor 2027\Samples\...`) → el App recibió `...\Autodesk\Inventor`, imprimió «Ruta de
ensamblaje no válida» y salió 0. **El veredicto del Inkjet sigue PENDIENTE.** Relanzado con
`stress-f23.ps1` (rutas entrecomilladas, verificación por CONTENIDO del log además del exit
code, y espera a que termine la re-extracción D7 para no solapar dos sesiones de Inventor).
Regla nueva en INVENTOR_BUGS §3: un proceso que no hizo nada también sale 0 — **verificar
siempre por contenido, nunca solo por exit code**.

**(4) Re-extracción D7 EN MARCHA** (10:42): backup de los 227 `*.decisions.json` verificado
(227 ficheros en `227_idw_decisions_pre_D7_backup`) y `--decisiones` corriendo sobre los 227.

**Estado del F23 al cierre de esta entrada**: identidad ✅ · Brewmain/Fishing/Inkjet ⏳ (en cola
tras D7). Hasta que el Inkjet TERMINE de verdad, el fix **no se da por validado** ni se reactiva
el Inkjet en el stress nocturno. SIN commits.

## 92ª-octies tanda (2026-07-29) — REFACTOR v4 EJECUTADO (E1/E2/E3/E5) + D8 + el corpus, validado

Ejecución del paso **P1-bis** de la hoja de ruta (el que el plan pone ANTES de re-analizar) más
el cabo suelto D8, todo puro y compilado en copia aislada (`build-v4`) porque el stress F23
ocupaba Inventor. **Build 0/0 · suite verde (67 bloques) · SIN commits.**

**(1) E1 — de ocho conceptos a TRES niveles.** `KnowledgeLevel` queda en
`Observation → Inference → Validated`; la `Hypothesis` pasa a ser lo que siempre fue, el flag
`LlmFact.Speculative`; el record `Principle` **se elimina** (su único constructor legítimo ya era
`FromPattern`: era el patrón minado con otra ropa — lo sustituye `FactPattern.Statement()`).
`IsValid` rechaza ahora `Validated`, misma salvaguarda de antes. Compatibilidad de datos resuelta
con `KnowledgeLevelJsonConverter` (los JSON con `Hypothesis`/`Principle` se leen traducidos, no
revientan) y `PkeJson.Options()`, que lo pone DELANTE del converter genérico de enums — en
System.Text.Json gana el primero de la lista, no el atributo del tipo.

**(2) E2 — LA FRONTERA.** `FactMiner`/`FactPattern`/`FactDistribution` salen de `Core/Pke` y
pasan a **`Core/DecisionMining/FactMining.cs`**, junto al resto del minado determinista. El PKE se
queda en lo suyo (contexto · preguntas · hechos · consenso · digest) y no referencia políticas,
score ni generación — verificado fichero a fichero. Movimiento sin cambio funcional.

**(3) E3 — Knowledge Validator DE HECHOS**, extendiendo el que YA existía en el núcleo (no un
módulo nuevo): `KnowledgeValidator.ValidateFacts(hechos, digests)` con las cuatro comprobaciones
—geometría (¿la evidencia citada existe?), semántica (¿contradice el plano?), normativa
(vocabulario de objetivos; las incidencias del QA se declaran «sin señal», no se fingen) y
coherencia (dos respuestas distintas a la misma pregunta)— y veredicto por hecho reutilizando
`PolicyVerdict`. Solo los ACEPTADOS entran a minar. El digest se tipa en `FactDigest` (Core/Pke) y
lo lee `App/PkeDigestReader`.

**(4) E5 — salud del corpus**: `FactMiner.Health` → `--pke-minar` publica **% con cadena causal**
y **% con objetivo**. Medido sobre los 541: **0% y 0%** — la línea base honesta que la revisión
del usuario anticipó; el listón del próximo análisis es ≥60%.

**(5) D8 — verbos validados.** `Program.cs` comprueba TODOS los `--flag` contra el catálogo antes
de nada: uno desconocido sale **exit 2 sin tocar COM** (probado: Inventor no se abre) en vez de
caer al modo por defecto y abrir una sesión huérfana. `--con-delineante` queda como obsoleto
aceptado con aviso (los scripts antiguos lo siguen pasando).

**(6) Criterio de aceptación del plan, cumplido — y un falso positivo propio, cazado.** Primera
pasada del validador sobre los 541: 7 hechos rechazados por «evidencia falsa». **Eran míos, no del
analista**: el corpus tiene **36 nombres de plano DUPLICADOS** (227 líneas de digest → 170 nombres
únicos: el mismo fichero en carpetas distintas, con contenido distinto) y el lector se quedaba con
el último, así que el hecho se comparaba contra el gemelo equivocado. Corregido —`PkeDigestReader`
guarda la LISTA de homónimos y el hecho se juzga contra la mejor coincidencia—, el resultado real
es **541/541 aceptados, 661 evidencias verificadas, 0 falsas**, y **los mismos 8 candidatos** que
antes del refactor (que era exactamente el criterio: el refactor no cambia resultados). Lección
para el analista: **el nombre de plano no es una clave única**.

**(7) Del D7 recogido, un dato que faltaba**: los 3 planos del nivel «montaje» son **el mismo
plano** (AIRPUSH, triplicado en el corpus) → soporte real **1**. Confirma por otra vía lo que ya
dice PENDIENTES/D7b: la lista de piezas no discrimina el nivel (está en el 93-100% de TODO,
también de fabricación) y el discriminador sigue siendo el GLOBO, que el lector no captura.

## 92ª-nonies tanda (2026-07-29) — D7b (globos) · D7c (el corpus tenía un 22% de copias) · P3

Ejecución de pendientes con Inventor ocupado por el stress F23: todo puro, compilado y probado en
copia aislada. **Build 0/0 · suite verde · SIN commits.**

**(1) D7b — la señal de GLOBOS, de punta a punta.** La D7 dejó demostrado que la lista de piezas
NO discrimina el nivel de plano (está en el 93-100 % de TODOS, también en fabricación de una sola
pieza: es la ficha de material de la casa, no una marca de montaje). El discriminador es el GLOBO.
Cableado en las cuatro capas: `InventorSheet.TryBalloonCount` (COM, blindado) → `SheetInfo.BalloonCount`
→ `DocumentFingerprint.BalloonCount` → `PlanoLevelClassifier`. **Nullable en todo el camino a
propósito**: null = no leído, 0 = leído y no hay; confundirlos haría que el clasificador afirmara
un «no hay globos» que nadie ha medido. Reglas nuevas: `.iam`+globos → **montaje** (0,9);
`.iam`+cotas+sin globos → **conjunto** (0,9, las dos señales de acuerdo); `.iam` sin globos ni
cotas → **sin-señal** (ni identifica ni posiciona: se declara en vez de decidir por descarte).
Con `BalloonCount` null —todo `decisions.json` anterior— manda la regla histórica, intacta.
El globo viaja también al digest (`glo`). **Falta su re-extracción** (COM) para tener el dato.

**(2) D7c — el corpus tenía un 22 % de ruido.** Investigando los homónimos de la 92ª-octies salió
lo otro: **51 de los 227 ficheros son COPIAS EXACTAS** (mismo nombre y mismo contenido en carpetas
distintas). No son casos nuevos y el listón de la casa cuenta *planos distintos*: inflaban el
soporte. Regla pura en `Core/Pke/CorpusIdentity` (firma de contenido + `WithoutExactCopies`,
determinista y conservando el orden), aplicada en `--pke-vistas` y `--pke-digest`; los homónimos
con contenido DISTINTO se conservan, que son planos de verdad. **El corpus real son 176 planos**,
y las recetas minadas CAMBIAN — no es cosmética:

| Familia × nivel | Antes (227 ficheros) | Ahora (176 planos) |
|---|---|---|
| Estructuras × fabricación | `o2+i1` (33 % de 54), iso 56 % | **`o2+i0`** (31 % de 39), iso **49 %** |
| Tolvas × fabricación | `o2+i1` (56 % de 61) | **`o3+i1`** (60 % de 42) |
| Estructuras × conjunto | `o3+i1` (51 % de 45), 28 cotas | **`o2+i1`** (48 % de 33), **17 cotas** |

Reparto por nivel sobre planos distintos: **97 fabricación · 53 conjunto · 1 montaje · 25
sin-señal**. El nivel «montaje» pasa de 3 a **1**: los tres eran el mismo AIRPUSH triplicado.

**(3) PKE-P3 — el mapeo de familias no existe, y esa ES la respuesta.** El pendiente pedía mapear
familia-plano → familia-calibración. Medido: son **ejes ortogonales** — la familia de plano es el
PROYECTO (Estructuras, Tolvas…) y la de calibración es la GEOMETRÍA de la pieza (Placa, Eje,
Chapa…). La carpeta «Estructuras» contiene **54 planos de PIEZA**: traducirla a `Estructura` habría
calibrado 54 piezas con los knobs de un ensamblaje — justo el hack que el plan prohíbe.
`Core/Calibration/CalibrationFamilyResolver` resuelve lo que tiene señal y **declara lo que falta**;
`--pke-contexto` ya no busca los knobs por la carpeta. Diagnóstico exacto del grupo K:

- **131 planos**: falta la CAJA ENVOLVENTE del `.ipt` (Placa/Eje/Brida/Soporte son proporciones).
- **68 planos**: falta el iProperty de SOLDADURA del `.iam` (Estructura tiene perfil calibrado,
  Conjunto no; en el plano se ven igual).
- **28 planos**: no tienen modelo emparejado (F25).

Las dos primeras son lecturas BARATAS del modelo —no del plano—, del mismo tipo que D7/D7b: una
pasada por `proyectos3d` resolvería 199 de 227. Queda como **P3b** en PENDIENTES.

## 93ª tanda (2026-07-29) — Vistas de FABRICACIÓN al generador · cotas y radios dentro de la hoja

Dos peticiones del usuario, ambas revisadas antes de tocar nada y ambas implementadas **puras y
tras interruptor** (cambian la salida del generador calibrado). Build 0/0 · suite verde · SIN commits.

**(1) «Que las vistas de los planos de FABRICACIÓN se tengan en cuenta».** La revisión encontró
un hueco mayor del esperado: el plano de PIEZA **no consumía NADA**. `EffectiveViews` solo se
llamaba desde `BuildStandardGridViews` (conjuntos/estructuras); la rejilla de fabricación
(`ComputePartGridCells`) se creaba entera, siempre, sin consultar al conocimiento. Y lo que sí
consumían los conjuntos salía de POLÍTICAS minadas sobre la **familia entera**, mezclando planos
de pieza con planos de conjunto — justo lo que la 92ª-ter demostró que diluye el criterio (misma
familia: pieza 3 vistas y 9 cotas · conjunto 4 vistas y 17 cotas).

Mientras tanto el PKE YA MINABA la prescripción correcta por (familia × NIVEL) y **nadie la
consumía**. El puente: `Core/VirtualDrafter/ViewRecipeStrategy` traduce `ViewRecipePattern` →
`DocumentDecision` con **tres estados honestos** — iso ≥75 % → sí · ≤25 % → no · **en medio null**
(el caso real que lo obliga es `Estructuras×fabricación` con un 49 %: forzarlo en cualquier
dirección sería inventar). Sección, solo dirección POSITIVA (misma regla que la 90ª). El nº de
vistas sale de la MEDIANA. `PolicyConsumptionGate.EffectiveViewsForLevel` encadena receta del
nivel → política de familia → perfil, y `ComputePartGridCells` la aplica con el MISMO filtro que
los conjuntos (la iso cae primero, luego las últimas del planner). Interruptor
**`EnableViewRecipes` OFF por defecto**: es el primer punto de consumo que toca al plano de pieza,
así que exige su corrida A/B + banco.

**(2) «Que las cotas y radios queden dentro del margen de la hoja».** El hueco era real y estaba
**en los dos lados a la vez**: tanto el optimizador como el QA comprobaban «fuera de hoja» mirando
**solo la caja del TEXTO**. El leader de un radio, o la línea de una lineal, podían cruzar el borde
útil sin coste ni incidencia — la anti-divergencia se cumplía, pero midiendo mal los dos.
`SheetGeometry.SegmentsInside`/`OutsideOvershootCm` (primitiva compartida, hoja convexa ⇒ bastan
los extremos; los arcos ya llegan poligonizados) + coste de violación **DURA** en el optimizador
—cuenta como conflicto, o sea que dispara la escalada de hoja igual que un solape— con recargo
proporcional al desbordamiento para desempatar entre candidatas malas, + error `fuera-de-hoja` en
el QA citando los milímetros que se sale. Interruptor **`EnforceGeometryInsideSheet` OFF**: cambia
layout Y score. Ambos lados cuelgan del MISMO interruptor a propósito — si no, el QA marcaría un
defecto que el generador no está intentando evitar.

**(3) Aviso transversal sobre P010 y demás planos concretos** (orden del usuario): las medidas
atadas a planos individuales (P010, P015, P019, P006, P008, P021…) se tomaron con el sistema
**prematuro** —banco pequeño, sin señal E7, sin partición por nivel, corpus con un 22 % de
copias— y **no son criterio hoy**. Avisos puestos en PENDIENTES §B, ARQUITECTURA §7 y la cabecera
de CONTEXTO. El HISTORIAL no se toca: ahí son el relato de lo que pasó.

**(4) F23 en vivo.** Brewmain ✅ (14 min, 1682 líneas) y Fishing ✅ (**79 planos, media 87,3**,
verificado por contenido). El Inkjet arrancó a las 11:58:57 y su log demuestra que el fix hace
exactamente lo que se diseñó: `Profundidad máxima (128) alcanzada en '…PrinterFinalAssy.Harness1.iam':
posible referencia circular entre ensamblajes — no se desciende más (F23)`. **El Inkjet tiene una
referencia circular REAL** en su Cable & Harness: esa era la causa del `0xC00000FD`, y la guardia
la convierte en aviso. ⚠️ A vigilar: el log iba por **7 MB en 90 segundos** de avisos repetidos —
que no se cuelgue no significa que el recorrido sea eficiente.

## 93ª-bis (2026-07-29) — F23 REABIERTO y perseguido hasta la causa: una referencia CIRCULAR

El stress del F23 «terminó exit 0» y no había terminado nada. Lo que costó llegar a la causa:

**(1) El falso verde nº3 del día.** El Inkjet salió `exit 0` tras 13,5 min. Verificado por
CONTENIDO: de **354.858 líneas, 11 eran útiles**; cero planos, cero resumen; murió con
`No se pudo leer ocurrencia de primer nivel: Harness1 (E_FAIL)` → `NullReferenceException`. El
manejador global registraba `ex.Message`, se comía la TRAZA y **no tocaba el exit code**.
Arreglado: traza completa + `Environment.ExitCode = 1`. Sin ese arreglo no había diagnóstico
posible — todo lo demás salió de la traza que empezó a verse.

**(2) F23-bis — el tope de profundidad no era el arreglo.** La guardia de la 91ª limita lo hondo
que baja UN camino, no cuántos caminos hay: con el ciclo del Inkjet el recorrido explora una
cantidad exponencial de rutas y cada una llega a 128 antes de rendirse (**96 MB de log,
354.847 avisos, 13,5 min para no leer nada**). Se sustituye por **detección de CICLO**: ¿está este
documento ya en mi cadena de ancestros? `AncestorChain`, lista enlazada inmutable —extender O(1),
los hermanos comparten cola; copiar un HashSet por hijo es inviable con miles de ocurrencias— y
**un aviso por documento, no por camino**. El tope de 128 queda como red de seguridad.
**Resultado medido**: de 354.847 avisos a **6**, y el árbol se lee ENTERO —Excel de piezas +
«Estructuras detectadas: 9 de 9»— en **46 segundos**.

**(3) F23-ter — no había UN culpable, había dos.** Con el lector arreglado el Inkjet **siguió**
cayendo con 0xC00000FD, y la traza (ya visible) señaló a
`DrawingLayoutHelpers.SuppressUnresolvedReferences`: un **segundo par mutuamente recursivo**
(`ComponentOccurrences` ↔ `ComponentOccurrence`) con la misma forma y el mismo ciclo debajo, que
la anatomía de la 91ª no cubrió. Mismo tratamiento: iterativa + cadena de ancestros + aviso
único. La sobrecarga de una ocurrencia se conserva y delega, así que ningún llamador cambia.

**Causa raíz, ya nombrada**: el Inkjet tiene una **referencia circular real** en
`AIP\Cable and Harness\PrinterFinalAssy.Harness1.iam`. No era un ensamblaje «muy profundo»: se
contiene a sí mismo.

**(4) F23-quater — no eran dos, eran CUATRO.** El intento 2 (con `SuppressUnresolvedReferences`
arreglado) volvió a caer a los 60 s, ya en `DrawingCreator.CollectOccurrences`. En ese punto se
dejó de ir uno a uno: **barrida del código** buscando métodos que reciben `ComponentOccurrence(s)`
y se invocan a sí mismos → la lista completa son **cuatro** recorridos del árbol, y el cuarto
(`DrawingCreator.CollectLeafPaths`) habría caído en el intento siguiente. Arreglados los dos que
quedaban de una vez.

Matiz de diseño que merece la pena: **no todos necesitan lo mismo**. El LECTOR necesita la cadena
de ANCESTROS (el mismo subensamblaje puede aparecer legítimamente en ramas distintas y hay que
contarlo en cada una: un conjunto global lo contaría una sola vez y falsearía el árbol). Los tres
RECOLECTORES, en cambio, producen un mapa o un conjunto indexado por ruta donde el primero gana,
así que les basta un conjunto GLOBAL de visitados — más simple y, de regalo, convierte en lineal
lo que era exponencial.

**Cronología de las tres corridas** (cada una destapó la siguiente capa): 13,5 min y 96 MB sin
leer nada → 90 s leyendo el árbol entero y muriendo en `SuppressUnresolvedReferences` → 60 s
muriendo en `CollectOccurrences` → intento 3 con los cuatro arreglados.

**Estado al escribir esto**: build 0/0 + suite verde en main; Brewmain ✅ y Fishing ✅ (79 planos,
media 87,3) cerrados de la tanda anterior; el Inkjet corriendo con los cuatro recorridos
arreglados. **F23 NO se da por validado** hasta que genere planos de verdad — y el criterio es el
contenido del log, nunca el exit code. Reglas nuevas en INVENTOR_BUGS §STACK OVERFLOW (incluida la
barrida que encuentra los cuatro) y §BUGS PROPIOS 1-bis.

## 93ª-ter (2026-07-29) — Revisión metodológica del 2º analista + cierre del refactor v4

**(1) PLAN_CRITERIO_DEL_DELINEANTE.md** — la revisión del segundo analista (canal manual de
`conocimiento.md`) es de MÉTODO, no técnica, y **se acepta entera porque los números de hoy ya la
respaldaban**: el sistema suponía que los 227 planos son «la forma correcta» de acotar cuando
pueden mezclar estilos, delineantes, épocas y criterios. Evidencia propia acumulada: 22 % de
copias exactas · el `PlanoId` no identifica un plano (36 homónimos) · y el ÚNICO eje que se llegó
a estratificar —el NIVEL— **cambió el criterio** (misma familia: pieza 3 vistas/9 cotas vs conjunto
4/17). Tres fases, con lo que ya existe mapeado para no reinventar nada:

- **E — Estratificar ANTES de extraer**: los seis ejes (empresa/familia/tipo de pieza/proceso/
  complejidad/norma) con su señal actual declarada — dos están CIEGOS hasta P3b —, `CorpusStratum`,
  minado con **degradación explícita** de ejes (el patrón dice en qué estrato vive) y **detector de
  contradicciones** entre estratos, que son la señal más informativa del corpus y no ruido a promediar.
- **D — El DELTA DE CRITERIO como artefacto**: `CriterionDelta` pasa de «qué difiere» a «qué
  DECISIÓN lo explica» + el knob que lo expresaría (o «ninguno», que es como salió D9 sin tener el
  tipo formalizado). Las cuatro piezas —modelo, motor, biblioteca humana, comparador— ya existen.
- **P — Pocos cientos de PRINCIPIOS, no miles de reglas**: Situación→Objetivo→Criterio→Decisión→
  Resultado, que encaja columna a columna con lo existente (estrato · `ObjectiveVocabulary` ·
  `WhyChain` · respuesta canónica · Behaviour Score). Hoy darían **0** (0 % causal): punto de
  partida honesto. La disciplina F15 no se toca — y se anota el riesgo real: un estrato más
  específico tiene MENOS soporte, así que la tentación de bajar el umbral aparecerá.

**(2) v4/E5 cerrado — el catálogo se pregunta en orden CAUSAL** (`ByCausalPriority`). No se
reordena el catálogo (sus ids los citan los 541 hechos ya minados): se ordena **el orden en que se
pregunta**, con el objetivo dominante y los porqués de vista/referencia en cabeza y las preguntas
de etiqueta detrás como soporte de evidencia. Era la pieza que faltaba del refactor v4.

**(3) El puente de vistas ya tiene datos**: App carga `recetas-vistas-pke.json` en
`PolicyConsumptionGate.ViewRecipes` y lo dice en el log (aplicándose vs solo cargadas). Con
`EnableViewRecipes` OFF —el default— no cambia nada.

**(4) Limpieza**: `P-cli` sale de PENDIENTES (el verbo `--casos` ya existía desde la 90ª-ter).

Build 0/0 + suite verde en copia aislada (Inventor ocupado con el Inkjet). SIN commits.

## 93ª-quater (2026-07-29, tarde) — El estancamiento del Cartridge Seat: diagnóstico, corrección de CONCEPTO (fabricada≠comercial) y las 5 palancas PERF

**El caso**: durante el stress F23 del Inkjet, `cartridge seat.ipt` consumió **19 minutos**
(su hermana `Cartridge Seat Retainer.ipt`, 77 s). Diagnóstico con datos: **979 cotas conservadas**
× 5 vueltas de escalada × COM (~114 ms/cota en dedup, imposible en código puro) + 160 vallas de
detalle fallidas (síntoma, no causa: con 979 cotas todo es clúster denso).

**(0) Corrección de CONCEPTO por orden del usuario («se debe distinguir bien la de fabricación
de la comercial»)**: el primer análisis atribuyó el fallo al perfil Commercial asumiendo «pieza
comprada» — FALSO: el clasificador dice `MachinedPart`; llevaba ese perfil porque
`DrawingPurposeAnalyzer` mapeaba **por EXTENSIÓN** (`.ipt`→Commercial, 73ª). Doble contradicción
descubierta: las compradas de verdad NI GENERAN plano (`GenerateDrawing=false` aguas arriba), así
que el perfil Comercial se aplicaba exactamente a las piezas NO comerciales. **Arreglo**:
`Resolve(filePath, ComponentType, fallback)` — un `.ipt` solo es Comercial si el
`ComponentClassifier` lo marcó comprado (`Commercial`/`StandardPart`); la fabricada va al
propósito del flujo (Part→Manufacturing); clasificación desconocida = fabricada (no inventar).
**Neutro en salida hoy** (Commercial≡Manufacturing desde la 74ª, que queda INTACTA) — cambia que
el log deja de mentir y que una futura diferenciación del perfil caerá sobre las piezas correctas.
`DrawingPurposeAnalyzerTests` reescritos con el caso real como primer test.

**(1) PERF-2 — PRESUPUESTO DE COTAS POR HOJA, cableado y GATED**: `DimensionBudgetPlanner`
(Core/Layout, puro+test: críticas JAMÁS se recortan aunque revienten el techo, descartadas
declaradas, determinista, Unlimited=previo exacto) invocado en `Produce` tras el filtro de perfil
y **ANTES del dedup** (el recorte abarata todas las fases COM posteriores). Pesos =
`DimensionPriorityAnalyzer` + suelo semántico (cadenas: aún no detectadas en esa fase, lista
vacía). Estadística `presupuesto_descartadas`. Knob `pipeline.dimension_budget_limit` (0=OFF
vigente; sugerido 120 pieza/200 conjunto — el fino es del A/B, D7).

**(2) PERF-3 — LEER COM UNA VEZ, ACTIVO**: caché de `TryTextBox` por vuelta en el pipeline
(`EnableTextBoxCache=true`; invalidación en las 2 escrituras de `Text.Origin` — abanico y ⌀
fuera de vista — y vaciado tras cada migración a detalle) + **`SnapshotReader.Read(...,
includeDimensions:false)`** en densidad/presión: esos dos cálculos solo usan vistas/borde/tablas
pero pagaban ~5 lecturas COM × cota × llamada que se tiraban. No cambia ninguna decisión;
validación = próxima corrida IDÉNTICAS. REVERT: `EnableTextBoxCache=false`.

**(3) PERF-4 — SALTO DE PELDAÑOS de la escalada, GATED**: `SheetEscalationPlanner` (Core,
testeado con los números del caso) predice qué tamaños intermedios seguirán saturados (área de
anotaciones × (h_texto_nueva/h_actual)² / área libre nominal vs `DenseThreshold` 0,35 del
delineante) y salta directo al primero que promete, DECLARANDO los saltados. Conservador por
construcción (vistas asumidas constantes → sobreestima el libre → duda antes de saltar). Knob
`layout.enable_density_sheet_jump` (OFF vigente — cambia elección de hoja → A/B).

**(4) PERF-5 — GUARDIA DE TIEMPO POR PLANO, ACTIVA a 300 s**: pasado el tope, la escalada
degrada UNA vez — sin multi-arranque (RestartCount 0), sin peldaño de redistribución ni reintento
QA — y lo declara (log + estadística `presupuesto_tiempo_agotado`). La escalada de hoja SIGUE
(dejar solapes por tiempo sería un plano peor, no más barato; se recorta el pulido, no la
corrección). Knob `layout.plane_time_budget_s` (300 vigente; REVERT 0).

**Cableado común**: los 3 knobs nuevos en `CalibrationParameterBinder` (explorables por la
nocturna). Tests nuevos: `SheetEscalationPlannerTests` + caso presupuesto en
`DimensionPriorityTests` + `DrawingPurposeAnalyzerTests` reescritos. PENDIENTES §PERF
actualizado (PERF-1 descartado por premisa falsa — lección: leer el porqué de una decisión antes
de «arreglarla»).

Build 0/0 + suite verde en copia aislada `build-93` (Inventor ocupado con el Inkjet).
**COMMITEADO Y PUSHEADO por orden del usuario: `6e9ec44`** (45 ficheros — incluye el refactor
v4 PKE de la sesión paralela). ⚠️ El hook saltó la CI (Inventor abierto, regla 50ª): correr
`.\tools\CI.ps1` cuando quede libre.

## 93ª-quinquies (2026-07-29, nocturna autónoma 14:00-03:00) — La noche de las A/B: PERF adoptado, el Inkjet TERMINA, V-recetas al estilo del delineante, D9 primer disparo

**Encargo del usuario**: sesión autónoma recurrente hasta las 03:00 — plan desde PENDIENTES,
corridas, calibración con extracción de conocimiento (pipeline PKE conectado al analista LLM),
comparación generado-vs-227, documentación continua en `contexto_ausente.md` (NUEVO — el diario
completo de la noche, ciclo a ciclo, con el mapeo de datos) y apagado del equipo al cierre.
SIN COMMITS (la orden de la tarde fue puntual; el árbol queda para revisión del usuario).

**Corridas y veredictos (todo por contenido de log, jueces en cada paso):**
- **F23 CERRADO**: el Inkjet del stress murió por el TIMEOUT de 90 min del script (57 IDW, 0
  crashes) — no por F23. Con PERF-2/4/5: **TERMINA — 3h30, exit 0, 117 planos + resumen**.
- **PERF-2 (presupuesto 120) y PERF-4 (salto de escalada) ADOPTADOS** tras A/B doble: 14142
  byte-idéntico con jueces verdes; Inkjet de no-terminar a terminar con score medio idéntico
  (75,9=75,9 en 46 planos comunes); `cartridge seat` −34 %. PERF-3 validado IDÉNTICAS; PERF-5
  activó 10 guardias solo en patológicas.
- **Geom-hoja: NO adoptado con hallazgo**: destapó un defecto real invisible (P008: cota fuera
  358 mm) y acercó leaders al delineante (65,7→38,9 mm), pero el optimizador no corrige ese caso
  → banco regresa permanente. Decisión de banco/rescate = del usuario (B5).
- **V-recetas ADOPTADO** tras cazar y arreglar un bug real en la A/B (`First()` sin iso tiraba
  todas las piezas con receta): Soportación 94,7→95,1 con piezas 3v sin iso (= receta humana
  soporte 39); Tolva neutra con 1 regresión explicada; control 14142 intacto.
- **D9 primer disparo real** (`CreateProfessionalAssemblyDrawing`, fila A3): el Depósito generó
  su `_Conjunto_Acotado` — 31 cotas (antes 0; humano 46), 5 vistas, secciones — a Score 38.
  Flag OFF con evidencia; tanda propia definida (escala/hoja de conjuntos + angulares de bocas).
- **Sonda de calibración** (8 evals, 53 min): el mejor punto CONSERVA los knobs PERF adoptados;
  adopción por familia persistida en `calibracion-perfiles.csv` (mecanismo propio, biblioteca
  versionada de hoy).
- **J2 cableado**: el banco lista `violaciones_normativas` (informativo) y con
  `EnforceNormativeGate=true` son regresión sobre el score. Testeado; gate duro OFF hasta que
  haya detector normativo activo.

**Conocimiento extraído (pipeline PKE + analista):**
- **D7b re-extraído**: montaje 1→**36 planos**; receta `Estructuras×montaje` (soporte 24).
  **P1c**: digests limpios 176 (51 copias fuera); candidatos se sostienen; `repetidas-espejo`
  18/19 (95 %).
- **Delta de criterio** (`227_idw\pke\delta-criterio-nocturna.md` + 11 hechos nuevos): DELTA-1
  el motor acota DE MENOS en fabricación (3,5 vs 8,3 de media; P008 4 vs 17 — hueco de
  GENERACIÓN, cauce ALIGN/F24) · DELTA-2 iso excepcional en fabricación (2/97) · DELTA-3 el
  delineante secciona 3/6 piezas · DELTA-4 el conjunto humano CONCENTRA (Tolva 18v/128n) ·
  DELTA-5 montaje = globos+tabla+cotas juntos. Estratificado: **la sección es EL rasgo dominante
  del oficio (Tolvas fabricación 88 %)**; tolerancias numéricas 0/176 (Inspection ciega en este
  corpus); 19-24 % de cotas ANGULARES en conjuntos de Tolvas (orientaciones de bocas).
- ⚠️ Método: la métrica de causalidad del PKE sigue 0 % — exige el CAMPO estructurado v4, no un
  «PORQUE» en Rationale; el PKE-P2 real sigue pendiente con su catálogo.

**Estado final del árbol (validado)**: build 0/0 · suite verde · 14142 `20260729_210000` con
banco y validación en verde. Flags: PERF-2/3/4/5 + V-recetas + consumo ON · Geom-hoja, D9,
gate J2 OFF (cada uno con su evidencia y REVERT en el comentario ⚡). SIN COMMITEAR.

## 93ª-sexies (2026-07-30, mañana) — P3b y ALIGN-A0 resueltos · la receta pasa a COMPOSICIÓN y luego a ESTRATO · Geom-hoja y D9 adoptados

Sesión de mañana tras la nocturna. Orden del usuario: resolver ALIGN-A0 y P3b; después adoptar
Geom-hoja y D9; después «todo lo que se pueda de PENDIENTES».

### (1) P3b — LA FICHA DEL MODELO (cerrado)

`Core/Calibration/ModelCard.cs` (puro) + `Inventor/ModelCardReader.cs` (COM) + verbo
`--fichas-modelo`. Lee del MODELO lo que el plano no lleva: caja envolvente, chapa, soldadura y
—añadido después— **geometría interior**. Medido sobre `proyectos3d`: **1732 fichas, 1654 con
caja, 243 chapas, 237 piezas con geometría interior**. `CalibrationFamilyResolver.FromModelCard`
delega en `PartFamilyClassifier` (cero reglas nuevas: un plano y su pieza no pueden clasificarse
con criterios distintos).

**HALLAZGO NEGATIVO, y es importante**: **0 de 180 `.iam` llevan el subtipo WELDMENT** de
Inventor — ni por `ComponentDefinition` ni por `SubType`, ni una sola detección en todo el
histórico. El delineante NO modela sus estructuras como ensamblajes soldados de Inventor. La
señal que `CalibrationFamilyResolver` llevaba meses declarando como «la que falta» **no existe en
este corpus**: Estructura vs Conjunto necesita otro discriminante (candidatos: carpeta del
proyecto, presencia de piezas soldadas). Anotado en el propio resolutor.

### (2) ALIGN-A0 — VEREDICTO, y es NEGATIVO (cerrado)

`Inventor/AlignmentProbe.cs` + verbo `--align-a0`. Mide la cadena en TRES eslabones separados
(cota → `GeometryIntent` → `DrawingCurve` → `ModelGeometry` + identidad), porque cada uno puede
romperse solo. Sobre planos MANUALES del corpus:

| Eslabón | Resultado |
|---|---|
| cota → GeometryIntent | **338/338 (100 %)** |
| intent → DrawingCurve | **100 %** |
| curva → ModelGeometry | **0** |
| identidad estable | **0** |

Se controló la hipótesis obvia (que el modelo no estuviera cargado): la sonda se repitió
ABRIENDO el modelo referenciado antes de sondear, y sigue dando 0. **Veredicto: el puente
cota→modelo NO existe por esta vía en los planos del delineante. ALIGN A1-A4 hay que
replantearlos** — la vía que el plan daba por buena está descartada. Nota: `ModelGeometry` SÍ
funciona en producción para la sonda de oclusión de ENSAMBLAJES, así que el fallo es específico
de estos planos manuales, no de la API.

### (3) Geom-hoja — ADOPTADO tras arreglar lo que lo bloqueaba

La A/B nocturna lo dejó OFF porque destapaba un defecto real (P008: geometría 358 mm fuera) que
el generador no sabía corregir. Dos piezas nuevas:

- **`RescueOutOfSheetGeometry`**: acerca la cota a su elemento (búsqueda acotada sobre la recta
  texto→ancla) hasta que su GEOMETRÍA entra en hoja. El rescate de TEXTOS no bastaba: la línea de
  cota y sus auxiliares siguen su propia trayectoria.
- **SEVERIDAD según lo que el generador podía hacer**: si el rescate podía arreglarlo y no lo
  hizo → ERROR; si NINGUNA posición del texto lo resuelve → aviso `pro-fuera-de-hoja` (visible,
  sin gatear el banco). Misma doctrina que el resto de los `pro-*`: informar de lo inevitable sin
  convertirlo en regresión del generador.

**Resultado: P008 pasa de 90 a 100** y el banco queda VERDE.

### (4) D9 — ADOPTADO tras encontrar su causa real

El Score 38 de la nocturna no era del motor de acotado sino de la **elección de hoja**: el
criterio vigente acepta cualquier tamaño con tal de que la escala sea legible, y eso mete un
conjunto a 1:50 en A3 con las vistas «reducidas». Nuevo criterio de **OCUPACIÓN** (≥1/3 de hoja;
extremo bajo de la banda medida al delineante, 46-56 %). **Acotado por medida**: aplica SOLO al
conjunto acotado (`ConjuntoAcotadoEnCurso`), porque en las estructuras costaba un punto sin ganar
nada (E02 97→96). **Depósito: 38 → 45 → 65.**

### (5) V-RECETAS v2 — LA RECETA ES UNA COMPOSICIÓN, NO UN RECUENTO

El nudo que la nocturna dejó abierto (Soportación: documento 73→62). La receta ya traía
`MedianOrtho`/`MedianSection` y se perdían al reducirla a «N vistas + iso sí/no»:

- `DocumentDecision` lleva ortogonales y secciones POR SEPARADO.
- `ProfileViewsConfig.MaxOrthoCount`: el recorte cae sobre ORTOGONALES y **la iso deja de caer
  primero** cuando la receta la incluye (el caso Tolvas `principal-mas-iso`).
- **SECCIÓN en el plano de PIEZA**: `SectionPlanner` existía pero solo lo llamaba el flujo de
  estructura; las celdas del grid de pieza se llaman igual (`Frontal`/`Trasera`), así que es
  reutilizable tal cual. Ocupa la celda de la Trasera y SE ACOTA (es vista de fabricación).
- **DELTA-3 resuelto**: la señal de geometría interior era barata y estaba en el árbol de rasgos
  (taladros CIEGOS + cajeras/vaciados). El «nudo» de que dependía de ALIGN era FALSO.
- **Doble llave**: sección solo si la receta la prescribe Y el modelo tiene interior.

**Medido (Soportación, Behaviour vs delineante)**: 79·73·87·76 (sin recetas) → 75·**62**·87·76
(receta v1) → **84·77·86·88** (receta v2). El eje documento no solo recupera: supera la línea de
partida.

### (6) CRIT-E — MINADO ESTRATIFICADO (desbloqueado por P3b)

`CorpusStratum` (6 ejes; los ciegos DECLARADOS, jamás rellenados por descarte; degradación que
suelta un eje cada vez) + `StratifiedMiner` (busca el estrato más específico con soporte y **deja
constancia del camino**) + `FindContradictions` + verbo `--minar-estratificado`.

**Corrido sobre los 168 planos con digest (1008 observaciones, 76 patrones). El criterio de
aceptación del plan SE CUMPLE: 60 patrones viven en un estrato MÁS FINO que (familia × nivel)**.
Y aparecen **5 CONTRADICCIONES** con soporte a ambos lados:

| Pregunta | Estrato A | Estrato B | Eje |
|---|---|---|---|
| nº vistas | Estructuras·chapa·simple: **1-2** (8) | Tolvas·chapa·simple: **3-4** (20) | familia |
| sección | Estructuras·chapa·simple: **no** (8) | Tolvas·chapa·simple: **sí** (22) | familia |
| nº vistas | Estructuras·chapa·**media**: 5+ (10) | Estructuras·chapa·**simple**: 1-2 (8) | complejidad |
| nº vistas | Diseño mec.·chapa·simple: 3-4 (6) | Estructuras·chapa·simple: 1-2 (8) | familia |
| sección | Diseño mec.·chapa·simple: sí (6) | Estructuras·chapa·simple: no (8) | familia |

Detalle en conocimiento.md §6.9 · informe en `227_idw\minado-estratificado.txt`.

### (7) CRIT-D — el tipo del DELTA DE CRITERIO

`CriterionDelta` (aspecto · qué hizo el motor · qué el humano · **decisión que lo explica** ·
knob o `SinMecanismo`) + `CriterionDeltaRanker` (magnitud RELATIVA, no diferencia absoluta;
agrupa candidatos a mecanismo por su decisión — así nació D9 con 3 casos). **Falta el PRODUCTOR
automático** desde `--comparar-decisiones`.

### (8) J2 — gate normativo en el banco (cableado en la nocturna)

El veredicto de `--banco` LISTA las `violaciones_normativas` siempre; con
`QualityBaseline.EnforceNormativeGate=true` son regresión POR ENCIMA del score. Estaba OFF por no
tener detector activo; con Geom-hoja adoptado **ya lo tiene**.

### (9) RECETAS POR ESTRATO (paso 1 del orden validado por el usuario)

`ViewRecipe`/`ViewRecipePattern` ganan los ejes finos; `ViewRecipeMiner` mina a TRES niveles y
emite todas las recetas con soporte (el consumidor coge la más específica y **degrada sola**);
`ViewRecipeStrategy.Find` elige por estrato. En generación el tipo sale de la ficha y la
complejidad de un **PROXY declarado** (rasgos del modelo: el nº de cotas no existe antes de
dibujar, es el resultado).

**Re-minado real: 5 recetas → 15.** Y `Estructuras×fabricación` se descompone:

| Estrato | Receta | Soporte |
|---|---|---|
| **General (la vigente)** | `o2+i0` — **3 vistas**, sección 15 %, iso 49 % | 39 |
| Fino | `o1+i0` — 1 vista, sección 8 % | 13 |
| Fino | `o3+i0` — 4 vistas, sección 4 % | 25 |
| Fino | `o7+i0` — 7 vistas, sección 0 % | 12 |

**Las «3 vistas» de la receta general no son de ninguna pieza real**: son el promedio de piezas
que llevan 1, 4 y 7 — igual que el 49 % de iso que bloqueó la sección por la mañana.
**Su A/B: ADOPTADA con matiz honesto.** Banco VERDE (`1 mejora, 23 iguales`,
`output60730_101244`) y Behaviour de Soportación **84·77·86·88 — IDÉNTICO** al de la receta
v2 sin estrato. Lectura: en Soportación las piezas emparejadas caen en un estrato cuya receta
fina COINCIDE con la general, así que el efecto es neutro *en este proyecto*. La ganancia del
estrato está donde las recetas DIVERGEN (las 5 contradicciones medidas), y eso exige un proyecto
de esos para medirse. Se adopta porque el banco no regresa y el minado es sólido — **sin
atribuirle una mejora que no se ha medido**.

### Consecuencia de método que deja abierta esta sesión

Si la receta de vistas perdía así el criterio agrupando por (familia × nivel), **los otros
mineros que agrupan igual están perdiendo lo mismo**: `DraftingPatternMiner`, `FactMiner`,
`DecisionMining` y `PlanPatternMiner`. Es el siguiente frente natural, ahora con evidencia.

### Estado del árbol

Build 0/0 · suite verde (con `CriterioDelineanteTests` nuevo) · **banco VERDE** en la validación
del 14142 (`todo igual o mejora: 1 mejora, 23 iguales`).
**COMMITEADO Y PUSHEADO por orden del usuario: `1eae251`** (38 ficheros — incluye la nocturna
93ª-quinquies y toda la documentación). ✅ **CI formal PASADA** (la primera desde la 92ª): build 0/0 · suite · banco · Validation Framework **89 pass / 0 fail / 1 skip**.

---

## 93ª-septies (2026-07-30, tarde) — El handoff EJECUTADO: productor de CRIT-D, gate J2 duro… y un bug de datos que corrige conocimiento ya escrito

**Encargo**: «revisa los documentos de contexto, arquitectura, historial, bugs, conocimiento y
pendientes, y ejecuta el handoff de la siguiente sesión». Es decir, los pasos 1 y 2 de
[PLAN_SIGUIENTE_SESION.md](PLAN_SIGUIENTE_SESION.md) (el 0 ya lo había cerrado otra sesión en
paralelo con el commit `1eae251`).

### PASO 1 — CRIT-D ya tiene PRODUCTOR (el tipo existía; nadie lo emitía)

`Core/DecisionMining/CriterionDeltaProducer.cs` (puro, testeado) + `DeltaRuleCatalog.Vigente` con
las cinco reglas **declaradas** (DELTA-1..5 de la nocturna), cableado en `--comparar-decisiones`:
cada comparación escribe ahora `criterion-deltas.json` y un informe legible cuya cabecera es la
métrica que de verdad importa — **el % de diferencia que NO sabemos explicar**.

Reglas de honestidad que implementa, todas heredadas de lecciones anteriores: la decisión y el knob
**no los deduce el código** (si ninguna regla encaja → `SinMecanismo`, resultado de primera clase);
un eje que falta en un lado **no se compara** (`BalloonCount` null ≠ 0, lección D7b); por debajo de
`UmbralMagnitud` (0,10 relativo) no hay delta —es redondeo—; y una regla solo aplica al NIVEL donde
se midió. Detalle de la cadena: ARQUITECTURA §19.

**Medido sobre 4 corridas × el corpus de 227** (criterio de aceptación del plan, cumplido):

| Corrida | Deltas | Reglas reproducidas | Sin mecanismo |
|---|---|---|---|
| 14142 `20260729_084604` (7 planos emparejados) | 34 | **DELTA-1 ×5** · DELTA-2 ×3 | 91 % |
| Depósito `20260729_092607` | 9 | **DELTA-4** (cotas 0 vs 46 · secciones 0 vs 2) | 100 % |
| Tolva `20260729_094537` | 15 | **DELTA-4** (0 vs 128) + DELTA-1 | 100 % |
| Soportación `20260730_102224` | 16 | DELTA-1 (viga IPE 9 vs 22) | 100 % |

De paso hizo falta un arreglo real: el nivel salía `sin-senal` porque los `*.decisions.json` del
corpus manual no traen `ModelExtension` — se respalda en la **ficha del modelo** (P3b), que sí la
tiene. Sin eso ninguna regla del catálogo podía aplicar (todas son por nivel).

### PASO 2 — Gate J2 DURO encendido, con su medida delante

`QualityBaseline.EnforceNormativeGate = true`. La trampa del paso era encenderlo sobre defectos que
el generador no puede corregir (banco rojo permanente), así que primero la medida: **0 de 25 planos
con `violaciones_normativas`** en `20260730_101244` y en `20260730_094107`. A/B de `--banco`: **exit
0 con el gate OFF y con el gate ON**. Fuera del banco el gate sí tiene trabajo — el Depósito
`20260730_095028` trae un `[duplicados]` y un `[fuera-de-hoja]`, ambos corregibles, que es
exactamente lo que debe ver. REVERT: `false`.

### ⛔ El hallazgo de la sesión: la LEGENDA del array del digest estaba PERMUTADA

Al cruzar los deltas producidos con la tabla escrita a mano de la nocturna, los números no cuadraban
en las piezas del 14142. La fuente primaria (`*.decisions.json`, leída por COM) dice de P008
`iso=1, sec=0`; la tabla a mano decía `iso=0, sec=1`. La causa: el digest escribe
`v = [total, orto, DETALLES, ISO, SECCIONES]` —y así lo leen `PkeDigest` y el `KnowledgeValidator`—
pero `--minar-estratificado` (93ª-sexies) declaraba `[total, orto, iso, secciones, detalles]` y leía
los tres últimos permutados: **minaba `uso-iso` de los detalles y `uso-seccion` de las isos**.

Lo que se cae con ello (todo re-medido, conocimiento.md §6.10):
- «**La sección es el idioma del oficio**: Tolvas fabricación 88 %» → ese 88 % es el % de **ISO**.
  La sección real en fabricación es **0-17 %**; Tolvas NO secciona en el 83 % de sus planos.
- «**La iso no va en fabricación**» → depende de la **familia**: Tolvas 88 % sí, Diseño mecánico
  60-67 % sí, Estructuras 32-49 % no. No es criterio universal: es del estrato.
- **DELTA-3** («cavidad ⇒ corte») **se queda sin evidencia**; **DELTA-2** se matiza.

Lo que **no** se cae (comprobado, no supuesto): las **recetas de vistas** —las 15 adoptadas y ON en
generación— se minan de campos CON NOMBRE del `decisions.json`, nunca del array; sus números y los
del minero corregido coinciden hoy exactamente. **Ninguna decisión de generación adoptada dependía
del array permutado**, y el camino «sección en el plano de pieza» de V-recetas v2 resulta estar
**inerte** con estos datos (listón `StrongYesPct = 75 %` contra un 0-17 % real).

**Segundo defecto del mismo minero**: `tab` es null en los planos sin tabla y `TryGetProperty` sobre
null lanza, dentro de un `catch {}` mudo → **8 de los 176 digests** (justo los planos sin tabla) se
caían enteros del minado. Corregido; ahora el descarte se cuenta y se declara en la salida.

**CRIT-E re-medido con los dos arreglos**: 176 planos · 1056 observaciones · **85 patrones** · **65
en estrato más fino** que (familia × nivel) · **6 contradicciones** (dos de ellas `uso-iso` por el
eje familia — la corrección de DELTA-2 emergiendo sola desde los datos, y una de control:
globos sí en montaje / no en conjunto).

**Lección de método**: un array posicional sin nombres obliga a repetir su legenda en cada lector, y
basta que uno la escriba mal para fabricar conocimiento falso que suena plausible. Lo cazó **cruzar
dos artefactos que miden lo mismo** (recetas ↔ minado estratificado): esa discrepancia es el
detector, y conviene volverlo a usar.

### Estado del árbol

Build 0/0 (solución entera) · suite **69 bloques verde** (2 casos nuevos en
`CriterioDelineanteTests`) · banco VERDE con el gate J2 ON · **CI formal completa en verde**
(`CI.ps1 -Corrida 20260730_101244`: framework 89 pass / 0 fail / 1 skip).
**SIN COMMITEAR** sobre `1eae251` — 7 ficheros (1 nuevo de Core, `Program.cs`, `QualityBaseline.cs`,
tests y la documentación). Commits solo por orden del usuario.

### Continuación de la 93ª-septies — el inventario de deuda, ejecutado por prioridad

Encargo del usuario a media sesión: «actualiza el plan para que tenga en cuenta todo esto y ve
ejecutándolo». El inventario se levantó **barriendo el código**, no los .md: 244 clases públicas de
`Core`+`Inventor`+`App`, contando referencias reales fuera de su propio fichero. El barrido
**contradijo la documentación dos veces**: `DraftingStandards` NO está huérfano (`DetailFencePlanner`
ya consume sus `DetailScales`), y `LearningLoop` NO está solo esperando volumen — **nadie lo llama**.
Tabla completa en PLAN_SIGUIENTE_SESION §INVENTARIO DE DEUDA.

#### Prioridad 1 — ALIGN A0-bis: ✅ VEREDICTO POSITIVO (y matizado)

`--align-a0` sobre una corrida GENERADA: **50 de 69 cotas (72 %) llegan al modelo** con `Edge`/`Face`
reales, frente al **0 de 338** del corpus manual. Partido por tipo de plano, que es lo que decide el
diseño: **conjuntos acotados 100 %** (41/41) ⇒ N2 viable sin construir nada; **piezas 32 %** (9/28)
porque los intents de las cotas de *Retrieve* traen `Geometry` **null** ⇒ en piezas manda N1
(registrar la curva al crear, dato que el generador ya tiene). Y un límite que no se compra por esta
vía: **la identidad estable sigue en 0 de 50** — dentro de la sesión basta el `TransientKey` (en uso
desde la 84ª), entre sesiones no hay identidad. Detalle: INVENTOR_BUGS §ALIGN-A0bis ·
PLAN_ALIGNMENT_ENGINE §1.4. **A1 queda desbloqueado.**

#### Prioridad 2 — MINEROS-ESTRATO: 1 de 4 hecho, con la medida delante

`DraftingPatternMiner` (el que alimenta `politicas.json`) emite ya sus patrones de documento a TRES
alcances —familia · familia×nivel · familia×nivel×tipo×complejidad— con `PatternScope.Stratum`.
Piezas nuevas: `DraftingPattern.Stratum`/`Especificidad`, contexto propio `Estrato=…` en las
políticas, y **`PolicyRepository.ResolveMasEspecifica`**, que resuelve por ESPECIFICIDAD y no por
prioridad — la distinción importa: un patrón general con mucho soporte no debe tapar al fino, porque
el general **es el promedio de dos criterios**. El consumo va tras
`PolicyConsumptionGate.EnableStratumPolicies` (**OFF**: con el flag en false se prueba solo el
contexto de familia ⇒ salida idéntica por construcción, con test que lo fija).

**Medido sobre los 227 planos + 1422 fichas: 40 patrones de estrato, 10 CONTRADICEN a su familia.**
Criterio de aceptación cumplido, con nombres: `Estructuras×fab×Chapa×media` = **7 vistas** (18/18) y
**iso=no**, frente a 4 vistas e iso=sí de la familia; `Chapa×simple` = **1 vista** (15/15);
`Placa×simple` = **sección=SÍ (92 %)** frente a «no» de la familia; `Tolvas×montaje` = sección=sí.

**Y ese último dato corrige una lectura MÍA de esta misma sesión**: dije que «la sección en
fabricación es 0-17 %, así que el camino de sección de V-recetas está inerte». Cierto a nivel de
FAMILIA, falso en el estrato — `Estructuras×fabricacion×Placa×simple` secciona el **92 %**. DELTA-3 no
era una hipótesis vacía: tenía **el eje equivocado** (geometría interior en vez de tipo de pieza).

Límites declarados: se mina sobre los 227 (con el 22 % de copias; hay que re-medir sobre el limpio de
176) y el `politicas.json` de la RAÍZ **no se ha tocado** (`--sin-raiz`, verificado por hash) — la
generación sigue exactamente igual hasta que el flag tenga su A/B.

**Una trampa cazada en la primera ejecución real**: `Contradicciones` indexaba por
`familia|antecedente` y el mismo antecedente («Angular», «Linear»…) existe en Selection, View e
Importance a la vez → `ToDictionary` revienta con «same key». Es la misma familia de trampa que el
plan avisaba para `Single()/SingleOrDefault()` al emitir patrones a varios alcances. Arreglado con el
tipo en la clave y desempate determinista por soporte.

#### Estado al cerrar

Build 0/0 · suite **69 bloques verde** (3 casos nuevos en `CriterioDelineanteTests`) · **CI formal
completa en verde otra vez tras estos cambios** (banco verde con J2 ON · framework 89 pass / 0 fail /
1 skip). Sigue **SIN COMMITEAR** sobre `1eae251`. Prioridades 3-7 del inventario (cablear E9,
consumir `DraftingStandards`, miniproyectos A3, decidir `politicas-montaje-conjunto.json`, retirar o
usar `FileSystemService`) quedan sin tocar y documentadas.

#### Lectura de `politicas.json` como FIRMA COGNITIVA (segundo analista) — dos consecuencias aplicadas

El usuario aportó un análisis de las 108 políticas leídas como **árbol de decisión** del delineante
(no como base de datos): el tipo de cota decide la categoría, la FAMILIA modula, y sus excepciones
**no son «peros» dentro de una familia — son familias enteras** (Depósitos: 10 vistas, iso 88 %,
sección 100 %). Lectura completa y tabla en conocimiento.md §6.9-ter. Dos puntos eran implementables
al momento, y se implementaron:

**(1) El juez dejaba de medir y regalaba un eje.** El eje `semántica` del `DecisionComparator`
comparaba toleradas y roscas siempre que ambos lados tuvieran texto. Medida nueva sobre el corpus:
de **218** planos con firma semántica, **0 tienen toleradas** y **4 tienen roscas** (media 0,22 %).
Con el delineante a cero, ese eje daba «100 % de acuerdo» por dos ceros —un eje gratis en el
Behaviour Score— y penalizaba al motor por poner una cota de rosca, que es **normativa, no
estilística**. Ahora el eje **se omite cuando ninguno de los dos lados tiene señal**: es la doctrina
que ya regía («un lado sin texto no se compara; omitir ≠ coincidir al 0 ni al 100») llevada un paso
más allá — *dos ceros tampoco son coincidencia*. **Medido en el 14142: Drafting 90 → 89 %, Behaviour
83 → 82 %.** ⚠️ Los Behaviour históricos son ~1 punto más optimistas sobre los mismos datos.

**(2) Una regla del 67 % decidía como una del 100 %, y no se veía.** `DocumentStrategyEngine` consume
políticas sin mirar su `State`. Ahora las notas del plan documental **declaran el estado**: «iso=sí
(67 %, Provisional)» —y el estrato, cuando decide él—. Es aditivo (log/explicabilidad, cero cambio de
salida); **dejar de consumir las Provisional** sí cambiaría la generación y queda como A/B en el plan
(PENDIENTES §POLÍTICA-PROVISIONAL).

Lo que la lectura confirma sin trabajo nuevo: la familia como primer filtro (ya es así), *Inspection*
ciega en este corpus (peso 0,0 desde la doctrina D6, ahora también en el juez), y que el minado por
estrato es la evolución correcta — sus 10 contradicciones son precisamente los «pero si…» que las
políticas de familia no podían expresar.

**Estado final**: build 0/0 · suite 69 bloques verde · **CI formal en verde por tercera vez** tras
estos cambios (banco verde con J2 ON · framework 89 pass / 0 fail / 1 skip) · **sin commitear**.

### Cierre de la 93ª-septies — el inventario ejecutado y los planes depurados

Tres encargos más del usuario, en cadena: ejecutar el inventario de deuda, responder «¿cómo se
acotan bien los planos de fabricación automáticamente?» y **depurar los planes cuyos pasos ya están
hechos y validados**.

#### MINEROS-ESTRATO: los CUATRO, cerrados

`PlanPatternMiner`, `DecisionMiningEngine` y `FactMiner` se suman a `DraftingPatternMiner`. Misma
disciplina en los cuatro: **sin clave de estrato se comportan exactamente como antes** (la clave llega
por parámetro, no por cambio de esquema — así los 541 hechos y los `politicas.json` ya escritos siguen
válidos). El `FactMiner` mina el tercer ámbito con el listón duro del LLM (soporte 20), donde un cero
es un resultado y no un fallo. Y una pieza de criterio: **`PolicyRepository.ResolveMasEspecifica`
resuelve por ESPECIFICIDAD, no por prioridad** — un general con mucho soporte no puede tapar al fino,
porque el general es el promedio de dos criterios.

#### La pregunta central, respondida con lo que el sistema ya sabe

El roadmap del segundo analista se adopta, **corrigiendo dos premisas** que eran de antes de los
arreglos de datos de la mañana: `EnableViewRecipes` **ya estaba ON** (adoptado en la 93ª-sexies), y el
«la iso no va en fabricación (2/97)» venía de la legenda permutada (la realidad: depende de la
familia). Lo que sí se sostiene —y es el núcleo— es que **el motor no tenía presupuesto de cotas por
estrato**: acotaba por defecto y recortaba por espacio. Implementado
(`PolicyConsumptionGate.EnableRecipeBudget`, OFF): el techo pasa del **120 único** a la **mediana
MEDIDA del estrato** — 2 cotas en `Estructuras×Chapa×simple`, 5 en Tolvas, 23 en `Chapa×media`.
Números del corpus, no inventados (D7). Con una honestidad escrita en el propio flag: **esto corrige
el lado «acota de MÁS»; el DELTA-1 no lo arregla un techo** — faltan cotas que *Retrieve* no trae.

#### E9 deja de ser un motor sin consumidor… y su medida confirma la premisa del usuario

Cableado como **diagnóstico** en `DrawingFeatureExporter`. Primera medida (canario 14142): **casi
todos los planos llevan de 1 a 4 ortogonales SIN una sola cota**, y los conjuntos E01/E02/E03 llevan
cuatro cada uno. La petición de la 90ª («no empezar con tantas vistas») queda respaldada por números
propios. Lo que sigue gated, ahora con la causa clara: el arranque reducido exige **generación en dos
pasadas**, porque decidir vistas antes de dibujar necesita el reparto de cotas, que solo existe
después.

#### Huérfanos: de 0 consumidores a cableados (o retirados)

`criterion-deltas.json` → `CriterionDeltaRegistry` → la pregunta **«¿Qué diferencia con el delineante
NO sé explicar?»** en el informe de decisiones de cada plano · `DraftingStandards` → el margen y las
12 escalas del layout salen ya de la norma (**los mismos valores** ⇒ idéntico por construcción) ·
`LearningLoop` → `--minar-decisiones` publica cuánto movió el conocimiento la pasada · `DrawingExporter`
→ verbo **`--exportar-pdf`**, que cierra «los PDFs de los 227» · `FileSystemService` **RETIRADO** con su
interfaz (0 referencias).

#### Corrida de validación y planes depurados

`output\20260730_114901` (9,2 min): **banco VERDE** (2 mejoras, 22 iguales, con el gate J2 ON) y
**0 regresiones** frente a `20260730_101244`. Es la corrida IDÉNTICAS que valida el consumo de la
norma y confirma que todo lo nuevo con flag OFF es inocuo.

Planes depurados con su estado real: **PLAN_SCORES_JERARQUICOS** (J1 y J2 cerrados, con la medida del
gate) · **PLAN_VISTAS_MINIMAS** (motor medido; falta el arranque en dos pasadas) ·
**PLAN_CRITERIO_DEL_DELINEANTE** (fases E y D CERRADAS, P pendiente de causalidad, y las dos lecciones
de método) · **PLAN_ALIGNMENT_ENGINE** (§1.4 con A0-bis) · **PLAN_SIGUIENTE_SESION** (inventario con
lo hecho tachado + la hoja de ruta del acotado automático corregida).

**Estado final**: build 0/0 · suite 69 bloques verde · banco verde con J2 ON · 0 regresiones ·
**sin commitear** sobre `1eae251`.

### 93ª-septies (cierre real) — la A/B que desmiente una recomendación razonable, y el límite del canario

#### El presupuesto de cotas por receta: implementado, medido y REVERTIDO

Encargo del usuario: «`EnableRecipeBudget` es el que más impacto tiene y la A/B son 9 minutos». Se
hizo. Y el resultado va contra la intuición —la del analista y la mía—, así que queda con sus números:

| Juez (Soportación, familia Estructuras) | A (flag OFF) | B (flag ON, techo 9) |
|---|---|---|
| Score medio / mínimo | 96,0 / 88 | 96,2 / 88 (neutro) |
| **Behaviour** | **83 %** | **80 %** |
| Document · Drafting · Layout | 77 · 85 · 88 | **71** · 86 · **84** |

**El techo por receta ALEJA al motor del delineante**, y la explicación estaba medida desde la
nocturna: **DELTA-1** dice que el motor **acota DE MENOS** que el humano (3,5 vs 8,3 de media).
Ponerle un techo a un generador que ya se queda corto solo puede actuar en la dirección equivocada.
**La mediana del estrato es un OBJETIVO, no un TECHO**: acercarse exige GENERAR las cotas que faltan
(cauce ALIGN A1/F24), no recortar las que hay. Flag revertido a `false` con la evidencia dentro de su
propio comentario (`output\20260730_122449` vs `20260730_102224`).

#### Y un límite del canario que hay que recordar siempre

La primera A/B se lanzó sobre el canario 14142 y salió **idéntica… porque el mecanismo no actuó**: el
proyecto `14142-9077-301` **no tiene receta de familia**. Sus 11 planos del corpus se reparten en
**6 fabricación + 4 montaje + 1 sin señal** y ninguno alcanza el soporte mínimo de 8 (`MinSupport`,
el listón de los cinco mineros: por debajo de 8 casos no se generaliza, porque lo que parece criterio
puede ser la casualidad de dos planos).

Dos consecuencias, ya en PENDIENTES:
1. **El canario no puede validar nada que dependa de recetas de familia** — y eso explica
   retroactivamente el «control 14142 intacto» con el que se adoptaron las V-recetas en la 93ª-sexies:
   no era inocuidad, era inacción. Esas A/B van en Estructuras / Tolvas / Diseño mecánico.
2. **Depósitos —el outlier más informativo del corpus— tampoco tiene receta en ningún nivel** (3+2+3):
   justo el caso que más enseña es el que el soporte deja fuera.

#### El orden de la generación: análisis del roadmap contra el código

El usuario pidió analizar antes de ejecutar la propuesta de «planificar antes de dibujar». Resultado
del barrido: **de los 6 pasos propuestos, cuatro ya estaban hechos**, y el que el análisis daba como
«1 minuto, ya existe pero OFF» —`EnableGlobalViewAssignment`— **llevaba ON desde la 79ª tanda**. Lo
que lo hizo tropezar fue un comentario obsoleto en el propio código
(`DimensionViewAssignmentPlanner`: «apagado por defecto»), ya corregido: **la documentación del código
también caduca, y cuando caduca dirige mal el trabajo**. El único paso que es trabajo real sigue
siendo **reordenar a dos pasadas** (planificar → ejecutar), y ahora tiene la medida de E9 detrás.

**Estado**: build 0/0 · suite 69 bloques verde · flags nuevos todos OFF con su evidencia ·
**sin commitear**.

#### Un flag que parecía cableado y no lo estaba (y la pregunta del usuario que lo separó del otro)

Al lanzar la A/B de `EnableStratumPolicies` se revisaron los llamadores y apareció el hueco:
`DocumentStrategyEngine.Decide` sabía resolver por estrato, pero **nadie le pasaba uno** — el parámetro
existía y los dos puntos de consumo reales (`EffectiveViews`/`EffectiveSections`) seguían llamando con
dos argumentos. Faltaba el puente. *(Corrección de la primera redacción de esta entrada: escribí que
«la corrida no mostró ni una decisión de estrato», y eso no era evidencia de nada — las `Notes` de
`DocumentDecision` **no se logan** en ese camino. El hueco es un hecho del código, no del log; y ese
hueco de observabilidad queda anotado como cosa a cerrar.)* Añadido (`PolicyConsumptionGate.EstratoActual()`), con
los MISMOS dos ejes con los que se elige la receta, para que política y receta hablen del mismo
estrato.

El usuario preguntó entonces lo más pertinente: **«¿esto tiene algo que ver con el
`EnableRecipeBudget`?»** — es decir, ¿el veredicto negativo de ayer era también un artefacto de
cableado? La comprobación, con el log delante:

| Flag | ¿Actuó? | Prueba |
|---|---|---|
| `EnableRecipeBudget` | ✅ **SÍ** | **26 líneas** «Presupuesto de cotas POR RECETA del estrato: 9» |
| `EnableStratumPolicies` | ❌ NO | **0 líneas** `Estrato=` |

Así que **el veredicto negativo del presupuesto se sostiene**. Pero la pregunta destapó un matiz que
queda documentado: el techo se resolvió a **9**, la mediana de la receta GENÉRICA
`Estructuras×fabricacion`, y no a las finas (2 en `Chapa×simple`, 23 en `Chapa×media`), porque las
piezas de Soportación **no son chapa** (`IsSheetMetal: false`) y las únicas recetas finas del corpus
son de `Chapa` y `Conjunto`. Conclusión precisa: «un techo de 9 aleja» está medido; «un techo por
estrato FINO» sigue sin probarse.

**Lección**: un flag ON no es un flag que actúa. La prueba de que un mecanismo se ejecutó tiene que
estar en el log de la corrida, y verificarla es parte del A/B — no un extra.

#### A/B de `EnableStratumPolicies`: sin efecto medible — y el porqué vale más que el resultado

Ejecutada con el protocolo completo, por decisión del usuario: backup del `politicas.json` de la raíz,
re-minado con estrato, y **control política a política** — 68 de familia/global **idénticas** + 40
nuevas de estrato (así, con el flag OFF, la salida es idéntica por construcción y el único cambio
posible viene del flag). Corrida en Soportación (familia Estructuras, no el canario).

**Resultado: 0 de 20 planos cambian de composición** (vistas/iso/cotas) y el score medio es
**exactamente el mismo** (96,05, mínimo 88). Al investigarlo aparecieron dos causas, las dos útiles:

1. **En el camino de PIEZA las políticas de estrato son REDUNDANTES.** Desde la 93ª-sexies el plano de
   fabricación se compone en `EffectiveViewsForLevel`, que decide por **RECETA de estrato** y no
   consulta políticas. La receta ya hace —por diseño adoptado— lo que el flag pretendía. Las políticas
   de estrato solo pueden aportar donde NO hay receta.
2. **Y el puente pedía el nivel equivocado.** `EffectiveViews`/`EffectiveSections`, sus dos llamadores,
   son el camino de **conjunto/estructura**, y `EstratoActual()` fijaba `fabricacion` a secas: se
   preguntaba por el grupo equivocado. Corregido — el nivel se **recibe** del llamador y **sin nivel no
   hay estrato** (nunca se adivina). Falta que el camino de conjunto declare su nivel: 1 línea por
   llamador y su corrida.

Flag revertido a OFF con todo esto en su comentario. La raíz se queda con las 108 políticas: las 40 de
estrato son inertes mientras ningún consumidor mire contextos `Estrato=`, y estarán listas cuando el
nivel viaje.

**Las dos lecciones de la jornada, juntas**: *un flag ON no es un flag que actúa* — y comprobarlo exige
mirar la SALIDA, porque el log no siempre delata el camino (las `Notes` de `DocumentDecision` no se
logan). Hoy eso ha ahorrado dos conclusiones falsas: una habría dado por bueno un mecanismo inerte, y
la otra habría atribuido a un flag un efecto que no tuvo.

## 93ª-octies (2026-07-30, tarde-noche) — ALIGN A1, E9 en dos pasadas y tres salvaguardas contra los fallos del día

Encargo del usuario: seguir el plan hasta el final, y además extraer lo productivo de su balance de la
sesión. Lo productivo eran **tres salvaguardas**, no tres funcionalidades — y las tres nacen de fallos
que hoy nos han costado tiempo de verdad.

### ALIGN A1 — la cobertura cota↔arista, generalizada a RECTAS y con certeza declarada

No se construyó nada paralelo (la lección de la mañana): el §5 del `DrawingQualityAnalyzer` ya
emparejaba cota↔arista **para circulares** desde la 84ª. A1 añade lo que faltaba:

| Pieza | Qué es |
|---|---|
| `Core/Alignment/AlignmentMatcher` | Puro y testeado: empareja cotas LINEALES con aristas RECTAS y **declara el nivel** — N1 (construcción) · N2 (intent) · N3 (proximidad). Un N3 **nunca** es exacto; `% de rectas sin cota` es INFORMATIVO (el delineante acota 5-9 de cientos) |
| `Inventor/AlignmentRegistry` | El **enlace N1**: cuando el generador crea una cota con `CreateGeometryIntent` ya sabe su curva — antes se tiraba ese dato y había que re-descubrirlo. Registro por HOJA; no persiste (el `TransientKey` no sobrevive a reabrir: A0-bis midió 0/50) |
| Lectura de **N2** por cota | Intent → `Edge`, o `Intent → DrawingCurve → ModelGeometry → Edge`. Las dos vías cuentan como exacto |
| Salvaguarda | Si los recuentos COM↔snapshot no cuadran, **se descarta el N1 entero**: mejor ninguno que uno desplazado (un «exacto» falso es peor que un hueco) |

**Medido en el canario** (`output\20260730_131919`, banco VERDE y **0 regresiones** — es aditivo):
**N1=3 · N2=3 · N3=0 · sin enlace 7 ⇒ 46 % de las cotas lineales con enlace EXACTO.** Y el detalle que
importa: el conjunto pasó de `N2 0 · sin enlace 3` a **`N2 3 · sin enlace 0`** al cablear la lectura del
intent — exactamente lo que A0-bis predijo (conjuntos 100 %). En piezas el enlace sigue flojo porque la
mayoría de sus cotas las crea *Retrieve*, no el motor: para acotar como el delineante hay que **generar
nosotras las cotas que faltan**, que es DELTA-1 otra vez, ahora por partida doble.

### E9 — el arranque mínimo de vistas, cableado en la escalada que ya existía

El hallazgo que lo hizo barato: **la escalada de hoja ya es un bucle** que recrea vistas y cotas en cada
vuelta y ya tiene peldaños de reintento en la MISMA hoja (layout alternativo, redistribución de escala,
reintento QA). E9 es un peldaño más, con el mismo idioma (borrar cotas → `continue`):

- `DrawingLayoutHelpers.EnableMinimalViewStart` + `MinimalViewsAllowed`: la rejilla se recorta a las
  vistas permitidas de la vuelta (la iso se conserva siempre).
- Peldaño `tryGrowViews`, colocado **junto al reintento QA** y por el mismo motivo: la decisión necesita
  el uso REAL de cada vista y las incidencias de COBERTURA, que solo existen con el QA hecho.
- La decisión es de Core (`MinimalViewPlanner`, testeado desde la 90ª); el builder solo ejecuta: amplía
  el conjunto permitido, lo registra (`vistas_crecidas_e9`) y devuelve true.
- Tope duro en la rejilla completa ⇒ terminación garantizada.
- ⚠️ Límite declarado: las celdas conservan la posición de la rejilla COMPLETA, así que arrancar con
  menos vistas deja **huecos** (no re-reparte el espacio). Es el mismo límite que las V-recetas ya
  adoptadas; re-planificar para N vistas es la mejora natural, con su propia medida.

### Las tres salvaguardas (lo productivo del balance del usuario)

| Lección | Salvaguarda implementada |
|---|---|
| «Un flag ON no es un flag que actúa» | **Observabilidad del consumo**: `PolicyConsumptionGate.LastDecisionNotes` → el builder loga «Decisión aplicada → receta [familia×nivel×tipo×compl]: …» y la publica como `consumo_delineante`. Ahora una A/B puede PROBAR por log que el mecanismo se ejecutó |
| «Cruzar dos artefactos que miden lo mismo es el detector» | **`Core/Pke/KnowledgeCrossCheck`**: coteja recetas ↔ minado estratificado (miden el mismo corpus por caminos distintos: campos con nombre vs array posicional) y reporta discrepancias > 10 puntos. Habría cazado la legenda permutada el primer día |
| «La documentación del código caduca» | **`tools/Flags-Obsoletos.ps1`**: compara el VALOR de cada flag con lo que dicen sus comentarios contiguos. Estado actual: **24 flags revisados, 0 contradicciones** |

El detector de flags se ganó su sitio en el proceso de escribirlo: dio tres falsos positivos seguidos
—ventana corta, ventana demasiado amplia que se colaba en el bloque del flag vecino, y vocabulario
incompleto ('ADOPTADO' faltaba)— y el último fue especialmente instructivo: saltó porque un comentario
mencionaba **otro** flag («`DimensionBudgetLimit = 120`, adoptado por rendimiento»). De ahí que ahora
exija MAYÚSCULAS: en este árbol la afirmación sobre el propio flag se escribe gritada.

### E9 — la primera A/B midió el SUELO (y el suelo es bueno), no el mecanismo completo

La corrida `20260730_133502` (Soportación, `EnableMinimalViewStart` ON) salió con **0 crecimientos de
vista en 21 planos**. El fallo era del criterio, no del motor: como señal de «falta información» se le
pasaron las incidencias de **cobertura** del QA (agujeros/radios visibles sin cota), y **con menos
vistas hay menos aristas visibles**, así que el QA se queja MENOS justo cuando falta más. Corregido a
la señal que sí crece al faltar una vista: **`acotacion-general`** (el QA avisa cuando el TAMAÑO TOTAL
de la pieza no está acotado — con una sola orientación el tercer eje de la envolvente no se puede
acotar) más el recuento de cotas que no caen en ninguna ortogonal presente.

**Pero la corrida no se tira: mide el CASO LÍMITE, y el límite es bueno.**

| | Referencia (E9 OFF) | Arranque mínimo SIN crecer |
|---|---|---|
| Vistas por plano | 3,00 | **2,50** |
| Score medio / mínimo | 96,05 / 88 | **96,45 / 88** |

Dos cosas quedan probadas con eso: (a) **el recorte de vistas ACTÚA** (3 → 2,5 de media; no es otro
flag inerte — y esta vez la prueba está en la medida de la salida, como manda la lección del día); y
(b) **quitar media vista por plano SUBE el score medio 0,4 sin bajar el mínimo**: esas vistas no
aportaban, que es exactamente lo que el diagnóstico de E9 decía (1-4 ortogonales sin una sola cota).

Eso hace la A/B del mecanismo completo más interesante, no menos: si crecer **solo donde falta
información** mantiene el score y sigue bajando las vistas, E9 gana por los dos lados.

---

## 94ª TANDA (2026-07-30) — PASO 0 del plan 94, E9 cerrado en negativo y AUDITORÍA INTEGRAL

> **Estado al cerrar**: build 0/0 · suite 70 bloques · flags 24/0 · cotejo 17/0 · banco VERDE (2 mejoras,
> 22 iguales) · framework 89 pass / 0 fail / 1 skip · **CI TODO OK** (`20260730_144641`). **Sin
> commitear** sobre `8884982`. Relevo completo: [RESUMEN_94_Y_PLAN_95.md](RESUMEN_94_Y_PLAN_95.md).

### PASO 0 — los dos detectores, dentro del CI

`Flags-Obsoletos.ps1` y `--cotejar-conocimiento` existían desde la 93ª-octies con **0 referencias** en
`CI.ps1`: dependían de que alguien se acordase, que es el fallo que pretenden evitar. Ahora son los pasos
**[F]** y **[K]**, tras la suite y antes del corte de `-SoloDominio` (ninguno abre Inventor ni necesita
corrida). El cotejo distingue sus tres exits a propósito: `1` fallo (aviso duro), `2` omitido en amarillo
(sin corpus no se afirma nada), otro fallo.

**Probados por su lado malo**, que es la única forma de saber que un detector detecta: flag contradictorio
inyectado ⇒ CI exit 1 con el build aún 0/0 · corpus con la legenda `v` **permutada** (el bug real de la
93ª-septies) ⇒ **10 discrepancias / 17 grupos** ⇒ CI exit 1 · corpus ausente ⇒ omitido y CI verde.

⭐ **Hallazgo de propina, del mismo género**: el Nivel 1 corría `Core.Tests` con **`--no-build`** y
`src\Core.Tests` **no está en la .sln** ⇒ el Nivel 0 no lo recompilaba y la suite podía dar verde —o
faltarle bloques— sobre el binario de la última compilación manual. Un juez que no ve el código de hoy no
es un juez. Corregido.

### PASO 1 — E9: la causa era real, el techo no estaba ahí

Se corrigió la atribución cota→vista: del **TEXTO** (que el optimizador saca fuera legítimamente) al
**ANCLA** (`InventorDimensions.AnchorPoints` = `IntentX.PointOnSheet`, que está sobre la geometría
dibujada). De paso se unificaron las dos formas de leer anclajes que había en el árbol.

| Config | Crecim. | Vistas | Score | Mín | Behaviour | Document | Layout |
|---|---|---|---|---|---|---|---|
| Referencia OFF `20260730_102224` | – | 3,00 | 96,05 | 88 | **83** | **77** | **88** |
| (a) `sinVista=0` `20260730_133502` | 2 | **2,50** | **96,45** | 88 | 76 | 72 | 73 |
| (b) por ANCLA, 94ª `20260730_142851` | **4** | 2,55 | 96,15 | 86 | 77 | 74 | 73 |
| (c) por TEXTO, viejo `20260730_134236` | 22 | 3,00 | 95,85 | 86 | n/m | n/m | n/m |

La corrección funciona (señal falsa 7-8 → 0-1; crecimientos **22 → 4**) y aun así **ninguna variante
cumple el criterio**. ⭐ **Quitar vistas SUBE el score y ALEJA del delineante** — mismo patrón que la A/B
de `EnableRecipeBudget`, misma raíz (DELTA-1: el motor ya hace de menos). *El QA premia la hoja despejada;
el delineante dibuja las vistas que hacen falta.* Plan C **descartado con medida** (es la variante (a), la
peor en Document). Plan B (re-planificar la rejilla para N vistas) es lo único que queda: el Layout 88→73
pone número al riesgo ya declarado ⇒ **15 puntos en juego**.

REVERT aplicado. **Inercia probada por medida**: canario `20260730_144641` con **25/25 planos idénticos**
a `20260730_131919`, banco verde; y `.decisions.json` **byte-idéntico** al re-extraer un plano de la
referencia con el binario nuevo.

### AUDITORÍA INTEGRAL — 15 entregables en `documentacion/auditoria/`

Extracción programática sobre 334 ficheros `.cs` / 740 tipos + lectura dirigida + corridas reales.
**0 hallazgos P0** ⇒ la regla de parada no se activa. **3 P1**, los tres *huecos de decisión*:

- **F-01 `SCORE CONTAMINATION`**: score y Behaviour se mueven en sentidos opuestos y **solo el score
  gatea**. Dos A/B medidas que el gate habría aprobado y se revirtieron por lectura HUMANA.
- **F-02**: `DocumentPlanner.Plan` tiene **un solo llamador en producción**. Estructura (844 líneas) y
  chapa (370) tienen 0 referencias al `DocumentPlan`; el conjunto no lo construye. **Explica el síntoma
  del Depósito** (4 isos y 0 cotas frente a 12 vistas y 46 cotas) y el «el gate no llega a la generación».
- **F-06**: «qué cota debe llevar este plano» **sin propietario** — el flujo real es Retrieve, luego 11
  fases de filtrado, luego el plano: filtra, no elige.

Gates: **E** (calibración) y **F** (PKE) **PASS** · **A/B/G PARCIAL** · **C** (cotas) y **D** (QA) **FAIL**.
Certificado sano: 0 bypass LLM a política, 541/541 hechos validados, **0 promovibles** sin bajar el listón ·
15 knobs y 24 flags todos con consumidor · 71 de 107 componentes que deciden con test.
Nuevo: son **9 huérfanos, no 6** (`DecisionGraphBuilder`, `ProfessionalKnowledgeGraphBuilder` y
`MultiReferenceConsensus` no estaban en la lista; `ProjectJob` es el único con 0 refs absolutas).

⚠️ **Autocrítica de método**: la primera pasada marcó **134 tipos como muertos**; al refinar, 115 eran
DTO consumidos por `var` y 54 clases usadas por una factoría en su propio fichero. **El real es 9.** De
ahí la regla nueva de la casa: *un recuento automático no es un hallazgo hasta que se ha intentado
refutar*.

### Tres trampas nuevas pagadas

`--comparar-decisiones` exige `--decisiones` antes (sin los `.decisions.json` da «0 generado(s)» y exit 2,
que parece avería) · en PowerShell **`$a` ES `$A`** (un script de comparación pisó sus parámetros y dio
todos los deltas a 0 = falso «no hay diferencias») · el detector de flags **dispara durante una A/B**, y
eso es correcto: se compila directo y el CI verde se exige al estado final.

## 95ª-96ª (2026-07-30/31) — registradas en sus resúmenes

El detalle vive en [RESUMEN_94_Y_PLAN_95.md](RESUMEN_94_Y_PLAN_95.md) y
[RESUMEN_96_Y_PLAN_97.md](RESUMEN_96_Y_PLAN_97.md) (comparador de Behaviour reparado y líneas base
re-medidas · coste de confort H1 refutada/H2 confirmada · poda de vistas mudas, primera A/B positiva ·
`vistas_minimas` por ancla · 2ª pasada del detector de flags).

## 97ª TANDA (2026-07-31) — El ORDEN de la generación: la poda medida plano a plano, el suelo, y podar ANTES de colocar

> Punto de entrada al abrir: RESUMEN_96_Y_PLAN_97. Se ejecutó P1 (confirmar la poda), P5 (deuda del
> detector), y las órdenes nuevas del usuario: **podar antes de colocar**, **re-planificar la rejilla
> de montaje/conjunto** y **cablear los taladros**.

### P1 — la confirmación de la poda se convirtió en su corrección

1. **Depósito**: exit 0 en los 4 ejes… y **delta 0 por inacción**: el comparador casa **1 plano de
   28** (el conjunto, donde la poda no dispara). La corrida no podía decidir. ⇒ regla nueva: **la
   cobertura del comparador manda quién puede juzgar** (canario 10/25 · Soportación 10/20 · Tolva 2 ·
   Depósito 1/28).
2. **Atribución plano a plano** (canario, la corrida de la 96ª): el «+1 en el borde del ruido» era
   **efecto real atribuido** — suben exactamente los 3 planos podados (**+3/+2/+3** de Document) y los
   otros 7 emparejados salen idénticos.
3. **Soportación** (poda tardía sin suelo): media «−1, dentro de tolerancia»… escondiendo **−8** en un
   plano (3→1 ortogonales), **−5** en otro (3→2) y **+5** en su gemela (3→2). ⇒ dos reglas: **un
   promedio no protege del daño concentrado** (las A/B se cierran con la tabla plano a plano) y **por
   debajo de 3 ortogonales el signo es impredecible**.
4. **SUELO ≥3 adoptado** (`MuteViewPruner`, parámetro `minOrthosAfterPrune`): las DOS predicciones
   escritas antes de medir se cumplieron al punto — canario **84·75·89·87** + banco OK (2 mejoras),
   Soportación **80·70·87·82** = su línea base exacta.

### Los dos hallazgos que corrigen a la 96ª

- **«Re-planifica la rejilla» era FALSO**: el regrid colgaba de `EnableMinimalViewStart` (OFF) ⇒
  inalcanzable; y en `StructureDrawingBuilder` —donde la poda actúa— nada re-planificaba.
- **El QA era CIEGO a la poda**: el informe se construía antes de podar ⇒ el «score idéntico / banco
  verde» de la 96ª estaba garantizado por construcción, no era evidencia. El mismo `.quality.txt`
  decía `vistas: 5` y su `vistas_geometria` enumeraba 3.

### El orden del usuario: extraer → clasificar → descartar → COLOCAR

**Diagnóstico del usuario confirmado contra el código**: la poda era el último paso; el daño de
dejar ≤2 ortogonales no era quitar la vista sino **dejar su hueco**. Implementado:

- **`ViewLayoutPlanner.PlanStandardGridViews(…, orthoNames, includeIso)`** (Core puro, 7 casos): la
  rejilla estándar para N vistas — con 4 idéntica al cm a la histórica; con 3, la inferior a todo el
  ancho; con ≤2, una fila a altura completa. La hermana de `PlanPartGrid(…, orthoNames)` que
  montaje/conjunto no tenían.
- **Peldaño de poda previa** en la escalada (`EnablePrunePreLayout`), tras `produceDimensions`.
  ⛔ **La 1ª versión (borrar todo y REGENERAR) la tumbaron dos jueces**: banco rojo (E02 97→96, E03
  96→94) y gate R1 exit 3 en Soportación. Causa medida: regenerar las cotas sobre menos vistas deja
  **uniones sin ancla** (E03: eje Y de 1 a 2 tramos sin cota). Tercera vez que el proyecto mide lo
  mismo: *decidir la composición antes de acotar hace perder cotas*.
  ✅ La versión fiel al orden pedido: **las cotas se extraen UNA vez; se borra solo la vista muda
  (sin cotas por definición) y las supervivientes se MUEVEN a la rejilla re-planificada**. Su A/B
  quedó lanzada al cierre (predicciones escritas en el scratchpad).
- **Taladros cableados** (`EnableHoleViewSelection`, A/B pendiente): (1) composición — si el recorte
  se lleva la vista donde se ven redondos, se repone sustituyendo a la menos importante; (2)
  **atribución del Ø** — `PickOwnerView` prefiere la vista del eje del taladro para diámetros (antes
  ganaba la menos cargada, que no sabe de redondez).

### ⭐⭐ La causa raíz, perseguida por el usuario: el umbral de ancla estaba en PAPEL

El usuario no aceptó «no tengo evidencia» y preguntó tres veces *por qué se pierde el ancla*. Está en
`ScanPositionAnchors`: `MinimumEdgeLengthCm = 0,3` se compara contra la longitud **DIBUJADA** de la
arista, así que el criterio de «arista despreciable» vale **1,5 cm de modelo a 1:5, 3 cm a 1:10 y
6 cm a 1:20**. La misma pieza pierde anclas —y con ellas cotas de montaje— **solo por dibujarse a
otra escala**; al quedarse E03 en A3 1:20, toda arista real de 3 a 6 cm dejó de existir para el
buscador. Explica los dos síntomas a la vez: `sin_ancla` y, por tener menos candidatas entre las que
buscar un par limpio, `cruce`.

Tres reglas nuevas, por orden de causa a síntoma, **con su A/B lanzada al cierre**:
`EnableScaleAwareAnchorFilter` (umbral en cm de MODELO × escala; a 1:10 **idéntico** al de siempre) ·
`EnableAnchorSearchWidening` (el radio se amplía con tope en `span/2`: más allá la cota mediría otra
cosa) · `EnableRelocateOnCrossing` (subir de fila hasta 4 veces y, si aun así cruza, **colocar
igual** — invierte el «mejor un hueco honesto» de la 41ª: *un cruce lo ve el QA, una medida ausente
no la ve nadie*). ⚠️ Sin disimular: a 1:5 el umbral nuevo **endurece** (canario: 111 admitidas / 139
descartadas) — `MinimumEdgeModelCm = 3,0` es constante **sin calibrar**.

### P5 y el eje que suspende en los tres proyectos

- **3ª pasada de `Flags-Obsoletos.ps1`**: knobs numéricos `int/double` de los `.md` contra el código
  (17 vigilados; entiende `0,5`/`1.500`, respeta el relato con `-Detalle`). Probada por su lado malo.
  **5 afirmaciones vivas y falsas corregidas**: `MaxScaleReductionRungs` ×3 (lleva **1** en todo el
  git y en los 5 perfiles; la guardia `AcceptScaleReduction` que se decía inexistente existe) y
  `DefaultMaxCost` ×2 (**440**, no 320).
- **`agrupaciones`**: el único eje del Drafting que suspende en los TRES proyectos (63·57·52, umbral
  90); señal `repetidas-pct` motor 12,5 % vs humano 37 %. Causa localizada: el dedup por (tipo,
  valor) conserva UNA copia y no tenía mando — expuesto como **`MaxCopiesPerDimensionValue`**
  (default 1 = comportamiento exacto), su A/B pendiente. ⛔ `EnableRedundancyPruning` NO es esa
  palanca (es la cadena cerrada ISO 129). Detalle: conocimiento.md §6.11.

### El cierre: las tres reglas de «no descartar», el contrato de fila y la 2ª A/B de la poda previa

**Orden del usuario, literal**: *«no puedes descartar una cota que ha sido elegida como necesaria para
montaje y fabricación por falta de ancla o por cruce; por cruces no se puede descartar ninguna, solo
recolocarla»*. Implementado y **medido**: unión E01 eje Z **6/15 → 9/15**, E03 **2/6 → 3/6**, cotas
E01 22→25, Behaviour 84·75·88·**88**. **Precio declarado**: banco **rojo**, E01 98→81 con 7
`cruce-linea` nuevos — las cotas están, pero cruzando. Decisión del usuario pendiente.

**El contrato de fila** (`RowConstraint`, diseño del usuario): el planificador decide la fila y el
optimizador la respeta pagando `RowViolationCost`. ⭐ **La suite cazó el límite del knob antes de
gastar una corrida**: con el 4000 propuesto de partida el contrato se vuelve **veto** (sale más barato
dejar dos textos encima que salir de la fila) ⇒ **1200**, entre el cruce (800) y el solape (2000). Los
dos límites quedan fijados por test.

**2ª A/B de la poda previa** (a petición del usuario, tras arreglar el umbral de ancla): la predicción
se cumplió — **deja de perder cobertura de unión** (E03 vuelve a 1/4 · 2/6, score 96) —, pero da
83·74·88·88 frente a 84·75·88·88 ⇒ *no aporta*, que no es *daña*. Sigue OFF, y su motivo en
PENDIENTES §6 dice **qué tendría que cambiar** para volver a probarla.

**PENDIENTES depurado por orden del usuario**: 627 → ~200 líneas. Se borró todo lo adoptado o
cerrado; quedan solo pendientes, gateados y **revertidos con su medida y su condición de reapertura**.

Suite **76 bloques** · CI TODO OK · doc: ARQUITECTURA §22 (22.4 el porqué de la poda previa · 22.5 el
umbral de ancla · 22.6 el contrato de fila), CONTEXTO tabla ⛔ +7 filas, conocimiento §6.11,
PENDIENTES reescrito, **[PLAN_EJECUCION_98.md](PLAN_EJECUCION_98.md)** nuevo con los reverts a
re-comprobar.

---

## 98ª tanda (2026-08-03) — Los veredictos del plan 98 · dos planes del usuario · el corpus juzga a las reglas PRO

**Salud al arrancar**: CI TODO OK salvo el banco rojo conocido (E01/E02/E03, precio declarado de las
reglas de ancla). Árbol de la 96ª-97ª sin commitear sobre `e507f05` (sin pushear).

### Los tres veredictos del PLAN_EJECUCION_98 (predicción escrita antes de cada medida)

1. **PASO 1 — contrato de fila: ⛔ NEGATIVO y revertido.** Canario `20260803_070403` (ON) vs
   `20260731_141954` (OFF): E01 `cruce-linea` **8→11**, score 81→79; unión INTACTA (9/15 · 3/6);
   Behaviour idéntico 84·75·88·88 (único delta: E01 Documento 77→79). La predicción («los cruces
   bajan a ≤3») FALLÓ — quedó escrita. Causa de diseño: el paso 3 del reparto (el planner sube de
   fila) no está implementado ⇒ confinar sin válvula convierte el conflicto en cruce.
   `EnableRowContract=false`; la maquinaria queda como patrón (PENDIENTES §6, ARQUITECTURA §22.6).
2. **0.1 — reglas de ancla: ✅ ADOPTADAS por orden del usuario.** Banco **regenerado** desde
   `20260731_141954` (25 planos, ya incluye el conjunto; verde) y línea base del canario añadida a
   `banco-behaviour.csv` (84·75·88·88) ⇒ **gate R1 armado en los 3 proyectos**. Los cruces de E01
   pasan de veto del banco a defecto visible a trabajar.
3. **PASO 2 — umbral de ancla: ✅ 3,0 calibrado por descarte.** Sondas `20260803_074056` (1,5:
   anclas +27 %, unión idéntica, cruces 8→10, banco rojo) y `20260803_075131` (4,5: anclas −16 %,
   TODO idéntico, banco verde). La unión fue INSENSIBLE al rango — dos predicciones falladas
   anotadas. El umbral queda además calibrable por familia (`structure.minimum_edge_model_cm`).

### Los dos planes del usuario, integrados el mismo día

- **[PLAN_SEPARACION_PLANNER_LAYOUT.md](PLAN_SEPARACION_PLANNER_LAYOUT.md)** (1ª entrega): las 6
  capas (Evidence→Understanding→DimensionPlan→ViewPlan→SheetPlan→Layout) cotejadas punto a punto
  contra el código — qué existe, qué es parcial, qué se implementa con su A/B; la reutilización del
  RowContract como patrón de los tiers; `DimensionBudgetLimit` y `MaxCopiesPerDimensionValue`
  reclasificados como GUARDIAS en su comentario.
- **2ª entrega («5 puntos que revisaría»): OBSERVAR ANTES DE RESTRINGIR** — llegó con el cableado
  de «PRO-03/04 al coste» a medias y lo PARÓ (revertido limpio). Implementado en su lugar:
  `ProConfidence` por regla (High/Medium/Low; el Cap hereda) · verbo **`--pro-corpus`**
  (`ProCorpusAuditor` + refactor `ExtractProfessionalFindings`: los MISMOS analizadores del QA
  sobre los .idw humanos) · el alcance como knob (`layout.max_stagger_attempts`, antes const 12).

### ⭐⭐ El corpus juzga a las reglas (227/227 planos, 237 hojas, cruzado con el motor)

Familias mezcladas **43 % humano vs 52 % motor** · estilo-líneas 49 %+38 % vs 56 % · jerarquía
invertida **32 % vs 4 %** (el motor es MÁS estricto que el oficio) · desalineadas **44 % vs 0 %** ·
detalle-colocación 3 % vs 0 % (la única validada) · tolerancias 0 %-0 %.
⇒ ⛔ **«PRO-\* al coste» cerrado en NEGATIVO por medida** — ninguna regla separa humano-limpio/
motor-sucio; penalizar familias habría alejado del estilo. El gap real es la **LONGITUD** (leader
~40 mm humano vs 70+ motor). conocimiento **§6.12** · PLAN_LEGIBILIDAD **§2-sexies**.

### En vuelo al escribir esta entrada

A/B **alcance + gradiente** (el candidato nº 1 del frente de fabricación): corrida ① alcance 24
con gradiente plano (predicción: la longitud NO mejora — control que aísla) → corrida ② alcance 24
+ confort 36 (el experimento que H1 no pudo hacer). Criterio: leader de P010 baja de 237 mm ·
banco verde · gate R1 verde. Predicciones en el scratchpad de la sesión.

**Estado**: build 0/0 · suite **76 bloques** · detector de flags OK (33 flags · 20 knobs · 23 docs)
· banco NUEVO verde sobre su referencia · sin commits (sin orden). Doc: ARQUITECTURA **§23** ·
CONTEXTO tabla ⛔ +2 · conocimiento §6.12 · PLAN_LEGIBILIDAD §2-sexies · PENDIENTES (0.1/0.2/0.3
cerradas, §1.4 reordenado, §1.5 con el plan nuevo).

### 98ª (cont.) — La A/B de alcance cierra en negativo y nace el plan de DETALLES

**A/B alcance+gradiente, 2 corridas con predicción**: ① `max_stagger_attempts` 24 solo
(`20260803_081339`) = banco ROJO 5 planos — el alcance sin gradiente da escapatorias lejanas
baratas (predicho). ② 24 + confort 36 (`20260803_082420`) = **P010 leader_max 237,2 IDÉNTICO,
auxiliar de 29,4 cm inmóvil**, banco rojo. ⭐ El hallazgo que cierra el ciclo H1/H2: **el camino
de vuelta está bloqueado por la GEOMETRÍA** (cruzaría la pila de cotas) — ni precio ni alcance
eran la restricción. Knobs revertidos a 12 (expuestos para calibración). Detector OK.

**3er plan del usuario integrado**: [PLAN_DETALLE_DELINEANTE.md](PLAN_DETALLE_DELINEANTE.md) — el
detalle como DECISIÓN de delineante, no como desatasco. Contratos duros intactos (seguridad de
migración, ≤3, ISO 5455, no-invasión); prioridades: 🟢 P1 `DetailPlacementPlanner` (el DÓNDE —
preferencia con vía de escape, jamás restricción dura) · 🟢 P2 Density→Candidate con
`DetailReason`+confianza (observacional) · 🟡 P3 semántica · 🟡 P4 escala por contenido. La A/B
negativa de alcance es su evidencia: el exilio de cotas se resuelve con composición (detalle),
no con layout. PENDIENTES §1.4 reescrito; PLAN_LEGIBILIDAD y PLAN_SEPARACION enlazados.

---

> 🔒 **TOMO SELLADO al cierre de la 98ª (2026-08-03, ~330 KB)** — las tandas 99ª en adelante van
> en **[HISTORIAL_TANDAS_3.md](HISTORIAL_TANDAS_3.md)** (mismo motivo que el corte 1→2: un tomo
> de bitácora manejable). No añadir más entradas aquí.
