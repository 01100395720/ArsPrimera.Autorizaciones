-- Registra en el outbox el estado actual de una autorización. Se invoca dentro de la misma
-- transacción que la modifica: el evento y el cambio se confirman o se descartan juntos.
CREATE OR ALTER PROCEDURE dbo.usp_Outbox_Registrar
    @AutorizacionId BIGINT,
    @TipoEvento     VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Payload NVARCHAR(MAX) =
    (
        SELECT a.Id,
               a.NumeroAutorizacion,
               a.Estado,
               a.AfiliadoId,
               a.PrestadorId,
               a.FechaServicio,
               a.MontoReclamadoTotal,
               a.MontoArsTotal,
               a.MontoAfiliadoTotal,
               a.MotivoInactivacion,
               SYSUTCDATETIME() AS FechaEvento
        FROM dbo.Autorizaciones a
        WHERE a.Id = @AutorizacionId
        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
    );

    INSERT INTO dbo.OutboxMensajes (TipoEvento, Payload, Intentos)
    VALUES (@TipoEvento, @Payload, 0);
END
