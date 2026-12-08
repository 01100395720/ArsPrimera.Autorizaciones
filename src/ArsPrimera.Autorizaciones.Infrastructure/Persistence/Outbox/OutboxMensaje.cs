namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Outbox;

public sealed class OutboxMensaje
{
    public long Id { get; set; }

    public string TipoEvento { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaProcesado { get; set; }

    public int Intentos { get; set; }

    public DateTime? BloqueadoHasta { get; set; }

    public string? UltimoError { get; set; }
}
