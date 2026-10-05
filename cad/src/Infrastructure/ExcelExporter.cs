using ClosedXML.Excel;
using InventorDrawingAutomation.Core.Interfaces;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Infrastructure;

public class ExcelExporter : IReportExporter
{
    private static readonly string[] Headers =
    {
        "Archivo", "Cantidad", "Material", "Largo (mm)", "Ancho (mm)", "Alto (mm)",
        "Tipo", "Generar plano", "Part Number", "Descripción", "Ruta"
    };

    public void ExportComponentsToExcel(List<InventorComponentInfo> components, string outputPath)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Piezas");

        for (var i = 0; i < Headers.Length; i++)
            sheet.Cell(1, i + 1).Value = Headers[i];

        sheet.Row(1).Style.Font.Bold = true;

        var row = 2;
        foreach (var component in components)
        {
            sheet.Cell(row, 1).Value = component.FileName;
            sheet.Cell(row, 2).Value = component.Quantity;
            sheet.Cell(row, 3).Value = component.Material;
            sheet.Cell(row, 4).Value = component.LengthMm;
            sheet.Cell(row, 5).Value = component.WidthMm;
            sheet.Cell(row, 6).Value = component.HeightMm;
            sheet.Cell(row, 7).Value = component.Type.ToString();
            sheet.Cell(row, 8).Value = component.GenerateDrawing ? "Sí" : "No";
            sheet.Cell(row, 9).Value = component.PartNumber;
            sheet.Cell(row, 10).Value = component.Description;
            sheet.Cell(row, 11).Value = component.FullPath;
            row++;
        }

        sheet.Columns().AdjustToContents();

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        workbook.SaveAs(outputPath);
    }
}
