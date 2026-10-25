using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Plano de una pieza que el generador no ha modelado (V4/V9, E-051, E-052 y E-056), para las familias eje, casquillo y placa:
///  · <c>--leer-&lt;familia&gt; &lt;pieza|carpeta&gt; &lt;salida.json&gt;</c>: solo la lectura (parámetros, lo no reconocido y los avisos);
///  · <c>--plano-&lt;familia&gt; &lt;pieza|carpeta&gt; &lt;carpeta_salida&gt;</c>: lectura, plano con el pipeline de siempre (colocación,
///    QA, justificación) y pieza.json con la lectura.
/// Acepta .ipt y STEP. Las piezas de terceros se copian a la carpeta de salida y, si hace falta, se gira la COPIA para que
/// quede como espera el builder (eje en X; chavetero o engrase hacia +Y; valona en x = 0; placa con el espesor en Z, la cajera
/// hacia +Z, las filas de taladros a lo largo de X y la esquina en el origen); las piezas generadas por el
/// propio sistema se abren sin guardarlas.
/// </summary>
public static class PlanoPieza
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static readonly Regex IdSintetico = new(@"^[A-Z]{3}-S-\d{4}$");
    /// <summary>¿Es el identificador de una pieza del generador (no la de un cliente)?</summary>
    public static bool EsSintetico(string id) => IdSintetico.IsMatch(id);

    /// <summary>Lectura común a las familias.</summary>
    sealed record Lectura(object? Params, string Eje, IReadOnlyList<string> NoReconocido, IReadOnlyList<string> Avisos);

    /// <summary>Una familia: cómo se lee, cómo se coloca la copia y con qué builder se dibuja.</summary>
    sealed record Familia(string Carpeta, string Nombre, Func<PartDocument, Lectura> Leer,
        Action<PartDocument, Action<string>> Alinear, Func<PartDocument, Lectura, bool> HayQueAlinear,
        Func<Application, PartDocument, object, string, Action<string>, DrawingKit> Construir);

    static readonly Dictionary<string, Familia> Familias = new()
    {
        ["eje"] = new("ejes", "Eje escalonado",
            p => { var l = LectorEje.Leer(p); return new(l.Params, l.Eje, l.NoReconocido, l.Avisos); },
            AlinearEje,
            (p, l) => l.Params != null && (l.Eje != "X" || (LectorEje.Leer(p).HaciaChavetero is { } d && d[1] < 0.9999)),
            (app, part, prm, id, log) => EjeDrawing.Build(app, part, (EjeParams)prm, id, log)),
        ["casquillo"] = new("casquillos", "Casquillo",
            p => { var l = LectorCasquillo.Leer(p); return new(l.Params is { } c ? c with { SinAjuste = true } : null, l.Eje, l.NoReconocido, l.Avisos); },
            AlinearCasquillo,
            (p, l) => l.Params != null,   // siempre: además de girar, hay que llevar el eje sobre X y la valona a x = 0
            (app, part, prm, id, log) => CasquilloDrawing.Build(app, part, (CasquilloParams)prm, id, log)),
        ["brida"] = new("bridas", "Brida",
            p => { var l = LectorBrida.Leer(p); return new(l.Params, l.Eje, l.NoReconocido, l.Avisos); },
            AlinearBrida,
            (p, l) => l.Params != null,   // siempre: el builder de la brida trabaja con el eje en Z y la cara plana en z = 0
            (app, part, prm, id, log) => BridaDrawing.Build(app, part, (BridaParams)prm, id, log)),
        ["escuadra"] = new("escuadras", "Escuadra en L",
            p => { var l = LectorEscuadra.Leer(p); return new(l.Params, l.Eje, l.NoReconocido, l.Avisos); },
            AlinearEscuadra,
            (p, l) => l.Params != null,   // siempre: el builder de la escuadra trabaja en coordenadas absolutas
            (app, part, prm, id, log) => EscuadraDrawing.Build(app, part, (EscuadraParams)prm, id, log)),
        ["placa"] = new("placas", "Placa con taladros",
            p => { var l = LectorPlaca.Leer(p); return new(l.Params, l.Eje, l.NoReconocido, l.Avisos); },
            AlinearPlaca,
            (p, l) => l.Params != null,   // siempre: el builder de la placa trabaja en coordenadas absolutas
            (app, part, prm, id, log) => PlacaDrawing.Build(app, part, (PlacaParams)prm, id, log)),
    };

    static IEnumerable<string> Piezas(string ruta) => File.Exists(ruta)
        ? new[] { ruta }
        : Directory.GetFiles(ruta, "*.*", SearchOption.AllDirectories)
            .Where(f => !f.Contains("OldVersions") && new[] { ".ipt", ".stp", ".step" }.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .OrderBy(f => f);

    /// <summary>Volumen (mm³) de la pieza que describen los parámetros, sin chaflanes, redondeos ni elementos pequeños.</summary>
    static double Volumen(object prm) => prm switch
    {
        EjeParams e => e.Tramos.Sum(t => Math.PI * t.D * t.D / 4 * t.L),
        CasquilloParams c => Math.PI / 4 * ((c.De * c.De - c.Di * c.Di) * c.L + (c.Dv is double dv && c.Tv is double tv ? (dv * dv - c.De * c.De) * tv : 0)),
        BridaParams b => Math.PI / 4 * ((b.D * b.D - b.DAgujero * b.DAgujero) * b.E
                         + (b.DCubo is double dc && b.HCubo is double hc ? (dc * dc - b.DAgujero * b.DAgujero) * hc : 0)
                         - b.N * b.DTaladro * b.DTaladro * b.E
                         - (b.DCajeado is double dk && b.ProfCajeado is double pk ? b.N * (dk * dk - b.DTaladro * b.DTaladro) * pk : 0)),
        EscuadraParams e => e.B * (e.Lh * e.T + (e.Lv - e.T) * e.T + e.Ri * e.Ri * (1 - Math.PI / 4))
                            - Math.PI * e.DTaladro * e.DTaladro / 4 * e.T * e.Zs.Length * (e.XsHorizontal.Length + e.YsVertical.Length),
        PlacaParams p => p.L * p.W * p.T - p.Agujeros.Sum(h => Math.PI * h.D * h.D / 4) * p.T
                         - (p.DCentral is double dc ? Math.PI * dc * dc / 4 * p.T : 0)
                         - (p.CajeraL is double cl && p.CajeraW is double cw && p.CajeraProf is double cp ? cl * cw * cp : 0),
        _ => double.NaN,
    };

    /// <summary>
    /// Familia de una pieza sin decir cuál es (V7, E-057). Se prueban los lectores; una lectura solo es plausible si el
    /// volumen que describen sus parámetros se parece al de la pieza (±<see cref="TolVolumen"/>): un lector puede «leer»
    /// una pieza de otra familia tomando un taladro por eje, y ese volumen lo delata. Entre las plausibles gana la de menos
    /// elementos sin reconocer; en caso de empate, la más específica (brida, casquillo, placa, escuadra, eje). Devuelve null si ninguna lo es.
    /// </summary>
    public static (string? Familia, int NoReconocidos, IReadOnlyList<string> Motivos) Detectar(PartDocument part)
    {
        var motivos = new List<string>();
        (string F, int N)? mejor = null;
        var vPieza = part.ComponentDefinition.MassProperties.Volume * 1000;     // cm³ → mm³
        foreach (var f in new[] { "brida", "casquillo", "placa", "escuadra", "eje" })
        {
            try
            {
                var l = Familias[f].Leer(part);
                if (l.Params == null) { motivos.Add($"{f}: {l.NoReconocido.LastOrDefault() ?? "no leída"}"); continue; }
                var r = Volumen(l.Params) / vPieza;
                var plausible = Math.Abs(r - 1) <= TolVolumen;
                motivos.Add($"{f}: leída, {l.NoReconocido.Count} sin reconocer, volumen leído/real {r:0.00}{(plausible ? "" : " (no plausible)")}");
                if (plausible && (mejor == null || l.NoReconocido.Count < mejor.Value.N)) mejor = (f, l.NoReconocido.Count);
            }
            catch (Exception ex) { motivos.Add($"{f}: error {ex.Message}"); }
        }
        return (mejor?.F, mejor?.N ?? -1, motivos);
    }

    const double TolVolumen = 0.25;

    /// <summary><c>--detectar &lt;pieza|carpeta&gt; &lt;salida.json&gt;</c>: familia detectada de cada pieza.</summary>
    public static void DetectarTodas(Application app, string ruta, string salida, Action<string> log)
    {
        var res = new List<object>();
        foreach (var f in Piezas(ruta))
        {
            PartDocument? part = null;
            try
            {
                part = (PartDocument)app.Documents.Open(f, false);
                var (fam, n, motivos) = Detectar(part);
                res.Add(new { archivo = f, familia = fam, no_reconocidos = n, motivos });
            }
            catch (Exception ex) { res.Add(new { archivo = f, error = ex.Message }); }
            finally { try { part?.Close(true); } catch { } Inv.Liberar(app); }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(salida)!);
        File.WriteAllText(salida, JsonSerializer.Serialize(res, Json), new UTF8Encoding(false));
        log($"Detección: {res.Count} piezas → {salida}");
    }

    /// <summary><c>--plano-auto &lt;pieza|carpeta&gt; &lt;carpeta_salida&gt;</c>: detecta la familia y hace el plano.</summary>
    public static List<(string Dir, string? Estado)> PlanoAuto(Application app, string ruta, string outRoot, Action<string> log)
    {
        var hechos = new List<(string Dir, string? Estado)>();
        foreach (var f in Piezas(ruta))
        {
            string? fam = null;
            PartDocument? part = null;
            try
            {
                part = (PartDocument)app.Documents.Open(f, false);
                var d = Detectar(part);
                fam = d.Familia;
                log($"{Path.GetFileName(f)}: {(fam ?? "sin familia")} — {string.Join("; ", d.Motivos)}");
            }
            catch (Exception ex) { log($"  ✗ {Path.GetFileName(f)}: {ex.Message}"); }
            finally { try { part?.Close(true); } catch { } Inv.Liberar(app); }
            if (fam != null) hechos.AddRange(Plano(app, fam, f, outRoot, log));
        }
        return hechos;
    }

    public static void Leer(Application app, string familia, string ruta, string salida, Action<string> log)
    {
        var fam = Familias[familia];
        var res = new List<object>();
        foreach (var f in Piezas(ruta))
        {
            PartDocument? part = null;
            try
            {
                part = (PartDocument)app.Documents.Open(f, false);
                var l = fam.Leer(part);
                res.Add(new { archivo = f, eje = l.Eje, parametros = l.Params, no_reconocido = l.NoReconocido, avisos = l.Avisos });
            }
            catch (Exception ex) { res.Add(new { archivo = f, error = ex.Message }); log($"  ✗ {Path.GetFileName(f)}: {ex.Message}"); }
            finally { try { part?.Close(true); } catch { } Inv.Liberar(app); }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(salida)!);
        File.WriteAllText(salida, JsonSerializer.Serialize(res, Json), new UTF8Encoding(false));
        log($"Lectura: {res.Count} piezas → {salida}");
    }

    static void Girar(PartDocument part, int ejeTrabajo, double grados, Action<string> log)
    {
        if (Math.Abs(grados) < 1e-6) return;
        var cd = part.ComponentDefinition;
        var cuerpos = ((Application)part.Parent).TransientObjects.CreateObjectCollection();
        cuerpos.Add(cd.SurfaceBodies[1]);
        var def = cd.Features.MoveFeatures.CreateMoveDefinition(cuerpos);
        def.AddRotateAboutAxis(cd.WorkAxes[ejeTrabajo], true, $"{grados.ToString(System.Globalization.CultureInfo.InvariantCulture)} deg");
        cd.Features.MoveFeatures.Add(def);
        part.Update();
        log($"    giro de {grados:0.#}° alrededor de {"XYZ"[ejeTrabajo - 1]}");
    }

    static void EjeAX(PartDocument part, string eje, Action<string> log)
    {
        if (eje == "Z") Girar(part, 2, 90, log);          // Z → X
        else if (eje == "Y") Girar(part, 3, -90, log);    // Y → X
    }

    /// <summary>Giro alrededor de X que lleva la dirección d (perpendicular a X) a +Y.</summary>
    static double AnguloHaciaY(double[] d) => Math.Round(-Math.Atan2(d[2], d[1]) * 180 / Math.PI, 6);

    static void AlinearEje(PartDocument part, Action<string> log)
    {
        EjeAX(part, LectorEje.Leer(part).Eje, log);
        if (LectorEje.Leer(part).HaciaChavetero is { } d) Girar(part, 1, AnguloHaciaY(d), log);
    }

    static void AlinearCasquillo(PartDocument part, Action<string> log)
    {
        EjeAX(part, LectorCasquillo.Leer(part).Eje, log);
        if (LectorCasquillo.Leer(part).ValonaAlFinal) Girar(part, 2, 180, log);     // la valona, en x = 0
        if (LectorCasquillo.Leer(part).HaciaEngrase is { } d) Girar(part, 1, AnguloHaciaY(d), log);
        // El builder del casquillo usa coordenadas absolutas: eje sobre X y extremo inicial en x = 0.
        var l = LectorCasquillo.Leer(part);
        if (l.Origen is { } o) Trasladar(part, -l.T0, -o[1], -o[2], log);
    }

    static void AlinearBrida(PartDocument part, Action<string> log)
    {
        var l = LectorBrida.Leer(part);
        if (l.Eje == "X") Girar(part, 2, 90, log);          // eje X → Z
        else if (l.Eje == "Y") Girar(part, 1, 90, log);     // eje Y → Z
        l = LectorBrida.Leer(part);
        if (l.Voltear) { Girar(part, 1, 180, log); l = LectorBrida.Leer(part); }
        if (l.Origen is { } o) { Trasladar(part, -o[0], -o[1], -l.Z0, log); l = LectorBrida.Leer(part); }
        if (Math.Abs(l.GiroGrados) > 1e-4)
        {
            Girar(part, 3, l.GiroGrados, log);
            if (Math.Abs(LectorBrida.Leer(part).GiroGrados) > 0.01) log("    · aviso: tras el giro ningún taladro queda a 90°");
        }
    }

    static void AlinearEscuadra(PartDocument part, Action<string> log)
    {
        var l = LectorEscuadra.Leer(part);
        if (l.Eje == "X") Girar(part, 2, 90, log);          // extrusión X → Z
        else if (l.Eje == "Y") Girar(part, 1, 90, log);     // extrusión Y → Z
        l = LectorEscuadra.Leer(part);
        // Esquina exterior al mínimo de X e Y (giros de 180° alrededor de un eje: no cambian la extrusión).
        if (l.EsquinaEnMaxA && l.EsquinaEnMaxB) Girar(part, 3, 180, log);
        else if (l.EsquinaEnMaxA) Girar(part, 2, 180, log);
        else if (l.EsquinaEnMaxB) Girar(part, 1, 180, log);
        l = LectorEscuadra.Leer(part);
        if (l.Minimo is { } m) Trasladar(part, -m[0], -m[1], -m[2], log);
    }

    static void AlinearPlaca(PartDocument part, Action<string> log)
    {
        var l = LectorPlaca.Leer(part);
        if (l.Eje == "X") Girar(part, 2, 90, log);          // espesor X → Z
        else if (l.Eje == "Y") Girar(part, 1, 90, log);     // espesor Y → Z
        l = LectorPlaca.Leer(part);
        if (l.CajeraHaciaMenos) { Girar(part, 1, 180, log); l = LectorPlaca.Leer(part); }
        if (l.FilasEn == "Y") { Girar(part, 3, 90, log); l = LectorPlaca.Leer(part); }
        if (l.Minimo is { } m) Trasladar(part, -m[0], -m[1], -m[2], log);
    }

    static void Trasladar(PartDocument part, double dx, double dy, double dz, Action<string> log)
    {
        if (Math.Abs(dx) + Math.Abs(dy) + Math.Abs(dz) < 1e-6) return;
        var cd = part.ComponentDefinition;
        var cuerpos = ((Application)part.Parent).TransientObjects.CreateObjectCollection();
        cuerpos.Add(cd.SurfaceBodies[1]);
        var def = cd.Features.MoveFeatures.CreateMoveDefinition(cuerpos);
        string Mm(double cm) => $"{(cm * 10).ToString(System.Globalization.CultureInfo.InvariantCulture)} mm";
        def.AddFreeDrag(Mm(dx), Mm(dy), Mm(dz));
        cd.Features.MoveFeatures.Add(def);
        part.Update();
        log($"    traslación ({dx * 10:0.##}, {dy * 10:0.##}, {dz * 10:0.##}) mm");
    }

    /// <returns>Carpeta de salida y estado de cada pieza.</returns>
    public static List<(string Dir, string? Estado)> Plano(Application app, string familia, string ruta, string outRoot, Action<string> log)
    {
        var fam = Familias[familia];
        int ok = 0, mal = 0;
        var hechos = new List<(string Dir, string? Estado)>();
        foreach (var f in Piezas(ruta))
        {
            var nombre = Path.GetFileNameWithoutExtension(f);
            var sintetico = IdSintetico.IsMatch(nombre);   // pieza del generador (dataset o copia de un lote): no se guarda
            var id = sintetico ? nombre : "EXT-" + Regex.Replace(nombre, @"[^A-Za-z0-9]+", "-").Trim('-');
            var dir = Path.Combine(outRoot, fam.Carpeta, id);
            Directory.CreateDirectory(dir);
            var t0 = DateTime.Now;
            log($"{id} ← {f}");
            var info = new Dictionary<string, object?>
            {
                ["id"] = id, ["familia"] = fam.Nombre, ["generador"] = Batch.Version, ["fecha"] = DateTime.Now.ToString("s"),
                ["sintetico"] = sintetico, ["verificado_por_humano"] = false, ["perfil"] = Opciones.Perfil.Nombre, ["origen"] = f,
            };
            Opciones.Registrar(info);   // norma, ediciones y tolerancia general (E-118)
            PartDocument? part = null; DrawingKit? kit = null; var copia = false;
            try
            {
                part = (PartDocument)app.Documents.Open(f, false);
                var l = fam.Leer(part);
                var ejeOriginal = l.Eje;
                if (!sintetico)
                {
                    // Pieza de terceros: se trabaja sobre una copia (nunca se toca el archivo original). SaveAs no sobrescribe
                    // la copia de una ejecución anterior: se cierra si quedó cargada y se borra (es un archivo nuestro).
                    var rutaCopia = Path.Combine(dir, id + ".ipt");
                    foreach (Document d0 in app.Documents)
                        if (string.Equals(d0.FullFileName, rutaCopia, StringComparison.OrdinalIgnoreCase)) { d0.Close(true); break; }
                    if (File.Exists(rutaCopia)) File.Delete(rutaCopia);
                    part.SaveAs(rutaCopia, false);
                    copia = true;
                    if (fam.HayQueAlinear(part, l))
                    {
                        fam.Alinear(part, log);
                        l = fam.Leer(part);
                    }
                }
                var avisos = l.Avisos.ToList();
                if (Path.GetExtension(f).ToLowerInvariant() is ".stp" or ".step")
                    avisos.Add("un STEP no trae las roscas cosméticas: comprobar si algún tramo o agujero es roscado (el plano lo acota como Ø)");
                info["lectura"] = new { eje_original = ejeOriginal, eje = l.Eje, no_reconocido = l.NoReconocido, avisos };
                info["parametros"] = l.Params;
                if (l.Params == null) { info["estado"] = "no_leida"; mal++; log($"  · no leída: {string.Join("; ", l.NoReconocido)}"); continue; }
                foreach (var x in l.NoReconocido) log($"    · no reconocido: {x}");
                kit = fam.Construir(app, part, l.Params, id, log);
                // Número del plano en el cajetín: el número de pieza del modelo, como haría el delineante, si cabe; si no,
                // el identificador (E-117).
                string? numero = null;
                if (!sintetico)
                    try
                    {
                        var pn = Convert.ToString(part.PropertySets["Design Tracking Properties"]["Part Number"].Value)?.Trim();
                        if (!string.IsNullOrEmpty(pn) && pn.Length <= DrawingKit.MaxNumeroCajetin) numero = pn;
                    }
                    catch { }
                if (numero != null) info["numero"] = numero;
                Batch.Finalizar(kit, dir, id, fam.Nombre, info, log, numero);
                // Lo que no se ha reconocido no está acotado: el plano queda incompleto y el informe lo dice.
                if (l.NoReconocido.Count > 0) info["estado"] = "incompleto";
                if (copia) part.Save();
                info["segundos"] = Math.Round((DateTime.Now - t0).TotalSeconds, 1);
                ok++;
                log($"  → {info["estado"]} · {info.GetValueOrDefault("n_cotas_autovalidadas")}/{info.GetValueOrDefault("n_cotas")} cotas autovalidadas");
            }
            catch (Exception ex)
            {
                info["estado"] = "error"; info["error"] = ex.Message; mal++;
                var donde = ex.StackTrace?.Split('\n').FirstOrDefault(x => x.Contains("SyntheticGen"))?.Trim();
                log($"  ✗ {ex.GetType().Name}: {ex.Message} @ {donde}");
            }
            finally
            {
                File.WriteAllText(Path.Combine(dir, "pieza.json"), JsonSerializer.Serialize(info, Json), new UTF8Encoding(false));
                hechos.Add((dir, info.GetValueOrDefault("estado")?.ToString()));
                try { kit?.Doc.Close(true); } catch { }
                try { part?.Close(true); } catch { }
                Inv.Liberar(app);
            }
        }
        log($"Planos de piezas leídas: {ok} hechos, {mal} sin hacer");
        return hechos;
    }
}
