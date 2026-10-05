namespace SyntheticGen;

/// <summary>
/// Asignación de vista (especificación §7–§8, §76–78). Cada intención trae sus vistas admisibles por preferencia; se le
/// asigna la primera que exista en el plan. Si no existe ninguna, se usa su representación alternativa (p. ej. la
/// profundidad de una cajera como nota en planta cuando no hay corte) o se RECHAZA con motivo (§82): nunca se crea
/// una cota en una vista donde la característica no es visible en verdadera magnitud.
/// </summary>
public static class AsignadorVistas
{
    public static void Asignar(IReadOnlyList<DimensionIntent> intents, IReadOnlyList<VistaPlan> vistas)
    {
        var roles = vistas.Select(v => v.Rol).ToHashSet();
        foreach (var it in intents)
        {
            it.TipoFinal = it.Tipo;
            if (it.VistasPermitidas.Count == 0 || it.VistasPermitidas.Contains("general"))
            {
                it.Vista = "general";
                it.Pasar(EstadoIntencion.Aceptada, "anotación general de la hoja");
                continue;
            }
            var v = it.VistasPermitidas.FirstOrDefault(roles.Contains);
            if (v != null)
            {
                it.Vista = v;
                var natural = v == it.VistasPermitidas[0];
                it.Pasar(EstadoIntencion.Aceptada, natural ? $"vista natural «{v}»" : $"vista natural «{it.VistasPermitidas[0]}» no planificada; se usa «{v}»");
            }
            else if (it.Alternativa is { } alt && roles.Contains(alt.Vista))
            {
                it.Vista = alt.Vista;
                it.TipoFinal = alt.Tipo;
                it.Pasar(EstadoIntencion.Aceptada, $"ninguna vista admisible ({string.Join(", ", it.VistasPermitidas)}); alternativa: {alt.Tipo} en «{alt.Vista}»");
            }
            else
                it.Pasar(EstadoIntencion.Rechazada, $"ninguna vista admisible planificada ({string.Join(", ", it.VistasPermitidas)}) y sin alternativa");
        }
    }
}

/// <summary>
/// Colocación inicial (especificación §10–§11, §45): lado de cada serie según la <see cref="NormaDibujo"/> y las vistas
/// vecinas, y fila por orden de magnitud (la menor más cerca de la pieza, la total por fuera). Es la posición de
/// PARTIDA: los conflictos los resuelve después el optimizador global con su función de coste (§46–47).
/// </summary>
public static class Colocador
{
    public static void Colocar(IReadOnlyList<DimensionIntent> intents, IReadOnlyList<VistaPlan> vistas, NormaDibujo norma)
    {
        var ocupados = vistas.ToDictionary(v => v.Rol, v => v.LadosOcupados);
        foreach (var it in intents.Where(i => i.Estado == EstadoIntencion.Aceptada))
        {
            if (it.LadoPreferido is Lado lp) { it.Lado = lp; continue; }
            if (it.TipoFinal != TipoCota.Lineal) { it.Lado = Lado.Libre; continue; }
            var pref = it.Orientacion == Orientacion.Vertical ? norma.LadoVerticales : norma.LadoHorizontales;
            var occ = it.Vista != null && ocupados.TryGetValue(it.Vista, out var o) ? o : Array.Empty<Lado>();
            it.Lado = occ.Contains(pref) && !occ.Contains(NormaDibujo.Opuesto(pref)) ? NormaDibujo.Opuesto(pref) : pref;
        }

        // Ancla equivalente más cercana al lado elegido (la serie de arriba se refiere a la fila de taladros superior…).
        foreach (var it in intents.Where(i => i.Estado == EstadoIntencion.Aceptada && i.AnclasEquivalentes is { Count: > 0 } && i.Anclas.Count >= 2))
        {
            var mejor = it.Lado switch
            {
                Lado.Arriba => it.AnclasEquivalentes!.MaxBy(a => a.Y),
                Lado.Abajo => it.AnclasEquivalentes!.MinBy(a => a.Y),
                Lado.Derecha => it.AnclasEquivalentes!.MaxBy(a => a.X),
                Lado.Izquierda => it.AnclasEquivalentes!.MinBy(a => a.X),
                _ => null,
            };
            if (mejor != null) it.Anclas[1] = mejor;
        }

        // Filas: dentro de cada serie (grupo) por valor creciente — §11 capas por distancia.
        foreach (var g in intents.Where(i => i.Estado == EstadoIntencion.Aceptada && i.Grupo != null).GroupBy(i => (i.Grupo, i.Vista, i.Lado)))
        {
            var fila = 0;
            foreach (var it in g.OrderBy(i => i.ValorMm))
            {
                it.Fila = fila++;
                it.DistanciaCm = norma.PrimeraFilaCm + norma.PasoFilaCm * it.Fila;
            }
        }
        foreach (var it in intents.Where(i => i.Estado == EstadoIntencion.Aceptada && i.Grupo == null && i.TipoFinal == TipoCota.Lineal))
            it.DistanciaCm = it.Lado == Lado.Interior ? 0.6 : norma.PrimeraFilaCm;
    }

    /// <summary>Espacio que reservan las series alrededor de una vista (cm de papel): lo usa la elección de escala.</summary>
    public static (double Arriba, double Abajo, double Izquierda, double Derecha) Reserva(IReadOnlyList<DimensionIntent> intents, string vista, NormaDibujo norma)
    {
        double R(Lado l)
        {
            var filas = intents.Where(i => i.Estado == EstadoIntencion.Aceptada && i.Vista == vista && i.Lado == l && i.TipoFinal == TipoCota.Lineal)
                               .Select(i => i.Fila).DefaultIfEmpty(-1).Max();
            return filas < 0 ? 0.6 : norma.PrimeraFilaCm + norma.PasoFilaCm * filas + 0.6;
        }
        return (R(Lado.Arriba), R(Lado.Abajo), R(Lado.Izquierda), R(Lado.Derecha));
    }

    /// <summary>Dirección (grados) más despejada para el texto de un Ø/radio: la que más se aleja angularmente de los
    /// obstáculos vecinos (centros de otros taladros). Candidatas: diagonales primero (el texto no tapa ejes).</summary>
    public static double DireccionDespejada(double cx, double cy, IEnumerable<(double X, double Y)> obstaculos, IEnumerable<double>? excluir = null)
    {
        var obs = obstaculos.Where(o => Math.Abs(o.X - cx) > 1e-9 || Math.Abs(o.Y - cy) > 1e-9).ToList();
        var ex = excluir?.ToList() ?? new List<double>();
        var cands = new[] { 45.0, 135, 225, 315, 90, 270, 0, 180 }.Where(a => ex.All(e => DifAng(a, e) > 1)).ToList();
        if (obs.Count == 0) return cands[0];
        return cands.OrderByDescending(a => obs.Min(o => DifAng(a, Math.Atan2(o.Y - cy, o.X - cx) * 180 / Math.PI))).First();
    }

    public static double DifAng(double a, double b) => Math.Abs(((a - b) % 360 + 540) % 360 - 180);
}
