using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SyntheticGen;

/// <summary>
/// Licencia de uso del producto (tarea P5, E-096): a quién se concede y hasta cuándo. La firma el autor con su clave privada
/// (herramienta cad/tools/Licencias) y el complemento la comprueba con la clave pública que lleva dentro. Así no hace falta
/// conexión ni servidor. La tienda de Autodesk tiene su propio servicio de derechos de uso; esto sirve para las ventas
/// directas y los pilotos. Los términos de la licencia (qué puede hacer el cliente) son del autor con su asesor.
/// </summary>
public sealed record Licencia(string Producto, string Cliente, DateOnly Emitida, DateOnly Caduca, string? Notas = null)
{
    public const string ProductoActual = "Planos TFG";

    /// <summary>Lo que se firma: los campos en un orden fijo, para que la firma no dependa del formato del JSON.</summary>
    public string Canonico() => string.Join("\n", "licencia-1", Producto, Cliente, Emitida.ToString("yyyy-MM-dd"),
        Caduca.ToString("yyyy-MM-dd"), Notas ?? "");
}

/// <summary>Licencia con su firma (ECDSA P-256 sobre SHA-256, en base64), tal como se guarda en licencia.json.</summary>
public sealed record LicenciaFirmada(Licencia Licencia, string Firma)
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static LicenciaFirmada Firmar(Licencia l, ECDsa clavePrivada) =>
        new(l, Convert.ToBase64String(clavePrivada.SignData(Encoding.UTF8.GetBytes(l.Canonico()), HashAlgorithmName.SHA256)));

    public bool FirmaValida(ECDsa clavePublica)
    {
        try { return clavePublica.VerifyData(Encoding.UTF8.GetBytes(Licencia.Canonico()), Convert.FromBase64String(Firma), HashAlgorithmName.SHA256); }
        catch { return false; }
    }

    public string Escribir() => JsonSerializer.Serialize(this, Json);

    public static LicenciaFirmada? Leer(string json)
    {
        try { return JsonSerializer.Deserialize<LicenciaFirmada>(json, Json); } catch { return null; }
    }
}

/// <summary>
/// Decide si se puede usar el producto: con una licencia válida y vigente, sí; sin licencia, durante un periodo de prueba
/// contado desde el primer uso; con una licencia falsificada, caducada o de otro producto, o con la prueba terminada, no.
/// </summary>
public static class Licencias
{
    public const int DiasDePrueba = 30;

    public enum Estado { Licencia, Prueba, Caducada, PruebaTerminada, Invalida }

    public sealed record Resultado(Estado Estado, string Mensaje, DateOnly? Hasta)
    {
        public bool Permitido => Estado is Estado.Licencia or Estado.Prueba;
    }

    public static ECDsa ClaveDePem(string pem)
    {
        var k = ECDsa.Create();
        k.ImportFromPem(pem);
        return k;
    }

    /// <param name="jsonLicencia">Contenido de licencia.json, o null si no hay.</param>
    /// <param name="clavePublicaPem">Clave pública del autor.</param>
    /// <param name="hoy">Fecha de hoy.</param>
    /// <param name="primerUso">Fecha del primer uso registrada en el equipo, o null si es el primero.</param>
    public static Resultado Comprobar(string? jsonLicencia, string clavePublicaPem, DateOnly hoy, DateOnly? primerUso)
    {
        if (!string.IsNullOrWhiteSpace(jsonLicencia))
        {
            var lf = LicenciaFirmada.Leer(jsonLicencia);
            bool valida;
            try { using var clave = ClaveDePem(clavePublicaPem); valida = lf != null && lf.FirmaValida(clave); }
            catch { valida = false; }
            if (lf == null || !valida || lf.Licencia.Producto != Licencia.ProductoActual)
                return new(Estado.Invalida, "La licencia no es válida para este producto. Pide una nueva al proveedor.", null);
            if (hoy > lf.Licencia.Caduca)
                return new(Estado.Caducada, $"La licencia de {lf.Licencia.Cliente} caducó el {lf.Licencia.Caduca:dd/MM/yyyy}.", lf.Licencia.Caduca);
            return new(Estado.Licencia, $"Licencia de {lf.Licencia.Cliente}, vigente hasta el {lf.Licencia.Caduca:dd/MM/yyyy}.", lf.Licencia.Caduca);
        }
        var inicio = primerUso ?? hoy;
        var fin = inicio.AddDays(DiasDePrueba);
        return hoy <= fin
            ? new(Estado.Prueba, $"Periodo de prueba hasta el {fin:dd/MM/yyyy}.", fin)
            : new(Estado.PruebaTerminada, $"El periodo de prueba terminó el {fin:dd/MM/yyyy}. Para seguir usándolo hace falta una licencia.", fin);
    }
}
