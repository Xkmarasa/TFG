namespace Planos.Geometria;

/// <summary>
/// Huecos no circulares de una placa de chapa (E-121): ventanas rectangulares (con o sin radio en las esquinas), colisos y
/// entallas rectangulares en un canto. Se clasifican a partir de las paredes planas del hueco y de los arcos de sus
/// esquinas o de sus extremos, en el plano de la placa, sin Inventor.
/// </summary>
public static class Recortes
{
    /// <summary>Hueco reconocido. Ventana y coliso: centro (X, Y), ancho W (a lo largo de U) y alto H (a lo largo de V) y
    /// radio de las esquinas R (en un coliso, la mitad del lado menor). Entalla: <paramref name="Canto"/> en el que se abre,
    /// centro de su boca (X, Y) sobre el canto, ancho W a lo largo del canto, fondo H hacia dentro y radio R de sus rincones.
    /// Esquina recortada: <paramref name="Canto"/> = «esquina inferior izquierda»…, la esquina de la placa (X, Y), sus lados W
    /// (a lo largo de U) y H (a lo largo de V) y el radio R de su rincón.</summary>
    public sealed record Recorte(string Tipo, double X, double Y, double W, double H, double R, string? Canto = null);

    /// <summary>Pared plana del hueco, perpendicular a la placa: un segmento a lo largo de U (V constante) o de V (U constante).</summary>
    public readonly record struct Pared(double U0, double U1, double V0, double V1)
    {
        public bool AlLargoDeU(double tol) => Math.Abs(V1 - V0) <= tol;
        public bool AlLargoDeV(double tol) => Math.Abs(U1 - U0) <= tol;
    }

    /// <summary>
    /// Clasifica un grupo de paredes y arcos (centro y radio de los cilindros cóncavos) de un mismo hueco, dentro del
    /// contorno de la placa (u0..u1 × v0..v1). Devuelve null si no es una ventana, un coliso ni una entalla rectangular.
    /// </summary>
    public static Recorte? Clasificar(IReadOnlyList<Pared> paredes, IReadOnlyList<(double U, double V, double R)> arcos,
        (double U0, double U1, double V0, double V1) placa, double tol)
    {
        if (paredes.Count == 0) return null;
        var u0 = Math.Min(paredes.Min(p => p.U0), arcos.Count > 0 ? arcos.Min(a => a.U - a.R) : double.MaxValue);
        var u1 = Math.Max(paredes.Max(p => p.U1), arcos.Count > 0 ? arcos.Max(a => a.U + a.R) : double.MinValue);
        var v0 = Math.Min(paredes.Min(p => p.V0), arcos.Count > 0 ? arcos.Min(a => a.V - a.R) : double.MaxValue);
        var v1 = Math.Max(paredes.Max(p => p.V1), arcos.Count > 0 ? arcos.Max(a => a.V + a.R) : double.MinValue);
        bool Cerca(double a, double b) => Math.Abs(a - b) <= tol;
        // Lado de cada pared (izquierda, derecha, abajo, arriba); una pared que no está en un lado de la caja no es de un
        // hueco rectangular.
        var lados = new HashSet<char>();
        foreach (var p in paredes)
        {
            if (p.AlLargoDeV(tol) && Cerca(p.U0, u0)) lados.Add('I');
            else if (p.AlLargoDeV(tol) && Cerca(p.U0, u1)) lados.Add('D');
            else if (p.AlLargoDeU(tol) && Cerca(p.V0, v0)) lados.Add('B');
            else if (p.AlLargoDeU(tol) && Cerca(p.V0, v1)) lados.Add('A');
            else return null;
        }
        var radios = arcos.Select(a => a.R).Distinct().ToList();
        if (radios.Count > 1 && radios.Any(r => !Cerca(r, radios[0]))) return null;
        var r0 = arcos.Count > 0 ? arcos[0].R : 0;
        double w = u1 - u0, h = v1 - v0, xc = (u0 + u1) / 2, yc = (v0 + v1) / 2;
        // ¿Toca el contorno? Una entalla se abre en un solo canto.
        var cantos = new List<string>();
        if (Cerca(u0, placa.U0)) cantos.Add("izquierdo");
        if (Cerca(u1, placa.U1)) cantos.Add("derecho");
        if (Cerca(v0, placa.V0)) cantos.Add("inferior");
        if (Cerca(v1, placa.V1)) cantos.Add("superior");
        bool EnRincon((double U, double V, double R) a, IEnumerable<(double U, double V)> centros) =>
            centros.Any(c => Cerca(a.U, c.U) && Cerca(a.V, c.V));
        if (cantos.Count == 0)
        {
            // Ventana: paredes en los cuatro lados y, si hay arcos, uno por esquina, todos del mismo radio.
            if (lados.Count == 4)
            {
                var esquinas = new[] { (u0 + r0, v0 + r0), (u1 - r0, v0 + r0), (u0 + r0, v1 - r0), (u1 - r0, v1 - r0) };
                if (arcos.Count is 0 or 4 && arcos.All(a => EnRincon(a, esquinas)))
                    return new Recorte("ventana", xc, yc, w, h, r0);
                return null;
            }
            // Coliso: dos paredes paralelas y un arco en cada extremo, de radio la mitad del lado menor.
            if (arcos.Count == 2 && (lados.SetEquals(new[] { 'A', 'B' }) && Cerca(r0, h / 2) && arcos.All(a => EnRincon(a, new[] { (u0 + r0, yc), (u1 - r0, yc) }))
                                  || lados.SetEquals(new[] { 'I', 'D' }) && Cerca(r0, w / 2) && arcos.All(a => EnRincon(a, new[] { (xc, v0 + r0), (xc, v1 - r0) }))))
                return new Recorte("coliso", xc, yc, w, h, r0);
            return null;
        }
        if (cantos.Count == 2)
        {
            // Esquina recortada: toca dos cantos contiguos, con paredes en sus dos lados interiores y, si hay arco, uno en el
            // rincón. Se describe por la esquina de la placa (X, Y) y sus lados a lo largo de U (W) y de V (H).
            var izq = cantos.Contains("izquierdo"); var inf = cantos.Contains("inferior");
            if (izq == cantos.Contains("derecho") || inf == cantos.Contains("superior")) return null;   // no contiguos
            var interiores = new HashSet<char> { izq ? 'D' : 'I', inf ? 'A' : 'B' };
            var rincon = (izq ? u1 - r0 : u0 + r0, inf ? v1 - r0 : v0 + r0);
            if (!lados.SetEquals(interiores) || arcos.Count is not (0 or 1) || !arcos.All(a => EnRincon(a, new[] { rincon }))) return null;
            var esquina = $"esquina {(inf ? "inferior" : "superior")} {(izq ? "izquierda" : "derecha")}";
            return new Recorte("esquina", izq ? u0 : u1, inf ? v0 : v1, w, h, r0, esquina);
        }
        if (cantos.Count != 1) return null;
        // Entalla: paredes en los otros tres lados y, si hay arcos, uno en cada rincón del fondo.
        var (abierto, rincones, x, y, ancho, fondo) = cantos[0] switch
        {
            "inferior" => ('B', new[] { (u0 + r0, v1 - r0), (u1 - r0, v1 - r0) }, xc, v0, w, h),
            "superior" => ('A', new[] { (u0 + r0, v0 + r0), (u1 - r0, v0 + r0) }, xc, v1, w, h),
            "izquierdo" => ('I', new[] { (u1 - r0, v0 + r0), (u1 - r0, v1 - r0) }, u0, yc, h, w),
            _ => ('D', new[] { (u0 + r0, v0 + r0), (u0 + r0, v1 - r0) }, u1, yc, h, w),
        };
        var esperados = new HashSet<char>("IDBA".Where(c => c != abierto));
        if (!lados.SetEquals(esperados) || arcos.Count is not (0 or 2) || !arcos.All(a => EnRincon(a, rincones))) return null;
        return new Recorte("entalla", x, y, ancho, fondo, r0, cantos[0]);
    }
}
