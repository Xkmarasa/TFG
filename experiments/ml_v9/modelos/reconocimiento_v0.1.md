# Modelo de reconocimiento de elementos v0.1

Generado por `scripts/ml/entrenar_modelo.py` el 2026-10-25 (commit f748690). Modelo guardado en `output/modelos/reconocimiento_v0.1.joblib` (fuera de git).

- **Modelo:** RandomForest (300 árboles, class_weight=balanced, min_samples_leaf=2) con calibración isotónica (GroupKFold 5 por piezas).
- **Entrenamiento:** 15522 caras de 840 piezas propias (piezas genéricas, chapas y las cinco familias sintéticas).
- **Licencia de Inventor con que se generaron los datos:** educativa. **Uso:** solo desarrollo interno (datos generados con la licencia educativa de Inventor); para el producto, regenerar los datos con la licencia comercial y volver a entrenar.
- **Rasgos:** 32 (area_rel, area_mm2, radio_mm, radio2_mm, radio_rel, dir_larga, dir_media, dir_corta, convexidad, coaxial, aristas, bucles, vecinas, vec_plano, vec_cilindro, vec_cono, vec_toro, vec_otras, pos_larga, pos_media, pos_corta, extension_rel, entre_opuestas, barrido_deg, vec_cil_convexo, vec_cil_concavo, tipo_plano, tipo_cilindro, tipo_cono, tipo_toro, tipo_esfera, tipo_libre).

## Datos

| Archivo | Uso | Filas | SHA-256 |
|---|---|---|---|
| `output/caras/genericas.jsonl` | entreno | 8625 | `e3f3af260b9fa294…` |
| `output/caras/chapas.jsonl` | entreno | 3394 | `0bf51fcd3f7fbff6…` |
| `output/caras/sinteticos.jsonl` | entreno (familias) | 3503 | `9739eebba3cd7209…` |
| `output/caras/lectura_pp.jsonl` | evaluación | 227 | `0991dd3cad8e6f41…` |
| `output/caras/lectura_leister.jsonl` | evaluación | 28 | `75bae7f53b7d24cb…` |
| `output/caras/conjuntos/nist_mtc.jsonl` | evaluación (conjuntos) | 16 | `6cc4ccaefc0defba…` |
| `output/caras/conjuntos/pp_extrusion_v2.jsonl` | evaluación (conjuntos) | 56 | `c262c3f01fe28a5b…` |
| `output/caras/conjuntos/pp_shredder_v2.jsonl` | evaluación (conjuntos) | 22 | `31d070c3a87e62c5…` |
| `output/caras/conjuntos/pp_injection_v2.jsonl` | evaluación (conjuntos) | 64 | `749e6e5df60f98c4…` |
| `output/caras/conjuntos/pp_compression_v2.jsonl` | evaluación (conjuntos) | 127 | `06c1750f3683ccb1…` |
| `output/caras/conjuntos/pp_sheetpress.jsonl` | evaluación (conjuntos) | 113 | `d7109bd6e3733bf4…` |
| `output/caras/conjuntos/pp_extrusion_pro.jsonl` | evaluación (conjuntos) | 92 | `19c4512fb651630a…` |
| `output/caras/conjuntos/pp_shredder_pro.jsonl` | evaluación (conjuntos) | 89 | `7dd862ca78485bbd…` |

## Evaluación

**Por familias** (protocolo de E-104 a E-109: entrenado con genéricas + chapas, la familia fuera), F1 macro:

| bridas | casquillos | ejes | escuadras | placas | Media |
|---|---|---|---|---|---|
| 1.00 | 0.95 | 0.80 | 0.95 | 0.97 | 0.93 |

**Piezas reales** (de terceros, solo evaluación; etiquetas de su lectura con reglas):

| Modelo | Evaluación | Piezas | Caras | Exactitud | F1 macro | ECE | Revisadas (0,8) | Errores a revisión (0,8) |
|---|---|---|---|---|---|---|---|---|
| Genéricas + chapas (como E-109) | referencia | 26 | 255 | 0.957 | 0.97 | 0.025 | 11 % | 100 % |
| Genéricas + chapas (como E-109) | conjuntos | 58 | 399 | 0.987 | 0.99 | 0.039 | 11 % | 100 % |
| Genéricas + chapas (como E-109) | todas | 84 | 654 | 0.976 | 0.99 | 0.028 | 11 % | 100 % |
| v0.1 (todo lo propio) | referencia | 26 | 255 | 0.976 | 0.99 | 0.021 | 7 % | 100 % |
| v0.1 (todo lo propio) | conjuntos | 58 | 399 | 0.997 | 1.00 | 0.030 | 4 % | 100 % |
| v0.1 (todo lo propio) | todas | 84 | 654 | 0.989 | 1.00 | 0.025 | 5 % | 100 % |

F1 por clase del modelo final en todas las piezas reales: base 0.99, chaflan 1.00, redondeo 1.00, taladro 0.99. Clases que no hay en las piezas reales y el modelo predice por error: ranura (5 caras).

**Alcance.** Solo se pueden etiquetar las piezas que su lector reconoce por completo, que son las sencillas de cada familia (placas, casquillos, bridas y ejes). Las cifras en piezas reales no valen para piezas complejas, que siguen sin verdad.

**Notas.** Primera versión registrada: rasgos de E-109, entrenada con todo lo propio; evaluación real ampliada con los conjuntos de E-111 (lector de E-112).

