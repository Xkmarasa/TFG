using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Pruebas de la MATRIZ DE COBERTURA (20ª entrega, paso 9): cada característica
/// fabricable con señal dice qué vista/cota/referencia necesita y si el plano la cubre — con la
/// evidencia declarada (el emparejamiento por VALOR es heurística, jamás asociación). Es la
/// herramienta que convierte «quitar la Frontal» en una demostración fila a fila.</summary>
internal static class InformationCoverageTests
{
    public static void Run()
    {
        var taladro = new HoleFeature(1.2, 2.0, HoleKind.Through, Vec3.Zero, new Vec3(0, 0, 1));

        // ── Caso 1 — P100 en miniatura: 4 agujeros iguales = UNA característica (×4) en la
        // vista redonda; el Ø emparejado por valor da PARCIAL (la posición no tiene asociación
        // — el límite de F5 se declara, no se esconde).
        var m1 = InformationCoverageEngine.Build(
            new[] { taladro, taladro, taladro, taladro }, "Superior",
            envelopeCm: (8.0, 8.0, 1.0), thicknessMm: null,
            keptDimensionValuesCm: new[] { 1.2, 8.0, 1.0 });
        var fila = m1.Rows.First(r => r.Feature.StartsWith("agujero"));
        if (!fila.Feature.Contains("×4") || fila.RequiredView != "Superior" ||
            fila.Status != CoverageStatus.Partial || !fila.Evidence.Contains("heurística"))
            throw new System.Exception($"Agujeros agrupados, en su vista, parciales con evidencia declarada: {fila}");

        // ── Caso 2 — envolvente: X y Z emparejados, Y (8 cm, sin cota) SIN CUBRIR con el eje
        // nombrado — la señal que E9 aprendió a la mala (el 3er eje sin orientación).
        var y = m1.Rows.First(r => r.Feature.StartsWith("envolvente Y"));
        var x = m1.Rows.First(r => r.Feature.StartsWith("envolvente X"));
        if (x.Status != CoverageStatus.Covered || y.Status != CoverageStatus.Covered)
            throw new System.Exception("X=80 y Y=80 comparten valor 8.0 — ambos emparejan.");
        var m2 = InformationCoverageEngine.Build(null, null, (8.0, 5.0, 1.0), null, new[] { 8.0, 1.0 });
        var sinY = m2.Rows.First(r => r.Feature.StartsWith("envolvente Y"));
        if (sinY.Status != CoverageStatus.Missing || !sinY.Evidence.Contains("tamaño total"))
            throw new System.Exception($"El eje sin cota se declara MISSING con su porqué: {sinY}");

        // ── Caso 3 — espesor de chapa: cubierto por valor; y sin cota, MISSING recordando que
        // puede vivir solo en la nota (la nota no acota).
        var m3 = InformationCoverageEngine.Build(null, null, null, 5.0, new[] { 0.5 });
        if (m3.Rows.Single().Status != CoverageStatus.Covered)
            throw new System.Exception("Espesor 5 mm = 0,5 cm empareja.");
        var m3b = InformationCoverageEngine.Build(null, null, null, 5.0, new[] { 3.0 });
        if (m3b.Rows.Single().Status != CoverageStatus.Missing ||
            !m3b.Rows.Single().Evidence.Contains("nota"))
            throw new System.Exception("Espesor sin cota es MISSING y recuerda la nota de chapa.");

        // ── Caso 4 — D7: sin lectura de cotas NO se afirma cobertura (todo NoSignal); sin
        // señal alguna, matriz vacía y resumen honesto.
        var m4 = InformationCoverageEngine.Build(new[] { taladro }, "Superior", (8, 5, 1), 5.0, null);
        if (m4.Rows.Any(r => r.Status != CoverageStatus.NoSignal))
            throw new System.Exception("Sin cotas leídas, ninguna fila afirma cobertura.");
        var m5 = InformationCoverageEngine.Build(null, null, null, null, new[] { 1.0 });
        if (m5.Rows.Count != 0 || !m5.Summary().Contains("nada que afirmar"))
            throw new System.Exception("Sin características con señal, la matriz no inventa filas.");

        // ── Caso 5 — el resumen [Cobertura] nombra lo que falta (accionable, no un recuento).
        if (!m2.Summary().Contains("sin_cubrir=1") || !m2.Summary().Contains("envolvente Y"))
            throw new System.Exception($"El resumen debe NOMBRAR lo no cubierto: {m2.Summary()}");

        System.Console.WriteLine("Pruebas de la matriz de cobertura de información (20ª entrega, paso 9): OK");
    }
}
