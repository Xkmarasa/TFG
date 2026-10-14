# Dosier para el análisis externo del proyecto y del producto

**Fecha:** 2026-10-14 · **Estado:** bitácora técnica hasta E-084 (2026-10-09) · **Uso:** documento autocontenido para que una IA o un asesor externo analice el proyecto como trabajo académico y como producto comercial. Resume y enlaza los documentos del repositorio; no contiene planos ni datos de terceros.

---

## 0. Instrucciones para quien analiza este documento

Analiza el proyecto con espíritu crítico, en dos planos:

1. **Como Trabajo de Fin de Grado** (Ingeniería Informática, UPV): solidez técnica, rigor de la evaluación, aportación propia, riesgos para la defensa.
2. **Como producto comercial:** propuesta de valor, mercado y competencia, modelo de negocio, riesgos (técnicos, legales, de mercado) y siguientes pasos para validar la demanda con poco o ningún dinero.

**Importante al leer las cifras:**

- Casi toda la evidencia cuantitativa procede de **piezas y planos sintéticos generados por el propio sistema**, o de **defectos inyectados** en esos planos. Mide la corrección técnica, no la calidad profesional ni el valor económico.
- Las comparaciones con planos hechos por personas usan **datos de terceros solo para investigación** (Precious Plastic, Leister, NIST, muestras de Autodesk) y se dan agregadas.
- **No hay todavía ninguna evaluación con un delineante profesional, ni con planos de una empresa, ni ninguna medida de tiempo ahorrado.** Es la principal laguna (§7 y §11).

Preguntas concretas al final (§13).

---

## 1. Resumen ejecutivo

- **Qué es:** un sistema para Autodesk Inventor que **genera planos de fabricación acotados** de piezas mecánicas a partir del modelo 3D y **revisa planos existentes**, explicando cada decisión (qué regla y qué norma UNE-EN ISO la justifican) y adaptándose al **estilo de cada empresa**, aprendido de 5–20 de sus planos.
- **Origen:** TFG del autor en la UPV, con la intención de convertirlo en un producto comercial (decisión del 2026-10-07: la prioridad es la venta, manteniendo un TFG defendible).
- **Estado técnico:** prototipo funcional en local, con complemento de Inventor y cuatro botones: «Generar plano», «Revisar plano», «Revisar carpeta» y «Aprender estilo».
  - Genera planos de cinco familias de piezas.
  - Lee piezas ajenas (IPT o STEP) de esas familias y detecta la familia.
  - El revisor detecta el 97 % de 8 tipos de defectos inyectados en planos propios, sin falsas alarmas en los planos limpios.
- **Candidato a primer producto:** el **revisor de planos**. Funciona con los planos que la empresa ya tiene y no exige que sus piezas encajen en una familia.
- **Diferencia frente a la competencia** (según lo que los competidores publican): trabaja en local; justifica cada cota y cada aviso con regla y norma; su calidad se mide con un método reproducible; aprende un perfil de estilo legible y editable, con una confianza por parámetro.
- **Lo que falta:** validación con profesionales y con planos reales de una empresa, medida del tiempo ahorrado, entrevistas de mercado, licencia comercial de Inventor y revisión legal (titularidad y condiciones de Autodesk).

---

## 2. Contexto y restricciones

| Aspecto | Situación |
|---|---|
| Autor | Estudiante de Ingeniería Informática (UPV). Desarrolla en solitario, con un asistente de programación con IA (Claude) |
| Calendario | Bitácora desde el 2026-09-26; 84 entradas técnicas hasta el 2026-10-09 |
| Coste | **Cero**: licencia educativa de Inventor 2027, software libre, normas UNE a través de la Biblioteca UPV (AENORmás) |
| Trabajo previo | **3DDescomposer**, proyecto anterior del autor: motor de planos para Inventor basado en reglas y calibrado con planos de una empresa. Se reutilizó su código **solo para la investigación del TFG**; el producto se compila sin él (§8) |
| Licencias de datos | Los datos de terceros y la licencia educativa sirven solo para investigar; el producto solo usa datos propios (sintéticos) o de clientes con contrato |
| Tutor | Pendiente de reunión; 19 dudas preparadas (`docs/DUDAS_TUTOR.docx`) |

---

## 3. Problema y propuesta de valor

**Problema.** Los CAD proyectan vistas y recuperan cotas del modelo, pero no deciden **qué cotas necesita el taller, en qué vista y cómo colocarlas** para que el plano sea legible y cumpla la norma. Lo hace un delineante, con un criterio que depende de la empresa. Los planos históricos no conservan qué característica 3D define cada cota: en 227 planos manuales del proyecto previo no se pudo recuperar ningún enlace cota↔modelo.

**Propuesta:**

1. **Intención antes que dibujo.** Cada cota se decide primero como una intención (qué característica, valor, prioridad, regla, norma, vistas admisibles) y solo después se dibuja. Cada decisión se clasifica como **restricción** (debe cumplirse), **heurística profesional** o **estilo** (depende de la empresa).
2. **Justificación de cada cota** en un informe HTML/JSON por plano, con un catálogo de 38 reglas y su norma.
3. **Calidad medida:** control propio de legibilidad (textos sobre líneas, solapes, cruces, fuera de hoja) y comprobación de cada cota contra el modelo.
4. **Estilo de empresa como configuración** (perfil JSON de pocos parámetros: filas, lados, texto de Ø, tolerancia y rugosidad generales, isométrica, campos obligatorios del cajetín), **aprendido** de sus planos con una confianza por parámetro.
5. **Revisión de planos existentes**: cotas que faltan o sobran (cada cota unida al elemento del modelo que mide), legibilidad, escala, cajetín y desviaciones del estilo, con un esquema de la hoja donde se marca cada problema.
6. **Todo en local**, sin subir la geometría a ningún servidor.

---

## 4. Arquitectura técnica

```
modelo 3D (generado, o IPT/STEP del cliente)
  │ lectores por familia + detección de la familia (volumen ±25 %)
  ▼
1. Intención de acotación ── qué definir (característica, valor, prioridad P0/P1/P3, regla, norma, vistas, serie)
2. Plan de vistas ────────── vistas que hacen falta (un corte solo si aporta)
3. Asignación ────────────── vista de cada intención (natural, alternativa o rechazo con motivo)
4. Colocación ────────────── lado, fila y distancia desde el perfil de estilo
5. Adaptador de Inventor ─── anclas en la geometría real, creación de cotas
6. Colocación global ─────── reparación y resolución de cruces, midiendo en Inventor
7. Control ───────────────── legibilidad, cota medida = esperada, intenciones colocadas
  ▼
plano (.idw/.pdf) + pieza.json + informe de justificación

Revisor: plano existente → lectura de la hoja (geometría propia) → cotas↔cilindros del modelo → informe con esquema marcado
Estilo: carpeta de planos → evidencias (EstiloPlano) → perfil aprendido con confianza
```

| Componente | Tecnología | Notas |
|---|---|---|
| Generador, lectores, revisor, adaptador | C# (.NET 8), API COM de Inventor 2027 | ~10.000 líneas propias |
| Capa de intención, perfil de estilo, lectura de textos | C#, sin dependencia de Inventor | Probada aparte (36 casos) |
| Geometría de la hoja | `Planos.Geometria` (propia) | Cajas, segmentos, obstáculos, huecos libres |
| Complemento | C#, manifiesto `.addin` sin registro | 4 botones; modo silencioso para pruebas automáticas |
| Informes, estilo, reconocimiento de elementos | Python 3.11 (~6.000 líneas); informes y estilo solo con la biblioteca estándar; reconocimiento con numpy, pandas y scikit-learn | 66 pruebas |
| Documentación | Markdown → Word (memoria y bitácora) | |

Familias de piezas soportadas: **ejes escalonados, casquillos, bridas y discos, placas con taladros (en rejilla o por coordenadas, con tabla de taladros) y escuadras en L**.

---

## 5. Capacidades (V1–V11) y su estado

| # | Capacidad | Estado |
|---|---|---|
| V1 | Medir el tiempo ahorrado | Protocolo y cálculo hechos; **sin medidas** |
| V2 | Informe de justificación por plano | Hecho; falta anotar el apartado de cada norma (A4) |
| V3 | Perfil de estilo como configuración | Hecho (incluida la isométrica); falta el lado de las series en tres familias |
| V4 | Alta de una familia del cliente en días | Lectores de 5 familias, detección, plantilla de familia; **sin medir el tiempo de alta** |
| V5 | Reglas para piezas reales (conos, entrecaras, roscas por designación, chaveteros interiores) | Identificadas; pendientes de decidir con el tutor |
| V6 | Aprender el perfil de estilo de 5–20 planos | Primera versión; validada con perfiles conocidos, **no con planos de una empresa** |
| V7 | Complemento de Inventor | Funciona (instalado y probado por el autor en la versión de investigación); el paquete del producto está por probar en Inventor |
| V8 | Revisor de planos | Primera versión completa; **sin probar con planos de una empresa** |
| V9 | Reconocimiento de elementos entrenado con datos sintéticos propios | Primera versión |
| V10 | Sugerencia de tolerancias y ajustes | Solo una versión fija por reglas |
| V11 | Confianza por decisión | En el reconocimiento de elementos y en el estilo |

---

## 6. Resultados y evidencia

### 6.1 Evidencia técnica con datos propios (sintéticos)

| Qué | Resultado | Cómo se midió |
|---|---|---|
| Dataset sintético | 240 piezas (50 ejes, 50 bridas, 20 casquillos, 80 placas, 40 escuadras) + 40 placas generales; 3.145 cotas, todas comprobadas contra el modelo | Autovalidación de cada cota |
| Completitud | 2.909 intenciones derivadas de los parámetros, 0 sin cubrir | Comprobador independiente del generador |
| Arquitectura v1.0 frente a v0.9 | Puntuación media 91,7 → 99,5; 163 mejor / 77 igual / 0 peor | A/B con mismas semillas y mismo analizador |
| Colocación propia frente a la reutilizada | 97,2 → 99,3 (280 planos; 109 / 171 / 0) | Mismo analizador, lector corregido en ambas |
| Control propio tras ver las circunferencias como obstáculo | Media 98,9; planos con algún error 57 → 16 | 280 planos |
| Revisor: defectos inyectados | **344 de 353 (97 %)** de 8 tipos: Ø quitado 50/50, cota repetida 39/39, texto sobre línea 35/35, fuera de hoja 55/55, solape 33/33, escala equivocada 60/60, campo del cajetín vacío 60/60; primera fila de serie 12/21 | Copias de 60 planos propios con un defecto cada una; 0 falsas alarmas en los 60 limpios |
| Aprendizaje del estilo | Con ~10 planos de una familia se recupera exactamente un perfil conocido; confianza alta: 99,9 % de aciertos; media: 96,2 %; baja: 75 % | 3 perfiles conocidos, 30 repeticiones por tamaño de muestra |
| Isométrica en el perfil | Puesta en 40 de 40 planos sin mover ninguna cota; el perfil se recupera del estilo de esos planos | A/B con mismas semillas |
| Lectores de piezas | Exactos en las sintéticas (en placas, salvo la broca de algunas roscas); plano desde la lectura igual que el original, salvo en los ejes el símbolo de rugosidad del asiento con ajuste, que no está en la geometría; familia detectada en 240 de 240 | Comparación con los parámetros generados |
| Reconocimiento de elementos (V9) | Entrenado solo con piezas genéricas, F1 medio 0,86 en familias no vistas | Validación dejando fuera cada familia |

### 6.2 Evidencia con datos de terceros (solo investigación, agregada)

| Qué | Resultado |
|---|---|
| Reglas frente a planos de delineantes (13 de Leister y 32 de Precious Plastic, piezas de revolución) | Las reglas reproducen ~70 % de lo que acota el delineante, 86–87 % contando formas equivalentes |
| Placas de Precious Plastic (60) | 67 % en un sentido, 30 % en el otro: la mayoría son chapa láser, cuyo plano no sitúa los taladros |
| Piezas reales de Precious Plastic leídas (119) | 20 reconocidas por completo; las demás, «incompletas» con lo no reconocido explicado |
| Reconocimiento de elementos en piezas reales sencillas (23 piezas, 202 caras, etiquetas «de plata» de los lectores) | Exactitud 0,94–0,955; con umbral de confianza 0,8, todos los errores van a revisión revisando el 10–14 % de las caras |
| Revisor con 37 planos de las muestras de Autodesk | Sin verdad de referencia: en los 11 planos de pieza se redujeron las falsas «cotas que faltan» al leer tablas de taladros, cotas por coordenadas y pulgadas; lo que queda son sobre todo taladros que esos planos no acotan |
| Estilo aprendido de 11 planos de Autodesk | Confianza baja en las filas (los delineantes son irregulares); la isométrica aparece en 7 de 11 |

### 6.3 Lo que **no** se ha medido

- **Ninguna evaluación de un delineante** sobre planos generados ni sobre avisos del revisor (kit de evaluación ciega preparado, con α de Krippendorff).
- **Ningún plano de una empresa** revisado o generado con su estilo.
- **Tiempo ahorrado:** cero medidas (protocolo listo).
- **Demanda:** ninguna entrevista de mercado hecha.

---

## 7. Limitaciones y riesgos técnicos

1. **Evidencia mayoritariamente sintética.** El 97 % del revisor es sobre **defectos inyectados en planos propios**, no sobre errores de delineantes. Además, las 353 copias salen de los mismos 60 planos y 6 familias: no son observaciones independientes, y la cifra puede sobrestimar el rendimiento en planos variados.
2. **Riesgo de circularidad.** El control de calidad y el generador comparten reglas. Una puntuación alta del control no prueba calidad profesional. Los modelos de aprendizaje entrenados con el dataset sintético reaprenden las reglas del generador (está documentado).
3. **Familias estrechas.** Las piezas reales casi nunca son «de libro»: 20 de 119 reconocidas por completo.
4. **Dependencia de Inventor** (API COM, versión 2027; cada versión anual exige recompilar y probar).
5. **Rendimiento:** el complemento trabaja en el hilo de Inventor y lo bloquea mientras genera o revisa; lotes largos se ralentizan si Inventor lleva horas abierto.
6. **Pendientes técnicos concretos:** la segunda pasada de la reparación (corrige un solape en 2 de 8 bridas) está a la espera de su A/B; la hoja de validación con planos reales, en borrador; el lado de las series en tres familias.

---

## 8. Propiedad intelectual y licencias

| Asunto | Situación | Pendiente |
|---|---|---|
| Código del producto | Propio. Se compila sin ninguna biblioteca de 3DDescomposer (comprobado: planos idénticos y control equivalente) | — |
| Código de 3DDescomposer | Del autor según él; parte llevaba criterios medidos en planos de la empresa con la que se hizo. Solo se usa en la investigación del TFG; se eliminó del repositorio lo que no se usaba. Su procedencia está documentada, no se oculta | **Confirmación escrita de titularidad** (no hecho por encargo ni bajo contrato) y revisión por un asesor |
| Asistente de IA | Código y documentación escritos con Claude | Revisar con el asesor los términos sobre titularidad de lo generado y lo que pida la UPV |
| Licencia de Inventor | Educativa (solo TFG) | Licencia comercial para desarrollar y hacer demostraciones; el cliente usa la suya |
| Archivos de Autodesk | Resuelto (E-088): el paquete no incluye ningún archivo de Autodesk; el complemento usa la interop de la instalación de Inventor | — |
| Datos de terceros | Solo evaluación del TFG; fuera del producto y de las demostraciones | — |
| Modelos de aprendizaje | Entrenados solo con piezas propias (sintéticas, genéricas, chapas) | — |
| Dependencias | Permisivas (BSD, MIT, Apache). PyMuPDF (AGPL) solo en scripts de investigación | — |
| Marca | El complemento se llama aún «Planos TFG» y su manifiesto empieza por «Autodesk.» | Nombre comercial; comprobar disponibilidad (OEPM, EUIPO) |
| Normativa del TFG (UPV) | — | Si obliga a publicar código o datos; periodo de confidencialidad |

---

## 9. Mercado y competencia (revisión del 2026-10-07 y 2026-10-09)

Cifras de los propios fabricantes, sin metodología publicada.

**Generación automática de planos:**

| Producto | Qué ofrece | ¿Aprende el estilo? |
|---|---|---|
| SOLIDWORKS 2026 (AutoGenerate Drawing, beta) | Vistas, cotas, taladros, GD&T básico; «punto de partida» | No consta |
| Siemens Solid Edge 2026 | Plano automático con IA; dicen 70–80 % automatizado | No consta |
| Autodesk Fusion | Planos automáticos; IA anunciada para colocar cotas | No consta |
| Autodesk Inventor 2027 | No se ha encontrado generación nativa; la cubren complementos de terceros | — |
| DraftAid (financiación semilla 2024) | Complemento para Inventor y SOLIDWORKS; aprendizaje automático en su nube; dicen 95 % directo a producción en chapa, ~70 % en fresado | Sí, aprende de planos y correcciones |
| Hanomi | Piezas y conjuntos con revisión humana obligatoria | Sí, reglas explícitas con 20–50 planos por familia |
| AIDraft (Prescient) | Complementos para NX, SOLIDWORKS, Inventor | Parcial |

**Revisión de planos:**

| Producto | Qué revisa | Despliegue |
|---|---|---|
| NexCAD AI Checker (oct. 2025) | Cotas que faltan, tolerancias incoherentes, normas | Inventor y SOLIDWORKS |
| CoLab AutoReview (jul. 2025) | Planos y modelos, información que falta, BOM, GD&T | Su nube, integraciones PLM |
| Leo AI | Modelo y plano frente a ASME Y14.5 | No indicado |
| SOLIDWORKS Design Checker | Formato: plantilla, capas, cajetín, unidades | Local, solo SOLIDWORKS |

**Lectura propia:** generar planos ya no es diferencial (los CAD lo integran) y aprender el estilo también lo venden otros. Lo que ningún competidor publica es la justificación trazable de cada cota, una calidad medida con método reproducible y el trabajo en local. **Falta comprobar que alguien pague por eso.**

---

## 10. Modelo de negocio y plan

**Primer mercado:** pymes españolas con familias de piezas repetitivas que usan Inventor.

**Qué se vendería primero:** proyectos de automatización de la familia del cliente (proyecto + mantenimiento anual) y planos como servicio, hechos con la herramienta y revisados por el autor. El software (revisor y complemento) después, si lo anterior funciona. Precio: según el ahorro del cliente, no por horas (sin cifras todavía).

| Fase | Contenido | Criterio para seguir |
|---|---|---|
| 0 · Hasta el final del TFG (coste cero) | Desarrollo y **10 entrevistas** a oficinas técnicas o talleres | ≥ 3 de 10 con familias repetitivas, que noten el problema y quieran probar |
| 1 · Piloto con una empresa (2–3 meses) | Confidencialidad; piloto gratis o muy barato con la licencia de Inventor de la empresa; su familia, su cajetín, su estilo; medir tiempo y correcciones | Ahorro ≥ 50 % y voluntad de pagar |
| 2 · Primeras ventas | Proyectos, mantenimiento, planos como servicio; alta como autónomo o sociedad; licencia comercial; canal: distribuidores de Autodesk en España; apoyos: UPV, AIDIMME, ENISA, CDTI, IVACE | — |
| 3 · Producto | Complemento en local; piezas genéricas; tienda de Autodesk | — |

**Vender un complemento de Inventor es viable:** hay una tienda de Autodesk para ello (exige instalación sin pasos manuales, un sistema de licencias, no dañar el trabajo en Inventor; la comisión la fija su acuerdo de publicación). Tareas antes de vender: licencia comercial de Inventor, quitar del paquete la DLL de Autodesk, nombre comercial, instalador con Python incluido, licencia de uso y activación, compatibilidad con varias versiones de Inventor, firma del código y protección contra la descompilación.

**Material ya preparado para un piloto:** paquete del producto copiable a otro equipo con instalador (`dist/producto`), guía de uso para el cliente (`docs/producto/GUIA_DE_USO.md`) y una presentación comercial en inglés con resultados solo de datos propios.

---

## 11. Plan para conseguir evidencia profesional sin presupuesto

El proyecto distingue tres objetivos de evidencia:

| Objetivo | Qué hay | Qué falta |
|---|---|---|
| 1. Que funciona técnicamente | Abundante (§6.1): A/B reproducibles, autovalidación, defectos inyectados, pruebas automáticas | Repetir sobre piezas más variadas |
| 2. Que decide como un delineante | Comparación con planos de terceros (~70 % / 86 %) | **Valoración de profesionales** sobre planos generados y sobre avisos del revisor |
| 3. Que ahorra tiempo y alguien pagaría | Nada medido | Medida de tiempo (protocolo listo) y entrevistas; un piloto |

**Próximo hito:** **10 piezas o planos reales evaluados por un profesional** (profesor de Expresión Gráfica, delineante o una pequeña oficina técnica), aunque solo sean diez:

- para el **revisor**: revisar con él 10–20 de sus planos y marcar cada aviso como correcto o no, y anotar lo que no se señaló (hoja de validación en preparación: precisión por tipo y cobertura estimada);
- para el **generador**: comparar el plano generado con el suyo y medir cuánto tarda en corregirlo frente a hacerlo desde cero.

Se pide poco (una sesión corta, piezas anonimizadas, nada publicado sin permiso), se registra la procedencia y la licencia de todo, y los resultados sintéticos se presentan separados de los reales, como **validación técnica**, no como validación profesional.

---

## 12. Trabajo pendiente

**Del autor (no lo puede hacer el asistente):** reunión con el tutor (19 dudas); confirmación escrita de la titularidad de 3DDescomposer y revisión legal; instalar y probar el paquete del producto en Inventor; contrastar las reglas con las normas UNE en AENORmás; acotar a mano una pieza propia de referencia; buscar evaluadores y hacer la evaluación ciega; entrevistas de mercado; buscar una empresa para el piloto; medir tiempos; licencia comercial de Inventor.

**Desarrollo:** A/B de la segunda pasada de la reparación; terminar la hoja de validación con planos reales; preparar la venta (DLL, nombre, instalador); lado de las series en tres familias; reglas para piezas reales y modo chapa (tras el tutor).

---

## 13. Preguntas para el análisis

1. ¿Es el revisor (V8) el mejor primer producto, o lo es la automatización de familias como servicio? ¿Qué vender primero con un solo desarrollador y sin presupuesto?
2. ¿Bastan «local + justificación de cada cota + calidad medida» como diferencia frente a NexCAD, DraftAid y los CAD que integran planos automáticos? ¿A qué sectores les importa de verdad (auditoría, ISO 9001, defensa, sanitario)?
3. ¿Qué experimento mínimo con profesionales daría una evidencia defendible tanto para el TFG como para una empresa? ¿Cómo evitar sesgos con muestras de 10–20 planos?
4. ¿Cómo presentar el 97 % de defectos inyectados sin que se interprete como acierto con errores reales? ¿Qué métrica pedirá una empresa?
5. ¿Es razonable el criterio de la fase 1 (ahorro ≥ 50 % y voluntad de pagar)? ¿Qué preguntas de entrevista lo validan antes del piloto?
6. ¿Qué modelo de precio (por puesto, por plano, por proyecto, mantenimiento) encaja con pymes de Inventor en España?
7. ¿Qué riesgo supone depender de Inventor y de su tienda? ¿Conviene diseñar desde ya para un segundo CAD?
8. Riesgos legales: titularidad del código previo, asistencia de IA, licencia educativa, uso de la marca de Autodesk. ¿Qué haría falta para vender con tranquilidad?
9. ¿Qué parte del aprendizaje automático aporta valor real (estilo aprendido, reconocimiento de elementos, confianza) y cuál es accesoria?
10. Para el TFG: ¿es suficiente la aportación de aprendizaje automático (perfil de estilo y reconocimiento de elementos) y la evaluación en tres niveles? ¿Qué preguntaría un tribunal?
11. ¿Qué no debería hacer el autor todavía (gastos, funcionalidades, afirmaciones)?

---

## 14. Lo que no se debe afirmar (disciplina de las cifras)

- No: «detecta el 97 % de los errores de un plano». Sí: «detecta el 97 % de 8 tipos de defectos inyectados en planos propios, sin falsas alarmas en los planos limpios».
- No: «planos de calidad profesional». Sí: «planos que cumplen las reglas de legibilidad medidas y cuyas cotas se comprueban contra el modelo».
- No usar resultados con datos de terceros ni planos hechos con la licencia educativa en material comercial.
- No presentar el sistema como «el primero» en revisar planos con IA (NexCAD ya lo hace en Inventor).

---

## 15. Glosario

| Término | Significado |
|---|---|
| Intención (`DimensionIntent`) | Decisión de qué acotar, antes de dibujar: característica, valor, prioridad, regla, norma, vistas admisibles |
| Restricción / heurística / estilo | Niveles de una decisión: obligatoria, práctica habitual, preferencia de la empresa |
| Perfil de estilo | JSON con las decisiones de estilo de una empresa; se aprende de sus planos |
| Control propio | Comprobación de legibilidad y corrección de cada plano (100 − 10 por error − 2 por aviso) |
| R-G3 | Regla del autor: ningún número sobre líneas ni otros elementos |
| A/B | Comparación de dos versiones con las mismas piezas (mismas semillas) y el mismo instrumento de medida |
| GOLD / SILVER / BRONZE | Calidad de un caso de referencia (modelo + plano verificado, parcial, solo orientativo) |
| Familia | Tipo de pieza paramétrica que el generador sabe leer y acotar |

---

## 16. Documentos del repositorio para profundizar

| Documento | Contenido |
|---|---|
| `docs/ESTADO_Y_TRABAJO_PENDIENTE.md` | Estado, tareas del autor (§2), desarrollo pendiente (§3), cómo continuar (§6) |
| `docs/PLAN_COMERCIAL.md` | Tesis, capacidades V1–V11, fases, condiciones para vender el complemento |
| `docs/HERRAMIENTAS_COMERCIALES_2026.md` | Competencia, con fuentes |
| `docs/AUDITORIA_PROPIEDAD.md` | Propiedad del código, datos, modelos y dependencias |
| `docs/memoria/Memoria_TFG.docx` (capítulos en `docs/memoria/capitulos/`) | Memoria del TFG; resultados en el capítulo 6, conclusiones parciales en el 7 |
| `docs/memoria/Bitacora_TFG.docx` (`bitacora.json`) | 84 entradas técnicas con decisiones, problemas y pruebas |
| `docs/VALIDACION_TRES_NIVELES.md` | Método de validación |
| `docs/PROTOCOLO_MEDIDA_TIEMPO.md` | Cómo medir el tiempo ahorrado |
| `docs/DUDAS_TUTOR.md` | Decisiones abiertas para el tutor |
| `docs/producto/GUIA_DE_USO.md` | Guía para el cliente del piloto |
| `experiments/` | Informes de cada A/B y evaluación (p. ej. `revision/evaluacion_v8_e078.md`) |
