using ArsPrimera.Autorizaciones.Domain.Autorizaciones;
using ArsPrimera.Autorizaciones.Domain.Comun;

namespace ArsPrimera.Autorizaciones.UnitTests.Dominio;

public sealed class DistribucionMontoTests
{
    [Theory]
    [InlineData(100, 70, 70, 30)]
    [InlineData(1500.55, 70, 1050.39, 450.16)] // 1050.385 redondea hacia arriba
    [InlineData(0.01, 70, 0.01, 0)]
    [InlineData(999.99, 70, 699.99, 300.00)]
    [InlineData(500, 100, 500, 0)]
    [InlineData(500, 0, 0, 500)]
    public void CalculaYCuadraConLoReclamado(decimal reclamado, decimal porcentaje, decimal ars, decimal afiliado)
    {
        var distribucion = DistribucionMonto.Calcular(reclamado, porcentaje);

        Assert.Equal(ars, distribucion.MontoArs);
        Assert.Equal(afiliado, distribucion.MontoAfiliado);
        Assert.Equal(reclamado, distribucion.MontoArs + distribucion.MontoAfiliado);
        Assert.Equal(porcentaje, distribucion.PorcentajeArs);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10.001)]
    public void RechazaMontosInvalidos(decimal reclamado)
    {
        Assert.Throws<ReglaNegocioException>(() => DistribucionMonto.Calcular(reclamado, 70));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public void RechazaPorcentajesFueraDeRango(decimal porcentaje)
    {
        Assert.Throws<ReglaNegocioException>(() => DistribucionMonto.Calcular(100, porcentaje));
    }
}

public sealed class ServiciosAutorizacionTests
{
    private sealed class PoliticaFija(decimal porcentaje) : IPoliticaCobertura
    {
        public decimal ObtenerPorcentajeArs(int tipoServicioId) => tipoServicioId == 3 ? 90 : porcentaje;
    }

    [Fact]
    public void TotalizaLosServiciosAplicandoLaPoliticaPorTipo()
    {
        var servicios = ServiciosAutorizacion.Calcular(
            [new ServicioSolicitado(1, 100m, " Consulta "), new ServicioSolicitado(3, 1000m, null)],
            new PoliticaFija(70));

        Assert.Equal(1100m, servicios.MontoReclamadoTotal);
        Assert.Equal(970m, servicios.MontoArsTotal);
        Assert.Equal(130m, servicios.MontoAfiliadoTotal);
        Assert.Equal("Consulta", servicios.Detalles[0].Descripcion);
        Assert.Equal(90m, servicios.Detalles[1].PorcentajeCobertura);
    }

    [Fact]
    public void RequiereAlMenosUnServicio()
    {
        Assert.Throws<ReglaNegocioException>(() => ServiciosAutorizacion.Calcular([], new PoliticaFija(70)));
    }

    [Fact]
    public void LimitaLaCantidadDeServicios()
    {
        var demasiados = Enumerable.Range(0, ServiciosAutorizacion.MaximoServicios + 1)
            .Select(_ => new ServicioSolicitado(1, 1m, null));

        Assert.Throws<ReglaNegocioException>(() => ServiciosAutorizacion.Calcular(demasiados, new PoliticaFija(70)));
    }

    [Fact]
    public void ValidaArgumentosNulos()
    {
        Assert.Throws<ArgumentNullException>(() => ServiciosAutorizacion.Calcular(null!, new PoliticaFija(70)));
        Assert.Throws<ArgumentNullException>(() => ServiciosAutorizacion.Calcular([], null!));
    }
}

public sealed class AutorizacionTests
{
    private static readonly ServiciosAutorizacion Servicios =
        ServiciosAutorizacion.Calcular([new ServicioSolicitado(1, 200m, null)], new Politica70());

    [Fact]
    public void CreaUnaAutorizacionActivaConLosTotales()
    {
        var autorizacion = Autorizacion.Crear(1, 2, new DateOnly(2026, 1, 1), "  nota  ", Servicios, "usuario");

        Assert.Equal(EstadoAutorizacion.Activa, autorizacion.Estado);
        Assert.Equal("nota", autorizacion.Observaciones);
        Assert.Equal(200m, autorizacion.MontoReclamadoTotal);
        Assert.Equal(140m, autorizacion.MontoArsTotal);
        Assert.Equal(60m, autorizacion.MontoAfiliadoTotal);
        Assert.Equal("usuario", autorizacion.CreadoPor);
        Assert.Single(autorizacion.Detalles);
    }

    [Fact]
    public void ObservacionesVaciasQuedanNulas()
    {
        var autorizacion = Autorizacion.Crear(1, 2, new DateOnly(2026, 1, 1), "   ", Servicios, "usuario");

        Assert.Null(autorizacion.Observaciones);
    }

    [Theory]
    [InlineData(0, 1, "u")]
    [InlineData(1, 0, "u")]
    [InlineData(1, 1, " ")]
    public void ValidaDatosRequeridos(int afiliadoId, int prestadorId, string usuario)
    {
        Assert.Throws<ReglaNegocioException>(() =>
            Autorizacion.Crear(afiliadoId, prestadorId, new DateOnly(2026, 1, 1), null, Servicios, usuario));
    }

    [Fact]
    public void RequiereServicios()
    {
        Assert.Throws<ArgumentNullException>(() => Autorizacion.Crear(1, 1, new DateOnly(2026, 1, 1), null, null!, "u"));
    }

    private sealed class Politica70 : IPoliticaCobertura
    {
        public decimal ObtenerPorcentajeArs(int tipoServicioId) => 70;
    }
}
