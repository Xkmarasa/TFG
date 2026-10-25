# Conclusiones

[PENDIENTE: redactar las conclusiones finales cuando terminen los modelos de aprendizaje automático y la evaluación frente a planos de referencia. Estas son las **conclusiones parciales** a 2026-10-19.]

## Conclusiones parciales

1. **Los datos sintéticos resuelven el problema del enlace cota↔modelo.** Los planos manuales no conservan qué característica 3D define cada cota (riesgo R6). El generador lo registra por construcción, en 3.145 cotas de 240 piezas, y cada una se autovalida midiendo el modelo.
2. **Separar la intención de la presentación funciona y se puede verificar.** La capa de intención, independiente del CAD, reproduce exactamente las decisiones de la versión anterior y permite cambiar la colocación sin alterar qué se acota. Con esa separación, y midiendo ambas versiones con las mismas reglas, la puntuación media de los 240 planos sube de 91,7 a 99,5 sin empeorar ningún plano. Los planos con números sobre líneas u otros elementos bajan de 110 a 5.
3. **El código reutilizado no debe arrastrar calibraciones ajenas.** El optimizador de colocación, calibrado para el estilo de otra empresa, empeoraba los planos hasta que se parametrizó con la norma del proyecto.
4. **Un validador también debe validarse.** El analizador reutilizado produjo tres tipos de falso positivo que se identificaron y documentaron:
   - taladros definidos por nota «N× Ø»;
   - diámetros acotados con cota lineal Ø;
   - jerarquía de series medida respecto a anclajes a distinta altura.

   Además, una métrica del QA (distancia del texto a su vista) era siempre 0. El código reutilizado atribuía cada cota a su vista por la posición del texto, que normalmente está fuera de ella (E-043).

   Esto justifica validar en varios niveles independientes y no fiarse de una sola métrica.
5. **Medir bien es tan difícil como colocar bien.** Los tres avances más importantes en legibilidad llegaron por mejorar la medida, no la colocación:
   - alinear el optimizador con el analizador;
   - incorporar la regla del autor;
   - medir el texto con su caja real, poniendo horizontal el texto de los Ø y los radios.

   La revisión humana detectó dos defectos que ningún control automático veía.
6. **Separar restricción, heurística y estilo** delimita qué puede aprenderse de los datos sintéticos y qué exige planos de referencia.
7. **Con datos sintéticos, el aprendizaje automático solo reaprende las reglas del generador.** Los primeros modelos lo confirman: sirven para verificar el circuito, pero no miden calidad profesional. Las decisiones de estilo, como el lado de colocación, son las más difíciles y exigen planos de referencia.
8. **La restricción de coste cero es viable** para un TFG de este tipo: licencia educativa, software libre y normas accesibles a través de la Biblioteca UPV.
9. **Las reglas del generador coinciden con la práctica de delineantes reales en lo esencial.** Se compararon dos fuentes distintas con sus modelos 3D:
   - Leister: 13 planos de cliente;
   - Precious Plastic: 32 planos de taller de ejes y discos.

   En las dos, las reglas reproducen alrededor del 70 % de lo que acota el delineante, y el 86–87 % si se cuentan las formas equivalentes de dar la misma información. En los planos de taller, además, el delineante pone el 74 % de las cotas que propondrían las reglas (el 48 % en los de cliente). En 60 placas (E-040) se repite el 67 % en un sentido, pero en el otro baja al 30 %. La razón es que la mayoría son de chapa cortada por láser: la define su archivo de corte y el plano no sitúa los taladros. En placas mecanizadas simétricas (E-041), el delineante da casi siempre la misma información que las reglas, pero desde el centro o con una tabla de taladros, no desde una esquina.

Lo que falta en las reglas es concreto y abordable: entrecaras, chaveteros interiores, conos y roscas por designación. Además, el tipo de plano (de taller, de cliente o de chapa) decide qué cotas se esperan. [PENDIENTE: confirmar con el tutor qué se incorpora y qué tipo de plano es el objetivo (dudas 4 y 5).]
10. **Las referencias externas exigen herramientas propias de lectura y de verificación.** Cada fuente codifica el plano de una forma distinta:
    - texto con fuentes de símbolos en Solid Edge;
    - símbolos dibujados en SolidWorks;
    - cotas con texto en trazos o solo como PMI 3D en el NIST;
    - cotas por coordenadas en Inventor.

    Hubo que validar a mano cada extractor y corregir dos fallos de medida del validador antes de dar ninguna cifra. En la PMI del NIST, además, la unidad de cada cota puede no ser la del modelo: tres piezas en mm tienen cotas en pulgadas (E-042).

11. **El estilo de dibujo se puede expresar como un perfil de pocos parámetros y aprender de unos pocos planos.**
    - El perfil de estilo separa lo que una empresa elige de lo que exigen la pieza y la norma.
    - Cambiarlo no empeora la calidad medida: la regla de legibilidad se mantiene, gracias a la reparación en dos fases.
    - Con perfiles conocidos, unos 10 planos de una familia que sigue el perfil bastan para recuperarlo exactamente (E-046 a E-050).
    - El lado preferente se aplica también en bridas, casquillos y escuadras si el perfil lo pide (E-098). Así, un perfil aprendido de los planos de una empresa cambia sus planos en todas las familias, y el revisor no marca como desviación un plano del propio producto.
    - Leer también las cotas de las vistas en corte da 2,3 veces más evidencias, pero el revisor daba falsas desviaciones (E-100). La causa eran las series encajadas entre dos vistas, cuyas filas impone el hueco. Sin ellas, como ya se hacía con el lado, no hay falsas desviaciones y se detectan todos los defectos de estilo inyectados (E-105).

12. **Para reconocer elementos en piezas nuevas, los datos sintéticos tienen que variar la forma, no solo los elementos.**
    - Un clasificador de caras entrenado con las cinco familias reaprende el generador: es casi perfecto por piezas y generaliza poco a una familia que no ha visto.
    - Añadir a las familias elementos de otras no lo arregla.
    - Las piezas genéricas sí: sin ver ninguna familia, el modelo reconoce los elementos de las cinco con un F1 medio de 0,86, frente a 0,71 (E-053 a E-055).
    - Con chapas en el entrenamiento y cuatro rasgos más (pasante o ciego, barrido de los arcos, el cilindro exterior como eje de referencia y la convexidad de las vecinas cilíndricas), llega a 0,96 en piezas reales y 0,93 en las familias que no ha visto (E-064, E-104 a E-109). Entrenado con todos los datos propios, el primer modelo versionado (v0.1, E-113) acierta el 98,9 % de las caras en 84 piezas reales sencillas. Los rasgos salieron de mirar qué caras fallaban, no de añadir datos.

13. **Leer la pieza del cliente es tan necesario como acotarla.** El generador solo sirve fuera del laboratorio si obtiene los parámetros de la familia de la geometría de una pieza ajena. Con lectores por reglas para las cinco familias y la detección de la familia por el volumen, en las piezas sintéticas el plano hecho a partir de la lectura sale igual que el de la pieza generada, y en piezas reales de Precious Plastic se reconocen por completo 23 de 119 (E-051 a E-062, E-102). Lo que no encaja se informa, en lugar de inventarse.

14. **Un revisor de planos se puede evaluar con una verdad exacta.** Inyectando defectos conocidos en planos propios, el revisor detecta 344 de 353 de ocho tipos (97 %), sin falsas alarmas en 60 planos limpios (E-073 a E-078). Con el defecto de «primera fila» en una serie de estilo y las cotas de los cortes leídas, detecta los 377 (E-105). Lo decisivo fue unir cada cota al elemento del modelo que mide: la comprobación por valores no veía la falta de un Ø si otro elemento tenía el mismo valor. Con planos de otras empresas aparecen recursos que un generador propio no usa (tablas de taladros, cotas por coordenadas, pulgadas) y que hay que leer antes de juzgar (E-080). Falta medirlo con planos de una empresa.

15. **Sustituir código reutilizado exige el mismo rigor que cualquier mejora.** La colocación, el control de calidad y la geometría de la hoja se reescribieron con código propio y se compararon con el reutilizado con las mismas semillas y el mismo instrumento: la colocación propia sube la media de 97,2 a 99,3 sin empeorar ningún plano (E-067 a E-069). Al hacerlo aparecieron dos fallos de medida que también tenía el código reutilizado: anclajes de las cotas mal leídos y circunferencias que no se veían como obstáculo (E-068, E-072).

16. **Un control que no empeora no basta: hay que mirar los planos.** Cuatro veces, un cambio daba «ninguno peor» según el control y la revisión a ojo encontró lo contrario o algo que el control no ve:
    - un casquillo con el símbolo sobre la etiqueta «A-A» (E-091);
    - siete ejes con el texto del Ø h6 sobre la silueta en lugar de su línea sobre el símbolo, con la misma puntuación (E-094);
    - una auxiliar que cruzaba el corte de una brida (E-098);
    - 29 de 50 bridas con la serie de espesores dentro del agujero desde la primera versión, que el control puntuaba con 100 (E-101).

    Por eso cada A/B de colocación se completa con la verdad del PDF, medida con herramientas propias, y con la revisión a ojo de los planos que cambian.

## Relación con los estudios cursados

[PENDIENTE (autor): asignaturas del Grado en Ingeniería Informática aplicadas en el trabajo (por ejemplo, ingeniería del software, algoritmia, bases de datos, aprendizaje automático o sistemas inteligentes) y competencias transversales de la UPV que se han trabajado.]

## Lecciones aprendidas

- Medir antes de cambiar. Cada mejora se adoptó tras una comparación A/B con las mismas semillas.
- Registrar cada paso en la bitácora desde el primer día. Esta memoria se ha podido redactar a partir de ella.
- Desconfiar de una mejora demasiado buena. La de las piezas aleatorias (E-054) era una fuga entre el entrenamiento y la prueba.
- Mirar los planos que cambian aunque el control diga que ninguno empeora: el control solo ve lo que se le ha enseñado a ver (conclusión 16).
- En la automatización de CAD, muchos errores son de estado: documentos que no han terminado de cargar, bocetos sobreacotados o documentos huérfanos tras un fallo. Conviene comprobar el estado antes de actuar y cerrar siempre lo que se abre.
- Con datos de terceros hay que leer dos cosas antes de descargar nada: la licencia del archivo y las condiciones de la web. Las de Autodesk prohíben la descarga automática, y la copia obtenida así se sustituyó por una descarga manual.
