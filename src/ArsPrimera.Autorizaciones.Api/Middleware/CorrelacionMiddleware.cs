using System.Diagnostics;
using System.Text.RegularExpressions;

namespace ArsPrimera.Autorizaciones.Api.Middleware;

/// <summary>
/// Propaga un identificador de correlación (X-Correlation-ID) a los logs, a la traza distribuida y a la
/// respuesta, para poder seguir una solicitud a través de sistemas al analizar un incidente.
/// También agrega cabeceras de seguridad básicas.
/// </summary>
public sealed partial class CorrelacionMiddleware(RequestDelegate next, ILogger<CorrelacionMiddleware> logger)
{
    public const string Header = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var recibido = context.Request.Headers[Header].ToString();
        var correlacion = EsValido(recibido) ? recibido : Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;

        Activity.Current?.SetTag("correlation.id", correlacion);

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers[Header] = correlacion;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlacion }))
        {
            await next(context);
        }
    }

    // Se acepta solo un formato acotado para evitar inyección de contenido en logs y cabeceras.
    private static bool EsValido(string valor) => valor.Length is > 0 and <= 64 && FormatoValido().IsMatch(valor);

    [GeneratedRegex("^[A-Za-z0-9._-]+$")]
    private static partial Regex FormatoValido();
}
