using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using MediatR;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Actualizar;

public sealed record ActualizarAutorizacionCommand(
    long Id,
    int PrestadorId,
    DateOnly FechaServicio,
    string? Observaciones,
    IReadOnlyList<ServicioRequest> Servicios,
    string Version) : IRequest<AutorizacionDto>, IDatosAutorizacion;
