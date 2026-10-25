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
/// de legibilidad (R-G3). Solo lleva preferencias: lo que fija la norma (sistema, proyección, unidades, ediciones, los
/// mínimos de presentación y las tolerancias generales admitidas) está en <see cref="PerfilNorma"/> (E-118), y
/// <see cref="Validar"/> comprueba al cargarlo que las preferencias no bajan de esos mínimos: primera línea de cota a
/// ≥ 10 mm y separación entre líneas paralelas ≥ 7 mm (§12, UNE-EN ISO 129-1). Los valores de <see cref="NormaDibujo"/>
/// son preferencias de la empresa por encima de esos mínimos (el nombre «Norma» se conserva para que los perfiles
/// anteriores se carguen igual).
///
/// Hoy aplican al plano: filas y lados de las series de las placas (las únicas migradas al <see cref="Colocador"/>, D1) y,
/// si el perfil lo pide, el lado de las series de bridas, casquillos y escuadras (V3, E-098),
/// los parámetros del optimizador global, la orientación del texto de Ø y radios, la plantilla con el cajetín, la clase de
/// tolerancia general de la nota, la rugosidad general y la vista isométrica (E-077).
/// </summary>
public sealed record PerfilEstilo
{
    public string Nombre { get; init; } = "UNE-EN ISO (TFG, SyntheticGen 1.0)";
    public string? Descripcion { get; init; }
    /// <summary>Filas, lados preferentes y separaciones (cm de papel).</summary>
    public NormaDibujo Norma { get; init; } = NormaDibujo.Defecto;
    /// <summary>
    /// Si el lado preferente de las series horizontales (<see cref="NormaDibujo.LadoHorizontales"/>) se aplica también en
    /// bridas, casquillos y escuadras (V3, E-098). false = el lado lo fija la composición de cada familia, como en
    /// SyntheticGen 1.0. Las placas lo siguen siempre. Solo cambia las series que pueden ir a los dos lados de su vista sin
    /// pisar otra vista ni salirse de la hoja.
    /// </summary>
    public bool LadoHorizontalesEnTodas { get; init; }
    /// <summary>Lo mismo para las series verticales (<see cref="NormaDibujo.LadoVerticales"/>).</summary>
    public bool LadoVerticalesEnTodas { get; init; }

    /// <summary>
    /// Lado de una serie de bridas, casquillos o escuadras que puede ir a los dos lados de su vista (V3, E-098): el del
    /// perfil si así lo pide (<see cref="LadoHorizontalesEnTodas"/>, <see cref="LadoVerticalesEnTodas"/>); si no, el de la
    /// composición de la familia.
    /// </summary>
    public Lado LadoSerie(bool horizontal, Lado composicion) =>
        horizontal ? (LadoHorizontalesEnTodas ? Norma.LadoHorizontales : composicion)
                   : (LadoVerticalesEnTodas ? Norma.LadoVerticales : composicion);
    /// <summary>Texto de Ø y radios horizontal (v1.0) o alineado con la directriz.</summary>
    public bool TextoRadialHorizontal { get; init; } = true;
    /// <summary>Lo que dice la nota general tras «Tolerancias generales».</summary>
    public string ToleranciaGeneral { get; init; } = "UNE-EN 22768-1 (ISO 2768-m)";
    /// <summary>Rugosidad general del plano (símbolo «resto de superficies», R-G1), en µm.</summary>
    public double RugosidadGeneralRa { get; init; } = 3.2;
    /// <summary>Plantilla .idw con el formato y el cajetín de la empresa; null = la ISO de Inventor.</summary>
    public string? Plantilla { get; init; }
    /// <summary>Vista isométrica de la pieza en un hueco libre de la hoja; null = sin isométrica (SyntheticGen 1.0).</summary>
    public VistaIsometricaPerfil? Isometrica { get; init; }
    /// <summary>Campos del cajetín que la empresa rellena siempre (claves de <c>EstiloPlano</c>: la propiedad, p. ej.
    /// «Part Number», o «Prompt:etiqueta»). No cambia el plano generado: lo comprueba el revisor (V8, E-078).</summary>
    public string[]? CamposCajetin { get; init; }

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

    /// <summary>
    /// Lee un perfil y lo comprueba frente a su perfil de norma (el objeto «Normas» del mismo JSON, o el ISO si no lo
    /// tiene): un perfil que pida ASME, el tercer diedro u otras unidades se rechaza aquí (E-118).
    /// </summary>
    public static PerfilEstilo Leer(string json)
    {
        var norma = PerfilNorma.DePerfil(json);
        var p = JsonSerializer.Deserialize<PerfilEstilo>(json, Json) ?? throw new ArgumentException("perfil vacío");
        p.Validar(norma);
        return p;
    }

    /// <summary>
    /// ¿Declara el perfil su tolerancia general? Si no, la nota usa la del perfil por defecto y, en las piezas de un
    /// cliente, el informe de justificación avisa (E-118): en el producto no se supone.
    /// </summary>
    public static bool DeclaraTolerancia(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.EnumerateObject().Any(p =>
            string.Equals(p.Name, nameof(ToleranciaGeneral), StringComparison.OrdinalIgnoreCase)
            && p.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.Value.GetString()));
    }

    public string Escribir() => JsonSerializer.Serialize(this, Json);

    /// <summary>Errores del perfil frente a los mínimos de su norma (vacío si es válido). Sin norma, la ISO.</summary>
    public IReadOnlyList<string> Errores(PerfilNorma? norma = null)
    {
        var e = new List<string>();
        var n = Norma; var m = norma ?? PerfilNorma.Iso;
        if (n.PrimeraFilaCm < m.PrimeraFilaMinCm) e.Add($"PrimeraFilaCm = {n.PrimeraFilaCm}: la primera línea de cota debe quedar a {m.PrimeraFilaMinCm * 10:0} mm o más (§12)");
        if (n.PasoFilaCm < m.PasoFilaMinCm) e.Add($"PasoFilaCm = {n.PasoFilaCm}: las líneas de cota paralelas deben separarse {m.PasoFilaMinCm * 10:0} mm o más (§12)");
        if (n.SeparacionMinTextoCm <= 0) e.Add("SeparacionMinTextoCm debe ser positiva");
        if (n.MargenRadialCm <= 0) e.Add("MargenRadialCm debe ser positivo");
        if (n.LadoHorizontales is not (Lado.Arriba or Lado.Abajo)) e.Add($"LadoHorizontales = {n.LadoHorizontales}: debe ser Arriba o Abajo");
        if (n.LadoVerticales is not (Lado.Izquierda or Lado.Derecha)) e.Add($"LadoVerticales = {n.LadoVerticales}: debe ser Izquierda o Derecha");
        if (!SerieRa.Any(r => Math.Abs(r - RugosidadGeneralRa) < 1e-9)) e.Add($"RugosidadGeneralRa = {RugosidadGeneralRa}: no es un valor de la serie preferente");
        if (string.IsNullOrWhiteSpace(ToleranciaGeneral)) e.Add("ToleranciaGeneral vacía");
        if (Plantilla != null && !Plantilla.EndsWith(".idw", StringComparison.OrdinalIgnoreCase)) e.Add("Plantilla debe ser un .idw");
        if (Isometrica is { } iso && (iso.EscalaRelativa is < 0.1 or > 1 || double.IsNaN(iso.EscalaRelativa)))
            e.Add($"Isometrica.EscalaRelativa = {iso.EscalaRelativa}: debe estar entre 0,1 y 1 (fracción de la escala de las vistas)");
        return e;
    }

    public void Validar(PerfilNorma? norma = null)
    {
        var e = Errores(norma);
        if (e.Count > 0) throw new ArgumentException($"perfil «{Nombre}» no válido: " + string.Join("; ", e));
    }
}

/// <summary>Esquina de la hoja.</summary>
public enum EsquinaHoja { ArribaDerecha, ArribaIzquierda, AbajoDerecha, AbajoIzquierda }

/// <summary>
/// Vista isométrica del perfil (E-077). Es estilo (nivel C): no añade ni quita cotas. Se coloca al final, en el hueco libre
/// más cercano a <see cref="Esquina"/>, sin mover nada de lo que ya hay; si no cabe ni reduciendo la escala, no se pone y
/// se avisa.
/// </summary>
public sealed record VistaIsometricaPerfil
{
    public EsquinaHoja Esquina { get; init; } = EsquinaHoja.ArribaDerecha;
    /// <summary>Escala de la isométrica respecto a la de las vistas (se redondea a la escala normalizada inferior).</summary>
    public double EscalaRelativa { get; init; } = 0.5;
    /// <summary>Sombreada o solo con aristas visibles.</summary>
    public bool Sombreada { get; init; }
}
