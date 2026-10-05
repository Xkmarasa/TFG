using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del DocumentSetEngine (plan_ev.md Fase 3, 72ª): documento primario por tipo +
/// Inspección si hay cotas toleradas; los tipos por propósito (montaje/comercial) NO se deciden
/// aquí (sin señal). Puro y determinista.
/// </summary>
internal static class DocumentSetEngineTests
{
    public static void Run()
    {
        Primario_por_tipo();
        Chapa_da_documento_de_chapa();
        Toleradas_anaden_inspeccion();

        Console.WriteLine("Pruebas del DocumentSetEngine (plan_ev Fase 3): OK");
    }

    private static void Primario_por_tipo()
    {
        var pieza = DocumentSetEngine.Recommend(ComponentType.MachinedPart, false,
            new[] { new DimensionMetadata("100", DimensionClassification.Manufacturing) });
        if (pieza.Primary != PlaneDocumentKind.Part || pieza.Additional.Count != 0)
            throw new Exception("Una pieza mecanizada sin toleradas debía dar solo el plano de pieza.");

        var conjunto = DocumentSetEngine.Recommend(ComponentType.Assembly, false,
            Array.Empty<DimensionMetadata>());
        if (conjunto.Primary != PlaneDocumentKind.Assembly)
            throw new Exception("Un conjunto debía dar el plano de conjunto como primario.");
    }

    private static void Chapa_da_documento_de_chapa()
    {
        var chapa = DocumentSetEngine.Recommend(ComponentType.SheetMetal, isSheetMetal: true,
            new[] { new DimensionMetadata("50", DimensionClassification.Manufacturing) });
        if (chapa.Primary != PlaneDocumentKind.SheetMetal)
            throw new Exception("Una chapa debía dar el documento de chapa como primario.");
    }

    private static void Toleradas_anaden_inspeccion()
    {
        var conTolerancia = DocumentSetEngine.Recommend(ComponentType.MachinedPart, false,
            new[]
            {
                new DimensionMetadata("100", DimensionClassification.Manufacturing),
                new DimensionMetadata("30 H7", DimensionClassification.Manufacturing, new[] { "tolerancia" }),
            });
        if (!conTolerancia.Additional.Contains(PlaneDocumentKind.Inspection))
            throw new Exception("Una pieza con cotas toleradas debía recomendar además un plano de inspección.");
        if (!conTolerancia.Summary().Contains("Inspection"))
            throw new Exception("El resumen debía incluir Inspection.");

        // Un conjunto con toleradas NO añade inspección de pieza (su inspección es de otro nivel).
        var conjunto = DocumentSetEngine.Recommend(ComponentType.Assembly, false,
            new[] { new DimensionMetadata("30 H7", DimensionClassification.Assembly, new[] { "tolerancia" }) });
        if (conjunto.Additional.Contains(PlaneDocumentKind.Inspection))
            throw new Exception("Un conjunto no debía añadir inspección de pieza.");
    }
}
