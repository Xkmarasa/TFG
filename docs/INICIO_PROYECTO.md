# Inicio del proyecto — TFG IA para planos de fabricación

> **Punto de entrada.** Resume las decisiones tomadas antes de empezar (2026-09-26/28). El detalle
> está en [PLAN_ACCION_TFG_IA_PLANOS_FABRICACION.md](PLAN_ACCION_TFG_IA_PLANOS_FABRICACION.md) y
> [RECURSOS_Y_UBICACIONES_TFG_IA_PLANOS.md](RECURSOS_Y_UBICACIONES_TFG_IA_PLANOS.md).

---

## 1. Restricciones fijas

| Restricción | Detalle |
|---|---|
| **Coste cero** | Nada de pago. Licencia educativa de Autodesk, software libre, recursos de la universidad y fuentes gratuitas. |
| **Alcance MVP** | Planos de fabricación de **piezas mecanizadas individuales** de maquinaria industrial. Sin grandes ensamblajes, chapa, soldadura ni GD&T completo. |
| **Datos de empresa** | **Prohibido** usar los planos de la empresa del proyecto previo ni ningún dato derivado de ellos. |
| **Licencia de Inventor** | La educativa solo permite **uso no comercial**. |

---

## 2. Qué piezas buscar (dataset)

**Prioridad 1**

- Ejes y árboles.
- Bridas, casquillos, poleas, discos y tapas.

**Prioridad 2**

- Placas base y de montaje.
- Soportes y escuadras mecanizadas.

**Prioridad 3**

- Bloques guía y utillaje.
- Carcasas mecanizadas.

Distribución inicial (20–50 piezas): ~40 % de revolución, ~40 % placas prismáticas, ~20 % soportes.

**Evitar:**

- componentes comerciales normalizados (tornillos, rodamientos, motores), que son la mayor parte de TraceParts y 3Dfindit;
- soldadura, fundición compleja y chapa;
- modelos de hobby o impresión 3D;
- ensamblajes completos.

**Criterios por archivo:**

1. IPT + IDW nativos (si no, STEP + PDF/DXF);
2. modelo paramétrico con árbol de operaciones;
3. una pieza por plano, métrica e ISO;
4. con tolerancias reales;
5. licencia académica comprobada.

**Fuentes, por orden:**

1. **Inventor Sample Files** (Autodesk Support, zip de 2022 ~480 MB con `.idw`, sin login). El zip "Punchtool" no sirve.
2. **Piezas modeladas y acotadas por ti.** Dan la relación 3D↔2D controlada.
3. **GrabCAD**, filtrando por *Software = Autodesk Inventor*. Búsquedas: `shaft drawing`, `flange idw`, `machined part drawing`, `mounting plate`, `bearing housing drawing`.
4. **3D ContentCentral** (contenido subido por usuarios).
5. **Trabajos de alumnos** (Dibujo Técnico / Oficina Técnica), con autorización.
6. **Datasets académicos** ABC, Fusion 360 Gallery, DeepCAD y MFCAD++. Solo geometría 3D: sirven para features, no para aprender a acotar.

---

## 3. Recursos gratuitos

| Necesidad | Solución |
|---|---|
| Inventor + API | Licencia educativa Autodesk (1 año, renovable) |
| C# | Visual Studio Community |
| ML | Python, scikit-learn, XGBoost, PyTorch, pandas, Parquet, MLflow |
| Cálculo pesado | Servidores de la universidad; Colab o Kaggle gratis |
| Normas ISO | Biblioteca de la universidad (UNE/AENOR) o libros de dibujo técnico. **No comprarlas.** |
| Papers | Acceso institucional + arXiv + Google Scholar |
| Repositorio | GitHub (privado gratis) |

**Excluido por coste:** APS Design Automation, normas ASME y licencias de SolidWorks, Creo o NX (salvo que la universidad ya las tenga). Alternativa gratuita para un segundo adaptador: **FreeCAD**.

---

## 4. Reutilización de 3DDescomposer (repo privado propio)

**Se reutiliza SOLO** el código C# y las conclusiones de sus `.md`. Mapa completo en el §4 bis del plan.

**Qué se aprovecha:**

- `SnapshotReader` / `SheetSnapshot`: extracción del plano.
- `--decisiones` / `DraftingDecisionSet`: dataset de decisiones.
- `InventorFeatureReader` → `Body3D` + `Core/Features/*`: features 3D.
- `PartFamilyClassifier`: familias de pieza.
- `AlignmentMatcher` / `AlignmentProbe`: enlace cota↔modelo.
- `DimensionLayoutOptimizer`, `PartDrawingBuilder`, `DrawingQualityAnalyzer`: adaptador, layout y QA.
- `InventorJobRunner`: lotes.
- `INVENTOR_BUGS.md`: leer antes de escribir código COM.

**Qué NO se usa:**

- `227_idw`, `referencia/` y la norma UNE en PDF;
- `*.decisions.json`, `calibracion-*.csv`, `politicas*.json`, `recetas-vistas-pke.json`, `conocimiento.csv` y `fichas-modelo.json`;
- las constantes calibradas con esos planos (se recalibran).

**Conclusiones previas**, a volver a medir con el dataset propio:

- Riesgo principal (R6): en planos hechos a mano, `DrawingCurve.ModelGeometry` resolvió el **0 %** (72 % en planos generados). La relación cota↔modelo 3D no sale gratis.
- El delineante acota 5–9 cotas por vista. El problema de *dimension necessity* está muy desbalanceado: evaluar con PR-AUC y F1.
- Las vistas proyectadas no dan orientación canónica: normalizar con `ViewOrientationVocabulary`.
- Las reglas "profesionales" escritas a mano no separan humano de motor.

**Estilo de empresa sin datos de empresa:** una empresa colaboradora nueva con autorización, o **estilos simulados** (acotar tus piezas con dos convenciones documentadas).

---

## 5. Equipo

i5-1334U · 16 GB RAM · Iris Xe (sin CUDA) · SSD con ~149 GB libres.

| Tarea | Dónde |
|---|---|
| Todo el MVP (Inventor, extracción, dataset, scikit-learn / XGBoost) | Portátil |
| Redes neuronales o búsquedas grandes | Universidad o Colab gratis |

**Arquitectura distribuida** (detalle en el §22 del plan): Inventor solo existe en el portátil.

- **Portátil:** todo lo que necesita Inventor, es decir, extracción, generación de planos y QA.
- **Servidor de la universidad:** solo Python, es decir, procesado, entrenamiento y experimentos.
- **Entre los dos:** ficheros sincronizados (crudo JSON → servidor; `DrawingIntent` JSON → portátil).
- **Extraer una vez, en crudo y con todo lo que dé la API**, para no tener que volver a abrir Inventor cuando cambie la representación.

**Reglas:**

- no ejecutar Inventor y entrenamientos a la vez;
- `MaxInventorWorkingSetBytes` ≈ 5–6 GB;
- `--restart-every 20–30`;
- lotes por la noche, enchufado y en modo de máximo rendimiento.

---

## 6. Por dónde empezar

### Semana 0 — Preparación

1. Instalar Inventor (licencia educativa), Visual Studio Community, Python y Git.
2. Crear el repositorio del TFG con la estructura del §27 del plan e incorporar **solo el código** de 3DDescomposer.
3. Reunión con el tutor:
   - servidores y GPU;
   - acceso a normas UNE/ISO;
   - trabajos de alumnos con IPT + IDW;
   - visto bueno al alcance (piezas de revolución + prismáticas);
   - si le parecen bien los estilos simulados para la Fase 8.
4. Descargar los *Inventor Sample Files*.

### Semanas 1–2 — Prueba técnica (experimento R6)

1. Modelar un **eje** y acotarlo a mano en Inventor 2027.
2. Ejecutar la sonda `--align-a0` de 3DDescomposer sobre ese plano. ¿Sigue dando 0 % de `ModelGeometry` con un plano propio y actual?
3. Ejecutar `--decisiones` y el lector de features sobre el mismo par IPT + IDW.
4. Escribir el **exportador JSON** (`SheetSnapshot` + `Body3D` + decisiones → esquema universal v0).
5. Resultado: saber qué relación 3D↔2D se puede extraer y elegir la estrategia (N1 construcción / N2 intent / N3 proximidad).

### En paralelo

- Estado del arte ligero: 10–15 papers clave, anotando representación, dataset y métrica de cada uno.

### Semanas 3–4 — De 1 a 20 piezas

1. Congelar el esquema v0.
2. Reunir 20 piezas: Sample Files + piezas propias.
3. Extraer el **dataset v0** en Parquet.
4. Baseline de reglas (motores de 3DDescomposer) y medir recall / precision frente a las cotas reales.

### Mes 2 en adelante

Primer modelo ML (*dimension necessity*) frente al baseline y continuar con las fases del plan.

### Qué no hacer al principio

- descargar datos masivamente antes de tener el extractor;
- diseñar el esquema "perfecto" sin datos;
- escribir el estado del arte completo antes de programar;
- montar MLflow, Docker o servidores antes del mes 2–3.
