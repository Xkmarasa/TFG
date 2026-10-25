# Introducción

## Motivación

En la industria mecánica, cada pieza que se fabrica necesita un plano. Aunque el diseño se haga en 3D, el taller sigue trabajando con planos 2D acotados: definen las medidas que se deben cumplir, las tolerancias, los ajustes y los acabados. Elaborar esos planos consume una parte importante del tiempo de una oficina técnica y exige un conocimiento que no está escrito en ningún sitio de forma completa:

- las normas de dibujo técnico (UNE-EN ISO 128, 129-1, 286, 1302, entre otras) fijan **qué es correcto**;
- pero **cómo se acota bien** una pieza concreta (qué medidas son funcionales, desde qué referencia se acota, en qué vista se entiende mejor una característica) depende de la experiencia del delineante y de las costumbres de cada empresa.

Los programas de CAD actuales, entre ellos Autodesk Inventor, ayudan a proyectar vistas y pueden recuperar automáticamente las cotas del modelo. El resultado, sin embargo, no es un plano de fabricación: sobran cotas, faltan otras, las posiciones se solapan y la elección de vistas es mecánica.

El autor ya abordó el problema en un proyecto previo, **3DDescomposer**, un motor de generación de planos para Inventor basado en reglas y calibración. Ese proyecto dejó dos conclusiones que motivan este trabajo:

1. las reglas escritas a mano no bastan para distinguir un plano profesional de uno generado;
2. los planos históricos de una empresa **no conservan la relación entre cada cota y la característica 3D** que define (se midió un 0 % de enlaces recuperables en 227 planos manuales).

Sin esa relación no se puede aprender qué decisión tomó el delineante.

## Objetivos

**Objetivo general.** Investigar y desarrollar un prototipo capaz de aprender y reproducir las decisiones de acotación y composición de planos de fabricación de piezas mecánicas a partir de su modelo 3D, y evaluar cuantitativamente la calidad de los planos generados frente a la normativa y frente a planos profesionales.

**Objetivos específicos:**

1. Extraer información geométrica y de fabricación de modelos CAD y la semántica de planos existentes.
2. Construir un dataset que relacione cada cota con la característica 3D que define, incluidos datos sintéticos con ese enlace garantizado por construcción.
3. Separar en la arquitectura la **intención** de acotación (qué hay que definir), la **vista** y la **colocación**, de modo que cada capa se pueda aprender o evaluar por separado.
4. Detectar patrones de acotación mediante minería de datos y aprendizaje automático.
5. Generar planos automáticamente mediante un adaptador para Autodesk Inventor.
6. Validar los resultados en tres niveles: normativo, comparativo y humano.
7. Orientar el prototipo a su uso en la industria: justificar cada cota (regla, norma y nivel de decisión), adaptarse al estilo de cada empresa y medir el tiempo que ahorra al delineante. [PENDIENTE: acordar con el tutor esta orientación (duda 18 de `docs/DUDAS_TUTOR.md`).]

En la última etapa (desde E-111), el desarrollo se dedica sobre todo a esa aplicación industrial: probar el sistema con conjuntos reales completos, corregir lo que falla con piezas de máquinas reales y hacer planos de montaje. Cada paso se documenta igual en la bitácora y en esta memoria.

**Restricción transversal:** el proyecto debe realizarse **sin coste económico**: licencias educativas, recursos de la universidad, software libre y fuentes de datos gratuitas.

## Impacto esperado

- **Industria:** reducir el tiempo de elaboración de planos y homogeneizar su calidad, dejando al técnico la revisión y las decisiones que requieren criterio.
- **Académico:** un método reproducible para medir la calidad de un plano sin depender de una nota subjetiva, y un dataset con enlaces cota↔característica, que no abundan en fuentes públicas.
- **Formación:** la separación explícita entre lo que exige la norma y lo que es costumbre profesional es útil también para la enseñanza del dibujo técnico.

[PENDIENTE: relacionar con los Objetivos de Desarrollo Sostenible (anexo A).]

## Metodología

El trabajo sigue un proceso **incremental y guiado por la medición**. Cada cambio del generador se valida antes de adoptarlo:

- pruebas automáticas;
- autovalidación de cada cota contra el modelo;
- comparaciones A/B con las mismas semillas y el mismo analizador de calidad.

Cada paso se registra en una **bitácora técnica** (anexo B), con sus decisiones, problemas, soluciones y pruebas.

La estrategia de arranque fue **validar primero el riesgo técnico** (control de Inventor por su API, disponibilidad de datos con enlace cota↔modelo) antes de invertir en modelos de aprendizaje automático.

## Estructura de la memoria

| Capítulo | Contenido |
|---|---|
| 2 | Estado del arte y trabajo previo |
| 3 | Análisis del problema: requisitos, restricciones, alternativas y plan de trabajo |
| 4 | Diseño de la solución |
| 5 | Desarrollo |
| 6 | Pruebas y resultados |
| 7 | Conclusiones |
| 8 | Trabajos futuros |

Los anexos recogen la relación con los ODS y la bitácora técnica.
