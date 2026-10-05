using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.VirtualDrafter;

/// <summary>Decisión documental aprendida (PLAN_ACCION Fase 8 / EVOLUCION_IDES_REMANENTE §5): qué
/// compone el plano según el criterio del delineante para su familia. Cada campo null = «el
/// conocimiento no manda» → la generación mantiene su decisión por perfil (Principio 1).</summary>
public sealed record DocumentDecision(
    bool? IncludeIsometric,
    int? RecommendedViewCount,
    IReadOnlyList<string> Notes,
    // 90ª (cambio 3): sección desde la política `uso-seccion` — señal REAL desde C2/E7.
    // null = el conocimiento no manda (default posicional: JSON/construcciones previas intactas).
    bool? IncludeSection = null,
    // 93ª-sexies — LA RECETA ES UNA COMPOSICIÓN, NO UN RECUENTO. Medido en la A/B de V-recetas:
    // prescribir «3 vistas» sin decir CUÁLES hizo que el motor rellenara con una ortogonal de
    // más donde el delineante pone una SECCIÓN (Soportación: documento 73→62). El nº de
    // ortogonales y de secciones viajan ahora por separado; null = la receta no lo sostiene.
    int? RecommendedOrthoCount = null,
    int? RecommendedSectionCount = null)
{
    public string Summary() =>
        Notes.Count == 0
            ? "sin decisión documental aprendida"
            : "delineante: " + string.Join("; ", Notes);
}

/// <summary>
/// DOCUMENT STRATEGY ENGINE v1 (PLAN_ACCION Fase 8 / PENDIENTES E2): decide la ESTRATEGIA DOCUMENTAL
/// de un componente —si lleva isométrica y cuántas vistas— desde las políticas de DOCUMENTO minadas
/// del delineante (`uso-isometrica`, `numero-vistas` por familia). Puro y determinista.
///
/// Desde C2/E7 (90ª) la detección de iso/secciones es REAL (cámara + ViewType COM) — las políticas
/// `uso-isometrica` y `uso-seccion` ya son señal fiable, no artefacto (la advertencia histórica
/// sobre la iso queda obsoleta). El consumo va tras
/// <see cref="PolicyConsumptionGate.EnableConsumption"/> (ON por defecto desde la 90ª, inocuo ×4;
/// REVERT false / `--sin-delineante`).
/// </summary>
public static class DocumentStrategyEngine
{
    /// <param name="stratum">MINEROS-ESTRATO (93ª-septies): el estrato del plano, si se conoce. Solo
    /// se usa con <see cref="PolicyConsumptionGate.EnableStratumPolicies"/> en true; con el flag OFF
    /// (default) la decisión es EXACTAMENTE la de antes, aunque se pase el estrato.</param>
    public static DocumentDecision Decide(
        PolicyRepository repo, string family, DecisionMining.CorpusStratum? stratum = null)
    {
        var context = $"Familia={family}";
        var notes = new List<string>();

        // Los contextos que se probarán, del MÁS ESPECÍFICO al más general. Con el flag OFF la lista
        // es solo la familia → mismas políticas que siempre, sin ninguna rama nueva en juego.
        var contextos = new List<string>();
        if (PolicyConsumptionGate.EnableStratumPolicies && stratum != null)
        {
            if (stratum.TipoPieza != null || stratum.Complejidad != null)
                contextos.Add($"Estrato={family}×{stratum.Nivel}×{stratum.TipoPieza ?? "*"}×{stratum.Complejidad ?? "*"}");
            contextos.Add($"Estrato={family}×{stratum.Nivel}");
        }
        contextos.Add(context);

        Policy? Politica(string condicion) => repo.ResolveMasEspecifica(PolicyDomain.Document, condicion, contextos);

        // 93ª-septies — EXPLICABILIDAD del ESTADO de la regla: una política `Provisional` (<80 % de
        // confianza o poco soporte) decide hoy igual que una `Active`, y eso no se veía en ninguna
        // parte. Aquí solo se DECLARA (nota/log, aditivo): «iso=sí (67 %, Provisional)» hace visible
        // que esa decisión se apoya en una regla débil. Dejar de consumir las Provisional sería un
        // cambio de comportamiento y necesita su A/B — está en el plan, no aquí.
        string Sello(Policy p) =>
            $"{p.Confidence:P0}, {p.State}" +
            (p.Context.StartsWith("Estrato=", StringComparison.Ordinal) ? $", {p.Context}" : "");

        bool? iso = null;
        if (Politica("uso-isometrica") is { } isoP)
        {
            iso = isoP.Decision.Contains("si", StringComparison.OrdinalIgnoreCase);
            notes.Add($"iso={(iso.Value ? "sí" : "no")} ({Sello(isoP)})");
        }

        int? views = null;
        if (Politica("numero-vistas") is { } vP)
        {
            // Value tipo "vistas=4" → extraer el número.
            var eq = vP.Decision.IndexOf('=');
            if (eq >= 0 && int.TryParse(vP.Decision[(eq + 1)..].Trim(), out var n) && n > 0)
            {
                views = n;
                notes.Add($"{n} vista(s) ({Sello(vP)})");
            }
        }

        bool? section = null;
        if (Politica("uso-seccion") is { } secP)
        {
            section = secP.Decision.Contains("si", StringComparison.OrdinalIgnoreCase);
            notes.Add($"sección={(section.Value ? "sí" : "no")} ({Sello(secP)})");
        }

        return new DocumentDecision(iso, views, notes, section);
    }

    /// <summary>La familia del proyecto a partir de la ruta del ensamblaje (la carpeta bajo
    /// <c>proyectos3d</c>, que es como se nombran las familias de las políticas). "" si no se
    /// puede deducir.</summary>
    public static string FamilyFromPath(string? assemblyPath)
    {
        if (string.IsNullOrEmpty(assemblyPath)) return "";
        var parts = assemblyPath.Replace('\\', '/').Split('/');
        for (var i = 0; i < parts.Length - 1; i++)
            if (parts[i].Equals("proyectos3d", StringComparison.OrdinalIgnoreCase))
                return parts[i + 1];
        return "";
    }
}
