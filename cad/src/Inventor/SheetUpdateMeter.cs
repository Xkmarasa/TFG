using System.Diagnostics;
using Inventor;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Contador global de <c>sheet.Update()</c> — la llamada COM más cara de la automatización de
/// planos (re-renderiza la hoja entera). Instrumentado en la 32ª tanda tras el hallazgo del
/// profiler (#10): el "medio" de la escalada (~1150–1800 ms/pieza) domina el tiempo, y estos
/// updates son el principal sospechoso (1 por vuelta + QA + RescueOutOfSheetTexts hasta 3 +
/// ResolveFinalTableOverlaps hasta 3 + sondeo de chapa). Se resetea al principio de cada Build y
/// su total se registra en la línea del profiler, para SABER —antes de optimizar— cuánto pesan.
///
/// Estático porque la generación es de un hilo por instancia de Inventor y <c>sheet.Update()</c>
/// se llama desde muchas capas (DrawingLayoutHelpers, QA, builders) sin un punto común: un medidor
/// estático evita threadear un contador por toda esa superficie. No es thread-safe, y no necesita
/// serlo.
/// </summary>
internal static class SheetUpdateMeter
{
    private static int _count;
    private static double _ms;

    public static void Reset()
    {
        _count = 0;
        _ms = 0;
    }

    /// <summary>Ejecuta <c>sheet.Update()</c> cronometrándolo. Las excepciones se propagan: cada
    /// llamador conserva su propio try/catch tal cual estaba (anti-cambio-de-comportamiento).</summary>
    public static void Update(Sheet sheet)
    {
        var sw = Stopwatch.StartNew();
        try { sheet.Update(); }
        finally { _ms += sw.Elapsed.TotalMilliseconds; _count++; }
    }

    public static (int Count, double Ms) Snapshot() => (_count, _ms);
}
