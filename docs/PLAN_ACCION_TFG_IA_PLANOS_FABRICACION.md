# Plan de Acción — IA para Automatización Inteligente de Planos de Fabricación

> 📍 **Empezar por [INICIO_PROYECTO.md](INICIO_PROYECTO.md)**: resumen de decisiones, restricciones, fuentes de datos, reutilización, equipo y primeros pasos.

## 1. Visión del proyecto

Desarrollar un sistema de IA/ML capaz de aprender patrones profesionales de selección de vistas, acotación, tolerancias, anotaciones y composición de planos de fabricación a partir de modelos 3D y planos históricos.

La arquitectura debe ser independiente del software CAD. El conocimiento aprendido se representa en un modelo intermedio universal y se traduce posteriormente mediante adaptadores específicos para cada aplicación CAD.

### Concepto central

```text
Modelos/planos públicos
        ↓
Extracción y normalización
        ↓
Dataset universal de planos
        ↓
Modelo de IA/ML
        ↓
Modelo de estilo de empresa
        ↓
Intención de plano
        ↓
Adaptador CAD
        ↓
Plano de fabricación
```

El primer adaptador práctico será Autodesk Inventor.

> **Restricción de presupuesto: coste cero.** El proyecto debe realizarse sin gastar dinero. Solo se utilizarán licencias educativas gratuitas, recursos de la universidad, software libre y fuentes de datos de acceso gratuito. Cualquier recurso de pago (créditos cloud, normas ISO compradas, licencias comerciales, datasets de pago) queda excluido o debe sustituirse por una alternativa gratuita.

---

# 2. Objetivo general

Investigar y desarrollar un prototipo que permita:

1. Extraer información geométrica y de fabricación de modelos CAD.
2. Extraer la semántica y composición de planos existentes.
3. Construir un dataset estructurado que relacione geometría 3D y documentación 2D.
4. Detectar patrones de acotación y composición mediante Data Mining y ML.
5. Crear un modelo base de "Drawing Intelligence".
6. Adaptar dicho modelo al estilo de una empresa mediante ejemplos históricos.
7. Generar automáticamente un plano mediante un adaptador CAD.
8. Evaluar cuantitativamente la calidad y similitud con planos profesionales.

---

# 3. Objetivos específicos

## O1 — Investigación del estado del arte

Investigar:

- CAD automation.
- Automated drawing generation.
- Feature recognition.
- Manufacturing drawing understanding.
- Dimensioning automation.
- Computer vision aplicada a planos.
- Graph neural networks.
- Transformers para datos estructurados.
- Learning from demonstration.
- Few-shot/domain adaptation.
- Layout optimization.
- Knowledge representation.
- APIs de sistemas CAD.

**Resultado:** informe de estado del arte y definición de la propuesta.

---

## O2 — Definir una representación universal

Crear un modelo intermedio independiente de Inventor, SolidWorks, Creo, etc.

Ejemplo:

```json
{
  "part": {},
  "features": [],
  "views": [],
  "dimensions": [],
  "tolerances": [],
  "datums": [],
  "annotations": [],
  "layout": {},
  "style": {}
}
```

El objetivo es que el modelo de IA nunca dependa directamente de una API concreta.

---

# 4. Arquitectura propuesta

```text
┌────────────────────────────────────────────────────┐
│                  DATA SOURCES                      │
│                                                    │
│  Public CAD repositories / authorized datasets     │
│  University datasets / own examples                │
└──────────────────────┬─────────────────────────────┘
                       ↓
┌────────────────────────────────────────────────────┐
│             CAD/DRAWING EXTRACTORS                 │
│                                                    │
│ Inventor │ STEP │ DXF/DWG │ PDF │ Other CAD       │
└──────────────────────┬─────────────────────────────┘
                       ↓
┌────────────────────────────────────────────────────┐
│               NORMALIZATION LAYER                  │
│                                                    │
│ Geometry → Features → Drawing semantics            │
└──────────────────────┬─────────────────────────────┘
                       ↓
┌────────────────────────────────────────────────────┐
│             UNIVERSAL DRAWING DATASET              │
└──────────────────────┬─────────────────────────────┘
                       ↓
┌────────────────────────────────────────────────────┐
│                  AI / ML CORE                      │
│                                                    │
│ Feature reasoning                                  │
│ View selection                                     │
│ Dimension selection                                 │
│ Dimension type                                      │
│ Dimension grouping                                  │
│ Layout prediction                                   │
│ Style representation                                │
└──────────────────────┬─────────────────────────────┘
                       ↓
┌────────────────────────────────────────────────────┐
│              COMPANY STYLE MODEL                   │
│                                                    │
│ Company-specific preferences and patterns          │
└──────────────────────┬─────────────────────────────┘
                       ↓
┌────────────────────────────────────────────────────┐
│              DRAWING INTENT MODEL                  │
└──────────────────────┬─────────────────────────────┘
                       ↓
┌────────────────────────────────────────────────────┐
│                  CAD ADAPTERS                      │
│                                                    │
│ Inventor │ SolidWorks │ Creo │ NX │ ...            │
└──────────────────────┬─────────────────────────────┘
                       ↓
                 FINAL DRAWING
```

---

# 4 bis. ♻️ Reutilización del proyecto previo 3DDescomposer

**Repositorio:** https://github.com/Xkmarasa/3DDescomposer (solución `InventorDrawingAutomation.sln`, C# .NET 8, Inventor 2027, ~61.000 líneas).

Es un motor de generación automática de planos para Inventor que **ya cubre buena parte de las capas de este plan**: extracción de planos, reconocimiento de features 3D, un dataset de decisiones de acotación, aprendizaje por familia, optimizador de layout, QA con métricas y la experiencia acumulada con la API COM. El TFG **no debe empezar desde cero**. Tiene que reutilizar esas piezas y centrar su aportación en lo que el proyecto previo no tiene: **representación universal independiente del CAD + ML entrenado + adaptación de estilo medida experimentalmente**.

> En todo el documento, las marcas **♻️** indican las fases en las que se reutiliza código o conocimiento del repositorio.

## Mapa de reutilización

| Necesidad del TFG | Qué existe en 3DDescomposer | Uso en el TFG |
|---|---|---|
| **Extractor del plano** (views, dimensions, layout) | `Inventor/SnapshotReader.cs` → `Core/Snapshot/SheetSnapshot.cs`: modelo inmutable de una hoja (vistas, cotas, curvas, hoja; cm y radianes). Lee COM una sola vez y el resto es dominio puro. `DrawingFeatureReader.cs` aplica lo mismo a `.idw` existentes | **Reutilizar tal cual.** Añadir un serializador `SheetSnapshot → views.json / dimensions.json / layout.json` |
| **Dataset de decisiones** (Fase 5) | `Core/Drafting/DraftingDecision.cs` + verbo CLI `--decisiones <carpeta>`, que genera `<plano>.decisions.json` por plano: categoría, vista, grupo/cadena, orden, importancia, intención de fabricación y montaje, `DocumentFingerprint` (vistas) y `DimensioningDna` (layout) | **Reutilizar como base de la Fase 5.** Ya está probado sobre 227 planos humanos. Falta `ReferenceGeometry` (la geometría de referencia de la cota), que hoy queda siempre en `null` |
| **Features 3D** (Fase 3 y 4) | `Inventor/InventorFeatureReader.cs` (convierte `SurfaceBody` en `Body3D`, un modelo **neutral**) + motores puros en `Core/Features/`: agujeros (Ø, pasante/ciego/roscado), patrones lineales y circulares, chaflanes y redondeos, cajeras y resaltes, tramos de eje, superficies funcionales. También `GeometryRelations` (paralelo, perpendicular, coaxial) | **Reutilizar.** `Body3D` ya es independiente del CAD, así que es buen candidato para `geometry.json` y `features.json` (representación A/C de la Fase 4) |
| **Familias de pieza** | `Core/Calibration/PartFamilyClassifier.cs`: Placa / Eje / Brida / Soporte / Chapa / Estructura / Conjunto | Encaja con las familias del MVP (ejes, bridas, placas, soportes). Sirve para estratificar el dataset y los splits |
| **Relación cota↔modelo 3D** (`dimension_feature_links.json`) | `Core/Alignment/AlignmentMatcher.cs` (niveles N1 construcción / N2 intent / N3 proximidad), `Inventor/AlignmentRegistry.cs` y `Inventor/AlignmentProbe.cs` (sonda `--align-a0`). Documentado en `PLAN_ALIGNMENT_ENGINE.md` | **Reutilizar, teniendo en cuenta los resultados ya medidos** (ver riesgo R6 más abajo) |
| **Baseline de reglas y minería** (Fase 6, Experimento A) | `Core/DecisionMining/*` (mineros de estrategia de acotación y patrones), `Core/Learning/CaseLibrary.cs` + `PlanPatternMiner.cs` (CBR y patrones por familia), `Core/Dimensioning/*` (datums A/B/C, esquema baseline/chain, redundancia ISO 129) | **Usar como baseline "tradicional"** frente al que comparar los modelos ML |
| **Company Style Model** (Fase 7) | `ProfileLearner` + `FamilyParameterSearch` (calibración por familia a partir de planos del delineante), `ReferenceLibrary`, `DimensioningDna` | Punto de partida conceptual. El TFG lo formaliza como `CompanyStyle` aprendido y mide la curva 5/10/25/50/100/250 |
| **Adaptador Inventor** (Fases 9–12) | `PartDrawingBuilder`, `PartDimensionPipeline` (11 fases de cotas), `SheetMetalDrawingBuilder`, `DrawingLayoutHelpers` | Reutilizar como **ejecutor** del `DrawingIntent`: el TFG genera la intención y este código la dibuja |
| **Layout optimizer** (Fase 10) | `Core/Layout/DimensionLayoutOptimizer.cs` (función de coste, multi-arranque) + planners de vistas, hoja y detalles | Reutilizar directamente |
| **QA y métricas** (Fase 13) | `Inventor/Quality/DrawingQualityAnalyzer.cs` (score 0–100: solapes, cruces, redundancia, cobertura), `Core/Calibration/FeatureExtractor.cs` (~48 métricas por hoja), `SimilarityEngine`, `DocumentComparator` (Behaviour/Document score frente al plano humano) | Base de las métricas de calidad visual y *style similarity* |
| **Robustez en lotes nocturnos** (Fase 16) | `InventorConnector`, `InventorJobRunner` (`RunResilient`: health-check, relanzamiento, guardia de memoria), `InventorDialogWatcher` | Reutilizar tal cual para extraer datasets por la noche |
| **Validación y reproducibilidad** (Fase 17) | `Core/Validation/*` (bancos por capa), `tools/CI.ps1`, `banco-pruebas.csv`, `Core.Tests` | Reutilizar la disciplina: bancos de regresión y medidas A/B antes de adoptar un cambio |
| **Conocimiento de la API COM** | `documentacion/INVENTOR_BUGS.md` | **Lectura obligatoria antes de escribir cualquier llamada COM nueva** |
| **Fuentes de datos** | `documentacion/FUENTES_PROYECTOS.md`: *Inventor Sample Files* de Autodesk Support (zip de Inventor 2022, ~480 MB, con `.idw`, sin login), además de Car_Seat, Fishing_Rod, Inkjet_Printer y BrewMain. El zip "Punchtool" **no sirve** (no trae planos) | Primera fuente de pares IPT+IDW, gratuita |

## Hallazgos del proyecto previo que condicionan este plan

1. **R6: el enlace cota→modelo NO sale directamente de los planos humanos** (medido con `--align-a0` sobre 227 `.idw` manuales):
   - cota → `GeometryIntent`: **100 %**;
   - intent → `DrawingCurve`: **100 %**;
   - `DrawingCurve.ModelGeometry`: **0 %**, incluso abriendo el modelo referenciado. La causa no está aislada.
   - En los planos **generados por el motor** llega al modelo el **72 %** (conjuntos 100 %, piezas 32 %, porque las cotas creadas con *Retrieve Dimensions* traen `Geometry = null`).
   - **Identidad estable entre sesiones** (`GetReferenceKey`): **0**.

   ⇒ La relación 3D↔2D (`dimension_feature_links.json`) **no puede darse por hecha** en planos históricos de empresa. Opciones:
   - (a) aislar la causa del 0 %, por ejemplo con planos acotados a mano en Inventor 2027 por el propio alumno. Es el **primer experimento técnico** del TFG;
   - (b) emparejamiento geométrico (N3: valor + dirección + posición proyectada) con certeza declarada;
   - (c) generar casos sintéticos en los que el enlace se registra en el momento de crear la cota (N1).

2. **El delineante no acota de forma exhaustiva**: 5–9 cotas de media por vista frente a cientos de aristas. El Modelo 1 (*dimension necessity*) está **muy desbalanceado** y debe evaluarse con precision/recall o PR-AUC, nunca con accuracy.
3. **Vocabulario de vistas**: el 65 % de las ortogonales humanas no aparecen como canónicas porque las vistas proyectadas devuelven `kArbitraryViewOrientation`. Hay que normalizarlas con `Core/Drafting/ViewOrientationVocabulary` (eje de modelo, sin signo) antes de entrenar el Modelo 3 (*view selection*).
4. **Las reglas `pro-*` no separan humano de motor** en el corpus de 227 planos. Las "reglas profesionales" escritas a mano no son una verdad fiable, lo que refuerza la hipótesis de aprender el estilo a partir de datos.

## Qué NO reutilizar (fuera del alcance del MVP)

- Las rutas de **chapa, estructura/conjunto, despiece con globos, BOM y Excel**.
- El sistema de ~47 flags y adendas históricas. Solo se incorpora el comportamiento **vigente** que necesite la ruta de pieza.
- El PKE, los grafos de conocimiento y la minería documental de PDFs (`IDES`, `DocMining`), salvo como referencia para el estado del arte.

## Integración con la arquitectura del TFG

```text
3DDescomposer (C#, reutilizado)             TFG (nuevo)
───────────────────────────────             ─────────────────────────────
InventorFeatureReader → Body3D ──┐
SnapshotReader → SheetSnapshot ──┼──► Exportador JSON ──► UniversalDrawing (Python)
DraftingDecisionExtractor ───────┘    (nuevo, fino)            │
                                                               ▼
                                                   Dataset Parquet + ML (sklearn/PyTorch)
                                                               │
                                                               ▼
PartDrawingBuilder / Optimizer / QA ◄──── DrawingIntent JSON ◄─┘
   (adaptador Inventor, reutilizado)
```

Regla: el código nuevo del TFG **no depende de las clases de 3DDescomposer** salvo a través del JSON. Así se mantiene la separación CAD/IA (criterio de éxito §31) y se puede sustituir el adaptador más adelante.

## ⛔ Alcance de la reutilización: SOLO código y conclusiones propias

**Decisión del autor:** de 3DDescomposer se reutiliza **únicamente**:

1. el **código fuente** (C#), que es obra propia;
2. las **conclusiones y el conocimiento técnico** de sus documentos `.md` (semántica de la API, diseño, hallazgos medidos), que también son propios.

**NO se reutiliza ningún plano ni modelo de la empresa**:

- ni el corpus de 227 planos (`227_idw`);
- ni sus `*.decisions.json`, `*.features.csv` o `calibracion-referencias*.csv`, que son datos derivados de esos planos;
- ni `referencia/12997-10-100 …`;
- ni los ficheros de conocimiento aprendido de ese corpus (`politicas*.json`, `recetas-vistas-pke.json`, `conocimiento.csv`, `fichas-modelo.json`, `calibracion-perfiles.csv`).

El dataset del TFG se construye **desde cero** con fuentes propias o públicas: *Inventor Sample Files*, piezas modeladas por el alumno, fuentes con licencia académica y trabajos de alumnos con autorización.

**Cómo se usan las conclusiones medidas sobre ese corpus** (5–9 cotas por vista, 65 % de vistas no canónicas, 0 % de `ModelGeometry`, reglas `pro-*` que no discriminan): se citan como **hipótesis de partida** que motivan decisiones de diseño y se **vuelven a medir con el dataset propio del TFG**. Los datos originales no se publican ni se reproducen.

Otras notas:

- El repositorio de 3DDescomposer es **privado**, así que la norma UNE y el plano de empresa que contiene no están expuestos. Si en algún momento se hace público (por ejemplo, para entregarlo con el TFG), hay que retirar antes `norma-une-1-039-98-…acotación.pdf` y `referencia/`. El repositorio nuevo del TFG no debe incluirlos.
- Al copiar código, eliminar las constantes o valores por defecto que se hayan **calibrado** con planos de la empresa (knobs de `calibracion-perfiles.csv`, umbrales como `DefaultMaxCost = 440`). En el TFG se recalibran con el dataset propio.
- Todo lo reutilizado encaja con la restricción de **coste cero**: licencia educativa de Inventor + .NET + Visual Studio Community.

---

# 5. Fase 0 — Definición y alcance

## Duración orientativa
1–2 semanas.

## Tareas

- Definir exactamente qué tipos de piezas se estudiarán.
- Decidir si el MVP se limitará a piezas mecánicas.
- Definir qué elementos del plano serán objetivo.
- Definir CAD inicial: Autodesk Inventor.
- Definir formatos de entrada.
- Definir métricas.
- Investigar licencias y condiciones de uso de las fuentes de datos.
- Definir qué datos se pueden almacenar y redistribuir.

## MVP recomendado

Limitar inicialmente a:

- piezas mecánicas;
- planos de fabricación de piezas;
- vistas ortogonales + isométrica;
- cotas lineales;
- diámetros;
- radios;
- ángulos;
- tolerancias básicas;
- agujeros;
- patrones;
- chaflanes;
- redondeos;
- layout de cotas.

No intentar inicialmente:

- planos de grandes ensamblajes;
- GD&T completo;
- soldadura avanzada;
- simbología compleja;
- procesos industriales;
- interpretación completa del dibujo técnico.

---

# 6. Fase 1 — Estado del arte

## Tareas

Buscar trabajos sobre:

- Automated Mechanical Drawing Generation.
- CAD feature recognition.
- Computer vision for engineering drawings.
- Dimension extraction.
- Automated dimensioning.
- CAD-to-drawing generation.
- Engineering drawing understanding.
- Manufacturing feature recognition.
- Learning from demonstration.
- Few-shot adaptation.
- Layout generation.
- Graph-based geometric learning.

## Fuentes

Priorizar:

- IEEE Xplore.
- ACM Digital Library.
- ScienceDirect.
- Springer.
- arXiv.
- Google Scholar.
- documentación oficial de APIs CAD.

## Resultado

Crear:

```text
docs/
├── estado_del_arte.md
├── referencias.bib
└── gap_analysis.md
```

El `gap_analysis` debe responder:

> ¿Qué problema concreto todavía no está resuelto satisfactoriamente y qué aporta este proyecto?

---

# 7. Fase 2 — Construcción del dataset

## Objetivo

Crear un dataset que mantenga la relación:

```text
3D geometry
      ↕
drawing
      ↕
dimension semantics
```

## Prioridad de datos

### Nivel 1

Modelo CAD + plano nativo.

### Nivel 2

Modelo CAD + PDF/DXF.

### Nivel 3

Solo plano.

Los ejemplos de nivel 3 pueden servir para visión, pero son menos útiles para aprender la relación entre feature 3D y dimensión.

---

# 8. Estructura recomendada del dataset

```text
dataset/
├── raw/
│   ├── source_001/
│   ├── source_002/
│   └── ...
│
├── processed/
│   ├── part_000001/
│   │   ├── geometry.json
│   │   ├── features.json
│   │   ├── views.json
│   │   ├── dimensions.json
│   │   ├── annotations.json
│   │   ├── layout.json
│   │   └── metadata.json
│   │
│   └── ...
│
├── train/
├── validation/
└── test/
```

---

# 9. Fase 3 — Extractor CAD

## Primer objetivo: Inventor

> ♻️ **Reutilizar de 3DDescomposer** (§4 bis): `SnapshotReader` + `DrawingFeatureReader` (plano), `InventorFeatureReader` + `Core/Features/*` (modelo), `AlignmentMatcher` + `AlignmentProbe` (relación), `InventorJobRunner` (lotes). El trabajo nuevo es el **exportador a JSON del esquema universal**, no el extractor COM. Leer antes `INVENTOR_BUGS.md`.

Crear un extractor que obtenga:

### Del modelo

- faces;
- edges;
- vertices;
- solids;
- bounding boxes;
- holes;
- cylinders;
- planes;
- fillets;
- chamfers;
- threads;
- patterns;
- model dimensions;
- feature hierarchy cuando sea accesible.

### Del plano

- sheets;
- views;
- view type;
- scale;
- view position;
- dimensions;
- dimension type;
- dimension value;
- precision;
- tolerance;
- references;
- annotations;
- text;
- symbols;
- layout;
- relationships con el modelo cuando estén disponibles.

---

# 10. Fase 4 — Representación geométrica

Investigar varias representaciones.

## Opción A — Feature vector

```text
part
 ├── dimensions
 ├── holes
 ├── cylinders
 ├── planes
 ├── fillets
 └── chamfers
```

Ventajas:

- sencilla;
- rápida;
- fácil de entrenar.

## Opción B — Graph representation

```text
FACE
 ├── EDGE
 ├── EDGE
 └── FACE
       └── FEATURE
```

Puede ser más potente para relaciones geométricas.

## Opción C — híbrida

Usar features + relaciones geométricas.

**Recomendación:** comenzar por A y evolucionar a C si los resultados lo justifican.

---

# 11. Fase 5 — Dataset de decisiones

> ♻️ **Ya existe en 3DDescomposer**: `DraftingDecision` / `DraftingDecisionSet` y el verbo `--decisiones` (genera `*.decisions.json`). Hay que extenderlo con el enlace a la feature 3D (`ReferenceGeometry`, hoy siempre `null`), que depende del riesgo R6.

No almacenar únicamente:

> "la pieza tiene una cota de 250 mm".

Almacenar:

```text
feature
↓
dimension
↓
dimension type
↓
view
↓
reference geometry
↓
position
↓
priority
↓
group
```

Ejemplo:

```json
{
  "feature": "cylinder_03",
  "decision": {
    "dimension_required": true,
    "dimension_type": "diameter",
    "view": "front",
    "priority": 2,
    "group": "functional"
  }
}
```

Esto convierte los planos en datos de aprendizaje.

---

# 12. Fase 6 — Primeros modelos ML

No comenzar entrenando una IA generativa enorme.

> ♻️ **Baseline de reglas**: usar los motores de 3DDescomposer (`Core/Dimensioning/*`, `Core/DecisionMining/*`, `CaseLibrary`, `PlanPatternMiner`) como sistema "tradicional" del Experimento A. Ojo: el Modelo 1 está muy desbalanceado (el delineante acota 5–9 cotas por vista frente a cientos de aristas), así que se evalúa con PR-AUC y F1, no con accuracy. Para el Modelo 3, normalizar antes las orientaciones con `ViewOrientationVocabulary`.

Crear modelos pequeños para tareas concretas.

## Modelo 1 — Dimension necessity

Pregunta:

> ¿Esta feature necesita una dimensión?

Entrada:

```text
feature geometry
+
context
+
existing dimensions
```

Salida:

```text
0 / 1
```

---

## Modelo 2 — Dimension type

Salida:

```text
LINEAR
DIAMETER
RADIUS
ANGULAR
ORDINATE
```

---

## Modelo 3 — View selection

Entrada:

```text
feature
+
part geometry
```

Salida:

```text
FRONT
BACK
LEFT
RIGHT
TOP
BOTTOM
ISOMETRIC
```

---

## Modelo 4 — Dimension priority

Predice qué dimensiones son:

```text
critical
important
secondary
optional
```

---

# 13. Fase 7 — Modelo de estilo de empresa

> ♻️ **Antecedente en 3DDescomposer**: `ProfileLearner`, `FamilyParameterSearch`, `ReferenceLibrary` y `DimensioningDna` (calibración por familia a partir de planos del delineante). El TFG lo convierte en un `CompanyStyle` aprendido y medible.

Crear una representación:

```text
CompanyStyle
├── dimension_strategy
├── datum_strategy
├── view_strategy
├── layout_strategy
├── tolerance_strategy
├── annotation_strategy
└── visual_style
```

Ejemplo:

```json
{
  "dimension_strategy": {
    "baseline_ratio": 0.72,
    "chain_ratio": 0.18,
    "mixed_ratio": 0.10
  },
  "view_strategy": {
    "front_probability": 1.0,
    "side_probability": 0.74,
    "top_probability": 0.38
  }
}
```

Los valores anteriores son solo ejemplos conceptuales, no datos reales.

---

# 14. Fase 8 — Adaptación con pocos ejemplos

Experimento fundamental:

Entrenar modelo base con dataset público.

Después adaptar con:

```text
5 planos
10 planos
25 planos
50 planos
100 planos
250 planos
```

Medir el rendimiento en cada punto.

Pregunta experimental:

> ¿Cuántos ejemplos necesita el sistema para reproducir de forma consistente las convenciones de una empresa?

**Origen del "estilo de empresa" sin usar datos de empresa:** como no se utilizan los planos de la empresa del proyecto previo, el estilo a adaptar se obtiene de:

- una **empresa colaboradora nueva**, con autorización escrita, si aparece;
- o **estilos simulados**: el alumno acota el mismo conjunto de piezas propias con dos o más convenciones coherentes y documentadas (por ejemplo, estilo A = acotación en línea base desde datums y pocas vistas; estilo B = cadena y vistas completas). Así se mide si el modelo aprende a distinguir y reproducir cada estilo.

---

# 15. Fase 9 — Motor híbrido

No permitir que el ML controle directamente la API CAD.

Usar:

```text
ML
 ↓
Prediction
 ↓
Constraint / Rule Engine
 ↓
Validation
 ↓
Optimization
 ↓
CAD Adapter
```

Las reglas pueden comprobar:

- cotas duplicadas;
- dimensiones imposibles;
- dimensiones redundantes;
- colisiones;
- información no cubierta;
- vistas insuficientes;
- valores inconsistentes;
- posiciones inválidas.

---

# 16. Fase 10 — Layout optimizer

> ♻️ **Reutilizar** `Core/Layout/DimensionLayoutOptimizer` y los planners de vistas, hoja y detalles de 3DDescomposer. No reimplementarlos.

Optimizar:

```text
dimension positions
view positions
spacing
dimension groups
text readability
sheet usage
```

Función conceptual:

```text
Score =
  dimension_coverage
+ feature_coverage
+ style_similarity
+ readability
+ layout_quality
- collisions
- redundancy
```

No convertir este score en una "verdad universal": debe utilizarse como función experimental configurable.

---

# 17. Fase 11 — Adaptador Inventor

> ♻️ **Reutilizar** `PartDrawingBuilder` + `PartDimensionPipeline` + `DrawingLayoutHelpers` de 3DDescomposer como ejecutores. Lo nuevo es la entrada: un `DrawingIntent` JSON en lugar de las decisiones internas del motor.

Crear una capa:

```text
Core
└── DrawingIntent

Infrastructure
└── Validation / storage

InventorAdapter
├── ModelReader
├── DrawingReader
├── ViewCreator
├── DimensionCreator
├── AnnotationCreator
└── DrawingExporter
```

El Core no debe conocer clases COM de Inventor.

---

# 18. Fase 12 — Generación completa

Pipeline:

```text
IPT
 ↓
Geometry Extraction
 ↓
Feature Recognition
 ↓
AI Predictions
 ↓
Drawing Intent
 ↓
Company Style
 ↓
Constraint Engine
 ↓
Layout Optimization
 ↓
Inventor Adapter
 ↓
IDW
 ↓
QA
```

---

# 19. Fase 13 — Evaluación

> **Actualización 2026-09-30: validación en tres niveles de evidencia.** La evaluación se organiza como **validador A normativo** (¿es correcto?), **validador B comparativo** (¿se parece a lo que decide un delineante?, medido contra un *Reference Benchmark* con casos GOLD, SILVER y BRONZE) y **validador C humano** (evaluación ciega).
>
> La **comparación 3D → plano** (*Feature Coverage*) es el eje común. El resultado se informa por dimensiones, sin nota única de «profesionalidad». Diseño, reutilización de 3DDescomposer, fuentes de referencia y plan V0–V4 en [`VALIDACION_TRES_NIVELES.md`](VALIDACION_TRES_NIVELES.md). Esqueleto en `benchmark/`.

Crear un conjunto de test que el modelo no haya visto.

> ♻️ **Métricas existentes** en 3DDescomposer: `DrawingQualityAnalyzer` (score, solapes, cruces, redundancia, cobertura), `FeatureExtractor` (~48 métricas), `SimilarityEngine` y `DocumentComparator` (Behaviour/Document score frente al plano humano). Sirven para la calidad visual y la *style similarity*.

Evaluar:

## Cobertura

```text
Feature Coverage
Dimension Recall
Dimension Precision
View Coverage
```

## Calidad geométrica

```text
Invalid Dimensions
Redundant Dimensions
Missing Critical Dimensions
```

## Calidad visual

```text
Dimension Collisions
Text Overlap
View Overlap
Sheet Utilization
```

## Adaptación empresarial

```text
Style Similarity
Company Convention Accuracy
Human Correction Rate
```

## Rendimiento

```text
Generation Time
CPU
RAM
GPU
Dataset processing time
```

---

# 20. Fase 14 — Evaluación humana

> **Protocolo ciego** (validador C). Material:
>
> - el modelo;
> - dos planos anónimos del mismo caso (humano e IA), en orden aleatorio.
>
> El evaluador:
>
> - elige el que prefiere;
> - marca las correcciones: + añadir, − eliminar, ↔ mover, ↻ cambiar de vista, ✎ modificar anotación;
> - dice si fabricaría con ese plano.
>
> El acuerdo entre evaluadores se mide con α de Krippendorff. Ver `VALIDACION_TRES_NIVELES.md` §4.5.

Crear una prueba con delineantes/ingenieros si la universidad puede facilitar participantes.

Presentar:

```text
Plano original
Plano generado
```

Y registrar:

- correcciones;
- dimensiones añadidas;
- dimensiones eliminadas;
- dimensiones movidas;
- vistas modificadas;
- anotaciones modificadas;
- valoración de utilidad.

La métrica más interesante puede ser:

```text
Human Correction Rate
```

---

# 21. Fase 15 — Experimentos

## Experimento A

Reglas tradicionales vs ML.

## Experimento B

ML vs sistema híbrido.

## Experimento C

Modelo general vs modelo adaptado.

## Experimento D

5/10/25/50/100/250 ejemplos de empresa.

## Experimento E

Dataset público únicamente vs dataset público + empresa.

## Experimento F

Diferentes representaciones geométricas.

---

# 22. Fase 16 — Uso de servidores universitarios

## Equipo local disponible (verificado 2026-09-28)

| Componente | Valor |
|---|---|
| CPU | Intel Core i5-1334U (portátil, 10 núcleos / 12 hilos) |
| RAM | 16 GB |
| GPU | Intel Iris Xe integrada (sin CUDA) |
| Disco | SSD 512 GB (~149 GB libres) |

### Reparto de trabajo

| Tarea | Dónde |
|---|---|
| Desarrollo, Inventor, extractor C# y adaptador | Portátil |
| Extracción de dataset por lotes | Portátil, **por la noche** |
| Dataset (JSON/Parquet, pandas) | Portátil |
| Modelos 1–4 con scikit-learn / XGBoost | Portátil (CPU; segundos o minutos) |
| Redes neuronales pequeñas o GNN | Portátil en CPU si el dataset es pequeño; si no, fuera |
| Modelos grandes o búsqueda intensiva de hiperparámetros | Servidores de la universidad o Google Colab / Kaggle gratuitos |

### Arquitectura distribuida: portátil (Inventor) ↔ servidor (Python)

Inventor solo está instalado en el portátil; en los ordenadores de la universidad no se podrá instalar. Por eso **todo lo que necesita Inventor se hace en el portátil** y **todo lo demás puede ir al servidor**. La frontera entre los dos son **ficheros de datos**, nunca llamadas remotas.

```text
PORTÁTIL (Windows + Inventor)                 SERVIDOR UNIVERSIDAD (Linux, solo Python)
─────────────────────────────                 ─────────────────────────────────────────
IPT/IDW ─► extractor C# ─► raw JSON ──sync──► validación del esquema
           (lotes nocturnos)                  ► normalización → Parquet (dataset vN)
                                              ► features / grafos
                                              ► entrenamiento + búsqueda de hiperparámetros
                                              ► experimentos A–F (MLflow)
                                              ► predicciones sobre el conjunto de test
DrawingIntent JSON ◄───────────────sync────── ◄┘
      │
      ▼
adaptador Inventor ─► IDW generado ─► QA / métricas ─► resultados JSON ──sync──► informes
```

Reglas:

1. **Extraer una vez y en crudo, todo lo que dé la API.** El tiempo de Inventor es el recurso escaso (un solo equipo, 16 GB, una sesión COM). El extractor guarda **toda** la información disponible (geometría, caras, aristas, features, vistas, cotas, intents, curvas, texto, posiciones), no solo las features que se usan hoy. Las features derivadas se calculan en el servidor a partir del crudo, así que cambiar de representación (Fase 4) **no exige volver a abrir Inventor**.
2. **El crudo es inmutable y versionado**: `raw/<fuente>/<pieza>/...json` + `metadata.json` (fuente, licencia, fecha, versión del extractor). Si cambia el extractor, se sube la versión y se reextrae solo lo necesario.
3. **El servidor no necesita Inventor ni Windows.** Solo Python y el dataset.
4. **Sincronización:**
   - `rsync` / `scp` por SSH, o el almacenamiento que ofrezca la universidad;
   - el código, por Git;
   - los datos nunca por Git (sección 23);
   - **basta con una conexión doméstica normal**: el volumen es de cientos de MB en total (JSON comprimido, Parquet), `rsync -z` solo envía lo que cambia, y los trabajos en el servidor se lanzan con `tmux`/`nohup` o el planificador para que un corte de conexión no los detenga. Puede hacer falta la VPN de la universidad.
5. **El bucle de generación y evaluación sí vuelve al portátil**: el servidor produce `DrawingIntent` JSON, el portátil genera los IDW con Inventor y mide QA, y los resultados vuelven al servidor para los informes.
6. **Solo se suben al servidor datos cuya licencia permita almacenarlos** (checklist de la sección 25 de RECURSOS). Los datos de empresa del proyecto previo no se usan en ningún caso.

Qué aporta cada lado:

| Portátil | Servidor |
|---|---|
| Extracción (lotes nocturnos) | Procesado y dataset Parquet |
| Generación de planos (adaptador) | Entrenamiento y búsqueda de hiperparámetros |
| QA de los planos generados | Experimentos repetidos (curva 5–250 ejemplos, semillas, A–F) |
| Desarrollo y depuración | MLflow, informes, jobs nocturnos |

**¿Inventor en un servidor de la universidad?** Evaluado el 2026-09-28: **no compensa para el MVP**.

- **Requisitos:** Inventor necesita Windows con gráficos, y la automatización COM exige una **sesión de usuario interactiva** (no funciona como servicio). La mayoría de servidores universitarios son Linux sin entorno gráfico.
- **Velocidad:** la API COM es de un solo hilo, así que el rendimiento depende de la velocidad de un núcleo. Un Xeon de servidor no suele ser más rápido que el i5-1334U en eso.
- **Licencia:** la licencia de estudiante es personal. Instalarla en un servidor de la universidad requeriría la licencia de centro de la universidad; hay que preguntar a sistemas.
- **Volumen:** con 20–250 piezas del MVP, la extracción en el portátil cabe en una o pocas noches.

**Cuándo sí tendría sentido:** si el dataset llega a miles de piezas o si varias máquinas Windows con Inventor pudieran extraer en paralelo. Alternativa realista: los **PCs de laboratorio** que ya tengan Inventor, por escritorio remoto y en horario nocturno, con permiso de la universidad. Como la frontera portátil↔servidor son ficheros, mover el extractor a otra máquina Windows no exige cambiar la arquitectura.

Nota: los modelos del MVP (scikit-learn / XGBoost) también se pueden entrenar en el portátil. El servidor aporta sobre todo **volumen de experimentos** (muchas ejecuciones repetidas) y, más adelante, redes neuronales o GNN.

### Reglas de uso con 16 GB

1. No ejecutar Inventor y entrenamientos a la vez: Inventor puede ocupar 6–10 GB.
2. Bajar `MaxInventorWorkingSetBytes` del `InventorJobRunner` reutilizado de 8 GB a **~5–6 GB**.
3. Usar `--restart-every 20–30` en extracciones largas.
4. Portátil enchufado y en modo "Máximo rendimiento" durante los lotes (los procesadores "U" bajan de velocidad con batería).
5. Limpiar `output/` periódicamente; Inventor ocupa unos 40 GB instalado.
6. Cerrar navegador y otras aplicaciones pesadas mientras corre Inventor.

Crear un sistema de jobs nocturnos:

```text
job_queue
├── dataset_extraction
├── feature_generation
├── training
├── hyperparameter_search
├── evaluation
└── report_generation
```

Durante el día:

```text
development
debugging
visualization
```

Durante la noche:

```text
batch processing
training
experiments
```

Registrar cada ejecución:

```text
experiment_id
dataset_version
model_version
parameters
hardware
training_time
metrics
```

---

# 23. Fase 17 — Reproducibilidad

Todo experimento debe ser reproducible.

Guardar:

```text
experiments/
├── EXP001/
├── EXP002/
├── EXP003/
└── ...
```

Cada experimento:

```text
config.json
dataset_version.txt
model_version.txt
metrics.json
logs.txt
```

Utilizar control de versiones para:

- código;
- esquemas;
- configuración;
- documentación.

No guardar datasets con copyright en Git.

---

# 24. Fase 18 — MVP

El MVP mínimo defendible debería hacer:

```text
INPUT
IPT + IDW histórico

↓

EXTRACTOR

↓

FEATURE DATA

↓

AI

↓

DRAWING INTENT

↓

INVENTOR ADAPTER

↓

NEW IDW
```

Y debería poder demostrar:

1. detección de features;
2. selección de dimensiones;
3. selección de vistas;
4. generación de cotas;
5. distribución;
6. adaptación de estilo;
7. validación.

---

# 25. Qué NO intentar en el primer MVP

No intentar:

- entrenar un LLM desde cero;
- soportar todos los CAD;
- descargar "todo Internet";
- resolver todos los estándares de dibujo;
- resolver GD&T completo;
- generar planos de cualquier industria;
- sustituir completamente a un delineante;
- garantizar automáticamente la fabricación.

El TFG debe demostrar una hipótesis, no construir un producto industrial completo.

---

# 26. Fases temporales orientativas

## Mes 1

Investigación + alcance + arquitectura.

## Mes 2

Fuentes de datos + licencias + dataset inicial.

## Mes 3

Extractor CAD + esquema universal.

## Mes 4

Feature extraction + dataset procesado.

## Mes 5

Primeros modelos ML.

## Mes 6

Drawing Intent + reglas.

## Mes 7

Company Style Model.

## Mes 8

Adaptador Inventor + generación.

## Mes 9

Evaluación + experimentos + memoria.

Si hay más tiempo:

## Mes 10+

Segundo CAD adapter / modelos más avanzados / validación externa.

---

# 27. Estructura del repositorio

```text
project/
│
├── src/
│   ├── core/
│   ├── extraction/
│   ├── dataset/
│   ├── ml/
│   ├── inference/
│   ├── optimization/
│   ├── validation/
│   ├── adapters/
│   │   └── inventor/
│   └── api/
│
├── dataset/
│   ├── raw/
│   ├── processed/
│   └── metadata/
│
├── experiments/
├── models/
├── notebooks/
├── docs/
├── tests/
├── configs/
└── scripts/
```

---

# 28. Tecnologías candidatas

## Lenguaje

Python para:

- ML;
- Data Mining;
- procesamiento;
- experimentos.

C# para:

- Inventor;
- API CAD;
- generación de planos;
- integración .NET.

## ML

Investigar:

- scikit-learn;
- PyTorch;
- XGBoost/LightGBM;
- modelos basados en grafos si son necesarios.

## Datos

- NumPy.
- pandas.
- PyArrow/Parquet.
- JSON.
- SQLite/PostgreSQL según necesidades.

## Experimentación

- MLflow o sistema propio ligero.
- Jupyter.
- Git.

## Visualización

- matplotlib.
- Plotly.
- herramientas web si se necesita dashboard.

---

# 29. Riesgos principales

## R1 — Dataset insuficiente

Mitigación:

- reducir alcance;
- utilizar datasets propios/autorizados;
- generar casos sintéticos para experimentación controlada.

## R2 — Licencias

Mitigación:

- almacenar metadatos y features cuando la licencia no permita redistribución;
- usar APIs oficiales;
- documentar licencia de cada fuente.

## R3 — API CAD limitada

Mitigación:

- arquitectura adapter;
- separar extractor del modelo ML;
- comenzar con Inventor.

## R4 — ML no supera reglas

Esto no invalida el TFG.

Es un resultado experimental válido.

## R5 — Demasiada complejidad

Aplicar MVP estricto y añadir funcionalidades solo si las métricas justifican su inclusión.

## R6 — Enlace cota↔modelo no disponible en planos humanos (medido en 3DDescomposer)

`DrawingCurve.ModelGeometry` resolvió el **0 %** en 227 planos manuales (72 % en planos generados; identidad estable entre sesiones: 0 %).

Mitigación:

- primer experimento técnico: aislar la causa con planos acotados a mano en Inventor 2027;
- emparejamiento geométrico N3 con certeza declarada;
- casos sintéticos con enlace N1 registrado en el momento de crear la cota;
- detalle en `3DDescomposer/documentacion/PLAN_ALIGNMENT_ENGINE.md` e `INVENTOR_BUGS.md` §ALIGN-A0/A0bis.

## R7 — Arrastrar la complejidad del proyecto previo

3DDescomposer tiene ~61.000 líneas y ~47 flags.

Mitigación: reutilizar solo la ruta de **pieza** y conectarla al TFG únicamente a través de JSON (§4 bis).

---

# 30. Resultado académico esperado

El proyecto debería entregar:

1. Estado del arte.
2. Dataset estructurado.
3. Esquema universal de representación.
4. Extractor CAD.
5. Modelos ML.
6. Company Style Model.
7. Drawing Intent Model.
8. Motor de validación.
9. Layout optimizer.
10. Adaptador Inventor.
11. Generador de planos.
12. Sistema experimental reproducible.
13. Métricas.
14. Comparación de métodos.
15. Memoria del TFG.

---

# 31. Criterio de éxito

El proyecto será considerado satisfactorio si demuestra experimentalmente que:

> Un sistema puede extraer patrones de documentación de fabricación, representarlos de forma independiente del software CAD y utilizar ejemplos históricos de una organización para modificar la generación automática de nuevos planos.

La calidad absoluta de los planos no debe ser el único criterio. Debe demostrarse también:

- reproducibilidad;
- generalización;
- adaptación;
- separación CAD/IA;
- mejora cuantificable;
- reducción de intervención humana.

---

# 32. Primeros 10 pasos concretos

1. Crear repositorio Git del TFG e incorporar el código de 3DDescomposer para la parte C# (solo código, sin `referencia/`, la norma UNE ni los datos derivados del corpus de la empresa).
2. Crear documento de requisitos.
3. Investigar estado del arte.
4. Definir esquema `UniversalDrawing` a partir de `SheetSnapshot`, `Body3D` y `DraftingDecisionSet`, que ya existen.
5. Identificar 3–5 fuentes de datos legalmente utilizables: *Inventor Sample Files* primero y piezas propias. No usar planos ni datos derivados de la empresa del proyecto previo (§4 bis).
6. Conseguir 20–50 ejemplos iniciales.
7. ♻️ Exportador JSON sobre el extractor de 3DDescomposer + **experimento R6** (¿por qué `ModelGeometry = 0` en planos manuales?).
8. Crear primer dataset JSON/Parquet.
9. Implementar baseline basado en reglas.
10. Entrenar el primer modelo ML y compararlo con el baseline.

**Regla fundamental:** no empezar por la IA. Empezar por el dato y la representación.
