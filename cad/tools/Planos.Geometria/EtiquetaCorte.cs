namespace Planos.Geometria;

/// <summary>
/// Zonas de las etiquetas de una línea de corte («A / .B4»), que la API de Inventor no expone (E-092). Medidas en 232
/// extremos de los planos generados (PDF de Inventor 2027), sin los márgenes de la fuente: la etiqueta va junto a la
/// flecha, que está a 0,55 cm del extremo hacia dentro.
///  · Línea vertical: de 1,05 a 3,25 cm de la línea, y de 0,15 a 0,85 cm del extremo hacia dentro.
///  · Línea horizontal: de 1,15 a 1,7 cm de la línea, y de 0,6 cm por fuera a 1,55 cm por dentro del extremo.
/// Va del lado de la vista en corte cuando esta queda claramente a un lado de la línea. Si no (la vista en corte de un eje
/// queda justo debajo de su línea vertical), del lado que pone Inventor por defecto: a la derecha de una línea vertical
/// y debajo de una horizontal, como en los 232 extremos medidos. Reservar los dos lados daba falsas alarmas.
/// Con estas zonas, sobre los 280 planos de referencia se marcan exactamente los 16 en los que un texto o una línea de cota
/// pisa una etiqueta real (experiments/pendiente/herramientas/evaluar_modelo_etiquetas.py).
/// </summary>
public static class EtiquetaCorte
{
    /// <param name="a">Un extremo de la línea de corte (cm de hoja).</param>
    /// <param name="b">El otro extremo.</param>
    /// <param name="centroCorte">Centro de la vista en corte, si se conoce.</param>
    public static List<Caja> Cajas((double X, double Y) a, (double X, double Y) b, (double X, double Y)? centroCorte)
    {
        var l = new List<Caja>();
        var horizontal = Math.Abs(b.X - a.X) >= Math.Abs(b.Y - a.Y);
        var lado = horizontal ? -1 : 1;   // por defecto: debajo de una línea horizontal, a la derecha de una vertical
        if (centroCorte is var (cx, cy))
        {
            var perp = horizontal ? cy - (a.Y + b.Y) / 2 : cx - (a.X + b.X) / 2;
            if (Math.Abs(perp) > 1.0) lado = Math.Sign(perp);
        }
        foreach (var (q, otro) in new[] { (a, b), (b, a) })
        {
            var hacia = horizontal ? Math.Sign(otro.X - q.X) : Math.Sign(otro.Y - q.Y);   // hacia dentro de la línea
            if (hacia == 0) hacia = 1;
            l.Add(horizontal
                ? Entre(q.X - hacia * 0.6, q.X + hacia * 1.55, q.Y + lado * 1.15, q.Y + lado * 1.7)
                : Entre(q.X + lado * 1.05, q.X + lado * 3.25, q.Y + hacia * 0.15, q.Y + hacia * 0.85));
        }
        return l;
    }

    static Caja Entre(double x0, double x1, double y0, double y1) => new(Math.Min(x0, x1), Math.Max(x0, x1), Math.Min(y0, y1), Math.Max(y0, y1));
}
