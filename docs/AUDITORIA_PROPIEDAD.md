# Auditoría de propiedad y licencias del producto

**Fecha:** 2026-10-08, actualizada el 2026-10-19 · **Objetivo:** que lo que se venda sea **100 % del autor**: código, modelos y datos propios, y dependencias que no impongan obligaciones a un producto comercial. Es un inventario técnico, no un dictamen jurídico. Antes de vender conviene que lo revise un asesor y comprobar la normativa de la UPV sobre el TFG (duda 15 del tutor).

## Resumen

| Bloque | Estado | Acción |
|---|---|---|
| Código propio del TFG: generador, lectores, intenciones, complemento, informes, estilo y aprendizaje automático | ✅ Del autor | — |
| Código reutilizado de 3DDescomposer: 7 componentes, unas 7.500 líneas. **Desde E-069 el producto no usa ninguno**: se compila sin `cad/src` (`Construir-Producto.ps1`) y solo la investigación del TFG los usa | ⚠️ Del autor según CLAUDE.md, pero lleva **criterios y números medidos en los planos de la empresa** (176 y 227 planos de su delineante) | Confirmar por escrito su titularidad y **sustituirlo por código propio** (plan abajo) |
| Resto de 3DDescomposer (App, Infrastructure, calibración, minería de decisiones, herramientas y documentación…) | No lo usaba nada | ✅ **Eliminado del repositorio (E-070)**; queda en el historial de git |
| Modelos de aprendizaje automático | ✅ Entrenados solo con datos propios (piezas sintéticas, genéricas, chapas) | — |
| Datos de terceros (`dataset/externo`: Precious Plastic, Leister, Autodesk, NIST) | Para evaluar en el TFG. Desde el 2026-10-24, los que tienen licencia que permite el uso comercial (NIST, dominio público; piezas propias de Precious Plastic, CC BY-SA 4.0) sirven también para probar el producto y para demostraciones | Anotar `uso_comercial` en cada `fichas.json`; atribución y, con CC BY-SA, la misma licencia en lo que se derive. Nunca Autodesk, Leister ni modelos de catálogos de proveedores. No se incluyen en el paquete del producto |
| Planos generados hasta hoy | Hechos con la **licencia educativa** de Inventor | No usarlos como material comercial; regenerarlos con una licencia comercial |
| Dependencias Python del producto | ✅ Permisivas (BSD, MIT, Apache) | — |
| PyMuPDF (AGPL-3.0) | Solo en scripts de validación del TFG | No incluirla nunca en el producto |
| Licencia de Inventor | Educativa: solo para el TFG | Licencia comercial para desarrollar y hacer demostraciones; en el cliente, la suya |
| Licencia de uso del producto (E-096) | ✅ Mecanismo propio: licencia firmada con ECDSA (criptografía de .NET, sin dependencias nuevas) y prueba de 30 días. La clave privada está fuera del repositorio (`%USERPROFILE%\.planos-tfg`) | Copia de seguridad de la clave (P5); términos de la licencia con el asesor (A14) |
| Protección del código (E-099) | Sin ofuscar: el .NET se puede descompilar. La única opción gratuita evaluada es Obfuscar (MIT), una herramienta de compilación que no se distribuye | Decisión del autor (A16, `docs/producto/PROTECCION_CODIGO.md`) |

## 1. Código

### 1.1 Propio del TFG (✅)

- `cad/tools/SyntheticGen`: generador de las cinco familias, lectores (`Lector*.cs`), plano de piezas leídas (`PlanoPieza.cs`), piezas aleatorias y genéricas, descriptores de caras, etiquetado.
- `cad/tools/SyntheticGen.Intenciones`: capa de intención, plan de vistas, `Colocador`, perfil de estilo.
- `cad/tools/SyntheticGen.AddIn`: complemento de Inventor.
- `cad/tools/Licencias`: herramienta del autor para crear las claves y emitir las licencias (no se distribuye).
- `src/drawing_ai`: informe de justificación, aprendizaje del estilo, reconocimiento de elementos y su confianza.
- `scripts/` y `tests/`.

### 1.2 Reutilizado de 3DDescomposer y usado por el producto (⚠️)

El generador llama a estos componentes de `cad/src` (bibliotecas `InventorDrawingAutomation.Core` e `InventorDrawingAutomation.Inventor`):

| Componente | Archivo | Líneas | Para qué lo usa el producto | Marcas de calibración con el corpus del delineante |
|---|---|---|---|---|
| `DimensionLayoutOptimizer` | `Core/Layout/DimensionLayoutOptimizer.cs` | 976 | Colocación global de las cotas (`Pipeline.Optimizar`) | 11 |
| `DrawingLayoutHelpers.ReadViewObstacles` y `ApplyDimensionArrangement` | `Inventor/DrawingLayoutHelpers.cs` | 4.506 | Leer la geometría de las vistas como obstáculos; aplicar la colocación | 38 |
| `DrawingQualityAnalyzer` y `QualityChecks` | `Inventor/Quality/` | 1.071 + | QA de cada plano (puntuación) | 4 |
| `SnapshotReader` | `Inventor/SnapshotReader.cs` | 432 | Leer las cotas de una hoja (QA, huella, estilo) | 0 |
| `FeatureExtractor` | `Core/Calibration/FeatureExtractor.cs` | 464 | Huella del plano (aprendizaje del estilo, V6) | 6 |
| `DrawingFeatureReader` | `Inventor/DrawingFeatureReader.cs` | 123 | QA por lotes (`--qa`) | 3 |

Las «marcas» son comentarios que dicen de dónde sale un criterio o un número: «medido en el corpus del delineante», «los 176 planos del delineante», «entrenamiento contra los 227 del delineante», «generador calibrado». Son conocimiento derivado de planos de la empresa con la que se hizo 3DDescomposer. CLAUDE.md ya prohíbe reutilizar sus datos y sus valores calibrados sin revisarlos. El TFG no usa la configuración calibrada del optimizador (`ComputeDimensionArrangement`): le pasa los parámetros de su propia `NormaDibujo`. Pero el optimizador y los ayudantes de colocación siguen llevando dentro esos criterios.

**Dos tipos de código reutilizado:**

- **(a) Utilidades genéricas sin conocimiento de la empresa:** cajas y segmentos (`LayoutBox`, `LayoutSegment`, `SheetGeometry`), lectura de la geometría de las vistas (`ReadViewObstacles`, `CurveObstacles`), forma dibujada de una cota (`TryGetDimensionShape`), lectura de la hoja (`SnapshotReader`), aplicación de posiciones (`ApplyDimensionArrangement`) y el extractor de rasgos (`FeatureExtractor`). Sus comentarios citan al delineante porque se comparaba con sus planos, pero no llevan números suyos. Son del autor si 3DDescomposer lo es.
- **(b) Componentes con criterios medidos en los planos de la empresa:**
  - los términos de coste del optimizador (`DimensionLayoutOptimizer`: «jerarquía del delineante», «profundidad de confort»…);
  - los criterios de composición de `DrawingLayoutHelpers.cs` (el producto solo usa dos funciones genéricas de ese archivo);
  - probablemente, las reglas «profesionales» del QA (PRO-01 a PRO-07, `QualityProfessionalRules`), estudiadas sobre la práctica del delineante.

El aprendizaje del estilo del producto solo lee el bloque `estilo` de la huella, que es código propio (E-043): no necesita el `FeatureExtractor`.

**Dos riesgos distintos:**

1. **Titularidad del código de 3DDescomposer.** CLAUDE.md dice que es del autor. Si se escribió dentro de una relación con esa empresa (contrato, prácticas, encargo), su titular podría ser la empresa. Conviene confirmarlo por escrito.
2. **Conocimiento derivado de los planos de la empresa**, aunque el código sea del autor. Aunque no se copie ningún plano, los números y criterios calibrados con ellos se derivan de sus datos.

### 1.3 Reutilizado y no usado

✅ **Eliminado del repositorio (E-070).** `cad/src/App`, `cad/src/Infrastructure` (con ClosedXML, MIT, y una compilación propia de PdfPig, Apache-2.0), `cad/src/Core.Tests`, la solución `InventorDrawingAutomation.sln`, 154 archivos de `Core` e `Inventor` (calibración, minería de decisiones, `VirtualDrafter`…), sus herramientas de `cad/tools` (calibración contra el delineante, corridas, partición de su corpus) y su documentación (`docs/legacy_3ddescomposer`). En `cad/src` quedan solo los 90 archivos de `Core` e `Inventor` que usan las herramientas de investigación del TFG (`Investigacion.cs`, `Huella.cs`, `Qa.cs`); el producto no los compila. Tras la depuración, el QA reutilizado y la huella miden igual que antes (20 y 10 planos comprobados).

## 2. Datos y modelos

- **Reconocimiento de elementos (V9):** entrenado solo con piezas propias: las 240 sintéticas, 400 genéricas, 200 chapas y 300 aleatorias. Las piezas de Precious Plastic y Leister solo se usaron para **evaluar** (E-063, E-064).
- **Perfil de estilo (V6):** se aprende de los planos del cliente. Los perfiles de ejemplo (`cad/perfiles/`) son propios.
- **Catálogo de reglas:** cita las normas UNE por su número; no reproduce su texto. Al contrastar las reglas con AENORmás (tarea A4), se anota el apartado, nunca el texto de la norma.
- **Datos de terceros (`dataset/externo`):** para la investigación del TFG. Están fuera de git y no van en el paquete del producto. Desde el 2026-10-24 (decisión del autor), los que tienen licencia que permite el uso comercial, anotada en su `fichas.json` (`uso_comercial`), sirven también para probar el producto y para demostraciones, con su atribución: hoy, el NIST (dominio público) y las piezas propias de Precious Plastic (CC BY-SA 4.0: lo que se derive de ellas, como un plano generado que se enseñe, va con la misma licencia). El resto (Autodesk, Leister, Model Mania, TraceParts y los modelos de catálogos de proveedores dentro de conjuntos abiertos) sigue siendo solo para investigar, igual que los resultados por pieza que salen de ellos.
- **Planos generados:** el dataset y los planos de prueba se hicieron con la licencia educativa de Inventor. Sirven para el TFG; para vender, el material de demostración se regenera con una licencia comercial.

## 3. Dependencias

| Paquete | Versión | Licencia | ¿En el producto? |
|---|---|---|---|
| numpy | 2.4.6 | BSD-3-Clause y compatibles | Sí (aprendizaje automático) |
| pandas | 3.0.6 | BSD-3-Clause | Sí |
| pyarrow | 25.0.1 | Apache-2.0 | Sí (lo usa pandas) |
| scikit-learn | 1.9.1 | BSD-3-Clause | Sí |
| xgboost | 3.2.0 | Apache-2.0 | Solo en los modelos de la fase 6 (TFG) |
| scipy, joblib, threadpoolctl | — | BSD | Sí (las usa scikit-learn; joblib también lo usa el reconocimiento para guardar y cargar modelos, E-113) |
| matplotlib, pillow | — | PSF / MIT-CMU | Solo figuras del TFG |
| openpyxl | 3.1.5 | MIT | Solo validación del TFG |
| jsonschema, pytest | — | MIT | Solo pruebas |
| **PyMuPDF** | 1.28.2 | **AGPL-3.0 o licencia comercial de Artifex** | **No:** solo scripts de validación de referencias externas. No incluirlo nunca en el producto |
| Python, distribución embebible para Windows (`python\runtime`, P4) | 3.14.8 | PSF License v2; el `LICENSE.txt` del zip añade las condiciones del código redistribuible de Microsoft que lleva la versión para Windows y los avisos de bzip2, libffi y Zstandard | Sí (intérprete de los informes). Permite redistribuirlo. Para el asesor (A14): el zip trae también OpenSSL (Apache-2.0) y SQLite (dominio público), cuyos avisos no están en ese `LICENSE.txt`, y las condiciones de Microsoft piden que la licencia de uso del producto (P5) proteja ese código al menos como las suyas |
| Autodesk.Inventor.Interop | Inventor 2027 | Kit de Autodesk; no se redistribuye | No: la aporta la instalación de Inventor del cliente. Desde E-088 el paquete no la lleva (la compilación del producto falla si entra cualquier `Autodesk.*.dll`); el complemento usa la que carga Inventor y la consola la busca en la instalación |
| docx (Node) | — | MIT | Solo para generar la documentación |

## 4. Autodesk

- **Licencia educativa:** solo para el TFG. Para desarrollar el producto y hacer demostraciones comerciales hace falta una licencia comercial. Los clientes usan la suya.
- **Plantillas** (`Standard (mm).ipt`, `ISO.idw`): se usan las de la instalación de Inventor del cliente; no se distribuyen. El perfil de estilo admite la plantilla propia de cada empresa.
- **Muestras de Autodesk:** solo uso personal no comercial (E-037). Lo que se deriva de ellas queda en local.

## 5. Otros puntos para el asesor

- **Asistente de IA:** el código y la documentación se han escrito con un asistente de programación con IA (Claude). Los términos de Anthropic tratan la titularidad de lo generado; conviene revisarlos para el plan concreto del autor, junto con lo que diga la UPV sobre su declaración en el TFG (duda 14).
- **TFG y UPV:** comprobar si la normativa del TFG o el depósito obligan a publicar código o datos y si conviene un periodo de confidencialidad (duda 15).

## 6. Plan para que el producto sea 100 % propio

1. **Confirmar por escrito la titularidad de 3DDescomposer.** Como mínimo, que no se hizo por encargo ni dentro de un contrato con la empresa de los planos. Es tarea del autor.
2. **Prescindir del optimizador reutilizado.** A/B de los 240 planos con `--sin-optimizador` (E-067):
   - bridas, casquillos y escuadras salen iguales;
   - ejes, de 99,3 a 98,8, y placas, de 99,5 a 97,8, por cruces de líneas cuando las series X e Y se encuentran en una esquina. El optimizador los evitaba metiendo las cotas cortas dentro de la pieza.

   ✅ **Hecho (E-068).** Esquina teórica en las placas con radio, resolución de cruces propia en el `Medidor` y reparación más robusta. Medido con el mismo QA en 280 planos: v1.0 97,2, colocación propia 99,3 (0 planos peor). El complemento usa ya solo la colocación propia. El optimizador queda en el repositorio para reproducir v1.0, pero el producto no lo usa.
3. ✅ **Hecho de otra forma (E-069): reescritas con código propio** en `Planos.Geometria` y `LectorHoja`, con el mismo comportamiento (A/B de 280 planos idénticos). El plan original era una biblioteca mínima con las utilidades genéricas del tipo (a) que se usan: cajas y segmentos, obstáculos de las vistas, forma de las cotas y aplicación de posiciones. La forma de las cotas debe tomar los anclajes de las auxiliares dibujadas: el lector reutilizado tenía dos fallos con las intenciones, corregidos en E-068. Así `DrawingLayoutHelpers.cs` (con los criterios de la empresa) sale entero del producto. Si la titularidad de 3DDescomposer no queda clara, se reescriben también estas utilidades (son geometría genérica, unos cientos de líneas).
4. ✅ **QA del producto propio (E-069):** `Control.cs`, que coincide con el QA reutilizado en los 280 planos. El `DrawingQualityAnalyzer` (con las reglas PRO) puede quedarse como herramienta interna de validación del TFG. Al cliente se le entrega el control propio: reglas duras del `Medidor`, cotas comprobadas en el modelo e informe de justificación.
5. ✅ **Huella para el aprendizaje del estilo (E-069):** `EstiloPlano.cs` (`--estilo`), con el mismo perfil aprendido. en el producto, solo el bloque `estilo` (código propio), sin `SnapshotReader.Read` ni el `FeatureExtractor`.
6. ✅ **Paquete del producto aparte del repositorio del TFG (E-069, E-071).** `cad/tools/Construir-Producto.ps1` deja en `dist/producto` el complemento, compilado sin `cad/src`, y la parte Python (`scripts/construir_paquete_python.py`): informe de justificación, aprendizaje del estilo (`aprender_perfil.py`) y reconocimiento de elementos, sin la validación del TFG, sin PyMuPDF y sin datos de terceros, comprobado al montarlo. Dependencias de terceros: numpy, pandas y scikit-learn (BSD-3), solo para el reconocimiento. No se entrega ningún modelo entrenado: el reconocimiento se entrena con datos propios (piezas sintéticas, genéricas y chapas); las piezas reales solo se usan para evaluar. La interop `Autodesk.Inventor.Interop.dll` es de Autodesk y no se distribuye (E-088): el complemento carga y funciona sin ella, con la de Inventor.
   - entra: `SyntheticGen` (sin herramientas de investigación), `SyntheticGen.Intenciones`, el complemento, `src/drawing_ai/{informes,estilo,ml}` y los modelos entrenados con datos propios;
   - no entra: `dataset/externo`, los experimentos con datos de terceros, los scripts de validación (PyMuPDF) ni el resto de 3DDescomposer.
7. **Licencia comercial de Inventor** antes de la primera demostración comercial, y regenerar con ella el material de demostración.
8. **Vender el complemento** (2026-10-09): condiciones y tareas P1 a P8 en `docs/PLAN_COMERCIAL.md`, «Vender un complemento de Inventor». Para la revisión legal: el acuerdo de publicación de la tienda de Autodesk, las condiciones de uso de su API y el uso de la marca.
