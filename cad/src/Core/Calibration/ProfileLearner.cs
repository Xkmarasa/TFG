using System.Globalization;
using System.Text;

namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Calibración vigente de UNA familia: el mejor conjunto de parámetros conocido, el
/// coste con el que se midió, cuántas evaluaciones acumula, cuándo se actualizó (texto que
/// aporta el llamador — el dominio no lee el reloj) y CONTRA QUÉ referencia se midió el coste.
/// La referencia importa (54ª, medido): un coste solo es comparable con otro de la MISMA
/// referencia — 27 contra la corrida pre-lote del propio generador no es "mejor" que 127 contra
/// los 227 planos del delineante; son escalas distintas de problemas distintos.</summary>
public sealed record CalibratedProfile(
    PartFamily Family,
    ParameterSet Parameters,
    double BestCost,
    int Evaluations,
    string UpdatedAt,
    string Reference = "");

/// <summary>
/// Mantiene la calibración POR FAMILIA de pieza (plan de calibración, Fases 6 y 7): al comenzar
/// un plano se pide <see cref="GetOrNull"/> de su familia; al terminar una optimización se ofrece
/// el resultado con <see cref="Learn"/> y solo se adopta si MEJORA el coste registrado — la misma
/// regla "mantener o mejorar" del banco de pruebas, aplicada a la calibración continua: con el
/// tiempo cada familia converge hacia configuraciones cada vez más eficaces y nunca empeora por
/// una corrida desafortunada. Puro dominio; la persistencia (CSV versionable) es de Infrastructure.
/// </summary>
public sealed class ProfileLearner
{
    public const string CsvHeader = "Familia;Coste;Evaluaciones;Actualizado;Parametros;Referencia";

    private readonly Dictionary<PartFamily, CalibratedProfile> _profiles = new();

    public ProfileLearner(IEnumerable<CalibratedProfile>? existing = null)
    {
        if (existing == null) return;
        foreach (var p in existing) _profiles[p.Family] = p;
    }

    public IReadOnlyCollection<CalibratedProfile> Profiles => _profiles.Values;

    public CalibratedProfile? GetOrNull(PartFamily family) =>
        _profiles.TryGetValue(family, out var profile) ? profile : null;

    /// <summary>
    /// Ofrece el resultado de una optimización para la familia. Se adopta si no había
    /// calibración, si la REFERENCIA cambió (54ª: los costes de referencias distintas no son
    /// comparables — la nueva referencia REINICIA el listón; sin esto, los perfiles entrenados
    /// contra el pasado del generador bloqueaban para siempre el aprendizaje del estilo del
    /// delineante), o si con la misma referencia el coste MEJORA estrictamente. Las evaluaciones
    /// se acumulan siempre (miden cuánta búsqueda lleva invertida la familia). Devuelve true si
    /// la calibración cambió.
    /// </summary>
    public bool Learn(
        PartFamily family, ParameterSet parameters, double cost, int evaluations,
        string updatedAt, string reference = "")
    {
        var current = GetOrNull(family);
        var accumulated = (current?.Evaluations ?? 0) + evaluations;

        var sameReference = current != null &&
            string.Equals(current.Reference, reference, StringComparison.Ordinal);
        if (current != null && sameReference && cost >= current.BestCost)
        {
            _profiles[family] = current with { Evaluations = accumulated };
            return false;
        }

        _profiles[family] = new CalibratedProfile(family, parameters, cost, accumulated, updatedAt, reference);
        return true;
    }

    /// <summary>CSV versionable (';', punto decimal, familias ordenadas): el diff de git enseña
    /// exactamente qué familia cambió de calibración y a qué coste. Los parámetros viajan en una
    /// celda con el formato canónico <c>nombre=valor|nombre=valor</c>.</summary>
    public string ToCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine(CsvHeader);
        foreach (var p in _profiles.Values.OrderBy(p => p.Family.ToString(), StringComparer.Ordinal))
        {
            sb.AppendLine(FormattableString.Invariant(
                $"{p.Family};{p.BestCost:0.####};{p.Evaluations};{p.UpdatedAt};{p.Parameters.CanonicalKey()};{p.Reference}"));
        }
        return sb.ToString();
    }

    /// <summary>Parseo con fallo ALTO en líneas malformadas (fichero de calibración corrupto =
    /// error visible, no una familia perdida en silencio); tolera vacías, '#' y cabecera.</summary>
    public static ProfileLearner ParseCsv(string text)
    {
        var profiles = new List<CalibratedProfile>();
        var lineNumber = 0;
        foreach (var raw in text.Split('\n'))
        {
            lineNumber++;
            var line = raw.TrimEnd('\r').Trim();
            if (line.Length == 0 || line.StartsWith('#') ||
                line.StartsWith("Familia;", StringComparison.Ordinal)) continue;

            // 5 campos = formato histórico sin referencia (se lee como referencia vacía: la
            // siguiente calibración con referencia nombrada reiniciará su listón); 6 = vigente.
            var fields = line.Split(';');
            if (fields.Length is not (5 or 6)
                || !Enum.TryParse<PartFamily>(fields[0].Trim(), out var family)
                || !double.TryParse(fields[1].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var cost)
                || !int.TryParse(fields[2].Trim(), out var evaluations))
            {
                throw new FormatException($"Línea {lineNumber} del fichero de perfiles calibrados malformada: '{line}'.");
            }

            profiles.Add(new CalibratedProfile(
                family, ParseParameters(fields[4].Trim(), lineNumber, line), cost, evaluations,
                fields[3].Trim(), fields.Length == 6 ? fields[5].Trim() : ""));
        }
        return new ProfileLearner(profiles);
    }

    private static ParameterSet ParseParameters(string cell, int lineNumber, string line)
    {
        var values = new List<KeyValuePair<string, double>>();
        if (cell.Length == 0) return new ParameterSet(values);

        foreach (var pair in cell.Split('|'))
        {
            var eq = pair.IndexOf('=');
            if (eq <= 0
                || !double.TryParse(pair[(eq + 1)..].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                throw new FormatException($"Línea {lineNumber} del fichero de perfiles calibrados malformada (parámetro '{pair}'): '{line}'.");
            }
            values.Add(new KeyValuePair<string, double>(pair[..eq].Trim(), value));
        }
        return new ParameterSet(values);
    }
}
