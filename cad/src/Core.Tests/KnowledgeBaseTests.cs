using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>plan_evolucion3 F1/F5/F8 v1 (58ª): la base de conocimiento condensa por plano el
/// resultado (score), las debilidades reales (sin pro-*), las acciones del asesor y el plan
/// documental — con el CSV siempre bien formado.</summary>
internal static class KnowledgeBaseTests
{
    public static void Run()
    {
        RunRowsCase();
        RunSanitizeAndProExclusionCase();
        Console.WriteLine("Pruebas de la base de conocimiento (plan_evolucion3 F1/F5/F8): OK");
    }

    private static void RunRowsCase()
    {
        var entries = new[]
        {
            new QualitySummaryEntry(
                "Piezas/02_P010.quality.txt", "P010.ipt", 82, 1, 8,
                new[] { "cruce-linea" }, new[] { "solape", "cruce-linea" },
                new Dictionary<string, string>
                {
                    ["accion_sugerida_1"] = "zona saturada → crear detalle",
                    ["accion_sugerida_2"] = "cruces → redistribuir",
                    ["plan_documental"] = "Part · perfil Manufacturing",
                }),
            new QualitySummaryEntry(
                "Piezas/01_P008.quality.txt", "P008.ipt", 100, 0, 0,
                Array.Empty<string>(), Array.Empty<string>()),
        };

        var rows = KnowledgeBase.BuildRows("2026-07-20 12:50", "20260720_124254", entries)
            .TrimEnd().Split('\n').Select(l => l.TrimEnd('\r')).ToArray();

        if (rows.Length != 2)
            throw new Exception($"Dos planos debían dar dos filas, dieron {rows.Length}.");
        // Orden estable por ruta: P008 antes que P010.
        if (!rows[0].Contains("P008.ipt") || !rows[1].Contains("P010.ipt"))
            throw new Exception("Las filas debían ir ordenadas por ruta.");

        var p010 = rows[1].Split(';');
        if (p010.Length != KnowledgeBase.CsvHeader.Split(';').Length)
            throw new Exception($"La fila debía tener tantas columnas como la cabecera ({p010.Length}).");
        if (p010[3] != "82" || p010[7] != "cruce-linea|solape")
            throw new Exception($"Score/debilidades mal condensados: '{rows[1]}'.");
        if (!p010[8].Contains("crear detalle") || !p010[8].Contains("redistribuir"))
            throw new Exception("Las acciones del asesor debían viajar en la fila.");
        if (!p010[9].Contains("Manufacturing"))
            throw new Exception("El plan documental debía viajar en la fila.");
    }

    // Las categorías pro-* son observaciones, no debilidades; y ningún texto con ';' puede
    // romper el CSV.
    private static void RunSanitizeAndProExclusionCase()
    {
        var entry = new QualitySummaryEntry(
            "p.quality.txt", "P.ipt", 98, 0, 3,
            Array.Empty<string>(), new[] { "pro-estilo-lineas", "cruce-linea" },
            new Dictionary<string, string> { ["accion_sugerida_1"] = "a;b" }, ProWarningCount: 2);

        var row = KnowledgeBase.BuildRows("2026-07-20", "run", new[] { entry }).TrimEnd();
        var fields = row.Split(';');

        if (fields[7] != "cruce-linea")
            throw new Exception($"pro-* no debía contar como debilidad ('{fields[7]}').");
        if (fields[6] != "2")
            throw new Exception("El recuento pro sí viaja en su columna.");
        if (fields[8] != "a,b")
            throw new Exception($"El ';' del texto debía sanearse a ',' ('{fields[8]}').");
    }
}
