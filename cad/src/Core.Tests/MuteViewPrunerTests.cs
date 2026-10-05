using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Pke;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la PODA DE VISTAS MUDAS (96ª, petición del usuario). El criterio **depende del nivel**:
/// en **montaje** manda que la vista lleve COTAS (el plano sirve para posicionar); en **conjunto**
/// manda que muestre ELEMENTOS propios (el plano sirve para ver el ensamblaje).
///
/// El caso que da sentido a todo es el 3: la Trasera real del canario —0 cotas y 24 aristas
/// exclusivas— se PODA en montaje y se CONSERVA en conjunto. Con un criterio único, una de las dos
/// decisiones sería errónea.
/// </summary>
internal static class MuteViewPrunerTests
{
    private static readonly string[] Cuatro = { "Frontal", "Lateral", "Superior", "Trasera" };

    // Datos REALES del canario (`14142-9077-301_Conjunto_Acotado`, corrida 20260731_112052).
    private static readonly Dictionary<string, int> CotasReales = new()
    { ["Frontal"] = 5, ["Lateral"] = 5, ["Superior"] = 9, ["Trasera"] = 0 };
    private static readonly Dictionary<string, int> PropiasReales = new()
    { ["Frontal"] = 12, ["Lateral"] = 12, ["Superior"] = 8, ["Trasera"] = 24 };

    public static void Run()
    {
        // ── Caso 1: MONTAJE — manda la cota. La Trasera (0 cotas) se poda.
        var montaje = MuteViewPruner.Decide(Cuatro, CotasReales, PropiasReales, PlanoLevel.Montaje);
        if (montaje.ToRemove.Count != 1 || montaje.ToRemove[0] != "Trasera")
            throw new Exception($"En montaje debía podar solo la Trasera: {string.Join(",", montaje.ToRemove)}.");

        // ── Caso 2: CONJUNTO — mandan los elementos. La MISMA Trasera se CONSERVA, porque sus 24
        // aristas exclusivas no las enseña ninguna otra vista.
        var conjunto = MuteViewPruner.Decide(Cuatro, CotasReales, PropiasReales, PlanoLevel.Conjunto);
        if (conjunto.ToRemove.Count != 0)
            throw new Exception($"En conjunto no debía podar nada: {string.Join(",", conjunto.ToRemove)}.");

        // ── Caso 3 — EL QUE JUSTIFICA LA REGLA: mismos datos, distinto nivel, distinta decisión.
        if (montaje.ToRemove.Count == conjunto.ToRemove.Count)
            throw new Exception("Con los mismos datos, montaje y conjunto DEBEN decidir distinto.");

        // ── Caso 4: en conjunto sí se poda la vista sin aristas propias — mientras el SUELO lo
        // permita. Aquí solo la Frontal está sin geometría exclusiva: quedan 3 ⇒ se poda.
        var unaSinGeometria = new Dictionary<string, int>
        { ["Frontal"] = 0, ["Lateral"] = 7, ["Superior"] = 9, ["Trasera"] = 4 };
        var v4 = MuteViewPruner.Decide(Cuatro, CotasReales, unaSinGeometria, PlanoLevel.Conjunto);
        if (v4.ToRemove.Count != 1 || v4.ToRemove[0] != "Frontal")
            throw new Exception($"En conjunto debía podar la que no aporta geometría: {string.Join(",", v4.ToRemove)}.");

        // ── Caso 4-bis — EL SUELO DE ORTOGONALES (97ª): los MISMOS datos con DOS vistas sin
        // geometría dejarían 2 ortogonales, y por debajo de 3 la medida da signo impredecible
        // (Soportación: dos hojas gemelas 3→2 dieron +5 y −5; una 3→1 dio −8). No se poda.
        var dosSinGeometria = new Dictionary<string, int>
        { ["Frontal"] = 0, ["Lateral"] = 0, ["Superior"] = 9, ["Trasera"] = 4 };
        var v4b = MuteViewPruner.Decide(Cuatro, CotasReales, dosSinGeometria, PlanoLevel.Conjunto);
        if (v4b.ToRemove.Count != 0)
            throw new Exception($"El suelo debía impedir la poda: {string.Join(",", v4b.ToRemove)}.");
        if (!v4b.Reason.Contains("suelo") && !v4b.Reason.Contains("< 3"))
            throw new Exception("El suelo se DECLARA en el motivo, no se aplica en silencio.");

        // ── Caso 4-ter: el caso REAL que motivó el suelo — 3 ortogonales, una sin cota, en montaje.
        // Podarla dejaría 2 ⇒ no se poda (antes se podaba y costó −5 de Document en Pilar frontañ).
        var tres = new[] { "Frontal", "Lateral", "Superior" };
        var pilar = new Dictionary<string, int> { ["Frontal"] = 3, ["Lateral"] = 4, ["Superior"] = 0 };
        if (MuteViewPruner.Decide(tres, pilar, null, PlanoLevel.Montaje).ToRemove.Count != 0)
            throw new Exception("Con 3 ortogonales no se poda: dejaría 2 y eso se midió negativo.");

        // ── Caso 5: FABRICACIÓN no se poda. E9 ya midió que ahí recortar aleja del delineante.
        var fab = MuteViewPruner.Decide(Cuatro, CotasReales, PropiasReales, PlanoLevel.Fabricacion);
        if (fab.ToRemove.Count != 0)
            throw new Exception("En fabricación no se poda: E9 lo midió negativo.");

        // ── Caso 6: SIN señal de nivel no se decide. Inventar el criterio sería peor que no podar.
        if (MuteViewPruner.Decide(Cuatro, CotasReales, PropiasReales, null).ToRemove.Count != 0)
            throw new Exception("Sin nivel no se poda nada.");
        if (MuteViewPruner.Decide(Cuatro, CotasReales, PropiasReales, "sin-senal").ToRemove.Count != 0)
            throw new Exception("Con nivel no reconocido no se poda nada.");

        // ── Caso 7 — EL CASO LÍMITE: si NINGUNA lleva cota, la regla literal borraría el plano entero.
        // Hasta la 96ª se conservaba la principal y se podaban las otras 3; desde la 97ª el SUELO lo
        // impide antes — y es más seguro, porque aquella salvaguarda dejaba UNA sola ortogonal, que es
        // exactamente la configuración peor medida (Pilar trasero: 3→1, Document −8).
        var v7 = MuteViewPruner.Decide(Cuatro, new Dictionary<string, int>(), null, PlanoLevel.Montaje);
        if (v7.ToRemove.Count != 0)
            throw new Exception($"Con todas mudas no se poda nada (suelo): {string.Join(",", v7.ToRemove)}.");
        if (string.IsNullOrWhiteSpace(v7.Reason))
            throw new Exception("El caso límite se declara, no se pasa callando.");

        // ── Caso 8: degenerados y motivo siempre presente.
        if (MuteViewPruner.Decide(Array.Empty<string>(), CotasReales, PropiasReales, PlanoLevel.Montaje).ToRemove.Count != 0)
            throw new Exception("Sin ortogonales no hay nada que podar.");
        // ── Caso 9 — LOS DOS REGÍMENES (97ª): el suelo es PARÁMETRO porque depende de CUÁNDO se poda.
        // Podando al final (deja hueco) el suelo es 3 y 3→2 no se toca; podando ANTES de colocar, la
        // rejilla se re-planifica para las supervivientes, no hay hueco y el suelo baja a 1.
        var tresOrtos = new[] { "Frontal", "Lateral", "Superior" };
        var unaMuda = new Dictionary<string, int> { ["Frontal"] = 3, ["Lateral"] = 4, ["Superior"] = 0 };
        if (MuteViewPruner.Decide(tresOrtos, unaMuda, null, PlanoLevel.Montaje, 3).ToRemove.Count != 0)
            throw new Exception("Régimen tardío (suelo 3): con 3 ortogonales no se poda.");
        var previa = MuteViewPruner.Decide(tresOrtos, unaMuda, null, PlanoLevel.Montaje, 1);
        if (previa.ToRemove.Count != 1 || previa.ToRemove[0] != "Superior")
            throw new Exception($"Régimen previo (suelo 1): debía podar la muda: {string.Join(",", previa.ToRemove)}.");

        // Y con suelo 1 y TODAS mudas sigue en pie la salvaguarda de siempre: se conserva la principal.
        var todasMudas = MuteViewPruner.Decide(tresOrtos, new Dictionary<string, int>(), null, PlanoLevel.Montaje, 1);
        if (todasMudas.ToRemove.Count != 2 || todasMudas.ToRemove.Contains("Frontal"))
            throw new Exception("Con suelo 1 y todas mudas se conserva la PRINCIPAL y se podan las demás.");

        foreach (var v in new[] { montaje, conjunto, v4, v4b, fab, v7, previa, todasMudas })
            if (string.IsNullOrWhiteSpace(v.Reason))
                throw new Exception("Toda decisión de poda debe traer su explicación.");

        Console.WriteLine("Pruebas de la poda de vistas MUDAS por NIVEL (96ª) + suelo de ortogonales (97ª): OK");
    }
}
