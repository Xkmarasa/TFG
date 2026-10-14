# Cómo conseguir evaluación profesional sin presupuesto (tareas A2, A5, A7, A10 y A11)

**Objetivo inmediato:** 10 planos o piezas reales evaluados por un profesional, aunque solo sean diez. Es la evidencia que más falta, tanto para el TFG (nivel C de la validación) como para presentar el proyecto a una empresa (`docs/DOSIER_ANALISIS_EXTERNO.md`, §11).

## A quién escribir, por orden

1. **El tutor y profesores de Expresión Gráfica u Oficina Técnica de la UPV** (A1, A2, A7): ejercicios corregidos con IPT + IDW, y evaluar planos generados.
2. **Delineantes y oficinas técnicas pequeñas que trabajen con Inventor** (A10, A11): revisar algunos de sus planos con el revisor y decir qué avisos son correctos.
3. **Talleres de mecanizado** que reciben planos: qué errores les llegan y cuánto cuestan.

Meta: una sola persona con experiencia que acepte, no veinte respuestas.

## Mensaje

> **Asunto:** Colaboración breve para validar un TFG de la UPV sobre planos de fabricación
>
> Hola, [nombre]:
>
> Soy estudiante de Ingeniería Informática en la UPV. En mi TFG estoy desarrollando, con Autodesk Inventor, un sistema que **genera planos de fabricación acotados** y **revisa planos existentes**: señala cotas que faltan o sobran, textos ilegibles, la escala o el cajetín, y explica cada aviso con la regla y la norma UNE-EN ISO que lo justifica.
>
> Busco a alguien con experiencia que me diga si lo que hace es correcto. Le propongo algo muy acotado, a elegir:
>
> - **Revisar 10–20 de sus planos con la herramienta**, en su propio equipo y en una sesión de unos 45 minutos, y marcar qué avisos son correctos. Ningún archivo sale de su equipo y no se publica nada sin su permiso; puede quedarse con el informe de revisión.
> - O **valorar 10 planos generados por el sistema** (piezas propias, sin datos suyos) y decirme qué corregiría y cuánto tardaría.
>
> Si le interesa, le enseño antes una demostración de 10 minutos. Puedo firmar un acuerdo de confidencialidad y anonimizar todo lo que aparezca en el TFG.
>
> Muchas gracias por su tiempo.
>
> [Nombre] · Grado en Ingeniería Informática, UPV · [contacto]

Antes de enviarlo, acordar con el tutor la orientación (duda 18 de `docs/DUDAS_TUTOR.md`) y no prometer resultados comerciales.

## Qué llevar a la sesión

- El complemento instalado (o un portátil con Inventor) y la guía `docs/producto/GUIA_DE_USO.md`.
- Tres ejemplos propios preparados: un plano correcto, uno con defectos y uno difícil.
- Qué pedir a quien trae planos: los `.idw` con sus `.ipt` (el revisor usa el modelo para comprobar los cilindros) y de Inventor 2027 o anterior. Si los tiene en `.dwg` de Inventor, que los guarde antes como `.idw` desde Inventor: el revisor aún no abre DWG (E-089). Los PDF y los DWG de AutoCAD no sirven.
- La hoja de validación (E-085): tras «Revisar carpeta» (o `--revisar` + `informe_revision.py`), `python scripts/revision/validar_revisor.py hoja <revisiones>/informes hoja.csv` da un CSV que se abre con Excel, con una fila por aviso para marcar «sí/no» y una por plano para anotar cuántos defectos no señaló el revisor. Después, `python scripts/revision/validar_revisor.py precision hoja.csv` da la precisión por tipo de aviso y la cobertura estimada. También viene en el paquete del producto (`dist\producto\python`).
- Para el generador: el protocolo de tiempos (`docs/PROTOCOLO_MEDIDA_TIEMPO.md`): cuánto tarda en corregir el plano generado frente a hacerlo desde cero.

## Qué medir en cada plano

| Medida | Pregunta |
|---|---|
| Cobertura | ¿Están todas las cotas necesarias? |
| Corrección | ¿Cada cota mide lo que dice? |
| Redundancia | ¿Sobra alguna cota? |
| Legibilidad | ¿Hay textos solapados, sobre líneas o cruces? |
| Criterio de delineación | ¿Las cotas están colocadas y agrupadas como lo haría él? |
| Tiempo | ¿Cuánto tarda en corregir el plano frente a hacerlo desde cero? |
| Revisor | De cada aviso, ¿es correcto? ¿Qué defectos no señaló? |

Fijar los criterios **antes** de ver los resultados.

## Registro de cada evaluación

| Fecha | Evaluador (anonimizado) | Experiencia | Planos y procedencia | Permiso o licencia | Qué se evaluó | Dónde están los resultados |
|---|---|---|---|---|---|---|
| | | | | | | |

- Registrar siempre la procedencia y el permiso de cada plano. Que un archivo sea gratuito (GrabCAD, catálogos) no permite usarlo en un producto comercial.
- Los planos de una empresa no se suben al repositorio; solo los resultados agregados y anonimizados.
- Presentar los resultados reales **separados** de los sintéticos, con los casos malos incluidos: definen las limitaciones de la primera versión.
