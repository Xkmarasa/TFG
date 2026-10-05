# 00 — Visión

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: I · Estado: ✅ · Código real: —

## 1. Objetivo
Transformar el generador de planos de Inventor —hoy basado en reglas + optimización— en un
**Delineante Virtual Adaptativo**: un sistema que aprende el criterio de un delineante profesional a
partir de sus planos y lo reproduce sobre piezas nuevas, mejorando con cada plano incorporado.

## 2. El cambio de pregunta
El sistema actual responde bien a *«¿cómo coloco mejor estas cotas?»* (optimización de layout). El
Delineante Virtual responde a otra pregunta: *«¿qué habría decidido un delineante profesional antes
de colocar una sola cota?»* — qué vistas, qué escala, qué acotar, desde dónde, en qué orden. El
Layout deja de ser el cerebro y pasa a ser el ejecutor gráfico.

## 3. Alcance
- **Dentro**: aprendizaje del estilo documental (vistas/isométricas/secciones), del criterio de
  selección de cotas, de las referencias, del orden y las agrupaciones; comparación del plano
  generado con el humano; mejora incremental.
- **Fuera**: el modelado CAD, la lógica COM de Inventor (es ejecutora), la decisión estratégica de
  IA/gemelo digital.

## 4. Casos de uso
1. **Generar** el plano de una pieza/estructura reproduciendo el criterio del delineante.
2. **Medir** cuánto se parece un plano generado al del delineante (Behaviour QA).
3. **Aprender** de un plano humano nuevo (Learning Loop): minar sus decisiones → knowledge base.
4. **Explicar** cada decisión (patrón usado, confianza, planos donde se observó).

## 5. Filosofía
Los tres principios (detalle en [01_PRINCIPIOS](01_PRINCIPIOS.md)): toda decisión es **explicable**;
el Layout **nunca decide**; todo conocimiento es **aprendido**, no codificado a mano (salvo normas ISO).

## 6. Evolución prevista
Estado hoy (87ª-quater): la cadena de **aprendizaje** (mining + fingerprints + knowledge base +
behaviour QA) está construida y medible sobre los 227 planos reales del delineante. Lo que falta para
cerrar el círculo es la cadena de **decisión** (Strategy Engines que consumen la knowledge base para
generar) — gated a corridas de validación, porque cambian la salida del generador ya calibrado.
Roadmap por fases en el MASTER y en `PENDIENTES.md §V`.

## Referencias
- Planes de origen: `PLAN_EVOLUCION_DELINEANTE_VIRTUAL.md`, `_v2.md`, `PLAN_ACCION_...md`, `MASTER_DOCUMENTATION_PLAN.md`.
- Bitácora: `HISTORIAL_TANDAS_2.md` §87ª a §87ª-quater.
