using System.Runtime.InteropServices;
using System.Text;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Algunos cuadros de diálogo de Inventor son ventanas nativas, no llamadas COM, así que
/// Application.SilentOperation no siempre los evita (p.ej. el aviso de "modelo de gráficos por
/// software" al arrancar, o a veces "Resolve Link" si salta antes de que el flag surta efecto).
/// Si nadie los cierra, la automatización se queda esperando indefinidamente. Este watcher
/// sondea las ventanas visibles y pulsa el botón adecuado en cuanto aparecen.
/// </summary>
internal static class InventorDialogWatcher
{
    private sealed record DialogRule(string Name, string[] TitleKeywords, string[] ButtonTextsByPreference);

    private static readonly DialogRule[] Rules =
    {
        // Aviso informativo: basta con aceptar. Se registra explícitamente cada vez que aparece
        // (a diferencia de antes, que lo cerraba en silencio) — es la señal directa de que
        // Inventor ha caído en renderizado por software en esta sesión/máquina, útil para
        // diagnosticar si sigue ocurriendo tras descartar la hipótesis de "VM sin GPU"
        // (ver CONTEXTO_PROYECTO.md, entrada de corrección 2026-07-06).
        new("software graphics", new[] { "software graphics", "gráficos por software", "graficos por software" },
            new[] { "OK", "Aceptar" }),

        // Referencia rota (p.ej. tornillería comercial sin ruta válida en este equipo): se
        // cancela/omite para que la pieza quede sin resolver en vez de bloquear la apertura.
        new("resolve link", new[] { "resolve link", "resolver vínculo", "resolver vinculo" },
            new[] { "Cancelar todo", "Cancel All", "Skip All", "Omitir todo", "Cancelar", "Cancel", "Saltar", "Skip" }),
    };

    private static Timer? _timer;
    private static Action<string>? _log;

    public static void Start(Action<string>? log = null)
    {
        _log = log;
        _timer ??= new Timer(_ => DismissIfPresent(), null, 0, 400);
    }

    public static void Stop()
    {
        _timer?.Dispose();
        _timer = null;
        _log = null;
    }

    private static void DismissIfPresent()
    {
        try
        {
            EnumWindows((hWnd, _) =>
            {
                if (!IsWindowVisible(hWnd))
                    return true;

                // El texto distintivo del cuadro de diálogo suele estar en un control hijo
                // (etiqueta del mensaje), no en el título de la ventana (que a menudo es solo
                // "Autodesk Inventor Professional"). Se busca en título + todos los descendientes.
                var childTexts = new List<string>();
                EnumChildWindows(hWnd, (hWndChild, _) =>
                {
                    childTexts.Add(GetText(hWndChild));
                    return true;
                }, IntPtr.Zero);

                var combinedText = string.Join(" | ", new[] { GetText(hWnd) }.Concat(childTexts));
                var rule = Rules.FirstOrDefault(r => r.TitleKeywords.Any(k => combinedText.Contains(k, StringComparison.OrdinalIgnoreCase)));

                if (rule != null)
                {
                    _log?.Invoke($"[InventorDialogWatcher] Diálogo detectado y cerrado: '{rule.Name}'.");
                    ClickFirstMatchingButton(hWnd, rule.ButtonTextsByPreference);
                }

                return true;
            }, IntPtr.Zero);
        }
        catch
        {
            // Si falla el sondeo de ventanas no debe tirar abajo la automatización de Inventor.
        }
    }

    private static void ClickFirstMatchingButton(IntPtr dialogHandle, string[] buttonTextsByPreference)
    {
        var buttons = new List<(IntPtr Handle, string Text)>();

        EnumChildWindows(dialogHandle, (hWndChild, _) =>
        {
            buttons.Add((hWndChild, GetText(hWndChild)));
            return true;
        }, IntPtr.Zero);

        foreach (var candidate in buttonTextsByPreference)
        {
            var match = buttons.FirstOrDefault(b => string.Equals(b.Text, candidate, StringComparison.OrdinalIgnoreCase));
            if (match.Handle != IntPtr.Zero)
            {
                SendMessage(match.Handle, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
                return;
            }
        }

        PostMessage(dialogHandle, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
    }

    private static string GetText(IntPtr hWnd)
    {
        var sb = new StringBuilder(256);
        GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private const uint BM_CLICK = 0x00F5;
    private const uint WM_CLOSE = 0x0010;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr hWndParent, EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
