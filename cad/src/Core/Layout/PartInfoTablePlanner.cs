using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Plan de la BANDA de información de pieza — el "qué" decidido sin COM (Fase C.2 del
/// PLAN_REFACTOR, 34ª tanda): columnas (una por dato, los vacíos omitidos), anchos ya escalados
/// para caber en la franja disponible y valores ya truncados a UNA línea de su columna final.
/// El ejecutor (PartDrawingBuilder + CustomTables) solo crea y coloca.
/// </summary>
public sealed record PartInfoTablePlan(
    string Title,
    IReadOnlyList<string> Headers,
    IReadOnlyList<string> Values,
    IReadOnlyList<double> WidthsCm,
    double TotalWidthCm,
    double ColumnScale)
{
    public int Columns => Headers.Count;
}

/// <summary>
/// Decisión PURA de la banda de información (petición 2026-07-10: "más columnas y menos filas",
/// banda horizontal pegada al borde inferior): qué columnas lleva, con qué anchos y qué valores
/// truncados. Extraída de PartDrawingBuilder.RecreatePartInfoTable en la Fase C.2 para que la
/// política de la banda (anchos por dato, encogido máximo, métrica de truncado) sea testeable en
/// Core.Tests sin Inventor. Misma aritmética que la implementación anterior.
/// </summary>
public static class PartInfoTablePlanner
{
    // Tamaños de texto PROPIOS de la banda (cm). Sin ellos, la tabla hereda el estilo de texto
    // activo del documento — que crece al escalar la hoja (A1/A0: 7/10 mm) — y en la corrida
    // _103132 crecía hasta 22 cm de alto, comiéndose el plano.
    public const double TitleTextCm  = 0.40;
    public const double HeaderTextCm = 0.30;
    public const double DataTextCm   = 0.30;

    // Ancho medio por carácter del texto de datos (cm) y padding lateral de celda: un valor más
    // largo que su columna partiría la celda en varias líneas y engordaría la banda — se trunca
    // a lo que cabe en UNA línea del ancho final de su columna. Medidos CONSERVADORES tras la
    // corrida _101116: con 0,24/0,4 los valores largos ("469,0 × 6,0 × 1059,7", el nº de pieza)
    // seguían partiéndose en 2-3 líneas y la banda triplicaba su altura.
    public const double CharWidthCm   = 0.30;
    public const double CellPaddingCm = 0.6;

    // Encogido máximo de las columnas para caber ENTERAS a la izquierda del cajetín en la
    // franja inferior; por debajo la banda dejaría de ser legible y es mejor subirla encima
    // del cajetín (lo decide la lógica de colocación del ejecutor).
    public const double MinColumnScale = 0.6;

    public const string Title = "INFORMACIÓN DE PIEZA";

    /// <summary>
    /// Decide la banda para una pieza: una COLUMNA por dato con cabecera corta y ancho propio
    /// (dimensionado para que el valor típico quepa en UNA línea — nº de pieza y medidas L×W×H
    /// son los más largos, ~20 caracteres); los datos vacíos se omiten. Si la banda no cabe en
    /// <paramref name="besideWidthCm"/> (a la izquierda del cajetín), las columnas se encogen
    /// hasta <see cref="MinColumnScale"/>; si el encogido legible no basta, mantiene el ancho
    /// deseado (el ejecutor la subirá por encima del cajetín) sin salir nunca de
    /// <paramref name="fullWidthCm"/>. Null si la pieza no aporta ningún dato.
    /// </summary>
    /// <summary>Columnas PRESCINDIBLES cuando la banda no cabe junto al cajetín ni al encogido
    /// mínimo legible (petición 2026-07-14: "la tabla pegada al borde inferior" — la POSICIÓN
    /// manda sobre la completitud): se sueltan en este orden hasta que quepa abajo. Las de
    /// fabricación (Pieza, Medidas, Espesor, Cant., Material) no se sueltan nunca.</summary>
    public static readonly string[] DroppableHeaders = { "Ref.", "Masa (kg)", "Descripción" };

    public static PartInfoTablePlan? Plan(InventorComponentInfo part, double besideWidthCm, double fullWidthCm)
    {
        var fields = new List<(string Header, string Value, double Width)>();
        void AddField(string header, string value, double width)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            fields.Add((header, value, width));
        }

        AddField("Pieza", System.IO.Path.GetFileNameWithoutExtension(part.FileName), 7.0);
        AddField("Ref.", part.ReferenceNumber > 0 ? part.ReferenceNumber.ToString() : "", 2.0);
        AddField("Descripción", part.Description, 5.6);
        AddField("Material", part.Material, 4.0);
        AddField("Medidas (mm)", $"{part.LengthMm:F1} × {part.WidthMm:F1} × {part.HeightMm:F1}", 7.0);
        AddField("Espesor", part.ThicknessMm > 0 ? $"{part.ThicknessMm:F1} mm" : "", 2.8);
        AddField("Cant.", part.Quantity > 0 ? part.Quantity.ToString() : "", 2.2);
        AddField("Masa (kg)", part.MassKg > 0 ? part.MassKg.ToString("F2") : "", 3.4);

        if (fields.Count == 0) return null;

        // La banda debe quedar SIEMPRE en el pie de página: si ni al encogido mínimo legible
        // cabe a la izquierda del cajetín, se sueltan columnas prescindibles antes de aceptar
        // que el ejecutor la suba encima del cajetín (último recurso, solo si ni el núcleo de
        // fabricación cabe).
        foreach (var droppable in DroppableHeaders)
        {
            if (fields.Sum(f => f.Width) * MinColumnScale <= besideWidthCm) break;
            fields.RemoveAll(f => f.Header == droppable);
        }

        if (fields.Count == 0) return null;

        var desiredWidth = fields.Sum(f => f.Width);
        var columnScale = 1.0;
        if (desiredWidth > besideWidthCm && besideWidthCm / desiredWidth >= MinColumnScale)
            columnScale = besideWidthCm / desiredWidth;
        else if (desiredWidth > fullWidthCm)
            columnScale = fullWidthCm / desiredWidth;

        var widths = fields.Select(f => f.Width * columnScale).ToList();

        return new PartInfoTablePlan(
            Title,
            fields.Select(f => f.Header).ToList(),
            fields.Select((f, i) => FitToColumn(f.Value, widths[i])).ToList(),
            widths,
            widths.Sum(),
            columnScale);
    }

    /// <summary>Trunca un valor a lo que cabe en UNA línea de su columna — un valor partido en
    /// varias líneas engordaría la banda hacia arriba y robaría espacio a las vistas.</summary>
    public static string FitToColumn(string value, double columnWidthCm)
    {
        var maxChars = Math.Max(3, (int)((columnWidthCm - CellPaddingCm) / CharWidthCm));
        return value.Length <= maxChars ? value : value[..(maxChars - 1)] + "…";
    }
}
