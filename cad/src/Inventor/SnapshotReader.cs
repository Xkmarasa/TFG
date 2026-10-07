using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Fase B del PLAN_REFACTOR (33ª tanda): lee UNA hoja de Inventor de una sola pasada COM y la
/// convierte en un <see cref="SheetSnapshot"/> del dominio (structs sin COM). Es el único sitio
/// que traduce vistas/cotas/curvas/borde COM a los tipos de <c>Core.Snapshot</c>; a partir de ahí
/// la lógica de layout/QA/detección puede razonar en memoria y volverse testeable sin Inventor
/// (objetivo de la fase). Toda lectura COM que puede fallar está blindada y reusa las utilidades
/// de la Fase A (<see cref="InventorViews"/>, <see cref="InventorSheet"/>,
/// <see cref="InventorDimensions"/>, <see cref="InventorTables"/>).
///
/// De momento SOLO produce y valida el snapshot (sonda de la corrida real): todavía no alimenta al
/// pipeline. Mover los consumidores (layout/QA/detección) a operar sobre el snapshot es el paso
/// siguiente, incremental y validable aparte, una vez la corrida confirme que el snapshot ≡ COM.
/// </summary>
internal static class SnapshotReader
{
    private const int MaxCurvesScannedPerView = 4000; // mismo límite que el resto del proyecto

    /// <summary>
    /// Fotografía la hoja. Con <paramref name="includeCurves"/> false se omite el escaneo de
    /// curvas de cada vista (lo más caro): suficiente para validar cajas/escalas/cotas/borde sin
    /// cargar el "medio de escalada" en cada pieza. Con <paramref name="includeDimensions"/>
    /// false se omite también el barrido COM de las cotas (~5 lecturas por cota — PERF-3, 93ª):
    /// para los consumidores que solo necesitan vistas/borde/tablas (densidad y presión del
    /// pipeline), con cientos de cotas ese barrido era el coste dominante y su resultado se tiraba.
    /// </summary>
    public static SheetSnapshot Read(Sheet sheet, bool includeCurves = true, bool includeDimensions = true)
    {
        var views = ReadViews(sheet, includeCurves);
        var dims  = includeDimensions ? ReadDimensions(sheet, views) : new List<DimensionInfo>();
        var sheetInfo = ReadSheet(sheet);
        return new SheetSnapshot(sheetInfo, views, dims);
    }

    // ── Vistas ────────────────────────────────────────────────────────────────
    private static List<ViewInfo> ReadViews(Sheet sheet, bool includeCurves)
    {
        var views = new List<ViewInfo>();
        var index = 0;
        try
        {
            foreach (DrawingView view in sheet.DrawingViews)
            {
                var bounds = InventorViews.TryBox(view);
                if (bounds is not LayoutBox box)
                {
                    index++;
                    continue; // vista sin geometría legible: no participa en el snapshot
                }

                double scale = 0;
                try { scale = view.Scale; } catch { }

                var curves = includeCurves ? ReadCurves(view, scale) : (IReadOnlyList<CurveInfo>)Array.Empty<CurveInfo>();

                views.Add(new ViewInfo(index, ViewName(view), ClassifyView(view), box, scale, curves,
                    OrientationOf(view)));
                index++;
            }
        }
        catch { }
        return views;
    }

    private static ViewKind ClassifyView(DrawingView view)
    {
        // C2/E7 (90ª): tipificación por COM REAL — sección por ViewType e isométrica por la
        // CÁMARA (no por nombre). Cambia vistas_orto/DocumentFingerprint en el snapshot: es la
        // señal que las políticas de iso/secciones minaban de forma imprecisa. Refinar Flat
        // frente a Ortho sigue fuera (los consumidores que lo necesitan lo rastrean por
        // construcción); lo no clasificable cae a Ortho como siempre.
        try
        {
            var type = view.ViewType;
            if (type == DrawingViewTypeEnum.kDetailDrawingViewType) return ViewKind.Detail;
            if (type == DrawingViewTypeEnum.kSectionDrawingViewType) return ViewKind.Section;
        }
        catch { }
        if (IsIsometric(view)) return ViewKind.Iso;
        return ViewKind.Ortho;
    }

    /// <summary>🧭 99ª: orientación CANÓNICA de la cámara («Front», «Top»…); para cámaras
    /// proyectadas sin enum, el eje dominante de mirada («X+», «Z-»…) — mismo vocabulario en
    /// generado y humano porque ambos pasan por esta función (anti-divergencia). Null = iso,
    /// arbitraria de verdad (sin eje dominante) o fallo COM.</summary>
    private static string? OrientationOf(DrawingView view)
    {
        try
        {
            var camera = view.Camera;
            if (camera == null) return null;
            try
            {
                switch (camera.ViewOrientationType)
                {
                    case ViewOrientationTypeEnum.kFrontViewOrientation: return "Front";
                    case ViewOrientationTypeEnum.kBackViewOrientation: return "Back";
                    case ViewOrientationTypeEnum.kTopViewOrientation: return "Top";
                    case ViewOrientationTypeEnum.kBottomViewOrientation: return "Bottom";
                    case ViewOrientationTypeEnum.kLeftViewOrientation: return "Left";
                    case ViewOrientationTypeEnum.kRightViewOrientation: return "Right";
                }
            }
            catch { }

            // Cámara proyectada/arbitraria: eje dominante de mirada Eye→Target. Dominante de
            // verdad (≥3× las otras componentes) o no se afirma nada — N3 jamás como hecho.
            var eye = camera.Eye;
            var target = camera.Target;
            if (eye == null || target == null) return null;
            var vx = target.X - eye.X;
            var vy = target.Y - eye.Y;
            var vz = target.Z - eye.Z;
            var ax = Math.Abs(vx); var ay = Math.Abs(vy); var az = Math.Abs(vz);
            if (ax >= 3 * ay && ax >= 3 * az) return vx >= 0 ? "X+" : "X-";
            if (ay >= 3 * ax && ay >= 3 * az) return vy >= 0 ? "Y+" : "Y-";
            if (az >= 3 * ax && az >= 3 * ay) return vz >= 0 ? "Z+" : "Z-";
            return null;
        }
        catch { return null; }
    }

    /// <summary>
    /// Isométrica por la CÁMARA de la vista: primero las 4 orientaciones kIso* del enum; si la
    /// orientación es arbitraria (vistas proyectadas), respaldo geométrico — dirección de mirada
    /// Eye→Target con las TRES componentes de magnitud comparable (la definición de la iso).
    /// Blindado: cualquier fallo COM = no-isométrica (comportamiento previo).
    /// </summary>
    private static bool IsIsometric(DrawingView view)
    {
        try
        {
            var camera = view.Camera;
            if (camera == null) return false;
            try
            {
                switch (camera.ViewOrientationType)
                {
                    case ViewOrientationTypeEnum.kIsoTopRightViewOrientation:
                    case ViewOrientationTypeEnum.kIsoTopLeftViewOrientation:
                    case ViewOrientationTypeEnum.kIsoBottomRightViewOrientation:
                    case ViewOrientationTypeEnum.kIsoBottomLeftViewOrientation:
                        return true;
                }
            }
            catch { }

            var eye = camera.Eye;
            var target = camera.Target;
            if (eye == null || target == null) return false;
            var dx = Math.Abs(eye.X - target.X);
            var dy = Math.Abs(eye.Y - target.Y);
            var dz = Math.Abs(eye.Z - target.Z);
            var max = Math.Max(dx, Math.Max(dy, dz));
            if (max <= 0) return false;
            const double tolerance = 0.15; // 15% relativo: iso exacta da 1,0 en las tres
            return dx / max >= 1 - tolerance && dy / max >= 1 - tolerance && dz / max >= 1 - tolerance;
        }
        catch { return false; }
    }

    /// <summary>
    /// Curvas de UNA vista como <see cref="CurveInfo"/> del dominio (Fase B): aísla el escaneo COM
    /// de <c>view.DrawingCurves</c> para que la detección de clústeres y el QA razonen sobre
    /// <c>CurveInfo</c> en vez de sobre <c>DrawingCurve</c>. Mismo límite (4000) y misma cascada de
    /// radio que el escaneo directo que sustituye — resultado idéntico en datos y orden.
    /// </summary>
    public static IReadOnlyList<CurveInfo> ReadViewCurves(DrawingView view)
    {
        double scale = 0;
        try { scale = view.Scale; } catch { }
        return ReadCurves(view, scale);
    }

    private static List<CurveInfo> ReadCurves(DrawingView view, double viewScale)
    {
        var curves = new List<CurveInfo>();
        var scanned = 0;
        try
        {
            foreach (DrawingCurve curve in view.DrawingCurves)
            {
                if (scanned++ >= MaxCurvesScannedPerView) break;
                try
                {
                    var kind = curve.ProjectedCurveType switch
                    {
                        Curve2dTypeEnum.kCircleCurve2d       => CurveKind.Circle,
                        Curve2dTypeEnum.kCircularArcCurve2d  => CurveKind.Arc,
                        Curve2dTypeEnum.kLineSegmentCurve2d  => CurveKind.Line,
                        _ => CurveKind.Other,
                    };

                    var start  = TryPoint(() => curve.StartPoint);
                    var end    = TryPoint(() => curve.EndPoint);
                    var mid    = TryPoint(() => curve.MidPoint);
                    var center = TryPoint(() => curve.CenterPoint);

                    double? radiusCm = null;
                    var edge = TryEdge(curve);
                    if (kind is CurveKind.Circle or CurveKind.Arc)
                        radiusCm = (edge != null ? DrawingQualityAnalyzer.TryGetEdgeRadiusCm(edge) : null)
                                   ?? DrawingQualityAnalyzer.TryGetCurveRadiusCm(curve, viewScale);

                    int? edgeKey = null;
                    if (edge != null) try { edgeKey = edge.TransientKey; } catch { }

                    curves.Add(new CurveInfo(
                        kind, start, end, mid, center, radiusCm, kind == CurveKind.Circle, edgeKey));
                }
                catch { }
            }
        }
        catch { }
        return curves;
    }

    // ── Cotas ─────────────────────────────────────────────────────────────────
    private static List<DimensionInfo> ReadDimensions(Sheet sheet, List<ViewInfo> views)
    {
        var dims = new List<DimensionInfo>();
        ReadGeneralDimensions(sheet, views, dims);
        ReadOrdinateDimensions(sheet, views, dims);
        return dims;
    }

    /// <summary>
    /// Cotas por coordenadas (TFG, E-038): están en una colección aparte de las generales y el lector
    /// no las veía; en planos de moldes o de chapa de terceros son la mayoría (un inserto de molde de
    /// Autodesk: 4 cotas leídas de 21). Se registran como lineales: miden la posición de un elemento
    /// desde el origen del conjunto. El generador no las crea, así que los planos sintéticos no cambian.
    /// </summary>
    private static void ReadOrdinateDimensions(Sheet sheet, List<ViewInfo> views, List<DimensionInfo> dims)
    {
        OrdinateDimensions ordinates;
        try { ordinates = sheet.DrawingDimensions.OrdinateDimensions; }
        catch { return; }

        foreach (OrdinateDimension dim in ordinates)
        {
            try
            {
                double value = 0;
                try { value = dim.ModelValue; } catch { }

                LayoutBox? textBox = null;
                try { textBox = InventorSheet.Box(dim.Text.RangeBox); } catch { }
                var origin  = TryPoint(() => dim.Text.Origin) ?? default;
                var anchors = TryPoint(() => dim.Intent.PointOnSheet) is Point2D a ? new List<Point2D> { a } : new List<Point2D>();
                var owner   = SnapshotQueries.OwnerViewIndex(views, origin);

                string? text = null;
                try { text = dim.Text.Text?.Trim(); } catch { }
                if (string.IsNullOrEmpty(text)) text = null;

                dims.Add(new DimensionInfo(DimensionKind.Linear, value, textBox, origin, anchors, owner, text));
            }
            catch { }
        }
    }

    private static void ReadGeneralDimensions(Sheet sheet, List<ViewInfo> views, List<DimensionInfo> dims)
    {
        GeneralDimensions general;
        try { general = sheet.DrawingDimensions.GeneralDimensions; }
        catch { return; }

        foreach (GeneralDimension dim in general)
        {
            try
            {
                var kind = dim switch
                {
                    LinearGeneralDimension   => DimensionKind.Linear,
                    RadiusGeneralDimension   => DimensionKind.Radius,
                    DiameterGeneralDimension => DimensionKind.Diameter,
                    AngularGeneralDimension  => DimensionKind.Angular,
                    _ => DimensionKind.Other,
                };

                double value = 0;
                try { value = DrawingLayoutHelpers.EffectiveModelValue(dim); } catch { }

                var textBox = InventorDimensions.TryTextBox(dim);
                var origin  = TryPoint(() => dim.Text.Origin) ?? default;
                var anchors = ReadAnchors(dim);
                var owner   = SnapshotQueries.OwnerViewIndex(views, origin);

                // Texto visible, blindado POR COTA (una corrupta lanza E_FAIL al leerlo —
                // INVENTOR_BUGS; null y la cota sigue participando con el resto de campos).
                string? text = null;
                try { text = dim.Text.Text?.Trim(); } catch { }
                if (string.IsNullOrEmpty(text)) text = null;

                dims.Add(new DimensionInfo(kind, value, textBox, origin, anchors, owner, text));
            }
            catch { }
        }
    }

    /// <summary>
    /// Lee de UNA cota lo que el optimizador de layout necesita
    /// (<see cref="DimensionLayoutInput"/>), con EXACTAMENTE las mismas llamadas COM que antes hacía
    /// <c>DrawingLayoutHelpers.ComputeDimensionArrangement</c> en línea — una sola definición de
    /// "leer una cota para el layout" (punto nº2). Devuelve null si la caja de texto no se puede
    /// leer (cota COM corrupta): esa cota no participa en el layout NI en el write-back, igual que
    /// antes (el bucle la saltaba al lanzar <c>Text.RangeBox</c>).
    /// </summary>
    public static DimensionLayoutInput? TryReadLayoutInput(GeneralDimension dim)
    {
        // Caja del texto SIN inflar (== InventorSheet.Box(dim.Text.RangeBox); null iff lanzaría).
        if (InventorDimensions.TryTextBox(dim) is not LayoutBox rawBox) return null;

        // Forma dibujada parametrizada (línea/leader/arco) — internamente blindada (null si no se
        // puede construir; el optimizador lo admite). La misma que analiza el QA.
        var shape = DrawingLayoutHelpers.TryGetDimensionShape(dim);

        var isAngular = dim is AngularGeneralDimension;
        var isLinear  = dim is LinearGeneralDimension;

        // Valor de modelo SOLO de las lineales (0 en las demás), como el bucle anterior.
        var linearValueCm = 0.0;
        if (isLinear)
            try { linearValueCm = DrawingLayoutHelpers.EffectiveModelValue(dim); } catch { }

        return new DimensionLayoutInput(isAngular, isLinear, rawBox, shape, linearValueCm);
    }

    // Delegado en `InventorDimensions.AnchorPoints` (94ª): había DOS formas de preguntar por los
    // anclajes de una cota y esta misma clase ya pedía por comentario que hubiera una sola. Mismo
    // criterio y mismo blindaje que antes; ahora también lo usa el peldaño E9 de la escalada.
    private static IReadOnlyList<Point2D> ReadAnchors(GeneralDimension dim) =>
        InventorDimensions.AnchorPoints(dim);

    // ── Hoja ──────────────────────────────────────────────────────────────────
    private static SheetInfo ReadSheet(Sheet sheet)
    {
        LayoutBox? border = InventorSheet.TryBorder(sheet) is Box2d b ? InventorSheet.Box(b) : null;
        LayoutBox? titleBlock = InventorSheet.TryTitleBlock(sheet) is Box2d tb ? InventorSheet.Box(tb) : null;

        // 92ª-ter (D7): lectura RICA — BOM/revisiones/taladros/custom con tipo, columnas y filas.
        // `TableBoxes` se conserva (todo el layout ocupa espacio con ella) y se deriva de la rica
        // para que NADIE vea menos tablas que antes: hasta hoy solo entraban las CustomTables.
        var rich = InventorTables.ReadAll(sheet);
        var tables = rich.Select(t => t.Box).ToList();

        // 92ª-nonies (D7b): los GLOBOS. La D7 enseñó que la tabla no discrimina el nivel de plano
        // (93-100 % de TODOS los planos llevan lista de piezas); el globo sí. null si no se lee.
        return new SheetInfo(border, titleBlock, tables, rich, InventorSheet.TryBalloonCount(sheet));
    }

    // ── Utilidades de lectura blindada ──────────────────────────────────────────
    private static Point2D? TryPoint(Func<Point2d?> read)
    {
        try { return read() is Point2d p ? new Point2D(p.X, p.Y) : null; }
        catch { return null; }
    }

    private static Edge? TryEdge(DrawingCurve curve)
    {
        try { return curve.ModelGeometry as Edge; } catch { return null; }
    }

    private static string ViewName(DrawingView view)
    {
        try { return view.Name ?? ""; } catch { return ""; }
    }

    // ── Validación snapshot ≡ COM (sonda de corrida real, Fase B) ────────────────
    /// <summary>
    /// Comprueba la fidelidad del snapshot releyendo COM de forma INDEPENDIENTE (no re-usa
    /// <see cref="Read"/>) y comparando cajas/escala de vistas, nº y valor de cotas y borde. Solo
    /// registra; no modifica nada. Es la validación que pide el plan ("comparar el snapshot contra
    /// lecturas COM directas"): en la corrida real debe salir 0 discrepancias.
    /// </summary>
    public static void LogValidation(Sheet sheet, SheetSnapshot snapshot, Action<string> log)
    {
        const double tol = 0.01; // 0,1 mm — mismo umbral de ruido de redondeo que el resto
        var discrepancies = 0;

        // Vistas: mismo nº y, por índice, misma caja y escala que la lectura directa.
        var comViews = new List<DrawingView>();
        try { foreach (DrawingView v in sheet.DrawingViews) comViews.Add(v); } catch { }

        var snapByIndex = snapshot.Views.ToDictionary(v => v.Index);
        for (var i = 0; i < comViews.Count; i++)
        {
            if (!snapByIndex.TryGetValue(i, out var vi)) continue; // vista sin geometría legible: omitida en ambos
            try
            {
                var box = InventorViews.Box(comViews[i]);
                if (Math.Abs(box.MinX - vi.Bounds.MinX) > tol || Math.Abs(box.MaxX - vi.Bounds.MaxX) > tol ||
                    Math.Abs(box.MinY - vi.Bounds.MinY) > tol || Math.Abs(box.MaxY - vi.Bounds.MaxY) > tol)
                    discrepancies++;
                double scale = 0; try { scale = comViews[i].Scale; } catch { }
                if (Math.Abs(scale - vi.Scale) > 1e-6) discrepancies++;
            }
            catch { }
        }

        // Cotas: mismo recuento y, spot-check, mismo valor efectivo por posición.
        var comDims = new List<GeneralDimension>();
        try { foreach (GeneralDimension d in sheet.DrawingDimensions.GeneralDimensions) comDims.Add(d); } catch { }
        if (comDims.Count != snapshot.Dimensions.Count) discrepancies++;

        var checkedDims = Math.Min(comDims.Count, snapshot.Dimensions.Count);
        for (var i = 0; i < checkedDims; i++)
        {
            double v = 0; try { v = DrawingLayoutHelpers.EffectiveModelValue(comDims[i]); } catch { }
            if (Math.Abs(v - snapshot.Dimensions[i].Value) > tol) discrepancies++;
        }

        // Borde: presencia y caja.
        var comBorder = InventorSheet.TryBorder(sheet) is Box2d bb ? (LayoutBox?)InventorSheet.Box(bb) : null;
        if ((comBorder == null) != (snapshot.Sheet.Border == null)) discrepancies++;
        else if (comBorder is LayoutBox cb && snapshot.Sheet.Border is LayoutBox sb &&
                 (Math.Abs(cb.MinX - sb.MinX) > tol || Math.Abs(cb.MaxX - sb.MaxX) > tol ||
                  Math.Abs(cb.MinY - sb.MinY) > tol || Math.Abs(cb.MaxY - sb.MaxY) > tol))
            discrepancies++;

        log($"[SnapshotReader] Validación snapshot: {snapshot.Views.Count} vista(s), " +
            $"{snapshot.Dimensions.Count} cota(s), borde {(snapshot.Sheet.Border != null ? "sí" : "no")}, " +
            $"{snapshot.Sheet.TableBoxes.Count} tabla(s) — " +
            (discrepancies == 0 ? "snapshot ≡ COM (0 discrepancias)." : $"{discrepancies} DISCREPANCIA(S) frente a COM."));
    }
}
