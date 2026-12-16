# Plan comercial y prioridades del desarrollo

Creado el 2026-10-07. El objetivo principal es **vender**; el TFG se usa para validar el motor y tiene que seguir siendo defendible. Competencia: `docs/HERRAMIENTAS_COMERCIALES_2026.md`.

## Tesis

El plano automático genérico ya lo traen los CAD (SOLIDWORKS 2026, Solid Edge 2026, Fusion). Aprender el estilo de cada empresa también lo venden ya DraftAid y Hanomi. Lo que nadie ofrece públicamente, y este proyecto ya tiene, es:

1. **la justificación de cada cota** (regla, norma y nivel A/B/C);
2. **la calidad medida** del plano;
3. **el trabajo en local**, sin subir la geometría a la nube.

Primer mercado: **pymes españolas con familias de piezas repetitivas** que usan Inventor.

**Qué se vende primero:**

- **automatización de familias de piezas** del cliente: proyecto más mantenimiento anual;
- **planos como servicio**, hechos con la herramienta y revisados por el autor.

El producto (complemento con piezas genéricas) viene solo si eso funciona.

**Candidato a primer producto de software:** el **revisor automático de planos** (V8). Funciona con los planos que la empresa ya tiene, sin generar planos de piezas cualquiera, y aprovecha piezas que ya existen.

## Qué hace vendible el proyecto

| # | Capacidad | Estado | Para el TFG |
|---|---|---|---|
| V1 | **Medir el tiempo ahorrado** y las correcciones por plano | ✅ Protocolo y cálculo (E-048); faltan las medidas | Validación humana (nivel C) |
| V2 | **Informe de justificación por plano**: cada cota con regla, norma, nivel A/B/C y nota de calidad | ✅ Hecho (E-045): HTML y JSON por plano, con catálogo de reglas. Desde E-118 es también un **registro de revisión**: versiones del motor, del catálogo y de los perfiles, edición de cada norma, reglas aplicadas, avisos y quién aprueba (campo del cajetín). Falta el apartado de cada norma y su edición UNE (tarea A4 del autor) | Explicabilidad |
| V3 | **Perfil de estilo de empresa como configuración**: cajetín, orientación del texto, lado de los Ø, filas, isométrica, tolerancias generales | ✅ Perfil en JSON (E-046, E-047): plantilla, filas, lados, texto de Ø, tolerancia y rugosidad generales. Isométrica como opción del perfil, aprendida de los planos (E-077). Lado de las series en todas las familias (E-098). Falta el lado de las series con una vista vecina al otro lado | Separa el nivel C del resto |
| V4 | **Dar de alta una familia del cliente en días**: plantilla de familia y lectura de sus IPT con parámetros | ◐ Lectura geométrica de las cinco familias (ejes, casquillos, placas, bridas y escuadras) desde un IPT o un STEP, detección automática de la familia y plano con el pipeline (E-051 a E-062); 23 de 119 piezas reales de Precious Plastic reconocidas por completo (E-102; solo investigación). Placa general con taladros por coordenadas y tabla de taladros (E-060, E-061): plano de las 25 placas reales probadas con QA medio 96,7. Plantilla de familia con esqueleto que compila y criterios de validación (E-076). Chapas de corte láser: ventanas, colisos, entallas y esquinas recortadas leídas y acotadas en la tabla (E-121), también las esquinas escalonadas de las chapas de unión por dientes (E-122). Falta medir el tiempo de alta con la familia de un piloto | Prueba que la arquitectura escala |
| V5 | **Reglas para piezas reales**: Ø de conos, entrecaras, rosca por designación, chavetero interior | Detectadas con las referencias externas | Cubrir lo que muestran las referencias humanas |
| V6 | **Aprender el perfil de estilo** a partir de 5–20 planos del cliente (extractor de decisiones y huella) | ✅ Primera versión (E-050): perfil legible con confianza por parámetro. Con perfiles conocidos, 10 placas bastan. Desde E-105 lee también las cotas de los cortes: con el perfil de ejemplo, el lado se aprende bien con 20 planos en el 100 % de las pruebas (antes, el 33 %). Falta validarlo con planos humanos | **El aprendizaje automático del TFG**, en vez de reaprender las reglas sintéticas |
| V7 | Complemento instalable de Inventor (botón «generar plano» + informe) | ✅ Instalado y probado (E-057, E-066): detecta la familia, hace el plano en unos 5 s y abre el informe. Falta probarlo con usuarios | Demostración |
| V8 | **Revisor automático de planos:** analiza los IDW que ya existen y da un informe de cotas que faltan o sobran, legibilidad (R-G3, cruces), incumplimientos de la UNE y desviaciones del estilo de la empresa | ◐ Primera versión (E-073 a E-078): legibilidad, cotas que faltan y que sobran (cada cota unida al cilindro del modelo que mide), desviaciones del estilo aprendido, escala indicada frente a la de las vistas y campos del cajetín que la empresa rellena siempre; lee tablas de taladros de Inventor, cotas por coordenadas y planos en pulgadas (E-080); esquema de la hoja con cada problema marcado; botón «Revisar plano». Detecta los 377 defectos de 8 tipos inyectados en planos propios (E-105; antes, el 97 % con otra inyección); en 60 planos limpios, 0 falsas alarmas. Falta probarlo con planos de una empresa | Aplica el validador A y el perfil de estilo a planos humanos |
| V9 | **Reconocimiento de elementos** (taladros, roscas, chaveteros, alojamientos, ranuras) en piezas de cualquier cliente, **entrenado con datos sintéticos propios** del generador | ◐ Clasificador de caras entrenado con piezas genéricas propias (E-053 a E-055): sin ver ninguna familia, reconoce los elementos de las cinco con un F1 medio de 0,86. Con chapas en los datos generados y los rasgos de cara de E-107 a E-109: exactitud 0,957 en piezas reales sencillas (solo investigación) y 0,93 de media en las familias sintéticas no vistas. Primer modelo versionado (v0.1, E-113, con ficha y registro de versiones): 0,989 en 84 piezas reales sencillas; de uso interno hasta regenerar sus datos con la licencia comercial; con umbral 0,8 se revisa el 11 % de las caras y van a revisión todos los errores. Lo más flojo: las ranuras de los ejes | Aprendizaje automático que generaliza: se entrena con sintéticos y se prueba con las referencias externas |
| V10 | **Sugerencia de tolerancias y ajustes** (H7/h6, rugosidad, tolerancias) según el tipo de elemento, aprendida de lo que usa cada empresa; siempre como sugerencia que firma una persona | Hay una versión fija (R-G2) | Opcional |
| V11 | **Confianza por decisión:** cada decisión con su probabilidad calibrada; lo dudoso se marca para revisar | ◐ Reconocimiento de elementos (E-058): confianza calibrada; con umbral 0,8 se revisa el 21 % de las caras y el 95 % de los errores va a revisión (con chapas y los rasgos de E-109, en piezas reales: ECE 0,025, el 11 % revisado y todos los errores). En el estilo (E-065), la confianza alta acierta el 99,9 % y la baja el 75 %: revisando la baja se cazan 9 de cada 10 errores | Revisión humana y modelos calibrados |

**Argumento de venta del registro de revisión (E-118).** A una empresa con un sistema de calidad (ISO 9001; la edición vigente es la ISO 9001:2026, publicada en septiembre de 2026), el informe de cada plano le sirve como evidencia de cómo se hizo y revisó. Dice con qué normas y ediciones, con qué reglas y perfiles, qué avisos hubo y quién lo aprobó.

**Lo que no se dice.** El producto **no se presenta como garantía de conformidad con las normas**, ni en la licencia de uso (P5, términos con el asesor) ni en el material comercial: genera planos y registra cómo, y la responsabilidad de aprobarlos es de quien firma el cajetín. El propio informe lo dice. Tampoco se ofrecen ASME, el tercer diedro ni reglas de sectores concretos (IATF 16949, EN 9100, ISO 13485) o de GD&T.

## La parte de IA que se puede vender

La IA actual (modelos que reaprenden las reglas a partir de datos sintéticos) **no se puede vender**. Se puede vender la IA que aprende algo del cliente que las reglas no saben, o la que resuelve lo que las reglas no pueden:

1. **Revisor de planos (V8):** la IA aporta el estilo aprendido de la empresa, para señalar lo que se desvía de su forma de hacer y no solo de la norma. Es lo que antes se puede vender. **Primera versión hecha (E-073)**, con el botón «Revisar plano» en el complemento. Las herramientas que ya existen están revisadas en `docs/HERRAMIENTAS_COMERCIALES_2026.md`: NexCAD ya ofrece un revisor con IA para Inventor y SOLIDWORKS, así que V8 no puede presentarse como el primero. Su diferencia: funciona en local, cita la regla y la norma de cada aviso, tiene tasas de detección medidas y compara con el estilo aprendido de pocos planos.
2. **Estilo de empresa aprendido, explicable y editable (V6):** un perfil legible que la empresa revisa y corrige (por ejemplo, «los Ø van en el corte el 94 % de las veces»). Frente a la caja negra de DraftAid, es auditable.
3. **Reconocimiento de elementos con datos sintéticos propios (V9):** es lo que permite pasar a piezas genéricas. Los datos generados son del autor, mientras que muchos conjuntos públicos solo permiten uso en investigación (hay que revisar la licencia de cada uno). Las referencias externas no sirven para entrenar el producto. Las que tienen licencia que permite el uso comercial (NIST y piezas propias de Precious Plastic) sí sirven para probarlo y para demostraciones, con atribución (decisión del 2026-10-24; `docs/AUDITORIA_PROPIEDAD.md`).
4. **Sugerencia de tolerancias (V10):** DraftAid aún no hace GD&T y deja las tolerancias a mano. Se ofrece siempre como sugerencia que firma una persona.

En todas ellas va la **confianza por decisión (V11)**.

**Qué no se vende como IA:** un chat que hace planos (no tiene trazabilidad), ni modelos entrenados con datos de terceros. La pyme compra minutos ahorrados y menos errores; la IA es el medio. Como argumento sí ayuda a conseguir financiación (CDTI, ENISA, ayudas a la digitalización de pymes; comprobar cuáles siguen vigentes).

**Riesgo:** cada cliente aporta pocos planos (10–20). Por eso conviene aprender un perfil de pocos parámetros y legible, no un modelo grande.

**Encaje en el TFG:** el capítulo de IA se orienta a V6 y V9:

- **V6:** aprender el perfil de estilo y medir si reproduce el de un autor que el modelo no ha visto.
- **V9:** entrenar con sintéticos y probar con piezas reales.

V10 queda para después del TFG. V8 se adelantó (E-073) porque se montaba con piezas que ya existían y es lo primero que se puede vender.

## Fases y criterios para seguir adelante

**Fase 0 · Hasta el final del TFG (coste cero).**

- **Desarrollo:** V2, V3, V1, V5 y V6, y V4 al menos con una familia nueva midiendo lo que se tarda.
- **Autor:** entrevistar a 10 oficinas técnicas o talleres. Preguntar cuántos planos hacen al mes, cuánto tardan en cada uno, qué parte son variantes, qué CAD usan, si conocen las funciones automáticas y cuánto les cuesta hoy delinear.
- **Hito de evidencia:** 10 planos reales evaluados por un profesional (avisos del revisor marcados como correctos o no; tiempo de corrección de planos generados). Sin presupuesto: pedir una sesión corta, no sus archivos (`docs/CONTACTO_EVALUADORES.md`). Toda la evidencia actual es técnica; no presentar el 97 % del revisor como acierto con errores reales: es sobre defectos inyectados en planos propios.
- **Para seguir adelante:** al menos 3 de las 10 con familias repetitivas, que noten el problema y estén dispuestas a probar.

**Fase 1 · Piloto con una empresa** (2–3 meses, a ser posible como validación del TFG).

- **Acuerdo:** confidencialidad y piloto gratis o muy barato, a cambio de sus pares IPT/IDW, poder medir y un testimonio. Se trabaja con **la licencia de Inventor de la empresa**.
- **Entregables:** su familia generada con su cajetín y su estilo, más el tiempo ahorrado, las correcciones, los planos aceptados sin cambios y el coste de dar de alta la familia.
- **Para seguir adelante:** ahorro de al menos el 50 % y voluntad de pagar.

**Fase 2 · Primeras ventas** (después del TFG).

- **Qué vender:** proyectos de automatización de familias, mantenimiento y planos como servicio.
- **Precio:** según el ahorro del cliente, no por horas.
- **Requisitos:** alta como autónomo o sociedad, contratos y licencia comercial de Inventor.
- **Canal:** distribuidores de Autodesk en España.
- **Apoyo gratuito:** el instituto de emprendimiento de la UPV y AIDIMME. Ayudas a consultar: ENISA, CDTI e IVACE.

**Fase 3 · Producto** (solo si la fase 2 funciona).

- **Complemento:** de Inventor, en local, con informe.
- **Piezas genéricas:** primero de revolución, luego prismáticas con taladros.
- **Estilo:** aprendido de las correcciones, aislado por empresa.
- **Distribución:** la tienda de Autodesk. Otros CAD, solo si lo piden los clientes.

## Vender un complemento de Inventor: condiciones y tareas (2026-10-09)

**Se puede vender.** Un complemento de pago para Inventor es un modelo habitual, y Autodesk tiene una tienda para ellos (Design and Make Marketplace; [guía para publicar complementos de Inventor](https://aps.autodesk.com/marketplace/publisher-center/inventor-publisher-guidelines)). Lo que se vende es el código propio (en el producto ya lo es todo, E-069, `docs/AUDITORIA_PROPIEDAD.md`). Cada cliente usa su propia licencia de Inventor; el producto no incluye nada de Inventor.

**Condiciones:**

- **Licencia de Inventor para desarrollar y hacer demostraciones.** La educativa no admite fines comerciales: hace falta una licencia comercial, y con ella se regenera el material de demostración. Queda fuera del coste cero del TFG.
- **No se distribuye ningún archivo de Autodesk.** Cumplido desde E-088: el paquete no lleva `Autodesk.Inventor.Interop.dll` (el complemento usa la que carga Inventor y la consola la busca en la instalación) y la compilación del producto falla si entra algún archivo de Autodesk.
- **Marca.** Autodesk e Inventor no pueden ser el nombre del producto ni sugerir que es de Autodesk; describirlo como «para Autodesk Inventor» sí, según sus normas de uso de la marca. El manifiesto se llama `Autodesk.SyntheticGen.AddIn.addin` y los botones, «Planos TFG» (tarea P3).
- **Dependencia de Inventor.** Cada versión anual obliga a recompilar y probar, y Autodesk podría incluir una función parecida. Lo atenúa que la capa de intención y la parte Python no dependen de Inventor.
- **Datos del cliente.** Todo se hace en su equipo y no se envía nada a ningún servidor. Es un argumento de venta y simplifica la protección de datos: los cajetines llevan nombres de personas, que solo se leen en local.
- **Revisión legal.** El asesor de la tarea A14 revisa también el acuerdo de publicación de la tienda ([Publisher Agreement](https://apps.autodesk.com/Content/pdf/Publisher.pdf)), las condiciones de uso de la API de Inventor y el uso de la marca.

**Canales:**

| Canal | Qué exige | Para qué |
|---|---|---|
| Venta directa (contrato con la empresa) | Licencia de uso propia; la instalación puede hacerla el autor | Piloto y primeras ventas (fases 1 y 2) |
| Distribuidores de Autodesk en España | Acuerdo con cada distribuidor | Llegar a sus clientes de Inventor (fase 2) |
| Tienda de Autodesk | Complemento sin registro (el `.addin` ya lo es); instalación sin pasos manuales, con su instalador empaquetado; licencias por activación en línea o periodo de prueba; que no bloquee ni dañe el trabajo en Inventor. La comisión la fija el acuerdo de publicación y Autodesk puede cambiarla | Producto (fase 3) |

**Tareas antes de vender** (además de A14 y la licencia comercial):

| # | Tarea | Quién | Cuándo |
|---|---|---|---|
| P1 | Licencia comercial de Inventor (o de desarrollador, p. ej. la Autodesk Developer Network: comprobar condiciones y precio). Hasta entonces, la educativa solo para el TFG y las pruebas internas del desarrollo (decisión del 2026-10-25). Con la comercial se rehace **desde cero**, a partir de los originales y con los scripts: los conjuntos de demostración (`scripts/inventor/importar_conjunto.ps1` desde los STEP y SolidWorks), sus planos (`--plano-auto`, `--plano-conjunto`), el dataset sintético si sale en algo comercial (mismas semillas), los datos de entrenamiento y cualquier modelo entrenado que vaya en el producto (lote sintético, `--caras` y entrenamiento), las cifras que se usen en el material comercial (A/B y evaluación del revisor, con los mismos scripts) y la presentación. El código no se regenera: no es un archivo de Inventor. Nunca se abre y se vuelve a guardar un archivo hecho con la educativa, ni se combina con lo nuevo, ni se abren archivos de clientes con ella. Que el asesor (A14) revise también el acuerdo de licencia educativa | Autor | Antes de la primera demostración comercial |
| P2 | Quitar `Autodesk.Inventor.Interop.dll` del paquete: comprobar al instalar (A15) que el complemento carga sin ella; para la consola, cargarla de la instalación de Inventor del cliente. **Hecho (E-088)**: probado con los cuatro botones y con la consola del paquete | Desarrollo | Antes del piloto |
| P3 | Nombre comercial: manifiesto, botones, textos e informes sin «TFG» ni «Autodesk» como marca; comprobar que el nombre está libre (OEPM, EUIPO) | Autor y desarrollo | Antes del piloto |
| P4 | Instalación sin pasos manuales: instalador empaquetado (MSI o el formato de la tienda) que incluya Python (la distribución embebible de python.org se puede redistribuir) o los informes hechos en C#. **Python incluido: hecho (E-087)**; el paquete lleva Python 3.14 en `python/runtime` y el instalador lo usa. **Instalador de un solo archivo: hecho (E-095)**, con IExpress, que viene con Windows (`cad/tools/Empaquetar-Producto.ps1` → `dist/PlanosTFG-Instalador.exe`, 12 MB). Falta el formato de la tienda (paquete o MSI) y firmarlo (P7) | Desarrollo | Antes de vender sin el autor delante |
| P5 | Licencia de uso del software (qué puede hacer el cliente, sin ceder la propiedad) y activación o periodo de prueba. **Mecanismo hecho (E-096):** licencia firmada por el autor (ECDSA, sin servidor) y prueba de 30 días, activable al compilar (`-ConLicencia`). Faltan los términos de la licencia (autor con su asesor), que deben decir que el producto no garantiza la conformidad con las normas (E-118), y, para la tienda, su servicio de derechos de uso | Autor (con el asesor) y desarrollo | Antes de la primera venta |
| P6 | Compatibilidad con más de una versión de Inventor (p. ej., 2026 y 2028) y plan de actualización anual. **Hecho en parte (E-097):** el instalador lo instala en cada versión desde la 2027 y el generador toma la plantilla de la instalación si no está la de Inventor 2027 en inglés. Falta probarlo con otra versión o idioma. Las anteriores a la 2027 necesitarían otra compilación (.NET Framework hasta la 2024; la API de la 2025 y la 2026) | Desarrollo | Antes de la tienda |
| P7 | Firma del código con un certificado, para que Windows no lo trate como software desconocido | Autor | Antes de la tienda (tiene coste) |
| P8 | Protección del código: el .NET se puede descompilar; valorar ofuscarlo antes de distribuirlo fuera de un contrato. **Evaluado (E-099, `docs/producto/PROTECCION_CODIGO.md`):** la única opción gratuita para .NET 8 es Obfuscar (MIT), que solo renombra; descargarla lo decide el autor (A16). La protección real es la licencia de uso (P5) y el contrato | Desarrollo y autor | Antes de la tienda |

## Cómo encaja el plan de desarrollo de antes (ESTADO §3 y §6, a 2026-10-07)

| Tarea | Valor para la venta | Decisión |
|---|---|---|
| D1 Etapa 2 del `Colocador` | Medio | **Reorientar:** que el lado, las filas y las anclas salgan del perfil de estilo (V3) |
| D2/D6 Casos residuales de colocación (5 planos, notas atravesadas, Ø h6 frente al chavetero) | Bajo: la calidad ya es 99,5 | **Aplazar,** salvo que aparezcan en el piloto |
| D3 Validador A con apartado UNE | Alto: es la base del informe | **Subir** y unirlo a V2 |
| D4 Comparador B sobre referencias reales | Alto: es la base para aprender el estilo | **Mantener,** orientado a V6 |
| D5 Protocolo ciego | Solo TFG | **Mantener reducido;** añadir la medida de tiempo (V1) |
| D7 Aprendizaje automático sobre el dataset sintético | Bajo: reaprende las reglas | **Reorientar a V6** (aprender el estilo desde planos) **y V9** (reconocer elementos con datos sintéticos propios) |
| D8 Familias nuevas (carcasas, bloques) | Solo si hay demanda | **Sustituir por V4:** la familia del primer cliente o piloto |
| Referencias externas (E-032 a E-042) | Medio: muestran qué reglas faltan para piezas reales | **Cerrar** con las reglas de V5; no ampliar fuentes sin un objetivo |
| Búsqueda bibliográfica | Solo TFG | **Mantener** lo justo para la memoria |

## Orden de trabajo propuesto

1. **V2:** informe de justificación por plano, junto con D3 (apartado UNE de cada regla).
2. **V3:** perfil de estilo como configuración, junto con D1 reorientado.
3. **V1:** medida del tiempo y de las correcciones; protocolo para el autor y para los evaluadores.
4. **V5:** reglas para piezas reales (tras las dudas 4 y 5 del tutor).
5. **V6:** aprender el perfil de estilo desde planos de referencia (es el aprendizaje automático del TFG), con confianza por decisión (V11).
6. **V9:** reconocimiento de elementos entrenado con datos sintéticos propios y probado con las referencias externas (segunda parte de la IA del TFG).
7. **V4:** plantilla de familia y lectura de IPT del cliente; una familia nueva midiendo el tiempo.
8. **V7:** complemento mínimo de Inventor para las demostraciones.
9. **Después del TFG:** V8, el revisor de planos (candidato a primer producto de software), y V10, la sugerencia de tolerancias.

## Documentación

La reorientación está integrada en la documentación del TFG desde la entrada **E-044** de la bitácora (2026-10-07):

- **ESTADO:** nuevo orden en §3 y §6, y tareas del autor A10 y A11.
- **Memoria:** objetivo 7 (capítulo 1), herramientas comerciales (capítulo 2) y trabajos futuros (capítulo 8).
- **Dudas para el tutor:** 11, 15 y 18.

Precios, clientes y estrategia siguen solo en este documento.

**Desde el 2026-10-25** el desarrollo se dedica a la parte comercial (producto, pruebas y demostraciones), y cada paso se registra igualmente en el TFG: bitácora, memoria (como aplicación industrial) y ESTADO (`CLAUDE.md`). Aquí solo va lo que no tiene contenido técnico.

**Presentación comercial** (privada, en inglés): https://claude.ai/artifact/UAf5mudm58iKaA1zUEBSsn. Solo usa resultados con datos propios. La versión 12 (2026-10-09) añade el revisor de planos (V8) y su posición frente a los revisores comerciales; la 14 (2026-10-09), la escala y el cajetín en el revisor (97 % de 8 tipos de defecto), la revisión de carpetas, la isométrica del perfil y la plantilla de familia. Desde E-105 la cifra del revisor es 377 de 377 con otra inyección de la «primera fila»: si se actualiza la presentación, hay que decir que es sobre defectos inyectados y que no se compara con la de antes.

**Material de prueba y de demostración con licencia comercial (E-111, 2026-10-24):** ocho conjuntos reales convertidos a Inventor (.iam que se leen enteros): la caja MTC del NIST y siete máquinas de Precious Plastic. En una demostración solo pueden salir las piezas del NIST y las propias de Precious Plastic, citando la fuente (CC BY-SA 4.0: lo que se derive de ellas, con la misma licencia), y regeneradas con la licencia comercial de Inventor (P1). Hoy, 79 de los 95 planos automáticos de esas piezas se pueden enseñar tal cual. Para que la demostración no tropiece faltaban las ventanas y entallas de las chapas de corte láser (señaladas como no reconocidas en E-112, leídas y acotadas desde E-121), la escala de las piezas grandes (E-112) y el plano de montaje del conjunto: está hecho (E-114, E-115, quinto botón «Plano de conjunto»), con cortes para los componentes ocultos; en el producto, un conjunto de 30 piezas tarda unos 11 s (E-116). Para las pruebas del producto hay un conjunto propio de 30 piezas sintéticas (`scripts/inventor/conjunto_propio.ps1`); y, para las demostraciones, un soporte de eje con piezas propias, su tornillería y un mangón con chaveta (su plano de montaje lleva un corte por el eje, sin cortar el eje ni la chaveta), con sus planos de pieza y de montaje (E-117, E-119, `--conjunto-demo`), que se rehace con un solo comando cuando se tenga la licencia comercial. Para enseñarlo fuera, solo conjuntos sin modelos de proveedores: la caja del NIST sin su tornillería de McMaster-Carr (`nist_mtc_sin_tornilleria.iam`, rehecha con la licencia comercial). Las máquinas de Precious Plastic llevan tornillería, motores y electrónica de proveedores, así que sus planos de montaje no son material de demostración mientras no se les quiten esos modelos con `scripts/inventor/quitar_componentes.ps1` (`experiments/lectura/conjuntos_licencia_comercial.md`, `experiments/conjuntos/E-114_planos_de_montaje.md`).

**Material para el piloto:** el paquete `dist/producto` (se compila con `cad/tools/Construir-Producto.ps1`) se puede copiar al equipo de la empresa e instalar con su `Instalar-Producto.ps1`; lleva la guía de uso para el cliente (`docs/producto/GUIA_DE_USO.md`). Para la prueba con sus planos: «Aprender estilo» con 5–20 planos suyos y «Revisar carpeta» con el resto, anotando qué avisos son correctos (es la medida que falta, A10/A11).

**Propiedad del producto (2026-10-08):** `docs/AUDITORIA_PROPIEDAD.md`. Inventaría código, datos, modelos y dependencias, y da un plan para que lo que se venda sea 100 % del autor. El punto principal: parte del código reutilizado de 3DDescomposer que usa el producto lleva criterios medidos en planos de la empresa con la que se hizo, y hay que sustituirlo por código propio. Hechos los pasos 2 a 5 (E-068, E-069): el producto se compila sin ningún código de 3DDescomposer. Paso 2: la colocación del producto ya no usa el optimizador reutilizado y es mejor que la de v1.0 con el mismo QA (97,2 → 99,3).
