using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;
using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del SELECTOR DE VISTA POR TALADROS (96ª, petición del usuario): «si hay agujeros, una de
/// las vistas debe ser aquella en la que se ven». La regla de oficio es que un taladro se acota donde
/// se ve REDONDO, o sea mirando a lo largo de su eje.
/// </summary>
internal static class HoleViewSelectorTests
{
    private static HoleFeature Hole(double ax, double ay, double az, double diam = 1.0) =>
        new(DiameterCm: diam, DepthCm: 2.0, Kind: HoleKind.Through,
            Position: new Vec3(0, 0, 0), Axis: new Vec3(ax, ay, az));

    public static void Run()
    {
        // ── Caso 1: sin taladros no se exige nada, y se DICE por qué.
        var vacio = HoleViewSelector.Decide(Array.Empty<HoleFeature>());
        if (vacio.Required != null)
            throw new Exception("Sin taladros no se puede exigir ninguna vista.");
        if (string.IsNullOrWhiteSpace(vacio.Reason))
            throw new Exception("Incluso la NO exigencia tiene que venir explicada.");

        // ── Caso 2: el caso normal — placa con taladros verticales (eje Z) ⇒ se ven redondos
        // desde arriba. Es la chapa típica de este corpus.
        var placa = HoleViewSelector.Decide(new[] { Hole(0, 0, 1), Hole(0, 0, 1), Hole(0, 0, -1) });
        if (placa.Required != PlannedViewOrientation.Top)
            throw new Exception($"Taladros en eje Z ⇒ vista Top: {placa.Required}.");
        if (placa.HoleCount != 3)
            throw new Exception($"El eje Z agrupa los 3 (el signo NO importa: un pasante se ve redondo por ambos lados): {placa.HoleCount}.");

        // ── Caso 3: ejes Y y X → Front y Right.
        if (HoleViewSelector.Decide(new[] { Hole(0, 1, 0) }).Required != PlannedViewOrientation.Front)
            throw new Exception("Eje Y ⇒ Front.");
        if (HoleViewSelector.Decide(new[] { Hole(1, 0, 0) }).Required != PlannedViewOrientation.Right)
            throw new Exception("Eje X ⇒ Right.");

        // ── Caso 4: MAYORÍA. Cuatro taladros en Z y uno en X ⇒ manda el grupo grande; exigir la
        // vista del taladro solitario dejaría cuatro sin poder acotarse.
        var mayoria = HoleViewSelector.Decide(new[]
        {
            Hole(0, 0, 1), Hole(0, 0, 1), Hole(0, 0, 1), Hole(0, 0, 1), Hole(1, 0, 0),
        });
        if (mayoria.Required != PlannedViewOrientation.Top || mayoria.HoleCount != 4)
            throw new Exception($"Debía ganar el grupo de 4 en Top: {mayoria.Required}/{mayoria.HoleCount}.");
        if (mayoria.TotalHoles != 5)
            throw new Exception("El total tiene que seguir declarando los 5, no solo los del grupo ganador.");

        // ── Caso 5: OBLICUOS. Un eje a 45° no se ve redondo en NINGUNA vista estándar ⇒ no se exige
        // nada. Prometer una vista que no muestra el taladro sería peor que no exigir: haría falta
        // una auxiliar, que es otro frente.
        var oblicuo = HoleViewSelector.Decide(new[] { Hole(1, 1, 0), Hole(0, 1, 1) });
        if (oblicuo.Required != null)
            throw new Exception($"Ejes oblicuos ⇒ ninguna vista estándar: {oblicuo.Required}.");
        if (!oblicuo.Reason.Contains("OBLICUO"))
            throw new Exception("El motivo debe declarar que son oblicuos, no callarlo.");

        // ── Caso 6: la TOLERANCIA. 15° del eje sigue viéndose redondo; 30° ya no.
        var casi = Math.Sin(15 * Math.PI / 180);
        if (HoleViewSelector.Decide(new[] { Hole(casi, 0, Math.Cos(15 * Math.PI / 180)) }).Required
            != PlannedViewOrientation.Top)
            throw new Exception("A 15° del eje Z el taladro aún se ve redondo: debía exigir Top.");
        var lejos = Math.Sin(30 * Math.PI / 180);
        if (HoleViewSelector.Decide(new[] { Hole(lejos, 0, Math.Cos(30 * Math.PI / 180)) }).Required != null)
            throw new Exception("A 30° ya es claramente elíptico: no debía exigir vista.");

        // ── Caso 7: DETERMINISMO. Empate entre ejes ⇒ mismo resultado siempre (Z > Y > X). Sin esto
        // dos corridas idénticas podrían decidir distinto y ninguna A/B significaría nada.
        var empate = new[] { Hole(0, 0, 1), Hole(0, 1, 0) };
        var r1 = HoleViewSelector.Decide(empate);
        var r2 = HoleViewSelector.Decide(empate);
        if (r1.Required != r2.Required || r1.Required != PlannedViewOrientation.Top)
            throw new Exception($"El desempate debe ser determinista y Z primero: {r1.Required}/{r2.Required}.");

        // ── Caso 8: eje DEGENERADO (0,0,0) — el lector puede no resolverlo. No debe reventar ni
        // inventarse una vista.
        if (HoleViewSelector.Decide(new[] { Hole(0, 0, 0) }).Required != null)
            throw new Exception("Un eje nulo no permite decidir: no se exige vista.");

        Console.WriteLine("Pruebas del selector de vista por TALADROS (96ª): OK");
    }
}
