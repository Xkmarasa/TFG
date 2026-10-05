using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Capa de utilidades COM de la Fase A (refactor 33ª tanda): el "cómo" atómico de una
/// <see cref="CustomTable"/>. De momento solo la MEDIDA blindada de su caja (absorbe la antigua
/// <c>SheetBoxes.TryFromTable</c>); la creación y colocación de la tabla de información sigue en
/// PartDrawingBuilder porque mezcla decisión (qué columnas, dónde) con mecánica COM — separarlas
/// en <c>TablePlan</c> (Core) + ejecutor es trabajo de la Fase C, no de esta capa.
/// </summary>
internal static class InventorTables
{
    /// <summary>Caja del rango de una tabla; null si no se puede leer (RangeBox recién creada que
    /// aún no refleja su geometría renderizada, tabla borrada…).</summary>
    public static LayoutBox? TryBox(CustomTable table)
    {
        try { return InventorSheet.Box(table.RangeBox); }
        catch { return null; }
    }

    // ── 92ª-ter (D7): lectura RICA de las tablas de una hoja ─────────────────────────────
    // El conocimiento de tablas exige tres cosas por tabla: QUÉ es (tipo), DÓNDE está (caja) y
    // CON QUÉ INFORMACIÓN está detallada (títulos de columna). Antes solo se leían las
    // CustomTables y solo su caja — las listas de piezas (BOM), revisiones y taladros, que son
    // las que llevan la información del delineante, quedaban invisibles.

    /// <summary>Todas las tablas de la hoja con tipo, caja, columnas y filas. Cada familia de
    /// tablas va en su try/catch: una plantilla sin tabla de revisiones no puede tumbar la
    /// lectura de la BOM.</summary>
    public static IReadOnlyList<TableInfo> ReadAll(Sheet sheet)
    {
        var tables = new List<TableInfo>();

        try
        {
            foreach (PartsList pl in sheet.PartsLists)
                if (TryBoxOf(() => InventorSheet.Box(pl.RangeBox)) is LayoutBox box)
                    tables.Add(new TableInfo(TableKind.PartsList, box,
                        Columns(() => pl.PartsListColumns.Count, i => pl.PartsListColumns[i].Title),
                        Count(() => pl.PartsListRows.Count), Text(() => pl.Title)));
        }
        catch { }

        try
        {
            foreach (RevisionTable rt in sheet.RevisionTables)
                if (TryBoxOf(() => InventorSheet.Box(rt.RangeBox)) is LayoutBox box)
                    tables.Add(new TableInfo(TableKind.Revision, box,
                        Columns(() => rt.RevisionTableColumns.Count, i => rt.RevisionTableColumns[i].Title),
                        Count(() => rt.RevisionTableRows.Count), Text(() => rt.Title)));
        }
        catch { }

        try
        {
            foreach (HoleTable ht in sheet.HoleTables)
                if (TryBoxOf(() => InventorSheet.Box(ht.RangeBox)) is LayoutBox box)
                    tables.Add(new TableInfo(TableKind.Hole, box,
                        Columns(() => ht.HoleTableColumns.Count, i => ht.HoleTableColumns[i].Title),
                        Count(() => ht.HoleTableRows.Count), Text(() => ht.Title)));
        }
        catch { }

        try
        {
            foreach (CustomTable ct in sheet.CustomTables)
                if (TryBox(ct) is LayoutBox box)
                    tables.Add(new TableInfo(TableKind.Custom, box,
                        Columns(() => ct.Columns.Count, i => ct.Columns[i].Title),
                        Count(() => ct.Rows.Count), Text(() => ct.Title)));
        }
        catch { }

        return tables;
    }

    private static LayoutBox? TryBoxOf(Func<LayoutBox> read)
    {
        try { return read(); }
        catch { return null; }
    }

    /// <summary>Títulos de columna (índice COM base 1). Una columna ilegible se omite: la tabla
    /// sigue aportando las demás.</summary>
    private static IReadOnlyList<string> Columns(Func<int> count, Func<int, string> title)
    {
        var titles = new List<string>();
        int n;
        try { n = count(); }
        catch { return titles; }
        for (var i = 1; i <= n; i++)
        {
            try
            {
                var t = title(i);
                if (!string.IsNullOrWhiteSpace(t)) titles.Add(t.Trim());
            }
            catch { }
        }
        return titles;
    }

    private static int Count(Func<int> read)
    {
        try { return read(); }
        catch { return 0; }
    }

    private static string? Text(Func<string> read)
    {
        try { var t = read(); return string.IsNullOrWhiteSpace(t) ? null : t.Trim(); }
        catch { return null; }
    }
}
