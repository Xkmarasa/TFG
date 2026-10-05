# Reference Benchmark

Casos de referencia para validar el generador en tres niveles: **normativo**, **comparativo** y **humano**. El diseño completo está en [`docs/VALIDACION_TRES_NIVELES.md`](../docs/VALIDACION_TRES_NIVELES.md).

```
references/<familia>/<ID>/   model.ipt · reference.idw · reference.pdf · metadata.json · links.json
annotations/                 evaluaciones y correcciones humanas (ciegas)
standards/                   solo referencias bibliográficas por regla (los PDF de AENORmás NO se copian)
evaluators/                  configuración de los validadores
results/<versión>/           scorecards por caso y resumen por versión del generador
schemas/                     JSON Schema de metadata.json y links.json
```

## Reglas

- Cada caso lleva un `metadata.json` válido. Se comprueba con:

  ```
  .venv\Scripts\python scripts\validacion\validar_benchmark.py
  ```

- **Nivel de confianza** según la procedencia del plano:
  - **GOLD:** plano revisado por alguien con formación en dibujo técnico;
  - **SILVER:** plano de una fuente fiable sin revisor;
  - **BRONZE:** plano de un repositorio público.
- Los `.ipt`, `.idw` y `.pdf` de terceros **no se versionan** (están en `.gitignore`). Solo se versionan los metadatos, los enlaces y los resultados.
- **Nunca** se incluyen los planos de la empresa del proyecto previo, 3DDescomposer (bitácora E-004).
- Los datos de una empresa colaboradora van en `benchmark_privado/`, fuera del repositorio, con autorización escrita.

## Estado

Vacío. Los primeros casos previstos son:

- `EJE-R-001`: eje_001 acotado a mano por el autor;
- ejercicios de Expresión Gráfica de la UPV;
- Inventor Sample Files.
