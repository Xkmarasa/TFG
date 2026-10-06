# Conclusiones

[PENDIENTE: redactar las conclusiones finales cuando terminen los modelos de aprendizaje automático y la evaluación frente a planos de referencia. Estas son las **conclusiones parciales** a 2026-09-30.]

## Conclusiones parciales

1. **Los datos sintéticos resuelven el problema del enlace cota↔modelo.** Los planos manuales no conservan qué característica 3D define cada cota (riesgo R6). El generador lo registra por construcción, en 3.145 cotas de 240 piezas, y cada una se autovalida midiendo el modelo.
2. **Separar la intención de la presentación funciona y se puede verificar.** La capa de intención, independiente del CAD, reproduce exactamente las decisiones de la versión anterior y permite cambiar la colocación sin alterar qué se acota. Con esa separación, y midiendo ambas versiones con las mismas reglas, la puntuación media de los 240 planos sube de 91,7 a 99,5 sin empeorar ningún plano. Los planos con números sobre líneas u otros elementos bajan de 110 a 5.
3. **El código reutilizado no debe arrastrar calibraciones ajenas.** El optimizador de colocación, calibrado para el estilo de otra empresa, empeoraba los planos hasta que se parametrizó con la norma del proyecto.
4. **Un validador también debe validarse.** El analizador reutilizado produjo tres tipos de falso positivo que se identificaron y documentaron:
   - taladros definidos por nota «N× Ø»;
   - diámetros acotados con cota lineal Ø;
   - jerarquía de series medida respecto a anclajes a distinta altura.

   Esto justifica validar en varios niveles independientes y no fiarse de una sola métrica.
5. **Medir bien es tan difícil como colocar bien.** Los tres avances más importantes en legibilidad llegaron por mejorar la medida, no la colocación:
   - alinear el optimizador con el analizador;
   - incorporar la regla del autor;
   - medir el texto con su caja real, poniendo horizontal el texto de los Ø y los radios.

   La revisión humana detectó dos defectos que ningún control automático veía.
6. **Separar restricción, heurística y estilo** delimita qué puede aprenderse de los datos sintéticos y qué exige planos de referencia.
7. **Con datos sintéticos, el aprendizaje automático solo reaprende las reglas del generador.** Los primeros modelos lo confirman: sirven para verificar el circuito, pero no miden calidad profesional. Las decisiones de estilo, como el lado de colocación, son las más difíciles y exigen planos de referencia.
8. **La restricción de coste cero es viable** para un TFG de este tipo: licencia educativa, software libre y normas accesibles a través de la Biblioteca UPV.

## Relación con los estudios cursados

[PENDIENTE (autor): asignaturas del Grado en Ingeniería Informática aplicadas en el trabajo (por ejemplo, ingeniería del software, algoritmia, bases de datos, aprendizaje automático o sistemas inteligentes) y competencias transversales de la UPV que se han trabajado.]

## Lecciones aprendidas

- Medir antes de cambiar. Cada mejora se adoptó tras una comparación A/B con las mismas semillas.
- Registrar cada paso en la bitácora desde el primer día. Esta memoria se ha podido redactar a partir de ella.
- En la automatización de CAD, muchos errores son de estado: documentos que no han terminado de cargar, bocetos sobreacotados o documentos huérfanos tras un fallo. Conviene comprobar el estado antes de actuar y cerrar siempre lo que se abre.
