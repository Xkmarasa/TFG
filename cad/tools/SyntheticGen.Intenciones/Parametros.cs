namespace SyntheticGen;

// Parámetros de cada familia (el «modelo 3D» en forma de datos). Viven aquí, sin dependencia de Inventor, para que
// la capa de intenciones y sus pruebas los usen sin abrir Inventor. El modelado sigue en SyntheticGen/<Familia>.cs.

/// <summary>Un tramo cilíndrico del eje (mm).</summary>
public sealed record Tramo(double D, double L);

/// <summary>Chavetero en un tramo: ancho b, profundidad en eje t1 y longitud l (mm). Centrado en el tramo, salvo que
/// <paramref name="X"/> dé su comienzo (mm desde la cara izquierda): así lo traen los ejes leídos de un modelo (E-051).</summary>
public sealed record Chavetero(int Tramo, double B, double T1, double Largo, double? X = null);

/// <summary>Ranura para anillo elástico (DIN 471): en el tramo indicado, empieza en X (mm desde la cara izquierda).</summary>
public sealed record Ranura(int Tramo, double X, double D2, double M);

/// <param name="TramoAjuste">tramo con ajuste h6; −1 si no se conoce (ejes leídos: el ajuste no está en la geometría).</param>
/// <param name="SinChaflanIzq">el extremo izquierdo no lleva chaflán (ejes leídos); igual <paramref name="SinChaflanDer"/>.</param>
public sealed record EjeParams(IReadOnlyList<Tramo> Tramos, double Chaflan, double Redondeo, Chavetero? Chavetero, int TramoAjuste,
    Ranura? Ranura = null, string? Rosca = null, bool SinChaflanIzq = false, bool SinChaflanDer = false)
{
    /// <summary>Posición del centro del chavetero (mm desde la cara izquierda).</summary>
    public double CentroChavetero(Chavetero ch) => ch.X is double x ? x + ch.Largo / 2 : X0(ch.Tramo) + Tramos[ch.Tramo].L / 2;
    public double Longitud => Tramos.Sum(t => t.L);
    public double X0(int i) => Tramos.Take(i).Sum(t => t.L);
    public double DMax => Tramos.Max(t => t.D);
}


/// <summary>Brida/disco: diámetro exterior D, espesor e, agujero central d (H7), cubo opcional (Dh × h) y
/// N agujeros pasantes Øa equidistantes sobre una circunferencia de taladros Øp.</summary>
/// <param name="ChaflanInterior">chaflán a 45° de la boca del agujero en un extremo (mm; 0 = sin él). Las bridas sintéticas no
/// lo llevan; lo trae la lectura de bridas reales (E-102).</param>
public sealed record BridaParams(double D, double E, double DAgujero, double? DCubo, double? HCubo,
    int N, double DTaladro, double DPrimitivo, double AnguloInicial, double Chaflan, double? DCajeado = null, double? ProfCajeado = null,
    double ChaflanInterior = 0)
{
    public double Altura => E + (HCubo ?? 0);
}

/// <summary>
/// Casquillo con valona: tubo Ø exterior De × L con agujero Di (H7), valona Dv × tv en el extremo x=0,
/// chaflanes exterior e interior y, opcionalmente, taladro radial de engrase Øe a una distancia Xe.
/// Eje de revolución: X.
/// </summary>
/// <param name="SinAjuste">el agujero no lleva ajuste conocido (casquillos leídos: el ajuste no está en la geometría, E-052).</param>
public sealed record CasquilloParams(double De, double Di, double L, double? Dv, double? Tv, double Chaflan, double? DEngrase, double? XEngrase,
    bool SinAjuste = false)
{
    public double DMax => Dv ?? De;
}

/// <summary>
/// Escuadra / soporte en L: perfil L en el plano XY (ala horizontal 0..Lh × 0..T, ala vertical 0..T × 0..Lv),
/// extruido B en Z. Taladros pasantes en el ala horizontal (eje Y) y en la vertical (eje X), radio interior Ri.
/// </summary>
public sealed record EscuadraParams(double Lh, double Lv, double T, double B, double Ri,
    double DTaladro, double[] XsHorizontal, double[] YsVertical, double[] Zs)
{
}

/// <summary>Placa L×W×t con rejilla de taladros pasantes (nx × 2) a márgenes mx/my, y opcionalmente agujero central
/// con ajuste H7 o cajera rectangular centrada, y radios en las 4 esquinas.</summary>
/// <summary>Taladro pasante de una placa general, por sus coordenadas desde la esquina inferior izquierda (mm).</summary>
public sealed record TaladroXY(double X, double Y, double D, string? Rosca = null);

/// <param name="Taladros">placa general (E-060): taladros en cualquier posición. Si es null, la rejilla de 2 filas × Nx
/// columnas simétrica de siempre (Mx, Px, My, DTaladro, Rosca).</param>
public sealed record PlacaParams(double L, double W, double T, int Nx, double Mx, double Px, double My,
    double DTaladro, double? DCentral, double? CajeraL, double? CajeraW, double? CajeraProf, double? RadioEsquina, double? CajeraRadio = null, string? Rosca = null,
    IReadOnlyList<TaladroXY>? Taladros = null)
{
    public IEnumerable<double> Xs => Enumerable.Range(0, Nx).Select(i => Mx + i * Px);
    public IEnumerable<double> Ys => Nx > 0 ? new[] { My, W - My } : Array.Empty<double>();

    /// <summary>Todos los taladros (sin el agujero central), sea rejilla o placa general.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<TaladroXY> Agujeros => Taladros ?? Xs.SelectMany(x => Ys.Select(y => new TaladroXY(x, y, DTaladro, Rosca))).ToList();
}

