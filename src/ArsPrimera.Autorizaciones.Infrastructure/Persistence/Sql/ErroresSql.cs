using ArsPrimera.Autorizaciones.Application.Comun.Excepciones;
using ArsPrimera.Autorizaciones.Domain.Comun;
using Microsoft.Data.SqlClient;

namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;

/// <summary>
/// Traduce los errores de negocio que lanzan los procedimientos (THROW 50xxx) y las violaciones
/// de integridad a las excepciones de la capa de aplicación.
/// </summary>
internal static class ErroresSql
{
    public const int AfiliadoInvalido = 50001;
    public const int PrestadorInvalido = 50002;
    public const int TipoServicioInvalido = 50003;
    public const int IdempotenciaConflicto = 50004;
    public const int SinServicios = 50005;
    public const int NoEncontrado = 50010;
    public const int EstadoInvalido = 50011;
    public const int Concurrencia = 50012;

    private const int ViolacionLlaveForanea = 547;
    private const int ViolacionIndiceUnico = 2601;
    private const int ViolacionRestriccionUnica = 2627;

    public static Exception? Traducir(SqlException ex) => ex.Number switch
    {
        AfiliadoInvalido or PrestadorInvalido or TipoServicioInvalido or SinServicios
            => new ReglaNegocioException(ex.Message),
        IdempotenciaConflicto => new IdempotenciaException(ex.Message),
        NoEncontrado => new NoEncontradoException(ex.Message),
        EstadoInvalido => new ConflictoException(ex.Message),
        Concurrencia => new ConcurrenciaException(ex.Message),
        ViolacionLlaveForanea => new ReglaNegocioException("La operación hace referencia a un registro inexistente."),
        ViolacionIndiceUnico or ViolacionRestriccionUnica => new ConflictoException("Ya existe un registro con los mismos datos."),
        _ => null
    };

    /// <summary>
    /// Errores transitorios en los que es seguro reintentar: los procedimientos usan XACT_ABORT,
    /// así que ante un interbloqueo o un corte toda la transacción se revierte.
    /// </summary>
    public static bool EsTransitorio(SqlException ex) => ex.Number is
        1205 // Interbloqueo (deadlock victim)
        or -2 // Timeout de cliente
        or 53 or 233 or 10053 or 10054 or 10060 // Conexión
        or 4060 or 40197 or 40501 or 40613 or 49918 or 49919 or 49920; // Disponibilidad (Azure SQL / failover)
}
