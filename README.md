# IA para la automatización inteligente de planos de fabricación

**Trabajo de Fin de Grado (TFG)** · Grado en Ingeniería Informática
**Universitat Politècnica de València (UPV)** · València, España

**Repositorio:** https://github.com/Xkmarasa/TFG (privado)

Sistema para Autodesk Inventor que **genera planos de fabricación acotados** de piezas mecánicas a partir del modelo 3D y **revisa planos existentes**. Justifica cada cota y cada aviso con la regla y la norma UNE-EN ISO que los respaldan, mide la calidad de cada plano y se adapta al **estilo de cada empresa**, aprendido de unos pocos planos suyos. Todo se ejecuta en local.

Es un TFG y la base de un producto que el autor quiere vender: ante dos tareas, va antes la que acerca a la venta, sin dejar de ser un TFG defendible (`CLAUDE.md`, `docs/PLAN_COMERCIAL.md`). Desde el 2026-10-25 el desarrollo se dedica a la parte comercial, y cada paso se registra también en el TFG (bitácora y memoria).

## Documentación

| Documento | Contenido |
|---|---|
| [docs/ESTADO_Y_TRABAJO_PENDIENTE.md](docs/ESTADO_Y_TRABAJO_PENDIENTE.md) | **Estado actual**, tareas del autor, desarrollo pendiente y **cómo continuar** (§6) |
| [docs/INFORME_ESTADO_2026-10-19.md](docs/INFORME_ESTADO_2026-10-19.md) (y `.docx`) | Informe del estado a 2026-10-19 por apartados: dónde está cada uno, qué se ha conseguido y qué falta |
| [docs/DOSIER_ANALISIS_EXTERNO.md](docs/DOSIER_ANALISIS_EXTERNO.md) | Resumen autocontenido del proyecto y del producto, para un análisis externo |
| [docs/PLAN_COMERCIAL.md](docs/PLAN_COMERCIAL.md) | Tesis, capacidades V1–V11, fases, condiciones para vender el complemento |
| [docs/HERRAMIENTAS_COMERCIALES_2026.md](docs/HERRAMIENTAS_COMERCIALES_2026.md) | Competencia |
| [docs/AUDITORIA_PROPIEDAD.md](docs/AUDITORIA_PROPIEDAD.md) | Propiedad del código, datos, modelos y dependencias |
| [docs/memoria/Memoria_TFG.docx](docs/memoria/Memoria_TFG.docx) | **Memoria del TFG** (borrador vivo, generado desde `docs/memoria/capitulos/*.md`) |
| [docs/memoria/Bitacora_TFG.docx](docs/memoria/Bitacora_TFG.docx) | **Bitácora técnica** (cada paso con sus decisiones, problemas y pruebas), fuente de la memoria |
| [docs/criterios_acotacion_sinteticos.md](docs/criterios_acotacion_sinteticos.md) | Reglas de acotación y arquitectura del generador |
| [docs/DRAWING_INTENT.md](docs/DRAWING_INTENT.md), [docs/ARBOL_DECISION_ACOTACION.md](docs/ARBOL_DECISION_ACOTACION.md) | Intención de dibujo (restricción, heurística, estilo) y cómo decide el programa |
| [docs/normativa/](docs/normativa/) | Especificación de acotación de referencia (§N) y catálogo de reglas |
| [docs/VALIDACION_TRES_NIVELES.md](docs/VALIDACION_TRES_NIVELES.md) | Validación normativa, comparativa y humana |
| [docs/CONTACTO_EVALUADORES.md](docs/CONTACTO_EVALUADORES.md), [docs/PROTOCOLO_MEDIDA_TIEMPO.md](docs/PROTOCOLO_MEDIDA_TIEMPO.md) | Evaluación con profesionales y medida del tiempo ahorrado |
| [docs/producto/GUIA_DE_USO.md](docs/producto/GUIA_DE_USO.md) | Guía de uso del producto para el cliente |
| [docs/PLANTILLA_FAMILIA.md](docs/PLANTILLA_FAMILIA.md) | Cómo dar de alta una familia de piezas |
| [docs/DUDAS_TUTOR.md](docs/DUDAS_TUTOR.md) | Decisiones abiertas para el tutor |
| [docs/estado_del_arte.md](docs/estado_del_arte.md), [docs/referencias.bib](docs/referencias.bib) | Estado del arte y bibliografía |
| [dataset/synthetic/README.md](dataset/synthetic/README.md), [dataset/externo/README.md](dataset/externo/README.md) | Dataset sintético propio y referencias externas (solo investigación) |
| [benchmark/README.md](benchmark/README.md) | Banco de referencia de la validación |

## Estructura

```text
cad/
  tools/SyntheticGen            generador, lectores de piezas, revisor de planos, control, estilo (C#, Inventor)
  tools/SyntheticGen.Intenciones capa de intención, perfil de estilo, lectura de textos (C#, sin Inventor)
  tools/Planos.Geometria        geometría de la hoja del producto (propia, sin Inventor)
  tools/SyntheticGen.AddIn      complemento de Inventor (4 botones)
  tools/SyntheticGen.Tests      pruebas de la capa de intención y de la geometría
  tools/Construir-Producto.ps1  compila el producto en dist/producto (sin código de 3DDescomposer)
  tools/Instalar-Producto.ps1   instala el complemento del producto (también va dentro de dist/producto)
  src/Core, src/Inventor        código reutilizado de 3DDescomposer: solo para la investigación del TFG
src/drawing_ai/                 Python: informes, estilo, revisión, reconocimiento de elementos (ml), validación del TFG
scripts/                        órdenes de consola (informes, estilo, revisión, familia, validación, verificación…)
tests/                          pruebas de Python
dataset/                        dataset sintético propio; referencias externas (fuera de git, solo investigación)
benchmark/                      banco de referencia, resultados y tiempos
experiments/                    informes de cada A/B y evaluación; cambios pendientes de validar
docs/                           documentación, memoria y bitácora
dist/producto                   paquete del producto (se genera; fuera de git)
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

Órdenes para regenerar los dos documentos Word:

```bash
powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_bitacora.ps1
```

```bash
powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_memoria.ps1
```

## Trabajo desatendido (nocturno o fuera de casa)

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

## Restricciones

- Coste cero en el TFG: licencia educativa de Inventor, software libre y recursos de la UPV.
- La licencia educativa de Inventor solo sirve para investigar. Los datos de terceros (`dataset/externo`) sirven para investigar, y para probar el producto o hacer demostraciones solo los que tienen licencia que permite el uso comercial (dominio público, CC BY, CC BY-SA…), anotada en su `fichas.json`; nunca las muestras de Autodesk. Los modelos del producto se entrenan solo con datos propios o de clientes con contrato.
- No se usan planos ni datos de empresas sin autorización escrita; los planos de la empresa del proyecto previo y todo lo derivado de ellos están excluidos. Del proyecto previo (3DDescomposer) solo se reutilizó código, para la investigación; su procedencia está documentada.
