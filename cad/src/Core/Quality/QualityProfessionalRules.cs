using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Quality;

// ─────────────────────────────────────────────────────────────────────────────
//  Reglas PROFESIONALES de acotación (plan "Reglas profesionales" v1.0, 2026-07-14, Xavi):
//  checks de OFICIO que un delineante haría de un vistazo — jerarquía, familias, estilo de
//  líneas, vistas alineadas, detalles bien colocados, tolerancias agrupadas. Todo PURO (sin
//  COM), con tests; la capa Inventor solo extrae la geometría final y llama aquí.
//
//  CONTRATO (PRO-17/18 + gate §10 del plan): los hallazgos se emiten como WARNINGS con
//  categoría `pro-*` para que el delineante los VEA en el informe, pero (a) NO penalizan el
//  score (sus categorías no están en CategoryPenalties) y (b) el BANCO los EXCLUYE del gating
//  de warnings (QualityBaseline resta ProWarningCount) — "warnings nuevos permitidos si son de
//  reglas PRO". Su recuento viaja como métrica informativa (`pro_avisos` → columna del banco
//  y deltas). El plan §9 pedía 5 ficheros; viven como 5 CLASES pequeñas en este módulo
//  (coding-standards: cohesión antes que ficheros de 30 líneas).
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Certeza de una regla profesional (revisión del usuario, 98ª): no todas las reglas
/// tienen la misma solidez y el sistema no debe tratarlas como si la tuvieran.
/// **High** = defecto objetivo (jerarquía invertida, auxiliares cruzadas, detalle pisando vistas) ·
/// **Medium** = señal de oficio CON excepciones legítimas (familias mezcladas — un delineante puede
/// mezclar `Ø20 · 120 · 250` en una zona si es lo más claro; vistas desalineadas — proximidad
/// geométrica ≠ misma fila funcional; umbrales fijos sin calibrar) ·
/// **Low** = heurística exploratoria sin la semántica que necesitaría (tolerancias dispersas: la
/// pregunta correcta es «¿hay razón semántica para agruparlas?» y el analizador no la recibe).
/// La confianza NO cambia score ni gating (pro-* sigue sin puntuar): su consumidor es la medición
/// sobre el corpus HUMANO — qué reglas respeta realmente el delineante — y la calibración posterior.</summary>
public enum ProConfidence { High, Medium, Low }

/// <summary>Un hallazgo de una regla profesional — nunca una acción ni una penalización.</summary>
public sealed record ProFinding(string Category, string Message,
    ProConfidence Confidence = ProConfidence.High);

/// <summary>Categorías `pro-*` (el prefijo es el contrato con el banco: warnings excluidos del
/// gating) y utilidades compartidas de las reglas.</summary>
public static class QualityProfessionalRules
{
    public const string Prefix = "pro-";

    public const string JerarquiaInvertida = "pro-jerarquia-invertida"; // PRO-01/02
    public const string AgrupacionFamilias = "pro-agrupacion-familias"; // PRO-03/04
    public const string EstiloLineas       = "pro-estilo-lineas";       // PRO-05/07
    public const string VistasDesalineadas = "pro-vistas-desalineadas"; // PRO-09
    public const string DetalleColocacion  = "pro-detalle-colocacion";  // PRO-11
    public const string Tolerancias        = "pro-tolerancias";         // PRO-14/16

    // Tope de hallazgos por categoría: un plano malo no debe ahogar el informe — los tres
    // primeros casos bastan para accionar; el resto se resume en un hallazgo agregado.
    public const int MaxFindingsPerCategory = 3;

    /// <summary>Recorta a <see cref="MaxFindingsPerCategory"/> por categoría, resumiendo el
    /// exceso en un hallazgo final («… y N caso(s) más»). Determinista (conserva el orden). El
    /// hallazgo agregado HEREDA la confianza más alta de los recortados de su categoría (98ª):
    /// con el default High contaminaba la estadística del corpus (`--pro-corpus`) haciendo
    /// aparecer confianzas que la regla nunca emitió.</summary>
    public static List<ProFinding> Cap(IEnumerable<ProFinding> findings)
    {
        var result = new List<ProFinding>();
        var counts = new Dictionary<string, int>();
        var overflow = new Dictionary<string, int>();
        var overflowConfidence = new Dictionary<string, ProConfidence>();

        foreach (var f in findings)
        {
            var n = counts.GetValueOrDefault(f.Category);
            if (n < MaxFindingsPerCategory)
            {
                result.Add(f);
                counts[f.Category] = n + 1;
            }
            else
            {
                overflow[f.Category] = overflow.GetValueOrDefault(f.Category) + 1;
                // High < Medium < Low en el enum: la "más alta" es el mínimo numérico.
                var seen = overflowConfidence.TryGetValue(f.Category, out var c) ? c : f.Confidence;
                overflowConfidence[f.Category] = (ProConfidence)Math.Min((int)seen, (int)f.Confidence);
            }
        }

        foreach (var (category, extra) in overflow)
            result.Add(new ProFinding(category, $"… y {extra} caso(s) más de {category}.",
                overflowConfidence[category]));

        return result;
    }

    /// <summary>Agrupa índices por proximidad del centro de su caja en un eje (filas si
    /// <paramref name="byY"/>, columnas si no) — la misma noción de "casi alineados" del
    /// alineador de textos. Cajas null no participan. Greedy determinista sobre el orden del
    /// eje.</summary>
    public static List<List<int>> GroupByAxis(IReadOnlyList<LayoutBox?> boxes, double tolerance, bool byY)
    {
        var indexed = new List<(int Index, double Center)>();
        for (var i = 0; i < boxes.Count; i++)
        {
            if (boxes[i] is not LayoutBox b) continue;
            indexed.Add((i, byY ? (b.MinY + b.MaxY) / 2.0 : (b.MinX + b.MaxX) / 2.0));
        }
        indexed.Sort((a, b) => a.Center.CompareTo(b.Center));

        var groups = new List<List<int>>();
        var g = 0;
        while (g < indexed.Count)
        {
            var group = new List<int> { indexed[g].Index };
            var sum = indexed[g].Center;
            var h = g + 1;
            while (h < indexed.Count && Math.Abs(indexed[h].Center - sum / group.Count) <= tolerance)
            {
                group.Add(indexed[h].Index);
                sum += indexed[h].Center;
                h++;
            }
            g = h;
            groups.Add(group);
        }
        return groups;
    }
}

/// <summary>Familia de una cota para la agrupación de oficio (PRO-03). Simplificación honesta
/// de la tabla del plan: espesores/alturas/longitudes exigen semántica que el QA no tiene; la
/// orientación (H/V) y el tipo (radial/angular) son la parte decidible desde la geometría.</summary>
public enum ProFamily { LinealHorizontal, LinealVertical, Radial, Angular, Otra }

/// <summary>Lo que las reglas de cota necesitan de UNA cota, ya extraído de COM: etiqueta
/// legible, caja de texto (null si ilegible), forma dibujada, familia y si lleva tolerancia
/// (detector compartido del clasificador — anti-divergencia).</summary>
public sealed record ProDimensionInfo(
    string Label, LayoutBox? TextBox, DimensionShape? Shape, ProFamily Family, bool HasTolerance);

/// <summary>PRO-01/02 (jerarquía), PRO-03/04 (familias) y PRO-05/07 (estilo de líneas).</summary>
public static class ProfessionalDimensionAnalyzer
{
    // Umbrales del plan §4: auxiliar larga > 10 cm; corta < 0,5 cm (con piso de 0,05 para no
    // contar degeneradas de la proyección).
    public const double AuxLongCm  = 10.0;
    public const double AuxShortCm = 0.5;
    private const double AuxDegenerateCm = 0.05;

    /// <summary>PRO-01/02: pares de lineales anidadas (misma orientación, mismo lado, tramos
    /// solapados) cuyo orden quedó INVERTIDO en el plano final — la menor por fuera de la
    /// mayor. Misma geometría que optimizó el layout (SignedDepthOf compartido).</summary>
    public static List<ProFinding> FindInvertedHierarchy(IReadOnlyList<ProDimensionInfo> dims)
    {
        var items = dims
            .Select(d => new DimensionLayoutOptimizer.Item(
                d.TextBox ?? default, HorizontalText: true, Shape: d.Shape))
            .ToList();

        var findings = new List<ProFinding>();
        foreach (var pair in DimensionLayoutOptimizer.ComputeOrderPairs(items))
        {
            if (dims[pair.Inner].Shape is not LinearShape inner ||
                dims[pair.Outer].Shape is not LinearShape outer)
                continue;

            var separation = pair.Sign *
                (DimensionLayoutOptimizer.SignedDepthOf(outer) - DimensionLayoutOptimizer.SignedDepthOf(inner));
            if (separation < DimensionLayoutOptimizer.OrderSeparationCm)
            {
                findings.Add(new ProFinding(QualityProfessionalRules.JerarquiaInvertida,
                    $"'{dims[pair.Inner].Label}' (menor) quedó por FUERA de '{dims[pair.Outer].Label}' " +
                    "(mayor) en el mismo lado — jerarquía del delineante invertida (PRO-01/02)."));
            }
        }
        return QualityProfessionalRules.Cap(findings);
    }

    /// <summary>PRO-03/04: filas (y columnas) de textos donde conviven cotas de familias
    /// distintas — p.ej. un radio en mitad de una fila de longitudes.</summary>
    public static List<ProFinding> FindMixedFamilies(IReadOnlyList<ProDimensionInfo> dims, double toleranceCm)
    {
        var findings = new List<ProFinding>();
        var boxes = dims.Select(d => d.TextBox).ToList();

        foreach (var byY in new[] { true, false })
        {
            foreach (var group in QualityProfessionalRules.GroupByAxis(boxes, toleranceCm, byY))
            {
                if (group.Count < 2) continue;

                var families = group
                    .Select(i => dims[i].Family)
                    .Where(f => f != ProFamily.Otra)
                    .Distinct()
                    .ToList();
                if (families.Count < 2) continue;

                var labels = string.Join(", ", group.Take(4).Select(i => $"'{dims[i].Label}'"));
                // MEDIUM (98ª): indicador de POSIBLE mala agrupación, no error — un delineante
                // puede mezclar familias legítimamente si esa disposición es la más clara.
                findings.Add(new ProFinding(QualityProfessionalRules.AgrupacionFamilias,
                    $"{(byY ? "Fila" : "Columna")} con familias mezcladas ({string.Join("+", families)}): " +
                    $"{labels} — un delineante las agruparía por tipo (PRO-03/04).",
                    ProConfidence.Medium));
            }
        }
        return QualityProfessionalRules.Cap(findings);
    }

    /// <summary>PRO-05/07: auxiliares excesivamente largas o raquíticas y cruces ENTRE
    /// auxiliares de cotas distintas. La longitud de la auxiliar de una lineal es la distancia
    /// anclaje→su proyección sobre la línea de cota (los dos primeros segmentos de su forma).</summary>
    public static List<ProFinding> FindLineStyleIssues(IReadOnlyList<ProDimensionInfo> dims)
    {
        var findings = new List<ProFinding>();
        var auxSegments = new List<(int Dim, LayoutSegment Segment)>();

        for (var i = 0; i < dims.Count; i++)
        {
            if (dims[i].Shape is not LinearShape shape) continue;
            var segments = shape.SegmentsAt(0, 0);
            // AppendSegments emite [aux1, aux2, línea] omitiendo degeneradas; las auxiliares
            // son las que parten de un anclaje.
            foreach (var s in segments)
            {
                var fromAnchor1 = Near(s.Ax, s.Ay, shape.Anchor1X, shape.Anchor1Y);
                var fromAnchor2 = Near(s.Ax, s.Ay, shape.Anchor2X, shape.Anchor2Y);
                if (!fromAnchor1 && !fromAnchor2) continue;

                var length = Math.Sqrt((s.Bx - s.Ax) * (s.Bx - s.Ax) + (s.By - s.Ay) * (s.By - s.Ay));
                if (length < AuxDegenerateCm) continue;

                auxSegments.Add((i, s));
                // PRO-05 = MEDIUM (98ª): el defecto es real pero el UMBRAL (10 / 0,5) es fijo y
                // sin calibrar contra el corpus — candidato al ProfessionalStyleProfile.
                if (length > AuxLongCm)
                    findings.Add(new ProFinding(QualityProfessionalRules.EstiloLineas,
                        $"Auxiliar de '{dims[i].Label}' de {length:F1} cm (> {AuxLongCm:F0}) — la cota vive lejos de su elemento (PRO-05).",
                        ProConfidence.Medium));
                else if (length < AuxShortCm)
                    findings.Add(new ProFinding(QualityProfessionalRules.EstiloLineas,
                        $"Auxiliar de '{dims[i].Label}' de {length:F2} cm (< {AuxShortCm:F1}) — línea raquítica (PRO-05).",
                        ProConfidence.Medium));
            }
        }

        for (var a = 0; a < auxSegments.Count; a++)
        {
            for (var b = a + 1; b < auxSegments.Count; b++)
            {
                if (auxSegments[a].Dim == auxSegments[b].Dim) continue;
                if (SheetGeometry.SegmentsCross(auxSegments[a].Segment, auxSegments[b].Segment))
                    findings.Add(new ProFinding(QualityProfessionalRules.EstiloLineas,
                        $"Las auxiliares de '{dims[auxSegments[a].Dim].Label}' y '{dims[auxSegments[b].Dim].Label}' se cruzan (PRO-07)."));
            }
        }

        return QualityProfessionalRules.Cap(findings);
    }

    private static bool Near(double x, double y, double px, double py) =>
        Math.Abs(x - px) < 0.01 && Math.Abs(y - py) < 0.01;
}

/// <summary>PRO-09: vistas de una misma fila visual casi (pero no exactamente) alineadas.
/// PRO-08/10 (vista principal óptima, sección procedente) exigen señales que el QA no tiene
/// (intención de la geometría, oclusión) — viven en el generador (ViewIntentPlanner /
/// RequireOcclusionSignal) y aquí quedan DIFERIDOS a propósito.</summary>
public static class ProfessionalViewAnalyzer
{
    // Desalineación denunciable: más de 1 mm y menos de media altura de la vista (más allá,
    // son filas distintas del layout, no una desalineación).
    public const double MisalignmentMinCm = 0.1;

    public static List<ProFinding> FindMisalignedViews(IReadOnlyList<(string Name, LayoutBox Box)> views)
    {
        var findings = new List<ProFinding>();
        if (views.Count < 2) return findings;

        var avgHalfHeight = views.Average(v => v.Box.Height) / 2.0;
        var boxes = views.Select(v => (LayoutBox?)v.Box).ToList();

        foreach (var group in QualityProfessionalRules.GroupByAxis(boxes, avgHalfHeight, byY: true))
        {
            if (group.Count < 2) continue;

            var centers = group.Select(i => (views[i].Box.MinY + views[i].Box.MaxY) / 2.0).ToList();
            var spread = centers.Max() - centers.Min();
            if (spread > MisalignmentMinCm && spread < avgHalfHeight)
            {
                var names = string.Join(", ", group.Select(i => $"'{views[i].Name}'"));
                // MEDIUM (98ª): proximidad geométrica ≠ misma fila FUNCIONAL — el grupo puede
                // juntar vistas que no comparten fila de receta. La condición completa (misma
                // fila funcional + misma alineación esperada) exige el ViewPlan.
                findings.Add(new ProFinding(QualityProfessionalRules.VistasDesalineadas,
                    $"Vistas de la misma fila desalineadas {spread * 10:F1} mm: {names} (PRO-09).",
                    ProConfidence.Medium));
            }
        }
        return QualityProfessionalRules.Cap(findings);
    }
}

/// <summary>PRO-11: el detalle no debe pisar otras vistas ni la tabla. PRO-12/13 (escala
/// recomendada, completitud) se DIFIEREN: la escala vigente de detalles está CALIBRADA (zooms
/// ISO medidos) y la completitud exige conocer la valla de origen, que el QA no recibe.</summary>
public static class ProfessionalDetailAnalyzer
{
    public static List<ProFinding> FindPlacementIssues(
        IReadOnlyList<(string Name, LayoutBox Box)> details,
        IReadOnlyList<(string Name, LayoutBox Box)> otherViews,
        LayoutBox? tableBox)
    {
        var findings = new List<ProFinding>();
        foreach (var detail in details)
        {
            foreach (var view in otherViews)
            {
                if (detail.Box.IntersectsInflated(view.Box, 0))
                    findings.Add(new ProFinding(QualityProfessionalRules.DetalleColocacion,
                        $"El detalle '{detail.Name}' invade la vista '{view.Name}' (PRO-11)."));
            }

            if (tableBox is LayoutBox table && detail.Box.IntersectsInflated(table, 0))
                findings.Add(new ProFinding(QualityProfessionalRules.DetalleColocacion,
                    $"El detalle '{detail.Name}' invade la tabla de información (PRO-11)."));
        }
        return QualityProfessionalRules.Cap(findings);
    }
}

/// <summary>PRO-14/16: tolerancias agrupadas y no mezcladas. PRO-15 ("cerca de su geometría")
/// lo cubren ya el coste de leader y la profundidad de confort del optimizador — un check
/// duplicado divergiría.</summary>
public static class ProfessionalToleranceAnalyzer
{
    /// <summary>Dos toleradas a más de esto sin ninguna compañera cerca = "dispersas".</summary>
    public const double DispersionCm = 15.0;

    public static List<ProFinding> FindToleranceGrouping(
        IReadOnlyList<ProDimensionInfo> dims, double rowToleranceCm)
    {
        var findings = new List<ProFinding>();
        var tolerated = new List<int>();
        for (var i = 0; i < dims.Count; i++)
            if (dims[i].HasTolerance && dims[i].TextBox != null)
                tolerated.Add(i);

        // PRO-14: ≥2 toleradas y ninguna pareja a menos de DispersionCm → dispersas.
        if (tolerated.Count >= 2)
        {
            var anyClose = false;
            for (var a = 0; a < tolerated.Count && !anyClose; a++)
            for (var b = a + 1; b < tolerated.Count && !anyClose; b++)
            {
                var ba = dims[tolerated[a]].TextBox!.Value;
                var bb = dims[tolerated[b]].TextBox!.Value;
                var dx = (ba.MinX + ba.MaxX - bb.MinX - bb.MaxX) / 2.0;
                var dy = (ba.MinY + ba.MaxY - bb.MinY - bb.MaxY) / 2.0;
                if (Math.Sqrt(dx * dx + dy * dy) < DispersionCm) anyClose = true;
            }
            if (!anyClose)
                // LOW (98ª): heurística exploratoria — dos toleradas lejanas pueden pertenecer a
                // características funcionales distintas y estar PERFECTAMENTE colocadas. La
                // pregunta correcta («¿hay razón semántica para agruparlas?») exige relaciones
                // que este analizador no recibe.
                findings.Add(new ProFinding(QualityProfessionalRules.Tolerancias,
                    $"Las {tolerated.Count} cotas toleradas están dispersas por la hoja — un delineante las agruparía (PRO-14).",
                    ProConfidence.Low));
        }

        // PRO-16: fila con toleradas y no-toleradas mezcladas.
        var boxes = dims.Select(d => d.TextBox).ToList();
        foreach (var group in QualityProfessionalRules.GroupByAxis(boxes, rowToleranceCm, byY: true))
        {
            if (group.Count < 2) continue;
            var with = group.Count(i => dims[i].HasTolerance);
            if (with == 0 || with == group.Count) continue;

            var labels = string.Join(", ", group.Where(i => dims[i].HasTolerance).Take(3).Select(i => $"'{dims[i].Label}'"));
            findings.Add(new ProFinding(QualityProfessionalRules.Tolerancias,
                $"Fila con cotas toleradas ({labels}) mezcladas con cotas sin tolerancia — separar visualmente (PRO-16).",
                ProConfidence.Low));
        }

        return QualityProfessionalRules.Cap(findings);
    }
}
