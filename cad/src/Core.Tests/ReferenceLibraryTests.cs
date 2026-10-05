using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Core.Tests;

internal static class ReferenceLibraryTests
{
    public static void Run()
    {
        RunCsvRoundTrip();
        RunCsvMalformedThrows();
        RunDuplicateThrows();
        RunNearestPicksStructuralTwin();
        RunNearestRespectsMaxDistance();
        RunNearestIsDeterministic();
        RunContextIgnoresPresentationMetrics();
        RunNearestNeverCrossesPurpose();
    }

    // Aprendizaje a DOS NIVELES (comercial/montaje): un candidato de pieza jamás se empareja con
    // una referencia de montaje aunque sea su gemela estructural; sin propósito declarado en
    // alguno de los lados, no se filtra (bibliotecas antiguas siguen funcionando).
    private static void RunNearestNeverCrossesPurpose()
    {
        FeatureVector Con(FeatureVector v, double proposito) =>
            v.With(new[] { new KeyValuePair<string, double>(ReferenceLibrary.PurposeMetric, proposito) });

        var gemelaMontaje = new ReferenceEntry("despiece.idw", Con(Vector(12, 3, 6, 0.5), 1));
        var piezaLejana = new ReferenceEntry("placa.idw", Con(Vector(20, 4, 10, 0.2), 0));
        var library = new ReferenceLibrary(new[] { gemelaMontaje, piezaLejana });

        var candidatoPieza = Con(Vector(12, 3, 6, 0.5), 0);
        var nearest = library.FindNearest(candidatoPieza, maxContextDistance: 10)
            ?? throw new Exception("Debía emparejar dentro de su nivel.");
        if (nearest.Entry.Name != "placa.idw")
            throw new Exception($"La pieza debía casar con la referencia de PIEZA (casó con '{nearest.Entry.Name}').");

        // Solo referencias del otro nivel → null (mejor sin referencia que contra el nivel equivocado).
        var soloMontaje = new ReferenceLibrary(new[] { gemelaMontaje });
        if (soloMontaje.FindNearest(candidatoPieza, maxContextDistance: 10) != null)
            throw new Exception("Sin referencias de su nivel debía devolver null, no cruzar a montaje.");

        // Compatibilidad: candidato SIN propósito declarado sí puede casar con cualquiera.
        if (soloMontaje.FindNearest(Vector(12, 3, 6, 0.5), maxContextDistance: 10) == null)
            throw new Exception("Sin propósito declarado no debía filtrarse (biblioteca antigua).");
    }

    // Vector sintético: contexto (cotas/vistas/círculos/escala) + una métrica de presentación.
    private static FeatureVector Vector(
        double cotas, double vistas, double circulos, double escala, double leaderMedia = 20) =>
        new(new Dictionary<string, double>
        {
            ["cotas_total"] = cotas,
            ["vistas_total"] = vistas,
            ["circulos_completos"] = circulos,
            ["escala_principal"] = escala,
            ["leader_media_mm"] = leaderMedia,
        });

    private static void RunCsvRoundTrip()
    {
        var library = new ReferenceLibrary(new[]
        {
            new ReferenceEntry("placa-A.idw", Vector(12, 3, 6, 0.5)),
            new ReferenceEntry("eje-B.idw", Vector(8, 2, 2, 1.0, leaderMedia: 15.25)),
        });

        var parsed = ReferenceLibrary.ParseCsv(library.ToCsv());
        if (parsed.Count != 2)
            throw new Exception($"Esperaba 2 referencias tras el round-trip, hay {parsed.Count}.");
        var eje = parsed.TryGetByName("eje-B.idw")
            ?? throw new Exception("El round-trip perdió 'eje-B.idw'.");
        if (Math.Abs(eje.Vector["leader_media_mm"] - 15.25) > 1e-9)
            throw new Exception($"leader_media_mm esperaba 15,25, obtuve {eje.Vector["leader_media_mm"]}.");
        if (parsed.TryGetByName("PLACA-A.IDW") == null)
            throw new Exception("La búsqueda por nombre debía ignorar mayúsculas.");
    }

    private static void RunCsvMalformedThrows()
    {
        try
        {
            ReferenceLibrary.ParseCsv("Plano;Metrica;Valor\nplaca.idw;cotas_total;doce\n");
            throw new Exception("Un valor no numérico debía lanzar FormatException.");
        }
        catch (FormatException) { /* esperado */ }

        try
        {
            ReferenceLibrary.ParseCsv("placa.idw;solo-dos-campos\n");
            throw new Exception("Una línea sin 3 campos debía lanzar FormatException.");
        }
        catch (FormatException) { /* esperado */ }
    }

    private static void RunDuplicateThrows()
    {
        try
        {
            _ = new ReferenceLibrary(new[]
            {
                new ReferenceEntry("p.idw", Vector(1, 1, 0, 1)),
                new ReferenceEntry("P.IDW", Vector(2, 2, 0, 1)),
            });
            throw new Exception("Un plano duplicado (ignorando mayúsculas) debía lanzar ArgumentException.");
        }
        catch (ArgumentException) { /* esperado */ }
    }

    // Un plano tipo "placa con agujeros" debe casar con la referencia de placa, no con la de eje.
    private static void RunNearestPicksStructuralTwin()
    {
        var library = new ReferenceLibrary(new[]
        {
            new ReferenceEntry("placa.idw", Vector(cotas: 14, vistas: 3, circulos: 8, escala: 0.5)),
            new ReferenceEntry("eje.idw", Vector(cotas: 6, vistas: 2, circulos: 0, escala: 1.0)),
        });

        var candidate = Vector(cotas: 12, vistas: 3, circulos: 7, escala: 0.5, leaderMedia: 99);
        var nearest = library.FindNearest(candidate)
            ?? throw new Exception("Debía encontrarse una referencia cercana.");
        if (nearest.Entry.Name != "placa.idw")
            throw new Exception($"Esperaba casar con 'placa.idw', casó con '{nearest.Entry.Name}' (distancia {nearest.Distance:F3}).");
        if (nearest.Distance <= 0 || nearest.Distance > 0.3)
            throw new Exception($"Distancia de contexto fuera del rango esperado: {nearest.Distance:F3}.");
    }

    // Un plano sin parecido razonable con nada NO debe puntuar contra una referencia cualquiera.
    private static void RunNearestRespectsMaxDistance()
    {
        var library = new ReferenceLibrary(new[]
        {
            new ReferenceEntry("pieza-pequena.idw", Vector(cotas: 4, vistas: 2, circulos: 0, escala: 1.0)),
        });
        var estructuraEnorme = Vector(cotas: 90, vistas: 9, circulos: 40, escala: 0.05);

        if (library.FindNearest(estructuraEnorme, maxContextDistance: 0.5) != null)
            throw new Exception("Un candidato sin referencia razonable debía devolver null.");
        if (library.FindNearest(estructuraEnorme, maxContextDistance: 100) == null)
            throw new Exception("Con umbral generoso sí debía devolver la única referencia.");
    }

    // A igual distancia gana el nombre menor — dos ejecuciones dan el mismo emparejamiento.
    private static void RunNearestIsDeterministic()
    {
        var library = new ReferenceLibrary(new[]
        {
            new ReferenceEntry("b-gemela.idw", Vector(10, 2, 4, 0.5)),
            new ReferenceEntry("a-gemela.idw", Vector(10, 2, 4, 0.5)),
        });
        var nearest = library.FindNearest(Vector(10, 2, 4, 0.5))
            ?? throw new Exception("Debía encontrar referencia.");
        if (nearest.Entry.Name != "a-gemela.idw")
            throw new Exception($"El desempate debía ser alfabético; ganó '{nearest.Entry.Name}'.");
    }

    // El emparejamiento usa SOLO contexto: dos candidatos con presentación opuesta pero mismo
    // contexto deben casar con la misma referencia (la presentación es lo que se aprende).
    private static void RunContextIgnoresPresentationMetrics()
    {
        var reference = Vector(10, 2, 4, 0.5, leaderMedia: 18);
        var bonito = Vector(10, 2, 4, 0.5, leaderMedia: 18);
        var feo = Vector(10, 2, 4, 0.5, leaderMedia: 95);

        var d1 = ReferenceLibrary.ContextDistance(bonito, reference);
        var d2 = ReferenceLibrary.ContextDistance(feo, reference);
        if (Math.Abs(d1 - d2) > 1e-12)
            throw new Exception($"La distancia de contexto no debía mirar la presentación ({d1:F4} frente a {d2:F4}).");
    }
}
