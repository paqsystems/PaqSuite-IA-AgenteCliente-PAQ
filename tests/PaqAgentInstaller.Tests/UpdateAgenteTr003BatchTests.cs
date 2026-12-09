using PaqAgentInstaller.Models;
using PaqAgentInstaller.Services;

namespace PaqAgentInstaller.Tests;

public class Tr003InstalacionBatchTests
{
    [Fact]
    public void Tenancy_es_obligatoria_y_se_guarda()
    {
        var session = ValidSession();
        session.Tenancy = "";
        var errors = CredentialValidator.ValidateRequired(session);
        Assert.Contains(errors, error => error.Contains("Tenancy", StringComparison.Ordinal));

        session.Tenancy = "multi";
        Assert.Empty(CredentialValidator.ValidateRequired(session));

        var dir = Path.Combine(Path.GetTempPath(), "paq-tr003-" + Guid.NewGuid().ToString("N"));
        try
        {
            AppSettingsLocalWriter.Write(session, dir);
            var json = File.ReadAllText(Path.Combine(dir, "appsettings.local.json"));
            Assert.Contains("\"tenancy\": \"multi\"", json, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    [Fact]
    public void Sin_force_no_repite_el_alta_y_sin_paquete_no_deja_configuracion()
    {
        Assert.True(InstallGate.ShouldStopBecauseAlreadyInstalled(true, false));
        Assert.False(InstallGate.ShouldStopBecauseAlreadyInstalled(true, true));

        var dir = Path.Combine(Path.GetTempPath(), "paq-tr003-pack-" + Guid.NewGuid().ToString("N"));
        try
        {
            var session = ValidSession();
            AppSettingsLocalWriter.Write(session, dir);
            var outcome = InstallSqlPhase.Apply(dir, session.Tenancy);
            Assert.False(outcome.Ok);
            AppSettingsLocalWriter.Delete(dir);
            Assert.False(AppSettingsLocalWriter.Exists(dir));
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    [Fact]
    public void Force_con_sql_fallido_no_pisa_la_configuracion_anterior()
    {
        var dir = Path.Combine(Path.GetTempPath(), "paq-tr003-force-" + Guid.NewGuid().ToString("N"));
        try
        {
            var session = ValidSession();
            session.AgentId = "id-viejo";
            AppSettingsLocalWriter.Write(session, dir);
            var backup = AppSettingsLocalWriter.Backup(dir);
            session.AgentId = "id-nuevo";
            AppSettingsLocalWriter.Write(session, dir);
            AppSettingsLocalWriter.RestoreOrDelete(dir, backup);
            var json = File.ReadAllText(Path.Combine(dir, "appsettings.local.json"));
            Assert.Contains("id-viejo", json, StringComparison.Ordinal);
            Assert.DoesNotContain("id-nuevo", json, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    private static InstallerSession ValidSession() => new()
    {
        AgentId = "a",
        ClientId = "c",
        AgentToken = "t",
        GatewayUrl = "https://gateway.paqsystems.com/agent-hub",
        SqlServer = "localhost",
        SqlDatabase = "dic",
        SqlUser = "u",
        SqlPassword = "p",
        Tenancy = "single"
    };
}
