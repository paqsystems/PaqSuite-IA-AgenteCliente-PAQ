CREATE OR ALTER PROCEDURE dbo.PAQ_Seguridad_GruposEmpresarios_Get
    @id INT
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;

    IF OBJECT_ID(N'dbo.pq_grupo_empresario', N'U') IS NULL
    BEGIN
        SELECT
            CAST(NULL AS INT) AS id,
            CAST(NULL AS NVARCHAR(100)) AS descripcion,
            CAST(1 AS BIT) AS activo,
            CAST(NULL AS INT) AS miembroId,
            CAST(NULL AS NVARCHAR(200)) AS miembroNombre
        WHERE 1 = 0;
        RETURN;
    END

    DECLARE @nombreEmpresa SYSNAME = N'NombreEmpresa';
    IF COL_LENGTH(N'dbo.pq_empresa', N'NombreEmpresa') IS NULL
        SET @nombreEmpresa = N'nombre_empresa';

    DECLARE @idEmpresa SYSNAME = N'IDEmpresa';
    IF COL_LENGTH(N'dbo.pq_empresa', N'IDEmpresa') IS NULL
        SET @idEmpresa = N'id';

    DECLARE @activoExpr NVARCHAR(200) = N'CAST(1 AS BIT)';
    IF COL_LENGTH(N'dbo.pq_grupo_empresario', N'activo') IS NOT NULL
        SET @activoExpr = N'CAST(ISNULL(g.activo, 1) AS BIT)';

    DECLARE @sql NVARCHAR(MAX) = N'
        SELECT
            g.id,
            g.descripcion,
            ' + @activoExpr + N' AS activo,
            ge.id_empresa AS miembroId,
            e.' + QUOTENAME(@nombreEmpresa) + N' AS miembroNombre
        FROM dbo.pq_grupo_empresario g
        LEFT JOIN dbo.pq_grupo_empresario_empresas ge ON ge.id_grupo = g.id
        LEFT JOIN dbo.pq_empresa e ON e.' + QUOTENAME(@idEmpresa) + N' = ge.id_empresa
        WHERE g.id = @p_id
        ORDER BY e.' + QUOTENAME(@nombreEmpresa) + N';';

    EXEC sys.sp_executesql @sql, N'@p_id INT', @p_id = @id;
END
GO
