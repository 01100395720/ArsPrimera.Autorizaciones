using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace ArsPrimera.Autorizaciones.Infrastructure.Outbox;

/// <summary>Publicador para entornos sin broker (desarrollo/pruebas): solo registra el evento.</summary>
internal sealed partial class PublicadorEventosLog(ILogger<PublicadorEventosLog> logger) : IPublicadorEventos
{
    public Task PublicarAsync(EventoIntegracion evento, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(evento);
        LogEvento(logger, evento.Id, evento.TipoEvento, evento.Payload);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Evento {Id} {TipoEvento}: {Payload}")]
    private static partial void LogEvento(ILogger logger, long id, string tipoEvento, string payload);
}

public sealed class OpcionesRabbitMq
{
    public const string Seccion = "RabbitMq";

    /// <summary>Ej.: amqp://usuario:clave@rabbitmq:5672/. Vacío = se usa el publicador de log.</summary>
    public string? Uri { get; set; }

    public string Exchange { get; set; } = "ars.autorizaciones";
}

/// <summary>
/// Publica en un exchange topic con la clave de ruteo = tipo de evento
/// (autorizacion.creada, autorizacion.actualizada, autorizacion.inactivada), para que cada sistema
/// interesado cree su propia cola sin afectar a los demás.
/// </summary>
internal sealed class PublicadorRabbitMq(IOptions<OpcionesRabbitMq> opciones) : IPublicadorEventos, IAsyncDisposable
{
    private readonly SemaphoreSlim _candado = new(1, 1);
    private IConnection? _conexion;
    private IChannel? _canal;

    public async Task PublicarAsync(EventoIntegracion evento, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(evento);

        var canal = await ObtenerCanalAsync(cancellationToken);

        var propiedades = new BasicProperties
        {
            MessageId = evento.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Type = evento.TipoEvento,
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        };

        await canal.BasicPublishAsync(
            opciones.Value.Exchange,
            evento.TipoEvento,
            mandatory: false,
            basicProperties: propiedades,
            body: Encoding.UTF8.GetBytes(evento.Payload),
            cancellationToken: cancellationToken);
    }

    private async Task<IChannel> ObtenerCanalAsync(CancellationToken cancellationToken)
    {
        if (_canal is { IsOpen: true })
        {
            return _canal;
        }

        await _candado.WaitAsync(cancellationToken);
        try
        {
            if (_canal is { IsOpen: true })
            {
                return _canal;
            }

            await CerrarAsync();

            var fabrica = new ConnectionFactory
            {
                Uri = new Uri(opciones.Value.Uri!),
                AutomaticRecoveryEnabled = true,
                ClientProvidedName = "ars-autorizaciones-api"
            };

            _conexion = await fabrica.CreateConnectionAsync(cancellationToken);
            _canal = await _conexion.CreateChannelAsync(
                new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
                cancellationToken);

            await _canal.ExchangeDeclareAsync(
                opciones.Value.Exchange,
                ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            return _canal;
        }
        finally
        {
            _candado.Release();
        }
    }

    private async Task CerrarAsync()
    {
        if (_canal is not null)
        {
            await _canal.DisposeAsync();
            _canal = null;
        }

        if (_conexion is not null)
        {
            await _conexion.DisposeAsync();
            _conexion = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await CerrarAsync();
        _candado.Dispose();
    }
}
