# IA para la automatización inteligente de planos de fabricación

**Trabajo de Fin de Grado (TFG)** · Grado en Ingeniería Informática
**Universitat Politècnica de València (UPV)** · València, España

**Repositorio:** https://github.com/Xkmarasa/TFG

Sistema de IA/ML que aprende patrones profesionales de selección de vistas, acotación y composición de planos de fabricación a partir de modelos 3D y planos existentes. Utiliza una representación independiente del software CAD y un primer adaptador para Autodesk Inventor.

## Documentación

| Documento | Contenido |
|---|---|
| [docs/INICIO_PROYECTO.md](docs/INICIO_PROYECTO.md) | Punto de entrada: restricciones, fuentes de datos, reutilización, equipo y primeros pasos |
| [docs/PLAN_ACCION_TFG_IA_PLANOS_FABRICACION.md](docs/PLAN_ACCION_TFG_IA_PLANOS_FABRICACION.md) | Plan de acción completo por fases |
| [docs/RECURSOS_Y_UBICACIONES_TFG_IA_PLANOS.md](docs/RECURSOS_Y_UBICACIONES_TFG_IA_PLANOS.md) | Recursos, fuentes y herramientas |
| [docs/memoria/Memoria_TFG.docx](docs/memoria/Memoria_TFG.docx) | **Memoria del TFG** (borrador vivo, generado desde `docs/memoria/capitulos/*.md`) |
| [docs/memoria/Bitacora_TFG.docx](docs/memoria/Bitacora_TFG.docx) | **Bitácora técnica** (pasos, decisiones, problemas, pruebas), fuente de la memoria |
| [docs/ESTADO_Y_TRABAJO_PENDIENTE.md](docs/ESTADO_Y_TRABAJO_PENDIENTE.md) | **Estado actual, tareas del autor y trabajo de desarrollo pendiente** |
| [docs/VALIDACION_TRES_NIVELES.md](docs/VALIDACION_TRES_NIVELES.md) | Validación normativa, comparativa (benchmark) y humana |
| [dataset/synthetic/README.md](dataset/synthetic/README.md) | Dataset sintético (240 piezas y planos) y su hoja de verificación |
| [docs/criterios_acotacion_sinteticos.md](docs/criterios_acotacion_sinteticos.md) | Reglas de acotación del generador sintético |
| [docs/normativa/](docs/normativa/) | Especificación de acotación y composición, y su análisis frente al generador |

## Estructura

```text
cad/
  tools/SyntheticGen        generador de piezas y planos, lectores, plano de piezas leídas (producto + investigación)
  tools/Planos.Geometria    geometría de la hoja del producto (propia, sin Inventor)
  tools/SyntheticGen.AddIn  complemento de Inventor (producto: tools/Construir-Producto.ps1)
  src/Core, src/Inventor    código reutilizado de 3DDescomposer: solo para la investigación del TFG (QA, optimizador y
                            huella reutilizados); el producto se compila sin él
src/drawing_ai/      Python — dataset, features, modelos de ML, inferencia
dataset/             raw / processed / metadata (no se versiona)
experiments/  models/  notebooks/  tests/  configs/  scripts/
reference_library/   normas, papers y ejemplos (solo con licencia compatible)
docs/                planificación, bitácora y memoria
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
   - fuentes → cap. 9.

   Lo que aún no se sabe se marca **[PENDIENTE: …]** (sale resaltado en rojo) y **nunca se inventa**.
3. **Estado:** actualizar `docs/ESTADO_Y_TRABAJO_PENDIENTE.md` (resultados, tareas del autor, desarrollo pendiente).
4. Si cambian reglas o arquitectura, actualizar además `docs/criterios_acotacion_sinteticos.md` y el análisis de `docs/normativa/`.

Órdenes para regenerar los dos documentos Word:

```bash
powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_bitacora.ps1
```

```bash
powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_memoria.ps1
```

## Bitácora

La bitácora se genera a partir de `docs/memoria/bitacora.json`. Para añadir un paso, se añade una entrada al JSON y se regenera:

```bash
powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_bitacora.ps1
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

- Coste cero: solo licencias educativas, software libre y recursos de la UPV.
- No se usan planos ni datos de empresas sin autorización escrita; los planos de la empresa del proyecto previo están excluidos.
