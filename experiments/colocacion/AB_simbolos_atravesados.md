# A/B: símbolos de rugosidad atravesados por una línea de cota (E-090)

Modo producto (`--producto`), mismas semillas, 280 piezas (eje 1–50, brida 1–50, casquillo 1–20, escuadra 1–40, placa 1–80, placa-general 1–40). «Antes»: la salida «después» del A/B de E-086 (código adoptado en `02931d9`; E-087 y E-088 no cambian la generación). «Después»: el mismo código con el paso que mueve por su arista los símbolos de rugosidad que atraviesa una línea de cota. Ejecutado el 2026-10-14 con Inventor 2027.1.

| Familia | Planos | Control antes → después | Errores antes → después | Planos con error | Mejor / igual / peor | Cotas en la misma posición |
|---|---|---|---|---|---|---|
| Brida o disco | 50 | 98.6 → 98.6 | 5 → 5 | 3 → 3 | 0 / 50 / 0 | 50 |
| Casquillo | 20 | 99.9 → 99.9 | 0 → 0 | 0 → 0 | 0 / 20 / 0 | 20 |
| Eje escalonado | 50 | 97.1 → 98.9 | 12 → 3 | 7 → 2 | 5 / 45 / 0 | 45 |
| Escuadra en L | 40 | 99.7 → 99.7 | 0 → 0 | 0 → 0 | 0 / 40 / 0 | 40 |
| Placa con taladros | 80 | 99.6 → 99.6 | 3 → 3 | 3 → 3 | 0 / 80 / 0 | 80 |
| Placa general | 40 | 99.3 → 99.3 | 1 → 1 | 1 → 1 | 0 / 40 / 0 | 40 |
| **Total** | 280 | 99.0 → 99.3 | 21 → 12 | 14 → 9 | 5 / 275 / 0 | 275 |

Cambian 5 ejes (EJE-S-0012, 0015, 0029, 0044 y 0046): el símbolo «Ra 0,8» del asiento h6 se movía bajo las cotas de la ranura (anchura y Ø del fondo), cuyas líneas lo atravesaban; ahora va a otro punto de la misma arista y los cinco pasan a 100. En los otros 275 planos todo queda en la misma posición y con la misma puntuación. Revisados a ojo EJE-S-0029 y EJE-S-0044: se leen bien y la tolerancia del Ø h6 queda despejada.

Quedan: EJE-S-0047, donde no se ha encontrado hueco o lo atravesado es una nota; EJE-S-0031, con el texto de un Ø sobre la vista, y los errores de bridas y placas, que vienen de notas o de símbolos con directriz, que este paso no trata.

**Decisión:** adoptado (ningún plano empeora).
