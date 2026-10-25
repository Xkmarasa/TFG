namespace Planos.Geometria;

/// <summary>
/// Plano del corte que deja ver los componentes ocultos de un plano de conjunto (E-115). Como hace el delineante, el corte
/// pasa por el centro de los componentes (por sus ejes), no por su borde: un componente cortado cerca de su borde apenas
/// deja una franja y puede quedar tapado por lo que lo rodea.
/// </summary>
public static class Cortes
{
    /// <summary>
    /// Altura (en la hoja) del corte horizontal entre <paramref name="min"/> y <paramref name="max"/> que mejor atraviesa los
    /// elementos ocultos. <paramref name="rangos"/> son las alturas que ocupa cada aparición de cada elemento. Se prueban los
    /// centros de las apariciones y cada elemento suma lo céntrico que lo corta su mejor aparición: 1 por el centro, 0 en
    /// el borde o fuera. Devuelve null si ningún centro cae dentro del intervalo.
    /// </summary>
    public static double? MejorAltura(IReadOnlyList<(int Elemento, double Y0, double Y1)> rangos, double min, double max)
    {
        static double Centrado(double y, double y0, double y1)
        {
            var media = (y1 - y0) / 2;
            if (media < 1e-9) return Math.Abs(y - y0) < 1e-9 ? 1 : 0;
            return Math.Max(0, 1 - Math.Abs(y - (y0 + y1) / 2) / media);
        }
        double? mejor = null; var puntos = -1.0;
        foreach (var c in rangos.Select(r => (r.Y0 + r.Y1) / 2).Where(c => c > min && c < max).Distinct())
        {
            var p = rangos.GroupBy(r => r.Elemento).Sum(g => g.Max(r => Centrado(c, r.Y0, r.Y1)));
            if (p > puntos + 1e-9) { puntos = p; mejor = c; }
        }
        return mejor;
    }
}
