using InventorDrawingAutomation.Core.Interfaces;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

public class ComponentClassifier : IComponentClassifier
{
    public ComponentType Classify(InventorComponentInfo component)
    {
        var name = component.FileName.ToLowerInvariant();
        var path = component.FullPath.ToLowerInvariant();

        if (path.Contains("commercial") || path.Contains("comercial"))
            return ComponentType.Commercial;

        if (name.Contains("tornillo") || name.Contains("tuerca") || name.Contains("washer") || name.Contains("bolt"))
            return ComponentType.StandardPart;

        if (component.IsWeldment)
            return ComponentType.Weldment;

        if (component.IsAssembly)
            return ComponentType.Assembly;

        if (component.IsSheetMetal)
            return ComponentType.SheetMetal;

        if (name.Contains("eje") || name.Contains("shaft"))
            return ComponentType.Shaft;

        if (name.Contains("perfil") || name.Contains("profile"))
            return ComponentType.Profile;

        return ComponentType.MachinedPart;
    }
}