using System.Data;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PaqAgent.Database;
using PaqAgent.Installation;
using PaqAgent.Options;
using PaqContracts;

namespace PaqAgent.Tests;

public sealed class InstallationGatewayRunnerTests
{
    [Fact]
    public async Task RunInstallStep_FaltaPackRoot()
    {
        var runner = CreateRunner(new RecordingSqlExecutor());
        var options = new AgentOptions
        {
            Sql = new SqlOptions { Server = "localhost", Database = "dict" }
        };

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            options,
            MinimalStepParameters("scripts/test.sql"),
            30,
            CancellationToken.None);

        Assert.Equal(JobStatuses.Failed, outcome.Status);
        Assert.Equal("INSTALLATION_PACK_ROOT_MISSING", outcome.ErrorCode);
    }

    [Fact]
    public async Task RunInstallStep_FaltaSqlConfig_Degraded()
    {
        var runner = CreateRunner(new RecordingSqlExecutor());
        var options = new AgentOptions
        {
            Installation = new InstallationOptions { PackRoot = Path.GetTempPath() }
        };

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            options,
            MinimalStepParameters("x.sql"),
            30,
            CancellationToken.None);

        Assert.Equal(JobStatuses.Degraded, outcome.Status);
        Assert.Equal("SQL_NOT_CONFIGURED", outcome.ErrorCode);
    }

    [Fact]
    public async Task RunInstallStep_ParametersIncompletos()
    {
        var runner = CreateRunner(new RecordingSqlExecutor());
        var options = ValidOptions(Path.GetTempPath());

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            options,
            new Dictionary<string, object?> { ["runId"] = "r1" },
            30,
            CancellationToken.None);

        Assert.Equal("INVALID_PARAMETERS", outcome.ErrorCode);
    }

    [Fact]
    public async Task RunInstallStep_KindMigration_NoSoportado()
    {
        var (tempDir, path, checksum) = await WriteTempSqlAsync("SELECT 1;");
        var runner = CreateRunner(new RecordingSqlExecutor());
        var parameters = BuildStepParameters(path, checksum, kind: "migration");

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            ValidOptions(tempDir),
            parameters,
            30,
            CancellationToken.None);

        Assert.Equal("ARTIFACT_KIND_UNSUPPORTED", outcome.ErrorCode);
        CleanupTemp(tempDir);
    }

    [Fact]
    public async Task RunInstallStep_ChecksumMismatch()
    {
        var (tempDir, path, checksum) = await WriteTempSqlAsync("SELECT 1;");
        var runner = CreateRunner(new RecordingSqlExecutor());
        var badChecksum = new string('a', 64);
        Assert.NotEqual(checksum, badChecksum);

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            ValidOptions(tempDir),
            BuildStepParameters(path, badChecksum),
            30,
            CancellationToken.None);

        Assert.Equal("ARTIFACT_CHECKSUM_MISMATCH", outcome.ErrorCode);
        CleanupTemp(tempDir);
    }

    [Fact]
    public async Task RunInstallStep_ArtifactMissing()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "paq-install-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        var runner = CreateRunner(new RecordingSqlExecutor());
        var checksum = new string('0', 64);

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            ValidOptions(tempDir),
            BuildStepParameters("missing/file.sql", checksum),
            30,
            CancellationToken.None);

        Assert.Equal("ARTIFACT_MISSING", outcome.ErrorCode);
        CleanupTemp(tempDir);
    }

    [Fact]
    public async Task RunInstallStep_StepArtifactPathMismatch()
    {
        var (tempDir, path, checksum) = await WriteTempSqlAsync("SELECT 1;");
        var runner = CreateRunner(new RecordingSqlExecutor());
        var step = new Dictionary<string, object?>
        {
            ["id"] = "step-demo",
            ["kind"] = "sql",
            ["target"] = "dictionary",
            ["path"] = "other.sql",
            ["checksum"] = checksum
        };
        var parameters = BuildStepParameters(path, checksum);
        parameters["step"] = JsonSerializer.SerializeToElement(step);

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            ValidOptions(tempDir),
            parameters,
            30,
            CancellationToken.None);

        Assert.Equal("ARTIFACT_MISMATCH", outcome.ErrorCode);
        CleanupTemp(tempDir);
    }

    [Fact]
    public async Task RunInstallStep_PathEscape_Rechazado()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "paq-install-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        var runner = CreateRunner(new RecordingSqlExecutor());
        var evilPath = "../outside.sql";
        var checksum = new string('f', 64);

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            ValidOptions(tempDir),
            BuildStepParameters(evilPath, checksum),
            30,
            CancellationToken.None);

        Assert.True(
            outcome.ErrorCode is "ARTIFACT_MISSING" or "ARTIFACT_PATH_ESCAPE",
            $"Unexpected code: {outcome.ErrorCode}");
        CleanupTemp(tempDir);
    }

    [Fact]
    public async Task RunInstallStep_AplicaSqlEnDictionary()
    {
        var (tempDir, path, checksum) = await WriteTempSqlAsync("SELECT 1;");
        var executor = new RecordingSqlExecutor();
        var runner = CreateRunner(executor);

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            ValidOptions(tempDir),
            BuildStepParameters(path, checksum),
            30,
            CancellationToken.None);

        Assert.Equal(JobStatuses.Success, outcome.Status);
        Assert.Contains(executor.NonQueries, sql => sql.Contains("paq_sp_migrations", StringComparison.Ordinal));
        Assert.Contains(executor.NonQueries, sql => sql.Contains("INSERT INTO", StringComparison.OrdinalIgnoreCase));
        CleanupTemp(tempDir);
    }

    [Fact]
    public async Task RunInstallStep_Idempotente_OmiteSegundaVez()
    {
        var (tempDir, path, checksum) = await WriteTempSqlAsync("SELECT 1;");
        var executor = new RecordingSqlExecutor { MigrationAlreadyApplied = true };
        var runner = CreateRunner(executor);

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            ValidOptions(tempDir),
            BuildStepParameters(path, checksum, stepId: "step-demo"),
            30,
            CancellationToken.None);

        Assert.Equal(JobStatuses.Success, outcome.Status);
        Assert.DoesNotContain(executor.NonQueries, sql => sql.Contains("INSERT INTO", StringComparison.OrdinalIgnoreCase));
        CleanupTemp(tempDir);
    }

    [Fact]
    public async Task RunInstallStep_TargetCompany_UsaBasesEmpresa()
    {
        var (tempDir, path, checksum) = await WriteTempSqlAsync("UPDATE dbo.X SET y = 1;");
        var executor = new RecordingSqlExecutor();
        var runner = CreateRunner(executor);
        var parameters = BuildStepParameters(path, checksum, target: "company");
        parameters["companyIds"] = JsonSerializer.SerializeToElement(new[] { 10 });

        var outcome = await runner.RunInstallOrUpdateStepAsync(
            ValidOptions(tempDir),
            parameters,
            30,
            CancellationToken.None);

        Assert.Equal(JobStatuses.Success, outcome.Status);
        Assert.Contains(executor.QueriedSql, sql => sql.Contains("pq_empresa", StringComparison.Ordinal));
        CleanupTemp(tempDir);
    }

    [Fact]
    public async Task RunCompanyProvision_InitialSinSqlConfig_Degraded()
    {
        var runner = CreateRunner(new RecordingSqlExecutor());
        var outcome = await runner.RunCompanyProvisionAsync(
            new AgentOptions(),
            new Dictionary<string, object?> { ["mode"] = "initial" },
            30,
            CancellationToken.None);

        Assert.Equal(JobStatuses.Degraded, outcome.Status);
        Assert.Equal("SQL_NOT_CONFIGURED", outcome.ErrorCode);
    }

    [Fact]
    public async Task RunCompanyProvision_Initial_DevuelvePrimeraEmpresa()
    {
        var executor = new RecordingSqlExecutor { EmpresaRows = 1 };
        var runner = CreateRunner(executor);
        var options = new AgentOptions
        {
            Sql = new SqlOptions { Server = "localhost", Database = "dict" }
        };

        var outcome = await runner.RunCompanyProvisionAsync(
            options,
            new Dictionary<string, object?> { ["mode"] = "initial" },
            30,
            CancellationToken.None);

        Assert.Equal(JobStatuses.Success, outcome.Status);
        var data = Assert.IsType<Dictionary<string, object?>>(outcome.Data);
        Assert.Equal(1, Convert.ToInt32(data["id"], System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task RunCompanyProvision_InitialSinFilas_Falla()
    {
        var executor = new RecordingSqlExecutor { EmpresaRows = 0 };
        var runner = CreateRunner(executor);
        var options = new AgentOptions
        {
            Sql = new SqlOptions { Server = "localhost", Database = "dict" }
        };

        var outcome = await runner.RunCompanyProvisionAsync(
            options,
            new Dictionary<string, object?> { ["mode"] = "initial" },
            30,
            CancellationToken.None);

        Assert.Equal("PROVISION_INITIAL_EMPTY", outcome.ErrorCode);
    }

    [Fact]
    public async Task RunCompanyProvision_Additional_NoSoportado()
    {
        var runner = CreateRunner(new RecordingSqlExecutor());
        var options = new AgentOptions
        {
            Sql = new SqlOptions { Server = "localhost", Database = "dict" }
        };

        var outcome = await runner.RunCompanyProvisionAsync(
            options,
            new Dictionary<string, object?> { ["mode"] = "additional", ["erpEmpresaId"] = 5 },
            30,
            CancellationToken.None);

        Assert.Equal("PROVISION_ADDITIONAL_NOT_SUPPORTED", outcome.ErrorCode);
    }

    private static InstallationGatewayRunner CreateRunner(ISqlExecutor executor) =>
        new(executor, NullLogger<InstallationGatewayRunner>.Instance);

    private static AgentOptions ValidOptions(string packRoot) => new()
    {
        Sql = new SqlOptions { Server = "localhost", Database = "dict" },
        Installation = new InstallationOptions { PackRoot = packRoot }
    };

    private static Dictionary<string, object?> MinimalStepParameters(string path) =>
        BuildStepParameters(path, new string('0', 64));

    private static Dictionary<string, object?> BuildStepParameters(
        string path,
        string checksum,
        string kind = "sql",
        string target = "dictionary",
        string stepId = "step-demo")
    {
        var step = new Dictionary<string, object?>
        {
            ["id"] = stepId,
            ["kind"] = kind,
            ["target"] = target,
            ["path"] = path,
            ["checksum"] = checksum
        };
        var artifact = new Dictionary<string, object?>
        {
            ["path"] = path,
            ["checksum"] = checksum,
            ["bytes"] = 10
        };

        return new Dictionary<string, object?>
        {
            ["step"] = JsonSerializer.SerializeToElement(step),
            ["artifact"] = JsonSerializer.SerializeToElement(artifact),
            ["runId"] = "run-1",
            ["manifestId"] = "manifest-1",
            ["packChecksum"] = "pack-deadbeef"
        };
    }

    private static async Task<(string tempDir, string relativePath, string checksum)> WriteTempSqlAsync(string sql)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "paq-install-" + Guid.NewGuid().ToString("N"));
        var relativePath = "sql/demo.sql";
        var absolute = Path.Combine(tempDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);
        await File.WriteAllTextAsync(absolute, sql, Encoding.UTF8);
        var checksum = Convert
            .ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(absolute)))
            .ToLowerInvariant();
        return (tempDir, relativePath, checksum);
    }

    private static void CleanupTemp(string tempDir)
    {
        try
        {
            Directory.Delete(tempDir, recursive: true);
        }
        catch
        {
            // best effort
        }
    }

    private sealed class RecordingSqlExecutor : ISqlExecutor
    {
        public List<string> NonQueries { get; } = new();
        public List<string> QueriedSql { get; } = new();
        public bool MigrationAlreadyApplied { get; init; }
        public int EmpresaRows { get; init; } = 1;

        public Task ExecuteNonQueryAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            CancellationToken cancellationToken)
        {
            NonQueries.Add(sql);
            return Task.CompletedTask;
        }

        public Task<DataTable> QueryAsync(
            string connectionString,
            string sql,
            int commandTimeoutSeconds,
            CancellationToken cancellationToken)
        {
            QueriedSql.Add(sql);
            var table = new DataTable();

            if (sql.Contains("paq_sp_migrations", StringComparison.Ordinal)
                && sql.Contains("SELECT migration", StringComparison.Ordinal))
            {
                table.Columns.Add("migration");
                table.Columns.Add("checksum_sha256");
                if (MigrationAlreadyApplied)
                {
                    table.Rows.Add("step-demo", SqlMigrationRunner.ComputeSha256Hex("SELECT 1;"));
                }
            }
            else if (sql.Contains("next_batch", StringComparison.Ordinal))
            {
                table.Columns.Add("next_batch");
                table.Rows.Add(1);
            }
            else if (sql.Contains("sys.columns", StringComparison.Ordinal))
            {
                table.Columns.Add("name");
                foreach (var col in new[] { "id", "NombreBD", "Habilita" })
                {
                    table.Rows.Add(col);
                }
            }
            else if (sql.Contains("pq_empresa", StringComparison.Ordinal) && sql.Contains("database_name", StringComparison.Ordinal))
            {
                table.Columns.Add("database_name");
                table.Rows.Add("COM_LAB");
            }
            else if (sql.Contains("TOP (1)", StringComparison.Ordinal))
            {
                table.Columns.Add("id");
                table.Columns.Add("nombreEmpresa");
                for (var i = 0; i < EmpresaRows; i++)
                {
                    table.Rows.Add(i + 1, "Empresa " + (i + 1));
                }
            }

            return Task.FromResult(table);
        }
    }
}
