namespace PaqAgent.Wave;

public static class CompanyVersionRead
{
    public const int TimeoutSeconds = 30;

    public static string? Normalize(string? stored) =>
        string.IsNullOrWhiteSpace(stored) ? null : stored.Trim();
}
