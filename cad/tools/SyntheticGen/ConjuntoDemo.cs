using System.Text;
using System.Text.Json;
using Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Conjunto de demostración con piezas propias (E-117): un soporte de eje con dos casquillos. Una base, dos montantes con
/// agujero central H7, cuatro escuadras que unen los montantes a la base, dos casquillos con valona encajados en los
/// montantes, un eje escalonado con chavetero que pasa por los casquillos y una brida de arrastre en un extremo del eje.
/// Las medidas casan entre sí (taladros alineados, agujeros y tramos iguales), así que el conjunto parece una máquina.
/// Después hace lo que haría el producto con el conjunto de un cliente: los planos de fabricación de las piezas,
/// leyéndolas (<see cref="PlanoPieza.PlanoAuto"/>), y el plano de montaje (<see cref="PlanoConjunto.Plano"/>).
/// <c>--conjunto-demo &lt;carpeta&gt;</c>: modelo en carpeta/modelo, planos de pieza en carpeta/piezas y plano de montaje en
/// carpeta/conjunto. Con la licencia educativa, solo para pruebas internas; para una demostración se rehace con la
/// licencia comercial (P1).
/// </summary>
public static class ConjuntoDemo
{
    // Ejes del conjunto (mm): X a lo largo del eje, Y transversal, Z hacia arriba. La base ocupa X 0..360, Y 0..160,
    // Z 0..15; el eje va a Y = 80, Z = 90.
    const double Yeje = 80, Zeje = 90;

    static readonly PlacaParams Base = new(360, 160, 15, 0, 0, 0, 0, 0, null, null, null, null, 10, Taladros: new List<TaladroXY>
    {
        // Taladros de las escuadras (Ø9) y de anclaje al suelo (Ø11).
        new(20, 40, 9), new(20, 120, 9), new(340, 40, 9), new(340, 120, 9),
        new(15, 15, 11), new(345, 15, 11), new(15, 145, 11), new(345, 145, 11),
    });
    // Montante: 120 de ancho (Y) × 150 de alto (Z) × 15 de espesor (X), agujero central Ø35 a 75 de altura (Z = 90) y dos
    // taladros Ø9 para las escuadras.
    static readonly PlacaParams Montante = new(120, 150, 15, 0, 0, 0, 0, 0, 35, null, null, null, 5, Taladros: new List<TaladroXY> { new(20, 40, 9), new(100, 40, 9) });
    static readonly EscuadraParams Escuadra = new(60, 60, 8, 30, 4, 9, new[] { 40.0 }, new[] { 40.0 }, new[] { 15.0 });
    static readonly CasquilloParams Casquillo = new(35, 25, 25, 45, 5, 1, null, null);
    // Eje: Ø20 para la brida, Ø25 en cada casquillo, Ø30 entre ellos y Ø20 con chavetero DIN 6885 (6 × 3,5) en el extremo
    // de accionamiento; ajuste h6 en el asiento del primer casquillo.
    static readonly EjeParams Eje = new(new List<Tramo> { new(20, 40), new(25, 35), new(30, 190), new(25, 35), new(20, 40) }, 1, 0.5, new Chavetero(4, 6, 3.5, 28), 1);
    static readonly BridaParams Brida = new(90, 12, 20, 40, 15, 4, 9, 65, 45, 1);

    public static void Run(Application app, string carpeta, Action<string> log)
    {
        var modelo = Path.Combine(carpeta, "modelo"); Directory.CreateDirectory(modelo);
        var tg = app.TransientGeometry;
        bool silencio = app.SilentOperation; app.SilentOperation = true;
        try
        {
            string Pieza(string numero, string descripcion, Func<string, PartDocument> construir)
            {
                var ruta = Path.Combine(modelo, $"{numero} {descripcion}.ipt");
                var doc = construir(ruta);
                try
                {
                    doc.PropertySets["Design Tracking Properties"]["Part Number"].Value = numero;
                    doc.PropertySets["Design Tracking Properties"]["Description"].Value = descripcion;
                    doc.Save2(true);
                }
                finally { doc.Close(true); }
                log($"  {numero} {descripcion}");
                return ruta;
            }
            log("Piezas propias del soporte de eje:");
            var base_ = Pieza("SOP-001", "Base", r => SyntheticGen.Placa.BuildPart(app, Base, r, log));
            var montante = Pieza("SOP-002", "Montante", r => SyntheticGen.Placa.BuildPart(app, Montante, r, log));
            var escuadra = Pieza("SOP-003", "Escuadra", r => SyntheticGen.Escuadra.BuildPart(app, Escuadra, r, log));
            var casquillo = Pieza("SOP-004", "Casquillo", r => SyntheticGen.Casquillo.BuildPart(app, Casquillo, r, log));
            var eje = Pieza("SOP-005", "Eje", r => SyntheticGen.Eje.BuildPart(app, Eje, r, log));
            var brida = Pieza("SOP-006", "Brida de arrastre", r => SyntheticGen.Brida.BuildPart(app, Brida, r, log));

            // Colocación: origen y ejes de la pieza en el conjunto (mm). Cada matriz lleva los ejes X, Y y Z de la pieza a
            // las direcciones dadas del conjunto.
            Matrix M((double X, double Y, double Z) o, (double, double, double) x, (double, double, double) y, (double, double, double) z)
            {
                var m = tg.CreateMatrix();
                m.SetCoordinateSystem(tg.CreatePoint(o.X / 10, o.Y / 10, o.Z / 10), V(x), V(y), V(z));
                return m;
                Vector V((double A, double B, double C) d) => tg.CreateVector(d.A, d.B, d.C);
            }
            // Plantilla métrica ISO de conjunto que da la propia instalación (Inv.Plantilla solo distingue pieza y dibujo).
            var plantilla = app.FileManager.GetTemplateFile(DocumentTypeEnum.kAssemblyDocumentObject, SystemOfMeasureEnum.kMetricSystemOfMeasure, DraftingStandardEnum.kISO_DraftingStandard);
            var asm = (AssemblyDocument)app.Documents.Add(DocumentTypeEnum.kAssemblyDocumentObject, plantilla, false);
            var oc = asm.ComponentDefinition.Occurrences;
            oc.Add(base_, M((0, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1)));
            // Montantes: ancho de la pieza (X) a lo largo de Y, alto (Y) hacia arriba y espesor (Z) a lo largo de X; sobre la
            // base, centrados en Y (de 20 a 140), en X 60..75 y 285..300.
            foreach (var x0 in new[] { 60.0, 285.0 })
                oc.Add(montante, M((x0, 20, 15), (0, 1, 0), (0, 0, 1), (1, 0, 0)));
            // Escuadras: el ala vertical contra la cara exterior de cada montante y la horizontal sobre la base, hacia fuera.
            // Montante izquierdo (cara X = 60): la X de la pieza hacia −X, su ancho (Z) hacia +Y.
            foreach (var y0 in new[] { 25.0, 105.0 })
                oc.Add(escuadra, M((60, y0, 15), (-1, 0, 0), (0, 0, 1), (0, 1, 0)));
            // Montante derecho (cara X = 300): la X de la pieza hacia +X, su ancho hacia −Y.
            foreach (var y0 in new[] { 55.0, 135.0 })
                oc.Add(escuadra, M((300, y0, 15), (1, 0, 0), (0, 0, 1), (0, -1, 0)));
            // Casquillos: la valona contra la cara exterior de cada montante.
            oc.Add(casquillo, M((55, Yeje, Zeje), (1, 0, 0), (0, 1, 0), (0, 0, 1)));
            oc.Add(casquillo, M((305, Yeje, Zeje), (-1, 0, 0), (0, -1, 0), (0, 0, 1)));
            // Eje de X = 10 a 350; brida en su extremo izquierdo, con el cubo hacia el casquillo.
            oc.Add(eje, M((10, Yeje, Zeje), (1, 0, 0), (0, 1, 0), (0, 0, 1)));
            oc.Add(brida, M((10, Yeje, Zeje), (0, 1, 0), (0, 0, 1), (1, 0, 0)));
            var iam = Path.Combine(modelo, "SOP-000 Soporte de eje.iam");
            try
            {
                ((Document)asm).PropertySets["Design Tracking Properties"]["Part Number"].Value = "SOP-000";
                ((Document)asm).PropertySets["Design Tracking Properties"]["Description"].Value = "Soporte de eje";
            }
            catch { }
            asm.SaveAs(iam, false);
            Interferencias(app, asm, log);
            var apariciones = oc.Count;
            asm.Close(true);
            log($"Conjunto: {iam} ({apariciones} apariciones)");

            // Lo que haría el producto con el conjunto de un cliente.
            log("Planos de fabricación de las piezas (leídas):");
            var piezas = PlanoPieza.PlanoAuto(app, modelo, Path.Combine(carpeta, "piezas"), log);
            log("Plano de montaje:");
            var conjunto = PlanoConjunto.Plano(app, iam, Path.Combine(carpeta, "conjunto"), log);
            var resumen = new
            {
                conjunto = iam,
                piezas = piezas.Select(p => new { carpeta = p.Dir, estado = p.Estado }),
                plano_conjunto = new { estado = conjunto.GetValueOrDefault("estado"), plano = conjunto.GetValueOrDefault("plano"), globos = conjunto.GetValueOrDefault("globos"), elementos = conjunto.GetValueOrDefault("elementos") },
            };
            File.WriteAllText(Path.Combine(carpeta, "demo.json"), JsonSerializer.Serialize(resumen, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }), new UTF8Encoding(false));
        }
        finally { app.SilentOperation = silencio; }
    }

    /// <summary>Comprueba que las piezas no se pisan (análisis de interferencias de Inventor entre todas las apariciones).
    /// Los ajustes casquillo-montante y eje-casquillo son de la misma medida nominal: no cuentan como interferencia.</summary>
    static void Interferencias(Application app, AssemblyDocument asm, Action<string> log)
    {
        try
        {
            var todas = app.TransientObjects.CreateObjectCollection();
            foreach (ComponentOccurrence o in asm.ComponentDefinition.Occurrences) todas.Add(o);
            var r = asm.ComponentDefinition.AnalyzeInterference(todas);
            if (r.Count == 0) { log("  sin interferencias entre las piezas"); return; }
            foreach (InterferenceResult i in r)
                log($"  ⚠ interferencia: {i.OccurrenceOne.Name} con {i.OccurrenceTwo.Name} ({i.Volume * 1000:0.0} mm³)");
        }
        catch (Exception ex) { log($"  · no se pudo comprobar las interferencias: {ex.Message}"); }
    }
}
