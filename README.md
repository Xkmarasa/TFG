# IA para la automatización inteligente de planos de fabricación

**English version:** [README.en.md](README.en.md)

Proyecto de fin de grado de **Xavier Camarasa**. Es un único proyecto que sirve para mis dos universidades:

| Universidad | Titulación | Trabajo |
|---|---|---|
| **Universitat Politècnica de València (UPV)**, València (España) | Grado en Ingeniería Informática | Trabajo de Fin de Grado (TFG) |
| **Technological University of the Shannon (TUS)**, Irlanda | Software Design with AI and Cloud Computing | Final Year Project |

**Repositorio:** https://github.com/Xkmarasa/TFG (privado)

Sistema para Autodesk Inventor que **genera planos de fabricación acotados** de piezas mecánicas a partir del modelo 3D y **revisa planos existentes**. Justifica cada cota y cada aviso con la regla y la norma UNE-EN ISO que los respaldan, mide la calidad de cada plano y se adapta al **estilo de cada empresa**, aprendido de unos pocos planos suyos. Todo se ejecuta en local.

El proyecto tiene **dos partes separadas**:

| | Parte académica | Parte comercial |
|---|---|---|
| **Qué es** | Exploración, extracción de datos y toma de decisiones | El producto final |
| **Para qué** | Es lo que se evalúa en la UPV y en TUS | Es la aplicación industrial de los resultados |
| **Licencias** | Licencia educativa de Inventor, solo para investigar | Licencia comercial; solo código y datos propios o con licencia que permite el uso comercial |
| **Dónde** | [Parte académica](#parte-académica-exploración-extracción-de-datos-y-toma-de-decisiones) | [Parte comercial](#parte-comercial-el-producto-final) |

Las dos comparten el núcleo del sistema: el generador y la capa de intención de dibujo. La parte académica investiga y decide cómo debe acotarse cada pieza. El producto compila ese mismo núcleo solo con código propio y lo empaqueta para un cliente. Desde el 2026-10-25 el desarrollo se dedica sobre todo al producto, y cada paso se registra también en la parte académica (bitácora y memoria), presentado como aplicación industrial del trabajo.

## Estado y seguimiento

| Documento | Contenido |
|---|---|
| [docs/ESTADO_Y_TRABAJO_PENDIENTE.md](docs/ESTADO_Y_TRABAJO_PENDIENTE.md) | **Estado actual**, tareas del autor, desarrollo pendiente y **cómo continuar** (§6) |
| [docs/INFORME_ESTADO_2026-10-19.md](docs/INFORME_ESTADO_2026-10-19.md) (y `.docx`) | Informe del estado a 2026-10-19 por apartados: dónde está cada uno, qué se ha conseguido y qué falta |
| [docs/memoria/Bitacora_TFG.docx](docs/memoria/Bitacora_TFG.docx) | **Bitácora técnica**: cada paso, con sus decisiones, problemas y pruebas |
| [docs/DUDAS_TUTOR.md](docs/DUDAS_TUTOR.md) | Decisiones abiertas para el tutor |
| [docs/DOSIER_ANALISIS_EXTERNO.md](docs/DOSIER_ANALISIS_EXTERNO.md) | Resumen autocontenido del proyecto y del producto, para un análisis externo |

## Parte académica: exploración, extracción de datos y toma de decisiones

Es el trabajo que se evalúa en las dos universidades. Estudia cómo decide un delineante qué cotas y qué vistas lleva un plano, y si un programa puede tomar esas decisiones y justificarlas.

- **Exploración:** estado del arte, fuentes públicas de modelos y planos, y experimentos A/B con las mismas semillas para comparar cada cambio del generador (`experiments/`). Incluye los experimentos de aprendizaje automático (reconocimiento de elementos y decisión de cotas).
- **Extracción de datos:** lectura de los modelos 3D y de los planos con la API de Inventor (lectores de ejes, bridas, casquillos, placas, escuadras y chapas). Un dataset sintético propio de 240 piezas en cinco familias y un banco de referencia con su procedencia.
- **Toma de decisiones:** la intención de dibujo separa cada decisión en tres tipos (restricción de norma, heurística profesional y estilo de empresa). Cada regla queda en un catálogo con la norma que la respalda.
- **Validación en tres niveles:** normativa (las reglas frente a las normas), comparativa (frente a planos de referencia independientes) y humana (revisión ciega por profesionales).

| Carpeta | Contenido |
|---|---|
| `dataset/` | Dataset sintético propio y referencias externas (estas, fuera de git y solo para investigar) |
| `benchmark/` | Banco de referencia, resultados y medida de tiempos |
| `experiments/` | Informe de cada A/B y de cada evaluación; cambios pendientes de validar |
| `scripts/` | Órdenes de consola: lectura, validación, verificación, aprendizaje automático, familias… |
| `src/drawing_ai/validation/` | Validación del TFG (no entra en el producto) |
| `cad/tools/SyntheticGen` | Generador, lectores de piezas, revisor de planos, control de calidad y estilo (C#, Inventor) |
| `cad/src/Core`, `cad/src/Inventor` | Código reutilizado de 3DDescomposer: **solo** en la compilación de investigación |
| `docs/memoria/`, `docs/normativa/` | Memoria, bitácora, especificación de acotación y catálogo de reglas |

| Documento | Contenido |
|---|---|
| [docs/memoria/Memoria_TFG.docx](docs/memoria/Memoria_TFG.docx) | **Memoria del TFG** (borrador vivo, generado desde `docs/memoria/capitulos/*.md`) |
| [docs/estado_del_arte.md](docs/estado_del_arte.md), [docs/referencias.bib](docs/referencias.bib) | Estado del arte y bibliografía |
| [docs/DRAWING_INTENT.md](docs/DRAWING_INTENT.md), [docs/ARBOL_DECISION_ACOTACION.md](docs/ARBOL_DECISION_ACOTACION.md) | Intención de dibujo (restricción, heurística, estilo) y cómo decide el programa |
| [docs/criterios_acotacion_sinteticos.md](docs/criterios_acotacion_sinteticos.md) | Reglas de acotación y arquitectura del generador |
| [docs/normativa/](docs/normativa/) | Especificación de acotación de referencia (§N) y catálogo de reglas |
| [docs/VALIDACION_TRES_NIVELES.md](docs/VALIDACION_TRES_NIVELES.md) | Validación normativa, comparativa y humana |
| [docs/CONTACTO_EVALUADORES.md](docs/CONTACTO_EVALUADORES.md), [docs/PROTOCOLO_MEDIDA_TIEMPO.md](docs/PROTOCOLO_MEDIDA_TIEMPO.md) | Evaluación con profesionales y medida del tiempo ahorrado |
| [docs/PLANTILLA_FAMILIA.md](docs/PLANTILLA_FAMILIA.md) | Cómo dar de alta una familia de piezas |
| [dataset/synthetic/README.md](dataset/synthetic/README.md), [dataset/externo/README.md](dataset/externo/README.md) | Dataset sintético propio y referencias externas (solo investigación) |
| [benchmark/README.md](benchmark/README.md) | Banco de referencia de la validación |

## Parte comercial: el producto final

Es la aplicación industrial del trabajo: un **complemento de Inventor** que genera y revisa los planos de una familia de piezas del cliente, con su cajetín, sus normas y su estilo, y entrega con cada plano el informe que justifica cada cota.

**Cómo se separa de la parte académica:**

- El producto se compila con `cad/tools/Construir-Producto.ps1` (`dotnet build -p:Producto=true`). Esa compilación quita el código de 3DDescomposer y las herramientas de investigación, y **falla** si algo del producto vuelve a necesitarlos. Tampoco distribuye bibliotecas de Autodesk.
- El paquete Python del producto (`scripts/construir_paquete_python.py`) incluye solo el informe de justificación, el aprendizaje del estilo, el reconocimiento de elementos y el revisor de planos. Deja fuera la validación del TFG.
- Todo lo que sale fuera (demostraciones, material comercial, entregas) se rehace **desde cero con la licencia comercial** de Inventor, nunca con archivos hechos con la educativa.
- Para probar el producto y para las demostraciones solo se usan datos con una licencia que permite el uso comercial, anotada en su `fichas.json`. Los modelos del producto se entrenan solo con datos propios o de clientes con contrato.
- Precios, clientes y estrategia van solo en [docs/PLAN_COMERCIAL.md](docs/PLAN_COMERCIAL.md), nunca en la memoria.

| Carpeta | Contenido |
|---|---|
| `cad/tools/SyntheticGen.AddIn` | Complemento de Inventor que usa el cliente |
| `cad/tools/SyntheticGen.Intenciones` | Capa de intención, perfil de estilo y lectura de textos (C#, sin Inventor); la comparte con la parte académica |
| `cad/tools/Planos.Geometria` | Geometría de la hoja del producto (propia, sin Inventor) |
| `cad/tools/Licencias` | Licencias firmadas y periodo de prueba |
| `cad/tools/Construir-Producto.ps1`, `cad/tools/Instalar-Producto.ps1` | Compilación e instalación del producto |
| `dist/producto` | Paquete del producto (se genera; fuera de git) |

| Documento | Contenido |
|---|---|
| [docs/producto/GUIA_DE_USO.md](docs/producto/GUIA_DE_USO.md) | Guía de uso del producto para el cliente |
| [docs/producto/PROTECCION_CODIGO.md](docs/producto/PROTECCION_CODIGO.md) | Protección del código del producto |
| [docs/PLAN_COMERCIAL.md](docs/PLAN_COMERCIAL.md) | Tesis, capacidades V1–V11, fases y condiciones para vender el complemento |
| [docs/HERRAMIENTAS_COMERCIALES_2026.md](docs/HERRAMIENTAS_COMERCIALES_2026.md) | Competencia |
| [docs/AUDITORIA_PROPIEDAD.md](docs/AUDITORIA_PROPIEDAD.md) | Propiedad del código, los datos, los modelos y las dependencias |
| `Drawing Automation Pitch.pptx` | Presentación comercial |

## Uso de inteligencia artificial (Claude)

El proyecto se desarrolla con la ayuda de **Claude Code** (Anthropic) como asistente de programación, de experimentación y de documentación. **Su uso está permitido en este proyecto** y se declara aquí de forma abierta.

**Qué hace Claude:**

- escribe y prueba código: el C# del generador y del complemento, y el Python de los informes, el estilo y la validación;
- lanza los lotes con Inventor y los experimentos A/B, también sin supervisión (ver abajo);
- redacta la documentación (bitácora, memoria y estado) con las reglas de `CLAUDE.md`.

**Qué hace el autor:**

- decide el alcance, las prioridades y la orientación del proyecto. Sus decisiones están fechadas en `CLAUDE.md` y en la bitácora;
- hace las tareas que necesitan criterio o contacto con personas: reunirse con los tutores, acotar a mano los planos de referencia, contrastar las reglas con las normas UNE, y conseguir referencias y evaluadores (tareas A1–A16 en [docs/ESTADO_Y_TRABAJO_PENDIENTE.md](docs/ESTADO_Y_TRABAJO_PENDIENTE.md), §2).

**Cómo se controla:**

- `CLAUDE.md` contiene las instrucciones que sigue Claude en cada sesión y está en el repositorio para que se puedan consultar.
- Cada cambio del generador pasa las pruebas y un A/B con las mismas semillas antes de adoptarse.
- Cada paso queda registrado en la bitácora (`docs/memoria/bitacora.json`), con sus decisiones y pruebas.
- Lo que aún no se sabe se marca **[PENDIENTE: …]**. Nunca se inventan referencias, cifras ni datos del autor.

### Trabajo desatendido (nocturno o fuera de casa)

Para que Claude siga trabajando con Inventor mientras el portátil está cerrado o sin supervisión (comprobado el 2026-09-28):

1. **Tapa cerrada = "No hacer nada"**, enchufado y con batería. Lo ejecuta el usuario, porque es un ajuste del sistema:
   ```bash
   powercfg /setacvalueindex SCHEME_CURRENT SUB_BUTTONS LIDACTION 0
   ```
   ```bash
   powercfg /setdcvalueindex SCHEME_CURRENT SUB_BUTTONS LIDACTION 0
   ```
   ```bash
   powercfg /setactive SCHEME_CURRENT
   ```
2. **Suspensión por inactividad: "Nunca"** (ya configurado). Además, la sesión de Claude pide mantener el equipo despierto durante el trabajo.
3. **Comprobación:** `powercfg /qh SCHEME_CURRENT SUB_BUTTONS LIDACTION` debe mostrar `0x00000000` en corriente alterna y en corriente continua.
4. **Precauciones:**
   - Preferiblemente **enchufado y sobre una mesa**. La batería (≈36,6 Wh) da unas **1,5–2,5 h** con Inventor a plena carga.
   - **Nunca en una mochila cerrada** funcionando: riesgo de sobrecalentamiento.
   - Inventor debe quedar abierto; los lotes guardan cada pieza al terminarla y se pueden reanudar.
5. **Al terminar:** volver a poner "Suspender" al cerrar la tapa (enchufado y con batería; pedido por el autor el 2026-09-30):
   ```bash
   powercfg /setacvalueindex SCHEME_CURRENT SUB_BUTTONS LIDACTION 1
   ```
   ```bash
   powercfg /setdcvalueindex SCHEME_CURRENT SUB_BUTTONS LIDACTION 1
   ```
   ```bash
   powercfg /setactive SCHEME_CURRENT
   ```

## Estructura

```text
cad/
  tools/SyntheticGen            [núcleo] generador, lectores de piezas, revisor de planos, control, estilo (C#, Inventor)
  tools/SyntheticGen.Intenciones [núcleo] capa de intención, perfil de estilo, lectura de textos (C#, sin Inventor)
  tools/Planos.Geometria        [producto] geometría de la hoja del producto (propia, sin Inventor)
  tools/SyntheticGen.AddIn      [producto] complemento de Inventor
  tools/Licencias               [producto] licencias firmadas y periodo de prueba
  tools/SyntheticGen.Tests      pruebas de la capa de intención y de la geometría
  tools/Construir-Producto.ps1  [producto] compila el producto en dist/producto (sin código de 3DDescomposer)
  tools/Instalar-Producto.ps1   [producto] instala el complemento del producto (también va dentro de dist/producto)
  src/Core, src/Inventor        [académica] código reutilizado de 3DDescomposer: solo para la investigación del TFG
src/drawing_ai/                 Python: informes, estilo, revisión, reconocimiento de elementos (ml) [núcleo];
                                validación del TFG (validation) [académica];
                                asistente local que explica el informe (asistente) [producto, aún fuera del paquete]
scripts/                        órdenes de consola (informes, estilo, revisión, familia, validación, verificación…)
tests/                          pruebas de Python
dataset/                        [académica] dataset sintético propio; referencias externas (fuera de git, solo investigación)
benchmark/                      [académica] banco de referencia, resultados y tiempos
experiments/                    [académica] informes de cada A/B y evaluación; cambios pendientes de validar
docs/                           documentación, memoria y bitácora; docs/producto [producto]
dist/producto                   [producto] paquete del producto (se genera; fuera de git)
```

## ⚠️ Documentación viva: se actualiza AL MISMO PASO que el proyecto

**Regla del proyecto:** ningún paso se da por terminado hasta que su documentación está al día. Tras cada paso significativo (cambio de código, experimento, decisión, problema resuelto o resultado medido):

1. **Bitácora:** añadir o completar la entrada E-NNN en `docs/memoria/bitacora.json` (contexto, pasos, decisiones y su justificación, problemas y soluciones, pruebas y resultados, referencias, figuras) y regenerar `Bitacora_TFG.docx`.
2. **Memoria:** actualizar el capítulo correspondiente en `docs/memoria/capitulos/*.md` y regenerar `Memoria_TFG.docx`:
   - desarrollo → cap. 5;
   - resultados → cap. 6;
   - diseño → cap. 4;
   - decisiones de alcance → cap. 3;
   - conclusiones → cap. 7;
   - trabajos futuros → cap. 8;
   - fuentes → cap. 9.

   Lo que aún no se sabe se marca **[PENDIENTE: …]** (sale resaltado en rojo) y **nunca se inventa**.
3. **Estado:** actualizar `docs/ESTADO_Y_TRABAJO_PENDIENTE.md` (resultados, tareas del autor, desarrollo pendiente).
4. Si cambian reglas o arquitectura, actualizar además `docs/criterios_acotacion_sinteticos.md`. Precios, clientes y estrategia comercial van solo en `docs/PLAN_COMERCIAL.md`.
5. Si cambia algo de este README, actualizar también [README.en.md](README.en.md).

Órdenes para regenerar los dos documentos Word:

```bash
powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_bitacora.ps1
```

```bash
powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_memoria.ps1
```

## Restricciones

- Coste cero en la parte académica: licencia educativa de Inventor, software libre y recursos de la UPV y de TUS.
- La licencia educativa de Inventor solo sirve para investigar. Los datos de terceros (`dataset/externo`) sirven para investigar, y para probar el producto o hacer demostraciones solo los que tienen licencia que permite el uso comercial (dominio público, CC BY, CC BY-SA…), anotada en su `fichas.json`; nunca las muestras de Autodesk. Los modelos del producto se entrenan solo con datos propios o de clientes con contrato.
- No se usan planos ni datos de empresas sin autorización escrita; los planos de la empresa del proyecto previo y todo lo derivado de ellos están excluidos. Del proyecto previo (3DDescomposer) solo se reutilizó código, para la investigación; su procedencia está documentada.
