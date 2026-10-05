using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del **CONTRATO DE FILA** (97ª, diseño del usuario): *el planificador decide la fila, el
/// optimizador coloca DENTRO de ella, y cambiar de fila es decisión del planificador, nunca del
/// optimizador*.
///
/// El defecto que cierran: `StructurePositionPlanner` escalona las cotas de posición en filas y esa
/// intención se perdía al llegar al optimizador — su `Item` no tenía campo de fila y su eje de
/// movimiento PREFERENTE es justo el que cruza filas («cambiar de fila es el movimiento natural»,
/// contrato de `DirX`/`DirY`). No es que ignorase la escalera: **estaba diseñado para cruzarla**.
///
/// Los dos casos que importan son el 2 y el 3: el contrato tiene que doblegarse ante un solape real
/// (es coste, no veto) y tiene que ser INERTE para quien no lo trae (todas las cotas de pieza).
/// </summary>
internal static class RowContractTests
{
    private static readonly LayoutBox Hoja = new(0, 100, 0, 100);

    private static DimensionLayoutOptimizer.Settings Ajustes(double rowCost = 1200) =>
        new(SheetInner: Hoja,
            Views: System.Array.Empty<ViewObstacles>(),
            ViewGap: 0.2,
            DimensionGap: 0.2,
            StepCm: 1.0,
            MaxStepsPerDirection: 4,
            RowViolationCost: rowCost);

    /// <summary>Cota horizontal (texto ancho): su eje natural —y el que cruza filas— es Y.</summary>
    private static DimensionLayoutOptimizer.Item Cota(double x, double y, double? banda = null) =>
        new(new LayoutBox(x - 2, x + 2, y - 0.4, y + 0.4), HorizontalText: true,
            RowBandCm: banda);

    public static void Run()
    {
        // ── Caso 1: SIN conflicto, la cota no se mueve — con contrato o sin él. Si el contrato
        // moviera algo aquí, estaría cambiando la salida donde no debe.
        foreach (var banda in new double?[] { null, 0.5 })
        {
            var r = DimensionLayoutOptimizer.Arrange(new[] { Cota(50, 50, banda) }, Ajustes());
            if (System.Math.Abs(r.Placements[0].Dy) > 1e-9 || System.Math.Abs(r.Placements[0].Dx) > 1e-9)
                throw new System.Exception($"Sin conflicto no debe moverse (banda={banda}).");
        }

        // ── Caso 2 — EL QUE DA SENTIDO AL CONTRATO: dos cotas SOLAPADAS. Sin contrato, el
        // optimizador resuelve por el eje natural (Y), que es el que cruza filas.
        var solapadas = new[] { Cota(50, 50), Cota(50, 50.3) };
        var libre = DimensionLayoutOptimizer.Arrange(solapadas, Ajustes());
        var movYLibre = System.Math.Abs(libre.Placements[0].Dy) + System.Math.Abs(libre.Placements[1].Dy);
        if (movYLibre < 1e-9)
            throw new System.Exception("Sin contrato, un solape debe resolverse moviendo en Y.");

        // Con contrato, el solape (2000×2) SIGUE ganando al contrato (4000 de una sola cota): la
        // regla es coste, no veto — dejar dos textos encima por respetar la fila sería el fallo
        // simétrico. Lo que se exige es que el plano quede SIN solapes, no que nadie se mueva.
        var conContrato = new[] { Cota(50, 50, 0.5), Cota(50, 50.3, 0.5) };
        var atado = DimensionLayoutOptimizer.Arrange(conContrato, Ajustes());
        if (atado.UnresolvedConflicts > 0)
            throw new System.Exception(
                $"El contrato no puede dejar conflictos duros sin resolver: {atado.UnresolvedConflicts}.");

        // Y el límite superior del knob, que este test descubrió: a partir del coste de solape
        // (2000) el contrato deja de ser coste y se vuelve VETO — al optimizador le sale más barato
        // dejar los dos textos encima que sacar uno de su fila. Se fija aquí para que nadie suba el
        // valor sin enterarse.
        var veto = DimensionLayoutOptimizer.Arrange(conContrato, Ajustes(rowCost: 4000));
        if (veto.UnresolvedConflicts == 0)
            throw new System.Exception(
                "Con RowViolationCost por encima del solape se esperaba el fallo simétrico " +
                "(solape sin resolver): si ya no ocurre, la escala de costes ha cambiado y este " +
                "límite hay que re-medirlo.");

        // ── Caso 3: con el coste de fila a 0 el comportamiento es EXACTAMENTE el de sin contrato
        // (es el REVERT del término, y tiene que ser bit a bit).
        var neutro = DimensionLayoutOptimizer.Arrange(conContrato, Ajustes(rowCost: 0));
        for (var i = 0; i < neutro.Placements.Length; i++)
            if (System.Math.Abs(neutro.Placements[i].Dx - libre.Placements[i].Dx) > 1e-9 ||
                System.Math.Abs(neutro.Placements[i].Dy - libre.Placements[i].Dy) > 1e-9)
                throw new System.Exception("RowViolationCost = 0 debe reproducir el comportamiento previo.");

        // ── Caso 4: el contrato ENCARECE de verdad salir de la fila. Una cota sola, empujada por
        // un solape que se puede resolver por CUALQUIER eje: con banda estrecha debe preferir el
        // eje que NO cruza filas (X) frente al que sí (Y).
        var parX = new[]
        {
            new DimensionLayoutOptimizer.Item(new LayoutBox(48, 52, 49.6, 50.4), HorizontalText: true, RowBandCm: 0.5),
            new DimensionLayoutOptimizer.Item(new LayoutBox(49, 53, 49.9, 50.7), HorizontalText: true, RowBandCm: 0.5),
        };
        var conFila = DimensionLayoutOptimizer.Arrange(parX, Ajustes());
        var cruceFila = conFila.Placements.Sum(p => System.Math.Abs(p.Dy));
        var deslizado = conFila.Placements.Sum(p => System.Math.Abs(p.Dx));
        if (conFila.UnresolvedConflicts == 0 && cruceFila > deslizado)
            throw new System.Exception(
                $"Con contrato debe preferir deslizar en su fila (X={deslizado:F2}) antes que cruzarla (Y={cruceFila:F2}).");

        System.Console.WriteLine("Pruebas del CONTRATO DE FILA del optimizador (97ª): OK");
    }
}
