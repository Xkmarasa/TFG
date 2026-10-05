namespace InventorDrawingAutomation.Core.Models;

public class InventorComponentInfo
{
    public string FileName { get; set; } = "";
    public string FullPath { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string DocumentType { get; set; } = "";
    public string PartNumber { get; set; } = "";
    public string Description { get; set; } = "";
    public string Material { get; set; } = "";
    public int Quantity { get; set; }
    public double LengthMm { get; set; }
    public double WidthMm { get; set; }
    public double HeightMm { get; set; }
    public double MassKg { get; set; }
    public bool IsAssembly { get; set; }
    public bool IsPart { get; set; }
    public bool IsWeldment { get; set; }
    public bool IsSheetMetal { get; set; }
    public double ThicknessMm { get; set; }
    public ComponentType Type { get; set; }
    public bool GenerateDrawing { get; set; } = true;

    // Número de referencia correlativo asignado por PartNumberer para los globos del plano
    // de conjunto y para nombrar el fichero del plano individual de cada pieza.
    public int ReferenceNumber { get; set; }

    // Posición del bounding box en coordenadas de mundo del ensamblaje (cm, unidades internas de Inventor).
    // Necesarias para traducir posiciones semánticas a posiciones en papel en DrawingCreator.
    public double MinXCm { get; set; }
    public double MaxXCm { get; set; }
    public double MinYCm { get; set; }
    public double MaxYCm { get; set; }
    public double MinZCm { get; set; }
    public double MaxZCm { get; set; }
}