namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Veredicto de poda: qué vistas sobran y por qué se conserva el resto.</summary>
/// <param name="ToRemove">Nombres de las vistas que deben desaparecer.</param>
/// <param name="Reason">Explicación legible — nada se borra en silencio.</param>
public sealed record MuteViewVerdict(IReadOnlyList<string> ToRemove, string Reason);

/// <summary>
/// PODA DE VISTAS MUDAS (petición del usuario, 96ª): *«si después de la clasificación de cotas hay
/// vistas a las que no se atribuye ninguna, esas vistas deben desaparecer»*.
///
/// **Cuándo decide**: DESPUÉS de acotar, no antes. Es la diferencia con E9, que decidía la
/// composición al arrancar y por eso tenía que adivinar. Aquí no se adivina: se mira el reparto real.
///
/// **Qué NO se toca, y son salvaguardas, no adornos**:
/// · **La isométrica**, nunca — no se acota jamás, así que la regla la borraría siempre, y el usuario
///   la pidió explícitamente desde la 90ª.
/// · **La última ortogonal**: un plano sin ninguna vista acotable no es un plano. Si ninguna llevara
///   cota, se conserva la primera por orden de importancia.
/// · Las vistas que **no son ortogonales** (detalles, secciones): tienen su propia lógica y su propio
///   motivo para existir.
///
/// ⚠️ **Lo que esta regla SÍ destruye, medido y declarado**: en el canario la vista sin cotas es
/// siempre la **Trasera**, y es la que MÁS aristas exclusivas tiene (24, 11, 13 y 4 según el plano) —
/// geometría que no aparece en ninguna otra vista. Borrarla la pierde. Es una decisión del usuario
/// tomada CON ese dato delante: una vista que ocupa un cuarto de hoja sin una sola cota es difícil de
/// justificar ante el taller. Queda escrito aquí para que nadie lo redescubra creyendo que fue un
/// descuido.
///
/// **Puro**: decide sobre nombres y recuentos; no borra nada. El ejecutor COM aplica.
/// </summary>
public static class MuteViewPruner
{
    /// <summary>
    /// ⭐ **EL CRITERIO DEPENDE DEL NIVEL DE PLANO** (refinamiento del usuario, 96ª), y no es un
    /// matiz: es lo que hace que la regla sea correcta en vez de destructiva.
    ///
    /// | Nivel | Qué hace útil a una vista | Por qué |
    /// |---|---|---|
    /// | **montaje** | que lleve **COTAS** | el plano de montaje sirve para POSICIONAR: una vista sin cotas no dice cómo se monta nada |
    /// | **conjunto** | que muestre **ELEMENTOS propios** | el plano de conjunto sirve para VER el ensamblaje: una vista con geometría exclusiva informa aunque no lleve una sola cota |
    /// | **fabricación** | *(no se poda)* | E9 ya midió aquí que recortar vistas SUBE el score y ALEJA del delineante (Document 77→72/74). Sin evidencia nueva, no se toca |
    ///
    /// Esa diferencia resuelve el conflicto que la medida destapó: en el canario la vista sin cotas es
    /// siempre la **Trasera** y es justo la que MÁS aristas exclusivas tiene (24, 11, 13 y 4). Con un
    /// criterio único se perdería esa geometría en los conjuntos; con el criterio por nivel, en
    /// conjunto se **conserva** (tiene elementos propios) y en montaje se **poda** (no tiene cotas).
    /// </summary>
    /// <param name="orthoViewsInPriorityOrder">Ortogonales, de más a menos importante.</param>
    /// <param name="dimensionsByView">Cotas atribuidas a cada vista — **por ANCLA**, no por la
    /// posición del texto: el optimizador saca los textos fuera de su vista legítimamente, y contarlos
    /// así diría que TODAS están mudas (medido en la 96ª: el 100 % de las cotas sin atribuir).</param>
    /// <param name="ownEdgesByView">Aristas EXCLUSIVAS de cada vista (su `Edge.TransientKey` no
    /// aparece en ninguna otra). Solo se usa en nivel `conjunto`.</param>
    /// <param name="planoLevel">`PlanoLevel.Montaje` · `Conjunto` · `Fabricacion`.</param>
    /// <param name="minOrthosAfterPrune">Suelo de ortogonales supervivientes. **3 por defecto**, que es
    /// el valor que la medida exige cuando la poda ocurre DESPUÉS de colocar (deja hueco). Cuando la
    /// poda ocurre ANTES de colocar y la rejilla se re-planifica para las supervivientes, el hueco no
    /// llega a existir y el llamador puede bajarlo a **1** — un plano necesita al menos una vista.</param>
    public static MuteViewVerdict Decide(
        IReadOnlyList<string> orthoViewsInPriorityOrder,
        IReadOnlyDictionary<string, int> dimensionsByView,
        IReadOnlyDictionary<string, int>? ownEdgesByView = null,
        string? planoLevel = null,
        int minOrthosAfterPrune = 3)
    {
        if (orthoViewsInPriorityOrder == null || orthoViewsInPriorityOrder.Count == 0)
            return new MuteViewVerdict(Array.Empty<string>(), "sin ortogonales: nada que podar");

        int Cotas(string v) => dimensionsByView != null && dimensionsByView.TryGetValue(v, out var n) ? n : 0;
        int Propias(string v) => ownEdgesByView != null && ownEdgesByView.TryGetValue(v, out var n) ? n : 0;

        var nivel = (planoLevel ?? "").Trim().ToLowerInvariant();

        // FABRICACIÓN: no se poda. E9 lo midió y salió negativo; sin medida nueva no se repite.
        if (nivel == "fabricacion")
            return new MuteViewVerdict(Array.Empty<string>(),
                "nivel fabricación: no se poda (E9 midió que recortar vistas aquí ALEJA del delineante)");

        // Sin señal de nivel no se decide: inventar el criterio sería peor que no podar.
        if (nivel != "montaje" && nivel != "conjunto")
            return new MuteViewVerdict(Array.Empty<string>(),
                $"nivel '{planoLevel ?? "(sin señal)"}' no reconocido: no se poda — el criterio depende del nivel");

        // El criterio, por nivel.
        bool EsMuda(string v) => nivel == "montaje" ? Cotas(v) == 0 : Propias(v) == 0;
        var queMide = nivel == "montaje" ? "cota" : "arista propia";

        var mudas = orthoViewsInPriorityOrder.Where(EsMuda).ToList();
        var utiles = orthoViewsInPriorityOrder.Count - mudas.Count;

        if (mudas.Count == 0)
            return new MuteViewVerdict(Array.Empty<string>(),
                $"nivel {nivel}: las {orthoViewsInPriorityOrder.Count} ortogonales tienen {queMide}: no se poda ninguna");

        // ── SUELO DE ORTOGONALES (97ª) — la salvaguarda que la MEDIDA pidió ──────────────────────
        // La 96ª adoptó la poda con una media (+1 en el canario). La 97ª la midió PLANO A PLANO en dos
        // proyectos, y el efecto es real pero de signo CONTRARIO según cuántas ortogonales quedan:
        //
        //   | Hoja                        | ortos antes→después | Document |
        //   | canario E01 / E02 / E03     | 4 → 3               | +3 / +2 / +3 |
        //   | Soportación Riostra         | 3 → 2               | **+5** |
        //   | Soportación Pilar frontañ   | 3 → 2               | **−5** |
        //   | Soportación Pilar trasero   | 3 → **1**           | **−8** |
        //
        // Los demás planos emparejados salen IDÉNTICOS: el efecto está atribuido, no es ruido. Lo que
        // no es predecible es el SIGNO cuando quedan ≤2 — dos hojas gemelas (3→2) dan +5 y −5. Y la
        // media lo tapaba: Soportación pierde 1 punto de Document —dentro de la tolerancia del gate—
        // con un plano perdiendo 8. Un gate que promedia no protege del daño concentrado.
        //
        // ⇒ Se poda SOLO mientras queden >= 3 ortogonales, que es el único caso medido positivo (3 de
        // 3 planos). Renuncia consciente: se pierde el +5 de la Riostra. Se prefiere porque su gemelo
        // exacto da −5: con lo que hoy se sabe, 3→2 es una moneda al aire, y esta casa no adopta
        // monedas al aire. Si alguien halla el discriminante entre esas dos hojas, este suelo baja.
        // ⚠️ Alcance HONESTO de la evidencia: las seis hojas medidas son de nivel **montaje**; en
        // conjunto la poda no llegó a disparar en ninguno de los dos proyectos. El suelo se aplica
        // igualmente a conjunto **por prudencia, no por medida** — restringir solo puede costar una
        // mejora, mientras que no restringir ya se ha visto costar 8 puntos en un plano.
        //
        // Y absorbe la salvaguarda anterior («si NINGUNA es útil se conserva la principal y se podan
        // las demás»): con el suelo, un plano en el que ninguna vista lleva cota **no se toca**, que es
        // lo mismo que aquella regla perseguía —un plano sin vistas no es un plano— pero sin dejar una
        // sola ortogonal, que es justo la configuración peor medida (−8).
        // El suelo es PARÁMETRO y no constante porque depende de CUÁNDO se poda: con la poda al final
        // (deja hueco) vale 3; con la poda ANTES de colocar y la rejilla re-planificada, 1.
        var suelo = Math.Max(1, minOrthosAfterPrune);
        if (utiles < suelo)
        {
            // Con suelo 1 esto solo salta si NINGUNA vista es útil: se conserva la principal, que es la
            // salvaguarda de siempre — un plano sin vistas no es un plano.
            if (suelo <= 1 && utiles == 0)
            {
                var conservada = orthoViewsInPriorityOrder[0];
                var resto = orthoViewsInPriorityOrder.Skip(1).ToList();
                return new MuteViewVerdict(resto,
                    $"nivel {nivel}: NINGUNA de las {orthoViewsInPriorityOrder.Count} ortogonales tiene " +
                    $"{queMide} — se conserva '{conservada}' (la principal) y se podan {resto.Count}: " +
                    "un plano sin vistas no existe");
            }

            return new MuteViewVerdict(Array.Empty<string>(),
                $"nivel {nivel}: {mudas.Count} sin {queMide}, pero podarlas dejaría {utiles} ortogonal(es) " +
                $"(suelo {suelo}) ⇒ no se poda: por debajo de ese suelo, y podando DESPUÉS de colocar, " +
                "la medida da signo impredecible (97ª)");
        }

        return new MuteViewVerdict(mudas,
            $"nivel {nivel}: {mudas.Count} de {orthoViewsInPriorityOrder.Count} ortogonal(es) sin {queMide} " +
            $"⇒ se podan: {string.Join(", ", mudas)}");
    }
}
