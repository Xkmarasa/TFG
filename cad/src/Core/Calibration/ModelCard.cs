namespace InventorDrawingAutomation.Core.Calibration;

// ─────────────────────────────────────────────────────────────────────────────
//  P3b (93ª-sexies) — LA FICHA DEL MODELO.
//
//  `CalibrationFamilyResolver` (PKE-P3) dejó DECLARADO lo que le faltaba para
//  resolver la familia de calibración de un plano: la caja envolvente del `.ipt`
//  (Placa/Eje/Brida/Soporte se deciden por PROPORCIONES) y el iProperty de
//  soldadura del `.iam` (Estructura vs Conjunto son indistinguibles en el plano).
//  Ninguna de las dos viaja en un `.idw` — hay que ir al MODELO a buscarlas.
//
//  Esta ficha es ese dato, leído UNA vez por modelo y guardado en disco
//  (`fichas-modelo.json`), del mismo tipo y coste que la re-extracción D7/D7b.
//  Es pura: la lee la capa Inventor (`ModelCardReader`), la consume Core.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Lo que hay que saber de un MODELO para clasificarlo, sin volver a abrir Inventor.
/// Los campos nullable son «no se pudo leer» — nunca 0 por defecto (la lección de D7b:
/// null ≠ 0, un cero medido y un dato ausente no son la misma cosa).
/// </summary>
/// <param name="Name">Nombre del fichero SIN extensión (la clave de emparejado con el plano).</param>
/// <param name="Extension">".ipt" o ".iam".</param>
/// <param name="LengthMm">Caja envolvente del modelo (mm). Null = no legible.</param>
/// <param name="IsWeldment">Ensamblaje SOLDADO (resuelve Estructura vs Conjunto). Null en piezas.</param>
/// <param name="IsSheetMetal">Documento de CHAPA. Null = no legible.</param>
/// <param name="CircularFeatures">Agujeros/rasgos circulares contados (0 = ninguno, null = sin lectura).</param>
/// <param name="InteriorFeatures">DELTA-3 (93ª-sexies): rasgos que SOLO una sección enseña —
/// taladros CIEGOS y cajeras/vaciados. Es la señal que faltaba para prescribir «2 orto + 1
/// sección»: el delineante secciona la pieza con geometría interior (3/6 piezas del 14142,
/// 88 % de la fabricación de Tolvas). 0 = pieza maciza legible por fuera; null = sin lectura.</param>
public sealed record ModelCard(
    string Name,
    string Extension,
    double? LengthMm = null,
    double? WidthMm = null,
    double? HeightMm = null,
    bool? IsWeldment = null,
    bool? IsSheetMetal = null,
    int? CircularFeatures = null,
    int? InteriorFeatures = null)
{
    /// <summary>DELTA-3: ¿esta pieza pide corte? Solo cuando la señal se LEYÓ y es positiva —
    /// un null jamás se interpreta como «no» (la lección de D7b: null ≠ 0).</summary>
    public bool HasInteriorGeometry => InteriorFeatures is > 0;

    public bool IsAssembly => string.Equals(Extension, ".iam", StringComparison.OrdinalIgnoreCase);

    /// <summary>¿La ficha trae lo necesario para clasificar por geometría?</summary>
    public bool HasBox => LengthMm is > 0 && WidthMm is > 0 && HeightMm is > 0;

    /// <summary>
    /// Traduce la ficha a los HECHOS que consume <see cref="PartFamilyClassifier"/> — el mismo
    /// vocabulario del resto del sistema, sin reglas nuevas. Los nullable no leídos entran como
    /// false/0, que es exactamente lo que el clasificador ya trataba como «sin señal».
    /// </summary>
    public PartFacts ToFacts() => new(
        IsAssembly: IsAssembly,
        IsWeldment: IsWeldment ?? false,
        IsSheetMetal: IsSheetMetal ?? false,
        LengthMm: LengthMm ?? 0,
        WidthMm: WidthMm ?? 0,
        HeightMm: HeightMm ?? 0,
        CircularFeatures: CircularFeatures ?? 0);
}

/// <summary>
/// Índice de fichas por NOMBRE de modelo (sin extensión), que es la clave con la que el corpus
/// empareja plano↔modelo en el resto del sistema. Case-insensitive.
/// </summary>
public sealed class ModelCardIndex
{
    private readonly Dictionary<string, ModelCard> _byName;

    public ModelCardIndex(IEnumerable<ModelCard> cards)
    {
        _byName = new Dictionary<string, ModelCard>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in cards)
        {
            if (string.IsNullOrWhiteSpace(c.Name)) continue;
            // Un mismo nombre puede aparecer en varias carpetas del repositorio: gana la ficha
            // MÁS COMPLETA (con caja), no la última leída — determinista y sin sorpresas.
            if (_byName.TryGetValue(c.Name, out var previa) && previa.HasBox && !c.HasBox) continue;
            _byName[c.Name] = c;
        }
    }

    public int Count => _byName.Count;

    /// <summary>Ficha del modelo de ese plano, o null si el corpus no lo tiene.</summary>
    public ModelCard? Find(string? drawingOrModelName)
    {
        if (string.IsNullOrWhiteSpace(drawingOrModelName)) return null;
        var name = Path.GetFileNameWithoutExtension(drawingOrModelName.Trim());
        return _byName.TryGetValue(name, out var card) ? card : null;
    }

    public IEnumerable<ModelCard> All => _byName.Values;
}
