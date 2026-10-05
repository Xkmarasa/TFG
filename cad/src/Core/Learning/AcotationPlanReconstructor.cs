using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Learning;

/// <summary>
/// RECONSTRUCTOR del plan de acotación (Profesor P2, v1): de un <see cref="DraftingDecisionSet"/>
/// (idéntico para plano generado y del delineante) al <see cref="AcotationPlan"/> — el plan
/// mental, no las cotas. Puro y determinista. Señales y sus límites, documentados:
///  · Vista principal = la que CONCENTRA las decisiones (proxy; el fingerprint da el área, pero
///    no el nombre — se prefiere la señal de acotación, que es lo que este plan captura).
///  · Datums = moda 1ª/2ª de <c>ReferenceGeometry</c> (datum v1 posicional; el REAL llega con
///    F24). Sin señal → null, jamás se inventa.
///  · Iso/sección/detalle = fingerprint (PRECISO desde C2/E7) con respaldo en los ViewKind de
///    las decisiones (JSON antiguos sin fingerprint).
///  · Esquema = firma (cadenas/baseline) — misma señal que el DimensioningDna.
///  · Vistas estándar NO usadas = catálogo del generador contra nombres normalizados
///    (heurístico: el delineante puede nombrar distinto; señal débil por diseño).
/// </summary>
public static class AcotationPlanReconstructor
{
    /// <summary>Catálogo de vistas estándar del generador (rejilla de pieza + planta).</summary>
    public static readonly IReadOnlyList<string> StandardViewCatalog =
        new[] { "Frontal", "Superior", "Lateral", "Planta", "Trasera" };

    public static AcotationPlan Reconstruct(DraftingDecisionSet set)
    {
        var decisions = set.Decisions;

        // ── Vistas usadas, ordenadas por concentración de decisiones (desc, desempate por nombre) ──
        var byView = decisions
            .Where(d => !string.IsNullOrEmpty(d.ViewName))
            .GroupBy(d => d.ViewName)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var usedNames = byView.Select(g => g.Key).ToList();
        var mainView = usedNames.Count > 0 ? usedNames[0] : null;

        // ── Señales negativas (heurístico documentado) ──
        var unusedStandard = StandardViewCatalog
            .Where(std => !usedNames.Any(u => Normalize(u).Contains(Normalize(std))))
            .ToList();

        // ── Composición: fingerprint (C2/E7) con respaldo en los ViewKind de las decisiones ──
        var doc = set.Document;
        var usesIso = doc?.HasIsometric ?? decisions.Any(d => d.ViewKind == ViewKind.Iso);
        var usesSection = (doc?.SectionCount ?? 0) > 0 || decisions.Any(d => d.ViewKind == ViewKind.Section);
        var usesDetail = (doc?.DetailCount ?? 0) > 0 || decisions.Any(d => d.ViewKind == ViewKind.Detail);

        // ── Datums: moda 1ª/2ª de ReferenceGeometry (solo señal declarada) ──
        var datums = decisions
            .Where(d => !string.IsNullOrEmpty(d.ReferenceGeometry))
            .GroupBy(d => d.ReferenceGeometry!)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => g.Key)
            .ToList();

        // ── Esquema desde la firma ──
        var sig = set.Signature;
        var scheme = (sig.ChainedLinearPct > 0, sig.BaselineGroupCount > 0) switch
        {
            (true, true) => AcotationScheme.Mixed,
            (true, false) => AcotationScheme.Chain,
            (false, true) => AcotationScheme.Baseline,
            _ => AcotationScheme.None,
        };

        return new AcotationPlan(
            MainViewName: mainView,
            UsedViewNames: usedNames,
            UnusedStandardViews: unusedStandard,
            UsesIso: usesIso,
            UsesSection: usesSection,
            UsesDetail: usesDetail,
            PrimaryDatum: datums.Count > 0 ? datums[0] : null,
            SecondaryDatum: datums.Count > 1 ? datums[1] : null,
            Scheme: scheme,
            DetailDimensionPct: sig.DetailDimensionPct);
    }

    /// <summary>Clase v1 desde el mismo decision set (contexto observable + familia externa).</summary>
    public static PieceClass DescribeClass(string family, DraftingDecisionSet set)
    {
        var doc = set.Document;
        var viewCount = doc?.ViewCount
            ?? set.Decisions.Where(d => !string.IsNullOrEmpty(d.ViewName)).Select(d => d.ViewName).Distinct().Count();
        return new PieceClass(
            Family: family ?? "",
            ModelExtension: set.ModelExtension,
            DimensionCount: set.Decisions.Count,
            ViewCount: viewCount,
            DetailCount: doc?.DetailCount ?? set.Decisions.Count(d => d.ViewKind == ViewKind.Detail) ,
            SectionCount: doc?.SectionCount ?? 0,
            IsoCount: doc?.IsoCount ?? 0);
    }

    private static string Normalize(string s)
    {
        var formD = s.Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(formD.Length);
        foreach (var c in formD)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                != System.Globalization.UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }
}
