# Instrucciones para las sesiones de trabajo del TFG

TFG del Grado en Ingeniería Informática (UPV): «IA para la automatización inteligente de planos de fabricación». Todo en español.

## Documentación viva (obligatorio, en cada sesión)

La documentación avanza **al mismo paso** que el proyecto. Un paso no está terminado hasta que:

1. **Bitácora:** tiene su entrada en `docs/memoria/bitacora.json`, con contexto, pasos, decisiones y su justificación, problemas y soluciones, pruebas y resultados, referencias y figuras en `docs/memoria/img/`, y se ha regenerado el Word:
   `powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_bitacora.ps1`
   Solo explicaciones técnicas de las decisiones, **nunca razonamiento interno del modelo**.
2. **Memoria:** el capítulo afectado de `docs/memoria/capitulos/*.md` está actualizado y se ha regenerado el Word:
   `powershell -ExecutionPolicy Bypass -File docs\memoria\generador\generar_memoria.ps1`
   Lo desconocido se marca `[PENDIENTE: …]`. No se inventan referencias, cifras ni datos del autor.
3. **Estado:** `docs/ESTADO_Y_TRABAJO_PENDIENTE.md` refleja resultados, tareas del autor y desarrollo pendiente.

## Restricciones del proyecto

- **Coste cero:** solo recursos gratuitos (licencia educativa de Inventor, software libre, Biblioteca UPV/AENORmás).
- **3DDescomposer:** se reutilizan **solo su código y las conclusiones de sus `.md`**. **Nunca** sus planos, modelos ni datos derivados (corpus de 227 planos, `referencia/`, la norma en PDF, `*.decisions.json`, calibraciones, políticas…). Tampoco sus valores calibrados sin revisarlos.
- Datos sintéticos separados de los humanos. El plano de `eje_001` lo acota **a mano el autor** (experimento R6).
- `autodesk_backup_code.txt`: no abrir.
- No borrar carpetas en masa: usar `--rehacer` para regenerar.
- Los ajustes del sistema (powercfg) los ejecuta el autor.

## Cómo se trabaja

- Cambios en el generador: pruebas (`dotnet run --project cad/tools/SyntheticGen.Tests`) y A/B con las mismas semillas y el mismo QA antes de adoptarlos.
- Arquitectura v1.0 y reglas: `docs/criterios_acotacion_sinteticos.md`. Validación: `docs/VALIDACION_TRES_NIVELES.md`.
