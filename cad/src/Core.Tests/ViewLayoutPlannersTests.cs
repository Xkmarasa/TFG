using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

internal static class ViewLayoutPlannersTests
{
    // Márgenes reales del proyecto (DrawingLayoutHelpers): exterior 1,0 / cotas 4,0 / hueco 1,5.
    private const double Outer = 1.0, DimMargin = 4.0, Gap = 1.5;

    public static void Run()
    {
        RunPartGridCase();
        RunPartGridLiftsAboveTableCase();
        RunSheetMetalFlatCase();
        RunSheetMetalBentTwinCase();
        RunSheetMetalComplexCase();
        RunStandardGridCase();
        RunStandardGridViewsCase();
        RunViewIntentCase();
        RunSectionPlannerCase();
        Console.WriteLine("Pruebas de layout de vistas (34ª/50ª/v4): OK");
    }

    // Intención de vistas del perfil (v4 Fase 2): null = todas; IncludeIsometric y
    // AllowedViewNames restringen sin reordenar.
    private static void RunViewIntentCase()
    {
        var border = new LayoutBox(0, 42.0, 0, 29.7);
        var cells = ViewLayoutPlanner.PlanStandardGridViews(border, null, Outer, DimMargin);

        var all = ViewIntentPlanner.FilterAllowed(cells, new InventorDrawingAutomation.Core.Rules.ProfileViewsConfig());
        if (all.Count != cells.Count)
            throw new Exception("Con los defaults debían pasar TODAS las vistas (comportamiento actual).");

        var sinIso = ViewIntentPlanner.FilterAllowed(cells,
            new InventorDrawingAutomation.Core.Rules.ProfileViewsConfig(IncludeIsometric: false));
        if (sinIso.Any(c => c.IsIso) || sinIso.Count != cells.Count - 1)
            throw new Exception("Sin isométrica debían quedar las 4 ortogonales.");

        var solo2 = ViewIntentPlanner.FilterAllowed(cells,
            new InventorDrawingAutomation.Core.Rules.ProfileViewsConfig(AllowedViewNames: new[] { "Frontal", "Superior" }));
        if (solo2.Count != 2 || solo2[0].Name != "Frontal" || solo2[1].Name != "Superior")
            throw new Exception("La restricción por nombre debía conservar Frontal y Superior en su orden.");

        // ── 93ª-sexies — RECETA v2 = COMPOSICIÓN, no recuento ───────────────────────────────
        // El caso medido: con solo un tope TOTAL, la iso caía primero aunque la receta la
        // incluyera (Tolvas, forma modal `principal-mas-iso` con iso al 59 %).
        var topeSolo = ViewIntentPlanner.FilterAllowed(cells,
            new InventorDrawingAutomation.Core.Rules.ProfileViewsConfig(MaxViewCount: 3));
        if (topeSolo.Any(c => c.IsIso))
            throw new Exception("Con SOLO tope total, la iso sigue cayendo primero (comportamiento previo intacto).");

        // Con la composición prescrita (2 ortogonales), el recorte se hace sobre las ORTOGONALES
        // y la isométrica SOBREVIVE: es parte de la receta, no el sobrante.
        var composicion = ViewIntentPlanner.FilterAllowed(cells,
            new InventorDrawingAutomation.Core.Rules.ProfileViewsConfig(MaxViewCount: 3, MaxOrthoCount: 2));
        if (composicion.Count(c => !c.IsIso) != 2)
            throw new Exception("La receta pedía 2 ortogonales: el recorte debía dejar exactamente 2.");
        if (!composicion.Any(c => c.IsIso))
            throw new Exception("Con composición prescrita, la iso NO puede caer primero (Tolvas: principal-mas-iso).");
        if (composicion[0].Name != "Frontal")
            throw new Exception("Al recortar ortogonales debe mandar el orden de importancia (Frontal primero).");

        // Y sin iso en la receta, la composición sigue recortando ortogonales igual.
        var soloOrtos = ViewIntentPlanner.FilterAllowed(cells,
            new InventorDrawingAutomation.Core.Rules.ProfileViewsConfig(IncludeIsometric: false, MaxOrthoCount: 2));
        if (soloOrtos.Count != 2 || soloOrtos.Any(c => c.IsIso))
            throw new Exception("Sin iso y con 2 ortogonales prescritas, deben quedar exactamente esas 2.");
    }

    // Planner de secciones (v4 Fase 2): la A-A corta la Frontal (horizontal) y ocupa la celda
    // de la Trasera, que sale de la rejilla; sin config o sin vistas necesarias, no hay sección.
    private static void RunSectionPlannerCase()
    {
        var border = new LayoutBox(0, 42.0, 0, 29.7);
        var cells = ViewLayoutPlanner.PlanStandardGridViews(border, null, Outer, DimMargin);

        var off = SectionPlanner.Plan(cells, new InventorDrawingAutomation.Core.Rules.ProfileSectionConfig());
        if (off.Count != 0)
            throw new Exception("Con la config por defecto no debía planificarse ninguna sección.");

        var config = new InventorDrawingAutomation.Core.Rules.ProfileSectionConfig(EnableSections: true, MaxSections: 1);
        var sections = SectionPlanner.Plan(cells, config);
        var trasera = cells.Single(c => c.Name == "Trasera");
        if (sections.Count != 1 || sections[0].Label != "A" || sections[0].SourceViewName != "Frontal" ||
            !sections[0].HorizontalCut ||
            Math.Abs(sections[0].CenterX - trasera.CenterX) > 1e-12 ||
            Math.Abs(sections[0].CenterY - trasera.CenterY) > 1e-12)
            throw new Exception("La A-A debía cortar la Frontal y ocupar exactamente la celda de la Trasera.");

        var remaining = SectionPlanner.RemoveViewsReplacedBySections(cells, sections);
        if (remaining.Any(c => c.Name == "Trasera") || remaining.Count != cells.Count - 1)
            throw new Exception("La Trasera debía salir de la rejilla al ocupar su celda la sección.");

        // Sin Trasera disponible (perfil restringido), no hay dónde colocarla → sin sección.
        var sinTrasera = cells.Where(c => c.Name != "Trasera").ToList();
        if (SectionPlanner.Plan(sinTrasera, config).Count != 0)
            throw new Exception("Sin celda de Trasera no debía planificarse sección.");
    }

    // Rejilla ESTÁNDAR (plan v3 punto 6) en A3 apaisada (42,0 × 29,7), valores a mano con la
    // aritmética extraída 1:1 de DrawingLayoutHelpers.ComputeGridLayout.
    private static void RunStandardGridCase()
    {
        var border = new LayoutBox(0, 42.0, 0, 29.7);
        var g = ViewLayoutPlanner.PlanStandardGrid(border, tableTopY: null, Outer, DimMargin);

        // usableWidth = (41−4) − (1+4) = 32 → celda (32 − 4×3)/4 = 5; col0 en 5+2,5 = 7,5 y
        // paso 5+4 = 9 → columnas 7,5 / 16,5 / 25,5 / 34,5; la planta alineada con col0.
        if (Math.Abs(g.CellWidthRow0 - 5.0) > 1e-9)
            throw new Exception($"Celda esperada de 5,0; obtuvo {g.CellWidthRow0}.");
        if (Math.Abs(g.Col0CenterX - 7.5) > 1e-9 || Math.Abs(g.Col1CenterX - 16.5) > 1e-9 ||
            Math.Abs(g.Col2CenterX - 25.5) > 1e-9 || Math.Abs(g.Col3CenterX - 34.5) > 1e-9)
            throw new Exception($"Columnas esperadas 7,5/16,5/25,5/34,5; obtuvo {g.Col0CenterX}/{g.Col1CenterX}/{g.Col2CenterX}/{g.Col3CenterX}.");
        if (Math.Abs(g.InferiorCenterX - g.Col0CenterX) > 1e-12)
            throw new Exception("La planta debía quedar alineada con la primera columna.");

        // Altura: drawable 24,7−5 = 19,7 → celda (19,7−4)/2 = 7,85; fila inferior 5+3,925 =
        // 8,925 y superior 8,925+7,85+4 = 20,775.
        if (Math.Abs(g.CellHeight - 7.85) > 1e-9 ||
            Math.Abs(g.Row1CenterY - 8.925) > 1e-9 || Math.Abs(g.Row0CenterY - 20.775) > 1e-9)
            throw new Exception($"Filas esperadas Y=20,775/8,925 con H=7,85; obtuvo {g.Row0CenterY}/{g.Row1CenterY}, H={g.CellHeight}.");

        // Con techo de tabla a Y=3: bottom pasa de 0+1 a 3+1 → todo sube exactamente 1,5
        // de celda… se verifica solo la dirección y el bottom nuevo (drawableBottom 3+1+4 = 8).
        var lifted = ViewLayoutPlanner.PlanStandardGrid(border, tableTopY: 3.0, Outer, DimMargin);
        if (lifted.Row1CenterY <= g.Row1CenterY)
            throw new Exception("Con techo de tabla la rejilla debía subir.");
    }

    // Las 5 vistas estándar: identidad, orden de creación y celdas coherentes con el plan.
    private static void RunStandardGridViewsCase()
    {
        var border = new LayoutBox(0, 42.0, 0, 29.7);
        var g = ViewLayoutPlanner.PlanStandardGrid(border, null, Outer, DimMargin);
        var cells = ViewLayoutPlanner.PlanStandardGridViews(border, null, Outer, DimMargin);

        var expectedOrder = new[] { "Frontal", "Lateral", "Trasera", "Isometrica", "Superior" };
        if (!cells.Select(c => c.Name).SequenceEqual(expectedOrder))
            throw new Exception($"Orden de creación inesperado: {string.Join(",", cells.Select(c => c.Name))}.");

        var iso = cells.Single(c => c.IsIso);
        if (iso.Name != "Isometrica" || iso.Style != PlannedViewStyle.Shaded ||
            Math.Abs(iso.CenterX - g.Col3CenterX) > 1e-12 || Math.Abs(iso.CenterY - g.Row0CenterY) > 1e-12)
            throw new Exception("La isométrica debía ser sombreada y ocupar la 4ª columna de la fila superior.");

        var superior = cells.Single(c => c.Name == "Superior");
        if (superior.Orientation != PlannedViewOrientation.Top ||
            Math.Abs(superior.CenterX - g.InferiorCenterX) > 1e-12 || Math.Abs(superior.CenterY - g.Row1CenterY) > 1e-12)
            throw new Exception("La planta debía ser Top en la fila inferior alineada con la primera columna.");

        if (cells.Any(c => Math.Abs(c.CellW - g.CellWidthRow0) > 1e-12 || Math.Abs(c.CellH - g.CellHeight) > 1e-12))
            throw new Exception("Todas las vistas estándar comparten la celda de la fila superior (contrato del ejecutor).");

        var trasera = cells.Single(c => c.Name == "Trasera");
        if (trasera.Orientation != PlannedViewOrientation.Back)
            throw new Exception("La Trasera debía tener orientación Back.");
    }

    // A3 apaisada (42,0 × 29,7): 5 celdas, iso arriba a la derecha, filas y anchos a mano.
    private static void RunPartGridCase()
    {
        var border = new LayoutBox(0, 42.0, 0, 29.7);
        var cells = ViewLayoutPlanner.PlanPartGrid(border, tableTopY: null, Outer, DimMargin, Gap);

        if (cells.Count != 5)
            throw new Exception($"El PartGrid debía tener 5 celdas; obtuvo {cells.Count}.");

        // usableWidth = (41−4) − (1+4) = 32; isoW = 9,6; iso centrada en 37 − 4,8 = 32,2.
        var iso = cells.Single(c => c.IsIso);
        if (iso.Name != "Isometrica" || Math.Abs(iso.CenterX - 32.2) > 1e-9 || Math.Abs(iso.CellW - 9.6) > 1e-9)
            throw new Exception($"Iso esperada en X=32,2 con ancho 9,6; obtuvo X={iso.CenterX}, W={iso.CellW}.");

        // Altura: drawable 24,7−5 = 19,7 → celda (19,7−4)/2 = 7,85; fila inferior en 5+3,925.
        var superior = cells.Single(c => c.Name == "Superior");
        if (Math.Abs(superior.CellH - 7.85) > 1e-9 || Math.Abs(superior.CenterY - 8.925) > 1e-9)
            throw new Exception($"Superior esperaba H=7,85 Y=8,925; obtuvo H={superior.CellH}, Y={superior.CenterY}.");

        // Fila superior: topWidth = 32 − 9,6 − 4 = 18,4 → celdas de (18,4−4)/2 = 7,2.
        var frontal = cells.Single(c => c.Name == "Frontal");
        if (Math.Abs(frontal.CellW - 7.2) > 1e-9 || frontal.Orientation != PlannedViewOrientation.Front)
            throw new Exception($"Frontal esperaba W=7,2 y orientación Front; obtuvo W={frontal.CellW}, {frontal.Orientation}.");
    }

    // Con banda de información (techo a Y=3): la rejilla entera sube — drawableBottom pasa de
    // 5,0 a 4,5… no: 3+1,5 = 4,5 < 5,0 y la regla exige tableTop > drawableBottom, así que con
    // techo a 6 → drawableBottom = 7,5 y la fila inferior sube.
    private static void RunPartGridLiftsAboveTableCase()
    {
        var border = new LayoutBox(0, 42.0, 0, 29.7);
        var without = ViewLayoutPlanner.PlanPartGrid(border, null, Outer, DimMargin, Gap);
        var with    = ViewLayoutPlanner.PlanPartGrid(border, tableTopY: 6.0, Outer, DimMargin, Gap);

        var y0 = without.Single(c => c.Name == "Superior").CenterY;
        var y1 = with.Single(c => c.Name == "Superior").CenterY;
        if (y1 <= y0)
            throw new Exception($"Con banda a techo 6 la fila inferior debía subir; {y0} → {y1}.");
        // drawableBottom = 6+1,5 = 7,5 → celda (24,7−7,5−4)/2 = 6,6 → Y inferior 7,5+3,3 = 10,8.
        if (Math.Abs(y1 - 10.8) > 1e-9)
            throw new Exception($"La fila inferior debía quedar en Y=10,8; obtuvo {y1}.");
    }

    // Chapa plana en útil (0..40, 0..25), fracciones reales 0,24/0,30, banda a techo 3.
    private static void RunSheetMetalFlatCase()
    {
        var usable = new LayoutBox(0, 40.0, 0, 25.0);
        var plan = SheetMetalLayoutPlanner.PlanFlat(usable, tableTopY: 3.0, 0.24, 0.30, Gap);

        // isoW = 9,6; isoH = 7,5 → iso en (35,2; 21,25) con semiejes (4,8; 3,75).
        if (Math.Abs(plan.Iso.CenterX - 35.2) > 1e-9 || Math.Abs(plan.Iso.CenterY - 21.25) > 1e-9)
            throw new Exception($"Iso esperada en (35,2; 21,25); obtuvo ({plan.Iso.CenterX}; {plan.Iso.CenterY}).");

        // faceCellW = 40 − 9,6 − 1,5 = 28,9; faceBottom = 3+1,5 = 4,5; H = 20,5 →
        // cara en (14,45; 14,75) con semiejes (14,45; 10,25).
        if (Math.Abs(plan.Face.CenterX - 14.45) > 1e-9 || Math.Abs(plan.Face.CenterY - 14.75) > 1e-9 ||
            Math.Abs(plan.Face.HalfH - 10.25) > 1e-9)
            throw new Exception($"Cara esperada en (14,45; 14,75) con HalfH=10,25; obtuvo ({plan.Face.CenterX}; {plan.Face.CenterY}; {plan.Face.HalfH}).");
    }

    // Plegada SATURADA (gemela): el desarrollo se parte en dos mitades iguales lado a lado.
    private static void RunSheetMetalBentTwinCase()
    {
        var usable = new LayoutBox(0, 40.0, 0, 25.0);
        var plan = SheetMetalLayoutPlanner.PlanBent(usable, tableTopY: null, 0.70, Gap, twinView: true);

        if (plan.Main != null || plan.TwinA is not LayoutCell a || plan.TwinB is not LayoutCell b)
            throw new Exception("El plan gemelo debía traer TwinA/TwinB y no Main.");

        // flatCellW = 28; halfW = (28−1,5)/2 = 13,25 → A en 6,625; B en 13,25+1,5+6,625 = 21,375.
        if (Math.Abs(a.CenterX - 6.625) > 1e-9 || Math.Abs(b.CenterX - 21.375) > 1e-9)
            throw new Exception($"Gemelas esperadas en X=6,625 y 21,375; obtuvo {a.CenterX} y {b.CenterX}.");
        if (Math.Abs(a.HalfW - b.HalfW) > 1e-12 || Math.Abs(a.HalfW - 6.625) > 1e-9)
            throw new Exception($"Semianchos gemelos esperados 6,625; obtuvo {a.HalfW}/{b.HalfW}.");
    }

    // Compleja: columna derecha completa con iso arriba y plegada debajo (mismo tamaño).
    private static void RunSheetMetalComplexCase()
    {
        var usable = new LayoutBox(0, 40.0, 0, 25.0);
        var plan = SheetMetalLayoutPlanner.PlanComplex(usable, tableTopY: null, 0.58, Gap);

        // flatCellW = 23,2; sideW = 40−23,2−1,5 = 15,3; rightSpan = 25 →
        // iso en (32,35; 18,75), plegada en (32,35; 6,25), ambas con semiejes (7,65; 6,25).
        if (Math.Abs(plan.Iso.CenterX - 32.35) > 1e-9 || Math.Abs(plan.Iso.CenterY - 18.75) > 1e-9)
            throw new Exception($"Iso esperada en (32,35; 18,75); obtuvo ({plan.Iso.CenterX}; {plan.Iso.CenterY}).");
        if (Math.Abs(plan.Folded.CenterY - 6.25) > 1e-9 || Math.Abs(plan.Folded.HalfW - 7.65) > 1e-9)
            throw new Exception($"Plegada esperada en Y=6,25 con HalfW=7,65; obtuvo Y={plan.Folded.CenterY}, HalfW={plan.Folded.HalfW}.");
        if (Math.Abs(plan.Main.HalfW - 11.6) > 1e-9)
            throw new Exception($"Desarrollo esperaba HalfW=11,6; obtuvo {plan.Main.HalfW}.");
    }
}
