# Inventario de referencias externas

Generado por `scripts/validacion/inventario_externo.py`. Los archivos de terceros no se publican; aquí solo hay recuentos y nombres.

| Fuente | Archivos | MB | Papeles | Piezas por grado |
|---|---|---|---|---|
| leister | 51 | 7 | 3d_neutro 12, plano_2d 39 | GOLD-A 12, SOLO-PLANO 1 |
| traceparts | 17 | 2 | 3d_neutro 4, comprimido 5, documentacion 4, plano_2d 4 | - 1, GOLD-A 3, SOLO-3D 1 |
| nist | 183 | 259 | 3d_nativo 92, 3d_neutro 44, documentacion 28, plano_2d 19 | - 1, GOLD-B 1, MBD-PMI 11 |
| preciousplastic | 580 | 367 | 3d_nativo 4, 3d_neutro 175, comprimido 2, documentacion 7, plano_2d 392 | GOLD-A 91, SOLO-3D 12, SOLO-PLANO 77 |
| modelmania | 38 | 33 | imagen 34, plano_2d 4 | SOLO-PLANO 21 |
| autodesk | 1949 | 707 | 3d_nativo 1037, documentacion 40, ensamblaje 257, imagen 47, otro 456, plano_2d 75, plano_nativo 37 | - 223, GOLD-A 11, SOLO-3D 1025, SOLO-PLANO 31 |

## Grados

- **GOLD-A:** plano ortográfico con valores y texto extraíble (PDF vectorial, DXF con DIMENSION o plano nativo) + 3D del mismo autor
- **GOLD-B:** plano con valores pero texto en trazos o en imagen (requiere OCR o transcripción) + 3D del mismo autor
- **MBD-PMI:** 3D con PMI semántica (STEP AP242): cotas y tolerancias enlazadas a caras; vistas anotadas, sin plano ortográfico
- **SILVER-catálogo:** plano de catálogo con cotas como letras y tabla (asignación manual)
- **SOLO-PLANO:** plano humano sin 3D: hay que modelar la pieza para tener el par
- **SOLO-3D:** modelo sin plano: geometría de prueba, no referencia

## Papeles de los archivos

- **3d_neutro:** modelo 3D en formato neutro (STEP): lo lee el lector propio y lo abre Inventor
- **3d_nativo:** modelo 3D nativo de un CAD (Inventor lo abre directamente o lo importa)
- **ensamblaje:** conjunto: hay que separar las piezas
- **plano_2d:** plano en PDF, DXF o DWG
- **plano_nativo:** plano nativo de un CAD (IDW de Inventor: entra directo a --huella)
- **imagen:** plano o vista en imagen (ráster): requiere OCR o transcripción
- **documentacion:** README, hojas de definiciones, presentaciones
- **comprimido:** ZIP sin extraer
- **otro:** sin uso previsto

## leister

- PDF por clase: vectorial_texto 13, 3d 11, vectorial_trazos 2
- Unidades de los STEP: mm 12
- STEP con PMI semántica: 0
- Piezas utilizables como par (GOLD-A, GOLD-B, MBD-PMI): 12
  - `107.282` — GOLD-A: 3D (.stp) + plano legible (107.282/LT_FlangeConnector_107_282_2D.dxf)
  - `117.955` — GOLD-A: 3D (.stp) + plano legible (117.955/LT_NozzleAdapter_117_955_2D.dxf)
  - `122.332` — GOLD-A: 3D (.stp) + plano legible (122.332/LT_NozzleAdapter_122_332_2D.dxf)
  - `122.924` — GOLD-A: 3D (.stp) + plano legible (122.924/LT_NozzleAdapter_122_924_2D.dxf)
  - `125.317` — GOLD-A: 3D (.stp) + plano legible (125.317/LT_FlangeConnector_125_317_2D.dxf)
  - `125.318` — GOLD-A: 3D (.stp) + plano legible (125.318/LT_FlangeConnector_125_318_2D.dxf)
  - `125.319` — GOLD-A: 3D (.stp) + plano legible (125.319/LT_FlangeConnector_125_319_2D.dxf)
  - `127.062` — GOLD-A: 3D (.stp) + plano legible (127.062/LT_NozzleAdapter_127_062_2D (1).pdf)
  - `152.372` — GOLD-A: 3D (.stp) + plano legible (152.372/LT_OutletFlange_152_372_2D.dxf)
  - `161.856` — GOLD-A: 3D (.stp) + plano legible (161.856/LT_NozzleAdapter_161_856_2D.dxf)
  - `170.998` — GOLD-A: 3D (.stp) + plano legible (170.998/LT_InletFlange_170_998_2D.dxf)
  - `179.537` — GOLD-A: 3D (.stp) + plano legible (179.537/LT_NozzleAdapter_179_537_2D.dxf)

## traceparts

- PDF por clase: vectorial_texto 4
- Unidades de los STEP: mm 4
- STEP con PMI semántica: 0
- Piezas utilizables como par (GOLD-A, GOLD-B, MBD-PMI): 3
  - `BEF8` — GOLD-A: 3D (.stp) + plano legible (BEF8/bef_8.pdf)
  - `BHF16` — GOLD-A: 3D (.stp) + plano legible (BHF16/drawing_BHF.pdf)
  - `LEISTER-125316` — GOLD-A: 3D (.stp) + plano legible (LEISTER-125316/Flange connection 125.316.pdf)

## nist

- PDF por clase: None 20, vectorial_trazos 12, 3d 6, raster 1
- Unidades de los STEP: mm 25, pulgada 19
- STEP con PMI semántica: 16
- Piezas utilizables como par (GOLD-A, GOLD-B, MBD-PMI): 12
  - `CTC-01` — MBD-PMI: STEP con 12 cotas y 16 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `CTC-02` — MBD-PMI: STEP con 7 cotas y 50 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `CTC-03` — MBD-PMI: STEP con 10 cotas y 30 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `CTC-04` — MBD-PMI: STEP con 10 cotas y 21 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `CTC-05` — MBD-PMI: STEP con 6 cotas y 12 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `FTC-06` — MBD-PMI: STEP con 24 cotas y 70 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `FTC-07` — MBD-PMI: STEP con 17 cotas y 67 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `FTC-08` — MBD-PMI: STEP con 10 cotas y 71 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `FTC-09` — MBD-PMI: STEP con 22 cotas y 78 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `FTC-10` — MBD-PMI: STEP con 26 cotas y 93 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `FTC-11` — MBD-PMI: STEP con 6 cotas y 12 tolerancias semánticas; vistas anotadas sin texto extraíble
  - `HTC` — GOLD-B: 3D + plano con valores en trazos o imagen (HTC/NIST_HTC_20240531.pdf): requiere OCR o transcripción

## preciousplastic

- PDF por clase: vectorial_texto 179, vectorial_trazos 56, vacio 3
- Unidades de los STEP: mm 175
- STEP con PMI semántica: 0
- Piezas utilizables como par (GOLD-A, GOLD-B, MBD-PMI): 91
  - `1. Shredder` — GOLD-A: 3D (.f3d) + plano legible (1. Shredder/Blueprints/00_laser files/3MM/Combined_laserfiles_3MM.dwg)
  - `2. Injection` — GOLD-A: 3D (.f3d) + plano legible (2. Injection/Bill-of-Materials-Injection.pdf)
  - `3. Compression` — GOLD-A: 3D (.f3d) + plano legible (3. Compression/Bill-of-Materials-Compression.pdf)
  - `4. Extrusion` — GOLD-A: 3D (.f3d) + plano legible (4. Extrusion/Bill-of-Materials-Extrusion.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1000.01` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1000.01-A Coupling cover.PDF)
  - `5. Shredder Pro/SHRPRO-V1 1000.02` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1000.02-A Bearing-coupling spacer 10mm.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1000.03` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1000.03-A Bearing-coupling spacer 1mm.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1000.04` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1000.04-A Motor mounting plate.PDF)
  - `5. Shredder Pro/SHRPRO-V1 1100.01` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1100.01-A Fixed blade 6 mm.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1100.02` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1100.02-A Fixed blade 4 mm.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1100.03` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1100.03-A Spur Gears Hardened Module 6 18 teeth.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1100.04` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1100.04-A Spur Gears Hardened Module 6 20 teeth.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1100.05` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1100.05-A Bearing housing spacer.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1100.06` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1100.06-A Bearing spacer 6mm 1.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1100.07` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1100.07-A Bearing spacer 6mm 2.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1100.08` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1100.08-A Bearing spacer 1mm 1.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.01` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.01-A Top plate box.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.02` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.02-A Bottom plate box.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.03` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.03-A Fixed blades plate 1.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.04` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.04-A Fixed blades plate 2.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.05` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.05-A Bearing side plate 1.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.06` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.06-A Bearing side plate 2.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.07` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.07-A Bearing side plate 3.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.08` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.08-A Bearing side plate 4.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.09` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.09-A Bearing side plate 5.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.10` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.10-A Bearing side plate 6.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.11` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.11-A Gear cover.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.12` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.12-A Gear window.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.13` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.13-A Tube box.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.14` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.14-A M12 Threaded rod box 1.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1110.15` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1110.15-A M12 Threaded rod box 2.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.01` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.01-A 6 Teeth blade 1.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.02` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.02-A 6 Teeth blade 2.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.03` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.03-A 6 Teeth blade 3.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.04` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.04-A 6 Teeth blade 4.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.05` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.05-A 6 Teeth blade 5.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.06` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.06-A 6 Teeth blade 6.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.07` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.07-A 6 Teeth blade 7.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.08` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.08-A 6 Teeth blade 8.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.09` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.09-A 6 Teeth blade 9.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.10` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.10-A 6 Teeth blade 10.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.11` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.11-A 6 Teeth blade 11.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.12` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.12-A 6 Teeth blade 12.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.13` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.13-A Shaft 1.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.14` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.14-A Spacer 4mm.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1120.15` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1120.15-A Spacer 2,5mm.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1130.01` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1130.01-A 13 Teeth blade.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1130.02` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1130.02-A Shaft 2.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1140.01` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1140.01-A Sieve side 1.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1140.02` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1140.02-A Sieve side 2.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1140.03` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1140.03-A Sieve handle.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1140.04` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1140.04-A Sieve reinforce.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1140.05` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1140.05-A 10mm Mesh.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1140.06` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1140.06-A 14mm Mesh.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1140.07` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1140.07-A 7mm Mesh.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1200.01` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1200.01-A Bottom plate hopper.PDF)
  - `5. Shredder Pro/SHRPRO-V1 1200.02` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1200.02-A Front plate hopper.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1200.03` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Shredder Pro Files/3. 2D blueprints/SHRPRO-V1 1200.03-A Right plate hopper.pdf)
  - `5. Shredder Pro/SHRPRO-V1 1300.01` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Upgrades/Safety Hopper/3 - 2D blueprints/SHRPRO-V1 1300.01-A Hopper botton plate (1).pdf)
  - `5. Shredder Pro/SHRPRO-V1 1300.02` — GOLD-A: 3D (.step) + plano legible (5. Shredder Pro/Upgrades/Safety Hopper/3 - 2D blueprints/SHRPRO-V1 1300.02-A Hopper front plate 1 (1).pdf)
  - … y 31 más (ver `inventario.json`)

## modelmania

- PDF por clase: vectorial_texto 4
- Unidades de los STEP: —
- STEP con PMI semántica: 0
- Piezas utilizables como par (GOLD-A, GOLD-B, MBD-PMI): 0

## autodesk

- PDF por clase: 3d 1
- Unidades de los STEP: —
- STEP con PMI semántica: 0
- Piezas utilizables como par (GOLD-A, GOLD-B, MBD-PMI): 11
  - `autodesk_inventor_2022_samples/Models/AEC Exchange/Water Heater/Water Heater` — GOLD-A: 3D (.ipt) + plano legible (autodesk_inventor_2022_samples/Models/AEC Exchange/Water Heater/Water Heater.dwg)
  - `autodesk_inventor_2022_samples/Models/Assemblies/Personal Computer/PC Chassis/Back Bracket` — GOLD-A: 3D (.ipt) + plano legible (autodesk_inventor_2022_samples/Models/Assemblies/Personal Computer/PC Chassis/Back Bracket.dwg)
  - `autodesk_inventor_2022_samples/Models/Assemblies/Personal Computer/PC Chassis/Hard Drive Bracket` — GOLD-A: 3D (.ipt) + plano legible (autodesk_inventor_2022_samples/Models/Assemblies/Personal Computer/PC Chassis/Hard Drive Bracket.dwg)
  - `autodesk_inventor_2022_samples/Models/Parts/Flower/Flower` — GOLD-A: 3D (.ipt) + plano legible (autodesk_inventor_2022_samples/Models/Parts/Flower/Flower.dwg)
  - `autodesk_inventor_2022_samples/Models/Parts/Hairdryer/Hairdryer` — GOLD-A: 3D (.ipt) + plano legible (autodesk_inventor_2022_samples/Models/Parts/Hairdryer/Hairdryer.dwg)
  - `autodesk_inventor_2022_samples/Models/Parts/OilPan/Oil Pan` — GOLD-A: 3D (.ipt) + plano legible (autodesk_inventor_2022_samples/Models/Parts/OilPan/Oil Pan.dwg)
  - `autodesk_inventor_2022_samples/Models/Parts/Plate/Vertical Plate` — GOLD-A: 3D (.ipt) + plano legible (autodesk_inventor_2022_samples/Models/Parts/Plate/Vertical Plate.dwg)
  - `autodesk_inventor_2022_samples/Models/Parts/Rim/Rim` — GOLD-A: 3D (.ipt) + plano legible (autodesk_inventor_2022_samples/Models/Parts/Rim/Rim.dwg)
  - `autodesk_inventor_2022_samples/Models/Parts/Speedometer/Speedometer` — GOLD-A: 3D (.ipt) + plano legible (autodesk_inventor_2022_samples/Models/Parts/Speedometer/Speedometer.dwg)
  - `autodesk_inventor_2022_samples/Models/Sheet Metal/Mounting Bracket/Mounting Bracket` — GOLD-A: 3D (.ipt) + plano legible (autodesk_inventor_2022_samples/Models/Sheet Metal/Mounting Bracket/Mounting Bracket.dwg)
  - `autodesk_inventor_2022_samples/Models/Translation/Arm Rest/Arm_Rest` — GOLD-A: 3D (.igs) + plano legible (autodesk_inventor_2022_samples/Models/Translation/Arm Rest/Arm_Rest.dwg)
