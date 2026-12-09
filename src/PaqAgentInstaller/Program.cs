namespace PaqAgentInstaller;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        var force = args.Any(arg => string.Equals(arg, "--force", StringComparison.OrdinalIgnoreCase));
        ApplicationConfiguration.Initialize();
        Application.Run(new WizardForm(force));
    }
}
