using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Infrastructure;

/// <summary>
/// E/S de los vectores de características (<c>*.features.csv</c>): guardar el de un plano, leer
/// el de una referencia y escanear una carpeta entera (corrida o biblioteca de referencias). El
/// parseo es de Core (<see cref="FeatureVector.ParseCsv"/>); aquí solo disco — mismo reparto que
/// QualityRunReader. Un fichero ilegible se omite CON aviso: no debe tumbar una comparación de
/// corrida entera, pero tampoco desaparecer en silencio.
/// </summary>
public static class FeatureVectorFile
{
    public const string Extension = ".features.csv";

    public static void Save(FeatureVector vector, string path) =>
        File.WriteAllText(path, vector.ToCsv());

    public static FeatureVector Load(string path) => FeatureVector.ParseCsv(File.ReadAllText(path));

    /// <summary>
    /// Todos los vectores bajo la carpeta, con el NOMBRE DE PLANO como clave: el fichero
    /// <c>P010.idw.features.csv</c> se registra como <c>P010.idw</c> — la misma identidad que usa
    /// el banco de pruebas (DrawingName), para poder casar corrida ↔ referencia por nombre.
    /// </summary>
    public static IReadOnlyList<(string DrawingName, FeatureVector Vector)> LoadFolder(
        string folder, Action<string>? log = null)
    {
        var warn = log ?? (_ => { });
        var vectors = new List<(string, FeatureVector)>();

        foreach (var file in Directory.GetFiles(folder, "*" + Extension, SearchOption.AllDirectories)
                     .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var name = Path.GetFileName(file);
                name = name[..^Extension.Length];
                vectors.Add((name, Load(file)));
            }
            catch (Exception ex)
            {
                warn($"[Features] No se pudo leer '{file}': {ex.Message} — se omite.");
            }
        }
        return vectors;
    }
}
