CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_SueldTareas_List
    @FilterCodigo NVARCHAR(200) = NULL,
    @FilterDescripcion NVARCHAR(500) = NULL,
    @Sort NVARCHAR(50) = NULL,
    @Dir NVARCHAR(4) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_SUELD_TAREAS', N'U') IS NULL
    BEGIN
        SELECT CAST(NULL AS INT) AS id, CAST(NULL AS NVARCHAR(30)) AS codigo, CAST(NULL AS NVARCHAR(200)) AS descripcion
        WHERE 1 = 0;
        RETURN;
    END;

    DECLARE @SortCol NVARCHAR(50) = UPPER(LTRIM(RTRIM(ISNULL(NULLIF(@Sort, N''), N'CODIGO'))));
    DECLARE @DirNorm NVARCHAR(4) = CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(@Dir, N'ASC')))) = N'DESC' THEN N'DESC' ELSE N'ASC' END;
    IF @SortCol NOT IN (N'CODIGO', N'DESCRIPCION', N'ID')
        SET @SortCol = N'CODIGO';

    DECLARE @sql NVARCHAR(MAX) = N'
    SELECT CAST(ID AS INT) AS id,
           LTRIM(RTRIM(CAST(CODIGO AS NVARCHAR(30)))) AS codigo,
           LTRIM(RTRIM(CAST(DESCRIPCION AS NVARCHAR(200)))) AS descripcion
    FROM dbo.PQ_SUELD_TAREAS
    WHERE (@FilterCodigo IS NULL OR CODIGO LIKE N''%'' + @FilterCodigo + N''%'')
      AND (@FilterDescripcion IS NULL OR DESCRIPCION LIKE N''%'' + @FilterDescripcion + N''%'')
    ORDER BY ' + QUOTENAME(@SortCol) + N' ' + @DirNorm + N';';

    EXEC sys.sp_executesql
        @sql,
        N'@FilterCodigo NVARCHAR(200), @FilterDescripcion NVARCHAR(500)',
        @FilterCodigo = @FilterCodigo,
        @FilterDescripcion = @FilterDescripcion;
END
GO

CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_SueldTareas_Create
    @Codigo NVARCHAR(30),
    @Descripcion NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_SUELD_TAREAS', N'U') IS NULL
    BEGIN
        SELECT CAST(N'tablaNoExiste' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    DECLARE @c NVARCHAR(30) = LTRIM(RTRIM(@Codigo));
    DECLARE @d NVARCHAR(200) = NULLIF(LTRIM(RTRIM(@Descripcion)), N'');
    IF @c IS NULL OR @c = N'' OR LEN(@c) > 30
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM dbo.PQ_SUELD_TAREAS WHERE CODIGO = @c)
    BEGIN
        SELECT CAST(N'DUPLICATE_CODE' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    INSERT INTO dbo.PQ_SUELD_TAREAS (CODIGO, DESCRIPCION) VALUES (@c, @d);
    DECLARE @newId INT = CAST(SCOPE_IDENTITY() AS INT);
    SELECT CAST(N'OK' AS NVARCHAR(50)) AS resultCode, CAST(ID AS INT) AS id, CODIGO AS codigo, DESCRIPCION AS descripcion
    FROM dbo.PQ_SUELD_TAREAS WHERE ID = @newId;
END
GO

CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_SueldTareas_Update
    @Id INT,
    @Codigo NVARCHAR(30),
    @Descripcion NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_SUELD_TAREAS', N'U') IS NULL
    BEGIN
        SELECT CAST(N'tablaNoExiste' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF @Id IS NULL OR @Id <= 0
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.PQ_SUELD_TAREAS WHERE ID = @Id)
    BEGIN
        SELECT CAST(N'NOT_FOUND' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    DECLARE @c NVARCHAR(30) = LTRIM(RTRIM(@Codigo));
    DECLARE @d NVARCHAR(200) = NULLIF(LTRIM(RTRIM(@Descripcion)), N'');
    IF @c IS NULL OR @c = N'' OR LEN(@c) > 30
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM dbo.PQ_SUELD_TAREAS WHERE CODIGO = @c AND ID <> @Id)
    BEGIN
        SELECT CAST(N'DUPLICATE_CODE' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    UPDATE dbo.PQ_SUELD_TAREAS SET CODIGO = @c, DESCRIPCION = @d WHERE ID = @Id;
    SELECT CAST(N'OK' AS NVARCHAR(50)) AS resultCode, CAST(ID AS INT) AS id, CODIGO AS codigo, DESCRIPCION AS descripcion
    FROM dbo.PQ_SUELD_TAREAS WHERE ID = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_SueldTareas_Delete
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_SUELD_TAREAS', N'U') IS NULL
    BEGIN
        SELECT CAST(N'tablaNoExiste' AS NVARCHAR(50)) AS resultCode, CAST(NULL AS INT) AS id, CAST(0 AS BIT) AS eliminado;
        RETURN;
    END;

    IF @Id IS NULL OR @Id <= 0
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode, CAST(NULL AS INT) AS id, CAST(0 AS BIT) AS eliminado;
        RETURN;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.PQ_SUELD_TAREAS WHERE ID = @Id)
    BEGIN
        SELECT CAST(N'NOT_FOUND' AS NVARCHAR(50)) AS resultCode, @Id AS id, CAST(0 AS BIT) AS eliminado;
        RETURN;
    END;

    IF OBJECT_ID(N'dbo.PQ_SUELD_LEGAJOS', N'U') IS NOT NULL
       AND EXISTS (SELECT 1 FROM dbo.PQ_SUELD_LEGAJOS WHERE ID_SUELD_TAREA = @Id)
    BEGIN
        SELECT CAST(N'REFERENCED' AS NVARCHAR(50)) AS resultCode, @Id AS id, CAST(0 AS BIT) AS eliminado;
        RETURN;
    END;

    DELETE FROM dbo.PQ_SUELD_TAREAS WHERE ID = @Id;
    SELECT CAST(N'OK' AS NVARCHAR(50)) AS resultCode, @Id AS id, CAST(1 AS BIT) AS eliminado;
END
GO
