using System.Security.Cryptography;
using SyntheticGen;

// Herramienta del AUTOR para las licencias del producto (P5, E-096). No va en el producto.
//   claves <carpeta>                                         crea clave_privada.pem y clave_publica.pem
//   emitir <clave_privada.pem> <cliente> <AAAA-MM-DD> <licencia.json> [notas]
//                                                            emite una licencia hasta esa fecha
//   verificar <licencia.json> <clave_publica.pem>            dice si la licencia es válida y hasta cuándo
// La clave privada no se sube nunca al repositorio: sin ella no se pueden emitir licencias, así que conviene guardar una
// copia. La pública se copia en cad/tools/SyntheticGen.AddIn/ClavePublica.cs para que el complemento compruebe las licencias.
static int Uso()
{
    Console.Error.WriteLine("Uso: Licencias claves <carpeta> | emitir <clave_privada.pem> <cliente> <AAAA-MM-DD> <licencia.json> [notas] | verificar <licencia.json> <clave_publica.pem>");
    return 2;
}

if (args.Length == 0) return Uso();
switch (args[0])
{
    case "claves" when args.Length == 2:
    {
        Directory.CreateDirectory(args[1]);
        var privada = Path.Combine(args[1], "clave_privada.pem");
        if (File.Exists(privada)) { Console.Error.WriteLine($"Ya existe {privada}: no se sobrescribe."); return 1; }
        using var k = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        File.WriteAllText(privada, k.ExportPkcs8PrivateKeyPem());
        File.WriteAllText(Path.Combine(args[1], "clave_publica.pem"), k.ExportSubjectPublicKeyInfoPem());
        Console.WriteLine($"Claves creadas en {args[1]}. Guarda una copia de clave_privada.pem y no la subas al repositorio.");
        return 0;
    }
    case "emitir" when args.Length is 5 or 6:
    {
        using var k = Licencias.ClaveDePem(File.ReadAllText(args[1]));
        var caduca = DateOnly.Parse(args[3]);
        var l = new Licencia(Licencia.ProductoActual, args[2], DateOnly.FromDateTime(DateTime.Today), caduca, args.Length == 6 ? args[5] : null);
        File.WriteAllText(args[4], LicenciaFirmada.Firmar(l, k).Escribir());
        Console.WriteLine($"Licencia de {l.Cliente} hasta el {caduca:dd/MM/yyyy}: {args[4]}");
        return 0;
    }
    case "verificar" when args.Length == 3:
    {
        var r = Licencias.Comprobar(File.ReadAllText(args[1]), File.ReadAllText(args[2]), DateOnly.FromDateTime(DateTime.Today), null);
        Console.WriteLine($"{r.Estado}: {r.Mensaje}");
        return r.Estado == Licencias.Estado.Licencia ? 0 : 1;
    }
    default:
        return Uso();
}
