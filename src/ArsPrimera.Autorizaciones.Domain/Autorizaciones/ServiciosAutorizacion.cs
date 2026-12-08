using ArsPrimera.Autorizaciones.Domain.Comun;

namespace ArsPrimera.Autorizaciones.Domain.Autorizaciones;

/// <summary>
/// Conjunto de servicios de una autorización con sus montos ya distribuidos.
/// Se usa tanto al crear como al actualizar para que las reglas se apliquen igual en ambos casos.
/// </summary>
public sealed class ServiciosAutorizacion
{
    public const int MaximoServicios = 50;

    private ServiciosAutorizacion(IReadOnlyList<AutorizacionDetalle> detalles)
    {
        Detalles = detalles;
        MontoReclamadoTotal = detalles.Sum(d => d.MontoReclamado);
        MontoArsTotal = detalles.Sum(d => d.MontoArs);
        MontoAfiliadoTotal = detalles.Sum(d => d.MontoAfiliado);
    }

    public IReadOnlyList<AutorizacionDetalle> Detalles { get; }

    public decimal MontoReclamadoTotal { get; }

    public decimal MontoArsTotal { get; }

    public decimal MontoAfiliadoTotal { get; }

    public static ServiciosAutorizacion Calcular(IEnumerable<ServicioSolicitado> servicios, IPoliticaCobertura politica)
    {
        ArgumentNullException.ThrowIfNull(servicios);
        ArgumentNullException.ThrowIfNull(politica);

        var solicitados = servicios.ToList();

        if (solicitados.Count == 0)
        {
            throw new ReglaNegocioException("La autorización debe contener al menos un servicio.");
        }

        if (solicitados.Count > MaximoServicios)
        {
            throw new ReglaNegocioException($"La autorización no puede tener más de {MaximoServicios} servicios.");
        }

        var detalles = solicitados
            .Select(s => new AutorizacionDetalle(
                s.TipoServicioId,
                s.Descripcion,
                DistribucionMonto.Calcular(s.MontoReclamado, politica.ObtenerPorcentajeArs(s.TipoServicioId))))
            .ToList();

        return new ServiciosAutorizacion(detalles);
    }
}
