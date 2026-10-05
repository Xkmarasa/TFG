# AUDIT_FINAL — SYSTEM INTEGRITY STATUS

**Proyecto**: Inventor Drawing Automation · **Fecha**: 2026-07-30 (94ª) · **Base**: commit `8884982`
**Método**: extracción programática sobre 334 ficheros `.cs` / 740 tipos + lectura dirigida de las rutas
críticas + corridas reales medidas. Ningún número de este informe es estimado.

---

```
SYSTEM INTEGRITY STATUS

ARCHITECTURE ......... PASS con reservas   (P1: DocumentPlan cubre 1 de 4 rutas)
DATA FLOW ............ PASS con reservas   (features se calculan y no llegan a ser cota)
SEMANTICS ............ PASS con reservas   (decide como SUELO DE PESO, no como elección)
PLANNING ............. FAIL                (no hay plan documental en 3 de las 4 rutas)
DIMENSIONING ......... FAIL                (el sistema FILTRA lo que Retrieve da; no ELIGE qué medir)
LAYOUT ............... PASS                (Core puro, testeado, 15 knobs con consumidor real)
QA ................... PASS con reservas   (mide bien la hoja; no mide cuánta información falta)
CALIBRATION .......... PASS                (0 knobs sin efecto; y optimiza similitud, no score)
PKE .................. PASS                (0 bypass LLM→política; 541/541 validados; 0 promovibles)
TRACEABILITY ......... PASS con reservas    (0 decisiones huérfanas; falta el «por qué esta cota»)
PROFESSIONAL QUALITY . PASS con reservas    (score 96 y Behaviour 82: el gate solo mira el primero)
REPRODUCIBILITY ...... FAIL                (la corrida no registra commit ni hashes del conocimiento)
```

---

## CRITICAL FINDINGS (P0)

**NINGUNO.** No se ha encontrado ningún mecanismo que contamine directamente un plano generado. La
regla de parada del §33 **no se activa**: la evolución puede continuar, en el orden de AUDIT_13.

## HIGH PRIORITY FINDINGS (P1)

> ✅ **F-01 CERRADO el 31-07 (R1)**: gate de comportamiento activo — `Behaviour.Document` y
> `Behaviour.Layout` como no-regresión (tolerancia 1 pto, exit 3). Validado contra las tres corridas
> reales: acepta la referencia y **rechaza las dos A/B** que el banco habría aprobado. No corre en
> `CI.ps1` (necesita `.decisions.json` + corpus): protege el protocolo de A/B. **Quedan 2 P1** (F-02,
> F-06). Ficha completa en PENDIENTES §R1 · texto original abajo.

**F-01 — `SCORE CONTAMINATION`: el score y el parecido al delineante se mueven en sentidos opuestos, y
solo el score gatea.** Medido **dos veces**: `EnableRecipeBudget` (score 96,0→96,2 / Behaviour 83→80) y
E9 (score 96,05→**96,45** / Behaviour 83→**76**, Layout 88→**73**). Las dos se revirtieron por **lectura
humana**; el gate las habría aprobado. Causa raíz medida: el motor hace **DE MENOS** que el delineante
(3,5 cotas vs 8,3) y el QA premia la hoja despejada ⇒ **quitar información sube el score**.

**F-02 — El `DocumentPlan` gobierna 1 de las 4 rutas.** `DocumentPlanner.Plan` tiene **un solo llamador
en producción** (`PartDrawingBuilder:234`). `StructureDrawingBuilder` (844 líneas) y
`SheetMetalDrawingBuilder` (370) tienen **0** referencias; `DrawingCreator` (conjunto, 1.055) no lo
construye. **Explica un síntoma abierto del proyecto**: el conjunto del Depósito da 4 isos / 0 cotas
frente a 12 vistas / 46 cotas del humano, y PENDIENTES concluyó que «el gate no llega a la generación».
La razón es estructural: **esa ruta no tiene plan documental que gatear**.

**F-06 — La decisión «qué cota debe llevar este plano» no tiene propietario.** El flujo real es
`Retrieve (Inventor decide) → 11 fases de filtrado → plano`. No existe la fase «esquema de acotación».
Evidencia convergente: features 3D que solo producen recomendaciones · `DatumSelectionEngine` con **una
sola llamada** desde el builder · el eje `referencias` del Behaviour entre los más bajos.

## MEDIUM FINDINGS (P2)

- **F-04** — Métricas críticas sin consumidor automático: ejes **Layout** y **referencias** del
  Behaviour, `adn_acotacion`, coste de similitud. Todo con peso **0,0** en lo que gatea.
- **F-05** — Calidad importante SIN métrica: **proximidad excesiva** (`MinDimensionSpacingMm = 7,0`
  declarado y **sin consumidor**) y **el leader como obstáculo** (0 referencias en el árbol).
- **F-08** — El borrado de cotas está en 33 puntos de 5 ficheros. Mayoría = reconstrucción legítima;
  **no se puede afirmar** que ninguno borre una cota marcada como crítica ⇒ verificación pendiente.
- **F-09** — El CI no ejecutaba sus propios detectores y su suite podía correr sobre un binario viejo.
  **YA CORREGIDO en esta sesión y probado por su lado malo.**
- **F-10** — `REPRODUCIBILITY GAP`: la corrida no registra commit ni hashes del conocimiento que la
  gobernó.

## LOW FINDINGS (P3/P4)

- **F-03** — Son **9 huérfanos, no 6**: `DecisionGraphBuilder`, `ProfessionalKnowledgeGraphBuilder` y
  `MultiReferenceConsensus` no estaban en la lista. `ProjectJob` es el único con 0 referencias absolutas.
- **F-07** — Decisiones de planificación en la capa COM (escala, globos, clústeres de detalle) y los 15
  knobs apuntando todos al ejecutor. Deuda arquitectónica declarada, no defecto del plano.

---

## GATES

| Gate | Criterio | Veredicto | Evidencia |
|---|---|---|---|
| **A — Arquitectura** | 0 responsabilidades críticas duplicadas · 0 huérfanos críticos · 0 bypasses | ⚠️ **PARCIAL** | 1 interferencia real ya declarada (sección: política vs oclusión) · 9 huérfanos, ninguno crítico · 0 bypasses |
| **B — Datos** | 0 pérdidas críticas · 0 decisiones sin fuente · 0 transformaciones sin traza | ⚠️ **PARCIAL** | Features → recomendación → **no llegan a cota** · 0 decisiones sin fuente · trazas OK |
| **C — Cotas** | 0 decisiones críticas sin propietario · 0 bypass geometría→plano · 0 conflictos Planner/Pipeline/Layout | ⛔ **FAIL** | «qué acotar» sin propietario (F-06) · el bypass `Retrieve → filtro → plano` **es** el flujo actual |
| **D — QA** | todo objetivo importante con métrica · toda métrica crítica con consumidor | ⛔ **FAIL** | 2 objetivos sin métrica (F-05) · 4 métricas sin consumidor (F-04) |
| **E — Calibración** | todo knob con efecto conocido · ninguno compensando bugs | ✅ **PASS** | 15/15 con consumidor real · 24/24 flags consumidos · 0 comentarios contradictorios |
| **F — PKE** | 0 bypass LLM→política · evidencia trazable · promoción validada | ✅ **PASS** | 0 coincidencias de bypass · 541/541 validados, 661 evidencias, 0 falsas · **0 promovibles** |
| **G — Resultado** | el plano se explica de CAD → decisión → ejecución → QA | ⚠️ **PARCIAL** | Composición, escala y consumo: sí. **Por qué esta cota: no** — y el sistema lo declara (91 % sin explicar) |

---

## WHAT MUST BE FIXED BEFORE EVOLUTION

**Nada bloquea** (no hay P0). Pero **una cosa debe hacerse antes que cualquier otra**:

> ### R1 — Meter `Behaviour.Document` y `Behaviour.Layout` en el gate del banco, como no-regresión.
>
> No mejora ningún plano por sí solo. Lo que hace es convertir al único juez que gatea en un juez que
> protege lo que de verdad importa. **Sin R1, cualquier trabajo sobre las cotas (R3) o sobre el plan
> documental (R2) se juega a ciegas la misma partida que ya se ha perdido dos veces**: subir el score y
> alejarse del delineante, sin que nada avise.
>
> Su validación no cuesta ni una corrida: debe **rechazar** las dos A/B ya medidas
> (`20260730_122449` y `20260730_142851`) y **aceptar** la referencia y el canario. Los datos están en
> disco.

Después, en este orden: **R2.1** (DocumentPlan en la ruta de CONJUNTO — la mayor ganancia medida) y
**R3** (el productor de cotas que faltan, = PASO 3 del plan 94, el pendiente central del proyecto).

---

## La frase que resume la auditoría

El sistema **no está roto: está incompleto en un sitio concreto y bien delimitado**. Sabe ejecutar con
precisión (layout, QA, escalada, calibración), sabe validar con honestidad (PKE, 0 promovibles, tres
detectores) y sabe medir su propia ignorancia (91 % de diferencia sin explicar). Lo que le falta es un
**propietario de la decisión profesional**: quién dice qué debe medir un plano, y un **gate que defienda
el parecido al delineante** con la misma dureza con que defiende el score.

Los dos huecos son el mismo hueco visto desde dos lados. Y los dos estaban ya insinuados en la
documentación del proyecto — la auditoría no los descubre: los convierte en estructura, les pone número
y los ordena.
