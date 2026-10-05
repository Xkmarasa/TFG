# 01 — Principios

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: I · Estado: ✅ · Código real: transversal

## 1. Objetivo
Fijar las reglas de arquitectura no negociables que gobiernan todo el sistema.

## 2. Los tres principios del Delineante Virtual
### Principio 1 — Toda decisión es explicable
Nunca «porque sí». Cada decisión lleva: patrón utilizado · nivel de confianza · planos donde se
observó · justificación. Realizado en `DraftingDecision.Reason/Confidence`, `DraftingPattern`
(confianza/ocurrencias/evidencia), `DecisionReportEngine` (clave `informe_decisiones` del `.quality.txt`).

### Principio 2 — El Layout nunca decide
El optimizador solo mueve, distribuye, alinea, evita cruces. Nunca decide qué acotar, por qué, desde
dónde ni en qué vista. Dirección ya iniciada por F1a (86ª-ter: el plan decide detalles/esquema/BOM y
el pipeline ejecuta); su culminación (vaciar el Layout) es `pla_sematica F5`, gated a corrida.

### Principio 3 — Todo conocimiento es aprendido
Nunca reglas manuales, salvo normas ISO obligatorias (`DraftingStandards`). El conocimiento sale del
mining sobre los planos del delineante, se almacena versionable y se reutiliza.

## 3. Disciplinas de ingeniería heredadas del proyecto
Estas ya rigen el código y el Delineante Virtual las respeta:
- **Lo puro va a Core con tests; la capa Inventor es ejecutora COM** (arquitectura por capas).
- **Aditivo primero**: toda señal nueva viaja como Estadística/métrica de **peso 0** hasta que una
  MEDIDA justifique puntuarla (doctrina **D7**: inventar un número degrada — 66ª tanda).
- **Medir antes de optimizar**; nunca activar un knob sin corrida de validación.
- **Ausente ≠ 0**: una métrica sin señal es `null`/`NotAvailable`, jamás 0 (sistema de métricas 86ª-quater).
- **Nunca compilar sobre una corrida viva** (regla 50ª).

## 4. Arquitectura hexagonal aplicada
- **Dominio (Core)**: puro, testeable sin Inventor. Aquí viven mining, fingerprints, knowledge base,
  comparadores, strategy engines.
- **Puertos/adaptadores (Inventor)**: `SnapshotReader` (COM→`SheetSnapshot`), `DrawingFeatureReader`,
  los builders. Traducen COM ↔ dominio.
- **Aplicación (App)**: la CLI (verbos) orquesta.

## Referencias
- `documentacion/ARQUITECTURA_SISTEMA.md` §1 (capas y regla de dependencias).
- Doctrina D7: `PENDIENTES.md §D7`; regla 50ª: `CONTEXTO_PROYECTO.md`.
