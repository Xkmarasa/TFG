using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen.AddIn;

/// <summary>
/// Complemento mínimo de Inventor (V7, E-057). Añade a la cinta de piezas un botón «Generar plano» que:
///  1. guarda una copia de la pieza activa (la original no se toca);
///  2. detecta su familia con los lectores (<see cref="PlanoPieza.Detectar"/>) y hace el plano con el pipeline de siempre;
///  3. si hay Python configurado, genera el informe de justificación;
///  4. abre el plano y el informe.
/// Añade también a la cinta de los dibujos «Revisar plano» (V8, E-073), que revisa el dibujo activo, y (E-079) «Revisar
/// carpeta», que revisa todos los planos de una carpeta y abre el índice, y «Aprender estilo», que aprende el perfil de
/// estilo de una carpeta de planos de la empresa (V6) y, si se acepta, lo deja configurado para generar y revisar.
/// La configuración (carpeta de salida, repositorio, Python y perfil) está en SyntheticGen.AddIn.json, junto a la DLL. Es
/// una herramienta de demostración: trabaja en el hilo de Inventor y bloquea la interfaz mientras genera.
/// </summary>
[Guid("85648047-DD2A-4ADB-9740-7F9E90D1C9E8"), ComVisible(true)]
public class Complemento : ApplicationAddInServer
{
    const string IdCliente = "{85648047-DD2A-4ADB-9740-7F9E90D1C9E8}";
    Inventor.Application? app;
    ButtonDefinition? boton, botonRevisar, botonCarpeta, botonEstilo, botonConjunto;

    /// <summary>Configuración. <c>Carpeta</c>: carpeta de planos para «Revisar carpeta» y «Aprender estilo» cuando se
    /// ejecutan sin diálogos (pruebas automáticas); con diálogos, es la carpeta que se propone.</summary>
    sealed record Config(string Salida, string? Repositorio, string? Python, string? Perfil, string? Carpeta = null);

    public void Activate(ApplicationAddInSite site, bool primeraVez)
    {
        app = site.Application;
        boton = app.CommandManager.ControlDefinitions.AddButtonDefinition(
            "Generar plano", "TFG.GenerarPlano", CommandTypesEnum.kQueryOnlyCmdType, IdCliente,
            "Plano acotado de la pieza activa, con su informe de justificación", "Generar plano");
        boton.OnExecute += Ejecutar;
        try
        {
            var cinta = app.UserInterfaceManager.Ribbons["Part"];
            RibbonPanel? panel = null;
            var pestaña = cinta.RibbonTabs["id_TabTools"];
            foreach (RibbonPanel p in pestaña.RibbonPanels) if (p.InternalName == "TFG.Panel") panel = p;
            panel ??= pestaña.RibbonPanels.Add("Planos TFG", "TFG.Panel", IdCliente);
            panel.CommandControls.AddButton(boton, true);
        }
        catch (Exception ex) { Debug.WriteLine($"Planos TFG: no se pudo añadir el botón a la cinta: {ex.Message}"); }
        // V8 (E-073): «Revisar plano» en la cinta de los dibujos.
        botonRevisar = app.CommandManager.ControlDefinitions.AddButtonDefinition(
            "Revisar plano", "TFG.RevisarPlano", CommandTypesEnum.kQueryOnlyCmdType, IdCliente,
            "Revisión del dibujo activo: legibilidad, cotas que faltan y desviaciones del estilo de la empresa", "Revisar plano");
        botonRevisar.OnExecute += Revisar;
        try
        {
            var pestañaDibujo = app.UserInterfaceManager.Ribbons["Drawing"].RibbonTabs["id_TabTools"];
            RibbonPanel? panelDibujo = null;
            foreach (RibbonPanel p in pestañaDibujo.RibbonPanels) if (p.InternalName == "TFG.PanelDibujo") panelDibujo = p;
            panelDibujo ??= pestañaDibujo.RibbonPanels.Add("Planos TFG", "TFG.PanelDibujo", IdCliente);
            panelDibujo.CommandControls.AddButton(botonRevisar, true);
            // E-079: revisión de una carpeta y aprendizaje del estilo de la empresa.
            botonCarpeta = app.CommandManager.ControlDefinitions.AddButtonDefinition(
                "Revisar carpeta", "TFG.RevisarCarpeta", CommandTypesEnum.kQueryOnlyCmdType, IdCliente,
                "Revisa todos los planos (.idw) de una carpeta y abre el índice de la revisión", "Revisar carpeta");
            botonCarpeta.OnExecute += RevisarCarpeta;
            botonEstilo = app.CommandManager.ControlDefinitions.AddButtonDefinition(
                "Aprender estilo", "TFG.AprenderEstilo", CommandTypesEnum.kQueryOnlyCmdType, IdCliente,
                "Aprende el perfil de estilo de una carpeta de planos de la empresa (5–20 planos)", "Aprender estilo");
            botonEstilo.OnExecute += AprenderEstilo;
            panelDibujo.CommandControls.AddButton(botonCarpeta, true);
            panelDibujo.CommandControls.AddButton(botonEstilo, true);
        }
        catch (Exception ex) { Debug.WriteLine($"Planos TFG: no se pudo añadir «Revisar plano» a la cinta: {ex.Message}"); }
        // E-114: «Plano de conjunto» en la cinta de los conjuntos.
        botonConjunto = app.CommandManager.ControlDefinitions.AddButtonDefinition(
            "Plano de conjunto", "TFG.PlanoConjunto", CommandTypesEnum.kQueryOnlyCmdType, IdCliente,
            "Plano de montaje del conjunto activo: vistas, lista de piezas y un globo por elemento", "Plano de conjunto");
        botonConjunto.OnExecute += PlanoDeConjunto;
        try
        {
            var pestañaConjunto = app.UserInterfaceManager.Ribbons["Assembly"].RibbonTabs["id_TabTools"];
            RibbonPanel? panelConjunto = null;
            foreach (RibbonPanel p in pestañaConjunto.RibbonPanels) if (p.InternalName == "TFG.PanelConjunto") panelConjunto = p;
            panelConjunto ??= pestañaConjunto.RibbonPanels.Add("Planos TFG", "TFG.PanelConjunto", IdCliente);
            panelConjunto.CommandControls.AddButton(botonConjunto, true);
        }
        catch (Exception ex) { Debug.WriteLine($"Planos TFG: no se pudo añadir «Plano de conjunto» a la cinta: {ex.Message}"); }
    }

    public void Deactivate()
    {
        if (boton != null) boton.OnExecute -= Ejecutar;
        if (botonRevisar != null) botonRevisar.OnExecute -= Revisar;
        if (botonCarpeta != null) botonCarpeta.OnExecute -= RevisarCarpeta;
        if (botonEstilo != null) botonEstilo.OnExecute -= AprenderEstilo;
        if (botonConjunto != null) botonConjunto.OnExecute -= PlanoDeConjunto;
        boton = null; botonRevisar = null; botonCarpeta = null; botonEstilo = null; botonConjunto = null; app = null;
        GC.Collect();
    }

    static string RutaConfig => Path.Combine(Path.GetDirectoryName(typeof(Complemento).Assembly.Location)!, "SyntheticGen.AddIn.json");

    /// <summary>Carpeta de planos: con diálogos, la que elige la persona (propone la de la configuración); sin diálogos, la de
    /// la configuración. Null si se cancela o no hay.</summary>
    static string? ElegirCarpeta(bool interactivo, Config cfg, string titulo)
    {
        if (!interactivo) return cfg.Carpeta is { } c && Directory.Exists(c) ? c : null;
        using var d = new FolderBrowserDialog { Description = titulo, UseDescriptionForTitle = true, ShowNewFolderButton = false };
        if (cfg.Carpeta is { } inicial && Directory.Exists(inicial)) d.InitialDirectory = inicial;
        return d.ShowDialog() == DialogResult.OK ? d.SelectedPath : null;
    }

    /// <summary>Ejecuta un guion de Python del repositorio y espera (como mucho 10 min). Devuelve false si no hay Python
    /// configurado o el guion falla; la salida queda en <paramref name="log"/>.</summary>
    static bool Python(Config cfg, string guion, string argumentos, StringBuilder log)
    {
        if (cfg.Python is not { } py || cfg.Repositorio is not { } repo || !File.Exists(py)) { log.AppendLine("Sin Python configurado."); return false; }
        var pr = Process.Start(new ProcessStartInfo(py, $"\"{Path.Combine(repo, guion)}\" {argumentos}")
            { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = repo, RedirectStandardOutput = true, RedirectStandardError = true,
              StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 });
        if (pr == null) return false;
        var salida = pr.StandardOutput.ReadToEndAsync(); var errores = pr.StandardError.ReadToEndAsync();
        if (!pr.WaitForExit(600_000)) { log.AppendLine($"{guion}: no terminó en 10 min."); return false; }
        log.AppendLine(salida.Result); log.AppendLine(errores.Result);
        return pr.ExitCode == 0;
    }

    static void Guardar(Config cfg, Dictionary<string, object?> resultado)
    {
        try
        {
            Directory.CreateDirectory(cfg.Salida);
            File.WriteAllText(Path.Combine(cfg.Salida, "_ultimo_resultado.json"),
                JsonSerializer.Serialize(resultado, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
        }
        catch { }
    }

    /// <summary>
    /// «Revisar carpeta» (E-079): revisa todos los planos de una carpeta con el revisor propio y, con Python configurado, hace
    /// los informes (con el perfil de la configuración, si lo hay) y abre el índice. No cambia ningún plano.
    /// </summary>
    void RevisarCarpeta(NameValueMap contexto)
    {
        if (app == null) return;
        var interactivo = !app.SilentOperation;
        var cfg = Cargar();
        var log = new StringBuilder();
        var resultado = new Dictionary<string, object?> { ["fecha"] = DateTime.Now.ToString("s"), ["interactivo"] = interactivo, ["accion"] = "revisar_carpeta" };
        void Avisar(string msg) { resultado["mensaje"] = msg; if (interactivo) MessageBox.Show(msg, "Planos TFG"); }
        try
        {
            if (!LicenciaPermite(resultado, Avisar)) return;   // P5, E-096
            if (ElegirCarpeta(interactivo, cfg, "Carpeta con los planos (.idw) que se van a revisar") is not { } carpeta) { resultado["estado"] = "sin_carpeta"; return; }
            resultado["carpeta"] = carpeta;
            var salida = Path.Combine(cfg.Salida, "_revisiones", "_" + Path.GetFileName(carpeta.TrimEnd('\\', '/')));
            Revisor.Run(app, carpeta, salida, m => log.AppendLine(m));
            resultado["estado"] = "revisado"; resultado["revisiones"] = salida;
            var perfil = !string.IsNullOrEmpty(cfg.Perfil) && File.Exists(cfg.Perfil) ? $" --perfil \"{cfg.Perfil}\"" : "";
            var indice = Path.Combine(salida, "informes", "index.html");
            if (Python(cfg, Path.Combine("scripts", "revision", "informe_revision.py"), $"\"{salida}\"{perfil}", log) && File.Exists(indice))
            {
                resultado["indice"] = indice;
                if (interactivo) Process.Start(new ProcessStartInfo(indice) { UseShellExecute = true });
            }
            else Avisar($"Revisiones guardadas en {salida}. Configura «Python» y «Repositorio» para ver los informes.\n\n{log}");
        }
        catch (Exception ex) { resultado["estado"] = "error"; resultado["error"] = ex.ToString(); Avisar($"No se pudo revisar la carpeta: {ex.Message}"); }
        finally { resultado["log"] = log.ToString(); Guardar(cfg, resultado); }
    }

    /// <summary>
    /// «Plano de conjunto» (E-114): plano de montaje del conjunto activo con PlanoConjunto (vistas, lista de piezas y globos)
    /// y su control. No cambia ni cierra el conjunto; si tiene cambios sin guardar, pide guardarlos antes, porque el plano se
    /// hace del archivo. Con diálogos, abre el plano al terminar.
    /// </summary>
    void PlanoDeConjunto(NameValueMap contexto)
    {
        if (app == null) return;
        var interactivo = !app.SilentOperation;
        var cfg = Cargar();
        var log = new StringBuilder();
        var resultado = new Dictionary<string, object?> { ["fecha"] = DateTime.Now.ToString("s"), ["interactivo"] = interactivo, ["accion"] = "plano_conjunto" };
        void Avisar(string msg) { resultado["mensaje"] = msg; if (interactivo) MessageBox.Show(msg, "Planos TFG"); }
        try
        {
            if (!LicenciaPermite(resultado, Avisar)) return;   // P5, E-096
            if (app.ActiveDocument is not AssemblyDocument conjunto) { resultado["estado"] = "sin_conjunto"; Avisar("Abre un conjunto (.iam) para hacer su plano de montaje."); return; }
            if (string.IsNullOrEmpty(conjunto.FullFileName) || conjunto.Dirty) { resultado["estado"] = "sin_guardar"; Avisar("Guarda el conjunto antes de hacer su plano de montaje."); return; }
            var iam = PlanoConjunto.Nivel(app, conjunto.FullFileName, m => log.AppendLine(m));
            var info = PlanoConjunto.Plano(app, iam, Path.Combine(cfg.Salida, "_conjuntos"), m => log.AppendLine(m), cerrarConjunto: false);
            foreach (var k in new[] { "estado", "plano", "hoja", "escala", "elementos", "globos", "sin_globo", "control", "error" })
                if (info.TryGetValue(k, out var v)) resultado[k] = v;
            if (interactivo && info.GetValueOrDefault("plano") is string idw && File.Exists(idw)) app.Documents.Open(idw, true);
        }
        catch (Exception ex) { resultado["estado"] = "error"; resultado["error"] = ex.ToString(); Avisar($"No se pudo hacer el plano de conjunto: {ex.Message}"); }
        finally { resultado["log"] = log.ToString(); Guardar(cfg, resultado); }
    }

    /// <summary>
    /// «Aprender estilo» (E-079): extrae las evidencias de estilo de los planos de una carpeta (<see cref="EstiloPlano"/>) y
    /// aprende el perfil con drawing_ai.estilo.aprender. Enseña la confianza de cada parámetro y, si se acepta, guarda la
    /// ruta del perfil en la configuración, de modo que «Generar plano» y «Revisar plano» lo usan. Sin diálogos, solo
    /// aprende el perfil y no cambia la configuración.
    /// </summary>
    void AprenderEstilo(NameValueMap contexto)
    {
        if (app == null) return;
        var interactivo = !app.SilentOperation;
        var cfg = Cargar();
        var log = new StringBuilder();
        var resultado = new Dictionary<string, object?> { ["fecha"] = DateTime.Now.ToString("s"), ["interactivo"] = interactivo, ["accion"] = "aprender_estilo" };
        void Avisar(string msg) { resultado["mensaje"] = msg; if (interactivo) MessageBox.Show(msg, "Planos TFG"); }
        try
        {
            if (!LicenciaPermite(resultado, Avisar)) return;   // P5, E-096
            if (ElegirCarpeta(interactivo, cfg, "Carpeta con 5–20 planos (.idw) de la empresa") is not { } carpeta) { resultado["estado"] = "sin_carpeta"; return; }
            var nombre = Path.GetFileName(carpeta.TrimEnd('\\', '/'));
            var dir = Path.Combine(cfg.Salida, "_estilo", nombre);
            var evidencias = Path.Combine(dir, "evidencias");
            EstiloPlano.Run(app, carpeta, m => log.AppendLine(m), evidencias);
            var perfil = Path.Combine(dir, "perfil.json");
            resultado["carpeta"] = carpeta; resultado["evidencias"] = evidencias;
            if (!Python(cfg, Path.Combine("scripts", "estilo", "aprender_perfil.py"), $"\"{evidencias}\" \"{perfil}\" --nombre \"{nombre}\"", log) || !File.Exists(perfil))
            {
                resultado["estado"] = "sin_perfil";
                Avisar($"No se pudo aprender el perfil (¿Python configurado? ¿planos con cotas?).\n\n{log}");
                return;
            }
            resultado["estado"] = "aprendido"; resultado["perfil"] = perfil;
            if (!interactivo) return;
            var resumen = string.Join("\n", log.ToString().Split('\n').Where(l => l.TrimStart().StartsWith("Perfil") || l.StartsWith("  ")).Take(20));
            if (MessageBox.Show($"{resumen}\n\nPerfil guardado en {perfil}.\n¿Usarlo a partir de ahora para generar y revisar planos?",
                    "Planos TFG", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                var nueva = cfg with { Perfil = perfil, Carpeta = carpeta };
                File.WriteAllText(RutaConfig, JsonSerializer.Serialize(nueva, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
                resultado["configurado"] = true;
            }
        }
        catch (Exception ex) { resultado["estado"] = "error"; resultado["error"] = ex.ToString(); Avisar($"No se pudo aprender el estilo: {ex.Message}"); }
        finally { resultado["log"] = log.ToString(); Guardar(cfg, resultado); }
    }

    public void ExecuteCommand(int commandID) { }

    public object Automation => null!;

    /// <summary>
    /// Licencia de uso (P5, E-096). Deja siempre su estado en el resultado. Solo bloquea si el producto se compiló con la
    /// licencia obligatoria (Construir-Producto.ps1 -ConLicencia); sin ella, como en los pilotos, no cambia nada.
    /// </summary>
    static bool LicenciaPermite(Dictionary<string, object?> resultado, Action<string> avisar)
    {
        var r = ComprobarLicencia();
        resultado["licencia"] = r.Mensaje;
#if LICENCIA
        if (!r.Permitido) { resultado["estado"] = "sin_licencia"; avisar(r.Mensaje); return false; }
#endif
        return true;
    }

    /// <summary>
    /// La licencia está en licencia.json, junto a la DLL o en %APPDATA%\PlanosTFG. Sin licencia, el periodo de prueba se
    /// cuenta desde el primer uso, que se anota en %APPDATA%\PlanosTFG\primer_uso.txt.
    /// </summary>
    static Licencias.Resultado ComprobarLicencia()
    {
        var carpeta = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData), "PlanosTFG");
        string? json = null;
        foreach (var c in new[] { Path.Combine(Path.GetDirectoryName(typeof(Complemento).Assembly.Location)!, "licencia.json"), Path.Combine(carpeta, "licencia.json") })
            try { if (File.Exists(c)) { json = File.ReadAllText(c); break; } } catch { }
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        DateOnly? primerUso = null;
        var anotado = Path.Combine(carpeta, "primer_uso.txt");
        try
        {
            if (File.Exists(anotado) && DateOnly.TryParse(File.ReadAllText(anotado).Trim(), out var d)) primerUso = d;
            else { Directory.CreateDirectory(carpeta); File.WriteAllText(anotado, hoy.ToString("yyyy-MM-dd")); }
        }
        catch { }
        return Licencias.Comprobar(json, ClavePublica.Pem, hoy, primerUso);
    }

    static Config Cargar()
    {
        var ruta = RutaConfig;
        var porDefecto = new Config(Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "Planos TFG"), null, null, null);
        if (!File.Exists(ruta)) return porDefecto;
        var c = JsonSerializer.Deserialize<Config>(File.ReadAllText(ruta), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? porDefecto;
        return c with { Salida = System.Environment.ExpandEnvironmentVariables(string.IsNullOrWhiteSpace(c.Salida) ? porDefecto.Salida : c.Salida) };
    }

    /// <summary>
    /// «Revisar plano» (V8, E-073): revisa el dibujo activo con el revisor propio (<see cref="Revisor"/>) y, si hay Python
    /// configurado, genera el informe (con el perfil de estilo de la configuración, si lo hay) y lo abre. No cambia el
    /// dibujo. El resultado queda también en &lt;Salida&gt;\_ultimo_resultado.json.
    /// </summary>
    void Revisar(NameValueMap contexto)
    {
        if (app == null) return;
        var interactivo = !app.SilentOperation;
        var cfg = Cargar();
        var resultado = new Dictionary<string, object?> { ["fecha"] = DateTime.Now.ToString("s"), ["interactivo"] = interactivo, ["accion"] = "revisar" };
        void Avisar(string msg) { resultado["mensaje"] = msg; if (interactivo) MessageBox.Show(msg, "Planos TFG"); }
        try
        {
            if (!LicenciaPermite(resultado, Avisar)) return;   // P5, E-096
            if (app.ActiveDocument is not DrawingDocument dibujo) { resultado["estado"] = "sin_dibujo"; Avisar("Abre un dibujo (.idw) antes de revisarlo."); return; }
            var archivo = string.IsNullOrEmpty(dibujo.FullFileName) ? dibujo.DisplayName : dibujo.FullFileName;
            var plano = Path.GetFileNameWithoutExtension(archivo);
            var carpeta = Path.Combine(cfg.Salida, "_revisiones", plano);
            var json = Revisor.Guardar(Revisor.RevisarDocumento(dibujo, archivo), carpeta, plano);
            resultado["estado"] = "revisado"; resultado["revision"] = json;
            string? html = null;
            if (cfg.Python is { } py && cfg.Repositorio is { } repo && File.Exists(py))
            {
                var guion = Path.Combine(repo, "scripts", "revision", "informe_revision.py");
                var perfil = !string.IsNullOrEmpty(cfg.Perfil) && File.Exists(cfg.Perfil) ? $" --perfil \"{cfg.Perfil}\"" : "";
                var pr = Process.Start(new ProcessStartInfo(py, $"\"{guion}\" \"{carpeta}\"{perfil} --salida \"{carpeta}\"")
                    { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = repo });
                pr?.WaitForExit(120_000);
                var cand = Path.Combine(carpeta, plano + ".html");
                if (File.Exists(cand)) html = cand;
            }
            resultado["informe"] = html;
            if (html != null && interactivo) Process.Start(new ProcessStartInfo(html) { UseShellExecute = true });
            else if (html == null) Avisar($"Revisión guardada en {json}. Configura «Python» y «Repositorio» para ver el informe.");
        }
        catch (Exception ex) { resultado["estado"] = "error"; resultado["error"] = ex.ToString(); Avisar($"No se pudo revisar el plano: {ex.Message}"); }
        finally
        {
            try
            {
                Directory.CreateDirectory(cfg.Salida);
                File.WriteAllText(Path.Combine(cfg.Salida, "_ultimo_resultado.json"),
                    JsonSerializer.Serialize(resultado, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            }
            catch { }
        }
    }

    void Ejecutar(NameValueMap contexto)
    {
        if (app == null) return;
        // Ejecutado desde la API con SilentOperation (pruebas automáticas): ningún diálogo que espere a una persona. El
        // resultado queda siempre en <Salida>\_ultimo_resultado.json, se pulse el botón a mano o no.
        var silencio = app.SilentOperation;
        var interactivo = !silencio;
        var cfg = Cargar();
        var log = new StringBuilder();
        var resultado = new Dictionary<string, object?> { ["fecha"] = DateTime.Now.ToString("s"), ["interactivo"] = interactivo };
        void Avisar(string msg)
        {
            resultado["mensaje"] = msg;
            if (interactivo) MessageBox.Show(msg, "Planos TFG");
        }
        try
        {
            if (!LicenciaPermite(resultado, Avisar)) return;   // P5, E-096
            if (app.ActiveDocument is not PartDocument pieza) { resultado["estado"] = "sin_pieza"; Avisar("Abre una pieza (.ipt) antes de generar su plano."); return; }
            if (string.IsNullOrEmpty(pieza.FullFileName)) { resultado["estado"] = "sin_guardar"; Avisar("Guarda la pieza antes de generar su plano."); return; }
            resultado["pieza"] = pieza.FullFileName;
            if (!string.IsNullOrEmpty(cfg.Perfil)) Opciones.CargarPerfil(cfg.Perfil);   // estilo y norma (E-118)
            // El producto usa solo código propio: colocación (Colocador, reparación y resolución de cruces del Medidor, E-068)
            // y control de calidad (Control, E-069).
            Opciones.SinOptimizador = true; Opciones.Producto = true;
            var entrada = Path.Combine(cfg.Salida, "_entrada");
            Directory.CreateDirectory(entrada);
            var copia = Path.Combine(entrada, Path.GetFileName(pieza.FullFileName));
            pieza.SaveAs(copia, true);                    // copia: la pieza abierta sigue siendo la original
            app.SilentOperation = true;
            var hechos = PlanoPieza.PlanoAuto(app, copia, cfg.Salida, m => log.AppendLine(m));
            app.SilentOperation = silencio;
            if (hechos.Count == 0)
            {
                resultado["estado"] = "sin_familia";
                Avisar("No se ha reconocido la familia de la pieza (eje, casquillo, placa, brida o escuadra).\n\n" + log); return;
            }
            var (dir, estado) = hechos[0];
            var id = Path.GetFileName(dir);
            var idw = Path.Combine(dir, id + ".idw");
            resultado["estado"] = estado; resultado["carpeta"] = dir; resultado["idw"] = File.Exists(idw) ? idw : null;
            string? html = null;
            if (cfg.Python is { } py && cfg.Repositorio is { } repo && File.Exists(py))
            {
                var informes = Path.Combine(cfg.Salida, "_informes");
                var pr = Process.Start(new ProcessStartInfo(py, $"\"{Path.Combine(repo, "scripts", "informes", "informe_justificacion.py")}\" \"{dir}\" --salida \"{informes}\"")
                    { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = repo });
                pr?.WaitForExit(120_000);
                var cand = Path.Combine(informes, Path.GetFileName(Path.GetDirectoryName(dir)!), id + ".html");
                if (File.Exists(cand)) html = cand;
            }
            resultado["informe"] = html;
            if (File.Exists(idw)) app.Documents.Open(idw, true);
            if (html != null && interactivo) Process.Start(new ProcessStartInfo(html) { UseShellExecute = true });
            File.WriteAllText(Path.Combine(dir, "complemento.log"), log.ToString(), new UTF8Encoding(false));
            if (estado != "ok")
                Avisar($"Plano generado con estado «{estado}». Revisa el informe y los avisos de la lectura.\n\n{dir}");
        }
        catch (Exception ex)
        {
            resultado["estado"] = "error"; resultado["error"] = ex.ToString();
            Avisar($"No se pudo generar el plano: {ex.Message}\n\n{log}");
        }
        finally
        {
            app.SilentOperation = silencio;
            resultado["log"] = log.ToString();
            try
            {
                Directory.CreateDirectory(cfg.Salida);
                File.WriteAllText(Path.Combine(cfg.Salida, "_ultimo_resultado.json"),
                    JsonSerializer.Serialize(resultado, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
