namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Caja plana alineada a ejes, sin ninguna dependencia COM — permite evaluar posiciones
/// candidatas de texto con aritmética pura en memoria, sin tocar Inventor.
/// </summary>
public readonly record struct LayoutBox(double MinX, double MaxX, double MinY, double MaxY)
{
    public double Width  => MaxX - MinX;
    public double Height => MaxY - MinY;

    public LayoutBox Translate(double dx, double dy) => new(MinX + dx, MaxX + dx, MinY + dy, MaxY + dy);

    /// <summary>
    /// Caja crecida por <paramref name="margin"/> en las cuatro direcciones — para tratar como
    /// "ocupado" más área de la que en realidad ocupa el texto (p.ej. el arco de una cota angular,
    /// que se extiende más allá de su propia etiqueta y que el optimizador no conoce de otro modo).
    /// </summary>
    public LayoutBox Inflate(double margin) => new(MinX - margin, MaxX + margin, MinY - margin, MaxY + margin);

    /// <summary>
    /// True si esta caja invade la otra o queda a menos de <paramref name="gap"/> de ella —
    /// "que no se solapen" no es lo mismo que "que tengan separación".
    /// </summary>
    public bool IntersectsInflated(in LayoutBox other, double gap) =>
        MinX - gap < other.MaxX && MaxX + gap > other.MinX &&
        MinY - gap < other.MaxY && MaxY + gap > other.MinY;

    public bool ContainedIn(in LayoutBox outer) =>
        MinX >= outer.MinX && MaxX <= outer.MaxX && MinY >= outer.MinY && MaxY <= outer.MaxY;
}

/// <summary>
/// Coloca un conjunto de textos de cota resolviendo la colocación como un problema de
/// optimización: cada texto tiene varias posiciones candidatas (la original + desplazamientos
/// escalonados en ambos ejes y sentidos), cada posición tiene un coste (salirse de la hoja,
/// pisar geometría dibujada de una vista, solapar otra cota, cruzar la línea de otra cota,
/// alejarse del elemento acotado) y se busca la combinación de posiciones con coste total mínimo.
///
/// El algoritmo es un descenso coordinado (ICM): partiendo de todas las cotas en su posición
/// original, se recorre cada cota reasignándola a su candidata de menor coste local dadas las
/// posiciones actuales de las demás, y se repite mientras el coste total mejore. Como los
/// costes de pareja son simétricos, cada movimiento local reduce el coste total — el proceso
/// es monótono decreciente y termina siempre (sin aleatoriedad: mismo resultado en cada
/// ejecución).
///
/// Todo ocurre en memoria: esta clase no conoce Inventor. El llamador lee las cajas, las
/// <see cref="DimensionShape"/> (geometría real dibujada de cada cota) y los
/// <see cref="ViewObstacles"/> (curvas reales de cada vista) una vez, ejecuta
/// <see cref="Arrange"/> y aplica los desplazamientos resultantes con una única escritura nativa
/// por cota movida (0 para las que se quedan donde estaban) — imprescindible porque las ráfagas
/// de movimientos de texto de cota pueden volcar Inventor (ACCESS_VIOLATION en SM.dll, ver
/// CONTEXTO_PROYECTO.md §5).
/// </summary>
public static class DimensionLayoutOptimizer
{
    /// <param name="Box">Caja del texto en su posición original (espacio de hoja).</param>
    /// <param name="HorizontalText">Texto más ancho que alto → probablemente cota horizontal →
    /// su eje natural de desplazamiento es Y (perpendicular a la línea de cota). Solo se usa
    /// cuando no hay dirección preferente explícita.</param>
    /// <param name="DirX">Junto a <paramref name="DirY"/>, dirección preferente de desplazamiento
    /// (vector unitario). Angulares: el rayo vértice→texto, para que la etiqueta siga apuntando
    /// al vértice del ángulo que acota. Lineales con línea resuelta: la perpendicular a su línea
    /// de cota real (cambiar de "fila" es el movimiento natural; deslizar a lo largo, el
    /// secundario). (0,0) = sin dirección preferente, candidatas por ejes X/Y de hoja.</param>
    /// <param name="Shape">Geometría que la cota dibuja además del texto (línea de cota +
    /// auxiliares, leader, arco), parametrizada por el desplazamiento del texto — la misma
    /// forma que luego analiza el QA. Sin forma, la cota participa solo por su caja de texto.</param>
    /// <param name="DisplacementWeight">Prioridad de la cota expresada como multiplicador de su
    /// coste de desplazamiento (27ª tanda): las cotas FUNCIONALES (dimensiones generales,
    /// cadenas) llevan peso alto — cuesta más moverlas y el descenso coordinado prefiere ajustar
    /// las auxiliares a su alrededor; el criterio del delineante "conservar las críticas y usar
    /// el resto como material de ajuste" sin prohibiciones duras (una funcional puede seguir
    /// moviéndose si es la única salida de un solape).</param>
    /// <param name="RowBandCm">⭐ **LA FILA ES UN CONTRATO** (97ª, diseño del usuario). Semiancho de
    /// la banda —en cm, medidos PERPENDICULARMENTE a la línea de cota— dentro de la cual esta cota
    /// puede moverse sin romper la escalera de filas que el planificador diseñó. `null` (defecto) =
    /// **sin contrato**: comportamiento idéntico al de siempre, que es el de todas las cotas de pieza.
    ///
    /// **Por qué hacía falta**: `StructurePositionPlanner` decide la fila de cada cota de posición
    /// (`LevelSpans` → `offset = Base + fila × Step`), pero esa intención se perdía al llegar aquí —
    /// este `Item` no tenía campo de fila y la función de coste no tenía término de fila. Peor: el
    /// contrato de <paramref name="DirX"/>/<paramref name="DirY"/> declara que para las lineales
    /// *«cambiar de fila es el movimiento natural»*. El optimizador no ignoraba la escalera: **estaba
    /// diseñado para cruzarla**, porque nadie le había dicho que fuera un contrato.
    ///
    /// ⚠️ Es **coste, no prohibición** — misma doctrina que <paramref name="DisplacementWeight"/>:
    /// una cota puede salirse de su fila si es la única salida de un solape, pero le cuesta
    /// <see cref="Settings.RowViolationCost"/>. El fallo simétrico —dejar dos textos encima por
    /// respetar la fila— sería igual de malo.</param>
    public sealed record Item(
        LayoutBox Box, bool HorizontalText, double DirX = 0.0, double DirY = 0.0,
        DimensionShape? Shape = null, double DisplacementWeight = 1.0,
        double? RowBandCm = null);

    /// <param name="SheetInner">Borde de hoja ya reducido por el margen exterior.</param>
    /// <param name="Views">Obstáculos de cada vista: bbox + curvas reales dibujadas. Invadir =
    /// pisar una curva (o el bbox entero si las curvas no se pudieron leer).</param>
    /// <param name="ViewGap">Separación mínima exigida frente a la geometría de las vistas.</param>
    /// <param name="DimensionGap">Separación mínima exigida entre textos de cota.</param>
    /// <param name="StepCm">Paso de escalonado de cada desplazamiento candidato.</param>
    /// <param name="MaxStepsPerDirection">Nº de pasos probados por eje y sentido.</param>
    /// <param name="OutOfSheetCost">Coste de quedar (parcialmente) fuera del borde útil.</param>
    /// <param name="ViewOverlapCost">Coste por cada vista cuya geometría se pisa.</param>
    /// <param name="DimensionOverlapCost">Coste por cada pareja de cotas solapadas.</param>
    /// <param name="DisplacementCostPerCm">Coste por cm de alejamiento de la posición original
    /// (aproxima "leader largo / lejos del elemento acotado").</param>
    /// <param name="SecondaryAxisCost">Recargo fijo de los candidatos que se mueven por el eje
    /// no natural del texto — a igual distancia se prefiere el eje perpendicular a la cota.</param>
    /// <param name="LineCrossingCost">Coste por cada pareja de cotas cuyas geometrías dibujadas
    /// se cruzan. Menor que <paramref name="DimensionOverlapCost"/>: un cruce de líneas es un
    /// warning de legibilidad, no una colisión de textos — nunca debe ganar a deshacer un solape
    /// real. Un cruce genuinamente estructural (p.ej. dos líneas auxiliares con anclajes
    /// entrelazados) suma el mismo coste a todas las candidatas y no desvía la elección.</param>
    /// <param name="MaxPasses">Tope de pasadas del descenso coordinado (normalmente converge
    /// en 2-3).</param>
    /// <param name="LeaderLengthLowCost">Coste por tramo de longitud de leader (27ª tanda,
    /// propuesta nº8): un leader ≤<see cref="LeaderShortCm"/> no paga nada; los tramos
    /// bajo/medio/alto pagan progresivamente. Siempre &lt; <paramref name="LineCrossingCost"/>:
    /// descruzar dos cotas nunca debe comprarse al precio de un leader kilométrico, pero un
    /// cruce evitable tampoco justifica leaders de más de <see cref="LeaderLongCm"/>.</param>
    /// <param name="RestartCount">Reinicios adicionales del descenso coordinado desde
    /// configuraciones de partida distintas (propuesta nº13: "generar N layouts, elegir el
    /// mejor"). El ICM es un descenso local y puede quedar atrapado en un óptimo local según la
    /// posición de partida; con <c>RestartCount &gt; 0</c> se ejecuta también desde arranques
    /// DETERMINISTAS dispersos y se conserva la disposición de menor coste total. <b>Seguro por
    /// construcción</b>: el arranque 0 es siempre la posición original (el resultado de hoy), así
    /// que el mejor de N nunca puntúa peor que la corrida única — y con el valor por defecto
    /// <c>0</c> el comportamiento es EXACTAMENTE el actual (una sola corrida). Determinista: sin
    /// aleatoriedad, misma salida en cada ejecución (garantía del optimizador). <b>Guardia de
    /// cruces (47ª tanda, recuperación de P019)</b>: un reinicio de menor coste solo sustituye
    /// al vigente si no empeora lo que el QA VE — puede añadir cruces de línea únicamente si a
    /// cambio reduce violaciones duras (fuera de hoja / pisa vista / solape). El QA penaliza
    /// cada cruce como warning pero NO ve los ahorros de desplazamiento/leaders/eje que en la
    /// función de coste lo compensaban; sin la guardia, el multi-arranque "compraba" un cruce
    /// visible con ahorros invisibles, por grandes que fueran (divergencia coste↔score medida
    /// en la 38ª: P019 98→96). Ver <see cref="AcceptRestart"/>.</param>
    /// <param name="FreeRegionPoints">Centros de regiones LIBRES de la hoja (de
    /// <see cref="SheetOccupancyGrid"/>) a los que una cota en conflicto puede REUBICARSE en vez
    /// de pelear por espacio junto a la pieza (plan de evolución, punto nº4). Se añaden como
    /// candidatas EXTRA solo a las cotas cuya reubicación lejana es geométricamente admisible —
    /// radios/diámetros (leader) y textos sin geometría dibujada; NUNCA a lineales o angulares,
    /// cuya línea de cota/arco se estiraría por toda la hoja. La MISMA función de coste arbitra:
    /// un texto solo salta a la región libre si eso baja el coste total (típico: estaba fuera de
    /// hoja o solapando, y el hueco compensa el desplazamiento y el leader). <c>null</c>/vacío
    /// (por defecto) = sin candidatas extra = comportamiento actual idéntico.</param>
    public sealed record Settings(
        LayoutBox SheetInner,
        IReadOnlyList<ViewObstacles> Views,
        double ViewGap,
        double DimensionGap,
        double StepCm,
        int MaxStepsPerDirection,
        double OutOfSheetCost        = 10000,
        double ViewOverlapCost       = 4000,
        double DimensionOverlapCost  = 2000,
        double DisplacementCostPerCm = 12,
        double SecondaryAxisCost     = 25,
        double LineCrossingCost      = 800,
        int MaxPasses                = 20,
        double LeaderLengthLowCost    = 60,
        double LeaderLengthMediumCost = 180,
        double LeaderLengthHighCost   = 450,
        int RestartCount              = 0,
        IReadOnlyList<(double X, double Y)>? FreeRegionPoints = null,
        // Coste de INVERTIR la jerarquía del delineante (petición 2026-07-14: "las cotas se
        // colocan donde quepan"): dos lineales ANIDADAS del mismo lado (tramos solapados)
        // deben mantener la menor más cerca de la pieza y la mayor por fuera. Menor que
        // DimensionOverlapCost (deshacer un solape real sigue ganando) y mucho mayor que el
        // desplazamiento típico (no se invierte por comodidad). 0 = comportamiento previo.
        double OrderInversionCost     = 600,
        // Profundidad de CONFORT (plan "delineante pro" §2.2): a partir de esta distancia entre
        // la línea de una cota LINEAL y sus anclajes, cada cm extra paga
        // ComfortDepthCostPerCm × peso de la cota — las cotas "viven" cerca de la pieza aunque
        // no haya conflicto, y las de peso alto (funcionales/críticas) se pegan MÁS que las
        // auxiliares (jerarquía §1 del plan por la vía blanda). Escala con el peso a propósito:
        // es una preferencia de colocación (como el desplazamiento), no una violación.
        // ComfortDepthCostPerCm = 0 (default) → comportamiento previo EXACTO.
        double ComfortDepthCm         = 3.0,
        double ComfortDepthCostPerCm  = 0.0,
        // PRESIÓN LOCAL (plan "planificación visual" 2026-07-20): cada pareja de textos a menos
        // de LocalPressureRadiusCm de separación entre cajas paga LocalPressureCost × (1 −
        // gap/radio) — el equivalente continuo de "esta zona está demasiado cargada": una zona
        // con k cotas apelotonadas paga ~k² parejas y el descenso las reparte hacia el papel
        // libre ANTES de llegar al solape (que sigue costando DimensionOverlapCost, mucho más).
        // Es coste invisible para el QA (como desplazamiento/leaders): las guardias AcceptRestart
        // y AcceptScaleReduction siguen mandando sobre lo QA-visible, así que la presión nunca
        // compra cruces ni solapes. LocalPressureCost = 0 (default) → comportamiento previo EXACTO.
        double LocalPressureRadiusCm  = 6.0,
        double LocalPressureCost      = 0.0,
        // GEOMETRÍA DENTRO DE LA HOJA (93ª, petición del usuario: «las cotas y radios que queden
        // todos dentro del margen de la hoja»). Hasta ahora «fuera de hoja» miraba SOLO la caja
        // del TEXTO: el leader de un radio, o la línea de una lineal, podían salirse del borde
        // útil sin coste alguno — y el QA tampoco lo veía (mismo hueco en los dos, así que la
        // anti-divergencia se mantenía… midiendo mal los dos). Ahora la geometría DIBUJADA cuenta
        // como violación DURA, igual que el texto, y además paga proporcional al desbordamiento
        // para que el descenso prefiera la candidata que menos se sale cuando ninguna cabe.
        // 0 (default) = comportamiento previo EXACTO — el interruptor vive en DrawingLayoutHelpers
        // y su activación exige corrida A/B + banco (cambia la salida del generador calibrado).
        double GeometryOutOfSheetCost = 0.0,
        double GeometryOvershootCostPerCm = 200.0,
        // ⭐ LA FILA ES UN CONTRATO (97ª, diseño del usuario). Coste de sacar una cota de la banda de
        // su fila (ver Item.RowBandCm). Solo actúa sobre las cotas que traen contrato: hoy, las de
        // POSICIÓN de estructura/montaje.
        //
        // ⚠️ EL VALOR ESTÁ ACOTADO POR LOS DE AL LADO, y no es una preferencia: tiene que quedar
        // ENTRE el cruce (800) y el solape (2000).
        //  · Por debajo de 800 no defiende nada: descruzar ya sale más barato que respetar la fila.
        //  · **A 2000 o más deja de ser coste y se vuelve VETO**: al optimizador le sale más barato
        //    dejar dos textos ENCIMA que sacar uno de su fila — el fallo simétrico. Probado: con el
        //    4000 propuesto de partida, el test del contrato falla con un conflicto duro sin
        //    resolver. Lo cazó la suite antes de gastar una corrida.
        // 1200 = romper la escalera es peor que un cruce y mejor que un solape. 0 = REVERT exacto.
        double RowViolationCost       = 1200.0);

    // Umbrales de los tramos de longitud de leader (cm de hoja): <3 sin coste / 3–6 bajo /
    // 6–10 medio / >10 alto — la penalización progresiva de la propuesta nº8.
    public const double LeaderShortCm  = 3.0;
    public const double LeaderMediumCm = 6.0;
    public const double LeaderLongCm   = 10.0;

    public readonly record struct Placement(double Dx, double Dy);

    /// <summary>
    /// 🔍 **S2-observación (30ª)**: el DETALLE de la presión de espacio que dispara el
    /// crecimiento de hoja. El mapa `[HojaPlan]` de la 28ª mide CUÁNTA presión hay
    /// (`conflictos=N · borde=M`) pero no DE QUÉ — y el SheetPlan destapó que un plano crece
    /// una hoja entera con `conflictos=0 · borde=1`. Antes de tocar el criterio hay que saber
    /// qué es ese «1» (doctrina «observar antes de restringir», PENDIENTES §7).
    /// <paramref name="Kind"/>: `duro` = violación propia de la cota (fuera de hoja o pisa
    /// vista) · `solape` = su texto solapa con el de <paramref name="OtherIndex"/> ·
    /// `borde` = el optimizador la dejó en el ÚLTIMO candidato de su lista (⚠️ eso NO prueba
    /// que no quepa: puede ser una posición cómoda que simplemente va la última — es
    /// justamente lo que la observación tiene que medir, con su coste al lado).
    /// </summary>
    public readonly record struct PressureDetail(
        int Index, string Kind, double UnaryCost, int HardConflicts, int OtherIndex = -1);

    /// <param name="Placements">Desplazamiento final de cada item, en el mismo orden de entrada.
    /// (0,0) significa "no tocar esa cota".</param>
    /// <param name="UnresolvedConflicts">Nº de violaciones "duras" que quedan en la disposición
    /// final (fuera de hoja, pisa geometría de vista, solapa otra cota — no cuenta el coste de
    /// desplazamiento, que es progresivo y no indica falta real de espacio). 0 significa que la
    /// hoja tenía sitio de sobra; &gt;0 es la señal de que el tamaño de hoja se quedó corto para
    /// el número de cotas, con independencia de cuánto coste total acumulen los desplazamientos.</param>
    public sealed record Result(
        Placement[] Placements,
        double InitialScore,
        double FinalScore,
        int Passes,
        int UnresolvedConflicts,
        int ExhaustedCandidates,
        // Métricas QA-VISIBLES de la disposición final (plan "delineante pro" §2.4): lo que el
        // ojo/QA ve, para que las guardias (peldaño de redistribución, comparaciones entre
        // vueltas) decidan sin mezclar ahorros invisibles. LineCrossings = parejas cuyas
        // geometrías dibujadas se cruzan (warnings `cruce-linea`); LongLeaders = leaders de
        // radios/⌀ que superan LeaderLongCm ("kilométricos").
        int LineCrossings = 0,
        int LongLeaders = 0,
        // S2-observación (30ª): de QUÉ está hecha la presión de arriba (una entrada por
        // conflicto/borde, con el coste unario de la cota implicada). Solo observación:
        // ninguna decisión lo consume — lo emite la traza `[S2]` al crecer de hoja.
        IReadOnlyList<PressureDetail>? PressureDetails = null)
    {
        public bool NeedsMoreSpace => UnresolvedConflicts > 0 || ExhaustedCandidates > 0;

        /// <summary>Presión de espacio de la disposición: violaciones duras + cotas al límite de
        /// su alcance — lo que la escalada intenta reducir al dar más sitio.</summary>
        public int SpacePressure => UnresolvedConflicts + ExhaustedCandidates;
    }

    // Candidata ya evaluada en todo lo que no depende de las demás cotas: posición, coste unario
    // (desplazamiento + borde + vistas), nº de violaciones duras propias, y los segmentos que la
    // cota dibujaría con el texto ahí (con su bbox para podar las pruebas de cruce por parejas).
    private readonly record struct Candidate(
        LayoutBox Box, Placement Offset, double UnaryCost, int HardConflicts,
        LayoutSegment[] Segments, LayoutBox SegmentsBounds,
        // Profundidad FIRMADA de la línea de cota respecto a sus anclajes (solo lineales;
        // NaN en el resto) — lo que consume el coste de inversión de orden.
        double SignedLineDepth = double.NaN);

    /// <summary>Par de lineales ANIDADAS con jerarquía del delineante: <paramref name="Inner"/>
    /// (tramo menor) debe quedar más CERCA de la pieza que <paramref name="Outer"/>.
    /// <paramref name="Sign"/> es el lado (+1/−1) que ambas comparten.</summary>
    public readonly record struct OrderPair(int Inner, int Outer, double Sign);

    // Umbral de mejora estricta: en empate se conserva la posición actual (menos escrituras
    // nativas y resultado estable entre pasadas).
    private const double Epsilon = 1e-9;

    // Separación mínima entre líneas de cota anidadas para no considerar el orden invertido.
    private const double MinOrderSeparationCm = 0.05;

    /// <summary>¿La línea de esta lineal es horizontal? (anclajes que difieren sobre todo en X
    /// → la cota mide en X y su línea se desplaza en Y).</summary>
    private static bool IsHorizontalLinear(LinearShape s) =>
        Math.Abs(s.Anchor2X - s.Anchor1X) >= Math.Abs(s.Anchor2Y - s.Anchor1Y);

    private static double BaseSignedDepth(LinearShape s) =>
        IsHorizontalLinear(s)
            ? s.LineY - (s.Anchor1Y + s.Anchor2Y) / 2.0
            : s.LineX - (s.Anchor1X + s.Anchor2X) / 2.0;

    /// <summary>Profundidad FIRMADA de la línea de una lineal respecto a sus anclajes — la misma
    /// definición que consume la jerarquía de anidadas del optimizador, expuesta para que el
    /// check PRO de QA (`pro-jerarquia-invertida`) mida EXACTAMENTE lo que el optimizador
    /// intentó preservar (anti-divergencia).</summary>
    public static double SignedDepthOf(LinearShape s) => BaseSignedDepth(s);

    /// <summary>Separación mínima entre líneas anidadas por debajo de la cual el orden cuenta
    /// como invertido — compartida con el check PRO de QA.</summary>
    public const double OrderSeparationCm = MinOrderSeparationCm;

    /// <summary>
    /// Pares de lineales ANIDADAS con jerarquía de delineante (petición 2026-07-14): misma
    /// orientación, mismo LADO de la pieza y tramos SOLAPADOS — la de tramo menor (Inner) debe
    /// quedar más cerca de los anclajes que la de tramo mayor (Outer). Pura y testeable.
    /// </summary>
    public static List<OrderPair> ComputeOrderPairs(IReadOnlyList<Item> items)
    {
        var pairs = new List<OrderPair>();
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i].Shape is not LinearShape a) continue;
            for (var j = i + 1; j < items.Count; j++)
            {
                if (items[j].Shape is not LinearShape b) continue;
                var horizontal = IsHorizontalLinear(a);
                if (horizontal != IsHorizontalLinear(b)) continue;

                var da = BaseSignedDepth(a);
                var db = BaseSignedDepth(b);
                if (Math.Abs(da) < MinOrderSeparationCm || Math.Abs(db) < MinOrderSeparationCm) continue;
                if (Math.Sign(da) != Math.Sign(db)) continue; // lados opuestos: sin jerarquía común

                double aMin, aMax, bMin, bMax, spanA, spanB;
                if (horizontal)
                {
                    (aMin, aMax) = (Math.Min(a.Anchor1X, a.Anchor2X), Math.Max(a.Anchor1X, a.Anchor2X));
                    (bMin, bMax) = (Math.Min(b.Anchor1X, b.Anchor2X), Math.Max(b.Anchor1X, b.Anchor2X));
                }
                else
                {
                    (aMin, aMax) = (Math.Min(a.Anchor1Y, a.Anchor2Y), Math.Max(a.Anchor1Y, a.Anchor2Y));
                    (bMin, bMax) = (Math.Min(b.Anchor1Y, b.Anchor2Y), Math.Max(b.Anchor1Y, b.Anchor2Y));
                }
                if (Math.Min(aMax, bMax) - Math.Max(aMin, bMin) <= 0.1) continue; // tramos sin solape real

                spanA = aMax - aMin;
                spanB = bMax - bMin;
                if (Math.Abs(spanA - spanB) < 0.1) continue; // mismo tamaño: sin jerarquía clara

                pairs.Add(spanA < spanB
                    ? new OrderPair(i, j, Math.Sign(da))
                    : new OrderPair(j, i, Math.Sign(da)));
            }
        }
        return pairs;
    }

    public static Result Arrange(IReadOnlyList<Item> items, Settings settings)
    {
        var n = items.Count;
        if (n == 0)
            return new Result(Array.Empty<Placement>(), 0, 0, 0, 0, 0);

        var candidates = new Candidate[n][];
        for (var i = 0; i < n; i++)
            candidates[i] = BuildCandidates(items[i], settings);

        // Jerarquía del delineante entre lineales anidadas (coste de inversión de orden).
        var orderPairs = settings.OrderInversionCost > 0
            ? ComputeOrderPairs(items)
            : new List<OrderPair>();
        var pairsByItem = new List<OrderPair>[n];
        foreach (var pair in orderPairs)
        {
            (pairsByItem[pair.Inner] ??= new List<OrderPair>()).Add(pair);
            (pairsByItem[pair.Outer] ??= new List<OrderPair>()).Add(pair);
        }

        var initialScore = TotalScore(candidates, new int[n], settings, orderPairs);

        // Orden de evaluación del descenso: las cotas LIGERAS primero (27ª tanda). El ICM es
        // secuencial — quien se evalúa primero ante un conflicto es quien se aparta; si la
        // funcional fuera antes, se movería ella aunque mover la auxiliar costara menos (los
        // dos son mínimos locales y el descenso no revierte). Orden estable: a igual peso, el
        // orden de entrada de siempre.
        var order = Enumerable.Range(0, n)
            .OrderBy(i => items[i].DisplacementWeight)
            .ToArray();

        // Arranque 0 = posición original (el resultado de siempre). Con RestartCount>0 se prueban
        // arranques deterministas dispersos y gana el de MENOR coste total (propuesta nº13); como
        // el arranque 0 siempre compite, el mejor de N nunca es peor que la corrida única. La
        // aceptación pasa por la guardia de cruces de AcceptRestart (47ª: recuperación de P019).
        var (current, passes) = RunIcm(candidates, new int[n], order, settings, pairsByItem);
        var finalScore = TotalScore(candidates, current, settings, orderPairs);
        var currentCrossings = settings.RestartCount > 0
            ? CountLineCrossings(candidates, current, settings)
            : 0;
        var currentHard = settings.RestartCount > 0
            ? CountUnresolvedConflicts(candidates, current, settings)
            : 0;

        for (var restart = 1; restart <= settings.RestartCount; restart++)
        {
            var (config, restartPasses) = RunIcm(candidates, ScatterConfig(candidates, restart), order, settings, pairsByItem);
            passes += restartPasses;
            var score = TotalScore(candidates, config, settings, orderPairs);
            var crossings = CountLineCrossings(candidates, config, settings);
            var hard = CountUnresolvedConflicts(candidates, config, settings);
            if (AcceptRestart(finalScore, currentCrossings, currentHard, score, crossings, hard))
            {
                finalScore = score;
                current = config;
                currentCrossings = crossings;
                currentHard = hard;
            }
        }

        var unresolvedConflicts = CountUnresolvedConflicts(candidates, current, settings);
        var exhaustedCandidates = 0;
        for (var i = 0; i < n; i++)
        {
            if (current[i] > 0 && current[i] == candidates[i].Length - 1)
                exhaustedCandidates++;
        }

        // S2-observación (30ª): el MISMO recorrido, contado con nombre y apellidos. Se calcula
        // aparte de los contadores de arriba a propósito — esos son el criterio VIGENTE y no se
        // tocan; esto solo los explica. Determinista y sin coste apreciable (n suele ser < 30).
        var pressureDetails = new List<PressureDetail>();
        for (var i = 0; i < n; i++)
        {
            ref readonly var cand = ref candidates[i][current[i]];
            if (cand.HardConflicts > 0)
                pressureDetails.Add(new PressureDetail(i, "duro", cand.UnaryCost, cand.HardConflicts));
            for (var j = i + 1; j < n; j++)
            {
                if (cand.Box.IntersectsInflated(candidates[j][current[j]].Box, settings.DimensionGap))
                    pressureDetails.Add(new PressureDetail(i, "solape", cand.UnaryCost, cand.HardConflicts, j));
            }
            if (current[i] > 0 && current[i] == candidates[i].Length - 1)
                pressureDetails.Add(new PressureDetail(i, "borde", cand.UnaryCost, cand.HardConflicts));
        }

        var placements = new Placement[n];
        for (var i = 0; i < n; i++)
            placements[i] = candidates[i][current[i]].Offset;

        // Métricas QA-visibles del resultado (§2.4): cruces (reutiliza el conteo del multi-
        // arranque si ya se hizo) y leaders largos con el texto en su posición FINAL.
        var lineCrossings = settings.RestartCount > 0
            ? currentCrossings
            : CountLineCrossings(candidates, current, settings);
        var longLeaders = 0;
        for (var i = 0; i < n; i++)
        {
            if (items[i].Shape is not LeaderShape leader) continue;
            var lx = leader.TextX + placements[i].Dx - leader.AnchorX;
            var ly = leader.TextY + placements[i].Dy - leader.AnchorY;
            if (Math.Sqrt(lx * lx + ly * ly) > LeaderLongCm)
                longLeaders++;
        }

        return new Result(placements, initialScore, finalScore, passes, unresolvedConflicts,
            exhaustedCandidates, lineCrossings, longLeaders, pressureDetails);
    }

    // Un descenso coordinado (ICM) completo desde una configuración de partida: reasigna cada
    // item a su candidata de menor coste local dadas las demás y repite mientras el coste mejore.
    // Monótono decreciente → termina siempre. Devuelve la configuración convergida y las pasadas.
    private static (int[] Config, int Passes) RunIcm(
        Candidate[][] candidates, int[] start, int[] order, Settings settings,
        List<OrderPair>?[] pairsByItem)
    {
        var current = (int[])start.Clone();
        var passes = 0;
        var improved = true;

        while (improved && passes < settings.MaxPasses)
        {
            improved = false;
            passes++;

            foreach (var i in order)
            {
                var bestCandidate = current[i];
                var bestCost = LocalCost(candidates, current, i, current[i], settings, pairsByItem[i]);

                for (var c = 0; c < candidates[i].Length; c++)
                {
                    if (c == current[i]) continue;
                    var cost = LocalCost(candidates, current, i, c, settings, pairsByItem[i]);
                    if (cost < bestCost - Epsilon)
                    {
                        bestCost = cost;
                        bestCandidate = c;
                    }
                }

                if (bestCandidate != current[i])
                {
                    current[i] = bestCandidate;
                    improved = true;
                }
            }
        }

        return (current, passes);
    }

    // Configuración de partida DETERMINISTA y dispersa para un reinicio (propuesta nº13): cada
    // item arranca en una candidata mezclando su índice con el nº de reinicio (hash entero, sin
    // aleatoriedad → reproducible). Los items con una sola candidata no se dispersan.
    private static int[] ScatterConfig(Candidate[][] candidates, int restart)
    {
        var n = candidates.Length;
        var config = new int[n];
        for (var i = 0; i < n; i++)
        {
            var len = candidates[i].Length;
            if (len <= 1) { config[i] = 0; continue; }
            var h = unchecked((uint)restart * 2654435761u + (uint)i * 2246822519u);
            config[i] = (int)(h % (uint)len);
        }
        return config;
    }

    private static Candidate[] BuildCandidates(Item item, Settings s)
    {
        // Índice 0 = posición original; luego, por paso creciente, ambos sentidos del eje
        // natural y después ambos sentidos del eje secundario. El coste base (desplazamiento +
        // recargo de eje) se acumula en el coste unario, que se evalúa aquí una única vez.
        var offsets = new List<(Placement Offset, double BaseCost)>(1 + s.MaxStepsPerDirection * 4)
        {
            (new Placement(0, 0), 0.0)
        };

        var hasPreferredDir = Math.Abs(item.DirX) + Math.Abs(item.DirY) > 1e-9;

        for (var step = 1; step <= s.MaxStepsPerDirection; step++)
        {
            var delta = s.StepCm * step;
            var displacement = delta * s.DisplacementCostPerCm;

            if (hasPreferredDir)
            {
                // Eje natural: la dirección preferente del item (rayo vértice→texto en angulares,
                // perpendicular a la línea de cota en lineales). El sentido positivo va sin
                // recargo; el opuesto, con recargo (acerca el texto a la geometría acotada).
                var (dx, dy) = (item.DirX * delta, item.DirY * delta);
                offsets.Add((new Placement(dx, dy), displacement));
                offsets.Add((new Placement(-dx, -dy), displacement + s.SecondaryAxisCost));

                // Eje secundario: perpendicular a la preferente — girar alrededor del vértice en
                // angulares, deslizar a lo largo de la línea de cota en lineales.
                var (tx, ty) = (-item.DirY * delta, item.DirX * delta);
                offsets.Add((new Placement(tx, ty), displacement + s.SecondaryAxisCost));
                offsets.Add((new Placement(-tx, -ty), displacement + s.SecondaryAxisCost));
                continue;
            }

            foreach (var sign in Signs)
            {
                // Eje natural: perpendicular a la orientación probable de la línea de cota.
                var (dx, dy) = item.HorizontalText ? (0.0, sign * delta) : (sign * delta, 0.0);
                offsets.Add((new Placement(dx, dy), displacement));

                // Eje secundario, con recargo fijo: solo gana si el natural no da hueco barato.
                (dx, dy) = item.HorizontalText ? (sign * delta, 0.0) : (0.0, sign * delta);
                offsets.Add((new Placement(dx, dy), displacement + s.SecondaryAxisCost));
            }
        }

        // Reubicación a REGIONES LIBRES (punto nº4): candidatas extra que mueven el texto al
        // centro de un hueco de la hoja. Solo para radios/diámetros (leader) y textos sin forma —
        // una lineal o angular estiraría su línea/arco por toda la hoja al alejar el texto. El
        // coste es la distancia real de reubicación (× coste por cm); la función de coste global
        // decide si compensa (típico: la cota estaba fuera de hoja o solapando). Sin puntos
        // libres → no se añade ninguna → comportamiento idéntico.
        var eligibleForRelocation = item.Shape is null or LeaderShape;
        if (eligibleForRelocation && s.FreeRegionPoints is { Count: > 0 } freeRegions)
        {
            var cx = (item.Box.MinX + item.Box.MaxX) / 2.0;
            var cy = (item.Box.MinY + item.Box.MaxY) / 2.0;
            foreach (var (px, py) in freeRegions)
            {
                var dx = px - cx;
                var dy = py - cy;
                var dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < s.StepCm) continue; // tan cerca que ya lo cubren los pasos locales
                offsets.Add((new Placement(dx, dy), dist * s.DisplacementCostPerCm));
            }
        }

        // ⭐ CONTRATO DE FILA (97ª): cuánto se aleja esta candidata de la fila que el planificador
        // asignó, medido PERPENDICULARMENTE a la línea de cota — que es justo el eje por el que el
        // optimizador prefiere moverse («cambiar de fila es el movimiento natural»). Sin contrato
        // (RowBandCm null) la función devuelve 0 y no se altera nada.
        double FueraDeFila(Placement p)
        {
            if (item.RowBandCm is not { } banda) return 0.0;
            var cruza = hasPreferredDir
                ? Math.Abs(p.Dx * item.DirX + p.Dy * item.DirY)   // componente sobre la perpendicular
                : Math.Abs(item.HorizontalText ? p.Dy : p.Dx);     // eje natural cuando no hay dirección
            return cruza > banda ? s.RowViolationCost : 0.0;
        }

        var result = new Candidate[offsets.Count];
        for (var i = 0; i < offsets.Count; i++)
        {
            var (offset, baseCost) = offsets[i];
            var box = item.Box.Translate(offset.Dx, offset.Dy);

            var hardConflicts = 0;
            // Prioridad funcional (27ª tanda): el coste de MOVERSE (desplazamiento + recargo de
            // eje) escala con el peso de la cota — las funcionales resisten y el descenso
            // coordinado prefiere ajustar las auxiliares a su alrededor. Los costes de
            // conflicto (hoja/vista/solape) NO escalan: una violación dura es igual de grave
            // la produzca quien la produzca.
            var cost = baseCost * item.DisplacementWeight;

            // Salirse de la fila NO escala con el peso: la escalera es del PLANO, no de la cota —
            // que la rompa una funcional o una auxiliar es igual de ilegible (mismo criterio que
            // los conflictos duros de arriba).
            cost += FueraDeFila(offset);

            if (!box.ContainedIn(s.SheetInner))
            {
                cost += s.OutOfSheetCost;
                hardConflicts++;
            }

            var segments = item.Shape?.SegmentsAt(offset.Dx, offset.Dy) ?? Array.Empty<LayoutSegment>();

            // 93ª — la GEOMETRÍA de la cota también tiene que caber en la hoja, no solo su texto.
            // Violación DURA (cuenta como conflicto: dispara escalada de hoja igual que un solape)
            // + recargo proporcional al desbordamiento, para que entre dos candidatas que se salen
            // gane la que menos. Con GeometryOutOfSheetCost = 0 esto no se ejecuta.
            if (s.GeometryOutOfSheetCost > 0 && segments.Length > 0 &&
                !SheetGeometry.SegmentsInside(segments, s.SheetInner))
            {
                cost += s.GeometryOutOfSheetCost +
                        SheetGeometry.OutsideOvershootCm(segments, s.SheetInner) * s.GeometryOvershootCostPerCm;
                hardConflicts++;
            }

            foreach (var view in s.Views)
            {
                if (view.Invades(box, s.ViewGap))
                {
                    cost += s.ViewOverlapCost;
                    hardConflicts++;
                }
                // Obstáculo SÓLIDO (la tabla de información, petición 2026-07-14): la
                // geometría DIBUJADA de la cota tampoco puede atravesarlo — misma severidad
                // que invadirlo con el texto (violación dura: fuerza al descenso a esquivarlo
                // y, si no hay salida, dispara la escalada de hoja).
                else if (view.BlocksDimensionLines && SegmentsIntersectBounds(segments, view.Bounds, s.ViewGap))
                {
                    cost += s.ViewOverlapCost;
                    hardConflicts++;
                }
            }

            // Penalización progresiva del leader (radios/diámetros): la longitud REAL que el
            // leader tendría con el texto en esta candidata.
            if (item.Shape is LeaderShape leader)
            {
                var lx = leader.TextX + offset.Dx - leader.AnchorX;
                var ly = leader.TextY + offset.Dy - leader.AnchorY;
                cost += LeaderLengthCost(Math.Sqrt(lx * lx + ly * ly), s);
            }

            // Profundidad de la línea de cota con el texto en ESTA candidata (la línea viaja
            // con el texto en las lineales) — consumida por la jerarquía de anidadas.
            var signedDepth = double.NaN;
            if (item.Shape is LinearShape lin)
            {
                signedDepth = BaseSignedDepth(lin) + (IsHorizontalLinear(lin) ? offset.Dy : offset.Dx);

                // Profundidad de CONFORT (§2.2 delineante pro): más allá del umbral, cada cm de
                // alejamiento de la línea respecto a sus anclajes paga — aunque no haya ningún
                // conflicto. Escala con el peso: las funcionales/críticas se quedan MÁS cerca
                // de la pieza que las auxiliares (jerarquía §1 por la vía blanda). Con
                // ComfortDepthCostPerCm=0 (default) no añade nada.
                if (s.ComfortDepthCostPerCm > 0 && Math.Abs(signedDepth) > s.ComfortDepthCm)
                    cost += s.ComfortDepthCostPerCm * (Math.Abs(signedDepth) - s.ComfortDepthCm)
                            * item.DisplacementWeight;
            }

            result[i] = new Candidate(box, offset, cost, hardConflicts, segments, BoundsOf(segments), signedDepth);
        }

        return result;
    }

    // ¿Alguno de los segmentos dibujados toca la caja (inflada) de un obstáculo sólido?
    private static bool SegmentsIntersectBounds(LayoutSegment[] segments, LayoutBox bounds, double gap)
    {
        if (segments.Length == 0) return false;

        var box = bounds.Inflate(gap);
        foreach (var seg in segments)
        {
            if (Math.Min(seg.Ax, seg.Bx) > box.MaxX || Math.Max(seg.Ax, seg.Bx) < box.MinX ||
                Math.Min(seg.Ay, seg.By) > box.MaxY || Math.Max(seg.Ay, seg.By) < box.MinY)
                continue;
            if (SheetGeometry.SegmentIntersectsBox(seg, box))
                return true;
        }

        return false;
    }

    private static double LeaderLengthCost(double lengthCm, Settings s) =>
        lengthCm <= LeaderShortCm  ? 0.0 :
        lengthCm <= LeaderMediumCm ? s.LeaderLengthLowCost :
        lengthCm <= LeaderLongCm   ? s.LeaderLengthMediumCost :
                                     s.LeaderLengthHighCost;

    private static LayoutBox BoundsOf(LayoutSegment[] segments)
    {
        if (segments.Length == 0) return default;

        double minX = double.MaxValue, maxX = double.MinValue;
        double minY = double.MaxValue, maxY = double.MinValue;
        foreach (var s in segments)
        {
            minX = Math.Min(minX, Math.Min(s.Ax, s.Bx));
            maxX = Math.Max(maxX, Math.Max(s.Ax, s.Bx));
            minY = Math.Min(minY, Math.Min(s.Ay, s.By));
            maxY = Math.Max(maxY, Math.Max(s.Ay, s.By));
        }

        return new LayoutBox(minX, maxX, minY, maxY);
    }

    // Cruce de las geometrías dibujadas de dos candidatas. Poda por bbox antes del test exacto
    // por parejas de segmentos — la mayoría de parejas de cotas ni se acercan.
    private static bool ShapesCross(in Candidate a, in Candidate b)
    {
        if (a.Segments.Length == 0 || b.Segments.Length == 0) return false;
        if (!a.SegmentsBounds.IntersectsInflated(b.SegmentsBounds, 0)) return false;

        foreach (var sa in a.Segments)
        {
            foreach (var sb in b.Segments)
            {
                if (SheetGeometry.SegmentsCross(sa, sb))
                    return true;
            }
        }

        return false;
    }

    // Coste del item i colocado en su candidata c, dadas las posiciones vigentes del resto.
    // Incluye todas las parejas (i, j≠i) — como el coste de pareja es simétrico, minimizarlo
    // localmente reduce también el coste total.
    private static double LocalCost(
        Candidate[][] candidates, int[] current, int i, int c, Settings s,
        List<OrderPair>? orderPairs = null)
    {
        ref readonly var cand = ref candidates[i][c];
        var cost = cand.UnaryCost;

        for (var j = 0; j < candidates.Length; j++)
        {
            if (j == i) continue;
            ref readonly var other = ref candidates[j][current[j]];

            if (cand.Box.IntersectsInflated(other.Box, s.DimensionGap))
                cost += s.DimensionOverlapCost;

            if (s.LineCrossingCost > 0 && ShapesCross(cand, other))
                cost += s.LineCrossingCost;

            cost += PressureCost(cand.Box, other.Box, s);
        }

        if (orderPairs != null)
        {
            foreach (var pair in orderPairs)
            {
                var inner = pair.Inner == i ? cand : candidates[pair.Inner][current[pair.Inner]];
                var outer = pair.Outer == i ? cand : candidates[pair.Outer][current[pair.Outer]];
                cost += OrderCost(pair, inner, outer, s);
            }
        }

        return cost;
    }

    // Presión local entre dos textos: separación real entre cajas (0 si se tocan/solapan) y
    // pago lineal decreciente hasta el radio de vecindad. Simétrica a propósito — el descenso
    // coordinado exige costes de pareja simétricos para seguir siendo monótono decreciente.
    private static double PressureCost(in LayoutBox a, in LayoutBox b, Settings s)
    {
        if (s.LocalPressureCost <= 0) return 0;

        var gapX = Math.Max(0.0, Math.Max(b.MinX - a.MaxX, a.MinX - b.MaxX));
        var gapY = Math.Max(0.0, Math.Max(b.MinY - a.MaxY, a.MinY - b.MaxY));
        var gap = Math.Sqrt(gapX * gapX + gapY * gapY);
        return gap >= s.LocalPressureRadiusCm
            ? 0
            : s.LocalPressureCost * (1.0 - gap / s.LocalPressureRadiusCm);
    }

    // Jerarquía del delineante: la anidada INTERIOR debe quedar más cerca de sus anclajes que
    // la EXTERIOR (misma dirección de lado). Invertirla — o pegarlas por debajo de la
    // separación mínima — paga OrderInversionCost.
    private static double OrderCost(in OrderPair pair, in Candidate inner, in Candidate outer, Settings s)
    {
        if (double.IsNaN(inner.SignedLineDepth) || double.IsNaN(outer.SignedLineDepth))
            return 0;
        return pair.Sign * (outer.SignedLineDepth - inner.SignedLineDepth) < MinOrderSeparationCm
            ? s.OrderInversionCost
            : 0;
    }

    /// <summary>
    /// Guardia de aceptación de un reinicio del multi-arranque (47ª tanda, recuperación de P019).
    /// Un candidato solo sustituye al vigente si mejora el coste Y no empeora lo que el QA VE:
    /// primero violaciones duras (fuera de hoja / pisa vista / solapa cota — errores/warnings de
    /// QA) y, a igualdad de duras, cruces de línea (warning `cruce-linea`). Razón: la función de
    /// coste mezcla conceptos QA-visibles con otros que el QA NO puntúa (desplazamiento, leaders,
    /// eje secundario); un reinicio de "menor coste con un cruce más" compraba un warning visible
    /// con ahorros invisibles — por GRANDES que fueran (la 38ª lo midió en P019 98→96, y un
    /// umbral por margen de coste no lo arregla porque el ahorro puede superar cualquier margen).
    /// Con esta guardia el score de QA del layout elegido es monótono: aceptar un reinicio nunca
    /// puede empeorarlo. Pura y determinista — testeada en LayoutMultiStartTests.
    /// </summary>
    public static bool AcceptRestart(
        double incumbentCost, int incumbentCrossings, int incumbentHardConflicts,
        double candidateCost, int candidateCrossings, int candidateHardConflicts)
    {
        if (candidateCost >= incumbentCost - Epsilon)
            return false;

        if (candidateHardConflicts != incumbentHardConflicts)
            return candidateHardConflicts < incumbentHardConflicts;

        return candidateCrossings <= incumbentCrossings;
    }

    /// <summary>
    /// Guardia del peldaño de REDISTRIBUCIÓN de escala (plan "delineante pro" §2.4 — la que
    /// exigía la medición de la corrida `20260714_115241` para reactivarlo): reducir la figura
    /// en la misma hoja solo se ACEPTA si la presión de espacio BAJA de verdad
    /// (<paramref name="afterSpacePressure"/> &lt; <paramref name="beforeSpacePressure"/> — el
    /// único motivo del peldaño) y NO empeora nada QA-visible: ni cruces de línea (P021/P012
    /// −6: la figura a 1:50/1:100 los disparaba) ni leaders kilométricos. Misma filosofía que
    /// <see cref="AcceptRestart"/>: nunca comprar defectos visibles con ahorros invisibles.
    /// El coste total NO se compara a propósito: con la figura a otra escala las geometrías no
    /// son comparables — solo lo que el QA ve. Pura y determinista.
    /// </summary>
    public static bool AcceptScaleReduction(
        int beforeSpacePressure, int beforeCrossings, int beforeLongLeaders,
        int afterSpacePressure, int afterCrossings, int afterLongLeaders)
    {
        return afterSpacePressure < beforeSpacePressure
            && afterCrossings <= beforeCrossings
            && afterLongLeaders <= beforeLongLeaders;
    }

    /// <summary>
    /// Guardia del REINTENTO POR SATURACIÓN del bucle QA activo (plan_evolucion2 F9 v1, 57ª):
    /// una vuelta extra con migración agresiva de detalles solo se ACEPTA si el pico de presión
    /// visual BAJA de verdad (el único motivo del reintento) y no empeora nada QA-visible —
    /// cruces, leaders kilométricos ni violaciones duras. Misma filosofía que
    /// <see cref="AcceptScaleReduction"/>; se compara el PICO (métrica de campo) porque con la
    /// hoja cabida la presión de espacio del optimizador puede ser 0 en ambas vueltas.
    /// Pura y determinista.
    /// </summary>
    public static bool AcceptSaturationRetry(
        double beforePeakPressure, int beforeCrossings, int beforeLongLeaders, int beforeHardConflicts,
        double afterPeakPressure, int afterCrossings, int afterLongLeaders, int afterHardConflicts)
    {
        return afterPeakPressure < beforePeakPressure - 1e-9
            && afterCrossings <= beforeCrossings
            && afterLongLeaders <= beforeLongLeaders
            && afterHardConflicts <= beforeHardConflicts;
    }

    // Nº de parejas de cotas cuyas geometrías dibujadas se cruzan en la disposición dada — el
    // conteo que el QA verá como warnings `cruce-linea`. Solo se usa para la guardia del
    // multi-arranque; con LineCrossingCost=0 los cruces no participan del coste y tampoco de la
    // guardia.
    private static int CountLineCrossings(Candidate[][] candidates, int[] current, Settings s)
    {
        if (s.LineCrossingCost <= 0)
            return 0;

        var crossings = 0;
        for (var i = 0; i < candidates.Length; i++)
        {
            ref readonly var cand = ref candidates[i][current[i]];
            for (var j = i + 1; j < candidates.Length; j++)
            {
                if (ShapesCross(cand, candidates[j][current[j]]))
                    crossings++;
            }
        }

        return crossings;
    }

    // Cuenta las violaciones "duras" (fuera de hoja / pisa vista / solapa otra cota) de la
    // disposición final, sin mezclar el coste progresivo de desplazamiento — a diferencia de
    // TotalScore, esto no puede acumularse por tener muchas cotas movidas lejos de su origen,
    // así que es la señal correcta para decidir "no cabe en esta hoja" sin falsos positivos.
    // Los cruces de línea NO cuentan a propósito: son warnings de legibilidad, no falta de
    // espacio, y contarlos dispararía la escalada de hoja sin garantía de que una hoja mayor
    // los resuelva.
    private static int CountUnresolvedConflicts(Candidate[][] candidates, int[] current, Settings s)
    {
        var conflicts = 0;

        for (var i = 0; i < candidates.Length; i++)
        {
            ref readonly var cand = ref candidates[i][current[i]];
            conflicts += cand.HardConflicts;

            // Cada pareja se cuenta una sola vez (j > i).
            for (var j = i + 1; j < candidates.Length; j++)
            {
                if (cand.Box.IntersectsInflated(candidates[j][current[j]].Box, s.DimensionGap))
                    conflicts++;
            }
        }

        return conflicts;
    }

    private static double TotalScore(
        Candidate[][] candidates, int[] current, Settings s,
        List<OrderPair>? orderPairs = null)
    {
        var total = 0.0;

        if (orderPairs != null)
        {
            foreach (var pair in orderPairs)
                total += OrderCost(pair,
                    candidates[pair.Inner][current[pair.Inner]],
                    candidates[pair.Outer][current[pair.Outer]], s);
        }

        for (var i = 0; i < candidates.Length; i++)
        {
            ref readonly var cand = ref candidates[i][current[i]];
            total += cand.UnaryCost;

            // Cada pareja se cuenta una sola vez (j > i).
            for (var j = i + 1; j < candidates.Length; j++)
            {
                ref readonly var other = ref candidates[j][current[j]];

                if (cand.Box.IntersectsInflated(other.Box, s.DimensionGap))
                    total += s.DimensionOverlapCost;

                if (s.LineCrossingCost > 0 && ShapesCross(cand, other))
                    total += s.LineCrossingCost;

                total += PressureCost(cand.Box, other.Box, s);
            }
        }

        return total;
    }

    private static readonly int[] Signs = { 1, -1 };
}
