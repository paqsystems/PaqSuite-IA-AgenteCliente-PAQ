namespace PaqAgentInstaller.Services;

public static class InstallGate
{
    public static bool IsSupportedTenancy(string? tenancy) =>
        string.Equals(tenancy, "single", StringComparison.OrdinalIgnoreCase)
        || string.Equals(tenancy, "multi", StringComparison.OrdinalIgnoreCase);

    public static bool ShouldStopBecauseAlreadyInstalled(bool settingsExist, bool force) =>
        settingsExist && !force;
}
