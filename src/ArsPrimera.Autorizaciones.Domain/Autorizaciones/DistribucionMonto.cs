using ArsPrimera.Autorizaciones.Domain.Comun;

namespace ArsPrimera.Autorizaciones.Domain.Autorizaciones;

public readonly record struct DistribucionMonto(
    decimal MontoReclamado,
    decimal PorcentajeArs,
    decimal MontoArs,
    decimal MontoAfiliado)
{
    public static DistribucionMonto Calcular(decimal montoReclamado, decimal porcentajeArs)
    {
        if (montoReclamado <= 0)
        {
            throw new ReglaNegocioException("El monto reclamado debe ser mayor que cero.");
        }

        if (decimal.Round(montoReclamado, 2) != montoReclamado)
        {
            throw new ReglaNegocioException("El monto reclamado no puede tener más de dos decimales.");
        }

        if (porcentajeArs is < 0 or > 100)
        {
            throw new ReglaNegocioException("El porcentaje de cobertura debe estar entre 0 y 100.");
        }

        // El afiliado se calcula por diferencia para que la suma siempre cuadre con lo reclamado.
        var montoArs = decimal.Round(montoReclamado * porcentajeArs / 100m, 2, MidpointRounding.AwayFromZero);

        return new DistribucionMonto(montoReclamado, porcentajeArs, montoArs, montoReclamado - montoArs);
    }
}
