# Referencias externas: piezas de revolución de Precious Plastic frente a las reglas del generador

Generado por `scripts/validacion/referencias_ejes.py` (E-039). Geometría leída del STEP (superficies analíticas, chaflanes, entrecaras y chaveteros); cotas del plano PDF de SolidWorks (el Ø es un trazo, las tolerancias se descartan). Reglas: R-E2 a R-E6 en ejes; R-B2b/R-B5 y R-C2 a R-C4 en discos y casquillos; R-B4 en taladros. Cada pieza se compara desde sus dos extremos y se toma la referencia que más cotas explica (R-E3 dice «desde la cara izquierda», que depende de cómo se dibuje). Emparejamiento por valor (±0,06 mm, o el redondeo de la cota mostrada).

**Piezas comparadas:** 32 (20 discos, 12 ejes). **Cotas humanas:** 243. **Cotas que propondrían las reglas:** 229. **Coinciden:** 169.

- De lo que acota el delineante, las reglas también lo acotan en un **70 %**.
- De lo que acotarían las reglas, el delineante acota igual el **66 %** de las cotas distintas (74 % contando filas, como en E-034) y el **70 %** contando las que da de otra forma equivalente (p. ej. el Ø como radio).
- Contando como equivalentes las formas que dan la misma información (cadena, Ø sin símbolo, t1 en lugar de d − t1, chavetero por centros, cota desde el eje, Ø dado como radio): **86 %**.

| Pieza | Familia | Humanas | Reglas | Coinciden | Cotas humanas que las reglas no reproducen |
|---|---|---|---|---|---|
| EXTPRO-V1 1100.01-A Nozzle | eje | 14 | 16 | 12 | 41 (entrecaras (las reglas no lo tratan)); 4 (longitud desde otra referencia (cadena)) |
| EXTPRO-V1 1100.03-A Screw tip | eje | 10 | 8 | 5 | R5 (Ø acotado como radio (misma información)); 30 (no explicada por la geometría); 39 (no explicada por la geometría); 22 (longitud desde otra referencia (cadena)); R2 (radio de acuerdo o de contorno (no se reconoce en el 3D)) |
| EXTPRO-V1 1110.01-A Flange spacer | disco | 3 | 4 | 2 | 3.6 (espesor de pared (las reglas lo dejan implícito en los Ø)) |
| EXTPRO-V1 1110.02-A Screw side flange | disco | 12 | 12 | 12 | — |
| EXTPRO-V1 1110.03-A Motor side flange | disco | 7 | 8 | 7 | — |
| EXTPRO-V1 1120.01-A Seal bearing spacer | disco | 5 | 8 | 5 | — |
| EXTPRO-V1 1120.02-A Coupling shaft | eje | 17 | 17 | 15 | 33 (longitud desde otra referencia (cadena)); 4 mm (profundidad t1 del chavetero (las reglas dan d − t1)) |
| EXTPRO-V1 1121.01-A Transition Piece | eje | 9 | 10 | 6 | 15 (no explicada por la geometría); 40 TYP. (entrecaras (las reglas no lo tratan)); 40 TYP. (entrecaras (las reglas no lo tratan)) |
| EXTPRO-V1 1121.02-A Bearing body | disco | 15 | 11 | 13 | 15 (no explicada por la geometría); 12 (espesor de pared (las reglas lo dejan implícito en los Ø)) |
| EXTPRO-V1 1130.01-A Barrel inlet | eje | 6 | 8 | 4 | 48 (situación del chavetero por el centro de su extremo (las reglas, por el extremo)); 40 (chavetero por distancia entre centros (las reglas dan la longitud total)) |
| EXTPRO-V1 1130.02-A Barrel flange 1 | disco | 7 | 8 | 7 | — |
| EXTPRO-V1 1130.03-A Barrel flange 2 | disco | 7 | 6 | 6 | M6 - 6H (rosca sin Ø reconocido) |
| EXTPRO-V1 1140.01-A Barrel | eje | 5 | 4 | 5 | — |
| EXTPRO-V1 1140.02-A Barrel flange | disco | 5 | 6 | 5 | — |
| EXTPRO-V1 1140.03-A Barrel tip | disco | 13 | 12 | 11 | 41 (entrecaras (las reglas no lo tratan)); 11 (longitud desde otra referencia (cadena)) |
| EXTPRO-V1 1200.03-A Insulation | eje | 6 | 3 | 1 | 132,00 (no explicada por la geometría); 33,00 (no explicada por la geometría); 40,00 (Ø acotado sin símbolo (medida transversal)); R10,00 (radio de acuerdo o de contorno (no se reconoce en el 3D)); 2,00 (espesor de pared (las reglas lo dejan implícito en los Ø)) |
| SHRPRO-V1 1000.01-A Coupling cover | disco | 5 | 7 | 1 | R125,00 (Ø acotado como radio (misma información)); 250,00 (entrecaras (las reglas no lo tratan)); 20,00 (no explicada por la geometría); 1,00 (no explicada por la geometría) |
| SHRPRO-V1 1000.02-A Bearing-coupling spacer 10mm | disco | 5 | 3 | 2 | 15 (chavetero interior: ancho (las reglas no lo tratan)); 26,6 (chavetero interior: fondo desde el eje (las reglas no lo tratan)); R22,6 (Ø acotado como radio (misma información)) |
| SHRPRO-V1 1000.03-A Bearing-coupling spacer 1mm | disco | 5 | 3 | 2 | 26,6 (chavetero interior: fondo desde el eje (las reglas no lo tratan)); 15 (chavetero interior: ancho (las reglas no lo tratan)); R22,6 (Ø acotado como radio (misma información)) |
| SHRPRO-V1 1100.03-A Spur Gears Hardened Module 6 18 teeth | disco | 9 | 6 | 3 | R22,5 (Ø acotado como radio (misma información)); 14 (chavetero interior: ancho (las reglas no lo tratan)); R60 (Ø acotado como radio (misma información)); 26,3 (chavetero interior: fondo desde el eje (las reglas no lo tratan)); R48 (Ø acotado como radio (misma información)); R54 (radio de acuerdo o de contorno (no se reconoce en el 3D)) |
| SHRPRO-V1 1100.04-A Spur Gears Hardened Module 6 20 teeth | disco | 9 | 6 | 3 | R66 (Ø acotado como radio (misma información)); R22,5 (Ø acotado como radio (misma información)); 14 (chavetero interior: ancho (las reglas no lo tratan)); 26,3 (chavetero interior: fondo desde el eje (las reglas no lo tratan)); R54 (Ø acotado como radio (misma información)); R60 (radio de acuerdo o de contorno (no se reconoce en el 3D)) |
| SHRPRO-V1 1100.05-A Bearing housing spacer | disco | 3 | 3 | 3 | — |
| SHRPRO-V1 1100.06-A Bearing spacer 6mm 1 | disco | 3 | 3 | 3 | — |
| SHRPRO-V1 1100.07-A Bearing spacer 6mm 2 | disco | 3 | 3 | 3 | — |
| SHRPRO-V1 1100.08-A Bearing spacer 1mm 1 | disco | 3 | 3 | 3 | — |
| SHRPRO-V1 1110.13-A Tube box | eje | 3 | 3 | 2 | 14,00 (Ø acotado sin símbolo (medida transversal)) |
| SHRPRO-V1 1110.14-A M12 Threaded rod box 1 | eje | 2 | 3 | 2 | — |
| SHRPRO-V1 1110.15-A M12 Threaded rod box 2 | eje | 2 | 3 | 2 | — |
| SHRPRO-V1 1120.13-A Shaft 1 | eje | 21 | 18 | 9 | 50 (entrecaras (las reglas no lo tratan)); 56 (chavetero por distancia entre centros (las reglas dan la longitud total)); 22,5 (mitad de un Ø (cota desde el eje)); 300 (longitud desde otra referencia (cadena)); 80 (longitud desde otra referencia (cadena)); 90 (situación del chavetero por el centro de su extremo (las reglas, por el extremo)); 50 (entrecaras (las reglas no lo tratan)); 5,5 (profundidad t1 del chavetero (las reglas dan d − t1)); 4 (longitud desde otra referencia (cadena)); 19 (longitud desde otra referencia (cadena)); 19 (longitud desde otra referencia (cadena)); 4 (longitud desde otra referencia (cadena)) |
| SHRPRO-V1 1120.14-A Spacer 4mm | disco | 3 | 2 | 2 | 50,1 (entrecaras (las reglas no lo tratan)) |
| SHRPRO-V1 1120.15-A Spacer 2,5mm | disco | 3 | 2 | 2 | 50,1 (entrecaras (las reglas no lo tratan)) |
| SHRPRO-V1 1130.02-A Shaft 2 | eje | 23 | 20 | 11 | 300 (longitud desde otra referencia (cadena)); 90 (situación del chavetero por el centro de su extremo (las reglas, por el extremo)); 56 (chavetero por distancia entre centros (las reglas dan la longitud total)); 91 (no explicada por la geometría); 66 (chavetero por distancia entre centros (las reglas dan la longitud total)); 22,5 (mitad de un Ø (cota desde el eje)); 50,00 (entrecaras (las reglas no lo tratan)); 5,50 (profundidad t1 del chavetero (las reglas dan d − t1)); 19,00 (longitud desde otra referencia (cadena)); 4,00 (longitud desde otra referencia (cadena)); 4 (longitud desde otra referencia (cadena)); 19 (longitud desde otra referencia (cadena)) |

## Clases de las cotas humanas

| Clase | Cotas |
|---|---|
| coincide con las reglas | 169 |
| longitud desde otra referencia (cadena) | 15 |
| Ø acotado como radio (misma información) | 10 |
| entrecaras (las reglas no lo tratan) | 10 |
| no explicada por la geometría | 9 |
| chavetero interior: ancho (las reglas no lo tratan) | 4 |
| chavetero interior: fondo desde el eje (las reglas no lo tratan) | 4 |
| radio de acuerdo o de contorno (no se reconoce en el 3D) | 4 |
| chavetero por distancia entre centros (las reglas dan la longitud total) | 4 |
| situación del chavetero por el centro de su extremo (las reglas, por el extremo) | 3 |
| profundidad t1 del chavetero (las reglas dan d − t1) | 3 |
| espesor de pared (las reglas lo dejan implícito en los Ø) | 3 |
| Ø acotado sin símbolo (medida transversal) | 2 |
| mitad de un Ø (cota desde el eje) | 2 |
| rosca sin Ø reconocido | 1 |

## Cotas que las reglas añadirían y el delineante no pone

| Tipo | Cotas |
|---|---|
| longitud | 37 |
| chaflán | 9 |
| chavetero | 7 |
| Ø | 6 |
| Ø taladro | 4 |
| Ø interior | 4 |
| Ø circ. taladros | 1 |
