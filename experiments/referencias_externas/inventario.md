# Inventario de referencias externas

Generado por `scripts/validacion/inventario_externo.py`. Los archivos de terceros no se publican; aquí solo hay recuentos y nombres.

| Fuente | Archivos | MB | Papeles | Piezas por grado |
|---|---|---|---|---|
| preciousplastic | 601 | 371 | 3d_nativo 4, 3d_neutro 195, comprimido 2, documentacion 8, plano_2d 392 | GOLD-A 111, SOLO-3D 12, SOLO-PLANO 57 |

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

## preciousplastic

- PDF por clase: vectorial_texto 179, vectorial_trazos 56, vacio 3
- Unidades de los STEP: mm 195
- STEP con PMI semántica: 0
- Piezas utilizables como par (GOLD-A, GOLD-B, MBD-PMI): 111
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
  - … y 51 más (ver `inventario.json`)
