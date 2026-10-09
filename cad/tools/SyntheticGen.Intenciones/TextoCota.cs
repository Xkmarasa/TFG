using System.Globalization;
using System.Text.RegularExpressions;

namespace SyntheticGen;

/// <summary>
/// Lectura de los valores escritos en un plano: textos de cota, notas y celdas de tablas (revisor V8, E-080). Sin Inventor,
/// para poder probarla aparte. Los números pueden ser «8,80», «15», «.150» (los planos en pulgadas omiten el cero) o, en
/// pulgadas, fracciones «1/8» y «2 3/16». La «n» es el Ø en la fuente de símbolos de Inventor («n8,80 THRU»).
/// </summary>
public static class TextoCota
{
    public static readonly Regex Diametro = new(@"(?<![A-Za-z])[nØø⌀]\s?((?:\d+\s+)?\d+/\d+|\d*[.,]?\d+)", RegexOptions.Compiled);
    public static readonly Regex Rosca = new(@"(?<![A-Za-z])M\s?(\d+(?:[.,]\d+)?)", RegexOptions.Compiled);
    public static readonly Regex Radio = new(@"(?<![A-Za-z])R\s?(\d*[.,]?\d+)", RegexOptions.Compiled);
    public static readonly Regex Chaflan = new(@"(\d*[.,]?\d+)\s*[x×]\s*45", RegexOptions.Compiled);

    /// <summary>Valor de un número del plano, en sus unidades. Lanza <see cref="FormatException"/> si no se puede leer.</summary>
    public static double Numero(string s)
    {
        s = s.Trim();
        if (!s.Contains('/')) return double.Parse(s.Replace(',', '.'), CultureInfo.InvariantCulture);
        var partes = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var f = partes[^1].Split('/');
        var den = double.Parse(f[1], CultureInfo.InvariantCulture);
        if (den == 0) throw new FormatException("fracción con denominador 0: " + s);
        var v = double.Parse(f[0], CultureInfo.InvariantCulture) / den;
        return partes.Length > 1 ? double.Parse(partes[0], CultureInfo.InvariantCulture) + v : v;
    }

    /// <summary>Diámetros de un texto, en mm, con <paramref name="mmPorUnidad"/> (25,4 en un plano en pulgadas).</summary>
    public static IEnumerable<double> Diametros(string texto, double mmPorUnidad = 1) =>
        Diametro.Matches(texto).Select(m => Numero(m.Groups[1].Value) * mmPorUnidad);
}
