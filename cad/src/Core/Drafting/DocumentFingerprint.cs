using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Drafting;

/// <summary>
/// FIRMA DE DOCUMENTO de una hoja (PLAN_ACCION_EVOLUCION_DELINEANTE_VIRTUAL.md Fase 1/4 —
/// «Document Mining»): cómo el delineante ORGANIZA el documento, no cómo acota. Nº de vistas y su
/// reparto por tipo, si hay isométrica, cuál es la vista principal, escala predominante, cuánto
/// ocupa la hoja y cómo se equilibra. Complementa a <see cref="DecisionSignature"/> (que captura
/// la dimensión de COTAS): esta captura la dimensión de VISTAS. Idéntica para plano generado y del
/// delineante — sale del <see cref="SheetSnapshot"/>.
/// </summary>
public sealed record DocumentFingerprint(
    int ViewCount,
    int OrthoCount,
    int DetailCount,
    int IsoCount,
    int SectionCount,            // real desde C2/E7 (el lector tipifica kSectionDrawingViewType)
    bool HasIsometric,
    double MainViewAreaPct,      // % del área de vistas que ocupa la vista mayor (vista principal)
    double SheetOccupationPct,   // área de vistas / área de hoja
    double HorizontalBalancePct, // % del área de vistas en la mitad izquierda (50 = equilibrado)
    double VerticalBalancePct,   // % del área de vistas en la mitad inferior (50 = equilibrado)
    double ScaleModal,           // escala más frecuente entre las vistas
    // ── TABLAS (92ª-ter, D7) — OPCIONALES: los JSON anteriores no las llevan (0/null, como
    // antes). Capturan qué tablas hay, DÓNDE (tipo@zona de la rejilla 3×3) y con qué columnas.
    int TableCount = 0,
    IReadOnlyList<string>? TableSignatures = null,  // p.ej. ["partslist@inf-der"]
    IReadOnlyList<string>? TableColumns = null,     // títulos de columna (la información)
    bool TablesOverlapViews = false,
    // ── GLOBOS (92ª-nonies, D7b) — NULLABLE, no 0: null = el lector no lo trajo (todos los
    // decisions.json anteriores), 0 = medido y no hay. Es la señal que separa DESPIECE
    // (identifica con globos) de CONJUNTO ACOTADO (posiciona con cotas); la tabla no lo hace.
    int? BalloonCount = null,
    // ── 🧭 ORIENTACIONES DE LAS ORTOGONALES (99ª, paso 1) — NULLABLE: null = JSON anterior o
    // lector sin la señal. Ordenadas y con duplicados conservados (dos vistas Front son
    // información). Es el dato que hace comparable la COMPOSICIÓN y no solo el recuento: el eje
    // `vistas` daba 100 % con Lateral↔Superior intercambiadas (Fijacion 80, A/B de taladros 98ª).
    // De momento SOLO SE PERSISTE (observación) — ningún juez la consume ni puntúa.
    IReadOnlyList<string>? OrthoOrientations = null)
{
    public string Summary() =>
        $"{ViewCount} vista(s) ({OrthoCount} orto, {DetailCount} detalle, {IsoCount} iso" +
        (SectionCount > 0 ? $", {SectionCount} sección" : "") + "); " +
        $"vista principal {MainViewAreaPct:0}% del área; ocupación hoja {SheetOccupationPct:0}%; " +
        $"balance {HorizontalBalancePct:0}% H / {VerticalBalancePct:0}% V; escala {ScaleModal:0.###}" +
        (TableCount > 0 ? $"; {TableCount} tabla(s) [{string.Join(", ", TableSignatures ?? Array.Empty<string>())}]" : "") +
        (BalloonCount is int g ? $"; {g} globo(s)" : "");
}

/// <summary>
/// Extractor de la firma de documento (Fase 1). Puro y determinista; única entrada el
/// <see cref="SheetSnapshot"/>. La ISOMÉTRICA se detecta por <see cref="ViewKind.Iso"/> (real
/// desde C2/E7: el lector la tipifica por la cámara) con respaldo por NOMBRE (snapshots/vectores
/// anteriores). Las SECCIONES se tipifican en el snapshot desde C2/E7
/// (<see cref="ViewKind.Section"/>). El resto (ocupación, balance, vista principal, escala) es
/// geométrico exacto.
/// </summary>
public static class DocumentFingerprintExtractor
{
    public static DocumentFingerprint Extract(SheetSnapshot snapshot)
    {
        var views = snapshot.Views;
        if (views.Count == 0)
            return new DocumentFingerprint(0, 0, 0, 0, 0, false, 0, 0, 50, 50, 0);

        var iso = views.Count(v => v.Kind == ViewKind.Iso || LooksIsometric(v.Name));
        var areas = views.Select(v => Math.Max(0, v.Bounds.Width) * Math.Max(0, v.Bounds.Height)).ToList();
        var totalViewArea = areas.Sum();
        var mainArea = areas.Count > 0 ? areas.Max() : 0;

        // Ocupación: área de vistas / área de hoja (borde si lo hay, si no la envolvente de vistas).
        double sheetArea;
        if (snapshot.Sheet.Border is LayoutBox border && border.Width > 0 && border.Height > 0)
            sheetArea = border.Width * border.Height;
        else
        {
            var minX = views.Min(v => v.Bounds.MinX); var maxX = views.Max(v => v.Bounds.MaxX);
            var minY = views.Min(v => v.Bounds.MinY); var maxY = views.Max(v => v.Bounds.MaxY);
            sheetArea = Math.Max(1e-9, (maxX - minX) * (maxY - minY));
        }

        // Balance: fracción del área de vistas a un lado del centro de la hoja/envolvente.
        double cx, cy;
        if (snapshot.Sheet.Border is LayoutBox b2)
        { cx = (b2.MinX + b2.MaxX) / 2; cy = (b2.MinY + b2.MaxY) / 2; }
        else
        { cx = views.Average(v => (v.Bounds.MinX + v.Bounds.MaxX) / 2); cy = views.Average(v => (v.Bounds.MinY + v.Bounds.MaxY) / 2); }

        double leftArea = 0, bottomArea = 0;
        for (var i = 0; i < views.Count; i++)
        {
            var vcx = (views[i].Bounds.MinX + views[i].Bounds.MaxX) / 2;
            var vcy = (views[i].Bounds.MinY + views[i].Bounds.MaxY) / 2;
            if (vcx <= cx) leftArea += areas[i];
            if (vcy <= cy) bottomArea += areas[i];
        }

        // TABLAS (D7): tipo@zona + columnas. Con la lista RICA (`Sheet.Tables`) sale entera; con
        // snapshots antiguos (solo cajas) se degrada a `custom@zona` sin columnas — nunca miente.
        var tablas = snapshot.Sheet.Tables ??
            snapshot.Sheet.TableBoxes.Select(b => new TableInfo(TableKind.Custom, b, Array.Empty<string>(), 0)).ToList();
        var viewBoxes = views.Select(v => v.Bounds).ToList();
        var placements = tablas
            .Select(t => Pke.TablePlacementClassifier.Classify(t, snapshot.Sheet.Border, snapshot.Sheet.TitleBlock, viewBoxes))
            .ToList();

        return new DocumentFingerprint(
            ViewCount: views.Count,
            OrthoCount: views.Count(v => v.Kind == ViewKind.Ortho),
            DetailCount: views.Count(v => v.Kind == ViewKind.Detail),
            IsoCount: iso,
            SectionCount: views.Count(v => v.Kind == ViewKind.Section),
            HasIsometric: iso > 0,
            MainViewAreaPct: totalViewArea > 0 ? 100.0 * mainArea / totalViewArea : 0,
            SheetOccupationPct: 100.0 * Math.Min(totalViewArea, sheetArea) / sheetArea,
            HorizontalBalancePct: totalViewArea > 0 ? 100.0 * leftArea / totalViewArea : 50,
            VerticalBalancePct: totalViewArea > 0 ? 100.0 * bottomArea / totalViewArea : 50,
            ScaleModal: Modal(views.Select(v => v.Scale).Where(s => s > 0).ToList()),
            TableCount: tablas.Count,
            TableSignatures: placements.Select(p => p.Signature).ToList(),
            TableColumns: tablas.SelectMany(t => t.Columns).Where(c => !string.IsNullOrWhiteSpace(c))
                                .Select(c => c.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            TablesOverlapViews: placements.Any(p => p.OverlapsViews),
            BalloonCount: snapshot.Sheet.BalloonCount,   // D7b: null si el lector no lo trajo
            // 🧭 99ª: null si NINGUNA ortogonal trae orientación (snapshot viejo); si alguna la
            // trae, lista ordenada — el orden es el vocabulario, no la posición en hoja.
            OrthoOrientations: views.Any(v => v.Kind == ViewKind.Ortho && v.Orientation != null)
                ? views.Where(v => v.Kind == ViewKind.Ortho && v.Orientation != null)
                       .Select(v => v.Orientation!).OrderBy(o => o, StringComparer.Ordinal).ToList()
                : null);
    }

    private static bool LooksIsometric(string? name) =>
        !string.IsNullOrEmpty(name) &&
        (name.Contains("iso", StringComparison.OrdinalIgnoreCase) ||
         name.Contains("isom", StringComparison.OrdinalIgnoreCase));

    private static double Modal(IReadOnlyList<double> values) =>
        values.Count == 0 ? 0 :
        values.GroupBy(v => Math.Round(v, 4)).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;

    /// <summary>Reconstruye desde un vector persistido (claves <c>document_*</c>). Null si el
    /// vector no las lleva (biblioteca anterior a este plan) — nunca firma vacía.</summary>
    public static DocumentFingerprint? FromVector(FeatureVector vector)
    {
        if (!vector.TryGet("document_vistas", out var vistas) ||
            !vector.TryGet("document_iso_count", out var isoC) ||
            !vector.TryGet("document_vista_principal_pct", out var mainPct) ||
            !vector.TryGet("document_ocupacion_pct", out var ocup) ||
            !vector.TryGet("document_balance_h_pct", out var balH) ||
            !vector.TryGet("document_balance_v_pct", out var balV) ||
            !vector.TryGet("document_escala_modal", out var escala) ||
            !vector.TryGet("vistas_orto", out var orto) ||
            !vector.TryGet("vistas_detalle", out var detalle))
            return null;

        // Clave nueva de C2/E7 — OPCIONAL: una biblioteca anterior no la lleva (0, como antes).
        var secciones = vector.TryGet("document_seccion_count", out var secC) ? (int)secC : 0;

        return new DocumentFingerprint(
            ViewCount: (int)vistas, OrthoCount: (int)orto, DetailCount: (int)detalle,
            IsoCount: (int)isoC, SectionCount: secciones, HasIsometric: isoC > 0,
            MainViewAreaPct: mainPct, SheetOccupationPct: ocup,
            HorizontalBalancePct: balH, VerticalBalancePct: balV, ScaleModal: escala);
    }
}
