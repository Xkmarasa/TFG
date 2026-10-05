namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Caja 3D en coordenadas de MUNDO (las de <c>occurrence.RangeBox</c>, que son
/// absolutas — INVENTOR_BUGS §geometría).</summary>
public readonly record struct WorldBox(
    double MinX, double MaxX, double MinY, double MaxY, double MinZ, double MaxZ);

/// <summary>
/// Detector de CONTACTO v1 (puente final §2, señal aproximada): dos componentes están "en
/// contacto de montaje" si sus cajas de mundo se tocan — separación ≤ tolerancia en un eje y
/// solape real en los otros dos. Es la señal barata y pura (testeable) que alimenta la
/// semántica Assembly de las cotas de posición entre piezas EN CONTACTO (unión) frente a
/// piezas alejadas. La detección fina (caras coplanares, agujeros coincidentes) exige
/// miniproyecto COM sobre SurfaceBody — gateada a evidencia.
/// </summary>
public static class ContactDetector
{
    public static List<(int A, int B)> DetectContacts(IReadOnlyList<WorldBox> boxes, double toleranceCm)
    {
        var contacts = new List<(int, int)>();
        for (var i = 0; i < boxes.Count; i++)
        for (var j = i + 1; j < boxes.Count; j++)
        {
            if (AreInContact(boxes[i], boxes[j], toleranceCm))
                contacts.Add((i, j));
        }
        return contacts;
    }

    public static bool AreInContact(in WorldBox a, in WorldBox b, double toleranceCm)
    {
        var gapX = Math.Max(a.MinX, b.MinX) - Math.Min(a.MaxX, b.MaxX);
        var gapY = Math.Max(a.MinY, b.MinY) - Math.Min(a.MaxY, b.MaxY);
        var gapZ = Math.Max(a.MinZ, b.MinZ) - Math.Min(a.MaxZ, b.MaxZ);

        // Contacto = como mucho un eje con hueco (≤ tolerancia) y los demás solapando de
        // verdad (gap < 0). Dos cajas que solo se rozan en una esquina no son unión.
        var touching = 0;
        var overlapping = 0;
        foreach (var gap in new[] { gapX, gapY, gapZ })
        {
            if (gap < 0) overlapping++;
            else if (gap <= toleranceCm) touching++;
        }
        return overlapping == 3 || (overlapping == 2 && touching == 1);
    }
}

/// <summary>
/// Asesor de CALIBRACIÓN semántica (puente final §4): compara las métricas informativas del
/// banco entre referencia y corrida y RECOMIENDA ajustes de umbral. Deliberadamente NO los
/// aplica — la disciplina del proyecto es medir→cambiar→medir de UNO en UNO (un auto-tuner
/// que muta constantes calibradas oscila y destruye la trazabilidad del banco).
/// </summary>
public static class SemanticCalibrationAdvisor
{
    public sealed record MetricDelta(string Plano, string Metric, double Before, double After);

    public static List<string> Advise(IEnumerable<MetricDelta> deltas)
    {
        var advice = new List<string>();
        foreach (var d in deltas)
        {
            // Nombres canónicos del banco (45ª: leader_media_mm, densidad_pct, alineacion_pct,
            // migrado_pct) con alias de las estadísticas largas del quality.txt.
            switch (d.Metric)
            {
                case "leader_media_mm" or "leader_longitud_media_mm" when d.After > d.Before * 1.2 && d.After - d.Before > 10:
                    advice.Add($"{d.Plano}: leaders {d.Before:F0}→{d.After:F0} mm — revisar reubicación a regiones libres o escala de la figura (no bajar LeaderLengthCost a ciegas).");
                    break;
                case "densidad_pct" when d.After > d.Before + 2:
                    advice.Add($"{d.Plano}: densidad {d.Before:F0}%→{d.After:F0}% — candidato a MinDimsPerCluster−1 o AggressiveMigration en su perfil (corrida de calibración propia).");
                    break;
                case "alineacion_pct" when d.After < d.Before - 10:
                    advice.Add($"{d.Plano}: alineación {d.Before:F0}%→{d.After:F0}% — revisar SpacingFactor del perfil o el paso del escalonado antes que tocar el alineador.");
                    break;
                case "migrado_pct" or "detalle_migracion_pct" when d.After < d.Before - 10:
                    advice.Add($"{d.Plano}: migración a detalle {d.Before:F0}%→{d.After:F0}% — ¿tope MaxDetailViews alcanzado o sin hueco? (mirar el corrida.log antes de tocar umbrales).");
                    break;
                // Métricas del plan de calibración automática (CalibrationReportBridge): las dos
                // más caras de su función de coste. El desglose por métrica sale de --similitud.
                case "cruces_aprox" when d.After > d.Before:
                    advice.Add($"{d.Plano}: cruces aproximados {d.Before:F0}→{d.After:F0} — mirar el desglose de --similitud del plano y los costes de jerarquía/confort antes de tocar nada.");
                    break;
                case "solapes_texto" when d.After > d.Before:
                    advice.Add($"{d.Plano}: solapes de texto {d.Before:F0}→{d.After:F0} — revisar espaciados (DimensionGap/SpacingFactor del perfil) con una corrida de calibración propia.");
                    break;
            }
        }
        return advice;
    }
}
