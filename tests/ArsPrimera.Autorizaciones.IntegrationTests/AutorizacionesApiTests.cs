using System.Net;
using System.Net.Http.Json;
using ArsPrimera.Autorizaciones.Api.Endpoints;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using Microsoft.AspNetCore.Mvc;

namespace ArsPrimera.Autorizaciones.IntegrationTests;

[Collection(ColeccionApi.Nombre)]
public sealed class AutorizacionesApiTests(ApiFactory factory)
{
    [Fact]
    public async Task CrearDevuelve201ConMontosDistribuidosYEtag()
    {
        var cliente = await factory.CrearClienteAsync("operador");

        var respuesta = await cliente.CrearAsync(Apoyo.SolicitudValida(1, 5, 1500.55m, 999.99m));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.NotNull(respuesta.Headers.ETag);
        var creada = await respuesta.LeerAsync<AutorizacionDto>();
        Assert.Equal($"/api/v1/autorizaciones/{creada.Id}", respuesta.Headers.Location?.OriginalString);
        Assert.Matches(@"^AUT-\d{4}-\d{10}$", creada.NumeroAutorizacion);
        Assert.Equal(EstadoAutorizacion.Activa, creada.Estado);
        Assert.Equal("operador", creada.CreadoPor);
        Assert.Equal(2500.54m, creada.MontoReclamadoTotal);
        Assert.Equal(1750.38m, creada.MontoArsTotal);
        Assert.Equal(750.16m, creada.MontoAfiliadoTotal);
        Assert.Equal(2, creada.Servicios.Count);
        Assert.All(creada.Servicios, s =>
        {
            Assert.Equal(70m, s.PorcentajeCobertura);
            Assert.Equal(s.MontoReclamado, s.MontoArs + s.MontoAfiliado);
        });
    }

    [Fact]
    public async Task RepetirConLaMismaClaveNoDuplica()
    {
        var cliente = await factory.CrearClienteAsync("operador");
        var clave = Guid.NewGuid().ToString();
        var solicitud = Apoyo.SolicitudValida(2, 1, 300m);

        var primera = await cliente.CrearAsync(solicitud, clave);
        var segunda = await cliente.CrearAsync(solicitud, clave);

        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);
        Assert.Equal("true", segunda.Headers.GetValues(AutorizacionesEndpoints.HeaderRepeticion).Single());
        Assert.Equal((await primera.LeerAsync<AutorizacionDto>()).Id, (await segunda.LeerAsync<AutorizacionDto>()).Id);
    }

    [Fact]
    public async Task SolicitudesSimultaneasConLaMismaClaveCreanUnaSolaAutorizacion()
    {
        var cliente = await factory.CrearClienteAsync("operador");
        var clave = Guid.NewGuid().ToString();
        var solicitud = Apoyo.SolicitudValida(3, 2, 450m);

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => cliente.CrearAsync(solicitud, clave)));

        Assert.All(respuestas, r => Assert.True(r.IsSuccessStatusCode, r.StatusCode.ToString()));
        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        var ids = await Task.WhenAll(respuestas.Select(r => r.LeerAsync<AutorizacionDto>()));
        Assert.Single(ids.Select(a => a.Id).Distinct());
    }

    [Fact]
    public async Task ReutilizarClaveConOtroContenidoDevuelve422()
    {
        var cliente = await factory.CrearClienteAsync("operador");
        var clave = Guid.NewGuid().ToString();

        await cliente.CrearAsync(Apoyo.SolicitudValida(1, 1, 100m), clave);
        var respuesta = await cliente.CrearAsync(Apoyo.SolicitudValida(1, 1, 200m), clave);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
    }

    [Fact]
    public async Task CrearSinIdempotencyKeyDevuelve400()
    {
        var cliente = await factory.CrearClienteAsync("operador");

        var respuesta = await cliente.PostAsJsonAsync("/api/v1/autorizaciones", Apoyo.SolicitudValida(), Apoyo.Json);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.LeerAsync<ValidationProblemDetails>();
        Assert.Contains("IdempotencyKey", problema.Errors.Keys);
    }

    [Theory]
    [InlineData(10, 1, 1)] // Afiliado inactivo
    [InlineData(999, 1, 1)] // Afiliado inexistente
    [InlineData(1, 8, 1)] // Prestador inactivo
    [InlineData(1, 999, 1)] // Prestador inexistente
    [InlineData(1, 1, 99)] // Tipo de servicio inexistente
    public async Task ReferenciasInvalidasDevuelven422(int afiliadoId, int prestadorId, int tipoServicioId)
    {
        var cliente = await factory.CrearClienteAsync("operador");
        var solicitud = Apoyo.SolicitudValida(afiliadoId, prestadorId) with
        {
            Servicios = [new ServicioRequest(tipoServicioId, 100m, null)]
        };

        var respuesta = await cliente.CrearAsync(solicitud);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
    }

    [Fact]
    public async Task DatosInvalidosDevuelven400ConDetalleDeErrores()
    {
        var cliente = await factory.CrearClienteAsync("operador");
        var solicitud = Apoyo.SolicitudValida() with
        {
            FechaServicio = Apoyo.Hoy.AddYears(-3),
            Servicios = [new ServicioRequest(1, -5m, null), new ServicioRequest(1, 10.555m, null)]
        };

        var respuesta = await cliente.CrearAsync(solicitud);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.LeerAsync<ValidationProblemDetails>();
        Assert.Contains("FechaServicio", problema.Errors.Keys);
        Assert.Contains("Servicios[0].MontoReclamado", problema.Errors.Keys);
        Assert.Contains("Servicios[1].MontoReclamado", problema.Errors.Keys);
    }

    [Fact]
    public async Task CrearSinServiciosDevuelve400()
    {
        var cliente = await factory.CrearClienteAsync("operador");

        var respuesta = await cliente.CrearAsync(Apoyo.SolicitudValida() with { Servicios = [] });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task JsonMalFormadoDevuelve400()
    {
        var cliente = await factory.CrearClienteAsync("operador");
        using var contenido = new StringContent("{ no es json", System.Text.Encoding.UTF8, "application/json");
        using var mensaje = new HttpRequestMessage(HttpMethod.Post, "/api/v1/autorizaciones") { Content = contenido };
        mensaje.Headers.Add(AutorizacionesEndpoints.HeaderIdempotencia, "abc");

        var respuesta = await cliente.SendAsync(mensaje);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task ObtenerInexistenteDevuelve404()
    {
        var cliente = await factory.CrearClienteAsync("consulta");

        var respuesta = await cliente.GetAsync("/api/v1/autorizaciones/987654321");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task ActualizarConEtagVigenteRecalculaYConEtagViejoDevuelve412()
    {
        var cliente = await factory.CrearClienteAsync("operador");
        var creada = await cliente.CrearAsync(Apoyo.SolicitudValida(4, 1, 100m));
        var autorizacion = await creada.LeerAsync<AutorizacionDto>();
        var cambios = new ActualizarAutorizacionRequest(6, Apoyo.Hoy, "Cambio", [new ServicioRequest(3, 2000m, "Hospitalización")]);

        var actualizada = await Actualizar(cliente, autorizacion.Id, cambios, creada.Headers.ETag!.Tag);
        var conflicto = await Actualizar(cliente, autorizacion.Id, cambios, creada.Headers.ETag!.Tag);

        Assert.Equal(HttpStatusCode.OK, actualizada.StatusCode);
        var dto = await actualizada.LeerAsync<AutorizacionDto>();
        Assert.Equal(6, dto.PrestadorId);
        Assert.Equal(1400m, dto.MontoArsTotal);
        Assert.Equal(600m, dto.MontoAfiliadoTotal);
        Assert.Single(dto.Servicios);
        Assert.Equal("operador", dto.ModificadoPor);
        Assert.NotEqual(autorizacion.Version, dto.Version);
        Assert.Equal(HttpStatusCode.PreconditionFailed, conflicto.StatusCode);
    }

    [Fact]
    public async Task ActualizarSinIfMatchDevuelve428()
    {
        var cliente = await factory.CrearClienteAsync("operador");
        var creada = await (await cliente.CrearAsync(Apoyo.SolicitudValida())).LeerAsync<AutorizacionDto>();

        var respuesta = await cliente.PutAsJsonAsync(
            $"/api/v1/autorizaciones/{creada.Id}",
            new ActualizarAutorizacionRequest(1, Apoyo.Hoy, null, [new ServicioRequest(1, 10m, null)]),
            Apoyo.Json);

        Assert.Equal((HttpStatusCode)428, respuesta.StatusCode);
    }

    [Fact]
    public async Task ActualizarInexistenteDevuelve404()
    {
        var cliente = await factory.CrearClienteAsync("operador");

        var respuesta = await Actualizar(
            cliente,
            987654321,
            new ActualizarAutorizacionRequest(1, Apoyo.Hoy, null, [new ServicioRequest(1, 10m, null)]),
            "\"AAAAAAAAB9E=\"");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task InactivarConservaElRegistroYBloqueaCambios()
    {
        var operador = await factory.CrearClienteAsync("operador");
        var supervisor = await factory.CrearClienteAsync("supervisor");
        var creada = await operador.CrearAsync(Apoyo.SolicitudValida(5, 3, 80m));
        var id = (await creada.LeerAsync<AutorizacionDto>()).Id;
        var motivo = new InactivarAutorizacionRequest("Solicitud del afiliado");

        var sinPermiso = await operador.PostAsJsonAsync($"/api/v1/autorizaciones/{id}/inactivacion", motivo, Apoyo.Json);
        var inactivada = await supervisor.PostAsJsonAsync($"/api/v1/autorizaciones/{id}/inactivacion", motivo, Apoyo.Json);
        var otraVez = await supervisor.PostAsJsonAsync($"/api/v1/autorizaciones/{id}/inactivacion", motivo, Apoyo.Json);
        var consulta = await supervisor.GetAsync($"/api/v1/autorizaciones/{id}");
        var actualizar = await Actualizar(
            supervisor,
            id,
            new ActualizarAutorizacionRequest(1, Apoyo.Hoy, null, [new ServicioRequest(1, 10m, null)]),
            consulta.Headers.ETag!.Tag);

        Assert.Equal(HttpStatusCode.Forbidden, sinPermiso.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, inactivada.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, otraVez.StatusCode);
        var dto = await consulta.LeerAsync<AutorizacionDto>();
        Assert.Equal(EstadoAutorizacion.Inactiva, dto.Estado);
        Assert.Equal("supervisor", dto.InactivadoPor);
        Assert.Equal("Solicitud del afiliado", dto.MotivoInactivacion);
        Assert.NotNull(dto.FechaInactivacion);
        Assert.Equal(HttpStatusCode.Conflict, actualizar.StatusCode);
    }

    [Fact]
    public async Task InactivarSinMotivoDevuelve400()
    {
        var supervisor = await factory.CrearClienteAsync("supervisor");

        var respuesta = await supervisor.PostAsJsonAsync("/api/v1/autorizaciones/1/inactivacion", new InactivarAutorizacionRequest(""), Apoyo.Json);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task InactivarInexistenteDevuelve404()
    {
        var supervisor = await factory.CrearClienteAsync("supervisor");

        var respuesta = await supervisor.PostAsJsonAsync("/api/v1/autorizaciones/987654321/inactivacion", new InactivarAutorizacionRequest("x"), Apoyo.Json);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task ListarFiltraYPagina()
    {
        var operador = await factory.CrearClienteAsync("operador");
        for (var i = 0; i < 3; i++)
        {
            await operador.CrearAsync(Apoyo.SolicitudValida(9, 7, 50m + i) with { FechaServicio = Apoyo.Hoy.AddDays(-i) });
        }

        var consulta = await factory.CrearClienteAsync("consulta");
        var pagina1 = await (await consulta.GetAsync("/api/v1/autorizaciones?afiliadoId=9&prestadorId=7&estado=Activa&tamanoPagina=2")).LeerAsync<ResultadoPaginado<AutorizacionResumenDto>>();
        var pagina2 = await (await consulta.GetAsync("/api/v1/autorizaciones?afiliadoId=9&prestadorId=7&tamanoPagina=2&pagina=2")).LeerAsync<ResultadoPaginado<AutorizacionResumenDto>>();
        var porFecha = await (await consulta.GetAsync($"/api/v1/autorizaciones?afiliadoId=9&fechaDesde={Apoyo.Hoy:yyyy-MM-dd}&fechaHasta={Apoyo.Hoy:yyyy-MM-dd}")).LeerAsync<ResultadoPaginado<AutorizacionResumenDto>>();
        var porNumero = await (await consulta.GetAsync($"/api/v1/autorizaciones?numeroAutorizacion={pagina1.Elementos[0].NumeroAutorizacion}")).LeerAsync<ResultadoPaginado<AutorizacionResumenDto>>();

        Assert.Equal(3, pagina1.TotalRegistros);
        Assert.Equal(2, pagina1.TotalPaginas);
        Assert.Equal(2, pagina1.Elementos.Count);
        Assert.True(pagina1.Elementos[0].FechaServicio >= pagina1.Elementos[1].FechaServicio);
        Assert.Single(pagina2.Elementos);
        Assert.Single(porFecha.Elementos);
        Assert.Equal("Sofía Núñez Rosario", porFecha.Elementos[0].AfiliadoNombre);
        Assert.Single(porNumero.Elementos);
    }

    [Theory]
    [InlineData("tamanoPagina=1000")]
    [InlineData("pagina=0")]
    [InlineData("fechaDesde=2026-02-01&fechaHasta=2026-01-01")]
    public async Task ListarConParametrosInvalidosDevuelve400(string query)
    {
        var consulta = await factory.CrearClienteAsync("consulta");

        var respuesta = await consulta.GetAsync($"/api/v1/autorizaciones?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    private static async Task<HttpResponseMessage> Actualizar(HttpClient cliente, long id, ActualizarAutorizacionRequest cambios, string etag)
    {
        using var mensaje = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/autorizaciones/{id}")
        {
            Content = JsonContent.Create(cambios, options: Apoyo.Json)
        };
        mensaje.Headers.TryAddWithoutValidation("If-Match", etag);
        return await cliente.SendAsync(mensaje);
    }
}
