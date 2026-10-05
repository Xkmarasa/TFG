# PLAN DE EJECUCIÓN DE LA 98ª — paso a paso

> Escrito al cerrar la **97ª** (2026-07-31). Se ejecuta con
> [RESUMEN_97_Y_PLAN_98.md](RESUMEN_97_Y_PLAN_98.md) al lado (el qué y el porqué) y
> [PENDIENTES.md](PENDIENTES.md) (el inventario depurado).

> ## 📌 ESTADO DEL PLAN (2026-08-03, cotejo contra PENDIENTES) — **PLAN AGOTADO: los 7 pasos con veredicto**
> | Paso | Veredicto |
> |---|---|
> | 1 `RowConstraint` | ⛔ **A/B NEGATIVA** (cruces E01 8→11) — flag false; condiciones de re-prueba en PENDIENTES §6 |
> | 2 `MinimumEdgeModelCm` | ✅ **3,0 CALIBRADO por descarte** (unión insensible a [1,5-4,5]) + calibrable por familia (binder). PENDIENTES 0.2 cerrada |
> | 3 Taladros | ⛔ **A/B NEGATIVA** (gate R1 exit 3; Fijacion 80 Doc −17 por sustitución). ⭐ Superado por el **árbitro 100.3** (misma vista AÑADIENDO, Doc 85→85, gate OK — positivo/OFF/candidato a adopción) |
> | 4 Agrupaciones (`MaxCopies` 1→2) | ⏳ **SIGUE PENDIENTE** (PENDIENTES 0.5) — destino final `RepetitionPolicy` del DimensionPlan (4ª entrega) |
> | 5 Re-medir E9 | ⏳ pendiente (PENDIENTES §3) — subordinado ahora a la cadena ViewPlan/CompositionPlan de la FASE 100 |
> | 6 PRO-\* al coste | ⛔ **CERRADO EN NEGATIVO POR EL CORPUS** (`--pro-corpus`, 227 planos: ninguna regla separa humano-limpio/motor-sucio; familias 43 % humano). PLAN_LEGIBILIDAD §2-sexies |
> | 7 Auditoría R2/R3/R5/R6-R7 | 🟡 **R5 HECHO** (`[BorradoCota]` por motivo) · R6/R7 parcial (recuento `cruces_extension_contorno` observacional) · R2/R3 pendientes — absorbidos por DimensionPlan/CompositionPlan (FASE 100) |
>
> El marco que lo sustituye: FASE 99-100 (AUDITORIA_AUTORIDAD + RESUMEN_98_Y_PLAN_99). La
> **línea base citada abajo quedó obsoleta**: el banco se REGENERÓ en la 98ª (25 planos, ref
> `20260731_141954`) y después entró el estado experimental sin tabla (rojo 4 declarado).

## 🚦 ANTES DE TOCAR NADA (10 min)

```bash
git log --oneline -3 && git status --short
```
Hay **sesiones en paralelo**: comprobar el árbol antes de empezar.

```bash
./tools/CI.ps1
```
Debe salir **TODO OK**. Si el paso [F] señala un flag, es el detector haciendo su trabajo: se arregla
el comentario o el valor, **nunca se silencia**.

⚠️ **Regla 50ª**: con Inventor abierto **no se compila**. Y tras cada corrida queda un Inventor
huérfano (sin ventana): cerrarlo antes de volver a compilar.

---

## 📌 LOS REVERTS DE LA 97ª — lo primero, porque hay que re-comprobarlos

Esta sesión dejó **cinco interruptores apagados con su medida**, y tres de ellos merecen una segunda
oportunidad **porque el terreno ha cambiado**. Este es el motivo de que este documento exista.

| Flag | Estado | Por qué se revirtió | Qué ha cambiado desde entonces ⇒ **por qué re-medirlo** |
|---|---|---|---|
| **`EnablePrunePreLayout`** | `false` | 1ª A/B: perdía cobertura de unión. 2ª A/B (ya con el umbral de ancla corregido): **deja de perderla** (E03 vuelve a 1/4 · 2/6, score 96) pero da **83·74·88·88** frente a 84·75·88·88 ⇒ *no aporta* | Si se adoptan `RowConstraint` (§1) o las reglas de ancla se recalibran (§2), **el terreno cambia otra vez**: re-medir al final de la sesión, no al principio |
| **`EnableMinimalViewStart`** (E9) | `false` | Layout 88→**73** y Document 77→72/74 | ⭐ **Ese Layout se hundió por los HUECOS**, y la re-planificación de rejilla ya existe y está probada (`PlanPartGrid(…, orthoNames)` para pieza · `PlanStandardGridViews(…, orthoNames)` para montaje/conjunto). **Su A/B se hizo sin ella** ⇒ el veredicto se tomó con la causa mal atribuida |
| **`EnableRecipeBudget`** | `false` | Behaviour 83→80: el motor ya acota DE MENOS, un techo solo lo aleja | Se midió el techo **genérico (9)**, no los finos (2/23). Un techo por estrato FINO sigue **sin probar** |
| **`EnableStratumPolicies`** | `false` | 0 de 20 planos cambian | El puente pedía el **nivel equivocado**; ya está corregido en el código. Falta **1 línea por llamador** + su corrida |
| **`EnableBaselineScheme`** | `false` | Regresión de cobertura-unión en E01/E03 | Las reglas de ancla de la 97ª atacan justo eso (`sin_ancla`/`cruce`). Candidato a re-medir **después** de que 0.1/0.2 se cierren |

⚠️ **Y uno que NO se revirtió pero está a medias**: `EnableHoleViewSelection` quedó **ON por orden del
usuario, sin su A/B**. Es el paso 3 de abajo.

---

## PASO 1 ⭐ — A/B del CONTRATO DE FILA (`RowConstraint`)

**Qué es**: el planificador decide la fila de cada cota de posición y, desde la 97ª, el optimizador
**paga `RowViolationCost = 1200`** si la saca de su banda (`Item.RowBandCm`). Implementado y con 4
casos de suite; **sin medir en corrida**.

**Por qué es el primero**: la 97ª dejó el banco **ROJO** por 7 `cruce-linea` nuevos en E01 — cotas de
montaje rescatadas que ahora cruzan. El contrato de fila es justo el mecanismo que debería ordenarlas.

```bash
dotnet src/App/bin/Debug/net8.0-windows/App.dll "C:\Users\jordinana\Desktop\Camarasa\proyectos3d\14142-9077-301\14142-9077-301.iam" --generate
```
Después, sobre la carpeta nueva: `--decisiones`, `--comparar-decisiones … 227_idw` y `--banco`.

**Línea base (misma configuración salvo el flag)**: canario `20260731_141954` →
**Behaviour 84 · Document 75 · Drafting 88 · Layout 88**; banco rojo (E01 **81** con 15 avisos, de
ellos **7 `cruce-linea`**); E01 unión Z **9/15**, E03 **3/6**.

**Criterio de aceptación**: bajan los `cruce-linea` de E01 **sin perder cotas de unión** (E01 ≥ 9/15,
E03 ≥ 3/6) y sin que Document/Layout regresen. REVERT: `EnableRowContract = false`.

⚠️ **El límite del knob ya está medido y fijado por la suite**: a **2000 o más** el contrato deja de
ser coste y se vuelve **veto** (sale más barato dejar dos textos encima que salir de la fila). Si se
toca, que sea **entre 800 y 2000**.

---

## PASO 2 ⭐ — Calibrar `MinimumEdgeModelCm` (hoy 3,0, **sin medir**)

> ⚠️ **CUERPO SELLADO (29ª, D2)**: el «sin medir» del título es de la 97ª. Veredicto real en la
> tabla de cabecera: **3,0 CALIBRADO por descarte** (unión insensible a [1,5-4,5]). No ejecutar.

**Qué es**: el umbral de «arista despreciable» pasó de 0,3 cm de **PAPEL** a 3 cm de **MODELO**
(ARQUITECTURA §22.5). El valor 3,0 es el que el umbral viejo valía a 1:10 — **no está medido**.

**Cómo**: dos corridas del canario probando **1,5** y **4,5** cm de modelo (hoy el valor es
`MinimumEdgeModelCm = 3.0`), mirando por plano:
`anclas/X: N admitidas, M descartadas` (log) · `union_eje_*` (quality.txt) · `cruce-linea` (banco).

**Criterio**: el valor que maximice cotas de unión colocadas **sin** disparar los cruces. Candidato
alternativo si ninguno convence: el criterio relativo a la pieza que ya existe en la clase
(`_minEdgeLengthCm = max(1,5; maxDim × 0,03)`).

---

## PASO 3 — A/B de los TALADROS (`EnableHoleViewSelection`, hoy ON sin medir)

> ⚠️ **CUERPO SELLADO (29ª, D2)**: el «hoy ON» es de la 97ª. Veredicto real: **A/B NEGATIVA**
> (gate R1 exit 3, Fijacion 80 −17), flag **OFF** y hoy **candidato a BORRADO** (el traslado al
> árbitro 100.3 está demostrado — SIGUIENTE_SESION). No ejecutar.

**Sujeto**: **Soportación** (tiene receta de familia ⇒ su composición se recorta) + canario de control.

**Predicción ya escrita** (respetarla): la mitad de **composición** saldrá **inerte** —`HoleViewSelector`
solo puede exigir Front/Top/Right y las tres sobreviven al recorte de hoy—; lo observable es la
**atribución del Ø** (`PickOwnerView` prefiere la vista donde el taladro se ve redondo, antes ganaba
la menos cargada). Si sale inerte, **se declara como tal**: es una salvaguarda esperando su caso.

**Criterio**: gate R1 + banco; el log debe mostrar `[Taladros] …`. REVERT: `false`.

---

## PASO 4 ⭐⭐ — AGRUPACIONES: `MaxCopiesPerDimensionValue` 1 → 2

**Por qué**: es el **único eje del Drafting que suspende en los TRES proyectos** — canario **63**,
Soportación **57**, Depósito **52** (umbral 90) — y la señal está medida: el humano repite el **37 %**
de sus cotas y el motor el **12,5 %**.

**Sujeto**: **Soportación** (cobertura 10/20 y el eje en 57).

**Criterio**: `agrupaciones` sube **sin** que Document/Layout regresen (gate R1) y con banco verde.
⚠️ **Vigilar el defecto que motivó el dedup**: el `1800` de P011 en 4 vistas apilaba los textos y el
optimizador los echaba de la hoja. Si reaparece, el knob vuelve a 1 y el camino es otro (repetir solo
en las vistas con sitio).

---

## PASO 5 — RE-MEDIR E9 con la re-planificación de rejilla

> ⚠️ **CUERPO SELLADO (29ª, D2)**: subordinado a la cadena ViewPlan/CompositionPlan de la
> FASE 100 (hoy: las 3 rutas ya bajo el `ViewAuthorityEngine`). No ejecutar tal cual está escrito.

Encender `EnableMinimalViewStart` y medir con banco + gate + **plano a plano**.
⚠️ La lección de la poda previa aplica aquí igual: si el crecimiento **regenera** cotas, vigilar la
**cobertura de unión**, que es donde se pierde.

---

## PASO 6 — PRO-\* AL COSTE

`pro-agrupacion-familias` (~9 avisos) y `pro-estilo-lineas` (auxiliares de 29,4 cm) **ven** el defecto
y **no puntúan**. Convertir el aviso en coste del optimizador, con knob **OFF por defecto** y su A/B.
Enlaza con el PASO 4: uno de los dos avisos es de agrupación.

---

## PASO 7 — Lo que queda de la auditoría

**R2/F-02** (`DocumentPlan` a la ruta de CONJUNTO; el Depósito es su juez — casa 1 plano de 28 y es
justo el conjunto) · **R3/F-06** (quién decide QUÉ cota) · **R5** (instrumentar el borrado de cotas) ·
**R6/R7** (proximidad excesiva + leader como obstáculo, precedidos del recuento).

---

## 🧭 CÓMO SE CIERRA CUALQUIER PASO DE ESTE PLAN

1. **Predicción escrita ANTES de medir**, en el scratchpad de la sesión.
2. **Un cambio por corrida.**
3. Se cierra con la tabla **plano a plano** de `decisiones-coincidencia.csv` cruzada con la
   estadística que el propio mecanismo escribe (`vistas_podadas`, `vista_taladros`, `anclas/…`) —
   **nunca con la media**: en la 97ª un «−1 dentro de tolerancia» escondía un plano con **−8**.
4. Comprobar que el sujeto **VE** el cambio (cobertura del comparador: canario 10/25 · Soportación
   10/20 · Tolva 2 · **Depósito 1/28**).
5. Si se adopta: borrar el punto de PENDIENTES. Si se revierte: dejarlo en §6 de PENDIENTES **con su
   medida y con qué tendría que cambiar para volver a probarlo** — como se ha hecho arriba.
