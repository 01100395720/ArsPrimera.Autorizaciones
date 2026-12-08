using System.Net;
using System.Net.Http.Json;
using ArsPrimera.Autorizaciones.Api.Middleware;
using ArsPrimera.Autorizaciones.Api.Seguridad;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using ArsPrimera.Autorizaciones.Application.Catalogos;
using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using ArsPrimera.Autorizaciones.Infrastructure.Outbox;
using Microsoft.Extensions.DependencyInjection;

namespace ArsPrimera.Autorizaciones.IntegrationTests;

[Collection(ColeccionApi.Nombre)]
public sealed class PlataformaApiTests(ApiFactory factory)
{
    [Fact]
    public async Task SinTokenDevuelve401()
    {
        var cliente = await factory.CrearClienteAsync(null);

        var respuesta = await cliente.GetAsync("/api/v1/autorizaciones");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task CredencialesInvalidasDevuelven401()
    {
        var cliente = await factory.CrearClienteAsync(null);

        var respuesta = await cliente.PostAsJsonAsync("/api/v1/auth/token", new SolicitudToken("operador", "incorrecta"));

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task RolConsultaNoPuedeCrear()
    {
        var cliente = await factory.CrearClienteAsync("consulta");

        var respuesta = await cliente.CrearAsync(Apoyo.SolicitudValida());

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("Afiliados", 9, 10)]
    [InlineData("Intermediarios", 2, 3)]
    [InlineData("Prestadores", 7, 8)]
    [InlineData("Contratantes", 3, 4)]
    [InlineData("TiposPrestadores", 4, 4)]
    [InlineData("TiposServicios", 5, 5)]
    public async Task CatalogosTienenDatosIniciales(string tipo, int activos, int todos)
    {
        var cliente = await factory.CrearClienteAsync("consulta");

        var soloActivos = await (await cliente.GetAsync($"/api/v1/catalogos/{tipo}?tamanoPagina=100")).LeerAsync<ResultadoPaginado<CatalogoItemDto>>();
        var completos = await (await cliente.GetAsync($"/api/v1/catalogos/{tipo}?soloActivos=false&tamanoPagina=100")).LeerAsync<ResultadoPaginado<CatalogoItemDto>>();

        Assert.Equal(activos, soloActivos.TotalRegistros);
        Assert.Equal(todos, completos.TotalRegistros);
    }

    [Fact]
    public async Task CatalogoPermiteBuscarPorNombre()
    {
        var cliente = await factory.CrearClienteAsync("consulta");

        var resultado = await (await cliente.GetAsync("/api/v1/catalogos/Prestadores?buscar=farmacia")).LeerAsync<ResultadoPaginado<CatalogoItemDto>>();

        Assert.Equal(2, resultado.TotalRegistros);
        Assert.All(resultado.Elementos, e => Assert.Contains("Farmacia", e.Nombre, StringComparison.Ordinal));
    }

    [Fact]
    public async Task CatalogoInexistenteDevuelve400()
    {
        var cliente = await factory.CrearClienteAsync("consulta");

        var respuesta = await cliente.GetAsync("/api/v1/catalogos/Planetas");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    [InlineData("/openapi/v1.json")]
    public async Task EndpointsPublicosResponden(string ruta)
    {
        var cliente = await factory.CrearClienteAsync(null);

        var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    [Fact]
    public async Task PropagaElIdDeCorrelacion()
    {
        var cliente = await factory.CrearClienteAsync("consulta");
        cliente.DefaultRequestHeaders.Add(CorrelacionMiddleware.Header, "prueba-123");

        var respuesta = await cliente.GetAsync("/api/v1/autorizaciones/1");

        Assert.Equal("prueba-123", respuesta.Headers.GetValues(CorrelacionMiddleware.Header).Single());
        Assert.Equal("nosniff", respuesta.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task ElOutboxPublicaLosEventosYReintentaLosFallidos()
    {
        var cliente = await factory.CrearClienteAsync("operador");
        var procesador = factory.Services.GetRequiredService<ProcesadorOutbox>();
        while (await procesador.ProcesarLoteAsync(CancellationToken.None) > 0)
        {
            // Vacía lo pendiente de otras pruebas.
        }

        var creada = await (await cliente.CrearAsync(Apoyo.SolicitudValida(6, 4, 75m))).LeerAsync<AutorizacionDto>();

        factory.Eventos.Fallar = true;
        var conFalla = await procesador.ProcesarLoteAsync(CancellationToken.None);
        factory.Eventos.Fallar = false;
        var inmediato = await procesador.ProcesarLoteAsync(CancellationToken.None);

        Assert.Equal(0, conFalla);
        Assert.Equal(0, inmediato); // Queda bloqueado hasta su próximo reintento (espera exponencial).

        await Task.Delay(TimeSpan.FromSeconds(2.5));
        var reintento = await procesador.ProcesarLoteAsync(CancellationToken.None);

        Assert.Equal(1, reintento);
        Assert.Contains(factory.Eventos.Publicados, e =>
            e.TipoEvento == "autorizacion.creada" && e.Payload.Contains($"\"Id\":{creada.Id},", StringComparison.Ordinal));
    }
}
