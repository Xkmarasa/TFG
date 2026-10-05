# Estado del arte

[PENDIENTE: revisión bibliográfica sistemática. Temas: generación automática de planos mecánicos, acotación automática, reconocimiento de características CAD (*feature recognition*), comprensión de planos de ingeniería mediante visión por computador, extracción de cotas, generación de *layouts*, aprendizaje sobre grafos geométricos, aprendizaje por demostración y adaptación con pocos ejemplos. Fuentes previstas: IEEE Xplore, ACM Digital Library, ScienceDirect, SpringerLink, arXiv y Google Scholar, todas accesibles desde la red de la UPV. Resultado esperado: `docs/estado_del_arte.md`, `referencias.bib` y un análisis de huecos: ¿qué problema no está resuelto y qué aporta este trabajo?]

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

[PENDIENTE: revisar el estado de las funciones de dibujo automático de otros sistemas CAD y de herramientas comerciales de terceros.]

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

## Crítica al estado del arte y propuesta

[PENDIENTE: completar tras la revisión bibliográfica.]

Hipótesis de trabajo, a contrastar con esa revisión:

- los trabajos que aprenden a acotar necesitan pares cota↔característica, que rara vez están disponibles;
- la calidad de un plano suele evaluarse de forma subjetiva o con una sola métrica.

La propuesta de este trabajo aborda ambos puntos:

- **datos sintéticos con enlace garantizado por construcción**;
- **validación en tres niveles con métricas separadas**.
