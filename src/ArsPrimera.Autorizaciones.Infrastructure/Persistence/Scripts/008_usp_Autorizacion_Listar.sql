-- Búsqueda paginada por múltiples criterios opcionales.
-- OPTION (RECOMPILE) evita que un plan compilado para un filtro se reutilice con otro
-- (problema típico de las consultas con filtros opcionales); compilar cuesta menos que un mal plan.
-- El orden (FechaServicio DESC, Id DESC) coincide con IX_Autorizaciones_FechaServicio, que además
-- cubre las columnas del listado. Primero se paginan solo los Id y luego se unen los catálogos.
CREATE OR ALTER PROCEDURE dbo.usp_Autorizacion_Listar
    @NumeroAutorizacion VARCHAR(20) = NULL,
    @AfiliadoId         INT = NULL,
    @PrestadorId        INT = NULL,
    @Estado             TINYINT = NULL,
    @FechaDesde         DATE = NULL,
    @FechaHasta         DATE = NULL,
    @Pagina             INT = 1,
    @TamanoPagina       INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    SELECT COUNT_BIG(*) AS Total
    FROM dbo.Autorizaciones a
    WHERE (@NumeroAutorizacion IS NULL OR a.NumeroAutorizacion = @NumeroAutorizacion)
      AND (@AfiliadoId IS NULL OR a.AfiliadoId = @AfiliadoId)
      AND (@PrestadorId IS NULL OR a.PrestadorId = @PrestadorId)
      AND (@Estado IS NULL OR a.Estado = @Estado)
      AND (@FechaDesde IS NULL OR a.FechaServicio >= @FechaDesde)
      AND (@FechaHasta IS NULL OR a.FechaServicio <= @FechaHasta)
    OPTION (RECOMPILE);

    WITH Pagina AS
    (
        SELECT a.Id, a.FechaServicio
        FROM dbo.Autorizaciones a
        WHERE (@NumeroAutorizacion IS NULL OR a.NumeroAutorizacion = @NumeroAutorizacion)
          AND (@AfiliadoId IS NULL OR a.AfiliadoId = @AfiliadoId)
          AND (@PrestadorId IS NULL OR a.PrestadorId = @PrestadorId)
          AND (@Estado IS NULL OR a.Estado = @Estado)
          AND (@FechaDesde IS NULL OR a.FechaServicio >= @FechaDesde)
          AND (@FechaHasta IS NULL OR a.FechaServicio <= @FechaHasta)
        ORDER BY a.FechaServicio DESC, a.Id DESC
        OFFSET (@Pagina - 1) * @TamanoPagina ROWS
        FETCH NEXT @TamanoPagina ROWS ONLY
    )
    SELECT a.Id,
           a.NumeroAutorizacion,
           a.FechaServicio,
           a.Estado,
           a.AfiliadoId,
           CONCAT(af.Nombres, N' ', af.Apellidos) AS AfiliadoNombre,
           a.PrestadorId,
           pr.Nombre AS PrestadorNombre,
           a.MontoReclamadoTotal,
           a.MontoArsTotal,
           a.MontoAfiliadoTotal
    FROM Pagina pg
    INNER JOIN dbo.Autorizaciones a ON a.Id = pg.Id
    INNER JOIN dbo.Afiliados af ON af.Id = a.AfiliadoId
    INNER JOIN dbo.Prestadores pr ON pr.Id = a.PrestadorId
    ORDER BY pg.FechaServicio DESC, pg.Id DESC
    OPTION (RECOMPILE);
END
