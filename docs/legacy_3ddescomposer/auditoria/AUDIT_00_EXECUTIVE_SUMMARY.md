# AUDIT_00 — RESUMEN EJECUTIVO

**Auditoría integral del sistema** · 2026-07-30 (94ª) · base `8884982` · 334 ficheros `.cs`, 740 tipos.

## En una frase

> **No hay ningún P0.** El sistema ejecuta con precisión y valida con honestidad; lo que le falta es un
> **propietario de la decisión «qué debe medir este plano»** y un **gate que defienda el parecido al
> delineante** con la misma dureza con que defiende el score.

## Los tres hallazgos que importan

| ID | Hallazgo | Por qué importa |
|---|---|---|
| **F-01** | El score y el Behaviour se mueven en **sentidos opuestos**, y **solo el score gatea** | Medido **dos veces** (`EnableRecipeBudget` y E9): score arriba, parecido al delineante abajo, y el gate las habría aprobado. Se salvaron por lectura humana |
| **F-02** | El `DocumentPlan` gobierna **1 de las 4** rutas de generación | `DocumentPlanner.Plan` tiene **un solo llamador**. Explica por qué el conjunto del Depósito da 4 isos y 0 cotas frente a 12 vistas y 46 cotas del humano |
| **F-06** | «Qué cota debe llevar este plano» **no tiene propietario** | El flujo real es `Retrieve → 11 filtros → plano`: el sistema **filtra**, no **elige**. Es la causa del 3,5 vs 8,3 |

## Lo que está sano (y conviene no romper)

- **PKE**: 0 bypass LLM→política · 541/541 hechos validados materialmente · **0 promovibles** con umbral
  duro, sin bajar el listón para dejar entrar al candidato que estaba a 2 casos.
- **Calibración**: 15 knobs, **todos** con consumidor real; 24 flags, **ninguno** sin consumidor ni
  contradiciendo su comentario. Y optimiza **similitud al delineante**, no score — mejor alineada que el
  propio gate.
- **Layout y snapshot**: Core puro, testeable sin Inventor, 71 de 107 componentes que deciden con test.
- **Honestidad del sistema**: publica el **% de diferencia con el humano que no sabe explicar** (91 %).
  Nadie está fingiendo que la cadena esté cerrada.

## Los gates

```
E (Calibración) ... PASS      A (Arquitectura) .. PARCIAL     C (Cotas) ... FAIL
F (PKE) ........... PASS      B (Datos) ......... PARCIAL     D (QA) ...... FAIL
                              G (Resultado) ..... PARCIAL
```

## Qué hacer, en orden

1. **R1 — Behaviour al gate** (medio día, riesgo bajo). Validación **sin corridas**: debe rechazar las
   dos A/B ya medidas y aceptar la referencia. ⭐ **Antes que nada, porque protege a R2 y R3.**
2. **R4** meta de corrida (commit + hashes) · **R8** los 3 huérfanos no documentados. Baratos, sin riesgo.
3. **R2.1** — `DocumentPlan` en la ruta de **CONJUNTO**: la mayor ganancia medida.
4. **R3** — el **productor de cotas que faltan** (= PASO 3 del plan 94, el pendiente central).

⚠️ **La advertencia**: hacer R2 o R3 antes de R1 es volver a jugar a ciegas la partida que ya se ha
perdido dos veces.

## Nota de método (y una autocrítica)

La primera pasada del inventario marcó **134 tipos como «muertos»**. Al refinar: **115** eran
`record`/`struct`/`enum` consumidos por `var` —su nombre nunca aparece fuera de su fichero— y **54**
eran clases usadas por una factoría en su propio fichero. **El número real es 9.**

Sin ese refinamiento, esta auditoría habría entregado **134 hallazgos falsos** con aspecto perfectamente
creíble. Queda anotado como la regla que más protege un informe como éste: *un recuento automático no es
un hallazgo hasta que se ha intentado refutar*.

## Entregables

`AUDIT_01`..`AUDIT_13` + `AUDIT_FINAL` en `documentacion/auditoria/`. Los `.csv` llevan el dato crudo
medido; los `.md`, la lectura. Las dos cosas separadas a propósito.
