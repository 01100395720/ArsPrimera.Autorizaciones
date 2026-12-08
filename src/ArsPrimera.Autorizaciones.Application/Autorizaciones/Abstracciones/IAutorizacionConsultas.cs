using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Listar;
using ArsPrimera.Autorizaciones.Application.Comun.Modelos;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;

public interface IAutorizacionConsultas
{
    Task<ResultadoPaginado<AutorizacionResumenDto>> ListarAsync(
        ListarAutorizacionesQuery consulta,
        CancellationToken cancellationToken);

    Task<AutorizacionDto?> ObtenerAsync(long id, CancellationToken cancellationToken);
}
