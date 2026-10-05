using InventorDrawingAutomation.Core.DocMining;
using UglyToad.PdfPig;

namespace InventorDrawingAutomation.Infrastructure;

/// <summary>
/// PDF VECTOR READER (PDME F5, 87ª-septdecies): la ÚNICA frontera con PdfPig (MIT, managed) —
/// convierte un PDF vectorial al modelo neutro de Core (<see cref="PdfPageContent"/>), igual que
/// SnapshotReader con COM. El texto viaja como UN item por página (el analizador solo consume el
/// contenido; la posición fina solo importa en las LÍNEAS). Los paths se leen por acceso DINÁMICO
/// (la API de paths de PdfPig es experimental y cambia entre versiones — un cambio de paquete no
/// debe romper la compilación; sin paths legibles, el plano queda sin líneas: sin señal, no se
/// inventa). Los PDF escaneados devuelven páginas vacías.
/// </summary>
public static class PdfVectorReader
{
    public static IReadOnlyList<PdfPageContent> Read(string path)
    {
        var pages = new List<PdfPageContent>();
        using var doc = PdfDocument.Open(path);
        foreach (var page in doc.GetPages())
        {
            var texts = new List<PdfTextItem>();
            if (!string.IsNullOrWhiteSpace(page.Text))
                texts.Add(new PdfTextItem(page.Text, 0, 0));

            var lines = new List<PdfLineItem>();
            try
            {
                dynamic access = page.ExperimentalAccess;
                foreach (var p in access.Paths)
                    foreach (var cmd in ((dynamic)p).Commands)
                        if (((object)cmd).GetType().Name == "Line")
                        {
                            dynamic l = cmd;
                            lines.Add(new PdfLineItem(
                                (double)l.From.X, (double)l.From.Y, (double)l.To.X, (double)l.To.Y));
                        }
            }
            catch
            {
                // API de paths no disponible en esta versión del paquete → plano sin líneas
                // (el análisis vectorial devolverá 0 vistas/cajetín; el TEXTO sigue valiendo).
            }
            pages.Add(new PdfPageContent(page.Width, page.Height, texts, lines));
        }
        return pages;
    }

    /// <summary>Solo el texto plano (para memorias): concatena el texto de todas las páginas.</summary>
    public static string ReadText(string path)
    {
        using var doc = PdfDocument.Open(path);
        return string.Join("\n", doc.GetPages().Select(p => p.Text));
    }
}
