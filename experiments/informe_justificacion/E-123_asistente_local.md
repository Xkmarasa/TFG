# Asistente local que explica el informe de justificación (E-123)

El informe de justificación (V2, `drawing_ai.informes.justificacion`) da para cada cota su regla, la norma que la respalda y el nivel de cada decisión (A, B o C). Es completo, pero es una tabla larga: quien revisa un plano necesita antes un resumen en pocas frases de qué se acota, por qué y qué hay que mirar. Este paso añade un asistente que redacta ese resumen con un modelo de lenguaje pequeño que corre en el propio ordenador. Hecho el 2026-12-09; documentado y probado de nuevo el 2026-12-16. Es trabajo del producto y no estaba en el plan de evaluación del 5 de noviembre.

## 1. Requisitos

- **Nada sale del ordenador.** Los planos de un cliente no se pueden enviar a un servicio externo, así que el modelo tiene que ser local.
- **Coste cero y uso comercial posible:** un modelo abierto, servido con Ollama.
- **El modelo no aporta datos.** Las medidas, las reglas y las normas las pone el informe; el modelo solo las redacta. Un modelo de unos 2.000 millones de parámetros puede inventar cifras, y en un plano una medida inventada es el peor error posible.
- **Sin dependencias nuevas** en el producto.

## 2. Cómo funciona

`src/drawing_ai/asistente/explicar.py`:

1. `contexto(informe, cota)` reduce el informe a un texto compacto: la pieza, la familia y la valoración; el control de calidad; las vistas con su motivo; las cotas con su texto, regla, norma, niveles de decisión y estado (hasta 40, o solo la cota pedida); y los avisos y las cotas previstas sin validar.
2. `preguntar(contexto, pregunta)` lo envía a la API `/api/chat` de Ollama en `localhost`, con un mensaje de sistema de siete reglas: usar solo los datos del informe, citar la regla de cada cota entre corchetes, responder «No consta en el informe» a lo que el informe no dice, los niveles A, B y C, nombrar las normas sin explicar su contenido, 120 palabras como máximo y en español. Temperatura 0,2, contexto de 8.192 tokens y sin razonamiento previo (`think: false`).
3. `verificar(respuesta, contexto)` revisa la respuesta y avisa de tres cosas que no pueden venir del informe: una regla que no está en él, un número que no aparece en él y una frase que atribuye contenido a una norma («la ISO … establece…»).
4. Orden de consola: `python -m drawing_ai.asistente <pieza.json> [--cota ID] [--pregunta "…"] [--modelo NOMBRE] [--json]`. Genera el informe con el catálogo de reglas y lo explica; los avisos de `verificar` salen debajo como «[comprobar]».

Solo usa la biblioteca estándar (`urllib`).

## 3. Modelos

Por defecto, `qwen3.5:2b`; como alternativa, `openbmb/minicpm5-2b`. Los dos están descargados en Ollama en el portátil de desarrollo. Según la nota del código, en una comparación con seis casos en un procesador sin gráfica Qwen3.5-2B escribió mejor en español, fue más breve y tardó 74 s de media, frente a 121 s.

[PENDIENTE: los seis casos y sus respuestas no se guardaron. Repetir la comparación con los casos guardados en esta carpeta y con una forma de puntuar las respuestas.]

[PENDIENTE: comprobar la licencia de cada modelo en su ficha (el código indica Apache 2.0 para los dos) antes de distribuirlo con el producto.]

## 4. Problemas y soluciones

| Problema | Solución |
|---|---|
| Qwen3.5 y MiniCPM5 razonan antes de contestar. En un procesador sin gráfica, el razonamiento consumía todos los tokens y la respuesta quedaba vacía. | `think: false`. Si aun así solo llega razonamiento, error claro: subir `max_tokens` o usar un modelo sin razonamiento. |
| Algunos modelos devuelven el razonamiento dentro de la respuesta, entre `<think>` y `</think>`. | Se quita antes de mostrarla. |
| El contexto por defecto de Ollama (4.096 tokens) no basta para un informe con muchas cotas. | Contexto de 8.192 tokens y como mucho 40 cotas en el texto. |
| Con `\w` delante del número, la comprobación de números saltaría «Ø160», porque la Ø cuenta como letra en las expresiones regulares. | Delante del número solo se miran las letras ASCII, así que «Ø160» y «R8» cuentan como 160 y 8. |

## 5. Pruebas

`tests/test_asistente.py`, con un servidor de Ollama simulado (no necesitan el modelo): el contexto lleva las reglas, las vistas y los avisos; el contexto de una sola cota; la verificación detecta reglas y números inventados; avisa si se atribuye contenido a una norma; una explicación de punta a punta; y un error claro si no hay servidor. 6 de 6 correctas; con el resto, 81 de 81 en Python (2026-12-16).

## 6. Qué queda

- La comparación de modelos con casos guardados (apartado 3).
- Integrarlo en el producto: hoy no está en la lista de `scripts/construir_paquete_python.py` ni tiene un botón en el complemento.
- La verificación solo detecta lo que no puede venir del informe; no juzga si la explicación es buena. Para eso hace falta la revisión de un técnico.
