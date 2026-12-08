using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using MediatR;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Crear;

public sealed record CrearAutorizacionCommand(
    int AfiliadoId,
    int PrestadorId,
    DateOnly FechaServicio,
    string? Observaciones,
    IReadOnlyList<ServicioRequest> Servicios,
    string IdempotencyKey) : IRequest<CrearAutorizacionResultado>, IDatosAutorizacion;

public sealed record CrearAutorizacionResultado(AutorizacionDto Autorizacion, bool EsRepeticion);
