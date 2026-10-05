using InventorDrawingAutomation.Core.Drafting;

namespace InventorDrawingAutomation.Core.Pke;

// ─────────────────────────────────────────────────────────────────────────────
//  D7c (92ª-nonies) — IDENTIDAD DE UN PLANO EN EL CORPUS.
//
//  Hallazgo que lo motiva: el nombre de plano NO es una clave única. De los 227
//  del delineante, **36 denominaciones están repetidas** (227 ficheros → 170
//  nombres distintos): el mismo nombre en carpetas distintas, unas veces con
//  contenido DIFERENTE (dos planos de verdad) y otras con contenido IDÉNTICO
//  (el mismo plano copiado en varios proyectos).
//
//  Las dos cosas hacen daño en sitios distintos:
//   · homónimos DISTINTOS → validar un hecho contra el gemelo equivocado
//     (7 falsos rechazos, arreglado en el KnowledgeValidator);
//   · copias IDÉNTICAS → inflan el soporte del minado. El nivel «montaje»
//     parecía tener 3 planos y era UNO (AIRPUSH) contado tres veces, y el
//     listón de la casa (soporte ≥8) cuenta «planos distintos», no ficheros.
//
//  Aquí solo vive la REGLA (pura y testeable); enumerar ficheros es de App.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// La identidad de contenido de un plano leído: nombre + lo que lo distingue de otro que se
/// llame igual. Dos ficheros con la misma firma son <b>el mismo plano copiado</b>; con la misma
/// denominación y firma distinta son <b>dos planos distintos</b> que se llaman igual.
/// </summary>
public static class CorpusIdentity
{
    /// <summary>Firma de contenido: composición del documento + nº de cotas. No pretende ser un
    /// hash criptográfico — basta con que dos planos DISTINTOS del mismo nombre no colisionen
    /// (medido en los 227: los homónimos reales difieren en vistas y/o cotas).</summary>
    public static string ContentSignature(
        string planoId, DocumentFingerprint? document, int totalDimensions)
    {
        var doc = document == null
            ? "sin-doc"
            : $"v{document.ViewCount}o{document.OrthoCount}d{document.DetailCount}" +
              $"i{document.IsoCount}s{document.SectionCount}t{document.TableCount}" +
              $"g{(document.BalloonCount is int g ? g.ToString() : "?")}" +
              $"e{document.ScaleModal:0.####}";
        return $"{planoId.Trim().ToLowerInvariant()}|{doc}|n{totalDimensions}";
    }

    /// <summary>
    /// Filtra COPIAS EXACTAS conservando el orden de entrada (determinismo: gana la primera que
    /// se lee, que con enumeración ordenada es siempre la misma). Los homónimos con contenido
    /// distinto SE CONSERVAN — son planos diferentes, no ruido.
    /// </summary>
    public static IReadOnlyList<T> WithoutExactCopies<T>(
        IReadOnlyList<T> items, Func<T, string> signature, out int copiesRemoved)
    {
        var vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<T>(items.Count);
        foreach (var item in items)
            if (vistas.Add(signature(item))) result.Add(item);
        copiesRemoved = items.Count - result.Count;
        return result;
    }
}
