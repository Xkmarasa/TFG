using System.Text;
using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Infrastructure;

/// <summary>
/// Informe AGREGADO de una corrida (mejora 36ª tanda, petición del flujo de revisión): escanea
/// los <c>*.quality.txt</c> de la carpeta de salida y escribe <c>Resumen_Corrida.html</c> (para
/// revisar en pantalla, peor score primero) y <c>Resumen_Corrida.csv</c> (';' + BOM UTF-8 para
/// abrir directo en Excel español). Vive en Infrastructure porque hace E/S; el parseo y el orden
/// de revisión son de Core (<see cref="QualityReportText"/>, con tests). No toca Inventor: sirve
/// igual para corridas históricas (modo <c>--resumen</c> de la App).
/// </summary>
public class QualityRunSummaryWriter
{
    private readonly Action<string> _log;

    public QualityRunSummaryWriter(Action<string>? log = null)
    {
        _log = log ?? (_ => { });
    }

    /// <summary>
    /// Genera el resumen de la carpeta de corrida. Devuelve las rutas escritas, o null si la
    /// carpeta no contiene ningún quality report (no es una corrida generada).
    /// </summary>
    public (string HtmlPath, string CsvPath)? Write(string runFolder)
    {
        var entries = QualityRunReader.Read(runFolder, _log);
        if (entries.Count == 0)
        {
            _log($"[Resumen] Ningún quality report parseable bajo '{runFolder}' — no se genera resumen.");
            return null;
        }

        var ordered = QualityReportText.OrderForReview(entries);

        var csvPath = Path.Combine(runFolder, "Resumen_Corrida.csv");
        File.WriteAllText(csvPath, BuildCsv(ordered), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        var htmlPath = Path.Combine(runFolder, "Resumen_Corrida.html");
        File.WriteAllText(htmlPath, BuildHtml(runFolder, ordered), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        _log($"[Resumen] {ordered.Count} planos resumidos → {htmlPath} (+ CSV). " +
             $"Media {ordered.Average(e => e.Score):F1}, con errores: {ordered.Count(e => e.ErrorCount > 0)}.");
        return (htmlPath, csvPath);
    }

    private static string BuildCsv(IReadOnlyList<QualitySummaryEntry> ordered)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Score;Errores;Warnings;Plano;Categorías error;Categorías warning;Ruta");
        foreach (var e in ordered)
        {
            sb.AppendLine(string.Join(';',
                e.Score,
                e.ErrorCount,
                e.WarningCount,
                CsvField(e.DrawingName),
                CsvField(string.Join(", ", e.ErrorCategories)),
                CsvField(string.Join(", ", e.WarningCategories)),
                CsvField(e.RelativePath)));
        }
        return sb.ToString();
    }

    private static string CsvField(string value) =>
        value.Contains(';') || value.Contains('"')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;

    private static string BuildHtml(string runFolder, IReadOnlyList<QualitySummaryEntry> ordered)
    {
        var runName = Path.GetFileName(runFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var withErrors = ordered.Count(e => e.ErrorCount > 0);
        var average = ordered.Average(e => e.Score);

        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"es\"><head><meta charset=\"utf-8\">");
        sb.AppendLine($"<title>Resumen de corrida {Html(runName)}</title>");
        sb.AppendLine("""
            <style>
              body { font-family: Segoe UI, sans-serif; margin: 1.5em; color: #222; }
              h1 { font-size: 1.3em; } .meta { color: #555; margin-bottom: 1em; }
              table { border-collapse: collapse; width: 100%; }
              th, td { border: 1px solid #ccc; padding: 4px 8px; text-align: left; font-size: 0.92em; }
              th { background: #f0f0f0; position: sticky; top: 0; }
              td.num { text-align: right; font-variant-numeric: tabular-nums; }
              tr.bad  td { background: #fde8e8; }
              tr.warn td { background: #fdf6e0; }
              a { color: #0b62a4; text-decoration: none; } a:hover { text-decoration: underline; }
              .cat { color: #7a3b00; }
            </style>
            """);
        sb.AppendLine("</head><body>");
        sb.AppendLine($"<h1>Resumen de corrida <code>{Html(runName)}</code></h1>");
        sb.AppendLine($"<p class=\"meta\">{ordered.Count} planos · score medio {average:F1} · " +
                      $"{withErrors} con errores · ordenado de peor a mejor (revisar de arriba abajo).</p>");
        sb.AppendLine("<table><tr><th>Score</th><th>Plano</th><th>Errores</th><th>Warnings</th>" +
                      "<th>Categorías (error / warning)</th><th>Informe</th></tr>");

        foreach (var e in ordered)
        {
            var css = e.ErrorCount > 0 || e.Score < 80 ? "bad"
                    : e.WarningCount > 0 || e.Score < 95 ? "warn"
                    : "";
            var categories = string.Join(", ", e.ErrorCategories);
            var warnCategories = string.Join(", ", e.WarningCategories);
            var both = categories.Length > 0 && warnCategories.Length > 0
                ? $"{categories} / {warnCategories}"
                : categories + warnCategories;
            var href = e.RelativePath.Replace(Path.DirectorySeparatorChar, '/');

            sb.AppendLine($"<tr class=\"{css}\"><td class=\"num\">{e.Score}</td>" +
                          $"<td>{Html(e.DrawingName)}</td>" +
                          $"<td class=\"num\">{e.ErrorCount}</td><td class=\"num\">{e.WarningCount}</td>" +
                          $"<td class=\"cat\">{Html(both)}</td>" +
                          $"<td><a href=\"{Html(href)}\">quality.txt</a></td></tr>");
        }

        sb.AppendLine("</table></body></html>");
        return sb.ToString();
    }

    private static string Html(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}
