# Chapas de corte láser, escala de piezas grandes y otros fallos de los planos de piezas reales (E-112)

Arreglos de los defectos que encontró la revisión a ojo de E-111 (`conjuntos_licencia_comercial.md`), con los mismos conjuntos de prueba (NIST y Precious Plastic, licencia que permite el uso comercial). Evaluado el 2026-10-24 y 25.

## 1. Lector de placas: huecos no circulares y entallas

**Antes.** Toda cara plana lateral se tomaba por un canto de la placa o una pared de la cajera, sin mirar dónde estaba. Las ventanas cuadradas, las ranuras y las entallas de las chapas de corte láser tienen paredes planas dentro de la placa: no se informaban y la placa salía «reconocida por completo».

**Cambio** (`LectorPlaca.cs`):
- un plano lateral es un canto solo si está en el contorno exterior;
- es una pared de cajera solo si no atraviesa el espesor y cae dentro de la caja de un suelo de cajera;
- las demás paredes se agrupan por contacto, y cada grupo se informa como «hueco no circular» o, si llega al contorno, «entalla o pestaña en el canto» (con su profundidad, si no es pasante);
- los cilindros pasantes con un solo bucle que caen en uno de esos grupos son sus rincones redondeados y no se informan aparte.

| Prueba | Resultado |
|---|---|
| Lectura de las 80 placas sintéticas y las 40 placas generales, antes y después (`scripts/lectura/comparar_lecturas.py`) | 120 de 120 iguales: mismos parámetros y nada nuevo sin reconocer |
| Detección en las 532 piezas de los conjuntos | Reconocidas por completo: de 95 a 83. Las 12 que dejan de estarlo son exactamente las 12 placas que la revisión a ojo de E-111 encontró con elementos sin acotar (tres tapas con ventanas, seis chapas con entallas de la trituradora v2.0, el frontal de la caja de electrónica de la prensa de láminas, la placa superior de la tolva y una pieza de la trituradora Pro). Ninguna de las correctas cambia |

En las que ya eran incompletas solo cambia la cuenta de elementos sin reconocer (las entallas circulares de un mismo hueco cuentan ahora como un elemento).

## 2. Escala de las piezas grandes

**Antes.** Placas, bridas y escuadras probaban de 2:1 a 1:5, y los ejes de 5:1 a 1:5. Si nada cabía, la placa se quedaba en 1:5 y el eje en 1:1 con la vista en el borde de la hoja. Una chapa de 1205 × 1205 mm salía a 1:5 en A3: la vista pisaba el cajetín y tres cotas quedaban fuera del margen.

**Cambio:** se prueban también 1:10 y 1:20 (UNE-EN ISO 5455), y en los ejes, si nada cabe, la menor con su posición y un aviso. Como cada constructor prueba las escalas de mayor a menor y se queda con la primera que cabe, una pieza que ya cabía no cambia.

**Resultado:** la chapa de 1205 mm sale a 1:10, cabe en A3 y el plano es «ok» (control 100).

## 3. Control: vistas fuera del marco o sobre el cajetín

El control solo comprobaba los textos de las cotas. Ahora da un error si una vista se sale del marco o pisa el cajetín (la caja de la vista se encoge 1 mm por su margen). La chapa de 1205 mm de E-111 habría dado este error.

## 4. Casquillos de pared fina

**Antes.** La cara extrema se buscaba a media pared. En un tubo de pared fina con chaflanes, ese radio cae en el chaflán: no había línea y la longitud total (C1) no se colocaba (el cilindro de 578 mm y el separador de brida de la extrusora Pro).

**Cambio:** primero se busca donde siempre (las piezas sintéticas no cambian) y, si no hay línea, en otros radios entre el agujero y el exterior. **Resultado:** los dos planos salen «ok», con control 100 y 5 de 5 cotas comprobadas.

## 5. Eje con el diámetro mayor en los dos extremos

**Antes.** El remache superior de la prensa de compresión v2.0 hacía fallar al constructor del eje («Sequence contains no elements»). La pieza está en pulgadas: sus longitudes leídas van redondeadas a 0,01 mm (1,5875 → 1,59) y, a escala 5:1, la arista del hombro quedaba fuera de la tolerancia de búsqueda.

**Cambio:** si no hay arista dentro de la tolerancia, se toma la más cercana a menos de 0,1 mm reales; si tampoco, el error dice a qué distancia está. **Resultado:** plano «ok», 9 de 9 cotas comprobadas, control 98 (un aviso de cruce).

## 6. A/B de las 280 piezas sintéticas

Modo producto, mismas semillas, mismo control (`comparar_ab.py`):

| Familia | Planos | Control antes → después | Errores | Cotas en la misma posición |
|---|---|---|---|---|
| Ejes | 50 | 98,8 → 98,8 | 5 → 5 | 50 |
| Bridas (frente a `e101`) | 50 | 99,6 → 99,6 | 0 → 0 | 50 |
| Casquillos | 20 | 99,9 → 99,9 | 0 → 0 | 20 |
| Escuadras | 40 | 99,7 → 99,7 | 0 → 0 | 40 |
| Placas | 80 | 99,2 → 99,2 | 6 → 6 | 80 |
| Placas generales | 40 | 99,3 → 99,3 | 1 → 1 | 40 |
| **Total** | **280** | **99,3 → 99,3** | **12 → 12** | **280** |

La comprobación nueva de vistas no da ningún error en las 280.

**Decisión:** adoptado. Las piezas sintéticas no cambian, y en las reales se arreglan los cinco defectos.
