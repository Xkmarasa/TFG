using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Revisor automático de planos (V8, E-073): revisa IDW que ya existen, hechos por una persona o por el generador, con
/// código propio. Por cada hoja:
///  · legibilidad: el control propio (<see cref="Control"/>): textos fuera del borde, sobre una vista, solapados o sobre
///    líneas, y cruces de líneas;
///  · circunferencias sin cota: cada circunferencia de una vista tiene que quedar definida por alguna cota o nota del plano
///    (UNE-EN ISO 129-1: la pieza queda definida por completo);
///  · evidencias de estilo (<see cref="EstiloPlano"/>), que drawing_ai.revision compara con el perfil de la empresa.
/// Escribe &lt;plano&gt;.revision.json; el informe lo hace scripts/revision/informe_revision.py.
/// Uso: SyntheticGen --revisar &lt;carpeta|plano.idw&gt; &lt;salida&gt;
/// </summary>
public static class Revisor
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Tolerancia al comparar un Ø de la vista con los valores acotados: 0,1 mm o el 0,5 %.</summary>
    static double Tol(double d) => Math.Max(0.1, 0.005 * d);
    /// <summary>Circunferencias menores no se revisan (marcas, puntos, extremos de roscas cosméticas).</summary>
    const double MinimoMm = 0.5;

    public static void Run(Application app, string ruta, string salida, Action<string> log)
    {
        Directory.CreateDirectory(salida);
        var idws = File.Exists(ruta) ? new List<string> { ruta }
            : Directory.GetFiles(ruta, "*.idw", SearchOption.AllDirectories).Where(f => !f.Contains("OldVersions")).OrderBy(f => f).ToList();
        var n = 0;
        foreach (var idw in idws)
        {
            DrawingDocument? doc = null;
            try
            {
                doc = (DrawingDocument)app.Documents.Open(idw, false);
                Guardar(RevisarDocumento(doc, idw), salida, Path.GetFileNameWithoutExtension(idw));
                n++;
            }
            catch (Exception ex) { log($"  ✗ {Path.GetFileName(idw)}: {ex.Message}"); }
            finally { try { doc?.Close(true); } catch { } }
            Inv.Liberar(app);
        }
        log($"Revisión: {n}/{idws.Count} planos");
    }

    /// <summary>Revisión de un dibujo abierto (todas sus hojas). La usan --revisar y el botón «Revisar plano» del complemento.</summary>
    public static object RevisarDocumento(DrawingDocument doc, string archivo)
    {
        var hojas = new List<object>();
        _mmPorUnidad = MmPorUnidad(doc);
        foreach (Sheet hoja in doc.Sheets) hojas.Add(RevisarHoja(doc, hoja));
        return new { plano = Path.GetFileNameWithoutExtension(archivo), archivo, revisor = "SyntheticGen --revisar (propio)", fecha = DateTime.Now.ToString("s"),
            mm_por_unidad = _mmPorUnidad, hojas };
    }

    /// <summary>Escribe &lt;plano&gt;.revision.json en <paramref name="salida"/> y devuelve su ruta.</summary>
    public static string Guardar(object revision, string salida, string plano)
    {
        Directory.CreateDirectory(salida);
        var ruta = Path.Combine(salida, plano + ".revision.json");
        File.WriteAllText(ruta, JsonSerializer.Serialize(revision, Json), new UTF8Encoding(false));
        return ruta;
    }

    static object RevisarHoja(DrawingDocument doc, Sheet hoja)
    {
        string nombre; try { nombre = hoja.Name; } catch { nombre = "?"; }
        var dims = hoja.DrawingDimensions.GeneralDimensions.Cast<GeneralDimension>().ToList();
        var legibilidad = Control.Analizar(hoja, dims, Array.Empty<DimRecord>(), Array.Empty<(string, string)>(), nombre, _ => { });
        // Las cotas por coordenadas no son cotas generales y el control no las mide: sus textos se comprueban aparte (E-082).
        var (erroresCoord, marcasCoord) = LegibilidadCoordenadas(hoja, dims);
        if (erroresCoord.Count > 0)
        {
            var incidencias = legibilidad.Incidencias.Concat(erroresCoord).ToList();
            legibilidad = legibilidad with
            {
                Errores = legibilidad.Errores + erroresCoord.Count,
                Puntuacion = Math.Max(0, legibilidad.Puntuacion - Control.PesoError * erroresCoord.Count),
                Incidencias = incidencias,
                Estadisticas = incidencias.GroupBy(x => x.Split(':')[0].Split('/')[1]).ToDictionary(g => g.Key, g => g.Count().ToString()),
            };
        }
        var valores = Valores(hoja, dims);
        var sinAcotar = new List<object>();
        var marcas = new List<Marca>();
        var circunferencias = 0;
        var vistasConjunto = 0;
        // Una hoja sin ninguna cota no es un plano de fabricación acotado (una ilustración, una vista de presentación): no se
        // buscan sus cotas que faltan, porque faltarían todas; el informe lo dice una sola vez.
        // Una hoja acotada solo con cotas por coordenadas o con una tabla de taladros también es un plano acotado (E-080).
        var ordenadas = 0; try { ordenadas = hoja.DrawingDimensions.OrdinateDimensions.Count; } catch { }
        var tablasTaladros = 0; try { tablasTaladros = hoja.HoleTables.Count; } catch { }
        var sinCotas = dims.Count == 0 && ordenadas == 0 && tablasTaladros == 0;
        foreach (DrawingView v in sinCotas ? Array.Empty<DrawingView>() : hoja.DrawingViews.Cast<DrawingView>())
        {
            string vista; try { vista = v.Name; } catch { vista = "?"; }
            // Las cotas que faltan solo se buscan en las vistas de una pieza: un plano de conjunto no acota cada
            // circunferencia de sus componentes.
            bool dePieza; try { dePieza = v.ReferencedDocumentDescriptor.ReferencedDocument is PartDocument; } catch { dePieza = false; }
            if (!dePieza) { vistasConjunto++; continue; }
            double escala; try { escala = v.Scale; } catch { continue; }
            if (escala <= 0) continue;
            var ds = Diametros(v, escala).ToList();
            circunferencias += ds.Count;
            foreach (var g in ds.GroupBy(d => Math.Round(d.D, 2)))
                if (!Cubierto(g.Key, valores))
                {
                    sinAcotar.Add(new { vista, diametro_mm = g.Key, circunferencias = g.Count() });
                    foreach (var c in g) marcas.Add(Marca.Circulo("falta", $"Circunferencia de Ø {g.Key:0.##} mm sin cota ni nota", c.Cx, c.Cy, c.R));
                }
        }
        // Circunferencias de centros (la de los taladros de una brida): no son geometría de la pieza, pero su Ø también hay
        // que acotarlo. Se pasa a mm del modelo con la escala de la vista que contiene su centro.
        foreach (Centerline cl in sinCotas ? Array.Empty<Centerline>() : hoja.Centerlines.Cast<Centerline>())
        {
            try
            {
                dynamic g = cl.Geometry;
                double r = g.Radius, cx = g.Center.X, cy = g.Center.Y;
                var v = hoja.DrawingViews.Cast<DrawingView>().FirstOrDefault(x => LectorHoja.CajaVista(x) is var c && cx >= c.X0 && cx <= c.X1 && cy >= c.Y0 && cy <= c.Y1);
                if (v == null || v.Scale <= 0) continue;
                var d = Math.Round(2 * r / v.Scale * 10, 2);
                if (d >= MinimoMm && !Cubierto(d, valores))
                {
                    sinAcotar.Add(new { vista = v.Name, diametro_mm = d, circunferencias = 1, centros = true });
                    marcas.Add(Marca.Circulo("falta", $"Circunferencia de centros de Ø {d:0.##} mm sin cota", cx, cy, r));
                }
            }
            catch { }   // línea de centros recta
        }
        // Cilindros de la pieza sin cota (E-073): lo que el plano no deja ver como circunferencia (el Ø de un tramo de eje en
        // el alzado). Solo se informan los que no salen ya como circunferencia sin acotar.
        var vistos = sinAcotar.Select(x => (double)((dynamic)x).diametro_mm).ToList();
        var (cilindros, repetidas, asociadas) = sinCotas ? (new List<object>(), new List<object>(), 0) : PorAsociacion(hoja, dims, valores, vistos, marcas);
        marcas.InsertRange(0, MarcasLegibilidad(hoja, dims).Concat(marcasCoord));
        return new
        {
            hoja = nombre,
            cotas = dims.Count + ordenadas,
            cotas_por_coordenadas = ordenadas,
            tablas_de_taladros = tablasTaladros,
            circunferencias,
            vistas_sin_revisar_cotas = vistasConjunto,
            sin_cotas = sinCotas,
            legibilidad,
            sin_acotar = sinAcotar,
            cilindros_sin_cota = cilindros,
            cotas_repetidas = repetidas,
            cotas_asociadas = asociadas,
            valores = new { diametros = valores.Diametros.Select(x => Math.Round(x, 3)).Distinct().OrderBy(x => x), roscas = valores.Roscas.Select(x => Math.Round(x, 3)).Distinct(), chaflanes = valores.Chaflanes.Distinct() },
            estilo = EstiloPlano.Estilo(doc, hoja),
            marcas = marcas.Select(m => m.Json()).ToList(),
            dibujo = Dibujo(hoja, dims),
        };
    }

    /// <summary>Un problema señalado sobre la hoja (cm de hoja): una caja, una circunferencia o un punto.</summary>
    sealed record Marca(string Tipo, string Mensaje, double[] Caja, double[]? Circunferencia = null)
    {
        public static Marca De(string tipo, string mensaje, Planos.Geometria.Caja c) => new(tipo, mensaje, new[] { c.X0, c.X1, c.Y0, c.Y1 });
        public static Marca Circulo(string tipo, string mensaje, double cx, double cy, double r) =>
            new(tipo, mensaje, new[] { cx - r, cx + r, cy - r, cy + r }, new[] { cx, cy, r });
        public object Json() => new { tipo = Tipo, mensaje = Mensaje, caja = Caja.Select(x => Math.Round(x, 3)), circulo = Circunferencia?.Select(x => Math.Round(x, 3)) };
    }

    static string Etiqueta(GeneralDimension d) { try { return d.Text.Text; } catch { return "(cota)"; } }

    /// <summary>Dónde están los problemas de legibilidad que cuenta el control propio: la caja del texto afectado y, en un
    /// cruce, el punto donde se cruzan las líneas.</summary>
    static List<Marca> MarcasLegibilidad(Sheet hoja, List<GeneralDimension> dims)
    {
        var l = new List<Marca>();
        var med = Pipeline.MedidorDe(hoja, dims);
        Planos.Geometria.Caja? C(GeneralDimension d) => LectorHoja.Texto(d);
        foreach (var d in dims)
        {
            if (C(d) is not Planos.Geometria.Caja c) continue;
            if (med.FueraDeHoja(d)) l.Add(Marca.De("error", $"El texto de '{Etiqueta(d)}' queda fuera del borde útil", c));
            if (med.InvadeObstaculo(d)) l.Add(Marca.De("error", $"El texto de '{Etiqueta(d)}' pisa la vista o una anotación", c));
        }
        foreach (var (a, b) in med.Solapes())
            if (C(a) is Planos.Geometria.Caja ca && C(b) is Planos.Geometria.Caja cb)
                l.Add(Marca.De("error", $"Los textos de '{Etiqueta(a)}' y '{Etiqueta(b)}' se solapan", new(Math.Min(ca.X0, cb.X0), Math.Max(ca.X1, cb.X1), Math.Min(ca.Y0, cb.Y0), Math.Max(ca.Y1, cb.Y1))));
        foreach (var (t, linea) in med.TextosSobreLineas())
            if (C(t) is Planos.Geometria.Caja c) l.Add(Marca.De("error", $"El texto de '{Etiqueta(t)}' queda sobre una línea" + (linea != null ? $" de la cota '{Etiqueta(linea)}'" : ""), c));
        foreach (var d in med.LineasSobreAnotaciones())
            if (C(d) is Planos.Geometria.Caja c) l.Add(Marca.De("error", $"Una línea de la cota '{Etiqueta(d)}' pasa sobre el texto de una nota o símbolo", c));
        foreach (var (a, b) in med.ParesQueSeCruzan())
        {
            var p = Cruce(LectorHoja.Lineas(a), LectorHoja.Lineas(b));
            if (p is var (x, y)) l.Add(Marca.Circulo("aviso", $"La línea de la cota '{Etiqueta(a)}' cruza la de '{Etiqueta(b)}'", x, y, 0.25));
        }
        return l;
    }

    /// <summary>
    /// Legibilidad de los textos de las cotas por coordenadas (E-082): fuera del borde útil; sobre una vista, una nota, un
    /// símbolo, una tabla o el cajetín; o solapados con el texto de otra cota, por coordenadas o general. Errores con el mismo
    /// formato que los del control y su marca en el esquema.
    /// </summary>
    static (List<string> Errores, List<Marca> Marcas) LegibilidadCoordenadas(Sheet hoja, List<GeneralDimension> dims)
    {
        var errores = new List<string>(); var marcas = new List<Marca>();
        var textos = new List<(string T, Planos.Geometria.Caja C)>();
        try
        {
            foreach (dynamic o in hoja.DrawingDimensions.OrdinateDimensions)
                try { textos.Add(((string)o.Text.Text, LectorHoja.Caja((Box2d)o.Text.RangeBox))); } catch { }
        }
        catch { }
        if (textos.Count == 0) return (errores, marcas);
        var util = LectorHoja.BordeUtil(hoja);
        var obs = Pipeline.Obstaculos(hoja);
        var generales = dims.Select(d => (T: Etiqueta(d), C: LectorHoja.Texto(d))).Where(x => x.C != null).Select(x => (x.T, C: x.C!.Value)).ToList();
        for (var i = 0; i < textos.Count; i++)
        {
            var (t, c) = textos[i];
            void Error(string cat, string msg) { errores.Add($"Error/{cat}: {msg}"); marcas.Add(Marca.De("error", msg.TrimEnd('.'), c)); }
            if (!c.Dentro(util)) Error("fuera-de-hoja", $"El texto de la cota por coordenadas '{t}' queda fuera del borde útil de la hoja.");
            if (obs.Any(o => o.Pisa(c))) Error("texto-sobre-vista", $"El texto de la cota por coordenadas '{t}' pisa una vista, una nota, un símbolo, una tabla o el cajetín.");
            for (var j = i + 1; j < textos.Count; j++)
                if (c.Toca(textos[j].C)) Error("solape", $"El texto de la cota por coordenadas '{t}' se solapa con el de '{textos[j].T}'.");
            foreach (var g in generales)
                if (c.Toca(g.C)) Error("solape", $"El texto de la cota por coordenadas '{t}' se solapa con el de la cota '{g.T}'.");
        }
        return (errores, marcas);
    }

    /// <summary>Primer punto en el que se cruzan dos grupos de segmentos.</summary>
    static (double X, double Y)? Cruce(Planos.Geometria.Segmento[] a, Planos.Geometria.Segmento[] b)
    {
        foreach (var s in a)
            foreach (var t in b)
            {
                if (!Planos.Geometria.Geometria.Cruzan(s, t)) continue;
                double d1x = s.X2 - s.X1, d1y = s.Y2 - s.Y1, d2x = t.X2 - t.X1, d2y = t.Y2 - t.Y1;
                var den = d1x * d2y - d1y * d2x;
                if (Math.Abs(den) < 1e-12) continue;
                var u = ((t.X1 - s.X1) * d2y - (t.Y1 - s.Y1) * d2x) / den;
                return (s.X1 + u * d1x, s.Y1 + u * d1y);
            }
        return null;
    }

    /// <summary>
    /// Esquema de la hoja para el informe (cm): tamaño, borde útil, curvas de las vistas, líneas y textos de las cotas y
    /// cajas de las notas. Basta para situar cada marca; no es una copia del plano. Como mucho 30.000 tramos.
    /// </summary>
    static object Dibujo(Sheet hoja, List<GeneralDimension> dims)
    {
        const int MaxTramos = 30000;
        var tramos = new List<double[]>();
        double R3(double v) => Math.Round(v, 3);
        foreach (DrawingView v in hoja.DrawingViews)
        {
            if (tramos.Count >= MaxTramos) break;
            if (LectorHoja.Vista(v) is { } o)
                foreach (var s in o.Tramos.Take(MaxTramos - tramos.Count)) tramos.Add(new[] { R3(s.X1), R3(s.Y1), R3(s.X2), R3(s.Y2) });
        }
        var cotas = dims.Select(d => new
        {
            texto = Etiqueta(d),
            caja = LectorHoja.Texto(d) is Planos.Geometria.Caja c ? new[] { R3(c.X0), R3(c.X1), R3(c.Y0), R3(c.Y1) } : null,
            lineas = LectorHoja.Lineas(d).Select(s => new[] { R3(s.X1), R3(s.Y1), R3(s.X2), R3(s.Y2) }),
        }).ToList();
        var notas = new List<object>();
        void Nota(Func<string> texto, Func<Box2d> caja)
        {
            try { var c = LectorHoja.Caja(caja()); notas.Add(new { texto = texto(), caja = new[] { R3(c.X0), R3(c.X1), R3(c.Y0), R3(c.Y1) } }); } catch { }
        }
        foreach (LeaderNote n in hoja.DrawingNotes.LeaderNotes) Nota(() => n.Text, () => n.RangeBox);
        foreach (GeneralNote n in hoja.DrawingNotes.GeneralNotes) Nota(() => n.Text, () => n.RangeBox);
        var util = LectorHoja.BordeUtil(hoja);
        return new { ancho = R3(hoja.Width), alto = R3(hoja.Height), util = new[] { R3(util.X0), R3(util.X1), R3(util.Y0), R3(util.Y1) }, tramos, cotas, notas };
    }

    /// <summary>Ø (mm, en el modelo) de las circunferencias completas de una vista, con su centro y su radio en la hoja (cm).</summary>
    static List<(double D, double Cx, double Cy, double R)> Diametros(DrawingView v, double escala)
    {
        var l = new List<(double D, double Cx, double Cy, double R)>();
        var leidas = 0;
        try
        {
            foreach (DrawingCurve c in v.DrawingCurves)
            {
                if (leidas++ >= LectorHoja.MaxCurvasVista) break;
                try
                {
                    if (c.ProjectedCurveType != Curve2dTypeEnum.kCircleCurve2d) continue;
                    // El radio sale de la geometría del primer segmento (circunferencia, o arco si una arista tapa una parte):
                    // los puntos de la curva (inicio, medio) no siempre están definidos en una curva cerrada.
                    double? rHoja = null; double cx = 0, cy = 0;
                    foreach (DrawingCurveSegment sg in c.Segments)
                    {
                        try { dynamic g = sg.Geometry; rHoja = (double)g.Radius; cx = (double)g.Center.X; cy = (double)g.Center.Y; } catch { }
                        break;
                    }
                    if (rHoja is not double r) continue;
                    var d = 2 * r / escala * 10;   // cm de hoja → cm de modelo → mm
                    if (d >= MinimoMm) l.Add((d, cx, cy, r));
                }
                catch { }
            }
        }
        catch { }
        return l;
    }

    static readonly Regex ReVeces = new(@"^\s*(\d+)\s*[x×]\s", RegexOptions.Compiled);

    /// <summary>
    /// Cilindros completos de la pieza sin cota, por asociación (E-074). Cada cota o nota que define un Ø (cota de Ø o de
    /// radio, lineal con Ø o M, nota de taladro) se une, por sus intenciones, al cilindro del modelo que mide; un «N×» cubre
    /// además otros N − 1 cilindros de ese Ø. Así se ve la falta de un Ø aunque otro cilindro igual sí esté acotado. Lo que
    /// no se puede asociar (una vista de corte, una tabla) cubre por su valor, como antes. Dos cotas o notas unidas al mismo
    /// cilindro son una cota repetida (UNE-EN ISO 129-1: cada medida, una sola vez).
    /// </summary>
    static (List<object> SinCota, List<object> Repetidas, int Asociadas) PorAsociacion(Sheet hoja, List<GeneralDimension> dims, ValoresHoja valores, List<double> vistos, List<Marca> marcas)
    {
        var asoc = Asociacion.De(hoja);
        var completos = asoc.Completos.Where(c => c.D >= MinimoMm).ToList();
        if (completos.Count == 0) return (new(), new(), 0);   // sin modelo legible: queda la comprobación de las circunferencias
        var medidos = new Dictionary<Asociacion.Cilindro, int>();
        var cajasDe = new Dictionary<Asociacion.Cilindro, List<Planos.Geometria.Caja>>();
        Planos.Geometria.Caja? cajaActual = null;   // caja del texto de la cota o nota que se está contando
        var bolsa = new Dictionary<double, int>();          // cilindros que cubre un «N×» además del señalado, por Ø
        var porValor = new ValoresHoja(new(), new(), new(valores.Chaflanes), new());
        var asociadas = 0;
        bool Encaja(Asociacion.Cilindro c, double valor, bool rosca) =>
            rosca ? c.D >= 0.7 * valor - 0.05 && c.D <= valor + Tol(valor) : Math.Abs(c.D - valor) <= Tol(valor);
        void Contar(IEnumerable<Asociacion.Cilindro> cs, double valor, bool rosca, int veces)
        {
            var mios = cs.Where(c => Encaja(c, valor, rosca)).Distinct().ToList();
            if (mios.Count == 0)
            {
                (rosca ? porValor.Roscas : porValor.Diametros).Add(valor);   // no se pudo asociar: cubre por su valor
                return;
            }
            asociadas++;
            foreach (var c in mios)
            {
                medidos[c] = medidos.GetValueOrDefault(c) + 1;
                if (cajaActual is Planos.Geometria.Caja cj) { if (!cajasDe.TryGetValue(c, out var lc)) cajasDe[c] = lc = new(); lc.Add(cj); }
            }
            if (veces > 1) bolsa[mios[0].D] = bolsa.GetValueOrDefault(mios[0].D) + veces - 1;
        }
        int Veces(string t) => ReVeces.Match(t) is { Success: true } m ? int.Parse(m.Groups[1].Value) : 1;
        void DeTexto(string t, HashSet<Asociacion.Cilindro> cs)
        {
            foreach (Match m in ReDiametro.Matches(t)) Contar(cs, Num(m.Groups[1].Value), false, Veces(t));
            foreach (Match m in ReRosca.Matches(t)) Contar(cs, NumMm(m.Groups[1].Value), true, Veces(t));
            foreach (Match m in ReRadio.Matches(t)) Contar(cs, 2 * Num(m.Groups[1].Value), false, Veces(t));
        }
        foreach (var d in dims)
        {
            try
            {
                cajaActual = LectorHoja.Texto(d);
                var t = d.Text.Text ?? "";
                var mm = d.ModelValue * 10;
                switch (d)
                {
                    case DiameterGeneralDimension: Contar(asoc.DeCota(d), mm, false, Veces(t)); break;
                    case RadiusGeneralDimension: Contar(asoc.DeCota(d), 2 * mm, false, Veces(t)); break;
                    case LinearGeneralDimension when Regex.IsMatch(t, @"^\s*(\d+\s*[x×]\s*)?[nØø⌀]"): Contar(asoc.DeCota(d), mm, false, Veces(t)); break;
                    case LinearGeneralDimension when Regex.IsMatch(t, @"^\s*(\d+\s*[x×]\s*)?M\d"): Contar(asoc.DeCota(d), mm, true, Veces(t)); break;
                }
            }
            catch { }
        }
        foreach (LeaderNote n in hoja.DrawingNotes.LeaderNotes) try { cajaActual = LectorHoja.Caja(n.RangeBox); DeTexto(n.Text, asoc.DeNota(n)); } catch { }
        cajaActual = null;
        try { foreach (dynamic n in hoja.DrawingNotes.HoleThreadNotes) try { DeTexto((string)n.Text, asoc.DeNota(n)); } catch { } } catch { }
        // Sin asociación posible: notas generales y tablas de taladros cubren por valor.
        foreach (GeneralNote n in hoja.DrawingNotes.GeneralNotes)
            try { foreach (Match m in ReDiametro.Matches(n.Text)) porValor.Diametros.Add(Num(m.Groups[1].Value)); foreach (Match m in ReRosca.Matches(n.Text)) porValor.Roscas.Add(NumMm(m.Groups[1].Value)); } catch { }
        foreach (var t in TextosDeTablas(hoja))
            try
            {
                foreach (Match m in ReDiametro.Matches(t)) porValor.Diametros.Add(Num(m.Groups[1].Value));
                foreach (Match m in ReRosca.Matches(t)) porValor.Roscas.Add(NumMm(m.Groups[1].Value));
            }
            catch { }   // un texto que no se puede leer no define nada
        // Ningún elemento asociado (p. ej., intenciones que no llegan al modelo): no se puede saber nada más que por valor.
        if (asociadas == 0) porValor = valores;
        var sinCota = new List<object>();
        foreach (var c in completos.OrderBy(c => c.D))
        {
            if (medidos.ContainsKey(c)) continue;
            if (bolsa.TryGetValue(c.D, out var k) && k > 0) { bolsa[c.D] = k - 1; continue; }
            if (Cubierto(c.D, porValor)) continue;
            if (vistos.Any(d => Math.Abs(d - c.D) <= Tol(c.D))) continue;   // ya sale como circunferencia sin acotar
            sinCota.Add(new { diametro_mm = c.D, completo = true });
        }
        var repetidas = medidos.Where(kv => kv.Value > 1).Select(kv => (object)new { diametro_mm = kv.Key.D, veces = kv.Value }).ToList();
        foreach (var kv in medidos.Where(kv => kv.Value > 1))
            foreach (var cj in cajasDe.GetValueOrDefault(kv.Key) ?? new())
                marcas.Add(Marca.De("aviso", $"Cota repetida: Ø {kv.Key.D:0.##} mm acotado {kv.Value} veces", cj));
        // Cotas repetidas sobre una misma línea de centros circular (el Ø de la circunferencia de taladros de una brida).
        foreach (var g in dims.Select(d => (d, k: Asociacion.LineaDeCentros(d))).Where(x => x.k != null).GroupBy(x => x.k).Where(g => g.Count() > 1))
            try { repetidas.Add(new { diametro_mm = Math.Round(g.First().d.ModelValue * 10, 2), veces = g.Count() }); } catch { }
        return (sinCota, repetidas, asociadas);
    }

    /// <summary>Valores que definen diámetros en la hoja (y los de las cotas lineales, para los cilindros parciales).</summary>
    sealed record ValoresHoja(List<double> Diametros, List<double> Roscas, List<double> Chaflanes, List<double> Lineales);

    // Lectura de los números de los textos (pulgadas y fracciones incluidas): TextoCota, sin Inventor (E-080).
    static readonly Regex ReDiametro = TextoCota.Diametro, ReRosca = TextoCota.Rosca, ReRadio = TextoCota.Radio, ReChaflan = TextoCota.Chaflan;

    /// <summary>mm por unidad de los textos del dibujo que se revisa: 1 en mm, 25,4 en pulgadas (E-080). Las cotas se leen
    /// del modelo (<c>ModelValue</c>) y no dependen de ello; los textos de notas y tablas, sí.</summary>
    static double _mmPorUnidad = 1;
    /// <summary>Valor de un texto del dibujo, en mm.</summary>
    static double Num(string s) => NumMm(s) * _mmPorUnidad;
    /// <summary>Valor tal cual (las roscas M son siempre métricas).</summary>
    static double NumMm(string s) => TextoCota.Numero(s);

    /// <summary>Unidades en que escribe el dibujo: las del estilo de cota activo o, si no se pueden leer, las del documento.</summary>
    static double MmPorUnidad(DrawingDocument doc)
    {
        UnitsTypeEnum u;
        try { u = doc.StylesManager.ActiveStandardStyle.ActiveObjectDefaults.LinearDimensionStyle.LinearUnits; }
        catch { try { u = doc.UnitsOfMeasure.LengthUnits; } catch { return 1; } }
        return u switch
        {
            UnitsTypeEnum.kInchLengthUnits => 25.4,
            UnitsTypeEnum.kFootLengthUnits => 304.8,
            UnitsTypeEnum.kCentimeterLengthUnits => 10,
            UnitsTypeEnum.kMeterLengthUnits => 1000,
            _ => 1,
        };
    }

    /// <summary>
    /// Diámetros, roscas y chaflanes que el plano define: cotas de Ø y de radio (Ø = 2R), cotas lineales con símbolo Ø o
    /// M (vista longitudinal de una pieza de revolución), notas («8× Ø6,6 pasante», «M8», «1×45°», «4× R3») y tablas de
    /// taladros.
    /// </summary>
    static ValoresHoja Valores(Sheet hoja, List<GeneralDimension> dims)
    {
        var v = new ValoresHoja(new(), new(), new(), new());
        void Texto(string? t)
        {
            if (string.IsNullOrEmpty(t)) return;
            foreach (Match m in ReDiametro.Matches(t)) v.Diametros.Add(Num(m.Groups[1].Value));
            foreach (Match m in ReRosca.Matches(t)) v.Roscas.Add(NumMm(m.Groups[1].Value));
            foreach (Match m in ReRadio.Matches(t)) v.Diametros.Add(2 * Num(m.Groups[1].Value));
            foreach (Match m in ReChaflan.Matches(t)) v.Chaflanes.Add(Num(m.Groups[1].Value));
        }
        foreach (var d in dims)
        {
            try
            {
                var mm = d.ModelValue * 10;
                switch (d)
                {
                    case DiameterGeneralDimension: v.Diametros.Add(mm); break;
                    case RadiusGeneralDimension: v.Diametros.Add(2 * mm); break;
                    case LinearGeneralDimension:
                        v.Lineales.Add(mm);
                        var t = d.Text.Text ?? "";
                        if (Regex.IsMatch(t, @"^\s*[nØø⌀]")) v.Diametros.Add(mm);
                        else if (Regex.IsMatch(t, @"^\s*M\d")) v.Roscas.Add(mm);
                        break;
                }
            }
            catch { }
            try { Texto(d.Text.Text); } catch { }
        }
        foreach (LeaderNote nt in hoja.DrawingNotes.LeaderNotes) try { Texto(nt.Text); } catch { }
        foreach (GeneralNote nt in hoja.DrawingNotes.GeneralNotes) try { Texto(nt.Text); } catch { }
        try { foreach (dynamic nt in hoja.DrawingNotes.HoleThreadNotes) try { Texto((string)nt.Text); } catch { } } catch { }
        try { foreach (dynamic nt in hoja.DrawingNotes.ChamferNotes) try { Texto((string)nt.Text); } catch { } } catch { }
        foreach (var t in TextosDeTablas(hoja)) try { Texto(t); } catch { }
        // Cotas por coordenadas: dan posiciones, no Ø, pero su texto puede llevar uno (E-080).
        try { foreach (dynamic o in hoja.DrawingDimensions.OrdinateDimensions) try { Texto((string)o.Text.Text); } catch { } } catch { }
        return v;
    }

    /// <summary>
    /// Textos de las celdas de las tablas de la hoja: las tablas genéricas (<c>CustomTables</c>, como la tabla de taladros del
    /// generador, E-061) y las tablas de taladros de Inventor (<c>HoleTables</c>, E-080), cuya descripción lleva el Ø
    /// («n8,80 THRU v n15 x 9», con la «n» de la fuente de símbolos por Ø).
    /// </summary>
    static List<string> TextosDeTablas(Sheet hoja)
    {
        var l = new List<string>();
        try
        {
            foreach (dynamic tabla in hoja.CustomTables)
                try
                {
                    foreach (dynamic fila in tabla.Rows)
                        for (var j = 1; j <= (int)tabla.Columns.Count; j++)
                            try { l.Add((string)fila[j].Value); } catch { }
                }
                catch { }
        }
        catch { }
        try
        {
            foreach (dynamic tabla in hoja.HoleTables)
                try
                {
                    var columnas = (int)tabla.HoleTableColumns.Count;
                    foreach (dynamic fila in tabla.HoleTableRows)
                        for (var j = 1; j <= columnas; j++)
                            try { l.Add((string)fila[j].Text); } catch { }
                }
                catch { }
        }
        catch { }
        return l;
    }

    /// <summary>
    /// ¿Define el plano una circunferencia de Ø <paramref name="d"/>? Por su valor; por una rosca (el taladro de una rosca
    /// M se modela con el Ø del núcleo, entre el 70 % y el 100 % de M); o por un chaflán c×45° sobre un Ø acotado (su arista
    /// se ve como una circunferencia de Ø ± 2c).
    /// </summary>
    static bool Cubierto(double d, ValoresHoja v) =>
        v.Diametros.Any(x => Math.Abs(x - d) <= Tol(d))
        || v.Roscas.Any(m => d >= 0.7 * m - 0.05 && d <= m + Tol(m))
        || v.Chaflanes.Any(c => v.Diametros.Any(x => Math.Abs(Math.Abs(x - d) - 2 * c) <= Tol(d)));
}
