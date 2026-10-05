namespace InventorDrawingAutomation.Core.Learning;

/// <summary>Voto agregado sobre UN aspecto del plan (Profesor P6, mecanismo puro): qué opina la
/// mayoría de los casos recuperados, con qué porcentaje y sobre cuántos participantes (los casos
/// SIN señal para ese aspecto no votan — jamás cuentan como «no»).</summary>
public sealed record AspectVote(string Aspect, string Winner, double Pct, int Support);

/// <summary>
/// BIBLIOTECA DE CASOS (PLS-4a, v1): memoria CBR pura — recuperar los N casos más parecidos por
/// CLASE (nunca por presentación, mismo principio que <c>ReferenceLibrary</c>) y hacer VOTAR su
/// plan de acotación. v1 honesta: la distancia usa familia (dura), extensión del modelo
/// (FRONTERA dura, mismo contrato que <c>proposito_montaje</c>: declaradas y distintas jamás
/// casan) y el contexto estructural relativo. La similitud por FEATURES 3D entra con PLS-3.
/// El CONSUMO de la votación en el DocumentPlan es E2 (gated a corrida) — esto solo recupera y
/// cuenta; no decide nada en la generación.
/// </summary>
public sealed class CaseLibrary
{
    /// <summary>Penalización de familia distinta (domina sobre todo el contexto).</summary>
    public const double FamilyMismatchPenalty = 10.0;

    private readonly List<DrawingCase> _cases;

    public CaseLibrary(IEnumerable<DrawingCase> cases)
    {
        _cases = cases.ToList();
    }

    public IReadOnlyList<DrawingCase> Cases => _cases;

    /// <summary>
    /// Los N casos más parecidos a la clase consultada. Determinista (desempate por Id). Las
    /// extensiones de modelo DECLARADAS y DISTINTAS excluyen el caso (frontera dura); ausente =
    /// compatible, como en el emparejamiento de la biblioteca de referencias.
    /// </summary>
    public IReadOnlyList<DrawingCase> FindSimilar(PieceClass query, int n)
    {
        if (n <= 0) return Array.Empty<DrawingCase>();
        return _cases
            .Where(c => !ExtensionsConflict(query.ModelExtension, c.Class.ModelExtension))
            .Select(c => (Case: c, Distance: Distance(query, c.Class)))
            .OrderBy(x => x.Distance)
            .ThenBy(x => x.Case.Id, StringComparer.OrdinalIgnoreCase)
            .Take(n)
            .Select(x => x.Case)
            .ToList();
    }

    /// <summary>
    /// VOTACIÓN de expertos (Profesor P6) sobre los casos dados: cada caso «opina» sobre los
    /// aspectos de su plan; gana la opción más frecuente (empate → orden alfabético, estable).
    /// </summary>
    public static IReadOnlyList<AspectVote> Vote(IReadOnlyList<DrawingCase> cases)
    {
        var votes = new List<AspectVote>();
        void Tally(string aspect, IEnumerable<string?> opinions)
        {
            var valid = opinions.Where(o => !string.IsNullOrEmpty(o)).Select(o => o!).ToList();
            if (valid.Count == 0) return;
            var winner = valid
                .GroupBy(v => v, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .First();
            votes.Add(new AspectVote(aspect, winner.Key, 100.0 * winner.Count() / valid.Count, valid.Count));
        }

        Tally("referencia-principal", cases.Select(c => c.Plan.PrimaryDatum));
        Tally("vista-principal", cases.Select(c => c.Plan.MainViewName));
        Tally("esquema", cases.Select(c => c.Plan.Scheme == AcotationScheme.None ? null : c.Plan.Scheme.ToString()));
        Tally("usa-iso", cases.Select(c => (string?)(c.Plan.UsesIso ? "sí" : "no")));
        Tally("usa-seccion", cases.Select(c => (string?)(c.Plan.UsesSection ? "sí" : "no")));
        Tally("usa-detalle", cases.Select(c => (string?)(c.Plan.UsesDetail ? "sí" : "no")));
        return votes;
    }

    private static bool ExtensionsConflict(string? a, string? b) =>
        !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) &&
        !string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static double Distance(PieceClass a, PieceClass b)
    {
        var d = 0.0;
        if (!string.IsNullOrEmpty(a.Family) && !string.IsNullOrEmpty(b.Family) &&
            !string.Equals(a.Family, b.Family, StringComparison.OrdinalIgnoreCase))
            d += FamilyMismatchPenalty;

        d += Rel(a.DimensionCount, b.DimensionCount);
        d += Rel(a.ViewCount, b.ViewCount);
        d += Rel(a.DetailCount, b.DetailCount);
        d += Rel(a.SectionCount, b.SectionCount);
        d += Rel(a.IsoCount, b.IsoCount);
        return d;
    }

    private static double Rel(int x, int y) =>
        Math.Abs(x - y) / Math.Max(Math.Max(Math.Abs(x), Math.Abs(y)), 1.0);
}
