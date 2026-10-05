using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del motor de normas (D7, 85ª): la norma expone escalas de detalle, tipografía ISO 3098,
/// espaciados/márgenes y la serie de escalas de hoja ISO 5455. Los campos nuevos están DECLARADOS
/// sin consumidor (los planners siguen con sus constantes) — este bloque fija el CONTRATO de la
/// norma, no su consumo.
/// </summary>
internal static class DraftingStandardsTests
{
    public static void Run()
    {
        var une = DraftingStandards.Une;

        if (une.DetailScales.Count != 4 || une.DetailScales[0] != 5.0 || !une.DetailScales.Contains(1.0))
            throw new Exception("UNE debía exponer las escalas de detalle ISO 5455 {5, 3, 2, 1}.");

        if (une.DimensionTextHeightMm != 3.5 || une.NoteTextHeightMm != 5.0)
            throw new Exception("UNE debía exponer la tipografía ISO 3098 (cota 3,5 mm; notas 5 mm).");
        if (une.NoteTextHeightMm <= une.DimensionTextHeightMm)
            throw new Exception("Las notas debían ir un escalón por encima del texto de cota.");

        if (une.MinDimensionSpacingMm != 7.0 || une.OuterMarginMm != 10.0)
            throw new Exception("UNE debía exponer separación de líneas 7 mm (ISO 129-1) y margen 10 mm.");

        if (!une.SheetScales.Contains(1.0))
            throw new Exception("Las escalas de hoja debían incluir 1:1.");
        for (var i = 1; i < une.SheetScales.Count; i++)
            if (une.SheetScales[i] >= une.SheetScales[i - 1])
                throw new Exception("Las escalas de hoja debían venir de mayor a menor preferencia.");

        if (DraftingStandards.Current.SheetScales.Count == 0 || DraftingStandards.Current.DetailScales.Count == 0)
            throw new Exception("La norma ACTIVA debía exponer escalas de hoja y de detalle.");

        Console.WriteLine("Pruebas de DraftingStandards: OK");
    }
}
