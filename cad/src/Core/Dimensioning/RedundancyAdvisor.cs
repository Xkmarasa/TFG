using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>Un hallazgo de redundancia: qué regla disparó y el mensaje legible.</summary>
public sealed record RedundancyFinding(string Rule, string Message);

/// <summary>
/// Asesor de REDUNDANCIA (siguientes.txt, motor 4 "Redundancy Optimizer"): «un delineante
/// elimina cotas, no añade — ¿esta cota aporta información nueva?». Reglas con señal REAL en el
/// snapshot, deterministas:
/// <list type="bullet">
/// <item><b>cadena-cerrada</b> (ISO 129: nunca cerrar la cadena): una cadena detectada cuyos
/// eslabones SUMAN el valor de otra lineal paralela que abarca sus extremos — una de las dos
/// informaciones sobra (o la envolvente pasa a referencia entre paréntesis).</item>
/// <item><b>valor-repetido</b>: el mismo tipo+valor acotado ≥3 veces en la hoja — candidato a
/// nota de grupo («N×Ø…») o a sobrar (informativo: puede ser legítimo entre vistas).</item>
/// </list>
/// SOLO INFORMA (Estadísticas/log): nunca incidencias ni score — que el pipeline ELIMINE por
/// estas reglas sigue gated a corrida (cambia la salida). Mide igual un plano generado que uno
/// del delineante (mismo snapshot).
/// </summary>
public static class RedundancyAdvisor
{
    /// <summary>Tolerancia (cm) al comparar la suma de la cadena con la envolvente.</summary>
    public const double SumToleranceCm = 0.05;

    /// <summary>Repeticiones de un mismo tipo+valor a partir de las cuales se avisa.</summary>
    public const int RepeatThreshold = 3;

    public static IReadOnlyList<RedundancyFinding> Analyze(SheetSnapshot snapshot)
    {
        var findings = new List<RedundancyFinding>();
        var dims = snapshot.Dimensions;
        var analysis = SnapshotDimensionChains.Analyze(snapshot);

        // ── Cadena cerrada: suma de eslabones ≈ una lineal que cubre sus extremos ──
        foreach (var chain in analysis.Chains)
        {
            var sum = chain.Sum(i => dims[i].Value);
            foreach (var (d, index) in dims.Select((d, index) => (d, index)))
            {
                if (d.Kind != DimensionKind.Linear || chain.Contains(index)) continue;
                if (Math.Abs(d.Value - sum) > SumToleranceCm) continue;
                if (!CoversChainEnds(d, chain, dims)) continue;

                findings.Add(new RedundancyFinding("cadena-cerrada",
                    $"cadena de {chain.Count} eslabones (suma {sum:0.##} cm) cerrada por la cota " +
                    $"de {d.Value:0.##} cm — sobra un eslabón o la envolvente pasa a referencia."));
                break;
            }
        }

        // ── Valor repetido: mismo tipo+valor ≥3 veces ────────────────────────────
        var repeats = dims
            .Where(d => d.Kind is DimensionKind.Radius or DimensionKind.Diameter or DimensionKind.Linear)
            .GroupBy(d => (d.Kind, Value: Math.Round(d.Value, 3)))
            .Where(g => g.Count() >= RepeatThreshold)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key.Value);
        foreach (var g in repeats)
            findings.Add(new RedundancyFinding("valor-repetido",
                $"{g.Count()}× {Describe(g.Key.Kind)} de {g.Key.Value:0.##} cm — candidato a nota " +
                "de grupo (N×) si son el mismo rasgo."));

        return findings;
    }

    /// <summary>¿Los dos anclajes de la cota abarcan los EXTREMOS de la cadena (los anclajes que
    /// solo usa un eslabón)?</summary>
    private static bool CoversChainEnds(DimensionInfo candidate, IReadOnlyList<int> chain, IReadOnlyList<DimensionInfo> dims)
    {
        if (candidate.Anchors.Count < 2) return false;

        var anchors = chain.SelectMany(i => dims[i].Anchors).ToList();
        var ends = anchors
            .Where(a => anchors.Count(b => Close(a, b)) == 1)
            .ToList();
        if (ends.Count < 2) return false;

        return candidate.Anchors.Count(c => ends.Any(e => Close(c, e))) >= 2;
    }

    private static bool Close(Point2D a, Point2D b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return dx * dx + dy * dy <=
            SnapshotDimensionChains.AnchorToleranceCm * SnapshotDimensionChains.AnchorToleranceCm;
    }

    private static string Describe(DimensionKind kind) => kind switch
    {
        DimensionKind.Radius => "radio",
        DimensionKind.Diameter => "diámetro",
        _ => "lineal",
    };
}
