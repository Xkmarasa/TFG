using Inventor;
using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.DocumentationGrammar;
using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Semantics;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Genera el plano individual de una pieza (.ipt o subensamblaje): elige el tamaño de hoja,
/// crea las vistas estándar y ORQUESTA las fases de la generación. El pipeline de cotas
/// (recuperar → normalizar → deduplicar → completar → abanicar → detalles → contorno) vive en
/// <see cref="PartDimensionPipeline"/> (35ª tanda); aquí quedan la escalada de hoja, la banda de
/// información de la pieza y los chequeos finales. Separado de <see cref="DrawingCreator"/>
/// porque distintos tipos de pieza (chapa, soldadura, mecanizado, torneado) previsiblemente
/// necesitarán variantes de este flujo más adelante.
/// </summary>
public class PartDrawingBuilder
{
    /// <summary>
    /// ⚗️ **TECHO DE ORTOGONALES DE LA CHAPA PLEGADA** — el knob que convierte en MEDIBLE la
    /// deuda declarada de la 28ª.
    ///
    /// **La historia, sin adornos**: el techo bajó de 2 a 1 en la 28ª por orden expresa del
    /// usuario (*«implementalo sin medirlo»*), para matar el **desarrollo GEMELO como FIGURA**
    /// conservándolo como SEÑAL — se rechaza siempre por techo, sin borrar código. La deuda quedó
    /// declarada. ⚠️ Y la auditoría de la 30ª corrigió un error del propio documento: PENDIENTES
    /// daba la deuda por **inerte** «porque el flag 100.5.6 está OFF», cuando
    /// `EnableSheetMetalCompositionAuthority` lleva **`true` desde la 28ª** ⇒ está **viva y en
    /// producción**.
    ///
    /// **Lo que la tapa hasta hoy** (y por eso no ha dolido): B4 validó de rebote que con la
    /// Plegada `Required` compuesta, el plano **no echa de menos** al gemelo (nota
    /// `plan ‖ saturación`). Pero eso es una observación colateral, no su medida.
    ///
    /// **Su A/B, INVERTIDA respecto al diseño original**: cuando se escribió, el techo 2 era
    /// producción y el 1 el candidato; hoy es al revés ⇒ **A = producción (1) · B = este knob a 2**.
    /// Con 2 y la Plegada ya en `SecondaryViews`, el gemelo deja de romper el techo y vuelve como
    /// figura ⇒ Bent pasaría a `Desarrollo+Plegada+Desarrollo B`.
    /// **Gates** (PENDIENTES §GATEADOS): conservación de cotas · score plano a plano · **Document
    /// del Behaviour** · `[HojaPlan]` (¿el plano crece de hoja al recuperar la figura?, que es el
    /// riesgo real: crecer engorda el texto, justo lo que el gemelo evitaba). **REVERT: 1.**
    /// </summary>
    /// ⚗️ **A/B CORRIDA (31ª): B `20260807_112713` (techo 2) vs A `_111536` (producción)** — y el
    /// resultado **DESMONTA EL MARCO CON EL QUE SE TOMÓ LA DECISIÓN DE LA 28ª**:
    /// | | A (techo 1) | B (techo 2) |
    /// |---|---|---|
    /// | gemelo RECHAZADO | 5 | 2 |
    /// | gemelo ACEPTADO | 0 | **3, TODAS `Flat`** |
    /// **Las `Bent` siguen rechazándolo incluso con techo 2**, porque su `Desarrollo+Plegada` ya
    /// llena las dos plazas ⇒ lo que B4 vio «de rebote» es un MECANISMO, no una casualidad: desde
    /// que B3 compone la Plegada, **el techo 1 ya no es lo que mata al gemelo en la plegada**.
    /// Lo único que hace hoy es **mantenerlo fuera de la PLANA** — que no es lo que se decidió en
    /// la 28ª («matar el gemelo como figura en la plegada»), sino un efecto colateral heredado.
    ///
    /// **Efecto en la salida**: cambia **UN solo plano**, P010 (chapa `Flat` saturada) —
    /// score 75→78, warnings 20→22.
    /// ⛔ **Y AHÍ SE PARA LA MEDIDA, por honestidad**: **P010 NO tiene par humano** (los 10
    /// emparejados del canario son Conjunto · E01-E03 · P002 · P004 · P008 · P011 · P014 · P018)
    /// ⇒ **su `Document` no es medible en ningún brazo**, y el gate que decide esta A/B es
    /// justamente el Document. Es el mismo agujero de cobertura que ya cazó **S0** con
    /// `Placa Riostra` (29ª): *la A/B se cierra sobre un cambio que el comparador no puede ver*.
    /// Y el score subiendo 3 puntos no vale como criterio — llevamos tres adopciones decididas
    /// por el patrón *score arriba, Behaviour abajo*.
    ///
    /// ⇒ **QUEDA EN 1** (producción intacta). La deuda de la 28ª pasa de «sin medir» a
    /// **«medida en lo que se puede medir, y con su límite declarado»**: sabemos exactamente qué
    /// mueve (un plano, la plana saturada) y por qué no se puede juzgar (sin par humano).
    /// **Para cerrarla de verdad haría falta** un sujeto de chapa plana saturada CON plano
    /// humano — de Tolvas o Depósito, no del canario. REVERT: 1.
    internal static int SheetMetalMaxOrthos = 1;

    private readonly Application _inventorApp;
    private readonly Action<string> _log;
    private readonly DetailDimensionMigrator _detailMigrator;
    private readonly SheetMetalDrawingBuilder _sheetMetal;
    private readonly DetailClusterPlanner _clusterPlanner;
    private readonly IPlaneProfile _profile;

    // Estado mutable de la generación EN CURSO (tabla de información + vistas de detalle). Se
    // reemplaza por uno nuevo al principio de cada Build (ciclo de vida explícito, #5 de la
    // revisión): el builder no arrastra estado entre piezas.
    private PartBuildContext _context = new();

    // Coordinador del pipeline de cotas (35ª tanda): comparte el contexto por-build, así que se
    // recrea junto a él al principio de cada Build.
    private PartDimensionPipeline _pipeline;

    /// <summary>F1a (86ª-ter): política ejecutable de la estrategia documental GANADORA del DSO
    /// del conjunto (la inyecta <c>DrawingCreator</c> antes de generar las piezas). Null = sin
    /// estrategia → el perfil manda (comportamiento previo).</summary>
    public Core.Optimization.DocumentationExecutionPolicy? ExecutionPolicy { get; set; }

    public PartDrawingBuilder(Application inventorApp, Action<string> log, IPlaneProfile profile)
    {
        _inventorApp = inventorApp;
        _log = log;
        _profile = profile;
        _detailMigrator = new DetailDimensionMigrator(inventorApp, log);
        _sheetMetal = new SheetMetalDrawingBuilder(inventorApp, log);
        _clusterPlanner = new DetailClusterPlanner(log);
        _pipeline = CreatePipeline();
    }

    private PartDimensionPipeline CreatePipeline(Func<double, bool>? isFunctionalValueMm = null) =>
        new(_inventorApp, _log, _clusterPlanner, _detailMigrator, _context, _profile, isFunctionalValueMm);

    /// <summary>Registro de cotas funcionales del proyecto (puente final §3): fichero opcional
    /// <c>cotas-funcionales.csv</c> junto al modelo («pieza;valor_mm»). Ausente o ilegible →
    /// null (comportamiento previo); las líneas malas se avisan y se ignoran.</summary>
    private Func<double, bool>? LoadFunctionalLookup(InventorComponentInfo component)
    {
        try
        {
            var folder = System.IO.Path.GetDirectoryName(component.FullPath);
            if (folder == null) return null;
            var path = System.IO.Path.Combine(folder, FunctionalDimensionRegistry.DefaultFileName);
            if (!System.IO.File.Exists(path)) return null;

            var registry = FunctionalDimensionRegistry.Parse(
                System.IO.File.ReadAllLines(path),
                bad => _log($"[PartDrawingBuilder] Línea ilegible en {FunctionalDimensionRegistry.DefaultFileName}: '{bad}' — ignorada."));
            if (registry.Count == 0) return null;

            _log($"[PartDrawingBuilder] Registro de cotas funcionales cargado ({registry.Count} valor(es)).");
            var fileName = component.FileName;
            return valueMm => registry.IsFunctional(fileName, valueMm);
        }
        catch (Exception ex)
        {
            _log($"[PartDrawingBuilder] No se pudo leer el registro de cotas funcionales: {ex.Message} — se sigue sin él.");
            return null;
        }
    }

    public void Build(DrawingJob job)
    {
        if (!System.IO.File.Exists(job.Component.FullPath))
            throw new FileNotFoundException("No existe el archivo de la pieza.", job.Component.FullPath);

        _context = new PartBuildContext(); // estado limpio para esta pieza
        _pipeline = CreatePipeline(LoadFunctionalLookup(job.Component)); // comparte ese contexto
        var profiler = new BuildProfiler();
        SheetUpdateMeter.Reset();
        var buildStopwatch = System.Diagnostics.Stopwatch.StartNew();

        _log($"[PartDrawingBuilder] Abriendo pieza: {job.Component.FileName}");
        var modelDocument = profiler.Measure("abrir-modelo",
            () => _inventorApp.Documents.Open(job.Component.FullPath, true));

        if (modelDocument is AssemblyDocument assemblyDocument)
            DrawingLayoutHelpers.SuppressUnresolvedReferences(assemblyDocument.ComponentDefinition.Occurrences);

        // FEATURE RECOGNITION 3D (FeatureRecognition.md pasos 1+4, 83ª): con el documento de modelo
        // recién abierto, el adaptador COM traduce sus SurfaceBody al Body3D neutral y los motores
        // PUROS reconocen agujeros → patrones → caras funcionales, resumidos en una FeatureSignal.
        // Es la señal 3D REAL que hasta la 82ª solo existía con cuerpos sintéticos. ADITIVO: alimenta
        // la intención documental (CriticalFeatureCount) y las Estadísticas/recomendaciones — NO toca
        // geometría ni score. Si el lector está apagado (InventorFeatureReader.Enabled=false) o falla,
        // features3d queda null y TODO se comporta exactamente como antes. Se lee UNA vez, aquí.
        FeatureSignal? features3d = null;
        IReadOnlyList<PatternFeature> featurePatterns = Array.Empty<PatternFeature>();
        var datumPlan = DatumPlan.Empty;
        // Nombre CUALIFICADO a propósito: `HoleFeature` existe también en el API de Inventor y el
        // compilador no puede elegir. El del dominio es el que reconocen los motores puros.
        IReadOnlyList<Core.Features.HoleFeature> holes3d = Array.Empty<Core.Features.HoleFeature>();
        // B3 (30ª): las caras CILÍNDRICAS del cuerpo PLEGADO — el eje de un pliegue en espacio
        // de MODELO (la señal que la observación de la 29ª demostró que el desarrollo no da).
        // Solo las consume el resolutor de chapa Bent (`BendViewSelector`); en el resto, inertes.
        IReadOnlyList<Core.Geometry3D.Face3D> cilindros3d = Array.Empty<Core.Geometry3D.Face3D>();
        // 31ª: el cuerpo sobrevive al try para que la observación del CANTO (chapa plana) pueda
        // leer la cara grande. Null = sin señal 3D, y entonces no se afirma nada.
        Core.Geometry3D.Body3D? cuerpo3d = null;
        try
        {
            var body3d = InventorFeatureReader.TryReadPartBody(modelDocument, _log);
            cuerpo3d = body3d;
            if (body3d != null)
            {
                // B3.1: las CÓNICAS (rolada cónica — solo existen con `EnableBendFaceReading`)
                // viajan junto a las cilíndricas; con el flag OFF esta lista es la de siempre.
                cilindros3d = body3d.Faces
                    .Where(f => f.Kind is Core.Geometry3D.FaceKind.Cylindrical or Core.Geometry3D.FaceKind.Conical)
                    .ToList();
                var holes = HoleRecognitionEngine.Recognize(body3d);
                holes3d = holes;
                featurePatterns = PatternRecognitionEngine.Recognize(holes);
                var surfaces = FunctionalSurfaceRecognitionEngine.Recognize(body3d, holes);
                // Chaflanes/redondeos (FeatureRecognition.md §3.3, 85ª): caras de transición.
                var transitions = ChamferAndFilletRecognitionEngine.Recognize(body3d);
                // Cajeras/resaltes (evolucion.md §4, 85ª-bis): features volumétricos.
                var volumes = PocketAndBossRecognitionEngine.Recognize(body3d);
                features3d = FeatureSemanticBridge.Summarize(holes, featurePatterns, surfaces, transitions, volumes);
                // Referencias de acotación (siguientes.txt motor 2): desde dónde acotaría un
                // delineante — caras de montaje/apoyo + eje. Solo describe (Estadística abajo).
                datumPlan = DatumSelectionEngine.Select(
                    body3d, holes, surfaces, ShaftRecognitionEngine.Recognize(body3d));
                _log($"[PartDrawingBuilder] Feature recognition 3D: {features3d.Summary}.");
            }
        }
        catch (Exception ex)
        {
            _log($"[PartDrawingBuilder] Feature recognition 3D falló: {ex.Message} — se sigue sin señal 3D.");
        }

        var templatePath = DrawingLayoutHelpers.ResolveTemplatePath(_inventorApp, job.TemplatePath);

        var drawingDocument = (DrawingDocument)_inventorApp.Documents.Add(
            DocumentTypeEnum.kDrawingDocumentObject, templatePath, true);

        try
        {
            var sheet = drawingDocument.ActiveSheet;

            // Chapa: clasificación por complejidad según la norma del usuario (2026-07-08):
            //   · plana sin pliegues → 1 vista (desarrollo) con TODAS las cotas + nota espesor/material
            //   · con pliegues       → 2 vistas (desarrollo + plegada)
            //   · con embuticiones/nervios → 3 vistas (desarrollo + plegada + detalle)
            // Se decide por nº de pliegues (smd.Bends) y features de embutición/nervio, no por el
            // bbox. El desarrollo (flat pattern) es SIEMPRE la vista principal acotada de una chapa;
            // el nº de vistas de apoyo depende de la complejidad. Si no es chapa (o no hay
            // desarrollo), plano ortogonal estándar de siempre.
            var sheetMetal = _sheetMetal.TryClassify(modelDocument, job.Component);

            // ── 🧭 B3 (30ª): RESOLUTOR DE VISTA POR EJE DE PLEGADO ──────────────────────────
            // La regla de oficio de los taladros aplicada al plegado: el ÁNGULO se ve mirando A
            // LO LARGO del eje del pliegue. El eje sale de las caras CILÍNDRICAS del cuerpo
            // PLEGADO (espacio de MODELO — la observación de la 29ª demostró que el del
            // desarrollo no basta: todas (0,1,0) del flat). El resolutor corre SIEMPRE en Bent
            // (dry-run → Estadística `plegado_required`, la observación previa a la A/B); solo
            // con `EnableBendRequiredViews` la decisión se emite como Required al
            // `ViewAuthorityEngine` y el ejecutor la materializa. Con el flag OFF la salida es
            // IDÉNTICA a producción.
            string? bendRequiredNote = null;
            string? bendDecisorNote = null;
            Core.Layout.PlannedViewOrientation? bendFoldedOrientation = null;
            List<string>? chapaPlanResolved = null;
            if (sheetMetal is { Kind: SheetMetalViewKind.Bent })
            {
                try
                {
                    var decisionPlegado = Core.Layout.BendViewSelector.Decide(
                        cilindros3d, sheetMetal.ThicknessMm / 10.0, sheetMetal.BendCount);
                    bendRequiredNote = decisionPlegado.Reason +
                        (DrawingLayoutHelpers.EnableBendRequiredViews ? "" : " · flag=OFF (dry-run)");
                    _log($"[Plegado-B3] resolutor: {bendRequiredNote}");

                    if (DrawingLayoutHelpers.EnableBendRequiredViews &&
                        decisionPlegado.Required is { } vistaPerfil)
                    {
                        // Resolución de PLAN de la chapa: la capacidad declara las dos vistas
                        // construibles y la Plegada entra como Required con el motivo del
                        // resolutor — la vía de los taladros (el engine jamás veta un Required;
                        // casos 13/13-bis de la suite). Aquí solo se materializa lo resuelto:
                        // el engine sigue siendo el ÚLTIMO escritor de la composición.
                        var señalesPlanChapa = new Core.Layout.ViewAuthoritySignals(
                            new[] { "Desarrollo", "Plegada" },
                            Required: new[] { new Core.Layout.AuthoritySignal("Plegada", decisionPlegado.Reason) },
                            MinOrthosFloor: 1);
                        var planPlegada = Core.Layout.ViewAuthorityEngine.Decide(señalesPlanChapa);
                        if (planPlegada.SecondaryViews.Contains("Plegada", StringComparer.OrdinalIgnoreCase))
                        {
                            bendFoldedOrientation = vistaPerfil;
                            chapaPlanResolved = planPlegada.SecondaryViews.ToList();
                            // La estadística del DECISOR (petición del usuario, 30ª): en la A/B
                            // dirá en cuántos planos fue B3 quien puso la vista.
                            bendDecisorNote =
                                $"B3: +Plegada({vistaPerfil}) — {decisionPlegado.BendFaceCount} cara(s) de pliegue";
                        }
                        DrawingLayoutHelpers.LastChapaAuthorityNote =
                            $"chapa({sheetMetal.Kind}) plan: " +
                            Core.Layout.ViewAuthorityEngine.Summary(señalesPlanChapa, planPlegada) +
                            " · via=B3";
                        _log($"[ViewAuthority] {DrawingLayoutHelpers.LastChapaAuthorityNote}");
                    }
                }
                catch (Exception ex)
                {
                    _log($"[Plegado-B3] resolutor falló: {ex.GetType().Name} — se sigue sin vista exigida.");
                }
            }

            // ── 🔬 EL EXPERIMENTO DEL CANTO (31ª, orden del usuario) ────────────────────────
            // A la chapa PLANA le falta una vista —medido: 4 de 4 pares, y 19 placas humanas del
            // corpus llevan cara + otra— y tiene DOS cantos candidatos. Ninguna hipótesis de
            // ENVOLVENTE elige entre ellos (corto 58 % · largo 42 % · siempre-Y 54 %: una moneda
            // al aire). 🙋 El diagnóstico del usuario: *el delineante no elige por proporciones,
            // elige por CONTENIDO* ⇒ el 58/42 no es ruido, es la señal equivocada.
            // Aquí se pregunta lo que la señal ACTUAL sí puede responder: ¿hay taladros cuyo eje
            // caiga EN EL PLANO de la placa —o sea, taladros de CANTO— y en cuál de los dos?
            // OBSERVACIÓN PURA: nadie la consume, no hay flag, la salida es idéntica. Su lectura
            // se cruza con los 19 pares humanos y decide si la regla es escribible HOY con la
            // señal en producción o si hay que esperar a las features que no se leen (cortes,
            // pestañas, nervios, preparaciones) — PLAN_COBERTURA §8.6. Los dos resultados enseñan.
            // 31ª — **EXTENDIDA A TODA LA CHAPA, no solo la plana** (orden del usuario). El motivo
            // no es completismo: es cerrar con dato la pregunta *«¿por qué la exigencia de taladros
            // (`ArbitrationRequiredView`) no existe en chapa?»*. En PLANA ya está respondido —
            // **104 taladros de cara y 0 de canto en 18 placas** ⇒ si el taladro atraviesa la cara,
            // la vista donde se ve redondo ES la de cara, que en chapa es el `Desarrollo`, la vista
            // principal, que siempre está ⇒ la regla no tendría a quién corregir: **sería inerte**.
            // En PLEGADA eso NO está medido, y ahí sí cabe un taladro en un ala perpendicular a la
            // cara. Esta línea lo mide antes de decidir si falta señal o si no hace falta.
            if (sheetMetal is not null)
            {
                try
                {
                    var lectura = Core.Layout.FlatPlateEdgeContent.Read(cuerpo3d, holes3d);
                    _log($"[Canto] {job.Component.FileName} ({sheetMetal.Kind}): {Core.Layout.FlatPlateEdgeContent.Describe(lectura)}");
                }
                catch (Exception ex)
                {
                    // La observación jamás tumba la generación.
                    _log($"[Canto] lectura fallida: {ex.GetType().Name} — se sigue sin ella.");
                }
            }

            // Chapa PLANA: la vista única es la CARA plegada (no el flat pattern especial), porque
            // Retrieve Dimensions devuelve 0 cotas sobre el flat pattern pero SÍ funciona sobre una
            // vista plegada — así la pieza plana recupera todas sus cotas (contorno, agujeros y sus
            // posiciones). Para una chapa plana la cara plegada y el desarrollo son la misma forma.
            // Se sondea qué orientación muestra la cara (mayor área proyectada).
            var faceOrientation = ViewOrientationTypeEnum.kFrontViewOrientation;
            if (sheetMetal is { Kind: SheetMetalViewKind.Flat })
                faceOrientation = _sheetMetal.ProbeFaceOrientation(sheet, modelDocument);

            // La escala se calcula contra las celdas REALES del layout que va a construirse:
            // pieza no-chapa → layout de fabricación (iso arriba a la derecha + ortogonales en
            // L); chapa plana (UNA vista acotada) → la iso es solo una esquina y la vista única
            // dispone de todo el resto (petición 2026-07-09); chapa plegada/compleja → vista
            // principal al 58-70 % del ancho a toda altura.
            var layoutKind = sheetMetal == null
                ? DrawingLayoutHelpers.ViewLayoutKind.PartGrid
                : sheetMetal.Kind == SheetMetalViewKind.Flat
                    ? DrawingLayoutHelpers.ViewLayoutKind.SheetMetalSingleView
                    : DrawingLayoutHelpers.ViewLayoutKind.SheetMetal;

            var scaleInfo = sheetMetal?.FlatInfo ?? job.Component;
            var (orthoScale, isoScale) = DrawingLayoutHelpers.ChooseSheetSizeAndScale(
                sheet, scaleInfo, _log, "[PartDrawingBuilder]", layoutKind);

            // La tabla de información de la pieza va PRIMERO (esquina inferior IZQUIERDA —
            // petición 2026-07-10) y las vistas se reparten el espacio restante sin ocupar el
            // suyo. Se recrea en cada vuelta de la escalada porque la hoja cambia de tamaño.
            DrawingLayoutHelpers.BuildViewsDelegate buildViews;
            // Peldaño de escalada (30ª/32ª tanda): cuando la ÚNICA vista acotable de una chapa
            // queda saturada, antes de crecer de hoja se reintenta en el MISMO tamaño. Chapa
            // PLANA (petición 2026-07-10): se conserva UNA sola vista y la congestión se
            // descarga en vistas de DETALLE ampliadas más agresivas (clústeres desde 2 cotas),
            // que absorben radios/diámetros/medidas locales y las ahorran en la vista. Chapa
            // PLEGADA: desarrollo GEMELO (30ª) — el dedup por carga reparte las cotas.
            var twinViewActive          = false;
            var alternativeLayoutTried  = false;
            var aggressiveDetailsActive = false;
            // 100.4 (traza de composición de CHAPA, solo observación): las acotables que el
            // builder de chapa construyó en la ÚLTIMA vuelta, y QUIÉN armó los detalles
            // agresivos (el reintento de chapa plana o el bucle QA — dos autoridades distintas
            // sobre la misma palanca, que es justo lo que el mapa debe distinguir).
            List<string>? lastChapaAcotables = null;
            var chapaRetryArmedDetails = false;
            var qaLoopArmedDetails     = false;

            // ── E9 (93ª-septies): estado del ARRANQUE MÍNIMO de vistas ───────────────────────
            // Se arranca con la primera del orden de crecimiento (Frontal) y la iso; el peldaño
            // `tryGrowViews` añade la siguiente cuando la medida dice que falta. Con el flag OFF
            // el conjunto permitido es null = todas, y nada de esto interviene.
            DrawingLayoutHelpers.MinimalViewsAllowed =
                DrawingLayoutHelpers.EnableMinimalViewStart && sheetMetal == null
                    ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                        { Core.Layout.MinimalViewPlanner.GrowthOrder[0] }
                    : null;
            var vistasCrecidas = 0;

            // ── ⭐ VISTA DE LOS TALADROS (97ª, petición del usuario) ─────────────────────────────
            // *«En los planos de fabricación, si existen agujeros, una de las vistas seleccionadas
            // debe ser aquella en la que aparecen visibles»*. La regla de oficio: un taladro se acota
            // donde se ve REDONDO — mirando a lo largo de su eje; de perfil es un par de líneas
            // ocultas y su diámetro no se puede acotar sin que el plano mienta.
            //
            // Se decide AQUÍ, una vez por pieza y con la señal que ya existía (`HoleFeature.Axis`), y
            // se consume al planificar la rejilla. Con la rejilla completa la vista exigida ya está
            // (Frontal/Superior/Lateral están todas), así que esto SOLO muerde cuando alguien recorta
            // —receta de estrato, política de nº de vistas, arranque mínimo—, que es justo donde se
            // podía perder. ⚰️ 31ª: `RequiredHoleView` BORRADO con su flag; la exigencia viaja por
            // `ArbitrationRequiredView`, que además es ya la fuente de la atribución del Ø.
            DrawingLayoutHelpers.ArbitrationRequiredView = null;
            // 100.5.3: estado de la vía de autoridad, por plano.
            DrawingLayoutHelpers.PartAuthorityProposals = null;
            DrawingLayoutHelpers.PartAuthorityExclusiveInfo = null;
            DrawingLayoutHelpers.LastAuthorityNote = null;
            var authorityPruneProposed = false;
            // 100.5.4 (23ª): estado de la SUPRESIÓN INFORMADA, por plano.
            DrawingLayoutHelpers.PartSuppressedViews = null;
            var supresionIntentada = false;
            string? vistaSuprimidaInformada = null;
            List<double>? valoresPreSupresion = null;
            Core.Layout.PlannedViewOrientation? holeRequired = null;
            string? holeReason = null;
            if (sheetMetal == null && holes3d.Count > 0)
            {
                var decision = Core.Layout.HoleViewSelector.Decide(holes3d);
                holeRequired = decision.Required;
                holeReason = decision.Reason;
                // 100.3: la señal del árbitro viaja SIEMPRE — la consume el `ViewAuthorityEngine`
                // (adoptado) y, gateada, la atribución del Ø en el planner de cotas.
                DrawingLayoutHelpers.ArbitrationRequiredView = decision.Required;
            }

            if (sheetMetal != null)
                buildViews = (sh, os, isoS) =>
                {
                    DeleteStaleDetailViews(sh);
                    var tableTopY = RecreatePartInfoTable(sh, job.Component);
                    var built = _sheetMetal.BuildViews(sh, modelDocument, os, isoS, sheetMetal.Kind, faceOrientation, tableTopY, twinViewActive, bendFoldedOrientation);
                    // 100.4: la composición REAL de esta vuelta, para la traza (la última gana —
                    // mismo contrato que la rejilla de pieza).
                    try
                    {
                        lastChapaAcotables = built.DimensionableViews
                            .Select(v => { try { return v.Name; } catch { return ""; } })
                            .Where(n => n.Length > 0)
                            .ToList();
                    }
                    catch { }
                    return built;
                };
            else
                buildViews = (sh, os, isoS) =>
                {
                    DeleteStaleDetailViews(sh);
                    var tableTopY = RecreatePartInfoTable(sh, job.Component);
                    return DrawingLayoutHelpers.BuildPartGridViews(
                        _inventorApp, sh, modelDocument, os, isoS, _log, tableTopY);
                };

            // Cotas de la ÚLTIMA vuelta de la escalada — para los chequeos de tabla del QA, que
            // se aplican sobre el estado final del plano (patrón UnionCoverage).
            List<GeneralDimension>? finalDims = null;

            // "escalada" = construir vistas + generar cotas + optimizar + QA, repetido por cada
            // tamaño de hoja probado. El profiler ya mide retrieve/dedup/radiales/detalles DENTRO
            // de ella; el resto de "escalada" (escalada − esas) es creación de vistas + optimizador
            // + QA + sheet.Update, que la corrida _11:3x reveló como el grueso real del tiempo.
            // Plan documental (plan_evolucion2 F1 v1, 57ª): la fotografía consolidada de las
            // decisiones de composición, registrada por plano — semilla de la explicabilidad.
            var docPlan = DocumentPlanner.Plan(
                sheetMetal != null ? PlaneDocumentKind.SheetMetal : PlaneDocumentKind.Part,
                _profile, reserveInfoTable: true);

            // F1a (86ª-ter): la estrategia documental GANADORA del DSO del conjunto SE EJECUTA
            // aquí — recorta el presupuesto de detalles del plan de esta pieza (la inyecta
            // DrawingCreator tras planificar el despiece). Sin política → el perfil manda.
            if (ExecutionPolicy is { OverridesDetails: true } policy)
            {
                var cap = policy.MaxDetailViews!.Value;
                docPlan = docPlan with
                {
                    MaxDetailViews = cap,
                    MigrateDenseClusters = cap > 0 && docPlan.MigrateDenseClusters,
                    DetailConfig = docPlan.DetailConfig with
                    {
                        MaxDetailViews = cap,
                        MigrateDenseClusters = cap > 0 && docPlan.DetailConfig.MigrateDenseClusters,
                    },
                };
                _log($"[PartDrawingBuilder] Estrategia del conjunto EJECUTADA: {policy.Summary()}.");
            }

            _log(DocumentPlanner.Describe(docPlan));

            // 🧭 ViewPlan OBSERVACIONAL COMPLETO (FASE 99.2): con el plan documental ya
            // construido se declaran JUNTAS las dos señales — taladros (Required) y composición
            // de la receta (Preferred, traducida a orientación canónica) — y si la receta
            // recorta la vista exigida, el DÉFICIT se DECLARA (jamás se corrige aquí: esa fue
            // la A/B negativa de la reposición). Salida intacta: solo log.
            if (holeRequired != null || docPlan.AllowedViewNames != null)
            {
                try
                {
                    var composicion = (docPlan.AllowedViewNames ?? Array.Empty<string>())
                        .Select(n => DrawingLayoutHelpers.OrientationOfViewName(n)?.ToString() ?? n)
                        .ToList();
                    var viewPlan = Core.Layout.ViewPlanner.Plan(
                        composicion, holeRequired?.ToString(), holeReason);
                    _log($"[ViewPlan] {Core.Layout.ViewPlanner.Summary(viewPlan)}");
                    if (docPlan.AllowedViewNames != null)
                    {
                        var deficit = Core.Layout.ViewPlanner.Unmet(viewPlan, composicion);
                        if (deficit.Count > 0)
                            _log("[ViewPlan] ⚠️ DÉFICIT: la composición no satisface " +
                                 string.Join(", ", deficit.Select(d => $"{d.Orientation} ({d.Reason})")) +
                                 " — se declara, no se corrige.");
                    }
                }
                catch { /* la observación jamás tumba la generación */ }
            }

            var escalationStopwatch = System.Diagnostics.Stopwatch.StartNew();
            var qualityReport = DrawingLayoutHelpers.BuildViewsAndArrangeDimensionsWithSheetEscalation(
                _inventorApp, sheet, modelDocument, scaleInfo, orthoScale, isoScale,
                _log, "[PartDrawingBuilder]",
                // "vistas" mide la creación de vistas (AddBaseView, sospechoso nº1 del hueco de
                // escalada); "pipeline" el total de produceDimensions (retrieve..contorno). El
                // resto de escalada (escalada − vistas − pipeline − sheet.Update) es optimizador
                // + QA + ordenación — el siguiente sitio a mirar si estos dos no lo explican.
                (sh, os, isoS) => profiler.Measure("vistas", () => buildViews(sh, os, isoS)),
                produceDimensions: (orthoViews, _) => profiler.Measure("pipeline", () =>
                {
                    // El pipeline de cotas (retrieve → normalizar → perfil → dedup → validar →
                    // radiales → ⌀ interiores → abanico → detalles → contorno) vive en
                    // PartDimensionPipeline (35ª tanda). Se retiene el resultado para los
                    // chequeos finales de tabla (patrón UnionCoverage).
                    // pla_sematica.md v3 Fase 5 (64ª): la política de detalles la MANDA el plan
                    // documental (docPlan.DetailConfig, construido desde el perfil) — el pipeline
                    // de layout ya no la lee del perfil por su cuenta. Mismos valores que antes.
                    finalDims = _pipeline.Produce(sheet, orthoViews, profiler,
                        ensureContour: sheetMetal != null, aggressiveDetails: aggressiveDetailsActive,
                        detailPolicy: docPlan.DetailConfig);
                    return finalDims;
                }),
                checks: _profile.Qa,
                profile: _profile,
                // Suelo semántico por cota (plan de acotado §7): el pipeline clasifica cada
                // cota una vez y aquí el optimizador lo consume — cadena conectada
                // creación→clasificación→prioridad→layout.
                semanticWeightFloor: dim => _pipeline.SemanticWeightFloorOf(dim),
                layoutKind: layoutKind,
                extraObstacles: () => GetExtraObstacles(sheet),
                tryAlternativeLayout: _ =>
                {
                    // Solo chapas de UNA vista acotable (Flat/Bent), y solo una vez: si con el
                    // reintento sigue sin caber, la escalada de hoja continúa como siempre.
                    if (alternativeLayoutTried || sheetMetal == null || sheetMetal.Kind == SheetMetalViewKind.Complex)
                        return false;

                    alternativeLayoutTried = true;

                    // ── 🏛️ 100.5.6 (28ª): LA RUTA DE CHAPA AL CONTRATO ───────────────────────
                    // El gemelo deja de añadirse solo: se PROPONE al `ViewAuthorityEngine` con
                    // su motivo, y el TECHO que declara la clasificación (plana 1 · plegada 2)
                    // es el dato con el que el engine juzga. La decisión que sale es la misma
                    // que tomaba el `if` de abajo —por eso la A/B espera PARIDAD— pero ahora
                    // está atribuida y explicada, y la chapa entra en el mismo contrato que
                    // pieza (100.5.3) y estructura (100.5.5). Con el flag OFF, el `if` manda.
                    var gemeloAceptado = sheetMetal.Kind != SheetMetalViewKind.Flat;
                    if (DrawingLayoutHelpers.EnableSheetMetalCompositionAuthority)
                    {
                        // ⭐ TECHO 1 TAMBIÉN EN PLEGADA (28ª, orden del usuario 05-08): *«el gemelo
                        // no debería existir como FIGURA en un sistema gobernado — sí como señal»*.
                        // Se mata por DATO, no borrando código: la señal sigue declarada, trazada y
                        // arbitrada, y el engine la rechaza SIEMPRE por techo. Si una medida futura
                        // pide el gemelo, se sube el techo y vuelve — sin resucitar nada.
                        //
                        // La evidencia que lo respalda (28ª, P008, el único caso vivo del canario):
                        //  · `vistas_geometria: Desarrollo:3c/0p · Desarrollo B:1c/0p` ⇒ **0 aristas
                        //    propias en ambas**: la 2ª figura no aporta geometría (dato, no juicio);
                        //  · reparto **3 cotas contra 1**: se duplica una figura entera de hoja para
                        //    UNA cota, disparado por UN solo conflicto — el patrón del detalle vacío
                        //    de la 26ª;
                        //  · **distorsiona el juez**: cuenta como 2ª ortogonal (`["Front","Front"]`) y
                        //    hacía que el motor cuadrase el recuento con el humano por accidente
                        //    (la deriva del canario, 28ª);
                        //  · **depende de la TABLA**: 3 planos con gemelo con tabla → 1 sin ella. Una
                        //    decisión de HOJA cambiaba el nº de vistas: la mezcla de capas que el
                        //    contrato existe para romper.
                        // El sustituto ya existe y está adoptado: la vía de la chapa PLANA (detalles
                        // ampliados); si aun así no cabe, la escalada crece de hoja como siempre.
                        // ⚠️ SIN MEDIR (orden expresa del usuario: «implementalo sin medirlo»). Va
                        // dentro del flag 100.5.6, que sigue OFF ⇒ hoy NO cambia la salida. Su A/B
                        // —A `20260805_094031` (techo 2) vs B (techo 1), gate de conservación y
                        // `[HojaPlan]` para ver si crece de hoja— queda pendiente en PENDIENTES.
                        // ⚗️ 31ª: el techo deja de ser un literal para poder MEDIRLO. Es la deuda
                        // declarada de la 28ª —el techo 1 entró SIN A/B, por orden expresa— y que
                        // la auditoría de la 30ª corrigió: **no está inerte**, porque
                        // `EnableSheetMetalCompositionAuthority` lleva `true` desde la 28ª.
                        // ⚠️ La A/B se INVIERTE respecto a como se diseñó: entonces el techo 2 era
                        // producción y el 1 el candidato; hoy el 1 ES producción, así que
                        // A = producción (1) · B = este knob a 2. Con 2 y la Plegada ya compuesta,
                        // el gemelo `Desarrollo B` deja de romper el techo y vuelve como FIGURA.
                        // REVERT: 1.
                        var techo = SheetMetalMaxOrthos;
                        // B3 (30ª): si la Plegada Required está compuesta, la resolución de la
                        // saturación debe VERLA — el veredicto del gemelo no cambia (el techo lo
                        // rechaza igual), pero la traza declara la composición real del plano.
                        var basePlanChapa = bendFoldedOrientation != null
                            ? new[] { "Desarrollo", "Plegada" }
                            : new[] { "Desarrollo" };
                        var señalesChapa = new Core.Layout.ViewAuthoritySignals(
                            basePlanChapa,
                            Required: bendFoldedOrientation != null
                                ? new[] { new Core.Layout.AuthoritySignal("Plegada", "perfil de plegado exigido (B3)") }
                                : null,
                            MinOrthosFloor: 1,
                            MaxOrthos: techo,
                            AdditionProposals: new[]
                            {
                                new Core.Layout.AuthoritySignal(
                                    "Desarrollo B",
                                    $"chapa {sheetMetal.Kind} saturada: repartir cotas y radios (peldaño previo a crecer de hoja)"),
                            });
                        var planChapa = Core.Layout.ViewAuthorityEngine.Decide(señalesChapa);
                        gemeloAceptado = planChapa.SecondaryViews.Contains("Desarrollo B", StringComparer.OrdinalIgnoreCase);
                        // B3: la nota de saturación se APPENDEA a la de plan si existe — las dos
                        // resoluciones del plano viajan juntas al informe, ninguna pisa a la otra.
                        DrawingLayoutHelpers.LastChapaAuthorityNote =
                            (DrawingLayoutHelpers.LastChapaAuthorityNote is { Length: > 0 } prevNota
                                ? prevNota + " ‖ "
                                : "") +
                            $"chapa({sheetMetal.Kind}): " +
                            Core.Layout.ViewAuthorityEngine.Summary(señalesChapa, planChapa) +
                            $" · techo={techo}";
                        _log($"[ViewAuthority] {DrawingLayoutHelpers.LastChapaAuthorityNote}");
                        foreach (var t in planChapa.AuthorityTrace.Where(x => x.Contains("Adicion")))
                            _log($"[ViewAuthority]   {t}");
                    }

                    // Chapa PLANA (petición 2026-07-10): se conserva UNA sola vista — nada de
                    // vistas añadidas. La congestión puntual se descarga extrayendo DETALLES
                    // ampliados de las zonas densas (radios/diámetros/medidas migran allí y se
                    // ahorran en la vista): el reintento baja el mínimo de cotas por clúster.
                    // El desarrollo de una chapa PLEGADA sí admite el gemelo de la 30ª.
                    if (!gemeloAceptado)
                    {
                        aggressiveDetailsActive = true;
                        chapaRetryArmedDetails = true; // 100.4: atribución en la traza
                        _log("[PartDrawingBuilder] Chapa plana SATURADA: reintento en el MISMO tamaño con extracción de DETALLES más agresiva (la vista única se conserva).");
                    }
                    else
                    {
                        twinViewActive = true;
                        _log("[PartDrawingBuilder] Chapa plegada SATURADA: se añade desarrollo GEMELO para repartir cotas y radios (peldaño previo a crecer de hoja).");
                    }
                    return true;
                },
                // Bucle QA activo (plan_evolucion2 F9 v1, 57ª): el peldaño de saturación de la
                // escalada puede armar la misma migración agresiva que el reintento de chapa —
                // para CUALQUIER pieza — y desarmarla si su guardia lo revierte.
                armAggressiveDetails: () =>
                {
                    if (aggressiveDetailsActive) return false;
                    aggressiveDetailsActive = true;
                    qaLoopArmedDetails = true; // 100.4: aquí el que decide es el BUCLE QA (F9)
                    return true;
                },
                disarmAggressiveDetails: () => aggressiveDetailsActive = false,
                // ── E9: el peldaño de CRECIMIENTO de vistas (93ª-septies) ────────────────────
                // La decisión es de Core (`MinimalViewPlanner`, testeado desde la 90ª): se le da el
                // uso REAL de cada vista y las señales de información que falta, y él dice si hay
                // que crecer y con cuál. Aquí solo se ejecuta: se amplía el conjunto permitido y se
                // devuelve true para que la escalada repita en el MISMO tamaño de hoja.
                tryGrowViews: (dims, ortos, report) =>
                {
                    // ── 🧪 100.5.4 (23ª): SUPRESIÓN INFORMADA EJECUTABLE (una vez por plano) ──
                    // La decisión completa, solo-snapshot: veredicto del DimensionPlanner (nada
                    // huérfano) + TODAS las cotas de la vista con destino (valor → círculo →
                    // arista) + suelo ≥2. Orden de candidatas DECLARADO: Trasera (la menos
                    // informativa del oficio) → Frontal (la evidencia humana de Fijacion 80) →
                    // Lateral → Superior; la preferencia fina entre pares válidos es del §7.
                    // Se registran los VALORES pre-supresión: el gate 100.5.4-A (conservación)
                    // se mide contra ellos al cerrar el plano.
                    if (DrawingLayoutHelpers.EnableInformedViewSuppression && sheetMetal == null &&
                        !supresionIntentada)
                    {
                        supresionIntentada = true;
                        try
                        {
                            var snapS = SnapshotReader.Read(sheet);
                            var canonS = new[] { "Trasera", "Frontal", "Lateral", "Superior" };
                            var ortosS = snapS.Views
                                .Where(v => v.Kind == Core.Snapshot.ViewKind.Ortho &&
                                            canonS.Contains(v.Name, StringComparer.OrdinalIgnoreCase))
                                .ToList();
                            if (ortosS.Count >= 3)
                            {
                                var valoresCotasS = dims
                                    .Select(d => { try { return DrawingLayoutHelpers.EffectiveModelValue(d); } catch { return 0.0; } })
                                    .Where(v => v > 0).ToList();
                                var vistaRedondaS = holeRequired switch
                                {
                                    Core.Layout.PlannedViewOrientation.Front => "Frontal",
                                    Core.Layout.PlannedViewOrientation.Top => "Superior",
                                    Core.Layout.PlannedViewOrientation.Right => "Lateral",
                                    Core.Layout.PlannedViewOrientation.Back => "Trasera",
                                    _ => (string?)null,
                                };
                                var matrizS = Core.Dimensioning.InformationCoverageEngine.Build(
                                    holes3d, vistaRedondaS,
                                    (job.Component.LengthMm / 10.0, job.Component.WidthMm / 10.0, job.Component.HeightMm / 10.0),
                                    null, valoresCotasS);

                                var obsS = ortosS.ToDictionary(v => v.Name,
                                    _ => new List<Core.Dimensioning.DimensionPlanner.DimObservation>(),
                                    StringComparer.OrdinalIgnoreCase);
                                foreach (var d in snapS.Dimensions)
                                    foreach (var ancla in d.Anchors)
                                    {
                                        var idxS = Core.Snapshot.SnapshotQueries.OwnerViewIndex(snapS.Views, ancla);
                                        var vS = ortosS.FirstOrDefault(x => x.Index == idxS);
                                        if (vS != null)
                                        {
                                            obsS[vS.Name].Add(new Core.Dimensioning.DimensionPlanner.DimObservation(d.Value, d.Anchors));
                                            break;
                                        }
                                    }
                                var curvasS = (IReadOnlyDictionary<string, IReadOnlyList<Core.Snapshot.CurveInfo>>)
                                    ortosS.ToDictionary(v => v.Name,
                                        v => (IReadOnlyList<Core.Snapshot.CurveInfo>)v.Curves.ToList(),
                                        StringComparer.OrdinalIgnoreCase);
                                var radiosS = matrizS.Rows
                                    .Where(r => r.Feature.StartsWith("agujero", StringComparison.OrdinalIgnoreCase) &&
                                                r.ValueCm is { } va && va > 0)
                                    .Select(r => r.ValueCm!.Value / 2.0).ToList();

                                var nombresS = ortosS.Select(v => v.Name).ToList();
                                foreach (var candidata in canonS)
                                {
                                    if (!nombresS.Contains(candidata, StringComparer.OrdinalIgnoreCase)) continue;
                                    var restantesS = nombresS
                                        .Where(n => !string.Equals(n, candidata, StringComparison.OrdinalIgnoreCase)).ToList();
                                    if (restantesS.Count < 2) continue;
                                    var veredictoS = Core.Dimensioning.DimensionPlanner.TrySuppressView(matrizS, candidata, restantesS);
                                    if (!veredictoS.CanSuppress) continue;
                                    var circulosS = (IReadOnlyList<Core.Dimensioning.DimensionPlanner.HoleCircle>)
                                        ortosS.First(v => string.Equals(v.Name, candidata, StringComparison.OrdinalIgnoreCase))
                                            .Curves
                                            .Where(c => c.IsFullCircle && c.Center is not null && c.RadiusCm is { } rc &&
                                                        radiosS.Any(ra => Math.Abs(rc - ra) <= ra * 0.02))
                                            .Select(c => new Core.Dimensioning.DimensionPlanner.HoleCircle(c.Center!.Value, c.RadiusCm!.Value))
                                            .ToList();
                                    var propuestasS = Core.Dimensioning.DimensionPlanner.ProposeReassignments(
                                        matrizS, candidata, restantesS, obsS[candidata], circulosS, curvasS);
                                    if (propuestasS.Any(p => p.ToView == null)) continue; // cota sin destino: NO se toca

                                    vistaSuprimidaInformada = candidata;
                                    valoresPreSupresion = snapS.Dimensions.Select(d => d.Value).ToList();
                                    DrawingLayoutHelpers.PartSuppressedViews =
                                        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { candidata };
                                    _log($"[Supresion] DECIDIDA: '{candidata}' — {veredictoS.Reason}; " +
                                         $"{propuestasS.Count} cota(s), todas con destino " +
                                         $"[{string.Join(" · ", propuestasS.Select(p => $"{p.ValueCm * 10:0.#}mm→{p.ToView}"))}] " +
                                         "— la vuelta se repite y las cotas se re-producen en las supervivientes");
                                    return true;
                                }
                            }
                        }
                        catch { /* la decisión jamás tumba el plano; sin decisión no hay cambio */ }
                    }

                    // ── 🏛️ 100.5.3: PROPUESTA de supresión POST-COTAS (una vez por plano) ─────
                    // El orden del usuario hecho mecanismo: extraer cotas → clasificar por vista
                    // (por ANCLA, la lección de la 94ª) → PROPONER la supresión de las mudas. La
                    // decisión NO se toma aquí: el engine la juzga en la vuelta siguiente contra
                    // la información exclusiva (F5) y el suelo — y puede rechazarla con motivo.
                    if (DrawingLayoutHelpers.EnableCompositionAuthority && sheetMetal == null &&
                        !authorityPruneProposed)
                    {
                        authorityPruneProposed = true;
                        try
                        {
                            var snap = SnapshotReader.Read(sheet);
                            var ortosSnap = snap.Views
                                .Where(v => v.Kind == Core.Snapshot.ViewKind.Ortho).ToList();
                            var cotasPorVista = ortosSnap.ToDictionary(
                                v => v.Name, _ => 0, StringComparer.OrdinalIgnoreCase);
                            foreach (var d in snap.Dimensions)
                                foreach (var ancla in d.Anchors)
                                {
                                    var idxV = Core.Snapshot.SnapshotQueries.OwnerViewIndex(snap.Views, ancla);
                                    var vista = ortosSnap.FirstOrDefault(x => x.Index == idxV);
                                    if (vista != null) { cotasPorVista[vista.Name]++; break; }
                                }
                            var vecesPorClave = new Dictionary<int, int>();
                            foreach (var v in snap.Views)
                                foreach (var clave in v.Curves.Where(c => c.EdgeKey.HasValue)
                                             .Select(c => c.EdgeKey!.Value).Distinct())
                                    vecesPorClave[clave] = vecesPorClave.TryGetValue(clave, out var n) ? n + 1 : 1;
                            var exclusivas = ortosSnap.ToDictionary(
                                v => v.Name,
                                v => v.Curves.Where(c => c.EdgeKey.HasValue)
                                      .Select(c => c.EdgeKey!.Value).Distinct()
                                      .Count(c => vecesPorClave[c] == 1),
                                StringComparer.OrdinalIgnoreCase);
                            var mudas = cotasPorVista.Where(kv => kv.Value == 0)
                                .Select(kv => kv.Key).ToList();
                            if (mudas.Count > 0)
                            {
                                DrawingLayoutHelpers.PartAuthorityProposals =
                                    new HashSet<string>(mudas, StringComparer.OrdinalIgnoreCase);
                                DrawingLayoutHelpers.PartAuthorityExclusiveInfo = exclusivas;
                                _log($"[ViewAuthority] propuesta(s) de supresión post-cotas: " +
                                     $"{string.Join(", ", mudas)} (0 cotas por ancla) — el engine " +
                                     "juzga en la vuelta siguiente contra la información exclusiva");
                                return true; // repetir la vuelta en el MISMO tamaño con la decisión
                            }
                        }
                        catch { /* la propuesta jamás tumba el plano */ }
                    }

                    if (!DrawingLayoutHelpers.EnableMinimalViewStart ||
                        DrawingLayoutHelpers.MinimalViewsAllowed is not { } permitidas) return false;

                    // Tope duro: nunca más allá de la rejilla completa (garantiza terminación).
                    if (permitidas.Count >= Core.Layout.MinimalViewPlanner.GrowthOrder.Count) return false;

                    // ⭐ ATRIBUCIÓN POR ANCLA (corrección de la 94ª; antes era por contención del
                    // TEXTO). El ancla de una cota está SOBRE la geometría dibujada ⇒ cae dentro
                    // del rectángulo de su vista siempre. El texto NO: el optimizador lo saca fuera
                    // legítimamente cuando dentro no cabe, y eso hacía que una cota bien expresada
                    // se contase como «cota sin vista». Se lee UNA vez por cota y se resuelve en
                    // memoria con `SnapshotQueries.OwnerViewIndex` — de paso, menos COM que antes
                    // (una caja de texto por cota Y por vista).
                    // Vista con caja ILEGIBLE se queda fuera (TryBox): no se puede atribuir contra un
                    // rectángulo que no se pudo leer, y meterla con caja cero atribuiría a nadie.
                    var cajasVista = ortos
                        .Select(v => (Vista: v, Caja: InventorViews.TryBox(v)))
                        .Where(t => t.Caja is not null)
                        .Select((t, i) => new Core.Snapshot.ViewInfo(
                            i, InventorViews.Name(t.Vista), Core.Snapshot.ViewKind.Ortho,
                            t.Caja!.Value, 1.0, Array.Empty<Core.Snapshot.CurveInfo>()))
                        .ToList();

                    // Índice de vista propietaria por cota: la de su PRIMER ancla atribuible.
                    // −1 = ninguna vista presente la contiene (ni por sus anclas) = información que
                    // ninguna orientación actual expresa. `sinAncla` se cuenta aparte porque «no se
                    // pudo leer el anclaje» NO es «no hay vista que la exprese»: mezclarlos volvería
                    // a inventar crecimientos, que es el fallo que este paso corrige.
                    var sinAncla = 0;
                    var propietarias = new List<int>(dims.Count);
                    foreach (var d in dims)
                    {
                        var anclas = InventorDimensions.AnchorPoints(d);
                        if (anclas.Count == 0) { sinAncla++; continue; }
                        var idx = -1;
                        foreach (var p in anclas)
                        {
                            idx = Core.Snapshot.SnapshotQueries.OwnerViewIndex(cajasVista, p);
                            if (idx >= 0) break;
                        }
                        propietarias.Add(idx);
                    }

                    var usos = cajasVista
                        .Select(v => new Core.Layout.ViewUsage(
                            v.Name, false, propietarias.Count(i => i == v.Index)))
                        .ToList();

                    // «Información que falta» — la señal REAL, y aquí hubo que corregir el primer
                    // intento: usar solo las incidencias de COBERTURA (agujeros/radios sin cota) NO
                    // funciona, porque con menos vistas hay menos aristas visibles y el QA se queja
                    // MENOS justo cuando falta más información (medido: 0 crecimientos en la primera
                    // A/B). La señal que sí crece al faltar una vista es **`acotacion-general`**: el
                    // QA avisa cuando el TAMAÑO TOTAL de la pieza no está acotado, y con una sola
                    // orientación el tercer eje de la envolvente no se puede acotar.
                    var sinCubrir = report.Issues
                        .Where(i => i.Category is "acotacion-general" or "cobertura")
                        .Select(i => i.Message)
                        .Take(4)
                        .ToList();

                    // «Cotas sin vista», ahora por ANCLA: una cota cuyos anclajes no caen en ninguna
                    // ortogonal presente sí es información que ninguna orientación actual expresa.
                    // Medido en la 93ª-octies con el criterio VIEJO (texto): 7 falsas «cotas sin
                    // vista» por plano ⇒ 22 crecimientos ⇒ el plano volvía a 3 vistas y el score
                    // bajaba a 95,85. El REVERT de esa A/B está en el comentario del flag.
                    var sinVista = propietarias.Count(i => i < 0);

                    var decision = Core.Layout.MinimalViewPlanner.Decide(usos, sinVista, sinCubrir);
                    if (decision.NextViewToGrow is not string siguiente) return false;
                    if (!permitidas.Add(siguiente)) return false;

                    vistasCrecidas++;
                    // Huella obligatoria del mecanismo (la lección más cara de la 93ª: un flag ON
                    // que no deja huella no ha actuado). Se declaran las DOS señales por separado
                    // para poder atribuir el crecimiento a una o a otra al leer el log.
                    _log($"[PartDrawingBuilder] E9: crece a '{siguiente}' " +
                         $"({permitidas.Count} ortogonal(es) permitidas) — {decision.Reason} " +
                         $"[señales: sin-vista(ancla)={sinVista}, qa={sinCubrir.Count}, " +
                         $"sin-ancla-legible={sinAncla}]");
                    return true;
                });
            escalationStopwatch.Stop();
            profiler.Record("escalada", escalationStopwatch.Elapsed.TotalMilliseconds);

            // ── 99.3 (observación): DimensionSource + desglose de borrados de la vuelta FINAL —
            // el QA de cada corrida debe dar la información para medir estas decisiones (9ª
            // entrega). Log + Estadísticas informativas; el score no cambia.
            try
            {
                var borradas = _pipeline.LastDeletionBreakdown;
                _log($"[CotasPlan] retrieved={_pipeline.LastRetrievedCount} · " +
                     $"finales={finalDims?.Count ?? 0} · detalle={_pipeline.LastDetailMigratedCount} · " +
                     $"borradas: {(borradas.Length == 0 ? "ninguna" : borradas)}");
                qualityReport.Statistics["cotas_retrieved"] = _pipeline.LastRetrievedCount.ToString();
                if (borradas.Length > 0)
                    qualityReport.Statistics["cotas_borradas_desglose"] = borradas;
            }
            catch { /* la observación jamás tumba la generación */ }

            // ── 99.4 (observación): [SheetPlan] — las ZONAS DE FACTO de la hoja final. Nadie las
            // decide hoy (auditoría: «zonas de hoja: NADIE»); declararlas es el primer paso para
            // que el SheetPlan futuro tenga contra qué medirse. Solo log.
            try
            {
                var zonas = new List<string>();
                foreach (DrawingView v in sheet.DrawingViews)
                {
                    try { zonas.Add($"ViewZone:{v.Name}({v.Left:F0},{v.Top - v.Height:F0}→{v.Left + v.Width:F0},{v.Top:F0})"); }
                    catch { }
                }
                try
                {
                    var tb = sheet.TitleBlock.RangeBox;
                    zonas.Add($"TitleBlockZone({tb.MinPoint.X:F0},{tb.MinPoint.Y:F0}→{tb.MaxPoint.X:F0},{tb.MaxPoint.Y:F0})");
                }
                catch { }
                zonas.Add(DrawingLayoutHelpers.EnablePartInfoTable
                    ? "InfoZone:tabla"
                    : "InfoZone:AUSENTE(franja huérfana — orden 99ª)");
                _log($"[SheetPlan] zonas de facto: {string.Join(" · ", zonas)}");
            }
            catch { /* observación */ }

            // Observabilidad del consumo (93ª-septies): QUÉ decidió el conocimiento en esta pieza,
            // en el log y en el informe. Sin esto, un flag ON e inerte es indistinguible de un flag
            // ON que actúa y no cambia nada — que es exactamente lo que costó una A/B entera.
            if (DrawingLayoutHelpers.LastConsumptionNotes is { Length: > 0 } consumo)
            {
                _log($"[Delineante virtual] Decisión aplicada → {consumo}");
                qualityReport.Statistics["consumo_delineante"] = consumo;
                DrawingLayoutHelpers.LastConsumptionNotes = null;
            }
            // ⚰️ 31ª: la traza `[Taladros]`/`vista_taladros` se va con la reposición-parche que la
            // producía. La exigencia de taladros sigue siendo VISIBLE donde ahora se decide: la
            // traza `[ViewAuthority]` del engine la declara como `Required` con su motivo.
            if (vistasCrecidas > 0)
                qualityReport.Statistics["vistas_crecidas_e9"] = vistasCrecidas.ToString();
            // 🏛️ 100.5.3: la resolución del ViewAuthorityEngine, explicable — planned→resolved
            // con cada aceptación/rechazo motivado. La traza [Composicion] de abajo vigila que
            // NADIE mute después (mutations POST-resolución = 0, el criterio 100.5.4).
            if (DrawingLayoutHelpers.LastAuthorityNote is { Length: > 0 } autoridadNota)
            {
                _log($"[ViewAuthority] {autoridadNota}");
                qualityReport.Statistics["view_authority"] = autoridadNota;
                DrawingLayoutHelpers.LastAuthorityNote = null;
            }
            // ── 🧮 20ª entrega (paso 9): MATRIZ DE COBERTURA DE INFORMACIÓN, observacional ──────
            // Para cada característica fabricable con señal (agujeros · espesor · envolvente):
            // qué vista/cota/referencia necesita y si el plano la cubre. El emparejamiento es
            // por VALOR y así se declara (heurística — la asociación real cota↔feature es F5).
            // Solo log + Estadística: el score no se toca; el consumidor real es el DimensionPlan.
            try
            {
                var valoresCotas = finalDims?
                    .Select(d => { try { return DrawingLayoutHelpers.EffectiveModelValue(d); } catch { return 0.0; } })
                    .Where(v => v > 0)
                    .ToList();
                var vistaRedonda = holeRequired switch
                {
                    Core.Layout.PlannedViewOrientation.Front => "Frontal",
                    Core.Layout.PlannedViewOrientation.Top => "Superior",
                    Core.Layout.PlannedViewOrientation.Right => "Lateral",
                    Core.Layout.PlannedViewOrientation.Back => "Trasera",
                    _ => (string?)null,
                };
                var matriz = Core.Dimensioning.InformationCoverageEngine.Build(
                    holes3d, vistaRedonda,
                    (job.Component.LengthMm / 10.0, job.Component.WidthMm / 10.0, job.Component.HeightMm / 10.0),
                    sheetMetal?.ThicknessMm,
                    valoresCotas);
                if (matriz.Rows.Count > 0)
                {
                    _log($"[Cobertura] {matriz.Summary()}");
                    qualityReport.Statistics["cobertura_informacion"] = matriz.Summary();
                    var faltan = matriz.Rows
                        .Where(r => r.Status == Core.Dimensioning.CoverageStatus.Missing)
                        .ToList();
                    if (faltan.Count > 0)
                        qualityReport.Statistics["cobertura_sin_cubrir"] = string.Join(" · ",
                            faltan.Select(r => $"{r.Feature} → {r.RequiredView} ({r.RequiredDims})"));
                }

                // ── 🧭 [DimensionPlan] observacional (20ª, paso 10): el plan desde la matriz +
                // el VEREDICTO DE SUPRESIÓN POR INFORMACIÓN de cada ortogonal, junto a su
                // colocación REAL (cotas por ancla — la lección de la 94ª). Las dos columnas del
                // criterio-contrato de la Frontal: cuántas cotas habría que MOVER (colocación) y
                // si la información lo permite (matriz). Solo log + Estadística.
                if (sheetMetal == null && matriz.Rows.Count > 0 && finalDims is { Count: > 0 })
                {
                    // 22ª: TODO desde el snapshot (una lectura): cajas, anclas, valores… y los
                    // CÍRCULOS de taladro que habilitan el 2º escalón de asociación (anclaje
                    // geométrico). La atribución sigue siendo POR ANCLA (94ª) — el
                    // OwnerViewIndex del lector va por texto y el texto sale de la vista.
                    var canonicas = new[] { "Frontal", "Lateral", "Superior", "Trasera" };
                    var snapPlan = SnapshotReader.Read(sheet);
                    var ortosPlan = snapPlan.Views
                        .Where(v => v.Kind == Core.Snapshot.ViewKind.Ortho &&
                                    canonicas.Contains(v.Name, StringComparer.OrdinalIgnoreCase))
                        .ToList();
                    if (ortosPlan.Count == 0) throw new InvalidOperationException("sin ortogonales legibles");

                    var obsPorVista = ortosPlan.ToDictionary(
                        v => v.Name,
                        _ => new List<Core.Dimensioning.DimensionPlanner.DimObservation>(),
                        StringComparer.OrdinalIgnoreCase);
                    foreach (var d in snapPlan.Dimensions)
                    {
                        foreach (var ancla in d.Anchors)
                        {
                            var idx = Core.Snapshot.SnapshotQueries.OwnerViewIndex(snapPlan.Views, ancla);
                            var vistaAncla = ortosPlan.FirstOrDefault(x => x.Index == idx);
                            if (vistaAncla != null)
                            {
                                obsPorVista[vistaAncla.Name].Add(
                                    new Core.Dimensioning.DimensionPlanner.DimObservation(d.Value, d.Anchors));
                                break;
                            }
                        }
                    }
                    var cotasPorVista = obsPorVista.ToDictionary(
                        kv => kv.Key, kv => kv.Value.Count, StringComparer.OrdinalIgnoreCase);

                    // Círculos completos cuyo radio empareja algún agujero de la matriz (±2 %).
                    var radiosAgujero = matriz.Rows
                        .Where(r => r.Feature.StartsWith("agujero", StringComparison.OrdinalIgnoreCase) &&
                                    r.ValueCm is { } vAg && vAg > 0)
                        .Select(r => r.ValueCm!.Value / 2.0)
                        .ToList();
                    var circulosPorVista = ortosPlan.ToDictionary(
                        v => v.Name,
                        v => (IReadOnlyList<Core.Dimensioning.DimensionPlanner.HoleCircle>)v.Curves
                            .Where(c => c.IsFullCircle && c.Center is not null && c.RadiusCm is { } rc &&
                                        radiosAgujero.Any(ra => Math.Abs(rc - ra) <= ra * 0.02))
                            .Select(c => new Core.Dimensioning.DimensionPlanner.HoleCircle(
                                c.Center!.Value, c.RadiusCm!.Value))
                            .ToList(),
                        StringComparer.OrdinalIgnoreCase);

                    var nombresVistas = ortosPlan.Select(v => v.Name).ToList();
                    var planCotas = Core.Dimensioning.DimensionPlanner.Plan(matriz, nombresVistas);
                    _log($"[DimensionPlan] {planCotas.Summary()}" +
                         (planCotas.DeficitsDeclared.Count > 0
                             ? $" · deficits=[{string.Join(" · ", planCotas.DeficitsDeclared)}]" : ""));
                    qualityReport.Statistics["dimension_plan"] = planCotas.Summary();

                    var veredictos = new List<string>();
                    foreach (var vista in nombresVistas)
                    {
                        var restantes = nombresVistas
                            .Where(n => !string.Equals(n, vista, StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        var veredicto = Core.Dimensioning.DimensionPlanner.TrySuppressView(matriz, vista, restantes);
                        // (b) 21ª: la PROPUESTA de reasignación declarada — adónde iría cada
                        // información si la vista cayera. Nivel característica (la asociación
                        // cota-a-cota es F5); las cotas a MOVER son el recuento por ancla.
                        var destinos = veredicto.CanSuppress && veredicto.Reassignments.Count > 0
                            ? " → destinos: " + string.Join("+",
                                veredicto.Reassignments.Select(r => r.ToView).Distinct(StringComparer.OrdinalIgnoreCase))
                            : "";
                        veredictos.Add(
                            $"{vista}: cotas={cotasPorVista.GetValueOrDefault(vista)} · " +
                            $"suprimible_por_informacion={(veredicto.CanSuppress ? "SI" : "no")} ({veredicto.Reason}){destinos}");
                    }
                    _log($"[DimensionPlan] supresión: {string.Join(" | ", veredictos)}");
                    qualityReport.Statistics["dimension_plan_supresion"] = string.Join(" | ", veredictos);

                    // ── 🧭 (b) 21ª-bis: [Reasignacion] COTA-A-COTA para las suprimibles con
                    // cotas — cada cota asociada por valor hereda el destino de su
                    // característica; las «sin asociación (F5)» son el número exacto que falta
                    // para que la supresión sea ejecutable. Propone, no mueve.
                    var reasignaciones = new List<string>();
                    foreach (var vista in nombresVistas)
                    {
                        var restantes = nombresVistas
                            .Where(n => !string.Equals(n, vista, StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        var veredictoV = Core.Dimensioning.DimensionPlanner.TrySuppressView(matriz, vista, restantes);
                        if (!veredictoV.CanSuppress || cotasPorVista.GetValueOrDefault(vista) == 0) continue;
                        // 22ª-bis: el tercer escalón necesita las curvas por vista (arista compartida).
                        var curvasPorVista = (IReadOnlyDictionary<string, IReadOnlyList<Core.Snapshot.CurveInfo>>)
                            ortosPlan.ToDictionary(
                                v => v.Name,
                                v => (IReadOnlyList<Core.Snapshot.CurveInfo>)v.Curves.ToList(),
                                StringComparer.OrdinalIgnoreCase);
                        var propuestas = Core.Dimensioning.DimensionPlanner.ProposeReassignments(
                            matriz, vista, restantes, obsPorVista[vista], circulosPorVista[vista], curvasPorVista);
                        var conDestino = propuestas.Count(p => p.ToView != null);
                        var sinAsociar = propuestas.Count(p => p.ToView == null);
                        reasignaciones.Add(
                            $"{vista}: {propuestas.Count} cota(s) → {conDestino} con destino · {sinAsociar} sin asociación (F5)" +
                            (conDestino > 0
                                ? $" [{string.Join(" · ", propuestas.Where(p => p.ToView != null).Select(p => $"{p.ValueCm * 10:0.#}mm→{p.ToView}"))}]"
                                : ""));
                    }
                    if (reasignaciones.Count > 0)
                    {
                        _log($"[Reasignacion] {string.Join(" | ", reasignaciones)}");
                        qualityReport.Statistics["dimension_plan_reasignacion"] = string.Join(" | ", reasignaciones);
                    }
                }
            }
            catch { /* la observación jamás tumba la generación */ }
            // ── 🧪 100.5.4-A (23ª): EL GATE DE CONSERVACIÓN — el primero, por delante del score
            // (la orden: si esto falla, B falla aunque el score suba). Multiset de VALORES de
            // cota antes de suprimir vs plano final: 0 perdidas o FALLO declarado con la lista.
            if (vistaSuprimidaInformada != null && valoresPreSupresion != null)
            {
                try
                {
                    var antes = valoresPreSupresion
                        .GroupBy(v => Math.Round(v, 2))
                        .ToDictionary(g => g.Key, g => g.Count());
                    var despuesVals = (finalDims ?? new List<GeneralDimension>())
                        .Select(d => { try { return DrawingLayoutHelpers.EffectiveModelValue(d); } catch { return 0.0; } })
                        .ToList();
                    var despues = despuesVals
                        .GroupBy(v => Math.Round(v, 2))
                        .ToDictionary(g => g.Key, g => g.Count());
                    var perdidas = new List<string>();
                    foreach (var kv in antes)
                    {
                        var quedan = despues.TryGetValue(kv.Key, out var n) ? n : 0;
                        for (var i = 0; i < kv.Value - quedan; i++) perdidas.Add($"{kv.Key * 10:0.#}mm");
                    }
                    var conserva = perdidas.Count == 0;
                    var notaSupresion =
                        $"vista={vistaSuprimidaInformada} · cotas_antes={valoresPreSupresion.Count} · " +
                        $"cotas_despues={despuesVals.Count} · conservacion={(conserva ? "OK" : "FALLO")}" +
                        (conserva ? "" : $" · PERDIDAS=[{string.Join(" · ", perdidas)}]");
                    _log($"[Supresion] GATE 100.5.4-A: {notaSupresion}");
                    qualityReport.Statistics["supresion_informada"] = notaSupresion;
                    if (!conserva)
                        qualityReport.Statistics["supresion_conservacion_fallo"] = "YES";
                }
                catch { /* el gate se declara o no se afirma */ }
            }
            // ── 🧭 100.4: TRAZA DE COMPOSICIÓN DE LA RUTA CHAPA ─────────────────────────────────
            // La clasificación (Flat/Bent/Complex) es el `planned` — en chapa NO deciden ni la
            // receta, ni los taladros, ni E9 (todos condicionados a `sheetMetal == null`). Los
            // mutadores posibles son la ESCALADA (gemelo de la 30ª en plegada) y los DETALLES
            // AGRESIVOS, con dos brazos que arman la misma palanca (reintento de chapa plana ·
            // bucle QA F9). Se rellenan los estáticos de la traza y el bloque de abajo emite —
            // mismo formato y mismas métricas que la rejilla de pieza. SOLO observación.
            if (sheetMetal != null)
            {
                try
                {
                    // B3 (30ª): con la Plegada Required compuesta, el planned es el plan
                    // RESUELTO del engine — si el ejecutor la construyó, applied casa y
                    // mutations=0; si no, la traza lo canta como POST-resolución.
                    var plannedChapa = chapaPlanResolved != null
                        ? new List<string>(chapaPlanResolved)
                        : sheetMetal.Kind == SheetMetalViewKind.Complex
                            ? new List<string> { "Desarrollo", "Plegada" }
                            : new List<string> { "Desarrollo" };
                    var aplicadas = lastChapaAcotables ?? plannedChapa;

                    // 100.5.6: con la vía de autoridad activa el gemelo NO es una mutación de la
                    // escalada — es una ADICIÓN que el engine juzgó y aceptó, y así se atribuye
                    // (igual que `Autoridad/Poda` en estructura). Con el flag OFF, `Escalada +`.
                    var viaChapaAutoridad = DrawingLayoutHelpers.EnableSheetMetalCompositionAuthority;
                    var mutaciones = new List<string>();
                    foreach (var v in aplicadas.Except(plannedChapa, StringComparer.OrdinalIgnoreCase))
                        mutaciones.Add(string.Equals(v, "Desarrollo B", StringComparison.OrdinalIgnoreCase)
                            ? (viaChapaAutoridad ? $"Autoridad/Adicion +{v}" : $"Escalada +{v}")
                            : (viaChapaAutoridad ? $"??? +{v} (¡POST-resolución!)" : $"??? +{v}"));
                    foreach (var v in plannedChapa.Except(aplicadas, StringComparer.OrdinalIgnoreCase))
                        mutaciones.Add(viaChapaAutoridad ? $"??? −{v} (¡POST-resolución!)" : $"??? −{v}");

                    // Hallazgo 4 (29ª): el dueño es el token antes de `/` (`Autoridad/Adicion` ≡ `Autoridad`).
                    var modulos = mutaciones.Select(m => m.Split(' ')[0].Split('/')[0]).Distinct().Count();
                    var detallesArmadosPor = chapaRetryArmedDetails
                        ? "escalada-chapa"
                        : qaLoopArmedDetails
                            ? (aggressiveDetailsActive ? "qa-loop" : "qa-loop(revertido)")
                            : null;
                    DrawingLayoutHelpers.LastCompositionNote =
                        $"chapa({sheetMetal.Kind}): planned={string.Join("+", plannedChapa)} · " +
                        $"applied={string.Join("+", aplicadas)} · mutations={mutaciones.Count}" +
                        (mutaciones.Count > 0 ? $" [{string.Join(" · ", mutaciones)}]" : "") +
                        (detallesArmadosPor != null ? $" · detalles_agresivos={detallesArmadosPor}" : "") +
                        $" · authority_conflict={(modulos > 1 ? "YES" : "no")}";
                    DrawingLayoutHelpers.LastCompositionMutations = mutaciones.Count;
                    DrawingLayoutHelpers.LastCompositionOwners = modulos;
                    // B1 (28ª): las señales de PLEGADO observadas viajan al informe — el dato
                    // con el que B2 medirá el hueco (humano vs motor en ortogonales de Bent).
                    if (SheetMetalDrawingBuilder.LastBendSignals is { Length: > 0 } plegado)
                    {
                        qualityReport.Statistics["plegado_señales"] = plegado;
                        SheetMetalDrawingBuilder.LastBendSignals = null;
                    }
                    // B3-observación (29ª): el eje de cada pliegue, agrupado — el dato con el
                    // que B3 decidirá qué `Required` emitir. Solo viaja; nadie lo consume.
                    if (SheetMetalDrawingBuilder.LastBendAxes is { Length: > 0 } ejes)
                    {
                        qualityReport.Statistics["plegado_ejes"] = ejes;
                        SheetMetalDrawingBuilder.LastBendAxes = null;
                    }
                    // B3 (30ª): la decisión del resolutor viaja SIEMPRE en Bent — con el flag
                    // OFF es la observación previa (dry-run); con ON, la decisión emitida.
                    if (bendRequiredNote is { Length: > 0 })
                        qualityReport.Statistics["plegado_required"] = bendRequiredNote;
                    // Y el DECISOR, solo cuando B3 puso la vista de verdad (petición del
                    // usuario, 30ª): la A/B contará en cuántos planos decidió él.
                    if (bendDecisorNote is { Length: > 0 })
                        qualityReport.Statistics["plegado_required_decisor"] = bendDecisorNote;
                    // 100.5.6: la resolución del engine de chapa viaja al informe (mismo par
                    // traza+resolución que en pieza y estructura).
                    if (DrawingLayoutHelpers.LastChapaAuthorityNote is { Length: > 0 } notaChapa)
                    {
                        qualityReport.Statistics["viewauthority_chapa"] = notaChapa;
                        DrawingLayoutHelpers.LastChapaAuthorityNote = null;
                    }
                    // La chapa no arbitra: que la emisión no herede una resolución de otra pieza.
                    DrawingLayoutHelpers.LastArbitrationNote = null;
                }
                catch { /* la observación jamás tumba la generación */ }
            }
            // 🧭 99.6 (10ª entrega): la COMPOSICIÓN EFECTIVA observable — planificada → aplicada
            // con decisores. Cierra el hueco «dos fuentes de verdad» en modo observación.
            if (DrawingLayoutHelpers.LastCompositionNote is { Length: > 0 } comp)
            {
                _log($"[Composicion] {comp}");
                qualityReport.Statistics["composicion_efectiva"] = comp;
                // 100.1 (12ª entrega): las dos métricas del mapa de autoridad.
                qualityReport.Statistics["composition_decision_mutations"] =
                    DrawingLayoutHelpers.LastCompositionMutations.ToString();
                qualityReport.Statistics["composition_authority_owners"] =
                    DrawingLayoutHelpers.LastCompositionOwners.ToString();
                // 100.3: la resolución del árbitro, explicable (por qué existe cada vista).
                if (DrawingLayoutHelpers.LastArbitrationNote is { Length: > 0 } arb)
                {
                    _log($"[ViewPlan] resolución: {arb}");
                    qualityReport.Statistics["viewplan_resolucion"] = arb;
                    DrawingLayoutHelpers.LastArbitrationNote = null;
                }
                if (comp.Contains("authority_conflict=YES"))
                    qualityReport.Statistics["authority_conflict"] = "YES";
                DrawingLayoutHelpers.LastCompositionNote = null;
            }

            // SEGUNDA PASADA del plan documental (pla_sematica.md v3 Fase 4, 63ª-64ª): la
            // composición (vistas/secciones/detalles) se decidió arriba desde el perfil, ANTES
            // de que existieran las cotas — eso no cambia. Lo que sí se añade aquí, ya con las
            // cotas de la vuelta final clasificadas, son las recomendaciones documentales
            // (DocumentationSemanticEngine): el DocumentPlan pasa a LLEVARLAS de verdad, no solo
            // a que viajen como estadística aparte. `job.PartsList` (64ª): las HERMANAS de este
            // componente (misma estructura o mismas piezas sueltas — ver App/Program.cs y
            // Desktop/MainWindow.xaml.cs, que ya lo poblaban para el despiece) — no la lista
            // COMPLETA del ensamblaje, pero es señal real ya en memoria, sin tocar COM.
            var documentationRecommendations = DocumentationSemanticEngine.Recommend(
                job.PartsList ?? new List<InventorDrawingAutomation.Core.Models.InventorComponentInfo>(),
                _pipeline.LastKeptDimensionMetadata);
            // Recomendaciones de FEATURE RECOGNITION (FeatureRecognition.md paso 5, 83ª): cada
            // patrón geométrico de taladros → "Agrupar patrón de taladros" (confianza 1,0). Se unen
            // a las semánticas para que el plan documental las lleve todas.
            var featureRecommendations = FeatureSemanticBridge.Recommend(featurePatterns);
            docPlan = docPlan.WithRecommendations(
                featureRecommendations.Count == 0
                    ? documentationRecommendations
                    : documentationRecommendations.Concat(featureRecommendations).ToList());

            // Explicabilidad (plan_evolucion3 F8 v1, 58ª): el plan documental viaja también en
            // las Estadísticas del informe — cada plano cuenta QUÉ composición se decidió, y la
            // base de conocimiento lo acumula corrida a corrida.
            var planText = DocumentPlanner.Describe(docPlan);
            const string planPrefix = "[Plan documental] ";
            qualityReport.Statistics["plan_documental"] =
                planText.StartsWith(planPrefix, StringComparison.Ordinal) ? planText[planPrefix.Length..] : planText;

            // Relaciones/recomendaciones semánticas (pla_sematica.md Fase 5, 61ª): patrones
            // repetidos entre las cotas que quedaron en el plano final — solo Estadísticas,
            // igual que el plan documental de arriba; el score no se toca.
            SemanticReportBridge.ApplyTo(qualityReport, _pipeline.LastKeptDimensionMetadata);

            // Intención documental (plan_ev.md Fase 2 "Engineering Intent Engine", 70ª): qué debe
            // comprender el operario de esta pieza — objetivo de fabricación (tipo de componente)
            // + cotas críticas/inspección/montaje + grupos funcionales de las cotas conservadas.
            // Aditivo puro (Estadística, score intacto), mismo contrato que los bridges de arriba.
            // FeatureRecognition.md paso 4 (83ª): la señal 3D REAL (features3d) enriquece la
            // intención — CriticalFeatureCount = roscados + caras de montaje. Si no hubo lector,
            // features3d es null y la intención queda EXACTAMENTE como antes (CriticalFeatureCount=0).
            var planeContext = new PlaneContext(sheetMetal != null ? PlaneDocumentKind.SheetMetal : PlaneDocumentKind.Part);
            var intent = EngineeringIntentEngine.Infer(
                job.Component.Type, _pipeline.LastKeptDimensionMetadata, planeContext, features: features3d);
            if (!qualityReport.Statistics.ContainsKey("intencion_documental"))
                qualityReport.Statistics["intencion_documental"] = intent.Summary();

            // ESTRATEGIA DE ACOTACIÓN (siguientes.txt, Professional Dimensioning Engine): la
            // respuesta a "¿desde qué referencias y con qué esquema acotaría un delineante?" —
            // intención (motor 1) + datums (motor 2) + esquema baseline/cadena (motor 3).
            // Aditivo (Estadística, score intacto); que el generador ACOTE según la estrategia
            // es el consumo gated a corrida (PENDIENTES F1a).
            var strategy = ProfessionalDimensioningEngine.Compose(intent, datumPlan);
            if (!qualityReport.Statistics.ContainsKey("estrategia_acotacion"))
                qualityReport.Statistics["estrategia_acotacion"] = strategy.Summary();
            // F1a (86ª-ter): el plan documental TRANSPORTA la estrategia (patrón DetailConfig) —
            // el auditor post-dibujo la lee de ahí para verificar esquema y redundancia.
            docPlan = docPlan.WithStrategy(strategy);

            // Poda de redundantes ejecutada (F1a): cuántas cotas se retiraron por cadena
            // cerrada en la vuelta final. Estadística (observación) — el borrado ya ocurrió.
            if (!qualityReport.Statistics.ContainsKey("redundancia_podadas"))
                qualityReport.Statistics["redundancia_podadas"] = _pipeline.LastRedundantPrunedCount.ToString();

            // PERF-2 (93ª): cotas descartadas por el presupuesto de la hoja en la vuelta final —
            // el recorte se DECLARA (doctrina: un hueco se inventaría, no se esconde). Solo
            // aparece si el techo está activo y recortó.
            if (_pipeline.LastBudgetDroppedCount > 0 && !qualityReport.Statistics.ContainsKey("presupuesto_descartadas"))
                qualityReport.Statistics["presupuesto_descartadas"] = _pipeline.LastBudgetDroppedCount.ToString();

            // Señal 3D como Estadística propia (explicabilidad): qué reconoció el feature recognition
            // de la geometría real. Aditivo — solo aparece si hubo lector y features.
            if (features3d != null && !qualityReport.Statistics.ContainsKey("features_3d"))
                qualityReport.Statistics["features_3d"] = features3d.Summary;

            // GRAMÁTICA DOCUMENTAL (grammar.md, 84ª): la estrategia documental TÍPICA de la familia de
            // esta pieza (vistas/secciones/detalles/prioridad de cotas que un delineante suele aplicar).
            // Aditivo (Estadística, explicabilidad): describe el patrón, NO cambia el plano — que el
            // planner CONSUMA esta estrategia para decidir la salida sigue gated (grammar.md Fase 2/3).
            // F2c (85ª): la señal 3D desempata la función cuando el nombre calla (caras de
            // montaje → InterfazMontaje) — solo afecta al TEXTO de las Estadísticas de gramática/grafo.
            var docFamily = ComponentFunctionEngine.Describe(job.Component, features3d).Function;
            if (!qualityReport.Statistics.ContainsKey("gramatica_documental"))
                qualityReport.Statistics["gramatica_documental"] =
                    DocumentationGrammarEngine.For(docFamily).Summary();

            // GRAFO DE CONOCIMIENTO DOCUMENTAL (delineante.md Fase 9, 85ª): proyecta la estrategia de
            // la familia en un grafo familia→necesidades documentales. Aditivo (Estadística,
            // explicabilidad); es el substrato del futuro Documentation Critic (Fase 8, gated).
            if (!qualityReport.Statistics.ContainsKey("grafo_documental"))
                qualityReport.Statistics["grafo_documental"] =
                    DocumentationGraphBuilder.FromFamily(docFamily).Summary();

            // VOCABULARIO SEMÁNTICO (vocabulario.md, 84ª): qué REPRESENTA la pieza según el
            // lenguaje del delineante (nombre/descripción/part number) — categoría de ontología +
            // confianza multi-fuente. Aditivo (Estadística, explicabilidad): informa la intención,
            // no cambia el plano; que un perfil/planner DECIDA con ella sigue gated.
            var semanticTag = SemanticVocabularyEngine.Classify(job.Component);
            if (semanticTag.Category != OntologyCategory.Unknown &&
                !qualityReport.Statistics.ContainsKey("vocabulario_semantico"))
                qualityReport.Statistics["vocabulario_semantico"] = semanticTag.Summary();

            // QA SEMÁNTICO ACTIVO Y GATING (pla_sematica.md Fase 6 + plan_ev.md Fase 8; 71ª
            // no-gating → 72ª PROMOVIDO a Error gating con autorización explícita del usuario):
            // valida INTENCIÓN documental — "ninguna interfaz funcional debe quedar omitida"
            // (SemanticQualityRules). Sus hallazgos entran como ERRORES REALES (gating: el banco
            // los cuenta en ErrorCount, una interfaz funcional oculta ES un plano defectuoso). NO
            // llevan penalización de SCORE todavía (su categoría no está en CategoryPenalties):
            // asignar el peso de penalización exige medir contra el delineante (calibración) —
            // ese es el único paso que sigue gated. Por construcción del clasificador la regla
            // NUNCA dispara hoy (garantía de SemanticQualityRulesTests) → ErrorCount idéntico,
            // banco intacto; queda como RED DE SEGURIDAD viva (si el clasificador cambia y rompe
            // la garantía, el banco lo detecta de golpe).
            var semanticPairs = _pipeline.LastKeptDimensionMetadata
                .Select(d => (d, DimensionSemanticClassifier.Instance.Classify(d, planeContext)))
                .ToList();
            var semanticIssues = SemanticQualityRules.Validate(semanticPairs).ToList();
            foreach (var issue in semanticIssues)
                qualityReport.Issues.Add(issue);
            if (!qualityReport.Statistics.ContainsKey("qa_semantico_avisos"))
                qualityReport.Statistics["qa_semantico_avisos"] = semanticIssues.Count.ToString();

            // QA FUNCIONAL v1 (evolucion.md §12, 85ª-bis): la geometría declara roscados pero
            // ninguna cota de rosca quedó en el plano → aviso `fun-*` NO-GATING (visible, sin
            // score, excluido del gating del banco igual que `pro-*`/`sem-*`). Corrida-safe.
            var functionalIssues = FunctionalQualityRules.Validate(
                features3d, _pipeline.LastKeptDimensionMetadata);
            foreach (var issue in functionalIssues)
                qualityReport.Issues.Add(issue);
            if (!qualityReport.Statistics.ContainsKey("qa_funcional_avisos"))
                qualityReport.Statistics["qa_funcional_avisos"] = functionalIssues.Count.ToString();

            // Conjunto de documentos recomendado (plan_ev.md Fase 3, 72ª): documento primario por
            // tipo + Inspección si hay toleradas. Aditivo (Estadística), score intacto — la
            // decisión de PRODUCIR varios documentos por propósito (montaje/comercial) sigue sin
            // señal (Drawing Purpose Analyzer, v4 F1), así que esto informa, no genera.
            var documentSet = DocumentSetEngine.Recommend(
                job.Component.Type, sheetMetal != null, _pipeline.LastKeptDimensionMetadata);
            if (!qualityReport.Statistics.ContainsKey("documentos_recomendados"))
                qualityReport.Statistics["documentos_recomendados"] = documentSet.Summary();

            // El score debe reflejar la TABLA de información (petición 2026-07-09): cotas o
            // ángulos cuyo texto la pisa (solape-tabla) y una tabla que sobresale del borde o
            // del cajetín (tabla-colocacion). Lo conoce el generador, no el analizador — mismo
            // patrón que la cobertura de unión: añadir incidencias + Rescore.
            {
                // RE-ENCAJE final de la tabla con la geometría ya actualizada (el QA acaba de
                // hacer sheet.Update): la lectura de RangeBox al crearla puede mentir y dejarla
                // sobre el cajetín aunque la corrección inicial cuadrara.
                CorrectPartInfoTablePlacement(sheet, logIfStillOut: true);

                // Comprobación FINAL sobre la tabla (petición 2026-07-10): con el plano ya
                // terminado — y la tabla en su posición DEFINITIVA (el re-encaje de arriba pudo
                // moverla después de los rescates del bucle) — nada debe quedar sobre ella:
                // ni textos de cota, ni LÍNEAS de cota/auxiliares/leaders/arcos, ni vistas de
                // detalle. Lo que la pise se reajusta antes de puntuar.
                ResolveFinalTableOverlaps(sheet, finalDims);

                var scoreBefore = qualityReport.OverallScore;
                ApplyPartInfoTableChecks(qualityReport, sheet, finalDims);
                DrawingQualityAnalyzer.Rescore(qualityReport);
                if (qualityReport.OverallScore != scoreBefore)
                    _log($"[PartDrawingBuilder] Score ajustado por chequeos de tabla: {scoreBefore} → {qualityReport.OverallScore}.");
            }

            // Métrica de presentación (punto nº12): fracción de cotas del plano que acabaron en
            // vistas de DETALLE — cuanta más información local se descarga a detalles, más limpia
            // queda la vista principal. Estadística (no incidencia): no toca el score, y solo la
            // conocen las piezas (las estructuras no crean detalles). La lee el generador porque
            // el analizador de QA no distingue una vista de detalle de una vista ortogonal.
            if (finalDims is { Count: > 0 })
            {
                var migratedPct = 100.0 * _pipeline.LastDetailMigratedCount / finalDims.Count;
                qualityReport.Statistics["detalle_migracion_pct"] = migratedPct.ToString("F0");
                qualityReport.Statistics["detalle_vistas"] = _context.DetailViews.Count.ToString();
            }

            // DIAGNÓSTICO de calidad (pla_sematica.md v3 Fase 7, cableada 70ª): "explicar POR QUÉ,
            // no solo detectar". Aquí el QA ya terminó del todo (tras el Rescore de la tabla de
            // arriba), así que el diagnóstico es completo. Aditivo puro: solo Estadísticas del
            // informe (diagnostico_causa[_N]), el score no se toca — igual que SemanticReportBridge.
            QualityDiagnosisEngine.ApplyTo(qualityReport);

            // DESGLOSE JERÁRQUICO (PLAN_SCORES_JERARQUICOS J1, 90ª): las incidencias repartidas
            // en Normativa/Fabricación/Layout + veredicto jerárquico (la normativa filtra, no
            // compite). INFORMATIVO puro: Estadísticas, score oficial y banco intactos (el gate
            // real es J2, con su corrida). Los scores por eje reutilizan el Rescore OFICIAL
            // sobre las incidencias de cada eje — misma tabla de penalizaciones, ningún número
            // nuevo (D6).
            {
                var jerarquico = HierarchicalScoreEngine.Build(qualityReport);
                int AxisScore(IReadOnlyList<QualityIssue> issues)
                {
                    var axisReport = new QualityReport { DrawingName = qualityReport.DrawingName };
                    axisReport.Issues.AddRange(issues);
                    DrawingQualityAnalyzer.Rescore(axisReport);
                    return axisReport.OverallScore;
                }
                if (!qualityReport.Statistics.ContainsKey("score_normativo"))
                {
                    qualityReport.Statistics["score_normativo"] = AxisScore(jerarquico.NormativeIssues).ToString();
                    qualityReport.Statistics["score_fabricacion"] = AxisScore(jerarquico.ManufacturingIssues).ToString();
                    qualityReport.Statistics["score_layout"] = AxisScore(jerarquico.LayoutIssues).ToString();
                    qualityReport.Statistics["veredicto_jerarquico"] = jerarquico.Verdict;
                    if (jerarquico.NormativeViolations.Count > 0)
                        qualityReport.Statistics["violaciones_normativas"] =
                            string.Join(" · ", jerarquico.NormativeViolations.Take(3)) +
                            (jerarquico.NormativeViolations.Count > 3 ? " …" : "");
                }
            }

            // INFORME DE DECISIONES (plan_evolucion4 F13 / plan_evolucion3 F8, 80ª): consolida el
            // "por qué" — las razones ya calculadas (plan documental, intención, documentos,
            // diagnóstico, recomendaciones) que hasta ahora viajaban DISPERSAS en las Estadísticas
            // se recogen en una sola clave `informe_decisiones`. Se hace AQUÍ, cuando todas ya
            // están puestas. Aditivo puro (no recalcula, no toca el score).
            // CRIT-D consumo (93ª-septies): si la corrida trae deltas de criterio, el plano publica
            // lo que NO sabemos explicar de su diferencia con el delineante. Aditivo (una Estadística
            // más); sin `criterion-deltas.json` cargado no hay clave y el informe es el de siempre.
            if (Core.DecisionMining.CriterionDeltaRegistry.Count > 0 &&
                !qualityReport.Statistics.ContainsKey("delta_criterio_sin_explicar") &&
                Core.DecisionMining.CriterionDeltaRegistry.SinExplicar(qualityReport.DrawingName) is { } sinExplicar)
                qualityReport.Statistics["delta_criterio_sin_explicar"] = sinExplicar;

            var decisionReport = DecisionReportEngine.Compose(qualityReport.Statistics);
            if (!decisionReport.IsEmpty && !qualityReport.Statistics.ContainsKey("informe_decisiones"))
                qualityReport.Statistics["informe_decisiones"] = decisionReport.ToText();

            // Nota de espesor y material (chapa) — solo como RESPALDO si la tabla de información
            // no se pudo crear: la tabla ya lleva Espesor y Material, y la nota duplicada acababa
            // además FUERA del borde (se colocaba a la derecha del cajetín, que ya toca el marco
            // — visto en P010, corrida _112122).
            if (sheetMetal != null && _context.PartInfoTable == null)
                _sheetMetal.AddNote(sheet, sheetMetal);

            // (34ª tanda) La sonda de validación snapshot ≡ COM de la Fase B se RETIRÓ tras dos
            // corridas limpias (`_131111` y `_135317`: 21/21 piezas con 0 discrepancias y scores
            // idénticos) — el reader quedó demostrado fiel y la sonda costaba una lectura+relectura
            // de hoja por pieza. `SnapshotReader.LogValidation` sigue disponible para re-enchufarla
            // si un cambio futuro del reader lo pide.

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(job.OutputIdwPath)!);
            profiler.Measure("guardar", () => drawingDocument.SaveAs(job.OutputIdwPath, true));
            job.OutputIdwPath2 = "";
            _log($"[PartDrawingBuilder] Guardado: {job.OutputIdwPath}");

            // Vector de características del plano (plan de calibración, Fase 1) ANTES de
            // persistir el informe: además del .features.csv, vuelca sus estadísticas curadas
            // (cruces_aprox, solapes_texto, equilibrio…) en el quality.txt — más fiable de
            // observación, mismo score.
            // Propósito del plano (aprendizaje a dos niveles): .ipt = comercial, .iam = montaje
            // (regla del Drawing Purpose Analyzer, 73ª) — nunca se cruza en el emparejamiento.
            // F1d (86ª-ter): el plan documental viaja al exportador para el AUDITOR post-dibujo
            // (plan vs plano real: detalles/esquema/redundancia → Estadísticas de cumplimiento).
            DrawingFeatureExporter.TryWrite(sheet, job.OutputIdwPath, qualityReport, _log,
                montaje: job.Component.IsAssembly,
                plan: docPlan,
                prunedCount: _pipeline.LastRedundantPrunedCount);

            System.IO.File.WriteAllText(job.OutputIdwPath + ".quality.txt", qualityReport.ToText());

            // Tiempos por fase (revisión #10): total de la pieza + desglose acumulado entre las
            // vueltas de la escalada — para localizar el cuello de botella tras muchas piezas.
            buildStopwatch.Stop();
            var (updateCount, updateMs) = SheetUpdateMeter.Snapshot();
            _log($"[Profiler] {job.Component.FileName}: total {buildStopwatch.ElapsedMilliseconds} ms" +
                 (profiler.IsEmpty ? "" : $" | {profiler.Summary()}") +
                 $" | sheet.Update {updateMs:F0}ms×{updateCount}");
        }
        finally
        {
            CloseDrawingDocumentSafely(drawingDocument);
            CloseModelDocumentSafely(modelDocument);
            DrawingLayoutHelpers.ReleaseInventorComPressure(_inventorApp, _log);
        }
    }

    // Si el bloque try ya está propagando una excepción (p.ej. Inventor murió durante SaveAs) y
    // este Close también falla, .NET sustituye la excepción original por la de este finally — se
    // pierde la traza real del crash. Igual que CloseModelDocumentSafely: registrar y no
    // relanzar, para que la excepción que sí importa llegue intacta a InventorJobRunner.
    private void CloseDrawingDocumentSafely(DrawingDocument drawingDocument)
    {
        try
        {
            drawingDocument.Close(true);
        }
        catch (Exception ex)
        {
            _log($"[PartDrawingBuilder] No se pudo cerrar el documento de plano: {ex.Message}");
        }
    }

    // Cerrar el documento de la pieza tras usarlo — si no, cada pieza generada deja su .ipt/.iam
    // abierto en la sesión de Inventor, que va acumulando documentos y termina agotando recursos
    // (RPC no disponible a mitad de tubería, visto en ejecución real con >100 piezas, ver
    // CONTEXTO_PROYECTO.md §5). Las vistas ya creadas no necesitan el documento origen abierto.
    private void CloseModelDocumentSafely(Document modelDocument)
    {
        try
        {
            modelDocument.Close(true);
        }
        catch (Exception ex)
        {
            _log($"[PartDrawingBuilder] No se pudo cerrar el documento de origen: {ex.Message}");
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Tabla de información de la pieza — BANDA HORIZONTAL en la parte inferior izquierda
    //  (petición 2026-07-10: "más columnas y menos filas"): una columna por dato (cabecera +
    //  una única fila de valores), pegada al borde inferior. Se integra PRIMERO y las
    //  vistas/cotas usan el espacio restante: los layouts levantan la base de sus celdas por
    //  encima del TECHO de la banda, y la tabla entra como obstáculo del
    //  optimizador/QA/rescate y del buscador de huecos de detalle para que ninguna cota,
    //  ángulo ni vista de detalle ocupe su espacio.
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Crea (o recrea) la tabla con la información de la pieza como BANDA HORIZONTAL (una
    /// columna por dato, una sola fila de valores) pegada a la parte inferior izquierda, y
    /// devuelve su TECHO real para que el layout de vistas levante sus celdas por encima. La
    /// DECISIÓN (columnas, anchos escalados, valores truncados) vive en Core —
    /// <see cref="PartInfoTablePlanner"/>, con tests (Fase C.2) —; aquí solo se mide la franja
    /// disponible, se crea la CustomTable y se coloca. Si falla, se registra y se sigue sin
    /// tabla — no tumba el plano.
    /// </summary>
    private double? RecreatePartInfoTable(Sheet sheet, InventorComponentInfo part)
    {
        try { _context.PartInfoTable?.Delete(); } catch { }
        _context.PartInfoTable = null;

        // 🪧 Orden del usuario (99ª): con el flag apagado la banda NO se coloca — null es el
        // camino «sin tabla» que los llamadores ya manejan (mismo que un fallo de creación).
        if (!DrawingLayoutHelpers.EnablePartInfoTable) return null;

        try
        {
            var border   = sheet.Border.RangeBox;
            var geometry = _inventorApp.TransientGeometry;
            var tableLeft = border.MinPoint.X + DrawingLayoutHelpers.OuterMarginCm;

            // Franjas disponibles: la banda intenta caber ENTERA a la izquierda del cajetín
            // (encogiendo columnas hasta el mínimo legible); nunca sale del borde derecho.
            var fullWidth   = border.MaxPoint.X - DrawingLayoutHelpers.OuterMarginCm - tableLeft;
            var besideWidth = fullWidth;
            try { besideWidth = Math.Min(fullWidth, sheet.TitleBlock.RangeBox.MinPoint.X - DrawingLayoutHelpers.GapCm - tableLeft); }
            catch { /* plantilla sin cajetín legible: toda la franja */ }

            var plan = PartInfoTablePlanner.Plan(part, besideWidth, fullWidth);
            if (plan == null) return null;

            // Base: borde inferior útil; el cajetín solo manda si aún invade la franja de la
            // banda (columnas ya al mínimo y sin sitio a su izquierda).
            var safeBottom = border.MinPoint.Y + DrawingLayoutHelpers.OuterMarginCm;
            try
            {
                var titleBlock = sheet.TitleBlock.RangeBox;
                if (titleBlock.MinPoint.X < tableLeft + plan.TotalWidthCm + DrawingLayoutHelpers.GapCm)
                    safeBottom = titleBlock.MaxPoint.Y + DrawingLayoutHelpers.GapCm;
            }
            catch { /* plantilla sin cajetín legible: borde inferior */ }

            var placement = geometry.CreatePoint2d(tableLeft, safeBottom);

            var columnTitles = plan.Headers.ToArray();
            var table = sheet.CustomTables.Add(
                plan.Title, placement, columnTitles.Length, 1, ref columnTitles);
            try { table.ShowTitle = true; } catch { }

            // Tamaños de texto propios (constantes del planner): sin esto la tabla hereda el
            // estilo activo del documento, que crece con la hoja al escalar (tabla de 22 cm en A0).
            try { table.TitleTextStyle.FontSize        = PartInfoTablePlanner.TitleTextCm; } catch { }
            try { table.ColumnHeaderTextStyle.FontSize = PartInfoTablePlanner.HeaderTextCm; } catch { }
            try { table.DataTextStyle.FontSize         = PartInfoTablePlanner.DataTextCm; } catch { }

            var valuesRow = table.Rows[1];
            for (var i = 0; i < plan.Columns; i++)
            {
                table.Columns[i + 1].Width = plan.WidthsCm[i];
                valuesRow[i + 1].Value = plan.Values[i];
            }

            _context.PartInfoTable = table;

            // Corrección de colocación inicial (la definitiva se repite al FINAL del plano, con
            // la geometría ya actualizada — ver CorrectPartInfoTablePlacement).
            CorrectPartInfoTablePlacement(sheet, logIfStillOut: false);
            var rect = table.RangeBox;
            _log($"[PartDrawingBuilder] Banda de información de pieza colocada en la parte inferior " +
                 $"({plan.Columns} columnas, {rect.MaxPoint.X - rect.MinPoint.X:F1}×{rect.MaxPoint.Y - rect.MinPoint.Y:F1} cm" +
                 $"{(plan.ColumnScale < 1.0 ? $", columnas al {plan.ColumnScale:P0}" : "")}).");
            return rect.MaxPoint.Y;
        }
        catch (Exception ex)
        {
            _log($"[PartDrawingBuilder] No se pudo crear la tabla de información de pieza: {ex.Message} — se sigue sin tabla.");
            _context.PartInfoTable = null;
            return null;
        }
    }

    /// <summary>
    /// Recolocación ABSOLUTA de la tabla (borde izquierdo al límite útil, base sobre el borde
    /// inferior — o encima del cajetín si este invade su franja horizontal), en hasta 3 pasadas
    /// con lectura fresca de RangeBox. Se llama al CREARLA y —
    /// crucial — como RE-ENCAJE FINAL tras el optimizador: antes del <c>sheet.Update()</c> que
    /// hace el QA, el RangeBox de una CustomTable recién creada puede no reflejar su geometría
    /// renderizada real, y la tabla acababa sobre el cajetín aunque la corrección inicial
    /// "cuadrara" (P010, corridas _112122/_112903: colocación sin diagnóstico pero QA marcando
    /// tabla-colocacion).
    /// </summary>
    private void CorrectPartInfoTablePlacement(Sheet sheet, bool logIfStillOut)
    {
        if (_context.PartInfoTable == null) return;

        try
        {
            var border   = sheet.Border.RangeBox;
            var geometry = _inventorApp.TransientGeometry;

            var leftLimit = border.MinPoint.X + DrawingLayoutHelpers.OuterMarginCm;
            var topLimit  = border.MaxPoint.Y - DrawingLayoutHelpers.OuterMarginCm;

            // Base: borde inferior útil; el cajetín (abajo a la derecha) solo manda si invade
            // la franja horizontal de la tabla — mismo criterio que al crearla.
            var safeBottom = border.MinPoint.Y + DrawingLayoutHelpers.OuterMarginCm;
            var safeBottomSource = "borde inferior";
            try
            {
                var boxNow     = _context.PartInfoTable.RangeBox;
                var widthNow   = boxNow.MaxPoint.X - boxNow.MinPoint.X;
                var titleBlock = sheet.TitleBlock.RangeBox;
                if (titleBlock.MinPoint.X < leftLimit + widthNow + DrawingLayoutHelpers.GapCm)
                {
                    safeBottom = titleBlock.MaxPoint.Y + DrawingLayoutHelpers.GapCm;
                    safeBottomSource = "cajetín (invade la franja izquierda)";
                }
            }
            catch { /* plantilla sin cajetín legible: borde inferior */ }

            for (var pass = 0; pass < 3; pass++)
            {
                var boxNow = _context.PartInfoTable.RangeBox;
                var shiftX = leftLimit - boxNow.MinPoint.X;
                var shiftY = safeBottom - boxNow.MinPoint.Y;
                if (boxNow.MaxPoint.Y + shiftY > topLimit)
                    shiftY = topLimit - boxNow.MaxPoint.Y; // no cabe: prioriza no salir por arriba

                if (Math.Abs(shiftX) < 0.02 && Math.Abs(shiftY) < 0.02) break;

                var pos = _context.PartInfoTable.Position;
                _context.PartInfoTable.Position = geometry.CreatePoint2d(pos.X + shiftX, pos.Y + shiftY);
            }

            if (logIfStillOut)
            {
                var rect = _context.PartInfoTable.RangeBox;
                if (rect.MinPoint.Y < safeBottom - 0.1 || rect.MinPoint.X < leftLimit - 0.1)
                    _log($"[PartDrawingBuilder] Aviso: tabla fuera de sitio pese al re-encaje — rect X {rect.MinPoint.X:F1}–{rect.MaxPoint.X:F1}, " +
                         $"Y {rect.MinPoint.Y:F1}–{rect.MaxPoint.Y:F1}, base esperada {safeBottom:F1} ({safeBottomSource}).");
            }
        }
        catch (Exception ex)
        {
            _log($"[PartDrawingBuilder] No se pudo recolocar la tabla de información: {ex.Message}");
        }
    }

    // Holguras del reajuste final sobre la tabla (cm): la geometría debe quedar al menos a
    // FinalTableClearanceCm de la tabla, y las salidas del texto añaden FinalTableExitSlackCm
    // para que la caja no quede al filo tras el re-render.
    private const double FinalTableClearanceCm = 0.10;
    private const double FinalTableExitSlackCm = 0.15;

    /// <summary>
    /// Comprobación FINAL de la tabla de información (petición 2026-07-10): con el plano
    /// terminado (optimizador + rescates + re-encaje definitivo de la tabla, que pudo moverla
    /// DESPUÉS de los rescates del bucle), se revisa si ALGO queda sobre ella — textos de cota,
    /// LÍNEAS de cota/auxiliares/leaders/arcos (la misma geometría real de
    /// <see cref="DimensionShape"/> que usan optimizador y QA — cotas, radios, diámetros,
    /// ángulos y medidas) o vistas de DETALLE — y se reajusta: los detalles se recolocan en un
    /// hueco libre y los textos salen por la salida más corta cuya caja Y geometría redibujada
    /// queden limpias, siempre dentro del borde útil. Hasta 3 pasadas con re-render entre ellas
    /// (patrón del rescate iterado de la 29ª); lo que no tenga salida limpia queda avisado en
    /// el log y lo puntúa <see cref="ApplyPartInfoTableChecks"/>.
    /// </summary>
    private void ResolveFinalTableOverlaps(Sheet sheet, List<GeneralDimension>? dims)
    {
        if (_context.PartInfoTable == null) return;

        try
        {
            var usable = InventorSheet.UsableRect(sheet);
            var left   = usable.MinX;
            var right  = usable.MaxX;
            var bottom = usable.MinY;
            var top    = usable.MaxY;

            var adjustedTotal = 0;
            for (var pass = 0; pass < 3; pass++)
            {
                try { SheetUpdateMeter.Update(sheet); } catch { }

                var veto = InventorSheet.Box(_context.PartInfoTable.RangeBox);

                var adjusted = MoveDetailViewsOffTable(sheet, veto);
                if (dims != null)
                    adjusted += MoveDimensionsOffTable(dims, veto, left, right, bottom, top);

                adjustedTotal += adjusted;
                if (adjusted == 0) break;
            }

            if (adjustedTotal > 0)
                _log($"[PartDrawingBuilder] Reajuste final sobre la tabla: {adjustedTotal} elemento(s) " +
                     "(textos/líneas de cota o detalles) apartados de la tabla de información.");
        }
        catch (Exception ex)
        {
            _log($"[PartDrawingBuilder] No se pudo completar el reajuste final sobre la tabla: {ex.Message}");
        }
    }

    /// <summary>Vistas de detalle cuya caja real pisa la tabla → se recolocan en un hueco libre
    /// (mismo buscador que en su creación: evita vistas, tabla y cajetín). Sus cotas migradas
    /// acompañan a la vista; la pasada siguiente del reajuste las revisa igualmente.</summary>
    private int MoveDetailViewsOffTable(Sheet sheet, LayoutBox veto)
    {
        var moved = 0;
        foreach (var detail in _context.DetailViews)
        {
            try
            {
                var box = InventorViews.Box(detail);
                if (!Overlaps(box, veto)) continue;

                var half = Math.Max(detail.Width, detail.Height) / 2.0 + 1.0;
                if (_pipeline.FindFreeSpotForDetailView(sheet, half) is Point2d spot)
                {
                    detail.Position = spot;
                    moved++;
                    _log($"[PartDrawingBuilder] Vista de detalle '{InventorViews.Name(detail)}' pisaba la tabla de información — recolocada en un hueco libre (reajuste final).");
                }
                else
                {
                    _log($"[PartDrawingBuilder] Vista de detalle '{InventorViews.Name(detail)}' pisa la tabla y no hay hueco libre donde apartarla.");
                }
            }
            catch { }
        }
        return moved;
    }

    /// <summary>Cotas cuyo TEXTO pisa la tabla o cuya geometría DIBUJADA (línea de cota,
    /// auxiliares, leader, arco) la cruza → el texto sale por la salida más corta (más allá de
    /// cada lado de la tabla) cuya caja quede dentro del borde, fuera de la tabla, y cuya
    /// geometría redibujada (la <see cref="DimensionShape"/> desplazada) ya no la cruce. Una
    /// escritura nativa por cota reajustada; sin salida limpia, la cota se queda y se avisa.</summary>
    private int MoveDimensionsOffTable(
        List<GeneralDimension> dims, LayoutBox veto, double left, double right, double bottom, double top)
    {
        var adjusted = 0;
        var lineVeto = veto.Inflate(FinalTableClearanceCm);

        foreach (var dim in dims)
        {
            try
            {
                var box = InventorSheet.Box(dim.Text.RangeBox);
                if (dim is AngularGeneralDimension)
                    box = box.Inflate(DrawingLayoutHelpers.AngularDimensionExtraMarginCm + DrawingLayoutHelpers.DimensionTextSafetyMarginCm);

                var shape = DrawingLayoutHelpers.TryGetDimensionShape(dim);

                var textOnTable = Overlaps(box, veto);
                var lineOnTable = shape != null && CrossesBox(shape.SegmentsAt(0, 0), lineVeto);
                if (!textOnTable && !lineOnTable) continue;

                var exits = new (double Dx, double Dy)[]
                {
                    (veto.MinX - box.MaxX - FinalTableExitSlackCm, 0),
                    (veto.MaxX - box.MinX + FinalTableExitSlackCm, 0),
                    (0, veto.MaxY - box.MinY + FinalTableExitSlackCm),
                    (0, veto.MinY - box.MaxY - FinalTableExitSlackCm),
                };

                var resolved = false;
                foreach (var exit in exits.OrderBy(e => Math.Abs(e.Dx) + Math.Abs(e.Dy)))
                {
                    var movedBox = box.Translate(exit.Dx, exit.Dy);
                    if (movedBox.MinX < left || movedBox.MaxX > right ||
                        movedBox.MinY < bottom || movedBox.MaxY > top)
                        continue;
                    if (Overlaps(movedBox, veto)) continue;
                    if (shape != null && CrossesBox(shape.SegmentsAt(exit.Dx, exit.Dy), lineVeto)) continue;

                    var origin = dim.Text.Origin;
                    dim.Text.Origin = _inventorApp.TransientGeometry.CreatePoint2d(origin.X + exit.Dx, origin.Y + exit.Dy);
                    adjusted++;
                    resolved = true;
                    break;
                }

                if (!resolved)
                {
                    // Sin salida que limpie TODO (típico: una línea auxiliar que nace al otro
                    // lado de la tabla cruza para cualquier posición del texto): se deja donde
                    // está y el QA lo puntuará — mejor visible que empeorar otra zona.
                    string label;
                    try { label = dim.Text.Text; } catch { label = "(cota)"; }
                    _log($"[PartDrawingBuilder] '{label}' pisa o cruza la tabla y ninguna salida la limpia del todo — se conserva y lo refleja el QA.");
                }
            }
            catch { }
        }

        return adjusted;
    }

    private static bool Overlaps(in LayoutBox a, in LayoutBox b) =>
        a.MinX < b.MaxX && a.MaxX > b.MinX && a.MinY < b.MaxY && a.MaxY > b.MinY;

    private static bool CrossesBox(IReadOnlyList<LayoutSegment> segments, LayoutBox box)
    {
        foreach (var segment in segments)
        {
            if (SheetGeometry.SegmentIntersectsBox(segment, box))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Chequeos de QA de la tabla de información sobre el estado FINAL del plano (tras el
    /// optimizador): (a) `tabla-colocacion` — la tabla debe quedar entera dentro del borde útil
    /// y por encima del cajetín; (b) `solape-tabla` — ninguna cota o ángulo debe pisarla con su
    /// texto. El llamador debe re-puntuar después (DrawingQualityAnalyzer.Rescore).
    /// </summary>
    private void ApplyPartInfoTableChecks(QualityReport report, Sheet sheet, List<GeneralDimension>? dims)
    {
        if (_context.PartInfoTable == null) return;

        try
        {
            var rect   = _context.PartInfoTable.RangeBox;
            var usable = InventorSheet.UsableRect(sheet);
            var left   = usable.MinX;
            var right  = usable.MaxX;
            var bottom = usable.MinY;
            var top    = usable.MaxY;
            const double tol = 0.05;

            if (rect.MinPoint.X < left - tol || rect.MaxPoint.X > right + tol ||
                rect.MinPoint.Y < bottom - tol || rect.MaxPoint.Y > top + tol)
            {
                report.AddError("tabla-colocacion",
                    "La tabla de información sobresale del borde útil de la hoja.");
            }
            else
            {
                try
                {
                    // Solape 2D REAL con el cajetín: con la tabla en la esquina inferior
                    // izquierda, quedar por debajo del techo del cajetín (que vive a la
                    // derecha) ya no es pisarlo.
                    var titleBlock = sheet.TitleBlock.RangeBox;
                    var overlapsTitleBlock =
                        rect.MinPoint.X < titleBlock.MaxPoint.X - tol && rect.MaxPoint.X > titleBlock.MinPoint.X + tol &&
                        rect.MinPoint.Y < titleBlock.MaxPoint.Y - tol && rect.MaxPoint.Y > titleBlock.MinPoint.Y + tol;
                    if (overlapsTitleBlock)
                        report.AddError("tabla-colocacion", "La tabla de información pisa el cajetín.");
                }
                catch { /* plantilla sin cajetín: solo aplica el chequeo de bordes */ }
            }

            if (dims == null) return;

            foreach (var dim in dims)
            {
                try
                {
                    var text = dim.Text.RangeBox;
                    var overlaps = text.MinPoint.X < rect.MaxPoint.X && text.MaxPoint.X > rect.MinPoint.X &&
                                   text.MinPoint.Y < rect.MaxPoint.Y && text.MaxPoint.Y > rect.MinPoint.Y;
                    if (!overlaps) continue;

                    string label;
                    try { label = dim.Text.Text; }
                    catch { label = "(cota)"; }
                    report.AddWarning("solape-tabla",
                        $"El texto de '{label}' pisa la tabla de información de la pieza.");
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            _log($"[PartDrawingBuilder] No se pudieron aplicar los chequeos de tabla al informe: {ex.Message}");
        }
    }

    /// <summary>La tabla como obstáculo del optimizador/QA: caja completa sin segmentos —
    /// cualquier cota que la pise paga coste de invasión, igual que con una vista.</summary>
    private ViewObstacles? TryGetPartInfoTableObstacle()
    {
        try
        {
            if (_context.PartInfoTable == null) return null;
            // Obstáculo SÓLIDO (petición 2026-07-14): ni el texto NI las líneas de ninguna
            // cota pueden atravesar la tabla de información.
            // Bisección 54ª (corrida 20260720_113936, tabla NO-sólida a solas): P011 RECUPERA
            // su 100 (la solidez le costaba −2); P015 98 y P010 82 no cambian. La tabla sólida
            // es una decisión deliberada del usuario (2026-07-14) — mantener true y asumir la
            // −2 de P011, o decidir en el gate; el vigente sigue true.
            return new ViewObstacles(
                InventorSheet.Box(_context.PartInfoTable.RangeBox),
                Array.Empty<LayoutSegment>(),
                BlocksDimensionLines: true);
        }
        catch
        {
            return null;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Vistas de DETALLE — la creación y migración viven en PartDimensionPipeline (35ª tanda);
    //  aquí queda su ciclo de vida entre vueltas de la escalada (borrado de huérfanas) y su
    //  papel de obstáculo para el optimizador/QA.
    // ─────────────────────────────────────────────────────────────────────────

    private void DeleteStaleDetailViews(Sheet sheet)
    {
        foreach (var detail in _context.DetailViews)
        {
            try { detail.Delete(); }
            catch (Exception ex) { _log($"[PartDrawingBuilder] No se pudo borrar la vista de detalle de la vuelta anterior: {ex.Message}"); }
        }
        _context.DetailViews.Clear();

        // Red de seguridad: TODA vista de detalle de un plano de pieza la crea este builder —
        // cualquier superviviente en la hoja es huérfana de una vuelta anterior de la escalada
        // (visto en P010, corrida _112122: un 'DETALLE' a 0,85:1 de la vuelta A2 seguía pintado
        // sobre la vista final en A0, con su etiqueta en medio del plano).
        var stale = new List<DrawingView>();
        try
        {
            foreach (DrawingView v in sheet.DrawingViews)
            {
                try { if (v.ViewType == DrawingViewTypeEnum.kDetailDrawingViewType) stale.Add(v); } catch { }
            }
        }
        catch { }

        foreach (var v in stale)
        {
            try
            {
                v.Delete();
                _log("[PartDrawingBuilder] Vista de detalle huérfana de una vuelta anterior eliminada.");
            }
            catch (Exception ex)
            {
                _log($"[PartDrawingBuilder] No se pudo eliminar una vista de detalle huérfana: {ex.Message}");
            }
        }
    }

    /// <summary>Obstáculos que el optimizador/QA deben respetar además de las vistas del layout:
    /// la tabla de información y las vistas de detalle creadas durante la generación de cotas.
    /// La tabla se RE-ENCAJA aquí (con la geometría ya comprometida por el update del bucle de
    /// escalada) ANTES de leer su caja: así el optimizador esquiva la posición FINAL de la
    /// tabla, no una que el re-encaje posterior fuera a mover — el solape-tabla de R10/R2 en
    /// P010 (corrida _122824) venía de esa divergencia.</summary>
    private IReadOnlyList<ViewObstacles> GetExtraObstacles(Sheet sheet)
    {
        var extras = new List<ViewObstacles>();

        // Envuelve una llamada a NUESTRA propia lógica: un fallo aquí no es una sonda COM
        // esperada sino un posible bug del re-encaje de tabla — se registra en vez de tragarse
        // en silencio (revisión #2: no ocultar bugs nuevos).
        try { CorrectPartInfoTablePlacement(sheet, logIfStillOut: false); }
        catch (Exception ex) { _log($"[PartDrawingBuilder] Re-encaje de tabla (obstáculos) falló: {ex.Message}"); }

        if (TryGetPartInfoTableObstacle() is ViewObstacles tableObstacle)
            extras.Add(tableObstacle);

        foreach (var detail in _context.DetailViews)
        {
            try
            {
                if (DrawingLayoutHelpers.ReadViewObstacles(detail) is ViewObstacles obstacles)
                    extras.Add(obstacles);
            }
            catch { }
        }

        return extras;
    }
}
