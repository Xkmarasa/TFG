using InventorDrawingAutomation.Core.Drafting;

namespace InventorDrawingAutomation.Core.Pke;

// ─────────────────────────────────────────────────────────────────────────────
//  PKE v3/D6 (92ª-ter, orden del usuario) — CONOCIMIENTO DE SELECCIÓN DE VISTAS
//  a TRES NIVELES: fabricación · conjunto · montaje. La partición F25 vigente
//  agrupaba «conjunto-montaje» en un solo saco y eso DILUYE el criterio: un plano
//  de conjunto acotado y uno de despiece/montaje se dibujan distinto (el primero
//  posiciona con cotas; el segundo identifica con globos). Aquí: el clasificador
//  de nivel (con la SEÑAL que usó — jamás adivina) y la RECETA DE VISTAS por
//  (familia × nivel), que es lo directamente replicable por el generador.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Los TRES niveles de plano (D6). `SinSenal` cuando los datos no permiten decidir —
/// se inventaría, no se inventa.</summary>
public static class PlanoLevel
{
    public const string Fabricacion = "fabricacion";   // pieza (.ipt): cómo se FABRICA
    public const string Conjunto = "conjunto";         // .iam ACOTADO: cómo queda ENSAMBLADO
    public const string Montaje = "montaje";           // .iam despiece/globos: qué se MONTA
    public const string SinSenal = "sin-senal";

    public static readonly IReadOnlyList<string> Todos = new[] { Fabricacion, Conjunto, Montaje };

    /// <summary>Compatibilidad con la partición F25 v1 («conjunto-montaje» en un saco).</summary>
    public static string ToLegacyType(string level) => level switch
    {
        Fabricacion => "fabricacion",
        Conjunto or Montaje => "conjunto-montaje",
        _ => "sin-modelo",
    };
}

/// <summary>El veredicto del clasificador: nivel + la SEÑAL que lo determinó + confianza.
/// La señal se guarda para poder auditar (y para saber qué señal falta comprar).</summary>
public sealed record PlanoLevelVerdict(string Level, string Signal, double Confidence);

/// <summary>
/// D6 — clasificación a tres niveles con las señales que HOY existen, por orden de fuerza:
/// (1) sufijo del nombre generado (`_Despiece`/`_Acotado`), (2) extensión del modelo
/// (.ipt ⇒ fabricación), (3) <b>GLOBOS</b> en un .iam (D7b, 92ª-nonies) y (4) cotas en un .iam.
/// <para><b>Por qué los globos y no la tabla</b> (medido en la re-extracción D7, 29-07): la lista
/// de piezas está en el <b>93-100 % de TODOS los planos</b> de la casa —también en los de
/// fabricación de una sola pieza—, así que no discrimina nada; es la ficha de material del plano,
/// no una marca de montaje. El globo sí: identifica componentes, que es justo lo que hace un
/// despiece y no hace un conjunto acotado.</para>
/// <para><b>Compatibilidad</b>: `BalloonCount` es null en todo `decisions.json` anterior a D7b, y
/// entonces se cae a la regla vieja (cotas sí/no) tal cual. Un plano donde los globos SÍ se
/// leyeron y salen 0, y que tampoco tiene cotas, no identifica ni posiciona: es `SinSenal`, no
/// «montaje» por descarte — ese descarte es el que metía un plano suelto (AIRPUSH) en un nivel
/// que en realidad estaba vacío.</para>
/// </summary>
public static class PlanoLevelClassifier
{
    public static PlanoLevelVerdict Classify(
        string planoName, string? modelExtension, int totalDimensions, DocumentFingerprint? document)
    {
        if (planoName.EndsWith("_Despiece", StringComparison.OrdinalIgnoreCase))
            return new PlanoLevelVerdict(PlanoLevel.Montaje, "nombre:_Despiece", 0.95);
        if (planoName.EndsWith("_Acotado", StringComparison.OrdinalIgnoreCase))
            return new PlanoLevelVerdict(PlanoLevel.Conjunto, "nombre:_Acotado", 0.95);

        var ext = modelExtension?.ToLowerInvariant();
        if (ext == ".ipt")
            return new PlanoLevelVerdict(PlanoLevel.Fabricacion, "modelo:.ipt", 0.95);

        if (ext == ".iam")
        {
            var globos = document?.BalloonCount;   // null = el lector no lo trajo (pre-D7b)
            if (globos is int leidos)
                return leidos > 0
                    // Identifica componentes: es un despiece/montaje. La señal fuerte que faltaba.
                    ? new PlanoLevelVerdict(PlanoLevel.Montaje, "modelo:.iam+globos", 0.9)
                    : totalDimensions > 0
                        // Posiciona con cotas y NO identifica: conjunto acotado, ahora con las dos
                        // señales de acuerdo (antes solo se sabía que tenía cotas).
                        ? new PlanoLevelVerdict(PlanoLevel.Conjunto, "modelo:.iam+cotas+sin-globos", 0.9)
                        // Ni globos ni cotas: no hace ninguna de las dos cosas. Declararlo.
                        : new PlanoLevelVerdict(PlanoLevel.SinSenal, "modelo:.iam+sin-globos+sin-cotas", 0.0);

            return totalDimensions > 0
                ? new PlanoLevelVerdict(PlanoLevel.Conjunto, "modelo:.iam+cotas", 0.75)
                // Regla histórica (sin señal de globos): aproximación, y así se declara.
                : new PlanoLevelVerdict(PlanoLevel.Montaje, "modelo:.iam+sin-cotas", 0.6);
        }

        // Sin extensión de modelo no hay forma honesta de decidir: la geometría de un plano de
        // pieza y la de un conjunto acotado se parecen demasiado en la firma de documento.
        return new PlanoLevelVerdict(PlanoLevel.SinSenal, document == null ? "sin-datos" : "sin-modelo", 0.0);
    }
}

/// <summary>
/// D6 — la RECETA DE VISTAS de un plano: qué vistas eligió el delineante. `Shape` es la forma
/// CANÓNICA (minable, pocas clases); los contadores exactos son lo que el generador replica.
/// </summary>
public sealed record ViewRecipe(
    string PlanoId, string Family, string Level,
    int ViewCount, int OrthoCount, int IsoCount, int SectionCount, int DetailCount,
    double ScaleModal, double MainViewAreaPct, double SheetOccupationPct, int TotalDimensions,
    // CRIT-E (93ª-sexies): los ejes FINOS del estrato. El minado estratificado demostró que
    // (familia × nivel) MEZCLA criterios distintos — la misma chapa simple lleva 1-2 vistas sin
    // sección en Estructuras y 3-4 CON sección en Tolvas, y dentro de Estructuras la complejidad
    // parte el criterio (simple 1-2 vs media 5+). Null = eje ciego, declarado, nunca inventado.
    string? TipoPieza = null, string? Complejidad = null)
{
    /// <summary>La forma canónica del documento — el vocabulario de «qué vistas» minable.
    /// Orden de prioridad: lo que DOMINA la lectura del plano manda.</summary>
    public string Shape =>
        ViewCount <= 1 ? "vista-unica"
        : SectionCount >= 2 ? "multiseccion"
        : SectionCount == 1 ? "principal-mas-seccion"
        : DetailCount >= 2 ? "multidetalle"
        : DetailCount == 1 ? "principal-mas-detalle"
        : OrthoCount >= 4 ? "multivista-ortogonal"
        : OrthoCount == 0 && IsoCount >= 1 ? "solo-isometricas"
        : "principal-mas-iso";

    /// <summary>La receta exacta, legible («o6+i3+s2+d1»): lo que hay que reproducir.</summary>
    public string Formula =>
        $"o{OrthoCount}+i{IsoCount}+s{SectionCount}+d{DetailCount}";

    /// <param name="ficha">Ficha del modelo (P3b) de ESTE plano, si la hay: de ella salen los
    /// ejes finos del estrato (CRIT-E). Sin ficha, los ejes van null y la receta se mina —y se
    /// consume— al alcance histórico (familia × nivel).</param>
    public static ViewRecipe? From(
        string planoId, string family, string level, DraftingDecisionSet set,
        Calibration.ModelCard? ficha = null)
    {
        if (set.Document is not { } d) return null;

        // CRIT-E: el estrato de este plano. El tipo sale de la MISMA regla que usa el generador
        // (PartFamilyClassifier vía el resolutor); la complejidad, de la banda medida por cotas.
        string? tipo = null;
        if (ficha != null &&
            Calibration.CalibrationFamilyResolver.FromModelCard(ficha).Family is { } f)
            tipo = f.ToString();

        var complejidad = DecisionMining.ComplexityBands.Of(set.Signature.TotalDimensions);

        return new ViewRecipe(planoId, family, level,
            d.ViewCount, d.OrthoCount, d.IsoCount, d.SectionCount, d.DetailCount,
            d.ScaleModal, d.MainViewAreaPct, d.SheetOccupationPct, set.Signature.TotalDimensions,
            tipo, complejidad);
    }
}

/// <summary>
/// D6 — el PATRÓN de vistas de un (familia × nivel): la prescripción replicable. Umbral propio:
/// esto NO es conocimiento LLM sino medida determinista sobre los planos del delineante, así que
/// el listón es el del minado determinista (soporte ≥8), no el de decenas del FactMiner.
/// </summary>
public sealed record ViewRecipePattern(
    string Family, string Level, string ModalShape, double ShapePct, int Support,
    int MedianViews, int MedianOrtho, int MedianIso, int MedianSection, int MedianDetail,
    double ModalScale, double MedianMainViewAreaPct, double MedianOccupationPct,
    double PctConSeccion, double PctConDetalle, double PctConIso, double MedianDimensions,
    // CRIT-E: el ESTRATO de esta receta. Null en ambos = la receta histórica (familia × nivel).
    string? TipoPieza = null, string? Complejidad = null)
{
    /// <summary>¿Es una receta de estrato FINO (más específica que familia × nivel)?</summary>
    public bool EsFina => TipoPieza != null || Complejidad != null;

    /// <summary>Especificidad para ordenar: la receta más fina gana sobre la más general.</summary>
    public int Especificidad => (TipoPieza != null ? 1 : 0) + (Complejidad != null ? 1 : 0);

    /// <summary>Clave legible del estrato.</summary>
    public string StratumKey => $"{Family}×{Level}×{TipoPieza ?? "*"}×{Complejidad ?? "*"}";

    /// <summary>La receta que el generador debe reproducir para esta familia y nivel.</summary>
    public string Prescription =>
        $"[{Family}×{Level}] {ModalShape} ({ShapePct:0}% de {Support}) → " +
        $"o{MedianOrtho}+i{MedianIso}+s{MedianSection}+d{MedianDetail} " +
        $"({MedianViews} vistas, escala {ModalScale:0.###}, principal {MedianMainViewAreaPct:0}%, " +
        $"hoja {MedianOccupationPct:0}%, {MedianDimensions:0} cotas) — " +
        $"sección {PctConSeccion:0}% · detalle {PctConDetalle:0}% · iso {PctConIso:0}%";
}

/// <summary>D6 — minería de recetas de vistas por (familia × nivel).</summary>
public static class ViewRecipeMiner
{
    /// <summary>Mismo listón que el minado determinista de la casa (D6/MinSupport 8).</summary>
    public const int MinSupport = 8;

    /// <summary>
    /// CRIT-E (93ª-sexies) — MINADO POR ESTRATO, con degradación. La versión histórica agrupaba
    /// solo por (familia × nivel), y el minado estratificado DEMOSTRÓ que eso mezcla criterios:
    /// la misma chapa simple es 1-2 vistas sin sección en Estructuras y 3-4 con sección en
    /// Tolvas; y dentro de Estructuras, la complejidad la parte (simple 1-2 vs media 5+). El
    /// 49 % de «sección» en Estructuras×fabricación no era la respuesta de nadie: era el
    /// promedio de dos criterios.
    ///
    /// Se emiten TODAS las recetas con soporte, de la más fina a la más general: el consumidor
    /// (<see cref="VirtualDrafter.ViewRecipeStrategy"/>) elige la más específica que aplique y
    /// degrada sola si esa pieza no tiene ficha. Las generales SIGUEN emitiéndose — así ningún
    /// consumidor se queda sin receta y el comportamiento previo está contenido.
    /// </summary>
    public static IReadOnlyList<ViewRecipePattern> Mine(
        IReadOnlyList<ViewRecipe> recipes, int minSupport = MinSupport)
    {
        var vivas = recipes.Where(r => r.Level != PlanoLevel.SinSenal).ToList();

        // Los tres niveles de estrato, del más fino al más general. Cada uno se mina completo:
        // una receta fina NO sustituye a la general, la COMPLEMENTA (el consumidor prioriza).
        var claves = new (Func<ViewRecipe, (string, string, string?, string?)> Key, string Nombre)[]
        {
            (r => (r.Family, r.Level, r.TipoPieza, r.Complejidad), "familia×nivel×tipo×complejidad"),
            (r => (r.Family, r.Level, r.TipoPieza, null), "familia×nivel×tipo"),
            (r => (r.Family, r.Level, null, null), "familia×nivel"),
        };

        var patterns = new List<ViewRecipePattern>();
        foreach (var (key, _) in claves)
            patterns.AddRange(MineByKey(vivas, key, minSupport));

        // Un plano sin ejes finos produce la MISMA clave en los tres niveles: se deduplica por
        // estrato (quedándose con la primera, que por el orden de minado es la más fina).
        return patterns
            .GroupBy(p => p.StratumKey, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderByDescending(p => p.Especificidad)
            .ThenBy(p => p.Family, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Level, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static List<ViewRecipePattern> MineByKey(
        IReadOnlyList<ViewRecipe> recipes,
        Func<ViewRecipe, (string Family, string Level, string? Tipo, string? Complejidad)> key,
        int minSupport)
    {
        var patterns = new List<ViewRecipePattern>();
        foreach (var group in recipes
                     .GroupBy(key)
                     .OrderBy(g => g.Key.Family, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(g => g.Key.Level, StringComparer.OrdinalIgnoreCase))
        {
            var members = group.ToList();
            if (members.Count < minSupport) continue;

            var modal = members.GroupBy(r => r.Shape, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase).First();

            patterns.Add(new ViewRecipePattern(
                group.Key.Family, group.Key.Level, modal.Key,
                100.0 * modal.Count() / members.Count, members.Count,
                (int)Math.Round(Median(members.Select(r => (double)r.ViewCount))),
                (int)Math.Round(Median(members.Select(r => (double)r.OrthoCount))),
                (int)Math.Round(Median(members.Select(r => (double)r.IsoCount))),
                (int)Math.Round(Median(members.Select(r => (double)r.SectionCount))),
                (int)Math.Round(Median(members.Select(r => (double)r.DetailCount))),
                members.GroupBy(r => r.ScaleModal).OrderByDescending(g => g.Count())
                       .ThenByDescending(g => g.Key).First().Key,
                Median(members.Select(r => r.MainViewAreaPct)),
                Median(members.Select(r => r.SheetOccupationPct)),
                100.0 * members.Count(r => r.SectionCount > 0) / members.Count,
                100.0 * members.Count(r => r.DetailCount > 0) / members.Count,
                100.0 * members.Count(r => r.IsoCount > 0) / members.Count,
                Median(members.Select(r => (double)r.TotalDimensions)),
                group.Key.Tipo, group.Key.Complejidad));
        }
        return patterns;
    }

    /// <summary>El DELTA de receta entre el plano del motor y el del delineante para el mismo
    /// nivel: exactamente «dónde mi motor se comporta distinto» (D4), en vistas.</summary>
    public static IReadOnlyList<string> Delta(ViewRecipe human, ViewRecipe engine)
    {
        var diffs = new List<string>();
        void Cmp(string what, int h, int e)
        {
            if (h != e) diffs.Add($"{what}: humano {h} vs motor {e}");
        }
        Cmp("ortogonales", human.OrthoCount, engine.OrthoCount);
        Cmp("isometricas", human.IsoCount, engine.IsoCount);
        Cmp("secciones", human.SectionCount, engine.SectionCount);
        Cmp("detalles", human.DetailCount, engine.DetailCount);
        Cmp("cotas", human.TotalDimensions, engine.TotalDimensions);
        if (!string.Equals(human.Shape, engine.Shape, StringComparison.OrdinalIgnoreCase))
            diffs.Insert(0, $"forma: humano {human.Shape} vs motor {engine.Shape}");
        return diffs;
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        if (sorted.Count == 0) return 0;
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2.0;
    }
}
