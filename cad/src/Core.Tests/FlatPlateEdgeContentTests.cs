using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;
using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del experimento del CANTO CON CONTENIDO (31ª). La placa de referencia es una Boca:
/// cara grande normal a Z, cantos X e Y.
/// </summary>
internal static class FlatPlateEdgeContentTests
{
    private static Face3D Cara(double area, Vec3 normal) =>
        new(FaceKind.Planar, Vec3.Zero, normal, area);

    private static HoleFeature Taladro(Vec3 eje) =>
        new(DiameterCm: 1, DepthCm: 0.5, HoleKind.Through, Vec3.Zero, eje);

    public static void Run()
    {
        // Placa tumbada: la cara grande mira a Z (área muy superior a los cantos).
        var placa = Body3D.FromFaces(
            Cara(500, new Vec3(0, 0, 1)),      // cara
            Cara(500, new Vec3(0, 0, -1)),     // cara opuesta
            Cara(10, new Vec3(1, 0, 0)),       // canto X
            Cara(20, new Vec3(0, 1, 0)));      // canto Y

        // 1) Taladros SOLO de cara (lo normal en una placa): no distinguen ningún canto.
        var soloCara = FlatPlateEdgeContent.Read(placa, new[]
        {
            Taladro(new Vec3(0, 0, 1)), Taladro(new Vec3(0, 0, -1)),
        });
        if (soloCara.FaceAxis != "Z") throw new Exception("La cara grande marca el eje Z.");
        if (soloCara.FaceHoles != 2) throw new Exception("Los dos taladros son de CARA.");
        if (soloCara.Discriminates) throw new Exception("Sin taladros de canto no se distingue nada.");
        if (soloCara.ContentEdgeAxis != null) throw new Exception("No hay canto con contenido.");

        // 2) ⭐ EL CASO QUE BUSCA EL EXPERIMENTO: un taladro con el eje EN EL PLANO de la placa
        //    es un taladro DE CANTO, y si solo lo tiene un canto, ese canto queda señalado.
        var conCanto = FlatPlateEdgeContent.Read(placa, new[]
        {
            Taladro(new Vec3(0, 0, 1)),        // de cara
            Taladro(new Vec3(0, 1, 0)),        // de canto Y
        });
        if (!conCanto.Discriminates) throw new Exception("Un solo canto con taladros SÍ discrimina.");
        if (conCanto.ContentEdgeAxis != "Y") throw new Exception("El canto con contenido es el Y.");
        if (conCanto.FaceHoles != 1) throw new Exception("El de cara sigue contándose aparte.");

        // 3) Si los DOS cantos tienen contenido, tampoco elige — y lo dice.
        var ambos = FlatPlateEdgeContent.Read(placa, new[]
        {
            Taladro(new Vec3(1, 0, 0)), Taladro(new Vec3(0, 1, 0)),
        });
        if (ambos.Discriminates) throw new Exception("Con los dos cantos poblados NO se discrimina.");
        if (!FlatPlateEdgeContent.Describe(ambos).Contains("los dos cantos"))
            throw new Exception("La traza declara por qué no discrimina.");

        // 4) Un eje OBLICUO no se fuerza a ningún canto: se declara aparte (D7).
        var oblicuo = FlatPlateEdgeContent.Read(placa, new[] { Taladro(new Vec3(1, 1, 0)) });
        if (oblicuo.Unclassified != 1) throw new Exception("El oblicuo se declara, no se reparte.");
        if (oblicuo.EdgeHolesByAxis.Values.Sum() != 0) throw new Exception("El oblicuo no cuenta como canto.");

        // 5) El signo del eje no importa: -Y es el mismo CANTO que +Y.
        var negativo = FlatPlateEdgeContent.Read(placa, new[] { Taladro(new Vec3(0, -1, 0)) });
        if (negativo.ContentEdgeAxis != "Y") throw new Exception("El canto no depende del signo.");

        // 6) Sin cuerpo, o sin cara alineada, no se afirma nada.
        if (FlatPlateEdgeContent.Read(null, Array.Empty<HoleFeature>()).FaceAxis != null)
            throw new Exception("Sin cuerpo no hay lectura.");
        var oblicua = Body3D.FromFaces(Cara(500, new Vec3(1, 1, 1)));
        if (FlatPlateEdgeContent.Read(oblicua, Array.Empty<HoleFeature>()).FaceAxis != null)
            throw new Exception("Cara oblicua: no se afirma eje de cara.");

        Console.WriteLine("Pruebas del canto con contenido de la chapa plana (31ª): OK");
    }
}
