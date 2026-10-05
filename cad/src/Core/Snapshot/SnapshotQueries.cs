namespace InventorDrawingAutomation.Core.Snapshot;

/// <summary>
/// Consultas PURAS sobre un <see cref="SheetSnapshot"/> — el "qué" que antes se resolvía leyendo
/// COM (qué vista posee una cota, qué curvas tienen radio…) expresado en memoria y testeable sin
/// Inventor. La capa Inventor (SnapshotReader) llena el snapshot y delega aquí la lógica de
/// dominio; a medida que la Fase B avance, layout/QA/detección la reutilizarán.
/// </summary>
public static class SnapshotQueries
{
    /// <summary>
    /// Índice de la PRIMERA vista cuyo rectángulo contiene el punto (bordes incluidos); −1 si
    /// ninguna. Es el criterio de "vista propietaria" del texto de una cota — el mismo que usaban
    /// <c>RelocateInsideDiameterTexts</c> y <c>CollectRadialCandidates</c> a mano sobre COM.
    /// </summary>
    public static int OwnerViewIndex(IReadOnlyList<ViewInfo> views, Point2D point)
    {
        foreach (var view in views)
            if (point.X >= view.Bounds.MinX && point.X <= view.Bounds.MaxX &&
                point.Y >= view.Bounds.MinY && point.Y <= view.Bounds.MaxY)
                return view.Index;
        return -1;
    }
}
