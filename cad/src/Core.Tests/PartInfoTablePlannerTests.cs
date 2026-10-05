using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Tests;

internal static class PartInfoTablePlannerTests
{
    public static void Run()
    {
        RunFullPartCase();
        RunEmptyFieldsOmittedCase();
        RunScaleToBesideCase();
        RunDropColumnsToStayAtBottomCase();
        RunLiftOnlyWhenCoreDoesNotFitCase();
        RunFitToColumnCases();
        Console.WriteLine("Pruebas de banda de información (34ª + pie de página): OK");
    }

    private static InventorComponentInfo FullPart() => new()
    {
        FileName = "14142-9077-301-P010.ipt",
        ReferenceNumber = 2,
        Description = "Tapa secundaria",
        Material = "AISI 304 LC",
        LengthMm = 469.0, WidthMm = 6.0, HeightMm = 1059.7,
        ThicknessMm = 6.0,
        Quantity = 1,
        MassKg = 14.46,
    };

    // Con sitio de sobra: 8 columnas, sin escalar, valores sin truncar (los anchos están
    // dimensionados para el valor típico).
    private static void RunFullPartCase()
    {
        var plan = PartInfoTablePlanner.Plan(FullPart(), besideWidthCm: 60.0, fullWidthCm: 100.0)
                   ?? throw new Exception("Una pieza con todos los datos debía producir plan.");

        if (plan.Columns != 8)
            throw new Exception($"Se esperaban 8 columnas; obtuvo {plan.Columns}.");
        if (Math.Abs(plan.ColumnScale - 1.0) > 1e-9)
            throw new Exception($"Con sitio de sobra no debía escalar; obtuvo {plan.ColumnScale}.");
        if (plan.Values[0] != "14142-9077-301-P010")
            throw new Exception($"El nº de pieza debía caber entero; obtuvo '{plan.Values[0]}'.");
        if (plan.Values[4] != "469,0 × 6,0 × 1059,7" && plan.Values[4] != "469.0 × 6.0 × 1059.7")
            throw new Exception($"Las medidas debían caber enteras; obtuvo '{plan.Values[4]}'.");
    }

    // Los datos vacíos se OMITEN (misma regla que la banda original): sin referencia, espesor,
    // cantidad ni masa quedan 4 columnas.
    private static void RunEmptyFieldsOmittedCase()
    {
        var part = FullPart();
        part.ReferenceNumber = 0;
        part.ThicknessMm = 0;
        part.Quantity = 0;
        part.MassKg = 0;

        var plan = PartInfoTablePlanner.Plan(part, 60.0, 100.0)
                   ?? throw new Exception("Debía producir plan aunque falten datos.");
        if (plan.Columns != 4)
            throw new Exception($"Con 4 datos vacíos se esperaban 4 columnas; obtuvo {plan.Columns}.");
    }

    // La banda completa pide 34 cm; con 20,4 cm junto al cajetín el ratio 0,6 es exactamente el
    // encogido mínimo legible → escala a 0,6 y los valores se re-truncan al ancho FINAL.
    private static void RunScaleToBesideCase()
    {
        var plan = PartInfoTablePlanner.Plan(FullPart(), besideWidthCm: 20.4, fullWidthCm: 100.0)
                   ?? throw new Exception("Debía producir plan.");

        if (Math.Abs(plan.ColumnScale - 20.4 / 34.0) > 1e-9)
            throw new Exception($"Debía escalar a beside/desired = 0,6; obtuvo {plan.ColumnScale}.");
        if (plan.TotalWidthCm > 20.4 + 1e-9)
            throw new Exception($"La banda escalada debía caber en 20,4 cm; mide {plan.TotalWidthCm}.");
        // Pieza a 7,0×0,6 = 4,2 cm → máx (4,2−0,6)/0,3 = 12 chars → truncado con elipsis.
        if (plan.Values[0].Length != 12 || !plan.Values[0].EndsWith("…"))
            throw new Exception($"El nº de pieza debía truncarse a 12 con elipsis; obtuvo '{plan.Values[0]}'.");
    }

    // Si junto al cajetín haría falta encoger POR DEBAJO del mínimo legible, NO se encoge (el
    // ejecutor subirá la banda por encima del cajetín): escala 1 mientras quepa en la hoja.
    // Petición 2026-07-14 ("la tabla pegada al borde inferior"): si ni al 60 % cabe junto al
    // cajetín, se SUELTAN columnas prescindibles (Ref. → Masa → Descripción) hasta caber ABAJO.
    // Con beside=15: 34→(sin Ref.)32→(sin Masa)28,6→(sin Descripción)23; 23×0,6=13,8 ≤ 15 →
    // 5 columnas de fabricación a escala 15/23.
    private static void RunDropColumnsToStayAtBottomCase()
    {
        var plan = PartInfoTablePlanner.Plan(FullPart(), besideWidthCm: 15.0, fullWidthCm: 100.0)
                   ?? throw new Exception("Debía producir plan.");

        if (plan.Columns != 5)
            throw new Exception($"Debía quedarse con las 5 columnas de fabricación; obtuvo {plan.Columns}.");
        if (plan.Headers.Any(h => h is "Ref." or "Masa (kg)" or "Descripción"))
            throw new Exception("Las columnas prescindibles debían soltarse para quedarse en el pie de página.");
        if (plan.TotalWidthCm > 15.0 + 1e-9)
            throw new Exception($"La banda debía caber junto al cajetín (≤15); mide {plan.TotalWidthCm:F1}.");
        if (Math.Abs(plan.ColumnScale - 15.0 / 23.0) > 1e-9)
            throw new Exception($"Debía escalar a 15/23; obtuvo {plan.ColumnScale}.");
    }

    // Último recurso intacto: si NI EL NÚCLEO de fabricación cabe al mínimo legible
    // (23×0,6 = 13,8 > 12), no se encoge por debajo (escala 1) y el ejecutor sube la banda.
    private static void RunLiftOnlyWhenCoreDoesNotFitCase()
    {
        var plan = PartInfoTablePlanner.Plan(FullPart(), besideWidthCm: 12.0, fullWidthCm: 100.0)
                   ?? throw new Exception("Debía producir plan.");
        if (Math.Abs(plan.ColumnScale - 1.0) > 1e-9)
            throw new Exception($"Con el núcleo sin caber (13,8 > 12) debía mantener escala 1 (subir la banda); obtuvo {plan.ColumnScale}.");
        if (plan.Columns != 5)
            throw new Exception($"El núcleo debía conservar sus 5 columnas; obtuvo {plan.Columns}.");
    }

    private static void RunFitToColumnCases()
    {
        // (3,6 − 0,6) / 0,3 = 10 chars: 10 pasa entero, 11 se trunca a 9 + '…'.
        if (PartInfoTablePlanner.FitToColumn("0123456789", 3.6) != "0123456789")
            throw new Exception("Un valor que cabe justo no debía truncarse.");
        var truncated = PartInfoTablePlanner.FitToColumn("0123456789A", 3.6);
        if (truncated != "012345678…")
            throw new Exception($"Debía truncar a '012345678…'; obtuvo '{truncated}'.");
    }
}
