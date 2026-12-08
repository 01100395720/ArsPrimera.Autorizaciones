using System.Security.Cryptography;
using System.Text.Json;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;
using ArsPrimera.Autorizaciones.Application.Comun.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Comun.Excepciones;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using MediatR;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Crear;

public sealed class CrearAutorizacionHandler(
    IAutorizacionRepositorio repositorio,
    IAutorizacionConsultas consultas,
    IPoliticaCobertura politicaCobertura,
    IUsuarioActual usuarioActual) : IRequestHandler<CrearAutorizacionCommand, CrearAutorizacionResultado>
{
    public async Task<CrearAutorizacionResultado> Handle(CrearAutorizacionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var servicios = request.Servicios.CalcularServicios(politicaCobertura);

        var autorizacion = Autorizacion.Crear(
            request.AfiliadoId,
            request.PrestadorId,
            request.FechaServicio,
            request.Observaciones,
            servicios,
            usuarioActual.Nombre);

        var resultado = await repositorio.CrearAsync(
            autorizacion,
            request.IdempotencyKey,
            CalcularHash(request),
            cancellationToken);

        var creada = await consultas.ObtenerAsync(resultado.Id, cancellationToken)
            ?? throw new NoEncontradoException($"No se encontró la autorización {resultado.Id}.");

        return new CrearAutorizacionResultado(creada, resultado.EsRepeticion);
    }

    /// <summary>
    /// Huella del contenido de la solicitud. Permite detectar si una misma Idempotency-Key
    /// se está reutilizando con datos distintos.
    /// </summary>
    public static string CalcularHash(CrearAutorizacionCommand request)
    {
        var contenido = JsonSerializer.SerializeToUtf8Bytes(request with { IdempotencyKey = string.Empty });
        return Convert.ToHexString(SHA256.HashData(contenido));
    }
}
