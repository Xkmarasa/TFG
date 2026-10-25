# Planos TFG para Inventor: guía de uso

Prototipo para un piloto. Hace tres cosas dentro de Autodesk Inventor 2027:

- **Generar plano:** hace el plano acotado de una pieza de las familias que reconoce (ejes, casquillos, bridas y discos, placas con taladros y escuadras en L) y un informe que justifica cada cota.
- **Revisar plano / Revisar carpeta:** revisa planos que ya existen y da una lista de lo que conviene mirar. No cambia ningún plano.
- **Aprender estilo:** aprende el estilo de acotación de la empresa a partir de 5–20 de sus planos, para generar y revisar con ese estilo.

Todo se ejecuta en el equipo: no se envía ningún plano, modelo ni dato a ningún servidor.

## Requisitos

- Windows y Autodesk Inventor 2027 o posterior. El instalador lo instala en todas las versiones desde la 2027 que encuentre. Las versiones anteriores no se admiten: el complemento usa .NET 8 y la API de Inventor 2027. Probado solo con Inventor 2027 en inglés; con Inventor en otro idioma o en otra versión, toma la plantilla métrica ISO de la propia instalación.
- Nada más: los informes HTML y el aprendizaje del estilo usan el Python que va dentro del paquete (`python\runtime`). Si un paquete no lo lleva, hace falta Python 3.10 o posterior en el equipo; sin ninguno, los planos y las revisiones se hacen igual, pero sin informes.

## Instalación

**Con el instalador** (`PlanosTFG-Instalador.exe`):
1. Cierra Inventor.
2. Ejecuta el instalador. No necesita permisos de administrador. Deja el producto en `%LOCALAPPDATA%\Programs\PlanosTFG` y lo instala en Inventor; si ya había una versión, la sustituye.
3. Abre Inventor.

Como el instalador aún no va firmado, Windows puede avisar de que es de un editor desconocido («Más información» → «Ejecutar de todas formas»).

Para desinstalarlo, con Inventor cerrado: `powershell -ExecutionPolicy Bypass -File "%LOCALAPPDATA%\Programs\PlanosTFG\Instalar-Producto.ps1" -Desinstalar`.

**Con la carpeta del producto:**
1. Copia la carpeta del producto donde quieras dejarla (por ejemplo, `C:\Planos TFG`).
2. Cierra Inventor.
3. En esa carpeta, ejecuta:

   ```powershell
   powershell -ExecutionPolicy Bypass -File Instalar-Producto.ps1
   ```

   El instalador escribe las rutas de esa carpeta y usa el Python incluido (si el paquete no lo lleva, busca uno en el equipo). Para usar otro, añade `-Python "C:\ruta\python.exe"`.
4. Abre Inventor. Los botones están en **Herramientas → Planos TFG**: «Generar plano» en las piezas; «Revisar plano», «Revisar carpeta» y «Aprender estilo» en los dibujos.

Para desinstalarlo: `Instalar-Producto.ps1 -Desinstalar`, con Inventor cerrado.

## Licencia

Si el producto se entrega con licencia, el proveedor da un archivo `licencia.json`. Se deja en la carpeta del producto, junto a `SyntheticGen.AddIn.dll`, o en `%APPDATA%\PlanosTFG`. Sin licencia hay un periodo de prueba de 30 días desde el primer uso. Cuando la licencia caduca o termina la prueba, los botones avisan y no hacen nada; los planos ya hechos no se tocan.

## Configuración

`SyntheticGen.AddIn.json`, en la carpeta del producto:

| Campo | Qué es |
|---|---|
| `Salida` | Carpeta donde se guardan los planos generados, las revisiones y los informes. Por defecto, `Documentos\Planos TFG`. |
| `Perfil` | Perfil de estilo de la empresa (lo escribe «Aprender estilo» si se acepta). Vacío: estilo por defecto (UNE-EN ISO). |
| `Carpeta` | Carpeta de planos que se propone en «Revisar carpeta» y «Aprender estilo». |
| `Repositorio`, `Python` | Los escribe el instalador. |

## Uso

### Generar plano

Con una pieza abierta y guardada, pulsa **Generar plano**. Se trabaja sobre una copia: la pieza original no se toca. El complemento reconoce la familia, hace el plano y abre el plano y su informe. Si algo de la pieza no encaja en la familia, el plano sale como «incompleto» y el informe dice qué falta.

### Revisar plano y Revisar carpeta

Con un dibujo abierto, **Revisar plano** lo revisa; **Revisar carpeta** revisa todos los `.idw` de una carpeta y abre un índice con la nota de cada uno. El informe de cada plano señala:

- **errores de legibilidad:** textos fuera del borde útil, sobre una vista, una nota, una tabla o el cajetín, solapados o sobre líneas;
- **posibles cotas que faltan:** circunferencias y cilindros del modelo que ninguna cota, nota o tabla de taladros define;
- **cotas repetidas** sobre el mismo elemento;
- **escala:** la que indica el plano y no tiene ninguna vista;
- con un perfil de la empresa, **desviaciones de su estilo** y **campos del cajetín** que la empresa siempre rellena y están vacíos.

Cada problema aparece numerado sobre un esquema de la hoja. La nota del plano es «Revisar» si hay errores o posibles cotas que faltan, «Revisar el estilo», «Completar el cajetín», «Con avisos» o «Sin incidencias».

**Cómo leerlo:** es una lista de lo que conviene mirar, no un veredicto. La decisión es de quien firma el plano. En las pruebas con planos propios con defectos inyectados los detectó todos (377 de 377) sin falsas alarmas en los planos limpios; con planos de la empresa hay que comprobarlo en el piloto.

**Medir el revisor con sus planos.** Después de «Revisar carpeta», desde la carpeta `python` del producto y con el Python incluido:

```powershell
runtime\python.exe scripts\revision\validar_revisor.py hoja "<Salida>\_revisiones\_<carpeta>\informes" hoja.csv
```

La hoja se abre con Excel: en cada aviso se marca «sí» o «no» según sea correcto y, en la fila «defectos no señalados» de cada plano, cuántos defectos se vieron que el revisor no señaló. Después:

```powershell
runtime\python.exe scripts\revision\validar_revisor.py precision hoja.csv
```

da la precisión por tipo de aviso y una cobertura estimada.

### Plano de conjunto

Con un conjunto (.iam) abierto y guardado, el botón «Plano de conjunto» de la pestaña Herramientas hace su plano de montaje: el alzado, el perfil y la planta, una isométrica si cabe, la lista de piezas sobre el cajetín y un globo por elemento de la lista. Elige la hoja y la escala, no cambia el conjunto y abre el plano al terminar. Si un componente no se ve en ninguna vista (una tuerca interior, por ejemplo), la planta se cambia por un corte que lo deja ver, y su globo va en el corte. Si ni así se ve, el plano lo avisa, porque se queda sin globo. Un conjunto de 30 piezas tarda unos 11 segundos; uno grande puede tardar más. Los planos se guardan en la carpeta de salida, en `_conjuntos`.

### Aprender estilo

Pulsa **Aprender estilo** y elige una carpeta con 5–20 planos representativos de la empresa. Al terminar enseña lo aprendido y la confianza de cada parámetro (alta, media o baja). Los parámetros de confianza baja conviene revisarlos: el perfil es un archivo JSON legible (`perfil.json`) que se puede corregir a mano. Si se acepta, «Generar plano» y «Revisar plano» lo usan desde ese momento.

Qué dice cada campo del perfil (medidas en cm de papel):

| Campo | Qué controla |
|---|---|
| `Norma.PrimeraFilaCm`, `Norma.PasoFilaCm` | Distancia de la primera línea de cota a la vista y separación entre filas. No pueden bajar de 1,0 y 0,7 (mínimos de la norma). |
| `Norma.LadoHorizontales`, `Norma.LadoVerticales` | Lado preferente de las series: `Arriba` o `Abajo`, `Izquierda` o `Derecha`. |
| `LadoHorizontalesEnTodas`, `LadoVerticalesEnTodas` | Con `true`, ese lado se aplica también en bridas, casquillos y escuadras, en las series que pueden ir a los dos lados de su vista. Con `false`, cada familia sigue con su composición. «Aprender estilo» los pone a `true` si aprendió el lado con confianza media o alta. |
| `TextoRadialHorizontal` | Texto de Ø y radios horizontal (`true`) o alineado con la directriz (`false`). |
| `ToleranciaGeneral`, `RugosidadGeneralRa` | Lo que dice la nota general y la rugosidad general del plano. |
| `Plantilla` | Plantilla `.idw` con el formato y el cajetín de la empresa; vacío, la ISO de Inventor. |
| `Isometrica` | Vista isométrica en una esquina (`Esquina`, `EscalaRelativa`, `Sombreada`); vacío, sin isométrica. |
| `CamposCajetin` | Campos del cajetín que la empresa rellena siempre; el revisor avisa si están vacíos. |

## Limitaciones conocidas

- Genera planos solo de las familias que reconoce; las demás piezas se informan como no reconocidas.
- El revisor busca cotas que faltan en vistas de piezas, no de conjuntos; una hoja sin ninguna cota se trata como ilustración.
- Las tablas de punzonado de chapa (herramientas, sin Ø) no definen el Ø de sus agujeros, así que esos agujeros pueden salir como posibles cotas que faltan.
- Revisa planos `.idw`. Los `.dwg` de Inventor hay que guardarlos antes como `.idw` (Archivo › Guardar como); no revisa PDF ni DWG de AutoCAD.
- Trabaja en el hilo de Inventor: mientras genera o revisa, Inventor no responde.

## Qué pasa con los datos

- Los planos y modelos se leen en el equipo; nada sale de él.
- Las revisiones, informes y perfiles se guardan en la carpeta `Salida`.
- El complemento no cambia los planos que revisa ni las piezas de las que hace el plano (usa copias).
