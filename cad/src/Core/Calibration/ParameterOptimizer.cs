namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Algoritmos de búsqueda disponibles (plan de calibración, Fase 5). Clásicos y SIN
/// aleatoriedad a propósito: con evaluaciones de segundos-a-minutos convergen en decenas de
/// puntos, y el determinismo mantiene la disciplina del proyecto (misma entrada → misma corrida).</summary>
public enum OptimizationAlgorithm { CoordinateDescent, NelderMead }

/// <summary>
/// Optimización de CAJA NEGRA sobre un <see cref="ParameterSet"/> (plan de calibración, Fase 4):
/// el ciclo generar → medir → calcular coste → modificar parámetros, con la generación y la
/// medida escondidas tras <see cref="CostEvaluation"/>. Puro dominio: no conoce Inventor ni qué
/// significa cada parámetro; respeta límites y tipo (entero/booleano) vía
/// <see cref="ParameterDefinition.Clamp"/> y cachea puntos repetidos.
/// </summary>
public static class ParameterOptimizer
{
    public static OptimizationResult Optimize(
        OptimizationAlgorithm algorithm,
        IReadOnlyList<ParameterDefinition> definitions,
        ParameterSet initial,
        CostEvaluation evaluate,
        OptimizationSettings? settings = null,
        Action<string>? log = null)
    {
        if (definitions.Count == 0)
            throw new ArgumentException("No hay parámetros que optimizar.");
        foreach (var d in definitions)
            if (!initial.TryGet(d.Name, out _))
                throw new ArgumentException($"El punto inicial no define el parámetro '{d.Name}'.");

        var s = settings ?? OptimizationSettings.Default;
        var evaluator = new CachedEvaluator(evaluate, s.MaxEvaluations);
        var trace = log ?? (_ => { });

        var start = ClampAll(definitions, initial);
        var result = algorithm switch
        {
            OptimizationAlgorithm.CoordinateDescent => CoordinateDescent(definitions, start, evaluator, s, trace),
            OptimizationAlgorithm.NelderMead => NelderMead(definitions, start, evaluator, s, trace),
            _ => throw new ArgumentOutOfRangeException(nameof(algorithm)),
        };

        trace($"[Optimizador] {algorithm}: mejor coste {result.BestCost:0.###} en {result.Evaluations} evaluación(es).");
        return result;
    }

    private static ParameterSet ClampAll(IReadOnlyList<ParameterDefinition> defs, ParameterSet point)
    {
        var clamped = point;
        foreach (var d in defs)
            clamped = clamped.With(d.Name, d.Clamp(point[d.Name]));
        return clamped;
    }

    // ── Descenso coordinado ──────────────────────────────────────────────────────
    // El caballo de batalla: prueba ±paso en cada parámetro por turnos, se queda con lo que
    // mejora y, cuando una vuelta completa no mejora nada, reduce el paso a la mitad. Robusto,
    // legible y — importante para las corridas — cada evaluación es un plano interpretable.
    private static OptimizationResult CoordinateDescent(
        IReadOnlyList<ParameterDefinition> defs, ParameterSet start,
        CachedEvaluator evaluator, OptimizationSettings s, Action<string> log)
    {
        var best = start;
        var bestCost = evaluator.Evaluate(best);
        log($"[Optimizador] Punto inicial: coste {bestCost:0.###} ({best}).");

        var steps = defs.ToDictionary(d => d.Name, d => Math.Abs(d.InitialStep), StringComparer.Ordinal);

        while (!evaluator.BudgetExhausted)
        {
            var improvedThisSweep = false;
            foreach (var d in defs)
            {
                if (evaluator.BudgetExhausted) break;
                var step = steps[d.Name];
                if (step <= 0) continue;

                foreach (var direction in new[] { +1.0, -1.0 })
                {
                    if (evaluator.BudgetExhausted) break;
                    var candidate = best.With(d.Name, d.Clamp(best[d.Name] + direction * step));
                    if (candidate.CanonicalKey() == best.CanonicalKey()) continue; // clamp sin movimiento

                    var cost = evaluator.Evaluate(candidate);
                    if (cost < bestCost - s.MinImprovement)
                    {
                        log($"[Optimizador] {d.Name} {best[d.Name]:0.###} → {candidate[d.Name]:0.###}: coste {bestCost:0.###} → {cost:0.###}.");
                        best = candidate;
                        bestCost = cost;
                        improvedThisSweep = true;
                        break; // seguir por esta dirección la próxima vuelta; ahora, al siguiente parámetro
                    }
                }
            }

            if (!improvedThisSweep)
            {
                // Vuelta completa sin mejora: afinar el paso a la mitad, con suelo (los enteros
                // no bajan de 1; los continuos, de una fracción del paso inicial). Si ya no queda
                // paso que afinar en ningún eje, la búsqueda ha convergido.
                var anyRefined = false;
                foreach (var d in defs)
                {
                    var floor = d.IsInteger ? 1.0 : Math.Abs(d.InitialStep) * s.MinStepFraction;
                    if (steps[d.Name] > floor)
                    {
                        steps[d.Name] = Math.Max(steps[d.Name] / 2.0, floor);
                        anyRefined = true;
                    }
                }
                if (!anyRefined) break;
            }
        }

        return new OptimizationResult(best, bestCost, evaluator.Evaluations, evaluator.History);
    }

    // ── Nelder-Mead ──────────────────────────────────────────────────────────────
    // Símplex determinista en el espacio NORMALIZADO [0,1]^n (cada eje escalado por sus límites):
    // sin normalizar, un parámetro 0..3000 aplastaría a uno 0..1. Reflexión/expansión/contracción/
    // encogimiento estándar; cada punto se desnormaliza y ajusta (Clamp) antes de evaluar, así
    // los enteros/booleanos se evalúan siempre en valores válidos del generador.
    private static OptimizationResult NelderMead(
        IReadOnlyList<ParameterDefinition> defs, ParameterSet start,
        CachedEvaluator evaluator, OptimizationSettings s, Action<string> log)
    {
        var n = defs.Count;
        double[] Normalize(ParameterSet p) => defs
            .Select(d => d.Max > d.Min ? (p[d.Name] - d.Min) / (d.Max - d.Min) : 0.0).ToArray();
        ParameterSet Denormalize(double[] x)
        {
            var point = start;
            for (var i = 0; i < n; i++)
            {
                var d = defs[i];
                point = point.With(d.Name, d.Clamp(d.Min + Math.Clamp(x[i], 0, 1) * (d.Max - d.Min)));
            }
            return point;
        }
        double Evaluate(double[] x) => evaluator.Evaluate(Denormalize(x));

        // Símplex inicial: el punto de partida + un vértice por eje desplazado el paso inicial
        // (en unidades normalizadas), hacia dentro si el borde no deja sitio.
        var simplex = new List<double[]> { Normalize(start) };
        for (var i = 0; i < n; i++)
        {
            var vertex = (double[])simplex[0].Clone();
            var span = defs[i].Max - defs[i].Min;
            var delta = span > 0 ? Math.Abs(defs[i].InitialStep) / span : 0.25;
            vertex[i] = vertex[i] + delta <= 1.0 ? vertex[i] + delta : Math.Max(0, vertex[i] - delta);
            simplex.Add(vertex);
        }
        var costs = simplex.Select(Evaluate).ToList();

        const double alpha = 1.0, gamma = 2.0, rho = 0.5, sigma = 0.5;
        while (!evaluator.BudgetExhausted)
        {
            var order = Enumerable.Range(0, simplex.Count).OrderBy(i => costs[i]).ToList();
            simplex = order.Select(i => simplex[i]).ToList();
            costs = order.Select(i => costs[i]).ToList();

            // Convergencia: el símplex entero rinde (casi) igual — no queda pendiente que bajar.
            if (Math.Abs(costs[^1] - costs[0]) <= s.MinImprovement) break;

            var centroid = new double[n];
            for (var i = 0; i < simplex.Count - 1; i++)
                for (var j = 0; j < n; j++)
                    centroid[j] += simplex[i][j] / (simplex.Count - 1);

            double[] Blend(double[] a, double[] b, double t)
            {
                var r = new double[n];
                for (var j = 0; j < n; j++) r[j] = a[j] + t * (b[j] - a[j]);
                return r;
            }

            var worst = simplex[^1];
            var reflected = Blend(centroid, worst, -alpha);
            var reflectedCost = Evaluate(reflected);

            if (reflectedCost < costs[0])
            {
                var expanded = Blend(centroid, worst, -gamma);
                var expandedCost = evaluator.BudgetExhausted ? double.MaxValue : Evaluate(expanded);
                (simplex[^1], costs[^1]) = expandedCost < reflectedCost
                    ? (expanded, expandedCost) : (reflected, reflectedCost);
            }
            else if (reflectedCost < costs[^2])
            {
                (simplex[^1], costs[^1]) = (reflected, reflectedCost);
            }
            else
            {
                var contracted = Blend(centroid, worst, rho);
                var contractedCost = evaluator.BudgetExhausted ? double.MaxValue : Evaluate(contracted);
                if (contractedCost < costs[^1])
                {
                    (simplex[^1], costs[^1]) = (contracted, contractedCost);
                }
                else
                {
                    // Encogimiento hacia el mejor vértice.
                    for (var i = 1; i < simplex.Count && !evaluator.BudgetExhausted; i++)
                    {
                        simplex[i] = Blend(simplex[0], simplex[i], sigma);
                        costs[i] = Evaluate(simplex[i]);
                    }
                }
            }
        }

        var bestIndex = costs.IndexOf(costs.Min());
        var best = Denormalize(simplex[bestIndex]);
        // El coste del histórico es el del punto YA ajustado (Clamp) — el que de verdad se evaluó.
        var bestCost = evaluator.Evaluate(best);
        return new OptimizationResult(best, bestCost, evaluator.Evaluations, evaluator.History);
    }
}
