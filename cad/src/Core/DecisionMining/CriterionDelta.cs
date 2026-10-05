namespace InventorDrawingAutomation.Core.DecisionMining;

// ─────────────────────────────────────────────────────────────────────────────
//  CRIT-D (93ª-sexies) — EL DELTA DE CRITERIO COMO ARTEFACTO DE PRIMERA CLASE.
//
//  «Modelo CAD → Plano generado → Plano humano → Comparador → ¿POR QUÉ difieren?»
//
//  Las cuatro piezas ya existían (modelo, motor, biblioteca humana, comparador);
//  faltaba el último paso: pasar de QUÉ difiere a QUÉ DECISIÓN lo explica.
//
//  Un porcentaje no es un criterio: «Document 70 %» dice cuánto, no por qué. El
//  campo `DecisionQueLoExplica` es lo que convierte una diferencia en conocimiento,
//  y `KnobOMecanismo` es el que ya produjo el hallazgo D9 («ningún knob expresa
//  *acota el conjunto*») ANTES de que este tipo existiera: formalizarlo hace
//  sistemático lo que hasta hoy era anecdótico.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Aspecto del plano en el que se mide la diferencia.</summary>
public enum DeltaAspect
{
    Vistas,
    Cotas,
    Secciones,
    Referencias,
    Agrupacion,
    Orden,
    Tablas,
    Globos,
}

/// <summary>
/// UNA diferencia explicada entre el plano generado y el humano.
/// </summary>
/// <param name="KnobOMecanismo">Dónde se tocaría. El valor <see cref="SinMecanismo"/> es un
/// resultado de primera clase, no un hueco: significa «el sistema no sabe expresar esto», que es
/// justamente el hallazgo más valioso (así nació D9).</param>
public sealed record CriterionDelta(
    string PlanoId,
    CorpusStratum Stratum,
    DeltaAspect Aspecto,
    string QueHizoElMotor,
    string QueHizoElHumano,
    string DecisionQueLoExplica,
    string KnobOMecanismo,
    IReadOnlyList<string> Evidencia,
    double Magnitud = 0)
{
    /// <summary>Marca de «ningún knob lo expresa» — candidato a mecanismo NUEVO.</summary>
    public const string SinMecanismo = "ninguno lo expresa";

    /// <summary>¿Este delta pide un mecanismo que no existe? Son los que abren tanda propia.</summary>
    public bool PideMecanismoNuevo =>
        string.Equals(KnobOMecanismo, SinMecanismo, StringComparison.OrdinalIgnoreCase);

    public string Describe() =>
        $"[{Aspecto}] {PlanoId} ({Stratum.Familia}×{Stratum.Nivel}) — " +
        $"motor: {QueHizoElMotor} | humano: {QueHizoElHumano}\n" +
        $"    decisión: {DecisionQueLoExplica}\n" +
        $"    mecanismo: {KnobOMecanismo}{(PideMecanismoNuevo ? "  ⭐ candidato a knob NUEVO" : "")}" +
        (Evidencia.Count > 0 ? $"\n    evidencia: {string.Join(" · ", Evidencia)}" : "");
}

/// <summary>
/// D.3 — PRIORIZACIÓN por magnitud: no todos los deltas valen igual. Se ordenan por cuánto
/// separan al motor del humano, y los que piden mecanismo nuevo suben (son los que abren
/// trabajo, no los que se resuelven moviendo un número).
/// </summary>
public static class CriterionDeltaRanker
{
    /// <summary>
    /// Magnitud NORMALIZADA de una diferencia numérica: |motor − humano| / max(1, humano).
    /// Es una razón, no una diferencia absoluta: 0 vs 2 cotas separa más que 44 vs 46.
    /// </summary>
    public static double Magnitude(double motor, double humano) =>
        Math.Abs(motor - humano) / Math.Max(1.0, Math.Abs(humano));

    /// <summary>Deltas de mayor a menor recorrido: primero los que piden mecanismo nuevo (a
    /// igualdad de magnitud), luego por magnitud, y el orden final es determinista.</summary>
    public static List<CriterionDelta> Rank(IEnumerable<CriterionDelta> deltas) =>
        deltas
            .OrderByDescending(d => d.Magnitud)
            .ThenByDescending(d => d.PideMecanismoNuevo)
            .ThenBy(d => d.PlanoId, StringComparer.Ordinal)
            .ThenBy(d => d.Aspecto)
            .ToList();

    /// <summary>
    /// Los deltas que piden MECANISMO NUEVO, agrupados por la decisión que los explica: cada
    /// grupo con varios planos detrás es un candidato serio a tanda propia (D9 fue el primero,
    /// con tres casos: Depósito, Tolva y Soportación).
    /// </summary>
    public static IReadOnlyList<(string Decision, int Casos, IReadOnlyList<string> Planos)>
        CandidatosAMecanismo(IEnumerable<CriterionDelta> deltas) =>
        deltas
            .Where(d => d.PideMecanismoNuevo)
            .GroupBy(d => d.DecisionQueLoExplica, StringComparer.OrdinalIgnoreCase)
            .Select(g => (g.Key, g.Count(), (IReadOnlyList<string>)g.Select(d => d.PlanoId).Distinct().ToList()))
            .OrderByDescending(t => t.Item2)
            .ThenBy(t => t.Key, StringComparer.Ordinal)
            .ToList();
}
