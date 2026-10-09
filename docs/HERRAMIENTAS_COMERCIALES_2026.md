# Herramientas comerciales de generación automática de planos (revisión del 2026-10-07)

Revisión de qué ofrecen los fabricantes de CAD y las empresas emergentes para pasar de un modelo 3D a un plano acotado, comparado con el planteamiento del TFG: intención de dibujo con niveles A/B/C, estilo de empresa, justificación de cada decisión y control de calidad medido.

**Aviso.** Las cifras de esta tabla (porcentajes de acierto o de plano completado) son **afirmaciones de los propios fabricantes**, sin metodología publicada ni verificación independiente. Se citan como tales.

Pendiente: integrar un resumen en el capítulo 2 de la memoria y en la bitácora cuando termine la sesión paralela que está editando esos archivos.

## Fabricantes de CAD

| Producto | Qué hace | ¿Aprende el estilo de la empresa? | Fuente |
|---|---|---|---|
| Autodesk Fusion — *Automated Drawings* | Vistas, cotas y anotaciones automáticas. Combina plantillas, heurísticas e IA; hoy la IA clasifica tornillería para excluirla. Anuncian un modelo de IA para colocar cotas «de forma más natural» | No consta | [Autodesk](https://www.autodesk.com/products/fusion-360/blog/ai-in-manufacturing-automated-drawings-in-autodesk-fusion), [engineering.com (ene. 2026)](https://www.engineering.com/3-ai-features-coming-to-every-cad-program-in-2026/) |
| Autodesk Inventor 2027 | No se ha encontrado generación automática nativa de planos: asistente de IA en lenguaje natural y API de dibujo. La generación automática la cubren complementos de terceros en su tienda | — | [Symetri](https://www.symetri.co.uk/insights/blog/what-s-new-in-inventor-2027-a-guide-to-the-latest-features), [Autodesk Marketplace](https://marketplace.autodesk.com/apps/3cf6305d-30b5-49b4-95cd-5873542b101d) |
| SOLIDWORKS 2026 — *AutoGenerate Drawing* (beta) | Planos de piezas y conjuntos: plantilla y formato, vistas, cortes, cotas, llamadas de taladro (también en archivos importados) y GD&T básico. Se presenta como «punto de partida» que requiere ajustes | No consta | [Solid Solutions](https://www.solidsolutions.co.uk/Blog/2025/11/Assistive-AI-for-Drawing-Creation-Whats-New-in-SOLIDWORKS-Drawings-MBD-2026), [TriMech](https://trimech.com/drawings-whats-new-in-solidworks-2026/) |
| Siemens Solid Edge 2026 | Plano automático de componentes con IA. El usuario elige plantilla, formato y vistas; dicen automatizar el 70–80 % | No consta | [Siemens](https://blogs.sw.siemens.com/solidedge/new-in-designcenter-solid-edge-2026-draft-and-mbd/) |
| Siemens NX | IA en el croquis (NX Sketch) y acotación rápida asistida. No se ha encontrado generación automática de planos con IA | — | [Siemens](https://blogs.sw.siemens.com/thought-leadership/intuitive-design-using-ai-in-nx-sketch/) |
| PTC Creo 12 / Onshape | Creo: acotación automática por reglas en perfiles y placas, y automatización de anotaciones. Onshape: planos automáticos «en desarrollo» | No consta | [PTC](https://support.ptc.com/help/creo/creo_plus/usascii/advanced_framework/To_Automatically_Create_Component_Drawings.html), [engineering.com](https://www.engineering.com/3-ai-features-coming-to-every-cad-program-in-2026/) |

## Empresas emergentes

| Producto | Qué hace | Estilo de empresa | Fuente |
|---|---|---|---|
| **DraftAid** (Toronto; financiación semilla en 2024) | Complemento para Inventor y SOLIDWORKS. Vistas, cotas, anotaciones y cajetín en unos 30 s. Aprendizaje automático, no reglas; la geometría se analiza en su nube (admite STEP). Planos de pieza; conjuntos y soldaduras anunciados para 2026; GD&T «muy pronto». Dicen sacar a producción directa el 95 % en chapa y el ~70 % en fresado; 210.000 planos a finales de 2025; licencia anual desde 200 planos al mes | **Sí:** entrena con los modelos y planos de la empresa y aprende de cada corrección. Dicen pasar del ~70 % inicial al 80–90 % | [FAQ](https://draftaid.io/faq/), [entrevista Xometry](https://xometry.pro/en/articles/ai-draftaid-interview/), [The Fabricator](https://www.thefabricator.com/thefabricator/article/cadcamsoftware/ai-powered-tool-automates-2d-drawing-creation-from-3d-cad-models) |
| **Hanomi** | Planos de piezas y conjuntos con revisión humana obligatoria. Señala lo ambiguo en lugar de inventarlo | **Sí:** con 20–50 planos por familia aprende reglas explícitas (p. ej. «el mayor alojamiento es el dato A»), cajetines y tablas de tolerancias | [Hanomi (sept. 2026)](https://www.hanomi.ai/blog/ai-that-learns-your-drafting-standards) |
| **AIDraft** (Prescient) | Complementos para NX, SOLIDWORKS e Inventor. Detecta elementos críticos, elimina cotas redundantes y dice cumplir ISO, ASME y DIN | Parcial: se adapta a plantillas, cajetines y estilos de anotación | [Prescient](https://www.pre-scient.com/cad-plm-services/aidraft-ai-2d-drawing-automation/) |
| Werk24, CADDi | Leen o gestionan planos existentes; no los generan. CADDi está valorada en 1.200 M$ (sept. 2026) | — | [CB Insights](https://www.cbinsights.com/compare/draftaid-vs-werk24), [Fortune](https://fortune.com/2026/09/15/caddi-manufacturing-startup-valuation-funding-round-series-d-exclusive/) |

## Comparación con el planteamiento del TFG

| Capacidad | Fabricantes de CAD | Empresas emergentes | TFG |
|---|---|---|---|
| Vistas y cotas automáticas | Sí (Fusion, SOLIDWORKS beta, Solid Edge); no nativo en Inventor | Sí | Sí, en 5 familias propias |
| Estilo de cada empresa aprendido de sus planos | No consta | Sí (DraftAid, Hanomi) | Planteado; probado de forma cualitativa con Leister |
| Corrección humana como aprendizaje | No consta | Sí (DraftAid) | Planteado |
| Señalar ambigüedades o dar confianza | No consta | Hanomi señala ambigüedades | Planteado (probabilidad de los modelos) |
| **Justificar cada cota (regla, norma, nivel A/B/C)** | No consta | No consta | **Sí:** cada decisión del `pieza.json` lleva su regla y su norma |
| **Calidad medida y publicada** (legibilidad, cruces, completitud) | No: «punto de partida» | Porcentajes propios sin metodología | **Sí:** QA con R-G3, A/B reproducible y comparación con planos reales |
| Procesamiento local, sin subir la geometría | Sí (integrado en el CAD) | DraftAid usa la nube; el resto no lo indica | Sí (local con Inventor) |
| Normas europeas (UNE-EN ISO) como base | Configurable | AIDraft cita ISO y DIN | Sí |

## Lectura

1. **Generar un plano automático ya no es diferencial.** Los grandes CAD lo están incluyendo como función de serie (SOLIDWORKS y Solid Edge en 2026; Fusion, y previsiblemente Inventor más adelante).
2. **Aprender el estilo de cada empresa también está ocupado.** DraftAid ya lo vende para Inventor y SOLIDWORKS, con clientes, financiación y el ciclo de mejora por correcciones. Hanomi lo hace con reglas explícitas y revisión humana.
3. **Lo que nadie afirma públicamente** es lo que el TFG ya tiene:
   - la justificación trazable de cada cota (regla, norma y nivel A/B/C);
   - el control de calidad medible;
   - una evaluación reproducible frente a planos reales.

   Puede tener valor en sectores con auditoría (aeronáutica, sanitario, defensa, ISO 9001) y en empresas que no suben su geometría a la nube. **Falta comprobar que haya demanda.**
4. **Para el TFG es una ventaja.** Los productos comerciales no publican su metodología ni métricas independientes. El TFG puede aportar el método de evaluación y la representación explicable, y comparar con herramientas de acceso gratuito: Solid Edge tiene una edición gratuita (Community Edition) y Fusion licencias personales y educativas. Antes hay que comprobar si incluyen la función y si sus licencias permiten publicar comparativas.

## Revisores de planos (revisión del 2026-10-09)

Antes de presentar el revisor de planos (V8) se revisó qué hay en el mercado. Todo lo que sigue son afirmaciones de los propios fabricantes; ninguno publica tasas de detección ni de falsas alarmas.

| Herramienta | Qué revisa | CAD y despliegue | Aprende de la empresa |
|---|---|---|---|
| **NexCAD AI Checker** (lanzado en octubre de 2025) | Cotas que faltan, tolerancias incoherentes e incumplimientos de normas; puede aplicar la corrección aceptada | **Inventor** y SOLIDWORKS; no se indica si es en la nube o en local | Sí: guarda correcciones y aprobaciones en una base de conocimiento por empresa |
| **CoLab AutoReview** (desde julio de 2025) | Planos 2D y modelos 3D: información que falta, incoherencias entre hojas, material y acabado, lista de materiales, tolerancias y GD&T | Integraciones con PLM (Windchill, Teamcenter, 3DEXPERIENCE) y CAD (Creo, NX, SOLIDWORKS); plataforma en su nube | Usa las normas y guías que sube la empresa |
| **Leo AI** | Primera revisión del modelo y el plano juntos, frente a ASME Y14.5, con la regla de cada aviso | No se indica | Normas y guías de la empresa |
| **SOLIDWORKS Design Checker** | Reglas fijas de formato: plantilla, capas, cajetín, fuentes, unidades y cotas modificadas a mano. No se documenta ninguna comprobación de cotas que falten | Solo SOLIDWORKS Professional y Premium; en local | Extrae las reglas de un documento de ejemplo («Learn Checks») |

**Lectura para V8:**

1. **Revisar planos con IA también está ocupado**, y NexCAD lo hace precisamente en Inventor. V8 no puede venderse como «el primero».
2. **Lo que no ofrece ninguno públicamente** es lo que V8 ya tiene: funciona en local, sin subir planos ni geometría; cita la regla y la norma UNE-EN ISO de cada aviso; se evalúa con defectos inyectados, con tasas de detección y de falsas alarmas medidas (E-073); y compara con el estilo aprendido de 5–20 planos de la empresa, con la confianza de cada parámetro.
3. **Para el TFG**, la evaluación reproducible con defectos conocidos es una aportación propia frente a herramientas que no publican métricas.
4. **El cajetín** es lo primero que comprueban SOLIDWORKS Design Checker y CoLab. V8 lo comprueba desde E-078 (campos que la empresa rellena siempre, aprendidos de sus planos, y escala indicada frente a la de las vistas).

Fuentes: [DEVELOP3D, NexCAD AI Checker](https://develop3d.com/cad/nexcad-launches-ai-checker-to-eliminate-drawing-errors/) · [CoLab, AutoReview](https://www.colabsoftware.com/post/autoreview-demo-first-pass-ai-checks-for-engineering-drawings) · [Leo AI](https://www.getleo.ai/blog/ai-engineering-drawing-review) · [SOLIDWORKS Design Checker](https://help.solidworks.com/2025/English/swconntutorial/Design_Checker_Overview.htm) · [Javelin, Design Checker](https://www.javelin-tech.com/blog/2019/10/solidworks-standards-compliance-design-checker/)
