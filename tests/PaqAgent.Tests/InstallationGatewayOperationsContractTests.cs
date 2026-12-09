using PaqContracts;

namespace PaqAgent.Tests;

/// <summary>Contrato GEN-34 host (InstallationGatewayOperations) ↔ agente (JobOperations).</summary>
public sealed class InstallationGatewayOperationsContractTests
{
    [Theory]
    [InlineData(JobOperations.InstallationInstall, "installation.install")]
    [InlineData(JobOperations.InstallationUpdate, "installation.update")]
    [InlineData(JobOperations.CompanyProvision, "company.provision")]
    public void JobOperationsMatchHostGatewayContract(string agentOp, string hostOp)
    {
        Assert.Equal(hostOp, agentOp);
    }
}
