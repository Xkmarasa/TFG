# Estado del proyecto y trabajo pendiente

**Fecha:** 2026-10-05 · **Generador:** SyntheticGen 1.0 · **Bitácora:** hasta E-025 · **Última sesión:** 2026-10-05 · **Punto de reanudación:** §6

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
| A1 | **Reunión con el tutor** | Desbloquea las referencias GOLD, el alcance y el calendario | Llevar: este documento, `VALIDACION_TRES_NIVELES.md` §6 (fuentes) y la petición concreta de §A2 |
| A2 | **Pedir ejercicios de Expresión Gráfica u Oficina Técnica** (20–50, con IPT + IDW corregidos por el profesor) | Son las referencias **GOLD** del validador B | Con autorización escrita de los autores. Preguntar al profesor: «¿Cumple las convenciones que enseñáis como correctas?» |
| A3 | **Acotar a mano eje_001.idw** | Experimento R6 y primer caso de referencia (`EJE-R-001`, SILVER; GOLD si lo revisa un profesor) | `dataset/raw/propias/eje_001/eje_001.idw`. Crear `benchmark/references/ejes/EJE-R-001/metadata.json` |
| A4 | **Contrastar las reglas con las normas UNE** en AENORmás | Pasar las reglas R-* de «heurística» a «norma contrastada» | PoliBuscador → «Aenormás» (VPN fuera del campus). Anotar el apartado en `benchmark/standards/referencias.md` |
| A5 | **Revisar una muestra de planos** con `dataset/synthetic/verificacion_planos.xlsx` (p. ej. 5 ejes, 5 bridas y 10 placas) | Primera *Human Correction Rate* | Marcar en la hoja lo que corregiría |
| A6 | **Descargar los Inventor Sample Files** y leer su licencia | Referencias SILVER con modelo y plano nativos | Página de soporte de Autodesk «Inventor Sample Files» |
| A7 | **Buscar evaluadores** para la prueba ciega (2–3 profesores o compañeros) | Validador C | Cuando haya 10–15 pares de planos |
| A8 | Limpiar las carpetas `OldVersions` de `dataset/synthetic` | Ocupan cientos de MB | Borrarlas desde el Explorador (el generador no las necesita) |
| A9 | ~~Restaurar «Suspender» al cerrar la tapa~~ ✅ **Hecho y verificado el 2026-09-30** (0x00000001 enchufado y con batería) | — | Para volver a trabajar desatendido: README, «Trabajo desatendido», punto 1 |

## 3. Trabajo de DESARROLLO pendiente (por orden)

| # | Tarea | Depende de | Esfuerzo |
|---|---|---|---|
| D1 | **Etapa 2 de la migración:** colocación de ejes, bridas, casquillos y escuadras en el `Colocador` (anclas, lado, fila), como en las placas | — | Medio-alto |
| D2 | **Calibrar la caja orientada del texto de los Ø** (PLA-S-0001: el inicio del texto toca el agujero y el QA da 100) y resolver los 16 planos con violación dura restante (placas pequeñas a 1:2 con agujero H7: escala o composición de hoja) | — | Medio |
| D2b | Ø concéntricos de las bridas: acotarlos en el corte y no en la vista circular (se cruzan en el centro en 50/50 planos) | — | Bajo-medio |
| D2c | Medir también texto y directriz de las NOTAS sobre líneas (R-G3 completa) | — | Bajo |
| D3 | **Validador A completo (V1):** reglas R-* con apartado UNE, informe por categorías para cada versión en `benchmark/results/` | A4 | Medio |
| D4 | **Comparador B (V2) sobre referencias reales:** leer `links.json`, emparejar por feature y comparar la huella (`DocumentComparator`, `LayoutComparator`) | A2/A3/A6 | Medio |
| D5 | Protocolo ciego (V4): generador de pares anónimos, hoja de evaluación, α de Krippendorff | D4, A7 | Medio |
| D6 | Menores del análisis: ángulo del patrón de bridas como cota angular; situación Z repetida en escuadras; separación < 2 mm (CAS-S-0020, PLA-S-0075) | — | Bajo |
| D7 | Fases de ML del plan (necesidad, tipo, vista, prioridad de cota) con el dataset sintético + las referencias | D3, D4 | Alto |
| D8 | Mejoras del generador: escalas mayores recolocando vistas; notas de taladro asociativas en español; nuevas familias (carcasas o bloques) | — | Medio |

## 4. Resultados A/B de la acción 5 (definitivos, 2026-10-01)

Mismas semillas; los planos v0.9 se re-midieron con el QA final (`--reqa`), así que las dos versiones se miden con las mismas reglas, incluida R-G3 («ningún número sobre líneas ni otros elementos»).

| Familia | Planos | v0.9 | v1.0 | Mejor / igual / peor |
|---|---|---|---|---|
| Placas | 80 | 92,0 | 99,3 | 52 / 27 / 1 |
| Ejes | 50 | 94,8 | 99,2 | 38 / 12 / 0 |
| Bridas | 50 | 91,7 | 96,1 | 33 / 17 / 0 |
| Casquillos | 20 | 96,0 | 100,0 | 14 / 6 / 0 |
| Escuadras | 40 | 97,0 | 97,0 | 0 / 40 / 0 |
| **Total** | **240** | **93,7** | **98,3** | **137 / 102 / 1** |

| Planos con algún caso de… | v0.9 | v1.0 |
|---|---|---|
| Número sobre líneas (R-G3) | 77 | 8 |
| Texto sobre geometría | 95 | 4 |
| Cruce de líneas de cota | 130 | 67 (50 son las bridas, por un problema estructural: D2b) |
| Medida repetida en dos vistas | 41 | 41 (40 son las escuadras, por la cota Z duplicada: D6) |

- **Colocación:** 228 cotas movidas, 7 movimientos deshechos por la guardia, 73 reparadas y 16 planos con violación dura restante.
- **Comprobaciones del dataset:** completitud 240/240, autovalidación 3.145/3.145 y 20/20 pruebas.
- **Detalle:** `output/AB_v09_v10.md`, `benchmark/results/v1.0/` y `output/decisiones_v09_v10.md`.

⚠️ **Cifras optimistas en los Ø:** la caja orientada del texto de los Ø todavía subestima su longitud. En PLA-S-0001 el texto toca el agujero y el QA da 100 (D2).

## 6. PUNTO DE REANUDACIÓN (cierre del 2026-10-05)

**No hay nada en ejecución.** El dataset está completo y homogéneo:

- 240 piezas con **SyntheticGen 1.0**;
- intenciones con los campos del `DrawingIntent` formal.

| Qué | Estado |
|---|---|
| Código v1.0 (capa de intención, `Medidor` con R-G3, guardia, reparación, `--reqa`, `--intenciones`, `--huella`) | ✅ Compilado; 20/20 pruebas |
| `dataset/synthetic` (240) | ✅ v1.0 definitiva |
| `output/ab_v09` (240) | ✅ Referencia v0.9, re-medida con el QA final |
| Completitud, estadísticas, scorecard y comparación por decisiones | ✅ Regenerados |
| `verificacion_planos.xlsx` y `qa_metricas.csv` | ⏸️ **Sin regenerar**: siguen en v0.9. La hoja necesita `--force` tras comprobar que no tiene correcciones del autor; `qa_metricas.csv` se regenera con `--qa` (unos 12 min con Inventor) |
| Documentación | ✅ Bitácora E-021 a E-025; memoria (capítulos 4–7); criterios (R-G3); `ARBOL_DECISION_ACOTACION.md`; `DRAWING_INTENT.md`; este documento |

**Para continuar, por orden:**

1. D2: calibrar la caja orientada del texto de los Ø. Comprobarlo **mirando** PLA-S-0001, -0035, -0074 y -0077, no solo con la puntuación. Después, `--rehacer` de placas y A/B.
2. D2b (Ø de bridas en el corte) y D6 (Z duplicada en escuadras).
3. D1 (etapa 2 de la migración).
4. Tareas del autor de §2, que siguen siendo las que más desbloquean: tutor, referencias GOLD y eje_001 a mano.

**Reglas de la sesión:**

- Antes de lanzar un lote, comprobar que Inventor está abierto y en estado Ready, y que el autor no va a cerrar la tapa: la suspensión al cerrarla está activa.
- Repositorio del proyecto: https://github.com/Xkmarasa/TFG. El 2026-10-05 se configuró como `origin` con `git init` local; **todavía no hay ningún commit ni push**. El primero debe confirmarlo el autor: unos 1.544 ficheros y 109 MB, incluido el dataset sintético. En ese chat, el acceso a GitHub quedó restringido a ese repositorio. Configurado `credential.useHttpPath=true` en el repositorio local, para que la credencial se guarde solo para `github.com/Xkmarasa/TFG`. **Pendiente del autor:** crear un *fine-grained token* limitado a TFG (Contents: Read and write, con caducidad) e introducirlo él mismo en el Administrador de credenciales de Git en el primer push.

## 5. Dónde está cada cosa

| Qué | Dónde |
|---|---|
| Plan del TFG | `docs/PLAN_ACCION_TFG_IA_PLANOS_FABRICACION.md` |
| Bitácora (Word) | `docs/memoria/Bitacora_TFG.docx` (fuente: `bitacora.json`; regenerar con `powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_bitacora.ps1`) |
| Criterios de acotación y arquitectura v1.0 | `docs/criterios_acotacion_sinteticos.md` |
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
