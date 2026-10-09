using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// Completa cada registro de cota con lo que la especificación de acotación pide guardar para aprender y auditar:
/// prioridad P0–P3 (§5), fuente de la regla (§91) y colocación normalizada respecto a su vista (§10, §58–59):
/// vista por posición, coordenadas relativas, zona y distancia a la vista.
/// </summary>
public static class Anotaciones
{
    public const string FuenteHeuristica = "Heurística del generador basada en principios UNE-EN ISO (texto de la norma no contrastado)";
    public const string FuenteTabla = "Valores de tabla normalizada (DIN/ISO) aplicados por el generador; regla de presentación heurística";

    public sealed record VistaInfo(string Nombre, string Tipo, double Izq, double Der, double Inf, double Sup, double Escala);

    public static List<VistaInfo> Vistas(DrawingKit k)
    {
        var l = new List<VistaInfo>();
        foreach (DrawingView v in k.Sheet.DrawingViews)
            l.Add(new VistaInfo(v.Name, v.ViewType.ToString().Replace("k", "").Replace("DrawingViewType", ""),
                v.Left, v.Left + v.Width, v.Top - v.Height, v.Top, v.Scale));
        return l;
    }

    public static void Completar(DrawingKit k)
    {
        // La isométrica no es la vista de ninguna cota (E-077).
        var vistas = Vistas(k).Where(v => v.Nombre != VistaIsometrica.Nombre).ToList();
        foreach (var r in k.Records)
        {
            r.Prioridad ??= Prioridad(r);                                   // v1.0: ya la fija la intención
            r.FuenteRegla ??= UsaTabla(r) ? FuenteTabla : FuenteHeuristica;
            if (r.TextoX is not double x || r.TextoY is not double y || vistas.Count == 0 || r.Vista == "general") continue;
            // Vista: la que contiene el texto o, si ninguna, la más cercana a su caja.
            double Dist(VistaInfo v) => Math.Sqrt(Math.Pow(Math.Max(0, Math.Max(v.Izq - x, x - v.Der)), 2) + Math.Pow(Math.Max(0, Math.Max(v.Inf - y, y - v.Sup)), 2));
            var vi = vistas.OrderBy(Dist).First();
            r.VistaHoja = vi.Nombre;
            r.RelX = Math.Round((x - vi.Izq) / (vi.Der - vi.Izq), 3);
            r.RelY = Math.Round((y - vi.Inf) / (vi.Sup - vi.Inf), 3);
            r.DistVistaMm = Math.Round(Mm(Dist(vi)), 1);
            r.Zona = r.DistVistaMm < 0.05 ? "interior"
                : y > vi.Sup ? (x < vi.Izq ? "superior-izquierda" : x > vi.Der ? "superior-derecha" : "superior")
                : y < vi.Inf ? (x < vi.Izq ? "inferior-izquierda" : x > vi.Der ? "inferior-derecha" : "inferior")
                : x < vi.Izq ? "izquierda" : "derecha";
        }
    }

    /// <summary>Prioridad P0–P3 (§5). La regla vive en la capa pura (<see cref="Clasificacion"/>) para que las
    /// intenciones y los registros usen exactamente el mismo criterio.</summary>
    public static string Prioridad(DimRecord r) => Clasificacion.Prioridad(r.Feature, r.Regla);

    static bool UsaTabla(DimRecord r) => Clasificacion.UsaTabla(r.Norma, r.Regla, r.Tipo, r.Feature);
}
