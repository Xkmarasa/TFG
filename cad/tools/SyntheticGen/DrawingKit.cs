using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>Una curva de la vista con su geometría 2D en coordenadas de HOJA (cm).</summary>
public sealed class Seg
{
    public required DrawingCurve Curve { get; init; }
    public required string Kind { get; init; }          // "line" | "arc" | "circle" | "other"
    public double X1, Y1, X2, Y2;                         // extremos (línea/arco)
    public double Cx, Cy, R;                              // centro y radio (arco/círculo)
    public bool IsVertical(double tol = 1e-3) => Kind == "line" && Math.Abs(X1 - X2) < tol;
    public bool IsHorizontal(double tol = 1e-3) => Kind == "line" && Math.Abs(Y1 - Y2) < tol;
    public double Length => Math.Sqrt((X2 - X1) * (X2 - X1) + (Y2 - Y1) * (Y2 - Y1));
    public double MinX => Math.Min(X1, X2); public double MaxX => Math.Max(X1, X2);
    public double MinY => Math.Min(Y1, Y2); public double MaxY => Math.Max(Y1, Y2);
}

/// <summary>Registro de una cota creada: qué es, a qué feature 3D pertenece y con qué regla/norma se decidió.
/// Es el enlace N1 (construcción) cota ↔ feature que el riesgo R6 no puede obtener de planos humanos.</summary>
public sealed record DimRecord(
    string Id, string Tipo, string Vista, double ValorEsperadoMm, double? ValorMedidoMm,
    string Texto, string Feature, string Regla, string Norma, bool Ok,
    double? TextoX = null, double? TextoY = null)            // posición del texto en la HOJA (cm)
{
    // Se completan al cerrar el plano (Anotaciones.Completar):
    public string? Prioridad { get; set; }                   // P0 funcional · P1 fabricación · P2 inspección · P3 informativa
    public string? FuenteRegla { get; set; }                 // de dónde sale la regla (especificación §91)
    public string? VistaHoja { get; set; }                   // nombre de la vista de Inventor a la que pertenece por posición
    public double? RelX { get; set; }                        // posición relativa a la caja de su vista (0..1 dentro; <0 ó >1 fuera)
    public double? RelY { get; set; }
    public string? Zona { get; set; }                        // superior/inferior/izquierda/derecha/interior (especificación §10)
    public double? DistVistaMm { get; set; }                 // distancia del texto al borde de su vista (mm de papel)

    // Trazabilidad de la capa de intención (v1.0, especificación §82–85). Null en las familias aún no migradas.
    public string? Estado { get; set; }                      // Candidata → Aceptada → Colocada → Validada · Rechazada
    public string? Motivo { get; set; }                      // por qué esa vista / alternativa / rechazo
    public string? Grupo { get; set; }                       // serie de cotas en paralelo
    public int? Fila { get; set; }                           // capa dentro de la serie (0 = la más cercana)
    public string? Lado { get; set; }                        // lado inicial decidido por el Colocador (§10)
    public double? MovidaMm { get; set; }                    // desplazamiento aplicado por el optimizador global (mm de papel)

    [System.Text.Json.Serialization.JsonIgnore] public GeneralDimension? Dim { get; set; }
}

public sealed class DrawingKit
{
    public readonly Application App; public readonly DrawingDocument Doc; public readonly Sheet Sheet;
    public readonly List<DimRecord> Records = new();
    // Capa de intención (v1.0): lo que se decidió antes de crear nada y el resultado de colocación y QA.
    public List<DimensionIntent>? Intenciones;
    public List<VistaPlan>? PlanVistas;
    public Pipeline.ResumenColocacion? Colocacion;
    public Pipeline.ResumenCalidad? Calidad;
    public Pipeline.ResumenCalidad? Control;   // control propio del producto (E-069)
    public VistaIsometrica.Resultado? Isometrica;   // isométrica del perfil de estilo (E-077)
    /// <summary>Símbolos de rugosidad con la arista a la que se aplican: si al final una línea de cota los atraviesa, se
    /// rehacen en otro punto de la misma arista (E-090).</summary>
    public readonly List<SimboloRugosidad> Simbolos = new();
    public sealed record SimboloRugosidad(string Id, SurfaceTextureSymbol Simbolo, Seg Arista, bool SobreSuperficie, double Tx, double Ty, string Texto);
    readonly Action<string> _log;

    public DrawingKit(Application app, Action<string> log)
    {
        App = app; _log = log;
        Doc = (DrawingDocument)app.Documents.Add(DocumentTypeEnum.kDrawingDocumentObject, Opciones.Perfil.Plantilla ?? Plantilla(app, DocumentTypeEnum.kDrawingDocumentObject), false);
        Sheet = Doc.Sheets[1];
        ConfigureStyles();
    }

    /// <summary>Cotas sin ceros decimales sobrantes (80 y no 80,00; R0,5 y no R0,50): práctica ISO 129-1.</summary>
    void ConfigureStyles()
    {
        try
        {
            var def = Doc.StylesManager.ActiveStandardStyle.ActiveObjectDefaults;
            foreach (var st in new[] { def.LinearDimensionStyle, def.RadialDimensionStyle, def.DiameterDimensionStyle, def.AngularDimensionStyle }.Distinct())
            {
                st.TrailingZeroDisplay = false;
                st.AngularTrailingZeroDisplay = false;
                st.ToleranceTrailingZeroDisplay = false;
            }
            // Texto de Ø y radios HORIZONTAL, en línea con la directriz (no inclinado a lo largo de ella). Es legible sin
            // girar el plano y, sobre todo, Inventor da su caja exacta: con el texto inclinado la caja alineada con los ejes
            // era mucho mayor que el texto y la regla R-G3 (ningún número sobre líneas) se medía mal (D2, 2026-10-06).
            // Es una decisión de estilo (nivel C): el perfil de la empresa puede pedir el texto alineado con la directriz,
            // y entonces el Medidor usa la caja orientada.
            var orientacion = Opciones.Perfil.TextoRadialHorizontal
                ? DimensionTextOrientationEnum.kInlineHorizontalDimensionText
                : DimensionTextOrientationEnum.kInlineAlignedDimensionText;
            var radial = def.DiameterDimensionStyle;
            radial.DiameterExternalTextOrientation = orientacion;
            def.RadialDimensionStyle.RadialTextOrientation = orientacion;
        }
        catch (Exception ex) { _log($"    ✗ estilos: {ex.Message}"); }
    }

    /// <summary>Ajuste ISO mostrado solo como símbolo (Ø17 h6), sin límites numéricos.</summary>
    public void FitOnly(GeneralDimension dim, string shaftFit)
    {
        try { dim.Tolerance.SetToFits(ToleranceTypeEnum.kLimitsFitsShowTolerance, "", shaftFit); dim.TolerancePrecision = 3; }
        catch (Exception ex) { _log($"    ✗ ajuste {shaftFit}: {ex.Message}"); }
    }

    public Point2d P(double x, double y) => App.TransientGeometry.CreatePoint2d(x, y);

    /// <summary>Etapa 1 de la migración: fija las intenciones de la familia antes de crear nada y las asigna a vistas.
    /// Desde aquí, el builder solo puede crear las cotas cuya intención esté aceptada (<see cref="Acepta"/>).
    /// Etapa 2 (D1): con <paramref name="norma"/>, el <see cref="Colocador"/> decide además el lado, la fila y la distancia
    /// de cada serie según el perfil de estilo, y el builder los lee de la intención (<see cref="Intencion"/>).</summary>
    public void Preparar(List<DimensionIntent> intents, string vistaPrincipal, NormaDibujo? norma = null,
        IReadOnlyDictionary<string, IReadOnlyCollection<Lado>>? ocupados = null)
    {
        Intenciones = intents;
        PlanVistas = IntencionesFamilias.PlanVistas(intents, vistaPrincipal, ocupados);
        AsignadorVistas.Asignar(intents, PlanVistas);
        foreach (var it in intents.Where(i => i.Estado == EstadoIntencion.Rechazada)) _log($"    · {it.Id} rechazada: {it.Motivo}");
        if (norma != null) Colocador.Colocar(intents, PlanVistas, norma);
    }

    /// <summary>Intención de una cota por su id (null si no existe).</summary>
    public DimensionIntent? Intencion(string id) => Intenciones?.FirstOrDefault(i => i.Id == id);

    /// <summary>¿Puede crearse la cota <paramref name="id"/>? Solo si su intención está aceptada. Una cota sin intención
    /// se crea pero se avisa: es un hueco de la capa de intención (la prueba de equivalencia debe impedirlo).</summary>
    public bool Acepta(string id)
    {
        if (Intenciones == null) return true;
        var it = Intenciones.FirstOrDefault(i => i.Id == id);
        if (it == null) { _log($"    ⚠ {id}: cota sin intención"); return true; }
        if (it.Estado == EstadoIntencion.Aceptada) return true;
        _log($"    · {id} no se crea: {it.Motivo}");
        return false;
    }

    void Colocada(string id, string vista)
    {
        var it = Intenciones?.FirstOrDefault(i => i.Id == id);
        if (it is { Estado: EstadoIntencion.Aceptada }) it.Pasar(EstadoIntencion.Colocada, $"creada en «{vista}»");
    }

    /// <summary>Todas las curvas visibles de una vista, con su geometría 2D en hoja.</summary>
    public List<Seg> Curves(DrawingView v)
    {
        var list = new List<Seg>();
        foreach (DrawingCurve c in v.get_DrawingCurves(Type.Missing))
        {
            foreach (DrawingCurveSegment sg in c.Segments)
            {
                dynamic g = sg.Geometry;
                switch (sg.GeometryType)
                {
                    case Curve2dTypeEnum.kLineSegmentCurve2d:
                        list.Add(new Seg { Curve = c, Kind = "line", X1 = g.StartPoint.X, Y1 = g.StartPoint.Y, X2 = g.EndPoint.X, Y2 = g.EndPoint.Y });
                        break;
                    case Curve2dTypeEnum.kCircularArcCurve2d:
                        list.Add(new Seg { Curve = c, Kind = "arc", X1 = g.StartPoint.X, Y1 = g.StartPoint.Y, X2 = g.EndPoint.X, Y2 = g.EndPoint.Y, Cx = g.Center.X, Cy = g.Center.Y, R = g.Radius });
                        break;
                    case Curve2dTypeEnum.kCircleCurve2d:
                        list.Add(new Seg { Curve = c, Kind = "circle", Cx = g.Center.X, Cy = g.Center.Y, R = g.Radius });
                        break;
                    default:
                        var o = new Seg { Curve = c, Kind = "other" };
                        try { var a = sg.StartPoint; var b = sg.EndPoint; o.X1 = a.X; o.Y1 = a.Y; o.X2 = b.X; o.Y2 = b.Y; } catch { }
                        list.Add(o);
                        break;
                }
                break; // un segmento basta para clasificar la curva
            }
        }
        return list;
    }

    public GeometryIntent Intent(Seg s, object? point = null) =>
        point is null ? Sheet.CreateGeometryIntent(s.Curve, Type.Missing) : Sheet.CreateGeometryIntent(s.Curve, point);

    /// <summary>Cota lineal entre dos intenciones; registra valor esperado vs medido (cm→mm) para auto-validar.</summary>
    public GeneralDimension? Linear(string id, string vista, Point2d text, GeometryIntent a, GeometryIntent b,
        DimensionTypeEnum type, double esperadoMm, string feature, string regla, string norma, string? prefijo = null)
    {
        if (!Acepta(id)) return null;
        try
        {
            var dim = (GeneralDimension)Sheet.DrawingDimensions.GeneralDimensions.AddLinear(text, a, b, type);
            if (prefijo != null) dim.Text.FormattedText = prefijo + "<DimensionValue/>";
            return Register(dim, id, "lineal", vista, esperadoMm, feature, regla, norma);
        }
        catch (Exception ex)
        {
            _log($"    ✗ {id}: {ex.Message}");
            Records.Add(new DimRecord(id, "lineal", vista, esperadoMm, null, "", feature, regla, norma, false));
            return null;
        }
    }

    public GeneralDimension? Radius(string id, string vista, Point2d text, Seg arc, double esperadoMm, string feature, string regla, string norma)
    {
        if (!Acepta(id)) return null;
        try
        {
            var dim = (GeneralDimension)Sheet.DrawingDimensions.GeneralDimensions.AddRadius(text, Intent(arc));
            return Register(dim, id, "radio", vista, esperadoMm, feature, regla, norma);
        }
        catch (Exception ex)
        {
            _log($"    ✗ {id}: {ex.Message}");
            Records.Add(new DimRecord(id, "radio", vista, esperadoMm, null, "", feature, regla, norma, false));
            return null;
        }
    }

    public GeneralDimension? Diameter(string id, string vista, Point2d text, Seg circle, double esperadoMm, string feature, string regla, string norma)
    {
        if (!Acepta(id)) return null;
        try
        {
            var dim = (GeneralDimension)Sheet.DrawingDimensions.GeneralDimensions.AddDiameter(text, Intent(circle));
            return Register(dim, id, "diametro", vista, esperadoMm, feature, regla, norma);
        }
        catch (Exception ex)
        {
            _log($"    ✗ {id}: {ex.Message}");
            Records.Add(new DimRecord(id, "diametro", vista, esperadoMm, null, "", feature, regla, norma, false));
            return null;
        }
    }

    /// <summary>Registra una cota creada fuera de los métodos del kit (p. ej. sobre una línea de centros).</summary>
    public GeneralDimension Register(GeneralDimension dim, string id, string tipo, string vista, double esperadoMm, string feature, string regla, string norma)
    {
        double? medido = null; string texto = "";
        try { medido = Math.Round(Mm((double)dim.ModelValue), 3); } catch { }
        try { texto = dim.Text.Text; } catch { }
        var ok = medido is double m && Math.Abs(m - esperadoMm) < 0.01;
        if (!ok) _log($"    ⚠ {id}: esperado {esperadoMm} mm, medido {medido?.ToString() ?? "?"} mm");
        double? tx = null, ty = null;
        try { var o = dim.Text.Origin; tx = o.X; ty = o.Y; } catch { }
        Records.Add(new DimRecord(id, tipo, vista, esperadoMm, medido, texto, feature, regla, norma, ok, tx, ty) { Dim = dim });
        Colocada(id, vista);
        return dim;
    }

    /// <summary>Nota general del plano (esquina inferior izquierda, fuera del cajetín). La clase de tolerancia general sale
    /// del perfil de estilo.</summary>
    /// <summary>
    /// Baja la etiqueta de la vista («A-A») hasta que su borde superior quede por debajo de <paramref name="yMin"/> (V3,
    /// E-098). Cuando el perfil pide las series horizontales debajo de una vista que lleva su etiqueta debajo, la etiqueta
    /// pasa por debajo de la última fila, como la pondría un delineante; si no, la pisan las líneas de cota.
    /// </summary>
    public void BajarEtiqueta(DrawingView v, double yMin)
    {
        try
        {
            var et = v.Label; var rb = et.RangeBox;
            var dy = yMin - 0.3 - rb.MaxPoint.Y;
            if (dy >= 0) return;
            var p = et.Position;
            et.Position = App.TransientGeometry.CreatePoint2d(p.X, p.Y + dy);
        }
        catch (Exception ex) { _log($"    ✗ etiqueta de la vista {v.Name}: {ex.Message}"); }
    }

    /// <summary>Nota general. «SINTÉTICO» solo en las piezas del generador: el plano de una pieza leída (la de un cliente)
    /// dice que sale de su modelo (E-117).</summary>
    public void NotaGeneral(double escala, string id) =>
        Note(2.5, 4.2, $"Cotas en mm. Escala {EscalaTexto(escala)}. Tolerancias generales {Opciones.Perfil.ToleranciaGeneral}.\n" +
                       (PlanoPieza.EsSintetico(id)
                           ? $"Plano SINTÉTICO generado automáticamente ({id}) — pendiente de verificación."
                           : $"Plano generado automáticamente a partir del modelo, pendiente de verificación.\n({id})"));

    /// <summary>Nota de texto libre en la hoja (cm).</summary>
    public GeneralNote? Note(double x, double y, string text)
    {
        try { return Sheet.DrawingNotes.GeneralNotes.AddFitted(P(x, y), text); }
        catch (Exception ex) { _log($"    ✗ nota: {ex.Message}"); return null; }
    }

    /// <summary>Nota con directriz (chaflanes, etc.). La flecha apunta a la curva indicada.</summary>
    public bool Leader(string id, string vista, Seg target, double tx, double ty, string text, double esperadoMm, string feature, string regla, string norma)
    {
        if (!Acepta(id)) return false;
        try
        {
            var pts = App.TransientObjects.CreateObjectCollection();
            pts.Add(P(tx, ty));
            var mx = target.Kind == "line" ? (target.X1 + target.X2) / 2 : target.Cx;
            var my = target.Kind == "line" ? (target.Y1 + target.Y2) / 2 : target.Cy;
            pts.Add(Sheet.CreateGeometryIntent(target.Curve, P(mx, my)));
            Sheet.DrawingNotes.LeaderNotes.Add(pts, text);
            Records.Add(new DimRecord(id, "nota", vista, esperadoMm, esperadoMm, text, feature, regla, norma, true, tx, ty));
            Colocada(id, vista);
            return true;
        }
        catch (Exception ex)
        {
            _log($"    ✗ {id}: {ex.Message}");
            Records.Add(new DimRecord(id, "nota", vista, esperadoMm, null, text, feature, regla, norma, false));
            return false;
        }
    }

    /// <summary>
    /// Vista en corte: línea de corte entre dos puntos de HOJA sobre la vista padre y vista colocada en 'pos'.
    /// Devuelve null si Inventor la rechaza (el llamador decide la alternativa).
    /// </summary>
    public DrawingView? Section(DrawingView parent, Point2d a, Point2d b, Point2d pos, string label)
    {
        try
        {
            var sk = parent.Sketches.Add();
            sk.Edit();
            sk.SketchLines.AddByTwoPoints(parent.SheetToDrawingViewSpace(a), parent.SheetToDrawingViewSpace(b));
            sk.ExitEdit();
            var sv = (DrawingView)Sheet.DrawingViews.AddSectionView(parent, sk, pos, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle,
                Type.Missing, true, label, false, true, Type.Missing);
            // Inventor alinea el corte con su vista padre (puede quedar encima): se rompe la alineación y se recoloca.
            try { sv.Aligned = false; } catch (Exception ex) { _log($"    · corte {label}: no se pudo desalinear ({ex.Message})"); }
            sv.Position = pos;
            // Letras de la línea de corte: solo la letra (ISO 128-50). La plantilla añade la hoja y la zona («A / .C2»),
            // que en una sola hoja no aporta y ensucia la vista padre (E-115).
            try { var an = sv.ViewAnnotation; an.FormattedText = label; try { an.SecondFormattedText = label; } catch { } }
            catch (Exception ex) { _log($"    · corte {label}: no se pudo simplificar la letra de la línea de corte ({ex.Message})"); }
            try
            {
                sv.Label.FormattedText = $"{label}-{label}";
                // Designación DEBAJO del corte (ISO 128 admite encima o debajo) para no chocar con las cotas superiores.
                sv.Label.Position = App.TransientGeometry.CreatePoint2d(sv.Center.X, sv.Center.Y - sv.Height / 2 - 0.6);
            }
            catch { }
            return sv;
        }
        catch (Exception ex) { _log($"    ✗ corte {label}: {ex.Message}"); return null; }
    }

    const string N1302 = "UNE-EN ISO 1302";

    /// <summary>
    /// Símbolo de rugosidad (arranque de viruta obligatorio) con directriz a la curva indicada, texto «Ra x».
    /// </summary>
    public static LayDirectionTypeEnum SinDireccion = (LayDirectionTypeEnum)0;

    public void Rugosidad(string id, string vista, Seg target, double tx, double ty, double ra, string feature, string regla, bool sobreSuperficie = false)
    {
        if (!Acepta(id)) return;
        var txt = $"Ra {ra.ToString("0.0##", System.Globalization.CultureInfo.GetCultureInfo("es-ES"))}";
        try
        {
            var (simbolo, my) = CrearRugosidad(target, tx, ty, txt, sobreSuperficie);
            Simbolos.Add(new SimboloRugosidad(id, simbolo, target, sobreSuperficie, tx, ty, txt));
            Records.Add(new DimRecord(id, "rugosidad", vista, ra, ra, txt, feature, regla, N1302, true, tx, sobreSuperficie ? my : ty));
            Colocada(id, vista);
        }
        catch (Exception ex)
        {
            _log($"    ✗ {id}: {ex.Message}");
            Records.Add(new DimRecord(id, "rugosidad", vista, ra, null, txt, feature, regla, N1302, false));
        }
    }

    /// <summary>Crea el símbolo sobre la arista: sobre la propia superficie en el punto <paramref name="tx"/> o con directriz
    /// desde (<paramref name="tx"/>, <paramref name="ty"/>). Devuelve el símbolo y la Y del punto de la arista.</summary>
    internal (SurfaceTextureSymbol Simbolo, double My) CrearRugosidad(Seg target, double tx, double ty, string txt, bool sobreSuperficie)
    {
        var pts = App.TransientObjects.CreateObjectCollection();
        double mx, my;
        if (target.Kind == "line") { mx = (target.X1 + target.X2) / 2; my = (target.Y1 + target.Y2) / 2; }
        else
        {
            // Punto de la circunferencia orientado hacia el símbolo: la directriz no cruza la pieza.
            var a = Math.Atan2(ty - target.Cy, tx - target.Cx);
            mx = target.Cx + target.R * Math.Cos(a); my = target.Cy + target.R * Math.Sin(a);
        }
        if (sobreSuperficie) mx = tx; else pts.Add(P(tx, ty));
        pts.Add(Sheet.CreateGeometryIntent(target.Curve, P(mx, my)));
        var s = Sheet.SurfaceTextureSymbols.Add(pts, SurfaceTextureTypeEnum.kMaterialRemovalRequiredSurfaceType, false, false, false,
            txt, "", "", "", "", "", SinDireccion, "", "", "", Type.Missing, Type.Missing);
        return (s, my);
    }

    /// <summary>Rugosidad general del plano (símbolo «mayoritario» junto a la nota general).</summary>
    public void RugosidadGeneral(double x, double y, double ra)
    {
        var txt = $"Ra {ra.ToString("0.0##", System.Globalization.CultureInfo.GetCultureInfo("es-ES"))}";
        try
        {
            var pts = App.TransientObjects.CreateObjectCollection();
            pts.Add(P(x, y));
            Sheet.SurfaceTextureSymbols.Add(pts, SurfaceTextureTypeEnum.kMaterialRemovalRequiredSurfaceType, false, true, false,
                txt, "", "", "", "", "", SinDireccion, "", "", "", Type.Missing, Type.Missing);
            Records.Add(new DimRecord("RG", "rugosidad", "general", ra, ra, txt + " (general)", "resto de superficies",
                "R-G1 rugosidad general del plano (símbolo mayoritario)", N1302, true, x, y));
            Colocada("RG", "general");
        }
        catch (Exception ex) { _log($"    ✗ RG: {ex.Message}"); }
    }

    /// <summary>Prefijo "N× " de elementos repetidos (vacío si N = 1).</summary>
    public static string Veces(int n) => n > 1 ? $"{n}× " : "";

    /// <summary>Escala normalizada (UNE-EN ISO 5455) más grande con la que la pieza cabe en la zona útil.</summary>
    public static double EscalaIso(double anchoMm, double altoMm, double maxAnchoMm, double maxAltoMm)
    {
        foreach (var s in new[] { 5.0, 2.0, 1.0, 0.5, 0.2, 0.1 })
            if (anchoMm * s <= maxAnchoMm && altoMm * s <= maxAltoMm) return s;
        return 0.1;
    }

    public static string EscalaTexto(double s) => s >= 1 ? $"{s:0}:1" : $"1:{1 / s:0}";

    public void SetProps(PartDocument part, string partNumber, string title, string description)
    {
        var dt = part.PropertySets["Design Tracking Properties"];
        dt["Part Number"].Value = partNumber;
        dt["Description"].Value = description;
        dt["Designer"].Value = "SyntheticGen (TFG UPV)";
        part.PropertySets["Inventor Summary Information"]["Title"].Value = title;
        part.PropertySets["Inventor Summary Information"]["Author"].Value = "SyntheticGen";
    }

    /// <summary>Caracteres que caben en el campo del número del cajetín de la plantilla (E-115, E-117).</summary>
    public const int MaxNumeroCajetin = 22;

    public void SaveAndPdf(string idwPath, string pdfPath, string? partNumber = null, string? title = null)
    {
        // Un número más largo se sale del cajetín (el de una pieza leída con nombre largo, E-117): se recorta.
        if (partNumber is { Length: > MaxNumeroCajetin }) partNumber = partNumber[..MaxNumeroCajetin].TrimEnd('-', ' ');
        if (partNumber != null)
        {
            try
            {
                Doc.PropertySets["Design Tracking Properties"]["Part Number"].Value = partNumber;
                Doc.PropertySets["Inventor Summary Information"]["Title"].Value = title ?? partNumber;
                Doc.PropertySets["Design Tracking Properties"]["Designer"].Value = "SyntheticGen (TFG UPV)";
            }
            catch (Exception ex) { _log($"    ✗ iProperties: {ex.Message}"); }
        }
        Doc.SaveAs(idwPath, false);
        var pdf = (TranslatorAddIn)App.ApplicationAddIns.get_ItemById("{0AC6FD96-2F4D-42CE-8BE0-8AEA580399E4}");
        var ctx = App.TransientObjects.CreateTranslationContext(); ctx.Type = IOMechanismEnum.kFileBrowseIOMechanism;
        var opts = App.TransientObjects.CreateNameValueMap();
        var medium = App.TransientObjects.CreateDataMedium(); medium.FileName = pdfPath;
        pdf.SaveCopyAs(Doc, ctx, opts, medium);
    }
}
