# Document Strategy Engine + consumo I2

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: III · Estado: ✅ decide / ◐ aplica gated · Código real: `Core/VirtualDrafter/DocumentStrategyEngine.cs`, `PolicyConsumption.cs`

## 1. Objetivo
Que la generación DECIDA la estrategia documental de un componente (si lleva isométrica, cuántas
vistas) desde el criterio APRENDIDO del delineante (las políticas), en vez de desde el perfil fijo.
Es el primer paso de «la generación consume el conocimiento» (I2/E2).

## 2. Responsabilidades
- `DocumentStrategyEngine`: decidir iso/nº-vistas desde las políticas de documento de la familia.
- `PolicyConsumptionGate.EffectiveViews`: aplicar la decisión de iso al perfil, SOLO con el consumo activo.
- **NO** decide cotas/layout; NO cambia nada con el consumo OFF (default).

## 3. Entradas
`PolicyRepository` (de `politicas.json`) + `family` (de la ruta del `.iam`, `FamilyFromPath`).

## 4. Salidas
`DocumentDecision(IncludeIsometric?, RecommendedViewCount?, Notes)`. Y, al aplicar, un
`ProfileViewsConfig` con `IncludeIsometric` sobrescrito.

## 5. Arquitectura
Core puro (`DocumentStrategyEngine`) + gate estático (`PolicyConsumptionGate`). El único punto de
APLICACIÓN es `DrawingLayoutHelpers` (Inventor): `ViewIntentPlanner.FilterAllowed(planned,
PolicyConsumptionGate.EffectiveViews(profile.Views))` — con el consumo OFF devuelve el perfil tal cual.

## 6. Modelo de datos
`DocumentDecision` (iso?/vistas?/notas). Consume `Policy` de dominio `Document`
(`uso-isometrica`, `numero-vistas`) por `Familia=X`.

## 7. Algoritmo
1. `Resolve(Document, "uso-isometrica", "Familia=X")` → iso (Decision «iso=si/no»).
2. `Resolve(Document, "numero-vistas", "Familia=X")` → nº vistas (Decision «vistas=N»).
3. `EffectiveViews`: si `EnableConsumption` y hay iso para la familia, `profile.Views with { IncludeIsometric = iso }`; si no, el perfil sin tocar.

## 8. Pseudocódigo
`DocumentDecision Decide(PolicyRepository, family)` · `ProfileViewsConfig EffectiveViews(ProfileViewsConfig)`
· `string FamilyFromPath(assemblyPath)`.

## 9. Diagramas
```mermaid
flowchart TD
  POL[politicas.json] --> DSE[DocumentStrategyEngine.Decide]
  DSE --> DEC[DocumentDecision iso/vistas]
  DEC --> GATE{EnableConsumption?}
  GATE -- OFF --> PROF[perfil tal cual = salida idéntica]
  GATE -- ON --> OVR[Views con IncludeIsometric override] --> VIP[ViewIntentPlanner]
```

## 10. Interfaces
`DocumentStrategyEngine.Decide/FamilyFromPath` · `PolicyConsumptionGate.EffectiveViews/EnableConsumption/Family`.

## 11. Ejemplos
Política «Estructuras: iso=no (100 %)» + `--con-delineante` sobre un proyecto de Estructuras →
la generación NO añade isométrica (con el consumo OFF, la añade como siempre).

## 12. Integración
CLI: **`--con-delineante`** (con `--generate`) activa el consumo y fija la familia de la ruta del
`.iam`. `--minar-decisiones` deja `politicas.json` en la raíz. `corrida_nocturna.ps1 -ConDelineante`
añade una 3ª pasada que mide el efecto en el Behaviour Score vs la pasada calibrada.

## 13. Casos límite
Sin política de iso para la familia, o familia vacía → `EffectiveViews` devuelve el perfil sin tocar.
Consumo OFF → salida IDÉNTICA (garantizado por test).

## 14. Errores
Puro/blindado. La carga de `politicas.json` es try/catch → sin políticas, no recomienda nada.

## 15. Métricas
El efecto se mide con el Behaviour Score (Document Similarity): la 3ª pasada `-ConDelineante` da el
DELTA vs la calibrada. **Aviso**: la política de iso depende de la detección de iso (V6/E7), hoy
imprecisa — el nº de vistas es más fiable.

## 16. Roadmap
- **Activar en producción** (`EnableConsumption=true` por defecto): decisión de CORRIDA tras ver el
  DELTA positivo y el `--banco` sin regresión.
- Aplicar también `RecommendedViewCount` y las decisiones de ACOTADO (categorías) — más puntos de
  aplicación, cada uno gated.
- Iso fiable = V6/E7 (detección precisa de iso/secciones por COM).

## 17. Referencias
`PLAN_ACCION_...md` Fase 8 · `EVOLUCION_IDES_REMANENTE.md` §5 · PENDIENTES §E1/E2 · HISTORIAL §87ª-decies.
