using PaqContracts;

namespace PaqAgent.Wave;

public sealed class SelfUpdateDecision
{
    public required string Status { get; init; }
    public string? ErrorCode { get; init; }
    public bool ReplaceBinary { get; init; }
    public bool RunSql { get; init; }
    public required string WaveVersion { get; init; }
}

public static class SelfUpdatePolicy
{
    public const long MaxExeBytes = 200L * 1024 * 1024;
    public const int TimeoutSeconds = 1800;

    public static bool CanReplace(string? expectedSha256, string? actualSha256, long exeBytes, int elapsedSeconds)
    {
        if (elapsedSeconds >= TimeoutSeconds || exeBytes > MaxExeBytes)
        {
            return false;
        }

        return HashMatches(expectedSha256, actualSha256);
    }

    public static SelfUpdateDecision Finish(
        string? announcedWave,
        string? candidateWave,
        bool sqlSchemaReady,
        bool binaryReplaced,
        int elapsedSeconds)
    {
        var announced = announcedWave?.Trim() ?? "";
        if (elapsedSeconds >= TimeoutSeconds)
        {
            return new SelfUpdateDecision
            {
                Status = JobStatuses.Timeout,
                ErrorCode = "WAVE_TIMEOUT",
                ReplaceBinary = false,
                RunSql = false,
                WaveVersion = announced
            };
        }

        if (!binaryReplaced)
        {
            return new SelfUpdateDecision
            {
                Status = JobStatuses.Failed,
                ErrorCode = "REPLACE_NOT_DONE",
                ReplaceBinary = false,
                RunSql = false,
                WaveVersion = announced
            };
        }

        var readiness = sqlSchemaReady ? "schema_ready" : "sql_connection_ok";
        var waveVersion = WaveVersionSelector.Select(announced, candidateWave, readiness);
        var candidate = candidateWave?.Trim() ?? "";
        var ready = sqlSchemaReady
            && !string.IsNullOrWhiteSpace(candidate)
            && string.Equals(waveVersion, candidate, StringComparison.OrdinalIgnoreCase);
        return new SelfUpdateDecision
        {
            Status = ready ? JobStatuses.Success : JobStatuses.Failed,
            ErrorCode = ready ? null : "SCHEMA_NOT_READY",
            ReplaceBinary = true,
            RunSql = true,
            WaveVersion = waveVersion
        };
    }

    public static SelfUpdateDecision Deny(string? announcedWave, long exeBytes, int elapsedSeconds)
    {
        var announced = announcedWave?.Trim() ?? "";
        if (elapsedSeconds >= TimeoutSeconds)
        {
            return new SelfUpdateDecision
            {
                Status = JobStatuses.Timeout,
                ErrorCode = "WAVE_TIMEOUT",
                WaveVersion = announced
            };
        }

        return new SelfUpdateDecision
        {
            Status = JobStatuses.Failed,
            ErrorCode = exeBytes > MaxExeBytes ? "EXE_TOO_LARGE" : "HASH_MISMATCH",
            WaveVersion = announced
        };
    }

    private static bool HashMatches(string? expectedSha256, string? actualSha256) =>
        !string.IsNullOrWhiteSpace(expectedSha256)
        && string.Equals(expectedSha256.Trim(), actualSha256?.Trim(), StringComparison.OrdinalIgnoreCase);
}
