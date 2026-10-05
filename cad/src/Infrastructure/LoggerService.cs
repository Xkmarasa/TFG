using InventorDrawingAutomation.Core.Interfaces;

namespace InventorDrawingAutomation.Infrastructure;

/// <summary>
/// Logger a consola + uno o VARIOS ficheros (mejora 36ª tanda): además del histórico global
/// (<c>logs/app.log</c>), cada corrida escribe su propio <c>corrida.log</c> DENTRO de su carpeta
/// de salida — así el log viaja con los planos que produjo y el comparador de corridas
/// (<c>tools/Comparar-Corridas.ps1</c>) puede contrastar las líneas clave entre dos corridas sin
/// trocear el histórico compartido.
/// </summary>
public class LoggerService : ILoggerService
{
    private readonly string[] _logFilePaths;

    public LoggerService(params string[] logFilePaths)
    {
        _logFilePaths = logFilePaths;
        foreach (var path in _logFilePaths)
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    }

    public void Info(string message) => Write("INFO", message);

    public void Warn(string message) => Write("WARN", message);

    public void Error(string message) => Write("ERROR", message);

    private void Write(string level, string message)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";
        Console.WriteLine(line);
        foreach (var path in _logFilePaths)
        {
            // Un destino que falle (disco lleno, carpeta borrada a mitad de corrida) no debe
            // tumbar la generación ni silenciar los demás destinos.
            try { File.AppendAllText(path, line + Environment.NewLine); }
            catch { }
        }
    }
}
