# Planos de piezas de terceros leídas (E-051, E-052)

Generado por `scripts/lectura/resumen_externos.py` con las salidas de `SyntheticGen --plano-eje` y `--plano-casquillo`. Para cada pieza, el mejor resultado entre las familias probadas. Mejor resultado por pieza: error 1, incompleto 7, ok 4.

Modelos: Precious Plastic (CC BY-SA 4.0), Extrusion Pro y Shredder Pro. Uso de investigación en el TFG.

| Pieza | Familia | Estado | Parámetros leídos (mm) | No reconocidos | QA | Intenciones sin validar | Otras familias |
|---|---|---|---|---|---|---|---|
| EXTPRO-V1 1100.01-A Nozzle.step | ejes | incompleto | Ø40×22 · Ø42×15 · Ø30×3 · Ø33.25×9.5 · Ø30×3.5 · Ø20×0.5 | 9 | 100 | D2 | casquillos: no_leida |
| EXTPRO-V1 1100.03-A Screw tip.step | ejes | error | — | 1 | — | — | casquillos: no_leida |
| EXTPRO-V1 1120.02-A Coupling shaft.step | ejes | incompleto | Ø60×48 · Ø42×9 · Ø30×213 · chavetero | 5 | 100 | K1, K2 | casquillos: no_leida |
| EXTPRO-V1 1121.01-A Transition Piece.step | ejes | incompleto | Ø80×104 | 41 | 100 | — | casquillos: no_leida |
| EXTPRO-V1 1130.01-A Barrel inlet.step | casquillos | incompleto | Ø40/Ø30×157 · taladro radial Ø20 | 3 | 96 | C1, C7, C8 | ejes: incompleto |
| EXTPRO-V1 1140.01-A Barrel.step | casquillos | ok | Ø40/Ø30×578 | 0 | 96 | C1 | ejes: incompleto |
| EXTPRO-V1 1200.03-A Insulation.step | casquillos | incompleto | Ø44/Ø40×110 | 6 | 100 | — | ejes: incompleto |
| SHRPRO-V1 1110.13-A Tube box.step | casquillos | ok | Ø18/Ø14×200 | 0 | 100 | — | ejes: incompleto |
| SHRPRO-V1 1110.14-A M12 Threaded rod box 1.step | ejes | ok | Ø12×330 | 0 | 100 | — | casquillos: no_leida |
| SHRPRO-V1 1110.15-A M12 Threaded rod box 2.step | ejes | ok | Ø12×240 | 0 | 100 | — | casquillos: no_leida |
| SHRPRO-V1 1120.13-A Shaft 1.step | ejes | incompleto | Ø45×211 · Ø50×15 · Ø45×304 · Ø45×4 · Ø50×15 · Ø45×61 · chavetero | 12 | 94 | R5, K1, K2 | casquillos: no_leida |
| SHRPRO-V1 1130.02-A Shaft 2.step | ejes | incompleto | Ø45×296 · Ø50×15 · Ø45×304 · Ø45×4 · Ø50×15 · Ø45×61 | 22 | 98 | R5 | casquillos: no_leida |

«incompleto»: el plano se hizo, pero la pieza tiene elementos que la familia no cubre (los lista pieza.json y el informe de justificación) y que el plano no acota. «no_leida»: la pieza no es de la familia. Una intención sin validar es una cota que el plano no tiene o cuyo valor medido no coincide con el leído: queda para revisar.
