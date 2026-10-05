using System.Globalization;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Registro de cotas FUNCIONALES marcadas por el usuario (puente final §3, opción 3: fichero
/// externo — el criterio "altura útil / recorrido / luz libre" es humano y no se deduce de la
/// geometría). Formato CSV, una línea por cota: <c>pieza;valor_mm</c> — la pieza sin extensión
/// (se ignoran mayúsculas), el valor con coma o punto decimal; líneas vacías o con «#» se
/// ignoran. El pipeline etiqueta con <see cref="CreatorTags.Functional"/> toda cota recuperada
/// de esa pieza cuyo valor de modelo coincida (±tolerancia) → semántica Functional crítica
/// (suelo de peso 3,0 + visible en los perfiles que la permiten). Opción AttributeSets: cuando
/// exista evidencia, con su miniproyecto COM.
/// </summary>
public sealed class FunctionalDimensionRegistry
{
    public const string DefaultFileName = "cotas-funcionales.csv";
    public const double DefaultToleranceMm = 0.05;

    private readonly Dictionary<string, List<double>> _valuesByPart;

    private FunctionalDimensionRegistry(Dictionary<string, List<double>> valuesByPart)
        => _valuesByPart = valuesByPart;

    public static readonly FunctionalDimensionRegistry Empty =
        new(new Dictionary<string, List<double>>());

    public int Count => _valuesByPart.Sum(kv => kv.Value.Count);

    /// <summary>Parseo TOLERANTE (mismo criterio que el banco): coma o punto decimal, espacios,
    /// comentarios con «#». Una línea ilegible se IGNORA (el registro es opcional y manual — un
    /// error de formato no debe tumbar la generación), pero se reporta en
    /// <paramref name="onBadLine"/> para el log.</summary>
    public static FunctionalDimensionRegistry Parse(IEnumerable<string> lines, Action<string>? onBadLine = null)
    {
        var byPart = new Dictionary<string, List<double>>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;

            var parts = line.Split(';');
            if (parts.Length != 2 ||
                !double.TryParse(parts[1].Trim().Replace(',', '.'), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out var valueMm) || valueMm <= 0)
            {
                onBadLine?.Invoke(line);
                continue;
            }

            var part = System.IO.Path.GetFileNameWithoutExtension(parts[0].Trim());
            if (part.Length == 0) { onBadLine?.Invoke(line); continue; }

            if (!byPart.TryGetValue(part, out var values))
                byPart[part] = values = new List<double>();
            values.Add(valueMm);
        }
        return new FunctionalDimensionRegistry(byPart);
    }

    public bool IsFunctional(string partFileName, double valueMm, double toleranceMm = DefaultToleranceMm)
    {
        var part = System.IO.Path.GetFileNameWithoutExtension(partFileName);
        if (!_valuesByPart.TryGetValue(part, out var values)) return false;
        foreach (var v in values)
            if (Math.Abs(v - valueMm) <= toleranceMm) return true;
        return false;
    }
}
