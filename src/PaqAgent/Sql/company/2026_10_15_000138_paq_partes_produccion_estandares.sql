CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_EstandaresArticuloOperacion_List
    @FilterIdArticulo INT = NULL,
    @FilterIdOperacion INT = NULL,
    @FilterActivo BIT = NULL,
    @FilterVigente BIT = NULL,
    @FilterFechaReferencia DATE = NULL,
    @Aggregate NVARCHAR(20) = NULL,
    @Sort NVARCHAR(50) = NULL,
    @Dir NVARCHAR(4) = NULL,
    @Page INT = 1,
    @PageSize INT = 50
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_PRD_ARTICULO_OPERACION_STD', N'U') IS NULL
    BEGIN
        SELECT CAST(NULL AS INT) AS id WHERE 1 = 0;
        RETURN;
    END;

    DECLARE @fecha DATE = ISNULL(@FilterFechaReferencia, CAST(GETDATE() AS DATE));
    DECLARE @hasOrden BIT = CASE WHEN COL_LENGTH(N'dbo.PQ_PRD_ARTICULO_OPERACION_STD', N'NRO_ORDEN') IS NULL THEN 0 ELSE 1 END;
    DECLARE @hasSta BIT = CASE WHEN OBJECT_ID(N'dbo.STA11', N'U') IS NOT NULL THEN 1 ELSE 0 END;
    DECLARE @joinSta NVARCHAR(MAX) = CASE WHEN @hasSta = 1 THEN N' LEFT JOIN dbo.STA11 sta ON sta.ID_STA11 = s.ID_ARTICULO' ELSE N'' END;
    DECLARE @codArt NVARCHAR(MAX) = CASE WHEN @hasSta = 1 THEN N'LTRIM(RTRIM(CAST(sta.COD_STA11 AS NVARCHAR(50))))' ELSE N'CAST(N'''' AS NVARCHAR(50))' END;
    DECLARE @descArt NVARCHAR(MAX) = N'CAST(N'''' AS NVARCHAR(200))';
    IF @hasSta = 1 AND COL_LENGTH(N'dbo.STA11', N'DESCRIPCIO') IS NOT NULL
        SET @descArt = N'LTRIM(RTRIM(CAST(sta.DESCRIPCIO AS NVARCHAR(200))))';

    DECLARE @joinOp NVARCHAR(MAX) = N'';
    IF OBJECT_ID(N'dbo.PQ_PRD_OPERACIONES', N'U') IS NOT NULL
        SET @joinOp = N' LEFT JOIN dbo.PQ_PRD_OPERACIONES op ON op.ID_OPERACION = s.ID_OPERACION';

    DECLARE @vigFilter NVARCHAR(MAX) = N'';
    IF @FilterVigente = 1
        SET @vigFilter = N' AND (s.VIGENTE_DESDE IS NULL OR s.VIGENTE_DESDE <= @fecha) AND (s.VIGENTE_HASTA IS NULL OR s.VIGENTE_HASTA >= @fecha)';
    ELSE IF @FilterVigente = 0
        SET @vigFilter = N' AND ((s.VIGENTE_DESDE IS NOT NULL AND s.VIGENTE_DESDE > @fecha) OR (s.VIGENTE_HASTA IS NOT NULL AND s.VIGENTE_HASTA < @fecha))';

    IF UPPER(LTRIM(RTRIM(ISNULL(@Aggregate, N'')))) = N'ARTICULO'
    BEGIN
        DECLARE @sqlAgg NVARCHAR(MAX) = N'
        SELECT
            CAST(s.ID_ARTICULO AS INT) AS id_articulo,
            ' + @codArt + N' AS articulo_codigo,
            ' + @descArt + N' AS articulo_descripcion,
            CAST(SUM(CASE WHEN s.ACTIVO = 1 THEN 1 ELSE 0 END) AS INT) AS cantidad_operaciones,
            CAST(MAX(CASE WHEN s.ACTIVO = 1 THEN 1 ELSE 0 END) AS BIT) AS activo,
            CAST(MAX(CASE WHEN (s.VIGENTE_DESDE IS NULL OR s.VIGENTE_DESDE <= @fecha)
                AND (s.VIGENTE_HASTA IS NULL OR s.VIGENTE_HASTA >= @fecha) THEN 1 ELSE 0 END) AS BIT) AS vigente
        FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD s
        ' + @joinSta + N'
        WHERE s.ID_ARTICULO IS NOT NULL AND s.ID_ARTICULO > 0
          AND (@FilterIdArticulo IS NULL OR s.ID_ARTICULO = @FilterIdArticulo)
          AND (@FilterIdOperacion IS NULL OR s.ID_OPERACION = @FilterIdOperacion)
          AND (@FilterActivo IS NULL OR s.ACTIVO = @FilterActivo)
        ' + @vigFilter + N'
        GROUP BY s.ID_ARTICULO' + CASE WHEN @hasSta = 1 THEN N', sta.COD_STA11' + CASE WHEN COL_LENGTH(N'dbo.STA11', N'DESCRIPCIO') IS NOT NULL THEN N', sta.DESCRIPCIO' ELSE N'' END ELSE N'' END + N'
        ORDER BY articulo_codigo;';

        EXEC sys.sp_executesql
            @sqlAgg,
            N'@FilterIdArticulo INT, @FilterIdOperacion INT, @FilterActivo BIT, @fecha DATE',
            @FilterIdArticulo = @FilterIdArticulo,
            @FilterIdOperacion = @FilterIdOperacion,
            @FilterActivo = @FilterActivo,
            @fecha = @fecha;
        RETURN;
    END;

    DECLARE @ordenExpr NVARCHAR(MAX) = CASE WHEN @hasOrden = 1 THEN N'CAST(ISNULL(s.NRO_ORDEN, 0) AS INT)' ELSE N'CAST(NULL AS INT)' END;
    DECLARE @sql NVARCHAR(MAX) = N'
    SELECT
        CAST(s.ID_ARTICULO_OPERACION_STD AS INT) AS id,
        CAST(s.ID_ARTICULO AS INT) AS id_articulo,
        ' + @codArt + N' AS articulo_codigo,
        CAST(s.ID_OPERACION AS INT) AS id_operacion,
        LTRIM(RTRIM(CAST(op.CODIGO_OPERACION AS NVARCHAR(50)))) AS operacion_codigo,
        LTRIM(RTRIM(CAST(op.NOMBRE AS NVARCHAR(100)))) AS operacion_nombre,
        CAST(s.UNIDADES_HORA_STD AS DECIMAL(18,4)) AS unidades_hora_std,
        CAST(s.MINUTOS_PREPARACION_STD AS INT) AS minutos_preparacion_std,
        CAST(s.NOTAS AS NVARCHAR(200)) AS notas,
        CONVERT(VARCHAR(10), s.VIGENTE_DESDE, 23) AS vigente_desde,
        CONVERT(VARCHAR(10), s.VIGENTE_HASTA, 23) AS vigente_hasta,
        CAST(s.ACTIVO AS BIT) AS activo,
        ' + @ordenExpr + N' AS nro_orden
    FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD s
    ' + @joinSta + @joinOp + N'
    WHERE (@FilterIdArticulo IS NULL OR s.ID_ARTICULO = @FilterIdArticulo)
      AND (@FilterIdOperacion IS NULL OR s.ID_OPERACION = @FilterIdOperacion)
      AND (@FilterActivo IS NULL OR s.ACTIVO = @FilterActivo)
    ' + @vigFilter + N'
    ORDER BY ' + CASE WHEN @hasOrden = 1 THEN N'CASE WHEN s.NRO_ORDEN IS NULL OR s.NRO_ORDEN = 0 THEN 999999 ELSE s.NRO_ORDEN END, s.ID_OPERACION' ELSE N's.ID_ARTICULO_OPERACION_STD' END + N';';

    EXEC sys.sp_executesql
        @sql,
        N'@FilterIdArticulo INT, @FilterIdOperacion INT, @FilterActivo BIT, @fecha DATE',
        @FilterIdArticulo = @FilterIdArticulo,
        @FilterIdOperacion = @FilterIdOperacion,
        @FilterActivo = @FilterActivo,
        @fecha = @fecha;
END
GO
