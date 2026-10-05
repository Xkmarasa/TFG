using System.Globalization;
using System.Text;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Semantics;

/// <summary>Etiqueta semántica de un componente (vocabulario.md, "SemanticTags"): la categoría de la
/// ontología deducida del VOCABULARIO (nombre/descripción/part number), con su CONFIANZA combinada de
/// varias fuentes y los términos que la dispararon. Genera conocimiento, no decisiones.</summary>
public sealed record SemanticTag(
    OntologyCategory Category,
    double Confidence,
    IReadOnlyList<string> MatchedTerms,
    string Reason)
{
    public string Summary() =>
        Category == OntologyCategory.Unknown
            ? "sin categoría semántica reconocida"
            : $"{Category} (confianza {Confidence:0.00}" +
              (MatchedTerms.Count == 0 ? "" : $"; términos: {string.Join(", ", MatchedTerms)}") + ")";
}

/// <summary>
/// DICCIONARIO de vocabulario (vocabulario.md, "Diccionario configurable"): término normalizado →
/// <see cref="OntologyCategory"/>. Trae un <see cref="Default"/> embebido (para funcionar sin
/// configuración) y admite AMPLIACIÓN sin recompilar vía <see cref="FromLines"/> (formato
/// <c>termino;Categoria</c>, la convención CSV del proyecto — misma idea que el JSON del plan). Los
/// SINÓNIMOS son simplemente varios términos que apuntan a la misma categoría.
/// </summary>
public sealed class SemanticVocabulary
{
    private readonly IReadOnlyList<(string Term, OntologyCategory Category)> _entries;

    private SemanticVocabulary(IEnumerable<(string Term, OntologyCategory Category)> entries) =>
        // Términos más largos primero: "soporte motor" (Montaje) gana a "motor" (Funcional).
        _entries = entries
            .Select(e => (Term: SemanticVocabularyEngine.Normalize(e.Term), e.Category))
            .Where(e => e.Term.Length > 0)
            .OrderByDescending(e => e.Term.Length)
            .ToList();

    /// <summary>Mejor coincidencia (término MÁS LARGO contenido en el texto ya normalizado) o null.</summary>
    public (string Term, OntologyCategory Category)? BestMatch(string normalizedText)
    {
        if (string.IsNullOrEmpty(normalizedText)) return null;
        foreach (var entry in _entries) // ya ordenados por longitud desc
            if (normalizedText.Contains(entry.Term, StringComparison.Ordinal))
                return entry;
        return null;
    }

    public static SemanticVocabulary FromEntries(IEnumerable<(string Term, OntologyCategory Category)> entries) =>
        new(entries);

    /// <summary>Parsea líneas <c>termino;Categoria</c> (o <c>termino=Categoria</c>) EXTENDIENDO el
    /// diccionario por defecto. Líneas vacías o con '#' se ignoran; categoría desconocida → aviso y
    /// se salta (no rompe).</summary>
    public static SemanticVocabulary FromLines(IEnumerable<string> lines, Action<string>? onBadLine = null)
    {
        var entries = new List<(string, OntologyCategory)>(DefaultEntries);
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var parts = line.Split(new[] { ';', '=', ',' }, 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || !Enum.TryParse<OntologyCategory>(parts[1], ignoreCase: true, out var cat))
            {
                onBadLine?.Invoke(raw);
                continue;
            }
            entries.Add((parts[0], cat));
        }
        return new SemanticVocabulary(entries);
    }

    /// <summary>Vocabulario por defecto embebido — cubre las categorías con los EJEMPLOS del plan.</summary>
    public static SemanticVocabulary Default { get; } = new(DefaultEntries);

    private static IEnumerable<(string, OntologyCategory)> DefaultEntries => new (string, OntologyCategory)[]
    {
        // Estructural
        ("cartela", OntologyCategory.Estructural), ("riostra", OntologyCategory.Estructural),
        ("larguero", OntologyCategory.Estructural), ("travesaño", OntologyCategory.Estructural),
        ("montante", OntologyCategory.Estructural), ("costilla", OntologyCategory.Estructural),
        ("refuerzo", OntologyCategory.Estructural), ("perfil", OntologyCategory.Estructural),
        ("viga", OntologyCategory.Estructural), ("marco", OntologyCategory.Estructural),
        ("escuadra", OntologyCategory.Estructural), ("gusset", OntologyCategory.Estructural),
        ("bastidor", OntologyCategory.Estructural), ("pilar", OntologyCategory.Estructural),
        // Funcional
        ("motoreductor", OntologyCategory.Funcional), ("motor", OntologyCategory.Funcional),
        ("reductor", OntologyCategory.Funcional), ("polea", OntologyCategory.Funcional),
        ("rodamiento", OntologyCategory.Funcional), ("casquillo", OntologyCategory.Funcional),
        ("tensor", OntologyCategory.Funcional), ("tambor", OntologyCategory.Funcional),
        ("eje", OntologyCategory.Funcional),
        // Montaje (multipalabra primero por longitud)
        ("placa anclaje", OntologyCategory.Montaje), ("soporte motor", OntologyCategory.Montaje),
        ("placa base", OntologyCategory.Montaje), ("anclaje", OntologyCategory.Montaje),
        ("orejeta", OntologyCategory.Montaje), ("brida", OntologyCategory.Montaje),
        ("soporte", OntologyCategory.Montaje), ("placa", OntologyCategory.Montaje),
        ("base", OntologyCategory.Montaje), ("pata", OntologyCategory.Montaje),
        // Seguridad
        ("parachoques", OntologyCategory.Seguridad), ("protector", OntologyCategory.Seguridad),
        ("resguardo", OntologyCategory.Seguridad), ("limitador", OntologyCategory.Seguridad),
        ("barandilla", OntologyCategory.Seguridad), ("defensa", OntologyCategory.Seguridad),
        ("tope", OntologyCategory.Seguridad),
        // Instrumentación
        ("celula carga", OntologyCategory.Instrumentacion), ("final carrera", OntologyCategory.Instrumentacion),
        ("interruptor", OntologyCategory.Instrumentacion), ("encoder", OntologyCategory.Instrumentacion),
        ("detector", OntologyCategory.Instrumentacion), ("sensor", OntologyCategory.Instrumentacion),
        ("celula", OntologyCategory.Instrumentacion),
        // Movimiento
        ("corredera", OntologyCategory.Movimiento), ("bisagra", OntologyCategory.Movimiento),
        ("rodillo", OntologyCategory.Movimiento), ("carril", OntologyCategory.Movimiento),
        ("patin", OntologyCategory.Movimiento), ("guia", OntologyCategory.Movimiento),
        // Protección
        ("carenado", OntologyCategory.Proteccion), ("cubierta", OntologyCategory.Proteccion),
        ("capot", OntologyCategory.Proteccion), ("tapa", OntologyCategory.Proteccion),
        // Comercial
        ("tornillo", OntologyCategory.Comercial), ("tuerca", OntologyCategory.Comercial),
        ("arandela", OntologyCategory.Comercial), ("esparrago", OntologyCategory.Comercial),
    };
}

/// <summary>
/// MOTOR DE VOCABULARIO SEMÁNTICO (vocabulario.md, módulo <c>Core/Semantics</c>): deduce la
/// <see cref="OntologyCategory"/> de un componente combinando VARIAS fuentes de texto
/// (Descripción, DisplayName, FileName, Part Number) contra el <see cref="SemanticVocabulary"/>, cada
/// una con su peso de confianza. La confianza total combina las fuentes que coinciden en la MISMA
/// categoría por "noisy-OR" (1 − Π(1 − wᵢ)) — dos señales débiles concordantes suman confianza, como
/// en el ejemplo del plan (nombre 0,55 + descripción 0,90 → 0,93). Puro y determinista.
///
/// ⚠️ Es la evolución CONFIGURABLE y multi-fuente del <c>ComponentFunctionEngine</c> (77ª, 12 keywords
/// por nombre). Aquí se SURFACEA como conocimiento (etiqueta + confianza); que los consumidores
/// (planner/QA/perfiles) DECIDAN con ella cambia la salida y sigue gated a corrida. El aprendizaje
/// AUTOMÁTICO del vocabulario (extractor sobre todos los .iam/.ipt/.idw con estadísticas de uso) exige
/// COM + volumen de proyectos — gated, como el mining de plan_ev__automatic/grammar.
/// </summary>
public static class SemanticVocabularyEngine
{
    private static readonly (Func<InventorComponentInfo, string?> Source, double Weight, string Name)[] Sources =
    {
        (c => c.Description, 0.90, "descripción"),
        (c => c.DisplayName, 0.60, "nombre"),
        (c => c.FileName,    0.50, "fichero"),
        (c => c.PartNumber,  0.40, "part number"),
        // F2d parcial (85ª): fuentes que el DTO YA transporta — puro, sin tocar el lector COM.
        // El material a veces nombra la naturaleza ("chapa", "policarbonato") y las CARPETAS del
        // proyecto suelen nombrar el subsistema ("10-300 Escalera", "Barandillas"). Solo el
        // directorio (el nombre de fichero ya es fuente propia). Pesos bajos: señal indirecta.
        (c => c.Material, 0.35, "material"),
        (c => string.IsNullOrWhiteSpace(c.FullPath) ? null : System.IO.Path.GetDirectoryName(c.FullPath), 0.30, "carpeta"),
    };

    public static SemanticTag Classify(InventorComponentInfo component, SemanticVocabulary? vocabulary = null)
    {
        var vocab = vocabulary ?? SemanticVocabulary.Default;

        // Por categoría: pesos de las fuentes que la eligieron + términos que la dispararon.
        var weightsByCategory = new Dictionary<OntologyCategory, List<double>>();
        var termsByCategory = new Dictionary<OntologyCategory, SortedSet<string>>();

        foreach (var (source, weight, _) in Sources)
        {
            var text = Normalize(source(component) ?? "");
            var match = vocab.BestMatch(text);
            if (match is not { } m) continue;

            if (!weightsByCategory.TryGetValue(m.Category, out var weights))
                weightsByCategory[m.Category] = weights = new List<double>();
            weights.Add(weight);

            if (!termsByCategory.TryGetValue(m.Category, out var terms))
                termsByCategory[m.Category] = terms = new SortedSet<string>(StringComparer.Ordinal);
            terms.Add(m.Term);
        }

        if (weightsByCategory.Count == 0)
            return new SemanticTag(OntologyCategory.Unknown, 0,
                Array.Empty<string>(), "ningún término de vocabulario reconocido en nombre/descripción/part number.");

        // Confianza por categoría (noisy-OR) y elección determinista (mayor confianza; empate →
        // menor valor de enum).
        var best = weightsByCategory
            .Select(kv => (Category: kv.Key, Confidence: NoisyOr(kv.Value)))
            .OrderByDescending(x => x.Confidence)
            .ThenBy(x => (int)x.Category)
            .First();

        var matchedTerms = termsByCategory[best.Category].ToList();
        return new SemanticTag(best.Category, Math.Round(best.Confidence, 3), matchedTerms,
            $"vocabulario: {string.Join(", ", matchedTerms)} → {best.Category}.");
    }

    private static double NoisyOr(IReadOnlyList<double> weights)
    {
        var complement = 1.0;
        foreach (var w in weights) complement *= 1.0 - Math.Clamp(w, 0, 1);
        return 1.0 - complement;
    }

    /// <summary>Normaliza texto para el emparejamiento: minúsculas invariantes y SIN diacríticos
    /// (así "peldaño"→"peldano", "célula"→"celula"), coherente en diccionario y en la entrada.</summary>
    public static string Normalize(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var lowered = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(lowered.Length);
        foreach (var ch in lowered)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
