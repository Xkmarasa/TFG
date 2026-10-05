using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Snapshot;

// ─────────────────────────────────────────────────────────────────────────────
//  Modelo interno de dominio de UNA hoja de plano (Fase B del PLAN_REFACTOR, 33ª
//  tanda). Structs C# inmutables, SIN dependencia de Inventor: capturan de una sola
//  pasada COM (ver SnapshotReader en la capa Inventor) lo que hoy el pipeline vuelve a
//  preguntarle a Inventor una y otra vez (cajas de vista, valores de cota, curvas,
//  borde/cajetín). Con el snapshot, la lógica de layout/QA/detección puede operar en
//  memoria y volverse testeable sin abrir Inventor, y se reducen los cruces COM del
//  "medio de escalada" (ver Fase E).
//
//  UNIDADES: centímetros en TODO (unidades nativas de la API de Inventor y del resto
//  del proyecto — LayoutBox, EffectiveModelValue, radios, todo en cm). El plan escribió
//  "ValueMm" de forma laxa; usar cm evita conversiones en cada frontera y los bugs que
//  traen. Los ángulos, en radianes (como los devuelve Inventor).
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Punto en la hoja (cm), sin COM. Distinto del <c>Point2d</c> COM de Inventor.</summary>
public readonly record struct Point2D(double X, double Y);

public enum ViewKind
{
    /// <summary>Vista base/proyectada ortogonal (Frontal, Lateral, Superior, Trasera).</summary>
    Ortho,
    /// <summary>Desarrollo (flat pattern) de una chapa.</summary>
    Flat,
    /// <summary>Vista de detalle ampliada (valla circular).</summary>
    Detail,
    /// <summary>Vista isométrica / auxiliar no acotable.</summary>
    Iso,
    /// <summary>Vista de sección (corte A-A…), tipificada por COM real (C2/E7). Se persiste por
    /// NOMBRE en los JSON (JsonStringEnumConverter): añadirla no altera ficheros anteriores.</summary>
    Section,
    /// <summary>Cualquier otro tipo no clasificado.</summary>
    Other,
}

public enum DimensionKind { Linear, Radius, Diameter, Angular, Other }

public enum CurveKind { Line, Circle, Arc, Other }

/// <summary>
/// Una curva visible de una vista, con lo que el pipeline necesita de ella: su tipo, sus puntos
/// (inicio, fin, medio, centro — cada uno null si la API no lo expone: un círculo completo no
/// tiene inicio/fin, una recta no tiene centro), su radio de MODELO si es circular, si es un
/// círculo completo y la identidad de la arista (<c>Edge.TransientKey</c>) — la clave para
/// emparejar la misma arista entre vista padre y detalle sin confundir dos agujeros del mismo
/// radio. Los cuatro puntos son NULLABLES a propósito: los usa la construcción de obstáculos, que
/// distingue "no hay punto" de "(0,0)". El radio EN PAPEL (para los obstáculos) se calcula como la
/// distancia centro→punto de la curva, no con <see cref="RadiusCm"/> (que es de modelo).
/// </summary>
public sealed record CurveInfo(
    CurveKind Kind,
    Point2D? Start,
    Point2D? End,
    Point2D? Mid,
    Point2D? Center,
    double? RadiusCm,
    bool IsFullCircle,
    int? EdgeKey);

/// <summary>
/// Una cota ya colocada en la hoja: su tipo, su valor EFECTIVO (corregido por override si lo
/// hubo; cm para lineal/radio/diámetro, RADIANES para angulares — tal cual lo devuelve la API,
/// sin conversiones), la caja de su texto (null si el objeto COM está roto),
/// el origen de su texto, sus anclajes en hoja y a qué vista pertenece (índice en
/// <see cref="SheetSnapshot.Views"/>, −1 si no se pudo atribuir).
/// </summary>
public sealed record DimensionInfo(
    DimensionKind Kind,
    double Value,
    LayoutBox? TextBox,
    Point2D TextOrigin,
    IReadOnlyList<Point2D> Anchors,
    int OwnerViewIndex,
    // Texto VISIBLE de la cota (87ª, hueco nº1 de la auditoría del plan delineante virtual):
    // permite clasificar semánticamente las cotas de un plano del DELINEANTE (tolerancia/rosca)
    // igual que las generadas. Null = ilegible o snapshot anterior — jamás "".
    string? Text = null);

/// <summary>
/// Una vista de la hoja: su índice estable en el snapshot, su nombre, su clasificación, su
/// rectángulo envolvente en hoja (cm), su escala y sus curvas visibles.
/// </summary>
/// <param name="Orientation">🧭 99ª (paso 1 del plan): la ORIENTACIÓN de la cámara — canónica
/// («Front», «Top», «Right»…) o, para cámaras proyectadas sin enum, el eje dominante de mirada
/// («X+», «Z-», …). `null` = ilegible o snapshot anterior. Es el dato que faltaba para comparar
/// COMPOSICIONES y no solo recuentos: el eje `vistas` del comparador daba 100 % con Lateral y
/// Superior INTERCAMBIADAS (medido en Fijacion 80, A/B de taladros de la 98ª) porque los
/// `.decisions.json` solo guardaban cuántas vistas, no cuáles.</param>
public sealed record ViewInfo(
    int Index,
    string Name,
    ViewKind Kind,
    LayoutBox Bounds,
    double Scale,
    IReadOnlyList<CurveInfo> Curves,
    string? Orientation = null);

/// <summary>Tipo de tabla de la hoja (92ª-ter, D7): el vocabulario de lo que una tabla ES.</summary>
public enum TableKind
{
    /// <summary>Lista de piezas / BOM (globos del conjunto o despiece).</summary>
    PartsList,
    /// <summary>Tabla de revisiones.</summary>
    Revision,
    /// <summary>Tabla de taladros.</summary>
    Hole,
    /// <summary>Tabla de plegados de chapa.</summary>
    Bend,
    /// <summary>Tabla general/personalizada (banda de información, lista de cortes…).</summary>
    Custom,
}

/// <summary>
/// UNA tabla de la hoja con lo que hace falta para aprender de ella (92ª-ter, D7): qué tipo es,
/// dónde está (caja en cm) y QUÉ INFORMACIÓN detalla (títulos de sus columnas + nº de filas).
/// Los títulos son el «con qué información está detallada» que pide el conocimiento: sin ellos
/// una tabla es solo un rectángulo.
/// </summary>
public sealed record TableInfo(
    TableKind Kind,
    LayoutBox Box,
    IReadOnlyList<string> Columns,
    int RowCount,
    string? Title = null);

/// <summary>
/// Geometría de la hoja independiente de vistas y cotas: borde, cajetín y cajas de las tablas
/// (banda de información de pieza, BOM…). Cualquiera puede venir null si la plantilla no lo expone.
/// <para><see cref="Tables"/> (92ª-ter) es la versión RICA de <see cref="TableBoxes"/> — tipo,
/// columnas y filas, no solo el rectángulo. Opcional: los snapshots anteriores no la llevan y
/// todo el código que solo necesita ocupar espacio sigue usando <see cref="TableBoxes"/>.</para>
/// <para><see cref="BalloonCount"/> (92ª-nonies, D7b) es la señal que separa DESPIECE de conjunto
/// acotado — identificar con globos vs posicionar con cotas. <b>Nullable a propósito</b>: null =
/// no leído (snapshot anterior o colección que no responde), 0 = leído y no hay. Confundirlos
/// haría que el clasificador de nivel afirmara un «no hay globos» que nadie ha medido.</para>
/// </summary>
public sealed record SheetInfo(
    LayoutBox? Border,
    LayoutBox? TitleBlock,
    IReadOnlyList<LayoutBox> TableBoxes,
    IReadOnlyList<TableInfo>? Tables = null,
    int? BalloonCount = null);

/// <summary>
/// Fotografía completa de UNA hoja en un instante — la unidad que produce el
/// <c>SnapshotReader</c> (capa Inventor) de una pasada y sobre la que puede razonar la lógica de
/// dominio sin volver a tocar COM. Inmutable: si la hoja cambia (se crea una vista, se mueve una
/// cota), se toma un snapshot nuevo.
/// </summary>
public sealed record SheetSnapshot(
    SheetInfo Sheet,
    IReadOnlyList<ViewInfo> Views,
    IReadOnlyList<DimensionInfo> Dimensions);
