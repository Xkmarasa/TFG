using Inventor;

namespace InventorDrawingAutomation.Inventor;

// Tipos compartidos entre la DETECCIÓN de clústeres densos (PartDrawingBuilder) y su MIGRACIÓN a
// vistas de detalle (DetailDimensionMigrator) — extraídos de PartDrawingBuilder en la 32ª tanda
// (refactor pedido por el usuario: repartir responsabilidades para acotar los bugs de migración).

/// <summary>Una cota radial (recuperada o añadida) con su geometría resuelta para el abanico y la
/// migración a detalle. <paramref name="SourceEdgeKey"/> es el <c>TransientKey</c> de la arista
/// del modelo que dibuja su círculo en la vista padre — permite reencontrar EXACTAMENTE la misma
/// arista en el detalle (32ª tanda), en vez de emparejar por valor de radio (que confunde dos
/// agujeros del mismo tamaño). Null si la curva no exponía <c>ModelGeometry</c> (silueta).</summary>
internal sealed record RadialFanEntry(
    GeneralDimension Dim, double RadiusCm, DrawingView View,
    (double X, double Y) Center, (double X, double Y) Anchor, int? SourceEdgeKey = null);

/// <summary>Una cota angular con su vértice real resuelto, para la detección/migración de clústeres.</summary>
internal sealed record AngularDetailEntry(
    GeneralDimension Dim, DrawingView View, (double X, double Y) Vertex, double ValueDeg);

/// <summary>Una cota lineal CORTA con sus dos anclajes reales resueltos — candidata a migrar entera
/// a una vista de detalle (mejora nº2 de la 24ª tanda: la vista principal conserva solo las
/// dimensiones generales; la información de fabricación local — ranuras, chaflanes, patrones de
/// taladros, pequeñas distancias — se concentra en el detalle).</summary>
internal sealed record LinearDetailEntry(
    GeneralDimension Dim, DrawingView View,
    (double X, double Y) Anchor1, (double X, double Y) Anchor2,
    double ValueCm, DimensionTypeEnum DimType);

/// <summary>Un clúster geométrico denso de cotas LOCALES dentro de una vista — material de una
/// vista de detalle propia. Los clústeres se extraen disjuntos (cada cota pertenece como mucho a
/// uno) y nunca mezclan zonas alejadas: todos sus puntos caben en un vecindario.</summary>
internal sealed record DenseCluster(
    DrawingView View,
    List<RadialFanEntry> Radials,
    List<AngularDetailEntry> Angulars,
    List<LinearDetailEntry> Linears,
    double Scale)
{
    public int Count => Radials.Count + Angulars.Count + Linears.Count;
}

/// <summary>Las tres familias de cotas locales de la hoja, resueltas UNA vez por vuelta de la
/// escalada (49ª tanda, plan v3 punto 2) y compartidas entre la detección de clústeres y la
/// creación de cada detalle — cada resolución re-escaneaba las curvas COM de las vistas y la
/// geometría de cada cota. Filtrar por vista + frescura, no re-resolver.</summary>
internal sealed record DetailEntrySet(
    List<RadialFanEntry> Radials,
    List<AngularDetailEntry> Angulars,
    List<LinearDetailEntry> Linears);
