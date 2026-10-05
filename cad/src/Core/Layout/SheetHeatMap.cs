namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Mapa de calor de PRESIÓN VISUAL de la hoja (plan_calidad.md, Fase 2): una rejilla única donde
/// cada elemento gráfico deposita su carga — cajas de texto por área, geometría de cotas y
/// leaders por corredor recorrido, vistas como carga de fondo. La presión de una celda es "área
/// gráfica equivalente por cm² de celda": 0 = papel virgen, ~1 = tan cargada como un bloque de
/// texto macizo. Unifica las dos nociones que existían por separado (la ocupación binaria de
/// <see cref="SheetOccupancyGrid"/> y la presión de pareja del optimizador) en una métrica de
/// CAMPO consultable: máximos locales, media, fracción de celdas calientes y huecos fríos.
///
/// Puro y determinista: mismas entradas → mismo mapa. No sustituye (de momento) a
/// <see cref="SheetOccupancyGrid.FindOpenPoints"/> en el optimizador — ese cableado es un cambio
/// de comportamiento y va gateado a corrida; hoy el mapa alimenta las métricas de presión del
/// vector de características (presion_max / presion_media / celdas_calientes_pct) y al asesor
/// de acciones del QA.
/// </summary>
public sealed class SheetHeatMap
{
    // Pesos de carga por tipo de elemento — configuración nombrada, no números dispersos. El
    // texto es lo que más carga percibida aporta (área maciza); las líneas/leaders cargan por el
    // corredor que barren (misma noción que AnnotationDensity.LeaderCorridorWidthCm); las vistas
    // son carga de FONDO: dibujo de la pieza, presente pero menos "ruidoso" que la anotación.
    public const double TextWeight = 1.0;
    public const double SegmentWeight = 0.5;
    public const double ViewWeight = 0.15;
    public const double SegmentCorridorCm = 0.4; // ancho del corredor de una línea/leader

    private readonly double[,] _load;
    private readonly LayoutBox _canvas;
    private readonly double _cell;
    private readonly int _cols;
    private readonly int _rows;

    private SheetHeatMap(LayoutBox canvas, double cellSizeCm, double[,] load, int cols, int rows)
    {
        _canvas = canvas;
        _cell = cellSizeCm;
        _load = load;
        _cols = cols;
        _rows = rows;
    }

    /// <summary>
    /// Construye el mapa. <paramref name="segments"/> son las líneas que dibujan las cotas
    /// (línea de cota, auxiliares, leaders) — en ausencia de geometría dibujada (planos de
    /// referencia del delineante) valen los segmentos ancla→texto: la noción de "por dónde pasa
    /// tinta" es la misma a ambos lados de la comparación.
    /// </summary>
    public static SheetHeatMap Build(
        LayoutBox canvas, double cellSizeCm,
        IReadOnlyList<LayoutBox> viewBoxes,
        IReadOnlyList<LayoutBox> textBoxes,
        IReadOnlyList<LayoutSegment> segments)
    {
        var cell = Math.Max(1.0, cellSizeCm);
        var cols = Math.Max(1, (int)Math.Ceiling(canvas.Width / cell));
        var rows = Math.Max(1, (int)Math.Ceiling(canvas.Height / cell));
        var load = new double[cols, rows];
        var cellArea = cell * cell;

        var map = new SheetHeatMap(canvas, cell, load, cols, rows);

        foreach (var b in viewBoxes) map.DepositBox(b, ViewWeight / cellArea);
        foreach (var b in textBoxes) map.DepositBox(b, TextWeight / cellArea);
        foreach (var s in segments) map.DepositSegment(s, SegmentWeight * SegmentCorridorCm / cellArea);

        return map;
    }

    /// <summary>Presión de la celda más cargada (el "máximo local" que el plan quiere minimizar).</summary>
    public double PeakPressure
    {
        get
        {
            var peak = 0.0;
            foreach (var v in _load) peak = Math.Max(peak, v);
            return peak;
        }
    }

    /// <summary>Presión media de todas las celdas del lienzo.</summary>
    public double MeanPressure
    {
        get
        {
            var sum = 0.0;
            foreach (var v in _load) sum += v;
            return sum / (_cols * _rows);
        }
    }

    /// <summary>Fracción [0,1] de celdas cuya presión supera el umbral ("zonas demasiado cargadas").</summary>
    public double HotCellFraction(double threshold)
    {
        var hot = 0;
        foreach (var v in _load)
            if (v > threshold) hot++;
        return (double)hot / (_cols * _rows);
    }

    /// <summary>
    /// ENTROPÍA ESPACIAL normalizada [0,1] (plan_evolucion2 F8): cuán repartida está la carga
    /// gráfica por la hoja. 1 = perfectamente uniforme (cada celda con la misma carga);
    /// →0 = toda la tinta concentrada en una celda. Shannon sobre la distribución de carga por
    /// celda, dividida por ln(N). Hoja vacía → 1 (nada que concentrar).
    /// </summary>
    public double SpatialEntropy()
    {
        var total = 0.0;
        foreach (var v in _load) total += v;
        var n = _cols * _rows;
        if (total <= 0 || n <= 1) return 1.0;

        var h = 0.0;
        foreach (var v in _load)
        {
            if (v <= 0) continue;
            var p = v / total;
            h -= p * Math.Log(p);
        }
        return h / Math.Log(n);
    }

    /// <summary>
    /// CONTRASTE ENTRE ZONAS [0,1] (plan_evolucion2 F8): cuánto sobresale la zona más cargada
    /// respecto a la media — 0 = campo plano (sin picos), →1 = un único pico dominante. Es la
    /// versión de campo del "esta zona está demasiado cargada" que el plan quiere minimizar.
    /// </summary>
    public double ZoneContrast()
    {
        var peak = PeakPressure;
        if (peak <= 0) return 0.0;
        return (peak - MeanPressure) / peak;
    }

    /// <summary>Presión en un punto de la hoja (0 fuera del lienzo).</summary>
    public double PressureAt(double x, double y)
    {
        var c = (int)Math.Floor((x - _canvas.MinX) / _cell);
        var r = (int)Math.Floor((y - _canvas.MinY) / _cell);
        return c < 0 || c >= _cols || r < 0 || r >= _rows ? 0.0 : _load[c, r];
    }

    /// <summary>
    /// Centros de las celdas más FRÍAS, dispersos por el radio de supresión — el equivalente en
    /// el mapa de calor de <see cref="SheetOccupancyGrid.FindOpenPoints"/>. Determinista; a igual
    /// presión, con <paramref name="preferNobleZones"/> ganan arriba y derecha (donde un
    /// delineante pone texto).
    /// </summary>
    public IReadOnlyList<(double X, double Y)> FindCoolPoints(
        int maxPoints, double suppressionRadiusCm, bool preferNobleZones = false)
    {
        var candidates = new List<(double X, double Y, double Load)>(_cols * _rows);
        for (var c = 0; c < _cols; c++)
        {
            for (var r = 0; r < _rows; r++)
            {
                candidates.Add((
                    _canvas.MinX + (c + 0.5) * _cell,
                    _canvas.MinY + (r + 0.5) * _cell,
                    _load[c, r]));
            }
        }

        var ordered = preferNobleZones
            ? candidates.OrderBy(p => p.Load).ThenByDescending(p => p.Y).ThenByDescending(p => p.X).ToList()
            : candidates.OrderBy(p => p.Load).ThenBy(p => p.Y).ThenBy(p => p.X).ToList();

        var result = new List<(double X, double Y)>(maxPoints);
        foreach (var (x, y, _) in ordered)
        {
            if (result.Count >= maxPoints) break;
            var farEnough = true;
            foreach (var (px, py) in result)
            {
                var dx = x - px;
                var dy = y - py;
                if (Math.Sqrt(dx * dx + dy * dy) < suppressionRadiusCm) { farEnough = false; break; }
            }
            if (farEnough) result.Add((x, y));
        }

        return result;
    }

    // Reparte la carga de una caja entre las celdas que toca, proporcional al área recortada en
    // cada una — una caja a caballo de cuatro celdas no infla ninguna artificialmente.
    private void DepositBox(in LayoutBox box, double weightPerArea)
    {
        var c0 = Math.Max(0, (int)Math.Floor((box.MinX - _canvas.MinX) / _cell));
        var c1 = Math.Min(_cols - 1, (int)Math.Floor((box.MaxX - _canvas.MinX) / _cell));
        var r0 = Math.Max(0, (int)Math.Floor((box.MinY - _canvas.MinY) / _cell));
        var r1 = Math.Min(_rows - 1, (int)Math.Floor((box.MaxY - _canvas.MinY) / _cell));

        for (var c = c0; c <= c1; c++)
        {
            for (var r = r0; r <= r1; r++)
            {
                var cellMinX = _canvas.MinX + c * _cell;
                var cellMinY = _canvas.MinY + r * _cell;
                var w = Math.Max(0, Math.Min(box.MaxX, cellMinX + _cell) - Math.Max(box.MinX, cellMinX));
                var h = Math.Max(0, Math.Min(box.MaxY, cellMinY + _cell) - Math.Max(box.MinY, cellMinY));
                _load[c, r] += w * h * weightPerArea;
            }
        }
    }

    // Deposita un segmento muestreándolo a paso sub-celda: cada tramo carga su celda con
    // longitud × corredor. Suficientemente fino para el campo (no hace falta un Bresenham exacto).
    private void DepositSegment(in LayoutSegment s, double weightPerLength)
    {
        var length = Math.Sqrt((s.Bx - s.Ax) * (s.Bx - s.Ax) + (s.By - s.Ay) * (s.By - s.Ay));
        if (length <= 1e-9) return;

        var steps = Math.Max(1, (int)Math.Ceiling(length / (_cell / 3.0)));
        var stepLength = length / steps;
        for (var i = 0; i < steps; i++)
        {
            var t = (i + 0.5) / steps;
            var x = s.Ax + (s.Bx - s.Ax) * t;
            var y = s.Ay + (s.By - s.Ay) * t;
            var c = (int)Math.Floor((x - _canvas.MinX) / _cell);
            var r = (int)Math.Floor((y - _canvas.MinY) / _cell);
            if (c >= 0 && c < _cols && r >= 0 && r < _rows)
                _load[c, r] += stepLength * weightPerLength;
        }
    }
}
