# Esquinas escalonadas de las chapas de unión por dientes (E-122)

Tras E-121 quedaban incompletas las tres chapas laterales de la trituradora v2.0 de Precious Plastic (`01. 04.12 Side 3mm 2x`, `01.04.15` y `01.04.17`). Son chapas de unión por dientes: un cuerpo rectangular con pestañas que sobresalen de sus cantos para encajar en las ranuras de la chapa vecina. E-121 ya leía sus ranuras, los huecos entre dientes y las esquinas rectangulares. Quedaban los huecos entre una pestaña lateral y el primer diente del canto contiguo: escalones de dos peldaños abiertos en dos cantos, que el clasificador rechazaba porque no son rectángulos (`E-121_huecos_de_chapas_de_corte_laser.md`, apartado 5). Evaluado el 2026-10-26.

## 1. Idea

Un hueco escalonado en una esquina es la unión de varias esquinas recortadas anidadas con la misma esquina de la placa. Por ejemplo, la esquina inferior izquierda de 01.04.15 es la unión de una esquina de 6 × 57,5 (el cuerpo está a 6 mm del canto izquierdo hasta la pestaña lateral) y otra de 15,5 × 3 (y a 3 mm del canto inferior hasta el primer diente). Así se describe en la tabla, con una fila por esquina («Esquina 6×57,5» y «Esquina 15,5×3», las dos en X 0, Y 0), sin un tipo nuevo de elemento: el generador las corta una tras otra y el plano las mide igual que una esquina sola.

## 2. Cambios

- **Clasificador** (`Planos.Geometria/Recortes.Escalera`): se prueba cuando `Clasificar` no reconoce el hueco. El hueco tiene que tocar exactamente dos cantos contiguos y no tener arcos. Sus paredes se pasan a coordenadas desde esa esquina, se juntan las que son caras de un mismo plano y se ordenan: las paredes a lo largo de V, de la más cercana a la más lejana (a₁ < … < aₖ), y las paredes a lo largo de U, de la más lejana a la más cercana (f₁ > … > fₖ). Es una escalera si hay el mismo número de las dos y encadenan: la i-ésima a lo largo de U va de aᵢ₋₁ a aᵢ, y la i-ésima a lo largo de V, de fᵢ₊₁ a fᵢ. Devuelve las k esquinas (aᵢ × fᵢ).
- **Lector** (`LectorPlaca.cs`): si el hueco es una escalera, añade sus k esquinas a las entallas de la placa.
- **Plano** (`PlacaDrawing.cs`):
  - las marcas de varias esquinas en una misma esquina de la placa van una al lado de otra hacia fuera, separadas por el ancho de cada texto (unos 0,27 cm por carácter);
  - la marca de una ventana que no cabe dentro va junto a su esquina superior, del lado del centro de la placa. Antes iba siempre a la derecha, y en una ranura junto al canto derecho caía sobre el contorno.
- **Chapas de prueba propias** (`PlacasHuecos.cs`): un tercio de las esquinas recortadas salen escalonadas (dos esquinas anidadas sin radios).
- **Regla R-P8**: su texto nombra también las esquinas recortadas.

## 3. Pruebas unitarias

`SyntheticGen.Tests`, caso «Esquinas escalonadas»: las escaleras de 01.04.15 en la esquina inferior izquierda y, simétrica, en la superior derecha; la misma con una pared partida en dos caras; y dos que no deben reconocerse, un escalón que vuelve a subir y un hueco abierto en un solo canto. 50 de 50 casos correctos.

## 4. Revisión a ojo

Con el lector nuevo, el plano de 01.04.15 salió con control 100, pero a ojo se veían dos defectos que el control no mira: las marcas de las dos esquinas de la derecha se pisaban («C13C14», separadas 0,65 cm para textos de tres caracteres), y la marca B2 de la ranura de 3 × 10 caía sobre el canto de la pestaña. Se corrigieron con las dos reglas del apartado 2. El control comprueba los textos de las cotas, pero no si dos marcas se pisan entre sí o con el contorno: queda como mejora del control.

## 5. Chapas laterales de la trituradora v2.0

| Chapa | Esquinas leídas | Estado | Control | QA |
|---|---|---|---|---|
| 01. 04.12 Side 3mm 2x (135 × 30 × 3) | 3 × 8,5 arriba y escaleras 3 × 11,5 + 65 × 3 (izquierda) y 3 × 11,5 + 60 × 3 (derecha) abajo | ok | 100 | 100 |
| 01.04.15 (161 × 135 × 3) | escaleras 6 × 57,5 + 15,5 × 3 abajo y 6 × 52,5 + 25,5 × 3 arriba, a los dos lados | ok | 100 | 100 |
| 01.04.17 (135 × 41 × 3) | 3 × 19,5 arriba y las mismas escaleras que 01.04.12 abajo | ok | 100 | 100 |

Las tres se leen ya por completo (`output/e122_lateralesc`). Los QA llevan el aviso de estilo PRO-05 (auxiliar del espesor de más de 10 cm), que no resta.

## 6. Chapas propias

Semilla 7, 30 chapas (`output/e122_chapas30`; el sorteo cambia respecto a E-121 al añadir las escaleras):

| Elemento | Leídos / generados |
|---|---|
| Ventanas y colisos | 62 / 62 |
| Entallas y esquinas recortadas | 55 / 55 |
| de ellas, esquinas recortadas | 35 / 35, con 8 esquinas escalonadas (de dos esquinas cada una) en 8 chapas |
| Chapas leídas por completo | 30 / 30 |
| Planos «ok» | 30 / 30, control 100 y QA 100 en todos |

Revisados a ojo los planos con escaleras (por ejemplo, CHA-S-0015 y CHA-S-0021): las dos esquinas de cada escalera tienen su fila y sus marcas no se pisan.

## 7. Piezas reales

[PENDIENTE: detección en los ocho conjuntos, `output/e122_deteccion`. El lote del 2026-10-26 se cortó después de los dos primeros (prensa de láminas y trituradora v2.0).]

## 8. A/B de las 280 piezas sintéticas

[PENDIENTE: `output/ab/e122` frente a `output/ab/e121`.]
