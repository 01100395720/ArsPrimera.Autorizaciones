using ArsPrimera.Autorizaciones.Api.Endpoints;
using ArsPrimera.Autorizaciones.Api.Middleware;
using ArsPrimera.Autorizaciones.Api.Seguridad;
using ArsPrimera.Autorizaciones.Application.Comun.Behaviors;
using ArsPrimera.Autorizaciones.Application.Comun.Excepciones;
using ArsPrimera.Autorizaciones.Domain.Comun;
using ArsPrimera.Autorizaciones.Infrastructure.Cobertura;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Moq;

namespace ArsPrimera.Autorizaciones.UnitTests.Plataforma;

public sealed class BehaviorsTests
{
    public sealed record Solicitud(int Valor) : IRequest<int>;

    private sealed class ValidadorPositivo : AbstractValidator<Solicitud>
    {
        public ValidadorPositivo() => RuleFor(x => x.Valor).GreaterThan(0);
    }

    [Fact]
    public async Task ValidacionLanzaCuandoHayErrores()
    {
        var behavior = new ValidationBehavior<Solicitud, int>([new ValidadorPositivo()]);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            behavior.Handle(new Solicitud(0), _ => Task.FromResult(1), CancellationToken.None));

        Assert.Single(ex.Errors);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ValidacionContinuaCuandoEsValidoOSinValidadores(bool conValidador)
    {
        IValidator<Solicitud>[] validadores = conValidador ? [new ValidadorPositivo()] : [];
        var behavior = new ValidationBehavior<Solicitud, int>(validadores);

        Assert.Equal(42, await behavior.Handle(new Solicitud(1), _ => Task.FromResult(42), CancellationToken.None));
    }

    [Fact]
    public async Task LoggingDevuelveLaRespuesta()
    {
        var behavior = new LoggingBehavior<Solicitud, int>(NullLogger<LoggingBehavior<Solicitud, int>>.Instance);

        Assert.Equal(7, await behavior.Handle(new Solicitud(1), _ => Task.FromResult(7), CancellationToken.None));
    }

    [Fact]
    public async Task LoggingRegistraSolicitudesLentas()
    {
        var behavior = new LoggingBehavior<Solicitud, int>(NullLogger<LoggingBehavior<Solicitud, int>>.Instance);

        var resultado = await behavior.Handle(
            new Solicitud(1),
            async _ =>
            {
                await Task.Delay(550);
                return 3;
            },
            CancellationToken.None);

        Assert.Equal(3, resultado);
    }
}

public sealed class PoliticaCoberturaTests
{
    private static PoliticaCoberturaConfigurable Crear(OpcionesCobertura opciones)
    {
        var monitor = new Mock<IOptionsMonitor<OpcionesCobertura>>();
        monitor.Setup(m => m.CurrentValue).Returns(opciones);
        return new PoliticaCoberturaConfigurable(monitor.Object);
    }

    [Fact]
    public void UsaElPorcentajePorDefectoYLasExcepcionesPorTipo()
    {
        var opciones = new OpcionesCobertura { PorcentajeArsPorDefecto = 70 };
        opciones.PorcentajeArsPorTipoServicio[3] = 85;
        var politica = Crear(opciones);

        Assert.Equal(70, politica.ObtenerPorcentajeArs(1));
        Assert.Equal(85, politica.ObtenerPorcentajeArs(3));
    }

    [Fact]
    public void ElValidadorRechazaPorcentajesFueraDeRango()
    {
        var validas = new OpcionesCobertura();
        var invalidas = new OpcionesCobertura();
        invalidas.PorcentajeArsPorTipoServicio[2] = 120;
        var validador = new ValidadorOpcionesCobertura();

        Assert.True(validador.Validate(null, validas).Succeeded);
        Assert.True(validador.Validate(null, invalidas).Failed);
    }
}

public sealed class ApiTests
{
    [Theory]
    [InlineData(typeof(NoEncontradoException), 404)]
    [InlineData(typeof(ConflictoException), 409)]
    [InlineData(typeof(ConcurrenciaException), 412)]
    [InlineData(typeof(IdempotenciaException), 422)]
    [InlineData(typeof(ReglaNegocioException), 422)]
    [InlineData(typeof(InvalidOperationException), 500)]
    public void ClasificaLasExcepciones(Type tipo, int estado)
    {
        var excepcion = (Exception)Activator.CreateInstance(tipo, "mensaje")!;

        Assert.Equal(estado, ManejadorExcepciones.Clasificar(excepcion).Estado);
        Assert.Equal(400, ManejadorExcepciones.Clasificar(new ValidationException([new ValidationFailure("a", "b")])).Estado);
    }

    [Theory]
    [InlineData("\"abc=\"", "abc=")]
    [InlineData("W/\"abc=\"", "abc=")]
    [InlineData("abc=", "abc=")]
    [InlineData("", null)]
    public void LeeElIfMatch(string header, string? esperado)
    {
        var contexto = new DefaultHttpContext();
        contexto.Request.Headers.IfMatch = header;

        Assert.Equal(esperado, EtagHelper.LeerIfMatch(contexto));
    }

    private static EmisorToken Emisor()
    {
        var opciones = new OpcionesJwt
        {
            Emisor = "e",
            Audiencia = "a",
            Clave = new string('k', 40),
            MinutosExpiracion = 10,
            Usuarios = { new UsuarioDemo { Usuario = "ana", Clave = "secreta", Roles = { Roles.Operador } } }
        };
        return new EmisorToken(Options.Create(opciones), new FakeTimeProvider(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void EmiteTokenConSujetoYRoles()
    {
        var respuesta = Emisor().Emitir(new SolicitudToken("ANA", "secreta"));

        Assert.NotNull(respuesta);
        Assert.Equal(600, respuesta.ExpiresIn);
        var token = new JsonWebToken(respuesta.AccessToken);
        Assert.Equal("ana", token.Subject);
        Assert.Contains(token.Claims, c => c.Type == "role" && c.Value == Roles.Operador);
    }

    [Theory]
    [InlineData("ana", "otra")]
    [InlineData("nadie", "secreta")]
    public void RechazaCredencialesInvalidas(string usuario, string clave)
    {
        Assert.Null(Emisor().Emitir(new SolicitudToken(usuario, clave)));
    }
}
