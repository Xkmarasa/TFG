# Plantilla para dar de alta una familia de piezas (V4)

**Objetivo:** que la familia de un cliente (un piloto) se pueda añadir en días, con un procedimiento fijo y medible. La escuadra en L (E-062) es el ejemplo completo más reciente; cada paso remite a sus archivos.

El esqueleto de los archivos se crea con:

```bash
python scripts/familia/nueva_familia.py <clave> <Clase> "<Nombre legible>" <COD> <carpeta>
# p. ej.: python scripts/familia/nueva_familia.py pasador Pasador "Pasador cilíndrico" PAS pasadores
```

El script escribe cuatro archivos nuevos (`SyntheticGen.Intenciones/Familia<Clase>.cs` con los parámetros y las intenciones, y `<Clase>.cs`, `<Clase>Drawing.cs` y `Lector<Clase>.cs` en `SyntheticGen`) con la estructura y los puntos que hay que rellenar marcados con `PENDIENTE`. Después lista dónde hay que registrar la familia. No toca ningún archivo existente ni sobrescribe nada. El esqueleto compila desde el primer momento (comprobado con una familia de prueba que luego se borró): cada función por programar lanza una excepción «PENDIENTE».

## 0. Antes de programar (con el cliente)

1. **Qué varía.** Lista de parámetros de la familia, con su rango real, a partir de 10–20 piezas del cliente. Ejemplo: `EscuadraParams(Lh, Lv, T, B, Ri, DTaladro, XsHorizontal, YsVertical, Zs)`.
2. **Cómo se acota.** Para cada elemento, qué cota lleva, desde qué referencia y en qué vista: son las **intenciones**. Se apuntan con su regla y la norma (UNE-EN ISO 129-1, 1101…) y se contrastan con los planos del cliente.
3. **Estilo.** Se aprende de sus planos con `SyntheticGen --estilo` y `scripts/estilo/aprender_perfil.py` (V6); no hace falta programarlo.

## 1. Parámetros (`SyntheticGen.Intenciones/Familia<Clase>.cs`)

Un `record` con los parámetros en mm y su comentario: sistema de coordenadas del modelo (dónde está el origen y hacia dónde va cada eje). Sin dependencias de Inventor. Las familias antiguas los tienen en `Parametros.cs`; las nuevas, junto a sus intenciones.

## 2. Intenciones (`Intenciones<Clase>.Derivar`, en el mismo archivo)

Una función `List<DimensionIntent> Derivar(<Clase>Params p)` que decide **qué** acotar: identificador, tipo, valor, elemento, regla, norma, vista permitida, orientación y grupo (serie). Es lo que justifica cada cota en el informe. Se prueba sin Inventor en `SyntheticGen.Tests`.

## 3. Modelo (`<Clase>.cs`)

- `Sample(Random)`: parámetros al azar dentro de los rangos reales (dataset sintético y pruebas).
- `BuildPart(app, p, ruta, log)`: el IPT a partir de los parámetros (bocetos, extrusiones, taladros).

## 4. Plano (`<Clase>Drawing.cs`)

- `Build(app, pieza, p, id, log)`: vistas (plan de vistas de las intenciones), anclas sobre la geometría real y creación de cada cota aceptada con `DrawingKit`. La colocación final y el control los hace el pipeline común (`Batch.Finalizar`): no se programan por familia.
- `Familia<Clase> : IFamilia`: código (3 letras), carpeta, nombre, `Sample` y `Build`.

## 5. Lector (`Lector<Clase>.cs`)

`Leer(PartDocument)`: parámetros a partir de un IPT o STEP del cliente, con lo **no reconocido** y los **avisos**. Es lo que permite hacer el plano de las piezas reales. Tiene que devolver los mismos parámetros que generaron una pieza sintética.

## 6. Registro

- `PlanoPieza.Alinear<Clase>`: lleva la copia de la pieza del cliente al sistema de coordenadas que espera el builder (ver `AlinearEscuadra`).
- `PlanoPieza.Familias`: lectura, alineación de la copia y builder.
- `PlanoPieza.Volumen`: volumen a partir de los parámetros, para la detección automática de la familia (±25 %).
- `PlanoPieza.Detectar`: posición en el orden de prueba (de la más específica a la más general).
- `Program.cs`: `--lote <clave>`, `--leer-<clave>` y `--plano-<clave>`.

## 7. Validación (criterios para darla por buena)

| Prueba | Comando | Criterio |
|---|---|---|
| Intenciones | `dotnet run --project cad/tools/SyntheticGen.Tests` | Casos nuevos correctos |
| Lote sintético | `SyntheticGen --lote <clave> 1 20 <salida> --producto` | 20/20 «ok», todas las cotas comprobadas en el modelo |
| Control | `control` de cada pieza.json | Sin errores; avisos revisados a mano |
| Lectura exacta | `--leer-<clave>` sobre el lote y `scripts/lectura/comparar_lectura.py` | Parámetros leídos = generados en 20/20 |
| Detección | `SyntheticGen --detectar <lote> <salida.json>` | La familia nueva y las demás, sin confusiones |
| Piezas del cliente | `--plano-auto` sobre sus IPT | Plano «ok» o «incompleto» con lo no reconocido explicado |
| Revisor | `--revisar` sobre los planos | Sin incidencias graves |

**Medida del tiempo (V4):** anotar las horas de cada paso (0 a 7) con la plantilla de `docs/PROTOCOLO_MEDIDA_TIEMPO.md`. Es el dato que el plan comercial pide para «dar de alta una familia en días». [PENDIENTE: primera medida, con una familia real.]
