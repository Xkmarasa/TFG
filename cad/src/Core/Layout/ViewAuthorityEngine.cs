namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Una señal de autoridad con su motivo — la unidad de entrada del
/// <see cref="ViewAuthorityEngine"/>. Toda señal sin porqué es un dogma y no entra.</summary>
public sealed record AuthoritySignal(string View, string Reason);

/// <summary>
/// LAS SEÑALES (19ª entrega): todo lo que hoy puede influir en la composición, tipado y con su
/// productor real al lado. El engine las consume TODAS y decide UNA vez — ningún productor
/// decide ya por su cuenta (cuando las rutas se conecten, 100.5.3-6). Cada campo es opcional a
/// propósito: sin señal no se afirma nada (D7).
/// </summary>
/// <param name="PlannedDefault">Rejilla/capacidad (Grid) — el DEFAULT del que se parte. El único
/// obligatorio: sin capacidad no hay composición.</param>
/// <param name="RecipePreferred">Receta del delineante (Preferred) — `EffectiveViewsForLevel`.</param>
/// <param name="ProfileAllowed">Perfil documental ± política del conocimiento (`EffectiveViews`)
/// — el conjunto PERMITIDO. Deja de mutar: INFORMA, y un Required lo vence declarándose.</param>
/// <param name="Required">Requisitos de GEOMETRÍA (taladros hoy — `HoleViewSelector.Decide`;
/// features mañana — F1/F2 cuando existan). Jamás desaparecen en silencio.</param>
/// <param name="PruneProposals">PROPUESTAS de poda (MuteViewPruner — deja de borrar: propone,
/// con su motivo, y el engine acepta o rechaza con el suyo).</param>
/// <param name="ExclusiveInfo">Información EXCLUSIVA por vista (snapshot: aristas que solo esa
/// vista enseña — la señal de `DecideMuteViews`/`vistas_geometria`, auditoría F5). El juez de
/// las propuestas de poda: una vista con información exclusiva no se poda sin declararlo.</param>
/// <param name="MinimalStartAllowed">Arranque mínimo (E9) — PROPUESTA de conjunto reducido,
/// subordinada a Required y suelo (el flag lleva OFF con medida; la señal se tipa para que si
/// se re-mide, entre por aquí y no como sexto mutador).</param>
/// <param name="PrimaryHint">DOMINANCIA (reasoning/features): qué vista debería mandar — la
/// lección de P100 (la vista redonda) y la función portante del `EngineeringReasoningEngine`.
/// F7 alimenta esto cuando bbox/cadenas viajen al grafo.</param>
/// <param name="Purposes">PARA QUÉ está cada vista (17ª entrega) — features/reasoning declaran;
/// el engine las estampa en el plan.</param>
/// <param name="HasSymmetry">Simetría documentable («acotar una vez» — `EngineeringContext`).
/// Entra como CONSTRAINT declarada del plan; su consumo es del DimensionPlan.</param>
/// <param name="MinOrthosFloor">SUELO de ortogonales tras poda (el de la 97ª: por debajo de 3
/// la medida da signo impredecible). Se declara como constraint, no se aplica en silencio.</param>
/// <param name="SuppressionDecisions">🏛️ 100.5.5-R1 (27ª): la SUPRESIÓN INFORMADA (100.5.4)
/// entra al engine como señal PROPIA — su juez es la MATRIZ de cobertura (veredicto del
/// DimensionPlanner + reasignación completa, criterio de la 23ª), NO el recuento de aristas
/// exclusivas: por eso NO es un PruneProposal y el veto de `ExclusiveInfo` no le aplica. Los
/// vetos que SÍ le aplican: Required (jamás se suprime, conflicto declarado) y el suelo. Con
/// esto el engine es el ÚLTIMO escritor y el ejecutor solo MATERIALIZA el plan (la mutación
/// POST-resolución de las corridas `_124145`-`_132653` era este segundo escritor).</param>
/// <param name="AdditionProposals">🏛️ 100.5.6 (28ª): propuestas de AÑADIR una vista, con su
/// motivo — hoy el **desarrollo GEMELO** con el que la escalada reparte cotas cuando la chapa
/// PLEGADA se satura (30ª). Era el único mutador de la ruta de chapa según el mapa 100.4
/// (`Escalada +Desarrollo B`) y lo añadía por su cuenta; aquí entra como PROPUESTA y el engine
/// la acepta o la rechaza CON MOTIVO.</param>
/// <param name="MaxOrthos">🏛️ 100.5.6: TECHO de ortogonales que declara la clasificación de la
/// pieza (null = sin techo). Es el dato que convierte en regla explícita lo que era un `if` en
/// el ejecutor: la chapa **plana** conserva UNA sola vista (orden del usuario del 2026-07-10 —
/// su congestión se descarga en DETALLES, no en vistas nuevas) y la **plegada** admite el
/// gemelo. Toda adición que rompa el techo se rechaza DECLARÁNDOLO.</param>
public sealed record ViewAuthoritySignals(
    IReadOnlyList<string> PlannedDefault,
    IReadOnlyList<string>? RecipePreferred = null,
    IReadOnlyList<string>? ProfileAllowed = null,
    IReadOnlyList<AuthoritySignal>? Required = null,
    IReadOnlyList<AuthoritySignal>? PruneProposals = null,
    IReadOnlyDictionary<string, int>? ExclusiveInfo = null,
    IReadOnlyList<string>? MinimalStartAllowed = null,
    AuthoritySignal? PrimaryHint = null,
    IReadOnlyList<ViewPurpose>? Purposes = null,
    bool HasSymmetry = false,
    int MinOrthosFloor = 3,
    IReadOnlyList<AuthoritySignal>? SuppressionDecisions = null,
    IReadOnlyList<AuthoritySignal>? AdditionProposals = null,
    int? MaxOrthos = null);

/// <summary>
/// 🏛️ VIEW AUTHORITY ENGINE (19ª entrega): LA autoridad de resolución de composición — toma
/// TODAS las señales (<see cref="ViewAuthoritySignals"/>) y produce UNA decisión final,
/// explicable y estable: un <see cref="CompositionPlan"/> con la traza de autoridad completa.
///
/// **Qué ES**: la generalización del árbitro de la 100.3 (`ViewPlanner.Resolve`, REQUIRED >
/// PREFERRED > DEFAULT) a las señales que aquel no cubría — perfil/política, propuestas de poda
/// juzgadas contra la información exclusiva del snapshot, dominancia del reasoning, propósitos y
/// suelo. Es el CONSUMIDOR que F1/F2/F5/F7 esperaban (PENDIENTES §F): cuando esas ampliaciones
/// existan, entran como señal tipada por aquí — no como mutador nuevo.
///
/// **Qué NO es (todavía)**: autoridad en PRODUCCIÓN. Ningún generador lo consume — conectar las
/// rutas es 100.5.3-6, cada una con su A/B y el gate R1 (la regla congelada de la 13ª: ninguna
/// autoridad se elimina sin demostrar el traslado por trace). Hasta entonces es la autoridad
/// CANDIDATA: pura, determinista, con suite.
///
/// **Las precedencias (reglas de resolución, en orden)**:
/// 1. REQUIRED (geometría) — nunca desaparece en silencio: si el conjunto elegido lo recorta,
///    se CONSERVA AÑADIENDO (100.3, la sustitución fue la A/B negativa de la 98ª); si ninguna
///    vista estándar lo cubre, se declara INSATISFACIBLE.
/// 2. PREFERRED (receta) — elige el conjunto de partida; sus recortes se respetan salvo Required.
/// 3. PERFIL/POLÍTICA (allowed-set) — filtra lo que queda; un Required vetado por el perfil se
///    conserva y el conflicto queda RESUELTO Y DECLARADO (la respuesta a «¿por qué el perfil
///    tiene permiso?»: NO lo tiene — informa).
/// 4. MINIMAL-START — propuesta de reducción, tras las anteriores y sujeta a Required + suelo.
/// 5. PODA (propuestas) — se juzgan una a una: Required ⇒ rechazo con conflicto declarado ·
///    información exclusiva > 0 ⇒ rechazo con el dato (la Trasera de 24 aristas del canario) ·
///    romper el suelo ⇒ rechazo declarado · si no, ACEPTADA con el motivo del proponente.
/// 6. DOMINANCIA + PROPÓSITOS + SIMETRÍA — se estampan al final sobre lo compuesto.
/// </summary>
public static class ViewAuthorityEngine
{
    public static CompositionPlan Decide(ViewAuthoritySignals signals)
    {
        var trace = new List<string>();
        var reasons = new List<string>();
        var conflict = false;

        // ── Vocabulario declarado (Views): Required con su motivo · receta como Preferred ·
        // el resto de la capacidad como Optional. Nada sin porqué.
        var required = signals.Required ?? Array.Empty<AuthoritySignal>();
        var views = new List<ViewRequirement>();
        foreach (var r in required)
            views.Add(new ViewRequirement(r.View, ViewRequirementLevel.Required, r.Reason));
        foreach (var v in signals.RecipePreferred ?? Array.Empty<string>())
            if (!views.Any(x => Eq(x.Orientation, v)))
                views.Add(new ViewRequirement(v, ViewRequirementLevel.Preferred, "receta del delineante"));
        foreach (var v in signals.PlannedDefault)
            if (!views.Any(x => Eq(x.Orientation, v)))
                views.Add(new ViewRequirement(v, ViewRequirementLevel.Optional, "capacidad de la rejilla"));

        // ── 2. PREFERRED elige el conjunto de partida (sin receta manda la capacidad).
        var hayReceta = signals.RecipePreferred is { Count: > 0 };
        var decision = new List<string>(hayReceta ? signals.RecipePreferred! : signals.PlannedDefault);
        trace.Add(hayReceta
            ? $"Receta elige el conjunto de partida: {string.Join("+", decision)}"
            : $"Sin receta: manda la capacidad de la rejilla ({string.Join("+", decision)})");
        foreach (var v in decision)
            reasons.Add($"{v}={(hayReceta ? "PREFERRED_RECIPE" : "DEFAULT_GRID")}");

        // ── 3. PERFIL/POLÍTICA filtra INFORMANDO (no muta): fuera lo no permitido… salvo Required.
        if (signals.ProfileAllowed is { Count: > 0 } allowed)
        {
            foreach (var v in decision.Where(v => !allowed.Contains(v, Cmp)).ToList())
            {
                if (required.Any(r => Eq(r.View, v)))
                {
                    trace.Add($"⚠️ Perfil/Politica vetaría '{v}' pero es Required — SE CONSERVA (conflicto RESUELTO: Required gana)");
                    reasons.Add($"{v}=REQUIRED_SOBRE_PERFIL");
                    continue;
                }
                decision.Remove(v);
                trace.Add($"Perfil/Politica −{v} (fuera del conjunto permitido)");
                reasons.RemoveAll(x => x.StartsWith(v + "=", StringComparison.OrdinalIgnoreCase));
                reasons.Add($"{v}=EXCLUIDA_POR_PERFIL");
            }
        }

        // ── 1. REQUIRED nunca desaparece en silencio: reponer añadiendo, o declarar insatisfacible.
        var requiredOk = true;
        var conflictosResueltos = 0;
        foreach (var r in required)
        {
            if (decision.Contains(r.View, Cmp)) continue;
            if (signals.PlannedDefault.Contains(r.View, Cmp))
            {
                decision.Add(r.View);
                conflictosResueltos++;
                trace.Add($"Required '{r.View}' recortado por el conjunto elegido — CONSERVADO AÑADIENDO ({r.Reason})");
                reasons.Add($"{r.View}=REQUIRED({r.Reason})");
            }
            else
            {
                requiredOk = false;
                trace.Add($"Required '{r.View}' INSATISFACIBLE: ninguna vista estándar lo cubre ({r.Reason}) — se declara, no se inventa");
            }
        }

        // ── 4. MINIMAL-START: propuesta de reducción, subordinada a Required y suelo.
        if (signals.MinimalStartAllowed is { Count: > 0 } minimal)
        {
            var reducida = decision.Where(v => minimal.Contains(v, Cmp) || required.Any(r => Eq(r.View, v))).ToList();
            if (reducida.Count >= Math.Min(signals.MinOrthosFloor, decision.Count) && reducida.Count > 0)
            {
                foreach (var v in decision.Except(reducida, Cmp))
                    trace.Add($"MinimalStart −{v} (arranque reducido; crecerá por necesidad medida)");
                decision = reducida;
            }
            else
            {
                trace.Add($"MinimalStart RECHAZADO: dejaría {reducida.Count} < suelo {signals.MinOrthosFloor}");
            }
        }

        // ── Plan base con lo decidido hasta aquí.
        var plan = new CompositionPlan(
            views, PrimaryView: null,
            SecondaryViews: decision.ToList(),
            AuxiliaryViews: Array.Empty<string>(),
            DetailViews: Array.Empty<string>(),
            SuppressedViews: Array.Empty<string>(),
            Purposes: Array.Empty<ViewPurpose>(),
            Constraints: Array.Empty<string>(),
            Reasons: reasons,
            AuthorityTrace: trace,
            AuthorityConflict: conflict);

        if (!requiredOk)
            plan = plan with
            {
                AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                    { "REQUIRED_UNSATISFIABLE declarado (limitación geométrica, no conflicto de autoridad)" }).ToList(),
            };

        // ── 5. PODA: cada propuesta se JUZGA (Required · información exclusiva · suelo) y la
        // decisión —aceptar o rechazar— lleva SIEMPRE el motivo de ambas partes.
        foreach (var p in signals.PruneProposals ?? Array.Empty<AuthoritySignal>())
        {
            if (!plan.SecondaryViews.Contains(p.View, Cmp))
            {
                plan = plan with
                {
                    AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                        { $"Poda de '{p.View}' SIN EFECTO (no está compuesta)" }).ToList(),
                };
                continue;
            }
            if (required.Any(r => Eq(r.View, p.View)))
            {
                // La frontera: proponer podar un Required ES el caso C. WithSuppressed lo
                // declararía… pero aquí el engine RESUELVE: se rechaza y el conflicto queda dicho.
                plan = plan with
                {
                    AuthorityConflict = true,
                    AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                        { $"⚠️ Poda de '{p.View}' RECHAZADA: es Required ({p.Reason} vs requisito declarado) — conflicto DECLARADO" }).ToList(),
                };
                continue;
            }
            var exclusiva = signals.ExclusiveInfo?.TryGetValue(p.View, out var n) == true ? n : 0;
            if (exclusiva > 0)
            {
                plan = plan with
                {
                    AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                        { $"Poda de '{p.View}' RECHAZADA: {exclusiva} arista(s) que SOLO esa vista enseña (la lección de la Trasera del conjunto)" }).ToList(),
                };
                continue;
            }
            if (plan.SecondaryViews.Count - 1 < signals.MinOrthosFloor)
            {
                plan = plan with
                {
                    AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                        { $"Poda de '{p.View}' RECHAZADA: dejaría {plan.SecondaryViews.Count - 1} < suelo {signals.MinOrthosFloor} (97ª: signo impredecible)" }).ToList(),
                };
                continue;
            }
            plan = plan.WithSuppressed("Poda", p.View, p.Reason);
        }

        // ── 5-bis (100.5.5-R1). SUPRESIÓN INFORMADA: la decisión YA viene juzgada por la
        // matriz de cobertura (criterio de la 23ª) — aquí el engine la INCORPORA a la
        // resolución para ser el último escritor. A PROPÓSITO sin el veto de ExclusiveInfo
        // (ese veto es de las propuestas de PODA; el juez de la supresión es la matriz —
        // son dos mecanismos distintos y así quedan). Vetos que sí aplican: Required y suelo.
        foreach (var s in signals.SuppressionDecisions ?? Array.Empty<AuthoritySignal>())
        {
            if (!plan.SecondaryViews.Contains(s.View, Cmp))
            {
                plan = plan with
                {
                    AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                        { $"Supresion de '{s.View}' SIN EFECTO (no está compuesta)" }).ToList(),
                };
                continue;
            }
            if (required.Any(r => Eq(r.View, s.View)))
            {
                plan = plan with
                {
                    AuthorityConflict = true,
                    AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                        { $"⚠️ Supresion de '{s.View}' RECHAZADA: es Required ({s.Reason} vs requisito declarado) — conflicto DECLARADO" }).ToList(),
                };
                continue;
            }
            if (plan.SecondaryViews.Count - 1 < signals.MinOrthosFloor)
            {
                plan = plan with
                {
                    AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                        { $"Supresion de '{s.View}' RECHAZADA: dejaría {plan.SecondaryViews.Count - 1} < suelo {signals.MinOrthosFloor}" }).ToList(),
                };
                continue;
            }
            plan = plan.WithSuppressed("Supresion", s.View, s.Reason);
        }

        // ── 5-ter (100.5.6). ADICIONES PROPUESTAS: el gemelo de la escalada de chapa deja de
        // añadirse solo. Se juzga con el TECHO que declara la clasificación — la regla «la chapa
        // plana conserva UNA vista» (orden del usuario, 2026-07-10) pasa de ser un `if` en el
        // ejecutor a ser un DATO que el engine aplica y explica. Mismo patrón que el criterio
        // por nivel de la 100.5.5: el criterio viaja en la señal, el juicio vive aquí.
        foreach (var a in signals.AdditionProposals ?? Array.Empty<AuthoritySignal>())
        {
            if (plan.SecondaryViews.Contains(a.View, Cmp) ||
                string.Equals(plan.PrimaryView, a.View, StringComparison.OrdinalIgnoreCase))
            {
                plan = plan with
                {
                    AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                        { $"Adicion de '{a.View}' SIN EFECTO (ya estaba compuesta)" }).ToList(),
                };
                continue;
            }
            if (signals.MaxOrthos is { } techo && plan.SecondaryViews.Count + 1 > techo)
            {
                plan = plan with
                {
                    AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                        { $"Adicion de '{a.View}' RECHAZADA: rompería el techo de {techo} ortogonal(es) " +
                          $"que declara la clasificación ({a.Reason})" }).ToList(),
                };
                continue;
            }
            plan = plan with
            {
                SecondaryViews = plan.SecondaryViews.Concat(new[] { a.View }).ToList(),
                Reasons = plan.Reasons.Concat(new[] { $"{a.View}=ADDED(Adicion: {a.Reason})" }).ToList(),
                AuthorityTrace = plan.AuthorityTrace.Concat(new[]
                    { $"Adicion +{a.View} ACEPTADA ({a.Reason})" }).ToList(),
            };
        }

        // ── 6. Dominancia, propósitos y restricciones declaradas.
        if (signals.PrimaryHint is { } hint)
            plan = plan.WithPrimary(hint.View, hint.Reason);
        foreach (var purpose in signals.Purposes ?? Array.Empty<ViewPurpose>())
            plan = plan.WithPurpose(purpose.View, purpose.Purpose);
        plan = plan.WithConstraint($"suelo ≥{signals.MinOrthosFloor} ortogonales tras poda");
        if (signals.HasSymmetry)
            plan = plan.WithConstraint("simetría documentable: acotar una vez (consumo = DimensionPlan)");

        return plan;
    }

    /// <summary>La línea `[ViewAuthority]` — planned (capacidad) → resolved (la decisión), con
    /// las métricas de la 19ª entrega. `applied` lo mide después la traza `[Composicion]` contra
    /// la hoja real: `mutations_after_resolution=0` es el criterio de que NADIE tocó nada.</summary>
    public static string Summary(ViewAuthoritySignals signals, CompositionPlan plan)
    {
        var resolved = (plan.PrimaryView is { } p ? new[] { p } : Array.Empty<string>())
            .Concat(plan.SecondaryViews).ToList();
        return $"planned={string.Join("+", signals.PlannedDefault)} · " +
               $"resolved={string.Join("+", resolved)} · " +
               $"required_preserved={(plan.AuthorityTrace.Any(t => t.Contains("INSATISFACIBLE")) ? "NO(declarado)" : "YES")} · " +
               $"suppressed={plan.SuppressedViews.Count} · " +
               $"authority_conflict={(plan.AuthorityConflict ? "YES" : "no")}";
    }

    private static readonly StringComparer Cmp = StringComparer.OrdinalIgnoreCase;
    private static bool Eq(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
