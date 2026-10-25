using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SyntheticGen;

/// <summary>
/// Norma técnica de los planos (E-118), separada del estilo de la empresa (<see cref="PerfilEstilo"/>). Recoge lo que no es
/// una preferencia: el sistema de normas, la proyección y las unidades, la edición de cada norma, los mínimos de
/// presentación y las tolerancias generales admitidas. El estilo puede elegir cualquier cosa por encima de estos mínimos;
/// nunca por debajo.
///
/// Solo hay normas ISO (UNE-EN ISO): un perfil que pida otro sistema (ASME), el tercer diedro u otras unidades se rechaza
/// al cargarlo, con un mensaje claro. No se implementan.
///
/// Un perfil de empresa puede declarar estos campos en un objeto «Normas»; si no lo hace, vale <see cref="Iso"/>. Los
/// perfiles anteriores, sin ese objeto, se cargan igual que antes.
///
/// El producto no garantiza la conformidad con las normas: el informe de justificación registra con qué normas y
/// ediciones se ha hecho cada plano, y la aprobación es de quien firma el cajetín.
/// </summary>
public sealed record PerfilNorma
{
    /// <summary>Versión de este perfil de norma (cambia cuando cambian los mínimos, las tolerancias o las ediciones).</summary>
    public const string Version = "1.0";

    /// <summary>Sistema de normas: solo «ISO».</summary>
    public string Sistema { get; init; } = "ISO";
    /// <summary>Método de proyección: solo el primer diedro (método E, UNE-EN ISO 5456-2).</summary>
    public string Proyeccion { get; init; } = "PrimerDiedro";
    /// <summary>Unidades de las cotas: solo milímetros.</summary>
    public string Unidades { get; init; } = "mm";
    /// <summary>Distancia mínima de la primera línea de cota a la arista (cm de papel; 10 mm, §12 de los criterios,
    /// UNE-EN ISO 129-1).</summary>
    public double PrimeraFilaMinCm { get; init; } = 1.0;
    /// <summary>Separación mínima entre líneas de cota paralelas (cm de papel; 7 mm, §12, UNE-EN ISO 129-1).</summary>
    public double PasoFilaMinCm { get; init; } = 0.7;
    /// <summary>Reglas de legibilidad que ningún estilo puede desactivar: R-G3 (ningún número sobre líneas u otros
    /// elementos).</summary>
    [JsonIgnore] public IReadOnlyList<string> ReglasObligatorias { get; } = new[] { "R-G3" };
    /// <summary>Clases de tolerancia general admitidas (UNE-EN 22768-1 / ISO 2768-1: fina, media, grosera y muy grosera).</summary>
    public IReadOnlyList<string> ClasesToleranciaGeneral { get; init; } = new[] { "f", "m", "c", "v" };

    public static readonly PerfilNorma Iso = new();

    /// <summary>Ediciones de las normas (docs/normativa/ediciones_normas.json, incrustado en la biblioteca).</summary>
    [JsonIgnore] public IReadOnlyList<EdicionNorma> Ediciones => Catalogo.Value.Normas;
    /// <summary>Versión y fecha de comprobación del archivo de ediciones.</summary>
    [JsonIgnore] public string VersionEdiciones => $"{Catalogo.Value.Version} ({Catalogo.Value.FechaComprobacion})";

    static readonly Lazy<ArchivoEdiciones> Catalogo = new(LeerEdiciones);

    static ArchivoEdiciones LeerEdiciones()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ediciones_normas.json")
                      ?? throw new InvalidOperationException("Falta el archivo de ediciones de las normas (ediciones_normas.json).");
        return JsonSerializer.Deserialize<ArchivoEdiciones>(s, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? throw new InvalidOperationException("Archivo de ediciones de las normas vacío.");
    }

    /// <summary>Edición registrada de una norma por su código (p. ej., «UNE-EN ISO 129-1»), o null si no está.</summary>
    public EdicionNorma? Edicion(string norma) =>
        Ediciones.FirstOrDefault(e => string.Equals(e.Norma, norma.Trim(), StringComparison.OrdinalIgnoreCase));

    static readonly Regex ClaseIso2768 = new(@"2768-([a-z])(?:[HKL])?\b", RegexOptions.IgnoreCase);

    /// <summary>¿Es la tolerancia general de la nota una de las admitidas (ISO 2768 con una clase f, m, c o v)?</summary>
    public bool ToleranciaAdmitida(string? texto) =>
        texto != null && ClaseIso2768.Match(texto) is { Success: true } m
                      && ClasesToleranciaGeneral.Contains(m.Groups[1].Value.ToLowerInvariant());

    /// <summary>Errores del perfil de norma (vacío si es válido).</summary>
    public IReadOnlyList<string> Errores()
    {
        var e = new List<string>();
        if (!string.Equals(Sistema, "ISO", StringComparison.OrdinalIgnoreCase))
            e.Add($"Sistema = «{Sistema}»: el producto solo hace planos según las normas ISO (UNE-EN ISO); otros sistemas, como ASME, no están admitidos");
        if (!string.Equals(Proyeccion, "PrimerDiedro", StringComparison.OrdinalIgnoreCase))
            e.Add($"Proyeccion = «{Proyeccion}»: solo se admite el primer diedro (método E, UNE-EN ISO 5456-2); el tercer diedro no está admitido");
        if (!string.Equals(Unidades, "mm", StringComparison.OrdinalIgnoreCase))
            e.Add($"Unidades = «{Unidades}»: solo se admiten milímetros");
        if (PrimeraFilaMinCm < Iso.PrimeraFilaMinCm)
            e.Add($"PrimeraFilaMinCm = {PrimeraFilaMinCm}: la norma no permite la primera línea de cota a menos de {Iso.PrimeraFilaMinCm * 10:0} mm");
        if (PasoFilaMinCm < Iso.PasoFilaMinCm)
            e.Add($"PasoFilaMinCm = {PasoFilaMinCm}: la norma no permite separar las líneas de cota menos de {Iso.PasoFilaMinCm * 10:0} mm");
        if (ClasesToleranciaGeneral.Count == 0 || ClasesToleranciaGeneral.Any(c => !Iso.ClasesToleranciaGeneral.Contains(c)))
            e.Add("ClasesToleranciaGeneral: solo las clases f, m, c y v de la ISO 2768-1");
        return e;
    }

    public void Validar()
    {
        var e = Errores();
        if (e.Count > 0) throw new ArgumentException("perfil de norma no válido: " + string.Join("; ", e));
    }

    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// Perfil de norma de un perfil de empresa (JSON): su objeto «Normas» si lo tiene, validado; si no, <see cref="Iso"/>.
    /// </summary>
    public static PerfilNorma DePerfil(string jsonPerfil)
    {
        using var doc = JsonDocument.Parse(jsonPerfil);
        if (doc.RootElement.ValueKind != JsonValueKind.Object) return Iso;
        foreach (var p in doc.RootElement.EnumerateObject())
            if (string.Equals(p.Name, "Normas", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.Object)
            {
                var n = p.Value.Deserialize<PerfilNorma>(Json) ?? Iso;
                n.Validar();
                return n;
            }
        return Iso;
    }

    /// <summary>Lo que se anota en pieza.json para el informe de justificación (registro de revisión).</summary>
    public Dictionary<string, object?> Registro() => new()
    {
        ["version"] = Version,
        ["sistema"] = Sistema,
        ["proyeccion"] = Proyeccion,
        ["unidades"] = Unidades,
        ["minimos"] = new Dictionary<string, object?>
        {
            ["primera_fila_mm"] = Math.Round(PrimeraFilaMinCm * 10, 1),
            ["paso_fila_mm"] = Math.Round(PasoFilaMinCm * 10, 1),
            ["reglas_obligatorias"] = ReglasObligatorias,
        },
        ["clases_tolerancia_general"] = ClasesToleranciaGeneral,
        ["ediciones_version"] = VersionEdiciones,
    };
}

/// <summary>Edición de una norma (docs/normativa/ediciones_normas.json). Lo no comprobado lleva «[PENDIENTE: comprobar…]».</summary>
public sealed record EdicionNorma
{
    [JsonPropertyName("norma")] public string Norma { get; init; } = "";
    [JsonPropertyName("tema")] public string? Tema { get; init; }
    [JsonPropertyName("edicion_iso")] public string? EdicionIso { get; init; }
    [JsonPropertyName("estado_iso")] public string? EstadoIso { get; init; }
    [JsonPropertyName("fuente_iso")] public string? FuenteIso { get; init; }
    [JsonPropertyName("sustituta_iso")] public string? SustitutaIso { get; init; }
    [JsonPropertyName("edicion_une")] public string? EdicionUne { get; init; }
    [JsonPropertyName("anulada")] public bool Anulada { get; init; }
    [JsonPropertyName("en_revision")] public bool EnRevision { get; init; }
}

sealed record ArchivoEdiciones
{
    [JsonPropertyName("version")] public string Version { get; init; } = "";
    [JsonPropertyName("fecha_comprobacion")] public string FechaComprobacion { get; init; } = "";
    [JsonPropertyName("normas")] public IReadOnlyList<EdicionNorma> Normas { get; init; } = Array.Empty<EdicionNorma>();
}
