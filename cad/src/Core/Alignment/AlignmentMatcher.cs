using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Alignment;

// ─────────────────────────────────────────────────────────────────────────────
//  ALIGN A1/A2 (93ª-septies) — LA COBERTURA COTA↔ARISTA, GENERALIZADA A RECTAS,
//  CON EL NIVEL DE CERTEZA DECLARADO EN CADA ENLACE.
//
//  Qué existía ya (y por eso aquí no se construye nada paralelo): el §5 del
//  `DrawingQualityAnalyzer` empareja cota↔arista desde la 84ª — pero SOLO para
//  aristas CIRCULARES (radios/⌀), por identidad (`Edge.TransientKey`) con respaldo
//  por VALOR de radio. Lo que faltaba es lo que el plan llama A1: las aristas
//  RECTAS, y que cada enlace diga CÓMO se estableció.
//
//  Los tres niveles, tal como los fijó A0-bis con medida:
//    N1  por CONSTRUCCIÓN  — el generador sabía la curva al crear la cota
//                            (`CreateGeometryIntent`). Exacto y nuestro.
//    N2  por INTENT        — la cota declara su geometría y resuelve al modelo.
//                            Medido: 100 % en conjuntos generados, 32 % en piezas
//                            (los intents de *Retrieve* traen `Geometry` null),
//                            0 % en el corpus MANUAL (§ALIGN-A0).
//    N3  por PROXIMIDAD    — los anclajes de la cota caen sobre los extremos de la
//                            arista y su longitud coincide. **Es una PISTA**: se
//                            marca como probable y jamás se presenta como hecho.
//
//  REGLA que gobierna el fichero: un N3 nunca se cuenta como enlace exacto, y el
//  porcentaje de aristas sin cota es INFORMATIVO — el delineante acota 5-9 de
//  cientos de aristas, así que un porcentaje alto es lo NORMAL, no un defecto
//  (medido: mediana 5,5-9 cotas por plano de fabricación).
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Cómo se estableció un enlace cota↔arista. El orden es de más a menos fiable.</summary>
public enum AlignmentCertainty
{
    /// <summary>Sin enlace: la arista no tiene cota que la exprese (o no se pudo emparejar).</summary>
    Ninguna = 0,

    /// <summary>N3 — PROBABLE por proximidad de anclajes + longitud. Pista, nunca hecho.</summary>
    N3Proximidad = 1,

    /// <summary>N2 — EXACTO por el `GeometryIntent` de la cota, que resuelve al modelo.</summary>
    N2Intent = 2,

    /// <summary>N1 — EXACTO por construcción: el generador registró la curva al crear la cota.</summary>
    N1Construccion = 3,
}

/// <summary>UN enlace entre una cota de la hoja y una arista de la vista.</summary>
/// <param name="DimensionIndex">Índice de la cota en <see cref="SheetSnapshot.Dimensions"/>.</param>
/// <param name="EdgeKey">Identidad de la arista (`TransientKey`); null = no resoluble.</param>
public sealed record AlignmentLink(
    int DimensionIndex,
    int? EdgeKey,
    AlignmentCertainty Certainty,
    string Reason)
{
    /// <summary>¿Es un enlace EXACTO? Un N3 no lo es, y esa distinción es el punto del tipo.</summary>
    public bool EsExacto => Certainty is AlignmentCertainty.N1Construccion or AlignmentCertainty.N2Intent;

    public string Describe() =>
        $"cota #{DimensionIndex} ↔ arista {(EdgeKey?.ToString() ?? "?")} " +
        $"[{Certainty}{(EsExacto ? "" : ", PROBABLE")}] — {Reason}";
}

/// <summary>
/// Cobertura de una vista: aristas rectas visibles, cuántas llevan cota y con qué certeza.
/// </summary>
/// <param name="RectasSinCotaPct">**INFORMATIVO, jamás gate**: el delineante acota 5-9 de cientos de
/// aristas, así que un porcentaje alto es lo normal. Existe para poder comparar CONTRA ÉL, no para
/// juzgar al motor con un ideal inventado.</param>
public sealed record AlignmentCoverage(
    string ViewName,
    int RectasVisibles,
    int RectasConCota,
    int EnlacesExactos,
    int EnlacesProbables,
    double RectasSinCotaPct,
    IReadOnlyList<AlignmentLink> Links)
{
    public string Describe() =>
        $"[{ViewName}] {RectasConCota}/{RectasVisibles} rectas con cota " +
        $"({EnlacesExactos} exacta(s), {EnlacesProbables} probable(s); " +
        $"{RectasSinCotaPct:0}% sin cota — informativo)";
}

public static class AlignmentMatcher
{
    /// <summary>Tolerancia de coincidencia de longitud cota↔arista (cm). El mismo orden de magnitud
    /// que la tolerancia de radio del §5 del QA, de donde sale esta cobertura.</summary>
    public const double LongitudToleranciaCm = 0.05;

    /// <summary>Tolerancia de proximidad de un anclaje al extremo de la arista (cm).</summary>
    public const double AnclajeToleranciaCm = 0.30;

    /// <summary>
    /// Empareja las cotas LINEALES de una vista con sus aristas RECTAS. `enlacesN1` son los que el
    /// generador registró al crear (cota → arista); todo lo demás se deduce del snapshot, y lo que
    /// solo se puede deducir por proximidad se marca N3.
    /// </summary>
    /// <param name="n1PorCota">Enlaces por CONSTRUCCIÓN: índice de cota → EdgeKey. Vacío = no hay
    /// registro (planos manuales, o generación sin el registro activo).</param>
    /// <param name="n2PorCota">Enlaces por INTENT que la capa COM sí pudo resolver: índice → EdgeKey.</param>
    public static AlignmentCoverage Match(
        ViewInfo view,
        IReadOnlyList<DimensionInfo> dimensions,
        IReadOnlyDictionary<int, int>? n1PorCota = null,
        IReadOnlyDictionary<int, int>? n2PorCota = null)
    {
        var links = new List<AlignmentLink>();
        var aristasConCota = new HashSet<int>();

        // Las rectas VISIBLES de la vista: solo las que tienen identidad (EdgeKey) — una curva sin
        // arista resoluble es silueta, y contarla inflaría el denominador (mismo criterio que §5).
        var rectas = view.Curves
            .Where(c => c.Kind == CurveKind.Line && c.EdgeKey is int && c.Start is { } && c.End is { })
            .ToList();

        for (var i = 0; i < dimensions.Count; i++)
        {
            var dim = dimensions[i];
            if (dim.Kind != DimensionKind.Linear) continue;
            if (dim.OwnerViewIndex != view.Index) continue;

            // N1 — por construcción: no se deduce nada, se sabe.
            if (n1PorCota != null && n1PorCota.TryGetValue(i, out var k1))
            {
                links.Add(new AlignmentLink(i, k1, AlignmentCertainty.N1Construccion,
                    "el generador registró la curva al crear la cota"));
                aristasConCota.Add(k1);
                continue;
            }

            // N2 — por intent resuelto al modelo.
            if (n2PorCota != null && n2PorCota.TryGetValue(i, out var k2))
            {
                links.Add(new AlignmentLink(i, k2, AlignmentCertainty.N2Intent,
                    "la cota declara su geometría y resuelve al modelo"));
                aristasConCota.Add(k2);
                continue;
            }

            // N3 — proximidad: los anclajes caen sobre los extremos de una recta Y su longitud
            // coincide con el valor de la cota. Las dos condiciones a la vez, y aun así PROBABLE.
            var candidata = rectas.FirstOrDefault(c =>
                LongitudCoincide(c, dim.Value) && AnclajesEncajan(c, dim.Anchors));

            if (candidata?.EdgeKey is int k3)
            {
                links.Add(new AlignmentLink(i, k3, AlignmentCertainty.N3Proximidad,
                    "anclajes sobre los extremos y longitud coincidente — PISTA, no identidad"));
                aristasConCota.Add(k3);
            }
            else
            {
                links.Add(new AlignmentLink(i, null, AlignmentCertainty.Ninguna,
                    "ninguna recta visible encaja por identidad ni por proximidad"));
            }
        }

        var visibles = rectas.Select(c => c.EdgeKey!.Value).Distinct().Count();
        var conCota = aristasConCota.Count;
        var sinCotaPct = visibles == 0 ? 0 : (visibles - conCota) * 100.0 / visibles;

        return new AlignmentCoverage(
            view.Name, visibles, conCota,
            links.Count(l => l.EsExacto),
            links.Count(l => l.Certainty == AlignmentCertainty.N3Proximidad),
            sinCotaPct, links);
    }

    /// <summary>Resumen de varias vistas, con el reparto por nivel de certeza — que es lo que el plan
    /// pide publicar: «cada cota lleva su nivel, y un N3 jamás se presenta como hecho».</summary>
    public static string Resumen(IReadOnlyList<AlignmentCoverage> coberturas)
    {
        if (coberturas.Count == 0) return "sin vistas con rectas identificables";

        var links = coberturas.SelectMany(c => c.Links).ToList();
        int Cuenta(AlignmentCertainty c) => links.Count(l => l.Certainty == c);

        var visibles = coberturas.Sum(c => c.RectasVisibles);
        var conCota = coberturas.Sum(c => c.RectasConCota);

        return $"{links.Count} cota(s) lineal(es): " +
               $"N1 {Cuenta(AlignmentCertainty.N1Construccion)} · " +
               $"N2 {Cuenta(AlignmentCertainty.N2Intent)} · " +
               $"N3 {Cuenta(AlignmentCertainty.N3Proximidad)} (probables) · " +
               $"sin enlace {Cuenta(AlignmentCertainty.Ninguna)}; " +
               $"aristas rectas {conCota}/{visibles} con cota " +
               $"({(visibles == 0 ? 0 : (visibles - conCota) * 100.0 / visibles):0}% sin cota, INFORMATIVO)";
    }

    private static bool LongitudCoincide(CurveInfo curva, double valorCotaCm)
    {
        var largo = Longitud(curva);
        return largo > 0 && Math.Abs(largo - valorCotaCm) <= LongitudToleranciaCm;
    }

    private static bool AnclajesEncajan(CurveInfo curva, IReadOnlyList<Point2D> anclajes)
    {
        if (anclajes.Count == 0 || curva.Start is not { } s || curva.End is not { } e) return false;

        // Los DOS extremos deben tener un anclaje cerca: con uno solo, cualquier cota que pase por
        // un vértice se llevaría la arista (y ese es justamente el error que un N3 laxo comete).
        return anclajes.Any(a => Distancia(a, s) <= AnclajeToleranciaCm)
            && anclajes.Any(a => Distancia(a, e) <= AnclajeToleranciaCm);
    }

    private static double Longitud(CurveInfo curva) =>
        curva.Start is { } s && curva.End is { } e ? Distancia(s, e) : 0;

    private static double Distancia(Point2D a, Point2D b) =>
        Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
}
