using System.Text.Json;
using PaqAgent.Database;
using PaqAgent.Wave;
using PaqContracts;

namespace PaqAgent.Tests;

public class Tr001HandshakeBatchTests
{
    [Fact]
    public void El_heartbeat_anuncia_waveVersion_y_no_una_lista_de_operaciones()
    {
        var heartbeat = new AgentHeartbeat
        {
            AgentId = "lab-agent-01",
            ClientId = "lab",
            AgentVersion = "1.4.0.0",
            WaveVersion = WaveVersionSelector.Select("1.3.0", "1.4.0", "degraded"),
            SchemaVersionApplied = "1.2.0",
            Readiness = "degraded"
        };
        var json = JsonSerializer.Serialize(heartbeat, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.Contains("\"waveVersion\":\"1.3.0\"", json, StringComparison.Ordinal);
        Assert.Contains("\"schemaVersionApplied\":\"1.2.0\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("operations", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Sin_esquema_listo_la_oleada_anunciada_no_avanza()
    {
        Assert.Equal("1.3.0", WaveVersionSelector.Select("1.3.0", "1.4.0", "sql_connection_ok"));
        Assert.Equal("1.3.0", WaveVersionSelector.Select("1.3.0", "1.4.0", "degraded"));
        Assert.Equal("1.4.0", WaveVersionSelector.Select("1.3.0", "1.4.0", "schema_ready"));
        Assert.Equal("1.4.0", WaveVersionSelector.Select("1.3.0", "1.4.0", "operational"));
    }
}

public class Tr002PublicarBatchTests
{
    [Fact(Skip = "TR-002 se prueba con PHPUnit en PaqSuite-IA-TANGO. Esta solución no publica la página.")]
    public void La_pagina_publica_no_se_ejecuta_en_este_repo()
    {
    }
}

public class Tr003InstalacionSqlBatchTests
{
    [Fact]
    public async Task Alta_single_escribe_la_version_en_la_unica_base()
    {
        var session = new BatchSqlSession();
        var result = await WaveSqlRun.ApplyInstallAsync(
            session,
            "single",
            "dic",
            companyDatabase: null,
            companyDatabaseExists: false,
            [TrBatchSupport.Script("dictionary", "install", "diccionario"), TrBatchSupport.Script("company", "install", "empresa")],
            "1.4.0",
            CancellationToken.None);

        Assert.True(result.SchemaReady);
        Assert.Equal(("dic", "1.4.0"), Assert.Single(session.Versions));
    }

    [Fact]
    public async Task Alta_multi_sin_nombre_bd_no_escribe()
    {
        var session = new BatchSqlSession();
        var result = await WaveSqlRun.ApplyInstallAsync(
            session,
            "multi",
            "dic",
            companyDatabase: " ",
            companyDatabaseExists: true,
            [TrBatchSupport.Script("dictionary", "install", "diccionario")],
            "1.4.0",
            CancellationToken.None);

        Assert.False(result.DictionaryApplied);
        Assert.Empty(session.Executed);
        Assert.Empty(session.Versions);
    }

    [Fact]
    public async Task Alta_multi_corre_la_empresa_en_su_nombre_bd()
    {
        var session = new BatchSqlSession();
        var result = await WaveSqlRun.ApplyInstallAsync(
            session,
            "multi",
            "dic",
            "empresa1",
            companyDatabaseExists: true,
            [TrBatchSupport.Script("dictionary", "install", "diccionario"), TrBatchSupport.Script("company", "install", "empresa")],
            "1.4.0",
            CancellationToken.None);

        Assert.True(result.SchemaReady);
        Assert.Contains(session.Executed, call => call.Database == "dic" && call.Sql == "diccionario");
        Assert.Contains(session.Executed, call => call.Database == "empresa1" && call.Sql == "empresa");
        Assert.Equal(("empresa1", "1.4.0"), Assert.Single(session.Versions));
    }
}

public class Tr004SqlEmpresasBatchTests
{
    [Fact]
    public async Task El_update_no_ejecuta_el_seed_de_usuarios_y_solo_toca_habilitadas()
    {
        var session = new BatchSqlSession();
        var result = await WaveSqlRun.ApplyUpdateAsync(
            session,
            "dic",
            [
                TrBatchSupport.Script("dictionary", "update", "diccionario"),
                TrBatchSupport.Script("company", "update", "empresa"),
                TrBatchSupport.Script("company", "install", "UPDATE usuarios SET password = 'x'")
            ],
            [
                new WaveCompanyTarget { NombreBd = "a" },
                new WaveCompanyTarget { NombreBd = "apagada", Habilita = 0 }
            ],
            "1.4.0",
            CancellationToken.None);

        Assert.True(result.SchemaReady);
        Assert.Equal(("a", "1.4.0"), Assert.Single(session.Versions));
        Assert.DoesNotContain(session.Executed, call => call.Sql.Contains("password", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(session.Executed, call => call.Database == "apagada");
    }

    [Fact]
    public async Task Fallo_de_diccionario_no_recorre_empresas()
    {
        var session = new BatchSqlSession { FailDatabase = "dic" };
        var result = await WaveSqlRun.ApplyUpdateAsync(
            session,
            "dic",
            [TrBatchSupport.Script("dictionary", "update", "diccionario"), TrBatchSupport.Script("company", "update", "empresa")],
            [new WaveCompanyTarget { NombreBd = "a" }],
            "1.4.0",
            CancellationToken.None);

        Assert.False(result.DictionaryApplied);
        Assert.Empty(result.UpdatedCompanies);
        Assert.DoesNotContain(session.Executed, call => call.Database == "a");
    }

    [Fact]
    public async Task La_segunda_pasada_no_repite_la_empresa_que_ya_termino()
    {
        var session = new BatchSqlSession { FailDatabase = "b" };
        var result = await WaveSqlRun.ApplyUpdateAsync(
            session,
            "dic",
            [TrBatchSupport.Script("dictionary", "update", "diccionario"), TrBatchSupport.Script("company", "update", "empresa")],
            [
                new WaveCompanyTarget { NombreBd = "a" },
                new WaveCompanyTarget { NombreBd = "b" },
                new WaveCompanyTarget { NombreBd = "c" }
            ],
            "1.4.0",
            CancellationToken.None);

        Assert.Equal("b", result.FailedCompany);
        Assert.Equal(["b"], result.PendingCompanies);
        Assert.Equal(["a", "c"], result.UpdatedCompanies);
        Assert.False(result.RetryOnHeartbeat);
        Assert.Equal(1, session.Executed.Count(call => call.Database == "a"));
        Assert.Equal(["a", "c"], session.Versions.Select(item => item.NombreBd));
    }

    [Fact]
    public async Task Sin_columna_de_version_la_empresa_queda_pendiente()
    {
        var session = new BatchSqlSession();
        var result = await WaveSqlRun.ApplyUpdateAsync(
            session,
            "dic",
            [TrBatchSupport.Script("company", "update", "empresa")],
            [new WaveCompanyTarget { NombreBd = "a", VersionColumnExists = false }],
            "1.4.0",
            CancellationToken.None);

        Assert.Equal(["a"], result.PendingCompanies);
        Assert.Empty(session.Versions);
    }
}

public class Tr005ConfirmarBatchTests
{
    [Fact(Skip = "TR-005 se prueba con PHPUnit en PaqSuite-IA-TANGO. Esta solución no tiene la pantalla ni el comando.")]
    public void La_confirmacion_no_se_ejecuta_en_este_repo()
    {
    }
}

public class Tr006ActualizacionBatchTests
{
    [Fact]
    public void Hash_distinto_no_reemplaza_ni_corre_sql()
    {
        Assert.False(SelfUpdatePolicy.CanReplace("aa", "bb", 100, 0));
        var decision = SelfUpdatePolicy.Deny("1.3.0", 100, 0);

        Assert.Equal(JobStatuses.Failed, decision.Status);
        Assert.False(decision.ReplaceBinary);
        Assert.False(decision.RunSql);
        Assert.Equal("1.3.0", decision.WaveVersion);
    }

    [Fact]
    public void Mas_de_200_mb_falla_y_a_los_30_minutos_el_job_es_timeout()
    {
        var tooBig = SelfUpdatePolicy.Deny("1.3.0", SelfUpdatePolicy.MaxExeBytes + 1, 0);
        var timedOut = SelfUpdatePolicy.Deny("1.3.0", 100, SelfUpdatePolicy.TimeoutSeconds);

        Assert.Equal(JobStatuses.Failed, tooBig.Status);
        Assert.Equal("EXE_TOO_LARGE", tooBig.ErrorCode);
        Assert.Equal(JobStatuses.Timeout, timedOut.Status);
        Assert.Equal("1.3.0", tooBig.WaveVersion);
        Assert.Equal("1.3.0", timedOut.WaveVersion);
    }

    [Fact]
    public void Sql_no_listo_conserva_la_oleada_anterior_aunque_el_exe_se_haya_reemplazado()
    {
        var decision = SelfUpdatePolicy.Finish("1.3.0", "1.4.0", sqlSchemaReady: false, binaryReplaced: true, elapsedSeconds: 1);

        Assert.Equal(JobStatuses.Failed, decision.Status);
        Assert.True(decision.ReplaceBinary);
        Assert.Equal("1.3.0", decision.WaveVersion);
    }

    [Fact]
    public async Task Un_aviso_sin_reemplazo_fisico_no_anuncia_la_version_nueva()
    {
        var coordinator = new WaveJobCoordinator(
            new FixedArtifactClient("abc", 1000),
            new PendingWaveBinaryReplacer(),
            new SchemaReadyUpdateRunner(),
            new MemoryCompanyStore(),
            new FakeSeedRunner(false),
            new QuietLog());
        var result = await coordinator.TryHandleAsync(
            new JobRequest
            {
                Operation = JobOperations.AgentSelfUpdate,
                Parameters = new Dictionary<string, object?>
                {
                    ["version"] = "1.4.0",
                    ["url"] = "https://descarga.example/PaqAgentSetup.exe",
                    ["sha256"] = "abc",
                    ["traceId"] = "trace-1"
                }
            },
            "1.3.0",
            CancellationToken.None);
        var data = Assert.IsType<Dictionary<string, object?>>(result!.Data);

        Assert.Equal(JobStatuses.Failed, result.Status);
        Assert.Equal("1.3.0", data["waveVersion"]);
        Assert.Equal(false, data["runSql"]);
    }
}

public class Tr007AlConectarBatchTests
{
    [Fact]
    public async Task El_mismo_aviso_se_acepta_sin_una_clave_de_confirmacion()
    {
        var coordinator = new WaveJobCoordinator(
            new FixedArtifactClient("abc", 1000),
            new ReplacingBinary(),
            new SchemaReadyUpdateRunner(),
            new MemoryCompanyStore(),
            new FakeSeedRunner(false),
            new QuietLog());
        var result = await coordinator.TryHandleAsync(
            new JobRequest
            {
                Operation = JobOperations.AgentSelfUpdate,
                Parameters = new Dictionary<string, object?>
                {
                    ["version"] = "1.4.0",
                    ["sha256"] = "abc",
                    ["traceId"] = "trace-1"
                }
            },
            "1.3.0",
            CancellationToken.None);
        var data = Assert.IsType<Dictionary<string, object?>>(result!.Data);

        Assert.Equal(JobStatuses.Success, result.Status);
        Assert.Equal("1.4.0", data["waveVersion"]);
        Assert.False(result.Data is null);
    }

    [Fact]
    public async Task Una_operacion_de_negocio_no_la_consume_el_handler_de_oleada()
    {
        var coordinator = new WaveJobCoordinator(
            new NoNetworkWaveArtifactClient(),
            new PendingWaveBinaryReplacer(),
            new NotReadyWaveUpdateRunner(),
            new MemoryCompanyStore(),
            new FakeSeedRunner(false),
            new QuietLog());
        var result = await coordinator.TryHandleAsync(
            new JobRequest { Operation = JobOperations.ClientesBuscar },
            "1.3.0",
            CancellationToken.None);

        Assert.Null(result);
    }
}

public class Tr008IngresoBatchTests
{
    [Fact]
    public async Task Responde_la_version_instalada_de_esa_base()
    {
        var store = new MemoryCompanyStore();
        store.Rows.Add(new MemoryCompanyRow("emp", "empresa", "1.3.0"));
        var result = await Coordinator(store, false).TryHandleAsync(
            new JobRequest
            {
                Operation = JobOperations.SchemaCompanyVersion,
                Parameters = new Dictionary<string, object?> { ["nombreBd"] = "empresa" }
            },
            "1.4.0",
            CancellationToken.None);
        var data = Assert.IsType<Dictionary<string, string>>(result!.Data);

        Assert.Equal(JobStatuses.Success, result.Status);
        Assert.Equal("1.3.0", data["versionMigration"]);
    }

    [Fact]
    public async Task Sin_fila_la_version_va_vacia_y_no_se_inventa()
    {
        var result = await Coordinator(new MemoryCompanyStore(), false).TryHandleAsync(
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

    private static WaveJobCoordinator Coordinator(MemoryCompanyStore store, bool seedSucceeded) => new(
        new NoNetworkWaveArtifactClient(),
        new PendingWaveBinaryReplacer(),
        new NotReadyWaveUpdateRunner(),
        store,
        new FakeSeedRunner(seedSucceeded),
        new QuietLog());
}

public class Tr009AltaEmpresaBatchTests
{
    [Fact]
    public async Task El_payload_con_secreto_o_la_base_ausente_no_insertan()
    {
        var store = new MemoryCompanyStore();
        var secret = SeedRequest("emp-1", "nueva");
        secret.Parameters["password"] = "no";
        var rejected = await Coordinator(store, true).TryHandleAsync(secret, "1.4.0", CancellationToken.None);
        var missing = await Coordinator(store, true).TryHandleAsync(
            SeedRequest("emp-1", "ausente"),
            "1.4.0",
            CancellationToken.None);

        Assert.Equal(JobStatuses.Failed, rejected!.Status);
        Assert.Equal(JobStatuses.Failed, missing!.Status);
        Assert.Empty(store.Rows);
    }

    [Fact]
    public async Task La_siembra_ok_usa_la_oleada_anunciada_y_no_duplica()
    {
        var store = new MemoryCompanyStore { ExistingDatabases = { "nueva" } };
        var request = SeedRequest("emp-1", "nueva");
        request.Parameters["version"] = "9.9.9";
        var coordinator = Coordinator(store, true);

        var first = await coordinator.TryHandleAsync(request, "1.4.0", CancellationToken.None);
        var second = await coordinator.TryHandleAsync(request, "1.4.0", CancellationToken.None);
        var row = Assert.Single(store.Rows);

        Assert.Equal(JobStatuses.Success, first!.Status);
        Assert.Equal(JobStatuses.Success, second!.Status);
        Assert.Equal("1.4.0", row.VersionMigration);
        Assert.Equal("emp-1", row.EmpresaId);
    }

    [Fact]
    public async Task Siembra_fallida_no_deja_fila()
    {
        var store = new MemoryCompanyStore { ExistingDatabases = { "nueva" } };
        var result = await Coordinator(store, false).TryHandleAsync(
            SeedRequest("emp-1", "nueva"),
            "1.4.0",
            CancellationToken.None);

        Assert.Equal(JobStatuses.Failed, result!.Status);
        Assert.Empty(store.Rows);
    }

    [Fact]
    public async Task A_los_diez_minutos_no_inserta_y_el_job_es_timeout()
    {
        var store = new MemoryCompanyStore { ExistingDatabases = { "nueva" } };
        var request = SeedRequest("emp-1", "nueva");
        request.Parameters["elapsedSeconds"] = SeedEmpresaPlan.TimeoutSeconds;
        var result = await Coordinator(store, true).TryHandleAsync(request, "1.4.0", CancellationToken.None);

        Assert.Equal(JobStatuses.Timeout, result!.Status);
        Assert.Empty(store.Rows);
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

file static class TrBatchSupport
{
    public static WaveScript Script(string phase, string seed, string content) => new()
    {
        Name = phase + "-" + seed,
        Phase = phase,
        Seed = seed,
        Content = content,
        ExpectedSha256 = SqlMigrationRunner.ComputeSha256Hex(content)
    };
}

file sealed class BatchSqlSession : IWaveSqlSession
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

file sealed class FixedArtifactClient(string sha256, long byteCount) : IWaveArtifactClient
{
    public Task<WaveArtifact> DownloadAsync(string url, CancellationToken cancellationToken) =>
        Task.FromResult(new WaveArtifact { Sha256 = sha256, ByteCount = byteCount });
}

file sealed class ReplacingBinary : IWaveBinaryReplacer
{
    public Task<bool> ReplaceAsync(WaveArtifact artifact, CancellationToken cancellationToken) =>
        Task.FromResult(true);
}

file sealed class SchemaReadyUpdateRunner : IWaveUpdateRunner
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
