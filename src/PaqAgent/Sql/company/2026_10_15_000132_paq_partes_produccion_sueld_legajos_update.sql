CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_SueldLegajos_Update
    @Id INT,
    @Apellido NVARCHAR(100) = NULL,
    @Nombre NVARCHAR(100) = NULL,
    @Cuil NVARCHAR(15) = NULL,
    @IdSueldTarea INT = NULL,
    @IdUsuario INT = NULL,
    @ClearUsuario BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_SUELD_LEGAJOS', N'U') IS NULL
    BEGIN
        SELECT CAST(N'tablaNoExiste' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF @Id IS NULL OR @Id <= 0
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.PQ_SUELD_LEGAJOS WHERE ID = @Id)
    BEGIN
        SELECT CAST(N'NOT_FOUND' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    DECLARE @a NVARCHAR(100);
    DECLARE @n NVARCHAR(100);
    SELECT @a = APELLIDO, @n = NOMBRE FROM dbo.PQ_SUELD_LEGAJOS WHERE ID = @Id;
    IF @Apellido IS NOT NULL SET @a = NULLIF(LTRIM(RTRIM(@Apellido)), N'');
    IF @Nombre IS NOT NULL SET @n = NULLIF(LTRIM(RTRIM(@Nombre)), N'');
    IF @a IS NULL AND @n IS NULL
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF @IdSueldTarea IS NOT NULL AND @IdSueldTarea > 0
       AND OBJECT_ID(N'dbo.PQ_SUELD_TAREAS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.PQ_SUELD_TAREAS WHERE ID = @IdSueldTarea)
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF @ClearUsuario = 0 AND @IdUsuario IS NOT NULL AND @IdUsuario > 0
       AND EXISTS (SELECT 1 FROM dbo.PQ_SUELD_LEGAJOS WHERE ID_USUARIO = @IdUsuario AND ID <> @Id)
    BEGIN
        SELECT CAST(N'DUPLICATE_USER' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    UPDATE dbo.PQ_SUELD_LEGAJOS
    SET
        APELLIDO = CASE WHEN @Apellido IS NOT NULL THEN NULLIF(LTRIM(RTRIM(@Apellido)), N'') ELSE APELLIDO END,
        NOMBRE = CASE WHEN @Nombre IS NOT NULL THEN NULLIF(LTRIM(RTRIM(@Nombre)), N'') ELSE NOMBRE END,
        CUIL = CASE WHEN @Cuil IS NOT NULL THEN NULLIF(LTRIM(RTRIM(@Cuil)), N'') ELSE CUIL END,
        ID_SUELD_TAREA = CASE WHEN @IdSueldTarea IS NOT NULL AND @IdSueldTarea > 0 THEN @IdSueldTarea ELSE ID_SUELD_TAREA END,
        ID_USUARIO = CASE
            WHEN @ClearUsuario = 1 THEN NULL
            WHEN @IdUsuario IS NOT NULL AND @IdUsuario > 0 THEN @IdUsuario
            ELSE ID_USUARIO
        END
    WHERE ID = @Id;

    SELECT
        CAST(N'OK' AS NVARCHAR(50)) AS resultCode,
        CAST(l.ID AS INT) AS id,
        CAST(l.NRO_LEGAJO AS INT) AS nro_legajo,
        LTRIM(RTRIM(CAST(l.APELLIDO AS NVARCHAR(100)))) AS apellido,
        LTRIM(RTRIM(CAST(l.NOMBRE AS NVARCHAR(100)))) AS nombre,
        LTRIM(RTRIM(CAST(l.CUIL AS NVARCHAR(15)))) AS cuil,
        CAST(l.ID_SUELD_TAREA AS INT) AS id_sueld_tarea,
        LTRIM(RTRIM(CAST(t.CODIGO AS NVARCHAR(30)))) AS tarea_codigo,
        LTRIM(RTRIM(CAST(t.DESCRIPCION AS NVARCHAR(200)))) AS tarea_descripcion,
        CAST(l.ID_USUARIO AS INT) AS id_usuario
    FROM dbo.PQ_SUELD_LEGAJOS l
    LEFT JOIN dbo.PQ_SUELD_TAREAS t ON t.ID = l.ID_SUELD_TAREA
    WHERE l.ID = @Id;
END
GO
