using ArsPrimera.Autorizaciones.Application.Catalogos;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;

namespace ArsPrimera.Autorizaciones.Api.Endpoints;

/// <summary>
/// Parámetros de query string del listado. Los valores por defecto los hacen opcionales en el binding
/// y en el contrato OpenAPI; luego se mapean (Mapster) a la consulta de la capa de aplicación.
/// </summary>
public sealed record ListarAutorizacionesParametros(
    string? NumeroAutorizacion = null,
    int? AfiliadoId = null,
    int? PrestadorId = null,
    EstadoAutorizacion? Estado = null,
    DateOnly? FechaDesde = null,
    DateOnly? FechaHasta = null,
    int Pagina = 1,
    int TamanoPagina = 20);

public sealed record ListarCatalogoParametros(
    TipoCatalogo Tipo,
    string? Buscar = null,
    bool SoloActivos = true,
    int Pagina = 1,
    int TamanoPagina = 20);
