# Evidencias de estilo de los cortes, sin las series encajadas entre dos vistas (E-105)

E-100 hizo que el extractor de estilo leyera las cotas de las vistas en corte, pero no se adoptó: el revisor daba 13 falsas desviaciones de estilo en 60 planos limpios (`E-100_vistas_en_corte.md`). E-105 lo completa con dos cambios:

1. **Aprendizaje y revisor** (`aprender.evidencias`): una serie encajada entre su vista y otra vista vecina de ese lado no cuenta para las filas, como ya no contaba para el lado (§10). Así quedan fuera los Ø del corte de la brida, la serie de debajo del eje (junto al corte A-A) y la del casquillo con engrase.
2. **Evaluación** (`Defectos.cs`, «primera_fila»): el defecto se inyecta en una serie de estilo, de dos filas o más y en un lado sin vista vecina. Antes eran las horizontales de debajo de la primera vista, que en los ejes es la serie encajada y en bridas y casquillos no existe, porque la primera vista es la circular. Hay 45 copias, frente a 21: 10 ejes, 10 placas, 10 escuadras, 6 bridas, 6 casquillos y 3 placas generales.

Evaluado el 2026-10-18, sin generar planos nuevos: las revisiones guardadas de los 60 planos limpios y de las copias, más las 45 copias nuevas revisadas con los dos extractores.

## 1. Revisor: defectos inyectados (los 7 tipos de E-078 y la «primera fila» nueva)

| Extractor | Aprendizaje | «Primera fila» detectados | Total | Desviaciones de estilo en los 60 limpios |
|---|---|---|---|---|
| De antes | de antes | 18 de 45 | 350 de 377 (93 %) | 0 |
| De antes | sin las series encajadas | 18 de 45 | 350 de 377 (93 %) | 0 |
| Nuevo (E-100) | de antes | 45 de 45 | 377 de 377 (100 %) | **13** |
| **Nuevo (E-100)** | **sin las series encajadas** | **45 de 45** | **377 de 377 (100 %)** | **0** |

Con el extractor de antes se escapan 27: los 10 de los ejes, porque no lee su serie de arriba (sus cotas van a aristas sin punto); los 6 de las bridas y los 6 de los casquillos, porque no lee sus cortes; 4 de las escuadras y 1 de las placas generales. Con el nuevo se ven todos, y la exclusión quita las falsas desviaciones. Las demás categorías no cambian: 0 falsas alarmas de cotas que faltan o repetidas, de escala y de cajetín.

**Alcance.** El 100 % es sobre defectos inyectados en planos propios (60 planos de seis familias): no mide los errores de un delineante. Mover una serie entera 5 mm es un defecto claro. La cifra de antes, 344 de 353 (97 %), se midió con la inyección vieja y no se puede comparar con esta.

## 2. Aprendizaje del perfil (validación de V6 con la verdad coherente de E-100)

Lado horizontal acertado con 3 / 10 / 20 planos (`validacion_v6_e105_antes.md` y `validacion_v6_e105_despues.md`, los dos con la exclusión):

| Perfil | Extractor de antes | Extractor nuevo |
|---|---|---|
| Lados de la norma (abajo) | 100 / 100 / 100 % | 87 / 97 / 100 % |
| Empresa de ejemplo (arriba) | 10 / 27 / 33 % | 60 / 90 / 100 % |
| Holgado (abajo; verticales a la izquierda) | 100 / 100 / 100 %; vertical 63 / 97 / 100 % | 87 / 97 / 100 %; vertical 93 / 100 / 100 % |

- La primera fila y el paso se aprenden exactos con todos los planos, y con 3 planos el error es menor (0,17 mm frente a 0,33).
- La confianza de la primera fila es media. Sin la exclusión era baja.
- Con el perfil de ejemplo, el lado horizontal pasa de salir mal a salir bien.

## 3. Planos humanos

37 planos de las muestras de Autodesk, solo en investigación:
- el extractor nuevo lee 171 cotas lineales, frente a 169: en esos planos casi todas las cotas tienen un punto de anclaje que la API da;
- el perfil aprendido apenas cambia: primera fila de 12,6 frente a 12,7 mm, paso de 10,9 frente a 10,8, los dos con confianza baja, como en E-050.

**Decisión:** adoptados el extractor de E-100, la exclusión y la inyección nueva. La generación no cambia: el extractor no interviene al generar, y las 280 piezas salieron iguales con él (`output/ab/e098e`).
