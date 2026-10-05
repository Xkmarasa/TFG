using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Infrastructure;

/// <summary>
/// E/S de la BASE DE CONOCIMIENTO (<c>conocimiento.csv</c>, raíz del repo — plan_evolucion3
/// F1 v1): appendea una fila por plano de la corrida (cabecera solo al crear el fichero).
/// Acumulativo a propósito: es la memoria permanente de casos reales. Las corridas de
/// auto-calibración NO deben appendear (exploración ≠ experiencia; lo decide el llamador).
/// </summary>
public static class KnowledgeBaseFile
{
    public const string DefaultFileName = "conocimiento.csv";

    /// <summary>Appendea la corrida a la base. Devuelve cuántos planos registró (0 si la
    /// carpeta no tiene informes de calidad). Un fallo de E/S se degrada a aviso: el
    /// conocimiento nunca tumba una corrida buena.</summary>
    public static int Append(string runFolder, string knowledgePath, string fecha, Action<string>? log = null)
    {
        try
        {
            var entries = QualityRunReader.Read(runFolder, log);
            if (entries.Count == 0) return 0;

            var corrida = Path.GetFileName(runFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var rows = KnowledgeBase.BuildRows(fecha, corrida, entries);

            if (!File.Exists(knowledgePath))
                File.WriteAllText(knowledgePath, KnowledgeBase.CsvHeader + Environment.NewLine + rows);
            else
                File.AppendAllText(knowledgePath, rows);

            log?.Invoke($"[Conocimiento] {entries.Count} plano(s) de '{corrida}' appendeados a '{Path.GetFileName(knowledgePath)}'.");
            return entries.Count;
        }
        catch (Exception ex)
        {
            log?.Invoke($"[Conocimiento] No se pudo appendear la corrida a la base: {ex.Message}");
            return 0;
        }
    }
}
