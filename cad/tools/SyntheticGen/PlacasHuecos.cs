using System.Text;
using System.Text.Json;
using Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Chapas propias con ventanas, colisos y entallas (E-121), para probar su lectura y su plano sin datos de terceros.
/// <c>--placas-huecos &lt;carpeta&gt; &lt;n&gt; [semilla]</c>: genera n chapas (CHA-S-0001…) con taladros, ventanas con y
/// sin radio, colisos y entallas en los cantos, sin solaparse; guarda sus parámetros verdaderos, hace sus planos como el
/// producto (lectura y plano, <see cref="PlanoPieza.PlanoAuto"/>) y compara lo leído con la verdad en huecos.json.
/// </summary>
public static class PlacasHuecos
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Chapa aleatoria: placa general con 0–4 taladros, 1–3 ventanas o colisos, 0–2 entallas y, la mitad de las
    /// veces, una o dos esquinas recortadas (un tercio de ellas, escalonadas: E-122).</summary>
    public static PlacaParams Sample(Random rnd)
    {
        var L = 10.0 * rnd.Next(15, 41); var W = 10.0 * rnd.Next(10, 26); var T = new[] { 2.0, 3, 4, 5, 6 }[rnd.Next(5)];
        double? re = rnd.NextDouble() < 0.3 ? 5 : null;
        var ocupado = new List<(double X0, double X1, double Y0, double Y1)>();
        bool Libre(double x0, double x1, double y0, double y1, double margen) =>
            !ocupado.Any(o => x0 - margen < o.X1 && x1 + margen > o.X0 && y0 - margen < o.Y1 && y1 + margen > o.Y0);
        var ventanas = new List<VentanaPlaca>();
        for (var n = 1 + rnd.Next(3); ventanas.Count < n;)
        {
            var ok = false;
            for (var intento = 0; intento < 80 && !ok; intento++)
            {
                VentanaPlaca v;
                if (rnd.NextDouble() < 0.6)
                {
                    var w = 5.0 * rnd.Next(4, 17); var h = 5.0 * rnd.Next(3, 13);
                    var r = new[] { 0.0, 2, 3, 5 }[rnd.Next(4)]; if (r > Math.Min(w, h) / 2 - 1) r = 0;
                    v = new VentanaPlaca("ventana", 0, 0, w, h, r);
                }
                else
                {
                    var h = new[] { 8.0, 10, 12 }[rnd.Next(3)]; var w = 5.0 * rnd.Next(5, 13);
                    v = rnd.NextDouble() < 0.5 ? new VentanaPlaca("coliso", 0, 0, w, h, h / 2) : new VentanaPlaca("coliso", 0, 0, h, w, h / 2);
                }
                var x = 5.0 * rnd.Next(1, (int)(L / 5)); var y = 5.0 * rnd.Next(1, (int)(W / 5));
                double x0 = x - v.W / 2, x1 = x + v.W / 2, y0 = y - v.H / 2, y1 = y + v.H / 2;
                if (x0 < 10 || x1 > L - 10 || y0 < 10 || y1 > W - 10 || !Libre(x0, x1, y0, y1, 6)) continue;
                ventanas.Add(v with { X = x, Y = y }); ocupado.Add((x0, x1, y0, y1)); ok = true;
            }
            if (!ok) break;
        }
        var entallas = new List<EntallaPlaca>();
        for (var n = rnd.Next(3); entallas.Count < n;)
        {
            var ok = false;
            for (var intento = 0; intento < 80 && !ok; intento++)
            {
                var canto = new[] { "inferior", "superior", "izquierdo", "derecho" }[rnd.Next(4)];
                var a = 5.0 * rnd.Next(2, 9); var f = 5.0 * rnd.Next(1, 6); var r = rnd.NextDouble() < 0.5 ? 2.0 : 0;
                var largoCanto = canto is "inferior" or "superior" ? L : W;
                var c = 5.0 * rnd.Next(1, (int)(largoCanto / 5));
                if (c - a / 2 < 15 || c + a / 2 > largoCanto - 15) continue;
                var (x0, x1, y0, y1, x, y) = canto switch
                {
                    "inferior" => (c - a / 2, c + a / 2, 0.0, f, c, 0.0),
                    "superior" => (c - a / 2, c + a / 2, W - f, W, c, W),
                    "izquierdo" => (0.0, f, c - a / 2, c + a / 2, 0.0, c),
                    _ => (L - f, L, c - a / 2, c + a / 2, L, c),
                };
                if (!Libre(x0, x1, y0, y1, 6)) continue;
                entallas.Add(new EntallaPlaca(canto, x, y, a, f, r)); ocupado.Add((x0, x1, y0, y1)); ok = true;
            }
            if (!ok) break;
        }
        // Esquinas recortadas: una o dos, con o sin radio en el rincón; la placa no lleva entonces esquinas redondeadas.
        if (rnd.NextDouble() < 0.5)
            foreach (var esquina in new[] { "esquina inferior izquierda", "esquina inferior derecha", "esquina superior izquierda", "esquina superior derecha" }.OrderBy(_ => rnd.Next()).Take(1 + rnd.Next(2)).ToList())
            {
                var a = 5.0 * rnd.Next(2, 7); var f = 5.0 * rnd.Next(2, 7); var r = rnd.NextDouble() < 0.5 ? 3.0 : 0;
                // Un tercio de las veces, escalonada (E-122): otra esquina más ancha y más baja en la misma esquina, sin radios.
                double? a2 = null, f2 = null;
                if (rnd.NextDouble() < 1.0 / 3) { a2 = a + 5.0 * rnd.Next(1, 4); f2 = new[] { 3.0, 5.0 }[rnd.Next(2)]; r = 0; }
                bool izq = esquina.EndsWith("izquierda"), inf = esquina.Contains("inferior");
                var ancho = a2 ?? a;
                double x0 = izq ? 0 : L - ancho, x1 = izq ? ancho : L, y0 = inf ? 0 : W - f, y1 = inf ? f : W;
                if (!Libre(x0, x1, y0, y1, 6)) continue;
                entallas.Add(new EntallaPlaca(esquina, izq ? 0 : L, inf ? 0 : W, a, f, r));
                if (a2 is double aa) entallas.Add(new EntallaPlaca(esquina, izq ? 0 : L, inf ? 0 : W, aa, f2!.Value, 0));
                ocupado.Add((x0, x1, y0, y1)); re = null;
            }
        var taladros = new List<TaladroXY>();
        for (var n = rnd.Next(5); taladros.Count < n;)
        {
            var ok = false;
            for (var intento = 0; intento < 80 && !ok; intento++)
            {
                var d = new[] { 6.6, 9.0, 11.0 }[rnd.Next(3)];
                var x = 5.0 * rnd.Next(2, (int)(L / 5) - 1); var y = 5.0 * rnd.Next(2, (int)(W / 5) - 1);
                if (!Libre(x - d / 2, x + d / 2, y - d / 2, y + d / 2, 5)) continue;
                taladros.Add(new TaladroXY(x, y, d)); ocupado.Add((x - d / 2, x + d / 2, y - d / 2, y + d / 2)); ok = true;
            }
            if (!ok) break;
        }
        return new PlacaParams(L, W, T, 0, 0, 0, 0, 0, null, null, null, null, re, Taladros: taladros.OrderBy(h => h.X).ThenBy(h => h.Y).ToList(),
            Ventanas: ventanas, Entallas: entallas.Count > 0 ? entallas : null);
    }

    public static void Run(Application app, string carpeta, int n, int semilla, Action<string> log)
    {
        var modelo = Path.Combine(carpeta, "modelo"); Directory.CreateDirectory(modelo);
        var rnd = new Random(semilla);
        var verdad = new Dictionary<string, PlacaParams>();
        for (var i = 1; i <= n; i++)
        {
            var id = $"CHA-S-{i:0000}";
            var p = Sample(rnd);
            var ruta = Path.Combine(modelo, id + ".ipt");
            // Los parámetros se guardan antes de construir: si la construcción falla, se puede repetir con --placa-json.
            File.WriteAllText(Path.Combine(carpeta, id + ".json"), JsonSerializer.Serialize(p, Json), new UTF8Encoding(false));
            try { Placa.BuildPart(app, p, ruta, log).Close(true); }
            catch (Exception ex) { log($"  ✗ {id}: no se pudo construir ({ex.Message})"); continue; }
            verdad[id] = p;
            log($"  {id}: {p.L}×{p.W}×{p.T}, {p.Agujeros.Count} taladros, {p.Ventanas?.Count ?? 0} ventanas o colisos, {p.Entallas?.Count ?? 0} entallas");
        }
        File.WriteAllText(Path.Combine(carpeta, "verdad.json"), JsonSerializer.Serialize(verdad, Json), new UTF8Encoding(false));

        log("Lectura y planos, como el producto:");
        var planos = PlanoPieza.PlanoAuto(app, modelo, Path.Combine(carpeta, "planos"), log);

        // Comparación de los huecos leídos con los verdaderos.
        int vTot = 0, vOk = 0, eTot = 0, eOk = 0, qTot = 0, qOk = 0, completas = 0, conPlano = 0;
        var filas = new List<object>();
        foreach (var (id, p) in verdad)
        {
            var pj = Directory.GetFiles(Path.Combine(carpeta, "planos"), "pieza.json", SearchOption.AllDirectories).FirstOrDefault(f => Path.GetFileName(Path.GetDirectoryName(f)) == id);
            PlacaParams? leido = null; string? estado = null; double? control = null; string[] noReconocido = Array.Empty<string>();
            if (pj != null)
            {
                using var d = JsonDocument.Parse(File.ReadAllText(pj));
                estado = d.RootElement.TryGetProperty("estado", out var e) ? e.GetString() : null;
                if (d.RootElement.TryGetProperty("parametros", out var par) && par.ValueKind == JsonValueKind.Object) leido = par.Deserialize<PlacaParams>();
                if (d.RootElement.TryGetProperty("control", out var c) && c.ValueKind == JsonValueKind.Object && c.TryGetProperty("Puntuacion", out var pu)) control = pu.GetDouble();
                if (d.RootElement.TryGetProperty("lectura", out var lec) && lec.TryGetProperty("no_reconocido", out var nr))
                    noReconocido = nr.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
            }
            static bool Igual(double a, double b) => Math.Abs(a - b) < 0.05;
            var vs = p.Ventanas ?? Array.Empty<VentanaPlaca>(); var es = p.Entallas ?? Array.Empty<EntallaPlaca>();
            var vLeidas = vs.Count(v => (leido?.Ventanas ?? Array.Empty<VentanaPlaca>()).Any(l => l.Tipo == v.Tipo && Igual(l.X, v.X) && Igual(l.Y, v.Y) && Igual(l.W, v.W) && Igual(l.H, v.H) && Igual(l.R, v.R)));
            var eLeidas = es.Count(v => (leido?.Entallas ?? Array.Empty<EntallaPlaca>()).Any(l => l.Canto == v.Canto && Igual(l.X, v.X) && Igual(l.Y, v.Y) && Igual(l.Ancho, v.Ancho) && Igual(l.Fondo, v.Fondo) && Igual(l.R, v.R)));
            bool Leida(EntallaPlaca v) => (leido?.Entallas ?? Array.Empty<EntallaPlaca>()).Any(l => l.Canto == v.Canto && Igual(l.X, v.X) && Igual(l.Y, v.Y) && Igual(l.Ancho, v.Ancho) && Igual(l.Fondo, v.Fondo) && Igual(l.R, v.R));
            var esquinas = es.Where(IntencionesPlaca.EsEsquina).ToList(); var qLeidas = esquinas.Count(Leida);
            vTot += vs.Count; vOk += vLeidas; eTot += es.Count; eOk += eLeidas; qTot += esquinas.Count; qOk += qLeidas;
            var completa = vLeidas == vs.Count && eLeidas == es.Count && noReconocido.Length == 0;
            if (completa) completas++;
            if (estado == "ok") conPlano++;
            filas.Add(new { id, ventanas = $"{vLeidas}/{vs.Count}", entallas = $"{eLeidas}/{es.Count}", esquinas = $"{qLeidas}/{esquinas.Count}", no_reconocido = noReconocido, estado, control });
            log($"  {id}: ventanas {vLeidas}/{vs.Count}, entallas {eLeidas}/{es.Count}, {(noReconocido.Length > 0 ? $"{noReconocido.Length} sin reconocer, " : "")}plano {estado ?? "—"} (control {control?.ToString("0") ?? "—"})");
        }
        log($"Huecos leídos: ventanas y colisos {vOk}/{vTot}, entallas y esquinas {eOk}/{eTot} (esquinas {qOk}/{qTot}); chapas leídas por completo {completas}/{n}; planos hechos {conPlano}/{n}");
        File.WriteAllText(Path.Combine(carpeta, "huecos.json"), JsonSerializer.Serialize(new { semilla, n, ventanas = $"{vOk}/{vTot}", entallas = $"{eOk}/{eTot}", esquinas = $"{qOk}/{qTot}", completas, planos = conPlano, filas }, Json), new UTF8Encoding(false));
    }
}
