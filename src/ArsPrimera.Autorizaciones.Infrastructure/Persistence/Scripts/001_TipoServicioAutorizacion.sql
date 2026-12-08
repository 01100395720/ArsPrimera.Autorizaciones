-- Tipo tabla para enviar los servicios de una autorización en una sola llamada (TVP).
-- Los montos llegan ya distribuidos por la política de cobertura de la aplicación; la base
-- de datos los valida con restricciones CHECK, pero no decide el porcentaje.
IF TYPE_ID(N'dbo.ServicioAutorizacionTipo') IS NULL
    EXEC (N'CREATE TYPE dbo.ServicioAutorizacionTipo AS TABLE
    (
        Orden               INT            NOT NULL PRIMARY KEY,
        TipoServicioId      INT            NOT NULL,
        Descripcion         NVARCHAR(250)  NULL,
        MontoReclamado      DECIMAL(18, 2) NOT NULL,
        PorcentajeCobertura DECIMAL(5, 2)  NOT NULL,
        MontoArs            DECIMAL(18, 2) NOT NULL,
        MontoAfiliado       DECIMAL(18, 2) NOT NULL
    );');
