# Trabajos futuros

**A corto plazo (dentro del TFG):**

1. **Validación con personas y con planos reales.** Es lo que más falta: toda la evidencia actual es técnica (datos sintéticos y defectos inyectados).
   - Evaluación de al menos 10 planos reales por un profesional: avisos del revisor marcados como correctos o no, con la hoja de validación (E-085), y planos generados comparados con los suyos.
   - Evaluación ciega con 2–3 evaluadores y medida del acuerdo entre ellos (kit preparado).
   - Medida del tiempo que ahorra revisar un plano generado frente a acotarlo a mano (protocolo preparado, E-048).
   - Validar el aprendizaje del estilo con planos humanos de varios autores, separados por autor [PENDIENTE: acordarlo con el tutor, duda 11].
   - Completar el banco de referencia con casos GOLD: ejercicios de Expresión Gráfica u Oficina Técnica corregidos por profesores y la pieza propia eje_001 acotada a mano por el autor.
2. **Reglas para piezas reales** (lo que las comparaciones con Leister y Precious Plastic muestran que falta, E-034, E-039): Ø de conos, entrecaras, chaveteros interiores, patrón cuadrado y rosca por designación. Decidir con el tutor las convenciones del chavetero (por los centros o por los extremos; t1 o d − t1) y si entra un «modo chapa»: plano mínimo cuando la pieza se define por su archivo de corte (E-040). En placas simétricas, situar los taladros desde el eje de simetría, como hacen los delineantes (E-041).
3. **Perfil de estilo:** el lado de las series que hoy tienen al otro lado una vista vecina o anotaciones (los Ø del corte de la brida, la serie del casquillo con engrase), recomponiendo su hoja (las que pueden ir a los dos lados ya lo siguen, E-098); la primera fila «corta» del generador en series de dos filas (bridas, casquillos, escuadras), que hoy rebaja la confianza de la primera fila aprendida (E-105); añadir las tablas al perfil; decidir con el tutor el lado preferente cuando hay una vista vecina y si se usan vistas de detalle (duda 20).
4. **Lectura de piezas:** en las placas de chapa, los huecos no pasantes, los huecos en L o con radios distintos, las esquinas escalonadas con radios y los cantos inclinados, que se siguen informando como no reconocidos (las ventanas, los colisos, las entallas rectangulares y las esquinas recortadas ya se leen y se acotan en la tabla, E-121, y también las esquinas escalonadas de las chapas de unión por dientes, E-122); que el control vea las marcas que se pisan entre sí o con el contorno; los chaflanes interiores y los agujeros escalonados de bridas y casquillos (en las bridas, el chaflán de la boca del agujero ya se lee, E-102, y el rebaje de centrado, en un parche que falta validar, E-103); los agujeros interiores y las entrecaras de los ejes; las roscas de un STEP.
5. **Reconocimiento de elementos (V9):** etiquetar a mano unas cuantas piezas reales complejas; las ranuras de los ejes, que son lo más flojo desde E-109 (la familia de los ejes queda en 0,80); ampliar las piezas genéricas con los casos que fallan (ranuras estrechas, radios interiores a lo largo de una arista). Con los rasgos de E-107 a E-109, las chapas ya no empeoran las familias sintéticas.
6. **Casos de colocación pendientes:** recolocar las notas cuando una línea de cota las atraviesa (los símbolos de rugosidad ya se mueven, E-090 y E-091); en el modelo de cotas, las directrices de notas sobre etiquetas de corte y la interrupción de la línea de cota que hace Inventor alrededor de un texto (la prolongación de las líneas ya está, E-094); las auxiliares sobre la etiqueta de corte en 4 ejes y 6 placas, que piden mover la línea de corte o su etiqueta; un margen para los textos junto a esas etiquetas; el cruce del Ø del corte con la serie de longitudes en algunos ejes.
7. **Contraste normativo:** revisar cada regla del generador con el texto UNE en AENORmás y anotar el apartado en el catálogo de reglas.
8. **Investigación con el código reutilizado:** corregir la atribución de cada cota a su vista (por anclajes, no por la posición del texto) en el lector reutilizado y repetir el A/B de su QA; comparar la brida CTC-05 del NIST, que está en pulgadas.

**A medio plazo (aplicación industrial):**

- un piloto con una empresa: su familia de piezas, su cajetín y su estilo, midiendo el tiempo de alta de la familia (plantilla preparada, E-076) y el tiempo ahorrado;
- el revisor con planos de empresas: medir su precisión con la hoja de validación y ampliar lo que lee (tablas de punzonado de chapa, conjuntos);
- sugerencia de ajustes, tolerancias y rugosidades según el tipo de elemento, aprendida de lo que usa cada empresa y siempre sujeta a la aprobación de una persona (V10);
- conjunto de demostración con piezas propias: hecho, con su tornillería (E-117, E-119);
- planos de montaje: hechos, con cortes para los componentes ocultos (E-114 a E-116). La tornillería ya no se corta a lo largo (E-119). Faltan los componentes que ningún corte horizontal deja ver, la tornillería dentro de subconjuntos o sin un nombre que la identifique, y que el revisor lea también planos de montaje;
- el asistente que explica el informe de justificación (E-123): evaluarlo con casos guardados y con técnicos, comprobar la licencia del modelo e integrarlo en el complemento;
- piezas genéricas, empezando por las de revolución, apoyadas en el reconocimiento de elementos;
- nuevas familias (carcasas, bloques, chapa plegada) solo si las pide un cliente;
- tolerancias geométricas (UNE-EN ISO 1101). Las piezas del NIST ya dan 221 tolerancias y 78 datums leídos de su PMI con los que contrastarlas (E-042);
- adaptadores para otros sistemas CAD, apoyados en la separación entre intención y ejecución.
