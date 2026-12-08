-- Verifica que afiliado, prestador y tipos de servicio existan y estén activos.
-- Lanza errores 50001-50003, que la API traduce a 422.
CREATE OR ALTER PROCEDURE dbo.usp_Autorizacion_ValidarReferencias
    @AfiliadoId  INT = NULL,
    @PrestadorId INT,
    @Servicios   dbo.ServicioAutorizacionTipo READONLY
AS
BEGIN
    SET NOCOUNT ON;

    IF @AfiliadoId IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.Afiliados WHERE Id = @AfiliadoId AND Activo = 1)
        THROW 50001, N'El afiliado no existe o está inactivo.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Prestadores WHERE Id = @PrestadorId AND Activo = 1)
        THROW 50002, N'El prestador no existe o está inactivo.', 1;

    IF EXISTS (
        SELECT 1
        FROM @Servicios s
        LEFT JOIN dbo.TiposServicios t ON t.Id = s.TipoServicioId AND t.Activo = 1
        WHERE t.Id IS NULL)
        THROW 50003, N'Uno o más tipos de servicio no existen o están inactivos.', 1;
END
