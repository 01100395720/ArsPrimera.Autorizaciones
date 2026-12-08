using System.Diagnostics;
using ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;
using Dapper;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArsPrimera.Autorizaciones.Infrastructure.Outbox;

public sealed class OpcionesOutbox
{
    public const string Seccion = "Outbox";

    public bool Habilitado { get; set; } = true;

    public int IntervaloSegundos { get; set; } = 5;

    public int TamanoLote { get; set; } = 20;

    public int SegundosBloqueo { get; set; } = 60;

    public int MaximoIntentos { get; set; } = 10;
}

/// <summary>Evento de integración leído del outbox.</summary>
public sealed record EventoIntegracion(long Id, string TipoEvento, string Payload, int Intentos);

/// <summary>Destino de los eventos. Agregar una integración nueva = agregar una implementación.</summary>
public interface IPublicadorEventos
{
    Task PublicarAsync(EventoIntegracion evento, CancellationToken cancellationToken);
}

/// <summary>
/// Transactional outbox: los procedimientos guardan el evento en la misma transacción que el cambio
/// y este proceso lo publica después. Garantiza entrega al menos una vez; los consumidores deben
/// deduplicar por el Id del mensaje.
/// </summary>
public sealed partial class ProcesadorOutbox(
    EjecutorSql ejecutor,
    IPublicadorEventos publicador,
    IOptions<OpcionesOutbox> opciones,
    ILogger<ProcesadorOutbox> logger) : BackgroundService
{
    public const string NombreFuente = "ArsPrimera.Autorizaciones.Outbox";

    private static readonly ActivitySource Fuente = new(NombreFuente);

    private readonly OpcionesOutbox _opciones = opciones.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_opciones.Habilitado)
        {
            return;
        }

        using var temporizador = new PeriodicTimer(TimeSpan.FromSeconds(_opciones.IntervaloSegundos));

        do
        {
            try
            {
                await ProcesarLoteAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // El ciclo de fondo no debe morir por un error puntual (p. ej. la BD reiniciándose).
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogErrorCiclo(logger, ex);
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>Procesa un lote y devuelve cuántos mensajes se publicaron correctamente.</summary>
    public async Task<int> ProcesarLoteAsync(CancellationToken cancellationToken)
    {
        var lote = await ejecutor.EjecutarAsync(
            Procedimientos.ReservarOutbox,
            new { Lote = _opciones.TamanoLote, _opciones.SegundosBloqueo, _opciones.MaximoIntentos },
            async (conexion, comando) => (await conexion.QueryAsync<EventoIntegracion>(comando)).ToList(),
            cancellationToken);

        var publicados = 0;

        foreach (var evento in lote)
        {
            using var actividad = Fuente.StartActivity("outbox.publicar", ActivityKind.Producer);
            actividad?.SetTag("messaging.message.id", evento.Id);
            actividad?.SetTag("messaging.destination.name", evento.TipoEvento);

            string? error = null;

            try
            {
                await publicador.PublicarAsync(evento, cancellationToken);
                publicados++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
#pragma warning disable CA1031 // Un mensaje fallido no debe impedir publicar el resto del lote.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                error = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
                actividad?.SetStatus(ActivityStatusCode.Error, error);
                LogErrorPublicacion(logger, ex, evento.Id, evento.TipoEvento, evento.Intentos);
            }

            await ejecutor.EjecutarAsync(
                Procedimientos.RegistrarResultadoOutbox,
                new { evento.Id, Error = error },
                CancellationToken.None);
        }

        return publicados;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Error procesando el outbox")]
    private static partial void LogErrorCiclo(ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No se pudo publicar el mensaje {Id} ({TipoEvento}), intento {Intentos}")]
    private static partial void LogErrorPublicacion(ILogger logger, Exception ex, long id, string tipoEvento, int intentos);
}
