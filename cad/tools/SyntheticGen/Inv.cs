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

    /// <summary>Se engancha a Inventor si ya está abierto; si no, lo arranca (visible, sin diálogos).</summary>
    public static Application Connect(Action<string> log)
    {
        if (CLSIDFromProgID("Inventor.Application", out var clsid) == 0 && GetActiveObject(ref clsid, IntPtr.Zero, out var obj) == 0)
        {
            var app = (Application)obj;
            WaitReady(app);
            app.SilentOperation = true;
            log($"Conectado a Inventor {app.SoftwareVersion.DisplayVersion} en marcha");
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

    static void WaitReady(Application app)
    {
        for (var i = 0; i < 120 && !app.Ready; i++) Thread.Sleep(1000);
    }

    // Unidades internas de la API: centímetros. Todo el generador trabaja en mm y convierte aquí.
    public static double Cm(double mm) => mm / 10.0;
    public static double Mm(double cm) => cm * 10.0;
}
