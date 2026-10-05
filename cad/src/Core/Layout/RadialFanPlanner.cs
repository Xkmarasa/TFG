namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Reparte las direcciones de salida ("abanico") de un grupo de cotas radiales concéntricas o
/// casi concéntricas: cada texto sale por un rayo distinto para que los leaders no compitan por
/// la misma dirección. Lógica pura extraída de la capa Inventor (antes
/// <c>PartDrawingBuilder.FanDirectionsCore</c>) para poder testearla sin COM.
///
/// Mejora 2026-07-09 (24ª tanda): los radios se agrupan primero por FAMILIAS de tamaño (grandes /
/// medianos / pequeños — un salto de más de <see cref="FamilyRatio"/>× respecto al anterior abre
/// familia nueva) y cada familia recibe su propio sector del abanico, separado de las demás por
/// <see cref="FamilySeparationRad"/>: un R520 y un R10 concéntricos ya no se entremezclan
/// visualmente en el mismo abanico. Con una sola familia el reparto es EXACTAMENTE el histórico
/// (regresión protegida por test).
/// </summary>
public static class RadialFanPlanner
{
    public const double FanStepRad  = 0.6;   // ~34° entre radios contiguos de la misma familia
    public const double FanTotalRad = 2.44;  // ~140° de apertura máxima por familia

    /// <summary>Salto de tamaño (ratio radio mayor / radio menor contiguos, ordenados) que abre
    /// una familia nueva. 2,5× separa "R10 vs R2" de "R10 vs R7" (misma familia).</summary>
    public const double FamilyRatio = 2.5;

    /// <summary>Separación angular entre los sectores de dos familias contiguas (~29°).</summary>
    public const double FamilySeparationRad = 0.5;

    /// <param name="angles">Dirección natural de cada radio (centro→punto de la curva), rad.</param>
    /// <param name="radiiCm">Valor de cada radio en cm — define orden dentro del abanico y familias.</param>
    /// <returns>Vector unitario de salida de cada miembro, en el mismo orden de entrada.</returns>
    public static (double X, double Y)[] PlanDirections(double[] angles, double[] radiiCm)
    {
        var n = angles.Length;
        var result = new (double, double)[n];

        if (n == 0) return result;
        if (n == 1)
        {
            // Un solo radio: su rayo radial natural (centro→punto de la curva).
            result[0] = (Math.Cos(angles[0]), Math.Sin(angles[0]));
            return result;
        }

        // Ángulo base = media circular de las direcciones naturales de TODO el grupo (estable
        // aunque cambie la partición en familias).
        double sx = 0, sy = 0;
        foreach (var a in angles) { sx += Math.Cos(a); sy += Math.Sin(a); }
        var baseAngle = (Math.Abs(sx) + Math.Abs(sy) > 1e-9) ? Math.Atan2(sy, sx) : 0.0;

        var families = SplitIntoFamilies(radiiCm);

        // Anchura del sector de cada familia con su paso propio (mismo criterio que el abanico
        // histórico: paso acotado para que la familia no exceda la apertura máxima).
        var widths = new double[families.Count];
        var steps  = new double[families.Count];
        var total  = FamilySeparationRad * (families.Count - 1);
        for (var f = 0; f < families.Count; f++)
        {
            var count = families[f].Count;
            steps[f]  = count > 1 ? Math.Min(FanStepRad, FanTotalRad / (count - 1)) : 0.0;
            widths[f] = (count - 1) * steps[f];
            total += widths[f];
        }

        // Sectores contiguos centrados en la dirección base, familias de mayor a menor radio
        // de izquierda a derecha (determinista). Con UNA familia esto reproduce el reparto
        // histórico: base + (k − (n−1)/2)·paso.
        var cursor = baseAngle - total / 2.0;
        foreach (var (family, f) in families.Select((fam, idx) => (fam, idx)))
        {
            // Dentro de la familia: de mayor a menor radio (el mayor a un extremo), como siempre.
            var ordered = family.OrderByDescending(i => radiiCm[i]).ToList();
            for (var k = 0; k < ordered.Count; k++)
            {
                var angle = cursor + k * steps[f];
                result[ordered[k]] = (Math.Cos(angle), Math.Sin(angle));
            }

            cursor += widths[f] + FamilySeparationRad;
        }

        return result;
    }

    /// <summary>
    /// Variante MONÓTONA del abanico (25ª tanda, criterio ISO del delineante: "todos los leaders
    /// saliendo radialmente, nunca cruzándose"): los slots del abanico se asignan en ORDEN
    /// ANGULAR de las direcciones naturales — el miembro cuyo ancla queda más "a la izquierda"
    /// recibe el slot más a la izquierda, etc. Como anclas y textos conservan el mismo orden
    /// circular, los leaders no pueden cruzarse por construcción. Se usa en las vistas de
    /// detalle, donde la ausencia de cruces pesa más que la convención "mayor al extremo" del
    /// abanico por familias.
    /// </summary>
    public static (double X, double Y)[] PlanDirectionsMonotone(double[] angles)
    {
        var n = angles.Length;
        var result = new (double, double)[n];

        if (n == 0) return result;
        if (n == 1)
        {
            result[0] = (Math.Cos(angles[0]), Math.Sin(angles[0]));
            return result;
        }

        double sx = 0, sy = 0;
        foreach (var a in angles) { sx += Math.Cos(a); sy += Math.Sin(a); }
        var baseAngle = (Math.Abs(sx) + Math.Abs(sy) > 1e-9) ? Math.Atan2(sy, sx) : 0.0;

        // Orden circular respecto a la dirección media (desviación normalizada a [-π, π]).
        double Deviation(double a)
        {
            var d = a - baseAngle;
            while (d > Math.PI)  d -= 2 * Math.PI;
            while (d < -Math.PI) d += 2 * Math.PI;
            return d;
        }
        var order = Enumerable.Range(0, n).OrderBy(i => Deviation(angles[i])).ToArray();

        var step = Math.Min(FanStepRad, FanTotalRad / (n - 1));
        for (var k = 0; k < n; k++)
        {
            var angle = baseAngle + (k - (n - 1) / 2.0) * step;
            result[order[k]] = (Math.Cos(angle), Math.Sin(angle));
        }

        return result;
    }

    /// <summary>
    /// Particiona los índices por familias de tamaño: radios ordenados ascendentes; un salto de
    /// más de <see cref="FamilyRatio"/>× respecto al anterior abre familia nueva. Devuelve las
    /// familias ordenadas de MAYOR a menor radio (orden de colocación en el abanico).
    /// </summary>
    private static List<List<int>> SplitIntoFamilies(double[] radiiCm)
    {
        var ascending = Enumerable.Range(0, radiiCm.Length).OrderBy(i => radiiCm[i]).ToList();

        var families = new List<List<int>> { new() { ascending[0] } };
        for (var k = 1; k < ascending.Count; k++)
        {
            var prev = radiiCm[ascending[k - 1]];
            var curr = radiiCm[ascending[k]];
            if (prev > 1e-9 && curr / prev > FamilyRatio)
                families.Add(new List<int>());
            families[^1].Add(ascending[k]);
        }

        families.Reverse(); // de mayor a menor radio
        return families;
    }
}
