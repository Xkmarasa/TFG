using Inventor;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Inventor;

public class PartReader : IPartReader
{
    public void EnrichPartInfo(InventorComponentInfo info, Document document)
    {
        if (document is not PartDocument partDocument)
            return;

        try
        {
            info.MassKg = Math.Round(partDocument.ComponentDefinition.MassProperties.Mass, 3);
        }
        catch
        {
            info.MassKg = 0;
        }

        try
        {
            if (partDocument.ComponentDefinition is SheetMetalComponentDefinition sheetMetalDefinition)
            {
                info.IsSheetMetal = true;
                info.ThicknessMm = Math.Round((double)sheetMetalDefinition.Thickness.Value * 10, 2);
            }
            else
            {
                info.IsSheetMetal = false;
            }
        }
        catch
        {
            info.IsSheetMetal = false;
        }
    }
}
