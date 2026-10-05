using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Draftsman;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del Modelo del Delineante (PLAN_EVOLUCION_DELINEANTE_VIRTUAL.md, 87ª): la firma de
/// decisión (Fases 1/9 — extractor sobre snapshot y reconstrucción desde vector) y el comparador
/// de decisiones (Fase 10 — coincidencia porcentual por eje de criterio).
/// </summary>
internal static class DraftsmanModelTests
{
    public static void Run()
    {
        FirmaDesdeSnapshot();
        ComparadorDeDecisiones();
        ReconstruccionDesdeVector();
        SemanticaDesdeTexto();

        Console.WriteLine("Pruebas del Modelo del Delineante (firma + comparador): OK");
    }

    private static DimensionInfo Lin(double value, double x1, double x2, double textY) =>
        new(DimensionKind.Linear, value,
            new LayoutBox((x1 + x2) / 2 - 0.5, (x1 + x2) / 2 + 0.5, textY - 0.2, textY + 0.2),
            new Point2D((x1 + x2) / 2, textY),
            new[] { new Point2D(x1, 0), new Point2D(x2, 0) }, 0);

    private static DimensionInfo Dia(double value, double x, double y, int ownerView) =>
        new(DimensionKind.Diameter, value,
            new LayoutBox(x - 0.5, x + 0.5, y - 0.2, y + 0.2),
            new Point2D(x, y), new[] { new Point2D(x, y) }, ownerView);

    private static SheetSnapshot Hoja(params DimensionInfo[] dims) => new(
        new SheetInfo(new LayoutBox(0, 29.7, 0, 21), null, Array.Empty<LayoutBox>()),
        new List<ViewInfo>
        {
            new(0, "Frontal", ViewKind.Ortho, new LayoutBox(0, 10, 0, 10), 1.0, Array.Empty<CurveInfo>()),
            new(1, "Detalle A", ViewKind.Detail, new LayoutBox(12, 18, 0, 6), 2.0, Array.Empty<CurveInfo>()),
        },
        dims);

    // ── Extractor: los 5 ejes salen de una hoja sintética con señal conocida ─────
    private static void FirmaDesdeSnapshot()
    {
        // Vista 0 (centro Y=5): envolvente 9 en fila exterior (Y=-2, dist 7), parcial 5 más
        // cerca (Y=-1, dist 6) → convención "envolvente fuera" cumplida. Dos ⌀1,8 repetidos en
        // el detalle (vista 1).
        var snapshot = Hoja(
            Lin(9, 0, 9, -2),
            Lin(5, 0, 5, -1),
            Dia(1.8, 13, 1, 1),
            Dia(1.8, 15, 3, 1));

        var firma = DecisionSignatureExtractor.Extract(snapshot);

        if (firma.TotalDimensions != 4 || Math.Abs(firma.LinearPct - 50) > 0.01 ||
            Math.Abs(firma.DiameterPct - 50) > 0.01)
            throw new Exception($"Selección esperada L50/⌀50: {firma.Summary()}");
        if (Math.Abs(firma.EnvelopeOutsidePct - 100) > 0.01)
            throw new Exception($"La envolvente (9) vive en la fila exterior → orden 100%: {firma.EnvelopeOutsidePct}");
        if (firma.RepeatedValueGroups != 1 || Math.Abs(firma.RepeatedValuePct - 50) > 0.01)
            throw new Exception($"Los dos ⌀1,8 debían ser 1 grupo repetido (50% de las cotas): {firma.Summary()}");
        if (Math.Abs(firma.DetailDimensionPct - 50) > 0.01 || Math.Abs(firma.RadialsInDetailPct - 100) > 0.01)
            throw new Exception($"Vistas: 50% en detalle y 100% de radiales en detalle: {firma.Summary()}");
        // Las dos lineales viven en filas distintas (1 cm > 0,8 de tolerancia) → sin cadena.
        if (Math.Abs(firma.ChainedLinearPct) > 0.01 || firma.BaselineGroupCount != 0)
            throw new Exception($"Sin cadenas ni baseline en este escenario: {firma.Summary()}");

        // Sin pares comparables (una sola lineal) el eje de orden queda NEUTRO (50), no 0/100.
        var sinSenal = DecisionSignatureExtractor.Extract(Hoja(Lin(9, 0, 9, -2)));
        if (Math.Abs(sinSenal.EnvelopeOutsidePct - 50) > 0.01)
            throw new Exception($"Sin pares el orden debía ser neutro (50): {sinSenal.EnvelopeOutsidePct}");
    }

    // ── Comparador: idéntico = 100% en todo; una desviación conocida baja SU eje ─
    private static void ComparadorDeDecisiones()
    {
        var firma = DecisionSignatureExtractor.Extract(Hoja(
            Lin(9, 0, 9, -2), Lin(5, 0, 5, -1), Dia(1.8, 13, 1, 1), Dia(1.8, 15, 3, 1)));

        var identico = DecisionComparator.Compare(firma, firma);
        if (Math.Abs(identico.OverallPct - 100) > 0.01 || identico.Axes.Any(a => Math.Abs(a.CoincidencePct - 100) > 0.01))
            throw new Exception($"Firmas idénticas debían coincidir al 100%: {identico.ToText()}");

        // El sistema descarga menos en detalles que el delineante (50% → 30%): cae SOLO "vistas".
        var menosDetalle = firma with { DetailDimensionPct = 30 };
        var comparacion = DecisionComparator.Compare(firma, menosDetalle);
        var vistas = comparacion.Axes.Single(a => a.Axis == "vistas");
        if (Math.Abs(vistas.CoincidencePct - 90) > 0.01)
            throw new Exception($"Vistas debía bajar a 90% (|50−30|/2 ejes): {comparacion.ToText()}");
        if (comparacion.Axes.Where(a => a.Axis != "vistas").Any(a => Math.Abs(a.CoincidencePct - 100) > 0.01))
            throw new Exception($"Solo el eje de vistas debía moverse: {comparacion.ToText()}");
        if (comparacion.OverallPct >= 100 || comparacion.OverallPct <= 90)
            throw new Exception($"La global debía quedar entre 90 y 100: {comparacion.OverallPct}");
    }

    // ── FromVector: reconstrucción desde claves persistidas; sin decision_* → null ──
    private static void ReconstruccionDesdeVector()
    {
        var completo = new FeatureVector(new Dictionary<string, double>
        {
            ["cotas_total"] = 10, ["cotas_lineales"] = 6, ["cotas_diametrales"] = 2,
            ["cotas_radiales"] = 1, ["cotas_angulares"] = 1,
            ["adn_lineales_encadenadas_pct"] = 40, ["adn_grupos_referencia"] = 1,
            ["cotas_en_detalle_pct"] = 20,
            ["decision_envolvente_fuera_pct"] = 80, ["decision_valores_repetidos_pct"] = 30,
            ["decision_grupos_repetidos"] = 2, ["decision_radiales_en_detalle_pct"] = 60,
        });
        var firma = DecisionSignatureExtractor.FromVector(completo);
        if (firma is null)
            throw new Exception("El vector completo debía reconstruir la firma.");
        if (Math.Abs(firma.LinearPct - 60) > 0.01 || firma.RepeatedValueGroups != 2 ||
            Math.Abs(firma.EnvelopeOutsidePct - 80) > 0.01)
            throw new Exception($"Reconstrucción incorrecta: {firma.Summary()}");

        // Biblioteca anterior a la 87ª (sin decision_*): null, jamás una firma vacía.
        var antiguo = new FeatureVector(new Dictionary<string, double>
        {
            ["cotas_total"] = 10, ["cotas_lineales"] = 6, ["cotas_diametrales"] = 2,
            ["cotas_radiales"] = 1, ["cotas_angulares"] = 1,
            ["adn_lineales_encadenadas_pct"] = 40, ["adn_grupos_referencia"] = 1,
            ["cotas_en_detalle_pct"] = 20,
        });
        if (DecisionSignatureExtractor.FromVector(antiguo) is not null)
            throw new Exception("Un vector sin decision_* debía devolver null (sin lado de referencia).");
    }

    // ── Semántica (87ª): toleradas/roscas desde el TEXTO; sin texto → null y eje omitido ──
    private static void SemanticaDesdeTexto()
    {
        // 4 cotas con texto: una tolerada (±), una rosca (M8), dos normales → 25 % / 25 %.
        var conTexto = DecisionSignatureExtractor.Extract(Hoja(
            Lin(9, 0, 9, -2) with { Text = "90 ±0,1" },
            Lin(5, 0, 5, -1) with { Text = "50" },
            Dia(1.8, 13, 1, 1) with { Text = "M8" },
            Dia(1.8, 15, 3, 1) with { Text = "⌀18" }));
        if (conTexto.ToleratedPct is not double t || Math.Abs(t - 25) > 0.01 ||
            conTexto.ThreadPct is not double r || Math.Abs(r - 25) > 0.01)
            throw new Exception($"Semántica esperada 25%/25%: {conTexto.Summary()}");

        // Sin texto (snapshot antiguo): null — y el comparador OMITE el eje.
        var sinTexto = DecisionSignatureExtractor.Extract(Hoja(Lin(9, 0, 9, -2), Lin(5, 0, 5, -1)));
        if (sinTexto.ToleratedPct is not null || sinTexto.ThreadPct is not null)
            throw new Exception("Sin texto la semántica debía ser null, no 0.");

        var mixto = DecisionComparator.Compare(conTexto, sinTexto);
        if (mixto.Axes.Any(a => a.Axis == "semántica"))
            throw new Exception("Con un lado sin texto el eje semántico debía omitirse.");
        var ambos = DecisionComparator.Compare(conTexto, conTexto);
        if (!ambos.Axes.Any(a => a.Axis == "semántica" && Math.Abs(a.CoincidencePct - 100) < 0.01))
            throw new Exception($"Con texto en ambos lados el eje semántico debía existir al 100%: {ambos.ToText()}");
    }
}
