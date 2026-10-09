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
/// Añade también a la cinta de los dibujos «Revisar plano» (V8, E-073), que revisa el dibujo activo.
/// La configuración (carpeta de salida, repositorio y Python) está en SyntheticGen.AddIn.json, junto a la DLL. Es una
/// herramienta de demostración: trabaja en el hilo de Inventor y bloquea la interfaz mientras genera.
/// </summary>
[Guid("85648047-DD2A-4ADB-9740-7F9E90D1C9E8"), ComVisible(true)]
public class Complemento : ApplicationAddInServer
{
    const string IdCliente = "{85648047-DD2A-4ADB-9740-7F9E90D1C9E8}";
    Inventor.Application? app;
    ButtonDefinition? boton, botonRevisar;

    sealed record Config(string Salida, string? Repositorio, string? Python, string? Perfil);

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
        }
        catch (Exception ex) { Debug.WriteLine($"Planos TFG: no se pudo añadir «Revisar plano» a la cinta: {ex.Message}"); }
    }

    public void Deactivate()
    {
        if (boton != null) boton.OnExecute -= Ejecutar;
        if (botonRevisar != null) botonRevisar.OnExecute -= Revisar;
        boton = null; botonRevisar = null; app = null;
        GC.Collect();
    }

    public void ExecuteCommand(int commandID) { }

    public object Automation => null!;

    static Config Cargar()
    {
        var dir = Path.GetDirectoryName(typeof(Complemento).Assembly.Location)!;
        var ruta = Path.Combine(dir, "SyntheticGen.AddIn.json");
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
            if (app.ActiveDocument is not PartDocument pieza) { resultado["estado"] = "sin_pieza"; Avisar("Abre una pieza (.ipt) antes de generar su plano."); return; }
            if (string.IsNullOrEmpty(pieza.FullFileName)) { resultado["estado"] = "sin_guardar"; Avisar("Guarda la pieza antes de generar su plano."); return; }
            resultado["pieza"] = pieza.FullFileName;
            if (!string.IsNullOrEmpty(cfg.Perfil)) Opciones.Perfil = PerfilEstilo.Cargar(cfg.Perfil);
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
