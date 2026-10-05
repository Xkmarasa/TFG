# PLAN — EL DETALLE COMO DECISIÓN DE DELINEANTE (no como desatasco)

> **Origen**: plan del usuario (2026-08-03, 98ª), cotejado contra el sistema el mismo día. Tesis:
> el mecanismo actual es sólido como **sistema de desatasco de cotas** («¿dónde hay demasiadas y
> cómo las evacúo?») pero no como **decisión documental** («¿qué zona MERECE explicarse ampliada,
> por qué, con qué contenido y dónde se coloca?»). Es el capítulo de DETALLES de
> [PLAN_SEPARACION_PLANNER_LAYOUT.md](PLAN_SEPARACION_PLANNER_LAYOUT.md) (§12) y hereda sus gates.
>
> ⭐ **Evidencia que lo respalda, medida el mismo día**: la A/B alcance+gradiente (2 corridas,
> predicciones escritas) cerró en negativo con el hallazgo de fondo — la auxiliar de 29,4 cm de
> P010 **no puede volver** a su elemento ni con alcance 19,2 cm ni con gradiente ×3: el camino
> está **bloqueado por la geometría**. El exilio de cotas es un problema de COMPOSICIÓN, y su
> herramienta natural es el DETALLE bien decidido y bien colocado.

## Lo que se MANTIENE como contrato duro (§1, §11 del plan — no tocar)

1. **Seguridad de migración**: no verificar ⇒ NO borrar el original (`DetailDimensionMigrator`).
2. **`DocumentPlan` decide la política**, el pipeline la ejecuta (`ProfileDetailConfig`).
3. Separación Planner → Migrator → Layout → QA.
4. Límite **≤3 detalles** (eventualmente configurable por hoja), **escalas ISO 5455**, detalle **no
   invade** vistas ni tabla (PRO-11 — la única regla PRO validada por el corpus: 3 % humano),
   correspondencia geométrica verificada.

## El defecto conceptual (§2): densidad ≠ necesidad de detalle

Hoy: `densidad > 0,35 + ≥3 cotas ⇒ DETAIL` — una característica de PRESENTACIÓN tomando una
decisión DOCUMENTAL. Una brida con 11 cotas iguales puede no necesitar detalle; un alojamiento
`Ø25 H7 + posición + acabado` con 2 cotas puede merecerlo. El delineante no piensa «densidad
0,36»: piensa «esta zona es complicada/importante y el fabricante debe leerla clara».

## PRIORIDADES (fijadas por el usuario; cada una con su A/B y el gate observar-antes-de-restringir)

### 🟢 P1 — `DetailPlacementPlanner` (el «Detalle E» con diagonales kilométricas)

**El QUÉ ampliar está resuelto; el DÓNDE no**: hoy `SearchSpot` toma el primer sitio libre
suficiente. Evolución: generar **varias posiciones candidatas** y evaluarlas con coste de
preferencia:

```
DetailPlacementCost = leaderLength + leaderCrossings + viewInterference
                    + tableInterference + sheetBoundary + distanceFromSource + alignmentPenalty
```

⚠️ **PREFERENCIA con vía de escape, jamás restricción dura** (lección RowContract, medida dos
veces en la 98ª: un coste sin válvula provoca el defecto vecino): si no hay posición buena, se usa
la menos mala **y se registra el déficit**. Knob OFF por defecto = `SearchSpot` exacto; su A/B con
el criterio: las líneas de referencia del detalle se acortan (P010) · banco verde · gate R1 verde.

### 🟢 P2 — `Density → Candidate` (observación primero, sin cambiar comportamiento)

`DetailClusterPlanner` pasa de decisor a **generador de candidatos**: emite `DetailCandidate` con
**`DetailReason`** (Congestion · FunctionalFeature · ToleranceCluster · HolePattern · ThreadDetail
· SmallGeometry · …) y **confianza** (mismo patrón `ProConfidence`). Primer paso OBSERVACIONAL,
salida intacta: hoy todo candidato sale `Congestion`; el log/estadística declara qué detalles
habría propuesto y por qué — el equivalente a `--pro-corpus` para detalles, medible también sobre
los 227 (¿qué detalles hace el humano y con qué contenido?).

### 🟡 P3 — Señales SEMÁNTICAS en el candidato

Taladros · tolerancias · roscas · funcional · geometría pequeña · concentración de información →
`DetailDecision` con motivo. La valla evoluciona de «círculo alrededor de las cotas» a «región que
contiene lo necesario para comunicar la intención» (required dimensions/geometry/features +
margen).

### 🟡 P4 — `DetailScalePolicy` (el ~9 cm no es universal)

La escala del detalle según contenido/geometría/tipo de información. Segunda evolución — no ahora.

### ⚠️ El trigger de saturación (válvula, no política)

`presión ≥1 ⇒ mínimo 2 cotas` se queda como válvula de emergencia, pero **el detalle no debe
convertirse en el desagüe del layout** («hoja saturada ⇒ crear detalles hasta desatascar» sería
repetir el problema que se está eliminando en el resto del sistema). El motivo primario es
comunicar una zona; reducir congestión es secundario.

## Arquitectura objetivo

```
DIMENSIONING STRATEGY → DetailCandidateGenerator (densidad + semántica + tolerancias + función)
  → DetailCandidate (reason + confidence) → DetailPlanner (QUÉ cotas · POR QUÉ)
  → DetailFence (región con contenido garantizado) → DetailPlacementPlanner (candidatas → coste)
  → Layout → DetailMigrator (verificación: OK ⇒ borrar padre · FAIL ⇒ conservar)
```

## Estado de implementación

| Pieza | Estado |
|---|---|
| Contratos duros (§ arriba) | ✅ existentes y verificados |
| P1 `DetailPlacementPlanner` | ✅ Implementado y 📊 **A/B MEDIDA (98ª, A `085845` vs B `090855`)**: el planner **actuó 8/8** y eligió mejor donde había alternativas (P010 vueltas tempranas 31,4→24,3 cm · 20,4→22,8 por alineación), pero la salida FINAL fue **IDÉNTICA** (banco 25 iguales) — en la configuración final de P010 solo quedaba **una candidata libre** por detalle. `detail_blocking_reason = single_free_candidate` ⇒ **la política de elección es correcta pero el CONJUNTO de 6 posiciones fijas es la limitación**. Flag OFF con su medida |
| **P1.b — enriquecer las CANDIDATAS** | ✅ **IMPLEMENTADO Y MEDIDO (99ª)**: anillo 8 direcciones × 2 radios alrededor del origen, mismas validaciones/PickBest/diagnóstico. ⭐⭐ **A/B POSITIVA como experimento de COMPOSICIÓN, SIN ADOPCIÓN** (A `20260803_111747` · B `_113530`): P010 **75→84**, cruces 10→**6**, distancias 46,8/65,4/47,5 → **7,1/12,3/10,8**, y el leader INAMOVIBLE (precio, alcance, gradiente) **por fin se movió: 237,2→185,7 mm** — «el exilio era la posición del detalle». ⚠️ El riesgo declarado apareció: `sep_min` 0,6 mm — **«libre ≠ válido»**: el predicado no ve COTAS como obstáculo. Flag OFF; el P1.b DEFINITIVO espera las zonas del SheetPlan (`AllowedPlacementZones` + validez profesional: FREE·ALIGNED·WITHIN_ZONE·NO_*_CONFLICT — 11ª entrega). CONGELADO por la 17ª hasta entonces. *(29ª: la revisión de flags OFF declaró CUMPLIDA la premisa de la moratoria —«hasta que la cadena esté limpia»— y su A/B sigue pendiente; ver SIGUIENTE_SESION §menores)* |
| **Investigación P1.b — ✅ CERRADA (98ª, corrida `20260803_092410`, diagnóstico `[DetalleHueco]`)** | **Caso C dominante con componente A**, medido en P010 (chapa): en las vueltas tempranas **0 libres de 6** — Desarrollo+Isométrica+tabla+cajetín se comen las 6 posiciones fijas (componente A: hoja ocupada); cuando algo se libera, la única candidata libre es siempre **la esquina LEJANA** (sup-izq o franja dcha), y con radios menores aparecen huecos que las 6 posiciones **no muestrean** (caso C: espacio libre que nunca se convierte en candidata). Colateral: el primer detalle colocado (`DETALLE A`) bloquea 3/6 posiciones del siguiente. ⇒ P1.b confirmado como el paso correcto; el generador debe muestrear TAMBIÉN cerca del origen y entre vistas, no solo esquinas |
| P2 `DetailCandidate`+`DetailReason` (observacional) | 🔨 **GATED al veredicto de P1** (5ª entrega: P1 debe demostrar primero que mover el detalle modifica el problema — tabla A/B de P010 + inspección VISUAL). Incluirá la métrica **`detail_blocking_reason`** (p. ej. `intermediate_dimension_stack` · `no_free_spot` · `none`) — el porqué de cada mejora o no-mejora |
| P3 señales semánticas · P4 escala por contenido | ⏳ gated a la observación de P2 |
