# Volumen IV — Implementación

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

El manual para programar. Mapea la estructura REAL de `src/`.

| Doc | Contenido | Estado |
|---|---|---|
| `01_ESTRUCTURA_PROYECTOS.md` | Solución `InventorDrawingAutomation.sln`: Core, Core.Tests (fuera de la .sln), Infrastructure, Inventor, App, Desktop | ✅ |
| `02_NAMESPACES.md` | `InventorDrawingAutomation.Core.{Drafting,Draftsman,DecisionMining,Knowledge,BehaviourQA,Calibration,Dimensioning,Quality,Semantics,Layout,Rules,Documentation,Optimization,Snapshot,Features,Geometry3D}` | ✅ |
| `03_INTERFACES.md` | Interfaces/contratos públicos de los motores | ◐ (extraer de `Core/`) |
| `04_DTO_MODELOS.md` | Todos los `record` (ver [Vol I 03_MODELO_DOMINIO](../vol1_arquitectura/03_MODELO_DOMINIO.md)) | ✅ |
| `05_JSON_PERSISTENCIA.md` | `*.decisions.json` (DraftingDecisionSet), `*.quality.json`, `*.adp-execution.json` — System.Text.Json invariante | ✅ |
| `06_ALGORITMOS.md` | Pseudocódigo + complejidad de mining/comparación (miner O(n·familias), comparador O(ejes)) | ◐ |
| `07_TESTING.md` | Suite sin framework externo (Program.Main llama a cada bloque). `Core.Tests` NO está en la .sln → correr con build propio, nunca `--no-build`. Bloques del Delineante Virtual: `DraftsmanModelTests`, `DraftingModelTests` | ✅ |
| `08_CLI.md` | Verbos: `--generate`, `--decisiones`, `--minar-decisiones`, `--comparar-decisiones`, `--similitud`, `--features`, `--referencias-crear`, `--patrones`, `--banco`, `--validacion`, `--metricas`, `--estrategia` | ✅ |
| `09_DEPLOYMENT.md` | Scripts: `Corridas-Pendientes.ps1`, `corrida_nocturna.ps1`, `Calibracion-Completa.ps1`, `CI.ps1`, hooks | ✅ |

## Notas de implementación reales
- **Capas**: Core puro (sin COM) ← Inventor ejecutor. Nunca filtrar COM al dominio.
- **Blindaje COM**: toda lectura que puede fallar va en try/catch → null (regla del proyecto).
- **Aditivo/peso 0**: métricas nuevas no puntúan hasta medir (D7).
- **BOM UTF-8 en los `.ps1`** (PS 5.1 lee sin BOM como ANSI y rompe acentos/guiones).
