namespace InventorDrawingAutomation.Core.Learning;

/// <summary>UN patrón de plan descubierto: «en la familia X, el {aspecto} es {valor} el {pct}%
/// de las veces (soporte N)». Nadie escribe la regla: se cuenta.</summary>
public sealed record PlanPattern(
    string Family,
    string Aspect,
    string Value,
    double Pct,
    int Support,          // nº de casos de la familia CON señal en ese aspecto
    // MINEROS-ESTRATO (93ª-septies): el grupo homogéneo en el que vale este patrón, cuando es más
    // fino que la familia. Null = patrón de familia = todo lo anterior (compatibilidad exacta).
    string? Stratum = null)
{
    public bool EsFino => Stratum != null;

    public string Summary() =>
        $"[{Stratum ?? Family}] {Aspect} = {Value} ({Pct:0}% de {Support})";
}

/// <summary>
/// MINER DE PATRONES DE PLAN (Profesor P4, v1): sobre los planes de acotación reconstruidos de
/// una <see cref="CaseLibrary"/>, calcula POR FAMILIA la opción mayoritaria de cada aspecto con
/// su porcentaje y soporte — el «92 % de los soportes usan cara inferior». Misma doctrina que
/// <c>DraftingPatternMiner</c>: soporte mínimo (8) y confianza mínima antes de considerar un
/// patrón; los casos sin señal en un aspecto no cuentan (jamás como «no»). Puro e informativo:
/// el CONSUMO es E2 (gated); las EXCEPCIONES a estos patrones son el insumo del ExceptionMiner
/// (P5, gated a PLS-3 + volumen).
/// </summary>
public static class PlanPatternMiner
{
    /// <summary>Doctrina del proyecto: por debajo de 8 casos una familia no generaliza.</summary>
    public const int MinSupport = 8;

    /// <summary>Solo la mayoría clara se considera patrón (evita canonizar un 55%).</summary>
    public const double MinConfidencePct = 75.0;

    /// <param name="stratumOf">MINEROS-ESTRATO (93ª-septies): clave del estrato de cada caso (nivel ×
    /// tipo × complejidad…). Null, o que devuelva null, deja el minero EXACTAMENTE como estaba: solo
    /// patrones de familia. Cuando la trae, se emiten TAMBIÉN los de estrato — el consumidor coge el
    /// más específico, igual que en `ViewRecipeStrategy`.</param>
    public static IReadOnlyList<PlanPattern> Mine(
        IReadOnlyList<DrawingCase> cases,
        int minSupport = MinSupport,
        double minConfidencePct = MinConfidencePct,
        Func<DrawingCase, string?>? stratumOf = null)
    {
        var patterns = new List<PlanPattern>();

        void MineGroup(string family, string? stratum, IReadOnlyList<DrawingCase> members)
        {
            void Tally(string aspect, Func<DrawingCase, string?> opinion)
            {
                var valid = members.Select(opinion).Where(v => !string.IsNullOrEmpty(v)).Select(v => v!).ToList();
                if (valid.Count < minSupport) return;
                var winner = valid
                    .GroupBy(v => v, StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(g => g.Count())
                    .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                    .First();
                var pct = 100.0 * winner.Count() / valid.Count;
                if (pct < minConfidencePct) return;
                patterns.Add(new PlanPattern(family, aspect, winner.Key, pct, valid.Count, stratum));
            }

            Tally("referencia-principal", c => c.Plan.PrimaryDatum);
            Tally("vista-principal", c => c.Plan.MainViewName);
            Tally("esquema", c => c.Plan.Scheme == AcotationScheme.None ? null : c.Plan.Scheme.ToString());
            Tally("usa-iso", c => c.Plan.UsesIso ? "sí" : "no");
            Tally("usa-seccion", c => c.Plan.UsesSection ? "sí" : "no");
            Tally("usa-detalle", c => c.Plan.UsesDetail ? "sí" : "no");
        }

        var conFamilia = cases.Where(c => !string.IsNullOrEmpty(c.Class.Family)).ToList();

        foreach (var familyGroup in conFamilia
                     .GroupBy(c => c.Class.Family, StringComparer.OrdinalIgnoreCase)
                     .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
            MineGroup(familyGroup.Key, null, familyGroup.ToList());

        if (stratumOf == null) return patterns;

        foreach (var estratoGroup in conFamilia
                     .Select(c => (Case: c, Key: stratumOf(c)))
                     .Where(x => !string.IsNullOrEmpty(x.Key))
                     .GroupBy(x => x.Key!, StringComparer.Ordinal)
                     .OrderBy(g => g.Key, StringComparer.Ordinal))
            MineGroup(estratoGroup.First().Case.Class.Family, estratoGroup.Key,
                estratoGroup.Select(x => x.Case).ToList());

        return patterns;
    }

    /// <summary>
    /// El criterio de aceptación del paso, igual que en `DraftingPatternMiner`: patrones de estrato
    /// que dicen algo DISTINTO de su familia. Cada uno es criterio que la mezcla escondía.
    /// </summary>
    public static IReadOnlyList<(PlanPattern Fino, PlanPattern DeFamilia)> Contradicciones(
        IReadOnlyList<PlanPattern> patterns)
    {
        var porFamilia = patterns
            .Where(p => !p.EsFino)
            .GroupBy(p => $"{p.Family}|{p.Aspect}", StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.Support).First(),
                StringComparer.OrdinalIgnoreCase);

        var resultado = new List<(PlanPattern, PlanPattern)>();
        foreach (var fino in patterns.Where(p => p.EsFino).OrderBy(p => p.Stratum, StringComparer.Ordinal))
            if (porFamilia.TryGetValue($"{fino.Family}|{fino.Aspect}", out var general) &&
                !string.Equals(fino.Value, general.Value, StringComparison.OrdinalIgnoreCase))
                resultado.Add((fino, general));
        return resultado;
    }

    /// <summary>
    /// EXCEPCIONES de un patrón (la antesala del ExceptionMiner P5): los casos de la familia que
    /// CONTRADICEN el patrón mayoritario. Hoy solo los AÍSLA (con señal declarada); encontrar su
    /// causa geométrica común exige el link cota↔feature (PLS-3) — no se finge.
    /// </summary>
    public static IReadOnlyList<DrawingCase> Exceptions(
        IReadOnlyList<DrawingCase> cases, PlanPattern pattern)
    {
        string? Opinion(DrawingCase c) => pattern.Aspect switch
        {
            "referencia-principal" => c.Plan.PrimaryDatum,
            "vista-principal" => c.Plan.MainViewName,
            "esquema" => c.Plan.Scheme == AcotationScheme.None ? null : c.Plan.Scheme.ToString(),
            "usa-iso" => c.Plan.UsesIso ? "sí" : "no",
            "usa-seccion" => c.Plan.UsesSection ? "sí" : "no",
            "usa-detalle" => c.Plan.UsesDetail ? "sí" : "no",
            _ => null,
        };

        return cases
            .Where(c => string.Equals(c.Class.Family, pattern.Family, StringComparison.OrdinalIgnoreCase))
            .Where(c => Opinion(c) is string o &&
                        !string.Equals(o, pattern.Value, StringComparison.OrdinalIgnoreCase))
            .OrderBy(c => c.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
