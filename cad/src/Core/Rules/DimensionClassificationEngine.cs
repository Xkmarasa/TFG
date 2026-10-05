namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Tipo de cota recuperada, en términos de DOMINIO (sin COM): la capa Inventor mapea el tipo
/// concreto de <c>GeneralDimension</c> a este enum y el motor clasifica sin conocer Inventor.
/// </summary>
public enum RetrievedDimensionKind
{
    Linear,
    Radius,
    Diameter,
    Angular,
    Other,
}

/// <summary>
/// Resultado de clasificar una cota: la categoría más los METADATOS que piden la skill
/// `dimension-classification` y la revisión — qué regla decidió, con qué confianza y por qué,
/// y las ETIQUETAS semánticas (plan v3 punto 4). Hoy el pipeline solo consume
/// <see cref="Classification"/>; el resto queda disponible para log/QA/informes/perfiles
/// futuros sin re-clasificar.
/// </summary>
public sealed record DimensionClassificationResult(
    DimensionClassification Classification,
    string Rule,
    double Confidence,
    string Reason,
    IReadOnlyList<string>? Tags = null)
{
    public bool HasTag(string tag) => Tags?.Contains(tag) == true;
}

/// <summary>
/// Una regla de clasificación: decide o se abstiene (null). Las reglas se evalúan por
/// <see cref="Priority"/> ascendente y gana la PRIMERA que decide — el orden es parte del
/// contrato (p.ej. el paréntesis de referencia manda sobre el tipo de la cota).
/// </summary>
public interface IDimensionClassificationRule
{
    string Name { get; }
    int Priority { get; }
    DimensionClassificationResult? TryClassify(RetrievedDimensionKind kind, string? text);
}

/// <summary>
/// Una regla de ETIQUETADO semántico (plan v3 punto 4): a diferencia de la clasificación
/// (primera regla que decide, gana), las etiquetas se ACUMULAN — toda regla que reconozca algo
/// en la cota aporta su tag. Las etiquetas NO cambian la categoría primaria (contrato: los
/// planos actuales salen idénticos); enriquecen los metadatos para perfiles/QA futuros
/// (p.ej. un perfil Inspection podrá mostrar también las Manufacturing etiquetadas
/// 'tolerancia'). Semántica que exige contexto geométrico (cara de contacto → Assembly, cotas
/// de control → QA) queda fuera A PROPÓSITO: el motor solo ve (tipo, texto) y añadir esa
/// superficie sin un consumidor real sería especulativo.
/// </summary>
public interface IDimensionTaggingRule
{
    string Name { get; }
    /// <summary>Devuelve el tag si la cota lo merece; null para abstenerse.</summary>
    string? TryTag(RetrievedDimensionKind kind, string? text);
}

/// <summary>
/// Motor de clasificación de cotas (mejora 36ª tanda): sustituye la heurística inline
/// <c>InferClassification</c> del pipeline por un Rule Engine pequeño en Core, testeable y
/// extensible (skill `dimension-classification`: reglas con prioridad, confianza y razón).
///
/// ⚠️ CONTRATO DE COMPORTAMIENTO: el juego de reglas por defecto reproduce EXACTAMENTE la
/// heurística previa del pipeline (35ª tanda y anteriores) — paréntesis → Reference;
/// radio/⌀ → Manufacturing; angular → Assembly; resto → Manufacturing — porque la corrida de
/// validación pendiente exige salida idéntica 1:1. Las reglas NUEVAS con semántica distinta
/// (tolerancias → Inspection, cara de contacto → Assembly…) se añaden POST-validación: basta
/// registrar otra <see cref="IDimensionClassificationRule"/> con su prioridad, sin tocar el
/// pipeline.
/// </summary>
public static class DimensionClassificationEngine
{
    /// <summary>Texto entre paréntesis: cota de REFERENCIA (conducida/driven) — el formato
    /// '(...)' lo pone el propio Inventor y es inequívoco; manda sobre el tipo de cota.</summary>
    private sealed class ReferenceParenthesesRule : IDimensionClassificationRule
    {
        public string Name => "referencia-parentesis";
        public int Priority => 10;

        public DimensionClassificationResult? TryClassify(RetrievedDimensionKind kind, string? text)
        {
            if (text == null || !text.StartsWith("(") || !text.EndsWith(")")) return null;
            return new DimensionClassificationResult(
                DimensionClassification.Reference, Name, 1.0,
                "El texto va entre paréntesis: cota conducida (driven), no de fabricación propia.");
        }
    }

    /// <summary>Radios y diámetros: geometría de fabricación (taladros, curvados, cantos).</summary>
    private sealed class RadialManufacturingRule : IDimensionClassificationRule
    {
        public string Name => "radial-fabricacion";
        public int Priority => 20;

        public DimensionClassificationResult? TryClassify(RetrievedDimensionKind kind, string? text)
        {
            if (kind is not (RetrievedDimensionKind.Radius or RetrievedDimensionKind.Diameter)) return null;
            return new DimensionClassificationResult(
                DimensionClassification.Manufacturing, Name, 0.9,
                "Radio/diámetro: geometría que la fabricación necesita (taladro, curvado, canto).");
        }
    }

    /// <summary>Angulares: heredado de la heurística previa — un ángulo suele describir la
    /// relación entre caras/piezas (montaje) más que una operación de fabricación.</summary>
    private sealed class AngularAssemblyRule : IDimensionClassificationRule
    {
        public string Name => "angular-montaje";
        public int Priority => 30;

        public DimensionClassificationResult? TryClassify(RetrievedDimensionKind kind, string? text)
        {
            if (kind != RetrievedDimensionKind.Angular) return null;
            return new DimensionClassificationResult(
                DimensionClassification.Assembly, Name, 0.6,
                "Cota angular: orientación relativa entre caras/piezas (criterio heredado).");
        }
    }

    /// <summary>Red de seguridad: siempre decide. Sin evidencia en contra, una Model Dimension
    /// recuperada es información de fabricación (mejor conservarla de más que filtrarla).</summary>
    private sealed class DefaultManufacturingRule : IDimensionClassificationRule
    {
        public string Name => "fabricacion-por-defecto";
        public int Priority => int.MaxValue;

        public DimensionClassificationResult? TryClassify(RetrievedDimensionKind kind, string? text) =>
            new DimensionClassificationResult(
                DimensionClassification.Manufacturing, Name, 0.5,
                "Sin regla específica: una Model Dimension recuperada se asume de fabricación.");
    }

    /// <summary>Tag «tolerancia» (plan v3 punto 4): la cota lleva tolerancia explícita — «±»,
    /// ajuste ISO (40H7, ⌀25g6) o límites superior/inferior apilados. Una cota tolerada es
    /// candidata natural del perfil Inspection; hoy sigue mostrándose donde siempre.</summary>
    private sealed class ToleranceTagRule : IDimensionTaggingRule
    {
        public string Name => "tolerancia";

        public string? TryTag(RetrievedDimensionKind kind, string? text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (text.Contains('±')) return "tolerancia";
            // Ajuste ISO: dígito seguido (con espacio opcional) de 1-2 letras + 1-2 dígitos al
            // final de palabra — «40H7», «25 g6». La primera letra nunca es x/X (excluye el
            // chaflán «2x45°») y las roscas («M8x1») no cumplen el patrón (la M precede al número).
            if (System.Text.RegularExpressions.Regex.IsMatch(text, @"\d\s*[A-WYZa-wyz][A-Za-z]?\d{1,2}\b")
                && !ThreadTagRule.LooksLikeThread(text))
                return "tolerancia";
            // Límites apilados «+0,1 −0,2»: un + y un − tras el valor (el − de un valor
            // negativo iría al principio).
            var plus = text.IndexOf('+', 1);
            var minus = text.IndexOf('-', 1);
            if (plus > 0 && minus > 0) return "tolerancia";
            return null;
        }
    }

    /// <summary>Tag «rosca»: designación de rosca métrica (M8, M12x1,5), gas (G1/2) o
    /// unificada (UNC/UNF) — información de fabricación que un perfil de taller puede querer
    /// destacar y un perfil comercial ocultar.</summary>
    private sealed class ThreadTagRule : IDimensionTaggingRule
    {
        public string Name => "rosca";

        internal static bool LooksLikeThread(string text) =>
            System.Text.RegularExpressions.Regex.IsMatch(text, @"\bM\d{1,3}([x×]\d)?|\bG\s?\d+/\d+|\bUN[CF]\b");

        public string? TryTag(RetrievedDimensionKind kind, string? text) =>
            !string.IsNullOrEmpty(text) && LooksLikeThread(text) ? "rosca" : null;
    }

    // Juego de reglas por defecto, ordenado por prioridad UNA vez (inmutable). Para extender:
    // añadir la regla nueva aquí con su prioridad — nada más cambia.
    private static readonly IReadOnlyList<IDimensionClassificationRule> DefaultRules =
        new IDimensionClassificationRule[]
        {
            new ReferenceParenthesesRule(),
            new RadialManufacturingRule(),
            new AngularAssemblyRule(),
            new DefaultManufacturingRule(),
        }
        .OrderBy(r => r.Priority)
        .ToArray();

    // Reglas de etiquetado (plan v3 punto 4): todas se evalúan, las que reconocen aportan.
    private static readonly IReadOnlyList<IDimensionTaggingRule> DefaultTaggingRules =
        new IDimensionTaggingRule[]
        {
            new ToleranceTagRule(),
            new ThreadTagRule(),
        };

    /// <summary>
    /// Clasifica una cota con el juego de reglas por defecto. Nunca devuelve null (la regla de
    /// red de seguridad siempre decide). Una cota se clasifica UNA sola vez, con el texto YA
    /// cacheado por la normalización — el motor no toca COM ni relee nada.
    /// </summary>
    public static DimensionClassificationResult Classify(RetrievedDimensionKind kind, string? text)
    {
        foreach (var rule in DefaultRules)
        {
            if (rule.TryClassify(kind, text) is DimensionClassificationResult result)
                return result with { Tags = CollectTags(kind, text) };
        }

        // Inalcanzable (DefaultManufacturingRule siempre decide) — defensa explícita.
        return new DimensionClassificationResult(
            DimensionClassification.Manufacturing, "sin-reglas", 0.0, "Ninguna regla decidió.");
    }

    private static IReadOnlyList<string>? CollectTags(RetrievedDimensionKind kind, string? text)
    {
        List<string>? tags = null;
        foreach (var rule in DefaultTaggingRules)
        {
            if (rule.TryTag(kind, text) is string tag && (tags == null || !tags.Contains(tag)))
                (tags ??= new List<string>()).Add(tag);
        }
        return tags;
    }

    // Detector compartido de tolerancia en el TEXTO de una cota («±», ajuste ISO, límites
    // apilados) — el MISMO que produce el tag «tolerancia» (anti-divergencia: las reglas
    // profesionales de QA no deben reconocer tolerancias distintas de las que etiqueta el
    // clasificador).
    private static readonly ToleranceTagRule SharedToleranceRule = new();

    /// <summary>True si el texto de la cota lleva tolerancia explícita — el mismo criterio del
    /// tag «tolerancia» del motor. Consumido por las reglas PRO de QA (plan "reglas
    /// profesionales" §7).</summary>
    public static bool HasToleranceText(string? text) =>
        SharedToleranceRule.TryTag(default, text) != null;

    private static readonly ThreadTagRule SharedThreadRule = new();

    /// <summary>True si el texto designa una rosca — el mismo criterio del tag «rosca»
    /// (anti-divergencia). Consumido por la firma de decisión (87ª).</summary>
    public static bool HasThreadText(string? text) =>
        SharedThreadRule.TryTag(default, text) != null;
}
