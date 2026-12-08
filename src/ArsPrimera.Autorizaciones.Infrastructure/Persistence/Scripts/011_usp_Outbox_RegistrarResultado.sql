-- Registra el resultado de publicar un mensaje del outbox.
-- @Error NULL = publicado; en caso contrario se guarda el error y se programa un reintento
-- con espera exponencial (2^intentos segundos, máximo 15 minutos).
CREATE OR ALTER PROCEDURE dbo.usp_Outbox_RegistrarResultado
    @Id    BIGINT,
    @Error NVARCHAR(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @Error IS NULL
        UPDATE dbo.OutboxMensajes
        SET FechaProcesado = SYSUTCDATETIME(), BloqueadoHasta = NULL, UltimoError = NULL
        WHERE Id = @Id;
    ELSE
        UPDATE dbo.OutboxMensajes
        SET UltimoError = @Error,
            BloqueadoHasta = DATEADD(SECOND,
                CASE WHEN Intentos >= 10 THEN 900 ELSE POWER(2, Intentos) END, SYSUTCDATETIME())
        WHERE Id = @Id;
END
