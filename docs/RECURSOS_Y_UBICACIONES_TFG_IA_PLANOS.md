# Mapa de Recursos y Ubicaciones — Proyecto IA para Planos de Fabricación

Este documento identifica dónde encontrar los recursos técnicos, datasets, documentación, software y herramientas necesarios para desarrollar el proyecto.

> **Importante:** las fuentes de datos CAD deben utilizarse respetando sus licencias, términos de uso, restricciones de descarga y derechos de redistribución. No asumir que un archivo visible públicamente puede incorporarse automáticamente a un dataset redistribuible.

---

# 1. Fuentes de datos CAD públicas

## 1.1 3D ContentCentral

**Web:** https://www.3dcontentcentral.com/

Utilidad:

- modelos CAD;
- piezas;
- componentes;
- contenido de fabricantes;
- búsqueda de modelos.

**API:** https://api.3dcontentcentral.com/swagger

Utilidad para el proyecto:

- investigar acceso programático;
- buscar contenido;
- estudiar metadatos;
- construir un extractor compatible cuando los términos de uso lo permitan.

Prioridad: ALTA.

---

## 1.2 TraceParts

**Web:** https://www.traceparts.com/

**Developer/API:** https://developers.traceparts.com/

Utilidad:

- modelos CAD;
- componentes industriales;
- contenido de fabricantes;
- APIs y servicios para integración.

Prioridad: ALTA.

---

## 1.3 GrabCAD

**Web:** https://grabcad.com/

Utilidad:

- modelos CAD;
- proyectos;
- piezas;
- ensamblajes;
- ejemplos de diseño.

Uso recomendado:

- investigación;
- identificación de datasets;
- selección manual de ejemplos cuando la licencia lo permita.

No asumir que todo el contenido puede descargarse y redistribuirse automáticamente.

Prioridad: MEDIA-ALTA.

---

## 1.4 3Dfindit

**Web:** https://www.3dfindit.com/

Utilidad:

- componentes industriales;
- modelos CAD;
- catálogos de fabricantes.

Puede resultar especialmente interesante para piezas normalizadas y componentes industriales.

Prioridad: MEDIA-ALTA.

---

# 2. Fuentes para investigación científica

## 2.1 Google Scholar

**Web:** https://scholar.google.com/

Buscar:

```text
automated mechanical drawing generation
automated dimensioning CAD
engineering drawing understanding
CAD feature recognition
manufacturing drawing machine learning
automatic dimension placement
CAD drawing generation AI
engineering drawing computer vision
```

Prioridad: MÁXIMA.

---

## 2.2 IEEE Xplore

**Web:** https://ieeexplore.ieee.org/

Buscar investigaciones sobre:

- CAD;
- computer vision;
- ML;
- engineering drawings;
- manufacturing.

Prioridad: MÁXIMA.

---

## 2.3 ACM Digital Library

**Web:** https://dl.acm.org/

Interesante para:

- machine learning;
- computer vision;
- HCI;
- geometric computing;
- document understanding.

Prioridad: ALTA.

---

## 2.4 ScienceDirect

**Web:** https://www.sciencedirect.com/

Buscar:

- CAD/CAM;
- manufacturing;
- engineering design;
- automated design;
- feature recognition.

Prioridad: ALTA.

---

## 2.5 SpringerLink

**Web:** https://link.springer.com/

Especialmente útil para:

- CAD;
- manufacturing;
- computer vision;
- engineering design;
- AI.

Prioridad: ALTA.

---

## 2.6 arXiv

**Web:** https://arxiv.org/

Útil para:

- papers recientes;
- Transformers;
- vision;
- graph neural networks;
- generative AI;
- geometric deep learning.

Prioridad: MEDIA-ALTA.

---

# 3. Autodesk Inventor

## 3.1 API oficial

**Documentación:** https://help.autodesk.com/view/INVNTOR/2027/ENU/

Utilizar como fuente principal para comprender la API de Inventor.

---

## 3.2 Inventor API — GeneralDimensions

**Documentación:** https://help.autodesk.com/cloudhelp/2025/ENU/Inventor-API/files/GeneralDimensions.htm

Información relevante:

- dimensiones;
- recuperación;
- acceso a dimensiones del dibujo.

Prioridad: MÁXIMA.

---

## 3.3 Inventor API — GeneralDimension

**Documentación:** https://help.autodesk.com/cloudhelp/2023/ENU/Inventor-API/files/GeneralDimension.htm

Investigar propiedades relacionadas con:

- valor;
- precisión;
- tolerancias;
- estilo;
- texto;
- origen de la dimensión.

Prioridad: MÁXIMA.

---

## 3.4 Autodesk Platform Services

**Web:** https://aps.autodesk.com/

**Automation API:** https://aps.autodesk.com/developer/overview/automation-api

Interés:

- automatización CAD;
- procesamiento automatizado;
- integración futura;
- posibilidad de ejecutar automatizaciones sobre archivos Autodesk.

Prioridad: MEDIA para el MVP, ALTA para escalabilidad futura.

---

# 4. Otros CAD para futuros adaptadores

## 4.1 SolidWorks

**Web:** https://www.solidworks.com/

Buscar:

```text
SOLIDWORKS API
SOLIDWORKS API Help
SOLIDWORKS Document Manager API
```

Objetivo futuro:

```text
SolidWorksAdapter
```

---

## 4.2 PTC Creo

**Web:** https://www.ptc.com/en/products/creo

Investigar:

- Creo Toolkit;
- APIs;
- automatización;
- acceso a dibujos.

Prioridad futura.

---

## 4.3 Siemens NX

**Web:** https://www.sw.siemens.com/en-US/digital-transformation/cloud-solutions/siemens-xcelerator/

Investigar:

- NX Open;
- automatización;
- acceso a datos de dibujo.

Prioridad futura.

---

# 5. Formatos CAD y estándares

## STEP

Estudiar:

```text
ISO 10303
STEP
AP203
AP214
AP242
```

Utilidad:

- representación CAD neutral;
- intercambio entre sistemas;
- posible capa común para geometría.

---

## DXF

Útil para:

- geometría 2D;
- intercambio;
- análisis de planos.

Referencia principal:

**Autodesk DXF Reference**

https://help.autodesk.com/view/OARX/2025/ENU/

---

## PDF

Útil para:

- visión;
- análisis visual;
- OCR;
- comparación final.

No es suficiente por sí solo para recuperar la semántica 3D↔2D.

---

# 6. Machine Learning

## PyTorch

**Web:** https://pytorch.org/

Utilidad:

- entrenamiento;
- redes neuronales;
- modelos experimentales;
- GPU.

Prioridad: ALTA.

---

## scikit-learn

**Web:** https://scikit-learn.org/

Ideal para:

- baseline;
- clasificación;
- regresión;
- clustering;
- evaluación.

Prioridad: MÁXIMA para la primera fase.

---

## XGBoost

**Web:** https://xgboost.readthedocs.io/

Interesante para modelos tabulares de features geométricas.

Prioridad: MEDIA-ALTA.

---

## LightGBM

**Web:** https://lightgbm.readthedocs.io/

Alternativa para datos tabulares y experimentos rápidos.

Prioridad: MEDIA.

---

# 7. Graph Machine Learning

Si la representación geométrica evoluciona hacia grafos:

## PyTorch Geometric

**Web:** https://pytorch-geometric.readthedocs.io/

Útil para:

- graph neural networks;
- faces/edges/features como nodos;
- relaciones geométricas.

Prioridad: FUTURA.

---

# 8. Procesamiento de datos

## NumPy

https://numpy.org/

Operaciones numéricas.

---

## pandas

https://pandas.pydata.org/

Análisis exploratorio.

---

## Apache Arrow / Parquet

https://arrow.apache.org/

Recomendado para datasets grandes.

Ventajas:

- rápido;
- columnar;
- eficiente en almacenamiento;
- adecuado para servidores.

---

# 9. Visualización

## Matplotlib

https://matplotlib.org/

Para:

- métricas;
- experimentos;
- análisis.

---

## Plotly

https://plotly.com/

Para:

- dashboards;
- exploración interactiva;
- análisis de estilos empresariales.

---

# 10. Gestión de experimentos

## MLflow

https://mlflow.org/

Útil para:

- experiment tracking;
- modelos;
- métricas;
- versiones.

Puede desplegarse localmente en los servidores universitarios.

Prioridad: MEDIA-ALTA.

---

# 11. Control de versiones

## Git

https://git-scm.com/

Obligatorio para:

- código;
- configuración;
- documentación;
- experimentos.

---

## GitHub

https://github.com/

Utilidad:

- repositorio;
- issues;
- documentación;
- control de versiones.

No subir datasets que no tengan licencia compatible.

---

# 12. Entorno Python

## Python

https://www.python.org/

Versión recomendada:

- utilizar una versión estable soportada por las librerías elegidas;
- fijar la versión en el proyecto.

Crear:

```text
requirements.txt
```

o utilizar:

```text
pyproject.toml
```

---

# 13. Entorno .NET / C#

Para Inventor:

- .NET;
- C#;
- Autodesk Inventor Interop;
- Visual Studio.

La parte CAD puede mantenerse separada de Python:

```text
Python
  ↓
DrawingIntent JSON
  ↓
C#
  ↓
Inventor API
```

Esto evita acoplar ML con COM.

---

# 14. Almacenamiento recomendado

## Desarrollo

```text
Git
+
SQLite
+
Parquet
```

## Servidor

```text
PostgreSQL
+
Parquet
+
filesystem/object storage
```

Una estructura posible:

```text
/storage
├── raw
├── processed
├── models
├── experiments
└── exports
```

---

# 15. Organización de servidores universitarios

Preguntar al responsable de sistemas por:

```text
CPU
RAM
GPU
VRAM
storage
operating system
Docker
CUDA
Python
network
job scheduler
```

Si existe un scheduler:

- Slurm;
- PBS;
- Kubernetes;
- otro;

utilizarlo para los entrenamientos nocturnos.

---

# 16. Arquitectura física recomendada

```text
               UNIVERSITY SERVER
                       │
       ┌───────────────┼────────────────┐
       │               │                │
       ▼               ▼                ▼
    DATA         TRAINING          EXPERIMENTS
   PROCESSING      GPU/CPU             │
       │               │               │
       └───────────────┼───────────────┘
                       ▼
                MODEL REGISTRY
                       │
                       ▼
                RESULT DATABASE
```

---

# 17. Carpeta local recomendada

```text
D:\TFG_DrawingAI\
│
├── project\
├── dataset\
├── models\
├── experiments\
├── docs\
├── scripts\
├── notebooks\
└── exports\
```

En Linux:

```text
/home/<user>/drawing-ai/
```

En servidor:

```text
/data/drawing-ai/
```

---

# 18. Datos de una empresa

Cuando se trabaje con una empresa real:

```text
company/
├── raw/
├── processed/
├── anonymized/
├── style/
└── evaluation/
```

Separar siempre:

```text
raw company data
```

de:

```text
derived ML data
```

Y documentar:

- autorización;
- licencia;
- finalidad;
- acceso;
- retención;
- anonimización.

---

# 19. Datos que debe producir el extractor

## Modelo 3D

```text
geometry.json
features.json
model_dimensions.json
metadata.json
```

## Plano

```text
views.json
dimensions.json
annotations.json
layout.json
tolerances.json
metadata.json
```

## Relación 3D↔2D

```text
dimension_feature_links.json
```

Este archivo es especialmente importante.

---

# 20. Fuentes adicionales que investigar

Buscar datasets académicos relacionados con:

```text
CAD datasets
mechanical CAD dataset
engineering drawing dataset
manufacturing feature dataset
CAD sketch dataset
engineering drawing OCR dataset
technical drawing dataset
```

Priorizar datasets con:

1. licencia clara;
2. modelo 3D;
3. plano 2D;
4. metadatos;
5. posibilidad de uso académico.

---

# 21. Fuentes de estándares de dibujo

Investigar:

- ISO 128 — technical drawings;
- ISO 129 — dimensioning;
- ISO 2768 — general tolerances;
- ISO 1101 — geometrical tolerancing;
- ISO 5455 — scales;
- ISO 5457 — sheet sizes/layout;
- ISO 7200 — title blocks;
- ASME Y14 series cuando se quiera estudiar el estándar estadounidense.

Las normas oficiales pueden requerir compra o acceso institucional.

No copiar contenido protegido dentro del dataset.

---

# 22. Biblioteca de referencia recomendada

Crear:

```text
reference_library/
├── standards/
├── papers/
├── cad_examples/
├── drawing_examples/
├── api_docs/
└── company_examples/
```

Cada recurso debe tener:

```text
source
license
date
format
origin
usage_rights
notes
```

---

# 23. Prioridad de adquisición

## Nivel 1 — imprescindible

- Inventor.
- API Inventor.
- 20–50 ejemplos iniciales.
- Python.
- C#.
- Git.
- servidor universitario.
- scikit-learn.
- PyTorch.

## Nivel 2 — importante

- 3D ContentCentral.
- TraceParts.
- GrabCAD.
- datasets académicos.
- STEP.
- Parquet.
- MLflow.

## Nivel 3 — expansión

- SolidWorks API.
- Creo API.
- NX Open.
- Graph Neural Networks.
- APS Automation.

---

# 24. Primera búsqueda de recursos

Orden recomendado:

```text
1. Google Scholar
2. IEEE
3. ACM
4. ScienceDirect
5. datasets académicos
6. 3D ContentCentral
7. TraceParts
8. GrabCAD
9. 3Dfindit
10. APIs CAD
```

No comenzar con scraping masivo.

Primero comprobar:

```text
¿Tiene modelo 3D?
¿Tiene plano?
¿Existe relación 3D↔2D?
¿La licencia permite uso académico?
¿La descarga está permitida?
¿Se puede almacenar?
¿Se puede redistribuir?
```

---

# 25. Checklist para cada fuente

```text
[ ] Fuente identificada
[ ] URL oficial
[ ] Tipo de contenido
[ ] API disponible
[ ] Términos de uso revisados
[ ] Licencia identificada
[ ] Uso académico permitido
[ ] Descarga permitida
[ ] Almacenamiento permitido
[ ] Redistribución permitida
[ ] Datos 3D disponibles
[ ] Datos 2D disponibles
[ ] Relación 3D↔2D disponible
[ ] Metadatos disponibles
```

---

# 26. Estructura final de recursos

```text
PROJECT RESOURCES

DATA
├── 3D ContentCentral
├── TraceParts
├── GrabCAD
├── 3Dfindit
└── Academic datasets

CAD APIs
├── Autodesk Inventor API
├── Autodesk APS
├── SolidWorks API
├── Creo API
└── NX Open

RESEARCH
├── Google Scholar
├── IEEE
├── ACM
├── ScienceDirect
├── Springer
└── arXiv

ML
├── Python
├── NumPy
├── pandas
├── scikit-learn
├── PyTorch
├── XGBoost
└── PyTorch Geometric

EXPERIMENTS
├── Git
├── GitHub
├── MLflow
└── University servers

STANDARDS
├── ISO 128
├── ISO 129
├── ISO 2768
├── ISO 1101
├── ISO 5455
├── ISO 5457
└── ISO 7200
```

---

# 27. Acción inmediata

Antes de descargar grandes cantidades de datos:

1. Contactar con el tutor.
2. Confirmar disponibilidad y características de los servidores.
3. Confirmar si la universidad dispone de acceso a normas ISO.
4. Confirmar licencias educativas de Inventor y otros CAD.
5. Seleccionar 3–5 fuentes de datos.
6. Descargar manualmente un pequeño conjunto permitido.
7. Diseñar el esquema universal.
8. Crear el extractor Inventor.
9. Construir el primer dataset.
10. Solo después automatizar la adquisición/procesamiento.

**Principio:** primero demostrar que un ejemplo completo puede recorrer `3D → dataset → IA → Drawing Intent → Inventor → plano`. Después escalar el volumen de datos.
