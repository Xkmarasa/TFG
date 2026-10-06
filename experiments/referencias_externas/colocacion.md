# Referencias externas: dónde coloca las cotas el delineante (Leister)

**Método.** Revisión visual de los planos 2D de las piezas de Leister (`dataset/externo/leister/`), comparada con lo que hace el generador para bridas y casquillos. Cuatro planos se revisaron completos (125.316, 152.372, 122.924 y 117.955); el resto, en vista reducida. Es una observación cualitativa: no se ha automatizado porque los planos usan plantillas distintas y separar vistas, cotas y rayados por grosor de línea no es fiable. Los planos no se reproducen por sus derechos de autor.

| # | Observación en los planos de Leister | Dónde se ve | Generador v1.0 | ¿Coincide? |
|---|---|---|---|---|
| C1 | Cada Ø se coloca **junto al extremo de la pieza donde está el elemento que mide** (los del tubo en un extremo, los del ala en el otro), apilados por magnitud, el menor más cerca de la vista | 125.316, 125.317, 125.318, 125.319, 127.062, 107.254, 107.282, 122.332, 122.924 | Todos los Ø concéntricos en filas por magnitud **a un mismo lado** del corte (R-B2b) | Parcial: igual el apilado por magnitud, distinto el lado |
| C2 | Longitudes **en paralelo desde una misma cara**, apiladas por magnitud a un lado de la vista | 117.955 (8,5 / 14 / 18,5 / 20,5), 125.317, 125.318 | Igual (R-B5/R-C3 y filas por magnitud, §11) | Sí |
| C3 | Texto de las cotas **alineado con la línea de cota** (vertical en las cotas verticales) | Todos | Texto de las cotas diametrales y radiales **horizontal** (decisión de estilo de la v1.0) | No (estilo) |
| C4 | Algunas cotas **dentro del contorno de la vista**, en huecos interiores del corte | 117.955 (Ø10 y G 1/4"), 122.924 (Ø35 dentro del tubo) | Prohibido: el QA lo cuenta como «texto sobre la vista» | No |
| C5 | **Vista isométrica** en la hoja | 125.316, 152.372, 122.924, 117.955, 125.319 | No se añade | No |
| C6 | Piezas tubulares simples: **una sola vista longitudinal** (exterior o en corte). Con taladros: además, vista circular o cuadrada con el patrón, **nota «4x Ø8,4» con directriz** y corte A-A | 125.31x, 127.062; 152.372, 161.856, 170.998, 117.955 | Vista circular + corte A-A (R-B1/R-C1) y nota N× Ø (R-B4) | Sí, salvo que el generador siempre añade la vista circular |
| C7 | Ø acotados a veces como **cota lineal sin símbolo** en la vista circular (92,5 y 6,4 en 152.372) | 152.372, 107.282, 179.537 | Siempre con símbolo Ø | No (forma equivalente) |

Las diferencias C1, C3, C4 y C5 son decisiones que conviene validar con el tutor antes de cambiar el generador (ver `docs/DUDAS_TUTOR.md`).
