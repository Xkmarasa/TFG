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

Las láminas del NIST resultaron ser vistas isométricas anotadas (Figura 8) y no planos de vistas. Su STEP AP242, en cambio, enlaza cada cota con su cara, el mismo papel que el enlace N1 de `pieza.json`. Sirven, por tanto, para comparar qué se acota, no dónde se coloca.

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
- **Las vistas.** El 64 % de los planos de Autodesk incluye una isométrica, y usan 7 vistas de detalle. El generador no ponía ni lo uno ni lo otro, igual que se vio en Leister; desde E-077 la isométrica es una opción del perfil de estilo.

La muestra es pequeña y de un solo origen. Indica una tendencia, no una regla.

## Informe de justificación de los 240 planos (E-045)

Se generó el informe de justificación de cada plano del dataset, descrito en el capítulo 5.

- Las 3.145 cotas tienen su valor medido en el modelo y su regla.
- 235 planos salen «Sin incidencias graves».
- 5 salen «Revisar»: BRI-S-0011, EJE-S-0034, PLA-S-0050, PLA-S-0059 y PLA-S-0068. Son los mismos que ya tenían un texto sobre una línea (E-031), así que el informe coincide con el control de calidad.
- Ninguna de las 38 reglas tiene todavía el apartado de la norma contrastado. Es la tarea A4 del autor. [PENDIENTE: contraste de las reglas con el texto de las normas UNE en AENORmás.]

Cada aviso del control de calidad aparece junto a la cota a la que afecta. Por ejemplo, en EJE-S-0001 las líneas auxiliares largas de la serie de longitudes.

El asistente que explica el informe (E-123) pasa sus 6 pruebas con un servidor simulado, que comprueban sobre todo que se detectan las reglas y las cifras que no vienen del informe. Su calidad como explicación no está medida. [PENDIENTE: comparar los modelos con casos guardados y una forma de puntuar las respuestas; la comparación del 2026-12-09 no guardó sus casos.] (`experiments/informe_justificacion/E-123_asistente_local.md`)

## Perfil de estilo (E-046)

**A/B del perfil por defecto frente a v1.0.** Se regeneraron los 240 planos con las mismas semillas y se midieron con el mismo control de calidad. Los 240 quedaron iguales: la puntuación y las incidencias de cada categoría coinciden. El cambio se adoptó.

**Un perfil distinto.** Se generaron 40 planos con un perfil de ejemplo, inventado para la prueba: filas a 10 y 7 mm, series horizontales arriba, texto de Ø alineado, ISO 2768-f y Ra 6,3.

| Familia | Planos | Perfil por defecto | Perfil de ejemplo | Mejor / igual / peor |
|---|---|---|---|---|
| Bridas | 10 | 100,0 | 100,0 | 0 / 10 / 0 |
| Placas | 20 | 99,9 | 99,9 | 1 / 18 / 1 |
| Ejes | 10 | 99,4 | 98,9 | 0 / 9 / 1 |

El estilo cambia sin que cambie la acotación, y la calidad se mantiene en 38 de los 40 planos. En un eje la regla de legibilidad no se cumple: con filas más juntas, el optimizador lleva un Ø a la zona de la serie de longitudes y la reparación no encuentra una posición libre dentro de su radio de búsqueda. La garantía que se busca es que la regla se cumpla con cualquier perfil, así que esta limitación se trata a continuación.

**Reparación en dos fases (E-049).** Para que la regla se cumpla con cualquier perfil, la reparación tiene ahora una segunda fase. Busca más lejos y en diagonal, y solo actúa cuando la primera no ha dejado la cota limpia. Así los planos que ya se reparaban no cambian. Resultados:

- **Perfil por defecto (240 planos):** 1 mejor, 239 iguales y ninguno peor. Los planos con un texto sobre una línea pasan de 5 a 4. En los 4 que quedan, lo que se cruza es una línea auxiliar con el texto de una nota, y hay que mover la nota, no la cota.
- **Perfil de ejemplo:** el eje que fallaba sube de 95 a 100. En los 40 planos probados ya no queda ningún texto sobre una línea.

**Etapa 2 de la migración (E-047).** Las filas de ejes, bridas, casquillos y escuadras pasaron a salir del perfil. Con el perfil por defecto, los 160 planos de esas familias quedaron iguales. Con el de ejemplo, sus filas se acercan y la puntuación no cambia frente a la del perfil por defecto en ninguna de las cuatro familias.

**Isométrica del perfil (E-077).** Se generaron 40 planos (8 por familia) con el perfil por defecto y con un perfil que solo añade la isométrica, con las mismas semillas (`experiments/perfil_estilo/AB_isometrica.md`):

- la isométrica se pone en los 40;
- las cotas son idénticas en los 40 (valor y posición del texto) y el control da la misma puntuación en todos (99,1 de media en los dos casos);
- en 4 planos la esquina pedida estaba ocupada y la vista va al hueco libre más cercano;
- el revisor da los mismos errores, avisos y cotas que faltan con y sin isométrica.

La primera versión, con escalas solo de la serie normalizada, la ponía en 18 de los 40: entre 1:2 y 1:5 no hay término medio. Del estilo de los 40 planos con isométrica se aprende exactamente el perfil usado, con confianza alta, y del de los 40 sin ella, que no se pone. En los 11 planos de pieza de Autodesk (en local, solo investigación), 7 llevan isométrica, todas en la mitad derecha y 6 sombreadas: el perfil aprendido la pide con confianza media, y la esquina y la escala salen con confianza baja porque los planos no coinciden entre sí.

**El lado del perfil en todas las familias (E-098).** Con el perfil por defecto, las 280 piezas salen iguales que antes: mismas posiciones y misma puntuación. Con un perfil que pide el lado de la norma (horizontales debajo, verticales a la derecha) en todas las familias, el lado cambia en 103 de los 110 planos de bridas, casquillos y escuadras. Mejoran 4, el resto queda igual y ninguno empeora (`experiments/perfil_estilo/AB_lados_todas_familias.md`). Hicieron falta cuatro intentos. En la primera versión, la reparación metía los Ø de la brida dentro del corte, y los espesores pisaban la etiqueta «A-A». En los casquillos, las auxiliares cruzaban la pieza. En la segunda versión de la brida el control no veía nada, pero en la revisión a ojo una auxiliar cruzaba todo el corte. En la tercera, con el corte por dos taladros, la serie caía dentro de la pieza, como le pasa arriba a la de v1.0. Del estilo de esos planos se recupera el lado usado en las escuadras, con confianza alta. En bridas y casquillos el extractor de estilo no lee ninguna cota de una vista en corte, así que no aporta evidencias. Leerlas con los anclajes de las auxiliares dibujadas (E-100) da 2,3 veces más evidencias, y con ellas se aprende bien un lado que antes salía mal. Pero el revisor pasa de 0 a 13 falsas desviaciones de estilo en 60 planos limpios. La causa está en las series encajadas entre su vista y otra vista vecina, como la de debajo del eje junto al corte, cuyas filas impone el hueco y no el estilo. Además, la evaluación inyectaba el defecto de «primera fila» justo en esa serie. Con esas series fuera del aprendizaje y del revisor, como ya lo estaban para el lado, y con la inyección en una serie de estilo (E-105), el revisor detecta los 45 defectos de «primera fila», frente a 18 con el extractor de antes, sin ninguna falsa desviación en los 60 planos limpios. El aprendizaje del lado mejora donde salía mal (perfil de ejemplo: del 33 % al 100 % con 20 planos) y apenas cambia en los planos humanos de Autodesk (`experiments/estilo/E-105_estilo_de_cortes_y_series_encajadas.md`).

## Aprendizaje del perfil de estilo (E-050)

Para validar el aprendizaje hace falta conocer el estilo verdadero, así que se usaron tres perfiles conocidos con planos sintéticos de las cinco familias:

- el de la versión 1.0 (240 planos);
- el de ejemplo (60);
- uno «holgado» con filas más separadas y verticales a la izquierda (50).

Se aprendió el perfil a partir de N planos elegidos al azar, con 30 repeticiones por N, y se comparó con el verdadero.

- **Con todos los planos,** los tres perfiles se recuperan exactamente.
- **Texto radial, tolerancia y rugosidad generales:** se aciertan desde el primer plano.
- **Filas:** error medio de 0,1–0,2 mm con 10 planos y exactas con 20.
- **Lado preferente:** necesita más planos cuando se mezclan familias. En bridas, casquillos y escuadras el lado todavía lo decide la composición de la familia y no el perfil, así que esos planos no son evidencia del lado.

Con las placas, la familia en la que el perfil decide toda la colocación:

| Perfil | Planos | N = 1 | N = 3 | N = 10 |
|---|---|---|---|---|
| v1.0 | 80 | paso con 1,9 mm de error | paso con 0,3 mm de error | exacto |
| Ejemplo | 20 | lado de las horizontales en el 27 % | lado de las horizontales en el 80 % | exacto |
| Holgado | 10 | lado de las verticales en el 93 % | exacto | exacto |

**Con unos 10 planos de una familia que sigue el perfil, el estilo se reproduce exactamente.** Es el orden de magnitud que puede aportar una empresa, y la confianza de cada parámetro indica cuándo faltan evidencias. Estos resultados son con perfiles generados. Como primera prueba con planos humanos, se aplicó a los 11 planos de pieza de los ejemplos de Autodesk (solo en local, y aquí en agregado):

- el texto horizontal de los Ø se aprende con confianza alta (10 de 11 planos);
- las filas salen con confianza baja: la separación entre filas va de 4 a 16 mm;
- no hay evidencias de tolerancia ni de rugosidad generales, porque son planos ANSI.

Un delineante es mucho menos regular que un perfil generado, y la confianza lo refleja. [PENDIENTE: validar con planos de un autor o de una empresa, separados por autor (duda 11).]

**¿Vale la confianza? (V11, E-065).** Con los mismos perfiles conocidos, se anotó el nivel de confianza y el acierto de cada parámetro aprendido a partir de 1 a 20 planos (3.150 parámetros). Un parámetro numérico acierta si se desvía 0,5 mm o menos:

| Confianza | Parámetros | Aciertos |
|---|---|---|
| Baja | 1.051 | 75,0 % |
| Media | 861 | 96,2 % |
| Alta | 1.238 | 99,9 % |

Los niveles significan lo que dicen. Revisando solo los parámetros de confianza baja, un tercio del total, se cazan unos 9 de cada 10 errores.

## Planos de piezas leídas de su geometría (E-051, E-052, E-056, E-057, E-059 a E-062)

- **Ejes sintéticos.** El lector recupera exactamente los parámetros de los 50 ejes, comparados con los de su `pieza.json` (±0,01 mm). Los planos hechos desde la lectura coinciden con los originales, salvo el símbolo de rugosidad del asiento con ajuste: el ajuste h6 no está en la geometría y se añade al revisar. Su puntuación es igual o mejor en los 50.
- **Casquillos (E-052).** Se añadió la lectura de casquillos y tubos. Recupera exactamente los 20 casquillos sintéticos, y sus planos desde la lectura son iguales a los originales.
- **Placas (E-056).** Lee exactamente 66 de las 80 placas sintéticas. Las otras 14 solo difieren en la broca de los taladros roscados, porque la tabla de roscas de Inventor da 6,75 y 10,25 mm para M8 y M12 donde el generador usa 6,8 y 10,2. Los 80 planos hechos desde la lectura son iguales a los originales.
- **Bridas (E-059).** Lee exactamente las 50 bridas sintéticas, y sus 50 planos desde la lectura son iguales a los originales.
- **Escuadras (E-062).** Lee exactamente las 40 escuadras sintéticas, y sus 40 planos desde la lectura son iguales a los originales. Con ello, la detección acierta la familia de las 240 piezas sintéticas.
- **Piezas reales.** Se probó con las 12 piezas de revolución de Precious Plastic, leídas con las dos familias, y ninguna es un eje o un casquillo «de libro». El lector no inventa nada:
  - en 4 hace un plano sin elementos sin reconocer: dos varillas, un tubo y un tubo largo al que le falta la longitud total;
  - en 7 hace el plano y lo marca «incompleto», con la lista de lo que no reconoce (agujeros, entrecaras, superficies libres);
  - en 1 falla.
  - Un STEP no trae las roscas: las varillas M12 salen como Ø12, y el informe lo avisa.
- **El eje de acoplamiento** se lee bien, incluido un chavetero que no está centrado en su tramo, y su plano sale con una puntuación de 100. En ese plano, el control de cada cota contra el modelo detecta que el chavetero mide 74,96 mm, no 75, y deja esa cota para revisarla.

El informe de justificación marca «Revisar» cuando falta una cota prevista o hay elementos sin reconocer. Así, de los 24 planos intentados (12 piezas con dos familias), solo 3 salen sin incidencias graves.

- **Placas reales.** Ninguna de las 25 placas de Precious Plastic encaja en la familia:
  - en 14, los taladros no forman una rejilla de 2 filas; 9 no tienen rejilla y 2 la tienen descentrada;
  - 23 tienen además caras inclinadas (pestañas, entallas o chaflanes).

  Son placas de chapa cortadas por láser, con contornos y taladros a medida. La familia sintética es demasiado estrecha para ellas: hace falta una placa general con taladros por coordenadas.
- **Detección de la familia (E-057).**
  - En las 240 piezas sintéticas, ejes, casquillos y placas se detectan todos en su familia.
  - Las escuadras quedan sin familia. Antes del lector de bridas (E-059), las bridas se leían como casquillos con valona, que geométricamente lo son, con sus taladros sin reconocer; ahora se detectan como bridas.
  - En 119 piezas reales de Precious Plastic, 10 se reconocen por completo: 7 casquillos y separadores, 2 varillas y 1 placa. Los planos automáticos de las 10 salen «ok», con una puntuación de QA de 96 a 100 y todas las cotas comprobadas en el modelo.
  - Otras 16 piezas se leen con elementos sin reconocer, y en algunas la familia es dudosa: por ejemplo, una escuadra leída como eje. El plano queda «incompleto» y lo señala.
- **Bridas reales (E-059).**
  - La brida del lado del motor de Precious Plastic y la brida de salida de Leister se leen por completo, y sus planos salen «ok» (QA 100 y 95).
  - Las tres bridas del cilindro de Precious Plastic tienen un chaflán en el agujero o en el cubo, que la familia no cubre: sus planos salen «incompletos».
  - Los adaptadores de boquilla de Leister, con agujeros escalonados, quedan sin familia.
  - En total, 11 de las 119 piezas reales de Precious Plastic se reconocen ya por completo.
- **Chaflán de la boca del agujero (E-102).** Las tres bridas del cilindro se leen ya por completo (chaflán de 3 mm) y sus planos salen «ok», con QA de 96 a 100 y la nota del chaflán comprobada. Las 50 bridas sintéticas, que no lo llevan, se leen igual de exactas y sus planos no cambian. Las piezas reales de Precious Plastic reconocidas por completo pasan de 20 a 23 de 119.

**Placa general (E-060).** Con las mismas semillas, las 80 placas en rejilla salen iguales que antes. Las 40 placas generales sintéticas salen «ok», con todas sus cotas comprobadas en el modelo. La lectura acierta la posición y la rosca de todos los taladros, y sus planos son iguales a los originales. La calidad depende del número de coordenadas distintas:

| Coordenadas distintas por eje | Placas | QA media | QA mínima |
|---|---|---|---|
| 3 o menos | 8 | 97,8 | 94 |
| 4–5 | 14 | 88,7 | 68 |
| 6–7 | 10 | 86,8 | 70 |
| 8 o más | 8 | 48,5 | 0 |

No hay errores, pero sí avisos de líneas que se cruzan: con muchos taladros dispersos, la acotación en paralelo deja de ser legible. Es el caso en que los delineantes usan una tabla de taladros o cotas por coordenadas. Ahora se hace el plano de las 25 placas reales: 1 «ok» y 24 «incompletas», porque su contorno tiene pestañas y entallas. Las de pocos taladros sacan de 88 a 100 de QA; las perforadas, de 0 a 54.

**Tabla de taladros (E-061).** Con las mismas semillas, la tabla sube la puntuación media de las 40 placas generales de 82,0 a 99,3: 32 mejoran, 8 quedan igual y ninguna empeora. Las 80 placas en rejilla no cambian. En las 25 placas reales, la media pasa de 81,3 a 96,7, con todas las filas de las tablas validadas en la vista. Además, se vio que muchos de los «taladros» de esas placas eran entallas semicirculares de las pestañas: ahora se informan como no reconocidas y el plano lo indica. Con la placa general, las piezas reales de Precious Plastic reconocidas por completo pasan de 11 a 20 de 119 (E-062).

**Conjuntos reales completos (E-111).** Se convirtieron a Inventor ocho conjuntos de terceros con licencia que permite el uso comercial: la caja MTC del NIST y siete máquinas de Precious Plastic, de 36 a 164 piezas distintas y hasta 658 apariciones. Todos se leen enteros, sin ninguna referencia que falte. En sus 532 piezas, 253 tienen familia y 95 se reconocen por completo, sobre todo placas, casquillos y ejes; las piezas de prueba del NIST, prismáticas, casi no encajan. Los planos automáticos de las 95 dan un control medio de 99,4. La revisión a ojo encontró 79 correctos y 13 con defectos que el control no ve: 12 chapas de corte láser con ventanas o entallas que el lector de placas no marca como no reconocidas, y una chapa de 1205 mm a escala 1:5 en A3 que pisa el cajetín (`experiments/lectura/conjuntos_licencia_comercial.md`).

Para un piloto, esto indica que hace falta:

- ampliar la familia con agujeros interiores y entrecaras (V5 y la familia casquillo);
- leer el ajuste o pedirlo al cliente;
- que el lector de placas marque los huecos no circulares y las entallas, y elegir la escala y el formato según el tamaño de la pieza (E-111; hecho en E-112).

**Planos de montaje (E-114).** Con los ocho conjuntos, el plano de montaje sale con control 100 en cuatro (la caja del NIST, a 1:2 en A3, y tres máquinas v2.0) y con elementos sin globo en los demás: componentes que no se ven en ninguna vista, como tuercas interiores o el acoplamiento de la trituradora Pro (control de 90 a 60). La revisión a ojo encuentra las vistas legibles, la lista sobre el cajetín y los globos sin solaparse ni cruzar sus directrices (`experiments/conjuntos/E-114_planos_de_montaje.md`).

Con los cortes para los componentes ocultos (E-115), ocho de los nueve planos (los ocho conjuntos y la copia del NIST sin tornillería) salen con control 100. La prensa de compresión, la prensa de láminas y la extrusora Pro pasan de 90, 90 y 80 a 100. La trituradora Pro pasa de 60 a 90: el corte por el eje del acoplamiento deja ver el acoplamiento, los casquillos cónicos y los separadores, pero no las tuercas de su soporte. El coste es el tiempo: de 6 a 113 s por plano, frente a 2 a 49 s en E-114 (`experiments/conjuntos/E-115_ocultos_isometrica_y_licencia.md`). En los planos de pieza solo cambia la letra de la línea de corte, que ya no lleva la hoja ni la zona: el A/B de las 280 piezas da el mismo control y las mismas posiciones.

Con el segundo corte (E-116), los nueve planos salen con control 100; la trituradora Pro llega a 15 globos de 15. Los tiempos de E-115 eran sobre todo del programa de investigación, que llama a Inventor desde fuera: con el mismo código y un conjunto propio de 30 piezas, el botón del producto, que corre dentro de Inventor, tarda 11,2 s, y el programa, 33,7 s (18,7 s con la poda del anclaje). El plano es el mismo en los tres casos (`experiments/conjuntos/E-116_tiempo_y_conjunto_propio.md`).

Con el conjunto de demostración (E-117), Inventor no encuentra interferencias entre sus 11 apariciones. Las seis piezas se leen enteras con su familia, y sus planos y el de montaje salen sin errores: control 100, salvo el del eje, 96. Faltan los ajustes que no están en la geometría, como en toda pieza leída. El A/B de los planos de pieza sintéticos da el mismo control, las mismas posiciones y el mismo texto (`experiments/conjuntos/E-117_conjunto_de_demostracion.md`).

Con la tornillería fuera de los cortes longitudinales (E-119), los nueve planos de montaje siguen con control 100 y todos sus globos. En los planos guardados, el corte B-B de la trituradora Pro deja de rayar sus 8 tornillos y tuercas, y el corte A-A de la prensa de láminas pasa de 48 componentes rayados a 24. Los que siguen rayados son tornillos cortados de través, como pide la norma (`experiments/conjuntos/E-119_tornilleria_y_cortes.md`). Con el mangón y la chaveta del conjunto de demostración (E-120), el botón del producto hace el plano con el corte por el eje en 3,1 s, sin rayar el eje ni la chaveta: es lo mismo que da el programa de investigación.

Con la separación entre norma y estilo (E-118), el A/B con los perfiles por defecto vuelve a dar planos idénticos. El producto recompilado pasa la prueba de sus cinco botones. El plano de montaje del conjunto de demostración tarda 1,5 s dentro de Inventor, y el informe que genera el producto incluye el registro de revisión.

**Arreglos tras la revisión a ojo (E-112).** El lector de placas informa ya como no reconocidos los huecos no circulares y las entallas: en las 120 placas sintéticas la lectura no cambia, y en las piezas de los conjuntos las reconocidas por completo pasan de 95 a 83. Las 12 que dejan de estarlo son exactamente las 12 que la revisión a ojo había encontrado con elementos sin acotar, y ninguna de las correctas cambia. Con las escalas 1:10 y 1:20, la chapa de 1205 mm cabe en A3; el control da ya un error si una vista se sale del marco o pisa el cajetín. Los dos casquillos de pared fina llevan su longitud total y el remache en pulgadas tiene plano (`experiments/lectura/E-112_placas_de_chapa_y_planos_de_piezas_reales.md`). Con las mismas semillas, las 280 piezas sintéticas salen iguales (todas las cotas en la misma posición y el mismo control), y la comprobación nueva de vistas no da ningún error en ellas.

**Chapas de corte láser (E-121).** Con 30 chapas propias generadas al azar (semilla 7), el lector reconoce todas las ventanas y colisos (65 de 65), las entallas y esquinas recortadas (49 de 49, 19 de ellas esquinas) y las 30 chapas por completo. Sus 30 planos salen «ok» con control 100, y el QA de investigación, también con 100. Antes de medir las cotas totales desde la esquina teórica, 8 de los 30 planos tenían las líneas del largo y del ancho cruzadas (control 98), y el QA daba por sin cota los radios que define la tabla (media 86,7). En las piezas de los ocho conjuntos reales, las reconocidas por completo pasan de 83 a 92: 9 de las 12 chapas que la revisión a ojo de E-111 había encontrado con huecos sin acotar se leen ya enteras, y ninguna pieza deja de estarlo. Las tres que quedan, las chapas laterales de la trituradora v2.0, son uniones por dientes: entre sus pestañas y el cuerpo quedan huecos escalonados, que el lector rechaza y sigue informando. Con las mismas semillas, las 280 piezas sintéticas salen iguales que antes (mismo control, todas las cotas en la misma posición y el mismo texto en los PDF): sus placas no tienen huecos. (`experiments/lectura/E-121_huecos_de_chapas_de_corte_laser.md`)

Con las esquinas escalonadas (E-122), las tres chapas laterales de la trituradora v2.0 se leen por completo y sus planos salen «ok», con control 100 y QA 100. En otras 30 chapas propias, ahora con 8 esquinas escalonadas, todo se lee y los 30 planos salen con control 100. La revisión a ojo encontró dos defectos que el control no mira, marcas que se pisaban entre sí o con el contorno, y se corrigieron. [PENDIENTE: detección en los ocho conjuntos reales y A/B de las 280 piezas sintéticas.] (`experiments/lectura/E-122_esquinas_escalonadas.md`)

## Primeros modelos de aprendizaje automático (E-029)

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

**Reconocimiento de elementos por caras (V9, E-053).** Es la segunda parte de la IA reorientada: reconocer, en la geometría de una pieza, qué elemento creó cada cara. Se entrenó un bosque aleatorio con 3.503 caras de las 240 piezas sintéticas. Las etiquetas salen de la función de Inventor que creó cada cara.

| Evaluación | Clase mayoritaria | Heurística por tipo de superficie | Bosque aleatorio |
|---|---|---|---|
| Por piezas (F1 macro) | 0,09 | 0,49 | 1,00 |
| Familia fuera: bridas / escuadras | — | 0,94 / 0,64 | 0,89 / 0,73 |
| Familia fuera: placas / ejes | — | 0,41 / 0,48 | 0,47 / 0,26 |

Dentro de las mismas familias el modelo es casi perfecto, pero generaliza poco a un tipo de pieza que no ha visto. Hay dos razones:

- algunas clases solo existen en una familia, como el chavetero y la ranura en los ejes;
- incluso con las clases vistas, el F1 se queda en 0,46–0,61.

Quitar descriptores no ayuda: el límite es la variedad de los datos sintéticos. En las piezas reales de Precious Plastic, la confianza del modelo baja donde la pieza no se parece a las sintéticas y señala las caras dudosas.

**Datos más variados (E-054, E-055).** Se probaron dos formas de dar variedad a los datos (capítulo 5). La tabla da, para cada familia dejada fuera del entrenamiento, el F1 medio de las clases que esa familia tiene:

| Familia de prueba | Heurística | Cuatro familias | Cuatro familias + aleatorias | Solo genéricas |
|---|---|---|---|---|
| Bridas | 0,94 | 0,89 | 0,92 | 0,94 |
| Casquillos | 1,00 | 1,00 | 0,98 | 0,93 |
| Ejes | 0,57 | 0,36 | 0,49 | 0,78 |
| Escuadras | 0,64 | 0,73 | 0,64 | 0,69 |
| Placas | 0,41 | 0,58 | 0,52 | 0,97 |
| **Media** | 0,71 | 0,71 | 0,71 | **0,86** |

Esta métrica no cuenta como clase aparte cada clase ajena que el modelo predice; esos errores ya bajan la exhaustividad de la clase verdadera. Los resultados con el F1 macro sobre todas las clases están en `experiments/ml_v9/`.

- **Piezas aleatorias (el modelo de una familia con elementos de otras).** La primera prueba daba F1 de 0,96 a 1,00 en ejes, escuadras y placas, pero era una fuga: las aleatorias construidas sobre la familia de prueba comparten su forma base. Sin ellas, la mejora desaparece.
- **Piezas genéricas (no parten de ninguna familia).** Un modelo entrenado solo con ellas, sin ver ninguna pieza de las familias, llega a una media de 0,86. Mejora mucho en ejes y placas, iguala en bridas y queda algo por debajo en casquillos y escuadras. Añadir las familias o las aleatorias apenas cambia el resultado.

Lo que generaliza es la variedad de la forma base, no la de los elementos sobre las mismas formas. Los errores que quedan son de tres tipos:

- **convenciones de etiquetado:** el agujero central de una brida está hecho en la propia revolución, así que su etiqueta es «base», pero el modelo lo ve como taladro;
- **formas parecidas:** el radio interior de las escuadras se confunde con el chavetero, y la cajera con el coliso;
- **elementos pequeños:** la ranura DIN 471 de los ejes (F1 0,28).

Dentro de las propias genéricas, la validación por piezas da un F1 de 0,80, por debajo del 1,00 de las familias: es una tarea más difícil y, por eso, más parecida a la de las piezas reales. Para las familias conocidas, los lectores con reglas siguen siendo la referencia. El clasificador es el camino para piezas genéricas, con la confianza para señalar las caras dudosas. [PENDIENTE: medir el acierto en piezas reales etiquetadas a mano.]

**Confianza y revisión (V11, E-058).** La confianza del modelo sirve para mandar a revisar lo dudoso también en familias que no ha visto. Se calibró con regresión isotónica usando solo piezas genéricas, y el error de calibración (ECE) bajó de 0,054 a 0,032. La tabla muestra qué pasa si se mandan a revisar las caras por debajo de un umbral de confianza calibrada (cinco familias, exactitud global 0,90):

| Umbral | Caras a revisar | Exactitud del resto | Errores que van a revisión |
|---|---|---|---|
| 0,6 | 10 % | 97,6 % | 68 % |
| 0,7 | 16 % | 98,8 % | 85 % |
| 0,8 | 21 % | 99,5 % | 95 % |
| 0,9 | 26 % | 99,8 % | 98 % |

Con umbral 0,8, una persona revisa una de cada cinco caras y casi todos los errores pasan por sus manos.

**Piezas reales (E-063).** En las piezas reales no hay etiquetas, porque un STEP no trae las funciones de Inventor. Pero en las piezas que su lector con reglas reconoce por completo, la lectura sabe qué es cada cara. Ese etiquetado coincide con el del generador en las 3.503 caras de las 240 piezas sintéticas, así que sirve de verdad «de plata». Con él se midió el clasificador en 202 caras de 23 piezas reales: 10 placas, 9 casquillos, 2 bridas y 2 varillas.

| Entrenamiento | Exactitud | F1 (clases presentes) | ECE |
|---|---|---|---|
| Solo genéricas | 0,72 | 0,90 | 0,117 |
| Genéricas + cinco familias | 0,75 | 0,94 | 0,107 |

Los chaflanes y los taladros se reconocen bien (F1 de 1,00 y 0,91). Los errores son caras base que el modelo toma por ranura o chavetero, y 45 de los 56 están en una sola chapa con un contorno de muchos lados pequeños. A las piezas genéricas les faltaban chapas finas con contorno poligonal. La confianza estaba peor calibrada que en las sintéticas: con umbral 0,8 todos los errores iban a revisión, pero a cambio de revisar la mitad de las caras.

**Chapas en el entrenamiento (E-064).** Se añadieron 200 chapas genéricas (capítulo 5):

| Entrenamiento | Exactitud en piezas reales | ECE | Caras a revisar (umbral 0,8) |
|---|---|---|---|
| Genéricas | 0,72 | 0,117 | 50 % |
| Genéricas + chapas | 0,94 | 0,043 | 14 % |
| Genéricas + chapas + cinco familias | 0,955 | 0,025 | 10 % |

En los tres casos, con umbral 0,8 todos los errores van a revisión. El precio es una pequeña pérdida con las familias sintéticas dejadas fuera: el F1 medio baja de 0,86 a 0,82, sobre todo en placas y casquillos. Un análisis posterior (E-104, `experiments/ml_v9/equilibrio_chapas.md`) dio dos resultados:
- **La cantidad no importa.** Con el 25 % de las chapas se gana ya todo en las piezas reales (0,94) y se pierde lo mismo en las familias; pesarlas menos solo cambia una cosa por otra.
- **La pérdida tiene dos causas.** En las placas, la etiqueta: los colisos de las chapas son de la clase «chavetero», y las caras de las cajeras se confunden con ellos (65 errores frente a 11). Con los colisos como clase propia, las placas vuelven a 0,96, pero las piezas reales bajan de 0,94 a 0,92. En los casquillos, los taladros de las chapas finas, que no se arreglan con la etiqueta.

No se cambió nada: harían falta rasgos que distingan un elemento pasante de uno ciego.

**Dos rasgos nuevos (E-106, E-107).** Se extrajeron de nuevo todas las caras con dos rasgos (`experiments/ml_v9/rasgos_cajera.md`):
- **Pasante o ciego (E-106).** Si la cara queda entre dos caras planas opuestas en la dirección más corta de la pieza. Solo, no cambia nada: los chaveteros de las piezas genéricas también son ciegos, como las cajeras.
- **Barrido de las aristas en arco (E-107).** De las caras de cajera confundidas, la mayoría eran los radios de las esquinas, parecidos a los extremos redondos de un chavetero. El barrido separa los 90° de una esquina de los 180° de un extremo.

Con genéricas, chapas y los dos rasgos:
- la media en las familias dejadas fuera sube de 0,82 a 0,87. La cajera de las placas pasa de 0,54 a 0,87, las placas de 0,88 a 0,96 y las escuadras de 0,69 a 0,91, porque su radio interior se reconoce ya;
- en las piezas reales, ahora 255 caras de 26 piezas con las bridas de E-102, la exactitud pasa de 0,949 a 0,937, unas 3 caras. Con umbral 0,8 siguen yendo a revisión todos los errores.

Se adoptaron los dos rasgos.

**El cilindro de referencia de «coaxial» (E-108).** En los casquillos seguían confundiéndose el agujero, que es «base», con un taladro. En una chapa no hay superficie exterior cilíndrica, así que el cilindro mayor era un taladro, y 187 de sus 470 caras de taladro salían «coaxiales», como el agujero de un casquillo. Con el mayor cilindro **convexo** como referencia, el entrenamiento con genéricas y chapas da 0,94 en las piezas reales (ECE 0,039, el 11 % de las caras a revisar con umbral 0,8 y todos los errores entre ellas) y 0,93 de media en las familias dejadas fuera: bridas 1,00, casquillos 0,93, escuadras 0,95, placas 0,96 y ejes 0,79. Las chapas ya no obligan a elegir entre las piezas reales y las familias (`experiments/ml_v9/cilindro_convexo.md`).

**Vecinas cilíndricas convexas y cóncavas (E-109).** En los ejes, 150 resaltes planos entre diámetros se predecían como taladro, porque se parecen al fondo o al escalón de un taladro de las piezas genéricas. Contar por separado las vecinas cilíndricas convexas y cóncavas los distingue. Con genéricas y chapas, las piezas reales pasan de 0,941 a 0,957 (ECE 0,025) y la media de las familias, de 0,926 a 0,934.

**Primer modelo versionado (E-113).** Desde E-113 cada versión del modelo queda guardada, con una ficha que da la huella de cada archivo de datos, la licencia con que se generaron y sus cifras, y una fila en un registro de versiones (`experiments/ml_v9/modelos/registro.md`). La v0.1 se entrena con todos los datos propios (15.522 caras de 840 piezas) y se evalúa con más piezas reales: a las 26 de antes se suman 58 de los conjuntos de E-111, sin repetir ninguna. En las 84 piezas (654 caras) acierta el 98,9 % de las caras, con ECE 0,025; con umbral 0,8 se revisa el 5 % y entre ellas están todos los errores. Con el protocolo de antes, la media en familias que no ha visto sigue en 0,93. Las piezas que se pueden etiquetar son las que su lector reconoce por completo, las sencillas de cada familia: la cifra no vale para piezas complejas. La v0.1 es de uso interno, porque sus datos se generaron con la licencia educativa. Para el producto importan las piezas reales. Las piezas que se pueden medir así son las sencillas; las complejas, que son las que más necesitan el clasificador, siguen sin verdad. [PENDIENTE: etiquetar a mano algunas piezas complejas.]

**Interpretación.** Con datos sintéticos los modelos **reaprenden las reglas del generador**. El árbol del Modelo 1 reencuentra por sí solo «se acota desde el canto de origen», con su excepción en la cajera. El circuito de datos, entrenamiento y evaluación queda **verificado**, pero estas cifras no miden calidad profesional. El lado de colocación es la decisión más difícil, porque depende de la composición de la hoja, que no está entre los rasgos. Es precisamente una decisión de estilo (nivel C), que solo podrán enseñar los planos de referencia.

La Figura 9 muestra la placa PLA-S-0001 con v0.9: las líneas auxiliares de las columnas de taladros parten de la fila inferior y cruzan toda la placa. La Figura 10 muestra el resultado de v1.0 en una placa que además cambia de composición.

![Placa PLA-S-0001 generada con v0.9: las líneas auxiliares de la serie superior atraviesan la placa desde la fila inferior de taladros.](img/2026-09-30_v09_PLA-S-0001.png)

![Placa PLA-S-0074 con v1.0: la vista lateral a la derecha permite escala 1:1 (antes, 1:2), las series van en el lado preferente y el texto del Ø, horizontal, queda en un hueco sin líneas.](img/2026-10-06_v10_PLA-S-0074_composicion.png)

## Colocación solo con código propio (E-067, E-068)

Sin el optimizador reutilizado, el producto coloca las cotas con el `Colocador`, la reparación y la resolución de cruces propias (capítulo 5). La comparación usa las mismas semillas y el mismo QA. Como el lector de la forma de las cotas se corrigió, el dataset v1.0 se volvió a medir con él sobre una copia, sin regenerarlo:

| Familia | Planos | QA v1.0 (optimizador reutilizado) | QA propio | Mejor / igual / peor | Planos con cruces | Textos sobre líneas |
|---|---|---|---|---|---|---|
| Bridas | 50 | 97,6 | 98,9 | 20 / 30 / 0 | 20 → 10 | 15 → 5 |
| Casquillos | 20 | 99,5 | 99,9 | 1 / 19 / 0 | 0 → 1 | 2 → 0 |
| Ejes | 50 | 92,8 | 98,8 | 39 / 11 / 0 | 36 → 3 | 53 → 9 |
| Escuadras | 40 | 98,9 | 98,9 | 0 / 40 / 0 | 4 → 4 | 0 → 0 |
| Placas | 80 | 98,1 | 99,7 | 29 / 51 / 0 | 30 → 3 | 5 → 3 |
| Placas generales | 40 | 97,7 | 99,4 | 20 / 20 / 0 | 22 → 4 | 1 → 1 |
| **Total** | **280** | **97,2** | **99,3** | **109 / 171 / 0** | **112 → 25** | **76 → 18** |

Con el lector corregido, v1.0 baja de las cifras publicadas antes (99,5 de media en las 240 piezas) a 97,2 en estos 280 planos. No es que los planos hayan cambiado: el lector antiguo no veía las auxiliares de muchas cotas, y con ellas los cruces y los textos que caían encima. La colocación propia queda por encima de v1.0 en todas las familias, salvo en las escuadras, donde las dos son iguales, y ningún plano empeora. Hay un efecto a revisar: en las bridas, los avisos de estilo de «jerarquía invertida» pasan de 1 a 11 planos y aparecen 2 solapes de texto, sin que baje ninguna puntuación. Los 2 solapes estaban en BRI-S-0004 y BRI-S-0007: la reparación movía el «Ø20 H7» encima del Ø180, que no estaba en la lista de cotas por reparar. Una segunda pasada que repara las cotas que han quedado con violaciones (E-086) los quita: en el A/B de los 280 planos en modo producto, esas dos bridas pasan de 88 a 98, las otras 278 no cambian (mismas posiciones y puntuación) y el control medio sube de 98,9 a 99,0. Por último, la reparación solo mueve cotas, así que un símbolo de rugosidad atravesado por una línea de cota quedaba así: era el error de 6 de los 7 ejes que aún tenían alguno (el «Ra 0,8» del asiento h6, bajo las cotas de la ranura). Rehacer el símbolo en otro punto libre de su arista (E-090) deja 5 de esos ejes en 100; en el A/B de los 280 planos mejoran 5, no cambian 275 y no empeora ninguno, y el control medio pasa de 99,0 a 99,3 (errores de 21 a 12). Hacer lo mismo con los símbolos con directriz (E-091) deja a 100 las tres bridas en las que las auxiliares del espesor atravesaban el «Ra 1,6» del agujero: mejoran 3, no cambian 277 y no empeora ninguno; control medio 99,5 y 7 errores en 280 planos. La revisión a ojo hizo falta: una primera versión también daba 0 planos peor según el control, pero empeoraba un casquillo por algo que el control no ve.

El propio instrumento también tenía un fallo. Las etiquetas de las líneas de corte se estimaban con una caja centrada en cada extremo, y medida su posición real en los PDF de los 280 planos de referencia, 16 planos tenían un texto o una línea de cota sobre una etiqueta (3 y 13): el control no veía ninguno y daba 3 falsas alarmas. Con las zonas medidas (E-092), el control detecta 9 de esos 16 sin ninguna falsa alarma; los 7 restantes son directrices de notas y prolongaciones de auxiliares, que el modelo de cotas aún no representa. La evaluación del revisor con defectos inyectados no cambia (97 %, 0 falsas alarmas). Generando con las zonas nuevas, los 3 ejes con un texto sobre la etiqueta quedan limpios y ningún plano empeora (medidos los dos lotes con el control nuevo, legibilidad media de 99,2 a 99,4). Las cifras de legibilidad de antes y después de E-092 no se pueden comparar entre sí, porque cambia el instrumento.

Lo mismo pasaba con los símbolos de rugosidad, cuya caja la API no da y se estimaba. Medida en 447 símbolos (E-093), y añadidas las etiquetas de vista, la verdad del PDF de los 280 planos de referencia era de 26 planos con un defecto que el control no veía: 9 casquillos con el símbolo sobre «A-A» y 19 planos con un texto sobre un símbolo, casi siempre la tolerancia del Ø h6 sobre el símbolo bajo el eje. El control nuevo marca 25 planos, de los que 23 son reales (92 %). La evaluación del revisor no cambia (97 %, sin falsas alarmas), y en los planos limpios encuentra 6 errores reales más. Generando con E-093 (los dos lotes medidos con el mismo control) mejoran 26 planos y ninguno empeora; los errores bajan de 39 a 7 y la legibilidad media pasa de 98,4 a 99,5. En el PDF, las etiquetas de vista pisadas pasan de 9 a 0 y los textos sobre un símbolo, de 19 a 2. [PENDIENTE: revisión visual de una muestra de planos por el autor.]

El modelo de cotas tampoco tenía las prolongaciones que dibuja Inventor: la de las auxiliares más allá de la línea de cota y la de la línea de cota hasta un texto exterior (E-094). Con ellas, el control ve 17 errores más en la referencia, todos reales: 4 auxiliares sobre una etiqueta de corte y 13 líneas del Ø h6 sobre el texto del símbolo bajo el eje (la verdad del PDF da 18). La evaluación del revisor no cambia (97 %, sin falsas alarmas), y en los planos limpios encuentra un error real más. La primera versión de la generación no se adoptó. El control daba 6 planos mejor y ninguno peor, pero en 7 ejes el error solo cambiaba de tipo: el texto del Ø h6 se quedaba sobre la silueta de la pieza en lugar de tener su línea sobre el símbolo. Con la versión adoptada, que aparta el símbolo, mejoran 12 ejes y ninguno empeora (los dos lotes medidos con el mismo control). Los errores bajan de 24 a 12, la legibilidad media pasa de 98,9 a 99,3 y todas las cotas quedan donde estaban. En el PDF, los símbolos con algo sobre su texto pasan de 16 a 3.

La revisión a ojo de las bridas encontró otro defecto que el control no ve (E-101). En 29 de las 50 bridas, la serie de espesores caía dentro del agujero o entre los taladros del corte. Su borde de arriba se tomaba del trozo más largo de cada cara, y el agujero parte las caras. Con el borde real de la pieza, ninguna serie queda dentro, el control da las mismas puntuaciones y el perfil de los lados de E-098 no cambia.

**Sustitución del resto del código reutilizado (E-069).** Se comprobó en tres pasos:

1. Con la geometría de la hoja propia, los 280 planos salen **idénticos** a los de E-068: mismas posiciones de texto, mismo QA y mismo estado.
2. El control de calidad propio **coincide** con el QA reutilizado en esos 280 planos: los 16 planos con incidencias duras del QA reutilizado son los 16 con errores del control propio, y los cruces aparecen en los mismos 25 planos.
3. El extractor de estilo propio da el mismo bloque de estilo en 80 placas y el mismo perfil aprendido. En 37 planos humanos de las muestras de Autodesk (uso de investigación), 36 dan el mismo bloque de estilo; en el otro solo cambian las vistas vecinas de una cota, por el criterio de vista en perspectiva, y el perfil aprendido es el mismo.

Medido solo con el control propio, el producto también queda por encima de v1.0:

| Familia | Planos | Control v1.0 | Control producto | Mejor / igual / peor | Planos con algún error |
|---|---|---|---|---|---|
| Brida o disco | 50 | 96,1 | 98,2 | 20 / 30 / 0 | 13 → 5 |
| Casquillo | 20 | 99,0 | 99,9 | 1 / 19 / 0 | 1 → 0 |
| Eje escalonado | 50 | 87,5 | 97,8 | 39 / 11 / 0 | 22 → 7 |
| Escuadra en L | 40 | 99,7 | 99,7 | 0 / 40 / 0 | 0 → 0 |
| Placa con taladros | 80 | 97,8 | 99,5 | 29 / 51 / 0 | 5 → 3 |
| Placa general | 40 | 97,6 | 99,3 | 20 / 20 / 0 | 1 → 1 |
| **Total** | **280** | **96,0** | **99,0** | **109 / 171 / 0** | **42 → 16** |

![Corte A-A del eje EJE-S-0003. Izquierda: v1.0, el optimizador reutilizado metió la profundidad del chavetero (35) dentro del rayado para evitar un cruce que no existía. Derecha: colocación propia, la cota queda fuera del corte.](img/2026-10-08_corte_chavetero_sin_optimizador.png)

## Circunferencias en los obstáculos de las vistas (E-072)

Con el control corregido, los 280 planos de E-069 tienen 49 textos sobre la vista que antes no se veían (planos con algún error, de 16 a 57); vistos uno a uno, son reales. Regenerados con la reparación esquivando las circunferencias:

| Medida | Antes | Después |
|---|---|---|
| Control propio medio | 97,2 | 98,9 |
| Planos con algún error | 57 | 16 |
| Planos con textos sobre una vista | 47 | 1 |
| Planos con cruces | 26 | 29 |

Hay 46 planos mejor y 1 peor. Los cruces nuevos salen en el corte de algunos ejes: el texto de la anchura del chavetero estaba sobre la circunferencia (un error) y, al sacarlo, su línea cruza la del Ø (un aviso). El QA reutilizado, que sigue sin ver las circunferencias, no aprecia la mejora y sí esos cruces: 99,26 → 99,20.

## Revisor de planos (E-073)

Se evaluó con **defectos inyectados** en planos propios, lo que da una verdad exacta: 60 planos limpios (10 por familia) y una copia por plano y tipo de defecto, con un único defecto. Solo se cuentan las copias en las que el defecto llegó a producirse (al mover un texto, Inventor puede recolocarlo; se descartaron 66). Un defecto cuenta como detectado si el informe de la copia trae algo nuevo, respecto al del plano limpio, que señale lo inyectado. El estilo se juzga con el perfil de cada familia aprendido de sus planos limpios.

| Defecto inyectado | Copias | Detectados | Tasa |
|---|---|---|---|
| Texto fuera del borde útil | 56 | 56 | 100 % |
| Textos solapados | 29 | 28 | 97 % |
| Texto sobre una línea de otra cota | 29 | 29 | 100 % |
| Cota o nota de un Ø quitada | 50 | 35 | 70 % |
| Primera fila de una serie acercada 5 mm (estilo) | 21 | 12 | 57 % |
| **Total** | **185** | **160** | **86 %** |

En los 60 planos limpios hubo 0 falsas alarmas de cotas que faltan y 0 desviaciones de estilo.

Los fallos tienen dos causas conocidas:

- **Ø repetidos.** Casi todos los Ø quitados que no se detectan siguen en el plano con el mismo valor: dos tramos de eje iguales, o una nota de taladros en cada ala de una escuadra. La comprobación por valores no sabe a qué cara se refiere cada cota; para eso hay que asociar cada cota a la cara del modelo que mide, como se hizo después (E-074).
- **Primera fila en casquillos y escuadras.** El inyector acerca las cotas que quedan debajo de la primera vista de la hoja, pero en esas familias, por sus anclajes, son de otra vista o no forman una serie, así que el perfil no ve cambiar su primera fila. Es más un límite del inyector que del revisor.

En 37 planos hechos por personas (muestras de Autodesk, solo para el TFG), el revisor no encuentra nada en 20; en el resto señala sobre todo posibles cotas que faltan, cruces, textos sobre líneas. Sin una verdad de referencia, esas cifras indican dónde mirar, no aciertos. [PENDIENTE: revisar una muestra a mano.] Parte de lo que señalaba en esos planos se debía a recursos que no leía (E-080): tablas de taladros de Inventor, cotas por coordenadas y valores en pulgadas. Con ellos, en los 11 planos de pieza las hojas tomadas por error como «sin cotas» pasan de 2 a 0, los cilindros sin cota de 71 a 51 y los grupos de circunferencias sin acotar de 59 a 48 en las hojas que ya se revisaban. Lo que queda son sobre todo taladros que esos planos de verdad no acotan. En los 60 planos propios no cambia nada.

**Con cada cota unida a lo que mide (E-074)**, sobre las mismas familias y con un sexto defecto (una cota de Ø duplicada); se descartaron 57 copias en las que el defecto no llegó a producirse:

| Defecto inyectado | Copias | Detectados | Tasa |
|---|---|---|---|
| Cota o nota de un Ø quitada | 50 | 50 | 100 % |
| Cota de Ø duplicada (cota que sobra) | 39 | 39 | 100 % |
| Texto sobre una línea de otra cota | 35 | 35 | 100 % |
| Texto fuera del borde útil | 55 | 55 | 100 % |
| Textos solapados | 33 | 33 | 100 % |
| Primera fila de una serie acercada 5 mm (estilo) | 21 | 12 | 57 % |
| **Total** | **233** | **224** | **96 %** |

En los 60 planos limpios hubo 0 falsas alarmas de cotas que faltan, 0 de cotas repetidas y 0 desviaciones de estilo. Los Ø quitados que antes no se detectaban por tener otro igual en el plano se detectan ya casi todos. Siguen fallando las primeras filas de casquillos y escuadras, por el límite del inyector explicado antes.

**Escala y cajetín (E-078).** Con dos defectos más, inyectados en los mismos 60 planos: la nota general indica otra escala (1:1, o 1:2 si era 1:1), o se vacía el título, un campo del cajetín que los planos propios llevan siempre relleno. El perfil de cada familia, aprendido de sus planos limpios, toma como obligatorios el título, el número de pieza, el autor y la fecha. Se revisaron de nuevo todas las copias con el código actual (`experiments/revision/evaluacion_v8_e078.md`):

| Defecto inyectado | Copias | Detectados | Tasa |
|---|---|---|---|
| Escala indicada distinta de la de las vistas | 60 | 60 | 100 % |
| Campo obligatorio del cajetín vacío | 60 | 60 | 100 % |
| Los seis anteriores (E-074) | 233 | 224 | 96 % |
| **Total** | **353** | **344** | **97 %** |

En los 60 planos limpios, 0 escalas incoherentes y 0 campos obligatorios vacíos, además de las cifras anteriores, que no cambian. En los 37 planos de Autodesk (solo para el TFG), ninguno indica la escala de forma legible (en dos, el campo de escala del cajetín dice «Varies» o está vacío), así que no hay alarmas de escala; de los 11 planos de pieza se aprenden como obligatorios el autor, la fecha y el número de pieza.

**Primera fila en una serie de estilo (E-105).** La inyección de «primera fila» movía las horizontales de debajo de la primera vista. En los ejes esa serie está encajada junto al corte, y en bridas y casquillos no existe, porque la primera vista es la circular. Ahora se mueve una serie de estilo (45 copias, frente a 21), y el extractor de estilo lee también las cotas de los cortes. El revisor detecta los 45 y, con los otros siete tipos, 377 de 377, sin falsas alarmas en los 60 planos limpios (`experiments/revision/evaluacion_v8_e105.md`). Con el extractor de antes serían 350 de 377: se le escapan los ejes, las bridas y los casquillos. Las cifras de antes y de después no se pueden comparar, porque cambió la inyección.

**Alcance de estas cifras.** Miden la detección de **defectos inyectados en planos propios**, no de los errores que comete un delineante: un plano real puede tener defectos que no se parecen a ninguno de los ocho tipos. Además, las copias salen de los mismos 60 planos, de seis familias, así que no son observaciones independientes y la tasa puede sobrestimar el rendimiento con planos más variados. Es una **validación técnica**. La validación profesional exige que una persona con experiencia marque, en planos reales, qué avisos son correctos y qué defectos no se señalaron. Para registrarla, el revisor genera una hoja de validación (E-085): una fila por aviso, que el evaluador marca como correcto o no, y una por plano para anotar los defectos que no se señalaron; de ella salen la precisión por tipo de aviso y una cobertura estimada. [PENDIENTE: evaluación de al menos 10 planos reales por un profesional (tareas A2, A7 y A11; `docs/CONTACTO_EVALUADORES.md`).]

## Incidencias de los validadores

La comparación A/B reveló que el analizador reutilizado produce **falsos positivos**. Se verificaron por separado antes de descartarlos:

| Aviso del analizador | Causa real | Verificación |
|---|---|---|
| Taladro «sin acotar» | Está definido por la nota «N× Ø», que es la práctica ISO para elementos repetidos | La nota cubre ese diámetro (±0,1 mm; en roscas, el Ø de la tabla de roscas) |
| Diámetro «sin acotar» en la vista circular | Se acota con una cota lineal Ø en la vista longitudinal o en el corte, práctica válida en piezas de revolución | Existe una cota Ø o M de ese valor en el plano |
| «Jerarquía invertida» en series (de 9 a 31 planos en placas) | El analizador mide la profundidad de cada cota respecto a sus anclajes, que en v1.0 están a distinta altura | Ordenadas por posición absoluta, **0 de 160 series** están invertidas |
| Texto de cota «sobre geometría» en Ø y radios | El analizador usa la caja del texto alineada con los ejes; en un texto en diagonal es mucho mayor que el texto | Con la caja orientada del texto no toca nada |
| Cruce del Ø con la profundidad del chavetero en el corte A-A (E-068) | El lector de la forma de las cotas toma el punto de la intención, y con `kCircularBottomPointIntent` Inventor devuelve el punto izquierdo de la circunferencia | Las auxiliares dibujadas (`ExtensionLineOne/Two`) parten del punto inferior: no hay cruce. Se corrigió el lector |

El mismo lector producía también **falsos negativos** (E-068): en las cotas a una arista sin punto no había anclaje, y sus auxiliares no se medían. Los cruces y los textos sobre esas auxiliares no se detectaban, ni en el QA ni en el optimizador. Tras corregirlo, las versiones anteriores se vuelven a medir con `--reqa` antes de compararlas.

**La revisión humana encontró lo que no veía ningún control automático.** Al comparar planos a simple vista, el autor señaló un texto de cota sobre la línea auxiliar de otra cota, un caso que no comprobaba ningún validador; se convirtió en la regla dura R-G3. Más tarde, una regla de colocación que el control puntuaba con 100 resultó peor al mirar los planos (una directriz cruzaba el texto de un símbolo de rugosidad) y se retiró. **La puntuación automática no sustituye a mirar el plano.**

Además, el primer intento de usar el optimizador reutilizado **empeoró** la calidad de 90 a 82, porque su configuración estaba calibrada para el estilo de otra empresa (capítulo 5). Estas incidencias respaldan la decisión de validar en tres niveles independientes (capítulo 4).

## Evaluación humana a ciegas (preparada)

El kit del validador C está listo (`src/drawing_ai/validation/evaluacion_ciega.py`):

- pares de planos anónimos en orden aleatorio, con la clave guardada aparte;
- una hoja de evaluación con preferencia, correcciones por tipo y aceptación;
- análisis con α de Krippendorff, validado con el ejemplo publicado por su autor (α = 0,743).

Hay un primer kit de 12 casos que compara v0.9 y v1.0 (`output/evaluacion_ciega_v09_v10`).

[PENDIENTE: resultados con 2–3 evaluadores.]
