# Complemento «Planos TFG» para Inventor 2027 (V7)

Añade a la pestaña **Herramientas** de las piezas un botón **Generar plano**. Al pulsarlo:

1. Se guarda una copia de la pieza activa en `<Salida>\_entrada`. La pieza abierta no se modifica.
2. Se detecta la familia con los lectores (eje, casquillo, brida o disco, placa o escuadra) y se hace el plano con el pipeline del generador: colocación, control y estado.
3. Si `Python` y `Repositorio` están configurados, se genera el informe de justificación (HTML).
4. Se abren el plano (IDW) y el informe.

En la pestaña **Herramientas** de los dibujos añade **Revisar plano** (V8, E-073), que revisa el dibujo activo sin cambiarlo y abre un informe con:

- los errores de legibilidad (textos fuera del borde, sobre una vista, solapados o sobre líneas) y los cruces;
- las circunferencias que ninguna cota o nota define (posibles cotas que faltan);
- si `Perfil` apunta al perfil de estilo de la empresa (`scripts/estilo/aprender_perfil.py`), lo que se aparta de su forma de acotar;
- la escala indicada que no tiene ninguna vista y, con perfil, los campos del cajetín que la empresa rellena siempre y están vacíos (E-078).

En la misma pestaña (E-079):

- **Revisar carpeta**: revisa todos los planos (.idw) de una carpeta, sin cambiarlos, y abre el índice con la nota de cada uno. Las revisiones quedan en `<Salida>\_revisiones\_<carpeta>`.
- **Aprender estilo**: aprende el perfil de estilo de una carpeta con 5–20 planos de la empresa y enseña la confianza de cada parámetro. Si se acepta, guarda la ruta del perfil en `Perfil`, y desde entonces «Generar plano» y «Revisar plano» lo usan. El perfil queda en `<Salida>\_estilo\<carpeta>\perfil.json`, legible y editable.

Sin diálogos (`SilentOperation`), las dos usan la carpeta del campo `Carpeta` de la configuración, y «Aprender estilo» no cambia la configuración.

Es una herramienta de **demostración**. Trabaja en el hilo de Inventor y bloquea la interfaz mientras genera, y «Generar plano» solo reconoce las cinco familias que tienen lector (el revisor funciona con cualquier plano). Guía para el cliente: `docs/producto/GUIA_DE_USO.md`. Las piezas de demostración comercial tienen que ser propias o de clientes con contrato, nunca de `dataset/externo` ni de las muestras de Autodesk.

En la pestaña **Herramientas** de los conjuntos añade **Plano de conjunto** (E-114): el plano de montaje del conjunto activo, con sus vistas, la lista de piezas y un globo por elemento (`PlanoConjunto`). No cambia ni cierra el conjunto y, si tiene cambios sin guardar, pide guardarlo antes.

## Compilación del producto (E-069)

El complemento que se entrega se compila solo con código propio:

```powershell
powershell -ExecutionPolicy Bypass -File cad\tools\Construir-Producto.ps1
```

Deja en `dist\producto` el complemento, la parte Python del producto (`python\`: informe de justificación y aprendizaje del estilo) y la configuración y el manifiesto `.addin` ya apuntando a ellos. Falla si alguna biblioteca de 3DDescomposer o de Autodesk entra en el complemento o si el paquete Python lleva algo de la investigación. La interop de Inventor no se distribuye (E-088): el complemento usa la que carga Inventor, y `SyntheticGen.exe` la busca en la instalación de Inventor (`InteropInventor.cs`). En ese modo el complemento coloca las cotas sin el optimizador reutilizado y las comprueba con el control propio.

El paquete es trasladable (E-083): la carpeta `dist\producto` lleva el instalador y la guía de uso para el cliente (`GUIA_DE_USO.md`) y se puede copiar a cualquier sitio. Para instalarlo, con Inventor cerrado, desde esa carpeta:

```powershell
powershell -ExecutionPolicy Bypass -File Instalar-Producto.ps1
```

Escribe la ruta real de la DLL en el manifiesto que copia a `%APPDATA%\Autodesk\Inventor 20xx\Addins\` de cada versión instalada desde la 2027 (E-097; guarda el que hubiera como `.anterior`) y, en `SyntheticGen.AddIn.json`, la carpeta `python\` y el intérprete: el de `-Python`, el incluido en el paquete o el primer Python 3.10+ que encuentre.

Licencia (E-096, tarea P5): cada botón comprueba antes una licencia firmada por el autor (`licencia.json`, junto a la DLL o en `%APPDATA%\PlanosTFG`) o el periodo de prueba de 30 días, que se cuenta desde el primer uso (`%APPDATA%\PlanosTFG\primer_uso.txt`). Solo bloquea si el producto se compila con `Construir-Producto.ps1 -ConLicencia`; sin esa opción, como en los pilotos, solo anota el estado de la licencia en `_ultimo_resultado.json`.

Las licencias se emiten con `cad/tools/Licencias`, una herramienta del autor que no va en el producto:
- `dotnet run --project cad/tools/Licencias -- claves <carpeta>` crea las claves (ya creadas el 2026-10-18 en `%USERPROFILE%\.planos-tfg`);
- `... -- emitir <clave_privada.pem> "<cliente>" AAAA-MM-DD licencia.json` emite una licencia;
- `... -- verificar licencia.json <clave_publica.pem>` la comprueba.

La clave pública va en `ClavePublica.cs`. La privada no se sube nunca: está ignorada en `.gitignore` y conviene guardar una copia, porque sin ella no se pueden emitir licencias.

Instalador de un solo archivo (E-095): `powershell -ExecutionPolicy Bypass -File cad\tools\Empaquetar-Producto.ps1` crea `dist\PlanosTFG-Instalador.exe` con IExpress, que viene con Windows. Lleva el paquete comprimido, que al ejecutarlo se descomprime en `%LOCALAPPDATA%\Programs\PlanosTFG` y se instala con `Instalar-Producto.ps1`. Para probarlo sin instalar: `PlanosTFG-Instalador.exe /C /T:<carpeta>` lo extrae, y `instalar.cmd simular` en esa carpeta hace la simulación.

Python incluido (E-087): si en `cad\terceros` está la distribución embebible de python.org (`python-3.x.y-embed-amd64.zip`, ver su README) o se pasa con `-PythonEmbebido`, `Construir-Producto.ps1` la descomprime en `python\runtime` y comprueba que ejecuta los informes. Con `-Simular` solo dice qué escribiría; con `-Desinstalar` quita el complemento y restaura el anterior.

## Instalación (la hace el autor: cambia la configuración de Inventor)

1. Cierra Inventor y compila en Release:

   ```bash
   dotnet build cad/tools/SyntheticGen.AddIn -c Release
   ```

2. Revisa `SyntheticGen.AddIn.json` en la carpeta de salida (`bin\Release\net8.0-windows`):
   - `Salida`: carpeta de los planos;
   - `Repositorio` y `Python`: para el informe; pueden ser `null`;
   - `Perfil`: ruta de un perfil de estilo (`cad/perfiles/*.json`) o `null`.
3. Copia `Autodesk.SyntheticGen.AddIn.addin` a `%APPDATA%\Autodesk\Inventor 2027\Addins\` y comprueba que `<Assembly>` apunta a la DLL compilada.
4. Abre Inventor. El complemento aparece en *Herramientas → Complementos* como «Planos TFG».

Para desinstalarlo, borra el `.addin` de esa carpeta.

## Resultado y prueba automática (E-066)

Cada ejecución deja `<Salida>\_ultimo_resultado.json` con:

- el estado (`ok`, `incompleto`, `error`, `sin_familia`…);
- la carpeta del plano, el IDW y el informe;
- el error, si lo hay, y el registro completo.

Si el botón se ejecuta desde la API con `SilentOperation = true`, el complemento no muestra ningún diálogo ni abre el navegador. Así, una prueba automática no depende de que alguien cierre mensajes:

```powershell
$app = [Runtime.InteropServices.Marshal]::GetActiveObject("Inventor.Application")
$doc = $app.Documents.Open("<pieza propia>.ipt", $true); $doc.Activate()
$app.SilentOperation = $true
$app.CommandManager.ControlDefinitions.Item("TFG.GenerarPlano").Execute2($true)
$app.SilentOperation = $false
Get-Content "$env:USERPROFILE\Documents\Planos TFG\_ultimo_resultado.json"
```

Para recompilar el complemento hay que cerrar Inventor, porque bloquea la DLL cargada.

`cad\tools\Probar-Producto.ps1 -Pieza <pieza.ipt> -Planos <carpeta> -Salida <carpeta> [-Conjunto <conjunto.iam>]` hace esta prueba con los botones del producto instalado (el quinto, «Plano de conjunto», con `-Conjunto`; por ejemplo, el conjunto propio de `scripts/inventor/conjunto_propio.ps1`, E-116): apunta temporalmente `Carpeta` y `Salida` de la configuración del paquete a las carpetas de la prueba (y la restaura al terminar), arranca Inventor si hace falta y dice si cada botón ha funcionado. Conviene repetirla después de recompilar el producto.

## Probar sin instalar

La misma lógica se puede usar desde la consola:

```bash
cad/tools/SyntheticGen/bin/Release/net8.0-windows/SyntheticGen.exe --plano-auto <pieza.ipt|carpeta> <carpeta_salida>
```

`--detectar <pieza|carpeta> <salida.json>` solo informa de la familia detectada.
