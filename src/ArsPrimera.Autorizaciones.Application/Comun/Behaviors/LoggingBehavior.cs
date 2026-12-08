using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ArsPrimera.Autorizaciones.Application.Comun.Behaviors;

public sealed partial class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const int UmbralLentoMs = 500;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        var nombre = typeof(TRequest).Name;
        var inicio = Stopwatch.GetTimestamp();

        var respuesta = await next(cancellationToken);

        var duracion = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;

        if (duracion > UmbralLentoMs)
        {
            LogSolicitudLenta(logger, nombre, duracion);
        }
        else
        {
            LogSolicitudProcesada(logger, nombre, duracion);
        }

        return respuesta;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Solicitud} procesada en {DuracionMs:0} ms")]
    private static partial void LogSolicitudProcesada(ILogger logger, string solicitud, double duracionMs);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Solicitud} tardó {DuracionMs:0} ms")]
    private static partial void LogSolicitudLenta(ILogger logger, string solicitud, double duracionMs);
}
