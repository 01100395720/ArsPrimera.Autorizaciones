using ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using ArsPrimera.Autorizaciones.Application.Comun;
using ArsPrimera.Autorizaciones.Application.Comun.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Comun.Excepciones;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using MediatR;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Actualizar;

public sealed class ActualizarAutorizacionHandler(
    IAutorizacionRepositorio repositorio,
    IAutorizacionConsultas consultas,
    IPoliticaCobertura politicaCobertura,
    IUsuarioActual usuarioActual) : IRequestHandler<ActualizarAutorizacionCommand, AutorizacionDto>
{
    public async Task<AutorizacionDto> Handle(ActualizarAutorizacionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var servicios = request.Servicios.CalcularServicios(politicaCobertura);

        await repositorio.ActualizarAsync(
            new ActualizacionAutorizacion(
                request.Id,
                VersionRegistro.Convertir(request.Version),
                request.PrestadorId,
                request.FechaServicio,
                string.IsNullOrWhiteSpace(request.Observaciones) ? null : request.Observaciones.Trim(),
                servicios,
                usuarioActual.Nombre),
            cancellationToken);

        return await consultas.ObtenerAsync(request.Id, cancellationToken)
            ?? throw new NoEncontradoException($"No se encontró la autorización {request.Id}.");
    }
}
