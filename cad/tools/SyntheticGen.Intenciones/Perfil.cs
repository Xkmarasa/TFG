using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SyntheticGen;

/// <summary>
/// Perfil de estilo de una empresa (V3, docs/PLAN_COMERCIAL.md): las decisiones de nivel C (estilo) que antes eran
/// constantes del generador, reunidas en un archivo JSON que se pasa con <c>--perfil</c>. El perfil por defecto reproduce
/// exactamente SyntheticGen 1.0.
///
/// Un perfil solo cambia CÓMO se presenta lo que la pieza exige; no puede quitar cotas (nivel A) ni saltarse las reglas
/// de legibilidad (R-G3). Tampoco puede bajar de los mínimos de la norma: primera línea de cota a ≥ 10 mm y separación
/// entre líneas paralelas ≥ 7 mm (§12, UNE-EN ISO 129-1). <see cref="Validar"/> lo comprueba al cargarlo.
///
/// Hoy aplican al plano: filas y lados de las series de las placas (las únicas migradas al <see cref="Colocador"/>, D1),
/// los parámetros del optimizador global, la orientación del texto de Ø y radios, la plantilla con el cajetín, la clase de
/// tolerancia general de la nota y la rugosidad general.
/// </summary>
public sealed record PerfilEstilo
{
    public string Nombre { get; init; } = "UNE-EN ISO (TFG, SyntheticGen 1.0)";
    public string? Descripcion { get; init; }
    /// <summary>Filas, lados preferentes y separaciones (cm de papel).</summary>
    public NormaDibujo Norma { get; init; } = NormaDibujo.Defecto;
    /// <summary>Texto de Ø y radios horizontal (v1.0) o alineado con la directriz.</summary>
    public bool TextoRadialHorizontal { get; init; } = true;
    /// <summary>Lo que dice la nota general tras «Tolerancias generales».</summary>
    public string ToleranciaGeneral { get; init; } = "UNE-EN 22768-1 (ISO 2768-m)";
    /// <summary>Rugosidad general del plano (símbolo «resto de superficies», R-G1), en µm.</summary>
    public double RugosidadGeneralRa { get; init; } = 3.2;
    /// <summary>Plantilla .idw con el formato y el cajetín de la empresa; null = la ISO de Inventor.</summary>
    public string? Plantilla { get; init; }

    public static readonly PerfilEstilo Defecto = new();

    /// <summary>Serie preferente de Ra (UNE-EN ISO 1302).</summary>
    public static readonly double[] SerieRa = { 0.1, 0.2, 0.4, 0.8, 1.6, 3.2, 6.3, 12.5, 25, 50 };

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    public static PerfilEstilo Cargar(string ruta) => Leer(File.ReadAllText(ruta));

    public static PerfilEstilo Leer(string json)
    {
        var p = JsonSerializer.Deserialize<PerfilEstilo>(json, Json) ?? throw new ArgumentException("perfil vacío");
        p.Validar();
        return p;
    }

    public string Escribir() => JsonSerializer.Serialize(this, Json);

    /// <summary>Errores del perfil (vacío si es válido).</summary>
    public IReadOnlyList<string> Errores()
    {
        var e = new List<string>();
        var n = Norma;
        if (n.PrimeraFilaCm < 1.0) e.Add($"PrimeraFilaCm = {n.PrimeraFilaCm}: la primera línea de cota debe quedar a 10 mm o más (§12)");
        if (n.PasoFilaCm < 0.7) e.Add($"PasoFilaCm = {n.PasoFilaCm}: las líneas de cota paralelas deben separarse 7 mm o más (§12)");
        if (n.SeparacionMinTextoCm <= 0) e.Add("SeparacionMinTextoCm debe ser positiva");
        if (n.MargenRadialCm <= 0) e.Add("MargenRadialCm debe ser positivo");
        if (n.LadoHorizontales is not (Lado.Arriba or Lado.Abajo)) e.Add($"LadoHorizontales = {n.LadoHorizontales}: debe ser Arriba o Abajo");
        if (n.LadoVerticales is not (Lado.Izquierda or Lado.Derecha)) e.Add($"LadoVerticales = {n.LadoVerticales}: debe ser Izquierda o Derecha");
        if (!SerieRa.Any(r => Math.Abs(r - RugosidadGeneralRa) < 1e-9)) e.Add($"RugosidadGeneralRa = {RugosidadGeneralRa}: no es un valor de la serie preferente");
        if (string.IsNullOrWhiteSpace(ToleranciaGeneral)) e.Add("ToleranciaGeneral vacía");
        if (Plantilla != null && !Plantilla.EndsWith(".idw", StringComparison.OrdinalIgnoreCase)) e.Add("Plantilla debe ser un .idw");
        return e;
    }

    public void Validar()
    {
        var e = Errores();
        if (e.Count > 0) throw new ArgumentException($"perfil «{Nombre}» no válido: " + string.Join("; ", e));
    }
}
