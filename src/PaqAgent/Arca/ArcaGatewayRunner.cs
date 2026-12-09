using System.Text.Json;
using PaqAgent.Informes;
using PaqAgent.Options;
using PaqContracts;

namespace PaqAgent.Arca;

public sealed class ArcaOutcome
{
    public string Status { get; init; } = JobStatuses.Failed;
    public object? Data { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed class ArcaGatewayRunner
{
    private const string SpConfigGet = "dbo.pq_sp_arca_config_get";
    private const string SpConfigUpsert = "dbo.pq_sp_arca_config_upsert";
    private const string SpConfigUpdateSecrets = "dbo.pq_sp_arca_config_upd_secrets";

    private readonly IInformesSpExecutor companySpExecutor;

    public ArcaGatewayRunner(IInformesSpExecutor companySpExecutor)
    {
        this.companySpExecutor = companySpExecutor;
    }

    public async Task<ArcaOutcome> RunAsync(
        ArcaOperationDefinition definition,
        AgentOptions agentOptions,
        IReadOnlyDictionary<string, object?> parameters,
        int timeoutSeconds,
        CancellationToken cancellationToken)
    {
        var databaseOverride = ExtractString(parameters, "_database");
        var tenantId = ExtractString(parameters, "tenantId", "tenant_id");
        var companyId = ExtractLong(parameters, "companyId", "company_id");

        if (string.IsNullOrWhiteSpace(databaseOverride))
        {
            return Fail("INVALID_PARAMETERS", "El parametro _database es obligatorio para ops arca.config.*.");
        }

        if (string.IsNullOrWhiteSpace(tenantId) || companyId is null or <= 0)
        {
            return Fail("INVALID_PARAMETERS", "tenantId y companyId son obligatorios.");
        }

        if (!agentOptions.HasSqlConfig)
        {
            return new ArcaOutcome
            {
                Status = JobStatuses.Degraded,
                ErrorCode = "SQL_NOT_CONFIGURED",
                ErrorMessage = "sql.server/database no configurados en appsettings.local.json",
            };
        }

        try
        {
            var connectionString = SqlConnectionStringFactory.Build(
                agentOptions.Sql,
                connectTimeoutSeconds: 15,
                databaseOverride: databaseOverride);

            return definition.Kind switch
            {
                ArcaOperationKind.ConfigGet => await RunConfigGetAsync(
                    connectionString,
                    tenantId,
                    companyId.Value,
                    timeoutSeconds,
                    cancellationToken).ConfigureAwait(false),
                ArcaOperationKind.ConfigUpsert => await RunConfigUpsertAsync(
                    connectionString,
                    tenantId,
                    companyId.Value,
                    parameters,
                    timeoutSeconds,
                    cancellationToken).ConfigureAwait(false),
                ArcaOperationKind.ConfigUpdateSecrets => await RunConfigUpdateSecretsAsync(
                    connectionString,
                    tenantId,
                    companyId.Value,
                    parameters,
                    timeoutSeconds,
                    cancellationToken).ConfigureAwait(false),
                _ => Fail("INTERNAL_ERROR", "Operacion ARCA no soportada."),
            };
        }
        catch (Exception ex)
        {
            return Fail("SQL_ERROR", ex.GetType().Name + ": " + ex.Message);
        }
    }

    private async Task<ArcaOutcome> RunConfigGetAsync(
        string connectionString,
        string tenantId,
        long companyId,
        int timeoutSeconds,
        CancellationToken cancellationToken)
    {
        var resultSets = await companySpExecutor.ExecuteAsync(
            connectionString,
            SpConfigGet,
            new Dictionary<string, object?>
            {
                ["tenant_id"] = tenantId,
                ["company_id"] = companyId,
            },
            timeoutSeconds,
            cancellationToken).ConfigureAwait(false);

        var row = resultSets.FirstOrDefault()?.FirstOrDefault();
        if (row is null)
        {
            return new ArcaOutcome { Status = JobStatuses.Success, Data = null };
        }

        return new ArcaOutcome
        {
            Status = JobStatuses.Success,
            Data = MapConfigRow(row),
        };
    }

    private async Task<ArcaOutcome> RunConfigUpsertAsync(
        string connectionString,
        string tenantId,
        long companyId,
        IReadOnlyDictionary<string, object?> parameters,
        int timeoutSeconds,
        CancellationToken cancellationToken)
    {
        var ambiente = ExtractString(parameters, "ambiente");
        var cuit = ExtractString(parameters, "cuit");
        if (string.IsNullOrWhiteSpace(ambiente) || string.IsNullOrWhiteSpace(cuit))
        {
            return Fail("INVALID_PARAMETERS", "ambiente y cuit son obligatorios.");
        }

        var urlsJson = SerializeUrls(parameters);
        var timeoutSecondsValue = ExtractInt(parameters, "timeoutSeconds", "timeout_seconds") ?? 60;
        var fceUmbral = ExtractString(parameters, "fceUmbralImporte", "fce_umbral_importe") ?? "0";

        await companySpExecutor.ExecuteAsync(
            connectionString,
            SpConfigUpsert,
            new Dictionary<string, object?>
            {
                ["tenant_id"] = tenantId,
                ["company_id"] = companyId,
                ["ambiente"] = ambiente,
                ["cuit"] = cuit,
                ["urls_json"] = urlsJson,
                ["timeout_seconds"] = timeoutSecondsValue,
                ["fce_umbral_importe"] = fceUmbral,
            },
            timeoutSeconds,
            cancellationToken).ConfigureAwait(false);

        return new ArcaOutcome
        {
            Status = JobStatuses.Success,
            Data = new Dictionary<string, object?> { ["ok"] = true },
        };
    }

    private async Task<ArcaOutcome> RunConfigUpdateSecretsAsync(
        string connectionString,
        string tenantId,
        long companyId,
        IReadOnlyDictionary<string, object?> parameters,
        int timeoutSeconds,
        CancellationToken cancellationToken)
    {
        var certCipher = ExtractString(parameters, "certPkcs12Cipher", "cert_pkcs12_cipher");
        var passCipher = ExtractString(parameters, "passphraseCipher", "passphrase_cipher");
        if (string.IsNullOrWhiteSpace(certCipher) || string.IsNullOrWhiteSpace(passCipher))
        {
            return Fail("INVALID_PARAMETERS", "certPkcs12Cipher y passphraseCipher son obligatorios.");
        }

        await companySpExecutor.ExecuteAsync(
            connectionString,
            SpConfigUpdateSecrets,
            new Dictionary<string, object?>
            {
                ["tenant_id"] = tenantId,
                ["company_id"] = companyId,
                ["cert_pkcs12_cipher"] = certCipher,
                ["passphrase_cipher"] = passCipher,
            },
            timeoutSeconds,
            cancellationToken).ConfigureAwait(false);

        return new ArcaOutcome
        {
            Status = JobStatuses.Success,
            Data = new Dictionary<string, object?> { ["ok"] = true },
        };
    }

    private static Dictionary<string, object?> MapConfigRow(IReadOnlyDictionary<string, object?> row)
    {
        var urls = ParseUrls(row);
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["ambiente"] = GetRowString(row, "ambiente"),
            ["cuit"] = GetRowString(row, "cuit"),
            ["urls"] = urls,
            ["timeoutSeconds"] = ToInt(GetRowValue(row, "timeout_seconds", "timeoutSeconds")) ?? 0,
            ["fceUmbralImporte"] = GetRowString(row, "fce_umbral_importe", "fceUmbralImporte") ?? "0",
            ["certPkcs12Cipher"] = GetRowString(row, "cert_pkcs12_cipher", "certPkcs12Cipher"),
            ["passphraseCipher"] = GetRowString(row, "passphrase_cipher", "passphraseCipher"),
        };
    }

    private static string SerializeUrls(IReadOnlyDictionary<string, object?> parameters)
    {
        if (!parameters.TryGetValue("urls", out var rawUrls) || rawUrls is null)
        {
            return "{}";
        }

        if (rawUrls is JsonElement element)
        {
            return element.ValueKind == JsonValueKind.Object ? element.GetRawText() : "{}";
        }

        if (rawUrls is IDictionary<string, object?> dict)
        {
            return JsonSerializer.Serialize(dict);
        }

        return JsonSerializer.Serialize(rawUrls);
    }

    private static Dictionary<string, object?> ParseUrls(IReadOnlyDictionary<string, object?> row)
    {
        var raw = GetRowValue(row, "urls_json", "urlsJson");
        if (raw is null)
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal);
        }

        var text = raw switch
        {
            string s => s,
            JsonElement je => je.GetRawText(),
            _ => raw.ToString() ?? "{}",
        };

        try
        {
            var parsed = JsonSerializer.Deserialize<Dictionary<string, object?>>(text);
            return parsed ?? new Dictionary<string, object?>(StringComparer.Ordinal);
        }
        catch (JsonException)
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal);
        }
    }

    private static ArcaOutcome Fail(string errorCode, string errorMessage) =>
        new()
        {
            Status = JobStatuses.Failed,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage,
        };

    private static string? ExtractString(IReadOnlyDictionary<string, object?> parameters, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (!parameters.TryGetValue(key, out var raw) || raw is null)
            {
                continue;
            }

            var text = raw switch
            {
                string s => s,
                JsonElement je when je.ValueKind == JsonValueKind.String => je.GetString(),
                _ => raw.ToString(),
            };

            if (!string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
        }

        return null;
    }

    private static long? ExtractLong(IReadOnlyDictionary<string, object?> parameters, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (!parameters.TryGetValue(key, out var raw) || raw is null)
            {
                continue;
            }

            var parsed = ToLong(raw);
            if (parsed is not null)
            {
                return parsed;
            }
        }

        return null;
    }

    private static int? ExtractInt(IReadOnlyDictionary<string, object?> parameters, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (!parameters.TryGetValue(key, out var raw) || raw is null)
            {
                continue;
            }

            var parsed = ToInt(raw);
            if (parsed is not null)
            {
                return parsed;
            }
        }

        return null;
    }

    private static object? GetRowValue(IReadOnlyDictionary<string, object?> row, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (row.TryGetValue(key, out var value) && value is not null)
            {
                return value;
            }
        }

        return null;
    }

    private static string? GetRowString(IReadOnlyDictionary<string, object?> row, params string[] keys) =>
        GetRowValue(row, keys)?.ToString();

    private static int? ToInt(object? value) => value switch
    {
        null => null,
        int i => i,
        long l => (int)l,
        short s => s,
        byte b => b,
        decimal d => (int)d,
        double dbl => (int)dbl,
        string s when int.TryParse(s, out var n) => n,
        JsonElement je when je.ValueKind == JsonValueKind.Number && je.TryGetInt32(out var n) => n,
        JsonElement je when je.ValueKind == JsonValueKind.String && int.TryParse(je.GetString(), out var n) => n,
        _ => int.TryParse(value.ToString(), out var fallback) ? fallback : null,
    };

    private static long? ToLong(object? value) => value switch
    {
        null => null,
        long l => l,
        int i => i,
        short s => s,
        byte b => b,
        decimal d => (long)d,
        double dbl => (long)dbl,
        string s when long.TryParse(s, out var n) => n,
        JsonElement je when je.ValueKind == JsonValueKind.Number && je.TryGetInt64(out var n) => n,
        JsonElement je when je.ValueKind == JsonValueKind.String && long.TryParse(je.GetString(), out var n) => n,
        _ => long.TryParse(value.ToString(), out var fallback) ? fallback : null,
    };
}