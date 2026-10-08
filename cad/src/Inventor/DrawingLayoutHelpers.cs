using Inventor;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Utilidades de layout/escala/geometría de hoja compartidas entre <see cref="DrawingCreator"/>
/// (plano de conjunto) y <see cref="PartDrawingBuilder"/> (plano de pieza individual). Ninguna
/// de estas funciones depende de si el documento es un ensamblaje o una pieza.
/// </summary>
internal static class DrawingLayoutHelpers
{
    // 93ª-septies (E8, consumo real de la norma): el margen exterior del área útil sale de
    // `DraftingStandards.Current.OuterMarginMm` (10 mm = 1,0 cm) — **el mismo valor de siempre**, así
    // que es idéntico por construcción; lo que cambia es que ahora hay UN solo sitio donde vive.
    public static readonly double OuterMarginCm = Core.Rules.DraftingStandards.Current.OuterMarginMm / 10.0;
    public const double DimensionMarginCm = 4.0;
    public const double GapCm             = 1.5;

    // Deja un margen de holgura entre la vista y el borde de su celda para que, tras el ajuste
    // de AdjustScalesToFit, la vista no acabe pegada al límite (por eso no es 0,98: con tan poco
    // margen cualquier vista rozaba su celda y quedaba encogida de más).
    public const double FillFraction    = 0.90;
    // iso = ortho / IsoSafetyFactor; 1.625 = 1/0.615, que da iso −20 % adicional sobre ortho.
    public const double IsoSafetyFactor = 1.625;
    public const double ViewScaleBoost  = 1.3015625;  // −15 % adicional sobre la reducción anterior

    public const double BaseDimensionOffsetCm      = 1.2;
    public const double DimensionOffsetStepCm      = 0.8;
    public const double MinDimensionTextSpacingCm  = 1.3;
    public const double DimensionTextSafetyMarginCm = 0.45;
    public const double DimensionClearanceBoostCm  = 0.65;
    // 🎯 EL ALCANCE DEL OPTIMIZADOR (98ª, plan de legibilidad — la restricción ACTIVA que H2
    // confirmó): nº de pasos por eje y sentido. Alcance ≈ StepCm(0,8, escala con el texto) × pasos
    // = 9,6 cm, y los defectos medidos viven a 23-29 cm (P010, Virola): la cota exiliada NO PUEDE
    // volver aunque el precio del confort sea correcto — por eso triplicar el precio no la movió
    // (H1 refutada). Antes `const`; ahora knob (`layout.max_stagger_attempts`) para poder medir
    // alcance ampliado + gradiente en su A/B. 12 = comportamiento previo EXACTO. ⚠️ Coste: las
    // candidatas por cota crecen 1+4×pasos (12→49, 24→97) — vigilar el presupuesto de tiempo.
    // ⛔ A/B 98ª (dos corridas, predicción escrita): 24 SOLO = banco rojo 5 planos (escapatorias
    // lejanas baratas); 24 + confort 36 = la auxiliar de 29,4 cm de P010 NO SE MUEVE (el camino de
    // vuelta cruza la pila de cotas intermedia) y el banco sigue rojo. El alcance NO era la
    // restricción operativa: es la GEOMETRÍA ⇒ composición (detalle/vistas), no layout.
    internal static int MaxStaggerAttempts          = 12;

    // Una cota angular dibuja un arco entre el vértice del ángulo y su texto — el optimizador
    // solo lee Text.RangeBox, así que sin este margen trataría el hueco alrededor de una cota
    // angular como si fuera tan pequeño como su etiqueta, dejando que otras cotas se peguen al
    // arco junto al texto. OJO con subirlo: con 2,0 cm la caja inflada de un texto de 4×1 cm
    // pasa a 8×5, y sumado al DimensionGap la separación exigida entre dos textos angulares
    // reales era de 6,6 cm — en un clúster polar (varios ángulos compartiendo vértice, p.ej.
    // P021/P022 de 14142-9077-301) esa demanda es geométricamente imposible dentro del alcance
    // del optimizador y el resultado era que ACEPTABA el solape en vez de resolverlo. Desde que
    // las angulares conocen su vértice y se mueven por ejes radial/tangencial propios, basta un
    // margen fino de corredor de arco.
    public const double AngularDimensionExtraMarginCm = 0.75;

    /// <summary>
    /// Cada plano generado (pieza/estructura/conjunto) crea decenas de proxies COM transitorios
    /// (vistas, cotas, textos, geometría transitoria) que .NET no libera hacia Inventor hasta que
    /// el recolector de basura pasa por esos objetos — y en una automatización de volumen (cientos
    /// de documentos por ejecución) el GC normal no tiene motivo para ejecutarse con esa
    /// frecuencia, dejando presión de memoria nativa acumulada dentro de Inventor. Forzar una
    /// recolección completa tras cerrar cada documento asegura que esas referencias COM se
    /// liberan de verdad antes de abrir el siguiente, en vez de acumularse sin límite a lo largo
    /// de la ejecución. Se llama una vez por job (pieza/estructura/conjunto), no por objeto
    /// individual — sería demasiado caro llamarlo dentro de cada bucle.
    /// <para>
    /// Con <paramref name="app"/>, además BARRE los documentos huérfanos (2026-07-15, incidencia
    /// de RAM creciente): al generar un plano, Inventor carga las REFERENCIAS del modelo (las
    /// piezas de un .iam, subensamblajes…) y cerrar el .idw y el modelo NO las cierra — quedan
    /// abiertas sin ventana en <c>app.Documents</c>, acumulándose plano tras plano.
    /// <c>CloseAll(UnreferencedOnly: true)</c> cierra solo las que ya nadie referencia, nunca las
    /// en uso. El orden importa: primero el GC (suelta los RCW y baja los contadores de
    /// referencia de Inventor), después el barrido, y un GC final para los proxies del propio
    /// barrido. Ver INVENTOR_BUGS.md §Memoria.
    /// </para>
    /// </summary>
    public static void ReleaseInventorComPressure(Application? app = null, Action<string>? log = null)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();

        if (app != null)
        {
            try
            {
                var before = app.Documents.Count;
                app.Documents.CloseAll(UnreferencedOnly: true);
                var closed = before - app.Documents.Count;
                if (closed > 0)
                    log?.Invoke($"[Memoria] {closed} documento(s) huérfano(s) cerrados ({before} → {app.Documents.Count}).");
            }
            catch (Exception ex)
            {
                // El barrido es higiene, nunca puede tumbar el job que acaba de terminar bien.
                log?.Invoke($"[Memoria] Barrido de documentos huérfanos falló: {ex.Message} — se continúa.");
            }
        }

        GC.Collect();
    }

    public record ViewSpec(
        string Name,
        ViewOrientationTypeEnum Orientation,
        DrawingViewStyleEnum Style,
        bool IsIso,
        bool AutoRotate = false);

    /// <summary>
    /// Disposición de 4 columnas (fila superior) + 1 vista centrada (fila inferior).
    /// Row0 = Frontal | Lateral | Trasera | Isometrica   (4 columnas iguales, alineadas).
    /// Row1 = Superior (planta), sola y centrada horizontalmente en todo el ancho utilizable.
    /// </summary>
    public readonly record struct GridLayout(
        double Col0CenterX, double Col1CenterX, double Col2CenterX, double Col3CenterX,
        double InferiorCenterX,
        double Row0CenterY, double Row1CenterY,
        double CellWidthRow0,
        double CellHeight);

    /// <summary>
    /// Qué disposición de vistas manda sobre el cálculo de escala de la hoja: la rejilla de 4
    /// columnas de siempre (estructuras), el layout de plano de fabricación con isométrica
    /// reservada arriba a la derecha (piezas .ipt) o el layout de chapa (vista principal grande
    /// + isométrica lateral) — sus celdas son distintas y la escala debe calcularse contra las
    /// celdas REALES del layout que va a construirse.
    /// </summary>
    public enum ViewLayoutKind { StandardGrid, PartGrid, SheetMetal, SheetMetalSingleView }

    // Fracciones de ancho de la vista principal del layout de chapa (BuildSheetMetalViews,
    // PartDrawingBuilder). Viven aquí para que el cálculo de escala use las MISMAS celdas que
    // la construcción de vistas — principio anti-divergencia (como TryGetCurveRadiusCm).
    internal const double SheetMetalMainWidthFraction        = 0.70; // Bent
    internal const double SheetMetalMainWidthFractionComplex = 0.58; // Complex (2 vistas laterales)

    // Plano de fabricación de UNA vista acotada (chapa plana): la isométrica es una ESQUINA
    // arriba a la derecha proporcional a la hoja, y la vista única usa todo el resto (petición
    // del usuario 2026-07-09). Fracciones del área útil.
    internal const double SingleViewIsoWidthFraction  = 0.24;
    internal const double SingleViewIsoHeightFraction = 0.30;

    // La tabla de vistas de la rejilla estándar (identidad + orden) vive en Core desde el plan
    // v3 punto 6: ViewLayoutPlanner.StandardGridViewSpecs. Aquí solo queda el ejecutor
    // (BuildViews → StandardGridSpecCells) que la traduce a enums del interop.

    // Empieza en A3, no en A4: A4 es demasiado pequeña para encajar 5 vistas + márgenes de cota
    // sin que AdjustScalesToFit tenga que encogerlas de más (se veía en la práctica con piezas
    // pequeñas, que igualmente acababan "reducida" nada más crearse la vista).
    internal static readonly DrawingSheetSizeEnum[] CandidateSheetSizes =
    {
        DrawingSheetSizeEnum.kA3DrawingSheetSize,
        DrawingSheetSizeEnum.kA2DrawingSheetSize,
        DrawingSheetSizeEnum.kA1DrawingSheetSize,
        DrawingSheetSizeEnum.kA0DrawingSheetSize,
    };

    // Escalas normalizadas de dibujo técnico (1:200 … 10:1), de más alejada a más cercana.
    // 93ª-septies (E8) — ahora vienen de la NORMA (`DraftingStandards.Current.LayoutScales`), que
    // las declara con estos mismos 12 valores: **idéntico por construcción**, y la norma pasa a ser
    // el único sitio donde viven. Cambiar de norma (o a la serie ISO 5455 pura, que NO lleva 0,005
    // ni 0,04) cambiaría la elección de escala ⇒ eso es una A/B, no una migración.
    private static IReadOnlyList<double> StandardScales =>
        Core.Rules.DraftingStandards.Current.LayoutScales;

    /// <summary>
    /// Prueba tamaños de hoja de menor a mayor (A4→A0) usando el border real de cada uno
    /// (en vez de fórmulas propias) y se queda con el primero cuya escala ortogonal, redondeada
    /// a la escala normalizada de dibujo técnico más próxima por debajo, sigue siendo legible.
    /// Tiene en cuenta el bbox completo del componente vía <see cref="ComputeScale"/> (no solo
    /// la dimensión máxima aislada) y el espacio real de las 5 vistas vía
    /// <see cref="ComputeGridLayout"/>. Usado tanto para piezas individuales como para
    /// estructuras — muta <c>sheet.Size</c>.
    /// </summary>
    public static (double OrthoScale, double IsoScale) ChooseSheetSizeAndScale(
        Sheet sheet, InventorComponentInfo component, Action<string> log, string logPrefix,
        ViewLayoutKind layout = ViewLayoutKind.StandardGrid)
    {
        for (var i = 0; i < CandidateSheetSizes.Length; i++)
        {
            sheet.Size = CandidateSheetSizes[i];
            var (normalized, rawOrtho, rawIso) = ComputeScalesForCurrentSheetSize(sheet, component, layout);
            var isLastSize = i == CandidateSheetSizes.Length - 1;

            // D9 (93ª-sexies) — CRITERIO DE OCUPACIÓN, medido en el corpus del delineante:
            // su vista principal ocupa la MITAD de la hoja (mediana 46-56 % por estrato,
            // conocimiento.md §6.8), mientras el criterio de abajo («legible ≥ 1:200») acepta
            // una figura diminuta con tal de que quepa. En un conjunto grande eso produjo el
            // caso medido: A3 a 1:50 con las vistas «reducidas» y Score 38.
            // Solo aplica al layout de estructura/conjunto (el que dibuja el .iam) y solo con
            // el interruptor activo: la pieza no se toca. Aceptar un tamaño exige AMBAS cosas
            // —legibilidad y ocupación—, salvo en el mayor disponible (mejor esfuerzo).
            var occupancyOk = !EnableAssemblyOccupancySheet
                || !ConjuntoAcotadoEnCurso          // alcance acotado por medida: solo el D9
                || layout != ViewLayoutKind.StandardGrid
                || MainViewOccupancy(sheet, component, normalized) >= MinAssemblyMainViewOccupancy;

            if ((normalized >= StandardScales[0] && occupancyOk) || isLastSize)
            {
                var nota = occupancyOk ? "" : " [ocupación insuficiente: se acepta por ser el mayor tamaño]";
                log($"{logPrefix} Hoja {CandidateSheetSizes[i]}: escala ortho 1:{1.0 / normalized:F0} (bruta 1:{1.0 / rawOrtho:F0}){nota}");
                return (normalized, NormalizeScaleDown(rawIso));
            }
        }

        // No alcanzable: el bucle siempre retorna en la última iteración (isLastSize).
        throw new InvalidOperationException("No se pudo determinar un tamaño de hoja.");
    }

    // ── D9 (93ª-sexies): OCUPACIÓN de la vista principal como criterio de hoja ───────────────
    // El número NO está inventado: sale de medir los 176 planos del delineante (conocimiento.md
    // §6.8 — mediana 46-56 % por estrato; Estructuras conjunto 37 %). Se toma el extremo BAJO
    // de esa banda como mínimo exigible: por debajo de un tercio de hoja, la figura es la
    // «vista reducida» que produjo el Score 38 del D9 v1.
    internal static double MinAssemblyMainViewOccupancy = 0.33;

    /// <summary>D9: ¿debe la elección de hoja exigir ocupación, además de legibilidad?
    /// ⚡ ON tras la A/B de la 93ª-sexies. REVERT: false (criterio previo EXACTO).</summary>
    internal static bool EnableAssemblyOccupancySheet = true;

    /// <summary>
    /// ALCANCE del criterio de ocupación, acotado por la A/B (93ª-sexies): SOLO el plano de
    /// CONJUNTO ACOTADO (D9), no las estructuras. Medido: en el Depósito subió el score 38→45,
    /// pero en las estructuras del 14142 costó un punto (E02 97→96) sin ganancia — un criterio
    /// que ayuda donde hay problema y estorba donde no, se aplica solo donde ayuda.
    /// Lo activa <see cref="DrawingCreator.CreateProfessionalAssemblyDrawing"/> mientras dibuja.
    /// </summary>
    internal static bool ConjuntoAcotadoEnCurso;

    /// <summary>
    /// Fracción del área ÚTIL de la hoja que ocuparía la vista principal del componente a esa
    /// escala. Es la misma aritmética con la que se decide la escala (bbox × escala contra la
    /// celda), reducida a una razón de áreas. 1.0 si no se puede medir — no bloquea nunca.
    /// </summary>
    private static double MainViewOccupancy(Sheet sheet, InventorComponentInfo component, double scale)
    {
        try
        {
            var border = sheet.Border.RangeBox;
            var usableW = (border.MaxPoint.X - border.MinPoint.X) - 2 * (OuterMarginCm + DimensionMarginCm);
            var usableH = (border.MaxPoint.Y - border.MinPoint.Y) - 2 * (OuterMarginCm + DimensionMarginCm);
            if (usableW <= 0 || usableH <= 0) return 1.0;

            // Las dos dimensiones mayores del componente son las de su vista principal (mm→cm).
            var dims = new[] { component.LengthMm, component.WidthMm, component.HeightMm }
                .OrderByDescending(v => v).ToArray();
            if (dims[0] <= 0 || dims[1] <= 0) return 1.0;

            var viewW = dims[0] / 10.0 * scale;
            var viewH = dims[1] / 10.0 * scale;
            return Math.Min(1.0, viewW * viewH / (usableW * usableH));
        }
        catch { return 1.0; }
    }

    /// <summary>
    /// Siguiente tamaño de hoja por encima de <paramref name="current"/> en <see cref="CandidateSheetSizes"/>,
    /// si lo hay. Usado por la escalada automática de hoja (ver <see cref="ArrangeDimensionsWithSheetEscalation"/>):
    /// cuando el optimizador de cotas deja conflictos sin resolver (<c>UnresolvedConflicts &gt; 0</c>)
    /// y todavía queda un tamaño mayor disponible, se reintenta el plano entero en esa hoja mayor
    /// en vez de dejar cotas solapadas o fuera de hoja por falta de espacio.
    /// </summary>
    public static bool TryGetLargerSheetSize(DrawingSheetSizeEnum current, out DrawingSheetSizeEnum larger)
    {
        var idx = Array.IndexOf(CandidateSheetSizes, current);
        if (idx < 0 || idx >= CandidateSheetSizes.Length - 1)
        {
            larger = current;
            return false;
        }

        larger = CandidateSheetSizes[idx + 1];
        return true;
    }

    /// <summary>
    /// Cambia la hoja a <paramref name="size"/> y recalcula la escala ortogonal/isométrica para
    /// ese tamaño (mismo criterio que <see cref="ChooseSheetSizeAndScale"/>, pero forzando un
    /// tamaño concreto en vez de elegir el menor legible) — usado al escalar por falta de espacio
    /// para las cotas, no por legibilidad de escala.
    /// </summary>
    public static (double OrthoScale, double IsoScale) RescaleForLargerSheet(
        Sheet sheet, DrawingSheetSizeEnum size, InventorComponentInfo component, Action<string> log, string logPrefix,
        ViewLayoutKind layout = ViewLayoutKind.StandardGrid)
    {
        sheet.Size = size;
        var (normalized, rawOrtho, rawIso) = ComputeScalesForCurrentSheetSize(sheet, component, layout);
        log($"{logPrefix} Hoja {size} (ampliada por nº de cotas): escala ortho 1:{1.0 / normalized:F0} (bruta 1:{1.0 / rawOrtho:F0})");
        return (normalized, NormalizeScaleDown(rawIso));
    }

    /// <summary>
    /// S1.1 (29ª): ¿crecer al siguiente tamaño de hoja RE-ESCALARÍA el dibujo? Recolector COM
    /// del criterio puro <see cref="Core.Layout.SheetEscalationPlanner.GrowthBuysScale"/> — las
    /// escalas EFECTIVAS salen de las vistas tal y como están (<c>view.Scale</c> post-reducción
    /// por celda; el criterio las agrupa por peldaño más cercano y toma la moda, como el juez
    /// ScaleModal), la predicha de la bruta actual (border real) por la razón de lado nominal
    /// entre tamaños. Sin hoja mayor, sin vistas o COM hostil ⇒ false: el comportamiento no
    /// cambia.
    /// </summary>
    private static bool GrowthWouldRescaleDrawing(
        Sheet sheet, InventorComponentInfo component, DrawingView[] orthoViews,
        ViewLayoutKind layoutKind, Action<string> log, string logPrefix,
        out double effectiveRung, out double predictedRung)
    {
        effectiveRung = predictedRung = 0;
        try
        {
            if (!TryGetLargerSheetSize(sheet.Size, out var bigger)) return false;

            var scales = new List<double>();
            foreach (var v in orthoViews)
                try { if (v.Scale > 0) scales.Add(v.Scale); } catch { }
            if (scales.Count == 0) return false;

            var (_, rawOrtho, _) = ComputeScalesForCurrentSheetSize(sheet, component, layoutKind);
            var ratio = Math.Sqrt(NominalInnerAreaCm2(bigger) / NominalInnerAreaCm2(sheet.Size));

            var compra = Core.Layout.SheetEscalationPlanner.GrowthBuysScale(
                scales, rawOrtho, ratio, StandardScales, out effectiveRung, out predictedRung);
            // Observabilidad del criterio (29ª): SIEMPRE que se evalúa, con sus entradas — sin
            // esta línea, un «no dispara» es indistinguible de un «no se evaluó» (lección de
            // las dos primeras corridas de la A/B, donde hubo que adivinar las escalas).
            log($"{logPrefix} [S1.1] vistas=[{string.Join(", ", scales.Select(s => s.ToString("0.###")))}] · " +
                $"bruta={rawOrtho:0.###} · razón={ratio:0.##} · efectiva={DescribeScale(effectiveRung)} · " +
                $"predicha={DescribeScale(predictedRung)} ⇒ {(compra ? "el crecimiento COMPRA escala" : "sin ganancia de escala")}");
            return compra;
        }
        catch { return false; }
    }

    // Altura del texto de cota (y tamaño de flecha) por tamaño de hoja, en cm (unidades API).
    // El texto de cota lo fija la plantilla en ~2,5 mm, pensado para A4/A3; en una hoja grande
    // ese texto queda minúsculo y no se lee (petición del usuario 2026-07-08: "al redimensionar
    // la hoja aumenta el tamaño del número"). Progresión creciente por formato, coherente con la
    // práctica de dibujo técnico (texto mayor en formatos mayores).
    private static double DimensionTextHeightCm(DrawingSheetSizeEnum size) => size switch
    {
        DrawingSheetSizeEnum.kA0DrawingSheetSize => 1.00, // 10 mm
        DrawingSheetSizeEnum.kA1DrawingSheetSize => 0.70, // 7 mm
        DrawingSheetSizeEnum.kA2DrawingSheetSize => 0.50, // 5 mm
        _ => 0.35,                                        // A3 y menores: 3,5 mm
    };

    /// <summary>
    /// Fija la altura del texto de cota y el tamaño de flecha del documento según el tamaño ACTUAL
    /// de la hoja — de modo que al escalar la hoja (A3→A0 por falta de espacio para las cotas) el
    /// número crezca con ella y siga siendo legible, en vez de quedarse en la altura de plantilla
    /// pensada para A4/A3. Se aplica sobre los estilos de cota activos (Linear/Angular/Diameter/
    /// Radial + texto de leader): las cotas creadas después heredan la altura nueva y su
    /// <c>Text.RangeBox</c> ya la refleja, así el optimizador de layout cuenta con la caja real.
    /// Debe llamarse ANTES de generar las cotas (ver
    /// <see cref="BuildViewsAndArrangeDimensionsWithSheetEscalation"/>). Idempotente y de solo
    /// estilo — no crea ni mueve cotas.
    /// </summary>
    public static void ApplyDimensionTextHeightForSheet(
        Sheet sheet, Action<string> log, string logPrefix, double textHeightFactor = 1.0)
    {
        try
        {
            if (sheet.Parent is not DrawingDocument drawingDocument) return;

            // Fase 3 del plan v4: el perfil puede modular la altura (factor 1,0 = la de siempre).
            var heightCm = DimensionTextHeightCm(sheet.Size) * textHeightFactor;
            var arrowCm  = Math.Max(0.3, heightCm * 0.9); // flecha equilibrada con el texto

            var defaults = drawingDocument.StylesManager.ActiveStandardStyle.ActiveObjectDefaults;
            var styles = new[]
            {
                defaults.LinearDimensionStyle,
                defaults.AngularDimensionStyle,
                defaults.DiameterDimensionStyle,
                defaults.RadialDimensionStyle,
            };

            // Los cuatro suelen compartir el mismo estilo "Default"; dedup por nombre interno
            // evita reescribir el mismo objeto y deja el ajuste en una única entrada de estilo.
            var applied = new HashSet<string>();
            foreach (var style in styles)
            {
                if (style == null) continue;
                if (!applied.Add(SafeStyleName(style))) continue;
                ApplyHeightToStyle(style, heightCm, arrowCm);
            }

            log($"{logPrefix} Altura de texto de cota fijada a {heightCm * 10:F1} mm para hoja {sheet.Size}.");
        }
        catch (Exception ex)
        {
            // El tamaño de texto es una mejora de legibilidad, no debe tumbar la generación del
            // plano si un estilo concreto no acepta la escritura.
            log($"{logPrefix} No se pudo ajustar la altura del texto de cota: {ex.Message}");
        }
    }

    private static string SafeStyleName(DimensionStyle style)
    {
        try { return style.InternalName; } catch { return Guid.NewGuid().ToString(); }
    }

    private static void ApplyHeightToStyle(DimensionStyle style, double heightCm, double arrowCm)
    {
        try { style.TextStyle.FontSize = heightCm; } catch { }
        try { style.ToleranceFontSize = heightCm; } catch { }
        try { style.ArrowheadSize = arrowCm; } catch { }
    }

    private static (double Normalized, double RawOrtho, double RawIso) ComputeScalesForCurrentSheetSize(
        Sheet sheet, InventorComponentInfo component, ViewLayoutKind layoutKind)
    {
        var border = sheet.Border.RangeBox;

        double rawOrtho, rawIso;
        if (layoutKind == ViewLayoutKind.PartGrid)
        {
            // Layout de fabricación: la escala ortogonal debe caber en la celda ortogonal MÁS
            // pequeña (las de la fila superior, junto a la isométrica) y la isométrica en la
            // suya propia — celdas reales del layout que va a construirse, no la rejilla de 4.
            var cells   = ComputePartGridCells(border);
            // V-recetas (93ª): la receta puede QUITAR la isométrica (Estructuras×fabricación:
            // iso 0) — aquí ya no se puede asumir que la celda iso existe. Sin ella, la escala
            // iso se calcula contra la celda ortogonal menor (no habrá vista que la use, pero el
            // contrato de esta función devuelve siempre ambas). Bug cazado en la A/B nocturna
            // 93ª-quater: First() sin iso tiraba TODAS las piezas de la familia con receta.
            var orthoCells = cells.Where(c => !c.Spec.IsIso).ToList();
            if (orthoCells.Count == 0) orthoCells = cells; // receta degenerada: nunca sin vistas
            var minW = orthoCells.Min(c => c.CellW);
            var minH = orthoCells.Min(c => c.CellH);

            rawOrtho = ComputeScale(minW, minH, component, isoView: false);
            var isoCell = cells.Where(c => c.Spec.IsIso).Cast<PartViewCell?>().FirstOrDefault();
            rawIso = isoCell is { } ic
                ? ComputeScale(ic.CellW, ic.CellH, component, isoView: true)
                : rawOrtho;
        }
        else if (layoutKind == ViewLayoutKind.SheetMetalSingleView)
        {
            // Plano de UNA vista acotada (chapa plana): la isométrica es solo una esquina arriba
            // a la derecha y la vista única dispone de todo el resto a ALTURA COMPLETA — su
            // escala se calcula contra esa celda grande, no contra el peor caso multi-vista.
            var margin  = OuterMarginCm + DimensionMarginCm;
            var usableW = (border.MaxPoint.X - border.MinPoint.X) - 2 * margin;
            var usableH = (border.MaxPoint.Y - border.MinPoint.Y) - 2 * margin;

            var isoW = usableW * SingleViewIsoWidthFraction;
            var isoH = usableH * SingleViewIsoHeightFraction;

            rawOrtho = ComputeScale(Math.Max(1.0, usableW - isoW - GapCm), usableH, component, isoView: false);
            rawIso   = ComputeScale(isoW, isoH, component, isoView: true);
        }
        else if (layoutKind == ViewLayoutKind.SheetMetal)
        {
            // Layout de chapa MULTI-VISTA (Bent/Complex; la plana usa SheetMetalSingleView): la
            // vista principal (desarrollo) ocupa el 58-70 % del ancho útil A TODA ALTURA, y la
            // isométrica la franja lateral. Antes la escala se calculaba contra la celda de la
            // rejilla de 4 columnas (¼ del ancho): P010 salía a 1:25 en A3 — vista de 4 cm en
            // una celda de 19 — y la escalada A3→A0 arrastraba la misma base minúscula. Peor
            // caso entre variantes: ancho Complex para la principal, franja lateral (1 −
            // fracción Bent) para la iso.
            var margin  = OuterMarginCm + DimensionMarginCm;
            var usableW = (border.MaxPoint.X - border.MinPoint.X) - 2 * margin;
            var usableH = (border.MaxPoint.Y - border.MinPoint.Y) - 2 * margin;

            var mainW = usableW * SheetMetalMainWidthFractionComplex;
            var isoW  = Math.Max(1.0, usableW * (1.0 - SheetMetalMainWidthFraction) - GapCm);

            rawOrtho = ComputeScale(mainW, usableH, component, isoView: false);
            rawIso   = ComputeScale(isoW, usableH * 0.5, component, isoView: true);
        }
        else
        {
            var layout = ComputeGridLayout(border, tableTopY: null);
            rawOrtho = ComputeScale(layout.CellWidthRow0, layout.CellHeight, component, isoView: false);
            rawIso   = ComputeScale(layout.CellWidthRow0, layout.CellHeight, component, isoView: true);
        }

        return (NormalizeScaleDown(rawOrtho), rawOrtho, rawIso);
    }

    private static double NormalizeScaleDown(double rawScale)
    {
        var candidates = StandardScales.Where(s => s <= rawScale).ToList();
        return candidates.Count > 0 ? candidates.Max() : StandardScales.Min();
    }

    /// <summary>Peldaño de REDISTRIBUCIÓN (petición 2026-07-14): la siguiente escala
    /// normalizada ESTRICTAMENTE menor que la actual (1:10 → 1:20…), o false si ya es la más
    /// alejada legible. Reducir la figura en la MISMA hoja regala a las cotas todo el espacio
    /// ganado sin engordar su texto — crecer de hoja también agranda el texto (A0: 10 mm) y
    /// por eso rinde menos de lo que parece.</summary>
    private static bool TryGetSmallerStandardScale(double currentScale, out double smallerScale)
    {
        smallerScale = 0;
        foreach (var s in StandardScales)
        {
            // StandardScales va de más alejada a más cercana: el mayor valor < actual.
            if (s < currentScale - 1e-9 && s > smallerScale)
                smallerScale = s;
        }
        return smallerScale > 0;
    }

    /// <summary>Nº máximo de reducciones de escala en la misma hoja antes de crecer de tamaño
    /// (peldaño de redistribución). ⚠️ Con 2 y SIN guardia se midió NET-NEGATIVO (corrida
    /// `20260714_115241`: P021 −6, P012 −6, P100 −2 — la figura a 1:50/1:100 disparaba CRUCES
    /// y leaders kilométricos). REACTIVADO A 1 (plan "delineante pro" §2.4) porque ahora
    /// existe la guardia que aquella medición exigía: el peldaño se EVALÚA
    /// (<see cref="DimensionLayoutOptimizer.AcceptScaleReduction"/> — la presión de espacio
    /// debe BAJAR sin empeorar cruces ni leaders largos) y si no pasa se REVIERTE la escala y
    /// la escalada sigue su curso normal. REVERT del interruptor: 0.
    /// MUTABLE (plan de calibración automática): el ÚNICO escritor legítimo además de este
    /// inicializador es <see cref="CalibrationParameterBinder"/>; el default vigente no cambia.</summary>
    public static int MaxScaleReductionRungs = 1;

    private static string DescribeScale(double scale) =>
        scale >= 1.0 ? $"{scale:F0}:1" : $"1:{1.0 / scale:F0}";

    // (El ejecutor de la rejilla estándar vive en BuildStandardGridViews, que consume
    // directamente las celdas planificadas de Core — plan v4 Fase 2. El GridLayout local solo
    // sigue existiendo para el cálculo de escala de ChooseSheetSizeAndScale.)

    // Fachada COM del planner de Core (plan v3 punto 6): la aritmética de la rejilla estándar
    // vive en ViewLayoutPlanner.PlanStandardGrid, con tests. Aquí solo se traduce al record
    // local que consume el cálculo de escala.
    public static GridLayout ComputeGridLayout(Box2d border, double? tableTopY)
    {
        var g = ViewLayoutPlanner.PlanStandardGrid(
            InventorSheet.Box(border), tableTopY, OuterMarginCm, DimensionMarginCm);
        return new GridLayout(
            g.Col0CenterX, g.Col1CenterX, g.Col2CenterX, g.Col3CenterX,
            g.InferiorCenterX,
            g.Row0CenterY, g.Row1CenterY,
            g.CellWidthRow0, g.CellHeight);
    }

    /// <summary>Una vista del layout de fabricación con su celda real (centro + tamaño).</summary>
    internal readonly record struct PartViewCell(
        ViewSpec Spec, double CenterX, double CenterY, double CellW, double CellH);

    // Mapeo dominio → COM de las vistas planificadas (Fase C.3): la DECISIÓN de layout vive en
    // Core (ViewLayoutPlanner, con tests); aquí solo se traduce a los enums del interop.
    // internal desde la 30ª: la vista Plegada de B3 (SheetMetalDrawingBuilder) usa el MISMO mapeo.
    internal static ViewOrientationTypeEnum ToComOrientation(PlannedViewOrientation orientation) => orientation switch
    {
        PlannedViewOrientation.Front => ViewOrientationTypeEnum.kFrontViewOrientation,
        PlannedViewOrientation.Top   => ViewOrientationTypeEnum.kTopViewOrientation,
        PlannedViewOrientation.Right => ViewOrientationTypeEnum.kRightViewOrientation,
        PlannedViewOrientation.Back  => ViewOrientationTypeEnum.kBackViewOrientation,
        _                            => ViewOrientationTypeEnum.kIsoTopRightViewOrientation,
    };

    private static DrawingViewStyleEnum ToComStyle(PlannedViewStyle style) =>
        style == PlannedViewStyle.Shaded
            ? DrawingViewStyleEnum.kShadedDrawingViewStyle
            : DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle;

    /// <summary>
    /// Layout de plano de FABRICACIÓN (pieza .ipt) — fachada COM del planner de Core
    /// (<see cref="ViewLayoutPlanner.PlanPartGrid"/>, Fase C.3): la base de escala y la
    /// construcción de vistas consumen el MISMO plan (anti-divergencia).
    /// </summary>
    internal static List<PartViewCell> ComputePartGridCells(
        Box2d border, double? tableTopY = null)
    {
        var planned = ViewLayoutPlanner
            .PlanPartGrid(InventorSheet.Box(border), tableTopY, OuterMarginCm, DimensionMarginCm, GapCm);

        // 93ª (petición del usuario): CUARTO punto de aplicación del conocimiento y el PRIMERO
        // que toca al plano de PIEZA — hasta hoy la rejilla de fabricación se creaba entera sin
        // consultar nada. Ahora, con `EnableViewRecipes` ON, manda la receta minada de los planos
        // de FABRICACIÓN del delineante para esta familia (`Estructuras×fabricacion` = 3 vistas
        // sin iso; `Tolvas×fabricacion` = 4 con iso al 88 %…). OFF (default) = rejilla completa,
        // salida IDÉNTICA. El recorte lo ejecuta el MISMO filtro que los conjuntos: la iso cae
        // primero y luego las últimas del planner, cuyo orden ya es importancia.
        var efectivo = Core.VirtualDrafter.PolicyConsumptionGate.EffectiveViewsForLevel(
            ProfileViewsConfig.Default, Core.Pke.PlanoLevel.Fabricacion);
        var cells = Core.VirtualDrafter.PolicyConsumptionGate.EnableViewRecipes
            ? ViewIntentPlanner.FilterAllowed(planned, efectivo)
            : planned;
        // 100.1: snapshot tras la RECETA (traza de mutaciones de composición).
        var s1Receta = cells.Where(c => !c.IsIso).Select(c => c.Name).ToList();

        // ── 🏛️ 100.5.3 (19ª entrega): LA VÍA DE AUTORIDAD — el ViewAuthorityEngine decide ─────
        // Una sola llamada con todas las señales; los bloques históricos de abajo no corren en
        // esta vía (sus señales YA están dentro). `sAutoridad != null` marca la vía para que la
        // traza [Composicion] atribuya al engine y vigile mutaciones POST-resolución (el
        // criterio 100.5.4: deben ser 0).
        List<string>? sAutoridad = null;
        if (EnableCompositionAuthority)
        {
            var plannedNames = planned.Where(c => !c.IsIso).Select(c => c.Name).ToList();
            var reqNombre = ArbitrationRequiredView is { } reqAut
                ? planned.FirstOrDefault(c => !c.IsIso && c.Orientation == reqAut)?.Name
                : null;
            var señales = new Core.Layout.ViewAuthoritySignals(
                plannedNames,
                RecipePreferred: Core.VirtualDrafter.PolicyConsumptionGate.EnableViewRecipes ? s1Receta : null,
                Required: reqNombre != null
                    ? new[] { new Core.Layout.AuthoritySignal(reqNombre, "los taladros se ven redondos ahí") }
                    : null,
                PruneProposals: PartAuthorityProposals?
                    .Select(n => new Core.Layout.AuthoritySignal(n, "0 cotas por ancla (muda en fabricación)"))
                    .ToList(),
                ExclusiveInfo: PartAuthorityExclusiveInfo,
                MinOrthosFloor: 2,
                // 100.5.5-R1: la supresión informada entra al engine como señal propia — la
                // resolución ya sale SIN la vista y el ejecutor de abajo queda subordinado
                // (era el segundo escritor POST-resolución de `_124145`-`_132653`).
                SuppressionDecisions: EnableInformedViewSuppression && PartSuppressedViews is { Count: > 0 } supAut
                    ? supAut.Select(n => new Core.Layout.AuthoritySignal(
                        n, "supresión informada: veredicto del DimensionPlanner + reasignación completa (juez = matriz de cobertura)")).ToList()
                    : null);
            var planAutoridad = Core.Layout.ViewAuthorityEngine.Decide(señales);
            sAutoridad = planAutoridad.SecondaryViews.ToList();
            // ⭐ PARIDAD GEOMÉTRICA (21ª — la re-prueba que exigió la A/B negativa `_153130`):
            // la v1 RE-PLANIFICABA siempre y eso cambiaba el layout de rebote (gate exit 3 con
            // el ENGINE correcto). Ahora: conjunto IGUAL al recorte de la receta ⇒ se conservan
            // las celdas filtradas (geometría EXACTA de la vía vigente); re-planificar solo
            // cuando la decisión CAMBIA el conjunto (Required añadido — lo mismo que hace el
            // árbitro adoptado — o supresión aceptada). El reparto de hoja no es de esta capa:
            // es del SheetPlan (100.6).
            var conjuntoIgual = sAutoridad.Count == s1Receta.Count &&
                !sAutoridad.Except(s1Receta, StringComparer.OrdinalIgnoreCase).Any();
            if (!conjuntoIgual)
                cells = ViewLayoutPlanner.PlanPartGrid(
                    InventorSheet.Box(border), tableTopY, OuterMarginCm, DimensionMarginCm, GapCm, sAutoridad);
            LastAuthorityNote = Core.Layout.ViewAuthorityEngine.Summary(señales, planAutoridad) +
                                (conjuntoIgual ? " · celdas=recorte(paridad)" : " · celdas=re-plan(conjunto cambiado)");
            LastArbitrationNote = null; // el árbitro suelto no corre: su regla vive dentro del engine
        }

        // ── 🏛️ 100.3 (14ª entrega): EL ÁRBITRO — ViewPlan resuelve Required vs Preferred ──────
        // La Receta deja de mutar en silencio: INFORMA (Preferred); los taladros INFORMAN
        // (Required); `ViewPlanner.Resolve` decide UNA vez con motivo. El caso medido (100.2):
        // 5/12 piezas de Soportación donde `Receta −Superior` contradecía `Required:Top` — con el
        // árbitro, Required se CONSERVA AÑADIENDO (no sustituye: la sustitución fue la A/B
        // negativa de la 98ª) y la Receta sigue influyendo. OFF = comportamiento vigente EXACTO.
        if (!EnableCompositionAuthority) LastArbitrationNote = null;
        if (EnableViewPlanArbitration && !EnableCompositionAuthority && ArbitrationRequiredView is { } reqArb)
        {
            var nombreReq = planned.FirstOrDefault(c => !c.IsIso && c.Orientation == reqArb)?.Name;
            var resol = Core.Layout.ViewPlanner.Resolve(
                planned.Where(c => !c.IsIso).Select(c => c.Name).ToList(), s1Receta, nombreReq);
            if (resol.ConflictsResolved > 0)
                cells = ViewLayoutPlanner.PlanPartGrid(
                    InventorSheet.Box(border), tableTopY, OuterMarginCm, DimensionMarginCm, GapCm,
                    resol.Decision.ToList());
            LastArbitrationNote = resol.Summary();
        }
        var s1bArbitraje = cells.Where(c => !c.IsIso).Select(c => c.Name).ToList();

        // Observabilidad del consumo (93ª-septies): lo que el conocimiento DECIDIÓ para esta pieza,
        // en el log. Es la lección de la A/B del estrato — un flag ON no es un flag que actúa, y la
        // prueba de que actuó tiene que estar en el log de la corrida.
        if (Core.VirtualDrafter.PolicyConsumptionGate.LastDecisionNotes is { Length: > 0 } notas)
        {
            LastConsumptionNotes = notas;
            Core.VirtualDrafter.PolicyConsumptionGate.LastDecisionNotes = null;
        }

        // ⚰️ **LA REPOSICIÓN-PARCHE DE TALADROS, BORRADA (31ª, orden del usuario)**.
        // Aquí vivía la regla de la 97ª: si el recorte de la receta se llevaba la vista donde los
        // taladros se ven redondos, se REPONÍA sustituyendo a la menos importante. Su A/B (98ª)
        // salió NEGATIVA —sustituía la vista equivocada: Fijacion 80 pagaba −17 de Document— y el
        // traslado quedó demostrado: la señal viaja ahora como `ArbitrationRequiredView` al
        // `ViewAuthorityEngine`, que **conserva AÑADIENDO** en vez de sustituir (100.3, adoptada).
        // ⚠️ Lo que obligó a borrarla y no solo a dejarla apagada: no estaba únicamente OFF, era
        // **INERTE POR CONSTRUCCIÓN** — sus dos consumidores exigían `!EnableCompositionAuthority`
        // y `!EnableGlobalViewAssignment`, ambos ON en producción desde la 27ª y la 79ª. Volver a
        // encenderla no habría hecho NADA, y quien la midiera habría concluido que el mecanismo da
        // igual: una trampa de medida, que es peor que un hueco.
        // 100.1: snapshot tras TALADROS (traza de mutaciones). Se CONSERVA la etapa aunque ya no
        // pueda mutar: el vocabulario de etapas de `[Composicion]` está documentado (ARQUITECTURA
        // §25) y quitarlo cambiaría la traza sin necesidad. Ahora sale siempre 0, que es la verdad.
        var s2Taladros = cells.Where(c => !c.IsIso).Select(c => c.Name).ToList();

        // ── E9 (93ª-septies): ARRANQUE MÍNIMO de vistas ─────────────────────────────────────
        // La rejilla se planifica entera (4+iso) y aquí se recorta a las vistas PERMITIDAS en la
        // vuelta en curso; el peldaño `tryGrowViews` de la escalada añade la siguiente cuando la
        // medida dice que falta. La iso se conserva SIEMPRE (ayuda de lectura, y el delineante la
        // usa según el estrato — Tolvas 88 %). Con el flag OFF, `MinimalViewsAllowed` es null y no
        // se recorta nada: rejilla completa, salida EXACTAMENTE la de siempre.
        // ✅ E9-REJILLA (96ª) — el límite de arriba ESTÁ CORREGIDO. Antes se planificaba la rejilla
        // COMPLETA y se filtraban las celdas sobrantes, así que las supervivientes conservaban su
        // posición original y dejaban HUECOS. La A/B de E9 midió lo que eso cuesta: el eje **Layout**
        // del Behaviour cayó de 88 a 76 — el score subía y el plano se alejaba del delineante.
        // Ahora se RE-PLANIFICA para las vistas que quedan (`PlanPartGrid(..., orthoNames)`), que
        // reparte el espacio: con 3 la inferior ocupa toda la fila; con ≤2 hay una sola fila a
        // altura completa. Con `EnableRegridOnFewerViews = false` se conserva el recorte de antes.
        if (EnableMinimalViewStart && !EnableCompositionAuthority && MinimalViewsAllowed is { } permitidas)
        {
            var nombres = cells
                .Where(c => !c.IsIso && permitidas.Contains(c.Name))
                .Select(c => c.Name)
                .ToList();

            if (nombres.Count > 0 && EnableRegridOnFewerViews)
            {
                cells = ViewLayoutPlanner.PlanPartGrid(
                    InventorSheet.Box(border), tableTopY, OuterMarginCm, DimensionMarginCm, GapCm, nombres);
            }
            else
            {
                var recortadas = cells
                    .Where(c => c.IsIso || permitidas.Contains(c.Name))
                    .ToList();
                if (recortadas.Count > 0) cells = recortadas;
            }
        }

        // ── 🧪 100.5.4 (23ª entrega): SUPRESIÓN INFORMADA — la decisión viene del peldaño
        // post-cotas del builder (veredicto del DimensionPlanner + reasignación completa); aquí
        // solo se EJECUTA: fuera la vista y re-plan para las supervivientes (re-planificar es
        // correcto aquí: la composición cambia A PROPÓSITO, como al añadir un Required).
        // 🏛️ 100.5.5-R1 (27ª): SUBORDINADO a la vía de autoridad — con el engine activo la
        // supresión entra como señal (`SuppressionDecisions`) y la resolución ya sale sin la
        // vista; este bloque era el SEGUNDO ESCRITOR post-resolución (el `??? −Trasera` de
        // `_124145`-`_132653`) y con la vía activa NO corre: si el engine RECHAZA una supresión
        // (Required/suelo), rechazada queda — nadie escribe después del plan.
        if (EnableInformedViewSuppression && !EnableCompositionAuthority &&
            PartSuppressedViews is { Count: > 0 } suprimidas)
        {
            var vivas = cells.Where(c => !c.IsIso).Select(c => c.Name)
                .Where(n => !suprimidas.Contains(n)).ToList();
            if (vivas.Count >= 2 && vivas.Count < cells.Count(c => !c.IsIso))
                cells = ViewLayoutPlanner.PlanPartGrid(
                    InventorSheet.Box(border), tableTopY, OuterMarginCm, DimensionMarginCm, GapCm, vivas);
        }

        // ── 🧭 100.1 (12ª entrega): TRAZA DE MUTACIONES DE COMPOSICIÓN CON AUTORIDAD ──────────
        // La pregunta de la FASE 100: ¿quién puede modificar la composición DESPUÉS de que el plan
        // la tome? Este método la responde por plano: snapshot por etapa (planificada → receta →
        // taladros → E9) y cada mutación ATRIBUIDA a su módulo. `authority_conflict` = más de un
        // módulo mutó. El objetivo NO es eliminar código todavía: es el mapa real de decisores
        // (100.2) que precede a ViewPlan-autoridad-única (100.3).
        var s0 = planned.Where(c => !c.IsIso).Select(c => c.Name).ToList();
        var s3 = cells.Where(c => !c.IsIso).Select(c => c.Name).ToList();
        var mutaciones = new List<string>();
        if (sAutoridad != null)
        {
            // Vía 100.5.3: TODO cambio s0→decisión es del engine (atribuido y explicado en
            // [ViewAuthority]); cualquier diferencia decisión→applied es una mutación
            // POST-RESOLUCIÓN — exactamente lo que el 100.5.4 exige que sea CERO. Desde la
            // 100.5.5-R1 la supresión informada está DENTRO de la resolución y se distingue
            // en la atribución (`Autoridad/Supresion`), como la poda de estructura.
            foreach (var v in s0.Except(sAutoridad, StringComparer.OrdinalIgnoreCase))
                mutaciones.Add(EnableInformedViewSuppression && PartSuppressedViews?.Contains(v) == true
                    ? $"Autoridad/Supresion −{v} (informada: reasignación completa)"
                    : $"Autoridad −{v}");
            foreach (var v in sAutoridad.Except(s0, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"Autoridad +{v}");
            foreach (var v in sAutoridad.Except(s3, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"??? −{v} (¡POST-resolución!)");
            foreach (var v in s3.Except(sAutoridad, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"??? +{v} (¡POST-resolución!)");
        }
        else
        {
        var s1 = s1Receta ?? s0;
        foreach (var v in s0.Except(s1, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"Receta −{v}");
        var s1b = s1bArbitraje ?? s1;
        foreach (var v in s1b.Except(s1, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"ViewPlan +{v}");
        var s2 = s2Taladros ?? s1b;
        foreach (var v in s1b.Except(s2, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"Taladros −{v}");
        foreach (var v in s2.Except(s1b, StringComparer.OrdinalIgnoreCase)) mutaciones.Add($"Taladros +{v}");
        foreach (var v in s2.Except(s3, StringComparer.OrdinalIgnoreCase))
            mutaciones.Add(EnableInformedViewSuppression && PartSuppressedViews?.Contains(v) == true
                ? $"Supresion −{v} (informada: reasignación completa)"
                : $"E9 −{v}");
        }
        // Hallazgo 4 (27ª, corregido 29ª): el dueño es el token ANTES de la barra —
        // `Autoridad/Supresion` y `Autoridad` son la MISMA autoridad con su sub-vía; partir
        // solo por espacio los contaba como dos y daba `authority_conflict=YES` FALSO en los
        // planos suprimidos (la métrica que certifica lo que R1 demuestra, mintiendo).
        var modulos = mutaciones.Select(m => m.Split(' ')[0].Split('/')[0]).Distinct().Count();
        LastCompositionMutations = mutaciones.Count;
        // 100.2 (13ª entrega): la SEGUNDA lectura — cuántos módulos distintos tuvieron capacidad
        // efectiva de mutar (1 módulo × 3 mutaciones ≠ 3 módulos × 1: el conflicto es lo segundo).
        LastCompositionOwners = modulos;
        LastCompositionNote =
            $"planned={string.Join("+", s0)} · applied={string.Join("+", s3)} · " +
            $"mutations={mutaciones.Count}" +
            (mutaciones.Count > 0 ? $" [{string.Join(" · ", mutaciones)}]" : "") +
            $" · authority_conflict={(modulos > 1 ? "YES" : "no")}";

        return cells
            .Select(c => new PartViewCell(
                new ViewSpec(c.Name, ToComOrientation(c.Orientation), ToComStyle(c.Style), c.IsIso),
                c.CenterX, c.CenterY, c.CellW, c.CellH))
            .ToList();
    }

    /// <summary>🧭 99.6/100.1: la cadena de composición de la ÚLTIMA rejilla de pieza (planned →
    /// applied, mutaciones atribuidas por módulo y `authority_conflict`) — el instrumento del
    /// hallazgo «dos fuentes de verdad». La emite el builder como `[Composicion]`.</summary>
    internal static string? LastCompositionNote;

    /// <summary>100.1: nº de mutaciones de composición de la última rejilla (la métrica
    /// `composition_decision_mutations` de la 12ª entrega).</summary>
    internal static int LastCompositionMutations;

    /// <summary>100.2: nº de MÓDULOS distintos que mutaron la última composición
    /// (`composition_authority_owners`, 13ª entrega).</summary>
    internal static int LastCompositionOwners;

    // ── 🧭 100.4: snapshots de composición de la RUTA ESTRUCTURA/CONJUNTO (rejilla estándar) ──
    // Mismo instrumento que ComputePartGridCells pero para BuildStandardGridViews: cada etapa
    // que puede tocar la composición deja su foto (ortogonales, sin iso) y el builder de
    // estructura las cruza al final para atribuir mutaciones. SOLO observación: ninguna de
    // estas listas se consume para decidir nada.
    internal static List<string>? LastStdGridPlanned;        // s0: rejilla planificada completa
    internal static List<string>? LastStdGridAfterPolicy;    // s1: tras política/conocimiento (FilterAllowed)
    internal static List<string>? LastStdGridAfterSurvivors; // s1b: tras re-plan por supervivientes (poda persistida)
    internal static List<string>? LastStdGridAfterSections;  // s2: tras secciones (la A-A borra la Trasera)
    internal static List<string> LastStdGridSectionLabels = new(); // etiquetas de sección creadas
    internal static List<string> LastPrunedPreLayoutNames = new(); // vistas borradas por la poda previa (97ª)
    internal static List<string> LastPrunedLateNames = new();      // vistas borradas por la poda tardía (96ª)

    /// <summary>
    /// 🏛️ 100.5.5 (27ª entrega): la ruta de ESTRUCTURA/CONJUNTO al contrato de autoridad — el
    /// `ViewAuthorityEngine` decide la composición de la rejilla estándar con las señales de la
    /// ruta: **el Perfil deja de mutar (INFORMA como `ProfileAllowed` — la respuesta medida en
    /// la 100.4 a «¿por qué el Perfil tiene permiso para eliminar una vista?»: NO lo tiene)** y
    /// **la PodaTardia deja de borrar (PROPONE y el engine juzga con motivo)**. PARIDAD por
    /// construcción (la lección de la v1 de 100.5.3): sin Required en estructura —medido 100.4:
    /// nadie lo declara— la decisión coincide con el recorte del perfil y las celdas se
    /// CONSERVAN; se re-planifica solo si la decisión cambia el conjunto. ⚠️ El criterio POR
    /// NIVEL de la poda (96ª, decisión del usuario) se conserva: el veto de aristas exclusivas
    /// del engine ES el criterio de conjunto; en montaje manda la COTA y el dato de aristas se
    /// declara en el motivo sin vetar (vetarlo revertiría las podas E01-E03 medidas +3/+2/+3).
    /// La etapa Seccion queda FUERA de este contrato a propósito (declarada en la traza; su
    /// entrada al engine es trabajo futuro con su propia medida).
    /// ⚠️ OFF por defecto: conectar la vía cambia el decisor ⇒ su A/B con paridad esperada
    /// (Soportación 20/20 + canario 25/25 idénticos, gate R1 exacto) antes de adoptar.
    /// REVERT: false.
    /// ⚡ **ADOPTADO (05-08, orden del usuario, 28ª entrega)**: `=true` EN PRODUCCIÓN. Criterio
    /// completo: A/B de PARIDAD POSITIVA (Soportación B `20260804_130736` IDENTICAS 20/20 ·
    /// canario B `_131626` IDENTICAS 25/25, con `celdas=recorte(paridad)` y atribución
    /// `Autoridad −Superior` / `Autoridad/Poda −Trasera`) + la 100.5.5-R1 verificada antes
    /// (`mutations_after_resolution = 0`, gate R1 exit 0 en los números exactos de la adopción).
    /// Con esto el `ViewAuthorityEngine` decide DOS de las tres rutas —pieza y
    /// estructura/conjunto— y solo CHAPA (100.5.6) queda fuera del contrato. REVERT: false.
    /// </summary>
    public static bool EnableStructureCompositionAuthority = true;

    /// <summary>
    /// 🏛️ 100.5.6 (28ª entrega): la ruta de CHAPA al contrato — la ÚLTIMA de las tres. La
    /// clasificación (Flat/Bent/Complex) declara el **techo de ortogonales** y el **desarrollo
    /// GEMELO** de la escalada (el único mutador de esta ruta según el mapa 100.4:
    /// `Escalada +Desarrollo B`) deja de añadirse solo: se PROPONE al `ViewAuthorityEngine`,
    /// que lo acepta o lo rechaza con motivo. Así la regla «la chapa PLANA conserva UNA sola
    /// vista» (orden del usuario del 2026-07-10) pasa de ser un `if` en el ejecutor a ser un
    /// DATO declarado que el engine aplica y explica.
    /// ⚠️ OFF por defecto: cambia el decisor ⇒ su A/B antes de adoptar. REVERT: false.
    /// **Dos cosas distintas viven bajo este flag, y conviene no confundirlas al decidir**:
    /// 1. **El CONTRATO** (paridad medida): la chapa entra en el mismo régimen que pieza y
    ///    estructura. A/B `20260805_094031` vs `20260804_131626` — **IDENTICAS 25/25** · 0
    ///    POST-resolución · `Autoridad/Adicion +Desarrollo B` ×1 y «RECHAZADA por techo» ×3.
    /// 2. **EL TECHO 1 EN PLEGADA** (28ª, orden del usuario, implementado **SIN MEDIR** a
    ///    petición expresa): mata el desarrollo GEMELO como FIGURA conservándolo como SEÑAL.
    ///    Cambia la salida en las chapas plegadas que se saturan (en el canario, P008); su
    ///    medida llegó con la corrida de confirmación de la adopción.
    /// </summary>
    /// ✅ **A/B de PARIDAD POSITIVA (28ª, 05-08)**: B `20260805_094031` vs A `20260804_131626`
    /// (el canario con estructura ya ON, para aislar SOLO el cambio de chapa) — **IDENTICAS
    /// 25/25** · `Resumen_Corrida.csv` idéntico plano a plano · **0 POST-resolución** ·
    /// atribución `Autoridad/Adicion +Desarrollo B` ×1 (P008, la plegada que se satura) y
    /// «Adicion RECHAZADA: rompería el techo de 1 ortogonal» ×3 (las planas). El engine decide
    /// lo MISMO que el `if`, pero declarado.
    /// ⚡ **ADOPTADO (05-08, orden del usuario, 28ª entrega)**: `=true` EN PRODUCCIÓN. Con él
    /// **las TRES rutas quedan bajo contrato y se CIERRA el PROBLEMA 1** (autoridad de
    /// composición fragmentada): pieza (100.5.3+.4+R1) · estructura (100.5.5) · chapa (100.5.6).
    /// ⚠️ Adopta a la vez el **techo 1 en plegada** (el gemelo muerto como figura), que iba SIN
    /// A/B por orden expresa — la corrida de confirmación la mide de facto; su resultado, en
    /// HISTORIAL §28ª. REVERT: false.
    public static bool EnableSheetMetalCompositionAuthority = true;

    /// <summary>
    /// 🧭 **B3 (30ª entrega): `Required` POR EJE DE PLEGADO** — el resolutor del hueco que
    /// destapó P008 (PENDIENTES §1.7-bis): el motor da a una chapa `Bent` UNA sola ortogonal
    /// acotable (el Desarrollo) donde el delineante usa 3-4, porque falta la vista de la pieza
    /// PLEGADA — la que muestra los ÁNGULOS.
    /// Con ON: `BendViewSelector` (Core, testeado) lee el eje de cada pliegue en espacio de
    /// MODELO (las caras CILÍNDRICAS del cuerpo plegado, que `InventorFeatureReader` ya lee en
    /// producción desde la 83ª; punzonados filtrados por extensión ≤1,5×espesor) y exige la
    /// vista que mira A LO LARGO del eje mayoritario (Z→Top · Y→Front · X→Right — la regla de
    /// oficio de los taladros, aplicada al perfil del plegado; la ROLADA es el mismo caso: su
    /// cilindro manda y la vista muestra la curva). La vista entra como **`Required` al
    /// `ViewAuthorityEngine`** en la resolución de PLAN de la chapa (capacidad declarada
    /// `Desarrollo+Plegada`) — la vía de los taladros: un Required jamás se veta ni se suprime
    /// (caso 13 y 13-bis de la suite) — y el ejecutor la materializa acotable con el reparto de
    /// Complex. Con la Plegada compuesta, el techo rechaza el gemelo (B4 de rebote).
    /// Con OFF: el resolutor corre en DRY-RUN sobre toda Bent (Estadística `plegado_required` —
    /// la observación previa) y la salida es IDÉNTICA a producción.
    /// ⚠️ El diseño hereda el reparto de E03/S1.1 (28ª-29ª): las vistas plegadas SUBEN ocupación
    /// y pueden forzar crecimientos de hoja — y esos crecimientos son INFORMACIÓN, no ruido;
    /// `EnableScaleAwareGrow` (ya en producción) los permite. Encaja solo.
    /// ⚠️ OFF por defecto: cambia la salida ⇒ su A/B antes de adoptar (sujetos: canario — P004 ·
    /// P008 · P011, los 3 pares de chapa con hueco medido motor 1 vs humano 3·4·2 — y después
    /// Tolvas/Depósito, B2b). Gates: conservación de cotas · score · Document plano a plano de
    /// los pares · banco = 6 rojos declarados sin nuevos. REVERT: false.
    /// </summary>
    /// 📊 **A/B COMPLETA Y POSITIVA EN COMPORTAMIENTO (30ª, 06-08)** — B `20260806_091648` vs
    /// A `20260806_090107` (IDENTICAS a producción):
    /// · El resolutor decide en **5 de 7 Bent** (P002·P005·P008·P018·P023 — Front×2/Right×3,
    ///   votos unánimes; P004 sin cuerpo legible y P011 todo-punzonado quedan DECLARADOS: límite
    ///   del LECTOR, no del resolutor) y las 5 Plegadas se construyen acotables con
    ///   `required_preserved=YES · authority_conflict=no · mutations=0`.
    /// · **Document plano a plano (el juez): P002 56→61 · P008 62→78 (+16) · P018 55→61** — y
    ///   los 7 emparejados NO tocados, **+0 exactos** (efecto atribuido, cero salpicadura).
    /// · El precio, declarado: score P002 100→94 (3 cruces; a cambio cobertura 1/6→6/6 con el
    ///   Ø1000 de la rolada POR FIN acotado) · P008 96→92 con **Layout 96→82** — su escalada
    ///   A3→A0 va por CONFLICTOS (2·1·1, el umbral hipersensible de S2, no la válvula S1.1) y
    ///   deja una cota fuera de hoja ⇒ **S2 tiene sujeto vivo**. Banco: 6 rojos declarados
    ///   **+ P002 nuevo** (precio de información, mismo patrón que P014 en la 27ª).
    /// ⚡ **ADOPTADO (06-08, orden del usuario, 30ª entrega)**: `=true` EN PRODUCCIÓN — el
    /// sistema normal es *Bent con `Required` de plegado siempre activo*; el brazo B de la A/B
    /// (`20260806_091648`) pasa a ser el comportamiento vigente. Precio declarado y asumido en
    /// la orden: banco con **P002 como 7º rojo declarado** (94 vs 100 — información sobre
    /// score, mismo patrón que P014 en la 27ª). `plegado_required_decisor` se CONSERVA para
    /// contar en producción cuántas veces decide B3. Los frentes que quedan (B3.1 lector ·
    /// S2 precio de P008) son trabajo futuro gateado, no de esta adopción. REVERT: false.
    public static bool EnableBendRequiredViews = true;

    // 100.5.6: la línea `[ViewAuthority]` de la ruta de chapa (marca la vía para la traza).
    internal static string? LastChapaAuthorityNote;

    /// <summary>
    /// 🏛️ **S1 del SHEETPLAN (100.6, 28ª)** — *«decidir el tamaño de hoja DESPUÉS de cerrar la
    /// composición»*. El mapa `[HojaPlan]` destapó que el peldaño de vistas (con la SUPRESIÓN
    /// INFORMADA dentro) solo corre cuando el plano YA CABE: por eso en 4 de los 6 planos de
    /// Soportación que crecen la secuencia es `crece→kA2 … → peldaño:vistas` — **la hoja crece
    /// antes de que se quite la vista**. Con S1, al no caber se cierra la composición UNA vez, se
    /// repite en el MISMO tamaño y solo si sigue sin caber se crece.
    /// **No cambia ningún criterio** — ni el de supresión, ni el umbral de «no cabe», ni la
    /// elección inicial de hoja: cambia el ORDEN, que es lo que el hallazgo señala.
    /// ⚠️ OFF por defecto: cambia la salida ⇒ su A/B (PLAN_SHEETPLAN §1; primer sujeto
    /// Soportación, A = `20260805_101159`; los tres números: Document · Layout · altura de texto).
    /// REVERT: false.
    /// </summary>
    /// ⚠️ **MATIZ QUE APORTÓ E03 (28ª, tras adoptarlo)**: evitar un crecimiento **no siempre es
    /// bueno**. En E03 (ruta de estructura, con la poda previa) el crecimiento a A2 era lo que
    /// permitía **re-escalar de 1:20 a 1:10**, y evitarlo costó **Document 90→85**: el plano se
    /// quedó a la mitad de tamaño (ocupación 4,5 % contra el 28 % del humano). ⇒ **S1 solo debe
    /// evitar crecimientos por RUIDO; los crecimientos por INFORMACIÓN (los que ganan escala, o
    /// los que B3 provocará con las vistas plegadas) deben PERMITIRSE.**
    /// 🔴 **VALIDACIÓN INCOMPLETA, declarada**: la A/B de S1 se cerró con el score plano a plano
    /// (idéntico) y el gate R1 **agregado** (Doc 70 −0), pero **NO con el Document plano a plano**
    /// — el brazo A `20260805_101159` no tiene `.decisions.json`, así que el Document de
    /// `Placa Riostra` (el plano que S1 dejó sin crecer) **nunca se comparó**. Y en esta misma
    /// sesión se demostró que el eje agregado esconde un −5 de un plano. **Pendiente prioritario**:
    /// extraer decisiones de `_101159` y comparar ese plano (PENDIENTES §1.7).
    /// ⚡ **ADOPTADO (05-08, 28ª — criterio de adopción fijado por el usuario por adelantado:
    /// «si mejora o se mantiene → adoptar S1»; la condición se cumplió)**. A/B en Soportación,
    /// B `20260805_104032` vs A `20260805_101159`: **score IDÉNTICO 20/20** · **gate R1 exit 0**
    /// (Document 70 −0 · Layout 84 +2 · Drafting 88 +1) · S1 actuó en 4 planos y **ahorró un
    /// crecimiento de hoja** (6 escaladas → 5): *Placa Riostra* se queda en **A3 con texto
    /// 3,5 mm** donde antes subía a **A2 con 5,0 mm**. Mismo plano, hoja menor, texto menor.
    /// REVERT: false.
    public static bool EnableComposeBeforeGrow = true;

    /// <summary>
    /// 🏛️ S1.1 del SheetPlan (29ª, orden del usuario tras el cierre de S0): **S1 solo debe
    /// evitar crecimientos por RUIDO — si la hoja mayor RE-ESCALA el dibujo, el crecimiento es
    /// INFORMACIÓN y S1 le cede el paso.**
    /// El hallazgo que lo exige (S0): la validación de S1 se cerró plano a plano en esta sesión
    /// (los 10 emparejados IDÉNTICOS +0) **pero el único plano que S1 tocó — `Placa Riostra` —
    /// está FUERA de la cobertura del comparador** (Soportación 10/20), y su fingerprint entre
    /// brazos (A `20260805_101159` vs B `_104032`) mostró el patrón E03 EXACTO: misma
    /// composición (Lateral+Superior+iso, 8 cotas) pero **escala modal 0,5 (1:2) en A2 contra
    /// 0,2 (1:5) en A3** — las vistas iban REDUCIDAS por celda y el crecimiento evitado
    /// compraba 2,5× de escala. Y el matiz de diseño: el disparador de ese crecimiento era el
    /// caso «hipersensible» de S2 (0 conflictos · 1 cota al borde) ⇒ **ruido e información no
    /// se separan por el DISPARADOR sino por el RESULTADO** (¿re-escala el dibujo al crecer?).
    /// El criterio (Core, testeado — `SheetEscalationPlanner.GrowthBuysScale`): hay ganancia si
    /// la escala predicha de la hoja mayor (bruta actual × razón de lado, normalizada) es un
    /// peldaño estándar ESTRICTAMENTE superior a la escala EFECTIVA de las vistas
    /// (`view.Scale` post-reducción, moda por peldaño más cercano — la nominal del bucle miente
    /// justo en el caso que importa). Sin señal o COM hostil ⇒ S1 actúa como hoy (conservador).
    /// ⚠️ **El MOMENTO de evaluar es parte del diseño, y está medido (2 corridas de la 29ª)**:
    /// pre-composición las vistas están a medio comprimir (0,315·0,332 — el punto medio
    /// geométrico entre peldaños) y el veredicto es un cara o cruz; por eso la válvula se evalúa
    /// **tras el repeat de S1, con la composición cerrada y las escalas ASENTADAS** (ahí Placa
    /// Riostra está a 0,2 contra la predicha 0,5 y el criterio decide sin ambigüedad). De paso,
    /// la normalización protege del falso «cede» del plano a 1:50 (bruta×√2 no cruza peldaño:
    /// crecer no re-escalaría porque el builder solo dibuja a escalas normalizadas).
    /// ⚡ **ADOPTADO (05-08, 29ª — orden del usuario tras la A/B POSITIVA de 5 corridas)**.
    /// B″ `20260805_133028` vs producción `_104032`: la válvula dispara **1 de 7** evaluaciones
    /// — solo `Placa Riostra` (`S1 → cabe COMPRIMIDO 1:5 → cede → crece→kA2`, fingerprint final
    /// = brazo A EXACTO: modal 0,5 · ocupación 4,391) · rechaza el cruce marginal 1:25→1:20 ·
    /// **score idéntico 20/20** · **Behaviour plano a plano +0 en los 10 emparejados** ·
    /// **gate R1 exit 0 con los números exactos** (Doc 70 −0 · Lay 84 +2 · Draft 88 +1).
    /// REVERT: false (S1 tal y como se adoptó en la 28ª, comportamiento EXACTO).
    /// </summary>
    public static bool EnableScaleAwareGrow = true;

    /// <summary>
    /// 🛑 **S3 del SheetPlan (30ª): la escalada PARA cuando crecer no ALIVIA.**
    /// El criterio y su porqué viven en `SheetEscalationPlanner.GrowthRelievedPressure`; aquí
    /// solo se ejecuta. Medido por la traza `[S2]` (18 crecimientos, 2 proyectos): **11 de 18
    /// son conflictos DUROS** y en los casos caros el crecimiento **no reduce** la presión que
    /// lo motivó — P008 va 15764 → 23146 → 19923 por A2→A1→A0 (el primer salto la EMPEORA) y
    /// el plano de las `1800 mm` va 12037 → 11603 → 16283. Son pipelines completos contra un
    /// problema que la hoja no arregla: una cota cuya GEOMETRÍA dibujada no cabe no entra por
    /// agrandar la hoja.
    /// **Qué hace con ON**: al crecer se recuerda la presión (coste máximo + recuento); en la
    /// vuelta siguiente, si sigue sin caber Y la presión NO bajó por ninguna de las dos vías,
    /// se DETIENE la escalada y el plano se queda en la hoja actual. Con OFF, nada cambia.
    /// ⚠️ **No toca S1.1**: aquella rama (crecer porque compra ESCALA) se evalúa antes y aparte
    /// — S3 solo frena la escalada que ya demostró no aliviar nada. Y la traza `[S3]` se emite
    /// SIEMPRE que se evalúa (la lección de la 29ª: un «no dispara» sin traza es indistinguible
    /// de un «no se evaluó»).
    /// ⚠️ OFF por defecto: cambia la salida ⇒ su A/B antes de adoptar. Sujetos MEDIDOS: canario
    /// (P008 A3→A0 y el plano de las `1800 mm`) y Soportación. Gates: nº de crecimientos
    /// ahorrados · score plano a plano · **Document de los pares** (¿el plano parado documenta
    /// peor?) · banco = los 7 rojos declarados. REVERT: false.
    /// </summary>
    // ⛔ A/B CORRIDA Y **NEGATIVA** (30ª, B `20260806_133359` vs A `_125915`): el criterio
    // funciona exactamente como se diseñó —P008 para en A2 y P011 en A1, 3 crecimientos
    // ahorrados de 14, aislamiento perfecto (23/25 planos idénticos)— y **aun así REGRESA en
    // el eje que decide**: `Document P008 78→69 · P011 80→78`, los otros 8 emparejados +0.
    // El score SUBE (P008 92→96) mientras el Behaviour BAJA: la firma exacta del daño ya
    // conocida (100.5.3-v1, 28ª). La causa estaba escrita ANTES de medir: el destino A0 de
    // P008 era CORRECTO (los números del humano: ocupación 18,2 vs 16,6 · escala 0,5 = 0,5)
    // y parar en seco cambia el DESTINO, cuando lo que sobraba era el CAMINO.
    // ⇒ **Queda en false.** Lo que sobrevive es la OBSERVACIÓN (la traza `[S3]`, que sí
    // localiza las escaladas que no convergen) y una dirección de rediseño con dato:
    // **S3 debería SALTAR, no PARAR** — si la escalada no va a converger, ir directo a la
    // hoja final en UNA vuelta (la maquinaria existe: «SALTO DE ESCALADA: la densidad
    // predicha condena N tamaños intermedios»), conservando el destino y ahorrando los
    // pipelines. Detalle: HISTORIAL §30.11 · ARQUITECTURA §30.5.
    public static bool EnableGrowthStopsWhenNoRelief = false;

    /// <summary>
    /// 🎯 **S3-v2 (31ª): SALTAR, NO PARAR.** Misma señal que S3-v1 —«el crecimiento anterior no
    /// ALIVIÓ a la cota culpable»— y conclusión opuesta sobre qué hacer con ella.
    ///
    /// **Por qué v1 se descartó**: paraba en seco, y eso **cambia el DESTINO**. La A/B lo midió:
    /// P008 acababa en A2 con `Document 78→69`, cuando su A0 era CORRECTO (los números del
    /// humano: ocupación 18,2 vs 16,6 · escala 0,5 = 0,5). Lo que sobraba no era el destino sino
    /// **el CAMINO** — tres pipelines para llegar a un A0 previsible.
    ///
    /// **Qué hace v2**: si la culpable no se alivió, la escalada gradual ya demostró que no
    /// converge ⇒ en vez de frenar, **va directa a la hoja mayor en UNA vuelta**. No es mecanismo
    /// nuevo: el bucle ya salta por DENSIDAD predicha (`SheetEscalationPlanner.PlanRungs` y su
    /// traza *«SALTO DE ESCALADA»*); v2 añade una segunda razón para saltar — la
    /// **no-convergencia MEDIDA**, no solo la densidad estimada.
    ///
    /// **La predicción, escrita ANTES de medir** (de las trazas `[S3]` ya leídas):
    /// · **P008**: A3→A2→A1→A0 (3 vueltas) ⇒ A3→A2, no alivia, **salta a A0** (2 vueltas) = **1
    ///   pipeline ahorrado**, mismo destino · **P011**: alivia en el primer salto ⇒ 0 ahorro ·
    /// · **estructura E01**: sus 3 saltos ALIVIAN ⇒ **intacta**.
    /// ⇒ **El gate es IDENTIDAD DE SALIDA con una vuelta menos**: mismo A0 ⇒ mismo `Document`,
    /// mismo score. **Si la salida cambia, el peldaño intermedio hacía trabajo y la premisa cae.**
    /// Es un gate MÁS exigente que el de v1, y el ahorro es modesto y declarado por adelantado
    /// (1 pipeline en el canario): la comparación honesta no es «1 contra los 3 de v1», porque
    /// aquellos 3 se pagaban con el destino.
    ///
    /// ⚠️ **No cubre P021** (escala A3→A0 sin recibir un voto: en A2 cabía y el salto por ESCALA
    /// de S1.1 borra la memoria de la culpable) — límite heredado de v1, no resuelto aquí.
    /// ⚠️ OFF por defecto: cambia el CAMINO ⇒ su A/B. REVERT: false.
    /// </summary>
    /// ✅ **A/B CORRIDA Y POSITIVA (31ª): B `20260807_114249` vs A `_111536`** — la primera
    /// positiva de este frente, y cumple su gate EXACTO:
    /// · **`Resumen_Corrida` IDÉNTICO plano a plano** (score · errores · warnings) ✅
    /// · **P008 conserva su destino A0** con **una vuelta menos**: `crece→kA2 → S3-salta-a-kA0 →
    ///   crece→kA0` (2) contra `kA2 → kA1 → kA0` (3) ✅
    /// · **crecimientos 14 → 13** · **1 salto**, exactamente el plano predicho ✅
    /// · estructura E01 intacta (sus 3 saltos alivian) · P011 intacto ✅
    /// ⇒ **mismo plano, un pipeline menos.** Donde v1 cambiaba el destino y pagaba
    /// `Document 78→69`, v2 no lo toca: por construcción solo puede ADELANTARLO.
    /// ⚠️ **Ahorro modesto y declarado por adelantado**: 1 pipeline en 25 planos. La comparación
    /// honesta NO es «1 contra los 3 de v1» — aquellos se pagaban con el destino.
    /// ⚠️ Sigue sin cubrir **P021** (S1.1 borra la memoria en su salto por escala).
    /// ⚡ **ADOPTADO (31ª, 07-08, orden del usuario)** — `true` EN PRODUCCIÓN. El razonamiento
    /// de la orden, que vale más que el ahorro: *«la escalada no converge era señal CORRECTA;
    /// parar era acción INCORRECTA; saltar es acción correcta»*. v1 y v2 comparten señal y se
    /// diferencian solo en qué hacen con ella — y por eso una salió negativa y la otra positiva.
    /// Respeta la semántica de «crecer hasta converger», la separación señal/acción y la regla
    /// de no cambiar el destino salvo decisión explícita. REVERT: false.
    public static bool EnableGrowthJumpsWhenNoRelief = true;

    // ── 🧭 100.6.1 (28ª): la traza de la DECISIÓN DE HOJA (elegida → peldaños → aplicada).
    // El primer paso del SheetPlan según su propio gate de 6 preguntas: la 4 («¿existe otro
    // decisor?») sale SÍ, así que se CONSOLIDA EN OBSERVACIÓN antes de crear un decisor nuevo.
    // SOLO observación: nadie las consume para decidir.
    internal static List<string> LastSheetPlanSteps = new();
    internal static string? LastSheetPlanNote;

    // 100.5.5: la línea `[ViewAuthority]` de la rejilla estándar y el conjunto RESUELTO (marca
    // la vía para que la traza [Composicion] atribuya al engine y vigile POST-resolución).
    internal static string? LastStdGridAuthorityNote;
    internal static List<string>? LastStdGridAuthorityResolved;
    // 100.5.5: podas tardías ACEPTADAS por el engine (para atribuir `Autoridad/Poda −X`).
    internal static List<string> LastAuthorityJudgedPrunes = new();
    // 100.5.5: contexto de la última decisión de poda (DecideMuteViews) — datos para las señales.
    internal static List<string>? LastMuteDecisionOrthos;
    internal static Dictionary<string, int>? LastMuteDecisionCotas;
    internal static Dictionary<string, int>? LastMuteDecisionPropias;

    /// <summary>
    /// 🏛️ 100.3 (14ª entrega): «ViewPlan como autoridad de RESOLUCIÓN de requisitos de
    /// composición» — todavía NO autoridad única (faltan las rutas de chapa y estructura por el
    /// mismo punto). Con ON, `ViewPlanner.Resolve` arbitra Required (taladros) vs Preferred
    /// (receta) UNA vez con motivo, y el Required que la receta recortaría se conserva AÑADIENDO.
    /// Apagado hasta su A/B (Soportación: las 5 piezas del conflicto medido en la 100.2; criterio
    /// required_preserved=YES · preferred_applied=YES · 0 mutaciones posteriores · gate R1).
    /// </summary>
    /// 📊 **A/B 100.3-A COMPLETA Y POSITIVA** (B `20260803_130913` vs base `_125543` + gate):
    /// el árbitro actuó EXACTO en las 5 piezas del conflicto (`ViewPlan +Superior`), receta viva
    /// en las 12 (`preferred_applied=YES`), resolución explicable por vista, y **gate R1 OK —
    /// 80·70·87·82, la línea base exacta** (la sustitución de la 98ª suspendió este mismo gate
    /// con Doc −2/−17). Fijacion 80: Documento 85→85 CON la vista Required añadida — lo que el
    /// parche compraba a −17, el árbitro lo consigue gratis. TODOS los criterios de la 14ª
    /// entrega cumplidos. OFF a la espera de la ORDEN de adopción (disciplina P1.b).
    /// ✅ Check 2 de la adopción CUMPLIDO (corrida `20260803_142824` vs `_134224`): con el flag
    /// ON y SIN receta el árbitro es INERTE — 25/25 scores idénticos, 0 mutaciones `ViewPlan +`,
    /// resolución explicable en P100/P014 (`required_preserved=YES · conflicts_resolved=0`).
    /// ⚡ **ADOPTADO (03-08, orden del usuario tras su inspección visual de las 5 piezas de
    /// `_130913`)**: «la Superior aporta y debe estar — es Required por geometría; el árbitro
    /// hizo lo correcto añadiéndola». Su segundo veredicto —la Frontal SOBRA (el humano compone
    /// Right+Top)— NO es tarea del árbitro: es la propuesta de supresión que juzga el
    /// `ViewAuthorityEngine` (100.5.3, `EnableCompositionAuthority`). REVERT: false.
    internal static bool EnableViewPlanArbitration = true;

    /// <summary>100.3: la señal Required que consume SOLO el árbitro — separada de
    /// `RequiredHoleView` a propósito para que la A/B del arbitraje no reactive de rebote la
    /// atribución del Ø (`MatchesHoleView`), que tiene su propia medición pendiente.</summary>
    internal static Core.Layout.PlannedViewOrientation? ArbitrationRequiredView;

    /// <summary>
    /// 🏛️ 100.5.3 (19ª entrega): la ruta de PIEZA compone vía `ViewAuthorityEngine` — TODAS las
    /// señales (receta=Preferred · taladros=Required · propuestas de supresión post-cotas
    /// juzgadas contra la información exclusiva · suelo 2, el veredicto visual del usuario: la
    /// composición humana de Fijacion 80 es de DOS vistas) entran una vez y la decisión sale
    /// explicada. Los mutadores históricos (árbitro suelto, reposición de taladros, E9) quedan
    /// FUERA de esta vía: sus señales entran al engine, ellos no tocan nada.
    /// ⚠️ OFF por defecto: cambia la composición ⇒ su A/B en Soportación con gate R1 (protocolo
    /// de la casa). REVERT: false.
    /// </summary>
    /// ⛔ **A/B NEGATIVA Y REVERTIDA (03-08, Soportación `20260803_153130` vs `_152139`)**: gate
    /// R1 exit 3 — Document 70→69, Layout 82→80 (score +4 neto: el patrón score-sube-Behaviour-
    /// baja). La parte del ENGINE es correcta (las 5 piezas del árbitro IDÉNTICAS al brazo A ·
    /// 0 mutaciones POST-resolución · required preserved 5/5); lo que regresa es la
    /// RE-PLANIFICACIÓN de rejilla para las piezas recortadas por receta (12) — el brazo A
    /// FILTRA dejando las celdas originales, esta vía re-repartía la hoja (3 planos cambiaron:
    /// +4/+2/−2). ⭐ Aprendizaje: el REPARTO de la hoja es una decisión de SheetPlan (100.6) —
    /// conectar la autoridad de composición NO debe cambiar el layout de rebote. Re-prueba:
    /// cuando la vía conserve las celdas del recorte (paridad geométrica con el filtro) o cuando
    /// el SheetPlan exista y decida el reparto A PROPÓSITO. La propuesta post-cotas nunca
    /// disparó (0 vistas mudas por ancla: la Frontal LLEVA cotas ⇒ suprimirla exige REASIGNAR —
    /// DimensionPlan, paso 10). REVERT: false.
    /// ✅ **RE-PRUEBA CON PARIDAD GEOMÉTRICA POSITIVA (21ª-bis, 04-08)** — B `20260804_104618`
    /// vs A′ `_103744`: **20/20 scores idénticos · gate R1 = línea base EXACTA (80·70·87·82) ·
    /// 0 mutaciones post-resolución** · celdas=recorte donde el conjunto no cambia y re-plan
    /// solo al añadir Required (lo mismo que el árbitro adoptado). La v1 falló por re-planificar
    /// siempre (gate exit 3); con paridad, la vía decide TODO sin cambiar NADA. **OFF a la
    /// espera de la ORDEN de adopción del usuario** (disciplina P1.b) — al adoptarla, el
    /// ViewAuthorityEngine pasa a ser el punto único de decisión de la ruta de pieza.
    /// ⚡ **ADOPTADO (04-08, orden del usuario, 27ª entrega)**: `=true` EN PRODUCCIÓN — el
    /// ViewAuthorityEngine es el punto único de decisión de la ruta de pieza, con el criterio
    /// completo de la re-prueba (paridad 20/20 · gate R1 exacto · 0 post-resolución) y
    /// corrida de confirmación tras la adopción. REVERT: false.
    public static bool EnableCompositionAuthority = true;

    /// <summary>100.5.3: PROPUESTAS de supresión del peldaño post-cotas (vistas con 0 cotas por
    /// ancla). El engine las juzga — puede rechazarlas — en la vuelta siguiente. null = sin
    /// propuestas (primera vuelta o plano sin mudas).</summary>
    internal static HashSet<string>? PartAuthorityProposals;

    /// <summary>100.5.3: información EXCLUSIVA por vista (aristas que solo esa vista enseña),
    /// medida del snapshot — el juez de las propuestas (la señal de F5).</summary>
    internal static Dictionary<string, int>? PartAuthorityExclusiveInfo;

    /// <summary>100.5.3: la línea `[ViewAuthority] planned→resolved` de la última rejilla.</summary>
    internal static string? LastAuthorityNote;

    /// <summary>
    /// 🧪 100.5.4-EJECUCIÓN (23ª entrega): SUPRESIÓN INFORMADA — el primer cambio real de
    /// salida del nuevo régimen. El peldaño post-cotas del builder decide UNA vista suprimible
    /// (veredicto del DimensionPlanner + TODAS sus cotas con destino) y esta vía la excluye de
    /// la rejilla re-planificando para las supervivientes; la vuelta se repite y las cotas se
    /// RE-PRODUCEN sobre ellas (el arranque mínimo ya midió que re-producir con menos vistas
    /// GANA en pieza). A PROPÓSITO independiente del `EnableCompositionAuthority` (la orden:
    /// no mezclar la adopción del authority con este experimento).
    /// ⚠️ OFF por defecto: cambia la salida ⇒ su A/B con el GATE DE CONSERVACIÓN primero
    /// (cotas antes = después, 0 perdidas — si falla, B falla aunque el score suba) y después
    /// R1/banco. REVERT: false.
    /// </summary>
    /// ⛔ **A/B 100.5.4 (04-08, B `20260804_113352` vs A `_111248`): REVERTIDA por el gate R1
    /// (Document 70→68, exit 3) — CON EL MECANISMO VALIDADO AL 100 %**: 5 supresiones decididas
    /// (todas 'Frontal', todas con destinos completos) · **GATE DE CONSERVACIÓN OK 5/5** (0
    /// cotas perdidas; 2 piezas ganan 1) · Fijacion 80 quedó FÍSICAMENTE en Lateral+Superior
    /// (la composición humana) con score 94→96, global 91→95 (umbral cumplido), layout 78→96.
    /// ⭐ EL ENIGMA que bloquea la re-prueba: su eje documento cayó **85→68 — los MISMOS números
    /// que la A/B negativa de la 98ª — con la composición que el humano USA (Right+Top)**: el
    /// juez del eje documento penaliza algo de esta composición que hay que entender ANTES de
    /// re-medir (¿qué compara el fingerprint ahí?). No se re-prueba sin ese análisis: ajustar el
    /// cambio a un juez sin entender es el anti-patrón de la casa. REVERT: false.
    /// ✅✅ **A/B 26ª POSITIVA — EL PAQUETE COMPLETO CUMPLE TODOS LOS GATES** (B
    /// `20260804_120709` vs base): con la guardia de rollback del detalle vacío, **gate R1
    /// PASA (Doc 70 −0 · Lay +2 · Draft +1 · Beh +1)** · integridad de detalles OK (2
    /// rollbacks, 0 MUDA-DETALLE, 1 detalle legítimo conservado) · conservación 5/5 ·
    /// **Fijacion 80: documento 85 RECUPERADO, global 96 % (el mejor plano del comparador),
    /// layout 96, composición Lateral+Superior con DetailCount=0** · 19/20 idénticos al brazo
    /// anterior (solo mejoran las 2 piezas del rollback). OFF por disciplina P1.b: **la ORDEN
    /// de adopción del paquete (supresión + rollback) es del usuario** — el criterio técnico
    /// está COMPLETO por primera vez para un cambio de composición ejecutable. REVERT: false.
    /// ⚡ **ADOPTADO (04-08, orden del usuario, 27ª entrega)**: `=true` EN PRODUCCIÓN como
    /// PAQUETE con `EnableEmptyDetailRollback` (la A/B positiva midió los dos juntos; no se
    /// enciende uno sin el otro), con corrida de confirmación tras la adopción. REVERT: false.
    public static bool EnableInformedViewSuppression = true;

    /// <summary>100.5.4: la(s) vista(s) suprimida(s) por decisión informada (por plano; la fija
    /// el peldaño del builder y la consume la rejilla en cada vuelta posterior).</summary>
    internal static HashSet<string>? PartSuppressedViews;

    /// <summary>100.3: la resolución del árbitro de la última rejilla (decision · reasons ·
    /// required_preserved · preferred_applied) — la emite el builder como `[ViewPlan] resolución`.</summary>
    internal static string? LastArbitrationNote;

    /// <summary>Builder de vistas del plano de fabricación (ver <see cref="ComputePartGridCells"/>)
    /// como <see cref="BuildViewsDelegate"/>: isométrica garantizada arriba a la derecha y las
    /// ortogonales repartidas en el espacio restante. Mismo contrato que
    /// <see cref="BuildStandardGridViews"/> (acotables = ortogonales; todas incluye la iso).</summary>
    /// <summary>Reutilización de vistas entre vueltas de la escalada (plan v3 punto 3): en vez
    /// de borrar y recrear con <c>AddBaseView</c> (de lo más caro del COM), la vuelta siguiente
    /// REESCALA y RECOLOCA las vistas existentes emparejándolas por nombre. Solo aplica al
    /// layout <see cref="ViewLayoutKind.PartGrid"/>: las chapas mutan su set de vistas (gemela,
    /// reintento) y las estructuras resuelven en una vuelta. Con false, comportamiento previo.
    /// `static readonly` (no const) a propósito, como los demás interruptores.</summary>
    public static readonly bool EnableViewReuseOnEscalation = true;

    public static (DrawingView[] DimensionableViews, DrawingView[] AllViews) BuildPartGridViews(
        Application inventorApp, Sheet sheet, _Document modelDocument, double orthoScale, double isoScale, Action<string> log,
        double? tableTopY = null)
    {
        var geometry = inventorApp.TransientGeometry;

        var viewCells  = new List<(DrawingView View, double HalfCellW, double HalfCellH)>();
        var allViews   = new List<DrawingView>();
        var orthoViews = new List<DrawingView>();

        // Vistas base supervivientes de la vuelta anterior de la escalada (punto 3): se
        // emparejan por nombre para reescalarlas/recolocarlas en vez de recrearlas. Las de
        // detalle no entran (las borra DeleteStaleDetailViews antes de llegar aquí).
        var existingByName = new Dictionary<string, DrawingView>();
        if (EnableViewReuseOnEscalation)
        {
            try
            {
                foreach (DrawingView v in sheet.DrawingViews)
                {
                    try
                    {
                        if (v.ViewType != DrawingViewTypeEnum.kDetailDrawingViewType && v.Name is string name)
                            existingByName[name] = v;
                    }
                    catch { }
                }
            }
            catch { }
        }

        var reused = 0;
        foreach (var cell in ComputePartGridCells(sheet.Border.RangeBox, tableTopY))
        {
            var targetScale = cell.Spec.IsIso ? isoScale : orthoScale;

            DrawingView? view = null;
            if (existingByName.TryGetValue(cell.Spec.Name, out var survivor))
            {
                // Reescalar + recolocar produce el mismo estado que recrear (mismo modelo,
                // orientación, estilo, escala y centro). Ante CUALQUIER fallo, se borra y se
                // recrea — el fallback garantiza el comportamiento de siempre.
                try
                {
                    survivor.Scale = targetScale;
                    survivor.Position = geometry.CreatePoint2d(cell.CenterX, cell.CenterY);
                    view = survivor;
                    reused++;
                }
                catch (Exception ex)
                {
                    log($"[DrawingLayout] '{cell.Spec.Name}': no se pudo reutilizar ({ex.Message}) — se recrea.");
                    try { survivor.Delete(); } catch { }
                }
                existingByName.Remove(cell.Spec.Name);
            }

            view ??= sheet.DrawingViews.AddBaseView(
                modelDocument,
                geometry.CreatePoint2d(cell.CenterX, cell.CenterY),
                targetScale,
                cell.Spec.Orientation,
                cell.Spec.Style);
            view.Name = cell.Spec.Name;

            viewCells.Add((view, cell.CellW / 2.0, cell.CellH / 2.0));
            allViews.Add(view);
            if (!cell.Spec.IsIso)
                orthoViews.Add(view);
        }

        if (reused > 0)
            log($"[DrawingLayout] {reused} vista(s) reutilizadas de la vuelta anterior (reescaladas y recolocadas, sin AddBaseView).");

        // Supervivientes sin celda (no debería haberlos en PartGrid): fuera, nunca duplicados.
        foreach (var leftover in existingByName.Values)
            try { leftover.Delete(); } catch { }

        // ── DELTA-3 (93ª-sexies): SECCIÓN en el plano de PIEZA ──────────────────────────────
        // La receta v1 prescribía «3 vistas» y el motor las rellenaba con 3 ortogonales, cuando
        // el delineante pone 2 orto + 1 SECCIÓN (medido: Soportación, documento 73→62). Aquí se
        // cierra: la sección se crea SOLO si coinciden las dos señales independientes —
        // la receta de la familia la prescribe Y el modelo tiene geometría interior (P3b).
        // Ocupa la celda de la TRASERA, la vista que el oficio sacrifica primero.
        if (Core.VirtualDrafter.PolicyConsumptionGate.PartSectionPrescribed())
        {
            var celdas = ComputePartGridCells(sheet.Border.RangeBox, tableTopY);
            var seccionPlan = SectionPlanner.Plan(
                celdas.Select(c => new PlannedViewCell(
                    c.Spec.Name, PlannedViewOrientation.Front, PlannedViewStyle.HiddenLineRemoved,
                    c.Spec.IsIso, c.CenterX, c.CenterY, c.CellW, c.CellH)).ToList(),
                new ProfileSectionConfig(EnableSections: true, MaxSections: 1));

            foreach (var section in seccionPlan)
            {
                var source = allViews.FirstOrDefault(v => SafeName(v) == section.SourceViewName);
                if (source == null) continue;

                // La celda de la sección es la de la Trasera: fuera la vista antes de crearla.
                var trasera = allViews.FirstOrDefault(v => SafeName(v) == "Trasera");
                if (trasera != null)
                {
                    try { trasera.Delete(); } catch { }
                    allViews.Remove(trasera);
                    orthoViews.Remove(trasera);
                }

                if (TryAddSectionView(inventorApp, sheet, source, section, orthoScale, log)
                    is DrawingView creada)
                {
                    allViews.Add(creada);
                    orthoViews.Add(creada);   // la sección SE ACOTA (es vista de fabricación)
                    log($"[DrawingLayout] SECCIÓN {section.Label}-{section.Label} creada en el plano de PIEZA " +
                        "(receta del delineante + geometría interior del modelo).");
                }
            }
        }

        AdjustScalesToFit(viewCells, log);

        return (orthoViews.ToArray(), allViews.ToArray());
    }

    private static string SafeName(DrawingView view)
    {
        try { return view.Name ?? ""; } catch { return ""; }
    }

    public static double ComputeScale(
        double availableWidthCm, double availableHeightCm,
        InventorComponentInfo component, bool isoView)
    {
        var maxDimensionMm = Math.Max(component.LengthMm,
                             Math.Max(component.WidthMm, component.HeightMm));

        if (maxDimensionMm <= 0) return 1.0;

        var maxDimensionCm = maxDimensionMm / 10.0;

        if (isoView) maxDimensionCm *= IsoSafetyFactor;

        var availableCm = Math.Min(availableWidthCm, availableHeightCm) * FillFraction;
        var rawScale    = availableCm / maxDimensionCm * ViewScaleBoost;

        return Math.Max(0.001, Math.Floor(rawScale * 1000) / 1000);
    }

    /// <summary>
    /// Tras crear las vistas, comprueba individualmente si cada una desborda su celda y si
    /// algún par se solapa directamente. Solo reduce la escala de las vistas afectadas.
    /// </summary>
    public static void AdjustScalesToFit(
        List<(DrawingView View, double HalfCellW, double HalfCellH)> viewCells, Action<string> log)
    {
        const int    maxIter     = 6;
        const double minGapCm    = 1.0;
        const double safetyExtra = 0.97;

        for (var iter = 0; iter < maxIter; iter++)
        {
            var adjusted = false;

            foreach (var (view, halfCellW, halfCellH) in viewCells)
            {
                try
                {
                    var maxW = halfCellW * 2.0;
                    var maxH = halfCellH * 2.0;
                    if (maxW <= 0 || maxH <= 0) continue;

                    var shrink = 1.0;
                    if (view.Width  > maxW) shrink = Math.Min(shrink, maxW / view.Width);
                    if (view.Height > maxH) shrink = Math.Min(shrink, maxH / view.Height);

                    if (shrink < 0.99)
                    {
                        view.Scale *= shrink * safetyExtra;
                        adjusted = true;
                        log($"[DrawingLayout] '{view.Name}': reducida ({view.Width:F1}×{view.Height:F1} cm > celda {maxW:F1}×{maxH:F1} cm)");
                    }
                }
                catch { }
            }

            for (var i = 0; i < viewCells.Count; i++)
            for (var j = i + 1; j < viewCells.Count; j++)
            {
                try
                {
                    var va = viewCells[i].View;
                    var vb = viewCells[j].View;
                    if (!ViewsOverlap(va, vb)) continue;

                    var overlapX = Math.Min(va.Left + va.Width, vb.Left + vb.Width)
                                 - Math.Max(va.Left, vb.Left);
                    var overlapY = Math.Min(va.Top, vb.Top)
                                 - Math.Max(va.Top - va.Height, vb.Top - vb.Height);

                    var shrink = 1.0;
                    if (overlapX > 0)
                        shrink = Math.Min(shrink,
                            1.0 - (overlapX + minGapCm) / (va.Width + vb.Width));
                    if (overlapY > 0)
                        shrink = Math.Min(shrink,
                            1.0 - (overlapY + minGapCm) / (va.Height + vb.Height));

                    if (shrink < 0.99)
                    {
                        va.Scale *= shrink;
                        vb.Scale *= shrink;
                        adjusted = true;
                        log($"[DrawingLayout] '{va.Name}'↔'{vb.Name}': solapamiento corregido ×{shrink:F3}");
                    }
                }
                catch { }
            }

            if (!adjusted) break;
        }

        for (var i = 0; i < viewCells.Count; i++)
        for (var j = i + 1; j < viewCells.Count; j++)
        {
            try
            {
                if (ViewsOverlap(viewCells[i].View, viewCells[j].View))
                    log($"[DrawingLayout] ⚠ Solapamiento residual: '{viewCells[i].View.Name}' / '{viewCells[j].View.Name}'");
            }
            catch { }
        }
    }

    public static bool ViewsOverlap(DrawingView a, DrawingView b)
    {
        return a.Left              < b.Left + b.Width  &&
               a.Left + a.Width   > b.Left             &&
               a.Top              > b.Top  - b.Height  &&
               a.Top  - a.Height  < b.Top;
    }

    // ── F23-ter (93ª): el SEGUNDO par mutuamente recursivo, encontrado por la traza real ──────
    // La 91ª arregló `AssemblyReader.ReadOccurrenceRecursive` y el Inkjet SIGUIÓ cayendo con
    // 0xC00000FD — pero ya no en el lector: la traza del crash (que solo se ve desde que el fallo
    // registra `ex` entero) señaló AQUÍ. Estas dos sobrecargas se llamaban entre sí con la misma
    // forma que las del lector, y el Inkjet tiene una referencia CIRCULAR real en su Cable &
    // Harness: la recursión no terminaba nunca.
    //
    // Mismo tratamiento y mismo criterio que allí: pila EXPLÍCITA en el heap + detección de
    // CICLO por la cadena de ancestros (no solo un tope de profundidad — topar la profundidad
    // evita el desbordamiento pero deja la explosión combinatoria: medido en el Inkjet, 13,5 min
    // y 96 MB de avisos). El ORDEN de visita es idéntico al recursivo: los hijos se apilan en
    // orden inverso, así el pop los procesa en el original.
    private const int MaxSuppressDepth = 128;

    public static void SuppressUnresolvedReferences(ComponentOccurrences occurrences)
    {
        // Cadena de ancestros por camino: lista enlazada inmutable (extender O(1), los hermanos
        // comparten cola — copiar un conjunto por hijo es inviable con miles de ocurrencias).
        var pending = new Stack<(ComponentOccurrence Occurrence, AncestorPath? Ancestors, int Depth)>();
        var reported = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var roots = new List<ComponentOccurrence>();
        try { foreach (ComponentOccurrence o in occurrences) roots.Add(o); } catch { }
        for (var i = roots.Count - 1; i >= 0; i--) pending.Push((roots[i], null, 0));

        while (pending.Count > 0)
        {
            var (occurrence, ancestors, depth) = pending.Pop();
            try
            {
                if (occurrence.Suppressed) continue;

                Document? document;
                try
                {
                    document = occurrence.Definition.Document as Document;
                }
                catch
                {
                    // La referencia no resuelve: es EXACTAMENTE lo que esta función existe para
                    // suprimir. Comportamiento idéntico al recursivo.
                    occurrence.Suppress(true);
                    continue;
                }

                if (document is not AssemblyDocument subAssembly) continue;

                var docPath = "";
                try { docPath = document.FullFileName ?? ""; } catch { }

                if (docPath.Length > 0 && ancestors?.Contains(docPath) == true)
                {
                    if (reported.Add(docPath))
                        Console.WriteLine(
                            $"Referencia CIRCULAR al suprimir no resueltas en '{docPath}': " +
                            "no se desciende (F23-ter).");
                    continue;
                }
                if (depth >= MaxSuppressDepth)
                {
                    if (reported.Add(docPath))
                        Console.WriteLine(
                            $"Profundidad máxima ({MaxSuppressDepth}) al suprimir no resueltas en " +
                            $"'{docPath}': no se desciende (F23-ter).");
                    continue;
                }

                var children = new List<ComponentOccurrence>();
                try { foreach (ComponentOccurrence child in subAssembly.ComponentDefinition.Occurrences) children.Add(child); }
                catch { continue; }

                var childAncestors = docPath.Length > 0 ? new AncestorPath(docPath, ancestors) : ancestors;
                for (var i = children.Count - 1; i >= 0; i--)
                    pending.Push((children[i], childAncestors, depth + 1));
            }
            catch
            {
                // Un fallo en UNA ocurrencia no puede tumbar la supresión del resto (mismo
                // contrato que el try/catch por frame de la recursión que sustituye).
            }
        }
    }

    /// <summary>Cadena de ensamblajes que llevan hasta una ocurrencia (F23-ter). Gemela de la
    /// del `AssemblyReader`: viven en capas distintas y ninguna depende de la otra.</summary>
    private sealed record AncestorPath(string DocPath, AncestorPath? Parent)
    {
        public bool Contains(string docPath)
        {
            for (var node = this; node != null; node = node.Parent)
                if (string.Equals(node.DocPath, docPath, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }

    /// <summary>Sobrecarga de UNA ocurrencia: se conserva por compatibilidad con los llamadores
    /// existentes y delega en la iterativa — ya no hay recursión mutua que desbordar.</summary>
    public static void SuppressUnresolvedReferences(ComponentOccurrence occurrence)
    {
        try
        {
            if (occurrence.Suppressed) return;
            Document? document;
            try { document = occurrence.Definition.Document as Document; }
            catch { occurrence.Suppress(true); return; }
            if (document is AssemblyDocument subAssembly)
                SuppressUnresolvedReferences(subAssembly.ComponentDefinition.Occurrences);
        }
        catch { }
    }

    public static string ResolveTemplatePath(Application inventorApp, string templatePath)
    {
        if (!string.IsNullOrWhiteSpace(templatePath) &&
            System.IO.File.Exists(templatePath) &&
            new FileInfo(templatePath).Length > 0)
        {
            return templatePath;
        }

        return inventorApp.FileManager.GetTemplateFile(
            DocumentTypeEnum.kDrawingDocumentObject,
            SystemOfMeasureEnum.kMetricSystemOfMeasure,
            DraftingStandardEnum.kISO_DraftingStandard);
    }

    public static Point2d? TryFindNonCollidingTextPoint(
        TransientGeometry geometry, List<Point2d> placedTextPoints,
        double anchorX, double anchorY, double directionX, double directionY,
        double maxOffsetCm = DimensionMarginCm - 0.5,
        double startOffsetCm = BaseDimensionOffsetCm,
        double minSpacingCm = MinDimensionTextSpacingCm)
    {
        var offset = startOffsetCm;

        for (var attempt = 0; attempt < MaxStaggerAttempts && offset <= maxOffsetCm; attempt++)
        {
            var candidate = geometry.CreatePoint2d(
                anchorX + directionX * offset, anchorY + directionY * offset);

            var collides = placedTextPoints.Any(p =>
            {
                var dx = p.X - candidate.X;
                var dy = p.Y - candidate.Y;
                return Math.Sqrt(dx * dx + dy * dy) < minSpacingCm;
            });

            if (!collides)
                return candidate;

            offset += DimensionOffsetStepCm;
        }

        return null;
    }

    public static Point2d FindNonCollidingTextPoint(
        TransientGeometry geometry, List<Point2d> placedTextPoints,
        double anchorX, double anchorY, double directionX, double directionY,
        double maxOffsetCm = DimensionMarginCm - 0.5,
        double startOffsetCm = BaseDimensionOffsetCm,
        double minSpacingCm = MinDimensionTextSpacingCm)
    {
        var pt = TryFindNonCollidingTextPoint(
            geometry, placedTextPoints, anchorX, anchorY, directionX, directionY, maxOffsetCm, startOffsetCm, minSpacingCm);

        if (pt != null)
        {
            placedTextPoints.Add(pt);
            return pt;
        }

        var fallback = geometry.CreatePoint2d(
            anchorX + directionX * maxOffsetCm, anchorY + directionY * maxOffsetCm);
        placedTextPoints.Add(fallback);
        return fallback;
    }

    /// <summary>
    /// Punto para un globo/nota de referencia colocado FUERA del rectángulo de una vista, saliendo
    /// por el borde más cercano al ancla + <paramref name="marginCm"/> y desplazándose a lo largo
    /// de ese borde (alternando sentidos) hasta encontrar un hueco libre de otros globos ya puestos
    /// y dentro de la hoja. Así el número se ve claramente en el margen de la vista y su leader
    /// apunta hacia dentro, al componente — nunca encima de la geometría. El ancla (el punto sobre
    /// el componente) no cambia; solo se decide dónde va la burbuja del globo.
    /// </summary>
    public static Point2d ComputeBalloonPointOutsideView(
        TransientGeometry geometry, DrawingView view, double anchorX, double anchorY,
        List<Point2d> placed, double marginCm, double spacingCm, Box2d? sheetBorder)
    {
        double minX, maxX, minY, maxY;
        try
        {
            minX = view.Left; maxX = view.Left + view.Width;
            minY = view.Top - view.Height; maxY = view.Top;
        }
        catch
        {
            var fp = geometry.CreatePoint2d(anchorX + marginCm, anchorY + marginCm);
            placed.Add(fp);
            return fp;
        }

        // Salir por el borde más cercano al ancla; el desplazamiento de descolisión va a lo largo
        // de ese borde (tangente).
        var toLeft   = anchorX - minX;
        var toRight  = maxX - anchorX;
        var toTop    = maxY - anchorY;
        var toBottom = anchorY - minY;
        var nearest  = Math.Min(Math.Min(toLeft, toRight), Math.Min(toTop, toBottom));

        double baseX, baseY, tanX, tanY;
        if (nearest == toRight)     { baseX = maxX + marginCm; baseY = anchorY;        tanX = 0; tanY = 1; }
        else if (nearest == toLeft) { baseX = minX - marginCm; baseY = anchorY;        tanX = 0; tanY = 1; }
        else if (nearest == toTop)  { baseX = anchorX;         baseY = maxY + marginCm; tanX = 1; tanY = 0; }
        else                        { baseX = anchorX;         baseY = minY - marginCm; tanX = 1; tanY = 0; }

        bool InsideSheet(double x, double y) =>
            sheetBorder == null ||
            (x >= sheetBorder.MinPoint.X + OuterMarginCm && x <= sheetBorder.MaxPoint.X - OuterMarginCm &&
             y >= sheetBorder.MinPoint.Y + OuterMarginCm && y <= sheetBorder.MaxPoint.Y - OuterMarginCm);

        bool Collides(double x, double y) =>
            placed.Any(p => (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) < spacingCm * spacingCm);

        for (var k = 0; k <= 12; k++)
        {
            foreach (var sign in k == 0 ? ZeroOnly : PlusMinus)
            {
                var offset = sign * k * spacingCm;
                var x = baseX + tanX * offset;
                var y = baseY + tanY * offset;
                if (InsideSheet(x, y) && !Collides(x, y))
                {
                    var pt = geometry.CreatePoint2d(x, y);
                    placed.Add(pt);
                    return pt;
                }
            }
        }

        var fallback = geometry.CreatePoint2d(baseX, baseY);
        placed.Add(fallback);
        return fallback;
    }

    private static readonly int[] ZeroOnly = { 0 };
    private static readonly int[] PlusMinus = { 1, -1 };

    // ─────────────────────────────────────────────────────────────────────────
    //  Medición de geometría real — compartido entre PartDrawingBuilder.ValidateAgainstGeometry
    //  (corrige el valor mostrado) y DrawingQualityAnalyzer (solo lo reporta, no lo toca). Misma
    //  lógica, dos consumidores: no tiene sentido medir la misma geometría dos veces con COM.
    // ─────────────────────────────────────────────────────────────────────────

    // Distancia real entre la geometría de ambos extremos, vía el mismo motor de medición que la
    // herramienta "Medir" de Inventor — más robusto que replicar a mano la proyección
    // horizontal/vertical/alineada de cada tipo de cota lineal.
    public static double? MeasureLinearDistance(Application inventorApp, LinearGeneralDimension linear)
    {
        var g1 = linear.IntentOne?.Geometry;
        var g2 = linear.IntentTwo?.Geometry;
        if (g1 == null || g2 == null) return null;

        object? context = null;
        return inventorApp.MeasureTools.GetMinimumDistance(
            g1, g2, InferredTypeEnum.kNoInference, InferredTypeEnum.kNoInference, ref context);
    }

    // Radio real de la cara/arista circular a la que apunta la cota — arista circular/arco
    // (Circle/Arc3d) si el intent resolvió a un Edge, cara cilíndrica (Cylinder) si resolvió a
    // una Face. Devuelve null si no se puede determinar (mejor no corregir/reportar que
    // corregir/reportar mal).
    public static double? MeasureRadius(GeometryIntent? intent)
    {
        switch (intent?.Geometry)
        {
            case Edge edge:
                return edge.GeometryType switch
                {
                    CurveTypeEnum.kCircleCurve      => (edge.Geometry as Circle)?.Radius,
                    CurveTypeEnum.kCircularArcCurve => (edge.Geometry as Arc3d)?.Radius,
                    _ => null,
                };
            case Face { SurfaceType: SurfaceTypeEnum.kCylinderSurface } face:
                return (face.Geometry as Cylinder)?.Radius;
            default:
                return null;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Optimizador de layout de cotas (DimensionLayoutOptimizer) + escalado automático de hoja.
    //  Compartido entre PartDrawingBuilder (Model Dimensions) y StructureDrawingBuilder (cotas de
    //  posición) — ambos generan sus cotas de forma distinta, pero las colocan y las escalan con
    //  exactamente el mismo criterio.
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Regla de delineación (petición del usuario 2026-07-09): dentro de cada LADO de cada
    /// vista, las cotas lineales se ordenan por su MEDIDA — la menor queda pegada a la vista y
    /// la mayor en la fila más exterior. Dos cotas solo se apilan en filas distintas cuando sus
    /// tramos se SOLAPAN a lo largo del lado (las no solapadas comparten fila, como haría un
    /// delineante). Solo toca cotas lineales cuya línea real dibujada
    /// (<c>LinearGeneralDimension.DimensionLine</c>) ya quedó FUERA del rectángulo de su vista:
    /// las interiores acotan entre features y son territorio del optimizador. Mueve el texto
    /// solo en PERPENDICULAR al lado (la línea de cota sigue al texto); el optimizador corre
    /// DESPUÉS con estas posiciones como origen — su coste de desplazamiento preserva el orden
    /// salvo conflicto real. Una única escritura nativa por cota reordenada (mismo volumen que
    /// <see cref="ApplyDimensionArrangement"/>; ver la nota de ráfagas de movimiento en §5).
    /// </summary>
    public static void OrderLinearDimensionsBySize(
        Application inventorApp, List<GeneralDimension> dimensions, DrawingView[] views,
        double stepCm, Action<string> log, string logPrefix)
    {
        // Rectángulos de las vistas acotables (una lectura COM por vista).
        var rects = new List<(double L, double R, double B, double T)>();
        foreach (var view in views)
        {
            try { rects.Add((view.Left, view.Left + view.Width, view.Top - view.Height, view.Top)); }
            catch { }
        }
        if (rects.Count == 0) return;

        // Clasificación: (vista, lado) → cotas con su valor, tramo a lo largo del lado y
        // posición perpendicular actual de su línea real.
        // Lados: 0=arriba 1=abajo 2=izquierda 3=derecha.
        var groups = new Dictionary<(int ViewIdx, int Side), List<(GeneralDimension Dim, double Value, double Lo, double Hi, double LinePos)>>();

        foreach (var dim in dimensions)
        {
            if (dim is not LinearGeneralDimension linear) continue;

            try
            {
                if (linear.DimensionLine is not LineSegment2d line) continue;
                var s = line.StartPoint;
                var e = line.EndPoint;
                var midX = (s.X + e.X) / 2.0;
                var midY = (s.Y + e.Y) / 2.0;
                var horizontal = Math.Abs(e.X - s.X) >= Math.Abs(e.Y - s.Y);

                var value = EffectiveModelValue(dim);
                if (value <= 0) continue;

                // Vista propietaria: la más cercana al punto medio de la línea (0 si cae dentro).
                var viewIdx = -1;
                var best = double.MaxValue;
                for (var i = 0; i < rects.Count; i++)
                {
                    var r = rects[i];
                    var dx = Math.Max(0, Math.Max(r.L - midX, midX - r.R));
                    var dy = Math.Max(0, Math.Max(r.B - midY, midY - r.T));
                    var d = dx * dx + dy * dy;
                    if (d < best) { best = d; viewIdx = i; }
                }
                if (viewIdx < 0) continue;

                var rect = rects[viewIdx];
                int side;
                double lo, hi, linePos;
                if (horizontal)
                {
                    if (midY > rect.T) side = 0;
                    else if (midY < rect.B) side = 1;
                    else continue; // dentro de la vista (o a un costado): no se reordena
                    lo = Math.Min(s.X, e.X); hi = Math.Max(s.X, e.X); linePos = midY;
                }
                else
                {
                    if (midX < rect.L) side = 2;
                    else if (midX > rect.R) side = 3;
                    else continue;
                    lo = Math.Min(s.Y, e.Y); hi = Math.Max(s.Y, e.Y); linePos = midX;
                }

                var key = (viewIdx, side);
                if (!groups.TryGetValue(key, out var list))
                    groups[key] = list = new();
                list.Add((dim, value, lo, hi, linePos));
            }
            catch
            {
                // Cota sin línea resoluble (p.ej. objeto COM roto): se queda donde está.
            }
        }

        var reordered = 0;
        foreach (var ((viewIdx, side), items) in groups)
        {
            if (items.Count < 2) continue; // nada que ordenar en este lado

            var rect = rects[viewIdx];

            // Valor ascendente; a igualdad, el tramo más corto primero (determinista).
            var sorted = items.OrderBy(x => x.Value).ThenBy(x => x.Hi - x.Lo).ToList();

            // Fila de cada cota: por encima de TODA cota menor cuyo tramo solape con la suya —
            // así la mayor de un apilamiento acaba fuera; las no solapadas comparten fila.
            var rowOf = new int[sorted.Count];
            for (var i = 0; i < sorted.Count; i++)
            {
                var row = 0;
                for (var j = 0; j < i; j++)
                {
                    if (sorted[j].Lo < sorted[i].Hi - 0.01 && sorted[j].Hi > sorted[i].Lo + 0.01)
                        row = Math.Max(row, rowOf[j] + 1);
                }
                rowOf[i] = row;
            }

            for (var i = 0; i < sorted.Count; i++)
            {
                var offset = BaseDimensionOffsetCm + rowOf[i] * stepCm;
                var target = side switch
                {
                    0 => rect.T + offset,
                    1 => rect.B - offset,
                    2 => rect.L - offset,
                    _ => rect.R + offset,
                };

                var delta = target - sorted[i].LinePos;
                if (Math.Abs(delta) < 0.05) continue;

                try
                {
                    var text   = sorted[i].Dim.Text;
                    var origin = text.Origin;
                    text.Origin = side <= 1
                        ? inventorApp.TransientGeometry.CreatePoint2d(origin.X, origin.Y + delta)
                        : inventorApp.TransientGeometry.CreatePoint2d(origin.X + delta, origin.Y);
                    reordered++;
                }
                catch (Exception ex)
                {
                    log($"{logPrefix} No se pudo reordenar una cota por tamaño: {ex.Message}");
                }
            }
        }

        if (reordered > 0)
            log($"{logPrefix} {reordered} cota(s) lineales reordenadas por tamaño (menor pegada a la vista, mayor al exterior).");
    }

    // Dos angulares comparten clúster si sus vértices reales están a menos de esto.
    private const double AngularVertexToleranceCm = 0.5;

    /// <summary>
    /// Escalonado RADIAL de las cotas angulares que comparten vértice — el "abanicado" de los
    /// ángulos, equivalente al de los radios concéntricos (pendiente desde CONTEXTO 2026-07-07:
    /// "pre-escalonar radios por clúster de vértice antes de optimizar"). Cada angular del
    /// clúster sale a un RADIO distinto sobre su propia bisectriz (vértice→texto): los arcos
    /// quedan en anillos separados en vez de competir por el mismo, que es como se solapaban los
    /// pares casi colineales (P010 45°↔22,5°; P021/P022 36°↔60°). El optimizador — que mueve las
    /// angulares por su eje radial — parte del escalonado y lo conserva salvo conflicto. Una
    /// escritura nativa por cota movida, mismo patrón que la ordenación por tamaño.
    /// </summary>
    public static void StaggerAngularDimensionsByVertex(
        Application inventorApp, List<GeneralDimension> dimensions, double stepCm, Action<string> log, string logPrefix,
        IReadOnlyList<ViewObstacles>? keepOutZones = null)
    {
        // Zonas VEDADAS para el escalonado: las cajas plenas (sin segmentos) — hoy, la tabla de
        // información. Un anillo que aterrizaría sobre ellas se salta al siguiente; si la
        // bisectriz entera está bloqueada, la cota se queda donde estaba (el usuario vio
        // angulares escalonadas PISANDO la tabla: la bisectriz apuntaba justo ahí).
        var vetoes = keepOutZones?.Where(z => z.Segments.Count == 0).Select(z => z.Bounds).ToList();

        var entries = new List<(GeneralDimension Dim, double Vx, double Vy, double DirX, double DirY, double Radius, LayoutBox Box)>();
        foreach (var dim in dimensions)
        {
            if (dim is not AngularGeneralDimension) continue;

            try
            {
                if (TryGetDimensionShape(dim) is not AngularShape shape) continue;
                var dx = shape.TextX - shape.CenterX;
                var dy = shape.TextY - shape.CenterY;
                var radius = Math.Sqrt(dx * dx + dy * dy);
                if (radius < 0.3) continue; // texto casi sobre el vértice: bisectriz no fiable

                var range = dim.Text.RangeBox;
                var box = InventorSheet.Box(range);
                entries.Add((dim, shape.CenterX, shape.CenterY, dx / radius, dy / radius, radius, box));
            }
            catch { }
        }

        // Clústeres por vértice (O(n²) sobre pocas angulares por plano).
        var groups = new List<List<int>>();
        for (var i = 0; i < entries.Count; i++)
        {
            var group = groups.FirstOrDefault(g =>
                Math.Abs(entries[g[0]].Vx - entries[i].Vx) <= AngularVertexToleranceCm &&
                Math.Abs(entries[g[0]].Vy - entries[i].Vy) <= AngularVertexToleranceCm);
            if (group == null)
            {
                group = new List<int>();
                groups.Add(group);
            }
            group.Add(i);
        }

        var moved = 0;
        // El anillo de cada cota debe dejar sitio al arco + margen del corredor + el propio paso.
        var ringSpacing = Math.Max(stepCm, 2 * AngularDimensionExtraMarginCm + MinDimensionTextSpacingCm);

        foreach (var group in groups.Where(g => g.Count >= 2))
        {
            // El radio menor actual del clúster es el anillo de partida; el resto sale hacia
            // fuera en orden de radio (estable: quien ya estaba más lejos sigue más lejos).
            var ordered = group.OrderBy(i => entries[i].Radius).ToList();
            var baseRadius = entries[ordered[0]].Radius;

            var extraRings = 0; // anillos saltados por veto: los siguientes miembros suben con ellos
            for (var k = 1; k < ordered.Count; k++)
            {
                var e = entries[ordered[k]];
                var target = baseRadius + (k + extraRings) * ringSpacing;

                // Si el anillo aterriza sobre una zona vedada (la tabla), probar anillos más
                // exteriores; si toda la bisectriz útil está bloqueada, la cota no se toca.
                if (vetoes is { Count: > 0 })
                {
                    var attempts = 0;
                    while (attempts < 4 && LandsOnVeto(e.Box, e.Vx, e.Vy, e.DirX, e.DirY, e.Radius, target, vetoes))
                    {
                        extraRings++;
                        attempts++;
                        target = baseRadius + (k + extraRings) * ringSpacing;
                    }
                    if (attempts >= 4) continue; // bisectriz bloqueada: mejor quieta que sobre la tabla
                }

                if (Math.Abs(target - e.Radius) < 0.05) continue;

                try
                {
                    e.Dim.Text.Origin = inventorApp.TransientGeometry.CreatePoint2d(
                        e.Vx + e.DirX * target, e.Vy + e.DirY * target);
                    moved++;
                }
                catch (Exception ex)
                {
                    log($"{logPrefix} No se pudo escalonar una cota angular: {ex.Message}");
                }
            }
        }

        if (moved > 0)
            log($"{logPrefix} {moved} cota(s) angulares escalonadas por anillos en su clúster de vértice.");
    }

    // ¿La caja del texto, desplazada al anillo objetivo sobre su bisectriz, pisa alguna zona
    // vedada? La caja se traslada rígidamente (aproximación coherente con el optimizador) con
    // un margen de seguridad.
    private static bool LandsOnVeto(
        in LayoutBox box, double vx, double vy, double dirX, double dirY,
        double currentRadius, double targetRadius, List<LayoutBox> vetoes)
    {
        var delta = targetRadius - currentRadius;
        var candidate = box.Translate(dirX * delta, dirY * delta).Inflate(DimensionTextSafetyMarginCm);

        foreach (var veto in vetoes)
        {
            if (candidate.MinX < veto.MaxX && candidate.MaxX > veto.MinX &&
                candidate.MinY < veto.MaxY && candidate.MaxY > veto.MinY)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Lee la posición actual del texto de cada cota (única lectura COM, <c>Text.RangeBox</c>) y
    /// resuelve la disposición óptima en memoria vía <see cref="DimensionLayoutOptimizer"/> — no
    /// escribe nada todavía (ver <see cref="ApplyDimensionArrangement"/>). Los obstáculos de
    /// vista (<paramref name="views"/>, ver <see cref="ReadViewObstacles"/>) deben incluir TODAS
    /// las vistas de la hoja, también la isométrica: antes solo se pasaban las ortogonales y un
    /// texto empujado sobre la isométrica no generaba coste ni aviso en ningún sitio.
    /// </summary>
    public static (List<GeneralDimension> Dims, List<DimensionLayoutOptimizer.Item> Items, DimensionLayoutOptimizer.Result Result) ComputeDimensionArrangement(
        List<GeneralDimension> dimensions, Box2d border, IReadOnlyList<ViewObstacles> views,
        Action<string> log, string logPrefix, double stepCm = DimensionOffsetStepCm,
        Func<GeneralDimension, double>? semanticWeightFloor = null,
        ProfileStyleConfig? style = null)
    {
        var dims  = new List<GeneralDimension>(dimensions.Count);
        var metas = new List<(LayoutBox Box, double DirX, double DirY, DimensionShape? Shape, double LinearValueCm)>(dimensions.Count);

        foreach (var dim in dimensions)
        {
            // Lectura COM de la cota → modelo de dominio (punto nº2: el optimizador consume el
            // snapshot, no una extracción ad-hoc). SnapshotReader.TryReadLayoutInput hace las
            // MISMAS llamadas que este bucle hacía en línea; null == la caja de texto no se pudo
            // leer (antes: Text.RangeBox lanzaba y el dim se saltaba). La cota COM sigue en `dims`
            // en paralelo para el write-back de ApplyDimensionArrangement.
            if (SnapshotReader.TryReadLayoutInput(dim) is not DimensionLayoutInput input)
            {
                log($"{logPrefix} No se pudo leer la posición de una cota (texto ilegible).");
                continue;
            }

            var box = input.RawTextBox;
            double dirX = 0.0, dirY = 0.0;

            if (input.IsAngular)
            {
                // El arco de una angular se extiende más allá de su etiqueta — inflar
                // simétricamente no cambia el centro de la caja, así que el desplazamiento
                // (Dx/Dy) calculado sigue aplicándose tal cual al Text.Origin real.
                box = box.Inflate(AngularDimensionExtraMarginCm + DimensionTextSafetyMarginCm);

                // Eje natural radial (vértice→texto): la etiqueta sigue apuntando al vértice
                // del ángulo que acota, se mueva lo que se mueva. El centro de la caja SIN inflar
                // es idéntico al del RangeBox crudo que se usaba antes (Inflate es simétrico).
                if (input.Shape is AngularShape angularShape)
                {
                    var vx = (input.RawTextBox.MinX + input.RawTextBox.MaxX) / 2.0 - angularShape.CenterX;
                    var vy = (input.RawTextBox.MinY + input.RawTextBox.MaxY) / 2.0 - angularShape.CenterY;
                    var len = Math.Sqrt(vx * vx + vy * vy);
                    if (len > 0.5) // texto casi sobre el vértice: dirección no fiable
                    {
                        dirX = vx / len;
                        dirY = vy / len;
                    }
                }
            }
            else
            {
                box = box.Inflate(DimensionTextSafetyMarginCm);

                // Las lineales NO llevan dirección preferente: sus candidatas se generan por
                // los ejes X/Y de hoja (vía HorizontalText). Se probó darles como eje natural
                // la perpendicular a su línea de cota real, pero eso restringe el rescate a esa
                // única recta y atrapaba las cotas alineadas (diagonales) cerca del borde sin
                // poder devolverlas a la hoja por un eje puro — apareció 'fuera-de-hoja' donde
                // antes no lo había (P011/P013, run _084916). La forma real (shape) SÍ se pasa:
                // solo alimenta la detección de cruces, no la generación de candidatas.
            }

            dims.Add(dim);
            metas.Add((box, dirX, dirY, input.Shape, input.LinearValueCm));
        }

        if (metas.Count == 0)
            return (dims, new List<DimensionLayoutOptimizer.Item>(), new DimensionLayoutOptimizer.Result(Array.Empty<DimensionLayoutOptimizer.Placement>(), 0, 0, 0, 0, 0));

        // Prioridad FUNCIONAL (27ª tanda): cadenas de cotas (bloques que no deben romperse) +
        // dimensiones generales (banda de la envolvente) → peso de desplazamiento por cota. El
        // optimizador conserva las críticas y usa el resto como material de ajuste. Desde el
        // plan de acotado (§7), la SEMÁNTICA aporta además un SUELO por cota (críticas:
        // toleradas/funcionales/envolvente) — dims y metas van alineados por construcción.
        var chains = DimensionChainDetector.DetectChains(metas.Select(m => m.Shape as LinearShape).ToList());
        var floors = semanticWeightFloor != null
            ? dims.Select(d => { try { return semanticWeightFloor(d); } catch { return 1.0; } }).ToList()
            : null;
        var weights = DimensionPriorityAnalyzer.ComputeWeights(metas.Select(m => m.LinearValueCm).ToList(), chains, floors);
        if (chains.Count > 0)
            log($"{logPrefix} {chains.Count} cadena(s) de cotas detectadas ({chains.Sum(c => c.Count)} miembros con prioridad funcional).");

        // Texto más ancho que alto → probablemente cota horizontal → eje natural Y (solo se usa
        // como fallback cuando la cota no resolvió dirección preferente).
        // ⭐ CONTRATO DE FILA (97ª, diseño del usuario): las cotas de POSICIÓN nacen en una fila que
        // el planificador eligió (`ViewPlacementState.LevelSpans`), y hasta hoy el optimizador podía
        // deshacer esa escalera sin saberlo — su eje de movimiento preferente es justo el que cruza
        // filas. Se les pasa la banda; el resto de cotas van sin contrato (null) y se comportan
        // EXACTAMENTE igual que antes. Semiancho = medio paso de escalonado: dentro de eso la cota
        // sigue "en su fila"; más allá, invadiría la contigua.
        var rowBand = EnableRowContract ? DimensionOffsetStepCm / 2.0 : (double?)null;
        var items = metas
            .Select((m, i) => new DimensionLayoutOptimizer.Item(
                m.Box, HorizontalText: m.Box.Width >= m.Box.Height, m.DirX, m.DirY, m.Shape, weights[i],
                RowBandCm: _rowContracted.Contains(dims[i]) ? rowBand : null))
            .ToList();

        var sheetInner = new LayoutBox(
            border.MinPoint.X + OuterMarginCm,
            border.MaxPoint.X - OuterMarginCm,
            border.MinPoint.Y + OuterMarginCm,
            border.MaxPoint.Y - OuterMarginCm);

        // Reubicación a REGIONES LIBRES (plan de evolución, punto nº4): centros de los huecos de
        // la hoja a los que el optimizador puede llevar un radio/diámetro atrapado en vez de
        // dejarlo peleando por espacio junto a la pieza. Ocupado = vistas + tablas
        // (views[].Bounds) + cajas de anotación vigentes (items). DESACTIVADO por defecto: al
        // activarlo cambia el layout y debe validarse con corrida (los scores deben SUBIR, no dar
        // idénticas). Con él OFF, freeRegions = null → comportamiento actual idéntico.
        var freeRegions = ComputeFreeRegionPoints(sheetInner, views, items);

        var settings = new DimensionLayoutOptimizer.Settings(
            sheetInner,
            views,
            ViewGap: MinDimensionTextSpacingCm,
            // Entre cotas se exige más espacio que frente a vistas para que el texto y el
            // leader de cada cota no entren en conflicto visual aunque sus cajas de texto
            // no se solapen exactamente.
            DimensionGap: 2 * MinDimensionTextSpacingCm + DimensionClearanceBoostCm,
            // El paso (y con él el alcance = StepCm×MaxSteps) escala con el tamaño del texto de la
            // hoja: en A0 con texto de 10 mm un paso fijo de 0,8 cm es diminuto frente a la hoja y
            // el optimizador separaba peor las cotas amontonadas. Ver stepCm en el llamador.
            StepCm: stepCm,
            MaxStepsPerDirection: MaxStaggerAttempts,
            // Multi-arranque (plan de evolución, punto nº13): ACTIVO desde la 38ª tanda (tras
            // validar la 37ª como IDENTICAS). Reinicios deterministas dispersos + mejor de N;
            // seguro por construcción (nunca peor que la corrida única). 0 = desactivado.
            // PERF-5: con el presupuesto de tiempo agotado, sin reinicios extra (0 = la corrida
            // única de siempre; seguro por construcción — nunca peor que ella).
            RestartCount: _planeTimeBudgetExceeded ? 0 : LayoutMultiStartRestarts,
            FreeRegionPoints: freeRegions,
            // Plan "delineante pro": jerarquía de anidadas endurecida (§2.1), leader
            // kilométrico casi al precio del cruce (§2.3) y profundidad de confort (§2.2),
            // modulados por el CARÁCTER del perfil (factores 1,0 = tal cual). Los tramos
            // bajo/medio del leader conservan sus valores medidos (60/180) × factor.
            LeaderLengthLowCost: 60 * (style?.LeaderCostFactor ?? 1.0),
            LeaderLengthMediumCost: 180 * (style?.LeaderCostFactor ?? 1.0),
            LeaderLengthHighCost: ProLeaderHighCost * (style?.LeaderCostFactor ?? 1.0),
            OrderInversionCost: ProOrderInversionCost * (style?.OrderStrictnessFactor ?? 1.0),
            ComfortDepthCostPerCm: EnableComfortDepth ? ComfortDepthCostPerCm : 0.0,
            LocalPressureRadiusCm: LocalPressureRadiusCm,
            LocalPressureCost: LocalPressureCost,
            // 93ª: la geometría dibujada (leader del radio, línea de la lineal) tampoco puede
            // salirse del borde útil. OFF = comportamiento previo EXACTO.
            GeometryOutOfSheetCost: EnforceGeometryInsideSheet ? GeometryOutOfSheetCost : 0.0);

        var result = DimensionLayoutOptimizer.Arrange(items, settings);
        return (dims, items, result);
    }

    // ── Plan de evolución: interruptores de layout (ACTIVOS desde la 38ª tanda) ─────────────
    // Se activaron juntos tras validar la 37ª (refactor de estructura) como IDENTICAS. Ambos
    // cambian el layout: la corrida de validación de la 38ª ya NO busca idénticas, sino que los
    // `cruce-linea`/`fuera-de-hoja` de los planos densos BAJEN sin degradar los limpios. Para
    // aislar el efecto de uno, volver a poner el otro en su valor neutro (false / 0).

    // Punto nº4 — reubicación de radios/⌀ atrapados a las regiones libres de la hoja. Con false,
    // ComputeFreeRegionPoints devuelve null → comportamiento previo idéntico.
    private const bool EnableFreeRegionRelocation = true;
    private const int  FreeRegionMaxPoints        = 8;

    // Punto nº13 — multi-arranque del optimizador (reinicios deterministas + mejor de N). 0 =
    // desactivado (una sola corrida del descenso, como antes). Seguro por construcción.
    private const int  LayoutMultiStartRestarts   = 4;

    // ── PERF-4 (93ª): SALTO DE PELDAÑOS en la escalada de hoja — cuando la densidad de
    // anotaciones PREDICHA (SheetEscalationPlanner, Core, testeado) condena los tamaños
    // intermedios, se salta directo al primero que promete en vez de pagar el pipeline COMPLETO
    // (COM × cotas) en cada peldaño condenado. GATED: cambia la elección de hoja → OFF hasta
    // su corrida A/B. REVERT: false (escalada peldaño a peldaño, comportamiento EXACTO).
    // ⚡ ADOPTADO en la A/B nocturna 93ª-quater (contexto_ausente.md ciclo 3): 2 saltos en el
    // Inkjet, 0 en el 14142 (sano intacto), score medio idéntico. REVERT: false.
    internal static bool EnableDensitySheetJump = true;

    // Área útil NOMINAL de cada tamaño (cm²): dimensiones ISO 216 menos OuterMarginCm por lado.
    // Es el dato del ESTIMADOR de PERF-4 (una predicción, no sustituye al border real de la
    // plantilla, que solo se conoce tras mutar sheet.Size).
    private static double NominalInnerAreaCm2(DrawingSheetSizeEnum size)
    {
        var (w, h) = size switch
        {
            DrawingSheetSizeEnum.kA0DrawingSheetSize => (118.9, 84.1),
            DrawingSheetSizeEnum.kA1DrawingSheetSize => (84.1, 59.4),
            DrawingSheetSizeEnum.kA2DrawingSheetSize => (59.4, 42.0),
            DrawingSheetSizeEnum.kA3DrawingSheetSize => (42.0, 29.7),
            _ => (29.7, 21.0), // A4 y menores
        };
        return (w - 2 * OuterMarginCm) * (h - 2 * OuterMarginCm);
    }

    // ── PERF-5 (93ª): GUARDIA DE PRESUPUESTO DE TIEMPO POR PLANO — una pieza patológica no
    // puede secuestrar una corrida de 227 planos (caso medido: 19 min una pieza; su hermana,
    // 77 s). Pasado el tope, la escalada DEGRADA: sin multi-arranque del optimizador, sin
    // peldaño de redistribución y sin reintento QA — y lo declara en el log y en la estadística
    // `presupuesto_tiempo_agotado`. El resultado sigue siendo válido (los peldaños degradados
    // son refinamientos, no correcciones). 0 = guardia APAGADA. REVERT: 0.
    internal static double PlaneTimeBudgetMs = 300_000; // 5 min por plano
    private static bool _planeTimeBudgetExceeded;

    // ── Plan "delineante pro" (2026-07-14): interruptores para bisecar; una corrida valida el
    // lote (patrón 38ª/51ª). Los valores de REVERSIÓN son los MEDIDOS vigentes (§12 historial).
    // Estos interruptores del lote "delineante pro" son MUTABLES desde el plan de calibración
    // automática: el único escritor legítimo además de sus inicializadores es
    // CalibrationParameterBinder (el optimizador los mueve dentro de límites declarados). Los
    // defaults vigentes NO cambian; los valores de REVERT siguen documentados abajo.
    // §2.1 — coste de invertir la jerarquía de anidadas: 1500 ("más caro que casi cualquier
    // desplazamiento", sigue < solape 2000 — deshacer un solape real sigue ganando). REVERT: 600.
    // Bisección 54ª (corrida 20260720_112303, jerarquía 600 a solas): las 3 regresiones del
    // gate NO cambian (P010 82, P011 98, P015 98) — interruptor EXONERADO. Vigente: 1500.
    public static double ProOrderInversionCost = 1500;
    // §2.3 — leader kilométrico (>10 cm) casi al nivel del cruce (800). REVERT: 450.
    public static double ProLeaderHighCost = 700;
    // §2.2 — profundidad de confort: más allá de 3,0 cm (Settings.ComfortDepthCm), cada cm de
    // línea de cota lejos de sus anclajes paga 12/cm × peso — las cotas "viven" cerca de la
    // pieza aunque no haya conflicto, y las críticas más cerca que las auxiliares. REVERT: false.
    // GATE 54ª — PAQUETE B ADOPTADO por el usuario (2026-07-20): confort OFF es el VIGENTE.
    // La bisección (corrida 20260720_113107) midió que el confort causaba la regresión de
    // P010 (82→94 al apagarlo, por encima del banco pre-lote 92) a coste de P012 −2. El
    // entrenamiento contra los 227 del delineante dice que el confort ACERCA al estilo humano:
    // el sustituto candidato sin ese trade-off es la PRESIÓN LOCAL (LocalPressureCost, abajo)
    // — calibrarla es el primer experimento de la próxima tanda. REVERT: true (el
    // comportamiento del lote pre-decisión). Sigue calibrable (layout.enable_comfort_depth).
    public static bool EnableComfortDepth = true; // ⚡79ª ACTIVADO (usuario); REVERT: false (regresó P010 en la 66ª)
    /// <summary>
    /// PRECIO de la profundidad de confort (por cm más allá de <c>ComfortDepthCm</c> = 3,0).
    ///
    /// ⚠️ **R9 (96ª): pasó de `private const` a MUTABLE y calibrable** (`layout.comfort_depth_cost_per_cm`),
    /// porque su valor resultó ser la causa medida de las cotas exiliadas. Con 12 —el mismo valor que
    /// <c>DisplacementCostPerCm</c>, como decía el comentario original: «mismo orden»— mover una cota
    /// desde una distancia `d` hasta los 3 cm gratis **ahorra** `(d−3)×12` y **paga** `(d−3)×12`:
    /// **el neto es EXACTAMENTE CERO**, sea d=10 cm o d=50. El gradiente es PLANO, y como un cruce
    /// vale 800 y una invasión de vista 4000, quedarse quieto es estrictamente mejor. Medido: P010
    /// con auxiliares de 29,4 cm y Score 94; Virola con leader de 737 mm.
    ///
    /// ⚠️ **PREDICCIÓN REGISTRADA ANTES DE LA A/B** (para que no se pueda racionalizar después): el
    /// comentario de <see cref="EnableComfortDepth"/> dice que la bisección de la 66ª midió que el
    /// confort **causaba** la regresión de P010 (82 con confort → 94 al apagarlo). Por tanto
    /// **subirlo probablemente BAJE el score y suba la legibilidad**. Ese es justo el arbitraje para el
    /// que existe el gate R1: si el eje Layout del Behaviour sube y el banco no regresa, gana el
    /// Behaviour; si el banco regresa, no se adopta.
    ///
    /// ⛔ **A/B HECHA (96ª) — H1 REFUTADA, H2 CONFIRMADA. REVERT a 12.**
    ///
    /// | Sujeto | Config | Score | Mín | Cruces | Aux. largas | Leader máx |
    /// |---|---|---|---|---|---|---|
    /// | Soportación (proyecto SANO) | 12 → 36 | 96,05 → 96,15 | 88 → 88 | 7 → 8 | 14 → **12** | 71 → 84 mm |
    /// | **Canario** (el que TIENE el defecto) | 12 → 36 | 96,92 → **96,52** | 88 → **86** | 28 → **31** | 18 → 19 | **237 → 237** |
    /// | **P010** (el plano ilegible) | 12 → 36 | 94 → **88** | – | – | 3 → 3 | **237,2 → 237,2** |
    ///
    /// ⭐ **El dato que decide**: en P010 el leader máximo queda **idéntico hasta el decimal**.
    /// Triplicar el precio **no movió el defecto ni un milímetro**, y degradó todo lo demás
    /// (−6 de score en P010, +3 cruces, mínimo 88→86). El precio **no era la restricción activa**.
    ///
    /// **Causa: el ALCANCE.** `StepCm 0,8 × MaxStaggerAttempts 12 ≈ 9,6 cm` por eje, y el defecto está
    /// a **23,7 cm**. La cota no puede llegar a su sitio aunque el gradiente sea correcto — subir el
    /// coste solo hace que se muevan MAL las que sí alcanzan. ⇒ el frente es de **COMPOSICIÓN**
    /// (vistas/escala/hoja), no de layout. Detalle: PLAN_LEGIBILIDAD_COTAS §H1.
    ///
    /// ⚠️ Lección de método que costó una corrida: la 1ª ronda se hizo en **Soportación**, el proyecto
    /// más SANO (leader máx 71 mm) — y allí el knob parecía funcionar (14 → 12 auxiliares). *Una A/B
    /// sobre un proyecto sano mide el ruido del sistema, no el efecto de la palanca.*
    ///
    /// El knob se CONSERVA expuesto (R9): es calibrable y su rango es útil para
    /// `--auto-calibrar --por-familia`. REVERT: 12 (comportamiento previo EXACTO).
    /// </summary>
    internal static double ComfortDepthCostPerCm = 12;   // ⛔ A/B 96ª (36 sin alcance) y 98ª (36 CON alcance 24): el defecto no se mueve — bloqueo geométrico, no de precio

    /// <summary>
    /// E9-REJILLA (96ª): al arrancar con menos ortogonales, **RE-PLANIFICAR** la rejilla para las que
    /// quedan en vez de filtrar celdas de la rejilla completa.
    ///
    /// **Por qué**: el filtrado dejaba las celdas en la posición que tenían con 4 vistas ⇒ HUECOS en
    /// la hoja. La A/B de E9 (94ª) lo midió: eje **Layout** del Behaviour **88 → 76** (re-medido con
    /// el comparador arreglado; con el roto parecía 88 → 73). El score subía y el plano se alejaba del
    /// delineante — un plano con agujeros no se parece al suyo por muy despejado que esté.
    ///
    /// ⚠️ **ON, pero HOY ES INERTE**: solo actúa cuando alguien pide menos de 4 ortogonales, y el
    /// único que lo pide es `EnableMinimalViewStart`, que está **OFF** con su A/B en contra. Es decir:
    /// esto NO cambia ningún plano por sí solo — prepara el terreno para que el recorte de vistas
    /// vuelva a intentarse **sin** el defecto que lo hundió. REVERT: false (recorte de antes).
    /// </summary>
    public static bool EnableRegridOnFewerViews = true;

    /// <summary>
    /// PODA DE VISTAS MUDAS (96ª, petición del usuario): *«si tras la clasificación de cotas hay
    /// vistas a las que no se atribuye ninguna, esas vistas deben desaparecer»*, con el criterio
    /// **por NIVEL** que el propio usuario refinó: en **montaje** manda la COTA, en **conjunto**
    /// mandan los ELEMENTOS propios.
    ///
    /// ⚠️ **OFF por defecto**: borra vistas ⇒ cambia la composición de todos los planos de estructura
    /// y conjunto, y con ella escalas, layout y banco. Exige su A/B. REVERT: false.
    ///
    /// Lo que la medida del canario dice que pasará al encenderlo (96ª, `20260731_112052`):
    /// · en **conjunto** NO se poda nada — las cuatro ortogonales tienen aristas exclusivas;
    /// · en **montaje** se poda la **Trasera**, que sale con 0 cotas en todos los planos medidos.
    /// Es decir, el efecto será menor de lo que parecía cuando la señal estaba rota — y correcto.
    /// </summary>
    /// ✅ **A/B HECHA (96ª) — ADOPTADO, con la salvedad escrita.** Canario, 25 planos:
    ///
    /// | | Behaviour | Document | Drafting | Layout | Score | Mín | Banco |
    /// |---|---|---|---|---|---|---|---|
    /// | A (OFF) `20260731_112052` | 83 | 74 | 89 | 87 | 96,92 | 88 | – |
    /// | B (ON) `20260731_114910` | **84** | **75** | 89 | 87 | 96,92 | 88 | **verde** |
    ///
    /// **El mecanismo actuó y dejó huella**: nivel conjunto → «las 4 ortogonales tienen arista propia:
    /// no se poda ninguna»; nivel montaje → poda la **Trasera** en E01/E02/E03, declarando lo que
    /// pierde (11, 13 y 4 aristas propias).
    ///
    /// ⚠️ **Salvedad honesta**: **+1 punto está en el borde del ruido** que este mismo proyecto declara
    /// (la tolerancia del gate R1 es 1 pto). El veredicto sólido es **«no regresa»**; la mejora apunta
    /// pero **no es concluyente con un solo proyecto**. Confirmarlo en el Depósito antes de darlo por
    /// firme. Score y banco idénticos: borrar una vista sin cotas no quita ningún defecto, así que el
    /// score no podía moverse — y por eso el juez que decide aquí es el Behaviour, no él.
    ///
    /// Contraste con E9, que hacía lo contrario: allí se recortaba **antes** de acotar, con criterio
    /// único y dejando huecos ⇒ Document 77→72. Aquí se poda **después**, con criterio por nivel y
    /// re-planificando la rejilla ⇒ Document 74→75. La diferencia no es el recorte: es **cuándo, con
    /// qué criterio y rellenando el hueco**.
    public static bool EnablePruneMuteViews = true;

    /// <summary>
    /// ⭐ **PODA ANTES DE COLOCAR** (97ª, orden del usuario): *«primero se deben extraer las cotas,
    /// después clasificarlas cada una en la vista donde se va a dibujar, después descartar las vistas
    /// que no tengan cotas visibles asociadas y ya después es cuando se calcula la colocación de
    /// vistas y cotas sobre el plano»*.
    ///
    /// Con este flag a `true` la decisión de poda se toma **dentro de la escalada**, en cuanto las
    /// cotas existen, y las vistas supervivientes se re-reparten la hoja. Con él en `false` —el
    /// **valor vigente**— se conserva la poda tardía de la 96ª (borrar al final) con su suelo de 3.
    ///
    /// ⛔ **MEDIDO DOS VECES, y las dos veces se dejó apagado** (97ª). La 2ª A/B se corrió a petición del
    /// usuario **después** de arreglar el umbral de ancla (§22.5) — porque la 1ª había juzgado esta
    /// regla con el terreno en contra: al no crecer de hoja el plano se quedaba a 1:20, y allí el
    /// umbral viejo (0,3 cm de PAPEL = 6 cm de modelo) borraba las anclas.
    ///
    /// **2ª A/B (canario, con el umbral ya corregido)**: la predicción se cumplió — la cobertura de
    /// unión **deja de caer** (E03 vuelve a 1 de 4 · 2 de 6, score **96**, igual que podando al
    /// final). Pero el Behaviour queda en **83·74·88·88** frente a **84·75·88·88**, y el banco no
    /// mejora ⇒ **no aportaba** en aquel régimen, que no es lo mismo que **dañar**.
    ///
    /// ⛔ **1ª A/B (con el umbral de ancla aún en papel)**: las dos variantes dieron lo mismo, y las
    /// dos peor que podar al final:
    ///
    /// | | Behaviour · Doc · Draft · Layout | banco | E03: unión Y / Z | score E03 |
    /// |---|---|---|---|---|
    /// | Poda TARDÍA + suelo 3 | **84 · 75 · 89 · 87** | **OK** | 1 de 4 · 2 de 6 | **96** |
    /// | Previa v1 (regenera cotas) | 83 · 74 · 88 · 87 | rojo ×2 | 2 de 4 · 3 de 6 | 94 |
    /// | Previa v2 (mueve, no regenera) | 83 · 74 · 88 · 87 | rojo ×1 | 2 de 4 · 3 de 6 | 94 |
    ///
    /// ⭐ **EL MECANISMO — no es que se pierdan cotas al borrar la vista: es que el plano DEJA DE
    /// CRECER DE HOJA.** Trazado en el log de E03:
    /// · **Tardía**: 4 vueltas — A3 1:20 con conflicto → redistribución a 1:25 revertida por la
    ///   guardia → sigue el conflicto → **crece a A2** → cabe a **1:10**.
    /// · **Previa**: 1 vuelta — se poda, las 3 supervivientes se reparten la hoja, **ya cabe en A3
    ///   a 1:20** y el bucle termina.
    /// El hueco de la vista muda actuaba como **presión que empujaba la escalada**, y era la hoja
    /// mayor la que daba sitio a las cotas de unión. Como `unionCoverage` se sobrescribe en cada
    /// vuelta, el informe refleja **la última**: en tardía la de A2, en previa la de A3.
    /// ⇒ Es una disyuntiva de OFICIO, no un bug: hoja A2 con una vista muda y más cotas de montaje,
    /// o hoja A3 sin vista muda y menos. Mientras nadie la decida, manda el juez: el banco.
    ///
    /// **El régimen de la 96ª con el suelo de 3 de la 97ª** es el validado por los dos jueces.
    /// Con `true` se decide dentro de la escalada. El mecanismo entero se conserva —y su rejilla
    /// estándar para N vistas es reutilizable— por si se decide preferir la hoja menor.
    /// ♻️ **RE-ABIERTO Y RE-CERRADO en la 28ª (orden del usuario)**: su condición de reapertura
    /// —*«si se decide preferir hoja menor»*— se cumplió al adoptar **S1**, y su −1 de Document
    /// era de un régimen que ya no existe. **3ª A/B** (B `20260805_111233` vs A `_110115`, con
    /// las 3 rutas bajo contrato + S1 + techo 1):
    /// · ✅ **Cumple lo que promete**: un plano deja de crecer de hoja y otro baja de 3 a 2
    ///   escalones (`crecimientos` 3×1+1×3 → 2×1+1×2).
    /// · ⛔ **Y lo sigue pagando igual**: score **E01 81→79** · warnings E03 5→6 (E02 mejora 1) ·
    ///   y **Document E03 90→85 (−5)** — los otros 9 planos emparejados, idénticos.
    /// · ⚠️ **El promedio lo escondía**: los cuatro ejes globales salen IGUALES (82·69·88·89) —
    ///   el −5 de un plano entre diez redondea a cero. La regla de la casa, otra vez: *un
    ///   promedio no protege del daño concentrado*; el veredicto es el cierre plano a plano.
    /// ⇒ **CERRADO con DOS medidas en DOS regímenes distintos** (97ª y 28ª): el mecanismo funciona
    /// —ahorra hoja— pero **el precio en Document no era del régimen viejo, es suyo**: al podar
    /// antes se documenta con menos vistas, y eso ALEJA del delineante (misma raíz que E9).
    /// No se reabre sin una señal NUEVA: que el pruner respete Required (PENDIENTES §1.7-ter).
    /// REVERT: false.
    /// </summary>
    public static bool EnablePrunePreLayout = false;

    /// <summary>Ortogonales que SOBREVIVEN a la poda previa, para que la vuelta siguiente de la
    /// escalada planifique la rejilla con ellas. null = rejilla completa (comportamiento previo).
    /// Mismo patrón que <see cref="MinimalViewsAllowed"/>: estado por hoja, fijado y limpiado por
    /// la propia escalada.</summary>
    internal static HashSet<string>? SurvivingOrthoNames;

    /// <summary>Cuántas ortogonales quitó la poda PREVIA en la hoja en curso. Existe por la regla de
    /// la casa que costó dos A/B: *un flag ON no es un flag que actúa*, y la prueba de que actuó
    /// tiene que quedar en el artefacto — aquí alimenta la estadística `vistas_podadas`, que es con
    /// la que se atribuye plano a plano el efecto de esta regla.</summary>
    internal static int PrunedPreLayoutCount;

    // ⚰️ **`EnableHoleViewSelection` BORRADO (31ª, orden del usuario)** — con el flag se van
    // `RequiredHoleView`, `LastHoleViewNote` y la reposición-parche de ~666.
    // · Su A/B (98ª) fue **NEGATIVA**: sustituía la vista equivocada (Fijacion 80 Doc 85→68).
    // · Su relevo está **adoptado y vivo**: `ArbitrationRequiredView` → `ViewAuthorityEngine`,
    //   que conserva AÑADIENDO en vez de sustituir (100.3, en producción).
    // · Y lo que obligó a BORRARLO en vez de dejarlo apagado: no estaba solo OFF, era **INERTE
    //   POR CONSTRUCCIÓN** — sus dos consumidores exigían `!EnableCompositionAuthority` y
    //   `!EnableGlobalViewAssignment`, ambos ON desde la 27ª y la 79ª. Encenderlo no habría
    //   hecho nada y quien lo midiera habría concluido que el mecanismo da igual: **trampa de
    //   medida**, peor que un hueco. Relato: HISTORIAL §31 · PENDIENTES §0.4.

    /// <summary>
    /// P1 de PLAN_DETALLE_DELINEANTE (98ª): la vista de detalle se coloca respecto a su ORIGEN
    /// (candidata libre más cercana/alineada al centro de la valla, `DetailPlacementPlanner` en
    /// Core) en vez de a la primera libre del orden fijo — el «Detalle E» con diagonales
    /// kilométricas de P010. PREFERENCIA con vía de escape: solo reordena candidatas YA libres;
    /// los reintentos y renuncias del buscador no cambian.
    ///
    /// 📊 **A/B 98ª (A `20260803_085845` OFF · B `20260803_090855` ON): INERTE EN LA SALIDA FINAL,
    /// SIN DAÑO.** El planner actuó las 8 veces y eligió mejor donde había alternativas (P010
    /// vueltas tempranas: 31,4→24,3 cm · 20,4→22,8 por alineación), pero en la configuración
    /// FINAL de P010 solo quedaba UNA candidata libre por detalle ⇒ misma posición, banco 25
    /// IGUALES. `detail_blocking_reason = single_free_candidate`: **la limitación es el CONJUNTO
    /// de 6 posiciones fijas, no la política de elección**. Se reactiva cuando P1.b enriquezca
    /// las candidatas (anillo/malla alrededor del origen) — ahí la elección tendrá material.
    /// </summary>
    public static bool EnableDetailPlacementPlanner = false;

    /// <summary>
    /// 🪧 ORDEN DEL USUARIO (99ª, 03-08): la banda de información de pieza **no se coloca** en los
    /// planos de fabricación hasta nueva orden. El mecanismo entero se CONSERVA (planner de Core,
    /// QA de tabla, reserva de franja) — este flag solo salta la colocación en
    /// `RecreatePartInfoTable`, que devuelve null = el camino «sin tabla» que ya existía. Para
    /// recolocarla: true.
    /// </summary>
    public static bool EnablePartInfoTable = false;

    // ⚰️ `RequiredHoleView` y `LastHoleViewNote` BORRADOS con su flag (31ª): eran el estado y la
    // traza de la reposición-parche. La exigencia de taladros vive en `ArbitrationRequiredView`.

    /// <summary>Nombre de vista estándar → orientación del dominio. Fuente única para quien tenga
    /// una vista COM en la mano y necesite saber qué mira (la usa el árbitro para llevar la
    /// exigencia de taladros al engine, y la atribución del Ø en el planner de Core).</summary>
    internal static Core.Layout.PlannedViewOrientation? OrientationOfViewName(string? name) =>
        (name ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "frontal"  => Core.Layout.PlannedViewOrientation.Front,
            "lateral"  => Core.Layout.PlannedViewOrientation.Right,
            "superior" => Core.Layout.PlannedViewOrientation.Top,
            "trasera"  => Core.Layout.PlannedViewOrientation.Back,
            _          => null,
        };

    /// <summary>
    /// Ejecuta la poda sobre una hoja ya acotada. **Una sola implementación** para las dos rutas
    /// (estructura/montaje y conjunto) — la divergencia entre caminos es de lo que más ha costado en
    /// este proyecto.
    ///
    /// **Atribución por ANCLA**, nunca por la posición del texto: el optimizador saca los textos
    /// fuera de su vista legítimamente, y contarlos así diría que TODAS las vistas están mudas
    /// (medido en la 96ª: el 100 % de las cotas quedaban sin atribuir). Y **aristas propias** = las
    /// que su `Edge.TransientKey` no repite ninguna otra vista; las curvas sin clave no se pueden
    /// identificar y NUNCA cuentan como propias — dar por única una arista que no se sabe identificar
    /// sería el error que esto existe para evitar.
    /// </summary>
    /// <returns>Nº de vistas borradas.</returns>
    internal static int PruneMuteViews(Sheet sheet, string planoLevel, Action<string> log)
    {
        if (!EnablePruneMuteViews) return 0;

        // Con la poda PREVIA activa esta ya no tiene trabajo: las vistas mudas no llegaron a
        // colocarse. Se conserva el camino porque es el REVERT de un solo interruptor.
        if (EnablePrunePreLayout) return 0;

        var veredicto = DecideMuteViews(sheet, planoLevel, minOrthosAfterPrune: 3, log);
        if (veredicto == null) return 0;
        log($"[Poda] {veredicto.Reason}");
        if (veredicto.ToRemove.Count == 0) return 0;

        // ── 🏛️ 100.5.5: la PodaTardia PROPONE y el engine JUZGA (deja de borrar por su cuenta).
        // El criterio POR NIVEL del usuario (96ª) se conserva: el veto de aristas exclusivas del
        // engine ES el criterio de conjunto (la Trasera de 24 aristas); en MONTAJE manda la COTA
        // — el dato de aristas propias se DECLARA en el motivo pero no veta (vetarlo revertiría
        // las podas E01-E03 medidas +3/+2/+3 en la 97ª). Con el flag OFF, comportamiento exacto.
        IReadOnlyList<string> aBorrar = veredicto.ToRemove;
        if (EnableStructureCompositionAuthority && LastMuteDecisionOrthos is { Count: > 0 } ortosPoda)
        {
            var nivel = (planoLevel ?? "").Trim().ToLowerInvariant();
            var señales = new Core.Layout.ViewAuthoritySignals(
                ortosPoda,
                PruneProposals: veredicto.ToRemove.Select(n => new Core.Layout.AuthoritySignal(
                    n,
                    $"{LastMuteDecisionCotas?.GetValueOrDefault(n) ?? 0} cota(s) por ancla · " +
                    $"{LastMuteDecisionPropias?.GetValueOrDefault(n) ?? 0} arista(s) propia(s) — " +
                    $"nivel {nivel}: {(nivel == "montaje" ? "manda la cota" : "mandan los elementos propios")}")).ToList(),
                ExclusiveInfo: nivel == "conjunto" ? LastMuteDecisionPropias : null,
                MinOrthosFloor: 3);
            var planPoda = Core.Layout.ViewAuthorityEngine.Decide(señales);
            aBorrar = planPoda.SuppressedViews;
            log($"[ViewAuthority] poda({nivel}): " + Core.Layout.ViewAuthorityEngine.Summary(señales, planPoda));
            foreach (var linea in planPoda.AuthorityTrace.Where(t => t.Contains("Poda", StringComparison.OrdinalIgnoreCase)))
                log($"[ViewAuthority]   {linea}");
            foreach (var n in aBorrar) LastAuthorityJudgedPrunes.Add(n);
            if (aBorrar.Count == 0) return 0;
        }

        var borradas = 0;
        foreach (DrawingView vista in sheet.DrawingViews)
        {
            var nombre = SafeName(vista);
            if (!aBorrar.Contains(nombre, StringComparer.OrdinalIgnoreCase)) continue;
            try
            {
                log($"[Poda] Borrando '{nombre}'.");
                vista.Delete();
                borradas++;
                LastPrunedLateNames.Add(nombre); // 100.4: atribución en la traza de composición
            }
            catch (Exception ex) { log($"[Poda] No se pudo borrar '{nombre}': {ex.Message}"); }
        }
        return borradas;
    }

    /// <summary>
    /// La DECISIÓN de poda, separada del borrado (97ª): la usan los dos regímenes — la poda previa,
    /// que solo necesita saber qué vistas no deben nacer, y la tardía, que además borra.
    /// Devuelve null si la hoja no se pudo leer: ante la duda, no se toca nada.
    /// </summary>
    internal static Core.Layout.MuteViewVerdict? DecideMuteViews(
        Sheet sheet, string planoLevel, int minOrthosAfterPrune, Action<string> log)
    {
        try
        {
            var snapshot = SnapshotReader.Read(sheet);
            var ortos = snapshot.Views
                .Where(v => v.Kind == Core.Snapshot.ViewKind.Ortho)
                .ToList();
            if (ortos.Count == 0) return null;

            // Cotas por vista, por ANCLA.
            var cotas = ortos.ToDictionary(v => v.Name, _ => 0);
            foreach (var d in snapshot.Dimensions)
                foreach (var ancla in d.Anchors)
                {
                    var i = Core.Snapshot.SnapshotQueries.OwnerViewIndex(snapshot.Views, ancla);
                    var v = ortos.FirstOrDefault(x => x.Index == i);
                    if (v != null) { cotas[v.Name]++; break; }
                }

            // Aristas EXCLUSIVAS por vista.
            var vecesPorClave = new Dictionary<int, int>();
            foreach (var v in snapshot.Views)
                foreach (var clave in v.Curves.Where(c => c.EdgeKey.HasValue).Select(c => c.EdgeKey!.Value).Distinct())
                    vecesPorClave[clave] = vecesPorClave.TryGetValue(clave, out var n) ? n + 1 : 1;
            var propias = ortos.ToDictionary(
                v => v.Name,
                v => v.Curves.Where(c => c.EdgeKey.HasValue)
                             .Select(c => c.EdgeKey!.Value).Distinct()
                             .Count(c => vecesPorClave[c] == 1));

            // El ORDEN es el de importancia del oficio, el mismo que usa el dedup del pipeline.
            var orden = new[] { "Frontal", "Lateral", "Superior", "Trasera" };
            var enOrden = ortos.Select(v => v.Name)
                .OrderBy(n => { var i = Array.IndexOf(orden, n); return i < 0 ? int.MaxValue : i; })
                .ToList();

            var veredicto = Core.Layout.MuteViewPruner.Decide(
                enOrden, cotas, propias, planoLevel, minOrthosAfterPrune);

            // 100.5.5: el contexto de la decisión queda disponible para la vía de autoridad
            // (PruneMuteViews lo convierte en señales del engine). Solo datos, cero COM extra.
            LastMuteDecisionOrthos = enOrden;
            LastMuteDecisionCotas = cotas;
            LastMuteDecisionPropias = propias;

            // Lo que se pierde se DICE, en la decisión y no solo al borrar: es el dato con el que el
            // usuario tomó esta decisión (una Trasera muda puede llevar 24 aristas exclusivas).
            if (veredicto.ToRemove.Count > 0)
                foreach (var n in veredicto.ToRemove)
                    log($"[Poda] '{n}': {cotas.GetValueOrDefault(n)} cota(s), " +
                        $"{propias.GetValueOrDefault(n)} arista(s) propia(s).");

            return veredicto;
        }
        catch (Exception ex)
        {
            // La poda es un refinamiento: si falla, el plano sale entero. Jamás debe tumbar una hoja.
            log($"[Poda] No se pudo evaluar: {ex.Message} — la hoja se conserva completa.");
            return null;
        }
    }
    // §2.5 — huecos "de oficio": a igual ocupación, las regiones libres se prefieren ARRIBA y a
    // la DERECHA (donde un delineante pone texto) en vez del barrido abajo-izquierda. REVERT: false.
    public static bool EnableNobleFreeRegions = true;

    // ── Plan "planificación visual" (2026-07-20): presión LOCAL en el coste del optimizador ──
    // Cada pareja de textos a menos de LocalPressureRadiusCm paga proporcionalmente a su
    // cercanía: una zona con k cotas apelotonadas paga ~k² parejas ("esta zona está demasiado
    // cargada") y el descenso las reparte hacia el papel libre antes de llegar al solape. Coste
    // invisible para el QA — las guardias siguen mandando sobre cruces/duras.
    // ⚡ MEDIDA Y REVERTIDA (66ª, 2026-07-22): el experimento nº1 del usuario (150 como
    // sustituto del confort, activado 2026-07-20 sin corrida) se validó con la corrida
    // 20260722_071403 + --banco → REGRESIÓN QA-visible: P010 94→88 (6 cruces-linea, warnings
    // 6 > máx 3), pese a mejorar métricas de estilo (alineación 56→94, cruces_aprox 6→2).
    // Aplicado el protocolo de la nota de activación: REVERT a 0 (comportamiento del paquete B
    // exacto) + corrida de confirmación. Sigue calibrable (layout.local_pressure_cost [0,400]);
    // si se retoma, explorar valores bajos (<150) o solo en familias no-Chapa vía calibración.
    public static double LocalPressureCost = 60.0; // ⚡79ª ACTIVADO (usuario) a 60 (bajo — 150 regresó P010 en la 66ª); REVERT: 0
    public static double LocalPressureRadiusCm = 6.0;

    // ── 93ª (petición del usuario): COTAS Y RADIOS DENTRO DEL MARGEN DE LA HOJA ──────────────
    // «que las cotas y radios queden todos dentro del margen de la hoja». El hueco era real y
    // estaba en los DOS lados a la vez: tanto el optimizador como el QA comprobaban «fuera de
    // hoja» mirando SOLO la caja del TEXTO, así que el leader de un radio o la línea de una
    // lineal podían cruzar el borde útil sin coste ni incidencia (la anti-divergencia se
    // cumplía… midiendo mal los dos). Con el interruptor ON:
    //   · el optimizador cuenta la geometría fuera de hoja como violación DURA (dispara escalada
    //     de hoja igual que un solape) + recargo proporcional al desbordamiento;
    //   · el QA emite `fuera-de-hoja` (error, penalización 10) citando los mm que se sale.
    // ⚠️ OFF POR DEFECTO: cambia la salida del generador CALIBRADO y el score, así que su
    // activación exige corrida A/B + `--banco` (protocolo de la casa; ver PENDIENTES §E-geom).
    // Encenderlo es esta línea a `true`. REVERT: false.
    // ⚡ ADOPTADO en la 93ª-sexies, tras ARREGLAR lo que lo bloqueaba. Historia: la A/B de la
    // nocturna (ciclo 5) lo dejó OFF porque destapaba un defecto REAL (P008: geometría 358 mm
    // fuera) que el generador NO sabía corregir — el banco regresaba permanente. La causa era
    // que el rescate solo movía el TEXTO; la línea de cota y sus auxiliares seguían fuera.
    // Con `RescueOutOfSheetGeometry` (acercar la cota a su elemento hasta que su geometría
    // entre) el defecto se CORRIGE en vez de solo reportarse. REVERT: false.
    public static bool EnforceGeometryInsideSheet = true;

    /// <summary>
    /// E9 (93ª-septies) — ARRANQUE MÍNIMO DE VISTAS en el plano de fabricación: empezar con la
    /// principal (+ iso) y **crecer solo por necesidad**, en vez de plantar la rejilla de 4+iso y
    /// repartir cotas después. Petición del usuario (90ª), y con medida propia: el diagnóstico de
    /// esta misma sesión dice que **casi todos los planos llevan de 1 a 4 ortogonales sin una sola
    /// cota** (los conjuntos E01/E02/E03, cuatro cada uno).
    ///
    /// ⚠️ **OFF por defecto**: cambia la composición de TODOS los planos de pieza (y con ella
    /// escalas, layout y banco) ⇒ corrida propia + A/B, un cambio por corrida. Con el flag en false
    /// <see cref="MinimalViewsAllowed"/> se queda null y no se recorta nada.
    ///
    /// ⛔ **A/B HECHA (93ª-octies) — el ARRANQUE mínimo GANA, el CRECIMIENTO como está decidido NO.**
    /// Soportación, 20 planos, tres corridas:
    ///
    /// | | Referencia (OFF) | Mínimo SIN crecer | E9 pleno (22 crecimientos) |
    /// |---|---|---|---|
    /// | Vistas/plano | 3,00 | **2,50** | 3,00 |
    /// | Score medio | 96,05 | **96,45** | 95,85 |
    /// | Score mínimo | 88 | 88 | **86** |
    ///
    /// Lectura: **media vista por plano no aportaba nada** (quitarla SUBE el score 0,4 sin bajar el
    /// mínimo — coherente con el diagnóstico de E9: 1-4 ortogonales sin una sola cota). Pero el
    /// crecimiento devuelve el plano a 3 vistas y encima pierde 0,2 de media y 2 del mínimo.
    ///
    /// **La causa está identificada y es del CRITERIO, no del motor**: la señal «cotas sin vista» se
    /// calculaba por CONTENCIÓN ESTRICTA del texto en la caja de la vista, y el optimizador saca
    /// textos fuera de la vista de forma legítima ⇒ se leían como «información sin expresar» cotas
    /// perfectamente colocadas. (Es el mismo error que la primera versión, que usaba las incidencias
    /// de cobertura: con menos vistas el QA se queja MENOS.)
    /// REVERT aplicado: false. Evidencia: `20260730_133502` (mínimo) y `20260730_134236` (pleno).
    ///
    /// 🔧 **CORREGIDO en la 94ª (PASO 1 del PLAN_EJECUCION_94)**: la atribución cota→vista del
    /// peldaño ya NO va por el texto sino por el **ANCLA** (`InventorDimensions.AnchorPoints` +
    /// `SnapshotQueries.OwnerViewIndex`), que está sobre la geometría dibujada y por tanto cae dentro
    /// de su vista siempre. El log declara las dos señales por separado (`sin-vista(ancla)=…, qa=…`)
    /// para poder atribuir cada crecimiento.
    ///
    /// ⛔ **A/B DE LA 94ª — LA CAUSA ERA REAL, EL TECHO NO ESTÁ AHÍ. REVERT (false).**
    /// Soportación, mismos 20 planos, cuatro configuraciones:
    ///
    /// | Config | Crecim. | Vistas | Score | Mín | Behaviour | Document | Layout |
    /// |---|---|---|---|---|---|---|---|
    /// | Referencia OFF `20260730_102224` | – | 3,00 | 96,05 | 88 | **83** | **77** | **88** |
    /// | (a) `sinVista=0`, decide el QA `20260730_133502` | 2 | **2,50** | **96,45** | 88 | 76 | 72 | 73 |
    /// | (b) `sinVista` por ANCLA, 94ª `20260730_142851` | **4** | 2,55 | 96,15 | 86 | 77 | 74 | 73 |
    /// | (c) `sinVista` por TEXTO, viejo `20260730_134236` | 22 | 3,00 | 95,85 | 86 | n/m | n/m | n/m |
    ///
    /// **La corrección FUNCIONA**: la señal falsa pasa de 7-8 «cotas sin vista» por plano a 0-1, los
    /// crecimientos de **22 → 4** y el score medio recupera 0,3 sobre (c). Pero **ninguna variante
    /// cumple el criterio de aceptación**, y falla siempre el MISMO punto: el eje **Document** del
    /// Behaviour baja (77 → 72/74) y el eje **Layout** se hunde (88 → **73**) en las DOS variantes.
    ///
    /// ⭐ **Lo que eso enseña, y es más valioso que el flag**: quitar vistas **SUBE el score y ALEJA
    /// del delineante**. Es el mismo patrón exacto que la A/B de `EnableRecipeBudget` (score neutro,
    /// Behaviour peor) y es coherente con DELTA-1 — el motor ya hace DE MENOS que el humano (3,5 vs
    /// 8,3 cotas), así que RECORTAR lo aleja más. El QA premia la hoja despejada; el delineante no
    /// dibuja hojas despejadas, dibuja las vistas que hacen falta.
    ///
    /// Y el **Layout 88→73 confirma con número el riesgo que el plan declaró**: al recortar, las
    /// celdas conservan la posición de la rejilla COMPLETA ⇒ **huecos** en la hoja. Ese es el techo
    /// real, no el criterio de crecer ⇒ el único camino con sentido es el **Plan B**:
    /// `ViewLayoutPlanner.PlanPartGrid` re-planificando la rejilla para N vistas (tanda propia, toca
    /// layout calibrado) — con **6 puntos de Layout** en juego (⚠️ eran «15» con el comparador roto de
    /// antes de la 96ª: el método viejo inflaba las penalizaciones ~2-3×; ver la nota de re-medida
    /// al final de este resumen). El «Plan C»
    /// (adoptar solo el arranque reducido) queda **descartado con medida**: es la variante (a), la que
    /// más baja Document (72).
    ///
    /// Con el flag en false el peldaño devuelve false en su primera línea ⇒ la corrección de
    /// atribución es INERTE en la referencia. Verificado además que el refactor de anclas no altera
    /// la extracción: `.decisions.json` byte-idéntico al re-extraer un plano de la referencia.
    ///
    /// 🔄 **RE-MEDIDO en la 96ª con el comparador arreglado** (emparejaba 4 de 11 planos y, en los
    /// conjuntos, el plano SIN cotas). **El veredicto NO cambia —las dos variantes siguen
    /// RECHAZADAS— pero las penalizaciones eran ~2-3× más grandes de lo real**:
    ///
    /// | Variante | método VIEJO | método NUEVO (base Doc 70 / Lay 82) |
    /// |---|---|---|
    /// | (a) arranque mínimo `20260730_133502` | Doc −5 · Lay −15 | **Doc −2 · Lay −6** ⇒ rechazada |
    /// | (b) por ancla `20260730_142851` | Doc −3 · Lay −15 | **Doc −1 · Lay −6** ⇒ rechazada |
    ///
    /// La lectura de fondo aguanta —quitar vistas sube el score y aleja del delineante— pero es
    /// **menos dramática** de lo que decían los números viejos. Y ojo: en (b) el eje Document queda
    /// **dentro de la tolerancia** (−1) y solo lo caza **Layout** ⇒ el hueco de la rejilla es el
    /// defecto dominante, no la composición.
    /// </summary>
    public static bool EnableMinimalViewStart = false;

    /// <summary>
    /// Vistas ortogonales PERMITIDAS en la vuelta en curso de la escalada (null = todas). La escribe
    /// el peldaño de crecimiento del builder: arranca con la principal y añade la siguiente que el
    /// <c>MinimalViewPlanner</c> pida. La isométrica nunca se filtra por aquí.
    /// </summary>
    internal static HashSet<string>? MinimalViewsAllowed;

    /// <summary>
    /// Lo último que el conocimiento del delineante DECIDIÓ al componer una pieza (receta/política,
    /// con su estrato y confianza). Lo publica el builder en el log del plano: es la prueba de que el
    /// mecanismo se ejecutó, que la A/B del estrato demostró imprescindible.
    /// </summary>
    internal static string? LastConsumptionNotes;
    // Mismo orden que OutOfSheetCost del texto (10000): salirse de la hoja es igual de grave lo
    // haga el texto o la línea. El recargo por cm desbordado desempata entre candidatas malas.
    private const double GeometryOutOfSheetCost = 10000;

    // ── plan_evolucion2 F9 v1 (57ª): bucle QA ACTIVO — el peldaño de saturación ──
    // Con true, tras un layout que CABE la escalada mide el pico de presión del campo ya
    // colocado; si supera QaActionSaturationPressure y el builder puede armar la migración
    // agresiva de detalles, se concede UNA vuelta extra con guardia
    // (DimensionLayoutOptimizer.AcceptSaturationRetry: el pico debe BAJAR sin empeorar
    // cruces/leaders/duras — si no, se desarma y se regenera como estaba). Es la acción
    // "zona saturada → crear detalle" del QualityActionAdvisor ejecutada por el bucle.
    // APAGADO por defecto; knob layout.enable_qa_action_loop.
    public static bool EnableQaActionLoop = true; // ⚡79ª ACTIVADO (usuario); REVERT: false
    public static double QaActionSaturationPressure = 1.2;

    // ── plan_evolucion2 F3 v2 (55ª): el optimizador consume el MAPA DE CALOR ──
    // Con true, los puntos de reubicación a regiones libres salen de SheetHeatMap.FindCoolPoints
    // (celdas más FRÍAS del campo: tiene en cuenta también la tinta de líneas/leaders, no solo
    // cajas ocupadas como SheetOccupancyGrid). APAGADO por defecto = comportamiento vigente
    // EXACTO; knob layout.enable_heatmap_free_regions.
    public static bool EnableHeatMapFreeRegions = true; // ⚡79ª ACTIVADO (usuario); REVERT: false

    /// <summary>
    /// Centros de las regiones libres de la hoja para la reubicación de cotas
    /// (<see cref="SheetOccupancyGrid"/>), o null si la función está desactivada o no hay cotas.
    /// Ocupado = cajas de vistas/tablas (obstáculos) + cajas de anotación vigentes.
    /// </summary>
    private static IReadOnlyList<(double X, double Y)>? ComputeFreeRegionPoints(
        LayoutBox sheetInner, IReadOnlyList<ViewObstacles> views, List<DimensionLayoutOptimizer.Item> items)
    {
        if (!EnableFreeRegionRelocation || items.Count == 0) return null;

        var occupied = new List<LayoutBox>(views.Count + items.Count);
        foreach (var v in views) occupied.Add(v.Bounds);
        foreach (var it in items) occupied.Add(it.Box);

        // Tamaño de texto representativo (media de las cajas) para el filtro de "cabe en la celda"
        // y para dimensionar la rejilla. La celda ~2× el alto del texto: fina para localizar
        // huecos, no tanto como para volver el barrido caro.
        var avgW = items.Average(it => it.Box.Width);
        var avgH = items.Average(it => it.Box.Height);
        var cell = Math.Max(3.0, 2.0 * avgH);

        // F3 v2 (plan_evolucion2, 55ª): huecos FRÍOS del mapa de calor — además de las cajas
        // ocupadas, pesa la tinta de las líneas/leaders que las cotas dibujan. Con el
        // interruptor apagado (default), la rejilla de ocupación histórica exacta.
        if (EnableHeatMapFreeRegions)
        {
            var segments = new List<LayoutSegment>();
            foreach (var it in items)
                if (it.Shape != null)
                    segments.AddRange(it.Shape.SegmentsAt(0, 0));

            var heat = SheetHeatMap.Build(
                sheetInner, cell,
                views.Select(v => v.Bounds).ToList(),
                items.Select(it => it.Box).ToList(),
                segments);
            return heat.FindCoolPoints(
                FreeRegionMaxPoints, suppressionRadiusCm: 1.5 * cell,
                preferNobleZones: EnableNobleFreeRegions);
        }

        return SheetOccupancyGrid.FindOpenPoints(
            sheetInner, occupied,
            cellSizeCm: cell, maxPoints: FreeRegionMaxPoints,
            boxWidth: avgW, boxHeight: avgH, suppressionRadiusCm: 1.5 * cell,
            preferNobleZones: EnableNobleFreeRegions);
    }

    /// <summary>
    /// Longitudes ancla→texto (cm) de las cotas con LEADER (radios/⌀): su <see cref="LeaderShape"/>
    /// expone el ancla y el texto. Una sola definición de "longitud de leader", compartida por la
    /// densidad enriquecida (<c>PartDimensionPipeline</c>) y las métricas de presentación del QA
    /// (punto nº12). Las cotas sin leader (lineales/angulares) no aportan.
    /// </summary>
    public static List<double> ReadLeaderLengths(IEnumerable<GeneralDimension> dims)
    {
        var lengths = new List<double>();
        foreach (var dim in dims)
        {
            if (TryGetDimensionShape(dim) is not LeaderShape leader) continue;
            var lx = leader.TextX - leader.AnchorX;
            var ly = leader.TextY - leader.AnchorY;
            lengths.Add(Math.Sqrt(lx * lx + ly * ly));
        }
        return lengths;
    }

    /// <summary>
    /// Geometría que la cota DIBUJA además de su texto, leída de la API — no reconstruida desde
    /// suposiciones. Verificado en vivo contra .idw generados (miniproyecto DimsLineDiag,
    /// 2026-07-08): <c>LinearGeneralDimension.DimensionLine</c> es el <c>LineSegment2d</c> de la
    /// línea de cota REALMENTE dibujada (desplazada a la altura del texto, no la cuerda entre
    /// anclajes) y <c>ExtensionLineOne/Two</c> son las auxiliares reales; en radios el
    /// <c>DimensionLine</c> es el propio leader; en diámetros es el tramo sobre el círculo (el
    /// leader al texto se aproxima anclaje→texto); en angulares es el <c>Arc2d</c> real con
    /// <c>StartAngle</c>/<c>SweepAngle</c>. ÚNICA fuente para el optimizador Y el QA: si
    /// divergieran, el optimizador "resolvería" cruces que el QA no mide o ignoraría los que sí
    /// marca — mismo principio anti-divergencia que TryGetCurveRadiusCm.
    /// </summary>
    static LineSegment2d? TryExtension(Func<object> get)
    {
        try { return get() as LineSegment2d; } catch { return null; }
    }

    /// <summary>Extremo de una línea auxiliar más alejado de la recta de la línea de cota: el del lado de la geometría.</summary>
    static (double X, double Y)? ExtremoGeometria(LineSegment2d? ext, Point2d s, double ux, double uy)
    {
        if (ext == null) return null;
        double D(Point2d p) => Math.Abs((p.X - s.X) * uy - (p.Y - s.Y) * ux);
        var a = ext.StartPoint; var b = ext.EndPoint;
        if (Math.Max(D(a), D(b)) < 1e-6) return null;
        var q = D(a) >= D(b) ? a : b;
        return (q.X, q.Y);
    }

    internal static DimensionShape? TryGetDimensionShape(GeneralDimension dim)
    {
        try
        {
            switch (dim)
            {
                case LinearGeneralDimension linear:
                {
                    if (linear.DimensionLine is not LineSegment2d line) return null;
                    var s = line.StartPoint;
                    var e = line.EndPoint;
                    var dx = e.X - s.X;
                    var dy = e.Y - s.Y;
                    var len = Math.Sqrt(dx * dx + dy * dy);
                    if (len < 1e-9) return null;

                    // Anclajes: extremo del lado de la geometría de las auxiliares REALMENTE dibujadas (cambio del TFG, E-068).
                    // PointOnSheet de la intención falla en las cotas a una arista sin punto, y entonces el anclaje caía en los
                    // extremos de la línea de cota: sus auxiliares no existían ni para el optimizador ni para el QA. Con
                    // kCircularBottom/TopPointIntent devuelve además un punto equivocado (el izquierdo de la circunferencia).
                    // Solo si Inventor no da auxiliares se usa la intención, como antes.
                    double a1X, a1Y, a2X, a2Y;
                    if (ExtremoGeometria(TryExtension(() => linear.ExtensionLineOne), s, dx / len, dy / len) is var (x1, y1)) { a1X = x1; a1Y = y1; }
                    else try { var p = linear.IntentOne.PointOnSheet; a1X = p.X; a1Y = p.Y; }
                    catch { a1X = s.X; a1Y = s.Y; }
                    if (ExtremoGeometria(TryExtension(() => linear.ExtensionLineTwo), s, dx / len, dy / len) is var (x2, y2)) { a2X = x2; a2Y = y2; }
                    else try { var p = linear.IntentTwo.PointOnSheet; a2X = p.X; a2Y = p.Y; }
                    catch { a2X = e.X; a2Y = e.Y; }

                    return new LinearShape(
                        a1X, a1Y, a2X, a2Y,
                        dx / len, dy / len,
                        (s.X + e.X) / 2.0, (s.Y + e.Y) / 2.0);
                }
                case RadiusGeneralDimension radius:
                {
                    var t = radius.Text.Origin;
                    var anchor = TryGetIntentPoint(() => radius.Intent.PointOnSheet)
                        ?? FarthestEndFrom(radius.DimensionLine as LineSegment2d, t.X, t.Y);
                    if (anchor == null) return null;
                    return new LeaderShape(anchor.Value.X, anchor.Value.Y, t.X, t.Y);
                }
                case DiameterGeneralDimension diameter:
                {
                    var t = diameter.Text.Origin;
                    var anchor = TryGetIntentPoint(() => diameter.Intent.PointOnSheet);
                    if (anchor == null) return null;
                    // El DimensionLine de un diámetro es el tramo dibujado SOBRE el círculo —
                    // geometría fija que también ocupa hoja, además del leader al texto.
                    return new LeaderShape(
                        anchor.Value.X, anchor.Value.Y, t.X, t.Y,
                        ToLayoutSegment(diameter.DimensionLine as LineSegment2d));
                }
                case AngularGeneralDimension angular:
                {
                    if (angular.DimensionLine is not Arc2d arc) return null;
                    var t = angular.Text.Origin;
                    return new AngularShape(
                        arc.Center.X, arc.Center.Y, arc.StartAngle, arc.SweepAngle,
                        t.X, t.Y,
                        ToLayoutSegment(TryGetLineSegment(angular, "ExtensionLineOne")),
                        ToLayoutSegment(TryGetLineSegment(angular, "ExtensionLineTwo")));
                }
            }
        }
        catch
        {
            // Sin geometría resoluble: la cota participa solo por su caja de texto, como antes.
        }

        return null;
    }

    private static (double X, double Y)? TryGetIntentPoint(Func<Point2d> get)
    {
        try
        {
            var p = get();
            return (p.X, p.Y);
        }
        catch
        {
            return null;
        }
    }

    private static (double X, double Y)? FarthestEndFrom(LineSegment2d? segment, double x, double y)
    {
        if (segment == null) return null;
        var s = segment.StartPoint;
        var e = segment.EndPoint;
        var ds = (s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y);
        var de = (e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y);
        return ds >= de ? (s.X, s.Y) : (e.X, e.Y);
    }

    private static LayoutSegment? ToLayoutSegment(LineSegment2d? segment)
    {
        if (segment == null) return null;
        var s = segment.StartPoint;
        var e = segment.EndPoint;
        return new LayoutSegment(s.X, s.Y, e.X, e.Y);
    }

    // Las angulares exponen ExtensionLineOne/Two pero pueden devolver null (visto en la 150°
    // recuperada de P010); los radios ni siquiera declaran la propiedad (DISP_E_UNKNOWNNAME).
    private static LineSegment2d? TryGetLineSegment(AngularGeneralDimension angular, string property)
    {
        try
        {
            return property switch
            {
                "ExtensionLineOne" => angular.ExtensionLineOne as LineSegment2d,
                "ExtensionLineTwo" => angular.ExtensionLineTwo as LineSegment2d,
                _ => null,
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Obstáculos reales de una vista: su bbox más las curvas dibujadas, discretizadas en
    /// segmentos (líneas tal cual; círculos/arcos como polilínea; el resto — elipses de vistas
    /// isométricas, splines — como aproximación gruesa inicio→medio→fin). "Invadir la vista"
    /// pasa de "entrar en el rectángulo" a "pisar geometría dibujada": un delineador coloca
    /// cotas en el espacio vacío interior de una vista constantemente y eso no es un defecto.
    /// Si las curvas no se pueden leer, la lista queda vacía y <see cref="ViewObstacles.Invades"/>
    /// recae en el bbox completo (el criterio anterior). Compartido entre el optimizador y el QA.
    /// </summary>
    internal static ViewObstacles? ReadViewObstacles(DrawingView view)
    {
        LayoutBox bounds;
        try
        {
            bounds = InventorViews.Box(view);
        }
        catch
        {
            return null;
        }

        // Fase B: las curvas llegan como CurveInfo (escaneo COM aislado en SnapshotReader, mismo
        // límite 4000 y mismos puntos que el escaneo directo) y la construcción de segmentos es
        // PURA (Core.Snapshot.CurveObstacles) — el criterio de obstáculos ya se puede probar sin
        // Inventor. Nota: si la colección de curvas fallara A MITAD de la enumeración, el reader
        // devuelve las leídas hasta ahí (antes se descartaban todas y se recaía en el bbox entero);
        // en la práctica DrawingCurves se lee entera o lanza al empezar (→ lista vacía = mismo bbox).
        var segments = new List<LayoutSegment>();
        foreach (var curve in SnapshotReader.ReadViewCurves(view))
            CurveObstacles.Append(curve, segments);

        return new ViewObstacles(bounds, segments);
    }

    /// <summary>
    /// Clave de agrupación por (tipo, valor redondeado a 0,1 µm en unidades API). La usa la
    /// deduplicación entre vistas de <c>PartDrawingBuilder</c> para decidir qué borrar y el
    /// analizador de calidad como red de seguridad de que ese paso funcionó — compartida para
    /// que ambos criterios no puedan divergir. Usa el valor corregido si
    /// <c>ValidateAgainstGeometry</c> sobrescribió la Model Dimension. Devuelve null si el tipo
    /// no es de medida comparable o el valor no se puede leer — esa cota no participa.
    /// </summary>
    internal static string? TryGetDimensionValueKey(GeneralDimension dim)
    {
        try
        {
            var type = dim switch
            {
                LinearGeneralDimension   => "lin",
                RadiusGeneralDimension   => "rad",
                DiameterGeneralDimension => "dia",
                AngularGeneralDimension  => "ang",
                _ => null,
            };
            if (type == null) return null;

            return $"{type}_{(long)Math.Round(EffectiveModelValue(dim) * 10000)}";
        }
        catch
        {
            return null;
        }
    }

    // La LÓGICA de envolvente vive en Core (ContourDimensionPlanner, Fase C.4 — con tests);
    // estas son fachadas COM: convierten GeneralDimension → (tipo, valor efectivo) blindando la
    // lectura, y mantienen el API que consumen QA y generador (anti-divergencia: un solo criterio).
    public const double EnvelopeCoverLowerFraction = ContourDimensionPlanner.EnvelopeCoverLowerFraction;
    public const double EnvelopeCoverUpperFraction = ContourDimensionPlanner.EnvelopeCoverUpperFraction;
    public const double DiscAspectRatioMax         = ContourDimensionPlanner.DiscAspectRatioMax;

    public static bool ValueNear(double valueCm, double referenceCm) =>
        ContourDimensionPlanner.ValueNear(valueCm, referenceCm);

    /// <summary>Lectura COM blindada de las cotas hacia el modelo del planner de contorno: tipo
    /// + valor EFECTIVO (OverrideModelValue si ValidateAgainstGeometry corrigió). Las cotas COM
    /// corruptas se omiten (mismo comportamiento que el bucle anterior).</summary>
    internal static List<(ContourDimKind Kind, double ValueCm)> ToContourDims(IEnumerable<GeneralDimension> dims)
    {
        var result = new List<(ContourDimKind, double)>();
        foreach (var dim in dims)
        {
            try
            {
                var kind = dim switch
                {
                    LinearGeneralDimension   => ContourDimKind.Linear,
                    DiameterGeneralDimension => ContourDimKind.Diameter,
                    _                        => ContourDimKind.Other,
                };
                result.Add((kind, EffectiveModelValue(dim)));
            }
            catch { }
        }
        return result;
    }

    /// <summary>
    /// True si la pieza tiene acotado su TAMAÑO TOTAL (necesario para fabricar) — ver
    /// <see cref="ContourDimensionPlanner.IsOverallDimensioned"/> (regla del disco, caso P012).
    /// </summary>
    public static bool IsOverallDimensioned(
        IEnumerable<GeneralDimension> dims, double extentMaxCm, double extentMinCm) =>
        ContourDimensionPlanner.IsOverallDimensioned(ToContourDims(dims), extentMaxCm, extentMinCm);

    /// <summary>
    /// Valor de modelo que la cota MUESTRA de verdad: el corregido por
    /// <c>ValidateAgainstGeometry</c> (<c>OverrideModelValue</c>) cuando la Model Dimension
    /// divergía de la geometría real, o el nominal en caso contrario. Todo lo que compara
    /// valores de cota (dedup, cobertura, redundancia) debe usar esto — comparar contra el
    /// nominal ya sobrescrito reintroduciría el valor desactualizado que se corrigió.
    /// </summary>
    internal static double EffectiveModelValue(GeneralDimension dim)
    {
        try
        {
            if (dim.ModelValueOverridden)
                return dim.OverrideModelValue;
        }
        catch
        {
            // Sin propiedad legible: se usa el valor nominal.
        }

        return dim.ModelValue;
    }

    /// <summary>
    /// Rescate final de textos fuera del borde útil, con la geometría YA actualizada
    /// (<c>sheet.Update</c>): al renderizar, una cota movida puede recolocarse unos milímetros
    /// respecto a la caja que el optimizador trasladó en memoria — las que viven al filo cruzan
    /// el borde y el QA las marca con el error más caro (<c>fuera-de-hoja</c>, −10). Se mide
    /// contra el MISMO borde útil y con la MISMA inflación de caja angular que el QA
    /// (anti-divergencia); una escritura nativa por cota rescatada.
    /// </summary>
    private static void RescueOutOfSheetTexts(
        Application inventorApp, Sheet sheet, List<GeneralDimension> dims, Box2d border,
        IReadOnlyList<ViewObstacles> extraZones, Action<string> log, string logPrefix)
    {
        var left   = border.MinPoint.X + OuterMarginCm;
        var right  = border.MaxPoint.X - OuterMarginCm;
        var bottom = border.MinPoint.Y + OuterMarginCm;
        var top    = border.MaxPoint.Y - OuterMarginCm;
        const double slack = 0.1;

        // Zonas VEDADAS además del borde: las cajas plenas (sin segmentos) de los obstáculos
        // extra — hoy, la tabla de información. Un texto sobre la tabla es información ilegible
        // (solape-tabla): se expulsa por la salida más corta que quede dentro de hoja.
        var vetoes = extraZones.Where(z => z.Segments.Count == 0).Select(z => z.Bounds).ToList();

        // HASTA 3 pasadas con re-render entre ellas: al reescribir Text.Origin, Inventor puede
        // re-renderizar la cota unos milímetros más allá (P017, ⌀240: una sola pasada la movía
        // y el render posterior la devolvía al filo). Se itera hasta que ninguna caja REAL
        // quede fuera (del borde o sobre una zona vedada) o no haya progreso.
        var rescuedTotal = 0;
        for (var pass = 0; pass < 3; pass++)
        {
            try { SheetUpdateMeter.Update(sheet); } catch { }

            var rescued = 0;
            foreach (var dim in dims)
            {
                try
                {
                    var range = dim.Text.RangeBox;
                    var box = InventorSheet.Box(range);
                    if (dim is AngularGeneralDimension)
                        box = box.Inflate(AngularDimensionExtraMarginCm + DimensionTextSafetyMarginCm);

                    double dx = 0, dy = 0;
                    if (box.MinX < left)   dx = left - box.MinX + slack;
                    if (box.MaxX > right)  dx = right - box.MaxX - slack;
                    if (box.MinY < bottom) dy = bottom - box.MinY + slack;
                    if (box.MaxY > top)    dy = top - box.MaxY - slack;

                    // Zonas vedadas: salida más corta (izda/dcha/arriba/abajo) cuya caja
                    // resultante quede dentro del borde útil.
                    if (dx == 0 && dy == 0)
                    {
                        foreach (var veto in vetoes)
                        {
                            if (box.MinX >= veto.MaxX || box.MaxX <= veto.MinX ||
                                box.MinY >= veto.MaxY || box.MaxY <= veto.MinY)
                                continue;

                            var exits = new (double Dx, double Dy)[]
                            {
                                (veto.MinX - box.MaxX - slack, 0),
                                (veto.MaxX - box.MinX + slack, 0),
                                (0, veto.MaxY - box.MinY + slack),
                                (0, veto.MinY - box.MaxY - slack),
                            };

                            foreach (var exit in exits.OrderBy(e => Math.Abs(e.Dx) + Math.Abs(e.Dy)))
                            {
                                var moved = box.Translate(exit.Dx, exit.Dy);
                                if (moved.MinX >= left && moved.MaxX <= right &&
                                    moved.MinY >= bottom && moved.MaxY <= top)
                                {
                                    dx = exit.Dx;
                                    dy = exit.Dy;
                                    break;
                                }
                            }

                            if (dx != 0 || dy != 0) break;
                        }
                    }

                    if (dx == 0 && dy == 0) continue;

                    var origin = dim.Text.Origin;
                    dim.Text.Origin = inventorApp.TransientGeometry.CreatePoint2d(origin.X + dx, origin.Y + dy);
                    rescued++;
                }
                catch { }
            }

            rescuedTotal += rescued;
            if (rescued == 0) break;
        }

        if (rescuedTotal > 0)
            log($"{logPrefix} {rescuedTotal} texto(s) de cota rescatados del borde o de la tabla (recolocación post-render, iterada).");
    }

    /// <summary>
    /// RESCATE DE GEOMETRÍA (93ª-sexies) — la pieza que faltaba para poder ADOPTAR
    /// <see cref="EnforceGeometryInsideSheet"/>.
    ///
    /// El rescate de textos deja la CAJA dentro de hoja, pero la geometría DIBUJADA (línea de
    /// cota y auxiliares) sigue su propia trayectoria: si el optimizador alejó la cota de su
    /// elemento, la auxiliar crece y puede salirse aunque el texto esté dentro. Medido en la A/B
    /// de la nocturna: P008 con una auxiliar de 65 cm y la geometría 358 mm fuera — un defecto
    /// REAL que el QA veía y el generador no sabía corregir (por eso la regla quedó OFF).
    ///
    /// La corrección es la natural del oficio: **acercar la cota a su elemento** hasta que su
    /// geometría quepa. Se busca sobre la recta texto→ancla (la dirección que ACORTA la auxiliar,
    /// nunca una dirección inventada) y se acepta el PRIMER paso que mete la geometría dentro;
    /// si ninguno lo consigue, la cota se deja como estaba y el QA seguirá informando — mejor un
    /// aviso honesto que un movimiento a ciegas.
    /// </summary>
    private static void RescueOutOfSheetGeometry(
        Application inventorApp, Sheet sheet, List<GeneralDimension> dims, Box2d border,
        Action<string> log, string logPrefix)
    {
        if (!EnforceGeometryInsideSheet) return;

        var useful = new LayoutBox(
            border.MinPoint.X + OuterMarginCm, border.MaxPoint.X - OuterMarginCm,
            border.MinPoint.Y + OuterMarginCm, border.MaxPoint.Y - OuterMarginCm);

        _unplaceableGeometry.Clear();
        var rescued = 0;
        var stubborn = 0;
        foreach (var dim in dims)
        {
            try
            {
                if (TryGetDimensionShape(dim) is not DimensionShape shape) continue;
                if (SheetGeometry.OutsideOvershootCm(shape.SegmentsAt(0, 0), useful) <= 0) continue;

                // Dirección de rescate: del TEXTO hacia el ANCLA de la cota — acercarla a su
                // elemento es exactamente lo que acorta la auxiliar desbordada.
                var origin = dim.Text.Origin;
                if (AnchorOf(dim) is not (double ax, double ay)) continue;
                var (vx, vy) = (ax - origin.X, ay - origin.Y);
                var len = Math.Sqrt(vx * vx + vy * vy);
                if (len < 1e-6) continue;
                (vx, vy) = (vx / len, vy / len);

                // Pasos crecientes hasta pegar la cota a su ancla (nunca más allá): el primero
                // que mete TODA la geometría dentro gana.
                double bestDx = 0, bestDy = 0;
                for (var step = 1; step <= GeometryRescueSteps; step++)
                {
                    var reach = len * step / GeometryRescueSteps;
                    var (dx, dy) = (vx * reach, vy * reach);
                    if (SheetGeometry.OutsideOvershootCm(shape.SegmentsAt(dx, dy), useful) > 0) continue;
                    // Y el texto tampoco puede acabar fuera por el rescate.
                    var box = InventorDimensions.TryTextBox(dim);
                    if (box is LayoutBox b && !Inside(b.Translate(dx, dy), useful)) continue;
                    (bestDx, bestDy) = (dx, dy);
                    break;
                }

                if (bestDx == 0 && bestDy == 0)
                {
                    // Ninguna posición del texto la salva: se declara INEVITABLE para que el QA
                    // la reporte como aviso profesional y no como error de colocación.
                    _unplaceableGeometry.Add(dim);
                    stubborn++;
                    continue;
                }

                dim.Text.Origin = inventorApp.TransientGeometry.CreatePoint2d(
                    origin.X + bestDx, origin.Y + bestDy);
                rescued++;
            }
            catch { }
        }

        if (rescued > 0)
        {
            try { SheetUpdateMeter.Update(sheet); } catch { }
            log($"{logPrefix} {rescued} cota(s) acercadas a su elemento para meter su GEOMETRÍA en hoja.");
        }
        if (stubborn > 0)
            log($"{logPrefix} {stubborn} cota(s) con geometría fuera de hoja que NINGÚN acercamiento resuelve " +
                "— condición del plano (vista/escala), no de colocación: el QA las reporta como aviso profesional.");
    }

    /// <summary>
    /// Cotas cuya geometría NO cabe en la hoja se coloque donde se coloque el texto — lo
    /// determina el rescate probando toda la recta texto→ancla. El QA las degrada de ERROR a
    /// aviso profesional: informar de lo inevitable sin convertirlo en regresión del banco.
    /// Se reconstruye en cada plano (identidad de referencia, como el resto del pipeline).
    /// </summary>
    private static readonly HashSet<GeneralDimension> _unplaceableGeometry =
        new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// ⭐ **LA FILA ES UN CONTRATO** (97ª, diseño del usuario). Interruptor del término
    /// `RowViolationCost` del optimizador. Con él en `false`, `RowBandCm` va null en todas las cotas
    /// y la salida es EXACTAMENTE la previa.
    ///
    /// ⛔ **A/B NEGATIVA (98ª, canario `20260803_070403` vs `20260731_141954`)**: los `cruce-linea`
    /// de E01 SUBEN (8→11, score 81→79) en vez de bajar — confinar la cota a su banda le quita al
    /// optimizador la escapatoria vertical y el conflicto reaparece como cruce. Unión intacta
    /// (E01 9/15 · E03 3/6) y Behaviour idéntico (84·75·88·88; E01 Documento 77→79). Para volver a
    /// probarlo: bajar `RowViolationCost` hacia 800 (rango medido [800,2000]) o implementar el paso 3
    /// del reparto (el planificador SUBE de fila cuando no hay sitio), que hoy no existe.
    ///
    /// El reparto de responsabilidades que fija, y que conviene no volver a mezclar:
    /// **1. el planificador decide la fila · 2. el optimizador coloca DENTRO de ella · 3. si no hay
    /// sitio, el planificador sube la cota a la siguiente fila — cambiar de fila es decisión del
    /// planificador, NUNCA del optimizador.**
    /// </summary>
    public static bool EnableRowContract = false;

    /// <summary>
    /// Cotas que traen contrato de fila: hoy, las de POSICIÓN de estructura/montaje, que son las
    /// únicas que nacen de un planificador que decide filas. Lo llena
    /// `StructureDrawingBuilder.AddTargetsToView` al crear cada cota; se vacía por plano, como el
    /// resto del estado del pipeline (identidad de referencia).
    /// </summary>
    internal static readonly HashSet<GeneralDimension> _rowContracted =
        new(ReferenceEqualityComparer.Instance);

    internal static bool IsGeometryUnplaceable(GeneralDimension dim) =>
        _unplaceableGeometry.Contains(dim);

    /// <summary>Nº de acercamientos que se prueban entre el texto y su ancla (el último deja la
    /// cota pegada al elemento). Es una búsqueda acotada, no un descenso.</summary>
    private const int GeometryRescueSteps = 8;

    private static bool Inside(in LayoutBox box, in LayoutBox useful) =>
        box.MinX >= useful.MinX && box.MaxX <= useful.MaxX &&
        box.MinY >= useful.MinY && box.MaxY <= useful.MaxY;

    /// <summary>Punto de ANCLA de una cota (dónde se agarra a la figura), en cm de hoja.
    /// Null si no se puede leer — esa cota no se rescata.</summary>
    private static (double X, double Y)? AnchorOf(GeneralDimension dim)
    {
        try
        {
            GeometryIntent? intent = dim switch
            {
                LinearGeneralDimension l  => l.IntentOne,
                AngularGeneralDimension a => a.IntentOne,
                RadiusGeneralDimension r  => r.Intent,
                DiameterGeneralDimension d => d.Intent,
                _ => null,
            };
            if (intent?.PointOnSheet is not Point2d p) return null;
            return (p.X, p.Y);
        }
        catch { return null; }
    }

    /// <summary>
    /// Aplica el layout ya decidido por <see cref="ComputeDimensionArrangement"/>: como mucho una
    /// escritura nativa (<c>Text.Origin</c>) por cota movida, cero para las que se quedan donde
    /// estaban — restricción crítica (ver CONTEXTO_PROYECTO.md §5: ráfagas de
    /// <c>DLxMoveDrawingDimTextRequest</c> pueden volcar Inventor con un ACCESS_VIOLATION nativo).
    /// </summary>
    public static void ApplyDimensionArrangement(
        Application inventorApp, List<GeneralDimension> dims, DimensionLayoutOptimizer.Result result,
        Action<string> log, string logPrefix)
    {
        var moved = 0;
        for (var i = 0; i < dims.Count; i++)
        {
            var placement = result.Placements[i];
            if (placement.Dx == 0 && placement.Dy == 0) continue;

            try
            {
                var text   = dims[i].Text;
                var origin = text.Origin;
                text.Origin = inventorApp.TransientGeometry.CreatePoint2d(
                    origin.X + placement.Dx, origin.Y + placement.Dy);
                moved++;
            }
            catch (Exception ex)
            {
                log($"{logPrefix} No se pudo reordenar una cota: {ex.Message}");
            }
        }

        log($"{logPrefix} Layout de cotas optimizado: coste {result.InitialScore:F0} → " +
            $"{result.FinalScore:F0} en {result.Passes} pasada(s), {moved} de {dims.Count} cota(s) movida(s).");
    }

    /// <summary>
    /// Compone la pasada de ALINEACIÓN de textos (Core, <see cref="DimensionTextAligner"/>) con
    /// los desplazamientos ya decididos por el optimizador: las cajas finales se alinean en
    /// filas y columnas visuales y el ajuste se suma al Placement de cada cota — el llamador
    /// escribe después todo de una vez (una escritura nativa por cota movida, restricción §5).
    /// </summary>
    private static void ComposeTextAlignment(
        List<DimensionLayoutOptimizer.Item> items, DimensionLayoutOptimizer.Result result,
        Box2d border, double textHeightCm, Action<string> log, string logPrefix)
    {
        if (items.Count < 2) return;

        try
        {
            var sheetInner = new LayoutBox(
                border.MinPoint.X + OuterMarginCm, border.MaxPoint.X - OuterMarginCm,
                border.MinPoint.Y + OuterMarginCm, border.MaxPoint.Y - OuterMarginCm);

            var boxes = new LayoutBox[items.Count];
            for (var i = 0; i < items.Count; i++)
                boxes[i] = items[i].Box.Translate(result.Placements[i].Dx, result.Placements[i].Dy);

            // Tolerancia de snap: fracción de la altura del texto de esta hoja — siempre menor
            // que el paso entre filas del escalonado (stepCm), así el snap no puede fusionar
            // filas distintas ni deshacer el trabajo del optimizador. El gap es el MISMO que
            // exige el optimizador entre textos: la alineación nunca acerca dos cotas por
            // debajo de lo que él consideró aceptable.
            var adjust = DimensionTextAligner.Align(
                boxes, sheetInner,
                snapTolerance: 0.75 * textHeightCm,
                gap: 2 * MinDimensionTextSpacingCm + DimensionClearanceBoostCm);

            var adjusted = DimensionTextAligner.CountAdjusted(adjust);
            if (adjusted == 0) return;

            for (var i = 0; i < items.Count; i++)
            {
                if (Math.Abs(adjust[i].Dx) < 1e-9 && Math.Abs(adjust[i].Dy) < 1e-9) continue;
                result.Placements[i] = new DimensionLayoutOptimizer.Placement(
                    result.Placements[i].Dx + adjust[i].Dx, result.Placements[i].Dy + adjust[i].Dy);
            }

            log($"{logPrefix} {adjusted} texto(s) de cota alineados en filas/columnas (ajuste fino de presentación).");
        }
        catch (Exception ex)
        {
            log($"{logPrefix} Alineación de textos omitida: {ex.Message}");
        }
    }

    // Densidad de anotaciones de la disposición final: cajas de texto (con su margen de
    // seguridad, ya inflado en los items) frente al espacio útil que dejan vistas, detalles y
    // tabla. Cálculo puro en Core (AnnotationDensity); 0 si algo falla.
    private static double ComputeFinalAnnotationDensity(
        List<DimensionLayoutOptimizer.Item> items, DimensionLayoutOptimizer.Result result,
        Box2d border, IReadOnlyList<ViewObstacles> views)
    {
        try
        {
            var sheetInner = new LayoutBox(
                border.MinPoint.X + OuterMarginCm, border.MaxPoint.X - OuterMarginCm,
                border.MinPoint.Y + OuterMarginCm, border.MaxPoint.Y - OuterMarginCm);

            var boxes = new LayoutBox[items.Count];
            for (var i = 0; i < items.Count; i++)
                boxes[i] = items[i].Box.Translate(result.Placements[i].Dx, result.Placements[i].Dy);

            return AnnotationDensity.Compute(boxes, sheetInner, views.Select(v => v.Bounds).ToList());
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// Bucle común "construir vistas → generar cotas → optimizar → si sobran conflictos y hay
    /// hoja mayor disponible, borrar todo y reintentar en la hoja mayor". Compartido por
    /// <c>PartDrawingBuilder</c> (Retrieve Dimensions) y <c>StructureDrawingBuilder</c> (cotas de
    /// posición): la única diferencia entre ambos es CÓMO se generan las cotas a partir de las
    /// vistas ya construidas, que el llamador aporta vía <paramref name="produceDimensions"/> —
    /// todo lo demás (elegir hoja más grande, borrar vistas/cotas, recalcular escala, aplicar el
    /// layout final) es idéntico. El tamaño de partida es el que ya tenga <paramref name="sheet"/>
    /// (fijado antes por <see cref="ChooseSheetSizeAndScale"/>); esta función solo escala HACIA
    /// ARRIBA si el nº real de cotas no cabe sin conflictos en ese tamaño — así el tamaño de hoja
    /// queda determinado por la cantidad real de cotas, no por una estimación previa del bbox.
    /// Tras aplicar el layout final corre <see cref="DrawingQualityAnalyzer"/> (QA de solo
    /// lectura, no vuelve a tocar el plano) y devuelve su informe — el llamador decide si lo
    /// persiste junto al .idw.
    /// </summary>
    /// <summary>
    /// Construye las vistas de un plano y devuelve (vistas ACOTABLES, TODAS las vistas). El
    /// desacople del builder de vistas permite que el mismo bucle de escalada/optimización/QA sirva
    /// tanto para el layout ortogonal estándar (5 vistas) como para el de chapa (desarrollo +
    /// isométrica plegada) sin duplicar toda la mecánica. Se invoca en cada vuelta de la escalada
    /// (con la escala ya recalculada para el nuevo tamaño de hoja).
    /// </summary>
    public delegate (DrawingView[] DimensionableViews, DrawingView[] AllViews) BuildViewsDelegate(
        Sheet sheet, double orthoScale, double isoScale);

    /// <summary>Builder de vistas estándar (rejilla de 5 vistas + isométrica) como
    /// <see cref="BuildViewsDelegate"/> — el layout de siempre para piezas y estructuras. Con
    /// <paramref name="profile"/> (plan v4 Fase 2), la INTENCIÓN del perfil decide: vistas
    /// permitidas (<c>Views.AllowedViewNames</c>/<c>IncludeIsometric</c>) y SECCIONES
    /// (<c>Sections</c> — la A-A corta la Frontal y ocupa la celda de la Trasera). Sin perfil o
    /// con los defaults, el resultado es EXACTAMENTE el de siempre.</summary>
    public static (DrawingView[] DimensionableViews, DrawingView[] AllViews) BuildStandardGridViews(
        Application inventorApp, Sheet sheet, _Document modelDocument, double orthoScale, double isoScale, Action<string> log,
        IPlaneProfile? profile = null)
    {
        var geometry = inventorApp.TransientGeometry;
        var border = InventorSheet.Box(sheet.Border.RangeBox);

        var planned = ViewLayoutPlanner.PlanStandardGridViews(border, null, OuterMarginCm, DimensionMarginCm);
        // 90ª (cambio 3): la política `uso-seccion` del delineante puede HABILITAR el planner de
        // secciones (dirección solo positiva; el requisito de oclusión del perfil se mantiene —
        // la política abre la puerta, los componentes ocultos deciden si la A-A procede).
        var sections = profile != null
            ? SectionPlanner.Plan(planned, Core.VirtualDrafter.PolicyConsumptionGate.EffectiveSections(profile.Sections))
            : new List<PlannedSection>();
        // Las vistas se crean TODAS (la Trasera incluida): la señal de oclusión que decide si
        // la sección procede necesita la vista de ORIGEN ya renderizada (plan v5 Fase 1). Si
        // la sección procede, la Trasera se borra y la sección ocupa su celda.
        // I2/E2 (Document Strategy Engine): el conocimiento del delineante puede SOBRESCRIBIR
        // IncludeIsometric del perfil (EffectiveViews) — SOLO con el consumo ACTIVO
        // (--con-delineante); OFF = perfil tal cual = salida idéntica.
        IReadOnlyList<PlannedViewCell> cells = profile != null
            ? ViewIntentPlanner.FilterAllowed(planned, Core.VirtualDrafter.PolicyConsumptionGate.EffectiveViews(profile.Views))
            : planned;
        // 100.4: snapshots de la traza de composición (s0 antes de que nadie toque, s1 tras la
        // política del conocimiento). `planned` se REASIGNA en el bloque de supervivientes de
        // abajo — por eso s0 se fotografía aquí y no después.
        LastStdGridPlanned = planned.Where(c => !c.IsIso).Select(c => c.Name).ToList();
        LastStdGridAfterPolicy = cells.Where(c => !c.IsIso).Select(c => c.Name).ToList();

        // ── 🏛️ 100.5.5 (27ª entrega): LA VÍA DE AUTORIDAD DE ESTRUCTURA/CONJUNTO ─────────────
        // El engine decide con el Perfil como SEÑAL (`ProfileAllowed` = el recorte que hoy muta
        // en silencio). PARIDAD: sin Required en estructura (medido 100.4) la decisión coincide
        // con el recorte ⇒ se CONSERVAN las celdas filtradas (geometría exacta de la vía
        // vigente); re-planificar solo si la decisión cambia el conjunto (un Required futuro).
        LastStdGridAuthorityNote = null;
        LastStdGridAuthorityResolved = null;
        if (EnableStructureCompositionAuthority)
        {
            var señales = new Core.Layout.ViewAuthoritySignals(
                LastStdGridPlanned,
                ProfileAllowed: profile != null ? LastStdGridAfterPolicy : null,
                MinOrthosFloor: 3);
            var planAutoridad = Core.Layout.ViewAuthorityEngine.Decide(señales);
            var resueltas = planAutoridad.SecondaryViews.ToList();
            var paridad = resueltas.Count == LastStdGridAfterPolicy.Count &&
                          !resueltas.Except(LastStdGridAfterPolicy, StringComparer.OrdinalIgnoreCase).Any();
            if (!paridad)
            {
                planned = ViewLayoutPlanner.PlanStandardGridViews(
                    border, null, OuterMarginCm, DimensionMarginCm, resueltas,
                    includeIso: cells.Any(c => c.IsIso));
                cells = planned;
                sections = profile != null
                    ? SectionPlanner.Plan(planned, Core.VirtualDrafter.PolicyConsumptionGate.EffectiveSections(profile.Sections))
                    : new List<PlannedSection>();
            }
            LastStdGridAuthorityResolved = resueltas;
            LastStdGridAuthorityNote =
                "estructura: " + Core.Layout.ViewAuthorityEngine.Summary(señales, planAutoridad) +
                (paridad ? " · celdas=recorte(paridad)" : " · celdas=re-plan(conjunto cambiado)");
            log($"[ViewAuthority] {LastStdGridAuthorityNote}");
        }

        // ── ⭐ RE-PLANIFICACIÓN PARA LAS SUPERVIVIENTES (97ª, orden del usuario) ──────────────────
        // La poda previa ya decidió qué ortogonales no deben nacer. Aquí NO se filtran celdas —eso
        // es lo que dejaba el hueco y hundía el eje Layout en E9— sino que se planifica la rejilla
        // DE NUEVO para las que quedan: con 3, la tercera ocupa la fila entera; con ≤2, una sola
        // fila a altura completa. Se compone DESPUÉS del filtro del conocimiento a propósito: la
        // receta del delineante decide QUÉ vistas caben y la poda, cuáles de ésas están mudas.
        if (SurvivingOrthoNames is { Count: > 0 } vivas)
        {
            var nombres = cells.Where(c => !c.IsIso && vivas.Contains(c.Name)).Select(c => c.Name).ToList();
            if (nombres.Count > 0)
            {
                planned = ViewLayoutPlanner.PlanStandardGridViews(
                    border, null, OuterMarginCm, DimensionMarginCm, nombres,
                    includeIso: cells.Any(c => c.IsIso));
                cells = planned;
                sections = profile != null
                    ? SectionPlanner.Plan(planned, Core.VirtualDrafter.PolicyConsumptionGate.EffectiveSections(profile.Sections))
                    : new List<PlannedSection>();
                log($"[Vistas] Rejilla re-planificada para {nombres.Count} ortogonal(es) tras la poda previa: " +
                    string.Join(", ", nombres));
            }
        }
        // 100.4: s1b — tras la re-aplicación de la poda persistida (SurvivingOrthoNames). Si no
        // hubo poda, s1b == s1 y la etapa no aporta mutación.
        LastStdGridAfterSurvivors = cells.Where(c => !c.IsIso).Select(c => c.Name).ToList();
        LastStdGridSectionLabels = new List<string>();

        var viewCells  = new List<(DrawingView View, double HalfCellW, double HalfCellH)>();
        var allViews   = new List<DrawingView>();
        var orthoViews = new List<DrawingView>();
        var byName     = new Dictionary<string, DrawingView>();

        foreach (var cell in cells)
        {
            var view = sheet.DrawingViews.AddBaseView(
                modelDocument,
                geometry.CreatePoint2d(cell.CenterX, cell.CenterY),
                cell.IsIso ? isoScale : orthoScale,
                ToComOrientation(cell.Orientation),
                ToComStyle(cell.Style));
            view.Name = cell.Name;

            viewCells.Add((view, cell.CellW / 2.0, cell.CellH / 2.0));
            allViews.Add(view);
            byName[cell.Name] = view;
            if (!cell.IsIso)
                orthoViews.Add(view);
        }

        AdjustScalesToFit(viewCells, log);

        // Secciones planificadas (solo perfiles que las piden). Criterio del delineante (plan
        // v5 Fase 1): con RequireOcclusionSignal la sección solo procede si la vista de origen
        // tiene COMPONENTES OCULTOS (ocurrencias sin curvas visibles — INVENTOR_BUGS
        // §Oclusión); si procede, la Trasera se borra y la sección ocupa su celda. Van a
        // allViews — la escalada debe poder borrarlas y el optimizador/QA verlas como
        // obstáculo — pero NO a orthoViews: el acotado no ancla sobre la sección. Si Inventor
        // rechaza la sección, la Trasera ya se borró: el hueco queda libre (mejor que duplicar).
        foreach (var section in sections)
        {
            if (!byName.TryGetValue(section.SourceViewName, out var source)) continue;

            if (profile!.Sections.RequireOcclusionSignal)
            {
                var occluded = ProbeOccludedOccurrences(modelDocument, source, log);
                if (occluded.Count == 0)
                {
                    log($"[DrawingLayout] Sección {section.Label}-{section.Label} OMITIDA: ningún componente oculto en '{section.SourceViewName}' (la sección no revelaría nada).");
                    continue;
                }
                log($"[DrawingLayout] Sección {section.Label}-{section.Label} PROCEDE: {occluded.Count} componente(s) sin curvas visibles en '{section.SourceViewName}' ({string.Join(", ", occluded.Take(3))}{(occluded.Count > 3 ? "…" : "")}).");
            }

            // La celda de la sección es la de la Trasera: fuera la vista antes de crearla.
            if (byName.TryGetValue("Trasera", out var trasera))
            {
                try { trasera.Delete(); } catch { }
                allViews.Remove(trasera);
                orthoViews.Remove(trasera);
                byName.Remove("Trasera");
            }

            if (TryAddSectionView(inventorApp, sheet, source, section,
                    orthoScale * (profile?.Sections.ScaleFactor ?? 1.0), log) is DrawingView created)
            {
                allViews.Add(created);
                // 100.4: la sección creada se registra para la traza (la etapa Seccion es la
                // única que además de quitar —la Trasera— AÑADE una vista no acotable).
                LastStdGridSectionLabels.Add(section.Label);
            }
        }
        // 100.4: s2 — la composición acotable que sale del builder (tras secciones).
        LastStdGridAfterSections = orthoViews
            .Select(v => { try { return v.Name; } catch { return ""; } })
            .Where(n => n.Length > 0)
            .ToList();

        return (orthoViews.ToArray(), allViews.ToArray());
    }

    /// <summary>
    /// Señal de OCLUSIÓN de una vista de ensamblaje (plan v5 Fase 1, semántica validada por
    /// miniproyecto — INVENTOR_BUGS §Oclusión): ocurrencias de PRIMER NIVEL sin ninguna curva
    /// visible en la vista. `DrawingCurve.ModelGeometry` → `EdgeProxy.ContainingOccurrence`
    /// mapea cada curva a su dueña; las siluetas (otro tipo COM) se ignoran. Piezas (.ipt) o
    /// cualquier fallo COM → lista vacía (sin señal, sin romper).
    /// </summary>
    // Tope de curvas sondeadas por vista en la señal de oclusión (mismo valor que los
    // escaneos de curvas del resto del proyecto).
    private const int MaxOcclusionCurvesScanned = 4000;

    private static List<string> ProbeOccludedOccurrences(_Document modelDocument, DrawingView view, Action<string> log)
    {
        var occluded = new List<string>();
        try
        {
            if (modelDocument is not AssemblyDocument assembly) return occluded;

            var names = new List<string>();
            foreach (ComponentOccurrence occ in assembly.ComponentDefinition.Occurrences)
            {
                try { if (!occ.Suppressed) names.Add(occ.Name); } catch { }
            }
            if (names.Count == 0) return occluded;

            var visible = new HashSet<string>();
            var scanned = 0;
            foreach (DrawingCurve curve in view.DrawingCurves)
            {
                if (++scanned > MaxOcclusionCurvesScanned) break;
                try
                {
                    if (curve.ModelGeometry is EdgeProxy proxy)
                        visible.Add(proxy.ContainingOccurrence.Name);
                }
                catch { }
            }

            foreach (var name in names)
                if (!visible.Contains(name)) occluded.Add(name);
        }
        catch (Exception ex)
        {
            log($"[DrawingLayout] Sonda de oclusión fallida ({ex.Message}) — sin señal.");
            occluded.Clear();
        }
        return occluded;
    }

    /// <summary>
    /// Ejecutor COM de UNA sección planificada: dibuja la línea de corte en un sketch del la
    /// vista de origen (horizontal o vertical por su centro) y llama a <c>AddSectionView</c>
    /// colocando el resultado en la celda planificada. ⚠️ Semántica COM pendiente de
    /// MINIPROYECTO (disciplina INVENTOR_BUGS): ante cualquier rechazo se limpia el sketch, se
    /// registra y el plano continúa SIN sección.
    /// </summary>
    private static DrawingView? TryAddSectionView(
        Application inventorApp, Sheet sheet, DrawingView sourceView, PlannedSection section,
        double scale, Action<string> log)
    {
        DrawingSketch? sketch = null;
        try
        {
            var tg = inventorApp.TransientGeometry;

            // Línea de corte por el CENTRO de la vista de origen, de borde a borde (en
            // coordenadas de hoja; el sketch de una DrawingView acepta geometría en hoja).
            var cx = sourceView.Center.X;
            var cy = sourceView.Center.Y;
            var halfW = sourceView.Width / 2.0;
            var halfH = sourceView.Height / 2.0;

            sketch = sourceView.Sketches.Add();
            sketch.Edit();
            var (p1, p2) = section.HorizontalCut
                ? (tg.CreatePoint2d(cx - halfW, cy), tg.CreatePoint2d(cx + halfW, cy))
                : (tg.CreatePoint2d(cx, cy - halfH), tg.CreatePoint2d(cx, cy + halfH));
            var line = sketch.SketchLines.AddByTwoPoints(p1, p2);
            sketch.ExitEdit();

            // Firma verificada por REFLEXIÓN sobre el interop 2027 (disciplina INVENTOR_BUGS):
            // AddSectionView(ParentView, SectionLineSketch, Position, ViewStyle, [Scale],
            // [ShowLabel], [Name], [Reserved], [FullDepth], [SectionDepth]). Devuelve
            // SectionDrawingView (cast explícito, como DetailDrawingView en AddDetailView).
            var view = (DrawingView)sheet.DrawingViews.AddSectionView(
                sourceView, sketch, tg.CreatePoint2d(section.CenterX, section.CenterY),
                DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle,
                scale, true, $"SECCION {section.Label}-{section.Label}");

            log($"[DrawingLayout] Sección {section.Label}-{section.Label} creada cortando '{section.SourceViewName}' por su centro ({(section.HorizontalCut ? "horizontal" : "vertical")}).");
            return view;
        }
        catch (Exception ex)
        {
            log($"[DrawingLayout] La sección {section.Label}-{section.Label} no se pudo crear ({ex.Message}) — el plano continúa sin ella (validar semántica COM con miniproyecto).");
            try { sketch?.Delete(); } catch { }
            return null;
        }
    }

    /// <summary>Pico de presión del CAMPO YA COLOCADO (F9 v1): cajas de texto trasladadas por
    /// el optimizador + geometrías dibujadas + cajas de vistas/tabla, sobre el mapa de calor.
    /// Puro en memoria — cero COM.</summary>
    private static double ComputePlacedPeakPressure(
        List<DimensionLayoutOptimizer.Item> items, DimensionLayoutOptimizer.Result result,
        Box2d border, IReadOnlyList<ViewObstacles> obstacles)
    {
        var canvas = new LayoutBox(
            border.MinPoint.X, border.MaxPoint.X, border.MinPoint.Y, border.MaxPoint.Y);
        var boxes = new List<LayoutBox>(items.Count);
        var segments = new List<LayoutSegment>();
        for (var i = 0; i < items.Count; i++)
        {
            var p = result.Placements[i];
            boxes.Add(items[i].Box.Translate(p.Dx, p.Dy));
            if (items[i].Shape is DimensionShape shape)
                segments.AddRange(shape.SegmentsAt(p.Dx, p.Dy));
        }

        var heat = SheetHeatMap.Build(
            canvas, cellSizeCm: 5.0, obstacles.Select(o => o.Bounds).ToList(), boxes, segments);
        return heat.PeakPressure;
    }

    public static QualityReport BuildViewsAndArrangeDimensionsWithSheetEscalation(
        Application inventorApp, Sheet sheet, _Document modelDocument, InventorComponentInfo component,
        double orthoScale, double isoScale, Action<string> log, string logPrefix,
        BuildViewsDelegate buildViews,
        Func<DrawingView[], Box2d, List<GeneralDimension>> produceDimensions, QualityChecks checks,
        ViewLayoutKind layoutKind = ViewLayoutKind.StandardGrid,
        Func<IReadOnlyList<ViewObstacles>>? extraObstacles = null,
        Func<DrawingSheetSizeEnum, bool>? tryAlternativeLayout = null,
        IPlaneProfile? profile = null,
        Func<GeneralDimension, double>? semanticWeightFloor = null,
        // F9 v1 (57ª): el builder puede ofrecer armar/desarmar la migración agresiva de
        // detalles para el peldaño de saturación del bucle QA activo. null = sin bucle.
        Func<bool>? armAggressiveDetails = null,
        Action? disarmAggressiveDetails = null,
        // E9 (93ª-septies): «arrancar con menos vistas y crecer por necesidad». El llamador recibe
        // las cotas de la vuelta, sus vistas ortogonales y el informe de QA, y decide con
        // `MinimalViewPlanner` si hace falta UNA vista más. true = armó el crecimiento y el bucle
        // repite en el MISMO tamaño de hoja. null = sin peldaño (comportamiento previo EXACTO).
        Func<List<GeneralDimension>, DrawingView[], QualityReport, bool>? tryGrowViews = null,
        // 97ª (orden del usuario): NIVEL de plano para la PODA ANTES DE COLOCAR. null = no se poda
        // aquí (comportamiento previo EXACTO); el camino de fabricación no lo pasa nunca — allí E9
        // ya midió que recortar aleja del delineante.
        string? prunePreLayoutLevel = null)
    {
        // Estilo del perfil (plan v4 Fase 3): factores sobre la altura de texto y el paso del
        // layout. Sin perfil o con defaults (1,0) el comportamiento es EXACTAMENTE el actual.
        var textHeightFactor = profile?.Style.TextHeightFactor ?? 1.0;
        var spacingFactor    = profile?.Style.SpacingFactor ?? 1.0;

        // Peldaño de REDISTRIBUCIÓN (petición 2026-07-14: "que quepa todo sin solapes es la
        // condición principal"): antes de crecer de hoja, reducir la escala de la figura en la
        // MISMA hoja — el texto no engorda y todo el espacio ganado va a las cotas. Con
        // GUARDIA (§2.4): la vuelta reducida se evalúa contra la disposición previa y se
        // revierte si no baja la presión o empeora cruces/leaders (lección de `_115241`).
        var scaleReductionsLeft = MaxScaleReductionRungs;
        (double OrthoScale, double IsoScale, int Pressure, int Crossings, int LongLeaders)? pendingReduction = null;

        // PERF-5 (93ª): presupuesto de tiempo de ESTE plano — el reloj cubre toda la escalada
        // (pipeline × vueltas + optimizador + QA), que es donde se va el tiempo medido.
        _planeTimeBudgetExceeded = false;
        var planeStopwatch = System.Diagnostics.Stopwatch.StartNew();

        // F9 v1: estado del peldaño de saturación — el pico/QA-visible ANTES del reintento
        // agresivo, y si ya se intentó (una sola concesión por plano).
        (double Peak, int Pressure, int Crossings, int LongLeaders)? pendingQaRetry = null;
        var qaRetryAttempted = false;

        // 97ª: estado del peldaño de PODA ANTES DE COLOCAR. Una sola concesión por plano, como los
        // demás peldaños — sin ese tope, una vista que vuelva a nacer muda haría girar el bucle.
        var prunePreLayoutDone = false;
        // S1 del SheetPlan (100.6, 28ª): UNA sola concesión por plano para cerrar la composición
        // antes de decidir la hoja — es lo que garantiza que el bucle termina.
        var composeBeforeGrowDone = false;
        // S1.1 (29ª): una sola concesión para la válvula «crecer si re-escala» — mismo patrón.
        var s1ScaleRescueDone = false;
        // S3 (30ª): la COTA CULPABLE con la que se creció (su valor como identidad y su coste),
        // para juzgar en la vuelta siguiente si el crecimiento la alivió. La identidad es el
        // VALOR de la cota — el mismo emparejamiento que usa el gate de conservación 100.5.4-A,
        // y sobrevive al borrado/recreación de cotas entre vueltas. Null = no venimos de crecer.
        (string Dim, double Cost)? s3PressureBefore = null;
        // S3-v2 (31ª): «la culpable no se alivió en esta vuelta» ⇒ al crecer, ir directo a la
        // hoja mayor en vez de peldaño a peldaño. Se decide arriba y se aplica en el salto.
        var s3JumpToLargest = false;
        SurvivingOrthoNames = null;
        PrunedPreLayoutCount = 0;
        // 100.4: las listas de la traza de composición se estrenan por plano (la tardía se
        // rellena DESPUÉS de la escalada y se consume antes del plano siguiente).
        LastPrunedPreLayoutNames = new List<string>();
        LastPrunedLateNames = new List<string>();
        LastAuthorityJudgedPrunes = new List<string>(); // 100.5.5: mismo estreno por plano

        // ── 🧭 100.6.1 (28ª): TRAZA DE LA DECISIÓN DE HOJA — observación pura ────────────────
        // La 97ª descubrió que «el tamaño de hoja EMERGE de si las cotas caben», y el gate de 6
        // preguntas responde SÍ a «¿existe otro decisor?» ⇒ antes de que exista un SheetPlan que
        // decida, hay que MAPEAR quién decide hoy — exactamente como la 100.1/100.4 hicieron con
        // la composición. Aquí solo se anota: tamaño elegido de partida, cada peldaño que se
        // dispara con su motivo, cada crecimiento con su disparador, y el tamaño final.
        // Ni una decisión cambia: la corrida de validación debe salir IDENTICAS.
        LastSheetPlanSteps = new List<string>();
        var hojaInicial = "?";
        try { hojaInicial = sheet.Size.ToString(); } catch { }
        LastSheetPlanSteps.Add($"elegida={hojaInicial}");

        while (true)
        {
            // PERF-5: al agotar el presupuesto se DEGRADA una sola vez — los peldaños de refinado
            // (redistribución, reintento QA) se apagan y el optimizador corre sin multi-arranque.
            // La escalada de hoja en sí SIGUE (dejar cotas solapadas por tiempo sería un plano
            // peor, no uno más barato); lo que se recorta son las vueltas extra de pulido.
            if (!_planeTimeBudgetExceeded && PlaneTimeBudgetMs > 0 &&
                planeStopwatch.Elapsed.TotalMilliseconds > PlaneTimeBudgetMs)
            {
                _planeTimeBudgetExceeded = true;
                scaleReductionsLeft = 0;
                qaRetryAttempted = true;
                log($"{logPrefix} GUARDIA DE TIEMPO: el plano lleva {planeStopwatch.Elapsed.TotalSeconds:F0} s " +
                    $"(> {PlaneTimeBudgetMs / 1000:F0} s de presupuesto) — se degrada: sin multi-arranque, " +
                    "sin redistribución ni reintento QA. El plano se termina con el mejor resultado alcanzable.");
            }

            var border = sheet.Border.RangeBox;
            var (orthoViews, allViews) = buildViews(sheet, orthoScale, isoScale);

            // La altura del texto debe fijarse ANTES de crear las cotas: así nacen con el tamaño
            // correcto para esta hoja y su Text.RangeBox ya lo refleja cuando el optimizador lee
            // las cajas. Al escalar de hoja (siguiente vuelta del bucle) se reajusta al tamaño
            // nuevo, que es justo lo que hace crecer el número en las hojas grandes.
            ApplyDimensionTextHeightForSheet(sheet, log, logPrefix, textHeightFactor);

            var dimensions = produceDimensions(orthoViews, border);

            // ── ⭐ PODA ANTES DE COLOCAR (97ª, orden del usuario) ─────────────────────────────────
            // El orden que pidió el usuario: **extraer las cotas → clasificarlas en su vista →
            // descartar las vistas sin cotas → y SOLO ENTONCES colocar**. Este es exactamente ese
            // punto: las cotas ya existen y aún no las ha tocado el optimizador.
            //
            // Por qué importa el CUÁNDO, con la medida de la 97ª delante (eje Document, plano a
            // plano): podando al final —con la hoja ya compuesta— quitar una vista de cuatro daba
            // +2/+3, pero dejar 2 daba +5 y −5 en dos hojas gemelas y dejar 1 daba **−8**. El daño no
            // lo hacía quitar la vista: lo hacía **dejar su hueco**, porque nadie recolocaba. Aquí no
            // hay hueco posible: se borra todo y la vuelta siguiente RE-PLANIFICA la rejilla para las
            // supervivientes (`ViewLayoutPlanner.PlanStandardGridViews(..., orthoNames)`).
            //
            // Por eso el suelo baja a 1 (un plano necesita al menos una vista) en vez del 3 que exige
            // la poda tardía: son dos regímenes distintos y el parámetro lo dice.
            // ⚠️ **SE INTENTÓ PRIMERO LA VÍA FÁCIL Y LA MEDIDA LA TUMBÓ** (97ª, y queda escrito para
            // que nadie la repita): borrar las vistas mudas, borrar las cotas y repetir la vuelta
            // entera con la rejilla nueva. Resultado en el canario: Document 75→**74**, banco en
            // ROJO (E02 97→96, E03 96→94) y —la causa— **cobertura de unión PEOR**: en E03 el eje Y
            // pasó de 1 a 2 tramos sin cota y el Z de 2 a 3. Al regenerar las cotas sobre 3 vistas,
            // el reparto cambia y varias uniones se quedan **sin ancla**. Es el mismo hallazgo que
            // hundió a E9: *decidir la composición ANTES de acotar hace perder cotas.*
            //
            // La vía que SÍ respeta el orden pedido es esta: las cotas se extraen **una sola vez**;
            // se borra únicamente la vista muda —que por definición no tiene ninguna, así que no se
            // pierde nada— y las supervivientes se **MUEVEN** a las celdas de la rejilla
            // re-planificada. Las cotas viajan con su vista (son asociativas) y el optimizador, que
            // corre justo después, las coloca sobre la disposición nueva. Ni se regenera nada ni
            // queda hueco.
            if (EnablePrunePreLayout && !prunePreLayoutDone && prunePreLayoutLevel != null)
            {
                prunePreLayoutDone = true;
                if (DecideMuteViews(sheet, prunePreLayoutLevel, minOrthosAfterPrune: 1, log) is { } veredicto)
                {
                    log($"{logPrefix} [Poda previa] {veredicto.Reason}");
                    if (veredicto.ToRemove.Count > 0)
                    {
                        // El reparto se decide ANTES de borrar nada: sobre un objeto COM ya borrado
                        // `SafeName` devuelve vacío, y filtrar después dejaba la referencia MUERTA
                        // dentro de los arrays (el estreno lo enseñó: «rejilla de 4 ortogonal(es):
                        // Frontal, Lateral, , Superior» — ese hueco era la vista fantasma).
                        var aBorrar = allViews.Where(v => veredicto.ToRemove.Contains(SafeName(v))).ToArray();
                        orthoViews = orthoViews.Except(aBorrar).ToArray();
                        allViews   = allViews.Except(aBorrar).ToArray();

                        var borradas = 0;
                        foreach (var view in aBorrar)
                        {
                            var nombre = SafeName(view);
                            try { view.Delete(); borradas++; LastPrunedPreLayoutNames.Add(nombre); }
                            catch (Exception ex) { log($"{logPrefix} [Poda previa] no se pudo borrar '{nombre}': {ex.Message}"); }
                        }

                        if (borradas > 0)
                        {
                            PrunedPreLayoutCount = borradas;

                            // Re-planificación: las supervivientes se reparten TODA la hoja.
                            var nombres = orthoViews.Select(SafeName).ToList();

                            // ⭐ LA DECISIÓN SE PERSISTE (97ª, corrección del usuario): la poda se
                            // DECIDE una vez, pero el bucle puede reescalar después (peldaño de
                            // escala, crecer de hoja) y `buildViews` reconstruiría la rejilla
                            // COMPLETA — la vista podada RENACÍA, y como la decisión no se repite,
                            // se quedaba muda para siempre. Con el conjunto superviviente publicado,
                            // toda reconstrucción posterior crea SOLO las vivas sobre la rejilla
                            // re-planificada: la información se decide una vez y las fases
                            // siguientes la CONSUMEN, no la rehacen.
                            SurvivingOrthoNames = new HashSet<string>(nombres, StringComparer.OrdinalIgnoreCase);
                            var llevaIso = allViews.Any(v => SafeName(v).StartsWith("Iso", StringComparison.OrdinalIgnoreCase));
                            var plan = ViewLayoutPlanner.PlanStandardGridViews(
                                InventorSheet.Box(border), null, OuterMarginCm, DimensionMarginCm, nombres, llevaIso);

                            var movidas = 0;
                            foreach (var celda in plan)
                            {
                                var vista = allViews.FirstOrDefault(v => string.Equals(SafeName(v), celda.Name, StringComparison.OrdinalIgnoreCase));
                                if (vista == null) continue;
                                try
                                {
                                    vista.Position = inventorApp.TransientGeometry.CreatePoint2d(celda.CenterX, celda.CenterY);
                                    movidas++;
                                }
                                catch (Exception ex) { log($"{logPrefix} [Poda previa] no se pudo mover '{celda.Name}': {ex.Message}"); }
                            }

                            log($"{logPrefix} [Poda previa] {borradas} vista(s) muda(s) fuera y {movidas} " +
                                $"re-colocada(s) en la rejilla de {nombres.Count} ortogonal(es): {string.Join(", ", nombres)} " +
                                "— las cotas NO se regeneran, viajan con su vista.");
                            try { SheetUpdateMeter.Update(sheet); } catch { }
                        }
                    }
                }
            }

            // Compromete la geometría REAL antes de leer nada (26ª tanda, P010 _122824): el
            // RangeBox de la tabla de información recién creada MIENTE hasta el update (causa
            // raíz confirmada en la 23ª) — el optimizador esquivaba una caja falsa y el QA,
            // que sí actualiza, marcaba solape-tabla sobre las cotas ya escritas. Un update por
            // vuelta; el del QA al final se mantiene.
            try { SheetUpdateMeter.Update(sheet); } catch { }

            // El alcance del optimizador escala con la altura de texto de esta hoja (base A3):
            // hojas grandes con texto grande necesitan pasos mayores para separar cotas. El
            // mismo paso define la separación entre filas de la ordenación por tamaño. El
            // perfil puede modularlo (Fase 3; factor 1,0 = el de siempre).
            var stepCm = DimensionOffsetStepCm * Math.Max(1.0, DimensionTextHeightCm(sheet.Size) / 0.35) * spacingFactor;

            // Regla de delineación: menor medida pegada a la vista, mayor al exterior — ANTES de
            // leer las cajas de texto, para que el optimizador parta del orden correcto y su
            // coste de desplazamiento lo preserve.
            OrderLinearDimensionsBySize(inventorApp, dimensions, orthoViews, stepCm, log, logPrefix);

            // Angulares que comparten vértice: cada una a su anillo (el "abanicado" de los
            // ángulos) — también antes del optimizador, por el mismo motivo.
            // Obstáculos extra del llamador (la tabla de información y las vistas de detalle ya
            // creadas por produceDimensions) — una única obtención compartida por el escalonado
            // angular, el optimizador y el QA (anti-divergencia).
            var extraZones = extraObstacles?.Invoke() ?? Array.Empty<ViewObstacles>();

            StaggerAngularDimensionsByVertex(inventorApp, dimensions, stepCm, log, logPrefix, extraZones);

            // Obstáculos de TODAS las vistas, isométrica incluida — una única lectura COM por
            // hoja, compartida entre el optimizador (coste de invadir) y el QA (aviso de invadir).
            var viewObstacles = new List<ViewObstacles>(allViews.Length);
            foreach (var view in allViews)
            {
                if (ReadViewObstacles(view) is ViewObstacles obstacles)
                    viewObstacles.Add(obstacles);
            }

            viewObstacles.AddRange(extraZones);

            var (dims, items, result) = ComputeDimensionArrangement(
                dimensions, border, viewObstacles, log, logPrefix, stepCm, semanticWeightFloor,
                profile?.Style);

            var fits    = !result.NeedsMoreSpace;
            var canGrow = TryGetLargerSheetSize(sheet.Size, out var biggerSize);
            // S3 (30ª): `canGrow` deja de ser de solo lectura — el criterio de parada puede
            // retirar el permiso de crecer cuando el crecimiento anterior no alivió nada.

            // GUARDIA del peldaño de SATURACIÓN (F9 v1): esta disposición es el resultado del
            // reintento con detalles agresivos. Solo se acepta si el PICO de presión bajó sin
            // empeorar nada QA-visible; si no, se desarma y se regenera como estaba.
            if (pendingQaRetry is { } beforeQa)
            {
                pendingQaRetry = null;
                var peakAfter = ComputePlacedPeakPressure(items, result, border, viewObstacles);
                if (DimensionLayoutOptimizer.AcceptSaturationRetry(
                        beforeQa.Peak, beforeQa.Crossings, beforeQa.LongLeaders, beforeQa.Pressure,
                        peakAfter, result.LineCrossings, result.LongLeaders, result.SpacePressure))
                {
                    log($"{logPrefix} QA ACTIVO aceptado (guardia): presión pico {beforeQa.Peak:0.##}→{peakAfter:0.##}, cruces {beforeQa.Crossings}→{result.LineCrossings}, leaders largos {beforeQa.LongLeaders}→{result.LongLeaders}.");
                }
                else
                {
                    log($"{logPrefix} QA ACTIVO revertido (guardia): presión pico {beforeQa.Peak:0.##}→{peakAfter:0.##}, cruces {beforeQa.Crossings}→{result.LineCrossings}, leaders largos {beforeQa.LongLeaders}→{result.LongLeaders} — se regenera sin detalles agresivos.");
                    disarmAggressiveDetails?.Invoke();

                    foreach (var dim in dimensions)
                        try { dim.Delete(); } catch { }
                    if (!(EnableViewReuseOnEscalation && layoutKind == ViewLayoutKind.PartGrid))
                    {
                        foreach (var view in allViews)
                            try { view.Delete(); } catch { }
                    }
                    continue;
                }
            }

            // GUARDIA del peldaño de redistribución (§2.4): esta disposición es el resultado de
            // la reducción de escala de la vuelta anterior. Solo se acepta si la presión de
            // espacio BAJÓ sin empeorar nada QA-visible (cruces, leaders kilométricos); si no,
            // se restaura la escala previa y la escalada sigue su curso (crecer de hoja).
            if (pendingReduction is { } before)
            {
                pendingReduction = null;
                if (DimensionLayoutOptimizer.AcceptScaleReduction(
                        before.Pressure, before.Crossings, before.LongLeaders,
                        result.SpacePressure, result.LineCrossings, result.LongLeaders))
                {
                    log($"{logPrefix} REDISTRIBUCIÓN aceptada (guardia QA): presión {before.Pressure}→{result.SpacePressure}, cruces {before.Crossings}→{result.LineCrossings}, leaders largos {before.LongLeaders}→{result.LongLeaders}.");
                }
                else
                {
                    log($"{logPrefix} REDISTRIBUCIÓN revertida (guardia QA): presión {before.Pressure}→{result.SpacePressure}, cruces {before.Crossings}→{result.LineCrossings}, leaders largos {before.LongLeaders}→{result.LongLeaders} — se restaura la escala {DescribeScale(before.OrthoScale)}.");
                    scaleReductionsLeft = 0;

                    foreach (var dim in dimensions)
                        try { dim.Delete(); } catch { }
                    if (!(EnableViewReuseOnEscalation && layoutKind == ViewLayoutKind.PartGrid))
                    {
                        foreach (var view in allViews)
                            try { view.Delete(); } catch { }
                    }

                    orthoScale = before.OrthoScale;
                    isoScale   = before.IsoScale;
                    continue;
                }
            }

            // Peldaño intermedio de la escalada (30ª tanda): antes de crecer de hoja — o de
            // conservar el mejor resultado en la mayor — el llamador puede cambiar el LAYOUT en
            // el MISMO tamaño (vista gemela para chapas de una vista saturadas: repartir cotas
            // entre dos vistas es más barato y más legible que una hoja mayor). El callback
            // devuelve true solo la primera vez (muta su propio estado); el bucle repite en el
            // mismo tamaño y, si aun así no cabe, la escalada normal continúa.
            if (!fits && tryAlternativeLayout != null && tryAlternativeLayout(sheet.Size))
            {
                log($"{logPrefix} Hoja {sheet.Size}: {result.UnresolvedConflicts} conflicto(s) — reintento en el MISMO tamaño con layout alternativo antes de crecer.");
                // 100.6.1: peldaño que EVITA crecer — parte de la decisión de hoja aunque no la cambie.
                LastSheetPlanSteps.Add($"peldaño:layout-alternativo (conflictos={result.UnresolvedConflicts})");

                foreach (var dim in dimensions)
                    try { dim.Delete(); } catch { }
                // Con reutilización activa las vistas sobreviven también al reintento (v5
                // Fase 4): el builder de chapa reusa por nombre y crea/borra las que cambian
                // (p.ej. aparece la gemela).
                if (!(EnableViewReuseOnEscalation && layoutKind is ViewLayoutKind.SheetMetal
                        or ViewLayoutKind.SheetMetalSingleView))
                {
                    foreach (var view in allViews)
                        try { view.Delete(); } catch { }
                }

                continue;
            }

            // Peldaño de redistribución: la figura baja a la siguiente escala normalizada en
            // la MISMA hoja (delineante: pieza más pequeña, texto igual, aire para las cotas).
            // Va ANTES de crecer de hoja y también rescata al último tamaño (A0 sin crecer).
            if (!fits && scaleReductionsLeft > 0 && TryGetSmallerStandardScale(orthoScale, out var smallerScale))
            {
                scaleReductionsLeft--;
                var isoFactor = smallerScale / orthoScale;
                // Estado QA-visible ANTES de reducir: la vuelta siguiente decide con la guardia
                // si el peldaño se queda o se revierte a estas escalas.
                pendingReduction = (orthoScale, isoScale, result.SpacePressure, result.LineCrossings, result.LongLeaders);
                log($"{logPrefix} Hoja {sheet.Size}: {result.UnresolvedConflicts} conflicto(s) — REDISTRIBUCIÓN: la figura baja de escala {DescribeScale(orthoScale)} → {DescribeScale(smallerScale)} en el mismo tamaño de hoja para dar aire a las cotas (con guardia QA).");

                foreach (var dim in dimensions)
                    try { dim.Delete(); } catch { }
                if (!(EnableViewReuseOnEscalation && layoutKind == ViewLayoutKind.PartGrid))
                {
                    foreach (var view in allViews)
                        try { view.Delete(); } catch { }
                }

                orthoScale = smallerScale;
                isoScale  *= isoFactor;
                continue;
            }

            // ── 🏛️ S1 del SHEETPLAN (100.6, 28ª): CERRAR LA COMPOSICIÓN ANTES DE DECIDIR LA HOJA
            // LA CAUSA, localizada con el mapa `[HojaPlan]`: el peldaño de vistas (`tryGrowViews`,
            // que desde 100.5.4 lleva dentro la SUPRESIÓN INFORMADA) vive DENTRO del bloque
            // `if (fits || !canGrow)` de abajo — es decir, **solo corre cuando el plano YA CABE**.
            // Por eso el mapa observó `crece→kA2 … → peldaño:vistas` en 4 de los 6 planos de
            // Soportación que crecen: la hoja crece PRIMERO y la vista se suprime DESPUÉS. La
            // composición nunca tiene ocasión de evitar el crecimiento.
            //
            // S1 le da esa ocasión, y solo esa: si no cabe y aún se puede crecer, se cierra la
            // composición UNA vez, se repite en el MISMO tamaño y solo si sigue sin caber se crece.
            // No cambia NINGÚN criterio (ni el de supresión, ni el umbral de «no cabe», ni la
            // elección inicial de hoja): cambia el ORDEN, que es lo que el hallazgo señala.
            //
            // TERMINACIÓN: `composeBeforeGrowDone` da UNA sola concesión por plano — el mismo
            // patrón que `alternativeLayoutTried` y `qaRetryAttempted`. Sin ella, un peldaño que
            // pudiera dispararse dos veces haría girar el bucle.
            // COSTE: una pasada extra de QA solo en los planos que no caben (22 % medido) y solo
            // una vez. El QA es de lectura: no toca el plano.
            // ⚠️ OFF por defecto: cambia la salida ⇒ su A/B (PLAN_SHEETPLAN §1: Soportación como
            // primer sujeto, A = `20260805_101159`). REVERT: false.
            // ── 🛑 S3 (30ª): ¿el crecimiento anterior ALIVIÓ? ───────────────────────────────
            // Se evalúa ANTES de todos los peldaños: si venimos de crecer y la presión no bajó
            // por ninguna vía, crecer otra vez tampoco la va a arreglar (P008: 15764 → 23146 →
            // 19923 por A2→A1→A0). El criterio vive en Core con sus tests; aquí se ejecuta y se
            // DECLARA siempre que se evalúa. Con el flag OFF solo traza — nada cambia.
            // Identidad + coste de cada presión de ESTA vuelta (el valor de la cota es la
            // identidad estable entre vueltas: las cotas se borran y se recrean, el valor no).
            string S3Dim(int idx)
            {
                if (idx < 0 || idx >= dims.Count) return $"#{idx}";
                try { return $"{dims[idx].ModelValue * 10:0.#}mm"; } catch { return $"#{idx}"; }
            }
            var s3Now = new Dictionary<string, double>(StringComparer.Ordinal);
            var s3WorstDim = ""; var s3WorstCost = 0.0;
            foreach (var d in result.PressureDetails ?? Array.Empty<DimensionLayoutOptimizer.PressureDetail>())
            {
                var nombre = S3Dim(d.Index);
                if (!s3Now.TryGetValue(nombre, out var prev) || d.UnaryCost > prev)
                    s3Now[nombre] = d.UnaryCost;
                if (d.UnaryCost > s3WorstCost) { s3WorstCost = d.UnaryCost; s3WorstDim = nombre; }
            }
            if (!fits && s3PressureBefore is { } antes)
            {
                // ¿Sigue la culpable entre las presiones, y con qué coste? Ausente = resuelta.
                double? ahora = s3Now.TryGetValue(antes.Dim, out var c) ? c : null;
                var alivio = Core.Layout.SheetEscalationPlanner.GrowthRelievedPressure(antes.Cost, ahora);
                log($"{logPrefix} [S3] tras crecer a {sheet.Size}: la culpable '{antes.Dim}' " +
                    (ahora is { } a ? $"{antes.Cost:F0}→{a:F0}" : $"{antes.Cost:F0}→(resuelta)") +
                    $" ⇒ {(alivio ? "ALIVIÓ (sigue)" : "NO alivió")} · presión total {result.SpacePressure}");
                if (!alivio && EnableGrowthStopsWhenNoRelief)
                {
                    log($"{logPrefix} S3: crecer NO alivió a '{antes.Dim}' (la cota que motivó el crecimiento) — se DETIENE la escalada en {sheet.Size}: crecer más no la arregla.");
                    LastSheetPlanSteps.Add($"peldaño:S3-para-sin-alivio ('{antes.Dim}' {antes.Cost:F0}→{(ahora is { } a2 ? a2.ToString("F0") : "?")})");
                    canGrow = false; // se acepta esta hoja: el bucle cierra por la vía normal
                }
                // 🎯 S3-v2: la MISMA señal, conclusión opuesta — no frenar, SALTAR. La escalada
                // gradual ya demostró que no converge, así que se va directo a la hoja mayor en
                // una vuelta. El destino no cambia (por eso v1 cayó): cambia el CAMINO.
                s3JumpToLargest = !alivio && EnableGrowthJumpsWhenNoRelief;
            }
            s3PressureBefore = null;

            if (!fits && canGrow && EnableComposeBeforeGrow &&
                !composeBeforeGrowDone && tryGrowViews != null)
            {
                composeBeforeGrowDone = true;
                var reportS1 = DrawingQualityAnalyzer.Analyze(
                    component.FileName, sheet, dims, orthoViews, viewObstacles, checks);
                if (tryGrowViews(dimensions, orthoViews, reportS1))
                {
                    log($"{logPrefix} S1: composición cerrada ANTES de decidir la hoja — se repite en {sheet.Size} antes de crecer.");
                    LastSheetPlanSteps.Add("peldaño:composicion-antes-de-crecer (S1)");
                    foreach (var dim in dimensions)
                        try { dim.Delete(); } catch { }
                    if (!(EnableViewReuseOnEscalation && layoutKind == ViewLayoutKind.PartGrid))
                    {
                        foreach (var view in allViews)
                            try { view.Delete(); } catch { }
                    }
                    continue;
                }
            }

            if (fits || !canGrow)
            {
                // ── 🏛️ S1.1 (29ª): la válvula RUIDO vs INFORMACIÓN, en el momento HONESTO ────
                // Solo tras el repeat de S1 (composición cerrada, escalas ASENTADAS): si el plano
                // cabe pero sus vistas quedaron COMPRIMIDAS por celda y la hoja mayor las
                // dibujaría un peldaño estándar más arriba, el crecimiento que S1 evitó compraba
                // ESCALA — se crece igual (el caso Placa Riostra/E03; detalle en el flag).
                // ⚠️ Evaluar ANTES del repeat no funciona y está medido (2 corridas de la 29ª):
                // pre-composición las vistas están a medio comprimir (0,315·0,332 — el punto
                // medio geométrico entre peldaños, √(0,2·0,5)≈0,316) y el veredicto es un cara
                // o cruz; asentadas están a 0,2 y el criterio decide sin ambigüedad.
                if (EnableScaleAwareGrow && fits && canGrow && composeBeforeGrowDone &&
                    !s1ScaleRescueDone && TryGetLargerSheetSize(sheet.Size, out var s11Bigger) &&
                    GrowthWouldRescaleDrawing(sheet, component, orthoViews, layoutKind, log,
                        logPrefix, out var s11Effective, out var s11Predicted))
                {
                    s1ScaleRescueDone = true; // una sola concesión: el bucle termina como siempre
                    log($"{logPrefix} S1.1: el plano cabe pero COMPRIMIDO ({DescribeScale(s11Effective)}) y la hoja mayor lo dibuja a {DescribeScale(s11Predicted)} — el crecimiento evitado compraba ESCALA: se crece.");
                    LastSheetPlanSteps.Add(
                        $"peldaño:S1-cede-por-escala ({DescribeScale(s11Effective)}→{DescribeScale(s11Predicted)})");
                    LastSheetPlanSteps.Add($"crece→{s11Bigger} (S1.1: escala)");

                    foreach (var dim in dimensions)
                        try { dim.Delete(); } catch { }
                    if (!(EnableViewReuseOnEscalation && layoutKind is ViewLayoutKind.PartGrid
                            or ViewLayoutKind.SheetMetal or ViewLayoutKind.SheetMetalSingleView))
                    {
                        foreach (var view in allViews)
                            try { view.Delete(); } catch { }
                    }

                    (orthoScale, isoScale) = RescaleForLargerSheet(sheet, s11Bigger, component, log, logPrefix, layoutKind);
                    continue;
                }

                // Peldaño de SATURACIÓN del bucle QA activo (F9 v1, 57ª): el plano CABE pero el
                // campo pica — una vuelta extra con detalles agresivos, una sola vez por plano,
                // con la guardia de arriba decidiendo si se queda. Apagado: coste cero.
                if (EnableQaActionLoop && !qaRetryAttempted && armAggressiveDetails != null)
                {
                    var peak = ComputePlacedPeakPressure(items, result, border, viewObstacles);
                    if (peak > QaActionSaturationPressure && armAggressiveDetails())
                    {
                        qaRetryAttempted = true;
                        pendingQaRetry = (peak, result.SpacePressure, result.LineCrossings, result.LongLeaders);
                        log($"{logPrefix} QA ACTIVO: presión pico {peak:0.##} > {QaActionSaturationPressure:0.##} con el plano cabido — reintento con migración de detalles AGRESIVA (guardia QA).");

                        foreach (var dim in dimensions)
                            try { dim.Delete(); } catch { }
                        if (!(EnableViewReuseOnEscalation && layoutKind == ViewLayoutKind.PartGrid))
                        {
                            foreach (var view in allViews)
                                try { view.Delete(); } catch { }
                        }
                        continue;
                    }
                }

                if (!fits)
                    log($"{logPrefix} Hoja {sheet.Size}: {result.UnresolvedConflicts} conflicto(s) de cota sin resolver y {result.ExhaustedCandidates} cota(s) en el borde del espacio disponible — se conserva el mejor resultado.");

                // Alineación fina de textos (mejora nº4, 24ª tanda): filas y columnas casi
                // alineadas se ajustan a una línea visual común. El ajuste se COMPONE con los
                // desplazamientos del optimizador ANTES de escribir — sigue habiendo una única
                // escritura nativa por cota (restricción §5).
                ComposeTextAlignment(items, result, border, DimensionTextHeightCm(sheet.Size), log, logPrefix);

                ApplyDimensionArrangement(inventorApp, dims, result, log, logPrefix);

                // Rescate FINAL del borde con la geometría YA renderizada: la caja que el
                // optimizador traslada en memoria se leyó ANTES de mover los textos, y al
                // renderizar una cota puede recolocarse unos milímetros — suficiente para que
                // una que vivía al filo cruce el borde (P012: ⌀1040 a −0,72 cm en `_134129`,
                // la misma mentira de RangeBox pre-update que la tabla de la 26ª).
                RescueOutOfSheetTexts(inventorApp, sheet, dims, border, extraZones, log, logPrefix);

                // 93ª-sexies: y la GEOMETRÍA dibujada, que sigue su propia trayectoria aunque el
                // texto ya esté dentro (ver RescueOutOfSheetGeometry). Con la regla OFF no hace nada.
                RescueOutOfSheetGeometry(inventorApp, sheet, dims, border, log, logPrefix);

                var drawingName = component.FileName;
                var qualityReport = DrawingQualityAnalyzer.Analyze(
                    drawingName, sheet, dims, orthoViews, viewObstacles, checks);
                // La lista de obstáculos puede llevar extras que no son vistas (la tabla de
                // información): la estadística debe contar las vistas REALES del plano.
                qualityReport.Statistics["vistas"] = allViews.Length.ToString();
                // Plano SATURADO (delineante pro §"Hoja y escala"): ni la hoja mayor disponible
                // con su escala resolvió los conflictos — el plano necesita revisión humana o
                // un cambio de estrategia (más detalles, otra distribución). Estadística
                // aditiva: el banco y el resumen la ven; el score ya refleja los conflictos.
                if (!fits)
                    qualityReport.Statistics["plano_saturado"] = "si";
                // PERF-5: el plano terminó DEGRADADO por presupuesto de tiempo — declarado
                // también aquí para que el banco y el resumen lo vean (además del log).
                if (_planeTimeBudgetExceeded)
                    qualityReport.Statistics["presupuesto_tiempo_agotado"] =
                        planeStopwatch.Elapsed.TotalSeconds.ToString("F0") + " s";
                // Densidad de anotaciones de la disposición final (mejora nº8): la saturación
                // real de la hoja queda registrada en el informe.
                qualityReport.Statistics["densidad_anotaciones"] =
                    ComputeFinalAnnotationDensity(items, result, border, viewObstacles).ToString("P0");
                // ── E9 (93ª-septies): CRECIMIENTO DE VISTAS en la MISMA hoja ─────────────────
                // El peldaño que faltaba para «empezar con menos vistas y crecer por necesidad»
                // (petición del usuario, 90ª). Va AQUÍ, junto al reintento QA y por el mismo motivo:
                // la decisión necesita el uso REAL de cada vista y las incidencias de COBERTURA, que
                // solo existen con el QA hecho. El callback decide con `MinimalViewPlanner` (Core,
                // testeado) y devuelve true solo si armó una vista nueva; entonces el bucle repite
                // en el MISMO tamaño de hoja, con el mismo idioma que los demás peldaños.
                if (tryGrowViews != null && tryGrowViews(dimensions, orthoViews, qualityReport))
                {
                    // 100.6.1: peldaño de vistas (E9 / supresión informada) — repite en la MISMA
                    // hoja, así que también forma parte de cómo se llega al tamaño final.
                    LastSheetPlanSteps.Add("peldaño:vistas (repite en la misma hoja)");
                    foreach (var dim in dimensions)
                        try { dim.Delete(); } catch { }
                    if (!(EnableViewReuseOnEscalation && layoutKind == ViewLayoutKind.PartGrid))
                    {
                        foreach (var view in allViews)
                            try { view.Delete(); } catch { }
                    }
                    continue;
                }

                DrawingQualityAnalyzer.LogSummary(qualityReport, log, logPrefix);
                // 100.6.1: la hoja QUEDA decidida aquí — se cierra la traza y se emite. El
                // `aplicada` se lee de la hoja real, no se deduce (misma regla que [Composicion]).
                try
                {
                    var hojaFinal = "?";
                    try { hojaFinal = sheet.Size.ToString(); } catch { }
                    LastSheetPlanSteps.Add($"aplicada={hojaFinal}");
                    var crecimientos = LastSheetPlanSteps.Count(p => p.StartsWith("crece"));
                    LastSheetPlanNote =
                        string.Join(" → ", LastSheetPlanSteps) +
                        $" · crecimientos={crecimientos}" +
                        $" · decisor={(crecimientos == 0 ? "eleccion-inicial" : "escalada")}";
                    log($"{logPrefix} [HojaPlan] {LastSheetPlanNote}");
                    qualityReport.Statistics["hoja_plan"] = LastSheetPlanNote;
                    qualityReport.Statistics["hoja_crecimientos"] = crecimientos.ToString();
                }
                catch { /* la observación jamás tumba la generación */ }
                return qualityReport;
            }

            // PERF-4 (93ª, GATED): con el salto activo, la densidad medida en ESTA hoja predice
            // qué tamaños intermedios seguirán saturados y se salta directo al primero que
            // promete — cada peldaño saltado es una ejecución completa del pipeline que no se
            // paga. Los tamaños saltados se DECLARAN (nunca en silencio).
            if (EnableDensitySheetJump)
            {
                var currentIdx = Array.IndexOf(CandidateSheetSizes, sheet.Size);
                if (currentIdx >= 0 && currentIdx < CandidateSheetSizes.Length - 1)
                {
                    var candidates = new List<SheetCandidate>();
                    for (var i = currentIdx + 1; i < CandidateSheetSizes.Length; i++)
                        candidates.Add(new SheetCandidate(
                            NominalInnerAreaCm2(CandidateSheetSizes[i]),
                            DimensionTextHeightCm(CandidateSheetSizes[i])));

                    var annotationArea = 0.0;
                    foreach (var it in items)
                        annotationArea += Math.Max(0, (it.Box.MaxX - it.Box.MinX) * (it.Box.MaxY - it.Box.MinY));
                    var occupiedArea = 0.0;
                    foreach (var o in viewObstacles)
                        occupiedArea += Math.Max(0, (o.Bounds.MaxX - o.Bounds.MinX) * (o.Bounds.MaxY - o.Bounds.MinY));

                    var rungs = SheetEscalationPlanner.PlanRungs(
                        annotationArea, occupiedArea, DimensionTextHeightCm(sheet.Size), candidates);
                    if (rungs > 1)
                    {
                        var target = CandidateSheetSizes[currentIdx + rungs];
                        log($"{logPrefix} SALTO DE ESCALADA: la densidad predicha condena {rungs - 1} tamaño(s) intermedio(s) ({biggerSize}…) — directo a {target}.");
                        biggerSize = target;
                    }
                }
            }

            // ── 🎯 S3-v2 (31ª): SALTO POR NO-CONVERGENCIA MEDIDA ────────────────────────────
            // El salto de arriba lo decide la densidad PREDICHA; este lo decide un hecho ya
            // MEDIDO: el crecimiento anterior no alivió a la cota que lo motivó. Cuando eso pasa,
            // la escalada peldaño a peldaño no va a converger (P008: 15764→23146→19923 por
            // A2→A1→A0) y los peldaños intermedios son pipelines completos tirados.
            // Se salta al MAYOR, nunca a uno menor que el que ya tocaba: esto solo puede
            // ADELANTAR el destino, jamás rebajarlo — y por eso no repite el error de v1, que
            // cambiaba el destino a la baja.
            if (s3JumpToLargest && CandidateSheetSizes.Length > 0)
            {
                var mayor = CandidateSheetSizes[CandidateSheetSizes.Length - 1];
                if (!Equals(mayor, biggerSize))
                {
                    log($"{logPrefix} SALTO S3: la culpable no se alivió al crecer ⇒ la escalada no converge — directo a {mayor} en vez de {biggerSize}.");
                    LastSheetPlanSteps.Add($"peldaño:S3-salta-a-{mayor}");
                    biggerSize = mayor;
                }
            }

            log($"{logPrefix} Hoja {sheet.Size}: {result.UnresolvedConflicts} conflicto(s) de cota, {result.ExhaustedCandidates} cota(s) en el borde del espacio disponible (coste {result.FinalScore:F0}) — escalando a hoja {biggerSize} para dar más espacio.");
            // 100.6.1: el disparador del crecimiento, atribuido (la pregunta del SheetPlan:
            // ¿POR QUÉ creció esta hoja?). Observación pura.
            LastSheetPlanSteps.Add(
                $"crece→{biggerSize} (conflictos={result.UnresolvedConflicts} · borde={result.ExhaustedCandidates})");

            // ── 🔍 S2-OBSERVACIÓN (30ª): QUÉ cota fuerza el crecimiento ──────────────────────
            // El mapa de la 28ª dice CUÁNTA presión hay; esta línea dice DE QUÉ está hecha —
            // cota a cota, con su tipo y su coste unario. La pregunta que S2 tiene que
            // responder ANTES de tocar el criterio: cuando `conflictos=0 · borde=1`, ¿esa cota
            // «al borde» está apretada de verdad o simplemente eligió el último candidato de su
            // lista (que puede ser una posición cómoda)? Se declara el VALOR de la cota — el
            // índice comparte orden con `dims` por construcción de ComputeDimensionArrangement.
            // Observación pura: nadie la consume; el criterio de «no cabe» sigue INTACTO.
            try
            {
                if (result.PressureDetails is { Count: > 0 } detalles)
                {
                    string Cota(int idx)
                    {
                        if (idx < 0 || idx >= dims.Count) return $"#{idx}";
                        try { return $"'{dims[idx].ModelValue * 10:0.#}mm'"; } catch { return $"#{idx}"; }
                    }
                    var texto = string.Join(" · ", detalles.Take(8).Select(d =>
                        d.Kind == "solape"
                            ? $"{Cota(d.Index)}~{Cota(d.OtherIndex)} solape (coste {d.UnaryCost:F0})"
                            : $"{Cota(d.Index)} {d.Kind} (coste {d.UnaryCost:F0}" +
                              (d.HardConflicts > 0 ? $" · duros={d.HardConflicts}" : "") + ")"));
                    log($"{logPrefix} [S2] presión que fuerza el crecimiento: {texto}" +
                        (detalles.Count > 8 ? $" … y {detalles.Count - 8} más" : ""));
                }
            }
            catch { /* la observación jamás tumba la generación */ }

            // S3 (30ª): se RECUERDA la cota CULPABLE (la de mayor coste) con la que se creció —
            // la vuelta siguiente juzga si el crecimiento la alivió. Único punto donde se crece.
            if (s3WorstCost > 0) s3PressureBefore = (s3WorstDim, s3WorstCost);

            foreach (var dim in dimensions)
                try { dim.Delete(); } catch { }

            // Plan v3 punto 3 + v5 Fase 4: en PartGrid Y CHAPA las vistas SOBREVIVEN a la
            // escalada — la vuelta siguiente las reescala/recoloca por NOMBRE (AddBaseView es
            // de lo más caro del COM; las multi-vuelta del banco son chapas). El emparejado
            // por nombre absorbe los cambios de set (gemela nueva se crea; sobrante se borra).
            // Estructuras conservan el borrado de siempre (resuelven en una vuelta).
            if (!(EnableViewReuseOnEscalation && layoutKind is ViewLayoutKind.PartGrid
                    or ViewLayoutKind.SheetMetal or ViewLayoutKind.SheetMetalSingleView))
            {
                foreach (var view in allViews)
                    try { view.Delete(); } catch { }
            }

            (orthoScale, isoScale) = RescaleForLargerSheet(sheet, biggerSize, component, log, logPrefix, layoutKind);
        }
    }
}
