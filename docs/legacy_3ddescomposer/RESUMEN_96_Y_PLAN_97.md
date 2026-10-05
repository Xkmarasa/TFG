# RESUMEN DE LA 96ª Y PLAN DE LA 97ª

> ⚠️ **HISTÓRICO — SUPERADO (03-08)**: el punto de entrada vigente es
> [SIGUIENTE_SESION.md](SIGUIENTE_SESION.md). La 97ª se ejecutó (su registro:
> [RESUMEN_97_Y_PLAN_98.md](RESUMEN_97_Y_PLAN_98.md)); no dirigir trabajo desde aquí.
>
> Escrito el **2026-07-31** al cerrar la 96ª.
> Lo anterior: [RESUMEN_94_Y_PLAN_95.md](RESUMEN_94_Y_PLAN_95.md) · auditoría en
> [auditoria/AUDIT_FINAL.md](auditoria/AUDIT_FINAL.md).

## 🚦 EMPEZAR AQUÍ

1. `git log --oneline -3` y `git status` — **hay sesiones en paralelo**.
2. `./tools/CI.ps1 -Corrida 20260731_114910` → debe salir **TODO OK**.
3. Leer §«LO QUE QUEDA» de este documento. Empezar por **P1**.

**Estado del árbol**: último commit **`e507f05`** (⚠️ **SIN PUSHEAR**) + el trabajo de la 96ª
**sin commitear**. Build 0/0 · suite **74 bloques** · banco verde.
> ⚡ *Actualización 04-08 (100ª-bis)*: **RESUELTO** — todo commiteado y pusheado en `796ff97`
> (96ª-100ª-bis, orden del usuario).

---

## PARTE 1 — LO QUE SE HIZO

### 1.1 ✅ Comparador de Behaviour reparado y líneas base re-medidas (commit `e507f05`)

Emparejaba **4 de 11** planos medibles (solo quitaba `_Conjunto`, no `_Acotado`) y en los conjuntos
comparaba **el plano SIN cotas**. Arreglado ⇒ líneas base nuevas: Soportación **80·70·87·82** ·
Depósito **81·67·78·97**. **R1 revalidado 4/4** con el método nuevo, y cada A/B mala la caza un eje
distinto (Document para RecipeBudget, Layout para E9) ⇒ gatear los dos era correcto.

⛔ **Cifra que murió**: «el motor genera 0 cotas de conjunto frente a 46 del humano» era artefacto de
emparejamiento. Son **32 vs 46**, en un plano aparte.

### 1.2 ⛔ A/B del coste de confort — H1 REFUTADA, H2 CONFIRMADA

`ComfortDepthCostPerCm` (tira de la cota hacia su pieza) valía **12**, igual que
`DisplacementCostPerCm` (se resiste a moverla) ⇒ **el neto de acercar una cota es EXACTAMENTE CERO**
para cualquier distancia. Gradiente plano.

Se expuso como knob (**R9**) y se midió a 36:

| Sujeto | Score | Mín | Cruces | Aux. largas | Leader máx |
|---|---|---|---|---|---|
| Soportación (proyecto SANO) 12→36 | 96,05→96,15 | 88 | 7→8 | 14→**12** | 71→84 mm |
| **Canario** 12→36 | 96,92→**96,52** | 88→**86** | 28→**31** | 18→19 | **237→237** |
| **P010** 12→36 | 94→**88** | – | – | 3→3 | **237,2→237,2** |

**No movió el defecto ni un milímetro** y degradó lo demás ⇒ **revertido a 12**. La restricción no es
el precio sino el **ALCANCE**: `StepCm 0,8 × 12 pasos ≈ 9,6 cm` contra un defecto a **23,7 cm**.
⇒ **el frente de legibilidad es de COMPOSICIÓN, no de layout.**

⚠️ **Lección de método** (ya en memoria y en las trampas del plan 94): *una A/B sobre un proyecto SANO
mide el ruido del sistema, no el efecto de la palanca*. La 1ª ronda se hizo en Soportación, el más
limpio de los tres, y allí el knob **parecía** funcionar.

### 1.3 ✅ PODA DE VISTAS MUDAS — **la primera A/B positiva de la sesión**

Petición del usuario, con su refinamiento: **el criterio depende del NIVEL**.

| Nivel | Criterio | Por qué |
|---|---|---|
| **montaje** | lleva **cotas** | el plano sirve para POSICIONAR |
| **conjunto** | tiene **elementos propios** | el plano sirve para VER el ensamblaje |
| **fabricación** | *no se poda* | E9 midió que ahí recortar ALEJA del delineante |

| | Behaviour | Document | Drafting | Layout | Score | Banco |
|---|---|---|---|---|---|---|
| A (OFF) `20260731_112052` | 83 | 74 | 89 | 87 | 96,92 | – |
| B (ON) `20260731_114910` | **84** | **75** | 89 | 87 | 96,92 | **verde** |

Huella real: conjunto → «las 4 ortogonales tienen arista propia: no se poda ninguna» · montaje → poda
la **Trasera** en E01/E02/E03 declarando lo que pierde (11, 13, 4 aristas propias).

⚠️ **Salvedad**: **+1 está en el borde del ruido declarado** (tolerancia R1 = 1 pto). Sólido es *«no
regresa»*; la mejora **no es concluyente con un solo proyecto**. → **P1 de la 97ª**.

**Por qué funciona donde E9 falló**: se poda **después** de acotar (no se adivina), con criterio **por
nivel**, y **re-planificando la rejilla** para que no queden huecos.

### 1.4 Otros

- **Diagnóstico `vistas_minimas` ARREGLADO**: atribuía por posición del TEXTO y daba «4 de 4 vistas
  sin cota» cuando la realidad era **1 de 4** (el 100 % de las cotas salía sin atribuir). Ahora por
  **ancla**. Control: **25/25 planos idénticos** — es informativo puro.
- **`vistas_geometria` nuevo**: aristas EXCLUSIVAS por vista (`Edge.TransientKey`).
- **`Flags-Obsoletos.ps1` 2ª pasada**: coteja los `.md` contra el valor real del flag. Nació de un caso
  real (PENDIENTES decía «D9 OFF» y llevaba `true` 3 tandas). Probado por su lado malo.
- **Motores escritos y SIN CABLEAR**: `HoleViewSelector` (vista donde los taladros se ven redondos,
  8 casos) · `PartGridNViews` (rejilla para N vistas, 6 casos) — este último **sí** cableado y activo,
  pero inerte hasta que alguien pida menos de 4.

---

## PARTE 2 — LO QUE QUEDA, EN ORDEN

### P1 ⭐ — Confirmar la poda en el DEPÓSITO (1 corrida)
La adopción se apoya en **+1 punto sobre un solo proyecto**, que es el ruido declarado. El Depósito es
el otro proyecto con línea base (`81·67·78·97`) y tiene conjunto + estructuras. Si allí también «no
regresa», la adopción queda firme; si regresa, **se revierte** (`EnablePruneMuteViews = false`).

### P2 — Cablear el selector de vista por TALADROS
`Core/Layout/HoleViewSelector.cs` está escrito y probado con **0 referencias en producción y sin flag**.
Falta: flag OFF, conectarlo a la composición de pieza (hoy deciden rejilla fija + política + receta:
hay que decidir quién manda al discrepar) y su A/B **sobre un proyecto CON taladros** — no repetir el
error de Soportación.

### P3 — El frente de LEGIBILIDAD, ahora que se sabe dónde está
H2 confirmada ⇒ **composición**. Candidatos, por orden:
1. **Alcance del optimizador** (`StepCm × MaxStaggerAttempts ≈ 9,6 cm`): medir si ampliarlo permite
   rescatar cotas exiliadas, o si sencillamente no hay sitio.
2. **PRO-\* al coste**: `pro-agrupacion-familias` (~9 avisos en P010) y `pro-estilo-lineas` (8 avisos,
   auxiliares de 29,4 cm) **ven** el defecto y **no pesan** en el score.
3. **Posición de las vistas de DETALLE** respecto a lo que detallan — hueco real, solo existe
   `MoveDetailViewsOffTable`.

### P4 — De la auditoría, aún abiertos
**F-02 / R2.1** (`DocumentPlan` para la ruta de conjunto — **desbloqueado**, línea base tomada) ·
**F-06 / R3** (nadie decide QUÉ cota debe llevar el plano) · **R5** (instrumentar el borrado de cotas).

### P5 — Deuda menor
`MaxScaleReductionRungs`: el código lleva **1** y CONTEXTO (×2) y PENDIENTES dicen **0**. La 2ª pasada
del detector solo mira `bool` ⇒ **extenderla a `int`/`double`** y corregir esas tres afirmaciones.

---

## PARTE 3 — REGLAS QUE ESTA SESIÓN PAGÓ CARAS

1. **Un grep sin refutación no es un hallazgo.** Tres veces en un día: 134 tipos «muertos» que eran 9 ·
   «60-67 cruces» que eran 28-42 · «el optimizador no ve la geometría» — **falso**, se pasa
   posicionalmente y mi patrón buscaba el argumento con nombre.
2. **Una A/B sobre un proyecto sano mide ruido**, no efecto. Comprobar que el sujeto TIENE el defecto.
3. **Registrar la predicción ANTES de medir.** Se hizo dos veces: falló en Soportación, acertó en el
   canario. Las dos quedan escritas.
4. **Atribuir cotas por ANCLA, nunca por la posición del texto.** El optimizador saca los textos fuera
   legítimamente; contarlos por texto dice que todas las vistas están mudas.
5. **Un motor sin consumidores no cambia nada.** Van 2 escritos y sin cablear en esta sesión.

## Cierre

CI **TODO OK**. `e507f05` **sin pushear**; la 96ª **sin commitear**.
Corridas nuevas: `20260731_103613`/`104404` (confort, Soportación) · `20260731_105153` (confort,
canario) · `20260731_110728`/`112052` (diagnóstico) · `20260731_114910` (poda ON, **la referencia
nueva del canario si se confirma P1**).
