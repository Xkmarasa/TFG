using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace InventorDrawingAutomation.Core.Quality;

/// <summary>Un artefacto de conocimiento con su huella: si cambia, la corrida ya no es comparable.</summary>
public sealed record ArtifactFingerprint(string Name, string? Sha256, long Bytes, bool Exists);

/// <summary>
/// PROCEDENCIA de una corrida (R4 de la auditoría 94ª; cierra **F-10 `REPRODUCIBILITY GAP`**).
/// Todo lo que hace falta para responder «¿con qué se generó esto?» sin inferirlo por fecha.
/// </summary>
public sealed record RunProvenance(
    string Run,
    string? GitCommit,
    string? GitBranch,
    bool GitDirty,
    IReadOnlyList<ArtifactFingerprint> Knowledge,
    IReadOnlyDictionary<string, string> Flags,
    IReadOnlyDictionary<string, string> Knobs,
    // ⚠️ RETROAJUSTADO: el metadato se escribió DESPUÉS, con `--procedencia`, sobre una corrida que
    // ya existía. Entonces el commit, los flags y los hashes son los del momento del SELLADO, NO los
    // que generaron la corrida. Sin este campo, sellar una corrida vieja fabricaría procedencia
    // FALSA — y este proyecto ya sabe lo que cuesta un dato plausible y equivocado (la legenda
    // permutada del digest costó una sesión entera).
    bool Retrofitted = false,
    string? Warning = null);

/// <summary>
/// Escribe `corrida.meta.json` junto al resumen. **Por qué existe** (AUDIT_12 §F-10): una corrida
/// dejaba sus planos, su score y sus decisiones, pero **no** el commit ni la huella de
/// `politicas.json` / `recetas-vistas-pke.json` / `calibracion-perfiles.csv` que la gobernaron —
/// reconstruir «con qué conocimiento se generó» exigía inferirlo por fecha.
///
/// El coste de no tenerlo se pagó en la propia 94ª: para poder afirmar que un refactor era neutro
/// hubo que re-extraer un plano y comparar hashes A MANO, porque nada en la corrida lo declaraba.
///
/// Es **aditivo puro**: escribe un fichero más y no toca ninguna decisión ⇒ no cambia la salida de
/// ningún plano y no necesita A/B. Todo fallo se traga (una corrida no puede morir por su metadato).
/// </summary>
public static class RunProvenanceWriter
{
    public const string FileName = "corrida.meta.json";

    /// <summary>SHA-256 en hex minúscula; null si el fichero no existe o no se puede leer.</summary>
    public static string? HashOf(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var sha = SHA256.Create();
            using var fs = File.OpenRead(path);
            return Convert.ToHexString(sha.ComputeHash(fs)).ToLowerInvariant();
        }
        catch { return null; }
    }

    public static ArtifactFingerprint Fingerprint(string root, string name)
    {
        var path = Path.Combine(root, name);
        var exists = File.Exists(path);
        long bytes = 0;
        try { if (exists) bytes = new FileInfo(path).Length; } catch { }
        return new ArtifactFingerprint(name, HashOf(path), bytes, exists);
    }

    /// <summary>Serializa la procedencia (indentado: su diff debe ser legible por un humano).</summary>
    public static string ToJson(RunProvenance p) =>
        JsonSerializer.Serialize(p, new JsonSerializerOptions { WriteIndented = true });

    /// <summary>
    /// Escribe el metadato en la carpeta de la corrida. Devuelve la ruta escrita, o null si no se
    /// pudo (nunca lanza: el metadato no puede tumbar una corrida que sí terminó).
    /// </summary>
    public static string? Write(string runFolder, RunProvenance provenance)
    {
        try
        {
            var path = Path.Combine(runFolder, FileName);
            File.WriteAllText(path, ToJson(provenance), Encoding.UTF8);
            return path;
        }
        catch { return null; }
    }

    /// <summary>Los tres artefactos que GOBIERNAN una corrida (los que, al cambiar, la hacen otra).</summary>
    public static readonly IReadOnlyList<string> KnowledgeArtifacts = new[]
    {
        "politicas.json",
        "recetas-vistas-pke.json",
        "calibracion-perfiles.csv",
        "banco-pruebas.csv",
        "banco-behaviour.csv",
    };
}
