using InventorDrawingAutomation.Core.Alignment;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// ALIGN A1/A2 (93ª-septies): la cobertura cota↔arista generalizada a RECTAS, con el nivel de certeza
/// declarado en cada enlace. Lo que estos casos fijan es la disciplina que A0-bis dejó medida: **un N3
/// (proximidad) jamás se presenta como hecho**, y el porcentaje de aristas sin cota es INFORMATIVO
/// (el delineante acota 5-9 de cientos de aristas: un porcentaje alto es lo normal, no un defecto).
/// </summary>
internal static class AlignmentTests
{
    public static void Run()
    {
        N1MandaSobreTodo();
        N2CuandoNoHayRegistro();
        N3EsProbableYExigeLasDosCondiciones();
        RectasSinCotaEsInformativo();
        Console.WriteLine("Pruebas del Alignment Engine (A1: cobertura cota↔arista con certeza): OK");
    }

    // ── N1: si el generador registró la curva al crear, ese enlace manda ────────────────────
    private static void N1MandaSobreTodo()
    {
        var vista = Vista(Recta(11, 0, 0, 10, 0), Recta(22, 0, 0, 0, 5));
        var cotas = new List<DimensionInfo> { Cota(10, (0, 0), (10, 0)) };

        // El registro dice que la cota #0 se creó sobre la arista 22 — aunque por longitud/proximidad
        // encajaría con la 11. El registro es la verdad: lo demás son deducciones.
        var cobertura = AlignmentMatcher.Match(vista, cotas,
            n1PorCota: new Dictionary<int, int> { [0] = 22 });

        var enlace = cobertura.Links.Single();
        if (enlace.Certainty != AlignmentCertainty.N1Construccion || enlace.EdgeKey != 22)
            throw new Exception("El enlace registrado por construcción (N1) manda sobre cualquier deducción.");
        if (!enlace.EsExacto) throw new Exception("Un N1 es EXACTO por definición.");
        if (cobertura.EnlacesExactos != 1 || cobertura.EnlacesProbables != 0)
            throw new Exception("El reparto por certeza debe contar el N1 como exacto.");
    }

    // ── N2: sin registro, el intent resuelto al modelo es el siguiente nivel ────────────────
    private static void N2CuandoNoHayRegistro()
    {
        var vista = Vista(Recta(11, 0, 0, 10, 0));
        var cotas = new List<DimensionInfo> { Cota(10, (0, 0), (10, 0)) };

        var cobertura = AlignmentMatcher.Match(vista, cotas,
            n2PorCota: new Dictionary<int, int> { [0] = 11 });

        var enlace = cobertura.Links.Single();
        if (enlace.Certainty != AlignmentCertainty.N2Intent || !enlace.EsExacto)
            throw new Exception("Con intent resuelto el enlace es N2 y cuenta como exacto.");
    }

    // ── N3: proximidad — probable, y exige longitud Y los DOS extremos ──────────────────────
    private static void N3EsProbableYExigeLasDosCondiciones()
    {
        var vista = Vista(Recta(11, 0, 0, 10, 0));

        // Caso bueno: longitud 10 y anclajes en los dos extremos.
        var bueno = AlignmentMatcher.Match(vista, new List<DimensionInfo> { Cota(10, (0, 0), (10, 0)) });
        var enlace = bueno.Links.Single();
        if (enlace.Certainty != AlignmentCertainty.N3Proximidad)
            throw new Exception("Longitud + dos extremos = N3 (proximidad).");
        if (enlace.EsExacto)
            throw new Exception("⚠️ LO IMPORTANTE: un N3 NUNCA es exacto — es una pista.");
        if (bueno.EnlacesExactos != 0 || bueno.EnlacesProbables != 1)
            throw new Exception("El N3 cuenta como PROBABLE, jamás como exacto.");

        // La longitud coincide pero los anclajes están en otra parte: no hay enlace.
        var lejos = AlignmentMatcher.Match(vista, new List<DimensionInfo> { Cota(10, (50, 50), (60, 50)) });
        if (lejos.Links.Single().Certainty != AlignmentCertainty.Ninguna)
            throw new Exception("Sin anclajes sobre la arista no se empareja por longitud a secas.");

        // Los anclajes encajan pero la longitud no: tampoco. Las dos condiciones, o nada.
        var otroLargo = AlignmentMatcher.Match(vista, new List<DimensionInfo> { Cota(7, (0, 0), (10, 0)) });
        if (otroLargo.Links.Single().Certainty != AlignmentCertainty.Ninguna)
            throw new Exception("Con longitud distinta no hay enlace ni probable.");

        // Un solo extremo anclado no basta (cualquier cota que pase por un vértice se llevaría la arista).
        var unSoloExtremo = AlignmentMatcher.Match(vista, new List<DimensionInfo> { Cota(10, (0, 0), (0, 10)) });
        if (unSoloExtremo.Links.Single().Certainty != AlignmentCertainty.Ninguna)
            throw new Exception("Un único extremo anclado NO establece enlace: es el error típico del N3 laxo.");
    }

    // ── El % de rectas sin cota es informativo: el delineante acota poquísimas aristas ──────
    private static void RectasSinCotaEsInformativo()
    {
        // 4 rectas visibles, una sola cotada: 75 % sin cota — y eso es NORMAL, no un defecto.
        var vista = Vista(
            Recta(1, 0, 0, 10, 0), Recta(2, 10, 0, 10, 5),
            Recta(3, 10, 5, 0, 5), Recta(4, 0, 5, 0, 0));
        var cobertura = AlignmentMatcher.Match(vista, new List<DimensionInfo> { Cota(10, (0, 0), (10, 0)) });

        if (cobertura.RectasVisibles != 4 || cobertura.RectasConCota != 1)
            throw new Exception($"Debía ver 4 rectas y 1 cotada (vio {cobertura.RectasVisibles}/{cobertura.RectasConCota}).");
        if (Math.Abs(cobertura.RectasSinCotaPct - 75) > 0.01)
            throw new Exception($"75 % sin cota (fue {cobertura.RectasSinCotaPct}).");

        // Una curva sin identidad (EdgeKey null) es silueta: no infla el denominador (criterio del §5).
        var conSilueta = Vista(Recta(1, 0, 0, 10, 0), new CurveInfo(
            CurveKind.Line, new Point2D(0, 0), new Point2D(3, 3), null, null, null, false, null));
        if (AlignmentMatcher.Match(conSilueta, new List<DimensionInfo>()).RectasVisibles != 1)
            throw new Exception("Una curva sin arista resoluble no cuenta como arista visible.");

        // Y el resumen publica el reparto por nivel, que es el contrato con la explicabilidad.
        var resumen = AlignmentMatcher.Resumen(new[] { cobertura });
        if (!resumen.Contains("N3") || !resumen.Contains("INFORMATIVO"))
            throw new Exception("El resumen debe declarar los niveles y que el % es informativo.");
    }

    // ── Fábricas ───────────────────────────────────────────────────────────────────────────
    private static CurveInfo Recta(int edgeKey, double x1, double y1, double x2, double y2) =>
        new(CurveKind.Line, new Point2D(x1, y1), new Point2D(x2, y2), null, null, null, false, edgeKey);

    private static ViewInfo Vista(params CurveInfo[] curvas) =>
        new(0, "Frontal", ViewKind.Ortho, new LayoutBox(-10, 30, -10, 30), 1.0, curvas);

    private static DimensionInfo Cota(double valor, (double X, double Y) a, (double X, double Y) b) =>
        new(DimensionKind.Linear, valor, null, new Point2D(0, 0),
            new[] { new Point2D(a.X, a.Y), new Point2D(b.X, b.Y) }, 0);
}
