namespace InventorDrawingAutomation.Core.Models;

public class DrawingJob
{
    public InventorComponentInfo Component { get; set; } = new();
    public string TemplatePath { get; set; } = "";
    public string OutputIdwPath { get; set; } = "";
    public string OutputPdfPath { get; set; } = "";
    public string OutputDwgPath { get; set; } = "";

    public string OutputIdwPath2 { get; set; } = "";
    public string OutputPdfPath2 { get; set; } = "";
    public string OutputDwgPath2 { get; set; } = "";

    /// <summary>
    /// Listado de piezas relacionadas con este job. En
    /// <see cref="Interfaces.IDrawingCreator.CreateAssemblyOverviewDrawing"/>/
    /// <see cref="Interfaces.IDrawingCreator.CreateStructureOverviewDrawing"/> es el listado
    /// COMPLETO del ensamblaje/estructura, para la tabla de piezas y los globos de referencia.
    /// En <see cref="Interfaces.IDrawingCreator.CreatePartDrawing"/> (pla_sematica.md v3 Fase 4,
    /// 64ª) son las HERMANAS de esta pieza (mismas estructura o piezas sueltas del mismo nivel —
    /// no el ensamblaje completo): señal real para <c>DocumentationSemanticEngine</c>, ya en
    /// memoria en el llamador, sin coste COM adicional. Null = sin lista disponible.
    /// </summary>
    public List<InventorComponentInfo>? PartsList { get; set; }
}