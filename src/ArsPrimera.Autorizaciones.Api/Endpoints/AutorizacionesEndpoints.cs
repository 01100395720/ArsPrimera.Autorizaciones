using ArsPrimera.Autorizaciones.Api.Seguridad;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Actualizar;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Crear;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Inactivar;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Listar;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Obtener;
using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using Mapster;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace ArsPrimera.Autorizaciones.Api.Endpoints;

public sealed record CrearAutorizacionRequest(
    int AfiliadoId,
    int PrestadorId,
    DateOnly FechaServicio,
    string? Observaciones,
    IReadOnlyList<ServicioRequest> Servicios);

public sealed record ActualizarAutorizacionRequest(
    int PrestadorId,
    DateOnly FechaServicio,
    string? Observaciones,
    IReadOnlyList<ServicioRequest> Servicios);

public sealed record InactivarAutorizacionRequest(string Motivo);

public static class AutorizacionesEndpoints
{
    public const string HeaderIdempotencia = "Idempotency-Key";
    public const string HeaderRepeticion = "Idempotent-Replayed";
    private const string NombreRutaObtener = "ObtenerAutorizacion";

    public static IEndpointRouteBuilder MapAutorizaciones(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/v1/autorizaciones")
            .WithTags("Autorizaciones")
            .RequireAuthorization(Politicas.Lectura)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        grupo.MapGet("/", ListarAsync)
            .WithName("ListarAutorizaciones")
            .WithSummary("Busca autorizaciones (paginado)")
            .WithDescription("Filtros opcionales: número, afiliado, prestador, estado y rango de fechas de servicio. Orden: fecha de servicio descendente.")
            .ProducesValidationProblem();

        grupo.MapGet("/{id:long}", ObtenerAsync)
            .WithName(NombreRutaObtener)
            .WithSummary("Obtiene el detalle de una autorización")
            .WithDescription("Devuelve la versión del registro en el header ETag; úsela en If-Match para modificarla.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        grupo.MapPost("/", CrearAsync)
            .WithName("CrearAutorizacion")
            .WithSummary("Registra una autorización")
            .WithDescription("Requiere el header Idempotency-Key (p. ej. un GUID). Repetir la solicitud con la misma clave devuelve la autorización original con 200 y el header Idempotent-Replayed: true.")
            .RequireAuthorization(Politicas.Escritura)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        grupo.MapPut("/{id:long}", ActualizarAsync)
            .WithName("ActualizarAutorizacion")
            .WithSummary("Modifica una autorización activa")
            .WithDescription("Requiere If-Match con el ETag obtenido al consultarla (concurrencia optimista).")
            .RequireAuthorization(Politicas.Escritura)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired);

           grupo.MapPost("/{id:long}/inactivacion", InactivarAsync)
            .WithName("InactivarAutorizacion")
            .WithSummary("Inactiva una autorización")
            .WithDescription("Inactivación lógica: el registro se conserva para fines históricos. If-Match es opcional.")
            .RequireAuthorization(Politicas.Inactivacion)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        return app;
    }

    private static async Task<Ok<ResultadoPaginado<AutorizacionResumenDto>>> ListarAsync(
        [AsParameters] ListarAutorizacionesParametros parametros,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.Send(parametros.Adapt<ListarAutorizacionesQuery>(), cancellationToken));

    private static async Task<Ok<AutorizacionDto>> ObtenerAsync(
        long id,
        ISender sender,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var autorizacion = await sender.Send(new ObtenerAutorizacionQuery(id), cancellationToken);
        EtagHelper.Escribir(http, autorizacion.Version);
        return TypedResults.Ok(autorizacion);
    }

    private static async Task<Results<Created<AutorizacionDto>, Ok<AutorizacionDto>>> CrearAsync(
        CrearAutorizacionRequest request,
        [FromHeader(Name = HeaderIdempotencia)] string? idempotencyKey,
        ISender sender,
        HttpContext http,
        LinkGenerator links,
        CancellationToken cancellationToken)
    {
        var comando = request.Adapt<CrearAutorizacionCommand>() with { IdempotencyKey = idempotencyKey?.Trim() ?? string.Empty };

        var resultado = await sender.Send(comando, cancellationToken);
        var autorizacion = resultado.Autorizacion;

        EtagHelper.Escribir(http, autorizacion.Version);

        if (resultado.EsRepeticion)
        {
            http.Response.Headers[HeaderRepeticion] = "true";
            return TypedResults.Ok(autorizacion);
        }

        var ubicacion = links.GetPathByName(NombreRutaObtener, new { id = autorizacion.Id });
        return TypedResults.Created(ubicacion, autorizacion);
    }

    private static async Task<Results<Ok<AutorizacionDto>, ProblemHttpResult>> ActualizarAsync(
        long id,
        ActualizarAutorizacionRequest request,
        ISender sender,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var version = EtagHelper.LeerIfMatch(http);

        if (version is null)
        {
            return TypedResults.Problem(
                title: "Precondición requerida",
                detail: "Envíe el header If-Match con el ETag de la autorización para evitar sobrescribir cambios de otros usuarios.",
                statusCode: StatusCodes.Status428PreconditionRequired);
        }

        var comando = request.Adapt<ActualizarAutorizacionCommand>() with { Id = id, Version = version };

        var autorizacion = await sender.Send(comando, cancellationToken);
        EtagHelper.Escribir(http, autorizacion.Version);
        return TypedResults.Ok(autorizacion);
    }

    private static async Task<NoContent> InactivarAsync(
        long id,
        InactivarAutorizacionRequest request,
        ISender sender,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        await sender.Send(new InactivarAutorizacionCommand(id, request.Motivo, EtagHelper.LeerIfMatch(http)), cancellationToken);
        return TypedResults.NoContent();
    }
}

internal static class EtagHelper
{
    public static void Escribir(HttpContext http, string version) =>
        http.Response.Headers.ETag = $"\"{version}\"";

    /// <summary>Devuelve el valor de If-Match sin comillas ni prefijo W/, o null si no se envió.</summary>
    public static string? LeerIfMatch(HttpContext http)
    {
        var valor = http.Request.Headers.IfMatch.ToString().Trim();

        if (valor.Length == 0)
        {
            return null;
        }

        if (valor.StartsWith("W/", StringComparison.Ordinal))
        {
            valor = valor[2..];
        }

        return valor.Trim('"');
    }
}
