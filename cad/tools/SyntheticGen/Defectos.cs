using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Inyección de defectos conocidos en planos propios, para evaluar el revisor (V8, E-073) con una verdad exacta. De cada
/// plano se guarda una copia por tipo de defecto, con un único defecto:
///  · falta_diametro: se borra la cota o la nota que define un Ø;
///  · texto_sobre_linea: el texto de una cota se pone sobre una línea auxiliar de otra;
///  · fuera_de_hoja: el texto de una cota se saca del borde útil;
///  · solape: el texto de una cota se pone encima del de otra;
///  · primera_fila: una serie de estilo (dos filas o más en un lado de una vista sin otra vista al lado) se acerca 5 mm a su
///    vista (desviación de estilo; E-105: antes, las horizontales de debajo de la primera vista, aunque estuvieran encajadas);
///  · cota_repetida: una cota de Ø se duplica en otra posición, sobre el mismo elemento (una cota que sobra, E-074);
///  · escala_equivocada: la nota general indica otra escala (1:1, o 1:2 si era 1:1) (E-078);
///  · campo_vacio: se vacía el título del plano, un campo del cajetín que los planos propios rellenan siempre (E-078).
/// Escribe defectos.json con la verdad de cada copia.
/// Uso: SyntheticGen --inyectar-defectos &lt;carpeta&gt; &lt;salida&gt; [semilla] [tipo,tipo…]
/// </summary>
public static class Defectos
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static readonly string[] Tipos = { "falta_diametro", "texto_sobre_linea", "fuera_de_hoja", "solape", "primera_fila", "cota_repetida",
        "escala_equivocada", "campo_vacio" };
    static readonly Regex ReEscala = new(@"(?<=Escala\s*)(\d+(?:[.,]\d+)?\s*:\s*\d+(?:[.,]\d+)?)", RegexOptions.IgnoreCase);
    static readonly Regex ReDiametro = new(@"(?<![A-Za-z])[nØø⌀]\s?(\d+(?:[.,]\d+)?)");

    public static void Run(Application app, string root, string salida, int semilla, Action<string> log, string[]? soloTipos = null)
    {
        Directory.CreateDirectory(salida);
        var idws = Directory.GetFiles(root, "*.idw", SearchOption.AllDirectories).Where(f => !f.Contains("OldVersions")).OrderBy(f => f).ToList();
        var verdad = new List<object>();
        var rnd = new Random(semilla);
        foreach (var idw in idws)
            foreach (var tipo in soloTipos ?? Tipos)
            {
                DrawingDocument? doc = null;
                try
                {
                    doc = (DrawingDocument)app.Documents.Open(idw, false);
                    var hoja = doc.Sheets[1];
                    var d = Aplicar(app, hoja, tipo, rnd);
                    if (d == null) continue;   // el plano no admite ese defecto (p. ej. no tiene ningún Ø)
                    hoja.Update();
                    d["efectivo"] = Efectivo(hoja, tipo, d);
                    var plano = Path.GetFileNameWithoutExtension(idw) + "__" + tipo;
                    doc.SaveAs(Path.Combine(salida, plano + ".idw"), true);
                    d["plano"] = plano; d["original"] = Path.GetFileNameWithoutExtension(idw); d["tipo"] = tipo;
                    verdad.Add(d);
                }
                catch (Exception ex) { log($"  ✗ {Path.GetFileName(idw)} · {tipo}: {ex.Message}"); }
                finally { try { doc?.Close(true); } catch { } }
                Inv.Liberar(app);
            }
        File.WriteAllText(Path.Combine(salida, "defectos.json"), JsonSerializer.Serialize(verdad, Json), new UTF8Encoding(false));
        log($"Defectos: {verdad.Count} copias de {idws.Count} planos");
    }

    static string Etiqueta(GeneralDimension d) { try { return d.Text.Text; } catch { return ""; } }

    /// <summary>
    /// ¿Se produjo de verdad el defecto? Al mover un texto, Inventor puede recolocarlo (p. ej., llevar la línea de cota con
    /// él), así que se mide la caja del texto tal como la da Inventor después de actualizar la hoja, sin la caja orientada
    /// ni la holgura del revisor: se solapa con la otra caja, toca una de sus líneas o sale del borde útil. Quitar un Ø y
    /// mover una fila son siempre efectivos.
    /// </summary>
    static bool Efectivo(Sheet hoja, string tipo, Dictionary<string, object> d)
    {
        var dims = hoja.DrawingDimensions.GeneralDimensions.Cast<GeneralDimension>().ToList();
        GeneralDimension? Buscar(string clave) => d.TryGetValue(clave, out var t) ? dims.FirstOrDefault(x => Etiqueta(x) == (string)t) : null;
        var a = Buscar("cota"); var b = Buscar("sobre");
        var ca = a == null ? null : LectorHoja.Texto(a);
        switch (tipo)
        {
            case "fuera_de_hoja": return ca is Planos.Geometria.Caja x && !x.Dentro(LectorHoja.BordeUtil(hoja));
            case "solape": return ca is Planos.Geometria.Caja x1 && b != null && LectorHoja.Texto(b) is Planos.Geometria.Caja y && x1.Toca(y);
            case "texto_sobre_linea": return ca is Planos.Geometria.Caja x2 && b != null && Planos.Geometria.Geometria.Toca(LectorHoja.Lineas(b), x2);
            default: return true;
        }
    }

    static Dictionary<string, object>? Aplicar(Application app, Sheet hoja, string tipo, Random rnd)
    {
        var dims = hoja.DrawingDimensions.GeneralDimensions.Cast<GeneralDimension>().ToList();
        var lineales = dims.OfType<LinearGeneralDimension>().Cast<GeneralDimension>().ToList();
        Point2d P(double x, double y) => app.TransientGeometry.CreatePoint2d(x, y);
        T Uno<T>(IList<T> l) => l[rnd.Next(l.Count)];
        switch (tipo)
        {
            case "falta_diametro":
            {
                // Lo que define un Ø: una cota de Ø, una lineal con símbolo Ø o una nota de taladros («8× Ø6,6 pasante»).
                var cands = new List<(object Obj, double Mm, string Texto)>();
                foreach (var d in dims)
                    try
                    {
                        if (d is DiameterGeneralDimension) cands.Add((d, d.ModelValue * 10, Etiqueta(d)));
                        else if (d is LinearGeneralDimension && Regex.IsMatch(Etiqueta(d), @"^\s*[nØø⌀]")) cands.Add((d, d.ModelValue * 10, Etiqueta(d)));
                    }
                    catch { }
                foreach (LeaderNote n in hoja.DrawingNotes.LeaderNotes)
                    try { if (ReDiametro.Match(n.Text) is { Success: true } m) cands.Add((n, double.Parse(m.Groups[1].Value.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture), n.Text)); }
                    catch { }
                if (cands.Count == 0) return null;
                var (obj, mm, texto) = Uno(cands);
                ((dynamic)obj).Delete();
                return new() { ["valor_mm"] = Math.Round(mm, 3), ["texto"] = texto };
            }
            case "texto_sobre_linea":
            {
                if (lineales.Count < 2) return null;
                var a = Uno(lineales);
                var otras = lineales.Where(b => !ReferenceEquals(b, a)).Select(b => (b, l: LectorHoja.Lineas(b).Where(s => s.Largo > 0.6).ToList())).Where(x => x.l.Count > 0).ToList();
                if (otras.Count == 0) return null;
                var (bdim, segs) = Uno(otras);
                var s = segs[0];   // la primera auxiliar
                a.Text.Origin = P((s.X1 + s.X2) / 2, (s.Y1 + s.Y2) / 2);
                return new() { ["cota"] = Etiqueta(a), ["sobre"] = Etiqueta(bdim) };
            }
            case "fuera_de_hoja":
            {
                if (dims.Count == 0) return null;
                var a = Uno(dims);
                var util = LectorHoja.BordeUtil(hoja);
                var o = a.Text.Origin;
                a.Text.Origin = P(util.X1 + 0.6, o.Y);
                return new() { ["cota"] = Etiqueta(a) };
            }
            case "solape":
            {
                if (dims.Count < 2) return null;
                var a = Uno(dims);
                var b = Uno(dims.Where(x => !ReferenceEquals(x, a)).ToList());
                var o = b.Text.Origin;
                a.Text.Origin = P(o.X + 0.15, o.Y + 0.05);
                return new() { ["cota"] = Etiqueta(a), ["sobre"] = Etiqueta(b) };
            }
            case "cota_repetida":
            {
                var gd = hoja.DrawingDimensions.GeneralDimensions;
                var cands = dims.Where(d => d is DiameterGeneralDimension || (d is LinearGeneralDimension && Regex.IsMatch(Etiqueta(d), @"^\s*[nØø⌀]"))).ToList();
                if (cands.Count == 0) return null;
                var d = Uno(cands);
                var o = d.Text.Origin;
                GeneralDimension? nueva = d switch
                {
                    DiameterGeneralDimension dia => (GeneralDimension)gd.AddDiameter(P(o.X + 1.5, o.Y + 1.5), dia.Intent),
                    LinearGeneralDimension lin => (GeneralDimension)gd.AddLinear(P(o.X + 1.2, o.Y + 1.2), lin.IntentOne, lin.IntentTwo, lin.DimensionType),
                    _ => null,
                };
                if (nueva == null) return null;
                return new() { ["valor_mm"] = Math.Round(d.ModelValue * 10, 3), ["cota"] = Etiqueta(d) };
            }
            case "escala_equivocada":
            {
                foreach (GeneralNote n in hoja.DrawingNotes.GeneralNotes)
                {
                    string t; try { t = n.FormattedText; } catch { continue; }
                    var m = ReEscala.Match(t);
                    if (!m.Success) continue;
                    var real = Regex.Replace(m.Value, @"\s", "");
                    var falsa = real == "1:1" ? "1:2" : "1:1";
                    n.FormattedText = t[..m.Index] + falsa + t[(m.Index + m.Length)..];
                    return new() { ["escala_indicada"] = falsa, ["escala_real"] = real };
                }
                return null;
            }
            case "campo_vacio":
            {
                var prop = ((DrawingDocument)hoja.Parent).PropertySets["Inventor Summary Information"]["Title"];
                var antes = prop.Value as string;
                if (string.IsNullOrWhiteSpace(antes)) return null;
                prop.Value = "";
                return new() { ["campo"] = "Title", ["valor"] = antes };
            }
            case "primera_fila":
            {
                // Una serie de ESTILO (E-105): cotas lineales de un mismo lado de una vista, en dos filas o más, en un lado sin
                // otra vista al lado. Las encajadas entre dos vistas las impone el hueco, no el estilo (las deja fuera el
                // aprendizaje, igual que su lado), y antes la inyección movía, en los ejes, la de debajo junto al corte A-A.
                // Se acerca 5 mm a su vista. Se prueban las vistas por orden y, en cada una, abajo, arriba, derecha, izquierda.
                var cajas = hoja.DrawingViews.Cast<DrawingView>().Select(LectorHoja.CajaVista).ToList();
                bool Vecina(int i, string lado) => cajas.Where((o, j) => j != i).Any(o =>
                {
                    var v = cajas[i];
                    var solX = Math.Min(v.X1, o.X1) - Math.Max(v.X0, o.X0) > 0; var solY = Math.Min(v.Y1, o.Y1) - Math.Max(v.Y0, o.Y0) > 0;
                    return lado switch { "abajo" => solX && o.Y1 <= v.Y0, "arriba" => solX && o.Y0 >= v.Y1, "izquierda" => solY && o.X1 <= v.X0, _ => solY && o.X0 >= v.X1 };
                });
                for (var i = 0; i < cajas.Count; i++)
                    foreach (var lado in new[] { "abajo", "arriba", "derecha", "izquierda" })
                    {
                        if (Vecina(i, lado)) continue;
                        var v = cajas[i]; var horiz = lado is "abajo" or "arriba";
                        var serie = lineales.Where(d =>
                        {
                            try
                            {
                                var l = (LineSegment2d)((LinearGeneralDimension)d).DimensionLine;
                                double x1 = l.StartPoint.X, y1 = l.StartPoint.Y, x2 = l.EndPoint.X, y2 = l.EndPoint.Y;
                                if (horiz ? Math.Abs(y1 - y2) > 1e-3 : Math.Abs(x1 - x2) > 1e-3) return false;
                                if (horiz ? Math.Max(x1, x2) <= v.X0 || Math.Min(x1, x2) >= v.X1 : Math.Max(y1, y2) <= v.Y0 || Math.Min(y1, y2) >= v.Y1) return false;
                                return lado switch { "abajo" => y1 < v.Y0, "arriba" => y1 > v.Y1, "izquierda" => x1 < v.X0, _ => x1 > v.X1 };
                            }
                            catch { return false; }
                        }).ToList();
                        // Hace falta una serie (dos filas distintas o más) para que haya «primera fila».
                        var filas = serie.Select(d => { var l = (LineSegment2d)((LinearGeneralDimension)d).DimensionLine; return Math.Round((horiz ? l.StartPoint.Y : l.StartPoint.X) / 0.05); }).Distinct().Count();
                        if (filas < 2) continue;
                        var (dx, dy) = lado switch { "abajo" => (0.0, 0.5), "arriba" => (0.0, -0.5), "izquierda" => (0.5, 0.0), _ => (-0.5, 0.0) };
                        foreach (var d in serie) { var o = d.Text.Origin; d.Text.Origin = P(o.X + dx, o.Y + dy); }
                        return new() { ["cotas"] = serie.Count, ["desplazamiento_cm"] = 0.5, ["vista"] = i + 1, ["lado"] = lado };
                    }
                return null;
            }
        }
        return null;
    }
}
