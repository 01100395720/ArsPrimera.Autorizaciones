using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ArsPrimera.Autorizaciones.Application.Comun.Abstracciones;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ArsPrimera.Autorizaciones.Api.Seguridad;

public static class Roles
{
    public const string Consulta = "Consulta";
    public const string Operador = "Operador";
    public const string Supervisor = "Supervisor";
}

public static class Politicas
{
    public const string Lectura = "Lectura";
    public const string Escritura = "Escritura";
    public const string Inactivacion = "Inactivacion";
}

public sealed class OpcionesJwt
{
    public const string Seccion = "Jwt";

    [Required]
    public string Emisor { get; set; } = string.Empty;

    [Required]
    public string Audiencia { get; set; } = string.Empty;

    /// <summary>Clave simétrica HS256 (mínimo 32 caracteres). En producción viene de un secreto, nunca del repositorio.</summary>
    [Required]
    [MinLength(32)]
    public string Clave { get; set; } = string.Empty;

    [Range(1, 1440)]
    public int MinutosExpiracion { get; set; } = 60;

    /// <summary>
    /// Habilita el endpoint /auth/token con usuarios de demostración. En un despliegue real los tokens
    /// los emite el proveedor de identidad corporativo (Entra ID, Keycloak, etc.) y esto queda apagado.
    /// </summary>
    public bool HabilitarEmisionLocal { get; set; }

    public List<UsuarioDemo> Usuarios { get; init; } = [];

    public SymmetricSecurityKey ObtenerLlave() => new(Encoding.UTF8.GetBytes(Clave));
}

public sealed class UsuarioDemo
{
    public string Usuario { get; set; } = string.Empty;

    public string Clave { get; set; } = string.Empty;

    public List<string> Roles { get; init; } = [];
}

public sealed record SolicitudToken(string Usuario, string Clave);

public sealed record RespuestaToken(string AccessToken, string TokenType, int ExpiresIn);

public sealed class EmisorToken(IOptions<OpcionesJwt> opciones, TimeProvider reloj)
{
    public RespuestaToken? Emitir(SolicitudToken solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        var config = opciones.Value;
        var usuario = config.Usuarios.FirstOrDefault(u =>
            string.Equals(u.Usuario, solicitud.Usuario, StringComparison.OrdinalIgnoreCase));

        // Se compara siempre (aunque el usuario no exista) y en tiempo constante para no filtrar información.
        var claveEsperada = Encoding.UTF8.GetBytes(usuario?.Clave ?? Guid.NewGuid().ToString());
        var claveRecibida = Encoding.UTF8.GetBytes(solicitud.Clave ?? string.Empty);
        var coincide = CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(claveEsperada),
            SHA256.HashData(claveRecibida));

        if (usuario is null || !coincide)
        {
            return null;
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Usuario),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        claims.AddRange(usuario.Roles.Select(r => new Claim("role", r)));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = config.Emisor,
            Audience = config.Audiencia,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = ahora.AddMinutes(config.MinutosExpiracion),
            SigningCredentials = new SigningCredentials(config.ObtenerLlave(), SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return new RespuestaToken(token, "Bearer", config.MinutosExpiracion * 60);
    }
}

public sealed class UsuarioActual(IHttpContextAccessor accessor) : IUsuarioActual
{
    public string Nombre =>
        accessor.HttpContext?.User.Identity?.Name
        ?? throw new InvalidOperationException("No hay un usuario autenticado en el contexto actual.");
}
