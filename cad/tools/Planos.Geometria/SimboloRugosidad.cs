namespace Planos.Geometria;

/// <summary>
/// Dónde dibuja Inventor un símbolo de rugosidad respecto a su posición (<c>SurfaceTextureSymbol.Position</c>), que es lo
/// único que da la API: no da su caja (E-093). Medido en los 447 símbolos de los 280 planos de referencia, cruzando la
/// posición de la API con el texto «Ra …» del PDF de Inventor 2027 (sin los márgenes de la fuente):
///  · normal: el texto va de +1,06 a +2,36 cm en x y de +0,80 a +1,06 cm en y;
///  · girado 180°: el símbolo apoyado en la superficie (su directriz tiene longitud nula) bajo una arista inferior, como
///    el del asiento h6 bajo la silueta de un eje: de −2,52 a −1,22 cm en x y de −1,07 a −0,81 cm en y.
/// La caja anterior, aproximada (de −0,1 a +1,6 y de −0,1 a +0,7), solo coincidía en parte con el texto: sobre los 280
/// planos, la medida marca exactamente los 18 símbolos con algo encima (experiments/pendiente/herramientas/
/// evaluar_modelo_simbolos.py). La anchura del texto se escala con su número de caracteres («Ra 0,8» = 6).
/// </summary>
public static class SimboloRugosidad
{
    const double AnchoSeis = 1.30;   // «Ra 0,8» sin márgenes (cm)

    static double Ancho(int caracteres) => AnchoSeis * Math.Max(1, caracteres) / 6.0;

    /// <summary>Caja del texto («Ra 0,8»).</summary>
    public static Caja CajaTexto(double x, double y, bool girado, int caracteres = 6) => girado
        ? new Caja(x - 1.22 - Ancho(caracteres), x - 1.22, y - 1.07, y - 0.81)
        : new Caja(x + 1.06, x + 1.06 + Ancho(caracteres), y + 0.80, y + 1.06);

    /// <summary>
    /// Caja del símbolo entero (triángulo, barra y texto): ningún texto de cota debe pisarlo. Medida en el trazo del PDF de
    /// 167 símbolos: normal, de −0,37 a +2,40 cm en x y de 0 a +1,38 en y; girado, de −2,56 a +0,22 en x y de −1,39 a 0.
    /// No pasa de la superficie en la que se apoya: una caja estimada que la pasaba 1 mm tocaba el texto del Ø dentro del eje.
    /// </summary>
    public static Caja CajaEntera(double x, double y, bool girado, int caracteres = 6) => girado
        ? new Caja(x - 1.26 - Ancho(caracteres), x + 0.22, y - 1.39, y)
        : new Caja(x - 0.37, x + 1.10 + Ancho(caracteres), y, y + 1.38);

    /// <summary>
    /// ¿Va girado? Solo el símbolo apoyado en la superficie (los nodos de su directriz coinciden) cuando la arista es inferior:
    /// hay contorno de la vista justo encima del punto de apoyo y ninguno justo debajo.
    /// </summary>
    public static bool Girado(IReadOnlyList<(double X, double Y)> nodos, IReadOnlyList<Segmento> vista)
    {
        if (nodos.Count < 2) return false;
        var (ax, ay) = nodos[0];
        var (bx, by) = nodos[^1];
        if (Math.Abs(ax - bx) > 0.05 || Math.Abs(ay - by) > 0.05) return false;   // directriz de verdad: normal
        var arriba = new Segmento(ax, ay + 0.05, ax, ay + 3);
        var abajo = new Segmento(ax, ay - 0.05, ax, ay - 3);
        return vista.Any(s => Geometria.Cruzan(s, arriba)) && !vista.Any(s => Geometria.Cruzan(s, abajo));
    }
}
