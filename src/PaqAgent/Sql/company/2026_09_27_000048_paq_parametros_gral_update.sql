CREATE OR ALTER PROCEDURE dbo.PAQ_ParametrosGral_Update
    @Programa NVARCHAR(50),
    @Clave NVARCHAR(50),
    @Valor NVARCHAR(MAX),
    @IdempotencyKey NVARCHAR(64),
    @CompanyId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- La tabla de empresa no siempre trae tipo_valor (en Paqsystems no existe).
    -- Los nombres se resuelven al ejecutar para que el CREATE no falle.
    IF OBJECT_ID(N'dbo.PQ_PARAMETROS_GRAL', N'U') IS NULL
       OR @Programa IS NULL
       OR @Clave IS NULL
    BEGIN
        SELECT
            CAST('NOT_FOUND' AS NVARCHAR(64)) AS resultCode,
            CAST(N'Parámetro no encontrado.' AS NVARCHAR(4000)) AS errorMessage;
        RETURN;
    END

    DECLARE @colPrograma SYSNAME,
            @colClave SYSNAME,
            @colTipo SYSNAME,
            @colString SYSNAME,
            @colInt SYSNAME,
            @colDecimal SYSNAME,
            @colDate SYSNAME,
            @colBool SYSNAME,
            @colText SYSNAME;

    SELECT
        @colPrograma = MAX(CASE WHEN LOWER(name) = N'programa' THEN name END),
        @colClave = MAX(CASE WHEN LOWER(name) = N'clave' THEN name END),
        @colTipo = MAX(CASE WHEN LOWER(name) IN (N'tipo_valor', N'tipovalor') THEN name END),
        @colString = MAX(CASE WHEN LOWER(name) = N'valor_string' THEN name END),
        @colInt = MAX(CASE WHEN LOWER(name) = N'valor_int' THEN name END),
        @colDecimal = MAX(CASE WHEN LOWER(name) IN (N'valor_decimal', N'valor_decimale') THEN name END),
        @colDate = MAX(CASE WHEN LOWER(name) IN (N'valor_datetime', N'valor_date_time', N'valor_fecha') THEN name END),
        @colBool = MAX(CASE WHEN LOWER(name) IN (N'valor_bool', N'valor_logico') THEN name END),
        @colText = MAX(CASE WHEN LOWER(name) IN (N'valor_text', N'valor_texto') THEN name END)
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.PQ_PARAMETROS_GRAL');

    IF @colPrograma IS NULL OR @colClave IS NULL
    BEGIN
        SELECT
            CAST('NOT_FOUND' AS NVARCHAR(64)) AS resultCode,
            CAST(N'Parámetro no encontrado.' AS NVARCHAR(4000)) AS errorMessage;
        RETURN;
    END

    DECLARE @where NVARCHAR(MAX) =
        QUOTENAME(@colPrograma) + N' = @Programa AND ' + QUOTENAME(@colClave) + N' = @Clave';
    DECLARE @sql NVARCHAR(MAX);
    DECLARE @exists INT;

    SET @sql = N'SELECT @existsOut = COUNT(*) FROM dbo.PQ_PARAMETROS_GRAL WITH (NOLOCK) WHERE ' + @where;
    EXEC sys.sp_executesql
        @sql,
        N'@Programa NVARCHAR(50), @Clave NVARCHAR(50), @existsOut INT OUTPUT',
        @Programa = @Programa,
        @Clave = @Clave,
        @existsOut = @exists OUTPUT;

    IF ISNULL(@exists, 0) = 0
    BEGIN
        SELECT
            CAST('NOT_FOUND' AS NVARCHAR(64)) AS resultCode,
            CAST(N'Parámetro no encontrado.' AS NVARCHAR(4000)) AS errorMessage;
        RETURN;
    END

    DECLARE @Tipo CHAR(1);

    IF @colTipo IS NOT NULL
    BEGIN
        SET @sql = N'SELECT @TipoOut = CONVERT(CHAR(1), ' + QUOTENAME(@colTipo) + N') FROM dbo.PQ_PARAMETROS_GRAL WITH (NOLOCK) WHERE ' + @where;
        EXEC sys.sp_executesql
            @sql,
            N'@Programa NVARCHAR(50), @Clave NVARCHAR(50), @TipoOut CHAR(1) OUTPUT',
            @Programa = @Programa,
            @Clave = @Clave,
            @TipoOut = @Tipo OUTPUT;
    END

    IF @Tipo IS NULL OR @Tipo NOT IN ('B', 'I', 'N', 'D', 'T', 'S')
    BEGIN
        SET @sql = N'SELECT @TipoOut = CASE';
        IF @colText IS NOT NULL
            SET @sql += N' WHEN DATALENGTH(' + QUOTENAME(@colText) + N') > 0 THEN ''T''';
        IF @colDate IS NOT NULL
            SET @sql += N' WHEN ' + QUOTENAME(@colDate) + N' IS NOT NULL THEN ''D''';
        IF @colDecimal IS NOT NULL
            SET @sql += N' WHEN ' + QUOTENAME(@colDecimal) + N' IS NOT NULL THEN ''N''';
        IF @colInt IS NOT NULL
            SET @sql += N' WHEN ' + QUOTENAME(@colInt) + N' IS NOT NULL THEN ''I''';
        IF @colString IS NOT NULL
            SET @sql += N' WHEN ' + QUOTENAME(@colString) + N' IS NOT NULL THEN ''S''';
        IF @colBool IS NOT NULL
            SET @sql += N' WHEN ' + QUOTENAME(@colBool) + N' IS NOT NULL THEN ''B''';
        SET @sql += N' ELSE ''S'' END FROM dbo.PQ_PARAMETROS_GRAL WITH (NOLOCK) WHERE ' + @where;
        EXEC sys.sp_executesql
            @sql,
            N'@Programa NVARCHAR(50), @Clave NVARCHAR(50), @TipoOut CHAR(1) OUTPUT',
            @Programa = @Programa,
            @Clave = @Clave,
            @TipoOut = @Tipo OUTPUT;
    END

    IF @Tipo IS NULL
        SET @Tipo = 'S';

    DECLARE @target SYSNAME = CASE @Tipo
        WHEN 'B' THEN @colBool
        WHEN 'I' THEN @colInt
        WHEN 'N' THEN @colDecimal
        WHEN 'D' THEN @colDate
        WHEN 'T' THEN @colText
        ELSE @colString
    END;

    IF @target IS NULL
    BEGIN
        SELECT
            CAST('SCHEMA' AS NVARCHAR(64)) AS resultCode,
            CAST(N'La tabla PQ_PARAMETROS_GRAL no tiene columna para el tipo del parámetro.' AS NVARCHAR(4000)) AS errorMessage;
        RETURN;
    END

    DECLARE @assignment NVARCHAR(MAX) = CASE @Tipo
        WHEN 'B' THEN N'CASE LOWER(@Valor) WHEN N''true'' THEN 1 WHEN N''1'' THEN 1 WHEN N''false'' THEN 0 WHEN N''0'' THEN 0 ELSE NULL END'
        WHEN 'I' THEN N'TRY_CONVERT(INT, @Valor)'
        WHEN 'N' THEN N'TRY_CONVERT(DECIMAL(24, 6), @Valor)'
        WHEN 'D' THEN N'TRY_CONVERT(DATETIME, @Valor)'
        ELSE N'@Valor'
    END;

    SET @sql = N'UPDATE dbo.PQ_PARAMETROS_GRAL SET ' + QUOTENAME(@target) + N' = ' + @assignment + N' WHERE ' + @where;
    EXEC sys.sp_executesql
        @sql,
        N'@Programa NVARCHAR(50), @Clave NVARCHAR(50), @Valor NVARCHAR(MAX)',
        @Programa = @Programa,
        @Clave = @Clave,
        @Valor = @Valor;

    DECLARE @valorExpr NVARCHAR(MAX) = CASE @Tipo
        WHEN 'B' THEN N'CONVERT(NVARCHAR(10), ' + QUOTENAME(@target) + N')'
        WHEN 'I' THEN N'CONVERT(NVARCHAR(64), ' + QUOTENAME(@target) + N')'
        WHEN 'N' THEN N'CONVERT(NVARCHAR(64), ' + QUOTENAME(@target) + N')'
        WHEN 'D' THEN N'CONVERT(NVARCHAR(33), ' + QUOTENAME(@target) + N', 126)'
        ELSE N'CONVERT(NVARCHAR(MAX), ' + QUOTENAME(@target) + N')'
    END;

    SET @sql = N'
        SELECT
            CAST(''OK'' AS NVARCHAR(64)) AS resultCode,
            CONVERT(NVARCHAR(50), ' + QUOTENAME(@colPrograma) + N') AS programa,
            CONVERT(NVARCHAR(50), ' + QUOTENAME(@colClave) + N') AS clave,
            @Tipo AS tipoValor,
            ' + @valorExpr + N' AS valor
        FROM dbo.PQ_PARAMETROS_GRAL WITH (NOLOCK)
        WHERE ' + @where;

    EXEC sys.sp_executesql
        @sql,
        N'@Programa NVARCHAR(50), @Clave NVARCHAR(50), @Tipo CHAR(1)',
        @Programa = @Programa,
        @Clave = @Clave,
        @Tipo = @Tipo;
END;
