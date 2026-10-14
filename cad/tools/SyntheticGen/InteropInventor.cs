using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Microsoft.Win32;

namespace SyntheticGen;

/// <summary>
/// El producto no distribuye la biblioteca de interoperabilidad de Autodesk (tarea P2, E-088). Dentro de Inventor, el
/// complemento usa la que ya carga Inventor; la consola, si no la tiene al lado, la carga de la instalación de Inventor del
/// equipo: la carpeta del ejecutable que registra Inventor.Application (así sirve para cualquier versión instalada) o, si
/// no se puede leer el registro, la de Inventor 2027.
/// </summary>
static class InteropInventor
{
    const string Nombre = "Autodesk.Inventor.Interop";
    const string ClaveCom = @"CLSID\{B6B5DC40-96E3-11D2-B774-0060B0F159EF}\LocalServer32";   // Inventor.Application

    [ModuleInitializer]
    internal static void Registrar() => AssemblyLoadContext.Default.Resolving += Resolver;

    static Assembly? Resolver(AssemblyLoadContext contexto, AssemblyName nombre)
    {
        if (nombre.Name != Nombre) return null;
        foreach (var ruta in Candidatas())
            if (System.IO.File.Exists(ruta)) return contexto.LoadFromAssemblyPath(ruta);
        return null;
    }

    static IEnumerable<string> Candidatas()
    {
        var bins = new List<string>();
        if (CarpetaRegistrada() is { } bin) bins.Add(bin);
        bins.Add(@"C:\Program Files\Autodesk\Inventor 2027\Bin");
        foreach (var b in bins)
        {
            yield return System.IO.Path.Combine(b, "Public Assemblies", Nombre + ".dll");
            yield return System.IO.Path.Combine(b, Nombre + ".dll");
        }
    }

    /// <summary>Carpeta de Inventor.exe según el registro COM («C:\…\Bin\Inventor.exe /Automation», con o sin comillas).</summary>
    internal static string? CarpetaRegistrada()
    {
        try
        {
            using var k = Registry.ClassesRoot.OpenSubKey(ClaveCom);
            return CarpetaDe(k?.GetValue(null) as string);
        }
        catch { return null; }
    }

    internal static string? CarpetaDe(string? orden)
    {
        if (string.IsNullOrWhiteSpace(orden)) return null;
        var s = orden.Trim();
        string exe;
        if (s.StartsWith('"')) { var fin = s.IndexOf('"', 1); exe = fin > 0 ? s[1..fin] : s.Trim('"'); }
        else { var i = s.IndexOf(".exe", StringComparison.OrdinalIgnoreCase); exe = i > 0 ? s[..(i + 4)] : s; }
        return System.IO.Path.GetDirectoryName(exe);
    }
}
