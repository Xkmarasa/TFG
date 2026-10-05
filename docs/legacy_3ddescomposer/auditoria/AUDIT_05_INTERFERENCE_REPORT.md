# AUDIT_05 — INTERFERENCIAS

> Las siete situaciones que el §23 pide buscar **explícitamente**. Para cada una: qué se buscó, qué se
> encontró y con qué evidencia. Un «no encontrado» con su patrón de búsqueda es un resultado, no un
> hueco.

## A. Dos componentes deciden lo mismo

| Decisión | Propietarios | ¿Interferencia? |
|---|---|---|
| **Nº de vistas** | `ViewLayoutPlanner.PlanPartGrid` (rejilla fija) + política `MaxViewCount` + receta `EffectiveViewsForLevel` | **Composición ordenada, no interferencia**: la política es TECHO, la receta prescribe composición, la rejilla es el suelo. Documentado en PLAN_VISTAS_MINIMAS §Validación |
| **Asignación cota→vista** | Inventor la fija al crear · `EnableGlobalViewAssignment` (ON desde la 79ª) la **reasigna** · el snapshot la **lee** por posición o por ancla | 🟡 **tres criterios coexisten**. La 94ª unificó la lectura (ancla), pero la reasignación global sigue siendo otro criterio |
| **Sección** | política `uso-seccion` (dice sí) vs requisito de oclusión del perfil (lo anula) | ⛔ **INTERFERENCIA REAL, ya declarada** (PENDIENTES §I2/E2). Consecuencia medida: sección=sí no crea nada en el conjunto |
| **Detalles** | `DocumentPlanner.DetailConfig` (política) vs `DetailClusterPlanner` (clústeres) vs `armAggressiveDetails` del bucle QA | 🟡 tres niveles, pero **jerárquicos**: política → clúster → reintento. No se contradicen |

## B. Uno deshace lo decidido por otro

**Buscado**: `.Delete()` sobre cotas y `Remove/RemoveAt` en el flujo. **Encontrado**: 33 puntos de
borrado en 5 ficheros de la capa Inventor y 17 de `Remove` (F-08).

**Lo que sí se puede afirmar**: la mayor parte es **reconstrucción** declarada (la escalada borra las
cotas y repite en la misma hoja — es el idioma común de todos los peldaños).
**Lo que NO se puede afirmar**: que ninguno de esos 33 borre una cota que la semántica había marcado
como crítica. El suelo semántico (peso 3,0) actúa en el **optimizador**, es decir **después** del
filtrado del pipeline: una cota crítica eliminada en la fase de dedup nunca llega a cobrar su peso.
⇒ **Queda como verificación instrumentada, no como hallazgo confirmado.**

## C. Parámetro oculto que contradice un knob calibrado

**Buscado**: constantes en el flujo frente a los 15 knobs del binder. **Encontrado**: los 15 knobs
mapean 1:1 a un campo real y ninguno tiene un `const` compitiendo. Los valores «duros» que quedan
(p. ej. `MinDimensionTextSpacingCm = 1,3`, `LeaderLengthHighCost = 700`) **no** están expuestos como
knob, lo cual es un hueco de calibrabilidad, no una contradicción. **No se encontró interferencia.**

## D. Fuente antigua que sigue afectando al resultado

**Buscado**: implementaciones paralelas y reglas legacy. **Encontrado**: `ProfessionalKnowledgeExtractor`
(v1) y `ProfessionalKnowledgeExtractorV2` coexisten; `AnalysisQuestionSet` (v1) solo lo usan los tests.
No afectan a la generación (el PKE no decide). `CommercialProfile` es **idéntico** a `Manufacturing`
por decisión de la 74ª, documentada. **No se encontró fuente antigua activa en el plano.**

## E. Fallback silencioso que cambia el comportamiento sin registrarlo

⭐ **Encontrado uno y CORREGIDO en esta sesión** — es el género exacto: un verbo desconocido caía al
modo por defecto y **abría Inventor** (incidente 92ª, arreglado con la lista `verbosConocidos`).

Y el patrón general ya tiene su antídoto adoptado: `consumo_delineante` nació porque **«un flag ON no
es un flag que actúa»** costó dos A/B. La regla de la casa es ahora: *sin huella en el log, el
mecanismo no ha actuado*. La 94ª la aplicó al peldaño E9 (declara `sin-vista(ancla)=…, qa=…`).

**Residual**: el minero `--minar-estratificado` descartaba **8 de 176** digests en silencio (93ª-septies,
ya corregido). El detector nuevo (`--cotejar-conocimiento`, ahora en el CI) existe precisamente para
cazar esta familia.

## F. Orden incorrecto: QA antes de la modificación

**Buscado**: si el QA se ejecuta antes de un cambio que invalide su lectura. **Encontrado**: el orden
real es `dibujar → cotas → optimizar → QA → (peldaño) → repetir`, y el peldaño **vuelve a pasar el QA**.
El bucle QA (`EnableQaActionLoop`) y el peldaño E9 viven junto al reintento **porque necesitan el QA
hecho**. **Orden correcto.**

Un matiz relevante: el `.quality.txt` refleja el estado **final** (patrón `UnionCoverage`), no el de una
vuelta intermedia. Correcto y declarado.

## G. Información perdida entre decisión y builder

**Encontrado**, y es el mismo eslabón de F-06: la semántica y los features llegan al `DocumentPlan`
como **recomendaciones** (`DocumentationSemanticEngine.Recommend`, `FeatureSemanticBridge.Recommend`),
que viajan en las estadísticas del informe **pero no crean ni protegen cotas**. El plan documental
«las LLEVA de verdad» (63ª-64ª) — lo que no hay es un consumidor que las convierta en decisión de
acotado.

---

## Resumen

| Situación | Veredicto |
|---|---|
| A. Dos deciden lo mismo | **1 interferencia real** (sección: política vs oclusión), ya declarada · 2 composiciones ordenadas · 1 zona gris (asignación cota→vista, 3 criterios) |
| B. Uno deshace al otro | **No confirmado**; sospecha acotada y con plan de verificación (F-08) |
| C. Parámetro oculto | **No encontrado** |
| D. Fuente antigua activa | **No encontrada** en el camino del plano |
| E. Fallback silencioso | **1 encontrado y corregido** (verbo desconocido) + antídoto adoptado (`consumo_delineante`) |
| F. Orden incorrecto | **No encontrado** — el orden es el correcto |
| G. Información perdida | **1 encontrada**: semántica y features se quedan en recomendación (= F-06 / DELTA-1) |
