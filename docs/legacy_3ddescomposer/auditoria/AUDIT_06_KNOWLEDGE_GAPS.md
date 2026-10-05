# AUDIT_06 — HUECOS DE CONOCIMIENTO

> El §24 pide comprobar, para cada decisión profesional, si existe un componente responsable. Y el §34
> da el criterio final: si una pregunta importante no tiene respuesta verificable, hay un hueco.

## Tabla del §24 — ¿quién responde a cada pregunta?

| Pregunta profesional | Componente responsable | Veredicto |
|---|---|---|
| ¿QUÉ DOCUMENTAR? | `DocumentSetEngine` + `AssemblyDocumentationPlanner` | ✅ |
| ¿QUÉ VISTA? | `ViewLayoutPlanner` + política nº-vistas + receta por estrato | ✅ (rejilla fija; E9 cerrado en negativo) |
| ¿VISTA PRINCIPAL? | `ViewSelectionKnowledge` + orden de la rejilla | 🟡 orden fijo Frontal→Lateral→Superior→Trasera |
| ¿QUÉ REFERENCIA? | `DatumSelectionEngine` | 🟡 existe y **solo tiene 1 llamada** desde el builder; el eje `referencias` del Behaviour es de los más bajos (72-90 %) |
| ¿QUÉ COTA? | **NINGUNO decide; el pipeline FILTRA lo que Retrieve da** | ⛔ **KNOWLEDGE GAP** (F-06 / DELTA-1) |
| ¿POR QUÉ ESA COTA? | `DimensionSemanticClassifier` da la categoría; el **motivo** no se persiste por cota | ⛔ **KNOWLEDGE GAP** — 0 % de los 541 hechos PKE llevan porqué (listón ≥60 %) |
| ¿DÓNDE COLOCARLA? | `DimensionLayoutOptimizer` (Core puro, 15 knobs) | ✅ la respuesta más sólida del sistema |
| ¿QUÉ OMITIR? | perfil + `DimensionProfileFilter` + presupuesto | ✅ (y medido: omitir DE MÁS es el problema, no de menos) |
| ¿QUÉ REDUNDANCIA ELIMINAR? | `RedundancyResolutionPlanner` + dedup | ✅ |
| ¿QUÉ DETALLE CREAR? | densidad / presión / saturación → `DetailClusterPlanner` | ✅ el **criterio** es geométrico, no funcional |
| ¿QUÉ SECCIÓN CREAR? | política `uso-seccion` + geometría interior (`ModelCard`) | 🟡 doble llave cableada e **inerte** con los datos actuales (listón 75 %) |
| ¿QUÉ ES FUNCIONAL? | `cotas-funcionales.csv` + clasificador | 🟡 fuente **externa y manual** |
| ¿QUÉ ES DE FABRICACIÓN? | `PlaneDocumentKind` + perfil Manufacturing | ✅ |
| ¿QUÉ ES DE MONTAJE? | `UnionCoverage` (cotas de unión entre piezas) | 🟡 mide y **avisa**; medido en la 94ª: `union_eje_z 0/22 colocadas` en el conjunto de Soportación — el aviso existe y nadie lo corrige |
| ¿QUÉ ES DE INSPECCIÓN? | tolerancias / roscas | ⛔ **CIEGO POR CORPUS** (0/218 y 4/218). Correctamente declarado: hace falta otro corpus |
| ¿QUÉ NORMA aplica? | eje 6 de `CorpusStratum` | ⛔ **CIEGO** — no se lee del cajetín. Declarado y nunca rellenado por descarte (que es la conducta correcta) |

## Los cuatro huecos que gobiernan el proyecto

1. **«¿Qué cota debe llevar este plano?» no tiene propietario.** El sistema filtra, no elige. Es la
   causa medida del 3,5 vs 8,3. → **PASO 3 del plan 94**, tanda propia de 2-3 días.
2. **La causalidad está a 0 %.** 541 hechos validados y ninguno con porqué; el listón para principios
   es ≥60 %. Bloquea CRIT-P y el Profesor. → es **análisis**, no código (PKE-P2).
3. **Inspección y norma son ciegas por DATOS, no por código.** Es el único par de huecos que **no se
   puede cerrar programando**: exige otro corpus o leer el cajetín.
4. **La identidad estable de la arista no existe** (0/50): entre sesiones no hay forma de decir «esta
   es la misma arista». Limita el aprendizaje cota↔geometría a una sola sesión. Es una **restricción
   de plataforma COM**, medida y documentada (INVENTOR_BUGS §ALIGN-A0bis).

## Lo que el sistema SÍ puede explicar hoy (§34)

Dado un modelo CAD, el sistema responde con evidencia y por escrito a: **por qué este tipo de plano**
(propósito por `ComponentType`), **por qué estas vistas** (`plan_documental` + `consumo_delineante` con
receta, estrato y confianza), **por qué esta escala** (escalada de hoja), **dónde va cada cota**
(costes del optimizador), **qué componente decidió cada cosa** (AUDIT_02) y **qué métrica dice que está
bien** (score + J1/J2 + Behaviour).

**No responde**: por qué ESTA cota y no otra, por qué esta referencia, y qué diferencia con el humano
no sabe explicar — aunque esto último **lo declara con número** (91 % sin mecanismo en el canario), que
es la conducta honesta y la razón de que el proyecto sepa dónde está.
