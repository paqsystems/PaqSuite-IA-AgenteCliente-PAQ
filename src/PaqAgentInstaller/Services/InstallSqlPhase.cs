namespace PaqAgentInstaller.Services;

public sealed class InstallSqlOutcome
{
    public bool Ok { get; init; }
    public string Message { get; init; } = "";

    public static InstallSqlOutcome Ready(string message) => new() { Ok = true, Message = message };

    public static InstallSqlOutcome Stop(string message) => new() { Ok = false, Message = message };
}

public static class InstallSqlPhase
{
    public static InstallSqlOutcome Apply(string installDirectory, string tenancy)
    {
        if (!InstallGate.IsSupportedTenancy(tenancy))
        {
            return InstallSqlOutcome.Stop("Tenancy debe ser single o multi.");
        }

        var packPath = Path.Combine(installDirectory, "Sql", "wave-pack.json");
        if (!File.Exists(packPath))
        {
            return InstallSqlOutcome.Stop(
                "No está Sql/wave-pack.json. No se crea el servicio ni se deja appsettings.local.json.");
        }

        var pack = File.ReadAllText(packPath);
        if (!pack.Contains("schemaVersion", StringComparison.OrdinalIgnoreCase))
        {
            return InstallSqlOutcome.Stop("El paquete SQL no trae schemaVersion.");
        }

        return InstallSqlOutcome.Ready("Paquete SQL presente.");
    }
}
