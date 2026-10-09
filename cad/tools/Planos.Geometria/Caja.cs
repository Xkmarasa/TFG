namespace Planos.Geometria;

/// <summary>Rectángulo alineado con los ejes de la hoja (cm): de <see cref="X0"/> a <see cref="X1"/> y de <see cref="Y0"/> a <see cref="Y1"/>.</summary>
public readonly record struct Caja(double X0, double X1, double Y0, double Y1)
{
    public double Ancho => X1 - X0;
    public double Alto => Y1 - Y0;
    public double Cx => (X0 + X1) / 2;
    public double Cy => (Y0 + Y1) / 2;

    public Caja Mover(double dx, double dy) => new(X0 + dx, X1 + dx, Y0 + dy, Y1 + dy);

    /// <summary>La caja crecida <paramref name="margen"/> por cada lado (encogida si es negativo).</summary>
    public Caja Ampliar(double margen) => new(X0 - margen, X1 + margen, Y0 - margen, Y1 + margen);

    /// <summary>
    /// ¿Se solapan las dos cajas, o quedan a menos de <paramref name="holgura"/>? Compartir solo un borde no es solaparse:
    /// dos textos alineados uno junto a otro no chocan.
    /// </summary>
    public bool Toca(in Caja otra, double holgura = 0) =>
        X0 - holgura < otra.X1 && X1 + holgura > otra.X0 && Y0 - holgura < otra.Y1 && Y1 + holgura > otra.Y0;

    /// <summary>¿Está entera dentro de <paramref name="exterior"/> (con los bordes incluidos)?</summary>
    public bool Dentro(in Caja exterior) => X0 >= exterior.X0 && X1 <= exterior.X1 && Y0 >= exterior.Y0 && Y1 <= exterior.Y1;
}

/// <summary>Segmento recto de la hoja (cm), de (<see cref="X1"/>, <see cref="Y1"/>) a (<see cref="X2"/>, <see cref="Y2"/>).</summary>
public readonly record struct Segmento(double X1, double Y1, double X2, double Y2)
{
    public double Largo => Math.Sqrt((X2 - X1) * (X2 - X1) + (Y2 - Y1) * (Y2 - Y1));
}
