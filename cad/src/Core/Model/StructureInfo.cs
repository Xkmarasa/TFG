namespace InventorDrawingAutomation.Core.Models;

/// <summary>
/// Subensamblaje de primer nivel del ensamblaje raíz. Identidad propia (no un
/// <see cref="InventorComponentInfo"/> reutilizado) para no confundir "referencia de
/// estructura" con "referencia de pieza" ni con "nombre de fichero".
/// </summary>
public class StructureInfo
{
    public required string Name { get; init; }
    public required string FullPath { get; init; }

    /// <summary>Número de globo en el plano de conjunto (1..N estructuras). Independiente de
    /// la numeración local de sus propias piezas.</summary>
    public int ReferenceNumber { get; set; }

    /// <summary>Datos de la estructura en sí (bbox, descripción...), tal como los lee AssemblyReader.</summary>
    public required InventorComponentInfo Info { get; init; }

    /// <summary>Piezas únicas recursivas contenidas en esta estructura (no incluye la propia
    /// estructura). Mismas instancias que en <see cref="AssemblyTree.AllParts"/> — clasificarlas
    /// una vez ahí ya se refleja aquí.</summary>
    public required List<InventorComponentInfo> Parts { get; init; }

    /// <summary>Subensamblajes .iam anidados DENTRO de esta estructura (recursivo): cada uno
    /// genera también su propio plano de montaje (Acotado + Despiece), cumpliendo la regla de la
    /// jerarquía ("un IAM genera plano de ensamblaje y continúa; cada nodo documenta a sus hijos
    /// directos") — antes un .iam anidado se aplanaba en <see cref="Parts"/> y las medidas de
    /// montaje entre SUS piezas internas no existían en ningún plano. Un mismo fichero de
    /// subensamblaje solo aparece una vez en todo el árbol (reutilización). Sus piezas siguen
    /// contenidas también en <see cref="Parts"/> de la estructura de primer nivel, que es quien
    /// genera los planos de pieza.</summary>
    public List<StructureInfo> SubStructures { get; init; } = new();

    /// <summary>Es una "estructura" real (no una tornillería/kit puramente comercial) si al
    /// menos una de sus piezas recursivas requiere plano propio.</summary>
    public bool IsRecognizedStructure => Parts.Any(p => p.GenerateDrawing);
}
