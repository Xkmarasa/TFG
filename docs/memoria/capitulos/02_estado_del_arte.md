# Estado del arte

Este capítulo recoge una **primera iteración** de la revisión bibliográfica, hecha con búsqueda web y con cada referencia comprobada en su fuente. El detalle está en `docs/estado_del_arte.md` y `docs/referencias.bib`.

[PENDIENTE: búsqueda sistemática desde la red de la UPV (Scopus, IEEE Xplore, ScienceDirect) con protocolo registrado: bases, fechas, cadenas de búsqueda y criterios de inclusión. Completar los datos marcados como «verificar» en referencias.bib.]

## Normativa de dibujo técnico

En España, AENOR publica como normas UNE las normas internacionales (ISO) y europeas (EN) de dibujo técnico. Las que afectan a este trabajo son:

| Norma | Tema |
|---|---|
| UNE-EN ISO 128 (serie) | Principios de representación: vistas, cortes, líneas |
| UNE-EN ISO 129-1 | Indicación de cotas y tolerancias |
| UNE-EN ISO 286-1 | Sistema ISO de ajustes |
| UNE-EN ISO 1302 | Indicación del estado superficial |
| UNE-EN 22768-1 (ISO 2768-1) | Tolerancias generales |
| UNE-EN ISO 5455 | Escalas |
| UNE-EN ISO 5457 | Formatos y marco |
| UNE-EN ISO 7200 | Cuadro de rotulación |
| UNE-EN ISO 6410-1 | Representación de roscas |
| DIN 6885-1 y DIN 471 | Tablas de chavetas y de ranuras para anillos elásticos |

El texto completo está disponible gratuitamente para los estudiantes de la UPV en la plataforma **AENORmás** de la Biblioteca.

Las normas establecen qué es correcto, pero no determinan un único plano correcto: dejan margen para la elección de vistas, referencias y posiciones. Ese margen es el que ocupa la experiencia del delineante.

## Automatización del dibujo en sistemas CAD comerciales

Los sistemas CAD paramétricos, como Autodesk Inventor, ofrecen proyección automática de vistas, cortes y recuperación de las cotas del modelo (*Retrieve Dimensions*), además de una API de automatización. En Inventor, esa API se basa en COM y está documentada en su SDK. Con ella se pueden crear vistas, cotas y anotaciones mediante programación.

Esas herramientas automatizan la **ejecución**, pero no la **decisión**: qué cotas son necesarias, desde qué referencia se acotan y dónde se colocan.

**Herramientas comerciales (revisión del 2026-10-07).** Desde 2025 los fabricantes de CAD y varias empresas emergentes ofrecen generación automática de planos. Las cifras que siguen son **afirmaciones de los propios fabricantes**, sin metodología publicada ni verificación independiente.

| Producto | Qué hace | ¿Aprende el estilo de la empresa? |
|---|---|---|
| SOLIDWORKS 2026, *AutoGenerate Drawing* (beta) | Vistas, cortes, cotas, llamadas de taladro y GD&T básico; se presenta como punto de partida que requiere ajustes | No consta |
| Siemens Solid Edge 2026 | Plano automático de componentes; dicen automatizar el 70–80 % | No consta |
| Autodesk Fusion, *Automated Drawings* | Plantillas, heurísticas e IA (hoy, para excluir la tornillería); anuncian un modelo para colocar las cotas | No consta |
| Autodesk Inventor 2027 | No se ha encontrado generación nativa; la cubren complementos de terceros | — |
| DraftAid (empresa emergente) | Complemento para Inventor y SOLIDWORKS; aprendizaje automático en la nube, planos de pieza; dicen alcanzar el 80–90 % tras entrenar con los planos de la empresa | Sí, a partir de sus modelos y planos y de cada corrección |
| Hanomi (empresa emergente) | Planos de pieza y de conjunto con aprobación humana obligatoria; señala lo ambiguo | Sí, como reglas explícitas aprendidas de 20–50 planos por familia |

Generar el plano ya no es lo que diferencia a una herramienta: los CAD lo incorporan de serie, y aprender el estilo de la empresa ya se ofrece comercialmente. Ninguna de estas herramientas publica cómo justifica cada cota ni métricas independientes de la calidad del plano. Ese es el hueco que aborda este trabajo. El análisis completo, con todas las fuentes, está en `docs/HERRAMIENTAS_COMERCIALES_2026.md`.

**Revisión automática de planos (revisión del 2026-10-09).** También hay herramientas que revisan planos ya hechos. De nuevo, son afirmaciones de los fabricantes y ninguno publica tasas de detección ni de falsas alarmas:

- NexCAD AI Checker (octubre de 2025), para Inventor y SOLIDWORKS, busca cotas que faltan, tolerancias incoherentes e incumplimientos de normas, y aprende de las correcciones de cada empresa;
- CoLab AutoReview (julio de 2025) revisa planos y modelos desde el PLM, con las guías que sube la empresa;
- SOLIDWORKS Design Checker comprueba reglas fijas de formato (plantilla, capas, cajetín, fuentes, unidades), pero no documenta ninguna comprobación de cotas que falten.

El revisor de este trabajo (capítulo 5) se evalúa con defectos inyectados en planos propios, de modo que su detección y sus falsas alarmas se pueden medir y reproducir.

## Trabajo previo del autor: 3DDescomposer

3DDescomposer es un proyecto previo y privado del autor: un motor de generación automática de planos para Inventor escrito en C# (.NET 8, unas 61.000 líneas). Incluye:

- un lector de hojas que convierte el plano en un modelo inmutable independiente de COM;
- reconocimiento de características 3D (taladros, patrones, chaflanes, cajeras, tramos de eje);
- un extractor de decisiones de acotación;
- un optimizador de colocación de cotas basado en una función de coste;
- un analizador de calidad del plano.

Sus conclusiones medidas, citadas aquí como hipótesis de partida y no como datos del TFG, son:

1. El **enlace cota → geometría 3D no se puede recuperar** de planos hechos a mano: la geometría de modelo asociada a la curva del plano devolvía resultados en el 0 % de los casos. Es el riesgo R6 del plan.
2. Un delineante pone de media **5–9 cotas por vista**, frente a los cientos de aristas del modelo. Decidir si una cota es necesaria es un problema de clasificación muy desbalanceado.
3. El 65 % de las vistas ortogonales de los planos humanos **no se identifican como canónicas** mediante la API y deben normalizarse.
4. Las **reglas «profesionales» escritas a mano no separan** los planos humanos de los generados. Esto apoya la hipótesis de aprender el estilo a partir de datos.

**Decisión de reutilización:** del proyecto previo se reutilizan **únicamente el código y las conclusiones propias**. **No** se usa ningún plano, modelo ni dato derivado de la empresa para la que se desarrolló, así que el dataset del TFG se construye desde cero.

## Acotación automática a partir del modelo 3D

La acotación automática desde el modelo 3D se investiga desde hace al menos dos décadas, **siempre con reglas**:

- **Chen, Feng y Lu (2001)** extraen las características del modelo B-rep y, mediante razonamiento, identifican la redundancia, eligen el esquema de acotación, asignan cada cota a una vista y la colocan. Es el antecedente más directo de la arquitectura de este trabajo (intención → vista → colocación), pero sus reglas las escribe el autor.
- **Li y Yang (2020)** relacionan características 3D y elementos 2D mediante «cadenas de curvas».
- **Kakoulis y Siozos (2017)** se centran en colocar las cotas de un dibujo 2D sin redundancias dentro de un CAD comercial.

Ninguno de ellos aprende de planos reales cómo acota una persona u organización, ni evalúa sus resultados frente a planos profesionales con una métrica reproducible.

## Colocación de textos como optimización

Colocar las cotas sin solapes es un caso del problema de colocación de etiquetas. Christensen, Marks y Shieber (1995) compararon empíricamente varios algoritmos (búsqueda local, recocido simulado…) con funciones de coste. El optimizador reutilizado en este trabajo pertenece a esa familia. La aportación aquí es **medir la colocación en el CAD real**, porque la predicción geométrica no basta (capítulo 6).

## Aprendizaje automático sobre modelos CAD

Existen conjuntos de datos muy grandes de **modelos** 3D:

- **ABC** (Koch et al., 2019): un millón de modelos.
- **Fusion 360 Gallery** (Willis et al., 2021): secuencias de diseño humanas.

También hay redes que trabajan directamente sobre el B-rep (BRepNet, Lambourne et al., 2021; UV-Net, Jayaraman et al., 2021) y modelos generativos de secuencias CAD (DeepCAD, Wu et al., 2021). Heidari e Iosifidis (2024) recogen el panorama.

**Ninguno de esos conjuntos incluye planos acotados ni el enlace cota ↔ característica**, que es precisamente lo que genera el dataset sintético de este trabajo. Los codificadores de B-rep son candidatos para representar la pieza en los futuros modelos de necesidad de cota y de selección de vista.

## Comprensión de planos

La investigación reciente con aprendizaje automático va casi toda en sentido **2D → 3D**:

- leer planos: eDOCr (Villena Toro et al., 2023) reconoce cotas y tolerancias;
- reconstruir el modelo a partir de dibujos: Drawing2CAD (2025), Text2CAD con dibujos técnicos (2024), Ortho2CAD (2026).

El sentido inverso, **decidir y colocar la acotación** de un plano de fabricación a partir del 3D, está mucho menos tratado con aprendizaje. Herramientas como eDOCr podrían servir para incorporar al banco de referencia planos disponibles solo en PDF.

## Crítica al estado del arte y propuesta

1. Los trabajos de acotación automática son de **reglas** y no aprenden el estilo. Los de aprendizaje automático sobre CAD **no tienen datos de acotación**. Los de planos van del **2D al 3D**.
2. Falta un dato básico: **el enlace entre cada cota y la característica 3D que define**. Los planos históricos no lo conservan (riesgo R6) y los conjuntos públicos no lo incluyen.
3. Falta una **evaluación reproducible** de la calidad de un plano frente a la norma y frente a planos profesionales.
4. Las herramientas comerciales de 2026 ya generan planos y algunas aprenden el estilo de la empresa, pero **no justifican cada cota** ni publican cómo miden la calidad.

**Propuesta de este trabajo:**

- datos sintéticos con el enlace garantizado por construcción y autovalidados;
- arquitectura que separa intención, vista y colocación, con el nivel de cada decisión (restricción, heurística o estilo);
- validación en tres niveles con métricas separadas;
- justificación trazable de cada cota (regla, norma y nivel de decisión);
- medición en el CAD real.
