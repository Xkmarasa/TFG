namespace InventorDrawingAutomation.Core.DecisionMining;

// ─────────────────────────────────────────────────────────────────────────────
//  CRIT-E.3 y E.4 (93ª-sexies) — MINADO ESTRATIFICADO y CONTRADICCIONES.
//
//  E.3: el patrón se busca en el estrato MÁS ESPECÍFICO con soporte suficiente y,
//       si no llega, se degrada un eje cada vez DEJANDO CONSTANCIA del camino. Así
//       el patrón nunca miente sobre su alcance y se ve de un vistazo qué eje
//       habría hecho falta para no degradar.
//
//  E.4: si dos estratos hermanos responden DISTINTO a la misma pregunta con soporte
//       alto, eso NO se promedia: es la señal más informativa del corpus (o hay dos
//       escuelas, o falta declarar el eje que las separa). Se reporta.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Una observación del corpus: un plano respondió <paramref name="Answer"/> a
/// <paramref name="QuestionId"/>, y vive en <paramref name="Stratum"/>.</summary>
public sealed record StratifiedObservation(
    string PlanoId, CorpusStratum Stratum, string QuestionId, string Answer);

/// <summary>
/// Patrón minado CON su estrato y su camino de degradación. <paramref name="Degradaciones"/>
/// son los estratos que se probaron y no tenían soporte: la constancia de por qué el alcance
/// es este y no uno más fino.
/// </summary>
public sealed record StratifiedPattern(
    CorpusStratum Stratum,
    string QuestionId,
    string Answer,
    int Support,
    int Total,
    IReadOnlyList<string> Degradaciones)
{
    public double ConsistencyPct => Total == 0 ? 0 : 100.0 * Support / Total;

    public string Describe()
    {
        var alcance = Stratum.EjesCiegos.Count == 0
            ? "estrato completo"
            : $"ciegos: {string.Join(", ", Stratum.EjesCiegos)}";
        var camino = Degradaciones.Count == 0
            ? ""
            : $" · degradó {Degradaciones.Count} eje(s): {string.Join(" → ", Degradaciones)}";
        return $"[{Stratum.Key}] {QuestionId} = {Answer} " +
               $"({Support}/{Total} = {ConsistencyPct:0}%; {alcance}){camino}";
    }
}

/// <summary>
/// Dos estratos que responden DISTINTO a la misma pregunta, ambos con soporte. No se promedia:
/// se reporta — o son dos escuelas, o falta un eje por declarar.
/// </summary>
public sealed record StratumContradiction(
    string QuestionId,
    CorpusStratum StratumA, string AnswerA, int SupportA,
    CorpusStratum StratumB, string AnswerB, int SupportB,
    string EjeQueLasSepara)
{
    public string Describe() =>
        $"CONTRADICCIÓN en '{QuestionId}' por el eje «{EjeQueLasSepara}»: " +
        $"{StratumA.Key} dice '{AnswerA}' ({SupportA}) vs {StratumB.Key} dice '{AnswerB}' ({SupportB}). " +
        "Dos escuelas o un eje sin declarar — no se promedia.";
}

public static class StratifiedMiner
{
    /// <summary>Mismo listón que el resto del minado determinista de la casa.</summary>
    public const int MinSupport = 8;

    /// <summary>Consistencia mínima para emitir el patrón de un estrato.</summary>
    public const double MinConsistencyPct = 60.0;

    /// <summary>
    /// Mina cada (estrato × pregunta) empezando por el estrato más específico y degradando ejes
    /// hasta encontrar soporte. Devuelve UN patrón por (estrato de partida × pregunta) — el del
    /// nivel de alcance donde la evidencia sí alcanzó.
    /// </summary>
    public static List<StratifiedPattern> Mine(
        IReadOnlyList<StratifiedObservation> observations,
        int minSupport = MinSupport, double minConsistencyPct = MinConsistencyPct)
    {
        var patterns = new List<StratifiedPattern>();
        var emitidos = new HashSet<string>(StringComparer.Ordinal);

        // Punto de partida: cada (estrato observado × pregunta), del más específico al más general
        // — así el patrón fino gana y el general no lo tapa.
        var partidas = observations
            .Select(o => (o.Stratum, o.QuestionId))
            .Distinct()
            .OrderByDescending(p => p.Stratum.Especificidad)
            .ThenBy(p => p.Stratum.Key, StringComparer.Ordinal)
            .ThenBy(p => p.QuestionId, StringComparer.Ordinal);

        foreach (var (partida, question) in partidas)
        {
            var degradaciones = new List<string>();

            foreach (var candidato in partida.CadenaDeDegradacion())
            {
                var enEstrato = observations
                    .Where(o => o.QuestionId == question && Pertenece(o.Stratum, candidato))
                    .ToList();

                if (enEstrato.Count < minSupport)
                {
                    // Sin soporte: se degrada y se DEJA CONSTANCIA del eje que se soltó.
                    var siguiente = candidato.Degradar();
                    if (siguiente != null)
                        degradaciones.Add(EjeSoltado(candidato, siguiente));
                    continue;
                }

                var mayoria = enEstrato
                    .GroupBy(o => o.Answer, StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(g => g.Count())
                    .ThenBy(g => g.Key, StringComparer.Ordinal)
                    .First();

                var pattern = new StratifiedPattern(
                    candidato, question, mayoria.Key, mayoria.Count(), enEstrato.Count, degradaciones);

                if (pattern.ConsistencyPct < minConsistencyPct) break;   // hay soporte pero no criterio
                if (emitidos.Add($"{candidato.Key}|{question}")) patterns.Add(pattern);
                break;
            }
        }

        return patterns;
    }

    /// <summary>
    /// E.4 — CONTRADICCIONES: pares de estratos que difieren en UN SOLO eje y responden distinto
    /// a la misma pregunta, ambos con soporte. Es la señal más informativa del corpus.
    /// </summary>
    public static List<StratumContradiction> FindContradictions(
        IReadOnlyList<StratifiedPattern> patterns)
    {
        var contradictions = new List<StratumContradiction>();

        for (var i = 0; i < patterns.Count; i++)
        {
            for (var j = i + 1; j < patterns.Count; j++)
            {
                var a = patterns[i];
                var b = patterns[j];
                if (a.QuestionId != b.QuestionId) continue;
                if (string.Equals(a.Answer, b.Answer, StringComparison.OrdinalIgnoreCase)) continue;

                if (EjeQueLasSepara(a.Stratum, b.Stratum) is not string eje) continue;

                contradictions.Add(new StratumContradiction(
                    a.QuestionId, a.Stratum, a.Answer, a.Support,
                    b.Stratum, b.Answer, b.Support, eje));
            }
        }

        return contradictions;
    }

    /// <summary>¿La observación cae dentro del estrato candidato? Un eje null del candidato es
    /// COMODÍN (menos específico incluye a los más específicos).</summary>
    private static bool Pertenece(CorpusStratum observado, CorpusStratum candidato) =>
        Coincide(observado.Fuente, candidato.Fuente) &&
        Coincide(observado.Familia, candidato.Familia) &&
        Coincide(observado.Nivel, candidato.Nivel) &&
        (candidato.TipoPieza == null || Coincide(observado.TipoPieza, candidato.TipoPieza)) &&
        (candidato.Proceso == null || Coincide(observado.Proceso, candidato.Proceso)) &&
        (candidato.Complejidad == null || Coincide(observado.Complejidad, candidato.Complejidad)) &&
        (candidato.Norma == null || Coincide(observado.Norma, candidato.Norma));

    private static bool Coincide(string? a, string? b) =>
        string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>El nombre del eje que se soltó al degradar de <paramref name="antes"/> a
    /// <paramref name="despues"/>.</summary>
    private static string EjeSoltado(CorpusStratum antes, CorpusStratum despues) =>
        antes.Norma != despues.Norma ? "norma"
        : antes.Complejidad != despues.Complejidad ? "complejidad"
        : antes.Proceso != despues.Proceso ? "proceso"
        : "tipo-pieza";

    /// <summary>Si dos estratos difieren en EXACTAMENTE un eje, su nombre; si no, null (dos
    /// estratos que difieren en varios ejes no señalan a ninguno en concreto).</summary>
    private static string? EjeQueLasSepara(CorpusStratum a, CorpusStratum b)
    {
        var difs = new List<string>(7);
        if (!Coincide(a.Fuente, b.Fuente)) difs.Add("fuente");
        if (!Coincide(a.Familia, b.Familia)) difs.Add("familia");
        if (!Coincide(a.Nivel, b.Nivel)) difs.Add("nivel");
        if (!Coincide(a.TipoPieza, b.TipoPieza)) difs.Add("tipo-pieza");
        if (!Coincide(a.Proceso, b.Proceso)) difs.Add("proceso");
        if (!Coincide(a.Complejidad, b.Complejidad)) difs.Add("complejidad");
        if (!Coincide(a.Norma, b.Norma)) difs.Add("norma");
        return difs.Count == 1 ? difs[0] : null;
    }
}
