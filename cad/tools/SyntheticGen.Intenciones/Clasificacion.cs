namespace SyntheticGen;

/// <summary>Clasificación de cada cota por prioridad (especificación §5) y por fuente de la regla (§91).</summary>
public static class Clasificacion
{
    /// <summary>P0 funcional (ajustes, interfaces de montaje, situación de taladros, roscas, chavetas, ranuras),
    /// P1 fabricación (resto de tamaños, espesores, radios, chaflanes, profundidades de cajera, generales),
    /// P3 informativa (rugosidad general). No se generan cotas P2 (sin GD&amp;T en el MVP).</summary>
    public static string Prioridad(string feature, string regla)
    {
        var f = feature.ToLowerInvariant(); var rg = regla;
        if (rg.StartsWith("R-G1")) return "P3";
        if (f.Contains("ajuste") || f.Contains("asiento") || rg.StartsWith("R-G2")) return "P0";
        if (rg.StartsWith("R-E6") || rg.StartsWith("R-E8") || rg.StartsWith("R-E9")) return "P0";                    // chavetero, rosca, ranura
        if (rg.StartsWith("R-B3") || rg.StartsWith("R-B4") || rg.StartsWith("R-B7")) return "P0";                    // agujero, patrón, cajeados
        if (rg.StartsWith("R-P3") || rg.StartsWith("R-P4") || rg.StartsWith("R-L3") || rg.StartsWith("R-C5")) return "P0";
        if (rg.StartsWith("R-P2") && (f.Contains("taladro") || f.Contains("agujero"))) return "P0";               // situación de taladros
        if (rg.StartsWith("R-L4") && f.Contains("taladro")) return "P0";
        return "P1";
    }

    public static bool UsaTabla(string norma, string regla, string tipo, string feature) =>
        norma.Contains("DIN") || norma.Contains("286") || norma.Contains("6410") || regla.StartsWith("R-G2")
        || (tipo == "nota" && feature.Contains("taladro")) || feature.Contains("ajuste");
}
