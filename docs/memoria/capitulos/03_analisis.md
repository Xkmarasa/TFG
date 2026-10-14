# Análisis del problema

## Alcance

El producto mínimo viable se limita a **planos de fabricación de piezas mecánicas individuales** de maquinaria industrial. Quedan fuera los conjuntos, los despieces con globos, la chapa y las estructuras soldadas.

Las familias elegidas cubren las características más habituales de una pieza mecanizada: tramos cilíndricos, ajustes, chaveteros, ranuras, taladros pasantes, roscados y cajeados, patrones, cajeras, radios y chaflanes.

| Familia | Características representativas |
|---|---|
| Ejes escalonados | Diámetros con ajuste h6, chaveteros, ranuras DIN 471, roscas, chaflanes, radios de acuerdo |
| Bridas y discos | Agujero central H7, cubo, patrón circular de taladros (pasantes o cajeados) |
| Casquillos | Diámetros interior y exterior, valona, taladro radial de engrase |
| Placas | Rejilla de taladros (pasantes o roscados), agujero central H7, cajera, radios de esquina |
| Escuadras (soportes en L) | Dos alas con taladros, espesores, radio interior |

La proporción del dataset sintético la fijó el autor: ¼ ejes, ¼ bridas y discos, y ½ placas y soportes.

## Requisitos

**Funcionales:**

- **RF1.** Leer de un modelo de Inventor sus características de fabricación.
- **RF2.** Leer de un plano existente sus vistas, cotas, anotaciones y colocación.
- **RF3.** Registrar para cada cota la característica 3D que define, su prioridad y la regla que la justifica.
- **RF4.** Decidir qué cotas debe llevar un plano y en qué vista va cada una.
- **RF5.** Colocar las cotas sin solapes ni cruces y respetando las separaciones normalizadas.
- **RF6.** Crear el plano en Inventor y exportarlo a PDF.
- **RF7.** Medir la calidad de un plano de forma reproducible y compararlo con un plano de referencia.

**No funcionales:**

- **RNF1. Coste cero.**
- **RNF2. Reproducibilidad:** misma semilla, misma pieza y mismo plano.
- **RNF3. Independencia del CAD** en las capas de decisión: la capa de intención no depende de Inventor.
- **RNF4. Robustez** en lotes largos desatendidos.
- **RNF5. Trazabilidad:** cada decisión debe poder explicarse.

## Restricciones

- **Presupuesto nulo:**
  - Inventor 2027 con licencia educativa;
  - .NET 8, Python 3.11 y librerías libres;
  - normas consultadas en AENORmás (Biblioteca UPV);
  - fuentes de datos gratuitas.
- **Datos:** no se pueden usar los planos de la empresa del proyecto previo. Los planos públicos casi nunca incluyen el modelo 3D nativo y, aunque lo incluyan, no conservan el enlace cota↔característica (riesgo R6).
- **Hardware:**
  - Inventor solo se puede instalar en el portátil del autor (Intel Core i5, 16 GB de RAM). Por eso el trabajo con Inventor se ejecuta en local, en lotes desatendidos.
  - El entrenamiento de modelos, que no necesita Inventor, puede ejecutarse en otro equipo, porque los datos que se intercambian son pequeños (cientos de MB).

## Análisis de soluciones

| Alternativa | Ventajas | Inconvenientes |
|---|---|---|
| Solo reglas (sistema experto) | Explicable; no requiere datos | Mantenimiento creciente. Según el proyecto previo, las reglas escritas a mano no capturan lo que distingue a un plano profesional |
| Solo aprendizaje automático sobre planos | Aprende el estilo real | Necesita muchos planos **con** enlace cota↔modelo, que no existen en fuentes accesibles; poco explicable |
| **Híbrida (elegida)** | Reglas normativas como restricciones y aprendizaje para las decisiones de estilo; datos sintéticos con enlace garantizado para arrancar | Riesgo de que el modelo aprenda el estilo del generador sintético y no el profesional. Se controla con un banco de referencia independiente y con evaluación humana |

## Solución propuesta

1. Un **generador sintético** produce piezas paramétricas y sus planos acotados con reglas basadas en las normas, y registra el enlace de cada cota con su característica (enlace N1, de construcción).
2. La generación se organiza en **capas separadas** (intención → vista → colocación), de modo que cada una pueda sustituirse por un modelo aprendido.
3. La calidad se mide con un **validador en tres niveles**: normativo, comparativo con planos de referencia GOLD, SILVER o BRONZE, y humano en evaluación ciega.
4. Los modelos de aprendizaje automático se entrenan sobre los datos sintéticos y de referencia y se comparan con la línea base de reglas.

## Plan de trabajo

[PENDIENTE: diagrama de Gantt con las fechas reales del curso y los hitos acordados con el tutor.]

| Fase | Contenido | Estado (2026-10-14) |
|---|---|---|
| 0 | Alcance, restricciones y plan | Hecho; reorientado a la aplicación industrial el 2026-10-07 (E-044) |
| 1 | Estado del arte | Primera iteración hecha; falta la búsqueda sistemática |
| 2 | Entorno, reutilización y primera pieza propia | Hecho |
| 3 | Dataset sintético y análisis frente a la especificación | Hecho (240 piezas, v1.0) |
| 4 | Arquitectura por capas | Hecho en las cinco familias; colocación y control propios (E-068, E-069) |
| 5 | Validación en tres niveles | Normativo y comparativo hechos; humano preparado, falta hacerlo |
| 6 | Banco de referencia (planos reales) | Referencias externas para investigación (E-032 a E-043); faltan las de profesores y empresas |
| 7 | Aprendizaje automático | Estilo aprendido (V6) y reconocimiento de elementos (V9), con confianza (V11) |
| 8 | Aplicación industrial | Lectura de piezas ajenas, complemento de Inventor y revisor de planos (V4, V7, V8) |
| 9 | Evaluación y memoria | En curso |

## Presupuesto

El desarrollo **no ha tenido coste económico**.

| Recurso | Uso | Coste |
|---|---|---|
| Autodesk Inventor Professional 2027 | Modelado, planos y API | 0 € (licencia educativa) |
| .NET 8 SDK, Visual Studio Code | Desarrollo C# | 0 € |
| Python 3.11 y librerías (numpy, pandas, scikit-learn, xgboost, matplotlib, jsonschema, PyMuPDF…) | Análisis, métricas y aprendizaje automático | 0 € (licencias libres) |
| Node.js y docx | Generación de la bitácora y la memoria | 0 € |
| Normas UNE-EN ISO | Consulta en AENORmás | 0 € (suscripción de la Biblioteca UPV) |
| Portátil del autor | Ejecución | Equipo propio preexistente |

[PENDIENTE: si la normativa del TFG lo pide, estimar el coste equivalente de mercado (horas de ingeniería, licencia comercial de Inventor, amortización del equipo) a título informativo.]
