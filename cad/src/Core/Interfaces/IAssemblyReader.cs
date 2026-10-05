using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Interfaces;

public interface IAssemblyReader
{
    List<InventorComponentInfo> ReadAssembly(string assemblyPath);

    /// <summary>
    /// Lee el árbol completo en una única pasada: el listado plano de piezas únicas y, sin
    /// volver a abrir ningún documento, la agrupación por estructura de primer nivel.
    /// </summary>
    AssemblyTree ReadAssemblyTree(string assemblyPath);

    InventorComponentInfo ReadOverallInfo(string assemblyPath);
}