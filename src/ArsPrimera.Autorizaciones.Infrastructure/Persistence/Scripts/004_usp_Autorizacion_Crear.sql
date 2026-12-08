-- Crea una autorización con sus servicios de forma atómica e idempotente.
-- Si la Idempotency-Key ya existe con el mismo contenido devuelve la autorización original
-- (EsRepeticion = 1); si existe con contenido distinto lanza 50004.
CREATE OR ALTER PROCEDURE dbo.usp_Autorizacion_Crear
    @AfiliadoId          INT,
    @PrestadorId         INT,
    @FechaServicio       DATE,
    @Observaciones       NVARCHAR(500) = NULL,
    @MontoReclamadoTotal DECIMAL(18, 2),
    @MontoArsTotal       DECIMAL(18, 2),
    @MontoAfiliadoTotal  DECIMAL(18, 2),
    @Usuario             VARCHAR(100),
    @IdempotencyKey      VARCHAR(100),
    @HashSolicitud       CHAR(64),
    @Servicios           dbo.ServicioAutorizacionTipo READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Id BIGINT, @HashExistente CHAR(64);

    BEGIN TRANSACTION;

    -- UPDLOCK + HOLDLOCK bloquea el rango de la clave: dos solicitudes simultáneas con la misma
    -- Idempotency-Key se serializan y la segunda ve la fila que insertó la primera.
    SELECT @Id = Id, @HashExistente = HashSolicitud
    FROM dbo.Autorizaciones WITH (UPDLOCK, HOLDLOCK)
    WHERE IdempotencyKey = @IdempotencyKey;

    IF @Id IS NOT NULL
    BEGIN
        IF @HashExistente <> @HashSolicitud
            THROW 50004, N'La Idempotency-Key ya fue utilizada con una solicitud distinta.', 1;

        COMMIT TRANSACTION;
        SELECT @Id AS Id, CAST(1 AS BIT) AS EsRepeticion;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM @Servicios)
        THROW 50005, N'La autorización debe contener al menos un servicio.', 1;

    EXEC dbo.usp_Autorizacion_ValidarReferencias @AfiliadoId, @PrestadorId, @Servicios;

    DECLARE @Secuencia BIGINT = NEXT VALUE FOR dbo.SecuenciaAutorizacion;
    DECLARE @Numero VARCHAR(20) =
        CONCAT('AUT-', YEAR(SYSUTCDATETIME()), '-', RIGHT(CONCAT('0000000000', @Secuencia), 10));

    INSERT INTO dbo.Autorizaciones
        (NumeroAutorizacion, AfiliadoId, PrestadorId, FechaServicio, Observaciones, Estado,
         MontoReclamadoTotal, MontoArsTotal, MontoAfiliadoTotal, CreadoPor, IdempotencyKey, HashSolicitud)
    VALUES
        (@Numero, @AfiliadoId, @PrestadorId, @FechaServicio, @Observaciones, 1,
         @MontoReclamadoTotal, @MontoArsTotal, @MontoAfiliadoTotal, @Usuario, @IdempotencyKey, @HashSolicitud);

    SET @Id = SCOPE_IDENTITY();

    INSERT INTO dbo.AutorizacionesDetalle
        (AutorizacionId, TipoServicioId, Descripcion, MontoReclamado, PorcentajeCobertura, MontoArs, MontoAfiliado)
    SELECT @Id, TipoServicioId, Descripcion, MontoReclamado, PorcentajeCobertura, MontoArs, MontoAfiliado
    FROM @Servicios
    ORDER BY Orden;

    EXEC dbo.usp_Outbox_Registrar @Id, 'autorizacion.creada';

    COMMIT TRANSACTION;

    SELECT @Id AS Id, CAST(0 AS BIT) AS EsRepeticion;
END
