# Protocolo de medida del tiempo ahorrado y de las correcciones

Capacidad V1 del plan (`docs/PLAN_COMERCIAL.md`). Sirve a dos objetivos:

- **TFG:** es la parte de la validación humana (nivel C) que se puede medir en minutos.
- **Venta:** es lo que se entrega en un piloto.

Es la única medida que responde a la pregunta del cliente: «¿cuánto tiempo me ahorra?».

## Qué se mide

| Medida | Definición |
|---|---|
| **T_manual** | Minutos para delinear el plano **desde cero** en Inventor a partir del modelo 3D, con la plantilla y los criterios de la empresa (o de la norma, en el TFG), hasta darlo por terminado. |
| **T_revisión** | Minutos para **revisar y corregir** el plano generado hasta darlo por terminado con el mismo criterio. |
| **T_máquina** | Segundos que tarda el generador en hacer el plano (`segundos` en `pieza.json`). Se informa aparte: no es tiempo de una persona. |
| **Correcciones** | Número de cambios hechos al plano generado, por tipo (tabla siguiente). |
| **Aceptado sin cambios** | Sí si el plano generado se da por bueno sin tocarlo. |

**Tipos de corrección:**

| Tipo | Ejemplo |
|---|---|
| `falta` | Falta una cota necesaria para fabricar. |
| `sobra` | Cota redundante o duplicada. |
| `valor` | Valor, tolerancia, ajuste o rugosidad incorrectos. |
| `vista` | Hay que añadir, quitar o cambiar una vista o un corte. |
| `legibilidad` | Hay que mover una cota porque se lee mal: texto sobre líneas, cruces, aglomeración. |
| `estilo` | Cambio por preferencia, sin que hubiera error: lado, orientación del texto, forma de acotar. |
| `otra` | Cualquier otra; se explica en las notas. |

## Diseño

- **Piezas.** Por cada familia, al menos **5 piezas** en cada modo; en un piloto, al menos 10 de la familia del cliente. Se eligen al azar, no las que mejor salen.
- **Modos cruzados.** La misma persona no delinea a mano una pieza y luego revisa su versión generada, porque la segunda vez ya la conoce. Se reparten las piezas en dos grupos (A y B) por familia:
  - el evaluador 1 hace A a mano y revisa B;
  - el evaluador 2 hace al revés.
  - Con un solo evaluador (por ejemplo, el autor), se separan los grupos y se deja al menos un día entre los dos modos.
- **Orden.** Aleatorio dentro de cada sesión. Una persona no mide más de 2 horas seguidas.
- **Cronómetro.**
  - Empieza al abrir el archivo y termina al guardar el plano terminado.
  - Las interrupciones no cuentan.
  - Incluye el cajetín y las notas.
  - No incluye modelar el 3D.

## Registro

Cada medida es una fila de un CSV con la cabecera de `benchmark/tiempos/registro_plantilla.csv`. Los archivos rellenados van a `benchmark/tiempos/registros/`. Columnas:

- `fecha`, `evaluador` (un código, no el nombre), `pieza`, `familia`;
- `modo`: `manual` o `revision`;
- `minutos`;
- `aceptado_sin_cambios`: `si` o `no`, solo en revisión;
- una columna por tipo de corrección, con su número, solo en revisión;
- `notas`.

## Cálculo

```
python scripts/validacion/tiempos.py [<carpeta o csv>…]
```

El script escribe `benchmark/results/tiempos.md` con estos datos, por familia y en total:

- mediana de T_manual y de T_revisión;
- **ahorro** = 1 − mediana(T_revisión) / mediana(T_manual), con su **intervalo de confianza del 95 %** por remuestreo (bootstrap de piezas);
- planos aceptados sin cambios;
- correcciones por plano y por tipo;
- T_máquina medio de esas piezas, si se encuentran sus `pieza.json`.

Con menos de 3 medidas en un modo, no da el ahorro de esa familia.

**Criterio del plan:** el piloto se da por bueno si el ahorro es de **al menos el 50 %** y el cliente está dispuesto a pagar (fase 1 de `docs/PLAN_COMERCIAL.md`).

## Licencias y datos

- **En el TFG:** piezas sintéticas del dataset, la licencia educativa de Inventor y evaluadores voluntarios. Los resultados se publican en la memoria.
- **En un piloto:**
  - piezas, plantilla y licencia de Inventor del cliente, con un acuerdo de confidencialidad;
  - los registros se quedan fuera del repositorio público, y en la memoria solo aparecen agregados si el cliente lo autoriza.
