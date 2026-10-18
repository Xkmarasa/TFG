using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Inventor;
using Planos.Geometria;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Evidencias de estilo de un plano para aprender el perfil de una empresa (V6), con código propio (E-069). Es el bloque
/// «estilo» de la huella sin el extractor reutilizado de 3DDescomposer, que la huella completa (--huella) sigue usando como
/// instrumento de validación del TFG. Uso: SyntheticGen --estilo &lt;carpeta&gt; [&lt;salida&gt;]; escribe
/// &lt;plano&gt;.huella.json con { plano, fecha, extractor, estilo }, que lee drawing_ai.estilo.aprender igual que una huella.
/// </summary>
public static class EstiloPlano
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Vista de la hoja: posición en la colección de vistas, si es isométrica, su rectángulo, su escala y si está
    /// sombreada.</summary>
    sealed record Vista(int Indice, bool Iso, string Tipo, Caja Caja, double Escala, bool Sombreada);

    public static void Run(Application app, string root, Action<string> log, string? outDir = null)
    {
        if (outDir != null) Directory.CreateDirectory(outDir);
        var idws = Directory.GetFiles(root, "*.idw", SearchOption.AllDirectories)
            .Where(f => !f.Contains("OldVersions") && !f.Contains("_corregido")).OrderBy(f => f).ToList();
        var n = 0;
        foreach (var idw in idws)
        {
            DrawingDocument? doc = null;
            try
            {
                doc = (DrawingDocument)app.Documents.Open(idw, false);
                var plano = Path.GetFileNameWithoutExtension(idw);
                var h = new { plano, extractor = "EstiloPlano (propio)", fecha = DateTime.Now.ToString("s"), estilo = Estilo(doc, doc.Sheets[1]) };
                var destino = outDir == null ? Path.Combine(Path.GetDirectoryName(idw)!, "estilo.json") : Path.Combine(outDir, plano + ".huella.json");
                File.WriteAllText(destino, JsonSerializer.Serialize(h, Json), new UTF8Encoding(false));
                if (++n % 20 == 0) log($"  {n}/{idws.Count}");
            }
            catch (Exception ex) { log($"  ✗ {Path.GetFileName(idw)}: {ex.Message}"); }
            finally { try { doc?.Close(true); } catch { } }
        }
        log($"Estilo: {n}/{idws.Count} planos");
    }

    static List<Vista> Vistas(Sheet sheet)
    {
        var l = new List<Vista>();
        var i = 0;
        foreach (DrawingView v in sheet.DrawingViews)
        {
            try
            {
                var tipo = "orto";
                try
                {
                    var t = v.ViewType;
                    if (t == DrawingViewTypeEnum.kDetailDrawingViewType) tipo = "detalle";
                    else if (t == DrawingViewTypeEnum.kSectionDrawingViewType) tipo = "corte";
                }
                catch { }
                var iso = tipo == "orto" && Isometrica(v);
                double escala = 0; try { escala = v.Scale; } catch { }
                var sombreada = false;
                try { sombreada = v.ViewStyle is DrawingViewStyleEnum.kShadedDrawingViewStyle or DrawingViewStyleEnum.kShadedHiddenLineDrawingViewStyle; } catch { }
                l.Add(new Vista(i, iso, iso ? "iso" : tipo, LectorHoja.CajaVista(v), escala, sombreada));
            }
            catch { }   // vista sin rectángulo legible: no cuenta, pero conserva su posición
            i++;
        }
        return l;
    }

    /// <summary>
    /// ¿Es una vista en perspectiva axonométrica (isométrica, dimétrica o trimétrica)? Por la orientación de su cámara: las
    /// seis vistas principales no lo son y las cuatro isométricas sí; en una cámara cualquiera, lo es si ningún eje domina
    /// la dirección de visión (la mayor componente no llega al triple de la segunda). Una vista así no cuenta como vecina.
    /// </summary>
    static bool Isometrica(DrawingView v)
    {
        try
        {
            var cam = v.Camera;
            try
            {
                switch (cam.ViewOrientationType)
                {
                    case ViewOrientationTypeEnum.kFrontViewOrientation: case ViewOrientationTypeEnum.kBackViewOrientation:
                    case ViewOrientationTypeEnum.kTopViewOrientation: case ViewOrientationTypeEnum.kBottomViewOrientation:
                    case ViewOrientationTypeEnum.kLeftViewOrientation: case ViewOrientationTypeEnum.kRightViewOrientation:
                        return false;
                    case ViewOrientationTypeEnum.kIsoTopLeftViewOrientation: case ViewOrientationTypeEnum.kIsoTopRightViewOrientation:
                    case ViewOrientationTypeEnum.kIsoBottomLeftViewOrientation: case ViewOrientationTypeEnum.kIsoBottomRightViewOrientation:
                        return true;
                }
            }
            catch { }
            var d = new[] { Math.Abs(cam.Target.X - cam.Eye.X), Math.Abs(cam.Target.Y - cam.Eye.Y), Math.Abs(cam.Target.Z - cam.Eye.Z) }
                .OrderByDescending(x => x).ToArray();
            return d[0] > 0 && d[0] < 3 * d[1];
        }
        catch { return false; }
    }

    /// <summary>Evidencias para aprender el perfil de estilo de quien hizo el plano (V6, E-050):
    ///  · de cada cota lineal, la orientación de su línea de cota, su vista (por los anclajes), el lado y la distancia de la
    ///    LÍNEA de cota al rectángulo de la vista (cm), y qué lados de esa vista tienen otra vista al lado;
    ///  · la orientación del texto de Ø y radios del estilo del documento;
    ///  · el texto de las notas generales y las rugosidades (con la general marcada);
    ///  · las vistas (tipo, rectángulo, escala y si están sombreadas) y el borde útil de la hoja, para la isométrica (E-077);
    ///  · los campos del cajetín con su valor (E-078), para saber cuáles rellena siempre la empresa y qué escala indica.</summary>
    public static object Estilo(DrawingDocument doc, Sheet sheet)
    {
        const double holgura = 0.1;
        var vistas = Vistas(sheet);
        bool Dentro(Vista v, (double X, double Y) p) => p.X >= v.Caja.X0 - holgura && p.X <= v.Caja.X1 + holgura &&
                                                        p.Y >= v.Caja.Y0 - holgura && p.Y <= v.Caja.Y1 + holgura;
        // Lados de cada vista con otra vista al lado: la que solapa en la otra dirección (las isométricas no cuentan).
        IEnumerable<string> Vecinas(Vista v)
        {
            foreach (var o in vistas.Where(o => o.Indice != v.Indice && !o.Iso))
            {
                var solX = Math.Min(v.Caja.X1, o.Caja.X1) - Math.Max(v.Caja.X0, o.Caja.X0) > 0;
                var solY = Math.Min(v.Caja.Y1, o.Caja.Y1) - Math.Max(v.Caja.Y0, o.Caja.Y0) > 0;
                if (solX && o.Caja.Y1 <= v.Caja.Y0) yield return "abajo";
                if (solX && o.Caja.Y0 >= v.Caja.Y1) yield return "arriba";
                if (solY && o.Caja.X1 <= v.Caja.X0) yield return "izquierda";
                if (solY && o.Caja.X0 >= v.Caja.X1) yield return "derecha";
            }
        }
        var lineales = new List<object>();
        foreach (GeneralDimension g in sheet.DrawingDimensions.GeneralDimensions)
        {
            if (g is not LinearGeneralDimension lin || vistas.Count == 0) continue;
            try
            {
                // Lectura dinámica: según la cota, Inventor no siempre devuelve la línea como LineSegment2d de la interop.
                dynamic dl = lin.DimensionLine;
                double x1 = dl.StartPoint.X, y1 = dl.StartPoint.Y, x2 = dl.EndPoint.X, y2 = dl.EndPoint.Y;
                // Horizontal o vertical con una tolerancia de 15° (tan 15° ≈ 0,27); las inclinadas no cuentan para el perfil.
                var hor = Math.Abs(y2 - y1) <= Math.Abs(x2 - x1) * 0.27;
                var ver = Math.Abs(x2 - x1) <= Math.Abs(y2 - y1) * 0.27;
                if (!hor && !ver) continue;
                // Anclajes de las auxiliares dibujadas (E-100): el punto de la intención (PointOnSheet) falla en las cotas de una
                // vista en corte, y sin ellos no se leía ninguna cota de las bridas ni de los casquillos.
                var (p1, p2) = LectorHoja.Anclajes(lin, new Planos.Geometria.Segmento(x1, y1, x2, y2));
                var pts = new[] { p1, p2 }.Where(q => q != null).Select(q => q!.Value).ToList();
                if (pts.Count == 0) continue;
                var cx = pts.Average(p => p.X); var cy = pts.Average(p => p.Y);
                double Dist(Vista v) => Math.Max(Math.Max(v.Caja.X0 - cx, cx - v.Caja.X1), 0) + Math.Max(Math.Max(v.Caja.Y0 - cy, cy - v.Caja.Y1), 0);
                var vista = vistas.OrderByDescending(v => pts.Count(p => Dentro(v, p))).ThenBy(Dist).First();
                var b = vista.Caja;
                string lado; double off;
                if (hor)
                {
                    var y = (y1 + y2) / 2;
                    (lado, off) = y > b.Y1 ? ("arriba", y - b.Y1) : y < b.Y0 ? ("abajo", b.Y0 - y) : ("dentro", 0);
                }
                else
                {
                    var x = (x1 + x2) / 2;
                    (lado, off) = x > b.X1 ? ("derecha", x - b.X1) : x < b.X0 ? ("izquierda", b.X0 - x) : ("dentro", 0);
                }
                lineales.Add(new
                {
                    orientacion = hor ? "H" : "V",
                    vista = vista.Indice,
                    tipo_vista = vista.Tipo,
                    lado,
                    distancia_cm = Math.Round(off, 3),
                    valor_mm = Math.Round(lin.ModelValue * 10, 3),
                    vecinas = Vecinas(vista).Distinct().ToArray(),
                });
            }
            catch { }
        }
        string? radial = null;
        try { radial = doc.StylesManager.ActiveStandardStyle.ActiveObjectDefaults.DiameterDimensionStyle.DiameterExternalTextOrientation.ToString(); } catch { }
        var notas = new List<string>();
        foreach (GeneralNote nt in sheet.DrawingNotes.GeneralNotes)
            try { notas.Add(nt.Text); } catch { }
        var rugosidades = new List<object>();
        foreach (SurfaceTextureSymbol st in sheet.SurfaceTextureSymbols)
            try { rugosidades.Add(new { general = st.Majority, ra = st.MaximumRoughness }); } catch { }
        double R3(double x) => Math.Round(x, 3);
        object? borde = null;
        try { var b = LectorHoja.BordeUtil(sheet); borde = new[] { R3(b.X0), R3(b.X1), R3(b.Y0), R3(b.Y1) }; } catch { }
        // Una vista sin geometría legible puede dar medidas infinitas, que no se pueden escribir en JSON (Arm_Rest, E-078).
        var vistasHoja = vistas.Where(v => double.IsFinite(v.Escala) && double.IsFinite(v.Caja.X0) && double.IsFinite(v.Caja.X1)
                                           && double.IsFinite(v.Caja.Y0) && double.IsFinite(v.Caja.Y1)).Select(v => new
        {
            indice = v.Indice, tipo = v.Tipo, escala = Math.Round(v.Escala, 6), sombreada = v.Sombreada,
            caja = new[] { R3(v.Caja.X0), R3(v.Caja.X1), R3(v.Caja.Y0), R3(v.Caja.Y1) },
        }).ToList();
        return new { lineales, texto_radial = radial, notas, rugosidades, vistas = vistasHoja, borde_util = borde, cajetin = Cajetin(sheet) };
    }

    // Campo del cajetín: propiedad del documento («Checked By»), pregunta al usuario (<Prompt>) o propiedad derivada (número
    // de hoja, escala…). La etiqueta es el texto que muestra la plantilla en el editor del cajetín.
    static readonly Regex ReCampo = new(@"<(?:Property\b[^>]*\bProperty='(?<prop>[^']+)'[^>]*|Prompt\b[^>]*|DerivedProperty\b[^>]*\bDerivedID='(?<der>\d+)'[^>]*)>(?<etiqueta>[^<]*)<",
        RegexOptions.Compiled);

    /// <summary>Campos del cajetín de la hoja: clave (la propiedad, «Prompt:etiqueta» o «Derivada:id»), etiqueta y valor
    /// mostrado. Los textos fijos de la plantilla («Designed by») no son campos.</summary>
    static List<object> Cajetin(Sheet sheet)
    {
        var l = new List<object>();
        try
        {
            var tb = sheet.TitleBlock;
            foreach (Inventor.TextBox t in tb.Definition.Sketch.TextBoxes)
            {
                try
                {
                    var m = ReCampo.Match(t.FormattedText);
                    if (!m.Success) continue;
                    var etiqueta = System.Net.WebUtility.HtmlDecode(m.Groups["etiqueta"].Value).Trim();   // «&lt;My Title&gt;»
                    var clave = m.Groups["prop"].Success ? m.Groups["prop"].Value : m.Groups["der"].Success ? "Derivada:" + m.Groups["der"].Value : "Prompt:" + etiqueta;
                    string valor; try { valor = tb.GetResultText(t) ?? ""; } catch { valor = ""; }
                    l.Add(new { campo = clave, etiqueta, valor = valor.Trim() });
                }
                catch { }
            }
        }
        catch { }   // hoja sin cajetín
        return l;
    }
}
