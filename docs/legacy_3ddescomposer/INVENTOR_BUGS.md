# Bugs y semántica real de la API COM de Inventor (conocimiento acumulado)

> Consolidado desde las secciones §4/§5 del contexto histórico ([HISTORIAL_TANDAS_1.md](HISTORIAL_TANDAS_1.md))
> en la 36ª tanda. Es el activo más caro del proyecto: cada entrada costó horas de corridas
> reales. **Leer antes de escribir cualquier llamada COM nueva.** Al descubrir un bug nuevo,
> añadirlo aquí (no solo en el historial) con el síntoma, la causa y el workaround.

## ⚠️ PRECONDICIÓN: `--comparar-decisiones` exige `--decisiones` ANTES (94ª, 2026-07-30)

`--comparar-decisiones <corrida> <corpus>` empareja los `*.decisions.json` de la corrida contra los del
corpus humano. **Esos ficheros NO los escribe `--generate`**: los produce el verbo **`--decisiones
<carpeta>`** en una pasada COM aparte (37 planos ≈ pocos minutos, con Inventor).

Sin ese paso el comparador dice:

```
Emparejando por nombre: 0 generado(s) vs 170 manual(es).
Ningún plano casó por nombre entre las dos carpetas.
```

y sale **exit 2**. **Parece una avería y es un paso que falta.** Cuesta caro porque las corridas
ANTIGUAS sí los tienen (alguien corrió `--decisiones` en su día), así que el mismo comando funciona en
la referencia y falla en la corrida nueva — que es la peor forma de fallar.

**Secuencia correcta para medir Behaviour de una corrida nueva:**
```powershell
dotnet src\App\bin\Debug\net8.0-windows\App.dll --decisiones "<ruta ABSOLUTA a output\<corrida>\Planos>"
dotnet src\App\bin\Debug\net8.0-windows\App.dll --comparar-decisiones "output\<corrida>" "<corpus 227_idw>"
```

## Técnicas de diagnóstico (usar SIEMPRE antes de iterar a ciegas)

- **Firma por reflexión, semántica por miniproyecto.** El interop
  (`...\Inventor 2027\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll`) cargado por
  reflexión da tipos/orden/opcionales correctos sin abrir Inventor — pero NO dice qué
  combinaciones de valores acepta cada método en runtime. Si una llamada compila pero falla
  (E_INVALIDARG/E_FAIL), no iterar sobre la tubería completa (10–15 s por intento × piezas):
  miniproyecto de consola descartable que abre UN documento pequeño y prueba variantes
  imprimiendo `[OK]`/`[FAIL]`. Casos resueltos así: `Balloons.Add`, sesión degradada.
- **Los volcados de Windows Error Reporting son la fuente de verdad de un crash nativo.**
  `%LOCALAPPDATA%\Temp\Inventor*.dmp` + `.txt`/`.tmp` compañeros contienen un XML (`CERData`)
  con la excepción real (`ACCESS_VIOLATION`, módulo, `accessing_null_ptr`) y las últimas ~20
  peticiones COM antes de morir. Comparar volcados de días distintos discrimina "esta operación
  está rota" de "esta instalación es inestable en general".
- **Reproducir DESPUÉS de aplicar un fix.** Un fix "sensato" (p.ej. cerrar documentos
  emparejados) puede no ser la causa: si el fallo reaparece en el mismo punto, la hipótesis
  estaba mal aunque el fix fuera correcto como higiene.

## Estabilidad de la sesión / RPC (el problema estructural)

- **Inventor 2027 en esta instalación es inestable bajo automatización COM sostenida**: crashes
  nativos (`0xC0000005` en `SM.dll`) en operaciones COM DISTINTAS cada vez, con memoria y
  handles planos hasta morir de golpe (no es fuga de recursos). Probablemente agravado por
  "Software Graphics Mode" (sin GPU real). Del propio perfil de crash de Inventor:
  `session_start_count=28` vs `session_clean_close_count=12`. **No es arreglable desde nuestro
  código: la respuesta es resiliencia** (`InventorJobRunner.RunResilient`: detectar muerte,
  relanzar, reintentar el mismo job) y desde la 36ª también reinicio PREVENTIVO opcional
  (`--restart-every N`) y reanudación (`--resume`).
- **`IsInventorAlive` (llamada trivial a `SoftwareVersion`) puede decir "vivo" con la sesión ya
  degradada** para operaciones pesadas (`SaveAs`, `Documents.Add`) — por eso, agotados los
  reintentos transitorios, se fuerza relanzamiento completo como último recurso.
- **Fallos transitorios con Inventor vivo**: llamadas sueltas (`Documents.Add`) pueden fallar
  intermitentemente con E_INVALIDARG y funcionar al reintento, sin patrón. Reintentos con
  espera creciente en la misma sesión antes de relanzar.
- **Cada `Documents.Open`/`Documents.Add` necesita su `Close` emparejado explícito** (también el
  documento de MODELO, no solo el de plano) — higiene obligatoria en volumen, aunque no fuera
  la causa del crash nativo.
- **Rendimiento COM muy variable** (7–248 s la misma operación). Cerrar procesos `Inventor.exe`
  huérfanos entre pruebas.

## Memoria (RAM creciente a lo largo de la ejecución, 2026-07-15)

- **Cerrar el .idw y el documento de modelo NO cierra sus REFERENCIAS**: al generar un plano,
  Inventor carga las piezas del .iam (y subensamblajes) y esas quedan abiertas SIN VENTANA en
  `app.Documents`, acumulándose plano tras plano — RAM que "no baja aunque se cierren los
  documentos". Remedio: `app.Documents.CloseAll(UnreferencedOnly: true)` una vez por job,
  integrado en `DrawingLayoutHelpers.ReleaseInventorComPressure(app, log)` — cierra SOLO los
  huérfanos (referenciados por nadie), nunca los en uso. El orden importa: GC primero (suelta
  los RCW de .NET y baja los contadores de Inventor), barrido después, GC final. El barrido va
  blindado y loguea `[Memoria] N documento(s) huérfano(s) cerrados`. **Medido en corrida real
  (`20260715_123916`)**: en ESTE código el barrido cierra 0 huérfanos en jobs sanos — la
  higiene de Close emparejado ya evitaba esa fuga; queda como red de seguridad barata (y su
  blindaje se probó: con la sesión muerta falló limpio y la corrida siguió).
- **Inventor retiene memoria que NUNCA devuelve al sistema** aunque se cierre todo: cachés de
  gráficos/geometría y heap fragmentado. No arreglable desde nuestro código; la respuesta es el
  reinicio planificado. Además del `--restart-every N` (por recuento), desde 2026-07-15 hay
  guardia por CONSUMO REAL: `InventorJobRunner.MaxInventorWorkingSetBytes` (default 8 GB,
  0 = off) — se comprueba entre jobs (sin documento abierto, junto al health-check de vida) y
  reinicia preventivamente antes de que la sesión degenere en un `0x800706BA` a mitad de job.
  La línea `[Memoria] Inventor X,XX GB antes de '<job>'` se emite en cada job: grep sobre el
  corrida.log dibuja la curva de la sesión.
- **Curva MEDIDA en el proyecto grande** (12997-10-100, corrida parcial `20260715_125142`,
  70 planos): dentro de una sesión el WorkingSet crece MONÓTONO ~30-40 MB/plano (1,7 → 2,5 GB
  en ~20 planos) y solo baja al relanzar. En ESTA máquina de desarrollo la sesión muere por el
  bug RPC (~2,5 GB, con RAM libre de sobra — coherente con "memoria plana hasta morir de
  golpe": las muertes NO son por memoria) mucho antes de acercarse al umbral, así que aquí la
  guardia casi nunca disparará; su valor es en máquinas ESTABLES (producción, 64 GB, GPU
  real), donde una sesión larga sí acumularía 6+ GB en cientos de planos sin que nada la
  cortara. El umbral de 8 GB queda bien dimensionado para ese escenario.

## Cotas (Retrieve, texto, geometría)

- **`DrawingView.RetrieveDimensions` NO existe.** El método real es
  `GeneralDimensions.Retrieve(ViewOrSketch, DimensionsToRetrieve)`.
- **`Retrieve` sobre el flat pattern devuelve 0 cotas**; sobre una vista PLEGADA sí funciona.
  Por eso la chapa plana se acota sobre la vista de cara (misma forma que el desarrollo).
- **`Retrieve` vista a vista puede traer la MISMA cota de modelo en varias vistas**, y cada
  resultado es un objeto de anotación NUEVO (no sirve identidad de objeto). Deduplicar por
  arista de modelo (`Intent.Geometry as Edge` → `Edge.TransientKey`) y, como las recuperadas
  no exponen `Intent.Geometry` (null), también por (tipo, valor) entre vistas distintas.
- **Una cota corrupta lanza E_FAIL determinista al leer `Text.Text`** y puede perder la pieza
  entera. Leer el texto UNA vez, blindado, en la normalización; nada aguas abajo debe releer
  `Dim.Text` (crash histórico de P002/P004).
- **`Intent.Geometry` devuelve null en cotas recuperadas** — el centro de una radial recuperada
  se resuelve emparejando por VALOR de radio contra las curvas de su vista.
- **No hay propiedad COM que distinga las cotas de referencia (driven)** (probado por
  reflexión: Reference/Driven no existen en `GeneralDimension`) — pero Inventor las formatea
  '(...)' de forma inequívoca: se detectan por texto.
- **`kAlignedDimensionType` entre vértices a distinta profundidad** da una diagonal sin
  sentido → usar siempre `kHorizontal`/`kVerticalDimensionType`.
- **Valores de cota desactualizados**: una Model Dimension puede no coincidir con la geometría
  final del sólido. Medir con la API de medición de Inventor y corregir con el mecanismo nativo
  `OverrideModelValue` + `ModelValueOverridden = true` (sin tocar el texto a mano).

## Chapa (SheetMetal) — qué expone y qué no (28ª, 2026-08-05)

- ⭐ **La geometría del pliegue NO está en `smd.Bends` — está en
  `smd.FlatPattern.FlatBendResults`.** Es el hallazgo de la 28ª y evita cerrar un frente entero
  por buscar en el sitio equivocado:
  · **`smd.Bends`**: `Count` se lee sin problema (de ahí que funcione la clasificación
    `Flat`/`Bent`/`Complex`), pero el objeto `Bend` **no devuelve ángulo ni radio** — probado en
    **7 de 7** chapas `Bent` del canario (`20260805_110115`) contra seis nombres: `Angle` ·
    `BendAngle` · `AngleValue` · `Radius` · `BendRadius` · `InnerRadius`.
  · **`smd.FlatPattern.FlatBendResults`** ✅ **SÍ responde** (`20260805_111233`): la colección da
    un elemento por pliegue y cada uno expone **`Angle`** · **`Edge`** · `KFactor`.
    **`Edge` es la arista del pliegue** — de ella sale la DIRECCIÓN, que es el eje que hacía
    falta. NO responden: `BendAngle` · `BendRadius` · `Radius` · `BendDirection` · `BendAxis` ·
    `Direction` · `Name` · `DeveloppedLength`.
  · Del flat pattern responde además `Body`; **no** respondieron `BendEdges` · `Edges` · `Faces` ·
    `PunchResults` (⇒ para recorrer aristas hay que bajar por `Body`).
  · ⚠️ **LOS RECUENTOS NO COINCIDEN, y hay que resolverlo antes de agrupar por eje**: medido en
    las 7 chapas `Bent` del canario, `smd.Bends.Count` da **1** (o 2) mientras
    `FlatPattern.FlatBendResults.Count` da **2** (o 4) — **exactamente el doble**. La lectura más
    probable es que el flat pattern registre **un resultado por cada lado/cara del pliegue** (o
    por cada línea de plegado dibujada), pero **no está comprobado**. Quien consuma la colección
    debe verificarlo antes de contar pliegues con ella: contar `FlatBendResults` como «número de
    pliegues» duplicaría la cuenta.
  **La regla que deja, y es la importante**: *«no responde» ≠ «no existe»*. La primera lectura
  (B1) hacía pensar en el patrón §WELDMENT —la señal que el resolutor espera no existe— y la
  conclusión habría sido **falsa**: existía, en otro objeto. Antes de cerrar un frente por falta
  de señal, **sondear las vías alternativas y declarar qué responde y qué no**.
- **`smd.HasFlatPattern` / `smd.Unfold()`**: si no hay desarrollo se crea; sin él no hay plano de
  chapa (la ruta devuelve null y se cae al plano ortogonal estándar).

## Geometría y vistas

- **`RangeBox` puede MENTIR hasta el `sheet.Update()`**: el de una `CustomTable` recién creada
  no refleja su geometría renderizada real (la tabla acababa sobre el cajetín aunque la
  corrección inicial "cuadrara") — releer DESPUÉS de un update y re-encajar al final.
- **`DrawingCurve.StartPoint`/`CenterPoint`/`MidPoint` pueden devolver null** sin excepción
  (arcos/círculos en proyección) y el `NullReferenceException` estalla lejos del origen.
  Comprobar TODO valor devuelto por COM antes de usarlo.
- **No toda recta visible es arista real**: las siluetas de caras curvas también proyectan.
  Filtrar con `curve.ModelGeometry is Edge`.
- **`kFlatPatternViewOrientation` no existe** en Inventor 2027 → `ModelViewName: "Flat Pattern"`.
- **`AddProjectedView` no acepta nombre como 4º parámetro** — fijar `view.Name` después.
- **Referencias rotas tumban `AddBaseView`** con E_INVALIDARG → `SuppressUnresolvedReferences`
  en memoria antes de crear vistas.
- **`occurrence.RangeBox` devuelve coordenadas ABSOLUTAS de mundo**, no solo dimensiones.
- **`Box2d` no tiene constructor público** (solo `TransientGeometry.CreateBox2d`) — comparar
  los 4 doubles directamente cuando baste.
- **"Ocurrencia" ≠ "fichero único"** en el árbol de ensamblaje (Quantity > 1): deduplicar por
  ruta de fichero al agrupar; no reabrir documentos ya resueltos en el mismo árbol COM
  (`ReadAssemblyTree` hace UNA recursión).
- **Deduplicar posiciones entre vistas exige espacio de MODELO**, no de papel (dos vistas con
  orígenes distintos nunca coinciden en papel aunque acoten el mismo tramo).

## Oclusión y origen de curvas (miniproyecto ViewDiag, 2026-07-14)

- **Curva→ocurrencia FUNCIONA**: en vistas de ensamblaje, `DrawingCurve.ModelGeometry` devuelve
  `EdgeProxy` y `proxy.ContainingOccurrence` da la ocurrencia dueña. Algunas curvas (siluetas)
  devuelven otro tipo COM — contarlas aparte, no romper.
- **Señal de OCLUSIÓN**: una ocurrencia de primer nivel SIN ninguna curva visible en la vista
  está oculta en esa proyección (E02/Frontal: `0305.BLOCKFLANGE304` con 0 curvas mientras las
  demás aportan 1-33) — disparador válido para secciones automáticas.
- `DrawingCurves` está poblada NADA MÁS crear la vista con el interop early-bound (44 curvas
  sin `Update()`); el `Count=1` que engañó al sondeo PowerShell era artefacto del late-binding
  (su enumerador además corta tras el primer elemento). Diagnósticos COM: SIEMPRE consola C#.
- **Caras planas por ocurrencia accesibles**: `occurrence.SurfaceBodies → body.Faces →
  face.SurfaceType == kPlaneSurface` — base para el contacto fino por coplanaridad (pendiente
  su propio miniproyecto de emparejado).

## Secciones

- **`AddSectionView` — semántica verificada por miniproyecto (2026-07-14, Inventor 2027)**:
  firma real `(ParentView, SectionLineSketch, Position, ViewStyle, [Scale], [ShowLabel],
  [Name], [Reserved], [FullDepth], [SectionDepth])` (por reflexión; NO existe
  `SectionDepthTypeEnum`). Funciona con: `sketch = view.Sketches.Add()` → `sketch.Edit()` →
  línea por `SketchLines.AddByTwoPoints` en **coordenadas de HOJA** (el sketch de una
  DrawingView acepta la línea de corte en coordenadas de hoja atravesando la vista de borde a
  borde) → `ExitEdit()` → `AddSectionView(...)`. Devuelve `SectionDrawingView` (cast explícito
  a `DrawingView`, como `AddDetailView`). Probado headless con vista Front a 0,2 y corte
  horizontal por el centro: sección con etiqueta y escala correctas al primer intento.

## Globos y tablas

- **`sheet.CustomTables` NO incluye las listas de piezas, revisiones ni taladros** (92ª-ter):
  cada familia vive en su colección (`PartsLists`, `RevisionTables`, `HoleTables`). El
  `SnapshotReader` solo leía `CustomTables` → durante meses las BOM de los 227 fueron
  INVISIBLES para el sistema (`SheetInfo.TableBoxes` vacío en planos que sí tenían tabla).
  Arreglado con `InventorTables.ReadAll` (las cuatro colecciones, cada una en su try/catch:
  una plantilla sin tabla de revisiones no puede tumbar la lectura de la BOM). Los títulos de
  columna van por índice base 1 (`PartsListColumns[i].Title`).
- **`Balloons.Add`**: `LeaderPoints` con EXCLUSIVAMENTE un único `GeometryIntent` y
  `VirtualComponent = Type.Missing` (pasar la ocurrencia da E_INVALIDARG; 2 puntos en
  LeaderPoints, E_INVALIDARG siempre). E_FAIL (no E_INVALIDARG) = pasó la validación de
  argumentos pero la arista no pertenece a la ocurrencia esperada.
- **`Balloons.Add` exige un `PartsList` nativo YA presente en la hoja** aunque no se muestre —
  crear uno con `kPartsOnly` y aparcarlo fuera del borde imprimible (`border.MaxPoint + 200cm`).
- **`BalloonValueSet.OverrideValue` no se refleja sin `Static = true`** (ni con `Update()`).
- **El comando de UI "Auto Balloon" abre un diálogo modal** incluso vía `Execute2(true)` — no
  apto para headless. Diálogos inesperados: `InventorDialogWatcher` (que debe buscar las
  palabras clave en título + TODOS los controles hijos, no solo el título).
- **`CustomTable` rellenada celda a celda cuelga Inventor** con muchas filas → `Contents` en
  bloque si el volumen crece.
- **El formato nativo de plano depende de la instalación** — en este equipo `.dwg`; `.idw`
  falla con E_FAIL al usarlo como plantilla por defecto (se resuelve vía `ResolveTemplatePath`).

## Layout / optimizador (lecciones de comportamiento propio)

- **"Que no se solapen" ≠ "que tengan separación"**: inflar las cajas por
  `MinDimensionTextSpacingCm` — ausencia de solape podía dejar textos pegados.
- **Solape entre cotas, fuera-de-hoja e invasión de vista son TRES restricciones
  independientes** — comprobar las tres.
- **`AdjustScalesToFit` con margen extra en la detección de celdas encogía vistas que no
  solapaban** → usar `ViewsOverlap()` directo, sin margen.
- **LINQ nunca sobre colecciones COM** (`DrawingCurves`, `DrawingViews`): cada acceso cruza el
  RPC y LINQ los multiplica. Copiar UNA vez al snapshot (`Core/Snapshot` + `SnapshotReader`) y
  operar en memoria.

## STACK OVERFLOW del Inkjet: una REFERENCIA CIRCULAR, y NO había un solo culpable (2026-07-28/29)

El sample `Inkjet_Printer_Prototype.iam` tumbaba el proceso con exit -1073741571 (0xC00000FD).
Brewmain y Fishing Reel pasan. **La causa raíz, confirmada el 29-07**: el Inkjet tiene una
**referencia CIRCULAR real** entre ensamblajes en su `AIP\Cable and Harness\PrinterFinalAssy.Harness1.iam`
— se contiene a sí mismo por su cadena de ancestros. Cualquier recorrido recursivo del árbol muere.

**Tres lecciones, cada una comprada con una corrida:**

1. **Recursión → iterativa NO basta** (F23, 91ª). Se arregló `AssemblyReader.ReadOccurrenceRecursive`
   con pila explícita + tope de profundidad 128… y el Inkjet dejó de desbordar pero **no terminaba**:
   el tope limita lo hondo que baja UN camino, no CUÁNTOS caminos hay. Con un ciclo, el recorrido
   explora una cantidad exponencial de rutas y cada una llega a 128 antes de rendirse. Medido:
   **13,5 min y 96 MB de log con 354.847 avisos** para acabar sin leer nada.
2. **Hay que detectar el CICLO, no la profundidad** (F23-bis, 93ª): antes de descender, ¿está este
   documento ya en mi cadena de ancestros? Lista enlazada inmutable (extender O(1), los hermanos
   comparten cola: copiar un HashSet por hijo es inviable con miles de ocurrencias) y **un aviso por
   documento, no por camino**. Resultado: de 354.847 avisos a **6**, y el árbol se lee entero
   (Excel + «9 de 9 subensamblajes») en **46 segundos**.
3. **El árbol no era el único recursivo: había CUATRO** (F23-ter/quater, 93ª). Con el lector
   arreglado el Inkjet **siguió** cayendo, y cada corrida destapaba el siguiente:
   `DrawingLayoutHelpers.SuppressUnresolvedReferences` → `DrawingCreator.CollectOccurrences` →
   `DrawingCreator.CollectLeafPaths`. Todos con la misma forma (recorren `ComponentOccurrences`
   descendiendo a los subensamblajes) y el mismo ciclo debajo.
   **REGLA**: al arreglar un desbordamiento por ciclo, **barrer el código y arreglarlos TODOS de
   una vez** — ir uno a uno cuesta una corrida por función. La barrida que los encuentra:

   ```bash
   # métodos que reciben ComponentOccurrence(s) y se invocan a sí mismos
   grep -n "ComponentOccurrences\|ComponentOccurrence " src/Inventor/*.cs
   ```

   Los cuatro comparten receta: **pila explícita + memoria de lo ya visitado**. En el lector hace
   falta la cadena de ANCESTROS (el mismo subensamblaje puede aparecer legítimamente en ramas
   distintas y hay que contarlo en cada una); en los tres recolectores basta un conjunto GLOBAL de
   documentos visitados, porque su salida es un mapa/conjunto indexado por ruta donde el primero
   gana — y de paso convierte en lineal lo que era exponencial.

⚠️ **Sin la traza no se ve nada**: el crash solo se pudo localizar cuando el fallo pasó a registrar
`ex` COMPLETO (ver §BUGS PROPIOS: el catch registraba `ex.Message` y dejaba exit 0).

## Documents.Open exige ruta ABSOLUTA (E_INVALIDARG 0x80070057 con relativa) — 2026-07-28
`--decisiones output\<ts>` (relativa) falla TODO plano con «El parámetro no es correcto»; la misma
llamada con ruta absoluta funciona. El runner resiliente lo agrava: relanza Inventor por cada
reintento (bucle abrir/cerrar visible). REGLA: rutas SIEMPRE absolutas hacia COM (o resolver con
Path.GetFullPath en los verbos batch — mejora candidata).

## RPC HANG sin excepción: App VIVO esperando a un Inventor MUERTO (2026-07-28, corrida E7)
Manifestación nueva del crash estructural: Inventor murió (~13:43, WS 2,16 GB — coherente con
«memoria plana hasta morir de golpe») justo tras guardar un _Acotado.idw, y el App (dotnet) quedó
VIVO pero MUDO: la llamada COM en curso nunca retorna NI lanza excepción → `RunResilient` no
salta (su red actúa cuando la llamada FALLA o entre jobs, no cuando el RPC se queda colgado
esperando). Síntoma: log del paso congelado >5-10 min + `tasklist` sin Inventor.exe + dotnet del
App vivo. REMEDIO: `taskkill /PID <dotnet del App> /F` — el script padre ve exit≠0, anota el
paso y CONTINÚA con los siguientes relanzando Inventor fresco. MEJORA CANDIDATA (PENDIENTES
F28): watchdog de PROGRESO en Corridas-Pendientes.ps1 (log sin crecer N min + Inventor ausente
→ matar el paso y seguir), y/o timeout por llamada COM en el runner.

## BUGS PROPIOS del 2026-07-29 (92ª) — dos trampas de operativa y una de emparejamiento

### 1. Un verbo que el binario NO conoce ABRE INVENTOR (y contamina la corrida en marcha)
`App.dll` no valida los argumentos: `--pke-minar <fichero>` lanzado con un binario SIN ese verbo
cae al **modo por defecto** (lectura de ensamblaje), trata el argumento como ruta de modelo,
**arranca Autodesk Inventor** y crea una carpeta `output\<timestamp>` vacía. Consecuencia real:
esa carpeta vacía fue elegida por `Corridas-Pendientes.ps1` como «corrida B» (elige la última) y
los pasos `f1a_banco_sincal` y `metricas_b_vs_a` salieron **exit 2 sin ser fallos reales**;
además quedó un Inventor huérfano.
**REGLA**: antes de lanzar un verbo data-only, comprobar que ESE binario lo implementa (grep en
`Program.cs` + fecha de compilación); con una corrida activa usar siempre el binario de la copia
aislada recién compilada. **Si pasa**: mover de inmediato la carpeta `output\<ts>` accidental
FUERA de `output\`. ✅ **ARREGLADO (D8, 92ª-octies)**: `Program.cs` valida TODOS los `--flag`
contra el catálogo antes de nada y sale **exit 2 sin tocar COM**.

### 1-bis. El catch final se comía la TRAZA y devolvía exit 0 (93ª) — el falso verde más caro

El manejador global registraba solo `ex.Message` y **no tocaba el exit code**. Consecuencias
reales del mismo día: el Inkjet murió de `NullReferenceException` sin generar un plano y el
script cantó **«exit 0 — el stack overflow está MUERTO»**; y el crash siguiente
(`SuppressUnresolvedReferences`) fue **imposible de localizar** hasta tener la traza.
✅ **ARREGLADO (93ª)**: se registra `ex` COMPLETO (traza incluida) y sale **exit 1**.
**REGLA**: un proceso que falla debe *decirlo* por el exit code, y un mensaje sin traza no es un
diagnóstico. Junto con la regla de verificar por CONTENIDO (§3), son las dos mitades de lo mismo.

### 2. `--comparar-decisiones` no emparejaba el plano de CONJUNTO (`_Conjunto`)
La normalización de nombres quitaba los prefijos de posición (`03.03_`) pero NO el sufijo
`_Conjunto` que el generador añade al plano de conjunto y que el plano manual no tiene →
«33 generados vs 170 manuales, **CERO casaron**» (exit 2) en la primera ejecución real de la
fase 5 de discrepantes. Arreglado quitando ESE sufijo del generador y solo ese (las variantes
reales del delineante — `_dimensional`, `_soldadura` — deben seguir siendo planos distintos).
Lección general: cualquier sufijo que añada el generador es deuda de emparejamiento.

### 3. `Start-Process -ArgumentList @(...)` NO entrecomilla: las rutas con ESPACIOS se parten
Los samples de Inventor viven en rutas con espacios (`...\Inventor 2027\Samples\Inkjet Printer
Prototype\...`). Pasarlas como elementos de un array a `Start-Process` las une con espacios **sin
comillas** → el App recibió `C:\Users\Public\Documents\Autodesk\Inventor` como ruta, imprimió
«Ruta de ensamblaje no válida» y **salió con exit 0**. Resultado: tres pasos de stress dieron
verde en 20 segundos sin haber generado nada — un **falso verde**, que es peor que un fallo.
**REGLA**: con `Start-Process`, pasar los argumentos como UNA cadena con cada ruta entre comillas
(`'"{0}" "{1}" --generate' -f $app, $iam`). **Y SIEMPRE verificar el resultado por CONTENIDO**
(tamaño/líneas del log, ausencia de «no válida»), nunca solo por exit code: un proceso que no
hizo nada también sale 0. Misma familia que la regla de «salida de nativos a fichero».

### 4. Los `*.quality.txt` llevan un campo VOLÁTIL (`tiempo_analisis_ms`)
Cualquier comparación de identidad entre corridas (el canario del F23, por ejemplo) que use hash
del fichero completo dará **24 de 24 diferencias** aunque el plano sea idéntico: la única línea
que cambia es el tiempo de análisis en milisegundos. **REGLA**: al comparar quality reports,
excluir las líneas con `tiempo_analisis_ms` (y cualquier métrica de reloj) antes de decidir.

### 5. `LayoutBox` es `(MinX, MaxX, MinY, MaxY)`, no `(x, y, ancho, alto)`
Trampa de firma que costó un test rojo (una tabla «sin borde» porque el borde salía de anchura
negativa). Al construir cajas a mano: **primero las dos X, luego las dos Y**.

## ⛔ Nota de vigencia de este documento (93ª-octies, 2026-07-30)

> Los bugs **§1** (verbo desconocido abre Inventor), **§1-bis** (el catch se comía la traza) y **§2**
> (`_Conjunto` sin emparejar) están **ARREGLADOS**: se conservan por su **REGLA**, no por su síntoma —
> validar verbos antes de lanzarlos, no juzgar por exit code, y todo sufijo del generador es deuda de
> emparejamiento. **§ALIGN-A0 no se descarta pero NO SE LEE SOLO**: su 0/338 es de planos MANUALES; en
> los que genera el motor el puente SÍ existe (§ALIGN-A0bis, 72 %). Registro completo de conocimiento
> caducado: CONTEXTO_PROYECTO §CONOCIMIENTO DESCARTADO.

## §ALIGN-A0 — `DrawingCurve.ModelGeometry` NO resuelve en los planos MANUALES del corpus (93ª-sexies, 2026-07-30)

**Miniproyecto**: `--align-a0` sobre planos del delineante (`227_idw`), medido en tres eslabones
separados porque cada uno puede romperse solo.

| Eslabón | Resultado |
|---|---|
| cota → `GeometryIntent` (`IntentOne`/`IntentTwo`/`Intent`) | **338 de 338 (100 %)** |
| `intent.Geometry` es un `DrawingCurve` | **100 %** (único tipo devuelto) |
| `curve.ModelGeometry` | **0** |
| identidad estable (`GetReferenceKey`) | **0** |

**Control aplicado** (importante, porque la primera lectura era un falso negativo en potencia):
la sonda se repitió **abriendo el documento MODELO referenciado** antes de sondear —
`ModelGeometry` necesita el modelo cargado. Con el modelo abierto **sigue dando 0**, así que el
resultado es un veredicto y no un artefacto.

**Contraste que evita generalizar de más**: `curve.ModelGeometry is EdgeProxy` SÍ funciona en
producción, en la sonda de oclusión de ENSAMBLAJES (`ProbeOccludedOccurrences`). Es decir, la API
funciona; lo que no resuelve es esta cadena **en los planos manuales de este corpus**.

**Consecuencia**: la fase A0 del PLAN_ALIGNMENT_ENGINE era «innegociable antes que A1-A4», y su
respuesta es NO por esta vía. **A1-A4 hay que replantearlos** sobre otra señal (candidatos: los
anclajes en coordenadas de hoja —que sí existen— cruzados con la geometría de la vista, o pares
`.ipt↔.idw` generados por el propio motor, donde la trazabilidad sí está bajo nuestro control).

## §WELDMENT — el corpus NO usa ensamblajes soldados de Inventor (93ª-sexies, 2026-07-30)

Medido sobre los **180 `.iam`** de `proyectos3d` con el verbo `--fichas-modelo`, por **dos vías
independientes**:

- `asm.ComponentDefinition is WeldmentComponentDefinition` → **0**
- `asm.SubType == "{28EC8354-9024-440F-A8A2-0E0E55D635B0}"` (GUID del subtipo soldado) → **0**

Y ni una sola detección en todo el histórico de corridas. **No es un bug de lectura: el
delineante no modela sus estructuras como ensamblajes soldados de Inventor.**

**Consecuencia**: `CalibrationFamilyResolver` declaraba «iProperties de SOLDADURA del .iam» como
la señal que le faltaba para distinguir Estructura de Conjunto. Esa señal **no existe en este
corpus** y no se compra leyendo el modelo. El discriminante hay que buscarlo en otro sitio
(candidatos: la carpeta del proyecto, o detectar piezas soldadas dentro del ensamblaje).

## §ALIGN-A0bis — el puente cota→modelo SÍ existe en los planos que GENERA el motor (93ª-septies, 2026-07-30)

Misma sonda (`--align-a0`), otra entrada: **una corrida generada** (`output\20260730_101244`, 6
planos) en vez del corpus manual. El contraste con §ALIGN-A0 es el resultado.

| Plano generado | cotas | llegan al MODELO | clave estable |
|---|---|---|---|
| `14142-9077-301_Conjunto_Acotado.idw` | 19 | **19 (100 %)** | 0 |
| `01_14142-9077-301-E01_Acotado.idw` | 22 | **22 (100 %)** | 0 |
| `01.02_14142-9077-301-P010.idw` (pieza) | 20 | **9 (45 %)** | 0 |
| `01.01_14142-9077-301-P009.idw` (pieza) | 8 | **0** | 0 |
| `..._Conjunto.idw` · `..._E01_Despiece.idw` | 0 | — | — |
| **TOTAL** | **69** | **50 (72 %)** | **0** |

`ModelGeometry` devuelve **`Edge` y `Face`** reales. Es decir: **la API funciona y la cadena
completa se cierra** — lo que no existe es esa cadena en los planos MANUALES del corpus (0/338, §ALIGN-A0).

**Los tres hechos que esto fija, y que deciden el diseño de ALIGN:**

1. **En CONJUNTOS acotados el puente es del 100 %** → N2 (exacto por intent) es viable **en lo que
   generamos**, sin construir nada nuevo.
2. **En PIEZAS es parcial o nulo** (P010 45 %, P009 0 %) y la causa está medida: de los intents de
   esas cotas, la mayoría tiene `intent.Geometry` **null** (no es que devuelva otro tipo — el
   conjunto de tipos observados sale vacío). Las cotas de pieza vienen de *Retrieve Dimensions* y no
   exponen su geometría de vista. **Para piezas manda N1**: registrar la curva en el momento de
   crear la cota, que es información que el generador YA tiene (`CreateGeometryIntent`).
3. **La identidad ESTABLE sigue siendo 0 de 50**: `GetReferenceKey` sobre el proxy `Edge`/`Face` no
   da clave persistible. Dentro de una sesión el `TransientKey` que `DrawingQualityAnalyzer` §5 usa
   desde la 84ª es suficiente (y es lo que A1 necesita); **el emparejamiento entre sesiones sigue
   sin señal** y no se compra por esta vía.

**Consecuencia práctica**: A1 se construye sobre lo que ya hay (generalizar la cobertura del §5 a
aristas RECTAS) con N2 para conjuntos y N1 para piezas; A5 (consumo sobre el corpus HUMANO) sigue
aplazado, porque ahí el puente no existe.
