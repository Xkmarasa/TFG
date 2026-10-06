# Desarrollo

Este capítulo resume el desarrollo en orden cronológico. El detalle de cada paso, con sus problemas y pruebas, está en la bitácora técnica (anexo B), cuyas entradas se citan como E-nnn.

## Entorno y reutilización (E-004 a E-008)

- Se instalaron Inventor 2027 (licencia educativa), su SDK, .NET 8 y un entorno Python con dependencias fijadas.
- Del proyecto previo se incorporaron solo los componentes necesarios. Compilan sin errores y pasan sus pruebas: 87 bloques de prueba.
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
