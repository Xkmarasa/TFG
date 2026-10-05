using System.Globalization;
using System.Text;

namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Un plano de referencia de la biblioteca: su nombre y su vector de características.</summary>
public sealed record ReferenceEntry(string Name, FeatureVector Vector);

/// <summary>
/// BIBLIOTECA de planos de referencia del delineante (plan de calibración, Fases 2 y 8): el
/// "archivo de calibración" único (<c>calibracion-referencias.csv</c>) que condensa todos los
/// planos ya acotados a mano en vectores comparables. A diferencia de la carpeta de
/// <c>*.features.csv</c> (que casa por NOMBRE y sirve para comparar la misma pieza), la
/// biblioteca empareja por SIMILITUD ESTRUCTURAL: un plano generado se compara contra la
/// referencia que más se le parece en contexto (nº de cotas, vistas, agujeros, escala, tamaño de
/// hoja…) aunque sea de otra pieza — así CUALQUIER plano del delineante enseña estilo, no solo
/// los del mismo proyecto.
///
/// CSV en formato largo (<c>Plano;Metrica;Valor</c>): una fila por métrica, versionable y con
/// diffs legibles; fallo ALTO al parsear (regla de los ficheros de calibración). Puro dominio.
/// </summary>
public sealed class ReferenceLibrary
{
    public const string CsvHeader = "Plano;Metrica;Valor";

    /// <summary>
    /// Métrica de PROPÓSITO del plano (aprendizaje a dos niveles): 0 = COMERCIAL (pieza .ipt,
    /// cotas de fabricación), 1 = MONTAJE (.iam, cotas de posición). La estampan los lectores
    /// que CONOCEN el origen (el exportador de la generación por el tipo de componente; el
    /// lector de .idw por el modelo que referencia la vista) — el extractor nunca la inventa
    /// desde el snapshot. Ausente = desconocido (bibliotecas antiguas siguen funcionando).
    /// </summary>
    public const string PurposeMetric = "proposito_montaje";

    /// <summary>Propósito declarado de un vector: 0/1, o null si el vector no lo lleva.</summary>
    public static int? PurposeOf(FeatureVector vector) =>
        vector.TryGet(PurposeMetric, out var p) ? (int)Math.Round(p) : null;

    /// <summary>
    /// Métricas de CONTEXTO con las que se decide "qué referencia se parece a este plano":
    /// describen QUÉ ES el plano (tamaño, nº de vistas/cotas, features redondas, escala), no
    /// CÓMO está presentado — las de presentación son justo lo que se quiere aprender, y usarlas
    /// para emparejar sesgaría la elección hacia "la referencia que ya se parece a mi resultado".
    /// </summary>
    public static readonly IReadOnlyList<string> ContextMetrics = new[]
    {
        "vistas_total", "vistas_detalle", "cotas_total", "cotas_lineales",
        "cotas_radiales", "cotas_diametrales", "cotas_angulares",
        "circulos_completos", "escala_principal", "area_util_cm2",
    };

    private readonly List<ReferenceEntry> _entries;

    public ReferenceLibrary(IEnumerable<ReferenceEntry> entries)
    {
        _entries = new List<ReferenceEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            if (!seen.Add(entry.Name))
                throw new ArgumentException($"Plano duplicado en la biblioteca de referencias: '{entry.Name}'.");
            _entries.Add(entry);
        }
    }

    public int Count => _entries.Count;
    public IReadOnlyList<ReferenceEntry> Entries => _entries;

    public ReferenceEntry? TryGetByName(string name) =>
        _entries.FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// La referencia estructuralmente MÁS PARECIDA al candidato, o null si ninguna queda por
    /// debajo de <paramref name="maxContextDistance"/> (un plano sin referencia razonable no debe
    /// puntuar contra una cualquiera — mejor fuera del coste, con aviso). Distancia = media de
    /// las diferencias relativas de las métricas de contexto presentes en ambos lados.
    /// Determinista: a igual distancia gana el nombre menor.
    /// PROPÓSITO (aprendizaje a dos niveles): si candidato Y referencia declaran
    /// <see cref="PurposeMetric"/>, deben COINCIDIR — un plano de pieza (comercial) jamás se
    /// empareja con uno de montaje aunque sus recuentos se parezcan. Con el propósito ausente en
    /// cualquiera de los lados no se filtra (compatibilidad con bibliotecas sin regenerar).
    /// </summary>
    public (ReferenceEntry Entry, double Distance)? FindNearest(FeatureVector candidate, double maxContextDistance = 1.0)
    {
        ReferenceEntry? best = null;
        var bestDistance = double.MaxValue;
        var candidatePurpose = PurposeOf(candidate);

        foreach (var entry in _entries.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (candidatePurpose is int cp && PurposeOf(entry.Vector) is int ep && cp != ep)
                continue; // frontera dura comercial↔montaje

            var distance = ContextDistance(candidate, entry.Vector);
            if (distance < bestDistance - 1e-12)
            {
                best = entry;
                bestDistance = distance;
            }
        }

        return best != null && bestDistance <= maxContextDistance ? (best, bestDistance) : null;
    }

    /// <summary>Distancia de contexto [0,∞): 0 = mismo tipo de plano. Solo cuentan las métricas
    /// de contexto presentes en AMBOS vectores; sin ninguna común, distancia infinita.</summary>
    public static double ContextDistance(FeatureVector a, FeatureVector b)
    {
        var total = 0.0;
        var count = 0;
        foreach (var metric in ContextMetrics)
        {
            if (!a.TryGet(metric, out var va) || !b.TryGet(metric, out var vb)) continue;
            total += Math.Abs(va - vb) / Math.Max(Math.Max(Math.Abs(va), Math.Abs(vb)), 1.0);
            count++;
        }
        return count > 0 ? total / count : double.MaxValue;
    }

    /// <summary>CSV largo, ordenado por plano y con las métricas en el orden de su vector —
    /// estable: regenerar la biblioteca desde los mismos planos da el mismo fichero.</summary>
    public string ToCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine(CsvHeader);
        foreach (var entry in _entries.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
            foreach (var metric in entry.Vector.Names)
                sb.AppendLine(FormattableString.Invariant($"{entry.Name};{metric};{entry.Vector[metric]:0.####}"));
        return sb.ToString();
    }

    /// <summary>Parseo con fallo ALTO en líneas malformadas; tolera vacías, '#' y cabecera.</summary>
    public static ReferenceLibrary ParseCsv(string text)
    {
        var byPlano = new Dictionary<string, List<KeyValuePair<string, double>>>(StringComparer.OrdinalIgnoreCase);
        var order = new List<string>();
        var lineNumber = 0;

        foreach (var raw in text.Split('\n'))
        {
            lineNumber++;
            var line = raw.TrimEnd('\r').Trim();
            if (line.Length == 0 || line.StartsWith('#') ||
                line.StartsWith("Plano;", StringComparison.Ordinal)) continue;

            var fields = line.Split(';');
            if (fields.Length != 3
                || fields[0].Trim().Length == 0
                || fields[1].Trim().Length == 0
                || !double.TryParse(fields[2].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                throw new FormatException($"Línea {lineNumber} de la biblioteca de referencias malformada: '{line}'.");
            }

            var name = fields[0].Trim();
            if (!byPlano.TryGetValue(name, out var metrics))
            {
                byPlano[name] = metrics = new List<KeyValuePair<string, double>>();
                order.Add(name);
            }
            metrics.Add(new KeyValuePair<string, double>(fields[1].Trim(), value));
        }

        return new ReferenceLibrary(order.Select(name =>
            new ReferenceEntry(name, new FeatureVector(byPlano[name]))));
    }
}
