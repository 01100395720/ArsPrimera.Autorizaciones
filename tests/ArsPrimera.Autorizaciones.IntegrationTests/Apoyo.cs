using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ArsPrimera.Autorizaciones.Api.Endpoints;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;

namespace ArsPrimera.Autorizaciones.IntegrationTests;

internal static class Apoyo
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Today);

    public static CrearAutorizacionRequest SolicitudValida(int afiliadoId = 1, int prestadorId = 5, params decimal[] montos) =>
        new(
            afiliadoId,
            prestadorId,
            Hoy,
            "Prueba de integración",
            (montos.Length == 0 ? [1000m] : montos)
                .Select((m, i) => new ServicioRequest((i % 5) + 1, m, $"Servicio {i + 1}"))
                .ToList());

    public static async Task<HttpResponseMessage> CrearAsync(this HttpClient cliente, CrearAutorizacionRequest solicitud, string? clave = null)
    {
        using var mensaje = new HttpRequestMessage(HttpMethod.Post, "/api/v1/autorizaciones")
        {
            Content = JsonContent.Create(solicitud, options: Json)
        };

        mensaje.Headers.Add(AutorizacionesEndpoints.HeaderIdempotencia, clave ?? Guid.NewGuid().ToString());
        return await cliente.SendAsync(mensaje);
    }

    public static async Task<T> LeerAsync<T>(this HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<T>(Json))!;
}
