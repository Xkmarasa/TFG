using System.Globalization;

namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>
/// Definición de UN parámetro calibrable del generador (plan de calibración, Fase 4): nombre
/// estable, límites duros, paso inicial de exploración y si es entero (los booleanos viajan como
/// enteros 0/1 con <paramref name="IsInteger"/> true y límites [0,1]). El módulo de calibración
/// NUNCA conoce el parámetro real: la traducción nombre → interruptor del generador vive en la
/// capa Inventor (<c>CalibrationParameterBinder</c>), igual que planner/executor.
/// </summary>
public sealed record ParameterDefinition(
    string Name, double Min, double Max, double InitialStep, bool IsInteger = false)
{
    /// <summary>Valor ajustado a los límites y redondeado si el parámetro es entero.</summary>
    public double Clamp(double value)
    {
        var v = Math.Min(Max, Math.Max(Min, value));
        return IsInteger ? Math.Round(v) : v;
    }
}

/// <summary>
/// Asignación inmutable nombre → valor de un conjunto de parámetros. Es el punto del espacio de
/// búsqueda que el optimizador mueve y lo que el <c>ProfileLearner</c> persiste por familia.
/// </summary>
public sealed class ParameterSet
{
    private readonly SortedDictionary<string, double> _values;

    public ParameterSet(IEnumerable<KeyValuePair<string, double>> values)
    {
        _values = new SortedDictionary<string, double>(StringComparer.Ordinal);
        foreach (var (name, value) in values) _values[name] = value;
    }

    public IReadOnlyCollection<string> Names => _values.Keys;
    public int Count => _values.Count;
    public bool TryGet(string name, out double value) => _values.TryGetValue(name, out value);

    public double this[string name] =>
        _values.TryGetValue(name, out var value)
            ? value
            : throw new KeyNotFoundException($"El conjunto no contiene el parámetro '{name}'.");

    public ParameterSet With(string name, double value)
    {
        var copy = new SortedDictionary<string, double>(_values, StringComparer.Ordinal) { [name] = value };
        return new ParameterSet(copy);
    }

    /// <summary>Clave canónica estable (orden alfabético, 6 decimales): identifica el punto para
    /// la caché de evaluaciones — generar un plano cuesta MUCHO más que redondear.</summary>
    public string CanonicalKey() => string.Join("|", _values.Select(kv =>
        FormattableString.Invariant($"{kv.Key}={kv.Value:0.######}")));

    public IEnumerable<KeyValuePair<string, double>> Values => _values;

    public override string ToString() => string.Join(", ", _values.Select(kv =>
        FormattableString.Invariant($"{kv.Key}={kv.Value:0.###}")));
}

/// <summary>
/// Función de evaluación de un punto del espacio: aplica los parámetros, genera/mide y devuelve
/// el COSTE (menor = más parecido a la referencia). Es la única frontera entre el optimizador
/// puro y el mundo real: en producción envuelve una generación completa en Inventor; en tests,
/// una función sintética.
/// </summary>
public delegate double CostEvaluation(ParameterSet parameters);

/// <summary>Presupuesto y criterios de parada de una optimización. Con evaluaciones tan caras
/// (una generación real por punto), el presupuesto POR DEFECTO es deliberadamente pequeño.</summary>
public sealed record OptimizationSettings(
    int MaxEvaluations = 24,
    double MinStepFraction = 0.05,
    double MinImprovement = 1e-6)
{
    public static readonly OptimizationSettings Default = new();
}

/// <summary>Un punto evaluado del histórico, en orden de evaluación.</summary>
public sealed record EvaluatedPoint(ParameterSet Parameters, double Cost);

/// <summary>Resultado de una optimización: el mejor punto, su coste, el nº de evaluaciones
/// REALES (las servidas por caché no cuentan) y el histórico completo para auditar la búsqueda.</summary>
public sealed class OptimizationResult
{
    public ParameterSet BestParameters { get; }
    public double BestCost { get; }
    public int Evaluations { get; }
    public IReadOnlyList<EvaluatedPoint> History { get; }

    public OptimizationResult(
        ParameterSet bestParameters, double bestCost, int evaluations, IReadOnlyList<EvaluatedPoint> history)
    {
        BestParameters = bestParameters;
        BestCost = bestCost;
        Evaluations = evaluations;
        History = history;
    }
}

/// <summary>
/// Evaluador con CACHÉ compartido por los algoritmos: cada punto del espacio se genera y mide UNA
/// vez aunque la búsqueda vuelva a pisarlo (Nelder-Mead y el descenso coordinado repiten puntos
/// con frecuencia). Lleva el recuento de evaluaciones reales y el histórico.
/// </summary>
internal sealed class CachedEvaluator
{
    private readonly CostEvaluation _evaluate;
    private readonly Dictionary<string, double> _cache = new(StringComparer.Ordinal);
    private readonly List<EvaluatedPoint> _history = new();
    private readonly int _maxEvaluations;

    public CachedEvaluator(CostEvaluation evaluate, int maxEvaluations)
    {
        _evaluate = evaluate;
        _maxEvaluations = maxEvaluations;
    }

    public int Evaluations { get; private set; }
    public IReadOnlyList<EvaluatedPoint> History => _history;
    public bool BudgetExhausted => Evaluations >= _maxEvaluations;

    public double Evaluate(ParameterSet point)
    {
        var key = point.CanonicalKey();
        if (_cache.TryGetValue(key, out var cached)) return cached;

        var cost = _evaluate(point);
        _cache[key] = cost;
        Evaluations++;
        _history.Add(new EvaluatedPoint(point, cost));
        return cost;
    }
}
