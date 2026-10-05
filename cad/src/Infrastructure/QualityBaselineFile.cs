using System.Text;
using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Infrastructure;

/// <summary>
/// E/S del BANCO DE PRUEBAS (plan de evolución §14, 42ª tanda): crea el CSV de indicadores
/// esperados a partir de una corrida de REFERENCIA y valida cualquier corrida posterior contra
/// él ("mantener o mejorar"). La lógica de comparación es de Core (<see cref="QualityBaseline"/>,
/// con tests); aquí solo viven el escaneo de carpetas y la lectura/escritura del fichero.
/// No toca Inventor: sirve para corridas históricas (modos <c>--banco*</c> de la App).
/// </summary>
public class QualityBaselineFile
{
    private readonly Action<string> _log;

    public QualityBaselineFile(Action<string>? log = null)
    {
        _log = log ?? (_ => { });
    }

    /// <summary>
    /// Crea (o reescribe) el banco a partir de la corrida de referencia. Devuelve la ruta
    /// escrita, o null si la carpeta no contiene quality reports.
    /// </summary>
    public string? Create(string runFolder, string baselinePath)
    {
        var entries = QualityRunReader.Read(runFolder, _log);
        if (entries.Count == 0)
        {
            _log($"[Banco] Ningún quality report bajo '{runFolder}' — no se crea el banco.");
            return null;
        }

        // BOM UTF-8 como el resto de CSV del proyecto (abrir directo en Excel español).
        File.WriteAllText(baselinePath, QualityBaseline.BuildCsv(entries),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        _log($"[Banco] {entries.Count} planos esperados → {baselinePath} (referencia: {Path.GetFileName(runFolder)}).");
        return baselinePath;
    }

    /// <summary>
    /// Valida una corrida contra el banco. Devuelve null si el banco no existe o la corrida no
    /// contiene quality reports (error de uso, no regresión).
    /// </summary>
    public BaselineComparison? Validate(string runFolder, string baselinePath)
    {
        if (!File.Exists(baselinePath))
        {
            _log($"[Banco] No existe el banco '{baselinePath}' — créalo con --banco-crear <corrida de referencia>.");
            return null;
        }

        var baseline = QualityBaseline.ParseCsv(File.ReadAllText(baselinePath));
        var entries = QualityRunReader.Read(runFolder, _log);
        if (entries.Count == 0)
        {
            _log($"[Banco] Ningún quality report bajo '{runFolder}' — nada que validar.");
            return null;
        }

        return QualityBaseline.Compare(baseline, entries);
    }
}
