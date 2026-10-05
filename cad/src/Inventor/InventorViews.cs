using Inventor;
using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Capa de utilidades COM de la Fase A (refactor 33ª tanda): el "cómo" atómico de leer y medir
/// una <see cref="DrawingView"/>. No decide nada — solo convierte la geometría COM de una vista
/// (rectángulo en hoja, centro, salida radial de un rayo) en tipos del dominio o en aritmética
/// pura, con las lecturas COM que pueden fallar blindadas. Absorbe las antiguas
/// <c>SheetBoxes.FromView/TryFromView</c> y <c>DetailViewGeometry</c> (extraídas en la 32ª tanda),
/// que se repartían la misma responsabilidad "geometría de vista" entre dos clases.
///
/// La Y de Inventor crece hacia arriba y <c>Top</c> es el máximo, por eso el rectángulo de una
/// vista es <c>(Left, Left+Width, Top-Height, Top)</c> — el mismo cálculo estaba repetido a mano
/// en recolocación de detalles, radiales, densidad y búsqueda de huecos.
/// </summary>
internal static class InventorViews
{
    /// <summary>Caja del rectángulo de una vista (izquierda/derecha/abajo/arriba).</summary>
    public static LayoutBox Box(DrawingView view) =>
        new(view.Left, view.Left + view.Width, view.Top - view.Height, view.Top);

    /// <summary>Caja de una vista con la lectura COM blindada; null si no se puede leer.</summary>
    public static LayoutBox? TryBox(DrawingView view)
    {
        try { return Box(view); }
        catch { return null; }
    }

    /// <summary>Nombre de la vista con la lectura COM blindada; "" si no se puede leer.</summary>
    public static string Name(DrawingView view)
    {
        try { return view.Name ?? ""; } catch { return ""; }
    }

    /// <summary>Centro en hoja de la caja de una vista; null si no se puede leer.</summary>
    public static (double X, double Y)? TryCenter(DrawingView view)
    {
        try { return (view.Left + view.Width / 2.0, view.Top - view.Height / 2.0); } catch { return null; }
    }

    /// <summary>Dirección unitaria; (0,0) si el vector es degenerado.</summary>
    public static (double X, double Y) NormalizeDir(double dx, double dy)
    {
        var len = Math.Sqrt(dx * dx + dy * dy);
        return len < 1e-9 ? (0.0, 0.0) : (dx / len, dy / len);
    }

    /// <summary>
    /// Distancia a recorrer sobre el rayo (px,py)+(dx,dy)·t para que el texto nazca fuera del
    /// rectángulo de la vista con holgura. Devuelve el offset cercano cuando el punto ya está
    /// fuera de la vista, cuando la vista no se puede leer, o cuando el rayo cruzaría el borde
    /// útil de la hoja antes de salir de la vista. Regla de salida de rayos COMPARTIDA por el
    /// generador de detalles y el migrador de cotas (32ª tanda) para que no diverjan.
    /// </summary>
    public static double RadialExitDistance(
        double px, double py, double dx, double dy, DrawingView view, Box2d? sheetBorder, double nearOffsetCm)
    {
        double viewMinX, viewMaxX, viewMinY, viewMaxY;
        try
        {
            viewMinX = view.Left;
            viewMaxX = view.Left + view.Width;
            viewMinY = view.Top - view.Height;
            viewMaxY = view.Top;
        }
        catch
        {
            return nearOffsetCm;
        }

        var insideView = px >= viewMinX && px <= viewMaxX && py >= viewMinY && py <= viewMaxY;
        if (!insideView)
            return nearOffsetCm;

        // Salida del rectángulo de la vista por el método de losas: primer t en que el rayo
        // abandona ambos intervalos.
        static double ExitT(double p, double d, double min, double max) =>
            d > 1e-9 ? (max - p) / d : d < -1e-9 ? (min - p) / d : double.PositiveInfinity;

        var exitView = Math.Min(ExitT(px, dx, viewMinX, viewMaxX), ExitT(py, dy, viewMinY, viewMaxY));
        if (double.IsInfinity(exitView))
            return nearOffsetCm;

        var reach = exitView + nearOffsetCm;

        if (sheetBorder != null)
        {
            var exitSheet = Math.Min(
                ExitT(px, dx, sheetBorder.MinPoint.X + DrawingLayoutHelpers.OuterMarginCm,
                              sheetBorder.MaxPoint.X - DrawingLayoutHelpers.OuterMarginCm),
                ExitT(py, dy, sheetBorder.MinPoint.Y + DrawingLayoutHelpers.OuterMarginCm,
                              sheetBorder.MaxPoint.Y - DrawingLayoutHelpers.OuterMarginCm));

            // El texto necesita hueco a ambos lados del punto de origen: si salir de la vista
            // deja el punto a menos de ~2 cm del borde útil, no hay sitio real fuera — mejor
            // el punto cercano (warning de vista) que fuera de hoja (error).
            if (reach > exitSheet - 2.0)
                return nearOffsetCm;
        }

        return reach;
    }
}
