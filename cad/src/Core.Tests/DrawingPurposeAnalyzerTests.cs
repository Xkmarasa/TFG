using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del Drawing Purpose Analyzer (v4 F1, activado en la 73ª; concepto corregido en la
/// 93ª): un .ipt solo es Comercial si su CLASIFICACIÓN dice pieza comprada
/// (Commercial/StandardPart) — la fabricada va al propósito del flujo. .iam → Montaje;
/// apagado o extensión desconocida → el propósito por defecto.
/// </summary>
internal static class DrawingPurposeAnalyzerTests
{
    public static void Run()
    {
        var saved = DrawingPurposeAnalyzer.Enabled;
        try
        {
            DrawingPurposeAnalyzer.Enabled = true;

            // El caso que motivó la corrección (93ª): `cartridge seat.ipt` es MachinedPart y el
            // analizador la etiquetaba Comercial solo por ser .ipt. Fabricada → propósito del flujo.
            if (DrawingPurposeAnalyzer.Resolve(@"C:\x\cartridge seat.ipt", ComponentType.MachinedPart, PlaneDocumentKind.Part) != PlaneDocumentKind.Part)
                throw new Exception("Una pieza FABRICADA (.ipt MachinedPart) debía ir al propósito del flujo, no a Comercial.");
            if (DrawingPurposeAnalyzer.Resolve(@"C:\x\chapa.ipt", ComponentType.SheetMetal, PlaneDocumentKind.Part) != PlaneDocumentKind.Part)
                throw new Exception("La chapa es pieza fabricada: no debía resolverse como Comercial.");

            // Piezas COMPRADAS: estas sí son comerciales.
            if (DrawingPurposeAnalyzer.Resolve(@"C:\x\rodamiento.ipt", ComponentType.Commercial, PlaneDocumentKind.Part) != PlaneDocumentKind.Commercial)
                throw new Exception("Una pieza clasificada Commercial debía resolverse como Comercial.");
            if (DrawingPurposeAnalyzer.Resolve(@"C:\x\tornillo M6.ipt", ComponentType.StandardPart, PlaneDocumentKind.Part) != PlaneDocumentKind.Commercial)
                throw new Exception("Una pieza estándar (tornillería) debía resolverse como Comercial.");

            // Clasificación desconocida → fabricada (no se inventa que algo es comprado).
            if (DrawingPurposeAnalyzer.Resolve(@"C:\x\P010.ipt", ComponentType.Unknown, PlaneDocumentKind.Part) != PlaneDocumentKind.Part)
                throw new Exception("Con clasificación desconocida debía tratarse como fabricada.");

            // .iam → Montaje (sin cambios desde la 73ª); extensión insensible a mayúsculas.
            if (DrawingPurposeAnalyzer.Resolve(@"C:\x\Conjunto.iam", ComponentType.Assembly, PlaneDocumentKind.Structure) != PlaneDocumentKind.Mounting)
                throw new Exception("Un .iam debía resolverse como Montaje.");
            if (DrawingPurposeAnalyzer.Resolve(@"C:\x\comprada.IPT", ComponentType.Commercial, PlaneDocumentKind.Part) != PlaneDocumentKind.Commercial)
                throw new Exception("La extensión debía ser insensible a mayúsculas.");

            // Extensión desconocida → fallback.
            if (DrawingPurposeAnalyzer.Resolve(@"C:\x\algo.dwg", ComponentType.MachinedPart, PlaneDocumentKind.Part) != PlaneDocumentKind.Part)
                throw new Exception("Una extensión no mapeada debía devolver el fallback.");

            // Apagado → siempre el fallback, aunque sea pieza comprada.
            DrawingPurposeAnalyzer.Enabled = false;
            if (DrawingPurposeAnalyzer.Resolve(@"C:\x\rodamiento.ipt", ComponentType.Commercial, PlaneDocumentKind.Part) != PlaneDocumentKind.Part)
                throw new Exception("Con el analizador apagado, debía devolver el fallback.");
        }
        finally
        {
            DrawingPurposeAnalyzer.Enabled = saved;
        }

        Console.WriteLine("Pruebas del Drawing Purpose Analyzer (73ª, concepto corregido 93ª): OK");
    }
}
