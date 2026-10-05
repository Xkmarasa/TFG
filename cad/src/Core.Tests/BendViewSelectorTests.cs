using InventorDrawingAutomation.Core.Geometry3D;
using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del SELECTOR DE VISTA POR EJE DE PLEGADO (B3, 30ª entrega): el perfil de un plegado se
/// ve mirando A LO LARGO de su eje — la misma regla de oficio que los taladros («se acota donde se
/// ve»), con el eje leído en espacio de MODELO de las caras cilíndricas del cuerpo plegado.
/// </summary>
internal static class BendViewSelectorTests
{
    private static Face3D Cyl(double ax, double ay, double az, double radiusCm = 0.2, double extentCm = 10.0) =>
        new(FaceKind.Cylindrical, new Vec3(0, 0, 0), new Vec3(ax, ay, az),
            AreaCm2: 1.0, RadiusCm: radiusCm, ExtentCm: extentCm);

    public static void Run()
    {
        const double espesor = 0.3; // 3 mm, el espesor típico del corpus

        // ── Caso 1: sin pliegues declarados no se exige nada, y se DICE por qué.
        var sinPliegues = BendViewSelector.Decide(new[] { Cyl(0, 1, 0) }, espesor, bendCount: 0);
        if (sinPliegues.Required != null || string.IsNullOrWhiteSpace(sinPliegues.Reason))
            throw new Exception("Sin pliegues declarados no se puede exigir vista, y el motivo debe decirlo.");

        // ── Caso 2: pliegues declarados pero cuerpo SIN cilíndricas (lector sin señal) ⇒ no se
        // inventa: null con el motivo declarado. La regla «no responde ≠ no existe» al revés:
        // tampoco se afirma lo que no se leyó.
        var sinSeñal = BendViewSelector.Decide(Array.Empty<Face3D>(), espesor, bendCount: 2);
        if (sinSeñal.Required != null || !sinSeñal.Reason.Contains("no expone"))
            throw new Exception($"Sin caras cilíndricas no hay eje de modelo: null declarado. «{sinSeñal.Reason}»");

        // ── Caso 3: el pliegue típico — ala doblada con eje Y (2 caras: interior + exterior).
        // El perfil (la L) se ve mirando a lo largo de Y ⇒ Front.
        var ala = BendViewSelector.Decide(new[] { Cyl(0, 1, 0), Cyl(0, -1, 0) }, espesor, bendCount: 1);
        if (ala.Required != PlannedViewOrientation.Front)
            throw new Exception($"Eje Y ⇒ el perfil se ve en Front: {ala.Required}.");
        if (ala.BendFaceCount != 2 || !ala.Reason.Contains("2/pliegue"))
            throw new Exception($"Las 2 caras del pliegue (29ª) votan juntas y el recuento casa: «{ala.Reason}»");

        // ── Caso 4: la ROLADA (chapa rodada, 360°) NO es rama especial — su cilindro manda. Eje
        // vertical Z ⇒ la curva (la circunferencia) se ve desde Top. Radio grande y extensión
        // grande: nada la confunde con un taladro.
        var rolada = BendViewSelector.Decide(
            new[] { Cyl(0, 0, 1, radiusCm: 30, extentCm: 50), Cyl(0, 0, 1, radiusCm: 29.7, extentCm: 50) },
            espesor, bendCount: 1);
        if (rolada.Required != PlannedViewOrientation.Top)
            throw new Exception($"Rolada de eje Z ⇒ la curva se ve en Top: {rolada.Required}.");

        // ── Caso 5: los PUNZONADOS no votan. Cuatro taladros (extensión = espesor, eje Z, el
        // taladro típico de chapa) + las 2 caras de un pliegue en X ⇒ mandan las caras de
        // pliegue (Right), no la mayoría numérica de los taladros (que habría dado Top).
        var punzonada = BendViewSelector.Decide(new[]
        {
            Cyl(0, 0, 1, radiusCm: 0.5, extentCm: espesor), Cyl(0, 0, 1, radiusCm: 0.5, extentCm: espesor),
            Cyl(0, 0, 1, radiusCm: 0.5, extentCm: espesor), Cyl(0, 0, 1, radiusCm: 0.5, extentCm: espesor),
            Cyl(1, 0, 0), Cyl(-1, 0, 0),
        }, espesor, bendCount: 1);
        if (punzonada.Required != PlannedViewOrientation.Right)
            throw new Exception($"Los punzonados se descartan por extensión ≤ espesor: {punzonada.Required}.");
        if (!punzonada.Reason.Contains("descartadas como taladro"))
            throw new Exception($"El descarte de punzonados se DECLARA: «{punzonada.Reason}»");

        // ── Caso 6: ejes OBLICUOS ⇒ ninguna vista estándar muestra el perfil ⇒ no se exige nada
        // (auxiliar = otro frente), y se declara.
        var oblicua = BendViewSelector.Decide(new[] { Cyl(1, 1, 0), Cyl(1, 1, 0) }, espesor, bendCount: 1);
        if (oblicua.Required != null || !oblicua.Reason.Contains("OBLICUO"))
            throw new Exception($"Ejes oblicuos ⇒ null declarado: {oblicua.Required} «{oblicua.Reason}»");

        // ── Caso 7: MAYORÍA entre grupos perpendiculares — manda el grupo grande y el resto se
        // DECLARA sin exigir segunda vista (v1; los 7 casos observados en la 29ª tienen 1 grupo).
        var mixta = BendViewSelector.Decide(new[]
        {
            Cyl(0, 1, 0), Cyl(0, 1, 0), Cyl(0, -1, 0), Cyl(0, 1, 0),
            Cyl(1, 0, 0), Cyl(1, 0, 0),
        }, espesor, bendCount: 3);
        if (mixta.Required != PlannedViewOrientation.Front || mixta.BendFaceCount != 4)
            throw new Exception($"Debía ganar el grupo de 4 en eje Y (Front): {mixta.Required}/{mixta.BendFaceCount}.");
        if (mixta.GroupCount != 2 || !mixta.Reason.Contains("SIN vista exigida"))
            throw new Exception($"El grupo perpendicular perdedor se DECLARA: «{mixta.Reason}»");

        // ── Caso 8: DETERMINISMO en el empate — Z > Y > X, como los taladros. Sin esto dos
        // corridas idénticas decidirían distinto y ninguna A/B significaría nada.
        var empate = new[] { Cyl(0, 0, 1), Cyl(0, 1, 0) };
        var r1 = BendViewSelector.Decide(empate, espesor, bendCount: 1);
        var r2 = BendViewSelector.Decide(empate, espesor, bendCount: 1);
        if (r1.Required != r2.Required || r1.Required != PlannedViewOrientation.Top)
            throw new Exception($"El desempate debe ser determinista y Z primero: {r1.Required}/{r2.Required}.");

        // ── Caso 9: recuento que NO casa con 2/pliegue ⇒ se declara, no tumba la decisión.
        var descasada = BendViewSelector.Decide(new[] { Cyl(0, 1, 0), Cyl(0, 1, 0), Cyl(0, 1, 0) }, espesor, bendCount: 2);
        if (descasada.Required != PlannedViewOrientation.Front || !descasada.Reason.Contains("≠4"))
            throw new Exception($"El recuento descasado se declara sin bloquear: «{descasada.Reason}»");

        // ── Caso 10: espesor NO declarado ⇒ el filtro de punzonado no se aplica y SE DICE.
        var sinEspesor = BendViewSelector.Decide(new[] { Cyl(0, 1, 0), Cyl(0, 1, 0) }, thicknessCm: 0, bendCount: 1);
        if (sinEspesor.Required != PlannedViewOrientation.Front || !sinEspesor.Reason.Contains("espesor no declarado"))
            throw new Exception($"Sin espesor, sin filtro — declarado: «{sinEspesor.Reason}»");

        // ── Caso 11 (B3.1): la rolada CÓNICA — el cono de la tolva. Su cara es CÓNICA (no
        // cilíndrica) y su eje ES el eje de la rolada: mirando a lo largo se ve la curva.
        // El caso que dejaba al Cono 1 como «sin señal» cuando el lector omitía las cónicas.
        Face3D Cono(double ax, double ay, double az, double radiusCm = 40, double extentCm = 60) =>
            new(FaceKind.Conical, new Vec3(0, 0, 0), new Vec3(ax, ay, az),
                AreaCm2: 100.0, RadiusCm: radiusCm, ExtentCm: extentCm);
        var conica = BendViewSelector.Decide(new[] { Cono(0, 0, 1), Cono(0, 0, 1, radiusCm: 39.7) }, espesor, bendCount: 1);
        if (conica.Required != PlannedViewOrientation.Top)
            throw new Exception($"Cono rolado de eje Z ⇒ la curva se ve en Top: {conica.Required}.");

        // ── Caso 11-bis: un AVELLANADO (cónica corta, extensión ≈ espesor) NO vota — cae en el
        // mismo filtro de punzonado que los taladros.
        var avellanada = BendViewSelector.Decide(new[]
        {
            Cono(0, 0, 1, radiusCm: 0.5, extentCm: espesor),
            Cyl(1, 0, 0), Cyl(-1, 0, 0),
        }, espesor, bendCount: 1);
        if (avellanada.Required != PlannedViewOrientation.Right || !avellanada.Reason.Contains("descartadas como taladro"))
            throw new Exception($"El avellanado corto no vota (filtro de extensión): «{avellanada.Reason}»");

        Console.WriteLine("Pruebas del selector de vista por EJE DE PLEGADO (B3, 30ª): OK");
    }
}
