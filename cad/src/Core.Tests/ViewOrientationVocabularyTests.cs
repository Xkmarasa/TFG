using InventorDrawingAutomation.Core.Drafting;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del vocabulario de orientaciones (30ª). Los casos son los DATOS REALES de la
/// re-extracción del corpus humano y de la corrida `20260806_125915`, no ejemplos inventados.
/// </summary>
internal static class ViewOrientationVocabularyTests
{
    public static void Run()
    {
        // La convención compartida con Hole/BendViewSelector: Z⇒Top · Y⇒Front · X⇒Right.
        if (ViewOrientationVocabulary.AxisOf("Top") != "Z") throw new Exception("Top mira el eje Z.");
        if (ViewOrientationVocabulary.AxisOf("Front") != "Y") throw new Exception("Front mira el eje Y.");
        if (ViewOrientationVocabulary.AxisOf("Right") != "X") throw new Exception("Right mira el eje X.");
        // Las opuestas comparten EJE (el signo no se afirma: D7).
        if (ViewOrientationVocabulary.AxisOf("Bottom") != "Z") throw new Exception("Bottom comparte eje con Top.");
        if (!ViewOrientationVocabulary.SameAxis("Left", "Right")) throw new Exception("Left y Right son el mismo eje.");

        // El respaldo por eje del lector (vistas PROYECTADAS: kArbitraryViewOrientation).
        if (ViewOrientationVocabulary.AxisOf("X-") != "X") throw new Exception("X- es el eje X.");
        if (ViewOrientationVocabulary.AxisOf("Z+") != "Z") throw new Exception("Z+ es el eje Z.");

        // ⭐ EL CASO QUE MOTIVA LA CLASE — P011 del canario: motor y humano coinciden en
        // RECUENTO (2 y 2) y parecían no coincidir en NADA (`Front,Right` contra `Right,Y-`).
        // Bajados al eje se ve la verdad: **cubren los mismos dos ejes, X e Y**.
        var motorP011 = new[] { "Front", "Right" };
        var humanoP011 = new[] { "Right", "Y-" };
        var ejesMotor = ViewOrientationVocabulary.DistinctAxes(motorP011, out var sinM);
        var ejesHumano = ViewOrientationVocabulary.DistinctAxes(humanoP011, out var sinH);
        if (ejesMotor != 2 || ejesHumano != 2)
            throw new Exception("P011: los dos planos cubren DOS ejes distintos.");
        if (sinM != 0 || sinH != 0) throw new Exception("P011: todas las orientaciones se clasifican.");
        if (!ViewOrientationVocabulary.SameAxis("Front", "Y-"))
            throw new Exception("La 'Front' del motor y la 'Y-' proyectada del humano son el MISMO eje.");

        // ⭐ P008: el humano usa 4 ortogonales (`Bottom · Front · X- · Z-`) pero **solo TRES
        // ejes** — Bottom y Z- comparten eje. El recuento crudo exageraba la distancia.
        var humanoP008 = new[] { "Bottom", "Front", "X-", "Z-" };
        if (ViewOrientationVocabulary.DistinctAxes(humanoP008, out _) != 3)
            throw new Exception("P008: 4 ortogonales pero 3 ejes (Bottom y Z- comparten).");

        // Lo no clasificable se DECLARA, no desaparece.
        if (ViewOrientationVocabulary.DistinctAxes(new[] { "Front", "Isometrica", null }, out var sin) != 1 || sin != 2)
            throw new Exception("Lo que no se puede afirmar sale por 'unclassified'.");
        if (ViewOrientationVocabulary.DistinctAxes(null, out var sinNulo) != 0 || sinNulo != 0)
            throw new Exception("Sin orientaciones: 0 ejes, 0 sin clasificar.");

        Console.WriteLine("Pruebas del vocabulario de orientaciones de vista (30ª): OK");
    }
}
