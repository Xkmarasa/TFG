using InventorDrawingAutomation.Core.Pke;

namespace InventorDrawingAutomation.Core.VirtualDrafter;

// ─────────────────────────────────────────────────────────────────────────────
//  93ª (petición del usuario) — LAS VISTAS DE LOS PLANOS DE FABRICACIÓN MANDAN.
//
//  «que a la hora de analizar los planos de referencia se tenga en cuenta qué
//   vistas se han usado en los planos de fabricación»
//
//  El hueco era este: el conocimiento que llega hoy a la generación
//  (`DocumentStrategyEngine`) sale de POLÍTICAS minadas sobre la FAMILIA ENTERA
//  —mezclando planos de pieza con planos de conjunto—, y la 92ª-ter demostró que
//  eso DILUYE el criterio: el NIVEL manda sobre la familia. Un plano de pieza de
//  Estructuras lleva 3 vistas y 9 cotas; uno de conjunto de la misma familia, 4
//  vistas y 17 cotas. Mezclarlos da una media que no es de nadie.
//
//  Mientras tanto el PKE YA MINA la prescripción correcta por (familia × nivel)
//  —`ViewRecipePattern`, soporte ≥8, con medianas de ortogonales/iso/secciones y
//  el % de planos que llevan cada cosa— y NADIE la consumía. Esto es el puente.
//
//  Doctrina que se respeta: se traduce solo lo que la medida sostiene. Un 49 % de
//  isométricas (Estructuras×fabricación) no es «sí» ni «no» — es «el conocimiento
//  no manda», y se devuelve null para que decida el perfil.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Traduce la RECETA minada de un (familia × nivel) a la decisión documental que consume la
/// generación. Puro y determinista.
/// </summary>
public static class ViewRecipeStrategy
{
    /// <summary>Por encima de este % de planos con iso, el delineante SIEMPRE la pone.</summary>
    public const double StrongYesPct = 75.0;

    /// <summary>Por debajo de este %, el delineante NO la pone.</summary>
    public const double StrongNoPct = 25.0;

    /// <summary>
    /// La receta de (familia × nivel), o null si no hay ninguna con soporte suficiente — el
    /// miner ya aplica el listón de la casa (≥8 planos DISTINTOS tras la limpieza D7c).
    /// </summary>
    public static ViewRecipePattern? Find(
        IReadOnlyList<ViewRecipePattern> recipes, string family, string level) =>
        Find(recipes, family, level, null, null);

    /// <summary>
    /// CRIT-E (93ª-sexies) — la receta MÁS ESPECÍFICA que aplica a esta pieza, degradando sola.
    ///
    /// El minado estratificado midió que (familia × nivel) mezcla criterios distintos: la misma
    /// chapa simple es 1-2 vistas sin sección en Estructuras y 3-4 CON sección en Tolvas. Así
    /// que aquí se busca en este orden y se para en la primera que exista:
    ///   1. familia × nivel × tipo × complejidad   (la que de verdad describe a esta pieza)
    ///   2. familia × nivel × tipo
    ///   3. familia × nivel                        (la histórica — nunca se queda sin receta)
    ///
    /// Los ejes que la pieza no conoce (sin ficha del modelo) se saltan sin más: degradar es el
    /// comportamiento normal, no un fallo.
    /// </summary>
    public static ViewRecipePattern? Find(
        IReadOnlyList<ViewRecipePattern> recipes, string family, string level,
        string? tipoPieza, string? complejidad)
    {
        ViewRecipePattern? Buscar(string? tipo, string? compl) =>
            recipes.FirstOrDefault(r =>
                string.Equals(r.Family, family, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(r.Level, level, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(r.TipoPieza, tipo, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(r.Complejidad, compl, StringComparison.OrdinalIgnoreCase));

        if (tipoPieza != null && complejidad != null && Buscar(tipoPieza, complejidad) is { } fina)
            return fina;
        if (tipoPieza != null && Buscar(tipoPieza, null) is { } media)
            return media;
        return Buscar(null, null);
    }

    /// <summary>
    /// Receta → decisión documental. Cada campo va a null cuando la medida NO manda:
    /// <list type="bullet">
    /// <item><b>iso</b>: ≥75 % de los planos la llevan → sí; ≤25 % → no; en medio → null. El caso
    /// real que obliga a los tres estados es `Estructuras×fabricación` con un 49 %.</item>
    /// <item><b>nº de vistas</b>: la MEDIANA de la receta (robusta frente a un plano gigante).</item>
    /// <item><b>sección</b>: solo dirección POSITIVA (misma regla que la 90ª para `uso-seccion`):
    /// un ≥75 % habilita el planner, pero un porcentaje bajo JAMÁS apaga nada sin su propia
    /// medida — apagar por omisión es inventar.</item>
    /// </list>
    /// </summary>
    public static DocumentDecision ToDecision(ViewRecipePattern recipe)
    {
        var notas = new List<string>();

        bool? iso = null;
        if (recipe.PctConIso >= StrongYesPct) { iso = true; notas.Add($"iso=sí ({recipe.PctConIso:0}% de los planos)"); }
        else if (recipe.PctConIso <= StrongNoPct) { iso = false; notas.Add($"iso=no (solo {recipe.PctConIso:0}%)"); }
        else notas.Add($"iso: sin criterio claro ({recipe.PctConIso:0}%) — manda el perfil");

        int? vistas = recipe.MedianViews > 0 ? recipe.MedianViews : null;
        if (vistas is int v) notas.Add($"{v} vista(s) de mediana");

        bool? seccion = recipe.PctConSeccion >= StrongYesPct ? true : null;
        if (seccion == true) notas.Add($"sección=sí ({recipe.PctConSeccion:0}%)");

        // 93ª-sexies — la COMPOSICIÓN, que hasta ahora se perdía aquí. La receta ya traía
        // MedianOrtho/MedianSection; reducirla a «N vistas + iso sí/no» hacía que el motor
        // rellenara el hueco de la sección con otra ortogonal. Se traducen con el mismo criterio
        // que el resto: solo lo que la medida sostiene (>0), null si no.
        int? ortos = recipe.MedianOrtho > 0 ? recipe.MedianOrtho : null;
        int? secciones = recipe.MedianSection > 0 ? recipe.MedianSection : null;
        if (ortos is int o) notas.Add($"{o} ortogonal(es) de mediana");
        if (secciones is int s) notas.Add($"{s} sección(es) de mediana");

        notas.Add($"receta [{recipe.Family}×{recipe.Level}] {recipe.ModalShape}, soporte {recipe.Support}");
        return new DocumentDecision(iso, vistas, notas, seccion, ortos, secciones);
    }

    /// <summary>Decisión para (familia × nivel), o null si no hay receta con soporte.</summary>
    public static DocumentDecision? Decide(
        IReadOnlyList<ViewRecipePattern> recipes, string family, string level) =>
        Decide(recipes, family, level, null, null);

    /// <summary>Decisión con el ESTRATO de la pieza (CRIT-E): coge la receta más específica que
    /// aplique y degrada sola hasta la histórica.</summary>
    public static DocumentDecision? Decide(
        IReadOnlyList<ViewRecipePattern> recipes, string family, string level,
        string? tipoPieza, string? complejidad) =>
        Find(recipes, family, level, tipoPieza, complejidad) is { } receta ? ToDecision(receta) : null;
}
