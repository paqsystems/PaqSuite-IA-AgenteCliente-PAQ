using System.Data;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PaqAgent.Database;
using PaqAgent.Options;

namespace PaqAgent.Wave;

public sealed class WaveArtifact
{
    public string Sha256 { get; init; } = "";
    public long ByteCount { get; init; }
}

public interface IWaveArtifactClient
{
    Task<WaveArtifact> DownloadAsync(string url, CancellationToken cancellationToken);
}

public interface IWaveBinaryReplacer
{
    Task<bool> ReplaceAsync(WaveArtifact artifact, CancellationToken cancellationToken);
}

public interface IWaveUpdateRunner
{
    Task<WaveSqlResult> ApplyAsync(string version, CancellationToken cancellationToken);
}

public interface IWaveCompanyStore
{
    Task<string?> ReadVersionAsync(string nombreBd, CancellationToken cancellationToken);
    Task<bool> DatabaseExistsAsync(string nombreBd, CancellationToken cancellationToken);
    Task InsertIfAbsentAsync(string empresaId, string nombreBd, string versionMigration, CancellationToken cancellationToken);
}

public interface ICompanySeedRunner
{
    Task<bool> TrySeedAsync(string nombreBd, string announcedWave, CancellationToken cancellationToken);
}

public sealed class NoNetworkWaveArtifactClient : IWaveArtifactClient
{
    public Task<WaveArtifact> DownloadAsync(string url, CancellationToken cancellationToken) =>
        Task.FromResult(new WaveArtifact());
}

public sealed class PendingWaveBinaryReplacer : IWaveBinaryReplacer
{
    public Task<bool> ReplaceAsync(WaveArtifact artifact, CancellationToken cancellationToken) =>
        Task.FromResult(false);
}

public sealed class NotReadyWaveUpdateRunner : IWaveUpdateRunner
{
    public Task<WaveSqlResult> ApplyAsync(string version, CancellationToken cancellationToken) =>
        Task.FromResult(new WaveSqlResult
        {
            DictionaryApplied = false,
            PendingCompanies = [],
            UpdatedCompanies = [],
            SchemaReady = false
        });
}

public sealed class NoPackCompanySeedRunner : ICompanySeedRunner
{
    public Task<bool> TrySeedAsync(string nombreBd, string announcedWave, CancellationToken cancellationToken) =>
        Task.FromResult(false);
}

public sealed class SqlWaveCompanyStore : IWaveCompanyStore
{
    private readonly ISqlExecutor sqlExecutor;
    private readonly AgentOptions options;

    public SqlWaveCompanyStore(ISqlExecutor sqlExecutor, IOptions<AgentOptions> options)
    {
        this.sqlExecutor = sqlExecutor;
        this.options = options.Value;
    }

    public async Task<string?> ReadVersionAsync(string nombreBd, CancellationToken cancellationToken)
    {
        var connection = DictionaryConnection();
        var columns = await LoadColumnsAsync(connection, cancellationToken).ConfigureAwait(false);
        if (!columns.Contains("version_migration"))
        {
            return null;
        }

        var databaseColumn = DatabaseColumn(columns);
        var table = await sqlExecutor.QueryAsync(
            connection,
            $"SELECT [version_migration] AS version_migration FROM dbo.pq_empresa WHERE [{databaseColumn}] = N'{Escape(nombreBd)}';",
            30,
            cancellationToken).ConfigureAwait(false);
        if (table.Rows.Count == 0 || table.Rows[0]["version_migration"] is DBNull)
        {
            return null;
        }

        return Convert.ToString(table.Rows[0]["version_migration"]);
    }

    public async Task<bool> DatabaseExistsAsync(string nombreBd, CancellationToken cancellationToken)
    {
        var table = await sqlExecutor.QueryAsync(
            DictionaryConnection(),
            $"SELECT DB_ID(N'{Escape(nombreBd)}') AS database_id;",
            30,
            cancellationToken).ConfigureAwait(false);
        return table.Rows.Count > 0 && table.Rows[0]["database_id"] is not DBNull;
    }

    public async Task InsertIfAbsentAsync(
        string empresaId,
        string nombreBd,
        string versionMigration,
        CancellationToken cancellationToken)
    {
        var connection = DictionaryConnection();
        var columns = await LoadColumnsAsync(connection, cancellationToken).ConfigureAwait(false);
        if (!columns.Contains("version_migration"))
        {
            throw new InvalidOperationException("pq_empresa no tiene version_migration.");
        }

        var databaseColumn = DatabaseColumn(columns);
        var enabledColumn = columns.Contains("Habilita") ? "Habilita" : "habilita";
        var empresaColumn = columns.Contains("empresa_id")
            ? "empresa_id"
            : columns.Contains("EmpresaId") ? "EmpresaId" : null;
        var columnList = empresaColumn is null
            ? $"[{databaseColumn}], [version_migration], [{enabledColumn}]"
            : $"[{databaseColumn}], [version_migration], [{enabledColumn}], [{empresaColumn}]";
        var values = empresaColumn is null
            ? $"N'{Escape(nombreBd)}', N'{Escape(versionMigration)}', 1"
            : $"N'{Escape(nombreBd)}', N'{Escape(versionMigration)}', 1, N'{Escape(empresaId)}'";
        var sql = $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.pq_empresa WHERE [{databaseColumn}] = N'{Escape(nombreBd)}')
            INSERT INTO dbo.pq_empresa ({columnList}) VALUES ({values});
            """;
        await sqlExecutor.ExecuteNonQueryAsync(connection, sql, 30, cancellationToken).ConfigureAwait(false);
    }

    private string DictionaryConnection()
    {
        if (!options.HasSqlConfig)
        {
            throw new InvalidOperationException("No hay conexión SQL de diccionario configurada.");
        }

        return SqlConnectionStringFactory.Build(options.Sql, 30);
    }

    private async Task<HashSet<string>> LoadColumnsAsync(string connection, CancellationToken cancellationToken)
    {
        var columns = await sqlExecutor.QueryAsync(
            connection,
            """
            SELECT name
            FROM sys.columns
            WHERE object_id = OBJECT_ID(N'dbo.pq_empresa');
            """,
            30,
            cancellationToken).ConfigureAwait(false);
        return columns.Rows.Cast<DataRow>()
            .Select(row => Convert.ToString(row["name"]) ?? "")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static string DatabaseColumn(HashSet<string> columns)
    {
        if (columns.Contains("NombreBD"))
        {
            return "NombreBD";
        }

        if (columns.Contains("nombre_bd"))
        {
            return "nombre_bd";
        }

        throw new InvalidOperationException("pq_empresa no contiene NombreBD/nombre_bd.");
    }

    private static string Escape(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.IndexOfAny([';', '\'', '"']) >= 0)
        {
            throw new InvalidOperationException("Valor SQL de oleada inválido.");
        }

        return trimmed;
    }
}

internal static class WaveParameters
{
    public static string Text(IReadOnlyDictionary<string, object?> parameters, string key)
    {
        if (!parameters.TryGetValue(key, out var value) || value is null)
        {
            return "";
        }

        if (value is JsonElement element)
        {
            return element.ValueKind == JsonValueKind.String
                ? element.GetString() ?? ""
                : element.ToString();
        }

        return Convert.ToString(value) ?? "";
    }

    public static long WholeNumber(IReadOnlyDictionary<string, object?> parameters, string key)
    {
        var text = Text(parameters, key);
        return long.TryParse(text, out var number) ? number : 0;
    }

    public static bool HasSecret(IReadOnlyDictionary<string, object?> parameters)
    {
        foreach (var key in parameters.Keys)
        {
            if (key.Contains("password", StringComparison.OrdinalIgnoreCase)
                || key.Contains("connectionString", StringComparison.OrdinalIgnoreCase)
                || key.Contains("connection", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
