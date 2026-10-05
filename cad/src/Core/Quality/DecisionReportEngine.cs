namespace InventorDrawingAutomation.Core.Quality;

/// <summary>Una entrada del informe de decisiones: la PREGUNTA que responde y la RESPUESTA.</summary>
public sealed record DecisionEntry(string Question, string Answer);

/// <summary>Informe de decisiones consolidado (plan_evolucion4.md F13 / plan_evolucion3.md F8,
/// "explicabilidad completa"): el "por qué" del plano en un solo sitio, en orden.</summary>
public sealed record DecisionReport(IReadOnlyList<DecisionEntry> Entries)
{
    public bool IsEmpty => Entries.Count == 0;

    /// <summary>Una línea legible: «pregunta → respuesta | pregunta → respuesta …».</summary>
    public string ToText() =>
        string.Join(" | ", Entries.Select(e => $"{e.Question} → {e.Answer}"));
}

/// <summary>
/// Motor de EXPLICABILIDAD COMPLETA (plan_evolucion4.md F13, plan_evolucion3.md F8): "cada
/// decisión deberá responder automáticamente por qué". Las razones YA se calculan y viajan
/// dispersas en las Estadísticas del <c>.quality.txt</c> (plan documental, intención, documentos
/// recomendados, diagnóstico de calidad, recomendaciones semánticas). Este motor las CONSOLIDA en
/// un único informe ordenado — no calcula nada nuevo ni fabrica: solo compone lo que ya hay, para
/// que el "por qué" del plano se lea de un vistazo. Puro y determinista.
/// </summary>
public static class DecisionReportEngine
{
    /// <summary>Claves de decisión conocidas → la pregunta que responden, en orden de lectura.
    /// Las claves numeradas (recomendaciones/acciones) se agregan aparte.</summary>
    private static readonly (string Key, string Question)[] KnownDecisions =
    {
        ("plan_documental", "¿Qué composición se decidió?"),
        ("documentos_recomendados", "¿Qué documentos?"),
        ("intencion_documental", "¿Qué debe comprender el operario?"),
        ("estrategia_acotacion", "¿Desde qué referencias y con qué esquema se acota?"),
        ("diagnostico_causa", "¿Por qué esta calidad?"),
        // CRIT-D consumo (93ª-septies): la pregunta que faltaba, y la más honesta de todas — lo que
        // el sistema NO sabe explicar de su diferencia con el delineante. La puebla el builder desde
        // `CriterionDeltaRegistry` cuando la corrida trae `criterion-deltas.json`.
        ("delta_criterio_sin_explicar", "¿Qué diferencia con el delineante NO sé explicar?"),
    };

    public static DecisionReport Compose(IReadOnlyDictionary<string, string> statistics)
    {
        var entries = new List<DecisionEntry>();

        foreach (var (key, question) in KnownDecisions)
            if (statistics.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
                entries.Add(new DecisionEntry(question, value));

        // Recomendaciones/acciones numeradas (recomendacion_semantica_N, accion_sugerida_N):
        // se agregan en una sola entrada, en orden de clave (determinista).
        var recomendaciones = statistics
            .Where(kv => kv.Key.StartsWith("recomendacion_semantica_", StringComparison.Ordinal)
                      || kv.Key.StartsWith("accion_sugerida_", StringComparison.Ordinal))
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => kv.Value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .ToList();

        if (recomendaciones.Count > 0)
            entries.Add(new DecisionEntry("¿Qué se recomienda?", string.Join("; ", recomendaciones)));

        return new DecisionReport(entries);
    }
}
