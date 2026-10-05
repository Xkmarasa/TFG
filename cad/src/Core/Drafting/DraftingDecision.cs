using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.Draftsman;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Drafting;

/// <summary>Importancia de una decisión de acotación (PLAN v2 Fase 1, campo Importance).</summary>
public enum DecisionImportance { Normal, Critical }

/// <summary>
/// UNA decisión de acotación reconstruida de un plano (PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md
/// Fase 1): «no interesa el dibujo, interesan las decisiones». Cada cota de un plano —generado o
/// del delineante— se traduce en el conjunto de decisiones que la explican: qué categoría, con
/// qué intención, en qué vista, en qué grupo, en qué orden, con qué importancia y por qué. Es la
/// unidad sobre la que la Fase 3 minará conocimiento (ya no sobre el dibujo).
///
/// <see cref="ReferenceGeometry"/> queda NULL en v1 a propósito: el datum REAL (desde qué
/// cara/arista mide el delineante) exige mapear ancla→geometría del modelo por COM — PENDIENTES
/// §F.3a. Todo lo demás sale del <see cref="SheetSnapshot"/>, que desde la 87ª conserva el TEXTO
/// de la cota (habilita la categoría semántica del lado del delineante).
/// </summary>
public sealed record DraftingDecision(
    int DecisionId,
    int DimensionId,
    int ViewIndex,
    string ViewName,
    ViewKind ViewKind,
    DimensionKind Geometry,
    double Value,
    DimensionClassification SemanticCategory,
    bool ManufacturingIntent,
    bool AssemblyIntent,
    string? ReferenceGeometry,   // GATED v1 (datum real por COM) — null = sin señal, jamás ""
    int DimensionOrder,          // rango en la secuencia de lectura de SU vista (1 = primero)
    int? GroupId,                // cadena / valor repetido al que pertenece; null = suelta
    DecisionImportance Importance,
    string Reason,
    double Confidence,
    IReadOnlyList<string> Tags);

/// <summary>
/// Todas las decisiones de UN plano + la firma agregada (contexto). Es lo que un `--decisiones`
/// serializa a `*.decisions.json` y lo que la Fase 2 acumula en el dataset.
/// </summary>
public sealed record DraftingDecisionSet(
    IReadOnlyList<DraftingDecision> Decisions,
    DecisionSignature Signature,
    // Firma del DOCUMENTO (PLAN_ACCION Fase 1/4): la dimensión de VISTAS, junto a la de cotas.
    // Opcional (default null) por compatibilidad con *.decisions.json anteriores a este plan.
    DocumentFingerprint? Document = null,
    // Firma de LAYOUT (EVOLUCION_IDES_REMANENTE §9 / V7-I5): el ADN de acotación (cadenas/baseline/
    // direcciones/posición de texto) — el 3er eje del Behaviour Score. Opcional (null = anterior).
    DimensioningDna? Layout = null,
    // F25 (89ª-quinquies): EXTENSIÓN del modelo del plano (".ipt"=pieza / ".iam"=conjunto-montaje)
    // — la clave de la PARTICIÓN de aprendizajes de Fase I. null = sin señal (JSON antiguos o sin
    // modelo emparejado); la puebla el lector COM o el fallback por nombre de --minar-decisiones.
    string? ModelExtension = null)
{
    public string Summary() =>
        $"{Decisions.Count} decisión(es): " +
        $"{Decisions.Count(d => d.Importance == DecisionImportance.Critical)} crítica(s), " +
        $"{Decisions.Count(d => d.ManufacturingIntent)} de fabricación, " +
        $"{Decisions.Count(d => d.AssemblyIntent)} de montaje; " +
        $"{Decisions.Select(d => d.GroupId).Where(g => g != null).Distinct().Count()} grupo(s)";
}

/// <summary>
/// EXTRACTOR DE DECISIONES (Fase 1): <see cref="SheetSnapshot"/> → <see cref="DraftingDecisionSet"/>.
/// Puro y determinista; compone los motores existentes (no reinventa): la categoría/tags/razón/
/// confianza vienen de <see cref="DimensionClassificationEngine"/>, la agrupación de
/// <see cref="SnapshotDimensionChains"/> (cadenas) + valor repetido, el orden de un proxy espacial
/// (la cota más lejana del centro de su vista se lee primero — envolvente fuera, ISO). Idéntico
/// para plano generado y de referencia.
/// </summary>
public static class DraftingDecisionExtractor
{
    public static DraftingDecisionSet Extract(SheetSnapshot snapshot)
    {
        var dims = snapshot.Dimensions;
        var byViewIndex = snapshot.Views.ToDictionary(v => v.Index);

        // ── Grupos: cadenas (SnapshotDimensionChains) primero, luego valor repetido ──
        var analysis = SnapshotDimensionChains.Analyze(snapshot);
        var groupOf = new int?[dims.Count];
        var nextGroup = 0;
        foreach (var chain in analysis.Chains)
        {
            var id = nextGroup++;
            foreach (var idx in chain) if (idx >= 0 && idx < dims.Count) groupOf[idx] = id;
        }
        foreach (var vg in dims
                     .Select((d, i) => (d, i))
                     .Where(x => groupOf[x.i] == null)
                     .GroupBy(x => (x.d.Kind, Value: Math.Round(x.d.Value, 2)))
                     .Where(g => g.Count() >= 2))
        {
            var id = nextGroup++;
            foreach (var x in vg) groupOf[x.i] = id;
        }

        // ── Orden de lectura por vista: cota más lejana del centro = primera (envolvente) ──
        var orderOf = new int[dims.Count];
        foreach (var group in dims.Select((d, i) => (d, i)).GroupBy(x => x.d.OwnerViewIndex))
        {
            ViewInfo? view = byViewIndex.TryGetValue(group.Key, out var v) ? v : null;
            var ranked = group
                .OrderByDescending(x => DistanceFromCenter(x.d, view))
                .ThenByDescending(x => x.d.Value)
                .ToList();
            for (var r = 0; r < ranked.Count; r++) orderOf[ranked[r].i] = r + 1;
        }

        var decisions = new List<DraftingDecision>(dims.Count);
        for (var i = 0; i < dims.Count; i++)
        {
            var d = dims[i];
            var kind = ToRetrievedKind(d.Kind);
            var classification = DimensionClassificationEngine.Classify(kind, d.Text);
            var tags = classification.Tags ?? Array.Empty<string>();

            // Elevación semántica (misma regla que DimensionSemantics §5): una cota tolerada es
            // de INSPECCIÓN aunque su clasificación base la deje en fabricación — el tag manda.
            var category = classification.HasTag("tolerancia")
                ? DimensionClassification.Inspection
                : classification.Classification;
            var isEnvelope = orderOf[i] == 1 && d.Kind == DimensionKind.Linear;
            var critical = category == DimensionClassification.Inspection || isEnvelope;

            ViewInfo? view = byViewIndex.TryGetValue(d.OwnerViewIndex, out var vi) ? vi : null;
            decisions.Add(new DraftingDecision(
                DecisionId: i,
                DimensionId: i,
                ViewIndex: d.OwnerViewIndex,
                ViewName: view?.Name ?? "",
                ViewKind: view?.Kind ?? ViewKind.Ortho,
                Geometry: d.Kind,
                Value: d.Value,
                SemanticCategory: category,
                ManufacturingIntent: category == DimensionClassification.Manufacturing,
                AssemblyIntent: category == DimensionClassification.Assembly,
                ReferenceGeometry: ComputeDatum(d, view), // V4 v1: cara de referencia por posición
                DimensionOrder: orderOf[i],
                GroupId: groupOf[i],
                Importance: critical ? DecisionImportance.Critical : DecisionImportance.Normal,
                Reason: classification.Reason,
                Confidence: classification.Confidence,
                Tags: tags));
        }

        return new DraftingDecisionSet(
            decisions,
            DecisionSignatureExtractor.Extract(snapshot),
            DocumentFingerprintExtractor.Extract(snapshot),
            DimensioningDnaExtractor.Extract(snapshot));
    }

    /// <summary>DATUM v1 (EVOLUCION_IDES_REMANENTE §5/§7 / PENDIENTES V4): «desde dónde mide» el
    /// delineante, aproximado por la posición del ancla de REFERENCIA (la de coordenada menor sobre
    /// el eje de medida) respecto al centro de su vista → cara izquierda/derecha/inferior/superior.
    /// Puro (sin COM). El datum FUNCIONAL fino (cara mecanizada vs corte) exige geometría 3D del
    /// modelo — ampliación gated (feature recognition). Null si no hay vista o anclas.</summary>
    private static string? ComputeDatum(DimensionInfo d, ViewInfo? view)
    {
        if (view is null || d.Anchors.Count < 2) return null;
        var a1 = d.Anchors[0];
        var a2 = d.Anchors[1];
        var dx = Math.Abs(a2.X - a1.X);
        var dy = Math.Abs(a2.Y - a1.Y);
        var cx = (view.Bounds.MinX + view.Bounds.MaxX) / 2;
        var cy = (view.Bounds.MinY + view.Bounds.MaxY) / 2;

        if (dy <= dx * DimensioningDnaExtractor.AxisAlignmentRatio) // horizontal → cara izq/der
        {
            var refX = Math.Min(a1.X, a2.X); // el ancla de referencia = la de menor coordenada
            return refX < cx ? "cara-izquierda" : "cara-derecha";
        }
        if (dx <= dy * DimensioningDnaExtractor.AxisAlignmentRatio) // vertical → cara inf/sup
        {
            var refY = Math.Min(a1.Y, a2.Y);
            return refY < cy ? "cara-inferior" : "cara-superior";
        }
        return null; // oblicua: sin cara de referencia clara
    }

    private static double DistanceFromCenter(DimensionInfo d, ViewInfo? view)
    {
        if (view is null) return 0;
        var cx = (view.Bounds.MinX + view.Bounds.MaxX) / 2;
        var cy = (view.Bounds.MinY + view.Bounds.MaxY) / 2;
        var dx = d.TextOrigin.X - cx;
        var dy = d.TextOrigin.Y - cy;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static RetrievedDimensionKind ToRetrievedKind(DimensionKind kind) => kind switch
    {
        DimensionKind.Linear => RetrievedDimensionKind.Linear,
        DimensionKind.Radius => RetrievedDimensionKind.Radius,
        DimensionKind.Diameter => RetrievedDimensionKind.Diameter,
        DimensionKind.Angular => RetrievedDimensionKind.Angular,
        _ => RetrievedDimensionKind.Other,
    };
}
