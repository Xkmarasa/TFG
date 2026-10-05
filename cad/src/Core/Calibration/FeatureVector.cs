using System.Globalization;
using System.Text;

namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>
/// Vector de CARACTERÍSTICAS de un plano (plan de calibración automática, Fase 1): cada plano —
/// generado O de referencia del delineante — se reduce a un conjunto ordenado de métricas
/// objetivas con nombre (clave → valor). Es la moneda de cambio de todo el módulo de calibración:
/// el <see cref="FeatureExtractor"/> lo produce, el <see cref="SimilarityEngine"/> compara dos y
/// el <see cref="PatternAdvisor"/> descubre patrones sobre colecciones. Inmutable y puro dominio.
///
/// La serialización CSV usa ';' y PUNTO decimal (InvariantCulture), como el banco de pruebas: los
/// .features.csv son ficheros comparables/versionables cuyos diffs deben ser estables entre
/// máquinas. El parseo falla ALTO en líneas de datos malformadas (misma regla que el banco: un
/// fichero corrupto no debe ocultar diferencias) y tolera líneas vacías y comentarios '#'.
/// </summary>
public sealed class FeatureVector
{
    public const string CsvHeader = "Metrica;Valor";

    private readonly Dictionary<string, double> _values;
    private readonly List<string> _order;

    public FeatureVector(IEnumerable<KeyValuePair<string, double>> values)
    {
        _values = new Dictionary<string, double>(StringComparer.Ordinal);
        _order = new List<string>();
        foreach (var (name, value) in values)
        {
            if (_values.ContainsKey(name))
                throw new ArgumentException($"Métrica duplicada en el vector: '{name}'.");
            _values.Add(name, value);
            _order.Add(name);
        }
    }

    public IReadOnlyList<string> Names => _order;
    public int Count => _order.Count;

    public bool TryGet(string name, out double value) => _values.TryGetValue(name, out value);

    public double this[string name] =>
        _values.TryGetValue(name, out var value)
            ? value
            : throw new KeyNotFoundException($"El vector no contiene la métrica '{name}'.");

    /// <summary>Vector con las métricas de <paramref name="extra"/> AÑADIDAS al final (p.ej. las
    /// estadísticas del QA que el snapshot no conoce). Una clave ya existente lanza: dos fuentes
    /// escribiendo la misma métrica es un error de integración, no un caso a resolver en silencio.</summary>
    public FeatureVector With(IEnumerable<KeyValuePair<string, double>> extra)
    {
        var merged = _order.Select(n => new KeyValuePair<string, double>(n, _values[n]));
        return new FeatureVector(merged.Concat(extra));
    }

    /// <summary>CSV estable (orden de inserción, punto decimal) para persistir junto al plano
    /// como <c>*.features.csv</c>.</summary>
    public string ToCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine(CsvHeader);
        foreach (var name in _order)
            sb.AppendLine($"{name};{_values[name].ToString("0.####", CultureInfo.InvariantCulture)}");
        return sb.ToString();
    }

    /// <summary>
    /// Parsea el CSV de un vector. Tolera vacías, comentarios '#' y la cabecera; una línea de
    /// datos malformada LANZA (regla de fallo alto de los ficheros de calibración). Acepta coma o
    /// punto decimal, como el banco.
    /// </summary>
    public static FeatureVector ParseCsv(string text)
    {
        var values = new List<KeyValuePair<string, double>>();
        var lineNumber = 0;
        foreach (var raw in text.Split('\n'))
        {
            lineNumber++;
            var line = raw.TrimEnd('\r').Trim();
            if (line.Length == 0 || line.StartsWith('#') ||
                line.StartsWith("Metrica;", StringComparison.Ordinal)) continue;

            var sep = line.IndexOf(';');
            if (sep <= 0 || sep == line.Length - 1 ||
                !double.TryParse(line[(sep + 1)..].Trim().Replace(',', '.'),
                    NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                throw new FormatException($"Línea {lineNumber} del vector de características malformada: '{line}'.");
            }

            values.Add(new KeyValuePair<string, double>(line[..sep].Trim(), value));
        }
        return new FeatureVector(values);
    }
}
