using ArsPrimera.Autorizaciones.Domain.Autorizaciones;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;

public interface IAutorizacionRepositorio
{
    Task<ResultadoCreacion> CrearAsync(
        Autorizacion autorizacion,
        string idempotencyKey,
        string hashSolicitud,
        CancellationToken cancellationToken);

    Task ActualizarAsync(ActualizacionAutorizacion actualizacion, CancellationToken cancellationToken);

    Task InactivarAsync(InactivacionAutorizacion inactivacion, CancellationToken cancellationToken);
}

public sealed record ResultadoCreacion(long Id, bool EsRepeticion);

public sealed record ActualizacionAutorizacion(
    long Id,
    byte[] Version,
    int PrestadorId,
    DateOnly FechaServicio,
    string? Observaciones,
    ServiciosAutorizacion Servicios,
    string Usuario);

public sealed record InactivacionAutorizacion(long Id, string Motivo, string Usuario, byte[]? Version);
