using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Pruebas del "puente final" (2026-07-14): registro de cotas funcionales por CSV,
/// detector de contacto v1 por cajas de mundo y asesor de calibración (recomienda, no aplica).</summary>
internal static class SemanticBridgeTests
{
    public static void Run()
    {
        Registro_funcional_parsea_y_empareja_por_valor();
        Contacto_v1_por_cajas();
        Asesor_recomienda_sin_aplicar();

        Console.WriteLine("Pruebas del puente semántico (funcional/contacto/calibración): OK");
    }

    private static void Registro_funcional_parsea_y_empareja_por_valor()
    {
        var reg = FunctionalDimensionRegistry.Parse(new[]
        {
            "# alturas útiles",
            "14142-9077-301-P010;450,0",
            "14142-9077-301-P010.ipt; 1059.7 ",
            "otra-pieza;100",
            "línea;mala;extra",
            "sin-valor;abc",
        }, _ => { });

        if (reg.Count != 3)
            throw new Exception($"Debía cargar 3 valores válidos; cargó {reg.Count}.");
        if (!reg.IsFunctional("14142-9077-301-P010.ipt", 450.0) ||
            !reg.IsFunctional("14142-9077-301-P010", 1059.72, toleranceMm: 0.05))
            throw new Exception("Debía emparejar por pieza (con o sin extensión) y valor ±tolerancia.");
        if (reg.IsFunctional("14142-9077-301-P010.ipt", 451.0) || reg.IsFunctional("P999", 450.0))
            throw new Exception("No debía emparejar valores lejanos ni piezas ajenas.");
        if (FunctionalDimensionRegistry.Empty.IsFunctional("x", 1))
            throw new Exception("El registro vacío nunca empareja.");
    }

    private static void Contacto_v1_por_cajas()
    {
        var a = new WorldBox(0, 10, 0, 10, 0, 10);
        var pegada  = new WorldBox(10.05, 20, 2, 8, 2, 8);   // hueco 0,05 en X, solape en Y/Z
        var lejana  = new WorldBox(15, 25, 2, 8, 2, 8);      // hueco 5 en X
        var esquina = new WorldBox(10.05, 20, 10.02, 20, 2, 8); // se roza en X e Y (esquina)

        if (!ContactDetector.AreInContact(a, pegada, 0.1))
            throw new Exception("Cajas con hueco ≤ tolerancia y solape en los otros ejes están en contacto.");
        if (ContactDetector.AreInContact(a, lejana, 0.1))
            throw new Exception("Cajas alejadas no están en contacto.");
        if (ContactDetector.AreInContact(a, esquina, 0.1))
            throw new Exception("Rozarse en una esquina (dos ejes con hueco) no es unión.");

        // (0,1) contacto por hueco ≤ tolerancia; (1,2) contacto por INTERPENETRACIÓN (solape en
        // los 3 ejes — piezas soldadas/encajadas); (0,2) alejadas → fuera.
        var contacts = ContactDetector.DetectContacts(new[] { a, pegada, lejana }, 0.1);
        if (contacts.Count != 2 || !contacts.Contains((0, 1)) || !contacts.Contains((1, 2)))
            throw new Exception($"Debía detectar (0,1) y (1,2); obtuvo [{string.Join(",", contacts)}].");
    }

    private static void Asesor_recomienda_sin_aplicar()
    {
        var advice = SemanticCalibrationAdvisor.Advise(new[]
        {
            new SemanticCalibrationAdvisor.MetricDelta("P100", "leader_longitud_media_mm", 83.5, 105.4),
            new SemanticCalibrationAdvisor.MetricDelta("P022", "densidad_pct", 5, 3),   // baja: sin consejo
            new SemanticCalibrationAdvisor.MetricDelta("E03", "densidad_pct", 2, 6),    // sube: consejo
            new SemanticCalibrationAdvisor.MetricDelta("P010", "alineacion_pct", 81, 81), // igual: nada
        });

        if (advice.Count != 2)
            throw new Exception($"Se esperaban 2 recomendaciones; obtuvo {advice.Count}: {string.Join(" | ", advice)}");
        if (!advice[0].Contains("P100") || !advice[1].Contains("E03"))
            throw new Exception("Las recomendaciones debían señalar P100 (leaders) y E03 (densidad).");
    }
}
