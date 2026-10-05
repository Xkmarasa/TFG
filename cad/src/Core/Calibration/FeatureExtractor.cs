using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Umbrales del extractor — configuración, no constantes dispersas. La tolerancia de
/// alineación es la misma noción que usa <see cref="LayoutMetrics.AlignedFraction"/>; el umbral
/// de leader "largo" coincide con el tramo alto del optimizador (10 cm).</summary>
public sealed record FeatureExtractionSettings(
    double AlignmentToleranceCm = 0.2,
    double LongLeaderCm = 10.0,
    // Mapa de calor (plan_calidad.md F2/F3): tamaño de celda del campo de presión y umbral de
    // "celda caliente" (presión ~1 = tan cargada como texto macizo; 0,6 ya es zona muy trabajada).
    double HeatMapCellCm = 5.0,
    double HotCellPressure = 0.6)
{
    public static readonly FeatureExtractionSettings Default = new();
}

/// <summary>
/// Convierte un <see cref="SheetSnapshot"/> en un <see cref="FeatureVector"/> (plan de
/// calibración automática, Fases 1, 2 y 9). Funciona EXACTAMENTE igual para un plano generado
/// que para uno de referencia del delineante: ambos son hojas fotografiadas por el
/// <c>SnapshotReader</c> — no se compara una imagen sino propiedades objetivas. Puro y
/// determinista: mismo snapshot → mismo vector.
///
/// Grupos de métricas: estructura (vistas/cotas/escala), ocupación de hoja, leaders,
/// separaciones tipográficas, cercanía cota↔vista y métricas VISUALES (Fase 9: centro de masas,
/// equilibrio y homogeneidad por cuadrantes, dispersión, espacio negativo). Todas las longitudes
/// salen en mm y las fracciones en % — unidades del delineante, no de la API (cm).
/// El conjunto es deliberadamente extensible: añadir una métrica = añadir una línea aquí y su
/// peso en <see cref="SimilarityWeights"/> si debe puntuar.
/// </summary>
public static class FeatureExtractor
{
    private const double CmToMm = 10.0;

    public static FeatureVector Extract(SheetSnapshot snapshot, FeatureExtractionSettings? settings = null)
    {
        var s = settings ?? FeatureExtractionSettings.Default;
        var m = new List<KeyValuePair<string, double>>(48);
        void Add(string name, double value) =>
            m.Add(new KeyValuePair<string, double>(name, double.IsFinite(value) ? value : 0.0));

        var views = snapshot.Views;
        var dims = snapshot.Dimensions;
        var detailIndexes = views.Where(v => v.Kind == ViewKind.Detail).Select(v => v.Index).ToHashSet();
        var orthoViews = views.Where(v => v.Kind is ViewKind.Ortho or ViewKind.Flat).ToList();

        // ── Estructura ───────────────────────────────────────────────────────────
        Add("vistas_total", views.Count);
        Add("vistas_orto", orthoViews.Count);
        Add("vistas_detalle", detailIndexes.Count);
        Add("vistas_otras", views.Count - orthoViews.Count - detailIndexes.Count);

        Add("cotas_total", dims.Count);
        Add("cotas_lineales", dims.Count(d => d.Kind == DimensionKind.Linear));
        Add("cotas_radiales", dims.Count(d => d.Kind == DimensionKind.Radius));
        Add("cotas_diametrales", dims.Count(d => d.Kind == DimensionKind.Diameter));
        Add("cotas_angulares", dims.Count(d => d.Kind == DimensionKind.Angular));

        var perView = views.ToDictionary(v => v.Index, _ => 0);
        var inDetail = 0;
        var orphan = 0;
        foreach (var d in dims)
        {
            if (d.OwnerViewIndex >= 0 && perView.ContainsKey(d.OwnerViewIndex))
            {
                perView[d.OwnerViewIndex]++;
                if (detailIndexes.Contains(d.OwnerViewIndex)) inDetail++;
            }
            else orphan++;
        }
        Add("cotas_por_vista_media", views.Count > 0 ? perView.Values.Average() : 0);
        Add("cotas_por_vista_max", views.Count > 0 ? perView.Values.Max() : 0);
        Add("cotas_en_detalle", inDetail);
        Add("cotas_en_detalle_pct", dims.Count > 0 ? 100.0 * inDetail / dims.Count : 0);
        Add("cotas_sin_vista", orphan);

        // Escala "principal" = la de la vista ortogonal más grande (la que manda en la lectura
        // del plano); las escalas de detalle se promedian aparte (son ampliaciones locales).
        var main = orthoViews.OrderByDescending(v => v.Bounds.Width * v.Bounds.Height).FirstOrDefault();
        Add("escala_principal", main?.Scale ?? 0);
        var detailScales = views.Where(v => v.Kind == ViewKind.Detail && v.Scale > 0).Select(v => v.Scale).ToList();
        Add("escala_detalle_media", detailScales.Count > 0 ? detailScales.Average() : 0);

        Add("curvas_total", views.Sum(v => v.Curves.Count));
        Add("circulos_completos", views.Sum(v => v.Curves.Count(c => c.IsFullCircle)));

        // ── Ocupación de hoja ────────────────────────────────────────────────────
        // Área útil: el borde si la plantilla lo expone; si no, la envolvente de todo lo dibujado
        // (mejor una base degradada que perder el grupo entero de métricas).
        var canvas = snapshot.Sheet.Border ?? Envelope(views, dims);
        var canvasArea = canvas is LayoutBox cb ? Math.Max(0, cb.Width * cb.Height) : 0;
        var textBoxes = dims.Where(d => d.TextBox != null).Select(d => d.TextBox!.Value).ToList();
        var viewsArea = views.Sum(v => v.Bounds.Width * v.Bounds.Height);
        var textArea = textBoxes.Sum(b => b.Width * b.Height);

        Add("area_util_cm2", canvasArea);
        Add("ocupacion_vistas_pct", canvasArea > 0 ? 100.0 * viewsArea / canvasArea : 0);
        Add("densidad_anotaciones_pct", canvasArea > 0 ? 100.0 * textArea / canvasArea : 0);
        Add("espacio_negativo_pct", canvasArea > 0
            ? Math.Max(0, 100.0 - 100.0 * (viewsArea + textArea) / canvasArea) : 0);

        // ── Leaders (radios/⌀: distancia ancla→texto, la misma noción que LayoutMetrics) ──────
        var leaderLengths = new List<double>();
        foreach (var d in dims)
        {
            if (d.Kind is not (DimensionKind.Radius or DimensionKind.Diameter)) continue;
            if (d.TextBox is not LayoutBox box || d.Anchors.Count == 0) continue;
            leaderLengths.Add(d.Anchors.Min(a => Distance(Center(box), a)));
        }
        var leaders = LayoutMetrics.Leaders(leaderLengths);
        Add("leader_n", leaders.Count);
        Add("leader_media_mm", leaders.AverageLengthCm * CmToMm);
        Add("leader_max_mm", leaders.MaxLengthCm * CmToMm);
        Add("leader_larga_pct", leaders.Count > 0
            ? 100.0 * leaderLengths.Count(l => l > s.LongLeaderCm) / leaders.Count : 0);

        // Cruces APROXIMADOS: intersecciones propias entre los segmentos ancla→texto de las
        // cotas. No es el recuento exacto del QA (que ve la geometría real dibujada), pero es
        // computable de forma idéntica en un plano de referencia — que es lo que exige comparar.
        Add("cruces_leader_aprox", CountCrossings(dims));

        // ── Separaciones tipográficas ────────────────────────────────────────────
        Add("solapes_texto", CountOverlaps(textBoxes));
        Add("separacion_min_mm", MinGap(textBoxes) * CmToMm);
        Add("separacion_vecino_media_mm", MeanNearestNeighbor(textBoxes) * CmToMm);
        Add("alineacion_pct", 100.0 * LayoutMetrics.AlignedFraction(textBoxes, s.AlignmentToleranceCm));

        // ── Cercanía cota ↔ vista propietaria ────────────────────────────────────
        var toView = new List<double>();
        var byIndex = views.ToDictionary(v => v.Index);
        foreach (var d in dims)
            if (d.TextBox is LayoutBox box && d.OwnerViewIndex >= 0 && byIndex.TryGetValue(d.OwnerViewIndex, out var v))
                toView.Add(BoxGap(box, v.Bounds));
        Add("texto_a_vista_media_mm", (toView.Count > 0 ? toView.Average() : 0) * CmToMm);
        Add("texto_a_vista_max_mm", (toView.Count > 0 ? toView.Max() : 0) * CmToMm);

        // ── Métricas visuales (Fase 9) ───────────────────────────────────────────
        AddVisualMetrics(Add, canvas, views, textBoxes);

        // ── Métricas de POSICIÓN (plan_evolucion2 F7, 55ª-56ª): dónde vive cada cosa — el
        // material con el que PatternAdvisor puede descubrir patrones de DISTRIBUCIÓN por
        // familia ("detalle arriba-derecha", "radiales a la derecha", "cotas por debajo").
        AddPositionMetrics(Add, canvas, views, dims);

        // ── Presión visual local (plan_calidad.md F2/F3): el mapa de calor unificado ─────────
        // Los "segmentos" son los ancla→texto de TODAS las cotas (la única geometría de cota
        // disponible en un snapshot — idéntica en generados y referencias, que es lo que exige
        // comparar). presion_max = el pico local que el plan quiere minimizar.
        AddPressureMetrics(Add, canvas, views, dims, textBoxes, s);

        // ── ADN de acotación (siguientes.txt): CRITERIO, no presentación — cadenas, grupos
        // desde referencia común y direcciones. Peso 0 en SimilarityWeights (no puntúan en el
        // coste vigente); al regenerar la biblioteca (A2) los 227 del delineante lo ganan.
        var dna = Dimensioning.DimensioningDnaExtractor.Extract(snapshot);
        Add("adn_cadenas", dna.ChainCount);
        Add("adn_lineales_encadenadas_pct", dna.ChainedLinearPct);
        Add("adn_grupos_referencia", dna.BaselineGroupCount);
        Add("adn_direccion_horizontal_pct", dna.HorizontalPct);
        Add("adn_direccion_vertical_pct", dna.VerticalPct);
        // ADN espacial (F1e-5, 86ª-sexies): dónde coloca los textos — mismo contrato (peso 0).
        Add("adn_texto_debajo_pct", dna.BelowViewPct);
        Add("adn_texto_derecha_pct", dna.RightOfViewPct);
        Add("adn_radiales_derecha_pct", dna.RadialsRightPct);

        // ── Firma de DECISIÓN (PLAN_EVOLUCION_DELINEANTE_VIRTUAL F1/F9): los ejes que el ADN no
        // cubre — orden (envolvente fuera), agrupación (valores repetidos) y vistas (radiales en
        // detalle). Mismo contrato que adn_* (peso 0): al regenerar la biblioteca (A2) los 227
        // ganan su firma y el comparador de decisiones (F10) tiene lado de referencia real.
        var firma = Draftsman.DecisionSignatureExtractor.Extract(snapshot);
        Add("decision_envolvente_fuera_pct", firma.EnvelopeOutsidePct);
        Add("decision_valores_repetidos_pct", firma.RepeatedValuePct);
        Add("decision_grupos_repetidos", firma.RepeatedValueGroups);
        Add("decision_radiales_en_detalle_pct", firma.RadialsInDetailPct);
        // Semántica (87ª): SOLO si el snapshot trae texto de cota — ausente ≠ 0.
        if (firma.ToleratedPct is double toleradas) Add("decision_toleradas_pct", toleradas);
        if (firma.ThreadPct is double roscas) Add("decision_roscas_pct", roscas);

        // ── Firma de DOCUMENTO (PLAN_ACCION Fase 1/4): la dimensión de VISTAS. Mismo contrato
        // (peso 0): al regenerar la biblioteca los 227 la ganan y el Document Similarity (F11)
        // tiene lado de referencia real.
        var df = Drafting.DocumentFingerprintExtractor.Extract(snapshot);
        Add("document_vistas", df.ViewCount);
        Add("document_iso_count", df.IsoCount);
        Add("document_vista_principal_pct", df.MainViewAreaPct);
        Add("document_ocupacion_pct", df.SheetOccupationPct);
        Add("document_balance_h_pct", df.HorizontalBalancePct);
        Add("document_balance_v_pct", df.VerticalBalancePct);
        Add("document_escala_modal", df.ScaleModal);
        Add("document_seccion_count", df.SectionCount); // real desde C2/E7 (lector tipifica secciones)

        return new FeatureVector(m);
    }

    // Posiciones en % del lienzo (50 = centro; neutro cuando el rasgo no existe — un plano sin
    // detalles no debe puntuar como "detalle en la esquina 0,0").
    private static void AddPositionMetrics(
        Action<string, double> add, LayoutBox? canvas,
        IReadOnlyList<ViewInfo> views, IReadOnlyList<DimensionInfo> dims)
    {
        if (canvas is not LayoutBox c || c.Width <= 0 || c.Height <= 0)
        {
            add("detalle_x_pct", 50);
            add("detalle_y_pct", 50);
            add("radiales_derecha_pct", 50);
            add("cotas_inferiores_pct", 50);
            return;
        }

        // Centro medio de las vistas de DETALLE, en % de hoja (el patrón "detalle siempre
        // arriba-derecha" de una familia se vuelve medible: y_pct alto + x_pct alto).
        var details = views.Where(v => v.Kind == ViewKind.Detail).ToList();
        add("detalle_x_pct", details.Count > 0
            ? 100.0 * (details.Average(v => Center(v.Bounds).X) - c.MinX) / c.Width : 50);
        add("detalle_y_pct", details.Count > 0
            ? 100.0 * (details.Average(v => Center(v.Bounds).Y) - c.MinY) / c.Height : 50);

        // % de radios/⌀ cuyo texto queda a la DERECHA del centro de su vista propietaria
        // ("diámetros fuera / a un lado" de bridas y ejes).
        var byIndex = views.ToDictionary(v => v.Index);
        var radialRight = 0;
        var radialTotal = 0;
        foreach (var d in dims)
        {
            if (d.Kind is not (DimensionKind.Radius or DimensionKind.Diameter)) continue;
            if (d.TextBox is not LayoutBox box || !byIndex.TryGetValue(d.OwnerViewIndex, out var v)) continue;
            radialTotal++;
            if (Center(box).X >= Center(v.Bounds).X) radialRight++;
        }
        add("radiales_derecha_pct", radialTotal > 0 ? 100.0 * radialRight / radialTotal : 50);

        // % de textos de cota por DEBAJO del ecuador de la hoja ("cotas longitudinales
        // inferiores" de los ejes del delineante).
        var below = 0;
        var texts = 0;
        var midY = (c.MinY + c.MaxY) / 2.0;
        foreach (var d in dims)
        {
            if (d.TextBox is not LayoutBox box) continue;
            texts++;
            if (Center(box).Y < midY) below++;
        }
        add("cotas_inferiores_pct", texts > 0 ? 100.0 * below / texts : 50);
    }

    private static void AddPressureMetrics(
        Action<string, double> add, LayoutBox? canvas, IReadOnlyList<ViewInfo> views,
        IReadOnlyList<DimensionInfo> dims, List<LayoutBox> textBoxes, FeatureExtractionSettings s)
    {
        if (canvas is not LayoutBox c || c.Width <= 0 || c.Height <= 0)
        {
            add("presion_max", 0);
            add("presion_media", 0);
            add("celdas_calientes_pct", 0);
            add("entropia_espacial_pct", 100);
            add("contraste_zonas_pct", 0);
            return;
        }

        var segments = new List<LayoutSegment>();
        foreach (var d in dims)
        {
            if (d.TextBox is not LayoutBox box || d.Anchors.Count == 0) continue;
            var text = Center(box);
            var anchor = d.Anchors.OrderBy(a => Distance(text, a)).First();
            if (Distance(text, anchor) > 1e-9)
                segments.Add(new LayoutSegment(anchor.X, anchor.Y, text.X, text.Y));
        }

        var heat = SheetHeatMap.Build(
            c, s.HeatMapCellCm,
            views.Select(v => v.Bounds).ToList(), textBoxes, segments);

        add("presion_max", heat.PeakPressure);
        add("presion_media", heat.MeanPressure);
        add("celdas_calientes_pct", 100.0 * heat.HotCellFraction(s.HotCellPressure));
        // Perceptuales de campo (plan_evolucion2 F8): reparto y picos de la tinta.
        add("entropia_espacial_pct", 100.0 * heat.SpatialEntropy());
        add("contraste_zonas_pct", 100.0 * heat.ZoneContrast());
    }

    // Centro de masas visual, equilibrio y reparto por cuadrantes, homogeneidad, dispersión y
    // margen al borde: lo que un delineante llama "equilibrio del plano", cuantificado sobre la
    // masa de anotación (cajas de texto ponderadas por área) y las vistas.
    private static void AddVisualMetrics(
        Action<string, double> add, LayoutBox? canvas,
        IReadOnlyList<ViewInfo> views, List<LayoutBox> textBoxes)
    {
        var masses = new List<(Point2D C, double A)>();
        foreach (var v in views) masses.Add((Center(v.Bounds), v.Bounds.Width * v.Bounds.Height));
        foreach (var b in textBoxes) masses.Add((Center(b), b.Width * b.Height));
        var total = masses.Sum(p => p.A);

        if (canvas is not LayoutBox c || c.Width <= 0 || c.Height <= 0 || total <= 0)
        {
            add("centro_masa_x_pct", 50);
            add("centro_masa_y_pct", 50);
            add("equilibrio_horizontal_pct", 100);
            add("equilibrio_vertical_pct", 100);
            add("cuadrante_no_pct", 0);
            add("cuadrante_ne_pct", 0);
            add("cuadrante_so_pct", 0);
            add("cuadrante_se_pct", 0);
            add("homogeneidad_cuadrantes_pct", 100);
            add("dispersion_cotas_mm", 0);
            add("margen_borde_min_mm", 0);
            return;
        }

        var cx = masses.Sum(p => p.C.X * p.A) / total;
        var cy = masses.Sum(p => p.C.Y * p.A) / total;
        add("centro_masa_x_pct", 100.0 * (cx - c.MinX) / c.Width);
        add("centro_masa_y_pct", 100.0 * (cy - c.MinY) / c.Height);

        var midX = (c.MinX + c.MaxX) / 2.0;
        var midY = (c.MinY + c.MaxY) / 2.0;
        var left = masses.Where(p => p.C.X < midX).Sum(p => p.A);
        var bottom = masses.Where(p => p.C.Y < midY).Sum(p => p.A);
        add("equilibrio_horizontal_pct", 100.0 * (1.0 - Math.Abs(left - (total - left)) / total));
        add("equilibrio_vertical_pct", 100.0 * (1.0 - Math.Abs(bottom - (total - bottom)) / total));

        // Cuadrantes en orden de lectura: NO (arriba-izquierda), NE, SO, SE.
        double no = 0, ne = 0, so = 0, se = 0;
        foreach (var (p, a) in masses)
        {
            if (p.Y >= midY) { if (p.X < midX) no += a; else ne += a; }
            else             { if (p.X < midX) so += a; else se += a; }
        }
        add("cuadrante_no_pct", 100.0 * no / total);
        add("cuadrante_ne_pct", 100.0 * ne / total);
        add("cuadrante_so_pct", 100.0 * so / total);
        add("cuadrante_se_pct", 100.0 * se / total);

        // Homogeneidad: desviación estándar de los 4 repartos, normalizada a su máximo posible
        // (todo en un cuadrante → std = √3/4 de la masa) — 100 = reparto perfecto, 0 = un rincón.
        var shares = new[] { no / total, ne / total, so / total, se / total };
        var mean = shares.Average();
        var std = Math.Sqrt(shares.Sum(x => (x - mean) * (x - mean)) / shares.Length);
        add("homogeneidad_cuadrantes_pct", 100.0 * (1.0 - std / (Math.Sqrt(3) / 4.0)));

        // Dispersión de los TEXTOS respecto a su centroide (mm): mide si las cotas forman un
        // enjambre compacto o se desperdigan por la hoja.
        if (textBoxes.Count > 1)
        {
            var tc = new Point2D(textBoxes.Average(b => Center(b).X), textBoxes.Average(b => Center(b).Y));
            add("dispersion_cotas_mm", CmToMm * Math.Sqrt(
                textBoxes.Sum(b => Sq(Distance(Center(b), tc))) / textBoxes.Count));
        }
        else add("dispersion_cotas_mm", 0);

        // Margen mínimo texto→borde: 0 también cuando un texto se SALE (fuera de hoja es un
        // defecto que el QA ya penaliza; aquí solo importa "cuánto aire queda").
        var margin = double.MaxValue;
        foreach (var b in textBoxes)
        {
            var inside = Math.Min(
                Math.Min(b.MinX - c.MinX, c.MaxX - b.MaxX),
                Math.Min(b.MinY - c.MinY, c.MaxY - b.MaxY));
            margin = Math.Min(margin, Math.Max(0, inside));
        }
        add("margen_borde_min_mm", (textBoxes.Count > 0 ? margin : 0) * CmToMm);
    }

    // ── Geometría auxiliar (pura, sin estado) ────────────────────────────────────
    private static Point2D Center(in LayoutBox b) => new((b.MinX + b.MaxX) / 2.0, (b.MinY + b.MaxY) / 2.0);
    private static double Sq(double x) => x * x;
    private static double Distance(Point2D a, Point2D b) => Math.Sqrt(Sq(a.X - b.X) + Sq(a.Y - b.Y));

    /// <summary>Separación entre dos cajas (0 si se tocan o solapan).</summary>
    private static double BoxGap(in LayoutBox a, in LayoutBox b)
    {
        var dx = Math.Max(0, Math.Max(a.MinX - b.MaxX, b.MinX - a.MaxX));
        var dy = Math.Max(0, Math.Max(a.MinY - b.MaxY, b.MinY - a.MaxY));
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static LayoutBox? Envelope(IReadOnlyList<ViewInfo> views, IReadOnlyList<DimensionInfo> dims)
    {
        var boxes = views.Select(v => v.Bounds)
            .Concat(dims.Where(d => d.TextBox != null).Select(d => d.TextBox!.Value))
            .ToList();
        if (boxes.Count == 0) return null;
        return new LayoutBox(
            boxes.Min(b => b.MinX), boxes.Max(b => b.MaxX),
            boxes.Min(b => b.MinY), boxes.Max(b => b.MaxY));
    }

    private static int CountOverlaps(List<LayoutBox> boxes)
    {
        var overlaps = 0;
        for (var i = 0; i < boxes.Count; i++)
            for (var j = i + 1; j < boxes.Count; j++)
                if (boxes[i].IntersectsInflated(boxes[j], 0)) overlaps++;
        return overlaps;
    }

    // Separación mínima entre cajas de texto NO solapadas (cm). Con <2 cajas o todas solapadas
    // entre sí no hay separación que medir → 0.
    private static double MinGap(List<LayoutBox> boxes)
    {
        var min = double.MaxValue;
        for (var i = 0; i < boxes.Count; i++)
            for (var j = i + 1; j < boxes.Count; j++)
            {
                var gap = BoxGap(boxes[i], boxes[j]);
                if (gap > 0 && gap < min) min = gap;
            }
        return min == double.MaxValue ? 0 : min;
    }

    private static double MeanNearestNeighbor(List<LayoutBox> boxes)
    {
        if (boxes.Count < 2) return 0;
        var total = 0.0;
        for (var i = 0; i < boxes.Count; i++)
        {
            var nearest = double.MaxValue;
            for (var j = 0; j < boxes.Count; j++)
            {
                if (i == j) continue;
                nearest = Math.Min(nearest, Distance(Center(boxes[i]), Center(boxes[j])));
            }
            total += nearest;
        }
        return total / boxes.Count;
    }

    // Intersecciones PROPIAS entre los segmentos ancla-más-cercana→centro-de-texto de cada cota.
    // Tocarse en un extremo compartido no cuenta (dos cotas del mismo agujero comparten ancla
    // legítimamente).
    private static int CountCrossings(IReadOnlyList<DimensionInfo> dims)
    {
        var segments = new List<(Point2D A, Point2D B)>();
        foreach (var d in dims)
        {
            if (d.TextBox is not LayoutBox box || d.Anchors.Count == 0) continue;
            var text = Center(box);
            var anchor = d.Anchors.OrderBy(a => Distance(text, a)).First();
            if (Distance(text, anchor) > 1e-9) segments.Add((anchor, text));
        }

        var crossings = 0;
        for (var i = 0; i < segments.Count; i++)
            for (var j = i + 1; j < segments.Count; j++)
                if (ProperlyIntersect(segments[i], segments[j])) crossings++;
        return crossings;
    }

    private static bool ProperlyIntersect((Point2D A, Point2D B) s, (Point2D A, Point2D B) t)
    {
        var d1 = Cross(t.A, t.B, s.A);
        var d2 = Cross(t.A, t.B, s.B);
        var d3 = Cross(s.A, s.B, t.A);
        var d4 = Cross(s.A, s.B, t.B);
        return ((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) &&
               ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0));
    }

    private static double Cross(Point2D o, Point2D a, Point2D b) =>
        (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
}
