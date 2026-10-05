using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// PLANIFICACIÓN de vistas de detalle (extraída de PartDrawingBuilder en la 32ª tanda, refactor
/// incremental del usuario: "extrae la detección de clústeres y el dimensionado de la valla").
/// Solo LEE geometría y hace matemática — no crea ni borra nada en la hoja: eso (AddDetailView,
/// migración, colocación) sigue en PartDrawingBuilder / DetailDimensionMigrator. Responsabilidades:
///  · resolver las cotas locales (radiales/angulares/lineales) con su vista y geometría;
///  · agrupar las densas en clústeres disjuntos (<see cref="DetectClusters"/>);
///  · dimensionar la valla del detalle: expansión por densidad y zooms candidatos.
/// </summary>
internal sealed class DetailClusterPlanner
{
    private const double CoveredRadiusToleranceCm  = 0.001; // 0,01 mm
    private const int    DetailClusterMinDims      = 3;     // nº mínimo de cotas para justificar un detalle
    private const double DetailClusterViewFraction = 0.12;  // radio del vecindario denso: 12 % de la vista
    // (Las constantes del DIMENSIONADO de valla — objetivo, zooms estándar, topes de expansión —
    // viven en Core/Layout/DetailFencePlanner desde la Fase C.1: son parte del "qué" testeable.)

    private readonly Action<string> _log;

    public DetailClusterPlanner(Action<string> log) => _log = log;

    // ── Detección ────────────────────────────────────────────────────────────
    /// <summary>
    /// Detecta los clústeres densos de las vistas: resuelve las cotas locales, decide el mínimo de
    /// cotas por clúster (relajado a 2 si la hoja está saturada — <paramref name="annotationDensity"/>
    /// ≥ umbral — o en el reintento <paramref name="aggressive"/> de chapa plana) y agrupa. Devuelve
    /// los clústeres ordenados por densidad descendente.
    /// </summary>
    public List<DenseCluster> DetectClusters(
        DetailEntrySet entries, DrawingView[] orthoViews, double annotationDensity, bool aggressive,
        double denseThreshold = AnnotationDensity.DenseThreshold,
        int baseMinDims = DetailClusterMinDims,
        double neighborhoodFraction = DetailClusterViewFraction)
    {
        var minDims = aggressive || annotationDensity >= denseThreshold
            ? Math.Max(2, baseMinDims - 1)
            : baseMinDims;
        if (minDims != baseMinDims)
            _log(aggressive
                ? $"[DetailCluster] Reintento con detalles agresivos: mínimo de cotas por clúster bajado a {minDims}."
                : $"[DetailCluster] Densidad de anotaciones {annotationDensity:P0} ≥ umbral {denseThreshold:P0}: " +
                  $"se relaja el mínimo de cotas por clúster a {minDims}.");

        return CollectDenseClusters(orthoViews, entries.Radials, entries.Angulars, entries.Linears, minDims, neighborhoodFraction);
    }

    /// <summary>
    /// Resuelve de una vez las TRES familias de cotas locales de todas las vistas (49ª tanda,
    /// plan v3 punto 2): cada resolución escanea las curvas COM de las vistas y lee la geometría
    /// de cada cota, y antes se repetía en la detección Y en cada clúster (en P010, ~5 s de los
    /// 11,8 s de `detalles` eran re-resoluciones). El conjunto se resuelve UNA vez por vuelta y
    /// se comparte: la detección agrupa sobre él y cada clúster lo filtra por vista + frescura
    /// (`alreadyMigrated` garantiza que las ya migradas no se reutilizan). Entre la detección y
    /// la creación de los detalles ninguna cota de la vista padre se mueve, así que la geometría
    /// cacheada sigue siendo la real.
    /// </summary>
    public DetailEntrySet ResolveAllEntries(DrawingView[] orthoViews, List<GeneralDimension> dims) =>
        new(ResolveRadialEntries(orthoViews, dims),
            ResolveAngularEntries(orthoViews, dims),
            ResolveLinearEntries(orthoViews, dims));

    /// <summary>Cotas radiales del plano con su vista propietaria, centro y ancla — emparejando la
    /// curva por VALOR de radio + pertenencia del ancla (el ancla debe estar sobre la curva, así
    /// dos agujeros del mismo radio no se confunden) y capturando la identidad de la arista
    /// (TransientKey) para la migración por identidad.</summary>
    public List<RadialFanEntry> ResolveRadialEntries(DrawingView[] orthoViews, List<GeneralDimension> dims)
    {
        var circlesByView = new Dictionary<DrawingView, List<(double Cx, double Cy, double R, int? EdgeKey)>>();
        foreach (var view in orthoViews)
        {
            // Fase B: las curvas de la vista llegan ya como CurveInfo del dominio (el escaneo COM de
            // view.DrawingCurves vive en SnapshotReader). Se filtran las circulares con centro y
            // radio — mismo criterio, mismos datos y mismo orden que el escaneo directo anterior.
            circlesByView[view] = SnapshotReader.ReadViewCurves(view)
                .Where(c => c.Kind is CurveKind.Circle or CurveKind.Arc && c.Center is not null && c.RadiusCm is not null)
                .Select(c => (c.Center!.Value.X, c.Center!.Value.Y, c.RadiusCm!.Value, c.EdgeKey))
                .ToList();
        }

        var entries = new List<RadialFanEntry>();
        foreach (var dim in dims)
        {
            try
            {
                double value;
                (double X, double Y)? anchor = null;
                switch (dim)
                {
                    case RadiusGeneralDimension radius:
                        value = DrawingLayoutHelpers.EffectiveModelValue(dim);
                        try { var p = radius.Intent.PointOnSheet; anchor = (p.X, p.Y); } catch { }
                        break;
                    case DiameterGeneralDimension diameter:
                        value = DrawingLayoutHelpers.EffectiveModelValue(dim) / 2.0;
                        try { var p = diameter.Intent.PointOnSheet; anchor = (p.X, p.Y); } catch { }
                        break;
                    default:
                        continue;
                }

                if (value <= 0 || anchor == null) continue;
                if (DrawingLayoutHelpers.TryGetDimensionShape(dim) is LeaderShape leader)
                    anchor = (leader.AnchorX, leader.AnchorY);

                foreach (var view in orthoViews)
                {
                    if (!circlesByView.TryGetValue(view, out var circles)) continue;
                    var scale = TryGetViewScale(view);
                    if (scale <= 0) continue;

                    (double Cx, double Cy, double R, int? EdgeKey)? best = null;
                    var bestError = 0.15;
                    foreach (var circle in circles)
                    {
                        if (Math.Abs(circle.R - value) > CoveredRadiusToleranceCm * 5) continue;
                        var dx = anchor.Value.X - circle.Cx;
                        var dy = anchor.Value.Y - circle.Cy;
                        var error = Math.Abs(Math.Sqrt(dx * dx + dy * dy) - circle.R * scale);
                        if (error < bestError) { bestError = error; best = circle; }
                    }

                    if (best.HasValue)
                    {
                        entries.Add(new RadialFanEntry(
                            dim, value, view, (best.Value.Cx, best.Value.Cy), anchor.Value, best.Value.EdgeKey));
                        break;
                    }
                }
            }
            catch { }
        }

        return entries;
    }

    /// <summary>Vértices reales de las cotas angulares con su vista propietaria.</summary>
    public List<AngularDetailEntry> ResolveAngularEntries(DrawingView[] orthoViews, List<GeneralDimension> dims)
    {
        var rects = new List<(DrawingView View, double L, double R, double B, double T)>();
        foreach (var view in orthoViews)
            if (InventorViews.TryBox(view) is LayoutBox b)
                rects.Add((view, b.MinX, b.MaxX, b.MinY, b.MaxY));

        var entries = new List<AngularDetailEntry>();
        foreach (var dim in dims)
        {
            if (dim is not AngularGeneralDimension) continue;

            try
            {
                if (DrawingLayoutHelpers.TryGetDimensionShape(dim) is not AngularShape shape) continue;
                var deg = ToDegrees(DrawingLayoutHelpers.EffectiveModelValue(dim));
                if (deg <= 0) continue;

                foreach (var r in rects)
                {
                    if (shape.CenterX >= r.L && shape.CenterX <= r.R &&
                        shape.CenterY >= r.B && shape.CenterY <= r.T)
                    {
                        entries.Add(new AngularDetailEntry(dim, r.View, (shape.CenterX, shape.CenterY), deg));
                        break;
                    }
                }
            }
            catch { }
        }

        return entries;
    }

    /// <summary>Anclajes reales de las cotas lineales con su vista propietaria (la que contiene
    /// AMBOS anclajes).</summary>
    public List<LinearDetailEntry> ResolveLinearEntries(DrawingView[] orthoViews, List<GeneralDimension> dims)
    {
        var rects = new List<(DrawingView View, double L, double R, double B, double T)>();
        foreach (var view in orthoViews)
            if (InventorViews.TryBox(view) is LayoutBox b)
                rects.Add((view, b.MinX, b.MaxX, b.MinY, b.MaxY));

        var entries = new List<LinearDetailEntry>();
        foreach (var dim in dims)
        {
            if (dim is not LinearGeneralDimension linear) continue;

            try
            {
                if (DrawingLayoutHelpers.TryGetDimensionShape(dim) is not LinearShape shape) continue;
                var value = DrawingLayoutHelpers.EffectiveModelValue(dim);
                if (value <= 0) continue;

                var dimType = DimensionTypeEnum.kAlignedDimensionType;
                try { dimType = linear.DimensionType; } catch { }

                foreach (var r in rects)
                {
                    if (shape.Anchor1X >= r.L && shape.Anchor1X <= r.R &&
                        shape.Anchor1Y >= r.B && shape.Anchor1Y <= r.T &&
                        shape.Anchor2X >= r.L && shape.Anchor2X <= r.R &&
                        shape.Anchor2Y >= r.B && shape.Anchor2Y <= r.T)
                    {
                        entries.Add(new LinearDetailEntry(
                            dim, r.View,
                            (shape.Anchor1X, shape.Anchor1Y), (shape.Anchor2X, shape.Anchor2Y),
                            value, dimType));
                        break;
                    }
                }
            }
            catch { }
        }

        return entries;
    }

    /// <summary>
    /// Extrae clústeres densos disjuntos por vista: mientras un vecindario (±12 % de la vista)
    /// concentre ≥<paramref name="minDims"/> cotas locales, la semilla más poblada define un
    /// clúster y sus miembros salen del pool. Resultado ordenado por densidad descendente.
    /// </summary>
    private List<DenseCluster> CollectDenseClusters(
        DrawingView[] orthoViews,
        List<RadialFanEntry> radialEntries,
        List<AngularDetailEntry> angularEntries,
        List<LinearDetailEntry> linearEntries,
        int minDims,
        double neighborhoodFraction = DetailClusterViewFraction)
    {
        var clusters = new List<DenseCluster>();

        foreach (var view in orthoViews)
        {
            if (InventorViews.TryBox(view) is not LayoutBox vbox) continue;
            double scale;
            try { scale = view.Scale; } catch { continue; }
            double left = vbox.MinX, right = vbox.MaxX, bottom = vbox.MinY, top = vbox.MaxY;

            var extent = Math.Max(right - left, top - bottom);
            var neighborhoodRadius = extent * neighborhoodFraction;

            var radials = radialEntries
                .Where(e => ReferenceEquals(e.View, view) && e.RadiusCm * scale < neighborhoodRadius)
                .ToList();
            var angulars = angularEntries.Where(e => ReferenceEquals(e.View, view)).ToList();
            var linears  = linearEntries.Where(l => ReferenceEquals(l.View, view)).ToList();

            while (radials.Count + angulars.Count + linears.Count >= minDims)
            {
                var points = radials.Select(e => e.Center)
                    .Concat(angulars.Select(a => a.Vertex))
                    .Concat(linears.Select(l => (X: (l.Anchor1.X + l.Anchor2.X) / 2.0, Y: (l.Anchor1.Y + l.Anchor2.Y) / 2.0)))
                    .ToList();

                (double X, double Y)? bestSeed = null;
                var bestCount = 0;
                foreach (var seed in points)
                {
                    var count = points.Count(p =>
                        Math.Abs(p.X - seed.X) <= neighborhoodRadius &&
                        Math.Abs(p.Y - seed.Y) <= neighborhoodRadius);
                    if (count >= minDims && count > bestCount)
                    {
                        bestCount = count;
                        bestSeed  = seed;
                    }
                }
                if (bestSeed == null) break;

                bool NearSeed(double x, double y) =>
                    Math.Abs(x - bestSeed.Value.X) <= neighborhoodRadius &&
                    Math.Abs(y - bestSeed.Value.Y) <= neighborhoodRadius;

                var cRad = radials.Where(e => NearSeed(e.Center.X, e.Center.Y)).ToList();
                var cAng = angulars.Where(a => NearSeed(a.Vertex.X, a.Vertex.Y)).ToList();
                var cLin = linears.Where(l =>
                    NearSeed(l.Anchor1.X, l.Anchor1.Y) && NearSeed(l.Anchor2.X, l.Anchor2.Y)).ToList();

                foreach (var e in cRad) radials.Remove(e);
                foreach (var a in cAng) angulars.Remove(a);
                foreach (var l in cLin) linears.Remove(l);

                if (cRad.Count + cAng.Count + cLin.Count == 0)
                {
                    foreach (var l in linears.Where(l => NearSeed(
                        (l.Anchor1.X + l.Anchor2.X) / 2.0, (l.Anchor1.Y + l.Anchor2.Y) / 2.0)).ToList())
                        linears.Remove(l);
                    continue;
                }

                if (cRad.Count + cAng.Count + cLin.Count < minDims) continue;
                clusters.Add(new DenseCluster(view, cRad, cAng, cLin, scale));
            }
        }

        return clusters.OrderByDescending(c => c.Count).ToList();
    }

    // ── Dimensionado de la valla ──────────────────────────────────────────────
    /// <summary>
    /// Plan de VALLA para el detalle de un clúster (Fase C.1, 34ª tanda): centro y radio base
    /// del clúster, expansión por densidad con las cotas vecinas disponibles (petición
    /// 2026-07-10: "el detalle debe llevarse las cotas necesarias para que la densidad de la
    /// figura quede aceptable") y zooms candidatos para AMBOS radios — el expandido y el mínimo,
    /// que el ejecutor usa de reserva si el ampliado no encuentra hueco. Toda la aritmética vive
    /// en Core (<see cref="DetailFencePlanner"/>, con tests); aquí solo se preparan los datos
    /// desde las entradas resueltas: radial → (centro, radio×escala); angular → (vértice, 0);
    /// lineal → sus dos anclajes con 0.
    /// </summary>
    public DetailFencePlan PlanFence(
        DenseCluster cluster, double targetDiameterCm,
        List<RadialFanEntry> freeRadials, List<AngularDetailEntry> freeAngulars, List<LinearDetailEntry> freeLinears)
    {
        var scale = cluster.Scale;

        var items = new List<(double X, double Y, double ExtraCm)>();
        foreach (var e in cluster.Radials)  items.Add((e.Center.X, e.Center.Y, e.RadiusCm * scale));
        foreach (var a in cluster.Angulars) items.Add((a.Vertex.X, a.Vertex.Y, 0));
        foreach (var l in cluster.Linears)
        {
            items.Add((l.Anchor1.X, l.Anchor1.Y, 0));
            items.Add((l.Anchor2.X, l.Anchor2.Y, 0));
        }

        var (cx, cy, baseRadius) = DetailFencePlanner.ComputeFence(items);

        double Dist((double X, double Y) p) =>
            Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy));

        // Radio BRUTO que contendría cada cota vecina (el margen lo añade el planner de Core).
        var neighborRadii = freeRadials.Select(e => Dist(e.Center) + e.RadiusCm * scale)
            .Concat(freeAngulars.Select(a => Dist(a.Vertex)))
            .Concat(freeLinears.Select(l => Math.Max(Dist(l.Anchor1), Dist(l.Anchor2))))
            .ToList();

        double viewExtentCm = 0;
        if (InventorViews.TryBox(cluster.View) is LayoutBox vb)
            viewExtentCm = Math.Max(vb.Width, vb.Height);

        var (radius, absorbed) = DetailFencePlanner.ExpandForDensity(
            baseRadius, scale, targetDiameterCm, viewExtentCm, neighborRadii);
        if (absorbed > 0)
            _log($"[DetailCluster] Valla del detalle ampliada {baseRadius:F1} → {radius:F1} cm " +
                 $"para llevarse {absorbed} cota(s) vecinas más (descarga de densidad de la vista).");

        return new DetailFencePlan(
            cx, cy, baseRadius, radius, targetDiameterCm,
            DetailFencePlanner.ZoomCandidates(scale, radius, targetDiameterCm),
            DetailFencePlanner.ZoomCandidates(scale, baseRadius, targetDiameterCm),
            absorbed);
    }

    private static double TryGetViewScale(DrawingView view)
    {
        try { return view.Scale; } catch { return 0; }
    }

    // Los valores angulares de Inventor vienen en radianes; se normaliza por rango (≤2π).
    private static double ToDegrees(double value) =>
        value <= Math.PI * 2 + 0.01 ? value * 180.0 / Math.PI : value;
}
