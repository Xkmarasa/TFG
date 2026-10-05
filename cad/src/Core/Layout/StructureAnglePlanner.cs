namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Decisiones PURAS de las cotas ANGULARES de montaje de una estructura (extraído de
/// <c>StructureDrawingBuilder</c> en la 37ª tanda): qué inclinación real de una pieza merece cota
/// y dónde colocar su texto. No conoce Inventor — recibe componentes de la rotación de la
/// ocurrencia y coordenadas de papel; el ejecutor aporta la geometría COM (recorrer ocurrencias,
/// buscar la arista inclinada, crear la cota). Así el criterio queda testeado sin Inventor.
/// </summary>
public static class StructureAnglePlanner
{
    /// <summary>Menos de esto respecto a 0°/90° se considera ortogonal (sin cota de ángulo).</summary>
    public const double OrthogonalToleranceDeg = 1.0;

    /// <summary>Dos ángulos a menos de esto son el mismo (dedup por plano).</summary>
    public const double DedupToleranceDeg = 0.1;

    /// <summary>El texto no puede quedar pegado al vértice (taparía la esquina) — radio mínimo (cm).</summary>
    public const double MinAngularTextRadiusCm = 1.5;

    /// <summary>Un segmento recto en papel: extremos y punto medio (cm de hoja).</summary>
    public readonly record struct Segment(
        double Sx, double Sy, double Ex, double Ey, double MidX, double MidY);

    /// <summary>
    /// Proyección de un eje local de pieza (componentes <paramref name="a"/>,<paramref name="b"/>
    /// sobre un plano principal) plegada a [0°,90°], o null si el eje apenas vive en el plano o su
    /// inclinación es ortogonal (no aporta cota). La deduplicación a 0,1° la aplica el ejecutor
    /// sobre la lista del plano (ver <see cref="DedupToleranceDeg"/>).
    /// </summary>
    public static double? TryPlaneAngle(double a, double b, double orthogonalToleranceDeg)
    {
        if (Math.Sqrt(a * a + b * b) < 0.5) return null; // el eje apenas vive en este plano

        var deg = Math.Atan2(Math.Abs(b), Math.Abs(a)) * 180.0 / Math.PI; // [0°,90°]
        if (deg < orthogonalToleranceDeg || deg > 90.0 - orthogonalToleranceDeg) return null;

        return deg;
    }

    /// <summary>
    /// Punto de texto de una cota angular a partir del VÉRTICE real del ángulo (intersección de
    /// las rectas de ambas aristas) y su bisectriz: el texto queda sobre el rayo que sale del
    /// vértice por el sector donde viven las dos aristas, a un radio proporcional a su tamaño.
    /// Si las rectas son (casi) paralelas no hay vértice y se cae al punto medio entre ambas.
    /// </summary>
    public static (double X, double Y, string Info) ComputeAngularTextPoint(in Segment slanted, in Segment reference)
    {
        var rx = slanted.Ex - slanted.Sx;
        var ry = slanted.Ey - slanted.Sy;
        var qx = reference.Ex - reference.Sx;
        var qy = reference.Ey - reference.Sy;

        var cross = rx * qy - ry * qx;
        if (Math.Abs(cross) < 1e-9)
        {
            return ((slanted.MidX + reference.MidX) / 2.0,
                    (slanted.MidY + reference.MidY) / 2.0,
                    "aristas paralelas, sin vértice — texto en el punto medio");
        }

        var t  = ((reference.Sx - slanted.Sx) * qy - (reference.Sy - slanted.Sy) * qx) / cross;
        var vx = slanted.Sx + t * rx;
        var vy = slanted.Sy + t * ry;

        // Bisectriz del sector donde viven ambas aristas: hacia sus puntos medios, no hacia un
        // cuadrante arbitrario — el punto de texto es también lo que le dice a Inventor QUÉ
        // sector del ángulo se acota.
        var (ux, uy, du) = NormalizedDirection(slanted.MidX - vx, slanted.MidY - vy);
        var (wx, wy, dw) = NormalizedDirection(reference.MidX - vx, reference.MidY - vy);

        var (bx, by, bLen) = NormalizedDirection(ux + wx, uy + wy);
        if (bLen < 1e-6)
        {
            // Aristas opuestas respecto al vértice (~180°): cualquier perpendicular vale.
            (bx, by) = (-uy, ux);
        }

        // Radio proporcional al tamaño de las aristas (el arco cae dentro del tramo visible de
        // ambas), nunca pegado al vértice.
        var radius = Math.Max(MinAngularTextRadiusCm, Math.Min(du, dw) * 0.8);

        return (vx + bx * radius, vy + by * radius,
                $"vértice ({vx:F1}, {vy:F1}) cm, texto sobre su bisectriz a {radius:F1} cm");
    }

    private static (double X, double Y, double Len) NormalizedDirection(double dx, double dy)
    {
        var len = Math.Sqrt(dx * dx + dy * dy);
        return len < 1e-9 ? (0.0, 0.0, 0.0) : (dx / len, dy / len, len);
    }
}
