using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Infrastructure;

/// <summary>
/// E/S del fichero de PESOS de la función de coste (<c>calibracion-pesos.csv</c>, raíz del
/// repo): versionable como el banco — sus diffs documentan qué decidió primar el delineante. Si
/// no existe, se usan los pesos por defecto del dominio (y se avisa, para que crearlo sea un
/// paso consciente, no una sorpresa).
/// </summary>
public static class SimilarityWeightsFile
{
    public const string DefaultFileName = "calibracion-pesos.csv";

    public static SimilarityWeights LoadOrDefault(string path, Action<string>? log = null)
    {
        if (!File.Exists(path))
        {
            log?.Invoke($"[Calibración] Sin '{Path.GetFileName(path)}': se usan los pesos por defecto " +
                        "(crear el fichero con --calibracion-pesos-crear para personalizarlos).");
            return SimilarityWeights.Default;
        }
        return SimilarityWeights.ParseCsv(File.ReadAllText(path));
    }

    /// <summary>Escribe la plantilla con los pesos por defecto, para editarla a mano.</summary>
    public static void CreateTemplate(string path) =>
        File.WriteAllText(path, SimilarityWeights.Default.ToCsv());
}

/// <summary>
/// E/S de la BIBLIOTECA de referencias del delineante (<c>calibracion-referencias.csv</c>, raíz
/// del repo): el archivo de calibración único construido con <c>--referencias-crear</c> desde
/// los planos ya acotados a mano. Corrupto = fallo ALTO.
/// </summary>
public static class ReferenceLibraryFile
{
    public const string DefaultFileName = "calibracion-referencias.csv";

    public static ReferenceLibrary Load(string path) =>
        ReferenceLibrary.ParseCsv(File.ReadAllText(path));

    public static void Save(ReferenceLibrary library, string path) =>
        File.WriteAllText(path, library.ToCsv());
}

/// <summary>
/// E/S del fichero de PERFILES CALIBRADOS por familia (<c>calibracion-perfiles.csv</c>, raíz del
/// repo): la memoria persistente del <see cref="ProfileLearner"/> (Fase 7 — calibración
/// continua). Ausente = aprendiz vacío; corrupto = fallo ALTO (una calibración ilegible no debe
/// degradarse a "familia sin calibrar" en silencio).
/// </summary>
public static class CalibrationProfileFile
{
    public const string DefaultFileName = "calibracion-perfiles.csv";

    public static ProfileLearner Load(string path) =>
        File.Exists(path) ? ProfileLearner.ParseCsv(File.ReadAllText(path)) : new ProfileLearner();

    public static void Save(ProfileLearner learner, string path) =>
        File.WriteAllText(path, learner.ToCsv());
}
