CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_EstandaresArticuloOperacion_Especificacion
    @IdArticulo INT
AS
BEGIN
    SET NOCOUNT ON;

    IF @IdArticulo IS NULL OR @IdArticulo <= 0
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    DECLARE @codigo NVARCHAR(50) = N'';
    DECLARE @descripcion NVARCHAR(200) = N'';
    IF OBJECT_ID(N'dbo.STA11', N'U') IS NOT NULL
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.STA11 WHERE ID_STA11 = @IdArticulo)
        BEGIN
            SELECT CAST(N'NOT_FOUND' AS NVARCHAR(50)) AS resultCode;
            RETURN;
        END;
        SELECT TOP 1 @codigo = LTRIM(RTRIM(CAST(COD_STA11 AS NVARCHAR(50))))
        FROM dbo.STA11
        WHERE ID_STA11 = @IdArticulo;
    END;

    DECLARE @incremento INT = 10;
    IF OBJECT_ID(N'dbo.PQ_PARAMETROS_GRAL', N'U') IS NOT NULL
    BEGIN
        SELECT TOP 1 @incremento = ISNULL(NULLIF(Valor_Int, 0), 10)
        FROM dbo.PQ_PARAMETROS_GRAL
        WHERE LOWER([Programa]) = LOWER(N'PartesProduccion')
          AND Clave = N'ot_incremento_orden_operacion';
    END;

    SELECT
        CAST(N'OK' AS NVARCHAR(50)) AS resultCode,
        @IdArticulo AS id_articulo,
        ISNULL(@codigo, N'') AS articulo_codigo,
        ISNULL(@descripcion, N'') AS articulo_descripcion,
        @incremento AS incremento_orden;

    IF OBJECT_ID(N'dbo.PQ_PRD_OPERACIONES', N'U') IS NULL
    BEGIN
        SELECT CAST(NULL AS INT) AS id_operacion WHERE 1 = 0;
        RETURN;
    END;

    DECLARE @hasStd BIT = CASE WHEN OBJECT_ID(N'dbo.PQ_PRD_ARTICULO_OPERACION_STD', N'U') IS NULL THEN 0 ELSE 1 END;
    DECLARE @hasOrden BIT = CASE WHEN @hasStd = 1 AND COL_LENGTH(N'dbo.PQ_PRD_ARTICULO_OPERACION_STD', N'NRO_ORDEN') IS NOT NULL THEN 1 ELSE 0 END;

    IF @hasStd = 0
    BEGIN
        SELECT
            CAST(op.ID_OPERACION AS INT) AS id_operacion,
            LTRIM(RTRIM(CAST(op.CODIGO_OPERACION AS NVARCHAR(50)))) AS operacion_codigo,
            LTRIM(RTRIM(CAST(op.NOMBRE AS NVARCHAR(100)))) AS operacion_nombre,
            CAST(0 AS BIT) AS incluida,
            CAST(NULL AS INT) AS id_estandar,
            CAST(NULL AS INT) AS nro_orden,
            CAST(NULL AS DECIMAL(18,4)) AS unidades_hora_std,
            CAST(NULL AS INT) AS minutos_preparacion_std,
            CAST(NULL AS VARCHAR(10)) AS vigente_desde,
            CAST(NULL AS VARCHAR(10)) AS vigente_hasta,
            CAST(0 AS BIT) AS activo,
            CAST(NULL AS NVARCHAR(200)) AS notas
        FROM dbo.PQ_PRD_OPERACIONES op
        WHERE op.ACTIVA = 1
        ORDER BY op.CODIGO_OPERACION;
        RETURN;
    END;

    SELECT
        CAST(op.ID_OPERACION AS INT) AS id_operacion,
        LTRIM(RTRIM(CAST(op.CODIGO_OPERACION AS NVARCHAR(50)))) AS operacion_codigo,
        LTRIM(RTRIM(CAST(op.NOMBRE AS NVARCHAR(100)))) AS operacion_nombre,
        CAST(CASE WHEN s.ID_ARTICULO_OPERACION_STD IS NOT NULL AND s.ACTIVO = 1 THEN 1 ELSE 0 END AS BIT) AS incluida,
        CAST(s.ID_ARTICULO_OPERACION_STD AS INT) AS id_estandar,
        CAST(CASE WHEN COL_LENGTH(N'dbo.PQ_PRD_ARTICULO_OPERACION_STD', N'NRO_ORDEN') IS NULL THEN NULL ELSE ISNULL(s.NRO_ORDEN, 0) END AS INT) AS nro_orden,
        CAST(s.UNIDADES_HORA_STD AS DECIMAL(18,4)) AS unidades_hora_std,
        CAST(s.MINUTOS_PREPARACION_STD AS INT) AS minutos_preparacion_std,
        CONVERT(VARCHAR(10), s.VIGENTE_DESDE, 23) AS vigente_desde,
        CONVERT(VARCHAR(10), s.VIGENTE_HASTA, 23) AS vigente_hasta,
        CAST(CASE WHEN s.ID_ARTICULO_OPERACION_STD IS NOT NULL AND s.ACTIVO = 1 THEN 1 ELSE 0 END AS BIT) AS activo,
        CAST(s.NOTAS AS NVARCHAR(200)) AS notas
    FROM dbo.PQ_PRD_OPERACIONES op
    OUTER APPLY (
        SELECT TOP 1 *
        FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD x
        WHERE x.ID_ARTICULO = @IdArticulo AND x.ID_OPERACION = op.ID_OPERACION
        ORDER BY x.ACTIVO DESC, x.ID_ARTICULO_OPERACION_STD DESC
    ) s
    WHERE op.ACTIVA = 1
    ORDER BY op.CODIGO_OPERACION;
END
GO
