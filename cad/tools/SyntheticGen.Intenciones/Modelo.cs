namespace SyntheticGen;

// ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
// Capa de INTENCIÓN de acotación (especificación de acotación §3–§5, §76–§85).
//
// Arquitectura v1.0 del generador (acción 5 del análisis):
//
//   parámetros de la pieza ──► DimensionIntent[]  (QUÉ hay que definir: feature, valor, prioridad, regla, vistas admisibles)
//                          ──► PlanVistas          (QUÉ vistas hacen falta, derivado de las intenciones: §32 sección solo si aporta)
//                          ──► AsignadorVistas     (EN QUÉ vista va cada intención; rechazo o alternativa con motivo)
//                          ──► Colocador           (DÓNDE: lado, fila y distancia iniciales según la NormaDibujo)
//                          ──► Inventor            (crea la cota, resuelve las anclas sobre la geometría real)
//                          ──► Medidor             (reparación y resolución de cruces midiendo en Inventor, E-068)
//                          ──► Control             (control de calidad propio del producto, E-069)
// En la investigación del TFG se pueden usar además el optimizador y el QA reutilizados de 3DDescomposer (Investigacion.cs),
// que el producto no incluye.
//
// Todo lo de este proyecto es PURO (sin Inventor): se prueba con SyntheticGen.Tests sin abrir el CAD.
// ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

public enum TipoCota { Lineal, Diametro, Radio, Nota, Rugosidad, LineaCentros, Angular, Tabla }

public enum Orientacion { Horizontal, Vertical, Libre }

/// <summary>Ciclo de vida de una intención (especificación §82).</summary>
public enum EstadoIntencion { Candidata, Aceptada, Rechazada, Colocada, Validada }

/// <summary>
/// Nivel de cada DECISIÓN (revisión del 2026-10-01): no todas las reglas son verdades universales.
///  · Restriccion: debe cumplirse (define la pieza, lo exige la norma o es una regla dura de legibilidad).
///  · Heuristica: práctica profesional habitual; normalmente se hace así, pero admite excepciones.
///  · Estilo: depende del delineante o de la empresa; es lo que un CompanyStyle debe poder aprender.
/// </summary>
public enum NivelRegla { Restriccion, Heuristica, Estilo }

/// <summary>Importancia SEMÁNTICA de la cota (para qué sirve). Es distinta de su prioridad de colocación.</summary>
public enum Importancia { Funcional, Fabricacion, Inspeccion, Informativa }

/// <summary>Vista candidata con su adecuación (0–1). Hoy el valor es ORDINAL y heurístico (1 = vista natural); cuando
/// haya planos de referencia, es el dato que aprenderá el modelo de selección de vista.</summary>
public sealed record VistaCandidata(string Vista, double Adecuacion, string Motivo);

/// <summary>Lado de la vista en que se coloca una cota (especificación §10).</summary>
public enum Lado { Arriba, Abajo, Izquierda, Derecha, Interior, Libre }

/// <summary>
/// Referencia geométrica de una cota, expresada en coordenadas de la PIEZA (mm), no de la hoja. La capa de Inventor
/// la resuelve sobre las curvas reales de la vista asignada. Tipos:
/// <c>arista_x</c> (arista paralela a Y situada en x=X), <c>arista_y</c> (paralela a X en y=Y),
/// <c>centro</c> / <c>circulo</c> (taladro de Ø D con centro (X,Y)), <c>arco_esquina</c> / <c>arco_cajera</c> (radio D),
/// <c>cara_superior</c> / <c>cara_inferior</c> (caras planas extremas en la vista lateral), <c>fondo_cajera</c> (a X mm de la cara).
/// </summary>
public sealed record Ancla(string Tipo, double X = 0, double Y = 0, double D = 0)
{
    public static Ancla AristaX(double x) => new("arista_x", X: x);
    public static Ancla AristaY(double y) => new("arista_y", Y: y);
    public static Ancla Centro(double x, double y, double d) => new("centro", x, y, d);
    public static Ancla Circulo(double x, double y, double d) => new("circulo", x, y, d);
    public static Ancla ArcoEsquina(double r) => new("arco_esquina", D: r);
    public static Ancla ArcoCajera(double r) => new("arco_cajera", D: r);
    public static readonly Ancla CaraSuperior = new("cara_superior");
    public static readonly Ancla CaraInferior = new("cara_inferior");
    public static Ancla FondoCajera(double prof) => new("fondo_cajera", X: prof);

    public override string ToString() => Tipo switch
    {
        "arista_x" => $"arista x={X:0.###}",
        "arista_y" => $"arista y={Y:0.###}",
        "centro" or "circulo" => $"{Tipo} ({X:0.###}, {Y:0.###}) Ø{D:0.###}",
        _ => D > 0 ? $"{Tipo} {D:0.###}" : X > 0 ? $"{Tipo} {X:0.###}" : Tipo,
    };
}

/// <summary>
/// Intención de acotación (especificación §4): se decide ANTES de crear nada en el CAD. Lleva lo necesario para
/// decidir la vista y la colocación, y para explicar después por qué existe cada cota (§83–85).
/// </summary>
public sealed class DimensionIntent
{
    public required string Id { get; init; }
    public required TipoCota Tipo { get; init; }
    public required string Feature { get; init; }
    public required double ValorMm { get; init; }
    public required string Prioridad { get; init; }                 // P0 funcional · P1 fabricación · P2 inspección · P3 informativa
    public required string Regla { get; init; }
    public required string Norma { get; init; }
    public string FuenteRegla { get; init; } = Fuentes.Heuristica;
    public Orientacion Orientacion { get; init; } = Orientacion.Libre;
    public List<Ancla> Anclas { get; init; } = new();
    /// <summary>Anclas equivalentes para el SEGUNDO extremo (p. ej. cualquier taladro de la columna define su x). El
    /// Colocador elige la más cercana al lado de la serie: líneas auxiliares cortas y sin cruzar la pieza (§9, §17).</summary>
    public List<Ancla>? AnclasEquivalentes { get; init; }

    /// <summary>Serie a la que pertenece (cotas en paralelo desde una misma referencia, §11) y su referencia.</summary>
    public string? Grupo { get; init; }
    public string? Referencia { get; init; }

    /// <summary>Vistas admisibles por orden de preferencia (vista natural primero, §7). Roles, no nombres de Inventor.</summary>
    public List<string> VistasPermitidas { get; init; } = new();
    /// <summary>Si ninguna vista admisible existe: representación alternativa ("nota" en la vista indicada) o null → rechazo.</summary>
    public (TipoCota Tipo, string Vista)? Alternativa { get; init; }
    /// <summary>Lado preferido explícito (p. ej. Interior para la cajera). Null = lo decide el Colocador con la NormaDibujo.</summary>
    public Lado? LadoPreferido { get; init; }

    // ── DrawingIntent formal (revisión 2026-10-01): QUÉ · DÓNDE · CÓMO, con el nivel de cada decisión ──

    /// <summary>Importancia semántica (derivada de la clasificación P0–P3, que se conserva por compatibilidad).</summary>
    public Importancia Importancia => Prioridad switch { "P0" => Importancia.Funcional, "P1" => Importancia.Fabricacion, "P2" => Importancia.Inspeccion, _ => Importancia.Informativa };

    /// <summary>Orden en que se coloca (0 = primero). Por defecto sigue a la importancia, pero es un parámetro
    /// independiente: un estilo puede colocar antes las cotas generales aunque no sean las más funcionales.</summary>
    public int? PrioridadColocacionFijada { get; init; }
    public int PrioridadColocacion => PrioridadColocacionFijada ?? Importancia switch { Importancia.Funcional => 0, Importancia.Fabricacion => 1, Importancia.Inspeccion => 2, _ => 3 };

    /// <summary>Cuánto cuesta al optimizador mover esta cota de su sitio (por defecto, según la importancia).</summary>
    public double? CosteMovimientoFijado { get; init; }
    public double CosteMovimiento => CosteMovimientoFijado ?? Importancia switch { Importancia.Funcional => 3.0, Importancia.Fabricacion => 1.5, _ => 1.0 };

    /// <summary>Cómo se representa en el plano: cota, nota, símbolo o línea de centros (una característica no siempre es una cota).</summary>
    public string Representacion => (Estado == EstadoIntencion.Candidata ? Tipo : TipoFinal) switch
    {
        TipoCota.Nota => "nota", TipoCota.Rugosidad => "simbolo", TipoCota.LineaCentros => "linea_centros", TipoCota.Tabla => "tabla", _ => "cota",
    };

    /// <summary>Vistas candidatas con su adecuación: la natural 1,0; las demás admisibles decrecen; la alternativa (otra
    /// representación) 0,3. Valores ordinales, no aprendidos.</summary>
    public IReadOnlyList<VistaCandidata> VistasCandidatas
    {
        get
        {
            var l = VistasPermitidas.Select((v, i) => new VistaCandidata(v, Math.Round(Math.Max(0.4, 1.0 - 0.3 * i), 2), i == 0 ? "vista natural" : "admisible")).ToList();
            if (Alternativa is { } alt) l.Add(new VistaCandidata(alt.Vista, 0.3, $"alternativa como {alt.Tipo}"));
            return l;
        }
    }

    /// <summary>Estrategia de colocación en palabras (para comparar decisiones, no coordenadas).</summary>
    public string EstrategiaColocacion =>
        Grupo != null ? "serie en paralelo desde una referencia"
        : LadoPreferido == SyntheticGen.Lado.Interior ? "junto al elemento"
        : Tipo is TipoCota.Diametro or TipoCota.Radio ? "radial, en la dirección despejada"
        : Tipo is TipoCota.Nota or TipoCota.Rugosidad ? "con directriz"
        : Tipo is TipoCota.Tabla ? "tabla fuera de las vistas, con marcas junto a cada elemento"
        : "individual";

    /// <summary>Nivel de cada decisión que lleva esta intención. Sirve para saber qué puede aprender un modelo de los
    /// datos sintéticos (nada de lo marcado Estilo: ahí solo vería la NormaDibujo del generador) y qué exige referencias.</summary>
    public IReadOnlyDictionary<string, NivelRegla> NivelesDecision => new Dictionary<string, NivelRegla>
    {
        // Que la magnitud quede definida es obligatorio; la rugosidad general y la funcional son práctica habitual.
        ["existencia"] = Tipo == TipoCota.Rugosidad || Tipo == TipoCota.LineaCentros ? NivelRegla.Heuristica : NivelRegla.Restriccion,
        // Nota «N×», símbolo Ø, designación M o ajuste: basadas en la norma, pero aún no contrastadas con su texto.
        ["representacion"] = NivelRegla.Heuristica,
        ["vista"] = NivelRegla.Heuristica,
        // Acotar desde una referencia es práctica de fabricación; cuál y si en paralelo o en cadena, estilo.
        ["referencia"] = Grupo != null ? NivelRegla.Estilo : NivelRegla.Heuristica,
        // Lado, fila y distancias: estilo (NormaDibujo / CompanyStyle). Las reglas duras de legibilidad son restricción aparte.
        ["colocacion"] = NivelRegla.Estilo,
    };

    public string? Prefijo { get; init; }                            // «4× », «Ø» en lineales de diámetro…
    public string? AjusteAgujero { get; init; }                      // H7
    public string? AjusteEje { get; init; }                          // h6
    public string? TextoNota { get; init; }
    public double? Ra { get; init; }

    // ── Resultado de las capas siguientes ──
    public TipoCota TipoFinal { get; set; }
    public string? Vista { get; set; }
    public Lado? Lado { get; set; }
    public int Fila { get; set; }                                    // capa dentro de su serie (0 = la más cercana a la pieza)
    public double DistanciaCm { get; set; }                          // distancia inicial de la línea de cota a la vista (papel)
    public EstadoIntencion Estado { get; private set; } = EstadoIntencion.Candidata;
    public string? Motivo { get; private set; }
    public List<string> Historial { get; } = new();

    public void Pasar(EstadoIntencion nuevo, string motivo)
    {
        Historial.Add($"{Estado}→{nuevo}: {motivo}");
        Estado = nuevo;
        Motivo = motivo;
    }
}

public static class Fuentes
{
    public const string Heuristica = "Heurística del generador basada en principios UNE-EN ISO (texto de la norma no contrastado)";
    public const string Tabla = "Valores de tabla normalizada (DIN/ISO) aplicados por el generador; regla de presentación heurística";
}

/// <summary>
/// Parámetros de presentación configurables (especificación §12, §63; acción 6 del análisis). Antes estaban
/// repartidos como constantes en cada familia. Valores en cm de PAPEL.
/// </summary>
public sealed record NormaDibujo(
    double PrimeraFilaCm = 1.2,          // distancia de la primera línea de cota a la arista (≥ 10 mm, §12)
    double PasoFilaCm = 0.8,             // separación entre líneas de cota paralelas (≥ 7 mm, §12)
    Lado LadoHorizontales = Lado.Abajo,  // §10: horizontales preferentemente debajo…
    Lado LadoVerticales = Lado.Derecha,  // …y verticales a la derecha
    double SeparacionMinTextoCm = 0.2,   // separación mínima entre textos (2 mm, §12)
    double MargenRadialCm = 1.3)         // distancia del texto de un Ø/radio a su circunferencia
{
    public static readonly NormaDibujo Defecto = new();

    /// <summary>Primera fila de las cotas sueltas junto a una vista (espesores, alturas, una cota de cajera): 2 mm más cerca
    /// que la primera fila de las series (10 mm en v1.0), y nunca por debajo del mínimo de 10 mm de §12.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public double PrimeraFilaCortaCm => Math.Max(PerfilNorma.Iso.PrimeraFilaMinCm, PrimeraFilaCm - 0.2);

    public static Lado Opuesto(Lado l) => l switch
    {
        Lado.Abajo => Lado.Arriba, Lado.Arriba => Lado.Abajo,
        Lado.Derecha => Lado.Izquierda, Lado.Izquierda => Lado.Derecha,
        _ => l,
    };
}

/// <summary>Vista planificada: rol lógico (planta, alzado, corte A-A…), si es un corte y qué lados tiene ocupados por
/// otras vistas (el Colocador no manda series hacia una vista vecina, §10 «si abajo está ocupado»).</summary>
public sealed record VistaPlan(string Rol, bool EsCorte, string Motivo, IReadOnlyCollection<Lado> LadosOcupados);
