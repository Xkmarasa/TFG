# Estado del proyecto y trabajo pendiente

**Fecha:** 2026-10-06 · **Generador:** SyntheticGen 1.1 + perfil de estilo · **Bitácora:** hasta E-084 · **Última sesión:** 2026-10-09 · **Punto de reanudación:** §6

Documento de consulta rápida. Reúne:

- **qué se ha conseguido**, con cifras;
- **qué falta**, repartido entre el **autor** (tareas que solo él puede hacer) y el **desarrollo** (lo que sigue en el código);
- **dónde está cada cosa**.

Los detalles, decisiones y problemas de cada paso están en la bitácora (`docs/memoria/Bitacora_TFG.docx`).

---

## 1. Resultados obtenidos hasta ahora

### 1.1 Entorno y bases (E-001 a E-011)

- **Coste cero.** Se usan Inventor 2027 con licencia educativa, .NET 8, Python 3.11 con librerías libres, AENORmás de la UPV para las normas y los recursos de la universidad.
- **Reutilización de 3DDescomposer:** solo el código y las conclusiones de sus `.md`, **nunca sus planos ni sus datos** (E-004).
  - Se incorporó `cad/src`, que compila sin errores y pasa sus 87 bloques de prueba.
  - En este TFG se usan el lector de hojas, el extractor de métricas, el optimizador de colocación y el analizador de calidad.
- **Pieza propia eje_001:** modelada y documentada por API. Su plano está pendiente de acotar a mano (experimento R6).
- **Trabajo desatendido del portátil:** procedimiento documentado en el README.

### 1.2 Dataset sintético (E-012 a E-020)

- **240 piezas con plano acotado** (¼ ejes, ¼ bridas y discos, ½ placas y soportes): 50 ejes, 50 bridas, 20 casquillos, 80 placas y 40 escuadras.
  - Cada una con `.ipt`, `.idw`, `.pdf` y `pieza.json`.
  - 3.145 cotas registradas con su feature 3D (**enlace N1**), regla, norma, prioridad y posición.
- **Autovalidación:** 3.145 de 3.145 cotas miden lo que el modelo dice.
- **Completitud 3D→plano:** 2.909 intenciones derivadas del modelo, **0 sin cubrir** en los 240 planos. Detectó 11 placas incompletas, que se corrigieron.
- **Legibilidad (v0.9):** 0 solapes de texto y 0 cruces de líneas de cota según el QA propio.
- **Especificación de acotación** (documento del autor): analizada regla a regla en `docs/normativa/ANALISIS_REGLAS_VS_GENERADOR.md`. Acciones 0–4 hechas.

### 1.3 Acción 5: arquitectura intención → vista → colocación (E-021)

- Nueva capa **pura**, sin Inventor (`cad/tools/SyntheticGen.Intenciones`), con las **intenciones de las 5 familias**, el plan de vistas derivado de ellas, la asignación de vistas con alternativa o rechazo con motivo y el `Colocador` con la `NormaDibujo` configurable (acción 6).
- **17 pruebas** (`cad/tools/SyntheticGen.Tests`), entre ellas la **equivalencia con las 240 piezas v0.9**: las intenciones reproducen exactamente las cotas de v0.9.
- **Placas:** migradas por completo. **Ejes, bridas, casquillos y escuadras:** en la etapa 1 (el builder solo crea las cotas aceptadas); su colocación sigue en el builder.
- **Colocación global y QA reutilizados de 3DDescomposer** (`DimensionLayoutOptimizer`, `DrawingQualityAnalyzer`), con parámetros de la norma del TFG, contrato de fila en las series y regiones libres.
- **Resultados A/B:** ver §4.

### 1.4 Validación en tres niveles (E-022)

- La propuesta del autor queda **incorporada** en `docs/VALIDACION_TRES_NIVELES.md`:
  - **normativo:** ¿es correcto?;
  - **comparativo:** ¿se parece a lo que hace un delineante?;
  - **humano:** evaluación ciega.
- Cada pieza de la propuesta queda enlazada con el código ya existente y con lo que falta.
- **Fase V0 hecha:**
  - esqueleto `benchmark/`;
  - JSON Schema de `metadata.json` (niveles GOLD/SILVER/BRONZE) y de `links.json`;
  - validador de metadatos;
  - modo `--huella`, con el mismo extractor para planos generados y de referencia.
- **Prototipos V1 y V2:**
  - `scripts/validacion/scorecard.py` (validador A por dimensiones, sin nota única);
  - `scripts/validacion/comparar_decisiones.py` (recall y precision por intención, acuerdo de vista, representación, zona y serie).

---

## 2. Tareas del AUTOR (solo las puede hacer él)

Por orden de impacto en el TFG:

| # | Tarea | Por qué es importante | Cómo |
|---|---|---|---|
| A1 | **Reunión con el tutor** | Desbloquea las referencias GOLD, el alcance, el calendario y las decisiones de acotación abiertas | Llevar **`docs/DUDAS_TUTOR.docx`** (19 dudas por prioridad, con contexto y propuesta) y anotar las respuestas |
| A2 | **Pedir ejercicios de Expresión Gráfica u Oficina Técnica** (20–50, con IPT + IDW corregidos por el profesor) | Son las referencias **GOLD** del validador B | Con autorización escrita de los autores. Preguntar al profesor: «¿Cumple las convenciones que enseñáis como correctas?» |
| A3 | **Acotar a mano eje_001.idw** | Experimento R6 y primer caso de referencia (`EJE-R-001`, SILVER; GOLD si lo revisa un profesor) | `dataset/raw/propias/eje_001/eje_001.idw`. Crear `benchmark/references/ejes/EJE-R-001/metadata.json` |
| A4 | **Contrastar las reglas con las normas UNE** en AENORmás | Pasar las reglas R-* de «heurística» a «norma contrastada» | PoliBuscador → «Aenormás» (VPN fuera del campus). Anotar el apartado de cada regla en `docs/normativa/catalogo_reglas.json` (campos `apartado`, `contrastada` y `nota_contraste`) y regenerar los informes de justificación (E-045) |
| A5 | **Revisar una muestra de planos** con `dataset/synthetic/verificacion_planos.xlsx` (p. ej. 5 ejes, 5 bridas y 10 placas) | Primera *Human Correction Rate* | Marcar en la hoja lo que corregiría |
| A6 | ~~Descargar los Inventor Sample Files y leer su licencia~~ ✅ Leída el 2026-10-07: uso personal no comercial, sin modificar ni redistribuir (`autodesk/fichas.json`). ✅ Zip descargado a mano por el autor el 2026-10-07 (mismo MD5) y extraído encima; sus 37 `.idw` revisados en Inventor (E-037) | 10 planos de pieza útiles (placas, soportes de chapa, carcasas, placas de molde) | — |
| A6b | ~~Borrar de Descargas los 7 zips del NIST~~ ✅ Hecho por el autor el 2026-10-07 | — | — |
| A7 | **Buscar evaluadores** para la prueba ciega (2–3 profesores o compañeros) y, sobre todo, **un profesional que evalúe 10 planos reales** (próximo hito, §6) | Validador C; es la evidencia profesional que falta para el TFG y para la venta | Mensaje, qué llevar y qué medir en `docs/CONTACTO_EVALUADORES.md`. Basta una persona con experiencia |
| A8 | ~~Limpiar las carpetas `OldVersions` de `dataset/synthetic`~~ ✅ hecho el 2026-10-09 (E-073) | Ocupan cientos de MB | Borrarlas desde el Explorador (el generador no las necesita) |
| A9 | ~~Restaurar «Suspender» al cerrar la tapa~~ ✅ **Hecho y verificado el 2026-09-30** (0x00000001 enchufado y con batería) | — | Para volver a trabajar desatendido: README, «Trabajo desatendido», punto 1 |
| A10 | **Entrevistar a 10 oficinas técnicas o talleres** (orientación a la venta, E-044) | Comprobar si hay demanda antes de invertir más; da contexto real para el TFG | Preguntas en `docs/PLAN_COMERCIAL.md`, fase 0 |
| A11 | **Buscar una empresa para un piloto** (Inventor, familias repetitivas) | Validación con un caso real y primer cliente | Tras acordarlo con el tutor (duda 18); acuerdo de confidencialidad |
| A14 | **Confirmar por escrito la titularidad de 3DDescomposer** (que no se hizo por encargo ni dentro de un contrato con la empresa de sus planos) y revisar con un asesor `docs/AUDITORIA_PROPIEDAD.md` | Para vender, el producto tiene que ser 100 % del autor | Ver el plan de la auditoría (§6). Para demostraciones comerciales: licencia comercial de Inventor y piezas propias. Que el asesor revise también las condiciones para vender un complemento de Inventor (acuerdo de publicación de la tienda de Autodesk, condiciones de su API, uso de la marca) y la licencia de uso del producto: tareas P1 a P8 de `docs/PLAN_COMERCIAL.md` |
| A13 | ~~**Instalar y probar el complemento de Inventor (V7, E-057)**~~ ✅ instalado por el autor el 2026-10-08 y probado (E-066) | Primera demostración «botón → plano + informe» | `cad/tools/SyntheticGen.AddIn/LEEME.md`: compilar en Release y copiar el `.addin` a `%APPDATA%\Autodesk\Inventor 2027\Addins\`. Para demostraciones comerciales, usar piezas propias, nunca de `dataset/externo` |
| A15 | **Instalar el complemento del PRODUCTO** (E-069, E-076) y probar «Generar plano», «Revisar plano», «Revisar carpeta» y «Aprender estilo» (E-079) con piezas y planos propios | Es la versión que se vende: sin código de 3DDescomposer | Con Inventor cerrado: `powershell -ExecutionPolicy Bypass -File cad\tools\Construir-Producto.ps1` y después `powershell -ExecutionPolicy Bypass -File dist\producto\Instalar-Producto.ps1` (antes, si se quiere, con `-Simular`; E-083). Guía para el cliente: `dist\producto\GUIA_DE_USO.md`. Comprobar si carga sin `Autodesk.Inventor.Interop.dll` en la carpeta: renombrarla a `.dll.no` en `dist\producto`, abrir Inventor y probar un botón (tarea P2 del plan comercial: es de Autodesk y no se debe distribuir). Si alguna instalación falla porque Inventor «sigue abierto», puede quedar una instancia sin ventana de los lotes automáticos: cerrarla desde el Administrador de tareas. Para volver al de investigación: `Instalar-Producto.ps1 -Desinstalar` |
| A12 | **Medir tiempos (V1, E-048):** delinear a mano y revisar planos generados, al menos 5 piezas por familia y modo, en dos grupos cruzados | Primer dato de tiempo ahorrado para el TFG y para la venta | `docs/PROTOCOLO_MEDIDA_TIEMPO.md`; registros en `benchmark/tiempos/registros/`; resumen con `python scripts/validacion/tiempos.py` |

**Referencias externas (E-032):** piloto con 3 piezas de TraceParts, descargadas a mano por el autor (`dataset/externo/`). Leister 125.316: GOLD-A. HepcoMotion: SILVER-catálogo. ANR: solo 3D. **Leister (E-033):** 13 piezas en `dataset/externo/leister/`, 11 GOLD-A validadas. El fabricante no publica el STEP de 107.254 ni el PDF 2D de 179.537 (comprobado por el autor): 107.254 queda como solo plano y 179.537 se compara desde su DXF. **Comparación con las reglas (E-034/E-035):** 13 planos; las reglas reproducen el 70 % de lo que acota el delineante (87 % con formas equivalentes) y el delineante pone el 48 % de lo que acotarían las reglas. Colocación revisada (`experiments/referencias_externas/colocacion.md`): difieren la posición de los Ø, la orientación del texto, las cotas dentro de la vista y la isométrica. Faltan en las reglas: Ø de conos, entrecaras (SW), patrón cuadrado, rosca por designación; sobra en planos de cliente: espesor del ala y escalones pequeños. Informe en `experiments/referencias_externas/resultados.md`. Siguiente: decidir con el tutor qué se adopta (`docs/DUDAS_TUTOR.md`).

**Nuevas fuentes (E-036)** en `dataset/externo/`, cada una con su `fichas.json` y su `inventario.json`:

- **NIST MBE PMI** (`nist/`, dominio público): 11 piezas MBD-PMI, con STEP AP242 de cotas semánticas. Sus láminas son isométricas, no planos de vistas. Hay placas, bloques y carcasas, un soporte de chapa, una brida y un disco; unas están en mm y otras en pulgadas.
- **Precious Plastic** (`preciousplastic/`, CC BY-SA 4.0): **104 pares GOLD-A** en primer diedro, mm e ISO 2768. Incluyen ejes con entrecaras, roscas y chaveteros, bridas, separadores y placas.
- **Inventor Sample Files 2022** (`autodesk/`): 11 pares con `.idw`.
- **Model Mania** (`modelmania/`): 21 planos sin 3D, en tercer diedro y mm. Los útiles son soportes (2001, 2003, 2022-2024), bloques (2011, 2025) y discos (2014, 2017, 2021).

**Comparación con planos de taller (E-039):** 32 piezas de revolución de Precious Plastic (12 ejes y 20 discos), con `scripts/validacion/referencias_ejes.py` → `experiments/referencias_externas/ejes_pp.md`.

- Las reglas reproducen el **70 %** de lo que acota el delineante (**86 %** con formas equivalentes).
- El delineante acota igual el 66 % de las cotas distintas de las reglas (74 % por filas, frente al 48 % de Leister, que eran planos de cliente).
- Ejes: 63 % / 53 %; discos: 76 % / 78 %.
- Faltan en las reglas entrecaras (10) y chaveteros interiores (8).
- Diferencias de convención: chavetero por centros y t1 en lugar de d − t1; Ø de agujeros dados como radio (10).

**Placas (E-040):** 60 placas de Precious Plastic, con `scripts/validacion/referencias_placas.py` → `experiments/referencias_externas/placas_pp.md`.

- Las reglas R-P reproducen el **67 %** de lo que acota el delineante (78 % con formas equivalentes).
- El delineante acota solo el 30 % de las cotas de las reglas: 56 de las placas son de chapa o láser (ISO 2768-c). El plano no sitúa los taladros, que los define el DXF.
- Las 3 placas mecanizadas (ISO 2768-m) dan el 75 % y el 56 %.
- Dato de calidad de la fuente: 3 placas con «t=2» en el plano y 1,5 mm en el 3D.

**Placas mecanizadas de Autodesk (E-041):** 3 placas (la vertical y dos de molde), con las cotas leídas del `.idw` por la API, incluidas las tablas de taladros. Resultado agregado en `experiments/referencias_externas/placas_autodesk_resumen.md`; el detalle se queda en local.

- Coincide literalmente el 28 % de las cotas, y el 86 % con formas equivalentes.
- La diferencia es de referencia: el delineante sitúa los taladros desde el centro o con una tabla de taladros, y R-P2 desde una esquina.

**PMI del NIST (E-042):** lector de PMI semántica AP242 (`src/drawing_ai/validation/referencias_pmi.py`) y `scripts/validacion/referencias_nist.py` → `experiments/referencias_externas/nist_pmi.md`.

- 11 piezas: 145 cotas semánticas (102 de tamaño, 93 de ellas Ø; 41 de situación; 2 angulares), 221 tolerancias geométricas (94 de posición), 122 ± y 78 datums.
- El 98 % de las cotas comparables mide un elemento reconocible de la geometría (139 de 142).
- Solo 3 piezas encajan en las familias del generador: la placa FTC-09 (coincide el 64 %), el disco FTC-11 (3 de 6) y la brida CTC-05 (en pulgadas, sin comparar).
- Cuidado con las unidades: en CTC-03, FTC-06 y FTC-09 hay cotas en pulgadas dentro de un modelo en mm.

**Colocación (E-043):** bloque `colocacion` en la huella (vista por anclajes y lado del texto) y `scripts/validacion/colocacion_huella.py` → `experiments/referencias_externas/colocacion_huella.md`.

- Sintéticos (240 planos): arriba 32 %, abajo 16 %, derecha 19 %, dentro del rectángulo de la vista 16 %.
- Autodesk (11 planos de pieza): abajo 22 %, derecha 29 %, arriba 9 %; el 64 % con isométrica y 7 vistas de detalle.
- Las cotas por vista son parecidas: 5,0 frente a 5,4.
- **Fallo del validador encontrado:** SnapshotReader atribuye la cota a la vista por el origen del texto. Por eso `texto_a_vista_*` del QA vale 0 en 239/240 planos y el ADN espacial de la huella no cuenta casi ninguna cota. Pendiente corregirlo, con A/B del QA.

**Revisión en Inventor (E-037):** se automatizó con `scripts/inventor/referencias_externas.ps1`, que tiene dos modos:

- **inspeccionar:** abrió sin guardar los 128 modelos, sin errores;
- **separar:** exportó del conjunto `Extruder.STEP` las 20 piezas del Extrusion Pro que tienen plano, y sus pares pasaron de 6 a 26.

La caja de Inventor frente a las cotas del plano (`scripts/validacion/pares_inventor.py` → `experiments/referencias_externas/inventor/pares.md`) da:

- 76 piezas que coinciden (con la caja ajustada a las facetas, E-038; el husillo ya coincide);
- 26 a revisar, casi todas engranajes, cuchillas, mallas y chapas;
- 14 sin plano en PDF.

Las fichas del NIST y de Model Mania ya no tienen ningún [verificar].

El inventario se obtiene con `scripts/validacion/inventario_externo.py` (resumen en `experiments/referencias_externas/inventario.md`).

**Para futuras búsquedas**, `dataset/externo/README.md` («Qué buscar») recoge:

- los formatos necesarios;
- las señales de calidad;
- las licencias aceptables;
- lo que falta por familia: escuadras y bloques mecanizados con plano de taller.

Pendiente:

- ~~abrir los candidatos en Inventor y completar los [verificar]~~ ✅ E-037;
- ~~separar las piezas de `Extruder.STEP`~~ ✅ E-037;
- ~~descargar a mano el zip de Autodesk y revisar sus `.idw`~~ ✅ E-037;
- revisar el husillo del Extrusion Pro (790 mm en el plano y 792,3 mm en el 3D);
- ~~**validador B:** cotas por coordenadas y todas las hojas en la huella~~ ✅ E-038: el 40 % de las cotas de Autodesk eran por coordenadas; la huella cuenta ahora todas. Queda comprobar los conjuntos de línea base y cadena cuando un plano los use;
- ~~un lector de PMI (AP242 o las anotaciones 3D de los `.ipt` del NIST)~~ ✅ E-042 (AP242). Queda la brida CTC-05, en pulgadas;
- ~~extender el extractor de cotas a los planos de Precious Plastic y comparar las reglas con ellos~~ ✅ E-039 (32 ejes y discos);
- ~~extender el lector de geometría a placas~~ ✅ E-040 (60 placas de Precious Plastic);
- ~~comparar las placas mecanizadas de Autodesk con sus `.idw`~~ ✅ E-041;
- modelar 3-5 soportes y bloques de Model Mania.

## 3. Trabajo de DESARROLLO pendiente (por orden)

**Orden desde el 2026-10-07 (E-044).** La prioridad es la venta y el TFG tiene que seguir siendo defendible. Detalle y criterios en `docs/PLAN_COMERCIAL.md`.

1. **V2 + D3:** informe de justificación por plano (regla, apartado UNE, nivel A/B/C y nota de calidad). ✅ E-045: el informe (`scripts/informes/informe_justificacion.py`, HTML y JSON) y el catálogo de 38 reglas con su norma (`docs/normativa/catalogo_reglas.json`). **Falta** el apartado de cada regla, que llega con la tarea A4 del autor, y un informe por categorías para cada versión.
2. **V3 + D1:** perfil de estilo como configuración; el lado, las filas y las anclas del `Colocador` salen de él.
   - ✅ E-046: `PerfilEstilo` (`--perfil`, `cad/perfiles/`). A/B con el perfil por defecto: 240 de 240 iguales.
   - ✅ E-047: las filas de las cinco familias salen del perfil; los ejes, también con el lado y la fila del `Colocador`. A/B: 160 de 160 iguales.
   - ✅ E-077: la isométrica (esquina, escala relativa y sombreado), aprendida de los planos y comprobada por el revisor.
   - **Falta:** el lado en bridas, casquillos y escuadras, que hoy fija su composición, y las tablas, que todavía no forman parte del perfil.
3. **V1:** medida del tiempo ahorrado y de las correcciones por plano. ✅ E-048: protocolo, plantilla y cálculo (`docs/PROTOCOLO_MEDIDA_TIEMPO.md`). **Falta** medir (A12 y A7).
4. **V5:** reglas para piezas reales (Ø de conos, entrecaras, rosca por designación, chavetero interior); cierra las referencias externas.
5. **V6:** aprender el perfil de estilo desde planos de referencia (el aprendizaje automático del TFG), con confianza por decisión (V11). ✅ E-050: `src/drawing_ai/estilo/aprender.py`. Con perfiles conocidos, los recupera exactamente; con 10 placas basta. ✅ E-065: la confianza vale (alta acierta el 99,9 %, baja el 75 %). **Falta:** planos humanos de varios autores.
6. **V9:** reconocer elementos en piezas no generadas, entrenando con datos sintéticos propios.
   - ◐ E-053: clasificador de caras con F1 de 1,00 por piezas, que generaliza poco a familias no vistas.
   - E-054: piezas aleatorias (familia + elementos de otras). La mejora aparente era una fuga.
   - ✅ E-055: piezas genéricas (`--piezas-genericas`). Entrenado solo con ellas, el modelo reconoce los elementos de las cinco familias con un F1 medio de 0,86, frente a 0,71 (F1 sobre las clases de cada familia).
   - ✅ E-058 (V11): confianza calibrada con piezas genéricas (ECE 0,054 → 0,032). Con umbral 0,8 se revisa el 21 % de las caras, el resto acierta el 99,5 % y el 95 % de los errores va a revisión.
   - ◐ E-063: en piezas reales sencillas, con etiquetas de la lectura con reglas, exactitud 0,72–0,75 y F1 0,90–0,94.
   - ✅ E-064: con chapas en las genéricas, exactitud en piezas reales de 0,94–0,955.
   - **Falta:** etiquetar a mano piezas complejas; equilibrar las formas de partida (las chapas empeoran algo las familias sintéticas); los casos que fallan en sintéticas (ranuras estrechas, radios interiores a lo largo de una arista).
7. **V4:** plantilla de familia y lectura de las piezas del cliente.
   - ◐ E-051 y E-052: lectura geométrica de ejes y casquillos y plano desde un .ipt o un STEP.
   - ✅ E-056: placas (`--plano-placa`). Exacta en las sintéticas (A/B 80 de 80 iguales), pero ninguna de las 25 placas reales encaja en la familia: tienen contornos y taladros a medida.
   - ✅ E-057: detección de la familia (`--detectar`, `--plano-auto`) con la comprobación del volumen.
   - ✅ E-059: bridas (`--plano-brida`), exactas en las 50 sintéticas; 2 bridas reales salen «ok».
   - ✅ E-076: plantilla de familia (`docs/PLANTILLA_FAMILIA.md`) y esqueleto (`scripts/familia/nueva_familia.py`). Falta medir el tiempo con la familia de un piloto.
   - **Falta:**
     - ◐ placa general (E-060) y tabla de taladros (E-061) hechas. Falta el contorno con pestañas de las placas de chapa;
     - chaflanes interiores y agujeros escalonados en bridas y casquillos, y escuadras de chapa plegada (las extruidas, ✅ E-062);
     - agujeros interiores en los ejes y entrecaras (V5);
     - las roscas de un STEP.
8. **V7:** complemento mínimo de Inventor para las demostraciones. ✅ E-057 y E-066: instalado y probado. «Generar plano» hace el plano de una pieza propia en 5 s, con su informe. **Falta:** probarlo con usuarios.

**Aplazados:**
- casos sueltos de colocación (D2 y D6) y la corrección de `SnapshotReader` (E-043), salvo que sirvan a V2/D3 o V5;
- nuevas fuentes de referencias externas.

**Reorientados:**
- D7, el aprendizaje automático, pasa a V6 y V9;
- D8, las familias nuevas, pasa a V4 (la familia del cliente o del piloto).

**Tabla anterior** (se mantiene como referencia):


| # | Tarea | Depende de | Esfuerzo |
|---|---|---|---|
| D1 | **Etapa 2 de la migración:** colocación de ejes, bridas, casquillos y escuadras en el `Colocador` (anclas, lado, fila), como en las placas | — | Medio-alto |
| D2 | ✅ Texto de Ø y radios horizontal; R-G3 completa (centros circulares y directrices); composición por escala; ancho de la cajera. ✅ Líneas y etiquetas de corte (E-031). **Queda:** notas atravesadas por auxiliares ancladas; Ø h6 frente a la cota del chavetero | — | Bajo |
| D2b | ✅ Ø concéntricos de las bridas en el corte (cruces de 50 a 0) | — | — |
| D3 | **Validador A completo (V1):** reglas R-* con apartado UNE, informe por categorías para cada versión en `benchmark/results/` | A4 | Medio |
| D4 | **Comparador B (V2) sobre referencias reales:** leer `links.json`, emparejar por feature y comparar la huella (`DocumentComparator`, `LayoutComparator`). `SnapshotReader` ya lee las cotas por coordenadas y `--huella` todas las hojas (E-038) | A2/A3 (A6 ✅) | Medio |
| D5 | Protocolo ciego (V4): generador de pares anónimos, hoja de evaluación, α de Krippendorff | D4, A7 | Medio |
| D6 | ✅ Situación Z de escuadras: no es redundante (falso positivo documentado). **Queda:** ángulo del patrón de bridas como cota angular; situación Z repetida en escuadras; separación < 2 mm (CAS-S-0020, PLA-S-0075) | — | Bajo |
| D7 | Fases de ML del plan (necesidad, tipo, vista, prioridad de cota) con el dataset sintético + las referencias | D3, D4 | Alto |
| D8 | Mejoras del generador: escalas mayores recolocando vistas; notas de taladro asociativas en español; nuevas familias (carcasas o bloques) | — | Medio |

## 4. Resultados (definitivos, 2026-10-06)

**A/B de calidad de planos.** Mismas semillas; v0.9 re-medida con el QA final, que incluye la R-G3 completa con notas, símbolos, centros circulares, líneas de corte y sus etiquetas.

| Familia | Planos | v0.9 | v1.0 | Mejor / igual / peor |
|---|---|---|---|---|
| Placas | 80 | 88,4 | 99,5 | 52 / 28 / 0 |
| Ejes | 50 | 90,9 | 99,3 | 47 / 3 / 0 |
| Bridas | 50 | 90,1 | 99,9 | 50 / 0 / 0 |
| Casquillos | 20 | 95,7 | 100,0 | 14 / 6 / 0 |
| Escuadras | 40 | 99,2 | 99,2 | 0 / 40 / 0 |
| **Total** | **240** | **91,7** | **99,5** | **163 / 77 / 0** |

- **Planos con incidencias:**
  - números sobre líneas u otros elementos (R-G3): de 110 a 5;
  - texto sobre geometría: de 102 a 0;
  - cruces de líneas de cota: de 130 a 28.
- **Composición:** 18 placas pasan de 1:2 a 1:1.
- **Planos con violación dura restante:** 5 (BRI-S-0011, EJE-S-0034, PLA-S-0050, -0059 y -0068). En 4 de ellos, una línea auxiliar anclada pasa sobre una nota o una etiqueta.

**Primeros modelos (Fase 6, `experiments/ml_v0/`).** Validación cruzada agrupada por pieza; reaprenden las reglas del generador.

- Necesidad de cota: F1 1,0 con el árbol y 0,992 con XGBoost, frente a 0,979 de la regla.
- Tipo de cota: 0,995.
- Vista: 0,945.
- Importancia: 0,996.
- Lado de colocación (estilo): 0,897, con F1 macro 0,709.

**Evaluación ciega (V4):** kit preparado en `output/evaluacion_ciega_v09_v10` (12 casos).

**Estado del arte:** primera iteración en `docs/estado_del_arte.md` y `docs/referencias.bib`.

## 6. PUNTO DE REANUDACIÓN (cierre del 2026-10-09, noche)

**Cómo continuar en la próxima sesión** (todo lo anterior está subido; bitácora hasta E-084):

**Próximo hito de evidencia (2026-10-14):** 10 planos o piezas reales evaluados por un profesional. Toda la evidencia actual es técnica (datos sintéticos y defectos inyectados); falta la profesional y la de tiempo ahorrado. Cómo conseguirla sin presupuesto: `docs/CONTACTO_EVALUADORES.md`. Resumen del proyecto para un análisis externo: `docs/DOSIER_ANALISIS_EXTERNO.md`.

1. **E-085, segunda pasada de la reparación** (`experiments/pendiente/LEEME.md`): aplicar el parche y hacer el A/B completo en modo producto, con las mismas semillas, de las 280 piezas. Corrige el solape del Ø20 H7 con el Ø180 en 2 de 8 bridas (88 → 98 en las dos). Se paró a mitad del A/B; no está en el código.
2. **E-086, hoja de validación del revisor con planos reales** (mismo LEEME): terminar el script de consola y las pruebas del borrador. Es la herramienta para medir el revisor en el piloto (A10, A11).
3. **Preparar la venta** (`docs/PLAN_COMERCIAL.md`, «Vender un complemento de Inventor»): con el resultado de A15, quitar la DLL de Autodesk del paquete (P2) y, si el complemento la necesita para la consola, cargarla de la instalación de Inventor; nombre comercial (P3); instalador con Python incluido (P4).
4. Después, por valor para la venta: el lado de las series en bridas, casquillos y escuadras (V3); los cruces que quedan en los ejes (Ø del corte frente a la serie de longitudes); V5 y el modo chapa, en cuanto el tutor responda a las dudas 4, 5 y 19.
5. Antes de lanzar lotes largos, reiniciar Inventor: hoy, con el mismo Inventor abierto todo el día, la revisión de los 37 planos de Autodesk tardó unas 2 h (40 min en E-074).
6. Al editar código desde la consola, cuidado con las barras invertidas: un `\b` acabó como byte de retroceso en una expresión regular (E-078). Usar las herramientas de edición y comprobar los bytes de control con Python.

**Actualización del 2026-10-09 (E-084):**

- **Índice de la revisión de una carpeta** con resumen: planos por nota, problemas de cada tipo y en cuántos planos aparecen, y los planos ordenados de más a menos grave (`index.html` y `resumen.json`).

**Actualización del 2026-10-09 (E-083):**

- **Paquete del producto trasladable**, con el instalador (`-Simular` para comprobar sin cambiar nada) y una **guía de uso para el cliente** (`docs/producto/GUIA_DE_USO.md`, copiada en `dist/producto`). El instalador encuentra Python 3.10+ (también el de la Microsoft Store); comprobado en simulación y con el informe del paquete ejecutado con ese Python.

**Actualización del 2026-10-09 (E-082):**

- **Revisor: textos de las cotas por coordenadas** (fuera del borde útil, sobre una vista, nota, tabla o cajetín, o solapados con otro texto de cota). Comprobado con un solape provocado en una copia de un plano de Autodesk (solo investigación).
- **Referencias:** autores de Drawing2CAD, Text2CAD y Ortho2CAD verificados en arXiv (capítulo 9 y `referencias.bib`).

**Actualización del 2026-10-09 (E-081):**

- **Tablas como obstáculo** (las del generador y las de taladros de Inventor), en la colocación, el control y el revisor. A/B con las mismas semillas en 40 placas generales (32 con tabla): 40 iguales (la tabla del generador ya quedaba libre). Con un texto movido encima de la tabla, el control nuevo da 90 con el error y el anterior daba 100.

**Actualización del 2026-10-09 (E-080):**

- **Revisor con planos de otras empresas:** lee las tablas de taladros de Inventor, las cotas por coordenadas y los planos en pulgadas (también fracciones, «1/8»). En los 11 planos de pieza de Autodesk: hojas tomadas como «sin cotas» 2 → 0, cilindros sin cota 71 → 51; en los 60 planos propios, nada cambia. Legibilidad de las tablas ✅ E-081 y de las cotas por coordenadas ✅ E-082.

**Actualización del 2026-10-09 (E-079):**

- **Complemento:** «Revisar carpeta» (todos los planos de una carpeta, con índice) y «Aprender estilo» (perfil de 5–20 planos de la empresa, con su confianza; si se acepta, queda configurado). Compila; la prueba en Inventor la hace el autor al instalar el producto (A15).

**Actualización del 2026-10-09 (E-078):**

- **Revisor (V8): escala y cajetín.** Señala la escala indicada (nota o cajetín) que no tiene ninguna vista principal (error grave) y, con perfil, los campos del cajetín que la empresa rellena siempre y están vacíos (nota «Completar el cajetín»). El perfil aprende esos campos de sus planos, sin los de aprobación.
- **Evaluación con 8 tipos de defecto:** 344 de 353 detectados (97 %); escala equivocada 60/60 y campo vacío 60/60; 0 falsas alarmas en 60 planos limpios (`experiments/revision/evaluacion_v8_e078.md`).

**Actualización del 2026-10-09 (E-077):**

- **Isométrica en el perfil de estilo (V3):** `"Isometrica": { "Esquina", "EscalaRelativa", "Sombreada" }` en el perfil (ejemplo: `cad/perfiles/ejemplo_isometrica.json`). Se añade al final en el hueco libre más cercano a la esquina pedida, sin mover ninguna cota. A/B de 40 planos: puesta en 40 de 40, cotas idénticas y el mismo control (`experiments/perfil_estilo/AB_isometrica.md`).
- **Se aprende de los planos (V6)** con `--estilo` y `aprender_perfil.py`, y el revisor (V8) señala su falta o su esquina distinta. En los planos de pieza de Autodesk (local), 7 de 11 la llevan.

**Actualización del 2026-10-09 (E-076):**

- **Alta de una familia nueva (V4):** procedimiento en `docs/PLANTILLA_FAMILIA.md` y esqueleto con `python scripts/familia/nueva_familia.py <clave> <Clase> "<Nombre>" <COD> <carpeta>` (crea solo archivos nuevos, que compilan). Falta la primera medida del tiempo con una familia real (piloto).
- **Instalador del producto:** `powershell -ExecutionPolicy Bypass -File cad\tools\Instalar-Producto.ps1` (con Inventor cerrado; `-Desinstalar` vuelve al anterior). Lo ejecuta el autor (A15).

**Actualización del 2026-10-09 (E-075):**

- **Informe del revisor con el esquema de la hoja:** cada problema marcado y numerado sobre un esquema SVG del plano (rojo: errores; morado: cotas que faltan; naranja: avisos).
- **Presentación comercial actualizada (versión 12):** diapositiva del revisor con sus cifras sobre planos propios.

**Actualización del 2026-10-09 (E-074):**

- **Revisor (V8) con cada cota unida al cilindro que mide:** detecta los Ø que faltan aunque otro elemento tenga el mismo valor, y las cotas que sobran (dos cotas sobre el mismo cilindro o la misma circunferencia de centros). Detecta 224 de 233 defectos inyectados (96 %); en 60 planos limpios, 0 falsas alarmas de cotas que faltan, 0 de cotas repetidas y 0 desviaciones de estilo.
- Sonda: `SyntheticGen --asociar <plano.idw>`.

**Actualización del 2026-10-09 (E-072, E-073):**

- **Revisor automático de planos (V8):** `SyntheticGen --revisar <planos> <salida>` y `python scripts/revision/informe_revision.py <salida> [--perfil <perfil.json>]`; botón «Revisar plano» en el complemento. Detecta 160 de 185 defectos inyectados (86 %), con 0 falsas alarmas en 60 planos limpios (`experiments/revision/evaluacion_v8.md`).
- **Circunferencias en los obstáculos (E-072):** el lector de vistas las perdía (también el reutilizado). Corregido: control medio de los 280 planos 97,2 → 98,9; planos con textos sobre una vista 47 → 1.
- **A8 hecha:** borradas las 711 carpetas `OldVersions` de `dataset/synthetic`, `output` y `benchmark` (1,1 GB).
- **Duda 19 para el tutor:** si el revisor entra en el TFG.

**Actualización del 2026-10-09 (E-071):**

- **Paquete completo del producto:** `powershell -ExecutionPolicy Bypass -File cad\tools\Construir-Producto.ps1` → `dist\producto` con el complemento (sin `cad/src`), la parte Python (`python\`, comprobada al montarla) y la configuración y el manifiesto apuntando a ellos.
- **Nuevo comando del producto:** `python scripts/estilo/aprender_perfil.py <evidencias de --estilo> <perfil.json>` (V6), que escribe también la confianza de cada parámetro.
- **Pendiente (autor):** instalar el complemento del producto (A15, con `Instalar-Producto.ps1` desde E-076).

**Actualización del 2026-10-09 (E-070):**

- **Depuración del repositorio:** eliminado todo lo de 3DDescomposer que no se usaba (`cad/src/App`, `Infrastructure`, `Core.Tests`, la solución antigua, 154 archivos de `Core`/`Inventor`, sus herramientas de `cad/tools` y `docs/legacy_3ddescomposer`; 361 archivos, unas 70.000 líneas). Quedan 90 archivos, solo para la investigación. Salidas temporales borradas de `output/` (pruebas de humo, comprobaciones y tandas intermedias, 146 MB).
- Compila (investigación y producto) y pasan las pruebas (C# 33/33, Python 51). Comprobado en Inventor: el QA reutilizado mide igual en 20 planos de v1.0 y la huella sale idéntica en 10 placas.

**Actualización del 2026-10-09 (E-069):**

- **El producto ya no usa código de 3DDescomposer.** Geometría de la hoja propia (`Planos.Geometria`, `LectorHoja`), control de calidad propio (`Control`, comando `--control`) y extractor de estilo propio (`EstiloPlano`, comando `--estilo`). El optimizador y el QA reutilizados quedan en `Investigacion.cs`, solo para la investigación.
- **Compilación del producto:** `powershell -ExecutionPolicy Bypass -File cad\tools\Construir-Producto.ps1` → `dist\producto`, sin ninguna biblioteca de 3DDescomposer. El complemento activa el modo producto (`--producto` en la consola).
- **Comprobado:** 280/280 planos idénticos con la geometría propia; el control propio coincide con el QA reutilizado (16/16 con errores, 264/264 sin ellos); estilo y perfil aprendido idénticos. Con el control propio: v1.0 96,0 → producto 99,0, 0 peor.
- **Pendiente (autor):** instalar el complemento desde `dist\producto` (con Inventor cerrado) y comprobar si carga sin `Autodesk.Inventor.Interop.dll` en la carpeta (es de Autodesk; Inventor tiene la suya). Paquete Python del producto aparte (paso 6 de la auditoría).

**Actualización del 2026-10-09 (E-068):**

- **Colocación solo con código propio:** esquina teórica en las placas con radio, resolución de cruces en el `Medidor` y reparación más robusta. El complemento usa ya `SinOptimizador`. **Falta:** recompilarlo con Inventor cerrado (`dotnet build cad/tools/SyntheticGen.AddIn -c Release`).
- **Lector de la forma de las cotas corregido** (`DrawingLayoutHelpers.TryGetDimensionShape`): anclajes desde las auxiliares dibujadas. El antiguo veía un cruce inexistente en el corte de los ejes y no veía las auxiliares de las cotas a una arista.
- **A/B con el mismo QA** (280 planos, `experiments/perfil_estilo/AB_colocacion_propia.md`): QA medio de v1.0 vuelto a medir 97,2; propio 99,3 (109 mejor, 171 igual y 0 peor). Planos con cruces de 112 a 25.
- **Ojo con las cifras antiguas:** las puntuaciones de QA publicadas hasta E-067 se midieron con el lector antiguo. Para comparar con ellas, volver a medir con `--reqa` sobre una copia.

**Actualización del 2026-10-08 (E-067):**

- **Propiedad del producto:** inventario y plan en `docs/AUDITORIA_PROPIEDAD.md`. Parte del código reutilizado de 3DDescomposer que usa el producto lleva criterios medidos en planos de la empresa. Tarea del autor: A14.
- **A/B sin el optimizador reutilizado (`--sin-optimizador`):** bridas, casquillos y escuadras iguales; ejes de 99,3 a 98,8 y placas de 99,5 a 97,8, por cruces. **Siguiente técnico:** resolución de cruces propia, para quitar el optimizador del producto.

**Actualización del 2026-10-08 (E-066):**

- **Complemento de Inventor (V7) instalado y probado:** EJE-S-0001 en 5 s, «ok», 21 de 21 cotas comprobadas y QA 100.
  - Se renombraron las bibliotecas reutilizadas (`InventorDrawingAutomation.Inventor/Core`): «Inventor.dll» chocaba con Inventor.exe.
  - Prueba automática sin diálogos: ejecutar `TFG.GenerarPlano` con SilentOperation y leer `Documentos\Planos TFG\_ultimo_resultado.json`.

**Actualización del 2026-10-08 (E-065):**

- **V11 en el estilo:** los niveles de confianza del perfil aprendido aciertan el 75,0 % (baja), el 96,2 % (media) y el 99,9 % (alta). Revisando los de confianza baja se cazan unos 9 de cada 10 errores.

**Actualización del 2026-10-08 (E-064):**

- **Chapas en las piezas genéricas (`--chapas-genericas`):** en piezas reales, la exactitud sube de 0,72 a 0,94 (0,955 con las familias), el ECE baja de 0,117 a 0,043 y, con umbral 0,8, solo hay que revisar el 14 % de las caras. A cambio, la generalización a las familias sintéticas baja de 0,86 a 0,82.

**Actualización del 2026-10-08 (E-063):**

- **V9 en piezas reales (E-063):** etiquetas de la lectura con reglas (`--etiquetar-lectura`), validadas en 3.503 de 3.503 caras sintéticas.
  - En 202 caras de 23 piezas reales: exactitud 0,72–0,75 y F1 0,90–0,94.
  - Los errores se concentran en una chapa de contorno poligonal. Falta añadir chapas finas a las piezas genéricas.
- **Presentación comercial:** actualizada (versión 10, solo con resultados sobre datos propios): cinco familias leídas, reconocimiento y confianza.

**Actualización del 2026-10-08 (E-062):**

- **V4, escuadras (E-062):** `--leer-escuadra`, `--plano-escuadra` y la escuadra en `--detectar`. 40 de 40 exactas y A/B del plano 40 de 40 iguales. Las cinco familias tienen lector, y la detección acierta las 240 sintéticas.
- **Piezas reales de Precious Plastic reconocidas por completo:** 20 de 119 (10 placas, 7 casquillos, 2 varillas y 1 brida).

**Actualización del 2026-10-08 (E-061):**

- **Tabla de taladros (R-P8):** con más de 3 coordenadas por serie, marcas A1…An y tabla (marca, X, Y, taladro) medida en la vista.
  - A/B en las 40 placas generales: de 82,0 a 99,3 (32 mejores, 8 iguales, 0 peores).
  - Rejilla: 80 de 80 iguales.
  - Placas reales: de 81,3 a 96,7.
- **Entallas:** el lector de placas ya no toma las entallas semicirculares del canto por taladros.
- **Inventor:** `Inv.Liberar` cierra los documentos ocultos sin referencias al conectar y tras cada pieza (llegó a haber 226 cargados y se colgó). Ya no hace falta reiniciarlo entre lotes.
- **Siguiente:** contorno con pestañas de las placas de chapa (o el «modo chapa», duda del tutor) y V5.

**Actualización del 2026-10-08 (E-060):**

- **V4, placa general (E-060):** la placa admite taladros en cualquier posición (`--lote placa-general`; el lector la usa si no hay rejilla).
  - A/B de la rejilla: 80 de 80 iguales.
  - 40 placas generales «ok»; lectura correcta de todos los taladros y planos desde la lectura iguales. Calidad: 97,8 con 3 coordenadas por eje o menos, y 48,5 con 8 o más (cruces de la acotación en paralelo).
  - 25 de 25 placas reales con plano (1 «ok» y 24 «incompletas» por el contorno).
- **Siguiente:** tabla de taladros (o cotas por coordenadas) cuando hay muchas coordenadas, y mejor colocación de las notas de taladros.

**Actualización del 2026-10-08 (E-059):**

- **V4, bridas (E-059):** `--leer-brida`, `--plano-brida` y la brida en `--detectar`.
  - 50 de 50 bridas sintéticas leídas exactamente, y A/B del plano 50 de 50 iguales.
  - Detección correcta en las 240 sintéticas: las bridas, como bridas; las escuadras, sin familia.
  - Reales: la brida del motor (Precious Plastic) y la de salida (Leister) salen «ok». Las 3 del cilindro tienen un chaflán interior que la familia no cubre y salen «incompletas».
  - 11 de las 119 piezas reales de Precious Plastic se reconocen ya por completo.

**Actualización del 2026-10-08 (E-054 a E-057):**

- **V9:**
  - Las piezas aleatorias de E-054 no generalizan: su mejora era una fuga.
  - Las piezas genéricas de E-055 (400 piezas, 8.625 caras; `--piezas-genericas`, `--imagenes-piezas`) sí: un modelo que no ha visto ninguna familia da un F1 medio de 0,86 en las cinco, frente a 0,71.
  - Resultados en `experiments/ml_v9/`.
- **Corte de los generadores aleatorios:** un intento fallido borraba el boceto y bloqueaba la otra dirección. Corregido en E-055.
- **V4, placas (E-056):**
  - 66 de 80 placas sintéticas leídas exactamente; las otras 14 solo difieren en la broca de la rosca, según la tabla de Inventor;
  - A/B del plano: 80 de 80 iguales;
  - ninguna de las 25 placas reales de Precious Plastic encaja en la familia.
- **V4/V7, detección y complemento (E-057):**
  - detección correcta en 240 de 240 piezas sintéticas: las escuadras quedan sin familia y las bridas se leen como casquillos con valona;
  - en 119 piezas reales, 10 se reconocen por completo, y sus 10 planos automáticos salen «ok» (QA 96–100);
  - el complemento compila; instalarlo es la tarea A13.
- **V11 (E-058):** confianza del reconocimiento calibrada; con umbral 0,8 se revisa el 21 % de las caras y el 95 % de los errores va a revisión.
- **Siguiente:** la «placa general» (V4) y V5.

**Actualización del 2026-10-08 (E-046 a E-048):**

- **V3:** el perfil de estilo (`--perfil <archivo.json>`, perfiles en `cad/perfiles/`) reproduce exactamente la v1.0 por defecto (A/B: 240 de 240 iguales).
- **D1:** las filas de todas las familias salen del perfil (A/B: 160 de 160 iguales).
- **Perfil de ejemplo:** el de prueba mantiene la calidad. El eje EJE-S-0004 quedaba con un texto sobre una línea; la reparación en dos fases (E-049) lo arregla.
- **Reparación en dos fases (E-049):** A/B con el perfil por defecto de 1 mejor, 239 iguales y 0 peores. Quedan 4 planos con textos sobre líneas, todos de notas cruzadas por auxiliares ancladas (D2).
- **V1:** el protocolo de medida del tiempo está listo; medir es la tarea A12.
- **V4/V9, lectura de piezas (E-051, E-052):** `SyntheticGen --plano-eje|--plano-casquillo <pieza.ipt|stp> <carpeta>` lee un eje o un casquillo ajeno y hace su plano. Resultados:
  - leídos exactamente 50 de 50 ejes y 20 de 20 casquillos sintéticos;
  - de 12 piezas reales de Precious Plastic: 4 planos sin elementos sin reconocer, 7 «incompletos» y 1 error;
  - el informe marca las cotas previstas que faltan.
- **V6 (E-050):** aprendizaje del perfil de estilo desde las huellas. Recupera exactamente los tres perfiles conocidos; con placas, 10 planos bastan. Informes en `experiments/estilo/`.

**Actualización del 2026-10-07 (E-044 y E-045, orientación a la venta):**

- **E-044:** el orden de trabajo de §3 sale de `docs/PLAN_COMERCIAL.md`.
- **E-045 (V2 + D3):** hecho el informe de justificación por plano, con el catálogo de reglas.
  - `python scripts/informes/informe_justificacion.py` escribe los 240 informes en `output/informes` (con un índice): 235 planos sin incidencias graves y 5 a revisar (los de R-G3).
  - Ejemplos en `experiments/informe_justificacion/`.
  - Pruebas: Python 31/31.
- **Siguiente:** V3 + D1, el perfil de estilo como configuración. Las decisiones de nivel C que cuenta el informe son las que debe fijar ese perfil.
- **Autor:**
  - A4: anotar los apartados en el catálogo;
  - A10: entrevistas.

**Actualización del 2026-10-07 (E-036 a E-043, referencias externas):**

- Seis fuentes en `dataset/externo`, con fichas, inventario y guía de búsqueda.
- Comparadores de las reglas con referencias humanas:
  - ejes y discos de Precious Plastic (E-039);
  - placas de Precious Plastic (E-040) y de Autodesk (E-041);
  - PMI del NIST (E-042).
- Colocación (vista y lado) medida con la huella (E-043).
- Pruebas: Python 26/26 y C# 21/21.
- El autor subió E-037 a E-040 (commit 69c1e78); E-041 a E-043 van en el commit siguiente.
- Siguiente en referencias:
  - corregir la atribución de vista en SnapshotReader (E-043) y repetir el A/B del QA;
  - escuadras y bloques con plano;
  - las reglas que faltan (entrecaras, chavetero interior, Ø de conos y rosca por designación), pendientes de las dudas 4 y 5 del tutor.

**No hay nada en ejecución.** El dataset tiene 240 piezas, todas con SyntheticGen 1.0, con estos cambios:

- composición de la hoja elegida por escala;
- Ø de las bridas en el corte;
- R-G3 completa.

Están regenerados la hoja de verificación, las estadísticas, la completitud y el scorecard. Pasan 21/21 pruebas C# y 6/6 de Python. La documentación llega hasta E-031.

**Repositorio:** los commits de esta sesión están solo en local. El autor hace el `git push` desde su terminal.

**Hecho sin el autor en esta sesión** (E-027 a E-031):

- R-G3 completa;
- composición de la hoja;
- R-B2b en bridas;
- falso positivo de duplicados en escuadras;
- ancho de la cajera;
- estado del arte;
- primeros modelos de aprendizaje automático;
- kit de evaluación ciega.

**Para continuar (desarrollo), desde el 2026-10-07:** el orden del §3 (V2 + D3 → V3 + D1 → V1 → V5 → V6 → V9 → V4 → V7), fijado en `docs/PLAN_COMERCIAL.md` y `CLAUDE.md`.

Quedan aplazados:
- la recolocación de notas atravesadas por auxiliares ancladas;
- el cruce del Ø h6 con el chavetero;
- las familias nuevas sin demanda.

La bibliografía se mantiene lo justo para la memoria.

**Lo que solo puede hacer el autor:**

- pasar el kit de evaluación ciega a 2–3 evaluadores;
- reunión con el tutor y referencias GOLD;
- acotar a mano eje_001;
- contrastar las reglas con las normas UNE;
- entrevistar a 10 oficinas técnicas y buscar una empresa para un piloto (A10 y A11);
- `git push`.

**Reglas:**

- Reiniciar Inventor antes de lotes largos y lanzarlos por familias.
- La tapa está en "No hacer nada".
- GitHub: solo el repositorio TFG.

## 5. Dónde está cada cosa

| Qué | Dónde |
|---|---|
| Plan del TFG | `docs/PLAN_ACCION_TFG_IA_PLANOS_FABRICACION.md` |
| Bitácora (Word) | `docs/memoria/Bitacora_TFG.docx` (fuente: `bitacora.json`; regenerar con `powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_bitacora.ps1`) |
| Criterios de acotación y arquitectura v1.0 | `docs/criterios_acotacion_sinteticos.md` |
| Referencias externas (pares 3D ↔ plano) y guía de qué buscar | `dataset/externo/README.md`, `dataset/externo/*/fichas.json`; inventario: `scripts/validacion/inventario_externo.py` |
| Especificación y análisis regla a regla | `docs/normativa/` |
| Validación en tres niveles | `docs/VALIDACION_TRES_NIVELES.md`, `benchmark/` |
| Generador | `cad/tools/SyntheticGen` (Inventor), `cad/tools/SyntheticGen.Intenciones` (puro), `cad/tools/SyntheticGen.Tests` |
| Dataset sintético | `dataset/synthetic/` (README, ESTADISTICAS, COMPLETITUD, hoja de verificación) |
| Scripts | `scripts/verificacion/` (hoja, estadísticas, completitud, A/B), `scripts/validacion/` (benchmark, scorecard, decisiones) |

**Órdenes habituales** (desde la raíz del proyecto, con Inventor abierto para las de SyntheticGen):

| Tarea | Orden |
|---|---|
| Probar la capa de intención | `dotnet run --project cad/tools/SyntheticGen.Tests` |
| Generar un lote | `cad\tools\SyntheticGen\bin\Debug\net8.0-windows\SyntheticGen.exe --lote placa 1 80 dataset\synthetic --rehacer` (con `--v09` usa el generador anterior) |
| QA propio | `SyntheticGen.exe --qa dataset\synthetic dataset\synthetic\qa_metricas.csv` |
| Huella de planos | `SyntheticGen.exe --huella <carpeta>` |
| Completitud | `.venv\Scripts\python scripts\verificacion\completitud.py` |
| Scorecard | `.venv\Scripts\python scripts\validacion\scorecard.py dataset\synthetic v1.0` |
| Comparación por decisiones | `.venv\Scripts\python scripts\validacion\comparar_decisiones.py <ref> <gen> <salida.md>` |
| Validar el benchmark | `.venv\Scripts\python scripts\validacion\validar_benchmark.py` |
