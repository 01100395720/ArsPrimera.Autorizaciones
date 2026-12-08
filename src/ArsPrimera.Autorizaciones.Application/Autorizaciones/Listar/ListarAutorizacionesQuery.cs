using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using MediatR;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Listar;

public sealed class ListarAutorizacionesQuery : ConsultaPaginada, IRequest<ResultadoPaginado<AutorizacionResumenDto>>
{
    public string? NumeroAutorizacion { get; init; }

    public int? AfiliadoId { get; init; }

    public int? PrestadorId { get; init; }

    public EstadoAutorizacion? Estado { get; init; }

    public DateOnly? FechaDesde { get; init; }

    public DateOnly? FechaHasta { get; init; }
}
