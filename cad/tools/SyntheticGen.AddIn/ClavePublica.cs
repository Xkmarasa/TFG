namespace SyntheticGen.AddIn;

/// <summary>
/// Clave pública del autor con la que el complemento comprueba las licencias (P5, E-096). Creada el 2026-10-18 con
/// cad/tools/Licencias («claves»); la privada está en %USERPROFILE%\.planos-tfg, fuera del repositorio. Si se cambia de
/// clave, las licencias emitidas con la anterior dejan de valer.
/// </summary>
static class ClavePublica
{
    public const string Pem = """
-----BEGIN PUBLIC KEY-----
MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEEKjJ3LAnflPSFGl/s2KhlWL3vLga
TKMODJNDi3Mo3C05aMlxwu4vWa9lcot8tWk90VDn6C7j82MKxXWASlr9xQ==
-----END PUBLIC KEY-----
""";
}
