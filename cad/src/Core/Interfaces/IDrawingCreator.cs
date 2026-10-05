using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Interfaces;

public interface IDrawingCreator
{
    /// <summary>
    /// Plano de conjunto del .iam: varias vistas isométricas sin cotas, con globos de
    /// referencia numérica por pieza y el listado de piezas. <see cref="DrawingJob.PartsList"/>
    /// debe estar informado (con <see cref="InventorComponentInfo.ReferenceNumber"/> ya asignado).
    /// </summary>
    void CreateAssemblyOverviewDrawing(DrawingJob job);

    /// <summary>
    /// Plano individual de una pieza (.ipt o subensamblaje): vistas estándar acotadas a partir
    /// de las Model Dimensions del propio modelo.
    /// </summary>
    void CreatePartDrawing(DrawingJob job);

    /// <summary>
    /// Plano de una estructura (subensamblaje de primer nivel): vistas estándar con cotas de
    /// posición entre sus piezas internas (no Model Dimensions — eso es <see cref="CreatePartDrawing"/>).
    /// </summary>
    void CreateStructureDimensionedDrawing(DrawingJob job);

    /// <summary>
    /// Plano de despiece de una estructura (subensamblaje formado por piezas): vistas isométricas
    /// sin cotas, con globos de referencia numérica apuntando a cada componente y el listado de
    /// esos componentes — el equivalente del plano de conjunto pero a nivel de subestructura.
    /// <see cref="DrawingJob.PartsList"/> son las piezas de la estructura, con su
    /// <see cref="InventorComponentInfo.ReferenceNumber"/> ya asignado (el mismo número que lleva
    /// el plano individual de cada pieza).
    /// </summary>
    void CreateStructureOverviewDrawing(DrawingJob job);
}
