namespace Planos.Geometria;

/// <summary>
/// Hueco libre de la hoja para colocar una vista (E-115): el rectángulo, sin tocar nada de lo ocupado, en el que cabe más
/// grande una vista de proporciones dadas. Sirve para la isométrica del plano de conjunto cuando la lista de piezas ocupa
/// la columna de la derecha.
/// </summary>
public static class Huecos
{
    /// <summary>
    /// Rectángulo dentro de <paramref name="util"/> que no toca ninguna caja de <paramref name="ocupadas"/> y en el que una
    /// vista de <paramref name="ancho"/> × <paramref name="alto"/> (a escala 1) cabe con el mayor factor. Los bordes que se
    /// prueban son los del borde útil y los de las cajas ocupadas, que bastan para encontrar los huecos maximales. A igual
    /// factor, el de mayor área. Devuelve null si no queda ningún hueco.
    /// </summary>
    public static (Caja Hueco, double Factor)? MejorPara(Caja util, IReadOnlyList<Caja> ocupadas, double ancho, double alto)
    {
        var xs = new SortedSet<double> { util.X0, util.X1 };
        var ys = new SortedSet<double> { util.Y0, util.Y1 };
        foreach (var c in ocupadas)
        {
            foreach (var x in new[] { c.X0, c.X1 }) if (x > util.X0 && x < util.X1) xs.Add(x);
            foreach (var y in new[] { c.Y0, c.Y1 }) if (y > util.Y0 && y < util.Y1) ys.Add(y);
        }
        var bx = xs.ToArray(); var by = ys.ToArray();
        (Caja, double)? mejor = null;
        for (var i = 0; i < bx.Length; i++)
            for (var j = i + 1; j < bx.Length; j++)
                for (var a = 0; a < by.Length; a++)
                    for (var b = a + 1; b < by.Length; b++)
                    {
                        var r = new Caja(bx[i], bx[j], by[a], by[b]);
                        var f = Math.Min(r.Ancho / ancho, r.Alto / alto);
                        // A igual factor, el hueco mayor: deja más sitio para los globos de la vista.
                        if (mejor is { } m && (f < m.Item2 - 1e-9 || (f < m.Item2 + 1e-9 && r.Ancho * r.Alto <= m.Item1.Ancho * m.Item1.Alto))) continue;
                        if (ocupadas.Any(c => r.Toca(c))) continue;
                        mejor = (r, f);
                    }
        return mejor;
    }
}
