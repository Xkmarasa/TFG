# Norma y estilo separados, con la edición de cada norma (E-118)

Del 2026-10-25. El autor revisó una propuesta que separa tres niveles: las normas técnicas, el sistema de calidad de la empresa y el estilo propio. Decidió hacerla en versión reducida. Casi todo existía:
- los niveles A/B/C de las decisiones (`Modelo.cs`);
- el catálogo de reglas (`docs/normativa/catalogo_reglas.json`, 39 reglas);
- el perfil de estilo, que al cargarse rechazaba lo que bajara de los mínimos.

Faltaba separar la norma del estilo, que iban mezclados en `PerfilEstilo`, y registrar la edición de cada norma. Quedan fuera, por decisión del autor:
- un gestor documental;
- reglas de sectores concretos (IATF 16949, EN 9100, ISO 13485);
- reglas de GD&T.

## Qué cambia

1. **`PerfilNorma`** (`SyntheticGen.Intenciones/PerfilNorma.cs`), en archivo aparte. Recoge:
   - el sistema de normas: solo ISO. Un perfil que pida ASME, el tercer diedro u otras unidades se rechaza al cargarlo con un mensaje claro; no se implementan;
   - la proyección (primer diedro, UNE-EN ISO 5456-2) y las unidades (mm);
   - la edición de cada norma;
   - los mínimos de presentación: primera línea de cota ≥ 10 mm, separación ≥ 7 mm y R-G3, que ningún estilo puede desactivar;
   - las clases de tolerancia general admitidas (f, m, c y v de la ISO 2768-1).

   Un perfil de empresa puede declarar estos campos en un objeto «Normas»; si no, vale el ISO. **`PerfilEstilo`** se queda con las preferencias y se comprueba frente a los mínimos de su norma. Los perfiles de siempre (`cad/perfiles`), sin ese objeto, se cargan igual.
2. **Ediciones de las normas** (`docs/normativa/ediciones_normas.json`). Es una sola fuente: la incrusta la biblioteca del producto y la copian el catálogo y el informe.
   - La edición ISO se comprobó en el catálogo de iso.org el 2026-10-25; la página de cada norma está enlazada.
   - La edición UNE vigente solo se puede comprobar en AENORmás, así que queda «[PENDIENTE: comprobar]». Lo mismo las normas DIN.
   - No se ha escrito ningún año sin comprobar. Lo más relevante está en la tabla de abajo.
3. **Tolerancia general.** En el producto no se supone. Se anota si el perfil de la empresa la declara; si no, el informe de justificación avisa de que la nota usa la del perfil por defecto.
   - La nota del plano no cambia: los planos con los perfiles de siempre salen iguales.
   - En los sintéticos del TFG no se avisa.
4. **Catálogo de reglas, versión 1.1.** Cada regla lleva cinco campos nuevos:
   - `edicion`;
   - `severidad`: obligatoria para R-G3 y las reglas con valores de tabla normalizada; recomendada para las heurísticas;
   - `ambito`: familias;
   - `version`;
   - `excepciones`: vacías, sin inventar ninguna.

   No hay campos de condición ni de acción: eso está en el código. Lo que el autor complete a mano se conserva al regenerarlo. Al regenerarlo se actualizaron también dos descripciones (R-B5, R-B6) que habían cambiado en los criterios con E-101 y E-102.
5. **Informe de justificación como registro de revisión.** Recoge:
   - las versiones del motor, del catálogo, de las ediciones y de los perfiles de estilo y de norma;
   - las normas usadas, con su edición ISO, la UNE y el estado en ISO;
   - las reglas aplicadas, con su severidad y versión;
   - los avisos: tolerancia general no declarada o no admitida, norma anulada, norma cuya sustituta está en publicación;
   - el campo del cajetín de quien lo aprueba («Approved by», UNE-EN ISO 7200).

   Termina con una frase: el informe registra cómo se ha hecho el plano y con qué normas, pero no certifica su conformidad.

## Ediciones comprobadas en iso.org (2026-10-25)

| Norma del catálogo | Edición ISO | Estado en ISO |
|---|---|---|
| UNE-EN ISO 129-1 | ISO 129-1:2018 (+ Amd 1:2020) | vigente, confirmada en 2023; en revisión (ISO/AWI 129-1) |
| UNE-EN ISO 128 (vistas y cortes) | ISO 128-3:2022 | vigente |
| UNE-EN ISO 286-1 | ISO 286-1:2010 (+ Cor 1:2013) | vigente, confirmada en 2026 |
| **UNE-EN ISO 1302** | **ISO 1302:2002** | **anulada; la sustituye ISO 21920-1:2021** |
| UNE-EN ISO 6410-1 | ISO 6410-1:1993 | vigente, confirmada en 2024 |
| **UNE-EN 22768-1** (nota general) | **ISO 2768-1:1989** | vigente, confirmada en 2022; **la sustituirá ISO 2768 (edición 2), en publicación con fecha 2026-10** |
| UNE-EN ISO 5455 | ISO 5455:1979 | vigente, confirmada en 2025 |
| UNE-EN ISO 5456-2 | ISO 5456-2:1996 | vigente, confirmada en 2025 |
| UNE-EN ISO 6433 | ISO 6433:2012 | vigente, confirmada en 2023 |
| UNE-EN ISO 7200 | ISO 7200:2004 | vigente, confirmada en 2025 |
| ISO 4762 | ISO 4762:2004 | vigente, confirmada en 2023 |
| ISO 9001 (referencia del informe, no regla del plano) | **ISO 9001:2026** | **publicada en 2026-09** (edición 6); anula ISO 9001:2015 |

Dos consecuencias para el trabajo pendiente:
- **Rugosidad:** las reglas R-G1 y R-G2 citan la UNE-EN ISO 1302, cuya base ISO está anulada. Hay que comprobar en AENORmás si la UNE sigue vigente o la ha sustituido la UNE-EN ISO 21920-1 y, en su caso, revisar el símbolo y la cita.
- **Tolerancia general:** la nota «UNE-EN 22768-1 (ISO 2768-m)» depende de la ISO 2768-1:1989, que se va a sustituir. Las fuentes secundarias que citó la sesión Secundario no coinciden sobre la adopción europea; el catálogo de iso.org da la nueva edición en publicación. Cuando se publique y se adopte, hay que revisar la nota.

## Comprobaciones

- **C#:** 47/47. Prueba nueva:
  - se rechazan ASME, el tercer diedro, otras unidades y unos mínimos por debajo de la norma, con mensajes que lo dicen;
  - ninguna edición UNE está escrita sin comprobar;
  - los perfiles de `cad/perfiles` se cargan igual.
- **Python:** 75/75. Pruebas nuevas del registro de revisión y de los campos del catálogo.
- **Producto:** compilado en una carpeta aparte (el Inventor abierto tiene cargada la del paquete), sin bibliotecas de 3DDescomposer ni de Autodesk. La biblioteca lleva las ediciones, y el paquete Python, el catálogo 1.1.
- **A/B** de las 280 piezas de siempre, con las mismas semillas, el modo producto y los perfiles por defecto, frente a `output/ab/e117`:
  - mismo control (99,3; 12 errores);
  - todas las cotas en la misma posición y el mismo texto en los 280 PDF: planos idénticos;
  - los 280 `pieza.json` llevan el registro de la norma y de la tolerancia general.

  En el informe de una brida del lote, el registro da:
  - las versiones (motor, catálogo 1.1, ediciones 1.0, perfiles);
  - las cuatro normas usadas con su edición;
  - las siete reglas con su severidad;
  - dos avisos: ISO 1302 anulada e ISO 2768-1 en sustitución.

  Al ser un sintético, no avisa de la tolerancia. `output/ab/e118` (binario en `output/ab/bin_e118`) es la referencia del próximo A/B.
