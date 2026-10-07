# Referencias externas: placas de Precious Plastic frente a las reglas del generador

Generado por `scripts/validacion/referencias_placas.py` (E-040). Geometría del STEP: espesor (dirección de menor extensión), largo y ancho (orientación de área mínima), taladros (contornos interiores circulares de las caras de la placa), ventanas (contornos interiores con rectas) y radios de esquina. Cotas del plano PDF de SolidWorks. Reglas: R-P2 (L, W y situación en paralelo desde la esquina de referencia), R-P3 (Ø por nota), R-P5 (ventanas como cajeras), R-P6 (radios de esquina) y R-P7 (espesor). Se prueban las cuatro esquinas y se toma la que más cotas explica.

| Tolerancia general | Planos | Cotas humanas | Reglas | Coinciden | Lo humano que reproducen las reglas | Reglas distintas que acota el delineante |
|---|---|---|---|---|---|---|
| ? | 1 | 14 | 15 | 8 | 57 % | 53 % |
| ISO 2768-c | 56 | 229 | 543 | 155 | 68 % | 28 % |
| ISO 2768-m | 3 | 12 | 16 | 9 | 75 % | 56 % |
| **Total** | **60** | **255** | **574** | **172** | **67 %** | **30 %** |

Con formas equivalentes (cadena entre taladros, situación desde otro canto, Ø como radio o sin símbolo), lo humano explicado por las reglas sube al **78 %**.

| Pieza | Tolerancia | L × W × t | Taladros | Humanas | Reglas | Coinciden | Cotas humanas que las reglas no reproducen |
|---|---|---|---|---|---|---|---|
| EXTPRO-V1 1200.02-A Bottom | ISO 2768-m | 110 × 49.64 × 3 | 0 | 3 | 3 | 2 | R25 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| EXTPRO-V1 3000.02-A Top shelf | ? | 960 × 510 × 15 | 8 | 14 | 15 | 8 | 100 (distancia entre taladros (cadena)); 100 (distancia entre taladros (cadena)); 54,5 (situación desde otro canto); 255 (distancia entre taladros (cadena)); 600 (distancia entre taladros (cadena)); 10 (situación desde otro canto) |
| EXTPRO-V1 3000.03-A Bottom shelf | ISO 2768-m | 960 × 510 × 15 | 0 | 3 | 3 | 3 | — |
| SHRPRO-V1 1000.04-A Motor mounting plate | ISO 2768-c | 180 × 100 × 10 | 2 | 5 | 7 | 4 | 140,00 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1100.01-A Fixed blade 6 mm | ISO 2768-c | 125.11 × 80.1 × 6 | 0 | 4 | 6 | 2 | R46,5 (radio de un contorno o ranura (no se reconoce en el 3D)); 10,1 (no explicada por la geometría) |
| SHRPRO-V1 1100.02-A Fixed blade 4 mm | ISO 2768-c | 125.11 × 80.1 × 4 | 0 | 4 | 6 | 2 | 10,1 (no explicada por la geometría); R46,5 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1110.01-A Top plate box | ISO 2768-c | 575 × 356 × 10 | 10 | 5 | 38 | 3 | 306,50 (no explicada por la geometría); 256,00 (no explicada por la geometría) |
| SHRPRO-V1 1110.02-A Bottom plate box | ISO 2768-c | 575 × 356 × 10 | 10 | 4 | 28 | 3 | 256,00 (no explicada por la geometría) |
| SHRPRO-V1 1110.03-A Fixed blades plate 1 | ISO 2768-c | 495 × 220 × 10 | 2 | 4 | 17 | 3 | 158,50 (no explicada por la geometría) |
| SHRPRO-V1 1110.04-A Fixed blades plate 2 | ISO 2768-c | 495 × 220 × 10 | 2 | 4 | 17 | 3 | 158,50 (no explicada por la geometría) |
| SHRPRO-V1 1110.05-A Bearing side plate 1 | ISO 2768-c | 276 × 220 × 10 | 6 | 7 | 10 | 5 | 114,00 (distancia entre taladros (cadena)); 148,00 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1110.06-A Bearing side plate 2 | ISO 2768-c | 356 × 220 × 10 | 6 | 8 | 15 | 6 | 114,00 (distancia entre taladros (cadena)); 148,00 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1110.07-A Bearing side plate 3 | ISO 2768-c | 276 × 110 × 10 | 2 | 5 | 7 | 3 | R39,00 (radio de un contorno o ranura (no se reconoce en el 3D)); 114,00 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1110.08-A Bearing side plate 4 | ISO 2768-c | 356 × 220 × 10 | 2 | 5 | 7 | 2 | R39,00 (radio de un contorno o ranura (no se reconoce en el 3D)); 114,00 (distancia entre taladros (cadena)); 210,00 (no explicada por la geometría) |
| SHRPRO-V1 1110.09-A Bearing side plate 5 | ISO 2768-c | 240 × 220 × 10 | 6 | 6 | 10 | 4 | 148,00 (distancia entre taladros (cadena)); 206,00 (no explicada por la geometría) |
| SHRPRO-V1 1110.10-A Bearing side plate 6 | ISO 2768-c | 295 × 220 × 10 | 7 | 7 | 20 | 5 | 148,00 (distancia entre taladros (cadena)); 114,00 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1110.11-A Gear cover | ISO 2768-c | 256 × 158.5 × 5 | 6 | 4 | 11 | 3 | 148,50 (no explicada por la geometría) |
| SHRPRO-V1 1110.12-A Gear window | ISO 2768-c | 210 × 90 × 3 | 6 | 6 | 8 | 4 | 70,00 (distancia entre taladros (cadena)); 95,00 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1120.01-A 6 Teeth blade 1 | ISO 2768-c | 135.92 × 126.43 × 6 | 0 | 3 | 9 | 1 | 50,1 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1120.02-A 6 Teeth blade 2 | ISO 2768-c | 135.06 × 124.88 × 6 | 0 | 3 | 9 | 1 | 50,10 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1120.03-A 6 Teeth blade 3 | ISO 2768-c | 133.16 × 129.09 × 6 | 0 | 3 | 9 | 1 | 50,10 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1120.04-A 6 Teeth blade 4 | ISO 2768-c | 132.33 × 130.3 × 6 | 0 | 3 | 9 | 1 | 50,10 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1120.05-A 6 Teeth blade 5 | ISO 2768-c | 132.33 × 130.3 × 6 | 0 | 3 | 9 | 1 | R68 (radio de un contorno o ranura (no se reconoce en el 3D)); 50,10 (no explicada por la geometría) |
| SHRPRO-V1 1120.06-A 6 Teeth blade 6 | ISO 2768-c | 132.33 × 130.3 × 6 | 0 | 3 | 9 | 1 | 50,10 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1120.07-A 6 Teeth blade 7 | ISO 2768-c | 135.92 × 126.43 × 6 | 0 | 3 | 9 | 1 | 50,10 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1120.08-A 6 Teeth blade 8 | ISO 2768-c | 135.06 × 124.88 × 6 | 0 | 3 | 9 | 1 | 50,10 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1120.09-A 6 Teeth blade 9 | ISO 2768-c | 133.16 × 129.09 × 6 | 0 | 3 | 9 | 1 | 50,10 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1120.10-A 6 Teeth blade 10 | ISO 2768-c | 132.33 × 130.3 × 6 | 0 | 3 | 9 | 1 | 50,10 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1120.11-A 6 Teeth blade 11 | ISO 2768-c | 132.33 × 130.3 × 6 | 0 | 3 | 9 | 1 | 50,10 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1120.12-A 6 Teeth blade 12 | ISO 2768-c | 132.33 × 130.3 × 6 | 0 | 3 | 9 | 1 | 50,10 (no explicada por la geometría); R68 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1130.01-A 13 Teeth blade | ISO 2768-c | 134.99 × 134.15 × 6 | 0 | 3 | 8 | 1 | 50,1 (no explicada por la geometría); Ø136 (Ø no reconocido (agujero que toca el contorno o ranura)) |
| SHRPRO-V1 1140.01-A Sieve side 1 | ISO 2768-c | 254 × 110 × 3 | 0 | 4 | 7 | 2 | R75 (radio de un contorno o ranura (no se reconoce en el 3D)); 76,3 (no explicada por la geometría) |
| SHRPRO-V1 1140.02-A Sieve side 2 | ISO 2768-c | 304.5 × 84 × 3 | 2 | 7 | 7 | 5 | 298,5 (no explicada por la geometría); 200,1 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1140.03-A Sieve handle | ISO 2768-c | 304.5 × 65 × 3 | 0 | 7 | 7 | 5 | 298,5 (no explicada por la geometría); 99,25 (no explicada por la geometría) |
| SHRPRO-V1 1140.04-A Sieve reinforce | ISO 2768-c | 140 × 122 × 3 | 0 | 4 | 4 | 2 | 45,00 (no explicada por la geometría); 27,00 (no explicada por la geometría) |
| SHRPRO-V1 1140.06-A 14mm Mesh | ISO 2768-c | 304.5 × 143.36 × 2 | 157 | 5 | 48 | 3 | 16,80 (distancia entre taladros (cadena)); R73,00 (radio de un contorno o ranura (no se reconoce en el 3D)) |
| SHRPRO-V1 1200.01-A Botton plate hopper | ISO 2768-c | 416.5 × 356 × 3 | 8 | 3 | 14 | 3 | — |
| SHRPRO-V1 1200.02-A Front plate hopper | ISO 2768-c | 350 × 310.5 × 1.5 | 0 | 3 | 3 | 2 | t=2 (espesor distinto del 3D) |
| SHRPRO-V1 1200.03-A Right plate hopper | ISO 2768-c | 359 × 346.41 × 2 | 0 | 3 | 3 | 3 | — |
| SHRPRO-V1 1300.01-A Hopper botton plate | ISO 2768-c | 416.5 × 356 × 3 | 8 | 3 | 20 | 3 | — |
| SHRPRO-V1 1300.02-A Hopper front plate 1 | ISO 2768-c | 310.5 × 240 × 1.5 | 0 | 3 | 3 | 2 | t=2 (espesor distinto del 3D) |
| SHRPRO-V1 1300.03-A Hopper front plate 2 | ISO 2768-c | 310.5 × 141 × 1.5 | 0 | 3 | 3 | 2 | t=2 (espesor distinto del 3D) |
| SHRPRO-V1 1300.04-A Hopper window side plate | ISO 2768-c | 602 × 469.63 × 2 | 9 | 3 | 16 | 3 | — |
| SHRPRO-V1 1300.05-A Hopper side plate | ISO 2768-c | 602 × 469.63 × 2 | 0 | 3 | 3 | 3 | — |
| SHRPRO-V1 1300.06-A Hopper back plate 1 | ISO 2768-c | 310.5 × 240 × 2 | 0 | 3 | 3 | 3 | — |
| SHRPRO-V1 1300.07-A Hopper back plate 2 | ISO 2768-c | 365.36 × 310.5 × 2 | 0 | 3 | 3 | 3 | — |
| SHRPRO-V1 1300.08-A Hopper top plate | ISO 2768-c | 348 × 310.5 × 2 | 0 | 3 | 6 | 3 | — |
| SHRPRO-V1 1300.09-A Hopper door plate | ISO 2768-c | 335.45 × 330 × 2 | 0 | 3 | 3 | 3 | — |
| SHRPRO-V1 1300.10-A Hopper handle | ISO 2768-c | 155 × 58 × 3 | 0 | 3 | 8 | 3 | — |
| SHRPRO-V1 1300.11-A Hopper window | ISO 2768-c | 360 × 220 × 3 | 9 | 6 | 9 | 3 | 340 (distancia entre taladros (cadena)); 5x45° (nota no aplicable a placas); 200 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1420.01-A Elec box front | ISO 2768-c | 300 × 300 × 2 | 4 | 4 | 5 | 2 | 266,00 (distancia entre taladros (cadena)); 266,00 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1420.02-A Elec box back | ISO 2768-m | 399.4 × 300 × 2 | 5 | 6 | 10 | 4 | 150,00 (distancia entre taladros (cadena)); 125,80 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1420.03-A Elec box side_1 | ISO 2768-c | 382.38 × 154 × 2 | 1 | 3 | 6 | 3 | — |
| SHRPRO-V1 1420.04-A Elec box side_2 | ISO 2768-c | 300 × 152 × 2 | 0 | 3 | 3 | 3 | — |
| SHRPRO-V1 1420.05-A Elec box side_3 | ISO 2768-c | 300 × 152 × 2 | 2 | 6 | 7 | 5 | 241,00 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1420.06-A Elec box side_4 | ISO 2768-c | 192 × 152 × 2 | 2 | 6 | 7 | 5 | 50,00 (distancia entre taladros (cadena)) |
| SHRPRO-V1 1420.07-A Control panel back | ISO 2768-c | 154 × 103.43 × 2 | 0 | 3 | 3 | 2 | 103,1 (no explicada por la geometría) |
| SHRPRO-V1 1420.08-A Control panel plate | ISO 2768-c | 154 × 111.2 × 2 | 1 | 6 | 10 | 6 | — |
| SHRPRO-V1 1420.09-A Control panel side | ISO 2768-c | 110 × 99.4 × 2 | 0 | 4 | 3 | 3 | 80,00 (no explicada por la geometría) |
| SHRPRO-V1 1420.10-A Gusset plate | ISO 2768-c | 56.57 × 15 × 2 | 1 | 5 | 6 | 5 | — |

## Clases de las cotas humanas

| Clase | Cotas |
|---|---|
| coincide con las reglas | 172 |
| no explicada por la geometría | 31 |
| distancia entre taladros (cadena) | 26 |
| radio de un contorno o ranura (no se reconoce en el 3D) | 19 |
| espesor distinto del 3D | 3 |
| situación desde otro canto | 2 |
| Ø no reconocido (agujero que toca el contorno o ranura) | 1 |
| nota no aplicable a placas | 1 |

## Cotas que las reglas añadirían y el delineante no pone

| Tipo | Cotas |
|---|---|
| longitud | 351 |
| radio | 33 |
| Ø taladro | 16 |
| espesor | 4 |
