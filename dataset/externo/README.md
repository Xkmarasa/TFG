# Referencias externas (pares 3D ↔ plano)

Separadas de los datos sintéticos (`dataset/synthetic`) y de los humanos del autor. Los archivos de terceros **no se publican** (`.gitignore` ignora todo salvo `*.json` y `*.md`): en el repositorio solo van las fichas (`*/fichas.json`, curadas a mano) y los inventarios (`*/inventario.json`, automáticos).

Uso previsto: evaluar las reglas del generador frente a decisiones humanas reales (validador B), no entrenar. Desde el 2026-10-24 (decisión del autor, `CLAUDE.md`), las fuentes con licencia que permite el uso comercial (columna «Uso comercial» y campo `uso_comercial` de su ficha) sirven también para probar el producto y para demostraciones, con su atribución.

## Fuentes

| Carpeta | Qué es | Cómo se obtuvo | Licencia | Uso comercial | Piezas útiles |
|---|---|---|---|---|---|
| `leister/` | 13 bridas y adaptadores de Leister (STEP + PDF + DXF) | A mano, el autor (web con control antibots) | Del fabricante; no reproducir | No | 12 GOLD-A (179.537 con su DXF: el fabricante no publica el PDF 2D); 107.254 solo plano (no publica el STEP) |
| `traceparts/` | Piloto: Leister 125.316, HepcoMotion BHF 16 y BEF 8, ANR | A mano, el autor (CAPTCHA) | Del fabricante | No | 1 GOLD-A, 2 SILVER-catálogo |
| `nist/` | 11 piezas de prueba MBE PMI (CTC 1-5, FTC 6-11) + STC + HTC, con IPT nativos de Inventor | Zips del NIST bajados por el autor, ordenados por pieza (E-036) | **Dominio público** | Sí | 11 MBD-PMI |
| `nist_mtc/` | Conjunto MTC del NIST (caja, tapa, placa y ventana, con tornillería), en SolidWorks y NX; convertido a Inventor en `inventor/` | Zip de nist.gov, revisado antes de extraerlo (2026-10-24) | **Dominio público** (la tornillería es de McMaster-Carr) | Sí, sin la tornillería | Conjunto .iam que se lee entero, 4 piezas propias |
| `nist_d2mi/` | 6 piezas del proyecto D2MI con plano de fabricación PDF, NX y STEP | Zip de nist.gov, revisado antes de extraerlo (2026-10-24) | **Dominio público** | Sí | 6 GOLD-B (texto en trazos) |
| `preciousplastic/` | Planos y CAD de las máquinas de Precious Plastic (v2.0 y Pro): conjuntos STEP, piezas STEP y planos PDF de montaje y de fabricación | Descarga automática desde GitHub (E-036); el STEP del conjunto de la Shredder Pro se extrajo de su zip el 2026-10-24 | CC BY-SA 4.0 (documentación) y MIT (código) | Sí, las piezas propias, con atribución y CC BY-SA en lo derivado | 104 GOLD-A (78 Shredder Pro + 26 Extrusion Pro, 20 de ellos separados del conjunto en Inventor, E-037) |
| `modelmania/` | 38 planos del concurso SOLIDWORKS Model Mania (2001-2025) | Descarga automática desde el blog (E-036) | Uso no comercial; no reproducir | No | 21 SOLO-PLANO |
| `autodesk/` | Inventor 2022 Sample Files (ipt + idw + dwg) | Descarga manual del autor (2026-10-07; la automática de E-036 se sustituyó porque la web prohíbe la descarga con robots) | Uso personal no comercial; sin modificar ni redistribuir (ni la información derivada) | No | 10 planos de pieza acotados (.ipt + .idw), E-037 |

Detalle de cada una en su `fichas.json`. Inventario y grados automáticos: `python scripts/validacion/inventario_externo.py` → `*/inventario.json` y `experiments/referencias_externas/inventario.md`.

## Grados

| Grado | Qué tiene | Para qué sirve |
|---|---|---|
| **GOLD-A** | Plano ortográfico con valores **y texto extraíble** (PDF vectorial, DXF con DIMENSION o plano nativo IDW/DWG) + 3D del mismo autor | Comparación automática completa: qué se acota, en qué vista y dónde |
| **GOLD-B** | Igual, pero el texto del plano está en trazos o en imagen | Lo mismo tras OCR o transcripción manual |
| **MBD-PMI** | 3D con PMI semántica (STEP AP242): cotas y tolerancias enlazadas a caras; sin plano ortográfico | Qué se acota y se tolera (intención); no vistas ni colocación |
| **SILVER-catálogo** | Plano de catálogo con cotas como letras y tabla | Apoyo; se asigna a mano |
| **SOLO-PLANO** | Plano humano sin 3D | Par tras modelar la pieza en Inventor |
| **SOLO-3D** | Modelo sin plano | Geometría de prueba, no referencia |

## Qué buscar (tipos de archivo necesarios)

Una referencia útil es un **par**: el modelo 3D de una pieza y **su** plano de fabricación, hechos por el mismo autor.

### Imprescindible: el modelo 3D

| Formato | Valor | Motivo |
|---|---|---|
| **STEP** (`.stp`, `.step`; AP203, AP214 o AP242) | ✅ Preferido | Lo lee el lector propio (`referencias_externas.py`) y lo abre Inventor. Comprobar: **un solo sólido**, unidad (mm o pulgada) y que no sea el conjunto entero |
| **STEP AP242 con PMI semántica** | ⭐ Extra | Trae las cotas enlazadas a las caras (equivale al enlace N1 de `pieza.json`) |
| **`.ipt`** (Inventor) | ✅ | Nativo: Inventor 2027 lo migra |
| `.sldprt`, `.catpart`, `.prt` (NX/Creo), `.par`, `.f3d` | ⚠️ | Inventor los importa (AnyCAD); si hay STEP, mejor el STEP |
| IGES, SAT, Parasolid | ⚠️ | Solo si no hay STEP |
| Conjunto (`.iam`, `.sldasm`, STEP de la máquina entera) | ⚠️ | Hay que separar cada pieza en Inventor antes de usarla |
| PDF 3D, malla (STL, OBJ), imágenes del modelo | ❌ | No dan geometría exacta |

### Imprescindible: el plano 2D de esa pieza

| Formato | Valor | Motivo |
|---|---|---|
| **`.idw`** (Inventor) | ⭐ Mejor | Entra directo a `SyntheticGen --huella` y al comparador por decisiones |
| **PDF vectorial con texto** | ✅ | Las cotas se extraen con `cotas_pdf`. Comprobar con el inventario: clase `vectorial_texto` |
| **DXF/DWG con entidades DIMENSION** | ✅ | Cotas con valor y posición exactos (`cotas_dxf`) |
| PDF con el texto en trazos (`vectorial_trazos`) | ⚠️ GOLD-B | Hay que transcribir u OCR (NIST, Precious Plastic v2.0) |
| JPG/PNG de ≥ 1.000 px | ⚠️ | Transcripción u OCR (Model Mania antiguos) |
| Láminas PMI isométricas (MBD) | ⚠️ | No son vistas ortográficas: solo sirven para la intención |
| PDF 3D, DWF/DWFx | ❌ | No se leen |
| Plano de catálogo con letras (A, B, C… + tabla) | ❌ | No es una decisión de acotación por pieza (SILVER-catálogo) |
| Miniaturas (< 1.000 px) | ❌ | No son planos |

### Señales de calidad del plano

- Es de **una pieza** (no de conjunto ni de despiece con lista de materiales).
- **Primer diedro, mm, ISO 2768 o ISO 129-1** (mismas convenciones que el TFG). Los planos ASME en tercer diedro sirven, pero hay que anotarlo.
- Plano de **taller** (tolerancias, ajustes, notas de taladro) mejor que de **cliente** (solo cotas generales, como Leister).
- Piezas de **chapa cortada por láser**: suelen tener muy pocas cotas porque las define el DXF. No sirven como referencia de acotación.

### Licencia (comprobar siempre)

- Se buscan, por orden: **dominio público**; Creative Commons; condiciones de uso «sin restricciones» o académico.
- Evitar condiciones que limiten el uso a decidir una compra o prohíban guardar copias (McMaster-Carr).
- Leer también las **condiciones de la web**, no solo la licencia del archivo. Muchas prohíben descargar con robots o herramientas de IA (Autodesk, §10 de sus Website Terms). En ese caso, la descarga la hace el autor a mano.
- Anotar la licencia en `fichas.json`; si prohíbe reproducir, no van figuras en la memoria.

### Qué falta por familia (objetivo de 27 casos, `docs/VALIDACION_TRES_NIVELES.md` §6)

| Familia | Cubierto | Falta buscar |
|---|---|---|
| Ejes | Precious Plastic: Shaft 1 y 2 (hexagonales), Coupling shaft (H9/g9, chavetero) y Barrel, GOLD-A y con la caja validada en Inventor (E-037); Screw a revisar | Cubierto: 12 ejes comparados con las reglas en E-039 (`experiments/referencias_externas/ejes_pp.md`) |
| Bridas | Leister (12), Precious Plastic Extrusion Pro (5), NIST CTC-05 y FTC-11 (MBD), Model Mania 2014/2017/2021 (sin 3D) | — |
| Casquillos | Leister, separadores de Precious Plastic (Shredder y Extrusion Pro) | — |
| Placas | Precious Plastic: 60 placas comparadas con las reglas en E-040 (56 de chapa o láser, 3 mecanizadas); NIST CTC-01 y FTC-09 (MBD); Autodesk: la placa vertical y 2 de molde, comparadas en E-041 | **Placas mecanizadas** con plano de taller (hay 6 en total) |
| Soportes / escuadras | NIST CTC-03 (chapa, MBD), Autodesk (3 de chapa), Precious Plastic (L profile), Model Mania 2001/2003/2022-2024 (sin 3D: modelarlos) | **Escuadras mecanizadas con 3D + plano** (la familia más débil) |
| Bloques / carcasas | NIST CTC-02, FTC-06/07/08/10 y HTC (MBD), Precious Plastic Bearing body, Autodesk Engine Case, Model Mania 2011/2025 (sin 3D) | Bloques mecanizados con plano ortográfico con texto |
| Huecos de las reglas (E-034) | Entrecaras: Shaft 1 y 2, CTC-01; roscas por designación: Shaft 1; conos: Leister; taladros: NIST HTC | Patrón de taladros cuadrado |

### Cómo añadir una fuente

1. Crear `dataset/externo/<fuente>/` con una carpeta por pieza (o nombres con código de pieza).
2. Ejecutar `python scripts/validacion/inventario_externo.py <fuente>` y revisar los grados propuestos.
3. Escribir `fichas.json`: origen (URL exacta), fecha, licencia, grado por pieza y motivo, familia del TFG.
4. Validar la correspondencia 3D ↔ plano en Inventor, con Inventor abierto:
   - `scripts/inventor/referencias_externas.ps1 inspeccionar <lista> <salida.jsonl> <carpeta_png>` mide la unidad, la caja y los cuerpos y guarda una imagen; no guarda los originales;
   - `python scripts/validacion/pares_inventor.py` contrasta la caja con las cotas del plano (E-037). La caja se ajusta a las facetas del sólido, porque `RangeBox` se infla con las superficies B-spline (E-038);
   - con planos nativos (`.idw`), el modo `planos` del mismo script cuenta las cotas por tipo, y `SyntheticGen --huella <carpeta> <salida>` saca su huella sin escribir junto a los originales. Cuenta también las cotas por coordenadas y todas las hojas (E-038).
5. Si el 3D es un conjunto, separar las piezas con `referencias_externas.ps1 separar <conjunto.step> <codigos.txt> <carpeta>`. Cada línea de `codigos.txt` lleva el código y el nombre de salida, separados por un tabulador.
