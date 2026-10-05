using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Infrastructure;

/// <summary>
/// Lector de los quality reports (<c>*.quality.txt</c>) de una carpeta de corrida ya generada.
/// Extraído de <see cref="QualityRunSummaryWriter"/> (42ª tanda) para reutilizarlo también en el
/// banco de pruebas (<see cref="QualityBaselineFile"/>): el escaneo/lectura es Infrastructure,
/// el parseo es de Core (<see cref="QualityReportText"/>). No toca Inventor.
/// </summary>
public static class QualityRunReader
{
    /// <summary>
    /// Lee y parsea todos los quality reports bajo la carpeta de corrida. Un fichero ilegible o
    /// con formato ajeno se omite (con aviso): no debe tumbar el informe entero.
    /// </summary>
    public static IReadOnlyList<QualitySummaryEntry> Read(string runFolder, Action<string>? log = null)
    {
        var warn = log ?? (_ => { });
        var entries = new List<QualitySummaryEntry>();

        foreach (var file in Directory.GetFiles(runFolder, "*.quality.txt", SearchOption.AllDirectories))
        {
            try
            {
                var relative = Path.GetRelativePath(runFolder, file);
                if (QualityReportText.Parse(relative, File.ReadAllText(file)) is QualitySummaryEntry entry)
                    entries.Add(entry);
                else
                    warn($"[Calidad] '{relative}' no tiene formato de quality report — se omite.");
            }
            catch (Exception ex)
            {
                warn($"[Calidad] No se pudo leer '{file}': {ex.Message} — se omite.");
            }
        }

        return entries;
    }
}
