using System.Runtime.InteropServices;
using Inventor;

namespace SyntheticGen;

/// <summary>Conexión a la sesión de Inventor en marcha y utilidades COM comunes.</summary>
public static class Inv
{
    [DllImport("ole32.dll")] static extern int CLSIDFromProgID([MarshalAs(UnmanagedType.LPWStr)] string progId, out Guid clsid);
    [DllImport("oleaut32.dll")] static extern int GetActiveObject(ref Guid clsid, IntPtr reserved, [MarshalAs(UnmanagedType.IUnknown)] out object obj);

    public const string PartTemplate = @"C:\Users\Public\Documents\Autodesk\Inventor 2027\Templates\en-US\Metric\Standard (mm).ipt";
    public const string DrawingTemplate = @"C:\Users\Public\Documents\Autodesk\Inventor 2027\Templates\en-US\Metric\ISO.idw";

    /// <summary>
    /// Plantilla métrica ISO de pieza o de dibujo (P6, E-097). La de Inventor 2027 en inglés, si está: con ella se generó y
    /// midió todo. Si no (otra versión de Inventor o una instalación en otro idioma), una del mismo tipo junto a la que da
    /// la propia instalación para el sistema métrico y la norma ISO (<see cref="Plantillas.Elegir"/>): Inventor 2027 da
    /// «ISO.dwg» para los dibujos y se usa la «ISO.idw» de su carpeta.
    /// </summary>
    public static string Plantilla(Application app, DocumentTypeEnum tipo) =>
        Plantillas.Elegir(tipo == DocumentTypeEnum.kDrawingDocumentObject ? DrawingTemplate : PartTemplate, System.IO.File.Exists,
            () => app.FileManager.GetTemplateFile(tipo, SystemOfMeasureEnum.kMetricSystemOfMeasure, DraftingStandardEnum.kISO_DraftingStandard));

    /// <summary>Se engancha a Inventor si ya está abierto; si no, lo arranca (visible, sin diálogos).</summary>
    public static Application Connect(Action<string> log)
    {
        if (CLSIDFromProgID("Inventor.Application", out var clsid) == 0 && GetActiveObject(ref clsid, IntPtr.Zero, out var obj) == 0)
        {
            var app = (Application)obj;
            WaitReady(app);
            app.SilentOperation = true;
            var n = Liberar(app);
            log($"Conectado a Inventor {app.SoftwareVersion.DisplayVersion} en marcha" + (n > 0 ? $" ({n} documentos ocultos liberados)" : ""));
            return app;
        }
        var type = Type.GetTypeFromProgID("Inventor.Application") ?? throw new InvalidOperationException("Inventor no instalado");
        var started = (Application)Activator.CreateInstance(type)!;
        started.Visible = true;
        WaitReady(started);
        started.SilentOperation = true;
        log($"Inventor {started.SoftwareVersion.DisplayVersion} arrancado");
        return started;
    }

    /// <summary>
    /// Cierra, sin guardar, los documentos ocultos que nadie referencia. Al abrir un plano, Inventor carga sus piezas, y
    /// siguen en memoria aunque el plano se cierre: en una sesión con varios lotes llegaron a acumularse 226 documentos y
    /// Inventor se volvía lento hasta colgarse. Los documentos con ventana (los del usuario) no se tocan.
    /// </summary>
    public static int Liberar(Application app)
    {
        var total = 0;
        for (var pasada = 0; pasada < 5; pasada++)            // al cerrar un plano, sus piezas quedan sin referencias
        {
            var cerrar = new List<Document>();
            foreach (Document d in app.Documents)
                try { if (d.Views.Count == 0 && d.ReferencingDocuments.Count == 0) cerrar.Add(d); } catch { }
            if (cerrar.Count == 0) break;
            foreach (var d in cerrar) try { d.Close(true); total++; } catch { }
        }
        return total;
    }

    static void WaitReady(Application app)
    {
        for (var i = 0; i < 120 && !app.Ready; i++) Thread.Sleep(1000);
    }

    // Unidades internas de la API: centímetros. Todo el generador trabaja en mm y convierte aquí.
    public static double Cm(double mm) => mm / 10.0;
    public static double Mm(double cm) => cm * 10.0;
}
