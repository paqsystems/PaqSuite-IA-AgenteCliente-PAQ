CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_SueldLegajos_List
    @FilterNroLegajo NVARCHAR(20) = NULL,
    @FilterApellido NVARCHAR(100) = NULL,
    @FilterNombre NVARCHAR(100) = NULL,
    @FilterIdSueldTarea INT = NULL,
    @Sort NVARCHAR(50) = NULL,
    @Dir NVARCHAR(4) = NULL,
    @DictionaryDb SYSNAME = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_SUELD_LEGAJOS', N'U') IS NULL
    BEGIN
        SELECT
            CAST(NULL AS INT) AS id,
            CAST(NULL AS INT) AS nro_legajo,
            CAST(NULL AS NVARCHAR(100)) AS apellido,
            CAST(NULL AS NVARCHAR(100)) AS nombre,
            CAST(NULL AS NVARCHAR(200)) AS nombre_completo,
            CAST(NULL AS NVARCHAR(15)) AS cuil,
            CAST(NULL AS INT) AS id_sueld_tarea,
            CAST(NULL AS NVARCHAR(30)) AS tarea_codigo,
            CAST(NULL AS NVARCHAR(200)) AS tarea_descripcion,
            CAST(NULL AS INT) AS id_usuario,
            CAST(NULL AS NVARCHAR(300)) AS usuario_etiqueta
        WHERE 1 = 0;
        RETURN;
    END;

    DECLARE @SortCol NVARCHAR(50) = UPPER(LTRIM(RTRIM(ISNULL(NULLIF(@Sort, N''), N'NRO_LEGAJO'))));
    DECLARE @DirNorm NVARCHAR(4) = CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(@Dir, N'ASC')))) = N'DESC' THEN N'DESC' ELSE N'ASC' END;
    IF @SortCol NOT IN (N'NRO_LEGAJO', N'APELLIDO', N'NOMBRE', N'ID')
        SET @SortCol = N'NRO_LEGAJO';

    DECLARE @joinTarea NVARCHAR(MAX) = N'';
    IF OBJECT_ID(N'dbo.PQ_SUELD_TAREAS', N'U') IS NOT NULL
        SET @joinTarea = N' LEFT JOIN dbo.PQ_SUELD_TAREAS t ON t.ID = l.ID_SUELD_TAREA';

    DECLARE @userExpr NVARCHAR(MAX) = N'CAST(NULL AS NVARCHAR(300))';
    DECLARE @joinUser NVARCHAR(MAX) = N'';
    IF @DictionaryDb IS NOT NULL
       AND @DictionaryDb <> N''
       AND @DictionaryDb LIKE N'[A-Za-z_][A-Za-z0-9_]%'
       AND OBJECT_ID(QUOTENAME(@DictionaryDb) + N'.dbo.USERS', N'U') IS NOT NULL
    BEGIN
        SET @joinUser = N' LEFT JOIN ' + QUOTENAME(@DictionaryDb) + N'.dbo.USERS u ON u.id = l.ID_USUARIO';
        SET @userExpr = N'NULLIF(LTRIM(RTRIM(
            CASE
                WHEN NULLIF(LTRIM(RTRIM(u.codigo)), N'''') IS NOT NULL AND NULLIF(LTRIM(RTRIM(u.name_user)), N'''') IS NOT NULL
                    THEN LTRIM(RTRIM(u.codigo)) + N'' — '' + LTRIM(RTRIM(u.name_user))
                WHEN NULLIF(LTRIM(RTRIM(u.codigo)), N'''') IS NOT NULL THEN LTRIM(RTRIM(u.codigo))
                WHEN NULLIF(LTRIM(RTRIM(u.name_user)), N'''') IS NOT NULL THEN LTRIM(RTRIM(u.name_user))
                ELSE LTRIM(RTRIM(u.email))
            END
        )), N'''')';
    END;

    DECLARE @sql NVARCHAR(MAX) = N'
    SELECT
        CAST(l.ID AS INT) AS id,
        CAST(l.NRO_LEGAJO AS INT) AS nro_legajo,
        LTRIM(RTRIM(CAST(l.APELLIDO AS NVARCHAR(100)))) AS apellido,
        LTRIM(RTRIM(CAST(l.NOMBRE AS NVARCHAR(100)))) AS nombre,
        NULLIF(LTRIM(RTRIM(
            CASE
                WHEN NULLIF(LTRIM(RTRIM(CAST(l.APELLIDO AS NVARCHAR(100)))), N'''') IS NOT NULL
                 AND NULLIF(LTRIM(RTRIM(CAST(l.NOMBRE AS NVARCHAR(100)))), N'''') IS NOT NULL
                    THEN LTRIM(RTRIM(CAST(l.APELLIDO AS NVARCHAR(100)))) + N'', '' + LTRIM(RTRIM(CAST(l.NOMBRE AS NVARCHAR(100))))
                WHEN NULLIF(LTRIM(RTRIM(CAST(l.APELLIDO AS NVARCHAR(100)))), N'''') IS NOT NULL
                    THEN LTRIM(RTRIM(CAST(l.APELLIDO AS NVARCHAR(100))))
                WHEN NULLIF(LTRIM(RTRIM(CAST(l.NOMBRE AS NVARCHAR(100)))), N'''') IS NOT NULL
                    THEN LTRIM(RTRIM(CAST(l.NOMBRE AS NVARCHAR(100))))
                ELSE CAST(l.NRO_LEGAJO AS NVARCHAR(20))
            END
        )), N'''') AS nombre_completo,
        LTRIM(RTRIM(CAST(l.CUIL AS NVARCHAR(15)))) AS cuil,
        CAST(l.ID_SUELD_TAREA AS INT) AS id_sueld_tarea,
        LTRIM(RTRIM(CAST(t.CODIGO AS NVARCHAR(30)))) AS tarea_codigo,
        LTRIM(RTRIM(CAST(t.DESCRIPCION AS NVARCHAR(200)))) AS tarea_descripcion,
        CAST(l.ID_USUARIO AS INT) AS id_usuario,
        ' + @userExpr + N' AS usuario_etiqueta
    FROM dbo.PQ_SUELD_LEGAJOS l
    ' + @joinTarea + @joinUser + N'
    WHERE (@FilterNroLegajo IS NULL OR CAST(l.NRO_LEGAJO AS NVARCHAR(20)) LIKE N''%'' + @FilterNroLegajo + N''%'')
      AND (@FilterApellido IS NULL OR l.APELLIDO LIKE N''%'' + @FilterApellido + N''%'')
      AND (@FilterNombre IS NULL OR l.NOMBRE LIKE N''%'' + @FilterNombre + N''%'')
      AND (@FilterIdSueldTarea IS NULL OR l.ID_SUELD_TAREA = @FilterIdSueldTarea)
    ORDER BY ' + QUOTENAME(@SortCol) + N' ' + @DirNorm + N';';

    EXEC sys.sp_executesql
        @sql,
        N'@FilterNroLegajo NVARCHAR(20), @FilterApellido NVARCHAR(100), @FilterNombre NVARCHAR(100), @FilterIdSueldTarea INT',
        @FilterNroLegajo = @FilterNroLegajo,
        @FilterApellido = @FilterApellido,
        @FilterNombre = @FilterNombre,
        @FilterIdSueldTarea = @FilterIdSueldTarea;
END
GO
