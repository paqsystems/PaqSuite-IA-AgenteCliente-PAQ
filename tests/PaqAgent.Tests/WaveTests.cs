using Microsoft.Extensions.Logging;
using PaqAgent.Database;
using PaqAgent.Wave;
using PaqContracts;

namespace PaqAgent.Tests;

public class WaveSqlRunTests
{
    [Fact]
    public async Task Checksum_distinto_no_ejecuta_sql()
    {
        var session = new RecordingSession();
        var script = Script("dictionary", "update", "select 1");
        var broken = new WaveScript
        {
            Name = script.Name,
            Phase = script.Phase,
            Seed = script.Seed,
            Content = script.Content,
            ExpectedSha256 = "00"
        };

        var result = await WaveSqlRun.ApplyUpdateAsync(session, "dic", [broken], Companies("a"), "1.4.0", CancellationToken.None);

        Assert.False(result.DictionaryApplied);
        Assert.Empty(session.Executed);
        Assert.Empty(session.Versions);
    }

    [Fact]
    public async Task Fallo_de_diccionario_no_recorre_empresas()
    {
        var session = new RecordingSession { FailDatabase = "dic" };
        var result = await WaveSqlRun.ApplyUpdateAsync(
            session,
            "dic",
            [Script("dictionary", "update", "diccionario"), Script("company", "update", "empresa")],
            Companies("a"),
            "1.4.0",
            CancellationToken.None);

        Assert.False(result.DictionaryApplied);
        Assert.Empty(result.PendingCompanies);
        Assert.DoesNotContain(session.Executed, call => call.Database == "a");
    }

    [Fact]
    public async Task Solo_habilita_1_y_la_segunda_pasada_no_repite_la_que_termino()
    {
        var session = new RecordingSession { FailDatabase = "b" };
        var result = await WaveSqlRun.ApplyUpdateAsync(
            session,
            "dic",
            [Script("dictionary", "update", "diccionario"), Script("company", "update", "empresa"), Script("company", "install", "usuarios")],
            [
                new WaveCompanyTarget { NombreBd = "a" },
                new WaveCompanyTarget { NombreBd = "b" },
                new WaveCompanyTarget { NombreBd = "c" },
                new WaveCompanyTarget { NombreBd = "off", Habilita = 0 }
            ],
            "1.4.0",
            CancellationToken.None);

        Assert.True(result.DictionaryApplied);
        Assert.Equal("b", result.FailedCompany);
        Assert.Equal(["b"], result.PendingCompanies);
        Assert.Equal(["a", "c"], result.UpdatedCompanies);
        Assert.False(result.SchemaReady);
        Assert.False(result.RetryOnHeartbeat);
        Assert.Equal(["a", "c"], session.Versions.Select(item => item.NombreBd));
        Assert.All(session.Versions, item => Assert.Equal("1.4.0", item.Version));
        Assert.DoesNotContain(session.Executed, call => call.Database == "off" || call.Sql == "usuarios");
        Assert.Equal(1, session.Executed.Count(call => call.Database == "a" && call.Sql == "empresa"));
    }

    [Fact]
    public async Task Columna_faltante_queda_pendiente_y_no_escribe_version()
    {
        var session = new RecordingSession();
        var result = await WaveSqlRun.ApplyUpdateAsync(
            session,
            "dic",
            [Script("company", "update", "empresa")],
            [new WaveCompanyTarget { NombreBd = "a", VersionColumnExists = false }],
            "1.4.0",
            CancellationToken.None);

        Assert.Equal("a", result.FailedCompany);
        Assert.Equal(["a"], result.PendingCompanies);
        Assert.Empty(session.Versions);
        Assert.Empty(session.Executed);
    }

    [Fact]
    public async Task Alta_multi_sin_base_no_escribe()
    {
        var session = new RecordingSession();
        var result = await WaveSqlRun.ApplyInstallAsync(
            session,
            "multi",
            "dic",
            companyDatabase: null,
            companyDatabaseExists: false,
            [Script("dictionary", "install", "diccionario")],
            "1.4.0",
            CancellationToken.None);

        Assert.False(result.DictionaryApplied);
        Assert.Empty(session.Executed);
    }

    [Fact]
    public async Task Alta_single_usa_la_misma_base()
    {
        var session = new RecordingSession();
        var result = await WaveSqlRun.ApplyInstallAsync(
            session,
            "single",
            "dic",
            companyDatabase: null,
            companyDatabaseExists: false,
            [Script("dictionary", "install", "diccionario"), Script("company", "install", "empresa")],
            "1.4.0",
            CancellationToken.None);

        Assert.True(result.SchemaReady);
        Assert.Contains(session.Executed, call => call.Database == "dic" && call.Sql == "diccionario");
        Assert.Contains(session.Executed, call => call.Database == "dic" && call.Sql == "empresa");
        Assert.Equal(("dic", "1.4.0"), session.Versions.Single());
    }

    private static WaveCompanyTarget[] Companies(string nombreBd) =>
        [new WaveCompanyTarget { NombreBd = nombreBd }];

    private static WaveScript Script(string phase, string seed, string content) => new()
    {
        Name = phase + "-" + seed,
        Phase = phase,
        Seed = seed,
        Content = content,
        ExpectedSha256 = SqlMigrationRunner.ComputeSha256Hex(content)
    };

    private sealed class RecordingSession : IWaveSqlSession
    {
        public List<(string Database, string Sql)> Executed { get; } = [];
        public List<(string NombreBd, string Version)> Versions { get; } = [];
        public string? FailDatabase { get; init; }

        public Task ExecuteAsync(string databaseName, string sql, CancellationToken cancellationToken)
        {
            if (databaseName == FailDatabase)
            {
                throw new InvalidOperationException("fallo");
            }

            Executed.Add((databaseName, sql));
            return Task.CompletedTask;
        }

        public Task WriteVersionAsync(string nombreBd, string version, CancellationToken cancellationToken)
        {
            Versions.Add((nombreBd, version));
            return Task.CompletedTask;
        }
    }
}

public class SelfUpdatePolicyTests
{
    [Fact]
    public void Hash_distinto_no_reemplaza_ni_corre_sql()
    {
        var decision = SelfUpdatePolicy.Deny("1.3.0", exeBytes: 100, elapsedSeconds: 0);

        Assert.Equal(JobStatuses.Failed, decision.Status);
        Assert.False(decision.ReplaceBinary);
        Assert.False(decision.RunSql);
        Assert.Equal("1.3.0", decision.WaveVersion);
        Assert.False(SelfUpdatePolicy.CanReplace("aa", "bb", 100, 0));
    }

    [Fact]
    public void Exe_grande_o_tiempo_agotado_dejan_la_oleada_anterior()
    {
        var tooBig = SelfUpdatePolicy.Deny("1.3.0", SelfUpdatePolicy.MaxExeBytes + 1, 0);
        var timedOut = SelfUpdatePolicy.Deny("1.3.0", 100, SelfUpdatePolicy.TimeoutSeconds);

        Assert.Equal("EXE_TOO_LARGE", tooBig.ErrorCode);
        Assert.Equal(JobStatuses.Timeout, timedOut.Status);
        Assert.Equal("1.3.0", tooBig.WaveVersion);
        Assert.Equal("1.3.0", timedOut.WaveVersion);
    }

    [Fact]
    public void Sql_fallido_conserva_el_exe_y_anuncia_la_oleada_anterior()
    {
        var decision = SelfUpdatePolicy.Finish("1.3.0", "1.4.0", sqlSchemaReady: false, binaryReplaced: true, elapsedSeconds: 1);

        Assert.Equal(JobStatuses.Failed, decision.Status);
        Assert.True(decision.ReplaceBinary);
        Assert.Equal("1.3.0", decision.WaveVersion);
    }

    [Fact]
    public void Success_solo_cuando_el_esquema_ya_puede_anunciar_la_version_nueva()
    {
        var decision = SelfUpdatePolicy.Finish("1.3.0", "1.4.0", sqlSchemaReady: true, binaryReplaced: true, elapsedSeconds: 1);

        Assert.Equal(JobStatuses.Success, decision.Status);
        Assert.Equal("1.4.0", decision.WaveVersion);
    }
}

public class SeedEmpresaPlanTests
{
    [Fact]
    public async Task Base_inexistente_o_siembra_fallida_no_inserta()
    {
        var store = new MemoryCompanyStore();
        var coordinator = Coordinator(store, seedSucceeded: false);
        var result = await coordinator.TryHandleAsync(SeedRequest("emp-1", "nueva"), "1.4.0", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(JobStatuses.Failed, result.Status);
        Assert.Empty(store.Rows);
    }

    [Fact]
    public async Task Siembra_ok_inserta_la_oleada_anunciada_y_no_duplica()
    {
        var store = new MemoryCompanyStore { ExistingDatabases = { "nueva" } };
        var coordinator = Coordinator(store, seedSucceeded: true);
        var request = SeedRequest("emp-1", "nueva");

        var first = await coordinator.TryHandleAsync(request, "1.4.0", CancellationToken.None);
        var second = await coordinator.TryHandleAsync(request, "1.4.0", CancellationToken.None);

        Assert.Equal(JobStatuses.Success, first!.Status);
        Assert.Equal(JobStatuses.Success, second!.Status);
        var row = Assert.Single(store.Rows);
        Assert.Equal("1.4.0", row.VersionMigration);
        Assert.Equal("emp-1", row.EmpresaId);
    }

    [Fact]
    public async Task Payload_con_secreto_no_escribe()
    {
        var store = new MemoryCompanyStore { ExistingDatabases = { "nueva" } };
        var coordinator = Coordinator(store, seedSucceeded: true);
        var request = SeedRequest("emp-1", "nueva");
        request.Parameters["password"] = "no";

        var result = await coordinator.TryHandleAsync(request, "1.4.0", CancellationToken.None);

        Assert.Equal(JobStatuses.Failed, result!.Status);
        Assert.Empty(store.Rows);
    }

    [Fact]
    public void A_los_diez_minutos_no_inserta()
    {
        var decision = SeedEmpresaPlan.Decide(true, true, "1.4.0", SeedEmpresaPlan.TimeoutSeconds);

        Assert.False(decision.InsertRow);
        Assert.Equal(JobStatuses.Timeout, decision.Status);
    }

    private static WaveJobCoordinator Coordinator(MemoryCompanyStore store, bool seedSucceeded) => new(
        new NoNetworkWaveArtifactClient(),
        new PendingWaveBinaryReplacer(),
        new NotReadyWaveUpdateRunner(),
        store,
        new FakeSeedRunner(seedSucceeded),
        new QuietLog());

    private static JobRequest SeedRequest(string empresaId, string nombreBd) => new()
    {
        Operation = JobOperations.SchemaSeedEmpresa,
        Parameters = new Dictionary<string, object?>
        {
            ["empresaId"] = empresaId,
            ["nombreBd"] = nombreBd,
            ["traceId"] = "trace-1"
        }
    };
}

public class CompanyVersionReadTests
{
    [Fact]
    public async Task Responde_la_version_de_esa_base()
    {
        var store = new MemoryCompanyStore();
        store.Rows.Add(new MemoryCompanyRow("emp", "empresa", "1.3.0"));
        var coordinator = new WaveJobCoordinator(
            new NoNetworkWaveArtifactClient(),
            new PendingWaveBinaryReplacer(),
            new NotReadyWaveUpdateRunner(),
            store,
            new FakeSeedRunner(false),
            new QuietLog());
        var result = await coordinator.TryHandleAsync(
            new JobRequest
            {
                Operation = JobOperations.SchemaCompanyVersion,
                Parameters = new Dictionary<string, object?> { ["nombreBd"] = "empresa" }
            },
            "1.4.0",
            CancellationToken.None);

        var data = Assert.IsType<Dictionary<string, string>>(result!.Data);
        Assert.Equal("1.3.0", data["versionMigration"]);
    }

    [Fact]
    public async Task Sin_fila_la_version_va_vacia()
    {
        var coordinator = new WaveJobCoordinator(
            new NoNetworkWaveArtifactClient(),
            new PendingWaveBinaryReplacer(),
            new NotReadyWaveUpdateRunner(),
            new MemoryCompanyStore(),
            new FakeSeedRunner(false),
            new QuietLog());
        var result = await coordinator.TryHandleAsync(
            new JobRequest
            {
                Operation = JobOperations.SchemaCompanyVersion,
                Parameters = new Dictionary<string, object?> { ["nombreBd"] = "ausente" }
            },
            "1.4.0",
            CancellationToken.None);

        var data = Assert.IsType<Dictionary<string, string>>(result!.Data);
        Assert.Equal("", data["versionMigration"]);
    }
}

public class SelfUpdateCoordinatorTests
{
    [Fact]
    public async Task Hash_valido_sin_reemplazo_fisico_no_anuncia_la_version_nueva()
    {
        var coordinator = new WaveJobCoordinator(
            new FakeArtifactClient("abc", 1000),
            new PendingWaveBinaryReplacer(),
            new ReadyUpdateRunner(),
            new MemoryCompanyStore(),
            new FakeSeedRunner(false),
            new QuietLog());
        var result = await coordinator.TryHandleAsync(UpdateRequest("abc"), "1.3.0", CancellationToken.None);
        var data = Assert.IsType<Dictionary<string, object?>>(result!.Data);

        Assert.Equal(JobStatuses.Failed, result.Status);
        Assert.Equal("1.3.0", data["waveVersion"]);
        Assert.Equal(false, data["runSql"]);
    }

    [Fact]
    public async Task Hash_valido_reemplazo_y_esquema_listo_anuncian_la_version_nueva()
    {
        var coordinator = new WaveJobCoordinator(
            new FakeArtifactClient("abc", 1000),
            new ReplacingBinary(),
            new ReadyUpdateRunner(),
            new MemoryCompanyStore(),
            new FakeSeedRunner(false),
            new QuietLog());
        var result = await coordinator.TryHandleAsync(UpdateRequest("abc"), "1.3.0", CancellationToken.None);
        var data = Assert.IsType<Dictionary<string, object?>>(result!.Data);

        Assert.Equal(JobStatuses.Success, result.Status);
        Assert.Equal("1.4.0", data["waveVersion"]);
    }

    private static JobRequest UpdateRequest(string sha256) => new()
    {
        Operation = JobOperations.AgentSelfUpdate,
        Parameters = new Dictionary<string, object?>
        {
            ["version"] = "1.4.0",
            ["url"] = "https://descarga.example/PaqAgentSetup.exe",
            ["sha256"] = sha256,
            ["traceId"] = "trace-1"
        }
    };

    private sealed class FakeArtifactClient(string sha256, long byteCount) : IWaveArtifactClient
    {
        public Task<WaveArtifact> DownloadAsync(string url, CancellationToken cancellationToken) =>
            Task.FromResult(new WaveArtifact { Sha256 = sha256, ByteCount = byteCount });
    }

    private sealed class ReplacingBinary : IWaveBinaryReplacer
    {
        public Task<bool> ReplaceAsync(WaveArtifact artifact, CancellationToken cancellationToken) =>
            Task.FromResult(true);
    }

    private sealed class ReadyUpdateRunner : IWaveUpdateRunner
    {
        public Task<WaveSqlResult> ApplyAsync(string version, CancellationToken cancellationToken) =>
            Task.FromResult(new WaveSqlResult
            {
                DictionaryApplied = true,
                PendingCompanies = [],
                UpdatedCompanies = ["dic"],
                SchemaReady = true
            });
    }
}

internal sealed class MemoryCompanyStore : IWaveCompanyStore
{
    public HashSet<string> ExistingDatabases { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<MemoryCompanyRow> Rows { get; } = [];

    public Task<string?> ReadVersionAsync(string nombreBd, CancellationToken cancellationToken)
    {
        var row = Rows.FirstOrDefault(item => item.NombreBd == nombreBd);
        return Task.FromResult(row?.VersionMigration);
    }

    public Task<bool> DatabaseExistsAsync(string nombreBd, CancellationToken cancellationToken) =>
        Task.FromResult(ExistingDatabases.Contains(nombreBd));

    public Task InsertIfAbsentAsync(
        string empresaId,
        string nombreBd,
        string versionMigration,
        CancellationToken cancellationToken)
    {
        if (Rows.All(item => item.NombreBd != nombreBd))
        {
            Rows.Add(new MemoryCompanyRow(empresaId, nombreBd, versionMigration));
        }

        return Task.CompletedTask;
    }
}

internal sealed record MemoryCompanyRow(string EmpresaId, string NombreBd, string VersionMigration);

internal sealed class FakeSeedRunner(bool succeeded) : ICompanySeedRunner
{
    public Task<bool> TrySeedAsync(string nombreBd, string announcedWave, CancellationToken cancellationToken) =>
        Task.FromResult(succeeded);
}

internal sealed class QuietLog : ILogger<WaveJobCoordinator>
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => false;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
    }
}
