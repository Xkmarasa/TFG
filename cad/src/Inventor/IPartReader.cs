using Inventor;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Inventor;

public interface IPartReader
{
    void EnrichPartInfo(InventorComponentInfo info, Document document);
}
