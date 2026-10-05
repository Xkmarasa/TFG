namespace InventorDrawingAutomation.Core;

/// <summary>
/// Resuelve la raíz del repositorio (donde vive output/ y logs/) subiendo desde la carpeta
/// del ejecutable hasta encontrar el .sln, en vez de depender de una ruta de usuario
/// hardcodeada (App y Desktop compilan a subcarpetas distintas de bin/, pero ambas cuelgan
/// del mismo repo).
/// </summary>
public static class RepoPaths
{
    private const string SolutionFileName = "InventorDrawingAutomation.sln";

    public static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, SolutionFileName)))
            dir = dir.Parent;

        return dir?.FullName ?? AppContext.BaseDirectory;
    }
}
