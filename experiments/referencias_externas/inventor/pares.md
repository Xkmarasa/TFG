# Modelos externos medidos en Inventor

Generado por `scripts/validacion/pares_inventor.py` a partir de `inspeccion.jsonl` (Inventor 2027). La caja es la ajustada a las facetas del sólido (tolerancia 0,1 mm); `RangeBox` se infla con las superficies B-spline. Una pieza «coincide» si la mayor dimensión de la caja y al menos otra aparecen como cota en su plano (±0,6 mm o ±1 %).

Resumen: coincide 76, revisar 26, sin plano 14

| Modelo | Unidad | Caja (mm) | Cuerpos | Caras | Dims en el plano | Coincide |
|---|---|---|---|---|---|---|
| INV_nist_ctc_01_asme1_2021.ipt | mm | 800 × 450 × 150 | 1 | Plane 80, Cylinder 57, Cone 2 | — | — |
| INV_nist_ctc_02_asme1_2021.ipt | mm | 860 × 680 × 400 | 1 | Cylinder 203, Plane 170, Cone 28, Sphere 24, BSpline 16, EllipticalCylinder 2 | — | — |
| INV_nist_ctc_03_asme1_2021.ipt | pulgada | 485.445 × 163.465 × 303.734 | 1 | Plane 90, Cylinder 41 | — | — |
| INV_nist_ctc_04_asme1_2021.ipt | mm | 780 × 500 × 130.604 | 1 | Cylinder 165, Plane 88, Cone 66, Torus 27, Sphere 22 | — | — |
| INV_nist_ctc_05_asme1_2021.ipt | pulgada | 527.05 × 482.6 × 558.608 | 1 | Cylinder 67, Plane 64, Cone 12, Torus 7, Sphere 4, BSpline 4 | — | — |
| INV_nist_ftc_06_asme1_2021.ipt | pulgada | 304.8 × 97.79 × 247.65 | 1 | Plane 71, Cylinder 58, Torus 8, Sphere 5, Cone 4 | — | — |
| INV_nist_ftc_07_asme1_2021.ipt | pulgada | 311.606 × 135.89 × 222.706 | 1 | Cylinder 94, Plane 77, BSpline 56, Sphere 19, Torus 8, Cone 4 | — | — |
| INV_nist_ftc_08_asme1_2021.ipt | pulgada | 311.607 × 48.26 × 222.707 | 1 | Cylinder 132, Plane 83, BSpline 24, Sphere 12, Torus 4 | — | — |
| INV_nist_ftc_09_asme1_2021.ipt | pulgada | 279.4 × 3.048 × 190.5 | 1 | Cylinder 49, Plane 38, Cone 4 | — | — |
| INV_nist_ftc_10_asme1_2021.ipt | mm | 157.817 × 75 × 31 | 1 | Cylinder 102, Plane 62, Torus 38, Sphere 9, Cone 8, BSpline 2 | — | — |
| INV_nist_ftc_11_asme1_2021.ipt | mm | 63 × 63 × 2.999 | 1 | Torus 4, Plane 2, Cylinder 2 | — | — |
| NIST_HTC_NX2027_20240531.prt | pulgada | 101.6 × 152.4 × 38.1 | 1 | Plane 65, Cylinder 43, Cone 13 | — | — |
| SHRPRO-V1 1000.01-A Coupling cover.step | mm | 290 × 252 × 185 | 1 | Plane 28, Cylinder 6 | 2/3 | revisar |
| SHRPRO-V1 1000.02-A Bearing-coupling spacer 10mm.step | mm | 65.152 × 10 × 65.104 | 1 | Plane 5, Cylinder 2 | 3/3 | sí |
| SHRPRO-V1 1000.03-A Bearing-coupling spacer 1mm.step | mm | 65.152 × 1 × 65.104 | 1 | Plane 5, Cylinder 2 | 3/3 | sí |
| SHRPRO-V1 1000.04-A Motor mounting plate.step | mm | 100 × 180 × 10 | 1 | Cylinder 6, Plane 6 | 3/3 | sí |
| SHRPRO-V1 1100.01-A Fixed blade 6 mm.step | mm | 80.728 × 125 × 6 | 1 | Plane 12, Cylinder 5 | 2/3 | sí |
| SHRPRO-V1 1100.02-A Fixed blade 4 mm.step | mm | 80.728 × 125 × 4 | 1 | Plane 12, Cylinder 5 | 2/3 | sí |
| SHRPRO-V1 1100.03-A Spur Gears Hardened Module 6 18 teeth.step | mm | 80 × 118.806 × 119.993 | 1 | Plane 78, Cylinder 38 | 1/3 | revisar |
| SHRPRO-V1 1100.04-A Spur Gears Hardened Module 6 20 teeth.step | mm | 80 × 130.941 × 130.941 | 1 | Plane 86, Cylinder 42 | 1/3 | revisar |
| SHRPRO-V1 1100.05-A Bearing housing spacer.step | mm | 18.807 × 15 × 19 | 1 | Cylinder 2, Plane 2 | 3/3 | sí |
| SHRPRO-V1 1100.06-A Bearing spacer 6mm 1.step | mm | 64.952 × 6 × 64.905 | 1 | Cylinder 2, Plane 2 | 3/3 | sí |
| SHRPRO-V1 1100.07-A Bearing spacer 6mm 2.step | mm | 64.952 × 6 × 64.905 | 1 | Cylinder 2, Plane 2 | 3/3 | sí |
| SHRPRO-V1 1100.08-A Bearing spacer 1mm 1.step | mm | 64.952 × 1 × 64.905 | 1 | Cylinder 2, Plane 2 | 3/3 | sí |
| SHRPRO-V1 1110.01-A Top plate box.step | mm | 575 × 356 × 10 | 1 | Plane 130, Cylinder 86 | 3/3 | sí |
| SHRPRO-V1 1110.02-A Bottom plate box.step | mm | 575 × 356 × 10 | 1 | Plane 102, Cylinder 68 | 3/3 | sí |
| SHRPRO-V1 1110.03-A Fixed blades plate 1.step | mm | 495 × 220 × 10 | 1 | Plane 201, Cylinder 91 | 3/3 | sí |
| SHRPRO-V1 1110.04-A Fixed blades plate 2.step | mm | 495 × 220 × 10 | 1 | Plane 203, Cylinder 93 | 3/3 | sí |
| SHRPRO-V1 1110.05-A Bearing side plate 1.step | mm | 276 × 220 × 10 | 1 | Plane 78, Cylinder 30 | 3/3 | sí |
| SHRPRO-V1 1110.06-A Bearing side plate 2.step | mm | 356 × 220 × 10 | 1 | Plane 76, Cylinder 36 | 3/3 | sí |
| SHRPRO-V1 1110.07-A Bearing side plate 3.step | mm | 276 × 100 × 10 | 1 | Plane 40, Cylinder 14 | 2/3 | sí |
| SHRPRO-V1 1110.08-A Bearing side plate 4.step | mm | 356 × 220 × 10 | 1 | Plane 46, Cylinder 16 | 2/3 | sí |
| SHRPRO-V1 1110.09-A Bearing side plate 5.step | mm | 240 × 220 × 10 | 1 | Plane 46, Cylinder 20 | 2/3 | sí |
| SHRPRO-V1 1110.10-A Bearing side plate 6.step | mm | 295 × 220 × 10 | 1 | Plane 78, Cylinder 49 | 3/3 | sí |
| SHRPRO-V1 1110.11-A Gear cover.step | mm | 158.5 × 5 × 256 | 1 | Plane 54, Cylinder 20 | 3/3 | sí |
| SHRPRO-V1 1110.12-A Gear window.step | mm | 210 × 3 × 90 | 1 | Plane 10, Cylinder 6 | 3/3 | sí |
| SHRPRO-V1 1110.13-A Tube box.step | mm | 17.817 × 200 × 18 | 1 | Cylinder 2, Plane 2 | 3/3 | sí |
| SHRPRO-V1 1110.14-A M12 Threaded rod box 1.step | mm | 11.818 × 330 × 12 | 1 | Cone 2, Plane 2, Cylinder 1 | 3/3 | sí |
| SHRPRO-V1 1110.15-A M12 Threaded rod box 2.step | mm | 11.818 × 240 × 12 | 1 | Cone 2, Plane 2, Cylinder 1 | 3/3 | sí |
| SHRPRO-V1 1120.01-A 6 Teeth blade 1.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 25, Plane 15 | 1/3 | revisar |
| SHRPRO-V1 1120.02-A 6 Teeth blade 2.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 26, Plane 16 | 1/3 | revisar |
| SHRPRO-V1 1120.03-A 6 Teeth blade 3.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 27, Plane 17 | 1/3 | revisar |
| SHRPRO-V1 1120.04-A 6 Teeth blade 4.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 28, Plane 18 | 1/3 | revisar |
| SHRPRO-V1 1120.05-A 6 Teeth blade 5.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 29, Plane 19 | 1/3 | revisar |
| SHRPRO-V1 1120.06-A 6 Teeth blade 6.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 30, Plane 20 | 1/3 | revisar |
| SHRPRO-V1 1120.07-A 6 Teeth blade 7.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 31, Plane 21 | 1/3 | revisar |
| SHRPRO-V1 1120.08-A 6 Teeth blade 8.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 32, Plane 22 | 1/3 | revisar |
| SHRPRO-V1 1120.09-A 6 Teeth blade 9.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 33, Plane 23 | 1/3 | revisar |
| SHRPRO-V1 1120.10-A 6 Teeth blade 10.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 34, Plane 24 | 1/3 | revisar |
| SHRPRO-V1 1120.11-A 6 Teeth blade 11.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 35, Plane 25 | 1/3 | revisar |
| SHRPRO-V1 1120.12-A 6 Teeth blade 12.step | mm | 6 × 135.924 × 126.431 | 1 | Cylinder 36, Plane 26 | 1/3 | revisar |
| SHRPRO-V1 1120.13-A Shaft 1.step | mm | 57.735 × 50 × 610 | 1 | Plane 17, Cylinder 10, Torus 4, BSpline 4, Cone 2 | 2/3 | sí |
| SHRPRO-V1 1120.14-A Spacer 4mm.step | mm | 91 × 91 × 4 | 1 | Plane 8, Cylinder 1 | 3/3 | sí |
| SHRPRO-V1 1120.15-A Spacer 2,5mm.step | mm | 91 × 91 × 2.5 | 1 | Plane 8, Cylinder 1 | 3/3 | sí |
| SHRPRO-V1 1130.01-A 13 Teeth blade.step | mm | 6 × 134.427 × 135.009 | 1 | Plane 35, Cylinder 33 | 2/3 | sí |
| SHRPRO-V1 1130.02-A Shaft 2.step | mm | 57.735 × 50 × 695 | 1 | Plane 20, Cylinder 12, Torus 4, BSpline 4, Cone 2 | 2/3 | sí |
| SHRPRO-V1 1140.01-A Sieve side 1.step | mm | 254 × 76.295 × 3 | 1 | Plane 28, Cylinder 14 | 3/3 | sí |
| SHRPRO-V1 1140.02-A Sieve side 2.step | mm | 304.5 × 84 × 3 | 1 | Plane 30, Cylinder 10 | 3/3 | sí |
| SHRPRO-V1 1140.03-A Sieve handle.step | mm | 304.5 × 3 × 65 | 1 | Plane 20, Cylinder 6 | 2/3 | revisar |
| SHRPRO-V1 1140.04-A Sieve reinforce.step | mm | 122 × 3 × 58.631 | 1 | Plane 4, Cylinder 2 | 2/3 | sí |
| SHRPRO-V1 1140.05-A 10mm Mesh.step | mm | 123.619 × 33.652 × 304.5 | 1 | BSpline 610, Plane 4, Cylinder 2 | 1/3 | revisar |
| SHRPRO-V1 1140.06-A 14mm Mesh.step | mm | 82.849 × 119.281 × 304.5 | 1 | Cylinder 167, Plane 16 | 1/3 | revisar |
| SHRPRO-V1 1140.07-A 7mm Mesh.step | mm | 123.619 × 33.652 × 304.5 | 1 | BSpline 1070, Plane 4, Cylinder 2 | 1/3 | revisar |
| SHRPRO-V1 1200.01-A Botton plate hopper.step | mm | 416.5 × 3 × 356 | 1 | Plane 110, Cylinder 8 | 3/3 | sí |
| SHRPRO-V1 1200.02-A Front plate hopper.step | mm | 310.5 × 1.5 × 350 | 1 | Plane 82 | 3/3 | sí |
| SHRPRO-V1 1200.03-A Right plate hopper.step | mm | 359 × 2 × 346.41 | 1 | Plane 62 | 3/3 | sí |
| SHRPRO-V1 1400.01-A Cover frame 1.step | mm | 470 × 3 × 160 | 1 | Plane 6 | — | — |
| SHRPRO-V1 1400.02-A Cover frame 2.step | mm | 335 × 3 × 57 | 1 | Plane 6 | — | — |
| SHRPRO-V1 1400.03-A Cover frame 3.step | mm | 335 × 3 × 57 | 1 | Plane 6 | — | — |
| SHRPRO-V1 1400.04-A Cover frame 4.step | mm | 470 × 3 × 113 | 1 | Plane 6 | — | — |
| SHRPRO-V1 1400.05-A Cover frame 5.step | mm | 470 × 2 × 180 | 1 | Plane 6, Cylinder 1 | — | — |
| SHRPRO-V1 1400.06-A Cover frame 6.step | mm | 180 × 3 × 58 | 1 | Plane 6 | — | — |
| SHRPRO-V1 1410.01-A Frame.step | mm | 1205 × 690 × 550 | 19 | Plane 190, Cylinder 176 | 3/3 | sí |
| SHRPRO-V1 1410.02-A L profile.step | mm | 30 × 30 × 30 | 1 | Plane 8, Cylinder 3 | 3/3 | sí |
| SHRPRO-V1 1410.03-A Squad.step | mm | 34.343 × 34.343 × 40 | 1 | Cylinder 8, Plane 8 | 1/3 | revisar |
| SHRPRO-V1 1420.01-A Elec box front.step | mm | 300 × 2 × 300 | 1 | Plane 6, Cylinder 4 | 3/3 | sí |
| SHRPRO-V1 1420.02-A Elec box back.step | mm | 300 × 2 × 399.396 | 1 | Plane 88, Cylinder 5 | 3/3 | sí |
| SHRPRO-V1 1420.03-A Elec box side_1.step | mm | 382.384 × 2 × 154 | 1 | Plane 66, Cylinder 1 | 3/3 | sí |
| SHRPRO-V1 1420.04-A Elec box side_2.step | mm | 300 × 2 × 152 | 1 | Plane 46 | 3/3 | sí |
| SHRPRO-V1 1420.05-A Elec box side_3.step | mm | 300 × 2 × 152 | 1 | Plane 54, Cylinder 2 | 3/3 | sí |
| SHRPRO-V1 1420.06-A Elec box side_4.step | mm | 192 × 2 × 152 | 1 | Plane 34, Cylinder 2 | 3/3 | sí |
| SHRPRO-V1 1420.07-A Control panel back.step | mm | 154 × 2 × 103.427 | 1 | Plane 54 | 3/3 | sí |
| SHRPRO-V1 1420.08-A Control panel plate.step | mm | 154 × 2 × 111.2 | 1 | Plane 42, Cylinder 1 | 3/3 | sí |
| SHRPRO-V1 1420.09-A Control panel side.step | mm | 110 × 2 × 99.396 | 1 | Plane 30 | 3/3 | sí |
| SHRPRO-V1 1420.10-A Gusset plate.step | mm | 40 × 2 × 40 | 1 | Plane 6, Cylinder 1 | 1/3 | revisar |
| SHRPRO-V1 1300.01-A Hopper botton plate.step | mm | 416.5 × 3 × 356 | 1 | Plane 126, Cylinder 8 | 3/3 | sí |
| SHRPRO-V1 1300.02-A Hopper front plate 1.step | mm | 310.5 × 1.5 × 240 | 1 | Plane 70 | 3/3 | sí |
| SHRPRO-V1 1300.03-A Hopper front plate 2.step | mm | 310.5 × 1.5 × 141 | 1 | Plane 42 | 3/3 | sí |
| SHRPRO-V1 1300.04-A Hopper window side plate.step | mm | 469.634 × 2 × 602 | 1 | Plane 125, Cylinder 9 | 3/3 | sí |
| SHRPRO-V1 1300.05-A Hopper side plate.step | mm | 469.634 × 2 × 602 | 1 | Plane 105 | 3/3 | sí |
| SHRPRO-V1 1300.06-A Hopper back plate 1.step | mm | 310.5 × 2 × 240 | 1 | Plane 62 | 3/3 | sí |
| SHRPRO-V1 1300.07-A Hopper back plate 2.step | mm | 310.5 × 2 × 365.357 | 1 | Plane 78 | 3/3 | sí |
| SHRPRO-V1 1300.08-A Hopper top plate.step | mm | 310.5 × 2 × 348 | 1 | Plane 58 | 3/3 | sí |
| SHRPRO-V1 1300.09-A Hopper door plate.step | mm | 330 × 2 × 335.452 | 1 | Plane 10 | 3/3 | sí |
| SHRPRO-V1 1300.10-A Hopper handle.step | mm | 155 × 3 × 58 | 1 | Plane 20, Cylinder 4 | 3/3 | sí |
| SHRPRO-V1 1300.11-A Hopper window.step | mm | 360 × 3 × 220 | 1 | Plane 10, Cylinder 9 | 3/3 | sí |
| EXTPRO-V1 1100.01-A Nozzle.step | mm | 42 × 41 × 53.5 | 1 | Plane 15, Cylinder 14 | 2/3 | sí |
| EXTPRO-V1 1100.02-A Screw.step | mm | 790 × 29.7 × 29.7 | 1 | BSpline 19, Cylinder 5, Plane 5, Cone 2 | 3/3 | sí |
| EXTPRO-V1 1100.03-A Screw tip.step | mm | 25.837 × 22 × 38.929 | 1 | Plane 5, Cylinder 4, Cone 2, Torus 2, Sphere 1 | 3/3 | sí |
| EXTPRO-V1 1110.01-A Flange spacer.step | mm | 139.601 × 139.65 × 26 | 1 | Cone 2, Cylinder 2, Plane 2 | 3/3 | sí |
| EXTPRO-V1 1120.01-A Seal bearing spacer.step | mm | 53.903 × 53.951 × 19 | 1 | Cylinder 5, Plane 5 | 3/3 | sí |
| EXTPRO-V1 1120.02-A Coupling shaft.step | mm | 59.903 × 59.951 × 270 | 1 | Plane 8, Cylinder 7, Cone 4 | 3/3 | sí |
| EXTPRO-V1 1121.01-A Transition Piece.step | mm | 80 × 79.976 × 104 | 1 | Cylinder 27, Plane 15, Cone 10 | 1/3 | revisar |
| EXTPRO-V1 1121.02-A Bearing body.step | mm | 79.903 × 79.976 × 73 | 1 | Cylinder 14, Cone 10, Plane 5 | 3/3 | sí |
| EXTPRO-V1 1130.01-A Barrel inlet.step | mm | 40 × 40 × 157 | 1 | Cylinder 4, Plane 4, Cone 2 | 3/3 | sí |
| EXTPRO-V1 1130.02-A Barrel flange 1.step | mm | 79.903 × 79.951 × 24 | 1 | Cylinder 15, Plane 3, Cone 1 | 3/3 | sí |
| EXTPRO-V1 1140.01-A Barrel.step | mm | 40 × 40 × 578 | 1 | Cone 2, Cylinder 2, Plane 2 | 3/3 | sí |
| EXTPRO-V1 1140.03-A Barrel tip.step | mm | 42 × 41 × 32 | 1 | Plane 12, Cylinder 11, Cone 2 | 2/3 | revisar |
| EXTPRO-V1 1200.01-A Top.step | mm | 49.639 × 110 × 22 | 1 | Plane 6, Cylinder 4 | 2/3 | sí |
| EXTPRO-V1 1200.02-A Bottom.step | mm | 49.639 × 110 × 21.909 | 1 | Plane 4, Cylinder 2 | 2/3 | sí |
| EXTPRO-V1 1200.03-A Insulation.step | mm | 43.918 × 43.987 × 110 | 1 | Plane 6, BSpline 2, Cylinder 2 | 1/3 | revisar |
| EXTPRO-V1 1200.04-A Cone hopper.step | mm | 299.984 × 290.217 × 300 | 1 | BSpline 6 | 0/3 | revisar |
| EXTPRO-V1 2000.01-A Electronics box support.step | mm | 620 × 69.358 × 278.114 | 10 | Plane 62, Cylinder 16 | 3/3 | sí |
| EXTPRO-V1 3000.01-A Main frame.step | mm | 1114.8 × 870 × 590 | 24 | Plane 200, Cylinder 156 | 1/3 | revisar |
| EXTPRO-V1 3000.02-A Top shelf.step | mm | 960 × 15 × 510 | 1 | Plane 10, Cylinder 8 | 3/3 | sí |
| EXTPRO-V1 3000.03-A Bottom shelf.step | mm | 960 × 15 × 510 | 1 | Plane 6 | 3/3 | sí |
| EXTPRO-V1 2100.01-A Cover - QTY_1.STEP | mm | 550 × 1 × 198 | 1 | Plane 226, Cylinder 173 | — | — |
| EXTPRO-V1 2100.02-A Front - QTY_1.STEP | mm | 570 × 220 × 1 | 1 | BSpline 341, Plane 311, Cylinder 26 | — | — |
| EXTPRO-V1 2100.03-A Side 2 - QTY_1.STEP | mm | 1 × 198 × 198 | 1 | BSpline 288, Plane 206, Cylinder 25 | — | — |
| EXTPRO-V1 2100.04-A Side 1 - QTY_1.STEP | mm | 1 × 200 × 198 | 1 | Plane 30, Cylinder 16 | — | — |
| EXTPRO-V1 2100.05-A Side 3 - QTY_2.STEP | mm | 550 × 1 × 198 | 1 | Plane 30, Cylinder 16 | — | — |
| EXTPRO-V1 2100.06-A Cover attachment - QTY_4.STEP | mm | 25 × 25 × 6 | 1 | Plane 5, Cylinder 1 | — | — |
| EXTPRO-V1 1110.02-A Screw side flange - QTY_1.STEP | mm | 139.7 × 139.65 × 8 | 1 | Cylinder 18, Plane 4, Cone 1 | 3/3 | sí |
| EXTPRO-V1 1110.03-A Motor side flange - QTY_1.STEP | mm | 139.601 × 139.65 × 8 | 1 | Cylinder 9, Plane 3, Cone 1 | 3/3 | sí |
| EXTPRO-V1 1130.03-A Barrel flange 2 - QTY_1.STEP | mm | 70 × 69.804 × 8 | 1 | Cylinder 14, Plane 2, Cone 1 | 3/3 | sí |
| EXTPRO-V1 1140.02-A Barrel flange - QTY_1.STEP | mm | 70 × 69.804 × 8 | 1 | Cylinder 14, Plane 2, Cone 1 | 3/3 | sí |
| EXTPRO-V1 3000.04-A Barrel support - QTY_1.STEP | mm | 80 × 75 × 6 | 1 | Cylinder 11, Plane 11 | — | — |
| EXTPRO-V1 3000.05-A Barrel support 2 - QTY_1.STEP | mm | 120 × 6 × 40 | 1 | Plane 6, Cylinder 2 | — | — |
