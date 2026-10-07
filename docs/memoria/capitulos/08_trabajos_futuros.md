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
   - comparar también la colocación (vista y lado);
   - extender la comparación al resto de fuentes de E-036. Requiere un lector de PMI AP242 para el NIST y comparar las placas mecanizadas de Autodesk con sus `.idw`. El lector de placas (E-040) ya existe, y la huella cuenta las cotas por coordenadas y todas las hojas (E-038);
   - un «modo chapa» del generador, si el tutor lo considera dentro del alcance: plano mínimo (contorno, espesor y distancias clave) cuando la pieza se define por su archivo de corte (E-040);
   - buscar escuadras y bloques mecanizados con 3D y plano de taller, que siguen siendo las familias con menos referencias.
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
4. **Modelos de aprendizaje automático con referencias:** el circuito ya está montado y verificado con datos sintéticos (capítulo 6). Falta entrenarlo con planos de referencia. Habrá que generar candidatas a partir de todas las aristas del modelo, para reproducir el desbalance real, y añadir rasgos de composición para las decisiones de estilo.
5. **Evaluación humana ciega** con 2–3 evaluadores y medición del acuerdo entre ellos.

**A medio plazo:**

- adaptación al estilo de una empresa con pocos ejemplos;
- nuevas familias (carcasas, bloques, chapa);
- tolerancias geométricas (UNE-EN ISO 1101);
- adaptadores para otros sistemas CAD, apoyados en la separación entre intención y ejecución.
