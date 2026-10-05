using Inventor;
using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Capa de utilidades COM de la Fase A (refactor 33ª tanda): el "cómo" atómico de la HOJA — la
/// conversión base de un <c>Box2d</c> de Inventor a la <see cref="LayoutBox"/> del dominio, la
/// lectura del borde y del cajetín, y el rectángulo ÚTIL de la hoja (borde menos el margen
/// exterior). No decide nada. El cálculo del rectángulo útil —
/// <c>(MinX+margen, MaxX−margen, MinY+margen, MaxY−margen)</c>— estaba repetido a mano en
/// recolocación de tablas, reajuste final, densidad de anotaciones, chequeos de QA y búsqueda de
/// huecos de detalle; centralizarlo evita que una de esas copias derive de las demás.
///
/// <see cref="Box(Box2d)"/> absorbe la antigua <c>SheetBoxes.FromRange</c>. El <c>sheet.Update()</c>
/// medido sigue en <see cref="SheetUpdateMeter"/> (ya es la escritura con nombre de intención).
/// </summary>
internal static class InventorSheet
{
    /// <summary>Caja de un <c>Box2d</c> de Inventor (rango de tabla, borde, cajetín, texto de
    /// cota…) — la conversión base a <see cref="LayoutBox"/> que usan el resto de utilidades.</summary>
    public static LayoutBox Box(Box2d range) =>
        new(range.MinPoint.X, range.MaxPoint.X, range.MinPoint.Y, range.MaxPoint.Y);

    /// <summary>Rango del borde de la hoja (Box2d COM), o null si la plantilla no lo expone. Uso
    /// de vida corta: se pasa de inmediato a la aritmética de salida de rayos y se descarta.</summary>
    public static Box2d? TryBorder(Sheet sheet)
    {
        try { return sheet.Border.RangeBox; } catch { return null; }
    }

    /// <summary>Rango del cajetín (Box2d COM), o null si la plantilla no tiene cajetín legible.</summary>
    public static Box2d? TryTitleBlock(Sheet sheet)
    {
        try { return sheet.TitleBlock.RangeBox; } catch { return null; }
    }

    /// <summary>
    /// D7b (92ª-nonies) — cuántos GLOBOS lleva la hoja. Es LA señal que separa un despiece
    /// (identifica piezas con globos) de un conjunto acotado (las posiciona con cotas): la
    /// re-extracción D7 demostró que la lista de piezas NO discrimina, porque está en el 93-100 %
    /// de TODOS los planos de la casa, también en los de fabricación de una sola pieza.
    /// <para><b>null = no se pudo leer</b>, que no es lo mismo que cero: un plano sin globos y un
    /// plano cuya colección de globos no responde tienen que distinguirse, o el clasificador de
    /// nivel se inventaría un «no hay» que nadie ha medido.</para>
    /// </summary>
    public static int? TryBalloonCount(Sheet sheet)
    {
        try { return sheet.Balloons.Count; } catch { return null; }
    }

    /// <summary>
    /// Rectángulo ÚTIL de la hoja: el borde encogido por <see cref="DrawingLayoutHelpers.OuterMarginCm"/>
    /// en los cuatro lados. Propaga la excepción si el borde no se puede leer — cada llamador ya
    /// envuelve su uso en el try/catch con el que decide su valor de reserva, así que el
    /// comportamiento es idéntico al cálculo en línea que sustituye.
    /// </summary>
    public static LayoutBox UsableRect(Sheet sheet)
    {
        var border = sheet.Border.RangeBox;
        return new LayoutBox(
            border.MinPoint.X + DrawingLayoutHelpers.OuterMarginCm,
            border.MaxPoint.X - DrawingLayoutHelpers.OuterMarginCm,
            border.MinPoint.Y + DrawingLayoutHelpers.OuterMarginCm,
            border.MaxPoint.Y - DrawingLayoutHelpers.OuterMarginCm);
    }
}
