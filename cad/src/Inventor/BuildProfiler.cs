using System.Diagnostics;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Cronómetro por FASE de una generación de plano (revisión del usuario #10: "el logging podría
/// incluir tiempos… sabrás dónde está el cuello de botella"). Acumula tiempo y nº de llamadas por
/// nombre de fase — necesario porque la escalada de hoja ejecuta el pipeline de cotas varias veces
/// por pieza (una por tamaño de hoja probado), así que "retrieve" o "detalles" no son un único
/// evento sino la suma de todas las vueltas. <see cref="Summary"/> da una línea lista para el log.
/// </summary>
internal sealed class BuildProfiler
{
    private readonly Dictionary<string, (double Ms, int Count)> _phases = new();
    private readonly List<string> _order = new(); // orden de primera aparición, para leer el resumen

    /// <summary>Cronometra <paramref name="action"/> y devuelve su resultado, acumulando el tiempo
    /// bajo <paramref name="phase"/>.</summary>
    public T Measure<T>(string phase, Func<T> action)
    {
        var sw = Stopwatch.StartNew();
        try { return action(); }
        finally { Record(phase, sw.Elapsed.TotalMilliseconds); }
    }

    /// <summary>Variante para fases sin valor de retorno.</summary>
    public void Measure(string phase, Action action) =>
        Measure<object?>(phase, () => { action(); return null; });

    /// <summary>Acumula un tiempo ya medido bajo <paramref name="phase"/> (para tramos que no se
    /// pueden envolver cómodamente en un lambda, como la llamada de escalada multi-argumento).</summary>
    public void Record(string phase, double ms)
    {
        if (_phases.TryGetValue(phase, out var acc))
            _phases[phase] = (acc.Ms + ms, acc.Count + 1);
        else
        {
            _phases[phase] = (ms, 1);
            _order.Add(phase);
        }
    }

    public bool IsEmpty => _phases.Count == 0;

    /// <summary>Resumen legible: "retrieve 210ms×4 | dedup 35ms×4 | detalles 84ms×2".</summary>
    public string Summary() =>
        string.Join(" | ", _order.Select(p =>
        {
            var (ms, count) = _phases[p];
            return $"{p} {ms:F0}ms×{count}";
        }));
}
