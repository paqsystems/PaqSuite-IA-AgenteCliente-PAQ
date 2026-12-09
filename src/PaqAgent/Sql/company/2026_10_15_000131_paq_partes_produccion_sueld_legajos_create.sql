CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_SueldLegajos_Create
    @NroLegajo INT,
    @Apellido NVARCHAR(100) = NULL,
    @Nombre NVARCHAR(100) = NULL,
    @Cuil NVARCHAR(15) = NULL,
    @IdSueldTarea INT,
    @IdUsuario INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID(N'dbo.PQ_SUELD_LEGAJOS', N'U') IS NULL
    BEGIN
        SELECT CAST(N'tablaNoExiste' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    DECLARE @a NVARCHAR(100) = NULLIF(LTRIM(RTRIM(@Apellido)), N'');
    DECLARE @n NVARCHAR(100) = NULLIF(LTRIM(RTRIM(@Nombre)), N'');
    DECLARE @c NVARCHAR(15) = NULLIF(LTRIM(RTRIM(@Cuil)), N'');

    IF @NroLegajo IS NULL OR @IdSueldTarea IS NULL OR @IdSueldTarea <= 0 OR (@a IS NULL AND @n IS NULL)
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF OBJECT_ID(N'dbo.PQ_SUELD_TAREAS', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.PQ_SUELD_TAREAS WHERE ID = @IdSueldTarea)
    BEGIN
        SELECT CAST(N'INVALID_PARAMETERS' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM dbo.PQ_SUELD_LEGAJOS WHERE NRO_LEGAJO = @NroLegajo)
    BEGIN
        SELECT CAST(N'DUPLICATE_CODE' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    IF @IdUsuario IS NOT NULL AND @IdUsuario > 0
       AND EXISTS (SELECT 1 FROM dbo.PQ_SUELD_LEGAJOS WHERE ID_USUARIO = @IdUsuario)
    BEGIN
        SELECT CAST(N'DUPLICATE_USER' AS NVARCHAR(50)) AS resultCode;
        RETURN;
    END;

    INSERT INTO dbo.PQ_SUELD_LEGAJOS (NRO_LEGAJO, APELLIDO, NOMBRE, CUIL, ID_SUELD_TAREA, ID_USUARIO)
    VALUES (@NroLegajo, @a, @n, @c, @IdSueldTarea, CASE WHEN @IdUsuario IS NULL OR @IdUsuario <= 0 THEN NULL ELSE @IdUsuario END);

    DECLARE @newId INT = CAST(SCOPE_IDENTITY() AS INT);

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
    WHERE l.ID = @newId;
END
GO
