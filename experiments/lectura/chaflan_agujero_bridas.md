# Chaflán de la boca del agujero en las bridas leídas (E-102)

Piezas reales de Precious Plastic (`dataset/externo`, solo investigación). Lectura con `SyntheticGen --leer-brida` y planos con `--plano-brida`, el 2026-10-18.

| Pieza | Antes (E-059) | Ahora |
|---|---|---|
| EXTPRO-V1 1130.02-A Barrel flange 1 | incompleto: cono en 21–24 mm | completo: D 80, E 12, agujero 40, cubo 62 × 12, 12 × Ø6,5 en Ø71, chaflán del agujero 3 mm; plano «ok», QA 96 |
| EXTPRO-V1 1130.03-A Barrel flange 2 | incompleto: cono en 0–3 mm | completo: D 70, E 8, agujero 40, 12 × Ø5,5 en Ø56, chaflán del agujero 3 mm; plano «ok», QA 100 |
| EXTPRO-V1 1140.02-A Barrel flange | incompleto: cono en 5–8 mm | completo: D 70, E 8, agujero 40, 12 × Ø6,5 en Ø56, chaflán del agujero 3 mm; plano «ok», QA 100 |
| EXTPRO-V1 1110.03-A Motor side flange | completo | igual; plano «ok», QA 96 (100 antes de E-101) |
| EXTPRO-V1 1110.01-A Flange spacer | sin familia (no tiene taladros) | igual |
| EXTPRO-V1 1110.02-A Screw side flange | sin familia (dos diámetros interiores) | igual |

En las dos con QA 96 hay dos avisos de cruce de líneas, no errores. En la brida del motor vienen de E-101: la serie de espesores estaba dentro del corte, y el control no lo veía; ahora está encima. La auxiliar de la altura total sale del extremo del cubo, de Ø132,5, y cruza la del Ø139,7 del disco. Es un cruce real, el mismo de las bridas sintéticas con cubo. En la detección de las 119 piezas, las reconocidas por completo pasan de 20 a 23.

**Sintéticas.** Las 50 bridas no llevan este chaflán: sus planos salen iguales a los de E-101 y su lectura sigue siendo exacta en las 50 (`scripts/lectura/comparar_lectura.py`).
