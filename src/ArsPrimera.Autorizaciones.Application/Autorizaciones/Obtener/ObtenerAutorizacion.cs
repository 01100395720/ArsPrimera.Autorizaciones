using ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using ArsPrimera.Autorizaciones.Application.Comun.Excepciones;
using MediatR;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Obtener;

public sealed record ObtenerAutorizacionQuery(long Id) : IRequest<AutorizacionDto>;

public sealed class ObtenerAutorizacionHandler(IAutorizacionConsultas consultas)
    : IRequestHandler<ObtenerAutorizacionQuery, AutorizacionDto>
{
    public async Task<AutorizacionDto> Handle(ObtenerAutorizacionQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await consultas.ObtenerAsync(request.Id, cancellationToken)
            ?? throw new NoEncontradoException($"No se encontró la autorización {request.Id}.");
    }
}
