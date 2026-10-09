namespace Planos.Geometria;

/// <summary>Esquina de la hoja (o de su borde útil).</summary>
public enum Esquina { ArribaDerecha, ArribaIzquierda, AbajoDerecha, AbajoIzquierda }

/// <summary>Búsqueda de un hueco libre en la hoja para un rectángulo (una vista que se añade al final, E-077).</summary>
public static class Hueco
{
    /// <summary>
    /// Rectángulo de <paramref name="ancho"/> × <paramref name="alto"/> dentro de <paramref name="borde"/> que no toca
    /// ninguna caja ni ningún tramo, lo más cerca posible de la <paramref name="esquina"/> pedida (distancia de su esquina
    /// a la del borde). Recorre posiciones cada <paramref name="paso"/> cm. Devuelve null si no cabe en ningún sitio.
    /// </summary>
    public static Caja? Buscar(Caja borde, IReadOnlyList<Caja> cajas, IReadOnlyList<Segmento> tramos, double ancho, double alto,
        Esquina esquina, double paso = 0.25)
    {
        if (ancho > borde.Ancho || alto > borde.Alto) return null;
        var derecha = esquina is Esquina.ArribaDerecha or Esquina.AbajoDerecha;
        var arriba = esquina is Esquina.ArribaDerecha or Esquina.ArribaIzquierda;
        // Desplazamientos desde la esquina pedida, ordenados por distancia: la primera posición libre es la más cercana.
        int nx = (int)Math.Floor((borde.Ancho - ancho) / paso), ny = (int)Math.Floor((borde.Alto - alto) / paso);
        var orden = new List<(int I, int J)>((nx + 1) * (ny + 1));
        for (var i = 0; i <= nx; i++) for (var j = 0; j <= ny; j++) orden.Add((i, j));
        orden.Sort((a, b) => (a.I * a.I + a.J * a.J).CompareTo(b.I * b.I + b.J * b.J));
        foreach (var (i, j) in orden)
        {
            var x0 = derecha ? borde.X1 - ancho - i * paso : borde.X0 + i * paso;
            var y0 = arriba ? borde.Y1 - alto - j * paso : borde.Y0 + j * paso;
            var c = new Caja(x0, x0 + ancho, y0, y0 + alto);
            if (!cajas.Any(o => o.Toca(c)) && !Geometria.Toca(tramos, c)) return c;
        }
        return null;
    }
}
