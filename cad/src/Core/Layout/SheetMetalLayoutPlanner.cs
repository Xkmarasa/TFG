namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Celda de vista planificada: centro y semiejes en cm de hoja (el formato que consume
/// AdjustScalesToFit del ejecutor).</summary>
public readonly record struct LayoutCell(double CenterX, double CenterY, double HalfW, double HalfH);

/// <summary>Layout de chapa PLANA: la cara acotada a espacio completo + isométrica de esquina.</summary>
public sealed record SheetMetalFlatLayout(LayoutCell Face, LayoutCell Iso);

/// <summary>Layout de chapa PLEGADA: desarrollo (o gemelos si la hoja está saturada) + isométrica.</summary>
public sealed record SheetMetalBentLayout(LayoutCell? Main, LayoutCell? TwinA, LayoutCell? TwinB, LayoutCell Iso);

/// <summary>Layout de chapa COMPLEJA: desarrollo + isométrica (arriba dcha) + frontal plegada.</summary>
public sealed record SheetMetalComplexLayout(LayoutCell Main, LayoutCell Iso, LayoutCell Folded);

/// <summary>
/// Geometría de CELDAS de los planos de chapa — el "qué" decidido sin COM (Fase C.3 del
/// PLAN_REFACTOR, 34ª tanda), extraído de SheetMetalDrawingBuilder.BuildViews con la MISMA
/// aritmética (verificada por tests). El ejecutor conserva la creación COM (AddBaseView, flat
/// pattern, nombres, estilos) y AdjustScalesToFit. Las fracciones llegan como parámetros desde
/// DrawingLayoutHelpers para que la BASE DE ESCALA y la construcción usen los mismos números
/// (anti-divergencia). <paramref name="usable"/> es el rectángulo útil YA encogido por márgenes.
/// </summary>
public static class SheetMetalLayoutPlanner
{
    /// <summary>Chapa PLANA (petición 2026-07-09/10): la cara acotada conserva el ancho completo
    /// hasta la esquina de la isométrica y levanta su BASE por encima del techo de la banda de
    /// información; la isométrica es una esquina arriba a la derecha proporcional a la hoja.</summary>
    public static SheetMetalFlatLayout PlanFlat(
        LayoutBox usable, double? tableTopY, double isoWidthFraction, double isoHeightFraction, double gapCm)
    {
        var (left, right, bottom, top) = (usable.MinX, usable.MaxX, usable.MinY, usable.MaxY);
        var usableW = right - left;
        var usableH = top - bottom;

        var isoW = usableW * isoWidthFraction;
        var isoH = usableH * isoHeightFraction;

        var faceCellW  = Math.Max(2.0, usableW - isoW - gapCm);
        var faceBottom = bottom;
        if (tableTopY is double faceTableTop)
            faceBottom = Math.Min(top - 2.0, Math.Max(bottom, faceTableTop + gapCm));
        var faceCellH = Math.Max(2.0, top - faceBottom);

        return new SheetMetalFlatLayout(
            Face: new LayoutCell(left + faceCellW / 2.0, (faceBottom + top) / 2.0, faceCellW / 2.0, faceCellH / 2.0),
            Iso:  new LayoutCell(right - isoW / 2.0, top - isoH / 2.0, isoW / 2.0, isoH / 2.0));
    }

    /// <summary>Chapa PLEGADA: desarrollo a ancho fraccional con la base por encima de la banda
    /// + isométrica en la columna derecha. Con <paramref name="twinView"/> (hoja saturada, 30ª
    /// tanda) el desarrollo se parte en dos gemelos lado a lado.</summary>
    public static SheetMetalBentLayout PlanBent(
        LayoutBox usable, double? tableTopY, double mainWidthFraction, double gapCm, bool twinView)
    {
        var (left, right, bottom, top) = (usable.MinX, usable.MaxX, usable.MinY, usable.MaxY);
        var usableW = right - left;
        var usableH = top - bottom;

        var flatCellW = usableW * mainWidthFraction;
        var mainBottom = bottom;
        if (tableTopY is double bentTableTop)
            mainBottom = Math.Min(top - 2.0, Math.Max(bottom, bentTableTop + gapCm));
        var mainCellH = Math.Max(2.0, top - mainBottom);

        var isoW = Math.Max(1.0, usableW - flatCellW - gapCm);
        var iso = new LayoutCell(right - isoW / 2.0, top - usableH * 0.25, isoW / 2.0, usableH * 0.25);

        if (twinView)
        {
            var halfW = Math.Max(2.0, (flatCellW - gapCm) / 2.0);
            return new SheetMetalBentLayout(
                Main: null,
                TwinA: new LayoutCell(left + halfW / 2.0, (mainBottom + top) / 2.0, halfW / 2.0, mainCellH / 2.0),
                TwinB: new LayoutCell(left + halfW + gapCm + halfW / 2.0, (mainBottom + top) / 2.0, halfW / 2.0, mainCellH / 2.0),
                Iso: iso);
        }

        return new SheetMetalBentLayout(
            Main: new LayoutCell(left + flatCellW / 2.0, (mainBottom + top) / 2.0, flatCellW / 2.0, mainCellH / 2.0),
            TwinA: null, TwinB: null, Iso: iso);
    }

    /// <summary>Chapa COMPLEJA (embuticiones/nervios): desarrollo grande a la izquierda con la
    /// base por encima de la banda; columna derecha completa con isométrica arriba y frontal
    /// plegada debajo, repartiéndose el tramo.</summary>
    public static SheetMetalComplexLayout PlanComplex(
        LayoutBox usable, double? tableTopY, double mainWidthFractionComplex, double gapCm)
    {
        var (left, right, bottom, top) = (usable.MinX, usable.MaxX, usable.MinY, usable.MaxY);
        var usableW = right - left;

        var flatCellW = usableW * mainWidthFractionComplex;
        var mainBottom = bottom;
        if (tableTopY is double complexTableTop)
            mainBottom = Math.Min(top - 2.0, Math.Max(bottom, complexTableTop + gapCm));

        var rightBottom = bottom;
        var rightSpan = Math.Max(2.0, top - rightBottom);
        var sideW = Math.Max(1.0, usableW - flatCellW - gapCm);

        return new SheetMetalComplexLayout(
            Main:   new LayoutCell(left + flatCellW / 2.0, (mainBottom + top) / 2.0, flatCellW / 2.0, (top - mainBottom) / 2.0),
            Iso:    new LayoutCell(right - sideW / 2.0, top - rightSpan * 0.25, sideW / 2.0, rightSpan * 0.25),
            Folded: new LayoutCell(right - sideW / 2.0, rightBottom + rightSpan * 0.25, sideW / 2.0, rightSpan * 0.25));
    }
}
