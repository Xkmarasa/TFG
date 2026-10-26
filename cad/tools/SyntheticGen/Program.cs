using System.Text.Json;
using Inventor;
using Path = System.IO.Path;
using File = System.IO.File;
using SyntheticGen;

void Log(string m) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {m}");

var mode = args.Length > 0 ? args[0] : "--help";
Opciones.V09 = args.Contains("--v09");
Opciones.Producto = args.Contains("--producto");
Opciones.SinOptimizador = args.Contains("--sin-optimizador") || Opciones.Producto;
var iPerfil = Array.IndexOf(args, "--perfil");
if (iPerfil >= 0)
{
    Opciones.CargarPerfil(Path.GetFullPath(args[iPerfil + 1]));
    Log($"Perfil de estilo: {Opciones.Perfil.Nombre} · normas {Opciones.Norma.Sistema}, {Opciones.Norma.Proyeccion}, {Opciones.Norma.Unidades}"
        + (Opciones.ToleranciaDeclarada ? "" : " · el perfil no declara la tolerancia general"));
    args = args.Where((_, j) => j != iPerfil && j != iPerfil + 1).ToArray();
}
if (mode == "--muestras")
{
    // --muestras <eje|brida|placa> <n>: solo parámetros, sin Inventor (para revisar la distribución)
    IFamilia f = args[1] switch { "eje" => new FamiliaEje(), "brida" => new FamiliaBrida(), "escuadra" => new FamiliaEscuadra(), "casquillo" => new FamiliaCasquillo(), _ => new FamiliaPlaca() };
    for (var i = 1; i <= int.Parse(args[2]); i++)
        Console.WriteLine(JsonSerializer.Serialize(f.Sample(new Random(Batch.SeedFor(f.Codigo, i)))));
    return;
}
if (mode == "--intenciones")
{
    // Sin Inventor: completa las intenciones de los pieza.json existentes con el DrawingIntent formal.
    IntencionesJson.Run(Path.GetFullPath(args[1]), Log);
    return;
}
var app = Inv.Connect(Log);
switch (mode)
{
#if !PRODUCTO
    // Herramientas de investigación del TFG con código reutilizado de 3DDescomposer (no están en el producto, E-069).
    case "--qa":
        Qa.Run(app, Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--reqa":
        ReQa.Run(app, Path.GetFullPath(args[1]), Log);
        break;
#endif
    case "--control":
        // --control <carpeta>: vuelve a medir los planos con el control propio del producto (E-069) y lo guarda en «control».
        ReQa.Run(app, Path.GetFullPath(args[1]), Log, control: true);
        break;
    case "--revisar":
        // --revisar <carpeta|plano.idw> <salida>: revisor automático de planos existentes (V8, E-073), con código propio.
        Revisor.Run(app, Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--inyectar-defectos":
        // --inyectar-defectos <carpeta> <salida> [semilla] [tipo,tipo…]: copias de planos propios con un defecto conocido cada una (E-073).
        Defectos.Run(app, Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), args.Length > 3 && int.TryParse(args[3], out var sd) ? sd : 1, Log,
            args.Length > 4 ? args[4].Split(',') : null);
        break;
    case "--asociar":
        // --asociar <plano.idw>: sonda de la asociación de cotas y notas con los cilindros del modelo (E-074).
        Asociacion.Sonda(app, Path.GetFullPath(args[1]), Log);
        break;
    case "--estilo":
        // --estilo <carpeta> [<salida>]: evidencias de estilo para aprender el perfil (V6), con código propio (E-069).
        EstiloPlano.Run(app, Path.GetFullPath(args[1]), Log, args.Length > 2 ? Path.GetFullPath(args[2]) : null);
        break;
#if !PRODUCTO
    case "--huella":
        Huella.Run(app, Path.GetFullPath(args[1]), Log, args.Length > 2 ? Path.GetFullPath(args[2]) : null);
        break;
#endif
    case "--piezas-aleatorias":
        PiezasAleatorias.Run(app, int.Parse(args[1]), Path.GetFullPath(args[2]), args.Length > 3 ? int.Parse(args[3]) : 20261008, Log);
        break;
    case "--piezas-genericas":
        PiezasGenericas.Run(app, int.Parse(args[1]), Path.GetFullPath(args[2]), args.Length > 3 ? int.Parse(args[3]) : 20261009, Log);
        break;
    case "--chapas-genericas":
        PiezasGenericas.Run(app, int.Parse(args[1]), Path.GetFullPath(args[2]), args.Length > 3 ? int.Parse(args[3]) : 20261010, Log, soloChapas: true);
        break;
    case "--imagenes-piezas":
        PiezasGenericas.Imagenes(app, Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--etiquetar-lectura":
        EtiquetasLectura.Run(app, Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--caras":
        Caras.Run(app, Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--detectar":
        PlanoPieza.DetectarTodas(app, Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--plano-auto":
        PlanoPieza.PlanoAuto(app, Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--placa-json":
    {
        // --placa-json <parametros.json> <pieza.ipt>: construye una placa con esos parámetros (depuración, E-121).
        var pp = System.Text.Json.JsonSerializer.Deserialize<PlacaParams>(File.ReadAllText(Path.GetFullPath(args[1])))!;
        Placa.BuildPart(app, pp, Path.GetFullPath(args[2]), Log).Close(true);
        Log("placa construida: " + args[2]);
        break;
    }
    case "--placas-huecos":
        // --placas-huecos <carpeta> <n> [semilla]: chapas propias con ventanas, colisos y entallas; lectura y plano (E-121).
        PlacasHuecos.Run(app, Path.GetFullPath(args[1]), int.Parse(args[2]), args.Length > 3 ? int.Parse(args[3]) : 1, Log);
        break;
    case "--conjunto-demo":
        // --conjunto-demo <carpeta>: soporte de eje con piezas propias, sus planos de pieza y su plano de montaje (E-117).
        ConjuntoDemo.Run(app, Path.GetFullPath(args[1]), Log);
        break;
    case "--plano-conjunto":
        // --plano-conjunto <conjunto.iam|carpeta> <salida>: plano de montaje con vistas, lista de piezas y globos (E-114).
        PlanoConjunto.Run(app, Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--leer-eje" or "--leer-casquillo" or "--leer-placa" or "--leer-brida" or "--leer-escuadra":
        PlanoPieza.Leer(app, mode[7..], Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--plano-eje" or "--plano-casquillo" or "--plano-placa" or "--plano-brida" or "--plano-escuadra":
        PlanoPieza.Plano(app, mode[8..], Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--probe-hole":
        ProbeHole.Run(app, Log);
        break;
    case "--probe":
        Probe.Run(app, Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Log);
        break;
    case "--test-eje":
    {
        var seed = int.Parse(args[1]); var outDir = Path.GetFullPath(args[2]);
        Directory.CreateDirectory(outDir);
        var p = Eje.Sample(new Random(seed));
        Log("Parámetros: " + JsonSerializer.Serialize(p));
        var part = Eje.BuildPart(app, p, Path.Combine(outDir, $"eje_{seed}.ipt"), Log);
        var k = EjeDrawing.Build(app, part, p, $"test-{seed}", Log);
        k.SaveAndPdf(Path.Combine(outDir, $"eje_{seed}.idw"), Path.Combine(outDir, $"eje_{seed}.pdf"));
        foreach (var r in k.Records) Log($"  {r.Id,-4} {r.Tipo,-8} esp={r.ValorEsperadoMm,7} med={r.ValorMedidoMm,7} ok={r.Ok} · {r.Feature}");
        k.Doc.Close(true); part.Close(true);
        break;
    }
    case "--lote":
    {
        // --lote <eje|brida|placa> <desde> <hasta> <carpeta_salida>
        IFamilia fam = args[1] switch { "eje" => new FamiliaEje(), "brida" => new FamiliaBrida(), "placa" => new FamiliaPlaca(), "escuadra" => new FamiliaEscuadra(), "casquillo" => new FamiliaCasquillo(), "placa-general" => new FamiliaPlacaGeneral(), _ => throw new ArgumentException("familia desconocida: " + args[1]) };
        Batch.Run(fam, int.Parse(args[2]), int.Parse(args[3]), Path.GetFullPath(args[4]), Log, args.Contains("--rehacer"));
        break;
    }
    default:
        Console.WriteLine("Uso: SyntheticGen --probe <pieza.ipt> <salida.idw> | --test-eje <semilla> <carpeta>");
        break;
}
