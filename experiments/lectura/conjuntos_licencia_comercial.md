# Conjuntos de prueba con licencia comercial: lectura de sus piezas y planos de fabricación (E-111)

Prueba del 2026-10-24 con datos de terceros cuya licencia permite el uso comercial (decisión del autor del mismo día, `CLAUDE.md`): el NIST (dominio público) y Precious Plastic (CC BY-SA 4.0; para lo comercial, sus piezas propias y con atribución). Las muestras de Autodesk, de uso no comercial, quedan fuera.

## 1. Conjuntos convertidos a Inventor

Con `scripts/inventor/importar_conjunto.ps1`: el traductor de Inventor convierte el conjunto (sin referencia asociativa al origen) y cada componente se guarda como .ipt o .iam en una carpeta nueva. Primero se guardan las piezas y después los subconjuntos, de abajo arriba: en el orden contrario, Inventor guardaba las piezas junto al archivo de origen y el subconjunto quedaba apuntando allí. Una pasada final vuelve a enlazar con su copia cualquier referencia que quede fuera. Cada conjunto se comprobó con `scripts/inventor/conjunto.ps1`: todas sus referencias se resuelven y todas apuntan dentro de su carpeta.

| Conjunto | Origen | Piezas distintas | Subconjuntos | Apariciones |
|---|---|---|---|---|
| Caja MTC del NIST | SolidWorks (.sldasm) | 8 (4 del NIST y 4 de tornillería de McMaster-Carr, sin uso comercial) | 0 | 36 |
| Extrusora Pro (Precious Plastic) | STEP AP203 | 61 | 11 | 161 |
| Trituradora Pro | STEP AP203 (extraído de su zip) | 164 (95 propias) | 18 | 531 |
| Prensa de láminas (Sheetpress) | STEP | 62 (51 propias) | 7 | 658 |
| Trituradora v2.0 | STEP | 50 | 45 | 125 |
| Prensa de compresión v2.0 | STEP | 46 | 11 | 72 |
| Extrusora v2.0 | STEP | 39 | 15 | 63 |
| Inyectora v2.0 | STEP | 36 | 14 | 48 |

En los ocho, ninguna referencia falta. Los conjuntos de Precious Plastic traen además sus planos de montaje y de fabricación en PDF, que sirven de referencia; el del NIST no trae planos.

## 2. Detección de la familia

`dist/producto/SyntheticGen.exe --detectar` (el ejecutable del producto, compilado con E-105) en todas las piezas de los conjuntos, más las 11 piezas de prueba del NIST (IPT y STEP) y las 6 del proyecto D2MI del NIST. Resumen generado por `scripts/lectura/resumen_conjuntos.py`:

| Conjunto | Piezas | Con familia | Reconocidas por completo | Familias |
|---|---|---|---|---|
| Caja MTC del NIST | 8 | 4 | 1 | eje 2, placa 2 |
| Piezas de prueba del NIST (IPT, STC y STEP) | 60 | 7 | 0 | placa 5, eje 2 |
| D2MI del NIST (STEP) | 5 | 0 | 0 | — |
| Extrusora Pro | 61 | 31 | 9 | casquillo 10, eje 9, placa 8, brida 4 |
| Trituradora Pro | 164 | 78 | 19 | placa 51, eje 15, casquillo 12 |
| — piezas propias | 95 | 50 | 15 | placa 35, casquillo 9, eje 6 |
| Prensa de láminas | 62 | 33 | 18 | placa 17, casquillo 9, eje 7 |
| — piezas propias | 51 | 25 | 15 | placa 17, casquillo 6, eje 2 |
| Trituradora v2.0 | 50 | 28 | 10 | placa 23, eje 3, casquillo 2 |
| Prensa de compresión v2.0 | 46 | 27 | 20 | placa 20, eje 4, casquillo 3 |
| Extrusora v2.0 | 40 | 25 | 8 | placa 17, eje 5, casquillo 3 |
| Inyectora v2.0 | 36 | 20 | 10 | placa 13, casquillo 5, eje 2 |
| **Total** | **532** | **253** | **95** | |

- Las piezas sin familia son sobre todo componentes comprados de varios sólidos (motores, variadores, electrónica) y piezas que no son de ninguna de las cinco familias: chapas plegadas o perfiles que no son una L, piezas sin agujero o sin superficies cilíndricas.
- Las piezas del NIST son prismáticas, hechas para probar tolerancias geométricas: casi ninguna encaja (7 de 60 con familia, ninguna por completo).

## 3. Planos de fabricación

`--plano-auto` de las 95 piezas reconocidas por completo:

| Conjunto | Planos | ok | Control medio | Errores | Avisos | Cotas | Segundos por plano |
|---|---|---|---|---|---|---|---|
| Caja MTC del NIST | 1 | 1 | 100,0 | 0 | 0 | 16 | 11,0 |
| Prensa de compresión v2.0 | 20 | 19 (1 error) | 99,7 | 0 | 3 | 112 | 3,5 |
| Extrusora Pro | 9 | 9 | 97,8 | 2 | 0 | 56 | 6,5 |
| Extrusora v2.0 | 8 | 8 | 100,0 | 0 | 0 | 64 | 5,1 |
| Inyectora v2.0 | 10 | 10 | 100,0 | 0 | 0 | 72 | 7,3 |
| Prensa de láminas | 18 | 18 | 99,7 | 0 | 3 | 114 | 10,3 |
| Trituradora Pro | 19 | 19 | 99,9 | 0 | 1 | 94 | 8,6 |
| Trituradora v2.0 | 10 | 10 | 98,2 | 0 | 9 | 52 | 11,8 |
| **Total** | **95** | **94** | **99,4** | **2** | **16** | **580** | |

## 4. Revisión a ojo de los 95 planos

Con hojas de miniaturas de los PDF y los casos dudosos a tamaño completo:

| Resultado | Planos | Qué pasa | ¿Lo ve el control? |
|---|---|---|---|
| Correctos | 79 | Placas con sus taladros (con tabla de taladros si son muchos), casquillos y arandelas en corte, ejes y bridas con taladros en circunferencia, ajustes H7 y chaflanes | — |
| Placas con elementos sin acotar | 12 | Chapas de corte láser con ventanas cuadradas, ranuras o entallas y pestañas en el borde. El lector de placas solo reconoce el contorno rectangular y los taladros circulares, no marca lo demás como no reconocido y la comprobación de volumen no lo delata (la placa de la tolva tiene un cociente de 1,02) | No |
| Escala o formato mal elegidos | 1 | Chapa de 1205 × 1205 mm a escala 1:5 en A3: la vista pisa el cajetín y tres cotas quedan fuera del margen | No (control 100) |
| Casquillos sin la longitud total | 2 | El separador de brida (anillo fino) y el cilindro de 578 mm de la extrusora Pro: la intención C1 no se coloca | Sí (error) |
| Error al generar | 1 | Remache superior de la prensa de compresión: eje con el diámetro mayor en los dos extremos y tramos de 1,6 mm; el constructor del eje falla («Sequence contains no elements»). El remache inferior, parecido, sí sale | Sí (estado «error») |

Además, las varillas roscadas M12 salen como Ø12 liso: el STEP no trae la rosca (limitación ya conocida, V4).

**Lectura.** Con piezas reales de máquinas, el «reconocida por completo» de las placas puede engañar: 12 de las 58 placas tenían elementos que el plano no acota. De las 95, 79 tienen un plano que se puede enseñar tal cual (83 %). Las mejoras que salen, por orden de lo que aportan:
1. que el lector de placas marque como no reconocidos los huecos no circulares y las entallas del contorno (comparando las caras de la pieza con las que explican sus parámetros), y después leerlos (chapa láser, V4);
2. que la escala y el formato se elijan para que la vista y sus cotas quepan fuera del cajetín, y que el control lo compruebe;
3. el eje con el diámetro mayor en los dos extremos;
4. la longitud total en casquillos muy largos o muy cortos.

Los planos de montaje de los conjuntos no se prueban: el sistema hace planos de piezas. Es la capacidad nueva que pide esta prueba.

## Archivos

- Conjuntos convertidos: `dataset/externo/nist_mtc/inventor/` y `dataset/externo/preciousplastic/inventor/<máquina>/` (fuera de git).
- Detecciones, inventarios y planos: `output/conjuntos/` (fuera de git).
- Herramientas: `scripts/inventor/importar_conjunto.ps1`, `scripts/inventor/conjunto.ps1`, `scripts/lectura/resumen_conjuntos.py`.
