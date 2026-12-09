CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_SueldLegajos_CatalogUsuarios
    @CurrentLegajoId INT = NULL,
    @DictionaryDb SYSNAME
AS
BEGIN
    SET NOCOUNT ON;

    IF @DictionaryDb IS NULL OR @DictionaryDb = N'' OR @DictionaryDb NOT LIKE N'[A-Za-z_][A-Za-z0-9_]%'
    BEGIN
        SELECT
            CAST(NULL AS INT) AS id,
            CAST(NULL AS NVARCHAR(50)) AS codigo,
            CAST(NULL AS NVARCHAR(255)) AS name_user,
            CAST(NULL AS NVARCHAR(255)) AS descripcion,
            CAST(NULL AS NVARCHAR(300)) AS etiqueta
        WHERE 1 = 0;
        RETURN;
    END;

    IF OBJECT_ID(QUOTENAME(@DictionaryDb) + N'.dbo.USERS', N'U') IS NULL
    BEGIN
        SELECT
            CAST(NULL AS INT) AS id,
            CAST(NULL AS NVARCHAR(50)) AS codigo,
            CAST(NULL AS NVARCHAR(255)) AS name_user,
            CAST(NULL AS NVARCHAR(255)) AS descripcion,
            CAST(NULL AS NVARCHAR(300)) AS etiqueta
        WHERE 1 = 0;
        RETURN;
    END;

    DECLARE @sql NVARCHAR(MAX) = N'
SELECT
    CAST(u.id AS INT) AS id,
    NULLIF(LTRIM(RTRIM(u.codigo)), N'''') AS codigo,
    NULLIF(LTRIM(RTRIM(u.name_user)), N'''') AS name_user,
    NULLIF(LTRIM(RTRIM(u.name_user)), N'''') AS descripcion,
    CASE
        WHEN NULLIF(LTRIM(RTRIM(u.codigo)), N'''') IS NOT NULL AND NULLIF(LTRIM(RTRIM(u.name_user)), N'''') IS NOT NULL
            THEN LTRIM(RTRIM(u.codigo)) + N'' — '' + LTRIM(RTRIM(u.name_user))
        WHEN NULLIF(LTRIM(RTRIM(u.codigo)), N'''') IS NOT NULL THEN LTRIM(RTRIM(u.codigo))
        WHEN NULLIF(LTRIM(RTRIM(u.name_user)), N'''') IS NOT NULL THEN LTRIM(RTRIM(u.name_user))
        ELSE ISNULL(NULLIF(LTRIM(RTRIM(u.email)), N''''), N''—'')
    END AS etiqueta
FROM ' + QUOTENAME(@DictionaryDb) + N'.dbo.USERS u
WHERE ISNULL(u.activo, 1) = 1
  AND ISNULL(u.inhabilitado, 0) = 0';

    IF OBJECT_ID(N'dbo.PQ_SUELD_LEGAJOS', N'U') IS NOT NULL
        SET @sql += N'
  AND NOT EXISTS (
        SELECT 1 FROM dbo.PQ_SUELD_LEGAJOS l
        WHERE l.ID_USUARIO = u.id
          AND (@CurrentLegajoId IS NULL OR l.ID <> @CurrentLegajoId)
  )';

    SET @sql += N'
UNION
SELECT
    CAST(u.id AS INT) AS id,
    NULLIF(LTRIM(RTRIM(u.codigo)), N'''') AS codigo,
    NULLIF(LTRIM(RTRIM(u.name_user)), N'''') AS name_user,
    NULLIF(LTRIM(RTRIM(u.name_user)), N'''') AS descripcion,
    CASE
        WHEN NULLIF(LTRIM(RTRIM(u.codigo)), N'''') IS NOT NULL AND NULLIF(LTRIM(RTRIM(u.name_user)), N'''') IS NOT NULL
            THEN LTRIM(RTRIM(u.codigo)) + N'' — '' + LTRIM(RTRIM(u.name_user))
        WHEN NULLIF(LTRIM(RTRIM(u.codigo)), N'''') IS NOT NULL THEN LTRIM(RTRIM(u.codigo))
        WHEN NULLIF(LTRIM(RTRIM(u.name_user)), N'''') IS NOT NULL THEN LTRIM(RTRIM(u.name_user))
        ELSE ISNULL(NULLIF(LTRIM(RTRIM(u.email)), N''''), N''—'')
    END AS etiqueta
FROM ' + QUOTENAME(@DictionaryDb) + N'.dbo.USERS u
WHERE @CurrentLegajoId IS NOT NULL
  AND OBJECT_ID(N''dbo.PQ_SUELD_LEGAJOS'', N''U'') IS NOT NULL
  AND EXISTS (
        SELECT 1 FROM dbo.PQ_SUELD_LEGAJOS l
        WHERE l.ID = @CurrentLegajoId AND l.ID_USUARIO = u.id
  )
ORDER BY codigo, etiqueta;';

    EXEC sys.sp_executesql @sql, N'@CurrentLegajoId INT', @CurrentLegajoId = @CurrentLegajoId;
END
GO
