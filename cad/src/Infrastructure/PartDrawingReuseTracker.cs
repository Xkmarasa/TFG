using InventorDrawingAutomation.Core.Interfaces;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Infrastructure;

/// <summary>
/// Implementación de <see cref="IPartDrawingReuseTracker"/> basada en copiar los ficheros de
/// salida ya generados (.idw/.pdf/.dwg) en vez de volver a abrir Inventor. Vive en Infrastructure
/// porque hace E/S real (<see cref="File.Copy"/>) — la regla de qué cuenta como "misma pieza"
/// (<see cref="PartSignature"/>) es de Core y no depende de Inventor.
///
/// El registro vive durante toda la ejecución (una instancia por proceso de generación), así que
/// la reutilización funciona entre estructuras distintas del mismo ensamblaje, no solo dentro de
/// una — el mismo principio que la reutilización de planos de subensamblajes repetidos (ver skill
/// Assembly Hierarchy, "Reutilización"), aplicado ahora también a piezas.
/// </summary>
public class PartDrawingReuseTracker : IPartDrawingReuseTracker
{
    private readonly Dictionary<PartSignature, ReusableOutput> _generated = new();
    private readonly Action<string> _log;
    private readonly double _toleranceMm;

    public PartDrawingReuseTracker(Action<string>? log = null, double toleranceMm = PartSignature.DefaultToleranceMm)
    {
        _log = log ?? (_ => { });
        _toleranceMm = toleranceMm;
    }

    public bool TryReuse(InventorComponentInfo component, DrawingJob job)
    {
        var signature = PartSignature.From(component, _toleranceMm);

        if (!_generated.TryGetValue(signature, out var source))
            return false;

        CopyIfExists(source.IdwPath, job.OutputIdwPath);
        CopyIfExists(source.PdfPath, job.OutputPdfPath);
        CopyIfExists(source.DwgPath, job.OutputDwgPath);

        _log($"[PartDrawingReuseTracker] '{component.FileName}' es idéntica a '{source.SourceFileName}' " +
             "(mismo tipo, material y medidas): se reutiliza su plano en vez de generarlo de nuevo.");

        return true;
    }

    public void Register(InventorComponentInfo component, DrawingJob job)
    {
        var signature = PartSignature.From(component, _toleranceMm);
        _generated.TryAdd(signature, new ReusableOutput(component.FileName, job.OutputIdwPath, job.OutputPdfPath, job.OutputDwgPath));
    }

    private static void CopyIfExists(string sourcePath, string destPath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || string.IsNullOrWhiteSpace(destPath)) return;
        if (!File.Exists(sourcePath)) return;

        var destDir = Path.GetDirectoryName(destPath);
        if (!string.IsNullOrEmpty(destDir))
            Directory.CreateDirectory(destDir);

        File.Copy(sourcePath, destPath, overwrite: true);
    }

    private sealed record ReusableOutput(string SourceFileName, string IdwPath, string PdfPath, string DwgPath);
}
