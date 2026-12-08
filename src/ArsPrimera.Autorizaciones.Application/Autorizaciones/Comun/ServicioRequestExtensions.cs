using ArsPrimera.Autorizaciones.Domain.Autorizaciones;

namespace ArsPrimera.Autorizaciones.Application.Autorizaciones.Comun;

internal static class ServicioRequestExtensions
{
    public static ServiciosAutorizacion CalcularServicios(this IEnumerable<ServicioRequest> servicios, IPoliticaCobertura politica) =>
        ServiciosAutorizacion.Calcular(
            servicios.Select(s => new ServicioSolicitado(s.TipoServicioId, s.MontoReclamado, s.Descripcion)),
            politica);
}
