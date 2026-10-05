using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del reconocimiento de PLACA (31ª). Todas las envolventes son REALES, de
/// `fichas-modelo.json`, y todas las piezas tienen plano humano en el corpus.
/// </summary>
internal static class FlatPlateViewCandidatesTests
{
    public static void Run()
    {
        // Boca 02 (11543-20-009): 194 × 992 × 5 — placa clarísima, cara por Z.
        var boca02 = FlatPlateViewCandidates.TryDescribe(194, 992, 5)
                     ?? throw new Exception("Boca 02 es una placa (194×992×5).");
        if (boca02.FaceAxis != "Z") throw new Exception("Boca 02: la cara se mira por el eje fino Z.");
        if (boca02.ShortEdgeAxis != "X" || boca02.LongEdgeAxis != "Y")
            throw new Exception("Boca 02: canto corto X (194), canto largo Y (992).");

        // Boca 03 (11543-20-010): 681 × 194 × 5 — misma cara, cantos INVERTIDOS respecto a Boca 02.
        // ⭐ Es el par que refuta la regla geométrica: en las dos el humano añade Y, pero en
        // Boca 02 la Y es el eje LARGO y aquí es el CORTO. Por eso la clase no elige.
        var boca03 = FlatPlateViewCandidates.TryDescribe(681, 194, 5)
                     ?? throw new Exception("Boca 03 es una placa (681×194×5).");
        if (boca03.FaceAxis != "Z") throw new Exception("Boca 03: cara por Z.");
        if (boca03.ShortEdgeAxis != "Y" || boca03.LongEdgeAxis != "X")
            throw new Exception("Boca 03: canto corto Y (194), canto largo X (681).");

        // Deflector (11543-20-013): 113,1 × 80 × 5.
        var defl = FlatPlateViewCandidates.TryDescribe(113.1, 80, 5)
                   ?? throw new Exception("Deflector es una placa.");
        if (defl.FaceAxis != "Z" || defl.ShortEdgeAxis != "Y")
            throw new Exception("Deflector: cara por Z, canto corto Y (80).");

        // Anclaje Puente Grúa (11543-20-200_1): 8 × 203,4 × 154,2 — la cara NO es Z.
        var anclaje = FlatPlateViewCandidates.TryDescribe(8, 203.4, 154.2)
                      ?? throw new Exception("Anclaje es una placa con la cara en X.");
        if (anclaje.FaceAxis != "X") throw new Exception("Anclaje: el eje fino es X (8 mm).");
        if (anclaje.ShortEdgeAxis != "Z" || anclaje.LongEdgeAxis != "Y")
            throw new Exception("Anclaje: canto corto Z (154,2), canto largo Y (203,4).");

        // La esbeltez se mide contra el MENOR lado en-plano, no contra el mayor.
        if (Math.Abs(boca03.Slenderness - 194.0 / 5.0) > 1e-9)
            throw new Exception("Esbeltez = menor lado en-plano / espesor.");

        // ⛔ Lo que NO es placa no se fuerza (D7): un perfil casi cúbico no tiene canto que enseñar.
        if (FlatPlateViewCandidates.TryDescribe(100, 100, 40) != null)
            throw new Exception("100×100×40 (esbeltez 2,5) no llega al umbral de placa.");
        // Justo en el umbral SÍ entra (4,0 exacto).
        if (FlatPlateViewCandidates.TryDescribe(100, 100, 25) == null)
            throw new Exception("Esbeltez exactamente 4,0 es placa.");
        // Envolvente incompleta ⇒ no se afirma nada.
        if (FlatPlateViewCandidates.TryDescribe(0, 100, 5) != null)
            throw new Exception("Sin envolvente completa no se describe nada.");

        Console.WriteLine("Pruebas del reconocimiento de chapa PLANA como placa (31ª): OK");
    }
}
