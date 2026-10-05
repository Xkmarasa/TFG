using InventorDrawingAutomation.Core.Drafting;

namespace InventorDrawingAutomation.Core.DecisionMining;

// ─────────────────────────────────────────────────────────────────────────────
//  CRIT-D productor (93ª-septies) — QUIEN PRODUCE LOS DELTAS.
//
//  El tipo `CriterionDelta` existía y estaba testeado desde la 93ª-sexies, pero
//  NADIE lo emitía: los deltas se escribían A MANO en
//  `227_idw\pke\delta-criterio-nocturna.md`. Un artefacto que solo produce un
//  analista no escala y no se puede re-medir tras cada corrida.
//
//  Aquí está el paso que faltaba: de los dos `DraftingDecisionSet` que
//  `--comparar-decisiones` YA empareja (generado ↔ humano) salen los deltas, con
//  su estrato, su magnitud relativa y —lo importante— la DECISIÓN que los explica.
//
//  REGLA INNEGOCIABLE (la que separa esto de adivinar): la decisión y el knob NO
//  los deduce el código. Salen de un CATÁLOGO DECLARADO con las reglas ya MEDIDAS
//  (DELTA-1..5 de la nocturna). Si ninguna regla encaja, el delta se emite con
//  `CriterionDelta.SinMecanismo` — resultado de primera clase, no un hueco: el
//  recuento de esos deltas es la métrica útil («cuánto de la diferencia no
//  sabemos explicar todavía»).
//
//  Y una segunda regla, la de siempre: un eje sin señal en UNO de los dos lados
//  no se compara. Los `BalloonCount`/`Document` nulos son «el lector no lo trajo»,
//  jamás 0 (la lección de D7b) — omitir es honesto, comparar contra 0 no lo es.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Dirección de la diferencia que una regla del catálogo describe.</summary>
public enum DeltaDirection
{
    /// <summary>El motor se queda CORTO respecto al humano (motor &lt; humano).</summary>
    MotorMenos,

    /// <summary>El motor se pasa (motor &gt; humano).</summary>
    MotorMas,

    /// <summary>La regla vale en los dos sentidos.</summary>
    Cualquiera,
}

/// <summary>
/// UNA regla del catálogo: «cuando la métrica X del aspecto Y difiere en este sentido (y en este
/// nivel), la decisión que lo explica es ésta y se tocaría aquí». Cada regla nace de una MEDIDA
/// —no de una intuición— y lleva su identificador para poder auditarla contra el documento que la
/// midió.
/// </summary>
/// <param name="Id">DELTA-1..5 (o el que se añada), tal como se registró al medirlo.</param>
/// <param name="Metrica">Nombre de la magnitud comparada, el mismo que emite el productor.</param>
/// <param name="Nivel">Nivel de plano al que aplica (<see cref="Pke.PlanoLevel"/>); null = todos.</param>
/// <param name="Knob">Knob/mecanismo que lo expresaría, o <see cref="CriterionDelta.SinMecanismo"/>.</param>
public sealed record DeltaRule(
    string Id,
    DeltaAspect Aspecto,
    string Metrica,
    DeltaDirection Direccion,
    string? Nivel,
    string Decision,
    string Knob)
{
    public bool Aplica(DeltaAspect aspecto, string metrica, string? nivel, double motor, double humano) =>
        Aspecto == aspecto &&
        string.Equals(Metrica, metrica, StringComparison.OrdinalIgnoreCase) &&
        (Nivel == null || string.Equals(Nivel, nivel, StringComparison.OrdinalIgnoreCase)) &&
        Direccion switch
        {
            DeltaDirection.MotorMenos => motor < humano,
            DeltaDirection.MotorMas => motor > humano,
            _ => true,
        };
}

/// <summary>
/// EL CATÁLOGO — las reglas que YA se midieron (`227_idw\pke\delta-criterio-nocturna.md`,
/// nocturna 93ª-quinquies). No se amplía con hipótesis: una regla entra aquí cuando su medida
/// existe, y hasta entonces sus deltas salen como <see cref="CriterionDelta.SinMecanismo"/>.
/// </summary>
public static class DeltaRuleCatalog
{
    public static readonly IReadOnlyList<DeltaRule> Vigente = new[]
    {
        // DELTA-1 — en FABRICACIÓN el motor acota de menos (media 3,5 vs 8,3; P008 4 vs 17). No es
        // de filtro: las cotas que faltan no llegan del Retrieve. Cauce: ALIGN/F24.
        new DeltaRule("DELTA-1", DeltaAspect.Cotas, "cotas", DeltaDirection.MotorMenos,
            Pke.PlanoLevel.Fabricacion,
            "el delineante acota TODO lo que el operario fabrica (posiciones de taladros, " +
            "espesores, alturas de resalte), no el mínimo que define la pieza",
            CriterionDelta.SinMecanismo),

        // DELTA-2 — la iso de pieza. ⚠️ CORREGIDO (93ª-septies): el «0/6 piezas humanas con iso» de
        // la nocturna venía de leer el digest con la legenda PERMUTADA. La fuente primaria
        // (*.decisions.json) dice 3/6 SIN iso (P002/P004/P018) y 3/6 CON ella (P008/P011/P014), y
        // las recetas lo parten por FAMILIA: Estructuras 32-49 % (Chapa media 25 % → «no»), Tolvas
        // 88-90 %, Diseño mecánico 60-67 %. No es criterio universal, es del ESTRATO — que es
        // justo lo que el knob adoptado (V-recetas por estrato) resuelve.
        new DeltaRule("DELTA-2", DeltaAspect.Vistas, "iso", DeltaDirection.MotorMas,
            Pke.PlanoLevel.Fabricacion,
            "la iso de pieza la decide el estrato, no el perfil (Estructuras casi no la usa)",
            "PolicyConsumptionGate.EnableViewRecipes (+ MinimalViewPlanner, E9)"),

        // DELTA-3 — «cavidad o taladro ciego ⇒ corte». ⚠️ SU EVIDENCIA SE CAYÓ (93ª-septies): el
        // «3/6 piezas del 14142 con sección» y el «88 % de la fabricación de Tolvas» eran los dos
        // la MISMA permutación de la legenda del digest — ese 88 % es el % de ISO de Tolvas (su
        // sección real es 17 %), y de las 6 piezas del 14142 ninguna lleva sección. La regla se
        // CONSERVA porque la decisión que nombra sigue siendo la hipótesis a medir (señal:
        // ModelCard.InteriorFeatures, P3b), pero hoy NO tiene soporte en este corpus.
        new DeltaRule("DELTA-3", DeltaAspect.Secciones, "secciones", DeltaDirection.MotorMenos,
            Pke.PlanoLevel.Fabricacion,
            "cavidad o taladro ciego ⇒ corte, independiente del nivel documental " +
            "(hipótesis SIN soporte medido tras corregir la legenda del digest)",
            CriterionDelta.SinMecanismo),

        // DELTA-4 — el conjunto humano CONCENTRA (Depósito 12v/46n en UN plano) y el motor REPARTE.
        // Es D9, confirmado con tres casos; `EffectiveSections` no llega a la vista general.
        new DeltaRule("DELTA-4", DeltaAspect.Cotas, "cotas", DeltaDirection.MotorMenos,
            Pke.PlanoLevel.Conjunto,
            "las posiciones de bocas y las secciones van en la VISTA GENERAL del conjunto (D9)",
            CriterionDelta.SinMecanismo),

        new DeltaRule("DELTA-4", DeltaAspect.Secciones, "secciones", DeltaDirection.MotorMenos,
            Pke.PlanoLevel.Conjunto,
            "las posiciones de bocas y las secciones van en la VISTA GENERAL del conjunto (D9)",
            CriterionDelta.SinMecanismo),

        // DELTA-5 — el plano de MONTAJE humano = globos + tabla + pocas cotas EN EL MISMO plano;
        // el motor separa acotado (sin globos) y despiece. 36 planos de montaje lo sostienen (D7b).
        // ⚠️ Medido en el emparejado real (Soportación, 93ª-septies): el despiece del motor SÍ pone
        // globos, y más que el humano (32 vs 18) — la regla NO dispara ahí y el delta sale como
        // «sin mecanismo», que es lo honesto: lo que DELTA-5 describe es el REPARTO en dos planos,
        // y un comparador que empareja plano-a-plano por nombre no puede ver un reparto.
        new DeltaRule("DELTA-5", DeltaAspect.Globos, "globos", DeltaDirection.MotorMenos,
            Pke.PlanoLevel.Montaje,
            "el montaje identifica con globos y tabla en el MISMO plano, con pocas cotas",
            "politicas-montaje-conjunto.json (⏸ Fase II)"),
    };
}

/// <summary>
/// D — EL PRODUCTOR: dos `DraftingDecisionSet` emparejados → los <see cref="CriterionDelta"/> que
/// los separan. Puro y determinista.
/// </summary>
public static class CriterionDeltaProducer
{
    /// <summary>
    /// Magnitud RELATIVA mínima para emitir un delta. Solo filtra el INFORME (nada de la
    /// generación depende de este número): por debajo son diferencias de redondeo entre dos
    /// porcentajes, no criterio. Se puede subir/bajar por parámetro sin recompilar nada más.
    /// </summary>
    public const double UmbralMagnitud = 0.10;

    /// <summary>Los deltas de UN plano emparejado, ordenados por recorrido.</summary>
    public static List<CriterionDelta> Produce(
        string planoId,
        CorpusStratum stratum,
        DraftingDecisionSet motor,
        DraftingDecisionSet humano,
        IReadOnlyList<DeltaRule>? catalogo = null,
        double umbral = UmbralMagnitud)
    {
        var reglas = catalogo ?? DeltaRuleCatalog.Vigente;
        var deltas = new List<CriterionDelta>();

        foreach (var (aspecto, metrica, valorMotor, valorHumano) in Observaciones(motor, humano))
        {
            var magnitud = CriterionDeltaRanker.Magnitude(valorMotor, valorHumano);
            if (magnitud < umbral) continue;   // sin recorrido: no es criterio, es redondeo.

            var regla = reglas.FirstOrDefault(r =>
                r.Aplica(aspecto, metrica, stratum.Nivel, valorMotor, valorHumano));

            var evidencia = new List<string>
            {
                $"{metrica}: motor {Num(valorMotor)} vs humano {Num(valorHumano)}",
                $"estrato {stratum.Key}",
            };
            if (regla != null) evidencia.Add($"regla {regla.Id} (medida en la nocturna 93ª)");

            deltas.Add(new CriterionDelta(
                planoId,
                stratum,
                aspecto,
                $"{metrica} = {Num(valorMotor)}",
                $"{metrica} = {Num(valorHumano)}",
                regla?.Decision
                    // Sin regla no se inventa la decisión: se declara que no la sabemos. Estos son
                    // los que hay que ir a MEDIR — y su recuento es el que dice cuánto falta.
                    ?? $"sin regla en el catálogo que explique esta diferencia de {metrica}",
                regla?.Knob ?? CriterionDelta.SinMecanismo,
                evidencia,
                magnitud));
        }

        return CriterionDeltaRanker.Rank(deltas);
    }

    /// <summary>
    /// Las magnitudes comparables de los dos lados. Una métrica solo aparece si AMBOS lados la
    /// traen: `Document` null (JSON anterior a la firma de documento) o `BalloonCount` null (JSON
    /// anterior a D7b) son ausencia de lectura, no ceros.
    /// </summary>
    private static IEnumerable<(DeltaAspect Aspecto, string Metrica, double Motor, double Humano)>
        Observaciones(DraftingDecisionSet motor, DraftingDecisionSet humano)
    {
        // ── Cotas y su organización: la firma de decisión existe siempre ──
        yield return (DeltaAspect.Cotas, "cotas",
            motor.Signature.TotalDimensions, humano.Signature.TotalDimensions);
        yield return (DeltaAspect.Referencias, "encadenadas-pct",
            motor.Signature.ChainedLinearPct, humano.Signature.ChainedLinearPct);
        yield return (DeltaAspect.Referencias, "grupos-baseline",
            motor.Signature.BaselineGroupCount, humano.Signature.BaselineGroupCount);
        yield return (DeltaAspect.Agrupacion, "repetidas-pct",
            motor.Signature.RepeatedValuePct, humano.Signature.RepeatedValuePct);
        yield return (DeltaAspect.Orden, "envolvente-fuera-pct",
            motor.Signature.EnvelopeOutsidePct, humano.Signature.EnvelopeOutsidePct);

        // ── Composición del documento: solo si los dos lados tienen firma de documento ──
        if (motor.Document is not { } dm || humano.Document is not { } dh) yield break;

        yield return (DeltaAspect.Vistas, "vistas", dm.ViewCount, dh.ViewCount);
        yield return (DeltaAspect.Vistas, "ortogonales", dm.OrthoCount, dh.OrthoCount);
        yield return (DeltaAspect.Vistas, "iso", dm.IsoCount, dh.IsoCount);
        yield return (DeltaAspect.Vistas, "detalles", dm.DetailCount, dh.DetailCount);
        yield return (DeltaAspect.Secciones, "secciones", dm.SectionCount, dh.SectionCount);
        yield return (DeltaAspect.Tablas, "tablas", dm.TableCount, dh.TableCount);

        // Globos: null = el lector no los trajo (pre-D7b). Ese lado no se compara.
        if (dm.BalloonCount is int gm && dh.BalloonCount is int gh)
            yield return (DeltaAspect.Globos, "globos", gm, gh);
    }

    /// <summary>
    /// Informe legible de un conjunto de deltas: los de más recorrido primero, los candidatos a
    /// mecanismo agrupados por su decisión (así nació D9, con tres casos) y —la métrica que de
    /// verdad importa— cuánta diferencia NO sabemos explicar todavía.
    /// </summary>
    public static string Informe(IReadOnlyList<CriterionDelta> deltas, int top = 20)
    {
        var sb = new System.Text.StringBuilder();
        var sinMecanismo = deltas.Count(d => d.PideMecanismoNuevo);
        var pct = deltas.Count == 0 ? 0 : 100.0 * sinMecanismo / deltas.Count;

        sb.AppendLine("=== DELTA DE CRITERIO (CRIT-D) ===");
        sb.AppendLine($"{deltas.Count} delta(s) · {sinMecanismo} sin mecanismo que los exprese " +
                      $"({pct:0}% de la diferencia SIN explicar)");
        sb.AppendLine();

        sb.AppendLine($"--- LOS DE MÁS RECORRIDO (hasta {top}) ---");
        if (deltas.Count == 0)
            sb.AppendLine("  (ninguno por encima del umbral: el motor y el humano deciden igual)");
        foreach (var d in deltas.Take(top)) sb.AppendLine("  " + d.Describe());

        var candidatos = CriterionDeltaRanker.CandidatosAMecanismo(deltas);
        sb.AppendLine();
        sb.AppendLine($"--- CANDIDATOS A MECANISMO NUEVO, por decisión: {candidatos.Count} ---");
        if (candidatos.Count == 0)
            sb.AppendLine("  (ninguno: todo delta medido tiene ya un knob que lo expresa)");
        foreach (var (decision, casos, planos) in candidatos)
            sb.AppendLine($"  ⭐ {casos} caso(s) — «{decision}»" +
                          $"\n      planos: {string.Join(", ", planos.Take(6))}" +
                          (planos.Count > 6 ? " …" : ""));

        return sb.ToString();
    }

    private static string Num(double v) =>
        v == Math.Floor(v)
            ? ((long)v).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
}
