using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>
/// Vuelca en la sección «Estadísticas:» del informe de calidad las métricas del plan de
/// calibración que el QA clásico no medía (cruces aproximados, solapes, separación mínima,
/// equilibrio visual, espacio negativo…): el <c>.quality.txt</c> pasa a contar TODO lo que el
/// plan considera "parecerse al delineante", no solo lo que penaliza el score. Estadísticas,
/// NUNCA incidencias (regla del punto nº12): el score no cambia — la fiabilidad ganada es de
/// OBSERVACIÓN (el mismo número que usa la función de coste, visible en el informe y
/// comparable por el banco).
///
/// Claves propias (sin pisar las históricas del analizador): una clave ya presente en el
/// informe NO se sobrescribe — el analizador clásico tiene prioridad sobre su terreno.
/// </summary>
public static class CalibrationReportBridge
{
    /// <summary>Métrica del vector → clave de estadística y formato. Subconjunto CURADO: las
    /// métricas de contexto (áreas, recuentos ya presentes en el QA) no se duplican.</summary>
    private static readonly (string Metric, string StatKey, string Format)[] Curated =
    {
        ("cruces_leader_aprox",       "cruces_aprox",             "F0"),
        ("solapes_texto",             "solapes_texto",            "F0"),
        ("separacion_min_mm",         "separacion_min_mm",        "F1"),
        ("texto_a_vista_media_mm",    "texto_a_vista_media_mm",   "F1"),
        ("equilibrio_horizontal_pct", "equilibrio_horizontal_pct","F0"),
        ("equilibrio_vertical_pct",   "equilibrio_vertical_pct",  "F0"),
        ("homogeneidad_cuadrantes_pct","homogeneidad_cuadrantes_pct","F0"),
        ("espacio_negativo_pct",      "espacio_negativo_pct",     "F0"),
        ("margen_borde_min_mm",       "margen_borde_min_mm",      "F1"),
        // Presión visual local (plan_calidad.md F2/F3, 54ª).
        ("presion_max",               "presion_max",              "F2"),
        ("presion_media",             "presion_media",            "F3"),
        ("celdas_calientes_pct",      "celdas_calientes_pct",     "F1"),
        // Perceptuales de campo (plan_evolucion2 F8, 55ª).
        ("entropia_espacial_pct",     "entropia_espacial_pct",    "F0"),
        ("contraste_zonas_pct",       "contraste_zonas_pct",      "F0"),
    };

    public static void ApplyTo(QualityReport report, FeatureVector vector)
    {
        foreach (var (metric, statKey, format) in Curated)
        {
            if (!vector.TryGet(metric, out var value)) continue;
            if (report.Statistics.ContainsKey(statKey)) continue;
            report.Statistics[statKey] = value.ToString(format);
        }

        // Acciones sugeridas del QA (plan_calidad.md F7 v1): el asesor propone, nadie ejecuta.
        // Van como estadísticas numeradas para que el .quality.txt las muestre junto al plano.
        var actions = QualityActionAdvisor.Advise(vector);
        for (var i = 0; i < actions.Count; i++)
        {
            var key = $"accion_sugerida_{i + 1}";
            if (!report.Statistics.ContainsKey(key))
                report.Statistics[key] = actions[i];
        }
    }
}
