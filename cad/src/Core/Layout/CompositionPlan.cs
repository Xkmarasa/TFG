namespace InventorDrawingAutomation.Core.Layout;

/// <summary>El PROPÓSITO de una vista (17ª entrega): «esta vista existe porque necesito
/// representar X» — el paso de pensar «Top, Front, Right…» a pensar como un delineante. El
/// vocabulario sugerido vive en <see cref="CompositionPurposes"/>; los nombres exactos importan
/// menos que el contrato: toda vista puede DECIR para qué está.</summary>
public sealed record ViewPurpose(string View, string Purpose);

/// <summary>Vocabulario sugerido de propósitos (17ª entrega — libre, no cerrado: si una vista
/// necesita un porqué que no está aquí, se escribe; lo prohibido es no tener porqué).</summary>
public static class CompositionPurposes
{
    public const string DefineForm          = "define_form";
    public const string DefineThickness     = "define_thickness";
    public const string DefineHoles         = "define_holes";
    public const string DefineLocalGeometry = "define_local_geometry";
    public const string VisualReference     = "visual_reference";
}

/// <summary>
/// 🧭 100.5.1 (16ª entrega del usuario): el PLAN DE COMPOSICIÓN — la composición decidida,
/// representada EXPLÍCITAMENTE antes de que empiece el layout. La distinción que lo define:
/// ViewPlan decide QUÉ vistas deben existir; CompositionPlan decide CÓMO se compone
/// conceptualmente ese conjunto (dominante · subordinadas · detalles · suprimidas); dónde va
/// cada una físicamente sigue siendo del SheetPlan/Layout — aquí NO hay coordenadas a propósito.
///
/// **Estado: MODELO, no motor** (orden de la 16ª entrega): «CompositionPlan será el CANDIDATO a
/// frontera de autoridad de composición» — la autoridad única es una afirmación que los datos
/// aún no soportan (100.4: chapa casi limpia · estructura con autoridad repartida por terreno ·
/// pieza con el árbitro 100.3 positivo). Ningún generador lo consume todavía.
///
/// La regla de la frontera (el porqué del tipo): una COMPLEMENTACIÓN (añadir un Preferred) está
/// permitida y se registra; una MUTACIÓN de un Required produce `AuthorityConflict=true` o una
/// resolución explícita en la traza — **nunca desaparece en silencio**. Es la distinción
/// complementación≠mutación congelada en la 100.2, ahora como contrato de tipo.
///
/// Inmutable a propósito (record + With* que devuelven copia): el paso 100.5.4 —«comprobar que
/// la composición no puede ser mutada posteriormente»— empieza por un modelo que no ofrece
/// mutación in situ; toda alteración deja huella en `AuthorityTrace` con su módulo.
/// </summary>
public sealed record CompositionPlan(
    IReadOnlyList<ViewRequirement> Views,
    string? PrimaryView,
    IReadOnlyList<string> SecondaryViews,
    IReadOnlyList<string> AuxiliaryViews,
    IReadOnlyList<string> DetailViews,
    IReadOnlyList<string> SuppressedViews,
    IReadOnlyList<ViewPurpose> Purposes,
    IReadOnlyList<string> Constraints,
    IReadOnlyList<string> Reasons,
    IReadOnlyList<string> AuthorityTrace,
    bool AuthorityConflict)
{
    /// <summary>Plan vacío: sin señales no se afirma nada (disciplina D7).</summary>
    public static CompositionPlan Empty { get; } = new(
        Array.Empty<ViewRequirement>(), null,
        Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(),
        Array.Empty<string>(), Array.Empty<ViewPurpose>(), Array.Empty<string>(),
        Array.Empty<string>(), Array.Empty<string>(), false);

    /// <summary>
    /// 100.5.2: la alimentación desde el árbitro — las necesidades DECLARADAS
    /// (<see cref="ViewPlanner.Plan"/>) más la DECISIÓN explicable
    /// (<see cref="ViewPlanner.Resolve"/>) producen el plan. La resolución del árbitro es
    /// resolución EXPLÍCITA: aunque haya habido conflicto Required-vs-Preferred, aquí llega
    /// resuelto con motivo ⇒ `AuthorityConflict=false`; un Required insatisfacible se DECLARA en
    /// la traza (no es conflicto de autoridad: es una limitación geométrica dicha en voz alta).
    /// `PrimaryView` queda null a propósito: la dominancia (el dato de P100 — la vista redonda
    /// manda y las laterales se subordinan) es una decisión que este modelo puede EXPRESAR
    /// (<see cref="WithPrimary"/>) pero que hoy nadie toma; inventarla aquí sería un decisor más.
    /// </summary>
    public static CompositionPlan FromResolution(
        IReadOnlyList<ViewRequirement> views, ViewPlanner.ViewResolution resolution)
    {
        var trace = new List<string> { $"ViewPlanner.Resolve: {resolution.Summary()}" };
        if (!resolution.RequiredPreserved)
            trace.Add("REQUIRED_UNSATISFIABLE declarado (limitación geométrica, no conflicto de autoridad)");

        return new CompositionPlan(
            views,
            PrimaryView: null,
            SecondaryViews: resolution.Decision.ToList(),
            AuxiliaryViews: Array.Empty<string>(),
            DetailViews: Array.Empty<string>(),
            SuppressedViews: Array.Empty<string>(),
            Purposes: Array.Empty<ViewPurpose>(),
            Constraints: Array.Empty<string>(),
            Reasons: resolution.Reasons.ToList(),
            AuthorityTrace: trace,
            AuthorityConflict: false);
    }

    /// <summary>
    /// El PROPÓSITO de una vista compuesta (17ª entrega): declara PARA QUÉ existe
    /// («define_form» · «define_holes» · «visual_reference»…). Solo se declara sobre vistas que
    /// el plan compone (primaria, secundarias, auxiliares o detalles): un propósito sobre una
    /// vista inexistente sería un dogma, y se registra como tal sin añadirse.
    /// </summary>
    public CompositionPlan WithPurpose(string view, string purpose)
    {
        var compuesta =
            string.Equals(PrimaryView, view, StringComparison.OrdinalIgnoreCase) ||
            SecondaryViews.Contains(view, StringComparer.OrdinalIgnoreCase) ||
            AuxiliaryViews.Contains(view, StringComparer.OrdinalIgnoreCase) ||
            DetailViews.Contains(view, StringComparer.OrdinalIgnoreCase);
        if (!compuesta)
            return this with
            {
                AuthorityTrace = Append(AuthorityTrace,
                    $"⚠️ Purpose '{purpose}' sobre vista NO compuesta '{view}' — se declara, no se añade"),
            };

        return this with
        {
            Purposes = Append(Purposes, new ViewPurpose(view, purpose)),
            AuthorityTrace = Append(AuthorityTrace, $"Purpose: {view}={purpose}"),
        };
    }

    /// <summary>La vista DOMINANTE, con motivo — la lección de P100 (revisión humana): «la vista
    /// circular debería ser la dominante y las laterales subordinadas» es una decisión de
    /// COMPOSICIÓN, no de coordenadas. La promovida sale de las secundarias; promover una vista
    /// que el plan no compone se declara como conflicto (no se inventa).</summary>
    public CompositionPlan WithPrimary(string orientation, string reason)
    {
        var compuesta = SecondaryViews.Contains(orientation, StringComparer.OrdinalIgnoreCase);
        if (!compuesta)
            return this with
            {
                AuthorityConflict = true,
                AuthorityTrace = Append(AuthorityTrace,
                    $"⚠️ Primary '{orientation}' NO está en la composición — se declara, no se inventa ({reason})"),
            };

        return this with
        {
            PrimaryView = orientation,
            SecondaryViews = SecondaryViews
                .Where(v => !string.Equals(v, orientation, StringComparison.OrdinalIgnoreCase))
                .ToList(),
            Reasons = Append(Reasons, $"{orientation}=PRIMARY({reason})"),
            AuthorityTrace = Append(AuthorityTrace, $"Primary: {orientation} ({reason})"),
        };
    }

    /// <summary>Vista auxiliar (ayuda de lectura, no acotable) — la isométrica de P100.</summary>
    public CompositionPlan WithAuxiliary(string name, string reason) => this with
    {
        AuxiliaryViews = Append(AuxiliaryViews, name),
        Reasons = Append(Reasons, $"{name}=AUXILIARY({reason})"),
        AuthorityTrace = Append(AuthorityTrace, $"Auxiliary: {name} ({reason})"),
    };

    /// <summary>Vista de detalle planificada (el QUÉ merece detalle; el dónde es del SheetPlan).</summary>
    public CompositionPlan WithDetail(string name, string reason) => this with
    {
        DetailViews = Append(DetailViews, name),
        Reasons = Append(Reasons, $"{name}=DETAIL({reason})"),
        AuthorityTrace = Append(AuthorityTrace, $"Detail: {name} ({reason})"),
    };

    /// <summary>Restricción declarada de la composición (p. ej. «suelo ≥3 ortogonales»).</summary>
    public CompositionPlan WithConstraint(string constraint) => this with
    {
        Constraints = Append(Constraints, constraint),
        AuthorityTrace = Append(AuthorityTrace, $"Constraint: {constraint}"),
    };

    /// <summary>
    /// COMPLEMENTACIÓN — un módulo AÑADE una vista que ninguna decisión previa tomó (la Receta
    /// añade un Preferred). Permitida por contrato; queda registrada con su módulo y motivo.
    /// </summary>
    public CompositionPlan WithAdded(string module, string orientation, ViewRequirementLevel level, string reason)
    {
        if (SecondaryViews.Contains(orientation, StringComparer.OrdinalIgnoreCase))
            return this with
            {
                AuthorityTrace = Append(AuthorityTrace,
                    $"{module} +{orientation} SIN EFECTO (ya compuesta)"),
            };

        return this with
        {
            Views = Append(Views, new ViewRequirement(orientation, level, reason)),
            SecondaryViews = Append(SecondaryViews, orientation),
            Reasons = Append(Reasons, $"{orientation}={level}({module}: {reason})"),
            AuthorityTrace = Append(AuthorityTrace, $"{module} +{orientation} (complementación: {reason})"),
        };
    }

    /// <summary>
    /// SUPRESIÓN — un módulo QUITA una vista compuesta. La regla de la frontera: si la vista está
    /// declarada Required, la supresión se REPRESENTA (el modelo dice la verdad) pero produce
    /// `AuthorityConflict=true` y la contradicción queda en la traza — **jamás desaparece en
    /// silencio**. Es exactamente el caso C de la 100.2 (`Receta −Superior` contra `Required:Top`)
    /// convertido en contrato: lo que allí hubo que descubrir con corridas, aquí lo declara el tipo.
    /// </summary>
    public CompositionPlan WithSuppressed(string module, string orientation, string reason)
    {
        if (!SecondaryViews.Contains(orientation, StringComparer.OrdinalIgnoreCase) &&
            !string.Equals(PrimaryView, orientation, StringComparison.OrdinalIgnoreCase))
            return this with
            {
                AuthorityTrace = Append(AuthorityTrace,
                    $"{module} −{orientation} SIN EFECTO (no estaba compuesta)"),
            };

        var eraRequired = Views.Any(v =>
            v.Level == ViewRequirementLevel.Required &&
            string.Equals(v.Orientation, orientation, StringComparison.OrdinalIgnoreCase));

        return this with
        {
            PrimaryView = string.Equals(PrimaryView, orientation, StringComparison.OrdinalIgnoreCase)
                ? null : PrimaryView,
            SecondaryViews = SecondaryViews
                .Where(v => !string.Equals(v, orientation, StringComparison.OrdinalIgnoreCase))
                .ToList(),
            SuppressedViews = Append(SuppressedViews, orientation),
            Reasons = Append(Reasons, $"{orientation}=SUPPRESSED({module}: {reason})"),
            AuthorityConflict = AuthorityConflict || eraRequired,
            AuthorityTrace = Append(AuthorityTrace, eraRequired
                ? $"⚠️ {module} −{orientation} CONTRADICE un Required declarado (mutación, no complementación): {reason}"
                : $"{module} −{orientation} ({reason})"),
        };
    }

    /// <summary>Una línea legible para el log `[CompositionPlan]` — mismo estilo que la traza
    /// `[Composicion]` para que las dos se lean juntas.</summary>
    public string Summary() =>
        $"primary={PrimaryView ?? "(sin decidir)"} · " +
        $"secondary={(SecondaryViews.Count > 0 ? string.Join("+", SecondaryViews) : "—")} · " +
        $"aux={(AuxiliaryViews.Count > 0 ? string.Join("+", AuxiliaryViews) : "—")} · " +
        $"details={DetailViews.Count} · suppressed={SuppressedViews.Count} · " +
        (Purposes.Count > 0
            ? $"purposes=[{string.Join(" · ", Purposes.Select(p => $"{p.View}={p.Purpose}"))}] · "
            : "") +
        $"authority_conflict={(AuthorityConflict ? "YES" : "no")}";

    private static IReadOnlyList<T> Append<T>(IReadOnlyList<T> list, T item)
    {
        var copy = new List<T>(list) { item };
        return copy;
    }
}
