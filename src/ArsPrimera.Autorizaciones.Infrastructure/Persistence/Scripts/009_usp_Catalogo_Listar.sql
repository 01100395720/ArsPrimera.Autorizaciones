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
