using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Interfaces;

public interface IReportExporter
{
    void ExportComponentsToExcel(List<InventorComponentInfo> components, string outputPath);
}