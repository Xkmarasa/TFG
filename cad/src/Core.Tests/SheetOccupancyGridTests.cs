using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del mapa de ocupación (plan de evolución, punto nº4): encuentra las regiones más
/// libres de la hoja, dispersas y con el texto contenido, de forma determinista.
/// </summary>
internal static class SheetOccupancyGridTests
{
    public static void Run()
    {
        Encuentra_el_lado_libre();
        Puntos_dispersos_y_deterministas();
        Texto_grande_que_no_cabe();
        Zonas_nobles_prefieren_arriba_derecha();

        Console.WriteLine("Pruebas del mapa de ocupación (punto 4): OK");
    }

    // Huecos "de oficio" (delineante pro §2.5): a IGUAL ocupación, el desempate prefiere las
    // zonas donde un delineante coloca texto — arriba y a la derecha — en vez del orden de
    // barrido histórico (abajo-izquierda). La ocupación sigue mandando; el default no cambia.
    private static void Zonas_nobles_prefieren_arriba_derecha()
    {
        var sheet = new LayoutBox(0, 40, 0, 30); // vacía: todas las celdas empatan a ocupación 0
        var clasico = SheetOccupancyGrid.FindOpenPoints(sheet, Array.Empty<LayoutBox>(), 4, 1, 3, 1.5, 8);
        var noble   = SheetOccupancyGrid.FindOpenPoints(sheet, Array.Empty<LayoutBox>(), 4, 1, 3, 1.5, 8,
            preferNobleZones: true);

        if (clasico.Count != 1 || noble.Count != 1)
            throw new Exception("Ambos modos debían devolver un punto en una hoja vacía.");
        if (clasico[0].Y >= 15)
            throw new Exception($"El desempate clásico debía empezar por abajo (y={clasico[0].Y:F1}).");
        if (noble[0].Y <= 15 || noble[0].X <= 20)
            throw new Exception($"El desempate noble debía empezar arriba-derecha (x={noble[0].X:F1}, y={noble[0].Y:F1}).");
    }

    private static void Encuentra_el_lado_libre()
    {
        // Hoja 40×20. La mitad IZQUIERDA (x 0–20) está ocupada por una vista; la derecha, libre.
        var sheet = new LayoutBox(0, 40, 0, 20);
        var occupied = new[] { new LayoutBox(0, 20, 0, 20) };

        var points = SheetOccupancyGrid.FindOpenPoints(
            sheet, occupied, cellSizeCm: 4, maxPoints: 3, boxWidth: 3, boxHeight: 1.5, suppressionRadiusCm: 5);

        if (points.Count == 0) throw new Exception("Debía encontrar hueco en la mitad derecha.");
        foreach (var (x, y) in points)
            if (x < 20) throw new Exception($"Los puntos libres debían caer en la mitad derecha; salió x={x:F1}.");
    }

    private static void Puntos_dispersos_y_deterministas()
    {
        var sheet = new LayoutBox(0, 40, 0, 30);
        var occupied = Array.Empty<LayoutBox>();

        var a = SheetOccupancyGrid.FindOpenPoints(sheet, occupied, 4, 4, 3, 1.5, suppressionRadiusCm: 8);
        var b = SheetOccupancyGrid.FindOpenPoints(sheet, occupied, 4, 4, 3, 1.5, suppressionRadiusCm: 8);

        if (a.Count == 0) throw new Exception("Una hoja vacía debía ofrecer huecos.");
        if (a.Count > 4) throw new Exception("No debía superar maxPoints.");

        // Determinista: dos llamadas iguales dan los mismos puntos.
        if (a.Count != b.Count) throw new Exception("El mapa de ocupación no es determinista.");
        for (var i = 0; i < a.Count; i++)
            if (Math.Abs(a[i].X - b[i].X) > 1e-9 || Math.Abs(a[i].Y - b[i].Y) > 1e-9)
                throw new Exception("El mapa de ocupación no es determinista.");

        // Dispersión: cada par de puntos elegidos guarda al menos el radio de supresión.
        for (var i = 0; i < a.Count; i++)
            for (var j = i + 1; j < a.Count; j++)
            {
                var dx = a[i].X - a[j].X;
                var dy = a[i].Y - a[j].Y;
                if (Math.Sqrt(dx * dx + dy * dy) < 8 - 1e-6)
                    throw new Exception("Dos puntos libres quedaron más cerca que el radio de supresión.");
            }
    }

    private static void Texto_grande_que_no_cabe()
    {
        // Un texto más ancho que la hoja no cabe centrado en ninguna celda → sin puntos.
        var sheet = new LayoutBox(0, 10, 0, 10);
        var points = SheetOccupancyGrid.FindOpenPoints(
            sheet, Array.Empty<LayoutBox>(), cellSizeCm: 3, maxPoints: 3, boxWidth: 20, boxHeight: 1, suppressionRadiusCm: 2);

        if (points.Count != 0) throw new Exception("Un texto que no cabe no debía dar puntos libres.");
    }
}
