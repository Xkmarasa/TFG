namespace InventorDrawingAutomation.Core.Draftsman;

/// <summary>Coincidencia de UN eje de decisión (0-100 %).</summary>
public sealed record DecisionAxisMatch(string Axis, double CoincidencePct);

/// <summary>Resultado del comparador IA vs delineante: coincidencia global + desglose por eje —
/// «se sabe exactamente qué parte del criterio todavía no reproduce la IA».</summary>
public sealed record DecisionComparison(double OverallPct, IReadOnlyList<DecisionAxisMatch> Axes)
{
    public string ToText() =>
        $"coincidencia global {OverallPct:0}% — " +
        string.Join(" · ", Axes.Select(a => $"{a.Axis} {a.CoincidencePct:0}%"));
}

/// <summary>
/// COMPARADOR DE DECISIONES (PLAN_EVOLUCION_DELINEANTE_VIRTUAL.md Fase 10, Etapa 2): en lugar de
/// comparar métricas visuales, compara las DECISIONES de dos firmas — selección, referencias,
/// agrupaciones, orden y vistas — y devuelve la coincidencia porcentual por eje. Todos los ejes
/// pesan IGUAL: primar unos sobre otros es un número que solo la medida contra el delineante fija
/// (doctrina D7 — mismo criterio que <c>DimensioningDnaExtractor.Compare</c>). Puro y determinista.
/// </summary>
public static class DecisionComparator
{
    public static DecisionComparison Compare(DecisionSignature reference, DecisionSignature actual)
    {
        // Métricas 0-100: coincidencia = 100 − diferencia absoluta de puntos.
        static double PctMatch(double r, double a) => Math.Max(0, 100 - Math.Abs(a - r));
        // Recuentos: diferencia RELATIVA al mayor (2 vs 3 grupos ≠ 20 vs 21).
        static double CountMatch(double r, double a) =>
            100 * (1 - Math.Abs(a - r) / Math.Max(Math.Max(Math.Abs(r), Math.Abs(a)), 1));

        var axes = new List<DecisionAxisMatch>
        {
            new("selección", (
                PctMatch(reference.LinearPct, actual.LinearPct) +
                PctMatch(reference.DiameterPct, actual.DiameterPct) +
                PctMatch(reference.RadiusPct, actual.RadiusPct) +
                PctMatch(reference.AngularPct, actual.AngularPct)) / 4),
            new("referencias", (
                PctMatch(reference.ChainedLinearPct, actual.ChainedLinearPct) +
                CountMatch(reference.BaselineGroupCount, actual.BaselineGroupCount)) / 2),
            new("agrupaciones", (
                PctMatch(reference.RepeatedValuePct, actual.RepeatedValuePct) +
                CountMatch(reference.RepeatedValueGroups, actual.RepeatedValueGroups)) / 2),
            new("orden", PctMatch(reference.EnvelopeOutsidePct, actual.EnvelopeOutsidePct)),
            new("vistas", (
                PctMatch(reference.DetailDimensionPct, actual.DetailDimensionPct) +
                PctMatch(reference.RadialsInDetailPct, actual.RadialsInDetailPct)) / 2),
        };

        // Eje SEMÁNTICO (87ª): solo cuando AMBAS firmas llevan texto — un lado sin él no puede
        // compararse (omitir ≠ coincidir al 0 ni al 100).
        //
        // 93ª-septies — MISMA DOCTRINA, un paso más: **dos lados a CERO tampoco es coincidencia, es
        // ausencia de señal.** Medido sobre el corpus: de 218 planos con firma semántica, **0 tienen
        // toleradas** y solo **4 tienen roscas** (media 0,22 %). Con el delineante a cero, un eje
        // que puntúa «100 % de acuerdo» cuando ambos son cero regala un eje al Behaviour Score sin
        // haber medido nada, y penaliza al motor por poner una cota de rosca —que es NORMATIVA,
        // no estilística— solo porque este corpus no la muestra. Si ninguno de los dos lados tiene
        // señal, el eje se OMITE y se declara; en cuanto uno la tenga, vuelve a compararse.
        if (reference is { ToleratedPct: double rt, ThreadPct: double rr } &&
            actual is { ToleratedPct: double at, ThreadPct: double ar } &&
            (rt > 0 || at > 0 || rr > 0 || ar > 0))
            axes.Add(new DecisionAxisMatch("semántica", (PctMatch(rt, at) + PctMatch(rr, ar)) / 2));

        return new DecisionComparison(axes.Average(a => a.CoincidencePct), axes);
    }
}
