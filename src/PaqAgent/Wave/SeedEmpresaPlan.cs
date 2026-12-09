using PaqContracts;

namespace PaqAgent.Wave;

public sealed class SeedDecision
{
    public bool InsertRow { get; init; }
    public string VersionMigration { get; init; } = "";
    public required string Status { get; init; }
    public string? ErrorCode { get; init; }
}

public static class SeedEmpresaPlan
{
    public const int TimeoutSeconds = 600;

    public static SeedDecision Decide(
        bool databaseExists,
        bool seedSucceeded,
        string? announcedWave,
        int elapsedSeconds = 0)
    {
        if (elapsedSeconds >= TimeoutSeconds)
        {
            return new SeedDecision
            {
                InsertRow = false,
                Status = JobStatuses.Timeout,
                ErrorCode = "SEED_TIMEOUT"
            };
        }

        if (!databaseExists || !seedSucceeded || string.IsNullOrWhiteSpace(announcedWave))
        {
            return new SeedDecision
            {
                InsertRow = false,
                Status = JobStatuses.Failed,
                ErrorCode = !databaseExists ? "DATABASE_MISSING" : "SEED_FAILED"
            };
        }

        return new SeedDecision
        {
            InsertRow = true,
            VersionMigration = announcedWave.Trim(),
            Status = JobStatuses.Success
        };
    }
}
