CREATE OR ALTER PROCEDURE dbo.PAQ_PartesProduccion_InformesAuditoria_List
    @FilterFechaDesde DATE = NULL,
    @FilterFechaHasta DATE = NULL,
    @FilterIdTurno INT = NULL,
    @FilterIdOperario INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @circuito BIT = 0;
    IF OBJECT_ID(N'dbo.PQ_PARAMETROS_GRAL', N'U') IS NOT NULL
    BEGIN
        SELECT TOP 1
            @circuito = CASE
                WHEN Valor_Bool IS NOT NULL THEN CAST(Valor_Bool AS BIT)
                WHEN Valor_Int IS NOT NULL THEN CASE WHEN Valor_Int <> 0 THEN 1 ELSE 0 END
                WHEN LOWER(LTRIM(RTRIM(ISNULL(Valor_String, Valor_Text)))) IN (N'1', N'true', N'si', N'sí', N'yes') THEN 1
                ELSE 0
            END
        FROM dbo.PQ_PARAMETROS_GRAL
        WHERE LOWER([Programa]) = LOWER(N'PartesProduccion')
          AND Clave = N'circuito_autorizacion_activo';
    END;

    DECLARE @estado INT = CASE WHEN @circuito = 1 THEN 2 ELSE 0 END;

    SELECT @estado AS estado_criterio, @circuito AS circuito_activo;

    IF OBJECT_ID(N'dbo.PQ_PRD_PARTES_OPERARIO', N'U') IS NULL
    BEGIN
        SELECT
            CAST(NULL AS INT) AS id,
            CAST(NULL AS DATE) AS fecha_parte,
            CAST(NULL AS INT) AS id_turno,
            CAST(NULL AS NVARCHAR(50)) AS turno_codigo,
            CAST(NULL AS INT) AS id_operario,
            CAST(NULL AS NVARCHAR(200)) AS operario_nombre,
            CAST(NULL AS INT) AS estado,
            CAST(NULL AS DATETIME) AS fecha_cierre,
            CAST(NULL AS NVARCHAR(500)) AS observaciones
        WHERE 1 = 0;
        RETURN;
    END;

    SELECT
        CAST(p.ID_PARTE_OPERARIO AS INT) AS id,
        CAST(p.FECHA_PARTE AS DATE) AS fecha_parte,
        CAST(p.ID_TURNO AS INT) AS id_turno,
        LTRIM(RTRIM(CAST(t.CODIGO_TURNO AS NVARCHAR(50)))) AS turno_codigo,
        CAST(p.ID_OPERARIO AS INT) AS id_operario,
        ISNULL(NULLIF(LTRIM(RTRIM(ISNULL(l.APELLIDO, N'') + N' ' + ISNULL(l.NOMBRE, N''))), N''), N'Op.' + CAST(p.ID_OPERARIO AS NVARCHAR(20))) AS operario_nombre,
        CAST(p.ESTADO AS INT) AS estado,
        p.FECHA_CIERRE AS fecha_cierre,
        CAST(p.OBSERVACIONES AS NVARCHAR(500)) AS observaciones
    FROM dbo.PQ_PRD_PARTES_OPERARIO p
    LEFT JOIN dbo.PQ_PRD_TURNOS t ON t.ID_TURNO = p.ID_TURNO
    LEFT JOIN dbo.PQ_SUELD_LEGAJOS l ON l.ID = p.ID_OPERARIO
    WHERE p.ESTADO = @estado
      AND (@FilterFechaDesde IS NULL OR p.FECHA_PARTE >= @FilterFechaDesde)
      AND (@FilterFechaHasta IS NULL OR p.FECHA_PARTE <= @FilterFechaHasta)
      AND (@FilterIdTurno IS NULL OR p.ID_TURNO = @FilterIdTurno)
      AND (@FilterIdOperario IS NULL OR p.ID_OPERARIO = @FilterIdOperario)
    ORDER BY p.FECHA_PARTE DESC, p.ID_PARTE_OPERARIO;
END
GO
