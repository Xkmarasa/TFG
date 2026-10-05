using System.Globalization;
using System.Reflection;
using InventorDrawingAutomation.Core;
using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.App;

/// <summary>
/// Recolector de la PROCEDENCIA de una corrida (R4 de la auditoría 94ª; cierra **F-10**).
/// La decisión de QUÉ es la procedencia y cómo se serializa vive en Core
/// (<see cref="RunProvenanceWriter"/>); aquí solo está el «cómo se consigue»: leer `git` y los
/// valores vigentes de flags y knobs.
///
/// **Por qué por REFLEXIÓN y no con una lista escrita a mano**: una lista a mano se queda obsoleta
/// en silencio, que es exactamente el fallo que persigue `tools\Flags-Obsoletos.ps1`. Y los tipos
/// del flujo (`DrawingLayoutHelpers`, `PartDimensionPipeline`) son **internal** a su ensamblado, así
/// que se localizan por nombre desde un tipo público del mismo (patrón que ya usa el proyecto para
/// hablar con la capa COM sin abrirla entera).
/// </summary>
internal static class RunProvenanceCollector
{
    /// <summary>Tipos cuyos `static` gobiernan la salida de una corrida.</summary>
    private static readonly string[] TiposDelFlujo =
    {
        "InventorDrawingAutomation.Inventor.DrawingLayoutHelpers",
        "InventorDrawingAutomation.Inventor.PartDimensionPipeline",
    };

    /// <param name="retrofitted">true cuando se sella una corrida que YA EXISTÍA (`--procedencia`):
    /// lo capturado es el estado de AHORA, no el que generó la corrida. Se marca en el fichero.</param>
    public static string? WriteFor(string runFolder, Action<string>? log = null, bool retrofitted = false)
    {
        var projectRoot = RepoPaths.FindRepoRoot();
        var commit = Git(projectRoot, "rev-parse HEAD");
        var provenance = new RunProvenance(
            Run: Path.GetFileName(runFolder.TrimEnd(Path.DirectorySeparatorChar)),
            GitCommit: commit,
            GitBranch: Git(projectRoot, "rev-parse --abbrev-ref HEAD"),
            GitDirty: !string.IsNullOrWhiteSpace(Git(projectRoot, "status --porcelain")),
            Knowledge: RunProvenanceWriter.KnowledgeArtifacts
                .Select(a => RunProvenanceWriter.Fingerprint(projectRoot, a)).ToList(),
            Flags: Statics(f => f.FieldType == typeof(bool)),
            Knobs: Statics(f => f.FieldType == typeof(int) || f.FieldType == typeof(double)),
            Retrofitted: retrofitted,
            Warning: retrofitted
                ? "RETROAJUSTADO: commit, flags, knobs y hashes son los del momento del SELLADO, " +
                  "NO los que generaron esta corrida. Vale como referencia aproximada; NO como prueba " +
                  "de con qué se generó."
                : null);

        var path = RunProvenanceWriter.Write(runFolder, provenance);
        if (path != null)
            log?.Invoke($"Procedencia de la corrida → {path} (commit " +
                        $"{(commit is { Length: >= 7 } c ? c[..7] : "desconocido")}" +
                        $"{(provenance.GitDirty ? ", árbol SUCIO" : "")}" +
                        $"{(retrofitted ? " — ⚠️ RETROAJUSTADO: es el estado de AHORA, no el de la corrida" : "")})");
        return path;
    }

    /// <summary>
    /// `git` por proceso, no por librería: ya está en la máquina y evita traer LibGit2 para tres
    /// cadenas. Todo fallo devuelve null — en una COPIA AISLADA sin `.git` (regla 50ª) esto no
    /// puede reventar la corrida, y el metadato dirá honestamente «commit desconocido».
    /// </summary>
    private static string? Git(string root, string arguments)
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var p = System.Diagnostics.Process.Start(psi);
            if (p == null) return null;
            var salida = p.StandardOutput.ReadToEnd();
            if (!p.WaitForExit(5000)) return null;   // un git colgado no bloquea el cierre
            return p.ExitCode == 0 ? salida.Trim() : null;
        }
        catch { return null; }
    }

    private static IReadOnlyDictionary<string, string> Statics(Func<FieldInfo, bool> filtro)
    {
        var resultado = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var tipos = new List<Type>();

        var asmInventor = typeof(InventorDrawingAutomation.Inventor.InventorConnector).Assembly;
        // 1) Los tipos que gobiernan la salida (internal: se localizan por nombre desde un tipo
        //    PÚBLICO del mismo ensamblado) — de aquí salen TODOS los knobs del binder.
        foreach (var nombre in TiposDelFlujo)
        {
            var t = asmInventor.GetType(nombre, throwOnError: false);
            if (t != null) tipos.Add(t);
        }
        // 2) Los jueces de Core, que gobiernan el VEREDICTO de la corrida.
        tipos.Add(typeof(QualityBaseline));
        tipos.Add(typeof(BehaviourBaseline));
        // 3) Y CUALQUIER otro tipo con interruptores `Enable*`/`Enforce*`: la primera versión
        //    capturaba 19 y `Flags-Obsoletos.ps1` contaba 25 — un metadato que declara «los flags»
        //    y trae cuatro quintos MIENTE POR OMISIÓN, que es peor que no traerlos.
        foreach (var asm in new[] { asmInventor, typeof(QualityBaseline).Assembly })
        {
            Type[] todos;
            try { todos = asm.GetTypes(); } catch { continue; }
            foreach (var t in todos)
            {
                if (tipos.Contains(t)) continue;
                try
                {
                    var tieneFlag = t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                        .Any(f => !f.IsLiteral && f.FieldType == typeof(bool) &&
                                  (f.Name.StartsWith("Enable", StringComparison.Ordinal) ||
                                   f.Name.StartsWith("Enforce", StringComparison.Ordinal)));
                    if (tieneFlag) tipos.Add(t);
                }
                catch { }
            }
        }

        foreach (var t in tipos)
        {
            FieldInfo[] campos;
            try { campos = t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); }
            catch { continue; }

            foreach (var f in campos)
            {
                if (f.IsLiteral || !filtro(f)) continue;
                try
                {
                    var v = f.GetValue(null);
                    if (v != null)
                        resultado[$"{t.Name}.{f.Name}"] =
                            Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
                }
                catch { }
            }
        }
        return resultado;
    }
}
