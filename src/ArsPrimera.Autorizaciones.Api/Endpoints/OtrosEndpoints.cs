using ArsPrimera.Autorizaciones.Api.Seguridad;
using ArsPrimera.Autorizaciones.Application.Catalogos;
using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using Mapster;
using MediatR;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace ArsPrimera.Autorizaciones.Api.Endpoints;

public static class OtrosEndpoints
{
    public static IEndpointRouteBuilder MapCatalogos(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/catalogos/{tipo}", ListarCatalogoAsync)
            .WithTags("Catálogos")
            .WithName("ListarCatalogo")
            .WithSummary("Lista un catálogo")
            .WithDescription("Tipos: Afiliados, Intermediarios, Prestadores, Contratantes, TiposPrestadores, TiposServicios.")
            .RequireAuthorization(Politicas.Lectura)
            .ProducesValidationProblem();

        return app;
    }

    public static IEndpointRouteBuilder MapAutenticacion(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/auth/token", EmitirToken)
            .WithTags("Autenticación")
            .WithName("EmitirToken")
            .WithSummary("Obtiene un token JWT (solo usuarios de demostración)")
            .AllowAnonymous()
            .RequireRateLimiting(PoliticasLimite.Autenticacion);

        return app;
    }

    public static IEndpointRouteBuilder MapSalud(this IEndpointRouteBuilder app)
    {
        // live: el proceso responde (Kubernetes lo reinicia si falla).
        // ready: además la base de datos está disponible (Kubernetes deja de enviarle tráfico si falla).
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();
        return app;
    }

    private static async Task<Ok<ResultadoPaginado<CatalogoItemDto>>> ListarCatalogoAsync(
        [AsParameters] ListarCatalogoParametros parametros,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.Send(parametros.Adapt<ListarCatalogoQuery>(), cancellationToken));

    private static Results<Ok<RespuestaToken>, UnauthorizedHttpResult, NotFound> EmitirToken(
        SolicitudToken solicitud,
        EmisorToken emisor,
        IOptions<OpcionesJwt> opciones)
    {
        if (!opciones.Value.HabilitarEmisionLocal)
        {
            return TypedResults.NotFound();
        }

        var token = emisor.Emitir(solicitud);
        return token is null ? TypedResults.Unauthorized() : TypedResults.Ok(token);
    }
}

public static class PoliticasLimite
{
    public const string Autenticacion = "autenticacion";
}
