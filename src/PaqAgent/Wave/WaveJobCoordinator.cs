using Microsoft.Extensions.Logging;
using PaqContracts;

namespace PaqAgent.Wave;

public sealed class WaveJobCoordinator
{
    private readonly IWaveArtifactClient artifactClient;
    private readonly IWaveBinaryReplacer binaryReplacer;
    private readonly IWaveUpdateRunner updateRunner;
    private readonly IWaveCompanyStore companyStore;
    private readonly ICompanySeedRunner seedRunner;
    private readonly ILogger<WaveJobCoordinator> logger;

    public WaveJobCoordinator(
        IWaveArtifactClient artifactClient,
        IWaveBinaryReplacer binaryReplacer,
        IWaveUpdateRunner updateRunner,
        IWaveCompanyStore companyStore,
        ICompanySeedRunner seedRunner,
        ILogger<WaveJobCoordinator> logger)
    {
        this.artifactClient = artifactClient;
        this.binaryReplacer = binaryReplacer;
        this.updateRunner = updateRunner;
        this.companyStore = companyStore;
        this.seedRunner = seedRunner;
        this.logger = logger;
    }

    public async Task<JobResult?> TryHandleAsync(
        JobRequest request,
        string announcedWave,
        CancellationToken cancellationToken)
    {
        if (string.Equals(request.Operation, JobOperations.AgentSelfUpdate, StringComparison.Ordinal))
        {
            return await HandleSelfUpdateAsync(request, announcedWave, cancellationToken).ConfigureAwait(false);
        }

        if (string.Equals(request.Operation, JobOperations.SchemaSeedEmpresa, StringComparison.Ordinal))
        {
            return await HandleSeedAsync(request, announcedWave, cancellationToken).ConfigureAwait(false);
        }

        if (string.Equals(request.Operation, JobOperations.SchemaCompanyVersion, StringComparison.Ordinal))
        {
            return await HandleCompanyVersionAsync(request, cancellationToken).ConfigureAwait(false);
        }

        return null;
    }

    private async Task<JobResult> HandleSelfUpdateAsync(
        JobRequest request,
        string announcedWave,
        CancellationToken cancellationToken)
    {
        var expected = WaveParameters.Text(request.Parameters, "sha256");
        var candidate = WaveParameters.Text(request.Parameters, "version");
        var elapsed = (int)WaveParameters.WholeNumber(request.Parameters, "elapsedSeconds");
        var artifact = await artifactClient
            .DownloadAsync(WaveParameters.Text(request.Parameters, "url"), cancellationToken)
            .ConfigureAwait(false);
        var exeBytes = artifact.ByteCount > 0
            ? artifact.ByteCount
            : WaveParameters.WholeNumber(request.Parameters, "exeBytes");
        if (!SelfUpdatePolicy.CanReplace(expected, artifact.Sha256, exeBytes, elapsed))
        {
            return FromDecision(SelfUpdatePolicy.Deny(announcedWave, exeBytes, elapsed));
        }

        var replaced = await binaryReplacer.ReplaceAsync(artifact, cancellationToken).ConfigureAwait(false);
        if (!replaced)
        {
            return FromDecision(SelfUpdatePolicy.Finish(announcedWave, candidate, false, false, elapsed));
        }

        var sql = await updateRunner.ApplyAsync(candidate, cancellationToken).ConfigureAwait(false);
        return FromDecision(SelfUpdatePolicy.Finish(announcedWave, candidate, sql.SchemaReady, true, elapsed));
    }

    private async Task<JobResult> HandleSeedAsync(
        JobRequest request,
        string announcedWave,
        CancellationToken cancellationToken)
    {
        if (WaveParameters.HasSecret(request.Parameters))
        {
            return Failed("PAYLOAD_REJECTED", "El alta no acepta contraseña ni cadena de conexión.");
        }

        var nombreBd = WaveParameters.Text(request.Parameters, "nombreBd");
        var empresaId = WaveParameters.Text(request.Parameters, "empresaId");
        var elapsed = (int)WaveParameters.WholeNumber(request.Parameters, "elapsedSeconds");
        try
        {
            var exists = !string.IsNullOrWhiteSpace(nombreBd)
                && await companyStore.DatabaseExistsAsync(nombreBd, cancellationToken).ConfigureAwait(false);
            var seeded = exists
                && await seedRunner.TrySeedAsync(nombreBd, announcedWave, cancellationToken).ConfigureAwait(false);
            var decision = SeedEmpresaPlan.Decide(exists, seeded, announcedWave, elapsed);
            if (!decision.InsertRow)
            {
                return new JobResult
                {
                    Status = decision.Status,
                    ErrorCode = decision.ErrorCode,
                    ErrorMessage = decision.ErrorCode
                };
            }

            await companyStore
                .InsertIfAbsentAsync(empresaId, nombreBd, decision.VersionMigration, cancellationToken)
                .ConfigureAwait(false);
            return new JobResult
            {
                Status = JobStatuses.Success,
                Data = new Dictionary<string, string>
                {
                    ["nombreBd"] = nombreBd,
                    ["versionMigration"] = decision.VersionMigration
                }
            };
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Alta de empresa falló error={ErrorType}",
                exception.GetType().Name);
            return Failed("SEED_FAILED", "No se pudo sembrar la empresa.");
        }
    }

    private async Task<JobResult> HandleCompanyVersionAsync(JobRequest request, CancellationToken cancellationToken)
    {
        var nombreBd = WaveParameters.Text(request.Parameters, "nombreBd");
        if (string.IsNullOrWhiteSpace(nombreBd))
        {
            return Failed("NOMBRE_BD_REQUIRED", "Falta nombreBd.");
        }

        try
        {
            var stored = await companyStore.ReadVersionAsync(nombreBd, cancellationToken).ConfigureAwait(false);
            var version = CompanyVersionRead.Normalize(stored);
            return new JobResult
            {
                Status = JobStatuses.Success,
                Data = new Dictionary<string, string>
                {
                    ["nombreBd"] = nombreBd.Trim(),
                    ["versionMigration"] = version ?? ""
                }
            };
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Lectura de versión falló error={ErrorType}",
                exception.GetType().Name);
            return Failed("COMPANY_VERSION_FAILED", "No se pudo leer la versión de la empresa.");
        }
    }

    private static JobResult FromDecision(SelfUpdateDecision decision) => new()
    {
        Status = decision.Status,
        ErrorCode = decision.ErrorCode,
        Data = new Dictionary<string, object?>
        {
            ["waveVersion"] = decision.WaveVersion,
            ["replaceBinary"] = decision.ReplaceBinary,
            ["runSql"] = decision.RunSql
        }
    };

    private static JobResult Failed(string errorCode, string errorMessage) => new()
    {
        Status = JobStatuses.Failed,
        ErrorCode = errorCode,
        ErrorMessage = errorMessage
    };
}
