using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Interfaces;

/// <summary>
/// Registro, para una única ejecución, de qué pieza física ya generó plano. Si dos piezas
/// distintas (aunque procedan de ficheros .ipt distintos) tienen la misma firma —mismo tipo,
/// material y medidas, ver <see cref="InventorDrawingAutomation.Core.Rules.PartSignature"/>— la
/// segunda reutiliza los ficheros de salida de la primera en vez de volver a generar el plano en
/// Inventor.
/// </summary>
public interface IPartDrawingReuseTracker
{
    /// <summary>
    /// Si ya existe un plano generado para una pieza con la misma firma que
    /// <paramref name="component"/>, copia sus ficheros de salida a los de <paramref name="job"/>
    /// y devuelve true. Si no, no hace nada y devuelve false — el llamador debe generar el plano
    /// y luego llamar a <see cref="Register"/>.
    /// </summary>
    bool TryReuse(InventorComponentInfo component, DrawingJob job);

    /// <summary>
    /// Registra que <paramref name="job"/> ya generó el plano de <paramref name="component"/>,
    /// para que piezas futuras con la misma firma lo reutilicen.
    /// </summary>
    void Register(InventorComponentInfo component, DrawingJob job);
}
