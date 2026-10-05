using System.Globalization;
using System.Text;

namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Peso de UNA métrica en la función de coste: <paramref name="Weight"/> gradúa cuánto
/// importa (los "5 × cruces + 4 × leaders largos" del plan) y <paramref name="ScaleUnit"/> define
/// qué diferencia se considera "una unidad" (5 mm de leader, 1 cruce, 10 puntos de %…) — sin
/// escala, mezclar mm con % y con recuentos haría la suma un sinsentido dimensional.</summary>
public sealed record MetricWeight(string Metric, double Weight, double ScaleUnit);

/// <summary>
/// Configuración de pesos de la función de coste (plan de calibración, Fase 3) — un objeto de
/// configuración versionable (CSV con ';' y punto decimal, como el banco), NUNCA condiciones
/// dispersas. Las métricas sin peso configurado participan con peso por defecto y normalización
/// RELATIVA (|a−r| / max(|r|, 1)): así una métrica nueva del extractor puntúa razonablemente sin
/// tocar la configuración, y el fichero de pesos solo lista las que el delineante quiere primar.
/// </summary>
public sealed class SimilarityWeights
{
    public const string CsvHeader = "Metrica;Peso;EscalaUnidad";

    private readonly Dictionary<string, MetricWeight> _weights;

    public double DefaultWeight { get; }

    public SimilarityWeights(IEnumerable<MetricWeight> weights, double defaultWeight = 1.0)
    {
        _weights = new Dictionary<string, MetricWeight>(StringComparer.Ordinal);
        foreach (var w in weights)
        {
            if (w.Weight < 0 || w.ScaleUnit <= 0)
                throw new ArgumentException($"Peso/escala no válidos para '{w.Metric}' (peso ≥ 0, escala > 0).");
            _weights[w.Metric] = w;
        }
        DefaultWeight = defaultWeight;
    }

    public bool TryGet(string metric, out MetricWeight weight) => _weights.TryGetValue(metric, out weight!);

    /// <summary>
    /// Pesos por defecto, trasladando la jerarquía del plan (Fase 3): cruces y solapes son lo más
    /// caro, después leaders largos y saturación, después orden tipográfico, y la escala/estructura
    /// pesa poco (desviarse de la escala de la referencia puede ser legítimo). Peso 0 = métrica
    /// EXCLUIDA del coste (las de contexto puro, como el área de la hoja).
    /// </summary>
    public static SimilarityWeights Default => new(new[]
    {
        new MetricWeight("cruces_leader_aprox",      5.0, 1),
        new MetricWeight("solapes_texto",            5.0, 1),
        new MetricWeight("leader_larga_pct",         4.0, 5),
        new MetricWeight("leader_media_mm",          3.0, 5),
        new MetricWeight("densidad_anotaciones_pct", 3.0, 2),
        new MetricWeight("separacion_min_mm",        3.0, 2),
        new MetricWeight("alineacion_pct",           2.0, 10),
        new MetricWeight("texto_a_vista_media_mm",   2.0, 5),
        new MetricWeight("cotas_en_detalle_pct",     2.0, 10),
        new MetricWeight("equilibrio_horizontal_pct",2.0, 10),
        new MetricWeight("equilibrio_vertical_pct",  2.0, 10),
        new MetricWeight("homogeneidad_cuadrantes_pct", 1.0, 10),
        new MetricWeight("espacio_negativo_pct",     1.0, 10),
        new MetricWeight("vistas_detalle",           1.0, 1),
        new MetricWeight("escala_principal",         1.0, 0.5),
        new MetricWeight("area_util_cm2",            0.0, 1),
        new MetricWeight("curvas_total",             0.0, 1),
        new MetricWeight("circulos_completos",       0.0, 1),
        // ADN de acotación (siguientes.txt): peso 0 a propósito — la biblioteca vigente aún no
        // lleva estas métricas (A2) y PRIMARLAS es un número que solo la medida contra el
        // delineante fija (doctrina D7). Sin estas entradas, tras A2 puntuarían solas con el
        // peso por defecto y moverían el coste sin decisión del usuario.
        new MetricWeight("adn_cadenas",                   0.0, 1),
        new MetricWeight("adn_lineales_encadenadas_pct",  0.0, 10),
        new MetricWeight("adn_grupos_referencia",         0.0, 1),
        new MetricWeight("adn_direccion_horizontal_pct",  0.0, 10),
        new MetricWeight("adn_direccion_vertical_pct",    0.0, 10),
        // Propósito (comercial/montaje): es un eje de EMPAREJAMIENTO (FindNearest lo filtra en
        // duro), nunca una métrica de estilo — peso 0 SIEMPRE.
        new MetricWeight("proposito_montaje",             0.0, 1),
        new MetricWeight("adn_texto_debajo_pct",          0.0, 10),
        new MetricWeight("adn_texto_derecha_pct",         0.0, 10),
        new MetricWeight("adn_radiales_derecha_pct",      0.0, 10),
        // Firma de decisión (PLAN_EVOLUCION_DELINEANTE_VIRTUAL F9/F10): mismo contrato que adn_*.
        new MetricWeight("decision_envolvente_fuera_pct",     0.0, 10),
        new MetricWeight("decision_valores_repetidos_pct",    0.0, 10),
        new MetricWeight("decision_grupos_repetidos",         0.0, 1),
        new MetricWeight("decision_radiales_en_detalle_pct",  0.0, 10),
        new MetricWeight("decision_toleradas_pct",            0.0, 10),
        new MetricWeight("decision_roscas_pct",               0.0, 10),
        // Firma de documento (PLAN_ACCION F1/F4/F11): mismo contrato peso 0.
        new MetricWeight("document_vistas",                   0.0, 1),
        new MetricWeight("document_iso_count",                0.0, 1),
        new MetricWeight("document_vista_principal_pct",      0.0, 10),
        new MetricWeight("document_ocupacion_pct",            0.0, 10),
        new MetricWeight("document_balance_h_pct",            0.0, 10),
        new MetricWeight("document_balance_v_pct",            0.0, 10),
        new MetricWeight("document_escala_modal",             0.0, 0.5),
        // C2/E7: sin esta entrada, tras regenerar la biblioteca puntuaría sola con el peso por
        // defecto (1,0) y movería el coste sin decisión del usuario — mismo contrato que adn_*.
        new MetricWeight("document_seccion_count",            0.0, 1),
    });

    public string ToCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine(CsvHeader);
        foreach (var w in _weights.Values.OrderBy(w => w.Metric, StringComparer.OrdinalIgnoreCase))
            sb.AppendLine(FormattableString.Invariant($"{w.Metric};{w.Weight:0.##};{w.ScaleUnit:0.####}"));
        return sb.ToString();
    }

    /// <summary>Parseo con fallo ALTO en línea malformada (regla de los ficheros de calibración);
    /// tolera vacías, comentarios '#' y cabecera. Acepta coma o punto decimal.</summary>
    public static SimilarityWeights ParseCsv(string text)
    {
        var weights = new List<MetricWeight>();
        var lineNumber = 0;
        foreach (var raw in text.Split('\n'))
        {
            lineNumber++;
            var line = raw.TrimEnd('\r').Trim();
            if (line.Length == 0 || line.StartsWith('#') ||
                line.StartsWith("Metrica;", StringComparison.Ordinal)) continue;

            var fields = line.Split(';');
            if (fields.Length != 3
                || !double.TryParse(fields[1].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var weight)
                || !double.TryParse(fields[2].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var scale))
            {
                throw new FormatException($"Línea {lineNumber} del fichero de pesos malformada: '{line}'.");
            }
            weights.Add(new MetricWeight(fields[0].Trim(), weight, scale));
        }
        return new SimilarityWeights(weights);
    }
}

/// <summary>Contribución de una métrica al coste total: referencia, valor obtenido y coste
/// (peso × diferencia normalizada). Ordenadas de mayor a menor coste en el resultado, para que
/// "qué separa este plano de la referencia" se lea de arriba abajo.</summary>
public sealed record MetricContribution(string Metric, double Reference, double Actual, double Weight, double Cost);

/// <summary>
/// Resultado de comparar dos vectores: coste total continuo (0 = indistinguible de la
/// referencia en lo ponderado) y el desglose por métrica. Las métricas presentes en un solo lado
/// se listan aparte y NO puntúan: un extractor más nuevo en un lado no debe fabricar coste.
/// </summary>
public sealed class SimilarityResult
{
    public double TotalCost { get; }
    public IReadOnlyList<MetricContribution> Contributions { get; }
    public IReadOnlyList<string> OnlyInReference { get; }
    public IReadOnlyList<string> OnlyInActual { get; }

    public SimilarityResult(
        double totalCost, IReadOnlyList<MetricContribution> contributions,
        IReadOnlyList<string> onlyInReference, IReadOnlyList<string> onlyInActual)
    {
        TotalCost = totalCost;
        Contributions = contributions;
        OnlyInReference = onlyInReference;
        OnlyInActual = onlyInActual;
    }

    /// <summary>Informe legible: coste total y las métricas que más separan, primero.</summary>
    public string ToText(int topContributions = 12)
    {
        var sb = new StringBuilder();
        sb.AppendLine(FormattableString.Invariant($"Coste total: {TotalCost:0.###}"));
        foreach (var c in Contributions.Where(c => c.Cost > 0).Take(topContributions))
            sb.AppendLine(FormattableString.Invariant(
                $"- {c.Metric}: referencia {c.Reference:0.##}, obtenido {c.Actual:0.##} → coste {c.Cost:0.###}"));
        if (OnlyInReference.Count > 0)
            sb.AppendLine($"Solo en la referencia (no puntúan): {string.Join(", ", OnlyInReference)}.");
        if (OnlyInActual.Count > 0)
            sb.AppendLine($"Solo en el resultado (no puntúan): {string.Join(", ", OnlyInActual)}.");
        return sb.ToString();
    }
}

/// <summary>
/// Compara dos <see cref="FeatureVector"/> y devuelve una distancia multidimensional ponderada
/// (plan de calibración, Fase 3): la diferencia entre "el plano del delineante" y "el plano
/// generado" deja de ser subjetiva y pasa a ser un número continuo que un optimizador puede
/// minimizar. Puro y determinista; no conoce Inventor ni parámetros del generador.
/// </summary>
public static class SimilarityEngine
{
    public static SimilarityResult Compare(FeatureVector reference, FeatureVector actual, SimilarityWeights? weights = null)
    {
        var w = weights ?? SimilarityWeights.Default;
        var contributions = new List<MetricContribution>();
        var onlyReference = new List<string>();

        foreach (var metric in reference.Names)
        {
            if (!actual.TryGet(metric, out var actualValue))
            {
                onlyReference.Add(metric);
                continue;
            }

            var referenceValue = reference[metric];
            double weight, normalizedDiff;
            if (w.TryGet(metric, out var mw))
            {
                weight = mw.Weight;
                normalizedDiff = Math.Abs(actualValue - referenceValue) / mw.ScaleUnit;
            }
            else
            {
                // Métrica sin configurar: peso por defecto y normalización relativa — razonable
                // sin mantenimiento, y el desglose la hace visible para configurarla si importa.
                weight = w.DefaultWeight;
                normalizedDiff = Math.Abs(actualValue - referenceValue) / Math.Max(Math.Abs(referenceValue), 1.0);
            }

            contributions.Add(new MetricContribution(
                metric, referenceValue, actualValue, weight, weight * normalizedDiff));
        }

        var onlyActual = actual.Names.Where(n => !reference.TryGet(n, out _)).ToList();

        return new SimilarityResult(
            contributions.Sum(c => c.Cost),
            contributions.OrderByDescending(c => c.Cost).ThenBy(c => c.Metric, StringComparer.Ordinal).ToList(),
            onlyReference,
            onlyActual);
    }
}
