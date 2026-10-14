# Dataset sintético (SyntheticGen)

Piezas y planos **generados y acotados automáticamente** con `cad/tools/SyntheticGen`. Los criterios de acotación están en [docs/criterios_acotacion_sinteticos.md](../../docs/criterios_acotacion_sinteticos.md).

> ⚠️ **Datos sintéticos, pendientes de verificación humana.** No se mezclan con planos acotados por personas (`dataset/raw/propias`).
>
> Uso previsto en el TFG:
> - probar el extractor y el enlace cota ↔ feature (N1);
> - servir de **baseline de reglas** (Experimento A);
> - una vez verificados y corregidos, aportar **datos con criterio humano** a partir de las correcciones.
>
> Un modelo entrenado solo con estos planos aprendería las reglas del generador, no el criterio de un delineante.

## Contenido (generado con SyntheticGen 1.0)

| Familia | Carpeta | Piezas | Variantes |
|---|---|---|---|
| Ejes escalonados | `ejes/EJE-S-0001 … 0050` | 50 | 3–5 tramos, chavetero con corte A-A, ajuste h6, ranura DIN 471, extremo roscado |
| Bridas y discos | `bridas/BRI-S-0001 … 0050` | 50 | con/sin cubo, 3–8 taladros, agujero H7, corte A-A, taladros cajeados |
| Casquillos con valona | `casquillos/CAS-S-0001 … 0020` | 20 | con/sin valona, agujero H7, chaflanes, taladro de engrase, corte longitudinal |
| Placas con taladros | `placas/PLA-S-0001 … 0080` | 80 | 2–4 × 2 taladros pasantes o roscados, agujero H7, cajera con radios, radios de esquina, corte A-A |
| Escuadras en L | `escuadras/ESC-S-0001 … 0040` | 40 | taladros en ambas alas, radio interior, tres vistas |

Las semillas son reproducibles (SplitMix64 sobre familia e índice) y quedan en cada `pieza.json`.

Cada carpeta contiene:

- `<ID>.ipt`: modelo 3D (Inventor 2027);
- `<ID>.idw`: plano (A3, ISO, proyección europea);
- `<ID>.pdf`: plano exportado para revisarlo sin Inventor;
- `pieza.json`: parámetros de la pieza, semilla, versión del generador y la lista de **cotas**. De cada cota se guarda el id, el tipo, la vista, el valor esperado y el medido, el texto, la **feature 3D que acota**, la **regla** y la **norma** aplicadas, y si se autovalidó.

## Verificación

`verificacion_planos.xlsx`: hoja para revisar los planos (instrucciones en su primera pestaña). Se regenera con:

```bash
.venv\Scripts\python scripts\verificacion\generar_hoja_verificacion.py
```

El script no sobrescribe una hoja con correcciones salvo con `--force`.

## Reproducibilidad

Cada pieza sale de una semilla fija, así que se puede regenerar idéntica:

```bash
dotnet run --project cad\tools\SyntheticGen -- --lote <eje|brida|casquillo|placa|escuadra|placa-general> <desde> <hasta> dataset\synthetic [--rehacer]
```

El lote es **reanudable**: las piezas ya generadas se saltan, salvo con `--rehacer`.
