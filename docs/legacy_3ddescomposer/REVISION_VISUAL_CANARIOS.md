# REVISIÓN VISUAL DE LOS CANARIOS — hallazgos del usuario, mapeados al sistema (99ª, 2026-08-03)

> **La §7 de las fichas, respondida con planos delante.** Cada hallazgo lleva: componente
> responsable · ¿lo caza el QA hoy? · destino (según FASE 100 y moratoria — nada de heurísticas
> nuevas al optimizador). Los hallazgos alimentan las capas, no parchean el layout.

## P010 — Tapa secundaria

| # | Hallazgo | Componente | ¿Lo caza hoy? | Destino |
|---|---|---|---|---|
| 1 | 5 cotas en <6 cm (flanco derecho del arco); Ø10,50 encajonada | `LocalPressureCost=60`/radio 6 · asignación global | ⚠️ el término existe pero NO alcanzó — coincide con tu diagnóstico: radio/coste insuficientes para esta densidad | ⛔ MORATORIA: no se sube el coste a ciegas (la A/B del confort ya enseñó). El dato queda: candidato a calibración POST-unificación |
| 2 | Extensiones de 60,00 y Ø10,50 cruzan el CONTORNO (ISO 129) | QA `cruce-linea` | ⚠️ **PARCIAL confirmado** — solo cota↔cota | ✅ **EJECUTADO HOY**: métrica observacional `cruces_extension_contorno` en el QA (recuento antes de regla) |
| 3 | 0.005T flotando sin anclaje claro (¿tolerancia de forma?) | Clasificación/representación | ❌ (sin señal de GD&T) | DimensionPlan: `Representation` del DimensionRequirement (4ª entrega) |
| 4 | Desequilibrio 80 % derecha-abajo | `SheetHeatMap` (ON) | ✅ lo MIDE, nadie lo consume para componer | SheetPlan: el reparto por zonas es SU decisión |
| 5 | Ø59,57 dentro del hueco del agujero | Colocación de Ø | ❌ regla de estilo ausente | DimensionPlan/Representation (texto fuera, extensiones tangenciales) |
| 6 | 15,00° comprimida en zona de curvatura | presión local + tamaño de arco | ⚠️ | Ídem #1 + representación angular |
| 7 | 250,00 casi tocando la zona de anotaciones | margen/`fuera-de-hoja` | ✅ margen duro sí; el «casi» no | SheetPlan: `ReservedZones` con holgura declarada |
| 8 | DETALLE A lejos de su origen, radios sin correspondencia | posición de detalle | ❌ regla de proximidad ausente | ⭐ **P1.b lo midió**: 75→84 acercándolo. La correspondencia radio↔arista = DetailContent (P3) |
| 9 | **Falta el radio del arco cóncavo interno** (el lector debe CALCULAR) | cobertura | ❌ — omisión, no colocación | ⭐ **ALTA** → DimensionPlan/cobertura: `ContourDimensionPlanner` no mira arcos internos. Requisito nuevo documentado |
| 10 | Textos que exigen girar el plano (15°, 250) | orientación de texto | ❌ | Regla de estilo ISO 129-1 — observación primero |
| 11 | 448,43 cruza el centro compitiendo con Ø59,57 | ¿posición o Ø? representación | ⚠️ el cruce sí; la ambigüedad no | DimensionPlan/Representation |

## P004 — Semicírculo Ø1990

| # | Hallazgo | Componente | Destino |
|---|---|---|---|
| 1-2 | R995,32 vertical junto al vértice · R252,24 ILEGIBLE dentro del perfil | representación de radios grandes | DimensionPlan/Representation — la familia «arco gigante» no tiene política de texto-fuera |
| 3 | ¿998,05 vs R995,32? sin diferenciar interior/exterior | cobertura/semántica | DimensionPlan: `Reason` obligatorio por cota |
| 4 | 1990,64 casi en el borde | margen | SheetPlan ReservedZones |
| 5 | 70 % de hoja VACÍA con todo apiñado a la izquierda | SheetHeatMap mide, nadie compone | ⭐ SheetPlan — el caso más extremo medible del «vacío sin dueño» |
| 6 | Falta vista de perfil/sección para espesor 3 mm | composición | ViewPlan: `Required(sección/perfil, razón=espesor)` — señal para importancia por pieza |

## P019 — Pieza angular

| # | Hallazgo | Componente | Destino |
|---|---|---|---|
| 7 | Saturación en el vértice del 30° (3 cotas + 2 extensiones en 15×15 mm) | presión local | como P010#1 |
| 8 | ⚠️ **¿20+95=115≠100?** — posible inconsistencia FUNCIONAL | `AnalyzeGeometryConsistency` valida cada cota contra SU geometría (0,01 cm) — las tres pueden ser individualmente correctas y la CADENA no sumar | 🔍 **VERIFICAR EN INVENTOR** (¿100 es el total de ESAS dos?). Si es real: el check de cadena-cerrada existe para redundancia, no para SUMA — hueco de DimensionPlan/cadenas |
| 9-10 | 52,20 dentro de la geometría · 45° comprimido | representación | DimensionPlan/Representation |
| 11 | 70,00/95,40 invadiendo zona de tabla/cajetín | margen | SheetPlan ReservedZones (la InfoZone huérfana otra vez) |
| 12 | Faltan ángulos de aristas inclinadas | cobertura | DimensionPlan/cobertura angular |
| 13 | Desequilibrio | heatmap mide | SheetPlan |

## P100 — Anillo con ranuras

| # | Hallazgo | Componente | Destino |
|---|---|---|---|
| 14 | Textos sobre extensiones (0,50 · 8,00) | solape texto-línea | QA mide solape texto-texto; texto-LÍNEA es el pariente del recuento nuevo — ampliar el observacional |
| 15 | R152/R150/R158 — ¿tres radios o un espesor? | ⭐ LA FICHA YA LO DECÍA: 21 retrieved, 14 borradas por repetición — y AUN ASÍ sobran radios parecidos | `RepetitionPolicy` + Representation: «espesor radial 2 mm» > dos radios |
| 16-17 | Ø304 atravesando el anillo · 2,00 ambiguo | representación | DimensionPlan/Representation |
| 18 | ⭐ **Vistas desperdigadas sin rejilla clara; la circular (principal) relegada a esquina** | composición | **LA evidencia visual de ViewPlan+SheetPlan**: sin vista principal dominante = sin autoridad de composición (FASE 100.1-2) |
| 19 | Cotas de ranuras sin referencia clara (0,50 flotando entre vistas) | asignación cota→vista | `DimensionViewAssignmentPlanner` — caso para su test con ranuras |
| 20 | Zonas vacías + vistas comprimidas + iso enana | SheetPlan | zonas con propietario |

## SÍNTESIS EJECUTIVA

1. **Ningún hallazgo pide más optimizador** — todos caen en Representation (cómo se dibuja una
   cota), Cobertura (qué falta), Composición (vistas/zonas) o calibración post-unificación.
   La revisión CONFIRMA la moratoria con planos delante.
2. **Ejecutado hoy**: `cruces_extension_contorno` (recuento observacional, tu #2) — cuando acumule
   corpus, la regla tendrá número.
3. **Verificación pendiente tuya en Inventor**: P019 #8 (¿20+95 vs 100?) — si es real, es el
   hallazgo más grave (funcional) y define el check de SUMA de cadenas del DimensionPlan.
4. **Los tres requisitos nuevos que esta revisión añade al DimensionPlan**: radio de arcos
   internos (P010#9, ALTA) · ángulos de aristas inclinadas (P019#12) · `Representation` como campo
   de primera clase (medio plano de hallazgos son "cota correcta, representación equivocada").

## PRIMEROS NÚMEROS de `cruces_extension_contorno` (control `20260803_122824`, banco intacto)

Conjunto_Acotado **36** · E01 **29** · **P010 14** · E02 14 · P012 7 · P022 7.

⚠️ **Lectura honesta**: es un recuento CRUDO (techo) — cuenta TODO segmento de cota que cruza una
curva de vista, incluidos cruces legítimos (la línea de un Ø atraviesa su propio círculo por
definición). Tu ojo contó ~2 reales en P010; la métrica marca 14. El refinamiento (solo
extensiones/auxiliares, excluyendo la línea de cota de radiales sobre su propia geometría) es la
siguiente iteración del recuento — ANTES de que esto sea regla, como manda la doctrina. Lo que ya
vale hoy: el RANKING (conjunto y E01 concentran el fenómeno) y la tendencia entre corridas.
