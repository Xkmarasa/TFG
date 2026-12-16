using System.Text.Json;
using SyntheticGen;

// Pruebas de la capa de intención (acción 5). Sin Inventor. Uso: dotnet run --project cad/tools/SyntheticGen.Tests
var fallos = 0; var total = 0;
void Caso(string nombre, Action a)
{
    total++;
    try { a(); Console.WriteLine($"  ok  {nombre}"); }
    catch (Exception ex) { fallos++; Console.WriteLine($"  ✗   {nombre}: {ex.Message}"); }
}
void Check(bool c, string msg) { if (!c) throw new Exception(msg); }

var conCentral = new PlacaParams(150, 65, 15, 3, 15, 60, 10, 5, 20, null, null, null, null, null, "M6");
var conCajera = new PlacaParams(160, 90, 12, 2, 20, 120, 15, 9, null, 80, 40, 4, 5, 3);
var simple = new PlacaParams(100, 60, 8, 2, 10, 80, 10, 6.6, null, null, null, null, null);

Console.WriteLine("Capa de intención — placas");
Caso("R-P2b: columna alineada con el agujero central → cota al centro + línea de centros", () =>
{
    var it = IntencionesPlaca.Derivar(conCentral);
    var x = it.Where(i => i.Grupo == "serie-x").ToList();
    Check(x.Count == 4, $"serie X con {x.Count} cotas (esperadas 4: 15, 75 centro, 135, 150)");
    Check(x.Single(i => i.ValorMm == 75).Feature.StartsWith("centro"), "la cota x=75 debe referirse al agujero central");
    Check(it.Count(i => i.Tipo == TipoCota.LineaCentros) == 1, "falta la línea de centros común");
});
Caso("Placa general (E-060): una cota por X e Y distinta, una nota por grupo de taladros iguales", () =>
{
    var general = new PlacaParams(200, 100, 10, 0, 0, 0, 0, 9, null, null, null, null, null, null, null, new[]
    {
        new TaladroXY(20, 20, 9), new TaladroXY(20, 80, 9), new TaladroXY(120, 50, 9), new TaladroXY(170, 80, 6.8, "M8"),
    });
    var it = IntencionesPlaca.Derivar(general);
    var x = it.Where(i => i.Grupo == "serie-x").Select(i => i.ValorMm).ToList();
    var y = it.Where(i => i.Grupo == "serie-y").Select(i => i.ValorMm).ToList();
    Check(x.SequenceEqual(new[] { 20.0, 120, 170, 200 }), $"serie X: {string.Join(", ", x)}");
    Check(y.SequenceEqual(new[] { 20.0, 50, 80, 100 }), $"serie Y: {string.Join(", ", y)}");
    var notas = it.Where(i => i.Tipo == TipoCota.Nota && i.Id.StartsWith("T")).ToList();
    Check(notas.Count == 2 && notas[0].TextoNota == "3× Ø9 pasante" && notas[1].TextoNota == "1× M8-6H pasante",
        $"notas: {string.Join(" | ", notas.Select(n => n.TextoNota))}");
    Check(it.Single(i => i.Grupo == "serie-x" && i.ValorMm == 20).AnclasEquivalentes?.Count == 2, "los dos taladros de x=20 deben ser anclas equivalentes");
    Check(!it.Any(i => i.Tipo == TipoCota.LineaCentros), "la placa general no tiene la alineación R-P2b de la rejilla");
});
Caso("R-P8 (E-061): con más de 3 coordenadas por serie, tabla de taladros en vez de cotas de posición y notas", () =>
{
    var muchas = new PlacaParams(300, 200, 10, 0, 0, 0, 0, 9, null, null, null, null, null, null, null, new[]
    {
        new TaladroXY(20, 20, 9), new TaladroXY(60, 50, 9), new TaladroXY(100, 80, 9), new TaladroXY(140, 110, 6.8, "M8"), new TaladroXY(180, 20, 9),
    });
    Check(IntencionesPlaca.ConTabla(muchas), "5 coordenadas por serie → tabla");
    var it = IntencionesPlaca.Derivar(muchas);
    Check(it.Count(i => i.Tipo == TipoCota.Tabla) == 1, "falta la intención de la tabla");
    var x = it.Where(i => i.Grupo == "serie-x").Select(i => i.Feature).ToList();
    Check(x.SequenceEqual(new[] { "longitud total" }), $"con tabla, la serie X solo lleva la longitud total: {string.Join(", ", x)}");
    Check(!it.Any(i => i.Tipo == TipoCota.Nota && i.Id.StartsWith("T")), "con tabla no hay notas de taladros");
    var marcas = IntencionesPlaca.Marcas(muchas);
    Check(marcas[0].Marca == "A1" && marcas[0].T.X == 20 && marcas[^1].T.X == 180, "marcas ordenadas por X");
    Check(!IntencionesPlaca.ConTabla(new PlacaParams(200, 100, 10, 0, 0, 0, 0, 9, null, null, null, null, null, null, null,
        new[] { new TaladroXY(20, 20, 9), new TaladroXY(120, 50, 9), new TaladroXY(170, 80, 9) })), "3 coordenadas → en paralelo");
});
Caso("Placa en rejilla: Agujeros = Xs × Ys con el Ø y la rosca de la rejilla", () =>
{
    var ag = conCentral.Agujeros;
    Check(ag.Count == 6 && ag.All(h => h.D == 5 && h.Rosca == "M6"), $"{ag.Count} taladros");
});
Caso("Prioridades P0/P1/P3 fijadas en la intención (§5)", () =>
{
    var it = IntencionesPlaca.Derivar(conCentral);
    Check(it.Single(i => i.Id == "D1").Prioridad == "P0", "Ø H7 debe ser P0");
    Check(it.Single(i => i.Feature == "longitud total").Prioridad == "P1", "longitud total debe ser P1");
    Check(it.Single(i => i.Id == "RG").Prioridad == "P3", "rugosidad general debe ser P3");
});
Caso("§32: sin cajera no hay corte; con cajera, sí (derivado de las intenciones)", () =>
{
    Check(IntencionesPlaca.PlanVistas(IntencionesPlaca.Derivar(conCentral)).All(v => !v.EsCorte), "placa con agujero pasante no necesita corte");
    Check(IntencionesPlaca.PlanVistas(IntencionesPlaca.Derivar(simple)).All(v => !v.EsCorte), "placa simple no necesita corte");
    var pv = IntencionesPlaca.PlanVistas(IntencionesPlaca.Derivar(conCajera));
    Check(pv.Any(v => v.Rol == IntencionesPlaca.Corte), "placa con cajera necesita el corte A-A");
});
Caso("Asignación: profundidad al corte; espesor a la vista inferior que exista", () =>
{
    var it = IntencionesPlaca.Derivar(conCajera);
    AsignadorVistas.Asignar(it, IntencionesPlaca.PlanVistas(it));
    Check(it.Single(i => i.Id == "K3").Vista == IntencionesPlaca.Corte, "K3 debe ir al corte");
    Check(it.Single(i => i.Id == "E1").Vista == IntencionesPlaca.Corte, "E1 debe ir al corte (no hay alzado)");
    Check(it.All(i => i.Estado == EstadoIntencion.Aceptada), "todas aceptadas");
});
Caso("Asignación: sin corte, la profundidad pasa a nota en planta (alternativa con motivo)", () =>
{
    var it = IntencionesPlaca.Derivar(conCajera);
    AsignadorVistas.Asignar(it, new List<VistaPlan> { new(IntencionesPlaca.Planta, false, "", new[] { Lado.Abajo }), new(IntencionesPlaca.Alzado, false, "", new[] { Lado.Arriba }) });
    var k3 = it.Single(i => i.Id == "K3");
    Check(k3.TipoFinal == TipoCota.Nota && k3.Vista == IntencionesPlaca.Planta, "K3 debe convertirse en nota en planta");
    Check(k3.Motivo!.Contains("alternativa"), "el motivo debe explicar la alternativa");
});
Caso("Asignación: sin vista admisible ni alternativa → rechazada con motivo (§82)", () =>
{
    var it = IntencionesPlaca.Derivar(simple);
    AsignadorVistas.Asignar(it, new List<VistaPlan> { new(IntencionesPlaca.Alzado, false, "", Array.Empty<Lado>()) });
    var x1 = it.Single(i => i.Id == "X1");
    Check(x1.Estado == EstadoIntencion.Rechazada && x1.Motivo!.Contains("ninguna vista"), "X1 debía rechazarse con motivo");
});
Caso("Colocación: §10 horizontales abajo salvo vista vecina → arriba; verticales a la derecha", () =>
{
    var it = IntencionesPlaca.Derivar(conCentral); var pv = IntencionesPlaca.PlanVistas(it);
    AsignadorVistas.Asignar(it, pv); Colocador.Colocar(it, pv, NormaDibujo.Defecto);
    Check(it.Where(i => i.Grupo == "serie-x").All(i => i.Lado == Lado.Arriba), "la serie X debía ir arriba (abajo está el alzado)");
    Check(it.Where(i => i.Grupo == "serie-y").All(i => i.Lado == Lado.Derecha), "la serie Y debía ir a la derecha");
    var sinVecina = new List<VistaPlan> { new(IntencionesPlaca.Planta, false, "", Array.Empty<Lado>()), new(IntencionesPlaca.Alzado, false, "", Array.Empty<Lado>()) };
    var it2 = IntencionesPlaca.Derivar(conCentral); AsignadorVistas.Asignar(it2, sinVecina); Colocador.Colocar(it2, sinVecina, NormaDibujo.Defecto);
    Check(it2.Where(i => i.Grupo == "serie-x").All(i => i.Lado == Lado.Abajo), "sin vista vecina la serie X debía ir abajo (§10)");
});
Caso("Colocación: §11 filas por magnitud, la total por fuera", () =>
{
    var it = IntencionesPlaca.Derivar(conCentral); var pv = IntencionesPlaca.PlanVistas(it);
    AsignadorVistas.Asignar(it, pv); Colocador.Colocar(it, pv, NormaDibujo.Defecto);
    var x = it.Where(i => i.Grupo == "serie-x").OrderBy(i => i.Fila).ToList();
    Check(x.Select(i => i.ValorMm).SequenceEqual(x.Select(i => i.ValorMm).OrderBy(v => v)), "filas no ordenadas por valor");
    Check(x.Last().Feature == "longitud total", "la total debe ser la fila exterior");
    Check(Math.Abs(x[1].DistanciaCm - x[0].DistanciaCm - NormaDibujo.Defecto.PasoFilaCm) < 1e-9, "paso entre filas distinto del de la norma");
});
Caso("Anclas equivalentes: serie X arriba → taladro de la fila superior (auxiliares cortas, §17)", () =>
{
    var it = IntencionesPlaca.Derivar(conCentral); var pv = IntencionesPlaca.PlanVistas(it);
    AsignadorVistas.Asignar(it, pv); Colocador.Colocar(it, pv, NormaDibujo.Defecto);
    var col = it.First(i => i.Grupo == "serie-x" && i.Feature.StartsWith("columna"));
    Check(Math.Abs(col.Anclas[1].Y - (conCentral.W - conCentral.My)) < 1e-9, $"ancla en y={col.Anclas[1].Y}, esperada la fila superior");
    var fila = it.First(i => i.Grupo == "serie-y" && i.Feature.StartsWith("fila"));
    Check(Math.Abs(fila.Anclas[1].X - conCentral.Xs.Last()) < 1e-9, "la serie Y (derecha) debe anclar en la columna derecha");
});
Caso("Norma configurable: cambiar el paso cambia la reserva de espacio (acción 6)", () =>
{
    var it = IntencionesPlaca.Derivar(conCentral); var pv = IntencionesPlaca.PlanVistas(it);
    AsignadorVistas.Asignar(it, pv); Colocador.Colocar(it, pv, NormaDibujo.Defecto);
    var r1 = Colocador.Reserva(it, IntencionesPlaca.Planta, NormaDibujo.Defecto);
    var ancha = NormaDibujo.Defecto with { PasoFilaCm = 1.0 };
    Colocador.Colocar(it, pv, ancha);
    var r2 = Colocador.Reserva(it, IntencionesPlaca.Planta, ancha);
    Check(r2.Arriba > r1.Arriba, "más paso entre filas debe reservar más espacio arriba");
});
Caso("Dirección despejada para Ø: lejos de los taladros vecinos", () =>
{
    var a = Colocador.DireccionDespejada(0, 0, new[] { (10.0, 10.0), (-10.0, 10.0), (-10.0, -10.0) });
    Check(Colocador.DifAng(a, 315) < 1, $"esperado 315°, obtenido {a}°");
});

// Equivalencia con v0.9: las intenciones derivadas coinciden (id y valor) con las cotas que generó v0.9 en el dataset.
var raiz = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", "dataset", "synthetic", "placas"));
if (Directory.Exists(raiz))
{
    Caso($"Equivalencia con las placas v0.9 del dataset ({raiz})", () =>
    {
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var n = 0; var difs = new List<string>();
        foreach (var f in Directory.GetFiles(raiz, "pieza.json", SearchOption.AllDirectories).Where(f => !f.Contains("OldVersions")))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(f));
            var p = doc.RootElement.GetProperty("parametros").Deserialize<PlacaParams>(opts)!;
            var v09 = doc.RootElement.GetProperty("cotas").EnumerateArray()
                .Select(c => $"{c.GetProperty("Id").GetString()}={c.GetProperty("ValorEsperadoMm").GetDouble():0.###}").ToHashSet();
            var v10 = IntencionesPlaca.Derivar(p).Select(i => $"{i.Id}={i.ValorMm:0.###}").ToHashSet();
            if (!v09.SetEquals(v10))
                difs.Add($"{Path.GetFileName(Path.GetDirectoryName(f))}: solo v0.9 [{string.Join(",", v09.Except(v10))}] solo v1.0 [{string.Join(",", v10.Except(v09))}]");
            n++;
        }
        Check(n > 0, "sin placas");
        Check(difs.Count == 0, $"{difs.Count}/{n} placas difieren: {string.Join(" | ", difs.Take(5))}");
        Console.WriteLine($"      {n} placas equivalentes");
    });
}

// Equivalencia del resto de familias (etapa 1): id, valor y feature idénticos a los registros de v0.9.
var dsRoot = Path.GetDirectoryName(raiz)!;
void Equivalencia<T>(string carpeta, Func<T, List<DimensionIntent>> derivar)
{
    var dir = Path.Combine(dsRoot, carpeta);
    if (!Directory.Exists(dir)) return;
    Caso($"Equivalencia con {carpeta} v0.9 (id, valor y feature)", () =>
    {
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var n = 0; var difs = new List<string>();
        foreach (var f in Directory.GetFiles(dir, "pieza.json", SearchOption.AllDirectories).Where(f => !f.Contains("OldVersions")))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(f));
            var p = doc.RootElement.GetProperty("parametros").Deserialize<T>(opts)!;
            var v09 = doc.RootElement.GetProperty("cotas").EnumerateArray()
                .Select(c => $"{c.GetProperty("Id").GetString()}={c.GetProperty("ValorEsperadoMm").GetDouble():0.###}|{c.GetProperty("Feature").GetString()}").ToHashSet();
            var v10 = derivar(p).Select(i => $"{i.Id}={i.ValorMm:0.###}|{i.Feature}").ToHashSet();
            if (!v09.SetEquals(v10))
                difs.Add($"{Path.GetFileName(Path.GetDirectoryName(f))}: solo v0.9 [{string.Join(",", v09.Except(v10))}] solo intenciones [{string.Join(",", v10.Except(v09))}]");
            n++;
        }
        Check(difs.Count == 0, $"{difs.Count}/{n} difieren: {string.Join(" | ", difs.Take(4))}");
        Console.WriteLine($"      {n} piezas equivalentes");
    });
}
Equivalencia<EjeParams>("ejes", IntencionesFamilias.Eje);
Equivalencia<BridaParams>("bridas", IntencionesFamilias.Brida);
Equivalencia<CasquilloParams>("casquillos", IntencionesFamilias.Casquillo);
Equivalencia<EscuadraParams>("escuadras", IntencionesFamilias.Escuadra);
Caso("Casquillo con engrase: la intención C7 exige la vista superior (§7)", () =>
{
    var it = IntencionesFamilias.Casquillo(new CasquilloParams(30, 20, 40, 40, 5, 1, 5, 20));
    var pv = IntencionesFamilias.PlanVistas(it, "superior");
    Check(pv.Select(v => v.Rol).SequenceEqual(new[] { "superior", "corte A-A" }), string.Join(",", pv.Select(v => v.Rol)));
});

Caso("Composición con la vista lateral a la derecha: series X abajo (§10), Y a la izquierda, espesor en horizontal", () =>
{
    var it = IntencionesPlaca.Derivar(simple, alzadoDerecha: true); var pv = IntencionesPlaca.PlanVistas(it, alzadoDerecha: true);
    AsignadorVistas.Asignar(it, pv); Colocador.Colocar(it, pv, NormaDibujo.Defecto);
    Check(it.Where(i => i.Grupo == "serie-x").All(i => i.Lado == Lado.Abajo), "la serie X debía ir abajo (lado preferente libre)");
    Check(it.Where(i => i.Grupo == "serie-y").All(i => i.Lado == Lado.Izquierda), "la serie Y debía ir a la izquierda (derecha ocupada)");
    var e1 = it.Single(i => i.Id == "E1");
    Check(e1.Orientacion == Orientacion.Horizontal && e1.Vista == IntencionesPlaca.Alzado, "espesor horizontal en el alzado");
    var conCorte = IntencionesPlaca.PlanVistas(IntencionesPlaca.Derivar(conCajera, true), true);
    Check(conCorte.Any(v => v.EsCorte), "con cajera el corte se mantiene debajo (la composición a la derecha no aplica)");
});
Console.WriteLine("Perfil de estilo de empresa (V3)");
Caso("Perfil por defecto = SyntheticGen 1.0; un JSON parcial conserva los valores que no fija", () =>
{
    var d = PerfilEstilo.Defecto;
    Check(d.Norma == NormaDibujo.Defecto && d.TextoRadialHorizontal && d.RugosidadGeneralRa == 3.2 && d.Plantilla == null, "el perfil por defecto debe reproducir la v1.0");
    Check(d.ToleranciaGeneral == "UNE-EN 22768-1 (ISO 2768-m)", "tolerancia general por defecto");
    var p = PerfilEstilo.Leer("""{ "Nombre": "Empresa X", "Norma": { "PasoFilaCm": 1.0, "LadoHorizontales": "Arriba" }, "TextoRadialHorizontal": false }""");
    Check(p.Nombre == "Empresa X" && !p.TextoRadialHorizontal, "campos fijados");
    Check(p.Norma.PasoFilaCm == 1.0 && p.Norma.LadoHorizontales == Lado.Arriba, "norma fijada");
    Check(p.Norma.PrimeraFilaCm == 1.2 && p.Norma.LadoVerticales == Lado.Derecha && p.RugosidadGeneralRa == 3.2, "los valores no fijados deben quedar por defecto");
    Check(PerfilEstilo.Leer(p.Escribir()) == p, "escribir y leer debe devolver el mismo perfil");
});
Caso("El perfil no puede bajar de los mínimos de la norma ni usar valores fuera de serie", () =>
{
    var malo = PerfilEstilo.Defecto with { Norma = NormaDibujo.Defecto with { PasoFilaCm = 0.5, LadoHorizontales = Lado.Derecha }, RugosidadGeneralRa = 3.0 };
    var e = malo.Errores();
    Check(e.Count == 3, $"esperados 3 errores (paso < 7 mm, lado de horizontales, Ra fuera de serie): {string.Join(" | ", e)}");
    var lanzado = false;
    try { PerfilEstilo.Leer("""{ "Norma": { "PrimeraFilaCm": 0.8 } }"""); } catch (ArgumentException) { lanzado = true; }
    Check(lanzado, "cargar un perfil con la primera fila a 8 mm debe fallar");
});
Caso("El Colocador aplica el lado preferente del perfil (series X arriba si el perfil lo pide y está libre)", () =>
{
    var perfil = PerfilEstilo.Defecto with { Norma = NormaDibujo.Defecto with { LadoHorizontales = Lado.Arriba, PrimeraFilaCm = 1.0, PasoFilaCm = 0.7 } };
    var it = IntencionesPlaca.Derivar(simple, alzadoDerecha: true); var pv = IntencionesPlaca.PlanVistas(it, alzadoDerecha: true);
    AsignadorVistas.Asignar(it, pv); Colocador.Colocar(it, pv, perfil.Norma);
    var x = it.Where(i => i.Grupo == "serie-x").OrderBy(i => i.Fila).ToList();
    Check(x.All(i => i.Lado == Lado.Arriba), "la serie X debía ir arriba");
    Check(Math.Abs(x[0].DistanciaCm - 1.0) < 1e-9 && Math.Abs(x[1].DistanciaCm - 1.7) < 1e-9, "filas a 10 y 17 mm según el perfil");
});
Caso("DrawingIntent: importancia semántica y prioridad de colocación son independientes", () =>
{
    var it = IntencionesPlaca.Derivar(conCentral);
    var d1 = it.Single(i => i.Id == "D1"); var total1 = it.Single(i => i.Feature == "longitud total");
    Check(d1.Importancia == Importancia.Funcional && d1.PrioridadColocacion == 0 && d1.CosteMovimiento == 3.0, "Ø H7: funcional, se coloca primero y cuesta moverla");
    Check(total1.Importancia == Importancia.Fabricacion && total1.PrioridadColocacion == 1, "longitud total: fabricación");
    var otra = new DimensionIntent { Id = "X", Tipo = TipoCota.Lineal, Feature = "longitud total", ValorMm = 1, Prioridad = "P1", Regla = "r", Norma = "n", PrioridadColocacionFijada = 0 };
    Check(otra.Importancia == Importancia.Fabricacion && otra.PrioridadColocacion == 0, "un estilo puede colocar antes una cota de fabricación sin cambiar su importancia");
});
Caso("DrawingIntent: vistas candidatas con adecuación; la natural primero y la alternativa al final", () =>
{
    var k3 = IntencionesPlaca.Derivar(conCajera).Single(i => i.Id == "K3");
    var c = k3.VistasCandidatas;
    Check(c[0].Vista == IntencionesPlaca.Corte && c[0].Adecuacion == 1.0, "la vista natural de la profundidad es el corte");
    Check(c[^1].Motivo.Contains("alternativa") && c[^1].Adecuacion < c[0].Adecuacion, "la alternativa (nota) es la menos adecuada");
    var e1 = IntencionesPlaca.Derivar(conCajera).Single(i => i.Id == "E1");
    Check(e1.VistasCandidatas.Count == 2 && e1.VistasCandidatas[1].Adecuacion < 1.0, "el espesor admite dos vistas, con distinta adecuación");
});
Caso("DrawingIntent: nivel de cada decisión (restricción / heurística / estilo) y representación", () =>
{
    var it = IntencionesPlaca.Derivar(conCentral);
    var x1 = it.First(i => i.Grupo == "serie-x");
    Check(x1.NivelesDecision["existencia"] == NivelRegla.Restriccion, "que la posición quede definida es una restricción");
    Check(x1.NivelesDecision["colocacion"] == NivelRegla.Estilo && x1.NivelesDecision["referencia"] == NivelRegla.Estilo, "lado, fila y referencia de la serie son estilo");
    Check(it.Single(i => i.Id == "T1").Representacion == "nota" && it.Single(i => i.Id == "S1").Representacion == "simbolo", "una característica no siempre es una cota");
    Check(it.Single(i => i.Id == "RG").NivelesDecision["existencia"] == NivelRegla.Heuristica, "la rugosidad general es práctica habitual, no restricción");
});

Console.WriteLine("Geometría de la hoja (Planos.Geometria, E-069)");
Caso("Cruce de segmentos: cruzarse sí; tocarse en un extremo o ir solapados no", () =>
{
    var h = new Planos.Geometria.Segmento(0, 0, 4, 0);
    Check(Planos.Geometria.Geometria.Cruzan(h, new(2, -1, 2, 1)), "una vertical que atraviesa la horizontal la cruza");
    Check(!Planos.Geometria.Geometria.Cruzan(h, new(0, 0, 0, 3)), "dos líneas que salen del mismo punto (esquina teórica) no se cruzan");
    Check(!Planos.Geometria.Geometria.Cruzan(h, new(2, 0, 2, 3)), "una línea que acaba sobre otra no la cruza");
    Check(!Planos.Geometria.Geometria.Cruzan(h, new(1, 0, 3, 0)), "dos tramos solapados en la misma recta no se cruzan");
    Check(!Planos.Geometria.Geometria.Cruzan(h, new(5, -1, 5, 1)), "una vertical fuera del tramo no lo cruza");
});
Caso("Segmento frente a caja: atravesarla, entrar o tocar el borde cuenta; pasar fuera no", () =>
{
    var c = new Planos.Geometria.Caja(1, 2, 1, 2);
    Check(Planos.Geometria.Geometria.Toca(new Planos.Geometria.Segmento(0, 1.5, 3, 1.5), c), "la atraviesa");
    Check(Planos.Geometria.Geometria.Toca(new Planos.Geometria.Segmento(1.5, 1.5, 5, 5), c), "un extremo dentro");
    Check(Planos.Geometria.Geometria.Toca(new Planos.Geometria.Segmento(0, 2, 3, 2), c), "sobre el borde superior");
    Check(!Planos.Geometria.Geometria.Toca(new Planos.Geometria.Segmento(0, 0, 3, 0.5), c), "pasa por debajo");
    Check(!Planos.Geometria.Geometria.Toca(new Planos.Geometria.Segmento(0, 0, 0.9, 3), c), "pasa por la izquierda");
});
Caso("Cajas: compartir un borde no es solaparse; la holgura sí cuenta", () =>
{
    var a = new Planos.Geometria.Caja(0, 1, 0, 1);
    Check(!a.Toca(new Planos.Geometria.Caja(1, 2, 0, 1)), "dos textos uno junto a otro no chocan");
    Check(a.Toca(new Planos.Geometria.Caja(1.1, 2, 0, 1), 0.2), "a 1 mm, con 2 mm de holgura, chocan");
    Check(a.Dentro(new Planos.Geometria.Caja(0, 1, 0, 1)) && !a.Dentro(new Planos.Geometria.Caja(0.1, 1, 0, 1)), "dentro con los bordes incluidos");
});
Caso("Arcos: la circunferencia en 18 tramos de 20°; el barrido sigue el sentido que pasa por el punto medio", () =>
{
    var l = new List<Planos.Geometria.Segmento>();
    Planos.Geometria.Geometria.Arco(0, 0, 1, 0, 2 * Math.PI, l);
    Check(l.Count == 18, $"circunferencia en {l.Count} tramos");
    Check(Math.Abs(l[^1].X2 - 1) < 1e-9 && Math.Abs(l[^1].Y2) < 1e-9, "la polilínea se cierra");
    var antihorario = Planos.Geometria.Geometria.Barrido(0, 0, (1, 0), (0, 1), (0.7, 0.7));
    var horario = Planos.Geometria.Geometria.Barrido(0, 0, (1, 0), (0, 1), (-0.7, -0.7));
    Check(Math.Abs(antihorario - Math.PI / 2) < 1e-9, "de 0° a 90° pasando por 45°: +90°");
    Check(Math.Abs(horario + 3 * Math.PI / 2) < 1e-9, "de 0° a 90° pasando por 225°: −270°");
});
Caso("Forma de una cota lineal: auxiliares desde la geometría hasta la línea de cota y línea entre sus pies", () =>
{
    // Cota horizontal de 10 a 30 con la línea de cota en y = 5; auxiliares dibujadas de y = 0 a y = 5,3 (con exceso).
    var linea = new Planos.Geometria.Segmento(10, 5, 30, 5);
    var a1 = Planos.Geometria.FormaCota.AnclajeDeAuxiliar(new(10, 0, 10, 5.3), linea);
    var a2 = Planos.Geometria.FormaCota.AnclajeDeAuxiliar(new(30, 5.3, 30, 0), linea);
    Check(a1 == (10, 0) && a2 == (30, 0), "el anclaje es el extremo del lado de la geometría, en cualquier sentido");
    var f = Planos.Geometria.FormaCota.Lineal(a1!.Value, a2!.Value, linea);
    Check(f.Length == 3 && f[0] == new Planos.Geometria.Segmento(10, 0, 10, 5) && f[2] == new Planos.Geometria.Segmento(10, 5, 30, 5), "dos auxiliares y la línea de cota");
    Check(Planos.Geometria.FormaCota.AnclajeDeAuxiliar(new(12, 5, 20, 5), linea) == null, "una «auxiliar» sobre la propia línea no da anclaje");
});
Caso("Forma de una cota lineal (E-094): las auxiliares pasan 0,3 cm la línea de cota; con el texto fuera, la línea llega hasta él", () =>
{
    var linea = new Planos.Geometria.Segmento(10, 5, 30, 5);
    var f = Planos.Geometria.FormaCota.Lineal((10, 0), (30, 0), linea, null, 0.30);
    Check(f[0] == new Planos.Geometria.Segmento(10, 0, 10, 5.3) && f[1] == new Planos.Geometria.Segmento(30, 0, 30, 5.3), "auxiliares hasta y = 5,3");
    Check(f.Length == 3, "con el texto entre las auxiliares no hay prolongación de la línea");
    // Ø h6 de un eje: cota vertical entre las siluetas (y = 20,2 y 22,7) con el texto vertical debajo de la pieza
    var diam = new Planos.Geometria.Segmento(29.5, 20.2, 29.5, 22.7);
    var g = Planos.Geometria.FormaCota.Lineal((29.5, 20.2), (29.5, 22.7), diam, new Planos.Geometria.Caja(29.0, 29.4, 14.6, 19.6), 0.30);
    Check(g.Any(s => Math.Abs(s.X1 - 29.5) < 1e-9 && Math.Abs(Math.Min(s.Y1, s.Y2) - 14.6) < 1e-9 && Math.Abs(Math.Max(s.Y1, s.Y2) - 20.2) < 1e-9),
        "la línea de cota sigue de y = 20,2 hasta el final del texto (14,6)");
});
Caso("Obstáculo: un texto en un hueco interior de la vista no la pisa; uno sobre una línea, sí", () =>
{
    var curvas = new List<Planos.Geometria.Segmento>();
    new Planos.Geometria.CurvaVista(Planos.Geometria.TipoCurva.Circunferencia, null, null, (5, 0), (0, 0)).Tramos(curvas);
    var vista = new Planos.Geometria.Obstaculo(new(-5, 5, -5, 5), curvas);
    Check(!vista.Pisa(new Planos.Geometria.Caja(-1, 1, -0.3, 0.3)), "texto en el centro del agujero");
    Check(vista.Pisa(new Planos.Geometria.Caja(4, 6, -0.3, 0.3)), "texto sobre la circunferencia");
    Check(Planos.Geometria.Obstaculo.Macizo(new(0, 1, 0, 1)).Pisa(new Planos.Geometria.Caja(0.4, 0.6, 0.4, 0.6)), "una nota es maciza");
});
Caso("Hueco libre (E-077): el más cercano a la esquina pedida, sin tocar cajas ni líneas; null si no cabe", () =>
{
    var borde = new Planos.Geometria.Caja(0, 40, 0, 27);
    var vista = new Planos.Geometria.Caja(5, 30, 5, 20);
    var sinLineas = Array.Empty<Planos.Geometria.Segmento>();
    var arriba = Planos.Geometria.Hueco.Buscar(borde, new[] { vista }, sinLineas, 6, 4, Planos.Geometria.Esquina.ArribaDerecha);
    Check(arriba == new Planos.Geometria.Caja(34, 40, 23, 27), $"pegado a la esquina superior derecha: {arriba}");
    var cota = new Planos.Geometria.Segmento(32, 0, 32, 27);     // una línea vertical que corta la franja derecha
    var conLinea = Planos.Geometria.Hueco.Buscar(borde, new[] { vista }, new[] { cota }, 9, 4, Planos.Geometria.Esquina.ArribaDerecha);
    Check(conLinea is { } c && c.Dentro(borde) && !Planos.Geometria.Geometria.Toca(cota, c) && !c.Toca(vista), $"sin tocar la línea ni la vista: {conLinea}");
    var abajoIzq = Planos.Geometria.Hueco.Buscar(borde, new[] { vista }, sinLineas, 4, 4, Planos.Geometria.Esquina.AbajoIzquierda);
    Check(abajoIzq == new Planos.Geometria.Caja(0, 4, 0, 4), $"esquina inferior izquierda: {abajoIzq}");
    Check(Planos.Geometria.Hueco.Buscar(borde, new[] { borde }, sinLineas, 2, 2, Planos.Geometria.Esquina.ArribaDerecha) == null, "hoja llena: null");
});
Caso("Etiquetas de corte (E-092): las cajas cubren las etiquetas medidas en los PDF de Inventor y no la zona del otro lado", () =>
{
    // Etiqueta medida (cm de hoja, sin los márgenes de la fuente): la cubre si alguna caja tapa al menos el 80 % de ella.
    bool Cubierta(List<Planos.Geometria.Caja> cajas, Planos.Geometria.Caja e) => cajas.Any(c =>
        Math.Max(0, Math.Min(c.X1, e.X1) - Math.Max(c.X0, e.X0)) * Math.Max(0, Math.Min(c.Y1, e.Y1) - Math.Max(c.Y0, e.Y0)) >= 0.8 * e.Ancho * e.Alto);
    // PLA-S-0059: línea horizontal, corte debajo
    var placa = Planos.Geometria.EtiquetaCorte.Cajas((4.40, 19.15), (28.60, 19.15), (16.5, 12.0));
    Check(Cubierta(placa, new(3.89, 6.00, 17.46, 17.97)) && Cubierta(placa, new(27.00, 29.11, 17.46, 17.97)), "placa: etiquetas «A / .B4» debajo");
    Check(!placa.Any(c => c.Toca(new Planos.Geometria.Caja(21.0, 30.3, 18.13, 18.16))), "placa: la auxiliar que pasa 0,8 mm por encima de la etiqueta no la toca (era falsa alarma)");
    Check(!placa.Any(c => c.Toca(new Planos.Geometria.Caja(27.5, 29.5, 19.6, 20.6))), "placa: encima de la línea queda libre");
    // BRI-S-0009: línea vertical, corte a la derecha
    var brida = Planos.Geometria.EtiquetaCorte.Cajas((14.0, 24.09), (14.0, 8.90), (28.5, 16.0));
    Check(Cubierta(brida, new(15.10, 17.23, 23.26, 23.78)) && Cubierta(brida, new(15.10, 17.23, 9.07, 9.59)), "brida: etiquetas «A / .C2» a la derecha");
    Check(!brida.Any(c => c.Toca(new Planos.Geometria.Caja(10.5, 12.8, 23.2, 23.9))), "brida: a la izquierda queda libre");
    // Corte justo debajo de una línea vertical (ejes): lado dudoso → a la derecha, como pone Inventor
    var eje = Planos.Geometria.EtiquetaCorte.Cajas((17.5, 27.0), (17.5, 19.0), (17.6, 14.0));
    Check(eje.All(c => c.X0 > 17.5), "eje: a la derecha");
});
Caso("Símbolo de rugosidad (E-093): la caja del texto sale de la posición con el modelo medido; girado bajo una arista inferior", () =>
{
    bool Cerca(Planos.Geometria.Caja a, Planos.Geometria.Caja b) => Math.Abs(a.X0 - b.X0) < 0.05 && Math.Abs(a.X1 - b.X1) < 0.05 && Math.Abs(a.Y0 - b.Y0) < 0.05 && Math.Abs(a.Y1 - b.Y1) < 0.05;
    // CAS-S-0015: posición de la API (9,74; 11,10); texto «Ra 0,8» medido en el PDF, sin márgenes
    Check(Cerca(Planos.Geometria.SimboloRugosidad.CajaTexto(9.74, 11.10, false), new(10.81, 12.09, 11.90, 12.16)), "normal: texto arriba a la derecha");
    // EJE-S-0004: apoyado bajo la silueta inferior, posición (31,033; 20,200); texto medido x 28,51–29,81, y 19,13–19,39
    Check(Cerca(Planos.Geometria.SimboloRugosidad.CajaTexto(31.033, 20.200, true), new(28.51, 29.81, 19.13, 19.39)), "girado: texto abajo a la izquierda");
    // Girado solo si está apoyado (directriz nula) y hay contorno encima y no debajo
    var silueta = new[] { new Planos.Geometria.Segmento(25, 20.2, 35, 20.2), new Planos.Geometria.Segmento(25, 21.8, 35, 21.8) };
    var apoyado = new List<(double X, double Y)> { (30.874, 20.2), (30.875, 20.2) };
    Check(Planos.Geometria.SimboloRugosidad.Girado(apoyado, silueta), "bajo la silueta inferior: girado");
    Check(!Planos.Geometria.SimboloRugosidad.Girado(new List<(double X, double Y)> { (30.874, 21.8), (30.875, 21.8) }, silueta), "sobre la silueta superior: normal");
    Check(!Planos.Geometria.SimboloRugosidad.Girado(new List<(double X, double Y)> { (30.6, 19.45), (29.2, 18.25) }, silueta), "con directriz de verdad: normal");
});
Caso("Licencia (P5, E-096): firmada vale; tocada, de otro producto o caducada, no; sin licencia, prueba de 30 días", () =>
{
    using var clave = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
    var publica = clave.ExportSubjectPublicKeyInfoPem();
    var hoy = new DateOnly(2026, 10, 18);
    var l = new Licencia(Licencia.ProductoActual, "Taller Ejemplo, S.L.", hoy, hoy.AddYears(1));
    var json = LicenciaFirmada.Firmar(l, clave).Escribir();
    Check(Licencias.Comprobar(json, publica, hoy, null).Estado == Licencias.Estado.Licencia, "licencia firmada y vigente");
    Check(Licencias.Comprobar(json.Replace("Taller Ejemplo", "Otro Taller"), publica, hoy, null).Estado == Licencias.Estado.Invalida, "licencia tocada: inválida");
    using var otra = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
    Check(Licencias.Comprobar(json, otra.ExportSubjectPublicKeyInfoPem(), hoy, null).Estado == Licencias.Estado.Invalida, "firmada con otra clave: inválida");
    var ajena = LicenciaFirmada.Firmar(l with { Producto = "Otro producto" }, clave).Escribir();
    Check(Licencias.Comprobar(ajena, publica, hoy, null).Estado == Licencias.Estado.Invalida, "de otro producto: inválida");
    Check(Licencias.Comprobar(json, publica, hoy.AddYears(1).AddDays(1), null).Estado == Licencias.Estado.Caducada, "caducada");
    Check(Licencias.Comprobar("{ no es json", publica, hoy, null).Estado == Licencias.Estado.Invalida, "archivo roto: inválida");
    var prueba = Licencias.Comprobar(null, publica, hoy, null);
    Check(prueba.Estado == Licencias.Estado.Prueba && prueba.Hasta == hoy.AddDays(30) && prueba.Permitido, "sin licencia: prueba de 30 días");
    Check(!Licencias.Comprobar(null, publica, hoy, hoy.AddDays(-31)).Permitido, "prueba terminada: no se permite");
});
Caso("Plantilla (P6, E-097): la fija si está; si no, la del mismo nombre o el mismo tipo de la instalación; nunca una DWG", () =>
{
    const string fija = @"C:\Inventor 2027\en-US\Metric\ISO.idw";
    const string dwg = @"C:\Inventor 2028\es-ES\Metric\ISO.dwg", idw = @"C:\Inventor 2028\es-ES\Metric\ISO.idw";
    Check(Plantillas.Elegir(fija, r => true, () => dwg) == fija, "la fija, si existe");
    // Inventor da la plantilla de dibujo en DWG (así lo hace Inventor 2027): se usa la IDW de la misma carpeta
    Check(Plantillas.Elegir(fija, r => r == idw, () => dwg) == idw, "la IDW junto a la DWG de la instalación");
    const string din = @"C:\Inventor 2028\es-ES\Metric\Standard (DIN).ipt", mm = @"C:\Inventor 2028\es-ES\Metric\Standard (mm).ipt";
    Check(Plantillas.Elegir(@"C:\Inventor 2027\en-US\Metric\Standard (mm).ipt", r => r == mm || r == din, () => din) == mm, "la del mismo nombre antes que la que da la instalación");
    Check(Plantillas.Elegir(@"C:\Inventor 2027\en-US\Metric\Standard (mm).ipt", r => r == din, () => din) == din, "si no hay otra, la que da la instalación");
    bool falla(Func<string?> instalacion) { try { Plantillas.Elegir(fija, r => r == dwg, instalacion); return false; } catch (InvalidOperationException) { return true; } }
    Check(falla(() => dwg), "solo una DWG: error, no se usa");
    Check(falla(() => null) && falla(() => throw new System.Runtime.InteropServices.COMException()) && falla(() => @"C:
o\existe.idw"),
        "sin plantilla (la instalación no da ninguna, falla o da una que no existe): error");
});
Caso("Valores escritos en el plano (E-080): Ø con coma, sin cero, en fracciones de pulgada y en la fuente de símbolos", () =>
{
    bool Igual(IEnumerable<double> a, params double[] b) => a.Count() == b.Length && a.Zip(b).All(p => Math.Abs(p.First - p.Second) < 1e-9);
    Check(Igual(TextoCota.Diametros("4× Ø13,5 pasante"), 13.5), "Ø con coma decimal");
    Check(Igual(TextoCota.Diametros("n8,80 THRUv n15 x 9"), 8.8, 15), "tabla de taladros de Inventor: taladro y avellanado");
    Check(Igual(TextoCota.Diametros("Ø.150 THRU", 25.4), 3.81), "pulgadas sin cero");
    Check(Igual(TextoCota.Diametros("n1/8 THRU", 25.4), 3.175), "fracción de pulgada (antes se leía «1»)");
    Check(Igual(TextoCota.Diametros("n2 3/16", 25.4), (2 + 3.0 / 16) * 25.4), "número mixto");
    Check(Igual(TextoCota.Diametros("Ø20 H7/g6"), 20), "un ajuste no es una fracción");
    Check(TextoCota.Diametros("RANURA DIN 471").Count() == 0 && TextoCota.Diametros("Pintura RAL 9005").Count() == 0, "la n de una palabra no es Ø");
    var lanzado = false;
    try { TextoCota.Numero("3/0"); } catch (FormatException) { lanzado = true; }
    Check(lanzado, "denominador 0: error de lectura, no infinito");
});
Caso("Perfil con isométrica (E-077): por defecto no hay; se lee del JSON y se valida la escala relativa", () =>
{
    Check(PerfilEstilo.Defecto.Isometrica == null, "la v1.0 no lleva isométrica");
    var p = PerfilEstilo.Leer("""{ "Isometrica": { "Esquina": "AbajoDerecha", "EscalaRelativa": 0.5, "Sombreada": true } }""");
    Check(p.Isometrica is { Esquina: EsquinaHoja.AbajoDerecha, EscalaRelativa: 0.5, Sombreada: true }, "campos de la isométrica");
    Check(PerfilEstilo.Leer(p.Escribir()) == p, "escribir y leer debe devolver el mismo perfil");
    Check((PerfilEstilo.Defecto with { Isometrica = new VistaIsometricaPerfil { EscalaRelativa = 2 } }).Errores().Count == 1, "escala relativa > 1: error");
});
Caso("Brida con chaflán en la boca del agujero (E-102): nota C2 solo si lo tiene; sin él, las intenciones de siempre", () =>
{
    var b = new BridaParams(80, 12, 40, 62, 12, 12, 6.5, 71, 30, 0);
    Check(!IntencionesFamilias.Brida(b).Any(i => i.Id == "C2"), "sin chaflán del agujero no hay C2");
    var ci = IntencionesFamilias.Brida(b with { ChaflanInterior = 3 }).SingleOrDefault(i => i.Id == "C2");
    Check(ci is { Tipo: TipoCota.Nota } && Math.Abs(ci.ValorMm - 3) < 1e-9, "con él, una nota de 3 mm");
    Check(IntencionesFamilias.Brida(b).Count + 1 == IntencionesFamilias.Brida(b with { ChaflanInterior = 3 }).Count, "y nada más cambia");
});
Caso("Lado de las series en todas las familias (V3, E-098): por defecto, el de la composición; si el perfil lo pide, el suyo", () =>
{
    var d = PerfilEstilo.Defecto;
    Check(d.LadoSerie(true, Lado.Arriba) == Lado.Arriba && d.LadoSerie(false, Lado.Izquierda) == Lado.Izquierda, "v1.0: la composición de la familia");
    var p = PerfilEstilo.Leer("""{ "Norma": { "LadoHorizontales": "Abajo", "LadoVerticales": "Derecha" }, "LadoHorizontalesEnTodas": true }""");
    Check(p.LadoSerie(true, Lado.Arriba) == Lado.Abajo, "horizontales: las del perfil");
    Check(p.LadoSerie(false, Lado.Izquierda) == Lado.Izquierda, "verticales sin pedirlo: la composición");
    Check(PerfilEstilo.Leer(p.Escribir()) == p, "escribir y leer devuelve el mismo perfil");
});

Caso("Globos del plano de conjunto (E-114): sin solaparse, sin cruzar directrices y fuera de lo ocupado", () =>
{
    var vista = new Planos.Geometria.Caja(10, 30, 10, 20);
    var ocupado = new Planos.Geometria.Caja(29, 34, 8, 12);   // p. ej., otra vista en la esquina inferior derecha
    for (var semilla = 1; semilla <= 20; semilla++)
    {
        var r = new Random(semilla);
        var anclas = new List<(double X, double Y)>();
        for (var i = 0; i < 6 + semilla % 15; i++) anclas.Add((10 + r.NextDouble() * 20, 10 + r.NextDouble() * 10));
        var pos = Planos.Geometria.Globos.Repartir(vista, 1.5, anclas, 1.0, c => !c.Toca(ocupado));
        Check(pos.Count == anclas.Count, "un globo por anclaje");
        var cajas = pos.Select(p => new Planos.Geometria.Caja(p.X - 0.5, p.X + 0.5, p.Y - 0.5, p.Y + 0.5)).ToArray();
        for (var i = 0; i < cajas.Length; i++)
        {
            Check(!cajas[i].Toca(vista), $"semilla {semilla}: el globo {i + 1} no pisa la vista");
            Check(!cajas[i].Toca(ocupado), $"semilla {semilla}: el globo {i + 1} no pisa lo ocupado");
            for (var j = i + 1; j < cajas.Length; j++)
            {
                Check(!cajas[i].Toca(cajas[j]), $"semilla {semilla}: los globos {i + 1} y {j + 1} no se solapan");
                Check(!Planos.Geometria.Globos.SeCruzan(new Planos.Geometria.Segmento(pos[i].X, pos[i].Y, anclas[i].X, anclas[i].Y), new Planos.Geometria.Segmento(pos[j].X, pos[j].Y, anclas[j].X, anclas[j].Y)),
                    $"semilla {semilla}: las directrices {i + 1} y {j + 1} no se cruzan");
            }
        }
    }
    var uno = Planos.Geometria.Globos.Repartir(vista, 1.5, new[] { (29.0, 15.0) }, 1.0);
    Check(Math.Abs(uno[0].X - 31.5) < 1e-9 && Math.Abs(uno[0].Y - 15) < 1e-9, "un globo solo: en el lado de su anclaje");
});

Caso("Hueco libre para la isométrica (E-115): el mayor rectángulo sin tocar lo ocupado", () =>
{
    var util = new Planos.Geometria.Caja(0, 40, 0, 28);
    // Vistas a la izquierda y lista de piezas alta en la columna de la derecha: el hueco grande queda abajo a la izquierda.
    var ocupadas = new[] { new Planos.Geometria.Caja(0, 22, 12, 28), new Planos.Geometria.Caja(28, 40, 0, 28) };
    var r = Planos.Geometria.Huecos.MejorPara(util, ocupadas, 10, 8);
    Check(r is not null, "hay hueco");
    var (h, f) = r!.Value;
    Check(!ocupadas.Any(c => h.Toca(c)) && h.Dentro(util), "el hueco no toca lo ocupado y está en la hoja");
    Check(Math.Abs(f - 1.5) < 1e-9, $"factor 1,5 (12 de alto / 8), no {f}");
    Check(Math.Abs(h.X0) < 1e-9 && Math.Abs(h.X1 - 28) < 1e-9 && Math.Abs(h.Y1 - 12) < 1e-9, $"hueco 0..28 × 0..12, no {h}");
    Check(Planos.Geometria.Huecos.MejorPara(util, new[] { util }, 10, 8) is null, "sin hueco si todo está ocupado");
});

Caso("Corte de los componentes ocultos (E-115): por el centro de los componentes, no por su borde", () =>
{
    // Trituradora Pro (mm): acoplamiento ±157 con dos apariciones, dos casquillos cónicos ±79 y tuercas a −87..−63.
    // Contando cajas cortadas, el corte iba a −75 y rozaba el borde de los casquillos, que seguían sin verse.
    var rangos = new List<(int, double, double)> { (0, -157, 157), (0, -157, 157), (1, -79, 79), (2, -79, 79), (3, -87, -63), (3, -84, -66) };
    var y = Planos.Geometria.Cortes.MejorAltura(rangos, -800, 700);
    Check(y is not null && Math.Abs(y.Value) < 1e-9, $"corte por el eje (0), no {y}");
    Check(Planos.Geometria.Cortes.MejorAltura(rangos, 200, 700) is null, "ningún centro dentro del intervalo");
    var solo = Planos.Geometria.Cortes.MejorAltura(new List<(int, double, double)> { (0, 529, 532) }, 0, 600);
    Check(solo is not null && Math.Abs(solo.Value - 530.5) < 1e-9, "una chapa fina: por su centro");
});

Caso("Perfil de norma separado del estilo (E-118): solo ISO, primer diedro y mm; ediciones sin inventar", () =>
{
    var n = PerfilNorma.Iso;
    Check(n.Errores().Count == 0, "el perfil ISO es válido");
    Check(n.PrimeraFilaMinCm == 1.0 && n.PasoFilaMinCm == 0.7 && n.ReglasObligatorias.Contains("R-G3"), "mínimos de §12 y R-G3");
    // Lo que no se implementa se rechaza con un mensaje claro, al cargar el perfil de la empresa.
    foreach (var (json, palabra) in new[] { ("""{ "Normas": { "Sistema": "ASME" } }""", "ASME"),
                                            ("""{ "Normas": { "Proyeccion": "TercerDiedro" } }""", "tercer diedro"),
                                            ("""{ "Normas": { "Unidades": "in" } }""", "milímetros"),
                                            ("""{ "Normas": { "PasoFilaMinCm": 0.5 } }""", "7 mm") })
    {
        string? mensaje = null;
        try { PerfilEstilo.Leer(json); } catch (ArgumentException ex) { mensaje = ex.Message; }
        Check(mensaje != null && mensaje.Contains(palabra), $"se rechaza {json} con un mensaje que dice «{palabra}» ({mensaje})");
    }
    // Una norma más exigente que la ISO sí vale, y sube el mínimo que se comprueba en el estilo.
    var exigente = PerfilNorma.DePerfil("""{ "Normas": { "PrimeraFilaMinCm": 1.5 } }""");
    Check(exigente.PrimeraFilaMinCm == 1.5 && PerfilEstilo.Defecto.Errores(exigente).Count == 1, "una primera fila de 12 mm no llega a un mínimo de 15 mm");
    // Ediciones: la ISO comprobada; la UNE, pendiente mientras no se compruebe en AENORmás.
    Check(n.Edicion("UNE-EN ISO 129-1")?.EdicionIso == "ISO 129-1:2018", "ISO 129-1:2018");
    Check(n.Edicion("UNE-EN ISO 1302") is { Anulada: true }, "la ISO 1302 está anulada");
    Check(n.Edicion("UNE-EN 22768-1") is { EnRevision: true }, "la ISO 2768-1 está en revisión");
    Check(n.Ediciones.Count > 10 && n.Ediciones.All(e => e.EdicionUne != null && (e.EdicionUne.Contains("PENDIENTE") || e.EdicionUne.Contains("no tiene"))),
        "ninguna edición UNE escrita sin comprobar");
    // Tolerancias generales admitidas (ISO 2768-1, clases f, m, c, v).
    Check(n.ToleranciaAdmitida("UNE-EN 22768-1 (ISO 2768-m)") && n.ToleranciaAdmitida("ISO 2768-mK") && !n.ToleranciaAdmitida("ISO 2768-x")
          && !n.ToleranciaAdmitida("DIN 7168-m") && !n.ToleranciaAdmitida(null), "clases de la ISO 2768");
    Check(PerfilEstilo.DeclaraTolerancia("""{ "ToleranciaGeneral": "UNE-EN 22768-1 (ISO 2768-f)" }""") && !PerfilEstilo.DeclaraTolerancia("""{ "Nombre": "X" }"""),
        "se distingue si el perfil declara la tolerancia general");
    // Los perfiles de siempre se cargan igual: sin objeto «Normas», el perfil de norma es el ISO.
    var raiz = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
    foreach (var f in Directory.GetFiles(Path.Combine(raiz, "cad", "perfiles"), "*.json"))
    {
        var json = File.ReadAllText(f);
        Check(PerfilNorma.DePerfil(json) == PerfilNorma.Iso, $"{Path.GetFileName(f)}: norma ISO");
        var p = PerfilEstilo.Leer(json);
        Check(PerfilEstilo.Leer(p.Escribir()) == p, $"{Path.GetFileName(f)}: se carga igual");
    }
});

Caso("Tornillería y ejes sin cortar a lo largo (E-119): por su nombre y solo en los cortes longitudinales", () =>
{
    // Nombres de verdad de los conjuntos de prueba y de la tornillería propia.
    foreach (var n in new[] { "hex bolt gradeb_din_DIN EN 24015 - M10 x 40 x 40-N", "hex nut gradec_iso_ISO - 4034 - M8 - S", "EXTPRO-V1 31 M8 Nut_90591A161",
                              "plain washer normal grade a_iso_Washer ISO 7089 - 16", "91274A118_COATED ALLOY STEEL SOCKET HEAD CAP SCREW", "SOP-005 Eje",
                              "Tornillo hexagonal M8 x 20", "Passfeder DIN 6885", "Zylinderstift ISO 2338", "Welle" })
        Check(Planos.Geometria.Cortes.NoSeCorta(n), $"«{n}» no se corta a lo largo");
    foreach (var n in new[] { "SOP-001 Base", "SHRPRO-V1 1000.01-A Coupling cover", "Bearing-coupling spacer 10mm", "Keyway plate", "Spinning disc", "ejemplo", "Box assembly" })
        Check(!Planos.Geometria.Cortes.NoSeCorta(n), $"«{n}» se corta");
    // Corte horizontal (normal Z): un tornillo horizontal (lado largo en X) se corta a lo largo y uno vertical, de través;
    // una arandela horizontal (espesor en Z) se corta de través y una vertical (espesor en X), a lo largo.
    Check(Planos.Geometria.Cortes.Longitudinal(40, 13, 13, 0, 0, 1), "tornillo horizontal: longitudinal");
    Check(!Planos.Geometria.Cortes.Longitudinal(13, 13, 40, 0, 0, 1), "tornillo vertical: transversal");
    Check(!Planos.Geometria.Cortes.Longitudinal(16, 16, 1.6, 0, 0, 1), "arandela tumbada: transversal");
    Check(Planos.Geometria.Cortes.Longitudinal(1.6, 16, 16, 0, 0, 1), "arandela de canto: longitudinal");
    Check(Planos.Geometria.Cortes.Longitudinal(10, 10, 10, 0, 0, 1), "sin eje claro: se trata como longitudinal");
});

Caso("Huecos no circulares de las chapas (E-121): ventanas, colisos, entallas y esquinas recortadas a partir de paredes y arcos", () =>
{
    var placa = (0.0, 200.0, 0.0, 100.0);
    Planos.Geometria.Recortes.Pared PU(double u0, double u1, double v) => new(u0, u1, v, v);   // pared a lo largo de U
    Planos.Geometria.Recortes.Pared PV(double v0, double v1, double u) => new(u, u, v0, v1);   // pared a lo largo de V
    // Ventana 40 × 20 con R3, centrada en (60, 50): las paredes acaban donde empiezan los arcos de las esquinas.
    var v = Planos.Geometria.Recortes.Clasificar(new[] { PU(43, 77, 40), PU(43, 77, 60), PV(43, 57, 40), PV(43, 57, 80) },
        new[] { (43.0, 43.0, 3.0), (77.0, 43.0, 3.0), (43.0, 57.0, 3.0), (77.0, 57.0, 3.0) }, placa, 0.01);
    Check(v is { Tipo: "ventana" } && Math.Abs(v.X - 60) < 1e-9 && Math.Abs(v.Y - 50) < 1e-9 && Math.Abs(v.W - 40) < 1e-9 && Math.Abs(v.H - 20) < 1e-9 && Math.Abs(v.R - 3) < 1e-9, $"ventana 40 × 20 R3 en (60, 50), no {v}");
    // Ventana de esquinas vivas.
    var viva = Planos.Geometria.Recortes.Clasificar(new[] { PU(100, 130, 20), PU(100, 130, 30), PV(20, 30, 100), PV(20, 30, 130) }, Array.Empty<(double, double, double)>(), placa, 0.01);
    Check(viva is { Tipo: "ventana", R: 0 }, $"ventana de esquinas vivas, no {viva}");
    // Coliso 30 × 10 horizontal centrado en (150, 70).
    var col = Planos.Geometria.Recortes.Clasificar(new[] { PU(140, 160, 65), PU(140, 160, 75) }, new[] { (140.0, 70.0, 5.0), (160.0, 70.0, 5.0) }, placa, 0.01);
    Check(col is { Tipo: "coliso" } && Math.Abs(col.W - 30) < 1e-9 && Math.Abs(col.H - 10) < 1e-9 && Math.Abs(col.R - 5) < 1e-9, $"coliso 30 × 10, no {col}");
    // Entalla en el canto inferior: 20 de ancho y 12 de fondo, centrada en X = 30, con R2 en los rincones del fondo.
    var ent = Planos.Geometria.Recortes.Clasificar(new[] { PV(0, 10, 20), PV(0, 10, 40), PU(22, 38, 12) }, new[] { (22.0, 10.0, 2.0), (38.0, 10.0, 2.0) }, placa, 0.01);
    Check(ent is { Tipo: "entalla", Canto: "inferior" } && Math.Abs(ent.X - 30) < 1e-9 && Math.Abs(ent.Y) < 1e-9 && Math.Abs(ent.W - 20) < 1e-9 && Math.Abs(ent.H - 12) < 1e-9, $"entalla inferior 20 × 12 en X = 30, no {ent}");
    // Entalla en el canto derecho, sin radios: ancho a lo largo del canto (V), fondo hacia dentro (U).
    var der = Planos.Geometria.Recortes.Clasificar(new[] { PU(185, 200, 40), PU(185, 200, 56), PV(40, 56, 185) }, Array.Empty<(double, double, double)>(), placa, 0.01);
    Check(der is { Tipo: "entalla", Canto: "derecho" } && Math.Abs(der.W - 16) < 1e-9 && Math.Abs(der.H - 15) < 1e-9 && Math.Abs(der.Y - 48) < 1e-9, $"entalla derecha 16 × 15 en Y = 48, no {der}");
    // Esquina recortada (superior izquierda, como en las chapas laterales de la trituradora v2.0): 25,5 × 52,5, sin radio.
    var esq = Planos.Geometria.Recortes.Clasificar(new[] { PV(47.5, 100, 25.5), PU(0, 25.5, 47.5) }, Array.Empty<(double, double, double)>(), placa, 0.01);
    Check(esq is { Tipo: "esquina", Canto: "esquina superior izquierda" } && Math.Abs(esq.X) < 1e-9 && Math.Abs(esq.Y - 100) < 1e-9 && Math.Abs(esq.W - 25.5) < 1e-9 && Math.Abs(esq.H - 52.5) < 1e-9,
        $"esquina superior izquierda 25,5 × 52,5, no {esq}");
    var esqR = Planos.Geometria.Recortes.Clasificar(new[] { PV(0, 17, 180), PU(183, 200, 20) }, new[] { (183.0, 17.0, 3.0) }, placa, 0.01);
    Check(esqR is { Tipo: "esquina", Canto: "esquina inferior derecha" } && Math.Abs(esqR.W - 20) < 1e-9 && Math.Abs(esqR.H - 20) < 1e-9 && Math.Abs(esqR.R - 3) < 1e-9, $"esquina inferior derecha 20 × 20 R3, no {esqR}");
    // Lo que no es rectangular no se reconoce: una L, radios distintos, una pared fuera de los lados.
    Check(Planos.Geometria.Recortes.Clasificar(new[] { PU(40, 80, 40), PU(40, 60, 60), PV(40, 60, 40), PV(40, 50, 80), PU(60, 80, 50), PV(50, 60, 60) }, Array.Empty<(double, double, double)>(), placa, 0.01) is null, "un hueco en L no es una ventana");
    Check(Planos.Geometria.Recortes.Clasificar(new[] { PU(43, 77, 40), PU(43, 77, 60), PV(43, 57, 40), PV(43, 57, 80) },
        new[] { (43.0, 43.0, 3.0), (77.0, 43.0, 2.0), (43.0, 57.0, 3.0), (77.0, 57.0, 3.0) }, placa, 0.01) is null, "radios distintos: no");
});

Caso("Esquinas escalonadas de las chapas de unión por dientes (E-122): esquinas recortadas anidadas", () =>
{
    Planos.Geometria.Recortes.Pared PU(double u0, double u1, double v) => new(u0, u1, v, v);
    Planos.Geometria.Recortes.Pared PV(double v0, double v1, double u) => new(u, u, v0, v1);
    // Chapa lateral 161 × 135 de la trituradora v2.0, esquina inferior izquierda: cuerpo a 6 mm del canto izquierdo, pestaña
    // lateral hasta Y = 57,5 y primer diente del canto inferior desde X = 15,5 (cuerpo a 3 mm del canto inferior).
    var placa = (0.0, 161.0, 0.0, 135.0);
    var e = Planos.Geometria.Recortes.Escalera(new[] { PV(3, 57.5, 6), PV(0, 3, 15.5), PU(0, 6, 57.5), PU(6, 15.5, 3) }, Array.Empty<(double, double, double)>(), placa, 0.01);
    Check(e is { Count: 2 } && e.All(r => r.Tipo == "esquina" && r.Canto == "esquina inferior izquierda" && r.X == 0 && r.Y == 0)
          && Math.Abs(e[0].W - 6) < 1e-9 && Math.Abs(e[0].H - 57.5) < 1e-9 && Math.Abs(e[1].W - 15.5) < 1e-9 && Math.Abs(e[1].H - 3) < 1e-9,
        $"esquina inferior izquierda 6 × 57,5 y 15,5 × 3, no {(e == null ? "null" : string.Join("; ", e))}");
    // La misma escalera en la esquina superior derecha (simétrica): las medidas son las mismas, desde esa esquina.
    var d = Planos.Geometria.Recortes.Escalera(new[] { PV(77.5, 132, 155), PV(132, 135, 145.5), PU(155, 161, 77.5), PU(145.5, 155, 132) }, Array.Empty<(double, double, double)>(), placa, 0.01);
    Check(d is { Count: 2 } && d[0].Canto == "esquina superior derecha" && d[0].X == 161 && d[0].Y == 135
          && Math.Abs(d[0].W - 6) < 1e-9 && Math.Abs(d[0].H - 57.5) < 1e-9 && Math.Abs(d[1].W - 15.5) < 1e-9 && Math.Abs(d[1].H - 3) < 1e-9,
        $"esquina superior derecha 6 × 57,5 y 15,5 × 3, no {(d == null ? "null" : string.Join("; ", d))}");
    // Una pared partida en dos caras del mismo plano cuenta como una.
    var p2 = Planos.Geometria.Recortes.Escalera(new[] { PV(3, 30, 6), PV(30, 57.5, 6), PV(0, 3, 15.5), PU(0, 6, 57.5), PU(6, 15.5, 3) }, Array.Empty<(double, double, double)>(), placa, 0.01);
    Check(p2 is { Count: 2 }, "pared partida en dos caras: la misma escalera");
    // Lo que no baja en escalera no se reconoce: un diente que vuelve a salir (la pared horizontal no encadena).
    Check(Planos.Geometria.Recortes.Escalera(new[] { PV(3, 57.5, 6), PV(3, 5, 12), PV(0, 5, 15.5), PU(0, 6, 57.5), PU(6, 12, 3), PU(12, 15.5, 5) }, Array.Empty<(double, double, double)>(), placa, 0.01) is null,
        "un escalón que vuelve a subir no es una escalera");
    // Ni un hueco que solo toca un canto.
    Check(Planos.Geometria.Recortes.Escalera(new[] { PV(3, 57.5, 26), PV(0, 3, 35.5), PU(20, 26, 57.5), PU(26, 35.5, 3), PV(3, 57.5, 20) }, Array.Empty<(double, double, double)>(), placa, 0.01) is null,
        "un hueco abierto en un solo canto no es una esquina escalonada");
});

Console.WriteLine($"{total - fallos}/{total} casos correctos");
return fallos == 0 ? 0 : 1;
