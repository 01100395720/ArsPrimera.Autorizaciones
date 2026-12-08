namespace ArsPrimera.Autorizaciones.Domain.Autorizaciones;

/// <summary>
/// Define qué porcentaje del monto reclamado cubre la ARS.
/// La regla vigente (70/30) vive en la implementación, no en el dominio.
/// </summary>
public interface IPoliticaCobertura
{
    decimal ObtenerPorcentajeArs(int tipoServicioId);
}
