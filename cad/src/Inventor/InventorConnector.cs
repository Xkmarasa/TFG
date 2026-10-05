using Inventor;
using InventorDrawingAutomation.Core.Interfaces;

namespace InventorDrawingAutomation.Inventor;

public class InventorConnector : IInventorConnector
{
    public Application? Application { get; private set; }

    public void StartInventor(bool visible, Action<string>? log = null)
    {
        // Arrancado antes de CreateInstance: el aviso de "modelo de gráficos por software"
        // puede aparecer mientras Inventor todavía se está inicializando.
        InventorDialogWatcher.Start(log);

        var inventorType = Type.GetTypeFromProgID("Inventor.Application")
            ?? throw new InvalidOperationException("No se encontró Autodesk Inventor instalado en este equipo.");

        var instance = Activator.CreateInstance(inventorType)
            ?? throw new InvalidOperationException("No se pudo iniciar Autodesk Inventor.");

        Application = (Application)instance;
        Application.Visible = visible;

        // Evita que Inventor muestre diálogos interactivos (p.ej. "Resolve Link" cuando un
        // componente comercial referencia un archivo que no existe en este equipo): los
        // suprime y sigue adelante tratando esas referencias como no resueltas, en lugar de
        // bloquear la automatización esperando una respuesta.
        Application.SilentOperation = true;
    }

    public void CloseInventor()
    {
        Application?.Quit();
        Application = null;
        InventorDialogWatcher.Stop();
    }
}
