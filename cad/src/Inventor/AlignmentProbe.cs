using System.Text;
using Inventor;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// ALIGN-A0 (PLAN_ALIGNMENT_ENGINE, fase innegociable) — MINIPROYECTO COM, no producción.
///
/// La pregunta que decide el diseño entero del Alignment Engine: en las cotas MANUALES del
/// delineante (las de los 227, no las que genera el motor), ¿existe el puente al MODELO?
/// Se mide en tres eslabones, cada uno con su recuento, porque cada uno puede romperse solo:
///
///   1. cota → <c>GeometryIntent</c>            (¿la cota declara a qué se engancha?)
///   2. intent → <c>DrawingCurve</c>            (¿ese enganche es geometría de vista, o un punto suelto?)
///   3. curva → <c>ModelGeometry</c> + identidad (¿se llega a la arista/cara del modelo y tiene clave estable?)
///
/// El resultado NO cambia nada: es un informe para INVENTOR_BUGS que dice si A1-A4 se pueden
/// construir sobre esta señal o hay que buscar otra. Doctrina de la casa: semántica COM por
/// miniproyecto, jamás a ciegas sobre la tubería completa.
/// </summary>
public sealed class AlignmentProbe
{
    private readonly Application _inventorApp;
    private readonly Action<string> _log;

    public AlignmentProbe(Application inventorApp, Action<string> log)
    {
        _inventorApp = inventorApp;
        _log = log;
    }

    /// <summary>Recuento de un plano sondeado (todo lo que la sonda pudo comprobar).</summary>
    public sealed record ProbeResult(
        string Drawing,
        int Dimensions,
        int WithIntent,
        int IntentIsDrawingCurve,
        int WithModelGeometry,
        int WithStableKey,
        IReadOnlyList<string> GeometryTypes,
        IReadOnlyList<string> ModelGeometryTypes,
        string? ModelDocument,
        string? Note);

    public ProbeResult Probe(string idwPath)
    {
        var name = System.IO.Path.GetFileName(idwPath);
        DrawingDocument? doc = null;
        Document? modelo = null;
        try
        {
            doc = (DrawingDocument)_inventorApp.Documents.Open(idwPath, OpenVisible: false);

            // ⚠️ CONTROL de la 1ª medición (93ª-sexies): el primer barrido dio ModelGeometry = 0
            // en las 379 cotas, y la explicación más probable NO era «no existe el puente» sino
            // que el MODELO no estaba cargado — `DrawingCurve.ModelGeometry` necesita el
            // documento referenciado abierto. Se abre aquí, invisible, ANTES de sondear: si con
            // el modelo cargado la cifra sigue siendo 0, entonces sí es un veredicto.
            try
            {
                var referenciado = doc.ReferencedDocumentDescriptors
                    .Cast<DocumentDescriptor>().FirstOrDefault()?.FullDocumentName;
                if (!string.IsNullOrEmpty(referenciado) && System.IO.File.Exists(referenciado))
                    modelo = _inventorApp.Documents.Open(referenciado, OpenVisible: false);
            }
            catch (Exception exModelo)
            {
                _log($"[ALIGN-A0] '{name}': no se pudo abrir su modelo ({exModelo.Message}) — se sondea sin él.");
            }

            var dims = 0; var withIntent = 0; var isCurve = 0; var withModel = 0; var withKey = 0;
            var geoTypes = new SortedSet<string>(StringComparer.Ordinal);
            var modelTypes = new SortedSet<string>(StringComparer.Ordinal);
            string? modelDoc = null;

            // El gestor de claves del documento de DIBUJO: es quien puede convertir una entidad
            // en clave persistible. Si no existe, el eslabón 3 no es medible.
            ReferenceKeyManager? keyManager = null;
            try { keyManager = doc.ReferenceKeyManager; } catch { }

            foreach (Sheet sheet in doc.Sheets)
            {
                foreach (DrawingView view in sheet.DrawingViews)
                {
                    if (modelDoc == null)
                        try { modelDoc = System.IO.Path.GetFileName(view.ReferencedDocumentDescriptor.FullDocumentName); } catch { }
                }

                foreach (DrawingDimension dim in sheet.DrawingDimensions)
                {
                    dims++;
                    foreach (var intent in IntentsOf(dim))
                    {
                        if (intent == null) continue;
                        withIntent++;

                        object? geometry = null;
                        try { geometry = intent.Geometry; } catch { }
                        if (geometry == null) continue;

                        try { geoTypes.Add(TypeNameOf(geometry)); } catch { }

                        if (geometry is not DrawingCurve curve) continue;
                        isCurve++;

                        object? modelGeometry = null;
                        try { modelGeometry = curve.ModelGeometry; } catch { }
                        if (modelGeometry == null) continue;
                        withModel++;
                        try { modelTypes.Add(TypeNameOf(modelGeometry)); } catch { }

                        // Identidad ESTABLE: la clave de referencia que sobrevive a reabrir el
                        // documento (es la que A1 necesita para emparejar arista↔arista).
                        if (keyManager != null && TryReferenceKey(keyManager, modelGeometry))
                            withKey++;

                        break; // un intent resuelto por cota basta para el recuento de cadena
                    }
                }
            }

            return new ProbeResult(name, dims, withIntent, isCurve, withModel, withKey,
                geoTypes.ToList(), modelTypes.ToList(), modelDoc, null);
        }
        catch (Exception ex)
        {
            _log($"[ALIGN-A0] '{name}' no se pudo sondear: {ex.Message}");
            return new ProbeResult(name, 0, 0, 0, 0, 0,
                Array.Empty<string>(), Array.Empty<string>(), null, ex.Message);
        }
        finally
        {
            try { doc?.Close(true); } catch { }
            try { modelo?.Close(true); } catch { }
        }
    }

    /// <summary>Los <see cref="GeometryIntent"/> de una cota, por tipo (mismo criterio que
    /// <c>SnapshotReader.ReadAnchors</c> — una sola forma de preguntar por los anclajes).</summary>
    private static IEnumerable<GeometryIntent?> IntentsOf(DrawingDimension dim)
    {
        switch (dim)
        {
            case LinearGeneralDimension linear:
                yield return TryIntent(() => linear.IntentOne);
                yield return TryIntent(() => linear.IntentTwo);
                break;
            case AngularGeneralDimension angular:
                yield return TryIntent(() => angular.IntentOne);
                yield return TryIntent(() => angular.IntentTwo);
                break;
            case RadiusGeneralDimension radius:
                yield return TryIntent(() => radius.Intent);
                break;
            case DiameterGeneralDimension diameter:
                yield return TryIntent(() => diameter.Intent);
                break;
        }
    }

    private static GeometryIntent? TryIntent(Func<GeometryIntent?> read)
    {
        try { return read(); } catch { return null; }
    }

    private static bool TryReferenceKey(ReferenceKeyManager manager, object entity)
    {
        try
        {
            // La API entrega la clave por parámetro de salida; que NO lance y devuelva bytes es
            // exactamente la prueba que A1 necesita (identidad persistible de esa arista/cara).
            byte[] key = Array.Empty<byte>();
            switch (entity)
            {
                case Edge edge: edge.GetReferenceKey(ref key, 0); break;
                case Face face: face.GetReferenceKey(ref key, 0); break;
                case Vertex vertex: vertex.GetReferenceKey(ref key, 0); break;
                default: return false;
            }
            return key.Length > 0;
        }
        catch { return false; }
    }

    private static string TypeNameOf(object com)
    {
        // Los objetos COM de Inventor son proxies: el nombre útil viene del tipo declarado en la
        // interop, no de GetType().Name (que suele ser __ComObject).
        var t = com.GetType();
        var name = t.Name;
        if (!string.Equals(name, "__ComObject", StringComparison.Ordinal)) return name;

        foreach (var iface in t.GetInterfaces())
            if (iface.Namespace?.StartsWith("Inventor", StringComparison.Ordinal) == true)
                return iface.Name;

        return com switch
        {
            Edge => "Edge", Face => "Face", Vertex => "Vertex",
            DrawingCurve => "DrawingCurve", _ => "desconocido",
        };
    }

    /// <summary>Informe legible del miniproyecto: la respuesta a «¿se puede construir A1-A4?».</summary>
    public static string Report(IReadOnlyList<ProbeResult> results)
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== ALIGN-A0 — ¿existe el puente cota→modelo en las cotas MANUALES? ===");
        sb.AppendLine();

        foreach (var r in results)
        {
            sb.AppendLine($"· {r.Drawing}  (modelo: {r.ModelDocument ?? "no legible"})");
            if (r.Note != null) { sb.AppendLine($"    ERROR: {r.Note}"); continue; }
            sb.AppendLine($"    cotas {r.Dimensions} | con intent {r.WithIntent} | intent=DrawingCurve {r.IntentIsDrawingCurve} " +
                          $"| con ModelGeometry {r.WithModelGeometry} | con clave estable {r.WithStableKey}");
            if (r.GeometryTypes.Count > 0)
                sb.AppendLine($"    tipos de Intent.Geometry: {string.Join(", ", r.GeometryTypes)}");
            if (r.ModelGeometryTypes.Count > 0)
                sb.AppendLine($"    tipos de ModelGeometry:   {string.Join(", ", r.ModelGeometryTypes)}");
        }

        var dims = results.Sum(r => r.Dimensions);
        var model = results.Sum(r => r.WithModelGeometry);
        var keys = results.Sum(r => r.WithStableKey);
        sb.AppendLine();
        sb.AppendLine($"TOTAL: {dims} cota(s) manuales · {results.Sum(r => r.WithIntent)} con intent · " +
                      $"{model} llegan al MODELO · {keys} con identidad estable.");
        sb.AppendLine(model == 0
            ? "VEREDICTO: el puente NO existe por esta vía — A1-A4 necesitan otra señal (ver INVENTOR_BUGS)."
            : $"VEREDICTO: el puente EXISTE en {100.0 * model / Math.Max(1, dims):F0} % de las cotas — A1 puede construirse sobre él.");
        return sb.ToString();
    }
}
