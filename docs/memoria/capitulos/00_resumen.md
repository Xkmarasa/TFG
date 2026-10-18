# Resumen

La elaboración de planos de fabricación a partir de modelos 3D es una tarea que los programas de CAD solo automatizan parcialmente. Un sistema de CAD puede proyectar vistas y recuperar las cotas del modelo, pero no decide qué cotas necesita un taller, en qué vista deben ir ni cómo colocarlas para que el plano sea legible y cumpla la normativa. Esas decisiones las sigue tomando un delineante.

Este Trabajo de Fin de Grado investiga y desarrolla un prototipo de inteligencia artificial para automatizar esas decisiones en piezas mecánicas de maquinaria industrial, con Autodesk Inventor como primer sistema CAD. El trabajo parte de una restricción de coste cero y se orienta a su uso en la industria. Al principio reutilizó para la investigación el código de un proyecto previo del autor; el prototipo final usa solo código propio.

Hasta la fecha se ha construido:

- un **generador de datos sintéticos** que modela piezas paramétricas y produce sus planos acotados siguiendo criterios basados en las normas UNE-EN ISO, registrando para cada cota la característica 3D que define (240 piezas, 3.145 cotas);
- una **arquitectura por capas** que separa la intención de acotación, la elección de vista y la colocación, con una colocación y un control de calidad propios que justifican cada cota con su regla y su norma;
- la **lectura de piezas ajenas** de cinco familias, a partir de su modelo (IPT o STEP), para hacer su plano;
- un **revisor de planos existentes** que señala cotas que faltan o sobran (cada cota unida al elemento del modelo que mide), problemas de legibilidad, de escala y de cajetín, y desviaciones del estilo de la empresa;
- dos usos del **aprendizaje automático**: aprender el estilo de una empresa a partir de pocos planos, como un perfil legible con la confianza de cada parámetro, y reconocer los elementos de una pieza con un modelo entrenado solo con datos sintéticos propios;
- un **método de validación en tres niveles de evidencia**: normativo, comparativo frente a planos de referencia verificados y humano.

La comparación controlada entre versiones muestra mejoras medibles en la legibilidad de los planos y también que los propios validadores deben validarse, porque producen falsos positivos. El revisor detecta los 377 defectos de ocho tipos inyectados en planos propios, sin falsas alarmas en los planos limpios. Es una validación técnica: no mide los errores que comete un delineante. Varias veces, la revisión a ojo encontró defectos que el control automático no veía, y por eso cada cambio se comprueba también así.

[PENDIENTE: completar con la evaluación de planos reales por profesionales y la medida del tiempo ahorrado cuando existan.]

**Palabras clave:** planos de fabricación, acotación automática, CAD, Autodesk Inventor, aprendizaje automático, datos sintéticos, UNE-EN ISO 129-1.

# Resum

[PENDIENTE: traducció al valencià del resum. Es recomana fer-la sobre la versió final del resum, i revisar-la amb el Servei de Promoció i Normalització Lingüística de la UPV o amb un traductor humà.]

**Paraules clau:** plànols de fabricació, acotació automàtica, CAD, Autodesk Inventor, aprenentatge automàtic, dades sintètiques.

# Abstract

Producing manufacturing drawings from 3D models is only partially automated by current CAD systems. They can project views and retrieve model dimensions, but they do not decide which dimensions the shop floor needs, in which view each one belongs, or how to place them so that the drawing is readable and standards-compliant. These decisions are still made by a draughtsperson.

This Bachelor's thesis investigates and develops an artificial-intelligence prototype that automates these decisions for mechanical parts of industrial machinery, with Autodesk Inventor as the first CAD target. The work is carried out at zero cost and is aimed at industrial use. At first it reused code from a previous project by the author for research; the final prototype uses only its own code.

So far it has produced:

- a **synthetic data generator** that models parametric parts and dimensions their drawings following criteria based on the UNE-EN ISO standards, recording for each dimension the 3D feature it defines (240 parts, 3,145 dimensions);
- a **layered architecture** that separates dimensioning intent, view assignment and placement, with its own placement and quality control, which justify every dimension with its rule and standard;
- **reading of third-party parts** of five families from their model (IPT or STEP) to draw them;
- a **reviewer for existing drawings** that flags missing or duplicated dimensions (each dimension linked to the model feature it measures), readability, scale and title-block problems, and deviations from the company style;
- two uses of **machine learning**: learning a company's style from a few drawings, as a readable profile with a confidence for each parameter, and recognising part features with a model trained only on the project's own synthetic data;
- a **three-level validation method**: normative, comparative against verified reference drawings, and human.

Controlled comparisons between versions show measurable improvements in drawing readability, and also that the validators themselves must be validated, because they produce false positives. The reviewer detects all 377 defects of eight kinds injected into the project's own drawings, with no false alarms on clean drawings. This is a technical validation: it does not measure the mistakes a draughtsperson makes. Visual review repeatedly found defects that the automatic check missed, so every change is also checked by eye.

[PENDING: complete with the evaluation of real drawings by professionals and the measured time savings.]

**Keywords:** manufacturing drawings, automated dimensioning, CAD, Autodesk Inventor, machine learning, synthetic data, ISO 129-1.
