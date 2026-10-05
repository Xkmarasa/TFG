using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>Una lineal candidata a poda: su geometría real (null = no lineal o sin geometría),
/// su valor de modelo (cm) y si es semánticamente CRÍTICA (tolerada/funcional/envolvente — jamás
/// se poda).</summary>
public sealed record PrunableLinear(LinearShape? Shape, double ValueCm, bool IsCritical);

/// <summary>Decisión de poda: índice de la cota a retirar y la razón legible.</summary>
public sealed record PruneDecision(int Index, string Reason);

/// <summary>
/// PLANNER DE RESOLUCIÓN DE REDUNDANCIA (F1a, 86ª-ter): la regla cadena-cerrada del
/// <see cref="RedundancyAdvisor"/> convertida en DECISIÓN ejecutable — «un delineante elimina
/// cotas, no añade» (siguientes.txt motor 4) deja de ser un aviso. Sobre las
/// <see cref="LinearShape"/> REALES del plano (las mismas que optimizador y QA — anti-divergencia):
/// una cadena detectada (<see cref="DimensionChainDetector"/>) cuyos eslabones SUMAN el valor de
/// otra lineal paralela que abarca sus extremos está CERRADA (ISO 129) → se retira UN eslabón:
/// el de MENOR valor no crítico (su medida es derivable por resta y suele ser la trivial). La
/// envolvente nunca se toca (es la dimensión global). Máximo una poda por cadena (conservador).
/// Puro y determinista; el EJECUTOR (pipeline) borra la cota COM y verifica.
/// </summary>
public static class RedundancyResolutionPlanner
{
    /// <summary>Tolerancia (cm) entre la suma de la cadena y la envolvente.</summary>
    public const double SumToleranceCm = 0.05;

    public static IReadOnlyList<PruneDecision> PlanRemovals(IReadOnlyList<PrunableLinear> dims)
    {
        var shapes = dims.Select(d => d.Shape).ToList();
        var chains = DimensionChainDetector.DetectChains(shapes);
        var removals = new List<PruneDecision>();
        var taken = new HashSet<int>();

        foreach (var chain in chains.OrderBy(c => c[0]))
        {
            var sum = chain.Sum(i => dims[i].ValueCm);
            var envelope = FindClosingEnvelope(dims, chain, sum);
            if (envelope is not int env) continue;

            var candidate = chain
                .Where(i => !dims[i].IsCritical && !taken.Contains(i))
                .OrderBy(i => dims[i].ValueCm)
                .ThenBy(i => i)
                .Cast<int?>()
                .FirstOrDefault();
            if (candidate is not int idx) continue; // todos los eslabones son críticos — no se toca

            taken.Add(idx);
            removals.Add(new PruneDecision(idx,
                $"cadena de {chain.Count} eslabones cerrada por la envolvente de " +
                $"{dims[env].ValueCm:0.##} cm — se retira el eslabón de {dims[idx].ValueCm:0.##} cm " +
                "(derivable por resta; ISO 129: la cadena no se cierra)"));
        }

        return removals;
    }

    /// <summary>La lineal FUERA de la cadena, paralela, cuyo valor ≈ suma de eslabones y cuyos
    /// anclajes abarcan los EXTREMOS de la cadena (los anclajes usados una sola vez).</summary>
    private static int? FindClosingEnvelope(
        IReadOnlyList<PrunableLinear> dims, IReadOnlyList<int> chain, double sum)
    {
        var first = dims[chain[0]].Shape!;
        var anchors = chain
            .SelectMany(i => new[]
            {
                (X: dims[i].Shape!.Anchor1X, Y: dims[i].Shape!.Anchor1Y),
                (X: dims[i].Shape!.Anchor2X, Y: dims[i].Shape!.Anchor2Y),
            })
            .ToList();
        var ends = anchors.Where(a => anchors.Count(b => Close(a, b)) == 1).ToList();
        if (ends.Count < 2) return null;

        for (var i = 0; i < dims.Count; i++)
        {
            if (chain.Contains(i) || dims[i].Shape is not LinearShape s) continue;
            if (Math.Abs(dims[i].ValueCm - sum) > SumToleranceCm) continue;
            var sin = Math.Abs(first.DirX * s.DirY - first.DirY * s.DirX);
            if (sin > DimensionChainDetector.ParallelTolerance) continue;

            var covered = new[] { (X: s.Anchor1X, Y: s.Anchor1Y), (X: s.Anchor2X, Y: s.Anchor2Y) }
                .Count(a => ends.Any(e => Close(a, e)));
            if (covered >= 2) return i;
        }
        return null;
    }

    private static bool Close((double X, double Y) a, (double X, double Y) b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return dx * dx + dy * dy <=
            DimensionChainDetector.AnchorToleranceCm * DimensionChainDetector.AnchorToleranceCm;
    }
}
