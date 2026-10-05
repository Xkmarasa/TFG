namespace InventorDrawingAutomation.Core.Pke;

// ─────────────────────────────────────────────────────────────────────────────
//  COTEJO DE ARTEFACTOS (93ª-septies) — EL DETECTOR QUE NOS FALTABA.
//
//  El 30-07 se descubrió que el minero estratificado leía el array de vistas del
//  digest con la LEGENDA PERMUTADA y llevaba una sesión entera fabricando
//  conocimiento falso que sonaba plausible («la sección es el idioma del oficio:
//  Tolvas 88 %» — ese 88 % era el % de ISO).
//
//  Lo que lo cazó no fue una revisión de código: fue CRUZAR DOS ARTEFACTOS QUE
//  MIDEN LO MISMO. Las recetas de vistas (`recetas-vistas-pke.json`, minadas de los
//  `decisions.json` con campos CON NOMBRE) y el minado estratificado (minado del
//  array POSICIONAL del digest) responden a las mismas preguntas sobre el mismo
//  corpus: ¿qué % de planos de este grupo lleva iso? ¿y sección?
//
//  Si discrepan, uno de los dos está mal. Este cotejo lo hace automático y
//  determinista, para que la próxima permutación se detecte el primer día.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Una discrepancia entre dos artefactos que deberían decir lo mismo.</summary>
/// <param name="Grupo">Familia × nivel comparado.</param>
/// <param name="Magnitud">Qué se comparaba («iso %», «sección %»).</param>
public sealed record CrossCheckFinding(
    string Grupo, string Magnitud, double SegunRecetas, double SegunMinado, double DiferenciaPuntos)
{
    public string Describe() =>
        $"[{Grupo}] {Magnitud}: recetas {SegunRecetas:0}% vs minado {SegunMinado:0}% " +
        $"→ {DiferenciaPuntos:0} puntos de diferencia";
}

/// <summary>
/// Cotejo entre las RECETAS de vistas y el MINADO estratificado. Los dos miden el mismo corpus con
/// caminos distintos (campos con nombre vs array posicional), así que **coincidir es la señal de
/// salud y discrepar es un fallo real en uno de los dos**.
/// </summary>
public static class KnowledgeCrossCheck
{
    /// <summary>Diferencia en puntos porcentuales que se considera discrepancia. No es un umbral de
    /// calidad: es la holgura de redondeo entre dos caminos de cálculo (medianas vs porcentajes).</summary>
    public const double ToleranciaPuntos = 10.0;

    /// <summary>
    /// Compara ambos artefactos por (familia × nivel). `respuestasMinado` son las respuestas
    /// mayoritarias del minado estratificado en el formato que emite `StratifiedMiner`
    /// (`uso-iso`/`uso-seccion` → «si»/«no» con su consistencia).
    /// </summary>
    /// <param name="recetas">Las recetas de vistas minadas (solo se usan las de alcance familia×nivel).</param>
    /// <param name="respuestasMinado">(familia, nivel, preguntaId) → (respuesta, consistencia %).</param>
    public static List<CrossCheckFinding> Comparar(
        IReadOnlyList<ViewRecipePattern> recetas,
        IReadOnlyDictionary<(string Familia, string Nivel, string Pregunta), (string Respuesta, double ConsistenciaPct)> respuestasMinado)
    {
        var hallazgos = new List<CrossCheckFinding>();

        foreach (var receta in recetas.Where(r => r.TipoPieza == null && r.Complejidad == null))
        {
            // El minado responde «si»/«no» con su consistencia; la receta da el % de planos con esa
            // vista. Se traducen a la MISMA escala: % de planos del grupo que la llevan.
            void Cotejar(string pregunta, string magnitud, double pctReceta)
            {
                if (!respuestasMinado.TryGetValue((receta.Family, receta.Level, pregunta), out var m)) return;

                // «si» al X % de consistencia ⇒ X % de los planos la llevan; «no» al X % ⇒ (100−X) %.
                var pctMinado = m.Respuesta.Equals("si", StringComparison.OrdinalIgnoreCase)
                    ? m.ConsistenciaPct
                    : 100 - m.ConsistenciaPct;

                var dif = Math.Abs(pctReceta - pctMinado);
                if (dif > ToleranciaPuntos)
                    hallazgos.Add(new CrossCheckFinding(
                        $"{receta.Family}×{receta.Level}", magnitud, pctReceta, pctMinado, dif));
            }

            Cotejar("uso-iso", "iso %", receta.PctConIso);
            Cotejar("uso-seccion", "sección %", receta.PctConSeccion);
            Cotejar("uso-detalle", "detalle %", receta.PctConDetalle);
        }

        return hallazgos
            .OrderByDescending(h => h.DiferenciaPuntos)
            .ThenBy(h => h.Grupo, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Informe legible. Cero hallazgos = los dos caminos dicen lo mismo (salud).</summary>
    public static string Informe(IReadOnlyList<CrossCheckFinding> hallazgos, int gruposComparados)
    {
        if (hallazgos.Count == 0)
            return $"COTEJO DE CONOCIMIENTO: {gruposComparados} grupo(s) comparado(s), " +
                   "0 discrepancias — recetas y minado estratificado dicen LO MISMO.";

        return $"⛔ COTEJO DE CONOCIMIENTO: {hallazgos.Count} DISCREPANCIA(S) sobre {gruposComparados} grupo(s).\n" +
               "Los dos artefactos miden el mismo corpus por caminos distintos: si difieren, UNO ESTÁ MAL\n" +
               "(la primera vez que pasó fue la legenda permutada del array de vistas del digest).\n" +
               string.Join("\n", hallazgos.Select(h => "  " + h.Describe()));
    }
}
