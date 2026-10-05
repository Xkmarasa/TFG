using Inventor;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// ALIGN A1 — EL REGISTRO N1 (93ª-septies): cuando el GENERADOR crea una cota con
/// <c>sheet.CreateGeometryIntent(curve, …)</c> **ya sabe a qué curva la engancha**. Hasta hoy ese
/// dato se tiraba: la cota quedaba en la hoja y luego había que RE-DESCUBRIR su arista leyendo el
/// intent (que en las cotas de *Retrieve* devuelve null — medido en A0-bis: piezas 32 %) o por
/// proximidad (N3, que es una pista). Aquí se conserva.
///
/// Es un registro POR HOJA y de vida corta: se limpia al empezar cada plano y se consulta al
/// analizarlo. No persiste nada (la identidad `TransientKey` **no sobrevive a reabrir el documento**
/// — eso lo midió A0-bis: 0 de 50 con clave estable), y por eso no se guarda en disco: sería una
/// clave caducada dando una falsa sensación de trazabilidad.
///
/// Aditivo puro: nadie decide con esto. Alimenta la cobertura del QA y la explicabilidad.
/// </summary>
internal static class AlignmentRegistry
{
    // Cota (por su objeto COM) → identidad de la arista que el generador usó al crearla.
    private static readonly Dictionary<object, int> _porCota = new(ReferenceEqualityComparer.Instance);

    /// <summary>Enlaces registrados en la hoja en curso.</summary>
    public static int Count => _porCota.Count;

    /// <summary>Se llama al empezar cada plano: el registro es por hoja, nunca acumulativo.</summary>
    public static void Clear() => _porCota.Clear();

    /// <summary>
    /// Registra el enlace N1 de una cota recién creada con las curvas que la definen. Blindado: si la
    /// arista de una curva no se puede leer, simplemente no hay N1 para esa cota (y la cobertura caerá
    /// a N2/N3 como antes) — jamás se inventa una identidad.
    /// </summary>
    public static void Register(GeneralDimension? dim, params DrawingCurve?[] curves)
    {
        if (dim == null) return;
        foreach (var curve in curves)
        {
            if (curve == null) continue;
            try
            {
                if (curve.ModelGeometry is Edge edge)
                {
                    _porCota[dim] = edge.TransientKey;
                    return;   // una arista por cota basta para el enlace exacto
                }
            }
            catch { }
        }
    }

    /// <summary>
    /// El mapa índice-de-cota → EdgeKey que consume el matcher de Core, construido contra la MISMA
    /// lista de cotas que se pasó al snapshot (el orden es el contrato).
    /// </summary>
    public static Dictionary<int, int> ByIndex(IReadOnlyList<GeneralDimension> dims)
    {
        var mapa = new Dictionary<int, int>();
        for (var i = 0; i < dims.Count; i++)
            if (_porCota.TryGetValue(dims[i], out var key))
                mapa[i] = key;
        return mapa;
    }
}
