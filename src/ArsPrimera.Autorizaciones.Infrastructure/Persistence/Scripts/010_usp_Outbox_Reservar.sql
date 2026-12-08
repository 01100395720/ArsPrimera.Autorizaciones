-- Reserva un lote de mensajes pendientes. READPAST permite que varias réplicas de la API
-- procesen el outbox en paralelo sin tomar el mismo mensaje; BloqueadoHasta libera el
-- mensaje si la réplica que lo tomó se cae antes de confirmarlo.
CREATE OR ALTER PROCEDURE dbo.usp_Outbox_Reservar
    @Lote            INT = 20,
    @SegundosBloqueo INT = 60,
    @MaximoIntentos  INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Ahora DATETIME2 = SYSUTCDATETIME();

    WITH Pendientes AS
    (
        SELECT TOP (@Lote) *
        FROM dbo.OutboxMensajes WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE FechaProcesado IS NULL
          AND Intentos < @MaximoIntentos
          AND (BloqueadoHasta IS NULL OR BloqueadoHasta < @Ahora)
        ORDER BY Id
    )
    UPDATE Pendientes
    SET BloqueadoHasta = DATEADD(SECOND, @SegundosBloqueo, @Ahora),
        Intentos = Intentos + 1
    OUTPUT inserted.Id, inserted.TipoEvento, inserted.Payload, inserted.Intentos;
END
