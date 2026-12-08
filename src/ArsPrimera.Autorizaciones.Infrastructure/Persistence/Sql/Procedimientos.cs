namespace ArsPrimera.Autorizaciones.Infrastructure.Persistence.Sql;

internal static class Procedimientos
{
    public const string TipoServicios = "dbo.ServicioAutorizacionTipo";

    public const string CrearAutorizacion = "dbo.usp_Autorizacion_Crear";
    public const string ActualizarAutorizacion = "dbo.usp_Autorizacion_Actualizar";
    public const string InactivarAutorizacion = "dbo.usp_Autorizacion_Inactivar";
    public const string ObtenerAutorizacion = "dbo.usp_Autorizacion_Obtener";
    public const string ListarAutorizaciones = "dbo.usp_Autorizacion_Listar";
    public const string ListarCatalogo = "dbo.usp_Catalogo_Listar";
    public const string ReservarOutbox = "dbo.usp_Outbox_Reservar";
    public const string RegistrarResultadoOutbox = "dbo.usp_Outbox_RegistrarResultado";
}
