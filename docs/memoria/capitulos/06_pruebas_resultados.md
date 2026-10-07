# Pruebas y resultados

## Estrategia de verificación

| Nivel | Qué comprueba | Herramienta |
|---|---|---|
| Autovalidación | Cada cota mide en el modelo lo que el generador esperaba | Registro de cada cota (valor esperado frente a valor medido) |
| Pruebas unitarias | Capa de intención, plan de vistas, asignación, colocación y norma configurable | `SyntheticGen.Tests` (17 casos) |
| No regresión | Las intenciones reproducen las cotas de la versión anterior | Prueba de equivalencia con las 240 piezas |
| Completitud 3D→plano | Cada intención derivada del modelo tiene su cota | `completitud.py`, que es independiente del generador |
| Calidad del plano | Solapes, invasión de vistas, cruces, fuera de hoja, redundancia, cobertura, reglas profesionales | Analizador de calidad reutilizado y extractor de métricas |
| Comparación entre versiones | Efecto de un cambio con las mismas piezas | A/B con las mismas semillas (`comparar_ab.py`) |

## Dataset sintético

| Familia | Piezas | Cotas registradas | Autovalidadas |
|---|---|---|---|
| Ejes | 50 | 884 | 884 |
| Bridas y discos | 50 | 444 | 444 |
| Casquillos | 20 | 164 | 164 |
| Placas | 80 | 1.044 | 1.044 |
| Escuadras | 40 | 609 | 609 |
| **Total** | **240** | **3.145** | **3.145** |

**Completitud.** Se derivaron de los parámetros de cada pieza 2.909 intenciones (tamaño y posición de cada característica, dimensiones generales, ajustes, roscas y rugosidades). **Ninguna quedó sin cubrir.**

La primera ejecución de la comprobación sí encontró un fallo real que los controles de legibilidad no veían: en 11 placas, el agujero central coincidía en X con una columna de taladros y el generador fusionaba ambas cotas, así que el agujero quedaba situado solo por alineación implícita. Se corrigió acotándolo explícitamente y añadiendo una línea de centros común.

## Evolución de la legibilidad (versiones 0.7 a 0.9)

Medido con el extractor de métricas del proyecto previo sobre los 240 planos:

| Métrica | v0.7 | v0.8 | v0.9 |
|---|---|---|---|
| Planos con solape de texto | 19 | 0 | 0 |
| Planos con cruces de líneas de cota | 0 | 0 | 0 |
| Planos con separación mínima entre textos < 2 mm | 7 | 1 | 2 |
| Cotas con prioridad, fuente, posición y zona registradas | 0 | todas | todas |

## Arquitectura v1.0 frente a v0.9 (A/B)

Las mismas piezas (mismas semillas) se generaron con v0.9 y con v1.0 y se midieron con el **mismo** analizador de calidad reutilizado, cuya puntuación va de 0 a 100.

**Resultado definitivo (240 planos, 2026-10-06).** Los planos v0.9 se re-midieron con el QA final (`--reqa`), así que las dos versiones se puntúan con las mismas reglas. Esas reglas incluyen la R-G3 del autor completa: líneas de cota, auxiliares, directrices de notas y símbolos, líneas de centros rectas y circulares, y líneas de corte y sus etiquetas.

| Familia | Planos | Puntuación v0.9 | Puntuación v1.0 | Mejor / igual / peor |
|---|---|---|---|---|
| Placas | 80 | 88,4 | 99,5 | 52 / 28 / 0 |
| Ejes | 50 | 90,9 | 99,3 | 47 / 3 / 0 |
| Bridas y discos | 50 | 90,1 | 99,9 | 50 / 0 / 0 |
| Casquillos | 20 | 95,7 | 100,0 | 14 / 6 / 0 |
| Escuadras | 40 | 99,2 | 99,2 | 0 / 40 / 0 |
| **Total** | **240** | **91,7** | **99,5** | **163 / 77 / 0** |

| Planos con al menos un caso de… | v0.9 | v1.0 |
|---|---|---|
| Número sobre líneas u otros elementos (R-G3) | 110 | 5 |
| Texto sobre geometría de una vista | 102 | 0 |
| Cruce de líneas de cota | 130 | 28 |
| Solape de textos | 0 | 0 |
| Texto fuera del borde útil | 0 | 0 |

**Qué hay detrás de estas cifras:**

- **Bridas:** los Ø concéntricos pasaron al corte longitudinal. Los cruces bajaron de 50 planos a 0.
- **Placas:** se elige la composición de la hoja por escala. 18 placas pasan de 1:2 a 1:1.
- **Ejes:** la línea de corte sale por fuera de las series, para que sus etiquetas queden libres.
- **Texto de Ø y radios:** se escribe horizontal.
- **Optimizador:** movió 344 de 2.353 cotas; la guardia deshizo 21 movimientos y la reparación recolocó 123.
- **Qué se acota:** no cambia. Recall y precision del 100 % en la comparación por decisiones.

**Lo que queda:**

- **5 planos con una violación dura.** En 4 de ellos, una línea auxiliar anclada a la pieza pasa sobre el texto de una nota, un símbolo o una etiqueta de corte. Para resolverlos habría que mover la nota o la etiqueta, no la cota.
- **Un caso que la medida no cubre:** en el corte de un eje, la línea de un Ø cruza la cota de profundidad del chavetero.

## Piloto de referencias externas (pares 3D ↔ plano de fabricante)

Para reforzar las referencias humanas se probaron tres piezas de TraceParts, descargadas a mano por el autor (E-032). Cada una se califica con una escala propia:

| Pieza | Plano | Vistas | Cotas | Grado |
|---|---|---|---|---|
| Leister 125.316 (brida tubular) | PDF vectorial, A3, cajetín | Corte longitudinal + isométrica | 6, con valor (4 Ø en el corte) | GOLD-A |
| HepcoMotion BHF 16 / BEF 8 (soportes) | Imagen de catálogo | 3–4 (dos cortes) | Letras + tabla; ±0,02 solo en cotas de montaje | SILVER-catálogo |
| ANR CYEN01050109 (brida) | No hay | — | — | SOLO-3D |

El plano de Leister acota todos los Ø concéntricos en el corte longitudinal, igual que la regla R-B2b del generador. También muestra que un plano de fabricante para el cliente no es completo: no acota el espesor del ala ni el tramo cónico y no tiene tolerancias. Por eso estas piezas sirven para contrastar reglas, no como planos de taller. Los planos de los fabricantes no se reproducen aquí por sus derechos de autor.

Con el mismo criterio se reunieron 13 piezas de la web de Leister (E-033): conexiones de brida, bridas de entrada y salida y adaptadores de boquilla, todas de revolución. Cada STEP se abrió en Inventor y su caja real se comparó con las cotas del plano. 11 piezas son GOLD-A. Para 179.537 el fabricante no publica el PDF 2D (se usa su DXF) y para 107.254 no publica el modelo 3D; el autor lo comprobó en la web. Dos estilos de plano conviven en el mismo fabricante: uno con las cotas explotadas como texto y otro con entidades de cota reales en el DXF.

**Comparación con las reglas (E-034, ampliada en E-035).** Para 13 de esas piezas se leyó la geometría del STEP, se extrajeron las cotas del plano (12 del PDF y una, 179.537, de las entidades de cota del DXF) y se generaron las cotas que pondrían las reglas del generador para la misma geometría. El emparejamiento es por valor: primero con la tolerancia de la geometría y, si no encaja, con la del redondeo de la cota mostrada (un «78» admite de 77,5 a 78,5).

| Medida | Valor |
|---|---|
| Cotas del delineante / de las reglas | 84 / 123 |
| Coinciden | 59 |
| Cotas del delineante que las reglas reproducen | 70 % (87 % contando formas equivalentes) |
| Cotas de las reglas que el delineante pone | 48 % |

- El delineante acota todos los Ø concéntricos en la vista longitudinal, como R-B2b/R-C2.
- Las longitudes van desde una misma cara (cotas en paralelo), como R-B5/R-C3; en 8 casos usa otra cara de referencia (misma información).
- No acota el espesor del ala (1–1,5 mm) ni las posiciones intermedias de chaflanes y escalones pequeños: son planos para el cliente, no de taller. Las reglas sí lo acotarían (44 longitudes de más, 17 de ellas en la boquilla 179.537, de forma compleja).
- Trata casos que las reglas no cubren: Ø de los extremos de un cono (4), entrecaras de hexágono «SW 17», contorno cuadrado «□66,8» y separación de taladros en cuadrado «□50,8» en lugar de la circunferencia de taladros, espesor de pared, y la designación de rosca «G 1/4"» en lugar del Ø.
- A veces acota un Ø como cota lineal sin símbolo (6 casos).

**Colocación (E-035).** Una revisión visual de los planos (`experiments/referencias_externas/colocacion.md`) muestra que coinciden el apilado por magnitud de los Ø y de las longitudes y las longitudes en paralelo desde una cara. Difieren cuatro decisiones: el delineante coloca cada Ø junto al extremo de la pieza donde está su elemento (el generador, todos a un lado del corte); escribe el texto alineado con la línea de cota (el generador, horizontal en Ø y radios); pone a veces cotas en huecos interiores del corte (el QA del generador lo prohíbe); y añade una vista isométrica. No se cambia el generador hasta consultarlo con el tutor (`docs/DUDAS_TUTOR.md`).

La conclusión es doble: las reglas de bridas y casquillos coinciden con la práctica del delineante en lo esencial (qué se acota y desde dónde), y la comparación señala qué falta para piezas reales (conos, hexágonos, contornos cuadrados, roscas) y qué sobra en un plano para cliente. El emparejamiento por valor puede confundir dos cotas de igual valor (por ejemplo, el «44» de 179.537 puede ser un Ø o una longitud); es una limitación aceptada para esta escala.

**Ampliación de las fuentes (E-036).** Leister solo cubre piezas de revolución. Para ejes, placas, soportes y bloques se buscaron fuentes gratuitas con pares 3D ↔ plano. De cada una se comprobaron el enlace, el contenido y la licencia. Para calificarlas se escribió un inventario automático (`inventario_externo.py`), que mide en cada archivo lo que decide si sirve:

- en los STEP, la unidad, el número de sólidos y si traen PMI semántica;
- en los PDF, si el texto se puede extraer o está dibujado con trazos.

| Fuente | Contenido | Licencia | Pares útiles |
|---|---|---|---|
| NIST MBE PMI | 11 piezas mecanizadas con GD&T: placas, bloques, caja, tapa, soporte de chapa y disco | Dominio público | 11 MBD-PMI |
| Precious Plastic | Máquinas de reciclaje de plástico de código abierto: STEP y plano por pieza | CC BY-SA 4.0 (documentación) | 104 GOLD-A (E-037) |
| Inventor Sample Files 2022 | Piezas y planos nativos de Inventor | Uso personal no comercial, sin modificar ni redistribuir | 11 GOLD-A |
| SOLIDWORKS Model Mania | Planos de concurso (2001-2025), sin 3D | Uso no comercial | 21 SOLO-PLANO |

Hacía falta ampliar la escala de grados con tres nuevos:

- **GOLD-B:** plano con valores, pero con el texto en trazos o en imagen;
- **MBD-PMI:** modelo con cotas y tolerancias semánticas, sin plano ortográfico;
- **SOLO-PLANO:** plano humano sin 3D.

Las láminas del NIST resultaron ser vistas isométricas anotadas (Figura 1) y no planos de vistas. Su STEP AP242, en cambio, enlaza cada cota con su cara, el mismo papel que el enlace N1 de `pieza.json`. Sirven, por tanto, para comparar qué se acota, no dónde se coloca.

Los planos del Shredder Pro de Precious Plastic siguen las convenciones del TFG: primer diedro, mm y tolerancias generales ISO 2768. Su eje de cuchillas (tramo hexagonal con entrecaras, muñones con ajuste g6, chavetero en corte y roscas en detalle) cubre dos de los huecos de las reglas: las entrecaras y la rosca por designación. Las piezas de chapa cortada por láser, en cambio, apenas llevan cotas porque las define el DXF, y no sirven como referencia de acotación.

Se descartó McMaster-Carr: sus condiciones limitan los modelos a decidir una compra y prohíben guardar copias. También se descartaron los planos generados automáticamente desde el 3D, que no reflejan decisiones humanas. La guía de qué formatos buscar está en `dataset/externo/README.md`.

**Revisión en Inventor (E-037).** Como con Leister, cada modelo se abrió en Inventor sin guardarlo. Para cada uno se midieron la unidad y la caja, y se comparó la caja con las cotas de su plano. El proceso se automatizó con un script sobre la API de Inventor:

- 128 modelos se inspeccionaron en 13 minutos, sin errores.
- De los 102 STEP de Precious Plastic que tienen plano en PDF, 76 coinciden con él (con la caja ajustada de E-038).
- Los 26 restantes son, casi todos, formas cuyo contorno no se acota como caja: engranajes, cuchillas, mallas y chapas con el espesor en el cajetín.

El 3D del Extrusion Pro solo existía como un conjunto de 161 piezas. El mismo script exportó las 20 piezas que tienen plano, y los pares del Extrusion Pro pasaron de 6 a 26. Entre ellas está un eje con alojamiento H9, apoyo g9 y chavetero, que coincide con su plano.

Las fichas quedan completas:

- **NIST:** unidades (unas piezas en mm, otras en pulgadas) y familias: placas, bloques y carcasas, un soporte de chapa, una brida y un disco.
- **Model Mania:** todo en tercer diedro y mm. Sirven sobre todo para soportes y bloques, las familias con menos referencias.
- **Autodesk:** de sus 37 planos nativos, 10 son planos de pieza acotados y útiles como pares: una placa, dos placas y dos insertos de molde, tres soportes de chapa y dos carcasas. El autor descargó el paquete a mano, porque las condiciones de la web prohíben descargarlo con robots, y solo se publican resultados agregados.

**Dos correcciones de medida (E-038).** La revisión destapó dos fallos en las herramientas de medida.

- **Cotas por coordenadas y hojas.** El lector de planos reutilizado solo contaba las cotas generales y la huella solo miraba la primera hoja. Por eso, en un inserto de molde contaba 4 cotas cuando el plano tiene 21.
  - El lector lee ahora también las cotas por coordenadas, como lineales, y la huella añade las demás hojas.
  - En los 37 planos de Autodesk hay 190 cotas por coordenadas frente a 288 generales: el 40 % era invisible.
  - Ahora la huella cuenta exactamente las cotas de los 10 planos útiles.
  - El generador no crea cotas por coordenadas y sus planos tienen una sola hoja. Una muestra de las cinco familias confirma que su medida no cambia.
- **Caja ajustada.** La caja rápida de Inventor se infla con las superficies B-spline. El husillo daba 792,3 × 37 mm frente a 790 × Ø30 en el plano. Con la caja ajustada a las facetas del sólido mide 790 × 29,7 y coincide.

![Lámina del caso de prueba CTC-01 del NIST (dominio público): vista isométrica del modelo con cotas y tolerancias; no es un plano de vistas y el texto de las cotas está dibujado con trazos.](img/2026-10-06_nist_ctc01_mbd.png)

### Comparación con planos de taller: ejes y discos (E-039)

La comparación de E-034 se repitió con los planos de taller de Precious Plastic y, por primera vez, con ejes. Se usaron todas las piezas de revolución de los pares validados, elegidas automáticamente: 12 ejes y 20 discos (bridas, separadores y casquillos). Quedaron fuera el husillo de extrusión, cuya superficie helicoidal no tratan las reglas, y las piezas que no son de revolución completa.

Las reglas para cada geometría son:

- **ejes:** R-E2 a R-E6 (Ø de cada tramo, longitudes desde una cara, chaflanes y chavetero);
- **discos:** R-B2b, R-B5 y R-C2 a R-C4;
- **taladros:** R-B4.

Como R-E3 mide «desde la cara izquierda», que depende de cómo se dibuje la pieza, cada pieza se compara desde sus dos extremos y se toma el que explica más cotas.

Para leer estos planos hizo falta un extractor propio, porque SolidWorks no exporta el símbolo Ø como texto sino como un trazo junto al número. Además hubo que descartar las tolerancias, que aparecen como números sueltos, y reconocer los ajustes, los radios y las notas.

| Medida | Leister (cliente, E-034/E-035) | Precious Plastic (taller, E-039) |
|---|---|---|
| Planos | 13 (bridas y casquillos) | 32 (12 ejes, 20 discos) |
| Cotas del delineante / de las reglas | 84 / 123 | 243 / 229 |
| Lo que acota el delineante y reproducen las reglas | 70 % (87 % con formas equivalentes) | 70 % (86 %) |
| Lo que acotarían las reglas y acota el delineante (por filas) | 48 % | 74 % (66 % en cotas distintas; 70 % con equivalentes) |

Por familias, los discos coinciden más (76 % y 78 %) que los ejes (63 % y 53 %).

**Lectura.** Las reglas reproducen la misma parte de lo que acota el delineante en las dos fuentes. En cambio, en los planos de taller el delineante pone muchas más cotas de las que propondrían las reglas: el 74 %, frente al 48 % de Leister. La diferencia con Leister se debía, sobre todo, a que eran planos para el cliente. Es un argumento a favor de que el objetivo del generador sea el plano de taller completo (duda 4 para el tutor).

Las diferencias se reparten en dos grupos:

- **Misma información con otra forma** (39 cotas):
  - longitudes en cadena desde otro escalón;
  - Ø dados como radio, sobre todo los de los agujeros;
  - Ø sin símbolo;
  - el chavetero situado y medido por los centros de sus extremos;
  - su profundidad dada como t1 en lugar de d − t1;
  - cotas desde el eje.
- **Casos que las reglas no tratan:**
  - entrecaras de ejes hexagonales y de agujeros hexagonales (10);
  - chaveteros interiores de cubos de engranajes y separadores (8);
  - radios de acuerdo (4).

Solo el 4 % de las cotas del delineante no se explica con la geometría. Lo que «sobra» en las reglas son, sobre todo:

- posiciones de gargantas y salidas de rosca que el delineante acota en detalles o en cadena;
- chaflanes que deja a la nota general;
- la longitud total del chavetero, cuando él da la distancia entre centros.

### Comparación con planos de placas (E-040)

Las placas son la mitad del dataset sintético, pero el comparador solo leía piezas de revolución. Se añadió un lector de piezas planas que obtiene del STEP:

- el espesor, el largo y el ancho, con la orientación de área mínima, porque algunas placas están giradas en su archivo;
- los taladros, que son los contornos interiores circulares de la cara de la placa. Así no se confunden con los alivios de esquina de las muescas de corte por láser;
- las ventanas y los radios del perfil.

Las reglas comparadas son las de placas del generador: R-P2 (L, W y situación de taladros y ventanas desde una esquina), R-P3 (Ø por nota), R-P5, R-P6 y R-P7. Cada placa se prueba desde sus cuatro esquinas.

| Placas de Precious Plastic | Planos | Lo humano que reproducen las reglas | Reglas distintas que acota el delineante |
|---|---|---|---|
| Chapa o corte por láser (ISO 2768-c) | 56 | 68 % | 28 % |
| Mecanizadas (ISO 2768-m) | 3 | 75 % | 56 % |
| Todas (incluida una sin tolerancia legible) | 60 | 67 % (78 % con formas equivalentes) | 30 % |

Lo que acota el delineante lo reproducen las reglas en la misma proporción que en ejes y bridas (alrededor del 70 %). Lo contrario no se cumple: en chapa de corte por láser el delineante **no sitúa los taladros ni las ventanas**, porque la geometría la define el archivo de corte (DXF) y el plano solo da el largo, el ancho, el espesor y alguna distancia entre centros. Es un tipo de plano distinto del de taller. Por eso «sobran» en las reglas la situación de 148 taladros y 100 ventanas.

Las tres placas mecanizadas dan el 56 %, en línea con los ejes y discos de taller, pero son pocas para concluir.

**Placas mecanizadas de Autodesk (E-041).** Se añadieron la placa vertical y dos placas de molde de los Inventor Sample Files. Sus cotas se leyeron directamente de los planos nativos por la API de Inventor (valor de modelo y tipo de cada cota), junto con las tablas de taladros. Solo se publican resultados agregados, como piden las condiciones de Autodesk.

De sus 104 cotas, solo el 28 % coincide literalmente con las reglas, pero el 86 % da la misma información de otra forma:

- distancias entre taladros;
- situación desde el eje de simetría, incluida una tabla de taladros con el origen en el centro de la placa;
- colisos situados por su centro.

La diferencia no está en qué se acota sino en **desde dónde**: R-P2 sitúa cada taladro desde una esquina, y el delineante, en piezas simétricas, desde el centro o mediante una tabla de taladros.

La comparación también detectó una discrepancia en la propia fuente: en tres placas de la tolva el plano indica 2 mm de espesor y el modelo, 1,5 mm.

### Piezas del NIST: PMI semántica frente a la geometría y las reglas (E-042)

Las piezas del NIST no tienen plano de vistas, pero su STEP AP242 lleva las cotas como PMI semántica: cada cota es una entidad de tamaño (Ø, radio, espesor) o de situación (distancia entre dos elementos) enlazada a las caras que mide. Se escribió un lector de esa PMI. Detalles que hubo que resolver:

- cada medida lleva su propia unidad: en tres piezas (CTC-03, FTC-06 y FTC-09) hay cotas en pulgadas dentro de un modelo en mm;
- el valor puede ser nominal o venir solo como límites superior e inferior;
- las tolerancias geométricas son entidades complejas que incluyen su supertipo. Contarlas por aparición las duplicaba.

| PMI de las 11 piezas FTC/CTC | Nº |
|---|---|
| Cotas de tamaño (93 de ellas, Ø) | 102 |
| Cotas de situación | 41 |
| Cotas angulares | 2 |
| Tolerancias geométricas (94 de posición, 70 de perfil de superficie) | 221 |
| Tolerancias dimensionales (±) | 122 |
| Datums | 78 |

Se comprobó qué elemento de la geometría mide cada cota. Explican 139 de las 142 cotas comparables (98 %):

- Ø y radios de cilindros y redondeos;
- distancias entre planos, entre ejes y planos y entre ejes;
- tres Ø nominales de rosca M3, cuyo modelo tiene el Ø de núcleo (2,459 mm).

Solo 3 de las 11 piezas encajan en las familias del generador. En la placa de chapa FTC-09 coinciden con las reglas 14 de sus 22 cotas (64 %): los Ø de los taladros, dos situaciones y las dimensiones de las ventanas. En el disco FTC-11 coinciden 3 de 6. La brida CTC-05 está en pulgadas y no se comparó. Las otras ocho son bloques, carcasas y un soporte de chapa plegada.

Estas piezas no sirven, por tanto, para medir el estilo de colocación. Sí muestran qué se especifica en una definición basada en el modelo (MBD):

- sobre todo Ø, el 64 % de las cotas;
- pocas cotas de situación (41), frente a 94 tolerancias de posición referidas a datums.

El generador no produce tolerancias geométricas, y queda como trabajo futuro.

### Colocación de las cotas: vista y lado (E-043)

Para medir dónde se coloca cada cota se usó la huella, que lee con el mismo extractor los planos sintéticos y los nativos de Inventor. Al revisarla apareció una limitación del código reutilizado: atribuye cada cota a la vista que contiene el origen de su texto, y una cota bien colocada tiene el texto **fuera** de la vista. Por eso casi ninguna cota quedaba atribuida, y la métrica del QA «distancia del texto a su vista» valía 0 en 239 de los 240 planos.

Se añadió a la huella un bloque de colocación que atribuye la vista por los **anclajes** de la cota, que están sobre la geometría, y clasifica el lado según dónde queda el texto respecto al rectángulo de la vista. La clasificación se comprobó a mano en un plano de eje.

| Grupo | Planos | Cotas | Cotas por vista | Dentro | Arriba | Abajo | Izquierda | Derecha |
|---|---|---|---|---|---|---|---|---|
| Sintéticos (todas las familias) | 240 | 2.353 | 5,0 | 16 % | 32 % | 16 % | 17 % | 19 % |
| Sintéticos: placas | 80 | 839 | 5,2 | 11 % | 34 % | 11 % | 18 % | 27 % |
| Autodesk: planos de pieza | 11 | 236 | 5,4 | 21 % | 9 % | 22 % | 19 % | 29 % |
| Autodesk: placas mecanizadas | 3 | 56 | 5,7 | 5 % | 11 % | 30 % | 12 % | 41 % |

«Dentro» significa dentro del rectángulo envolvente de la vista: incluye los huecos junto a escalones o en el interior de un contorno, como los Ø escritos dentro de un eje, y no implica que el texto pise la geometría.

La densidad de cotas por vista es parecida. Difieren dos cosas:

- **El lado.** Los planos de Autodesk colocan el texto sobre todo abajo y a la derecha. La norma del generador declara preferentes esos mismos lados, pero con la excepción de que haya una vista vecina. En sus composiciones el corte o la vista lateral suelen ir debajo de la principal, así que usa más el lado de arriba.
- **Las vistas.** El 64 % de los planos de Autodesk incluye una isométrica, y usan 7 vistas de detalle. El generador no pone ni lo uno ni lo otro, igual que se vio en Leister.

La muestra es pequeña y de un solo origen. Indica una tendencia, no una regla.

## Primeros modelos de aprendizaje automático (Fase 6)

Se entrenaron modelos pequeños para las decisiones del plan con las 240 piezas:

- validación cruzada agrupada por pieza (5 pliegues);
- rasgos geométricos sin el texto de las reglas;
- comparación con líneas base.

| Decisión | Línea base | Árbol de decisión | XGBoost |
|---|---|---|---|
| 1. ¿Necesita cota? (placas; PR-AUC / F1) | regla «desde el canto»: F1 0,979 | 1,0 / 1,0 | 0,984 / 0,992 |
| 2. Tipo de cota (exactitud) | mayoritaria 0,646 | 0,978 | 0,995 |
| 3. Vista (exactitud) | mayoritaria 0,346 | 0,941 | 0,945 |
| 4. Importancia (exactitud) | mayoritaria 0,47 | 0,987 | 0,996 |
| Lado de colocación, estilo (exactitud / F1 macro) | mayoritaria 0,668 | 0,89 / 0,69 | 0,897 / 0,709 |

**Interpretación.** Con datos sintéticos los modelos **reaprenden las reglas del generador**. El árbol del Modelo 1 reencuentra por sí solo «se acota desde el canto de origen», con su excepción en la cajera. El circuito de datos, entrenamiento y evaluación queda **verificado**, pero estas cifras no miden calidad profesional. El lado de colocación es la decisión más difícil, porque depende de la composición de la hoja, que no está entre los rasgos. Es precisamente una decisión de estilo (nivel C), que solo podrán enseñar los planos de referencia.

La Figura 2 muestra la placa PLA-S-0001 con v0.9: las líneas auxiliares de las columnas de taladros parten de la fila inferior y cruzan toda la placa. La Figura 3 muestra el resultado de v1.0 en una placa que además cambia de composición.

![Placa PLA-S-0001 generada con v0.9: las líneas auxiliares de la serie superior atraviesan la placa desde la fila inferior de taladros.](img/2026-09-30_v09_PLA-S-0001.png)

![Placa PLA-S-0074 con v1.0: la vista lateral a la derecha permite escala 1:1 (antes, 1:2), las series van en el lado preferente y el texto del Ø, horizontal, queda en un hueco sin líneas.](img/2026-10-06_v10_PLA-S-0074_composicion.png)

## Incidencias de los validadores

La comparación A/B reveló que el analizador reutilizado produce **falsos positivos**. Se verificaron por separado antes de descartarlos:

| Aviso del analizador | Causa real | Verificación |
|---|---|---|
| Taladro «sin acotar» | Está definido por la nota «N× Ø», que es la práctica ISO para elementos repetidos | La nota cubre ese diámetro (±0,1 mm; en roscas, el Ø de la tabla de roscas) |
| Diámetro «sin acotar» en la vista circular | Se acota con una cota lineal Ø en la vista longitudinal o en el corte, práctica válida en piezas de revolución | Existe una cota Ø o M de ese valor en el plano |
| «Jerarquía invertida» en series (de 9 a 31 planos en placas) | El analizador mide la profundidad de cada cota respecto a sus anclajes, que en v1.0 están a distinta altura | Ordenadas por posición absoluta, **0 de 160 series** están invertidas |

| Texto de cota «sobre geometría» en Ø y radios | El analizador usa la caja del texto alineada con los ejes; en un texto en diagonal es mucho mayor que el texto | Con la caja orientada del texto no toca nada |

**La revisión humana encontró lo que no veía ningún control automático.** Al comparar planos a simple vista, el autor señaló un texto de cota sobre la línea auxiliar de otra cota, un caso que no comprobaba ningún validador; se convirtió en la regla dura R-G3. Más tarde, una regla de colocación que el control puntuaba con 100 resultó peor al mirar los planos (una directriz cruzaba el texto de un símbolo de rugosidad) y se retiró. **La puntuación automática no sustituye a mirar el plano.**

Además, el primer intento de usar el optimizador reutilizado **empeoró** la calidad de 90 a 82, porque su configuración estaba calibrada para el estilo de otra empresa (capítulo 5). Estas incidencias respaldan la decisión de validar en tres niveles independientes (capítulo 4).

## Evaluación humana a ciegas (preparada)

El kit del validador C está listo (`src/drawing_ai/validation/evaluacion_ciega.py`):

- pares de planos anónimos en orden aleatorio, con la clave guardada aparte;
- una hoja de evaluación con preferencia, correcciones por tipo y aceptación;
- análisis con α de Krippendorff, validado con el ejemplo publicado por su autor (α = 0,743).

Hay un primer kit de 12 casos que compara v0.9 y v1.0 (`output/evaluacion_ciega_v09_v10`).

[PENDIENTE: resultados con 2–3 evaluadores.]
