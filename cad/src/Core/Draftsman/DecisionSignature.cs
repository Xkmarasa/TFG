using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Draftsman;

/// <summary>
/// FIRMA DE DECISIÓN de una hoja (PLAN_EVOLUCION_DELINEANTE_VIRTUAL.md, Fases 1 y 9): «no un
/// dibujo — una firma». Los CINCO ejes de criterio que el comparador de la Fase 10 confronta:
/// SELECCIÓN (qué tipos de cota elige), REFERENCIAS (cómo organiza — cadenas/baseline),
/// AGRUPACIÓN (valores repetidos: el patrón «4 taladros Ø18»), ORDEN (la convención envolvente
/// fuera: la cota mayor vive en la fila exterior) y VISTAS (qué descarga en detalles).
/// Complementa —no duplica— al <see cref="DimensioningDna"/>: aquel mide magnitudes de acotación;
/// esta captura los ejes de DECISIÓN que el plan pide comparar. Se calcula idéntico para un plano
/// generado y para uno del delineante (ambos pasan por <c>SnapshotReader</c>).
/// </summary>
public sealed record DecisionSignature(
    int TotalDimensions,
    // ── Selección (Fase 2): reparto por tipo, en % del total ──
    double LinearPct,
    double DiameterPct,
    double RadiusPct,
    double AngularPct,
    // ── Referencias (Fase 5): organización de las lineales ──
    double ChainedLinearPct,
    int BaselineGroupCount,
    // ── Agrupación (Fase 4): mismo tipo+valor repetido en la hoja ──
    double RepeatedValuePct,
    int RepeatedValueGroups,
    // ── Orden (Fase 3): % de pares donde la cota MÁS LEJOS de su vista es la MAYOR (convención
    // ISO de envolvente en la fila exterior). 50 = sin señal (ningún par comparable). ──
    double EnvelopeOutsidePct,
    // ── Vistas (Fase 6): qué se descarga en detalles ──
    double DetailDimensionPct,
    double RadialsInDetailPct,
    // ── Semántica de la selección (Fase 2 fina, 87ª — exige TEXTO en el snapshot): % de cotas
    // toleradas y de roscas sobre las cotas CON texto legible. Null = sin texto (snapshot
    // anterior o biblioteca vieja) — el comparador omite el eje, jamás lo trata como 0. ──
    double? ToleratedPct = null,
    double? ThreadPct = null)
{
    public string Summary() =>
        $"{TotalDimensions} cotas (L{LinearPct:0}/⌀{DiameterPct:0}/R{RadiusPct:0}/A{AngularPct:0} %); " +
        $"{ChainedLinearPct:0}% encadenadas, {BaselineGroupCount} grupo(s) baseline; " +
        $"repetidas {RepeatedValuePct:0}% ({RepeatedValueGroups} grupo(s)); " +
        $"envolvente fuera {EnvelopeOutsidePct:0}%; en detalle {DetailDimensionPct:0}% " +
        $"(radiales {RadialsInDetailPct:0}%)" +
        (ToleratedPct is double t && ThreadPct is double r
            ? $"; toleradas {t:0}%, roscas {r:0}%" : "");
}

/// <summary>
/// Extractor de la firma de decisión. Puro y determinista; la única entrada es el
/// <see cref="SheetSnapshot"/>. El eje de ORDEN es el proxy observable de la Fase 3: un plano
/// terminado no conserva la secuencia temporal del delineante (gated en el plan — sin señal),
/// pero SÍ conserva su consecuencia espacial: qué cota colocó en la fila exterior.
/// <c>FromVector</c> reconstruye la firma desde un <c>FeatureVector</c> persistido (las claves
/// <c>decision_*</c> viajan con peso 0 igual que <c>adn_*</c>): al regenerar la biblioteca (A2)
/// los 227 planos del delineante ganan su firma y el comparador tiene lado de referencia real.
/// </summary>
public static class DecisionSignatureExtractor
{
    /// <summary>Valores de cota iguales a este redondeo (cm) cuentan como repetidos.</summary>
    public const int ValueRoundDecimals = 2;

    public static DecisionSignature Extract(SheetSnapshot snapshot)
    {
        var dims = snapshot.Dimensions;
        var total = dims.Count;
        double Pct(int n) => total > 0 ? 100.0 * n / total : 0;

        var linear = dims.Where(d => d.Kind == DimensionKind.Linear).ToList();
        var analysis = SnapshotDimensionChains.Analyze(snapshot);
        var chained = analysis.Chains.Sum(c => c.Count);

        // ── Agrupación: (tipo, valor) presente ≥2 veces ──
        var repeatedGroups = dims
            .GroupBy(d => (d.Kind, Value: Math.Round(d.Value, ValueRoundDecimals)))
            .Where(g => g.Count() >= 2)
            .ToList();
        var repeatedDims = repeatedGroups.Sum(g => g.Count());

        // ── Vistas: qué vive en detalles ──
        var byIndex = snapshot.Views.ToDictionary(v => v.Index);
        int inDetail = 0, radials = 0, radialsInDetail = 0;
        foreach (var d in dims)
        {
            var isRadial = d.Kind is DimensionKind.Radius or DimensionKind.Diameter;
            if (isRadial) radials++;
            if (d.OwnerViewIndex >= 0 && byIndex.TryGetValue(d.OwnerViewIndex, out var v) &&
                v.Kind == ViewKind.Detail)
            {
                inDetail++;
                if (isRadial) radialsInDetail++;
            }
        }

        // ── Semántica (87ª): sobre las cotas CON texto legible; sin ninguna → null (sin eje).
        // Mismos detectores que el clasificador (anti-divergencia).
        var withText = dims.Where(d => d.Text != null).ToList();
        double? toleratedPct = null, threadPct = null;
        if (withText.Count > 0)
        {
            toleratedPct = 100.0 * withText.Count(d =>
                Rules.DimensionClassificationEngine.HasToleranceText(d.Text)) / withText.Count;
            threadPct = 100.0 * withText.Count(d =>
                Rules.DimensionClassificationEngine.HasThreadText(d.Text)) / withText.Count;
        }

        return new DecisionSignature(
            TotalDimensions: total,
            LinearPct: Pct(linear.Count),
            DiameterPct: Pct(dims.Count(d => d.Kind == DimensionKind.Diameter)),
            RadiusPct: Pct(dims.Count(d => d.Kind == DimensionKind.Radius)),
            AngularPct: Pct(dims.Count(d => d.Kind == DimensionKind.Angular)),
            ChainedLinearPct: linear.Count > 0 ? 100.0 * chained / linear.Count : 0,
            BaselineGroupCount: analysis.BaselineGroups.Count,
            RepeatedValuePct: Pct(repeatedDims),
            RepeatedValueGroups: repeatedGroups.Count,
            EnvelopeOutsidePct: ComputeEnvelopeOutsidePct(dims, byIndex),
            DetailDimensionPct: Pct(inDetail),
            RadialsInDetailPct: radials > 0 ? 100.0 * radialsInDetail / radials : 0,
            ToleratedPct: toleratedPct,
            ThreadPct: threadPct);
    }

    /// <summary>Pares de lineales de la MISMA vista y dirección cuyas filas difieren (más de
    /// <see cref="SnapshotDimensionChains.RowToleranceCm"/> de separación perpendicular del
    /// texto): % en el que la más lejana de la vista lleva el valor mayor.</summary>
    private static double ComputeEnvelopeOutsidePct(
        IReadOnlyList<DimensionInfo> dims, IReadOnlyDictionary<int, ViewInfo> byIndex)
    {
        var entries = new List<(bool Horizontal, int View, double Dist, double Value)>();
        foreach (var d in dims)
        {
            if (d.Kind != DimensionKind.Linear || d.Anchors.Count < 2) continue;
            if (d.OwnerViewIndex < 0 || !byIndex.TryGetValue(d.OwnerViewIndex, out var v)) continue;
            var dx = Math.Abs(d.Anchors[1].X - d.Anchors[0].X);
            var dy = Math.Abs(d.Anchors[1].Y - d.Anchors[0].Y);
            if (dx < 1e-9 && dy < 1e-9) continue;
            bool horizontal;
            if (dy <= dx * DimensioningDnaExtractor.AxisAlignmentRatio) horizontal = true;
            else if (dx <= dy * DimensioningDnaExtractor.AxisAlignmentRatio) horizontal = false;
            else continue; // oblicua: sin eje de comparación
            var cx = (v.Bounds.MinX + v.Bounds.MaxX) / 2;
            var cy = (v.Bounds.MinY + v.Bounds.MaxY) / 2;
            var dist = horizontal ? Math.Abs(d.TextOrigin.Y - cy) : Math.Abs(d.TextOrigin.X - cx);
            entries.Add((horizontal, d.OwnerViewIndex, dist, d.Value));
        }

        int pairs = 0, outsideLarger = 0;
        for (var i = 0; i < entries.Count; i++)
        {
            for (var j = i + 1; j < entries.Count; j++)
            {
                if (entries[i].View != entries[j].View ||
                    entries[i].Horizontal != entries[j].Horizontal) continue;
                var deltaDist = entries[i].Dist - entries[j].Dist;
                if (Math.Abs(deltaDist) <= SnapshotDimensionChains.RowToleranceCm) continue;
                if (Math.Abs(entries[i].Value - entries[j].Value) < 1e-6) continue;
                pairs++;
                var (farther, nearer) = deltaDist > 0 ? (entries[i], entries[j]) : (entries[j], entries[i]);
                if (farther.Value > nearer.Value) outsideLarger++;
            }
        }

        return pairs > 0 ? 100.0 * outsideLarger / pairs : 50.0;
    }

    /// <summary>Reconstruye la firma desde un vector persistido (<c>*.features.csv</c>).
    /// Null si el vector no lleva las claves <c>decision_*</c> (biblioteca anterior a esta capa)
    /// — el consumidor debe tratarlo como «sin lado de referencia», nunca como firma vacía.</summary>
    public static DecisionSignature? FromVector(FeatureVector vector)
    {
        if (!vector.TryGet("decision_envolvente_fuera_pct", out var envolventeFuera) ||
            !vector.TryGet("decision_valores_repetidos_pct", out var repetidasPct) ||
            !vector.TryGet("decision_grupos_repetidos", out var repetidosGrupos) ||
            !vector.TryGet("decision_radiales_en_detalle_pct", out var radialesDetalle) ||
            !vector.TryGet("cotas_total", out var total) ||
            !vector.TryGet("cotas_lineales", out var lineales) ||
            !vector.TryGet("cotas_diametrales", out var diametrales) ||
            !vector.TryGet("cotas_radiales", out var radiales) ||
            !vector.TryGet("cotas_angulares", out var angulares) ||
            !vector.TryGet("adn_lineales_encadenadas_pct", out var encadenadas) ||
            !vector.TryGet("adn_grupos_referencia", out var gruposBaseline) ||
            !vector.TryGet("cotas_en_detalle_pct", out var enDetalle))
            return null;

        // Semántica: OPCIONAL (solo la llevan vectores emitidos con snapshot con texto, 87ª).
        double? toleradas = vector.TryGet("decision_toleradas_pct", out var tol) ? tol : null;
        double? roscas = vector.TryGet("decision_roscas_pct", out var ros) ? ros : null;

        double Pct(double n) => total > 0 ? 100.0 * n / total : 0;
        return new DecisionSignature(
            TotalDimensions: (int)total,
            LinearPct: Pct(lineales),
            DiameterPct: Pct(diametrales),
            RadiusPct: Pct(radiales),
            AngularPct: Pct(angulares),
            ChainedLinearPct: encadenadas,
            BaselineGroupCount: (int)gruposBaseline,
            RepeatedValuePct: repetidasPct,
            RepeatedValueGroups: (int)repetidosGrupos,
            EnvelopeOutsidePct: envolventeFuera,
            DetailDimensionPct: enDetalle,
            RadialsInDetailPct: radialesDetalle,
            ToleratedPct: toleradas,
            ThreadPct: roscas);
    }
}
