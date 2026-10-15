# A/B: símbolos de rugosidad con directriz atravesados por una línea de cota (E-091)

Modo producto (`--producto`), mismas semillas, 280 piezas. «Antes»: `output/ab/base_e090` (código de E-090). «Después»: el mismo código con E-091b. Ejecutado el 2026-10-15 con Inventor 2027.1.

| Familia | Planos | Control antes → después | Errores antes → después | Planos con error | Mejor / igual / peor | Cotas en la misma posición |
|---|---|---|---|---|---|---|
| Brida o disco | 50 | 98.6 → 99.6 | 5 → 0 | 3 → 0 | 3 / 47 / 0 | 47 |
| Casquillo | 20 | 99.9 → 99.9 | 0 → 0 | 0 → 0 | 0 / 20 / 0 | 20 |
| Eje escalonado | 50 | 98.9 → 98.9 | 3 → 3 | 2 → 2 | 0 / 50 / 0 | 50 |
| Escuadra en L | 40 | 99.7 → 99.7 | 0 → 0 | 0 → 0 | 0 / 40 / 0 | 40 |
| Placa con taladros | 80 | 99.6 → 99.6 | 3 → 3 | 3 → 3 | 0 / 80 / 0 | 80 |
| Placa general | 40 | 99.3 → 99.3 | 1 → 1 | 1 → 1 | 0 / 40 / 0 | 40 |
| **Total** | 280 | 99.3 → 99.5 | 12 → 7 | 9 → 6 | 3 / 277 / 0 | 277 |

Cambian solo las tres bridas (BRI-S-0009, 0011 y 0050): las auxiliares de las cotas de espesor, solapadas con la cara del corte, atravesaban el «Ra 1,6» del agujero H7. Ahora el texto del símbolo se mueve fuera del corte, la directriz llega al mismo punto y los tres planos pasan a 100. En los otros 277 todo queda igual. Revisada a ojo BRI-S-0011: se lee bien.

**Primera versión, descartada.** Movía el símbolo también cuando solo lo rozaba el texto de una cota. En el A/B dio lo mismo según el control (3 mejor, 0 peor), pero cambió dos casquillos más:
- CAS-S-0003 mejoraba poco;
- CAS-S-0015 empeoraba: el símbolo quedaba sobre la etiqueta de la vista «A-A», que el control no ve.

La versión adoptada solo mueve el símbolo si lo atraviesa una línea de cota, que es el error que cuenta el control.

**Decisión:** adoptado (ningún plano empeora).
