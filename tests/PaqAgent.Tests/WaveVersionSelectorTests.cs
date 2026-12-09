using System.Text.Json;
using PaqAgent.Wave;
using PaqContracts;

namespace PaqAgent.Tests;

public class WaveVersionSelectorTests
{
    [Fact]
    public void Select_keepsAnnouncedWhenSchemaIsNotReady()
    {
        var selected = WaveVersionSelector.Select("1.3.0", "1.4.0", "sql_connection_ok");

        Assert.Equal("1.3.0", selected);
    }

    [Fact]
    public void Select_promotesCandidateWhenOperational()
    {
        var selected = WaveVersionSelector.Select("1.3.0", "1.4.0", "operational");

        Assert.Equal("1.4.0", selected);
    }

    [Fact]
    public void Select_promotesCandidateWhenSchemaReady()
    {
        var selected = WaveVersionSelector.Select("1.3.0", "1.4.0", "schema_ready");

        Assert.Equal("1.4.0", selected);
    }

    [Fact]
    public void Select_keepsAnnouncedWhenCandidateIsEmpty()
    {
        var selected = WaveVersionSelector.Select("1.3.0", null, "operational");

        Assert.Equal("1.3.0", selected);
    }

    [Fact]
    public void Heartbeat_serializesWaveVersionAndOmitsOperationList()
    {
        var heartbeat = new AgentHeartbeat
        {
            AgentId = "lab-agent-01",
            ClientId = "lab",
            AgentVersion = "1.4.0.0",
            WaveVersion = WaveVersionSelector.Select("1.3.0", "1.4.0", "degraded"),
            SchemaVersionApplied = "1.2.0",
            Readiness = "degraded"
        };

        var json = JsonSerializer.Serialize(heartbeat, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.Contains("\"waveVersion\":\"1.3.0\"", json, StringComparison.Ordinal);
        Assert.Contains("\"agentVersion\":\"1.4.0.0\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("operations", json, StringComparison.OrdinalIgnoreCase);
    }
}
