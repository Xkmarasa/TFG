# Análisis: especificación de acotación frente al generador sintético

**Documento analizado:** [REGLAS_ACOTACION_Y_COMPOSICION_PLANOS.md](REGLAS_ACOTACION_Y_COMPOSICION_PLANOS.md) (v1.0, en adelante «la especificación»).
**Objeto analizado:** `cad/tools/SyntheticGen` v0.7 y sus 240 planos (`dataset/synthetic`).
**Fecha:** 2026-09-29.
**Método:**

1. Revisión regla a regla contra el código del generador y los planos generados.
2. Medición automática de las 240 hojas con el extractor de métricas de 3DDescomposer (`SyntheticGen --qa` → `dataset/synthetic/qa_metricas.csv`).
3. Recuento de cotas por regla (`dataset/synthetic/ESTADISTICAS.md`).

Leyenda:

- ✅ cumple;
- 🟡 cumple en parte;
- ❌ no cumple;
- ➖ no aplica al alcance actual.

---

## 1. Conclusión general

El generador **acierta en «qué acotar»** en su alcance:

- vistas naturales;
- diámetros con Ø;
- series en paralelo desde una referencia;
- agrupación N×;
- roscas designadas;
- profundidades en corte;
- ajustes solo en superficies funcionales.

**Falla sobre todo en la arquitectura y en el «cómo colocar»**, que es precisamente lo que la especificación considera obligatorio separar:

- **no existe la capa de `DimensionIntent`** (§4): cada familia crea la cota directamente en Inventor y la registra *después*;
- **no hay clasificación P0–P3** (§5) ni orden de colocación por prioridad (§45, §81);
- **no hay motor de resolución de conflictos** (§46) ni función de coste (§47): las posiciones son heurísticas fijas por familia;
- **no hay zonas de exclusión** (§19) ni parámetros de espaciado configurables (§12, §63);
- el registro de cada cota (`pieza.json`) **no guarda la posición** en la hoja (§58–59, §83), así que todavía no sirve para aprender *dónde* se coloca una cota.

Esto encaja con el diagnóstico del plan del TFG: el generador sirve como **baseline de reglas** y como **fuente de pares cota↔feature (N1)**, pero no como sistema final. La especificación describe bien la arquitectura objetivo. Buena parte de sus piezas **ya existen en 3DDescomposer** (`DimensionPlanner`, `ViewAuthorityEngine`, `DimensionLayoutOptimizer`, `DrawingQualityAnalyzer`) y el generador actual **no las usa**.

---

## 2. Aviso de conflicto con decisiones del proyecto

- **§56 («Los 227 conjuntos de referencia deben utilizarse como ReferenceBank»)** contradice la decisión registrada en la bitácora E-004. Esos 227 planos pertenecen a la empresa del proyecto previo y **no se usan en el TFG** (ni ellos ni sus datos derivados). En el contexto del TFG, el `ReferenceBank` debe construirse con planos propios, públicos con licencia compatible o de una empresa colaboradora con autorización escrita.
- **§79** se refiere a la arquitectura de 3DDescomposer (`PartDimensionPipeline`). Es compatible con el plan: se reutiliza el **código**, no los datos.

---

## 3. Evaluación regla a regla

### 3.1 Arquitectura e intención (§3–§5, §76–§85)

| § | Regla | Estado | Evidencia / hueco |
|---|---|---|---|
| 3 | Separar «qué acotar» de «cómo presentarlo» | ❌ → **✅ v1.0** | *v0.7:* la decisión, la vista y la posición se tomaban en la misma línea (`k.Linear(id, vista, k.P(x, y), …)`). *v1.0:* capas intención → plan de vistas → asignación → colocación → creación → optimizador → QA (`docs/criterios_acotacion_sinteticos.md`, arquitectura v1.0). Placas completas; en las otras familias la colocación sigue en el builder (etapa 2) |
| 4 | `DimensionIntent` antes de crear la cota | ❌ → **✅ v1.0** | `DimensionIntent` (feature, valor, tipo, prioridad, regla, fuente, vistas admisibles por preferencia, serie y referencia, alternativa, lado, fila, estado y motivo), derivado de los parámetros **antes** de abrir el plano, en las 5 familias. La prueba de equivalencia lo verifica con las 240 piezas v0.9 |
| 5 | Clasificación P0–P3 | ❌ → **✅** | v0.8 la registraba después; desde v1.0 la fija la intención (`Clasificacion`) y es el peso del optimizador |
| 76–78 | View / Dimension / Composition Authority | ❌ → **🟡 v1.0** | Plan de vistas **derivado de las intenciones** (§32) y `AsignadorVistas` (vista natural, otra admisible, alternativa o rechazo). No se ha reutilizado `ViewAuthorityEngine`: sus reglas se calibraron con los planos de la empresa previa |
| 82 | Estados Candidate → Accepted → Placed → Validated | 🟡 → **✅ v1.0** | Ciclo completo por intención, con historial; rechazo con motivo cuando no hay vista admisible ni alternativa o cuando la geometría no se resuelve |
| 83–85 | Registro de decisiones, explicabilidad, trazabilidad | 🟡 | ✅ feature, regla y norma por cota (enlace N1 CAD → cota). ❌ falta la zona o capa de colocación y la posición |

### 3.2 Vistas (§6–§8, §32–§34)

| § | Regla | Estado | Evidencia / hueco |
|---|---|---|---|
| 6 | Vista principal = posición funcional o de fabricación | ✅ | Eje horizontal (torno), brida circular, placa por la cara taladrada, escuadra por el perfil L, casquillo en corte longitudinal |
| 7–8 | Cada característica en su vista natural | 🟡 | ✅ taladros de placa y brida acotados donde son círculos; chavetero: ancho y profundidad en el corte. ❌ **casquillo: el Ø del taladro de engrase (C7) se acota en el corte, donde el taladro aparece como dos líneas** (E04); ninguna vista lo muestra como círculo |
| 32 | Sección solo si aporta información | 🟡 | ✅ justificada en ejes con chavetero, bridas (cubo y agujero) y casquillos. ❌ **placas con solo agujero central pasante**: el corte A-A no aporta nada que no se vea en planta (`PlacaDrawing.cs:50`, `conCorte = CajeraL != null \|\| DCentral != null`) |
| 33–34 | Vistas auxiliares y detalles cuando hagan falta | ➖/❌ | No se generan detalles. En escalas 1:2 los radios R0,5–R1 y las ranuras DIN 471 (m = 1,1–2,15 mm) quedan muy pequeños: serían candidatos a **detalle ampliado** (§34) |

### 3.3 Colocación y legibilidad (§9–§23, §42–§47)

| § | Regla | Estado | Evidencia / hueco |
|---|---|---|---|
| 9, 17 | Sin cotas sobre geometría compleja; líneas auxiliares cortas | 🟡 | ❌ En placas, las cotas verticales de situación (serie Y, a la derecha) sacan líneas auxiliares desde los centros de los taladros de la **columna izquierda** que atraviesan toda la placa y cruzan los demás taladros. Convendría referir la serie Y a la columna más cercana al lado de la cota |
| 10 | Horizontales preferentemente debajo | 🟡 | Las series horizontales de ejes y placas van **encima** de la vista. La especificación lo admite si abajo está ocupado, pero no es el caso: es una decisión fija |
| 11 | Capas por distancia (feature → entre features → generales) | ✅ | Series ordenadas de menor a mayor, con la total como última fila (capa exterior) |
| 12, 63 | Separaciones configurables | ❌ | Valores fijos en el código (1,2 cm de primera fila y 0,8 cm entre filas) en vez de un `DrawingStandard` |
| 13–15 | Agrupación paralela, cadenas solo con lógica, referencia común | ✅ | Todas las series son en paralelo desde una referencia; no se usan cadenas |
| 16, 20 | Sin cruces ni solapes de texto | 🟡 | Ver §4 (métricas). Solapes conocidos: etiqueta de la línea de corte («A / .B3», con la referencia de zona de la plantilla) junto a cotas; Ø h6 junto a R1 en tramos cortos |
| 18–19 | No invadir otras vistas; zonas de exclusión | 🟡 | Se reserva hueco con aritmética fija por familia, sin zonas de exclusión explícitas ni comprobación |
| 22–23 | Flechas; interior frente a exterior | 🟡 | Los Ø de los ejes se acotan **dentro** de la pieza (válido si hay espacio, §23). En tramos cortos o a 1:2 compiten con los radios |
| 44 | Espacio entre vistas para cotas | 🟡 | Hueco fijo de 2,6–3 cm sin tener en cuenta el número real de filas |
| 45–47 | Orden P0 → P3, resolución de conflictos, función de coste | ❌ | El orden de creación es por tipo de feature. No hay resolución automática de conflictos: los solapes se corrigieron **a mano** en el código (bitácora E-014 a E-016). 3DDescomposer tiene `DimensionLayoutOptimizer` (función de coste) sin usar aquí |

### 3.4 Features concretas (§25–§31, §67–§70)

| § | Regla | Estado | Evidencia / hueco |
|---|---|---|---|
| 25 | Taladros agrupados N× Ø | ✅ | «6× Ø11 pasante», «6× M6-6H pasante», «N× Ø pasante» en las escuadras |
| 26 | Patrón circular: N× Ø + Ø primitivo + centro + ángulo | 🟡 | ✅ línea de centros y Ø primitivo. ❌ el ángulo inicial va como texto en la nota («a 30° del eje horizontal») en vez de como cota angular |
| 27 | Radios junto al arco y en vista circular | ✅ | R en el rincón o esquina; 4× R en placas y cajeras |
| 29 | Chaflanes iguales agrupados | 🟡 | ✅ casquillo «(ext. e int.)». ❌ ejes: dos notas iguales «1×45°» separadas en lugar de «2× 1×45°» (`EjeDrawing.cs:125-126`) |
| 30 | Roscas: tipo, tamaño, clase, pasante o profundidad | ✅ | M20-6g, M6-6H pasante; rosca cosmética y, desde v0.7, taladro roscado nativo |
| 31 | Profundidades en sección o llamada | ✅ | Chavetero (d − t1) y cajera en corte; cajeado de brida en llamada |
| 35 | Dimensiones generales con jerarquía propia | ✅ | Longitud total, L×W×t, Ø ext, B, L del casquillo, siempre en la capa exterior |
| 36–37 | Evitar cotas deducibles; grafo de redundancia | 🟡 | ✅ sin cadenas cerradas; altura del cubo deducida. 🟡 **escuadra**: la situación en Z de los taladros se acota en planta (Z1..) y otra vez en la lateral (W1..) con el mismo valor. Son features distintas, pero una sola cota con referencia común bastaría. ❌ no existe grafo de dependencias |
| 38 | Tolerancias según la función | ✅ | h6 en asientos, H7 en agujeros, Ra 0,8/1,6 funcionales, general ISO 2768-m |
| 39–40 | Datums funcionales | 🟡 | Las referencias (cara izquierda del eje, esquina de la placa) se eligen **por comodidad geométrica**, justo lo que §39 desaconseja. Sin datums GD&T (fuera del MVP) |
| 68–70 | Simetría y patrones | ❌ | Las rejillas de placa simétricas se acotan desde la esquina y no desde el eje de simetría. Las columnas equiespaciadas se acotan una a una en vez de como patrón («3× 55 (=165)») |
| 67 | Casos cubiertos | 🟡 | Sí: Shaft/SteppedShaft, Flange, Plate, LBracket, Tube (casquillo), Hole, HolePattern, Thread, Counterbore, Keyway, Pocket, Fillet, Chamfer, BearingSeat. No: SheetMetal, Weldment, UBracket, Countersink, Slot, Boss, Taper, Cone, Symmetric/Mirror |

### 3.5 QA, aprendizaje y trazabilidad (§48–§62, §72, §86–§91)

| § | Regla | Estado | Evidencia / hueco |
|---|---|---|---|
| 48–50 | Restricciones duras y blandas; puntuaciones separadas; errores críticos | 🟡 | ✅ «Correctness» por cota (autovalidación: WrongDiameter/WrongDepth detectables). ❌ no hay Completeness (¿toda feature tiene tamaño **y** posición?), Legibility ni Composition scores en el generador |
| 52–53 | Grafo CAD ↔ intención ↔ cota; MissingFunctionalDimension | 🟡 | `pieza.json` enlaza cada cota con su feature (N1), la base para §53. Falta la comprobación inversa: para cada feature, ¿están tamaño, posición X y posición Y? |
| 58–59 | Métricas por cota y coordenadas relativas | ❌ | `pieza.json` **no guarda posición** (ni absoluta ni relativa a la vista), así que no se puede aprender distribución. Se puede añadir desde `DimRecord` (TextOrigin, caja de la vista) |
| 61–62 | Consistencia en el plano y entre planos | ✅ | Mismo generador, estilos y plantilla para todo el dataset |
| 71 | Driving / Reference / Inspection | 🟡 | Todas son de fabricación (driving). No se marca ninguna de referencia |
| 72 | QA visual automático | 🟡 | `--qa` mide cruces y solapes (§4); faltan cotas duplicadas y features sin cota |
| 91 | `RuleSource` por regla | 🟡 | El campo `Norma` de cada cota cita una norma ISO/UNE, pero las reglas son **heurísticas basadas en principios** de esas normas, sin contrastar con el texto oficial. Conviene añadir `RuleSource = Heuristic(ISO-based, unverified)` para no presentar como normativo lo que no se ha verificado |

---

## 4. Métricas medidas sobre los 240 planos

*(Extractor de 3DDescomposer; datos en `dataset/synthetic/qa_metricas.csv`.)*

El extractor mide solo las **cotas generales** de Inventor (no las notas con directriz ni los símbolos de rugosidad), así que `cotas` es menor que el recuento de `pieza.json`.

| Familia | Planos | Cotas/plano (media / máx.) | Cruces de líneas de cota (§16) | Planos con solape de texto (§20) | Separación mínima entre textos (media, mm) | Ocupación de vistas (media %) |
|---|---|---|---|---|---|---|
| Ejes | 50 | 13,7 / 21 | 0 | **19** (1–2 solapes) | 5,3 | 6,2 |
| Bridas | 50 | 4,9 / 6 | 0 | 0 | 13,8 | 13,6 |
| Casquillos | 20 | 5,2 / 7 | 0 | 0 | 22,1 | 9,8 |
| Placas | 80 | 10,5 / 16 | 0 | 0 | 4,3 | 10,7 |
| Escuadras | 40 | 12,2 / 15 | 0 | 0 | 5,0 | 9,0 |
| **Total** | **240** | | **0** ✅ hecho | **19 (7,9 %)** | | |

Lectura:

- **§16 (cruces): se cumple en los 240 planos.**
- **§20 (solapes de texto): falla en 19 ejes, 18 de ellos con chavetero** (18 de los 32 ejes con chavetero, un 56 %). El tramo del chavetero concentra la cota Ø con ajuste, la línea de corte y su etiqueta, las cotas de longitud y situación del chavetero y el radio. Es la regla dura más incumplida (§48: «solapamiento crítico») y la primera que hay que corregir en el generador.
- **Separación mínima < 2 mm en 7 planos**: textos muy próximos sin llegar a solaparse (§12).
- **§73–74 (equilibrio y espacio vacío)**: la ocupación de vistas es baja (6–14 % de la zona útil). Encaja con el hallazgo de escalas conservadoras: 37 de 40 escuadras y 39 de 80 placas salen a 1:2. En muchos casos una escala 1:1 recolocando vistas mejoraría la legibilidad sin salirse del A3.

> Las versiones antiguas que Inventor guarda en carpetas `OldVersions` en cada regeneración (1.033 planos, ~396 MB en total en `dataset/synthetic`) se han excluido de la medición.

---

### Resultado tras v0.8 (acciones 0–2 aplicadas, 2026-09-29)

| Métrica | v0.7 | v0.8 |
|---|---|---|
| Planos con solape de texto (§20) | 19 | **0** |
| Planos con cruces de líneas de cota (§16) | 0 | 0 |
| Planos con separación mínima < 2 mm (§12) | 7 | 1 (PLA-S-0075) |
| Cotas con posición, zona y vista registradas (§58–59) | 0 | **todas** |
| Cotas con prioridad P0–P3 y fuente de regla (§5, §91) | 0 | **todas** |

### Resultado tras v0.9 (acciones 3 y 4, 2026-09-29)

| Métrica | v0.8 | v0.9 |
|---|---|---|
| Planos con solape / cruces | 0 / 0 | 0 / 0 |
| Planos con separación mínima < 2 mm | 1 | 2 (CAS-S-0020, PLA-S-0075) |
| Planos completos (todas las intenciones del modelo cubiertas, §53) | 229 (medido al crear la comprobación) | **240** |
| Intenciones sin cubrir (P0) | 11 (situación X del agujero central en placas) | **0** |
| Ø de taladro radial acotado en una vista donde es línea (E04) | 7 casquillos | **0** |
| Cortes que no aportan información (§32) | 34 placas | **0** |

### Resultado tras v1.0 (acción 5, 2026-09-30; placas)

Medido con el analizador de calidad de 3DDescomposer, las mismas semillas y el filtro de falsos positivos documentado en `docs/VALIDACION_TRES_NIVELES.md` §5. El QA propio de las tablas anteriores no detectaba estas incidencias.

| Métrica (80 placas) | v0.9 | v1.0 |
|---|---|---|
| Puntuación media | 95,1 | 99,3 |
| Planos con texto sobre geometría | 49 | 9 |
| Planos con cruces de líneas de cota | 48 | 5 |
| Planos mejor / igual / peor | — | 52 / 28 / 0 |

**Las 240 piezas (2026-10-06, final).** Incluye la regla R-G3 completa (con líneas de corte y sus etiquetas), el texto de Ø y radios horizontal, la composición por escala y los Ø de las bridas en el corte. Las dos versiones están re-medidas con el mismo QA.

| Familia | v0.9 | v1.0 | Mejor / igual / peor |
|---|---|---|---|
| Placas | 88,4 | 99,5 | 52 / 28 / 0 |
| Ejes | 90,9 | 99,3 | 47 / 3 / 0 |
| Bridas | 90,1 | 99,9 | 50 / 0 / 0 |
| Casquillos | 95,7 | 100,0 | 14 / 6 / 0 |
| Escuadras | 99,2 | 99,2 | 0 / 40 / 0 |

Planos con número sobre líneas u otros elementos (R-G3): de 110 a 5. Texto sobre geometría: de 102 a 0. Cruces (§16): de 130 a 28. Escalas (§73–74): 18 placas pasan de 1:2 a 1:1.

## 5. Acciones propuestas (priorizadas)

| Prioridad | Acción | Reglas | Esfuerzo |
|---|---|---|---|
| **1** ✅ hecho | Guardar en `pieza.json` la **posición** de cada cota (texto y línea, absoluta y relativa a su vista) y la vista con su caja | §58–59, §83, §86 | Bajo |
| **2** ✅ hecho | Añadir `RuleSource` y `Priority` (P0–P3) a cada registro; marcar las normas como «basado en», no como cumplimiento verificado | §5, §91 | Bajo |
| **0** | **Eliminar los solapes de texto en ejes con chavetero** (19 planos; restricción dura §20/§48) | §20, §48 | Bajo-medio |
| **3** ✅ hecho | Corregir los incumplimientos concretos: Ø del engrase en una vista donde sea círculo; sin corte en placas con solo agujero pasante; «2× c×45°» en ejes; serie Y de placas desde la columna cercana; ángulo del patrón como cota | §7, §17, §26, §29, §32 | Medio |
| **4** ✅ hecho | Comprobación de completitud: cada feature del modelo con tamaño + posición → `MissingFunctionalDimension` | §50, §53 | Medio |
| **5** 🟡 parcial (placas completas; resto en etapa 1) | Separar el generador en `DimensionIntent[]` → asignación de vista → colocación, reutilizando `DimensionLayoutOptimizer` y `DrawingQualityAnalyzer` de 3DDescomposer | §3–4, §45–47, §76–80 | Alto (es el núcleo del TFG) |
| **6** ✅ hecho (`NormaDibujo`) | `DrawingStandard` configurable (separaciones, lado preferente de las series) | §12, §63 | Bajo-medio |
| **7** | Nuevas familias y features: avellanados, colisos, chapa, simetrías | §67–70 | Alto |

Las acciones 1, 2 y 4 son las más valiosas para el TFG. Convierten el dataset sintético en datos aprovechables para aprender colocación (§58) y para medir la *Human Correction Rate* con criterio.
