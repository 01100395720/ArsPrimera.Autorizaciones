-- Devuelve dos conjuntos de resultados: el encabezado y los servicios.
CREATE OR ALTER PROCEDURE dbo.usp_Autorizacion_Obtener
    @Id BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT a.Id,
           a.NumeroAutorizacion,
           a.Estado,
           a.AfiliadoId,
           CONCAT(af.Nombres, N' ', af.Apellidos) AS AfiliadoNombre,
           a.PrestadorId,
           p.Nombre AS PrestadorNombre,
           a.FechaServicio,
           a.Observaciones,
           a.MontoReclamadoTotal,
           a.MontoArsTotal,
           a.MontoAfiliadoTotal,
           a.FechaCreacion,
           a.CreadoPor,
           a.FechaModificacion,
           a.ModificadoPor,
           a.FechaInactivacion,
           a.InactivadoPor,
           a.MotivoInactivacion,
           a.RowVersion
    FROM dbo.Autorizaciones a
    INNER JOIN dbo.Afiliados af ON af.Id = a.AfiliadoId
    INNER JOIN dbo.Prestadores p ON p.Id = a.PrestadorId
    WHERE a.Id = @Id;

    SELECT d.Id,
           d.TipoServicioId,
           t.Nombre AS TipoServicioNombre,
           d.Descripcion,
           d.MontoReclamado,
           d.PorcentajeCobertura,
           d.MontoArs,
           d.MontoAfiliado
    FROM dbo.AutorizacionesDetalle d
    INNER JOIN dbo.TiposServicios t ON t.Id = d.TipoServicioId
    WHERE d.AutorizacionId = @Id
    ORDER BY d.Id;
END
