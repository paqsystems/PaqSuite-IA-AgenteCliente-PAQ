namespace PaqAgent.Arca;

public sealed record ArcaOperationDefinition(string Operation, ArcaOperationKind Kind);

public enum ArcaOperationKind
{
    ConfigGet,
    ConfigUpsert,
    ConfigUpdateSecrets,
}

/// <summary>GEN-32 / GEN-33 F9 — ops <c>arca.config.*</c> (contrato laravel-core ArcaStoreGatewayOperations).</summary>
public static class ArcaCatalog
{
    private static readonly Dictionary<string, ArcaOperationDefinition> ByOperation =
        new(StringComparer.Ordinal)
        {
            ["arca.config.get"] = new("arca.config.get", ArcaOperationKind.ConfigGet),
            ["arca.config.upsert"] = new("arca.config.upsert", ArcaOperationKind.ConfigUpsert),
            ["arca.config.updateSecrets"] = new("arca.config.updateSecrets", ArcaOperationKind.ConfigUpdateSecrets),
        };

    public static IReadOnlyCollection<string> Operations => ByOperation.Keys;

    public static bool TryGet(string operation, out ArcaOperationDefinition definition) =>
        ByOperation.TryGetValue(operation, out definition!);
}