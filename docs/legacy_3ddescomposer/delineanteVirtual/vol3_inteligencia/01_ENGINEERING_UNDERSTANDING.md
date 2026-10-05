# Engineering Understanding (IDES como capa de ingeniería)

> VIGENCIA (2026-07-27): si algo aqui contradice el estado actual, manda [00_ESTADO_ACTUAL.md](../00_ESTADO_ACTUAL.md); lo pendiente vive SOLO en PENDIENTES.md.

Volumen: III · Estado: ✅ · Código real: `Core/Rules/EngineeringReasoningEngine.cs`, `ProductGraphEngine.cs`, `Core/Semantics/*`

## 1. Objetivo
Comprender el PRODUCTO (no el documento): qué piezas son principales/secundarias, su función, sus
uniones. Es el papel redefinido de IDES (EVOLUCION_IDES_REMANENTE): capa de ingeniería que da
contexto técnico al Delineante Virtual.

## 2. Responsabilidades
- `ProductGraphEngine`: construir el grafo de ingeniería (componentes + función + uniones).
- `EngineeringReasoningEngine`: clasificar piezas Principal/Secundaria.
- Motores semánticos: función, ontología, vocabulario, intención.
- **No** decide cotas, vistas ni layout (§4 del plan).

## 3. Entradas
Componentes del conjunto (`InventorComponentInfo`), señal 3D (feature recognition), `ProductGraph`.

## 4. Salidas
`ProductGraph` · `EngineeringUnderstanding(Parts[], PrincipalReferences[])` · `EngineeringIntent`.

## 5. Arquitectura
Core puro. `ProductGraphEngine` compone `ComponentFunctionEngine` (función), `ProductRelationshipEngine`
(repetición), `ContactDetector` (contacto), `FeatureGraphBridge` (uniones geométricas/transmisión).
`EngineeringReasoningEngine` razona sobre el grafo.

## 6. Modelo de datos
`ProductNode(Reference, Name, Type, Function)` · `ProductEdge(From, To, Kind)` ·
`ProductGraph(Nodes, Edges)` · `ReasonedPart(Node, Role, Degree)` · `EngineeringUnderstanding`.

## 7. Algoritmo
`EngineeringReasoningEngine.Understand`: grado de cada nodo = nº de aristas que lo tocan; PRINCIPAL si
grado en el tercio superior o función portante (Estructura/Elevación); resto secundaria.

## 8. Pseudocódigo
`EngineeringUnderstanding Understand(ProductGraph)`.

## 9. Diagramas
```mermaid
flowchart TD
  CAD[Componentes + señal 3D] --> PG[ProductGraphEngine] --> G[ProductGraph]
  G --> ER[EngineeringReasoningEngine] --> U[Principal/Secundaria]
  G --> AG[AssemblyGrammarEngine] --> Uniones
```

## 10. Interfaces
`ProductGraphEngine.Build` · `EngineeringReasoningEngine.Understand` · `AssemblyGrammarEngine`.

## 11. Ejemplos
Bastidor (muy conectado) → Principal; tornillo comercial aislado → Secundaria; viga aislada de
Estructura → Principal (función portante).

## 12. Integración
El grafo alimenta la Assembly Grammar y (futuro) el Policy Engine para dar contexto a la estrategia
documental. Hoy se surfacea como log del despiece.

## 13. Casos límite
Grafo sin aristas → nadie principal por grado; mandan solo las funciones portantes.

## 14. Errores
Puro. El grafo se construye blindado desde la señal disponible.

## 15. Métricas
Nº de principales/secundarias; grado por nodo. Sin peso en el coste (informativo).

## 16. Roadmap
Refinar por TAMAÑO (bbox) y cadenas de fabricación; referencias funcionales/de montaje reales
(datum 3D). Fusión en el Policy Engine (§I2).

## 17. Referencias
`EVOLUCION_IDES_REMANENTE.md` §3/§4 · `delineanteVirtual/IDES_EN_EL_SISTEMA.md` · HISTORIAL §87ª-sexies.
