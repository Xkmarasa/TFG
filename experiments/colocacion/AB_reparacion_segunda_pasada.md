# A/B de la segunda pasada de la reparación (E-086)

Modo producto (`--producto`, colocación y control propios), mismas semillas, 280 piezas (eje 1–50, brida 1–50, casquillo 1–20, escuadra 1–40, placa 1–80, placa-general 1–40). «Antes»: código en `e0b3019`; «después»: el mismo código con la segunda pasada en `Medidor.Reparar`. Ejecutado el 2026-10-14 con Inventor 2027.1.

| Familia | Planos | Control antes → después | Errores antes → después | Planos con error | Mejor / igual / peor | Cotas en la misma posición |
|---|---|---|---|---|---|---|
| Brida o disco | 50 | 98.2 → 98.6 | 7 → 5 | 5 → 3 | 2 / 48 / 0 | 48 |
| Casquillo | 20 | 99.9 → 99.9 | 0 → 0 | 0 → 0 | 0 / 20 / 0 | 20 |
| Eje escalonado | 50 | 97.1 → 97.1 | 12 → 12 | 7 → 7 | 0 / 50 / 0 | 50 |
| Escuadra en L | 40 | 99.7 → 99.7 | 0 → 0 | 0 → 0 | 0 / 40 / 0 | 40 |
| Placa con taladros | 80 | 99.6 → 99.6 | 3 → 3 | 3 → 3 | 0 / 80 / 0 | 80 |
| Placa general | 40 | 99.3 → 99.3 | 1 → 1 | 1 → 1 | 0 / 40 / 0 | 40 |
| **Total** | 280 | 98.9 → 99.0 | 23 → 21 | 16 → 14 | 2 / 278 / 0 | 278 |

Solo cambian BRI-S-0004 y BRI-S-0007: el texto «Ø20 H7» deja de solaparse con el del Ø180 (control 88 → 98, sin errores; queda un aviso de cruce). En los otros 278 planos todas las cotas quedan en la misma posición y con la misma puntuación.

**Decisión:** adoptado (ningún plano empeora).
