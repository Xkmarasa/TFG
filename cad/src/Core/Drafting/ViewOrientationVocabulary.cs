namespace InventorDrawingAutomation.Core.Drafting;

/// <summary>
/// 🔤 **EL VOCABULARIO DE ORIENTACIONES, RECONCILIADO** (30ª, PLAN_COBERTURA_VISTAS_100 §7).
///
/// **De dónde sale (un defecto de MEDIDA, cazado antes de que dirigiera un diseño)**: al
/// re-extraer los `.decisions.json` humanos con orientaciones se leyó que **el 65 % de las
/// ortogonales del delineante NO son canónicas** (`X-` 34 · `Z-` 33 · `Z+` 18 · `Y+` 18 · `Y-`
/// 15 · `X+` 7, contra 67 canónicas) mientras **el motor sale 100 % canónico** (45 de 45). La
/// lectura fácil —«el delineante usa vistas que el motor ni sabe nombrar»— **habría sido FALSA**
/// y habría mandado a diseñar un selector de vistas auxiliares que nadie necesita.
///
/// **La causa real, leída en el código** (`SnapshotReader.OrientationOf`): Inventor solo devuelve
/// `kFrontViewOrientation`&amp;co. para las vistas creadas con orientación EXPLÍCITA. Para una vista
/// **PROYECTADA** —que es como un delineante hace su 2ª y 3ª ortogonal, arrastrándola de la base—
/// devuelve `kArbitraryViewOrientation`, y el lector cae al respaldo geométrico: el eje dominante
/// de la mirada. El motor, que crea CADA ortogonal como vista base con orientación explícita,
/// nunca pasa por ese respaldo. ⇒ **no son dos estilos de dibujo: son dos vocabularios**, y
/// compararlos cara a cara (`Front,Right` contra `Right,Y-`) no significa nada.
///
/// **Lo que hace esta clase**: baja los DOS vocabularios al único terreno donde son comparables
/// —el **EJE de modelo**— con la convención que ya comparten `HoleViewSelector` y
/// `BendViewSelector` (**Z ⇒ Top · Y ⇒ Front · X ⇒ Right**).
///
/// ⚠️ **Lo que NO hace, a propósito (D7, «no se inventa»)**: **no recupera el SIGNO**. Que una
/// proyectada mire `X+` o `X-` depende del lado al que el delineante la arrastró, y afirmar desde
/// ahí que «es la Right y no la Left» sería inventar. Por eso la unidad comparable es *cuántos
/// EJES DISTINTOS cubre el plano*, no qué cara concreta.
///
/// Observación pura: **nadie la consume todavía**. El juez de Behaviour NO se toca aquí — hacerlo
/// movería cifras ya medidas y exige su propio gate.
/// </summary>
public static class ViewOrientationVocabulary
{
    /// <summary>
    /// Eje de modelo (`"X"`/`"Y"`/`"Z"`) que mira una orientación, venga del vocabulario canónico
    /// o del respaldo por eje. `null` = no se puede afirmar (y entonces **no se cuenta**).
    /// </summary>
    public static string? AxisOf(string? orientation) => orientation switch
    {
        "Front" or "Back" => "Y",
        "Top" or "Bottom" => "Z",
        "Left" or "Right" => "X",
        "Y+" or "Y-" => "Y",
        "Z+" or "Z-" => "Z",
        "X+" or "X-" => "X",
        _ => null,
    };

    /// <summary>¿Dos orientaciones —posiblemente de vocabularios distintos— miran el mismo eje?</summary>
    public static bool SameAxis(string? a, string? b) =>
        AxisOf(a) is { } x && AxisOf(b) is { } y && x == y;

    /// <summary>
    /// **La medida comparable entre motor y humano**: cuántos EJES DISTINTOS cubren estas
    /// ortogonales. Las que no se pueden clasificar salen por <paramref name="unclassified"/>
    /// para que se declaren en vez de desaparecer (la regla de los `CoverageFlags`).
    /// </summary>
    public static int DistinctAxes(IEnumerable<string?>? orientations, out int unclassified)
    {
        unclassified = 0;
        if (orientations == null) return 0;
        var ejes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var o in orientations)
        {
            if (AxisOf(o) is { } eje) ejes.Add(eje);
            else unclassified++;
        }
        return ejes.Count;
    }
}
