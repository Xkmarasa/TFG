namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Detección de CADENAS de cotas lineales (27ª tanda, propuesta nº3): varias lineales de la
/// misma fila encadenadas por anclaje (el fin de una es el inicio de la siguiente) forman una
/// cadena y deben tratarse como bloque — reciben prioridad funcional
/// (<see cref="DimensionPriorityAnalyzer"/>) para que el optimizador ajuste las auxiliares a su
/// alrededor en vez de romper la continuidad visual de la cadena. Puro (sin COM): opera sobre
/// las <see cref="LinearShape"/> REALES que ya comparten optimizador y QA (anti-divergencia).
/// </summary>
public static class DimensionChainDetector
{
    /// <summary>Dos anclajes son EL MISMO punto físico si distan menos de esto (cm de hoja).</summary>
    public const double AnchorToleranceCm = 0.2;

    /// <summary>Dos líneas de cota comparten "fila" si su separación perpendicular es menor.</summary>
    public const double RowToleranceCm = 0.8;

    /// <summary>Paralelismo: |seno| máximo del ángulo entre direcciones (unitarias).</summary>
    public const double ParallelTolerance = 0.05;

    /// <summary>
    /// <paramref name="shapes"/> va alineado con la lista de cotas del plano (null en las no
    /// lineales o sin geometría resoluble). Devuelve grupos de índices (≥2 miembros) que forman
    /// cadena: paralelas, en la misma fila y encadenadas por anclaje compartido. Union-find:
    /// (a,b) y (b,c) encadenadas colapsan en {a,b,c}.
    /// </summary>
    public static List<List<int>> DetectChains(IReadOnlyList<LinearShape?> shapes)
    {
        var n = shapes.Count;
        var parent = new int[n];
        for (var i = 0; i < n; i++) parent[i] = i;

        int Find(int x)
        {
            while (parent[x] != x) x = parent[x] = parent[parent[x]];
            return x;
        }

        for (var i = 0; i < n; i++)
        {
            if (shapes[i] is not LinearShape a) continue;
            for (var j = i + 1; j < n; j++)
            {
                if (shapes[j] is not LinearShape b) continue;
                if (AreChained(a, b))
                    parent[Find(i)] = Find(j);
            }
        }

        return Enumerable.Range(0, n)
            .Where(i => shapes[i] != null)
            .GroupBy(Find)
            .Where(g => g.Count() >= 2)
            .Select(g => g.ToList())
            .ToList();
    }

    private static bool AreChained(LinearShape a, LinearShape b)
    {
        // Paralelas (las direcciones de LinearShape son unitarias).
        var sin = Math.Abs(a.DirX * b.DirY - a.DirY * b.DirX);
        if (sin > ParallelTolerance) return false;

        // Misma fila: separación perpendicular entre las líneas de cota reales.
        var perp = Math.Abs((b.LineX - a.LineX) * -a.DirY + (b.LineY - a.LineY) * a.DirX);
        if (perp > RowToleranceCm) return false;

        return SharesAnchor(a, b);
    }

    private static bool SharesAnchor(LinearShape a, LinearShape b) =>
        Close(a.Anchor1X, a.Anchor1Y, b.Anchor1X, b.Anchor1Y) ||
        Close(a.Anchor1X, a.Anchor1Y, b.Anchor2X, b.Anchor2Y) ||
        Close(a.Anchor2X, a.Anchor2Y, b.Anchor1X, b.Anchor1Y) ||
        Close(a.Anchor2X, a.Anchor2Y, b.Anchor2X, b.Anchor2Y);

    private static bool Close(double ax, double ay, double bx, double by)
    {
        var dx = ax - bx;
        var dy = ay - by;
        return dx * dx + dy * dy <= AnchorToleranceCm * AnchorToleranceCm;
    }
}
