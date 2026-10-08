# Normas de referencia (solo citas; el texto se consulta en AENORmás, Biblioteca UPV)

| Norma | Tema | Reglas del generador que la citan | Apartado contrastado |
|---|---|---|---|
| UNE-EN ISO 128 (serie) | Representación: vistas, cortes, líneas | R-P1, R-B1, R-C1, R-E2b, R-L1 | pendiente |
| UNE-EN ISO 129-1 | Acotación: presentación, series, Ø/R | R-*2, R-*3, R-P2, R-P2b, R-E3… | pendiente |
| UNE-EN ISO 286-1 | Ajustes ISO (H7, h6) | R-P4, R-B3, R-C2, R-E7 | pendiente |
| UNE-EN ISO 1302 / 21920-1 | Estado superficial (Ra) | R-G1, R-G2 | pendiente |
| UNE-EN 22768-1 (ISO 2768-1) | Tolerancias generales | nota general | pendiente |
| UNE-EN ISO 5455 | Escalas | elección de escala | pendiente |
| UNE-EN ISO 5457 | Formatos y marco | plantilla A3 | pendiente |
| UNE-EN ISO 7200 | Cuadro de rotulación | cajetín | pendiente |
| UNE-EN ISO 6410-1 | Representación de roscas | R-E8, R-P3 (roscas) | pendiente |
| DIN 6885-1 / UNE 17102-1 | Chavetas y chaveteros | R-E6 | pendiente |
| DIN 471 | Ranuras para anillos elásticos | R-E9 | pendiente |
| UNE-EN ISO 1101 | GD&T | fuera del MVP | — |

Al contrastar una regla:

1. Anotar el apartado exacto en `docs/normativa/catalogo_reglas.json`, en los campos `apartado`, `contrastada: true` y `nota_contraste`. El script `scripts/informes/catalogo_reglas.py` los conserva al regenerar el catálogo.
2. Cambiar su `FuenteRegla` en el generador a «norma contrastada (apartado …)».
3. Regenerar los informes de justificación (`scripts/informes/informe_justificacion.py`).
4. Registrarlo en la bitácora.
