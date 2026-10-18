namespace SyntheticGen;

/// <summary>
/// Elección de la plantilla métrica ISO (P6, E-097), sin depender de Inventor para poder probarla. Por orden:
/// <list type="number">
/// <item>la fija (Inventor 2027 en inglés), si existe;</item>
/// <item>la del mismo nombre en la carpeta de la que da la instalación (otra versión con las mismas plantillas);</item>
/// <item>la de la instalación con la extensión de la fija: para los dibujos, Inventor 2027 da «ISO.dwg» y aquí se busca
/// «ISO.idw», porque crear un DWG desde la API llegó a colgar Inventor (E-089);</item>
/// <item>si no, un error claro. Nunca se usa una plantilla de otro tipo de archivo que la fija.</item>
/// </list>
/// </summary>
public static class Plantillas
{
    public static string Elegir(string fija, Func<string, bool> existe, Func<string?> deLaInstalacion)
    {
        if (existe(fija)) return fija;
        string? r = null;
        try { r = deLaInstalacion(); } catch { }
        if (!string.IsNullOrEmpty(r))
        {
            var carpeta = Path.GetDirectoryName(r) ?? "";
            foreach (var c in new[] { Path.Combine(carpeta, Path.GetFileName(fija)), Path.ChangeExtension(r, Path.GetExtension(fija)) })
                if (existe(c)) return c;
        }
        throw new InvalidOperationException($"No se encuentra la plantilla métrica ISO de Inventor (ni {fija} ni una {Path.GetExtension(fija)} de la instalación).");
    }
}
