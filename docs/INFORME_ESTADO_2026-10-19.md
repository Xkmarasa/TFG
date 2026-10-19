# Informe del estado del proyecto a 19 de octubre de 2026

TFG «IA para la automatización inteligente de planos de fabricación» · Grado en Ingeniería Informática (UPV)

Este informe es una **foto fechada** del proyecto. Para cada apartado explica qué es, dónde está en el repositorio, qué se ha conseguido y qué falta. No sustituye a los documentos vivos:
- el estado y el punto de reanudación, en `docs/ESTADO_Y_TRABAJO_PENDIENTE.md`;
- el historial de cada paso, en la bitácora (`docs/memoria/Bitacora_TFG.docx`, entradas E-001 a E-110).

Las cifras salen de los informes de `experiments/` y de la bitácora. Precios, clientes y estrategia comercial están solo en `docs/PLAN_COMERCIAL.md`.

## 1. Resumen

El proyecto construye un sistema para Autodesk Inventor con tres funciones:
- **genera** planos de fabricación acotados a partir del modelo 3D de una pieza;
- **revisa** planos que ya existen;
- **se adapta al estilo** de cada empresa, aprendido de unos pocos planos suyos.

Justifica cada cota y cada aviso con la regla y la norma UNE-EN ISO que los respaldan, y todo se ejecuta en local. Es un TFG y también la base de un producto que el autor quiere vender: ante dos tareas, va antes la que acerca a la venta, sin dejar de ser un TFG defendible.

**En qué punto está:**
- **Funciona de principio a fin.** Genera planos de cinco familias de piezas, lee piezas ajenas de esas familias, revisa planos, aprende el estilo y reconoce elementos. Todo se empaqueta como un complemento de Inventor instalable, con licencia de prueba y solo con código propio.
- **Toda la evidencia es técnica:** datos sintéticos propios, defectos inyectados y referencias de terceros usadas solo para investigar. Todavía no hay ninguna evaluación de un profesional ni ninguna medida del tiempo ahorrado.
- **Próximos hitos:** la reunión con el tutor (A1) y 10 planos o piezas reales evaluados por un profesional (A7).

**Cifras principales:**

| Indicador | Valor | Fuente |
|---|---|---|
| Pasos documentados | 110 entradas de bitácora, del 2026-09-26 al 2026-10-19 | `docs/memoria/bitacora.json` |
| Dataset sintético | 240 piezas de 5 familias y 40 placas generales; 3.145 cotas, todas comprobadas contra el modelo | `dataset/synthetic/` |
| Arquitectura v1.0 frente a v0.9 | Puntuación media de 91,7 a 99,5 con el mismo analizador; ningún plano peor | Memoria, cap. 6 |
| Legibilidad, control actual (más estricto desde E-094) | 99,3 de media y 12 errores en 280 planos | `experiments/colocacion/AB_prolongacion_de_lineas.md` |
| Revisor de planos | Detecta los 377 defectos de 8 tipos inyectados en planos propios, sin falsas alarmas en 60 planos limpios | `experiments/revision/evaluacion_v8_e105.md` |
| Aprendizaje del estilo | Unos 10 planos bastan para recuperar un perfil conocido; con confianza alta acierta el 99,9 % | Memoria, cap. 6 |
| Reconocimiento de elementos | 0,93 de media en familias sintéticas que no ha visto; 0,957 en piezas reales sencillas (investigación) | `experiments/ml_v9/cilindro_convexo.md` |
| Lectura de piezas reales (investigación) | 23 de 119 piezas de Precious Plastic reconocidas por completo | `experiments/lectura/` |
| Reglas frente a delineantes (investigación) | Reproducen ~70 % de lo que acota el delineante (86–87 % contando formas equivalentes) | Memoria, cap. 6 |
| Pruebas automáticas | C# 43 de 43; Python 71 de 71 (2026-10-19) | `cad/tools/SyntheticGen.Tests`, `tests/` |
| Evaluación con personas | Ninguna todavía (kit, protocolo y hoja de validación preparados) | `docs/CONTACTO_EVALUADORES.md` |

## 2. Mapa del repositorio: dónde está cada apartado

| Apartado | Dónde | Documento de referencia |
|---|---|---|
| Generador: familias, vistas, colocación, control, revisor, lectores de piezas, extracción de caras | `cad/tools/SyntheticGen` (C#, con Inventor) | `docs/criterios_acotacion_sinteticos.md` |
| Capa de intención, perfil de estilo, plantillas y licencia (sin Inventor) | `cad/tools/SyntheticGen.Intenciones` | `docs/DRAWING_INTENT.md`, `docs/ARBOL_DECISION_ACOTACION.md` |
| Geometría de la hoja (cajas, segmentos, forma de las cotas) | `cad/tools/Planos.Geometria` | Memoria, cap. 5 |
| Complemento de Inventor (cuatro botones) | `cad/tools/SyntheticGen.AddIn` | `cad/tools/SyntheticGen.AddIn/LEEME.md` |
| Herramienta del autor para emitir licencias (no se distribuye) | `cad/tools/Licencias` | `docs/producto/GUIA_DE_USO.md` (Licencia) |
| Compilar, instalar, probar y empaquetar el producto | `cad/tools/Construir-Producto.ps1`, `Instalar-Producto.ps1`, `Probar-Producto.ps1`, `Empaquetar-Producto.ps1` | ESTADO §4 |
| Pruebas de C# | `cad/tools/SyntheticGen.Tests` | — |
| Perfiles de estilo de ejemplo | `cad/perfiles/` | `docs/producto/GUIA_DE_USO.md` |
| Código reutilizado de 3DDescomposer (solo investigación; el producto no lo usa) | `cad/src` | `docs/AUDITORIA_PROPIEDAD.md` |
| Python: informes de justificación, estilo, revisión, reconocimiento de elementos y validación | `src/drawing_ai/` (`informes`, `estilo`, `revision`, `ml`, `validation`) | Memoria, cap. 5 |
| Órdenes de consola | `scripts/` (`informes`, `estilo`, `revision`, `ml`, `lectura`, `validacion`, `verificacion`, `familia`) | ESTADO §4 |
| Pruebas de Python | `tests/` | — |
| Dataset sintético propio | `dataset/synthetic/` | `dataset/synthetic/README.md` |
| Referencias de terceros (solo investigación, fuera de git) | `dataset/externo/` | `dataset/externo/README.md` |
| Banco de referencia (estructura y esquemas; sin casos todavía) | `benchmark/` | `docs/VALIDACION_TRES_NIVELES.md` |
| Informes de cada A/B y evaluación; cambios sin validar | `experiments/` (parches en `experiments/pendiente/`) | `experiments/pendiente/LEEME.md` |
| Lotes, referencias de los A/B y caras extraídas (fuera de git) | `output/` | ESTADO §6 |
| Producto compilado e instalador de un solo archivo (fuera de git) | `dist/producto`, `dist/PlanosTFG-Instalador.exe` | `docs/producto/GUIA_DE_USO.md` |
| Memoria, bitácora y su generador de Word | `docs/memoria/` (`capitulos/*.md`, `bitacora.json`, `generador/`, `img/`) | §3.11 de este informe |
| Normativa y catálogo de reglas | `docs/normativa/` | `docs/normativa/REGLAS_ACOTACION_Y_COMPOSICION_PLANOS.md` |
| Validación con personas | `docs/CONTACTO_EVALUADORES.md`, `docs/PROTOCOLO_MEDIDA_TIEMPO.md`, kit ciego en `output/evaluacion_ciega_v09_v10` | `docs/VALIDACION_TRES_NIVELES.md` |
| Decisiones para el tutor | `docs/DUDAS_TUTOR.md` y `.docx` (20 dudas) | — |
| Plan comercial, competencia y propiedad | `docs/PLAN_COMERCIAL.md`, `docs/HERRAMIENTAS_COMERCIALES_2026.md`, `docs/AUDITORIA_PROPIEDAD.md` | — |
| Resumen para un análisis externo | `docs/DOSIER_ANALISIS_EXTERNO.md` | — |

## 3. Estado por apartado

### 3.1 Generador de planos y dataset sintético

**Qué es.** Modela en Inventor piezas paramétricas de cinco familias (ejes, bridas, casquillos, placas y escuadras) y hace su plano acotado. Cada cota registra la característica 3D que define, lo que resuelve el enlace entre la cota y el modelo que los planos hechos a mano no conservan.

**Dónde.** `cad/tools/SyntheticGen` (`Eje.cs`, `Brida.cs`, `Casquillo.cs`, `Placa.cs`, `Escuadra.cs`, sus `*Drawing.cs` y `Pipeline.cs`) y `dataset/synthetic/`.

**Logros.**
- 240 piezas (50 ejes, 50 bridas, 20 casquillos, 80 placas y 40 escuadras) y 40 placas generales; 3.145 cotas comprobadas contra el modelo; completitud del modelo al plano sin huecos (2.909 intenciones).
- Arquitectura por capas: intención → vistas → asignación → colocación → creación → colocación global → control. Cada decisión está clasificada como restricción, heurística o estilo.
- Del v0.9 al v1.0, la puntuación media pasa de 91,7 a 99,5: 163 planos mejor, 77 igual y ninguno peor. Los planos con números sobre líneas bajan de 110 a 5.
- Versión actual: SyntheticGen 1.1, con la colocación y el control propios.

**Pendiente.**
- Acotar a mano el plano de `eje_001` (A3, experimento R6).
- Revisar a mano una muestra de planos generados (A5).
- Reglas que faltan para piezas reales, tras el tutor (V5, §3.8).

### 3.2 Colocación de las cotas y control de calidad

**Qué es.** Coloca las cotas sin solapes ni números sobre líneas (regla del autor R-G3), y un control propio mide el resultado en cada plano.

**Dónde.** `Medidor.cs`, `Control.cs` y `LectorHoja.cs` en `cad/tools/SyntheticGen`, y `cad/tools/Planos.Geometria`. Los A/B están en `experiments/colocacion/` y sus herramientas en `experiments/pendiente/herramientas/`.

**Logros.**
- La colocación propia sustituye a la reutilizada y mejora la media de 97,2 a 99,3 en 280 planos, sin empeorar ninguno (E-068).
- Mejoras posteriores, todas sin empeorar ningún plano:
  - la segunda pasada de la reparación (E-086);
  - los símbolos de rugosidad atravesados, con directriz o sin ella (E-090 y E-091): media 99,5 y 7 errores.
- **El control ve más desde E-092 a E-094:**
  - las zonas de las etiquetas de corte, medidas en los PDF;
  - la caja medida de los símbolos;
  - las etiquetas de vista;
  - las prolongaciones de las líneas que dibuja Inventor.

  Con ese control, más estricto, la generación de E-094 deja **12 errores en 280 planos, con 99,3 de media**.
- E-101: en 29 de las 50 bridas la serie de espesores caía dentro del corte con 100 puntos, y ahora va sobre su borde real.
- **Método:** cada A/B usa las mismas semillas y el mismo control, se contrasta con la verdad medida en los PDF y se revisa a ojo. Cuatro veces el control daba «ninguno peor» y la revisión a ojo encontró lo contrario o algo que el control no veía (conclusión 16 de la memoria).

**Pendiente** (poco valor para la venta: se aplaza salvo que aparezca en un piloto).
- Una auxiliar sobre la etiqueta de corte en 4 ejes y 6 placas; habría que mover la línea de corte o su etiqueta.
- Una falsa alarma en EJE-S-0048: Inventor interrumpe la línea de cota alrededor del texto, y el control no lo modela.
- La directriz de un Ø sobre un símbolo en PLG-S-0021, que el control no ve.
- Notas atravesadas.
- El Ø exterior de dos bridas dentro del agujero.
- Avisos de cruce de auxiliares en 10 bridas con cubo.

### 3.3 Informe de justificación y reglas (V2)

**Qué es.** Para cada plano da un informe en HTML y JSON con cada cota, su regla, su norma y su nivel de evidencia (A, B o C).

**Dónde.** `src/drawing_ai/informes/justificacion.py`, `scripts/informes/`, `docs/normativa/catalogo_reglas.json`; ejemplos en `experiments/informe_justificacion/`.

**Logros.** Catálogo de 38 reglas e informe de los 240 planos (E-045). El complemento lo abre al generar un plano.

**Pendiente.** Contrastar cada regla con el texto UNE en AENORmás y anotar su apartado (A4).

### 3.4 Estilo de empresa: perfil y aprendizaje (V3, V6, V11)

**Qué es.**
- Un **perfil de estilo** en JSON que guía la colocación: filas y paso de las series, lados, texto de los Ø, tolerancia y rugosidad generales, plantilla, isométrica y campos obligatorios del cajetín.
- Ese perfil **se aprende de 5 a 20 planos** de la empresa, con la confianza de cada parámetro. Es la parte de aprendizaje automático del TFG que aprende algo del cliente que las reglas no saben.

**Dónde.**
- El perfil, en `cad/tools/SyntheticGen.Intenciones`.
- El extractor, en `EstiloPlano.cs`.
- El aprendizaje, en `src/drawing_ai/estilo/aprender.py` y `scripts/estilo/`.
- Los perfiles de ejemplo, en `cad/perfiles/`.
- Los informes, en `experiments/perfil_estilo/` y `experiments/estilo/`.

**Logros.**
- El perfil decide filas, lados (en todas las familias desde E-098), isométrica y cajetín (E-046, E-047, E-077, E-098).
- Con unos 10 planos de una familia se recupera exactamente un perfil conocido (E-050).
- La confianza sirve para decidir qué revisar (E-065): la alta acierta el 99,9 %, la media el 96,2 % y la baja el 75 %.
- **E-105:** el extractor lee también las cotas de las vistas en corte y deja fuera las series encajadas entre dos vistas. Resultados:
  - con el perfil de la empresa de ejemplo, el lado se aprende bien en el 100 % de las pruebas con 20 planos (antes, en el 33 %);
  - el revisor no da falsas desviaciones de estilo en los planos limpios.

**Pendiente.**
- Validarlo con planos humanos de una empresa o de un autor (duda 11 del tutor; A7).
- La primera fila «corta» del generador en series de dos filas, que rebaja la confianza de la primera fila aprendida.
- El lado de las series que tienen una vista vecina al otro lado (duda 20).
- Añadir las tablas al perfil.

### 3.5 Lectura de piezas de clientes (V4)

**Qué es.** Obtiene los parámetros de la familia a partir de la geometría de una pieza ajena (IPT o STEP), detecta su familia y hace su plano con el mismo pipeline. Lo que no encaja se informa, no se inventa.

**Dónde.** `Lector*.cs` y `PlanoPieza.cs` en `cad/tools/SyntheticGen`; informes en `experiments/lectura/`; alta de familias en `docs/PLANTILLA_FAMILIA.md` y `scripts/familia/nueva_familia.py`.

**Logros.**
- Lectores de las cinco familias, exactos en las piezas sintéticas, y familia detectada en 240 de 240 (E-051 a E-062).
- Placa general con taladros por coordenadas y tabla de taladros (E-060, E-061).
- 23 de 119 piezas reales de Precious Plastic reconocidas por completo (solo investigación). Eran 20 hasta que se leyó el chaflán de la boca del agujero de las bridas (E-102).
- Plantilla para dar de alta una familia, con un esqueleto que compila (E-076).

**Pendiente.**
- El contorno con pestañas de las placas de chapa.
- Los agujeros escalonados. El rebaje de centrado de las bridas se lee en un parche sin validar (E-103), porque no hay ninguna pieza con rebaje que encaje en la familia.
- Los agujeros interiores y las entrecaras de los ejes.
- Las roscas de un STEP.
- Medir el tiempo de alta con la familia de un piloto (A11).

### 3.6 Revisor de planos (V8)

**Qué es.** Revisa planos IDW ya hechos, sin cambiarlos. Comprueba:
- la legibilidad;
- las cotas que faltan o sobran, con cada cota unida al cilindro del modelo que mide;
- la escala indicada;
- los campos del cajetín;
- las desviaciones del estilo aprendido.

Da un informe con un esquema de la hoja donde se marca cada problema. Es el primer producto candidato.

**Dónde.** `Revisor.cs` y `Defectos.cs` (inyección de defectos) en `cad/tools/SyntheticGen`, `src/drawing_ai/revision/`, `scripts/revision/` y `experiments/revision/`.

**Logros.**
- **377 de 377** defectos de 8 tipos inyectados en copias de 60 planos propios, con 0 falsas alarmas en los planos limpios (E-105). La cifra anterior, 344 de 353 (97 %), se midió con otra inyección y no se compara con esta.
- Lee tablas de taladros de Inventor, cotas por coordenadas y planos en pulgadas (E-080 a E-082).
- Revisa carpetas enteras, con un índice ordenado por gravedad (E-079, E-084).
- Tiene una hoja de validación para medir su precisión con planos reales (E-085).

**Pendiente.**
- Medirlo con planos de una empresa (A7). Es validación técnica: no mide todavía los errores de un delineante.
- Admitir planos DWG: en modo silencioso, la API dejó Inventor sin responder (E-089). Hoy se piden los IDW.
- Leer tablas de punzonado de chapa y conjuntos.

### 3.7 Reconocimiento de elementos (V9, V11)

**Qué es.** Un clasificador de caras (bosque aleatorio) que dice qué elemento creó cada cara de una pieza: taladro, chavetero, ranura, cajera, etc. Se entrena solo con piezas propias (sintéticas, genéricas y chapas) y da una confianza calibrada para mandar a revisar lo dudoso.

**Dónde.** `Caras.cs` (extracción de rasgos) y `PiezasGenericas.cs` en `cad/tools/SyntheticGen`, `src/drawing_ai/ml/reconocimiento.py`, `scripts/ml/` y `experiments/ml_v9/`.

**Logros.**
- Con piezas genéricas, F1 medio de 0,86 en familias que no ha visto (frente a 0,71); las piezas aleatorias daban una mejora falsa por una fuga (E-053 a E-055).
- Confianza calibrada (E-058). Con chapas en el entrenamiento, las piezas reales pasan de 0,72 a 0,94 (E-064).
- **Rasgos nuevos de cara (E-107 a E-109):** el barrido de las aristas en arco, el cilindro exterior como referencia de «coaxial» y las vecinas cilíndricas convexas y cóncavas. Resultados:
  - **0,957 en piezas reales sencillas** (255 caras de 26 piezas, ECE 0,025). Con umbral 0,8 se revisa el 11 % de las caras, y entre ellas están todos los errores;
  - **0,93 de media en las familias no vistas**;
  - las chapas ya no obligan a elegir entre las piezas reales y las familias.
- E-106 (rasgo de pasante o ciego, solo) quedó documentado como resultado negativo.

**Pendiente.**
- Las ranuras de los ejes, que es lo más flojo (la familia de los ejes queda en 0,80).
- Etiquetar a mano algunas piezas reales complejas (autor o evaluador): hoy la verdad es la de los lectores, solo en piezas sencillas.
- Ningún botón del complemento lo usa todavía.

### 3.8 Referencias externas (solo investigación)

**Qué es.** Comparación de las reglas del generador con planos de delineantes reales, con sus modelos 3D.

**Dónde.** `dataset/externo/` (fuera de git), `experiments/referencias_externas/` y `scripts/validacion/`.

**Logros.**
- **Leister** (13 planos de cliente) y **Precious Plastic** (32 planos de taller de ejes y discos): las reglas reproducen ~70 % de lo que acota el delineante, y el 86–87 % contando formas equivalentes.
- **60 placas de Precious Plastic:** 67 % en un sentido y 30 % en el otro. La mayoría son chapa cortada por láser, cuyo plano no sitúa los taladros.
- **NIST:** 221 tolerancias y 78 datums leídos de la PMI.
- **Muestras de Autodesk:** dónde se colocan las cotas, la isométrica en el 64 % de los planos y las vistas de detalle.
- Quedan identificadas las reglas que faltan: Ø de conos, entrecaras, chaveteros interiores, patrón cuadrado y rosca por designación.

**Pendiente.**
- Incorporar esas reglas tras el tutor (V5, dudas 4 y 5).
- Aplazados: la atribución de la vista en el lector reutilizado y la brida CTC-05 del NIST (en pulgadas).

### 3.9 Validación en tres niveles

**Qué es.** Tres niveles de evidencia: **A**, normativo (reglas medidas en cada plano); **B**, comparativo (frente a planos de referencia verificados), y **C**, humano.

**Dónde.** `docs/VALIDACION_TRES_NIVELES.md`, `benchmark/`, `docs/CONTACTO_EVALUADORES.md`, `docs/PROTOCOLO_MEDIDA_TIEMPO.md` y el kit ciego en `output/evaluacion_ciega_v09_v10`.

**Logros.**
- **Nivel A:** automatizado (autovalidación de cotas, completitud, control y revisor).
- **Nivel B:** hecho con referencias de terceros, para investigación.
- **Nivel C:** preparado, con:
  - el kit de evaluación ciega, con el α de Krippendorff;
  - el protocolo de medida del tiempo (E-048);
  - la hoja de validación del revisor (E-085).
- El autor escribió a profesores y profesionales el 2026-10-14.

**Pendiente.**
- Casos GOLD en el banco de referencia, que aún no tiene ninguno (A2, A3).
- La evaluación de 10 planos reales (A7).
- La evaluación ciega con 2–3 evaluadores.
- La medida de tiempos (A12).

### 3.10 Producto: complemento, paquete e instalador

**Qué es.** Complemento de Inventor con cuatro botones: «Generar plano», «Revisar plano», «Revisar carpeta» y «Aprender estilo». Se entrega como un paquete trasladable y un instalador de un solo archivo.

**Dónde.** `cad/tools/SyntheticGen.AddIn`, los `cad/tools/*.ps1`, `dist/` (fuera de git), `docs/producto/` (guía de uso y protección del código) y `docs/AUDITORIA_PROPIEDAD.md`.

**Logros.**
- **Solo código propio:** se compila sin nada de 3DDescomposer (E-069).
- **Paquete e instalador:**
  - Python incluido (E-087) y ningún archivo de Autodesk (E-088);
  - instalador de un solo archivo de 12,9 MB (E-095).
- **Licencia y versiones:**
  - licencia firmada por el autor con ECDSA, sin servidor, y prueba de 30 días (E-096);
  - el instalador y la plantilla no dependen de la versión ni del idioma de Inventor (E-097).
- **Protección del código:** evaluada (E-099).
- Instalado por el autor (2026-10-14). Los cuatro botones pasan la prueba automática dentro de Inventor (2026-10-18 y 19), que anota «Periodo de prueba hasta el 17/11/2026».

**Pendiente.**
- **Del autor:**
  - usar el producto a mano como un cliente y probar el instalador de un solo archivo (A15);
  - guardar una copia de la clave privada de las licencias (P5);
  - decidir si se descarga Obfuscar (A16, P8);
  - elegir el nombre comercial (P3);
  - conseguir la licencia comercial de Inventor (P1);
  - la revisión legal y la confirmación de la titularidad de 3DDescomposer (A14);
  - la firma del código (P7), que tiene coste.
- **Del desarrollo:**
  - el formato de la tienda (P4);
  - probar otra versión o idioma de Inventor (P6);
  - recompilar el paquete para que lleve E-106 a E-109 (solo afectan al reconocimiento de elementos);
  - actualizar la presentación comercial con las cifras nuevas que salen de datos propios.

### 3.11 Documentación del TFG

**Dónde.**
- La memoria: capítulos en `docs/memoria/capitulos/*.md`, que generan `docs/memoria/Memoria_TFG.docx`.
- La bitácora: `docs/memoria/bitacora.json`, que genera `docs/memoria/Bitacora_TFG.docx`, con 32 figuras en `docs/memoria/img/`.
- Las dudas para el tutor: `docs/DUDAS_TUTOR.md` y su `.docx`.

**Estado de la memoria:**

| Capítulo | Estado |
|---|---|
| Resumen y abstract | Al día (2026-10-19). Falta el resumen en valenciano y completarlos con la evaluación humana |
| 1. Introducción | Redactada; falta acordar con el tutor la orientación aplicada y la relación con los ODS |
| 2. Estado del arte | Primera iteración con referencias comprobadas; falta la búsqueda sistemática desde la red de la UPV |
| 3. Análisis | Redactado; faltan el diagrama de Gantt con las fechas reales y, si lo pide la normativa, el coste equivalente |
| 4. Diseño | Al día con la arquitectura actual |
| 5. Desarrollo | Al día hasta E-109 |
| 6. Pruebas y resultados | Al día hasta E-109; faltan los resultados con personas |
| 7. Conclusiones | 16 conclusiones parciales (2026-10-19); faltan las finales y la relación con los estudios cursados |
| 8. Trabajos futuros | Al día |
| 9. Referencias | Falta unificar el formato de cita y completar años y ediciones |
| Anexo A (ODS) y anexo B (bitácora) | El de los ODS lo redacta el autor; el de la bitácora, a decidir con el tutor |

**Marcas [PENDIENTE] en la memoria (30) y quién las resuelve:**

| Quién | Marcas | Qué |
|---|---|---|
| Evaluadores y autor (validación humana y medidas) | 12 | Resumen y abstract; tiempos y primera familia real (cap. 5); 10 planos reales, 2–3 evaluadores, estilo con planos humanos, piezas etiquetadas a mano (dos marcas) y muestras revisadas a mano (dos marcas) (cap. 6); `eje_001` acotado a mano (cap. 5) |
| Tutor | 6 | Orientación (cap. 1), dudas 4 y 5 (cap. 7), duda 11 (cap. 8), formato de cita (cap. 9), Gantt con sus hitos (cap. 3), bitácora como anexo (anexo B) |
| Autor (datos y textos propios) | 6 | Asignaturas cursadas (cap. 7), ODS (cap. 1 y anexo A, dos marcas), resumen en valenciano, coste equivalente (cap. 3) |
| Bibliografía y normas | 5 | Búsqueda sistemática (cap. 2), contraste UNE (cap. 6), coautores, años de las normas y edición consultada (cap. 9) |
| Cierre | 1 | Conclusiones finales (cap. 7) |

Además, la portada de la memoria y la de la bitácora salen con «[PENDIENTE: nombre del autor]» y «[PENDIENTE: nombre del tutor]»: se rellenan en `docs/memoria/bitacora.json` (bloque `proyecto`).

### 3.12 Pruebas y tamaño del código

- **Pruebas automáticas:** C# 43 casos (`dotnet run --project cad/tools/SyntheticGen.Tests`) y Python 71 (`.venv\Scripts\python -m pytest tests`). Todas pasan (2026-10-19).
- **Comparaciones A/B:** cada cambio del generador se compara con las mismas semillas y el mismo control (`experiments/pendiente/herramientas/`).
- **Tamaño** (líneas con comentarios, contadas el 2026-10-19):
  - C# propio en `cad/tools`: ~11.400;
  - Python en `src` y `scripts`: ~6.500;
  - pruebas de Python: ~1.000;
  - PowerShell del producto: ~380;
  - código reutilizado en `cad/src`, solo para la investigación: ~18.400.
- **Historial:** 92 commits en el repositorio privado (`github.com/Xkmarasa/TFG`).

## 4. Logros por etapas

| Fechas | Etapa | Pasos |
|---|---|---|
| 26–28 sep. | Alcance, coste cero, reutilización del proyecto previo, entorno, primera pieza propia por la API y generador sintético (v0.1 a v0.7) | E-001 a E-017 |
| 29–30 sep. | Generador v0.8 a v1.0 con la arquitectura por capas; diseño de la validación en tres niveles | E-018 a E-022 |
| 1–6 oct. | A/B de v1.0 (91,7 → 99,5), regla del autor, árbol de decisión, repositorio en GitHub, primeros modelos de aprendizaje automático y kit de evaluación ciega | E-023 a E-031 |
| 6–7 oct. | Referencias externas: Leister, Precious Plastic, NIST y Autodesk | E-032 a E-043 |
| 7 oct. | Orientación a la aplicación industrial e informe de justificación por plano | E-044, E-045 |
| 8 oct. | Perfil de estilo y su aprendizaje, lectura de las cinco familias, reconocimiento de elementos y complemento instalado | E-046 a E-066 |
| 8–9 oct. | El producto solo con código propio y depuración del repositorio | E-067 a E-071 |
| 9–14 oct. | Revisor de planos, paquete trasladable, Python incluido y sin archivos de Autodesk | E-072 a E-089 |
| 14–18 oct. | Colocación y control contrastados con la verdad de los PDF; espesores de las bridas | E-090 a E-094, E-101 |
| 18 oct. | Instalador de un solo archivo, licencia y prueba, versiones de Inventor y protección del código | E-095 a E-099 |
| 18–19 oct. | Estilo de los cortes (revisor 377/377), lectura de bridas reales y rasgos de cara del reconocimiento (0,957 / 0,93) | E-100, E-102 a E-109 |
| 19 oct. | Revisión de la documentación y este informe | E-110 |

## 5. Pendiente

### 5.1 Tareas del autor

En el orden de `docs/ESTADO_Y_TRABAJO_PENDIENTE.md` §2:

| # | Tarea | Para qué |
|---|---|---|
| A1 | Reunión con el tutor con `docs/DUDAS_TUTOR.docx` (20 dudas) | Desbloquea alcance, calendario, referencias GOLD, V5, modo chapa y el revisor dentro del TFG |
| A7 | 10 planos reales evaluados por un profesional; evaluación ciega con 2–3 evaluadores | Es la evidencia que falta para el TFG y para la venta |
| A2 | Ejercicios corregidos de Expresión Gráfica u Oficina Técnica | Referencias GOLD |
| A10, A11 | Entrevistas a oficinas técnicas; empresa para un piloto | Comprobar la demanda; validación real |
| A12 | Medir tiempos: a mano frente a revisar un plano generado | Primer dato de tiempo ahorrado |
| A15 | Usar el producto instalado a mano y probar el instalador de un solo archivo | Es la versión que se vende |
| A14 | Titularidad de 3DDescomposer por escrito y revisión legal | Para vender, todo tiene que ser del autor |
| P1 | Licencia comercial de Inventor | Antes de la primera demostración comercial |
| P5 | Copia de seguridad de `%USERPROFILE%\.planos-tfg\clave_privada.pem` | Sin ella no se pueden emitir licencias |
| A16 | Decidir si se descarga Obfuscar | Protección del código antes de la tienda |
| P3 | Nombre comercial | El complemento se llama aún «Planos TFG» |
| A4 | Contrastar las reglas con las normas UNE | Pasar reglas de «heurística» a «norma contrastada» |
| A3 | Acotar a mano `eje_001.idw` | Experimento R6 y primer caso de referencia |
| A5 | Revisar una muestra de planos generados | Primera tasa de correcciones humanas |
| — | Nombre del autor y del tutor, asignaturas cursadas, anexo de los ODS y resumen en valenciano | Completar la memoria (§3.11) |

### 5.2 Desarrollo pendiente

En el orden de ESTADO §3:
1. **Preparar la venta:**
   - el formato de la tienda (P4);
   - probar otra versión o idioma de Inventor (P6);
   - la protección del código tras la decisión A16 (P8);
   - recompilar el paquete;
   - la presentación comercial con las cifras nuevas de datos propios.
2. **Estilo (V3):** la primera fila «corta» en series de dos filas; el lado de las series con una vista vecina (tras la duda 20).
3. **Colocación y control:** los residuales de §3.2, solo si aparecen en un piloto.
4. **Reglas para piezas reales (V5) y modo chapa**, tras las dudas 4, 5 y 19 del tutor.
5. **Lectura de piezas (V4):** lo de §3.5, con la familia de un piloto.
6. **Reconocimiento de elementos (V9):** las ranuras de los ejes; piezas complejas etiquetadas a mano.
7. **Con los planos de los evaluadores:** medir el revisor con la hoja de validación y el estilo aprendido; probar DWG con Inventor visible.

### 5.3 Limitaciones que hay que tener presentes en la defensa

- **Evidencia técnica.** El 377 de 377 es sobre defectos inyectados en planos propios, y sus copias salen de los mismos 60 planos: no son observaciones independientes.
- **Riesgo de circularidad.** El control y el generador comparten reglas. Los modelos entrenados con el dataset sintético reaprenden las reglas del generador (conclusión 7).
- **Familias estrechas:** 23 de 119 piezas reales encajan por completo.
- **Una sola versión probada:** Inventor 2027 en inglés.
- **Uso de los datos:** los datos de terceros y la licencia educativa de Inventor solo sirven para la investigación; nada de eso va al producto ni al material comercial.

## 6. Revisión de la documentación del 2026-10-19

Se comprobó que cada paso estuviera documentado y se corrigió lo que no lo estaba (E-110):

| Comprobación | Resultado | Corrección |
|---|---|---|
| Bitácora: entradas seguidas, sin duplicados, fechas en orden y todos los campos | 109 entradas correctas; E-001 a E-004 no llevan pruebas porque son decisiones de planificación y análisis | — |
| Bitácora: referencias y figuras | 14 referencias a archivos que ya no están: 13 retirados en dos limpiezas documentadas (2026-10-14 y E-070) y el parche de E-100, retirado al adoptarse en E-105 | Anotado en cada una dónde está (historial de git o E-105); lista de pendientes y título de E-100 al día |
| Memoria: los pasos de E-080 a E-109 | Faltaban E-089 (planos DWG) y E-103 (parche del rebaje) | E-089 en el cap. 5; E-103 en el cap. 8; puntos 3 a 5 del cap. 8 al día |
| ESTADO | Cabecera del 2026-10-14. El §6 decía que E-100 no se adoptó y que faltaba recompilar el producto | Al día, con E-093 a E-110 |
| Plan comercial, dosier externo, dudas del tutor y validación en tres niveles | Cifras de antes (revisor 97 %, 20 de 119 piezas, reconocimiento 0,94–0,955, «falta el lado en tres familias») | Al día. La duda 20 es nueva: el cap. 8 remitía al tutor una decisión que no estaba en el documento |
| Auditoría de propiedad | No recogía la licencia (E-096) ni la protección del código (E-099) | Añadidas |
| Paquete del producto | Lleva el reconocimiento de elementos de antes de E-107 | Anotado en ESTADO §6: ningún botón lo usa y entra al recompilar |
| Documentos Word | Más recientes que sus fuentes | Regenerados tras las correcciones |
| Pruebas automáticas | C# 43 de 43, Python 71 de 71 | — |

## 7. Para seguir

- **Empezar por** `docs/ESTADO_Y_TRABAJO_PENDIENTE.md`: el §6 es el punto de reanudación y el §4 tiene las órdenes habituales.
- **Para el tutor:** `docs/DUDAS_TUTOR.docx` y la memoria (`docs/memoria/Memoria_TFG.docx`).
- **Para los evaluadores:** `docs/CONTACTO_EVALUADORES.md`, con la hoja de validación del revisor y el protocolo de tiempos.
- **Para el producto:** `docs/producto/GUIA_DE_USO.md` y `cad/tools/SyntheticGen.AddIn/LEEME.md`.
- **Para un análisis externo:** `docs/DOSIER_ANALISIS_EXTERNO.md`.
