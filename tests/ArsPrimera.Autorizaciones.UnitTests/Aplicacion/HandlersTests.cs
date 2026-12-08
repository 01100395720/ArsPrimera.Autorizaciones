using ArsPrimera.Autorizaciones.Application.Autorizaciones.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Actualizar;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Crear;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Dtos;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Inactivar;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Listar;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Obtener;
using ArsPrimera.Autorizaciones.Application.Catalogos;
using ArsPrimera.Autorizaciones.Application.Comun;
using ArsPrimera.Autorizaciones.Application.Comun.Abstracciones;
using ArsPrimera.Autorizaciones.Application.Comun.Excepciones;
using ArsPrimera.Autorizaciones.Application.Comun.Modelos;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace ArsPrimera.Autorizaciones.UnitTests.Aplicacion;

public sealed class HandlersTests
{
    private const string Version = "AAAAAAAAB9E=";

    private readonly Mock<IAutorizacionRepositorio> _repositorio = new(MockBehavior.Strict);
    private readonly Mock<IAutorizacionConsultas> _consultas = new(MockBehavior.Strict);
    private readonly Mock<IPoliticaCobertura> _politica = new();
    private readonly Mock<IUsuarioActual> _usuario = new();

    public HandlersTests()
    {
        _politica.Setup(p => p.ObtenerPorcentajeArs(It.IsAny<int>())).Returns(70m);
        _usuario.Setup(u => u.Nombre).Returns("operador");
    }

    private static CrearAutorizacionCommand Comando(decimal monto = 100m, string clave = "k1") =>
        new(1, 2, new DateOnly(2026, 1, 1), " obs ", [new ServicioRequest(1, monto, null)], clave);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CrearPersisteLaAutorizacionCalculadaYDevuelveElDetalle(bool esRepeticion)
    {
        Autorizacion? enviada = null;
        var dto = new AutorizacionDto { Id = 7 };
        _repositorio
            .Setup(r => r.CrearAsync(It.IsAny<Autorizacion>(), "k1", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<Autorizacion, string, string, CancellationToken>((a, _, _, _) => enviada = a)
            .ReturnsAsync(new ResultadoCreacion(7, esRepeticion));
        _consultas.Setup(c => c.ObtenerAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(dto);

        var handler = new CrearAutorizacionHandler(_repositorio.Object, _consultas.Object, _politica.Object, _usuario.Object);
        var resultado = await handler.Handle(Comando(), CancellationToken.None);

        Assert.Same(dto, resultado.Autorizacion);
        Assert.Equal(esRepeticion, resultado.EsRepeticion);
        Assert.NotNull(enviada);
        Assert.Equal(70m, enviada.MontoArsTotal);
        Assert.Equal("operador", enviada.CreadoPor);
        Assert.Equal("obs", enviada.Observaciones);
    }

    [Fact]
    public async Task CrearFallaSiNoPuedeLeerLaAutorizacionCreada()
    {
        _repositorio
            .Setup(r => r.CrearAsync(It.IsAny<Autorizacion>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResultadoCreacion(7, false));
        _consultas.Setup(c => c.ObtenerAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync((AutorizacionDto?)null);

        var handler = new CrearAutorizacionHandler(_repositorio.Object, _consultas.Object, _politica.Object, _usuario.Object);

        await Assert.ThrowsAsync<NoEncontradoException>(() => handler.Handle(Comando(), CancellationToken.None));
    }

    [Fact]
    public void ElHashIgnoraLaClaveYDistingueElContenido()
    {
        Assert.Equal(CrearAutorizacionHandler.CalcularHash(Comando(clave: "a")), CrearAutorizacionHandler.CalcularHash(Comando(clave: "b")));
        Assert.NotEqual(CrearAutorizacionHandler.CalcularHash(Comando(100m)), CrearAutorizacionHandler.CalcularHash(Comando(101m)));
        Assert.Equal(64, CrearAutorizacionHandler.CalcularHash(Comando()).Length);
    }

    [Fact]
    public async Task ActualizarEnviaLaVersionYLosServiciosRecalculados()
    {
        ActualizacionAutorizacion? enviada = null;
        var dto = new AutorizacionDto { Id = 3 };
        _repositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<ActualizacionAutorizacion>(), It.IsAny<CancellationToken>()))
            .Callback<ActualizacionAutorizacion, CancellationToken>((a, _) => enviada = a)
            .Returns(Task.CompletedTask);
        _consultas.Setup(c => c.ObtenerAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(dto);

        var handler = new ActualizarAutorizacionHandler(_repositorio.Object, _consultas.Object, _politica.Object, _usuario.Object);
        var resultado = await handler.Handle(
            new ActualizarAutorizacionCommand(3, 4, new DateOnly(2026, 1, 1), "  ", [new ServicioRequest(1, 50m, null)], Version),
            CancellationToken.None);

        Assert.Same(dto, resultado);
        Assert.NotNull(enviada);
        Assert.Equal(VersionRegistro.Convertir(Version), enviada.Version);
        Assert.Null(enviada.Observaciones);
        Assert.Equal(35m, enviada.Servicios.MontoArsTotal);
        Assert.Equal("operador", enviada.Usuario);
    }

    [Fact]
    public async Task ActualizarFallaSiLaAutorizacionDesaparece()
    {
        _repositorio.Setup(r => r.ActualizarAsync(It.IsAny<ActualizacionAutorizacion>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _consultas.Setup(c => c.ObtenerAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync((AutorizacionDto?)null);

        var handler = new ActualizarAutorizacionHandler(_repositorio.Object, _consultas.Object, _politica.Object, _usuario.Object);

        await Assert.ThrowsAsync<NoEncontradoException>(() => handler.Handle(
            new ActualizarAutorizacionCommand(3, 4, new DateOnly(2026, 1, 1), null, [new ServicioRequest(1, 50m, null)], Version),
            CancellationToken.None));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Version)]
    public async Task InactivarEnviaMotivoUsuarioYVersion(string? version)
    {
        InactivacionAutorizacion? enviada = null;
        _repositorio
            .Setup(r => r.InactivarAsync(It.IsAny<InactivacionAutorizacion>(), It.IsAny<CancellationToken>()))
            .Callback<InactivacionAutorizacion, CancellationToken>((i, _) => enviada = i)
            .Returns(Task.CompletedTask);

        await new InactivarAutorizacionHandler(_repositorio.Object, _usuario.Object)
            .Handle(new InactivarAutorizacionCommand(5, "  Motivo  ", version), CancellationToken.None);

        Assert.NotNull(enviada);
        Assert.Equal("Motivo", enviada.Motivo);
        Assert.Equal("operador", enviada.Usuario);
        Assert.Equal(version is null, enviada.Version is null);
    }

    [Fact]
    public async Task ObtenerDevuelveElDetalleOLanzaNoEncontrado()
    {
        var dto = new AutorizacionDto { Id = 1 };
        _consultas.Setup(c => c.ObtenerAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(dto);
        _consultas.Setup(c => c.ObtenerAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync((AutorizacionDto?)null);
        var handler = new ObtenerAutorizacionHandler(_consultas.Object);

        Assert.Same(dto, await handler.Handle(new ObtenerAutorizacionQuery(1), CancellationToken.None));
        await Assert.ThrowsAsync<NoEncontradoException>(() => handler.Handle(new ObtenerAutorizacionQuery(2), CancellationToken.None));
    }

    [Fact]
    public async Task ListarDelegaEnLasConsultas()
    {
        var consulta = new ListarAutorizacionesQuery();
        var resultado = new ResultadoPaginado<AutorizacionResumenDto>([], 1, 20, 0);
        _consultas.Setup(c => c.ListarAsync(consulta, It.IsAny<CancellationToken>())).ReturnsAsync(resultado);

        Assert.Same(resultado, await new ListarAutorizacionesHandler(_consultas.Object).Handle(consulta, CancellationToken.None));
    }

    [Fact]
    public async Task ListarCatalogoUsaCache()
    {
        var consultas = new Mock<ICatalogoConsultas>();
        var resultado = new ResultadoPaginado<CatalogoItemDto>([new CatalogoItemDto(1, "C", "Consulta", true)], 1, 20, 1);
        consultas.Setup(c => c.ListarAsync(It.IsAny<ListarCatalogoQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(resultado);
        using var cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 10 });
        var handler = new ListarCatalogoHandler(consultas.Object, cache);
        var consulta = new ListarCatalogoQuery { Tipo = TipoCatalogo.TiposServicios, Buscar = "con" };

        var primero = await handler.Handle(consulta, CancellationToken.None);
        var segundo = await handler.Handle(consulta, CancellationToken.None);

        Assert.Same(primero, segundo);
        consultas.Verify(c => c.ListarAsync(It.IsAny<ListarCatalogoQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void ResultadoPaginadoCalculaTotalPaginas()
    {
        Assert.Equal(3, new ResultadoPaginado<int>([], 1, 10, 21).TotalPaginas);
        Assert.Equal(0, new ResultadoPaginado<int>([], 1, 0, 21).TotalPaginas);
    }

    [Fact]
    public void VersionRegistroConvierteEnAmbasDirecciones()
    {
        var bytes = new byte[] { 0, 0, 0, 0, 0, 0, 7, 209 };

        Assert.Equal(Version, VersionRegistro.ATexto(bytes));
        Assert.Equal(bytes, VersionRegistro.Convertir(Version));
        Assert.False(VersionRegistro.EsValida(null));
        Assert.Throws<FormatException>(() => VersionRegistro.Convertir("xx"));
    }
}
