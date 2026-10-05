namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Decisiones PURAS del acotado de posición de una estructura (extraído de
/// <c>StructureDrawingBuilder</c> en la 37ª tanda, mismo patrón planner/executor que la Fase C de
/// pieza): qué tramos de unión medir en cada eje, cómo repartirlos entre vistas y qué vistas son
/// candidatas para acotar un eje. No conoce Inventor — opera sobre posiciones de modelo (cm) y
/// sobre DESCRIPTORES de proyección que el ejecutor obtiene de <c>ModelToSheetSpace</c>. El
/// ejecutor (<c>StructureDrawingBuilder</c>) aporta la geometría COM (bbox de ocurrencias, curvas
/// ancla, creación de cotas) y consume estas decisiones; así el mismo criterio queda testeado sin
/// Inventor y no puede divergir entre generación y QA.
/// </summary>
public static class StructurePositionPlanner
{
    /// <summary>Posiciones de eje casi idénticas (piezas alineadas o en contacto) se funden en
    /// una sola: por debajo de esta distancia (cm) son la misma unión.</summary>
    public const double MergeTolCm = 1.0;

    /// <summary>Coseno mínimo entre la proyección de un eje del conjunto y el eje de hoja más
    /// cercano para acotar ese eje en esa vista (~0,97 = hasta 14° de desviación). Por debajo, la
    /// cota ortogonal mediría una componente sesgada — el eje se acota en otra vista donde salga
    /// limpio.</summary>
    public const double AxisAlignmentMinCosine = 0.97;

    /// <summary>Un tramo de unión entre dos posiciones de eje (cm de modelo).</summary>
    public readonly record struct ChainSpan(double Pos1, double Pos2);

    /// <summary>Descriptor de cómo una vista proyecta UN eje del conjunto (lo llena el ejecutor
    /// sondeando <c>ModelToSheetSpace</c>): cm de papel por cm de modelo en X e Y de hoja, cuántas
    /// aristas ancla hay en cada orientación, escala de la vista y su prioridad por nombre.</summary>
    public readonly record struct AxisViewProjection(
        string ViewName, int PriorityIndex,
        double UnitPaperX, double UnitPaperY,
        int VerticalEdgeCount, int HorizontalEdgeCount,
        double ViewScale);

    /// <summary>Vista elegida para acotar un eje: su nombre, si la cadena va horizontal (cota
    /// horizontal, anclas verticales) o vertical, y cuántas anclas tiene disponibles.</summary>
    public readonly record struct AxisCandidate(string ViewName, bool HorizontalChain, int PoolCount);

    /// <summary>
    /// Tramos a acotar en un eje a partir de las posiciones reales de las piezas (sus límites
    /// min/max): funde posiciones casi idénticas y añade el total de envolvente como último tramo
    /// (el de mayor longitud → acaba en la fila exterior al colocarse, por el orden ascendente por
    /// longitud del ejecutor). Medir entre LÍMITES de pieza, no entre centros: la unión se define
    /// por dónde empiezan/terminan las piezas, y ahí sí hay aristas visibles que sirvan de ancla.
    ///
    /// ESQUEMA (F1a, 86ª-ter — siguientes.txt motor 3 EJECUTADO): con
    /// <see cref="Dimensioning.DimensionScheme.Chain"/> los tramos son CONSECUTIVOS (50/50/50 —
    /// comportamiento de siempre); con <see cref="Dimensioning.DimensionScheme.Baseline"/> todos
    /// salen de la MISMA referencia (el primer límite = datum del eje: 50/100/150…), el esquema
    /// que no acumula tolerancias de montaje. La cobertura de unión del QA sigue coherente por
    /// anti-divergencia: sus tramos esperados son LOS DE ESTE PLAN, sea cual sea el esquema.
    /// </summary>
    public static List<ChainSpan> BuildChainTargets(
        IEnumerable<double> boundaries, double overallMin, double overallMax,
        Dimensioning.DimensionScheme scheme = Dimensioning.DimensionScheme.Chain)
    {
        var sorted = boundaries.OrderBy(c => c).ToList();
        var merged = new List<double>();
        foreach (var c in sorted)
        {
            if (merged.Count == 0 || c - merged[^1] > MergeTolCm)
                merged.Add(c);
        }

        var targets = new List<ChainSpan>();
        for (var i = 1; i < merged.Count; i++)
        {
            if (scheme == Dimensioning.DimensionScheme.Baseline)
            {
                // Todas desde el datum del eje. El tramo datum→último límite se omite si
                // coincide con la envolvente global (se añade abajo): sería la misma cota.
                if (i == merged.Count - 1 &&
                    Math.Abs(merged[0] - overallMin) <= MergeTolCm &&
                    Math.Abs(merged[i] - overallMax) <= MergeTolCm)
                    continue;
                targets.Add(new ChainSpan(merged[0], merged[i]));
            }
            else
            {
                targets.Add(new ChainSpan(merged[i - 1], merged[i])); // consecutivas (cadena)
            }
        }

        if (merged.Count >= 2)
            targets.Add(new ChainSpan(overallMin, overallMax));

        return targets;
    }

    /// <summary>
    /// Reparte los tramos entre las vistas dadas por round-robin ordenado por punto medio (mismo
    /// criterio estable de siempre): así los tramos consecutivos se alternan de vista y ninguna se
    /// satura. El orden de <paramref name="viewNames"/> es el que fija el planner de candidatas.
    /// </summary>
    public static Dictionary<string, List<ChainSpan>> Distribute(
        IReadOnlyList<ChainSpan> targets, params string[] viewNames)
    {
        var result = viewNames.ToDictionary(n => n, _ => new List<ChainSpan>());
        var i = 0;
        foreach (var t in targets.OrderBy(t => (t.Pos1 + t.Pos2) / 2.0))
            result[viewNames[i++ % viewNames.Length]].Add(t);
        return result;
    }

    /// <summary>Un punto ancla candidato en papel: <paramref name="Pos"/> es su coordenada sobre
    /// el eje de la cadena (X en cadenas horizontales, Y en verticales) y <paramref name="Perp"/>
    /// la otra coordenada — necesaria para trazar la línea auxiliar real (ancla → línea de cota)
    /// y poder comprobar cruces ANTES de crear la cota.</summary>
    public readonly record struct AnchorPoint(double Pos, double Perp);

    /// <summary>Par de anclas elegido + los segmentos que la cota DIBUJARÍA (dos auxiliares +
    /// línea de cota): el ejecutor los registra como "colocados" para las siguientes.</summary>
    public readonly record struct AnchorPairPlan(int IndexA, int IndexB, LayoutSegment[] Segments);

    /// <summary>Dos anclas a menos de esto (en ambas coordenadas) son el mismo punto físico —
    /// un par degenerado no puede acotar nada.</summary>
    public const double SamePointToleranceCm = 0.05;

    /// <summary>
    /// Elige el par de anclas para un tramo (pata 3 del mini-proyecto de cobertura, 41ª tanda):
    /// entre las candidatas cercanas a cada extremo (<paramref name="candidatesA"/>/<paramref
    /// name="candidatesB"/>, ya filtradas por radio de búsqueda), devuelve el par MÁS CERCANO a
    /// los extremos teóricos cuya geometría dibujada (auxiliar A + auxiliar B + línea de cota, a
    /// la altura <paramref name="lineCoord"/>) NO cruce ninguna cota de posición ya colocada
    /// (<paramref name="placedSegments"/>). Con esto, el rescate por vértices (pata 1) deja de
    /// pagar el precio que hundió el experimento de la 39ª: cada cota nueva añadía cruces (−2 en
    /// QA) que superaban lo que aportaba su cobertura (~6/esperados con el QA proporcional).
    /// Devuelve null si TODOS los pares cruzan — el ejecutor sacrifica el tramo (contado como
    /// `cruce` en la cobertura): mejor un hueco honesto que un plano enmarañado.
    /// </summary>
    public static AnchorPairPlan? SelectNonCrossingAnchorPair(
        IReadOnlyList<AnchorPoint> candidatesA,
        IReadOnlyList<AnchorPoint> candidatesB,
        double targetA, double targetB,
        bool horizontalChain, double lineCoord,
        IReadOnlyList<LayoutSegment> placedSegments)
    {
        // Pares ordenados por cercanía combinada a los extremos teóricos del tramo — el primer
        // par limpio es también el más fiel a la medida que se quiere expresar.
        var pairs = new List<(int A, int B, double Dist)>(candidatesA.Count * candidatesB.Count);
        for (var a = 0; a < candidatesA.Count; a++)
            for (var b = 0; b < candidatesB.Count; b++)
                pairs.Add((a, b, Math.Abs(candidatesA[a].Pos - targetA) + Math.Abs(candidatesB[b].Pos - targetB)));

        foreach (var (a, b, _) in pairs.OrderBy(p => p.Dist))
        {
            var pa = candidatesA[a];
            var pb = candidatesB[b];

            // Par degenerado: las dos anclas son el mismo punto físico.
            if (Math.Abs(pa.Pos - pb.Pos) < SamePointToleranceCm &&
                Math.Abs(pa.Perp - pb.Perp) < SamePointToleranceCm)
                continue;

            var segments = BuildDimensionSegments(pa, pb, horizontalChain, lineCoord);

            var crosses = false;
            foreach (var segment in segments)
            {
                foreach (var placed in placedSegments)
                {
                    if (SheetGeometry.SegmentsCross(segment, placed)) { crosses = true; break; }
                }
                if (crosses) break;
            }

            if (!crosses)
                return new AnchorPairPlan(a, b, segments);
        }

        return null;
    }

    /// <summary>
    /// ⭐ **EL PAR MÁS FIEL, CRUCE O NO** (97ª, orden del usuario: *«por cruces no se puede
    /// descartar ninguna cota, solo recolocarla»*).
    ///
    /// <see cref="SelectNonCrossingAnchorPair"/> devuelve null cuando TODOS los pares cruzan, y el
    /// ejecutor sacrificaba el tramo. Para una cota de **montaje** eso no es aceptable: la medida
    /// que dice dónde va una pieza no puede desaparecer porque su línea se cruce con otra. Este
    /// método es el último recurso — el par más cercano a los extremos teóricos, sin mirar cruces,
    /// **con sus segmentos**, para que el llamador los registre igual y las siguientes cotas sí los
    /// esquiven.
    ///
    /// El orden de preferencia del ejecutor es: par limpio → subir de fila (recolocar) → este.
    /// El cruce resultante es un defecto **visible** que el QA puntúa; una medida ausente no la ve
    /// nadie. Devuelve null solo si no hay ningún par no degenerado.
    /// </summary>
    public static AnchorPairPlan? NearestAnchorPair(
        IReadOnlyList<AnchorPoint> candidatesA,
        IReadOnlyList<AnchorPoint> candidatesB,
        double targetA, double targetB,
        bool horizontalChain, double lineCoord)
    {
        var pairs = new List<(int A, int B, double Dist)>(candidatesA.Count * candidatesB.Count);
        for (var a = 0; a < candidatesA.Count; a++)
            for (var b = 0; b < candidatesB.Count; b++)
                pairs.Add((a, b, Math.Abs(candidatesA[a].Pos - targetA) + Math.Abs(candidatesB[b].Pos - targetB)));

        foreach (var (a, b, _) in pairs.OrderBy(p => p.Dist))
        {
            var pa = candidatesA[a];
            var pb = candidatesB[b];
            if (Math.Abs(pa.Pos - pb.Pos) < SamePointToleranceCm &&
                Math.Abs(pa.Perp - pb.Perp) < SamePointToleranceCm)
                continue;   // degenerado: no puede acotar nada, ni cruzando
            return new AnchorPairPlan(a, b, BuildDimensionSegments(pa, pb, horizontalChain, lineCoord));
        }

        return null;
    }

    // Los tres segmentos que la cota de posición dibuja: auxiliar desde cada ancla hasta la
    // línea de cota (que corre a lineCoord, perpendicular a la cadena) + la propia línea de
    // cota entre ambas auxiliares. Misma aproximación que usan optimizador y QA (LinearShape).
    private static LayoutSegment[] BuildDimensionSegments(
        AnchorPoint a, AnchorPoint b, bool horizontalChain, double lineCoord)
    {
        var segments = new List<LayoutSegment>(3);

        if (horizontalChain)
        {
            AddIfNotDegenerate(segments, a.Pos, a.Perp, a.Pos, lineCoord);
            AddIfNotDegenerate(segments, b.Pos, b.Perp, b.Pos, lineCoord);
            AddIfNotDegenerate(segments, a.Pos, lineCoord, b.Pos, lineCoord);
        }
        else
        {
            AddIfNotDegenerate(segments, a.Perp, a.Pos, lineCoord, a.Pos);
            AddIfNotDegenerate(segments, b.Perp, b.Pos, lineCoord, b.Pos);
            AddIfNotDegenerate(segments, lineCoord, a.Pos, lineCoord, b.Pos);
        }

        return segments.ToArray();
    }

    private static void AddIfNotDegenerate(List<LayoutSegment> into, double ax, double ay, double bx, double by)
    {
        if (Math.Abs(ax - bx) > 1e-6 || Math.Abs(ay - by) > 1e-6)
            into.Add(new LayoutSegment(ax, ay, bx, by));
    }

    /// <summary>
    /// Vistas candidatas para acotar un eje, ya ordenadas y limitadas a 2 (principal + reintento).
    /// Una vista sirve si el eje se proyecta con tamaño real (no en la dirección de la cámara), lo
    /// hace ALINEADO con un eje de hoja (para que la cota ortogonal mida la distancia real, no una
    /// componente sesgada) y tiene ≥2 aristas ancla en la orientación que le toca. Orden: prioridad
    /// por nombre y, a igualdad, más anclas disponibles. Réplica exacta del criterio previo del
    /// ejecutor — refactor de comportamiento idéntico.
    /// </summary>
    public static List<AxisCandidate> SelectAxisCandidates(
        IReadOnlyList<AxisViewProjection> projections, double minAlignmentCosine)
    {
        return projections
            .Select(p =>
            {
                var horizontalChain = Math.Abs(p.UnitPaperX) >= Math.Abs(p.UnitPaperY);
                var magnitude = Math.Sqrt(p.UnitPaperX * p.UnitPaperX + p.UnitPaperY * p.UnitPaperY);
                var alignment = magnitude > 1e-9
                    ? Math.Max(Math.Abs(p.UnitPaperX), Math.Abs(p.UnitPaperY)) / magnitude
                    : 0.0;
                var poolCount = horizontalChain ? p.VerticalEdgeCount : p.HorizontalEdgeCount;
                return (Proj: p, HorizontalChain: horizontalChain, Magnitude: magnitude, Alignment: alignment, PoolCount: poolCount);
            })
            .Where(c => c.Magnitude > 0.5 * c.Proj.ViewScale && c.PoolCount >= 2 && c.Alignment >= minAlignmentCosine)
            .OrderBy(c => c.Proj.PriorityIndex)
            .ThenByDescending(c => c.PoolCount)
            .Take(2)
            .Select(c => new AxisCandidate(c.Proj.ViewName, c.HorizontalChain, c.PoolCount))
            .ToList();
    }
}
