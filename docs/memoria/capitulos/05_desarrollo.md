# Desarrollo

Este capítulo resume el desarrollo en orden cronológico. El detalle de cada paso, con sus problemas y pruebas, está en la bitácora técnica (anexo B), cuyas entradas se citan como E-nnn.

## Entorno y reutilización (E-004 a E-008)

- Se instalaron Inventor 2027 (licencia educativa), su SDK, .NET 8 y un entorno Python con dependencias fijadas.
- Del proyecto previo se incorporaron solo los componentes necesarios. Compilan sin errores y pasan sus pruebas: 87 bloques de prueba.
- Más adelante (E-070), cuando el producto ya no usaba nada de 3DDescomposer, se eliminó del repositorio todo lo que no se usaba: unos 360 archivos, entre ellos sus proyectos de aplicación y de pruebas, sus herramientas y su documentación. Solo quedan los 90 archivos que usan las herramientas de investigación del TFG.
- Se comprobó el control de Inventor por COM. Primera lección práctica: la conexión falla (MK_E_UNAVAILABLE) si Inventor no ha terminado de arrancar, así que hay que esperar a su estado *Ready* (E-008).

## Primera pieza propia: eje_001 (E-009, E-010)

Se modeló un eje escalonado de tres tramos, con chaflanes, redondeo y chavetero 8×4×25. Es el primer caso propio y la base del experimento R6.

El modelado dejó lecciones útiles para el adaptador:

- plantilla en pulgadas;
- entrada de ángulos ambigua;
- puntos duplicados que dejaban el perfil abierto;
- cotas redundantes que impedían resolver el boceto;
- un `E_FAIL` al crear la revolución por API, causado por un boceto sobreacotado.

Conclusión: **antes de crear operaciones, comprobar el estado de salud del boceto**.

La geometría se verificó analíticamente: área del perfil 16,5 cm² y volumen 67,152 cm³, iguales a los teóricos.

[PENDIENTE: el autor acotará a mano el plano de eje_001 (experimento R6).]

## Trabajo desatendido (E-011)

Para ejecutar lotes largos, se configuró el portátil para no suspenderse al cerrar la tapa (`powercfg`), con recomendaciones de uso seguro. El procedimiento está documentado en el README.

## Generador de datos sintéticos (E-012 a E-020)

| Versión | Aportación principal | Problema destacado y solución |
|---|---|---|
| 0.1–0.2 | Ejes, bridas y placas; autovalidación de cada cota contra el modelo | **Diversidad:** 0 cajeras en 50 placas, porque las semillas consecutivas de `System.Random` están correlacionadas → mezcla con SplitMix64 (E-013) |
| 0.3–0.4 | Vistas en corte, ranuras, roscas, escuadras | El corte aparecía encima de su vista padre → romper la alineación y recolocarlo (E-014) |
| 0.5 | Casquillos, taladros cajeados, control estadístico | Las estadísticas revelaron que faltaba el chaflán en todos los discos planos. La cara se elegía por posición; ahora se localiza proyectando un punto del modelo (E-015) |
| 0.6 | Rugosidad superficial (UNE-EN ISO 1302) | Todos los símbolos mostraban una «P» no pedida → valor de enumeración «sin dirección» (E-016) |
| 0.7 | Taladros como operaciones nativas (pasantes, roscados, cajeados) | La semántica del árbol del modelo es necesaria para que un extractor reconozca los taladros (E-017) |
| 0.8 | Solapes corregidos; prioridad, fuente y posición de cada cota | El Ø del tramo con chavetero pasa al corte, donde se ve como circunferencia (E-019) |
| 0.9 | Incumplimientos concretos corregidos; comprobación de **completitud** | La completitud detectó 11 placas con el agujero central situado solo por alineación implícita (E-020) |
| 1.0 | Arquitectura intención → vista → colocación | Ver el apartado siguiente (E-021) |

**Análisis frente a la especificación (E-018).** El autor aportó una especificación de acotación y composición de 100 apartados. Se evaluó regla a regla contra el generador. La conclusión fue que el generador acertaba en **qué** acotar, pero no separaba la intención de la presentación ni resolvía los conflictos con una función de coste. De ahí salieron las acciones 0–6 que guiaron las versiones 0.8 a 1.0.

## Arquitectura v1.0 (E-021)

La capa de intención se implementó como una biblioteca independiente de Inventor.

- **Placas:** migradas por completo.
- **Ejes, bridas, casquillos y escuadras:** en una primera etapa, sus intenciones se deciden antes de crear nada y el constructor de planos solo puede crear las cotas aceptadas. Su colocación sigue en el constructor (etapa 2 pendiente).

**Garantía de no regresión:** una prueba automática comprueba que las intenciones derivadas reproducen **exactamente** las cotas de las 240 piezas generadas por la versión anterior (identificador, valor y característica). Pasó a la primera en las cinco familias.

**Incidencia principal.** Al conectar el optimizador reutilizado con su configuración original, la calidad **empeoró**: de 90 a 82 de media en cinco placas, con 9 de cada 10 cotas movidas.

- **Causa:** exigía 13 mm entre textos, un valor calibrado para el estilo de la empresa del proyecto previo. Con esa exigencia, cada par de cotas de una serie ISO (8 mm) contaba como solape.
- **Solución:** construir sus parámetros desde la `NormaDibujo` del TFG.

La lección tiene valor metodológico: **el estilo de una referencia no es la norma**, y todo valor calibrado con datos ajenos debe revisarse.

## Regla del autor y medición fiel (E-023 a E-025)

**Regeneración y A/B.** La regeneración con v1.0 se interrumpió y reanudó de forma controlada, documentando el punto exacto de parada. También quedó registrado un fallo de arranque de Inventor que exigía iniciar sesión.

**Alineación del optimizador con el analizador.** El A/B completo mostró tres ejes que empeoraban. La causa era que el optimizador y el analizador medían distinto: el borde útil, la holgura frente a las vistas y el momento en que se leen las cajas de texto. Se alinearon los tres criterios y se añadió la guardia de posición real.

**Regla R-G3.** El autor revisó los planos a simple vista y fijó la regla «cualquier número se coloca en un sitio sin líneas ni otros elementos». Se implementó como restricción dura, junto con:

- la reparación midiendo en Inventor;
- el modo de re-medición (`--reqa`), para comparar versiones con las mismas reglas;
- la colocación del símbolo de rugosidad en un hueco libre.

**Lecciones del proceso:**

- Una regla de colocación que el control automático puntuaba con 100 resultó peor al mirar los planos y se retiró.
- La reparación no encontraba sitio porque Inventor da la caja del texto alineada con los ejes. Para un texto en diagonal esa caja es mucho mayor que el texto, y se sustituyó por la caja orientada.

**Texto horizontal (E-026).** Estimar la caja de un texto inclinado no resultó fiable: un plano daba 100 con el texto tocando el agujero. La solución fue eliminar la causa y escribir el texto de los Ø y los radios horizontal, con lo que la caja de Inventor es exacta. Con ese cambio, los planos con números sobre líneas bajaron a 2 de 240.

**Trabajo autónomo (E-027 a E-030).** A petición del autor se completaron sin su intervención estos pasos:

- la regla R-G3, con líneas de centros circulares y directrices de notas;
- la elección de la composición de la hoja por escala;
- las cotas Ø concéntricas de las bridas, que pasaron al corte;
- el falso positivo de duplicados de las escuadras;
- la cota del ancho de las cajeras;
- el A/B final;
- la primera revisión del estado del arte;
- los primeros modelos de aprendizaje automático;
- el kit de evaluación humana a ciegas;
- las líneas de corte y sus etiquetas incluidas en la regla R-G3 (E-031).

**Repositorio.** El proyecto se publicó en https://github.com/Xkmarasa/TFG con una credencial de mínimo privilegio: un token limitado a ese repositorio y guardado solo para él.

**Árbol de decisión y `DrawingIntent` formal.** Se documentó el árbol de decisión del programa (`docs/ARBOL_DECISION_ACOTACION.md`). A partir de una revisión del autor, la intención se formalizó con niveles de decisión (restricción, heurística o estilo), importancia separada de prioridad de colocación, vistas candidatas y representación (capítulo 4).

## Validación en tres niveles (E-022)

El autor propuso validar con tres fuentes independientes de evidencia. Se analizó su coherencia con el plan y con el código reutilizable y se diseñó en detalle (capítulo 4). Se implementó su fase inicial:

- estructura del banco de referencia;
- esquemas JSON de metadatos (niveles GOLD, SILVER y BRONZE) y de enlaces cota↔característica;
- validador de metadatos;
- extractor de la huella de un plano, común a planos generados y de referencia;
- prototipos del *scorecard* normativo y del comparador por decisiones.

## Informe de justificación por plano (E-045)

Primera tarea del orden de trabajo orientado a la aplicación industrial (E-044). El informe responde, para cada cota de un plano, a tres preguntas: por qué está, cómo se ha decidido y si es correcta. No hizo falta cambiar el generador, porque los datos ya estaban en `pieza.json`:

- la regla, la norma y la fuente de cada regla;
- el nivel de cada decisión;
- el valor medido en el modelo;
- el historial de estados de la intención;
- el motivo de cada vista;
- el control de calidad.

**Catálogo de reglas.** Un script reúne las 38 reglas `R-*` de los criterios en `docs/normativa/catalogo_reglas.json`. Cada regla lleva:

- su familia y su descripción;
- las normas que registran sus cotas en el dataset;
- su fuente: heurística, tabla normalizada o mixta.

El apartado concreto de la norma lo anota el autor al contrastar cada regla con su texto en AENORmás (tarea A4). El script lo conserva al regenerar el catálogo y nunca lo inventa; mientras falte, el informe lo muestra como pendiente.

**Informe.** Se genera en HTML, un solo archivo para leer o imprimir, y en JSON, para otras herramientas (Figura 1). Contiene:

- una nota global y un resumen: cotas medidas en el modelo, puntuación de calidad, infracciones de la regla de legibilidad, reglas contrastadas y decisiones de estilo;
- las vistas, con el motivo de cada una;
- por cada cota:
  - la regla y la norma;
  - los niveles A/B/C de sus cinco decisiones: existencia, representación, vista, referencia y colocación;
  - la comprobación en el modelo;
  - los avisos del control de calidad que la afectan;
- la calidad del plano según el validador A.

La nota «Revisar» solo la deciden infracciones graves: textos sobre líneas, solapes, cotas fuera de la hoja, errores del control de calidad o cotas sin medir. Las cotas duplicadas no cuentan, porque en las escuadras son un falso positivo conocido del validador.

![Informe de justificación del plano sintético EJE-S-0001: resumen, vistas con su motivo y, por cada cota, regla, norma (apartado pendiente de contraste), niveles A/B/C de sus decisiones y comprobación en el modelo.](img/2026-10-07_informe_justificacion.png)

**Asistente que explica el informe (E-123).** Para quien revisa un plano, el informe es una tabla larga. Un asistente lo resume en pocas frases con un modelo de lenguaje pequeño que corre en el propio ordenador (Qwen3.5-2B, servido con Ollama), así que ni el plano ni el informe salen de la máquina. El modelo solo redacta: recibe un extracto del informe (vistas con su motivo; cotas con su regla, norma, niveles y estado; avisos) y unas reglas fijas: usar solo esos datos, citar la regla de cada cota y responder «No consta en el informe» a lo que no está. Después, una comprobación automática avisa si la respuesta cita una regla o un número que el informe no contiene, o si atribuye contenido a una norma. No juzga si la explicación es buena: eso queda para la revisión de un técnico. Aún no forma parte del paquete del producto.

## Perfil de estilo de empresa (E-046)

Las decisiones de nivel C (estilo) estaban repartidas como constantes en el código. Se reunieron en un **perfil de estilo**, un archivo JSON que se pasa al generador con `--perfil`:

- las filas de cotas: distancia de la primera y paso entre filas;
- el lado preferente de las cotas horizontales y de las verticales;
- la orientación del texto de los Ø y los radios: horizontal o alineado con la directriz;
- la clase de tolerancia general de la nota;
- la rugosidad general;
- la plantilla con el cajetín de la empresa.

El perfil por defecto reproduce exactamente la versión 1.0. Al cargar un perfil se comprueba que no baje de los mínimos que el generador toma de UNE-EN ISO 129-1: primera línea de cota a 10 mm o más y líneas paralelas a 7 mm o más. También se comprueba que la rugosidad sea de la serie preferente. Así queda separado lo que una empresa puede elegir (nivel C) de lo que no puede cambiar: las cotas que exige la pieza (nivel A) y la regla de legibilidad.

Hoy el perfil llega a toda la colocación de las placas y al optimizador global. También a lo que es común a todas las familias: estilo de cotas, plantilla, nota y rugosidad generales. En el resto de familias, las filas y los lados los calcula todavía cada constructor; llevarlos al perfil es la etapa 2 de la migración (D1). La Figura 2 muestra la misma placa con los dos perfiles.

![La misma placa sintética (PLA-S-0001) con el perfil por defecto y con el perfil de ejemplo: filas de cotas más juntas y texto del Ø alineado con la directriz. El resto de la acotación es igual: el perfil solo cambia el estilo.](img/2026-10-08_perfil_estilo_placa.png)

## Etapa 2 de la migración: la colocación sale del perfil (E-047)

En las placas, el `Colocador` ya decidía el lado, la fila y la distancia de cada serie, y el perfil llegaba a ellas directamente. En las otras cuatro familias, cada constructor calculaba sus filas con constantes. La etapa 2 de la migración las lleva al perfil:

- **Ejes:** la serie de longitudes pasa por el `Colocador`. El plan de vistas reserva el lado de abajo del alzado para la ranura, el chavetero y el corte A-A, y la serie va arriba con las filas que pida el perfil.
- **Bridas, casquillos y escuadras:** las filas de las series y las distancias de las cotas sueltas salen del perfil. El lado de cada serie lo fijaba la composición de la familia. Desde E-098, si el perfil lo pide (`LadoHorizontalesEnTodas`, `LadoVerticalesEnTodas`), el lado preferente se aplica también a las series que pueden ir a los dos lados de su vista: los espesores de la brida, las longitudes del casquillo sin engrase y las situaciones Z de la planta de la escuadra. Cambiar de lado arrastra otras decisiones: de qué trozo de cara salen las auxiliares, dónde va el símbolo del agujero y la etiqueta «A-A», que baja por debajo de la serie. Las demás series siguen en su lado, porque al otro hay una vista vecina, el borde de la hoja o anotaciones que la serie pisaría. «Aprender estilo» activa la opción cuando aprende el lado con confianza media o alta. Así un perfil aprendido de los planos de una empresa también cambia el lado en sus bridas, y el revisor, con ese mismo perfil, ya no marca como desviación un plano generado por el propio producto.

## Vista isométrica en el perfil (E-077)

Muchas empresas añaden al plano una vista isométrica de la pieza: la llevan todos los planos de Leister y 7 de los 11 planos de pieza de los ejemplos de Autodesk. Es una decisión de estilo, así que pasa a ser una opción del perfil: si se pone, en qué esquina, a qué escala respecto a las vistas y si va sombreada. Por defecto no se pone, como en la versión 1.0.

La isométrica se añade al final, con las cotas ya colocadas, y no mueve nada de lo que hay. Va al hueco libre más cercano a la esquina pedida, a 1 cm de las vistas, las cotas, las notas, los símbolos, las tablas y el cajetín. La búsqueda del hueco es geometría pura (`Planos.Geometria.Hueco`) y se prueba sin Inventor. Al ser una vista ilustrativa, sin cotas ni escala indicada, su escala no tiene que ser de la serie normalizada: parte de la del perfil y se reduce poco a poco hasta que cabe, sin bajar de 4 cm de lado mayor. Si no cabe, no se pone y el informe dice por qué.

El aprendizaje del perfil (E-050) la aprende también: de cada plano se extraen sus vistas, con su escala y su estilo, y la isométrica, si la hay, da su esquina, su escala relativa y si está sombreada. El revisor (V8) señala como desviación de estilo un plano sin la isométrica que pide el perfil, o con ella en otra esquina (Figura 3).

![Isométrica añadida por el perfil sin mover ninguna cota. Izquierda: arriba a la derecha, a la mitad de la escala de las vistas y con aristas visibles (EJE-S-0003). Derecha: abajo a la derecha, sombreada y a la escala de las vistas (CAS-S-0001).](img/2026-10-09_isometrica_perfil.png)

## Medida del tiempo ahorrado (E-048)

La validación humana necesita una medida en minutos, que es también lo que preguntará un cliente: cuánto tiempo le ahorra el sistema. Se definió un protocolo (`docs/PROTOCOLO_MEDIDA_TIEMPO.md`) con estos elementos:

- **Medidas:** tiempo para delinear el plano a mano, tiempo para revisar y corregir el plano generado, y correcciones por tipo.
- **Diseño cruzado:** la misma persona no delinea y revisa la misma pieza.
- **Herramienta de cálculo:** da, por familia, el ahorro con su intervalo de confianza del 95 % (bootstrap de piezas) y los planos aceptados sin cambios.

[PENDIENTE: las medidas las harán el autor y los evaluadores (tareas A12 y A7).]

## Aprender el perfil de estilo (E-050)

El aprendizaje automático del TFG se reorientó a aprender el estilo de un autor o de una empresa a partir de unos pocos planos suyos (duda 11). El objetivo que se aprende es el perfil de estilo, un conjunto de siete parámetros legibles, cada uno con su confianza:

- primera fila y paso entre filas;
- lado preferente de horizontales y de verticales;
- texto de Ø y radios;
- tolerancia y rugosidad generales.

Es una elección deliberada frente a un modelo grande: cada empresa aporta pocos planos y tiene que poder revisar y corregir lo aprendido.

**Evidencias.** La huella de cada plano registra, por cada cota lineal:

- la orientación de su línea de cota;
- la vista a la que pertenece, atribuida por sus anclajes;
- el lado y la distancia de la línea de cota a la vista;
- qué lados de esa vista tienen otra vista al lado.

También registra el estilo del texto de Ø y radios, las notas y las rugosidades.

**Estimación.** Las cotas paralelas de cada lado de cada vista se agrupan en filas. De cada serie salen la primera fila, los pasos y un voto de lado. Ese voto solo cuenta si ninguno de los dos lados posibles tiene una vista vecina, porque entonces el lado lo impone la composición y no el estilo. Los parámetros categóricos salen de la mayoría. El resultado se puede cargar directamente en el generador.


**Cotas de los cortes y series encajadas (E-100, E-105).** El extractor de estilo toma ahora los anclajes de cada cota de las auxiliares que Inventor dibuja, como el `Medidor`, y no del punto de su intención, que falla en las cotas de una vista en corte. Sin eso no leía ninguna cota de las bridas ni de los casquillos. Además, una serie encajada entre su vista y otra vista vecina no cuenta como evidencia de filas, igual que no cuenta para el lado: sus filas las impone el hueco entre las dos vistas.
## Plano de una pieza que el generador no ha modelado (E-051, E-052, E-056, E-057, E-059 a E-062)

Para trabajar con piezas de un cliente, el generador tiene que leer de su geometría los parámetros de la familia. Se empezó por los ejes, con reglas geométricas explícitas. El lector toma el eje de revolución del cilindro mayor y clasifica cada cara de la B-rep:

- cilindros coaxiales: tramos, el fondo de una ranura o un agujero interior;
- planos perpendiculares: hombros y extremos;
- conos y toros coaxiales: chaflanes y redondeos;
- chavetero: un fondo plano con dos cilindros de extremo;
- rosca: la función de rosca de Inventor.

Lo que no encaja se informa como «no reconocido». Con una pieza de terceros se trabaja sobre una copia, que se gira si hace falta para que el eje quede horizontal y el chavetero hacia arriba. El plano se hace con el mismo pipeline que el de las piezas sintéticas, y si queda algo sin reconocer se marca «incompleto» (Figura 6).

Después se añadieron los casquillos (E-052) y las placas (E-056). La placa se lee tal como la dibuja el generador: espesor, rejilla simétrica de 2 × N taladros, agujero central, cajera centrada y radios de esquina. En los taladros roscados, Inventor modela el diámetro menor de la rosca, así que la broca se toma de la información de rosca y no de la geometría. Por último se añadieron las bridas (E-059): disco, cubo, agujero central, taladros equidistantes en una circunferencia primitiva (con su cajeado, si lo tienen) y chaflán exterior. Desde E-102 también el chaflán de la boca del agujero, un cono a 45° que arranca en el radio del agujero en un extremo: el plano lo indica con su propia nota en el corte. Por último, las escuadras en L (E-062): el eje de extrusión es el único con dos caras planas en los extremos, y en cada eje del perfil los tres niveles de caras dan el espesor y la esquina exterior. Las cinco familias tienen ya lector.

**Placa general (E-060).** Las placas reales no tienen la rejilla simétrica de la familia. La placa admite ahora una lista de taladros por coordenadas: si los taladros no forman la rejilla, el lector describe cada uno por su posición, su Ø y su rosca. Las intenciones acotan cada coordenada distinta desde los cantos (R-P2) y ponen una nota por grupo de taladros iguales (R-P3). Para validarla se añadió una familia sintética, «placa general», con los taladros al azar (Figura 5).

**Tabla de taladros (R-P8, E-061).** Con muchas coordenadas distintas, la acotación en paralelo se llena de líneas que se cruzan. Por eso, cuando una serie tendría más de 3 coordenadas, las posiciones van en una tabla (Figura 4):

- una marca junto a cada taladro;
- una tabla con la marca, X, Y y el taladro, desde la esquina inferior izquierda.

La posición de cada fila se mide en la propia vista y se compara con la esperada, como el resto de cotas.

![La misma placa general (PLG-S-0007) con acotación en paralelo (izquierda, QA 48) y con tabla de taladros (derecha, QA 100).](img/2026-10-08_tabla_taladros.png)

![Dos placas generales sintéticas. Izquierda: tres coordenadas distintas por eje (QA 100). Derecha: ocho coordenadas (QA 48); la acotación en paralelo llena la placa de líneas auxiliares, y las notas apiladas chocan con la cota de los radios y con la del espesor.](img/2026-10-08_placa_general.png)

**Detección de la familia (E-057).** Para no tener que indicar de qué familia es una pieza, se prueban todos los lectores. Un lector puede «leer» una pieza de otra familia, por ejemplo tomando un taladro de una escuadra como eje de revolución. Para detectarlo se compara el volumen que describen los parámetros leídos con el de la pieza: la lectura solo es plausible si difieren menos de un 25 %. Entre las plausibles gana la que deja menos elementos sin reconocer, y si no hay ninguna, la pieza queda sin familia.

**Complemento de Inventor (V7).** Sobre la detección se montó un complemento mínimo con un botón «Generar plano» en la cinta de piezas. Guarda una copia de la pieza activa, detecta su familia, hace el plano y lo abre junto con su informe de justificación. Lo instala el autor, porque cambia la configuración de Inventor. Instalado (E-066), hace el plano de una pieza propia en unos 5 s con todas sus cotas comprobadas en el modelo. Hizo falta renombrar dos bibliotecas reutilizadas: una se llamaba «Inventor» y, dentro del proceso de Inventor, chocaba con su ejecutable. Si se lanza desde la API en modo silencioso, el complemento no abre ningún diálogo y deja el resultado en un archivo, lo que permite probarlo de forma automática.

**Alta de una familia nueva (E-076).** Para llevar el generador a la familia de una empresa, el procedimiento está escrito en ocho pasos, desde el análisis de sus piezas hasta la validación, con la escuadra como ejemplo de cada uno. Un script crea el esqueleto de la familia: los parámetros y las intenciones, el modelo, el plano y el lector. Solo crea archivos nuevos, que compilan desde el principio, y lista dónde hay que registrar la familia. Cada paso de la validación tiene un criterio de aceptación (lote sintético sin errores, lectura exacta, detección sin confusiones). El tiempo que cuesta dar de alta una familia está por medir [PENDIENTE: primera medida, con una familia real].

**Conjuntos de otros CAD (E-111).** Para probar con conjuntos completos, dos herramientas de consola:
- una convierte un conjunto STEP, SolidWorks o NX en un conjunto de Inventor con sus piezas, con el traductor de Inventor y sin referencia al archivo de origen. Guarda primero las piezas y después los subconjuntos, de abajo arriba: en el orden contrario, Inventor guardaba las piezas aún sin archivo junto al origen y el subconjunto quedaba apuntando allí. Una pasada final enlaza con su copia cualquier referencia que quede fuera;
- otra abre un conjunto sin guardar nada y comprueba que se lee entero: que todas sus referencias se resuelven, cuántas piezas, subconjuntos y apariciones tiene y qué planos lo acompañan.

Se usan conjuntos convertidos de STEP o de otro CAD, y no los archivos nativos de Inventor de terceros, porque estos pueden llevar reglas iLogic, código que Inventor puede ejecutar al abrirlos.

**Chapas de corte láser (E-121).** En los conjuntos reales, el fallo más repetido eran las chapas cortadas por láser: ventanas, colisos y entallas que el lector de placas informaba como no reconocidos desde E-112. Ahora se leen y se acotan en la tabla de taladros:
- un clasificador sin Inventor (`Planos.Geometria`) recibe las paredes planas y los arcos de cada hueco y el contorno de la placa. Según los cantos que toca, el hueco es una ventana o un coliso (ninguno), una entalla (uno) o una esquina recortada (dos contiguos). Las paredes tienen que estar en los lados de su caja, y los arcos, todos del mismo radio, en sus esquinas o extremos. Lo demás se sigue informando como no reconocido;
- el lector junta cada grupo de paredes con los arcos de sus esquinas, que de otro modo partían en cuatro una ventana redondeada;
- en el plano, cada hueco tiene una fila en la tabla con su marca, su posición desde la esquina inferior izquierda, medida en la vista, y su descripción («Ventana 40×40 R5», «Entalla 25×10 R2», «Esquina 25,5×52,5»);
- las cotas totales se miden desde la esquina teórica, la intersección de los cantos prolongados (UNE-EN ISO 129-1), como ya se hacía con las esquinas redondeadas: una entalla o una esquina recortada parte el canto, y su tramo más largo puede no llegar a la esquina.

Para probarlo con la verdad exacta, el generador construye chapas propias al azar con esos huecos, las lee y compara lo leído con lo generado.

**Chapas de unión por dientes (E-122).** Las chapas que encajan unas en otras con dientes y ranuras tienen pestañas que sobresalen de sus cantos. Entre una pestaña lateral y el primer diente del canto contiguo queda un hueco escalonado, que no es un rectángulo. Se describe como varias esquinas recortadas anidadas con la misma esquina de la placa, una fila de la tabla cada una («Esquina 6×57,5» y «Esquina 15,5×3»), así que no hace falta un tipo nuevo de elemento. El clasificador comprueba que las paredes bajan en escalera de un canto al otro: tantas paredes a lo largo de un eje como del otro, encadenadas desde la esquina. Las marcas de varias esquinas en un mismo punto se colocan una al lado de otra, separadas por el ancho de cada texto.

**Planos de montaje (E-114).** A partir de un conjunto, el sistema hace su plano de montaje:
- la lista de piezas de primer nivel, creada desde el conjunto y medida antes de colocar nada, sobre el cajetín;
- la hoja (A3 a A0) y la escala normalizada en las que caben el alzado, el perfil y la planta en el mayor hueco libre, y una isométrica si queda sitio;
- un globo por elemento, anclado en la curva visible más larga de una aparición del componente. Los globos se reparten alrededor de su vista en el orden angular de sus anclajes y, si dos directrices se cruzan, los dos globos intercambian la posición. Este reparto es geometría sin Inventor y tiene su propia prueba.

Un control propio comprueba los globos (fuera de la hoja, solapados o sobre otra cosa), las directrices que se cruzan y los elementos sin globo. Si el conjunto solo contiene un subconjunto, se hace el plano de ese subconjunto. En el complemento es el quinto botón, «Plano de conjunto».

**Componentes ocultos (E-115).** Un componente que no se ve en ninguna vista exterior (una tuerca tras una chapa, un acoplamiento dentro de su tapa) no puede llevar globo. En ese caso la planta se sustituye por un corte: el plano horizontal del alzado que pasa más cerca del centro de los componentes ocultos, como hace el delineante, que corta por los ejes. Si alguno sigue oculto, se añade un segundo corte en el mayor hueco libre de la hoja. Las piezas normalizadas de Content Center no se cortan (UNE-EN ISO 128-50). Además:
- cada globo va en la vista en la que su componente se ve mejor, la de su curva visible más larga;
- la isométrica va en el mayor hueco libre de la hoja.

La elección del plano de corte y la búsqueda del hueco son geometría sin Inventor (`Planos.Geometria`) y tienen sus pruebas.

**Tiempo del plano de montaje (E-116).** El anclaje de los globos busca la curva visible más larga de cada componente en cada vista y lee miles de curvas. Dos cambios reducen las llamadas a Inventor sin cambiar el criterio:
- las parejas (vista, aparición) se recorren de mayor a menor diagonal de la caja del componente proyectada en la vista, y se para cuando la siguiente no puede tener una curva más larga que la mejor encontrada (ninguna curva supera esa diagonal);
- el largo de cada curva se lee con una sola llamada que devuelve sus dos extremos.

Para probar el producto con un conjunto grande sin datos de terceros, un script monta un conjunto con piezas sintéticas propias.

**Tornillería sin cortar a lo largo (E-119).** UNE-EN ISO 128-3 no corta a lo largo tornillos, tuercas, pasadores, chavetas ni ejes. En el plano de montaje:
- las piezas de Content Center y las que llevan «no participar en los cortes» ya quedaban fuera;
- las demás se reconocen por su nombre, número o descripción y se quitan de los cortes que contienen su eje, como haría el delineante: desde el navegador del plano, sin tocar los archivos del cliente, porque la API no tiene la participación de cada componente;
- las cortadas de través se rayan, como pide la norma.

El conjunto de demostración lleva ya su tornillería propia (tornillos, arandelas y tuercas M8), que no se corta. Desde E-120 lleva también un mangón de acoplamiento con su chaveta en el extremo del eje: la chaveta queda oculta y el plano lleva un corte por el eje, en el que el eje y la chaveta no se cortan.

**Norma y estilo (E-118).** El perfil de estilo, que mezclaba las preferencias de la empresa con los mínimos de la norma, se separó en dos (capítulo 4). Además:
- el catálogo de reglas pasó a la versión 1.1, con la edición de sus normas, la severidad (obligatoria o recomendada), el ámbito, la versión y las excepciones de cada regla;
- el informe de justificación añade un registro de revisión: versiones del motor, del catálogo y de los perfiles, ediciones de las normas, reglas aplicadas, avisos y el campo del cajetín de quien aprueba;
- en el producto, la tolerancia general no se supone: si el perfil de la empresa no la declara, el informe lo avisa.

Las ediciones ISO se comprobaron en el catálogo de iso.org. Las UNE quedan pendientes de comprobar en AENORmás [PENDIENTE: comprobar las ediciones UNE]. Al comprobarlas aparecieron dos cosas:
- la ISO 1302, que citan las reglas de rugosidad, está anulada y la sustituye la ISO 21920-1:2021;
- la ISO 2768-1, base de la nota de tolerancia general, tiene una nueva edición en publicación.

**Conjunto de demostración (E-117).** Un soporte de eje con dos casquillos, hecho con piezas propias de las familias del generador y con medidas que casan entre sí (base, montantes, escuadras, casquillos, eje con chavetero y brida de arrastre). Recorre la cadena que el producto aplicará a los conjuntos de los clientes: lee cada pieza, hace su plano de fabricación y después el plano de montaje.

Al probarlo se corrigieron dos detalles de los planos de piezas leídas. La nota ya no dice que el plano es sintético, sino que sale del modelo. El número del cajetín es el número de pieza del modelo, como lo pondría el delineante.

![Plano generado a partir de la lectura del STEP del eje de acoplamiento de la extrusora Precious Plastic (modelo CC BY-SA 4.0): tramos y chavetero real, no centrado, en el alzado y en el corte A-A. Sus agujeros interiores no los cubre la familia eje, así que el plano queda marcado «incompleto».](img/2026-10-08_eje_leido_precious_plastic.png)

## Datos sintéticos para reconocer elementos (E-053 a E-055)

El reconocimiento de elementos (V9) se entrena solo con piezas propias, así que no hay problemas de licencia. Cada cara de la B-rep se describe con rasgos que no dependen de dónde esté la pieza ni de cómo esté girada (`SyntheticGen --caras`):

- tipo de superficie, área, radios y orientación respecto a la caja de la pieza;
- convexidad, coaxialidad con el cilindro mayor convexo (la superficie exterior de una pieza torneada; antes de E-108, el cilindro mayor, que en una chapa es un taladro), aristas, bucles, vecinas por tipo y posición relativa;
- desde E-107, si queda entre dos caras planas opuestas en la dirección más corta de la pieza (pasante o ciego) y el barrido de sus aristas en arco: 90° en la esquina de una cajera, 180° en el extremo de un chavetero y 360° en un taladro;
- desde E-109, cuántas de sus vecinas cilíndricas son convexas y cuántas cóncavas: el resalte de un eje está entre cilindros exteriores, y el fondo de un taladro, junto a uno interior.

La etiqueta es la función de Inventor que creó la cara: base, chaflán, redondeo, taladro, chavetero, ranura o cajera. Se probaron tres fuentes de piezas:

- las 240 piezas de las cinco familias (E-053);
- piezas **aleatorias**: el modelo de una familia con 1 a 3 elementos de otras (E-054);
- piezas **genéricas** (E-055), cuya geometría de partida no es ninguna familia:
  - formas de partida: un prisma (con escalón o resalte), un perfil en L, U o T, o un cuerpo de revolución de 1 a 4 escalones, macizo o hueco, con medidas al azar;
  - sobre ella se mecanizan de 1 a 4 elementos en caras elegidas al azar;
  - al final se añaden chaflanes y redondeos en aristas al azar (Figura 7).

Más tarde se añadieron **chapas** (E-064): placas de 1 a 4 mm con un contorno poligonal (entallas, pestañas y esquinas cortadas), con taladros, colisos y redondeos de esquina. Eran lo que más faltaba según la prueba con piezas reales (capítulo 6).

Antes de cortar, el generador comprueba que el contorno del elemento cabe en la cara elegida: cada punto del contorno debe coincidir con el punto de la cara más cercano a él. Un elemento que Inventor no acepta se borra y se cuenta como fallido, sin dejar funciones con errores en el árbol. En el lote de 400 piezas genéricas se añadieron 1.323 elementos y se descartó el 11 % de los intentos.

![Doce piezas genéricas (prismas, perfiles y cuerpos de revolución) con las caras coloreadas según su etiqueta: base en gris, chaflán en naranja, redondeo en azul claro, taladro en verde, chavetero en rojo, ranura en rosa y cajera en azul.](img/2026-10-08_piezas_genericas.png)

## El producto solo con código propio (E-067 a E-069)

El producto tiene que ser del autor, y el optimizador global de colocación viene de 3DDescomposer. Un A/B sin él (E-067) mostró que bridas, casquillos y escuadras salían iguales, pero ejes y placas perdían calidad por cruces de líneas. Para prescindir de él se añadieron tres piezas propias:

- **Esquina teórica.** En una placa con radio de esquina, el canto recto no llega a la esquina, y las auxiliares de las series X e Y se cruzaban junto a ella. Ahora las cotas se miden desde la intersección de los cantos prolongados, que es lo que indica la norma para las esquinas redondeadas (ISO 129-1).
- **Resolución de cruces en el `Medidor`.** Para cada pareja de cotas que se cruzan se mueve la que tiene más libertad: primero un Ø o un radio, cuyo texto se prueba alrededor del elemento, y después una cota suelta, cuya línea se acerca o se aleja de la pieza. Las cotas de una serie no se mueven, porque su fila es un contrato (§12). Cada posición se aplica y se mide en Inventor, y solo se acepta si no añade ninguna otra violación.
- **Segunda pasada y símbolos (E-086, E-090).** Reparar una cota puede estropear otra que al empezar estaba limpia; una segunda pasada repara esas. Y como la reparación solo mueve cotas, un símbolo de rugosidad atravesado por una línea de cota se rehace al final en otro punto libre de su misma arista, porque la indicación vale para toda la superficie; si lleva directriz, se mueve su texto y la directriz sigue llegando al mismo punto (E-091). Solo se mueve cuando lo atraviesa una línea: una primera versión que también lo movía cuando lo rozaba un texto empeoró un casquillo que el control daba por igual, porque la caja del símbolo es aproximada.
- **Etiquetas de corte medidas (E-092).** La API no da dónde pone Inventor las etiquetas de las líneas de corte («A / .B4»), y el control reservaba una caja centrada en cada extremo que no cubría la etiqueta real. Midiendo su posición en los PDF de los planos generados (232 extremos) se vio que van siempre junto a la flecha, del lado de la vista en corte, y las zonas se sacan de esa medida. El primer modelo reservaba los dos lados cuando el lado era dudoso y daba muchas falsas alarmas; el ajustado coincide con la verdad del PDF.
- **Símbolos de rugosidad medidos y etiquetas de vista (E-093).** La API tampoco da la caja de un símbolo de rugosidad, y la que se usaba se estimó al principio. Cruzando la posición que sí da la API con el texto del PDF en los 447 símbolos de los planos de referencia, el texto va siempre en el mismo sitio respecto a esa posición, salvo en los símbolos apoyados en la superficie bajo una arista inferior, que Inventor gira 180°. Con esas cajas, y con las etiquetas de vista («A-A»), cuya caja sí da la API, como obstáculo, el control ve defectos que antes no veía: el símbolo del agujero sobre «A-A» en casquillos y la tolerancia del Ø h6 tapando el símbolo bajo el eje.
- **Prolongación de las líneas (E-094).** En el PDF de Inventor, las auxiliares pasan la línea de cota 0,30 cm, y con el texto fuera de las auxiliares la línea de cota llega hasta él. El `Medidor` no dibujaba esos tramos, y en 14 ejes la línea del Ø h6, que baja hasta su texto bajo la pieza, pasaba por el texto del símbolo de rugosidad sin que el control lo viera. Ahora las líneas se modelan como las dibuja Inventor, pero solo contra las anotaciones: entre cotas, el modelo largo daba falsas alarmas, porque la caja del texto de Inventor incluye los márgenes de la fuente. Al reparar, esa prolongación sobre un símbolo no cuenta, porque el símbolo se aparta después por su arista, ahora con 1 mm de holgura. Si contara, el texto del Ø h6, que nace dentro de la pieza, se quedaba allí, sobre la silueta.
- **Reparación más robusta.** Inventor no siempre reproduce una posición de texto ya medida, porque elige el lado de las flechas según el estado anterior. Al fijar la posición final se comprueba la medida real, y si sale peor se prueban las demás posiciones igual de buenas. Los Ø y los radios que no quedan limpios se buscan también en los huecos libres de la hoja, una idea del plan de 3DDescomposer reescrita con código propio.

**Un fallo de medida en el código reutilizado.** En los 31 ejes con cruce, el Ø del tramo cruzaba la profundidad del chavetero en el corte A-A. Al leer la geometría dibujada se vio que ese cruce no existía. El lector que comparten el optimizador y el QA toma los anclajes de una cota de su intención (`PointOnSheet`), y eso falla en dos casos:

- con el punto inferior de una circunferencia (`kCircularBottomPointIntent`) devuelve el punto izquierdo, de modo que el lector «ve» una auxiliar que atraviesa el corte;
- en las cotas a una arista sin punto no devuelve nada, y el lector las trataba sin auxiliares, así que no detectaba los cruces ni los textos sobre ellas.

El lector toma ahora los anclajes de las auxiliares que Inventor dibuja de verdad. El optimizador antiguo «resolvía» el cruce inexistente metiendo la cota dentro del rayado; con el lector corregido la cota queda fuera del corte (Figura 11). El complemento de Inventor usa ya solo la colocación propia. Los resultados, medidos con el lector corregido en las dos versiones, están en el capítulo 6.

**Sustitución del resto (E-069).** El producto seguía enlazando las bibliotecas de 3DDescomposer para leer la hoja, puntuar el plano y extraer el estilo. Se sustituyeron por código nuevo:

- `Planos.Geometria`, una biblioteca sin Inventor y con pruebas: cajas, segmentos, cruces, obstáculos de las vistas y forma de las cotas;
- `LectorHoja`, que lee la hoja de Inventor a esa geometría;
- un control de calidad propio para el producto (`Control`), con errores (texto fuera del borde útil, sobre una vista, solapado o sobre líneas; cota que no mide lo esperado; intención sin colocar) y avisos (cruces);
- un extractor de estilo propio (`EstiloPlano`) para aprender el perfil de una empresa.

El código reutilizado sigue en el repositorio, solo para la investigación: es el instrumento de medida de los A/B del TFG y reproduce el dataset v1.0. El producto se compila sin él (`Construir-Producto.ps1`) y se instala con `Instalar-Producto.ps1` (E-076); la compilación falla si algo del producto vuelve a necesitarlo. El mismo script monta la parte Python que se entrega (E-071): el informe de justificación, el aprendizaje del estilo y el reconocimiento de elementos, sin la validación del TFG, sin datos de terceros y sin modelos entrenados con ellos. El paquete se puede copiar a cualquier equipo: el instalador escribe las rutas al instalar y usa el intérprete de Python que va dentro del paquete, la distribución embebible de python.org, que se puede redistribuir (E-087); solo si el paquete no lo lleva busca uno en el equipo. Con el intérprete incluido, los informes salen idénticos a los del Python del repositorio. Desde E-095 todo va en un solo instalador `.exe`, creado con IExpress, que viene con Windows: descomprime el producto en la carpeta del usuario y lo instala sin permisos de administrador. Para que sirva en otras versiones y en Inventor en otros idiomas, el instalador lo instala en cada versión desde la 2027 y el generador, si no encuentra la plantilla de Inventor 2027 en inglés, usa una plantilla métrica ISO de la propia instalación, nunca en DWG (E-097). Antes de distribuirlo fuera de un contrato se evaluó cómo proteger el código (E-099). La única herramienta gratuita para .NET 8, Obfuscar, solo cambia los nombres, y ninguna ofuscación impide del todo modificar un programa .NET. Lo que protege el producto es la licencia de uso. Para vender sin servidor, el complemento comprueba una licencia firmada por el autor con criptografía de clave pública (ECDSA, incluida en .NET), o un periodo de prueba de 30 días; en los pilotos se compila sin exigirla (E-096). Tampoco se distribuye ningún archivo de Autodesk: la biblioteca de interoperabilidad la aporta la instalación de Inventor del cliente, y la compilación del producto falla si entra alguno (E-088). Una guía de uso explica al cliente la instalación, los botones, cómo leer los informes y qué pasa con sus datos (E-083).

## Revisor automático de planos (E-072, E-073)

El revisor trabaja con planos que ya existen, hechos por una persona o por el generador, y no los cambia: da una lista de lo que conviene mirar. Por cada hoja revisa:

- **Legibilidad**, con el control propio: textos fuera del borde útil, sobre una vista, solapados o sobre líneas, y cruces.
- **Cotas que faltan.** Cada circunferencia de una vista tiene que quedar definida por una cota, una nota o una tabla: por su valor, por la rosca M que la explica o por un chaflán sobre un Ø acotado. Lo que el plano no deja ver como circunferencia (el Ø de un tramo de eje en el alzado) se comprueba contra los cilindros del modelo 3D.
- **Estilo de la empresa**, si hay un perfil aprendido de sus planos: primera fila y paso de las series, lado de las series, texto de los Ø, tolerancia y rugosidad generales.

Funciona desde la consola y desde el complemento: «Revisar plano» revisa el dibujo abierto y «Revisar carpeta» (E-079), todos los de una carpeta, con un índice que resume cuántos planos hay que revisar y cuántos problemas hay de cada tipo, con los planos ordenados de más a menos grave (E-084). «Aprender estilo» aprende el perfil de una carpeta de planos de la empresa y, si se acepta, lo deja configurado para generar y revisar.

**Cada cota, unida a lo que mide (E-074).** Una comprobación por valores no ve la falta de un Ø si otro elemento tiene el mismo valor: dos tramos de eje iguales, o una nota de taladros en cada ala de una escuadra. Por eso cada cota o nota que define un Ø se une, a través de sus intenciones, al cilindro del modelo que mide. Un cilindro se identifica por su eje, su radio y su tramo a lo largo del eje; las caras de un tramo partido por un chavetero o cortado por una ranura cuentan como uno. Así el revisor señala también las **cotas que sobran**: dos cotas unidas al mismo cilindro, o a la misma circunferencia de centros.

**Dónde está cada problema (E-075).** El informe incluye un esquema de la hoja, dibujado con la misma geometría que mide el revisor, con cada problema marcado y numerado: rojo para los errores, morado para las cotas que faltan y naranja para los avisos.

**Escala y cajetín (E-078).** Dos comprobaciones habituales en la revisión de un plano antes de entregarlo:

- **La escala indicada** («Escala 1:2» en una nota, o el campo de escala del cajetín) tiene que ser la de alguna vista principal; las isométricas y las de detalle llevan su propia escala. Una escala equivocada es un error grave: quien mida sobre el papel obtiene otra medida.
- **Los campos del cajetín que la empresa rellena siempre.** El extractor de estilo lee cada campo del cajetín (la propiedad del documento que muestra y su valor), y el aprendizaje del perfil toma como obligatorios los que van rellenos en al menos el 90 % de los planos de la empresa. Se excluyen los campos de aprobación («Checked By», «Engr Approved By»…), porque se rellenan después de revisar: un plano en revisión los tiene vacíos aunque la empresa los use siempre. Un campo obligatorio vacío no es un error del plano, así que la nota del informe pasa a «Completar el cajetín».

**Planos de otras empresas (E-080).** Los planos de pieza de los ejemplos de Autodesk usan dos recursos que el revisor no leía: la **tabla de taladros** de Inventor, cuya descripción lleva el Ø de cada grupo de taladros, y las **cotas por coordenadas**. Una hoja acotada solo con estas se tomaba por una hoja sin cotas, y los taladros de la tabla, por circunferencias sin acotar. Ahora se leen las dos. Además, el revisor toma las unidades del estilo de cota del dibujo: en un plano en pulgadas, los valores de notas y tablas («Ø.150») se pasan a mm antes de compararlos con el modelo. Las tablas (las del generador y las de taladros de Inventor) son además obstáculos (E-081): ni la colocación pone un texto encima ni el control deja pasar un texto o una línea de cota sobre ellas. Los textos de las cotas por coordenadas se comprueban aparte (E-082), porque el control propio solo mide cotas generales: fuera del borde útil, sobre una vista, una nota, una tabla o el cajetín, o solapados con otro texto de cota.

**Planos en DWG (E-089).** El revisor lee planos `.idw`. Muchas empresas guardan los dibujos de Inventor como `.dwg`, pero en modo silencioso crear o guardar un DWG desde la API dejó Inventor sin responder, así que no se pudo probar su revisión. Por eso se piden los planos en `.idw` con sus `.ipt`, y la guía de uso lo recoge como limitación: el usuario guarda el DWG como IDW en unos segundos. Queda probarlo con Inventor visible y un DWG real de un evaluador.

**Un hallazgo al construirlo (E-072).** El revisor no encontraba ninguna circunferencia: en una curva cerrada, Inventor no define su punto medio, y la lectura por puntos de la curva la perdía entera. El lector de obstáculos de las vistas tenía el mismo fallo, y también el lector reutilizado de 3DDescomposer. Así, ni la colocación ni ningún control veían un texto encima de un taladro o de un contorno circular. Ahora las curvas se leen por sus segmentos visibles. Los resultados de los dos cambios están en el capítulo 6.
