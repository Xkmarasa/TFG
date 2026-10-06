# Estado del arte (primera iteración, 2026-10-06)

Revisión inicial hecha con búsqueda web. Cada referencia se ha comprobado en al menos una fuente bibliográfica (editorial, arXiv, CVF Open Access, Semantic Scholar o ResearchGate). Las marcadas **[verificar]** tienen algún dato pendiente de confirmar en la fuente original. Las entradas BibTeX están en `docs/referencias.bib`.

**Pendiente:** ampliar con una búsqueda sistemática desde la red de la UPV (Scopus, IEEE Xplore, ScienceDirect) con cadenas como `("automatic dimensioning" OR "automated dimensioning") AND ("engineering drawing" OR "technical drawing")`, y registrar el protocolo (bases, fechas, cadenas, criterios de inclusión) en este documento.

## 1. Acotación automática a partir del modelo 3D

| Trabajo | Enfoque | Relación con este TFG |
|---|---|---|
| Chen, Feng y Lu (2001), *Computer-Aided Design* 33(13) | Extracción de características del B-rep y razonamiento basado en reglas. Abarca redundancia, esquema de acotación, asignación de cotas a vistas y colocación | Es el antecedente directo de la arquitectura de este TFG (intención → vista → colocación). **Las reglas las escribe el autor, no se aprenden** |
| Kakoulis y Siozos (2017), AMRE 2017 | Colocación rápida de cotas en dibujos 2D, integrada en un CAD comercial; respeta normas básicas y evita redundancias | Solo resuelve la colocación; no decide qué acotar a partir del 3D |
| Kakoulis et al. (2023), *Int. J. of Modern Manufacturing Technologies* 15(3) **[verificar autores]** | Sistema de acotación automática de dibujos mecánicos | Línea continuista del anterior |
| Li y Yang (2020), *Computers, Materials & Continua* 65(1) | «Cadenas de curvas» que relacionan características 3D y elementos 2D para acotar | Comparte con este TFG el enlace explícito característica 3D ↔ elemento del plano |

**Conclusión del bloque:** la acotación automática desde el 3D existe desde hace dos décadas, **siempre basada en reglas**. Ninguno de estos trabajos aprende de planos reales cómo acota una persona u organización, y ninguno evalúa sus resultados frente a planos profesionales con una métrica reproducible.

## 2. Colocación de etiquetas (*label placement*)

| Trabajo | Aporte |
|---|---|
| Christensen, Marks y Shieber (1995), *ACM Transactions on Graphics* 14(3) | Estudio empírico de algoritmos de colocación de etiquetas puntuales: búsqueda local, recocido simulado, etc. Base teórica de la colocación de textos como optimización con función de coste |

El optimizador reutilizado (`DimensionLayoutOptimizer`) pertenece a esta familia: descenso coordinado con función de coste y reinicios. **Aportación de este TFG en este punto:** medir con las cajas y líneas reales del CAD (guardia y reparación), porque la predicción geométrica sola no basta (capítulo 6).

## 3. Aprendizaje automático sobre modelos CAD

| Trabajo | Aporte |
|---|---|
| Koch et al. (2019), ABC, CVPR | Un millón de modelos CAD con curvas y superficies paramétricas, para aprendizaje geométrico |
| Willis et al. (2021), Fusion 360 Gallery, *ACM TOG* (SIGGRAPH) | 8.625 secuencias de diseño humanas (boceto y extrusión) y un entorno de construcción programática |
| Lambourne et al. (2021), BRepNet, CVPR | Red que opera directamente sobre el B-rep (paso de mensajes topológico) y conjunto de segmentación por operación de modelado |
| Jayaraman et al. (2021), UV-Net, CVPR | Representación del B-rep por rejillas UV más grafo de adyacencia |
| Wu, Xiao y Zheng (2021), DeepCAD, ICCV | Modelo generativo de secuencias de operaciones CAD |
| Heidari e Iosifidis (2024), revisión, arXiv 2402.17695 | Panorama del aprendizaje geométrico para CAD, con conjuntos de datos y retos |

**Conclusión del bloque:** hay conjuntos de datos muy grandes de **modelos** 3D, pero **ninguno incluye planos acotados ni el enlace cota ↔ característica**. Es justo el dato que este TFG genera por construcción con el generador sintético (3.145 cotas enlazadas). Los codificadores de B-rep (BRepNet, UV-Net) son candidatos naturales para representar la pieza en los modelos de necesidad de cota y de selección de vista.

## 4. Comprensión de planos (del 2D a la información)

| Trabajo | Aporte |
|---|---|
| Villena Toro, Wiberg y Tarkian (2023), eDOCr, *Frontiers in Manufacturing Technology* 3 | Reconocimiento óptico de texto en planos de ingeniería (cotas, tolerancias), para el control de calidad |
| Drawing2CAD (2025), arXiv 2508.18733 | Generación de secuencias de operaciones CAD a partir de dibujos vectoriales |
| Text2CAD a través de dibujos técnicos (2024), arXiv 2411.06206 | Generación de CAD 3D usando dibujos técnicos como paso intermedio |
| Ortho2CAD (2026), arXiv 2607.08891 | Modelos de visión y lenguaje para generar CAD 3D desde vistas ortográficas; conjunto de más de 150.000 dibujos |

**Conclusión del bloque:** la investigación reciente va casi toda en sentido **2D → 3D** (leer o reconstruir). El sentido **3D → 2D**, decidir y colocar la acotación de un plano de fabricación, está mucho menos tratado con aprendizaje automático. Además, la extracción de planos tipo eDOCr podría servir en este TFG para convertir planos de referencia en PDF al formato del banco de referencia.

## 5. Análisis de huecos: qué aporta este TFG

1. **Datos con enlace cota ↔ característica**, generados por construcción y autovalidados. Los conjuntos públicos no lo incluyen y los planos históricos no lo conservan (riesgo R6).
2. **Separar intención, vista y colocación**, con el nivel de cada decisión (restricción, heurística o estilo). Así queda delimitado qué se puede aprender de datos sintéticos y qué exige referencias.
3. **Evaluación reproducible en tres niveles** (normativo, comparativo por decisiones y humano), en lugar de una nota subjetiva. Incluye validar los propios validadores (falsos positivos documentados).
4. **Medición fiel en el CAD real** (guardia, reparación, caja exacta del texto). Ninguno de los trabajos revisados la aborda explícitamente.

**Límite reconocido:** la parte de aprendizaje del estilo (CompanyStyle) depende de conseguir planos de referencia GOLD, igual que en el plan.
