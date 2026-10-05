using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>Resultado del análisis de organización de las lineales de una hoja: cadenas
/// (encadenadas por anclaje compartido) y grupos baseline (≥3 salen del MISMO punto físico).
/// Los índices apuntan a <c>SheetSnapshot.Dimensions</c>.</summary>
public sealed record SnapshotChainAnalysis(
    IReadOnlyList<IReadOnlyList<int>> Chains,
    IReadOnlyList<IReadOnlyList<int>> BaselineGroups);

/// <summary>
/// Detección de CADENAS y grupos BASELINE sobre un <see cref="SheetSnapshot"/> (siguientes.txt,
/// ADN del delineante: «número de cadenas / orden de acotación»). Complementa —no duplica— a
/// <c>DimensionChainDetector</c> (Layout): aquel opera DENTRO del optimizador sobre las
/// <c>LinearShape</c> de la vuelta en curso; este mide un plano YA DIBUJADO (generado o
/// referencia del delineante) desde su snapshot, que no conserva la línea de cota — el criterio
/// es anclaje compartido + paralelismo + MISMA FILA (aproximada por la posición del TEXTO, que
/// vive sobre la línea de cota: sin fila, la envolvente que comparte anclajes con los extremos
/// se fusionaría con la propia cadena). Idéntico en ambos lados de la comparación (que es lo que
/// el ADN exige). Puro y determinista.
/// </summary>
public static class SnapshotDimensionChains
{
    /// <summary>Dos anclajes son el mismo punto físico si distan menos de esto (cm de hoja) —
    /// mismo valor que <c>DimensionChainDetector.AnchorToleranceCm</c>.</summary>
    public const double AnchorToleranceCm = 0.2;

    /// <summary>Paralelismo entre direcciones de medida: |seno| máximo.</summary>
    public const double ParallelTolerance = 0.05;

    /// <summary>Dos cotas comparten "fila" si la separación PERPENDICULAR entre sus textos es
    /// menor — mismo valor que <c>DimensionChainDetector.RowToleranceCm</c>.</summary>
    public const double RowToleranceCm = 0.8;

    /// <summary>Mínimo de cotas saliendo del mismo punto para contar como grupo baseline.</summary>
    public const int MinBaselineGroupSize = 3;

    public static SnapshotChainAnalysis Analyze(SheetSnapshot snapshot)
    {
        var dims = snapshot.Dimensions;

        // Solo lineales con sus dos anclajes: la dirección de medida se aproxima por el vector
        // entre anclajes (el snapshot no conserva la línea de cota).
        var linear = new List<Entry>();
        for (var i = 0; i < dims.Count; i++)
        {
            var d = dims[i];
            if (d.Kind != DimensionKind.Linear || d.Anchors.Count < 2) continue;
            var a1 = d.Anchors[0];
            var a2 = d.Anchors[1];
            var dx = a2.X - a1.X;
            var dy = a2.Y - a1.Y;
            var len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-9) continue;
            linear.Add(new Entry(i, a1, a2, dx / len, dy / len, d.TextOrigin));
        }

        // ── Cadenas: union-find de pares paralelos, en fila, que comparten UN anclaje ──────
        var parent = Enumerable.Range(0, linear.Count).ToArray();
        int Find(int x)
        {
            while (parent[x] != x) x = parent[x] = parent[parent[x]];
            return x;
        }

        for (var i = 0; i < linear.Count; i++)
            for (var j = i + 1; j < linear.Count; j++)
                if (AreParallel(linear[i], linear[j]) && SameRow(linear[i], linear[j]) &&
                    SharesAnchor(linear[i], linear[j]))
                    parent[Find(i)] = Find(j);

        var chains = Enumerable.Range(0, linear.Count)
            .GroupBy(Find)
            .Where(g => g.Count() >= 2)
            .Select(g => (IReadOnlyList<int>)g.Select(k => linear[k].Index).OrderBy(x => x).ToList())
            .OrderBy(c => c[0])
            .ToList();

        // ── Grupos baseline: ≥3 paralelas cuyo anclaje coincide en el MISMO punto ──
        var groups = new List<IReadOnlyList<int>>();
        var used = new HashSet<int>();
        for (var i = 0; i < linear.Count; i++)
        {
            if (used.Contains(i)) continue;
            foreach (var anchor in new[] { linear[i].A1, linear[i].A2 })
            {
                var members = new List<int> { i };
                for (var j = 0; j < linear.Count; j++)
                {
                    if (j == i || used.Contains(j) || !AreParallel(linear[i], linear[j])) continue;
                    if (Close(anchor, linear[j].A1) || Close(anchor, linear[j].A2))
                        members.Add(j);
                }
                if (members.Count >= MinBaselineGroupSize)
                {
                    foreach (var m in members) used.Add(m);
                    groups.Add(members.Select(k => linear[k].Index).OrderBy(x => x).ToList());
                    break;
                }
            }
        }

        return new SnapshotChainAnalysis(chains, groups);
    }

    private sealed record Entry(int Index, Point2D A1, Point2D A2, double DirX, double DirY, Point2D Text);

    private static bool AreParallel(Entry a, Entry b) =>
        Math.Abs(a.DirX * b.DirY - a.DirY * b.DirX) <= ParallelTolerance;

    /// <summary>Misma fila: separación perpendicular entre los TEXTOS (que viven sobre la línea
    /// de cota) proyectada contra la dirección de medida.</summary>
    private static bool SameRow(Entry a, Entry b) =>
        Math.Abs((b.Text.X - a.Text.X) * -a.DirY + (b.Text.Y - a.Text.Y) * a.DirX) <= RowToleranceCm;

    private static bool SharesAnchor(Entry a, Entry b) =>
        Close(a.A1, b.A1) || Close(a.A1, b.A2) || Close(a.A2, b.A1) || Close(a.A2, b.A2);

    private static bool Close(Point2D a, Point2D b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return dx * dx + dy * dy <= AnchorToleranceCm * AnchorToleranceCm;
    }
}
