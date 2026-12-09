using PaqAgent.Database;

namespace PaqAgent.Wave;

public sealed class WaveScript
{
    public required string Name { get; init; }
    public required string Phase { get; init; }
    public required string Seed { get; init; }
    public required string ExpectedSha256 { get; init; }
    public required string Content { get; init; }
}

public sealed class WaveCompanyTarget
{
    public required string NombreBd { get; init; }
    public int Habilita { get; init; } = 1;
    public bool VersionColumnExists { get; init; } = true;
    public bool DatabaseExists { get; init; } = true;
}

public sealed class WaveSqlResult
{
    public bool DictionaryApplied { get; init; }
    public string? FailedCompany { get; init; }
    public required IReadOnlyList<string> PendingCompanies { get; init; }
    public required IReadOnlyList<string> UpdatedCompanies { get; init; }
    public bool SchemaReady { get; init; }
    public bool RetryOnHeartbeat { get; init; }
}

public interface IWaveSqlSession
{
    Task ExecuteAsync(string databaseName, string sql, CancellationToken cancellationToken);
    Task WriteVersionAsync(string nombreBd, string version, CancellationToken cancellationToken);
}

public static class WaveSqlRun
{
    public static Task<WaveSqlResult> ApplyUpdateAsync(
        IWaveSqlSession session,
        string dictionaryDatabase,
        IReadOnlyList<WaveScript> scripts,
        IReadOnlyList<WaveCompanyTarget> companies,
        string version,
        CancellationToken cancellationToken)
    {
        return ApplyAsync(
            session,
            dictionaryDatabase,
            scripts,
            companies,
            version,
            "update",
            cancellationToken);
    }

    public static Task<WaveSqlResult> ApplyInstallAsync(
        IWaveSqlSession session,
        string tenancy,
        string dictionaryDatabase,
        string? companyDatabase,
        bool companyDatabaseExists,
        IReadOnlyList<WaveScript> scripts,
        string version,
        CancellationToken cancellationToken)
    {
        if (string.Equals(tenancy, "multi", StringComparison.OrdinalIgnoreCase)
            && (string.IsNullOrWhiteSpace(companyDatabase) || !companyDatabaseExists))
        {
            return Task.FromResult(EmptyResult(dictionaryApplied: false));
        }

        var companyName = string.Equals(tenancy, "single", StringComparison.OrdinalIgnoreCase)
            ? dictionaryDatabase
            : companyDatabase!.Trim();
        var companies = new[]
        {
            new WaveCompanyTarget
            {
                NombreBd = companyName,
                Habilita = 1,
                VersionColumnExists = true,
                DatabaseExists = true
            }
        };
        return ApplyAsync(session, dictionaryDatabase, scripts, companies, version, "install", cancellationToken);
    }

    private static async Task<WaveSqlResult> ApplyAsync(
        IWaveSqlSession session,
        string dictionaryDatabase,
        IReadOnlyList<WaveScript> scripts,
        IReadOnlyList<WaveCompanyTarget> companies,
        string version,
        string seed,
        CancellationToken cancellationToken)
    {
        var dictionaryScripts = scripts.Where(script => Matches(script, "dictionary", seed)).ToArray();
        var companyScripts = scripts.Where(script => Matches(script, "company", seed)).ToArray();
        if (!ChecksumsMatch(dictionaryScripts) || !ChecksumsMatch(companyScripts))
        {
            return EmptyResult(dictionaryApplied: false);
        }

        try
        {
            foreach (var script in dictionaryScripts)
            {
                await session.ExecuteAsync(dictionaryDatabase, script.Content, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return EmptyResult(dictionaryApplied: false);
        }

        var active = companies.Where(company => company.Habilita == 1).ToArray();
        var updated = new List<string>();
        var pending = new List<string>();

        for (var index = 0; index < active.Length; index++)
        {
            if (await TryCompanyAsync(session, active[index], companyScripts, version, cancellationToken).ConfigureAwait(false))
            {
                updated.Add(active[index].NombreBd);
                continue;
            }

            pending.Add(active[index].NombreBd);
            for (var rest = index + 1; rest < active.Length; rest++)
            {
                pending.Add(active[rest].NombreBd);
            }

            break;
        }

        if (pending.Count > 0)
        {
            var stillPending = new List<string>();
            foreach (var nombreBd in pending)
            {
                var company = active.First(item => item.NombreBd == nombreBd);
                if (await TryCompanyAsync(session, company, companyScripts, version, cancellationToken).ConfigureAwait(false))
                {
                    updated.Add(nombreBd);
                }
                else
                {
                    stillPending.Add(nombreBd);
                }
            }

            pending = stillPending;
        }

        return new WaveSqlResult
        {
            DictionaryApplied = true,
            FailedCompany = pending.Count > 0 ? pending[0] : null,
            PendingCompanies = pending,
            UpdatedCompanies = updated,
            SchemaReady = pending.Count == 0,
            RetryOnHeartbeat = false
        };
    }

    private static async Task<bool> TryCompanyAsync(
        IWaveSqlSession session,
        WaveCompanyTarget company,
        IReadOnlyList<WaveScript> companyScripts,
        string version,
        CancellationToken cancellationToken)
    {
        if (!company.DatabaseExists || !company.VersionColumnExists)
        {
            return false;
        }

        try
        {
            foreach (var script in companyScripts)
            {
                await session.ExecuteAsync(company.NombreBd, script.Content, cancellationToken).ConfigureAwait(false);
            }

            await session.WriteVersionAsync(company.NombreBd, version, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return false;
        }
    }

    private static bool Matches(WaveScript script, string phase, string seed) =>
        script.Phase.Equals(phase, StringComparison.OrdinalIgnoreCase)
        && script.Seed.Equals(seed, StringComparison.OrdinalIgnoreCase);

    private static bool ChecksumsMatch(IEnumerable<WaveScript> scripts)
    {
        foreach (var script in scripts)
        {
            var actual = SqlMigrationRunner.ComputeSha256Hex(script.Content);
            if (!actual.Equals(script.ExpectedSha256.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private static WaveSqlResult EmptyResult(bool dictionaryApplied) => new()
    {
        DictionaryApplied = dictionaryApplied,
        FailedCompany = null,
        PendingCompanies = [],
        UpdatedCompanies = [],
        SchemaReady = false,
        RetryOnHeartbeat = false
    };
}
