# Instrucciones para las sesiones de trabajo del TFG

TFG del Grado en Ingeniería Informática (UPV): «IA para la automatización inteligente de planos de fabricación». Todo en español.

## Objetivo doble: TFG y producto (prioridad: la venta)

El proyecto es un TFG y también la base de un producto que el autor quiere **vender** (decisión del 2026-10-07). El código de 3DDescomposer y la propiedad del TFG son del autor; el repositorio es privado. Desde ahora:

- **Prioridad:** ante dos tareas, va antes la que acerca a la venta. El TFG tiene que seguir siendo defendible, pero no se pulen métricas que no aporten a ninguno de los dos objetivos.
- **Plan y orden de trabajo:** `docs/PLAN_COMERCIAL.md` (fases, criterios para seguir adelante y prioridades del desarrollo). Competencia: `docs/HERRAMIENTAS_COMERCIALES_2026.md`.
- **Cada tarea nueva** se valora por su valor para el TFG y para la venta. Lo que solo sirve a uno de los dos se justifica o se aplaza.
- **Desarrollo para lo comercial, registrado en el TFG (decisión del autor del 2026-10-25):** desde ahora el desarrollo se dedica a la parte comercial (el producto, sus pruebas y sus demostraciones), pero cada paso se registra **también en el TFG**, igual que hasta ahora: entrada en la bitácora, capítulo de la memoria que corresponda (desarrollo, resultados, trabajos futuros), presentado como aplicación industrial del trabajo, y ESTADO. Lo comercial sin contenido técnico (precios, clientes, estrategia) sigue yendo solo a `docs/PLAN_COMERCIAL.md`.
- **Licencias:**
  - La licencia educativa de Inventor sirve para investigar el TFG y, mientras se desarrolla, para las pruebas internas. Todo lo que salga fuera (demostraciones, material comercial, entregas) se rehace **desde cero con la licencia comercial**, a partir de los originales y con los scripts, nunca abriendo y volviendo a guardar archivos hechos con la educativa: pueden quedar marcados como educativos y la marca pasa a lo que se combine con ellos (decisión del autor del 2026-10-25; lista en `docs/PLAN_COMERCIAL.md`, P1). Nunca se abren ni se guardan archivos de clientes con la licencia educativa.
  - Los datos de terceros (`dataset/externo`) sirven para investigar el TFG. Para probar el producto y para demostraciones comerciales solo valen los que tienen una licencia que permite el uso comercial (dominio público, CC0, CC BY, CC BY-SA, MIT), anotada en su `fichas.json` (`uso_comercial`), y cumpliendo sus condiciones: atribución y, con CC BY-SA, la misma licencia para lo que se derive de ellos. Decisión del autor del 2026-10-24.
  - Nunca entran en lo comercial las muestras de Autodesk (uso personal no comercial) ni los modelos de catálogos de proveedores (McMaster-Carr…), aunque vengan dentro de un conjunto abierto.
  - Los modelos de aprendizaje del producto se entrenan solo con datos propios (sintéticos) o de clientes con contrato.
- **Memoria y bitácora:** recogen lo que es del TFG, incluida la orientación a la aplicación industrial. Precios, clientes y estrategia comercial van en `docs/PLAN_COMERCIAL.md`, no en la memoria.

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
