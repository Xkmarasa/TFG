# DrawingIntent formal: restricción, heurística y estilo

**Origen:** revisión del árbol de decisión aportada por el autor (2026-10-01).
**Estado:** aceptada. Implementada en la capa de intención (`cad/tools/SyntheticGen.Intenciones`) y en `pieza.json`.
**Relacionado:** `ARBOL_DECISION_ACOTACION.md` (cómo decide hoy el programa), `VALIDACION_TRES_NIVELES.md` (cómo se evalúa).

## 1. La idea

El árbol de decisión expresaba algunas reglas como verdades universales («dimensiones generales: siempre», «primera fila a 12 mm»). El objetivo final del TFG no es generar *un* plano correcto, sino poder aprender **cómo acota una organización** (`CompanyStyle`). Para eso, cada decisión se clasifica en uno de tres niveles:

| Nivel | Significado | Quién lo fija | Ejemplos |
|---|---|---|---|
| **A. Restricción** | Debe cumplirse | La geometría, la norma, las reglas duras de legibilidad | Cada característica queda definida (tamaño y posición); la cota mide lo que dice; ningún número sobre líneas ni otros elementos; nada fuera de la hoja |
| **B. Heurística profesional** | Normalmente se hace así | La práctica de fabricación | Elementos iguales en una nota «N×»; cada característica en su vista natural; un corte solo si aporta información; ajuste y rugosidad en superficies funcionales |
| **C. Estilo** | Depende del delineante o de la empresa | `NormaDibujo` hoy; `CompanyStyle` aprendido después | Lado de las series; 12 mm y 8 mm; cotas en paralelo o en cadena; qué canto es la referencia; hacia dónde va el texto de un Ø |

**Consecuencia para el aprendizaje:** de los datos sintéticos **no se puede aprender nada del nivel C**, porque ahí un modelo solo vería la `NormaDibujo` del propio generador. Tampoco se puede aprender *cuándo* una cota es necesaria más allá de las reglas del generador. Esas dos cosas exigen planos de referencia (el *Reference Benchmark*). Los sintéticos sirven para:

- el enlace cota↔característica;
- las restricciones;
- una línea base con la que comparar.

## 2. QUÉ · DÓNDE · CÓMO

```
              característica 3D
                     │
              DrawingIntent
        ┌────────────┼────────────┐
       QUÉ         DÓNDE         CÓMO
  representación   vistas        estrategia de colocación
  importancia      candidatas    prioridad de colocación
  necesidad        con su        coste de movimiento
                   adecuación    parámetros de estilo
        └────────────┼────────────┘
              motor de restricciones (reglas duras)
                     │
              optimización → Inventor → QA
```

## 3. Campos del DrawingIntent (en `pieza.json` → `intenciones[]`)

| Campo | Bloque | Contenido |
|---|---|---|
| `Id`, `Feature`, `ValorMm`, `Regla`, `Norma`, `FuenteRegla`, `Anclas` | QUÉ | Identidad, característica y justificación |
| `Representacion` | QUÉ | `cota`, `nota`, `simbolo` o `linea_centros`: una característica no siempre es una cota |
| `Importancia` | QUÉ | `Funcional`, `Fabricacion`, `Inspeccion`, `Informativa`. **Semántica**: para qué sirve la cota |
| `Prioridad` | QUÉ | P0–P3 (se conserva por compatibilidad; equivale a la importancia) |
| `VistasCandidatas` | DÓNDE | Lista de `{Vista, Adecuacion, Motivo}`. La natural vale 1,0; las demás admisibles decrecen; la alternativa (otra representación) vale 0,3 |
| `Vista`, `Estado`, `Motivo`, `Historial` | DÓNDE | Vista elegida y por qué; ciclo Candidata → Aceptada → Colocada → Validada, o Rechazada |
| `EstrategiaColocacion` | CÓMO | «serie en paralelo desde una referencia», «junto al elemento», «radial, en la dirección despejada», «con directriz», «individual» |
| `Grupo`, `Referencia`, `Lado`, `Fila`, `DistanciaCm` | CÓMO | Serie, referencia y colocación inicial |
| `PrioridadColocacion` | CÓMO | Orden en que se coloca (0 = primero). **Independiente** de la importancia: un estilo puede colocar antes las cotas generales |
| `CosteMovimiento` | CÓMO | Cuánto cuesta moverla (lo usa el optimizador reutilizado de la investigación) |
| `NivelesDecision` | — | Nivel (Restriccion, Heuristica o Estilo) de cada decisión: `existencia`, `representacion`, `vista`, `referencia`, `colocacion` |

El esquema está en `benchmark/schemas/drawing_intent.schema.json`.

**Advertencia sobre `Adecuacion`:** hoy es un valor **ordinal y heurístico** que refleja el orden de preferencia de cada regla, no una probabilidad. Es el hueco donde entrará el modelo de selección de vista cuando existan referencias con las que medir si la IA eligió la misma vista que el delineante.

## 4. Qué cambia respecto al árbol anterior

| Antes | Ahora |
|---|---|
| «¿Qué se acota?»: lista de reglas «siempre» | «¿Qué características generan intenciones?»: cada una produce una **candidata** con su representación. La completitud (cada magnitud definida una vez) es la restricción; cómo se representa es heurística |
| P0/P1/P3 como única prioridad | `Importancia` (semántica) + `PrioridadColocacion` + `CosteMovimiento` (colocación), separables |
| Lista de vistas admisibles | Vistas candidatas con adecuación; queda registrada la elegida |
| 12 mm y 8 mm en el texto de la regla | Parámetros de `NormaDibujo` (nivel C) |
| Puntuación 0–100 como resultado | Resultado por bloques (§5); la puntuación es un indicador **auxiliar** para comparar versiones |

**Lo que no se ha cambiado todavía** (pendiente, por orden):

1. **Necesidad y redundancia como decisión explícita.** Hoy la garantiza la forma de derivar las intenciones (cada magnitud, una vez) y la comprueba la completitud, pero no hay un paso que descarte una candidata por redundante. El QA sí ha detectado una redundancia real: la posición Z de los taladros de las escuadras se acota en dos vistas.
2. **Adecuación de vista calculada** a partir de la geometría (eje de la característica respecto a la dirección de la vista), en lugar del orden fijado en cada regla.
3. ~~**`CompanyStyle`** como capa entre `NormaDibujo` y la colocación, aprendida de referencias~~ ✅ Es el perfil de estilo (`PerfilEstilo`, E-046), que se aprende de 5–20 planos de la empresa (E-050) con la confianza de cada parámetro (E-065).

## 5. Informe de calidad por bloques

| Bloque | Contenido | Dónde |
|---|---|---|
| Restricciones duras | Fuera de hoja, texto sobre texto, texto sobre líneas u otros elementos, texto sobre geometría, valor distinto del modelo | `control.Incidencias` (errores del control propio, E-069), `colocacion_global.ConViolacionDura`; en la investigación, `qa_3ddescomposer` |
| Cobertura | Completitud 3D→plano, intenciones funcionales cubiertas, rechazadas con motivo | `completitud.py`, `scorecard.py` |
| Colocación | Cruces, separaciones, longitud de auxiliares, ocupación | `control` (cruces); en la investigación, `qa_3ddescomposer` y `qa_metricas.csv` |
| Estilo | Estrategia de acotación, de vistas, agrupación y colocación frente a una referencia | `comparar_decisiones.py`, huella (`--huella`) |
| Validación humana | Correcciones y preferencia en evaluación ciega; avisos del revisor marcados por un profesional | kit ciego preparado; hoja de validación (E-085); pendiente de hacer |

La puntuación 0–100 **no significa «profesionalidad»**: solo sirve para ordenar dos versiones del generador medidas con las mismas reglas.

## 6. Transición prevista

```
AHORA                                   DESPUÉS
característica 3D                       característica 3D
   ↓                                       ↓
reglas por familia (nivel A y B)        modelo general (aprende B)
   ↓                                       ↓
DrawingIntent                           DrawingIntent
   ↓                                       ↓
NormaDibujo (nivel C, fija)             CompanyStyle (aprende C)
   ↓                                       ↓
motor de restricciones (nivel A) ─────  motor de restricciones (nivel A)
   ↓                                       ↓
Inventor                                Inventor
```

El modelo nunca maneja la API de Inventor: predice intenciones y el adaptador comprueba si se pueden materializar.
