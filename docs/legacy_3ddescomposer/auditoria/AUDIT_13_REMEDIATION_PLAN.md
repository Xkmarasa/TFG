# AUDIT_13 — PLAN DE REMEDIACIÓN

> Orden obligado por la **regla de parada** (§33): `CORREGIR → MEDIR → REVALIDAR → CONTINUAR`.
> Nunca `AÑADIR MOTOR → COMPENSAR ERROR`.
>
> **No hay P0** ⇒ la evolución no está bloqueada. Hay **tres P1**, y los tres son *huecos de decisión*:
> R1 es un **gate** que falta, R2 un **propietario** que falta en tres rutas, R3 un **productor** que no
> existe. R1 es el más barato y protege a los otros dos ⇒ va primero.

---

## R1 — Meter el Behaviour en el gate (cierra **F-01**) ⭐ PRIMERO

**Por qué primero**: es el más barato de los tres y es el que **impide que los otros dos se hagan mal**.
Sin él, cualquier trabajo sobre R2/R3 puede subir el score y alejar del delineante sin que nada avise —
que es exactamente lo que ya pasó dos veces.

**Qué se toca**: `QualityBaseline` (el banco ya lista `violaciones_normativas`; añadir la no-regresión
del Behaviour por el mismo patrón que J2) + el protocolo de A/B.

**Diseño**:
- Dos ejes al gate: **`Behaviour.Document`** y **`Behaviour.Layout`** (son los dos que se movieron en las
  A/B negativas), como **no-regresión** contra su línea base, con tolerancia DECLARADA (arrancar en
  −1 punto, que es el ruido conocido tras el arreglo del eje `semántica`).
- **Flag propio, OFF, y su A/B** — la disciplina de la casa se aplica también a los jueces.
- ⛔ **Lo que NO se hace**: convertir el Behaviour en objetivo a maximizar. Sería el error simétrico
  (el corpus mezcla estilos y épocas). Solo **impedir que una mejora de score compre una regresión de
  estilo**.

**Criterio de aceptación**: el gate nuevo **rechaza las dos A/B ya medidas** —`EnableRecipeBudget`
(`20260730_122449`) y E9 (`20260730_142851`)— y **acepta** la referencia (`20260730_102224`) y el
canario (`20260730_144641`). Son datos que ya están en disco: es un test de regresión, no una corrida.

**Coste**: medio día. **Riesgo**: bajo (no toca la generación).

---

## R2 — `DocumentPlan` para las cuatro rutas (cierra **F-02**)

**Qué se toca**: `DocumentPlanner` + los tres builders que hoy no lo consultan.

**Orden, una por tanda y con su A/B** (nunca dos a la vez):
1. **CONJUNTO** (`DrawingCreator`) — primero: es donde el delta contra el humano es mayor y está
   medido (motor 4 isos / 0 cotas vs humano 12 vistas / 46 cotas). Es también donde el consumo del
   conocimiento se demostró inerte, y ahora se sabe por qué.
2. **ESTRUCTURA** (`StructureDrawingBuilder`, 844 líneas, 0 refs).
3. **CHAPA** (`SheetMetalDrawingBuilder`, 370 líneas, 0 refs — y **0 al perfil**: revisar antes si eso
   es deliberado).

**Criterio de aceptación por tanda**: el Behaviour de la ruta tocada MEJORA (para conjunto: Depósito
75·61·71·94 como línea base) · el `%` sin explicar de `criterion-deltas` BAJA · y **el banco queda
IDÉNTICO** — si el banco se mueve, el cambio se ha colado en la ruta de pieza, que es la única calibrada.

**Coste**: 1 tanda por ruta. **Riesgo**: alto en conjunto (no hay banco de conjuntos) ⇒ hace falta
**línea base propia del conjunto antes de tocar nada**.

---

## R3 — El productor de cotas que faltan (cierra **F-06**; es el PASO 3 del plan 94)

**Qué se construye**: el eslabón que hoy no existe entre «esta pieza tiene estos features» y «este plano
debe llevar estas medidas». Materia prima **ya disponible y verificada por esta auditoría**:
`HoleRecognitionEngine`, `PatternRecognitionEngine`, `FunctionalSurfaceRecognitionEngine` (extraen y solo
producen recomendaciones), `AlignmentRegistry` (N1 al crear) y la cobertura del §5 del QA.

**Criterio de aceptación**: la mediana de cotas por plano se acerca a la del estrato **POR ADICIÓN**
(2 en `Estructuras×Chapa×simple`, 5 en Tolvas, 23 en `Chapa×media`), con banco verde y el eje
**Drafting** del Behaviour subiendo.

⚠️ **Precondición dura**: hacerlo **después de R1**. Añadir cotas mueve score y Behaviour a la vez, y sin
el gate no habrá forma automática de saber si el cambio fue bueno.

**Coste**: 2-3 días. **Riesgo**: alto (cambia el plano de todas las piezas).

---

## Acciones P2/P3 — baratas, independientes, sin bloquear nada

| # | Acción | Cierra | Coste |
|---|---|---|---|
| R4 | `corrida.meta.json`: commit + hash de `politicas.json`/`recetas`/`calibracion-perfiles.csv` + los 24 flags + los 15 knobs | F-10 | 1-2 h |
| R5 | Instrumentar el **borrado** de cotas: quién borra y por qué (el patrón `consumo_delineante`, que ya probó ser barato y decisivo) | F-08 | media jornada |
| R6 | Regla QA `pro-proximidad-anotaciones` (categoría `pro-*` ⇒ **no toca el score ni el banco**) + darle consumidor a `MinDimensionSpacingMm = 7,0` | F-05 (mitad) | = PASO 2.1 del plan 94 |
| R7 | Recuento de leaders que cruzan textos en 2-3 planos densos **antes** de escribir la regla | F-05 (mitad) | 1-2 h. ⛔ **No añadir la regla sin este recuento** |
| R8 | Añadir a PENDIENTES los 3 huérfanos no documentados (`DecisionGraphBuilder`, `ProfessionalKnowledgeGraphBuilder`, `MultiReferenceConsensus`) y retirar `ProjectJob` (0 refs absolutas) | F-03 | 30 min |
| R9 | Exponer como knob los valores duros del layout (`MinDimensionTextSpacingCm`, `LeaderLengthHighCost`) para que la auto-calibración los alcance | AUDIT_08 §2 | 1 h |

## Orden recomendado

```
R1 (gate Behaviour)  ──►  R4 (meta de corrida)  ──►  R8 (huérfanos)      [barato, sin riesgo]
        │
        ├──►  R2.1 CONJUNTO con DocumentPlan     [la ganancia más grande]
        │
        └──►  R3 productor de cotas (PASO 3)     [el pendiente central]

R5 · R6 · R7 · R9 en paralelo: no dependen de nada.
```

**La razón del orden**: R1 no mejora ningún plano por sí solo, pero convierte al banco en un juez que
protege lo que de verdad importa. Hacer R2 o R3 antes de R1 es volver a jugar a ciegas la partida que
ya se perdió dos veces.
