namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>Necesidad de una cota planificada (20ª entrega, paso 10).</summary>
public enum DimensionNeed { Required, Useful, Redundant }

/// <summary>Una cota PLANIFICADA: qué información comunica, en qué vista debe aparecer, desde
/// qué referencia, con qué necesidad y por qué. El QUÉ antes del DÓNDE físico (el layout no
/// participa aquí).</summary>
public sealed record PlannedDimension(
    string Information,
    string TargetView,
    string Reference,
    DimensionNeed Need,
    string Reason);

/// <summary>Una reasignación declarada: información que hoy podría vivir en una vista y puede
/// alojarse equivalente-o-mejor en otra — la unidad de la DEMOSTRACIÓN que exige el
/// criterio-contrato de la Frontal.</summary>
public sealed record ViewReassignment(string Information, string ToView, string Reason);

/// <summary>El veredicto de supresión de una vista según la INFORMACIÓN (no según el ojo):
/// solo es suprimible si ninguna característica la EXIGE y todo lo flexible tiene destino.</summary>
public sealed record SuppressionVerdict(
    string View,
    bool CanSuppress,
    IReadOnlyList<ViewReassignment> Reassignments,
    IReadOnlyList<string> Blockers,
    string Reason);

/// <summary>El plan de acotación (paso 10): las cotas que DEBEN existir (desde la matriz de
/// cobertura), los déficits declarados y la traza. Semilla observacional: nadie lo consume.</summary>
public sealed record DimensionPlan(
    IReadOnlyList<PlannedDimension> Dimensions,
    IReadOnlyList<string> DeficitsDeclared,
    IReadOnlyList<string> Trace)
{
    public string Summary() =>
        $"cotas_planificadas={Dimensions.Count} " +
        $"(required={Dimensions.Count(d => d.Need == DimensionNeed.Required)}) · " +
        $"deficits={DeficitsDeclared.Count}";
}

/// <summary>
/// 🧭 DIMENSION PLANNER (20ª entrega, paso 10 — SEMILLA): consume la MATRIZ DE COBERTURA y
/// responde la cadena del usuario en las preguntas que ya tienen señal — *¿qué información
/// necesito comunicar?* (filas de la matriz) → *¿en qué vista debe aparecer?* (TargetView, con
/// déficit declarado si la vista exigida no está compuesta) → *¿qué referencias?* (la columna
/// de la matriz; el DatumPlan cuando viaje) → *¿qué cotas son necesarias?* (las Missing/Partial
/// son la lista de generación — el «Delta-1»).
///
/// Y la pieza que convierte el veredicto visual en demostración:
/// <see cref="TrySuppressView"/> — una vista solo es suprimible-por-información si NINGUNA
/// característica la EXIGE (los taladros exigen su vista redonda) y toda la información
/// flexible que podría alojar tiene destino declarado en las supervivientes. **Límite honesto
/// v1**: esta semilla razona sobre las NECESIDADES (matriz), no sobre la colocación ACTUAL de
/// cada cota (la señal cota-por-ancla de la corrida entra en la siguiente fase); por eso el
/// veredicto habla de «alojable», no de «movida». Puro, determinista, sin consumidores.
/// </summary>
public static class DimensionPlanner
{
    /// <summary>Las vistas que pueden ALOJAR una fila (21ª iteración): manda `AllowedViews`
    /// cuando existe; sin ella, el texto flexible/no-resuelto = cualquiera, y un nombre canónico
    /// = solo esa. Null = sin restricción.</summary>
    private static IReadOnlyList<string>? HostViews(CoverageRow row)
    {
        if (row.AllowedViews is { Count: > 0 }) return row.AllowedViews;
        if (row.RequiredView.StartsWith("cualquier", StringComparison.OrdinalIgnoreCase) ||
            row.RequiredView.StartsWith("(", StringComparison.Ordinal))
            return null;
        return new[] { row.RequiredView };
    }

    public static DimensionPlan Plan(CoverageMatrix coverage, IReadOnlyList<string> composedViews)
    {
        var dims = new List<PlannedDimension>();
        var deficits = new List<string>();
        var trace = new List<string>();

        foreach (var row in coverage.Rows)
        {
            if (row.Status == CoverageStatus.NoSignal)
            {
                trace.Add($"{row.Feature}: sin señal — no se planifica nada (D7)");
                continue;
            }

            // Déficit de composición: ninguna de las vistas que PUEDEN alojar la información
            // está compuesta (null = sin restricción, no puede haber déficit).
            var anfitrionas = HostViews(row);
            var vistaCompuesta = anfitrionas == null ||
                anfitrionas.Any(h => composedViews.Contains(h, StringComparer.OrdinalIgnoreCase));
            if (!vistaCompuesta)
                deficits.Add($"{row.Feature}: exige alguna de [{string.Join("/", anfitrionas!)}] y la " +
                             "composición no tiene ninguna — déficit de COMPOSICIÓN declarado (se dice, no se arregla aquí)");

            switch (row.Status)
            {
                case CoverageStatus.Missing:
                    dims.Add(new PlannedDimension(row.Feature, row.RequiredView, row.Reference,
                        DimensionNeed.Required, $"sin cubrir: {row.Evidence}"));
                    break;
                case CoverageStatus.Partial:
                    dims.Add(new PlannedDimension($"{row.Feature} (la parte que falta)",
                        row.RequiredView, row.Reference, DimensionNeed.Required,
                        $"parcial: {row.Evidence}"));
                    break;
                case CoverageStatus.Covered:
                    trace.Add($"{row.Feature}: cubierta ({row.Evidence})");
                    break;
            }
        }

        return new DimensionPlan(dims, deficits, trace);
    }

    /// <summary>El criterio-contrato de la 20ª, ejecutable: ¿puede suprimirse <paramref name="view"/>
    /// sin perder información NECESARIA? Bloqueo = una característica que EXIGE esa vista;
    /// lo flexible se declara alojable en la primera superviviente que quede.</summary>
    public static SuppressionVerdict TrySuppressView(
        CoverageMatrix coverage, string view, IReadOnlyList<string> remainingViews)
    {
        var blockers = new List<string>();
        var reassignments = new List<ViewReassignment>();

        foreach (var r in coverage.Rows.Where(r => r.Status != CoverageStatus.NoSignal))
        {
            var anfitrionas = HostViews(r);
            if (anfitrionas == null)
            {
                // Sin restricción: alojable en cualquier superviviente.
                if (remainingViews.Count > 0)
                    reassignments.Add(new ViewReassignment(r.Feature, remainingViews[0],
                        $"sin restricción de vista: alojable en '{remainingViews[0]}'"));
                continue;
            }
            if (!anfitrionas.Contains(view, StringComparer.OrdinalIgnoreCase))
                continue; // esta información no vive en la vista candidata: no le afecta

            var otras = anfitrionas
                .Where(h => remainingViews.Contains(h, StringComparer.OrdinalIgnoreCase))
                .ToList();
            if (otras.Count == 0)
                // La candidata es la ÚLTIMA compuesta que puede mostrar esta información:
                // PROTEGIDA POR DATO (la Lateral del veredicto visual, ahora con mecanismo).
                blockers.Add($"{r.Feature}: '{view}' es la única compuesta de [{string.Join("/", anfitrionas)}] que puede mostrarla ({r.RequiredDims})");
            else
                reassignments.Add(new ViewReassignment(r.Feature, otras[0],
                    $"alojable en '{otras[0]}' (también muestra ese eje/información)"));
        }

        var can = blockers.Count == 0 && remainingViews.Count > 0;
        return new SuppressionVerdict(view, can, reassignments, blockers,
            can
                ? $"ninguna característica queda huérfana sin '{view}'; {reassignments.Count} información(es) con destino declarado"
                : blockers.Count > 0
                    ? $"{blockers.Count} característica(s) quedarían sin vista — suprimir '{view}' perdería información necesaria"
                    : "sin vistas supervivientes donde alojar nada");
    }

    /// <summary>Una propuesta COTA-A-COTA (21ª-bis): la cota (por su valor) → característica
    /// que expresa → vista destino entre las supervivientes. Las sin asociación se DECLARAN —
    /// el número exacto de lo que F5 tiene que resolver para que la supresión sea ejecutable.</summary>
    public sealed record DimensionReassignment(double ValueCm, string? Feature, string? ToView, string Reason);

    /// <summary>
    /// 🧭 (b) de la 21ª — LA REASIGNACIÓN COTA-A-COTA, como propuesta declarada: cada cota de
    /// la vista candidata se asocia (por VALOR, la heurística v1.1 — Ø o radio para agujeros) a
    /// la característica que expresa y HEREDA su destino. Observación pura: propone, no mueve.
    /// </summary>
    public static IReadOnlyList<DimensionReassignment> ProposeReassignments(
        CoverageMatrix coverage, string view, IReadOnlyList<string> remainingViews,
        IReadOnlyList<double> dimValuesInViewCm)
    {
        var result = new List<DimensionReassignment>();
        foreach (var valorCota in dimValuesInViewCm)
        {
            CoverageRow? asociada = null;
            var comoRadio = false;
            foreach (var r in coverage.Rows)
            {
                if (r.Status == CoverageStatus.NoSignal || r.ValueCm is not { } vc) continue;
                if (MatchesValue(valorCota, vc)) { asociada = r; break; }
                if (r.Feature.StartsWith("agujero", StringComparison.OrdinalIgnoreCase) &&
                    MatchesValue(valorCota, vc / 2.0)) { asociada = r; comoRadio = true; break; }
            }

            if (asociada == null)
            {
                result.Add(new DimensionReassignment(valorCota, null, null,
                    "sin asociación cota↔característica disponible (F5) — no se propone destino"));
                continue;
            }

            var anfitrionas = HostViews(asociada);
            var destino = anfitrionas == null
                ? (remainingViews.Count > 0 ? remainingViews[0] : null)
                : anfitrionas.FirstOrDefault(h => remainingViews.Contains(h, StringComparer.OrdinalIgnoreCase));
            result.Add(destino == null
                ? new DimensionReassignment(valorCota, asociada.Feature, null,
                    $"expresa «{asociada.Feature}» y NINGUNA superviviente puede mostrarla — la supresión perdería esta cota")
                : new DimensionReassignment(valorCota, asociada.Feature, destino,
                    $"expresa «{asociada.Feature}»{(comoRadio ? " (como radio)" : "")} → '{destino}' (heurística de valor)"));
        }
        return result;
    }

    private static bool MatchesValue(double dimValueCm, double featureValueCm) =>
        featureValueCm > 0 &&
        Math.Abs(dimValueCm - featureValueCm) <=
        featureValueCm * InformationCoverageEngine.ValueMatchTolerance;

    // ── 🧭 22ª: EL SEGUNDO ESCALÓN DE ASOCIACIÓN — ANCLAJE GEOMÉTRICO ─────────────────────────
    // La lectura del usuario sobre las 4 huérfanas de Fijacion 80: «posiciones de taladros,
    // acotado general, chaflanes — para asociarlas hace falta anclaje geométrico». Este escalón
    // usa la señal que el snapshot YA lleva: una cota cuyo ANCLA cae sobre el círculo de un
    // taladro (centro o borde) es una cota DE ESE taladro — típicamente su POSICIÓN — y hereda
    // su destino. Certeza declarada como «N-geom (ancla sobre el taladro)», nunca como hecho.

    /// <summary>Una cota observada: valor + anclas (espacio de hoja) — lo que el snapshot da.</summary>
    public sealed record DimObservation(double ValueCm, IReadOnlyList<Snapshot.Point2D> Anchors);

    /// <summary>Un círculo de taladro visible en la vista candidata (centro + radio, hoja).</summary>
    public sealed record HoleCircle(Snapshot.Point2D Center, double RadiusCm);

    /// <summary>Margen extra (cm de hoja) sobre el radio para aceptar un ancla como «sobre el
    /// taladro» (el ancla de una posición vive en el centro; la de un Ø, en el borde).</summary>
    public const double AnchorNearHoleExtraCm = 0.3;

    /// <summary>Distancia (cm de hoja) de un punto a una curva del snapshot: círculo/arco por
    /// |dist(centro)−radio|; recta por distancia al segmento; sin geometría legible = ∞.</summary>
    private static double DistanceToCurve(Snapshot.Point2D p, Snapshot.CurveInfo c)
    {
        if (c.Center is { } centro && c.RadiusCm is { } radio)
        {
            var dc = Math.Sqrt((p.X - centro.X) * (p.X - centro.X) + (p.Y - centro.Y) * (p.Y - centro.Y));
            return Math.Abs(dc - radio);
        }
        if (c.Start is { } s && c.End is { } e)
        {
            var vx = e.X - s.X; var vy = e.Y - s.Y;
            var largo2 = vx * vx + vy * vy;
            var t = largo2 <= 0 ? 0 : Math.Max(0, Math.Min(1, ((p.X - s.X) * vx + (p.Y - s.Y) * vy) / largo2));
            var qx = s.X + t * vx; var qy = s.Y + t * vy;
            return Math.Sqrt((p.X - qx) * (p.X - qx) + (p.Y - qy) * (p.Y - qy));
        }
        return double.MaxValue;
    }

    /// <summary>Tolerancia (cm de hoja) para aceptar que un ancla está SOBRE una arista.</summary>
    public const double AnchorOnEdgeToleranceCm = 0.15;

    /// <summary>
    /// 🧭 22ª-bis — TERCER ESCALÓN, por ARISTA COMPARTIDA (solo snapshot, la regla del usuario):
    /// una cota huérfana cuyo ancla está SOBRE una curva con `EdgeKey` de su vista mide ESA
    /// arista — y si la MISMA clave se ve en una superviviente, ese es su destino («su arista
    /// también se ve allí»). Sin semántica de característica: identidad de arista pura, que es
    /// exactamente lo que las posiciones/chaflanes/acotado general necesitan. Certeza declarada
    /// «N-geom-arista».
    /// </summary>
    public static IReadOnlyList<DimensionReassignment> ProposeReassignments(
        CoverageMatrix coverage, string view, IReadOnlyList<string> remainingViews,
        IReadOnlyList<DimObservation> dims, IReadOnlyList<HoleCircle>? holeCirclesInView,
        IReadOnlyDictionary<string, IReadOnlyList<Snapshot.CurveInfo>>? curvesByView)
    {
        var basePropuestas = ProposeReassignments(coverage, view, remainingViews, dims, holeCirclesInView);
        if (curvesByView == null || !curvesByView.TryGetValue(view, out var curvasPropias))
            return basePropuestas;

        var result = new List<DimensionReassignment>(basePropuestas.Count);
        for (var i = 0; i < basePropuestas.Count; i++)
        {
            var actual = basePropuestas[i];
            if (actual.ToView != null) { result.Add(actual); continue; }

            // Claves de las aristas que esta cota ancla en SU vista.
            var claves = new HashSet<int>();
            foreach (var ancla in dims[i].Anchors)
                foreach (var c in curvasPropias)
                    if (c.EdgeKey is { } clave && DistanceToCurve(ancla, c) <= AnchorOnEdgeToleranceCm)
                        claves.Add(clave);
            if (claves.Count == 0) { result.Add(actual); continue; }

            var destino = remainingViews.FirstOrDefault(rv =>
                curvesByView.TryGetValue(rv, out var curvasRv) &&
                curvasRv.Any(c => c.EdgeKey is { } k && claves.Contains(k)));
            result.Add(destino == null
                ? actual with
                {
                    Reason = actual.Reason +
                        $" · su(s) arista(s) [{string.Join(",", claves)}] NO se ven en ninguna superviviente (N-geom-arista)",
                }
                : new DimensionReassignment(actual.ValueCm, $"arista compartida [{string.Join(",", claves)}]",
                    destino, $"su arista también se ve en '{destino}' (N-geom-arista, clave compartida)"));
        }
        return result;
    }

    /// <summary>Sobrecarga con anclaje geométrico: primero el VALOR (v1.1); si no asocia y un
    /// ancla cae sobre un círculo de taladro de la vista, la cota es de ESE taladro (posición) y
    /// hereda su destino. Lo que ni valor ni ancla explican queda declarado (F5).</summary>
    public static IReadOnlyList<DimensionReassignment> ProposeReassignments(
        CoverageMatrix coverage, string view, IReadOnlyList<string> remainingViews,
        IReadOnlyList<DimObservation> dims, IReadOnlyList<HoleCircle>? holeCirclesInView)
    {
        var porValor = ProposeReassignments(
            coverage, view, remainingViews, dims.Select(d => d.ValueCm).ToList());
        if (holeCirclesInView is not { Count: > 0 })
            return porValor;

        var filaAgujero = coverage.Rows.FirstOrDefault(r =>
            r.Status != CoverageStatus.NoSignal &&
            r.Feature.StartsWith("agujero", StringComparison.OrdinalIgnoreCase));
        if (filaAgujero == null) return porValor;

        var anfitrionas = HostViews(filaAgujero);
        var destinoAgujero = anfitrionas == null
            ? (remainingViews.Count > 0 ? remainingViews[0] : null)
            : anfitrionas.FirstOrDefault(h => remainingViews.Contains(h, StringComparer.OrdinalIgnoreCase));

        var result = new List<DimensionReassignment>(porValor.Count);
        for (var i = 0; i < porValor.Count; i++)
        {
            var actual = porValor[i];
            if (actual.Feature != null || destinoAgujero == null) { result.Add(actual); continue; }

            var sobreTaladro = dims[i].Anchors.Any(a => holeCirclesInView.Any(c =>
            {
                var dx = a.X - c.Center.X;
                var dy = a.Y - c.Center.Y;
                return Math.Sqrt(dx * dx + dy * dy) <= c.RadiusCm + AnchorNearHoleExtraCm;
            }));
            result.Add(sobreTaladro
                ? new DimensionReassignment(actual.ValueCm, filaAgujero.Feature, destinoAgujero,
                    $"ancla SOBRE un taladro (N-geom) — posición de «{filaAgujero.Feature}» → '{destinoAgujero}'")
                : actual);
        }
        return result;
    }
}
