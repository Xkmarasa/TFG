namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Decisión PURA de las cotas RADIALES añadidas (Fase C.4 del PLAN_REFACTOR, 34ª tanda) —
/// extraída de PartDrawingBuilder.CollectRadialCandidates: (a) si un círculo se acota como
/// DIÁMETRO (agujero) o como RADIO (gran curvatura: rodado/canto de disco), y (b) a qué vista va
/// cada radio nuevo — la MENOS cargada de las que lo muestran, con desempate estable por el
/// orden de inserción (prioridad de vista). El escaneo de curvas y la creación de la cota (que
/// necesitan el objeto COM vivo) quedan en el ejecutor.
/// </summary>
public static class RadialCandidatePlanner
{
    // Un círculo completo es "gran curvatura" (rodado/canto de disco → se acota como RADIO, no
    // como ⌀ de agujero) si su diámetro supera esta fracción de la vista Y su radio el mínimo.
    public const double LargeCurvatureViewFraction = 0.5;  // 2·radio > 0,5·extensión de la vista
    public const double LargeCurvatureMinRadiusCm  = 10.0; // y radio > 100 mm (evita convertir agujeros)

    /// <summary>Círculo completo pequeño (agujero) → ⌀; gran curvatura o arco → RADIO.</summary>
    public static bool UseDiameter(bool isFullCircle, double radiusCm, double viewExtentCm)
    {
        var isLargeCurvature = viewExtentCm > 0
            && 2.0 * radiusCm > LargeCurvatureViewFraction * viewExtentCm
            && radiusCm > LargeCurvatureMinRadiusCm;
        return isFullCircle && !isLargeCurvature;
    }

    /// <summary>Índice de la opción con MENOS carga (desempate estable: la primera — las
    /// opciones llegan en orden de prioridad de vista). −1 si no hay opciones.</summary>
    public static int PickLeastLoadedOption(IReadOnlyList<int> optionLoads)
    {
        if (optionLoads.Count == 0) return -1;

        var best = 0;
        for (var i = 1; i < optionLoads.Count; i++)
            if (optionLoads[i] < optionLoads[best])
                best = i;
        return best;
    }
}
