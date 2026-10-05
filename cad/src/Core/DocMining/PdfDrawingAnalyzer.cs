namespace InventorDrawingAutomation.Core.DocMining;

/// <summary>Texto posicionado de una página PDF (modelo NEUTRO — lo produce Infrastructure con
/// PdfPig; Core no conoce la librería, como con COM).</summary>
public sealed record PdfTextItem(string Text, double X, double Y);

/// <summary>Segmento de línea vectorial de una página PDF.</summary>
public sealed record PdfLineItem(double X1, double Y1, double X2, double Y2);

/// <summary>Una página PDF en el modelo neutro: tamaño + textos + líneas vectoriales.</summary>
public sealed record PdfPageContent(
    double Width, double Height,
    IReadOnlyList<PdfTextItem> Texts,
    IReadOnlyList<PdfLineItem> Lines);

/// <summary>Lo que un PLANO PDF revela (PDME F5, Technical Drawing Extractor): hojas, clusters de
/// vistas, escalas, secciones, cajetín y normativa. Sin señal → 0/vacío (no se inventa).</summary>
public sealed record PdfDrawingInfo(
    int SheetCount,
    int ViewClusterCount,
    IReadOnlyList<string> Scales,
    IReadOnlyList<string> SectionLabels,
    bool HasTitleBlock,
    IReadOnlyList<string> Standards)
{
    public string Summary() =>
        $"{SheetCount} hoja(s), ~{ViewClusterCount} vista(s), " +
        (Scales.Count > 0 ? $"escala(s) {string.Join(",", Scales)}, " : "") +
        (SectionLabels.Count > 0 ? $"sección(es) {string.Join(",", SectionLabels)}, " : "") +
        (HasTitleBlock ? "con cajetín" : "sin cajetín") +
        (Standards.Count > 0 ? $", normas {string.Join(",", Standards)}" : "");
}

/// <summary>
/// PDF DRAWING ANALYZER (PDME F5/F7, 87ª-septdecies): análisis PURO del plano vectorial — detecta
/// el cajetín (cluster de líneas en la esquina inferior derecha), las VISTAS (celdas densas de una
/// rejilla 8×8 fusionadas por adyacencia), las escalas («1:2»), las secciones («A-A», «SECCIÓN
/// B-B») y la normativa citada. Heurístico honesto v1: densidades y regex, sin OCR — el PDF debe
/// ser vectorial (los escaneados quedan fuera, sin señal).
/// </summary>
public static class PdfDrawingAnalyzer
{
    public static PdfDrawingInfo Analyze(IReadOnlyList<PdfPageContent> pages)
    {
        if (pages.Count == 0)
            return new PdfDrawingInfo(0, 0, Array.Empty<string>(), Array.Empty<string>(), false,
                Array.Empty<string>());

        var scales = new List<string>();
        var sections = new List<string>();
        var hasTitle = false;
        var viewClusters = 0;
        var allText = new List<string>();

        foreach (var page in pages)
        {
            foreach (var t in page.Texts) allText.Add(t.Text);
            var joined = string.Join(" ", page.Texts.Select(t => t.Text));

            scales.AddRange(System.Text.RegularExpressions.Regex
                .Matches(joined, @"\b(\d{1,2})\s*:\s*(\d{1,3})\b").Select(m => $"{m.Groups[1]}:{m.Groups[2]}"));
            sections.AddRange(System.Text.RegularExpressions.Regex
                .Matches(joined, @"\b(?:SECCI[OÓ]N|CORTE)?\s?([A-Z])-\1\b").Select(m => $"{m.Groups[1]}-{m.Groups[1]}"));

            // Cajetín: densidad de líneas en la esquina inferior derecha (40 % ancho × 25 % alto).
            var titleLines = page.Lines.Count(l =>
                Math.Min(l.X1, l.X2) >= page.Width * 0.6 && Math.Max(l.Y1, l.Y2) <= page.Height * 0.25);
            if (titleLines >= 8) hasTitle = true;

            // Vistas: rejilla 8×8; celda densa = ≥12 extremos de línea FUERA de la zona de cajetín;
            // clusters = componentes conexas (4-adyacencia) de celdas densas.
            var grid = new int[8, 8];
            foreach (var l in page.Lines)
            {
                foreach (var (x, y) in new[] { (l.X1, l.Y1), (l.X2, l.Y2) })
                {
                    if (x >= page.Width * 0.6 && y <= page.Height * 0.25) continue; // cajetín fuera
                    var cx = Math.Clamp((int)(x / page.Width * 8), 0, 7);
                    var cy = Math.Clamp((int)(y / page.Height * 8), 0, 7);
                    grid[cx, cy]++;
                }
            }
            var dense = new bool[8, 8];
            for (var i = 0; i < 8; i++) for (var j = 0; j < 8; j++) dense[i, j] = grid[i, j] >= 12;
            var seen = new bool[8, 8];
            for (var i = 0; i < 8; i++)
                for (var j = 0; j < 8; j++)
                {
                    if (!dense[i, j] || seen[i, j]) continue;
                    viewClusters++;
                    var stack = new Stack<(int, int)>();
                    stack.Push((i, j)); seen[i, j] = true;
                    while (stack.Count > 0)
                    {
                        var (a, b) = stack.Pop();
                        foreach (var (da, db) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            var (na, nb) = (a + da, b + db);
                            if (na is >= 0 and < 8 && nb is >= 0 and < 8 && dense[na, nb] && !seen[na, nb])
                            { seen[na, nb] = true; stack.Push((na, nb)); }
                        }
                    }
                }
        }

        var standards = MemorySemanticEngine.Analyze(string.Join(" ", allText)).Standards;
        return new PdfDrawingInfo(
            pages.Count, viewClusters,
            scales.Distinct().OrderBy(s => s, StringComparer.Ordinal).ToList(),
            sections.Distinct().OrderBy(s => s, StringComparer.Ordinal).ToList(),
            hasTitle, standards);
    }
}
