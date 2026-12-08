using ArsPrimera.Autorizaciones.Application.Comun.Excepciones;
using ArsPrimera.Autorizaciones.Domain.Comun;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ArsPrimera.Autorizaciones.Api.Middleware;

/// <summary>
/// Convierte cualquier excepción en una respuesta RFC 9457 (ProblemDetails) consistente.
/// Los errores inesperados se registran con su traza y al cliente solo se le devuelve un identificador.
/// </summary>
public sealed partial class ManejadorExcepciones(
    IProblemDetailsService problemDetails,
    ILogger<ManejadorExcepciones> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        var (estado, titulo) = Clasificar(exception);

        ProblemDetails detalle = exception is ValidationException validacion
            ? new ValidationProblemDetails(
                validacion.Errors
                    .GroupBy(e => string.IsNullOrEmpty(e.PropertyName) ? "general" : e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray()))
            : new ProblemDetails();

        detalle.Status = estado;
        detalle.Title = titulo;
        detalle.Detail = estado == StatusCodes.Status500InternalServerError
            ? "Ocurrió un error inesperado. Use el traceId para reportarlo."
            : exception is ValidationException ? "La solicitud contiene datos inválidos." : exception.Message;

        if (estado == StatusCodes.Status500InternalServerError)
        {
            LogErrorInesperado(logger, exception, httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            LogErrorControlado(logger, estado, exception.GetType().Name, exception.Message);
        }

        httpContext.Response.StatusCode = estado;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = detalle,
            Exception = exception
        });
    }

    internal static (int Estado, string Titulo) Clasificar(Exception exception) => exception switch
    {
        ValidationException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
        BadHttpRequestException => (StatusCodes.Status400BadRequest, "Solicitud mal formada"),
        NoEncontradoException => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
        ConflictoException => (StatusCodes.Status409Conflict, "Conflicto con el estado del recurso"),
        ConcurrenciaException => (StatusCodes.Status412PreconditionFailed, "El recurso fue modificado"),
        IdempotenciaException => (StatusCodes.Status422UnprocessableEntity, "Clave de idempotencia reutilizada"),
        ReglaNegocioException => (StatusCodes.Status422UnprocessableEntity, "Regla de negocio incumplida"),
        _ => (StatusCodes.Status500InternalServerError, "Error interno")
    };

    [LoggerMessage(Level = LogLevel.Error, Message = "Error no controlado en {Metodo} {Ruta}")]
    private static partial void LogErrorInesperado(ILogger logger, Exception ex, string metodo, string ruta);

    [LoggerMessage(Level = LogLevel.Information, Message = "Solicitud rechazada {Estado} ({Tipo}): {Mensaje}")]
    private static partial void LogErrorControlado(ILogger logger, int estado, string tipo, string mensaje);
}
