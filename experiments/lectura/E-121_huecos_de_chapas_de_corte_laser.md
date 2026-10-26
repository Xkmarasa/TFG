# Ventanas, colisos, entallas y esquinas recortadas de las chapas de corte láser (E-121)

Desde E-112, el lector de placas informa los huecos no circulares y las entallas de las chapas como no reconocidos, y el plano queda «incompleto». Era el primer punto de V4 en `docs/ESTADO_Y_TRABAJO_PENDIENTE.md` (§3) y el fallo más repetido en la revisión a ojo de los conjuntos reales (E-111: 12 de los 13 planos con defectos). Este paso los lee, los genera en las chapas propias y los acota en la tabla de taladros. Evaluado el 2026-10-25 y 26.

## 1. Qué se reconoce

| Tipo | Geometría en el modelo | Descripción en la tabla | Posición en la tabla |
|---|---|---|---|
| Ventana | cuatro paredes planas pasantes dentro de la placa y, si tiene radio, un arco en cada esquina, todos iguales | «Ventana 40×40 R5» | centro |
| Coliso | dos paredes paralelas y un arco en cada extremo de radio la mitad del ancho | «Coliso 30×10» (largo × ancho; la orientación se ve en la vista) | centro |
| Entalla | tres paredes, abierta en un solo canto y, si tiene radio, un arco en cada rincón del fondo | «Entalla 25×10 R2» (ancho a lo largo del canto × fondo) | centro de la boca, sobre el canto |
| Esquina recortada | dos paredes interiores, abierta en dos cantos contiguos y, si tiene radio, un arco en el rincón | «Esquina 25,5×52,5» (lado a lo largo de L × lado a lo largo de W) | esquina de la placa |

Lo que no encaja en ninguno (contornos con pestañas, huecos en L, entallas con el fondo inclinado…) se sigue informando como no reconocido, igual que en E-112.

## 2. Cambios

- **Clasificación sin Inventor** (`cad/tools/Planos.Geometria/Recortes.cs`): recibe las paredes y los arcos de un hueco, en el plano de la placa, y el contorno de la placa. Mira en qué lado de la caja del hueco está cada pared y qué cantos de la placa toca la caja: ninguno es una ventana o un coliso, uno es una entalla, dos contiguos son una esquina recortada. Los arcos tienen que estar en las esquinas o los extremos que corresponden y tener todos el mismo radio. Pruebas en `SyntheticGen.Tests`: ventana con y sin radio, coliso horizontal, entallas en los cantos inferior (con radio) y derecho, dos esquinas recortadas (la superior izquierda de 25,5 × 52,5 de las chapas laterales de la trituradora v2.0 y una inferior derecha con radio) y dos casos que no deben reconocerse (un hueco en L y una ventana con radios distintos).
- **Lector** (`LectorPlaca.cs`): cada grupo de paredes sueltas se junta con los arcos de sus esquinas (cilindros pasantes de un solo bucle). Sin ellos, una ventana con radios salía en cuatro trozos, porque los arcos separan sus paredes. Cada grupo pasante se clasifica; las coordenadas van desde la esquina inferior izquierda de la placa, como los taladros. Si la placa tiene huecos y sus taladros formaban una rejilla, se describe como placa general, porque los huecos van en la tabla.
- **Parámetros** (`Parametros.cs`): `VentanaPlaca` (ventanas y colisos) y `EntallaPlaca` (entallas y esquinas recortadas), en la placa general.
- **Generador** (`Placa.cs`): cada hueco se dibuja en el plano de trabajo XY con su contorno redondeado (líneas y arcos por tres puntos) y se corta a través de todo. Las entallas y esquinas sobresalen 1 mm del canto para que el corte no deje una lámina.
- **Plano** (`PlacaDrawing.cs`): una fila de la tabla por hueco, con marca (B1… las ventanas y colisos, C1… las entallas y esquinas), posición y descripción. La posición se **mide en la vista** con sus aristas rectas, no se copia de los parámetros; si no coincide, la fila queda sin validar. La marca va dentro del hueco si cabe y, si no, junto a él; la de una entalla, en su boca, y la de una esquina, junto a la esquina. Con huecos, la tabla se titula «TALADROS Y HUECOS» y su última columna «ELEMENTO»; sin ellos no cambia nada, así que las placas sintéticas de siempre salen iguales.
- **Chapas de prueba propias** (`PlacasHuecos.cs`, `SyntheticGen --placas-huecos <carpeta> <n> [semilla]`): placas generales al azar con 0–4 taladros, 1–3 ventanas o colisos, 0–2 entallas y, la mitad de las veces, una o dos esquinas recortadas. Se construyen en Inventor, se leen y se hace su plano como en el producto, y lo leído se compara con lo generado (`huecos.json`). `--placa-json <params.json> <pieza.ipt>` construye una sola, para depurar.

## 3. Problemas y soluciones

| Problema | Causa | Solución |
|---|---|---|
| El corte de una entalla daba E_FAIL | El boceto en una cara de la placa no aceptaba el contorno que sobresale del canto | Boceto en el plano de trabajo XY |
| Tras un primer intento de corte fallido, el segundo también fallaba | El intento en sentido negativo invalidaba el perfil | Primero el sentido positivo y un perfil nuevo en cada intento |
| Un corte bueno parecía fallido | Dos operaciones con el mismo nombre («Ventana»): la excepción del nombre se tomaba por un fallo del corte | Nombres numerados («Ventana 1», «Ventana 2»…) |
| 8 de 30 planos con el aviso «la línea de la cota de largo cruza la del ancho» (control 98) | La cota total se enganchaba al tramo más largo del canto. Con una entalla o una esquina recortada el canto queda partido, y ese tramo puede no llegar a la esquina: su auxiliar arrancaba más abajo y cruzaba la del ancho | Medir desde la esquina teórica, la intersección de los cantos prolongados (UNE-EN ISO 129-1), igual que ya se hacía con las esquinas redondeadas. Con la misma semilla, los 30 planos pasan a control 100 |
| El QA de investigación daba «radio visible sin cota» en los radios de ventanas y entallas | El analizador reutilizado solo reconoce cotas de radio o diámetro; el radio está en la fila de la tabla | Un registro `TT-R…` por radio, como los `TT-Ø…` de los taladros, y el filtro de falsos positivos lo da por cubierto |

## 4. Chapas propias

Semilla 7, 30 chapas (`output/e121_esquinas30b`):

| Elemento | Leídos / generados |
|---|---|
| Ventanas y colisos | 65 / 65 |
| Entallas y esquinas recortadas | 49 / 49 |
| de ellas, esquinas recortadas (en 13 chapas) | 19 / 19 |
| Chapas leídas por completo | 30 / 30 |
| Planos «ok» | 30 / 30, control 100 en todos |

Antes de medir desde la esquina teórica (`output/e121_esquinas30`), los mismos 30 planos daban control 100 en 22 y 98 en 8, todos por el cruce de las dos cotas totales. Una primera tanda sin esquinas recortadas (`output/e121_chapas30`, otra muestra por el cambio en el sorteo) había dado 49 de 49 ventanas y colisos, 30 de 30 entallas y 30 planos con control 100.

QA de investigación (el analizador reutilizado, solo para el TFG), con la misma semilla:

| Tanda | Control propio | QA de investigación |
|---|---|---|
| Sin la esquina teórica ni los registros de radios (`output/e121_esquinas30`) | 100 en 22, 98 en 8 | media 86,7 (los 8 cruces restan también en el QA) |
| Con la esquina teórica (`output/e121_esquinas30b`) | 100 en las 30 | media 87,2: 2 con 100 y 28 de 76 a 94, todas por «radio visible sin cota» |
| Con los registros de radios, la versión final (`output/e121_esquinas30c`) | 100 en las 30 | 100 en las 30; 9 llevan el aviso de estilo PRO-05 (auxiliar del espesor de más de 10 cm), que no resta y ya salía en las placas de siempre |

Las 30 chapas se leen igual en las tres tandas.

## 5. Piezas reales

Detección (`--detectar`) en las piezas de los ocho conjuntos de prueba (NIST y Precious Plastic, solo investigación), comparada con la de E-118 (`output/e118_deteccion` frente a `output/e121b_deteccion`, 466 piezas detectadas en las dos):

| | E-118 | E-121 |
|---|---|---|
| Reconocidas por completo | 83 | 92 |
| Pasan a reconocidas por completo | | 9 |
| Dejan de estarlo | | 0 |

Las 9 son chapas que la revisión a ojo de E-111 encontró con huecos sin acotar: las tres tapas con ventanas (prensa de compresión, extrusora e inyectora v2.0), el frontal de la caja de electrónica de la prensa de láminas, la placa superior de la tolva de la trituradora Pro (una ventana de 40 × 40 y doce entallas de 20,2 × 2,1, comprobada a ojo en su plano), una pieza de la trituradora Pro y tres chapas de la trituradora v2.0 (01.04.13, 01.04.14 y 01.04.19).

**Las tres que quedan** son las chapas laterales de la trituradora v2.0 (`01. 04.12 Side 3mm 2x`, `01.04.15` y `01.04.17`; planos en `output/e121_laterales`). Sus planos salen con control 100 y QA 100, pero «incompletos». Son chapas de unión por dientes: un cuerpo rectangular con pestañas que sobresalen de sus cantos (en 01.04.15, dientes de 3 mm en los cantos superior e inferior y una pestaña lateral a cada lado, con una ranura de 3 × 10 junto a ella). Se leen sus ventanas (las ranuras de 3 × 10) y sus entallas (los huecos entre dientes, 20 × 3 y 40 × 3), y también las esquinas que sí son rectángulos (3 × 8,5 y 3 × 19,5 junto a las pestañas laterales de 01.04.12 y 01.04.17). Lo que queda sin leer son los huecos entre una pestaña lateral y el primer diente: escalones de dos peldaños, no rectángulos. Por ejemplo, en la esquina inferior izquierda de 01.04.15 el cuerpo está a 6 mm del canto izquierdo hasta la pestaña (Y = 57,5) y a 3 mm del canto inferior hasta el primer diente (X = 15,5). El clasificador los rechaza, como debe, y el plano lo señala.

Un hueco así es la unión de dos esquinas recortadas anidadas con la misma esquina de la placa (6 × 57,5 y 15,5 × 3 en el ejemplo). Leerlo como tal es el paso siguiente (E-122).

## 6. A/B de las 280 piezas sintéticas

Lote de las 280 piezas en modo producto con el binario de E-121 (`output/ab/bin_e121`, salida `output/ab/e121`) frente a `output/ab/e118`, con las mismas semillas (`experiments/pendiente/herramientas/ab.sh` y `comparar_ab.py`):

| Familia | Planos | Control antes → después | Errores | Mejor / igual / peor | Cotas en la misma posición |
|---|---|---|---|---|---|
| Brida o disco | 50 | 99,6 → 99,6 | 0 → 0 | 0 / 50 / 0 | 50 |
| Casquillo | 20 | 99,9 → 99,9 | 0 → 0 | 0 / 20 / 0 | 20 |
| Eje escalonado | 50 | 98,8 → 98,8 | 5 → 5 | 0 / 50 / 0 | 50 |
| Escuadra en L | 40 | 99,7 → 99,7 | 0 → 0 | 0 / 40 / 0 | 40 |
| Placa con taladros | 80 | 99,2 → 99,2 | 6 → 6 | 0 / 80 / 0 | 80 |
| Placa general | 40 | 99,3 → 99,3 | 1 → 1 | 0 / 40 / 0 | 40 |
| **Total** | 280 | 99,3 → 99,3 | 12 → 12 | 0 / 280 / 0 | 280 |

Los 280 PDF tienen además el mismo texto (sin contar la fecha del cajetín, que cambia con el día). Era lo esperado: las placas sintéticas no tienen huecos, y todo lo nuevo solo actúa cuando los hay. `output/ab/e121` es la referencia del próximo A/B.

## 7. Qué queda

- Las esquinas escalonadas de las chapas de unión por dientes (apartado 5; siguiente paso, E-122) y, en general, los contornos con pestañas que no se pueden describir como un rectángulo con huecos (se siguen informando como no reconocidos).
- Huecos no pasantes (cajeras de forma libre) y huecos en L o con radios distintos en sus esquinas.
- Las chapas plegadas (modo chapa, pendiente de las dudas 4, 5 y 19 del tutor).
