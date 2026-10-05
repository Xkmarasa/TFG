# AUDIT_11 — TRAZABILIDAD

> El §22 exige que toda decisión importante pueda rastrearse
> `DIMENSION → DimensionDecision → Feature → SemanticRole → DocumentPlan → PlanningReason →
> Configuration → Policy/Calibration`. Si una cota no puede explicar por qué existe:
> **TRACEABILITY GAP**. Si aparece sin origen: **ORPHAN DECISION**.

## Qué se puede rastrear hoy, eslabón a eslabón

| Eslabón | Artefacto real | Estado |
|---|---|---|
| `DIMENSION` | la cota en el `.idw` + `SheetSnapshot.Dimensions` | ✅ |
| `DimensionDecision` | `.decisions.json` por plano (`DraftingDecisionSet`, verbo `--decisiones`) | ✅ 37/37 en las corridas medidas |
| `Feature` | `.features.csv` (76 métricas por plano) | ✅ existe, pero **no está enlazado a la cota** |
| `SemanticRole` | categoría + tags por cota (`LastKeptDimensionMetadata`) | ✅ en memoria; llega al informe agregada |
| `DocumentPlan` | `plan_documental` en las estadísticas del `.quality.txt` | ✅ **solo ruta PIEZA** (F-02) |
| `PlanningReason` | `consumo_delineante` (receta/política con estrato y confianza) | ✅ desde la 93ª-octies |
| `Configuration` | los 24 flags y 15 knobs | 🟡 **no se persisten con la corrida** (F-10) |
| `Policy / Calibration` | `politicas.json` + `calibracion-perfiles.csv` | 🟡 **sin hash en la corrida** (F-10) |
| Enlace cota ↔ **geometría del modelo** | `alineacion_cotas` (ALIGN A1): N1 construcción · N2 intent · N3 proximidad | ✅ 46 % de cotas lineales con enlace EXACTO |
| Identidad **estable** de la arista | — | ⛔ **0/50**: no existe entre sesiones (límite COM) |

## El veredicto honesto

**No hay ORPHAN DECISIONS**: toda cota del plano proviene de Retrieve o de un productor identificado
(radiales, ⌀ interiores, contorno, migración a detalle). El origen **mecánico** siempre se conoce.

**Sí hay TRACEABILITY GAP**, y es el mismo de F-06 con otro nombre: se puede decir **de dónde salió**
una cota, pero no **por qué debía estar ahí**. La cadena está completa hasta `SemanticRole` y se rompe
justo donde debería haber un *esquema de acotación*: entre «esta cota es funcional» y «este plano debe
llevar estas 8 medidas».

Y el sistema **mide su propio hueco**, que es la parte sana: el productor de deltas de criterio publica
el **% de diferencia con el humano SIN explicar** — **91 %** en el canario. Nadie está fingiendo que la
cadena esté cerrada.

## Reproducibilidad (§28)

Para reproducir una corrida hoy hacen falta: el commit, `politicas.json`, `recetas-vistas-pke.json`,
`calibracion-perfiles.csv`, los 24 flags, los 15 knobs, el perfil y el modelo. **La corrida guarda el
último grupo y no los primeros** ⇒ `REPRODUCIBILITY GAP` (F-10).

Coste real pagado en esta sesión: para poder afirmar que el refactor de anclas era neutro hubo que
**re-extraer un plano y comparar hashes a mano**, porque ninguna corrida declara con qué binario se
generó. Un `corrida.meta.json` de 20 líneas lo habría contestado.

## Cadenas que sí están cerradas y conviene no romper

1. **Nivel documental**: globos → `nivelSenal` → nivel (fabricación/conjunto/montaje) → receta por
   estrato. Discrimina sin ambigüedad (24/24 vs 0/9) y está medida.
2. **Consumo del conocimiento**: política/receta → `PolicyConsumptionGate` → `consumo_delineante` en el
   log y en el informe. Nació de un fallo caro y lo cierra.
3. **Score jerárquico**: incidencia → categoría → peso → `score_normativo/fabricacion/layout` →
   `veredicto_jerarquico` → gate J2 duro. Es la única cadena del sistema que **gatea de verdad**.
