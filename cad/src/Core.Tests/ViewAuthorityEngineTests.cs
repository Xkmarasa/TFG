using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Pruebas del ViewAuthorityEngine (19ª entrega): TODAS las señales entran, UNA
/// decisión sale — con los casos que las corridas de la 100.2/100.4 midieron de verdad. La
/// regla que atraviesa todos: nada desaparece en silencio; toda resolución lleva los dos
/// motivos (el del proponente y el del engine).</summary>
internal static class ViewAuthorityEngineTests
{
    private static readonly string[] Rejilla = { "Frontal", "Lateral", "Superior", "Trasera" };

    public static void Run()
    {
        // ── Caso 1 — LA PREGUNTA DE LA 100.5.5 (Soportación): el perfil de montaje quita la
        // Superior… y la geometría la exige. El perfil NO tiene permiso: informa, el Required
        // gana, y el conflicto queda RESUELTO Y DECLARADO (no es AuthorityConflict: hay
        // resolución explícita).
        var estructura = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla,
            ProfileAllowed: new[] { "Frontal", "Lateral", "Trasera" },
            Required: new[] { new AuthoritySignal("Superior", "taladros redondos en Superior") }));
        if (!estructura.SecondaryViews.Contains("Superior") || estructura.AuthorityConflict ||
            !estructura.AuthorityTrace.Any(t => t.Contains("Required gana")))
            throw new System.Exception($"El perfil no puede eliminar un Required: {string.Join(" | ", estructura.AuthorityTrace)}");

        // ── Caso 1-bis — el MISMO perfil sin Required: el recorte es legítimo y queda atribuido.
        var sinRequired = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla, ProfileAllowed: new[] { "Frontal", "Lateral", "Trasera" }));
        if (sinRequired.SecondaryViews.Contains("Superior") || sinRequired.AuthorityConflict ||
            !sinRequired.AuthorityTrace.Any(t => t.Contains("Perfil/Politica −Superior")))
            throw new System.Exception("Sin Required, el conjunto permitido del perfil se respeta y se atribuye.");

        // ── Caso 2 — E0x MONTAJE (canario): la Trasera muda (0 cotas, 0 exclusivas) se propone
        // podar → ACEPTADA con el motivo del proponente; el suelo (4→3) lo permite.
        var montaje = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla,
            PruneProposals: new[] { new AuthoritySignal("Trasera", "0 cotas en montaje") },
            ExclusiveInfo: new Dictionary<string, int> { ["Trasera"] = 0 }));
        if (!montaje.SuppressedViews.Contains("Trasera") || montaje.SecondaryViews.Count != 3 ||
            montaje.AuthorityConflict)
            throw new System.Exception($"La poda de una muda sin información exclusiva se acepta: {montaje.Summary()}");

        // ── Caso 3 — CONJUNTO (canario): la MISMA Trasera con 24 aristas exclusivas → RECHAZADA
        // con el dato. El criterio por nivel del usuario, ahora como juicio del engine.
        var conjunto = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla,
            PruneProposals: new[] { new AuthoritySignal("Trasera", "0 cotas en conjunto") },
            ExclusiveInfo: new Dictionary<string, int> { ["Trasera"] = 24 }));
        if (conjunto.SuppressedViews.Count != 0 ||
            !conjunto.AuthorityTrace.Any(t => t.Contains("24 arista")))
            throw new System.Exception("Una vista con información exclusiva no se poda sin declararlo.");

        // ── Caso 4 — proponer podar un REQUIRED es el caso C: rechazo + conflicto DECLARADO.
        var casoC = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla,
            Required: new[] { new AuthoritySignal("Superior", "taladros") },
            PruneProposals: new[] { new AuthoritySignal("Superior", "recorte estadístico") }));
        if (!casoC.AuthorityConflict || casoC.SuppressedViews.Count != 0 ||
            !casoC.AuthorityTrace.Any(t => t.Contains("RECHAZADA: es Required")))
            throw new System.Exception("Podar un Required se rechaza y el conflicto se declara.");

        // ── Caso 5 — el SUELO (97ª): con 3 compuestas, podar dejaría 2 → rechazo declarado.
        var suelo = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            new[] { "Frontal", "Lateral", "Superior" },
            PruneProposals: new[] { new AuthoritySignal("Superior", "0 cotas") }));
        if (suelo.SuppressedViews.Count != 0 || !suelo.AuthorityTrace.Any(t => t.Contains("suelo")))
            throw new System.Exception("El suelo se declara en el rechazo, no se aplica en silencio.");

        // ── Caso 6 — CONSISTENCIA CON EL ÁRBITRO 100.3 (las 12 piezas de Soportación): receta
        // F+L, Required Superior → el mismo conjunto que ViewPlanner.Resolve, elemento a elemento.
        var receta = new[] { "Frontal", "Lateral" };
        var engine = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla, RecipePreferred: receta,
            Required: new[] { new AuthoritySignal("Superior", "taladros redondos") }));
        var arbitro = ViewPlanner.Resolve(Rejilla, receta, "Superior");
        if (!engine.SecondaryViews.OrderBy(x => x).SequenceEqual(arbitro.Decision.OrderBy(x => x)))
            throw new System.Exception($"El engine debe generalizar al árbitro, no contradecirlo: " +
                $"engine={string.Join("+", engine.SecondaryViews)} vs arbitro={string.Join("+", arbitro.Decision)}");

        // ── Caso 7 — P100 completo: sin receta, Required Superior, dominancia + propósitos.
        var p100 = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla,
            Required: new[] { new AuthoritySignal("Superior", "1/1 taladros redondos") },
            PrimaryHint: new AuthoritySignal("Superior", "la vista redonda manda (revisión humana)"),
            Purposes: new[]
            {
                new ViewPurpose("Superior", CompositionPurposes.DefineHoles),
                new ViewPurpose("Frontal", CompositionPurposes.DefineForm),
            },
            HasSymmetry: true));
        if (p100.PrimaryView != "Superior" || p100.Purposes.Count != 2 ||
            !p100.Constraints.Any(c => c.Contains("acotar una vez")) || p100.AuthorityConflict)
            throw new System.Exception($"P100: dominancia+propósitos+simetría deben estamparse: {p100.Summary()}");

        // ── Caso 8 — MinimalStart subordinado: con suelo 3 la reducción a 1 se RECHAZA; con
        // suelo 1 se acepta y cada exclusión queda atribuida.
        var e9Rechazado = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla, MinimalStartAllowed: new[] { "Frontal" }));
        if (e9Rechazado.SecondaryViews.Count != 4 ||
            !e9Rechazado.AuthorityTrace.Any(t => t.Contains("MinimalStart RECHAZADO")))
            throw new System.Exception("El arranque mínimo respeta el suelo o se rechaza declarándolo.");
        var e9Aceptado = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla, MinimalStartAllowed: new[] { "Frontal" }, MinOrthosFloor: 1));
        if (e9Aceptado.SecondaryViews.Count != 1 ||
            !e9Aceptado.AuthorityTrace.Any(t => t.Contains("MinimalStart −Lateral")))
            throw new System.Exception("Con suelo 1 el arranque mínimo reduce y atribuye cada exclusión.");

        // ── Caso 10 — LA PARIDAD DE LA 100.5.5 (27ª): el criterio POR NIVEL de la poda (96ª)
        // viaja en las SEÑALES, no en el engine. E01 real: Trasera 0 cotas y 11 aristas propias.
        // En MONTAJE manda la COTA ⇒ el dato de aristas se declara en el motivo pero NO entra
        // como ExclusiveInfo — la poda se acepta (la medida de la 97ª: +3/+2/+3). En CONJUNTO
        // mandan los ELEMENTOS ⇒ el mismo dato entra como ExclusiveInfo y veta.
        var e01Montaje = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla,
            PruneProposals: new[] { new AuthoritySignal("Trasera", "0 cota(s) · 11 arista(s) propia(s) — nivel montaje: manda la cota") }));
        if (!e01Montaje.SuppressedViews.Contains("Trasera"))
            throw new System.Exception("100.5.5 paridad: en montaje la poda de la Trasera con aristas propias se ACEPTA (manda la cota).");
        var e01Conjunto = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla,
            PruneProposals: new[] { new AuthoritySignal("Trasera", "0 cota(s) · 11 arista(s) propia(s) — nivel conjunto") },
            ExclusiveInfo: new Dictionary<string, int> { ["Trasera"] = 11 }));
        if (e01Conjunto.SuppressedViews.Count != 0)
            throw new System.Exception("100.5.5 paridad: en conjunto las 11 aristas propias vetan la poda.");

        // ── Caso 11 — LA SUPRESIÓN INFORMADA COMO SEÑAL (100.5.5-R1, 27ª): su juez es la
        // MATRIZ de cobertura, NO el recuento de aristas — el veto de ExclusiveInfo NO le
        // aplica (a diferencia de la poda); Required y suelo SÍ. El engine es el último
        // escritor: la resolución sale sin la vista y nadie escribe después.
        var supresion = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla,
            ExclusiveInfo: new Dictionary<string, int> { ["Trasera"] = 24 }, // NO veta supresiones
            MinOrthosFloor: 2,
            SuppressionDecisions: new[] { new AuthoritySignal("Trasera", "veredicto del DimensionPlanner + reasignación completa") }));
        if (!supresion.SuppressedViews.Contains("Trasera") || supresion.SecondaryViews.Contains("Trasera") ||
            supresion.AuthorityConflict)
            throw new System.Exception($"La supresión informada se incorpora a la resolución (la matriz juzga, no las aristas): {supresion.Summary()}");
        var supRequired = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            Rejilla,
            Required: new[] { new AuthoritySignal("Superior", "taladros") },
            MinOrthosFloor: 2,
            SuppressionDecisions: new[] { new AuthoritySignal("Superior", "veredicto") }));
        if (supRequired.SuppressedViews.Count != 0 || !supRequired.AuthorityConflict ||
            !supRequired.AuthorityTrace.Any(t => t.Contains("Supresion de 'Superior' RECHAZADA")))
            throw new System.Exception("Suprimir un Required se rechaza con conflicto declarado.");
        var supSuelo = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            new[] { "Frontal", "Lateral" },
            MinOrthosFloor: 2,
            SuppressionDecisions: new[] { new AuthoritySignal("Frontal", "veredicto") }));
        if (supSuelo.SuppressedViews.Count != 0 || !supSuelo.AuthorityTrace.Any(t => t.Contains("suelo")))
            throw new System.Exception("La supresión respeta el suelo o se rechaza declarándolo.");

        // ── Caso 12 — LA RUTA DE CHAPA (100.5.6, 28ª): la clasificación declara el TECHO y el
        // gemelo de la escalada entra como PROPUESTA — la regla que era un `if` en el ejecutor,
        // ahora dato + juicio explicable. Se prueban los DOS techos porque el mecanismo debe
        // funcionar en ambos sentidos, pero ⚠️ **el techo VIGENTE es 1 para toda chapa
        // no-Complex** (orden del usuario 05-08: el gemelo se mata como FIGURA y sobrevive como
        // SEÑAL; ver el bloque de `PartDrawingBuilder`): con él, la rama de «techo 2» de abajo
        // NO se alcanza hoy en producción y queda como prueba del mecanismo — y como la vía de
        // vuelta si alguna medida futura pide el gemelo.
        var plegada = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            new[] { "Desarrollo" }, MinOrthosFloor: 1, MaxOrthos: 2,
            AdditionProposals: new[] { new AuthoritySignal("Desarrollo B", "chapa plegada saturada: repartir cotas y radios") }));
        if (!plegada.SecondaryViews.Contains("Desarrollo B") || plegada.SecondaryViews.Count != 2 ||
            !plegada.AuthorityTrace.Any(t => t.Contains("Adicion +Desarrollo B ACEPTADA")))
            throw new System.Exception($"Chapa plegada: el gemelo propuesto se acepta y queda atribuido: {plegada.Summary()}");
        var plana = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            new[] { "Desarrollo" }, MinOrthosFloor: 1, MaxOrthos: 1,
            AdditionProposals: new[] { new AuthoritySignal("Desarrollo B", "saturada") }));
        if (plana.SecondaryViews.Count != 1 || plana.SecondaryViews.Contains("Desarrollo B") ||
            !plana.AuthorityTrace.Any(t => t.Contains("techo de 1 ortogonal")))
            throw new System.Exception($"Chapa plana: la adición se RECHAZA por el techo, y se declara: {string.Join(" | ", plana.AuthorityTrace)}");
        // Sin propuesta no pasa nada, y el techo por sí solo no recorta lo ya compuesto
        // (la clasificación Complex compone 2 y no se toca).
        var compleja = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            new[] { "Desarrollo", "Plegada" }, MinOrthosFloor: 1, MaxOrthos: 2));
        if (compleja.SecondaryViews.Count != 2 || compleja.SuppressedViews.Count != 0)
            throw new System.Exception("El techo NO recorta lo ya compuesto: solo veta adiciones.");

        // ── Caso 13 — B3 (30ª): la vista PLEGADA exigida por eje de plegado entra como Required
        // en la resolución de PLAN de la chapa Bent (capacidad declarada Desarrollo+Plegada), y
        // con ella compuesta el gemelo de la saturación queda rechazado por el techo — B4 se
        // valida de rebote: los Required hacen innecesario al gemelo, sin tocar el techo.
        var bentB3 = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            new[] { "Desarrollo", "Plegada" }, MinOrthosFloor: 1,
            Required: new[] { new AuthoritySignal("Plegada", "2 caras de pliegue eje Y: el perfil se ve en Front") }));
        if (!bentB3.SecondaryViews.Contains("Plegada") || bentB3.SecondaryViews.Count != 2 ||
            bentB3.AuthorityConflict ||
            bentB3.AuthorityTrace.Any(t => t.Contains("INSATISFACIBLE")))
            throw new System.Exception($"B3: la Plegada Required se compone sin conflicto: {bentB3.Summary()}");
        var bentB3Saturada = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            new[] { "Desarrollo", "Plegada" }, MinOrthosFloor: 1, MaxOrthos: 1,
            Required: new[] { new AuthoritySignal("Plegada", "perfil de plegado exigido (B3)") },
            AdditionProposals: new[] { new AuthoritySignal("Desarrollo B", "chapa plegada saturada") }));
        if (!bentB3Saturada.SecondaryViews.Contains("Plegada") ||
            bentB3Saturada.SecondaryViews.Contains("Desarrollo B") ||
            !bentB3Saturada.AuthorityTrace.Any(t => t.Contains("techo")))
            throw new System.Exception(
                $"B3+saturación: la Plegada Required se conserva (el techo solo frena ADICIONES) y el gemelo " +
                $"se rechaza declarándolo: {string.Join(" | ", bentB3Saturada.AuthorityTrace)}");

        // ── Caso 13-bis — el EXTREMO (petición del usuario, 30ª): una supresión que intenta
        // quitar la Plegada Required de B3. El engine debe RECHAZARLA con conflicto declarado,
        // conservar la vista compuesta y dejar la atribución limpia — el ejecutor no tiene nada
        // que deshacer después (mutations_after_resolution = 0 por construcción: la resolución
        // ya sale correcta, no corregida).
        var bentB3Supresion = ViewAuthorityEngine.Decide(new ViewAuthoritySignals(
            new[] { "Desarrollo", "Plegada" }, MinOrthosFloor: 1,
            Required: new[] { new AuthoritySignal("Plegada", "perfil de plegado exigido (B3)") },
            SuppressionDecisions: new[] { new AuthoritySignal("Plegada", "veredicto de matriz previo") }));
        if (!bentB3Supresion.SecondaryViews.Contains("Plegada") ||
            bentB3Supresion.SuppressedViews.Count != 0 ||
            !bentB3Supresion.AuthorityConflict ||
            !bentB3Supresion.AuthorityTrace.Any(t => t.Contains("Supresion de 'Plegada' RECHAZADA: es Required")))
            throw new System.Exception(
                $"B3+supresión: el Required de plegado JAMÁS se suprime — rechazo con conflicto declarado y " +
                $"la vista conservada: {string.Join(" | ", bentB3Supresion.AuthorityTrace)}");

        // ── Caso 9 — la línea [ViewAuthority] lleva planned→resolved y el veredicto.
        var resumen = ViewAuthorityEngine.Summary(
            new ViewAuthoritySignals(Rejilla), ViewAuthorityEngine.Decide(new ViewAuthoritySignals(Rejilla)));
        if (!resumen.Contains("planned=") || !resumen.Contains("resolved=") ||
            !resumen.Contains("authority_conflict=no"))
            throw new System.Exception($"El resumen debe declarar planned→resolved: {resumen}");

        System.Console.WriteLine("Pruebas del ViewAuthorityEngine (autoridad de resolución, 19ª entrega): OK");
    }
}
