using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Pke;

// ─────────────────────────────────────────────────────────────────────────────
//  PKE v3/D7 (92ª-ter, orden del usuario) — CONOCIMIENTO DE TABLAS: qué tablas
//  aparecen en el plano, DÓNDE se colocan respecto a las figuras (vistas) y con
//  QUÉ INFORMACIÓN están detalladas (columnas). La referencia buena son los 227
//  planos del delineante. Puro: la geometría viene del SheetSnapshot.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>D7 — la COLOCACIÓN canónica de una tabla en la hoja: zona (rejilla 3×3 sobre el
/// borde) + relación con las figuras y el cajetín. Vocabulario cerrado — es lo minable.</summary>
public static class TableZone
{
    public const string SupIzq = "sup-izq";
    public const string SupCentro = "sup-centro";
    public const string SupDer = "sup-der";
    public const string MedIzq = "med-izq";
    public const string MedCentro = "med-centro";
    public const string MedDer = "med-der";
    public const string InfIzq = "inf-izq";
    public const string InfCentro = "inf-centro";
    public const string InfDer = "inf-der";
    public const string SinBorde = "sin-borde"; // la plantilla no expone borde: zona no calculable
}

/// <summary>D7 — dónde está una tabla y cómo se relaciona con lo demás.</summary>
public sealed record TablePlacement(
    TableKind Kind,
    string Zone,
    bool OverlapsViews,      // ¿pisa el área de las figuras? (el delineante evita pisarlas)
    bool AboveTitleBlock,    // el clásico: BOM creciendo hacia arriba desde el cajetín
    double AreaPctOfSheet)
{
    /// <summary>La firma minable de UNA tabla: «partslist@inf-der». Es lo que se cuenta.</summary>
    public string Signature => $"{Kind.ToString().ToLowerInvariant()}@{Zone}";
}

/// <summary>D7 — clasificación PURA de la colocación (rejilla 3×3 del borde de hoja).</summary>
public static class TablePlacementClassifier
{
    /// <summary>Umbral de la rejilla: los tercios del borde.</summary>
    public static string Zone(LayoutBox table, LayoutBox? border)
    {
        if (border is not { } b || b.Width <= 0 || b.Height <= 0) return TableZone.SinBorde;
        var cx = (table.MinX + table.MaxX) / 2.0;
        var cy = (table.MinY + table.MaxY) / 2.0;
        var fx = (cx - b.MinX) / b.Width;
        var fy = (cy - b.MinY) / b.Height;
        var col = fx < 1.0 / 3 ? "izq" : fx < 2.0 / 3 ? "centro" : "der";
        var row = fy < 1.0 / 3 ? "inf" : fy < 2.0 / 3 ? "med" : "sup";
        return $"{row}-{col}";
    }

    public static TablePlacement Classify(
        TableInfo table, LayoutBox? border, LayoutBox? titleBlock, IReadOnlyList<LayoutBox> viewBoxes)
    {
        var overlaps = viewBoxes.Any(v => Overlaps(table.Box, v));
        var above = titleBlock is { } tb &&
                    table.Box.MinY >= tb.MinY &&                       // no por debajo del cajetín
                    table.Box.MaxX > tb.MinX && table.Box.MinX < tb.MaxX; // solapado en X con él
        double areaPct = 0;
        if (border is { } b && b.Width > 0 && b.Height > 0)
            areaPct = 100.0 * Math.Max(0, table.Box.Width) * Math.Max(0, table.Box.Height) /
                      (b.Width * b.Height);
        return new TablePlacement(table.Kind, Zone(table.Box, border), overlaps, above, areaPct);
    }

    private static bool Overlaps(LayoutBox a, LayoutBox b) =>
        a.MinX < b.MaxX && a.MaxX > b.MinX && a.MinY < b.MaxY && a.MaxY > b.MinY;
}

/// <summary>D7 — la RECETA DE TABLAS de un plano: qué tablas, dónde y con qué columnas.</summary>
public sealed record TableRecipe(
    string PlanoId, string Family, string Level,
    IReadOnlyList<TablePlacement> Placements,
    IReadOnlyList<string> Columns)   // columnas de TODAS sus tablas (dedupe, en orden)
{
    public int TableCount => Placements.Count;

    /// <summary>La forma canónica del uso de tablas: lo que se mina.</summary>
    public string Shape => Placements.Count == 0
        ? "sin-tablas"
        : string.Join("+", Placements.Select(p => p.Signature).OrderBy(s => s, StringComparer.Ordinal));

    public static TableRecipe From(
        string planoId, string family, string level,
        IReadOnlyList<TableInfo> tables, LayoutBox? border, LayoutBox? titleBlock,
        IReadOnlyList<LayoutBox> viewBoxes) =>
        new(planoId, family, level,
            tables.Select(t => TablePlacementClassifier.Classify(t, border, titleBlock, viewBoxes)).ToList(),
            tables.SelectMany(t => t.Columns)
                  .Where(c => !string.IsNullOrWhiteSpace(c))
                  .Select(c => c.Trim())
                  .Distinct(StringComparer.OrdinalIgnoreCase).ToList());
}

/// <summary>D7 — el patrón de tablas de un (familia × nivel): qué tabla se pone, dónde y con
/// qué columnas. La prescripción replicable por el generador.</summary>
public sealed record TableRecipePattern(
    string Family, string Level, int Support,
    string ModalShape, double ShapePct,
    double PctConTabla, double PctPisaVistas,
    IReadOnlyList<string> ZonasFrecuentes,
    IReadOnlyList<string> ColumnasFrecuentes)
{
    public string Prescription =>
        $"[{Family}×{Level}] {ModalShape} ({ShapePct:0}% de {Support}) — " +
        $"con tabla {PctConTabla:0}%, pisa vistas {PctPisaVistas:0}%; " +
        $"zonas: {string.Join(", ", ZonasFrecuentes)}; " +
        $"columnas: {(ColumnasFrecuentes.Count > 0 ? string.Join(" | ", ColumnasFrecuentes) : "(sin señal)")}";
}

/// <summary>D7 — minería de recetas de tablas por (familia × nivel). Mismo listón determinista
/// que las vistas (soporte ≥8): esto no es conocimiento LLM sino medida sobre los 227.</summary>
public static class TableRecipeMiner
{
    public const int MinSupport = ViewRecipeMiner.MinSupport;

    public static IReadOnlyList<TableRecipePattern> Mine(
        IReadOnlyList<TableRecipe> recipes, int minSupport = MinSupport)
    {
        var patterns = new List<TableRecipePattern>();
        foreach (var group in recipes
                     .Where(r => r.Level != PlanoLevel.SinSenal)
                     .GroupBy(r => (r.Family, r.Level))
                     .OrderBy(g => g.Key.Family, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(g => g.Key.Level, StringComparer.OrdinalIgnoreCase))
        {
            var members = group.ToList();
            if (members.Count < minSupport) continue;

            var modal = members.GroupBy(r => r.Shape, StringComparer.Ordinal)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).First();
            var conTabla = members.Count(r => r.TableCount > 0);

            patterns.Add(new TableRecipePattern(
                group.Key.Family, group.Key.Level, members.Count,
                modal.Key, 100.0 * modal.Count() / members.Count,
                100.0 * conTabla / members.Count,
                conTabla == 0 ? 0 : 100.0 * members.Count(r => r.Placements.Any(p => p.OverlapsViews)) / conTabla,
                members.SelectMany(r => r.Placements).GroupBy(p => p.Signature)
                       .OrderByDescending(g => g.Count()).Take(4)
                       .Select(g => $"{g.Key} ×{g.Count()}").ToList(),
                members.SelectMany(r => r.Columns).GroupBy(c => c, StringComparer.OrdinalIgnoreCase)
                       .OrderByDescending(g => g.Count()).Take(8)
                       .Select(g => $"{g.Key} ×{g.Count()}").ToList()));
        }
        return patterns;
    }
}
