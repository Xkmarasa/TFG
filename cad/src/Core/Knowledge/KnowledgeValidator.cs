using System.Globalization;
using System.Text.RegularExpressions;
using InventorDrawingAutomation.Core.DecisionMining;
using InventorDrawingAutomation.Core.Pke;

namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>Veredicto de la validación de una política (PLAN_PIPELINE FASE 10: «no toda
/// correlación debe convertirse en política»).</summary>
public enum PolicyVerdict { Aceptada, Provisional, Rechazada }

/// <summary>El resultado de validar UNA política: veredicto + las comprobaciones que lo explican.</summary>
public sealed record PolicyValidation(
    string PolicyId,
    PolicyVerdict Verdict,
    IReadOnlyList<string> Checks)
{
    public string Summary() => $"[{Verdict}] {PolicyId}: {string.Join("; ", Checks)}";
}

/// <summary>
/// KNOWLEDGE VALIDATOR (PLAN_PIPELINE FASE 10): audita un <see cref="PolicyRepository"/> ANTES de
/// confiar en él, con las cinco preguntas del plan: ¿evidencia suficiente? ¿consistente
/// (confianza)? ¿contradice otras políticas? ¿es específica de familia? ¿es una excepción (poca
/// frecuencia + confianza alta)? Puro y determinista; NO borra nada — clasifica y explica, la
/// adopción sigue siendo del consumidor (PolicyEngine ya filtra por confianza/prioridad).
/// </summary>
public static class KnowledgeValidator
{
    public static IReadOnlyList<PolicyValidation> Validate(PolicyRepository repo)
    {
        var results = new List<PolicyValidation>();
        foreach (var p in repo.Policies)
        {
            var checks = new List<string>();
            var verdict = PolicyVerdict.Aceptada;

            // 1) ¿Evidencia suficiente? (mismo umbral que el miner)
            if (p.Occurrences < DraftingPatternMiner.MinSupport)
            {
                checks.Add($"evidencia escasa ({p.Occurrences} < {DraftingPatternMiner.MinSupport})");
                verdict = PolicyVerdict.Provisional;
            }
            else checks.Add($"evidencia suficiente ({p.Occurrences})");

            // 2) ¿Consistente? (confianza mínima del PolicyEngine)
            if (p.Confidence < PolicyEngine.MinConfidence)
            {
                checks.Add($"confianza baja ({p.Confidence:P0} < {PolicyEngine.MinConfidence:P0})");
                verdict = PolicyVerdict.Rechazada;
            }
            else checks.Add($"consistente ({p.Confidence:P0})");

            // 3) ¿Contradice otra política? (mismo dominio+antecedente+contexto, decisión distinta)
            var conflicting = repo.Policies.Where(q =>
                q.Id != p.Id && q.Domain == p.Domain && q.Conditions == p.Conditions &&
                q.Context == p.Context && q.Decision != p.Decision).ToList();
            if (conflicting.Count > 0)
            {
                checks.Add($"CONTRADICE {conflicting.Count} política(s) del mismo contexto");
                if (verdict != PolicyVerdict.Rechazada) verdict = PolicyVerdict.Provisional;
            }
            else checks.Add("sin contradicciones");

            // 4) ¿Ámbito? (informativo — la de familia prevalece sobre la global en el engine)
            checks.Add(p.Context == "Global" ? "ámbito global" : $"específica ({p.Context})");

            // 5) ¿Excepción? (pocas ocurrencias + confianza alta = política de baja frecuencia, §2)
            if (p.Occurrences < DraftingPatternMiner.MinSupport && p.Confidence >= 0.8)
                checks.Add("perfil de EXCEPCIÓN (baja frecuencia + confianza alta)");

            results.Add(new PolicyValidation(p.Id, verdict, checks));
        }
        return results;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  v4/E3 (92ª-octies) — VALIDACIÓN DE HECHOS del analista LLM.
    //
    //  La revisión del usuario pedía un módulo nuevo; no hace falta: este validador YA existía
    //  para políticas, con el mismo estilo (puro, no borra nada — clasifica y explica). Se
    //  extiende con las cuatro comprobaciones del plan. Con esto la salvaguarda deja de ser
    //  FORMAL («¿trae evidencia?», que es lo que mira LlmFact.IsValid) y pasa a ser MATERIAL:
    //  «¿la evidencia es CIERTA?». Solo los ACEPTADOS entran a minar.
    //
    //  Regla de honestidad, la de siempre: lo que no se puede comprobar se declara NO
    //  VERIFICABLE y no penaliza. Un hecho solo se RECHAZA cuando afirma algo comprobable
    //  y FALSO — jamás por silencio del digest.
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>El resultado de validar UN hecho: mismo vocabulario de veredicto que las
    /// políticas (Aceptada/Provisional/Rechazada) y las comprobaciones que lo explican.</summary>
    public sealed record FactValidation(
        string PlanoId, string QuestionId, string Answer,
        PolicyVerdict Verdict, IReadOnlyList<string> Checks,
        int VerifiedEvidence = 0, int FalseEvidence = 0)
    {
        public string Summary() =>
            $"[{Verdict}] {PlanoId}/{QuestionId} = {Answer}: {string.Join("; ", Checks)}";
    }

    private static readonly Regex DimToken =
        new(@"^([LRDAO])\s*(-?\d+(?:[.,]\d+)?)(?::([A-Za-z0-9]*))?$", RegexOptions.Compiled);
    private static readonly Regex CountToken = new(@"^n\s*(\d+)$", RegexOptions.Compiled);
    private static readonly Regex MetricToken =
        new(@"^(lin|cad|rep|det|tol|main)\s*(\d+(?:[.,]\d+)?)\s*%?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex ViewsToken =
        new(@"^v\[\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\]$", RegexOptions.Compiled);
    private static readonly Regex DatumsToken =
        new(@"^datums?\s+(?<pares>.+)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex DatumPair =
        new(@"(?<clave>[A-Za-zÁÉÍÓÚáéíóúÑñ-]+)\s*(?<n>\d+)", RegexOptions.Compiled);

    /// <summary>Cómo quedó UNA evidencia frente al digest.</summary>
    private enum EvidenceCheck { Verificada, Falsa, NoVerificable }

    /// <summary>
    /// Valida los hechos ANTES de minarlos. <paramref name="digests"/> = los digests por PlanoId
    /// (`digests-pke.jsonl`); sin ellos solo corren las comprobaciones que no necesitan el plano
    /// y todo lo geométrico queda «no evaluable» — honesto, no optimista.
    /// <para><b>Un nombre de plano puede tener VARIOS digests</b> (36 de los 227: el mismo nombre
    /// de fichero en carpetas distintas — versiones y homónimos). Por eso el valor es una LISTA y
    /// el hecho se juzga contra la MEJOR coincidencia: si su evidencia es cierta para uno de los
    /// homónimos, es cierta. Lo contrario sería rechazar por una ambigüedad del corpus, no por un
    /// error del analista — falso positivo medido en la primera ejecución real (92ª-octies).</para>
    /// </summary>
    public static IReadOnlyList<FactValidation> ValidateFacts(
        IReadOnlyList<LlmFact> facts,
        IReadOnlyDictionary<string, IReadOnlyList<FactDigest>>? digests = null)
    {
        // 4) COHERENCIA — se calcula antes: dos respuestas DISTINTAS a la misma pregunta del
        // mismo plano no pueden ser ambas ciertas (una de las dos sobra, y no sabemos cuál).
        var respuestasPorPregunta = facts
            .Where(f => f.IsValid)
            .GroupBy(f => (f.PlanoId, f.QuestionId))
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.Answer).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var results = new List<FactValidation>();
        foreach (var f in facts)
        {
            if (!f.IsValid)
            {
                results.Add(new FactValidation(f.PlanoId, f.QuestionId, f.Answer, PolicyVerdict.Rechazada,
                    new[] { "contrato: sin evidencia citada, confianza fuera de (0,1] o nivel Validated" }));
                continue;
            }

            // 1) GEOMETRÍA y 2) SEMÁNTICA — contra el plano. Con homónimos, gana la mejor
            // coincidencia: basta que el hecho sea cierto para UNO de los planos con ese nombre.
            var candidatos = digests != null && digests.TryGetValue(f.PlanoId, out var lista)
                ? lista : (IReadOnlyList<FactDigest>)Array.Empty<FactDigest>();
            var mejor = candidatos.Count == 0
                ? (Checks: new List<string>
                    {
                        "geometría: sin digest del plano (no evaluable)",
                        "semántica: sin digest (no evaluable)",
                    },
                   Verdict: PolicyVerdict.Aceptada, Verificadas: 0, Falsas: 0)
                : candidatos.Select(d => AgainstDigest(f, d))
                    .OrderBy(r => r.Verdict)                 // Aceptada(0) < Provisional(1) < Rechazada(2)
                    .ThenByDescending(r => r.Verificadas)
                    .First();
            if (candidatos.Count > 1)
                mejor.Checks.Add($"homónimos: {candidatos.Count} plano(s) con este nombre — juzgado contra el que encaja");

            var checks = new List<string>(mejor.Checks);
            var verdict = mejor.Verdict;
            int verificadas = mejor.Verificadas, falsas = mejor.Falsas;

            // 3) NORMATIVA — lo comprobable hoy: el objetivo debe estar en el vocabulario
            // canónico. Las incidencias del QA aún NO viajan al digest: se declara, no se finge.
            if (!string.IsNullOrWhiteSpace(f.Objective) &&
                !ObjectiveVocabulary.Canonical.Contains(f.Objective, StringComparer.OrdinalIgnoreCase))
            {
                checks.Add($"normativa: objetivo '{f.Objective}' fuera del vocabulario canónico");
                if (verdict == PolicyVerdict.Aceptada) verdict = PolicyVerdict.Provisional;
            }
            else checks.Add("normativa: vocabulario correcto (incidencias del QA: sin señal en el digest)");

            // 4) COHERENCIA — con los demás hechos del mismo plano y pregunta.
            if (respuestasPorPregunta.TryGetValue((f.PlanoId, f.QuestionId), out var distintas) && distintas > 1)
            {
                checks.Add($"coherencia: {distintas} respuestas DISTINTAS a la misma pregunta en este plano");
                if (verdict == PolicyVerdict.Aceptada) verdict = PolicyVerdict.Provisional;
            }
            else checks.Add("coherencia: sin conflicto con otros hechos del plano");

            // El especulativo se marca (no penaliza: el miner ya lo excluye por su cuenta).
            if (f.Speculative) checks.Add("marcado ESPECULATIVO (v4/E1: no minable)");

            results.Add(new FactValidation(
                f.PlanoId, f.QuestionId, f.Answer, verdict, checks, verificadas, falsas));
        }
        return results;
    }

    /// <summary>Las dos comprobaciones que necesitan el plano, contra UN digest concreto.</summary>
    private static (List<string> Checks, PolicyVerdict Verdict, int Verificadas, int Falsas)
        AgainstDigest(LlmFact f, FactDigest d)
    {
        var checks = new List<string>();
        var verdict = PolicyVerdict.Aceptada;

        // 1) GEOMETRÍA — ¿la evidencia citada existe de verdad en el plano?
        int verificadas = 0, falsas = 0;
        var motivos = new List<string>();
        foreach (var e in f.Evidence)
            switch (CheckEvidence(e, d, out var motivo))
            {
                case EvidenceCheck.Verificada: verificadas++; break;
                case EvidenceCheck.Falsa: falsas++; motivos.Add(motivo); break;
            }
        if (falsas > 0)
        {
            checks.Add($"geometría: {falsas} evidencia(s) FALSA(s) — {string.Join(", ", motivos.Take(2))}");
            verdict = PolicyVerdict.Rechazada;
        }
        else if (verificadas > 0) checks.Add($"geometría: {verificadas} evidencia(s) verificada(s)");
        else checks.Add("geometría: evidencia no verificable contra el digest");

        // 2) SEMÁNTICA — ¿la respuesta contradice lo que el sistema YA sabe del plano?
        if (Contradiction(f.Answer, d) is string contradiccion)
        {
            checks.Add($"semántica: CONTRADICE el plano — {contradiccion}");
            verdict = PolicyVerdict.Rechazada;
        }
        else checks.Add("semántica: coherente con el plano");

        return (checks, verdict, verificadas, falsas);
    }

    /// <summary>Los hechos que pasan el filtro: solo los ACEPTADOS entran a minar (v4/E3).</summary>
    public static IReadOnlyList<LlmFact> Accepted(
        IReadOnlyList<LlmFact> facts, IReadOnlyList<FactValidation> validations)
    {
        var rechazados = new HashSet<(string, string, string)>(validations
            .Where(v => v.Verdict != PolicyVerdict.Aceptada)
            .Select(v => (v.PlanoId, v.QuestionId, v.Answer)));
        return facts.Where(f => !rechazados.Contains((f.PlanoId, f.QuestionId, f.Answer))).ToList();
    }

    /// <summary>Comprueba UNA evidencia citada contra el digest. Reconoce las formas que el
    /// propio digest produce (cota `L366,7:g0`, `n68`, `cad24%`, `v[8,4,3,0,1]`, `datums inf5/izq3`);
    /// cualquier otra forma es prosa del analista y queda «no verificable».</summary>
    private static EvidenceCheck CheckEvidence(string evidence, FactDigest d, out string motivo)
    {
        motivo = "";
        var e = evidence.Trim();

        // Nº de cotas del plano.
        if (CountToken.Match(e) is { Success: true } mn && d.DimensionCount is int n)
        {
            var citado = int.Parse(mn.Groups[1].Value, CultureInfo.InvariantCulture);
            if (citado == n) return EvidenceCheck.Verificada;
            motivo = $"'{e}' pero el plano tiene {n} cotas";
            return EvidenceCheck.Falsa;
        }

        // Métrica del vector (lin/cad/rep/det/tol/main) con ±1 punto por el redondeo del digest.
        if (MetricToken.Match(e) is { Success: true } mm && d.Metrics != null &&
            d.Metrics.TryGetValue(mm.Groups[1].Value.ToLowerInvariant(), out var real))
        {
            var citado = double.Parse(mm.Groups[2].Value.Replace(',', '.'),
                NumberStyles.Float, CultureInfo.InvariantCulture);
            if (Math.Abs(citado - real) <= 1.0) return EvidenceCheck.Verificada;
            motivo = $"'{e}' pero el valor real es {real:0.#}";
            return EvidenceCheck.Falsa;
        }

        // Vector de vistas [total, orto, detalle, iso, sección].
        if (ViewsToken.Match(e) is { Success: true } mv && d.Views is { Count: 5 })
        {
            for (var i = 0; i < 5; i++)
                if (int.Parse(mv.Groups[i + 1].Value, CultureInfo.InvariantCulture) != d.Views[i])
                {
                    motivo = $"'{e}' pero las vistas reales son [{string.Join(",", d.Views)}]";
                    return EvidenceCheck.Falsa;
                }
            return EvidenceCheck.Verificada;
        }

        // Datums: el analista abrevia (inf/izq/sup/der/eje) lo que el digest nombra entero.
        if (DatumsToken.Match(e) is { Success: true } md && d.Datums is { Count: > 0 })
        {
            var pares = DatumPair.Matches(md.Groups["pares"].Value);
            if (pares.Count == 0) return EvidenceCheck.NoVerificable;
            foreach (Match par in pares)
            {
                var clave = par.Groups["clave"].Value;
                var citado = int.Parse(par.Groups["n"].Value, CultureInfo.InvariantCulture);
                var enPlano = d.Datums.FirstOrDefault(kv =>
                    kv.Key.Contains(clave, StringComparison.OrdinalIgnoreCase) ||
                    clave.Contains(kv.Key.Replace("cara-", ""), StringComparison.OrdinalIgnoreCase));
                if (enPlano.Key == null) { motivo = $"'{e}': el datum '{clave}' no aparece en el plano"; return EvidenceCheck.Falsa; }
                if (enPlano.Value != citado) { motivo = $"'{e}': '{enPlano.Key}' son {enPlano.Value}, no {citado}"; return EvidenceCheck.Falsa; }
            }
            return EvidenceCheck.Verificada;
        }

        // Una COTA citada: tipo + valor (±1 mm por el redondeo/truncado del analista) y, si cita
        // la marca de crítica, que lo sea de verdad — la comprobación que pedía el plan.
        if (DimToken.Match(e) is { Success: true } mdim && d.DimensionTokens is { Count: > 0 })
        {
            var kind = mdim.Groups[1].Value;
            var valor = double.Parse(mdim.Groups[2].Value.Replace(',', '.'),
                NumberStyles.Float, CultureInfo.InvariantCulture);
            var marcas = mdim.Groups[3].Success ? mdim.Groups[3].Value : "";

            var candidatos = d.DimensionTokens
                .Select(t => DimToken.Match(t))
                .Where(m => m.Success && string.Equals(m.Groups[1].Value, kind, StringComparison.OrdinalIgnoreCase))
                .Where(m => Math.Abs(double.Parse(m.Groups[2].Value.Replace(',', '.'),
                                NumberStyles.Float, CultureInfo.InvariantCulture) - valor) <= 1.0)
                .ToList();

            if (candidatos.Count == 0)
            {
                // Digest recortado a 40 cotas: la ausencia no prueba nada.
                if (d.DimensionsTruncated) return EvidenceCheck.NoVerificable;
                motivo = $"la cota '{e}' no existe en el plano";
                return EvidenceCheck.Falsa;
            }
            if (marcas.Contains('C') && !candidatos.Any(m => m.Groups[3].Value.Contains('C')))
            {
                motivo = $"'{e}' se cita como CRÍTICA y no lo es";
                return EvidenceCheck.Falsa;
            }
            return EvidenceCheck.Verificada;
        }

        return EvidenceCheck.NoVerificable;
    }

    /// <summary>¿La respuesta canónica choca con lo que el digest dice del plano? Solo se miran
    /// contradicciones DURAS (afirmar lo que el plano niega), nunca matices de vocabulario.</summary>
    private static string? Contradiction(string answer, FactDigest d)
    {
        var a = answer.ToLowerInvariant();
        bool Dice(params string[] claves) => claves.Any(k => a.Contains(k, StringComparison.Ordinal));

        if (Dice("sin-cotas") && d.DimensionCount is > 0)
            return $"dice «sin-cotas» y el plano tiene {d.DimensionCount}";
        if (Dice("seccion", "sección") && d.SectionCount == 0)
            return "invoca secciones y el plano no tiene ninguna";
        if (Dice("detalle") && d.DetailCount == 0)
            return "invoca detalles y el plano no tiene ninguno";
        if (Dice("isometric", "solo-iso") && d.IsoCount == 0)
            return "invoca la isométrica y el plano no tiene ninguna";
        if (Dice("sin-tabla", "ninguna-tabla") && d.TableCount is > 0)
            return $"dice que no hay tablas y el plano tiene {d.TableCount}";
        return null;
    }

    public static string ToFactText(IReadOnlyList<FactValidation> validations, int top = 10)
    {
        var counts = validations.GroupBy(v => v.Verdict).ToDictionary(g => g.Key, g => g.Count());
        int Of(PolicyVerdict v) => counts.TryGetValue(v, out var n) ? n : 0;
        var verificadas = validations.Sum(v => v.VerifiedEvidence);
        var falsas = validations.Sum(v => v.FalseEvidence);
        return $"Validación de HECHOS (v4/E3): {validations.Count} — {Of(PolicyVerdict.Aceptada)} aceptado(s), " +
               $"{Of(PolicyVerdict.Provisional)} provisional(es), {Of(PolicyVerdict.Rechazada)} rechazado(s); " +
               $"evidencia {verificadas} verificada(s) / {falsas} falsa(s).\n" +
               string.Join("\n", validations
                   .Where(v => v.Verdict != PolicyVerdict.Aceptada).Take(top)
                   .Select(v => "- " + v.Summary()));
    }

    public static string ToText(IReadOnlyList<PolicyValidation> validations, int top = 15)
    {
        var counts = validations.GroupBy(v => v.Verdict).ToDictionary(g => g.Key, g => g.Count());
        int Of(PolicyVerdict v) => counts.TryGetValue(v, out var n) ? n : 0;
        return $"Validación del conocimiento: {validations.Count} política(s) — " +
               $"{Of(PolicyVerdict.Aceptada)} aceptada(s), {Of(PolicyVerdict.Provisional)} provisional(es), " +
               $"{Of(PolicyVerdict.Rechazada)} rechazada(s).\n" +
               string.Join("\n", validations
                   .Where(v => v.Verdict != PolicyVerdict.Aceptada).Take(top)
                   .Select(v => "- " + v.Summary()));
    }
}
