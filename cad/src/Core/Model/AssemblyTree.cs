namespace InventorDrawingAutomation.Core.Models;

/// <summary>
/// Resultado de una única pasada recursiva sobre el árbol del ensamblaje
/// (<c>AssemblyReader.ReadAssemblyTree</c>): el listado plano de piezas únicas y, sin volver a
/// abrir ningún documento, la agrupación por estructura de primer nivel.
/// </summary>
public class AssemblyTree
{
    public required List<InventorComponentInfo> AllParts { get; init; }
    public required List<StructureInfo> Structures { get; init; }
}
