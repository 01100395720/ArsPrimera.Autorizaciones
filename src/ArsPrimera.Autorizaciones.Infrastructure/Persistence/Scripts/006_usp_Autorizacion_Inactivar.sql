-- Inactivación lógica: la fila se conserva para fines históricos.
CREATE OR ALTER PROCEDURE dbo.usp_Autorizacion_Inactivar
    @Id      BIGINT,
    @Motivo  NVARCHAR(250),
    @Usuario VARCHAR(100),
    @Version BINARY(8) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Estado TINYINT, @VersionActual BINARY(8);

    BEGIN TRANSACTION;

    SELECT @Estado = Estado, @VersionActual = RowVersion
    FROM dbo.Autorizaciones WITH (UPDLOCK, ROWLOCK)
    WHERE Id = @Id;

    IF @Estado IS NULL
        THROW 50010, N'La autorización no existe.', 1;

    IF @Estado <> 1
        THROW 50011, N'La autorización ya está inactiva.', 1;

    IF @Version IS NOT NULL AND @VersionActual <> @Version
        THROW 50012, N'La autorización fue modificada por otro usuario. Consulte la versión actual e intente de nuevo.', 1;

    UPDATE dbo.Autorizaciones
    SET Estado             = 2,
        FechaInactivacion  = SYSUTCDATETIME(),
        InactivadoPor      = @Usuario,
        MotivoInactivacion = @Motivo
    WHERE Id = @Id;

    EXEC dbo.usp_Outbox_Registrar @Id, 'autorizacion.inactivada';

    COMMIT TRANSACTION;
END
