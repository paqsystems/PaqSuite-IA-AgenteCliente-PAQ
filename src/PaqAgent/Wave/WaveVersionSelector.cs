namespace PaqAgent.Wave;

public static class WaveVersionSelector
{
    public static string Select(string? announced, string? candidate, string? readiness)
    {
        if (IsSchemaReady(readiness) && !string.IsNullOrWhiteSpace(candidate))
        {
            return candidate.Trim();
        }

        return announced?.Trim() ?? "";
    }

    public static bool IsSchemaReady(string? readiness)
    {
        return string.Equals(readiness, "schema_ready", StringComparison.OrdinalIgnoreCase)
            || string.Equals(readiness, "operational", StringComparison.OrdinalIgnoreCase);
    }
}
