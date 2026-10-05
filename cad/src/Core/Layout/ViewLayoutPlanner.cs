namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Orientación de vista del DOMINIO (sin COM) — el ejecutor la mapea al enum de
/// Inventor al crear la vista.</summary>
public enum PlannedViewOrientation { Front, Top, Right, Back, IsoTopRight }

/// <summary>Estilo de representación del dominio (sin COM).</summary>
public enum PlannedViewStyle { HiddenLineRemoved, Shaded }

/// <summary>Una vista planificada del layout de fabricación: identidad (nombre, orientación,
/// estilo, si es la isométrica) + su celda real (centro y tamaño) en cm de hoja.</summary>
public sealed record PlannedViewCell(
    string Name, PlannedViewOrientation Orientation, PlannedViewStyle Style, bool IsIso,
    double CenterX, double CenterY, double CellW, double CellH);

/// <summary>
/// Layout del plano de FABRICACIÓN de pieza — el "qué" decidido sin COM (Fase C.3 del
/// PLAN_REFACTOR, 34ª tanda): la isométrica tiene celda RESERVADA arriba a la derecha y las 4
/// ortogonales se reparten el espacio restante en L — Frontal/Lateral en la fila superior
/// izquierda, Superior/Trasera en la fila inferior a todo el ancho. Si hay banda de información
/// (pegada al borde inferior), la rejilla ENTERA levanta su base por encima de su techo.
/// Extraído de DrawingLayoutHelpers.ComputePartGridCells con la MISMA aritmética (verificada por
/// tests): la base de escala y la construcción de vistas consumen este único planner
/// (anti-divergencia).
/// </summary>
public static class ViewLayoutPlanner
{
    /// <summary>Fracción del ancho útil reservada a la celda de la isométrica.</summary>
    public const double PartIsoWidthFraction = 0.30;

    /// <summary>Las cuatro ortogonales de la rejilla completa, en su orden de siempre.</summary>
    public static readonly IReadOnlyList<string> StandardOrthoNames =
        new[] { "Frontal", "Lateral", "Superior", "Trasera" };

    /// <summary>
    /// E9-REJILLA (96ª) — rejilla para **N** ortogonales en vez de las 4 fijas.
    ///
    /// **Por qué existe**: la A/B de E9 (94ª) demostró que recortar vistas SUBE el score y hunde el
    /// eje **Layout** del Behaviour (88 → 76 medido). La causa estaba declarada desde el principio y
    /// se confirmó: al quitar una vista, **las celdas conservaban la posición de la rejilla COMPLETA**
    /// y quedaban HUECOS en la hoja. Un plano con agujeros no se parece al del delineante por muy
    /// despejado que esté.
    ///
    /// Esta sobrecarga reparte el espacio entre las ortogonales que se pidan:
    /// · **4** → dos filas de dos (la rejilla de siempre, **idéntica al cm**)
    /// · **3** → dos arriba + una abajo **a todo el ancho**
    /// · **≤2** → una sola fila a **altura completa** (sin fila inferior vacía)
    ///
    /// La isométrica conserva SIEMPRE su celda reservada arriba a la derecha: no se toca, es petición
    /// explícita del usuario desde la 90ª.
    ///
    /// ⚠️ **Inerte mientras nadie pida menos de 4**: la sobrecarga de 5 argumentos delega aquí con
    /// las cuatro estándar y produce **exactamente** la misma lista que antes. Quien decide CUÁNTAS
    /// vistas se piden es otro (receta, política, regla de vistas mudas), no este planner.
    /// </summary>
    public static List<PlannedViewCell> PlanPartGrid(
        LayoutBox border, double? tableTopY,
        double outerMarginCm, double dimensionMarginCm, double gapCm,
        IReadOnlyList<string> orthoNames)
    {
        var pedidas = (orthoNames ?? StandardOrthoNames)
            .Where(n => StandardOrthoNames.Contains(n, StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => StandardOrthoNames.ToList().FindIndex(s => string.Equals(s, n, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        // Un plano sin ninguna ortogonal no existe: se conserva al menos la principal.
        if (pedidas.Count == 0) pedidas.Add(StandardOrthoNames[0]);

        // Con las cuatro, la rejilla histórica se devuelve TAL CUAL — anti-divergencia: la base de
        // escala y la construcción de vistas comparten esta aritmética y no puede moverse un cm.
        if (pedidas.Count == 4)
            return PlanPartGrid(border, tableTopY, outerMarginCm, dimensionMarginCm, gapCm);

        var left   = border.MinX + outerMarginCm;
        var bottom = border.MinY + outerMarginCm;
        var right  = border.MaxX - outerMarginCm;
        var top    = border.MaxY - outerMarginCm;

        var firstColumnLeft = left + dimensionMarginCm;
        var usableRight     = right - dimensionMarginCm;
        var usableWidth     = usableRight - firstColumnLeft;

        var drawableTop    = top    - dimensionMarginCm;
        var drawableBottom = bottom + dimensionMarginCm;
        if (tableTopY is double tableTop2 && tableTop2 > drawableBottom)
            drawableBottom = Math.Min(top - 4.0, tableTop2 + gapCm);
        var totalHeight = drawableTop - drawableBottom;

        var isoW       = usableWidth * PartIsoWidthFraction;
        var isoCenterX = usableRight - isoW / 2.0;

        var celdas = new List<PlannedViewCell>();

        // ── ≤2 ortogonales: UNA fila a altura COMPLETA. Sin fila inferior no hay hueco que dejar,
        // y las vistas ganan alto — que es lo que permite subir de escala en vez de malgastar hoja.
        if (pedidas.Count <= 2)
        {
            var filaW = usableWidth - isoW - dimensionMarginCm;
            var celdaW = Math.Max(1.0, (filaW - (pedidas.Count - 1) * dimensionMarginCm) / pedidas.Count);
            var centroY = drawableBottom + totalHeight / 2.0;
            for (var i = 0; i < pedidas.Count; i++)
                celdas.Add(Celda(pedidas[i],
                    firstColumnLeft + i * (celdaW + dimensionMarginCm) + celdaW / 2.0,
                    centroY, celdaW, totalHeight));
            celdas.Add(new PlannedViewCell("Isometrica", PlannedViewOrientation.IsoTopRight,
                PlannedViewStyle.Shaded, IsIso: true, isoCenterX, centroY, isoW, totalHeight));
            return celdas;
        }

        // ── 3 ortogonales: dos arriba (a la izquierda de la iso) + una abajo a TODO EL ANCHO.
        var cellHeight  = (totalHeight - dimensionMarginCm) / 2.0;
        var row1CenterY = drawableBottom + cellHeight / 2.0;
        var row0CenterY = row1CenterY + cellHeight + dimensionMarginCm;

        var topWidth = usableWidth - isoW - dimensionMarginCm;
        var topCellW = Math.Max(1.0, (topWidth - dimensionMarginCm) / 2.0);
        celdas.Add(Celda(pedidas[0], firstColumnLeft + topCellW / 2.0, row0CenterY, topCellW, cellHeight));
        celdas.Add(Celda(pedidas[1], firstColumnLeft + topCellW + dimensionMarginCm + topCellW / 2.0,
                         row0CenterY, topCellW, cellHeight));
        celdas.Add(new PlannedViewCell("Isometrica", PlannedViewOrientation.IsoTopRight,
            PlannedViewStyle.Shaded, IsIso: true, isoCenterX, row0CenterY, isoW, cellHeight));

        // La tercera OCUPA la fila entera: es justo el hueco que E9 dejaba abierto.
        var anchoAbajo = usableRight - firstColumnLeft;
        celdas.Add(Celda(pedidas[2], firstColumnLeft + anchoAbajo / 2.0, row1CenterY, anchoAbajo, cellHeight));
        return celdas;
    }

    private static PlannedViewCell Celda(string nombre, double cx, double cy, double w, double h) =>
        new(nombre, OrientacionDe(nombre), PlannedViewStyle.HiddenLineRemoved, IsIso: false, cx, cy, w, h);

    private static PlannedViewOrientation OrientacionDe(string nombre) => nombre.ToLowerInvariant() switch
    {
        "frontal"  => PlannedViewOrientation.Front,
        "lateral"  => PlannedViewOrientation.Right,
        "superior" => PlannedViewOrientation.Top,
        "trasera"  => PlannedViewOrientation.Back,
        _          => PlannedViewOrientation.Front,
    };

    public static List<PlannedViewCell> PlanPartGrid(
        LayoutBox border, double? tableTopY,
        double outerMarginCm, double dimensionMarginCm, double gapCm)
    {
        var left   = border.MinX + outerMarginCm;
        var bottom = border.MinY + outerMarginCm;
        var right  = border.MaxX - outerMarginCm;
        var top    = border.MaxY - outerMarginCm;

        var firstColumnLeft = left + dimensionMarginCm;
        var usableRight     = right - dimensionMarginCm;
        var usableWidth     = usableRight - firstColumnLeft;

        var drawableTop    = top    - dimensionMarginCm;
        var drawableBottom = bottom + dimensionMarginCm;
        // La banda de información va pegada al borde inferior: la rejilla ENTERA levanta su
        // base por encima de su techo (la banda se coloca primero; las vistas usan el resto).
        if (tableTopY is double tableTop && tableTop > drawableBottom)
            drawableBottom = Math.Min(top - 4.0, tableTop + gapCm);
        var totalHeight = drawableTop - drawableBottom;
        var cellHeight  = (totalHeight - dimensionMarginCm) / 2.0;
        var row1CenterY = drawableBottom + cellHeight / 2.0;
        var row0CenterY = row1CenterY + cellHeight + dimensionMarginCm;

        // Celda de la isométrica: esquina superior derecha, siempre.
        var isoW       = usableWidth * PartIsoWidthFraction;
        var isoCenterX = usableRight - isoW / 2.0;

        // Fila superior restante (a la izquierda de la isométrica): Frontal y Lateral.
        var topWidth = usableWidth - isoW - dimensionMarginCm;
        var topCellW = Math.Max(1.0, (topWidth - dimensionMarginCm) / 2.0);
        double TopColX(int i) => firstColumnLeft + i * (topCellW + dimensionMarginCm) + topCellW / 2.0;

        // Fila inferior: Superior y Trasera a todo el ancho (la banda de información ya quedó
        // por debajo de drawableBottom).
        var bottomCellW = Math.Max(1.0, (usableRight - firstColumnLeft - dimensionMarginCm) / 2.0);
        double BottomColX(int i) => firstColumnLeft + i * (bottomCellW + dimensionMarginCm) + bottomCellW / 2.0;

        return new List<PlannedViewCell>
        {
            new("Frontal",    PlannedViewOrientation.Front,       PlannedViewStyle.HiddenLineRemoved, IsIso: false, TopColX(0),    row0CenterY, topCellW,    cellHeight),
            new("Lateral",    PlannedViewOrientation.Right,       PlannedViewStyle.HiddenLineRemoved, IsIso: false, TopColX(1),    row0CenterY, topCellW,    cellHeight),
            new("Isometrica", PlannedViewOrientation.IsoTopRight, PlannedViewStyle.Shaded,            IsIso: true,  isoCenterX,    row0CenterY, isoW,        cellHeight),
            new("Superior",   PlannedViewOrientation.Top,         PlannedViewStyle.HiddenLineRemoved, IsIso: false, BottomColX(0), row1CenterY, bottomCellW, cellHeight),
            new("Trasera",    PlannedViewOrientation.Back,        PlannedViewStyle.HiddenLineRemoved, IsIso: false, BottomColX(1), row1CenterY, bottomCellW, cellHeight),
        };
    }

    // ── Rejilla ESTÁNDAR (plan v3 punto 6): el layout de siempre de estructuras ──

    /// <summary>Geometría de la rejilla estándar: 4 columnas iguales en la fila superior
    /// (Frontal/Lateral/Trasera/Isométrica) + la planta (Superior) en la fila inferior,
    /// alineada con la primera columna. Extraída 1:1 de
    /// <c>DrawingLayoutHelpers.ComputeGridLayout</c> (última decisión de layout que vivía en la
    /// capa Inventor — con esto el subsistema queda en patrón planner/executor).</summary>
    public sealed record StandardGridPlan(
        double Col0CenterX, double Col1CenterX, double Col2CenterX, double Col3CenterX,
        double InferiorCenterX,
        double Row0CenterY, double Row1CenterY,
        double CellWidthRow0,
        double CellHeight);

    public static StandardGridPlan PlanStandardGrid(
        LayoutBox border, double? tableTopY, double outerMarginCm, double dimensionMarginCm)
    {
        var left   = border.MinX + outerMarginCm;
        var bottom = (tableTopY ?? border.MinY) + outerMarginCm;
        var right  = border.MaxX - outerMarginCm;
        var top    = border.MaxY - outerMarginCm;

        var firstColumnLeft = left + dimensionMarginCm;
        var usableRight     = right - dimensionMarginCm;
        var usableWidth     = usableRight - firstColumnLeft;

        const int cols     = 4;
        var cellWidthRow0  = (usableWidth - dimensionMarginCm * (cols - 1)) / cols;

        double ColCenterX(int i) =>
            firstColumnLeft + i * (cellWidthRow0 + dimensionMarginCm) + cellWidthRow0 / 2.0;

        var inferiorCenterX = firstColumnLeft + cellWidthRow0 / 2.0;

        var drawableTop    = top    - dimensionMarginCm;
        var drawableBottom = bottom + dimensionMarginCm;
        var totalHeight    = drawableTop - drawableBottom;
        var cellHeight     = (totalHeight - dimensionMarginCm) / 2.0;

        var row1CenterY = drawableBottom + cellHeight / 2.0;
        var row0CenterY = row1CenterY + cellHeight + dimensionMarginCm;

        return new StandardGridPlan(
            ColCenterX(0), ColCenterX(1), ColCenterX(2), ColCenterX(3),
            inferiorCenterX,
            row0CenterY, row1CenterY,
            cellWidthRow0, cellHeight);
    }

    /// <summary>Identidad de una vista planificada, sin celda (la celda la pone el plan de
    /// rejilla que corresponda).</summary>
    public sealed record PlannedViewSpec(
        string Name, PlannedViewOrientation Orientation, PlannedViewStyle Style, bool IsIso);

    /// <summary>Las 5 vistas de la rejilla estándar en el ORDEN de creación de siempre
    /// (Frontal, Lateral, Trasera, Isométrica, Superior) — el orden es parte del contrato:
    /// nombres y ajuste de escalas dependen de él. Fuente única para el ejecutor COM y para
    /// <see cref="PlanStandardGridViews"/>.</summary>
    public static readonly IReadOnlyList<PlannedViewSpec> StandardGridViewSpecs = new PlannedViewSpec[]
    {
        new("Frontal",    PlannedViewOrientation.Front,       PlannedViewStyle.HiddenLineRemoved, IsIso: false),
        new("Lateral",    PlannedViewOrientation.Right,       PlannedViewStyle.HiddenLineRemoved, IsIso: false),
        new("Trasera",    PlannedViewOrientation.Back,        PlannedViewStyle.HiddenLineRemoved, IsIso: false),
        new("Isometrica", PlannedViewOrientation.IsoTopRight, PlannedViewStyle.Shaded,            IsIso: true),
        new("Superior",   PlannedViewOrientation.Top,         PlannedViewStyle.HiddenLineRemoved, IsIso: false),
    };

    /// <summary>Las 5 vistas estándar con su celda (identidades de
    /// <see cref="StandardGridViewSpecs"/> sobre la geometría de
    /// <see cref="PlanStandardGrid"/>). Todas comparten el tamaño de celda de la fila superior,
    /// como hacía el ejecutor.</summary>
    public static List<PlannedViewCell> PlanStandardGridViews(
        LayoutBox border, double? tableTopY, double outerMarginCm, double dimensionMarginCm)
    {
        var g = PlanStandardGrid(border, tableTopY, outerMarginCm, dimensionMarginCm);
        var centers = new (double X, double Y)[]
        {
            (g.Col0CenterX, g.Row0CenterY),
            (g.Col1CenterX, g.Row0CenterY),
            (g.Col2CenterX, g.Row0CenterY),
            (g.Col3CenterX, g.Row0CenterY),
            (g.InferiorCenterX, g.Row1CenterY),
        };

        var cells = new List<PlannedViewCell>(StandardGridViewSpecs.Count);
        for (var i = 0; i < StandardGridViewSpecs.Count; i++)
        {
            var s = StandardGridViewSpecs[i];
            cells.Add(new PlannedViewCell(
                s.Name, s.Orientation, s.Style, s.IsIso,
                centers[i].X, centers[i].Y, g.CellWidthRow0, g.CellHeight));
        }
        return cells;
    }

    /// <summary>
    /// ⭐ **REJILLA ESTÁNDAR PARA N ORTOGONALES** (97ª, orden del usuario) — la hermana de
    /// <see cref="PlanPartGrid(LayoutBox, double?, double, double, double, IReadOnlyList{string})"/>
    /// para las rutas de **montaje y conjunto**, que es donde la poda de vistas mudas actúa de verdad
    /// y donde hasta hoy **no había forma de re-planificar**: se filtraban celdas de la rejilla de 5 y
    /// las supervivientes conservaban su posición ⇒ **hueco**.
    ///
    /// Qué costaba ese hueco, medido plano a plano en la 97ª (eje Document del Behaviour): con 4
    /// ortogonales podando 1 (quedan 3) **+2/+3**; quedando 2, **+5 y −5** en dos hojas gemelas;
    /// quedando **1**, **−8**. El daño no lo hace quitar la vista: lo hace **dejar el agujero**.
    ///
    /// Reparto, el MISMO que la rejilla de pieza (un solo modelo mental para las dos rutas):
    /// · **4** → la rejilla histórica, **idéntica al cm** (delega en la sobrecarga de 4 argumentos)
    /// · **3** → dos arriba + iso a la derecha · la tercera abajo **a todo el ancho**
    /// · **≤2** → **una sola fila a altura completa** (sin fila inferior vacía)
    ///
    /// <paramref name="includeIso"/> respeta al que manda arriba: el conocimiento del delineante
    /// (`EffectiveViews`) puede haber quitado la isométrica, y este planner no debe devolvérsela.
    /// </summary>
    public static List<PlannedViewCell> PlanStandardGridViews(
        LayoutBox border, double? tableTopY, double outerMarginCm, double dimensionMarginCm,
        IReadOnlyList<string> orthoNames, bool includeIso = true)
    {
        var orden = StandardGridViewSpecs.Where(s => !s.IsIso).Select(s => s.Name).ToList();
        var pedidas = (orthoNames ?? orden)
            .Where(n => orden.Contains(n, StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => orden.FindIndex(s => string.Equals(s, n, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        // Un plano sin ninguna ortogonal no existe: se conserva al menos la principal.
        if (pedidas.Count == 0) pedidas.Add(orden[0]);

        // Con las cuatro y con iso, la rejilla histórica se devuelve TAL CUAL — anti-divergencia: la
        // base de escala y la construcción de vistas comparten esta aritmética y no puede moverse un cm.
        if (pedidas.Count == orden.Count && includeIso)
            return PlanStandardGridViews(border, tableTopY, outerMarginCm, dimensionMarginCm);

        // La caja útil se reconstruye DESDE el plan estándar, no recalculando márgenes: así las dos
        // rejillas no pueden divergir aunque alguien cambie la aritmética de una.
        var g = PlanStandardGrid(border, tableTopY, outerMarginCm, dimensionMarginCm);
        var izquierda      = g.Col0CenterX - g.CellWidthRow0 / 2.0;
        var derecha        = g.Col3CenterX + g.CellWidthRow0 / 2.0;
        var anchoUtil      = derecha - izquierda;
        var arriba         = g.Row0CenterY + g.CellHeight / 2.0;
        var abajo          = g.Row1CenterY - g.CellHeight / 2.0;
        var altoTotal      = arriba - abajo;

        var celdas = new List<PlannedViewCell>();
        PlannedViewCell Iso(double cx, double cy, double w, double h) =>
            new("Isometrica", PlannedViewOrientation.IsoTopRight, PlannedViewStyle.Shaded, IsIso: true, cx, cy, w, h);

        // ── ≤2 ortogonales (o 3 sin iso): UNA fila a altura COMPLETA. Sin fila inferior no hay hueco
        // que dejar, y las vistas ganan alto — que es lo que permite subir de escala.
        var columnas = pedidas.Count + (includeIso ? 1 : 0);
        if (pedidas.Count <= 2 || !includeIso)
        {
            var celdaW  = Math.Max(1.0, (anchoUtil - (columnas - 1) * dimensionMarginCm) / columnas);
            var centroY = abajo + altoTotal / 2.0;
            for (var i = 0; i < pedidas.Count; i++)
                celdas.Add(Celda(pedidas[i],
                    izquierda + i * (celdaW + dimensionMarginCm) + celdaW / 2.0,
                    centroY, celdaW, altoTotal));
            if (includeIso)
                celdas.Add(Iso(izquierda + pedidas.Count * (celdaW + dimensionMarginCm) + celdaW / 2.0,
                    centroY, celdaW, altoTotal));
            return celdas;
        }

        // ── 3 ortogonales + iso: dos arriba junto a la iso + una abajo a TODO EL ANCHO.
        var celdaWArriba = Math.Max(1.0, (anchoUtil - 2 * dimensionMarginCm) / 3.0);
        celdas.Add(Celda(pedidas[0], izquierda + celdaWArriba / 2.0, g.Row0CenterY, celdaWArriba, g.CellHeight));
        celdas.Add(Celda(pedidas[1], izquierda + celdaWArriba + dimensionMarginCm + celdaWArriba / 2.0,
                         g.Row0CenterY, celdaWArriba, g.CellHeight));
        celdas.Add(Iso(izquierda + 2 * (celdaWArriba + dimensionMarginCm) + celdaWArriba / 2.0,
                       g.Row0CenterY, celdaWArriba, g.CellHeight));
        celdas.Add(Celda(pedidas[2], izquierda + anchoUtil / 2.0, g.Row1CenterY, anchoUtil, g.CellHeight));
        return celdas;
    }
}
