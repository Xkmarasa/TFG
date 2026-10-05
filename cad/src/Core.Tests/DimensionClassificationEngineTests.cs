using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del Rule Engine de clasificación (mejora 36ª): el juego de reglas por defecto debe
/// reproducir EXACTAMENTE la heurística previa del pipeline (contrato de la corrida de
/// validación pendiente) y respetar la precedencia por prioridad.
/// </summary>
internal static class DimensionClassificationEngineTests
{
    public static void Run()
    {
        // 1. Paréntesis → Reference, y MANDA sobre el tipo (una radial entre paréntesis es
        //    referencia, igual que en la heurística previa, que comprobaba el texto primero).
        Expect(RetrievedDimensionKind.Linear, "(120,00)", DimensionClassification.Reference);
        Expect(RetrievedDimensionKind.Radius, "(R25)",    DimensionClassification.Reference);
        Expect(RetrievedDimensionKind.Angular, "(45°)",   DimensionClassification.Reference);

        // 2. Radio/diámetro → Manufacturing.
        Expect(RetrievedDimensionKind.Radius,   "R25",   DimensionClassification.Manufacturing);
        Expect(RetrievedDimensionKind.Diameter, "⌀305",  DimensionClassification.Manufacturing);

        // 3. Angular → Assembly (criterio heredado).
        Expect(RetrievedDimensionKind.Angular, "45°", DimensionClassification.Assembly);

        // 4. Resto (lineales, otras, texto null) → Manufacturing por defecto.
        Expect(RetrievedDimensionKind.Linear, "1800", DimensionClassification.Manufacturing);
        Expect(RetrievedDimensionKind.Other,  null,   DimensionClassification.Manufacturing);
        Expect(RetrievedDimensionKind.Linear, "",     DimensionClassification.Manufacturing);

        // 5. Un paréntesis a medias NO es referencia (mismo criterio que StartsWith+EndsWith).
        Expect(RetrievedDimensionKind.Linear, "(120", DimensionClassification.Manufacturing);
        Expect(RetrievedDimensionKind.Linear, "120)", DimensionClassification.Manufacturing);

        // 6. Metadatos: el resultado dice qué regla decidió y por qué (nunca vacíos).
        var result = DimensionClassificationEngine.Classify(RetrievedDimensionKind.Radius, "R25");
        if (result.Rule != "radial-fabricacion" || result.Confidence <= 0 || result.Reason.Length == 0)
            throw new Exception($"Metadatos de clasificación incompletos: {result}.");

        // 7. Etiquetas semánticas (plan v3 punto 4): se ACUMULAN y NUNCA cambian la categoría.
        ExpectTag(RetrievedDimensionKind.Linear, "40 ±0,1", "tolerancia");
        ExpectTag(RetrievedDimensionKind.Linear, "40H7", "tolerancia");          // ajuste ISO
        ExpectTag(RetrievedDimensionKind.Diameter, "⌀25 g6", "tolerancia");      // ajuste eje
        ExpectTag(RetrievedDimensionKind.Linear, "40 +0,1 -0,2", "tolerancia");  // límites apilados
        ExpectTag(RetrievedDimensionKind.Diameter, "M8x1", "rosca");
        ExpectTag(RetrievedDimensionKind.Diameter, "G 1/2", "rosca");
        ExpectNoTags(RetrievedDimensionKind.Linear, "1800");                     // cota normal
        ExpectNoTags(RetrievedDimensionKind.Linear, "2x45°");                    // chaflán ≠ ajuste
        ExpectNoTags(RetrievedDimensionKind.Linear, "-120");                     // negativo ≠ límites

        // La etiqueta no toca la clasificación primaria (contrato: planos idénticos).
        var tolerada = DimensionClassificationEngine.Classify(RetrievedDimensionKind.Linear, "40 ±0,1");
        if (tolerada.Classification != DimensionClassification.Manufacturing)
            throw new Exception("Una cota tolerada debe seguir clasificando Manufacturing (los tags no cambian la categoría).");
        if (!tolerada.HasTag("tolerancia"))
            throw new Exception("HasTag debía encontrar la etiqueta 'tolerancia'.");

        Console.WriteLine("Pruebas del motor de clasificación (36ª/49ª): OK");
    }

    private static void ExpectTag(RetrievedDimensionKind kind, string text, string tag)
    {
        var result = DimensionClassificationEngine.Classify(kind, text);
        if (!result.HasTag(tag))
            throw new Exception($"Clasificar ({kind}, '{text}') esperaba la etiqueta '{tag}' pero dio [{string.Join(",", result.Tags ?? Array.Empty<string>())}].");
    }

    private static void ExpectNoTags(RetrievedDimensionKind kind, string text)
    {
        var result = DimensionClassificationEngine.Classify(kind, text);
        if (result.Tags is { Count: > 0 })
            throw new Exception($"Clasificar ({kind}, '{text}') no esperaba etiquetas pero dio [{string.Join(",", result.Tags)}].");
    }

    private static void Expect(RetrievedDimensionKind kind, string? text, DimensionClassification expected)
    {
        var got = DimensionClassificationEngine.Classify(kind, text).Classification;
        if (got != expected)
            throw new Exception($"Clasificar ({kind}, '{text}') esperaba {expected} pero dio {got}.");
    }
}
