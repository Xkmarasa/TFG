# Validación en tres niveles de evidencia (norma · referencia profesional · 3D↔plano)

**Origen:** propuesta del autor del TFG (2026-09-30), analizada frente al plan inicial del TFG, frente al código reutilizado de 3DDescomposer y frente a los resultados obtenidos hasta entonces.
**Estado:** propuesta aceptada. Este documento fija el diseño; el estado de cada nivel a 2026-10-14 está justo debajo.

## Estado a 2026-10-19

| Nivel | Qué hay | Qué falta |
|---|---|---|
| **A. Normativo** | Autovalidación de cada cota contra el modelo; completitud 3D→plano; **control propio** (`Control.cs`, E-069), que sustituye en el producto al QA reutilizado (este queda como instrumento de la investigación); **revisor de planos** (V8, E-073 a E-082), evaluado con defectos inyectados: 377 de 377 de 8 tipos desde E-105 (antes, el 97 % con otra inyección), 0 falsas alarmas en 60 planos limpios. Desde E-092 a E-094 el control se contrasta con la verdad medida en los PDF y cada A/B se revisa también a ojo | Contraste de las reglas con el texto UNE (A4) |
| **B. Comparativo** | Comparación con planos de delineantes de terceros, solo para investigación (E-032 a E-043): las reglas reproducen ~70 % de lo que acota el delineante (86–87 % con formas equivalentes); comparador por decisiones | Casos GOLD de profesores y de empresas (A2, A11) |
| **C. Humano** | Kit de evaluación ciega con α de Krippendorff (V4 de este plan); protocolo de medida del tiempo (E-048); hoja de validación de los avisos del revisor con planos reales (E-085) | **Hacerlo:** 10 planos reales evaluados por un profesional (próximo hito; `docs/CONTACTO_EVALUADORES.md`) |

Las secciones siguientes son el diseño original; donde dicen `DrawingQualityAnalyzer` como validador A, en el producto hay que leer el control propio.

---

## 1. La propuesta, en una frase

Un plano generado se valida con **tres fuentes de evidencia independientes**, y los resultados se informan **por separado**, sin fundirlos en una nota única de «profesionalidad»:

| Nivel | Pregunta | Autoridad |
|---|---|---|
| **A. Normativo** | ¿Es correcto? | Normas UNE-EN ISO (128, 129-1, 286, 1302, 2768, 5455, 5457, 6410, 7200; 1101 fuera del MVP) aplicadas como **motor de reglas**, no como datos de entrenamiento |
| **B. Comparativo** | ¿Se parece a lo que decide un delineante? | **Reference Benchmark**: planos de referencia verificados, con nivel de confianza GOLD / SILVER / BRONZE |
| **C. Humano** | ¿Lo aceptaría un experto? | Evaluación **ciega** (plano humano y plano IA sin identificar) con correcciones tipificadas |

Además, la **comparación 3D ↔ plano** (cada feature relevante del modelo está definida en el plano) es el eje de los niveles A y B.

## 2. Valoración: es coherente con el proyecto

**Sí, y encaja casi pieza a pieza con lo que ya existe.** Motivos:

1. **El plan ya lo pedía sin concretarlo.** Evaluar cuantitativamente la similitud con planos profesionales (métricas de cobertura, precisión, redundancia, solapes y estilo), la *Human Correction Rate* y los niveles de dataset (modelo CAD + plano nativo > CAD + PDF/DXF > solo plano).
2. **Resuelve un problema real del TFG.** Hasta ahora «correcto» significaba «cumple las reglas del propio generador». La propuesta separa lo correcto (norma) de lo habitual (referencia) y de lo aceptable (humano), y es defendible aunque el autor no sea delineante: **no hay que demostrar que se sabe acotar como un profesional, sino haber construido un método reproducible para medirlo contra referencias verificadas.**
3. **Se reutiliza código de 3DDescomposer** (solo código, nunca sus datos; ver §3).
4. **Los resultados de hoy ya lo justifican:**
   - el QA de 3DDescomposer detectó en las placas v0.9 cruces e invasiones de vista que el QA propio no veía (§5);
   - la comprobación de completitud detectó 11 placas con el agujero central situado solo por alineación implícita.

   Cada validador independiente encuentra defectos que el anterior no ve.

**Ajustes necesarios** para que encaje con las restricciones del proyecto:

| Punto de la propuesta | Ajuste |
|---|---|
| Referencias de empresa | Los **227 planos de la empresa del proyecto previo quedan excluidos** (bitácora E-004; §56 de la especificación ya anulado). Una empresa colaboradora solo con **autorización escrita** y en carpeta privada separada |
| `standards/` con las normas | Los PDF de AENORmás están **bajo licencia de la UPV**: se consultan, **no se copian al repositorio**. En `standards/` solo va la **lista de referencias** (código, año, apartado) que cita cada regla |
| ISO 1101 (GD&T) | Fuera del alcance del MVP (no se generan cotas P2). Se deja la categoría prevista |
| «Nota única» | Se mantiene la decisión de informar **por dimensión**. Si hace falta un orden entre versiones, se usa una dominancia de Pareto (mejor en alguna dimensión y no peor en ninguna), no una media ponderada arbitraria |
| Módulo en `Core/Validation` | `cad/src` es código heredado de 3DDescomposer. Lo nuevo va en `cad/tools/SyntheticGen.Intenciones` (C#, puro) y `scripts/validacion/` (Python), para no mezclarlo con lo reutilizado |

## 3. Qué existe ya y qué falta

| Pieza de la propuesta | Ya existe (reutilizable) | Falta |
|---|---|---|
| Validador A: legibilidad | `DrawingQualityAnalyzer` (solape, invade-vista, cruce, fuera-de-hoja, consistencia geométrica, redundancia, cobertura, reglas PRO), **ya integrado en SyntheticGen v1.0** (`Pipeline.Validar`) | Informe por categorías en el scorecard |
| Validador A: completitud 3D→plano (*Feature Coverage*) | `scripts/verificacion/completitud.py` (intenciones derivadas del modelo; 240/240 planos sintéticos) | Generalizarlo a piezas no sintéticas (features leídas del .ipt con `InventorFeatureReader`) |
| Validador A: reglas normativas | Criterios R-* (`docs/criterios_acotacion_sinteticos.md`), capa de intención v1.0 | **Contrastar cada regla con el texto UNE** (AENORmás) y anotar el apartado: pasa de «heurística» a «norma contrastada» |
| Enlace cota↔feature (`dimension_feature_links.json`) | `AlignmentMatcher` N1/N2/N3; N1 garantizado en los sintéticos (`pieza.json`) | Etiquetado manual (N1) de los planos de referencia (ver R6) |
| Huella del documento (*Drawing Fingerprint*) | `DocumentComparator` + `DocumentFingerprint` (vistas, isométrica, detalles, escala, ocupación, balance), `FeatureExtractor` (15 métricas ya usadas en `--qa`), `DimensioningDna` (tipos, cadenas, baseline, direcciones, lado de colocación) | Serializar la huella a JSON por plano con un único extractor para generados y referencias |
| Estrategia y colocación | `LayoutComparator` (sobre `DimensioningDna`), `SimilarityEngine` (coste ponderado entre vectores) | — |
| Comparación por decisiones | `DecisionComparator` / `DecisionSignature` | **Emparejamiento de cotas por intención** (feature + tipo + valor) → *Dimension Recall/Precision*, misma vista, mismo grupo/referencia, mismo lado |
| Banco de referencia | `ValidationFramework`, `IValidationBank`, `ProfessionalReferenceBank` (código; su corpus de 227 no se usa) | **Las referencias**: estructura, metadatos, niveles GOLD/SILVER/BRONZE |
| Validador C: humano | `verificacion_planos.xlsx` (revisión por cota), *Human Correction Rate* en el plan | Protocolo **ciego** por pares y taxonomía de correcciones (+ − ↔ ↻ ✎); acuerdo entre evaluadores |

## 4. Diseño

### 4.1 Estructura del benchmark

```
benchmark/
├── references/                  casos de referencia (uno por carpeta)
│   ├── ejes/EJE-R-001/
│   │   ├── model.ipt
│   │   ├── reference.idw        plano del delineante / profesor
│   │   ├── reference.pdf
│   │   ├── metadata.json        fuente, licencia, nivel, autor, revisor…
│   │   └── links.json           dimension_feature_links (cota ↔ feature, nivel N1/N2/N3)
│   ├── bridas/  casquillos/  placas/  escuadras/  carcasas/
├── annotations/                 correcciones y evaluaciones humanas (ciegas)
├── standards/                   SOLO referencias bibliográficas por regla (sin PDF de normas)
├── evaluators/                  configuración de los validadores A/B/C
└── results/<versión>/           scorecards por caso y resumen por versión del generador
```

Los datos privados (empresa colaboradora) van en `benchmark_privado/`, con la misma estructura, fuera del repositorio.

### 4.2 `metadata.json` (se validará con JSON Schema)

```json
{
  "id": "EJE-R-001",
  "family": "eje",
  "source": "Ejercicio de Expresión Gráfica, UPV (curso 2025-26)",
  "license": "Cedido por el autor para el TFG (autorización escrita, 2026-10-xx)",
  "author_role": "alumno | profesor | delineante | desconocido",
  "reviewed_by": "profesor de Expresión Gráfica (nombre en el registro privado)",
  "cad": "Inventor 2027", "drawing": "IDW", "standard": "ISO (UNE-EN)",
  "has_3d": true, "has_2d_native": true,
  "tier": "GOLD | SILVER | BRONZE",
  "tier_reason": "plano nativo revisado por profesor con conocimiento de dibujo técnico",
  "notes": ""
}
```

| Nivel | Criterio | Uso |
|---|---|---|
| **GOLD** | Modelo + IDW (+PDF) **y** plano hecho o revisado por alguien con formación en dibujo técnico, identificable | Métricas de «profesionalidad» (validador B) y calibración |
| **SILVER** | Plano real de fuente fiable, sin poder verificar al autor (p. ej. muestras de Autodesk, ejercicios no revisados) | Validador B con peso menor; nunca como única evidencia |
| **BRONZE** | Útil para geometría o composición, sin garantía de buena práctica (repositorios públicos) | Estadística de estilo; nunca como verdad de referencia |

### 4.3 Scorecard por plano (sin nota única)

| Dimensión | Métrica | Validador | Fuente |
|---|---|---|---|
| Corrección geométrica | Cotas cuyo valor medido = valor del modelo (%) | A | autovalidación `DimRecord.Ok`, `consistencia-geometrica` |
| Cumplimiento normativo | Violaciones por regla contrastada (Ø/R, tolerancias, líneas auxiliares, cruces, referencias) | A | motor de reglas + `DrawingQualityAnalyzer` |
| Completitud (*Feature Coverage*) | Intenciones del modelo cubiertas / relevantes (P0 aparte) | A | `completitud.py` |
| Necesidad (no sobreacotar) | Cotas redundantes o duplicadas / total | A | `redundancia`, `duplicados` |
| Colocación | Solapes, invasiones, separación mínima, longitud de auxiliares | A | QA + `FeatureExtractor` |
| Agrupación | Series respetadas, jerarquía (menor dentro), familias mezcladas | A/B | reglas PRO-01…07, `DimensioningDna` |
| Selección de vistas | Vistas necesarias y suficientes; cota en vista natural | A/B | plan de vistas, `DocumentComparator` |
| Legibilidad | Densidad, ocupación, balance | A/B | `FeatureExtractor`, `DocumentFingerprint` |
| Similitud con la referencia | *Dimension Recall / Precision*, acuerdo de decisiones, similitud de composición | B | comparador por intención + `DecisionComparator`, `LayoutComparator`, `DocumentComparator` |
| Utilidad para fabricar | Correcciones humanas por plano (+ − ↔ ↻ ✎) y aceptación | C | protocolo ciego |

### 4.4 Comparación por decisiones (el núcleo del validador B)

No se compara «la cota está 4,2 mm más a la izquierda», sino **la decisión**:

1. **Emparejar** cada cota del plano generado con una del de referencia por intención: misma feature (enlace N1; en referencias, N2/N3 o etiquetado manual) y mismo tipo, o, si no hay enlace, mismo tipo y valor (±0,01 mm).
2. Con las parejas:
   - **Recall** = cotas de la referencia con pareja / cotas de la referencia;
   - **Precision** = cotas generadas con pareja / cotas generadas.
3. **Acuerdo de decisiones** por pareja, con cuatro ejes:
   - **misma vista** (rol: planta/alzado/corte);
   - **misma estrategia**: serie o cadena y misma referencia;
   - **mismo lado** (§10);
   - **misma representación**: cota, nota N× o alternativa.

   Se informa el porcentaje por eje.
4. **Composición** (`DocumentComparator`): número de vistas, escala, ocupación, balance.
5. **Estilo** (`DimensioningDna`/`LayoutComparator`): proporción baseline/cadena, direcciones, lados.

Así, «Ø20, Ø30 y Ø50 en el mismo eje, apiladas» y «las mismas tres cotas en otra posición» dan **la misma decisión**, con distinta colocación.

### 4.5 Validador C: protocolo humano

- **Material:** el modelo y **dos planos sin identificar** (humano e IA, en orden aleatorio) del mismo caso.
- **El evaluador, sin saber cuál es cuál:**
  1. elige el que prefiere (o empate);
  2. marca las correcciones de cada plano: **+** añadir cota, **−** eliminar, **↔** mover, **↻** cambiar de vista, **✎** modificar anotación;
  3. responde si fabricaría la pieza con ese plano (sí / con cambios / no).
- **Métricas:**
  - *Human Correction Rate* (correcciones por plano y por tipo);
  - tasa de preferencia;
  - aceptación;
  - **acuerdo entre evaluadores con α de Krippendorff**. Admite datos incompletos (no todos evalúan todo): α ≥ 0,80 permite conclusiones firmes, entre 0,67 y 0,80 solo tentativas, y por debajo de 0,67 los datos no son fiables.
- **Tamaño realista:** 10–15 pares × 2–3 evaluadores (profesores o compañeros de Expresión Gráfica / Oficina Técnica). Consentimiento informado y datos anónimos.

## 5. Evidencia ya obtenida que apoya el diseño

- **Completitud (acción 4):** 11 placas con una intención P0 cubierta solo implícitamente, invisibles para el QA de solapes y cruces.
- **QA de 3DDescomposer sobre placas (acción 5, 2026-09-30):** en v0.9 detectó invasiones de vista por textos Ø y cruces de líneas auxiliares que el QA propio (`--qa`) daba por buenos. También produjo **falsos positivos**: taladros definidos por una nota «N× Ø» contados como «sin acotar», y líneas de cota de medidas totales tomadas como «auxiliares largas». **Un validador también debe validarse** antes de usarlo como juez.
- **Parámetros de presentación:** los del optimizador reutilizado estaban calibrados para el estilo de la empresa previa (13 mm entre textos) y deshacían las series ISO. **El estilo de una referencia no es la norma**, que es exactamente la separación entre los niveles A y B.

- **Revisión del autor (2026-10-01):** al comparar un plano a simple vista, el autor vio un texto de cota (Ø20 H7) sobre la circunferencia del agujero y sobre la línea auxiliar de otra cota. Lo primero estaba medido y sin resolver; lo segundo **no lo comprobaba ningún validador** (el analizador reutilizado mide texto-texto, texto-geometría y línea-línea, pero no texto sobre líneas de otras cotas). Se añadió como regla dura propia `texto-sobre-linea` (R-G3) y se creó el modo `--reqa`, que re-mide planos ya generados para que las dos versiones de un A/B se puntúen con las mismas reglas. **La revisión humana (nivel C) encontró lo que los niveles automáticos no veían**: es la razón de tener los tres.

## 6. Dónde conseguir las referencias (coste cero)

| Orden | Fuente | Nivel esperado | Qué hacer |
|---|---|---|---|
| 1 | **Planos propios revisados**: eje_001 acotado a mano por el autor (experimento R6) | SILVER; GOLD si lo revisa un profesor | Terminar de acotar eje_001.idw; pedir revisión |
| 2 | **Universidad**: 20–50 ejercicios de Expresión Gráfica / Oficina Técnica con IPT + IDW corregidos por el profesor | **GOLD** | Pedírselo al tutor o a los profesores del área; autorización escrita de los autores; preguntar «¿cumple las convenciones que enseñáis como correctas?» |
| 3 | **Autodesk Inventor Sample Files** (instaladores oficiales con modelos y dibujos nativos) | SILVER | ✅ Descargados (E-036, `dataset/externo/autodesk/`): 11 pares pieza + `.idw`. Condiciones revisadas (A6):

- uso personal y no comercial;
- sin modificar ni redistribuir los archivos ni la información derivada;
- en la memoria, solo resultados agregados;
- descarga repetida a mano por el autor (2026-10-07), porque la web prohíbe descargar con robots;
- 10 planos de pieza acotados, revisados en Inventor (E-037). |
| 3b | **Fuentes abiertas con pares 3D ↔ plano** (E-036): NIST MBE PMI (dominio público), Precious Plastic (Creative Commons) | GOLD-A / MBD-PMI | ✅ En `dataset/externo/nist/` y `preciousplastic/`. Qué formatos buscar en nuevas fuentes: `dataset/externo/README.md` |
| 4 | **Empresa colaboradora** (20 modelos + 20 planos) | GOLD | Autorización escrita; carpeta privada fuera del repositorio |
| 5 | GrabCAD, 3D ContentCentral, TraceParts… | BRONZE | Comprobar la licencia pieza a pieza; nunca como verdad de referencia |

**Normas:** texto completo de UNE, UNE-EN y UNE-ISO en **AENORmás**, suscrito por la Biblioteca UPV. Es gratuito para estudiantes; desde fuera del campus requiere VPN con doble factor. Se entra desde PoliBuscador buscando «Aenormás».

**Primer objetivo: 27 casos**, con la misma proporción que el dataset sintético más una familia nueva:

| Familia | Nº |
|---|---|
| Ejes | 5 |
| Bridas | 5 |
| Casquillos | 4 |
| Placas | 5 |
| Soportes | 5 |
| Bloques / carcasas | 3 |

### 6.1 Piloto de referencias externas (2026-10-06, E-032)

Fichas en `dataset/externo/traceparts/fichas.json`. Escala: **GOLD-A** (plano real del fabricante, vectorial, con valores), **SILVER-catálogo** (letras + tabla, imagen), **SOLO-3D**. Resultado: Leister 125.316 GOLD-A; HepcoMotion BHF 16 y BEF 8 SILVER-catálogo; ANR SOLO-3D. Fuente con más piezas del estilo GOLD-A: la web de Leister (STEP + PDF + DXF por pieza). Los archivos no se publican.

**Leister (E-033):** 13 piezas descargadas por el autor en `dataset/externo/leister/`; 11 GOLD-A validadas (caja del STEP en Inventor = cotas del plano), 179.537 sin PDF 2D, 107.254 sin STEP.

**Comparación con las reglas (E-034/E-035):** 13 planos (uno desde el DXF), 84 cotas humanas frente a 123 de las reglas; coinciden 59. Las reglas reproducen el 70 % de lo que acota el delineante (87 % con formas equivalentes); el delineante pone el 48 % de lo que acotarían las reglas. Colocación: `experiments/referencias_externas/colocacion.md`. Decisiones abiertas: `docs/DUDAS_TUTOR.md`. Informe: `experiments/referencias_externas/resultados.md`.

**Comparación con planos de taller (E-039):** 32 planos de Precious Plastic (12 ejes y 20 discos), con 243 cotas humanas frente a 229 de las reglas.

- Las reglas reproducen el 70 % de lo humano (86 % con formas equivalentes).
- El delineante acota igual el 66 % de las cotas distintas de las reglas (74 % por filas, frente al 48 % de Leister).
- Faltan entrecaras y chaveteros interiores.
- Informe: `experiments/referencias_externas/ejes_pp.md`.

**Placas (E-040):** 60 placas de Precious Plastic (reglas R-P).

- Las reglas reproducen el 67 % de lo humano (78 % con equivalentes).
- El delineante acota el 30 % de las cotas de las reglas: la mayoría son de chapa de láser, cuyo plano no sitúa los taladros.
- Las 3 mecanizadas dan el 75 % y el 56 %.
- Informe: `experiments/referencias_externas/placas_pp.md`.

**Placas mecanizadas de Autodesk (E-041):** 3 placas, con las cotas leídas del `.idw` por la API.

- Coincide el 28 %, y el 86 % con formas equivalentes.
- El delineante usa como referencia el centro de simetría o una tabla de taladros.
- Solo se publica el agregado: `experiments/referencias_externas/placas_autodesk_resumen.md`.

**PMI del NIST (E-042):** validador B por intención, con las cotas semánticas del STEP AP242 en lugar de un plano.

- 145 cotas en 11 piezas; el 98 % de las comparables mide un elemento reconocible de la geometría.
- Solo 3 piezas encajan en las familias del generador: la placa FTC-09 (64 %), el disco FTC-11 (3 de 6) y la brida CTC-05 (en pulgadas, sin comparar).
- La PMI añade 221 tolerancias geométricas y 78 datums, que el generador todavía no produce.
- Informe: `experiments/referencias_externas/nist_pmi.md`.

**Colocación (E-043):** la huella tiene un bloque `colocacion` con la vista de cada cota, atribuida por sus anclajes, y el lado de su texto.

- Sintéticos: arriba 32 %, abajo 16 %.
- 11 planos de pieza de Autodesk: abajo 22 %, derecha 29 %, arriba 9 %; isométrica en el 64 %.
- Informe: `experiments/referencias_externas/colocacion_huella.md`.
- Limitación del validador encontrada: `SnapshotReader` atribuye la vista por el origen del texto, así que `texto_a_vista_*` y el ADN espacial casi no cuentan cotas. Pendiente corregirlo con A/B.

**Nuevas fuentes e inventario (E-036):**

| Fuente | Grado | Pares |
|---|---|---|
| NIST MBE PMI | MBD-PMI | 11 piezas (placas, bloques, caja, tapa, soporte de chapa, brida y disco); PMI leída en E-042 |
| Precious Plastic | GOLD-A | 104 (E-037/E-038: 76 cajas coinciden con su plano en Inventor); ejes con entrecaras y roscas |
| Inventor Sample Files | GOLD-A | 11, con `.idw` |
| Model Mania | SOLO-PLANO | 21 años |

La escala suma tres grados:

- **GOLD-B:** el texto del plano está en trazos o en imagen;
- **MBD-PMI:** cotas semánticas en el STEP AP242, sin plano ortográfico;
- **SOLO-PLANO:** plano humano sin 3D.

Las láminas del NIST no son planos de vistas: sirven para el comparador por intención, no para la colocación. El inventario automático (`scripts/validacion/inventario_externo.py`) clasifica cada archivo y propone el grado. La guía de qué tipos de archivo buscar está en `dataset/externo/README.md`.

## 7. Plan de implantación

| Fase | Contenido | Depende de | Esfuerzo |
|---|---|---|---|
| **V0** ✅ | Esqueleto `benchmark/`, JSON Schema de `metadata.json` y de `links.json`, extractor de **huella** (JSON por plano: vistas, tipos de cota, `DimensioningDna`, métricas de `FeatureExtractor`, QA por categorías) común a generados y referencias | nada | Bajo-medio |
| **V1** 🟡 (scorecard y QA por categorías; falta el contraste UNE) | **Validador A** unificado: autovalidación + `DrawingQualityAnalyzer` (con filtro de falsos positivos documentado) + completitud + reglas R-* con su apartado UNE → `results/<versión>/scorecard.csv` | V0; contraste de normas en AENORmás (autor) | Medio |
| **V2** 🟡 (prototipo sobre pieza.json; falta `links.json` de referencias reales) | **Comparador por intención**: emparejamiento, *Recall/Precision*, acuerdo de decisiones por eje, composición y estilo. Se prueba primero comparando **v0.9 con v1.0** del propio generador (mismas intenciones, colocación distinta: recall 100 %, el acuerdo de decisiones muestra qué cambió) | V0 | Medio |
| **V3** | Primeros casos de referencia: eje_001 (autor), ejercicios de la universidad, Sample Files. Etiquetado de `links.json` | autor / tutor | Alto (tiempo de terceros) |
| **V4** ✅ preparada (`src/drawing_ai/validation/evaluacion_ciega.py`) | Protocolo ciego: generador de pares anonimizados, hoja de evaluación, cálculo de α de Krippendorff | V3 | Medio |

**Estado a 2026-10-06:**

- **V0:** completa. La huella (E-037/E-038):
  - lee también las cotas por coordenadas (el 40 % de las de Autodesk) y todas las hojas;
  - admite una carpeta de salida para planos de terceros (`SyntheticGen --huella <carpeta> <salida>`).
- **V1:**
  - scorecard por dimensiones (`scripts/validacion/scorecard.py`);
  - QA con la regla R-G3;
  - re-medición `--reqa`.
- **V2:** comparador por decisiones (`scripts/validacion/comparar_decisiones.py`) probado entre versiones del generador.
- **V4:**
  - `evaluacion_ciega.py preparar` genera pares anónimos, la clave aparte y la hoja Excel con instrucciones;
  - `evaluacion_ciega.py analizar` calcula preferencia, correcciones por tipo, aceptación y α de Krippendorff, nominal y ordinal;
  - la implementación reproduce el ejemplo publicado por Krippendorff (α = 0,743).
- **Kit de prueba:** `output/evaluacion_ciega_v09_v10/`, con 12 casos que comparan v0.9 y v1.0 a ciegas. Se puede usar ya con evaluadores para medir si la mejora automática la percibe una persona.

Cada versión del generador se ejecuta contra el benchmark y deja su scorecard en `results/`. Así, «v1.1 es mejor que v1.0» se demuestra con datos y no a ojo.

## 8. Riesgos

| Riesgo | Mitigación |
|---|---|
| Pocos casos GOLD (dependen de terceros) | Empezar por los SILVER propios y de Autodesk; pedir los ejercicios pronto (reunión con el tutor) |
| R6: los planos de referencia no traen enlace cota↔feature | Etiquetado manual en `links.json` (27 casos es abarcable); N2/N3 como ayuda, no como verdad |
| Licencias de las fuentes públicas | Nivel BRONZE y uso local; publicar solo métricas agregadas |
| Validadores con falsos positivos | Cada filtro, documentado y con prueba; muestra revisada a mano |
| Pocos evaluadores humanos | Informar α y el intervalo de confianza; presentar el validador C como estudio piloto |

## Fuentes consultadas

- Biblioteca UPV, *AENORmás — Acceso*: https://upv-es.libguides.com/aenormas/acceso
- Wiki UPV, *¿Cómo acceder a las Normas UNE?*: https://wiki.upv.es/confluence/spaces/FPC/pages/195854402
- Autodesk, *Inventor Sample Files*: https://www.autodesk.com/support/technical/article/caas/tsarticles/ts/3gnm93P9sPAWE6vndk7fjq.html (la página no se pudo leer de forma automática; la licencia debe leerla el autor)
- Autodesk, *How to get sample models for Inventor*: https://www.autodesk.com/support/technical/article/caas/sfdcarticles/sfdcarticles/How-to-get-sample-models-for-Inventor.html
- *Krippendorff's alpha* (definición e interpretación): https://en.wikipedia.org/wiki/Krippendorff's_alpha
- *K-Alpha Calculator – Krippendorff's Alpha Calculator* (MethodsX, ScienceDirect): https://www.sciencedirect.com/science/article/pii/S2215016123005411
- Código reutilizado de 3DDescomposer:
  - `cad/src/Core/Validation/*`;
  - `cad/src/Core/Drafting/DocumentComparator.cs`, `LayoutComparator.cs`;
  - `cad/src/Core/Dimensioning/DimensioningDna.cs`;
  - `cad/src/Core/Draftsman/DecisionComparator.cs`;
  - `cad/src/Core/Calibration/SimilarityEngine.cs`, `FeatureExtractor.cs`;
  - `cad/src/Inventor/Quality/DrawingQualityAnalyzer.cs`.
