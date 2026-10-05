using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Intención de VISTAS del perfil (plan v4 Fase 2): qué vistas de la rejilla se generan de
/// verdad. El delineador no dibuja siempre las 5 estándar — el perfil restringe por nombre
/// (<see cref="ProfileViewsConfig.AllowedViewNames"/>; null = todas, comportamiento actual) y
/// la isométrica obedece a <see cref="ProfileViewsConfig.IncludeIsometric"/>.
/// </summary>
public static class ViewIntentPlanner
{
    public static List<PlannedViewCell> FilterAllowed(
        IReadOnlyList<PlannedViewCell> cells, ProfileViewsConfig views)
    {
        var result = new List<PlannedViewCell>(cells.Count);
        foreach (var cell in cells)
        {
            if (cell.IsIso && !views.IncludeIsometric) continue;
            if (views.AllowedViewNames != null && !views.AllowedViewNames.Contains(cell.Name)) continue;
            result.Add(cell);
        }
        // 93ª-sexies — RECETA v2 = COMPOSICIÓN. Antes de aplicar el tope TOTAL, se respeta el
        // reparto medido: si la receta dice cuántas ORTOGONALES lleva el plano, el recorte se
        // hace sobre las ortogonales (por su orden de importancia: Frontal primero) y NO a
        // costa de la isométrica, que en `principal-mas-iso` forma parte de la receta.
        // El caso que lo obliga: Tolvas×fabricación (iso 59 %, forma modal principal-mas-iso)
        // perdía la iso por un tope que debía recortar ortogonales.
        if (views.MaxOrthoCount is int maxOrtho && maxOrtho > 0)
        {
            var ortoVistos = 0;
            var conservadas = new List<PlannedViewCell>(result.Count);
            foreach (var cell in result)
            {
                if (cell.IsIso) { conservadas.Add(cell); continue; }
                if (++ortoVistos <= maxOrtho) conservadas.Add(cell);
            }
            result = conservadas;
        }

        // E2-parcial (89ª-decies): tope de vistas aprendido (numero-vistas). Prioridad honesta al
        // recortar: la ISO cae primero (es la prescindible del oficio), después las ÚLTIMAS del
        // planner (su orden ya es importancia: Frontal primero). null = sin tope.
        // 93ª-sexies: con composición prescrita (MaxOrthoCount) la iso YA NO cae primero — el
        // reparto de arriba manda y este tope solo actúa como red por si aún sobran vistas.
        var isoCaePrimero = views.MaxOrthoCount is not > 0;
        if (views.MaxViewCount is int max && max > 0 && result.Count > max)
            result = result
                .Select((c, i) => (c, i))
                .OrderBy(x => isoCaePrimero && x.c.IsIso ? 1 : 0).ThenBy(x => x.i)
                .Take(max)
                .OrderBy(x => x.i).Select(x => x.c)
                .ToList();
        return result;
    }
}

/// <summary>Una sección planificada: etiqueta (A, B…), vista de ORIGEN (la que corta), corte
/// horizontal o vertical por el centro de esa vista, y la CELDA donde se coloca el resultado.</summary>
public sealed record PlannedSection(
    string Label, string SourceViewName, bool HorizontalCut,
    double CenterX, double CenterY, double CellW, double CellH);

/// <summary>
/// Planner de SECCIONES (plan v4 Fase 2): decide cuándo hay sección, qué vista corta y dónde
/// se coloca — la parte de "intención" que Inventor no automatiza. Primera regla (el patrón
/// del PDF de referencia): la sección A-A corta la vista FRONTAL por su centro (corte
/// horizontal) y OCUPA LA CELDA DE LA TRASERA — en un conjunto la trasera es espejo de la
/// frontal y es la vista que un delineador sacrifica primero. Solo decide con lo que hay: sin
/// Frontal o sin Trasera en la rejilla filtrada, no hay sección. El ejecutor COM la crea y,
/// si Inventor falla, el plano sale sin sección (fallback inocuo).
/// </summary>
public static class SectionPlanner
{
    public static List<PlannedSection> Plan(
        IReadOnlyList<PlannedViewCell> cells, ProfileSectionConfig config)
    {
        var sections = new List<PlannedSection>();
        if (!config.EnableSections || config.MaxSections <= 0)
            return sections;

        PlannedViewCell? source = null, target = null;
        foreach (var cell in cells)
        {
            if (cell.Name == "Frontal") source = cell;
            if (cell.Name == "Trasera") target = cell;
        }
        if (source == null || target == null)
            return sections;

        sections.Add(new PlannedSection(
            "A", source.Name, HorizontalCut: true,
            target.CenterX, target.CenterY, target.CellW, target.CellH));
        return sections;
    }

    /// <summary>La celda de la Trasera queda ocupada por la sección: el ejecutor debe EXCLUIR
    /// esa vista de la rejilla cuando el plan de secciones la reutiliza.</summary>
    public static List<PlannedViewCell> RemoveViewsReplacedBySections(
        IReadOnlyList<PlannedViewCell> cells, IReadOnlyList<PlannedSection> sections)
    {
        if (sections.Count == 0) return cells.ToList();
        return cells.Where(c => c.Name != "Trasera").ToList();
    }
}
