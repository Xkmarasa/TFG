using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Core.DecisionMining;

// ─────────────────────────────────────────────────────────────────────────────
//  CRIT-E (93ª-sexies) — EL ESTRATO DEL CORPUS COMO OBJETO.
//
//  La crítica del segundo analista (PLAN_CRITERIO_DEL_DELINEANTE): minar los 227
//  como si fueran «la forma correcta» de acotar mezcla estilos, épocas y tipos de
//  pieza, y mezclarlos produce patrones CONTRADICTORIOS. La evidencia ya estaba
//  medida: el único eje que se estratificó —el NIVEL— CAMBIÓ el criterio (misma
//  familia: pieza 3 vistas/9 cotas vs conjunto 4/17).
//
//  Esta fase estaba BLOQUEADA por P3b (dos de los seis ejes ciegos: tipo de pieza
//  y proceso). Con la ficha del modelo leída (93ª-sexies) el bloqueo desaparece.
//
//  REGLA INNEGOCIABLE de la casa: un eje sin señal va NULL y se DECLARA — jamás se
//  rellena por descarte. Un estrato con ejes nulos sigue siendo minable: es menos
//  específico, y su patrón lo dice.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// El grupo homogéneo dentro del cual un patrón tiene sentido. Seis ejes; los que no tienen
/// señal van null y viajan declarados en <see cref="EjesCiegos"/>.
/// </summary>
/// <param name="Fuente">Empresa/corpus emisor. Hoy los 227 son de UNO — trivial ahora, decisivo
/// al fusionar corpus externos: declararlo evita mezclarlos mañana sin darse cuenta.</param>
/// <param name="Familia">La del PROYECTO (carpeta), que NO es la geometría.</param>
/// <param name="Nivel">fabricación · conjunto · montaje. El eje ya validado.</param>
/// <param name="TipoPieza">Geometría real (Placa/Eje/Chapa/…) — desbloqueado por P3b.</param>
/// <param name="Proceso">Método de fabricación deducido del tipo de componente.</param>
/// <param name="Complejidad">Banda por nº de cotas, con cortes MEDIDOS (ver <see cref="ComplexityBands"/>).</param>
/// <param name="Norma">Aún ciego: no se sabe qué norma usó cada plano (candidato: cajetín).</param>
public sealed record CorpusStratum(
    string Fuente,
    string Familia,
    string Nivel,
    string? TipoPieza = null,
    string? Proceso = null,
    string? Complejidad = null,
    string? Norma = null)
{
    /// <summary>Los ejes SIN señal en este estrato — la declaración honesta de su alcance.</summary>
    public IReadOnlyList<string> EjesCiegos
    {
        get
        {
            var ciegos = new List<string>(4);
            if (TipoPieza == null) ciegos.Add("tipo-pieza");
            if (Proceso == null) ciegos.Add("proceso");
            if (Complejidad == null) ciegos.Add("complejidad");
            if (Norma == null) ciegos.Add("norma");
            return ciegos;
        }
    }

    /// <summary>Cuántos ejes CON señal tiene: a más específico, más alto. Es el orden en el que
    /// el minero prueba los estratos (del más específico al más general).</summary>
    public int Especificidad => 3 + 4 - EjesCiegos.Count;   // fuente+familia+nivel son siempre.

    /// <summary>Clave estable del estrato, legible en informes y en los ficheros minados.</summary>
    public string Key => string.Join("×", new[]
        {
            Fuente, Familia, Nivel, TipoPieza ?? "*", Proceso ?? "*", Complejidad ?? "*", Norma ?? "*",
        });

    public override string ToString() =>
        EjesCiegos.Count == 0 ? Key : $"{Key}  (ciegos: {string.Join(", ", EjesCiegos)})";

    /// <summary>
    /// DEGRADACIÓN: el mismo estrato con un eje menos, del más específico al más general. Es el
    /// camino que recorre el minero cuando no hay soporte, dejando constancia de cada paso.
    /// Orden de caída deliberado: primero los ejes más finos (norma → complejidad → proceso →
    /// tipo), y NUNCA se degradan fuente/familia/nivel (son la identidad del grupo).
    /// </summary>
    public CorpusStratum? Degradar()
    {
        if (Norma != null) return this with { Norma = null };
        if (Complejidad != null) return this with { Complejidad = null };
        if (Proceso != null) return this with { Proceso = null };
        if (TipoPieza != null) return this with { TipoPieza = null };
        return null;   // (fuente × familia × nivel) es el suelo: por debajo se mezclarían niveles.
    }

    /// <summary>La cadena completa de degradación, de este estrato al más general.</summary>
    public IEnumerable<CorpusStratum> CadenaDeDegradacion()
    {
        var actual = this;
        while (actual != null)
        {
            yield return actual;
            actual = actual.Degradar();
        }
    }
}

/// <summary>
/// Bandas de COMPLEJIDAD (eje 5). Los cortes NO se inventan: salen de las medianas por estrato
/// medidas sobre el corpus limpio (conocimiento.md §6.8 — fabricación 5,5-9 cotas; conjunto 79;
/// montaje 16). Se toman como fronteras redondeadas de esa distribución.
/// </summary>
public static class ComplexityBands
{
    public const int SimpleMax = 10;    // la mediana de FABRICACIÓN vive por debajo
    public const int MediaMax = 40;     // montajes y piezas ricas

    public static string Of(int dimensionCount) => dimensionCount switch
    {
        <= SimpleMax => "simple",
        <= MediaMax => "media",
        _ => "alta",
    };
}

/// <summary>
/// Construye el estrato de un plano con la señal REALMENTE disponible. Cada parámetro ausente
/// deja su eje ciego — nunca se sustituye por un valor plausible.
/// </summary>
public static class CorpusStratumBuilder
{
    /// <summary>Fuente única del corpus vigente (los 227 del delineante). Al fusionar corpus
    /// externos, cada uno traerá la suya y el estrato dejará de mezclarlos.</summary>
    public const string FuenteInterna = "delineante-interno";

    public static CorpusStratum Build(
        string familia, string nivel,
        ModelCard? ficha = null,
        string? proceso = null,
        int? numeroCotas = null,
        string? norma = null,
        string? fuente = null)
    {
        // Eje 3 — TIPO DE PIEZA: la ficha del modelo (P3b) resuelve lo que el plano no lleva.
        string? tipo = null;
        if (ficha != null)
        {
            var veredicto = CalibrationFamilyResolver.FromModelCard(ficha);
            if (veredicto.Family is { } f) tipo = f.ToString();
        }

        return new CorpusStratum(
            fuente ?? FuenteInterna,
            familia,
            nivel,
            tipo,
            string.IsNullOrWhiteSpace(proceso) ? null : proceso,
            numeroCotas is int n && n >= 0 ? ComplexityBands.Of(n) : null,
            string.IsNullOrWhiteSpace(norma) ? null : norma);
    }
}
