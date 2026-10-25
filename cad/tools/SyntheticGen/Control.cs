using Inventor;
using Planos.Geometria;

namespace SyntheticGen;

/// <summary>
/// Control de calidad propio del producto (E-069). Comprueba lo que decide si un plano sirve, con el <see cref="Medidor"/>,
/// los registros de las cotas y el estado de las intenciones; no usa el analizador reutilizado de 3DDescomposer, que queda
/// como instrumento de medida del TFG.
///  · Errores: texto fuera del borde útil, texto sobre una vista o una tabla, textos solapados, texto sobre líneas (o
///    líneas sobre el texto de una nota, un símbolo o una tabla, R-G3), cota cuyo valor en el modelo no es el esperado e
///    intención sin colocar.
///  · Errores también: una vista que se sale del marco o pisa el cajetín (E-111).
///  · Avisos: cruces de líneas entre cotas.
/// Puntuación: 100 − 10 por cada error − 2 por cada aviso, con mínimo 0. Un error deja el plano mal o ilegible, y un plano
/// con uno solo ya no se puede entregar sin revisar; un cruce empeora la lectura, pero no la impide.
/// </summary>
public static class Control
{
    public const int PesoError = 10, PesoAviso = 2;

    /// <summary>Control del plano en construcción, después de cerrar las intenciones.</summary>
    public static Pipeline.ResumenCalidad Analizar(DrawingKit k, string nombre, Action<string> log) =>
        Analizar(k.Sheet, k.Records.Where(r => r.Dim != null).Select(r => r.Dim!).ToList(), k.Records,
            (k.Intenciones ?? new List<DimensionIntent>()).Where(i => i.Estado == EstadoIntencion.Aceptada).Select(i => (i.Id, i.Feature)), nombre, log);

    public static Pipeline.ResumenCalidad Analizar(Sheet sheet, List<GeneralDimension> dims, IReadOnlyList<DimRecord> records,
        IEnumerable<(string Id, string Feature)> sinColocar, string nombre, Action<string> log)
    {
        string Etiqueta(GeneralDimension d) { try { return d.Text.Text; } catch { return "(cota)"; } }
        var med = Pipeline.MedidorDe(sheet, dims);
        var errores = new List<string>(); var avisos = new List<string>();
        void Error(string cat, string msg) => errores.Add($"Error/{cat}: {msg}");

        foreach (var d in dims.Where(med.FueraDeHoja)) Error("fuera-de-hoja", $"El texto de '{Etiqueta(d)}' queda fuera del borde útil de la hoja.");
        foreach (var d in dims.Where(med.InvadeObstaculo)) Error("texto-sobre-vista", $"El texto de '{Etiqueta(d)}' pisa una vista, una nota, un símbolo, una tabla o el cajetín.");
        foreach (var (a, b) in med.Solapes()) Error("solape", $"El texto de '{Etiqueta(a)}' se solapa con el de '{Etiqueta(b)}'.");
        foreach (var (texto, linea) in med.TextosSobreLineas())
            Error("texto-sobre-linea", $"El texto de '{Etiqueta(texto)}' queda sobre " + (linea == null ? "una línea de centros, de corte o la directriz de una nota o símbolo." : $"una línea de la cota '{Etiqueta(linea)}'."));
        foreach (var d in med.LineasSobreAnotaciones())
        {
            Error("texto-sobre-linea", $"Una línea de la cota '{Etiqueta(d)}' pasa sobre el texto de una nota o de un símbolo.");
            if (System.Environment.GetEnvironmentVariable("SG_DEBUG") == "1")
                foreach (var x in med.DetalleAnotaciones(d)) log($"      [debug] {Etiqueta(d)}: {x}");
        }
        foreach (var m in Pipeline.AnotacionesSobreEtiquetas(sheet)) Error("sobre-etiqueta", m);   // E-093
        // Vistas que se salen del marco o pisan el cajetín (E-111): una pieza grande dibujada a una escala que no cabe en la
        // hoja (una chapa de 1205 mm a 1:5 en A3 sacaba 100 puntos). La caja de la vista se encoge 1 mm por su margen.
        Caja? marco = null, cajetin = null;
        try { marco = LectorHoja.Caja(sheet.Border.RangeBox); } catch { }
        try { cajetin = LectorHoja.Caja(sheet.TitleBlock.RangeBox); } catch { }
        foreach (DrawingView v in sheet.DrawingViews)
        {
            Caja cv; string nv;
            try { cv = LectorHoja.CajaVista(v).Ampliar(-0.1); nv = v.Name; } catch { continue; }
            if (marco is Caja m && !cv.Dentro(m)) Error("vista-fuera-de-hoja", $"La vista {nv} se sale del marco de la hoja.");
            else if (cajetin is Caja t && cv.Toca(t)) Error("vista-sobre-cajetin", $"La vista {nv} pisa el cajetín.");
        }
        foreach (var r in records.Where(r => !r.Ok))
            Error("cota-no-comprobada", r.ValorMedidoMm is double m
                ? $"La cota {r.Id} ({r.Feature}) mide {m:0.###} mm en el modelo y debía medir {r.ValorEsperadoMm:0.###} mm."
                : $"La cota {r.Id} ({r.Feature}) no se pudo crear o medir.");
        foreach (var (id, feature) in sinColocar) Error("intencion-sin-colocar", $"La intención {id} ({feature}) no se ha colocado en el plano.");
        foreach (var (a, b) in med.ParesQueSeCruzan()) avisos.Add($"Aviso/cruce-linea: La línea de la cota '{Etiqueta(a)}' cruza la de '{Etiqueta(b)}'.");

        var puntuacion = Math.Max(0, 100 - PesoError * errores.Count - PesoAviso * avisos.Count);
        var estadisticas = errores.Concat(avisos).GroupBy(x => x.Split(':')[0].Split('/')[1]).ToDictionary(g => g.Key, g => g.Count().ToString());
        log($"    control propio: {puntuacion}/100 ({errores.Count} errores, {avisos.Count} avisos)");
        foreach (var i in errores.Concat(avisos).Take(6)) log($"      · {i}");
        return new Pipeline.ResumenCalidad(puntuacion, errores.Count, avisos.Count, errores.Concat(avisos).ToList(), estadisticas);
    }
}
