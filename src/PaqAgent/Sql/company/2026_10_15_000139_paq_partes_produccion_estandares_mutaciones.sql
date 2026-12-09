CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_EstandaresArticuloOperacion_Create
    @IdArticulo INT = NULL,
    @IdOperacion INT,
    @UnidadesHoraStd DECIMAL(18, 4),
    @MinutosPreparacionStd INT = NULL,
    @Notas NVARCHAR(200) = NULL,
    @VigenteDesde DATE = NULL,
    @VigenteHasta DATE = NULL,
    @Activo BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_PRD_ARTICULO_OPERACION_STD', N'U') IS NULL
    BEGIN
        SELECT CAST(N'tablaNoExiste' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF @IdOperacion IS NULL OR @IdOperacion <= 0 OR @UnidadesHoraStd IS NULL OR @UnidadesHoraStd <= 0
       OR (@VigenteDesde IS NOT NULL AND @VigenteHasta IS NOT NULL AND @VigenteHasta < @VigenteDesde)
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF OBJECT_ID(N'dbo.PQ_PRD_OPERACIONES', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.PQ_PRD_OPERACIONES WHERE ID_OPERACION = @IdOperacion)
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF ISNULL(@Activo, 1) = 1
       AND EXISTS (
            SELECT 1 FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD o
            WHERE o.ID_OPERACION = @IdOperacion AND o.ACTIVO = 1
              AND ((@IdArticulo IS NULL AND o.ID_ARTICULO IS NULL) OR o.ID_ARTICULO = @IdArticulo)
              AND NOT (
                    (o.VIGENTE_HASTA IS NOT NULL AND @VigenteDesde IS NOT NULL AND o.VIGENTE_HASTA < @VigenteDesde)
                 OR (o.VIGENTE_DESDE IS NOT NULL AND @VigenteHasta IS NOT NULL AND o.VIGENTE_DESDE > @VigenteHasta)
              )
       )
    BEGIN
        SELECT CAST(N'OVERLAP' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    INSERT INTO dbo.PQ_PRD_ARTICULO_OPERACION_STD
        (ID_ARTICULO, ID_OPERACION, UNIDADES_HORA_STD, MINUTOS_PREPARACION_STD, NOTAS, VIGENTE_DESDE, VIGENTE_HASTA, ACTIVO)
    VALUES
        (@IdArticulo, @IdOperacion, @UnidadesHoraStd, @MinutosPreparacionStd, NULLIF(LTRIM(RTRIM(@Notas)), N''), @VigenteDesde, @VigenteHasta, ISNULL(@Activo, 1));

    DECLARE @newId INT = CAST(SCOPE_IDENTITY() AS INT);
    SELECT CAST(N'OK' AS NVARCHAR(50)) AS resultCode,
           CAST(s.ID_ARTICULO_OPERACION_STD AS INT) AS id,
           CAST(s.ID_ARTICULO AS INT) AS id_articulo,
           CAST(s.ID_OPERACION AS INT) AS id_operacion,
           LTRIM(RTRIM(CAST(op.CODIGO_OPERACION AS NVARCHAR(50)))) AS operacion_codigo,
           LTRIM(RTRIM(CAST(op.NOMBRE AS NVARCHAR(100)))) AS operacion_nombre,
           CAST(s.UNIDADES_HORA_STD AS DECIMAL(18,4)) AS unidades_hora_std,
           CAST(s.MINUTOS_PREPARACION_STD AS INT) AS minutos_preparacion_std,
           CAST(s.NOTAS AS NVARCHAR(200)) AS notas,
           CONVERT(VARCHAR(10), s.VIGENTE_DESDE, 23) AS vigente_desde,
           CONVERT(VARCHAR(10), s.VIGENTE_HASTA, 23) AS vigente_hasta,
           CAST(s.ACTIVO AS BIT) AS activo
    FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD s
    LEFT JOIN dbo.PQ_PRD_OPERACIONES op ON op.ID_OPERACION = s.ID_OPERACION
    WHERE s.ID_ARTICULO_OPERACION_STD = @newId;
END
GO

CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_EstandaresArticuloOperacion_Update
    @Id INT,
    @UnidadesHoraStd DECIMAL(18, 4) = NULL,
    @MinutosPreparacionStd INT = NULL,
    @Notas NVARCHAR(200) = NULL,
    @VigenteDesde DATE = NULL,
    @VigenteHasta DATE = NULL,
    @SetVigenteDesde BIT = 0,
    @SetVigenteHasta BIT = 0,
    @Activo BIT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_PRD_ARTICULO_OPERACION_STD', N'U') IS NULL
    BEGIN
        SELECT CAST(N'tablaNoExiste' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF @Id IS NULL OR @Id <= 0
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD WHERE ID_ARTICULO_OPERACION_STD = @Id)
    BEGIN
        SELECT CAST(N'NOT_FOUND' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    DECLARE @idOp INT, @idArt INT, @desde DATE, @hasta DATE, @act BIT;
    SELECT @idOp = ID_OPERACION, @idArt = ID_ARTICULO, @desde = VIGENTE_DESDE, @hasta = VIGENTE_HASTA, @act = ACTIVO
    FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD WHERE ID_ARTICULO_OPERACION_STD = @Id;

    IF @SetVigenteDesde = 1 SET @desde = @VigenteDesde;
    IF @SetVigenteHasta = 1 SET @hasta = @VigenteHasta;
    IF @Activo IS NOT NULL SET @act = @Activo;
    IF @desde IS NOT NULL AND @hasta IS NOT NULL AND @hasta < @desde
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF @UnidadesHoraStd IS NOT NULL AND @UnidadesHoraStd <= 0
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF @act = 1
       AND EXISTS (
            SELECT 1 FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD o
            WHERE o.ID_OPERACION = @idOp AND o.ACTIVO = 1 AND o.ID_ARTICULO_OPERACION_STD <> @Id
              AND ((@idArt IS NULL AND o.ID_ARTICULO IS NULL) OR o.ID_ARTICULO = @idArt)
              AND NOT (
                    (o.VIGENTE_HASTA IS NOT NULL AND @desde IS NOT NULL AND o.VIGENTE_HASTA < @desde)
                 OR (o.VIGENTE_DESDE IS NOT NULL AND @hasta IS NOT NULL AND o.VIGENTE_DESDE > @hasta)
              )
       )
    BEGIN
        SELECT CAST(N'OVERLAP' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    UPDATE dbo.PQ_PRD_ARTICULO_OPERACION_STD
    SET
        UNIDADES_HORA_STD = CASE WHEN @UnidadesHoraStd IS NOT NULL THEN @UnidadesHoraStd ELSE UNIDADES_HORA_STD END,
        MINUTOS_PREPARACION_STD = CASE WHEN @MinutosPreparacionStd IS NOT NULL THEN @MinutosPreparacionStd ELSE MINUTOS_PREPARACION_STD END,
        NOTAS = CASE WHEN @Notas IS NOT NULL THEN NULLIF(LTRIM(RTRIM(@Notas)), N'') ELSE NOTAS END,
        VIGENTE_DESDE = CASE WHEN @SetVigenteDesde = 1 THEN @VigenteDesde ELSE VIGENTE_DESDE END,
        VIGENTE_HASTA = CASE WHEN @SetVigenteHasta = 1 THEN @VigenteHasta ELSE VIGENTE_HASTA END,
        ACTIVO = CASE WHEN @Activo IS NOT NULL THEN @Activo ELSE ACTIVO END
    WHERE ID_ARTICULO_OPERACION_STD = @Id;

    SELECT CAST(N'OK' AS NVARCHAR(50)) AS resultCode,
           CAST(s.ID_ARTICULO_OPERACION_STD AS INT) AS id,
           CAST(s.ID_ARTICULO AS INT) AS id_articulo,
           CAST(s.ID_OPERACION AS INT) AS id_operacion,
           LTRIM(RTRIM(CAST(op.CODIGO_OPERACION AS NVARCHAR(50)))) AS operacion_codigo,
           LTRIM(RTRIM(CAST(op.NOMBRE AS NVARCHAR(100)))) AS operacion_nombre,
           CAST(s.UNIDADES_HORA_STD AS DECIMAL(18,4)) AS unidades_hora_std,
           CAST(s.MINUTOS_PREPARACION_STD AS INT) AS minutos_preparacion_std,
           CAST(s.NOTAS AS NVARCHAR(200)) AS notas,
           CONVERT(VARCHAR(10), s.VIGENTE_DESDE, 23) AS vigente_desde,
           CONVERT(VARCHAR(10), s.VIGENTE_HASTA, 23) AS vigente_hasta,
           CAST(s.ACTIVO AS BIT) AS activo
    FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD s
    LEFT JOIN dbo.PQ_PRD_OPERACIONES op ON op.ID_OPERACION = s.ID_OPERACION
    WHERE s.ID_ARTICULO_OPERACION_STD = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_EstandaresArticuloOperacion_Delete
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_PRD_ARTICULO_OPERACION_STD', N'U') IS NULL
    BEGIN
        SELECT CAST(N'tablaNoExiste' AS NVARCHAR(50)) AS resultCode, CAST(NULL AS INT) AS id, CAST(0 AS BIT) AS eliminado;
        RETURN;
    END;

    IF @Id IS NULL OR @Id <= 0
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode, CAST(NULL AS INT) AS id, CAST(0 AS BIT) AS eliminado;
        RETURN;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD WHERE ID_ARTICULO_OPERACION_STD = @Id)
    BEGIN
        SELECT CAST(N'NOT_FOUND' AS NVARCHAR(50)) AS resultCode, @Id AS id, CAST(0 AS BIT) AS eliminado;
        RETURN;
    END;

    BEGIN TRY
        DELETE FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD WHERE ID_ARTICULO_OPERACION_STD = @Id;
        SELECT CAST(N'OK' AS NVARCHAR(50)) AS resultCode, @Id AS id, CAST(1 AS BIT) AS eliminado;
    END TRY
    BEGIN CATCH
        SELECT CAST(N'REFERENCED' AS NVARCHAR(50)) AS resultCode, @Id AS id, CAST(0 AS BIT) AS eliminado;
    END CATCH
END
GO
