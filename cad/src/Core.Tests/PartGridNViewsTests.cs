using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la REJILLA PARA N VISTAS (E9-REJILLA, 96ª). Lo que se comprueba no es que «quepan»,
/// sino lo que hundió la A/B de E9: que **no queden HUECOS**. Al recortar vistas, las celdas deben
/// repartirse el espacio liberado; si conservan la posición de la rejilla completa, el eje Layout del
/// Behaviour se desploma (medido: 88 → 76).
/// </summary>
internal static class PartGridNViewsTests
{
    private static readonly LayoutBox Hoja = new(0, 84, 0, 59);   // A1 aprox, en cm
    private const double Outer = 1.0, DimMargin = 2.0, Gap = 1.0;

    private static List<PlannedViewCell> Plan(params string[] orthos) =>
        ViewLayoutPlanner.PlanPartGrid(Hoja, null, Outer, DimMargin, Gap, orthos);

    public static void Run()
    {
        // ── Caso 1 (el que protege de una regresión): con las CUATRO estándar, la rejilla nueva
        // debe ser IDÉNTICA a la histórica. La base de escala y la construcción de vistas comparten
        // esta aritmética: moverla un cm cambiaría todos los planos sin que nadie lo pidiera.
        var historica = ViewLayoutPlanner.PlanPartGrid(Hoja, null, Outer, DimMargin, Gap);
        var cuatro = Plan("Frontal", "Lateral", "Superior", "Trasera");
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

        // ── Caso 2: la ISOMÉTRICA nunca desaparece (petición explícita del usuario desde la 90ª).
        foreach (var n in new[] { 1, 2, 3, 4 })
        {
            var celdas = Plan(ViewLayoutPlanner.StandardOrthoNames.Take(n).ToArray());
            if (!celdas.Any(c => c.IsIso))
                throw new Exception($"Con {n} ortogonal(es) la isométrica debe seguir estando.");
            if (celdas.Count(c => !c.IsIso) != n)
                throw new Exception($"Se pidieron {n} ortogonales y hay {celdas.Count(c => !c.IsIso)}.");
        }

        // ── Caso 3 — EL QUE IMPORTA: con 3 ortogonales, la de abajo ocupa TODO el ancho. Si
        // conservara el ancho de media fila, quedaría medio plano vacío: el hueco que hundió E9.
        var tres = Plan("Frontal", "Lateral", "Superior");
        var abajo = tres.Single(c => c.Name == "Superior");
        var arriba = tres.Where(c => c.Name is "Frontal" or "Lateral").ToList();
        if (abajo.CellW <= arriba.Max(c => c.CellW) * 1.5)
            throw new Exception($"Con 3 vistas la inferior debe ensancharse a toda la fila: {abajo.CellW:F1} cm frente a {arriba.Max(c => c.CellW):F1}.");

        // ── Caso 4: con ≤2 ortogonales NO hay fila inferior ⇒ altura COMPLETA. Media hoja vacía
        // debajo sería exactamente el defecto que se está corrigiendo.
        var dos = Plan("Frontal", "Lateral");
        var altura4 = cuatro.First(c => !c.IsIso).CellH;
        if (dos.All(c => c.CellH <= altura4 * 1.5))
            throw new Exception($"Con 2 vistas las celdas deben ganar alto: {dos.Max(c => c.CellH):F1} vs {altura4:F1}.");
        var centrosY = dos.Select(c => Math.Round(c.CenterY, 6)).Distinct().Count();
        if (centrosY != 1)
            throw new Exception("Con 2 vistas todas van en UNA fila: un solo centro Y.");

        // ── Caso 5: las celdas no se solapan entre sí ni se salen del borde útil.
        foreach (var n in new[] { 1, 2, 3, 4 })
        {
            var celdas = Plan(ViewLayoutPlanner.StandardOrthoNames.Take(n).ToArray());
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

        // ── Caso 6: entradas raras no revientan — un plano sin ninguna ortogonal no existe, así que
        // se conserva la principal; y los nombres desconocidos se ignoran en vez de colarse.
        if (Plan().Count(c => !c.IsIso) != 1)
            throw new Exception("Sin ortogonales pedidas debe quedar al menos la principal.");
        if (Plan("Frontal", "Inventada", "Frontal").Count(c => !c.IsIso) != 1)
            throw new Exception("Nombres desconocidos y duplicados no deben crear celdas.");

        Console.WriteLine("Pruebas de la rejilla para N vistas (E9-REJILLA, 96ª): OK");
    }
}
