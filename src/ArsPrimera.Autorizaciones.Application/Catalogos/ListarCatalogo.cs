using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using ArsPrimera.Autorizaciones.Application.Comun.Validaciones;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Caching.Memory;

namespace ArsPrimera.Autorizaciones.Application.Catalogos;

public enum TipoCatalogo
{
    Afiliados,
    Intermediarios,
    Prestadores,
    Contratantes,
    TiposPrestadores,
    TiposServicios
}

public sealed record CatalogoItemDto(int Id, string Codigo, string Nombre, bool Activo);

public interface ICatalogoConsultas
{
    Task<ResultadoPaginado<CatalogoItemDto>> ListarAsync(ListarCatalogoQuery consulta, CancellationToken cancellationToken);
}

public sealed class ListarCatalogoQuery : ConsultaPaginada, IRequest<ResultadoPaginado<CatalogoItemDto>>
{
    public TipoCatalogo Tipo { get; init; }

    public string? Buscar { get; init; }

    public bool SoloActivos { get; init; } = true;
}

public sealed class ListarCatalogoValidator : AbstractValidator<ListarCatalogoQuery>
{
    public ListarCatalogoValidator()
    {
        this.AgregarReglasPaginacion();

        RuleFor(x => x.Tipo)
            .IsInEnum();

        RuleFor(x => x.Buscar)
            .MaximumLength(100);
    }
}

/// <summary>
/// Los catálogos cambian poco y se consultan mucho; se cachean por un tiempo corto en memoria.
/// </summary>
public sealed class ListarCatalogoHandler(ICatalogoConsultas consultas, IMemoryCache cache)
    : IRequestHandler<ListarCatalogoQuery, ResultadoPaginado<CatalogoItemDto>>
{
    private static readonly TimeSpan DuracionCache = TimeSpan.FromMinutes(5);

    public async Task<ResultadoPaginado<CatalogoItemDto>> Handle(ListarCatalogoQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var clave = $"catalogo:{request.Tipo}:{request.Buscar?.Trim().ToUpperInvariant()}:{request.SoloActivos}:{request.Pagina}:{request.TamanoPagina}";

        if (cache.TryGetValue(clave, out ResultadoPaginado<CatalogoItemDto>? enCache) && enCache is not null)
        {
            return enCache;
        }

        var resultado = await consultas.ListarAsync(request, cancellationToken);

        cache.Set(clave, resultado, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = DuracionCache,
            Size = 1
        });

        return resultado;
    }
}
