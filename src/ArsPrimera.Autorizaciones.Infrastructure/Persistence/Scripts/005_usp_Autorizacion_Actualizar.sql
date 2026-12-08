-- Reemplaza los datos y servicios de una autorización activa.
-- Concurrencia optimista: @Version debe coincidir con el rowversion actual (50012 si no).
CREATE OR ALTER PROCEDURE dbo.usp_Autorizacion_Actualizar
    @Id                  BIGINT,
    @Version             BINARY(8),
    @PrestadorId         INT,
    @FechaServicio       DATE,
    @Observaciones       NVARCHAR(500) = NULL,
    @MontoReclamadoTotal DECIMAL(18, 2),
    @MontoArsTotal       DECIMAL(18, 2),
    @MontoAfiliadoTotal  DECIMAL(18, 2),
    @Usuario             VARCHAR(100),
    @Servicios           dbo.ServicioAutorizacionTipo READONLY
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
        THROW 50011, N'La autorización está inactiva y no puede modificarse.', 1;

    IF @VersionActual <> @Version
        THROW 50012, N'La autorización fue modificada por otro usuario. Consulte la versión actual e intente de nuevo.', 1;

    IF NOT EXISTS (SELECT 1 FROM @Servicios)
        THROW 50005, N'La autorización debe contener al menos un servicio.', 1;

    EXEC dbo.usp_Autorizacion_ValidarReferencias NULL, @PrestadorId, @Servicios;

    DELETE FROM dbo.AutorizacionesDetalle WHERE AutorizacionId = @Id;

    INSERT INTO dbo.AutorizacionesDetalle
        (AutorizacionId, TipoServicioId, Descripcion, MontoReclamado, PorcentajeCobertura, MontoArs, MontoAfiliado)
    SELECT @Id, TipoServicioId, Descripcion, MontoReclamado, PorcentajeCobertura, MontoArs, MontoAfiliado
    FROM @Servicios
    ORDER BY Orden;

    UPDATE dbo.Autorizaciones
    SET PrestadorId         = @PrestadorId,
        FechaServicio       = @FechaServicio,
        Observaciones       = @Observaciones,
        MontoReclamadoTotal = @MontoReclamadoTotal,
        MontoArsTotal       = @MontoArsTotal,
        MontoAfiliadoTotal  = @MontoAfiliadoTotal,
        FechaModificacion   = SYSUTCDATETIME(),
        ModificadoPor       = @Usuario
    WHERE Id = @Id;

    EXEC dbo.usp_Outbox_Registrar @Id, 'autorizacion.actualizada';

    COMMIT TRANSACTION;
END
