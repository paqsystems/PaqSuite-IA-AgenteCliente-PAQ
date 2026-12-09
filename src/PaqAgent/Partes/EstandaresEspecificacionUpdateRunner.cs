using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using PaqAgent.Options;
using PaqContracts;

namespace PaqAgent.Partes;

public sealed class EstandaresEspecificacionUpdateRunner
{
    public async Task<PartesOutcome> RunAsync(
        AgentOptions agentOptions,
        IReadOnlyDictionary<string, object?> parameters,
        int timeoutSeconds,
        CancellationToken cancellationToken)
    {
        var database = AsignacionesRunnerHelpers.ExtractString(parameters, "_database");
        var idArticulo = AsignacionesRunnerHelpers.ExtractInt(parameters, "id_articulo");
        if (string.IsNullOrWhiteSpace(database) || idArticulo is null or <= 0)
        {
            return Fail("INVALID_PARAMETERS", "id_articulo y _database son obligatorios.");
        }

        if (!TryReadItems(parameters, out var items, out var itemsError))
        {
            return Fail("INVALID_PARAMETERS", itemsError);
        }

        var aplicarAuto = ToBool(parameters, "aplicar_orden_automatico");
        if (!agentOptions.HasSqlConfig)
        {
            return new PartesOutcome
            {
                Status = JobStatuses.Degraded,
                ErrorCode = "SQL_NOT_CONFIGURED",
                ErrorMessage = "sql.server/database no configurados en appsettings.local.json"
            };
        }

        try
        {
            var connectionString = SqlConnectionStringFactory.Build(
                agentOptions.Sql,
                connectTimeoutSeconds: 15,
                databaseOverride: database);
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            if (!await AsignacionesRunnerHelpers.TableExistsAsync(
                    connection, null, timeoutSeconds, "PQ_PRD_ARTICULO_OPERACION_STD", cancellationToken)
                .ConfigureAwait(false))
            {
                return Fail("SQL_ERROR", "Tabla PQ_PRD_ARTICULO_OPERACION_STD no disponible.");
            }

            var hasOrden = await AsignacionesRunnerHelpers.ColumnExistsAsync(
                    connection, null, timeoutSeconds, "PQ_PRD_ARTICULO_OPERACION_STD", "NRO_ORDEN", cancellationToken)
                .ConfigureAwait(false);
            var incremento = await ReadIncrementoAsync(connection, timeoutSeconds, cancellationToken)
                .ConfigureAwait(false);

            var incluidas = items.Where(i => i.incluida).ToList();
            var ordenesMap = new Dictionary<int, int>();
            if (aplicarAuto && incluidas.Count > 0)
            {
                var nro = incremento;
                foreach (var item in incluidas.OrderBy(i => i.idOperacion))
                {
                    ordenesMap[item.idOperacion] = nro;
                    nro += incremento;
                }
            }

            var nros = new List<int>();
            foreach (var item in items)
            {
                if (!item.incluida)
                {
                    continue;
                }

                var nro = aplicarAuto
                    ? ordenesMap.GetValueOrDefault(item.idOperacion)
                    : item.nroOrden;
                if (nro < 1)
                {
                    return Fail("INVALID_PARAMETERS", "El orden de ejecucion debe ser mayor a 0 para operaciones incluidas.");
                }

                if (item.unidadesHoraStd is null or <= 0)
                {
                    return Fail("INVALID_PARAMETERS", "Las unidades por hora deben ser mayor a 0.");
                }

                item.nroOrdenResuelto = nro;
                nros.Add(nro);
            }

            if (nros.Count != nros.Distinct().Count())
            {
                return Fail("INVALID_PARAMETERS", "El orden de ejecucion no puede repetirse.");
            }

            await using var tx = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken)
                .ConfigureAwait(false);
            var guardados = 0;
            var desactivados = 0;
            try
            {
                foreach (var item in items)
                {
                    var existingId = await LoadStdIdAsync(
                            connection, tx, timeoutSeconds, idArticulo.Value, item.idOperacion, cancellationToken)
                        .ConfigureAwait(false);

                    if (!item.incluida)
                    {
                        if (existingId is > 0)
                        {
                            await using var deactivate = new SqlCommand(
                                "UPDATE dbo.PQ_PRD_ARTICULO_OPERACION_STD SET ACTIVO = 0 WHERE ID_ARTICULO_OPERACION_STD = @id AND ACTIVO = 1;",
                                connection,
                                tx)
                            { CommandTimeout = timeoutSeconds };
                            deactivate.Parameters.Add("@id", SqlDbType.Int).Value = existingId.Value;
                            desactivados += await deactivate.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                        }

                        continue;
                    }

                    if (await HasOverlapAsync(
                            connection, tx, timeoutSeconds, item.idOperacion, idArticulo.Value, item.vigenteDesde,
                            item.vigenteHasta, existingId, cancellationToken)
                        .ConfigureAwait(false))
                    {
                        await tx.RollbackAsync(cancellationToken).ConfigureAwait(false);
                        return Fail(
                            "OVERLAP",
                            "Ya existe un estandar activo para el mismo articulo y operacion con vigencia solapada.");
                    }

                    if (existingId is > 0)
                    {
                        await using var update = new SqlCommand(
                            hasOrden
                                ? """
                                  UPDATE dbo.PQ_PRD_ARTICULO_OPERACION_STD
                                  SET UNIDADES_HORA_STD = @uh, MINUTOS_PREPARACION_STD = @mp, NOTAS = @notas,
                                      VIGENTE_DESDE = @vd, VIGENTE_HASTA = @vh, ACTIVO = @activo, NRO_ORDEN = @nro
                                  WHERE ID_ARTICULO_OPERACION_STD = @id;
                                  """
                                : """
                                  UPDATE dbo.PQ_PRD_ARTICULO_OPERACION_STD
                                  SET UNIDADES_HORA_STD = @uh, MINUTOS_PREPARACION_STD = @mp, NOTAS = @notas,
                                      VIGENTE_DESDE = @vd, VIGENTE_HASTA = @vh, ACTIVO = @activo
                                  WHERE ID_ARTICULO_OPERACION_STD = @id;
                                  """,
                            connection,
                            tx)
                        { CommandTimeout = timeoutSeconds };
                        BindStd(update, item, existingId.Value, idArticulo.Value, hasOrden);
                        await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                    }
                    else
                    {
                        await using var insert = new SqlCommand(
                            hasOrden
                                ? """
                                  INSERT INTO dbo.PQ_PRD_ARTICULO_OPERACION_STD
                                    (ID_ARTICULO, ID_OPERACION, UNIDADES_HORA_STD, MINUTOS_PREPARACION_STD, NOTAS,
                                     VIGENTE_DESDE, VIGENTE_HASTA, ACTIVO, NRO_ORDEN)
                                  VALUES (@art, @op, @uh, @mp, @notas, @vd, @vh, @activo, @nro);
                                  """
                                : """
                                  INSERT INTO dbo.PQ_PRD_ARTICULO_OPERACION_STD
                                    (ID_ARTICULO, ID_OPERACION, UNIDADES_HORA_STD, MINUTOS_PREPARACION_STD, NOTAS,
                                     VIGENTE_DESDE, VIGENTE_HASTA, ACTIVO)
                                  VALUES (@art, @op, @uh, @mp, @notas, @vd, @vh, @activo);
                                  """,
                            connection,
                            tx)
                        { CommandTimeout = timeoutSeconds };
                        BindStd(insert, item, 0, idArticulo.Value, hasOrden);
                        await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                    }

                    guardados++;
                }

                await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                await tx.RollbackAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }

            return new PartesOutcome
            {
                Status = JobStatuses.Success,
                Data = new Dictionary<string, object?>
                {
                    ["guardados"] = guardados,
                    ["desactivados"] = desactivados
                }
            };
        }
        catch (Exception ex)
        {
            return Fail("SQL_ERROR", ex.GetType().Name + ": " + ex.Message);
        }
    }

    private sealed class ItemRow
    {
        public int idOperacion { get; init; }
        public bool incluida { get; init; }
        public int nroOrden { get; init; }
        public int nroOrdenResuelto { get; set; }
        public decimal? unidadesHoraStd { get; init; }
        public int? minutosPreparacionStd { get; init; }
        public string? notas { get; init; }
        public DateTime? vigenteDesde { get; init; }
        public DateTime? vigenteHasta { get; init; }
        public bool activo { get; init; } = true;
    }

    private static bool TryReadItems(
        IReadOnlyDictionary<string, object?> parameters,
        out List<ItemRow> items,
        out string error)
    {
        items = new List<ItemRow>();
        error = "items es obligatorio.";
        object? raw = null;
        if (parameters.TryGetValue("items", out var itemsRaw) && itemsRaw is not null)
        {
            raw = itemsRaw;
        }
        else if (parameters.TryGetValue("operaciones", out var opsRaw) && opsRaw is not null)
        {
            raw = opsRaw;
        }

        if (raw is null)
        {
            return false;
        }

        JsonElement arrayEl;
        if (raw is JsonElement je)
        {
            arrayEl = je;
        }
        else if (raw is string s)
        {
            arrayEl = JsonDocument.Parse(s).RootElement;
        }
        else
        {
            arrayEl = JsonSerializer.SerializeToElement(raw);
        }

        if (arrayEl.ValueKind != JsonValueKind.Array || arrayEl.GetArrayLength() < 1)
        {
            error = "items debe ser un array con al menos un elemento.";
            return false;
        }

        foreach (var el in arrayEl.EnumerateArray())
        {
            if (el.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var idOp = ReadInt(el, "id_operacion");
            if (idOp is null or <= 0)
            {
                error = "items.*.id_operacion es obligatorio.";
                return false;
            }

            items.Add(new ItemRow
            {
                idOperacion = idOp.Value,
                incluida = ReadBool(el, "incluida") ?? false,
                nroOrden = ReadInt(el, "nro_orden") ?? 0,
                unidadesHoraStd = ReadDecimal(el, "unidades_hora_std"),
                minutosPreparacionStd = ReadInt(el, "minutos_preparacion_std"),
                notas = ReadString(el, "notas"),
                vigenteDesde = ReadDate(el, "vigente_desde"),
                vigenteHasta = ReadDate(el, "vigente_hasta"),
                activo = ReadBool(el, "activo") ?? true
            });
        }

        if (items.Count == 0)
        {
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static void BindStd(SqlCommand cmd, ItemRow item, int existingId, int idArticulo, bool hasOrden)
    {
        if (existingId > 0)
        {
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = existingId;
        }
        else
        {
            cmd.Parameters.Add("@art", SqlDbType.Int).Value = idArticulo;
            cmd.Parameters.Add("@op", SqlDbType.Int).Value = item.idOperacion;
        }

        cmd.Parameters.Add("@uh", SqlDbType.Decimal).Value = item.unidadesHoraStd ?? 0m;
        cmd.Parameters.Add("@mp", SqlDbType.Int).Value = (object?)item.minutosPreparacionStd ?? DBNull.Value;
        cmd.Parameters.Add("@notas", SqlDbType.NVarChar, 200).Value = (object?)item.notas ?? DBNull.Value;
        cmd.Parameters.Add("@vd", SqlDbType.Date).Value = (object?)item.vigenteDesde ?? DBNull.Value;
        cmd.Parameters.Add("@vh", SqlDbType.Date).Value = (object?)item.vigenteHasta ?? DBNull.Value;
        cmd.Parameters.Add("@activo", SqlDbType.Bit).Value = item.activo;
        if (hasOrden)
        {
            cmd.Parameters.Add("@nro", SqlDbType.Int).Value = item.nroOrdenResuelto;
        }
    }

    private static async Task<int?> LoadStdIdAsync(
        SqlConnection connection,
        SqlTransaction tx,
        int timeoutSeconds,
        int idArticulo,
        int idOperacion,
        CancellationToken cancellationToken)
    {
        await using var cmd = new SqlCommand(
            """
            SELECT TOP 1 CAST(ID_ARTICULO_OPERACION_STD AS INT)
            FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD
            WHERE ID_ARTICULO = @art AND ID_OPERACION = @op
            ORDER BY ID_ARTICULO_OPERACION_STD DESC;
            """,
            connection,
            tx)
        { CommandTimeout = timeoutSeconds };
        cmd.Parameters.Add("@art", SqlDbType.Int).Value = idArticulo;
        cmd.Parameters.Add("@op", SqlDbType.Int).Value = idOperacion;
        var scalar = await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return scalar is null or DBNull ? null : Convert.ToInt32(scalar, CultureInfo.InvariantCulture);
    }

    private static async Task<bool> HasOverlapAsync(
        SqlConnection connection,
        SqlTransaction tx,
        int timeoutSeconds,
        int idOperacion,
        int idArticulo,
        DateTime? desde,
        DateTime? hasta,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        await using var cmd = new SqlCommand(
            """
            SELECT CAST(VIGENTE_DESDE AS DATE) AS d, CAST(VIGENTE_HASTA AS DATE) AS h
            FROM dbo.PQ_PRD_ARTICULO_OPERACION_STD
            WHERE ID_OPERACION = @op AND ACTIVO = 1 AND ID_ARTICULO = @art
              AND (@ex IS NULL OR ID_ARTICULO_OPERACION_STD <> @ex);
            """,
            connection,
            tx)
        { CommandTimeout = timeoutSeconds };
        cmd.Parameters.Add("@op", SqlDbType.Int).Value = idOperacion;
        cmd.Parameters.Add("@art", SqlDbType.Int).Value = idArticulo;
        cmd.Parameters.Add("@ex", SqlDbType.Int).Value = (object?)excludeId ?? DBNull.Value;
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            DateTime? otherDesde = reader["d"] is DBNull ? null : Convert.ToDateTime(reader["d"], CultureInfo.InvariantCulture);
            DateTime? otherHasta = reader["h"] is DBNull ? null : Convert.ToDateTime(reader["h"], CultureInfo.InvariantCulture);
            if (!(otherHasta is not null && desde is not null && otherHasta < desde)
                && !(otherDesde is not null && hasta is not null && otherDesde > hasta))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<int> ReadIncrementoAsync(
        SqlConnection connection,
        int timeoutSeconds,
        CancellationToken cancellationToken)
    {
        if (!await AsignacionesRunnerHelpers.TableExistsAsync(
                connection, null, timeoutSeconds, "PQ_PARAMETROS_GRAL", cancellationToken)
            .ConfigureAwait(false))
        {
            return 10;
        }

        await using var cmd = new SqlCommand(
            """
            SELECT TOP 1 Valor_Int
            FROM dbo.PQ_PARAMETROS_GRAL
            WHERE LOWER([Programa]) = LOWER(N'PartesProduccion')
              AND Clave = N'ot_incremento_orden_operacion';
            """,
            connection)
        { CommandTimeout = timeoutSeconds };
        var scalar = await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (scalar is null or DBNull)
        {
            return 10;
        }

        var n = Convert.ToInt32(scalar, CultureInfo.InvariantCulture);
        return n > 0 ? n : 10;
    }

    private static bool ToBool(IReadOnlyDictionary<string, object?> parameters, string key)
    {
        if (!parameters.TryGetValue(key, out var raw) || raw is null)
        {
            return false;
        }

        return raw switch
        {
            bool b => b,
            int i => i != 0,
            string s when bool.TryParse(s, out var p) => p,
            JsonElement { ValueKind: JsonValueKind.True } => true,
            JsonElement { ValueKind: JsonValueKind.False } => false,
            _ => false
        };
    }

    private static int? ReadInt(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var p) || p.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var i))
        {
            return i;
        }

        return int.TryParse(p.GetString(), out var parsed) ? parsed : null;
    }

    private static decimal? ReadDecimal(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var p) || p.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        if (p.ValueKind == JsonValueKind.Number && p.TryGetDecimal(out var d))
        {
            return d;
        }

        return decimal.TryParse(p.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private static bool? ReadBool(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var p) || p.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        return p.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number => p.TryGetInt32(out var i) && i != 0,
            _ => bool.TryParse(p.GetString(), out var b) ? b : null
        };
    }

    private static string? ReadString(JsonElement el, string name) =>
        el.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String
            ? p.GetString()
            : null;

    private static DateTime? ReadDate(JsonElement el, string name)
    {
        var text = ReadString(el, name);
        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d.Date
            : null;
    }

    private static PartesOutcome Fail(string code, string message) =>
        new()
        {
            Status = JobStatuses.Failed,
            ErrorCode = code,
            ErrorMessage = message
        };
}
