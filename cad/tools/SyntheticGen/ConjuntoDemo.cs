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
/// Lleva su tornillería, también propia (E-119): tornillos M8 × 20 con arandela en los taladros roscados de la base y
/// tornillos M8 × 35 con arandelas y tuerca entre las escuadras y los montantes. Esas piezas no se cortan en los planos
/// (UNE-EN ISO 128-3: tornillos y tuercas no se seccionan a lo largo) y van en su propia carpeta, sin plano de fabricación.
/// En el extremo de accionamiento del eje lleva un mangón de acoplamiento comprado, con chavetero, y su chaveta 6 × 6 × 28
/// (E-120): la chaveta queda oculta bajo el mangón, así que el plano de montaje lleva un corte por el eje, en el que el eje
/// y la chaveta no se cortan y el mangón sí.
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
        // Taladros roscados M8 de las escuadras (broca 6,8) y de anclaje al suelo (Ø11).
        new(20, 40, 6.8, "M8"), new(20, 120, 6.8, "M8"), new(340, 40, 6.8, "M8"), new(340, 120, 6.8, "M8"),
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
    // Tornillería M8 (medidas nominales de catálogo: entrecaras 13, cabeza 5,3, tuerca 6,8, arandela Ø8,4 × Ø16 × 1,6;
    // [PENDIENTE: contrastar con ISO 4017, ISO 4032 e ISO 7089 en AENORmás]). La rosca no se modela: el vástago va a Ø8.
    const double M = 8, Entrecaras = 13, Cabeza = 5.3, AlturaTuerca = 6.8, ArandelaInt = 8.4, ArandelaExt = 16, ArandelaEsp = 1.6;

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
            // Tornillería, en su carpeta: el producto no hace planos de fabricación de piezas compradas.
            var normalizadas = Path.Combine(carpeta, "normalizadas"); Directory.CreateDirectory(normalizadas);
            string Normalizada(string numero, string descripcion, Action<PartComponentDefinition, TransientGeometry> modelar, bool seCorta = false)
            {
                var ruta = Path.Combine(normalizadas, $"{numero} {descripcion}.ipt");
                var doc = (PartDocument)app.Documents.Add(DocumentTypeEnum.kPartDocumentObject, Inv.Plantilla(app, DocumentTypeEnum.kPartDocumentObject), false);
                try
                {
                    modelar(doc.ComponentDefinition, tg);
                    doc.ModelingSettings.AllowSectioningThruPart = seCorta;   // tornillería y chavetas no se cortan en las vistas en corte
                    doc.ComponentDefinition.BOMStructure = BOMStructureEnum.kPurchasedBOMStructure;
                    doc.PropertySets["Design Tracking Properties"]["Part Number"].Value = numero;
                    doc.PropertySets["Design Tracking Properties"]["Description"].Value = descripcion;
                    doc.SaveAs(ruta, false);
                }
                finally { doc.Close(true); }
                log($"  {numero} {descripcion}");
                return ruta;
            }
            var tornillo20 = Normalizada("SOP-007", "Tornillo hexagonal M8 x 20", (cd, t) => Tornillo(cd, t, 20));
            var tornillo35 = Normalizada("SOP-008", "Tornillo hexagonal M8 x 35", (cd, t) => Tornillo(cd, t, 35));
            var arandela = Normalizada("SOP-009", "Arandela M8", Arandela);
            var tuerca = Normalizada("SOP-010", "Tuerca hexagonal M8", Tuerca);
            var mangon = Normalizada("SOP-011", "Mangón de acoplamiento", Mangon, seCorta: true);
            var chaveta = Normalizada("SOP-012", "Chaveta 6 x 6 x 28", Chaveta);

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
            // Escuadras a la base: arandela sobre el ala horizontal (Z = 23) y tornillo M8 × 20 hacia abajo, al taladro
            // roscado de la base. Las piezas de tornillería tienen su eje en Z, con la cabeza en z < 0.
            // Se añaden por tipos (tornillos, arandelas, tuercas) para que los números de la lista de piezas, que siguen el
            // orden en que aparece cada pieza en el conjunto, vayan como los de pieza (SOP-007 a SOP-010).
            var juntasBase = new[] { (20.0, 40.0), (20.0, 120.0), (340.0, 40.0), (340.0, 120.0) };
            foreach (var (x, y) in juntasBase)
                oc.Add(tornillo20, M((x, y, 23 + ArandelaEsp), (1, 0, 0), (0, -1, 0), (0, 0, -1)));
            // Escuadras a los montantes: tornillo M8 × 35 desde fuera, con arandela bajo la cabeza y arandela y tuerca por
            // dentro del montante. Izquierda: ala vertical X 52..60, montante X 60..75; derecha: montante 285..300, ala 300..308.
            var haciaX = ((0.0, 0.0, 1.0), (0.0, -1.0, 0.0), (1.0, 0.0, 0.0));      // eje de la pieza hacia +X
            var haciaMenosX = ((0.0, 0.0, 1.0), (0.0, 1.0, 0.0), (-1.0, 0.0, 0.0));  // eje de la pieza hacia −X
            Matrix A((double, double, double) o, ((double, double, double) X, (double, double, double) Y, (double, double, double) Z) e) => M(o, e.X, e.Y, e.Z);
            var alturas = new[] { 40.0, 120.0 };
            foreach (var y in alturas)
            {
                oc.Add(tornillo35, A((52 - ArandelaEsp, y, 55), haciaX));
                oc.Add(tornillo35, A((308 + ArandelaEsp, y, 55), haciaMenosX));
            }
            foreach (var (x, y) in juntasBase)
                oc.Add(arandela, M((x, y, 23), (1, 0, 0), (0, 1, 0), (0, 0, 1)));
            foreach (var y in alturas)
            {
                oc.Add(arandela, A((52, y, 55), haciaMenosX));
                oc.Add(arandela, A((75, y, 55), haciaX));
                oc.Add(arandela, A((308, y, 55), haciaX));
                oc.Add(arandela, A((285, y, 55), haciaMenosX));
            }
            foreach (var y in alturas)
            {
                oc.Add(tuerca, A((75 + ArandelaEsp, y, 55), haciaX));
                oc.Add(tuerca, A((285 - ArandelaEsp, y, 55), haciaMenosX));
            }
            // Mangón en el extremo derecho del eje (X 315..345), con su chavetero hacia +Y como el del eje; la chaveta, en el
            // chavetero del eje (X 316..344, centrado en X = 330), desde su fondo (Y = 86,5) hacia arriba.
            oc.Add(mangon, M((315, Yeje, Zeje), (0, 0, -1), (0, 1, 0), (1, 0, 0)));
            oc.Add(chaveta, M((330, Yeje + 10 - 3.5, Zeje), (1, 0, 0), (0, 0, -1), (0, 1, 0)));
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

    /// <summary>Contorno cerrado de segmentos por los puntos dados (cm), en un boceto.</summary>
    static void Poligono(PlanarSketch sk, TransientGeometry tg, IReadOnlyList<(double X, double Y)> pts)
    {
        SketchLine? primera = null, previa = null;
        for (var i = 0; i < pts.Count; i++)
        {
            object a = previa != null ? previa.EndSketchPoint : tg.CreatePoint2d(pts[i].X, pts[i].Y);
            object b = i == pts.Count - 1 ? primera!.StartSketchPoint : tg.CreatePoint2d(pts[i + 1].X, pts[i + 1].Y);
            previa = sk.SketchLines.AddByTwoPoints(a, b);
            primera ??= previa;
        }
    }

    /// <summary>Hexágono de entrecaras <paramref name="s"/> (mm) centrado en el origen del boceto.</summary>
    static void Hexagono(PlanarSketch sk, TransientGeometry tg, double s)
    {
        var r = s / Math.Sqrt(3) / 10;   // radio circunscrito, en cm
        Poligono(sk, tg, Enumerable.Range(0, 6).Select(k => (r * Math.Cos(Math.PI / 3 * k), r * Math.Sin(Math.PI / 3 * k))).ToList());
    }

    /// <summary>Tornillo de cabeza hexagonal: cabeza en z = −k..0 y vástago Ø8 en z = 0..L (mm).</summary>
    static void Tornillo(PartComponentDefinition cd, TransientGeometry tg, double largo)
    {
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        Hexagono(sk, tg, Entrecaras);
        cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), $"{Cabeza} mm",
            PartFeatureExtentDirectionEnum.kNegativeExtentDirection, PartFeatureOperationEnum.kNewBodyOperation).Name = "Cabeza";
        var sv = cd.Sketches.Add(cd.WorkPlanes[3]);
        sv.SketchCircles.AddByCenterRadius(tg.CreatePoint2d(0, 0), M / 20);
        cd.Features.ExtrudeFeatures.AddByDistanceExtent(sv.Profiles.AddForSolid(), $"{largo} mm",
            PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kJoinOperation).Name = "Vástago";
    }

    /// <summary>Tuerca hexagonal: z = 0..m, agujero Ø8.</summary>
    static void Tuerca(PartComponentDefinition cd, TransientGeometry tg)
    {
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        Hexagono(sk, tg, Entrecaras);
        sk.SketchCircles.AddByCenterRadius(tg.CreatePoint2d(0, 0), M / 20);
        cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), $"{AlturaTuerca} mm",
            PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation).Name = "Tuerca";
    }

    /// <summary>Arandela plana: z = 0..h.</summary>
    static void Arandela(PartComponentDefinition cd, TransientGeometry tg)
    {
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        sk.SketchCircles.AddByCenterRadius(tg.CreatePoint2d(0, 0), ArandelaExt / 20);
        sk.SketchCircles.AddByCenterRadius(tg.CreatePoint2d(0, 0), ArandelaInt / 20);
        cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), $"{ArandelaEsp} mm",
            PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation).Name = "Arandela";
    }

    /// <summary>Mangón de acoplamiento: Ø50 × 30 en z = 0..30, agujero Ø20 con chavetero 6 × 2,8 (DIN 6885, cubo) hacia +y.</summary>
    static void Mangon(PartComponentDefinition cd, TransientGeometry tg)
    {
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        sk.SketchCircles.AddByCenterRadius(tg.CreatePoint2d(0, 0), 2.5);
        sk.SketchCircles.AddByCenterRadius(tg.CreatePoint2d(0, 0), 1.0);
        cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), "30 mm",
            PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation).Name = "Mangón";
        var sc = cd.Sketches.Add(cd.WorkPlanes[3]);
        sc.SketchLines.AddAsTwoPointRectangle(tg.CreatePoint2d(-0.3, 0.5), tg.CreatePoint2d(0.3, 1.28));
        var def = cd.Features.ExtrudeFeatures.CreateExtrudeDefinition(sc.Profiles.AddForSolid(), PartFeatureOperationEnum.kCutOperation);
        def.SetDistanceExtent("30 mm", PartFeatureExtentDirectionEnum.kPositiveExtentDirection);
        cd.Features.ExtrudeFeatures.Add(def).Name = "Chavetero 6 x 2,8";
    }

    /// <summary>Chaveta paralela de extremos redondeados 6 × 6 × 28 (forma A): largo en x (−14..14), ancho en y (−3..3) y alto
    /// en z (0..6).</summary>
    static void Chaveta(PartComponentDefinition cd, TransientGeometry tg)
    {
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        var l1 = sk.SketchLines.AddByTwoPoints(tg.CreatePoint2d(-1.1, -0.3), tg.CreatePoint2d(1.1, -0.3));
        var l2 = sk.SketchLines.AddByTwoPoints(tg.CreatePoint2d(-1.1, 0.3), tg.CreatePoint2d(1.1, 0.3));
        sk.SketchArcs.AddByCenterStartEndPoint(tg.CreatePoint2d(1.1, 0), l1.EndSketchPoint, l2.EndSketchPoint, true);
        sk.SketchArcs.AddByCenterStartEndPoint(tg.CreatePoint2d(-1.1, 0), l2.StartSketchPoint, l1.StartSketchPoint, true);
        cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), "6 mm",
            PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation).Name = "Chaveta";
    }

    /// <summary>Comprueba que las piezas no se pisan (análisis de interferencias de Inventor entre todas las apariciones).
    /// Los ajustes casquillo-montante y eje-casquillo son de la misma medida nominal: no cuentan como interferencia. Los
    /// tornillos M8 en los taladros roscados sí dan interferencia, la de la rosca (vástago Ø8 en una broca de Ø6,8): es la
    /// que se espera en un modelo sin la rosca modelada.</summary>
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
