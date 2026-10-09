# Evaluación del revisor de planos (V8, E-073)

Planos propios limpios: 60. Copias con un defecto inyectado y efectivo: 353 (no se cuentan 57 en las que Inventor recolocó el texto y el defecto no llegó a producirse: solape 27, texto_sobre_linea 25, fuera_de_hoja 5).

| Defecto | Copias | Detectados | Tasa |
|---|---|---|---|
| falta_diametro | 50 | 50 | 100 % |
| cota_repetida | 39 | 39 | 100 % |
| texto_sobre_linea | 35 | 35 | 100 % |
| fuera_de_hoja | 55 | 55 | 100 % |
| solape | 33 | 33 | 100 % |
| primera_fila | 21 | 12 | 57 % |
| escala_equivocada | 60 | 60 | 100 % |
| campo_vacio | 60 | 60 | 100 % |
| **Total** | **353** | **344** | **97 %** |

**En los planos limpios:**

- falsas alarmas de cotas que faltan (circunferencias o cilindros): 0 de 60;
- falsas alarmas de cotas repetidas: 0 de 60;
- desviaciones de estilo frente al perfil de su familia: 0 de 60;
- escalas incoherentes: 0 de 60; campos del cajetín vacíos: 0 de 60;
- planos con algún error de legibilidad (incidencias reales del plano, no inyectadas): 3 de 60.

No detectados (primera_fila): CAS-S-0003__primera_fila, CAS-S-0008__primera_fila, CAS-S-0010__primera_fila, ESC-S-0002__primera_fila, ESC-S-0003__primera_fila, ESC-S-0005__primera_fila, ESC-S-0006__primera_fila, ESC-S-0008__primera_fila, ESC-S-0009__primera_fila
