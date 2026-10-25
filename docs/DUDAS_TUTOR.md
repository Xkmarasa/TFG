# Dudas para consultar con el tutor

TFG «IA para la automatización inteligente de planos de fabricación» · Grado en Ingeniería Informática (UPV) · Preparado el 2026-10-06 · actualizado el 2026-10-25 (E-118)

Este documento reúne las decisiones que no conviene tomar sin el tutor. Cada duda lleva el contexto, una propuesta del autor y lo que depende de la respuesta. Las marcadas como **prioridad alta** bloquean trabajo; las demás pueden esperar.

## Estado en una página

- **Generador de planos (Inventor 2027):** 240 piezas sintéticas de 5 familias (placas, ejes, bridas, casquillos, escuadras), cada una con su modelo, su plano acotado y las decisiones de acotación justificadas.
- **Calidad de los planos:** con las mismas piezas, la puntuación media pasa de 91,7 (v0.9) a 99,5 (v1.0). Mejoran 163 planos, 77 quedan igual y ninguno empeora. Los planos con algún número sobre líneas pasan de 110 a 5.
- **Aprendizaje automático:** los modelos reproducen las reglas del generador. Decidir si una cota es necesaria: F1 1,0 (árbol) y 0,992 (XGBoost), frente a 0,979 de la propia regla.
- **Comparación con planos reales:** dos fuentes con su modelo 3D.
  - **Leister**, 13 planos de cliente: las reglas reproducen el 70 % de lo que acota el delineante (87 % contando formas equivalentes), y el delineante pone el 48 % de lo que acotarían las reglas.
  - **Precious Plastic**, 32 planos de taller de ejes y discos: 70 % (86 %) y 74 %.
- **Orientación:** además del TFG, el autor quiere explotar el resultado en la industria. Eso cambia las prioridades del trabajo (dudas 11, 15 y 18).
- **Desde el 2026-10-07** (con esa orientación, pendiente de su visto bueno):
  - el prototipo usa **solo código propio** (colocación y control de calidad reescritos, con mejores resultados que el código reutilizado);
  - **lee piezas ajenas** de las cinco familias (IPT o STEP) y hace su plano;
  - **aprende el estilo** de una empresa a partir de unos 10 planos, como un perfil legible con la confianza de cada parámetro (aprendizaje automático, duda 11);
  - **reconoce los elementos** de piezas que no ha visto, con un modelo entrenado solo con datos sintéticos propios (exactitud 0,96 en piezas reales sencillas y 0,93 en familias que no ha visto);
  - un **revisor de planos existentes** detecta los 377 defectos de 8 tipos inyectados en planos propios, sin falsas alarmas (duda 19);
  - complemento de Inventor con cinco botones, instalador y licencia de prueba.
- **Desde el 2026-10-24** (E-111 a E-118):
  - lee **conjuntos completos** (.iam): ocho máquinas reales con licencia que permite el uso comercial, convertidas a Inventor y leídas enteras;
  - hace el **plano de montaje** de un conjunto (vistas, corte cuando una pieza queda oculta, lista de piezas y globos), con control 100 en los nueve conjuntos de prueba (duda 21);
  - un **conjunto de demostración con piezas propias** recorre la cadena entera: lee sus piezas, hace sus planos de fabricación y el de montaje, sin errores;
  - el primer **modelo de reconocimiento versionado** (v0.1), con su ficha y su registro, acierta el 98,9 % en 84 piezas reales sencillas;
  - la **norma** (solo ISO, con la edición de cada norma) está separada del **estilo** de la empresa. El informe de cada plano registra con qué normas, reglas y perfiles se hizo (duda 10).
- **Lo que falta:** toda la evidencia es técnica. El autor ha escrito a profesores y profesionales para evaluar planos reales (dudas 1 y 2).
- **Documentación:** memoria en borrador (`docs/memoria/Memoria_TFG.docx`), bitácora y estado (`docs/ESTADO_Y_TRABAJO_PENDIENTE.md`).

## Resumen de las dudas

| # | Duda | Prioridad |
|---|---|---|
| 1 | ¿Puede facilitar planos corregidos de la asignatura (referencias GOLD)? | Alta |
| 2 | Evaluación ciega: evaluadores y protocolo | Alta |
| 3 | Revisión de eje_001 y escala de calidad de las referencias | Baja |
| 4 | ¿Qué tipo de plano es el objetivo: de taller completo o funcional? | Alta |
| 5 | ¿Se incorporan las reglas que faltan según los planos reales? | Alta |
| 6 | ¿Se permiten cotas dentro del contorno de una vista? | Media |
| 7 | Texto de las cotas: ¿horizontal o alineado con la línea de cota? | Media |
| 8 | Posición de los Ø: ¿junto a su elemento o todos a un lado? | Media |
| 9 | ¿Se añade una vista isométrica? | Baja |
| 10 | Contraste con las normas UNE | Media |
| 11 | Aprendizaje automático: ¿reorientarlo a aprender el estilo y reconocer elementos? | Alta |
| 12 | Alcance del dataset: ¿más familias o piezas prismáticas? | Media |
| 13 | ¿Se pueden mostrar planos de fabricantes en la memoria? | Media |
| 14 | Cómo declarar el código reutilizado y el uso de IA generativa | Alta |
| 15 | Repositorio privado y explotación del resultado | Media |
| 16 | Formato de la memoria: citas, anexos, coste, valenciano, ODS | Media |
| 17 | Calendario y búsqueda bibliográfica | Alta |
| 18 | Enfoque aplicado del TFG: estilo de empresa, tiempo ahorrado y piloto con una empresa | Alta |
| 19 | El revisor de planos dentro del TFG | Media |
| 20 | Lado de una serie cuando hay una vista vecina; vistas de detalle | Baja |
| 21 | Los planos de montaje dentro del TFG | Media |

## Referencias humanas y validación

### 1. Planos corregidos de la asignatura (prioridad alta)

**Contexto.** Para validar el sistema hacen falta planos acotados por personas expertas sobre piezas de las que también exista el modelo 3D (referencias GOLD). Ahora solo hay un eje que acotará a mano el autor y los 13 planos de Leister, que son planos para el cliente, no de taller.

**Propuesta.** Entre 20 y 50 ejercicios de Expresión Gráfica u Oficina Técnica (modelo `.ipt` y plano `.idw` corregidos), con autorización escrita de sus autores y anonimizados.

**Preguntas.**
- ¿Es posible conseguirlos?
- ¿Quién debe autorizarlo?
- ¿Las correcciones siguen las convenciones que se enseñan como correctas?

**Depende de la respuesta:** el nivel GOLD de la validación y buena parte del capítulo de resultados.

### 2. Evaluación ciega: evaluadores y protocolo (prioridad alta)

**Contexto.** Está preparado un kit con 12 pares de planos (v0.9 frente a v1.0) sin identificar. La concordancia entre evaluadores se mide con el α de Krippendorff; el cálculo está validado con el ejemplo publicado. Además, para el revisor hay una hoja de validación (E-085): un profesional marca cada aviso sobre sus planos como correcto o no y anota lo que no se señaló, y de ahí salen la precisión y una cobertura estimada. El objetivo inmediato es tener al menos 10 planos reales evaluados así (`docs/CONTACTO_EVALUADORES.md`).

**Preguntas.**
- ¿Puede participar como evaluador o proponer 2–3 personas (profesores o alumnos de últimos cursos)?
- ¿Le parece adecuado el protocolo: escala, criterios y número de pares?

### 3. Revisión de eje_001 y escala de calidad (prioridad baja)

- **eje_001.** ¿Lo revisaría después de que el autor lo acote a mano? Con su revisión pasaría de SILVER a GOLD.
- **Escala de calidad de las referencias** (GOLD / SILVER / solo 3D). ¿Le parece defendible en la memoria?

## Criterios de acotación (decisiones técnicas)

### 4. Qué tipo de plano es el objetivo (prioridad alta)

**Contexto.** Los planos de Leister no acotan el espesor del ala (1–1,5 mm) ni escalones pequeños, ni llevan tolerancias. Son planos para el cliente. Las reglas del generador sí acotan todo (R-B5/R-C3), y por eso «sobran» 44 longitudes en la comparación.

**Propuesta.** El objetivo del TFG es el plano de fabricación completo. Se mantiene el espesor del ala como obligatorio y la comparación con planos de cliente se interpreta con ese matiz.

**Evidencia nueva (E-039).** En 32 planos de taller de Precious Plastic (ejes y discos, con tolerancias y ajustes), el delineante pone el 74 % de las cotas que propondrían las reglas, frente al 48 % de los planos de cliente de Leister. La parte de lo humano que reproducen las reglas es la misma en las dos fuentes (≈ 70 %). Apoya que el objetivo sea el plano de taller completo.

**Placas de chapa (E-040).** En 56 placas de chapa cortada por láser de la misma fuente, el delineante acota solo el 28 % de lo que pondrían las reglas. La pieza la define su archivo de corte (DXF) y el plano no sitúa los taladros.

**Pregunta adicional.** ¿Las piezas de chapa entran en el alcance? Si entran, ¿basta con un plano mínimo (contorno, espesor y distancias clave)?

**Avance (E-060, E-061).** Con la placa general y la tabla de taladros ya se hace el plano de las 25 placas de chapa de esa fuente, con una puntuación media de 96,7. Pero 24 de ellas salen «incompletas», porque su contorno tiene pestañas y entallas que la familia no acota. Antes de modelar el contorno, conviene saber si el objetivo para chapa es ese plano mínimo o el contorno completo.

**Depende de la respuesta:** cómo se leen las cifras de la comparación (48 % y 74 %) y si hace falta un «modo funcional» del generador.

### 5. Reglas que faltan según los planos reales (prioridad alta)

**Contexto.** La comparación con Leister muestra casos que las reglas no tratan:
- Ø de los extremos de un cono (4 casos);
- entrecaras de un hexágono («SW 17»);
- contorno cuadrado («□66,8») y separación de taladros en cuadrado («□50,8») en lugar de la circunferencia de taladros;
- espesor de pared en piezas de chapa;
- designación de rosca («G 1/4"») en lugar del Ø.

La comparación con los planos de taller de Precious Plastic (E-039) confirma las entrecaras: hay 10 casos, en ejes hexagonales y en agujeros hexagonales de separadores. Añade otros dos asuntos:

- **Chaveteros interiores en cubos de engranajes y separadores** (8 cotas): ancho y fondo medido desde el eje.
- **Convenciones del chavetero** distintas de R-E6:
  - el delineante lo sitúa y mide por los centros de sus extremos (7 cotas), y la regla lo hace por los extremos y la longitud total;
  - da la profundidad t1 (3 cotas), y la regla da d − t1 en el corte.

**Propuesta.** Incorporar los conos, las entrecaras (también de agujeros), el chavetero interior y la rosca por designación, que son habituales. El patrón cuadrado solo si se añade una familia de bridas cuadradas. Para el chavetero, mantener la norma de R-E6 salvo que la asignatura enseñe otra cosa.

**Placas simétricas (E-041).** En tres placas mecanizadas de Autodesk el delineante sitúa los taladros desde el centro o con una tabla de taladros. R-P2, en cambio, los sitúa desde una esquina. La información es la misma (86 %), pero la referencia es otra.

**Preguntas.**
- ¿Hay alguna norma o convención de la asignatura que indique cómo acotarlos?
- En placas simétricas, ¿se enseña a acotar desde el eje de simetría? ¿Y a usar una tabla de taladros cuando hay muchos?
- En el chavetero, ¿qué se enseña como correcto: extremos o centros, y t1 o d − t1?

**Depende de la respuesta:** cambios en el generador y nuevas familias.

### 6. Cotas dentro del contorno de una vista (prioridad media)

**Contexto.** El delineante de Leister coloca a veces cotas en huecos interiores de un corte (por ejemplo, un Ø dentro de un tubo). El QA del generador lo prohíbe: lo cuenta como «texto sobre la vista».

**Pregunta.** ¿Es aceptable cuando no tapa ninguna arista ni el rayado?

**Propuesta.** Mantener la prohibición como criterio por defecto y permitirlo solo en huecos libres de un corte, si el tutor lo considera correcto.

### 7. Orientación del texto de las cotas (prioridad media)

**Contexto.** Desde la v1.0, el generador escribe horizontal el texto de las cotas diametrales y radiales: se lee sin girar el plano y su caja se mide con exactitud. Leister lo escribe alineado con la línea de cota. La norma admite ambas formas, según el análisis del autor (pendiente de contrastar en AENORmás).

**Pregunta.** ¿Qué convención se enseña en la asignatura? ¿Hay que unificar el criterio?

### 8. Posición de los Ø (prioridad media)

**Contexto.**
- **Leister:** coloca cada Ø junto al extremo de la pieza donde está el elemento que mide; por ejemplo, los Ø del tubo en un extremo y los del ala en el otro.
- **Generador:** pone todos los Ø concéntricos en filas a un mismo lado del corte.
- **En común:** los dos apilan por magnitud, el menor más cerca.

**Pregunta.** ¿Hay alguna preferencia, o las dos formas son correctas?

### 9. Vista isométrica (prioridad baja)

**Contexto.** Todos los planos de Leister revisados incluyen una isométrica, y también 7 de los 11 planos de pieza de los ejemplos de Autodesk (E-043). Desde E-077 la isométrica es una opción del perfil de estilo: se pone en el hueco libre de la esquina elegida sin mover ninguna cota, y se aprende de los planos de una empresa. Por defecto el generador no la pone.

**Pregunta.** ¿Se espera en un plano de fabricación de la asignatura? Si es así, se activa en el perfil por defecto del TFG.

### 10. Contraste con las normas (prioridad media)

- ¿Qué normas UNE son imprescindibles citar y contrastar? La lista actual está en el capítulo 9 de la memoria (ISO 128, 129-1, 286-1, 1302, 22768-1, 5455, 5457, 7200 y 6410-1).
- **Ediciones (E-118).** La edición ISO de cada norma se ha comprobado en el catálogo de iso.org (`docs/normativa/ediciones_normas.json`). Faltan las ediciones UNE, que solo están en AENORmás. Al comprobarlas aparecieron dos cosas:
  - la **ISO 1302** (rugosidad), que citan dos reglas, está **anulada**; la sustituye la ISO 21920-1:2021. ¿Se cita ya la nueva o la UNE que siga vigente?
  - la **ISO 2768-1** (tolerancias generales de la nota del plano) tiene una **nueva edición en publicación**. ¿Se cita la vigente al cerrar la memoria?
- ¿Conviene que la memoria recoja la edición de cada norma citada?
- ¿Es suficiente contrastarlas en AENORmás a través de la Biblioteca?
- **Regla R-G3 del autor** (ningún número sobre líneas ni otros elementos). ¿Es más estricta que la norma, y se puede presentar así?

## Alcance

### 11. Reorientar el aprendizaje automático (prioridad alta)

**Contexto.** Los modelos entrenados con los datos sintéticos reaprenden las reglas del generador, con un F1 cercano a 1. Era lo esperable, porque los datos los genera esa misma lógica, y como resultado aporta poco.

**Propuesta.** Dedicar el aprendizaje automático del TFG a dos tareas que generalizan a datos reales:
- **Aprender el perfil de estilo** (lado de las cotas, filas, referencias, orientación del texto, vistas) a partir de los planos de un autor o de una empresa, y medir si lo reproduce con planos que el modelo no ha visto. Se aprende un perfil legible de pocos parámetros, porque cada autor aporta pocos planos.
- **Reconocer elementos** (taladros, roscas, chaveteros, alojamientos, ranuras) en piezas que no ha generado el sistema: se entrena con los datos sintéticos propios y se evalúa con las referencias externas.

En ambos casos, cada decisión llevaría una confianza calibrada.

**Avance (E-050).** El primer punto ya tiene una versión. Aprende un perfil de siete parámetros con su confianza. Con perfiles conocidos, lo recupera exactamente a partir de unos 10 planos de una familia que sigue el perfil. Falta validarlo con planos humanos de varios autores. El segundo punto también avanza (E-053 a E-055). El clasificador de caras entrenado con las familias generalizaba poco a una familia nueva. Entrenado con piezas genéricas (prismas, perfiles y cuerpos de revolución al azar, con elementos de mecanizado), reconoce los elementos de las cinco familias sin haber visto ninguna: F1 medio de 0,86, frente a 0,71. ¿Es suficiente como resultado de IA del TFG, o conviene medirlo además con piezas reales etiquetadas a mano?

**Preguntas.**
- ¿Es una aportación de aprendizaje automático suficiente para el TFG?
- ¿Qué protocolo de evaluación espera, por ejemplo, separar los planos por autor o por fuente?

### 12. Alcance del dataset (prioridad media)

**Contexto.** Hay 5 familias. Las referencias reales encontradas son todas piezas de revolución; faltan planos reales de piezas prismáticas y ejes.

**Preguntas.**
- ¿Bastan 5 familias, o conviene añadir alguna (bloques mecanizados, carcasas)?
- ¿Conoce fuentes de planos reales de piezas prismáticas?

## Propiedad intelectual y uso de herramientas

### 13. Planos de fabricantes en la memoria (prioridad media)

**Contexto.** Los planos de Leister se descargaron de su web, pero su cajetín prohíbe reproducirlos sin permiso escrito. En el repositorio solo se guardan los datos extraídos (cotas y medidas); los archivos no se publican.

**Pregunta.** ¿Basta con describirlos y dar los datos, o conviene pedir permiso al fabricante para incluir alguna figura?

### 14. Código reutilizado y uso de IA generativa (prioridad alta)

**Contexto.**
- **Código previo:** el proyecto reutiliza código de un proyecto anterior del autor (3DDescomposer), sin ninguno de sus planos ni datos.
- **IA generativa:** en el desarrollo y la documentación se ha usado un asistente de programación con IA.

**Preguntas.**
- ¿Cómo debe constar cada cosa en la memoria según la normativa de la ETSINF y de la UPV?
- ¿Hay que añadir una declaración expresa del uso de IA, y con qué alcance?

**Depende de la respuesta:** un apartado de la memoria y, posiblemente, un anexo.

### 15. Repositorio privado y explotación del resultado (prioridad media)

**Contexto.** El código está en un repositorio privado de GitHub (`Xkmarasa/TFG`). El autor es el titular del TFG y del código que reutiliza (3DDescomposer, proyecto propio), y quiere explotar el resultado en la industria.

**Preguntas.**
- ¿El depósito del TFG obliga a entregar o publicar el código o el dataset, o basta con la memoria?
- ¿Se puede publicar la memoria en el repositorio institucional sin el código fuente, o con algún periodo de confidencialidad?
- ¿Hay algo en la normativa de la UPV sobre el TFG que conviene tener en cuenta antes de explotarlo?

## Formato y calendario

### 16. Formato de la memoria (prioridad media)

- **Formato de citas:** ¿IEEE o APA?
- **Bitácora:** ¿anexo completo o material complementario?
- **Coste:** ¿hay que estimar el coste equivalente de mercado (horas, licencias, equipo), aunque el proyecto sea de coste cero?
- **Resumen en valenciano:** ¿basta con revisarlo con el Servei de Promoció i Normalització Lingüística?
- **ODS:** ¿hay plantilla oficial de la ETSINF para el anexo?

### 17. Calendario y búsqueda bibliográfica (prioridad alta)

- **Fechas:** ¿cuál es la fecha de depósito prevista? ¿Qué hitos intermedios quiere revisar? Hacen falta para el diagrama de Gantt.
- **Búsqueda bibliográfica:** ¿qué rigor espera (bases, cadenas de búsqueda, criterios de inclusión)? ¿Basta con Scopus e IEEE Xplore desde la UPV?

## Orientación a la aplicación industrial

### 18. Enfoque aplicado del TFG (prioridad alta)

**Contexto.** El autor quiere explotar el resultado en la industria. Las herramientas comerciales de 2026 ya generan planos automáticos y algunas aprenden el estilo de la empresa, pero ninguna justifica cada cota ni publica cómo mide la calidad (`docs/HERRAMIENTAS_COMERCIALES_2026.md`). Por eso se propone orientar el TFG a:
- un **informe que justifica cada cota** (regla, norma y nivel de decisión), con la nota de calidad del plano;
- el **perfil de estilo de empresa** como configuración y, después, aprendido (duda 11);
- la **medida del tiempo que ahorra** al delineante y de las correcciones que necesita, como parte de la validación humana;
- si es posible, un **piloto con una empresa** real que use Inventor, con acuerdo de confidencialidad.

**Preguntas.**
- ¿Le parece adecuado este enfoque para los objetivos del TFG? Se añadiría un objetivo específico (el 7 del capítulo 1).
- ¿Un piloto con una empresa puede formar parte de la validación? ¿Cómo se presentan en la memoria datos que la empresa no permita publicar?
- ¿Hace falta algún convenio con la empresa para el piloto?

**Depende de la respuesta:** el orden del desarrollo, los capítulos de validación y resultados, y los objetivos.

### 19. El revisor de planos dentro del TFG (prioridad media)

**Contexto.** El plan dejaba para después del TFG el revisor automático de planos (V8): revisa planos ya hechos y señala textos ilegibles, circunferencias sin acotar y desviaciones del estilo de la empresa. Se ha adelantado porque se montaba con piezas que ya existían. Se evalúa con defectos inyectados en planos propios, lo que da tasas de detección y de falsas alarmas medibles. Además aplica el validador y el perfil de estilo a planos hechos por personas.

**Propuesta.** Incluirlo en el TFG como aplicación de lo desarrollado (capítulos 5 y 6), sin ampliar los objetivos.

**Preguntas.**
- ¿Le parece bien incluirlo, o prefiere que la memoria se centre en la generación y deje el revisor como trabajo futuro?
- ¿Es válida como evaluación la inyección de defectos conocidos en planos propios, o hace falta además una revisión con planos de personas?

**Depende de la respuesta:** los capítulos 5, 6 y 8.

### 20. Lado de una serie cuando hay una vista vecina; vistas de detalle (prioridad baja)

**Contexto.**
- **Generador:** las horizontales van abajo y las verticales a la derecha, salvo que en ese lado haya una vista vecina. En sus composiciones el corte o la vista lateral suelen ir debajo de la principal (en los ejes, el corte A-A), así que muchas series pasan arriba. Desde E-098 el perfil de estilo elige el lado en todas las familias, pero las series con una vista vecina al otro lado se quedan donde están: los Ø del corte de la brida o la serie del casquillo con engrase.
- **Muestras de Autodesk** (11 planos de pieza, E-043): ponen el texto sobre todo abajo y a la derecha, y usan 7 vistas de detalle. El generador no hace vistas de detalle.

**Preguntas.**
- Con una vista vecina en el lado preferente, ¿se separan las vistas para mantener el lado o se pasa la serie al otro lado?
- ¿Se esperan vistas de detalle en los planos de la asignatura, por ejemplo para ranuras o chaveteros pequeños?

**Depende de la respuesta:** la composición de la hoja, el perfil de estilo (V3) y el capítulo 8.

### 21. Los planos de montaje dentro del TFG (prioridad media)

**Contexto.** Desde E-114 el sistema hace también el plano de montaje de un conjunto:
- alzado, perfil y planta, o un corte que deja ver las piezas ocultas;
- isométrica, lista de piezas y un globo por pieza.

Se evalúa con su control propio y a ojo, con nueve conjuntos (ocho máquinas reales y una caja del NIST). Además hay un conjunto de demostración con piezas propias, que hace los planos de fabricación de cada pieza y el de montaje. Como el revisor (duda 19), se ha adelantado por la orientación a la aplicación industrial.

**Propuesta.** Incluirlo en los capítulos 5 y 6 como aplicación de lo desarrollado, sin ampliar los objetivos, y dejar sus mejoras (tornillería, otros cortes, revisión de planos de montaje) en trabajos futuros.

**Preguntas.**
- ¿Le parece bien incluirlo, o la memoria se centra en los planos de pieza?
- ¿Basta con la evaluación por el control y la revisión a ojo, o hace falta que una persona evalúe también algún plano de montaje?

**Depende de la respuesta:** los capítulos 5, 6 y 8.

## Lo que el autor hará después de la reunión

1. Anotar las respuestas en este documento y en `docs/ESTADO_Y_TRABAJO_PENDIENTE.md`.
2. Ajustar las reglas y el QA según las respuestas a las dudas 4–10.
3. Pedir las autorizaciones de la duda 1 y cerrar el calendario (duda 17).
4. Si el tutor acepta el enfoque aplicado (dudas 11 y 18), reescribir los objetivos y buscar la empresa del piloto.
