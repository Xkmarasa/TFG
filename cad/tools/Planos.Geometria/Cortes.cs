namespace Planos.Geometria;

/// <summary>
/// Plano del corte que deja ver los componentes ocultos de un plano de conjunto (E-115). Como hace el delineante, el corte
/// pasa por el centro de los componentes (por sus ejes), no por su borde: un componente cortado cerca de su borde apenas
/// deja una franja y puede quedar tapado por lo que lo rodea.
/// </summary>
public static class Cortes
{
    /// <summary>Piezas que no se cortan a lo largo (UNE-EN ISO 128-3): tornillería, pasadores, chavetas y ejes, por su nombre,
    /// número de pieza o descripción (en español, inglés o alemán, o por la norma ISO o DIN de la pieza). E-119.</summary>
    static readonly System.Text.RegularExpressions.Regex NoSeCortan = new(
        @"(?<![a-z])(tornillo|tuerca|arandela|perno|pasador|chaveta|remache|esp[aá]rrago|prisionero|eje|[aá]rbol|screw|bolt|nut|washer|pin|dowel|key|rivet|stud|shaft|axle|spindle|schraube|mutter|scheibe|stift|welle|"
        + @"iso[\s_-]*(4014|4017|4032|4034|4035|4762|7089|7090|7380|10642|2338|8734|8752|2341)|din[\s_-]*(912|931|933|934|125|127|439|985|6912|7984|7991|6325|1481|6885|471|472))(?![a-z])",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>¿Es una pieza que no se corta a lo largo (tornillo, tuerca, arandela, pasador, chaveta, eje…), por su texto?</summary>
    public static bool NoSeCorta(string texto) => NoSeCortan.IsMatch(texto);

    /// <summary>
    /// ¿Corta a lo largo un plano de normal (nx, ny, nz) una pieza con esa caja (lados ax, ay, az en los ejes del conjunto)?
    /// El eje de la pieza es el lado largo si es alargada (tornillo, eje) o su espesor si es plana (arandela, tuerca); el
    /// corte es longitudinal si el plano contiene ese eje. Si la caja no tiene un eje claro, se trata como longitudinal.
    /// </summary>
    public static bool Longitudinal(double ax, double ay, double az, double nx, double ny, double nz)
    {
        var lados = new[] { (L: ax, V: (1.0, 0.0, 0.0)), (L: ay, V: (0.0, 1.0, 0.0)), (L: az, V: (0.0, 0.0, 1.0)) }.OrderByDescending(t => t.L).ToArray();
        (double X, double Y, double Z)? eje = lados[0].L > 1.5 * lados[1].L ? lados[0].V : lados[2].L < 0.67 * lados[1].L ? lados[2].V : null;
        return eje is not { } e || Math.Abs(e.X * nx + e.Y * ny + e.Z * nz) <= 0.5;
    }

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
