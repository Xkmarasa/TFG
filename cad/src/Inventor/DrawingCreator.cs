using System.Runtime.InteropServices;
using Inventor;
using InventorDrawingAutomation.Core.DocumentationGrammar;
using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Interfaces;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Semantics;

namespace InventorDrawingAutomation.Inventor;

public class DrawingCreator : IDrawingCreator
{
    private const int MaxCurvesScannedPerView = 4000;

    // El plano de conjunto es A0 FIJO (1189×841 mm): con el tamaño de anotación de plantilla
    // (~2,5 mm) los globos y la tabla de subestructuras quedan diminutos e ilegibles. Estos
    // tamaños (cm, unidades API) los hacen visibles a la escala de una A0.
    private const double OverviewBalloonTextCm   = 1.4;  // 14 mm — número del globo
    private const double OverviewBalloonDiamCm   = 2.6;  // círculo que rodea el número
    private const double OverviewNoteTextCm      = 1.0;  // 10 mm — leyenda y globos de fallback
    private const double OverviewTableTitleCm    = 1.1;  // 11 mm — título de la tabla
    private const double OverviewTableHeaderCm   = 0.9;  // 9 mm  — cabecera de columnas
    private const double OverviewTableDataCm     = 0.8;  // 8 mm  — datos
    private const double OverviewTableWidthScale = 1.9;  // ensancha columnas para el texto grande
    private const double BalloonSpacingCm        = 3.0;  // separación mínima entre globos grandes
    private const double BalloonViewMarginCm     = 2.5;  // separación del globo respecto al borde de la vista

    private readonly Application _inventorApp;
    private readonly Action<string> _log;

    public DrawingCreator(Application inventorApp, Action<string>? log = null)
    {
        _inventorApp = inventorApp;
        _log = log ?? (_ => { });
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Plano de conjunto: isométricas + globos + listado de piezas (sin cotas)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Plano de conjunto del .iam raíz: globos a las SUBESTRUCTURAS + su listado. Sin
    /// leyenda de jerarquía documental (petición del usuario 2026-07-09: solo la tabla de
    /// subconjuntos y las vistas con sus globos — la tabla ya lista los subconjuntos). Cada
    /// subestructura se marca en TODAS las vistas donde se ve (petición 2026-07-08).</summary>
    public void CreateAssemblyOverviewDrawing(DrawingJob job)
        => CreateBalloonedAssemblyDrawing(job, "LISTADO DE SUBCONJUNTOS", distributeBalloons: false);

    /// <summary>Plano de despiece de una estructura: globos a sus COMPONENTES + su listado. Mismo
    /// mecanismo que el plano de conjunto, un nivel más abajo (petición del usuario 2026-07-08:
    /// que los .iam formados por .ipt también tengan un plano de globos con la tabla de sus
    /// componentes). Los globos se REPARTEN equitativamente entre las vistas: un solo globo por
    /// componente, en una vista donde de verdad se ve (petición 2026-07-09).</summary>
    public void CreateStructureOverviewDrawing(DrawingJob job)
        => CreateBalloonedAssemblyDrawing(job, "LISTADO DE COMPONENTES", distributeBalloons: true);

    private void CreateBalloonedAssemblyDrawing(DrawingJob job, string tableTitle, bool distributeBalloons)
    {
        if (!System.IO.File.Exists(job.Component.FullPath))
            throw new FileNotFoundException("No existe el archivo del ensamblaje.", job.Component.FullPath);

        _log("[DrawingCreator] Abriendo ensamblaje en Inventor...");
        var modelDocument = _inventorApp.Documents.Open(job.Component.FullPath, true);

        var occurrenceByPath = new Dictionary<string, ComponentOccurrence>(StringComparer.OrdinalIgnoreCase);
        if (modelDocument is AssemblyDocument assemblyDocument)
        {
            DrawingLayoutHelpers.SuppressUnresolvedReferences(assemblyDocument.ComponentDefinition.Occurrences);
            CollectOccurrences(assemblyDocument.ComponentDefinition.Occurrences, occurrenceByPath);
        }

        var templatePath = DrawingLayoutHelpers.ResolveTemplatePath(_inventorApp, job.TemplatePath);

        _log("[DrawingCreator] Creando documento de plano de conjunto...");
        var drawingDocument = (DrawingDocument)_inventorApp.Documents.Add(
            DocumentTypeEnum.kDrawingDocumentObject, templatePath, true);

        try
        {
            var sheet = drawingDocument.ActiveSheet;
            sheet.Size = DrawingSheetSizeEnum.kA0DrawingSheetSize;

            var border = sheet.Border.RangeBox;

            var parts = job.PartsList ?? new List<InventorComponentInfo>();

            // Explicabilidad (plan_evolucion4 F8 BOM + F2 función, 78ª): vuelca al log la BOM
            // PLANIFICADA (fabricación primero, comerciales al final) y la función deducida de
            // cada componente — hace VIVOS BomPlanner y ComponentFunctionEngine sobre el flujo
            // real. NO cambia el plano (la tabla nativa se sigue creando igual): es información.
            if (parts.Count > 0)
            {
                var bom = BomPlanner.Plan(parts);
                _log($"[DrawingCreator] BOM planificada: {bom.Summary()}.");

                // CONSUMO DE POLÍTICAS (I2): si hay conocimiento cargado (politicas.json), el
                // delineante virtual RECOMIENDA por componente (Global + su función). Aditivo (log):
                // con PolicyConsumptionGate.EnableConsumption=false NO cambia el plano — es la
                // explicabilidad del criterio aprendido, visible en cada corrida. Aplicarlo = corrida.
                if (Core.VirtualDrafter.PolicyConsumptionGate.Policies.Policies.Count > 0)
                {
                    foreach (var part in parts)
                    {
                        var func = ComponentFunctionEngine.Describe(part).Function;
                        var rec = Core.VirtualDrafter.VirtualDrafterEngine.Plan(
                            Core.VirtualDrafter.PolicyConsumptionGate.Policies, part.FileName, func);
                        if (!rec.IsEmpty)
                        {
                            var ov = Core.VirtualDrafter.PolicyConsumption.FromRecommendation(rec);
                            _log($"[DrawingCreator]   [{part.ReferenceNumber:D2}] {part.FileName}: {ov.Summary()}.");
                        }
                    }
                }
                foreach (var part in parts)
                {
                    var fn = ComponentFunctionEngine.Describe(part);
                    // VOCABULARIO SEMÁNTICO (vocabulario.md, 84ª): categoría de ontología por el
                    // lenguaje del delineante (nombre/descripción/part number) + confianza.
                    var tag = SemanticVocabularyEngine.Classify(part);
                    if (fn.Function != ComponentFunction.Unknown || tag.Category != OntologyCategory.Unknown)
                    {
                        // Función + ESTRATEGIA documental de la familia (grammar.md) + etiqueta
                        // semántica (vocabulario.md). Aditivo (log): explica, no cambia el plano.
                        var grammar = DocumentationGrammarEngine.For(fn.Function);
                        _log($"[DrawingCreator]   [{part.ReferenceNumber:D2}] {part.FileName}: función {fn.Function}; " +
                             $"semántica {tag.Summary()} — {grammar.Summary()}.");
                    }
                }

                // PRODUCT GRAPH con aristas GEOMÉTRICAS reales (plan_ev__automatic.md F1,
                // FeatureRecognition.md paso 6, 83ª): el grafo base compone repetición + contacto
                // (ProductGraphEngine, 81ª); ahora el reader traduce los SurfaceBody de cada
                // ocurrencia (coordenadas de ENSAMBLAJE) a Body3D, reconoce sus agujeros y el
                // FeatureGraphBridge deduce las uniones de MONTAJE (taladros coaxiales ENTRE
                // componentes) → aristas Geometric REALES. Es justo lo que la 82ª dejó pendiente:
                // "lógica lista, faltan cuerpos reales". Explicabilidad pura (log): NO cambia el
                // plano; apagable con InventorFeatureReader.Enabled=false.
                if (InventorFeatureReader.Enabled)
                    LogGeometricProductGraph(parts, occurrenceByPath);
            }

            // Anotación dimensionada para A0: globos y tabla grandes y legibles (petición del
            // usuario 2026-07-08: mejorar la visibilidad de los globos que señalan las
            // subestructuras y la tabla con ellas). Debe aplicarse ANTES de crear la tabla/globos,
            // que heredan estos estilos activos.
            ApplyOverviewAnnotationStyles(drawingDocument);

            // Tabla de subestructuras (parts = las estructuras del conjunto): se coloca primero y
            // el layout en L de ComputeIsoGridLayout reparte las vistas ALREDEDOR de ella. Si
            // fallara (p.ej. plantilla sin cajetín), se registra y se sigue sin tabla — no debe
            // tumbar todo el plano de conjunto.
            TableExtent? tableExtent = null;
            if (parts.Count > 0)
            {
                try
                {
                    tableExtent = AddPartsListTable(sheet, _inventorApp.TransientGeometry, parts, border, tableTitle);
                }
                catch (Exception ex)
                {
                    _log($"[DrawingCreator] No se pudo crear la tabla '{tableTitle}': {ex.Message}");
                }
            }

            var cells = ComputeIsoGridLayout(border, tableExtent);

            var isoViews  = new List<DrawingView>();
            var viewCells = new List<(DrawingView View, double HalfCellW, double HalfCellH)>();

            foreach (var cell in cells)
            {
                // Escala POR CELDA: las celdas del layout en L tienen tamaños distintos (izquierda
                // grande, derecha sobre la tabla) — una escala única desperdiciaría la columna
                // grande o desbordaría la pequeña. AdjustScalesToFit hace luego el ajuste fino.
                var isoScale = DrawingLayoutHelpers.ComputeScale(cell.CellW, cell.CellH, job.Component, isoView: true);
                _log($"[DrawingCreator] Creando vista '{cell.Spec.Name}' (celda {cell.CellW:F0}×{cell.CellH:F0} cm, escala {isoScale:F3})...");
                var view = sheet.DrawingViews.AddBaseView(modelDocument, cell.Center, isoScale, cell.Spec.Orientation, cell.Spec.Style);
                view.Name = cell.Spec.Name;
                isoViews.Add(view);
                viewCells.Add((view, cell.CellW / 2.0, cell.CellH / 2.0));
            }

            DrawingLayoutHelpers.AdjustScalesToFit(viewCells, _log);

            EnsurePartsListForBalloons(sheet, isoViews[0], border);

            // Anclaje de notas (p.ej. piezas sin globo): la franja inferior-izquierda reservada
            // por el layout — sitio propio determinista, no cuelga de la posición de una vista.
            var noteAnchor = _inventorApp.TransientGeometry.CreatePoint2d(
                border.MinPoint.X + DrawingLayoutHelpers.OuterMarginCm,
                border.MinPoint.Y + DrawingLayoutHelpers.OuterMarginCm + LegendStripCm / 2.0);

            _log("[DrawingCreator] Colocando globos de referencia...");
            AddReferenceBalloons(sheet, isoViews.ToArray(), parts, occurrenceByPath, noteAnchor, distributeBalloons);

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(job.OutputIdwPath)!);
            drawingDocument.SaveAs(job.OutputIdwPath, true);
            job.OutputIdwPath2 = "";
            _log($"[DrawingCreator] Guardado: {job.OutputIdwPath}");

            // F1e-1/F1e-2 (86ª-sexies): MEDIR ADP/DSO sobre el despiece REALMENTE dibujado —
            // fidelidad del plan (AdpExecutionEvaluator, Core) + predicciones del DSO con lo
            // observado (modo ObservedSelectedOnly). Artefactos .adp-execution.json /
            // .dso-evaluation.json (atómicos). Blindado: un fallo se registra y se continúa.
            try
            {
                if (_lastAdpPlan is { } adp)
                {
                    var drawnSnapshot = SnapshotReader.Read(sheet, includeCurves: false);
                    var adpReport = Core.Documentation.AdpExecutionEvaluator.Evaluate(adp, drawnSnapshot);
                    _log($"[DrawingCreator] ADP medido sobre el plano real: {adpReport.Summary()}");
                    WriteAtomicJson(job.OutputIdwPath + ".adp-execution.json", adpReport);
                    if (_lastDso is { } lastDso)
                        WriteAtomicJson(job.OutputIdwPath + ".dso-evaluation.json", new
                        {
                            Modo = "ObservedSelectedOnly",
                            Seleccionada = lastDso.Best.Name,
                            Predicciones = lastDso.Ranking.Select(r => new
                            {
                                r.Candidate.Name,
                                Total = r.Score.Total,
                                r.Score.CoveragePct,
                                r.Score.Efficiency,
                                r.Score.StrategicSimilarity,
                            }).ToList(),
                            Observado = new
                            {
                                AdpFidelidad = adpReport.ExecutionFidelity,
                                CriticosCubiertos = adpReport.CriticalGoalCoverage,
                                // dso_prediction_error/regret PLENOS exigen calidad observada
                                // POR estrategia (modo EvaluateAllStrategies, corrida dedicada).
                            },
                        });
                }
            }
            catch (Exception ex)
            {
                _log($"[DrawingCreator] Medición ADP/DSO post-dibujo falló: {ex.Message} — se continúa.");
            }
        }
        finally
        {
            drawingDocument.Close(true);
            CloseModelDocumentSafely(modelDocument);
            DrawingLayoutHelpers.ReleaseInventorComPressure(_inventorApp, _log);
        }
    }

    /// <summary>
    /// Dimensiona los estilos de anotación del plano de conjunto (A0 fijo) para que los globos de
    /// las subestructuras y la tabla se lean a esa escala — con el tamaño de plantilla (~2,5 mm)
    /// quedaban diminutos. Se aplica sobre los estilos ACTIVOS del documento antes de crear la
    /// tabla y los globos, que los heredan. Solo estilo — no crea ni coloca nada.
    /// </summary>
    private void ApplyOverviewAnnotationStyles(DrawingDocument drawingDocument)
    {
        try
        {
            var defaults = drawingDocument.StylesManager.ActiveStandardStyle.ActiveObjectDefaults;

            // Globos: número grande rodeado de su círculo, con leader visible.
            try
            {
                var balloonStyle = defaults.BalloonStyle;
                try { balloonStyle.TextStyle.FontSize = OverviewBalloonTextCm; } catch { }
                try { balloonStyle.ScaleToTextHeight = true; } catch { }
                try { balloonStyle.BalloonDiameter = OverviewBalloonDiamCm; } catch { }
            }
            catch (Exception ex)
            {
                _log($"[DrawingCreator] No se pudo ajustar el estilo de globo: {ex.Message}");
            }

            // Notas generales: la leyenda de jerarquía y los globos de fallback (número sin arista
            // propia visible, colocados con GeneralNotes.AddFitted).
            try { defaults.GeneralNoteStyle.FontSize = OverviewNoteTextCm; }
            catch (Exception ex) { _log($"[DrawingCreator] No se pudo ajustar el estilo de nota: {ex.Message}"); }
        }
        catch (Exception ex)
        {
            _log($"[DrawingCreator] No se pudieron ajustar los estilos de anotación del conjunto: {ex.Message}");
        }
    }

    // Cerrar el ensamblaje principal tras usarlo — si no, queda abierto en la sesión de Inventor
    // mientras se generan a continuación los cientos de planos de estructuras/piezas (mismo
    // problema que en PartDrawingBuilder/StructureDrawingBuilder, ver CONTEXTO_PROYECTO.md §5).
    private void CloseModelDocumentSafely(Document modelDocument)
    {
        try
        {
            modelDocument.Close(true);
        }
        catch (Exception ex)
        {
            _log($"[DrawingCreator] No se pudo cerrar el documento de origen: {ex.Message}");
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Plano de pieza individual: delega en PartDrawingBuilder
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>F1a (86ª-ter): ejecutar la estrategia documental GANADORA del DSO sobre los
    /// planos de pieza del conjunto. REVERT: false → el DSO vuelve a ser solo log.</summary>
    internal static bool EnableStrategyExecution = true;

    /// <summary>D9 (93ª-quater, nocturna): generar ADEMÁS el CONJUNTO ACOTADO del .iam raíz —
    /// primer llamador real de <see cref="CreateProfessionalAssemblyDrawing"/> (fila A3: escrito,
    /// jamás corrido). Aditivo: un plano más; el overview de globos no cambia. La palanca con más
    /// recorrido medido (delta ×3 en contexto_ausente.md / delta-criterio-nocturna.md).
    /// ⚡ ADOPTADO en la 93ª-sexies, tras arreglar su causa de fondo. Historia: la A/B de la
    /// nocturna (ciclo 9) lo dejó OFF con Score 38 — un conjunto 1:50 apretado en A3 con las
    /// vistas «reducidas» (evidencia: output\20260729_204316). La causa NO era el motor de
    /// acotado sino la ELECCIÓN DE HOJA: el criterio vigente aceptaba cualquier tamaño con tal
    /// de que la escala fuera legible. `DrawingLayoutHelpers.EnableAssemblyOccupancySheet` exige
    /// además OCUPACIÓN (≥1/3 de hoja; extremo bajo de la banda medida al delineante, 46-56 %).
    /// REVERT: false (ni se intenta el plano).</summary>
    public static bool EnableConjuntoAcotado = true;

    /// <summary>F1e-2 (86ª-sexies), modo EvaluateAllStrategies materializado: "A"/"B"/"C" fuerza
    /// esa variante como ganadora (flag CLI --estrategia) — una corrida POR estrategia, todas
    /// comparables con --metricas. Null = el DSO decide (producción).</summary>
    public static string? ForcedStrategy;

    // Política ejecutable derivada del último despiece planificado (ADP→DSO→mapper): las piezas
    // se generan DESPUÉS de su despiece, así que al llegar aquí ya está decidida. Null = sin
    // estrategia aún (piezas antes del primer despiece) → el perfil manda, como siempre.
    private Core.Optimization.DocumentationExecutionPolicy? _executionPolicy;

    // F1e-1/F1e-2 (86ª-sexies): el plan ADP y el DSO del despiece EN CURSO se retienen para
    // medirlos contra la hoja realmente dibujada justo tras el SaveAs (ids estables = ruta idw).
    private Core.Documentation.AssemblyDocumentPlan? _lastAdpPlan;
    private Core.Optimization.OptimizationResult? _lastDso;

    public void CreatePartDrawing(DrawingJob job)
    {
        // Perfil decidido AQUÍ, donde se conoce el tipo de documento, e inyectado (46ª tanda,
        // punto 15). La chapa se detecta dentro de PartDrawingBuilder y hoy comparte el perfil
        // de fabricación (el selector ya mapea SheetMetal → Manufacturing para cuando se separe).
        // Drawing Purpose Analyzer (73ª; corregido 93ª): un .ipt solo es COMERCIAL si el
        // clasificador dice que es pieza comprada — la fabricada va a Manufacturing.
        var kind = DrawingPurposeAnalyzer.Resolve(
            job.Component.FullPath, job.Component.Type, PlaneDocumentKind.Part);
        var profile = PlaneProfileSelector.Select(kind);
        var builder = new PartDrawingBuilder(_inventorApp, _log, profile);
        if (EnableStrategyExecution && _executionPolicy is { OverridesDetails: true })
            builder.ExecutionPolicy = _executionPolicy;
        builder.Build(job);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Plano de estructura: delega en StructureDrawingBuilder
    // ─────────────────────────────────────────────────────────────────────────

    public void CreateStructureDimensionedDrawing(DrawingJob job)
    {
        // Drawing Purpose Analyzer (73ª): con él activo, un .iam se trata como MONTAJE.
        var kind = DrawingPurposeAnalyzer.Resolve(
            job.Component.FullPath, job.Component.Type, PlaneDocumentKind.Structure);
        var profile = PlaneProfileSelector.Select(kind);
        new StructureDrawingBuilder(_inventorApp, _log, profile).Build(job);
    }

    /// <summary>
    /// Plano de CONJUNTO PROFESIONAL (plan v4): el .iam raíz acotado con la intención del
    /// delineador — cotas de posición entre sus componentes de primer nivel (mismo motor que
    /// las estructuras) bajo el perfil <see cref="ProfessionalAssemblyProfile"/>: prioriza
    /// Structure/Assembly/Inspection, oculta referencias y fabricación de detalle, y genera la
    /// sección A-A en la celda de la Trasera. Los globos/lista de piezas del conjunto siguen en
    /// <c>CreateOverviewDrawing</c> (unificarlos bajo este perfil es el residual de la Fase 2).
    /// </summary>
    public void CreateProfessionalAssemblyDrawing(DrawingJob job)
    {
        // Drawing Purpose Analyzer (73ª): un .iam se trata como MONTAJE (igual que las estructuras).
        var kind = DrawingPurposeAnalyzer.Resolve(
            job.Component.FullPath, job.Component.Type, PlaneDocumentKind.Assembly);
        var profile = PlaneProfileSelector.Select(kind);

        // D9 (93ª-sexies): SOLO este plano exige ocupación al elegir hoja — medido: ayuda al
        // conjunto acotado (38→45) y estorba a las estructuras (E02 97→96). Se restaura pase lo
        // que pase para no contaminar los planos siguientes de la corrida.
        DrawingLayoutHelpers.ConjuntoAcotadoEnCurso = true;
        try { new StructureDrawingBuilder(_inventorApp, _log, profile).Build(job); }
        finally { DrawingLayoutHelpers.ConjuntoAcotadoEnCurso = false; }
    }

    /// <summary>
    /// <c>Sheet.Balloons.Add</c> falla con E_INVALIDARG en todos los casos si la hoja no tiene
    /// ya un <see cref="PartsList"/> nativo — comprobado empíricamente (ver CONTEXTO_PROYECTO.md
    /// §4): idéntica llamada, con y sin un PartsList previo en la hoja, solo funciona con él
    /// presente. Esto es independiente de si se muestra el listado propio (`AddPartsListTable`,
    /// desactivado por ahora): se crea igualmente un PartsList nativo, pero colocado bien fuera
    /// del borde imprimible para que no aparezca en el plano ni al imprimir/exportar a PDF.
    ///
    /// Nivel <c>kPartsOnly</c> explícito (en vez del "Structured" por defecto, que colapsa cada
    /// subensamblaje de primer nivel en una sola fila): así cada una de las piezas únicas de
    /// cualquier nivel de anidamiento tiene su propia fila en el BOM que usa <c>Balloons.Add</c>
    /// para resolver a qué pieza pertenece cada globo, en vez de depender de una inferencia
    /// sobre filas de subensamblaje colapsadas.
    /// </summary>
    private void EnsurePartsListForBalloons(Sheet sheet, DrawingView anchorView, Box2d border)
    {
        try
        {
            var offSheetPoint = _inventorApp.TransientGeometry.CreatePoint2d(
                border.MaxPoint.X + 200.0, border.MaxPoint.Y + 200.0);
            sheet.PartsLists.Add(anchorView, offSheetPoint, PartsListLevelEnum.kPartsOnly);
        }
        catch (Exception ex)
        {
            _log($"[DrawingCreator] No se pudo crear el PartsList nativo (necesario para los globos): {ex.Message}");
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Grid de vistas isométricas (2×2, sin margen de cotas: esta hoja no acota)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Extensión de la tabla de componentes ya colocada: techo y borde izquierdo — lo que
    /// las vistas deben respetar.</summary>
    private readonly record struct TableExtent(double TopY, double LeftX);

    /// <summary>Celda de una vista isométrica: orientación + centro + tamaño PROPIO (el layout en L
    /// da celdas de tamaños distintos a cada columna).</summary>
    private readonly record struct IsoCell(
        DrawingLayoutHelpers.ViewSpec Spec, Point2d Center, double CellW, double CellH);

    // Franja inferior-izquierda reservada para la nota de piezas sin globo — sitio determinista
    // propio, en vez de colgar de la posición de una vista (antes podía acabar pisando la vista
    // inferior). La leyenda jerárquica que también vivía aquí se eliminó (petición del usuario
    // 2026-07-09: el conjunto lleva solo tabla de subconjuntos + vistas con globos).
    private const double LegendStripCm = 7.0;
    // Ancho/alto mínimo para que una columna de vistas isométricas merezca la pena.
    private const double MinIsoCellCm = 12.0;

    /// <summary>
    /// Layout de las 4 isométricas ALREDEDOR de la tabla (en L), no comprimidas encima de ella.
    /// La tabla ocupa solo la esquina inferior derecha, pero el layout anterior encogía la rejilla
    /// 2×2 entera por encima de su techo: con una tabla de 9 filas las vistas quedaban de 12×8 cm
    /// en una A0 de 115×80 y la región inferior-izquierda (~62×43 cm) se desperdiciaba (medido
    /// contra los .idw reales de `_125831`). Ahora:
    ///  · Columna IZQUIERDA (hasta el borde izquierdo de la tabla): 2 vistas apiladas a altura
    ///    completa — las grandes.
    ///  · Columna DERECHA (el ancho de la tabla): 2 vistas apiladas ENCIMA de la tabla.
    ///  · Franja inferior-izquierda (<see cref="LegendStripCm"/>) reservada para notas.
    /// Degradaciones: sin hueco sobre la tabla → las 4 en la columna izquierda (2×2); tabla casi a
    /// todo el ancho → rejilla 2×2 encima de la tabla (comportamiento anterior); sin tabla →
    /// rejilla 2×2 a área completa.
    /// </summary>
    private IsoCell[] ComputeIsoGridLayout(Box2d border, TableExtent? table)
    {
        var geometry = _inventorApp.TransientGeometry;
        var gap    = DrawingLayoutHelpers.GapCm;
        var left   = border.MinPoint.X + DrawingLayoutHelpers.OuterMarginCm;
        var right  = border.MaxPoint.X - DrawingLayoutHelpers.OuterMarginCm;
        var top    = border.MaxPoint.Y - DrawingLayoutHelpers.OuterMarginCm;
        var bottom = border.MinPoint.Y + DrawingLayoutHelpers.OuterMarginCm;
        var floorY = bottom + LegendStripCm; // las vistas no bajan de aquí (franja de notas)

        var specs = new[]
        {
            new DrawingLayoutHelpers.ViewSpec("Isometrica-1", ViewOrientationTypeEnum.kIsoTopRightViewOrientation,    DrawingViewStyleEnum.kShadedDrawingViewStyle, IsIso: true),
            new DrawingLayoutHelpers.ViewSpec("Isometrica-2", ViewOrientationTypeEnum.kIsoTopLeftViewOrientation,     DrawingViewStyleEnum.kShadedDrawingViewStyle, IsIso: true),
            new DrawingLayoutHelpers.ViewSpec("Isometrica-3", ViewOrientationTypeEnum.kIsoBottomRightViewOrientation, DrawingViewStyleEnum.kShadedDrawingViewStyle, IsIso: true),
            new DrawingLayoutHelpers.ViewSpec("Isometrica-4", ViewOrientationTypeEnum.kIsoBottomLeftViewOrientation,  DrawingViewStyleEnum.kShadedDrawingViewStyle, IsIso: true),
        };

        IsoCell Cell(int i, double cx, double cy, double w, double h) =>
            new(specs[i], geometry.CreatePoint2d(cx, cy), w, h);

        if (table is TableExtent t)
        {
            var leftColW  = (t.LeftX - gap) - left;
            var rightColW = right - t.LeftX;
            var rightColH = top - (t.TopY + gap);

            if (leftColW >= MinIsoCellCm && rightColH >= MinIsoCellCm && rightColW >= MinIsoCellCm)
            {
                // Layout en L: izquierda a altura completa, derecha encima de la tabla.
                var leftCellH  = (top - floorY - gap) / 2.0;
                var rightCellH = (rightColH - gap) / 2.0;
                var leftCx  = left + leftColW / 2.0;
                var rightCx = t.LeftX + rightColW / 2.0;
                _log($"[DrawingCreator] Layout en L: izquierda 2 vistas de {leftColW:F0}×{leftCellH:F0} cm, " +
                     $"derecha 2 de {rightColW:F0}×{rightCellH:F0} cm sobre la tabla.");
                return new[]
                {
                    Cell(0, leftCx,  top - leftCellH / 2.0,           leftColW,  leftCellH),
                    Cell(1, rightCx, top - rightCellH / 2.0,          rightColW, rightCellH),
                    Cell(2, leftCx,  floorY + leftCellH / 2.0,        leftColW,  leftCellH),
                    Cell(3, rightCx, t.TopY + gap + rightCellH / 2.0, rightColW, rightCellH),
                };
            }

            if (leftColW >= 2 * MinIsoCellCm + gap)
            {
                // Sin hueco útil sobre la tabla: las 4 vistas en la columna izquierda (2×2 a
                // altura completa).
                var cw = (leftColW - gap) / 2.0;
                var ch = (top - floorY - gap) / 2.0;
                double c0 = left + cw / 2.0, c1 = left + cw + gap + cw / 2.0;
                _log($"[DrawingCreator] Layout 2×2 en columna izquierda (sin hueco útil sobre la tabla): celdas {cw:F0}×{ch:F0} cm.");
                return new[]
                {
                    Cell(0, c0, top - ch / 2.0, cw, ch),
                    Cell(1, c1, top - ch / 2.0, cw, ch),
                    Cell(2, c0, floorY + ch / 2.0, cw, ch),
                    Cell(3, c1, floorY + ch / 2.0, cw, ch),
                };
            }

            // Tabla casi a todo el ancho: rejilla entera encima de su techo (comportamiento
            // anterior — la franja de notas queda junto a la tabla, caso límite aceptado).
            _log("[DrawingCreator] Tabla casi a todo el ancho: rejilla 2×2 encima de la tabla.");
            floorY = Math.Max(floorY, t.TopY + gap);
        }

        var cellW = (right - left - gap) / 2.0;
        var cellH = (top - floorY - gap) / 2.0;
        double col0 = left + cellW / 2.0, col1 = left + cellW + gap + cellW / 2.0;
        return new[]
        {
            Cell(0, col0, top - cellH / 2.0, cellW, cellH),
            Cell(1, col1, top - cellH / 2.0, cellW, cellH),
            Cell(2, col0, floorY + cellH / 2.0, cellW, cellH),
            Cell(3, col1, floorY + cellH / 2.0, cellW, cellH),
        };
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Globos de referencia — cadena de fallback:
    //  1) arista/cara de la pieza visible en alguna isométrica (leader real sobre geometría)
    //  2) centro del bbox de la pieza proyectado sobre la vista (DrawingView.ModelToSheetSpace)
    //  3) si nada de lo anterior cae dentro de ninguna vista: nota junto al plano.
    //  El número mostrado se fuerza siempre a InventorComponentInfo.ReferenceNumber vía
    //  BalloonValueSet.OverrideValue, para que coincida con la columna "Ref." del listado y con
    //  el nombre de fichero del plano individual de la pieza.
    // ─────────────────────────────────────────────────────────────────────────

    private void AddReferenceBalloons(
        Sheet sheet, DrawingView[] isoViews, List<InventorComponentInfo> parts,
        Dictionary<string, ComponentOccurrence> occurrenceByPath, Point2d noteAnchor,
        bool distributeBalloons)
    {
        // Un conjunto de globos ya colocados POR VISTA: la descolisión de cada vista solo mira los
        // de su propia vista (los de otras vistas están en otra región de la hoja), así los globos
        // pueden rodear cada vista sin que la carga de una limite a las demás. La lista de cada
        // vista es también su CARGA real de globos — es lo que usa el reparto equitativo.
        var sheetBorder = TryGetBorder(sheet);
        var placedByView = new Dictionary<string, List<Point2d>>();
        var unplaced = new List<InventorComponentInfo>();

        List<Point2d> PlacedIn(DrawingView view)
        {
            var viewKey = view.Name ?? "";
            if (!placedByView.TryGetValue(viewKey, out var placedHere))
                placedByView[viewKey] = placedHere = new List<Point2d>();
            return placedHere;
        }

        foreach (var part in parts)
        {
            occurrenceByPath.TryGetValue(part.FullPath, out var occurrence);

            // Despiece: UN globo por componente, repartido equitativamente entre las vistas donde
            // se ve (petición 2026-07-09). Conjunto: el componente se marca en TODAS las vistas
            // donde es visible (petición 2026-07-08). En ambos modos, un componente sin geometría
            // propia visible en ninguna vista queda "unplaced".
            var placedAnywhere = distributeBalloons
                ? TryAddDistributedBalloon(sheet, isoViews, part, occurrence, PlacedIn, sheetBorder)
                : AddBalloonToAllVisibleViews(sheet, isoViews, part, occurrence, PlacedIn, sheetBorder);

            if (!placedAnywhere)
                unplaced.Add(part);
        }

        if (unplaced.Count > 0)
        {
            _log($"[DrawingCreator] {unplaced.Count} pieza(s) sin globo en la isométrica (referencia solo por listado): " +
                 string.Join(", ", unplaced.Select(p => $"Ref.{p.ReferenceNumber}")));
            AddUnballoonedNote(sheet, noteAnchor, unplaced);
        }
    }

    private bool AddBalloonToAllVisibleViews(
        Sheet sheet, DrawingView[] isoViews, InventorComponentInfo part, ComponentOccurrence? occurrence,
        Func<DrawingView, List<Point2d>> placedIn, Box2d? sheetBorder)
    {
        var placedAnywhere = false;
        foreach (var view in isoViews)
        {
            if (TryAddBalloonForPart(sheet, view, part, occurrence, placedIn(view), sheetBorder))
                placedAnywhere = true;
        }

        return placedAnywhere;
    }

    /// <summary>
    /// Un solo globo por componente, en la vista donde se ve que MENOS globos lleva hasta ahora
    /// (reparto equitativo, desempate estable por orden de vista). "Se ve" = tiene geometría
    /// PROPIA visible en esa vista (curva cuya ocurrencia pertenece al componente) — si no se ve
    /// en una vista, ahí no se muestra ni globo ni número. Solo si NINGUNA vista muestra curva
    /// propia se recurre a la nota por bbox proyectado (nivel 2 de la cadena de fallback),
    /// también en la vista menos cargada donde el centro caiga dentro.
    /// </summary>
    private bool TryAddDistributedBalloon(
        Sheet sheet, DrawingView[] isoViews, InventorComponentInfo part, ComponentOccurrence? occurrence,
        Func<DrawingView, List<Point2d>> placedIn, Box2d? sheetBorder)
    {
        var memberPaths = GetMemberPaths(part, occurrence);

        // Vistas candidatas con su curva ancla ya resuelta (no se re-escanea al colocar).
        var candidates = new List<(DrawingView View, DrawingCurve Curve)>();
        foreach (var view in isoViews)
        {
            var curve = FindOwnedCurve(view, memberPaths);
            if (curve != null)
                candidates.Add((view, curve));
        }

        foreach (var (view, curve) in candidates.OrderBy(c => placedIn(c.View).Count))
        {
            if (TryAddNativeBalloon(sheet, view, part, occurrence, curve, placedIn(view), sheetBorder))
                return true;
        }

        foreach (var view in isoViews.OrderBy(v => placedIn(v).Count))
        {
            if (TryAddFallbackNote(sheet, view, part, placedIn(view), sheetBorder))
                return true;
        }

        return false;
    }

    private Box2d? TryGetBorder(Sheet sheet)
    {
        try { return sheet.Border.RangeBox; } catch { return null; }
    }

    /// <summary>
    /// Crea el globo con la única combinación de parámetros que Inventor 2027 acepta,
    /// verificada empíricamente contra la API real (ver CONTEXTO_PROYECTO.md §4): el
    /// <c>LeaderPoints</c> debe contener EXCLUSIVAMENTE un único <see cref="GeometryIntent"/>
    /// (ni un segundo punto de posición, ni un <see cref="Point2d"/> suelto) y
    /// <c>VirtualComponent</c> debe ir <c>Type.Missing</c> — pasar la ocurrencia directamente
    /// ahí, o añadir un segundo punto al leader, hace fallar la llamada con E_INVALIDARG o
    /// E_FAIL en cualquier combinación. Inventor infiere solo la fila de BOM a partir de la
    /// geometría intencionada; el número mostrado se fuerza aparte con
    /// <see cref="BalloonValueSet.OverrideValue"/> + <c>Static = true</c>, y la posición del
    /// globo se fija después con <see cref="Balloon.Position"/>.
    /// </summary>
    private bool TryAddBalloonForPart(
        Sheet sheet, DrawingView view, InventorComponentInfo part,
        ComponentOccurrence? occurrence, List<Point2d> placedTextPoints, Box2d? sheetBorder)
    {
        try
        {
            var memberPaths = GetMemberPaths(part, occurrence);
            var anchorCurve = FindOwnedCurve(view, memberPaths);

            return anchorCurve != null
                ? TryAddNativeBalloon(sheet, view, part, occurrence, anchorCurve, placedTextPoints, sheetBorder)
                : TryAddFallbackNote(sheet, view, part, placedTextPoints, sheetBorder);
        }
        catch (Exception ex)
        {
            _log($"[DrawingCreator] No se pudo colocar globo para '{part.FileName}' en '{view.Name}': {ex.Message}");
            return false;
        }
    }

    private bool TryAddNativeBalloon(
        Sheet sheet, DrawingView view, InventorComponentInfo part, ComponentOccurrence? occurrence,
        DrawingCurve anchorCurve, List<Point2d> placedTextPoints, Box2d? sheetBorder)
    {
        try
        {
            GeometryIntent intent;
            try
            {
                intent = sheet.CreateGeometryIntent(anchorCurve, PointIntentEnum.kStartPointIntent);
            }
            catch (Exception ex)
            {
                _log($"[DrawingCreator] CreateGeometryIntent falló para '{part.FileName}' en '{view.Name}': {ex.Message}");
                return false;
            }

            // El punto de anclaje sirve para decidir por qué borde sacar el globo. StartPoint
            // puede venir null en círculos (sin "inicio" definido) — se recurre a MidPoint y luego
            // CenterPoint. Si ninguno resuelve, el globo se crea igual pero no se reposiciona.
            Point2d? anchorPoint = null;
            try { anchorPoint = anchorCurve.StartPoint; } catch { }
            if (anchorPoint == null)
                try { anchorPoint = anchorCurve.MidPoint; } catch { }
            if (anchorPoint == null)
                try { anchorPoint = anchorCurve.CenterPoint; } catch { }

            var leaderPoints = _inventorApp.TransientObjects.CreateObjectCollection();
            leaderPoints.Add(intent);

            Balloon balloon;
            try
            {
                balloon = sheet.Balloons.Add(
                    leaderPoints, Type.Missing, Type.Missing, Type.Missing, Type.Missing, Type.Missing);
            }
            catch (Exception ex)
            {
                _log($"[DrawingCreator] Balloons.Add falló para '{part.FileName}' en '{view.Name}': {ex.Message}");
                return false;
            }

            try
            {
                if (balloon.BalloonValueSets.Count == 0 && occurrence != null)
                    balloon.BalloonValueSets.Add(occurrence);

                if (balloon.BalloonValueSets.Count > 0)
                {
                    var valueSet = balloon.BalloonValueSets[1];
                    valueSet.Static = true;
                    valueSet.OverrideValue = part.ReferenceNumber.ToString();
                }
            }
            catch (Exception ex)
            {
                _log($"[DrawingCreator] No se pudo forzar el número de referencia del globo de '{part.FileName}': {ex.Message}");
            }

            if (anchorPoint != null)
            {
                // La burbuja del globo se lleva FUERA del rectángulo de la vista (por el borde más
                // cercano al ancla); el leader, creado sobre la geometría intencionada, queda
                // apuntando desde el componente hacia el número en el margen — nunca encima de la
                // vista.
                var balloonPos = DrawingLayoutHelpers.ComputeBalloonPointOutsideView(
                    _inventorApp.TransientGeometry, view, anchorPoint.X, anchorPoint.Y,
                    placedTextPoints, BalloonViewMarginCm, BalloonSpacingCm, sheetBorder);

                try { balloon.Position = balloonPos; }
                catch (Exception ex)
                {
                    _log($"[DrawingCreator] No se pudo reposicionar el globo de '{part.FileName}': {ex.Message}");
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            _log($"[DrawingCreator] No se pudo colocar globo para '{part.FileName}' en '{view.Name}': {ex.Message}");
            return false;
        }
    }

    // Sin arista propia visible: Balloons.Add exige un GeometryIntent real, así que no se puede
    // crear un Balloon nativo. Se usa una nota de texto en el punto proyectado del bbox como
    // aproximación visual (nivel 2 de la cadena de fallback, §3.1 del .md).
    private bool TryAddFallbackNote(
        Sheet sheet, DrawingView view, InventorComponentInfo part,
        List<Point2d> placedTextPoints, Box2d? sheetBorder)
    {
        try
        {
            var cx = (part.MinXCm + part.MaxXCm) / 2.0;
            var cy = (part.MinYCm + part.MaxYCm) / 2.0;
            var cz = (part.MinZCm + part.MaxZCm) / 2.0;
            var modelPoint = _inventorApp.TransientGeometry.CreatePoint(cx, cy, cz);

            Point2d sheetPoint;
            try { sheetPoint = view.ModelToSheetSpace(modelPoint); }
            catch { return false; }

            // Si el punto proyectado cae fuera del recuadro de la vista, la pieza no es
            // realmente visible en esta orientación isométrica; probar la siguiente.
            if (sheetPoint.X < view.Left || sheetPoint.X > view.Left + view.Width ||
                sheetPoint.Y > view.Top || sheetPoint.Y < view.Top - view.Height)
                return false;

            // Nota (sin leader nativo) colocada FUERA de la vista, alineada con el punto del
            // componente — visible en el margen, no encima de la geometría.
            var notePos = DrawingLayoutHelpers.ComputeBalloonPointOutsideView(
                _inventorApp.TransientGeometry, view, sheetPoint.X, sheetPoint.Y,
                placedTextPoints, BalloonViewMarginCm, BalloonSpacingCm, sheetBorder);

            sheet.DrawingNotes.GeneralNotes.AddFitted(notePos, part.ReferenceNumber.ToString(), Type.Missing);
            return true;
        }
        catch (Exception ex)
        {
            _log($"[DrawingCreator] No se pudo colocar la nota de referencia de '{part.FileName}' en '{view.Name}': {ex.Message}");
            return false;
        }
    }

    private static DrawingCurve? FindOwnedCurve(DrawingView view, ISet<string> memberPaths)
    {
        // Este bucle escanea hasta MaxCurvesScannedPerView (4000) curvas por llamada, y se llama
        // una vez por pieza/estructura con globo — cada iteración crea proxies COM transitorios
        // (ModelGeometry, ContainingOccurrence, Definition, Document) que nadie más referencia.
        // Sin liberarlos explícitamente se acumulan como RCWs vivos hasta la siguiente recolección
        // de basura, presionando la memoria nativa de Inventor en automatizaciones de volumen.
        var scanned = 0;
        foreach (DrawingCurve curve in view.DrawingCurves)
        {
            if (scanned++ >= MaxCurvesScannedPerView) break;

            ComponentOccurrence? occurrence = null;
            Document? document = null;
            try
            {
                var modelGeometry = curve.ModelGeometry;
                occurrence = TryGetOwningOccurrence(modelGeometry);
                ReleaseComObjectSafely(modelGeometry);
                if (occurrence == null) continue;

                document = occurrence.Definition.Document as Document;
                if (document != null && memberPaths.Contains(document.FullFileName))
                    return curve;
            }
            catch { }
            finally
            {
                ReleaseComObjectSafely(document);
                ReleaseComObjectSafely(occurrence);
            }
        }

        return null;
    }

    /// <summary>Libera un RCW transitorio que ya no hace falta — evita que la sesión de
    /// Inventor acumule referencias COM vivas en bucles de escaneo de gran volumen (miles de
    /// curvas/ocurrencias por ejecución). Ignora fallos: liberar dos veces o un objeto que no es
    /// COM no debe tumbar el escaneo.</summary>
    private static void ReleaseComObjectSafely(object? comObject)
    {
        if (comObject == null) return;
        try
        {
            if (Marshal.IsComObject(comObject))
                Marshal.ReleaseComObject(comObject);
        }
        catch { }
    }

    /// <summary>
    /// Para una pieza suelta, el único miembro es ella misma. Para una <b>estructura</b> (la
    /// ocurrencia es de un <see cref="AssemblyDocument"/>), las aristas visibles en la vista
    /// pertenecen a las piezas hoja anidadas dentro, no al subensamblaje en sí — se devuelve el
    /// conjunto de rutas de todas sus piezas hoja recursivas para que <see cref="FindOwnedCurve"/>
    /// pueda anclar el globo a cualquiera de ellas.
    /// </summary>
    private static ISet<string> GetMemberPaths(InventorComponentInfo part, ComponentOccurrence? occurrence)
    {
        if (occurrence?.Definition.Document is not AssemblyDocument assemblyDocument)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase) { part.FullPath };

        var members = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        CollectLeafPaths(assemblyDocument.ComponentDefinition.Occurrences, members);
        return members;
    }

    // F23-quater (93ª): CUARTO y último recorrido recursivo del árbol (barrida completa tras
    // descubrir que había tres). Mismo tratamiento: pila explícita + conjunto de ensamblajes ya
    // visitados. `members` es un HashSet de rutas, así que revisitar no añade nada: el corte es
    // gratis y además hace lineal lo que era exponencial con repeticiones.
    private static void CollectLeafPaths(ComponentOccurrences occurrences, HashSet<string> members)
    {
        var pending = new Stack<ComponentOccurrences>();
        var visitedAssemblies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        pending.Push(occurrences);

        while (pending.Count > 0)
        {
            var level = pending.Pop();
            IEnumerable<ComponentOccurrence> items;
            try { items = level.Cast<ComponentOccurrence>().ToList(); }
            catch { continue; }

            foreach (var occurrence in items)
            {
                Document? document = null;
                try
                {
                    if (occurrence.Suppressed) continue;

                    document = occurrence.Definition.Document as Document;
                    if (document == null) continue;

                    var fullPath = document.FullFileName;
                    if (string.IsNullOrWhiteSpace(fullPath)) continue;

                    members.Add(fullPath);

                    if (document.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject &&
                        visitedAssemblies.Add(fullPath))
                    {
                        var subAssembly = (AssemblyDocument)document;
                        pending.Push(subAssembly.ComponentDefinition.Occurrences);
                    }
                }
                catch { }
                finally
                {
                    // Solo lo transitorio de este nivel — únicamente los FullFileName (string) se
                    // conservan en members, no los proxies COM. Recorrer una estructura de varias
                    // decenas de piezas crea igual número de proxies Document por cada globo
                    // colocado (GetMemberPaths recorre el árbol completo por pieza/estructura).
                    ReleaseComObjectSafely(document);
                }
            }
        }
    }

    private static ComponentOccurrence? TryGetOwningOccurrence(object modelGeometry)
    {
        try
        {
            return modelGeometry switch
            {
                EdgeProxy edgeProxy => edgeProxy.ContainingOccurrence,
                FaceProxy faceProxy => faceProxy.ContainingOccurrence,
                _ => null,
            };
        }
        catch
        {
            return null;
        }
    }

    // La nota vive en la franja inferior-izquierda reservada por el layout en L (LegendStripCm):
    // sitio propio determinista — antes colgaba de la posición de una vista y con vistas a
    // altura completa habría acabado pisando la vista inferior.
    private void AddUnballoonedNote(Sheet sheet, Point2d anchor, List<InventorComponentInfo> unplaced)
    {
        try
        {
            var text = "Piezas sin globo en la isométrica (ver listado): " +
                       string.Join(", ", unplaced.Select(p => $"Ref.{p.ReferenceNumber}"));
            sheet.DrawingNotes.GeneralNotes.AddFitted(anchor, text, Type.Missing);
        }
        catch (Exception ex)
        {
            _log($"[DrawingCreator] No se pudo añadir la nota de piezas sin globo: {ex.Message}");
        }
    }

    /// <summary>Escritura atómica de un artefacto JSON (plan de métricas §10): temporal +
    /// reemplazo, cultura invariante (System.Text.Json), nunca objetos COM.</summary>
    private static void WriteAtomicJson(string path, object payload)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(payload,
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        var tmp = path + ".tmp";
        System.IO.File.WriteAllText(tmp, json);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        System.IO.File.Move(tmp, path);
    }

    // F23-quater (93ª): TERCER recorrido recursivo del árbol de ocurrencias que moría con el
    // ciclo del Inkjet (la traza lo señaló tras arreglar el lector y SuppressUnresolvedReferences).
    // Mismo tratamiento que los otros dos: pila explícita + detección de CICLO por cadena de
    // ancestros. Aquí basta con un conjunto GLOBAL de documentos ya visitados: el mapa se indexa
    // por `fullPath` y el primero gana, así que revisitar un ensamblaje no aporta nada — y de paso
    // convierte el recorrido en lineal (con muchas repeticiones era exponencial).
    private static void CollectOccurrences(
        ComponentOccurrences occurrences, Dictionary<string, ComponentOccurrence> map)
    {
        var pending = new Stack<ComponentOccurrences>();
        var visitedAssemblies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        pending.Push(occurrences);

        while (pending.Count > 0)
        {
            var level = pending.Pop();
            IEnumerable<ComponentOccurrence> items;
            try { items = level.Cast<ComponentOccurrence>().ToList(); }
            catch { continue; }

            foreach (var occurrence in items)
            {
                try
                {
                    if (occurrence.Suppressed) continue;

                    var document = occurrence.Definition.Document as Document;
                    if (document == null) continue;

                    var fullPath = document.FullFileName;
                    if (string.IsNullOrWhiteSpace(fullPath)) continue;

                    if (!map.ContainsKey(fullPath))
                        map[fullPath] = occurrence;

                    if (document.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject &&
                        visitedAssemblies.Add(fullPath))
                    {
                        var subAssembly = (AssemblyDocument)document;
                        pending.Push(subAssembly.ComponentDefinition.Occurrences);
                    }
                }
                catch { }
            }
        }
    }

    /// <summary>
    /// Construye el Product Graph del despiece y lo ENRIQUECE con las aristas geométricas de montaje
    /// que aporta el feature recognition 3D (plan_ev__automatic.md F1, FeatureRecognition.md pasos
    /// 1+6, 83ª), y lo vuelca al log. Por cada componente con ocurrencia resoluble, lee su Body3D
    /// (coordenadas de ensamblaje), reconoce sus agujeros y el <see cref="FeatureGraphBridge"/>
    /// deduce las uniones coaxiales entre componentes. Aditivo puro (log): no toca el plano; todo
    /// blindado — un fallo se registra y el despiece continúa.
    /// </summary>
    private void LogGeometricProductGraph(
        List<InventorComponentInfo> parts, Dictionary<string, ComponentOccurrence> occurrenceByPath)
    {
        try
        {
            var graph = ProductGraphEngine.Build(parts);

            var componentsHoles = new List<ComponentHoles>();
            var componentsShafts = new List<ComponentShafts>();
            foreach (var part in parts)
            {
                if (!occurrenceByPath.TryGetValue(part.FullPath, out var occurrence)) continue;

                var body = InventorFeatureReader.TryReadOccurrenceBody(occurrence, _log);
                if (body == null) continue;

                // Tramos de EJE (evolucion.md §6, 85ª-bis): la señal de las aristas de transmisión.
                var shafts = ShaftRecognitionEngine.Recognize(body);
                if (shafts.Count > 0)
                    componentsShafts.Add(new ComponentShafts(part.ReferenceNumber, shafts));

                var holes = HoleRecognitionEngine.Recognize(body);
                if (holes.Count > 0)
                    componentsHoles.Add(new ComponentHoles(part.ReferenceNumber, holes));
            }

            var geometricEdges = FeatureGraphBridge.DiscoverMountingEdges(componentsHoles);
            // Aristas de TRANSMISIÓN (evolucion.md §6, 85ª-bis): eje en alojamiento de ajuste.
            var transmissionEdges = FeatureGraphBridge.DiscoverTransmissionEdges(componentsShafts, componentsHoles);
            var enriched = graph.WithEdges(geometricEdges).WithEdges(transmissionEdges);

            _log($"[DrawingCreator] Product graph: {enriched.Summary()} — " +
                 $"{geometricEdges.Count} arista(s) de montaje geométrico (taladros coaxiales) sobre " +
                 $"{componentsHoles.Count} componente(s) con agujeros reconocidos; " +
                 $"{transmissionEdges.Count} arista(s) de transmisión sobre {componentsShafts.Count} con tramos de eje.");

            // ASSEMBLY GRAMMAR v1 (evolucion.md §7, 85ª-bis): configuraciones funcionales con
            // nombre desde el grafo — explicabilidad pura (log), sustrato del mining futuro.
            var assemblyPatterns = AssemblyGrammarEngine.Recognize(enriched);
            foreach (var p in assemblyPatterns.Take(10))
                _log($"[DrawingCreator] Configuración: {p.Description}");
            if (assemblyPatterns.Count > 10)
                _log($"[DrawingCreator] … y {assemblyPatterns.Count - 10} configuración(es) más.");

            // ASSEMBLY DOCUMENTATION PLANNER (evolucion_documental.md): el plan documental
            // RAZONADO del conjunto — objetivos → vistas justificadas + cobertura/eficiencia + el
            // Critic revisando el plan antes de dibujar. Fase 4 (que la generación lo EJECUTE)
            // gated a corrida: hoy se SURFACEA (log de explicabilidad), no cambia el plano.
            var adpPlan = Core.Documentation.AssemblyDocumentationPlanner.Plan(parts, enriched, assemblyPatterns);
            _log($"[DrawingCreator] Plan documental ADP: {adpPlan.Summary()}");
            foreach (var finding in Core.Documentation.DocumentationPlanCritic.Critique(adpPlan).Take(5))
                _log($"[DrawingCreator] ADP Critic: {finding}");

            // DSO (optimizador.md): variantes del plan puntuadas SIN dibujar.
            var dso = Core.Optimization.DocumentationStrategyOptimizer.Optimize(adpPlan);
            _log($"[DrawingCreator] DSO: {dso.Summary()}");

            // F1e-2: estrategia forzada (--estrategia A|B|C) — corridas de calibración del DSO.
            if (ForcedStrategy is { Length: > 0 } forced)
            {
                var match = dso.Ranking.FirstOrDefault(r =>
                    r.Candidate.Name.StartsWith($"Plan {forced}", StringComparison.OrdinalIgnoreCase));
                if (match.Candidate != null)
                {
                    dso = new Core.Optimization.OptimizationResult(match.Candidate, dso.Ranking);
                    _log($"[DrawingCreator] Estrategia FORZADA (--estrategia {forced}): {match.Candidate.Name}.");
                }
                else
                {
                    _log($"[DrawingCreator] --estrategia {forced}: sin candidata equivalente — el DSO decide.");
                }
            }

            // F1a (86ª-ter): la estrategia GANADORA SE EJECUTA — traducida a la política que los
            // ejecutores reales pueden obedecer hoy (StrategyExecutionMapper, Core): el
            // presupuesto de DETALLES de los planos de PIEZA de este conjunto (se generan
            // después de este despiece y CreatePartDrawing les inyecta la política). Secciones
            // del conjunto y vistas del despiece siguen gated (el acotado se dibuja ANTES).
            // REVERT: EnableStrategyExecution=false → la ganadora vuelve a ser solo log.
            if (EnableStrategyExecution)
            {
                _executionPolicy = Core.Optimization.StrategyExecutionMapper.ToPolicy(dso);
                _log($"[DrawingCreator] DSO EJECUTA: {_executionPolicy.Summary()}");
            }
            _lastAdpPlan = adpPlan;
            _lastDso = dso;
        }
        catch (Exception ex)
        {
            _log($"[DrawingCreator] Product graph geométrico falló: {ex.Message} — se sigue sin él.");
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Listado de piezas (con columna "Ref." = número de globo)
    // ─────────────────────────────────────────────────────────────────────────

    private TableExtent AddPartsListTable(
        Sheet sheet, TransientGeometry geometry,
        List<InventorComponentInfo> parts, Box2d border, string title)
    {
        string[] columnTitles = { "Ref.", "Descripción", "Material", "Largo (mm)", "Ancho (mm)", "e (mm)", "Nº pieza", "Cantidad", "Masa (kg)" };
        // Anchos base × escala: con texto de 8-9 mm las columnas de plantilla se quedaban cortas
        // y el texto desbordaba/se recortaba. En A0 hay sitio de sobra para ensancharlas.
        var columnWidths = new[] { 1.2, 7.0, 4.0, 2.8, 2.8, 2.0, 3.0, 2.0, 2.6 }
            .Select(w => w * OverviewTableWidthScale).ToArray();
        var tableWidth = columnWidths.Sum();

        var titleBlockTop = sheet.TitleBlock.RangeBox.MaxPoint.Y;
        var placement     = geometry.CreatePoint2d(border.MaxPoint.X - tableWidth, titleBlockTop + DrawingLayoutHelpers.GapCm);

        // Varias piezas pueden compartir ReferenceNumber: PartNumberer las agrupó por
        // PartSignature (mismo tipo, material y medidas) aunque vengan de ficheros .ipt
        // distintos, ver Core.Rules.PartGroupingEngine. Se colapsan aquí en un único renglón con
        // la cantidad sumada, en vez de repetir el mismo número en varias filas — los globos
        // (AddReferenceBalloons) siguen recorriendo `parts` sin agrupar: cada ocurrencia física
        // tiene su propio globo, pero todos muestran el mismo número.
        var rows = parts
            .GroupBy(p => p.ReferenceNumber)
            .OrderBy(g => g.Key)
            .Select(g => (Representative: g.First(), Quantity: g.Sum(p => p.Quantity)))
            .ToList();

        var table = sheet.CustomTables.Add(title, placement, columnTitles.Length, rows.Count, ref columnTitles);
        table.TableDirection = TableDirectionEnum.kBottomUpDirection;

        // Texto de la tabla dimensionado para A0 (título > cabecera ≥ datos), legible a esa escala.
        try { table.ShowTitle = true; } catch { }
        try { table.TitleTextStyle.FontSize        = OverviewTableTitleCm; } catch { }
        try { table.ColumnHeaderTextStyle.FontSize = OverviewTableHeaderCm; } catch { }
        try { table.DataTextStyle.FontSize         = OverviewTableDataCm; } catch { }

        for (var i = 0; i < columnWidths.Length; i++)
            table.Columns[i + 1].Width = columnWidths[i];

        for (var i = 0; i < rows.Count; i++)
        {
            try
            {
                var (part, quantity) = rows[i];
                var row = table.Rows[i + 1];
                row[1].Value = part.ReferenceNumber.ToString();
                row[2].Value = part.Description;
                row[3].Value = part.Material;
                row[4].Value = part.LengthMm.ToString("F1");
                row[5].Value = part.WidthMm.ToString("F1");
                row[6].Value = part.ThicknessMm > 0 ? part.ThicknessMm.ToString("F1") : "";
                row[7].Value = part.PartNumber;
                row[8].Value = quantity.ToString();
                row[9].Value = part.MassKg.ToString("F2");
            }
            catch (Exception ex)
            {
                _log($"No se pudo añadir la fila de '{rows[i].Representative.FileName}' al listado: {ex.Message}");
            }
        }

        var safeBottom   = titleBlockTop + DrawingLayoutHelpers.GapCm;
        var actualBottom = table.RangeBox.MinPoint.Y;

        if (actualBottom < safeBottom)
        {
            var pos = table.Position;
            table.Position = geometry.CreatePoint2d(pos.X, pos.Y + (safeBottom - actualBottom));
        }

        // Extensión final REAL (tras el reposicionado): lo que el layout en L debe respetar.
        var rect = table.RangeBox;
        return new TableExtent(rect.MaxPoint.Y, rect.MinPoint.X);
    }
}
