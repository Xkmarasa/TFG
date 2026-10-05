# Resumen

La elaboración de planos de fabricación a partir de modelos 3D es una tarea que los programas de CAD solo automatizan parcialmente. Un sistema de CAD puede proyectar vistas y recuperar las cotas del modelo, pero no decide qué cotas necesita un taller, en qué vista deben ir ni cómo colocarlas para que el plano sea legible y cumpla la normativa. Esas decisiones las sigue tomando un delineante.

Este Trabajo de Fin de Grado investiga y desarrolla un prototipo de inteligencia artificial para automatizar esas decisiones en piezas mecánicas de maquinaria industrial, con Autodesk Inventor como primer sistema CAD. El trabajo parte de una restricción de coste cero y reutiliza el código de un proyecto previo del autor.

Hasta la fecha se ha construido:

- un **generador de datos sintéticos** que modela piezas paramétricas y produce sus planos acotados siguiendo criterios basados en las normas UNE-EN ISO, registrando para cada cota la característica 3D que define (240 piezas, 3.145 cotas);
- una **arquitectura por capas** que separa la intención de acotación, la elección de vista y la colocación, con un optimizador de colocación y un analizador de calidad reutilizados;
- un **método de validación en tres niveles de evidencia**: normativo, comparativo frente a planos de referencia verificados y humano en evaluación ciega.

La comparación controlada entre versiones del generador muestra mejoras medibles en la legibilidad de los planos. También muestra que los propios validadores deben validarse, porque producen falsos positivos.

[PENDIENTE: completar con los resultados de los modelos de aprendizaje automático y de la evaluación frente a planos de referencia cuando existan.]

**Palabras clave:** planos de fabricación, acotación automática, CAD, Autodesk Inventor, aprendizaje automático, datos sintéticos, UNE-EN ISO 129-1.

# Resum

[PENDIENTE: traducció al valencià del resum. Es recomana fer-la sobre la versió final del resum, i revisar-la amb el Servei de Promoció i Normalització Lingüística de la UPV o amb un traductor humà.]

**Paraules clau:** plànols de fabricació, acotació automàtica, CAD, Autodesk Inventor, aprenentatge automàtic, dades sintètiques.

# Abstract

Producing manufacturing drawings from 3D models is only partially automated by current CAD systems. They can project views and retrieve model dimensions, but they do not decide which dimensions the shop floor needs, in which view each one belongs, or how to place them so that the drawing is readable and standards-compliant. These decisions are still made by a draughtsperson.

This Bachelor's thesis investigates and develops an artificial-intelligence prototype that automates these decisions for mechanical parts of industrial machinery, with Autodesk Inventor as the first CAD target. The work is carried out at zero cost and reuses code from a previous project by the author.

So far it has produced:

- a **synthetic data generator** that models parametric parts and dimensions their drawings following criteria based on the UNE-EN ISO standards, recording for each dimension the 3D feature it defines (240 parts, 3,145 dimensions);
- a **layered architecture** that separates dimensioning intent, view assignment and placement, reusing a layout optimiser and a quality analyser;
- a **three-level validation method**: normative, comparative against verified reference drawings, and blind human evaluation.

A controlled comparison between generator versions shows measurable improvements in drawing readability. It also shows that the validators themselves must be validated, because they produce false positives.

[PENDING: complete with machine-learning and reference-benchmark results.]

**Keywords:** manufacturing drawings, automated dimensioning, CAD, Autodesk Inventor, machine learning, synthetic data, ISO 129-1.
