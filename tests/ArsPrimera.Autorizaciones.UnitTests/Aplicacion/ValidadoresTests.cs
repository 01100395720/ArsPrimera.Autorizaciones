using ArsPrimera.Autorizaciones.Application.Autorizaciones.Actualizar;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Crear;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Inactivar;
using ArsPrimera.Autorizaciones.Application.Autorizaciones.Listar;
using ArsPrimera.Autorizaciones.Application.Catalogos;
using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using Microsoft.Extensions.Time.Testing;

namespace ArsPrimera.Autorizaciones.UnitTests.Aplicacion;

public sealed class ValidadoresTests
{
    private static readonly FakeTimeProvider Reloj = new(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));
    private static readonly DateOnly Hoy = DateOnly.FromDateTime(Reloj.GetLocalNow().Date);
    private const string VersionValida = "AAAAAAAAB9E=";

    private static CrearAutorizacionCommand CrearValido() =>
        new(1, 1, Hoy, null, [new ServicioRequest(1, 100m, "x")], "clave");

    [Fact]
    public void CrearValidoNoTieneErrores()
    {
        var resultado = new CrearAutorizacionValidator(Reloj).Validate(CrearValido());

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void CrearDetectaCadaCampoInvalido()
    {
        var comando = new CrearAutorizacionCommand(
            0,
            0,
            Hoy.AddDays(DatosAutorizacionValidator<CrearAutorizacionCommand>.DiasMaximosHaciaAdelante + 1),
            new string('x', 501),
            [new ServicioRequest(0, 0m, new string('y', 251))],
            "");

        var errores = new CrearAutorizacionValidator(Reloj).Validate(comando).Errors.Select(e => e.PropertyName).ToHashSet();

        Assert.Contains("AfiliadoId", errores);
        Assert.Contains("PrestadorId", errores);
        Assert.Contains("FechaServicio", errores);
        Assert.Contains("Observaciones", errores);
        Assert.Contains("IdempotencyKey", errores);
        Assert.Contains("Servicios[0].TipoServicioId", errores);
        Assert.Contains("Servicios[0].MontoReclamado", errores);
        Assert.Contains("Servicios[0].Descripcion", errores);
    }

    [Fact]
    public void CrearRechazaFechasMuyAntiguasYDemasiadosServicios()
    {
        var comando = CrearValido() with
        {
            FechaServicio = Hoy.AddDays(-DatosAutorizacionValidator<CrearAutorizacionCommand>.DiasMaximosHaciaAtras - 1),
            Servicios = Enumerable.Repeat(new ServicioRequest(1, 1m, null), ServiciosAutorizacion.MaximoServicios + 1).ToList()
        };

        var errores = new CrearAutorizacionValidator(Reloj).Validate(comando).Errors.Select(e => e.PropertyName).ToHashSet();

        Assert.Contains("FechaServicio", errores);
        Assert.Contains("Servicios", errores);
    }

    [Theory]
    [InlineData(VersionValida, true)]
    [InlineData("no-es-base64", false)]
    [InlineData("AAAA", false)]
    [InlineData("", false)]
    public void ActualizarValidaLaVersion(string version, bool esValido)
    {
        var comando = new ActualizarAutorizacionCommand(1, 1, Hoy, null, [new ServicioRequest(1, 10m, null)], version);

        var resultado = new ActualizarAutorizacionValidator(Reloj).Validate(comando);

        Assert.Equal(esValido, resultado.IsValid);
    }

    [Fact]
    public void ActualizarRequiereId()
    {
        var comando = new ActualizarAutorizacionCommand(0, 1, Hoy, null, [new ServicioRequest(1, 10m, null)], VersionValida);

        Assert.Contains(new ActualizarAutorizacionValidator(Reloj).Validate(comando).Errors, e => e.PropertyName == "Id");
    }

    [Theory]
    [InlineData(1, "Motivo", null, true)]
    [InlineData(1, "Motivo", VersionValida, true)]
    [InlineData(1, "Motivo", "mala", false)]
    [InlineData(1, "", null, false)]
    [InlineData(0, "Motivo", null, false)]
    public void InactivarValidaSusDatos(long id, string motivo, string? version, bool esValido)
    {
        var resultado = new InactivarAutorizacionValidator().Validate(new InactivarAutorizacionCommand(id, motivo, version));

        Assert.Equal(esValido, resultado.IsValid);
    }

    [Fact]
    public void ListarValidaPaginacionFechasYEstado()
    {
        var consulta = new ListarAutorizacionesQuery
        {
            Pagina = 0,
            TamanoPagina = 101,
            Estado = (EstadoAutorizacion)9,
            NumeroAutorizacion = new string('1', 21),
            FechaDesde = Hoy,
            FechaHasta = Hoy.AddDays(-1)
        };

        var errores = new ListarAutorizacionesValidator().Validate(consulta).Errors.Select(e => e.PropertyName).ToHashSet();

        Assert.Equal(["Pagina", "TamanoPagina", "NumeroAutorizacion", "Estado", "FechaHasta"], errores.ToArray());
    }

    [Fact]
    public void ListarCatalogoValidaTipoYBusqueda()
    {
        var consulta = new ListarCatalogoQuery { Tipo = (TipoCatalogo)99, Buscar = new string('x', 101) };

        var errores = new ListarCatalogoValidator().Validate(consulta).Errors.Select(e => e.PropertyName).ToHashSet();

        Assert.Contains("Tipo", errores);
        Assert.Contains("Buscar", errores);
    }
}
