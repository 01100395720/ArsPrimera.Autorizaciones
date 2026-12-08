IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE SEQUENCE [SecuenciaAutorizacion] START WITH 1 INCREMENT BY 1 NO CYCLE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE TABLE [Intermediarios] (
        [Id] int NOT NULL,
        [Codigo] varchar(20) NOT NULL,
        [Nombre] nvarchar(150) NOT NULL,
        [Rnc] varchar(11) NULL,
        [Activo] bit NOT NULL,
        CONSTRAINT [PK_Intermediarios] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE TABLE [OutboxMensajes] (
        [Id] bigint NOT NULL IDENTITY,
        [TipoEvento] varchar(100) NOT NULL,
        [Payload] nvarchar(max) NOT NULL,
        [FechaCreacion] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [FechaProcesado] datetime2 NULL,
        [Intentos] int NOT NULL,
        [BloqueadoHasta] datetime2 NULL,
        [UltimoError] nvarchar(1000) NULL,
        CONSTRAINT [PK_OutboxMensajes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE TABLE [TiposPrestadores] (
        [Id] int NOT NULL,
        [Codigo] varchar(10) NOT NULL,
        [Nombre] nvarchar(100) NOT NULL,
        [Activo] bit NOT NULL,
        CONSTRAINT [PK_TiposPrestadores] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE TABLE [TiposServicios] (
        [Id] int NOT NULL,
        [Codigo] varchar(10) NOT NULL,
        [Nombre] nvarchar(100) NOT NULL,
        [Activo] bit NOT NULL,
        CONSTRAINT [PK_TiposServicios] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE TABLE [Contratantes] (
        [Id] int NOT NULL,
        [Codigo] varchar(20) NOT NULL,
        [Nombre] nvarchar(150) NOT NULL,
        [Rnc] varchar(11) NOT NULL,
        [IntermediarioId] int NULL,
        [Activo] bit NOT NULL,
        CONSTRAINT [PK_Contratantes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Contratantes_Intermediarios_IntermediarioId] FOREIGN KEY ([IntermediarioId]) REFERENCES [Intermediarios] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE TABLE [Prestadores] (
        [Id] int NOT NULL,
        [Codigo] varchar(20) NOT NULL,
        [Nombre] nvarchar(150) NOT NULL,
        [Rnc] varchar(11) NULL,
        [TipoPrestadorId] int NOT NULL,
        [Activo] bit NOT NULL,
        CONSTRAINT [PK_Prestadores] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Prestadores_TiposPrestadores_TipoPrestadorId] FOREIGN KEY ([TipoPrestadorId]) REFERENCES [TiposPrestadores] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE TABLE [Afiliados] (
        [Id] int NOT NULL,
        [NumeroAfiliado] varchar(20) NOT NULL,
        [Cedula] char(11) NOT NULL,
        [Nombres] nvarchar(100) NOT NULL,
        [Apellidos] nvarchar(100) NOT NULL,
        [FechaNacimiento] date NOT NULL,
        [ContratanteId] int NOT NULL,
        [Activo] bit NOT NULL,
        CONSTRAINT [PK_Afiliados] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Afiliados_Contratantes_ContratanteId] FOREIGN KEY ([ContratanteId]) REFERENCES [Contratantes] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE TABLE [Autorizaciones] (
        [Id] bigint NOT NULL IDENTITY,
        [NumeroAutorizacion] varchar(20) NOT NULL,
        [AfiliadoId] int NOT NULL,
        [PrestadorId] int NOT NULL,
        [FechaServicio] date NOT NULL,
        [Observaciones] nvarchar(500) NULL,
        [Estado] tinyint NOT NULL,
        [MontoReclamadoTotal] decimal(18,2) NOT NULL,
        [MontoArsTotal] decimal(18,2) NOT NULL,
        [MontoAfiliadoTotal] decimal(18,2) NOT NULL,
        [FechaCreacion] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreadoPor] varchar(100) NOT NULL,
        [FechaModificacion] datetime2 NULL,
        [ModificadoPor] varchar(100) NULL,
        [FechaInactivacion] datetime2 NULL,
        [InactivadoPor] varchar(100) NULL,
        [MotivoInactivacion] nvarchar(250) NULL,
        [RowVersion] rowversion NOT NULL,
        [HashSolicitud] char(64) NULL,
        [IdempotencyKey] varchar(100) NULL,
        CONSTRAINT [PK_Autorizaciones] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Autorizaciones_Estado] CHECK ([Estado] IN (1, 2)),
        CONSTRAINT [CK_Autorizaciones_Inactivacion] CHECK (([Estado] = 1 AND [FechaInactivacion] IS NULL) OR ([Estado] = 2 AND [FechaInactivacion] IS NOT NULL)),
        CONSTRAINT [CK_Autorizaciones_Montos] CHECK ([MontoReclamadoTotal] > 0 AND [MontoArsTotal] >= 0 AND [MontoAfiliadoTotal] >= 0 AND [MontoArsTotal] + [MontoAfiliadoTotal] = [MontoReclamadoTotal]),
        CONSTRAINT [FK_Autorizaciones_Afiliados_AfiliadoId] FOREIGN KEY ([AfiliadoId]) REFERENCES [Afiliados] ([Id]),
        CONSTRAINT [FK_Autorizaciones_Prestadores_PrestadorId] FOREIGN KEY ([PrestadorId]) REFERENCES [Prestadores] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE TABLE [AutorizacionesDetalle] (
        [Id] bigint NOT NULL IDENTITY,
        [AutorizacionId] bigint NOT NULL,
        [TipoServicioId] int NOT NULL,
        [Descripcion] nvarchar(250) NULL,
        [MontoReclamado] decimal(18,2) NOT NULL,
        [PorcentajeCobertura] decimal(5,2) NOT NULL,
        [MontoArs] decimal(18,2) NOT NULL,
        [MontoAfiliado] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_AutorizacionesDetalle] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AutorizacionesDetalle_Distribucion] CHECK ([MontoArs] >= 0 AND [MontoAfiliado] >= 0 AND [MontoArs] + [MontoAfiliado] = [MontoReclamado]),
        CONSTRAINT [CK_AutorizacionesDetalle_MontoReclamado] CHECK ([MontoReclamado] > 0),
        CONSTRAINT [CK_AutorizacionesDetalle_Porcentaje] CHECK ([PorcentajeCobertura] BETWEEN 0 AND 100),
        CONSTRAINT [FK_AutorizacionesDetalle_Autorizaciones_AutorizacionId] FOREIGN KEY ([AutorizacionId]) REFERENCES [Autorizaciones] ([Id]),
        CONSTRAINT [FK_AutorizacionesDetalle_TiposServicios_TipoServicioId] FOREIGN KEY ([TipoServicioId]) REFERENCES [TiposServicios] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'IntermediarioId', N'Nombre', N'Rnc') AND [object_id] = OBJECT_ID(N'[Contratantes]'))
        SET IDENTITY_INSERT [Contratantes] ON;
    EXEC(N'INSERT INTO [Contratantes] ([Id], [Activo], [Codigo], [IntermediarioId], [Nombre], [Rnc])
    VALUES (3, CAST(1 AS bit), ''CTR-003'', NULL, N''Servicios Técnicos del Este'', ''130000003'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'IntermediarioId', N'Nombre', N'Rnc') AND [object_id] = OBJECT_ID(N'[Contratantes]'))
        SET IDENTITY_INSERT [Contratantes] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'Nombre', N'Rnc') AND [object_id] = OBJECT_ID(N'[Intermediarios]'))
        SET IDENTITY_INSERT [Intermediarios] ON;
    EXEC(N'INSERT INTO [Intermediarios] ([Id], [Activo], [Codigo], [Nombre], [Rnc])
    VALUES (1, CAST(1 AS bit), ''INT-001'', N''Corredora de Seguros Alfa'', ''101000001''),
    (2, CAST(1 AS bit), ''INT-002'', N''Beta Asesores de Salud'', ''101000002''),
    (3, CAST(0 AS bit), ''INT-003'', N''Gamma Intermediarios (inactivo)'', NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'Nombre', N'Rnc') AND [object_id] = OBJECT_ID(N'[Intermediarios]'))
        SET IDENTITY_INSERT [Intermediarios] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[TiposPrestadores]'))
        SET IDENTITY_INSERT [TiposPrestadores] ON;
    EXEC(N'INSERT INTO [TiposPrestadores] ([Id], [Activo], [Codigo], [Nombre])
    VALUES (1, CAST(1 AS bit), ''MED'', N''Médico''),
    (2, CAST(1 AS bit), ''FAR'', N''Farmacia''),
    (3, CAST(1 AS bit), ''CLI'', N''Clínica''),
    (4, CAST(1 AS bit), ''LAB'', N''Laboratorio'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[TiposPrestadores]'))
        SET IDENTITY_INSERT [TiposPrestadores] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[TiposServicios]'))
        SET IDENTITY_INSERT [TiposServicios] ON;
    EXEC(N'INSERT INTO [TiposServicios] ([Id], [Activo], [Codigo], [Nombre])
    VALUES (1, CAST(1 AS bit), ''CON'', N''Consulta''),
    (2, CAST(1 AS bit), ''EME'', N''Emergencia''),
    (3, CAST(1 AS bit), ''HOS'', N''Hospitalización''),
    (4, CAST(1 AS bit), ''LAB'', N''Laboratorio''),
    (5, CAST(1 AS bit), ''IMG'', N''Imágenes'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'Nombre') AND [object_id] = OBJECT_ID(N'[TiposServicios]'))
        SET IDENTITY_INSERT [TiposServicios] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Apellidos', N'Cedula', N'ContratanteId', N'FechaNacimiento', N'Nombres', N'NumeroAfiliado') AND [object_id] = OBJECT_ID(N'[Afiliados]'))
        SET IDENTITY_INSERT [Afiliados] ON;
    EXEC(N'INSERT INTO [Afiliados] ([Id], [Activo], [Apellidos], [Cedula], [ContratanteId], [FechaNacimiento], [Nombres], [NumeroAfiliado])
    VALUES (5, CAST(1 AS bit), N''Fernández Cruz'', ''00000000005'', 3, ''2001-06-18'', N''Marta'', ''AF-0000005''),
    (6, CAST(1 AS bit), N''Ramírez Castillo'', ''00000000006'', 3, ''1970-02-07'', N''Jorge'', ''AF-0000006''),
    (9, CAST(1 AS bit), N''Núñez Rosario'', ''00000000009'', 3, ''1995-03-14'', N''Sofía'', ''AF-0000009'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Apellidos', N'Cedula', N'ContratanteId', N'FechaNacimiento', N'Nombres', N'NumeroAfiliado') AND [object_id] = OBJECT_ID(N'[Afiliados]'))
        SET IDENTITY_INSERT [Afiliados] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'IntermediarioId', N'Nombre', N'Rnc') AND [object_id] = OBJECT_ID(N'[Contratantes]'))
        SET IDENTITY_INSERT [Contratantes] ON;
    EXEC(N'INSERT INTO [Contratantes] ([Id], [Activo], [Codigo], [IntermediarioId], [Nombre], [Rnc])
    VALUES (1, CAST(1 AS bit), ''CTR-001'', 1, N''Industrias del Caribe SRL'', ''130000001''),
    (2, CAST(1 AS bit), ''CTR-002'', 2, N''Comercial Las Palmas SA'', ''130000002''),
    (4, CAST(0 AS bit), ''CTR-004'', 1, N''Constructora Horizonte (inactiva)'', ''130000004'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'IntermediarioId', N'Nombre', N'Rnc') AND [object_id] = OBJECT_ID(N'[Contratantes]'))
        SET IDENTITY_INSERT [Contratantes] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'Nombre', N'Rnc', N'TipoPrestadorId') AND [object_id] = OBJECT_ID(N'[Prestadores]'))
        SET IDENTITY_INSERT [Prestadores] ON;
    EXEC(N'INSERT INTO [Prestadores] ([Id], [Activo], [Codigo], [Nombre], [Rnc], [TipoPrestadorId])
    VALUES (1, CAST(1 AS bit), ''PRE-001'', N''Dra. Carmen Valdez - Medicina Interna'', NULL, 1),
    (2, CAST(1 AS bit), ''PRE-002'', N''Dr. Andrés Polanco - Pediatría'', NULL, 1),
    (3, CAST(1 AS bit), ''PRE-003'', N''Farmacia Salud Total'', ''102000001'', 2),
    (4, CAST(1 AS bit), ''PRE-004'', N''Farmacia del Pueblo'', ''102000002'', 2),
    (5, CAST(1 AS bit), ''PRE-005'', N''Clínica Central'', ''102000003'', 3),
    (6, CAST(1 AS bit), ''PRE-006'', N''Centro Médico del Norte'', ''102000004'', 3),
    (7, CAST(1 AS bit), ''PRE-007'', N''Laboratorio Clínico Referencia'', ''102000005'', 4),
    (8, CAST(0 AS bit), ''PRE-008'', N''Laboratorio Diagnóstico (inactivo)'', ''102000006'', 4)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Codigo', N'Nombre', N'Rnc', N'TipoPrestadorId') AND [object_id] = OBJECT_ID(N'[Prestadores]'))
        SET IDENTITY_INSERT [Prestadores] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Apellidos', N'Cedula', N'ContratanteId', N'FechaNacimiento', N'Nombres', N'NumeroAfiliado') AND [object_id] = OBJECT_ID(N'[Afiliados]'))
        SET IDENTITY_INSERT [Afiliados] ON;
    EXEC(N'INSERT INTO [Afiliados] ([Id], [Activo], [Apellidos], [Cedula], [ContratanteId], [FechaNacimiento], [Nombres], [NumeroAfiliado])
    VALUES (1, CAST(1 AS bit), N''Pérez Gómez'', ''00000000001'', 1, ''1985-04-12'', N''Ana María'', ''AF-0000001''),
    (2, CAST(1 AS bit), N''Rodríguez Díaz'', ''00000000002'', 1, ''1978-09-03'', N''Carlos'', ''AF-0000002''),
    (3, CAST(1 AS bit), N''Martínez Peña'', ''00000000003'', 2, ''1992-01-25'', N''Lucía'', ''AF-0000003''),
    (4, CAST(1 AS bit), N''Sánchez Reyes'', ''00000000004'', 2, ''1965-11-30'', N''Pedro'', ''AF-0000004''),
    (7, CAST(1 AS bit), N''Torres Medina'', ''00000000007'', 1, ''1988-08-21'', N''Elena'', ''AF-0000007''),
    (8, CAST(1 AS bit), N''Herrera Vargas'', ''00000000008'', 2, ''1959-12-02'', N''Luis'', ''AF-0000008''),
    (10, CAST(0 AS bit), N''Jiménez Mora (inactivo)'', ''00000000010'', 4, ''1980-05-09'', N''Ramón'', ''AF-0000010'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Activo', N'Apellidos', N'Cedula', N'ContratanteId', N'FechaNacimiento', N'Nombres', N'NumeroAfiliado') AND [object_id] = OBJECT_ID(N'[Afiliados]'))
        SET IDENTITY_INSERT [Afiliados] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Afiliados_Cedula] ON [Afiliados] ([Cedula]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE INDEX [IX_Afiliados_ContratanteId] ON [Afiliados] ([ContratanteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Afiliados_NumeroAfiliado] ON [Afiliados] ([NumeroAfiliado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE INDEX [IX_Autorizaciones_AfiliadoId_FechaServicio] ON [Autorizaciones] ([AfiliadoId], [FechaServicio]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE INDEX [IX_Autorizaciones_Estado_FechaServicio] ON [Autorizaciones] ([Estado], [FechaServicio]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE INDEX [IX_Autorizaciones_FechaServicio] ON [Autorizaciones] ([FechaServicio] DESC, [Id] DESC) INCLUDE ([NumeroAutorizacion], [Estado], [AfiliadoId], [PrestadorId], [MontoReclamadoTotal], [MontoArsTotal], [MontoAfiliadoTotal]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Autorizaciones_IdempotencyKey] ON [Autorizaciones] ([IdempotencyKey]) WHERE [IdempotencyKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Autorizaciones_NumeroAutorizacion] ON [Autorizaciones] ([NumeroAutorizacion]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE INDEX [IX_Autorizaciones_PrestadorId_FechaServicio] ON [Autorizaciones] ([PrestadorId], [FechaServicio]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE INDEX [IX_AutorizacionesDetalle_AutorizacionId] ON [AutorizacionesDetalle] ([AutorizacionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE INDEX [IX_AutorizacionesDetalle_TipoServicioId] ON [AutorizacionesDetalle] ([TipoServicioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Contratantes_Codigo] ON [Contratantes] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE INDEX [IX_Contratantes_IntermediarioId] ON [Contratantes] ([IntermediarioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Contratantes_Rnc] ON [Contratantes] ([Rnc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Intermediarios_Codigo] ON [Intermediarios] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_OutboxMensajes_Pendientes] ON [OutboxMensajes] ([Id]) WHERE [FechaProcesado] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Prestadores_Codigo] ON [Prestadores] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE INDEX [IX_Prestadores_TipoPrestadorId] ON [Prestadores] ([TipoPrestadorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TiposPrestadores_Codigo] ON [TiposPrestadores] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TiposServicios_Codigo] ON [TiposServicios] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010943_Inicial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201010943_Inicial', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
    -- Listado paginado de cualquiera de los catálogos con un contrato común (Id, Codigo, Nombre, Activo).
    -- @Tipo: 0 Afiliados, 1 Intermediarios, 2 Prestadores, 3 Contratantes, 4 TiposPrestadores, 5 TiposServicios.
    CREATE OR ALTER PROCEDURE dbo.usp_Catalogo_Listar
        @Tipo         TINYINT,
        @Buscar       NVARCHAR(100) = NULL,
        @SoloActivos  BIT = 1,
        @Pagina       INT = 1,
        @TamanoPagina INT = 20
    AS
    BEGIN
        SET NOCOUNT ON;

        -- Se escapan los comodines de LIKE para que el texto se busque literalmente.
        DECLARE @Patron NVARCHAR(400) =
            CASE WHEN @Buscar IS NULL OR LTRIM(RTRIM(@Buscar)) = N'' THEN NULL
                 ELSE CONCAT(N'%',
                             REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Buscar)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]'),
                             N'%') END;

        DECLARE @Items TABLE (Id INT NOT NULL, Codigo VARCHAR(20) NOT NULL, Nombre NVARCHAR(201) NOT NULL, Activo BIT NOT NULL);

        IF @Tipo = 0
            INSERT INTO @Items SELECT Id, NumeroAfiliado, CONCAT(Nombres, N' ', Apellidos), Activo FROM dbo.Afiliados;
        ELSE IF @Tipo = 1
            INSERT INTO @Items SELECT Id, Codigo, Nombre, Activo FROM dbo.Intermediarios;
        ELSE IF @Tipo = 2
            INSERT INTO @Items SELECT Id, Codigo, Nombre, Activo FROM dbo.Prestadores;
        ELSE IF @Tipo = 3
            INSERT INTO @Items SELECT Id, Codigo, Nombre, Activo FROM dbo.Contratantes;
        ELSE IF @Tipo = 4
            INSERT INTO @Items SELECT Id, Codigo, Nombre, Activo FROM dbo.TiposPrestadores;
        ELSE IF @Tipo = 5
            INSERT INTO @Items SELECT Id, Codigo, Nombre, Activo FROM dbo.TiposServicios;
        ELSE
            THROW 50020, N'Tipo de catálogo no válido.', 1;

        DELETE FROM @Items
        WHERE (@SoloActivos = 1 AND Activo = 0)
           OR (@Patron IS NOT NULL AND Nombre NOT LIKE @Patron AND Codigo NOT LIKE @Patron);

        SELECT COUNT(*) AS Total FROM @Items;

        SELECT Id, Codigo, Nombre, Activo
        FROM @Items
        ORDER BY Nombre, Id
        OFFSET (@Pagina - 1) * @TamanoPagina ROWS
        FETCH NEXT @TamanoPagina ROWS ONLY;
    END

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201010944_ProcedimientosAlmacenados'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201010944_ProcedimientosAlmacenados', N'10.0.15');
END;

COMMIT;
GO

