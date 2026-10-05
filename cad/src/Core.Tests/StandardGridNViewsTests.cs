using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la REJILLA ESTÁNDAR PARA N VISTAS (97ª) — la de **montaje y conjunto**, que es donde la
/// poda de vistas mudas actúa de verdad y donde hasta ahora no había forma de re-planificar.
///
/// Lo que se comprueba es lo mismo que en su hermana de pieza y por la misma razón medida: que al
/// quitar una vista **no quede el HUECO**. Con la poda tardía (borrar al final, sin recolocar) el eje
/// Document del Behaviour daba +2/+3 al pasar de 4 a 3 vistas, pero **−5 y −8** al dejar 2 y 1.
/// </summary>
internal static class StandardGridNViewsTests
{
    private static readonly LayoutBox Hoja = new(0, 84, 0, 59);   // A1 aprox, en cm
    private const double Outer = 1.0, DimMargin = 2.0;

    private static List<PlannedViewCell> Plan(params string[] orthos) =>
        ViewLayoutPlanner.PlanStandardGridViews(Hoja, null, Outer, DimMargin, orthos);

    public static void Run()
    {
        // ── Caso 1 (protege de una regresión silenciosa): con las CUATRO y con iso, la rejilla nueva
        // debe ser IDÉNTICA a la histórica. La base de escala y la creación de vistas comparten esta
        // aritmética: moverla un cm cambiaría TODOS los planos de estructura sin que nadie lo pida.
        var historica = ViewLayoutPlanner.PlanStandardGridViews(Hoja, null, Outer, DimMargin);
        var cuatro = Plan("Frontal", "Lateral", "Trasera", "Superior");
        if (cuatro.Count != historica.Count)
            throw new Exception($"Con 4 ortogonales debía dar {historica.Count} celdas: {cuatro.Count}.");
        for (var i = 0; i < historica.Count; i++)
        {
            var a = historica[i]; var b = cuatro[i];
            if (a.Name != b.Name || Math.Abs(a.CenterX - b.CenterX) > 1e-9 ||
                Math.Abs(a.CenterY - b.CenterY) > 1e-9 || Math.Abs(a.CellW - b.CellW) > 1e-9 ||
                Math.Abs(a.CellH - b.CellH) > 1e-9)
                throw new Exception($"La rejilla de 4 debe ser IDÉNTICA a la histórica; difiere en '{a.Name}'.");
        }

        // ── Caso 2: la ISOMÉTRICA sigue estando (petición del usuario desde la 90ª) y se piden
        // exactamente las ortogonales solicitadas, ni una más.
        foreach (var n in new[] { 1, 2, 3, 4 })
        {
            var celdas = Plan(new[] { "Frontal", "Lateral", "Trasera", "Superior" }.Take(n).ToArray());
            if (!celdas.Any(c => c.IsIso))
                throw new Exception($"Con {n} ortogonal(es) la isométrica debe seguir estando.");
            if (celdas.Count(c => !c.IsIso) != n)
                throw new Exception($"Se pidieron {n} ortogonales y hay {celdas.Count(c => !c.IsIso)}.");
        }

        // ── Caso 3 — EL QUE IMPORTA: con 3, la de abajo ocupa TODO el ancho. Si conservara el ancho
        // de una columna quedarían tres cuartos de fila vacíos: el hueco que se está corrigiendo.
        var tres = Plan("Frontal", "Lateral", "Trasera");
        var abajo = tres.Single(c => c.Name == "Trasera");
        var arriba = tres.Where(c => c.Name is "Frontal" or "Lateral").ToList();
        if (abajo.CellW <= arriba.Max(c => c.CellW) * 1.5)
            throw new Exception($"Con 3 vistas la inferior debe ensancharse a toda la fila: {abajo.CellW:F1} vs {arriba.Max(c => c.CellW):F1}.");

        // ── Caso 4: con ≤2 NO hay fila inferior ⇒ altura COMPLETA y un solo centro Y. Es el caso que
        // más dolió al podar tarde (3→1 costó 8 puntos de Document por dejar la hoja medio vacía).
        var una = Plan("Frontal");
        var altura4 = cuatro.First(c => !c.IsIso).CellH;
        if (una.All(c => c.CellH <= altura4 * 1.5))
            throw new Exception($"Con 1 vista las celdas deben ganar alto: {una.Max(c => c.CellH):F1} vs {altura4:F1}.");
        if (una.Select(c => Math.Round(c.CenterY, 6)).Distinct().Count() != 1)
            throw new Exception("Con 1 vista todo va en UNA fila: un solo centro Y.");

        // ── Caso 5: sin isométrica (el conocimiento del delineante puede haberla quitado) no se
        // devuelve ninguna — el planner no puede reponer lo que otro decidió no poner.
        var sinIso = ViewLayoutPlanner.PlanStandardGridViews(
            Hoja, null, Outer, DimMargin, new[] { "Frontal", "Lateral" }, includeIso: false);
        if (sinIso.Any(c => c.IsIso))
            throw new Exception("Si el llamador dice que no hay iso, el planner no debe crearla.");
        if (sinIso.Count != 2)
            throw new Exception($"Sin iso deben quedar 2 celdas: {sinIso.Count}.");

        // ── Caso 6: ni solapes ni celdas fuera de la hoja, en todos los recuentos.
        foreach (var n in new[] { 1, 2, 3, 4 })
        {
            var celdas = Plan(new[] { "Frontal", "Lateral", "Trasera", "Superior" }.Take(n).ToArray());
            foreach (var c in celdas)
            {
                if (c.CellW <= 0 || c.CellH <= 0)
                    throw new Exception($"Celda '{c.Name}' con tamaño no positivo ({n} vistas).");
                if (c.CenterX - c.CellW / 2 < Hoja.MinX - 1e-6 || c.CenterX + c.CellW / 2 > Hoja.MaxX + 1e-6)
                    throw new Exception($"Celda '{c.Name}' se sale de la hoja ({n} vistas).");
            }
            for (var i = 0; i < celdas.Count; i++)
                for (var j = i + 1; j < celdas.Count; j++)
                {
                    var a = celdas[i]; var b = celdas[j];
                    var solapaX = Math.Abs(a.CenterX - b.CenterX) < (a.CellW + b.CellW) / 2 - 1e-6;
                    var solapaY = Math.Abs(a.CenterY - b.CenterY) < (a.CellH + b.CellH) / 2 - 1e-6;
                    if (solapaX && solapaY)
                        throw new Exception($"Celdas '{a.Name}' y '{b.Name}' se solapan con {n} vistas.");
                }
        }

        // ── Caso 7: entradas raras no revientan — un plano sin ninguna ortogonal no existe, así que
        // se conserva la principal; nombres desconocidos y duplicados no crean celdas.
        if (Plan().Count(c => !c.IsIso) != 1)
            throw new Exception("Sin ortogonales pedidas debe quedar al menos la principal.");
        if (Plan("Frontal", "Inventada", "Frontal").Count(c => !c.IsIso) != 1)
            throw new Exception("Nombres desconocidos y duplicados no deben crear celdas.");

        Console.WriteLine("Pruebas de la rejilla ESTÁNDAR para N vistas (montaje/conjunto, 97ª): OK");
    }
}
