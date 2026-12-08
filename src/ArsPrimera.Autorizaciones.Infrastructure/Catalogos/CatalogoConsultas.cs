using ArsPrimera.Autorizaciones.Application.Catalogos;
using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;
using Dapper;

namespace ArsPrimera.Autorizaciones.Infrastructure.Catalogos;

internal sealed class CatalogoConsultas(EjecutorSql ejecutor) : ICatalogoConsultas
{
    public Task<ResultadoPaginado<CatalogoItemDto>> ListarAsync(ListarCatalogoQuery consulta, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(consulta);

        var parametros = new
        {
            Tipo = (byte)consulta.Tipo,
            Buscar = string.IsNullOrWhiteSpace(consulta.Buscar) ? null : consulta.Buscar.Trim(),
            consulta.SoloActivos,
            consulta.Pagina,
            consulta.TamanoPagina
        };

        return ejecutor.EjecutarAsync(
            Procedimientos.ListarCatalogo,
            parametros,
            async (conexion, comando) =>
            {
                using var lector = await conexion.QueryMultipleAsync(comando);
                var total = await lector.ReadSingleAsync<int>();
                var elementos = (await lector.ReadAsync<CatalogoItemDto>()).ToList();
                return new ResultadoPaginado<CatalogoItemDto>(elementos, consulta.Pagina, consulta.TamanoPagina, total);
            },
            cancellationToken);
    }
}
