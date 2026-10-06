# Referencias externas (pares 3D ↔ plano de fabricante)

Separadas de los datos sintéticos (`dataset/synthetic`) y de los humanos del autor. Las descarga **a mano el autor** con su cuenta (TraceParts pide CAPTCHA e inicio de sesión; no se automatiza). Los archivos del fabricante (PDF, STEP, DXF…) **no se publican** (`.gitignore`): en el repositorio solo van las fichas (`*/fichas.json`).

Grados: **GOLD-A** (plano real del fabricante, vectorial, con valores), **SILVER-catálogo** (cotas con letras y tabla, imagen), **SOLO-3D** (sin plano). Uso previsto: evaluar las reglas del generador frente a decisiones humanas reales, no entrenar (son pocas piezas).

- `leister/` — 13 piezas de la web de Leister (STEP + PDF + DXF); 11 GOLD-A; 179.537 sin PDF 2D publicado (se usa el DXF); 107.254 sin STEP publicado (solo plano). Ver `leister/fichas.json`.
- `traceparts/` — piloto del 2026-10-06 (Leister 125.316, HepcoMotion BHF 16 y BEF 8, ANR CYEN01050109).
