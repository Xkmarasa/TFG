namespace InventorDrawingAutomation.Core.DecisionMining;

// ─────────────────────────────────────────────────────────────────────────────
//  CRIT-D consumo (93ª-septies) — QUE EL PLANO DIGA LO QUE NO SABEMOS EXPLICAR.
//
//  El productor (`CriterionDeltaProducer`) ya emite `criterion-deltas.json` en cada
//  `--comparar-decisiones`. Ese artefacto se quedaba en disco: nadie lo leía. Aquí
//  se cierra el círculo — la generación lo carga y el informe de decisiones del
//  plano publica, junto al «por qué» de lo que sí sabe, el «esto es lo que NO sé
//  explicar de mi diferencia con el delineante».
//
//  Es ADITIVO por diseño: una Estadística más del `.quality.txt`. No toca el score,
//  ni la geometría, ni ninguna decisión — es explicabilidad, no comportamiento.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Los deltas de criterio disponibles para la corrida en curso, indexados por plano. Vacío = no se
/// cargó ninguno (todo se comporta como antes de existir esto).
/// </summary>
public static class CriterionDeltaRegistry
{
    private static Dictionary<string, List<CriterionDelta>> _porPlano = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Cuántos planos tienen deltas cargados.</summary>
    public static int Count => _porPlano.Count;

    public static void Load(IEnumerable<CriterionDelta> deltas)
    {
        var mapa = new Dictionary<string, List<CriterionDelta>>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in deltas)
        {
            if (string.IsNullOrWhiteSpace(d.PlanoId)) continue;
            if (!mapa.TryGetValue(d.PlanoId, out var lista))
                mapa[d.PlanoId] = lista = new List<CriterionDelta>();
            lista.Add(d);
        }
        _porPlano = mapa;
    }

    public static void Clear() => _porPlano = new Dictionary<string, List<CriterionDelta>>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// La frase para el informe de decisiones de ESE plano: los deltas SIN MECANISMO, los de más
    /// recorrido primero. Null si no hay deltas del plano o todos tienen ya su knob (en ese caso no
    /// hay nada «sin explicar» que declarar).
    /// </summary>
    public static string? SinExplicar(string? drawingName, int top = 3)
    {
        if (string.IsNullOrWhiteSpace(drawingName)) return null;
        var clave = Normalizar(drawingName!);
        if (!_porPlano.TryGetValue(clave, out var lista))
        {
            // El nombre del plano generado lleva prefijo de posición y sufijos que el manual no
            // tiene; el productor guardó la forma normalizada, así que se busca también por
            // coincidencia de sufijo (una sola pasada, determinista).
            var hit = _porPlano.Keys.FirstOrDefault(k =>
                clave.EndsWith(k, StringComparison.OrdinalIgnoreCase));
            if (hit == null) return null;
            lista = _porPlano[hit];
        }

        var sinMecanismo = CriterionDeltaRanker.Rank(lista.Where(d => d.PideMecanismoNuevo)).ToList();
        if (sinMecanismo.Count == 0) return null;

        var frases = sinMecanismo.Take(top).Select(d =>
            $"[{d.Aspecto}] {d.QueHizoElMotor} vs delineante {d.QueHizoElHumano} — {d.DecisionQueLoExplica}");
        return string.Join("; ", frases) +
               (sinMecanismo.Count > top ? $" (+{sinMecanismo.Count - top} más)" : "");
    }

    /// <summary>Quita el prefijo de posición («03.03_») y los sufijos que añade el generador, igual
    /// que hace el emparejado de `--comparar-decisiones`.</summary>
    private static string Normalizar(string name)
    {
        var n = System.IO.Path.GetFileNameWithoutExtension(name);
        n = System.Text.RegularExpressions.Regex.Replace(n, @"^\d+(\.\d+)*[_ ]+", "");
        foreach (var sufijo in new[] { "_Conjunto_Acotado", "_Conjunto", "_Acotado", "_Despiece" })
            if (n.EndsWith(sufijo, StringComparison.OrdinalIgnoreCase))
            { n = n[..^sufijo.Length]; break; }
        return n;
    }
}
