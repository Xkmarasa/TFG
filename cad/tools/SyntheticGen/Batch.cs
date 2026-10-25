using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>Una familia de piezas: muestrea parámetros, modela la pieza y genera su plano.</summary>
public interface IFamilia
{
    string Codigo { get; }        // EJE / BRI / PLA
    string Carpeta { get; }       // ejes / bridas / placas
    string Nombre { get; }
    object Sample(Random rnd);
    (PartDocument part, DrawingKit kit) Build(Application app, object p, string iptPath, string id, Action<string> log);
}

/// <summary>
/// Lote reanudable: cada pieza en su carpeta con .ipt/.idw/.pdf + pieza.json. Una pieza con estado "ok" no se
/// rehace; una fallida se reintenta. Cada pieza se guarda al terminar, así que un corte (batería, cuelgue) solo
/// pierde la pieza en curso.
/// </summary>
public static class Batch
{
    public static string Version => Opciones.V09 ? "SyntheticGen 0.9 (2026-09-29)" : "SyntheticGen 1.1 (2026-10-08)";
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static void Run(IFamilia fam, int desde, int hasta, string outRoot, Action<string> log, bool rehacer = false)
    {
        var app = Inv.Connect(log);
        var famDir = Path.Combine(outRoot, fam.Carpeta);
        Directory.CreateDirectory(famDir);
        int ok = 0, fail = 0, skip = 0;
        for (var i = desde; i <= hasta; i++)
        {
            var id = $"{fam.Codigo}-S-{i:0000}";
            var dir = Path.Combine(famDir, id);
            var meta = Path.Combine(dir, "pieza.json");
            if (!rehacer && File.Exists(meta) && File.ReadAllText(meta).Contains("\"estado\": \"ok\"")) { skip++; continue; }
            Directory.CreateDirectory(dir);

            var seed = SeedFor(fam.Codigo, i);
            var p = fam.Sample(new Random(seed));
            var t0 = DateTime.Now;
            log($"{id} (semilla {seed})");
            PartDocument? part = null; DrawingKit? kit = null;
            var info = new Dictionary<string, object?>
            {
                ["id"] = id, ["familia"] = fam.Nombre, ["semilla"] = seed, ["generador"] = Version,
                ["fecha"] = DateTime.Now.ToString("s"), ["sintetico"] = true,
                ["verificado_por_humano"] = false, ["perfil"] = Opciones.Perfil.Nombre, ["parametros"] = p,
            };
            Opciones.Registrar(info);   // norma, ediciones y tolerancia general (E-118)
            for (var intento = 1; intento <= 2; intento++)
            {
                try
                {
                    (part, kit) = fam.Build(app, p, Path.Combine(dir, $"{id}.ipt"), id, log);
                    Finalizar(kit, dir, id, fam.Nombre, info, log);
                    info["segundos"] = Math.Round((DateTime.Now - t0).TotalSeconds, 1);
                    ok++;
                    break;
                }
                catch (Exception ex)
                {
                    var donde = ex.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains("SyntheticGen"))?.Trim();
                    log($"  ✗ intento {intento}: {ex.GetType().Name}: {ex.Message} @ {donde}");
                    info["estado"] = "error"; info["error"] = ex.Message;
                    try { kit?.Doc.Close(true); } catch { }
                    try { part?.Close(true); } catch { }
                    // Si el fallo fue al hacer el plano, la pieza quedó abierta (guardada) sin referencia: se cierra por ruta.
                    try
                    {
                        var ipt = Path.Combine(dir, $"{id}.ipt");
                        foreach (Document d in app.Documents)
                            if (string.Equals(d.FullFileName, ipt, StringComparison.OrdinalIgnoreCase)) { d.Close(true); break; }
                    }
                    catch { }
                    kit = null; part = null;
                    if (intento == 1) { try { app = Inv.Connect(log); } catch { } }
                    else fail++;
                }
            }
            if ((string?)info["estado"] == "ok_con_avisos") info["estado"] = "ok"; // avisos quedan en cada cota (Ok=false)
            File.WriteAllText(meta, JsonSerializer.Serialize(info, Json), new UTF8Encoding(false));
            try { kit?.Doc.Close(true); } catch { }
            try { part?.Close(true); } catch { }
            log($"  → {info["estado"]} · {info.GetValueOrDefault("n_cotas_autovalidadas")}/{info.GetValueOrDefault("n_cotas")} cotas autovalidadas · {info.GetValueOrDefault("segundos")} s");
            Inv.Liberar(app);
            if (i % 10 == 0) GC.Collect();
        }
        log($"Lote {fam.Nombre}: {ok} ok, {fail} fallidas, {skip} ya hechas");
    }

    /// <summary>Lo que sigue a crear las cotas, común a los lotes y a los planos de piezas leídas (E-051): colocación global,
    /// QA, cierre de las intenciones, guardado del plano y del PDF, y los campos de pieza.json salvo estado y tiempo.</summary>
    /// <param name="numero">número del plano en el cajetín, si no es el identificador (piezas leídas, E-117).</param>
    public static void Finalizar(DrawingKit kit, string dir, string id, string nombreFamilia, Dictionary<string, object?> info, Action<string> log, string? numero = null)
    {
        // Colocación global (Colocador, reparación y resolución de cruces del Medidor; en investigación, también el optimizador
        // reutilizado si no se pide --sin-optimizador) y control de calidad antes de guardar.
        if (!Opciones.V09) kit.Colocacion = Pipeline.Optimizar(kit, log);
        // Isométrica del perfil (E-077): al final, en un hueco libre, sin mover nada de lo colocado.
        if (Opciones.Perfil.Isometrica is { } iso)
            try { kit.Isometrica = VistaIsometrica.Anadir(kit, iso, log); } catch (Exception ex) { log($"    ✗ isométrica: {ex.Message}"); }
        // QA reutilizado de 3DDescomposer: instrumento de medida del TFG; el producto no lo usa (E-069).
#if !PRODUCTO
        if (!Opciones.Producto)
            try { kit.Calidad = Investigacion.Validar(kit, id, log); } catch (Exception ex) { log($"    ✗ QA: {ex.Message}"); }
#endif
        Pipeline.CerrarIntenciones(kit);
        try { kit.Control = Control.Analizar(kit, id, log); } catch (Exception ex) { log($"    ✗ control: {ex.Message}"); }
        kit.SaveAndPdf(Path.Combine(dir, $"{id}.idw"), Path.Combine(dir, $"{id}.pdf"), numero ?? id, nombreFamilia);
        Anotaciones.Completar(kit);
        info["hoja"] = new { formato = "A3", ancho_cm = kit.Sheet.Width, alto_cm = kit.Sheet.Height };
        info["vistas"] = Anotaciones.Vistas(kit);
        var cotas = kit.Records;
        info["cotas"] = cotas;
        info["n_cotas"] = cotas.Count;
        if (kit.Intenciones != null)
        {
            info["plan_vistas"] = kit.PlanVistas;
            info["intenciones"] = kit.Intenciones.Select(it => new
            {
                it.Id, Tipo = it.Tipo.ToString(), TipoFinal = it.TipoFinal.ToString(), it.Feature, it.ValorMm, it.Prioridad, it.Regla, it.Norma,
                it.FuenteRegla, Orientacion = it.Orientacion.ToString(), Anclas = it.Anclas.Select(a => a.ToString()), it.Grupo, it.Referencia,
                it.VistasPermitidas, it.Vista, Lado = it.Lado?.ToString(), it.Fila, it.DistanciaCm, Estado = it.Estado.ToString(), it.Motivo, it.Historial,
                // DrawingIntent formal (docs/DRAWING_INTENT.md): QUÉ · DÓNDE · CÓMO y nivel de cada decisión.
                it.Representacion, Importancia = it.Importancia.ToString(), it.PrioridadColocacion, it.CosteMovimiento,
                it.VistasCandidatas, it.EstrategiaColocacion,
                NivelesDecision = it.NivelesDecision.ToDictionary(kv => kv.Key, kv => kv.Value.ToString()),
            });
        }
        if (kit.Colocacion != null) info["colocacion_global"] = kit.Colocacion;
        if (kit.Calidad != null) info["qa_3ddescomposer"] = kit.Calidad;
        if (kit.Control != null) info["control"] = kit.Control;
        if (kit.Isometrica != null) info["isometrica"] = kit.Isometrica;
        info["n_cotas_autovalidadas"] = cotas.Count(c => c.Ok);
        info["estado"] = cotas.All(c => c.Ok) ? "ok" : "ok_con_avisos";
    }

    /// <summary>Semilla reproducible por familia e índice (misma pieza siempre para el mismo id).</summary>
    /// System.Random con semillas CONSECUTIVAS produce secuencias muy correlacionadas (detectado: 0 cajeras en 50
    /// placas), así que el índice se mezcla con SplitMix64 antes de usarlo como semilla.
    public static int SeedFor(string codigo, int i)
    {
        var z = (ulong)(codigo switch { "EJE" => 100000, "BRI" => 200000, "PLA" => 300000, "ESC" => 400000, "CAS" => 500000, _ => 900000 } + i) + 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        z ^= z >> 31;
        return (int)(z & 0x7FFFFFFF);
    }
}

public sealed class FamiliaEje : IFamilia
{
    public string Codigo => "EJE"; public string Carpeta => "ejes"; public string Nombre => "Eje escalonado";
    public object Sample(Random rnd) => Eje.Sample(rnd);
    public (PartDocument, DrawingKit) Build(Application app, object p, string ipt, string id, Action<string> log)
    {
        var ep = (EjeParams)p;
        var part = Eje.BuildPart(app, ep, ipt, log);
        return (part, EjeDrawing.Build(app, part, ep, id, log));
    }
}
