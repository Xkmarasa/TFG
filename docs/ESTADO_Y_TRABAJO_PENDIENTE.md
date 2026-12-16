# Estado del proyecto y trabajo pendiente

**Fecha:** 2026-12-16 · **Generador:** SyntheticGen 1.1 (colocación y control propios) · **Bitácora:** hasta E-123 · **Punto de reanudación:** §6

Foto del estado actual: qué hay, con cifras; qué falta, repartido entre el **autor** (lo que solo él puede hacer) y el **desarrollo**; y cómo continuar. El historial de cada paso, con sus decisiones, problemas y pruebas, está en la bitácora (`docs/memoria/Bitacora_TFG.docx`). Para un resumen autocontenido: `docs/DOSIER_ANALISIS_EXTERNO.md`. Informe por apartados, con dónde está cada uno, lo conseguido y lo pendiente, a 2026-10-19: `docs/INFORME_ESTADO_2026-10-19.md` (y `.docx`).

**Orientación (desde el 2026-10-07):** la prioridad es la venta; el TFG tiene que seguir siendo defendible (`CLAUDE.md`, `docs/PLAN_COMERCIAL.md`). El primer producto candidato es el **revisor de planos** (V8). **Desde el 2026-10-25 el desarrollo se dedica a la parte comercial, pero cada paso se registra también en el TFG** (bitácora, memoria como aplicación industrial y este documento); precios, clientes y estrategia, solo en el plan comercial.

**Próximo hito:** 10 planos o piezas reales evaluados por un profesional. Toda la evidencia actual es técnica (datos sintéticos y defectos inyectados). El autor ha escrito a profesores y profesionales (2026-10-14); cómo hacer la sesión y qué medir: `docs/CONTACTO_EVALUADORES.md`.

---

## 1. Resultados

### 1.1 Generador y arquitectura

- **Dataset sintético:** 240 piezas de cinco familias (50 ejes, 50 bridas, 20 casquillos, 80 placas, 40 escuadras) más 40 placas generales; 3.145 cotas, todas comprobadas contra el modelo; completitud 3D→plano sin huecos (2.909 intenciones). `dataset/synthetic/`.
- **Arquitectura por capas** (intención → vistas → asignación → colocación → creación → colocación global → control), con cada decisión clasificada como restricción, heurística o estilo (`docs/criterios_acotacion_sinteticos.md`, `docs/DRAWING_INTENT.md`).
- **A/B v0.9 → v1.0:** 91,7 → 99,5 de media con el mismo analizador (163 mejor, 77 igual, 0 peor).
- **Producto con código propio** (E-067 a E-072): colocación propia 97,2 → 99,3 frente a la reutilizada (280 planos, 0 peor); control propio (`Control.cs`) equivalente al QA reutilizado; geometría de la hoja propia (`Planos.Geometria`). El producto se compila sin código de 3DDescomposer.
- **Colocación y control desde entonces** (280 planos, siempre 0 peor):
  - tras ver las circunferencias como obstáculo, control medio 98,9; con la segunda pasada de la reparación (E-086), 99,0; moviendo los símbolos de rugosidad atravesados (E-090), 99,3, y también los que llevan directriz (E-091), 99,5, con 7 errores;
  - el control ve más desde E-092 a E-094: las etiquetas de corte medidas en los PDF, la caja medida de los símbolos, las etiquetas de vista y las prolongaciones de las líneas que dibuja Inventor. Con ese control, más estricto, la referencia daba 24 errores; al generar con E-094 quedan **12 en 280 planos, con 99,3 de media**;
  - E-101: en 29 de las 50 bridas la serie de espesores caía dentro del corte, sin que el control lo viera; ahora va sobre su borde real.
- **Informe de justificación** por plano (E-045): cada cota con su regla, su norma y su nivel; catálogo de 38 reglas.

### 1.2 Estilo de empresa (V3, V6, V11)

- **Perfil de estilo** como configuración (E-046, E-047, E-077, E-098): filas, lados (desde E-098 también en bridas, casquillos y escuadras), texto de Ø, tolerancia y rugosidad generales, plantilla, isométrica y campos obligatorios del cajetín.
- **Aprendido de los planos** (E-050): con ~10 planos de una familia se recupera exactamente un perfil conocido. La confianza vale (E-065): alta 99,9 % de aciertos, media 96,2 %, baja 75 %.
- **Desde E-105** el extractor lee también las cotas de las vistas en corte y deja fuera las series encajadas entre dos vistas. Con el perfil de la empresa de ejemplo, el lado de las series se aprende bien en el 100 % de las pruebas con 20 planos, frente al 33 % de antes. En 37 planos humanos de Autodesk (investigación), el perfil aprendido apenas cambia.

### 1.3 Piezas de clientes (V4)

- **Lectores** de las cinco familias desde IPT o STEP y **detección de la familia** (E-051 a E-062): exactos en las sintéticas; 23 de 119 piezas reales de Precious Plastic reconocidas por completo (20 hasta el chaflán de la boca del agujero de las bridas, E-102) (las demás, «incompletas» con lo no reconocido explicado). El rebaje de centrado del agujero de las bridas se lee, pero queda como parche sin validar (E-103, `experiments/pendiente/`).
- **Conjuntos reales con licencia comercial** (E-111): el conjunto MTC del NIST y siete de Precious Plastic convertidos a Inventor (.iam con sus .ipt; todos se leen enteros, hasta 164 piezas y 658 apariciones). En sus 532 piezas, 253 tienen familia y 95 se reconocen por completo; sus planos automáticos dan control medio 99,4, y a ojo 79 de 95 se pueden enseñar tal cual. Fallan las chapas de corte láser (ventanas y entallas sin acotar, 12), una chapa grande que no cabe en A3, dos casquillos sin la longitud y un eje con dos cabezas (`experiments/lectura/conjuntos_licencia_comercial.md`).
- **Planos de montaje** (E-114, E-115): `--plano-conjunto` y el botón «Plano de conjunto». Llevan alzado, perfil, planta o corte para los componentes ocultos, isométrica en el mayor hueco libre, lista de piezas y un globo por elemento en la vista en la que mejor se ve. En los nueve conjuntos de prueba, control 100 en los nueve; la trituradora Pro lleva dos cortes (E-116). En el producto (dentro de Inventor), un conjunto propio de 30 piezas tarda 11 s; el programa de investigación tarda el triple, porque llama a Inventor desde fuera (`experiments/conjuntos/E-116_tiempo_y_conjunto_propio.md`). Conjunto de demostración con piezas propias (E-117): el soporte de eje (`SyntheticGen --conjunto-demo <carpeta>`), con sus seis planos de pieza leídos y el de montaje, todos sin errores. Para las pruebas del producto: el soporte de eje, el conjunto propio de 30 piezas (`scripts/inventor/conjunto_propio.ps1`, en `output/conjunto_propio`) y `dataset/externo/nist_mtc/inventor/nist_mtc_sin_tornilleria.iam`, sin la tornillería de McMaster-Carr.
- **Placa general** con taladros por coordenadas y **tabla de taladros** (E-060, E-061).
- **Chapas de corte láser** (E-121): ventanas, colisos, entallas y esquinas recortadas se leen, se generan en las chapas propias y van en la tabla de taladros con su posición medida en la vista. 30 chapas propias leídas por completo (65 de 65 ventanas y colisos, 49 de 49 entallas y esquinas) y 30 planos con control 100. En las piezas de los conjuntos reales, las reconocidas por completo pasan de 83 a 92 (9 de las 12 chapas con huecos de E-111), sin ninguna que deje de estarlo. Las esquinas escalonadas de las chapas de unión por dientes se leen como varias esquinas recortadas anidadas (E-122): las tres chapas laterales de la trituradora v2.0, que quedaban incompletas, se leen ya por completo y sus planos salen con control 100. [PENDIENTE: detección en los ocho conjuntos reales; el lote del 2026-10-26 se cortó después de dos.] (`experiments/lectura/E-121_huecos_de_chapas_de_corte_laser.md`, `experiments/lectura/E-122_esquinas_escalonadas.md`).
- **Plantilla para dar de alta una familia** (E-076): procedimiento y esqueleto que compila.

### 1.4 Revisor de planos (V8)

- Legibilidad, cotas que faltan y que sobran (cada cota unida al cilindro del modelo que mide), escala, cajetín y desviaciones del estilo, con un esquema de la hoja donde se marca cada problema (E-072 a E-078).
- **Evaluación con defectos inyectados** en 60 planos propios: **377 de 377** de 8 tipos, **0 falsas alarmas** en los planos limpios (E-105, `experiments/revision/evaluacion_v8_e105.md`). La cifra anterior, 344 de 353 (97 %, E-078), se midió con otra inyección de la «primera fila» y no se compara con esta. Es validación técnica: no mide los errores de un delineante.
- **Planos de otras empresas** (E-080 a E-082): lee tablas de taladros de Inventor, cotas por coordenadas y planos en pulgadas; las tablas son obstáculo; comprueba la legibilidad de las cotas por coordenadas.
- **Revisión de carpetas** con índice y resumen (E-079, E-084); **hoja de validación** para medirlo con planos reales (E-085).

### 1.5 Reconocimiento de elementos (V9, V11)

- Entrenado solo con piezas propias (sintéticas, genéricas, chapas). En familias no vistas, F1 medio 0,86 (E-055). En piezas reales sencillas, exactitud 0,94–0,955 (E-063, E-064).
- **Modelo versionado (E-113):** la v0.1 (`output/modelos/reconocimiento_v0.1.joblib`, ficha y registro en `experiments/ml_v9/modelos/`) acierta el 98,9 % de las caras en 84 piezas reales sencillas (antes se evaluaba con 26), con ECE 0,025 y un 5 % de caras a revisar con umbral 0,8. Uso interno: sus datos son de la licencia educativa.
- Con los rasgos de cara de E-107 a E-109 (barrido de los arcos, el cilindro exterior como referencia de «coaxial» y la convexidad de las vecinas cilíndricas): **0,957 en piezas reales** (255 caras de 26 piezas, ECE 0,025; con umbral 0,8 se revisa el 11 % de las caras y entre ellas están todos los errores) y **0,93 de media en las familias no vistas**. Las chapas ya no obligan a elegir entre las dos cosas. Lo más flojo: el eje (0,80), sobre todo sus ranuras. E-106 (pasante o ciego, solo) fue un resultado negativo. `experiments/ml_v9/`.
- Los primeros modelos sobre el dataset sintético (E-029) reaprenden las reglas del generador: verifican el circuito, no miden calidad profesional.

### 1.6 Referencias externas (solo investigación, E-032 a E-043)

Leister, Precious Plastic, NIST y muestras de Autodesk (`dataset/externo/`, fuera de git). Las reglas reproducen ~70 % de lo que acota el delineante (86–87 % contando formas equivalentes). Faltan en las reglas: Ø de conos, entrecaras, chaveteros interiores, patrón cuadrado y rosca por designación (V5). Informes en `experiments/referencias_externas/`.

### 1.7 Producto y material comercial

- **Complemento de Inventor** con cuatro botones: «Generar plano», «Revisar plano», «Revisar carpeta» y «Aprender estilo» (E-057, E-066, E-079).
- **Paquete del producto** (`cad/tools/Construir-Producto.ps1` → `dist/producto`), trasladable, con instalador (`-Simular`), guía de uso para el cliente (E-071, E-083) Python incluido (`python\runtime`, E-087) e instalador de un solo archivo (`dist/PlanosTFG-Instalador.exe`, E-095): el cliente no instala nada más que el complemento. Sin ningún archivo de Autodesk (E-088). El paquete instalado está al día (2026-10-14) y sus cuatro botones funcionan en modo silencioso con el Python incluido. **Instalado por el autor** (comprobado el 2026-10-14: el manifiesto apunta a `dist\producto` y la configuración tiene Python).
- **Licencia y prueba** (E-096): licencia firmada por el autor (ECDSA, sin servidor; comprobada con las pruebas automáticas) y prueba de 30 días (comprobada dentro de Inventor). **Varias versiones e idiomas de Inventor** (E-097): el instalador lo pone en cada versión desde la 2027 y la plantilla sale de la instalación si falta la fija (probado solo con la 2027 en inglés de este equipo y con carpetas simuladas de la 2026 y la 2028). **Protección del código** evaluada (E-099, `docs/producto/PROTECCION_CODIGO.md`).
- **Presentación comercial** (versión 16, en inglés, solo con datos propios; sus cifras son de antes de E-093) y condiciones para vender el complemento (`docs/PLAN_COMERCIAL.md`, tareas P1 a P8).
- **Asistente local** (E-123): explica el informe de justificación en pocas frases con un modelo pequeño que corre en el ordenador (Ollama, Qwen3.5-2B), sin que el plano salga de la máquina, y avisa de las reglas y las cifras que el informe no contiene (`python -m drawing_ai.asistente <pieza.json>`). Aún no está en el paquete del producto ni en el complemento.

### 1.8 Pruebas

C# 50 casos (`dotnet run --project cad/tools/SyntheticGen.Tests`); Python 81 (`.venv\Scripts\python -m pytest tests`), a 2026-12-16.

---

## 2. Tareas del AUTOR (solo las puede hacer él)

| # | Tarea | Por qué | Cómo |
|---|---|---|---|
| A1 | **Reunión con el tutor** | Desbloquea alcance, calendario, referencias GOLD y las decisiones de acotación abiertas (V5, modo chapa, revisor en el TFG) | Llevar `docs/DUDAS_TUTOR.docx` (21 dudas por prioridad; resumen y dudas 10 y 21 al día con E-111 a E-118, el 2026-10-25) y anotar las respuestas |
| A7 | **Evaluación por un profesional: 10 planos reales** (en marcha: escritos el 2026-10-14) y evaluación ciega con 2–3 evaluadores | Es la evidencia que falta para el TFG (nivel C) y para la venta | `docs/CONTACTO_EVALUADORES.md`: mensaje, qué llevar (hoja de validación E-085, protocolo de tiempos) y qué medir. Kit ciego: `output/evaluacion_ciega_v09_v10` |
| A2 | **Pedir ejercicios de Expresión Gráfica u Oficina Técnica** (20–50, con IPT + IDW corregidos) | Referencias GOLD | Con autorización escrita. Preguntar: «¿Cumple las convenciones que enseñáis como correctas?» |
| A10 | **Entrevistar a 10 oficinas técnicas o talleres** | Comprobar la demanda antes de invertir más | Preguntas en `docs/PLAN_COMERCIAL.md`, fase 0 |
| A11 | **Buscar una empresa para un piloto** (Inventor, familias repetitivas) | Validación real y primer cliente | Tras hablarlo con el tutor (duda 18); acuerdo de confidencialidad. Material: paquete, guía y presentación |
| A12 | **Medir tiempos:** delinear a mano frente a revisar un plano generado (≥ 5 piezas por familia y modo, grupos cruzados) | Primer dato de tiempo ahorrado | `docs/PROTOCOLO_MEDIDA_TIEMPO.md`; registros en `benchmark/tiempos/registros/`; `python scripts/validacion/tiempos.py` |
| A15 | **Usar el producto instalado como un cliente:** los cinco botones a mano (el quinto, «Plano de conjunto», con un .iam abierto), con sus diálogos (elegir carpeta, aceptar el perfil), con piezas y planos propios | Es la versión que se vende | Instalación ✅. Prueba automática ✅ (2026-10-14 y, con E-094 a E-105, el 2026-10-18 y 19): los cuatro botones en modo silencioso, con el Python incluido y sin la DLL de Autodesk (E-087, E-088); los cinco, con E-118, el 2026-10-25. Falta el uso a mano, y probar el instalador de un solo archivo (`dist/PlanosTFG-Instalador.exe`, E-095), que cambia la instalación a `%LOCALAPPDATA%\Programs\PlanosTFG`. Si el instalador dice que Inventor sigue abierto, puede quedar una instancia sin ventana: cerrarla desde el Administrador de tareas |
| A14 | **Titularidad y revisión legal:** confirmar por escrito que 3DDescomposer no se hizo por encargo ni bajo contrato; que un asesor revise `docs/AUDITORIA_PROPIEDAD.md`, las condiciones de Autodesk (tienda, API, marca) y la licencia de uso del producto | Para vender, todo tiene que ser del autor | Auditoría §6 y tareas P1 a P8 del plan comercial |
| P1 | **Licencia comercial de Inventor** | La educativa no admite demostraciones comerciales | Antes de la primera demostración comercial; regenerar con ella el material de demostración |
| P5 | **Clave de las licencias** | Sin la clave privada no se pueden emitir licencias | Está en `%USERPROFILE%\.planos-tfg\clave_privada.pem` (creada el 2026-10-18, fuera del repositorio): guardar una copia en un sitio seguro. Términos de la licencia con el asesor (A14) |
| A16 | **Protección del código (P8)** | Antes de la tienda, el .NET del producto se puede descompilar | Decidir si se descarga Obfuscar (gratis, licencia MIT) para pasarlo al compilar el producto; ver `docs/producto/PROTECCION_CODIGO.md` |
| P3 | **Nombre comercial** | El complemento se llama aún «Planos TFG» | Elegirlo y comprobar que está libre (OEPM, EUIPO); el cambio en el código lo hace el desarrollo |
| A4 | **Contrastar las reglas con las normas UNE** en AENORmás | Pasar las reglas de «heurística» a «norma contrastada» | Anotar el apartado en `docs/normativa/catalogo_reglas.json` (`apartado`, `contrastada`, `nota_contraste`) y regenerar los informes de justificación. Desde E-118, también: la edición UNE vigente de cada norma en `docs/normativa/ediciones_normas.json` (las ISO ya están comprobadas en iso.org); si la UNE-EN ISO 1302 sigue vigente, ya que su base ISO está anulada; y la adopción de la nueva ISO 2768 |
| A3 | **Acotar a mano eje_001.idw** | Experimento R6 y primer caso de referencia (`EJE-R-001`) | `dataset/raw/propias/eje_001/eje_001.idw`; crear `benchmark/references/ejes/EJE-R-001/metadata.json` |
| A5 | **Revisar una muestra de planos generados** (p. ej. 5 ejes, 5 bridas, 10 placas) | Primera tasa de correcciones humanas | `dataset/synthetic/verificacion_planos.xlsx` |

Hechas: A6 (licencia de las muestras de Autodesk), A6b, A8 (limpieza de `OldVersions`), A9 (suspensión al cerrar la tapa), A13 (complemento de investigación), instalación de A15.

---

## 3. Desarrollo pendiente (por orden)

1. **Preparar la venta** (`docs/PLAN_COMERCIAL.md`, P3 a P8; P2 hecho en E-088: el paquete ya no lleva archivos de Autodesk): nombre comercial cuando el autor lo elija (P3); formato de la tienda para el instalador (P4: el instalador de un solo archivo con Python incluido ya está hecho, E-087 y E-095); términos de la licencia de uso (P5: el mecanismo de licencia y prueba ya está hecho, E-096); protección del código (P8: evaluada en E-099; falta la decisión del autor, A16); varias versiones de Inventor (P6: el instalador y la plantilla ya no dependen de la versión ni del idioma, E-097; falta probarlo con otra versión o idioma). Actualizar la presentación comercial con las cifras de E-093 a E-109 que salen de datos propios (las de piezas reales de terceros no pueden ir).
2. **V3:** hechos el lado de las series en bridas, casquillos y escuadras desde el perfil (E-098) y las evidencias de estilo de las vistas en corte sin las series encajadas entre dos vistas (E-100 y E-105). Queda:
   - la primera fila «corta» del generador en series de dos filas, que rebaja la confianza de la primera fila aprendida;
   - el lado de las series con una vista vecina o anotaciones al otro lado (duda 20 del tutor).
3. **Colocación y control** (`experiments/pendiente/LEEME.md`):
   - **E-091**, símbolos con directriz atravesados: adoptado el 2026-10-15 (3 bridas mejor, 0 peor; control 99,5).
   - **E-092**, zonas de las etiquetas de corte medidas en los PDF: adoptado el 2026-10-15. El control ve 9 de los 16 planos con algo sobre una etiqueta real, sin falsas alarmas (antes, 0 y 3), y al generar desaparecen los textos sobre etiquetas.
   - **E-093**, caja medida de los símbolos de rugosidad y etiquetas de vista como obstáculo: adoptado el 2026-10-18. El control ve 23 de los 26 planos con un símbolo o una etiqueta pisados (antes, ninguno) y, al generar, mejoran 26 planos y ninguno empeora (errores 39 → 7).
   - **E-094**, prolongación de las auxiliares y de la línea de cota hasta su texto: adoptado el 2026-10-18 (`experiments/colocacion/AB_prolongacion_de_lineas.md`). El control ve 17 errores reales más en la referencia y, al generar, mejoran 12 ejes y ninguno empeora (errores 24 → 12): se aparta el símbolo que la línea del Ø h6 atravesaba.
   - **E-101**, la serie de espesores de la brida sobre el borde real del corte: adoptado el 2026-10-18 (`experiments/colocacion/AB_espesores_brida.md`). En 29 de las 50 bridas la serie caía dentro del agujero o entre los taladros, sin que el control lo viera; ahora en ninguna. Queda el Ø exterior de algunas bridas, que la reparación deja dentro del agujero desde v1.0.
   - Después:
     - un margen para los textos junto a las etiquetas de corte;
     - las 6 placas y los 4 ejes con una auxiliar sobre la etiqueta (habría que mover la línea de corte o su etiqueta);
     - en el control: la interrupción de la línea de cota que hace Inventor alrededor de un texto (falsa alarma en EJE-S-0048); la directriz de un Ø sobre un símbolo (PLG-S-0021, no la ve); y una cota dentro de la pieza en un hueco blanco, que tampoco ve (E-101 lo arregló en las bridas, pero no hay regla general);
     - EJE-S-0047, el Ø sobre la vista de EJE-S-0031, las notas atravesadas (PLG-S-0011) y los cruces que quedan en algunos ejes.
4. **V5 y modo chapa** (tras las dudas 4, 5 y 19 del tutor): Ø de conos, entrecaras, chaveteros interiores, patrón cuadrado, rosca por designación; placas simétricas desde el eje de simetría.
5. **V4:** en las placas de chapa, los huecos no pasantes, en L o con radios distintos, las esquinas escalonadas con radios y los cantos inclinados (las ventanas, colisos, entallas y esquinas recortadas, E-121, y las esquinas escalonadas de las uniones por dientes, E-122, ya se leen y van en la tabla); que el control vea las marcas que se pisan entre sí o con el contorno (E-122: lo vio la revisión a ojo); en los planos de montaje, la tornillería dentro de subconjuntos o sin un nombre que la identifique (E-119); hechos en E-112: escala 1:10 y 1:20 para piezas grandes con su comprobación en el control, el eje con el diámetro mayor en los dos extremos y la longitud total de los casquillos de pared fina; agujeros escalonados en bridas y casquillos (p. ej., el rebaje de centrado Ø80 × 2 de la brida del husillo de Precious Plastic, que lee el parche de E-103 y queda sin validar porque no hay ninguna pieza con rebaje que encaje en la familia; el chaflán de la boca del agujero de las bridas ya está, E-102); agujeros interiores y entrecaras en ejes; roscas de un STEP. Medir el tiempo de alta con la familia de un piloto.
6. **V9:** equilibrar las formas de partida de las piezas genéricas. E-104: la cantidad de chapas no importa. E-107 y E-108: con el barrido de las aristas en arco, el rasgo de pasante o ciego y el cilindro exterior como referencia de «coaxial», el entrenamiento con chapas da 0,94 en las piezas reales y 0,93 en las familias (antes, 0,94 y 0,82). E-109, con las vecinas cilíndricas convexas y cóncavas: 0,957 y 0,934. Queda el eje (0,80), sobre todo sus ranuras; casos que fallan (ranuras estrechas, radios interiores a lo largo de una arista). El etiquetado a mano de piezas complejas necesita al autor o a un evaluador.
7. **Con los planos de los evaluadores:** medir el revisor con la hoja de validación y el estilo aprendido con planos de un autor (V6). Si traen `.dwg` de Inventor: admitirlos en el revisor y en «Aprender estilo», probándolo antes con Inventor visible y un DWG real (E-089: crear o guardar DWG desde la API en modo silencioso colgó Inventor).

**Aplazados** (solo si sirven a lo anterior): corregir la atribución de la vista en el lector reutilizado (investigación, E-043); nuevas fuentes de referencias externas; familias sin demanda; la brida CTC-05 del NIST (en pulgadas).

---

## 4. Dónde está cada cosa

| Qué | Dónde |
|---|---|
| Plan comercial, competencia, propiedad | `docs/PLAN_COMERCIAL.md`, `docs/HERRAMIENTAS_COMERCIALES_2026.md`, `docs/AUDITORIA_PROPIEDAD.md` |
| Memoria y bitácora | `docs/memoria/` (capítulos en `capitulos/*.md`, fuente de la bitácora en `bitacora.json`) |
| Reglas y arquitectura | `docs/criterios_acotacion_sinteticos.md`, `docs/DRAWING_INTENT.md`, `docs/ARBOL_DECISION_ACOTACION.md`, `docs/normativa/` |
| Validación | `docs/VALIDACION_TRES_NIVELES.md`, `benchmark/`, `docs/CONTACTO_EVALUADORES.md`, `docs/PROTOCOLO_MEDIDA_TIEMPO.md` |
| Producto | `cad/tools/SyntheticGen.AddIn/LEEME.md`, `docs/producto/GUIA_DE_USO.md`, `cad/tools/Construir-Producto.ps1`, `cad/tools/Instalar-Producto.ps1`, `cad/tools/Probar-Producto.ps1` (prueba automática de los cuatro botones) |
| Generador y lectores | `cad/tools/SyntheticGen` (Inventor), `cad/tools/SyntheticGen.Intenciones` (sin Inventor), `cad/tools/Planos.Geometria` |
| Python | `src/drawing_ai/` (informes, estilo, revisión, ml, validación) y `scripts/` |
| Datos | `dataset/synthetic/` (propio), `dataset/externo/` (terceros, solo investigación, fuera de git) |
| Resultados de cada A/B y evaluación | `experiments/` (cambios pendientes de validar en `experiments/pendiente/`) |

**Órdenes habituales** (desde la raíz; las de SyntheticGen, con Inventor abierto o lo arrancan):

| Tarea | Orden |
|---|---|
| Pruebas | `dotnet run --project cad/tools/SyntheticGen.Tests` · `.venv\Scripts\python -m pytest tests` |
| Lote sintético (modo producto) | `SyntheticGen.exe --lote <familia> <desde> <hasta> <salida> --producto [--perfil <perfil.json>] [--rehacer]` |
| Plano de una pieza ajena | `SyntheticGen.exe --plano-auto <pieza.ipt|stp|carpeta> <salida> --producto` |
| Revisar planos | `SyntheticGen.exe --revisar <planos> <revisiones> --producto` y `python scripts/revision/informe_revision.py <revisiones> [--perfil <perfil.json>]` |
| Hoja de validación del revisor | `python scripts/revision/validar_revisor.py hoja <revisiones>/informes hoja.csv` · `… precision hoja.csv` |
| Aprender un perfil de estilo | `SyntheticGen.exe --estilo <planos> <evidencias>` y `python scripts/estilo/aprender_perfil.py <evidencias> <perfil.json>` |
| Control propio de planos existentes | `SyntheticGen.exe --control <carpeta>` |
| Informe de justificación | `python scripts/informes/informe_justificacion.py <carpeta>` |
| Evaluar el revisor con defectos inyectados | `SyntheticGen.exe --inyectar-defectos <limpios> <copias> [semilla] [tipos]`, `--revisar` y `python scripts/revision/evaluar_revisor.py …` |
| Compilar e instalar el producto (Inventor cerrado) | `powershell -ExecutionPolicy Bypass -File cad\tools\Construir-Producto.ps1` · `… dist\producto\Instalar-Producto.ps1 [-Simular]` · probarlo: `… cad\tools\Probar-Producto.ps1 -Pieza <ipt> -Planos <carpeta> -Salida <carpeta>` |
| Nueva familia | `python scripts/familia/nueva_familia.py <clave> <Clase> "<Nombre>" <COD> <carpeta>` (`docs/PLANTILLA_FAMILIA.md`) |

`SyntheticGen.exe` es `cad\tools\SyntheticGen\bin\Debug\net8.0-windows\SyntheticGen.exe` (compilar con `dotnet build cad/tools/SyntheticGen`).

---

## 5. Reglas de trabajo

- Cada paso termina con su entrada de bitácora, la memoria y este documento al día, y los Word regenerados (`CLAUDE.md`).
- Cambios en el generador: pruebas y A/B con las mismas semillas y el mismo control antes de adoptarlos; lo no validado va como parche a `experiments/pendiente/`.
- Reiniciar Inventor antes de lotes largos: con el mismo Inventor abierto muchas horas, los lotes van varias veces más lentos.
- Si un lote arrancó Inventor, cerrarlo al terminar: deja una instancia sin ventana que bloquea el instalador del producto. Con el complemento del producto instalado, `Construir-Producto.ps1` necesita Inventor cerrado (la DLL está en uso).
- Al editar código desde la consola, cuidado con las barras invertidas (`\b`, `\t`): usar las herramientas de edición y comprobar los bytes de control con Python.
- La licencia educativa, solo para el TFG y las pruebas internas del desarrollo. Todo lo que salga fuera se rehace desde cero con la licencia comercial (a partir de los originales, con los scripts; nunca reabriendo archivos hechos con la educativa), y nunca se abren archivos de clientes con ella (decisión del autor del 2026-10-25; lista en el plan comercial, P1). De `dataset/externo`, en las pruebas del producto y en el material comercial solo entra lo que tiene una licencia que permite el uso comercial, anotada en su `fichas.json` (`uso_comercial`): hoy, las piezas del NIST y las piezas propias de Precious Plastic (CC BY-SA, con atribución). Nunca las muestras de Autodesk ni modelos de catálogos de proveedores (decisión del autor del 2026-10-24).

---

## 6. Punto de reanudación

**Últimas sesiones:** 2026-10-18 y 19 (trabajo desatendido, E-093 a E-109), revisión de la documentación del 2026-10-19 (E-110), conjuntos de prueba con licencia comercial del 2026-10-24 (E-111) y, el 2026-10-25, sus arreglos (E-112), el primer modelo versionado (E-113), los planos de montaje (E-114 a E-116), el conjunto de demostración (E-117, E-119 y E-120), la separación entre norma y estilo (E-118), el 2026-10-26, las chapas de corte láser (E-121 y E-122) y, el 2026-12-09, el asistente local (E-123), documentado el 2026-12-16.

**Para empezar la siguiente sesión** (en este orden):
1. Lo demás, por el orden de §3. Lo que más acerca a la venta ahora son las tareas del autor A7, A10 y A1 (§2).
- **E-121:** ventanas, colisos, entallas y esquinas recortadas de las chapas de corte láser: clasificador sin Inventor (`Planos.Geometria/Recortes.cs`), lector, generador y filas en la tabla de taladros, con la posición medida en la vista. Chapas propias de prueba con `SyntheticGen --placas-huecos <carpeta> <n> [semilla]` (30 con la semilla 7, en `output/e121_esquinas30c`: leídas por completo y con control 100). Las cotas totales de una placa con entallas o esquinas se miden desde la esquina teórica (UNE-EN ISO 129-1). En las piezas de los conjuntos reales, las reconocidas por completo pasan de 83 a 92 (9 de las 12 chapas con huecos de E-111), sin ninguna que deje de estarlo. A/B de 280 piezas frente a `output/ab/e118`: planos idénticos (mismo control, mismas posiciones y mismo texto en los 280 PDF, sin contar la fecha); `output/ab/e121` fue la referencia hasta E-122. El producto se recompila con E-122.
- **E-122:** esquinas escalonadas de las chapas de unión por dientes, como varias esquinas recortadas anidadas (`Recortes.Escalera`); marcas de varias esquinas en un mismo punto separadas por el ancho de su texto, y la de una ventana que no cabe, del lado del centro de la placa. Las tres chapas laterales de la trituradora v2.0, leídas por completo y con control 100 (`output/e122_lateralesc`); 30 chapas propias con escaleras, leídas por completo y con control 100 (`output/e122_chapas30`). [PENDIENTE: detección en los ocho conjuntos reales, cortada el 2026-10-26 después de dos, y A/B de las 280 piezas frente a `output/ab/e121`.] **Falta recompilar el producto con E-121 y E-122** (con Inventor cerrado) y pasar `Probar-Producto.ps1`.
- **E-123:** asistente local que explica el informe de justificación (`src/drawing_ai/asistente`, `python -m drawing_ai.asistente <pieza.json> [--cota ID]`). Necesita Ollama con `qwen3.5:2b`. Quedan la comparación de modelos con casos guardados, la licencia del modelo y su paso al producto (`experiments/informe_justificacion/E-123_asistente_local.md`).
- **E-120:** mangón de acoplamiento con chaveta en el soporte de eje (`output\demo_soporte_e120`). La chaveta queda oculta y el plano lleva un corte por el eje. El botón del producto lo hace en 3,1 s, sin rayar el eje ni la chaveta, con 12 globos de 12 y control 100. Queda probado dentro del producto el paso de quitar piezas de un corte.
- **E-119:** tornillería propia en el soporte de eje (tornillos M8 × 20 y × 35, arandelas y tuercas; no se cortan) y, en los planos de montaje, la tornillería, pasadores, chavetas y ejes se quitan de los cortes longitudinales desde el navegador del plano (comando `AllowNoneParticipation`; la API no tiene la participación de cada componente). Nueve conjuntos con control 100; el corte B-B de la trituradora Pro deja de rayar 8 tornillos y tuercas. Producto recompilado con E-119 y probado (los cinco botones, con el soporte de eje y su tornillería); instalador rehecho, pasa la simulación. El paso de quitar piezas de un corte se probó dentro del producto en E-120.
- **E-118** (pedido por la sesión Secundario, aprobado por el autor): norma y estilo separados (`PerfilNorma`: solo ISO, primer diedro y mm; ASME y tercer diedro se rechazan), edición de cada norma (`docs/normativa/ediciones_normas.json`, comprobadas en iso.org; las UNE, pendientes de AENORmás), catálogo de reglas 1.1 (edición, severidad, ámbito, versión, excepciones) e informe de justificación con registro de revisión. La tolerancia general no declarada se avisa en el informe. Hallazgos: **la ISO 1302 (rugosidad) está anulada** (la sustituye la ISO 21920-1:2021) y **la ISO 2768-1 tiene una nueva edición en publicación**. A/B frente a `output/ab/e117`: planos idénticos (mismo control, mismas posiciones y mismo texto en los 280 PDF); **`output/ab/e118` es la referencia del próximo A/B** (binario en `output/ab/bin_e118`). Producto recompilado con E-116 a E-118 y probado: los cinco botones funcionan con el soporte de eje («Plano de conjunto»: A3 1:5, 6 globos de 6, control 100, 1,5 s dentro de Inventor), el informe del producto lleva el registro de revisión, y el instalador está rehecho y pasa la simulación.
- **E-117:** conjunto de demostración con piezas propias (`--conjunto-demo`, soporte de eje): sin interferencias, seis planos de pieza leídos y el de montaje sin errores. En los planos de piezas leídas, la nota ya no dice «SINTÉTICO» y el número del cajetín es el número de pieza del modelo. Letras de dos cortes cercanos escalonadas. A/B de 280 piezas igual que la referencia, con el mismo texto en los PDF: `output/ab/e117` fue la referencia hasta E-118. En el producto desde E-118.
- **E-116:** producto recompilado con el quinto botón (E-115) y probado: los cinco botones funcionan. Tiempo: dentro de Inventor, la tercera parte que desde el programa de investigación (11,2 frente a 33,7 s con el conjunto propio de 30 piezas). Poda exacta del anclaje, largo de las curvas en una llamada y corte B-B que ya entra: control 100 en los nueve conjuntos. `scripts/inventor/conjunto_propio.ps1`. La fecha de prueba que anota el complemento cambia según desde dónde se arranque Inventor (el contenedor de la aplicación de escritorio redirige `%APPDATA%`); no pasa en el equipo de un cliente. En el producto desde E-118.
- **E-115:** planos de montaje con cortes para los componentes ocultos, globo en la vista en la que mejor se ve cada componente, isométrica en el mayor hueco, nota y número del plano dentro del cajetín, letra de corte sin la zona (también en los planos de pieza: A/B de 280 piezas igual que la referencia, con el mismo control y las mismas posiciones; `output/ab/e115` fue la referencia hasta E-117). `scripts/inventor/quitar_componentes.ps1` y el conjunto del NIST sin tornillería (la de McMaster-Carr no entra en lo comercial; tampoco los modelos de proveedores de las máquinas de Precious Plastic). El corte B-B y el tiempo quedaron resueltos en E-116.
- **E-114:** planos de montaje (`--plano-conjunto`, botón «Plano de conjunto»). El producto se recompiló y probó con el quinto botón en E-116.
- **E-113:** primer modelo de reconocimiento versionado (v0.1), con `scripts/ml/entrenar_modelo.py` y evaluación en 84 piezas reales. Para la siguiente versión: `--version v0.2` con los mismos argumentos y comparar en el registro.
- **E-112:** lector de placas (huecos no circulares y entallas, como no reconocidos), escalas 1:10 y 1:20, control de vistas fuera del marco o sobre el cajetín, casquillos de pared fina y eje en pulgadas. Adoptado: el A/B de 280 piezas (`output/ab/e112`) sale igual que la referencia, con las mismas posiciones y el mismo control. Su lote, `output/ab/e112`, fue la referencia hasta E-115. El plano de montaje, que aquí figuraba en curso, se terminó en E-114.
- **E-111:** conjuntos del NIST y de Precious Plastic convertidos a Inventor en `dataset/externo/nist_mtc/inventor` y `dataset/externo/preciousplastic/inventor/<máquina>`; detecciones y planos en `output/conjuntos`. Para lo comercial, solo las piezas del NIST y las propias de Precious Plastic, con atribución. Inventor se colgaba al arrancarlo desde los scripts (sin diálogo, con el agente de licencias): abrir Inventor a mano y dejar que los scripts se enganchen.
- Adoptados: **E-093** (caja medida de los símbolos y etiquetas de vista), **E-094** (prolongación de las líneas en el `Medidor` y símbolo apartado), **E-097** (varias versiones e idiomas de Inventor, P6), **E-098** (V3, lado del perfil en todas las familias), **E-101** (espesores de la brida sobre el borde real del corte), **E-102** (chaflán de la boca del agujero de las bridas leídas), **E-105** (con E-100: evidencias de estilo de los cortes, sin las series encajadas) y **E-107 a E-109** (rasgos de cara de V9).
- Hechos: **E-095** (instalador de un solo archivo), **E-096** (licencia firmada y prueba de 30 días, P5), **E-099** (evaluación de la protección del código, P8) y **E-104** (equilibrio de las chapas en V9).
- Negativo: **E-106** (rasgo de pasante o ciego, solo). Como parche sin validar: **E-103** (rebaje de centrado de las bridas, `experiments/pendiente/`).
- El control de E-094 es el instrumento desde ahora. La referencia del próximo A/B es `output/ab/e094c` (las bridas, `output/ab/e101`), con sus revisiones en `output/ab/rev/e094c_e094c` y `rev/e101_e101`.
- Las caras de referencia de V9 son las de E-109 (`output/caras`; las de antes de E-107, en `output/caras_v1`). No se mezclan extracciones distintas: tienen columnas distintas.
- `dist/producto` está recompilado con todo hasta E-119 (2026-10-25), y los cinco botones pasan `Probar-Producto.ps1` con la brida BRI-S-0001 y el soporte de eje con su tornillería y su mangón (`output\demo_soporte_e120\modelo\SOP-000 Soporte de eje.iam`). `dist/PlanosTFG-Instalador.exe` está rehecho (12,4 MB) y pasa la simulación. Para probarlo: abrir Inventor a mano (arrancado desde los scripts se colgaba) y pasar `cad\tools\Probar-Producto.ps1 -Pieza output\prueba_producto_e115\entrada\BRI-S-0001.ipt -Planos output\prueba_producto_e115\entrada -Salida <carpeta> -Conjunto "output\demo_soporte\modelo\SOP-000 Soporte de eje.iam"`.

1. Con lo que traigan los evaluadores: revisar sus planos con «Revisar carpeta», generar la hoja de validación y medir (§3, punto 7).
2. Tras la reunión con el tutor (A1): aplicar sus respuestas a V5, al modo chapa, al lado de las series con vista vecina (duda 20) y a la memoria.
3. Seguir el orden de §3: preparar la venta (P3, P4, P8 tras la decisión A16), la presentación con las cifras nuevas de datos propios y, si hace falta, las ranuras de los ejes en V9.
