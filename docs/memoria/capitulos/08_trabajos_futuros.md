# Trabajos futuros

**A corto plazo (dentro del TFG):**

0. **Referencias externas:**
   - incorporar a las reglas lo que las comparaciones con Leister y Precious Plastic (E-034, E-039) muestran que falta:
     - Ø de conos;
     - entrecaras, tanto de ejes como de agujeros hexagonales;
     - chaveteros interiores;
     - patrón cuadrado;
     - rosca por designación;
   - decidir con el tutor las convenciones del chavetero: por los centros o por los extremos, y t1 o d − t1;
   - ampliar la comparación de la colocación (E-043, 11 planos de Autodesk) con más planos nativos, y decidir con el tutor el lado preferente cuando hay una vista vecina, la isométrica y las vistas de detalle;
   - corregir en el código reutilizado la atribución de cada cota a su vista (por anclajes, no por la posición del texto) y repetir el A/B del QA;
   - las comparaciones con Precious Plastic, Autodesk y el NIST ya están hechas (E-039 a E-042). Del NIST queda comparar la brida CTC-05, que está en pulgadas;
   - un «modo chapa» del generador, si el tutor lo considera dentro del alcance: plano mínimo (contorno, espesor y distancias clave) cuando la pieza se define por su archivo de corte (E-040);
   - una variante de R-P2 para placas simétricas: situación desde el eje de simetría o tabla de taladros cuando hay muchos (E-041);
   - buscar escuadras y bloques mecanizados con 3D y plano de taller, que siguen siendo las familias con menos referencias.
0. **Perfil de estilo y su aprendizaje:**
   - que el lado de bridas, casquillos y escuadras salga también del perfil, recomponiendo su hoja;
   - añadir al perfil las tablas (la isométrica ya forma parte de él desde E-077);
   - validar el aprendizaje con planos humanos de varios autores, separados por autor, y calibrar la confianza de cada parámetro (V11).
0. **Reconocimiento de elementos (V9):**
   - etiquetar a mano unas cuantas piezas reales complejas: las sencillas ya se miden con las etiquetas de la lectura con reglas (E-063);
   - equilibrar las formas de partida de las piezas genéricas: las chapas (E-064) mejoran mucho las piezas reales pero empeoran algo las placas y casquillos sintéticos;
   - ampliar las piezas genéricas con los casos que aún fallan (E-055): ranuras estrechas, radios interiores a lo largo de una arista y agujeros hechos en la propia revolución;
   - extender la lectura con reglas a las escuadras, y añadir a las familias los chaflanes de agujeros y cubos y los agujeros escalonados que tienen las bridas y los adaptadores reales (E-059);
   - en la placa general, el contorno con pestañas y entallas de las placas de chapa, y la colocación de las notas de taladros cuando hay varios grupos (E-060); la tabla de taladros ya está hecha (E-061);
   - probar el complemento de Inventor instalado (V7, E-057).
0. **Casos pendientes de colocación:**
   - recolocar notas y símbolos cuando una línea auxiliar anclada los atraviesa;
   - el cruce del Ø con la cota del chavetero en el corte de los ejes.
1. **Etapa 2 de la arquitectura:** trasladar al `Colocador` la colocación de ejes, bridas, casquillos y escuadras, como ya se ha hecho en las placas.
2. **Banco de referencia:** reunir los primeros 27 casos:
   - ejercicios de Expresión Gráfica u Oficina Técnica de la UPV corregidos por profesores (GOLD);
   - Inventor Sample Files: términos revisados (uso local y no comercial) y 10 planos de pieza acotados revisados en Inventor (E-037);
   - pares de fabricante y de proyectos abiertos (Leister, Precious Plastic, NIST), ya reunidos en `dataset/externo`;
   - eje_001 acotado a mano por el autor.
3. **Contraste normativo:** revisar cada regla del generador con el texto UNE en AENORmás y anotar el apartado.
4. **Aprendizaje automático con referencias.** El circuito ya está montado y verificado con datos sintéticos (capítulo 6), pero ahí solo reaprende las reglas. Se reorienta a dos tareas que generalizan a datos reales [PENDIENTE: acordarlo con el tutor, duda 11]:
   - **aprender el perfil de estilo** (lado de las cotas, filas, referencias, orientación del texto, vistas) a partir de los planos de un autor o de una empresa, y medir si lo reproduce con planos que el modelo no ha visto;
   - **reconocer elementos** (taladros, roscas, chaveteros, alojamientos, ranuras) en piezas no generadas: se entrena con los datos sintéticos propios y se evalúa con las referencias externas;
   - en ambos casos, una **confianza calibrada** por decisión, para marcar lo dudoso en lugar de decidirlo.

   Para las decisiones de necesidad de cota siguen haciendo falta candidatas a partir de todas las aristas del modelo, para reproducir el desbalance real.
5. **Evaluación humana ciega** con 2–3 evaluadores y medición del acuerdo entre ellos, junto con la **medida del tiempo que ahorra** revisar un plano generado frente a acotarlo a mano, y las correcciones que necesita.
6. **Informe de justificación por plano:** cada cota con su regla, el apartado de la norma, su nivel de decisión y la nota de calidad del plano (se apoya en el validador A).
7. **Perfil de estilo como configuración:** sacar del código las decisiones de estilo (nivel C), como el cajetín, la orientación del texto, el lado de los Ø, las filas, la isométrica o las tolerancias generales, para que cada empresa las ajuste sin programar.

**A medio plazo:**

- adaptación al estilo de una empresa con pocos ejemplos, con un piloto en una empresa real;
- revisión automática de planos existentes: cotas que faltan o sobran, legibilidad, cumplimiento de la norma y desviaciones del estilo de la empresa;
- sugerencia de ajustes, tolerancias y rugosidades según el tipo de elemento, aprendida de lo que usa cada empresa y siempre sujeta a la aprobación de una persona;
- dar de alta las familias de piezas de una empresa a partir de sus modelos con parámetros, sin programarlas;
- nuevas familias (carcasas, bloques, chapa);
- tolerancias geométricas (UNE-EN ISO 1101). Las piezas del NIST ya dan 221 tolerancias y 78 datums leídos de su PMI con los que contrastarlas (E-042);
- adaptadores para otros sistemas CAD, apoyados en la separación entre intención y ejecución.
