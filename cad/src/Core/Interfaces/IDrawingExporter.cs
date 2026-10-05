using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Interfaces;

public interface IDrawingExporter
{
    void ExportToPdf(DrawingJob job);
    void ExportToDwg(DrawingJob job);
}
