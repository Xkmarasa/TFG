# Diseño de la solución

## Arquitectura general

El sistema separa el **conocimiento** (qué decidir) de la **ejecución en el CAD** (cómo dibujarlo). Las capas de decisión trabajan con datos puros, sin dependencia de Inventor. El adaptador de Inventor solo resuelve la geometría y crea los objetos del plano.

```
parámetros / modelo 3D
   │
   ▼
1. Intención de acotación ── qué hay que definir (feature, valor, prioridad, regla, vistas admisibles, serie)
   │
   ▼
2. Plan de vistas ────────── qué vistas hacen falta (derivado de las intenciones)
   │
   ▼
3. Asignación ────────────── en qué vista va cada intención (natural, alternativa o rechazo con motivo)
   │
   ▼
4. Colocación inicial ────── lado, fila y distancia (NormaDibujo configurable)
   │
   ▼
5. Adaptador Inventor ────── resuelve anclas sobre la geometría real y crea las cotas
   │
   ▼
6. Colocación global ─────── reparación y resolución de cruces midiendo en Inventor (en v1.0, el optimizador reutilizado)
   │
   ▼
7. Calidad ───────────────── control propio + autovalidación + completitud → estado «Validada»
```

Así se cumple el principio central de la especificación de acotación que sirve de referencia al trabajo: **separar «qué acotar» de «cómo presentarlo»**. Además, cada capa podrá sustituirse por un modelo aprendido sin tocar las demás.

## Capa de intención

Cada cota es primero una `DimensionIntent`, que se decide antes de crear nada en el CAD. Contiene:

- la característica y el valor esperado;
- el tipo (lineal, diámetro, radio, nota, rugosidad, línea de centros);
- la **prioridad**:
  - **P0** funcional: ajustes, situación de taladros, roscas, chaveteros;
  - **P1** de fabricación;
  - **P3** informativa;
- la **regla** que la justifica, la norma en que se basa y la **fuente** (heurística o valor de tabla normalizada);
- las **vistas admisibles** por orden de preferencia (la vista natural primero);
- una **alternativa** si ninguna vista admisible existe (p. ej. profundidad de cajera como nota);
- la **serie** a la que pertenece y su referencia;
- su **estado**, dentro del ciclo *Candidata → Aceptada → Colocada → Validada*, o *Rechazada* con motivo.

El **plan de vistas se deriva de las intenciones**:

- un corte solo se crea si alguna intención solo puede mostrarse en él (§32 de la especificación: *la sección solo si aporta información*);
- la vista superior de un casquillo solo se crea si tiene taladro de engrase, que en ella se ve como circunferencia.

### Restricción, heurística y estilo

Cada decisión de una intención se clasifica en uno de tres niveles, a raíz de una revisión del autor:

| Nivel | Significado | Ejemplos |
|---|---|---|
| Restricción | Debe cumplirse | Cada característica queda definida; la cota mide lo que dice; ningún número sobre líneas ni otros elementos |
| Heurística profesional | Normalmente se hace así | Elementos iguales en una nota «N×»; cada característica en su vista natural; corte solo si aporta |
| Estilo | Depende del delineante o de la empresa | Lado de las series, distancias entre filas, cotas en paralelo o en cadena |

La intención separa además su **importancia semántica** (funcional, de fabricación, informativa) de su **prioridad de colocación** y de su **coste de movimiento**. También registra su representación (cota, nota, símbolo o línea de centros), sus vistas candidatas con un valor de adecuación y su estrategia de colocación.

Esta clasificación tiene una consecuencia metodológica: de los datos sintéticos no se puede aprender nada del nivel de estilo, porque un modelo solo vería ahí la norma de dibujo del propio generador. Ese nivel exige planos de referencia y será el `CompanyStyle` del plan. Detalle en `docs/DRAWING_INTENT.md`.

## Colocación y norma de dibujo configurable

El `Colocador` aplica los criterios de presentación:

- lado de las series: horizontales debajo y verticales a la derecha, salvo que haya una vista vecina en ese lado;
- filas por magnitud: la cota menor más cerca de la pieza y la total por fuera;
- distancias;
- **anclas equivalentes**: si cualquier taladro de una columna define su posición, se elige el más cercano al lado de la serie, para que las líneas auxiliares sean cortas.

Los parámetros (primera fila, paso entre filas, lados preferentes, separación mínima entre textos) están en una `NormaDibujo` configurable y no dispersos como constantes.

### Norma y estilo, separados

Lo que fija la norma y lo que prefiere la empresa van en dos objetos distintos (E-118):

| | Perfil de norma (`PerfilNorma`) | Perfil de estilo (`PerfilEstilo`) |
|---|---|---|
| Qué recoge | Sistema de normas (ISO), proyección (primer diedro), unidades (mm), edición de cada norma, mínimos de presentación (primera línea de cota ≥ 10 mm, separación ≥ 7 mm, R-G3) y clases de tolerancia general admitidas | Filas y lados de las series, orientación del texto de Ø y radios, clase de tolerancia general, rugosidad general, plantilla del cajetín, isométrica |
| Quién lo decide | La norma: no se configura por debajo de sus mínimos | La empresa, por encima de esos mínimos |
| Qué pasa si no se cumple | El perfil se rechaza al cargarlo, con un mensaje claro (ASME, tercer diedro u otras unidades no están admitidos) | El perfil se rechaza si una preferencia baja de un mínimo |

La edición de cada norma está en un archivo de datos (`docs/normativa/ediciones_normas.json`). Lo leen el generador, el catálogo de reglas y el informe de justificación, que así registra con qué normas y ediciones se hizo cada plano. Este reparto deja fuera, a propósito, el nivel intermedio del sistema de calidad de cada empresa: no hay gestor documental ni reglas de sectores concretos.

En la versión 1.0, la colocación global reutilizaba el **optimizador de 3DDescomposer**, con dos adaptaciones:

1. sus parámetros se construyen desde la `NormaDibujo` y no desde la calibración original, ajustada al estilo de otra empresa;
2. la fila de una serie es un **contrato**: la cota puede deslizarse a lo largo de su fila, pero cambiar de fila tiene un coste superior al de un cruce.

El peso de desplazamiento de cada cota sale de su coste de movimiento. El producto ya no usa ese optimizador (E-068): coloca con el `Colocador` y resuelve los cruces en el `Medidor`. El optimizador queda solo para reproducir v1.0.

Tras el optimizador actúan dos pasos que **miden la posición real en Inventor** con un único `Medidor`, el mismo que usa el control de calidad:

- **Guardia:** deshace cualquier movimiento que deje la cota peor de lo que estaba.
- **Reparación:** recoloca las cotas que aún incumplen una restricción dura, aplicando posiciones candidatas y midiéndolas una a una. Las de una serie se deslizan por su fila; los Ø y los radios se prueban en anillos alrededor del centro del círculo.

Entre las restricciones duras está la regla del autor: **ningún número sobre líneas ni otros elementos** (R-G3). El texto se mide con su caja orientada y no con la caja alineada con los ejes que da Inventor, que para un texto en diagonal es mucho mayor que el propio texto.

### Composición de la hoja

Antes de crear las vistas se comparan las composiciones posibles y se elige la que permite la escala normalizada mayor (§73–74 de la especificación). En las placas sin corte, la vista lateral puede ir debajo de la planta o a su derecha. Con la vista a la derecha, las series cambian de lado según la regla general: horizontales abajo y verticales al lado libre.

## Datos: dataset sintético

Cada pieza sintética se guarda en su carpeta con:

- el modelo (`.ipt`);
- el plano (`.idw` y `.pdf`);
- un `pieza.json` con:
  - los parámetros y la semilla;
  - el plan de vistas y las intenciones, con su historial;
  - todas las cotas, con feature, regla, norma, prioridad, valor esperado y medido, posición absoluta y relativa a su vista, zona, estado y desplazamiento aplicado;
  - el resumen de colocación y el informe de calidad.

Las semillas se mezclan con SplitMix64, porque las semillas consecutivas de `System.Random` están correlacionadas (§5).

## Validación en tres niveles

| Nivel | Pregunta | Implementación |
|---|---|---|
| A. Normativo | ¿Es correcto? | Autovalidación contra el modelo, completitud 3D→plano, analizador de calidad y reglas contrastadas con las normas UNE |
| B. Comparativo | ¿Se parece a lo que decide un delineante? | *Reference Benchmark* con casos GOLD, SILVER y BRONZE; comparación **por decisiones** (misma característica, vista, serie, lado y representación) y no por coordenadas; huella del documento y de la acotación |
| C. Humano | ¿Lo aceptaría un experto? | Evaluación ciega de pares de planos (humano e IA), taxonomía de correcciones y acuerdo entre evaluadores con α de Krippendorff |

El resultado se informa **por dimensiones**, sin una nota única de «profesionalidad». Así es más defendible y cada dimensión puede mejorarse por separado.

## Tecnologías

| Componente | Tecnología |
|---|---|
| Adaptador CAD y generador | C# (.NET 8) con la API COM de Inventor 2027 |
| Capa de intención y pruebas | C# (.NET 8), biblioteca sin dependencias de Inventor |
| Geometría de la hoja (producto) | C# (.NET 8), biblioteca propia `Planos.Geometria` sin dependencias de Inventor, y `LectorHoja` (E-069) |
| Código reutilizado (solo investigación del TFG) | 3DDescomposer: lector de hojas, extractor de métricas, optimizador de colocación y analizador de calidad. El producto se compila sin él (E-069) |
| Métricas, verificación y aprendizaje automático | Python 3.11: pandas, scikit-learn, xgboost, jsonschema, PyMuPDF (`src/drawing_ai`: aprendizaje del estilo, reconocimiento de elementos, primeros modelos y evaluación ciega). PyMuPDF (AGPL) solo en la validación del TFG, nunca en el producto |
| Informes, revisión de planos y estilo del producto | Python, solo con la biblioteca estándar (el reconocimiento de elementos usa numpy, pandas y scikit-learn) |
| Documentación | Markdown; bitácora y memoria en Word generadas con docx (Node.js) |
